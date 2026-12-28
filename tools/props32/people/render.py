"""Sizing review, using local Afterhours scale dummies only. Keep WORK outside Unity.
Blender 5.2 -b --factory-startup -t 3 -P render.py -- WORK measure
Then run pattern.ps1 WORK. Regenerate the art in WORK/out with cloth.py, print.py,
cape.py, millinery.py, desk.py and harvest.py, one at a time with -- WORK.
Render one or more names from sheet.ps1, e.g. -- WORK F,M,Straw,Desk,GiantPumpkin
Optionally supply views after the names. These stills illustrate fabric and size.
The print, handheld objects and hat offsets are proxies for live animation.
"""
import bpy,sys,pathlib,math
from mathutils import Vector,Matrix
root=pathlib.Path(sys.argv[sys.argv.index('--')+1]).resolve()
names=['Pelvis','Spine2','Neck','L Thigh','R Thigh','L Calf','L UpperArm','L Forearm','L Hand','R UpperArm','R Forearm','R Hand','R Calf','L Foot','R Foot','Head','LEye']
def dummy(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(next(root.glob(name+'*.fbx'))))
    body=next(o for o in bpy.context.scene.objects if o.type=='MESH')
    rig=body.parent
    bones=[rig.data.bones['Bip01 '+n] for n in names]
    return body,rig,bones
def measure(name):
    body,rig,bones=dummy(name)
    def xyz(v):return (v.x,v.z,-v.y)
    with open(root/(name+'.txt'),'w') as out:
        for b in bones:print(*xyz(rig.matrix_world@b.head_local),file=out)
        print(len(body.data.vertices),file=out)
        for v in body.data.vertices:
            g=body.vertex_groups[max(v.groups,key=lambda x:x.weight).group].name[6:]
            joint=names.index(g) if g in names else (0 if g=='Spine' else 1)
            print(*xyz(body.matrix_world@v.co),*xyz((body.matrix_world.to_3x3()@v.normal).normalized()),joint,file=out)
        for t in body.data.loop_triangles:
            if body.data.polygons[t.polygon_index].material_index in (0,1) and (body.matrix_world@t.center).z>.08:print(*t.vertices,file=out)
if 'measure' in sys.argv:
    for name in ['F','M']:measure(name)

def material(name,color):
    m=bpy.data.materials.new(name);m.use_nodes=True
    p=m.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value=(*color,1)
    p.inputs['Roughness'].default_value=.74
    return m
def cloth(atlas):
    m=material('Workwear',(.45,.41,.38))
    nt=m.node_tree;p=nt.nodes['Principled BSDF']
    def tex(suffix):
        n=nt.nodes.new('ShaderNodeTexImage');n.image=bpy.data.images.load(str(root/'out'/(atlas+'_'+suffix+'.png')))
        if suffix!='Base':n.image.colorspace_settings.name='Non-Color'
        if suffix=='Mask':n.image.alpha_mode='CHANNEL_PACKED'
        return n
    c,n,k=map(tex,['Base','Normal','Mask'])
    nt.links.new(c.outputs['Color'],p.inputs['Base Color'])
    sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(k.outputs['Color'],sep.inputs['Color'])
    nt.links.new(sep.outputs['Red'],p.inputs['Metallic'])
    inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1
    nt.links.new(k.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
    nm=nt.nodes.new('ShaderNodeNormalMap');nt.links.new(n.outputs['Color'],nm.inputs['Color']);nt.links.new(nm.outputs['Normal'],p.inputs['Normal'])
    return m
def garment(name,level,rig,bones,m):
    points=[];faces=[];uv=[];weights=[]
    for line in (root/(name+str(level)+'.mesh')).read_text().splitlines():
        op,*a=line.split()
        if op=='f':faces.append(tuple(map(int,a)))
        else:
            points.append(tuple(map(float,a[:3])));uv.append(tuple(map(float,a[3:5])));weights.append(list(map(float,a[5:])))
    mesh=bpy.data.meshes.new('Cut')
    mesh.from_pydata(points,[],faces);mesh.update()
    layer=mesh.uv_layers.new()
    for loop in mesh.loops:
        u,v=uv[loop.vertex_index]
        layer.data[loop.index].uv=(u,v)
    for f in mesh.polygons:f.use_smooth=True
    obj=bpy.data.objects.new('Garment',mesh);bpy.context.collection.objects.link(obj);mesh.materials.append(m)
    groups=[obj.vertex_groups.new(name=b.name) for b in bones]
    for i,w in enumerate(weights):
        for index,weight in zip(w[::2],w[1::2]):
            if weight:groups[int(index)].add([i],weight,'REPLACE')
    obj.modifiers.new('Skin','ARMATURE').object=rig
    return obj
def render(name,views):
    wide=name in ('Desk','GiantPumpkin')
    if name=='Desk':
        body,rig,bones=dummy('M')
        body.data.materials.clear()
        body.data.materials.append(material('Scale',(.16,.18,.19)))
        for f in body.data.polygons:f.material_index=0
        rig.delta_location.y=-.63
        rig.delta_rotation_euler.z=math.pi
        m=cloth('Desk')
        bpy.ops.import_scene.fbx(filepath=str(root/'out'/'Desk.fbx'))
        outfits=[bpy.data.objects['Desk_LOD'+str(i)] for i in range(2)]
        for o in outfits+[bpy.data.objects['Lamp_LOD0']]:o.data.materials.append(m)
        bpy.ops.object.light_add(type='POINT',location=(.46,0,1.34))
        desk=bpy.context.object;desk.data.color=(1,.76,.54);desk.data.shadow_soft_size=.038
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,radius=.046,location=(.46,0,1.34))
        bulb=material('Bulb',(.92,.83,.69))
        p=bulb.node_tree.nodes['Principled BSDF']
        p.inputs['Emission Color'].default_value=(1,.8,.54,1)
        bpy.context.object.data.materials.append(bulb)
    elif name=='GiantPumpkin':
        body,rig,bones=dummy('M')
        body.data.materials.clear()
        body.data.materials.append(material('Scale',(.16,.18,.19)))
        for f in body.data.polygons:f.material_index=0
        rig.delta_location.x=1.29;rig.delta_location.y=1.1
        rig.delta_rotation_euler.z=.18
        m=cloth('Things')
        bpy.ops.import_scene.fbx(filepath=str(root/'out'/'GiantPumpkin.fbx'))
        outfits=[bpy.data.objects['GiantPumpkin_LOD'+str(i)] for i in range(2)]
        for o in outfits:o.data.materials.append(m)
    elif len(name)==1:
        body,rig,bones=dummy('F' if name in'FDTWAE N' else 'M')
        body.data.materials.clear()
        body.data.materials.append(material('Scale model',(.16,.18,.19)))
        for f in body.data.polygons:f.material_index=0
        m=cloth('Cloth')
        if name=='A':
            bpy.ops.import_scene.fbx(filepath=str(root/'out'/'Cape.fbx'))
            outfits=[bpy.data.objects['Cape_LOD'+str(i)] for i in range(2)]
            for o in outfits:
                o.data.materials.append(m)
                for v in o.data.vertices:
                    pt=o.matrix_world@v.co
                    pt.z=1.454+(pt.z-1.521)*.94
                    pt.y+=.04
                    v.co=o.matrix_world.inverted()@pt
        elif name=='P':
            # Illustrate the print on the scale model only. In the game it uses People20 UVs.
            printmat=material('Print',(.2,.3,.4))
            nt=printmat.node_tree
            tex=nt.nodes.new('ShaderNodeTexImage')
            tex.image=bpy.data.images.load(str(root/'out'/'Print.png'))
            nt.links.new(tex.outputs['Color'],nt.nodes['Principled BSDF'].inputs['Base Color'])
            body.data.materials.append(printmat)
            for f in body.data.polygons:
                c=body.matrix_world@f.center
                if .86<c.z<1.513 and abs(c.x)<.54:
                    f.material_index=1
                    for i in f.loop_indices:
                        v=body.matrix_world@body.data.vertices[body.data.loops[i].vertex_index].co
                        body.data.uv_layers.active.data[i].uv=(v.x*1.5+v.y*.5,v.z*1.5)
        else:outfits=[garment(name,i,rig,bones,m) for i in range(2)]
    else:
        body,rig,bones=dummy('F' if female else 'M')
        body.data.materials.clear()
        body.data.materials.append(material('Scale model',(.16,.18,.19)))
        for f in body.data.polygons:f.material_index=0
        m=cloth('Trims')
        bpy.ops.import_scene.fbx(filepath=str(root/'out'/(name+'.fbx')))
        outfits=[bpy.data.objects[name+'_LOD'+str(i)] for i in range(2)]
        for o in outfits:
            o.data.materials.append(m)
            if name not in ("Wig","Gourd","LanternHead"):o.scale.x*=.92;o.scale.y*=.96
            o.location=(0,.027 if female else -.003,(1.722 if female else 1.82)-dict(Wig=.242,LanternHead=.285,Gourd=1.10,StemCap=.068,Beret=.042,Driver=.060,Straw=.065,Bucket=.099,Hardhat=.102).get(name,.079))
        if name in ('Cello','Pack'):
            for o in outfits:
                o.scale=(1,1,1)
                o.location=(0,.317,.633) if name=='Cello' else (0,.278,.94)
        if name in ('Folder','Phones','Whistle'):
            for o in outfits:
                o.scale=(1,1,1)
                o.location=dict(Folder=(0,0,0),Phones=(0,-.002,1.637),Whistle=(0,-.179,1.222))[name]
                if name=='Folder':o.matrix_world=Matrix.Translation((.202,-.114,.881))@Matrix.Rotation(1.18,4,'Z')@Matrix.Rotation(-.23,4,'X')@o.matrix_world
        if name in ('Pizza','Yarn','Slipper','Placard'):
            for o in outfits:
                o.scale=(1,1,1)
                o.location=dict(Pizza=(0,-.355,.994),Yarn=(.116,-.191,1.04),Slipper=(.117,.0145,-.005),Placard=(0,-.185,.951))[name]
                if name=='Slipper':
                    bpy.context.view_layer.update()
                    o.matrix_world=Matrix.Translation(o.location)@Matrix.Rotation(.25,4,'Z')@Matrix.Translation(-o.location)@o.matrix_world
        if name=='Goose':
            rig.delta_location.x=.99
            rig.delta_location.y=1.13
            for o in outfits:o.location=(0,0,0);o.scale=(1,1,1)
        if name=='Gourd':
            bpy.ops.import_scene.fbx(filepath=str(root/'out'/'StemCap.fbx'))
            cap=[bpy.data.objects['StemCap_LOD'+str(i)] for i in range(2)]
            for o in cap:o.data.materials.append(m);o.location=(0,-.003,1.752)
    if not wide and 'pose' in views:
        for b,angle in [(bones[6],.59),(bones[9],-.59)]:
            pb=rig.pose.bones[b.name]
            at=rig.matrix_world@b.head_local
            pb.matrix=rig.matrix_world.inverted()@Matrix.Translation(at)@Matrix.Rotation(angle,4,'Y')@Matrix.Translation(-at)@rig.matrix_world@pb.matrix
            bpy.context.view_layer.update()
    s=bpy.context.scene;s.render.engine='BLENDER_EEVEE'
    if hasattr(s.eevee,'taa_render_samples'):s.eevee.taa_render_samples=12
    s.render.resolution_x,s.render.resolution_y=(800,720) if wide else (640,760);s.render.resolution_percentage=100
    s.world=bpy.data.worlds.new('Studio')
    s.world.use_nodes=True
    bg=s.world.node_tree.nodes.get('Background')
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.012))
    bpy.context.object.data.materials.append(material('Floor',(.135,.15,.16)))
    bpy.ops.object.camera_add();cam=bpy.context.object;s.camera=cam
    def aim(obj,at):obj.rotation_euler=(Vector(at)-obj.location).to_track_quat('-Z','Y').to_euler()
    def light(pos,size):
        bpy.ops.object.light_add(type='AREA',location=pos)
        l=bpy.context.object;l.data.shape='DISK';l.data.size=size;aim(l,(0,0,1));return l
    key=light((-2,-3,4),3);rim=light((1,2,2.6),1.7)
    for view in views:
        far=view=='far';night=view=='lamp';late=view=='sunset'
        if name=='Desk':
            name='Desk'
            desk.data.use_shadow=False
            desk.data.energy=38 if night else 0
            p.inputs['Emission Strength'].default_value=8 if night else 0
            outfits[0].hide_render=far;outfits[1].hide_render=not far
            angle=math.radians(dict(front=0,side=90,back=146,lamp=26,sunset=-31).get(view,32))
            d=18 if far else 2.5
            cam.location=(d*math.sin(angle),d*math.cos(angle),1.57)
            cam.data.lens=39 if far else 49
            aim(cam,(0,0,.865))
            key.location=(.55,-.6,2.8) if night else (-3,-1,1.55) if late else (-2,3,4)
            aim(key,(0,0,1))
            key.data.size=.28 if night or late else 3
            key.data.energy=0 if night else 440 if late else 375
        elif name=='GiantPumpkin':
            name='GiantPumpkin'
            outfits[0].hide_render=far;outfits[1].hide_render=not far
            angle=math.radians(dict(front=0,side=90,back=146,lamp=26,sunset=-31).get(view,23))
            d=22 if far else 2
            rig.delta_location.x=1.52*math.cos(angle)-1.04*math.sin(angle)
            rig.delta_location.y=1.52*math.sin(angle)+1.04*math.cos(angle)
            cam.location=(d*math.sin(angle),-d*math.cos(angle),1.57)
            cam.data.lens=35 if far else 26
            aim(cam,(0,0,.74))
            key.location=(.62,-1.18,2.8) if night else (-3,-1,1.55) if late else (-2,-3,4)
            aim(key,(0,0,1))
            key.data.size=.28 if night or late else 3
            key.data.energy=105 if night else 440 if late else 375
        elif len(name)==1:
            if name!='P':outfits[0].hide_render=far;outfits[1].hide_render=not far
            angle=math.radians(dict(side=90,front=0,back=159,sunset=-43,lamp=29).get(view,33))
            d=25 if far else 1.5
            cam.location=(d*math.sin(angle),-d*math.cos(angle),1.31 if not far else 1.65)
            if name=='E' and not far:
                cam.location=(d*math.sin(angle),-d*math.cos(angle),1.6)
            cam.data.lens=34 if far else 122 if name=='E' else 32 if name in 'FDTWAEN' else 29
            aim(cam,(0,0,1.57 if name=='E' and not far else .98 if not far else .85))
            key.location=(.55,-.6,2.8) if night else (-3,-1,1.55) if late else (-2,-3,4)
            aim(key,(0,0,1))
            key.data.size=.28 if night or late else 3
            key.data.energy=85 if night else 440 if late else 375
        else:
            if name!='P':outfits[0].hide_render=far;outfits[1].hide_render=not far
            if name=='Gourd':cap[0].hide_render=far;cap[1].hide_render=not far
            angle=math.radians(dict(side=90,front=0,back=159,sunset=-43,lamp=29).get(view,33))
            if name in ('Cello','Pack') and view in ('pose','lamp','sunset'):angle+=math.pi
            d=25 if far else 1.5
            cam.location=(d*math.sin(angle),-d*math.cos(angle),1.31 if not far else 1.65)
            if name=="Goose" and not far:cam.location=(d*math.sin(angle),-d*math.cos(angle), .82)
            elif name=="Slipper" and not far:cam.location=(d*math.sin(angle),-d*math.cos(angle),.42)
            elif not far:
                cam.location=(d*math.sin(angle),-d*math.cos(angle),1.74)
            cam.data.lens=34 if far else 31 if name in ("Gourd","Cello","Pack") else 102 if name=="Whistle" else 59 if name=="Folder" else 55 if name in ("Pizza","Yarn","Slipper","Placard") else 41 if name=="Goose" else 76
            aim(cam,(0,0,( .43 if name=="Goose" else .11 if name=="Slipper" else 1.10 if name in ("Pizza","Yarn","Placard") else 1.34 if name=="Whistle" else 1.06 if name=="Folder" else 1.1 if name in ("Gourd","Cello","Pack") else 1.605 if female else 1.68) if not far else .85))
            key.location=(.55,-.6,2.8) if night else (-3,-1,1.55) if late else (-2,-3,4)
            aim(key,(0,0,1))
            key.data.size=.28 if night or late else 3
            key.data.energy=85 if night else 440 if late else 375
        key.data.color=(1,.68,.38) if night else (1,.49,.22) if late else (1,.94,.85)
        rim.data.energy=18 if night else 120 if late else 195
        rim.data.color=(.45,.66,1)
        bg.inputs[0].default_value=(.23,.29,.38,1)
        bg.inputs[1].default_value=.055 if night else .48 if late else .95
        s.render.filepath=str(root/'renders'/(name+'-'+view+'.png'))
        bpy.ops.render.render(write_still=True)
if 'measure' not in sys.argv:
    (root/'renders').mkdir(exist_ok=True)
    args=sys.argv[sys.argv.index('--')+2:]
    for name in args[0].split(','):
        render(name,args[1:] or ['front','side','back','pose','sunset','lamp','far'])
