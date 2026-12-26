# Candido

An original character for the game, made from Microsoft Rocketbox's
Male_Adult_18 (`Assets/Folk9/People/p09`, MIT licence, notice in
`../Rocketbox-License.txt`). No other art and no reference images.

Run from the repository root:

```sh
S=Assets/Afterhours/person3/Source~
uv run --no-project --python 3.14 --with numpy python $S/body.py Assets/Folk9/People/p09/model.fbx Assets/Afterhours/person3/Candido.fbx
uv run --no-project --python 3.14 --with numpy --with pillow python $S/paint.py Assets/Folk9/People/p09 Assets/Afterhours/person3
unity run . --editor-version 6000.7.0f1 -- -executeMethod TravelBake.CookCandido
```

- `fbx.py`, `mesh.py`: read and write the binary FBX in place, so the rig is not
  re-exported and bind pose, weights and bone names stay exactly as in the source.
- `body.py`: bare arms from the sleeves; slimmer torso; looser jeans. The source
  wears its hood up and has no skull, so the hood becomes skull and nape. The
  hood's rim and lining are sewn to the face mesh's edge. Ears are new vertices
  weighted to the head.
- `paint.py`: colour, normal and smoothness maps, decided per texel from its place
  on the body.

The `.meta` files beside the textures carry the import settings, because
`TravelImport.cs` only covers persons 0 to 2. Do not regenerate them.
Blender was used only to look at the result.
