"""Procedurally authors the original realism-pass meshes for Ashes Before Dawn.

Run headlessly with Blender. The exported FBX files retain named pivots for the
Unity gameplay scripts, while all geometry and markings are created locally.
"""

import math
import os
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector


PROJECT = Path("/Users/adityashankarkini/WWII_FPS")
MODEL_DIR = PROJECT / "Assets/WWIIFPS/Models/Realism"
MODEL_DIR.mkdir(parents=True, exist_ok=True)
ANATOMY_HEAD_SOURCE = PROJECT / "ExternalSource/BlenderCC0/Blender_CC0_Realistic_Head.blend"
ANATOMY_BODY_SOURCE = PROJECT / "ExternalSource/BlenderCC0/Blender_CC0_Realistic_Male_Body.blend"
ANATOMY_FEMALE_BODY_SOURCE = PROJECT / "ExternalSource/BlenderCC0/Blender_CC0_Realistic_Female_Body.blend"


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.materials, bpy.data.armatures):
        for block in list(datablocks):
            if block.users == 0:
                datablocks.remove(block)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0


def material(name, color, metallic=0.0, roughness=0.7):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.metallic = metallic
    mat.roughness = roughness
    return mat


def palette():
    return {
        "armor": material("Armor", (0.22, 0.27, 0.09), 0.22, 0.64),
        "armor_dark": material("ArmorDark", (0.10, 0.13, 0.045), 0.28, 0.72),
        "enemy": material("EnemyArmor", (0.48, 0.42, 0.25), 0.18, 0.72),
        "enemy_dark": material("EnemyArmorDark", (0.24, 0.21, 0.13), 0.22, 0.76),
        "track": material("Track", (0.035, 0.04, 0.035), 0.75, 0.46),
        "wheel": material("Wheel", (0.07, 0.075, 0.06), 0.35, 0.72),
        "metal": material("Metal", (0.025, 0.03, 0.028), 0.86, 0.30),
        "canvas": material("Canvas", (0.20, 0.19, 0.105), 0.02, 0.94),
        "wood": material("Wood", (0.18, 0.08, 0.03), 0.02, 0.80),
        "white": material("MarkingWhite", (0.72, 0.70, 0.59), 0.02, 0.84),
        "black": material("MarkingBlack", (0.012, 0.014, 0.012), 0.10, 0.70),
        "stone": material("Stone", (0.48, 0.43, 0.33), 0.0, 0.95),
        "stone_dark": material("StoneDark", (0.25, 0.24, 0.21), 0.0, 0.98),
        "roof": material("Roof", (0.22, 0.075, 0.035), 0.0, 0.88),
        "glass": material("GlassDark", (0.015, 0.02, 0.022), 0.10, 0.26),
        "uniform": material("Uniform", (0.16, 0.17, 0.135), 0.0, 0.93),
        "partisan": material("Partisan", (0.18, 0.14, 0.10), 0.0, 0.93),
        "skin": material("Skin", (0.34, 0.23, 0.17), 0.0, 0.90),
        "foliage": material("Foliage", (0.26, 0.31, 0.18), 0.0, 0.95),
        "mud": material("Mud", (0.16, 0.105, 0.055), 0.0, 0.96),
    }


def empty(name, parent=None, location=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(obj)
    obj.empty_display_type = "PLAIN_AXES"
    obj.empty_display_size = 0.16
    obj.parent = parent
    obj.location = location
    return obj


def apply_bevel(obj, width=0.035, segments=2):
    if width <= 0:
        return obj
    bpy.context.view_layer.objects.active = obj
    modifier = obj.modifiers.new("Edge wear bevel", "BEVEL")
    modifier.width = width
    modifier.segments = segments
    modifier.limit_method = "ANGLE"
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    return obj


def cube(name, location, dimensions, mat, parent=None, bevel=0.035, rotation=(0, 0, 0),
         bevel_segments=2):
    bpy.ops.mesh.primitive_cube_add(location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    apply_bevel(obj, min(bevel, min(dimensions) * 0.22), bevel_segments)
    obj.data.materials.append(mat)
    obj.parent = parent
    return obj


def cylinder(name, location, radius, depth, mat, parent=None, rotation=(0, 0, 0), vertices=32, bevel=0.018):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth,
                                       location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    apply_bevel(obj, min(bevel, radius * 0.18), 2)
    obj.data.materials.append(mat)
    obj.parent = parent
    return obj


def torus(name, location, major_radius, minor_radius, mat, parent=None,
          rotation=(0, 0, 0), major_segments=36, minor_segments=10):
    bpy.ops.mesh.primitive_torus_add(
        major_segments=major_segments,
        minor_segments=minor_segments,
        major_radius=major_radius,
        minor_radius=minor_radius,
        location=location,
        rotation=rotation,
    )
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(mat)
    obj.parent = parent
    for poly in obj.data.polygons:
        poly.use_smooth = True
    return obj


def uv_sphere(name, location, scale, mat, parent=None, segments=40, rings=20):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(mat)
    obj.parent = parent
    for poly in obj.data.polygons:
        poly.use_smooth = True
    return obj


def loft(name, sections, mat, parent=None, bevel=0.035):
    """Create a hard-surface body from y/half-width/bottom-z/top-z sections."""
    verts = []
    for y, half_width, bottom, top in sections:
        verts += [(-half_width, y, bottom), (half_width, y, bottom),
                  (half_width, y, top), (-half_width, y, top)]
    faces = []
    for i in range(len(sections) - 1):
        a = i * 4
        b = (i + 1) * 4
        faces += [(a, b, b + 1, a + 1), (a + 1, b + 1, b + 2, a + 2),
                  (a + 2, b + 2, b + 3, a + 3), (a + 3, b + 3, b, a)]
    faces += [(0, 1, 2, 3)]
    n = (len(sections) - 1) * 4
    faces += [(n + 3, n + 2, n + 1, n)]
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.parent = parent
    apply_bevel(obj, bevel, 2)
    return obj


def cable(name, points, radius, mat, parent=None):
    curve_data = bpy.data.curves.new(name + "Curve", "CURVE")
    curve_data.dimensions = "3D"
    curve_data.resolution_u = 2
    curve_data.bevel_depth = radius
    curve_data.bevel_resolution = 2
    spline = curve_data.splines.new("BEZIER")
    spline.bezier_points.add(len(points) - 1)
    for point, coordinate in zip(spline.bezier_points, points):
        point.co = coordinate
        point.handle_left_type = "AUTO"
        point.handle_right_type = "AUTO"
    obj = bpy.data.objects.new(name, curve_data)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.parent = parent
    return obj


def star(name, x, y, z, radius, mat, parent, side=1):
    verts = []
    for i in range(10):
        angle = math.radians(90 + i * 36)
        r = radius if i % 2 == 0 else radius * 0.42
        verts.append((x, y + math.cos(angle) * r, z + math.sin(angle) * r))
    mesh = bpy.data.meshes.new(name + "Mesh")
    # Author both windings in-place.  The previous left-side treatment flipped the
    # whole object around X=0 to reverse its normal, which also moved the left star
    # onto the right hull and stacked the two markings.  Two faces preserve the
    # requested hull coordinate and keep the marking visible from either side.
    mesh.from_pydata(verts, [], [tuple(range(10)), tuple(reversed(range(10)))])
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.parent = parent
    return obj


def rear_star(name, y, z, radius, mat, parent):
    verts = []
    for i in range(10):
        angle = math.radians(90 + i * 36)
        r = radius if i % 2 == 0 else radius * 0.42
        verts.append((math.cos(angle) * r, y, z + math.sin(angle) * r))
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], [tuple(range(10)), tuple(reversed(range(10)))])
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.parent = parent
    return obj


def cross_mark(name, x, y, z, size, mats, parent, side=1):
    offset = side * 0.012
    cube(name + "_WhiteVertical", (x + offset, y, z), (0.018, size * 0.42, size), mats["white"], parent, 0.003)
    cube(name + "_WhiteHorizontal", (x + offset * 1.1, y, z), (0.02, size, size * 0.42), mats["white"], parent, 0.003)
    cube(name + "_BlackVertical", (x + offset * 1.3, y, z), (0.022, size * 0.20, size * 0.77), mats["black"], parent, 0.002)
    cube(name + "_BlackHorizontal", (x + offset * 1.4, y, z), (0.024, size * 0.77, size * 0.20), mats["black"], parent, 0.002)


def tank_end_wheel(name, location, radius, mats, root, sprocket):
    """Build an open WWII drive sprocket/idler around one runtime rotation pivot."""
    pivot = empty(name, root, location)
    ring_material = mats["track"] if sprocket else mats["wheel"]
    torus("Track_DriveRing" if sprocket else "RunningGear_WheelRing", (0, 0, 0),
          radius * 0.80, radius * (0.090 if sprocket else 0.075), ring_material, pivot,
          (0, math.radians(90), 0), 44, 10)
    cylinder("Metal_DriveHub" if sprocket else "Metal_EndHub", (0, 0, 0),
             radius * (0.23 if sprocket else 0.19), 0.26, mats["metal"], pivot,
             (0, math.radians(90), 0), 28, 0.012)

    spoke_count = 10 if sprocket else 8
    for spoke in range(spoke_count):
        angle = math.tau * spoke / spoke_count
        spoke_radius = radius * 0.43
        cube(f"Metal_{'Drive' if sprocket else 'End'}Spoke_{spoke}",
             (0, math.cos(angle) * spoke_radius, math.sin(angle) * spoke_radius),
             (0.19, radius * 0.57, radius * 0.075), mats["metal"], pivot, 0.008,
             (angle, 0, 0))

    if sprocket:
        for tooth in range(14):
            angle = math.tau * tooth / 14
            tooth_radius = radius * 0.94
            cube(f"Track_DriveTooth_{tooth}",
                 (0, math.cos(angle) * tooth_radius, math.sin(angle) * tooth_radius),
                 (0.31, radius * 0.18, radius * 0.12), mats["track"], pivot, 0.008,
                 (angle, 0, 0))
    else:
        torus("Metal_EndInnerRing", (0, 0, 0), radius * 0.50, radius * 0.030,
              mats["metal"], pivot, (0, math.radians(90), 0), 36, 8)
    return pivot


def tank_track(side, length, wheel_count, wheel_radius, mats, root, panzer=False):
    sx = side * (1.49 if not panzer else 1.55)
    if panzer and wheel_count == 8:
        # Four leaf-sprung bogies, each carrying a visibly paired set of road wheels.
        wheel_y_positions = [center + offset
                             for center in (-1.60, -0.53, 0.54, 1.61)
                             for offset in (-0.22, 0.22)]
    elif not panzer and wheel_count == 6:
        # Three VVSS units; paired spacing is a defining Sherman silhouette cue.
        wheel_y_positions = [center + offset
                             for center in (-1.45, 0.0, 1.45)
                             for offset in (-0.23, 0.23)]
    else:
        wheel_y_positions = [(-length * 0.38 + i * length * 0.76 / (wheel_count - 1))
                             for i in range(wheel_count)]
    for i, y in enumerate(wheel_y_positions):
        cylinder(f"Wheel_{'L' if side < 0 else 'R'}_{i+1}", (sx, y, 0.57), wheel_radius,
                 0.22, mats["wheel"], root, (0, math.radians(90), 0), 32, 0.025)
        cylinder(f"WheelHub_{'L' if side < 0 else 'R'}_{i+1}", (side * (abs(sx) + 0.125), y, 0.57),
                 wheel_radius * 0.34, 0.05, mats["armor_dark" if not panzer else "enemy_dark"],
                 root, (0, math.radians(90), 0), 24, 0.012)
        for bolt in range(6):
            angle = math.radians(bolt * 60)
            cylinder(f"Metal_WheelBolt_{side}_{i}_{bolt}",
                     (side * (abs(sx) + 0.158), y + math.cos(angle) * wheel_radius * 0.19,
                      0.57 + math.sin(angle) * wheel_radius * 0.19),
                     0.018, 0.026, mats["metal"], root, (0, math.radians(90), 0), 10, 0.003)

    # End wheels follow the track return radius; road-wheel diameter is historically much
    # smaller and must not be used to scale these pivots.
    sprocket_radius = 0.44 if not panzer else 0.40
    idler_radius = 0.41 if not panzer else 0.38
    tank_end_wheel(f"Track_Sprocket_{side}", (sx, length * 0.47, 0.60),
                   sprocket_radius, mats, root, True)
    tank_end_wheel(f"Track_Idler_{side}", (sx, -length * 0.47, 0.60),
                   idler_radius, mats, root, False)

    shoe_length = 0.24 if not panzer else 0.205
    count = int(length / shoe_length) + 1
    for i in range(count):
        y = -length * 0.5 + i * length / (count - 1)
        for z, label in ((0.14, "Bottom"), (1.04, "Top")):
            cube(f"Track_{label}_{side}_{i:02d}", (side * (abs(sx) + 0.02), y, z),
                 (0.36, shoe_length * 0.88, 0.105), mats["track"], root, 0.012)
            cube(f"Track_TreadCleat_{label}_{side}_{i:02d}",
                 (side * (abs(sx) + 0.205), y, z),
                 (0.035, shoe_length * 0.67, 0.072), mats["track"], root, 0.008)
        cube(f"Track_CenterGuide_{side}_{i:02d}",
             (side * (abs(sx) - 0.11), y, 1.13),
             (0.11, shoe_length * 0.42, 0.19), mats["track"], root, 0.009,
             (0, math.radians(side * 5), 0))
        if i % 4 == 1:
            cube(f"Mud_DriedTrackDeposit_{side}_{i:02d}",
                 (side * (abs(sx) + 0.226), y + shoe_length * 0.08, 0.15),
                 (0.018, shoe_length * 0.46, 0.062), mats["mud"], root, 0.006,
                 (math.radians((i % 3 - 1) * 4), 0, 0))
    for end, y in (("Front", length * 0.51), ("Rear", -length * 0.51)):
        for i in range(7):
            angle = -70 + i * 140 / 6
            z = 0.59 + math.sin(math.radians(angle)) * 0.45
            yoff = math.cos(math.radians(angle)) * 0.12
            cube(f"Track_{end}_{side}_{i}", (side * (abs(sx) + 0.02), y + (yoff if end == "Front" else -yoff), z),
                 (0.36, 0.11, 0.21), mats["track"], root, 0.012,
                 (math.radians(angle if end == "Front" else -angle), 0, 0))


def build_sherman(mats):
    clear_scene()
    mats = palette()
    root = empty("M4A2_Sherman_III")
    loft("Armor_LowerHull", [(-2.72, 1.22, 0.28, 1.00), (2.68, 1.34, 0.28, 1.05)], mats["armor_dark"], root, 0.055)
    loft("Armor_UpperHull", [(-2.30, 1.13, 1.00, 1.55), (-1.25, 1.21, 1.00, 1.72),
                             (1.05, 1.18, 1.00, 1.74), (2.60, 1.04, 1.00, 1.24)], mats["armor"], root, 0.055)
    cube("Armor_EngineDeck", (0, -1.55, 1.68), (2.10, 1.35, 0.16), mats["armor_dark"], root, 0.035)
    for x in (-0.55, 0.55):
        cube("Metal_EngineGrille", (x, -1.62, 1.78), (0.82, 0.72, 0.035), mats["metal"], root, 0.008)
        cube("Armor_DriverHood", (x, 0.83, 1.70), (0.53, 0.78, 0.30), mats["armor"], root, 0.08,
             (math.radians(8), 0, 0))
        cube("Glass_Periscope", (x, 1.03, 1.91), (0.20, 0.18, 0.14), mats["glass"], root, 0.018)
        cylinder("Metal_Headlamp", (x * 1.48, 2.30, 1.39), 0.15, 0.18, mats["metal"], root,
                 (math.radians(90), 0, 0), 24, 0.018)
        torus("Metal_HeadlampGuard", (x * 1.48, 2.405, 1.39), 0.185, 0.018,
              mats["metal"], root, (math.radians(90), 0, 0), 24, 8)
    for side in (-1, 1):
        tank_track(side, 5.20, 6, 0.28, mats, root, False)
        cube("Armor_Fender", (side * 1.39, -0.02, 1.18), (0.34, 5.58, 0.085), mats["armor_dark"], root, 0.018)
        for b, y in enumerate((-1.45, 0, 1.45)):
            loft(f"Armor_Bogie_{side}_{b}", [(y - 0.38, 0.14, 0.62, 1.02), (y + 0.38, 0.14, 0.62, 1.02)],
                 mats["armor_dark"], root, 0.028).location.x = side * 1.42
            for spring_side in (-0.11, 0.11):
                spring_y = y + spring_side
                for coil in range(5):
                    torus(f"Metal_VVSSCoil_{side}_{b}_{spring_side}_{coil}",
                          (side * 1.565, spring_y, 0.76 + coil * 0.065), 0.072, 0.010,
                          mats["metal"], root, (0, math.radians(90), 0), 18, 6)
            cube(f"Armor_VVSSReturnArm_{side}_{b}", (side * 1.50, y, 0.98),
                 (0.16, 0.58, 0.10), mats["armor_dark"], root, 0.018,
                 (math.radians(-6), 0, 0))
    turret = empty("Sherman_TurretPivot", root, (0, 0.18, 1.78))
    # The cast M34 turret is neither a sphere nor a box: a broad cheek pinches toward a flatter
    # roof and carries slightly more mass forward.  The profiled shell gives the frontal and
    # three-quarter silhouette the uneven cast-steel character of an actual Sherman.
    profiled_organic_mesh("Armor_CastTurret",
        [(-0.08, 0.72, 0.78, -0.01), (0.02, 0.90, 0.96, 0.01),
         (0.24, 1.03, 1.09, 0.025), (0.48, 1.04, 1.08, 0.015),
         (0.68, 0.90, 0.91, -0.010), (0.84, 0.67, 0.65, -0.035),
         (0.94, 0.34, 0.32, -0.050)],
        mats["armor"], turret, 40)
    cube("Armor_TurretBustle", (0, -0.92, 0.38), (1.48, 0.76, 0.58), mats["armor"], turret, 0.10)
    uv_sphere("Armor_Mantlet", (0, 1.01, 0.40), (0.67, 0.25, 0.34), mats["armor_dark"], turret, 36, 18)
    cylinder("Armor_Cupola", (0.36, -0.18, 1.02), 0.34, 0.22, mats["armor_dark"], turret, vertices=32, bevel=0.025)
    cylinder("Armor_LoaderHatch", (-0.38, 0.02, 0.94), 0.31, 0.075, mats["armor_dark"], turret, vertices=32, bevel=0.012)
    cube("Armor_CommanderHatch", (0.36, -0.28, 1.17), (0.55, 0.48, 0.075),
         mats["armor_dark"], turret, 0.018, (math.radians(-10), 0, 0))
    cylinder("Metal_Antenna", (0.68, -0.62, 1.66), 0.014, 1.42, mats["metal"], turret, vertices=12, bevel=0.002)
    gun = empty("Sherman_GunPivot", turret, (0, 1.04, 0.42))
    cylinder("Metal_75mmBarrel", (0, 1.45, 0), 0.065, 2.90, mats["metal"], gun,
             (math.radians(90), 0, 0), 32, 0.012)
    cylinder("Metal_MuzzleCollar", (0, 2.84, 0), 0.105, 0.22, mats["metal"], gun,
             (math.radians(90), 0, 0), 32, 0.012)
    empty("Sherman_Muzzle", gun, (0, 3.02, 0))
    cable("Metal_TowCable", [(-0.78, 1.88, 1.35), (-0.45, 2.45, 1.18), (0.48, 2.46, 1.18),
                              (0.80, 1.90, 1.35)], 0.025, mats["metal"], root)
    cube("Canvas_TurretRoll", (-0.82, -0.35, 2.25), (0.42, 1.05, 0.42), mats["canvas"], root, 0.13,
         (0, 0, math.radians(88)))
    # A silhouette-defining M2 Browning and mount, with the correct heavy receiver and barrel jacket.
    cylinder("Metal_M2Pedestal", (-0.38, -0.16, 1.32), 0.045, 0.42, mats["metal"], turret,
             vertices=16, bevel=0.006)
    cube("Metal_M2Receiver", (-0.38, 0.12, 1.49), (0.17, 0.48, 0.19), mats["metal"], turret, 0.025)
    cylinder("Metal_M2BarrelJacket", (-0.38, 0.78, 1.50), 0.035, 0.95, mats["metal"], turret,
             (math.radians(90), 0, 0), 20, 0.006)
    cylinder("Metal_M2Muzzle", (-0.38, 1.29, 1.50), 0.022, 0.16, mats["metal"], turret,
             (math.radians(90), 0, 0), 16, 0.004)
    cube("Metal_M2AmmoBox", (-0.57, 0.04, 1.46), (0.22, 0.32, 0.25), mats["metal"], turret, 0.025)
    for side in (-1, 1):
        cylinder(f"Wood_M2Grip_{side}", (-0.38 + side * 0.075, -0.18, 1.47), 0.018, 0.15,
                 mats["wood"], turret, (math.radians(90), 0, 0), 12, 0.003)
        torus(f"Metal_FrontTowShackle_{side}", (side * 0.72, 2.72, 0.60), 0.16, 0.035,
              mats["metal"], root, (math.radians(90), 0, 0), 28, 8)
    # Deck fittings, weld lines and crew tools keep broad armor planes from reading as toy-like.
    for x in (-0.72, 0, 0.72):
        cylinder("Armor_EngineFuelCap", (x, -1.56, 1.81), 0.11, 0.055, mats["armor_dark"], root,
                 vertices=24, bevel=0.008)
    for i in range(8):
        cube(f"Metal_EngineLouver_{i}", (-0.55 + (i % 2) * 1.10, -1.94 + (i // 2) * 0.24, 1.82),
             (0.76, 0.065, 0.035), mats["metal"], root, 0.005)
    cylinder("Wood_DeckShovelHandle", (0.78, -0.45, 1.83), 0.023, 1.62, mats["wood"], root,
             (math.radians(90), 0, math.radians(5)), 12, 0.003)
    cube("Metal_DeckShovelBlade", (0.70, 0.36, 1.83), (0.26, 0.34, 0.045), mats["metal"], root, 0.025,
         (0, 0, math.radians(7)))
    cable("Metal_GlacisWeld", [(-1.02, 1.46, 1.67), (0, 1.58, 1.74), (1.02, 1.46, 1.67)],
          0.014, mats["metal"], root)
    # The player sees the allied tank from behind during the duel, so fully author the rear plate.
    cube("Armor_RearAccessPlate", (0, -2.57, 1.08), (2.40, 0.12, 0.92),
         mats["armor_dark"], root, 0.035, (math.radians(-5), 0, 0))
    cube("Metal_RearStowageRackTop", (0, -2.82, 1.62), (2.25, 0.08, 0.08), mats["metal"], root, 0.012)
    cube("Metal_RearStowageRackBottom", (0, -2.82, 0.98), (2.25, 0.08, 0.08), mats["metal"], root, 0.012)
    for x in (-1.03, -0.52, 0, 0.52, 1.03):
        cube("Metal_RearStowageRackUpright", (x, -2.82, 1.30), (0.06, 0.07, 0.66),
             mats["metal"], root, 0.010)
    cube("Canvas_RearTarp", (-0.30, -2.92, 1.35), (1.28, 0.38, 0.52), mats["canvas"], root, 0.13,
         (0, 0, math.radians(3)))
    for side in (-1, 1):
        cylinder(f"Metal_RearExhaust_{side}", (side * 0.67, -2.76, 0.72), 0.13, 0.54,
                 mats["metal"], root, (math.radians(90), 0, 0), 24, 0.016)
        torus(f"Metal_RearTowShackle_{side}", (side * 0.83, -2.69, 0.50), 0.14, 0.032,
              mats["metal"], root, (math.radians(90), 0, 0), 28, 8)
        cube(f"Armor_RearMudguard_{side}", (side * 1.34, -2.68, 1.02), (0.32, 0.52, 0.08),
             mats["armor_dark"], root, 0.018, (math.radians(5), 0, 0))
    for hinge_x in (-0.76, 0.76):
        cylinder("Metal_RearPlateHinge", (hinge_x, -2.65, 1.35), 0.035, 0.18, mats["metal"], root,
                 (0, math.radians(90), 0), 14, 0.005)
    cylinder("Metal_RearTowPintle", (0, -2.78, 0.48), 0.09, 0.34, mats["metal"], root,
             (math.radians(90), 0, 0), 20, 0.010)
    for i, y in enumerate((-1.92, -1.60, -1.28)):
        cube(f"Armor_SpareTrack_{i}", (0, y, 1.92), (1.25, 0.18, 0.14), mats["track"], root, 0.015)
    for lifting_x in (-0.74, 0.74):
        torus("Metal_TurretLiftingEye", (lifting_x, 0.12, 0.92), 0.085, 0.018,
              mats["metal"], turret, (math.radians(90), 0, 0), 20, 8)
    cube("Wood_EngineDeckJackBlock", (-0.82, -1.16, 1.87), (0.38, 0.64, 0.17),
         mats["wood"], root, 0.025, (0, 0, math.radians(4)))
    cable("Metal_TurretCastingSeam", [(-0.90, -0.12, 0.58), (-0.72, 0.55, 0.70),
                                       (0, 0.83, 0.78), (0.72, 0.55, 0.70),
                                       (0.90, -0.12, 0.58)], 0.012, mats["metal"], turret)
    # Bustle stowage is deliberately concentrated on the rear face seen by the chase camera.
    cube("Canvas_TurretRearTarp", (0.02, -1.50, 0.57), (0.96, 0.30, 0.42),
         mats["canvas"], turret, 0.095, (math.radians(-4), 0, math.radians(2)))
    cylinder("Canvas_TurretRearBedroll", (-0.48, -1.61, 0.82), 0.115, 0.62,
             mats["canvas"], turret, (0, math.radians(90), math.radians(3)), 24, 0.018)
    cube("Armor_TurretRearJerryCan", (0.64, -1.49, 0.53), (0.31, 0.20, 0.48),
         mats["armor_dark"], turret, 0.045)
    cube("Metal_JerryCanBraceA", (0.64, -1.602, 0.53), (0.032, 0.018, 0.42),
         mats["metal"], turret, 0.005, (0, 0, math.radians(29)))
    cube("Metal_JerryCanBraceB", (0.64, -1.604, 0.53), (0.032, 0.018, 0.42),
         mats["metal"], turret, 0.005, (0, 0, math.radians(-29)))
    for rail_x in (-0.92, 0.92):
        cube("Metal_TurretBustleRailUpright", (rail_x, -1.45, 0.54), (0.035, 0.05, 0.66),
             mats["metal"], turret, 0.006)
    cube("Metal_TurretBustleRailTop", (0, -1.45, 0.86), (1.88, 0.05, 0.035),
         mats["metal"], turret, 0.006)
    cube("Metal_TurretBustleRailBottom", (0, -1.45, 0.22), (1.88, 0.05, 0.035),
         mats["metal"], turret, 0.006)
    for link_index, link_x in enumerate((-0.32, 0.0, 0.32)):
        cube(f"Track_TurretRearSpareLink_{link_index}", (link_x, -1.44, 0.17),
             (0.27, 0.055, 0.18), mats["track"], turret, 0.010)
    for casting_index, casting_x in enumerate((-0.18, -0.05, 0.08, 0.21)):
        cylinder(f"Metal_TurretCastingMark_{casting_index}",
                 (casting_x, -1.145, 0.92), 0.018, 0.018, mats["metal"], turret,
                 (math.radians(90), 0, 0), 10, 0.002)
    for side in (-1, 1):
        for splash_index, splash_y in enumerate((-2.18, -1.32, -0.48, 0.38, 1.26, 2.08)):
            cube(f"Mud_ShermanLowerHull_{side}_{splash_index}",
                 (side * 1.345, splash_y, 1.15 + (splash_index % 3) * 0.07),
                 (0.024, 0.46 + (splash_index % 2) * 0.18, 0.12), mats["mud"], root, 0.012,
                 (math.radians((splash_index % 3 - 1) * 5), 0, 0))
    star("MarkingWhite_StarL", -1.425, -0.35, 1.47, 0.46, mats["white"], root, -1)
    star("MarkingWhite_StarR", 1.425, -0.35, 1.47, 0.46, mats["white"], root, 1)
    rear_star("MarkingWhite_RearRecognitionStar", -2.642, 1.18, 0.34,
              mats["white"], root)
    return root


def build_panzer(mats):
    clear_scene()
    mats = palette()
    root = empty("Panzer_IV_Ausf_H")
    loft("EnemyArmor_LowerHull", [(-2.75, 1.31, 0.25, 1.04), (2.73, 1.38, 0.25, 1.06)], mats["enemy_dark"], root, 0.045)
    loft("EnemyArmor_UpperHull", [(-2.35, 1.20, 1.00, 1.66), (1.70, 1.24, 1.00, 1.68),
                                  (2.57, 1.13, 1.00, 1.45)], mats["enemy"], root, 0.038)
    cube("EnemyArmor_FrontPlate", (0, 2.48, 1.37), (2.48, 0.20, 0.74), mats["enemy_dark"], root, 0.025)
    cube("Metal_EngineGrilleL", (-0.54, -1.58, 1.76), (0.88, 0.98, 0.05), mats["metal"], root, 0.008)
    cube("Metal_EngineGrilleR", (0.54, -1.58, 1.76), (0.88, 0.98, 0.05), mats["metal"], root, 0.008)
    for side in (-1, 1):
        tank_track(side, 5.30, 8, 0.24, mats, root, True)
        cube("EnemyArmor_Fender", (side * 1.45, -0.03, 1.18), (0.28, 5.76, 0.075), mats["enemy_dark"], root, 0.015)
        for p, y in enumerate((-1.82, -0.62, 0.58, 1.78)):
            cylinder(f"Wheel_Return_{side}_{p}", (side * 1.57, y, 1.04), 0.14, 0.18, mats["wheel"], root,
                     (0, math.radians(90), 0), 24, 0.012)
        for p, y in enumerate((-1.85, -0.92, 0.02, 0.96, 1.90)):
            # Ausf. H Schuerzen are thin, hanging anti-rifle plates covering the upper running
            # gear, not full-height armored boxes.  The reduced height/thickness also exposes
            # the characteristic eight-wheel Panzer IV suspension in the face-off shot.
            cube(f"EnemyArmor_Schurzen_{side}_{p}", (side * 1.68, y, 1.27), (0.035, 0.82, 0.84),
                 mats["enemy"], root, 0.005, (0, math.radians(side * 1.2), 0))
            cube(f"Metal_SchurzenBracket_{side}_{p}", (side * 1.57, y, 1.68), (0.24, 0.045, 0.045),
                 mats["metal"], root, 0.008)
        cross_mark(f"MarkingCross_{side}", side * 1.735, 0.15, 1.52, 0.60, mats, root, side)
        for spring_index, spring_y in enumerate((-1.58, -0.52, 0.54, 1.60)):
            for leaf in range(5):
                cube(f"Metal_LeafSpring_{side}_{spring_index}_{leaf}",
                     (side * 1.58, spring_y, 0.34 + leaf * 0.028),
                     (0.12, 0.84 - leaf * 0.055, 0.026), mats["metal"], root, 0.004,
                     (math.radians((leaf - 2) * 0.8), 0, 0))
    for x in (-0.62, 0.62):
        cube("Glass_DriverVisor", (x, 2.60, 1.48), (0.46, 0.08, 0.20), mats["glass"], root, 0.012)
        cylinder("Metal_BoschLamp", (x * 1.47, 2.62, 1.58), 0.15, 0.18, mats["metal"], root,
                 (math.radians(90), 0, 0), 24, 0.015)
    # Recognizable Ausf. H bow fittings: driver's visor guard, ball-mounted MG34 and Notek lamp.
    cube("EnemyArmor_DriverVisorBrow", (-0.62, 2.665, 1.61), (0.56, 0.09, 0.075),
         mats["enemy_dark"], root, 0.016)
    uv_sphere("EnemyArmor_HullMGBallMount", (0.62, 2.635, 1.43),
              (0.175, 0.085, 0.175), mats["enemy_dark"], root, 28, 14)
    cylinder("Metal_HullMG34Barrel", (0.62, 2.94, 1.43), 0.024, 0.55,
             mats["metal"], root, (math.radians(90), 0, 0), 18, 0.004)
    cylinder("Metal_HullMG34Muzzle", (0.62, 3.23, 1.43), 0.034, 0.10,
             mats["metal"], root, (math.radians(90), 0, 0), 18, 0.005)
    cube("Metal_NotekBlackoutLamp", (-0.28, 2.665, 1.72), (0.22, 0.14, 0.17),
         mats["metal"], root, 0.022)
    cube("Metal_NotekSlit", (-0.28, 2.742, 1.74), (0.14, 0.020, 0.025),
         mats["black"], root, 0.004)
    for i, x in enumerate((-0.72, 0.72)):
        cylinder(f"Metal_Exhaust_{i}", (x, -2.82, 0.72), 0.25, 0.82, mats["metal"], root,
                 (math.radians(90), 0, 0), 28, 0.025)
    turret = empty("Panzer_TurretPivot", root, (0, 0.08, 1.72))
    loft("EnemyArmor_AngularTurret", [(-0.92, 0.84, 0.12, 0.92), (0.86, 0.98, 0.08, 0.92)],
         mats["enemy"], turret, 0.035)
    cube("EnemyArmor_Mantlet", (0, 0.98, 0.49), (1.10, 0.28, 0.56), mats["enemy_dark"], turret, 0.035)
    cylinder("EnemyArmor_Cupola", (0.40, -0.12, 1.08), 0.34, 0.34, mats["enemy_dark"], turret,
             vertices=32, bevel=0.025)
    for slot in range(6):
        angle = math.radians(slot * 60)
        cube(f"Glass_CupolaVisionBlock_{slot}",
             (0.40 + math.cos(angle) * 0.32, -0.12 + math.sin(angle) * 0.32, 1.10),
             (0.15, 0.055, 0.085), mats["glass"], turret, 0.012,
             (0, 0, angle + math.radians(90)))
    cube("EnemyArmor_CommanderHatch", (0.40, -0.25, 1.32), (0.58, 0.48, 0.07),
         mats["enemy_dark"], turret, 0.018, (math.radians(-8), 0, 0))
    for side in (-1, 1):
        for i, y in enumerate((-0.78, 0, 0.78)):
            cube(f"EnemyArmor_TurretSchurzen_{side}_{i}", (side * 1.19, y - 0.05, 0.48),
                 (0.040, 0.72, 0.72), mats["enemy_dark"], turret, 0.006)
            cube(f"Metal_TurretBracket_{side}_{i}", (side * 1.07, y - 0.05, 0.84),
                 (0.28, 0.045, 0.045), mats["metal"], turret, 0.006)
    cube("EnemyArmor_TurretSchurzenRear", (0, -1.16, 0.48), (2.38, 0.040, 0.72), mats["enemy_dark"], turret, 0.006)
    cylinder("Metal_TurretAntenna", (-0.72, -0.60, 1.60), 0.013, 1.44, mats["metal"], turret,
             vertices=12, bevel=0.002)
    for side in (-1, 1):
        for tube_index in range(3):
            cylinder(f"Metal_SmokeDischarger_{side}_{tube_index}",
                     (side * 0.92, 0.45 + tube_index * 0.14, 0.92 - tube_index * 0.03),
                     0.052, 0.26, mats["metal"], turret,
                     (math.radians(58), math.radians(side * 12), 0), 16, 0.006)
    gun = empty("Panzer_GunPivot", turret, (0, 1.02, 0.50))
    cylinder("Metal_KwK40Barrel", (0, 1.72, 0), 0.062, 3.44, mats["metal"], gun,
             (math.radians(90), 0, 0), 32, 0.010)
    cylinder("Metal_MuzzleBrakeBody", (0, 3.38, 0), 0.13, 0.32, mats["metal"], gun,
             (math.radians(90), 0, 0), 32, 0.012)
    cube("Metal_MuzzleBrakeBaffleA", (0, 3.27, 0), (0.30, 0.10, 0.24), mats["metal"], gun, 0.025)
    cube("Metal_MuzzleBrakeBaffleB", (0, 3.49, 0), (0.30, 0.10, 0.24), mats["metal"], gun, 0.025)
    empty("Panzer_Muzzle", gun, (0, 3.60, 0))
    for i, x in enumerate((-0.55, 0, 0.55)):
        cube(f"Track_SpareLink_{i}", (x, 2.62, 1.43), (0.42, 0.10, 0.30), mats["track"], root, 0.015)
        for cleat in (-0.13, 0.13):
            cube(f"Metal_SpareTrackCleat_{i}_{cleat}", (x + cleat, 2.684, 1.43),
                 (0.045, 0.035, 0.34), mats["metal"], root, 0.006)
    cube("Canvas_Stowage", (0, -2.40, 1.42), (1.38, 0.44, 0.52), mats["canvas"], root, 0.11)
    for side in (-1, 1):
        torus(f"Metal_PanzerTowShackle_{side}", (side * 0.78, 2.86, 0.62), 0.15, 0.032,
              mats["metal"], root, (math.radians(90), 0, 0), 28, 8)
        cylinder(f"Wheel_SpareRoadWheel_{side}", (side * 0.62, -2.78, 1.30), 0.29, 0.16,
                 mats["wheel"], root, (math.radians(90), 0, 0), 32, 0.018)
    for i, x in enumerate((-0.86, -0.43, 0, 0.43, 0.86)):
        cube(f"EnemyArmor_EngineDeckLouver_{i}", (x, -1.58, 1.80), (0.31, 0.92, 0.045),
             mats["enemy_dark"], root, 0.008)
    cube("EnemyArmor_StowageBin", (0, -1.25, 0.60), (2.15, 0.42, 0.58),
         mats["enemy_dark"], turret, 0.045)
    for latch_x in (-0.72, 0, 0.72):
        cube("Metal_StowageBinLatch", (latch_x, -1.472, 0.62), (0.07, 0.025, 0.19),
             mats["metal"], turret, 0.009)
    cylinder("Wood_AxeHandle", (-0.80, -0.18, 1.82), 0.022, 1.46, mats["wood"], root,
             (math.radians(90), 0, math.radians(-4)), 12, 0.003)
    cube("Metal_AxeHead", (-0.74, 0.57, 1.82), (0.25, 0.18, 0.055), mats["metal"], root, 0.018)
    cable("Metal_PanzerTowCable", [(-1.02, 1.60, 1.70), (-0.78, 2.35, 1.45),
                                    (0.78, 2.35, 1.45), (1.02, 1.60, 1.70)],
          0.026, mats["metal"], root)
    # Front-facing recognition and fittings for the urban face-off composition.
    cube("MarkingWhite_FrontCrossVertical", (0.82, 2.605, 1.80), (0.18, 0.025, 0.62),
         mats["white"], root, 0.004)
    cube("MarkingWhite_FrontCrossHorizontal", (0.82, 2.607, 1.80), (0.62, 0.025, 0.18),
         mats["white"], root, 0.004)
    cube("MarkingBlack_FrontCrossVertical", (0.82, 2.62, 1.80), (0.08, 0.027, 0.46),
         mats["black"], root, 0.003)
    cube("MarkingBlack_FrontCrossHorizontal", (0.82, 2.622, 1.80), (0.46, 0.027, 0.08),
         mats["black"], root, 0.003)
    for bolt_x in (-1.02, -0.68, -0.34, 0, 0.34, 0.68, 1.02):
        cylinder("Metal_FrontPlateBolt", (bolt_x, 2.61, 1.13), 0.025, 0.035,
                 mats["metal"], root, (math.radians(90), 0, 0), 12, 0.004)
    cable("Metal_PanzerFrontWeldLeft", [(-1.20, 2.58, 1.02), (-1.20, 2.60, 1.36),
                                         (-1.20, 2.58, 1.73)], 0.012, mats["metal"], root)
    cable("Metal_PanzerFrontWeldRight", [(1.20, 2.58, 1.02), (1.20, 2.60, 1.36),
                                          (1.20, 2.58, 1.73)], 0.012, mats["metal"], root)
    for hatch_side in (-1, 1):
        cube(f"Metal_TurretHatchHinge_{hatch_side}",
             (hatch_side * 0.99, 0.04, 0.52), (0.06, 0.28, 0.08),
             mats["metal"], turret, 0.009)
        torus(f"Metal_TurretLiftingHook_{hatch_side}",
              (hatch_side * 0.72, 0.42, 0.93), 0.075, 0.016,
              mats["metal"], turret, (math.radians(90), 0, 0), 20, 8)
    cylinder("Metal_FireExtinguisher", (-1.10, -0.72, 1.82), 0.075, 0.54,
             mats["metal"], root, (math.radians(90), 0, math.radians(4)), 20, 0.010)
    for side in (-1, 1):
        for splash_index, splash_y in enumerate((-2.12, -1.18, -0.22, 0.72, 1.68, 2.30)):
            cube(f"Mud_PanzerSchurzen_{side}_{splash_index}",
                 (side * 1.729, splash_y, 1.05 + (splash_index % 3) * 0.08),
                 (0.018, 0.48 + (splash_index % 2) * 0.15, 0.13), mats["mud"], root, 0.010,
                 (math.radians((splash_index % 3 - 1) * 4), 0, 0))
    return root


def stock_mesh(name, mat, parent):
    sections = [(-0.58, 0.052, -0.045, 0.065), (-0.35, 0.075, -0.060, 0.080),
                (-0.05, 0.060, -0.045, 0.062), (0.18, 0.047, -0.032, 0.044)]
    return loft(name, sections, mat, parent, 0.018)


def build_rifle():
    clear_scene()
    mats = palette()
    root = empty("Lee_Enfield_No4")
    stock_mesh("Wood_Stock", mats["wood"], root)
    cube("Wood_ForeEnd", (0, 0.32, 0.01), (0.13, 0.72, 0.12), mats["wood"], root, 0.022)
    cube("Metal_Receiver", (0, 0.03, 0.075), (0.13, 0.30, 0.14), mats["metal"], root, 0.018)
    cylinder("Metal_Barrel", (0, 0.67, 0.08), 0.018, 1.05, mats["metal"], root,
             (math.radians(90), 0, 0), 20, 0.004)
    cylinder("Metal_Muzzle", (0, 1.20, 0.08), 0.027, 0.10, mats["metal"], root,
             (math.radians(90), 0, 0), 20, 0.004)
    cube("Metal_RearSight", (0, 0.16, 0.18), (0.10, 0.08, 0.13), mats["metal"], root, 0.008)
    cube("Metal_FrontSight", (0, 1.10, 0.18), (0.055, 0.07, 0.17), mats["metal"], root, 0.008)
    cylinder("Metal_Bolt", (0.10, -0.015, 0.10), 0.025, 0.21, mats["metal"], root,
             (0, math.radians(90), 0), 16, 0.005)
    uv_sphere("Metal_BoltKnob", (0.22, -0.015, 0.10), (0.05, 0.05, 0.05), mats["metal"], root, 18, 9)
    cube("Metal_Magazine", (0, 0.04, -0.075), (0.12, 0.16, 0.17), mats["metal"], root, 0.018,
         (math.radians(-7), 0, 0))
    cube("Metal_TriggerGuard", (0, -0.15, -0.055), (0.10, 0.15, 0.045), mats["metal"], root, 0.012)
    cable("Canvas_Sling", [(-0.055, -0.42, -0.01), (-0.16, 0.18, -0.16), (-0.06, 0.86, 0.0)],
          0.011, mats["canvas"], root)
    return root


def build_piat():
    """Author a recognizable PIAT Mk I instead of the old primitive placeholder."""
    clear_scene()
    mats = palette()
    root = empty("PIAT_MkI")
    cylinder("Metal_MainSpringTube", (0, 0.28, 0), 0.071, 1.30, mats["metal"], root,
             (math.radians(90), 0, 0), 28, 0.008)
    cylinder("Military_RearTube", (0, -0.49, 0), 0.087, 0.34, mats["armor_dark"], root,
             (math.radians(90), 0, 0), 28, 0.010)
    cylinder("Military_FrontSpigot", (0, 1.00, 0), 0.048, 0.26, mats["armor"], root,
             (math.radians(90), 0, 0), 24, 0.006)
    cube("Canvas_ShoulderPad", (0, -0.70, -0.04), (0.29, 0.12, 0.34), mats["canvas"], root, 0.055)
    cube("Metal_TriggerHousing", (0, -0.12, -0.11), (0.16, 0.28, 0.19), mats["metal"], root, 0.025)
    cube("Wood_PistolGrip", (0, -0.18, -0.27), (0.12, 0.14, 0.30), mats["wood"], root, 0.035,
         (math.radians(-10), 0, 0))
    torus("Metal_TriggerGuard", (0, -0.02, -0.20), 0.085, 0.012, mats["metal"], root,
          (math.radians(90), 0, 0), 24, 8)
    cube("Metal_CockingHandle", (0.13, -0.40, 0.03), (0.18, 0.05, 0.05), mats["metal"], root, 0.010)
    cube("Metal_RearSight", (0, 0.05, 0.14), (0.08, 0.055, 0.21), mats["metal"], root, 0.012)
    cube("Metal_FrontSight", (0, 0.78, 0.13), (0.06, 0.055, 0.18), mats["metal"], root, 0.010)
    # PIAT bomb: broad shaped-charge head, narrow tail and retaining fins.
    uv_sphere("Military_HEATWarhead", (0, 1.22, 0), (0.155, 0.23, 0.155),
              mats["armor"], root, 32, 16)
    cylinder("Military_BombTail", (0, 1.50, 0), 0.055, 0.30, mats["armor_dark"], root,
             (math.radians(90), 0, 0), 20, 0.006)
    for fin in range(4):
        angle = math.radians(fin * 90)
        cube(f"Military_BombFin_{fin}",
             (math.cos(angle) * 0.085, 1.61, math.sin(angle) * 0.085),
             (0.018 if fin % 2 == 0 else 0.15, 0.20, 0.15 if fin % 2 == 0 else 0.018),
             mats["armor_dark"], root, 0.006)
    # Folded monopod and its feet add the distinctive PIAT underside silhouette.
    cylinder("Metal_Monopod", (0, 0.22, -0.10), 0.022, 0.45, mats["metal"], root,
             (math.radians(90), 0, math.radians(4)), 14, 0.004)
    cube("Metal_MonopodFoot", (0, 0.02, -0.11), (0.26, 0.055, 0.045), mats["metal"], root, 0.012)
    return root


def profiled_organic_mesh(name, rings, mat, parent, segments=16):
    """Create a smooth tapered body part from (z, x_radius, y_radius, y_offset) rings."""
    verts = []
    for z, radius_x, radius_y, offset_y in rings:
        for segment in range(segments):
            angle = math.tau * segment / segments
            verts.append((math.cos(angle) * radius_x,
                          offset_y + math.sin(angle) * radius_y, z))
    faces = []
    for ring_index in range(len(rings) - 1):
        start = ring_index * segments
        next_start = (ring_index + 1) * segments
        for segment in range(segments):
            next_segment = (segment + 1) % segments
            faces.append((start + segment, start + next_segment,
                          next_start + next_segment, next_start + segment))
    faces.append(tuple(reversed(range(segments))))
    last = (len(rings) - 1) * segments
    faces.append(tuple(last + i for i in range(segments)))
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    uv_layer = mesh.uv_layers.new(name="UVMap")
    ring_count = len(rings)
    for polygon in mesh.polygons:
        for loop_index in polygon.loop_indices:
            vertex_index = mesh.loops[loop_index].vertex_index
            ring_index = vertex_index // segments
            segment_index = vertex_index % segments
            uv_layer.data[loop_index].uv = (
                segment_index / max(1, segments - 1),
                ring_index / max(1, ring_count - 1),
            )
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.parent = parent
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def stahlhelm_mesh(mat, parent, segments=40):
    """Create an asymmetric M40-style shell with a raised brow and dropped rear skirt."""
    # ring: base z, x radius, y radius, y offset, front lift, rear drop
    rings = [
        (0.156, 0.146, 0.137, -0.010, 0.038, 0.020),
        (0.187, 0.158, 0.150, -0.006, 0.013, 0.006),
        (0.218, 0.154, 0.148, -0.003, 0.004, 0.002),
        (0.254, 0.141, 0.139, 0.000, 0.000, 0.000),
        (0.289, 0.112, 0.114, 0.002, 0.000, 0.000),
        (0.316, 0.067, 0.070, 0.003, 0.000, 0.000),
        (0.329, 0.028, 0.031, 0.003, 0.000, 0.000),
    ]
    vertices = []
    for base_z, radius_x, radius_y, offset_y, front_lift, rear_drop in rings:
        for segment in range(segments):
            angle = math.tau * segment / segments
            sine = math.sin(angle)
            z = base_z + front_lift * max(0.0, -sine) - rear_drop * max(0.0, sine)
            vertices.append((math.cos(angle) * radius_x,
                             offset_y + sine * radius_y, z))
    faces = []
    for ring_index in range(len(rings) - 1):
        first = ring_index * segments
        following = first + segments
        for segment in range(segments):
            next_segment = (segment + 1) % segments
            faces.append((first + segment, first + next_segment,
                          following + next_segment, following + segment))
    faces.append(tuple(reversed(range(segments))))
    top = (len(rings) - 1) * segments
    faces.append(tuple(top + index for index in range(segments)))
    mesh = bpy.data.meshes.new("Helmet_StahlhelmMesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new("Helmet_Stahlhelm", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.parent = parent
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def uniform_limb(name, length, top_radius, lower_radius, mat, parent):
    mid_radius = top_radius * 0.72 + lower_radius * 0.28
    lower_bulge = max(lower_radius * 1.14, mid_radius * 0.94)
    return profiled_organic_mesh(name,
        [(0, top_radius * 0.92, top_radius * 0.96, 0),
         (-length * 0.12, top_radius, top_radius * 1.02, -0.004),
         (-length * 0.33, top_radius * 0.97, top_radius, -0.006),
         (-length * 0.56, mid_radius, mid_radius * 0.98, 0.001),
         (-length * 0.74, lower_bulge, lower_bulge * 0.96, 0.006),
         (-length * 0.91, lower_radius * 1.03, lower_radius, 0.003),
         (-length, lower_radius * 0.95, lower_radius * 0.94, 0)],
        mat, parent, 18)


def aim_local_negative_z(obj, world_target):
    """Rotate an articulated pivot so its local -Z axis reaches a world-space target."""
    bpy.context.view_layer.update()
    origin = obj.matrix_world.translation
    direction = (Vector(world_target) - origin).normalized()
    desired_world = direction.to_track_quat("-Z", "Y")
    parent_world = obj.parent.matrix_world.to_quaternion() if obj.parent else None
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = (parent_world.inverted() @ desired_world
                               if parent_world else desired_world)
    bpy.context.view_layer.update()


def append_realistic_anatomical_head(parent, mats):
    """Append Blender Foundation CC0 scan-derived head geometry into our authored rig."""
    if not ANATOMY_HEAD_SOURCE.exists():
        raise FileNotFoundError(f"Missing CC0 anatomical source: {ANATOMY_HEAD_SOURCE}")

    prefix = "GEO-head_animation_realistic"
    with bpy.data.libraries.load(str(ANATOMY_HEAD_SOURCE), link=False) as (source, target):
        target.objects = [name for name in source.objects if name.startswith(prefix)]

    anatomy_root = empty("Anatomy_HeadSource", parent, (0, 0, -0.165))
    # Keep the dedicated scan near its native scale.  At 1.25x it rose above the helmet and
    # produced a caricatured oversized face; 1.12x matches the body scan's adult proportions
    # while leaving the jaw seated naturally in the tunic collar.
    anatomy_root.scale = (1.12, 1.12, 1.12)
    source_origin = Vector((1.4626, -0.0219, 0.4877))
    for obj in target.objects:
        if obj is None:
            continue
        bpy.context.collection.objects.link(obj)
        obj.parent = anatomy_root
        obj.location -= source_origin
        obj.data.materials.clear()
        if ".sclera." in obj.name:
            obj.name = "MarkingWhite_AnatomicalSclera"
            obj.data.materials.append(mats["white"])
        elif ".iris." in obj.name:
            obj.name = "Black_AnatomicalIris"
            obj.data.materials.append(mats["black"])
            # The scan's presentation irises are intentionally tiny. At gameplay distance
            # they vanished and left bright mannequin eyes, so enlarge each disc around its
            # own mesh centre without disturbing the anatomical placement.
            if len(obj.data.vertices) > 0:
                iris_center = (sum((vertex.co for vertex in obj.data.vertices), Vector()) /
                               len(obj.data.vertices))
                for vertex in obj.data.vertices:
                    vertex.co = iris_center + (vertex.co - iris_center) * 1.42
        else:
            obj.name = "Skin_AnatomicalHead"
            obj.data.materials.append(mats["skin"])
            # The source is a presentation bust with a small shoulder flare.  Remove that
            # hidden base so the scan terminates inside our tunic collar like a dressed head.
            edit_mesh = bmesh.new()
            edit_mesh.from_mesh(obj.data)
            bmesh.ops.delete(edit_mesh,
                             geom=[vert for vert in edit_mesh.verts if vert.co.z < 0.145],
                             context="VERTS")
            edit_mesh.to_mesh(obj.data)
            edit_mesh.free()
            for modifier in list(obj.modifiers):
                obj.modifiers.remove(modifier)
        if obj.type == "MESH":
            for polygon in obj.data.polygons:
                polygon.use_smooth = True
    return anatomy_root


def _edit_bone(edit_bones, name, head, tail, parent=None):
    result = edit_bones.new(name)
    result.head = head
    result.tail = tail
    result.parent = parent
    result.use_connect = False
    return result


def bone_anchor(name, armature, bone_name, world_location):
    """Create a gear anchor that follows an exported deform bone while retaining world axes."""
    anchor = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(anchor)
    anchor.empty_display_type = "PLAIN_AXES"
    anchor.empty_display_size = 0.10
    anchor.parent = armature
    anchor.parent_type = "BONE"
    anchor.parent_bone = bone_name
    anchor.matrix_world = Matrix.Translation(Vector(world_location))
    return anchor


def append_skinned_anatomical_body(parent, mats, cloth, partisan=False):
    """Build a posed, skinned CC0 anatomical body with WWII material segmentation."""
    body_source = ANATOMY_FEMALE_BODY_SOURCE if partisan else ANATOMY_BODY_SOURCE
    body_object_name = "CC0_Realistic_Female_Body" if partisan else "CC0_Realistic_Male_Body"
    if not body_source.exists():
        raise FileNotFoundError(f"Missing CC0 anatomical body source: {body_source}")

    with bpy.data.libraries.load(str(body_source), link=False) as (source, target):
        target.objects = [body_object_name]
    body = target.objects[0]
    bpy.context.collection.objects.link(body)
    body.name = "Uniform_AnatomicalBody_CC0_Skinned"
    body.location = (0, 0, -1.48)
    body.scale = (1.35, 1.35, 1.35)
    for modifier in list(body.modifiers):
        body.modifiers.remove(modifier)
    body.data.materials.clear()
    body.data.materials.append(cloth)
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Preserve the scan's human arm and forearm volumes for natural joint deformation.  Trim only
    # the terminal fingers (the authored leather gloves replace them after posing) and the feet,
    # which are fully enclosed by the field boots.
    edit_mesh = bmesh.new()
    edit_mesh.from_mesh(body.data)
    hand_cutoff = 0.480 if partisan else 0.505
    bmesh.ops.delete(edit_mesh,
                     geom=[vert for vert in edit_mesh.verts
                           if abs(vert.co.x) > hand_cutoff or vert.co.z < -1.18],
                     context="VERTS")
    # Close the trimmed wrist and foot loops. Open wrist boundaries rendered as black hollow
    # sleeves from the front and made the rifle grip look like a missing hand.
    boundary_edges = [edge for edge in edit_mesh.edges if edge.is_boundary]
    if boundary_edges:
        bmesh.ops.holes_fill(edit_mesh, edges=boundary_edges, sides=0)
    edit_mesh.to_mesh(body.data)
    edit_mesh.free()

    for polygon in body.data.polygons:
        polygon.use_smooth = True

    armature_data = bpy.data.armatures.new("Soldier_Anatomical_Rig")
    armature = bpy.data.objects.new("Soldier_Anatomical_Rig", armature_data)
    bpy.context.collection.objects.link(armature)
    armature.parent = parent
    bpy.context.view_layer.objects.active = armature
    armature.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    hips_bone = _edit_bone(armature_data.edit_bones, "Rig_Hips",
                           (0, 0, -0.36), (0, 0, 0.02))
    spine_bone = _edit_bone(armature_data.edit_bones, "Rig_Spine",
                            (0, 0, -0.30), (0, 0, 0.46), hips_bone)
    _edit_bone(armature_data.edit_bones, "Rig_Head",
               (0, 0, 0.43), (0, 0, 0.78), spine_bone)
    for side, label in ((-1, "Left"), (1, "Right")):
        upper_leg_bone = _edit_bone(armature_data.edit_bones, f"Rig_{label}UpperLeg",
                                    (side * 0.12, 0, -0.32),
                                    (side * 0.13, 0, -0.85), hips_bone)
        _edit_bone(armature_data.edit_bones, f"Rig_{label}Knee",
                   (side * 0.13, 0, -0.85), (side * 0.11, 0, -1.37), upper_leg_bone)
        shoulder_bone = _edit_bone(armature_data.edit_bones, f"Rig_{label}Shoulder",
                                   (side * 0.22, 0, 0.43),
                                   (side * 0.42, 0, 0.08), spine_bone)
        _edit_bone(armature_data.edit_bones, f"Rig_{label}Elbow",
                   (side * 0.42, 0, 0.08), (side * 0.56, 0, -0.27), shoulder_bone)
    bpy.ops.object.mode_set(mode="OBJECT")

    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")

    # Match the exact authored hand locations on the Lee-Enfield so the scan shoulders and
    # elbows deform into the same low-ready stance as the gameplay weapon.
    targets = {
        "Left": Vector((0.139, -0.057, 0.003)),
        "Right": Vector((-0.080, -0.254, -0.049)),
    }
    for label, coordinate in targets.items():
        target = bpy.data.objects.new(f"{label}_AnatomicalHandTarget", None)
        bpy.context.collection.objects.link(target)
        target.location = coordinate
        constraint = armature.pose.bones[f"Rig_{label}Elbow"].constraints.new("IK")
        constraint.target = target
        constraint.chain_count = 2
    bpy.context.view_layer.update()

    # Bake the evaluated deformation, promote the posed skeleton to rest, then reconnect the
    # preserved weights.  This gives Unity a clean rest hierarchy with no imported animation.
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

    # Remove the body scan's simplified head after deformation.  A dedicated higher-resolution
    # Blender Foundation head, complete with separate sclerae and irises, is attached to the
    # exported head bone below.  Soften the anatomical leg definition in X/Y and offset it just
    # off the skin: this turns the same continuously weighted surface into wool field trousers,
    # retaining natural knee bending without the gaps of separate rigid thigh/calf tubes.
    body_edit = bmesh.new()
    body_edit.from_mesh(body.data)
    upper_vertices = [vert for vert in body_edit.verts if -0.30 <= vert.co.z <= 0.41]
    for _ in range(2):
        bmesh.ops.smooth_vert(body_edit, verts=upper_vertices, factor=0.13,
                              use_axis_x=True, use_axis_y=True, use_axis_z=False)
    body_edit.normal_update()
    upper_looseness = 0.014 if partisan else 0.018
    for vert in upper_vertices:
        vert.co += vert.normal * upper_looseness
        if -0.04 < vert.co.z < 0.32 and vert.co.y < -0.105:
            # A wool tunic hangs from the chest instead of tracing every pectoral contour of
            # the anatomical scan. Pull the forward surface into a gently tapered cloth plane
            # while preserving the shoulder and side volumes used by the arm deformation.
            vertical_shape = abs(vert.co.z - 0.14) / 0.18
            cloth_front = -0.145 + min(1.0, vertical_shape) * 0.008
            vert.co.y = max(vert.co.y, cloth_front)

    leg_vertices = [vert for vert in body_edit.verts if vert.co.z < -0.30]
    for _ in range(3):
        bmesh.ops.smooth_vert(body_edit, verts=leg_vertices, factor=0.19,
                              use_axis_x=True, use_axis_y=True, use_axis_z=False)
    body_edit.normal_update()
    cloth_looseness = 0.022 if partisan else 0.028
    for vert in leg_vertices:
        vert.co += vert.normal * cloth_looseness
        if vert.co.z < -0.42 and abs(vert.co.x) > 0.055:
            leg_center = math.copysign(0.13, vert.co.x)
            if vert.co.z > -0.84:
                width_factor = 1.01 if partisan else 1.05
                depth_factor = 1.035 if partisan else 1.06
            else:
                width_factor = 1.05 if partisan else 1.11
                depth_factor = 1.055 if partisan else 1.09
            vert.co.x = leg_center + (vert.co.x - leg_center) * width_factor
            vert.co.y *= depth_factor
        if -0.54 < vert.co.z < -0.28 and abs(vert.co.x) < 0.145:
            # Flatten the central front into a trouser fly plane while retaining the natural
            # outer hip and thigh volumes from the scan.
            front_limit = -0.142 - abs(vert.co.x) * 0.13
            vert.co.y = max(vert.co.y, front_limit)
    bmesh.ops.delete(body_edit,
                     geom=[vert for vert in body_edit.verts if vert.co.z > 0.41],
                     context="VERTS")
    body_edit.to_mesh(body.data)
    body_edit.free()
    body.data.materials.clear()
    body.data.materials.append(cloth)

    for label in targets:
        bpy.data.objects.remove(bpy.data.objects[f"{label}_AnatomicalHandTarget"], do_unlink=True)

    return armature


def build_soldier(partisan=False):
    clear_scene()
    mats = palette()
    root = empty("Partisan_Scout" if partisan else "German_Rifleman")
    cloth = mats["partisan" if partisan else "uniform"]

    # The scan-derived underbody supplies real anatomy and heat-weighted deformation.  Rigid
    # WWII equipment follows world-aligned anchors parented to its exported gameplay bones.
    armature = append_skinned_anatomical_body(root, mats, cloth, partisan)
    hips = bone_anchor("Gear_Hips", armature, "Rig_Hips", (0, 0, -0.34))
    spine = bone_anchor("Gear_Spine", armature, "Rig_Spine", (0, 0, 0.11))
    head_rig = bone_anchor("Gear_Head", armature, "Rig_Head", (0, -0.01, 0.515))

    # The posed CC0 scan now supplies the tunic's shoulders, sleeves and rib-cage silhouette.
    # A full rigid shell previously erased those anatomical landmarks and made the soldiers
    # look like padded mannequins.  The webbing and belt define the tunic waist without another
    # solid layer over the hips, leaving a clean, natural trouser fork instead of a blocky skirt.
    collar_width = 0.060 if partisan else 0.066
    collar_height = 0.070 if partisan else 0.078
    cube("Uniform_CollarLeft", (-0.044 if partisan else -0.047, -0.169, 0.282),
         (collar_width, 0.020, collar_height),
         cloth, spine, 0.016, (0, math.radians(-15), math.radians(-7)))
    cube("Uniform_CollarRight", (0.044 if partisan else 0.047, -0.169, 0.282),
         (collar_width, 0.020, collar_height),
         cloth, spine, 0.016, (0, math.radians(15), math.radians(7)))
    for button_index in range(5):
        cylinder(f"Metal_CoatButton_{button_index}",
                 (0, -0.181, 0.18 - button_index * 0.105), 0.014, 0.014,
                 mats["metal"], spine, (math.radians(90), 0, 0), 12, 0.003)
    pocket_x = 0.14 if partisan else 0.16
    pocket_width = 0.092 if partisan else 0.112
    pocket_height = 0.072 if partisan else 0.086
    for pocket_side in (-1, 1):
        cube(f"Uniform_BreastPocket_{pocket_side}", (pocket_side * pocket_x, -0.178, 0.02),
             (pocket_width, 0.020, pocket_height), cloth, spine, 0.010,
             (0, math.radians(pocket_side * 3), math.radians(pocket_side * 2)))
    cube("Canvas_Belt", (0, -0.170, 0.08),
         (0.43 if partisan else 0.50, 0.036, 0.050 if partisan else 0.057),
         mats["canvas"], hips, 0.010)
    cube("Metal_BeltBuckle", (0, -0.201, 0.08),
         (0.068 if partisan else 0.084, 0.016, 0.054 if partisan else 0.060),
         mats["metal"], hips, 0.008)
    cube("Uniform_CoatFrontSeam", (0, -0.181, -0.035), (0.016, 0.010, 0.46),
         cloth, spine, 0.004)
    field_pack = loft("Canvas_FieldPack", [(0.145, 0.155, -0.15, 0.17),
                                             (0.245, 0.200, -0.18, 0.20),
                                             (0.335, 0.168, -0.14, 0.16)],
                      mats["canvas"], spine, 0.045)
    field_pack_flap = cube("Canvas_FieldPackFlap", (0, 0.344, 0.070), (0.31, 0.026, 0.130),
                           mats["canvas"], spine, 0.020, (math.radians(-5), 0, 0))
    blanket_roll = cylinder("Canvas_BlanketRoll", (0, 0.245, 0.235), 0.056, 0.34,
                            mats["canvas"], spine, (0, math.radians(90), 0), 20, 0.012)
    field_pack.scale = (0.82, 0.78, 0.84)
    field_pack_flap.scale = (0.82, 0.80, 0.82)
    blanket_roll.scale = (0.84, 0.82, 0.84)
    if partisan:
        field_pack.scale = (0.52, 0.50, 0.56)
        field_pack_flap.scale = (0.54, 0.56, 0.54)
        blanket_roll.scale = (0.52, 0.52, 0.52)
    for strap_side in (-1, 1):
        cube(f"Canvas_PackStrap_{strap_side}", (strap_side * 0.07, 0.363, 0.02),
             (0.035, 0.014, 0.31), mats["canvas"], spine, 0.005,
             (0, 0, math.radians(strap_side * 20)))
    bread_bag = cube("Canvas_BreadBag", (-0.33, 0.20, -0.13), (0.26, 0.17, 0.30),
                     mats["canvas"], spine, 0.045)
    canteen = cylinder("Metal_Canteen", (0.34, 0.20, -0.15), 0.10, 0.24,
                       mats["metal"], spine, vertices=24, bevel=0.018)
    bread_bag.scale = (0.80, 0.78, 0.82)
    canteen.scale = (0.80, 0.80, 0.82)
    if partisan:
        bread_bag.scale = (0.50, 0.50, 0.50)
        canteen.scale = (0.52, 0.52, 0.52)
    pouch_width = 0.060 if partisan else 0.076
    pouch_height = 0.056 if partisan else 0.070
    cube("Canvas_AmmoPouchL", (-0.145, -0.192, 0.02),
         (pouch_width, 0.038, pouch_height), mats["canvas"], hips, 0.012)
    cube("Canvas_AmmoPouchR", (0.145, -0.192, 0.02),
         (pouch_width, 0.038, pouch_height), mats["canvas"], hips, 0.012)
    for strap_side in (-1, 1):
        cube(f"Canvas_Webbing_{strap_side}", (strap_side * 0.14, -0.172, 0.02),
             (0.027 if partisan else 0.034, 0.018, 0.45 if partisan else 0.52),
             mats["canvas"], spine, 0.007,
             (0, math.radians(strap_side * 8), math.radians(strap_side * 13)))

    # A real M36/M40 field tunic falls below the belt. This softly profiled skirt straightens
    # the scan-derived waist and pelvis silhouette so it reads as wool tailoring, not a tight
    # anatomical bodysuit, while remaining attached to the animated hip chain.
    skirt_width = 0.245 if partisan else 0.275
    profiled_organic_mesh("Uniform_TunicSkirt",
        [(0.19, skirt_width * 0.91, 0.142, -0.006),
         (0.08, skirt_width, 0.154, -0.002),
         (-0.06, skirt_width * 1.02, 0.158, 0.004),
         (-0.20, skirt_width * 0.93, 0.145, 0.010)],
        cloth, hips, 24)

    # The scan-derived trousers remain one weighted surface through the knee.  Service boots and
    # gaiters overlap the trimmed feet and follow each exported lower-leg chain.
    for side in (-1, 1):
        label = "Left" if side < 0 else "Right"
        knee = bone_anchor(f"Gear_{label}Knee", armature, f"Rig_{label}Knee",
                           (side * 0.13, 0, -0.85))
        profiled_organic_mesh(f"Black_BootShaft_{side}",
            [(-0.235, 0.086, 0.079, 0.001), (-0.320, 0.084, 0.077, 0.000),
             (-0.405, 0.080, 0.074, -0.001)], mats["black"], knee, 18)
        ankle = empty(f"Gear_{label}Ankle", knee, (0, 0, -0.405))
        ankle.scale = (0.88, 0.90, 0.90)
        loft(f"Black_ServiceBootUpper_{side}",
             [(-0.225, 0.060, -0.198, -0.130), (-0.180, 0.073, -0.202, -0.096),
              (-0.110, 0.080, -0.204, -0.056), (-0.025, 0.078, -0.200, -0.018),
              (0.055, 0.066, -0.190, 0.010)],
             mats["black"], ankle, 0.034)
        uv_sphere(f"Black_ServiceBootToe_{side}", (0, -0.190, -0.150),
                  (0.072, 0.112, 0.060), mats["black"], ankle, 28, 14)
        cube(f"Black_ServiceBootSole_{side}", (0, -0.078, -0.210),
             (0.158, 0.330, 0.028), mats["black"], ankle, 0.010)
        for lace_index in range(3):
            cable(f"Black_BootLace_{side}_{lace_index}",
                  [(-0.045, -0.025 + lace_index * 0.022, -0.040 + lace_index * 0.018),
                   (0.045, -0.025 + lace_index * 0.022, -0.040 + lace_index * 0.018)],
                  0.0032, mats["black"], ankle)

    # The scan's shoulder and elbow chains are already baked to these exact rifle hand points.
    rifle = empty("Rig_Rifle", spine, (-0.095, -0.225, -0.170))
    rifle.rotation_euler = (math.radians(13), math.radians(1), math.radians(-58))
    rifle.scale = (0.64, 0.64, 0.64)
    stock_mesh("Wood_RifleStock", mats["wood"], rifle)
    cube("Metal_RifleReceiver", (0, 0.10, 0.075), (0.13, 0.30, 0.14), mats["metal"], rifle, 0.018)
    cylinder("Metal_RifleBarrel", (0, 0.54, 0.07), 0.018, 1.08, mats["metal"], rifle,
             (math.radians(90), 0, 0), 16, 0.004)
    cylinder("Metal_RifleBolt", (0.10, 0.04, 0.10), 0.022, 0.20, mats["metal"], rifle,
             (0, math.radians(90), 0), 14, 0.004)
    cube("Canvas_RifleSling", (-0.07, 0.38, -0.04), (0.035, 0.92, 0.025), mats["canvas"], rifle, 0.006)
    # Hands follow the anatomical elbow chains, not the rifle. The former rifle-parented hands
    # disappeared with the dropped weapon during death and could not cover the trimmed sleeve
    # openings reliably. These anchors stay with the body and sit slightly toward camera over
    # the closed wool cuffs.
    for hand_index, (label, hand_bone, hand_world, hand_rotation) in enumerate((
            ("Left", "Rig_LeftElbow", (0.139, -0.057, 0.003), -13),
            ("Right", "Rig_RightElbow", (-0.080, -0.254, -0.049), 11))):
        hand_anchor = bone_anchor(f"Gear_{label}Hand", armature, hand_bone, hand_world)
        hand = uv_sphere(f"Skin_AnatomicalHand_{hand_index}",
                         (0, -0.016, 0), (0.044, 0.052, 0.033),
                         mats["skin"], hand_anchor, 24, 12)
        hand.rotation_euler.z = math.radians(hand_rotation)
        for finger in range(4):
            cylinder(f"Skin_CurledHandFinger_{hand_index}_{finger}",
                     ((finger - 1.5) * 0.0088, -0.030, -0.019),
                     0.0034, 0.027, mats["skin"], hand_anchor,
                     (math.radians(90), 0, math.radians(hand_rotation)), 10, 0.0012)
    empty("Soldier_Muzzle", rifle, (0, 1.10, 0.07))

    profiled_organic_mesh("Uniform_SoftTunicNeck",
        [(-0.060, 0.054, 0.048, 0.006), (-0.018, 0.061, 0.053, 0.004),
         (0.018, 0.055, 0.048, 0.002)], cloth, head_rig, 24)
    append_realistic_anatomical_head(head_rig, mats)
    if partisan:
        # A close, irregular hairline and loose strands keep the scanned face from reading as
        # a bare mannequin under the cap.  The shapes sit behind the brow and remain fully
        # bone-anchored for the runtime head motion.
        profiled_organic_mesh("Black_PartisanHairCap",
            [(0.045, 0.108, 0.095, 0.020), (0.105, 0.118, 0.104, 0.026),
             (0.165, 0.112, 0.100, 0.030), (0.218, 0.086, 0.076, 0.032),
             (0.248, 0.038, 0.034, 0.030)],
            mats["black"], head_rig, 28)
        for hair_side in (-1, 1):
            for strand in range(3):
                x = hair_side * (0.092 + strand * 0.009)
                cable(f"Black_LooseHair_{hair_side}_{strand}",
                      [(x, -0.018 + strand * 0.018, 0.165),
                       (x + hair_side * 0.008, -0.030 + strand * 0.014, 0.095),
                       (x - hair_side * 0.004, -0.008 + strand * 0.016, 0.025)],
                      0.0065 - strand * 0.0008, mats["black"], head_rig)
            cable(f"Black_Eyebrow_{hair_side}",
                  [(hair_side * 0.072, -0.165, 0.157),
                   (hair_side * 0.047, -0.171, 0.162),
                   (hair_side * 0.025, -0.166, 0.158)],
                  0.0036, mats["black"], head_rig)
        torus("Canvas_ScarfRoll", (0, 0.002, 0.075), 0.105, 0.026,
              mats["canvas"], head_rig, (0, 0, math.radians(3)), 32, 10)
        cable("Canvas_ScarfTail", [(0.070, 0.050, 0.065), (0.120, 0.080, -0.015),
                                    (0.145, 0.070, -0.095)],
              0.018, mats["canvas"], head_rig)
        partisan_beret = profiled_organic_mesh("Black_PartisanBeret",
            [(0.171, 0.124, 0.116, 0.010), (0.191, 0.155, 0.135, 0.017),
             (0.216, 0.168, 0.142, 0.027), (0.239, 0.135, 0.108, 0.036),
             (0.252, 0.050, 0.040, 0.040)],
            mats["black"], head_rig, 30)
        partisan_beret.location.z = 0.055
        partisan_beret.rotation_euler = (math.radians(-3), math.radians(-5), math.radians(-7))
        torus("Black_BeretBand", (0, 0.010, 0.233), 0.124, 0.007,
              mats["black"], head_rig, (0, 0, math.radians(3)), 32, 8)
        cylinder("Metal_PartisanCapBadge", (-0.035, -0.132, 0.262), 0.014, 0.005,
                 mats["metal"], head_rig, (math.radians(90), 0, 0), 18, 0.003)
    else:
        for brow_side in (-1, 1):
            cable(f"Black_GermanEyebrow_{brow_side}",
                  [(brow_side * 0.073, -0.165, 0.157),
                   (brow_side * 0.048, -0.171, 0.162),
                   (brow_side * 0.024, -0.166, 0.158)],
                  0.0034, mats["black"], head_rig)
        stahlhelm = stahlhelm_mesh(mats["enemy_dark"], head_rig)
        stahlhelm.scale = (0.94, 0.96, 0.96)
        # Keep the lower shell itself as the skirt.  A former full circular rim read as a broad
        # mushroom brim from the front; the narrower field band now sits into the shell instead.
        torus("Canvas_HelmetFieldBand", (0, -0.007, 0.211), 0.132, 0.006,
              mats["canvas"], head_rig, (0, 0, 0), 40, 8)
        for vent_side in (-1, 1):
            uv_sphere(f"Metal_HelmetVent_{vent_side}",
                      (vent_side * 0.142, -0.010, 0.274), (0.009, 0.007, 0.009),
                      mats["metal"], head_rig, 16, 8)
        cable("Black_Chinstrap", [(-0.142, -0.012, 0.175), (-0.120, -0.080, 0.080),
                                   (-0.052, -0.116, 0.025), (0.052, -0.116, 0.025),
                                   (0.120, -0.080, 0.080), (0.142, -0.012, 0.175)],
              0.0038, mats["black"], head_rig)

    return root


def vertical_card(name, width, height, z, angle, mat, parent):
    verts = [(-width/2, 0, 0), (width/2, 0, 0), (width/2, 0, height), (-width/2, 0, height)]
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], [(0, 1, 2, 3)])
    mesh.uv_layers.new(name="UVMap")
    uvs = [(0, 0), (1, 0), (1, 1), (0, 1)]
    for loop in mesh.loops:
        mesh.uv_layers.active.data[loop.index].uv = uvs[loop.vertex_index]
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location.z = z
    obj.rotation_euler.z = math.radians(angle)
    obj.data.materials.append(mat)
    obj.parent = parent
    return obj


def build_tree(cypress=False):
    clear_scene()
    mats = palette()
    root = empty("Italian_Cypress" if cypress else "Ancient_Olive_Tree")
    if cypress:
        cylinder("Wood_Trunk", (0, 0, 2.55), 0.14, 5.10, mats["wood"], root, vertices=20, bevel=0.018)
        for i, angle in enumerate((0, 30, 60, 90, 120, 150)):
            card = vertical_card(f"Foliage_Cypress_{i}", 1.46 + (i % 2) * 0.16,
                                 5.85 - (i % 3) * 0.12, 0.10, angle,
                                 mats["foliage"], root)
            card.location.x = math.sin(i * 1.73) * 0.075
            card.location.y = math.cos(i * 1.29) * 0.065
    else:
        cylinder("Wood_TwistedTrunk", (0, 0, 1.15), 0.23, 2.30, mats["wood"], root,
                 (0, math.radians(7), math.radians(5)), 24, 0.035)
        for branch_index, (side, angle, y_offset) in enumerate((
                (-1, -38, -0.16), (1, 40, 0.12), (-1, -18, 0.38), (1, 22, -0.34))):
            cylinder(f"Wood_Branch_{branch_index}", (side * 0.42, y_offset, 2.06),
                     0.080 + (branch_index % 2) * 0.022, 1.38,
                     mats["wood"], root,
                     (math.radians(y_offset * 15), math.radians(side * 34), math.radians(angle)),
                     18, 0.022)
        olive_clusters = (
            (0, 2.65, 2.15, -0.92, -0.10, 1.84),
            (38, 2.75, 2.05, 0.88, 0.18, 1.96),
            (76, 2.50, 1.92, -0.35, 0.52, 2.35),
            (112, 2.65, 2.06, 0.30, -0.48, 2.25),
            (148, 2.35, 1.84, -1.06, 0.36, 2.48),
            (24, 2.40, 1.90, 1.03, -0.28, 2.52),
            (92, 2.75, 1.95, 0.02, 0.02, 2.78),
            (136, 2.10, 1.68, 0.04, 0.68, 2.58),
        )
        for i, (angle, width, height, x, y, z) in enumerate(olive_clusters):
            card = vertical_card(f"Foliage_Olive_{i}", width, height, z,
                                 angle, mats["foliage"], root)
            card.location.x = x
            card.location.y = y
    combine_static_architecture(root)
    return root


def build_shrub():
    clear_scene()
    mats = palette()
    root = empty("Mediterranean_Shrub")
    for i, (x, y, lean) in enumerate(((-0.24, 0.05, -18), (0.20, -0.08, 16),
                                      (-0.08, 0.18, -7), (0.11, 0.16, 9), (0, -0.16, 3))):
        cylinder(f"Wood_ShrubBranch_{i}", (x, y, 0.48), 0.028 + (i % 2) * 0.008,
                 0.95 + (i % 3) * 0.12, mats["wood"], root,
                 (0, math.radians(lean), math.radians(lean * 0.55)), 12, 0.006)
    cards = ((0, 1.25, 1.05, 0.56, -0.24), (29, 1.28, 1.12, 0.60, 0.22),
             (58, 1.22, 1.00, 0.54, -0.03), (87, 1.30, 1.08, 0.62, 0.08),
             (116, 1.18, 0.98, 0.50, -0.16), (145, 1.26, 1.04, 0.58, 0.18),
             (174, 1.14, 0.92, 0.48, 0.00))
    for i, (angle, width, height, z, x) in enumerate(cards):
        card = vertical_card(f"Foliage_Shrub_{i}", width, height, z, angle, mats["foliage"], root)
        card.location.x = x
        card.location.y = math.sin(i * 1.67) * 0.20
    combine_static_architecture(root)
    return root


def arch_wedge(name, start_degrees, end_degrees, inner_radius, outer_radius,
               center_z, depth, mat, parent):
    """Create a true tapered voussoir in the X/Z plane with a deep masonry return."""
    start = math.radians(start_degrees)
    end = math.radians(end_degrees)
    front = -depth * 0.5
    back = depth * 0.5

    def point(radius, angle, y):
        return (math.cos(angle) * radius, y, center_z + math.sin(angle) * radius)

    verts = [
        point(inner_radius, start, front), point(outer_radius, start, front),
        point(outer_radius, end, front), point(inner_radius, end, front),
        point(inner_radius, start, back), point(outer_radius, start, back),
        point(outer_radius, end, back), point(inner_radius, end, back),
    ]
    faces = [
        (0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1),
        (3, 2, 6, 7), (1, 5, 6, 2), (0, 3, 7, 4),
    ]
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.parent = parent
    apply_bevel(obj, 0.045, 3)
    return obj


def build_south_gate():
    """Author the battered 18th-century gate at the Level 1 southern approach."""
    clear_scene()
    mats = palette()
    root = empty("Damaged_South_Gate")

    pier_x = 4.05
    pier_width = 2.15
    pier_depth = 2.78
    pier_height = 4.18
    for side in (-1, 1):
        cube("StoneDark_MortarPierCore", (side * pier_x, 0, pier_height * 0.5),
             (pier_width, pier_depth, pier_height), mats["stone_dark"], root, 0.075)
        for course in range(10):
            pieces = 3 if course % 2 == 0 else 2
            usable_width = pier_width - 0.10
            stone_width = usable_width / pieces
            for piece in range(pieces):
                local_x = -usable_width * 0.5 + stone_width * (piece + 0.5)
                seed = course * 19 + piece * 7 + (1 if side > 0 else 0)
                x_jitter = ((seed % 5) - 2) * 0.008
                z_jitter = (((seed * 3) % 5) - 2) * 0.009
                depth_jitter = ((seed * 11) % 4) * 0.012
                stone = cube("Stone_GateAshlar", (side * pier_x + local_x + x_jitter,
                             -pier_depth * 0.5 - 0.035 - depth_jitter,
                             0.225 + course * 0.42 + z_jitter),
                             (stone_width - 0.055, 0.20 + depth_jitter, 0.365),
                             mats["stone"] if seed % 4 else mats["stone_dark"], root, 0.045)
                stone.rotation_euler.y = math.radians(((seed % 5) - 2) * 0.28)

        # Large corner quoins wrap around the reveal and prevent a flat facade-card look.
        for course in range(7):
            z = 0.34 + course * 0.56
            cube("StoneDark_GateQuoinInner", (side * (pier_x - 0.98), -0.98, z),
                 (0.42, 0.78, 0.46), mats["stone_dark"], root, 0.055,
                 (0, math.radians(side * ((course % 3) - 1) * 0.8), 0))
            cube("Stone_GateQuoinOuter", (side * (pier_x + 0.98), -0.96, z + 0.03),
                 (0.40, 0.82, 0.45), mats["stone"], root, 0.055,
                 (0, math.radians(-side * ((course % 2) * 1.1)), 0))

    voussoir_count = 27
    segment = 180.0 / voussoir_count
    for block in range(voussoir_count):
        if block == 13:
            continue
        gap = 0.42 + (block % 3) * 0.06
        radial_wear = ((block * 17) % 7 - 3) * 0.018
        arch_wedge("StoneDark_ArchVoussoir" if block % 5 == 0 else "Stone_ArchVoussoir",
                   block * segment + gap, (block + 1) * segment - gap,
                   2.94 + radial_wear, 3.72 + radial_wear,
                   3.78, 2.92 + (block % 2) * 0.025,
                   mats["stone_dark"] if block % 5 == 0 else mats["stone"], root)

    # Ragged spandrel remnants and small shell scars make the ruin asymmetrical.
    left_remnants = [(-4.45, 4.39), (-3.64, 4.40), (-4.37, 4.86),
                     (-3.55, 4.88), (-4.36, 5.35), (-4.43, 5.82)]
    right_remnants = [(3.65, 4.38), (4.42, 4.39), (4.39, 4.86)]
    for index, (x, z) in enumerate(left_remnants + right_remnants):
        width = 0.72 + (index % 3) * 0.08
        block = cube("Stone_BrokenSpandrel", (x, 0.01, z),
                     (width, 2.72, 0.39), mats["stone_dark"] if index % 4 == 0 else mats["stone"],
                     root, 0.055, (math.radians((index % 3) - 1),
                                  math.radians((index % 4) * 0.5),
                                  math.radians(-2.2 + (index % 5))))
        block.scale.x *= 0.94 + (index % 2) * 0.05

    # Bent wrought-iron gate leaf, torn from its upper hinge.
    cube("Metal_GateHingePost", (-3.22, -1.50, 1.48), (0.16, 0.16, 2.92),
         mats["metal"], root, 0.025, (0, math.radians(-7), math.radians(4)))
    for bar in range(6):
        x = -2.88 + bar * 0.38
        height = 2.34 - bar * 0.10
        cube("Metal_BentGateBar", (x, -1.53, 1.24 - bar * 0.025),
             (0.085, 0.085, height), mats["metal"], root, 0.018,
             (0, math.radians(-17 - bar * 5), 0))
    cube("Metal_TwistedGateCrossrail", (-1.95, -1.53, 1.24), (2.70, 0.095, 0.095),
         mats["metal"], root, 0.018, (0, math.radians(-11), math.radians(-7)))
    cube("Metal_LowerGateCrossrail", (-2.04, -1.53, 0.63), (2.38, 0.085, 0.085),
         mats["metal"], root, 0.018, (0, math.radians(-8), math.radians(-4)))

    # Rubble pieces are authored and bevelled, avoiding razor-edged primitive cubes in Unity.
    for rubble in range(38):
        side = -1 if rubble % 2 == 0 else 1
        x = side * (2.82 + (rubble % 8) * 0.28)
        y = -1.36 + ((rubble * 37) % 21) * 0.13
        z = 0.13 + (rubble % 3) * 0.055
        dimensions = (0.27 + (rubble % 5) * 0.055,
                      0.30 + (rubble % 4) * 0.07,
                      0.20 + (rubble % 3) * 0.055)
        cube("StoneDark_GateRubble" if rubble % 4 == 0 else "Stone_GateRubble",
             (x, y, z), dimensions,
             mats["stone_dark"] if rubble % 4 == 0 else mats["stone"], root, 0.045,
             (math.radians((rubble * 13) % 34), math.radians((rubble * 29) % 51),
              math.radians((rubble * 17) % 46)))

    # Soot and damp patches sit just proud of the front stones and catch the wet evening light.
    for patch_index, (x, z, width, height) in enumerate((
            (-4.24, 1.18, 0.58, 0.42), (-3.70, 2.52, 0.42, 0.70),
            (4.28, 0.72, 0.64, 0.38), (3.78, 2.91, 0.38, 0.54))):
        cube("StoneDark_WeatherStain", (x, -1.535, z), (width, 0.025, height),
             mats["stone_dark"], root, 0.018,
             (0, 0, math.radians(-8 + patch_index * 5)))

    combine_static_architecture(root)
    return root


def roof_prism(name, width, depth, base_z, rise, mat, parent):
    verts = [(-width/2, -depth/2, base_z), (width/2, -depth/2, base_z), (0, -depth/2, base_z+rise),
             (-width/2, depth/2, base_z), (width/2, depth/2, base_z), (0, depth/2, base_z+rise)]
    faces = [(0, 1, 2), (3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)]
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], faces)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.parent = parent
    apply_bevel(obj, 0.035, 2)
    return obj


def louvered_shutter(name, location, width, height, mats, parent, rotation_z=0.0,
                     material_tag="Wood"):
    """Build a period timber shutter from a frame, tilted slats, hinges and worn inserts."""
    panel = empty(name, parent, location)
    panel.rotation_euler = (0, 0, rotation_z)
    rail_width = max(0.065, width * 0.16)
    cube(f"{material_tag}_ShutterFrameLeft", (-width * 0.42, 0, 0),
         (rail_width, 0.085, height), mats["wood"], panel, 0.014, bevel_segments=1)
    cube(f"{material_tag}_ShutterFrameRight", (width * 0.42, 0, 0),
         (rail_width, 0.085, height), mats["wood"], panel, 0.014, bevel_segments=1)
    cube(f"{material_tag}_ShutterFrameTop", (0, 0, height * 0.45),
         (width, 0.09, 0.12), mats["wood"], panel, 0.014, bevel_segments=1)
    cube(f"{material_tag}_ShutterFrameBottom", (0, 0, -height * 0.45),
         (width, 0.09, 0.12), mats["wood"], panel, 0.014, bevel_segments=1)

    slat_count = max(7, int(height / 0.16))
    for slat in range(slat_count):
        z = -height * 0.36 + slat * (height * 0.72 / max(1, slat_count - 1))
        cube(f"{material_tag}_ShutterLouver_{slat}", (0, -0.012, z),
             (width * 0.70, 0.075, 0.090), mats["wood"], panel, 0.010,
             (math.radians(-17), 0, 0), bevel_segments=1)

    brace = cube(f"{material_tag}_ShutterDiagonalBrace", (0, -0.060, 0),
                 (0.085, 0.055, height * 0.68), mats["wood"], panel, 0.012,
                 (0, math.radians(24), 0), bevel_segments=1)
    brace.rotation_euler.y = math.radians(24)
    for hinge_z in (-height * 0.31, height * 0.31):
        cube("Metal_ShutterStrapHinge", (-width * 0.38, -0.066, hinge_z),
             (width * 0.44, 0.035, 0.045), mats["metal"], panel, 0.006,
             bevel_segments=1)
        cylinder("Metal_ShutterHingePin", (-width * 0.49, -0.068, hinge_z), 0.020,
                 0.12, mats["metal"], panel, vertices=12, bevel=0.003)

    for wear_index, wear_z in enumerate((-height * 0.28, height * 0.13, height * 0.33)):
        cube(f"{material_tag}_ShutterWear_{wear_index}",
             ((wear_index - 1) * width * 0.16, -0.052, wear_z),
             (width * 0.13, 0.014, 0.035), mats["wood"], panel, 0.004,
             (0, math.radians((wear_index - 1) * 7), 0), bevel_segments=1)
    return panel


def combine_static_architecture(root):
    """Flatten a house into a handful of material batches for practical Unity draw-call counts."""
    def semantic_key(obj_name):
        for tag in ("WoodPaintRed", "WoodPaintGreen", "WoodPaintBlue", "Foliage", "StoneDark",
                    "Stone", "Roof", "Glass", "Metal", "Canvas", "WoodDark", "Wood"):
            if tag in obj_name:
                return tag
        return "Architecture"

    groups = {}
    meshes = [obj for obj in root.children_recursive if obj.type == "MESH"]
    for obj in meshes:
        world_matrix = obj.matrix_world.copy()
        obj.parent = root
        obj.matrix_world = world_matrix
        groups.setdefault(semantic_key(obj.name), []).append(obj)

    for key, objects in groups.items():
        if not objects:
            continue
        bpy.ops.object.select_all(action="DESELECT")
        for obj in objects:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = objects[0]
        if len(objects) > 1:
            bpy.ops.object.join()
        objects[0].name = f"{key}_CombinedArchitecture"
        objects[0].parent = root

    for obj in list(root.children_recursive):
        if obj.type == "EMPTY":
            bpy.data.objects.remove(obj, do_unlink=True)


def build_house(variant=0):
    clear_scene()
    mats = palette()
    root = empty(f"Italian_House_{chr(65+variant)}")
    shutter_tag = ("WoodPaintRed", "WoodPaintGreen", "WoodPaintBlue")[variant]
    width = 8.0
    depth = 7.5 + variant * 0.35
    height = 5.7 + variant * 0.45
    cube("Stone_Walls", (0, 0, height/2), (width, depth, height), mats["stone"], root, 0.075)
    roof_prism("Roof_Terracotta", width + 0.65, depth + 0.75, height, 1.35, mats["roof"], root)
    facade_y = -depth/2 - 0.045
    door_x = -1.65 if variant == 1 else 0.0
    cube("Glass_DoorRecess", (door_x, facade_y, 1.25), (1.25, 0.08, 2.50), mats["glass"], root, 0.05)
    cube("WoodDark_FrontDoor", (door_x, facade_y-0.055, 1.25),
         (1.14, 0.095, 2.38), mats["wood"], root, 0.045)
    for panel_x in (-0.27, 0.27):
        for panel_z, panel_height in ((0.64, 0.70), (1.58, 0.82)):
            cube("Wood_FrontDoorRaisedPanel", (door_x + panel_x, facade_y-0.112, panel_z),
                 (0.42, 0.028, panel_height), mats["wood"], root, 0.018)
    cube("WoodDark_DoorKickPlate", (door_x, facade_y-0.119, 0.22),
         (1.02, 0.025, 0.24), mats["wood"], root, 0.012)
    cube("Stone_DoorFrameTop", (door_x, facade_y-0.08, 2.58), (1.62, 0.18, 0.20),
         mats["stone_dark"], root, 0.025)
    for side in (-1, 1):
        cube(f"Stone_DoorFrame_{side}", (door_x + side * 0.72, facade_y-0.08, 1.30),
             (0.18, 0.18, 2.56), mats["stone_dark"], root, 0.025)
    cylinder("Metal_DoorHandle", (door_x + 0.38, facade_y-0.105, 1.23), 0.035, 0.06,
             mats["metal"], root, (math.radians(90), 0, 0), 16, 0.006)
    for x in (-2.25, 0, 2.25):
        if abs(x - door_x) < 0.5:
            continue
        cube("Glass_WindowLower", (x, facade_y, 1.55), (1.05, 0.075, 1.35), mats["glass"], root, 0.025)
        cube("Wood_WindowMullionLowerV", (x, facade_y-0.05, 1.55), (0.055, 0.045, 1.28),
             mats["wood"], root, 0.010)
        cube("Wood_WindowMullionLowerH", (x, facade_y-0.052, 1.55), (0.98, 0.045, 0.055),
             mats["wood"], root, 0.010)
        for sx in (-0.72, 0.72):
            swing = (14 + variant * 7 + int(abs(x) * 3)) * (-1 if sx < 0 else 1)
            louvered_shutter("Wood_LouveredShutterLower", (x+sx, facade_y-0.035, 1.55),
                             0.48, 1.48, mats, root, math.radians(swing), shutter_tag)
    for x in (-2.25, 0, 2.25):
        cube("Glass_WindowUpper", (x, facade_y, 4.05), (1.05, 0.075, 1.42), mats["glass"], root, 0.025)
        cube("Wood_WindowMullionUpperV", (x, facade_y-0.05, 4.05), (0.055, 0.045, 1.34),
             mats["wood"], root, 0.010)
        cube("Wood_WindowMullionUpperH", (x, facade_y-0.052, 4.05), (0.98, 0.045, 0.055),
             mats["wood"], root, 0.010)
        cube("Stone_WindowLintel", (x, facade_y-0.06, 4.86), (1.45, 0.18, 0.18), mats["stone_dark"], root, 0.025)
        cube("Stone_WindowSill", (x, facade_y-0.08, 3.25), (1.42, 0.22, 0.15), mats["stone_dark"], root, 0.025)
        for sx in (-0.72, 0.72):
            swing = (22 + variant * 8 + int(abs(x) * 2)) * (-1 if sx < 0 else 1)
            louvered_shutter("Wood_LouveredShutterUpper", (x+sx, facade_y-0.04, 4.05),
                             0.48, 1.52, mats, root, math.radians(swing), shutter_tag)
    if variant != 2:
        cube("Stone_BalconySlab", (0, facade_y-0.65, 3.22), (4.05, 1.25, 0.18), mats["stone_dark"], root, 0.025)
        for x in (-1.85, -1.25, -0.65, 0, 0.65, 1.25, 1.85):
            cylinder("Metal_BalconyPost", (x, facade_y-1.18, 3.78), 0.025, 1.10, mats["metal"], root,
                     vertices=12, bevel=0.004)
        cube("Metal_BalconyRail", (0, facade_y-1.18, 4.31), (4.0, 0.055, 0.055), mats["metal"], root, 0.008)
        # Slender diagonal brackets give the balcony believable support without the former
        # blockout-like mass beneath the slab.
        for bracket_x in (-1.55, -0.52, 0.52, 1.55):
            cube("Metal_BalconyBrace", (bracket_x, facade_y-0.66, 2.88),
                 (0.055, 0.86, 0.055), mats["metal"], root, 0.008,
                 (math.radians(-36), 0, 0), bevel_segments=1)
    cube("Wood_Drainpipe", (width/2-0.25, facade_y-0.10, height*0.48), (0.12, 0.12, height*0.96), mats["metal"], root, 0.015)
    cylinder("Metal_RainGutterFront", (0, facade_y-0.12, height+0.04), 0.075, width+0.42,
             mats["metal"], root, (0, math.radians(90), 0), 16, 0.008)
    cylinder("Metal_RainGutterRear", (0, -facade_y+0.12, height+0.04), 0.075, width+0.42,
             mats["metal"], root, (0, math.radians(90), 0), 16, 0.008)
    cube("Stone_ChippedPatch", (-2.8, facade_y-0.07, 2.7), (0.9, 0.07, 1.4), mats["stone_dark"], root, 0.025,
         (0, 0, math.radians(8)))
    # Fully dress rear and side elevations. These are frequently seen down the FPS street
    # and previously read as blank blockout walls.
    rear_y = depth/2 + 0.045
    for level_z in (1.60, 4.08):
        for x in (-2.25, 0, 2.25):
            cube("Glass_RearWindow", (x, rear_y, level_z), (1.02, 0.075, 1.34), mats["glass"], root, 0.025)
            cube("Wood_RearMullionV", (x, rear_y+0.05, level_z), (0.055, 0.045, 1.28),
                 mats["wood"], root, 0.010)
            cube("Wood_RearMullionH", (x, rear_y+0.052, level_z), (0.96, 0.045, 0.055),
                 mats["wood"], root, 0.010)
            cube("Stone_RearLintel", (x, rear_y+0.08, level_z+0.77), (1.38, 0.20, 0.16),
                 mats["stone_dark"], root, 0.022)
            cube("Stone_RearSill", (x, rear_y+0.08, level_z-0.77), (1.36, 0.20, 0.14),
                 mats["stone_dark"], root, 0.022)
            for sx in (-0.69, 0.69):
                swing = (9 + variant * 5 + int(level_z)) * (1 if sx < 0 else -1)
                louvered_shutter("Wood_LouveredRearShutter", (x+sx, rear_y+0.04, level_z),
                                 0.45, 1.46, mats, root, math.radians(swing), shutter_tag)
    for wall_side in (-1, 1):
        side_x = wall_side * (width/2 + 0.045)
        for level_z in (1.62, 4.05):
            for y in (-2.15, 0.15, 2.30):
                cube("Glass_SideWindow", (side_x, y, level_z), (0.075, 1.02, 1.34),
                     mats["glass"], root, 0.025)
                cube("Wood_SideMullionV", (side_x + wall_side*0.05, y, level_z),
                     (0.045, 0.055, 1.28), mats["wood"], root, 0.010)
                cube("Wood_SideMullionH", (side_x + wall_side*0.052, y, level_z),
                     (0.045, 0.96, 0.055), mats["wood"], root, 0.010)
                cube("Stone_SideLintel", (side_x + wall_side*0.08, y, level_z+0.77),
                     (0.20, 1.38, 0.16), mats["stone_dark"], root, 0.022)
                cube("Stone_SideSill", (side_x + wall_side * 0.08, y, level_z-0.77),
                     (0.20, 1.36, 0.14), mats["stone_dark"], root, 0.022)
                for sy in (-0.69, 0.69):
                    swing = (11 + variant * 6) * (1 if sy < 0 else -1)
                    louvered_shutter("Wood_LouveredSideShutter",
                                     (side_x + wall_side * 0.04, y+sy, level_z),
                                     0.45, 1.46, mats, root,
                                     math.radians(90 + wall_side * swing), shutter_tag)
    # Each quoin is now a pair of shallow stones wrapping the corner.  The old single cubes
    # projected too far from both walls and read as giant toy blocks in the Unity street view.
    for corner_x in (-width/2-0.03, width/2+0.03):
        for corner_y in (-depth/2-0.03, depth/2+0.03):
            for course in range(10):
                stone_z = 0.30 + course * 0.56
                long_face = 0.52 + (course % 2) * 0.10
                short_face = 0.16
                cube(f"Stone_CornerQuoinFront_{course}",
                     (corner_x, corner_y, stone_z),
                     (long_face, short_face, 0.30), mats["stone_dark"], root, 0.018,
                     (0, 0, math.radians((course % 3 - 1) * 1.5)))
                cube(f"Stone_CornerQuoinSide_{course}",
                     (corner_x, corner_y, stone_z + 0.012),
                     (short_face, long_face, 0.30), mats["stone_dark"], root, 0.018,
                     (0, 0, math.radians(((course + 1) % 3 - 1) * 1.2)))
    for foundation_y in (-depth/2-0.045, depth/2+0.045):
        cube("Stone_FoundationCourse", (0, foundation_y, 0.28), (width+0.20, 0.18, 0.55),
             mats["stone_dark"], root, 0.025)
    chimney_x = -2.35 if variant != 1 else 2.25
    cube("Stone_Chimney", (chimney_x, 0.95, height+1.30), (0.75, 0.75, 2.15),
         mats["stone_dark"], root, 0.055)
    cube("Stone_ChimneyCap", (chimney_x, 0.95, height+2.42), (0.92, 0.92, 0.18),
         mats["stone"], root, 0.025)
    # Proper overlapping terracotta tiles replace the former long cylinders that read as
    # unfinished roof beams from street level.
    roof_angle = math.atan2(1.35, width * 0.5)
    for roof_side in (-1, 1):
        for tile_column in range(10):
            x = roof_side * (0.24 + tile_column * ((width * 0.5 - 0.42) / 9))
            z = height + 1.35 * (1 - abs(x) / (width * 0.5)) + 0.055
            for tile_row in range(9):
                y = -depth * 0.5 - 0.18 + tile_row * ((depth + 0.36) / 8)
                cube(f"Roof_TerracottaTile_{roof_side}_{tile_column}_{tile_row}",
                     (x, y, z), (0.42, 0.82, 0.085), mats["roof"], root, 0.025,
                     (0, -roof_side * roof_angle, 0))
    cylinder("Roof_RidgeCap", (0, 0, height+1.39), 0.13, depth+0.68, mats["roof"], root,
             (math.radians(90), 0, 0), 18, 0.012)
    # Ground-floor identity and weathering keep repeated modular houses from looking unfinished.
    if variant == 0:
        cube("Wood_ShopAwning", (1.45, facade_y-0.62, 2.65), (2.55, 1.15, 0.10),
             mats["canvas"], root, 0.030, (math.radians(8), 0, 0))
        cube("Wood_ShopSign", (1.45, facade_y-0.17, 3.00), (2.30, 0.16, 0.45),
             mats["wood"], root, 0.035)
    elif variant == 1:
        louvered_shutter("Wood_LouveredWineShutter", (2.22, facade_y-0.10, 1.38),
                         1.18, 1.68, mats, root, math.radians(-7), shutter_tag)
    else:
        cube("Stone_ArchedShopLintel", (0, facade_y-0.14, 2.72), (3.15, 0.22, 0.28),
             mats["stone_dark"], root, 0.045)
        cube("Glass_Shopfront", (0, facade_y-0.08, 1.50), (2.82, 0.10, 2.10),
             mats["glass"], root, 0.035)
        for mullion_x in (-0.90, 0, 0.90):
            cube("Wood_ShopfrontMullion", (mullion_x, facade_y-0.15, 1.50),
                 (0.075, 0.07, 2.05), mats["wood"], root, 0.012)
    # Small planted window boxes make the repeated homes feel inhabited and carry foliage
    # into the street composition rather than leaving all greenery beyond the façades.
    planter_windows = (-2.25, 2.25) if variant != 1 else (0, 2.25)
    for planter_index, planter_x in enumerate(planter_windows):
        cube("Wood_WindowPlanter", (planter_x, facade_y-0.24, 3.38),
             (0.92, 0.34, 0.25), mats["wood"], root, 0.022)
        for leaf_index in range(3):
            leaf_x = planter_x + (leaf_index - 1) * 0.27
            uv_sphere("Foliage_WindowHerb", (leaf_x, facade_y-0.30,
                      3.60 + 0.04 * ((leaf_index + planter_index) % 2)),
                      (0.24, 0.16, 0.22), mats["foliage"], root, segments=12, rings=6)

    # A sagging rear clothesline and a few irregular cloth pieces add human scale without
    # turning the mission route into a picturesque, untouched village.
    if variant == 1:
        cable("Metal_RearClothesline", [(-2.65, rear_y+0.32, 5.12),
              (0, rear_y+0.40, 4.88), (2.65, rear_y+0.32, 5.12)],
              0.010, mats["metal"], root)
        cube("Canvas_LaundrySheet", (-1.12, rear_y+0.35, 4.58),
             (0.86, 0.035, 0.78), mats["canvas"], root, 0.012,
             (0, 0, math.radians(-3)), bevel_segments=1)
        cube("Canvas_LaundryTowel", (1.08, rear_y+0.36, 4.68),
             (0.55, 0.035, 0.62), mats["canvas"], root, 0.010,
             (0, 0, math.radians(4)), bevel_segments=1)
    cable("Stone_FacadeCrackA", [(-3.10, facade_y-0.12, 5.25), (-2.78, facade_y-0.14, 4.62),
                                  (-2.95, facade_y-0.15, 4.05), (-2.55, facade_y-0.14, 3.48)],
          0.018, mats["stone_dark"], root)
    cable("Stone_FacadeCrackB", [(3.05, rear_y+0.12, 3.20), (2.72, rear_y+0.14, 2.70),
                                  (2.90, rear_y+0.15, 2.20)],
          0.015, mats["stone_dark"], root)
    combine_static_architecture(root)
    return root


def build_church():
    clear_scene()
    mats = palette()
    root = empty("San_Celeste_Church")
    cube("Stone_Nave", (0, 0, 3.75), (10.5, 17.0, 7.5), mats["stone"], root, 0.08)
    roof_prism("Roof_Church", 11.3, 18.0, 7.5, 2.2, mats["roof"], root)

    # Articulated Romanesque facade: dressed corner piers, string course, arched timber doors
    # and a true stone-traceried rose window replace the former blank wall and black rectangles.
    for side in (-1, 1):
        cube(f"Stone_FacadePier_{side}", (side * 3.90, -8.60, 3.80),
             (1.18, 0.62, 7.6), mats["stone_dark"], root, 0.045)
        for course in range(11):
            cube(f"Stone_FacadeQuoin_{side}_{course}",
                 (side * 4.82, -8.64, 0.36 + course * 0.66),
                 (0.58 + (course % 2) * 0.14, 0.52, 0.29),
                 mats["stone_dark"], root, 0.025,
                 (0, 0, math.radians(side * (course % 3 - 1) * 1.2)))
    cube("Stone_FacadePlinth", (0, -8.65, 0.34), (10.7, 0.46, 0.68),
         mats["stone_dark"], root, 0.035)
    cube("Stone_FacadeStringCourse", (0, -8.67, 4.18), (8.15, 0.38, 0.24),
         mats["stone_dark"], root, 0.025)

    for door_side in (-1, 1):
        cube(f"Wood_ChurchDoorLeaf_{door_side}", (door_side * 0.59, -8.73, 1.72),
             (1.12, 0.15, 3.30), mats["wood"], root, 0.035)
        for panel_row in range(3):
            cube(f"Wood_ChurchDoorPanel_{door_side}_{panel_row}",
                 (door_side * 0.59, -8.825, 0.72 + panel_row * 0.93),
                 (0.78, 0.045, 0.62), mats["wood"], root, 0.025)
        cube(f"Metal_ChurchDoorStrap_{door_side}",
             (door_side * 0.59, -8.855, 1.72), (0.075, 0.025, 2.86),
             mats["metal"], root, 0.009)
    for wedge_index in range(11):
        wedge = arch_wedge(f"Stone_ChurchDoorVoussoir_{wedge_index}",
                           wedge_index * (180 / 11), (wedge_index + 1) * (180 / 11),
                           1.18, 1.52, 3.32, 0.44,
                           mats["stone_dark" if wedge_index % 2 else "stone"], root)
        wedge.location.y = -8.72
    cube("Stone_ChurchDoorJambL", (-1.35, -8.72, 1.68), (0.34, 0.44, 3.36),
         mats["stone_dark"], root, 0.025)
    cube("Stone_ChurchDoorJambR", (1.35, -8.72, 1.68), (0.34, 0.44, 3.36),
         mats["stone_dark"], root, 0.025)

    cylinder("Glass_RoseWindow", (0, -8.70, 5.72), 0.92, 0.10, mats["glass"], root,
             (math.radians(90), 0, 0), 48, 0.018)
    torus("Stone_RoseWindowSurround", (0, -8.78, 5.72), 1.02, 0.15,
          mats["stone_dark"], root, (math.radians(90), 0, 0), 48, 12)
    torus("Stone_RoseWindowInnerRing", (0, -8.80, 5.72), 0.45, 0.070,
          mats["stone"], root, (math.radians(90), 0, 0), 40, 10)
    for spoke_index in range(8):
        angle = math.radians(spoke_index * 22.5)
        cube(f"Stone_RoseWindowSpoke_{spoke_index}", (0, -8.82, 5.72),
             (1.72, 0.07, 0.075), mats["stone"], root, 0.018,
             (0, angle, 0))

    # Buttressed side elevations with deep window reveals make the nave read as occupied
    # architecture from the street and from the tank route, rather than a capped rectangular box.
    for wall_side in (-1, 1):
        for bay_index, bay_y in enumerate((-6.10, -2.65, 0.80, 4.25, 7.10)):
            buttress_height = 4.75 if bay_index in (0, 4) else 4.20
            cube(f"Stone_ChurchButtress_{wall_side}_{bay_index}",
                 (wall_side * 5.48, bay_y, buttress_height * 0.5),
                 (0.82, 1.12, buttress_height), mats["stone_dark"], root, 0.045,
                 (0, math.radians(-wall_side * 1.5), 0))
        for bay_index, bay_y in enumerate((-4.35, -0.90, 2.55, 5.85)):
            cube(f"Glass_ChurchSideWindow_{wall_side}_{bay_index}",
                 (wall_side * 5.29, bay_y, 4.15), (0.12, 1.22, 2.45),
                 mats["glass"], root, 0.055)
            cube(f"Stone_ChurchSideSill_{wall_side}_{bay_index}",
                 (wall_side * 5.36, bay_y, 2.88), (0.34, 1.54, 0.20),
                 mats["stone_dark"], root, 0.025)
            cube(f"Stone_ChurchSideLintel_{wall_side}_{bay_index}",
                 (wall_side * 5.36, bay_y, 5.43), (0.34, 1.54, 0.24),
                 mats["stone_dark"], root, 0.025)
            for mullion_offset in (-0.30, 0.30):
                cube(f"Stone_ChurchSideMullion_{wall_side}_{bay_index}_{mullion_offset}",
                     (wall_side * 5.38, bay_y + mullion_offset, 4.15),
                     (0.16, 0.075, 2.30), mats["stone_dark"], root, 0.015)

    tower = empty("Bell_Tower", root, (-7.15, 2.8, 0))
    cube("Stone_TowerShaft", (0, 0, 5.0), (4.3, 4.3, 10.0), mats["stone_dark"], tower, 0.075)
    for corner_x in (-1.90, 1.90):
        for corner_y in (-1.90, 1.90):
            for course in range(15):
                cube(f"Stone_TowerQuoin_{corner_x}_{corner_y}_{course}",
                     (corner_x, corner_y, 0.34 + course * 0.64),
                     (0.48 + (course % 2) * 0.10, 0.48 + ((course + 1) % 2) * 0.10, 0.28),
                     mats["stone"], tower, 0.022)
    torus("Stone_TowerClockSurround", (0, -2.18, 8.05), 0.72, 0.10,
          mats["stone"], tower, (math.radians(90), 0, 0), 40, 10)
    cylinder("MarkingWhite_TowerClockFace", (0, -2.19, 8.05), 0.64, 0.055,
             mats["white"], tower, (math.radians(90), 0, 0), 40, 0.012)
    cube("MarkingBlack_ClockMinuteHand", (0.02, -2.235, 8.25),
         (0.055, 0.025, 0.52), mats["black"], tower, 0.008,
         (0, 0, math.radians(-8)))
    cube("MarkingBlack_ClockHourHand", (0.18, -2.238, 7.98),
         (0.42, 0.025, 0.060), mats["black"], tower, 0.008,
         (0, 0, math.radians(19)))
    for x in (-1.55, 1.55):
        for y in (-1.55, 1.55):
            cube("Stone_BelfryPier", (x, y, 11.5), (0.62, 0.62, 3.0), mats["stone"], tower, 0.055)
    for y in (-1.55, 1.55):
        cube("Stone_BelfryLintel", (0, y, 12.85), (3.7, 0.62, 0.55), mats["stone"], tower, 0.045)
    for x in (-1.55, 1.55):
        cube("Stone_BelfryLintel", (x, 0, 12.85), (0.62, 3.7, 0.55), mats["stone"], tower, 0.045)
    cylinder("Metal_Bell", (0, -1.12, 11.1), 0.58, 0.82, mats["metal"], tower,
             (math.radians(90), 0, 0), 32, 0.035)
    roof_prism("Roof_TowerCap", 5.0, 5.0, 13.15, 2.2, mats["roof"], tower)
    cube("Metal_CrossVertical", (0, 0, 16.25), (0.10, 0.10, 1.4), mats["metal"], tower, 0.012)
    cube("Metal_CrossHorizontal", (0, 0, 16.45), (0.80, 0.10, 0.10), mats["metal"], tower, 0.012)
    cylinder("Roof_ChurchRidgeCap", (0, 0, 9.73), 0.15, 18.35, mats["roof"], root,
             (math.radians(90), 0, 0), 20, 0.015)
    cable("Stone_ChurchFacadeCrack", [(-3.15, -8.90, 6.65), (-2.72, -8.91, 5.92),
                                        (-2.93, -8.92, 5.20), (-2.48, -8.91, 4.62)],
          0.025, mats["stone_dark"], root)
    combine_static_architecture(root)
    return root


def build_cobblestone_segment():
    clear_scene()
    mats = palette()
    root = empty("Wet_Cobblestone_Road_Segment")
    # Bevel one neutral stone and instance its mesh across the road.  The previous version
    # created and applied 2,280 separate bevel modifiers before joining, making a full asset
    # rebuild spend most of its time here despite producing the same final geometry.
    # The wet-road normal map supplies the centimetre-scale rounding. Keeping a two-segment
    # bevel on every one of the 2,280 raised stones multiplied to ~2.55 million transformed
    # vertices across the 20 scene segments, with no visible benefit at gameplay distance.
    prototype = cube("RoadStonePrototype", (0, 0, -5), (1, 1, 1),
                     mats["stone_dark"], root, 0.0)
    stones = []
    columns = 38
    rows = 60
    for row in range(rows):
        row_seed = row * 43
        y = -5.75 + row * (11.5 / (rows - 1)) + math.sin(row_seed * 0.31) * 0.035
        stagger = (0.10 + math.sin(row * 1.91) * 0.08) if row % 2 else math.sin(row * 0.77) * 0.04
        for column in range(columns):
            seed = row * 37 + column * 19
            x = -3.86 + column * (7.72 / (columns - 1)) + stagger + math.sin(seed * 1.31) * 0.045
            if x > 4.02:
                x -= 8.0
            width = 0.14 + (math.sin(seed * 1.17) * 0.5 + 0.5) * 0.075
            length = 0.13 + (math.sin(seed * 0.73 + 2.4) * 0.5 + 0.5) * 0.075
            height = 0.018 + (math.sin(seed * 0.43) * 0.5 + 0.5) * 0.026
            stone = prototype.copy()
            stone.data = prototype.data
            bpy.context.collection.objects.link(stone)
            stone.name = f"RoadStone_{row}_{column}"
            stone.parent = root
            stone.location = (x, y, height * 0.5)
            stone.scale = (width, length, height)
            stone.rotation_euler = (
                math.radians(math.sin(seed * 0.47) * 1.0),
                math.radians(math.cos(seed * 0.39) * 1.0),
                math.radians(math.sin(seed) * 7.0),
            )
            stones.append(stone)
    bpy.data.objects.remove(prototype, do_unlink=True)
    bpy.ops.object.select_all(action="DESELECT")
    for stone in stones:
        stone.select_set(True)
    bpy.context.view_layer.objects.active = stones[0]
    bpy.ops.object.join()
    stones[0].name = "Road_Cobblestones"
    stones[0].parent = root
    return root


def build_sandbag_wall():
    clear_scene()
    mats = palette()
    root = empty("Layered_Sandbag_Barricade")
    bags = []
    for row in range(3):
        count = 7 - row
        for i in range(count):
            x = (i - (count - 1) * 0.5) * 0.66 + (0.17 if row % 2 else 0.0)
            seed = row * 19 + i * 11
            bag = cube(f"Sandbag_{row}_{i}", (x, 0, 0.18 + row * 0.28),
                       (0.62, 0.34, 0.25), mats["canvas"], root, 0.11,
                       (math.radians(math.sin(seed) * 2.5), 0, math.radians(math.cos(seed) * 3.0)))
            bags.append(bag)
    bpy.ops.object.select_all(action="DESELECT")
    for bag in bags:
        bag.select_set(True)
    bpy.context.view_layer.objects.active = bags[0]
    bpy.ops.object.join()
    bags[0].name = "Sandbag_Barricade"
    bags[0].parent = root
    return root


def convert_curves():
    for obj in list(bpy.context.scene.objects):
        if obj.type == "CURVE":
            bpy.context.view_layer.objects.active = obj
            obj.select_set(True)
            bpy.ops.object.convert(target="MESH")
            obj.select_set(False)


def join_static_tank_meshes(root):
    """Batch static tank details while preserving every gameplay and running-gear pivot."""
    groups = {}
    for obj in list(root.children_recursive):
        if obj.type != "MESH":
            continue
        name = obj.name
        if (name.startswith("Wheel_") or "Sprocket" in name or "Idler" in name):
            continue
        material_name = obj.data.materials[0].name if obj.data.materials else "Static"
        groups.setdefault((obj.parent, material_name), []).append(obj)

    for (parent, material_name), objects in groups.items():
        if len(objects) < 2:
            continue
        bpy.ops.object.select_all(action="DESELECT")
        for obj in objects:
            obj.select_set(True)
        active = objects[0]
        bpy.context.view_layer.objects.active = active
        bpy.ops.object.join()
        # Unity assigns the production material by renderer name, so retain the exact authored
        # category at the start of each combined object's name.
        safe_material_name = material_name.replace(" ", "_")
        active.name = f"{safe_material_name}_StaticCombined"
        active.parent = parent


def join_static_character_meshes(root):
    """Batch rigid clothing/gear per bone anchor while preserving the weighted body mesh."""
    groups = {}
    for obj in list(root.children_recursive):
        if obj.type != "MESH" or any(modifier.type == "ARMATURE" for modifier in obj.modifiers):
            continue
        material_name = obj.data.materials[0].name if obj.data.materials else "Static"
        if "Boot" in obj.name or "LeatherGlove" in obj.name or "CurledGlove" in obj.name:
            semantic = "LeatherGlove" if "Glove" in obj.name else "Boot"
        else:
            semantic = material_name
        groups.setdefault((obj.parent, material_name, semantic), []).append(obj)

    for (parent, material_name, semantic), objects in groups.items():
        if len(objects) < 2:
            continue
        bpy.ops.object.select_all(action="DESELECT")
        for obj in objects:
            obj.select_set(True)
        active = objects[0]
        bpy.context.view_layer.objects.active = active
        bpy.ops.object.join()
        active.name = f"{semantic.replace(' ', '_')}_StaticCombined"
        active.parent = parent


def unwrap_missing_uvs():
    for obj in list(bpy.context.scene.objects):
        if obj.type != "MESH" or len(obj.data.uv_layers) > 0:
            continue
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
        bpy.ops.object.mode_set(mode="OBJECT")
        obj.select_set(False)


def export_fbx(root, filename):
    convert_curves()
    if filename.startswith("M4A2_") or filename.startswith("Panzer_IV_"):
        join_static_tank_meshes(root)
    elif filename in ("German_Rifleman.fbx", "Partisan_Scout.fbx"):
        join_static_character_meshes(root)
    unwrap_missing_uvs()
    bpy.ops.object.select_all(action="DESELECT")
    root.select_set(True)
    for child in root.children_recursive:
        child.select_set(True)
    bpy.context.view_layer.objects.active = root
    path = MODEL_DIR / filename
    bpy.ops.export_scene.fbx(
        filepath=str(path),
        use_selection=True,
        object_types={"EMPTY", "MESH", "ARMATURE"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="AUTO",
        use_mesh_modifiers=True,
    )
    print(f"EXPORTED {path}")


def main():
    mats = palette()
    builders = [
        (lambda: build_sherman(mats), "M4A2_Sherman_III.fbx"),
        (lambda: build_panzer(mats), "Panzer_IV_Ausf_H.fbx"),
        (build_rifle, "Lee_Enfield_No4.fbx"),
        (build_piat, "PIAT_MkI.fbx"),
        (lambda: build_soldier(False), "German_Rifleman.fbx"),
        (lambda: build_soldier(True), "Partisan_Scout.fbx"),
        (lambda: build_tree(False), "Ancient_Olive_Tree.fbx"),
        (lambda: build_tree(True), "Italian_Cypress.fbx"),
        (build_shrub, "Mediterranean_Shrub.fbx"),
        (lambda: build_house(0), "Italian_House_A.fbx"),
        (lambda: build_house(1), "Italian_House_B.fbx"),
        (lambda: build_house(2), "Italian_House_C.fbx"),
        (build_south_gate, "Damaged_South_Gate.fbx"),
        (build_church, "San_Celeste_Church.fbx"),
        (build_cobblestone_segment, "Wet_Cobblestone_Road_Segment.fbx"),
        (build_sandbag_wall, "Layered_Sandbag_Barricade.fbx"),
    ]
    requested_asset = os.environ.get("ABD_ASSET_ONLY", "").strip()
    for builder, filename in builders:
        if requested_asset and filename != requested_asset:
            continue
        export_fbx(builder(), filename)


if __name__ == "__main__":
    main()
