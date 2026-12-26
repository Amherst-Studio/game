# Lighting

Branch `feature/plain-light`, based on the Sprint 15 phone preview. Work in progress; tracked in Amherst-Studio/workspace issue 39.

The game's old light grew by adding corrections on top of each other: a sky brighter than its own picture, a camera about three stops too open, bounce drawn as glow. This branch starts again from one sun and one sky in real units and adds one thing at a time.

## State: closed on HDRP, moving to URP

On Dec 25 the owner decided to move the game to URP for Unity's live bounced light (Surface Cache GI). Steps 1 and 2 are finished here at noon and stay as the reference. Steps 3 to 7 are done in URP: see URP.md.

| Step | State |
|---|---|
| 1. Sun, camera and curve | done at noon: gray card in sun 0.184 to 0.188 (target 0.18), sun to shade 5.4 to 1, white ball 251 of 255 |
| 2. Sky and clouds | done at noon: neutral clouds, sky 1,866 nits overhead. Blue is still deeper than wanted |
| Other hours, weather, night | never run |

### Values that carry over

- Sun: 128,000 lux above the air, 5,778 K. At the ground, facing the sun: 128,000 x exp(-.21 / sin height).
- Sky on level ground: clear 800 + 15,500 x sqrt(sin h) lux, covered 300 + 21,000 x sin h.
- Curve: straight to .6, then a soft shoulder that reaches white at 4. Middle gray stays .18.
- Targets: gray card .15 to .20 in sun, sun to shade 4 to 6, white ball not clipped.
- Surfaces to correct: white trim .86-.89 to .72, white clapboard .76 to .65, red_bricks_04 .064 to .11, white cars .82 to .70, solid car paint metal to 0.
- 17 shaders write finished screen colors and ignore exposure (windows, water, rain, lamp glows). Notes/exposure-shader-edits.py has untested edits for them.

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
