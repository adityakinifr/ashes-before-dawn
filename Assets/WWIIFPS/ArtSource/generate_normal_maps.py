"""Builds matching tangent-space normal maps from the locally authored albedo textures."""

from pathlib import Path

import bpy
import numpy as np


ROOT = Path("/Users/adityashankarkini/WWII_FPS/Assets/WWIIFPS/Textures")


def normal_map(source_name, output_name, strength):
    image = bpy.data.images.load(str(ROOT / source_name), check_existing=False)
    width, height = image.size
    pixels = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    rgba = pixels.reshape(height, width, 4)
    heightmap = rgba[:, :, :3] @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
    dx = (np.roll(heightmap, -1, axis=1) - np.roll(heightmap, 1, axis=1)) * strength
    dy = (np.roll(heightmap, -1, axis=0) - np.roll(heightmap, 1, axis=0)) * strength
    normal = np.dstack((-dx, -dy, np.ones_like(heightmap)))
    normal /= np.linalg.norm(normal, axis=2, keepdims=True).clip(1e-5)
    rgb = normal * 0.5 + 0.5
    output_pixels = np.dstack((rgb, np.ones_like(heightmap))).astype(np.float32)

    output = bpy.data.images.new(output_name, width=width, height=height, alpha=True, float_buffer=False)
    output.pixels.foreach_set(output_pixels.ravel())
    output.filepath_raw = str(ROOT / output_name)
    output.file_format = "PNG"
    output.save()
    print(f"NORMAL {source_name} -> {output_name}")
    bpy.data.images.remove(image)
    bpy.data.images.remove(output)


normal_map("WetItalianCobblestone.png", "WetItalianCobblestone_Normal.png", 5.2)
normal_map("ItalianLimestonePlaster.png", "ItalianLimestonePlaster_Normal.png", 4.0)
normal_map("WeatheredArmorSteel.png", "WeatheredArmorSteel_Normal.png", 3.1)
normal_map("ShermanOliveDrab.png", "ShermanOliveDrab_Normal.png", 3.0)
normal_map("PanzerThreeToneCamo.png", "PanzerThreeToneCamo_Normal.png", 2.5)
normal_map("GermanFieldGreyWool.png", "GermanFieldGreyWool_Normal.png", 3.8)
normal_map("WeatheredShutterWood.png", "WeatheredShutterWood_Normal.png", 4.6)
normal_map("WornMilitaryLeather.png", "WornMilitaryLeather_Normal.png", 3.4)
normal_map("RainDarkenedApennineGround.png", "RainDarkenedApennineGround_Normal.png", 4.1)
normal_map("WeatheredSoldierSkin.png", "WeatheredSoldierSkin_Normal.png", 1.35)
