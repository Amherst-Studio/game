# blender -b -P make-doe.py -- <folder with the original files> <Assets/Resources/Wild22>
# Makes doe.fbx and its two coat textures from "Deer Female" by Cestmir Dammer (CC0, OpenGameArt). The originals stay as they are.
import bpy, sys, numpy as np
from mathutils import Matrix
src, out = sys.argv[sys.argv.index("--")+1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True)
def load(name):
    old, acts = set(bpy.data.objects), set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=f"{src}/{name}.fbx")
    return [o for o in bpy.data.objects if o not in old], [a for a in bpy.data.actions if a not in acts]
objects, _ = load("deer-female-mesh")
rig = next(o for o in objects if o.type == 'ARMATURE')
scene = bpy.context.scene; scene.render.fps = 24
bones = [b.name for b in rig.data.bones if not b.name.startswith("IK-") and not b.name.endswith("_end")]
rest = {b: rig.data.bones[b].matrix_local.copy() for b in bones}

def sample(name, word):
    objects, acts = load(name)
    arm = next(o for o in objects if o.type == 'ARMATURE')
    act = next(a for a in acts if word in a.name)
    arm.animation_data.action = act; arm.animation_data.action_slot = act.slots[0]
    first, last = map(int, act.frame_range); poses = {}
    for f in range(first, last+1):
        scene.frame_set(f); poses[f] = {b: arm.pose.bones[b].matrix.copy() for b in bones}
    for o in objects: bpy.data.objects.remove(o, do_unlink=True)
    for a in list(bpy.data.actions): bpy.data.actions.remove(a)
    return poses
idle, run, die = sample("deer-female-anim-idle", "Idle"), sample("deer-female-anim-run", "Run"), sample("deer-female-anim-die", "Die")

flat = {f: np.array([idle[f][b] for b in bones]).reshape(-1) for f in idle}
def loop(lo, hi, least):      # the stretch whose end looks most like its beginning
    best = min(((np.abs(flat[a]-flat[b]).max(), a, b) for a in range(lo, hi-least, 4) for b in range(a+least, hi, 2)), key=lambda x: x[0])
    print("LOOP", best); return best[1], best[2]
def mirror(pose):
    s = Matrix.Diagonal((-1, 1, 1, 1)); other = lambda b: b.replace("_L", "_#").replace("_R", "_L").replace("_#", "_R")
    return {other(b): s @ pose[b] @ rest[b].inverted() @ s @ rest[other(b)] for b in bones}
la, lb = loop(505, 706, 150); ga, gb = loop(745, 1010, 180)
clips = {"Look": [idle[f] for f in range(la, lb, 3)]+[idle[la]], "Graze": [idle[f] for f in range(ga, gb, 3)]+[idle[ga]],
    "Run": [run[f] for f in range(1, 15)]+[run[1]], "FallLeft": [die[f] for f in range(1, 18)], "FallRight": [mirror(die[f]) for f in range(1, 18)]}
step = {"Look": 3, "Graze": 3}

meshes = [o for o in rig.children if o.type == 'MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in meshes:
    o.select_set(True)
    for layer in [l.name for l in o.data.uv_layers if l.name != "UVMap"]: o.data.uv_layers.remove(o.data.uv_layers[layer])
bpy.context.view_layer.objects.active = body = next(o for o in meshes if o.name == "Body")
bpy.ops.object.join(); body.name = body.data.name = "Doe"
names = [m.name for m in body.data.materials]; print("MATERIALS", names)
headed = [i for i, n in enumerate(names) if n.lower().startswith(("head", "eye"))]
flags = [p.material_index in headed for p in body.data.polygons]
body.data.materials.clear()
for n in ("doe-body", "doe-head"): body.data.materials.append(bpy.data.materials.new(n))
for p, h in zip(body.data.polygons, flags): p.material_index = int(h); p.use_smooth = True
z = [v.co for v in body.data.vertices]; w = body.matrix_world
top = max((w@v).z for v in z if -1.0 < (w@v).y < -.4 and abs((w@v).x) < .2); print("WITHERS", top, "LOWEST", min((w@v).z for v in z), "FACES", len(body.data.polygons))
bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
for b in list(rig.data.edit_bones):
    if b.name not in bones: rig.data.edit_bones.remove(b)
bpy.ops.object.mode_set(mode='OBJECT')
rig.animation_data_create()
for name, poses in clips.items():
    act = bpy.data.actions.new(name); act.use_fake_user = True; rig.animation_data.action = act
    for i, pose in enumerate(poses):
        for b in bones:
            p = rig.pose.bones[b]; parent = rig.data.bones[b].parent; p.rotation_mode = 'QUATERNION'
            local = pose[b] if not parent else pose[parent.name].inverted() @ pose[b]
            base = rest[b] if not parent else rest[parent.name].inverted() @ rest[b]
            basis = base.inverted() @ local
            at, turn, _ = basis.decompose()
            if i and turn.dot(p.rotation_quaternion) < 0: turn.negate()
            p.location, p.rotation_quaternion, p.scale = at, turn, (1, 1, 1)
            f = 1+i*step.get(name, 1); p.keyframe_insert("location", frame=f); p.keyframe_insert("rotation_quaternion", frame=f)
    print("CLIP", name, len(poses))
rig.name = "DoeRig"
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); body.select_set(True)
bpy.ops.export_scene.fbx(filepath=f"{out}/doe.fbx", use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, mesh_smooth_type='FACE',
    apply_scale_options='FBX_SCALE_ALL', bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=.2)

def smooth(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def coat(name):
    im = bpy.data.images.load(f"{src}/{name}.png"); n = im.size[0]
    c = np.array(im.pixels[:], np.float32).reshape(n, n, -1)[::-1, :, :3].copy()      # row 0 is the top
    y, x = np.mgrid[0:n, 0:n]*1024/n; used = c.max(2) > .02
    lum = c@np.array([.3, .59, .11], np.float32); red = smooth(.1, .3, (c.max(2)-c.min(2))/np.maximum(c.max(2), .01))
    pale = smooth(.42, .62, lum)*(1-red)
    legs = (y < 517) if name == "doe-body" else np.zeros_like(lum); hoof = legs*(y < 205)*((x < 280)*(y < 168) | (x > 610))
    pale = pale*(1-.62*legs)*(1-hoof); lum = lum*(1-.16*legs)*(1-.5*hoof)      # legs brown to the ground, dark hooves
    # Late autumn: gray-brown above, white below. One brightness, one hue: that also takes out the purple noise of the photographs.
    brown = np.stack([1.13, .985, .80])*(.035+lum*1.02)[..., None]; white = np.stack([1.0, .985, .94])*np.minimum(.93, lum*1.13)[..., None]
    k = pale[..., None]; new = brown*(1-k)+white*k
    if name == "doe-body":
        flag = smooth(26, 50, np.abs(y-769))*(x > 800)*(y > 640)*(y < 900); rump = smooth(735, 790, x)*(y > 640)*(y < 900)*(x <= 800)
        new = new*(1-np.maximum(flag, rump)[..., None])+np.stack([.90, .885, .84])*(.72+.4*lum)[..., None]*np.maximum(flag, rump)[..., None]
    else:
        eyes = (y < 250)*(x < 470); new[eyes] = c[eyes]*np.array([.62, .56, .5])
        nose = np.exp(-((x-795)/62)**2-((y-165)/34)**2); new *= (1-.86*nose)[..., None]
        face = np.exp(-((x-365)/125)**2-((y-745)/130)**2); new *= 1-face[..., None]*np.array([.34, .40, .48])
    new = np.clip(new, 0, 1); new[~used] = 0
    # Grow the islands into the black between them, or the smaller mipmaps darken every seam.
    for _ in range(40):
        total, count = np.zeros_like(new), np.zeros((n, n), np.float32)
        for d in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            u = np.roll(used, d, (0, 1)); total += np.roll(new, d, (0, 1))*u[..., None]; count += u
        fresh = ~used & (count > 0); new[fresh] = total[fresh]/count[fresh][..., None]; used |= fresh
    new[~used] = new[used].mean(0)
    done = bpy.data.images.new(name+"-autumn", n, n); done.pixels = np.concatenate([new[::-1], np.ones((n, n, 1))], 2).astype(np.float32).ravel()
    done.filepath_raw = f"{out}/{name}.png"; done.file_format = 'PNG'; done.save()
coat("doe-body"); coat("doe-head")
