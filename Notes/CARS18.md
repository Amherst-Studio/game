# Vehicles

What drives in the game, what moves on it, and how it is checked. December 26, 2026.

## In the game

| Vehicle | Triangles, near | Used as | Physics | Moves |
| --- | ---: | --- | --- | --- |
| Touring coupe | 186,591 | player | `Tune18` row coupe | wheels turn, steer and spring, body leans, steering wheel, driver, brake lights, indicators |
| Valley GT roadster | 213,169 | player | `Tune18` row GT | same |
| Body 0, sedan | 24,139 | traffic, parked, missions, police, player when taken | row 0 | same; no indicators |
| Body 1, low sedan | 23,516 | traffic, parked, missions, player when taken | row 1 | same |
| Body 2, hatchback | 24,883 | same | row 2 | same |
| Body 3, off-roader | 29,614 | same | row 3 | same |
| Body 4, coupe | 22,768 | same | row 4 | same |
| Body 5, large SUV | 29,627 | same | row 5 | same |
| Maroon SUV | 57,900 | ride from a friend | follows the road like traffic | wheels, steering, lean, three doors, steering wheel, driver, brake lights, indicators |
| Motorcycle | 33,277 | player | `TriumphRide.cs` | wheels, fork, lean, rider |

No car but the maroon SUV has doors that open. Getting in and out is a cut, except on the motorcycle.

## Made, not in the game

White sedan 43,467 and boat 13,435, and in the workspace under `town/vehicles`: sedan, wagon,
hatchback, SUV, muscle car, pickup, van, taxi, police, ambulance, fire engine, town bus, school bus,
motorcycle, dirt bike, scooter and three bicycles. The cars among these have separate doors, hood,
steering wheel, seat points and lamp points.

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
| `-driveProbe -drivePart busy` | the downtown lap in traffic, three times |
| `-triumphProbe` | the motorcycle |

`-noride18`, `-noshove18`, `-nofacing18` and `-nomotion18` switch the parts off for a comparison.
