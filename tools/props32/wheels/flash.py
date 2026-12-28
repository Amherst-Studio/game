"""Blender review only. Arguments are the town's Cars18/fleet.bytes and the work folder."""
import struct,json
import sys,bpy,math
from pathlib import Path
from mathutils import Vector
file,home=sys.argv[-2:]
with open(file,'rb') as f:
    _,n=struct.unpack('<II',f.read(8))
    police=8
    b=json.loads(f.read(n))['bodies'][police]
    # Three levels of shell, glass and wheels per car. Stop at the close body.
    for j in range(police*9+1):
        n,a,t,*dims=struct.unpack('<iii6f',f.read(36))
        raw=f.read(n*14)
        ids=f.read((a+t)*2)
    pts=[(tuple(dims[i]+p[i]*dims[i+3]/65535 for i in range(3)),p[5:]) for p in struct.iter_unpack('<HHHhhHH',raw)]

# Review of the game-space overlay, never an export of the car.
s=bpy.context.scene
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete()
normals=[]
for p in struct.iter_unpack('<HHHhhHH',raw):
    x,y=p[3]/32767,p[4]/32767
    z=1-abs(x)-abs(y)
    if z<0:x,y=math.copysign(1-abs(y),x),math.copysign(1-abs(x),y)
    normals.append(Vector((x,y,z)).normalized())
def world(v):return (-v.x,-v.z,v.y)
def obj(name,v,tri,c,em=0):
    m=bpy.data.meshes.new(name)
    m.from_pydata(v,[],tri)
    ob=bpy.data.objects.new(name,m)
    s.collection.objects.link(ob)
    mat=bpy.data.materials.new(name)
    mat.use_nodes=True
    bs=mat.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=(*c,1)
    bs.inputs['Emission Color'].default_value=(*c,1)
    bs.inputs['Emission Strength'].default_value=em
    m.materials.append(mat)
    return ob
verts=[Vector(p) for p,uv in pts]
base=[]
sides=[[],[]]
for tri in struct.iter_unpack('<HHH',ids):
    q=[verts[i] for i in tri]
    center=sum(q,Vector())/3
    if min(p.y for p in q)<1.08:continue
    base.append(tri[::-1])
    if min(p.y for p in q)<1.422 or abs(center.x)<.155:continue
    for side,col in enumerate(['red','blue']):
        if any(l['kind']==col and (center-Vector(l['at'])).length<.15 for l in b['flash']):
            sides[side].append((tri[::-1],1.428<center.y<1.465))
obj('roof',[world(p) for p in verts],base,(.066,.079,.09))
lamps=[]
for i,tri in enumerate(sides):
    print(i,len(tri),sum(core for ids,core in tri),flush=True)
    color=[(1,.025,.012),(.015,.085,1)][i]
    for k in [0,1]:
        lamps.append(obj(str(i)+str(k),[world(p+n*.002) for p,n in zip(verts,normals)],
                         [ids for ids,core in tri if core==k],color,.8 if k==0 else 2.7))
s.render.engine='BLENDER_EEVEE'
s.eevee.taa_render_samples=8
s.render.resolution_x=800
s.render.resolution_y=400
s.render.resolution_percentage=100
s.world.use_nodes=True
bpy.ops.object.camera_add()
cam=s.camera=bpy.context.object
cam.location=(.68,-2.55,2.14)
cam.rotation_euler=(Vector((0,.28,1.4))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.lens=66
bpy.ops.object.light_add(type='POINT',location=(0,.28,1.69))
light=bpy.context.object
light.data.shadow_soft_size=.18
light.data.use_shadow=False
for mode in ('day','night','evening','off'):
    for i in range(2 if mode in ('day','night') else 1):
        s.world.node_tree.nodes.get('Background').inputs[0].default_value={'day':(.55,.63,.75,1),'night':(.024,.033,.06,1),'evening':(.46,.24,.16,1),'off':(.44,.51,.62,1)}[mode]
        for j,o in enumerate(lamps):o.hide_render=j//2!=i or mode=='off'
        light.data.energy=4 if mode=='night' else 0
        light.location.x=.27 if i==0 else -.27
        light.data.color=(1,.025,.012) if i==0 else (.025,.09,1)
        s.render.filepath=str(Path(home)/'renders'/('police-'+mode+str(i)+'.png'))
        bpy.ops.render.render(write_still=True)
