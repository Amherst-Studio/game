"""Blender 5.2 -b --factory-startup -t 3 -P town.py -- WORK Acorn LitterBin Bench Firewood
WORK contains Rooms19 grain.png, tin.png and Resources Bark.png. Outputs out/ and renders/.
"""
import bpy, sys, math, zlib, struct, pathlib, numpy as np
from math import sin, cos, pi, tau
from mathutils import Vector as V
args=sys.argv[sys.argv.index('--')+1:]
root=pathlib.Path(args[0]).resolve()
out=root/'out'
renders=root/'renders'
out.mkdir(exist_ok=True); renders.mkdir(exist_ok=True)

def png(path, a):
    def chunk(t,b):
        return struct.pack('>I',len(b))+t+b+struct.pack('>I',zlib.crc32(t+b))
    h,w,k=a.shape
    raw=b''.join(b'\0'+row.tobytes() for row in a[::-1].clip(0,255).astype('u1'))
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2 if k==3 else 6,0,0,0))+chunk(b'IDAT',zlib.compress(raw,7))+chunk(b'IEND',b''))

def source(name):
    img=bpy.data.images.load(str(root/(name+'.png')))
    img.colorspace_settings.name='Non-Color'
    a=np.empty(len(img.pixels),np.float32);img.pixels.foreach_get(a)
    return a.reshape(img.size[1],img.size[0],4)[:,:,:3].mean(2)

def atlas(name):
    rng=np.random.default_rng(3205)
    w,h=1024,2048 if name=='Acorn' else 1024
    y,x=np.indices((h,w),dtype=np.float32)
    def noise(s,t=None):
        t=t or s
        a=rng.standard_normal((h//t+2,w//s+2),dtype=np.float32)
        i,j=(x//s).astype(int),(y//t).astype(int)
        u,v=x/s-i,y/t-j
        return ((a[j,i]*(1-u)+a[j,i+1]*u)*(1-v)+(a[j+1,i]*(1-u)+a[j+1,i+1]*u)*v).astype('f')
    fine=noise(1);patch=noise(41);grain=noise(3)
    tin=source('tin')
    cast=tin[y.astype(int)%512,x.astype(int)%512]-.5
    mottled=patch*3+grain*3+fine*4+cast*12
    color=[43,56,52] if name!='LitterBin' else [40,74,60]
    rgb=np.array(color,dtype='f')+mottled[:,:,None]
    metal=55+fine*6;ao=238+patch*8;smooth=122+grain*12+fine*8
    relief=fine*.065+grain*.09+cast*.4
    edge=np.zeros_like(x)
    if name=='Acorn':
        for height in [.249,.321,.396,.792,.854,.936,1.015,3.035,3.104,3.174,3.314,3.782,3.824,3.91]:
            edge+=np.exp(-((y-height*(h-16)/4-8)/2.4)**2)
        dirt=np.clip((202-y)/100+grain*.2,0,1)
        rgb+=dirt[:,:,None]*[18,10,5]
        ao-=dirt*44
    if name=='LitterBin':
        # Upper strip holds the gathered liner, with alternating taut and slack folds.
        liner=y>=768
        folds=np.sin(x*.19+noise(34,80)*2)+.5*np.sin(x*.47+y*.02)
        rgb[liner]=(np.array([37,39,41])+(folds*5+fine*2)[:,:,None])[liner]
        metal[liner]=0;smooth[liner]=158;relief[liner]+=folds[liner]*1.1
        relief[~liner]*=.58
        edge=np.exp(-((x%48-6)/2)**2)+np.exp(-((x%48-42)/2)**2)
        edge[(y>570)|(y<100)]=0
        for z in [54,94,264,304,569,618,732]:
            edge+=np.exp(-((y-z)/2)**2)
    if name=='Bench':
        g=source('grain')
        wood=y<720
        yy=y+3*np.sin(x*.008+y*.016)+noise(110,26)*1.6
        for cx,cy in [(184,131),(770,443),(395,598),(516,284),(813,45)]:
            r=np.hypot((x-cx)*.35,y-cy)
            yy+=np.exp(-r*r/240)*np.sign(y-cy)*8
        rings=(g[yy.astype(int)%512,x.astype(int)%512]-.5)*135
        veins=noise(60,2)*7+noise(130,18)*8+rings+fine*4
        worn=np.maximum(0,1-np.abs(y%80-40)/34)
        rgb[wood]=(np.array([122,73,40])+(veins*.8+8*worn)[:,:,None])[wood]
        relief[wood]=veins[wood]*.009;metal[wood]=0;smooth[wood]=95+veins[wood]*.55
        edge=np.exp(-((y%80-17)/2)**2)+np.exp(-((y%80-63)/2)**2)
        edge[~wood]=0
        bolt=y>980
        rgb[bolt]=np.array([135,126,107])+mottled[bolt,None]
        metal[bolt]=208;smooth[bolt]=158
        # Nine 80 px wooden strips. Fade the added relief to zero before
        # plank bevels and end caps, including the two single-UV cap samples.
        def feather(distance):
            t=np.clip((distance-3)/8,0,1)
            return t*t*(3-2*t)
        across=np.abs(y%80-40)
        board=wood*feather(24-across)*feather(np.minimum(x-15,1008-x))
        for u in (.46,.5):
            board*=feather(np.hypot(x-1024*u,across))
        # Follow the existing rings and knots rather than carving through
        # them. Lower dark fibres and polish the slat centres by contact.
        pores=np.clip((-veins+fine*4-2)/22,0,1)
        polish=worn*np.clip(.63+noise(95,14)*.25,0,1)
        relief-=board*(pores**2*.22+pores*.11)
        smooth+=board*(34*polish-22*pores)
        # The cast legs and arms share one island. Keep its seam, the
        # single-UV closing faces and the separate bolt strip untouched.
        iron=feather(np.minimum(x-52,368-x))*feather(np.minimum(y-738,943-y))
        pits=np.clip((-grain-fine*.16-1.)*.9,0,1)
        burnish=np.clip(noise(14,46)*.4+.2,0,1)
        relief+=iron*(cast*.22-pits*.20)
        smooth+=iron*(34*burnish-22*pits)
    if name=='Firewood':
        bark=source('Bark')
        a=bark[(x.astype(int)*2)%len(bark),(y.astype(int)*2)%bark.shape[1]]
        a=(a-a.mean())/(a.std()+.001)
        rgb=np.array([77,65,54])+(a*18+fine*4+noise(24,3)*10)[:,:,None]
        relief=a*.65+noise(18,3)*.7+fine*.15
        metal[:]=0;smooth[:]=44
        split=(y>=384)&(y<768)
        grain=source('grain')[(y+noise(64,32)*2).astype(int)%512,x.astype(int)%512]
        veins=(grain-.5)*150+noise(46,2)*10+fine*5
        rgb[split]=np.array([181,142,98])+veins[split,None]
        relief[split]=veins[split]*.02
        end=y>=768
        u=x%256-128;v=y-896
        r=np.hypot(u,v)+noise(25)*2+np.sin(v*.09)
        fissure=np.maximum(0,np.cos(5*np.arctan2(v,u)+noise(12)*.09)-.992)*11000*(r>48)
        fiber=10*np.sin(r*.94)+6*np.sin(r*.43)+fine*7+patch*8-fissure
        rgb[end]=np.array([175,133,87])+fiber[end,None]
        relief[end]=fiber[end]*.016
    wear=np.clip(edge*(.34+grain*.28+fine*.14),0,1)
    rgb+=wear[:,:,None]*[43,38,33]
    metal+=wear*78;smooth+=wear*39
    dy,dx=np.gradient(relief)
    n=np.stack([-dx,-dy,np.ones_like(x)],2)
    n/=np.linalg.norm(n,axis=2,keepdims=True)
    for suf,a in [('Base',rgb.clip(30,230)),('Normal',127.5+n*127.5),('Mask',np.stack([metal,ao,x*0,smooth],2))]:
        png(out/(name+'_'+suf+'.png'),a)

class Mesh:
    def __init__(self):
        self.v=[];self.f=[];self.uv=[];self.sharp=set()
    def ring(self,points):
        start=len(self.v);self.v.extend(points)
        return list(range(start,len(self.v)))
    def face(self,indices,uv):
        self.f.append(indices);self.uv.extend(uv)
    def join(self,a,b,u,v,w,hard=False):
        for j in range(len(a)):
            k=(j+1)%len(a)
            self.face([a[j],a[k],b[k],b[j]],[(u[j],v),(u[j+1],v),(u[j+1],w),(u[j],w)])
            if hard:self.sharp.add(tuple(sorted((a[j],b[j]))))
    def turn(self,profile,n,uv=lambda z:(8+508*z)/2048,flute=False):
        prev=None
        for z,r in profile:
            ring=self.ring([((r-(.012 if flute and .42<z<.78 and j%2 else 0))*cos(tau*j/n),
                             (r-(.012 if flute and .42<z<.78 and j%2 else 0))*sin(tau*j/n),z) for j in range(n)])
            if prev is not None:self.join(prev,ring,np.linspace(.01,.99,n+1),uv(last),uv(z),flute and .42<z<.78)
            prev,last=ring,z
    def object(self,name):
        m=bpy.data.meshes.new(name);m.from_pydata(self.v,[],self.f);m.update()
        uv=m.uv_layers.new()
        for loop,p in zip(uv.data,self.uv):loop.uv=p
        for f in m.polygons:f.use_smooth=True
        for e in m.edges:e.use_edge_sharp=e.key in self.sharp
        o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
        bpy.context.view_layer.objects.active=o
        mod=o.modifiers.new('Cast normals','WEIGHTED_NORMAL');mod.keep_sharp=True;mod.weight=25
        bpy.ops.object.modifier_apply(modifier=mod.name)
        print("bounds",np.min(self.v,axis=0),np.max(self.v,axis=0))
        print(name,sum(len(p.vertices)-2 for p in m.polygons),tuple(round(a,4) for a in o.dimensions),flush=True)
        return o

def acorn(far):
    m=Mesh();g=Mesh()
    if far:
        m.turn([(0,.18),(.32,.18),(.41,.125),(.8,.114),(.98,.063),(3.1,.045),(3.31,.121)],8)
        m.turn([(3.76,.105),(3.8,.14),(3.9,.04),(4,.004)],8)
        g.turn([(3.31,.1),(3.44,.159),(3.58,.17),(3.7,.145),(3.76,.096)],12)
    else:
        m.turn([(0,.175),(.249,.18),(.313,.16),(.321,.17),(.34,.169),
                (.396,.127),(.429,.124),(.757,.112),(.792,.123),
                (.819,.125),(.854,.118),(.88,.105),(.936,.068),(.946,.079),
                (.971,.078),(1.015,.061),(3.035,.043),(3.068,.061),(3.087,.051),
                (3.104,.068),(3.174,.052),(3.242,.081),(3.28,.121),(3.31,.123),(3.315,.095)],20,flute=True)
        g.turn([(3.31,.097),(3.343,.112),(3.398,.14),(3.462,.161),(3.544,.17),(3.615,.165),
                (3.676,.147),(3.723,.121),(3.76,.093)],28)
        m.turn([(3.752,.09),(3.761,.134),(3.782,.14),(3.824,.104),
                (3.864,.051),(3.91,.038),(3.927,.02),(3.951,.034),
                (3.975,.026),(4,.001)],20)
    close(m,list(range(8 if far else 20)),(.4,.021),True)
    # Map34 measures 5.11 m from the buried foot, with the lens at +4.40.
    # Keep the globe at its real size; extend the skirt, shaft and finial only.
    def height(z):
        if z==0:return 0
        if z<=1.015:return z+.53
        if z<=3.864:return z+.865
        return 4.729+(z-3.864)*(.381/.136)
    for part in (m,g):part.v=[(x,y,height(z)) for x,y,z in part.v]
    return [m,g]



def material(name,color):
    mat=bpy.data.materials.new(name);mat.use_nodes=True
    p=mat.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(*color,1)
    return mat,p

def painted(name):
    mat,p=material(name,(.1,.1,.1))
    nt=mat.node_tree
    def tex(s):
        t=nt.nodes.new('ShaderNodeTexImage')
        t.image=bpy.data.images.load(str(out/(name+'_'+s+'.png')))
        if s!='Base':t.image.colorspace_settings.name='Non-Color'
        if s=='Mask':t.image.alpha_mode='CHANNEL_PACKED'
        return t
    nt.links.new(tex('Base').outputs[0],p.inputs['Base Color'])
    nm=nt.nodes.new('ShaderNodeNormalMap')
    nt.links.new(tex('Normal').outputs[0],nm.inputs['Color']);nt.links.new(nm.outputs[0],p.inputs['Normal'])
    k=tex('Mask')
    sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(k.outputs[0],sep.inputs[0])
    nt.links.new(sep.outputs[0],p.inputs['Metallic'])
    sub=nt.nodes.new('ShaderNodeMath');sub.operation='SUBTRACT';sub.inputs[0].default_value=1
    nt.links.new(k.outputs[1],sub.inputs[1]);nt.links.new(sub.outputs[0],p.inputs['Roughness'])
    return mat

def export(name,objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'EMPTY','MESH'},
        apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
        axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,
        add_leaf_bones=False,bake_anim=False,path_mode='STRIP',use_custom_props=False)

def render(name,objs):
    sc=bpy.context.scene;sc.render.engine='BLENDER_EEVEE';sc.eevee.taa_render_samples=12
    sc.render.resolution_percentage=100;sc.render.image_settings.file_format='PNG'
    sc.render.resolution_x=512;sc.render.resolution_y=720 if name=='Acorn' else 512
    sc.view_settings.look='AgX - Medium High Contrast'
    season=name in ['CornStalks','HaySquare','MumGold','MumRust','MumPurple','Wreath']
    farm=name in ['FarmStand','Wheelbarrow','YardSign']
    stall=name.startswith('Market')
    parcel=name=='Parcel'
    shop=name.startswith('Shop')
    sale=name in ('ForSale','Sold','Business')
    wall=painted('Realty' if sale else 'Shop' if shop else 'Market' if stall or parcel else 'CornStalks' if season else 'Farm' if farm else name)
    if shop or name=='Garage':
        nt=wall.node_tree
        glow=nt.nodes.new('ShaderNodeTexImage')
        glow.image=bpy.data.images.load(str(out/('Shop_Glow.png' if shop else 'Garage_Glow.png')))
        shader=nt.nodes.get('Principled BSDF')
        nt.links.new(glow.outputs[0],shader.inputs['Emission Color'])
        shader.inputs['Emission Strength'].default_value=3.8
    if season:
        nt=wall.node_tree
        base=next(n for n in nt.nodes if n.type=='TEX_IMAGE' and '_Base' in n.image.name)
        nt.links.new(base.outputs[1],nt.nodes.get('Principled BSDF').inputs['Alpha'])
    glass,p=material('Opal',(.79,.74,.59))
    p.inputs['Roughness'].default_value=.33
    p.inputs['Emission Color'].default_value=(1,.64,.29,1)
    for o in objs:o.data.materials.append(glass if 'Globe' in o.name else wall)
    lamp=name=='Acorn'
    ground=.53 if lamp else -.08 if name=='Wreath' else 0
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,ground-.002))
    bpy.context.object.data.materials.append(material('Paving',(.23,.22,.2))[0])
    human=material('1.8 m scale',(.115,.139,.15))[0]
    def volume(pos,s):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=12,location=pos)
        o=bpy.context.object;o.scale=s;o.data.materials.append(human)
        return o
    figure=[]
    for x,y,z,w,d,h in [(0,0,1.68,.092,.105,.12),(0,0,1.55,.064,.07,.09),(0,0,1.24,.209,.13,.32),(0,0,.997,.174,.127,.154)]:
        figure.append(volume((x,y,z+ground),(w,d,h)))
    for side in [-1,1]:
        for x,y,z,w,d,h in [(.222,0,1.29,.059,.071,.217),(.242,-.027,1.02,.047,.059,.18),(.245,-.06,.86,.036,.05,.088),(.094,0,.742,.087,.107,.288),(.11,0,.302,.061,.076,.265),(.11,-.062,.059,.062,.133,.059)]:
            figure.append(volume((side*x,y,z+ground),(w,d,h)))
    base=[o.location.copy() for o in figure]
    bpy.ops.object.camera_add();camera=sc.camera=bpy.context.object
    bpy.ops.object.light_add(type='SUN');sun=bpy.context.object
    sun.data.angle=.15
    bpy.ops.object.light_add(type='AREA',location=(-2,-1,4));light=bpy.context.object
    light.data.shape='DISK';light.data.size=3
    light.rotation_euler=(V((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
    sky=sc.world.node_tree.nodes.get('Background');sky.inputs[0].default_value=(.58,.7,.86,1)
    width=2.49 if sale else 2.53 if name=='Garage' else .89 if shop else 4.2 if stall else .64 if parcel else {'Acorn':4.18,'Bench':2.55,'LitterBin':1.48,'Firewood':1.9,'HoseReel':1.1,'CornStalks':2.5,'HaySquare':1.5,'MumGold':.91,'MumRust':.91,'MumPurple':.91,'Wreath':1.02,'FarmStand':4.03,'Wheelbarrow':2.11,'YardSign':1.64}[name]
    for label,angle in [('front',0),('side',90),('three',32),('evening',-36),('night',25),('far',20)]+([('counter',0)] if name=='FarmStand' or stall else []):
        far=label=='far';night=label=='night';low=label=='evening'
        for o in objs:o.hide_render=('_LOD1' in o.name)!=far
        p.inputs['Emission Strength'].default_value=5 if night else .18 if low else 0
        sky.inputs[1].default_value=.045 if night else .48 if low else .85
        sun.rotation_euler=(1.32 if low else .72,.27,-.91)
        sun.data.energy=0 if night else 4
        sun.data.color=(1,.55,.29) if low else (1,.925,.81)
        light.data.energy=235 if night else 350
        light.data.color=(1,.66,.37) if night else (.83,.89,1)
        a=math.radians(angle);right=V((cos(a),sin(a),0));back=V((-sin(a),cos(a),0))
        for o,b in zip(figure,base):
            o.location=b+right*(width*.60 if sale else width*.42)+back*(.48 if lamp else 1.15)
        dist=2 if sale and not far else 18 if sale else 4 if name=='Garage' and not far else .8 if shop and not far else 16 if far and name=='Garage' else 18 if far and (shop or stall or farm or season) else 3.9 if stall else .78 if parcel and not far else 28 if far else 2.35 if lamp else 3.6 if name=='FarmStand' else 1.3 if name=='LitterBin' else 1.85
        at=V((.33 if sale else 0,0,.85 if sale else .89 if name=='Garage' else 1.5 if shop else 1.18 if stall else .122 if parcel else 2.74 if lamp else 1.11 if name=='FarmStand' else .9 if name=='CornStalks' else .28 if season or name=='HoseReel' else .49))
        camera.location=V((.33 if sale else 0,0,.52 if parcel else 2.06 if lamp else 1.03 if name=='YardSign' else .86 if (season and name!='CornStalks') or name=='HoseReel' else 1.48))-back*dist
        camera.rotation_euler=(at-camera.location).to_track_quat('-Z','Y').to_euler()
        camera.data.lens=49 if far else 36*(at-camera.location).length/width*(.711 if lamp else 1)
        if label=='counter':
            camera.location=V((0,-2.24,1.54)) if stall else V((0,-1.47,1.5));camera.data.lens=23
            camera.rotation_euler=(V((0,0,1.07))-camera.location).to_track_quat('-Z','Y').to_euler()
        sc.render.filepath=str(renders/(name+'-'+label+'.png'))
        bpy.ops.render.render(write_still=True)

def run(name):
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
    atlas(name);objs=[]
    for lod in range(2):
        for i,m in enumerate(globals()[name.lower()](lod)):
            objs.append(m.object(name+('_Globe' if i else '')+'_LOD'+str(lod)))
    export(name,objs)
    render(name,objs)

def close(m,ring,uv=(.5,.86),reverse=False):
    if reverse:ring=ring[::-1]
    m.face(ring,[(uv[0]+.009*cos(tau*i/len(ring)),uv[1]+.009*sin(tau*i/len(ring))) for i in range(len(ring))])
    for i,j in zip(ring,ring[1:]+ring[:1]):m.sharp.add(tuple(sorted((i,j))))

def litterbin(far):
    m=Mesh()
    # The lid rolls over into the opening. The liner continues down the inside.
    n=12 if far else 28
    if far:
        m.turn([(0,.259),(.08,.286),(.84,.30),(.886,.305),(1.04,.211),(1.025,.169),(.93,.17)],n,lambda z:.02+z*.67)
        close(m,list(range(6*n,7*n)),(.5,.86))
        close(m,list(range(n)),(.5,.16),True)
        return [m]
    m.turn([(0,.247),(.022,.265),(.071,.272),(.079,.284),(.122,.284),(.129,.269)],n,lambda z:(z*705+5)/1024)
    close(m,list(range(n)),(.5,.18),True)
    # Dark bag visible between the staves and inside the mouth.
    m.turn([(.093,.264),(.841,.279),(.959,.164),(.67,.146),(.652,.001)],n,lambda z:.774+z*.21)
    m.turn([(.8,.296),(.804,.305),(.87,.305),(.881,.301),(.889,.287),(.901,.285),
            (.957,.273),(1.01,.243),(1.036,.211),(1.04,.193),(1.034,.177),(.997,.167),(.929,.161),(.9,.161)],n,lambda z:(z*705+5)/1024)
    m.turn([(.363,.294),(.368,.296),(.423,.296),(.428,.293)],n,lambda z:(z*705+5)/1024)
    for j in range(28):
        a=tau*j/28
        radial=V((cos(a),sin(a),0));tangent=V((-sin(a),cos(a),0))
        last=None
        for z,r in [(.107,.278),(.848,.295)]:
            profile=[(-.006,-.021),(.002,-.021),(.006,-.017),(.006,.017),(.002,.021),(-.006,.021)]
            ring=m.ring([radial*(r+dr)+tangent*s+V((0,0,z)) for dr,s in profile])
            if last:
                m.join(last,ring,[(48*(j%20)+i)/1024 for i in [1,4,6,42,44,46,47]],.079,.594,True)
            last=ring
    return [m]

def bench(far):
    m=Mesh()
    def plank(idx,center,tilt):
        y,z=center
        axis=V((0,cos(tilt),sin(tilt)));up=V((0,-sin(tilt),cos(tilt)))
        center=V((0,y,z))
        b=.039;t=.0175;r=.004
        profile=[(-b,-t),(b,-t),(b,t),(-b,t)] if far else [
            (-b+r,-t),(b-r,-t),(b,-t+r),(b,t-r),(b-r,t),(-b+r,t),(-b,t-r),(-b,-t+r)]
        prev=None
        for x,inset in ([(-.9,0),(.9,0)] if far else [(-.9,.003),(-.896,0),(.896,0),(.9,.003)]):
            ring=m.ring([center+V((x,0,0))+axis*(a-math.copysign(inset,a))+up*(h-math.copysign(inset,h)) for a,h in profile])
            if prev is None:
                close(m,ring,(.5,(idx*80+40)/1024),True)
            else:
                for j in range(len(profile)):
                    k=(j+1)%len(profile)
                    def uv(x,i):
                        return (.5+x*.54,(idx*80+40+profile[i][0]*650+profile[i][1]*20)/1024)
                    m.face([prev[j],prev[k],ring[k],ring[j]],[uv(px,j),uv(px,k),uv(x,k),uv(x,j)])
                    if far:m.sharp.add(tuple(sorted((prev[j],ring[j]))))
            prev,px=ring,x
        close(m,ring,(.46,(idx*80+40)/1024))
        if far:return
        for side in [-1,1]:
            at=center+V((side*.786,0,0))
            def bolt(radius,h):
                return m.ring([at+up*h+radius*(V((cos(tau*j/8),0,0))+axis*sin(tau*j/8)) for j in range(8)])
            a=bolt(.012,.018)
            center_id=m.ring([at+up*.022])[0]
            for j in range(8):
                m.face([a[j],a[(j+1)%8],center_id],[(.2,.968),(.23,.968),(.215,.981)])
    for i in range(5):plank(i,(-.222+i*.099,.45-.008*sin(pi*i/4)),0)
    for i in range(4):plank(i+5,(.192+i*.017,.573+i*.099),math.radians(80.5))
    def casting(x,points,w,h):
        last=None
        for i,(y,z) in enumerate(points):
            dy,dz=V(points[min(i+1,len(points)-1)])-V(points[max(i-1,0)])
            across=V((0,dz,-dy)).normalized()
            r=.005
            profile=[(-w,-h),(w,-h),(w,h),(-w,h)] if far else [
                (-w+r,-h),(w-r,-h),(w,-h+r),(w,h-r),(w-r,h),(-w+r,h),(-w,h-r),(-w,-h+r)]
            ring=m.ring([V((x+u,y,z))+v*across for u,v in profile])
            if last is not None:
                m.join(last,ring,np.linspace(.05,.36,len(ring)+1),.72+.22*(i-1)/len(points),.72+.22*i/len(points))
            else:
                if not far:close(m,ring,reverse=True)
            last=ring
        if not far:close(m,last)
    for side in [-1,1]:
        x=side*.786
        if far:
            casting(x,[(-.235,.005),(-.18,.401),(.204,.401)],.029,.026)
            casting(x,[(.19,.002),(.282,.897)],.025,.021)
            casting(x,[(-.205,.42),(-.218,.655),(.232,.66)],.027,.02)
        else:
            casting(x,[(-.225,.024),(-.174,.23),(-.18,.322),(-.205,.406)],.027,.027)
            casting(x,[(.249,.024),(.188,.26),(.185,.352),(.211,.432),(.244,.66),(.282,.897)],.026,.022)
            casting(x,[(-.25,.393),(-.208,.407),(.008,.399),(.213,.406)],.028,.021)
            casting(x,[(-.157,.408),(-.164,.464),(-.221,.538),(-.24,.585),(-.231,.624),(-.206,.651),
                       (-.161,.667),(-.07,.677),(.021,.68),(.114,.675),(.2,.654),(.232,.625)],.035,.018)
            casting(x,[(-.175,.22),(-.064,.378),(.049,.38),(.192,.25)],.015,.014)
            for y in [-.235,.247]:
                casting(x,[(y,0),(y,.019),(y,.029)],.041,.044)
    return [m]


def firewood(far):
    m=Mesh()
    rng=np.random.default_rng(324)
    def prism(points,z0,z1,band):
        old=None
        for z in [z0,z1]:
            ring=m.ring([(x,y,z) for x,y in points])
            if old is None:close(m,ring,(.37,band),True)
            else:
                m.join(old,ring,np.linspace(.4,.65,len(points)+1),band,band+.24,True)
                close(m,ring,(.45,band))
            old=ring
    for x in [-.65,.65]:
        w=.035;r=.004
        post=[(-w,-w),(w,-w),(w,w),(-w,w)] if far else [
            (-w+r,-w),(w-r,-w),(w,-w+r),(w,w-r),(w-r,w),(-w+r,w),(-w,w-r),(-w,-w+r)]
        prism([(x+dx,y) for dx,y in post],0,.86,.415)
        # Grain along the stakes.
        for i in range(len(m.uv)-len(post)*5,len(m.uv)-len(post)):
            u,v=m.uv[i];m.uv[i]=(.1+(v-.415)*3,.4+(u-.4))
    def piece(points,front,back,bark_edges,center):
        # x cross z faces the street (-Y). End rings are inset for a chipped edge.
        first=None
        offset=rng.uniform(.03,.58)
        linen=rng.uniform(.03,.24)
        for y,shrink in ([(back,1),(front,1)] if far else [(back,1),(front+.006,1),(front,.925)]):
            ring=m.ring([(cx+x*shrink,y,cz+z*shrink) for x,z in points])
            if first is not None:
                for i in range(len(points)):
                    j=(i+1)%len(points)
                    row=linen+(0 if i in bark_edges else .38)
                    def coord(a,b):
                        return (offset+(a+.24)*.81,row+.03+b*.083)
                    m.face([first[i],first[j],ring[j],ring[i]],[coord(last,0),coord(last,1),coord(y,1),coord(y,0)])
                    if i not in bark_edges or i-1 not in bark_edges:m.sharp.add(tuple(sorted((first[i],ring[i]))))
            if y==back or y==front:
                r=ring if y==front else ring[::-1]
                ox=.125+.25*int(rng.integers(4))
                m.face(r,[(ox+(m.v[i][0]-cx-center[0])*1.04,.875+(m.v[i][2]-cz-center[1])*1.04) for i in r])
                for a,b in zip(r,r[1:]+r[:1]):m.sharp.add(tuple(sorted((a,b))))
            first,last=ring,y
    for row in range(5):
        for k in range(7-row%2):
            cx=-.51+k*.17+(row%2)*.085+rng.uniform(-.003,.003)
            cz=.085+row*.148
            z=rng.uniform(-.025,.025)
            a=rng.uniform(-.8,.8)+pi*rng.integers(2)
            rad=rng.uniform(.082,.088)
            if far:
                piece([(-.083,-.06),(.083,-.06),(0,.096)],z-.21,z+.21,[0,1,2],(0,0))
                continue
            # On the top course the split faces point out. The two pieces no longer mate.
            for side in [0,1]:
                theta=a+pi*side
                if row==4:theta=pi+.14*sin(k*5)+side*.11
                points=[]
                for j in range(6):
                    angle=theta+.035+(pi-.07)*j/5
                    r=rad*rng.uniform(.966,1.02)
                    points.append((cos(angle)*r,sin(angle)*r))
                if (row+k+side)%2:
                    points.append((-.003*sin(theta),.003*cos(theta)))
                if row==4:
                    cz=.681+side*.084
                    cx+=.007*sin(k*3+side)
                elif side:
                    cx+=.004*sin(k*3)
                    cz+=.003*cos(row*3)
                piece(points,z-.21+rng.uniform(-.010,.010),z+.21+rng.uniform(-.010,.010),range(5),(0,0))
    return [m]


if __name__=='__main__':
    for name in args[1:]:run(name)
