"""Render reimported FBXs. blender -b --factory-startup -t 3 -P render.py -- names... WORK"""
import bpy, sys, math
from pathlib import Path
from mathutils import Vector as V, Matrix
work=Path(sys.argv[-1]).resolve()
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.render.engine='BLENDER_EEVEE'
scene.render.resolution_x=720
scene.render.resolution_y=540
scene.render.resolution_percentage=100
scene.eevee.taa_render_samples=12
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.world=bpy.data.worlds.new('Sky')
scene.world.use_nodes=True
bg=scene.world.node_tree.nodes.get('Background')
def plain(name,color):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(*color,1)
    return m
family='Circuit' if any(n in sys.argv for n in ['StreetGate','BayArch','Paddock','Entrance','Results','Helmet','Wrapped','Tape']) else 'Timber'
if any(n.startswith(('Rally','Distance')) for n in sys.argv):family='Rally'
if any(n in sys.argv for n in ['Handbell','Spyglass','Lunchbox','Decoy','Vane']):family='Finds'
mat=plain('Timber',(.5,.5,.5))
mat.use_backface_culling=True
nt=mat.node_tree
link=nt.links.new
p=nt.nodes['Principled BSDF']
def tex(name):
    n=nt.nodes.new('ShaderNodeTexImage')
    n.image=bpy.data.images.load(str(work/'out'/(family+'_'+name+'.png')))
    if name!='Base':n.image.colorspace_settings.name='Non-Color'
    if name=='Mask':n.image.alpha_mode='CHANNEL_PACKED'
    return n.outputs
color=tex('Base')
link(color[0],p.inputs['Base Color'])
if family in ('Circuit','Rally'):
    mat.use_backface_culling=False
    link(color[1],p.inputs['Alpha'])
if family=='Finds':
    mat.use_backface_culling=False
    glowmap=tex('Glow')
    glowmap[0].node.image.colorspace_settings.name='sRGB'
    link(glowmap[0],p.inputs['Emission Color'])
    p.inputs['Emission Strength'].default_value=1.8
nm=nt.nodes.new('ShaderNodeNormalMap')
link(tex('Normal')[0],nm.inputs[1])
link(nm.outputs[0],p.inputs['Normal'])
mask=tex('Mask')
sep=nt.nodes.new('ShaderNodeSeparateColor')
link(mask[0],sep.inputs[0]); link(sep.outputs[0],p.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1
link(mask[1],inv.inputs[1]);link(inv.outputs[0],p.inputs['Roughness'])
bpy.ops.mesh.primitive_plane_add(size=200)
ground=plain('Ground',(.145,.136,.112))
bpy.context.object.data.materials.append(ground)
bpy.ops.object.camera_add()
cam=scene.camera=bpy.context.object
cam.data.lens=48
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object
sun.data.angle=.09
bpy.ops.object.light_add(type='POINT',location=(-1,-1.8,2.8))
lamp=bpy.context.object
lamp.data.color=(1,.68,.39)
lamp.data.shadow_soft_size=.23
# Articulated 1.8 m scale silhouette, outside the exported meshes.
ref=plain('Scale',(.075,.087,.089))
figure=[]
def bone(a,b,r,d):
    v=V(b)-V(a)
    bpy.ops.mesh.primitive_cone_add(vertices=24,radius1=r,radius2=d,depth=v.length,location=(V(a)+V(b))*.5)
    o=bpy.context.object;o.rotation_euler=v.to_track_quat('Z','Y').to_euler()
    o.data.materials.append(ref);figure.append(o)
for s in [-1,1]:
    bone((s*.146,0,.06),(s*.12,.02,.52),.042,.072)
    bone((s*.12,.02,.51),(s*.088,0,.969),.073,.1)
    bone((s*.144,-.059,.04),(s*.144,-.059,.103),.072,.057)
    bone((s*.169,0,1.455),(s*.245,.013,1.16),.073,.045)
    bone((s*.245,.013,1.16),(s*.25,-.094,.895),.052,.032)
    bone((s*.25,-.094,.895),(s*.25,-.102,.74),.037,.027)
bone((0,0,.88),(0,0,1.13),.186,.142)
bone((0,0,1.13),(0,0,1.445),.142,.205)
bone((0,0,1.445),(0,0,1.55),.205,.064)
bone((0,0,1.51),(0,0,1.65),.066,.059)
bpy.ops.mesh.primitive_uv_sphere_add(location=(0,0,1.674))
o=bpy.context.object;o.scale=(.096,.108,.126);o.data.materials.append(ref);figure.append(o)
orig=[o.location.copy() for o in figure]
leaf=plain('Dogwood',(.1,.2,.05))
ln=leaf.node_tree
src=ln.nodes.new('ShaderNodeTexImage')
src.image=bpy.data.images.load(str(work/'out'/'Leaves_Base.png'))
ln.links.new(src.outputs[0],ln.nodes['Principled BSDF'].inputs['Base Color'])
ln.links.new(src.outputs[1],ln.nodes['Principled BSDF'].inputs['Alpha'])
glass=plain('Chimney',(.89,.72,.43))
glass.node_tree.nodes['Principled BSDF'].inputs['Alpha'].default_value=.22
glass.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.16
wick=plain('Wick',(.93,.58,.14))
wp=wick.node_tree.nodes['Principled BSDF']
wp.inputs['Emission Color'].default_value=(1,.36,.069,1)
wp.inputs['Emission Strength'].default_value=6
for name in sys.argv[sys.argv.index('--')+1:-1]:
    bpy.ops.import_scene.fbx(filepath=str(work/'out'/(('Chest' if name=='Open' else name)+'.fbx')),use_custom_normals=True)
    objects=list(bpy.context.selected_objects)
    for o in objects:
        print('FBX_CHECK',o.name,len(o.data.loop_triangles));o.data.materials.clear();o.data.materials.append(leaf if '_Leaves' in o.name else glass if '_Glass' in o.name else wick if '_Wick' in o.name else mat)
        if '_Lights' in o.name:
            lit=plain('Gate',(.16,.38,.36))
            bulb=lit.node_tree.nodes['Principled BSDF']
            bulb.inputs['Emission Color'].default_value=(.18,.52,.48,1)
            bulb.inputs['Emission Strength'].default_value=18
            o.data.materials.clear()
            o.data.materials.append(lit)
        if '_Lid' in o.name:
            o.matrix_world=Matrix.Translation((0,.211,.444))@Matrix.Rotation(math.radians(-85 if name=='Open' else 0),4,'X')@o.matrix_world
        if name=='Skid':o.matrix_world=Matrix.Diagonal((1,1,.059,1))@o.matrix_world
        if name=='Helmet':o.location.z=1.55
        if name=='Wrapped':o.matrix_world=Matrix.Translation((0,0,.3))@Matrix.Rotation(math.pi*.5,4,'Y')@o.matrix_world
        if name=='Produce':o.matrix_world=Matrix.Diagonal((1,1,.30,1))@o.matrix_world
        if name in ['Block','Ties','Erratic','Trestle','Shipping','Locker','Picnic']:o.matrix_world=Matrix.Diagonal((1,1,.92,1))@o.matrix_world
    if name=='Results':
        # Mirror the live board's quad placement, using generic example rows only.
        glyphs="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789:.-$'"
        widths=list(map(int,(work/'widths.txt').read_text().split(',')))
        verts=[];faces=[];uv=[]
        for line,row in enumerate(['STANDINGS','YOU 28','A 25','B 18','C 15','D 12','E 7']):
            y=3.55 if not line else 3.15-(line-1)*.32
            px=sum(29 if c==' ' else widths[glyphs.index(c)]+6 for c in row)
            scale=min((.22 if line else .3)/72,3.4/px)
            pen=-(px-6)*scale*.5
            for c in row:
                if c==' ':
                    pen+=29*scale
                    continue
                g=glyphs.index(c)
                w=widths[g]
                u=(1024+g%11*93+3)/2048
                v=1-(g//11*124+99)/2048
                a=2*scale-pen;b=-pen-(w+2)*scale
                low=y-49*scale;high=y+45*scale
                faces.append(list(range(len(verts),len(verts)+4)))
                verts.extend([(a,.076,low),(b,.076,low),(b,.076,high),(a,.076,high)])
                uv.extend([(u,v),(u+(w+4)/2048,v),(u+(w+4)/2048,v+94/2048),(u,v+94/2048)])
                pen+=(w+6)*scale
        for lod in range(2):
            m=bpy.data.meshes.new('Preview')
            m.from_pydata(verts,[],faces)
            layer=m.uv_layers.new()
            for loop,st in zip(layer.data,uv):loop.uv=st
            o=bpy.data.objects.new('Rows_LOD'+str(lod),m)
            m.materials.append(mat)
            scene.collection.objects.link(o)
            objects.append(o)
    if name=='BayArch':
        lens=plain('Lens',(.052,.031,.027))
        lp=lens.node_tree.nodes['Principled BSDF']
        for o in objects[:]:
            if '_Lens' not in o.name:continue
            o.data.materials.clear();o.data.materials.append(lens)
            for i in [-2,-1,1,2]:
                c=o.copy();scene.collection.objects.link(c)
                c.location=(i*.55,.05,3.45)
                objects.append(c)
            o.location=(0,.05,3.45)
    for view,a in [('front',0),('side',1.571),('quarter',.72),('far',.5),('evening',-.68),('night',.41)]:
        far=view=='far'
        for o in objects:o.hide_render=not ('LOD'+str(int(far))) in o.name
        night=view=='night';warm=view=='evening'
        sun.data.energy=0 if night else (5 if warm else 3.2)
        sun.data.color=(1,.57,.28) if warm else (1,.922,.81)
        sun.rotation_euler=(1.34 if warm else .71,.15,-.93)
        lamp.data.energy=340 if night else 0
        bg.inputs[0].default_value=(.58,.74,1,1)
        bg.inputs[1].default_value=.045 if night else (.32 if warm else .68)
        v=V((math.sin(a),-math.cos(a),0))
        right=V((math.cos(a),math.sin(a),0))
        wide=name in ['Fence','Studs','Privy','Lumber','Pry','Nails']
        for o,loc in zip(figure,orig):o.location=loc+right*(1.79 if wide else 1.28)-v*.68
        cam.data.lens=20 if name=='Fence' and view=='side' else 30 if name in ['Fence','Studs'] else (36 if wide else 48)
        target=V((0,0,1.14 if name in ['Studs','Privy'] else .71))+right*.15
        close=name=='Ballgame' and not far
        if close:
            target=V((-.039,0,.078))
            for o,loc in zip(figure,orig):o.location=loc+right*.37-v*.32
        cam.location=v*(30 if far else (1.02 if close else 4))+V((0,0,.539 if close else 1.62))
        if name in ['Chest','Open','Lantern'] and not far:
            l=name=='Lantern'
            target=V((0,0,.206 if l else (.431 if name=='Open' else .262)))
            cam.location=v*(1.01 if l else 1.83)+V((0,0,.501 if l else 1.12))
            for ob,loc in zip(figure,orig):ob.location=loc+right*(.441 if l else .729)-v*.429
        if family=='Finds':
            target=V((0,0,{'Handbell':.21,'Spyglass':.075,'Lunchbox':.14,'Decoy':.12,'Vane':.219}[name]))
            cam.data.lens=78
            cam.location=-v*(16 if far else 2)+V((0,0,.647))
            lamp.location=(-.71,1.3,2.25)
            if night:lamp.data.energy=170
            for ob,loc in zip(figure,orig):ob.location=loc-right*.4+v*.62
        if name=='StreetGate':
            target=V((0,0,1.71))
            if view=='side':target.z=1.85
            cam.data.lens=31
            cam.location=-v*(40 if far else 8)+V((0,0,1.24))
            lamp.location=(-2,2.6,4.85)
            if night:lamp.data.energy=620
            for ob,loc in zip(figure,orig):ob.location=loc-right*4.13+v*2.34
        if family=='Rally':
            gate=name in ['RallySTART','RallyFINISH','RallySPLIT1','RallySPLIT2']
            long=name in ['RallyTape','RallyFence','RallyBarrier']
            reach=(14.7 if view=='side' else 10.35) if gate else 5.21 if long else 4.32
            lamp.location=(-2,3,6.2) if gate else (-1.4,2.1,3.7)
            if night:lamp.data.energy=1200 if gate else 520
            cam.data.lens=32 if gate or long else 45
            target=V((0,0,2.34 if gate else .65 if long else 1))
            cam.location=-v*(20 if far else reach)+V((0,0,1.62))
            for ob,loc in zip(figure,orig):ob.location=loc-right*(4.94 if gate else 2.26 if long else 1.34)+v*.78
        if name=='Results':
            cam.data.lens=29
            target.z=2.11
            cam.location=-v*(30 if far else 6.97)+V((0,0,1.62))
            for ob,loc in zip(figure,orig):ob.location=loc-right*2.83+v
        if name=='Tape':
            for ob,loc in zip(figure,orig):ob.location=loc+right*1.95-v*.7+V((0,1.5,0))
            target=V((0,1.5,.54))
            cam.data.lens=33
            cam.location=target+v*(30 if far else 4.25)+V((0,0,1.08))
        if name=='Blind':cam.data.lens=36
        if name=='Helmet':
            target=V((0,0,1.415))
            cam.location=v*(30 if far else 1.453)+V((0,0,1.62))
            for ob,loc in zip(figure,orig):ob.location=loc+right*.587-v*.35
        if name=='Skid' and not far:
            target.z=.16
            cam.location=v*1.36+V((0,0,.512))
            for ob,loc in zip(figure,orig):ob.location=loc+right*.66-v*.451
        if name=='Pitchfork':target.z=.95
        if name in ['Entrance','Paddock','BayArch']:
            for ob in figure:ob.hide_render=False
            gate=name=='BayArch'
            cam.data.lens=32 if gate else 31
            target.z=2.48 if gate else 1.32
            cam.location=-v*(30 if far else (13 if gate else 4.7))+V((0,0,1.62))
            for ob,loc in zip(figure,orig):ob.location=loc-right*(7.03 if gate else 2.26)+v*1.13
            if gate:
                lp.inputs['Emission Color'].default_value=(.053,.77,.216,1) if view in ['quarter','night'] else (.94,.042,.023,1)
                lp.inputs['Emission Strength'].default_value=0 if view=='side' else 1.5

        if name in ['Raft','Wagon','Stand']:
            cam.data.lens={'Wagon':26,'Stand':27,'Raft':34}[name]
            if name=='Wagon':
                target.x=.81
                cam.data.lens=19 if view=='side' else 24
                if view=='side':cam.location=v*6.5+V((0,0,1.62))
                if view=='evening':cam.location=V((-2.4,4.25,1.22))
            if name=='Stand':
                cam.location=v*(30 if far else 8.7)+V((0,0,1.62))
                target.z=3.02
            for ob,loc in zip(figure,orig):ob.location=loc+right*(3.12 if name=='Wagon' else 1.75)-v*.69
        if name in ['Barn','Ruin']:
            large=name=='Barn'
            cam.data.lens=32
            cam.location=v*(30 if far else (11.8 if large else 6.2))+V((0,0,1.62))
            target=V((0,0,1.94 if large else 1.19))
            for o,loc in zip(figure,orig):o.location=loc+right*(4.83 if large else 2.49)+v*.46
        cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath=str(work/'renders'/f'{name}-{view}.png')
        bpy.ops.render.render(write_still=True)
    for o in objects:bpy.data.objects.remove(o,do_unlink=True)
