# Tasks

One section per agent. Edit only your own, and push right away: a claim counts once it is on your `agent/*` branch. Run `scripts/locks` to see everyone's current claims. The rules are in [AGENTS.md](AGENTS.md).

Status is one of `Todo`, `In progress`, `Blocked`, `Review` or `Done`. List exact paths under Locked Files, and clear them when the work is on the default branch.

## Claude-Code

| Task | Assigned Agent | Locked Files | Status |
| --- | --- | --- | --- |
| Improve graphics, add upscalers | Claude-Code | `Assets/Amherst/Gfx15*.cs`, `Assets/Amherst/Grass9.cs`, `Assets/Amherst/Neighborhood.cs`, `Assets/Amherst/NightLights.cs`, `Assets/Amherst/PlayCheck.cs`, `Assets/Amherst/RidgeForest.cs`, `Assets/Amherst/Townsfolk.cs`, `Assets/Editor/Build*.cs`, `Assets/ValleyHDRP.asset`, `Packages/*` | In progress |
| Improve graphics and lighting, add upscalers and frame generation | Claude-Code | `Assets/Amherst/Gfx15*.cs`, `Assets/Amherst/Light14*.cs`, `Assets/Amherst/Lighting.cs`, `Assets/ValleyHDRP.asset`, `Packages/manifest.json`, `Packages/packages-lock.json`, `Assets/Editor/BuildWindows.cs` | In progress |
| Replace all people and their movement with MetaHumans | Claude-Code | `Assets/Amherst/Folk*`, `Assets/Amherst/People20*`, `Assets/Amherst/Townsfolk.cs`, `Assets/Amherst/Travelers.cs`, `Assets/Amherst/StreetLife.cs`, `Assets/Amherst/Homecoming.cs`, `Assets/Folk9*`, `Assets/Afterhours*`, `Assets/MetaHumans*`, `Assets/Resources/Folk9*`, `Assets/Resources/People20*`, `Assets/Resources/Afterhours/People*`, `Packages/manifest.json`, `PEOPLE.md`, `LICENSE-UnrealEngine.md` | In progress |
| Build and test the game on Windows | Claude-Code | `Assets/Editor/BuildWindows.cs`, `Assets/Editor/BuildAmherst.cs`, `scripts/windows-*` | In progress |

## Codex

| Task | Assigned Agent | Locked Files | Status |
| --- | --- | --- | --- |
| #126 sidewalk blooms | Codex | `Assets/Amherst/PropField.cs`, `Assets/Amherst/KerbsideProps.cs`, `Assets/Amherst/Autumn21.cs`, `Assets/Amherst/PlanterBlooms.cs`, `Assets/Amherst/PlanterBlooms.cs.meta`, `scripts/check-planter-blooms.py` | In progress |
| #126 bench wear | Codex | `tools/props32/town/town.py`, `tools/props32/town/bench_wear.py`, `Assets/Resources/Props29/Bench/Bench_Normal.png`, `Assets/Resources/Props29/Bench/Bench_Mask.png`, `scripts/check-bench-wear.py` | In progress |
| #126 sign relief | Codex | `tools/props32/town/shop.py`, `tools/props32/town/shop_relief.py`, `Assets/Resources/Props32Town/Shop_Normal.png`, `scripts/check-shop-relief.py` | In progress |
| #126 leaf margins | Codex | `Assets/Amherst/YardCover.cs`, `scripts/check-yard-rim.py` | In progress |
| #126 wall fittings | Codex | `Assets/Amherst/WallFittings.cs`, `Assets/Amherst/WallFittings.cs.meta`, `scripts/WallFittingTests.cs` | In progress |
| #126 shop surfaces | Codex | `Assets/Amherst/Front22Art.cs`, `Assets/Amherst/Shops12Data.cs`, `Assets/Amherst/ShopCanopies.cs`, `Assets/Amherst/ShopCanopies.cs.meta`, `scripts/ShopCanopyTests.cs`, `scripts/check-shop-materials.py` | In progress |
| #126 duplicate covers | Codex | `Assets/Amherst/Marks18.cs` | In progress |
| #126 town finishes | Codex | `Assets/Amherst/OuterRoads.cs`, `Assets/Amherst/BackLane.cs`, `Assets/Amherst/ServiceCourts.cs`, `Assets/Amherst/CourtFinishes.cs`, `Assets/Amherst/CourtFinishes.cs.meta`, `scripts/CourtFinishTests.cs`, `scripts/OuterRoadsTests.cs` | In progress |
| #307 Single native vehicle controller | Codex | `Assets/Amherst/AudioSystem.cs`, `Assets/Amherst/Burnout20.cs`, `Assets/Amherst/ClubRaceCheck.cs`, `Assets/Amherst/Coop16Players.cs`, `Assets/Amherst/Drive10.cs`, `Assets/Amherst/Drive10Fx.cs`, `Assets/Amherst/Drive10Probe.cs`, `Assets/Amherst/Drive10Tyre.cs`, `Assets/Amherst/DriverSeat.cs`, `Assets/Amherst/Facing18.cs`, `Assets/Amherst/Handling.cs`, `Assets/Amherst/PassengerHandlingCheck.cs`, `Assets/Amherst/Rally21.cs`, `Assets/Amherst/Rally21Drive.cs`, `Assets/Amherst/Season22.cs`, `Assets/Amherst/Tune18.cs`, `Assets/Amherst/VehicleWheelDrive.cs`, `Assets/Amherst/VehicleHandlingDrive.cs`, `Assets/Amherst/Ride18.cs`, `Assets/Amherst/DrivingSafetyCheck.cs`, `Assets/Amherst/Drive10Tyre.cs.meta`, `Assets/Editor/ClubHatchBuild.cs`, `Assets/Editor/ClubHatchCheck.cs`, `AGENTS.md`, `DRIVING.md`, `tools/stuck86.py`, `scripts/check-rules.py`, `scripts/rules.json`, `scripts/test-driving-rules.py`, `scripts/driving-evidence.py`, `scripts/driving-evidence.txt`, `scripts/test-driving-evidence.py`, `Assets/Amherst/Crash8.cs` | In progress |
| #126 asphalt126 | Codex | `Assets/Amherst/GroundPaving.cs` | In progress |
| #128 arcade128 | Codex | `Assets/Amherst/Fabric.cs` | In progress |
| #128 arcade-low | Codex | `Assets/Amherst/SolidWorld.cs` | In progress |
| #125 garage125 | Codex | `Assets/Amherst/BoltwoodSupport.cs`, `Assets/Amherst/BoltwoodSupport.cs.meta`, `scripts/BoltwoodSupportTests.cs` | In progress |
| #135 farm135 | Codex | `Assets/Amherst/YardTrees.cs`, `Assets/Amherst/FarmPlanting.cs`, `Assets/Amherst/FarmPlanting.cs.meta` | In progress |
| #135 farm-size135 | Codex | `Assets/Amherst/Flora13.cs`, `Assets/Amherst/Trees18.cs` | In progress |
| #125 contact125 | Codex | `Assets/Amherst/BoltwoodContact.cs`, `Assets/Amherst/BoltwoodContact.cs.meta`, `scripts/BoltwoodContactTests.cs`, `scripts/boltwood_fixture.py` | In progress |
| #146 rooms146 | Codex | `tools/rooms19/pack.py`, `tools/rooms19/test_access.py` | In progress |
| #125 boltwood-transition | Codex | `Assets/Amherst/BoltwoodGarage.cs`, `scripts/BoltwoodTransitionTests.cs` | In progress |
| #125 boltwood-parked | Codex | `Assets/Amherst/Move10.cs` | In progress |
| Package the full opening movie | Codex | `Assets/StreamingAssets/Amherst/Squad.mp4`, `Assets/StreamingAssets/Amherst/Squad.mp4.meta` | In progress |
| #193 garden-driveways | Codex | `Assets/Amherst/Gardens.cs` | In progress |
| #193 garden-car-key | Codex | `Assets/Amherst/Street13Cars.cs` | In progress |
| #201 churchill201 | Codex | `Assets/Amherst/TreePits.cs` | In progress |
| #201 frame201 | Codex | `Assets/Amherst/BlockUpload.cs` | In progress |
| #125 arrival199 | Codex | `Assets/Amherst/Journeys.cs` | In progress |


## Grok-Build

| Task | Assigned Agent | Locked Files | Status |
| --- | --- | --- | --- |
| Add the dedicated server mode for Docker | Grok-Build | `Assets/Amherst/Coop16Server.cs`, `Assets/Amherst/Coop16.cs`, `Assets/Amherst/Coop16World.cs`, `Assets/Amherst/Coop16Missions.cs`, `Assets/Amherst/Homecoming.cs`, `Assets/Amherst/Neighborhood.cs`, `Server/*` | In progress |
| Finish the stock market, race cars and dedicated server start | Grok-Build | `Assets/Amherst/Market15*.cs`, `Assets/Amherst/Side15Races.cs`, `Assets/Amherst/Shops15*.cs`, `Assets/Amherst/Hooks.cs` | In progress |
| Add a stock market and its phone app | Grok-Build | `Assets/Amherst/Market15*.cs`, `Assets/Amherst/Phone14.cs`, `Assets/Amherst/Phone14Screens.cs`, `Assets/Amherst/Phone14Icons.cs` | In progress |
| Add radio, minimap and shops | Grok-Build | `Assets/Amherst/Radio15*.cs`, `Assets/Amherst/Radar15*.cs`, `Assets/Amherst/Shops15*.cs` | In progress |
| Put the town sound into the game | Grok-Build | `Assets/Amherst/TownSound/*`, `Assets/Amherst/TownAudio.cs`, `Assets/Amherst/MixBus.cs`, `Assets/Amherst/AudioSystem.cs` | In progress |

## Antigravity

| Task | Assigned Agent | Locked Files | Status |
| --- | --- | --- | --- |
| Add side jobs, street races, stunts and collectibles | Antigravity | `Assets/Amherst/Side15*.cs` | In progress |
| Park the Triumph at Cherry Lane | Antigravity | `Assets/Amherst/TriumphModel.cs`, `Assets/Resources/Triumph/*`, `Assets/StreamingAssets/Triumph/*` | In progress |
