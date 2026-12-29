"""Giant field pumpkin, Blender 5.2 -b --factory-startup -t 3 -P harvest.py -- WORK"""
import bpy,sys,pathlib,numpy as np,zlib,struct,math,bmesh
from math import pi,sin,cos,exp
root=pathlib.Path(sys.argv[-1]).resolve()
out=root/'out'
bpy.ops.wm.read_factory_settings(use_empty=True)
def maps():
    W,H=1536,1280
    rng=np.random.default_rng(390)
    y,x=np.indices((H,W),dtype='f')
    u=x/W;v=(y-8)/1110
    def field(nx,ny):
        grid=rng.standard_normal((ny+1,nx),dtype='f')
        xx,yy=u*nx,y*ny/H
        i,j=xx.astype('i'),yy.astype('i')
        a,b=xx-i,yy-j
        a=a*a*(3-2*a);b=b*b*(3-2*b)
        return ((grid[j,i]*(1-a)+grid[j,(i+1)%nx]*a)*(1-b)+(grid[j+1,i]*(1-a)+grid[j+1,(i+1)%nx]*a)*b).astype('f')
    cloud=field(16,15)+field(36,31)*.53+field(93,80)*.36
    grain=field(434,191)
    pore=rng.standard_normal(x.shape,dtype='f')
    striae=field(220,10)*.5+field(88,4)
    phase=(u*7+.014*cloud+.008*striae)*2*pi
    crease=np.exp(8*(np.cos(phase)-1))
    # Ground contact bleaches one broad patch. Both halves share the same skin.
    ground=np.hypot((u-.515)*6.1,(v-.304)*6.4)+cloud*.087+grain*.028
    stain=np.clip((1.1-ground)*2.1,0,1)
    freckles=np.clip((field(336,243)+.38*cloud+.22*pore-1.93)*2,0,1)
    dirt=np.clip((.135-v)*7+.18*cloud+.13*grain+.04*pore,0,1)
    stemshadow=np.clip((v-.81)*5,0,1)**2
    tone=cloud*6+grain*3+striae*5+pore*1.8-crease*22-stemshadow*58+freckles*37
    base=np.empty((H,W,3),'f')
    base[:]=[187,94,40]+tone[:,:,None]*[1,.91,.42]+stain[:,:,None]*[21,66,61]-dirt[:,:,None]*[65,31,8]
    height=freckles*.22+grain*.062+pore*.021+striae*.09-crease*.87
    mask=np.empty((H,W,4),'f');mask[:]=[0,241,0,96]
    mask[:,:,1]-=crease*36+stemshadow*55
    mask[:,:,3]+=grain*6-freckles*32-18*stain+cloud*6
    # Thin healed scars, curled and tapering across several ribs.
    for _ in range(53):
        cx,cy=rng.integers([75,170],[W-75,1004])
        box=np.s_[cy-55:cy+55,cx-55:cx+55]
        a=rng.uniform(0,pi)
        dx=x[box]-cx;dy=y[box]-cy
        s=(dx*np.cos(a)+dy*np.sin(a))/rng.uniform(9,54)
        t=dx*np.sin(a)-dy*np.cos(a)+s*s*rng.uniform(-11,11)+.44*grain[box]
        cut=np.clip(1-s*s-np.abs(t)*rng.uniform(.26,.85),0,1)
        base[box]+=cut[:,:,None]*[16,43,38]
        height[box]+=cut*.74
    bark=field(137,7)+field(452,50)*.55+grain*.42
    base[1130:]=[115,96,58]+(bark[1130:]*18+pore[1130:]*4+cloud[1130:]*7)[:,:,None]
    height[1130:]=bark[1130:]*.42+pore[1130:]*.08
    mask[1130:]=[0,229,0,41]
    base[1130:,1320:]+=[53,46,31]
    base[1130:]-=np.clip((1185-y[1130:])/58,0,1)[:,:,None]*[41,40,31]
    dy,dx=np.gradient(height)
    normal=np.stack((-dx,-dy,np.ones_like(dx)),axis=2)
    normal/=np.linalg.norm(normal,axis=2,keepdims=True)
    def save(name,pixels):
        def chunk(t,data):
            return struct.pack('>I',len(data))+t+data+struct.pack('>I',zlib.crc32(t+data))
        raw=b''.join(b'\0'+row.tobytes() for row in np.clip(pixels,0,255).astype('B')[::-1])
        (out/('Things_'+name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',W,H,8,6 if pixels.shape[2]==4 else 2,0,0,0))+chunk(b'IDAT',zlib.compress(raw,7))+chunk(b'IEND',b''))
    save('Base',np.clip(base,30,230));save('Normal',127.5+127.5*normal);save('Mask',mask)
maps()
def pumpkin(far):
    pts=[];uv=[];faces=[]
    def grid(n,m,sample):
        for j in range(m+1):
            for i in range(n+1):
                p,t=sample(i/n,j/m)
                k=len(pts)
                pts.append(p);uv.append(t)
                if i and j:faces.append((k-n-2,k-n-1,k,k-1))
    def body(u,v):
        a=2*pi*u
        f=a+.049*sin(3*a+.54)+.024*cos(a*5)+.052*(v-.5)*sin(2*a)+.017*sin(v*6)
        q=pi*(v-.5)
        ribs=(.5+.5*cos(14*a))**3
        bulge=.029*sin(a*4-.6)+.019*cos(a*7+.38)+.011*cos(a*5+v*4)+.031*sin(a+1.2)
        r=cos(q)**.77*(1+bulge-.081*ribs)
        x=cos(f)*r;y=sin(f)*r
        # One compressed flank, and an uneven shoulder sloping into the stem scar.
        y+=max(0,-y-.742)*.58
        z=.642+.657*math.copysign(abs(sin(q))**.82,q)
        z+=r*(.049*sin(a-.24)+.028*cos(4*a+v)-.029*ribs)
        z-=.204*exp(-((1-v)/.12)**2)
        z=max(0,z)+.035*exp(-(v/.048)**2)
        return (x+.104*v*v,y-.04*v,z),(u*2,(8+1110*(v+.19*max(0,sin(a))*sin(pi*v)))/1280)
    grid(42 if far else 98,7 if far else 22,body)
    p=np.array(pts)
    p[:,:2]=(p[:,:2]-(p.max(0)[:2]+p.min(0)[:2])/2)*[1.8,1.7]/np.ptp(p,axis=0)[:2]
    p[:,2]*=1.304/p[:,2].max()
    pts[:]=p.tolist()
    x,y,z=pts[-1]
    def stem(u,v):
        a=2*pi*u
        t=min(1,v*1.12)
        r=(.058+.125*exp(-t*6)+.008*sin(9*t)+.018*t**4)*(1+.19*sin(6*a+.3*t)+.065*cos(11*a))
        r*=min(1,(1-v)*11)
        h=z-.023+t*.35+(.004*sin(a*7)+.26*r*cos(a))*t**3
        pt=(x-.211*t*t+r*cos(a),y+.058*sin(2*t)+r*sin(a),h)
        tex=(.93+r*cos(a)*.52,.94+r*sin(a)*.44) if v>=.916 else (.014+.82*u,.89+v*.099)
        return pt,tex
    grid(8 if far else 24,6 if far else 12,stem)
    p=np.array(pts);p[:,2]*=1.45/p[:,2].max()
    mesh=bpy.data.meshes.new('GiantPumpkin_LOD'+str(int(far)))
    mesh.from_pydata(p.tolist(),[],faces);mesh.update()
    layer=mesh.uv_layers.new()
    for loop in mesh.loops:layer.data[loop.index].uv=uv[loop.vertex_index]
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00001)
    bm.to_mesh(mesh);bm.free()
    for face in mesh.polygons:face.use_smooth=True
    mesh.set_sharp_from_angle(angle=math.radians(58))
    o=bpy.data.objects.new(mesh.name,mesh);bpy.context.collection.objects.link(o)
    bpy.context.view_layer.update()
    print(o.name,len(mesh.loop_triangles),o.dimensions)
    o.select_set(True)
    return o
objs=[pumpkin(False),pumpkin(True)]
bpy.context.view_layer.objects.active=objs[0]
bpy.ops.export_scene.fbx(filepath=str(out/'GiantPumpkin.fbx'),use_selection=True,object_types={'EMPTY','MESH'},
    apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,
    add_leaf_bones=False,bake_anim=False,path_mode='STRIP',use_custom_props=False)
