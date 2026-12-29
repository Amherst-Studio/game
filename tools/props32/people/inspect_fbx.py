"""Blender 5.2, -b --factory-startup -t 3 -P inspect_fbx.py -- WORK"""
import bpy, pathlib, sys, json
root=pathlib.Path(sys.argv[-1]).resolve()
stats={}
for path in sorted((root/'out').glob('*.fbx')):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path))
    for o in bpy.context.scene.objects:
        if o.type!='MESH':continue
        mesh=o.data
        name,level=o.name.split('_LOD')
        assert mesh.name==o.name,(o.name,mesh.name)
        assert name==path.stem or name=='Lamp'
        assert len(mesh.uv_layers)>0 and len(mesh.loop_triangles)>0
        stats[o.name]=[len(mesh.loop_triangles),*[round(d,4) for d in o.dimensions]]
        print(o.name,stats[o.name])
    assert all(path.stem+'_LOD'+str(i) in stats for i in (0,1))
(root/'dimensions.json').write_text(json.dumps(stats,indent=2))
