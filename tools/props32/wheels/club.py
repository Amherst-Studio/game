"""Visual check of the game's club mesh selection. Does not export geometry."""
import bpy,sys,json,numpy as np,math
from mathutils import Vector,Quaternion
from pathlib import Path
assets,home=map(Path,sys.argv[-2:])
base=assets/'StreamingAssets/Triumph/motorcycle'
meta=json.loads(base.with_suffix('.json').read_text())
raw=base.with_suffix('.bin').read_bytes()
bpy.ops.wm.read_factory_settings(use_empty=True)
atlas=bpy.data.images.load(str(assets/'Resources/Factions28/bike.png'))
scene=bpy.context.scene
def material(name,metal,rough,color=None):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Metallic'].default_value=metal
    bs.inputs['Roughness'].default_value=rough
    if color is None:
        t=m.node_tree.nodes.new('ShaderNodeTexImage')
        t.image=atlas
        m.node_tree.links.new(t.outputs[0],bs.inputs['Base Color'])
    else:bs.inputs['Base Color'].default_value=(*color,1)
    if name=='glass':bs.inputs['Alpha'].default_value=.28
    return m
def model(level,plate):
    lod=meta['lods'][level]
    vs=np.frombuffer(raw,'<f4',count=lod['vertexCount']*12,offset=lod['vertexOffset']).reshape(-1,12)
    ids=np.frombuffer(raw,'<u4',count=lod['indexCount'],offset=lod['indexOffset'])
    pos=vs[:,:3].copy()
    uv=vs[:,6:8].copy()
    col=vs[:,8:11]
    parts={i['name']:i for i in meta['parts']}
    mats={}
    mesh=bpy.data.meshes.new('Club')
    faces=[]
    slots=[]
    for piece in lod['submeshes']:
        part=parts[piece['part']]
        v=piece['vertexStart'];n=piece['vertexCount'];i=piece['indexStart']
        if part['name']=='sidestand':
            q=Quaternion(Vector(part['axis']),math.radians(part['down_deg']))
            pos[v:v+n]=[q@Vector(p) for p in pos[v:v+n]]
        pos[v:v+n]+=part['pivot']
        name=piece['slot']
        slot=meta['slot_values'][meta['slots'].index(name)]
        solid=name not in meta['transparent'] and np.max(np.sum((uv[v:v+n]-uv[v])**2,axis=1))<2.5e-5
        tone=col[v:v+n].mean(0)
        if name=='plate':uv[v:v+n]=.5*uv[v:v+n]+[plate%2*.125,.14038 if plate<2 else .07837]
        group=ids[i:i+piece['indexCount']].reshape(-1,3)
        def badge(p):
            x,z,y=p
            return abs(x)>.11 and .8<y<.89 and .075<z<.3
        for tri in group:
            if name=='chrome' and part['name']=='body' and all(badge(pos[j]) for j in tri):continue
            color=None
            if solid or np.max(abs(uv[tri]-[.015625,.984375]))<.005:
                color=tuple(np.round(tone if solid else col[tri].mean(0),2))
                if name=='paint' and color[0]>2*max(color[1:]):color=(.02,.02,.022)
            key=(name,color)
            if key not in mats:
                mats[key]=len(mats)
                mesh.materials.append(material(name,slot.get('metallic',0),1-slot.get('smoothness',.5),color))
            faces.append(tuple(tri))
            slots.append(mats[key])
    mesh.from_pydata(pos.tolist(),[],faces)
    mesh.polygons.foreach_set('material_index',slots)
    mesh.uv_layers.new().data.foreach_set('uv',uv[np.array(faces).ravel()].ravel())
    mesh.normals_split_custom_set_from_vertices(vs[:,3:6].tolist())
    ob=bpy.data.objects.new('Bike',mesh)
    scene.collection.objects.link(ob)
    ob.rotation_euler.y=-math.radians(meta['stand']['lean_deg'])
    ob.location.x=plate*3
    print(level,len(faces),np.ptp(pos,axis=0),flush=True)
    return ob
bikes=[model(0 if i<2 else 1,i) for i in range(4)]
scene.render.engine='BLENDER_EEVEE'
scene.eevee.taa_render_samples=10
scene.render.resolution_percentage=100
scene.render.resolution_x=960
scene.render.resolution_y=540
scene.world=bpy.data.worlds.new('Sky')
scene.world.use_nodes=True
bpy.ops.mesh.primitive_plane_add(size=100)
bpy.context.object.data.materials.append(material('Road',0,.8,(.09,.092,.096)))
bpy.ops.object.light_add(type='SUN',location=(2,-3,4))
sun=bpy.context.object
sun.rotation_euler=(.48,.41,.2)
bpy.ops.object.light_add(type='AREA',location=(0,-.4,2.87))
area=bpy.context.object
area.data.size=1.3
bpy.ops.object.camera_add()
cam=scene.camera=bpy.context.object
for view,eye,target,fov in [
    ('quarter',(-2.46,-2.54,1.27),(0,0,.57),46),('row',(-1.5,1.15,1.03),(1.4,.07,.56),92),
    ('front',(0,3,1.1),(0,0,.6),63),('side',(-3.2,0,1.07),(0,0,.61),49),
    ('middle',(6.1,-8.2,1.54),(6,0,.54),55),('night',(-2.36,2.4,1.26),(0,0,.57),52),
    ('evening',(-2.46,-2.54,1.27),(0,0,.57),46)]:
    scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.023,.032,.062,1) if view=='night' else (.42,.47,.58,1)
    sun.data.energy=0 if view=='night' else 3.4
    sun.data.color=(1,.53,.3) if view=='evening' else (1,.93,.84)
    area.data.energy=155 if view=='night' else 25
    for i,o in enumerate(bikes):o.hide_render=view not in ('row','middle') and i>0
    cam.location=eye
    cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.angle=math.radians(fov)
    scene.render.filepath=str(home/'renders'/('club-'+view+'.png'))
    bpy.ops.render.render(write_still=True)
