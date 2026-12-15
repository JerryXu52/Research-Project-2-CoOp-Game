"""
MEOW-MUNCH operated props, from TongLin's sketches (2026-12-14): the scalable "Meow" box, Rick's
bones (a tapered cone with joint balls), Polly's weight plate and the publish stage (a frame of bones
with a row of sharpened pencils behind it, like mountains).

Run (from anywhere):
    blender -b --factory-startup -P Blender/make_props.py

Same conventions as make_kit.py (flat colours, one palette texture, FBX per piece into
Assets/Art/Kit/Resources, Y up / -Z forward, transforms applied). The props have a palette of their
own (Textures/Kit_Props.png), department-independent, so the kit's textures and pieces are untouched.

Unit pieces (box body, tape, bone cone) fill the -0.5..0.5 box and are stretched by the game to the
part's size. Pieces that must not stretch (lettering, paw print, cat face, joint balls) are separate
and KitSkin keeps them at a fixed size. Everything is authored in Unity's directions: Unity +Z is Blender
+Y here, and decals face Unity's -Z, reading left to right along Unity's +X (Unity x = -Blender x, so
they are mirrored here on purpose). The export mirrors Blender Y, since the FBX lands in Unity as
(-x, z, -y) (see flip_depth).
"""
import bpy
import bmesh
import math
import os
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(HERE)
FBX_DIR = os.path.join(REPO, "Assets", "Art", "Kit", "Resources")
TEX_DIR = os.path.join(FBX_DIR, "Textures")
PREVIEW_DIR = os.path.join(HERE, "previews")

def hx(s):
    s = s.lstrip("#")
    return tuple(int(s[i:i + 2], 16) / 255.0 for i in (0, 2, 4))

def mix(a, b, t):
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))

INK, CREAM, CORAL = hx("21162E"), hx("FFF0DC"), hx("FF7A85")
PLUM_DEEP = hx("2A1D3A")

# colours picked from the sketches; coral stays "you can operate this"
COLOURS = {
    "box": hx("F47C7C"), "boxTop": mix(hx("F47C7C"), CREAM, 0.22), "boxDark": mix(hx("F47C7C"), INK, 0.3),
    "tape": hx("FAB36B"), "ink": INK, "cream": CREAM,
    "bone": hx("6C9CE6"), "boneDark": hx("355A93"),
    "pad": hx("F7A066"), "cross": hx("5D8FE0"), "corner": hx("F0768A"), "dot": hx("F48B93"),
    "butter": hx("FFD36E"), "mint": hx("7EE0B5"), "peri": hx("8FB8FF"), "wood": hx("EBC79B"),
    "ring": hx("E8666A"), "ringBlue": hx("5E95E6"),
}
ROLES = list(COLOURS.keys())          # up to 64 cells, 8 x 8
CELL, GRID = 8, 8
TEX = CELL * GRID

def uv_of(role):
    i = ROLES.index(role)
    return (((i % GRID) + 0.5) / GRID, ((i // GRID) + 0.5) / GRID)

def make_palette():
    img = bpy.data.images.new("Kit_Props", TEX, TEX, alpha=False)
    px = [0.0] * (TEX * TEX * 4)
    for i, role in enumerate(ROLES):
        r, g, b = COLOURS[role]
        cx, cy = i % GRID, i // GRID
        for y in range(cy * CELL, (cy + 1) * CELL):
            for x in range(cx * CELL, (cx + 1) * CELL):
                k = (y * TEX + x) * 4
                px[k:k + 4] = [r, g, b, 1.0]
    img.pixels = px
    img.filepath_raw = os.path.join(TEX_DIR, "Kit_Props.png")
    img.file_format = "PNG"
    img.save()
    return img

def euler(rot):
    return (Matrix.Rotation(math.radians(rot[2]), 4, "Z") @
            Matrix.Rotation(math.radians(rot[1]), 4, "Y") @
            Matrix.Rotation(math.radians(rot[0]), 4, "X"))

class Piece:
    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()

    def _finish(self, verts, role, top=None, bottom=None):
        for f in {f for v in verts for f in v.link_faces}:
            f.normal_update()
            f.material_index = ROLES.index(role)
            if top and f.normal.z > 0.7:
                f.material_index = ROLES.index(top)
            if bottom and f.normal.z < -0.7:
                f.material_index = ROLES.index(bottom)

    def box(self, size, center, role, top=None, bottom=None, rot=(0, 0, 0)):
        verts = bmesh.ops.create_cube(self.bm, size=1.0)["verts"]
        bmesh.ops.transform(self.bm, verts=verts, matrix=Matrix.Translation(center) @ euler(rot) @
                            Matrix.Diagonal((size[0], size[1], size[2], 1.0)))
        self._finish(verts, role, top, bottom)

    def cyl(self, r, h, center, role, seg=12, r2=None, rot=(0, 0, 0)):
        verts = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg,
                                      radius1=r, radius2=r if r2 is None else r2, depth=h)["verts"]
        bmesh.ops.transform(self.bm, verts=verts, matrix=Matrix.Translation(center) @ euler(rot))
        self._finish(verts, role)

    def ico(self, r, center, role, subd=2):
        verts = bmesh.ops.create_icosphere(self.bm, subdivisions=subd, radius=r)["verts"]
        bmesh.ops.transform(self.bm, verts=verts, matrix=Matrix.Translation(center))
        self._finish(verts, role)

    def solid(self, pts, faces, role):
        verts = [self.bm.verts.new(p) for p in pts]
        for f in faces:
            self.bm.faces.new([verts[i] for i in f])
        self._finish(verts, role)

    def loft(self, sections, role):
        """Closed tube through equal-length point rings (each a list of 3D points), capped at both ends."""
        n = len(sections[0])
        pts, faces = [], []
        for s in sections:
            pts += s
        for k in range(len(sections) - 1):
            a, b = k * n, (k + 1) * n
            faces += [(a + i, a + (i + 1) % n, b + (i + 1) % n, b + i) for i in range(n)]
        faces.append(tuple(reversed(range(n))))
        last = (len(sections) - 1) * n
        faces.append(tuple(range(last, last + n)))
        self.solid(pts, faces, role)

    def bar(self, a, b, r0, r1, role, seg=10):
        """A tapered round bar from a to b."""
        a, b = Vector(a), Vector(b)
        d = b - a
        verts = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg,
                                      radius1=r0, radius2=r1, depth=d.length)["verts"]
        rot = d.to_track_quat("Z", "Y").to_matrix().to_4x4()
        bmesh.ops.transform(self.bm, verts=verts, matrix=Matrix.Translation((a + b) / 2) @ rot)
        self._finish(verts, role)

    def torus(self, R, r, center, role, axis="Z", seg=32, ring=8):
        """A ring of major radius R and tube radius r around Blender's X, Y or Z axis."""
        pts, faces = [], []
        for i in range(seg):
            a = i / seg * 2 * math.pi
            for j in range(ring):
                b = j / ring * 2 * math.pi
                u, w, h = (R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a), r * math.sin(b)
                q = {"Z": (u, w, h), "X": (h, u, w), "Y": (u, h, w)}[axis]
                pts.append(tuple(center[k] + q[k] for k in range(3)))
        for i in range(seg):
            for j in range(ring):
                a, b = i * ring + j, i * ring + (j + 1) % ring
                c, d = ((i + 1) % seg) * ring + (j + 1) % ring, ((i + 1) % seg) * ring + j
                faces.append((a, b, c, d))
        self.solid(pts, faces, role)

    def flat(self, outline, role, thick=0.02):
        """A flat shape in Unity's XY plane, facing Unity -Z: Blender XZ plane, facing -Y, x mirrored."""
        n = len(outline)
        pts = [(-x, -thick / 2, y) for x, y in outline] + [(-x, thick / 2, y) for x, y in outline]
        faces = [tuple(range(n)), tuple(reversed(range(n, 2 * n)))]
        faces += [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)]
        self.solid(pts, faces, role)

    def to_object(self, material):
        bm = self.bm
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        uv = bm.loops.layers.uv.new("UVMap")
        for f in bm.faces:
            u = uv_of(ROLES[f.material_index])
            for loop in f.loops:
                loop[uv].uv = u
            f.material_index = 0
            f.smooth = False
        mesh = bpy.data.meshes.new(self.name)
        bm.to_mesh(mesh)
        bm.free()
        mesh.materials.append(material)
        obj = bpy.data.objects.new(self.name, mesh)
        props_collection().objects.link(obj)
        return obj

def props_collection():
    c = bpy.data.collections.get("Props")
    if not c:
        c = bpy.data.collections.new("Props")
        bpy.context.scene.collection.children.link(c)
    return c

def circle(r, n=20, cx=0.0, cy=0.0, sx=1.0, sy=1.0):
    return [(cx + math.cos(i / n * 2 * math.pi) * r * sx, cy + math.sin(i / n * 2 * math.pi) * r * sy) for i in range(n)]

def squircle(r, n=24, p=4.0):
    out = []
    for i in range(n):
        a = i / n * 2 * math.pi
        c, s = math.cos(a), math.sin(a)
        out.append((r * math.copysign(abs(c) ** (2 / p), c), r * math.copysign(abs(s) ** (2 / p), s)))
    return out

# ------------------------------------------------------------------ the "Meow" box (Modeling's scale boxes and columns)
def box_body():
    p = Piece("Kit_MeowBox_Body")                                # unit cube; the game stretches it
    p.box((1, 1, 1), (0, 0, 0), "box", top="boxTop", bottom="boxDark")
    return p

def box_tape():
    p = Piece("Kit_MeowBox_Tape")                                # a band over the top, front and back;
    p.box((1, 1.012, 1.012), (0, 0, 0), "tape")                  # the game keeps it 0.32 m wide
    return p

def box_paw():
    p = Piece("Kit_MeowBox_Paw")                                 # 1 m tall paw print
    p.flat(circle(0.3, 22, 0, -0.18, 1.1, 0.9), "ink")
    for (x, y, r) in ((-0.33, 0.2, 0.13), (0, 0.34, 0.14), (0.33, 0.2, 0.13)):
        p.flat(circle(r, 16, x, y), "ink")
    return p

def box_cat():
    p = Piece("Kit_MeowBox_Cat")                                 # 1 m cat face: head, ears, eyes, whiskers
    head = circle(0.38, 26, 0, -0.06, 1.15, 0.92)
    p.flat(head, "ink")
    p.flat([(-0.42, 0.12), (-0.36, 0.48), (-0.12, 0.26)], "ink")
    p.flat([(0.42, 0.12), (0.36, 0.48), (0.12, 0.26)], "ink")
    for x in (-0.17, 0.17):                                      # cream eyes just in front of the face
        pts = circle(0.07, 12, x, 0.0, 0.8, 1.2)
        p.solid([(-px, -0.02, py) for px, py in pts], [tuple(range(len(pts)))], "cream")
    for y, a in ((-0.1, 10), (-0.18, -10)):                       # whiskers
        for side in (-1, 1):
            x0 = side * 0.42
            x1 = side * 0.7
            p.flat([(x0, y - 0.015), (x1, y + side * 0 + math.tan(math.radians(a)) * 0.28 - 0.015),
                    (x1, y + math.tan(math.radians(a)) * 0.28 + 0.015), (x0, y + 0.015)], "ink", thick=0.015)
    return p

def box_meow():
    """'Meow' in Blender's built-in font, slanted like the sketch's handwriting; 1 m wide."""
    curve = bpy.data.curves.new("MeowText", type="FONT")
    curve.body = "Meow"
    curve.extrude = 0.01
    curve.shear = 0.25
    curve.align_x = "CENTER"
    curve.align_y = "CENTER"
    ob = bpy.data.objects.new("MeowText", curve)
    bpy.context.scene.collection.objects.link(ob)
    deps = bpy.context.evaluated_depsgraph_get()
    mesh = bpy.data.meshes.new_from_object(ob.evaluated_get(deps))
    bpy.data.objects.remove(ob)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    xs = [v.co.x for v in bm.verts]; ys = [v.co.y for v in bm.verts]
    w = max(xs) - min(xs); cx = (max(xs) + min(xs)) / 2; cy = (max(ys) + min(ys)) / 2
    for v in bm.verts:                                           # text lies in XY, extruded in Z:
        x, y, z = (v.co.x - cx) / w, (v.co.y - cy) / w, v.co.z / w
        v.co = Vector((-x, z - 0.02, y))                         # stand it in XZ facing -Y, mirrored for Unity
    p = Piece("Kit_MeowBox_Meow")
    p.bm.free()
    p.bm = bm
    for f in bm.faces:
        f.material_index = ROLES.index("ink")
    return p

# ------------------------------------------------------------------ Rick's bones (Rigging)
def bone_cone(name, segments):
    """Unit box: along +Y (Unity +Z) from the head at -0.5 to the tip at +0.5, flat walkable top at z = 0.5.
    'segments' cones in a row for the spine; KitSkin puts the joint balls between them."""
    p = Piece(name)
    n = 20
    for s in range(segments):
        y0 = -0.5 + s / segments
        y1 = -0.5 + (s + 1) / segments
        sections = []
        for k in range(7):
            t = k / 6
            y = y0 + (y1 - y0) * t
            if segments == 1:
                r = 0.5 - 0.3 * t
                zc = 0.5 - r                                     # hangs under a flat top line
            else:
                r = 0.5 - 0.12 * t                               # vertebrae: a gentle taper, centred
                zc = 0.0
            ring = squircle(r, n, 2.6)
            sections.append([(x, y, zc + z) for x, z in ring])
        p.loft(sections, "bone")
    return p

def bone_ball():
    p = Piece("Kit_Bone_Ball")                                   # 1 m ball; the game sizes each joint
    p.ico(0.5, (0, 0, 0), "boneDark", subd=2)
    return p

# ------------------------------------------------------------------ Polly's weight plate (Rigging), real metres
def plate_pad():
    p = Piece("Kit_Plate_Pad")                                   # pivot at the floor, 1.7 m square
    p.box((1.7, 1.7, 0.1), (0, 0, 0.05), "pad")
    for a in (0, 90):                                            # the blue pin cross
        p.box((0.9, 0.16, 0.03), (0, 0, 0.115), "cross", rot=(0, 0, a))
    for sx in (-1, 1):                                           # pink corner brackets, just outside
        for sy in (-1, 1):
            p.box((0.42, 0.12, 0.08), (sx * 0.71, sy * 0.91, 0.04), "corner")
            p.box((0.12, 0.42, 0.08), (sx * 0.91, sy * 0.71, 0.04), "corner")
    return p

def plate_dot():
    p = Piece("Kit_Plate_Dot")                                   # the floating weight marker, 0.44 m
    p.ico(0.22, (0, 0, 0), "dot", subd=2)
    return p

# ------------------------------------------------------------------ the publish stage, real metres
def publish_stage():
    """Jerry's pad stays (it glows when the deliverable is ready). This is its frame and backdrop:
    three bones with joint balls instead of the bare posts, and a row of sharpened pencils behind
    the pad like a mountain range. Pivot on the floor at the pad's centre, players come from Unity -Z."""
    p = Piece("Kit_Publish_Stage")
    H, X = 2.8, 2.1
    p.bar((-X, 0, 0.1), (-X, 0, H), 0.2, 0.11, "bone")           # posts: wide at the floor
    p.bar((X, 0, 0.1), (X, 0, H), 0.2, 0.11, "bone")
    p.bar((-X, 0, H), (X, 0, H), 0.16, 0.1, "bone")              # top bone
    for x, z, r in ((-X, 0.12, 0.26), (X, 0.12, 0.26), (-X, H, 0.24), (X, H, 0.2)):
        p.ico(r, (x, 0, z), "boneDark")
    pencils = [(-1.85, 1.3, "box"), (-1.45, 1.9, "butter"), (-1.05, 1.5, "mint"), (-0.65, 2.3, "peri"),
               (-0.25, 1.7, "tape"), (0.2, 2.1, "box"), (0.6, 1.4, "mint"), (1.0, 2.4, "butter"),
               (1.4, 1.6, "peri"), (1.82, 1.2, "tape")]
    for i, (x, h, role) in enumerate(pencils):
        y = 1.78 + (0.08 if i % 2 else -0.04)          # just behind the pad (it reaches z = 1.6)
        body = h - 0.45
        p.cyl(0.17, body, (x, y, body / 2), role, seg=6)              # hexagonal pencil
        p.cyl(0.17, 0.33, (x, y, body + 0.165), "wood", seg=6, r2=0.06)   # sharpened wood
        p.cyl(0.06, 0.12, (x, y, body + 0.39), "ink", seg=6, r2=0.0)      # lead
    p.box((4.2, 0.36, 0.06), (0, 1.78, 0.03), "boneDark")         # the rail the pencils stand in
    return p

# ------------------------------------------------------------------ Rick's rig controls (Rigging, Rendering dials)
def control_gizmo():
    """Blender's rotate gizmo as the control widget: a red ring lying flat (the turn Rick makes) and a
    blue ring standing along the pointer, a red up axis, a blue pointer axis with an arrow tip at Unity
    +Z (where Jerry's pointer points) and an ink dot in the middle. Pivot at the centre, real metres."""
    p = Piece("Kit_Control_Gizmo")
    c = 0.22                                                          # sits a little above the post's cap
    p.torus(0.62, 0.05, (0, 0, c), "ring", axis="Z")                  # flat red ring, 1.3 m across like Jerry's
    p.torus(0.46, 0.04, (0, 0, c), "ringBlue", axis="Y")              # upright blue ring facing the pointer
    p.bar((0, 0, c - 0.2), (0, 0, c + 0.9), 0.035, 0.035, "ring", seg=8)    # red up axis
    p.bar((-0.8, 0, c), (0.8, 0, c), 0.035, 0.035, "ringBlue", seg=8)       # blue cross axis, like the sketch
    p.bar((0, 0, c), (0, 0.72, c), 0.045, 0.045, "ring", seg=8)       # the pointer (Unity +Z)
    p.cyl(0.11, 0.24, (0, 0.84, c), "ring", seg=10, r2=0.0, rot=(-90, 0, 0))   # arrow tip
    p.ico(0.13, (0, 0, c), "ink", subd=2)                            # the dot in the middle
    return p

def control_post():
    p = Piece("Kit_Control_Post")                                    # pivot on the floor, 1 m tall
    p.cyl(0.19, 0.9, (0, 0, 0.45), "boneDark", seg=14)
    p.cyl(0.23, 0.08, (0, 0, 0.04), "boneDark", seg=14)              # foot
    p.cyl(0.21, 0.1, (0, 0, 0.92), "bone", seg=14)                   # cap
    return p

PIECES = [box_body, box_tape, box_paw, box_cat, box_meow,
          lambda: bone_cone("Kit_Bone_Cone", 1), lambda: bone_cone("Kit_Bone_Spine", 4), bone_ball,
          plate_pad, plate_dot, publish_stage, control_gizmo, control_post]

# ------------------------------------------------------------------ material, export, preview
def props_material(img):
    m = bpy.data.materials.new("Kit_Props")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.interpolation = "Closest"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 1.0
    return m

def flip_depth(mesh):
    """Mirror Blender Y in place. The FBX export with -Z forward / Y up lands in Unity as
    (x, y, z) = (-x_b, z_b, -y_b), but the pieces are authored as if Unity z = +y_b; mirroring Y
    just for the export puts the backdrop behind the pad, the bone heads at the pivot and the gizmo's
    arrow along +Z (PLAYTEST note, 2026-12-15: the pencils stood in front of the publish pad)."""
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.scale(bm, vec=(1, -1, 1), verts=bm.verts)
    bmesh.ops.reverse_faces(bm, faces=bm.faces)                  # keep the faces facing out
    bm.to_mesh(mesh)
    bm.free()

def export_fbx(obj):
    flip_depth(obj.data)
    try:
        return _export_fbx(obj)
    finally:
        flip_depth(obj.data)                                      # back again for the preview

def _export_fbx(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    path = os.path.join(FBX_DIR, obj.name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP")
    return path

def size_of(obj):
    vs = [v.co for v in obj.data.vertices]
    return tuple(max(c[i] for c in vs) - min(c[i] for c in vs) for i in range(3))

def preview(objs):
    """Each prop roughly as the game uses it, on a plum floor, viewed like the game's camera."""
    col = bpy.data.collections.new("Preview")
    bpy.context.scene.collection.children.link(col)
    P = {o.name: o for o in objs}
    def put(name, loc, scale=(1, 1, 1), rot=(0, 0, 0)):
        o = P[name].copy(); o.data = P[name].data
        o.location = loc; o.scale = scale; o.rotation_euler = tuple(math.radians(a) for a in rot)
        col.objects.link(o)
        return o
    # Meow boxes: a 2 m cube and a 2 x 5 x 2 column (Blender: x, y depth, z up); decals on the -X face
    # (Unity +X), tape across x = 0. Decals here are placed by hand the way KitSkin places them.
    for (cx, w, h) in ((-7.5, 2.0, 2.0), (-4.5, 2.0, 4.0)):
        put("Kit_MeowBox_Body", (cx, 0, h / 2), (w, w, h))
        put("Kit_MeowBox_Tape", (cx, 0, h / 2), (0.32, w, h))
        side = cx + w / 2 + 0.012                                 # the face toward the preview camera
        # scale x -1: decals are mirrored for Unity, so un-mirror them for this (Blender-handed) preview
        put("Kit_MeowBox_Meow", (side, 0, h * 0.5), (-0.78, 0.78, 0.78), (0, 0, 90))
        put("Kit_MeowBox_Paw", (side, w * 0.3, h - 0.32), (-0.34, 0.34, 0.34), (0, 0, 90))
        put("Kit_MeowBox_Cat", (side, -w * 0.3, 0.3), (-0.34, 0.34, 0.34), (0, 0, 90))
    # bones: a 5 x 2.5 leg bone and the 8 x 3 spine, with their joint balls
    put("Kit_Bone_Cone", (-1, 0, 0.25), (2.5, 5, 0.5))
    put("Kit_Bone_Ball", (-1, -2.5, 0.25), (1.0, 1.0, 1.0))
    put("Kit_Bone_Ball", (-1, 2.5, 0.12), (0.7, 0.7, 0.7))
    put("Kit_Bone_Spine", (2.5, 0, 0.25), (3, 8, 0.5))
    for i in range(5):
        r = 1.0 if i == 0 else 0.8
        put("Kit_Bone_Ball", (2.5, -4 + i * 2, 0.25), (r, r, r))
    put("Kit_Plate_Pad", (6, -2.5, 0))
    put("Kit_Plate_Dot", (6, -2.5, 2.0))
    put("Kit_Publish_Stage", (6.5, 2.5, 0))
    put("Kit_Control_Post", (9.5, -2.5, 0))
    put("Kit_Control_Gizmo", (9.5, -2.5, 1.1), rot=(0, 0, 35))
    floor = bpy.data.meshes.new("Floor")
    bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=12); bm.to_mesh(floor); bm.free()
    fo = bpy.data.objects.new("Floor", floor); col.objects.link(fo)
    fm = bpy.data.materials.new("PreviewFloor"); fm.use_nodes = True
    fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*[c ** 2.2 for c in hx("4A3560")], 1)
    floor.materials.append(fm)

    sc = bpy.context.scene
    # Cycles on the CPU with Freestyle ink lines, so the preview also renders on machines without a GPU
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 24
    sc.cycles.use_denoising = False
    sc.render.use_freestyle = True
    sc.render.line_thickness_mode = "ABSOLUTE"
    sc.render.line_thickness = 1.6
    ls = sc.view_layers[0].freestyle_settings.linesets.new("Ink")
    ls.select_by_visibility = True
    ls.linestyle.color = INK
    sc.world = sc.world or bpy.data.worlds.new("World")
    sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (*[c ** 2.2 for c in PLUM_DEEP], 1)
    bg.inputs[1].default_value = 1.0
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(40), math.radians(15), math.radians(-30))
    col.objects.link(sun)
    fill = bpy.data.objects.new("Fill", bpy.data.lights.new("Fill", "SUN"))
    fill.data.energy = 1.2
    fill.rotation_euler = (math.radians(-60), 0, math.radians(150))
    col.objects.link(fill)
    sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 1400, 875
    cam_data = bpy.data.cameras.new("Cam"); cam_data.type = "ORTHO"; cam_data.ortho_scale = 21
    cam = bpy.data.objects.new("Cam", cam_data); sc.collection.objects.link(cam)
    cam.location = (10.5, -14, 12); cam.rotation_euler = (math.radians(52), 0, math.radians(28))
    sc.camera = cam
    sc.render.filepath = os.path.join(PREVIEW_DIR, "props.png")
    bpy.ops.render.render(write_still=True)

def main():
    for d in (FBX_DIR, TEX_DIR, PREVIEW_DIR):
        os.makedirs(d, exist_ok=True)
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    img = make_palette()
    mat = props_material(img)
    objs = []
    for fn in PIECES:
        o = fn().to_object(mat)
        objs.append(o)
        sx, sy, sz = size_of(o)
        print("PROPS  %-20s %.2f x %.2f x %.2f  -> %s" % (o.name, sx, sy, sz, os.path.basename(export_fbx(o))))
    props_collection().hide_render = True
    preview(objs)
    img.filepath = os.path.join(TEX_DIR, "Kit_Props.png")
    img.reload()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "props.blend"))
    print("PROPS DONE:", len(objs))

if __name__ == "__main__":
    main()
