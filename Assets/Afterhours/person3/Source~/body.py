"""Turns the Rocketbox body (Male_Adult_18) into Candido's shape.

Only positions and normals of existing vertices change, so weights, bone names,
bind pose and UVs stay as they were. The source body wears its hood up and has no
skull behind the face, so the hood becomes the back of the head and the nape.
The ears are the one addition: new vertices, weighted to Bip01 Head, textured
from an unused corner of the head atlas.

    python body.py <source model.fbx> <output Candido.fbx>
"""
import sys

import numpy as np

import fbx
from mesh import Mesh

# Where the ears are unwrapped in the head atlas (u0, v0, u1, v1).
EAR_UV = (0.56, 0.035, 0.66, 0.205)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def weld(c):
    _, index, inverse = np.unique(np.round(c, 2), axis=0, return_index=True, return_inverse=True)
    return index, inverse.reshape(-1)


def islands(m):
    """Label per triangle of the UV island it belongs to."""
    parent = {}

    def find(x):
        while parent.setdefault(x, x) != x:
            parent[x] = parent[parent[x]]
            x = parent[x]
        return x

    keys = [[(int(m.tri[k, j]), tuple(m.uv[k, j].round(5))) for j in range(3)] for k in range(len(m.tri))]
    for t in keys:
        for v in t[1:]:
            parent[find(v)] = find(t[0])
    ids = {}
    return np.array([ids.setdefault(find(t[0]), len(ids)) for t in keys])


# Head and neck as cross sections: height, half width, back y, front y (cm).
SECTIONS = np.array([
    (146.0, 9.0, -8.6, 6.0), (151.0, 7.6, -7.8, 6.0), (153.5, 6.4, -6.9, 6.2),
    (157.0, 6.0, -6.1, 7.0), (160.0, 6.5, -6.5, 8.0), (163.0, 7.1, -8.0, 9.0),
    (167.0, 7.55, -9.2, 9.4), (171.0, 7.7, -9.6, 10.2), (175.0, 7.6, -8.9, 10.6),
    (178.0, 6.9, -7.5, 10.0), (181.0, 4.9, -4.8, 7.4), (182.6, 0.5, -0.5, 3.0)])
AXIS_Y = 1.0
# The face mesh's side edge: height and how far back it reaches.
EDGE_Z = [148.2, 149.5, 150.4, 151.7, 155.8, 157.9, 159.6, 160.9, 162.9, 165.1, 168.8, 171.3, 173.9, 175.6, 177.0]
EDGE_Y = [6.8, 3.4, 1.4, -1.3, -1.2, 0.3, 1.8, 2.7, 3.6, 3.8, 5.2, 8.5, 8.8, 10.4, 11.1]


def section(z):
    return [np.interp(z, SECTIONS[:, 0], SECTIONS[:, k]) for k in (1, 2, 3)]


def outside(p):
    """>1 when p is outside the head surface."""
    a, back, front = section(p[2])
    dy = p[1] - AXIS_Y
    b = front - AXIS_Y if dy > 0 else AXIS_Y - back
    if p[2] > SECTIONS[-1, 0]:
        return 2.0
    return np.hypot(p[0] / a, dy / b)


def project(p):
    """Move p onto the head surface: level with itself low down, radially on top."""
    centre = np.array([0.0, AXIS_Y, min(p[2], 171.0)])
    d = p - centre
    low, high = 0.02, 6.0
    for _ in range(30):
        mid = (low + high) / 2
        if outside(centre + mid * d) > 1:
            high = mid
        else:
            low = mid
    return centre + low * d


def nearest_on_loop(p, loop):
    a, b = loop, np.roll(loop, -1, 0)
    ab = b - a
    t = np.clip(((p - a) * ab).sum(1) / np.maximum((ab * ab).sum(1), 1e-9), 0, 1)
    q = a + ab * t[:, None]
    return q[np.argmin(((q - p) ** 2).sum(1))]


def boundary_loop(m, c, first, wid):
    """The open edge of the face and neck mesh, as an ordered ring of welded ids."""
    count = {}
    for k in np.where(m.tri_mat == 1)[0]:
        t = wid[m.tri[k]]
        for a, b in ((0, 1), (1, 2), (2, 0)):
            e = tuple(sorted((t[a], t[b])))
            count[e] = count.get(e, 0) + 1
    adjacent = {}
    for (a, b), n in count.items():
        if n == 1:
            adjacent.setdefault(a, []).append(b)
            adjacent.setdefault(b, []).append(a)
    seen, loops = set(), []
    for start in adjacent:
        if start in seen:
            continue
        ring = [start]
        seen.add(start)
        while True:
            step = [v for v in adjacent[ring[-1]] if v not in seen]
            if not step:
                break
            ring.append(step[0])
            seen.add(step[0])
        loops.append(ring)
    # The neck ring is the one that reaches the collar.
    return min(loops, key=lambda r: min(c[first[v], 2] for v in r))


def reshape_hood(m, c, first, wid, label, out):
    pos = c[first].copy()
    body = m.tri_mat == 0
    top = [k for k in np.unique(label[body]) if c[m.tri[label == k]].reshape(-1, 3)[:, 2].max() > 170]
    sizes = {k: (label == k).sum() for k in top}
    outer = max(top, key=sizes.get)
    linings = [k for k in top if k != outer]
    ring = boundary_loop(m, c, first, wid)
    loop = pos[ring]
    ringset = set(ring)

    def welded(mask):
        return set(wid[m.tri[mask]].ravel().tolist())

    hood = welded(label == outer)
    lining = welded(np.isin(label, linings)) - ringset
    others = welded(body & ~np.isin(label, top))

    # The rim: the three rows of the hood's island that run round the opening.
    uv, tri = m.uv[label == outer].reshape(-1, 2), m.tri[label == outer].reshape(-1)
    vmax = uv[:, 1].max()
    rim = set(wid[tri[uv[:, 1] > vmax - 0.0058]].tolist())
    # Front of the collar, where the rows slant away from the top of the island.
    rim |= {v for v in hood if pos[v, 1] > 6.3 and pos[v, 2] < 152}
    rim |= lining

    fixed, sewn = {}, {}
    # The rim and lining are sewn onto the face mesh's own edge: each of these
    # vertices is replaced, in the triangles, by the nearest one of that edge.
    for v in rim - ringset:
        sewn[v] = ring[int(np.argmin(((loop - nearest_on_loop(pos[v], loop)) ** 2).sum(1)))]
        fixed[v] = pos[sewn[v]]
    for v in hood & ringset:
        fixed[v] = pos[v]
    # Where the hood meets the sweatshirt: the base of the neck, set lower and closer.
    for v in hood & others:
        if v not in fixed:
            p = pos[v]
            fixed[v] = np.array([p[0] * 0.92, max(p[1], -7.4), p[2] - 1.0])
    # The midline down the back of the head.
    line = sorted((v for v in hood if abs(pos[v, 0]) < 0.3 and pos[v, 1] < 4 and v not in fixed),
                  key=lambda v: np.arctan2(pos[v, 2] - 165, 1 - pos[v, 1]))
    path = np.array([pos[v] for v in line])
    start = np.array([0, -7.4, 153.0])
    along = np.cumsum(np.linalg.norm(np.diff(np.vstack([start, path]), axis=0), axis=1))
    profile = np.array([(-7.4, 153.0), (-6.3, 156.5), (-6.4, 160), (-8.0, 163), (-9.2, 167),
                        (-9.6, 171), (-8.9, 175), (-7.5, 178), (-4.8, 181), (-1.5, 182.3), (1.5, 182.4)])
    ps = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(profile, axis=0), axis=1))])
    for v, s in zip(line, along / along[-1] * ps[-1]):
        fixed[v] = np.array([0, np.interp(s, ps, profile[:, 0]), np.interp(s, ps, profile[:, 1])])

    edges = {}
    for t in wid[m.tri[label == outer]]:
        for a, b in ((0, 1), (1, 2), (2, 0)):
            edges.setdefault(t[a], set()).add(t[b])
            edges.setdefault(t[b], set()).add(t[a])
    new = pos.copy()
    for v, p in fixed.items():
        new[v] = p
    free = [v for v in hood if v not in fixed and v not in ringset]
    for step in range(120):
        moved = new.copy()
        for v in free:
            moved[v] = np.mean([new[n] for n in edges[v]], axis=0)
            if step >= 20:
                moved[v] = project(moved[v])
        new = moved
    for v in free:
        new[v] = project(new[v])
    # Nothing of the old hood may stand in front of the face mesh's side edge.
    for v in hood - ringset - (hood & others):
        x, y, z = new[v]
        if abs(x) > 3 and z < 177 and y > np.interp(z, EDGE_Z, EDGE_Y) - .1:
            new[v] = (x * .975, np.interp(z, EDGE_Z, EDGE_Y) - .15, z)
    changed = hood | lining
    for i in range(len(c)):
        if wid[i] in changed and wid[i] not in ringset:
            out[i] = new[wid[i]]
    return sewn, hood | lining | ringset


def slim_torso(c, m, out, skip):
    """The sweatshirt is bulky; a ribbed tank top lies close to the body."""
    arm = m.weight("UpperArm", "Forearm", "Hand", "Finger")
    for i in range(len(c)):
        x, y, z = out[i]
        if i in skip or z < 91 or z > 157:
            continue
        sx = np.interp(z, [93, 100, 106, 118, 130, 140, 146, 152], [.865, .915, .905, .885, .93, .945, .95, .97])
        sy = np.interp(z, [93, 100, 106, 118, 130, 140, 146, 152], [.86, .915, .90, .885, .925, .93, .93, .96])
        keep = 1 - np.clip(arm[i] * 1.6, 0, 1)
        cy = -0.3
        out[i, 0] = x * (1 + (sx - 1) * keep)
        out[i, 1] = cy + (y - cy) * (1 + (sy - 1) * keep)
        # The hoodie's shoulders stand a little proud of real ones.
        out[i, 2] = z - 1.3 * smooth(140, 150, z) * smooth(6, 13, abs(x)) * (1 - smooth(24, 30, abs(x)))


def neck_base(out):
    """Straighten the side of the neck where the face mesh meets the old hood.

    The face mesh ends in a waist at mid neck and flares at its foot; the
    triangles sewn across that would stand off as thin flaps."""
    x, z = np.abs(out[:, 0]), out[:, 2]
    edge = np.interp(z, [150.4, 151.7, 153.3, 155.8, 157.9, 159.6, 160.9, 162.9], [8.6, 9.1, 7.1, 6.5, 6.4, 6.5, 6.7, 7.0])
    wanted = np.interp(z, [150.4, 151.7, 153.3, 155.8, 157.9, 159.6, 160.9, 162.9], [7.6, 7.35, 7.2, 7.12, 7.08, 7.06, 7.05, 7.05])
    amount = smooth(146.5, 150, z) * smooth(3.5, 6.0, x) * (1 - smooth(10, 14, x)) * (z < 163) * (out[:, 1] < 6)
    out[:, 0] *= 1 + (wanted / edge - 1) * amount


def smooth_normals(m, pos, soft):
    """One continuous set of normals over the face, hood and collar, whose seams were sewn anew.

    soft marks the vertices to redo; welding is by the new position."""
    _, wid = np.unique(np.round(pos / .12), axis=0, return_inverse=True)
    wid = wid.reshape(-1)
    tri = m.remap[wound(m)[0]]
    a, b, c = (pos[tri[:, i]] for i in range(3))
    face = np.cross(b - a, c - a)
    total = np.zeros((wid.max() + 1, 3))
    for i in range(3):
        np.add.at(total, wid[tri[:, i]], face)
    size = np.linalg.norm(total, axis=1)
    good = np.where(size[wid] > .02)[0]
    normal = total[wid]
    for v in np.where(soft & (size[wid] <= .02))[0]:
        normal[v] = total[wid[good[np.argmin(((pos[good] - pos[v]) ** 2).sum(1))]]]
    return normal / np.maximum(np.linalg.norm(normal, axis=1, keepdims=True), 1e-9)


def write_normals(m, world_normal, soft):
    node = m.geo.child("LayerElementNormal").child("Normals")
    normals = np.array(node.value()).reshape(-1, 3)
    local = world_normal @ m.matrix[:3, :3]
    local /= np.maximum(np.linalg.norm(local, axis=1, keepdims=True), 1e-9)
    for k in range(len(m.tri)):
        for j in range(3):
            v = m.remap[m.tri[k, j]]
            if soft[v] or v != m.tri[k, j]:
                normals[m.loop[k, j]] = local[v]
    node.props[0] = (node.props[0][0], normals.ravel().tolist(), node.props[0][2])


def turned(m, out):
    """Triangles of the old hood that folded over and now face into the neck."""
    tri = m.remap[m.tri]
    a, b, c = (out[tri[:, i]] for i in range(3))
    # Body coordinates are left-handed, so the outward cross product is reversed.
    normal = np.cross(c - a, b - a)
    centre = (a + b + c) / 3
    outward = centre - np.stack([0 * centre[:, 0], 0 * centre[:, 0] + AXIS_Y, np.minimum(centre[:, 2], 171)], 1)
    region = (m.tri_mat == 0) & (np.abs(out[m.tri][:, :, 0]).max(1) < 11) & (out[m.tri][:, :, 2].min(1) > 147.5)
    return region & ((normal * outward).sum(1) < 0)


def wound(m):
    """The triangles and their corner numbers, with the folded ones turned outward."""
    order = np.where(m.turn[:, None], [0, 2, 1], [0, 1, 2])
    return np.take_along_axis(m.tri, order, 1), np.take_along_axis(m.loop, order, 1)


def flaps(m, out):
    """Lining triangles left lying on top of the neck.

    All three corners are on the face mesh's edge and the triangle sits in front
    of it, so the face mesh is already underneath."""
    tri = m.remap[m.tri]
    on_edge = np.isin(tri, m.ring).all(1) & (m.tri_mat == 0)
    centre = out[tri].mean(1)
    edge = np.interp(centre[:, 2], EDGE_Z, EDGE_Y)
    return on_edge & (np.abs(centre[:, 0]) > 4.5) & (centre[:, 2] > 149) & (centre[:, 2] < 163) & (centre[:, 1] > edge + .3)


def sew(m):
    """Apply m.remap to the triangles and drop those that have closed up."""
    geo = m.geo
    index = geo.child("PolygonVertexIndex")
    keep, rows, new_index = [], [], []
    tri, corners = wound(m)
    for k in range(len(tri)):
        t = m.remap[tri[k]]
        if len(set(t.tolist())) != 3 or m.flap[k]:
            continue
        # The few triangles sewn across the face mesh's edge can lie at any
        # angle, so they get both sides: a culled one would leave a pinhole.
        sewn = m.tri_mat[k] == 0 and (m.turn[k] or (m.remap[tri[k]] != tri[k]).any())
        for order in ((0, 1, 2), (0, 2, 1))[:2 if sewn else 1]:
            v = t[list(order)]
            keep.append(k)
            rows.append(corners[k, list(order)])
            new_index += [int(v[0]), int(v[1]), ~int(v[2])]
    loops = np.concatenate(rows)

    def pick(node, width, rows):
        a = np.array(node.value()).reshape(-1, width)[rows]
        node.props[0] = (node.props[0][0], a.ravel().tolist(), node.props[0][2])

    index.props[0] = (index.props[0][0], new_index, index.props[0][2])
    ln = geo.child("LayerElementNormal")
    pick(ln.child("Normals"), 3, loops)
    if ln.child("NormalsW"):
        pick(ln.child("NormalsW"), 1, loops)
    pick(geo.child("LayerElementUV").child("UVIndex"), 1, loops)
    materials = geo.child("LayerElementMaterial").child("Materials")
    pick(materials, 1, m.tri_poly[keep])
    # Edge data lists the old polygons; readers rebuild it.
    geo.kids = [n for n in geo.kids if n.name not in ("Edges", "LayerElementVisibility")]
    for layer in geo.all("Layer"):
        layer.kids = [n for n in layer.kids if not (n.name == "LayerElement" and
                      n.child("Type").value() == b"LayerElementVisibility")]
    return len(m.tri) - len(set(keep))


def arm_axis(m, side):
    s, e, w = (m.body_coords(m.bone(f"Bip01 {side} {n}")[None])[0] for n in ("UpperArm", "Forearm", "Hand"))
    return s, e, w


# Radius of a lean, fit arm along the upper arm (0..1) and the forearm (1..2).
ARM_T = [-.4, 0, .12, .28, .5, .72, .9, 1.0, 1.14, 1.32, 1.55, 1.8, 1.95, 2.1]
ARM_R = [6.6, 6.2, 5.9, 5.05, 5.15, 4.7, 4.0, 3.95, 4.45, 4.4, 3.65, 2.85, 2.65, 2.65]


def arm_coords(p, s, e, w):
    """Parameter along the arm (0 shoulder, 1 elbow, 2 wrist), axis point, radial vector."""
    best = None
    for k, (a, b) in enumerate(((s, e), (e, w))):
        ab = b - a
        t = (p - a) @ ab / (ab @ ab)
        t = np.clip(t, -.6 if k == 0 else 0, 1 if k == 0 else 1.15)
        q = a + ab * t
        d = np.linalg.norm(p - q)
        if best is None or d < best[0]:
            best = (d, k + t, q, p - q)
    return best[1], best[2], best[3]


def bare_arms(m, c, first, wid, label, out):
    # Sleeve islands: those carried by the arm bones that are not hands.
    body = m.tri_mat == 0
    hand_w = m.weight("Finger")
    arm_w = m.weight("UpperArm", "Forearm", "Hand", "Finger")
    sleeves = []
    for k in np.unique(label[body]):
        verts = np.unique(m.tri[label == k])
        if arm_w[verts].mean() > .5 and hand_w[verts].max() < .05:
            sleeves.append(k)
    ids = set(wid[m.tri[np.isin(label, sleeves)]].ravel().tolist())
    pos = out[first].copy()
    new = pos.copy()
    info = {}
    for v in ids:
        side = "L" if pos[v, 0] > 0 else "R"
        s, e, w = arm_axis(m, side)
        t, q, radial = arm_coords(pos[v], s, e, w)
        r = np.linalg.norm(radial)
        if r < 1e-6:
            continue
        unit = radial / r
        target = np.interp(t, ARM_T, ARM_R)
        # A touch deeper than wide at the biceps, flatter at the wrist.
        axis = (e - s) / np.linalg.norm(e - s)
        front = np.array([0, 1.0, 0]) - axis * axis[1]
        front /= np.linalg.norm(front)
        shape = np.interp(t, [0, .5, 1, 1.4, 2], [0, .07, 0, .02, -.14])
        target *= 1 + shape * (2 * (unit @ front) ** 2 - 1)
        # Never wider than the sleeve was; fade in from the shoulder seam.
        amount = smooth(-.12, .26, t)
        goal = q + unit * min(r, target)
        new[v] = pos[v] + (goal - pos[v]) * amount
        info[v] = (t, side)
    for i in range(len(c)):
        if wid[i] in info:
            out[i] = new[wid[i]]
    return sleeves, info


def loose_jeans(m, c, out):
    legs = m.weight("Thigh", "Calf")
    for i in range(len(c)):
        x, y, z = c[i]
        if legs[i] < .3 or z > 92 or z < 9 or m_is_head[i]:
            continue
        side = "L" if x > 0 else "R"
        hip, knee, ankle = (m.body_coords(m.bone(f"Bip01 {side} {n}")[None])[0] for n in ("Thigh", "Calf", "Foot"))
        a, b = (hip, knee) if z > knee[2] else (knee, ankle)
        t = np.clip((z - b[2]) / (a[2] - b[2]), 0, 1)
        centre = b + (a - b) * t
        widen = np.interp(z, [9, 14, 30, 50, 75, 92], [0, .07, .10, .07, .025, 0])
        out[i, :2] = out[i, :2] + (out[i, :2] - centre[:2]) * widen


def ear(sign, base_index):
    """A low-poly ear: concentric rings in the side plane, standing off the skull."""
    n = 14
    rings = [(.30, .55), (.58, .50), (.82, 1.35), (1.0, 1.05), (.90, -.35)]
    centre = np.array([0.0, -0.9, 167.0])
    half_w, half_h, tilt = 1.75, 3.25, np.radians(-10)
    verts, uvs = [], []
    u0, v0, u1, v1 = EAR_UV

    def place(y, z, lift):
        a, back, _ = section(z)
        b = AXIS_Y - back
        skull = a * np.sqrt(max(0, 1 - ((y - AXIS_Y) / b) ** 2))
        return np.array([sign * (skull - .12 + lift), y, z])

    def add(f, angle, lift, shrink=1.0):
        ly = np.cos(angle) * half_w * f
        lz = np.sin(angle) * half_h * f
        if lz < 0:
            ly *= 1 + .28 * lz / half_h  # the lobe is narrower
        y = centre[1] + ly * np.cos(tilt) - lz * np.sin(tilt)
        z = centre[2] + ly * np.sin(tilt) + lz * np.cos(tilt)
        # The back edge stands further out than the front.
        verts.append(place(y, z, lift * (1 - .45 * np.cos(angle))))
        uvs.append((u0 + (u1 - u0) * (.5 + ly / (2 * half_w) * .92 * shrink),
                    v0 + (v1 - v0) * (.5 + lz / (2 * half_h) * .92 * shrink)))

    add(0, 0, .3)
    for f, lift in rings:
        for k in range(n):
            add(f, 2 * np.pi * k / n, lift)
    faces = []
    for k in range(n):
        faces.append((0, 1 + k, 1 + (k + 1) % n))
    for r in range(len(rings) - 1):
        a, b = 1 + r * n, 1 + (r + 1) * n
        for k in range(n):
            j = (k + 1) % n
            faces += [(a + k, b + k, b + j), (a + k, b + j, a + j)]
    verts = np.array(verts)
    faces = np.array(faces)
    # Wind outward. Body coordinates (left, forward, up) are left-handed, so the
    # test is the reverse of what it would be in the file's own space.
    a, b, d = (verts[faces[:, i]] for i in range(3))
    if (np.cross(b - a, d - a)[:n, 0].sum() * sign) > 0:
        faces = faces[:, ::-1]
    return verts, faces + base_index, np.array(uvs)


def add_ears(m, world):
    """Append both ears to the geometry and weight them to the head bone."""
    geo = m.geo
    inv = np.linalg.inv(m.matrix)
    vnode = geo.child("Vertices")
    count = len(vnode.value()) // 3
    verts, faces, uvs = [], [], []
    for sign in (1, -1):
        v, f, t = ear(sign, sum(len(x) for x in verts))
        verts.append(v)
        faces.append(f)
        uvs.append(t)
    verts, faces, uvs = np.vstack(verts), np.vstack(faces), np.vstack(uvs)
    w = world(verts)
    normals = np.zeros_like(w)
    a, b, d = (w[faces[:, i]] for i in range(3))
    face_n = np.cross(b - a, d - a)
    for i in range(3):
        np.add.at(normals, faces[:, i], face_n)
    normals /= np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-9)

    def grow(node, values):
        node.props[0] = (node.props[0][0], list(node.value()) + values, node.props[0][2])

    local = w @ inv[:3, :3].T + inv[:3, 3]
    grow(vnode, local.ravel().tolist())
    idx = []
    for f in faces:
        idx += [int(f[0]) + count, int(f[1]) + count, ~(int(f[2]) + count)]
    grow(geo.child("PolygonVertexIndex"), idx)
    nl = normals @ m.matrix[:3, :3]
    nl /= np.linalg.norm(nl, axis=1, keepdims=True)
    ln = geo.child("LayerElementNormal")
    grow(ln.child("Normals"), nl[faces.ravel()].ravel().tolist())
    if ln.child("NormalsW"):
        grow(ln.child("NormalsW"), [1.0] * faces.size)
    luv = geo.child("LayerElementUV")
    base = len(luv.child("UV").value()) // 2
    grow(luv.child("UV"), uvs.ravel().tolist())
    grow(luv.child("UVIndex"), (faces.ravel() + base).tolist())
    grow(geo.child("LayerElementMaterial").child("Materials"), [1] * len(faces))
    # Skin: full weight on the head bone.
    objects = next(n for n in m.roots if n.name == "Objects")
    links = next(n for n in m.roots if n.name == "Connections")
    names = {n.props[0][1]: n.props[1][1].split(b"\x00")[0].decode() for n in objects.kids}
    for cl in (n for n in objects.all("Deformer") if n.props[2][1] == b"Cluster"):
        bone = next((names.get(c.props[1][1]) for c in links.all("C")
                     if c.props[2][1] == cl.props[0][1] and c.props[1][1] in names), None)
        if bone == "Bip01 Head":
            grow(cl.child("Indexes"), list(range(count, count + len(w))))
            grow(cl.child("Weights"), [1.0] * len(w))
            return
    raise RuntimeError("no head cluster")


def build(source):
    global m_is_head
    m = Mesh(source)
    c = m.body_coords()
    first, wid = weld(c)
    label = islands(m)
    out = c.copy()
    m_is_head = np.zeros(len(c), bool)
    m_is_head[np.unique(m.tri[m.tri_mat == 1])] = True
    sewn, head_ids = reshape_hood(m, c, first, wid, label, out)
    # The hood and collar are already where they belong: slimming must not pull
    # them away from the face they are sewn to.
    skip = set(np.where(m_is_head | np.isin(wid, list(head_ids)) | (c[:, 2] > 156))[0].tolist())
    slim_torso(c, m, out, skip)
    sleeves, _ = bare_arms(m, c, first, wid, label, out)
    loose_jeans(m, c, out)
    neck_base(out)
    # Which vertex each vertex's triangles should use.
    remap = np.arange(len(c))
    face_vertex = {}
    for v in np.unique(m.tri[m.tri_mat == 1]):
        face_vertex.setdefault(wid[v], v)
    for i in range(len(c)):
        if wid[i] in sewn:
            remap[i] = face_vertex[sewn[wid[i]]]
    m.remap = remap
    m.ring = [face_vertex[w] for w in set(sewn.values())] + \
        [face_vertex[w] for w in boundary_loop(m, c, first, wid) if w not in set(sewn.values())]
    up, fwd, left = m.axes()
    floor = (m.pos @ up).min()

    def world(p):
        return p[:, :1] * left + p[:, 1:2] * fwd + (p[:, 2:] + floor) * up

    return m, c, out, world


if __name__ == "__main__":
    m, c, out, world = build(sys.argv[1])
    pos = world(out)
    m.save(sys.argv[2], pos)
    m.turn = turned(m, out)
    m.flap = flaps(m, out)
    # Redo the normals wherever the hood became head, and on the neck below the jaw.
    moved = np.linalg.norm(out - c, axis=1) > 1e-3
    soft = (moved & (c[:, 2] > 144) & (np.abs(c[:, 0]) < 14)) | (m_is_head & (c[:, 2] < 156))
    first, wid = weld(c)
    ring = set(boundary_loop(m, c, first, wid))
    soft |= np.isin(wid, list(ring))
    soft[np.unique(m.remap[m.tri[(m.tri_mat == 0)][(m.remap != np.arange(len(c)))[m.tri[m.tri_mat == 0]].any(1)]])] = True
    write_normals(m, smooth_normals(m, pos, soft), soft)
    dropped = sew(m)
    add_ears(m, world)
    fbx.write(sys.argv[2], m.version, m.roots, m.tail)
    print("wrote", sys.argv[2], "moved", int((np.linalg.norm(out - c, axis=1) > 1e-3).sum()), "of", len(c), "- sewn", int((m.remap != np.arange(len(c))).sum()), "closed triangles", dropped, "turned", int(m.turn.sum()))
