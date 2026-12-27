# The same game on every computer

Git holds the code and most models. The large map files, sounds and licensed art come from elsewhere. Do this after every release, from the folder of the [workspace](https://github.com/Amherst-Studio/workspace):

```sh
git pull --recurse-submodules
git submodule update --init --recursive
python3 assets.py
```

It needs Python 3.11 or newer and the GitHub CLI, signed in. `assets.py` downloads the map, art and town sounds of this release and replaces older files by itself. It stops, and changes nothing, when a file holds your own edits.

Two sets of files may not be in a public repository. `assets.py` says when one is missing. The game runs without them, but it looks different.

| Files | How to get them |
|---|---|
| The hero's hoodie, jeans and sneakers | `scripts/private-clothes.sh` (Windows: `.ps1`), needs access to `Amherst-Studio/clothes` |
| Road grain, grass, overcast sky, splash and smoke | `scripts/private-clothes.sh` as well. Without access: four free Asset Store packs, then `scripts/restore-store22.py`, see [STORE22.md](STORE22.md) |
| Phone names and the intro film | `scripts/private-clothes.sh` as well. Private, because they are about real people |

`python3 assets.py --verify` checks everything without changing anything.

## Your own changes

Work on your own branch and merge `main` into it after a release. Uncommitted work stays in place, and Git stops if a pull would overwrite it. The submodule update leaves the game folder on the released commit, so switch back to your branch in `Unity` before you go on.

## Building

Use Unity 6000.7.0f1 with URP. The computers do not draw the same picture by default: each starts with the graphics preset that fits its card, and DLSS exists on NVIDIA cards only. Choose the same preset in the graphics menu to compare.

The map files are made by the tools in `town/geo` of the workspace.
