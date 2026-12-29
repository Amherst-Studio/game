"""Run from the repository root with Blender -b --factory-startup -P tools/quests88/man.py."""
import bpy, subprocess, tempfile, math, random
import numpy as np
from math import sin,cos,pi
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform
bpy.ops.wm.read_factory_settings(use_empty=True)
tmp=tempfile.TemporaryDirectory(dir='.')
out=Path('Assets/Resources/Props32Town').resolve()
out.mkdir(parents=True,exist_ok=True)
def source(name):
    p=Path(tmp.name,name).resolve()
    p.write_bytes(subprocess.check_output(['git','show','HEAD:Assets/MetaHumans/People/Walter/'+name]))
    return str(p)
bpy.ops.import_scene.fbx(filepath=source('Walter_near.fbx'))
cast=bpy.data.objects['Walter_near']
rig=bpy.data.objects['Rig']
hair=bpy.data.objects['Walter_near_hair']
hair.hide_render=True
verts=cast.data.vertices
cast.data.calc_loop_triangles()
tri=[t.vertices[:] for t in cast.data.loop_triangles]
tree=BVHTree.FromPolygons([v.co for v in verts],tri,all_triangles=True)
def transfer(p):
    q,n,i,d=tree.find_nearest(p)
    a,b,c=[verts[k] for k in tri[i]]
    w=barycentric_transform(q,a.co,b.co,c.co,Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1)))
    groups={}
    for v,f in zip((a,b,c),w):
        for g in v.groups:
            name=cast.vertex_groups[g.group].name
            groups[name]=groups.get(name,0)+max(0,f)*g.weight
    best=sorted(groups.items(),key=lambda item:-item[1])[:4]
    total=sum(v for _,v in best)
    return {k:v/total for k,v in best if v>0}
# Pigment worn off the ridges of canvas. The other strips are knit, wool and salt-and-pepper hair.
rng=np.random.default_rng(88)
random.seed(88)
y,x=np.indices((128,1024),dtype='f')
colors=[(90,94,67),(120,118,84),(61,64,46),(68,77,82),(105,59,43),(114,114,109),(48,47,42),(169,138,81)]
atlas=[]
for i,color in enumerate(colors):
    flecks=rng.normal(size=x.shape)
    thread=np.sin
    fade=7*thread(.042*x+.37*thread(y*.25))+5*thread(y*.13+thread(x*.05))+5*thread(1.5*x+2*y)
    value=fade+flecks*9
    if i in (3,4):
        value+=12*thread(x*.6)+6*thread(x*.6+2*y)
    if i==5:
        value=20*flecks+28*thread(2*x+thread(.24*y+.04*x))+17*thread(.41*x+.09*y)-.14*(y-64)+17*thread(.105*x+.05*y)
    if i in (1,2):
        value+=((abs(y-10)<2)|(abs(y-118)<2))*(35*(x%10<7)-17)
    atlas.append(np.clip((np.array(color)+value[:,:,None])/255,0,1))
texture=bpy.data.images.new('Field coat',1024,1024,alpha=False)
pixels=np.ones((1024,1024,4),dtype='f')
pixels[:,:,:3]=np.concatenate(atlas)
texture.pixels.foreach_set(pixels.ravel())
texture.filepath_raw=str(out/'Rider88Cloth.png')
texture.file_format='PNG'
texture.save()
def material(image):
    m=bpy.data.materials.new('Canvas')
    m.use_nodes=True
    nodes=m.node_tree.nodes
    tex=nodes.new('ShaderNodeTexImage')
    tex.image=image
    bs=nodes.get('Principled BSDF')
    bs.inputs['Roughness'].default_value=.87
    m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    return m
cast.data.materials.clear()
cast.data.materials.append(material(bpy.data.images.load(source('Walter_look0.png'))))
positions=[];weights=[];uv=[];faces=[]
def point(p,u,v,k,w=None):
    positions.append(p)
    weights.append(transfer(p) if w is None else w)
    uv.append((u,(k+.027+.946*v)/8))
    return len(positions)-1
def grid(m,n,func,reverse=False):
    rows=[[func(i/m,j/n) for i in range(m+1)] for j in range(n+1)]
    for a,b in zip(rows,rows[1:]):
        for i in range(m):
            f=(a[i],a[i+1],b[i+1],b[i])
            faces.append(f[::-1] if reverse else f)
# Cut the sleeves and shoulder yoke directly from the same arm mesh.
used={}
for t in tri:
    p=sum((verts[k].co for k in t),Vector())/3
    if p.z>1.513 or abs(p.x)<.065 and p.z>1.495:continue
    if p.z<1.375 and (abs(p.x)<.172 or p.z<.99 or (abs(p.x)*.54-p.y*.65-p.z*.54)>-.233):continue
    if p.z<1.23 and abs(p.x)<.222:continue
    f=[]
    for i in t:
        if i not in used:
            v=verts[i]
            x,y,z=v.co
            p=v.co+v.normal*(.02+.003*sin(91*z+48*abs(x)))
            used[i]=point(p,x+.5,(z*1.45+y*.95-.98)%1,0,{cast.vertex_groups[g.group].name:g.weight for g in v.groups})
        f.append(used[i])
    faces.append(f)
# March outward from the spine to the skin. Stop at the first surface so the torso misses the arms.
def shell(a,z,offset):
    center=Vector((0,-.031,max(1.035,z)))
    d=Vector((sin(a),-cos(a),0))
    hit=tree.ray_cast(center,d)[0]
    if hit is None:raise ValueError(a,z)
    p=hit+d*(offset+.004*cos(a*13+z*4)+.003*sin(a*24+z*13))
    p.z=z
    return p
def gap(z):return .21+.33*max(0,(z-1.16)/.27)+.12*max(0,(1.05-z)/.22)
def jacket(u,v):
    z=.837+.596*v+.008*cos(15*u)*max(0,1-9*v)
    a=gap(z)+(2*pi-2*gap(z))*u
    return point(shell(a,z,.03+.018*max(0,(1-z)/.17)),u,v,0)
grid(78,32,jacket)
for side in (-1,1):
    def lapel(u,v):
        z=.84+.601*v
        a=side*(gap(z)-.052+u*(.115+.22*max(0,(z-1.24)/.2)))
        p=shell(a,min(z,1.433),.012+.034*sin(pi*u)+.02*v**6+.018*max(0,(1-z)/.17))
        p.z=z
        return point(p,v,u,1)
    grid(7,35,lapel,side<0)
    # Keep the placket on the same skin weights as its brass snaps.
    for h in (.906,1.014,1.122,1.23,1.338):
        def snap(u,v):
            a=side*(gap(h)-.052+.5*(.115+.22*max(0,(h-1.24)/.2)))+.036*v*sin(u*2*pi)
            z=h+.007*v*cos(u*2*pi)
            p=shell(a,z,.047+.018*max(0,(1-z)/.17)+.02*((z-.84)/.601)**6+.002*(1-v))
            return point(p,.12*u,v,7)
        if side==1:grid(10,2,snap)
    for z0,h,w in [(1.203,.131,.092),(.935,.128,.109)]:
        for flap in (0,1):
            def pocket(u,v):
                a=.44+u*w/.165
                z=z0+h*(v if not flap else .76+.31*v)-.012*sin(u*pi)*(1-v)
                return point(shell(side*a,z,.041+.008*sin(u*pi)+flap*.009),u*.25,v,1 if flap else 0)
            grid(9,7,pocket,side<0)
# A folded scarf rides up behind the neck.
def scarf(u,v):
    a=u*2*pi
    r=.108+.012*sin(3*pi*v)+.008*cos(a*3)
    z=1.426+.115*v-.035*cos(a)+.009*sin(2*a+v)
    p=(r*sin(a),-.019-r*1.22*cos(a),z)
    return point(p,u,v,4 if v<.7 else 3,{'neck_01':.48,'spine_05':.52})
grid(56,16,scarf)
# The cuff overlaps the brow, then the crown folds toward the back.
head={'head':1}
rings=[(.094,.112,1.696),(.103,.12,1.7),(.104,.119,1.742),(.096,.111,1.746),(.093,.105,1.742),(.091,.103,1.766),(.080,.094,1.79),(.066,.071,1.808),(.036,.049,1.821),(.001,.001,1.829)]
def hat(u,v):
    i=round(v*(len(rings)-1))
    rx,ry,z=rings[i]
    a=u*2*pi
    p=(rx*sin(a)+.02*v**4,-.016-ry*cos(a)+.031*v**4,z+(.018*cos(a)+.005*sin(a))*(1-v))
    return point(p,u,v,3,head)
grid(72,len(rings)-1,hat)
# One continuous beard surface, including the lip opening and uneven ends.
def whiskers(u,v):
    t=u*2-1
    x=.079*sin(t*pi/2)
    q=abs(t)
    ztop=1.626+.039*q**3-.016*sin(q*pi)**2+.002*sin(t*63)
    low=1.516+.079*q**1.68+.009*sin(t*57)+random.uniform(-.008,.008)
    z=low+(ztop-low)*v
    y=-.129+.107*q**1.69-.003*(1-v)+.003*cos(73*t+v*4)+random.uniform(-.002,.002)
    y+=.027*math.exp(-((z-1.605)/.006)**2-(x/.029)**4)
    return point((x*(.85+.15*v),y,z),u,v,5,head)
grid(74,16,whiskers)
mesh=bpy.data.meshes.new('Rider88')
mesh.from_pydata(positions,[],faces)
mesh.update()
layer=mesh.uv_layers.new()
for loop in mesh.loops:layer.data[loop.index].uv=uv[loop.vertex_index]
for p in mesh.polygons:p.use_smooth=True
obj=bpy.data.objects.new(mesh.name,mesh)
bpy.context.collection.objects.link(obj)
mesh.materials.append(material(bpy.data.images.load(texture.filepath_raw)))
for i,groups in enumerate(weights):
    for name,val in groups.items():
        (obj.vertex_groups.get(name) or obj.vertex_groups.new(name=name)).add([i],val,'REPLACE')
obj.parent=rig
obj.modifiers.new('Cast','ARMATURE').object=rig
bpy.ops.object.select_all(action='DESELECT')
obj.select_set(True);rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(out/'Rider88.fbx'),use_selection=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True)
print('RIDER88',len(mesh.loop_triangles))
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=5
scene.render.resolution_x=720;scene.render.resolution_y=720
scene.world=bpy.data.worlds.new('Cloud')
scene.world.color=(.27,.32,.37)
for pos,power in [((-2,-3,4),210),((2,1,3),160),((2,-3,1),85)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    o=bpy.context.object;o.data.energy=power;o.data.size=2
    o.rotation_euler=(Vector((0,0,1.4))-o.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add()
cam=scene.camera=bpy.context.object;cam.data.lens=60
for i,pos in enumerate([(.21,-2,1.48),(1.78,-.91,1.49)],1):
    cam.location=pos
    cam.rotation_euler=(Vector((0,-.024,1.326))-cam.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(Path(f'../_builds/quests88/man{i}.png').resolve())
    bpy.ops.render.render(write_still=True)
