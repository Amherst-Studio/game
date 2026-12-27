"""Darken the hero's scalp where his hair covers it, so the gaps between the strands do not show pale skin.
Step 1, in Blender: how much hair lies over each point of the head.
  blender -b --factory-startup -P tools/scalp.py -- near.fbx hair_color.png cover.npz
Step 2, in Python with numpy and pillow: paint that into the face texture.
  python tools/scalp.py cover.npz face_in.png face_out.png
"""
import sys
import numpy as np

HAIR = np.array([17, 6, 1.]) + 12       # the strands' own colour, a little lighter: a scalp is never quite as dark


def cover(fbx, sheet, out):
    import bpy
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    from mathutils.geometry import barycentric_transform
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fbx)
    mesh = {o.data.materials[0].name.split('.')[0]: o for o in bpy.data.objects if o.type == 'MESH'}
    face, hair = mesh['face'], mesh['hair']
    pts = [hair.matrix_world @ v.co for v in hair.data.vertices]
    tree = BVHTree.FromPolygons(pts, [tuple(p.vertices) for p in hair.data.polygons])
    im = bpy.data.images.load(sheet); wide, high = im.size
    alpha = np.array(im.pixels[:], dtype=np.float32).reshape(high, wide, 4)[..., 3]     # rows from the bottom, as in UV space
    huv, polys = hair.data.uv_layers[0].data, hair.data.polygons

    def strand(p, way, left=.04):
        while left > 0:                                     # through the clear parts of a strip to the next one
            hit, _, face_index, far = tree.ray_cast(p, way, left)
            if hit is None: return False
            f = polys[face_index]; l = list(f.loop_indices)[:3]
            u = barycentric_transform(hit, *[pts[hair.data.loops[i].vertex_index] for i in l], *[Vector((*huv[i].uv, 0)) for i in l])
            if alpha[int(u.y * high) % high, int(u.x * wide) % wide] > .35: return True
            p, left = hit + way * .0001, left - far - .0001
        return False
    rng = np.random.default_rng(7)
    way = rng.normal(size=(48, 3)); way /= np.linalg.norm(way, axis=1)[:, None]
    turn = face.matrix_world.to_3x3()
    amount = np.zeros(len(face.data.vertices))
    for v in face.data.vertices:
        p, n = face.matrix_world @ v.co, (turn @ v.normal).normalized()
        if p.z < 1.64: continue
        # rays leaning at most 45 degrees from straight out; hair further than 4 cm away belongs to another place
        amount[v.index] = np.mean([strand(p + n * .0005, (n * 1.42 + Vector(w)).normalized()) for w in way])
    face.data.calc_loop_triangles()
    uv = face.data.uv_layers[0].data
    tris = np.array([[(*uv[l].uv, amount[face.data.loops[l].vertex_index]) for l in t.loops] for t in face.data.loop_triangles])
    np.savez(out, tris=tris)
    print('covered', np.histogram(amount[amount > 0], 10, (0, 1))[0])


def paint(npz, src, dst):
    from PIL import Image, ImageFilter
    im = Image.open(src); rgb = np.asarray(im.convert('RGB')).astype(float); h, w = rgb.shape[:2]
    much = np.zeros((h, w))
    for t in np.load(npz)['tris']:
        if t[:, 2].max() <= 0: continue
        x, y, a = t[:, 0] * w, (1 - t[:, 1]) * h, t[:, 2]
        x0, x1, y0, y1 = int(max(x.min() - 2, 0)), int(min(x.max() + 3, w)), int(max(y.min() - 2, 0)), int(min(y.max() + 3, h))
        d = (y[1] - y[2]) * (x[0] - x[2]) + (x[2] - x[1]) * (y[0] - y[2])
        if abs(d) < 1e-9 or x1 <= x0 or y1 <= y0: continue
        px, py = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5)
        b0 = ((y[1] - y[2]) * (px - x[2]) + (x[2] - x[1]) * (py - y[2])) / d
        b1 = ((y[2] - y[0]) * (px - x[2]) + (x[0] - x[2]) * (py - y[2])) / d
        b2 = 1 - b0 - b1
        inside = np.minimum(np.minimum(b0, b1), b2) > -.15          # a little over the seams
        v = np.clip(b0 * a[0] + b1 * a[1] + b2 * a[2], 0, 1)
        box = much[y0:y1, x0:x1]; box[inside] = np.maximum(box[inside], v[inside])
    k = np.clip((much - .15) / .6, 0, 1); k = k * k * (3 - 2 * k)
    k = np.asarray(Image.fromarray((k * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(w / 200))).astype(float) / 255
    grain = rgb.mean(2, keepdims=True) / np.maximum(np.asarray(im.convert('L').filter(ImageFilter.GaussianBlur(w / 100))).astype(float)[..., None], 1)
    res = rgb * (1 - k[..., None] * .9) + HAIR * grain * k[..., None] * .9
    res = Image.fromarray(np.clip(res, 0, 255).astype(np.uint8))
    if im.mode == 'RGBA': res.putalpha(im.getchannel('A'))
    res.save(dst, optimize=True)
    print('painted', round(float((k > .5).mean()) * 100, 1), '% of the texture')


if '--' in sys.argv: cover(*sys.argv[sys.argv.index('--') + 1:])
elif __name__ == '__main__': paint(*sys.argv[1:])
