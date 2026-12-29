"""Blender -b --factory-startup -t 3 -P wild.py -- WORK Squirrel Pigeon Crow Chicken Dog"""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).parent))
from town import *
from mathutils import Matrix,Quaternion

# Each patch runs along a part. Transverse coordinates go from the spine
# around both flanks, with the belly halfway across the patch.
def wildlife_atlas():
    rng=np.random.default_rng(815)
    palette=[(118,110,99),(135,123,109),(97,90,84),(114,105,95),
             (185,168,146),(34,31,30),(111,77,67),(211,205,189),
             (108,119,136),(60,68,80),(56,93,85),(123,131,143),
             (41,47,57),(36,39,45),(45,53,65),(146,78,73),
             (125,65,41),(146,77,42),(109,48,32),(174,53,45),
             (195,142,68),(151,110,69),(177,124,75),(87,61,44),
             (176,123,78),(203,181,150),(121,49,42),(173,153,103),
             (55,56,59),(210,186,148),(83,66,52),(224,221,204)]
    y,x=np.indices((256,512),dtype='f')
    u=x/512;v=y/256
    base=np.zeros((2048,2048,4),'u1');normal=np.zeros((2048,2048,3),'u1')
    mask=np.zeros_like(base)
    def noise(w,h):
        a=rng.standard_normal((h+2,w+2))
        xx=u*w;yy=v*h
        i,j=xx.astype(int),yy.astype(int);s,t=xx-i,yy-j
        return a[j,i]*(1-s)*(1-t)+a[j,i+1]*s*(1-t)+a[j+1,i]*(1-s)*t+a[j+1,i+1]*s*t
    for i,c in enumerate(palette):
        color=np.tile(np.array(c,dtype='f'),(256,512,1))
        alpha=x*0+255
        shade=noise(7,6)
        warp=(y+4*np.sin(u*9+v*3)+noise(5,7)*2).astype(int)%256
        hairs=noise(27,162)[warp,x.astype(int)]
        short=noise(92,230)
        hair=hairs*13+short*9+shade*5
        def mix(rgb,amount):
            a=np.clip(amount,0,1)[:,:,None];color[:]=color*(1-a)+np.array(rgb)*a
        if i in [0,1,24]:
            mix([205,196,177],(.174-abs(v-.5)+hair*.0016+u*.015)*34)
            mix([76,62,52],(.15-np.minimum(v,1-v))*3)
            if i==24:
                mix([60,48,42],(.30-np.minimum(v,1-v)+.05*np.sin(u*7)+hair*.001)*20*np.clip((.82-u)*10,0,1))
        if i==1:
            mix([183,138,98],np.exp(-((v-.26)/.09)**2)*.58+np.exp(-((v-.74)/.09)**2)*.58)
        if i in [2,3]:
            hair*=.84
            mix([202,199,186],np.clip((u-.75)*4,0,1))
            if i==3:
                alpha=np.where((u-.41)*320<noise(4,164)*100+short*15+shade*19,255,0)
                mix([200,196,182],np.clip(u*1.3,0,1))
        if i in [8,9,10,11,12,13,14,16,17,18]:
            crow=i in [12,13,14]
            size=42 if i in [11,14,18] else 19
            rows=(x+shade*6+hairs*1.5)/size
            t=(y/15+np.floor(rows)*.5)%1-.5
            scale=(rows+.7*t*t)%1
            hair=hair*.34+(scale-.5)*(9 if crow else 16)-np.exp(-((scale-.04)/.06)**2)*(6 if crow else 10)+shade*5
            if i==10:
                mix([86,61,91],.5+.5*np.sin(8*u+v*8))
                mix([91,98,110],np.clip((.35-u)*4,0,1))
            if i==11:
                mix([46,51,59],np.maximum(.053-abs(u-.51+v*.092),.055-abs(u-.69+v*.092))*130)
                mix([55,61,70],(u-.79)*9)
            if i==8:mix([137,140,144],(.15-abs(v-.5))*2.2)
            if i==12:mix([32,34,39],(.34-abs(v-.5))*4)
            if i==16:mix([190,116,61],(.18-abs(v-.5))*2)
        if i in [5,6,15,19,20,26,27,28,31]:hair=hair*.14
        color+=hair[:,:,None]
        sl=np.s_[i//4*256:i//4*256+256,i%4*512:i%4*512+512]
        base[sl][:,:,:3]=(color.clip(30,230)//3*3).astype('u1')
        base[sl][:,:,3]=alpha
        dy,dx=np.gradient(hair*.009)
        normal[sl]=np.stack([(128-dx*118)//4*4,(128-dy*118)//4*4,x*0+252],2).clip(0,255)
        mask[sl]=[0,246,0,223 if i==5 else 123 if i in [10,12,13,14,27,28] else 52]
    for suffix,img in [('Base',base),('Normal',normal),('Mask',mask)]:png(out/('Wild_'+suffix+'.png'),img)

def B(point):
    x,y,z=point
    return V((-x,-z,y))

def patch(color,u,v):
    return ((color%4+.022+.956*u)/4,(color//4+.035+.93*v)/8)

class Skin(Mesh):
    def __init__(self,far):
        super().__init__();self.far=far
    def loft(self,color,sections,n=10,ref=(0,1,0),fringe=False):
        # Sections are in joint coordinates, in millimeters. Width and depth are radii.
        if self.far:
            n=max(4,round(n*.49))
            if len(sections)>4:sections=sections[:1]+sections[1:-1:2]+sections[-1:]
        centers=[B(p[:3])*.001 for p in sections]
        prev=None;last=None
        for i,((x,y,z,w,h),at) in enumerate(zip(sections,centers)):
            tangent=(centers[min(i+1,len(centers)-1)]-centers[max(i-1,0)]).normalized()
            side=tangent.cross(B(ref)).normalized()
            if side.length<.01:side=tangent.cross(B((1,0,0))).normalized()
            if last is not None and last.dot(side)<0:side=-side
            last=side
            up=side.cross(tangent)
            ring=self.ring([at+.001*(side*(w*sin(tau*j/n))+up*(h*cos(tau*j/n))) for j in range(n)])
            u=i/(len(centers)-1)
            if prev:
                for j in range(n):
                    k=(j+1)%n
                    self.face([prev[j],prev[k],ring[k],ring[j]],[patch(color,q,r) for q,r in [(old,j/n),(old,(j+1)/n),(u,(j+1)/n),(u,j/n)]])
                    if fringe and not self.far and 1<i<len(centers)-2 and j%2==0:
                        a=V(self.v[prev[j]]);b=V(self.v[ring[j]])
                        normal=(b-at).normalized()
                        v=self.ring([a-normal*.005,b-normal*.004,b+normal*.016+tangent*.018,a+normal*.013+tangent*.016])
                        self.face(v,[patch(3,q,r) for q,r in [(0,0),(0,1),(1,1),(1,0)]])
            else:self.face(ring[::-1],[patch(color,.01,.5)]*n)
            prev=ring;old=u
        self.face(ring,[patch(color,.99,.5)]*n)
    def bead(self,c,x,y,z,w,h,d,n=7):
        if self.far:
            self.loft(c,[(x,y,z-d,.32*w,.32*h),(x,y,z,w,h),(x,y,z+d,.32*w,.32*h)],n)
        else:
            self.loft(c,[(x,y,z-d,.25*w,.25*h),(x,y,z-d*.29,w,h),(x,y,z+d*.51,.83*w,.83*h),(x,y,z+d,.22*w,.22*h)],n)
    def eye(self,x,y,z,r,rim):
        for s in [-1,1]:
            if not self.far:self.bead(rim,s*x,y,z,r*.76,r*1.32,r*1.46,5)
            self.bead(5,s*(x+r*.28),y,z+.14*r,r*.81,r,r*1.12,6 if not self.far else 5)
            if not self.far:
                self.loft(31,[(s*(x+r*.94),y+r*.31,z+r*.31,r*.15,r*.14),(s*(x+r*.89),y+r*.35,z+r*.6,r*.12,r*.1)],4)

def squirrel(far):
    coat=Skin(far);head=Skin(far);tail=Skin(far)
    coat.loft(0,[(0,89,-127,5,9),(0,88,-110,33,32),(0,91,-78,49,53),(0,89,-31,51,54),
                 (0,86,9,44,47),(0,91,52,40,45),(0,103,80,33,33),(0,107,109,23,24)],12)
    head.loft(1,[(0,7,-23,16,19),(0,13,-10,32,32),(0,15,10,40,40),(0,13,29,38,34),
                 (0,8,45,31,26),(0,2,59,24,18),(0,3,73,13,11),(0,5,78,6,6)],12)
    head.bead(6,0,7,76,9,6,6,5)
    head.eye(32,22,37,8.7,4)
    for s in [-1,1]:
        head.loft(2,[(s*24,34,-3,12,10),(s*27,49,-5,13,9),(s*30,64,-7,10,6),(s*30,72,-9,4,3)],8,(0,0,1))
        if not far:
            head.loft(6,[(s*26,46,4,4,2),(s*28,54,3,8,2),(s*30,66,-1,3,1)],6,(0,0,1))
            head.bead(4,s*11,-3,60,13,10,14,5)
    tail.loft(2,[(0,0,14,12,14),(0,6,-17,21,23),(0,18,-49,27,30),(0,40,-76,34,38),
                 (0,75,-91,43,46),(0,117,-96,49,53),(0,161,-88,51,55),(0,191,-67,53,56),
                 (0,208,-30,52,53),(0,212,9,48,48),(0,205,43,39,41),(0,189,71,24,25),(0,159,82,4,5)],12,(0,1,0),True)
    parts={'Coat':(coat,(0,0,0)),'Head':(head,(0,109,92)),'Tail':(tail,(0,86,-101))}
    for hind in [False,True]:
        leg=Skin(far)
        rings=[(0,43,0,10,18),(0,20,0,26,38),(0,-3,7,28,38),(0,-24,5,23,30),
               (0,-44,-14,13,16),(0,-57,-23,10,12),(0,-69,-12,9,14)] if hind else [
               (0,20,0,11,13),(0,4,0,16,19),(0,-17,-5,13,15),(0,-44,0,8,10),(0,-63,7,8,9)]
        leg.loft(0,rings,8,(0,0,1))
        y=-71 if hind else -65
        leg.loft(4,[(0,y,-20 if hind else 0,6,5),(0,y,4,12,7),(0,y,21,12,6),(0,y,31,8,3)],5)
        if not far:
            for toe in [-1,0,1]:
                leg.loft(30,[(toe*7,y,22,4,4),(toe*9,y-4,36-abs(toe)*4,.7,1)],4)
        parts['Hind' if hind else 'Fore']=(leg,(36,78,-71) if hind else (24,72,68))
    return parts


def bird(far,species):
    hen=species=='Chicken';dove=species=='Pigeon'
    body=Skin(far);head=Skin(far);neck=Skin(far);leg=Skin(far)
    plumage,hood,wing,shank=(16,17,18,20) if hen else (8,9,11,15) if dove else (12,13,14,28)
    body.loft(plumage,[(0,203 if hen else 134,-149,17,14),(0,188 if hen else 141,-108,47,44),
         (0,159,-51,72,66),(0,167,2,79,80),(0,172,51,71,76),(0,174,86,53,61),(0,181,111,7,13)],12)
    def feather(m,color,a,b,c,wide):
        # Crown and keel share the rachis. A slight V across the vane catches the sun.
        origin=B(a)*.001;mid=B(b)*.001;end=B(c)*.001
        edge=B(wide)*.001
        ids=m.ring([origin-edge*.46,origin+edge*.46,mid-edge,mid+V((0,0,.004)),mid+edge,end])
        for f in [(0,1,3),(1,4,3),(0,3,2),(2,3,5),(3,4,5)]:
            uv=[(.02,.21),(.02,.79),(.62,.05),(.63,.5),(.62,.95),(.98,.5)]
            for order in [f,f[::-1]]:
                m.face([ids[j] for j in order],[patch(color,*uv[j]) for j in order])
    for i in (range(-2,3) if hen and not far else [-1,0,1] if not far else [0]):
        length=234-abs(i)*7 if not hen else 207-abs(i)*11
        if hen:
            body.loft(18,[(i*9,181,-80,14,14),(i*14,218,-136,21,20),
                          (i*17,251-abs(i)*9,-173,17,13),(i*20,292-abs(i)*17,-length,4,4)],6)
        else:
            width=21 if not far else 44
            body.loft(hood,[(i*10,155,-83,width,9),(i*18,134,-171,width,6),
                            (i*23,109,-length,13,2)],4)
    if hen:
        for side in [-1,1]:
            body.loft(18,[(side*49,191,-122,9,11),(side*64,185,-60,19,42),
                (side*66,168,0,22,51),(side*49,165,59,11,28)],8)
            if not far:
                for i in range(4):
                    feather(body,18,(side*79,165+9*i,17),(side*92,152+12*i,-41),(side*73,150+12*i,-110),(0,16,0))
    neck.loft(10 if dove else hood,[(0,-24,0,29,30),(0,1,0,50,49),(0,44,1,44,43),
                   (0,90,0,33,35),(0,132,0,31,30)],8,(0,0,1))
    head.loft(hood,[(0,2,-43,4,7),(0,3,-25,34,37),(0,2,2,43,46),(0,1,27,37,38),(0,-3,47,19,20)],12)
    head.eye(34,8,24,6.8,20 if dove or hen else 12)
    tip=77 if dove else 80 if hen else 117
    head.loft(20 if hen else 28,[(0,-4,33,20,15),(0,-4,52,16,12),(0,-7,tip-10,7,6),(0,-15,tip,1,1)],6)
    if dove and not far:head.bead(7,0,6,54,10,6,10,5)
    if hen:
        for j in (range(4) if not far else [1]):
            head.loft(19,[(0,34,-22+15*j,7,12),(0,47,-20+15*j,7,11),(0,61+6*(j%2),-25+15*j,3,4)],6,(0,0,1))
        for s in [-1,1]:
            head.loft(19,[(s*8,-17,36,5,8),(s*8,-39,42,8,11),(s*9,-57,43,5,5)],5,(0,0,1))
    leg.loft(shank,[(0,8,0,12,13),(0,-38,-12,9,9),(0,-70,-21,6,7),(0,-128,0,4,5)],6,(0,0,1))
    for i in ([-1,0,1,2] if not far else [0]):
        x,z=(i*23,46-abs(i)*10) if i<2 else (0,-23)
        leg.loft(shank,[(0,-128,0,5,5),(x,-134,z,1,1)],4)
    parts={'Coat':(body,(0,0,0)),'Head':(head,(0,313,66)),'Neck':(neck,(0,190,66)),'Fore':(leg,(33,136,0))}
    if not hen:
        for sign in [-1,1]:
            panel=Skin(far)
            panel.loft(wing,[(sign*-17,-3,-5,16,5),(sign*36,19,-24,64,19),
                (sign*101,24,-28,77,22),(sign*168,25,-29,62,18),(sign*225,21,-27,45,11),
                (sign*291,13,-35,15,3)],8)
            if not far:
                for i in range(7):
                    reach=351-14*i-2*i*i
                    feather(panel,13 if not dove else 9,(sign*151,8,27-i*16),(sign*221,9,15-i*15),
                            (sign*reach,11,12-i*21),(0,0,14))
            parts['Left' if sign<0 else 'Right']=(panel,(sign*67,190,47))
    return parts

def pigeon(far):return bird(far,'Pigeon')
def crow(far):return bird(far,'Crow')
def chicken(far):return bird(far,'Chicken')


def dog(far):
    coat=Skin(far);head=Skin(far);tail=Skin(far);lead=Skin(far)
    coat.loft(24,[(0,393,-293,32,49),(0,397,-265,78,85),(0,400,-213,106,109),
                  (0,392,-141,111,116),(0,395,-71,103,111),(0,377,10,118,137),
                  (0,371,84,129,153),(0,377,146,125,157),(0,387,192,112,134),
                  (0,404,233,84,100),(0,426,260,50,66),(0,442,272,24,33)],16)
    coat.loft(22,[(0,367,126,106,126),(0,413,178,115,122),(0,467,217,97,104),
                  (0,511,252,86,93),(0,538,278,76,71)],14,(0,0,1))
    coat.loft(26,[(0,439,202,108,113),(0,441,203,112,117),(0,471,224,105,109),(0,473,225,101,106)],16,(0,0,1))
    if not far:
        coat.bead(27,0,393,315,15,20,5,8)
        coat.loft(27,[(0,397,312,4,3),(0,416,312,5,4)],6,(0,0,1))
    head.loft(22,[(0,20,-68,33,57),(0,25,-41,77,88),(0,29,9,101,106),
                  (0,27,51,96,102),(0,23,85,82,84),(0,9,111,65,64),
                  (0,1,144,57,50),(0,0,149,48,44),(0,4,202,36,31)],16)
    head.loft(25,[(0,-34,82,46,34),(0,-38,128,53,32),(0,-41,168,42,24),(0,-36,191,29,15)],10)
    head.loft(28,[(0,-25,99,43,8),(0,-27,142,58,6),(0,-25,183,43,4),(0,-21,201,25,3)],8)
    head.loft(5,[(0,16,181,32,18),(0,15,200,39,26),(0,14,215,32,21),(0,13,222,18,13)],10)
    head.eye(59,53,105,14,30)
    for s in [-1,1]:
        # Ears fold over the temples, falling just behind the jaw.
        head.loft(23,[(s*52,78,10,28,39),(s*82,92,6,31,54),(s*104,74,4,24,57),
                      (s*115,32,-2,17,48),(s*113,-14,-14,12,36),(s*103,-50,-21,6,12)],10,(0,0,1))
        if not far:
            head.bead(21,s*55,74,93,24,12,16,6)
            head.bead(28,s*20,19,217,9,6,5,5)
    tail.loft(21,[(0,-3,23,27,31),(0,0,-19,43,43),(0,14,-62,49,48),
                  (0,33,-118,41,40),(0,65,-177,34,32),(0,107,-225,28,27),
                  (0,147,-254,19,18),(0,166,-262,12,11)],10)
    tail.loft(25,[(0,137,-250,18,16),(0,161,-261,17,17),(0,192,-267,5,6)],8)
    lead.loft(26,[(0,0,0,6,6),(0,1000,0,6,6)],5,(0,0,1))
    parts={'Coat':(coat,(0,0,0)),'Head':(head,(0,507,262)),'Tail':(tail,(0,445,-259)),'Lead':(lead,(0,0,0))}
    for hind in [False,True]:
        leg=Skin(far)
        sections=[(0,100,-12,26,31),(0,61,-12,52,78),(0,7,0,61,92),(0,-51,16,55,80),
                  (0,-99,33,43,56),(0,-132,22,37,43),(0,-195,-27,26,35),
                  (0,-232,-48,22,25),(0,-255,-42,19,23),(0,-314,-15,17,19)] if hind else [
                  (0,92,2,32,42),(0,39,3,57,72),(0,-16,2,55,69),(0,-68,-14,45,55),
                  (0,-121,-24,30,36),(0,-160,-14,26,31),(0,-205,-5,23,26),
                  (0,-266,0,18,21),(0,-306,-3,21,23)]
        leg.loft(22,sections,10,(0,0,1))
        leg.loft(25,[(0,-292,-22 if hind else -3,18,20),(0,-322,-10,21,22),(0,-344,4,26,23)],8,(0,0,1))
        leg.loft(25,[(0,-345,-21,17,16),(0,-342,1,32,24),(0,-345,23,32,21),(0,-350,44,24,12)],8)
        if not far:
            for i in [-1,0,1]:
                leg.loft(25,[(i*17,-347,22,12,15),(i*18,-352,39,13,14),(i*18,-356,58-abs(i)*6,8,8)],4)
        parts['Hind' if hind else 'Fore']=(leg,(81,366,-169) if hind else (81,366,150))
    return parts


def preview(name):
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
    objs=[];sockets={}
    for lod in range(2):
        total=0
        for part,(m,at) in globals()[name.lower()](lod).items():
            o=m.object(f'{name}_{part}_LOD{lod}')
            sockets[o]=(part,at,lod);objs.append(o)
            total+=sum(len(f)-2 for f in m.f)*(2 if part in ['Fore','Hind'] else 4 if part=='Lead' else 1)
        print('TOTAL',name,lod,total,flush=True)
    export(name,objs)
    mat=painted('Wild');nt=mat.node_tree
    base=next(n for n in nt.nodes if n.type=='TEX_IMAGE' and '_Base' in n.image.name)
    clip=nt.nodes.new('ShaderNodeMath');clip.operation='GREATER_THAN';clip.inputs[1].default_value=.45
    nt.links.new(base.outputs[1],clip.inputs[0]);nt.links.new(clip.outputs[0],nt.nodes.get('Principled BSDF').inputs['Alpha'])
    # The duplicated feet are preview instances only. Unity draws them from one mesh.
    scale={'Pigeon':.82,'Chicken':1.26}.get(name,1)
    for o in objs:
        part,at,lod=sockets[o];o.data.materials.append(mat)
        o.location=B(at)*(.001*scale);o.scale=(scale,)*3
        if part in ['Fore','Hind']:
            other=o.copy();bpy.context.collection.objects.link(other);other.location.x*=-1
            sockets[other]=sockets[o]
        if part in ['Right','Left']:
            from mathutils import Euler
            sign=1 if part=='Right' else -1
            # Unity ZXY Euler angles, mapped into Blender's right handed axes.
            o.rotation_euler=(Matrix.Rotation(math.radians(-sign*98),4,'Z')@Matrix.Rotation(math.radians(-76),4,'X')).to_euler()
            o.scale=(scale*.56,scale*.8,scale)
    sc=bpy.context.scene;sc.render.engine='BLENDER_EEVEE';sc.eevee.taa_render_samples=12
    sc.render.resolution_percentage=100;sc.render.resolution_x=640;sc.render.resolution_y=512
    sc.view_settings.look='AgX - Medium High Contrast'
    bpy.ops.mesh.primitive_plane_add(size=150)
    bpy.context.object.data.materials.append(material('Ground',(.215,.205,.165))[0])
    # A hand to scale, resting beside the animal.
    hand=material('Scale',(.24,.225,.204))[0];fingers=[]
    def digit(x,y,z,a,b,c):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=8,location=(x,y,z))
        o=bpy.context.object;o.scale=(a,b,c);o.data.materials.append(hand);fingers.append((o,o.location.copy()))
    digit(0,0,.023,.047,.059,.022)
    for j in range(4):digit((j-1.5)*.021,-.072,.015,.011,.061-.005*abs(1-j),.012)
    digit(-.049,-.024,.017,.017,.039,.016)
    bpy.ops.object.camera_add();camera=sc.camera=bpy.context.object
    bpy.ops.object.light_add(type='SUN');sun=bpy.context.object;sun.data.angle=.23
    bpy.ops.object.light_add(type='AREA',location=(1,-1,1.6));fill=bpy.context.object
    fill.data.size=2;fill.rotation_euler=(-fill.location).to_track_quat('-Z','Y').to_euler()
    sky=sc.world.node_tree.nodes.get('Background');sky.inputs[0].default_value=(.67,.75,.85,1)
    span=1.59 if name=='Dog' else .84 if name=='Chicken' else .63
    at=V((0,.032,.36 if name=='Dog' else .231 if name=="Chicken" else .166))
    angles=[('front',0),('side',90),('three',54),('evening',-63),('night',37),('far',45)]
    if name in ['Pigeon','Crow']:angles.append(('flight',32))
    for label,angle in angles:
        if label=='flight':
            span=.95
            for o,(part,_,_) in sockets.items():
                if part in ['Left','Right']:
                    o.scale=(scale,)*3
                    o.rotation_euler=(0,.28 if part=='Right' else -.28,0)
                if part=='Neck':o.rotation_euler.x=math.radians(86)
                if part=='Head':o.location=B((0,.199,.189))*scale
                if part=='Fore':o.rotation_euler.x=math.radians(80)
                o.location.z+=.28
            at.z+=.28
        far=label=='far';night=label=='night';low=label=='evening'
        for o,(_,_,lod) in sockets.items():o.hide_render=lod!=int(far) or sockets[o][0]=="Lead"
        sky.inputs[1].default_value=.06 if night else .36 if low else .74
        sun.rotation_euler=(1.32 if low else .72,.27,-.91)
        sun.data.energy=0 if night else 4
        sun.data.color=(1,.55,.29) if low else (1,.925,.81)
        fill.data.energy=48 if night else 75
        fill.data.color=(1,.66,.37) if night else (.83,.89,1)
        a=math.radians(angle);right=V((cos(a),sin(a),0));back=V((-sin(a),cos(a),0))
        for o,b in fingers:
            o.location=right*(b.x+span*.385)+back*(b.y+.23)+V((0,0,b.z));o.rotation_euler.z=a
        dist=15 if far else 3
        camera.location=V((0,0,.94 if name=='Dog' else .65))-back*dist
        camera.rotation_euler=(at-camera.location).to_track_quat('-Z','Y').to_euler()
        camera.data.lens=55 if far else 36*(at-camera.location).length/span
        sc.render.filepath=str(renders/(name+'-'+label+'.png'))
        bpy.ops.render.render(write_still=True)

if __name__=='__main__':
    wildlife_atlas()
    for name in args[1:]:preview(name)
