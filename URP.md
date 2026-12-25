# Moving the game to URP

Decided by the owner on Dec 25, 2026: move from HDRP to URP now, for Unity's live bounced light (Surface Cache GI) and because
Unity plans no new features for HDRP.

**The rule:** follow Unity's documented best practice. No systems of our own where Unity has one, and nothing kept only because
it was there before. If the map has to be built differently, it is built differently.

Work happens on `feature/urp`. `main` stays on HDRP and playable until the URP version looks better and passes the same tests.

## How the town is made

| | Today | In URP |
| --- | --- | --- |
| Building the map | The game reads our own data files and builds meshes while you play | An editor step turns the same data into normal Unity assets ahead of time: meshes, materials, prefabs and one scene per map cell |
| Drawing | Own code, `Graphics.RenderMeshInstanced` | GameObjects with a MeshRenderer. SRP Batcher and GPU Resident Drawer on, GPU occlusion culling measured and kept if it helps |
| Loading | Own streaming code | One scene per cell, loaded and unloaded in the background with additive scene loading |
| Detail by distance | Own rules | Mesh LOD made at import; LOD Group where materials change too, such as trees |
| Color changes | Property blocks in places | Shared materials and Material Variants |
| Surfaces | Copies of HDRP's Lit shader, 7,200 lines | URP Lit, and Shader Graph where Lit is not enough |
| Bounced light | Own CPU grid | Surface Cache GI |

The Python tools that work out the town from public records stay. Only their last step changes: they feed the editor step instead
of our own file format. Hand-made buildings are converted shape for shape, never redone, and the guard script still checks them.

## What Unity says (6000.7 manual)

- URP: SRP Batcher "Enable", GPU Resident Drawer "Enable", static batching "Disable", GPU Instancing box on materials "Disable", and avoid
  MaterialPropertyBlock. `analysis/graphics-performance-profiling/reduce-draw-calls/optimizing-draw-calls-choose-method`
- GPU Resident Drawer needs Forward+ or Deferred+, compute shaders, BatchRendererGroup variants set to Keep All. It leaves out renderers with
  property blocks, under an Animator, or with more than 128 materials. Builds take longer.
- Surface Cache GI needs static batching off and Default Mesh Buffer Target set to Raw. It treats leaves as solid. Its Rendering Layer Mask
  is the documented way to choose which renderers give bounced light, so tree crowns can be left out.
- Mesh LOD is made at import. Do not mix it with LOD Group on one object.
- A ScriptedImporter can make meshes and prefabs from our own file types at import.

## Not stated by Unity: our choice, to be tested

- **Ground.** Unity does not say Terrain or meshes for a big world. Plan: Unity Terrain for land, because Unity's grass and tree tools and
  Surface Cache support it, with meshes for roads, sidewalks and lots.
- **Metal.** Not named for the Resident Drawer or Surface Cache. Hardware ray tracing is DirectX 12 only, so a Mac uses the slower compute path.
- **Cell size.** 144 m today. Test before converting the whole town.
- **Trees.** Unity points to the SpeedTree Modeler, which is a separate product. We use our own tree models as prefabs with LOD Groups.
- **Loading.** Additive scenes come with Unity. Addressables is a separate package and is added only if scenes are not enough.

## Stages

1. **Proof.** A small test scene, then the Subway block as normal scene objects: does the bounced light work on a Mac, and what does it cost.
2. **Map pipeline.** The editor step for one cell, then the nine downtown cells, with loading while driving. Compare shape for shape with today.
3. **Surfaces, sky and air.** URP Lit materials, windows, then sky, clouds, haze, exposure and curve with the values in LIGHTING.md.
4. **Everything else.** Whole map, grass and trees, night lamps, weather, water, cars, people, phone.
5. **Switch.** All hours and weather, full playthrough, frame rate, side by side with HDRP and GTA V. Then `main` moves over.

## Stage 1, first result (Dec 25, 18:16): bounced light works on the Mac

![test](Notes/bounce-test.jpg)

Small test scene, built player, M1 Pro, Metal, 1920x1080, one run without a window. Whole frame in ms (median):

| Objects | GPU Resident Drawer | No bounce | Low | Medium |
|---|---|---|---|---|
| 1,000 | on | 2.2 | 5.9 | 6.1 |
| 4,000 | on | 2.2 | 5.9 | 5.2 |
| 10,000 | on | 3.4 | 4.8 | 5.6 |
| 10,000 | off | 8.1 | 12.4 | 13.2 |

- Leaves block light like a solid wall, so tree crowns go on their own Rendering Layer and are left out. Tested, works.
- In a LOD Group only the "GI LOD" bounces.
- Turning bounced light off also removes the sky light. Compare "wall left out" with "wall in", not on with off.
- **Open:** beyond about 64 m shaded sides are black at the default size (Distance Fallback and cascades are tested next). Many objects appearing at once cost one long frame
  (32 ms for 4,000, 82 ms for 10,000), so cells must appear in small groups. Not tested: town meshes, many materials, memory, blotches while moving.

## Who builds what (since Dec 25, 18:10)

Five parts are made side by side, each in its own folder. `Assets/Editor/Town/TownBaker.cs` is the shared frame: every part of the town is a class that
implements `ITownPart`, and the baker makes one scene per map cell from them.

| Part | Built by |
|---|---|
| Light, sky, camera, URP settings, putting the block together | Claude helper 1 |
| Buildings | Claude helper 2 |
| Loading cells while moving, trees, street props | Claude helper 3 |
| Land and streets | Codex 1 |
| Surfaces: walls, ground, glass, leaves, car paint | Codex 2 |

## For other branches

Missions, rules, map data and models carry over. These have to be redone or checked:
- code using `UnityEngine.Rendering.HighDefinition`, `HDRP/Lit` or `ValleyHDRP.asset`, including `Gfx15*.cs`
- code that draws with `Graphics.RenderMesh*` or asks the old map classes (`Neighborhood`, `Fabric`) for buildings and ground
