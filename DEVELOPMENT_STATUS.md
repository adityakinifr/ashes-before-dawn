# Ashes Before Dawn — Current Development Status

Current revision: **v27 — Clear Weighted Collapse**

## Playable content

- Professional studio splash, title screen, campaign briefing, Controls field manual, mission-failure screen, and mission-complete return path
- Level 1: **The Silent Bell**, set in San Celeste on the Italian front, 18 March 1944
- Complete objective chain: infiltrate, disable the artillery radio, recover the partisan PIAT, reach the square, command Briar Rose, and destroy the Panzer IV
- Infantry weapons: Lee-Enfield No.4 and physical PIAT projectile
- Driveable M4A2 Sherman III with independent powered turret, physical barrel-aligned shells, reload state, two camera positions, sight zoom, neutral pivot, safe dismount, and readable controls
- Panzer IV duel supporting both PIAT rear-armor and player-controlled Sherman outcomes
- Enemy soldiers that detect, fire, seek lateral cover, crouch, move with a procedural gait, flinch, drop their rifles, and collapse with environmental clearance
- Authored Blender buildings, church, south gate, shutters, balconies, planted window boxes, laundry, cobblestones, armor, soldiers, weapons, foliage, and battlefield dressing
- Rain, wind-reactive foliage, smoke, puddles, ACES grading, SMAA, procedural combat audio, tank engines, track clatter, shell impacts, and body-impact audio

## Final verification results

- Runtime combat smoke test: **0 game errors**
- Mission-flow test: radio → PIAT → tank duel → completion **passed**
- Dismount test: camera restored and player root above road, camera height **1.75 m**
- Structural audit: **1,911 objects**, **1,294 renderers**, **579 statically batched renderers**
- Missing scripts: **0**
- Missing materials: **0**
- Wind foliage incorrectly marked static: **0**
- Frontend audit: **passed**
- Mid-collapse and final-rest visual captures: **passed**

## Current live captures

- `Current_Live_Unity_v23_MainMenu.jpg` — finished campaign title screen
- `Current_Live_Unity_v23_Controls.jpg` — permanent field manual
- `Current_Live_Unity_v27_Final.jpg` — final Sherman chase view and complete control card
- `Current_Live_Unity_v21_Dismount.jpg` — corrected street-level Sherman dismount
- `Current_Live_Unity_v26_Soldier.jpg` — collision-safe full-silhouette soldier inspection
- `Current_Live_Unity_v23_MissionComplete.jpg` — verified level-completion overlay

## Best next production steps

1. Replace procedural soldier locomotion with a motion-captured animation set and full-body ragdolls.
2. Add LOD meshes and occlusion baking before expanding the village.
3. Add enterable interiors and a second route through the radio objective.
4. Add settings, save/checkpoint support, and a packaged desktop build.
5. Record actor dialogue and replace the remaining procedural audio with mastered field recordings.

See `PLAYTEST_GUIDE.md` for launch instructions, player controls, and Unity Editor inspection shortcuts.
