# Real bounced light

Status: design, first version being built on the Subway block. Nothing here is in the game yet.

## Why the current bounce is not enough

`BounceField.cs` works on the CPU with a 96 x 96 grid of 2 m columns and five heights around the player. Buildings are
boxes with one of two wall colors, light bounces once, and the result is added to surfaces as if they glowed. It
gives a hint of fill light. It cannot carry the red of a brick wall onto a sidewalk or light a deep porch correctly.

## What was considered

| Way | Verdict |
| --- | --- |
| Unity 6.7 Surface Cache GI | Live and needs no baking, but URP only. Hardware ray tracing only on DirectX 12, so a Mac gets the slower compute path. Unity gives no speed numbers. Treats leaves as solid. Does not say whether it sees instanced meshes, which is how most of our town is drawn. |
| HDRP ray traced GI | Not available on Metal. |
| HDRP screen space GI | Only knows what is on screen, and switches the light probes off. |
| Unity Adaptive Probe Volumes | Baked in the editor from a scene. Our town is built from data while the game runs. |
| **Own light probes, worked out ahead of time, relit by the hour** | **Chosen.** Far Cry 3 lit an open world with a moving sun this way on PS3: probes about every 4 m, relit as the hour changes, volume textures around the camera. |

## The design

Our sun always follows the same path (`Declination` in `DayCycle.cs` is a constant). So the bounced light depends only on
the hour, and can be worked out properly in advance with several bounces.

1. **Probes.** One every 4 m across, at five heights above the ground (about 0.5, 2, 4, 8 and 14 m), per 144 m map cell. No
   probes inside walls: a probe that sees mostly back faces is marked and never used.
2. **Bake.** Rays from each probe through the real town: real shapes and real surface colors, three bounces. Saved per probe:
   - bounced sunlight for 12 sun positions from sunrise to sunset, for a sun of strength 1
   - skylight, direct and bounced, for a sky of strength 1
   Each is a color with a direction (SH L1, 12 numbers). At one byte each that is about 1 MB per cell before packing.
3. **In the game.** Blend the two nearest sun positions, multiply by today's sun and sky (so clouds and rain work), and write the
   result to volume textures that follow the player. Update a few slices per frame, only when the hour or the place changes.
4. **On surfaces.** One lookup replaces both the flat sky light and the old bounce, in every lit shader, people and cars included.
   It must go into the diffuse light, not into emission.
5. **Leaks.** Look up slightly in front of the surface, skip probes inside walls, and weigh probes by whether they can see the point.
6. **Outside baked cells** the old bounce field stays, with a soft change between them.
7. **Later:** lamps at night as one more light set, and rooms.

## Done when (first version, Subway block, noon and 5 PM)

- Gray ball in open shade: 1/4 to 1/6 of the sunlit ball. Same exposure as the pictures without bounce.
- Next to the brick wall in sun, the shaded side of a white ball is measurably redder than in the open.
- No light through walls and no visible grid.
- At most 1 ms on the graphics chip and 0.5 ms on the main thread, measured with `-batchmode`.
- A picture with and without it, at the same spot, where the owner can see the difference.

If the owner cannot see the difference, it does not ship.
