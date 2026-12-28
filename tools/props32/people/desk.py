"""Blender 5.2, -t 3. Copy Rooms19/weave.png and barlow800.ttf to WORK.
blender -b --factory-startup -t 3 -P desk.py -- WORK
"""
import bpy,pathlib,sys,numpy as np,struct,zlib,math
from mathutils import Vector,Matrix
from math import pi,sin,cos
root=pathlib.Path(sys.argv[sys.argv.index('--')+1]).resolve()
out=root/'out'
bpy.ops.wm.read_factory_settings(use_empty=True)
def lettering(words,w,h):
    bpy.ops.object.text_add()
    o=bpy.context.object
    o.data.font=bpy.data.fonts.load(str(root/'barlow800.ttf'))
    o.data.body=words;o.data.space_character=1.1;o.data.resolution_u=14
    bpy.ops.object.convert(target='MESH')
    v=np.array([p.co[:2] for p in o.data.vertices])
    v=(v-v.min(axis=0))/np.ptp(v,axis=0)*[w-1,h-1]
    ink=np.zeros((h,w),'B')
    for tri in o.data.loop_triangles:
        a,b,c=v[list(tri.vertices)]
        x0,y0=np.floor(np.minimum(a,np.minimum(b,c))).astype(int)
        x1,y1=np.ceil(np.maximum(a,np.maximum(b,c))).astype(int)
        y,x=np.mgrid[y0:y1+1,x0:x1+1]
        def det(p,q):return (x-p[0])*(q[1]-p[1])-(y-p[1])*(q[0]-p[0])
        e,f,g=det(a,b),det(b,c),det(c,a)
        ink[y0:y1+1,x0:x1+1]|=((e>=0)&(f>=0)&(g>=0))|((e<=0)&(f<=0)&(g<=0))
    bpy.data.objects.remove(o,do_unlink=True)
    return ink>0
def maps():
    img=bpy.data.images.load(str(root/'weave.png'))
    img.colorspace_settings.name='Non-Color'
    w=np.array(img.pixels[:]).reshape(img.size[1],img.size[0],4)[:,:,0]
    y,x=np.indices((1024,1024))
    weave=w[y%len(w),x%w.shape[1]]
    weave=(weave-weave.mean())/weave.std()
    rng=np.random.default_rng(454)
    noise=rng.normal(size=x.shape)
    cloud=np.cos(.044*x+.012*y)*np.cos(.033*y)+np.sin(.086*y-.023*x)*.6
    base=np.empty((1024,1024,3))
    mask=np.empty((1024,1024,4))
    bump=noise*.033
    base[:]=[183,179,165]+(noise*4+cloud*3)[:,:,None]
    mask[:]=[0,246,0,85]
    # Ring stain, scratches, dirt in the molded rim.
    for cx,cy in [(735,385),(253,86),(348,171)]:
        ring=np.hypot(x-cx,y-cy)
        base-=np.exp(-((ring-33)/2.7)**2)[:,:,None]*[6,11,14]
    for _ in range(86):
        a,b=rng.integers([0,0],[900,492])
        dx=int(rng.integers(6,90));dy=int(rng.integers(-8,9))
        xx=a+np.arange(dx);yy=np.clip(b+np.round(np.arange(dx)*dy/dx).astype(int),0,491)
        base[yy,xx]-=rng.random((dx,1))*21
        bump[yy,xx]-=.44
    base[500:754]=[40,72,114]+(weave*4+cloud*2+noise*2)[500:754,:,None]
    bump[500:754]+=weave[500:754]*.11
    mask[500:754]=[0,244,0,44]
    for row in [512,519,735,742]:
        base[row,::3]=[119,140,153]
        bump[row,:]-=.37
    letters=lettering('SIGN IN',597,128)
    base[563:691,214:811][letters]=[219,214,190]+weave[563:691,214:811][letters,None]*3
    bump[563:691,214:811][letters]+=.36
    base[754:,:238]=[222,218,206]+noise[754:,:238,None]*2
    base[770:973:13,18:218]=[90,110,117]
    base[770:973,64:204:66]=[90,110,117]
    base[979:997,21:158][lettering('SIGN IN',137,18)]=[38,53,73]
    for i,(color,metal,gloss) in enumerate([
        ((50,50,48),116,130),((112,116,113),205,142),((54,75,75),66,113),
        ((139,95,60),0,48),((160,54,46),29,117),((203,198,183),0,79)]):
        a=244+130*i
        region=np.s_[754:,a:a+130]
        edge=np.exp(-((x[region]-a-8)/2)**2)+np.exp(-((x[region]-a-122)/2)**2)
        base[region]=color+(noise[region]*3+cloud[region]*3+edge*23)[:,:,None]
        mask[region]=[metal,241,0,gloss]
    dy,dx=np.gradient(bump)
    normal=np.stack((-dx,-dy,np.ones_like(dx)),axis=2)
    normal/=np.linalg.norm(normal,axis=2,keepdims=True)
    def save(name,pixels):
        def chunk(t,data):
            return struct.pack('>I',len(data))+t+data+struct.pack('>I',zlib.crc32(t+data))
        raw=b''.join(b'\0'+row.tobytes() for row in np.clip(pixels,0,255).astype('B')[::-1])
        (out/('Desk_'+name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',1024,1024,8,6 if pixels.shape[2]==4 else 2,0,0,0))+chunk(b'IDAT',zlib.compress(raw,7))+chunk(b'IEND',b''))
    save('Base',np.clip(base,30,230));save('Normal',127.5+127.5*normal);save('Mask',mask)
maps()
def build(name,far):
    vs=[];uv=[];faces=[]
    def vertex(p,k,u,v):
        vs.append(p)
        a,b,w,h={-1:(8,9,1008,480),-2:(7,506,1010,241),-3:(7,764,221,252)}.get(k,(252+130*k,768,114,244))
        uv.append(((a+w*u)/1024,(b+h*v)/1024))
        return len(vs)-1
    def join(rows,cap=False):
        for a,b in zip(rows,rows[1:]):
            for j in range(len(a)-1):faces.append((a[j],a[j+1],b[j+1],b[j]))
        if cap:
            faces.extend([tuple(rows[0][:-1][::-1]),tuple(rows[-1][:-1])])
    def slab(at,w,d,h,k,bevel=.003,turn=0,radius=.006,segments=1):
        rot=Matrix.Rotation(turn,3,'Z')
        rings=[]
        levels=[(0,0),(h,0)] if far or bevel==0 else [(0,bevel),(bevel,0),(h-bevel,0),(h,bevel)]
        for z,inset in levels:
            row=[]
            for i in range(4):
                for j in range(segments+1):
                    f=(i+j/segments)*pi/2
                    a=(w/2-radius)*(1 if i in (0,3) else -1)+(radius-inset)*cos(f)
                    b=(d/2-radius)*(1 if i<2 else -1)+(radius-inset)*sin(f)
                    p=Vector(at)+rot@Vector((a,b,z))
                    row.append(vertex(p,k,.5-a/w,.5-b/d))
            rings.append(row+[row[0]])
        join(rings,True)
    def rod(a,b,r,k,n=None):
        n=n or (8 if far else 20)
        a,b=Vector(a),Vector(b)
        axis=(b-a).normalized()
        e=axis.orthogonal().normalized();f=axis.cross(e)
        join([[vertex(p+r*(e*cos(2*pi*i/n)+f*sin(2*pi*i/n)),k,i/n,j) for i in range(n+1)] for j,p in enumerate([a,b])],True)
    def turn(at,shape,k,n=None):
        n=n or (8 if far else 20)
        join([[vertex(Vector(at)+Vector((r*sin(2*pi*i/n),-r*cos(2*pi*i/n),z)),k,i/n,j/(len(shape)-1)) for i in range(n+1)] for j,(r,z) in enumerate(shape)])
    if name=='Desk':
        slab((0,0,.7475),1.32,.68,.065,-1,.005,0,.042,1 if far else 5)
        for side in [-1,1]:
            for leg in [-1,1]:
                x=.56*side;y=.26*leg
                rod((x,y,.01),(x*.94,y*.87,.75),.017,1)
                if not far:
                    turn((x,y,0),[(.019,0),(.021,.004),(.021,.032),(.018,.037)],0,12)
                    rod((x*.93,.87*y,.73),(x*.43,.87*y,.73),.012,0,8)
                    rod((x*.97,.93*y,.46),(x*.38,.87*y,.739),.0085,1,8)
            if not far:rod((x*.973,-.25,.292),(x*.973,.25,.292),.013,1)
        # Cotton sign held over the visitor edge, stitching follows the undulating hem.
        rows=[]
        n=6 if far else 26
        for v in ([0,1] if far else [0,.07,.36,.69,.95,1]):
            row=[]
            for i in range(n+1):
                u=i/n
                x=.638-1.276*u
                wave=sin(28*u+v)*.009+sin(63*u-2*v)*.004
                row.append(vertex((x,.357+(1-v)*wave,.451+.334*v-(1-v)*.009*sin(5*pi*u)), -2,u,v))
            rows.append(row)
        join(rows)
        if not far:
            for side in (-1,1):
                rod((side*.598,.345,.755),(side*.598,.364,.755),.009,1)
        # Steel petty cash box with rolled lid, clasp and bent handle.
        slab((-.423,-.045,.813),.285,.19,.09,2,0 if far else .004,.06,.012)
        if not far:
            slab((-.423,-.045,.903),.29,.194,.021,2,.004,.06,.012)
            slab((-.428,.055,.882),.046,.012,.032,1,.002,.06)
            for sign in (-1,1):rod((-.423+.061*sign,-.05,.923),(-.423+.061*sign,-.05,.943),.005,1,8)
            rod((-.484,-.05,.943),(-.362,-.05,.943),.008,0,8)
        if not far:slab((-.15,.11,.813),.25,.32,.011,3,.002,-.11)
        slab((-.15,.114,.824),.218,.293,.006,-3,0,-.11,.003)
        if not far:
            slab((-.136,.25,.831),.102,.029,.009,1,.002,-.11)
            rod((-.069,.018,.836),(-.02,.164,.836),.005,4)
            rod((-.02,.164,.836),(-.015,.179,.836),.003,1)
            cord=[(-.069,.018,.836),(-.019,.001,.839),(.055,.031,.825),(.106,.11,.817),(.147,.129,.819),(.21,.052,.817),(.23,-.086,.818)]
            for a,b in zip(cord,cord[1:]):rod(a,b,.0016,0,4)
            turn((.251,-.145,.813),[(.032,0),(.044,.107),(.046,.112),(.045,.116),(.041,.116),(.038,.084)],5)
            turn((.251,-.145,.813),[(.039,.087),(.001,.087)],3)
    else:
        at=(.46,0,.813)
        turn(at,[(.105,0),(.109,.009),(.107,.034),(.096,.046),(.01,.048)],0)
        for delta in [-.016,.016]:
            rod((.46,delta,.855),(.588,delta,1.181),.009,0,8)
            rod((.588,delta,1.181),(.46,delta,1.485),.009,0,8)
        for x,z in [(.46,.87),(.588,1.181),(.46,1.485)]:
            rod((x,-.032,z),(x,.032,z),.021,1,8)
        # The bulb and point light remain at (+.46, 0, 1.34) in this coordinate frame.
        turn((.46,0,1.34),[(.104,-.012),(.108,-.006),(.104,.004),(.051,.091),(.044,.12),(.026,.128),(.001,.128)],0)
        turn((.46,0,1.34),[(.034,.088),(.101,-.008)],5)
    mesh=bpy.data.meshes.new(name+'_LOD'+str(int(far)))
    mesh.from_pydata(vs,[],faces);mesh.update()
    layer=mesh.uv_layers.new()
    for loop in mesh.loops:layer.data[loop.index].uv=uv[loop.vertex_index]
    for face in mesh.polygons:face.use_smooth=True
    mesh.set_sharp_from_angle(angle=math.radians(46))
    obj=bpy.data.objects.new(mesh.name,mesh);bpy.context.collection.objects.link(obj)
    print(obj.name,len(mesh.loop_triangles))
    return obj
objs=[build('Desk',False),build('Desk',True),build('Lamp',False)]
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0]
bpy.ops.export_scene.fbx(filepath=str(out/'Desk.fbx'),use_selection=True,object_types={'EMPTY','MESH'},
    apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,
    add_leaf_bones=False,bake_anim=False,path_mode='STRIP',use_custom_props=False)
