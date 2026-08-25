# Ashes Before Dawn

> **Central Italy, 18 March 1944 — 04:40 hours.** Reach the occupied village of San Celeste before the bell tower relays the Allied column's position. Infiltrate the south gate, silence the artillery radio, and command the Sherman *Briar Rose* in a close-range duel with a Panzer IV.

[![Watch the Ashes Before Dawn gameplay teaser](Media/teaser-preview.gif)](Media/ashes-before-dawn-teaser.mp4)

**[Watch the full 1080p gameplay teaser with sound](Media/ashes-before-dawn-teaser.mp4)**

## Level One — The Silent Bell

*Ashes Before Dawn* is a single-player WWII first-person action prototype built in Unity. The opening mission moves from a rain-soaked infantry infiltration into a fully playable tank confrontation through the streets of an occupied Italian village.

- Follow partisan guide Lucia Bianchi into San Celeste.
- Break the German artillery radio link before the Allied convoy is exposed.
- Recover a PIAT and choose how to approach the armored threat.
- Enter and command an M4A2 Sherman III with independent turret control.
- Face a Panzer IV amid infantry, destructible cover, smoke, rain, and incoming fire.

## Play it in Unity

This repository contains the Unity project source rather than a packaged desktop build.

1. Install **Unity 6000.5.9f1** through Unity Hub.
2. In Unity Hub, choose **Add project from disk** and select this repository folder.
3. Open `Assets/Scenes/Frontend.unity`.
4. Press the Play button, choose **New Campaign**, then **Begin Mission**.
5. Click once inside the Game window if the mouse or keyboard is not responding.

Press **F1** at any time to open the current infantry or tank control card. The complete controls and playtest notes are in [PLAYTEST_GUIDE.md](PLAYTEST_GUIDE.md).

## Core controls

| On foot | Action |
| --- | --- |
| `W A S D` | Move |
| Mouse | Look and aim |
| Left mouse | Fire |
| `R` | Reload |
| `1 / 2` | Lee-Enfield / PIAT |
| `E` | Interact or enter the Sherman |
| `F1` | Show or hide controls |

| Sherman III | Action |
| --- | --- |
| `W / S` | Drive forward / reverse |
| `A / D` | Steer or neutral-pivot while stopped |
| Mouse | Aim the turret independently |
| Left mouse | Fire the 75 mm cannon |
| Right mouse | Hold sight zoom |
| `C` | Change tank camera |
| `E` | Dismount |

## Current state

Level One is playable from the title screen through mission completion. It includes the campaign briefing, objective guidance, enemy cover behavior, infantry weapons, the drivable Sherman, the Panzer duel, impact effects, smoke, rain, foliage, and cinematic front-end presentation.

This is an in-development prototype. Animation, performance optimization, enterable interiors, checkpoints, settings, and a packaged desktop build remain on the production roadmap. See [DEVELOPMENT_STATUS.md](DEVELOPMENT_STATUS.md) for the detailed build status.

## Credits

Created in Unity and Blender. Interface typography uses Oswald and Source Sans 3 under the SIL Open Font License; their license files are included with the project.

Historical setting and vehicle designations are used for fictional, educational game development. *Ashes Before Dawn*, San Celeste, Lucia Bianchi, and *Briar Rose* are fictional.
