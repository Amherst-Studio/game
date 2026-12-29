"""Report mapped lane kilometers and clear-road spawn slots without Unity."""
import json
import math
import subprocess
from collections import Counter, defaultdict
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


def profiles():
    path = "Assets/Resources/RoadRules.json"
    source = ROOT / path
    raw = source.read_bytes() if source.exists() else subprocess.check_output(
        ["git", "show", "HEAD:" + path], cwd=ROOT)
    return json.loads(raw)["profile"]


def through(index, row):
    direction, lanes, _, widths = row[:4]
    sides = 1 if direction else 2
    count = lanes // sides
    if index in (637, 4878):
        return 1
    if widths:
        count = min(count, int(min(widths) / sides / 2.7))
    return max(1, count)


def survey(roads, rules):
    legs = Counter()
    lines = []
    for name, kind, coords, *_ in roads:
        points = list(zip(coords[::2], coords[1::2]))
        lines.append(points)
        if kind >= 1:
            for a, b in zip(points, points[1:]):
                legs.update((a, b))

    lengths = defaultdict(Counter)
    slots = defaultdict(Counter)
    for i, (name, kind, *_) in enumerate(roads):
        direction, lanes = rules[i][:2]
        if not name or kind < 2 or lanes < (2 if direction else 3):
            continue
        count = through(i, rules[i])
        line = lines[i]
        # Count available stream positions on an empty link. Junction clearance
        # applies at both ends. Carry spacing across intermediate shape points.
        at, free = 0, 0
        for a, b in zip(line, line[1:]):
            distance = math.dist(a, b)
            if distance >= 1:
                lengths[name][lanes, direction, count] += distance
                free = max(free, at + (14 if legs[a] >= 3 else 0))
                end = at + distance - (14 if legs[b] >= 3 else 0)
                while free <= end:
                    for sign in (1, -1):
                        if direction != -sign:
                            slots[name][sign] += count
                    free += 28
            at += distance
    return lengths, slots


def main():
    rules = profiles()
    print("Road profiles (direction, lanes)", Counter(tuple(r[:2]) for r in rules))
    print("Effective through lanes per direction",
          Counter(through(i, row) for i, row in enumerate(rules)))
    routes = ROOT / "Assets/StreamingAssets/Amherst/routes.bin"
    if not routes.exists():
        raise SystemExit("Missing routes.bin. Names, lengths and spawn spacing need its road points.")
    lengths, slots = survey(json.loads(routes.read_bytes())["roads"], rules)
    print("Mapped centerline meters, including separate carriageways.")
    print("Slots by polyline order (+/-), before pool, player, visibility and traffic limits.")
    for name in sorted(lengths, key=lambda n: -sum(lengths[n].values()))[:10]:
        mix = ", ".join(f"{n}L dir{d:+} ({k} through/side) {m:.0f}m"
                        for (n, d, k), m in sorted(lengths[name].items()))
        print(f"{name}: {sum(lengths[name].values()):.0f}m | {mix} | +{slots[name][1]} / -{slots[name][-1]}")


if __name__ == "__main__":
    main()
