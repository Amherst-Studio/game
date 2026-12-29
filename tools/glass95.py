"""Offline pane test. The log has no ragdoll poses, so isolate relative motion."""

import json
import math
from pathlib import Path
import struct
import subprocess


def hatch_glass():
    path = "Assets/StreamingAssets/Cars18/fleet.bytes"
    data = (Path(path).read_bytes() if Path(path).exists() else
            subprocess.check_output(["git", "show", "HEAD:" + path]))
    magic, length = struct.unpack_from("<4sI", data)
    assert magic == b"C18G"
    offset = 8 + length
    bodies = json.loads(data[8:offset])["bodies"]
    hatch = next(i for i, b in enumerate(bodies) if b["name"] == "hatchback")
    # Three levels with shell, windows and wheel at each level.
    for _ in range(hatch * 9 + 2):
        n, paint, trim, *box = struct.unpack_from("<3I6f", data, offset)
        start = offset + 36
        offset = start + n * 14 + (paint + trim) * 2
    vertices = [tuple(box[i] + v * box[i + 3] / 65535 for i, v in enumerate(xyz))
                for xyz in struct.iter_unpack("<3H8x", data[start:start + n * 14])]
    for tri in struct.iter_unpack("<3H", data[start + n * 14:offset]):
        yield [vertices[j] for j in tri]


def pane():
    hits = {}
    for a, b, c in hatch_glass():
        ux, uy, uz = (b[i] - a[i] for i in range(3))
        vx, vy, vz = (c[i] - a[i] for i in range(3))
        nx, ny, nz = uy*vz-uz*vy, uz*vx-ux*vz, ux*vy-uy*vx
        if not nz or ny/nz <= 0 or min(abs(nz), abs(ny)) < .2*math.hypot(nx, ny, nz):
            continue
        if a[2]+b[2]+c[2] < .3:
            continue
        for row in range(25):
            for col in range(-12, 13):
                x, y = col*.05, .92+row*.02
                u = ((x-a[0])*vy - (y-a[1])*vx) / nz
                v = ((y-a[1])*ux - (x-a[0])*uy) / nz
                z = a[2]+u*uz+v*vz
                if min(u, v, 1-u-v) >= 0 and .1 <= z <= 1.5:
                    hits[row, col] = x, y, z
    return hits


def replay(points, hz, y, half, radius, sweep, distance=11):
    # Rag10Size uses boxes, spheres and capsules. Travel is parallel to Z.
    first = None
    for step in range(1, round(.8*hz)+1):
        end = distance - 36*step/hz
        start = end + 36/hz if sweep else end
        for x, height, z in points:
            dx = max(0, abs(x)-half[0])
            dy = max(0, abs(height-y)-half[1])
            dz = max(0, end-z-half[2], z-start-half[2])
            if math.hypot(dx, dy, dz) <= radius + (0 if sweep else .03):
                first = first or step/hz
    return first


if __name__ == "__main__":
    grid = pane()
    print("hatch samples", len(grid), "center", grid[8, 0])
    for hz in (100, 60):
        for name, y, half, radius in [
            ("hips", 1.0, (.145, .085, .09), 0),
            ("head", 1.16, (0, 0, 0), .1),
            ("arm", 1.08, (0, .16, 0), .04),
            ("upper edge", 1.32, (0, 0, 0), .04),
            ("above", 1.65, (0, 0, 0), .1),
        ]:
            args = (grid.values(), hz, y, half, radius)
            discrete, swept = (replay(*args, flag) for flag in (False, True))
            print(hz, name, "discrete", discrete, "swept", swept)
            assert (swept is None) == (name == "above")
        # A single sampled point can go through a narrow limb in one step.
        arm = ([grid[8, 0]], hz, 1.08, (0, .16, 0), .04)
        assert not replay(*arm, False, 11.2)
        assert replay(*arm, True, 11.2)
