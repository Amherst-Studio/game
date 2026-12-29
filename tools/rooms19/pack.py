"""Packs the walk-in rooms of the workspace repository (town/interiors) for the game.

    uv run -q --no-project --with numpy --with pillow python tools/rooms19/pack.py <town/interiors> <town/geo>

Writes Assets/StreamingAssets/Rooms19/<room>.bin and rooms.json, and the textures to Assets/Resources/Rooms19.
The axes are those of town/interiors/INTEGRATE.md: (x,y,z) -> (x,z,y). INTEGRATE.md also says to keep the triangle
order; in Unity that shows every face from behind, so the order is turned round here.

On the way the player's text is put into American English, hand-lettered notes with a British date are lettered anew,
and things to do that would do nothing in the game are left out (see TEXT, SIGNS and kept).

<room>.bin (little endian, gzip): magic "RM19", int32 version, int32 parts, then per part
  byte kind, int32 vertices, int32 indices, float32 pos[3v], int8 normal[4v], int8 tangent[4v], float32 uv[2v],
  uint16 colour[4v] (linear, ao multiplied in), uint32 index[i].
Instanced things are copied into the parts here, so that a room is a handful of draws and nothing is done per thing.
"""
import gzip, json, math, os, struct, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'StreamingAssets', 'Rooms19')
TEX = os.path.join(ROOT, 'Assets', 'Resources', 'Rooms19')

# The slot table of lib.py, without importing lib (it pulls in the builder).
SLOTS = {'grain': ('grain', .75), 'boards': ('boards', 1), 'tile': ('tile', 1), 'tin': ('tin', 1), 'weave': ('weave', .8),
         'plaster': ('stucco', .28), 'brick': ('brick', 1), 'concrete': ('concrete', .6)}
# Kinds of part, one material each (Rooms19Look.cs holds the same list).
KINDS = ['paint', 'gloss', 'metal', 'chrome', 'leaf', 'grain', 'boards', 'tile', 'tin', 'weave', 'plaster', 'brick',
         'concrete', 'print', 'sign', 'decal', 'pane', 'mirror', 'glow']
TWO_SIDED = {'leaf', 'weave'}


def load(path):
    z = np.load(path)
    names = json.loads(str(z['meta']))['slots']
    g = {k[:-1]: z[k] for k in z.files if k.endswith('0')}
    colours = np.array([[int(str(c)[i:i + 2], 16) / 255 for i in (1, 3, 5)] for c in z['colors0']])
    ao = g['ao'] if 'ao' in g else np.full(len(g['pos']), 255)
    shade = (.45 + .55 * ao / 255.) ** .7
    # The pictures of the room's author multiply shade into the sRGB colour and decode both with 2.2.
    col = (colours[g['color']] * shade[:, None]) ** 2.2
    kind = np.array([KINDS.index(names[s]) for s in g['slot']])
    return dict(pos=g['pos'].astype(np.float64), nrm=g['nrm'].astype(np.float64), uv=g['uv'].astype(np.float64), col=col, kind=kind)


def place(g, x, y, z, yaw, scale):
    a = math.radians(yaw)
    c, s = math.cos(a), math.sin(a)
    r = np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
    return dict(g, pos=(g['pos'] * scale) @ r.T + (x, y, z), nrm=g['nrm'] @ r.T)


def tangents(pos, nrm, uv):
    """Per triangle corner, from the uv, already in Unity axes."""
    p = pos.reshape(-1, 3, 3)
    t = uv.reshape(-1, 3, 2)
    e1, e2 = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]
    d1, d2 = t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]
    det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]
    det = np.where(np.abs(det) < 1e-12, 1e-12, det)
    tan = (e1 * d2[:, 1:2] - e2 * d1[:, 1:2]) / det[:, None]
    bit = (e2 * d1[:, 0:1] - e1 * d2[:, 0:1]) / det[:, None]
    tan, bit = np.repeat(tan, 3, 0), np.repeat(bit, 3, 0)
    tan = tan - nrm * (tan * nrm).sum(1)[:, None]
    bad = np.linalg.norm(tan, axis=1) < 1e-9
    tan[bad] = np.cross(nrm[bad], (0, 0, 1))
    bad = np.linalg.norm(tan, axis=1) < 1e-9
    tan[bad] = np.cross(nrm[bad], (0, 1, 0))
    tan /= np.linalg.norm(tan, axis=1)[:, None]
    w = np.where((np.cross(nrm, tan) * bit).sum(1) < 0, -1., 1.)
    return np.c_[tan, w]


def weld(pos, nrm, tan, uv, col):
    q = np.c_[np.round(pos * 2000), np.round(nrm * 127), np.round(tan * 4), np.round(uv * 8192), np.round(col * 2000)].astype(np.int64)
    _, first, inverse = np.unique(q, axis=0, return_index=True, return_inverse=True)
    return first, inverse.astype(np.uint32)


def read_rooms(folder):
    # A walk-through entry must declare its mechanism. Never silently convert it to a fade.
    # Validate the whole set before replacing even the first existing room binary.
    rooms = []
    for filename in sorted(os.listdir(folder)):
        if not filename.endswith('.json'):
            continue
        with open(os.path.join(folder, filename), encoding='utf-8') as source:
            info = json.load(source)
        access = info.get('access')
        if (not isinstance(access, dict) or access.get('enabled', True) is not True
                or access.get('way') not in ('fade', 'lift', 'walk')
                or (access['way'] == 'walk' and access.get('doorType') not in ('hinge', 'sliding'))):
            raise ValueError(f'{filename}: disabled or unsupported access. '
                             'Check entry type and mechanism before packing.')
        rooms.append((filename[:-5], info))
    return rooms


def pack_room(name, info):
    pieces = [load(f'{SRC}/out/{name}.npz')]
    models = {}
    for i, x, y, z, yaw, scale in info['instances']:
        if i not in models:
            models[i] = load(f'{SRC}/out/models/{i}.npz')
        pieces.append(place(models[i], x, y, z, yaw, scale))
    g = {k: np.concatenate([p[k] for p in pieces]) for k in pieces[0]}
    swap = [0, 2, 1]
    pos, nrm = g['pos'][:, swap], g['nrm'][:, swap]
    tan = tangents(pos, nrm, g['uv'])
    parts = []
    for k, slot in enumerate(KINDS):
        m = g['kind'] == k
        if not m.any():
            continue
        # A triangle belongs to one slot, so the mask keeps whole triangles.
        P, N, T, U, C = pos[m], nrm[m], tan[m], g['uv'][m], g['col'][m]
        first, index = weld(P, N, T, U, C)
        index = index.reshape(-1, 3)[:, [0, 2, 1]].ravel()
        # Unity's front face is the side Cross(b - a, c - a) points to: it has to be the side of the normal.
        V, I = P[first], index.reshape(-1, 3)
        facing = (np.cross(V[I[:, 1]] - V[I[:, 0]], V[I[:, 2]] - V[I[:, 0]]) * N[first][I[:, 0]]).sum(1)
        assert (facing < 0).mean() < .02, f'{name}: {KINDS[k]} is inside out'
        parts.append((k, P[first], N[first], T[first], U[first], C[first], index))
    body = [struct.pack('<4sii', b'RM19', 1, len(parts))]
    tris = verts = 0
    for k, P, N, T, U, C, index in parts:
        v, n = len(P), len(index)
        tris += n // 3
        verts += v
        body.append(struct.pack('<Bii', k, v, n))
        body.append(P.astype('<f4').tobytes())
        body.append(np.round(np.c_[N, np.zeros(v)] * 127).astype(np.int8).tobytes())
        body.append(np.round(T * 127).astype(np.int8).tobytes())
        body.append(U.astype('<f4').tobytes())
        body.append(np.round(np.clip(np.c_[C, np.ones(v)], 0, 1) * 65535).astype('<u2').tobytes())
        body.append(index.astype('<u4').tobytes())
    data = gzip.compress(b''.join(body), 9, mtime=0)
    open(f'{OUT}/{name}.bin', 'wb').write(data)
    print(f'{name:10} {tris:6} triangles {verts:6} vertices {len(parts):2} parts {len(data) / 1e6:5.2f} MB')
    return info


# Text the player reads, in American English. Applied to titles, labels, stories and goods, not to the workspace's files.
TEXT = [('the lift down', 'the elevator down'), ('any colour', 'any color'), ('colour', 'color'), ('9 September', 'September 9'),
        ('washing line', 'clothesline'), ('at the till', 'at the register'), ('step ladder', 'stepladder')]
# Rooms whose counter opens a window of the game's shops (Rooms19Use.ShopOf).
COUNTERS = {'antonios', 'lookout', 'diner', 'franklin', 'store'}


def us(s):
    for a, b in TEXT:
        s = s.replace(a, b)
    return s


def kept(room, a):
    """Only what does something: a card to read, somebody to answer, the elevator, time passing, or a shop window."""
    if a.get('activity') or a['do'] in ('draw', 'play', 'pour', 'place', 'return', 'take'):
        return False
    return a['do'] != 'buy' or a.get('service') in ('car', 'looks', 'guns') or room in COUNTERS


def spot(s):
    return dict(x=s['x'], y=s['y'], z=s.get('z', 0), yaw=s['yaw'], sit=s['kind'] == 'sit', staff=s['who'] == 'staff', does=s.get('does') or '')


def room_json(info):
    place_ = info['place']
    r = dict(name=info['name'], title=us(info['title']), kind=info['kind'], record=info['record'],
             x=place_['x'], y=place_['y'], heading=place_['heading'], floor=place_['floor'],
             lift=info['access']['way'] == 'lift', hours=[dict(open=a, close=b) for a, b in info['hours']],
             height=info['height'], doorWidth=info['door']['width'], doorHeight=info['door'].get('height', 2.2),
             spawnX=info['spawn']['x'], spawnY=info['spawn']['y'], spawnYaw=info['spawn']['yaw'],
             outline=[c for p in info['outline'] for c in p],
             walk=[c for p in info['walk']['outer'] for c in p],
             holes=[dict(p=[c for q in h for c in q]) for h in info['walk'].get('holes', [])],
             boxes=[dict(x=b['x'], y=b['y'], hx=b['hx'], hy=b['hy'], z0=b['z0'], z1=b['z1'], yaw=b['yaw']) for b in info['boxes']],
             spots=[spot(s) for s in info['spots']],
             actions=[dict(verb=a['do'], x=a['x'], y=a['y'], yaw=a['yaw'], label=us(a['label']), service=a.get('service', ''),
                           item=a.get('item', ''), activity=a.get('activity', ''),
                           goods=[dict(name=us(g[0]), price=g[1]) for g in a.get('goods', [])]) for a in info['actions'] if kept(info['name'], a)],
             lights=[dict(x=l['x'], y=l['y'], z=l['z'], r=l['color'][0], g=l['color'][1], b=l['color'][2], lumen=l['lumen'],
                          range=l['range'], cone=l.get('cone') or 0, aim=l.get('aim') or []) for l in info['lights']],
             stories=[dict(x=s['x'], y=s['y'], z=s['z'], text=us(s['text'])) for s in info['stories']],
             entries=[dict(name=e['name'], x=e['x'], y=e['y'], heading=e['heading'], floor=e['floor']) for e in info.get('entry', [])])
    if info['access']['way'] == 'walk':
        r['doorType'] = info['access']['doorType']
    return r


def surface(name, strength, folder, scale):
    """The grey map as what the game multiplies with: the pictures lay it over the sRGB colour and decode with 2.2.
    Stored half as large in a linear texture; the material's colour is 2."""
    grey = np.array(Image.open(f'{folder}/{name}.png').convert('L'), np.float32) / 255
    mult = np.clip(1 + strength * (2 * grey - 1), 0, 2) ** 2.2
    Image.fromarray(np.uint8(np.clip(mult / 2, 0, 1) * 255 + .5)).convert('RGB').resize((scale, scale), Image.LANCZOS).save(f'{TEX}/{name}.png', optimize=True)
    d = np.array(Image.open(f'{folder}/{name}_detail.png').convert('RGBA'), np.float32) / 255
    x, y = (d[..., 3] * 2 - 1) * .8 * strength, (d[..., 1] * 2 - 1) * .8 * strength
    z = np.sqrt(np.clip(1 - x * x - y * y, .05, 1))
    n = np.stack([x, y, z], -1)
    n /= np.linalg.norm(n, axis=-1)[..., None]
    Image.fromarray(np.uint8((n * .5 + .5) * 255 + .5)).resize((scale // 2, scale // 2), Image.LANCZOS).save(f'{TEX}/{name}_normal.png', optimize=True)


def signs(name, sheet):
    """Hand-lettered notes are lettered again with the room author's own strokes (tex/ink.py), so nothing else is needed.
    The printed signs are set in fonts this packer does not have: sign_books 'COOKERY' and sign_garage 'Paint, any colour'
    stay as painted."""
    if name not in ('sign_books', 'sign_library', 'sign_lookout'):
        return sheet
    sys.path.insert(0, f'{SRC}/tex')
    from ink import paper, hand
    from PIL import ImageDraw
    rects = json.load(open(f'{SRC}/tex/{name}.json'))

    def lettered(w, h, ground, seed, rough, lines):
        im = paper(w, h, ground, seed, rough)
        d = ImageDraw.Draw(im)
        for args in lines:
            hand(d, *args)
        return im
    if name == 'sign_books':
        key, note = 'chess', lettered(220, 120, '#f2e9c8', 21, 4, [(110, 12 + i * 27, t, s, '#23262e', 2, i, 'c') for i, (t, s) in
                                      enumerate((('DO NOT TOUCH.', 17), ('IT IS HIS MOVE', 15), ('SINCE SEPT 9', 14), ('HE IS THINKING.', 13)))])
    elif name == 'sign_library':
        if 'gap' not in rects:
            return sheet
        key, note = 'gap', lettered(110, 220, '#f2e9c8', 1, 3, [(55, 16 + i * 40, t, 17, '#24425a', 2, i, 'c')
                                    for i, t in enumerate(('OUT', 'SINCE', 'OCT 14', '1987', 'STILL'))])
    else:
        key = 'goose'
    u0, v0, u1, v1 = rects[key]
    w, h = sheet.size
    box = (round(u0 * w - .5), round((1 - v1) * h - .5), round(u1 * w + .5), round((1 - v0) * h + .5))
    if key == 'goose':
        # Only the hand-written last line: the rest of the card is printed. The same paper lies under it again.
        note = sheet.crop(box).resize((230, 310), Image.BICUBIC).convert('RGB')
        note.paste(paper(230, 310, '#ece4d0', 2, 5).crop((8, 278, 222, 302)), (8, 278))
        hand(ImageDraw.Draw(note), 115, 284, 'HE CAME BACK OCT 14', 11, '#24425a', 2, 1, 'c')
    out = sheet.convert('RGB')
    out.paste(note.resize((box[2] - box[0], box[3] - box[1]), Image.LANCZOS), box[:2])
    return out


def only(name):
    """One room on its own (dicks.py): packed, and put into rooms.json beside the others, which stay as they are.
    With it its street front <name>_front, a mesh without a room, if the builder wrote one."""
    (name, info), = [r for r in read_rooms(f'{SRC}/out') if r[0] == name]
    new = room_json(pack_room(name, info))
    if os.path.exists(f'{SRC}/out/{name}_front.npz'):
        pack_room(name + '_front', dict(instances=[]))
    book = json.load(open(f'{OUT}/rooms.json', encoding='utf-8'))
    for i, old in enumerate(book['rooms']):
        if old['name'] == name:
            book['rooms'][i] = new
            break
    else:
        book['rooms'].append(new)
    json.dump(book, open(f'{OUT}/rooms.json', 'w', encoding='utf-8'), separators=(',', ':'))
    signs('sign_' + name, Image.open(f'{SRC}/tex/sign_{name}.png')).save(f'{TEX}/sign_{name}.png', optimize=True)


def main():
    inputs = read_rooms(f'{SRC}/out')
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(TEX, exist_ok=True)
    rooms = [room_json(pack_room(name, info)) for name, info in inputs]
    json.dump(dict(rooms=rooms), open(f'{OUT}/rooms.json', 'w', encoding='utf-8'), separators=(',', ':'))
    for slot, (name, strength) in SLOTS.items():
        folder = f'{SRC}/tex' if os.path.exists(f'{SRC}/tex/{name}.png') else f'{GEO}/tex'
        surface(name, strength, folder, 512)
    for name in ['print', 'decal'] + ['sign_' + r['name'] for r in rooms]:
        im = signs(name, Image.open(f'{SRC}/tex/{name}.png'))
        im.save(f'{TEX}/{name}.png', optimize=True)
    total = sum(os.path.getsize(os.path.join(d, f)) for d in (OUT, TEX) for f in os.listdir(d) if not f.endswith('.meta'))
    print(f'total {total / 1e6:.1f} MB in {OUT} and {TEX}')


if __name__ == '__main__':
    SRC, GEO = sys.argv[1], sys.argv[2]
    sys.path.insert(0, SRC)
    only(sys.argv[4]) if sys.argv[3:4] == ['--only'] else main()
