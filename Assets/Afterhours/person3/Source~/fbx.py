"""Minimal binary FBX reader/writer (versions < 7500).

Candido's mesh is made by editing vertex positions and normals inside the source
FBX, so the rig, bind pose, weights, bone names and UVs stay as they were."""
import struct
import zlib

MAGIC = b"Kaydara FBX Binary  \x00\x1a\x00"
SCALARS = {"Y": "h", "C": "B", "I": "i", "F": "f", "D": "d", "L": "q"}
ARRAYS = {"f": "f", "d": "d", "l": "q", "i": "i", "b": "B"}


class Node:
    def __init__(self, name, props, kids, block):
        self.name, self.props, self.kids, self.block = name, props, kids, block

    def child(self, name):
        return next((k for k in self.kids if k.name == name), None)

    def all(self, name):
        return [k for k in self.kids if k.name == name]

    def value(self):
        return self.props[0][1]


def _node(data, pos):
    end, count, length, size = struct.unpack_from("<IIIB", data, pos)
    if end == 0:
        return None, pos + 13
    name = data[pos + 13:pos + 13 + size].decode("latin1")
    pos += 13 + size
    stop = pos + length
    props = []
    for _ in range(count):
        kind = chr(data[pos])
        pos += 1
        if kind in SCALARS:
            fmt = "<" + SCALARS[kind]
            props.append((kind, struct.unpack_from(fmt, data, pos)[0]))
            pos += struct.calcsize(fmt)
        elif kind in ARRAYS:
            n, packed, clen = struct.unpack_from("<III", data, pos)
            pos += 12
            raw = data[pos:pos + clen]
            pos += clen
            if packed:
                raw = zlib.decompress(raw)
            props.append((kind, list(struct.unpack("<%d%s" % (n, ARRAYS[kind]), raw)), packed))
        else:  # S and R
            n = struct.unpack_from("<I", data, pos)[0]
            props.append((kind, data[pos + 4:pos + 4 + n]))
            pos += 4 + n
    assert pos == stop, name
    kids = []
    block = pos < end
    while pos < end:
        kid, pos = _node(data, pos)
        if kid is None:
            break
        kids.append(kid)
    return Node(name, props, kids, block), end


def read(path):
    data = open(path, "rb").read()
    assert data.startswith(MAGIC)
    version = struct.unpack_from("<I", data, 23)[0]
    assert version < 7500
    pos, roots = 27, []
    while True:
        node, pos = _node(data, pos)
        if node is None:
            break
        roots.append(node)
    return version, roots, data[pos:]


def _write(node, out, base):
    start = base + len(out)
    body = bytearray()
    for prop in node.props:
        kind = prop[0]
        body += kind.encode()
        if kind in SCALARS:
            body += struct.pack("<" + SCALARS[kind], prop[1])
        elif kind in ARRAYS:
            raw = struct.pack("<%d%s" % (len(prop[1]), ARRAYS[kind]), *prop[1])
            if prop[2]:
                raw = zlib.compress(raw)
            body += struct.pack("<III", len(prop[1]), prop[2], len(raw)) + raw
        else:
            body += struct.pack("<I", len(prop[1])) + prop[1]
    name = node.name.encode("latin1")
    head = 13 + len(name)
    kids = bytearray()
    for kid in node.kids:
        _write(kid, kids, start + head + len(body))
    if node.block:
        kids += b"\x00" * 13
    end = start + head + len(body) + len(kids)
    out += struct.pack("<IIIB", end, len(node.props), len(body), len(name)) + name + body + kids


def write(path, version, roots, tail):
    out = bytearray(MAGIC + struct.pack("<I", version))
    for node in roots:
        _write(node, out, 0)
    out += b"\x00" * 13
    # Footer: 16 byte id, zeros to a 16 byte boundary, version, 120 zeros, magic.
    foot_id, magic = tail[:16], tail[-16:]
    out += foot_id + b"\x00" * 4
    out += b"\x00" * ((-len(out)) % 16 or 16)
    out += struct.pack("<I", version) + b"\x00" * 120 + magic
    open(path, "wb").write(bytes(out))
