# Amherst • Sprint 22 local art preview

Both captures use the 1e981c9 game base. The source handoff targets 1f6e054 on game main. Claude retains release, collision, survey geometry and gameplay ownership. The preview changes the look of surfaces only. Do not ship the full sample projects.

## Restore on a licensed workstation

Use Unity 6000.7.0f1. Download these free packages through Package Manager → My Assets. All four use the [Standard Unity Asset Store EULA](https://unity.com/legal/as-terms). Keep source art on licensed workstations. Do not put the raw files in public Git.

| Pack | Use in this build |
| --- | --- |
| [EasyRoads3D Free v3](https://assetstore.unity.com/packages/3d/characters/easyroads3d-free-v3-987) | Unmarked asphalt grain. World-space mapping respects new street widths and keeps the existing markings and junctions. No road generator. |
| [Unity URP Terrain](https://assetstore.unity.com/packages/3d/environments/landscapes/unity-urp-terrain-terrain-sample-project-213197) | Grass B colour and normal plus grass-soil under the game’s current ground masks. |
| [HDRI Pack](https://assetstore.unity.com/packages/2d/textures-materials/sky/hdri-pack-starter-assets-72511) | Sunless Treasure Island sky above 46° for overcast, rain and fog. The player retains the local sun and clear-day cycle. |
| [Particle Pack](https://assetstore.unity.com/packages/vfx/particles/particle-pack-starter-assets-127325) | Splash, dust and smoke sprites in the existing pooled URP emitters. |

After restoring ordinary Amherst assets, close Unity and run `python3 scripts/restore-store22.py` at the game root. For a custom Unity cache, add `--cache PATH`. The script verifies file hashes and stops if a local file differs. It never imports scripts or sample scenes. The eight textures under `Assets/Resources/Store22/` are accessed by name. Unity creates the local metadata. The manifest includes package, source path, package GUID and SHA-256 for each file.

The preview loads the art by default. Launch with `-nostore22` to fall back to standard resources. Compare the separate stock player for the unmodified reference. The comparison uses nine fixed ShotTour views at 1920×1080. Vehicle and pedestrian positions vary. Treat frame timings as short samples and rerun release performance checks with Claude's current frame pacing before promoting.
