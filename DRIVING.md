# Driving audit and regression checks

All 21 registered player car bodies share one fixed step. The 22 measured builds include both the Daily and Race Club Hatch. [The pedal audit](https://github.com/Amherst-Studio/game/issues/303) covered direction changes. [The handling follow-up](https://github.com/Amherst-Studio/game/issues/307) removes the alternative wheel controllers and scripted handling forces.

## Tuning a car

Use the build Inspector in Play Mode. Pick a car and parts, then switch between Arcade, Street, Simulation and Drift. Each profile keeps its own **Steering response**, **High-speed steering** and **Cornering grip** settings. Try one change at a time, on both pavement and gravel. The first two controls change rack speed and available angle. The last changes both tyre curves. More steering angle can saturate the front tyres.

Compare the same corner on a steady throttle, on lift and with a short handbrake tap. See whether you can tighten the line, feel the slide and catch it without a second swing. Use the speed readout to repeat the entry. A race average alone cannot tell you if the car is fun.

## Player controls

| Path | What it controls | Decision |
| --- | --- | --- |
| [Input/Actions](Assets/Amherst/Input/Actions.cs), [Pad16](Assets/Amherst/Pad16.cs), [Homecoming](Assets/Amherst/Homecoming.cs), [Handling](Assets/Amherst/Handling.cs) | Device bindings, menu ownership, input sampling and fixed steps | Keep one player adapter. Editor drivers feed the same controls. No new writers from missions or individual models. |
| [DrivePedals](Assets/Amherst/Vehicles13/DrivePedals.cs), [Handling](Assets/Amherst/Handling.cs), [shared vehicle types](Assets/Amherst/Vehicles13/Vehicle.cs), [offline C# simulation](scripts/VehicleSim.cs) | Signed input, explicit braking, direction change and release | Replaced two tests that multiplied gas by speed. A held throttle stays engaged through rollback. A new opposite command above the 0.5 m/s stop band brakes first, with a 0.21 s pause at low speed. Changing or releasing the request cancels the previous pause. Reset on park, menu entry, bail and respawn. |
| [Drivetrain](Assets/Amherst/Drivetrain.cs), [Hooks](Assets/Amherst/Hooks.cs), [Manual20](Assets/Amherst/Manual20.cs) | Gearing, clutch, manual direction and engine braking | Only coast with no pedal demand. Protect service torque from the coast curve and suppress residual drive torque on lift. A selected manual gear retains its own direction rules. |
| [Handling](Assets/Amherst/Handling.cs), [VehicleHandlingDrive](Assets/Amherst/VehicleHandlingDrive.cs), [VehicleWheelDrive](Assets/Amherst/VehicleWheelDrive.cs) | Steering rack, profile and axle torque | Steering comes from the driver, rack geometry and speed limit on lock. No target yaw, grip loss triggered by steering, automatic slide recovery, slide damping or engine cut. Changing parts or profiles never selects another solver. |
| [NativeTyreSurface](Assets/Amherst/NativeTyreSurface.cs), [Tune18](Assets/Amherst/Tune18.cs), [Upgrades20](Assets/Amherst/Upgrades20.cs), [Wreck31](Assets/Amherst/Wreck31.cs) | Parts, tyres, suspension, damage and road response | Unity solves the contact and wheel forces. Classify each ground hit and tune slip curves. ABS and traction control use Unity contact load and forward slip to limit requested torque. They do not integrate a second tyre force. |
| [Rally21Drive](Assets/Amherst/Rally21Drive.cs), [Burnout20](Assets/Amherst/Burnout20.cs) | Left-foot braking, differential, countdown, loose soil, bump stops and deliberate burnouts | On a countdown, freeze horizontal translation and restore the prior constraints at release or park. Both pedals request normal motor torque and brake the other axle, or all four on AWD. No forced wheelspin, body push or launch boost. Rally retains its own left-foot braking. |
| [Drive10](Assets/Amherst/Drive10.cs), [Drive10Fx](Assets/Amherst/Drive10Fx.cs), [Facing18](Assets/Amherst/Facing18.cs) | Steering lock, surface lookup, telemetry and effects | Every player car uses the same WheelColliders. A missing registration gets Arcade settings. Kinematic traffic still has its own steering model. |
| [Crash8](Assets/Amherst/Crash8.cs), [Breakaway30](Assets/Amherst/Breakaway30.cs), [Course18](Assets/Amherst/Course18.cs), [Rally21Dress](Assets/Amherst/Rally21Dress.cs), [Wild22Signals](Assets/Amherst/Wild22Signals.cs) | Collision response, placement, recovery and scripted effects | Existing pose and impulse writes are counted per file. They remain review items. Never use them for ordinary cornering or speed. |
| [TrafficLife](Assets/Amherst/TrafficLife.cs), [Live23Cars](Assets/Amherst/Live23Cars.cs), [Bike29Ride](Assets/Amherst/Bike29Ride.cs), [Lake27Ride](Assets/Amherst/Lake27Ride.cs) | NPC vehicles, separate rides and their movement | These have separate control models. The traffic trials exercise interaction with player cars. They do not certify bikes, boats, all AI, rally events or multiplayer. |

The separate workspace tuning tools in `town/vehicles/physics` still contain historical Python and C# reference models. Use the game project for acceptance. A result from those tools alone cannot verify a handling change.

## What the required job checks

1. [Source lint](scripts/check-rules.py) checks wheel and input writers, native registration, the shared pedal decision, the retired solver and force overrides. The only player driving force calls left are drag, loose soil and damage resistance, and rally bump stops. The PR compares driving allowances with the first parent of the proposed merge. Existing force and pose budgets may only go down. Counts alone cannot detect a changed formula inside an existing call.
2. The Unity player uses WheelCollider and Rigidbody. Only the standalone [driving project](scripts/DrivingTests.csproj) and [Boltwood contact check](scripts/boltwood_fixture.py) compile the five offline simulator types in [VehicleSim.cs](scripts/VehicleSim.cs). Keep the shared pedal code, bicycle dependencies and tuning tables in Assets. The evidence fingerprint includes the simulator, so a restored test checkout also needs the matching scripts/VehicleSim.cs.
   [C# tests](scripts/DrivingTests.cs) compile the actual pedal code and Unity-independent simulation. Both input signs, partial demand, rollback, a deliberate reversal, release, menu priority, handbrake and resets run on the hosted runner.
3. [Play Mode evidence](scripts/driving-evidence.py) checks the result matrix, thresholds and fingerprint of the staged driving files, wheel registrations, tables, fixtures and physics settings. [The report](scripts/driving-evidence.txt) contains individual results. A missing row, duplicate, missing traffic or invalid start fails. The hosted job verifies a locally recorded report. It has no Unity license and cannot authenticate a deliberately fabricated report. Review changes to the checks, report and measured source list together.

## How to test a change

Use a restored, closed project and stage the exact source and meta files first. Use the editor from `ProjectSettings/ProjectVersion.txt`. Set `UNITY_EDITOR` to its executable and `DRIVE_LOG_DIR` to a **new** absolute directory outside the project. On the Amherst Mac run these commands through the SSD launcher with all output on the mounted project drive. Use the bundled .NET 10 SDK or an installed .NET 10 SDK.

```sh
python3 scripts/check-rules.py "$(git write-tree)"
python3 scripts/test-driving-rules.py "$(git write-tree)"
dotnet run --project scripts/DrivingTests.csproj --artifacts-path "$DRIVE_LOG_DIR-dotnet"
python3 scripts/driving-evidence.py --record "$UNITY_EDITOR" "$DRIVE_LOG_DIR"
git add -- scripts/driving-evidence.txt
python3 scripts/driving-evidence.py "$(git write-tree)"
python3 scripts/test-driving-evidence.py "$(git write-tree)"
```

Run the recorder on the base and candidate for a handling comparison. Keep both sets of logs. The candidate report is the only one to stage. For an unrelated change, verify the existing report without recording again.

- The [safety fixture](Assets/Amherst/DrivingSafetyCheck.cs) drives the Daily Club Hatch from rest in both directions on 12 dirt sections. Each must cross within eight seconds, without false braking, impacts or more than two metres of lateral departure.
- On Night Lantern's opening straight, accelerate, change line and stop. Check for real asphalt contacts, steering response, service braking and zero impacts.
- Twenty pad cases cover asphalt, gravel, a split surface, turn-in under lift, handbrake recovery, deliberate reverse and forward selection. The two service checks measure explicit brake torque at speed. The Coupe, Pickup and Van provide additional braking controls.
- On each surface, hold the grid under throttle, release and drive away. Hold both pedals at rest and while rolling. Verify front drive and rear brake demand on the Daily Hatch.
- Compare powered turns at 18 m/s with the same handbrake tap. Release the wheel or briefly countersteer. Record peak slip and yaw rate, slip on release and 0.45 seconds later, heading change, settled slip and yaw rate, exit speed and input counts. The traffic average and the 60 mph entry for braking and lift tests serve different purposes.
- The [fleet](Assets/Amherst/FleetRaceCheck.cs) runs 22 straight controls, six turn checks and one attempt per build on Night lantern run and Pleasant Street sprint with traffic. Publish finishes, DNFs, impacts and completed speeds separately. An ordinary DNF is a measured outcome. Never count it toward a completed average or hide it by raising assists. Use additional matched attempts to investigate variability.
