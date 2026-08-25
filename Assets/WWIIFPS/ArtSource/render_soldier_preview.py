import math
import os
from pathlib import Path

import bpy
from mathutils import Vector


MODEL = Path(os.environ.get("PREVIEW_MODEL",
    "/Users/adityashankarkini/WWII_FPS/Assets/WWIIFPS/Models/Realism/German_Rifleman.fbx"))
OUTPUT = Path(os.environ.get("PREVIEW_OUTPUT",
    "/Users/adityashankarkini/WWII_FPS/Soldier_Model_Preview.png"))
VIEW = os.environ.get("PREVIEW_VIEW", "front").lower()
TEST_POSE = os.environ.get("PREVIEW_TEST_POSE", "").lower()
USE_TEXTURES = os.environ.get("PREVIEW_USE_TEXTURES", "").lower() in ("1", "true", "yes")
HIDE_TOKENS = [token.strip() for token in os.environ.get("PREVIEW_HIDE", "").split(",")
               if token.strip()]
TEXTURE_ROOT = Path("/Users/adityashankarkini/WWII_FPS/Assets/WWIIFPS/Textures")

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(MODEL))

if HIDE_TOKENS:
    for obj in list(bpy.context.scene.objects):
        if any(token in obj.name for token in HIDE_TOKENS):
            bpy.data.objects.remove(obj, do_unlink=True)

if TEST_POSE:
    armature = next((obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE"), None)
    if armature is not None:
        pose_angles = {
            "Rig_LeftUpperLeg": (24, 0, 0),
            "Rig_RightUpperLeg": (-24, 0, 0),
            "Rig_LeftKnee": (4, 0, 0),
            "Rig_RightKnee": (27, 0, 0),
            "Rig_Spine": (2, 0, 3),
            "Rig_Head": (-1, -4, -2),
        }
        for bone_name, angles in pose_angles.items():
            bone = armature.pose.bones.get(bone_name)
            if bone is None:
                continue
            bone.rotation_mode = "XYZ"
            bone.rotation_euler.rotate_axis("X", math.radians(angles[0]))
            bone.rotation_euler.rotate_axis("Y", math.radians(angles[1]))
            bone.rotation_euler.rotate_axis("Z", math.radians(angles[2]))
        bpy.context.view_layer.update()

preview_palette = {
    "Uniform": (0.16, 0.17, 0.13, 1.0),
    "Skin_": (0.50, 0.32, 0.23, 1.0),
    "Partisan": (0.22, 0.15, 0.09, 1.0),
    "EnemyArmorDark": (0.18, 0.16, 0.10, 1.0),
    "EnemyArmor": (0.46, 0.40, 0.24, 1.0),
    "ArmorDark": (0.10, 0.13, 0.045, 1.0),
    "Armor": (0.22, 0.27, 0.09, 1.0),
    "Track": (0.035, 0.04, 0.035, 1.0),
    "Wheel": (0.07, 0.075, 0.06, 1.0),
    "Canvas": (0.27, 0.23, 0.13, 1.0),
    "WoodPaintRed": (0.34, 0.10, 0.07, 1.0),
    "WoodPaintGreen": (0.15, 0.24, 0.13, 1.0),
    "WoodPaintBlue": (0.13, 0.19, 0.27, 1.0),
    "WoodDark": (0.12, 0.07, 0.035, 1.0),
    "Wood": (0.18, 0.07, 0.025, 1.0),
    "StoneDark": (0.20, 0.19, 0.17, 1.0),
    "Stone": (0.47, 0.43, 0.35, 1.0),
    "Roof": (0.28, 0.075, 0.035, 1.0),
    "Glass": (0.015, 0.025, 0.032, 1.0),
    "Metal": (0.025, 0.03, 0.03, 1.0),
    "Black": (0.012, 0.014, 0.013, 1.0),
    "Boot": (0.025, 0.018, 0.012, 1.0),
    "LeatherGlove": (0.025, 0.018, 0.012, 1.0),
    "Helmet": (0.12, 0.14, 0.11, 1.0),
    "MarkingWhite": (0.65, 0.64, 0.58, 1.0),
}
texture_sources = {
    "Uniform": ("GermanFieldGreyWool.png", "GermanFieldGreyWool_Normal.png"),
    "Partisan": ("GermanFieldGreyWool.png", "GermanFieldGreyWool_Normal.png"),
    "Skin_": ("WeatheredSoldierSkin.png", "WeatheredSoldierSkin_Normal.png"),
    "Boot": ("WornMilitaryLeather.png", "WornMilitaryLeather_Normal.png"),
    "LeatherGlove": ("WornMilitaryLeather.png", "WornMilitaryLeather_Normal.png"),
    "Helmet": ("WeatheredArmorSteel.png", "WeatheredArmorSteel_Normal.png"),
    "EnemyArmor": ("PanzerThreeToneCamo.png", "PanzerThreeToneCamo_Normal.png"),
    "Armor": ("ShermanOliveDrab.png", "ShermanOliveDrab_Normal.png"),
    "Track": ("WeatheredArmorSteel.png", "WeatheredArmorSteel_Normal.png"),
    "Stone": ("ItalianLimestonePlaster.png", "ItalianLimestonePlaster_Normal.png"),
}
for obj in bpy.context.scene.objects:
    if obj.type != "MESH":
        continue
    color = next((value for key, value in preview_palette.items() if key in obj.name), None)
    if color is None:
        continue
    mat = bpy.data.materials.new(f"Preview_{obj.name}")
    mat.diffuse_color = color
    mat.roughness = 0.78
    mat.use_nodes = True
    principled = mat.node_tree.nodes.get("Principled BSDF")
    if principled is not None:
        principled.inputs["Base Color"].default_value = color
        principled.inputs["Roughness"].default_value = 0.78
        if USE_TEXTURES:
            texture_pair = next((value for key, value in texture_sources.items()
                                 if key in obj.name), None)
            if texture_pair is not None:
                albedo_path = TEXTURE_ROOT / texture_pair[0]
                normal_path = TEXTURE_ROOT / texture_pair[1]
                if albedo_path.exists():
                    image_texture = mat.node_tree.nodes.new("ShaderNodeTexImage")
                    image_texture.image = bpy.data.images.load(str(albedo_path), check_existing=True)
                    image_texture.interpolation = "Linear"
                    # Unity multiplies the sampled albedo by the material tint. Reproduce that
                    # here so the diagnostic render is representative instead of bleaching the
                    # Sherman or Panzer to the raw texture's average colour.
                    multiply = mat.node_tree.nodes.new("ShaderNodeMixRGB")
                    multiply.blend_type = "MULTIPLY"
                    multiply.inputs[0].default_value = 1.0
                    multiply.inputs[2].default_value = color
                    mat.node_tree.links.new(image_texture.outputs["Color"], multiply.inputs[1])
                    mat.node_tree.links.new(multiply.outputs["Color"], principled.inputs["Base Color"])
                if normal_path.exists():
                    normal_texture = mat.node_tree.nodes.new("ShaderNodeTexImage")
                    normal_texture.image = bpy.data.images.load(str(normal_path), check_existing=True)
                    normal_texture.image.colorspace_settings.name = "Non-Color"
                    normal_node = mat.node_tree.nodes.new("ShaderNodeNormalMap")
                    normal_node.inputs["Strength"].default_value = 0.55
                    mat.node_tree.links.new(normal_texture.outputs["Color"], normal_node.inputs["Color"])
                    mat.node_tree.links.new(normal_node.outputs["Normal"], principled.inputs["Normal"])
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    # Joined production meshes can retain the former source slot indices even though every
    # slot is assigned the same Unity material at build time. Collapse those indices for this
    # single-material Blender preview or the now-missing slots render as misleading white parts.
    for polygon in obj.data.polygons:
        polygon.material_index = 0

meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
corners = [obj.matrix_world @ Vector(corner) for obj in meshes for corner in obj.bound_box]
minimum = Vector((min(v.x for v in corners), min(v.y for v in corners), min(v.z for v in corners)))
maximum = Vector((max(v.x for v in corners), max(v.y for v in corners), max(v.z for v in corners)))
center = (minimum + maximum) * 0.5
height = maximum.z - minimum.z

camera_data = bpy.data.cameras.new("Preview Camera")
camera = bpy.data.objects.new("Preview Camera", camera_data)
bpy.context.collection.objects.link(camera)
span = max(maximum.x - minimum.x, maximum.y - minimum.y, height)
view_direction = {
    "front": Vector((0, -1, 0)),
    "rear": Vector((0, 1, 0)),
    "left": Vector((-1, 0, 0)),
    "right": Vector((1, 0, 0)),
}.get(VIEW, Vector((0, -1, 0)))
camera.location = center + view_direction * span * 1.8 + Vector((0, 0, height * 0.10))
camera.rotation_euler = ((center - camera.location).to_track_quat("-Z", "Y")).to_euler()
camera.data.lens = 58
bpy.context.scene.camera = camera

world = bpy.context.scene.world or bpy.data.worlds.new("Preview World")
bpy.context.scene.world = world
world.color = (0.035, 0.045, 0.055)
world.use_nodes = True
world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.045, 0.055, 0.070, 1)
world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.35

for name, location, energy, size in (
    ("Key", center + Vector((-2.5, -3.5, 4.0)), 1100, 3.0),
    ("Rim", center + Vector((2.5, 2.5, 3.0)), 850, 2.5),
):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = energy * max(1.0, (span / 2.8) ** 2)
    data.shape = "DISK"
    data.size = size
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = ((center - obj.location).to_track_quat("-Z", "Y")).to_euler()

bpy.context.scene.render.engine = "BLENDER_EEVEE"
bpy.context.scene.render.resolution_x = 960 if span > height * 1.25 else 700
bpy.context.scene.render.resolution_y = 640 if span > height * 1.25 else 900
bpy.context.scene.render.resolution_percentage = 100
bpy.context.scene.render.image_settings.file_format = "PNG"
bpy.context.scene.render.film_transparent = False
bpy.context.scene.render.filepath = str(OUTPUT)
bpy.ops.render.render(write_still=True)
print(f"Rendered {OUTPUT}")
