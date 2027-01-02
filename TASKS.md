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
| #404 Authored native sky and reflection environment | Codex | `Assets/Amherst/LightRig.cs`, `Assets/Amherst/DayCycle.cs`, `Assets/Amherst/Day155Probe.cs`, `Assets/Amherst/Day155Probe.cs.meta`, `Assets/Amherst/Live18.cs`, `Assets/Amherst/LightingProbe.cs`, `Assets/Amherst/Gfx15.cs`, `Assets/Amherst/InteriorVolume.cs`, `Assets/Amherst/GroundPaving.cs`, `Assets/Amherst/PlayCheck.cs`, `Assets/Amherst/FortFinish.cs`, `Assets/Amherst/Neighborhood.cs`, `Assets/Amherst/NightTown.cs`, `Assets/Amherst/Wet18.cs`, `Assets/Amherst/Wet18.cs.meta`, `Assets/Amherst/Rooms19Look.cs`, `Assets/Amherst/Rooms19.cs`, `Assets/Resources/NightSky.shader`, `Assets/Resources/NightSky.shader.meta`, `Assets/Resources/TownLight/LightRig.prefab`, `Assets/Resources/TownLight/LightRig.prefab.meta`, `Assets/Resources/TownLight/Day.asset`, `Assets/Resources/TownLight/Day.asset.meta`, `Assets/Resources/TownLight/Night.asset`, `Assets/Resources/TownLight/Night.asset.meta`, `Assets/Resources/TownLight/Skybox.mat`, `Assets/Resources/TownLight/Skybox.mat.meta`, `Assets/Resources/TownLight/SkyLow.mat`, `Assets/Resources/TownLight/SkyLow.mat.meta`, `Assets/Resources/TownLight/SkyGold.mat`, `Assets/Resources/TownLight/SkyGold.mat.meta`, `Assets/Resources/TownLight/SkyDusk.mat`, `Assets/Resources/TownLight/SkyDusk.mat.meta`, `Assets/Resources/TownLight/SkyNight.mat`, `Assets/Resources/TownLight/SkyNight.mat.meta`, `Assets/Resources/TownLight/SkyOvercast.mat`, `Assets/Resources/TownLight/SkyOvercast.mat.meta`, `Assets/Amherst/RoadFurniture.cs`, `Assets/Amherst/Shade145Probe.cs`, `Assets/Amherst/Shade145Probe.cs.meta`, `Assets/UniversalRenderPipelineGlobalSettings.asset`, `Assets/UniversalRenderPipelineGlobalSettings.asset.meta`, `Assets/Resources/TownLight/RoomExposure.asset`, `Assets/Resources/TownLight/RoomExposure.asset.meta`, `Assets/Resources/TownLight/ParkingExposure.asset`, `Assets/Resources/TownLight/ParkingExposure.asset.meta`, `Assets/Resources/Warmup/RideNightNoBounce.graphicsstate`, `Assets/Resources/Warmup/RideNight.graphicsstate`, `Assets/Resources/Warmup/WinHighTalk.graphicsstate`, `Assets/Resources/Warmup/WinHighNight.graphicsstate`, `Assets/Resources/TownLight/Skies/Day.exr.meta`, `Assets/Resources/TownLight/Skies/Low.exr.meta`, `Assets/Resources/TownLight/Skies/Gold.exr.meta`, `Assets/Resources/TownLight/Skies/Dusk.exr.meta`, `Assets/Resources/TownLight/Skies/Night.exr.meta`, `Assets/Resources/TownLight/Skies/Overcast.exr.meta` | In progress |
| January 1 six playtest fixes, coordinate with #394 on tyre spray and #384 on regenerated driving evidence | Codex | `Assets/Amherst/LightRig.cs`, `Assets/Amherst/CarLamps.cs`, `Assets/Amherst/MechanicDrive.cs`, `Assets/Amherst/Handling.cs`, `Assets/Amherst/CameraSlide.cs`, `Assets/Amherst/Burnout20.cs`, `Assets/Amherst/Folk9.cs`, `Assets/Amherst/Folk9Player.cs` | In progress |
| #398 Retire broken traffic and HDRP maintenance paths | Codex | `tools/stuck86.py`, `Notes/exposure-shader-edits.py`, `LIGHTING.md` | Review |
| #396 Remove orphaned inspection helpers | Codex | `Assets/Amherst/Arms29Probe.cs`, `Assets/Amherst/Rooms19Probe.cs`, `Assets/Amherst/NeighborhoodHooks.cs`, `Assets/Editor/ShapeRefine.cs`, `Assets/Editor/ShapeRefine.cs.meta` | Review |
| #394 Stop duplicate spray during wet rolling burnouts | Codex | `Assets/Amherst/Drive10Fx.cs` | Review |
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
| #357 cleanup | Codex | `Assets/Amherst/Side15Races.cs` | In progress |
| #358 cleanup | Codex | `Assets/Amherst/Autumn21Mesh.cs`, `Assets/Amherst/Solid18.cs`, `Assets/Amherst/Burst21Trees.cs`, `Assets/Amherst/Patches21.cs`, `Assets/Amherst/KerbsideProps.cs` | In progress |
| #359 cleanup | Codex | `Assets/Amherst/Streaming.cs`, `Assets/Amherst/MeshStaging.cs`, `Assets/Amherst/RoadFurniture.cs` | In progress |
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
