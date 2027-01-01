"""Tangent normals for the two printed faceplates in the shop atlas.

Coordinates start at the lower left, like farm.sample and town.png. The
heights are inferred finishes in millimetres, not extra collision geometry.
"""
import numpy as np


def card_rules():
    """Share the exact two-pixel paint strokes with the colour atlas."""
    for n in (11, 16):
        for x in (n, 511 - n):
            yield np.s_[n:200-n, x:x+2]
        for y in (n, 199 - n):
            yield np.s_[y:y+2, n:512-n]


def shop_normal():
    normal = np.full((512, 1024, 3), [128, 128, 252], dtype=np.uint8)

    def stamp(y, height, width_mm, height_mm):
        # Each faceplate samples two texels inside either side, one at each
        # end. Convert height differences to slopes at the mesh's true scale.
        h, w = height.shape
        dy, dx = np.gradient(height, height_mm / (h - 2), width_mm / (w - 4))
        length = np.sqrt(1 + dx*dx + dy*dy)
        vectors = np.stack((-dx, -dy, np.ones_like(dx)), axis=-1)
        edge = (dx != 0) | (dy != 0)
        normal[y:y+h, :w][edge] = np.rint(127.5 * (1 + vectors[edge] / length[edge, None]))

    # Two raised rules on the closed card. Keep the lettering flat.
    card = np.zeros((200, 512))
    for stroke in card_rules():
        card[stroke] = .16
    stamp(0, card, 349, 136)

    # A rounded edge on the printed hours strip, clear of its type. The
    # changing schedule below it is a separate material at runtime.
    y, x = np.indices((70, 320))
    dx = np.maximum(np.abs(x - 159.5) - 145, 0)
    dy = np.maximum(np.abs(y - 34.5) - 24, 0)
    sheet = np.clip(5 - np.hypot(dx, dy), 0, 1) * .22
    stamp(250, sheet, 140, 35)
    return normal
