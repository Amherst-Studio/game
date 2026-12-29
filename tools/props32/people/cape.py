"""Drape the pinned cape in Blender. Blender -b --factory-startup -t 3 -P cape.py -- WORK"""
import bpy,sys,math,pathlib
from math import sin,cos,pi
work=pathlib.Path(sys.argv[-1]).resolve()
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
cols,rows=40,40
def grid(name,n,m,point):
    mesh=bpy.data.meshes.new(name)
    points=[point(i/n,j/m) for j in range(m+1) for i in range(n+1)]
    faces=[]
    for j in range(m):
        for i in range(n):
            k=j*(n+1)+i
            faces.append((k,k+1,k+n+2,k+n+1))
    mesh.from_pydata(points,[],faces)
    mesh.update()
    obj=bpy.data.objects.new(name,mesh);scene.collection.objects.link(obj)
    return obj
def fabric(u,v):
    f=(u-.5)*pi
    x=sin(f)*(.203+.168*v)
    y=.066+.135*cos(f)+.077*v+.032*sin(12*pi*u+.25*v)*(.28+.72*v)
    z=1.467-.042*abs(sin(f))-.963*v+.014*sin(6*f)*v
    return (x,y,z)
cape=grid('Drape',cols,rows,fabric)
pins=cape.vertex_groups.new(name='Shoulder seams')
pins.add(list(range((cols+1)*2)),1,'REPLACE')
# A plain padded dress form keeps the cloth clear of the back. It never leaves this file.
bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=16,location=(0,.015,1.03))
form=bpy.context.object
form.scale=(.19,.154,.53)
bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
form.modifiers.new('Dress form','COLLISION')
sim=cape.modifiers.new('Settle folds','CLOTH')
sim.settings.quality=5
sim.settings.mass=.26
sim.settings.vertex_group_mass=pins.name
sim.settings.bending_stiffness=1.4
sim.settings.air_damping=2
sim.collision_settings.distance_min=.009
sim.point_cache.frame_end=24
for k in range(1,9):scene.frame_set(k)
mesh=cape.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
rest=[v.co.copy() for v in mesh.vertices]
def part(name,n,m,shape,texture):
    obj=grid(name,n,m,shape)
    uv=obj.data.uv_layers.new()
    for loop in obj.data.loops:
        j,i=divmod(loop.vertex_index,n+1)
        u,v=texture(i/n,j/m)
        uv.data[loop.index].uv=((1390+u*190)/2048,(824+v*280)/2048)
    for f in obj.data.polygons:f.use_smooth=True
    return obj
def mirror(x):return 1-abs(x%2-1)
def make(level):
    n=10 if level else 40
    main=part('Cape_LOD'+str(level),n,n,lambda u,v:rest[round(v*rows)*(cols+1)+round(u*cols)],lambda u,v:(mirror(u*2),mirror(v*2)))
    def yoke(u,v):
        f=(2*u-1)*pi
        r=.086+.113*v
        return (r*sin(f),.047-(.133+.085*v)*cos(f),1.553-.098*v-.093*max(0,cos(f))**3-.028*sin(f)**2*v**3+.008*sin(9*f))
    collar=part('Mantle',12 if level else 40,3 if level else 8,yoke,lambda u,v:(mirror(u*4),.18+v*.27))
    bpy.ops.object.select_all(action='DESELECT')
    for o in (main,collar):o.select_set(True)
    bpy.context.view_layer.objects.active=main
    bpy.ops.object.join()
    print(main.name,len(main.data.loop_triangles),main.dimensions[:])
    return main
objs=[make(0),make(1)]
bpy.ops.object.select_all(action='DESELECT')
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0]
bpy.ops.export_scene.fbx(filepath=str(work/'out'/'Cape.fbx'),use_selection=True,object_types={'EMPTY','MESH'},
    apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,
    add_leaf_bones=False,bake_anim=False,path_mode='STRIP',use_custom_props=False)