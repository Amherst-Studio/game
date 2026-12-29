"""EEVEE preview of the packed RM19 file. Pass the working directory and Rooms19 textures."""
import bpy, gzip, math, struct, sys
import numpy as np
from pathlib import Path
from mathutils import Vector
args = sys.argv[sys.argv.index('--')+1:]
root, textures = map(Path,args[:2])
def parts(path):
    raw=gzip.decompress(path.read_bytes())
    magic,version,n=struct.unpack_from('<4sii',raw)
    assert magic==b'RM19' and version==1
    off=12
    for _ in range(n):
        k,v,i=struct.unpack_from('<Bii',raw,off)
        off+=9
        part=[]
        for cols,dtype,count in [(3,'<f4',v),(4,'i1',v),(4,'i1',v),(2,'<f4',v),(4,'<u2',v),(3,'<u4',i//3)]:
            arr=np.frombuffer(raw,dtype,cols*count,off).reshape(-1,cols)
            part.append(arr)
            off+=arr.nbytes
        yield k,part
    assert off==len(raw)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.render.engine='BLENDER_EEVEE'
scene.eevee.taa_render_samples=12
scene.render.resolution_x=960
scene.render.resolution_y=600
scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Overcast')
scene.world.color=(.32,.34,.38)
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
for k,(p,n,t,u,c,i) in parts(root/'later/dicks.bin'):
    if k==15:continue
    live=(i[:,0]!=i[:,1]) & (i[:,0]!=i[:,2]) & (i[:,1]!=i[:,2])
    print(k,len(i),int(sum(~live)),flush=True)
    i=i[live]
    geo=bpy.data.meshes.new(str(k))
    geo.from_pydata(p[:,[0,2,1]].tolist(),[],i[:,[0,2,1]].tolist())
    geo.update()
    ob=bpy.data.objects.new(str(k),geo)
    scene.collection.objects.link(ob)
    geo.polygons.foreach_set('use_smooth',np.ones(len(geo.polygons),dtype=bool))
    geo.validate()
    geo.normals_split_custom_set_from_vertices((n[:,[0,2,1]]/127).tolist())
    geo.color_attributes.new('Dye','FLOAT_COLOR','POINT').data.foreach_set('color',(c.astype('f')/65535).ravel())
    geo.uv_layers.new().data.foreach_set('uv',u[i[:,[0,2,1]]].ravel())
    mat=bpy.data.materials.new(str(k))
    geo.materials.append(mat)
    mat.use_nodes=True
    mat.use_backface_culling=k!=9
    node=mat.node_tree.nodes.new
    link=mat.node_tree.links.new
    bs=mat.node_tree.nodes.get('Principled BSDF')
    dye=node('ShaderNodeVertexColor')
    dye.layer_name='Dye'
    link(dye.outputs[0],bs.inputs['Base Color'])
    if k in (2,3):
        bs.inputs['Metallic'].default_value=.65
        bs.inputs['Roughness'].default_value=.3
    if k==16:
        bs.inputs['Alpha'].default_value=.13
        mat.surface_render_method='BLENDED'
    if k==18:
        link(dye.outputs[0],bs.inputs['Emission Color'])
        bs.inputs['Emission Strength'].default_value=4
    if k in (5,6,9,12,14):
        path=root/'later/sign_dicks.png' if k==14 else textures/({5:'grain',6:'boards',9:'weave',12:'concrete'}[k]+'.png')
        tex=node('ShaderNodeTexImage')
        tex.image=bpy.data.images.load(str(path))
        mix=node('ShaderNodeMixRGB')
        mix.blend_type='MULTIPLY'
        mix.inputs[0].default_value=1 if k==14 else .45
        link(dye.outputs[0],mix.inputs[1])
        link(tex.outputs[0],mix.inputs[2])
        link(mix.outputs[0],bs.inputs['Base Color'])
# Store30 mounts our nine pieces at runtime. The two existing inventory models are not FBX.
from mathutils import Matrix
found=bpy.data.materials.new('Found')
found.use_nodes=True
bs=found.node_tree.nodes.get('Principled BSDF')
tex=found.node_tree.nodes.new('ShaderNodeTexImage')
tex.image=bpy.data.images.load(str(root/'out/Found_Base.png'))
found.node_tree.links.new(tex.outputs[0],bs.inputs['Base Color'])
for key,x,z,center,lift in [('bat',-4.6,1.95,.25,0),('hammer',-.9,.86,.10,.0175),('crowbar',-2.6,1.95,.15,0),
                           ('axe',-.6,1.95,.21,0),('sledgehammer',1.5,1.95,.17,0),('revolver',-2.8,.86,.09,.0175),
                           ('shotgun',-4,2.55,.27,0),('rifle',-1.5,2.55,.27,0),('smg',1,2.55,.05,0)]:
    bpy.ops.import_scene.fbx(filepath=str(root/'out'/(key+'.fbx')),use_custom_normals=True)
    mount=Matrix.Translation((x-center,15.25 if lift else 18.12,z+lift)) @ Matrix.Rotation(-math.pi/2 if lift else 0,4,'X') @ Matrix.Rotation(math.pi/2,4,'Z')
    for ob in bpy.context.selected_objects:
        if ob.type!='MESH':continue
        ob.hide_render=not ob.name.endswith('_LOD0')
        ob.data.materials.clear()
        ob.data.materials.append(found)
        ob.matrix_world=mount @ ob.matrix_world

for x in (-11,-4,2,8):
    for y in (4,10,16):
        light=bpy.data.lights.new('Troffer','AREA')
        light.energy=440
        light.size=3.4
        light.color=(1,.942,.87)
        ob=bpy.data.objects.new('Troffer',light)
        scene.collection.objects.link(ob)
        ob.location=(x,y,4.23)
cam=bpy.data.objects.new('Shopper',bpy.data.cameras.new('Shopper'))
scene.collection.objects.link(cam)
scene.camera=cam
cam.data.clip_start=.025
for name,eye,look,fov in [
        ('floor',(0,.94,1.72),(-1.8,10,1.57),89),
        ('counter',(-.15,11.65,1.65),(-1.6,17,1.86),84),
        ('case',(-2.34,14.72,1.8),(-2.81,15.22,.83),64),
        ('labels',(-3.48,17.22,1.23),(-3.65,18,1.04),62),
        ('shoes',(-13.4,6.55,1.42),(-14.55,6.38,1.38),72),
        ('rack',(-4.63,3.38,1.56),(-5.98,4.4,1.15),76),
        ('basketball',(1.31,5.42,1.27),(.52,6.6,.52),61),
        ('balls',(.7,8,1.26),(.5,9,.59),62),
        ('football',(-9.19,12.18,1.61),(-9.18,13.8,.56),82),
        ('tent',(-11.39,13.21,1.38),(-12.9,15.4,.58),67),
        ('bike',(4.48,1.87,1.07),(5.19,3.4,.66),68),
        ('signs',(2,1.65,1.89),(7.9,6.8,2.33),81),
        ('shoes-sign',(-10.44,1.3,1.62),(-12.8,4.15,2.43),76),
        ('fitness',(5.5,11.1,1.6),(8.18,15.63,1.83),73),
        ('apparel',(-4.7,4.12,1.44),(-5.73,4.44,1.15),69),
        ('weights',(8.75,13.3,1.56),(8.13,15.9,.6),91)]:
    if args[2:] and name not in args[2:]:continue
    cam.location=eye
    cam.rotation_euler=(Vector(look)-Vector(eye)).to_track_quat('-Z','Y').to_euler()
    cam.data.angle=math.radians(fov)
    scene.render.filepath=str(root/'renders'/('room-'+name+'.png'))
    bpy.ops.render.render(write_still=True)
