#!/usr/bin/env python3
"""Read a drive recording (Ride18.cs, DriveRecord) and list what moved wrongly, object by object.

  scripts/read-drive.py                 the newest recording of the game on this Mac
  scripts/read-drive.py drive-….bin     that one
  scripts/read-drive.py --csv out.csv   also write every picture as a table
  scripts/read-drive.py --around 83.5   every picture within one second of that moment
"""
import argparse, array, glob, math, os

BODY = {-2: "Valley GT", -1: "touring coupe"}


def load(path):
    with open(path, "rb") as f:
        names = f.readline().decode().strip().split(",")
        data = array.array("f")
        raw = f.read()
    wide = len(names)
    data.frombytes(raw[: len(raw) // (4 * wide) * 4 * wide])
    return names, [data[i : i + wide] for i in range(0, len(data), wide)]


def turn(a, b):
    """From angle a to angle b, degrees."""
    return (b - a + 180) % 360 - 180


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("file", nargs="?")
    ap.add_argument("--csv")
    ap.add_argument("--around", type=float)
    ap.add_argument("--top", type=int, default=15)
    a = ap.parse_args()
    path = a.file or max(glob.glob(os.path.expanduser(
        "~/Library/Application Support/Long Way Home/Amherst/rides/drive-*.bin")), default=None)
    if not path:
        raise SystemExit("no recording yet: drive a car first")
    names, rows = load(path)
    c = {n: i for i, n in enumerate(names)}
    if not rows:
        raise SystemExit("empty recording")
    t0 = rows[0][c["clock"]]
    if a.csv:
        with open(a.csv, "w") as f:
            f.write(",".join(names) + "\n")
            for r in rows:
                f.write(",".join(f"{v:.5g}" for v in r) + "\n")
    if a.around is not None:
        show = "clock real speed steer throttle braking yaw roll screenX screenY w0drawnY w0load w1load w2load w3load".split()
        print(" ".join(f"{n:>9}" for n in show))
        for r in rows:
            if abs(r[c["clock"]] - t0 - a.around) <= 1:
                print(" ".join(f"{r[c[n]] - (t0 if n == 'clock' else 0):9.3f}" for n in show))
        return

    found = {}  # (object, fault) -> list of (size, time, x, y, speed)
    unit = {}

    def note(what, fault, size, limit, u, r):
        unit[(what, fault)] = u
        found.setdefault((what, fault), []).append(
            (size / limit, size, r[c["clock"]] - t0, r[c["physX"]], -r[c["physZ"]], r[c["speed"]]))

    def local(r, a_, b_):
        """b - a in the axes of the car: right, up, ahead (level)."""
        d = [r[c[b_ + k]] - r[c[a_ + k]] for k in "XYZ"]
        h = math.radians(r[c["yaw"]])
        return (d[0] * math.cos(h) - d[2] * math.sin(h), d[1], d[0] * math.sin(h) + d[2] * math.cos(h))

    pictures = {}
    seconds = {}
    p = q = None
    since = rows[0][c["clock"]]
    for r in rows:
        if p is not None and (r[c["clock"]] - p[c["clock"]] > 0.5 or r[c["body"]] != p[c["body"]]):
            p = q = None
            since = r[c["clock"]]
        if r[c["clock"]] - since < .3:  # just got in, or back from a menu
            continue
        body = int(r[c["body"]])
        name = BODY.get(body, f"street car {body}")
        pictures[name] = pictures.get(name, 0) + 1
        seconds[name] = seconds.get(name, 0) + r[c["real"]]
        if p is not None:
            jump = math.dist([r[c["phys" + k]] for k in "XYZ"], [p[c["phys" + k]] for k in "XYZ"])
            if jump > 3 + 2 * abs(p[c["speed"]]) * max(r[c["dt"]], .01):
                note(name, "was put somewhere else", jump, 1, "m", r)
                p = q = None
        if p is not None:
            now, was = local(r, "smooth", "drawn"), local(p, "smooth", "drawn")
            note(name, "body beside its physics (picture to picture)", 100 * max(abs(now[0] - was[0]), abs(now[2] - was[2])), 1, "cm", r)
            for w in range(4):
                for fault, k, limit in (("wheel off its place on the car", "XZ", 1), ("wheel up or down in one picture", "Y", 4)):
                    note(name, fault, 100 * max(abs(r[c[f"w{w}drawn{x}"]] - p[c[f"w{w}drawn{x}"]]) for x in k), limit, "cm", r)
            if q is not None and min(r[c["dt"]], p[c["dt"]]) > 0:
                yaw = turn(p[c["yaw"]], r[c["yaw"]]) / r[c["dt"]] - turn(q[c["yaw"]], p[c["yaw"]]) / p[c["dt"]]
                note(name, "turning rate jumps", abs(yaw), 25, "degrees/s", r)
                lean = turn(p[c["roll"]], r[c["roll"]]) - turn(q[c["roll"]], p[c["roll"]])
                note(name, "lean jumps", abs(lean), .6, "degrees", r)
                off = math.hypot(*(r[c[k]] - 2 * p[c[k]] + q[c[k]] for k in ("screenX", "screenY")))
                note(name, "jumps on the screen", off, 4, "pixels", r)
            down = sum(r[c[f"w{w}down"]] != p[c[f"w{w}down"]] for w in range(4))
            note(name, "wheels gain or lose the road", down, 1, "wheels", r)
            if r[c["hit"]] != p[c["hit"]] and r[c["hot"]] > 0:
                note(name, "hit something", r[c["hit"]], 2, "m/s", r)
            before = {int(p[c[f"car{i}id"]]): i for i in range(3)}
            for i in range(3):
                who = int(r[c[f"car{i}id"]])
                if who < 0 or who not in before or r[c[f"car{i}crashed"]]:
                    continue
                j = before[who]
                step = math.hypot(r[c[f"car{i}x"]] - p[c[f"car{j}x"]], r[c[f"car{i}y"]] - p[c[f"car{j}y"]])
                note("traffic", "step does not fit its speed", 100 * abs(step - r[c[f"car{i}speed"]] * r[c["even"]]), 10, "cm", r)
                note("traffic", "turns in one picture", abs(math.degrees(math.remainder(
                    r[c[f"car{i}heading"]] - p[c[f"car{j}heading"]], 2 * math.pi))), 4, "degrees", r)
                if r[c["even"]] > 0:
                    note("traffic", "speed changes too hard", abs(r[c[f"car{i}speed"]] - p[c[f"car{j}speed"]]) / r[c["even"]], 12, "m/s²", r)
        note("the game", "own car and traffic run on different clocks", 100 * abs(r[c["dt"]] - r[c["even"]]) * abs(r[c["speed"]]), 5, "cm", r)
        note("the game", "slow picture", r[c["real"]] * 1000, 50, "ms", r)
        if r[c["mark"]]:
            note(name, "MARKED by the player", 1, 1, "", r)
        q, p = p, r

    print(f"{os.path.basename(path)}: {len(rows)} pictures, " +
          ", ".join(f"{n} {seconds[n]:.0f} s" for n in pictures))
    print(f"\n{'object':<16}{'what':<46}{'half':>8}{'99 %':>8}{'worst':>9}  too much in")
    for (what, fault), l in sorted(found.items()):
        v = sorted(x[1] for x in l)
        bad = sum(x[0] >= 1 for x in l)
        if v[-1] == 0:
            continue
        print(f"{what:<16}{fault:<46}{v[len(v) // 2]:8.2f}{v[int(len(v) * .99)]:8.2f}{v[-1]:9.2f} {unit[(what, fault)]:<10} {bad} of {len(l)}")
    print("\nWorst moments (seconds into the recording, map place):")
    worst = []
    for (what, fault), l in found.items():
        taken = []
        for x in sorted(l, reverse=True):  # the worst picture of each second
            if x[0] < 1 or len(taken) == 5:
                break
            if all(abs(x[2] - t) > 1 for t in taken):
                taken.append(x[2])
                worst.append((x, what, fault))
    worst.sort(key=lambda x: ("MARKED" not in x[2], -x[0][0]))
    for x, what, fault in worst[: a.top]:
        print(f"  {x[2]:7.2f} s  ({x[3]:.0f}, {x[4]:.0f}) at {x[5]:4.1f} m/s  {what}: {fault}, {x[1]:.1f} {unit[(what, fault)]}")


if __name__ == "__main__":
    main()
