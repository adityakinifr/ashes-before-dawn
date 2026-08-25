"""Prototype a CC0 scan-derived, skinned soldier underbody for the realism pass."""

from pathlib import Path

import bpy
from mathutils import Vector


PROJECT = Path("/Users/adityashankarkini/WWII_FPS")
SOURCE = PROJECT / "ExternalSource/BlenderCC0/Blender_CC0_Realistic_Male_Body.blend"
OUTPUT = PROJECT / "Skinned_Soldier_Anatomy_Prototype.fbx"


def bone(edit_bones, name, head, tail, parent=None):
    result = edit_bones.new(name)
    result.head = head
    result.tail = tail
    result.parent = parent
    result.use_connect = False
    return result


bpy.ops.wm.read_factory_settings(use_empty=True)
with bpy.data.libraries.load(str(SOURCE), link=False) as (source, target):
    target.objects = ["CC0_Realistic_Male_Body"]

body = target.objects[0]
bpy.context.collection.objects.link(body)
body.name = "Uniform_CC0_AnatomicalUnderbody"
body.location = (0, 0, -1.48)
body.scale = (1.35, 1.35, 1.35)
body.data.materials.clear()
material = bpy.data.materials.new("Uniform_FieldGreyPrototype")
material.diffuse_color = (0.16, 0.19, 0.14, 1)
material.roughness = 0.88
body.data.materials.append(material)
for modifier in list(body.modifiers):
    body.modifiers.remove(modifier)

bpy.context.view_layer.objects.active = body
body.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

armature_data = bpy.data.armatures.new("Soldier_Anatomical_Rig")
armature = bpy.data.objects.new("Soldier_Anatomical_Rig", armature_data)
bpy.context.collection.objects.link(armature)
bpy.context.view_layer.objects.active = armature
armature.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
hips = bone(armature_data.edit_bones, "Rig_Hips", (0, 0, -0.36), (0, 0, 0.02))
spine = bone(armature_data.edit_bones, "Rig_Spine", (0, 0, -0.30), (0, 0, 0.46), hips)
head = bone(armature_data.edit_bones, "Rig_Head", (0, 0, 0.43), (0, 0, 0.78), spine)

for side, label in ((-1, "Left"), (1, "Right")):
    upper_leg = bone(armature_data.edit_bones, f"Rig_{label}UpperLeg",
                     (side * 0.12, 0, -0.32), (side * 0.13, 0, -0.85), hips)
    bone(armature_data.edit_bones, f"Rig_{label}Knee",
         (side * 0.13, 0, -0.85), (side * 0.11, 0, -1.37), upper_leg)
    shoulder = bone(armature_data.edit_bones, f"Rig_{label}Shoulder",
                    (side * 0.22, 0, 0.43), (side * 0.42, 0, 0.08), spine)
    bone(armature_data.edit_bones, f"Rig_{label}Elbow",
         (side * 0.42, 0, 0.08), (side * 0.56, 0, -0.27), shoulder)

bpy.ops.object.mode_set(mode="OBJECT")

# Blender's heat weights give the scan natural shoulder, elbow, hip and knee deformation.
bpy.ops.object.select_all(action="DESELECT")
body.select_set(True)
armature.select_set(True)
bpy.context.view_layer.objects.active = armature
bpy.ops.object.parent_set(type="ARMATURE_AUTO")

# Pull both hands to a restrained low-ready rifle pose, then make that pose the exported rest.
targets = {
    "Left": Vector((0.139, -0.057, 0.113)),
    "Right": Vector((-0.080, -0.254, 0.061)),
}
for label, coordinate in targets.items():
    target = bpy.data.objects.new(f"{label}_HandTarget", None)
    bpy.context.collection.objects.link(target)
    target.location = coordinate
    constraint = armature.pose.bones[f"Rig_{label}Elbow"].constraints.new("IK")
    constraint.target = target
    constraint.chain_count = 2

bpy.context.view_layer.update()
# Freeze the evaluated IK deformation into the scan before redefining the posed skeleton
# as rest.  This keeps Unity's bind pose and the visible low-ready body in agreement.
depsgraph = bpy.context.evaluated_depsgraph_get()
evaluated_body = body.evaluated_get(depsgraph)
posed_mesh = bpy.data.meshes.new_from_object(
    evaluated_body, preserve_all_data_layers=True, depsgraph=depsgraph)
body.data = posed_mesh
body_world = body.matrix_world.copy()
for modifier in list(body.modifiers):
    if modifier.type == "ARMATURE":
        body.modifiers.remove(modifier)
body.parent = None
body.matrix_world = body_world

bpy.context.view_layer.objects.active = armature
bpy.ops.object.mode_set(mode="POSE")
bpy.ops.pose.visual_transform_apply()
for pose_bone in armature.pose.bones:
    for constraint in list(pose_bone.constraints):
        pose_bone.constraints.remove(constraint)
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode="OBJECT")
body.parent = armature
armature_modifier = body.modifiers.new("Soldier Anatomical Deformation", "ARMATURE")
armature_modifier.object = armature
for target_name in ("Left_HandTarget", "Right_HandTarget"):
    bpy.data.objects.remove(bpy.data.objects[target_name], do_unlink=True)

bpy.ops.object.select_all(action="DESELECT")
body.select_set(True)
armature.select_set(True)
bpy.context.view_layer.objects.active = armature
bpy.ops.export_scene.fbx(
    filepath=str(OUTPUT), use_selection=True, apply_scale_options="FBX_SCALE_ALL",
    add_leaf_bones=False, bake_anim=False, use_armature_deform_only=True,
)
print(f"EXPORTED {OUTPUT}")
