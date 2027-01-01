#!/usr/bin/env python3
"""Fail if a change brings back something the game now leaves to Unity.

  python3 scripts/check-rules.py            check the last commit
  python3 scripts/check-rules.py <commit>   check another commit or branch
  python3 scripts/check-rules.py --lower    after removing old code: write the lower numbers to scripts/rules.json

The rules are in AGENTS.md under "Unity first". scripts/rules.json holds what is still left of the old ways, per file.
Those numbers may only go down. Reads Git only, so it needs neither Unity nor the downloaded assets.
Exit code: 0 fine, 1 a rule is broken.
"""
from functools import cache
import json
import re
import subprocess
import sys

STORE = "scripts/rules.json"
RULES = {
    "imgui": (r"\bvoid OnGUI\b|\bGUI\.[A-Z]|\bGUILayout\.", "Screens are UI Toolkit documents. See Assets/Amherst/Screens.cs."),
    "devices": (r"\b(Keyboard|Gamepad|Mouse)\.current\b|\bInput\.Get(Key|Axis|Button|Mouse)",
                "Ask for a command through Actions in Assets/Amherst/Input, so players can rebind it."),
    "saves": (r"\bPlayerPrefs\.(Set|Delete)", "Progress goes into ProgressFile in Assets/Amherst/Activities/Save.cs."),
    "physics": (r"\bPhysics\.Simulate\(|\bsimulationMode\s*=[^=]", "Unity steps the physics. Work in FixedUpdate."),
    "sound": (r"\bOnAudioFilterRead\b", "Play an AudioClip on an AudioSource."),
    "drawing": (r"\bGraphics\.(DrawMesh|RenderMesh|DrawProcedural|RenderPrimitives)|\bGL\.Begin\b",
                "Use a GameObject with a MeshRenderer, so light, shadows and culling work by themselves."),
    "switches": (r"\bValley\.Off\(\"", "No new switch for an old way. One way stays."),
}

# Keep this lexical and dependency-free so it runs in the sparse PR checkout.
# Existing crash, recovery, drag and rally code is counted separately by file.
DRIVING = {
    "chassisWrite": (r"\bchassis\s*\.\s*(?:(?:transform\s*\.\s*)?(?:position|rotation|linearVelocity|velocity|angularVelocity)\s*[-+*/]?=(?!=)|(?:transform\s*\.\s*)?(?:Move(?:Position|Rotation)?|Translate|Rotate|SetPositionAndRotation)\s*\()",
                     "Use wheel control inputs. Direct chassis motion is for placement and recovery."),
    "chassisForce": (r"\bchassis\s*\.\s*Add(?:Relative)?(?:Force(?:AtPosition)?|Torque|ExplosionForce)\s*\(",
                     "Tune the existing profile or WheelCollider. Explain any new force to the owner."),
    "wheelOverride": (r"\.\s*(?:forward|sideways)Friction\s*=(?!=)",
                      "Keep normal surface curves in NativeTyreSurface.Apply."),
    "wheelDisabled": (r"\bstiffness\s*(?:[*/+-]=|=\s*(?:default\b|[+-]?(?:0+(?:\.0*)?|\.0+)[fFdD]?(?=\s*[,;})])))|"
                      r"\.\s*(?:forward|sideways)Friction\s*=\s*(?:default\b|new\s*(?:WheelFrictionCurve\s*)?\(\s*\)\s*;)",
                      "Set absolute, positive friction values each step. Do not compound or disable wheel grip."),
    "tyreSolver": (r"\b(?:Drive10(?:Prepare|Step|After|Pacejka|Tyre|Assist|Follow|On)|IDrive10Tyre|drive10Tyre|vehicleNative|nodrive10)\b",
                   "Every player car uses VehicleWheels. Do not restore a solver, fallback or selection switch."),
    "handlingAssist": (r"\b(?:vehicleSlide|catchSlide|Burnout20(?:Body|Wheel|Launch|Limit)|burnout20Pace|HeldDrive21)\b|"
                       r"\bchassis\s*\.\s*Add(?:Relative(?:Torque|Force)|Torque|ExplosionForce)\s*\(",
                       "No scripted rotation, slide recovery, launch boost or countdown velocity override."),
}
RULES.update(DRIVING)
CS_SKIP = re.compile(r'//[^\n]*|/\*.*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\'', re.S)


def driving_code(text):
    # Ignore examples in comments and string literals, but keep token boundaries.
    # Keep the retired command-line switch visible without matching commented examples.
    def skip(match):
        literal = match.group()
        if literal.startswith(('"', '@"')) and literal.strip('@"').lower() in ("-nodrive10", "nodrive10"):
            return " nodrive10 "
        return " "
    text = CS_SKIP.sub(skip, text)
    if "chassis" in text:
        aliases = re.findall(r"\b(?:var|Rigidbody)\s+(\w+)\s*=\s*(?:this\s*\.\s*)?chassis\s*;", text)
        for alias in aliases:
            text = re.sub(rf"\b{alias}(?=\s*\.)", "chassis", text)
    return text


def matches(name, pattern, code):
    # A broken panel joint can also have zero stiffness. Only apply this
    # check in code which references one of Unity's tyre friction curves.
    if name == "wheelDisabled" and not re.search(r"\b(?:WheelFrictionCurve|forwardFriction|sidewaysFriction)\b", code):
        return 0
    return len(re.findall(pattern, code))



# Count actual output channels even in files named *Check or *Probe. The few
# repeatable fixture writes must not turn into a second runtime controller.
WHEEL_OUTPUTS = {
    "VehicleWheelDrive": (1, 1, 0, 0),
    "Handling": (0, 0, 5, 0),
    "Crash8Probe": (1, 1, 0, 1),
    "PerformanceHandlingCheck": (1, 0, 0, 0),
    "Props124Probe": (0, 0, 0, 1),
    "Rag10Probe": (0, 0, 0, 1),
    "Season22Probe": (0, 0, 0, 1),
}
# Only the player input adapter and named Editor fixtures can sample the controls.
INPUT_LIMITS = {
    "Handling": (4, 3), "Homecoming": (0, 1), "ClubHatchProbe": (0, 1),
    "Switch30Probe": (2, 0), "ClubRaceCheck": (2, 0),
    "FleetTrafficCheck": (3, 0), "DrivingSafetyCheck": (3, 2),
}
CHANNELS = ("motorTorque", "brakeTorque", "steerAngle", "rotationSpeed")
WRITE = re.compile(r"\.\s*(" + "|".join(CHANNELS) + r")\s*(?:[-+*/%]?=(?!=)|\+\+|--)")

def wheel_errors(path, source):
    key = path.removeprefix("Assets/Amherst/").removesuffix(".cs")
    samples, brakes = INPUT_LIMITS.get(key, (0, 0))
    if "p1" in source:
        if len(re.findall(r"\bp1(?:Gas|Turn|Hand)\s*\.\s*Sample\s*\(", source)) > samples:
            yield f"{path}: extra player input writer. Use the existing input adapter."
        if len(re.findall(r"\bp1MenuBrake\s*[-+*/]?=(?!=)", source)) > brakes:
            yield f"{path}: extra service brake writer. Keep menu input separate from throttle."
    # Only the initial tune, collision state and the temporary grid hold can
    # change body damping or constraints. Scan Editor fixtures too.
    if "chassis" in source:
        for field, owners in (
            ("angularDamping", {"Handling": 1, "Crash8": 1}),
            ("linearDamping", {"Handling": 1, "Tune18": 1}),
            ("constraints", {"Rally21Drive": 2}),
        ):
            edits = re.findall(rf"\bchassis\s*\.\s*{field}\s*[-+*/&|^]?=(?!=)", source)
            if len(edits) > owners.get(key, 0):
                yield f"{path}: extra chassis {field} writer. Do not correct a slide through the rigidbody."
    writes = WRITE.findall(source)
    if not writes:
        return
    limits = WHEEL_OUTPUTS.get(key, (0, 0, 0, 0))
    for field, limit in zip(CHANNELS, limits):
        if writes.count(field) > limit:
            yield f"{path}: extra {field} writer. Send driver intent to the shared fixed step."


# Mutations change one source at a time. Reuse immutable results for identical inputs.
@cache
def wheel_findings(path, source):
    return tuple(wheel_errors(path, source))


@cache
def compact_source(source):
    return re.sub(r"\s+", "", source)


SIMULATOR = "scripts/VehicleSim.cs"

def pedal_errors(files):
    def compact(name):
        return compact_source(files.get("Assets/Amherst/" + name + ".cs", ""))

    for name, sample, brake in (
        ("Handling", "pedals.Sample(gas,u,p1MenuBrake,Step)", "braking=pedals.Brake>0||handbrake&&!tune18.Rally"),
        (SIMULATOR, "pedals.Sample(gas,u,0,dt)", "Braking=pedals.Brake>0||hand&&!T.Rally"),
    ):
        body = compact_source(files.get(SIMULATOR, "")) if name == SIMULATOR else compact(name)
        for token in (sample, brake, "pedals.Demand(", "if(pedals.Coasting)torque=0;"):
            if body.count(token) != 1:
                yield f"{name}: keep one DrivePedals decision for service, direction and lift-off ({token})."
        if re.search(r"(?:gas\*u|u\*gas|throttle\*u|u\*throttle)[<>]|reverseDelay", body):
            yield f"{name}: a rollback is not a request to change direction."
    forces = compact("Handling").partition("voidP1Forces(")[2].partition("voidP1FinishDrive(")[0]
    if len(re.findall(r"braking[&|^]?=(?!=)", forces)) != 1:
        yield "Handling.cs: keep one shared braking decision."
    if "Drive10Slide(" in forces or "angularVelocity" in forces:
        yield "Handling.cs: do not correct slides with engine cuts or yaw feedback."
    if "if(pedals.Coasting&&!handbrake&&v>=DrivePedals.Stopped)" not in compact("Drivetrain"):
        yield "Drivetrain.cs: engine braking must not overwrite a service brake."
    for path, body in files.items():
        if path not in ("Assets/Amherst/Handling.cs", SIMULATOR):
            if "pedals" in body and re.search(r"\bpedals\s*\.\s*Sample\s*\(", body):
                yield f"{path}: do not replace the shared pedal decision."


def raised_limits(previous, current):
    for name in DRIVING:
        for path, value in current.get(name, {}).items():
            if value > previous.get(name, {}).get(path, 0):
                yield f"{path}: {name} allowance increased. Remove the new override."


def driving_errors(files):
    yield from pedal_errors(files)
    for path, body in files.items():
        yield from wheel_findings(path, body)

    def code(name):
        return compact_source(files.get("Assets/Amherst/" + name + ".cs", ""))

    drive = code("VehicleWheelDrive")
    handling = code("Handling")
    surface = code("NativeTyreSurface")
    # Guard the hand-off itself. Counting calls alone allows replacing an
    # existing drag call with a hidden assist without raising a file budget.
    for name, body, tokens in (
        ("VehicleWheelDrive", drive, (
            "if(!VehicleHandling.TryGet(vehicleKey,outvarprofile))profile=VehicleHandling.Profile.Arcade;",
            "wheel.GetGroundHit(outvarhit)", "Drive10Under(hit.point)", "NativeTyreSurface.Apply(",
            "wheel.motorTorque=motor;", "wheel.brakeTorque=demand;", "GridHold21(held);",
            "ServiceTorque(wheel,inhit,forward,demand)", "demand=Burnout20Brake(i,demand);")),
        ("Handling", handling, ("steering=Mathf.MoveTowards(steering,turn,Step*rate);", "steerDegrees=limit*steering;",
                                "Crash8PreStep();VehicleWheels(torque,brake,handbrake,service);",
                                "Drive10Mark();", "Mathf.Abs(hit.forwardSlip)", "GridHold21(false);")),
        ("Rally21Drive", code("Rally21Drive"), ("chassis.constraints=gridConstraints21.Value;",
                                                 "chassis.constraints|=RigidbodyConstraints.FreezePositionX|RigidbodyConstraints.FreezePositionZ;")),
        ("Crash8", code("Crash8"), ("boolloose=crash8Hot>0||grounded<2||up.y<.6f;",)),
        ("NativeTyreSurface", surface, (".forwardFriction=", ".sidewaysFriction=")),
        ("VehicleHandlingDrive", code("VehicleHandlingDrive"), ("Profile.Simulation=>",)),
    ):
        for token in tokens:
            if body.count(token) != 1:
                yield f"{name}.cs needs exactly one {token} in the shared wheel path."
    if re.search(r"\b(?:Drive10Slide|steering|steerDegrees|angularVelocity)\b",
                 files.get("Assets/Amherst/Burnout20.cs", "")):
        yield "Burnout20.cs: let the driven wheels spin without commanding a slide or a heading."
    if re.search(r"\b(?:Drive10Slide|steering|steerDegrees|turn|angularVelocity)\b",
                 files.get("Assets/Amherst/VehicleWheelDrive.cs", "")):
        yield "VehicleWheelDrive.cs: do not use steering or body rotation to loosen tyres or correct slides."
    if re.search(r"\b(?:yaw|stability|recovery|drift)\b", files.get("Assets/Amherst/VehicleHandlingDrive.cs", "")):
        yield "VehicleHandlingDrive.cs: profiles tune the rack and grip, not automatic corrections."
    for name, body, allowed in (
        ("Handling", handling, ("-velocity*(row.Drag*velocity.magnitude),ForceMode.Force",)),
        ("VehicleWheelDrive", drive, ("-w.forward*(rolling*", "-w.forward*(extra*", "chassis.rotation*Vector3.up*bump,")),
        ("Rally21Drive", code("Rally21Drive"), ("forward*(-plough*", "right*(-plough*")),
    ):
        forces = re.findall(r"chassis\.AddForce(?:AtPosition)?\(([^;]+)\);", body)
        if any(not force.startswith(allowed) for force in forces):
            yield f"{name}.cs: only aerodynamic drag, rolling resistance, bump stops and soil ploughing are allowed."
    for name, body in (
        ("Handling", handling.partition("voidP1Forces(")[2].partition("voidP1FinishDrive(")[0]),
        ("Rally21Drive", code("Rally21Drive").partition("voidGridHold21(")[2].partition("floatBumpDrive21(")[0]),
        ("VehicleWheelDrive", drive),
        ("Burnout20", code("Burnout20")),
    ):
        if re.search(r"chassis\.(?:angularVelocity|linearVelocity|velocity)[-+*/]?=(?!=)", body):
            yield f"{name}.cs: never set chassis speed while driving or holding the grid."
    # No second inventory. The measured fleet and the registry must agree both ways.
    fleet = re.search(r"fleetRaceCars=\{([^}]+)\}", code("FleetRaceCheck"))
    expected = set(fleet.group(1).split(",")) - {"FleetRaceBuild", ""} if fleet else set()
    registered = re.findall(r"VehicleHandling\.Register\(([\w.]+)[,)]",
                            "".join(compact_source(v) for v in files.values() if "Register" in v))
    if not expected or set(registered) != expected or len(registered) != len(expected):
        yield ("Register every stock car once and cover it in FleetRaceCheck. "
               f"Missing registrations {sorted(expected-set(registered))}, untested {sorted(set(registered)-expected)}.")


def git(*args):
    return subprocess.run(["git", *args], check=True, capture_output=True).stdout


def count(commit, files):
    found = {name: {} for name in RULES}
    paths = [p for p in git("ls-tree", "-r", "-z", "--name-only", commit, "Assets", SIMULATOR).decode().split("\0")
             if p.endswith(".cs")]
    feed = "".join(f"{commit}:{p}\n" for p in paths).encode()
    data = subprocess.run(["git", "cat-file", "--batch"], input=feed, check=True, capture_output=True).stdout
    at = 0
    for path in paths:
        end = data.index(b"\n", at)
        size = int(data[at:end].split()[-1])
        text = data[end + 1:end + 1 + size].decode("utf-8", "replace")
        at = end + size + 2
        files[path] = driving_code(text)
        fixture = path.startswith("Assets/Editor/") or re.search(r"(Probe|Check|Bench|Tour|TestSeam)\.cs$", path)
        text = re.sub(r"(?m)^\s*//.*$", "", text)
        for name, (pattern, _) in RULES.items():
            if fixture and name not in ("tyreSolver", "handlingAssist", "chassisForce", "wheelDisabled"):
                continue
            n = matches(name, pattern, files[path] if name in DRIVING else text)
            if n:
                found[name][path] = n
    return found


def check(commit, now, files, *, pull_request=False, lower=False, first=False):
    violations = list(driving_errors(files))
    if not first or pull_request:
        left = json.loads(git("show", f"{commit}:{STORE}"))
    if pull_request:
        previous = json.loads(git("show", f"{commit}^1:{STORE}"))
        violations.extend(raised_limits(previous, left))
    for message in violations:
        print(message)
    if first:
        left = now
    broken = [(name, path, n, left.get(name, {}).get(path, 0)) for name, files in now.items()
              for path, n in files.items() if n > left.get(name, {}).get(path, 0)]
    if broken or violations:
        for name, path, n, allowed in broken:
            print(f"{path}: {n} x {name}, allowed {allowed}. {RULES[name][1]}")
        print("\nThese are ways we removed on purpose. If Unity really has no answer, say so in the pull request and ask the owner first.")
        return 1
    if lower or first:
        with open(STORE, "w", encoding="utf-8", newline="\n") as f:
            json.dump(now, f, indent=1, sort_keys=True)
            f.write("\n")
        print(f"wrote {STORE}")
    print("OK: " + ", ".join(f"{name} {sum(now[name].values())} left" for name in RULES))
    return 0


def main():
    args = sys.argv[1:]
    commit = next((a for a in args if not a.startswith("-")), "HEAD")
    files = {}
    now = count(commit, files)
    return check(commit, now, files, pull_request="--pull-request" in args,
                 lower="--lower" in args, first="--first" in args)


if __name__ == "__main__":
    sys.exit(main())
