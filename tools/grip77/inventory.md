# Hand contacts in this worktree

All script names below are under `Assets/Amherst`. Row numbers refer to the local grip table in `Arms29Hands.cs`. Rows after 11 are art references only. They do not change inventory IDs or network bytes.

| What the character holds | Where it comes from | Contact |
| --- | --- | --- |
| Knife, bat, hammer, crowbar, ax, sledgehammer | `Arms29.cs` rows 1–6, `Knife20.cs`, `Arms29Art.cs` | Handle. The knife and hammer take one hand. The crowbar opens boxes through `Arms29Use.cs`. |
| Pistol, revolver, double-barreled shotgun, hunting rifle, submachine gun | `Arms29.cs` rows 7–11, `Guns27Art.cs`, `Arms29Art.cs` | Trigger hand, support, and stock on long guns. Movable parts include cylinder, barrels, bolt and magazine. |
| Other characters' weapons | `Coop29Shots.cs`, `Coop29Look.cs`, `Street13Police.cs`, `Guns27Armed.cs`, `Factions28Yard.cs`, `Events20Mugger.cs` | Friends, officers, armed pedestrians, gang members and mugger use the inventory models. |
| Shelter ax, claw hammer, hand saw | `Shelter28Pose.cs`, rows 12–14 | The player and remote workers use the same poses. The ax and hammer stand on local Y. The saw blade runs along Z and the hand encloses its rear rail. A log rides on the shoulder with a supporting hand. |
| Umbrella and shopping tote | `StreetKit.cs`, `StreetLife.cs`, rows 15–16 | Tilted shaft and horizontal handle. Distant baked pedestrians retain their baked hand positions. Shoulder bags and backpacks hang from the body. |
| Picket sign, selfie stick, stolen handbag | `Events20.cs`, `Events16.cs`, rows 17–19 | Raised poles and the crown of the moving thief's strap. The bag stays on the ground once the thief is down. |
| Phone | `Phone14Hand.cs`, `Switch30Scenes.cs`, `StreetLife.cs`, `Coop29Look.cs` | The fingers support a flat case with the glass facing the thumb. The player's phone is 8.4 mm thick and the street phone is 11 mm thick. |
| Pizza box, parcel, folder, knitting | `Props32Dress.cs`, `Routine22Draw.cs` | Both palms under the boxes. Existing poses tuck the folder against the forearm and center knitting between wrists. Cello, placard, pack and whistle attach to the torso. |
| Ring box, turkey, dog leash | `Events20.cs`, `Wild22Leads.cs`, `Wild22Models.cs` | Palm anchors. The leash ends at the hand. These props have no rigid cylindrical handle. |
| Basketball and skipping stone | `Hoops21.cs`, `SkipGesture.cs` | Existing throw timing and release poses. |
| Steering wheels, door handles, bicycle bars, motorcycle bars, boat tiller and gunwale, climbing holds | `Drivers23.cs`, `Phone14Cabin.cs`, `Boarding52.cs`, `Bike29Model.cs`, `TriumphRide.cs`, `Lake27Ride.cs`, `Move10Anim.cs` | Fixed contacts driven by the vehicle, door or world. |

The heist raises Hattie's empty hand in `Heist29Hand`. Its payment machine and barrier are world props. Candido's garment bag disappears on pickup. The fishing deck is a location. No separate fishing rod, powered saw, or gazebo tool system appeared in the tracked C# or asset paths.

Run `blender -b --factory-startup -P tools/grip77/shelter77.py` from the project root to print shaft cross sections and package bounds in millimeters. The script reads the worktree's Git objects, including files omitted by sparse checkout.
