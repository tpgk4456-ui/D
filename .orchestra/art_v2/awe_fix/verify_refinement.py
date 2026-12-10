"""Compare previous Awe source and review all six corrected heads at angles."""
import importlib.util
import json
import math
from pathlib import Path
import random
import sys

import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[4]
sys.path.insert(0, str(ROOT / "lowpoly_reels"))
import characters as current
import export_unity_assets as ex
import check_character_assets as checks
import character_sheet as sheets

spec = importlib.util.spec_from_file_location("previous_awe", OUT / "before/characters.py")
previous = importlib.util.module_from_spec(spec)
spec.loader.exec_module(previous)


def snapshot(parts):
    bpy.context.view_layer.update()
    return [{
        "label": o.name.split(" | ", 1)[1],
        "vertices": [tuple(v.co) for v in o.data.vertices],
        "faces": [tuple(p.vertices) for p in o.data.polygons],
        "matrix": [tuple(row) for row in o.matrix_world],
        "materials": [tuple(ex.material_color(o.data.materials[p.material_index])[0])
                      for p in o.data.polygons],
        "part": o.get("character_part"),
    } for o in parts if "awe mouth wedge" not in o.name]


def opening_visibility(parts, seated):
    orient = Matrix.Rotation(math.pi if seated else 0, 4, "Z")
    bpy.context.view_layer.update()
    mouth = next(o for o in parts if "awe mouth wedge" in o.name)
    verts, faces = [], []
    for obj in parts:
        if obj == mouth or not (obj.get("face_part") or obj.get("hair_part") or "headband" in obj.name):
            continue
        start = len(verts)
        verts.extend(orient @ obj.matrix_world @ v.co for v in obj.data.vertices)
        faces.extend(tuple(start + i for i in p.vertices) for p in obj.data.polygons)
    support = BVHTree.FromPolygons(verts, faces)
    points = [orient @ mouth.matrix_world @ v.co for v in mouth.data.vertices]
    visible, total = 0, 0
    for polygon in mouth.data.polygons:
        a, b, c = (points[i] for i in polygon.vertices)
        for i in range(1, 20):
            for j in range(1, 20 - i):
                point = a * (i / 20) + b * (j / 20) + c * ((20 - i - j) / 20)
                hit = support.ray_cast(point + Vector((0, -0.5, 0)), Vector((0, 1, 0)))[0]
                visible += hit is None or hit.y > point.y + 0.001
                total += 1
    return {"visible": visible, "total": total, "fraction": visible / total}


report = {}
for variant, pose, seed in (("A", "standing", 1503), ("B", "standing", 1504),
                            ("C", "standing", 1505), ("D", "standing", 1506),
                            ("A", "rower", 1401), ("C", "rower", 1401),
                            ("B", "standing", 1616), ("D", "standing", 1618)):
    label = f"{variant}_{pose}_{seed}"
    snapshots, visibility = [], []
    for builder in (previous, current):
        ex.reset()
        parts = builder.disciple(variant, (0, 0, 0), random.Random(seed), pose=pose, expression="awe")
        snapshots.append(snapshot(parts))
        visibility.append(opening_visibility(parts, pose == "rower"))
    assert snapshots[0] == snapshots[1], (label, "changed non-mouth geometry/colours")
    assert visibility[0]["fraction"] < 1 and visibility[1]["fraction"] == 1, (label, visibility)
    report[label] = {"all_non_mouth_geometry_and_colours_unchanged": True,
                     "before_visibility": visibility[0], "after_visibility": visibility[1],
                     "surface": checks.awe_surface_contract(parts, label)}
    if seed in (1616, 1618):
        continue
    heads = [o for o in parts if o.get("face_part") or o.get("hair_part") or "headband" in o.name]
    if pose == "rower":
        sheets.transform(heads, Matrix.Rotation(math.pi, 4, "Z"))
    for mode in ("material", "wire"):
        ex.review_shots.run(objects=[o.name for o in heads], out=str(OUT / f"{label}_{mode}.png"),
                            views=["front", "right", "three_quarter"], mode=mode, res=480)
(OUT / "refinement_report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
print(json.dumps(report), flush=True)
