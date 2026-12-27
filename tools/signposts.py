#!/usr/bin/env python3
"""Put the sign posts of RoadRules.json behind the surveyed curb.

  python3 tools/signposts.py path/to/groundedge.bin [--write]

The posts were placed before the streets had surveyed ground. A post that stands on surveyed asphalt
(channel R of the ground pages, see Groundwork.cs) moves to the nearest spot half a metre off it.
Without --write it only counts.
"""
import json, math, struct, sys, zlib
from pathlib import Path

RULES = Path(__file__).resolve().parent.parent / "Assets/Resources/RoadRules.json"
SIZE, SIDE = 144, 290
CLEAR = -.5                                          # metres: this far off the asphalt
REACH = {"signs": 14, "marker": 5, "oneWay": 5}      # a speed limit or an arrow must stay on its side of the street


def main():
    with open(sys.argv[1], "rb") as file:
        data = file.read()
    magic, count = struct.unpack_from("<Ii", data)
    if magic != 0x314B5747:
        sys.exit("expected a GWK1 ground file")
    index = {}
    for i in range(count):
        x, y, pos, size = struct.unpack_from("<hhii", data, 8 + 12 * i)
        index[x, y] = pos, size
    pages = {}

    def asphalt(x, z):
        """Metres inside the asphalt, negative outside; None where the survey has nothing to say."""
        cell = math.floor(x / SIZE), math.floor(z / SIZE)
        if cell not in index:
            return None
        if cell not in pages:
            pos, size = index[cell]
            pages[cell] = zlib.decompress(data[pos:pos + size], -15)
        k = 4 * ((1 + math.floor((z - cell[1] * SIZE) * 2)) * SIDE + 1 + math.floor((x - cell[0] * SIZE) * 2))
        page = pages[cell]
        return (page[k] - 128) / 60 if page[k + 3] >= 128 else None

    text = RULES.read_text()
    rules = json.loads(text)
    if json.dumps(rules, separators=(",", ":"), ensure_ascii=False) != text:
        sys.exit("RoadRules.json is not written the way this tool writes it")
    for name, reach in REACH.items():
        moved, stuck = [], 0
        for row in rules[name]:
            here = asphalt(row[0], row[1])
            if here is None or here <= -.2:
                continue
            for ring in range(1, reach * 4 + 1):
                spots = []
                for turn in range(48):
                    a = turn * math.pi / 24
                    x, z = row[0] + ring * .25 * math.cos(a), row[1] + ring * .25 * math.sin(a)
                    there = asphalt(x, z)
                    if there is not None and there <= CLEAR:
                        spots.append((there, x, z))
                if spots:
                    _, x, z = min(spots)
                    row[0], row[1] = round(x, 4), round(z, 4)
                    moved.append(ring * .25)
                    break
            else:
                stuck += 1
        moved.sort()
        print(f"{name}: {len(rules[name])} posts, {len(moved)} moved"
              + (f", half of them under {moved[len(moved) // 2]:.1f} m, the farthest {moved[-1]:.1f} m" if moved else "")
              + f", {stuck} left on asphalt")
    if "--write" in sys.argv:
        RULES.write_text(json.dumps(rules, separators=(",", ":"), ensure_ascii=False))


main()
