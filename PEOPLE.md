# People and movement

Everyone in the game is a MetaHuman with Epic's own animations, played through Unity's Humanoid system.

| Part | Where |
| --- | --- |
| Bodies, outfits, clips and prefabs | `Assets/MetaHumans/` and `Assets/Resources/People20/`. Epic's licence, see below. |
| Importer | `Assets/Editor/People20Build.cs`, menu **Amherst > Build people** |
| Playing and blending clips | `Assets/Amherst/Folk9Clips.cs` (`People20Rig`, one Animator per person) |
| The player on foot | `Folk9Player.cs` (stand, start, walk, run, stop) and `Move10Anim.cs` (jump, fall, land, vault, climb) |
| The crowd | `Folk9.cs`, `Townsfolk.cs` |

## Licence

The files in these two folders are Epic's MetaHumans and animations, or were made from them. They are licensed to you only as Licensed Technology under the Unreal Engine End User License Agreement: see `LICENSE-UnrealEngine.md`. The rest of the game is not under that agreement. The Rocketbox motion named below keeps its own MIT licence.

The owner read the licence and approved publishing them in this repository on Dec 26, 2026.

Without them the game stops at the start with a message that points here.

## The hero's clothes

The hero wears Epic's hoodie, jeans and sneakers from Fab. The Fab Standard License allows them in the finished game but not in a public repository, so they live in the private repository `Amherst-Studio/clothes`. Run `scripts/private-clothes.sh` (Windows: `scripts/private-clothes.ps1`) with Unity closed to put them in `Assets/PrivateClothes`, which Git ignores. `scripts/check-meta.py` fails if one of those files is ever committed here.

Without them the hero wears a shirt and shorts, and everything else is the same. Do not use the clothes to train AI.

## Making them

1. In Unreal 5.9 with the MetaHuman plugin, export the people and the animations.
2. Dress them in Blender. This writes `<Name>_near.fbx`, `<Name>_mid.fbx`, one colour sheet per outfit and a normal sheet.
3. Set `PEOPLE20_SOURCE` to the export folder and run **Amherst > Build people**.

The importer plays every walk and run on the hero's skeleton and measures how far the feet travel. The game uses those numbers to match each step to the ground.

## Not from Epic

Epic ships no sitting, phoning, chatting or limping with the MetaHumans, and its one walk is a hurry of 2.3 m/s. Those, and strolling, walking and jogging, use Microsoft Rocketbox motion (MIT, see `Assets/Folk9/LICENSE-Rocketbox.txt`). Climbing onto a ledge and hanging place the hands and feet on the real edge in code.
