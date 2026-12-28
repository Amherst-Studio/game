"""The sporting goods store at the Hampshire Mall: the walk-in room 'dicks' and its street front 'dicks_front'.
Built with the same room builder as the other ten (town/interiors of the workspace repository), then packed with pack.py.

    uv run -q --no-project --with numpy --with shapely --with pillow --with fonttools python tools/rooms19/dicks.py <town/interiors> <work>
    blender -b --factory-startup -P <work>/interiors/render.py -- bake dicks
    uv run -q --no-project --with numpy --with pillow python tools/rooms19/pack.py <work>/interiors <work>/geo --only dicks

The builder and what it needs are copied into <work>, so the workspace is not written to. Everything here is our own
low-cost shapes and letters; no goods carry a brand. Store30.cs holds the places of the weapons (SLOTS below).
"""
import json, math, os, random, shutil, sys
import numpy as np

# The door: middle of bay on wall 21 of the mall's outline (record ma-113698_901191), a plain stretch of the north front.
ORIGIN = (-2797.674, 3705.037)
HEADING = 145.88
X0, X1, Y0, Y1, H = -14.75, 11.25, .25, 18.25, 4.6
MIDDLE = -1.75          # the middle of the wall, in the room's frame


def prepare(source, work):
    src = os.path.abspath(source)
    geo = os.path.join(src, '..', 'geo')
    shutil.rmtree(work, ignore_errors=True)
    shutil.copytree(src, f'{work}/interiors', ignore=shutil.ignore_patterns('out', '__pycache__'))
    for part in ('tex', 'records'):
        shutil.copytree(f'{geo}/{part}', f'{work}/geo/{part}')
    os.makedirs(f'{work}/geo/out/landmarks')
    for name in os.listdir(f'{geo}/out/landmarks'):
        if name.startswith('ma-113698'):
            shutil.copy(f'{geo}/out/landmarks/{name}', f'{work}/geo/out/landmarks/{name}')
    os.makedirs(f'{work}/interiors/out')
    from PIL import Image
    Image.new('RGB', (8, 8), 'white').save(f'{work}/interiors/tex/sign_dicks.png')
    json.dump({'_size': [8, 8]}, open(f'{work}/interiors/tex/sign_dicks.json', 'w'))
    sys.path.insert(0, f'{work}/interiors')


FONT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Resources', 'barlow800.ttf')
_font, _glyphs = None, {}


def glyph(c):
    """One letter of the game's own heavy face: (filled shapes, advance), in units of its cap height."""
    global _font
    if c not in _glyphs:
        from fontTools.pens.basePen import BasePen
        from fontTools.ttLib import TTFont
        from shapely.geometry import Polygon
        from shapely.geometry.polygon import orient
        _font = _font or TTFont(FONT)
        glyphs, name = _font.getGlyphSet(), _font.getBestCmap()[ord(c)]

        class Flat(BasePen):
            rings, ring = [], []

            def _moveTo(self, p):
                self.ring = [p]

            def _lineTo(self, p):
                self.ring.append(p)

            def _curveToOne(self, p1, p2, p3):
                p0 = self._getCurrentPoint()
                for t in (.25, .5, .75, 1):
                    self.ring.append(tuple((1 - t) ** 3 * p0[i] + 3 * (1 - t) ** 2 * t * p1[i] + 3 * (1 - t) * t * t * p2[i]
                                           + t ** 3 * p3[i] for i in (0, 1)))

            def _closePath(self):
                self.rings.append(self.ring)

            _endPath = _closePath

        pen = Flat(glyphs)
        pen.rings = []
        glyphs[name].draw(pen)
        cap = _font['OS/2'].sCapHeight
        shape = Polygon()
        for ring in pen.rings:
            if len(ring) > 2:
                shape = shape.symmetric_difference(Polygon(np.array(ring) / cap).buffer(0))
        parts = [orient(p, 1.0) for p in getattr(shape, 'geoms', [shape]) if not p.is_empty]
        _glyphs[c] = parts, _font['hmtx'][name][0] / cap
    return _glyphs[c]


def letters(m, text, x, z, height, y, color, slot='paint', depth=.03, weight=None):
    """Upright on a wall that faces -Y, the middle of the line at x, the foot at z. Returns the width."""
    from shapely import constrained_delaunay_triangles
    from shapely.geometry.polygon import orient
    track = .06
    wide = (sum(glyph(c)[1] + track for c in text) - track) * height
    u = x - wide / 2
    front = y - depth
    at = lambda p, d: (u + p[0] * height, d, z + p[1] * height)
    for c in text:
        parts, advance = glyph(c)
        for part in parts:
            for t in constrained_delaunay_triangles(part).geoms:
                m.poly([at(p, front) for p in list(orient(t, 1.0).exterior.coords)[:3]], slot, color)
            for ring in [part.exterior, *part.interiors]:
                points = list(ring.coords)
                for a, b in zip(points, points[1:]):
                    m.poly([at(a, y), at(b, y), at(b, front), at(a, front)], slot, color)
        u += (advance + track) * height
    return wide


CLOTH = ['#2f5f8a', '#a8342a', '#d8d2c0', '#2f6a4a', '#23262e', '#c9822a', '#6a3f6e', '#8a8f94', '#1f4a5a', '#b8b04a']


def garment(Mesh, color):
    """A shirt on its hanger, seen edge on along X: the outline of a shirt, a little thick."""
    m = Mesh()
    ring = [(-.2, -.72), (.2, -.72), (.2, -.22), (.3, -.3), (.34, -.2), (.2, -.04), (.07, 0), (-.07, 0), (-.2, -.04),
            (-.34, -.2), (-.3, -.3), (-.2, -.22)]
    m.poly([(-.022, y, z) for y, z in ring][::-1], 'weave', color)
    m.poly([(.022, y, z) for y, z in ring], 'weave', color)
    for (a, b), (c, d) in zip(ring, ring[1:] + ring[:1]):
        m.poly([(-.022, a, b), (-.022, c, d), (.022, c, d), (.022, a, b)], 'weave', color)
    m.tube((0, 0, 0), (0, 0, .08), .006, slot='metal', color='#9a9ea2', n=4)
    return m


def rack(r, Mesh, x, y, length, seed):
    g = random.Random(seed)
    m = Mesh()
    a, b = -length / 2, length / 2
    for u in (a, b):
        m.tube((u, 0, 0), (u, 0, 1.48), .022, slot='chrome', color='#c4c8cc', n=6)
        m.box(u - .03, u + .03, -.32, .32, 0, .035, 'metal', '#5a5e62')
    m.tube((a, 0, 1.48), (b, 0, 1.48), .018, slot='chrome', color='#c4c8cc', n=6)
    base = g.choice(range(len(CLOTH)))
    for i in range(int((length - .16) / .1)):
        m.add(garment(Mesh, CLOTH[(base + i // 4) % len(CLOTH)]), (a + .12 + i * .1, g.uniform(-.015, .015), 1.4), g.uniform(-6, 6))
    r.m.add(m, (x, y, 0))
    r.block(x + a - .05, x + b + .05, y - .36, y + .36, 0, 1.5, 'rack')


def shoe(Mesh, color, sole):
    m = Mesh()
    m.box(-.055, .055, -.14, .14, 0, .028, 'gloss', sole, b=.008)
    m.box(-.052, .052, -.13, .04, .028, .085, 'paint', color, skip='d', b=.02)
    m.box(-.05, .05, .02, .132, .028, .06, 'paint', color, skip='d', b=.018)
    m.box(-.02, .02, -.02, .07, .06, .074, 'paint', '#e8e4da', skip='d')
    return m


def shoe_wall(r, Mesh, wall, u0, bays):
    g = random.Random(5)
    for b in range(bays):
        m = Mesh()
        m.box(-.95, .95, -.04, 0, .1, 2.45, 'paint', '#2f3438', skip='b')
        for k, z in enumerate((.35, .82, 1.29, 1.76, 2.23)):
            m.box(-.92, .92, -.34, -.04, z - .025, z, 'boards', '#b08a5c', skip='b')
            for i in range(5):
                c = g.choice(CLOTH)
                m.add(shoe(Mesh, c, g.choice(['#ece8de', '#2a2c30', '#c9b08a'])), (-.72 + i * .36, -.2, z), g.choice((70, 90, 112)))
        m.box(-.95, .95, -.34, 0, 0, .1, 'paint', '#1f2326', skip='b')
        wall.add(m, u0 + b * 1.96)
        p = wall.at(u0 + b * 1.96, .18)
        r.block(p[0] - .19, p[0] + .19, p[1] - .97, p[1] + .97, 0, 2.45, 'shoes')


def ball(m, x, y, z, rad, color, slot='paint'):
    prof = [(rad * math.sin(a), z - rad * math.cos(a)) for a in np.linspace(0, math.pi, 6)]
    m.lathe(prof, 9, (x, y), slot, color)


def ball_bin(r, Mesh, x, y, color, rad, seed):
    g = random.Random(seed)
    m = Mesh()
    for u in (-.55, .55):
        for v in (-.4, .4):
            m.tube((u, v, 0), (u, v, .85), .014, slot='metal', color='#3a3d41', n=5)
    for z in (.2, .5, .85):
        m.pipe([(-.55, -.4, z), (.55, -.4, z), (.55, .4, z), (-.55, .4, z), (-.55, -.4, z)], .009, 4, 'metal', '#3a3d41')
    m.box(-.55, .55, -.4, .4, .2, .23, 'metal', '#3a3d41')
    for layer in range(3):
        nx, ny = int(1.02 / (2 * rad)), int(.74 / (2 * rad))
        for i in range(nx):
            for j in range(ny):
                if layer == 2 and g.random() < .5:
                    continue
                ball(m, -.5 + rad + i * 2 * rad + g.uniform(-.015, .015), -.37 + rad + j * 2 * rad + g.uniform(-.015, .015),
                     .23 + rad + layer * rad * 1.75, rad * .96, color)
    r.m.add(m, (x, y, 0))
    r.block(x - .57, x + .57, y - .42, y + .42, 0, 1.0, 'balls')


def bike(Mesh, color):
    """Along X, standing."""
    m = Mesh()
    R = .34
    for cx in (-.54, .54):
        circle = lambda rad: [(cx + rad * math.cos(a), 0, R + rad * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 19)]
        m.pipe(circle(R - .025), .026, 5, 'paint', '#1d1e20')
        m.pipe(circle(R - .07), .009, 4, 'chrome', '#c4c8cc')
        for a in np.linspace(0, math.pi, 4)[:-1]:
            d = (R - .07) * np.array([math.cos(a), 0, math.sin(a)])
            m.tube(np.array([cx, 0, R]) - d, np.array([cx, 0, R]) + d, .004, slot='chrome', color='#aeb2b6', n=4)
    rear, front, crank, seat, head, neck = (-.54, 0, R), (.54, 0, R), (-.08, 0, .3), (-.22, 0, .76), (.34, 0, .78), (.38, 0, .62)
    for a, b in ((rear, crank), (rear, seat), (crank, seat), (crank, neck), (seat, head), (neck, head)):
        m.tube(a, b, .018, slot='gloss', color=color, n=6)
    m.tube(neck, front, .016, slot='gloss', color=color, n=6)
    m.tube(head, (.31, 0, .94), .014, slot='metal', color='#3a3d41', n=5)
    m.tube((.31, -.27, .95), (.31, .27, .95), .014, slot='metal', color='#3a3d41', n=5)
    for s in (-1, 1):
        m.tube((.31, s * .27, .95), (.31, s * .17, .95), .022, slot='paint', color='#1d1e20', n=6)
    m.tube(seat, (-.25, 0, .87), .012, slot='chrome', color='#c4c8cc', n=5)
    m.box(-.36, -.14, -.06, .06, .87, .915, 'paint', '#1d1e20', b=.02)
    m.tube((-.08, -.11, .3), (-.08, .11, .3), .02, slot='metal', color='#3a3d41', n=6)
    return m


def kayak(Mesh, color):
    m = Mesh()
    rings = []
    for t in np.linspace(-1, 1, 13):
        w = max(.012, (1 - abs(t) ** 2.4) ** .8)
        rings.append([(t * 1.45, .3 * w * math.cos(a), .17 * w * math.sin(a) + .05 * t * t) for a in np.linspace(0, 2 * math.pi, 11)[:-1]])
    for A, B in zip(rings, rings[1:]):
        for i in range(10):
            j = (i + 1) % 10
            m.poly([A[i], B[i], B[j], A[j]], 'gloss', color, True)
    m.lathe([(.001, .172), (.17, .172), (.19, .19), (.22, .185), (.23, .165)][::-1], 12, (-.1, 0), 'paint', '#1d1e20')
    return m


def dumbbell(m, x, y, z, rad):
    m.tube((x - .13, y, z), (x + .13, y, z), .017, slot='chrome', color='#c4c8cc', n=5)
    for s in (-1, 1):
        m.tube((x + s * .08, y, z), (x + s * .15, y, z), rad, slot='metal', color='#2a2c30', n=8)


def weights(r, Mesh, x, y):
    m = Mesh()
    for u in (-1.05, 1.05):
        for v, top in ((-.22, .55), (.22, .95)):
            m.tube((u, v, 0), (u, v, top), .03, slot='metal', color='#3a3d41', n=6)
    for v, z in ((-.2, .52), (.18, .9)):
        m.box(-1.1, 1.1, v - .13, v + .13, z - .03, z, 'metal', '#3a3d41')
        for i in range(6):
            dumbbell_x = -.88 + i * .35
            rad = .05 + i * .009
            for s in (-1, 1):
                m.tube((dumbbell_x, v + s * .06, z + rad), (dumbbell_x, v + s * .14, z + rad), rad, slot='metal', color='#2a2c30', n=8)
            m.tube((dumbbell_x, v - .06, z + rad), (dumbbell_x, v + .06, z + rad), .016, slot='chrome', color='#c4c8cc', n=5)
    r.m.add(m, (x, y, 0))
    r.block(x - 1.15, x + 1.15, y - .36, y + .36, 0, 1.0, 'weights')
    # a bench and a plate tree beside it
    b = Mesh()
    b.box(-.18, .18, -.65, .65, .42, .5, 'paint', '#7a1f1c', b=.03)
    for v in (-.5, .5):
        b.box(-.22, .22, v - .04, v + .04, 0, .06, 'metal', '#3a3d41')
        b.box(-.04, .04, v - .04, v + .04, .06, .42, 'metal', '#3a3d41')
    r.m.add(b, (x - 1.9, y + .2, 0))
    r.block(x - 2.14, x - 1.66, y - .47, y + .87, 0, .5, 'bench')
    t = Mesh()
    t.tube((0, 0, 0), (0, 0, 1.2), .035, slot='metal', color='#3a3d41')
    t.box(-.3, .3, -.3, .3, 0, .05, 'metal', '#3a3d41')
    for i, (z, rad) in enumerate(((.3, .22), (.6, .18), (.88, .14))):
        for s in (-1, 1):
            t.tube((s * .05, 0, z), (s * .16, 0, z), rad, slot='metal', color='#1f2124', n=12)
    r.m.add(t, (x + 1.75, y, 0))
    r.block(x + 1.44, x + 2.06, y - .31, y + .31, 0, 1.2, 'plates')


def tent(r, Mesh, x, y, color, yaw):
    m = Mesh()
    prof = [(1.05 * math.cos(a), 1.2 * math.sin(a)) for a in np.linspace(0, math.pi / 2, 6)]
    prof[-1] = (0.001, 1.2)
    m.lathe(prof, 8, (0, 0), 'weave', color, smooth=False)
    m.poly([(-.34, -.99, .02), (.34, -.99, .02), (0, -.78, .78)], 'paint', '#1d2428')
    for a in (22.5, 112.5, 202.5, 292.5):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        m.pipe([(rad * c * 1.015, rad * s * 1.015, z + .008) for rad, z in prof], .012, 4, 'metal', '#c9ccd0')
    r.m.add(m, (x, y, 0), yaw)
    r.block(x - 1.0, x + 1.0, y - 1.0, y + 1.0, 0, 1.1, 'tent')


def hanging(r, Mesh, text, x, y, z, color='#1f4a36', height=.34):
    """A department board hung from the ceiling, lettered on the side one walks up to."""
    m = Mesh()
    w = letters(m, text, 0, -height / 2, height, -.03, '#f0ece0')
    back = Mesh()
    letters(back, text, 0, -height / 2, height, -.03, '#f0ece0')
    m.add(back, yaw=180)
    m.box(-w / 2 - .2, w / 2 + .2, -.03, .03, -height / 2 - .12, height / 2 + .12, 'paint', color)
    for s in (-w / 2, w / 2):
        m.tube((s, 0, height / 2 + .12), (s, 0, H - z), .006, slot='metal', color='#777777', n=4)
    r.m.add(m, (x, y, z))


def checkout(r, Mesh, x, y):
    m = Mesh()
    m.box(-1.3, 1.3, -.35, .35, 0, .92, 'paint', '#1f4a36', b=.02)
    m.box(-1.36, 1.36, -.4, .4, .92, .97, 'boards', '#b08a5c', b=.008)
    m.box(-.95, -.55, -.05, .28, .97, 1.05, 'metal', '#2a2c30', b=.01)
    m.box(-.93, -.57, .13, .19, 1.05, 1.38, 'metal', '#2a2c30', b=.008)
    m.quad(-.9, -.6, 1.09, 1.34, .128, 'glow', '#4a7a8a')
    m.box(.3, .55, -.25, -.05, .97, 1.09, 'paint', '#a8342a', b=.01)
    r.m.add(m, (x, y, 0))
    r.block(x - 1.36, x + 1.36, y - .4, y + .4, 0, 1.0, 'counter')


def gun_counter(r, Mesh, wall):
    """The lit glass case from x -6 to 3, and the board with pegs and ammunition on the back wall."""
    m = Mesh()
    a, b, f, k = -6.0, 3.0, 14.9, 15.65
    wood = '#3a2a1c'
    m.box(a, b, f, k, 0, .82, 'grain', wood, b=.02)
    for x in np.arange(a + .2, b - .9, 1.45):
        m.box(x, x + 1.2, f - .015, f, .14, .7, 'grain', '#4a3624', skip='b')
    m.box(a, b, f + .03, k - .03, .82, .84, 'paint', '#c9c4b4')                     # the bed of the case
    m.box(a + .04, b - .04, f + .05, f + .08, .845, .857, 'glow', '#8f8a7a')        # the strip that lights it
    for x in np.linspace(a, b, 7):
        for y in (f + .02, k - .02):
            m.box(x - .018, x + .018, y - .018, y + .018, .84, 1.08, 'chrome', '#c4c8cc')
    for y in (f + .02, k - .02):
        m.box(a, b, y - .018, y + .018, 1.062, 1.085, 'chrome', '#c4c8cc')
    m.quad(a, b, .84, 1.064, f + .02, 'pane', '#dfe8e6')
    m.poly([(a, f, 1.086), (b, f, 1.086), (b, k, 1.086), (a, k, 1.086)], 'pane', '#dfe8e6')
    r.m.add(m)
    r.block(a, b, f, k, 0, 1.1, 'case')          # not 'counter': no cup rings and crumbs on the glass
    # the board behind, in the room's own frame: it stands on the back wall
    n = Mesh()
    n.box(-6.0, 3.0, Y1 - .06, Y1, .95, 2.95, 'boards', '#9a7c58')
    for x in np.arange(-5.8, 2.9, .3):
        for z in np.arange(1.15, 2.9, .3):
            n.box(x - .008, x + .008, Y1 - .068, Y1 - .06, z - .008, z + .008, 'paint', '#1d1a18', skip='b')
    n.box(-6.0, 3.0, Y1 - .36, Y1 - .06, .92, .95, 'grain', wood)
    g = random.Random(11)
    x = -5.85
    while x < 2.75:
        w = g.uniform(.12, .2)
        card = g.choice(['#77694c', '#595e4c', '#6b4b3e', '#4b535e'])       # dull cartons, each with its label
        for level in range(g.randint(1, 3)):
            z = .95 + level * .085
            n.box(x, x + w, Y1 - .3, Y1 - .1, z, z + .08, 'paint', card, b=.006)
            n.quad(x + w * .14, x + w * .86, z + .018, z + .062, Y1 - .3015, 'paint', '#cfc8b4')
            n.quad(x + w * .22, x + w * .7, z + .042, z + .05, Y1 - .303, 'paint', '#2a2926')
            n.quad(x + w * .22, x + w * .55, z + .028, z + .034, Y1 - .303, 'paint', '#6a675e')
        x += w + .05
    n.box(-6.0, 3.0, Y1 - .06, Y1, 0, .92, 'grain', wood)
    n.box(-4.2, 1.2, Y1 - .09, Y1, 3.15, 3.85, 'paint', '#1f4a36', skip='b')
    letters(n, 'GUN COUNTER', -1.5, 3.32, .36, Y1 - .09, '#f0c46a')
    r.m.add(n)


def room(lib):
    Mesh = lib.Mesh
    r = lib.Room('dicks', "Dick's Sporting Goods", 'ma-113698_901191', ORIGIN, HEADING,
                 [(X0, Y0), (X1, Y0), (X1, Y1), (X0, Y1)], H, floor=.05, seed=30, kind='shop',
                 sound='air handling, a radio far off', hours=[[9, 21]], wear=.6, sun=300,
                 access=dict(way='fade', why='A plain stretch of the mall front; the outer model is not changed.'))
    r.info['door'] = dict(width=1.8, height=2.35, wall=.25)
    F, L, B, R = r.wall(0, Y0), r.wall(X0, 8), r.wall(0, Y1), r.wall(X1, 8)
    r.door(F, F.u(0), 1.8, 2.35, 'glass', .25, '#2f3438', '#2f3438', 2, floor='#56544e')
    r.shell(('plaster', '#d6d2c6'), ('concrete', '#8f8b82'), ('plaster', '#c9c9c4'), ('#2f3438', .14), None, None, cell=1.0)
    for w in r.walls:                                                       # the green band all round
        for a, c in lib.gaps(0, w.L, [(h[0] - .1, h[1] + .1) for h in w.holes if h[3] > 3.9]):
            q = Mesh()
            q.quad(a, c, 3.95, 4.2, -.004, 'paint', '#1f4a36')
            w.add(q)
    mats = Mesh()
    mats.box(-1.3, 1.3, .3, 2.0, 0, .008, 'paint', '#33332f')              # the mat inside the door
    mats.box(-6.6, 3.6, 13.6, 18.2, 0, .006, 'boards', '#7a5a3a')          # boards before and behind the gun counter
    mats.box(X0 + .02, -9.6, 3.2, 13.0, 0, .005, 'weave', '#3f4a56')       # carpet in the shoe department
    r.m.add(mats)
    # beams and lamps under the ceiling
    top = Mesh()
    for y in (3.0, 7.0, 11.0, 15.0):
        top.box(X0, X1, y - .1, y + .1, H - .22, H, 'metal', '#8a8d90', skip='u')
        for x in (-12.0, -7.0, -2.0, 3.0, 8.0):
            top.box(x - .7, x + .7, y + 1.0, y + 1.3, H - .09, H - .05, 'metal', '#c9ccd0')
            top.box(x - .66, x + .66, y + 1.03, y + 1.27, H - .1, H - .09, 'glow', '#fff4da')
    r.m.add(top)
    # clothes
    for i, (x, y) in enumerate(((-6.6, 4.4), (-6.6, 6.6), (-6.6, 8.8), (-3.2, 4.4), (-3.2, 6.6), (-3.2, 8.8))):
        rack(r, Mesh, x, y, 2.2, 3 + i)
    hanging(r, Mesh, 'TEAM SPORTS', -4.9, 9.9, 3.45)
    shoe_wall(r, Mesh, L, min(L.u(X0, 4.4), L.u(X0, 12.24)), 5)
    for y in (5.2, 8.4, 11.2):                                             # benches to try shoes on
        q = Mesh()
        q.box(-.22, .22, -.75, .75, .4, .47, 'weave', '#2f3438', b=.02)
        for v in (-.62, .62):
            q.box(-.18, .18, v - .03, v + .03, 0, .4, 'metal', '#3a3d41')
        r.m.add(q, (-12.4, y, 0))
        r.block(-12.62, -12.18, y - .75, y + .75, 0, .47, 'bench')
    hanging(r, Mesh, 'SHOES', -12.2, 3.4, 3.45)
    # balls
    ball_bin(r, Mesh, .5, 6.6, '#c4681f', .12, 1)
    ball_bin(r, Mesh, .5, 9.0, '#e4e0d4', .11, 2)
    ball_bin(r, Mesh, -10.0, 13.8, '#6a3f22', .095, 3)
    ball_bin(r, Mesh, -8.3, 13.8, '#b8c42a', .08, 4)
    # bikes on their stand, along the right
    for i, c in enumerate(('#a8342a', '#2f5f8a', '#2f6a4a', '#c9822a', '#23262e')):
        x, y = 5.2, 3.4 + i * 1.15
        r.m.add(bike(Mesh, c), (x, y, .12))
        q = Mesh()
        q.box(-.8, .8, -.22, .22, 0, .12, 'metal', '#5a5e62', b=.02)
        r.m.add(q, (x, y, 0))
        r.block(x - .9, x + .9, y - .34, y + .34, 0, 1.1, 'bike')
    hanging(r, Mesh, 'BIKES', 5.2, 2.5, 3.45)
    # kayaks on the right wall, paddles beside them
    q = Mesh()
    for k, c in enumerate(('#c9822a', '#2f6a8a', '#a8342a')):
        z = .7 + k * .85
        q.add(kayak(Mesh, c), (X1 - .42, 11.2, z), 90)
        for y in (10.3, 12.1):
            q.box(X1 - .7, X1, y - .04, y + .04, z - .22, z - .16, 'metal', '#3a3d41')
    for i in range(4):
        y = 13.2 + i * .28
        q.tube((X1 - .05, y, .2), (X1 - .05, y, 2.1), .016, slot='metal', color='#1d1e20', n=5)
        q.box(X1 - .06, X1 - .03, y - .1, y + .1, 2.1, 2.55, 'gloss', '#e8c22a', b=.012)
        q.box(X1 - .06, X1 - .03, y - .08, y + .08, .02, .3, 'gloss', '#e8c22a', b=.012)
    r.m.add(q)
    r.block(X1 - .75, X1, 9.7, 12.7, 0, 2.6, 'kayaks')
    r.block(X1 - .12, X1, 13.05, 14.2, 0, 2.6, 'paddles')
    # weights
    weights(r, Mesh, 8.3, 15.9)
    hanging(r, Mesh, 'FITNESS', 7.8, 14.6, 3.45)
    # tents
    tent(r, Mesh, -12.9, 15.4, '#2f6a4a', 40)
    tent(r, Mesh, -10.2, 16.8, '#c9822a', -8)
    hanging(r, Mesh, 'CAMPING', -11.4, 14.2, 3.45)
    checkout(r, Mesh, 6.8, 1.9 + .55)
    hanging(r, Mesh, 'CHECKOUT', 6.8, 2.45, 3.1)
    gun_counter(r, Mesh, B)
    r.shadows()
    for x, y, lm in ((-10.5, 4.5, 2300), (-3.0, 4.5, 2300), (5.0, 4.5, 2300), (-10.5, 11.0, 2300), (-3.0, 11.0, 2300),
                     (5.0, 11.0, 2300), (-9.0, 15.8, 1900), (-1.5, 16.2, 1700)):
        r.light(x, y, 3.9, 4200, lm, .3, 10, of='ceiling lamps')
    # the clerk's face, and the board behind him
    r.light(-1.5, 15.3, 2.7, 4000, 900, .25, 5, of='counter lamps')
    for x in (-4.2, 1.2):
        r.light(x, 16.9, 3.5, 4000, 700, .25, 6, of='counter lamps')
    r.info['spawn'] = dict(x=0, y=1.4, yaw=180)
    r.spot('stand', -1.5, 16.7, 0, 'staff', does='till')
    r.spot('stand', 6.3, 3.35, 0, 'staff', does='till')
    r.spot('stand', -4.9, 5.5, 180, does='browse')
    r.spot('stand', -11.6, 9.6, 90, does='browse')
    r.spot('stand', 3.4, 5.7, -90, does='browse')
    r.act('buy', -1.5, 14.45, 180, 'buy at the gun counter', service='guns')
    r.story('Tents, pitched indoors, where it never rains on them.', -11.4, 13.6, 1.2)
    r.view('door', (.6, .8, 1.8), (-3.0, 10.0, 1.3), 84)
    r.view('floor', (4.0, 12.6, 2.6), (-8.0, 5.0, .9), 80)
    r.view('counter', (-.4, 11.6, 1.75), (-1.8, 17.5, 1.45), 66)
    r.view('wide', (-13.6, 1.0, 3.6), (2.0, 13.0, .8), 88)
    return r


def front(lib):
    """What the street sees, on the mall wall (y = 0; the red piers stand .24 m proud of it). Never inside the room."""
    Mesh = lib.Mesh
    m = Mesh()
    green, milk, frame = '#1f4a36', '#f0ece0', '#2f3438'
    m.box(MIDDLE - 10.6, MIDDLE + 10.6, -.42, -.27, 5.55, 7.45, 'paint', green)
    m.box(MIDDLE - 10.75, MIDDLE + 10.75, -.45, -.25, 7.45, 7.6, 'paint', milk)
    m.box(MIDDLE - 10.75, MIDDLE + 10.75, -.45, -.25, 5.4, 5.55, 'paint', milk)
    letters(m, "DICK'S SPORTING GOODS", MIDDLE, 5.95, 1.1, -.42, '#fffaf0', 'glow', .05)
    # the doors: two leaves with frames before dark glass, a canopy above. In the game the mall's window wall stands
    # .85 m before the outline, so they are set out from it by D or nothing of them is seen.
    D = -.9
    m.box(-1.15, 1.15, D - .05, D - .02, 0, 2.55, 'gloss', '#22323a', skip='b')
    for a, b in ((-1.02, -.98), (-.04, .04), (.98, 1.02)):
        m.box(a, b, D - .09, D - .05, .02, 2.35, 'metal', '#aeb3b4', skip='b')
    for z0, z1 in ((.02, .14), (2.31, 2.39)):
        m.box(-1.02, 1.02, D - .09, D - .05, z0, z1, 'metal', '#aeb3b4', skip='b')
    for s in (-1, 1):
        m.tube((s * .16, D - .14, .85), (s * .16, D - .14, 1.35), .016, slot='chrome', color='#d4d8dc', n=6)
    m.box(-1.3, -1.15, D - .12, 0, 0, 2.65, 'paint', frame, skip='b')
    m.box(1.15, 1.3, D - .12, 0, 0, 2.65, 'paint', frame, skip='b')
    m.box(-1.9, 1.9, -1.7, -.02, 2.9, 3.08, 'paint', green)
    m.box(-1.8, 1.8, -1.6, -1.1, 2.885, 2.9, 'glow', '#d8d0b8')
    m.box(-1.3, 1.3, D - .1, D - .05, 2.55, 2.86, 'paint', green, skip='b')
    letters(m, 'SPORTING GOODS', 0, 2.64, .14, D - .1, milk, depth=.012)
    return m


def main(source, work):
    prepare(source, work)
    import lib
    lib.load_props = lambda: None
    r = room(lib)
    d = r.save()
    f = front(lib)
    np.savez_compressed(f'{lib.OUT}/dicks_front.npz', **{k + '0': v for k, v in f.arrays().items()},
                        meta=np.array(json.dumps(dict(name='dicks_front', kind='prop', lods=1, slots=lib.NAMES))))
    print('front', f.tris, 'triangles; walk holes', len(d['walk']['holes']))


if __name__ == '__main__':
    main(sys.argv[1], os.path.abspath(sys.argv[2]))
