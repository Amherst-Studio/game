#!/usr/bin/env python3
"""Run camera checks against an existing restored Amherst Mac test player.

Build once with AMHERST_TESTS=1 using BuildAmherst.Mac. Supply the .app and
a fresh output directory. Use --cases walk alley for a focused rerun. Omit
--cases for all nine scenarios and the tour. Compare complete runs with the
same quality, map, display and lighting. Keep the player focused without input.

A response starts at the test command and ends at the first URP lens render
with at least 0.15 degrees of directed yaw or FOV reduction. Review elapsed
milliseconds alongside frame counts. Screen readbacks can affect pacing.
These are software timings. No controller, GPU scanout or display delay is
measured. Review CSV margins, level changes, cuts, occluders and pictures
even when the hard checks pass.
"""
import argparse
import csv
import json
import math
import os
import hashlib
import re
import struct
import subprocess
import sys
from pathlib import Path

VERSION = "6000.7.0f1"
PICTURES = {
    "road": "exit exit-settled entry entry-settled free-look drive",
    "reverse": "reverse rear-view reverse-return",
    "walk": "walk turn aim release",
    "alley": "passage obstructed",
    "garage": "ramp landing",
    "ascent": "ramp landing",
    "diner": "interior indoor-turn",
    "scene": "dialogue handoff control-return",
    "respawn": "knockout clinic control-return",
}
INPUTS = {"road": ["pad-look"], "walk": ["look-back", "aim"], "diner": ["diner-look"],
          "scene": ["control-return"], "respawn": ["control-return"]}
# Ordinary ShotTour rows. The player chooses the lens for every picture.
SHOTS = """name,eyeX,eyeZ,aimX,aimZ,eyeHeightAboveGround,fovDegrees,hour,weather,mode,settleSeconds
cherry-walk,660,-1045,646.51,-1090.99,1.8,53,13,clear,walk,2
cherry-chase,660,-1045,646.51,-1090.99,2.2,49,13,clear,drive,2
cherry-seat,660,-1045,646.51,-1090.99,1.4,62,13,clear,seat,2
library-passage,-445,1517.7,-426,1517.7,1.8,53,13,clear,walk,2
boltwood-mouth,-309.4,1463,-309.4,1480,1.8,53,13,clear,walk,2
candido,-419.5,1458.25,-419.5,1453,1.8,53,13,clear,walk,2
"""


def require(condition, message):
    if not condition:
        raise ValueError(message)


def png(path, tour):
    with path.open("rb") as f:
        header = f.read(24)
        f.seek(-12, os.SEEK_END)
        tail = f.read()
    require(header[:8] == b"\x89PNG\r\n\x1a\n" and tail[4:8] == b"IEND", f"incomplete {path}")
    size = struct.unpack(">II", header[16:24])
    require(size == (1920, 1080) if tour else min(size) > 0, f"invalid size {size} in {path}")


def audit(folder, trial):
    text = (folder / "player.log").read_text(errors="replace")
    require(not re.search(r"AMHERST failed|PROBE FAIL lens|\w+Exception:", text), "failure in player.log")
    if trial == "tour":
        require("AMHERST shot tour passed" in text, "missing shot tour completion")
        for row in csv.DictReader(SHOTS.splitlines()):
            name = row["name"]
            require(f"AMHERST shot {name} saved" in text and f"AMHERST shot {name} timing" in text,
                    f"missing tour evidence for {name}")
            png(folder / (name + ".png"), True)
        return {"shots": len(SHOTS.splitlines()) - 1}
    require(f"PROBE PASS lens {trial}" in text and f"PROBE lens begin {trial} unity={VERSION}" in text,
            "missing player completion or version")
    with (folder / "lens.csv").open(newline="") as f:
        rows = list(csv.DictReader(f))
    summary = re.search(rf"PROBE lens summary {trial} frames=(\d+)", text)
    require(summary and int(summary[1]) == len(rows), "truncated trace")
    by_frame = {int(r["frame"]): r for r in rows}
    require(len(rows) >= 10, "missing frames")
    for previous, current in zip(rows, rows[1:]):
        require(int(previous["frame"]) + 1 == int(current["frame"]) and
                float(previous["render_s"]) < float(current["render_s"]), "out-of-order trace")
    for row in rows:
        require(None not in row and all(math.isfinite(float(row[k])) for k in
                "render_s eye_x eye_y eye_z fov near u v depth top_u top_v top_depth distance angle_deg".split()),
                "invalid lens data")
    for name in PICTURES[trial].split():
        match = re.search(rf"PROBE lens picture {name} frame=(\d+)", text)
        require(match and int(match[1]) in by_frame, f"unmatched picture {name}")
        png(folder / (name + ".png"), False)
    latencies = {}
    for name in INPUTS.get(trial, []):
        match = re.search(rf"PROBE lens input {name} issued=(\d+) render=(\d+) frames=(\d+) ms=([\d.]+)", text)
        require(match and int(match[1]) in by_frame and int(match[2]) in by_frame and
                int(match[2]) - int(match[1]) == int(match[3]), f"missing latency {name}")
        latencies[name] = {"frames": int(match[3]), "ms": float(match[4])}
    return {"frames": len(rows), "input": latencies,
            "max_uncut_deg": max(float(r["angle_deg"]) for r in rows if not r["cut"]),
            "min_subject_distance": min(float(r["distance"]) for r in rows),
            "cuts": [r["frame"] for r in rows if r["cut"]]}


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    cases = [*PICTURES, "tour"]
    parser.add_argument("app", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--cases", nargs="+", choices=cases, default=cases)
    args = parser.parse_args()
    selected = list(dict.fromkeys(args.cases))
    app = args.app.resolve(strict=True)
    player = app / "Contents/MacOS/Amherst"
    assembly = app / "Contents/Resources/Data/Managed/Assembly-CSharp.dll"
    require(sys.platform == "darwin" and os.access(player, os.X_OK), "expected an Amherst Mac player")
    code = assembly.read_bytes()
    require("PROBE lens begin ".encode("utf-16-le") in code, "expected a Mono test player with lens checks")
    evidence = {"app": str(app), "assembly_sha256": hashlib.sha256(code).hexdigest(),
                "selected": selected, "unity": VERSION}
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    print("Session directory", output, flush=True)
    env = dict(os.environ)
    for variable in ("AMHERST_LIGHTING", "AMHERST_TRACE", "AMHERST_SHOTS", "AMHERST_OUTPUT"):
        env.pop(variable, None)
    shots = output / "shots.csv"
    shots.write_text(SHOTS)
    results = {}
    failed = []
    for trial in selected:
        folder = output / trial
        folder.mkdir()
        flags = ["-moveProbe", "-lensProbe", trial]
        settings = dict(env, AMHERST_OUTPUT=str(folder))
        if trial == "tour":
            flags = ["-shotTour"]
            settings["AMHERST_SHOTS"] = str(shots)
        print("Running", trial, flush=True)
        try:
            subprocess.run([player, "-amherstTest", *flags, "-quality", "1", "-gfx", "Medium", "-force-metal", "-screen-fullscreen", "0",
                            "-screen-width", "1920", "-screen-height", "1080", "-logFile", folder / "player.log"],
                           env=settings, cwd=output, check=True, timeout=600)
            results[trial] = audit(folder, trial)
        except (OSError, ValueError, KeyError, TypeError, subprocess.SubprocessError) as error:
            failed.append(trial)
            results[trial] = {"error": str(error)}
            print("FAIL", trial, error, flush=True)
        (output / "results.json").write_text(json.dumps({**evidence, "complete_suite": set(results) == set(cases) and not failed,
            "results": results, "failed": failed}, indent=2) + "\n")
    print("Failed trials", failed)
    return 3 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
