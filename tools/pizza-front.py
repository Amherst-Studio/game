"""Convert workspace #417 into the two unindexed RGB streams used by downtown.
Run with Python + numpy and the path to town/geo/out/landmarks/toa-9591.npz.
"""
from pathlib import Path
import hashlib
import struct
import sys

import numpy as np


def model(source, level):
    p = source["pos"+level].astype(float).reshape(-1, 3, 3)
    colors = source["colors"+level][source["color"+level]].reshape(-1, 3)
    assert (colors == colors[:, :1]).all()
    # Use station along the surveyed shopfront and depth from its face.
    origin = np.array([-7.16, 2.0])
    axis = np.array([.10, -4.33])
    length = np.linalg.norm(axis)
    tangent = axis / length
    u = (p[:, :, :2] - origin) @ tangent
    depth = (p[:, :, :2] - origin) @ [-tangent[1], tangent[0]]
    station = u * (3.93 / length)
    # A mirrored shop bay keeps the working north door, its recessed
    # handles and the display to its south. The lettering must read normally.
    end = 700 if level == "0" else 298
    bay = slice(30, end)
    assert p[bay, :, 2].max() < 2.921 and p[end, :, 2].min() > 4
    letters = np.zeros(len(p), bool)
    letters[bay] = colors[bay, 0] == "#efe9d8"
    assert letters.sum() == (402 if level == "0" else 0)
    rev = length - u[bay]
    edge = .30 * 3.93 / length
    # Door jambs remain 1.05 m apart. Extend the narrow north panel.
    station[bay] = np.interp(rev, [.30, .38, 1.43, length-.30],
                             [edge, .910, 1.960, 3.93-edge])
    station[letters] = (1.960 + 3.93-edge) - station[letters]
    # The existing party wall follows z = 1534.1 - .016*(x+389.7).
    # Keep its footprint, the room, collision and the exit point untouched.
    x = -387.149 - .023*(station-1.435) + depth
    z = 1530 + station - .022*depth
    pos = np.stack([x, p[:, :, 2] + 1.245167, z], axis=2).astype("<f4")
    flip = np.zeros(len(p), bool)
    flip[bay] = True
    flip[letters] = False
    pos[flip] = pos[flip, ::-1]
    assert np.min(1534.1 - .016*(pos[:, :, 0]+389.7) - pos[:, :, 2]) > .05
    assert pos[:, :, 2].min() > 1529.25 and np.isfinite(pos).all()
    # Surface decoder expects linear RGB. Quantize only once in the player.
    palette = {c: np.frombuffer(bytes.fromhex(c[1:]), "u1") for c in np.unique(colors)}
    rgb = np.array([palette[c] for c in colors[:, 0]]) / 255
    linear = np.where(rgb <= .04045, rgb/12.92, ((rgb+.055)/1.055)**2.4)
    tint = np.repeat(linear[:, None, :], 3, 1).astype("<f4")
    return pos.tobytes() + tint.tobytes()


if __name__ == "__main__":
    path = Path(sys.argv[1])
    if hashlib.sha256(path.read_bytes()).hexdigest() != "2742eccfde2b208aa97989581512650bc99aa663f1487b20aadd1bdb344b34f6":
        raise ValueError("Recheck the surveyed walls, shop bay ranges and window lettering")
    with np.load(path, allow_pickle=False) as source:
        parts = [model(source, k) for k in "01"]
    target = Path(__file__).resolve().parents[1]/"Assets/StreamingAssets/Amherst/pizza-front.bin"
    target.write_bytes(struct.pack("<4sII", b"PZA1", *map(len, parts)) + b"".join(parts))
