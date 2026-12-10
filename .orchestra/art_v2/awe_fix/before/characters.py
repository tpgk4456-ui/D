"""Faceted, metre-scale Eyes on the Light characters; front is Blender -Y.

Builders return their mesh parts. ``character_part`` separates the two rigid
rower animation pieces without relying on generated Blender object names.
Materials deliberately use scene_concepts helpers for the vertex-colour baker.
"""

import math

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

import scene_concepts as sc
from island_gen import mesh_object


PALETTE = dict(cream="F5E6C8", blue="2E8FD0", teal="5E9E98", coral="E05A4B",
               wood="A0612F", hair="6B4434", skin="E8B48A", skin_shadow="C98E68", olive="7E8B3E",
               navy="3E5A8C", mustard="C9A13B", grey="93918B", eyes="35251F")


def palette(name, color, *, emission=None, darken=1.0):
    """Five flat face shades, centred on the specified sRGB hex (±6%)."""
    base = [int(color[i:i + 2], 16) for i in (0, 2, 4)]
    colors = ["".join(f"{max(0, min(255, round(c * darken * f))):02X}" for c in base)
              for f in (0.94, 0.97, 1.0, 1.03, 1.06)]
    if emission is not None:
        return [sc.glow(f"{name} {i}", c, emission) for i, c in enumerate(colors)]
    return sc.swatches(name, colors, roughness=0.94)


class Figure:
    def __init__(self, name, location, rng, *, darken=1.0, radiant=False):
        self.name, self.location, self.rng = name, Vector(location), rng
        self.parts = []
        self.mats = {key: palette(f"{name} {key}", color, darken=darken,
                                 emission=(1.1 if key in ("skin", "skin_shadow", "cream") else
                                           0.5 if key == "blue" else None) if radiant else None)
                     for key, color in PALETTE.items()}
        self.mats["white"] = sc.swatches(f"{name} eye glints", ("FFF9EA",))

    def add(self, obj, part="Body"):
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bm.to_mesh(obj.data)
        bm.free()
        obj.name = f"{self.name} | {obj.name}"
        obj["character_part"] = part
        obj.location += self.location
        self.parts.append(obj)
        return obj

    def blob(self, name, p, scale, mat, sub=1, part="Body"):
        obj = sc.ico(name, p, scale, self.mats[mat], self.rng, sub)
        if mat == "skin":
            first = len(obj.data.materials)
            for shade in self.mats["skin_shadow"]:
                obj.data.materials.append(shade)
            for face in obj.data.polygons:
                if face.normal.z < -0.48:
                    face.material_index = first + self.rng.randrange(len(self.mats["skin_shadow"]))
        return self.add(obj, part)

    def rings(self, name, sections, mat, sides=12, part="Body"):
        return self.add(sc.tint_faces(sc.rings(name, sections, sides, self.mats[mat]), self.rng), part)

    def tube(self, name, a, b, ra, rb, mat, part="Body", sides=8):
        return self.add(sc.tint_faces(sc.spar(name, a, b, ra, rb, self.mats[mat], sides), self.rng), part)

    def sheet(self, name, vertices, faces, mat, part="Body"):
        return self.add(sc.tint_faces(mesh_object(name, vertices, faces, self.mats[mat]), self.rng), part)

    def ribbon(self, name, points, widths, mat, *, depth=0.022):
        """Closed, faceted cloth strip with overlapping attachment at its ends."""
        verts = []
        for p, w in zip(points, widths):
            x, y, z = p
            verts.extend(((x - w, y - depth, z), (x + w, y - depth, z),
                          (x - w, y + depth, z), (x + w, y + depth, z)))
        faces = [(0, 2, 3, 1)]
        for row in range(len(points) - 1):
            a, b = row * 4, (row + 1) * 4
            faces.extend(((a, a + 1, b + 1), (a, b + 1, b), (a + 2, b + 2, b + 3, a + 3),
                          (a, b, b + 2, a + 2), (a + 1, a + 3, b + 3, b + 1)))
        a = len(verts) - 4
        faces.append((a, a + 1, a + 3, a + 2))
        return self.sheet(name, verts, faces, mat)


def _sandals(f, *, seated=False):
    for side in (-1, 1):
        x, y = side * 0.17, -0.31 if seated else -0.045
        # Both sole caps lie exactly on the feet-centre pivot plane.
        f.rings("sandal sole", [(x, y, 0, 0.105, 0.171), (x, y, 0.041, 0.108, 0.174)], "wood", 8)
        f.blob("large foot", (x, y - 0.012, 0.075), (0.098, 0.151, 0.060), "skin", 2)
        f.tube("sandal strap", (x - 0.086, y - 0.035, 0.106),
               (x + 0.086, y - 0.035, 0.106), 0.023, 0.023, "wood", sides=6)
        if seated:
            f.tube("bent shin", (x, -0.34, 0.44), (x, y + 0.045, 0.09), 0.10, 0.07, "cream")
        else:
            f.tube("short leg", (x, 0, 0.39), (x, y + 0.045, 0.09), 0.083, 0.073, "skin")


def _body(f, mat, *, hem=0.15, width=0.30, seated=False):
    _sandals(f, seated=seated)
    if seated:
        return f.rings("seated tunic", [(0, -0.24, 0.42, 0.29, 0.25),
                                        (0, -0.15, 0.64, 0.32, 0.32),
                                        (0, 0.10, 0.84, 0.26, 0.22),
                                        (0, 0.20, 1.20, width, 0.19),
                                        (0, 0.22, 1.30, 0.12, 0.13)], mat)
    return f.rings("wide robe hem and tunic", [(0, 0, hem, 0.36, 0.235),
                                               (0, 0, 0.40, 0.35, 0.24),
                                               (0, 0, 0.87, 0.25, 0.18),
                                               (0, 0, 1.22, width, 0.19),
                                               (0, 0, 1.34, 0.16, 0.135)], mat)


def _belt(f, mat="wood", *, rope=False, y=0, z=0.88):
    if rope:
        for dz in (-0.019, 0.015):
            # Two twisted strands, faceted rather than texture based.
            points = [Vector((0.256 * math.cos(i * math.tau / 16),
                              y + 0.192 * math.sin(i * math.tau / 16),
                              z + dz + 0.008 * math.sin(i * math.pi / 2))) for i in range(17)]
            for a, b in zip(points, points[1:]):
                f.tube("twisted rope belt", a, b, 0.018, 0.018, mat, sides=5)
        f.blob("front rope knot", (0.035, y - 0.20, z), (0.052, 0.043, 0.055), mat)
        for s in (-1, 1):
            f.tube("rope knot tails", (0.035, y - 0.20, z),
                   (0.035 + s * 0.055, y - 0.22, z - 0.16), 0.018, 0.012, mat, sides=5)
    else:
        f.rings("brown cloth belt", [(0, y, z - 0.034, 0.259, 0.191),
                                     (0, y, z + 0.034, 0.260, 0.192)], mat)
        f.ribbon("hanging belt end", [(-0.06, y - 0.19, z), (-0.08, y - 0.22, z - 0.25)],
                 (0.032, 0.028), mat)


EXPRESSIONS = ("smile", "worried", "afraid", "awe", "calm")


def _face(f, *, kind, center=(0, 0, 1.535), grey=False, turban=False, headband=False, cover_back=False, expression="smile"):
    if expression not in EXPRESSIONS:
        raise ValueError(f"Unknown expression: {expression}")
    c = Vector(center)
    f.tube("neck", c + Vector((0, 0, -0.23)), c + Vector((0, 0, -0.11)), 0.09, 0.10, "skin")
    face_start = len(f.parts)
    head = f.blob("head 0.34m", c, (0.202, 0.176, 0.17), "skin", 2)
    # Surface-conforming features remain attached on the faceted head.
    verts = [Vector(tuple(v.co[i] * head.scale[i] for i in range(3))) + c for v in head.data.vertices]
    surface = BVHTree.FromPolygons(verts, [p.vertices[:] for p in head.data.polygons])

    def front(x, z):
        hit = surface.ray_cast(c + Vector((x, -1, z)), Vector((0, 1, 0)))[0]
        return hit.y if hit else c.y - 0.15

    eye_height = dict(smile=0.023, worried=0.028, afraid=0.034, awe=0.033, calm=0.022)[expression]
    eye_width = 0.033 if expression == "awe" else 0.031
    glint = 0.011 if expression == "awe" else 0.008
    for s in (-1, 1):
        f.blob("ear", c + Vector((s * 0.185, 0, -0.012)), (0.041, 0.045, 0.061), "skin")
        eye_y = front(s * 0.070, 0.012)
        f.blob("dark oval eye", (c.x + s * 0.070, eye_y - 0.006, c.z + 0.012),
               (eye_width, 0.014, eye_height), "eyes")
        f.blob("white eye highlight", (c.x + s * 0.070 - 0.008, eye_y - 0.018, c.z + 0.020),
               (glint, 0.005, glint), "white")
        # Reuse five-vertex brow wedges; inner corners rise with concern.
        x, z = c.x + s * 0.071, c.z + 0.064
        yy = front(s * 0.071, 0.064)
        tilt = -s * 0.008 if kind == "jesus" else s * 0.009
        if expression != "smile":
            z = c.z + dict(worried=0.050, afraid=0.059, awe=0.057, calm=0.054)[expression]
            tilt = -s * dict(worried=0.015, afraid=0.004, awe=0.006, calm=0.002)[expression]
        brow = [(x - 0.041, yy - 0.006, z - tilt),
                (x + 0.041, yy - 0.006, z + tilt),
                (x + 0.032, yy - 0.010, z + 0.019 + tilt),
                (x - 0.030, yy - 0.010, z + 0.019 - tilt),
                (x, yy + 0.022, z + 0.006)]
        if expression == "awe":
            # A tapered arch, with BOTH ends level: no anxious inner-up angle.
            # Reuse the four front corners + buried tip (six triangles). Keep
            # the headband/turban intact and place the arch just below its hem.
            tip, peak, underside = ((0.067, 0.078, 0.059) if headband or turban
                                    else (0.071, 0.088, 0.062))
            brow = [(x - 0.043, yy, c.z + tip), (x, yy, c.z + peak),
                    (x + 0.043, yy, c.z + tip), (x, yy, c.z + underside),
                    (x, yy + 0.022, c.z + underside)]
        if expression != "smile":
            # Follow the faceted forehead so lifted brows remain attached.
            brow = [(bx, front(bx - c.x, bz - c.z) + (0.022 if i == 4 else -0.009), bz)
                    for i, (bx, _, bz) in enumerate(brow)]
        f.sheet("thick brow wedge", brow,
                [(0, 1, 2, 3), (0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)], "grey" if grey else "hair")
    f.blob("round nose", c + Vector((0, -0.178, -0.015)), (0.040, 0.047, 0.040), "skin")
    hair = "grey" if grey else "hair"
    # Rounded or angular beard chunks, overlapping each other and the cheeks.
    beard = []
    for x, yy, z, sx, sz in ((-0.105, -0.107, -0.078, 0.070, 0.084),
                              (0.105, -0.107, -0.078, 0.070, 0.084),
                              (-0.045, -0.106, -0.138, 0.084, 0.070),
                              (0.045, -0.106, -0.138, 0.084, 0.070)):
        if kind == "peter":
            sz *= 1.20
        beard.append(f.blob("chunk beard", c + Vector((x, yy, z)), (sx, 0.080, sz), hair,
                            2 if kind == "jesus" else 1))
    # Every expression keeps the original mouth budget of six triangles.
    z = c.z - 0.092
    mouth_y = c.y - 0.178
    if expression == "awe":
        # A relaxed vertical opening, taller than afraid's little diamond "o".
        # Reuse the hidden wedge-side triangles for clipped, soft corners.
        # The face overlay follows the beard instead of hovering in front of it.
        z, mouth_y = c.z - 0.100, c.y - 0.192
    profiles = {
        "smile": ((-0.063, 0.020), (0.063, 0.020), (0.037, -0.018), (-0.030, -0.018)),
        "worried": ((-0.046, -0.002), (0.046, -0.002), (0.043, -0.013), (-0.043, -0.013)),
        "afraid": ((0, 0.034), (0.031, 0), (0, -0.037), (-0.031, 0)),
        "awe": ((-0.014, 0.045), (0.014, 0.045), (0.026, 0.031), (0.026, -0.029),
                (0.013, -0.050), (-0.013, -0.050), (-0.026, -0.029), (-0.026, 0.031)),
        "calm": ((-0.047, 0.005), (0.047, 0.007), (0.025, -0.003), (-0.028, -0.004)),
    }
    mouth = [(c.x + x, mouth_y - (0.008 if i > 1 and expression != "awe" else 0), z + dz)
             for i, (x, dz) in enumerate(profiles[expression])]
    if expression == "awe":
        bpy.context.view_layer.update()
        support_verts, support_faces = [], []
        for obj in [head, *beard]:
            start = len(support_verts)
            support_verts.extend(obj.matrix_world @ v.co - f.location for v in obj.data.vertices)
            support_faces.extend(tuple(start + i for i in p.vertices) for p in obj.data.polygons)
        support = BVHTree.FromPolygons(support_verts, support_faces)
        mouth = [(mx, support.ray_cast(Vector((mx, c.y - 1, mz)), Vector((0, 1, 0)))[0].y - 0.004, mz)
                 for mx, _, mz in mouth]
        mouth_faces = [(0, i, i + 1) for i in range(1, 7)]
    else:
        mouth.append((c.x, mouth_y + 0.046, z))
        mouth_faces = [(0, 1, 2, 3), (0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)]
    if expression == "awe":
        obj = mesh_object("awe mouth wedge", mouth, mouth_faces, f.mats["eyes"])
        # Match the old quad's paired triangles and four side-face swatches.
        # Five random draws preserve all subsequent hair/garment facet colours.
        for group in ((0, 1), (2,), (3,), (4,), (5,)):
            shade = f.rng.randrange(len(f.mats["eyes"]))
            for index in group:
                obj.data.polygons[index].material_index = shade
        f.add(obj)
    else:
        f.sheet(f"{expression} mouth wedge", mouth, mouth_faces, "eyes")
    if kind == "peter":
        # Keep the tooth inset's topology; tuck it inside the beard for non-smiles.
        inset = 0 if expression == "smile" else 0.055
        f.ribbon("teeth in open smile" if expression == "smile" else "hidden lip inset",
                 [(c.x, mouth_y - 0.002 + inset, z + 0.016),
                  (c.x, mouth_y - 0.006 + inset, z + 0.004)],
                 (0.045, 0.039), "white" if expression == "smile" else hair, depth=0.003)
    for part in f.parts[face_start:]:
        part["face_part"] = True
    hair_start = len(f.parts)
    if kind == "jesus":
        f.blob("back of shoulder length hair", c + Vector((0, 0.101, -0.045)), (0.211, 0.131, 0.230), hair, 2)
        for s in (-1, 1):
            f.blob("centre parted crown", c + Vector((s * 0.094, 0.015, 0.147)), (0.120, 0.154, 0.080), hair, 2)
            f.blob("wavy temple lock", c + Vector((s * 0.181, 0.018, 0.014)), (0.069, 0.135, 0.146), hair, 2)
            f.blob("shoulder length wave", c + Vector((s * 0.191, 0.053, -0.134)), (0.073, 0.121, 0.114), hair, 2)
    elif turban:
        f.blob("turban crown", c + Vector((0, 0.025, 0.139)), (0.220, 0.186, 0.110), "cream", 2)
        for dz, dx in ((0.085, -0.020), (0.133, 0.018)):
            f.rings("turban folded wrap", [(c.x + dx, c.y, c.z + dz, 0.217, 0.181),
                                            (c.x + dx, c.y, c.z + dz + 0.046, 0.207, 0.179)], "cream")
        f.ribbon("turban trailing cloth", [(c.x + 0.18, c.y + 0.07, c.z + 0.10),
                                           (c.x + 0.17, c.y + 0.16, c.z - 0.20)], (0.055, 0.042), "cream")
    else:
        f.blob("curly hair cap", c + Vector((0, 0.052, 0.100)), (0.208, 0.168, 0.117), hair)
        for i in range(8 if kind == "peter" else 6):
            angle = i * math.tau / (8 if kind == "peter" else 6)
            f.blob("thick curl chunk", c + Vector((0.163 * math.cos(angle),
                                                   0.131 * math.sin(angle) + 0.012,
                                                   0.125 + 0.022 * (i % 2))),
                   (0.085, 0.078, 0.078), hair)
        if kind == "peter" or cover_back:
            # Overlapping curls follow the rear hemisphere from crown to nape.
            # Front is -Y: leave the face and ears readable, cover the exposed +Y scalp.
            for z, radius, size in ((0.070, 0.153, 0.094),
                                    (-0.025, 0.174, 0.094),
                                    (-0.112, 0.137, 0.083)):
                for i in range(7):
                    angle = math.radians(-8 + i * 196 / 6)
                    curl = f.blob("back and side curl", c + Vector((radius * math.cos(angle),
                                                                    0.018 + radius * math.sin(angle),
                                                                    z + 0.006 * (i % 2))),
                                  (size, size * 0.87, size), hair)
                    # Break parallel ico faces at overlapping seams (and keep the curls irregular).
                    curl.rotation_euler = (0.06 * (i % 3 - 1), 0.09 * math.sin(angle * 1.3),
                                           0.11 * (i % 2 - 0.5))
    for part in f.parts[hair_start:]:
        part["hair_part"] = True


def _arm(f, shoulder, elbow, hand, cloth, *, fist=False, reaching=False, rolled=False, shading=False):
    shoulder, elbow, hand = map(Vector, (shoulder, elbow, hand))
    before = set(bpy.context.scene.objects)
    cuff = shoulder.lerp(elbow, 0.96) if rolled else elbow.lerp(hand, 0.73)
    sc.sleeve(shoulder, elbow if not rolled else shoulder.lerp(elbow, 0.60), cuff, f.mats[cloth][:4])
    for o in set(bpy.context.scene.objects) - before:
        f.add(sc.tint_faces(o, f.rng), "Arms")
    if rolled:
        f.tube("exposed forearm", elbow, hand, 0.079, 0.060, "skin", "Arms")
        f.tube("rolled cuff", shoulder.lerp(elbow, 0.87), elbow, 0.122, 0.119, cloth, "Arms")
    else:
        f.tube("wrist", cuff.lerp(hand, 0.50), hand, 0.053, 0.055, "skin", "Arms")
    scale = ((0.119, 0.042, 0.052) if shading else (0.092, 0.081, 0.086) if fist else
             ((0.078, 0.116, 0.043) if reaching else (0.075, 0.039, 0.109)))
    f.blob("clenched fist" if fist else "open palm forward", hand, scale, "skin", 2, "Arms")
    side = -1 if hand.x < 0 else 1
    f.blob("thumb", hand + Vector((-side * 0.060, -0.012, 0.018)),
           (0.034, 0.041, 0.056), "skin", 1, "Arms")


def jesus(location, rng, *, reaching, expression="calm"):
    f = Figure("Jesus Reaching" if reaching else "Jesus Standing", location, rng, radiant=True)
    _body(f, "cream")
    _belt(f)
    # Left shoulder = +X for a figure facing -Y. One continuous diagonal front drape.
    f.ribbon("sea blue diagonal mantle", [(0.22, -0.073, 1.33), (0.16, -0.216, 1.23),
                                          (-0.01, -0.220, 1.04), (-0.19, -0.223, 0.84),
                                          (-0.22, -0.260, 0.57), (-0.17, -0.273, 0.37)],
             (0.125, 0.123, 0.120, 0.102, 0.117, 0.13), "blue")
    # Back cape widens below the shoulder into a visibly blue silhouette.
    f.ribbon("wide blue mantle down back", [(0.18, 0.080, 1.35), (0.10, 0.200, 1.23),
                                             (0, 0.208, 1.04), (0, 0.215, 0.82),
                                             (0.015, 0.259, 0.53), (0.02, 0.255, 0.26)],
             (0.17, 0.27, 0.275, 0.285, 0.31, 0.305), "blue")
    poses = [((-0.27, 0, 1.25), (-0.38, -0.30, 1.17), (-0.43, -0.72, 1.18)),
             ((0.27, 0, 1.25), (0.40, -0.015, 1.04), (0.47, -0.10, 0.86))] if reaching else [
                 ((s * 0.27, 0, 1.25), (s * 0.40, -0.035, 1.08), (s * 0.51, -0.16, 0.96)) for s in (-1, 1)]
    for i, pose in enumerate(poses):
        _arm(f, *pose, "cream", reaching=reaching and i == 0)
    _face(f, kind="jesus", expression=expression)
    sc.halo("Soft gold halo", Vector(location) + Vector((0, 0.53, 1.54)),
            0.77 if reaching else 1.52, "FFF1D6", 0.26 if reaching else 0.38)
    return f.parts


def peter(location, rng, *, expression="smile"):
    f = Figure("Peter", location, rng)
    _body(f, "teal", hem=0.40, width=0.34)
    # Open leather vest: back panel and two broad front lapels.
    f.ribbon("leather vest back", [(0, 0.10, 1.31), (0, 0.207, 1.19), (0, 0.192, 0.91)],
             (0.27, 0.32, 0.245), "wood")
    for s in (-1, 1):
        f.ribbon("leather vest front", [(s * 0.19, -0.08, 1.31), (s * 0.21, -0.185, 1.18),
                                        (s * 0.155, -0.193, 0.94)], (0.105, 0.102, 0.095), "wood")
        _arm(f, (s * 0.31, 0, 1.24), (s * 0.46, -0.04, 1.04), (s * 0.45, -0.22, 0.94),
             "teal", fist=True, rolled=True)
    _belt(f, "cream", rope=True)
    _face(f, kind="peter", expression=expression)
    return f.parts


def disciple(variant, location, rng, *, pose, expression="smile"):
    if variant not in ("A", "B", "C", "D") or pose not in ("standing", "rower"):
        raise ValueError("Expected variant A..D and pose standing/rower")
    seated = pose == "rower"
    f = Figure(f"Disciple {variant}", location, rng, darken=0.85 if seated else 1.0)
    cloth = dict(A="coral", B="olive", C="navy", D="mustard")[variant]
    _body(f, cloth if seated else "navy" if variant == "C" else "cream", seated=seated)
    if seated:
        if variant != "C":
            f.ribbon("cream inset under outer garment", [(0, 0.10, 1.285), (0, 0.0, 1.17),
                                                          (0, -0.09, 0.91)], (0.07, 0.07, 0.065), "cream", depth=0.014)
    else:
        # Open outer coat leaves a cream inset visible in front.
        f.ribbon("outer coat back", [(0, 0.10, 1.33), (0, 0.235, 1.22), (0, 0.237, 0.90),
                                     (0, 0.286, 0.30)], (0.16, 0.29, 0.26, 0.32), cloth)
        for s in (-1, 1):
            f.ribbon("outer coat front", [(s * 0.18, -0.08, 1.32), (s * 0.20, -0.191, 1.19),
                                          (s * 0.18, -0.195, 0.86), (s * 0.235, -0.240, 0.29)],
                     (0.105, 0.11, 0.09, 0.105), cloth)
    if variant == "C":
        _belt(f, "cream", rope=True, y=0.09 if seated else 0)
    elif not seated:
        _belt(f)
    center = (0, 0.26, 1.46) if seated else (0, 0, 1.535)
    _face(f, kind="disciple", center=center, grey=variant == "B", turban=variant == "D", headband=variant == "A", cover_back=seated, expression=expression)
    if variant == "A":
        cy, cz = center[1], center[2]
        f.rings("cream headband", [(0, cy + 0.002, cz + 0.079, 0.207, 0.178),
                                   (0, cy + 0.002, cz + 0.119, 0.209, 0.182)], "cream")
    if seated:
        # Standing figures face -Y. Seated bodies face the +Y bow, around their seat
        # datum; the oar and hands are authored separately in that same boat frame.
        bpy.context.view_layer.update()
        turn = Matrix.Translation(f.location) @ Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Translation(-f.location)
        for part in f.parts:
            part.matrix_world = turn @ part.matrix_world
        side = -1 if variant == "C" else 1
        grip, blade = sc.rower_oar(side, 0)
        for shift, t in ((-0.14, 0.06), (0.20, 0.25)):
            shoulder = Vector((shift, -0.23, 1.20))
            hand = grip.lerp(blade, t) - Vector((side * 0.80, 0, 0))
            elbow = (shoulder + hand) / 2 + Vector((-math.copysign(0.15, shift), 0.06, -0.18))
            _arm(f, shoulder, elbow, hand, cloth, fist=True)
    else:
        poses = {
            "A": [((-0.27, 0, 1.25), (-0.37, -0.26, 1.12), (-0.38, -0.52, 1.11)),
                  ((0.27, 0, 1.25), (0.39, -0.20, 1.08), (0.36, -0.46, 1.06))],
            "B": [((s * 0.27, 0, 1.25), (s * 0.32, -0.10, 1.01), (s * 0.056, -0.29, 0.98)) for s in (-1, 1)],
            "C": [((-0.27, 0, 1.25), (-0.33, -0.20, 1.04), (0.22, -0.26, 1.17)),
                  ((0.27, 0, 1.25), (0.34, -0.16, 1.07), (-0.20, -0.28, 1.12))],
            "D": [((-0.27, 0, 1.25), (-0.37, -0.05, 1.02), (-0.40, -0.13, 0.84)),
                  ((0.27, 0, 1.25), (0.43, -0.12, 1.45), (0.06, -0.24, 1.68))],
        }[variant]
        for i, p in enumerate(poses):
            _arm(f, *p, cloth, shading=variant == "D" and i == 1)
    return f.parts
