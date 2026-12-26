#!/usr/bin/env python3
"""Makes the two files behind the decals of Assets/Amherst/Marks18.cs (workspace issue 117).

    python3 tools/marks18.py <workspace>/town/downtown/out/downtown.json <workspace>/town/map/downtown.npz

Assets/Resources/Marks18/Marks18.png          one sheet with every mark, drawn here from nothing
Assets/StreamingAssets/Amherst/marks18.bin    where each mark is on the sheet, and where the marks of downtown lie

The marks of downtown (stains, patches, sealed cracks, drains, manholes) are invented by the generator of workspace
issue 47, not surveyed. Only those on a street or other asphalt are taken; the rest of that file is left to issue 47.
Needs numpy and Pillow. The same input gives the same files.
"""
import json, math, re, struct, sys
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SHEET, PAD = (2048, 1024), 8
rng = np.random.default_rng(1817)


def noise(h, w, cell, octaves=3):
    """Smooth noise from 0 to 1; cell is the size of its largest lumps in pixels."""
    out, total = np.zeros((h, w)), 0
    for o in range(octaves):
        c = max(1, cell / 2 ** o)
        small = rng.random((int(h / c) + 3, int(w / c) + 3)).astype(np.float32)
        big = Image.fromarray(small).resize((int(small.shape[1] * c), int(small.shape[0] * c)), Image.BICUBIC)
        out += np.asarray(big)[:h, :w] * .5 ** o
        total += .5 ** o
    return np.clip(out / total, 0, 1)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def grid(h, w, metres_h, metres_w):
    """Metres from the middle: r to the right, u along the mark (upwards on the sheet)."""
    r = ((np.arange(w) + .5) / w - .5) * metres_w
    u = (.5 - (np.arange(h) + .5) / h) * metres_h
    return np.meshgrid(r, u)


def rgba(colour, alpha, lit=1.0):
    h, w = alpha.shape
    out = np.zeros((h, w, 4))
    out[..., :3] = np.clip(np.asarray(colour, float) * np.asarray(lit)[..., None] if np.ndim(lit) else np.asarray(colour, float) * lit, 0, 255)
    out[..., 3] = np.clip(alpha, 0, 1) * 255
    return out


def blob(h, w, ragged):
    """1 in the middle of an irregular patch, 0 well before the edge of the tile."""
    r, u = grid(h, w, 2, 2)
    turn = np.arctan2(u, r)
    edge = np.ones_like(r) * .74
    for k in range(2, 8):
        edge += ragged * rng.normal() / k * np.cos(k * turn + rng.random() * 6.28) * smooth(0, .6, np.hypot(r, u))
    return np.clip(edge, .3, .9) - np.hypot(r, u) + (noise(h, w, max(h, w) / 6) - .5) * .28


def stain(h, w, colour, strength, core):
    d = blob(h, w, .16)
    far = 1 - smooth(.8, .99, np.maximum(*[abs(g) for g in grid(h, w, 2, 2)]))
    a = smooth(-.05, .3, d) * (1 - core) + smooth(.15, .6, d) * core
    a = a * (.75 + .5 * noise(h, w, 18)) * strength
    drops = np.zeros((h, w))
    r, u = grid(h, w, 2, 2)
    for _ in range(7):
        at, size = rng.uniform(-.75, .75, 2), rng.uniform(.03, .09)
        drops = np.maximum(drops, 1 - smooth(size * .5, size, np.hypot(r - at[0], u - at[1])))
    return rgba(colour, np.maximum(a, drops * strength * .8) * far)


def worn(shape, wear, cell=34):
    """Paint rubbed off by tyres: thinner in places, chipped through to the stones in others."""
    h, w = shape.shape
    n, fine = noise(h, w, cell, 4), rng.random((h, w))
    left = 1 - wear * smooth(.45, .75, n) - .35 * wear * (fine > .75)
    return shape * np.clip(left, 0, 1)


def patch(h, w, colour, strength, seam):
    r, u = grid(h, w, 1, 1)
    d = np.minimum(.5 - abs(r), .5 - abs(u)) - .014 - .012 * noise(h, w, 30)
    a = smooth(0, .012, d) * strength
    tar = smooth(0, .012, d) * (1 - smooth(.02, .045, d))
    stones = .86 + .2 * noise(h, w, 40) + .16 * (rng.random((h, w)) - .5)
    out = rgba(colour, np.maximum(a, tar * seam), stones * (1 - .35 * tar * (seam > .5)))
    return out


def old(h, w):
    d = blob(h, w, .1)
    far = 1 - smooth(.85, .99, np.maximum(*[abs(g) for g in grid(h, w, 2, 2)]))
    return rgba((118, 115, 110), smooth(0, .25, d) * (.28 + .3 * noise(h, w, 24)) * far, .9 + .2 * rng.random((h, w)))


def crack(h, w):
    """Black filler, .25 m wide tile. It starts and ends in the middle, so that pieces join."""
    t = (np.arange(h) + .5) / h
    ends = np.sin(np.pi * t) ** .5
    walk = np.cumsum(rng.normal(size=h)) / math.sqrt(h)
    walk = np.convolve(np.pad(walk, 12, mode='edge'), np.ones(25) / 25, 'valid')
    walk = (walk - np.interp(t, [0, 1], [walk[0], walk[-1]])) * .06 * ends
    r = ((np.arange(w) + .5) / w - .5) * .25
    width = .010 + .012 * noise(h, 1, 30)
    gone = smooth(.74, .82, noise(h, 1, 40, 2))
    a = (1 - smooth(-.004, .007, abs(r[None, :] - walk[:, None]) - width)) * (1 - gone)
    return rgba((44, 44, 46), a * .94)


def drain(h, w):
    r, u = grid(h, w, .74, .74)
    d = .37 - np.maximum(abs(r), abs(u))
    a = smooth(.004, .010, d)
    inside = d > .055
    slot = inside & (abs(((r + .035) % .07) - .035) < .019) & (abs(abs(u) - .15) < .125)
    lit = np.where(slot, .16, 1.0) * np.where((d > .045) & (d < .055), .4, 1) * (.85 + .3 * noise(h, w, 14))
    return rgba((84, 78, 72), a, lit)


def manhole(h, w):
    r, u = grid(h, w, .84, .84)
    d = .41 - np.hypot(r, u)
    a = smooth(0, .006, d)
    groove = (d > .05) & (d < .062)
    stud = (d > .085) & (((r + u) % .06) < .034) & (((r - u) % .06) < .034)
    pick = np.minimum(np.hypot(r - .24, u), np.hypot(r + .24, u)) < .018
    lit = np.where(stud, 1.12, .84) * np.where(groove | pick, .25, 1) * (.88 + .24 * noise(h, w, 16))
    return rgba((86, 82, 77), a, lit)


def stroke(r, u, a, b, width):
    a, b = np.asarray(a, float), np.asarray(b, float)
    ab = b - a
    t = np.clip(((r - a[0]) * ab[0] + (u - a[1]) * ab[1]) / (ab @ ab), 0, 1)
    d = np.hypot(r - a[0] - t * ab[0], u - a[1] - t * ab[1])
    return 1 - smooth(width / 2 - .004, width / 2 + .004, d)


WHITE = (196, 194, 186)


def arrow(h, w):
    # The same shape as the mesh in Lots10.cs, 2.4 m long and .7 m wide.
    r, u = grid(h, w, 2.4, .7)
    shaft = smooth(0, .01, .09 - abs(r)) * (u < .36) * smooth(0, .02, u + 1.19)
    tip = np.clip((1.2 - u) / (1.2 - .288), 0, 1) * .345
    head = smooth(0, .01, tip - abs(r)) * (u > .288)
    return rgba(WHITE, worn(np.maximum(shaft, head), .55), .94 + .1 * noise(h, w, 20))


def bar(h, w):
    r, u = grid(h, w, 2.7, .35)
    shape = smooth(0, .012, .168 - abs(r) - .008 * noise(h, w, 9)) * smooth(0, .02, 1.34 - abs(u))
    return rgba(WHITE, worn(shape, .6), .94 + .1 * noise(h, w, 20))


def access(h, w):
    # Strokes of the wheelchair mark as in Lots10.cs: first number along the mark, second to its right.
    r, u = grid(h, w, 1.2, 1.2)
    ground = smooth(0, .012, .594 - np.maximum(abs(r), abs(u)))
    mark = np.zeros((h, w))
    for a, b, wide in (((-.06, -.38), (-.06, -.24), .14), ((-.06, -.2), (-.02, .08), .09), ((-.04, .08), (.22, .08), .09),
                       ((.2, .06), (.34, .34), .09)):
        mark = np.maximum(mark, stroke(r, u, a[::-1], b[::-1], wide))
    for i in range(2, 9):
        p = [(.1 + math.sin(k * .7) * .27, -.04 + math.cos(k * .7) * .27) for k in (i, i + 1)]
        mark = np.maximum(mark, stroke(r, u, p[0], p[1], .06))
    out = rgba((34, 72, 150), worn(ground, .4), .95 + .1 * noise(h, w, 20))
    out[..., :3] += (np.asarray(WHITE) - out[..., :3]) * mark[..., None]
    return out


def tread(h, w, colour, grooves):
    """A tyre's track. Nothing changes much along it, so any length can be stretched over the tile."""
    u = (np.arange(w) + .5) / w
    edge = smooth(0, .16, np.minimum(u, 1 - u) - .03)
    groove = 1 - grooves * smooth(.55, .9, np.cos(u * 25.13))
    streak = .78 + .3 * noise(1, w, 5, 2)[0]
    a = (edge * groove * streak)[None, :] * (.86 + .22 * noise(h, w, 22))
    return rgba(colour, a * .95)


def grey(value):
    """The swatch 'value' (0 to 31) of the pavement colours, as the two meshes had it."""
    return np.array([value, value, value - 1]) / 31 * 255


def surveyed(faces, h, w):
    """Triangles with a grey each, in map metres, drawn on a tile that just fits them. Returns the tile and its place."""
    points = np.concatenate([f for f, _ in faces])
    mid = points.mean(0)
    _, axes = np.linalg.eigh(np.cov((points - mid).T))
    along = axes[:, 1]
    right = np.array([-along[1], along[0]])   # y grows south, so this is to the right seen from above
    q = np.stack([(points - mid) @ right, (points - mid) @ along], 1)
    lo, hi = q.min(0) - .03, q.max(0) + .03
    centre = mid + right * (lo[0] + hi[0]) / 2 + along * (lo[1] + hi[1]) / 2
    size = hi - lo
    fine = 3
    r, u = grid(h * fine, w * fine, size[1], size[0])
    cover, light = np.zeros(r.shape), np.zeros(r.shape + (3,))
    for f, value in faces:
        t = np.stack([(f - centre) @ right, (f - centre) @ along], 1)
        side = [(t[(i + 1) % 3, 0] - t[i, 0]) * (u - t[i, 1]) - (t[(i + 1) % 3, 1] - t[i, 1]) * (r - t[i, 0]) for i in range(3)]
        inside = np.all([s >= -1e-6 for s in side], 0) | np.all([s <= 1e-6 for s in side], 0)
        cover[inside] = 1
        light[inside] = grey(value)
    shrink = lambda x: x.reshape((h, fine, w, fine) + x.shape[2:]).mean((1, 3))
    a = shrink(cover)
    colour = shrink(light) / np.maximum(a, 1e-3)[..., None]
    out = np.zeros((h, w, 4))
    out[..., :3] = colour
    out[..., 3] = worn(a, .35) * 255
    return out, (centre[0], centre[1], math.atan2(along[1], along[0]), size[0], size[1])


def numbers(text):
    return np.array([float(x) for x in re.findall(r'-?\d+(?:\.\d+)?(?=f)', text)])


def from_code():
    """The surveyed points of the two school meshes, read from the C# files that still draw them."""
    arrows = []
    text = (ROOT / 'Assets/Amherst/MiddleArrows.cs').read_text()
    for value, points, order in re.findall(r'Place\((\d+),new float\[\]\{(.*?)\},new int\[\]\{(.*?)\}\)', text, re.S):
        p = numbers(points).reshape(-1, 2)
        t = np.array([int(x) for x in re.findall(r'\d+', order)]).reshape(-1, 3)
        arrows.append([(p[i], int(value)) for i in t])
    bands = [[], []]
    text = (ROOT / 'Assets/Amherst/SchoolBand.cs').read_text()
    for value, points in re.findall(r'Patch\((\d+), (.*?)\);', text):
        p = numbers(points).reshape(-1, 2)
        for j in range(2, len(p)):
            bands[int(p[0, 0] > 290.8)].append((p[[0, j - 1, j]], int(value)))
    assert len(arrows) == 3 and sum(map(len, arrows)) == 76 and sum(map(len, bands)) == 82
    return arrows, bands


# --------------------------------------------------------------------------------------------- the sheet
# Order matters: Marks18.cs names the tiles by it. Layer: 0 patches, 1 stains and cracks, 2 paint and covers, 3 tyres.
tiles, marks = [], []          # (picture, metres it is seen from, layer), (tile, x, y, angle, width, length)


def tile(picture, far, layer):
    tiles.append((picture, far, layer))
    return len(tiles) - 1


OIL = [tile(stain(128, 128, (30, 28, 27), .82, .6), 70, 1) for _ in range(8)]
GREASE = [tile(stain(224, 128, (46, 41, 36), .62, .35), 70, 1) for _ in range(2)]
RUST = [tile(stain(224, 128, (104, 66, 42), .45, .25), 70, 1) for _ in range(2)]
PATCH = [tile(patch(224, 224, (72, 72, 74), .74, .9), 95, 0) for _ in range(4)]
NEW = [tile(patch(224, 224, (50, 50, 53), .86, .9), 95, 0) for _ in range(2)]
OLD = [tile(old(224, 224), 95, 0) for _ in range(2)]
CRACK = [tile(crack(480, 32), 55, 1) for _ in range(6)]
DRAIN, MANHOLE = tile(drain(224, 224), 95, 2), tile(manhole(224, 224), 95, 2)
ARROW = [tile(arrow(384, 112), 150, 2) for _ in range(2)]
BAR = [tile(bar(432, 56), 150, 2) for _ in range(2)]
ACCESS = tile(access(224, 224), 150, 2)
arrows, bands = from_code()
for faces in arrows:
    picture, place = surveyed(faces, 320, 160)
    marks.append((tile(picture, 150, 2),) + place)
for faces, height in zip(bands, (480, 176)):
    picture, place = surveyed(faces, height, 56)
    marks.append((tile(picture, 150, 2),) + place)
for colour, grooves in (((30, 29, 31), .45), ((82, 57, 35), .15), ((128, 112, 91), .15)):
    tile(tread(224, 64, colour, grooves), 120, 3)


def sheet():
    W, H = SHEET
    order = sorted(range(len(tiles)), key=lambda i: (-tiles[i][0].shape[0], -tiles[i][0].shape[1]))
    shelves, place = [], {}
    for i in order:
        h, w = (s + 2 * PAD for s in tiles[i][0].shape[:2])
        for s in shelves:
            # Low tiles also stand on each other on a shelf that is high enough.
            spot = next((c for c in s['columns'] if c[1] >= w and s['h'] - c[2] >= h), None)
            if spot:
                place[i] = (spot[0], s['y'] + spot[2])
                spot[2] += h
                break
            if s['x'] + w <= W and s['h'] >= h:
                place[i] = (s['x'], s['y'])
                s['columns'].append([s['x'], w, h])
                s['x'] += w
                break
        else:
            y = sum(s['h'] for s in shelves)
            assert y + h <= H, 'the sheet is full'
            shelves.append({'y': y, 'h': h, 'x': w, 'columns': [[0, w, h]]})
            place[i] = (0, y)
    big, where = np.zeros((H, W, 4)), {}
    for i, (x, y) in place.items():
        p = np.pad(tiles[i][0], ((PAD, PAD), (PAD, PAD), (0, 0)), mode='edge')
        if tiles[i][2] != 3:                      # tyre tracks run off the tile lengthways, the rest ends inside it
            p[:PAD, :, 3] = p[-PAD:, :, 3] = 0
        p[:, :PAD, 3] = p[:, -PAD:, 3] = 0
        big[y:y + p.shape[0], x:x + p.shape[1]] = p
        h, w = tiles[i][0].shape[:2]
        where[i] = (w / W, h / H, (x + PAD) / W, 1 - (y + PAD + h) / H)
    # Clear pixels take the colour of their neighbours, so small mip levels get no dark or white rims.
    colour, weight = big[..., :3] * big[..., 3:], big[..., 3].copy()
    fill, sum_ = colour.copy(), weight.copy()
    for step in (1, 2, 4, 8, 16, 32, 64):
        for axis in (0, 1):
            fill = fill + np.roll(fill, step, axis) + np.roll(fill, -step, axis)
            sum_ = sum_ + np.roll(sum_, step, axis) + np.roll(sum_, -step, axis)
        empty = weight <= 0
        big[empty, :3] = np.where(sum_[empty, None] > 0, fill[empty] / np.maximum(sum_[empty, None], 1e-9), big[empty, :3])
        weight = np.where(empty & (sum_ > 0), 1, weight)
        scale = max(sum_.max(), 1)
        fill, sum_ = fill / scale, sum_ / scale
    return Image.fromarray(np.clip(big + .5, 0, 255).astype(np.uint8), 'RGBA'), where


# --------------------------------------------------------------------------------------------- downtown
def box(p):
    """Middle, angle, width and length of the smallest upright box round an outline, along its main axis."""
    mid = p.mean(0)
    if len(p) == 4:
        along = p[1] - p[0] if np.hypot(*(p[1] - p[0])) >= np.hypot(*(p[2] - p[1])) else p[2] - p[1]
        along = along / np.hypot(*along)
    else:
        along = np.linalg.eigh(np.cov((p - mid).T))[1][:, 1]
    right = np.array([-along[1], along[0]])
    r, u = (p - mid) @ right, (p - mid) @ along
    mid = mid + right * (r.min() + r.max()) / 2 + along * (u.min() + u.max()) / 2
    return mid[0], mid[1], math.atan2(along[1], along[0]), np.ptp(r), np.ptp(u)


def fewer(p, off):
    """Leaves out the points of a line that are less than 'off' metres beside it (Douglas and Peucker)."""
    if len(p) < 3:
        return p
    d = p[-1] - p[0]
    away = np.abs(d[0] * (p[:, 1] - p[0, 1]) - d[1] * (p[:, 0] - p[0, 0])) / max(np.hypot(*d), 1e-9)
    k = int(away[1:-1].argmax()) + 1
    return np.array([p[0], p[-1]]) if away[k] < off else np.concatenate([fewer(p[:k + 1], off)[:-1], fewer(p[k:], off)])


def lots():
    """3 m squares that hold something of a parking lot of Lots10.cs, which brings its own marks."""
    raw, taken = (ROOT / 'Assets/StreamingAssets/Amherst/lots10.bin').read_bytes(), set()
    at = 8
    for _ in range(struct.unpack_from('<i', raw, 4)[0]):
        cx, cy, n = struct.unpack_from('<hhi', raw, at)
        at += 8
        for _ in range(n):
            _, _, x, y, *_ = struct.unpack_from('<BBHHfff', raw, at)
            at += 18
            taken.add((int((cx * 144 + x / 400) // 3), int((cy * 144 + y / 400) // 3)))
    return taken


def downtown(path, town):
    data, plan = json.loads(Path(path).read_text()), np.load(town, allow_pickle=False)
    kind, x0, y0 = plan['kind'], float(plan['x0']), float(plan['y0'])

    taken = lots()

    def paved(x, y):
        i, j = int((y - y0) / .5), int((x - x0) / .5)
        if any((int(x // 3) + a, int(y // 3) + b) in taken for a in (-1, 0, 1) for b in (-1, 0, 1)):
            return False
        return 0 <= i < kind.shape[0] and 0 <= j < kind.shape[1] and kind[i, j] in (2, 3)

    # A blob fills about three quarters of its tile, so its box is that much larger than its outline.
    kinds = {'stain_oil': (OIL, 1.3), 'stain_grease': (GREASE, 1.3), 'stain_rust': (RUST, 1.3), 'asphalt_patch': (PATCH, 1.04),
             'asphalt_new': (NEW, 1.04), 'asphalt_old': (OLD, 1.3)}
    count = {}

    def add(name, *mark):
        marks.append(mark)
        count[name] = count.get(name, 0) + 1

    for f in data['flats']:
        p = np.array(f['p'], float).reshape(-1, 2)
        if f['m'] in kinds:
            choice, grow = kinds[f['m']]
            x, y, a, w, l = box(p)
            if paved(x, y):
                add(f['m'], choice[int(rng.integers(len(choice)))], x, y, a, w * grow, l * grow)
        elif f['m'] == 'tar_seal':
            p = fewer(p, .16)          # the tile wanders by itself
            for a, b in zip(p[:-1], p[1:]):
                n = max(1, math.ceil(np.hypot(*(b - a)) / 4.5))
                for k in range(n):
                    s, e = a + (b - a) * k / n, a + (b - a) * (k + 1) / n
                    m, d = (s + e) / 2, e - s
                    if np.hypot(*d) > .4 and paved(*m):
                        add('tar_seal', CRACK[int(rng.integers(len(CRACK)))], m[0], m[1], math.atan2(d[1], d[0]), .25, np.hypot(*d))
    for name, x, y, heading, *_ in data['placements']:
        if name in ('drain', 'manhole') and paved(x, y):
            a = math.radians(heading) - math.pi / 2          # compass degrees to an angle in the map, y south
            size = .74 if name == 'drain' else .84
            add(name, DRAIN if name == 'drain' else MANHOLE, x, y, a, size, size)
    return count


if __name__ == '__main__':
    count = downtown(sys.argv[1], sys.argv[2])
    picture, where = sheet()
    out = ROOT / 'Assets/Resources/Marks18/Marks18.png'
    out.parent.mkdir(exist_ok=True)
    picture.save(out, optimize=True)
    raw = bytearray(struct.pack('<Iii', 0x314b524d, len(tiles), len(marks)))      # MRK1
    for i, (_, far, layer) in enumerate(tiles):
        raw += struct.pack('<4ffB', *where[i], far, layer)
    for m in marks:
        raw += struct.pack('<B5f', *m)
    (ROOT / 'Assets/StreamingAssets/Amherst/marks18.bin').write_bytes(raw)
    names = dict(OIL=OIL, GREASE=GREASE, RUST=RUST, PATCH=PATCH, NEW=NEW, OLD=OLD, CRACK=CRACK, DRAIN=DRAIN, MANHOLE=MANHOLE,
                 ARROW=ARROW, BAR=BAR, ACCESS=ACCESS)
    print(len(tiles), 'tiles,', len(marks), 'marks,', len(raw), 'bytes;', count)
    print({k: v if isinstance(v, int) else (v[0], len(v)) for k, v in names.items()}, 'tyres from', len(tiles) - 3)
