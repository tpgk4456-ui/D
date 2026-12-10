"""Focused geometry diagnostics plus staged FBX round-trip contract checks."""
import argparse
import json
from pathlib import Path
import random
import sys

import bpy
from mathutils import Vector

SCRIPT_DIR = Path(__file__).resolve().parent
sys.path.insert(0, str(SCRIPT_DIR))
sys.dont_write_bytecode = True
import characters as ch
import export_unity_assets as ex
import character_sheet as sheets


def diagnose(review_dir=None, expression=None):
    if review_dir:
        review_dir.mkdir(parents=True, exist_ok=True)
    for name in sheets.CAST:
        ex.reset()
        parts = sheets.build(name, expression)
        result = ex.qa_check.run(objects=[o.name for o in parts], profile="render", uv=False, eps=0.002, tol=0.01)
        print(json.dumps({"name": name, "stats": sheets.stats(parts), "qa": result}), flush=True)
        assert result["pass"], (name, result["errors"])
        if review_dir:
            for mode in ("random", "wire"):
                ex.review_shots.run(objects=[o.name for o in parts], out=str((review_dir / f"{name}_{mode}.png").resolve()),
                                    views=["front", "right", "three_quarter"], mode=mode, res=480)
    for side in (-1, 1):
        ex.reset()
        y = -0.82 if side < 0 else 0.69
        wood = ex.sc.swatches("Cedar", ex.sc.WOOD, ambient=0.12)
        parts = ex.sc.rower(side, y, (), wood, random.Random(1401), expression=expression or "smile")
        result = ex.qa_check.run(objects=[o.name for o in parts], profile="render", uv=False, eps=0.002, tol=0.01)
        print(json.dumps({"name": f"rower_{side}", "stats": sheets.stats(parts), "qa": result}), flush=True)
        assert result["pass"], (side, result["errors"])
        # Both hands use the same boat-space grip definition as the shaft.
        grip, blade = ex.sc.rower_oar(side, y)
        hands = [o for o in parts if "| clenched fist" in o.name]
        assert len(hands) == 2
        assert all(any((o.location - grip.lerp(blade, t)).length < 1e-5 for o in hands) for t in (0.06, 0.25))
        if review_dir:
            for mode in ("random", "wire"):
                ex.review_shots.run(objects=[o.name for o in parts], out=str((review_dir / f"rower_{side}_{mode}.png").resolve()),
                                    views=["front", "right", "three_quarter"], mode=mode, res=480)


def expression_geometry():
    """Expressions preserve triangle budgets, non-mouth topology and rigid parts."""
    report = {}
    for name in sheets.CAST:
        variants = {}
        faces = {}
        nonface_colours = {}
        for expression in ch.EXPRESSIONS:
            ex.reset()
            parts = sheets.build(name, expression)
            metrics = sheets.stats(parts)
            assert metrics["tris"] <= 3000 and metrics["face_tris"] <= 600, (name, metrics)
            mouth = next(o for o in parts if f"{expression} mouth wedge" in o.name)
            # Awe spends the same six triangles on an eight-corner face overlay
            # instead of a closed wedge. Every other part keeps exact topology.
            assert len(mouth.data.vertices) == (8 if expression == "awe" else 5), name
            assert tuple(len(p.vertices) for p in mouth.data.polygons) == (
                (3,) * 6 if expression == "awe" else (4, 3, 3, 3, 3)), name
            topology = [(len(o.data.vertices), tuple(len(p.vertices) for p in o.data.polygons),
                         o.get("character_part")) for o in parts if o != mouth]
            bpy.context.view_layer.update()
            body = [tuple(round(v, 6) for v in o.matrix_world @ vert.co)
                    for o in parts if not o.get("face_part") for vert in o.data.vertices]
            nonface_colours[expression] = [tuple(p.material_index for p in o.data.polygons)
                                           for o in parts if not o.get("face_part")]
            variants[expression] = (topology, body, metrics)
            eyes = [o for o in parts if "dark oval eye" in o.name]
            brows = [o for o in parts if "thick brow wedge" in o.name]
            faces[expression] = {
                "mouth_width": mouth.dimensions.x, "mouth_height": mouth.dimensions.z,
                "eye_width": eyes[0].dimensions.x, "eye_height": eyes[0].dimensions.z,
                "brows": [[v.co.z for v in o.data.vertices] for o in brows],
            }
        basis = variants["smile"]
        assert all(v[:2] == basis[:2] for v in variants.values()), name
        assert all(v[2] == basis[2] for v in variants.values()), (name, variants)
        # Compare non-smiles: Peter's smile alone has a different tooth material.
        assert nonface_colours["awe"] == nonface_colours["afraid"], (name, "non-face colours")
        awe, afraid, worried = (faces[e] for e in ("awe", "afraid", "worried"))
        assert awe["mouth_height"] > afraid["mouth_height"] * 1.25, (name, faces)
        assert awe["mouth_height"] > awe["mouth_width"] * 1.5, (name, awe)
        assert awe["eye_height"] > worried["eye_height"] and awe["eye_width"] > worried["eye_width"], name
        for brow, concern in zip(awe["brows"], worried["brows"]):
            # Endpoints level, crest above both: reverence without the worry tilt.
            assert abs(brow[0] - brow[2]) < 1e-6 and brow[1] - brow[0] >= 0.010, (name, brow)
            assert (brow[0] + brow[2]) / 2 > (concern[0] + concern[1]) / 2 + 0.015, name
        report[name] = {"expressions": list(variants), **basis[2], "awe_readability": awe}
    return report


def roundtrip(folder, review_dir=None, expressions_only=False, baseline=None):
    results = {}
    previous = {"Barrel", "Boat_Boom", "Boat_Calm", "Boat_Storm", "Disciple_L", "Disciple_R", "Hills",
                "Jesus_Reaching", "Jesus_Standing", "Lakeshore", "Lightning", "MastFragment", "Plank",
                "Water_Dawn", "Water_Day", "Water_Storm", "Water_Storm_Boat", "WaveWall"}
    expressions = set(ex.EXPRESSION_MODELS)
    expected = expressions if expressions_only else previous | expressions | {
        "Peter_Standing", "Disciple_Standing_B", "Disciple_Standing_D", "BowSplash",
        "Oar_Prop", "Mooring_Stake", "Mooring_Knot", "Net_Pile", "Basket", "Crowd"}
    actual = {p.stem for p in (folder / "Models").glob("*.fbx")}
    assert expressions <= actual if expressions_only else actual == expected, (actual, expected)
    geometry = expression_geometry()
    paths = sorted((folder / "Models").glob("*.fbx"))
    for path in paths:
        if expressions_only and path.stem not in expressions:
            continue
        ex.reset()
        bpy.ops.import_scene.fbx(filepath=str(path.resolve()))
        meshes = ex.mesh_objects()
        bpy.context.view_layer.update()
        verts = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
        lo, hi = [min(v[i] for v in verts) for i in range(3)], [max(v[i] for v in verts) for i in range(3)]
        root = bpy.data.objects.get(path.stem)
        children = sorted(o.name for o in root.children) if root else []
        triangles = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
        item = dict(tris=triangles, children=children, bounds=[lo, hi],
                    colors=all(o.data.color_attributes.get("Col") is not None for o in meshes))
        if path.stem in expressions:
            item["mesh_contracts"] = {o.name: {
                "tris": sum(len(p.vertices) - 2 for p in o.data.polygons),
                "position": list(o.location), "rotation": list(o.rotation_euler), "scale": list(o.scale),
                "local_bounds": [[min(v.co[i] for v in o.data.vertices) for i in range(3)],
                                 [max(v.co[i] for v in o.data.vertices) for i in range(3)]],
            } for o in meshes}
        assert root and item["colors"], (path.stem, item)
        assert all(abs(v - 1) < 1e-5 for o in [root, *meshes] for v in o.scale), path.stem
        assert not bpy.data.actions and not any(o.type == "ARMATURE" for o in bpy.context.scene.objects), path.stem
        assert all(not o.data.materials and not o.data.uv_layers for o in meshes), path.stem
        if path.stem.startswith(("Disciple_L", "Disciple_R")):
            assert children == ["Arms", "Body"], item
            side = -1 if path.stem.split("_")[1] == "L" else 1
            y = -0.82 if side < 0 else 0.69
            pivot = bpy.data.objects["Arms"].matrix_world.translation
            assert (pivot - Vector((side * 0.80, y - 0.23, 1.20))).length < 1e-4, pivot
            item["arms_pivot_blender"] = list(pivot)
            head = bpy.data.objects["Head"].matrix_world.translation
            forward = bpy.data.objects["HeadForward"].matrix_world.translation - head
            cam_to_head = head - Vector((0, -4.15, 1.765))
            assert forward.normalized().dot(cam_to_head.normalized()) > 0.5
            assert cam_to_head.length >= 1.3 and triangles <= 3000
            item["head_distance"] = cam_to_head.length
            item["head_forward_blender"] = list(forward.normalized())
            item["arms_vertices"] = sorted(tuple(round(c, 5) for c in bpy.data.objects["Arms"].matrix_world @ v.co)
                                           for v in bpy.data.objects["Arms"].data.vertices)
        elif path.stem.startswith(("Jesus_", "Peter_", "Disciple_Standing")):
            assert children == ["Figure"] and triangles <= 3000, item
            assert abs(lo[2]) < 1e-4 and 1.70 < hi[2] < 1.81, item
            alphas = sorted({round(d.color[3], 2) for o in meshes for d in o.data.color_attributes["Col"].data})
            assert alphas == [0.45, 0.75, 1.0] if path.stem.startswith("Jesus") else alphas == [1.0], alphas
            item["vertex_alpha"] = alphas
        if path.stem == "BowSplash":
            assert root.location.length < 1e-5 and abs(lo[2]) < 1e-4, item
            assert triangles <= 1200, item
            alphas = sorted({round(d.color[3], 2) for o in meshes for d in o.data.color_attributes["Col"].data})
            assert 0.4 < min(alphas) < max(alphas) < 0.9, alphas
            item["vertex_opacity"] = alphas
        if review_dir and path.stem in ("BowSplash", "Lakeshore", "Boat_Boom"):
            review_dir.mkdir(parents=True, exist_ok=True)
            for mode in ("random", "wire"):
                ex.review_shots.run(objects=[o.name for o in meshes],
                                    out=str((review_dir / f"{path.stem}_{mode}.png").resolve()),
                                    views=["front", "right", "three_quarter"], mode=mode, res=480)
        results[path.stem] = item
    # Compare to the actual delivered originals, including exact oar/arm geometry and pivots.
    if expressions_only:
        originals = baseline or SCRIPT_DIR.parent / "vr_project/EyesOnTheLight/Assets/_Project/Art"
        for name, item in results.items():
            original = name.rsplit("_", 1)[0]
            ex.reset()
            bpy.ops.import_scene.fbx(filepath=str((originals / "Models" / f"{original}.fbx").resolve()))
            meshes = ex.mesh_objects()
            bpy.context.view_layer.update()
            triangles = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
            assert item["tris"] == triangles, (name, item["tris"], triangles)
            vertices = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
            bounds = [[min(v[i] for v in vertices) for i in range(3)],
                      [max(v[i] for v in vertices) for i in range(3)]]
            assert max(abs(a - b) for aa, bb in zip(item["bounds"], bounds) for a, b in zip(aa, bb)) < 1e-4, name
            assert set(item["mesh_contracts"]) == {o.name for o in meshes}, name
            for obj in meshes:
                contract = item["mesh_contracts"][obj.name]
                assert contract["tris"] == sum(len(p.vertices) - 2 for p in obj.data.polygons), (name, obj.name, "tris")
                for key, values in (("position", obj.location), ("rotation", obj.rotation_euler), ("scale", obj.scale)):
                    assert max(abs(a - b) for a, b in zip(contract[key], values)) < 1e-5, (name, obj.name, key)
                local_bounds = [[min(v.co[i] for v in obj.data.vertices) for i in range(3)],
                                [max(v.co[i] for v in obj.data.vertices) for i in range(3)]]
                assert max(abs(a - b) for aa, bb in zip(contract["local_bounds"], local_bounds)
                           for a, b in zip(aa, bb)) < 1e-4, (name, obj.name, "local bounds")
            if "arms_vertices" in item:
                arms = bpy.data.objects["Arms"]
                coordinates = sorted(tuple(round(c, 5) for c in arms.matrix_world @ v.co) for v in arms.data.vertices)
                assert item.pop("arms_vertices") == coordinates, name
            item["matches_original_topology_bounds_and_arms"] = True
    else:
        for item in results.values():
            item.pop("arms_vertices", None)
    (folder / "expression_geometry_report.json").write_text(json.dumps(geometry, indent=2), encoding="utf-8")
    (folder / "roundtrip_report.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
    print(json.dumps({"roundtrip": results}), flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--staging", type=Path)
    parser.add_argument("--review-dir", type=Path)
    parser.add_argument("--expressions-only", action="store_true")
    parser.add_argument("--baseline", type=Path, help="Original Art folder for expression topology/rig comparisons")
    parser.add_argument("--expression", choices=ch.EXPRESSIONS, help="Expression for source QA/review")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    roundtrip(args.staging, args.review_dir, args.expressions_only, args.baseline) if args.staging else diagnose(args.review_dir, args.expression)


if __name__ == "__main__":
    main()
