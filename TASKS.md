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
| #414 Native physics and movement | Codex | `Assets/Amherst/Crash8.cs`, `Assets/Amherst/Handling.cs`, `Assets/Amherst/Hooks.cs`, `Assets/Amherst/TrafficSolid.cs`, `Assets/Resources/PlayerCar.prefab`, `Assets/Resources/PlayerCar.prefab.meta`, `scripts/rules.json` | Blocked |
| #398 Retire broken traffic and HDRP maintenance paths | Codex | `tools/stuck86.py`, `Notes/exposure-shader-edits.py`, `LIGHTING.md` | Review |
| #396 Remove orphaned inspection helpers | Codex | `Assets/Amherst/Arms29Probe.cs`, `Assets/Amherst/Rooms19Probe.cs`, `Assets/Amherst/NeighborhoodHooks.cs`, `Assets/Editor/ShapeRefine.cs`, `Assets/Editor/ShapeRefine.cs.meta` | Review |
| #384 | Codex | `Assets/Amherst/ClubRaceCheck.cs`, `Assets/Amherst/Side15.cs`, `Assets/Amherst/StreetRaceRules.cs`, `scripts/DrivingTests.cs`, `scripts/driving-evidence.txt` | In progress |
| #366 | Codex | `DRIVING.md`, `scripts/VehicleSim.cs`, `scripts/DrivingTests.csproj`, `scripts/BoltwoodContactTests.cs`, `scripts/boltwood_fixture.py`, `scripts/check-rules.py`, `scripts/test-driving-rules.py`, `scripts/driving-evidence.py`, `scripts/test-driving-evidence.py` | In progress |
| #376 voice readiness | Codex | `Assets/Amherst/Voice76.cs`, `Assets/Amherst/Face127Probe.cs`, `Assets/Amherst/Missions13Hud.cs`, `Assets/Amherst/Cine132Hud.cs`, `Assets/Amherst/Homecoming.cs` | In progress |
| #377 performance | Codex | `Assets/Amherst/TrafficLife.cs` | In progress |
| #378 performance | Codex | `Assets/Amherst/Woodland.cs` | In progress |
| #371 profiler | Codex | `Assets/Amherst/Load13.cs`, `Assets/Amherst/Streaming.cs` | In progress |
| #367 furniture | Codex | `Assets/Amherst/KerbsideKit.cs`, `Assets/Amherst/KerbsideProps.cs`, `Assets/Amherst/Front22Art.cs` | In progress |
| #364 runtime audit | Codex | `Assets/Amherst/Rally21Event.cs`, `Assets/Amherst/Rally21Ghost.cs` | In progress |
| #365 runtime audit | Codex | `Assets/Amherst/Homecoming.cs`, `Assets/Amherst/Horizon.cs`, `Assets/Amherst/RidgeForest.cs`, `Assets/Amherst/Townsfolk.cs` | In progress |
| #366 runtime audit | Codex | `Assets/Amherst/Vehicles13/Vehicle.cs`, `scripts/driving-evidence.txt` | In progress |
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
| #434 Retire old glare and weather effects | Codex | `Assets/Amherst/CarLamps.cs`, `Assets/Amherst/Crash8Fx.cs`, `Assets/Amherst/Crash16Warm.cs`, `Assets/Amherst/SmallEffects.cs`, `Assets/Amherst/SmallEffects.cs.meta`, `Assets/Amherst/Shown18.cs`, `Assets/Amherst/Shown18.cs.meta`, `Assets/Resources/Fx/Glare254.hlsl`, `Assets/Resources/Fx/Glare254.hlsl.meta`, `Assets/Resources/Fx/Glare254.shadergraph`, `Assets/Resources/Fx/Glare254.shadergraph.meta`, `Assets/Resources/Fx/DropFade.png`, `Assets/Resources/Fx/DropFade.png.meta`, `Assets/Resources/Fx/Shower.mat`, `Assets/Resources/Fx/Shower.mat.meta`, `Assets/Resources/Fx/StreetGlint.png`, `Assets/Resources/Fx/StreetGlint.png.meta`, `Assets/Resources/Fx/WetSheen.mat`, `Assets/Resources/Fx/WetSheen.mat.meta`, `scripts/rules.json` | In progress |
| #436 Delete orphaned flora and material templates | Codex | `Assets/Resources/Flora13/Flora13Bark.mat`, `Assets/Resources/Flora13/Flora13Bark.mat.meta`, `Assets/Resources/Flora13/bark_elm_albedo.png`, `Assets/Resources/Flora13/bark_elm_albedo.png.meta`, `Assets/Resources/Flora13/bark_elm_normal.png`, `Assets/Resources/Flora13/bark_elm_normal.png.meta`, `Assets/Resources/Flora13/bark_hemlock_albedo.png`, `Assets/Resources/Flora13/bark_hemlock_albedo.png.meta`, `Assets/Resources/Flora13/bark_hemlock_normal.png`, `Assets/Resources/Flora13/bark_hemlock_normal.png.meta`, `Assets/Resources/Flora13/bark_oak_albedo.png`, `Assets/Resources/Flora13/bark_oak_albedo.png.meta`, `Assets/Resources/Flora13/bark_oak_normal.png`, `Assets/Resources/Flora13/bark_oak_normal.png.meta`, `Assets/Resources/Flora13/broadleaf3_albedo.png`, `Assets/Resources/Flora13/broadleaf3_albedo.png.meta`, `Assets/Resources/Flora13/broadleaf3_normal.png`, `Assets/Resources/Flora13/broadleaf3_normal.png.meta`, `Assets/Resources/Flora13/conifer3_albedo.png`, `Assets/Resources/Flora13/conifer3_albedo.png.meta`, `Assets/Resources/Flora13/conifer3_normal.png`, `Assets/Resources/Flora13/conifer3_normal.png.meta`, `Assets/Resources/Flora13/shrub3_albedo.png`, `Assets/Resources/Flora13/shrub3_albedo.png.meta`, `Assets/Resources/Flora13/shrub3_normal.png`, `Assets/Resources/Flora13/shrub3_normal.png.meta`, `Assets/Resources/Fx/Drive10Skid.mat`, `Assets/Resources/Fx/Drive10Skid.mat.meta`, `Assets/Resources/Fx/FolkTint.mat`, `Assets/Resources/Fx/FolkTint.mat.meta`, `Assets/Resources/Fx/FolkTintHair.mat`, `Assets/Resources/Fx/FolkTintHair.mat.meta`, `Assets/Resources/Fx/NearLeaf.mat`, `Assets/Resources/Fx/NearLeaf.mat.meta`, `Assets/StreamingAssets/Flora13.meta`, `Assets/StreamingAssets/Flora13/flora13.bytes`, `Assets/StreamingAssets/Flora13/flora13.bytes.meta` | In progress |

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
