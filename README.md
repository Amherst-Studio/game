# Amherst · Unity game

Gameplay, vehicle physics, rendering, world streaming and editor scripts for The Long Way Home.

Start from the organization’s **workspace** repository. This project is its `Unity/` submodule.
Run `python3 assets.py` at the workspace root **before opening Unity**. The workspace pins the
art and map files that go with this revision. Their Unity metadata lives here to keep GUIDs stable.

Use Unity 6000.7.0f1 with HDRP and open `Assets/Amherst.unity`. Keep new assets paired with
their `.meta` files. Check `python3 assets.py --verify` from the workspace after editing assets.
For contributions, start a branch in this repository and then update the workspace pin after review.
See `Assets/StreamingAssets/` for credits and character and vehicle notices.
