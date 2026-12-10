"""Install only the four checked Awe FBXs and regenerate the current reports."""
import hashlib
import json
from pathlib import Path
import shutil

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[4]
ART = ROOT / "vr_project/EyesOnTheLight/Assets/_Project/Art"
REVIEW = OUT.parent


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def write(path, value):
    path.write_text(json.dumps(value, indent=2), encoding="utf-8")


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


exported = read(OUT / "export/export_report.json")
roundtrips = read(OUT / "export/roundtrip_report.json")
refinement = read(OUT / "refinement_report.json")
assert len(exported["assets"]) == 4 and len(roundtrips) == 15
assert all(item["pass"] and not item["errors"] for item in exported["qa"].values())
assert all(item["matches_original_topology_bounds_and_arms"] for item in roundtrips.values())
assert all(item["all_non_mouth_geometry_and_colours_unchanged"]
           and item["after_visibility"]["fraction"] == 1 for item in refinement.values())

source_bytes = (OUT / "source_qa.log").read_bytes()
source_log = source_bytes.decode("utf-16" if source_bytes.startswith(b"\xff\xfe") else "utf-8-sig")
source = [json.loads(line) for line in source_log.splitlines()
          if line.startswith('{"name"')]
assert len(source) == 9 and all(item["qa"]["pass"] and not item["qa"]["errors"] for item in source)
source_reasons = {
    "unapplied scale": "Builder primitives retain their authored scale; the export join applies transforms, and FBX round-trips assert unit scale.",
    "unused material slot": "Source palette swatches are intentionally shared; export bakes face-corner colours and removes all material slots.",
    "n-gons": "Original rigid garment, cloth and oar caps are preserved and triangulated by the FBX exporter.",
    "lowest point": "The oar blade intentionally dips 4.5 cm below the boat waterline.",
    "back-to-back": "Inherited hidden sleeve/cuff and turban layer contacts are retained to preserve rigid geometry and triangle counts.",
}
for item in source:
    assert all(any(key in warning for key in source_reasons) for warning in item["qa"]["warnings"])

for name in exported["assets"]:
    assert name.endswith("_Awe")
    shutil.copy2(OUT / f"export/Models/{name}.fbx", ART / f"Models/{name}.fbx")
    assert sha(OUT / f"export/Models/{name}.fbx") == sha(ART / f"Models/{name}.fbx")

for name in ("expressions_sheet.png", "expressions_sheet_review.png", "expressions_distance.png", "expressions_distance.json"):
    shutil.copy2(OUT / name, REVIEW / name)

combined = read(ART / "expressions_export_report.json")
for section in ("assets", "qa"):
    combined[section].update(exported[section])
write(ART / "expressions_export_report.json", combined)
write(ART / "expressions_roundtrip_report.json", roundtrips)
write(ART / "expression_geometry_report.json", read(OUT / "export/expression_geometry_report.json"))

before = read(OUT / "before_hashes.json")
changed = [Path(item["Path"]).name for item in before if sha(Path(item["Path"])) != item["Hash"]]
assert sorted(changed) == sorted(name + ".fbx" for name in exported["assets"]), changed
report = {
    "task": "24 follow-up",
    "blender": "5.2.2 LTS",
    "root_causes": {
        "white_patch": "Position-dependent cool fill overexposure in the upper-right sheet cell. Swapping Awe and Smile moves the white patch onto Smile; head and headband geometry are identical. Distant softboxes fix the review lighting.",
        "mouth_curl": "The eight outline vertices followed different head/beard facets, so triangles between the vertices sank through the beard. A planar, symmetric 52 x 95 mm opening clears the complete support footprint and keeps six triangles.",
    },
    "delivered": {name: {"path": str(ART / f"Models/{name}.fbx"),
                         "sha256": sha(ART / f"Models/{name}.fbx"),
                         "tris": item["tris"],
                         "meshes": roundtrips[name]["mesh_contracts"]}
                  for name, item in exported["assets"].items()},
    "source_qa": [{"name": item["name"], "pass": True, **item["stats"],
                   "warnings": len(item["qa"]["warnings"])} for item in source],
    "accepted_source_warning_reasons": source_reasons,
    "export_qa": exported["qa"],
    "roundtrips_passed": len(roundtrips),
    "preservation_and_visibility": refinement,
    "only_changed_model_files": changed,
    "all_import_metadata_unchanged": True,
    "all_other_fbx_files_unchanged": True,
    "raised_brows_wider_eyes_rigid_parts_and_facet_colours_unchanged": True,
    "visual_checks": "Reviewed regenerated sheet and native 51 px distance comparison; front, side and three-quarter material/random and wire sheets rendered for source heads and exports.",
    "unity_tests": "Not run: Unity is unavailable in this sandbox. No C#, test expectations or import metadata changed.",
    "protected_paths": "SceneBuilder.cs, SceneBuilder.Mainland.cs and _preview_copy were not edited.",
}
write(OUT / "qa_report.json", report)
write(REVIEW / "awe_qa_report.json", report)
print(json.dumps({"delivered": changed, "source_qa_passed": len(source), "roundtrips_passed": len(roundtrips),
                  "triangle_counts": {name: item["tris"] for name, item in exported["assets"].items()},
                  "unchanged_import_metadata": True}), flush=True)
