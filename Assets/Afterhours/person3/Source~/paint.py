"""Paints Candido's textures.

Every texel of both atlases is given its place on the reshaped body, and colour
is decided from that place, so skin, hair, cloth and the chain run across UV
seams and across the two materials without a step.

    python paint.py <Folk9/People/p09> <Afterhours/person3>
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

import body as shape
from mesh import Mesh


smooth = shape.smooth


def lerp(a, b, t):
    return a + (b - a) * t[..., None]


# ------------------------------------------------------------------ noise
def _hash(i, j, k, seed):
    h = (i * 374761393 + j * 668265263 + k * 1440662683 + seed * 1274126177) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1103515245) & 0xFFFFFFFF
    return ((h ^ (h >> 16)) & 0xFFFF) / 65535.0


def noise(p, scale, seed=0):
    """Value noise in -1..1 over 3D points (cm); scale is the cell size in cm."""
    q = p / np.asarray(scale, float) + 512.0
    i = np.floor(q).astype(np.int64)
    f = q - i
    f = f * f * (3 - 2 * f)
    out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[..., 0] if dx else 1 - f[..., 0]) * (f[..., 1] if dy else 1 - f[..., 1]) * \
                    (f[..., 2] if dz else 1 - f[..., 2])
                out = out + w * _hash(i[..., 0] + dx, i[..., 1] + dy, i[..., 2] + dz, seed)
    return out * 2 - 1


# ------------------------------------------------------------------ atlas
def raster(uv, attrs, size):
    """Interpolate per-corner attributes (n,3,k) over UV triangles; returns image, mask, triangle ids."""
    out = np.zeros((size, size, attrs.shape[-1]))
    ids = -np.ones((size, size), int)
    for t in range(len(uv)):
        p = np.stack([uv[t, :, 0] * size - .5, (1 - uv[t, :, 1]) * size - .5], -1)
        lo = np.maximum(np.floor(p.min(0) - 1), 0).astype(int)
        hi = np.minimum(np.ceil(p.max(0) + 1), size - 1).astype(int)
        if (hi < lo).any():
            continue
        xs, ys = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1))
        a, b, c = p
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(den) < 1e-9:
            continue
        w0 = ((b[1] - c[1]) * (xs - c[0]) + (c[0] - b[0]) * (ys - c[1])) / den
        w1 = ((c[1] - a[1]) * (xs - c[0]) + (a[0] - c[0]) * (ys - c[1])) / den
        w = np.stack([w0, w1, 1 - w0 - w1], -1)
        inside = (w > -0.02).all(-1)
        out[ys[inside], xs[inside]] = w[inside] @ attrs[t]
        ids[ys[inside], xs[inside]] = t
    return out, ids >= 0, ids


def dilate(img, mask, steps=12):
    img, mask = img.copy(), mask.copy()
    for _ in range(steps):
        for shift, axis in ((1, 0), (-1, 0), (1, 1), (-1, 1)):
            m = np.roll(mask, shift, axis) & ~mask
            img[m] = np.roll(img, shift, axis)[m]
            mask |= m
    return img


def resize(a, size):
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    return np.array(im.resize((size, size), Image.LANCZOS), float)


def sample(img, uv):
    h, w = img.shape[:2]
    x = np.clip((uv[:, 0] * w).astype(int), 0, w - 1)
    y = np.clip(((1 - uv[:, 1]) * h).astype(int), 0, h - 1)
    return img[y, x]


def normal_from_height(height, pos, mask, base):
    """DirectX-style normal map (as the Rocketbox sources are) from a height field in cm."""
    def step(axis):
        d = np.linalg.norm(np.roll(pos, -1, axis) - np.roll(pos, 1, axis), axis=-1) / 2
        ok = mask & np.roll(mask, 1, axis) & np.roll(mask, -1, axis) & (d > 1e-4) & (d < 1.0)
        dh = (np.roll(height, -1, axis) - np.roll(height, 1, axis)) / 2
        return np.where(ok, dh / np.maximum(d, .03), 0)

    n = np.stack([-step(1), -step(0), np.ones_like(height)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    out = (n * .5 + .5) * 255
    return np.where((mask & (base > -1))[..., None], out, 0)


# ------------------------------------------------------------------ parts
SKIN_DARK = np.array([66, 40, 30.])
HAIR = np.array([17, 13, 11.])


class Painter:
    def __init__(self, source, out):
        self.source, self.out = Path(source), Path(out)
        m, c, new, _ = shape.build(str(self.source / "model.fbx"))
        self.m, self.c, self.new = m, c, new
        first, wid = shape.weld(c)
        self.first, self.wid = first, wid
        self.label = shape.islands(m)
        self.head_tex = self.load("head_color")
        ring = shape.boundary_loop(m, c, first, wid)
        self.ring_pos = new[first][ring]
        self.tone = self.ring_tones(ring)

    def load(self, name):
        return np.array(Image.open(self.source / f"{name}.png").convert("RGB"), float)

    def ring_tones(self, ring):
        """Skin colour just inside the face mesh's edge, one per ring vertex."""
        m, wid = self.m, self.wid
        head = np.where(m.tri_mat == 1)[0]
        where = {}
        for k in head:
            for j in range(3):
                where.setdefault(wid[m.tri[k, j]], (k, j))
        centre = np.array([.5, .56])
        tones = []
        for v in ring:
            k, j = where[v]
            uv = m.uv[k, j]
            pts = np.array([uv + (centre - uv) * f for f in (.14, .17, .20, .23)])
            tones.append(np.median(sample(self.head_tex, pts), axis=0))
        tones = np.array(tones)
        # Drop the white collar and the painted hair from the samples.
        good = (tones.sum(1) > 90) & (tones[:, 0] < 135) & (tones[:, 0] > tones[:, 2] * 1.25)
        tones[~good] = np.median(tones[good], axis=0)
        return (tones + np.roll(tones, 1, 0) + np.roll(tones, -1, 0)) / 3

    def skin(self, p):
        """Skin colour at p: the face's edge colours nearby, one even tone further away."""
        flat = p.reshape(-1, 3)
        col = np.zeros_like(flat)
        near = np.zeros(len(flat))
        for s in range(0, len(flat), 200000):
            d = np.linalg.norm(flat[s:s + 200000, None] - self.ring_pos[None], axis=2)
            w = 1 / (d + .6) ** 4
            col[s:s + 200000] = (w @ self.tone) / w.sum(1, keepdims=True)
            near[s:s + 200000] = 1 - smooth(1.0, 9.0, d.min(1))
        base = np.median(self.tone, axis=0) * np.array([1.12, 1.10, 1.08])
        rgb = lerp(np.broadcast_to(base, flat.shape), col, near).reshape(p.shape)
        blotch = noise(p, 2.8, 1) * .06 + noise(p, .8, 2) * .045 + noise(p, .22, 3) * .05
        rgb = rgb * (1 + blotch[..., None])
        rgb[..., 0] *= 1 + noise(p, 4.5, 4) * .035
        return rgb

    def anatomy(self, p, rgb):
        """Soft shading that reads as collar bones, chest, armpit and arm muscle."""
        x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]
        front = smooth(0, 3, y)
        bone = 146.6 + .10 * (x - 8)
        inx = smooth(1.5, 3.5, x) * (1 - smooth(12, 16, x)) * front
        shade = 1 + .10 * np.exp(-((z - bone) / .7) ** 2) * inx - .13 * np.exp(-((z - bone + 1.8) / 1.1) ** 2) * inx
        shade -= .10 * np.exp(-(p[..., 0] / .8) ** 2) * np.exp(-((z - 137) / 6) ** 2) * front
        shade -= .09 * np.exp(-(p[..., 0] / 1.1) ** 2) * np.exp(-((z - 148.5) / 1.3) ** 2) * front
        shade -= .16 * np.exp(-((x - 16.5) / 2.6) ** 2 - ((z - 132) / 4) ** 2)
        shade -= .05 * np.exp(-((p[..., 0]) / .7) ** 2) * (1 - front) * smooth(128, 136, z) * (1 - smooth(148, 152, z))
        return rgb * shade[..., None]

    def hair(self, p, rgb):
        """Very short hair with a low fade, over whatever is underneath."""
        x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]
        theta = np.degrees(np.arctan2(x, y - shape.AXIS_Y))
        # Height of the hairline round the head: forehead, temple, sideburn, over the ear, nape.
        line = np.interp(theta, [0, 25, 42, 52, 64, 71, 76, 84, 92, 104, 112, 135, 180],
                         [176.6, 176.5, 176.3, 173.6, 172.4, 166.5, 167.0, 171.2, 171.6, 170.2, 165.0, 161.0, 160.0])
        d = z - line + noise(p, .9, 11) * .35 + noise(p, .3, 12) * .2
        edge = smooth(-.25, .45, d)
        # Fade: skin shows through more towards the edge at the sides and back.
        side = smooth(45, 80, theta)
        full = smooth(0, 1.2 + 9.5 * side, d)
        density = edge * (1 - side * .72 * (1 - full))
        speckle = noise(p, .16, 13) * .55 + noise(p, .34, 14) * .25
        density = np.clip(density * (.93 + speckle * .55) * (1 - .12 * side), 0, 1) * (z > 156)
        hair = HAIR * (1 + noise(p, .25, 15)[..., None] * .45 + noise(p, 1.6, 16)[..., None] * .18)
        self.hair_mask = density
        return lerp(rgb, hair, density)

    def stubble(self, p, rgb):
        x, y, z = p[..., 0], p[..., 1], p[..., 2]
        ax = np.abs(x)
        front = smooth(6, 9, y)
        lip_top = 163.25 - .10 * ax ** 1.6
        moustache = np.exp(-((z - lip_top) / .48) ** 2) * (1 - smooth(2.3, 3.2, ax)) * front
        moustache *= 1 - .55 * np.exp(-(x / .3) ** 2)
        chin = np.exp(-((z - 157.9) / 1.35) ** 2) * (1 - smooth(1.8, 3.8, ax)) * smooth(5, 8, y)
        soul = np.exp(-((z - 159.6) / .55) ** 2 - (x / .9) ** 2) * front
        jawline = np.interp(ax, [0, 2.5, 4.5, 6.0, 7.2], [157.2, 157.6, 158.8, 161.2, 165])
        jaw = np.exp(-((z - jawline) / 1.5) ** 2) * smooth(-.5, 3, y)
        amount = np.clip(moustache * .72 + chin * .66 + soul * .6 + jaw * .30, 0, .85)
        grain = np.clip(.75 + noise(p, .17, 21) * .75, 0, 1.3)
        return lerp(rgb, np.broadcast_to(HAIR + [6, 3, 2], p.shape), np.clip(amount * grain, 0, .9))

    def chain(self, p, rgb):
        """A thin plain chain: a shallow curve on the chest, round to the nape."""
        x, y, z = p[..., 0], p[..., 1], p[..., 2]
        ax = np.abs(x)
        line = 142.6 + 9.6 * np.clip(ax / 7.6, 0, 1.4) ** 2.1
        front = np.abs(z - line) / np.sqrt(1 + (2.6 * np.clip(ax / 7.6, 0, 1.4) ** 1.1) ** 2)
        back = np.abs(z - (153.2 - .7 * (1 - np.clip(ax / 8, 0, 1))))
        side = smooth(-2.0, 1.0, y)
        d = front * side + back * (1 - side)
        on = (1 - smooth(.11, .23, d)) * (ax < 8.6) * (z < 155) * (z > 140)
        link = .5 + .5 * np.sin((ax + z) * 2 * np.pi / .42)
        metal = np.array([188, 170, 132.]) * (.62 + .55 * link)[..., None]
        shadow = (1 - smooth(.15, .6, np.abs(d - .25))) * (ax < 8.6) * (z < 155) * (z > 140)
        rgb = rgb * (1 - .22 * shadow * (1 - on))[..., None]
        self.chain_mask = on
        self.chain_height = on * (.09 + .05 * link)
        return lerp(rgb, metal, on)

    # -------------------------------------------------------------- head
    def head(self, size):
        m = self.m
        sel = np.where(m.tri_mat == 1)[0]
        ears = shape.EAR_UV
        attrs = self.new[m.tri[sel]]
        uv = m.uv[sel]
        ear_uv, ear_attr = [], []
        v, f, t = shape.ear(1, 0)
        for face in f:
            ear_uv.append(t[face])
            ear_attr.append(v[face])
        uv = np.concatenate([uv, np.array(ear_uv)])
        attrs = np.concatenate([attrs, np.array(ear_attr)])
        pos, mask, ids = raster(uv, attrs, size)
        base = resize(self.head_tex, size)
        is_ear = ids >= len(sel)
        # Skin regions of the face mesh; eyes and mouth keep their own texels.
        # Eyes, teeth and tongue are the small islands low on the left.
        inner = np.array([(u[:, 0].max() < .15 and u[:, 1].max() < .42) or (u[:, 0].max() < .37 and u[:, 1].max() < .2)
                          for u in uv])
        keep = mask & inner[np.maximum(ids, 0)]
        face = mask & ~is_ear & ~keep
        p = pos
        skin = self.anatomy(p, self.skin(p))
        # Repaint the lower neck and the old white collar; keep the face's own detail.
        x, y, z = p[..., 0], p[..., 1], p[..., 2]
        ring_d = np.full(z.shape, 99.0)
        idx = np.where(face)
        d = np.linalg.norm(p[idx][:, None] - self.ring_pos[None], axis=2).min(1)
        ring_d[idx] = d
        white = smooth(95, 135, base.min(-1)) * (z < 156)
        repaint = np.clip(np.maximum.reduce([1 - smooth(.6, 3.6, ring_d), 1 - smooth(150.5, 155.5, z), white]), 0, 1)
        repaint = np.where(face, repaint, 0)
        rgb = lerp(base, skin, repaint)
        rgb = np.where(face[..., None], self.hair(p, rgb), rgb)
        hair_mask = np.where(face, self.hair_mask, 0)
        rgb = np.where(face[..., None], self.stubble(p, rgb), rgb)
        rgb = np.where(face[..., None], self.chain(p, rgb), rgb)
        chain = np.where(face, self.chain_mask, 0)
        height = np.where(face, self.chain_height, 0)
        # Ears: darker bowl, lit rim, a fold between.
        ly = (p[..., 1] + .9) / 1.75
        lz = (p[..., 2] - 167.0) / 3.25
        r = np.hypot(ly + .08, lz)
        ear = self.skin(p) * np.array([1.06, 1.0, .98])
        shade = 1 + .16 * np.exp(-((r - .86) / .12) ** 2) - .20 * np.exp(-((r - .63) / .1) ** 2) \
            - .42 * np.exp(-(((ly - .08) / .28) ** 2 + ((lz + .05) / .25) ** 2))
        rgb = np.where(is_ear[..., None], ear * shade[..., None], rgb)
        rgb = np.where(mask[..., None], rgb, base)

        # Grow the painted islands a few pixels over their old padding.
        grown = dilate(rgb, mask & ~keep, 10)
        color = np.where(keep[..., None], base, grown)

        normal = self.load("head_normal")
        normal = resize(normal, size)
        flat = np.broadcast_to(np.array([128, 128, 255.]), normal.shape)
        bumps = normal_from_height(height + np.where(face, noise(p, .2, 31) * .006, 0), pos, face, np.zeros(z.shape))
        over = np.clip(np.maximum.reduce([np.where(face, repaint, 0), hair_mask, chain]), 0, 1)
        normal = lerp(normal, np.where(face[..., None], bumps, flat), over)
        normal = np.where(is_ear[..., None], flat, normal)
        normal = np.where((keep | (~mask))[..., None], resize(self.load("head_normal"), size), normal)
        normal = np.where(is_ear[..., None], flat, normal)

        spec = resize(np.array(Image.open(self.source / "head_mask.png").convert("RGB"), float), size)[..., 0]
        skin_spec = float(np.median(spec[face & (z > 162) & (y > 8)]))
        spec = np.where(repaint > 0, spec + (skin_spec * .8 - spec) * repaint, spec)
        spec = spec * (1 - hair_mask) + 22 * hair_mask
        spec = spec * (1 - chain) + 215 * chain
        spec = np.where(is_ear, skin_spec * .7, spec)
        self.skin_spec = skin_spec
        return color, normal, spec

    # -------------------------------------------------------------- body
    def classes(self):
        """A part name per body triangle, decided per UV island."""
        m, c = self.m, self.c
        finger = m.weight("Finger")
        arm = m.weight("UpperArm", "Forearm", "Hand", "Finger")
        out = np.array(["torso"] * len(m.tri), dtype=object)
        out[m.tri_mat == 1] = "head"
        body = m.tri_mat == 0
        tops = [k for k in np.unique(self.label[body])
                if c[m.tri[self.label == k]].reshape(-1, 3)[:, 2].max() > 170]
        for k in np.unique(self.label[body]):
            s = self.label == k
            verts = np.unique(m.tri[s])
            high = c[verts, 2].max()
            if k in tops:
                part = "hood"
            elif finger[verts].mean() > .2:
                part = "hand"
            elif arm[verts].mean() > .5:
                part = "arm"
            elif high < 22:
                part = "boot"
            elif high < 112:
                part = "legs"
            else:
                part = "torso"
            out[s] = part
        return out

    def tank(self, p):
        """Signed distance in cm inside the tank top's edge (negative is bare skin)."""
        x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]
        front = smooth(-2.5, 2.5, y)
        t = np.clip((x - 1.0) / 6.6, 0, 1)
        neck_front = 137.6 + 9.0 * t ** 2.4
        neck_back = 145.0 + 4.0 * t ** 2
        neck = neck_back + (neck_front - neck_back) * front
        below = neck - z
        # Straps: between their inner and outer edge the cloth carries on over the shoulder.
        strap = np.minimum(np.minimum(x - 7.0, 11.4 - x), 152.0 - z)
        neckline = np.maximum(below, strap)
        neckline = np.minimum(neckline, 152.0 - z)
        side = np.interp(z, [90, 126, 130, 134, 138, 142, 150, 160], [30, 22, 17.0, 13.8, 12.2, 11.6, 11.4, 11.4])
        arm = side - x
        return np.minimum(neckline, arm)

    def body(self, size):
        m = self.m
        sel = np.where(m.tri_mat == 0)[0]
        attrs = np.concatenate([self.new[m.tri[sel]], self.c[m.tri[sel]]], axis=-1)
        both, mask, ids = raster(m.uv[sel], attrs, size)
        pos, old = both[..., :3], both[..., 3:]
        cls = self.classes()[sel]
        part = np.where(mask, cls[np.maximum(ids, 0)], "")
        src = resize(self.load("body_color"), size)
        lum = src @ np.array([.3, .59, .11])
        small = Image.fromarray(np.clip(lum, 0, 255).astype(np.uint8)).resize((size // 24, size // 24), Image.BOX)
        broad = np.array(small.resize((size, size), Image.BICUBIC), float)
        detail = lum - broad

        x, y, z = pos[..., 0], pos[..., 1], pos[..., 2]
        ax = np.abs(x)
        rgb = np.zeros_like(src)
        height = np.zeros(z.shape)
        spec = np.zeros(z.shape)

        # Skin: arms, shoulders, chest above the tank, nape, scalp.
        skin = self.anatomy(pos, self.skin(pos))
        arm = part == "arm"
        t_arm = np.zeros(z.shape)
        front_dir = np.zeros(z.shape)
        for side, sign in (("L", 1), ("R", -1)):
            s, e, w = shape.arm_axis(m, side)
            where = arm & (np.sign(x) == sign)
            pts = pos[where]
            best_d = np.full(len(pts), 1e9)
            best_t = np.zeros(len(pts))
            best_u = np.zeros((len(pts), 3))
            for k, (a, b) in enumerate(((s, e), (e, w))):
                ab = b - a
                t = np.clip((pts - a) @ ab / (ab @ ab), -.6 if k == 0 else 0, 1 if k == 0 else 1.15)
                d = pts - (a + ab * t[:, None])
                length = np.linalg.norm(d, axis=1)
                use = length < best_d
                best_d[use], best_t[use] = length[use], k + t[use]
                best_u[use] = d[use] / np.maximum(length[use, None], 1e-6)
            t_arm[where] = best_t
            front_dir[where] = best_u[:, 1]
        muscle = 1 + .10 * np.exp(-((t_arm - .17) / .16) ** 2) - .10 * np.exp(-((t_arm - .37) / .07) ** 2) \
            + .07 * np.exp(-((t_arm - .58) / .2) ** 2) * np.clip(front_dir, 0, 1) \
            - .14 * np.exp(-((t_arm - 1.0) / .09) ** 2) + .05 * np.exp(-((t_arm - 1.25) / .2) ** 2) \
            - .07 * np.exp(-((t_arm - 1.96) / .05) ** 2)
        arm_skin = skin * np.where(arm, muscle, 1)[..., None]
        arm_skin = arm_skin * (1 + noise(pos, [.14, .14, .5], 41) * .05)[..., None]
        # Ease the forearm into the colour of the hands.
        hand = part == "hand"
        arm_tone = np.median(arm_skin[arm], axis=0)
        hand_src = src * (arm_tone / np.median(src[hand], axis=0)) ** .7
        wrist = smooth(1.6, 2.02, t_arm) * arm
        arm_skin = lerp(arm_skin, np.broadcast_to(np.median(hand_src[hand], axis=0), pos.shape)
                        * (arm_skin / np.maximum(arm_tone, 1)), wrist * .7)
        skin = np.where(arm[..., None], arm_skin, skin)
        skin_spec = self.skin_spec * .8
        rgb = np.where(mask[..., None], skin, rgb)
        spec[mask] = skin_spec
        height = np.where(mask, noise(pos, .25, 42) * .008 + noise(pos, 1.3, 43) * .015, 0)

        # Head: hair on the scalp, and the chain where it passes the nape.
        hood = part == "hood"
        haired = self.hair(pos, rgb)
        rgb = np.where(hood[..., None], haired, rgb)
        hair_mask = np.where(hood, self.hair_mask, 0)
        spec = spec * (1 - hair_mask) + 22 * hair_mask
        rgb = np.where(hood[..., None], self.stubble(pos, rgb), rgb)

        # Tank top.
        upper = (part == "torso") | hood
        d = self.tank(pos)
        cloth = smooth(-.12, .12, d) * upper * (z > 99)
        angle = np.arctan2(x, y + .3)
        round_cm = angle * 14.0
        rib = np.sin(round_cm * 2 * np.pi / .62 + noise(pos, 3.0, 51) * 1.3)
        waist = np.exp(-((z - 108) / 7.5) ** 2)
        crease = noise(pos, [6.5, 6.5, 1.7], 52) * (.35 + waist) + noise(pos, [3.0, 3.0, 1.0], 53) * waist * .6
        pull = noise(np.stack([x * .7 + z * .7, y, z * .7 - x * .7], -1), [9, 9, 2.2], 54) * \
            np.exp(-((z - 130) / 9) ** 2) * smooth(6, 13, ax)
        folds = crease * .28 + pull * .22
        white = np.array([214, 211, 203.])
        weave = 1 + rib * .030 + noise(pos, .2, 55) * .025 + folds * .22 + noise(pos, 9, 56) * .03
        under = 1 - .16 * np.exp(-((ax - 15.5) / 3) ** 2 - ((z - 127) / 6) ** 2) - .10 * smooth(103.5, 99.5, z)
        under -= .06 * np.exp(-((z - 126.5) / 2.0) ** 2) * smooth(-1, 3, y) * (1 - smooth(9, 14, ax))
        tank = white * (weave * under)[..., None]
        binding = (1 - smooth(.75, 1.05, d)) * smooth(-.12, .12, d)
        tank = tank * (1 - .07 * binding - .20 * np.exp(-((d - .95) / .14) ** 2) - .10 * np.exp(-((d - .08) / .12) ** 2))[..., None]
        # The shadow the hem casts on the skin.
        shadow = np.exp(-((d + .35) / .3) ** 2) * upper * (z > 99) * (1 - cloth)
        rgb = rgb * (1 - .25 * shadow)[..., None]
        rgb = lerp(rgb, tank, cloth)
        height = height * (1 - cloth) + cloth * (.17 + rib * .035 + folds * .55 + binding * .10)
        spec = spec * (1 - cloth) + 24 * cloth

        rgb = np.where(upper[..., None], self.chain(pos, rgb), rgb)
        chain = np.where(upper, self.chain_mask, 0)
        height += np.where(upper, self.chain_height, 0)
        spec = spec * (1 - chain) + 215 * chain

        # Jeans, over the trousers and the hem of what was a sweatshirt.
        waistline = 101.6 - 1.3 * smooth(-4, 6, y)
        jeans = (part == "legs") | ((part == "torso") & (z < waistline))
        denim = np.array([66, 96, 136.])
        twill = noise(np.stack([x + z, y + z, z - x - y], -1), [.22, .22, 1.4], 61)
        fade = np.exp(-((z - 66) / 16) ** 2) * smooth(2, 7, y) * np.exp(-((ax - 10) / 5) ** 2) * .55 \
            + np.exp(-((z - 87) / 7) ** 2) * smooth(2, 7, -y) * np.exp(-((ax - 8) / 5) ** 2) * .7 \
            + np.exp(-((z - 49) / 4) ** 2) * smooth(1, 5, y) * .6
        trousers = (part == "legs") & (old[..., 2] < 96)
        fold = np.where(trousers, np.clip(detail / 22, -1.2, 1.2), 0)
        wrinkle = noise(pos, [5, 5, 1.6], 62) * (np.exp(-((z - 15) / 8) ** 2) + np.exp(-((z - 50) / 6) ** 2)
                                                 + np.exp(-((z - 88) / 5) ** 2) * .5)
        shade = 1 + twill * .10 + noise(pos, 2.2, 63) * .07 + noise(pos, [1.1, 1.1, 6], 64) * .06 \
            + fold * .17 + wrinkle * .20
        blue = lerp(np.broadcast_to(denim, pos.shape), np.broadcast_to(np.array([130, 158, 190.]), pos.shape),
                    np.clip(fade * (.75 + noise(pos, [1.2, 1.2, 2.5], 65) * .25), 0, .85))
        blue = blue * shade[..., None]
        leg_x = 8.8 + (z - 90) * -.034
        thread = np.array([158, 122, 66.])

        def line(dist, width=.14):
            return 1 - smooth(width * .6, width * 1.4, np.abs(dist))

        outer = line(y - .2) * (ax > leg_x + 3) * (z < 93)
        inner = line(y - .4) * (ax < leg_x - 2) * (z < 76)
        seam = np.maximum(outer, inner)
        front, rear = smooth(3, 5, y), smooth(3, 5, -y)
        # Fly and its stitching, front pockets, back pockets, yoke, hem.
        stitch = line(ax - .2, .12) * front * (z > 85) * (z < 99)
        stitch = np.maximum(stitch, line(x - 2.6 + 2.0 * smooth(89, 85, z), .12) * front * (z > 86) * (z < 99) * (x > 0))
        pocket = 92.0 + 6.5 * np.clip((ax - 6) / 7, 0, 1) ** 2.2
        stitch = np.maximum(stitch, line(z - pocket, .16) * front * (ax > 5.5) * (ax < 13))
        bx, bz = ax - 8.2, z - 89
        inside = np.maximum(np.abs(bx) - 4.4, np.abs(bz + .6 * (1 - np.abs(bx) / 4.4)) - 4.8)
        stitch = np.maximum(stitch, line(inside, .16) * rear * (z > 80))
        stitch = np.maximum(stitch, line(inside + .55, .1) * rear * (z > 80))
        stitch = np.maximum(stitch, line(z - (96.2 - 1.6 * np.clip(1 - ax / 14, 0, 1)), .14) * rear)
        stitch = np.maximum(stitch, line(z - 12.6, .14))
        blue = blue * (1 - .22 * seam - .16 * line(inside - .3, .3) * rear * (z > 80))[..., None]
        dashes = .55 + .45 * np.sign(np.sin((ax * 3 + z + y) * 2 * np.pi / .9))
        blue = lerp(blue, np.broadcast_to(thread, pos.shape), stitch * dashes * .75)
        band = smooth(96.8, 97.2, z) * (z < waistline) * (z > 95)
        blue = blue * (1 - .25 * line(z - 97.0, .2))[..., None]
        rgb = np.where(jeans[..., None], blue, rgb)
        height = np.where(jeans, .10 + twill * .012 + wrinkle * .25 + fold * .10 - seam * .08 - stitch * .03 + band * .08, height)
        spec = np.where(jeans, 34, spec)

        # Belt: dark leather with a plain square buckle.
        top = waistline + .1
        belt = ((part == "torso") | (part == "legs")) & (z > top - 3.7) & (z < top)
        leather = np.array([42, 27, 19.]) * (1 + noise(pos, .35, 71) * .16 + noise(pos, 2.5, 72) * .12)[..., None]
        edge = np.minimum(z - (top - 3.7), top - z)
        leather = leather * (1 - .28 * (1 - smooth(.15, .4, edge)))[..., None]
        leather = lerp(leather, np.broadcast_to(np.array([86, 62, 40.]), pos.shape), line(edge - .55, .09) * .6)
        loop = np.zeros(z.shape, bool)
        for place in (6.5, 14.0):
            loop |= (np.abs(ax - place) < .55) & belt
        loop |= (ax < .55) & (y < 0) & belt
        leather = np.where(loop[..., None], blue * .9, leather)
        mid = top - 1.85
        bd = np.maximum(ax - 3.0, np.abs(z - mid) - 2.05)
        buckle = belt & (bd < 0) & (y > 6)
        frame = buckle & ((bd > -.65) | (ax < .28))
        metal = np.array([150, 142, 126.]) * (1 + noise(pos, [.3, .3, 3], 73) * .25)[..., None]
        leather = np.where(frame[..., None], metal, leather)
        rgb = np.where(belt[..., None], leather, rgb)
        height = np.where(belt, .30 + np.where(frame, .22, 0) + np.where(loop, .10, 0), height)
        spec = np.where(belt, np.where(frame, 190, 80), spec)

        # Tan work boots; the sneaker's own shading keeps laces and panels.
        boot = part == "boot"
        ref = np.median(lum[boot])
        shoe = np.clip(.78 + (lum - ref) / 190, .55, 1.3)
        tan = np.array([168, 118, 60.]) * (shoe * (1 + noise(pos, .4, 81) * .09 + noise(pos, 2.4, 82) * .09))[..., None]
        lace = smooth(16, 45, detail) * (z > 6) * (ax > 4) * (y > 0)
        tan = lerp(tan, np.broadcast_to(np.array([96, 66, 36.]), pos.shape), lace)
        collar = smooth(11.2, 11.8, z)
        tan = lerp(tan, np.broadcast_to(np.array([92, 62, 40.]), pos.shape), collar)
        sole = 1 - smooth(3.0, 3.4, z)
        rubber = np.array([54, 40, 28.]) * (1 + noise(pos, .5, 83) * .15)[..., None]
        rubber = rubber * (1 - .35 * smooth(.3, .8, np.sin(y * 2 * np.pi / 2.2)) * (z < 1.6))[..., None]
        tan = lerp(tan, rubber, sole)
        welt = line(z - 3.75, .16)
        tan = lerp(tan, np.broadcast_to(np.array([214, 184, 120.]), pos.shape), welt * (.5 + .5 * np.sign(np.sin((x + y) * 9))))
        rgb = np.where(boot[..., None], tan, rgb)
        spec = np.where(boot, np.where(z < 3.2, 25, 62), spec)

        # Hands keep their own detail, brought towards the arm's colour.
        rgb = np.where(hand[..., None], hand_src, rgb)

        color = dilate(rgb, mask, 14)
        color = np.where(dilate(mask[..., None].astype(float), mask, 14) > .5, color, rgb)

        source_normal = resize(self.load("body_normal"), size)
        painted = normal_from_height(height, pos, mask, np.zeros(z.shape))
        keep = (~mask) | hand | boot
        normal = np.where(keep[..., None], source_normal, painted)
        # The collapsed lining of the old hood has no area to take detail from.
        sliver = mask & (part == "hood") & (np.minimum(*[np.linalg.norm(np.roll(pos, 1, a) - pos, axis=-1)
                                                          for a in (0, 1)]) < .02)
        normal = np.where(sliver[..., None], np.array([128, 128, 255.]), normal)
        source_spec = resize(np.array(Image.open(self.source / "body_mask.png").convert("RGB"), float), size)[..., 0]
        spec = np.where(hand, source_spec, spec)
        normal = dilate(normal, mask, 10)
        spec = dilate(spec[..., None], mask, 10)[..., 0]
        return color, normal, spec

    # -------------------------------------------------------------- write
    def save(self, name, data, size):
        im = Image.fromarray(np.clip(data + .5, 0, 255).astype(np.uint8))
        if im.width != size:
            im = im.resize((size, size), Image.LANCZOS)
        im.convert("RGB").save(self.out / f"{name}.tga", compression="tga_rle")

    def run(self):
        color, normal, spec = self.head(1024)
        self.save("head_color", color, 1024)
        self.save("head_normal", normal, 1024)
        self.save("head_specular", spec, 1024)
        color, normal, spec = self.body(2048)
        self.save("body_color", color, 2048)
        self.save("body_normal", normal, 1024)
        self.save("body_specular", spec, 1024)


if __name__ == "__main__":
    Painter(sys.argv[1], sys.argv[2]).run()
    print("painted")
