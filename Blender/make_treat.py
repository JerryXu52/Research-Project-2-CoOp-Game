"""
MEOW-MUNCH treat token: the collectible hidden in every room (Assets/Pipeline/Scripts/Core/Treat.cs).

A chunky golden coin with a raised paw print on both faces (the paw "O" of the MEOW-MUNCH wordmark)
and a bevelled rim. It reads as "collect me" from the high camera, and nothing else in the set looks
like it. (The first treat was a fish, but the set dressing already scatters fish toys.)

Run (from anywhere):
    blender -b --factory-startup -P Blender/make_treat.py

Exports Assets/Art/Props/Treat/Resources/TreatToken.fbx with two material slots, in this order:
  0 "Gold"  (coin body and rim)   1 "Paw" (the raised paw prints)
Treat.cs assigns its own materials per slot, so no textures are needed. Also renders a preview
to Blender/previews/treat.png.

Conventions (as make_kit.py): Z up in Blender, exported Y up / -Z forward with transforms applied.
The coin stands upright (its faces look along Blender -Y / +Y, Unity's Z), pivot at its centre.
Size: 0.62 m across, 0.14 m thick.
"""
import bpy
import bmesh
import math
import os
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(HERE)
OUT_DIR = os.path.join(REPO, "Assets", "Art", "Props", "Treat", "Resources")
PREVIEW = os.path.join(HERE, "previews", "treat.png")

R = 0.31        # coin radius
T = 0.14        # coin thickness
SEG = 28        # low-poly but round


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name, rgb):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.35
    bsdf.inputs["Metallic"].default_value = 0.6
    return m


def coin(gold):
    # cylinder along Y (faces look along +/-Y), with a bevelled rim
    bpy.ops.mesh.primitive_cylinder_add(vertices=SEG, radius=R, depth=T, location=(0, 0, 0), rotation=(math.radians(90), 0, 0))
    c = bpy.context.active_object
    c.name = "Coin"
    c.data.materials.append(gold)
    bev = c.modifiers.new("Bevel", "BEVEL")
    bev.width = 0.035
    bev.segments = 2
    bev.limit_method = "ANGLE"
    bpy.ops.object.modifier_apply(modifier="Bevel")
    return c


def blob(name, x, z, rx, rz, depth, y_face, mat):
    """A flattened ellipsoid pad standing proud of one coin face (y_face = +1 or -1)."""
    bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=7, radius=1.0)
    o = bpy.context.active_object
    o.name = name
    o.scale = (rx, depth, rz)
    o.location = (x, y_face * (T * 0.5 + depth * 0.25), z)
    o.data.materials.append(mat)
    return o


def paw(face, paw_mat):
    parts = [blob(f"Pad{face}", 0.0, -0.055, 0.105, 0.085, 0.045, face, paw_mat)]
    # four toe beans in an arc above the main pad
    for i, (x, z, s) in enumerate([(-0.115, 0.06, 0.042), (-0.042, 0.115, 0.046), (0.042, 0.115, 0.046), (0.115, 0.06, 0.042)]):
        parts.append(blob(f"Toe{face}{i}", x, z, s, s * 1.15, 0.04, face, paw_mat))
    return parts


def build():
    clear()
    gold = material("Gold", (1.0, 0.78, 0.30))
    pawm = material("Paw", (0.95, 0.45, 0.42))
    objs = [coin(gold)] + paw(+1, pawm) + paw(-1, pawm)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    token = bpy.context.active_object
    token.name = "TreatToken"
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # flat shading (low-poly, like the kit)
    for p in token.data.polygons:
        p.use_smooth = False
    # material slot order: Gold first, Paw second
    names = [m.name for m in token.data.materials]
    assert names[0] == "Gold" and "Paw" in names, names
    return token


def export(token):
    os.makedirs(OUT_DIR, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    token.select_set(True)
    path = os.path.join(OUT_DIR, "TreatToken.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP")
    return path


def preview(token):
    os.makedirs(os.path.dirname(PREVIEW), exist_ok=True)
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        try:
            scene.render.engine = "BLENDER_EEVEE"
        except TypeError:
            scene.render.engine = "CYCLES"
    scene.render.resolution_x = scene.render.resolution_y = 512
    scene.render.film_transparent = True
    bpy.ops.object.camera_add(location=(0.55, -1.25, 0.35))
    cam = bpy.context.active_object
    direction = Vector((0, 0, 0)) - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 70
    scene.camera = cam
    bpy.ops.object.light_add(type="SUN", location=(1, -2, 3))
    bpy.context.active_object.data.energy = 4.0
    world = bpy.data.worlds.new("W") if not bpy.data.worlds else bpy.data.worlds[0]
    scene.world = world
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = (0.16, 0.11, 0.22, 1)
    bg.inputs["Strength"].default_value = 0.8
    scene.render.filepath = PREVIEW
    bpy.ops.render.render(write_still=True)


token = build()
print("[treat] exported", export(token), "faces:", len(token.data.polygons))
preview(token)
print("[treat] preview", PREVIEW)
