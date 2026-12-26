# Lighting

Branch `feature/plain-light`, based on the Sprint 15 phone preview. Work in progress; tracked in Amherst-Studio/workspace issue 39.

The game's old light grew by adding corrections on top of each other: a sky brighter than its own picture, a camera about three stops too open, bounce drawn as glow. This branch starts again from one sun and one sky in real units and adds one thing at a time.

## State

| Step | State |
|---|---|
| 1. Sun and camera, in lux and EV | noon measured right: sunlit gray card 0.178 (target 0.18), sun to shade 5.4 to 1 (target 4 to 6) |
| Film curve | open: it takes the card down to about 0.11, so the picture is too dark |
| 2. Sky, bright blue with clouds | open: navy now |
| 3. Bounced light from the real sun | next |
| 4. Reflection probe that follows the player | written, not judged yet |
| 5. Haze and contact shadows | written, not judged yet |
| 6. Surface colors against measured values | being measured |
| 7. Other hours and weather, then color grading | open: the hour is held at 12.6 |

**It is off by default.** Until the hours and weather work, the game looks as before without the switch.

## Try it

Start the game with `-plainlight`. Add one at a time: `-plainprobe`, `-plaingi`, `-plaincontact`, `-plainhaze`. `-plainTune ev=13.6,dust=.1` changes a number for one run. `-testballs` with a shot tour sets out gray, white, black and chrome balls.

## Build on it

- The new light is in `Assets/Amherst/Plain16.cs`. The other files only have a line or two that call it.
- Change numbers in real units: sun in lux, sky in nits, camera in EV. Check the gray card before judging by eye.
- Do not add a multiplier to fix a look. Find which of the sun, sky, camera or surface is off.
- One change per picture, same place, next to the old one.
- `ValleyHDRP.asset`, `TownLit.shader` and `ValleyBounce.hlsl` cause a full shader build (about 14 minutes on an M1 Pro). Put such changes together.
- Baked probe volumes do not suit the town, which is built while the game runs. HDRP's screen-space global illumination does not work with reflection probes; it is here only to compare.
