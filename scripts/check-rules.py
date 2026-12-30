#!/usr/bin/env python3
"""Fail if a change brings back something the game now leaves to Unity.

  python3 scripts/check-rules.py            check the last commit
  python3 scripts/check-rules.py <commit>   check another commit or branch
  python3 scripts/check-rules.py --lower    after removing old code: write the lower numbers to scripts/rules.json

The rules are in AGENTS.md under "Unity first". scripts/rules.json holds what is still left of the old ways, per file.
Those numbers may only go down. Reads Git only, so it needs neither Unity nor the downloaded assets.
Exit code: 0 fine, 1 a rule is broken.
"""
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
# Existing crash, recovery, rally and burnout code is counted separately by file.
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
    "tyreSolver": (r"\b(?:Drive10(?:Prepare|Step|After)|drive10Tyre\s*\.\s*Force)\s*\(|\bnew\s+Drive10Pacejka\b",
                   "The shared WheelCollider path owns tyre forces. Keep the old solver off registered cars."),
}
RULES.update(DRIVING)
CS_SKIP = re.compile(r'//[^\n]*|/\*.*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\'', re.S)


def driving_code(text):
    # Ignore examples in comments and string literals, but keep token boundaries.
    text = CS_SKIP.sub(" ", text)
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


def driving_errors(files):
    def code(name):
        return re.sub(r"\s+", "", files.get("Assets/Amherst/" + name + ".cs", ""))

    drive = code("VehicleWheelDrive")
    handling = code("Handling")
    surface = code("NativeTyreSurface")
    if re.findall(r"vehicleNative=(?!=)([^;]+);", drive) != ["registered"]:
        yield "Use the model registry to select native handling in VehicleWheelDrive.cs."
    for name, body, tokens in (
        ("VehicleWheelDrive", drive, ("VehicleHandling.TryGet(", ".GetGroundHit(", "Drive10Under(",
                                      "NativeTyreSurface.Apply(", ".motorTorque=", ".brakeTorque=")),
        ("Handling", handling, (".steerAngle=", "VehicleWheels(")),
        ("NativeTyreSurface", surface, (".forwardFriction=", ".sidewaysFriction=")),
    ):
        for token in tokens:
            if token not in body:
                yield f"{name}.cs needs {token} in the shared wheel path."
    # While the old solver exists it must be mutually exclusive with native wheels.
    for native, old in (("VehicleWheels", "Drive10Step"), ("Drive10Mark", "Drive10After")):
        if old + "(" in handling and not re.search(
                rf"if\(vehicleNative\)\{{?{native}\([^;]*;\}}?elseif\(Drive10On\)\{{?{old}\(", handling):
            yield f"Handling.cs must use {native} for native cars and isolate {old} in the fallback."
    simulation = re.search(r"Profile\.Simulation=>new(?:Settings)?\(([^)]+)\)", code("VehicleHandlingDrive"))
    if not simulation or simulation.group(1).split(",")[3:5] != ["0", "0"]:
        yield "Simulation must default to zero yaw and stability assistance in VehicleHandlingDrive.cs."
    # No second inventory. The measured fleet and the registry must agree both ways.
    fleet = re.search(r"fleetRaceCars=\{([^}]+)\}", code("FleetRaceCheck"))
    expected = set(fleet.group(1).split(",")) - {"FleetRaceBuild", ""} if fleet else set()
    registered = re.findall(r"VehicleHandling\.Register\(([\w.]+)[,)]",
                            "".join(re.sub(r"\s+", "", v) for v in files.values() if "Register" in v))
    if not expected or set(registered) != expected or len(registered) != len(expected):
        yield ("Register every stock car once and cover it in FleetRaceCheck. "
               f"Missing registrations {sorted(expected-set(registered))}, untested {sorted(set(registered)-expected)}.")


def git(*args):
    return subprocess.run(["git", *args], check=True, capture_output=True).stdout


def count(commit, files):
    found = {name: {} for name in RULES}
    paths = [p for p in git("ls-tree", "-r", "-z", "--name-only", commit, "Assets/Amherst").decode().split("\0")
             if p.endswith(".cs") and (p == "Assets/Amherst/FleetRaceCheck.cs" or not re.search(r"(Probe|Check|Bench|Tour|TestSeam)\.cs$", p))]
    feed = "".join(f"{commit}:{p}\n" for p in paths).encode()
    data = subprocess.run(["git", "cat-file", "--batch"], input=feed, check=True, capture_output=True).stdout
    at = 0
    for path in paths:
        end = data.index(b"\n", at)
        size = int(data[at:end].split()[-1])
        text = data[end + 1:end + 1 + size].decode("utf-8", "replace")
        at = end + size + 2
        files[path] = driving_code(text)
        if path == "Assets/Amherst/FleetRaceCheck.cs":
            continue
        text = re.sub(r"(?m)^\s*//.*$", "", text)
        for name, (pattern, _) in RULES.items():
            n = matches(name, pattern, files[path] if name in DRIVING else text)
            if n:
                found[name][path] = n
    return found


def main():
    args = sys.argv[1:]
    lower = "--lower" in args
    commit = next((a for a in args if not a.startswith("-")), "HEAD")
    files = {}
    now = count(commit, files)
    violations = list(driving_errors(files))
    for message in violations:
        print(message)
    if "--first" in args:
        left = now
    else:
        left = json.loads(git("show", f"{commit}:{STORE}"))
    broken = [(name, path, n, left.get(name, {}).get(path, 0)) for name, files in now.items()
              for path, n in files.items() if n > left.get(name, {}).get(path, 0)]
    if broken or violations:
        for name, path, n, allowed in broken:
            print(f"{path}: {n} x {name}, allowed {allowed}. {RULES[name][1]}")
        print("\nThese are ways we removed on purpose. If Unity really has no answer, say so in the pull request and ask the owner first.")
        return 1
    if lower or "--first" in args:
        with open(STORE, "w", encoding="utf-8", newline="\n") as f:
            json.dump(now, f, indent=1, sort_keys=True)
            f.write("\n")
        print(f"wrote {STORE}")
    print("OK: " + ", ".join(f"{name} {sum(now[name].values())} left" for name in RULES))
    return 0


if __name__ == "__main__":
    sys.exit(main())
