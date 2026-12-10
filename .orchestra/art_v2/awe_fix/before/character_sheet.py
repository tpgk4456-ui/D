"""Render labelled front/side/back sheets and a cast/face contact sheet in EEVEE."""

import argparse
import json
import math
from pathlib import Path
import random
import sys

import bpy
from mathutils import Matrix, Vector

SCRIPT_DIR = Path(__file__).resolve().parent
sys.path.insert(0, str(SCRIPT_DIR))
sys.dont_write_bytecode = True

import characters as ch
import scene_concepts as sc


CAST = ("jesus_standing", "jesus_reaching", "peter", "disciple_a", "disciple_b", "disciple_c", "disciple_d")
TITLES = {"jesus_standing": "JESUS / WELCOME", "jesus_reaching": "JESUS / REACHING", "peter": "PETER / BOLD",
          "disciple_a": "A / CORAL", "disciple_b": "B / ELDER", "disciple_c": "C / NAVY", "disciple_d": "D / YOUNGEST"}


def build(name, expression=None):
    rng = random.Random(1500 + CAST.index(name))
    if name.startswith("jesus"):
        parts = ch.jesus((0, 0, 0), rng, reaching=name.endswith("reaching"), expression=expression or "calm")
        for o in list(bpy.context.scene.objects):
            if o.name.startswith("Soft gold halo"):
                bpy.data.objects.remove(o, do_unlink=True)
    elif name == "peter":
        parts = ch.peter((0, 0, 0), rng, expression=expression or "smile")
    else:
        parts = ch.disciple(name[-1].upper(), (0, 0, 0), rng, pose="standing", expression=expression or "smile")
    return parts


def setup(width, target_z):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 40
    scene.render.resolution_x, scene.render.resolution_y = 1800, 900
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    scene.view_settings.view_transform = "Khronos PBR Neutral"
    world = bpy.data.worlds.new("Warm grey studio")
    scene.world = world
    world.node_tree.nodes.get("Background").inputs["Color"].default_value = (0.19, 0.17, 0.15, 1)
    world.node_tree.nodes.get("Background").inputs["Strength"].default_value = 0.7
    sc.light("Soft key", "AREA", (-3, -4, 6), (0, 0, 1), 650, "FFF1DF", 5)
    sc.light("Soft fill", "AREA", (4, -2, 4), (0, 0, 1), 420, "E3EDFF", 5)
    sc.light("Shoulder rim", "AREA", (0, 3, 5), (0, 0, 1), 480, "FFF6E8", 4)
    sc.camera(scene, (0, -15, target_z), (0, 0, target_z), 50)
    scene.camera.data.type = "ORTHO"
    scene.camera.data.ortho_scale = width
    floor = sc.swatches("Studio ground", ("79716A",))[0]
    sc.block("Studio floor", (0, 0, -0.026), (30, 20, 0.05), floor)
    return scene


def label(text, x, z, size=0.12):
    curve = bpy.data.curves.new("Label", "FONT")
    curve.body, curve.align_x, curve.size = text, "CENTER", size
    obj = bpy.data.objects.new(text, curve)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = (x, -1.5, z)
    obj.rotation_euler = (math.pi / 2, 0, 0)
    curve.materials.append(sc.glow("Studio label", "F5E6C8", 1))


def transform(parts, matrix):
    bpy.context.view_layer.update()
    for part in parts:
        part.matrix_world = matrix @ part.matrix_world


def stats(parts):
    return {"tris": sum(len(p.vertices) - 2 for o in parts for p in o.data.polygons),
            "face_tris": sum(len(p.vertices) - 2 for o in parts if o.get("face_part") for p in o.data.polygons)}


def render(scene, path):
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def turnaround(name, out):
    scene = setup(6.1, 1.08)
    result = None
    for x, angle, view in ((-1.9, 0, "FRONT / -Y"), (0, math.pi / 2, "SIDE"), (1.9, math.pi, "BACK")):
        parts = build(name)
        result = stats(parts)
        assert result["tris"] <= 3000 and result["face_tris"] <= 600, (name, result)
        transform(parts, Matrix.Translation((x, 0, 0)) @ Matrix.Rotation(angle, 4, "Z"))
        label(view, x, -0.22, 0.115)
    label(TITLES[name], 0, 2.30, 0.17)
    render(scene, out / f"turnaround_{name}.png")
    return result


def combined(out):
    scene = setup(12.0, 1.5)
    bpy.data.objects.remove(bpy.data.objects["Studio floor"], do_unlink=True)
    for i, name in enumerate(CAST):
        x = (i - 3) * 1.60
        parts = build(name)
        transform(parts, Matrix.Translation((x, 0, 1.30)))
        label(TITLES[name], x, 1.06, 0.10)
    label("EYES ON THE LIGHT / CHARACTER CAST", 0, 3.57, 0.19)
    for name, x in (("jesus_standing", -1.8), ("peter", 1.8)):
        all_parts = build(name)
        head = [p for p in all_parts if p.get("face_part") or p.get("hair_part")]
        for p in all_parts:
            if p not in head:
                bpy.data.objects.remove(p, do_unlink=True)
        transform(head, Matrix.Translation((x, -0.3, 0.42)) @ Matrix.Scale(2.65, 4)
                  @ Matrix.Rotation(math.radians(-22), 4, "Z") @ Matrix.Translation((0, 0, -1.535)))
        label("JESUS / KIND" if name.startswith("jesus") else "PETER / EARNEST", x, -0.40, 0.13)
    render(scene, out / "character_sheet.png")


def expressions(out):
    scene = setup(7.2, 0)
    scene.render.resolution_x, scene.render.resolution_y = 2400, 3300
    # Portrait output uses the vertical orthographic extent; retain 7.2 m width.
    scene.camera.data.ortho_scale = 7.2 * 3300 / 2400
    scene.view_settings.view_transform = "Standard"
    bpy.data.objects.remove(bpy.data.objects["Studio floor"], do_unlink=True)
    cells = [(f"disciple_{variant.lower()}", expr, col, row)
             for row, variant in enumerate("ABCD")
             for col, expr in enumerate(("smile", "worried", "afraid", "awe"))]
    cells += [(f"rower_{variant}", expr, col, row)
              for row, variant in enumerate(("c", "a"), start=4)
              for col, expr in enumerate(("smile", "worried", "afraid", "awe"))]
    cells += [("jesus_standing", "calm", 0, 6), ("jesus_reaching", "calm", 1, 6),
              ("peter", "afraid", 2, 6)]
    for name, expr, col, row in cells:
        rower = name.startswith("rower_")
        parts = (ch.disciple(name[-1].upper(), (0, 0, 0), random.Random(1401), pose="rower", expression=expr)
                 if rower else build(name, expr))
        head = [p for p in parts if p.get("face_part") or p.get("hair_part")
                or "headband" in p.name]
        for p in parts:
            if p not in head:
                bpy.data.objects.remove(p, do_unlink=True)
        x, z = (col - 1.5) * 1.7, 4.1 - row * 1.35
        center = (Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Translation((0, 0.26, -1.46))
                  if rower else Matrix.Translation((0, 0, -1.535)))
        transform(head, Matrix.Translation((x, 0, z)) @ Matrix.Scale(2.4, 4)
                  @ center)
        label(f"{name.replace('disciple_', '').replace('jesus_', 'JESUS ' ).upper()} / {expr.upper()}",
              x, z - 0.66, 0.10)
    render(scene, out / "expressions_sheet.png")
    # Render the review copy from the same scene, so both stay reproducible.
    scene.render.resolution_percentage = 50
    render(scene, out / "expressions_sheet_review.png")


def expressions_distance(out):
    """Native-size faces: ~4 m, 100-degree vertical FOV, 1440-pixel view.

    The orthographic comparison preserves that central-view pixel density for
    every cell. No enlargement: the 0.34 m head is about 51 pixels tall.
    """
    pixels_per_metre = 1440 / (2 * 4 * math.tan(math.radians(100) / 2))
    scene = setup(1024 / pixels_per_metre, 1.55)
    scene.render.resolution_x, scene.render.resolution_y = 1024, 240
    scene.view_settings.view_transform = "Standard"
    bpy.data.objects.remove(bpy.data.objects["Studio floor"], do_unlink=True)
    for col, expr in enumerate(("smile", "worried", "afraid", "awe")):
        parts = ch.disciple("C", (0, 0, 0), random.Random(1401), pose="rower", expression=expr)
        head = [p for p in parts if p.get("face_part") or p.get("hair_part")]
        for part in parts:
            if part not in head:
                bpy.data.objects.remove(part, do_unlink=True)
        x = (col - 1.5) * 1.6
        transform(head, Matrix.Translation((x, -0.26, 0.075)) @ Matrix.Rotation(math.pi, 4, "Z"))
        label(expr.upper(), x, 1.05, 0.12)
    label("EXPRESSION DISTANCE CHECK / ROWER C", 0, 2.13, 0.14)
    label("~4 m equivalent / 51 px face / native pixels / same lighting", 0, 1.96, 0.09)
    render(scene, out / "expressions_distance.png")
    (out / "expressions_distance.json").write_text(json.dumps({
        "distance_metres": 4, "reference_vertical_fov_degrees": 100,
        "reference_view_height_pixels": 1440, "head_height_metres": 0.34,
        "head_height_pixels": round(0.34 * pixels_per_metre, 2),
        "image_pixels": [1024, 240], "character": "rower_c", "enlarged": False,
        "projection": "orthographic comparison at reference central-view pixel density",
    }, indent=2), encoding="utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out-dir", type=Path, required=True)
    parser.add_argument("--expressions-only", action="store_true")
    parser.add_argument("--distance-only", action="store_true")
    parser.add_argument("--only", default="", help="One cast name, useful while reviewing")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    out = args.out_dir.resolve()
    out.mkdir(parents=True, exist_ok=True)
    if args.distance_only:
        expressions_distance(out)
        return
    if args.expressions_only:
        expressions(out)
        expressions_distance(out)
        return
    report = {name: turnaround(name, out) for name in CAST if not args.only or name == args.only}
    if not args.only:
        combined(out)
        expressions(out)
        expressions_distance(out)
        (out / "character_metrics.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps({"characters": report}), flush=True)


if __name__ == "__main__":
    main()
