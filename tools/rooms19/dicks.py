"""The sporting goods store at the Hampshire Mall: the walk-in room 'dicks' and its street front 'dicks_front'.
Built with the same room builder as the other ten (town/interiors of the workspace repository), then packed with pack.py.

    uv run -q --no-project --with numpy --with shapely --with pillow --with fonttools python tools/rooms19/dicks.py <town/interiors> <work>
    blender -b --factory-startup -t 3 --python-exit-code 1 -P <work>/interiors/render.py -- bake dicks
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
    shutil.copyfile(os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', 'Resources', 'Rooms19', 'sign_dicks.png'), f'{work}/interiors/tex/sign_dicks.png')
    json.dump({'_size': [512, 2048]}, open(f'{work}/interiors/tex/sign_dicks.json', 'w'))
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


def front_letters(m, text, x, z, height, y, color, slot='paint', depth=.03, weight=None):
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


def letters(m, text, x, z, height, y, color, depth=.012):
    """Barlow outlines triangulated by department.py. A board covers the back."""
    with open(os.path.join(os.path.dirname(__file__), 'departments.json')) as source:
        width, vertices, faces = json.load(source)[text]
    p = [(x + u * height, y - w * depth, z + v * height) for u, v, w in vertices]
    for face in faces:
        m.poly([p[i] for i in face], 'paint', color)
    return width * height


def garment(Mesh, color, cut):
    m = Mesh()
    hem, cuff, spread = [(.67,.25,.311),(.74,.54,.276),(.62,.17,.276)][cut]
    rows = []
    for z, half, bulk in [(0,.073,.024),(-.047,.204,.03),(-.18,.21,.026),(-.42,.184,.019),(-hem,.207,.022)]:
        ring = [(bulk*(1+.43*math.cos(10*u+3*z)),half*u,z+.009*math.sin(6*u)+.014*abs(u)) for u in (-1,-.54,-.08,.40,1)]
        rows.append(ring+[(-a,b,c) for a,b,c in reversed(ring)])
    for section,(a,b) in enumerate(zip(rows,rows[1:])):
        for j in range(len(a)):
            m.poly([a[j-1],b[j-1],b[j],a[j]],'weave','#e2dcca' if cut==2 and section==0 else color,True)
    m.poly(rows[0],'weave','#24282e')
    m.pipe([(.029,-.078,.011),(.032,-.038,-.023),(.032,.038,-.023),(.028,.078,.012)],.007,3,'weave',
           '#ddd7c6' if cut==2 else '#373b40')
    for d in (-1,1):
        sleeve = [(0,d*.17,-.109),(0,d*(spread-.025),-.16 if cut!=2 else -.12),(0,d*spread,-cuff)]
        m.pipe(sleeve,.039 if cut==1 else .044,5,'weave',color)
        m.tube(sleeve[-1],(0,d*(spread+.005),-.017-cuff),.04 if cut==1 else .045,n=5,slot='weave',
               color='#dbd7cc' if cut==2 else color,caps='b')
        m.tube((0,0,.022),(0,d*.2,-.052),.005,n=3,slot='chrome',caps='')
    m.pipe([(0,0,0),(0,-.025,.076),(0,-.015,.103),(0,.016,.103),(0,.026,.078)],.004,3,'chrome','#999691')
    # Piped cuff and a folded patch pocket. Three cuts share the same wire hanger.
    if cut != 2:
        m.poly([(.031,.034,-.226),(.034,.116,-.208),(.029,.119,-.122),(.028,.037,-.13)],'weave',color)
        m.tube((.029,.033,-.129),(.029,.12,-.121),.002,n=3,slot='weave',color='#d1c8ad',caps='')
    assert m.tris<=240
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
        m.add(garment(Mesh, CLOTH[(base + i // 4) % len(CLOTH)], (seed + i // 5) % 3), (a + .12 + i * .1, g.uniform(-.015, .015), 1.4), g.uniform(-6, 6))
    r.m.add(m, (x, y, 0))
    r.block(x + a - .05, x + b + .05, y - .36, y + .36, 0, 1.5, 'rack')


def shoe(Mesh, color, sole, style):
    """Trail high-top, court shoe and trainer. Heel at -Y."""
    m = Mesh()
    h = [.129,.091,.102][style]
    rows = []
    for y, width, top, rise in [(-.139,.017,h-.029,.004),(-.118,.044,h,.002),(-.062,.048,h-.014,0),
                                (-.021,.044,.094,0),(.052,.056,.064,0),(.106,.05,.052,.004),(.136,.027,.046,.012),(.14,.009,.038,.019)]:
        skirt = .025 if style else .031
        rows.append([(x*width,y,z+rise) for x,z in [(-.87,0),(-1,.007),(-1,skirt),(-.92,skirt+.005),
                     (-.69,top*.92),(-.39,top),(.39,top),(.69,top*.92),(.92,skirt+.005),(1,skirt),(1,.007),(.87,0)]])
    for i,(a,b) in enumerate(zip(rows,rows[1:])):
        for j in range(12):
            c = '#272a2e' if j in (0,1,11) else sole if j in (2,3,9,10) else '#242633' if j==6 and i in (1,2) else color
            m.poly([a[j-1],a[j],b[j],b[j-1]],'weave' if j in range(4,9) else 'paint',c,True)
    m.poly(rows[0][::-1],'weave',color)
    m.poly(rows[-1],'paint',sole)
    m.poly([(-.018,-.032,.109),(.018,-.032,.109),(.018,.049,.065),(-.018,.049,.065)][::-1],'weave',color)
    m.pipe([(-.021,-.048,.092),(-.023,-.11,h-.004),(0,-.125,h),(.023,-.11,h-.004),(.021,-.048,.092)],
           .006,5,'weave','#38383a')
    for t in (.06,.28,.50,.72,.94):
        y,z = -.021+.073*t,.097-.032*t
        m.tube((-.024,y-.004,z+.001),(.024,y+.004,z-.004),.0028,n=4,slot='weave',color='#dedbcf',caps='')
    for d in (-1,1):
        m.poly([(d*.045,-.12,.036),(d*.05,-.06,.03),(d*.048,-.08,h*.59),(d*.044,-.119,h*.68)][::d],
               'paint','#45484a')
        m.tube((d*.05,-.079,.04),(d*.045,-.028,.077),.003,n=3,slot='weave',color=sole,caps='')
    assert m.tris<=300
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
                m.add(shoe(Mesh, c, g.choice(['#ece8de', '#2a2c30', '#c9b08a']), (i + k + b) % 3), (-.72 + i * .36, -.2, z), g.choice((70, 90, 112)))
        m.box(-.95, .95, -.34, 0, 0, .1, 'paint', '#1f2326', skip='b')
        wall.add(m, u0 + b * 1.96)
        p = wall.at(u0 + b * 1.96, .18)
        r.block(p[0] - .19, p[0] + .19, p[1] - .97, p[1] + .97, 0, 2.45, 'shoes')


def ball(m, x, y, z, rad, kind):
    """Four bins. The second mixes white panel balls and two-tone volleyballs."""
    # The seam artwork is on the lower five strips of sign_dicks.
    roll = math.sin(x*63+y*146+z*35)*1.38
    c,s = math.cos(roll),math.sin(roll)
    def vertex(i,j):
        u,v = i/14,j/10
        a,b = math.tau*u,math.pi*(v-.5)
        xx,yy,zz = math.cos(a)*math.cos(b),math.sin(a)*math.cos(b),math.sin(b)
        if kind==3:
            xx,yy,zz = xx,yy*.63,zz*.63
        p = (x+rad*xx,y+rad*(yy*c-zz*s),z+rad*(yy*s+zz*c))
        return p, ((6+500*u)/512,1-(640+272*(kind-1)+266-260*v)/2048)
    for i in range(14):
        for j in range(10):
            face = [vertex(i,j),vertex(i+1,j),vertex(i+1,j+1),vertex(i,j+1)]
            if j==0:
                face.pop(0)
            if j==9:
                face.pop()
            pts,uv = zip(*face)
            m.poly(pts,'sign','#e6e6e6',True,uv)


def ball_bin(r, Mesh, x, y, rad, seed):
    g = random.Random(seed)
    m = Mesh()
    for u in (-.55, .55):
        for v in (-.4, .4):
            m.tube((u, v, 0), (u, v, .85), .014, slot='metal', color='#3a3d41', n=5)
    for d in (-1,1):
        for k in range(1,14):
            u = -.55 + k*1.1/14
            m.tube((u,d*.4,.2),(u,d*.4,.85),.003,n=4,caps='')
        for k in range(1,10):
            v = -.4 + k*.08
            m.tube((d*.55,v,.2),(d*.55,v,.85),.003,n=4,caps='')
    for z in (.2, .35, .5, .67, .85):
        m.pipe([(-.55, -.4, z), (.55, -.4, z), (.55, .4, z), (-.55, .4, z), (-.55, -.4, z)], .009, 4, 'metal', '#3a3d41')
    m.box(-.55, .55, -.4, .4, .2, .23, 'metal', '#3a3d41')
    for layer in range(3):
        nx, ny = int(1.02 / (2 * rad)), int(.74 / (2 * rad))
        for i in range(nx):
            for j in range(ny):
                if layer == 2 and g.random() < .5:
                    continue
                ball(m, -.5 + rad + i * 2 * rad + g.uniform(-.005, .005), -.37 + rad + j * 2 * rad + g.uniform(-.005, .005),
                     .23 + rad * (.63 if seed==3 else 1) * (1+layer*1.90), rad * .98, 5 if seed==2 and (i+j+layer)%2 else seed)
    r.m.add(m, (x, y, 0))
    r.block(x - .57, x + .57, y - .42, y + .42, 0, 1.0, 'balls')


def bike(Mesh, color):
    """Along X, standing."""
    m = Mesh()
    R = .34
    for cx in (-.54, .54):
        circle = lambda rad: [(cx + rad * math.cos(a), 0, R + rad * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 25)]
        m.pipe(circle(R - .025), .026, 10, 'paint', '#27282a')
        m.pipe(circle(R - .051), .011, 6, 'metal', '#686e72')
        m.tube((cx,-.046,R),(cx,.046,R),.026,n=10,slot='metal',color='#45494b')
        for i,a in enumerate(np.linspace(0, math.tau, 49)[:-1]):
            p = np.array([cx+.339*math.cos(a),0,R+.339*math.sin(a)])
            d = np.array([-.005*math.sin(a),.012*(-1)**i,.005*math.cos(a)])
            m.tube(p-d,p+d,.004,n=4,slot='paint',color='#38393c',caps='')
        m.pipe(circle(R - .07), .009, 4, 'chrome', '#c4c8cc')
        for a in np.linspace(0, math.pi, 11)[:-1]:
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
    # A broad shallow saddle tapering down to its rounded nose.
    rings=[]
    for u,w,h in [(-.36,.028,.904),(-.34,.064,.903),(-.297,.071,.899),(-.256,.048,.893),
                  (-.216,.022,.892),(-.155,.018,.889),(-.142,.005,.883)]:
        rings.append([(u,w*math.cos(a),h+.018*math.sin(a)) for a in np.arange(12)*math.pi/6])
    for a,b in zip(rings,rings[1:]):
        for j in range(12):
            m.poly([a[j-1],a[j],b[j],b[j-1]],'paint','#29292a',True)
    m.poly(rings[0][::-1],'paint','#29292a')
    m.poly(rings[-1],'paint','#29292a')
    # Pressed guard with rolled lip, chain, pedals and Bowden cables.
    m.tube((-.08,-.077,.3),(-.08,-.068,.3),.098,n=24,slot='metal',color='#36383b')
    m.tube((-.08,-.08,.3),(-.08,-.077,.3),.071,n=20,slot='chrome',color='#adb1ae')
    m.pipe([(-.54,-.07,.379),(-.08,-.07,.395),(.01,-.07,.325),(-.08,-.07,.206),(-.54,-.07,.302),(-.54,-.07,.379)],.006,5,'metal','#434446')
    m.box(-.574,-.05,-.08,-.06,.358,.405,'gloss',color,b=.009)
    for d in (-1,1):
        m.tube((-.08,d*.093,.3),(-.08,d*.093,.3+d*.15),.011,n=6,slot='chrome')
        m.box(-.128,-.032,d*.09,d*.174,.288+d*.15,.312+d*.15,'paint','#262828',b=.006)
        m.pipe([(.31,d*.14,.95),(.394,d*.126,.91),(.453,d*.078,.822),(.437,d*.033,.772),
                (.383,d*.033,.735),(.354,d*.021,.691)],.004,5,'paint','#202328')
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
                m.tube((dumbbell_x,v+s*.14,z+rad),(dumbbell_x,v+s*.147,z+rad),rad*.71,rad*.65,n=12,slot='metal',color='#585b5d')
                m.tube((dumbbell_x,v+s*.147,z+rad),(dumbbell_x,v+s*.15,z+rad),.013,n=10,slot='chrome',color='#b6b7b2')
            m.tube((dumbbell_x, v - .06, z + rad), (dumbbell_x, v + .06, z + rad), .016, slot='chrome', color='#c4c8cc', n=5)
    r.m.add(m, (x, y, 0))
    r.block(x - 1.15, x + 1.15, y - .36, y + .36, 0, 1.0, 'weights')
    # a bench and a plate tree beside it
    b = Mesh()
    b.box(-.18, .18, -.65, .65, .42, .5, 'paint', '#7a1f1c', b=.03)
    b.box(-.164,.164,-.637,.637,.492,.515,'weave','#8a332b',b=.011)
    b.box(-.063,.063,-.58,.58,.336,.42,'metal','#66676a',b=.012)
    for z in (.437,.489):
        b.pipe([(-.18,-.617,z),(-.151,-.648,z),(.151,-.648,z),(.18,-.617,z),(.18,.617,z),(.151,.648,z),
                (-.151,.648,z),(-.18,.617,z),(-.18,-.617,z)],.0035,5,'weave','#c78567')
    for v in (-.5, .5):
        for d in (-1,1):
            b.box(d*.149,d*.23,v-.053,v+.053,0,.07,'paint','#26272b',b=.008)
        b.tube((0,v,.127),(0,v*.54,.38),.031,n=8,slot='metal',color='#4a4e52')
        b.box(-.22, .22, v - .04, v + .04, 0, .06, 'metal', '#3a3d41')
        b.box(-.04, .04, v - .04, v + .04, .06, .42, 'metal', '#3a3d41')
    r.m.add(b, (x - 1.9, y + .2, 0))
    r.block(x - 2.14, x - 1.66, y - .47, y + .87, 0, .5, 'bench')
    t = Mesh()
    t.tube((0, 0, 0), (0, 0, 1.2), .035, slot='metal', color='#3a3d41')
    t.box(-.3, .3, -.3, .3, 0, .05, 'metal', '#3a3d41')
    for i, (z, rad) in enumerate(((.3, .22), (.6, .18), (.88, .14))):
        for s in (-1, 1):
            t.tube((0,0,z),(s*.21,0,z),.015,n=12,slot='chrome',color='#aab3b6')
            disc = Mesh()
            for offset in (.066,.118):
                outline = [(.029,0),(rad-.009,0),(rad,.007),(rad,.036),(rad-.008,.044),
                           (rad-.025,.044),(rad-.03,.036),(.044,.036),(.039,.044),(.029,.044),(.029,0)]
                disc.lathe([(u,offset+v) for u,v in outline],24,slot='metal',color='#36383a')
                disc.lathe([(.04,offset+.045),(.027,offset+.045)],24,slot='chrome',color='#a2a5a6')
            t.add(disc,(0,0,z),yaw=s*90,tilt=90)
    r.m.add(t, (x + 1.75, y, 0))
    r.block(x + 1.44, x + 2.06, y - .31, y + .31, 0, 1.2, 'plates')


def tent(r, Mesh, x, y, color, yaw):
    m = Mesh()
    # Four tensioned panels, two crossing poles, a recessed screen and rolled fly.
    def panel(i,j,extra=0):
        a = math.pi * i / 16
        h = math.pi * j / 22
        radius = (.92 + .075*math.cos(4*(a-math.pi/4))-.012*math.sin(8*a+3*h))*math.cos(h)+extra
        return (radius*math.cos(a),radius*math.sin(a),.016+1.17*math.sin(h))
    for i in range(32):
        for j in range(11):
            opening = 20 <= i < 28 and j < (6 if i in (20,27) else 7)
            c = '#273037' if opening else '#353b3e' if j==0 else '#c1bca2' if j>=9 else color
            face=[panel(i,j),panel(i+1,j),panel(i+1,j+1),panel(i,j+1)]
            m.poly(face if j<10 else face[:3], 'weave', c, True)
        if i%8==4:
            m.pipe([panel(i,j,.013) for j in range(12)],.012,6,'metal','#d5cfb9')
            m.tube(panel(i,0,.119),panel(i,0,.17),.011,n=6,slot='metal')
    for side in (4,12,20,28):
        # Hooks and a guy line within the original square footprint.
        a = side*math.pi/16
        anchor = (1.32*math.cos(a),1.32*math.sin(a),.014)
        m.tube(panel(side,5,.015),anchor,.003,n=5,slot='weave',color='#d9ac65')
        m.tube(anchor,(anchor[0],anchor[1],.085),.007,n=6,slot='metal',color='#9a9c99')
    m.pipe([panel(20,j,.01) for j in range(7)]+[panel(i,7,.01) for i in range(21,28)]+
           [panel(28,j,.01) for j in reversed(range(7))],.009,6,'weave','#dbd7b9')
    for side in (20,28):
        d = 1 if side==20 else -1
        m.pipe([panel(side,j,.055) for j in range(7)],.041,8,'weave',color)
        for j in range(6):
            m.poly([panel(side,j,.036),panel(side+d,j,.024),panel(side+d,j+1,.024),panel(side,j+1,.036)][::d],'weave',color)
        m.tube(panel(side,2,.055),panel(side,2.32,.055),.043,n=10,slot='paint',color='#333637')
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
    m.box(a, b, f + .03, k - .03, .82, .84, 'weave', '#385b4a')
    for x, price in zip((-4.5,-2.8,-.9,.9),('$150','$320','$25','$30')):
        card = Mesh()
        card.box(-.075,.075,-.003,.003,0,.071,'paint','#e6dfc9')
        letters(card,price,0,.018,.035,-.0032,'#282626',.0005)
        m.add(card,(x,f+.123,.842),tilt=-48)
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
    for i in range(59):
        x = -5.85 + i*.146
        design = i//3 % 5
        for level in range(g.randint(1,3)):
            z = .95 + .0601*level
            face = Y1 - .303
            tint = ['#763629','#394f4a','#8e703e','#414961','#76472f'][design]
            n.box(x,x+.13,face,face+.07,z,z+.06,'paint',tint,b=.002)
            n.quad(x+.002,x+.128,z+.002,z+.058,face-.0003,'sign','#e6e6e6',
                   (.005,1-(125+design*128)/2048,.995,1-(3+design*128)/2048))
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
    ball_bin(r, Mesh, .5, 6.6, .12, 1)
    ball_bin(r, Mesh, .5, 9.0, .11, 2)
    ball_bin(r, Mesh, -10.0, 13.8, .095, 3)
    ball_bin(r, Mesh, -8.3, 13.8, .08, 4)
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
    front_letters(m, "DICK'S SPORTING GOODS", MIDDLE, 5.95, 1.1, -.42, '#fffaf0', 'glow', .05)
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
    front_letters(m, 'SPORTING GOODS', 0, 2.64, .14, D - .1, milk, depth=.012)
    return m


def main(source, work):
    prepare(source, work)
    import lib
    lib.load_props = lambda: None
    r = room(lib)
    # Run the normal wear pass once, then keep dirt off the display bed.
    r.wear(r.info.pop('wear'))
    r.info['wear'] = 0
    def in_case(face):
        if face[1] != 'decal':
            return False
        x, y, z = np.mean([r.m.v[i] for i in face[0]], axis=0)
        return -6 <= x <= 3 and 14.9 <= y <= 15.65 and z > .81
    r.m.f[:] = [face for face in r.m.f if not in_case(face)]
    d = r.save()
    f = front(lib)
    np.savez_compressed(f'{lib.OUT}/dicks_front.npz', **{k + '0': v for k, v in f.arrays().items()},
                        meta=np.array(json.dumps(dict(name='dicks_front', kind='prop', lods=1, slots=lib.NAMES))))
    print('front', f.tris, 'triangles; walk holes', len(d['walk']['holes']))


if __name__ == '__main__':
    main(sys.argv[1], os.path.abspath(sys.argv[2]))
