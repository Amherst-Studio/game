"""Blender 5.2 --background --factory-startup --python tools/bike29/export.py"""
import json
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector

project = Path(__file__).resolve().parents[2]
src = np.load(project.parent / "workspace/town/vehicles/out/bike_town.npz")
meta = json.loads(str(src["meta"]))
out = project / "Assets/Resources/Bike29"
renders = project.parent / "_builds/bike29/renders"
for folder in (out, renders):
    folder.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
names = dict(body="frame", steer="fork", wheel_f="wheel_front", wheel_r="wheel_rear")
nodes = {}
palette = meta["colors"][2]
# Blender faces -Y, FBX -Z forward/Y up, Unity mirrors FBX X.
basis = np.array([-1, -1, 1])
def material(slot, color):
    rgb = palette.get(color, color)[1:]
    kind = meta["slots"][slot]
    name = "Bike29_" + kind + "_" + rgb
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bs = m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value = tuple((c/255)**2.2 for c in bytes.fromhex(rgb)) + (1,)
    bs.inputs["Metallic"].default_value = .78 if kind in ("metal", "chrome") else .18 if kind=="carpaint" else 0
    bs.inputs["Roughness"].default_value = .28 if kind in ("metal","chrome","carpaint") else .64
    return m

counts = [0]*3
for idx, (key, part) in enumerate(meta["parts"].items()):
    name = names.get(key, key)
    pivot = np.array(part["pivot"])
    node = nodes[key] = bpy.data.objects.new(name, None)
    scene.collection.objects.link(node)
    parent = part["parent"]
    if parent:
        node.parent = nodes[parent]
    node.location = basis * (pivot - (meta["parts"][parent]["pivot"] if parent else 0))
    for level in range(3):
        lod = str(level)
        mask = src["part"+lod] == idx
        if not mask.any():
            continue
        pos = (src["pos"+lod][mask] - pivot)*basis
        normals = src["nrm"+lod][mask]*basis
        # Separate the two coincident sides of the thin basket weave for ray tracing.
        if key == "steer":
            pos[src["slot"+lod][mask] == meta["slots"].index("wood")] += .00015 * normals[src["slot"+lod][mask] == meta["slots"].index("wood")]
        faces = np.arange(len(pos)).reshape(-1,3)
        mesh = bpy.data.meshes.new(name+"_L"+lod)
        mesh.from_pydata(pos.tolist(), [], faces.tolist())
        mesh.update()
        counts[level] += len(faces)
        colors = src["colors"+lod]
        slots = {}
        for f, s, c in zip(mesh.polygons, src["slot"+lod][mask][::3], src["color"+lod][mask][::3]):
            if (s,c) not in slots:
                slots[s,c] = len(mesh.materials)
                mesh.materials.append(material(s, colors[c]))
            f.material_index = slots[s,c]
            f.use_smooth = True
        mesh.normals_split_custom_set_from_vertices(normals.tolist())
        obj = bpy.data.objects.new(mesh.name, mesh)
        scene.collection.objects.link(obj)
        obj.parent = node
        obj.hide_render = level != 0
assert counts == meta["tris"], counts
bpy.ops.export_scene.fbx(filepath=str(out/"bike.fbx"), object_types={'EMPTY','MESH'},
    axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', bake_anim=False,
    use_mesh_modifiers=False, path_mode='STRIP')
print("BIKE29 triangles", counts, "metres", meta["size"], flush=True)

scene.render.engine = 'CYCLES'
scene.cycles.samples = 6
scene.cycles.use_denoising = True
scene.render.resolution_x, scene.render.resolution_y = 1000, 720
scene.render.resolution_percentage = 100
scene.world = bpy.data.worlds.new("Sky")
scene.world.color = (.47,.5,.55)
bpy.ops.mesh.primitive_plane_add(size=50)
target = Vector((0,0,.52))
for at, power, size in [((2,-2,4),240,3),((-2,2,3),145,2)]:
    bpy.ops.object.light_add(type='AREA', location=at)
    light = bpy.context.object
    light.rotation_euler = (target-light.location).to_track_quat('-Z','Y').to_euler()
    light.data.energy, light.data.shape, light.data.size = power, 'DISK', size
bpy.ops.object.camera_add()
cam = scene.camera = bpy.context.object
cam.data.type = 'ORTHO'
for side, xyz in dict(right=(-4,0,.76), left=(4,0,.76), front=(-.94,-4,1.56), rear=(1.05,4,1.36)).items():
    cam.location = xyz
    cam.rotation_euler = (target-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale = 2.06 if xyz[0] in (-4,4) else 1.94
    scene.render.filepath = str(renders/(side+".png"))
    bpy.ops.render.render(write_still=True)
