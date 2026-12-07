"""
MEOW-MUNCH set kit: builds every modular set piece and department prop, the palette textures,
exports one FBX per piece for Unity, saves kit.blend and renders a preview per department.

Run (from anywhere):
    blender -b --factory-startup -P Blender/make_kit.py

Everything is generated, so rebuilding after a change is that one command.
Change colours in DEPARTMENTS / BASE below; change shapes in the piece_* functions.

Conventions (match Kit.cs):
- 1 m grid. Floor pieces have their pivot at the centre of the TOP face (top at y = 0 in Unity).
- Z up in Blender; exported Y up / -Z forward with transforms applied, so pieces import
  at scale 1 with zero rotation.
- Low-poly, flat-shaded. Every face samples one flat cell of a shared palette texture
  (Kit_<Department>.png): swapping the texture re-colours a whole department.
- No outlines are baked in: the game adds its ink outline (InkOutline) at placement.
"""
import bpy
import bmesh
import math
import os
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(HERE)
FBX_DIR = os.path.join(REPO, "Assets", "Art", "Kit", "Resources")   # Resources: KitSkin loads them at runtime
TEX_DIR = os.path.join(FBX_DIR, "Textures")
PREVIEW_DIR = os.path.join(HERE, "previews")

# ------------------------------------------------------------------ palette
def hx(s):
    s = s.lstrip("#")
    return tuple(int(s[i:i + 2], 16) / 255.0 for i in (0, 2, 4))

def mix(a, b, t):
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))

# poster colours, same values as Palette.cs
INK, PLUM, PLUM_DEEP = hx("21162E"), hx("4A3560"), hx("2A1D3A")
LAVENDER, CREAM, CORAL = hx("A58ED0"), hx("FFF0DC"), hx("FF7A85")
MINT, BUTTER, PERI = hx("7EE0B5"), hx("FFD36E"), hx("8FB8FF")
BONE, LIGHT = hx("B7C8EE"), hx("FFE2B0")

# cell order in the palette texture (4 x 4 cells)
ROLES = ["top", "side", "dark", "accent",
         "accentDark", "ink", "cream", "axisX",
         "axisY", "axisZ", "butter", "bone",
         "light", "mint", "peri", "plumDeep"]

BASE = {"ink": INK, "cream": CREAM, "axisX": CORAL, "axisY": MINT, "axisZ": PERI,
        "butter": BUTTER, "bone": BONE, "light": LIGHT, "mint": MINT, "peri": PERI,
        "plumDeep": PLUM_DEEP}

DEPARTMENTS = {
    "GettingStarted": hx("A58ED0"),
    "Modeling": hx("A8D672"),        # sage green: coral stays reserved for operable parts
    "Rigging": hx("B7C8EE"),
    "Animation": hx("FFD36E"),
    "Lighting": hx("FFE2B0"),
    "Rendering": hx("7EE0B5"),
}

def department_colours(name):
    accent = DEPARTMENTS[name]
    c = dict(BASE)
    c["accent"] = accent
    c["accentDark"] = mix(accent, INK, 0.35)
    # same mix as LevelDressing.cs, so kit pieces and dressed grey-box match in every department
    c["top"] = mix(CREAM, accent, 0.28)
    c["side"] = mix(LAVENDER, accent, 0.50)
    c["dark"] = mix(PLUM, accent, 0.25)
    return c

CELL, GRID = 8, 4
TEX = CELL * GRID   # 32 x 32 px

def uv_of(role):
    i = ROLES.index(role)
    cx, cy = i % GRID, i // GRID
    return ((cx + 0.5) / GRID, (cy + 0.5) / GRID)

def make_palette_image(dept):
    cols = department_colours(dept)
    name = "Kit_" + dept
    img = bpy.data.images.get(name) or bpy.data.images.new(name, TEX, TEX, alpha=False)
    px = [0.0] * (TEX * TEX * 4)
    for i, role in enumerate(ROLES):
        r, g, b = cols[role]
        cx, cy = i % GRID, i // GRID
        for y in range(cy * CELL, (cy + 1) * CELL):
            for x in range(cx * CELL, (cx + 1) * CELL):
                k = (y * TEX + x) * 4
                px[k:k + 4] = [r, g, b, 1.0]
    img.pixels = px
    img.filepath_raw = os.path.join(TEX_DIR, name + ".png")
    img.file_format = "PNG"
    img.save()
    return img

# ------------------------------------------------------------------ mesh builder
class Piece:
    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()

    def _finish(self, verts, role, top_role=None):
        faces = list({f for v in verts for f in v.link_faces})
        for f in faces:
            f.normal_update()
            f.material_index = ROLES.index(role)
            if top_role and f.normal.z > 0.7:
                f.material_index = ROLES.index(top_role)
        return faces

    def box(self, size, center, role, top=None, rot=(0, 0, 0)):
        verts = bmesh.ops.create_cube(self.bm, size=1.0)["verts"]
        m = (Matrix.Translation(center) @ euler(rot) @
             Matrix.Diagonal((size[0], size[1], size[2], 1.0)))
        bmesh.ops.transform(self.bm, matrix=m, verts=verts)
        return self._finish(verts, role, top)

    def cyl(self, r, h, center, role, seg=8, r2=None, rot=(0, 0, 0), top=None):
        verts = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg,
                                      radius1=r, radius2=r if r2 is None else r2, depth=h)["verts"]
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation(center) @ euler(rot), verts=verts)
        return self._finish(verts, role, top)

    def ico(self, r, center, role, subd=1):
        verts = bmesh.ops.create_icosphere(self.bm, subdivisions=subd, radius=r)["verts"]
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation(center), verts=verts)
        return self._finish(verts, role)

    def solid(self, pts, faces_idx, role, top=None):
        verts = [self.bm.verts.new(p) for p in pts]
        for f in faces_idx:
            self.bm.faces.new([verts[i] for i in f])
        return self._finish(verts, role, top)

    def ring(self, radius, thick, center, roles, seg=12, rot=(0, 0, 0), gap=0.0):
        """A ring of short boxes in the XY plane (then rotated); roles cycle per segment."""
        m = Matrix.Translation(center) @ euler(rot)
        length = 2 * math.pi * radius / seg * (1.0 - gap)
        for i in range(seg):
            a = (i + 0.5) / seg * 2 * math.pi
            p = Vector((math.cos(a) * radius, math.sin(a) * radius, 0))
            verts = bmesh.ops.create_cube(self.bm, size=1.0)["verts"]
            local = (Matrix.Translation(p) @ Matrix.Rotation(a + math.pi / 2, 4, "Z") @
                     Matrix.Diagonal((length, thick, thick, 1.0)))
            bmesh.ops.transform(self.bm, matrix=m @ local, verts=verts)
            self._finish(verts, roles[i % len(roles)])

    def bar(self, a, b, thick, role):
        """A square bar from point a to point b."""
        a, b = Vector(a), Vector(b)
        d = b - a
        verts = bmesh.ops.create_cube(self.bm, size=1.0)["verts"]
        rot = d.to_track_quat("Z", "Y").to_matrix().to_4x4()
        m = Matrix.Translation((a + b) / 2) @ rot @ Matrix.Diagonal((thick, thick, d.length, 1.0))
        bmesh.ops.transform(self.bm, matrix=m, verts=verts)
        return self._finish(verts, role)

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
        kit_collection().objects.link(obj)
        return obj

def euler(rot):
    return (Matrix.Rotation(math.radians(rot[2]), 4, "Z") @
            Matrix.Rotation(math.radians(rot[1]), 4, "Y") @
            Matrix.Rotation(math.radians(rot[0]), 4, "X"))

def kit_collection():
    c = bpy.data.collections.get("Kit")
    if not c:
        c = bpy.data.collections.new("Kit")
        bpy.context.scene.collection.children.link(c)
    return c

# ------------------------------------------------------------------ set pieces (1 m grid)
def piece_floor_2x2():
    p = Piece("Kit_Floor_2x2")                    # 2 x 2 tile, 0.5 thick, top at 0
    p.box((2, 2, 0.5), (0, 0, -0.25), "side", top="top")
    return p

def piece_floor_edge():
    p = Piece("Kit_Floor_Edge_2")                 # goes on the +Y side of a floor tile
    p.box((2, 0.25, 0.12), (0, 0.125, 0.06), "accent", top="accent")      # lip trim
    p.box((2, 0.40, 0.50), (0, 0.20, -0.25), "side", top="top")
    p.box((2, 0.25, 0.60), (0, 0.125, -0.80), "dark")                    # step under the lip
    return p

def piece_floor_corner():
    p = Piece("Kit_Floor_Corner")                 # outer corner at +X +Y
    p.box((0.25, 0.25, 0.12), (0.125, 0.125, 0.06), "accent")
    p.box((0.40, 0.40, 0.50), (0.20, 0.20, -0.25), "side", top="top")
    p.box((0.25, 0.25, 0.60), (0.125, 0.125, -0.80), "dark")
    return p

def piece_underside():
    p = Piece("Kit_Underside_1x1")                # 1 x 1 footprint: scale x/z to the slab in Unity
    y = 0.0
    for k, h, role in ((0.82, 1.1, "side"), (0.58, 1.1, "dark"), (0.32, 0.9, "dark")):
        p.box((k, k, h), (0, 0, y - h / 2), role)
        y -= h
    return p

def piece_ramp():
    p = Piece("Kit_Ramp_2x2")                     # 2 wide (X), 2 long (Y), rises 1 m towards +Y
    pts = [(-1, -1, 0), (1, -1, 0), (1, 1, 0), (-1, 1, 0), (-1, 1, 1), (1, 1, 1)]
    faces = [(0, 3, 2, 1), (0, 1, 5, 4), (1, 2, 5), (3, 0, 4), (2, 3, 4, 5)]
    p.solid(pts, faces, "side", top="top")
    for x in (-0.95, 0.95):                       # side rails of the ramp
        p.bar((x, -1, 0.05), (x, 1, 1.05), 0.1, "accent")
    return p

def piece_pillar():
    p = Piece("Kit_Pillar_3")                     # 1 x 1, 3 m tall, stands on y = 0
    p.box((1.0, 1.0, 0.25), (0, 0, 0.125), "dark")
    p.box((0.7, 0.7, 2.5), (0, 0, 1.5), "side")
    p.box((1.1, 1.1, 0.25), (0, 0, 2.875), "accentDark", top="accent")
    return p

def piece_rail():
    p = Piece("Kit_Rail_2")                       # 2 m rail along X, stands on y = 0
    for x in (-0.9, 0.9):
        p.cyl(0.09, 0.9, (x, 0, 0.45), "dark")
        p.ico(0.13, (x, 0, 0.95), "accent")
    p.box((2.0, 0.12, 0.12), (0, 0, 0.8), "accentDark")
    p.box((2.0, 0.08, 0.08), (0, 0, 0.4), "dark")
    return p

def piece_wall():
    p = Piece("Kit_Wall_2x3")                     # 2 wide, 3 tall, 0.3 thick, stands on y = 0
    p.box((2.0, 0.3, 2.8), (0, 0, 1.4), "side")
    p.box((2.1, 0.4, 0.2), (0, 0, 2.9), "accentDark", top="accent")
    p.box((1.4, 0.05, 1.6), (0, -0.16, 1.5), "accentDark")                # inset panel
    return p

# ------------------------------------------------------------------ department props (Blender's own vocabulary)
def prop_gizmo():                                  # Modeling: the move gizmo, ~2.4 m
    p = Piece("Prop_Gizmo")
    p.ico(0.22, (0, 0, 0), "cream")
    for axis, role in (((1, 0, 0), "axisX"), ((0, 1, 0), "axisY"), ((0, 0, 1), "axisZ")):
        tip = Vector(axis) * 1.8
        p.bar((0, 0, 0), tip, 0.09, role)
        rot = {"axisX": (0, 90, 0), "axisY": (-90, 0, 0), "axisZ": (0, 0, 0)}[role]
        p.cyl(0.22, 0.5, tip + Vector(axis) * 0.25, role, seg=8, r2=0.0, rot=rot)
    return p

def prop_cursor():                                 # Getting Started: the 3D cursor
    p = Piece("Prop_Cursor3D")
    p.ring(0.9, 0.12, (0, 0, 0), ["axisX", "cream"], seg=16, rot=(90, 0, 0))
    for a, b in (((-1.5, 0, 0), (-0.6, 0, 0)), ((0.6, 0, 0), (1.5, 0, 0)),
                 ((0, 0, -1.5), (0, 0, -0.6)), ((0, 0, 0.6), (0, 0, 1.5))):
        p.bar(a, b, 0.06, "ink")
    return p

def prop_wire_cube():                              # Modeling: wireframe with vertex dots
    p = Piece("Prop_WireCube")
    s = 0.9
    corners = [Vector((x, y, z)) for x in (-s, s) for y in (-s, s) for z in (-s, s)]
    for i, a in enumerate(corners):
        for b in corners[i + 1:]:
            if sum(1 for k in range(3) if a[k] != b[k]) == 1:
                p.bar(a, b, 0.05, "ink")
        p.box((0.16, 0.16, 0.16), a, "accent")
    return p

def prop_bone():                                   # Rigging: octahedral bone, 2 m
    p = Piece("Prop_Bone")
    L, w, k = 2.0, 0.28, 0.2
    pts = [(0, 0, 0), (-w, -w, L * k), (w, -w, L * k), (w, w, L * k), (-w, w, L * k), (0, 0, L)]
    faces = [(0, 2, 1), (0, 3, 2), (0, 4, 3), (0, 1, 4), (5, 1, 2), (5, 2, 3), (5, 3, 4), (5, 4, 1)]
    p.solid(pts, faces, "bone")
    p.ico(0.12, (0, 0, 0), "dark")
    p.ico(0.10, (0, 0, L), "dark")
    return p

def prop_control_ring():                           # Rigging: control ring
    p = Piece("Prop_ControlRing")
    p.ring(1.0, 0.1, (0, 0, 0), ["accent"], seg=16)
    return p

def prop_keyframe():                               # Animation: keyframe diamond
    p = Piece("Prop_Keyframe")
    s, t = 0.8, 0.1
    pts = [(0, -t, s), (s, -t, 0), (0, -t, -s), (-s, -t, 0), (0, t, s), (s, t, 0), (0, t, -s), (-s, t, 0)]
    faces = [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    p.solid(pts, faces, "butter")
    return p

def prop_timeline():                               # Animation: timeline strip + blue playhead
    p = Piece("Prop_Timeline")
    p.box((4.0, 0.1, 0.5), (0, 0, 0), "plumDeep")
    for i in range(9):
        p.box((0.04, 0.12, 0.3 if i % 2 == 0 else 0.15), (-1.8 + i * 0.45, 0, 0.1), "cream")
    p.box((0.06, 0.14, 1.6), (0.4, 0, 0.3), "peri")
    p.box((0.35, 0.14, 0.25), (0.4, 0, 1.2), "peri")
    for x in (-1.35, 1.35):
        p.box((0.2, 0.14, 0.2), (x, 0, 0), "butter", rot=(0, 45, 0))
    return p

def prop_point_lamp():                             # Lighting: point lamp icon
    p = Piece("Prop_PointLamp")
    p.ico(0.35, (0, 0, 0), "light", subd=2)
    p.ring(0.6, 0.06, (0, 0, 0), ["ink"], seg=16, rot=(90, 0, 0))
    for i in range(8):
        a = i / 8 * 2 * math.pi
        d = Vector((math.cos(a), 0, math.sin(a)))
        p.bar(d * 0.8, d * 1.25, 0.07, "light")
    return p

def prop_sun():                                    # Lighting: sun lamp icon
    p = Piece("Prop_Sun")
    p.cyl(0.6, 0.15, (0, 0, 0), "light", seg=12, rot=(90, 0, 0))
    p.ring(0.8, 0.07, (0, 0, 0), ["ink"], seg=16, rot=(90, 0, 0))
    p.bar((0, 0, -0.8), (0, 0, -2.2), 0.06, "light")
    return p

def prop_spot():                                   # Lighting: spot cone (solid, light colour)
    p = Piece("Prop_SpotCone")
    p.cyl(0.25, 0.3, (0, 0, 0), "dark", seg=8)
    p.cyl(0.08, 1.8, (0, 0, -1.05), "light", seg=10, r2=None)
    p.cyl(0.9, 1.6, (0, 0, -0.95), "light", seg=10, r2=0.12)
    return p

def prop_camera():                                 # Rendering: camera frustum, wireframe
    p = Piece("Prop_CameraFrustum")
    apex = Vector((0, 0, 0))
    w, h, d = 0.9, 0.55, 1.6
    q = [Vector((sx * w, -d, sz * h)) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for i in range(4):
        p.bar(apex, q[i], 0.05, "ink")
        p.bar(q[i], q[(i + 1) % 4], 0.06, "ink")
    tri = [(-0.4, -d, h + 0.12), (0.4, -d, h + 0.12), (0, -d, h + 0.55),
           (-0.4, -d - 0.06, h + 0.12), (0.4, -d - 0.06, h + 0.12), (0, -d - 0.06, h + 0.55)]
    p.solid(tri, [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], "accent")
    p.box((0.5, 0.6, 0.4), (0, 0.3, 0), "dark")
    return p

def prop_film_reel():                              # Rendering: film reel
    p = Piece("Prop_FilmReel")
    p.cyl(0.9, 0.18, (0, 0, 0), "accent", seg=16, rot=(90, 0, 0))
    p.cyl(0.18, 0.26, (0, 0, 0), "ink", seg=8, rot=(90, 0, 0))
    for i in range(5):
        a = i / 5 * 2 * math.pi
        p.cyl(0.18, 0.24, (math.cos(a) * 0.5, 0, math.sin(a) * 0.5), "accentDark", seg=8, rot=(90, 0, 0))
    return p


# ------------------------------------------------------------------ gameplay parts (unit space)
# These replace the look of objects the players operate. Unlike the set pieces they are built in a
# -0.5..0.5 unit cube, so KitSkin can drop them inside Jerry's scaled cube and they fit it exactly:
# the collider stays his box, the mesh just fills it.
def squircle(r, n=24, p=4.0):
    pts = []
    for i in range(n):
        a = i / n * 2 * math.pi
        c, s = math.cos(a), math.sin(a)
        pts.append((r * math.copysign(abs(c) ** (2 / p), c), r * math.copysign(abs(s) ** (2 / p), s)))
    return pts

def prism(p, outline, z0, z1, role, top=None):
    n = len(outline)
    pts = [(x, y, z0) for x, y in outline] + [(x, y, z1) for x, y in outline]
    faces = [tuple(reversed(range(n))), tuple(range(n, 2 * n))]
    faces += [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    return p.solid(pts, faces, role, top=top)

def part_cat_bed():
    """Polly's moving platform as a cat bed: cushion top flush with the box top (z = 0.5)."""
    p = Piece("Kit_CatBed")
    prism(p, squircle(0.5), -0.5, 0.3, "accentDark")            # basket
    prism(p, squircle(0.43), 0.3, 0.5, "cream", top="cream")     # cushion = the floor you stand on
    outer, inner = squircle(0.52), squircle(0.44)
    n = len(outer)
    for i in range(n):                                           # soft rim, raised above the cushion
        j = (i + 1) % n
        quad = [outer[i], outer[j], inner[j], inner[i]]
        prism(p, quad, 0.3, 0.85, "accent", top="accent")
    for k, (x, y) in enumerate(((-0.18, -0.05), (0.18, -0.05), (-0.08, 0.12), (0.08, 0.12))):
        p.cyl(0.05 if k < 2 else 0.04, 0.02, (x, y, 0.51), "accentDark", seg=10)   # paw print on the cushion
    p.cyl(0.09, 0.02, (0, -0.2, 0.51), "accentDark", seg=12)
    return p

def part_cat_tail():
    """Rick's posable bridge / bones as a striped cat tail, base at y = -0.5, tip at y = +0.5.
    Everything stays inside the unit box: the tail gets stretched 6-10 m long in the game."""
    p = Piece("Kit_CatTail")
    segs = 10
    def radius(t):
        return 0.5 - 0.12 * t if t < 0.9 else 0.392 - (t - 0.9) / 0.1 * 0.28   # taper, then a soft tuft
    for i in range(segs):
        t0, t1 = i / segs, (i + 1) / segs
        y = -0.5 + (t0 + t1) / 2
        role = "cream" if i == segs - 1 else ("plumDeep" if i % 2 else "dark")
        p.cyl(radius(t0), 1.0 / segs, (0, y, 0.1), role, seg=12, r2=radius(t1), rot=(-90, 0, 0))
    for v in p.bm.verts:                                         # flat walkable top at z = 0.5
        v.co.z = max(min(v.co.z, 0.5), -0.9)
    return p

def part_food_bag():
    """Polly's small movable blocks as a bag of cat food (coral = 'you can move this', as before)."""
    p = Piece("Kit_FoodBag")
    w, d = 0.5, 0.42
    pts = [(-w, -d, -0.5), (w, -d, -0.5), (w, d, -0.5), (-w, d, -0.5),        # bottom
           (-w, -d, 0.22), (w, -d, 0.22), (w, d, 0.22), (-w, d, 0.22),        # shoulders
           (-0.47, -0.1, 0.4), (0.47, -0.1, 0.4), (0.47, 0.1, 0.4), (-0.47, 0.1, 0.4)]   # pinched top
    faces = [(3, 2, 1, 0),
             (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7),
             (4, 5, 9, 8), (5, 6, 10, 9), (6, 7, 11, 10), (7, 4, 8, 11),
             (8, 9, 10, 11)]
    p.solid(pts, faces, "axisX")
    p.box((0.96, 0.22, 0.1), (0, 0, 0.45), "cream", top="cream")          # folded, crimped top
    for x in (-0.36, -0.12, 0.12, 0.36):
        p.box((0.05, 0.23, 0.1), (x, 0, 0.45), "accentDark")               # crimp marks
    for side in (-1, 1):                                                    # a label on both faces
        y = side * (d + 0.012)
        p.box((0.66, 0.02, 0.46), (0, y, -0.08), "cream")
        yy = side * (d + 0.03)
        p.box((0.38, 0.02, 0.05), (0, yy, -0.08), "axisX")                 # fishbone spine
        for x in (-0.08, 0.04, 0.14):
            p.box((0.04, 0.02, 0.2), (x, yy, -0.08), "axisX")              # ribs
        p.box((0.13, 0.02, 0.13), (-0.21, yy, -0.08), "axisX", rot=(0, 45, 0))   # head
        p.box((0.1, 0.02, 0.1), (0.21, yy, -0.08), "axisX", rot=(0, 45, 0))      # tail
        p.box((0.5, 0.02, 0.06), (0, yy, -0.27), "accentDark")             # "MEOW-MUNCH" strip
    return p

# more cat beds, so floating platforms each get their own (KitSkin picks one per platform name)
def ring_wall(p, outline_out, outline_in, z0, z1, roles):
    n = len(outline_out)
    for i in range(n):
        j = (i + 1) % n
        prism(p, [outline_out[i], outline_out[j], outline_in[j], outline_in[i]], z0, z1,
              roles[i % len(roles)], top=roles[i % len(roles)])

def part_bed_donut():
    p = Piece("Kit_CatBed_Donut")                               # round, puffy two-tier rim
    prism(p, squircle(0.5, 28, 2.0), -0.5, 0.3, "plumDeep")
    prism(p, squircle(0.4, 28, 2.0), 0.3, 0.5, "cream", top="cream")
    ring_wall(p, squircle(0.53, 28, 2.0), squircle(0.4, 28, 2.0), 0.3, 0.7, ["peri"])
    ring_wall(p, squircle(0.49, 28, 2.0), squircle(0.43, 28, 2.0), 0.7, 0.85, ["peri"])
    return p

def part_bed_box():
    p = Piece("Kit_CatBed_Box")                                 # cardboard box with open flaps
    p.box((1.0, 1.0, 0.8), (0, 0, -0.1), "light")
    p.box((0.88, 0.88, 0.02), (0, 0, 0.5), "cream", top="cream")          # blanket inside
    for (sx, sy, w, d) in ((0, 0.47, 1.0, 0.06), (0, -0.47, 1.0, 0.06), (0.47, 0, 0.06, 1.0), (-0.47, 0, 0.06, 1.0)):
        p.box((w, d, 0.35), (sx, sy, 0.47), "light")                       # walls above the floor line
    for sx, sy, rot in ((0, 0.62, (-35, 0, 0)), (0, -0.62, (35, 0, 0)), (0.62, 0, (0, 35, 0)), (-0.62, 0, (0, -35, 0))):
        w, d = (0.98, 0.04) if sx == 0 else (0.04, 0.98)
        p.box((w, d, 0.32), (sx, sy, 0.72), "light", rot=rot)              # flaps folded out
    p.box((0.5, 0.02, 0.08), (0, -0.505, 0.0), "accentDark")               # tape strip
    return p

def part_bed_basket():
    p = Piece("Kit_CatBed_Basket")                              # woven basket with little side handles
    prism(p, squircle(0.5, 32), -0.5, 0.3, "light")
    prism(p, squircle(0.43, 32), 0.3, 0.5, "bone", top="bone")
    ring_wall(p, squircle(0.52, 32), squircle(0.45, 32), 0.3, 0.72, ["light", "butter"])
    for x in (-0.53, 0.53):
        p.ring(0.09, 0.035, (x, 0, 0.62), ["butter"], seg=8, rot=(90, 0, 90))
    return p

def part_bed_pillow():
    p = Piece("Kit_CatBed_Pillow")                              # tufted square cushion, no rim
    prism(p, squircle(0.5, 28, 6.0), -0.5, 0.5, "mint", top="mint")
    for x, y in ((0, 0), (-0.22, -0.22), (0.22, -0.22), (-0.22, 0.22), (0.22, 0.22)):
        p.cyl(0.035, 0.03, (x, y, 0.5), "accentDark", seg=8)               # tufting buttons
    for x in (-0.49, 0.49):
        for y in (-0.49, 0.49):
            p.ico(0.06, (x, y, 0.3), "cream")                               # corner tassels
    return p

PARTS = [part_cat_bed, part_cat_tail, part_food_bag, part_bed_donut, part_bed_box, part_bed_basket, part_bed_pillow]

# ------------------------------------------------------------------ set dressing (real metres, pivot at the bottom centre)
# Small cat things KitSkin scatters along platform edges so the rooms feel lived in. No collider, never
# coral (coral means "you can use this"). Sizes are for characters about 1.2 m tall.
def deco_yarn():
    p = Piece("Deco_Yarn")
    p.ico(0.28, (0, 0, 0.28), "peri", subd=2)
    for a in (-30, 30):
        p.box((0.6, 0.035, 0.035), (0, 0, 0.28), "cream", rot=(a, 0, 15))             # wound strands
    p.bar((0.2, -0.15, 0.06), (0.9, -0.45, 0.02), 0.035, "peri")                       # loose end
    p.bar((0.9, -0.45, 0.02), (1.25, -0.15, 0.02), 0.035, "peri")
    return p

def deco_mouse():
    p = Piece("Deco_Mouse")
    p.ico(0.16, (0, 0, 0.12), "bone", subd=2)
    for v in p.bm.verts:                                                                # stretch into a body
        v.co.x *= 1.5
        v.co.z = max(v.co.z, 0.0)
    p.ico(0.07, (-0.12, 0.1, 0.25), "cream")                                           # ears
    p.ico(0.07, (-0.12, -0.1, 0.25), "cream")
    p.ico(0.025, (-0.26, 0, 0.13), "ink")                                              # nose
    p.bar((0.22, 0, 0.06), (0.5, 0.12, 0.02), 0.025, "bone")                           # tail
    p.bar((0.5, 0.12, 0.02), (0.68, -0.02, 0.02), 0.025, "bone")
    return p

def deco_fish():
    p = Piece("Deco_FishToy")
    s, t = 0.26, 0.07
    pts = [(-s, 0, t), (0, -0.16, t), (s * 0.7, 0, t), (0, 0.16, t), (-s, 0, 0.0), (0, -0.16, 0.0), (s * 0.7, 0, 0.0), (0, 0.16, 0.0)]
    faces = [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    p.solid(pts, faces, "butter", top="butter")
    p.solid([(0.17, 0, 0.035), (0.36, -0.13, 0.035), (0.36, 0.13, 0.035), (0.17, 0, 0.0), (0.36, -0.13, 0.0), (0.36, 0.13, 0.0)],
            [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], "accentDark")
    p.cyl(0.03, 0.02, (-0.15, 0, t + 0.005), "ink", seg=8)                             # eye
    return p

def deco_post():
    p = Piece("Deco_ScratchPost")
    p.box((0.7, 0.7, 0.12), (0, 0, 0.06), "plumDeep")
    p.cyl(0.13, 1.1, (0, 0, 0.67), "light", seg=10)                                    # sisal
    for z in (0.3, 0.5, 0.7, 0.9, 1.1):
        p.cyl(0.14, 0.03, (0, 0, z), "butter", seg=10)                                 # rope rings
    p.cyl(0.38, 0.1, (0, 0, 1.27), "mint", seg=14, top="mint")                          # perch
    p.bar((0.3, 0, 1.22), (0.3, 0, 0.85), 0.02, "cream")                               # dangling string
    p.ico(0.08, (0.3, 0, 0.8), "peri")
    return p

def deco_cushion():
    p = Piece("Deco_Cushion")
    prism(p, squircle(0.42, 24, 5.0), 0.0, 0.16, "mint", top="mint")
    p.cyl(0.04, 0.02, (0, 0, 0.165), "accentDark", seg=8)
    return p

def deco_rug():
    p = Piece("Deco_PawRug")
    prism(p, squircle(0.9, 32, 2.0), 0.0, 0.025, "bone", top="bone")
    for x, y, r in ((0, -0.12, 0.2), (-0.26, 0.18, 0.09), (-0.09, 0.32, 0.09), (0.09, 0.32, 0.09), (0.26, 0.18, 0.09)):
        p.cyl(r, 0.012, (x, y, 0.031), "peri", seg=14)
    return p

DECOS = [deco_yarn, deco_mouse, deco_fish, deco_post, deco_cushion, deco_rug]

SET_PIECES = [piece_floor_2x2, piece_floor_edge, piece_floor_corner, piece_underside,
              piece_ramp, piece_pillar, piece_rail, piece_wall]
PROPS = [prop_cursor, prop_gizmo, prop_wire_cube, prop_bone, prop_control_ring, prop_keyframe,
         prop_timeline, prop_point_lamp, prop_sun, prop_spot, prop_camera, prop_film_reel]

# ------------------------------------------------------------------ material, export, preview
def kit_material(img):
    m = bpy.data.materials.get("Kit") or bpy.data.materials.new("Kit")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tex = nt.nodes.get("Palette") or nt.nodes.new("ShaderNodeTexImage")
    tex.name = "Palette"
    tex.image = img
    tex.interpolation = "Closest"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 1.0
    return m

def export_fbx(obj):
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
    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    zs = [v.co.z for v in obj.data.vertices]
    return (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs), min(zs), max(zs))

def place(obj, x, y, z=0.0, rz=0.0):
    o = obj.copy()
    o.data = obj.data
    o.location = (x, y, z)
    o.rotation_euler = (0, 0, math.radians(rz))
    bpy.data.collections["Preview"].objects.link(o)
    return o

def build_preview_room(pieces, props_for):
    """A small sample room put together from the kit, plus the department's props, for the preview."""
    if "Preview" not in bpy.data.collections:
        bpy.context.scene.collection.children.link(bpy.data.collections.new("Preview"))
    col = bpy.data.collections["Preview"]
    for o in list(col.objects):
        bpy.data.objects.remove(o)
    P = {o.name: o for o in pieces}
    for ix in range(-2, 2):                       # 8 x 6 m floor
        for iy in range(-1, 2):
            place(P["Kit_Floor_2x2"], ix * 2 + 1, iy * 2)
    place(P["Kit_Underside_1x1"], 0, 0, -0.5).scale = (8, 6, 1)
    for ix in range(-2, 2):
        place(P["Kit_Floor_Edge_2"], ix * 2 + 1, 3)
        place(P["Kit_Floor_Edge_2"], ix * 2 + 1, -3, rz=180)
    for iy in range(-1, 2):
        place(P["Kit_Floor_Edge_2"], 4, iy * 2, rz=-90)
        place(P["Kit_Floor_Edge_2"], -4, iy * 2, rz=90)
    for (x, y, r) in ((4, 3, 0), (-4, 3, 90), (-4, -3, 180), (4, -3, -90)):
        place(P["Kit_Floor_Corner"], x, y, rz=r)
    place(P["Kit_Wall_2x3"], -1, 2.6)
    place(P["Kit_Wall_2x3"], 1, 2.6)
    place(P["Kit_Pillar_3"], -3, 2.4)
    place(P["Kit_Pillar_3"], 3, 2.4)
    place(P["Kit_Rail_2"], -2.5, -2.6)
    place(P["Kit_Rail_2"], 2.5, -2.6)
    place(P["Kit_Ramp_2x2"], 2, 0.5, rz=90)
    for i, prop in enumerate(props_for):
        side = -1 if i % 2 == 0 else 1
        o = place(prop, side * 6.5, 1.5 - i * 1.8, 1.8)
        o.rotation_euler = (math.radians(10), math.radians(-15 * side), math.radians(20 * side))

def setup_render():
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sh = sc.display.shading
    sh.light = "STUDIO"
    sh.color_type = "TEXTURE"
    sh.show_object_outline = True
    sh.object_outline_color = INK
    sh.show_cavity = False
    sh.background_type = "WORLD"
    sc.world = sc.world or bpy.data.worlds.new("World")
    sc.world.color = tuple(c ** 2.2 for c in PLUM_DEEP)   # world colour is linear
    sc.view_settings.view_transform = "Standard"         # show the palette as authored
    sc.render.resolution_x, sc.render.resolution_y = 1600, 900
    sc.render.film_transparent = False
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 17
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    sc.collection.objects.link(cam)
    cam.location = (0, -16, 14)
    cam.rotation_euler = (math.radians(52), 0, 0)
    sc.camera = cam

DEPT_PROPS = {
    "GettingStarted": ["Prop_Cursor3D", "Prop_WireCube"],
    "Modeling": ["Prop_Gizmo", "Prop_WireCube", "Prop_Cursor3D"],
    "Rigging": ["Prop_Bone", "Prop_ControlRing", "Prop_Bone"],
    "Animation": ["Prop_Keyframe", "Prop_Timeline", "Prop_Keyframe"],
    "Lighting": ["Prop_PointLamp", "Prop_Sun", "Prop_SpotCone"],
    "Rendering": ["Prop_CameraFrustum", "Prop_FilmReel", "Prop_CameraFrustum"],
}

def main():
    for d in (FBX_DIR, TEX_DIR, PREVIEW_DIR):
        os.makedirs(d, exist_ok=True)
    for o in list(bpy.data.objects):          # drop the startup cube, camera and light
        bpy.data.objects.remove(o)

    images = {d: make_palette_image(d) for d in DEPARTMENTS}
    mat = kit_material(images["GettingStarted"])

    objs = []
    for fn in SET_PIECES + PROPS + PARTS + DECOS:
        o = fn().to_object(mat)
        objs.append(o)
        sx, sy, sz, z0, z1 = size_of(o)
        print("KIT  %-22s %.2f x %.2f x %.2f m  (z %.2f..%.2f)  -> %s"
              % (o.name, sx, sy, sz, z0, z1, os.path.basename(export_fbx(o))))
    by_name = {o.name: o for o in objs}

    # keep the source objects out of the preview renders
    kit_collection().hide_render = True
    setup_render()
    for dept, names in DEPT_PROPS.items():
        bpy.data.materials["Kit"].node_tree.nodes["Palette"].image = images[dept]
        build_preview_room(objs, [by_name[n] for n in names])
        bpy.context.scene.render.filepath = os.path.join(PREVIEW_DIR, "kit_" + dept + ".png")
        try:
            bpy.ops.render.render(write_still=True)
            print("PREVIEW", dept)
        except Exception as e:
            print("PREVIEW FAILED", dept, e)

    bpy.data.materials["Kit"].node_tree.nodes["Palette"].image = images["GettingStarted"]
    for img in images.values():
        img.filepath = os.path.join(TEX_DIR, img.name + ".png")
        img.reload()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "kit.blend"))
    print("KIT DONE:", len(objs), "pieces,", len(images), "palettes")

if __name__ == "__main__":
    main()
