"""Blender 5.2, -t 3 -P verify.py -- <Props32Wheels>. Read-only FBX round trip."""
from pathlib import Path
import sys
import bpy
from mathutils import Vector

# Unity dimensions (width, height, length) in millimeters.
dimensions = {
    'axe':(34,191,691), 'crowbar':(21,112,607), 'hammer':(35,155,344),
    'sledgehammer':(111,203,834), 'bat':(64,64,840), 'shotgun':(63,132,1162),
    'revolver':(35,154,294), 'rifle':(59,224,1137), 'smg':(55,256,809)
}
pivots = {
    'shotgun_Barrels':(0,5,190), 'revolver_Cylinder':(0,44,68),
    'revolver_Hammer':(0,53,23), 'revolver_Trigger':(0,0,55),
    'rifle_Bolt':(0,74,120), 'rifle_Trigger':(0,19,47),
    'smg_Bolt':(1,84,40), 'smg_Magazine':(0,-6,120), 'smg_Trigger':(0,53,74)
}
parts = {
    'Shuttle':{'Shuttle':(16000,4000,700),'CoachWheel':(900,200,48),'ShuttleDoor':(500,60,60)},
    'Pumper':{'Pumper':(16000,4500,750),'PumperLens':(300,)},
    'Tractor':{'Tractor':(9000,2500,400),'FieldFront':(1600,350,70),'FieldRear':(2400,500,90)}
}
folder = Path(sys.argv[-1])
for name in [*dimensions,*parts]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(folder/(name+'.fbx')),use_custom_normals=True)
    meshes = {o.name:o for o in bpy.context.scene.objects if o.type=='MESH'}
    expected = {f'{p}_LOD{level}' for p,limits in parts.get(name,{name:(8000,1200,300)}).items()
                for level in range(len(limits))}
    expected.update(key+'_LOD0' for key in pivots if key.startswith(name+'_'))
    assert set(meshes)==expected,(name,expected.symmetric_difference(meshes))
    sizes = []
    totals = [0,0,0]
    for key,o in sorted(meshes.items()):
        m = o.data
        assert not m.validate() and len(m.uv_layers) and m.name==key,key
        part,lod = key.rsplit('_LOD',1)
        level = int(lod)
        glazed = part in ('Pumper','Tractor','Shuttle','ShuttleDoor') and not level
        assert {f.material_index for f in m.polygons}==({0,1} if glazed else {0}),key
        x,y,z = pivots.get(part,(0,0,0))
        assert (o.matrix_world.translation*1000-Vector((-x,-z,y))).length < .1,key
        count = len(m.loop_triangles)
        totals[level] += count
        if name in parts:
            assert 0<count<=parts[name][part][level],(key,count)
            print(key,count)
        elif level==0:
            sizes.extend(o.matrix_world @ v.co for v in m.vertices)
    if name in dimensions:
        assert all(0<n<=limit for n,limit in zip(totals,(8000,1200,300))),(name,totals)
        measured = [round((max(v[i] for v in sizes)-min(v[i] for v in sizes))*1000,2) for i in (0,2,1)]
        assert all(abs(a-b)<.15 for a,b in zip(measured,dimensions[name])),(name,measured)
        print(name,measured,totals)
print('PASS: all 12 FBX files')
