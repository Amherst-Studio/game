#!/usr/bin/env python3
"""Run Play Mode locally. Verify its source-bound results in the required PR job."""
import argparse
import hashlib
import itertools
import math
import os
from pathlib import Path
import subprocess
from statistics import median

REPORT = Path("scripts/driving-evidence.txt")
OFFLINE = "scripts/VehicleSim.cs"
CORE = set("""
Bail70 Handling Drivetrain VehicleHandlingDrive NativeTyreSurface Tune18 Cars18 Drive10 Crash8
Rally21Drive Rally21Rows Burnout20 Manual20 Upgrades20 Upgrades20Shop Pad16 Input/Actions
ClubHatchProbe ClubRaceCheck DrivingSafetyCheck FleetRaceCheck
""".split())
SETTINGS = {"ProjectSettings/" + f for f in ("ProjectVersion.txt", "DynamicsManager.asset", "TimeManager.asset")}
RUNNER = "Assets/Editor/FleetRaceCheckRunner.cs"
ROADS = "1415_12_1 1402_97_1 144_0_6 3571_0_1 264_5_1 2364_18_2 407_77_1 4709_16_1 1324_16_1 625_2_1 1484_3_18 1435_4_1".split()
FLEET = set(map(str, [100, *range(-2, 19)]))
PROFILES = ("Arcade", "Simulation")


def git(*args):
    return subprocess.check_output(["git", *args]).decode()


def tracked(path):
    if path in SETTINGS or path in (RUNNER, OFFLINE):
        return True
    if not path.startswith("Assets/Amherst/") or not path.endswith(".cs"):
        return False
    name = path[len("Assets/Amherst/"):-3]
    return name in CORE or name.endswith("WheelDrive") or name.startswith("Vehicles13/")


def manifest(tree):
    paths = {}
    for row in git("ls-tree", "-r", tree, "Assets/Amherst", RUNNER, OFFLINE, "ProjectSettings").splitlines():
        meta, path = row.split("\t", 1)
        if tracked(path):
            paths[path] = meta.split()[-1]
    return paths


def require(ok, reason):
    if not ok:
        raise ValueError(reason)


def verify_project(root, paths):
    # Do not label an unstaged or different Editor checkout with the staged sources.
    for path, blob in paths.items():
        data = (root / path).read_bytes().replace(b"\r\n", b"\n")
        actual = hashlib.sha1(b"blob %d\0" % len(data) + data).hexdigest()
        require(actual == blob, f"Stage the tested version of {path} and retry.")
    for path in (root / "Assets/Amherst").rglob("*.cs"):
        name = path.relative_to(root).as_posix()
        require(not tracked(name) or name in paths, f"Unstaged driving source {name}")


def stamp(paths):
    listing = "".join(f"{path} {blob}\n" for path, blob in sorted(paths.items()))
    return "SOURCES " + hashlib.sha256(listing.encode()).hexdigest()


def validate(lines, paths, version):
    require(lines and lines[0] == stamp(paths), "Driving sources changed. Stage the code and rerun --record.")
    for tag in (f"DRIVING UNITY {version} step=0.01", "DRIVING DONE True", "RACES DONE 66 valid=True"):
        require(lines.count(tag) == 1, f"Expected {tag}")

    def rows(prefix, width, fields, expected):
        result = {}
        for line in lines:
            if line.startswith(prefix + " "):
                row = line[len(prefix)+1:].split(",")
                key = tuple(row[:fields])
                require(len(row) == width and key not in result, f"Malformed or duplicate {line}")
                result[key] = row
        require(result.keys() == set(expected), f"Incomplete or unexpected {prefix} cases")
        return result.values()

    for r in rows("DRIVING HILL", 10, 1, [(f"dirt{s}{direction}",) for s in ROADS for direction in "AB"]):
        require(r[1] == "True" and 0 < float(r[3]) <= float(r[2]) and 0 <= float(r[4]) <= 2
                and r[5] == "0" and min(map(int, r[6:8])) > 0 and r[8:] == ["0", "0"], f"Hill failed {r}")
    for r in rows("DRIVING PAVED", 7, 0, [()]):
        require(r[0] == "True" and all(math.isfinite(float(x)) for x in r[1:]) and float(r[1]) >= 58
                and float(r[2]) >= 20 and float(r[3]) > 1 and int(r[4]) > 100 and int(r[5]) > 5 and int(r[6]) == 0,
                f"Town road failed {r}")
    pads = list(itertools.product(["ClubHatch"], PROFILES, "01", ("turn", "hand", "brake")))
    pads += list(itertools.product(["ClubHatch"], PROFILES, "2", ["brake"]))
    pads += list(itertools.product(["Coupe", "Pickup", "Van"], ["Arcade"], "01", ["brake"]))
    for r in rows("DRIVING PAD", 18, 4, pads):
        require(r[4] == "True" and all(math.isfinite(float(x)) for x in r[5:]) and float(r[5]) >= 59.99
                and r[17] == "0" and (r[2] != "2" or int(r[15]) > 5), f"Pad failed {r}")
        if r[3] == "brake":
            require(5 < float(r[7]) < 120 and int(r[16]) > 10, f"Braking failed {r}")
        else:
            require(float(r[9]) > 1 and abs(float(r[13])) < 15 and abs(float(r[14])) < 12, f"Recovery failed {r}")
    for r in rows("DRIVING SERVICE", 3, 1, [(p,) for p in PROFILES]):
        require(math.isfinite(float(r[1])) and float(r[1]) > 0 and abs(float(r[2])) < .5, f"Menu brake failed {r}")
    for r in rows("DRIVING GRID", 4, 1, [("0",), ("1",)]):
        require(r[1] == "True" and 0 <= float(r[2]) < .1 and 3 <= float(r[3]) < math.inf, f"Grid failed {r}")
    for r in rows("DRIVING OVERLAP", 8, 2, itertools.product("01", ("False", "True"))):
        require(r[2] == "True" and all(math.isfinite(float(x)) for x in r[3:])
                and (float(r[3]) >= 9 if r[1] == "True" else abs(float(r[3])) < .6)
                and float(r[4]) > -.6 and int(r[5]) > 35 and 30 < int(r[6]) <= int(r[5]), f"Pedal overlap failed {r}")
    for r in rows("DRIVING CORNER", 14, 2, itertools.product("01", ("release", "counter"))):
        require(r[2] == "True" and all(math.isfinite(float(x)) for x in r[3:])
                and float(r[3]) >= 40 and float(r[5]) < 180 and abs(float(r[9])) < 12 and abs(float(r[10])) < 15
                and float(r[11]) > 6.7 and int(r[12]) > 100 and (int(r[13]) > 0 if r[1] == "counter" else int(r[13]) == 0),
                f"Powered corner failed {r}")
    for r in rows("CONTROL", 9, 1, [(car,) for car in FLEET]):
        require(r[1] == "True" and 0 < float(r[3]) < float(r[4]), f"Control failed {r}")
    for r in rows("TURN", 8, 2, itertools.product(("100", "2"), (*PROFILES, "Street"))):
        require(float(r[2]) >= 59.99 and float(r[4]) > 0, f"Turn failed {r}")
    for r in rows("TRIAL", 30, 2, itertools.product(FLEET, ("2", "5"))):
        require(r[2] == "1" and r[3] in ("FINISH", "DNF") and float(r[8]) > 0 and int(r[12]) > 0
                and int(r[11]) >= 0 and math.isfinite(float(r[9])), f"Invalid traffic trial {r}")


def record(unity, folder, root, paths, version):
    verify_project(root, paths)
    folder.mkdir(parents=True, exist_ok=False)
    lines = [stamp(paths)]
    for name, args, tags in (
        ("safety", ["-drivingSafety"], ("DRIVING ",)),
        ("fleet", ["-fleetRoutes", "0,2,5", "-fleetAttempts", "1"], ("CONTROL ", "TURN ", "TRIAL ", "RACES DONE ")),
    ):
        log = folder / (name + ".log")
        print("Running", name, log, flush=True)
        subprocess.run([unity, "-batchmode", "-nographics", "-disableManagedDebugger", "-job-worker-count", "5",
                        "-projectPath", root, "-logFile", log, "-executeMethod", "AmherstEditor.FleetRaceCheckRunner.Run",
                        *args], env={**os.environ, "AMHERST_OUTPUT": str(folder)}, check=True, timeout=5500)
        verify_project(root, paths)
        lines.extend(line for line in log.read_text(errors="replace").splitlines() if line.startswith(tags))
    validate(lines, paths, version)
    REPORT.write_text("\n".join(lines) + "\n")


def summary(lines):
    trial_rows = [line[6:].split(",") for line in lines if line.startswith("TRIAL ")]
    for route, name in (("2", "Night lantern run"), ("5", "Pleasant Street sprint")):
        trials = [row for row in trial_rows if row[1] == route]
        speeds = [float(row[9]) for row in trials if row[3] == "FINISH"]
        impacts = sum(int(row[11]) for row in trials)
        stats = (f"median {median(speeds):.2f} mph, best {max(speeds):.2f} mph"
                 if speeds else "no completed speed")
        print(f"{name} | {len(speeds)} finished | {len(trials)-len(speeds)} DNF | {impacts} impacts | {stats}")
    print("Play Mode evidence matches. 1 paved road, 24 hills, 20 pad tests, 2 service stops, "
          "2 grid starts, 4 pedal overlaps, 4 powered corners, 22 controls, 6 turns, 44 traffic trials.")


def sources(tree):
    paths = manifest(tree)
    version = git("show", tree + ":ProjectSettings/ProjectVersion.txt").splitlines()[0].split()[1]
    return paths, version


def report_lines(tree):
    return git("show", f"{tree}:{REPORT.as_posix()}").splitlines()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("tree", nargs="?", default="HEAD")
    parser.add_argument("--record", nargs=2, metavar=("UNITY", "NEW_LOG_DIR"))
    parser.add_argument("--project", type=Path, default=Path.cwd())
    args = parser.parse_args()
    tree = git("write-tree").strip() if args.record else args.tree
    paths, version = sources(tree)
    if args.record:
        unity, folder = args.record
        record(unity, Path(folder).resolve(), args.project.resolve(), paths, version)
        lines = REPORT.read_text().splitlines()
    else:
        lines = report_lines(tree)
        validate(lines, paths, version)
    summary(lines)


if __name__ == "__main__":
    try:
        main()
    except ValueError as error:
        raise SystemExit(str(error))
