# Moving the game to URP

Decided by the owner on Dec 25, 2026: move from HDRP to URP now, for Unity's live bounced light (Surface Cache GI) and because
Unity plans no new features for HDRP. Work happens on the branch `feature/urp`. `main` stays on HDRP and playable until the URP
version looks better and passes the same tests.

## What was found (Unity 6000.7.0f1, URP 17.7.0)

- URP comes with the installed editor. Nothing to download.
- 21 C# files use HDRP. Of our 42 shader files (about 10,300 lines), the seven big ones (grass, yards, ground, town walls,
  leaves, plants, ground mix) are about 7,200 lines, mostly copies of HDRP's Lit shader that shrink to a URP Lit with our own
  surface code. 106 materials. Nothing is written for URP yet.
- **Surface Cache only collects MeshRenderer, Terrain and entity instances** (`ObjectDispatcherChangeSource.cs`). Our town is
  drawn with `Graphics.RenderMeshInstanced`, so its walls would cast no bounced light.
- A material without a "Meta" pass is left out as well.
- Hardware ray tracing needs DirectX 12. Macs trace in compute shaders, which is slower. Unity gives no numbers.
- Leaves count as solid. Moving skinned people receive the light but do not give any.
- URP has no physically based sky, volumetric clouds, volumetric fog, contact shadows, automatic exposure, lux or subsurface
  scattering. It has screen space reflections, clear coat, decals and Forward+.

## Stages

1. **Proof: the Subway block.** URP running, sun and shadows, plain materials, Surface Cache on. Hidden stand-in meshes per map
   cell (ground, walls, roofs, with their real colors) that only the bounced light sees. Trees get a thin stand-in, not a solid ball.
   Measure: does brick tint the sidewalk, what does a frame cost on an M1 Pro, does light leak.
2. **Surfaces.** One shared lit shader for walls, ground, yards, grass and leaves; then the windows. Colors from LIGHTING.md.
3. **Sky and air.** Our own sky, clouds, haze, exposure and curve, with the values in LIGHTING.md.
4. **Everything else.** Night lamps, weather, water, cars, people, phone, menus' render parts.
5. **Switch.** All hours and weather, full playthrough, frame rate, side by side with HDRP and GTA V. Then `main` moves over.

Stage 1 comes first because it answers whether the light works for our town and how fast it is, before the big shader work.

## For other branches

Gameplay, missions, map data and models carry over unchanged. New code that uses `UnityEngine.Rendering.HighDefinition`,
`HDRP/Lit` or `ValleyHDRP.asset` will have to be redone, including the graphics options and upscalers in `Gfx15*.cs`.
