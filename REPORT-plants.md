# Plants

All six Resources materials keep their names and GUIDs. The three Shader Graphs
use the URP Lit target with opaque depth writes, both faces, alpha clipping,
shadow passes and instancing enabled. The materials retain the graphs in builds.

| Former shader | Materials | Lit graph and behavior |
| --- | --- | --- |
| Amherst/Flora13 | Flora13Leaf, Flora13Bark | PlantLit uses the atlas, normal map, squared vertex colors, instance tint, LOD dither and camera fade. Bark has zero transmission and sway. |
| Amherst/NearLeaf | CanopyNear, NearLeaf | PlantLit uses the atlas and camera fade. Fronds and reeds still override the atlas and cutoff. The noleaffade option disables the camera cut on these cards. |
| Amherst/Grass9 | Grass9 | BladeLit reconstructs blade widths and applies wind, foot and car displacement, distance thinning, page color and backlighting. Geometry controls the silhouette. |
| Amherst/YardCover | YardCover | YardLit clips tufts off bare ground and shades litter, leaves and mulch from the packed UVs and yard page. |

The procedural meshes lack SpeedTree8 geometry flags, branch weights and
anchor data in UV1–3. SpeedTree8 also cannot reproduce the camera cut and
distance bands. Stock Lit cannot expand the grass centerlines or evaluate
the ground page per root. Graph Custom Function nodes handle those inputs
and add shadowed main-light transmission through leaves to Lit emission.
Unity supplies the render passes and BRDF. Understory, WireTrees and
TreeShadows already consume the shared materials without setting shader
properties, so their meshes and instanced submissions are unchanged.

## Appearance and checks

URP probes and specular response replace the town bounce and mirror controls.
Highlights and shade can differ. Leaf cards now sway with height and wind
without individual branch weights. Grass and yard cover use the alpha-test
queue, which may change overlap with other cutouts. The grass fragment stage
recomputes root fade and clump noise.

Checked against Unity Graphics 6000.7/staging, including SpeedTree8Passes,
UniversalTarget, UniversalLitSubTarget and ShaderGraphLitGUI. Checked graph
connections and function signatures, material properties, asset references
and whitespace. Unity is unavailable here. Import and compile in 6000.7.0f1,
then check backlighting, shadow silhouettes, LOD fades, player and car
interaction, instanced draws and frame time in a player build.

## Amherst/TownLit leaves left unchanged

The only material matching the TownLit shader GUID and _MaterialID 5 is
`Assets/Resources/Canopy.mat`.
