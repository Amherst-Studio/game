"""Loosen the hero's fringe: the strips of hair over the forehead hang in tight bundles that look wet.
Each one is shortened and turned a little to its own side. Only vertex positions change, in place, in the
FBX that Unity reads: same size, same skeleton, weights, normals and texture coordinates.
  python tools/fringe.py in.fbx out.fbx
"""
import random
import struct
import sys
import zlib
import numpy as np


def nodes(b, at, end, path=''):
    """Every node of a binary FBX 7.4 file: path, properties, where each array starts."""
    while at < end:
        stop, count, _, n = struct.unpack_from('<IIIB', b, at)
        if stop == 0: return
        name = b[at + 13:at + 13 + n].decode(); p = at + 13 + n; props = []
        for _ in range(count):
            t = chr(b[p]); p += 1
            if t in 'fdlib':
                size, packed, length = struct.unpack_from('<III', b, p)
                props.append((t, size, packed, length, p)); p += 12 + length
            elif t in 'SR':
                size = struct.unpack_from('<I', b, p)[0]; props.append(b[p + 4:p + 4 + size]); p += 4 + size
            else: p += {'Y': 2, 'C': 1, 'I': 4, 'F': 4, 'D': 8, 'L': 8}[t]; props.append(t)
        yield path + '/' + name, props, p, stop
        yield from nodes(b, p, stop, path + '/' + name)
        at = stop


def array(b, a):
    t, size, packed, length, p = a; raw = bytes(b[p + 12:p + 12 + length])
    return np.frombuffer(zlib.decompress(raw) if packed else raw, {'d': '<f8', 'i': '<i4', 'f': '<f4'}[t]).copy()


def store(b, a, v):
    """Put the array back in the same number of bytes: empty deflate blocks fill what better packing saves."""
    t, size, packed, length, p = a; raw = v.tobytes()
    if packed:
        for level in range(9, 0, -1):
            for memory in range(9, 0, -1):
                c = zlib.compressobj(level, zlib.DEFLATED, 15, memory); s = c.compress(raw) + c.flush(zlib.Z_FULL_FLUSH); e = c.flush()
                gap = length - len(s) - len(e)
                if gap >= 0 and gap % 5 == 0:
                    raw = s + b'\0\0\0\xff\xff' * (gap // 5) + e; break
            else: continue
            break
        else: raise SystemExit('the new positions do not fit')
    assert len(raw) == length and np.array_equal(np.frombuffer(zlib.decompress(raw) if packed else raw, v.dtype), v)
    b[p + 12:p + 12 + length] = raw


def main(src, dst):
    b = bytearray(open(src, 'rb').read()); assert struct.unpack_from('<I', b, 23)[0] == 7400
    hair = None
    for path, props, p, stop in nodes(b, 27, len(b)):
        if path == '/Objects/Geometry':
            inner = {q: r[0] for q, r, _, _ in nodes(b, p, stop) if q in ('/Vertices', '/PolygonVertexIndex')}
            if '/Vertices' in inner: print(props[1].split(b'\0')[0].decode(), inner['/Vertices'][1] // 3)
            if '/Vertices' in inner and inner['/Vertices'][1] // 3 == 21969: hair = inner
    v = array(b, hair['/Vertices']).reshape(-1, 3); ix = array(b, hair['/PolygonVertexIndex'])
    print('size', v.min(0).round(3), v.max(0).round(3))
    up, tall = (2, 1) if np.ptp(v[:, 2]) and v[:, 2].max() > 1.8 * (100 if v.max() > 10 else 1) else (1, 1)
    unit = 100. if np.abs(v).max() > 10 else 1.; front = 1 if up == 2 else 2; sign = -1 if up == 2 else 1
    part = np.arange(len(v)); faces = np.split(np.where(ix < 0, -ix - 1, ix), np.where(ix < 0)[0][:-1] + 1)

    def root(i):
        while part[i] != i: part[i] = part[part[i]]; i = part[i]
        return i
    for f in faces:
        for i in f[1:]: part[root(i)] = root(f[0])
    strips = {}
    for i in range(len(v)): strips.setdefault(root(i), []).append(i)
    rnd = random.Random(4); done = 0
    for s in strips.values():
        p = v[s] / unit; low = p[p[:, up].argmin()]
        if low[front] * sign < .118 or low[up] > 1.832: continue
        top = p[p[:, up].argmax()]; far = np.linalg.norm(p - top, axis=1); t = far / far.max()
        keep = rnd.uniform(.5, .78); side = rnd.uniform(-.011, .011)
        q = top + (p - top) * (1 - (1 - keep) * t[:, None])
        q[:, 0] += side * t ** 1.5; q[:, front] += sign * .0015 * t
        v[s] = q * unit; done += 1
    print('loosened', done, 'of', len(strips)); assert 20 < done < 80
    store(b, hair['/Vertices'], v.reshape(-1)); open(dst, 'wb').write(b)


main(*sys.argv[1:])
