"""Verify the shipped sign normals with Python, NumPy and Pillow."""
from pathlib import Path
import sys

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets/Resources/Props32Town"
sys.path.insert(0, str(ROOT / "tools/props32/town"))
from shop_relief import shop_normal


def atlas(layer):
    with Image.open(ASSETS / f"Shop_{layer}.png") as image:
        return np.array(image)[::-1]  # Match the UV origin of the FBX.


def main():
    normal = atlas("Normal")
    base = atlas("Base")
    assert normal.shape == base.shape == (512, 1024, 3)
    np.testing.assert_array_equal(normal, shop_normal())
    meta = (ASSETS / "Shop_Normal.png.meta").read_text()
    assert all(value in meta for value in ("textureType: 1", "flipGreenChannel: 0", "sRGBTexture: 0"))

    # UV rectangles after farm.sample's gutters. No relief on the neon sign,
    # cap samples, number tiles or the separate time display.
    changed = np.any(normal != [128, 128, 252], axis=2)
    allowed = np.zeros_like(changed)
    allowed[1:199, 2:510] = True
    allowed[251:319, 2:318] = True
    assert not changed[~allowed].any()
    assert not atlas("Glow")[changed].any()
    length = np.linalg.norm(normal[changed] / 127.5 - 1, axis=1)
    assert np.max(np.abs(length - 1)) < .008

    # Reconstruct the height steps from the actual painted rules. A raised
    # stroke leans towards negative U/V on entry and positive U/V on exit.
    card = base[:200, :512]
    y, x = np.indices(card.shape[:2])
    margin = (x < 19) | (x >= 494) | (y < 19) | (y >= 182)
    paint = margin & np.all(card == [134, 44, 39], axis=2)
    assert np.flatnonzero(paint[100]).tolist() == [11, 12, 16, 17, 495, 496, 500, 501]
    dy, dx = np.gradient(paint.astype(float))
    for k, slope in enumerate((dx, dy)):
        direction = np.sign(normal[:200, :512, k].astype(int) - 128)
        np.testing.assert_array_equal(direction, -np.sign(slope))

    hours = normal[250:320, :320]
    ink = base[250:320, :320, 0] > 40
    assert ink.any() and not changed[250:320, :320][ink].any()
    assert hours[35, :16, 0].min() < 128 < hours[35, -16:, 0].max()
    assert hours[:10, 160, 1].min() < 128 < hours[-10:, 160, 1].max()
    print(f"OK: {changed[:200].sum()} card and {changed[250:].sum()} hours texels, no spill")


if __name__ == "__main__":
    main()
