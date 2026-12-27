# Vehicles

What drives in the game, what moves on it, and how it is checked. December 26, 2026.

## In the game

| Vehicle | Triangles, near | Used as | Physics | Moves |
| --- | ---: | --- | --- | --- |
| Touring coupe | 186,591 | player | `Tune18` row coupe | wheels turn, steer and spring, body leans, steering wheel, driver, brake lights, indicators |
| Valley GT roadster | 213,169 | player | `Tune18` row GT | same |
| Body 0, sedan | 44,675 | traffic, parked, missions, player when taken | row 0 | wheels turn, steer and spring, body leans, doors, steering wheel, driver, brake lights |
| Body 1, wagon | 44,556 | same | row 1 | same |
| Body 2, hatchback | 44,558 | same | row 2 | same |
| Body 3, pickup | 36,980 | same | row 3 | same |
| Body 4, muscle car | 40,216 | same; rare in traffic | row 4 | same |
| Body 5, SUV | 43,162 | same | row 5 | same |
| Body 6, van | 38,960 | traffic, player when taken | row 6 | same |
| Body 7, taxi | 44,134 | traffic, player when taken; rare | row 7 | same |
| Body 8, police car | 44,255 | police | row 8 | same |
| Maroon SUV | 57,900 | ride from a friend | follows the road like traffic | wheels, steering, lean, three doors, steering wheel, driver, brake lights, indicators |
| Motorcycle | 33,277 | player | `TriumphRide.cs` | wheels, fork, lean, rider |

The nine bodies come from `town/vehicles` in the workspace: `fleet.py` packs them, with three levels of
detail each, into `Assets/StreamingAssets/Cars18/fleet.bytes`. A new car is a line in `CARS` there, a share in
`Cars18.cs` and a row in `Tune18.cs`. The player walks to the door, it opens, and they climb in or out
(`Board18.cs`). The coupe and the GT are single shells: there the figure climbs in without a door that opens.

## Finish

Unity's Complex Lit with a clear coat for paint, Lit for the rest and for glass. No extra draws.

- Paints and their share of metal flake are `PAINTS` and `FLAKE` in `fleet.py`. Solid colours have a rough layer under the
  coat, so that only the coat mirrors the sky.
- `shade.py` (Blender, after `fleet.py`) measures how much sky each corner of the paint sees and writes it as the height in
  the palette. `Fleet.cs` makes the palette 32 rows high from it: occlusion, a darker colour and less coat in sills, gaps,
  arches and the underside. The player's two cars get a simpler measure from height and slope (`Cars18.Sky18`).
- Panes are near black; the same height says how dark, more behind the driver (`Cars18.Tint18`).
- `ready/finish.py` darkens cabins and wheels in the texture sheet's occlusion and makes lamp lenses smooth.

## Made, not in the game

White sedan 43,467 and boat 13,435, and in the workspace under `town/vehicles`: ambulance, fire engine,
town bus, school bus, motorcycle, dirt bike, scooter and three bicycles.

## One physics setup

`Tune18.cs` holds one row for each car: weight, gears, grip, springs, brakes, steering, seat. Everything
else is shared. A new car is a new row and its wheel positions from the model.

Traffic follows lanes. `Facing18.cs` makes the body follow its rear axle, `Motion18.cs` gives front
wheels, lean and wheel lift from that motion.

## Checks

One game at a time, without a window (`-batchmode`):

| Flags after `-amherstTest -detail` | Checks |
| --- | --- |
| `-course18Probe` | every car on one course: rest, start, 50 km/h, braking, circle, hard turn, kerb, reverse, and getting free from a wall, a trunk, a car and between two cars; then parked cars and traffic |
| `-course18Probe -course18 street2,traffic` | only those |
| `-course18Probe -course18 pictures` | four pictures of each car, to look at |
| `-course18Probe -course18 doors` | getting out of and into every car, with pictures |
| `-driveProbe -drivePart busy` | the downtown lap in traffic, three times |
| `-triumphProbe` | the motorcycle |

`-noride18`, `-noshove18`, `-nofacing18` and `-nomotion18` switch the parts off for a comparison.
