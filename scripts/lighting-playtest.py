#!/usr/bin/env python3
"""Matched AMHERST_TESTS players. Build each restored game in a separate SSD directory:
AMHERST_TESTS=1 "$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BuildAmherst.Mac
python3 scripts/lighting-playtest.py capture /Volumes/SSD/base/Amherst.app /Volumes/SSD/light/control
python3 scripts/lighting-playtest.py capture /Volumes/SSD/final/Amherst.app /Volumes/SSD/light/candidate
python3 scripts/lighting-playtest.py compare /Volumes/SSD/light/control /Volumes/SSD/light/candidate

Use the same GPU, display, map pack and test patch. Keep output outside either game.
Inspect like-named -raw.exr at 0 EV (linear HDR), -raw.png (sRGB clipping) and
ordinary .png (live preset). -dark is the separate garage lamp isolation test.
Thresholds below are review gates, not visual approval. All luma deltas use 0..255.
"""
import argparse
import json
import math
import os
from pathlib import Path
import subprocess
import sys

PRESETS = ("Low", "Medium", "High", "Ultra")
ROOMS = ("antonios", "cvs", "cinemark", "walmart", "homedepot", "townhall", "library")
# ShotTour map convention (east, south). Same XZ and heading over and under the slab.
ROWS = {}
for phase, hour in (("day", 12), ("night", 22.5)):
    for level in ("above", "under"):
        ROWS[f"{level}-{phase}"] = (-319, 1503.144, -335, 1503.144, 1.45, 64, hour)
    ROWS[f"ramp-{phase}"] = (-309.4, 1483, -309.4, 1498, 1.45, 64, hour)
# Southbound toward WalkGrid 6302552831 from RoadRules approach 66613374.
ROWS["traffic"] = (-403, 1548, -401.85, 1561.68, 2, 64, 22.5)
ROWS["skin"] = (-390.74, 1556.69, -400, 1556.69, 1.6, 36, 12)
STILLS = list(ROWS) + [f"{r}-{p}" for r in ROOMS for p in ("street", "inside", "return")] + ["auditorium", "sales", "cart"]
MOTION = [f"{r}-{p}" for r in ROOMS for p in ("enter", "exit")]
DARK = ["above-night-dark", "under-night-dark"]


def capture(app, root, scope):
    exe = app / "Contents/MacOS/Amherst" if app.suffix == ".app" else app
    if not exe.is_file():
        raise ValueError(f"missing player {exe}")
    root.mkdir(parents=True, exist_ok=False)
    shots = root / "shots.csv"
    shots.write_text("".join(f"{k}," + ",".join(map(str, v)) + ",clear,free,0\n" for k, v in ROWS.items()))
    failed = False
    for preset in PRESETS:
        out = root / preset
        out.mkdir()
        env = dict(os.environ, AMHERST_LIGHTING="1", AMHERST_SHOTS=str(shots), AMHERST_OUTPUT=str(out))
        cmd = [str(exe), "-amherstTest", "-detail", "-live18", str(out / "mail"),
               "-force-metal", "-screen-fullscreen", "0", "-screen-width", "640", "-screen-height", "360",
               "-gfx", preset, "-gfxSize", "1920x1080", "-logFile", str(out / "player.log")]
        print(*cmd, flush=True)
        subprocess.run(cmd, check=True, env=env, timeout=7200)
        if "AMHERST lighting capture complete" not in (out / "player.log").read_text(errors="replace"):
            raise ValueError(f"{out}: missing completion marker")
        issues = audit(load(out), preset, scope)
        print(preset, "capture checks", sorted(issues))
        failed |= bool(issues)
    return int(failed)


def load(folder):
    groups = {k: [] for k in STILLS + [k+"-raw" for k in STILLS] + MOTION + DARK}
    previous = -1
    with (folder / "lighting.jsonl").open() as stream:
        for s in map(json.loads, stream):
            k = s["name"]
            if s["frame"] <= previous or len(s["tiles"]) != 144 or len(s["rgb"]) != 3:
                raise ValueError(f"{folder}/{k}: repeated frame or incomplete meter")
            previous = s["frame"]
            groups[k].append(s)
    for k, rows in groups.items():
        if k in MOTION:
            if len(rows) < 2:
                raise ValueError(f"{folder}/{k}: no walk")
        elif len(rows) != (24 if k in STILLS else 1):
            raise ValueError(f"{folder}/{k}: incomplete burst")
        for suffix, magic in [(".png", b"\x89PNG\r\n\x1a\n"), (".exr", b"v/1\x01")]:
            if suffix == ".exr" and k in STILLS + MOTION:
                continue
            with (folder / (k+suffix)).open("rb") as image:
                if image.read(len(magic)) != magic:
                    raise ValueError(f"{folder}/{k}: invalid {suffix}")
    return groups


def distance(a, b):
    return math.dist([a[k] for k in sorted(a)], [b[k] for k in sorted(b)])


def matched(a, b):
    return (all(a[k] == b[k] for k in ("gpu", "preset", "quality", "weather", "room", "level", "post"))
            and all(abs(a[k]-b[k]) < .001 for k in ("hour", "rain", "wet", "scale", "fov"))
            and all(distance(a[k], b[k]) < .01 for k in ("eye", "actor"))
            and all(distance(a[k], b[k]) < .001 for k in ("forward", "up")))


def step(a, b):
    # A large coherent change in one frame, or a large change of the whole mean.
    diffs = [x-y for x, y in zip(a["tiles"], b["tiles"])]
    return (abs(a["mean"]-b["mean"]) > 12 or
            max(sum(d > 30 for d in diffs), sum(d < -30 for d in diffs)) >= 29 or
            abs(a["ev"]-b["ev"]) > .18)


def audit(groups, preset, scope):
    volumes = scope in ("volumes", "combined")
    layers = scope in ("layers", "combined")
    aisle = 1 << 1
    direct = 1 | (1 << 6)
    issues = set()
    def first(k):
        return groups[k][0]

    for k, rows in groups.items():
        still = k in STILLS
        natural = still or k in MOTION
        base = k.removesuffix("-raw").removesuffix("-dark")
        hour = ROWS[base][6] if base in ROWS else 12
        for s in rows:
            if (s["preset"] != preset or s["quality"] != PRESETS.index(preset) or s["post"] != natural
                    or s["weather"] or abs(s["hour"]-hour) > .001 or s["rain"] > .001):
                issues.add(k+" wrong preset, post, clock or weather")
            if (not all(math.isfinite(x) for x in [*s["tiles"], *s["rgb"], s["mean"], s["ev"], s["black"], s["white"]])
                    or s["black"] >= .98 or s["mean"] < 3):
                issues.add(k+" invalid or black")
            if s["white"] >= .95 or s["mean"] > 249:
                issues.add(k+" blown")
            if (not s["feature"] or not s["gi"] or not s["transport"] & 1 or s["transport"] & 0xc0
                    or s["giSteps"] != (4 if preset in PRESETS[:2] else 5)):
                issues.add(k+" GI feature, cascades or transport mask")
            if not s["volumeMask"] or not s["sun"] or layers != s["layers"]:
                issues.add(k+" inactive layer state")
            if still and not matched(first(k), s):
                issues.add(k+" drift during burst")
            anchor = s["anchor"]
            actor_gap = math.hypot(anchor["x"]-s["actor"]["x"], anchor["z"]+s["actor"]["y"])
            if not s["trigger"] or not (distance(anchor, s["eye"]) < .05 or actor_gap < .5):
                issues.add(k+" detached volume trigger")
            if s["layers"] and s["misses"]:
                issues.add(k+" fixtures miss their own shell")
            if volumes and not s["actorBound"]:
                issues.add(k+" volume trigger is not the controlled actor")
            # Only Boltwood aisle lamps use an exclusive bit. All other lights
            # still need to reach both admitted and receive-only meshes.
            if layers:
                garage = base.startswith(("above-", "under-", "ramp-"))
                if s["sun"] & aisle or s["sun"] & direct != direct:
                    issues.add(k+" ordinary direct light mask")
                if garage:
                    if not s["shell"] & aisle or not s["pavement"] or s["pavement"] & aisle:
                        issues.add(k+" garage receiver or pavement mask")
                    if not k.endswith("-dark") and s["lamps"] != aisle:
                        issues.add(k+" aisle lamps not isolated")
                elif (s["shell"] | s["lamps"]) & aisle:
                    issues.add(k+" aisle bit outside garage")
                elif s["lamps"] and s["lamps"] & direct != direct:
                    issues.add(k+" shop lamp direct mask")
        for a, b in zip(rows, rows[1:]):
            if b["frame"] != a["frame"]+1 or step(a, b):
                issues.add(k+" frame gap, flash or exposure step")
        if still:
            raw = first(k+"-raw")
            if not matched(dict(rows[0], post=False), raw):
                issues.add(k+" changed pose before raw capture")
    for room in ROOMS:
        for phase, inside in (("enter", True), ("exit", False)):
            states = [s["room"] for s in groups[room+"-"+phase]]
            if not inside:
                states.reverse()
            if states[0] or states[-1] != room or states != sorted(states):
                issues.add(room+" incomplete "+phase)
        if first(room+"-inside")["room"] != room or first(room+"-street")["room"] or first(room+"-return")["room"]:
            issues.add(room+" membership")
    for phase in ("day", "night"):
        top, bottom = (first(f"{k}-{phase}") for k in ("above", "under"))
        if (top["level"] != "Invalid" or bottom["level"] != "Lower" or first("ramp-"+phase)["level"] != "Ramp"
                or top["eye"]["y"]-bottom["eye"]["y"] < 2
                or any(top["eye"][k] != bottom["eye"][k] for k in ("x", "z"))
                or distance(top["forward"], bottom["forward"]) > .001):
            issues.add(phase+" unmatched slab or wrong ramp")
    for k in ("traffic", "traffic-raw"):
        s = first(k)
        if not s["oncoming"] or not s["trafficLamps"] or not s["headlights"] or s["beam"] <= 0:
            issues.add(k+" missing traffic or headlamps")
        if s["layers"] and not s["headlights"] & s["pavement"]:
            issues.add(k+" beam misses pavement")
    if not first("skin")["skin"] & first("skin")["sun"] and first("skin")["layers"]:
        issues.add("skin excluded from sunlight")
    if volumes:
        for room in ROOMS:
            for leg in ("enter", "exit"):
                values = [s["locals"] for s in groups[room+"-"+leg]]
                if len(set(values)) < 2:
                    issues.add(room+" "+leg+" no volume transition")
        for k in ["under-day", "under-night", "auditorium", "sales", "cart"] + [r+"-inside" for r in ROOMS]:
            s = first(k)
            if not s["locals"] or not s["shell"] or not s["pavement"]:
                issues.add(k+" missing local volume, shell or pavement")
            if k != "auditorium" and not s["lamps"]:
                issues.add(k+" missing local lights")
        for k in ["above-day", "above-night"] + [r+"-"+leg for r in ROOMS for leg in ("street", "return")]:
            if "/inside" in first(k)["locals"]:
                issues.add(k+" interior volume outside")
    for level in ("above", "under"):
        on, off = (first(level+"-night-"+k) for k in ("raw", "dark"))
        delta = [a-b for a, b in zip(on["tiles"], off["tiles"])]
        print(preset, level, "aisle lamps delta mean/peak", round(on["mean"]-off["mean"], 2), round(max(delta), 2))
        if not matched(on, off) or not on["lamps"] or off["lamps"]:
            issues.add(level+" invalid lamp isolation")
        if level == "above" and (on["mean"]-off["mean"] > 3 or sum(x > 10 for x in delta) >= 8):
            issues.add("aisle light leak above slab")
        if level == "under" and sum(x > 5 for x in delta) < 5:
            issues.add("no positive aisle lamp response")
    return issues


def crossing(rows):
    return next((s for s in rows if s["room"] != rows[0]["room"]), None)


def compare(control, candidate, scope):
    failed = False
    identities = {}
    for preset in PRESETS:
        a, b = load(control/preset), load(candidate/preset)
        for role, groups in (("control", a), ("candidate", b)):
            identity = identities.setdefault(role, groups["skin"][0]["build"])
            if not identity or any(s["build"] != identity for rows in groups.values() for s in rows):
                raise ValueError(role+" missing or mixed build IDs")
            issues = audit(groups, preset, scope if role == "candidate" else "baseline")
            print(preset, role, sorted(issues))
            failed |= bool(issues)
        if identities["control"] == identities["candidate"]:
            raise ValueError("need distinct test builds")
        for k in MOTION:
            before, after = crossing(a[k]), crossing(b[k])
            if not before or not after or not matched(before, after):
                print(preset, k, "UNMATCHED threshold frame")
                failed = True
        for k in STILLS:
            x, y = a[k+"-raw"][0], b[k+"-raw"][0]
            if not matched(x, y):
                print(preset, k, "UNMATCHED")
                failed = True
                continue
            rgb = [round(j-i, 2) for i, j in zip(x["rgb"], y["rgb"])]
            ev = b[k][0]["ev"]-a[k][0]["ev"]
            delta = y["mean"]-x["mean"]
            print(preset, k, "raw delta", round(delta, 2), rgb, "live EV delta", round(ev, 3),
                  "trigger", y["trigger"], y["locals"])
            changed = sum(abs(i-j) > 40 for i, j in zip(x["tiles"], y["tiles"]))
            if abs(delta) > 25 or max(rgb)-min(rgb) > 16 or abs(ev) > 1 or changed > 36:
                print("REVIEW large lighting shift", preset, k)
                failed = True
    return int(failed)


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("action", choices=["capture", "compare"])
    p.add_argument("first", type=Path, help="player or control folder")
    p.add_argument("second", type=Path, help="fresh output folder or candidate folder")
    p.add_argument("--scope", choices=["baseline", "volumes", "layers", "combined"],
                   help="expected features of captured player or second comparison folder")
    args = p.parse_args()
    try:
        operation = capture if args.action == "capture" else compare
        sys.exit(operation(args.first.resolve(), args.second.resolve(), args.scope or ("baseline" if args.action == "capture" else "combined")))
    except (OSError, ValueError, KeyError, subprocess.SubprocessError) as exc:
        sys.exit(f"Lighting evidence incomplete: {exc}")
