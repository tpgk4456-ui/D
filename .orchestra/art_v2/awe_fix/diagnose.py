"""Reproduce the face patch with expressions swapped between sheet columns."""
import json
from pathlib import Path
import sys

import bpy
from mathutils import Matrix

ROOT = Path(__file__).resolve().parents[5]
sys.path.insert(0, str(ROOT / "lowpoly_reels"))
import character_sheet as sheets

out = Path(__file__).resolve().parent
scene = sheets.setup(7.2, 0)
scene.render.resolution_x, scene.render.resolution_y = 1200, 1650
scene.camera.data.ortho_scale = 9.9
scene.view_settings.view_transform = "Standard"
bpy.data.objects.remove(bpy.data.objects["Studio floor"], do_unlink=True)
snapshots = {}
for col, expr in enumerate(("awe", "smile", "awe", "smile")):
    parts = sheets.build("disciple_a", expr)
    bpy.context.view_layer.update()
    snapshots[expr] = {p.name.split(" | ")[1].split(".")[0]: {
        "vertices": [list(v.co) for v in p.data.vertices],
        "transform": [list(row) for row in p.matrix_world],
        "materials": [list(p.data.materials[f.material_index].diffuse_color) for f in p.data.polygons],
    } for p in parts if "head 0.34m" in p.name or "cream headband" in p.name}
    head = [p for p in parts if p.get("face_part") or p.get("hair_part") or "headband" in p.name]
    for p in parts:
        if p not in head:
            bpy.data.objects.remove(p, do_unlink=True)
    x = (col - 1.5) * 1.7
    sheets.transform(head, Matrix.Translation((x, 0, 4.1)) @ Matrix.Scale(2.4, 4)
                     @ Matrix.Translation((0, 0, -1.535)))
    sheets.label("LIGHT POSITION TEST / " + expr.upper(), x, 3.44, 0.08)
sheets.render(scene, out / "patch_swapped_columns.png")
(out / "patch_source_comparison.json").write_text(json.dumps(snapshots, indent=2))
print("A head/headband identical:", snapshots["awe"] == snapshots["smile"], flush=True)
