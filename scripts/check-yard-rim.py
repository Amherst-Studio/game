"""Check autumn litter probe bindings and replay downtown walk-edge samples."""
from pathlib import Path
import re


def check():
    sources = Path(__file__).resolve().parents[1] / "Assets" / "Amherst"
    source = (sources / "YardCover.cs").read_text()
    compact = re.sub(r"\s+", "", re.sub(r"//[^\n]*", "", source))
    rim = compact.split("boolRimPaved(Vector2offset){", 1)
    assert len(rim) == 2, "A world-space walk test and its page lookup need the same offset"
    body = rim[1].split("if(rim.sqrMagnitude", 1)[0]
    required = (
        "varsample=p+offset;", "varuv=sample-origin;", "varowner=tile;",
        "if(uv.x<0||uv.y<0||uv.x>=WorldData.Size||uv.y>=WorldData.Size){",
        "owner=Tile(sample)??tile;", "uv=sample-WorldData.Origin(owner.cell);",
        "returnYardPaved(owner,sample,uv,0,road);",
    )
    pos = 0
    for part in required:
        assert part in body[pos:], f"Check rim sample and tile binding at {part}"
        pos = body.index(part, pos) + len(part)
    probes = re.findall(r"if\(!RimPaved\(newVector2\(([^,]+),([^)]+)\)\)\)rim\.([xy])([+-])=1;", body)
    steps = {}
    for x, y, axis, sign in probes:
        offset = (float(x.rstrip("f")), float(y.rstrip("f")))
        steps[offset] = ("xy".index(axis), 1 if sign == "+" else -1)
    directions = ((.3, 0), (-.3, 0), (0, .3), (0, -.3))
    assert len(probes) == 4 and set(steps) == set(directions)

    # East, west, south and north, in map metres. Samples from groundedge,
    # walks and the raised walk triangles in the packed downtown terrain.
    # Each centre is on a walk. Reusing its world position hides the opening.
    examples = (
        ((-563.811, 1430.515), (0, 0, 0, 0), (0, 1, 1, 1), (1, 0)),
        ((-446.144, 1340.771), (0, 0, 0, 1), (1, 0, 1, 0), (-1, 0)),
        ((-381.878, 1392.869), (0, 0, 0, 0), (1, 1, 0, 1), (0, 1)),
    )
    for centre, page, walk, expected in examples:
        result = [0, 0]
        for direction, hard, raised in zip(directions, page, walk):
            if not (hard or raised):
                axis, sign = steps[direction]
                result[axis] += sign
        assert tuple(result) == expected, centre

    size = int(re.search(r"const int Size\s*=\s*(\d+)", (sources / "WorldData.cs").read_text())[1])
    # Both sides of a tile seam, including negative coordinates. While a
    # neighbour loads, one padded sample on each edge covers the same point.
    for seam in (-3 * size, 10 * size):
        for step in (steps[direction][1] * .3 for direction in directions):
            centre = seam - step / 2
            sample = centre + step
            home = int(centre // size)
            neighbour = int(sample // size)
            assert abs(home - neighbour) == 1
            for owner in (home, neighbour):
                index = int((sample - owner * size) * 2 // 1) + 1
                assert 0 <= index < size * 2 + 2
                assert owner * size * 2 + index - 1 == int(sample * 2 // 1)
    print("Yard rim bindings, downtown walk edges and both sides of tile seams passed")


if __name__ == "__main__":
    check()
