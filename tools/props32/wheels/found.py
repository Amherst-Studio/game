"""Blender 5.2, -t 3 -P found.py -- <working directory> [render] [asset names].
Authored in game-space millimeters. Only exterior surfaces are represented.
"""
import bpy, bmesh, sys, math, random, json
from pathlib import Path
from mathutils import Vector
from math import pi, sin, cos, copysign
args=sys.argv[sys.argv.index('--')+1:]
home=Path(args[0])
out=home/'out'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
ash,wal,blue,iron,edge,tape,red,brass=range(8)
def world(p):
    x,y,z=p
    return Vector((-x,-z,y))*.001

def surface():
    m=bpy.data.materials.new('Found')
    m.use_nodes=True
    nodes=m.node_tree.nodes
    link=m.node_tree.links.new
    bs=nodes.get('Principled BSDF')
    def tex(k):
        t=nodes.new('ShaderNodeTexImage')
        t.image=bpy.data.images.load(str(out/('Found_'+k+'.png')))
        if k!='Base':t.image.colorspace_settings.name='Non-Color'
        t.image.alpha_mode='CHANNEL_PACKED'
        return t
    link(tex('Base').outputs[0],bs.inputs['Base Color'])
    normal=nodes.new('ShaderNodeNormalMap')
    link(tex('Normal').outputs[0],normal.inputs['Color'])
    link(normal.outputs[0],bs.inputs['Normal'])
    mask=tex('Mask')
    split=nodes.new('ShaderNodeSeparateColor')
    link(mask.outputs[0],split.inputs[0])
    link(split.outputs[0],bs.inputs['Metallic'])
    inv=nodes.new('ShaderNodeMath')
    inv.operation='SUBTRACT'
    inv.inputs[0].default_value=1
    link(mask.outputs[1],inv.inputs[1])
    link(inv.outputs[0],bs.inputs['Roughness'])
    return m
paint=surface()
def part(key='Body',pivot=(0,0,0)):
    global current
    current=pieces.setdefault(key,(pivot,[],[],[],[]))

def power(x,p):return copysign(abs(x)**p,x)
# Each station gives length, height of center, half width, half depth and optional lateral offset.
def loft(rows,color,p=1,n=24,axis='z',rim=None,twist=0):
    pivot,v,f,uv,smooth=current
    start=len(v)
    u0=rng.uniform(24,420)
    total=0
    us=[]
    for i,row in enumerate(rows):
        z,y,r,h=row[:4]
        x=row[4] if len(row)>4 else 0
        if i:total+=max(.4,math.dist(row[:4],rows[i-1][:4]))
        us.append((u0+total*1.7)/2048)
        for j in range(n):
            a=2*pi*j/n+twist
            X=x+r*power(cos(a),p)
            Y=y+h*power(sin(a),p)
            point=(X,Y,z) if axis=='z' else (X,z,Y) if axis=='y' else (z,X,Y)
            v.append(world(point)-world(pivot))
    for i in range(len(rows)-1):
        c=rim.get(i,color) if rim else color
        for j in range(n):
            a=start+i*n+j
            b=start+i*n+(j+1)%n
            f.append((a,b,b+n,a+n))
            t=(c+.065+.87*j/n)/8
            s=t+.87/n/8
            uv.extend([(us[i],t),(us[i],s),(us[i+1],s),(us[i+1],t)])
            smooth.append(True)
    for i in (0,len(rows)-1):
        f.append(tuple(range(start+i*n,start+(i+1)*n)))
        for j in range(n):
            a=2*pi*j/n
            uv.append((u0/2048+.062+.05*cos(a),(color+.5+.4*sin(a))/8))
        smooth.append(False)

def trim(rows,c,p=.4,n=24,axis='z',wear=None):
    # Round both end lips, retaining the shoulders of the section.
    a,b=rows[0],rows[-1]
    d=min(2.4,(b[0]-a[0])*.21,a[2]*.39,a[3]*.39,b[2]*.39,b[3]*.39)
    def lip(r,s):
        z,y,w,h,*x=r
        return [(z,y,w-d,h-d,*x),(z+s*d*.28,y,w-d*.28,h-d*.28,*x),(z+s*d,y,w,h,*x)]
    seq=lip(a,1)+rows[1:-1]+lip(b,-1)[::-1]
    loft(seq,c,p,n,axis,{0:wear,len(seq)-2:wear} if wear!=None else None)

def band(z,end,y,w,h,c=blue,x=0,p=.31,n=20,axis='z',wear=None):
    trim([(z,y,w,h,x),(end,y,w,h,x)],c,p,n,axis,wear)
def rod(z,end,y,r,c=blue,x=0,axis='z',wear=None):
    band(z,end,y,r,r,c,x,1,24,axis,wear)
def pin(z,y,x,r=3):
    # Recessed slot in a domed escutcheon on each side.
    for s in (-1,1):
        a=s*x
        rod(a-1,a+1,z,r*1.36,blue,y,'x')
        rod(a-1.35,a+1.35,z,r,edge,y,'x')
        band(a-1.48,a+1.48,z,.32,r*.77,tape,y,.5,8,'x')
def wrap(start,end,r,h,y=0,step=14):
    band(start,end,y,r,h,tape,p=1,n=28)
    for i in range(start+5,end-4,step):
        loft([(i,y,r+.05,h+.05),(i+.6,y,r+.48,h+.48),(i+2,y,r+.06,h+.06)],tape,1,24)
        for j in range(72):
            current[1][-72+j].y+=.003*cos(2*pi*j/24)
def bat():
    trim([(-170,0,21,21),(-165,0,23,23),(-160,0,22,22),(-156,0,18,18),
          (-151,0,14,14),(-130,0,13,13),(20,0,12.6,12.6),(117,0,13.6,13.6),
          (190,0,15,15),(280,0,19,19),(396,0,27,27),(462,0,30,30),(535,0,32,32),
          (648,0,32,32),(659,0,31.4,31.4),(666,0,28,28),(670,0,21,21)],ash,1,40)
    wrap(-151,94,14.4,14.4,step=12)
    for z,r,d in [(88,15,8),(97,14,2),(418,28.6,4),(427,29,2),(436,29.4,2)]:
        rod(z,z+d,0,r,red if d>2 else wal)
    rod(-170,-169,0,12,wal)
def axe():
    trim([(-140,-9,14,22),(-133,-9,16,24),(-118,-6,15,20),(-89,-3.8,13,17),
          (-15,0,12,16),(48,1,11,15),(137,1,11,15),(240,-4,11,16),
          (351,-12,12,17),(402,-12,13,18),(467,-3,13,19),(509,0,12,17),(550,0,10,15)],ash,.84,28)
    # Flared bit, recessed cheeks, poll, wedge and leather overstrike collar.
    loft([(-151,494,1,52),(-149,494,1.7,53),(-138,495,3.4,51),(-130,496,4.6,48),
          (-91,503,7.5,36),(-58,509,10,31),(-36,513,13,31),(-20,514,16,33),
          (-5,514,17,34),(16,514,16.5,34),(25,514,14,33),(38,514,14,33),(40,514,12,31)],
          iron,.24,32,'y',{0:edge,1:edge,2:edge,11:edge})
    # Convex cutting arc.
    for i in range(32*4):
        a=current[1][-32*13+i]
        a.z+=.009*((a.y+.494)/.053)**2*(1-i//32*.22)
    band(549,551,0,1.7,12,blue)
    for z,r,h,y in [(431,14,19,-9),(444,14.3,19,-7),(457,14.5,20,-4),(470,15,21,-3)]:
        band(z,z+14,y,r,h,wal,p=.83)
    pin(-105,-6,13,3.4)
def sledgehammer():
    trim([(-300,0,15,19),(-291,0,18,22),(-274,0,16,20),(-235,0,15,18),
          (0,0,14,18),(311,0,15,19),(409,0,18,23),(534,0,16,21)],ash,.86,28)
    wrap(-269,-117,17.8,21.8,step=18)
    band(358,435,0,20,25,tape,p=.75)
    for i in range(364,430,9):band(i,i+4,0,21,26,tape,p=.75)
    loft([(-101.5,480,38,38),(-98,480,43,43),(-88,480,48,48),(-61,480,48,48),
          (-41,480,50,49),(-26,480,55.5,52),(26,480,55.5,52),(41,480,50,49),
          (61,480,48,48),(88,480,48,48),(98,480,43,43),(101.5,480,38,38)],
          blue,.53,24,'y',{0:edge,1:iron,9:iron,10:edge})
    band(531,534,0,17,21,wal,p=.8)
    for y in [-9,9]:rod(533,534,y,4,iron)
def hammer():
    trim([(-75,2,11,15),(-69,2,14,18),(-59,2,14,18),(-30,1,12,15),(7,0,12,15),
          (42,0,13,16),(69,-1,12,14),(114,-3,10,12),(184,-2,9,12),(226,0,11,15),
          (269,0,10,14)],wal,.83,28)
    pin(-45,1,13,2.8)
    band(202,235,-1,12,16,blue,p=.75,wear=iron)
    trim([(-83,249,17.5,17.5),(-75,249,17.4,17.4),(-68,249,13,13),(-59,249,10,10),
          (-47,249,10,10),(-36,249,13,14),(-29,249,15,17),(-20,249,15,18),
          (12,249,15,18),(24,248,14,17),(32,247,13,14)],iron,.69,28,'y',edge)
    for s in (-1,1):
        trim([(22,249,7,14,s*7),(36,246,7,12,s*7),(48,240,6.8,9,s*7.5),
              (58,231,6,7,s*8),(67,219,5.5,5,s*9),(72,210,4,2,s*10)],iron,.41,20,'y',edge)
    band(267,269,0,2,11,blue)
def crowbar():
    # Bent drop forging with two split tips.
    rows=[(-129,-5,9,6),(-106,3,10,9),(-90,4,10,10),(-53,1,9,9),(-49,0,9,9),(85,0,9,9),(100,0,10,10),(370,0,10,10),(395,-1,10,10)]
    for j in range(1,17):
        a=pi*j/16
        rows.append((403.5+43.5*sin(a),-44.5+43.5*cos(a),10,10))
    loft(rows,red,.78,24)
    for j in range(1,17):
        a=pi*j/16
        for k in range(24):
            v=current[1][(8+j)*24+k]
            dy=v.z-(-44.5+43.5*cos(a))*.001
            v.z-=dy*(1-cos(a))
            v.y-=dy*sin(a)
    for s in [-1,1]:
        loft([(355,-81,3,1,s*7.5),(363,-85,3.8,3,s*6.7),(380,-88,5,6,s*5.3),(405,-88,5,10,s*5)],iron,.45,20,rim={0:edge,2:red})
        loft([(-150,-17,3.4,1,s*7),(-144,-14,4,2,s*6.5),(-130,-6,5,6,s*5),(-118,-1,4.7,7,s*4.7)],iron,.42,20,rim={0:edge,2:red})
    wrap(-49,85,10.02,10.52,0,13)


def guard(z,y,w,h):
    # Swept bow under the receiver.
    path=[(z-w,y+h),(z-w,y),(z-w*.88,y-h*.65),(z-w*.58,y-h*.94),
          (z,y-h),(z+w*.58,y-h*.94),(z+w*.88,y-h*.65),(z+w,y),(z+w,y+h)]
    loft([(a,b,4,1.8) for a,b in path],blue,.45,12)
    for i,(a,b) in enumerate(path):
        prev=path[max(i-1,0)]
        nxt=path[min(i+1,len(path)-1)]
        t=math.atan2(nxt[1]-prev[1],nxt[0]-prev[0])
        for j in range(12):
            v=current[1][-108+i*12+j]
            d=v.z-b*.001
            v.z+=d*(cos(t)-1)
            v.y+=d*sin(t)
def trigger(z,y):
    trim([(y-19,z+2,2,1.4),(y-16,z-2,2.3,2),(y-12,z-5,2.4,2.2),
          (y-6,z-4,2.5,2.8),(y,z,2.8,3.2),(y+6,z,3,3)],iron,.72,12,'y',edge)
def muzzle(start,end,y,r,x=0):
    # Dark inset at the end face only.
    loft([(start,y,r,r,x)]+[(end-1,y,r,r,x),(end,y,r-.7,r-.7,x),
          (end,y,r*.65,r*.65,x),(end-4,y,r*.65,r*.65,x)],blue,1,32,rim={1:iron,2:edge,3:tape})
    rod(end-4.5,end-3.8,y,r*.64,tape,x)
def stock(z,bottom,top,width,neck,ny,nh):
    mid=(bottom+top)/2
    h=(top-bottom)/2
    band(z,z+12,mid,width,h,tape,p=.63)
    band(z+11,z+14,mid,width-.4,h-.6,iron,p=.63)
    for i in [mid-h*.56,mid+h*.56]:rod(z,z+1,i,4,blue)
    trim([(z+13,mid,width,h),(z+29,mid+1,width,h-1),(z+69,mid+5,width-1,h-6),
          (neck-65,mid+11,width-2,h-13),(neck-39,ny-2,width-4,nh+10),
          (neck-22,ny-3,width-6,nh+2),(neck,ny,width-6,nh)],wal,.64,28)
    # Raised cheek pads with a feathered comb.
    for s in [-1,1]:
        loft([(z+29,mid+10,2,19,s*(width-3)),(z+44,mid+11,4,23,s*(width-3)),
              (neck-81,mid+15,4,18,s*(width-5)),(neck-54,ny+8,1,5,s*(width-7))],wal,.76,20)
    pin(z+42,mid-h*.46,width*.9,2.6)
def shotgun():
    stock(-310,-67,26,23,17,4,18)
    trim([(-44,-8,16,16),(-37,-13,17,22),(-27,-16,17,24),(-16,-10,16,22),
          (3,1,16,18),(34,9,17,20),(48,14,18,22)],wal,.72)
    trim([(21,14,18,21),(38,18,20,26),(70,20,23,29),(97,21,25,30),
          (138,21,26,30),(154,17,25,26),(179,7,22,18),(197,5,20,15)],blue,.29,28,wear=iron)
    for s in [-1,1]:
        trim([(48,15,1,8,s*21),(70,15,2,16,s*22),(126,16,2,18,s*25),(143,15,1,11,s*25)],iron,.52,16)
    pin(85,16,24,4)
    pin(184,5,21,6)
    guard(70,-20,39,18)
    trigger(68,-6)
    trigger(88,-6)
    band(63,119,50,8,3,iron,p=.66)
    trim([(64,58,9,4),(74,58,10,5),(87,57,6,5),(108,54,4,4)],blue,.7,20,wear=iron)
    rod(47,58,104,6,iron,axis='y')
    for s in [-1,1]:band(83,90,60,1.5,5,blue,s*5)
    part('Barrels',(0,5,190))
    for x in [-15.5,15.5]:
        trim([(142,33,16,16,x),(199,33,16,16,x),(280,33,14,14,x),(420,33,12.5,12.5,x)],blue,1,32,wear=iron)
        muzzle(419,852,33,12.5,x)
        rod(142,144,33,10,tape,x)
    trim([(144,47,7,4),(218,47,6,4),(425,45,5,4),(850,45,5,4)],blue,.3,16,wear=iron)
    rod(48,54,836,2.8,brass,axis='y')
    trim([(197,7,17,13),(214,6,22,17),(266,5,24,17),(365,6,23,16),
          (394,8,21,14),(411,12,16,10),(419,14,8,5)],wal,.68,28)
    band(264,326,-11,5,1.6,iron,p=.72)
    for i in [211,393]:band(i,i+4,7,22.5,17.2,blue,p=.69)
def revolver():
    trim([(-75,-29,12,26),(-72,-29,14,30),(-65,-29,15,29),(-53,-26,16,24),
          (-32,-17,16,21),(-13,-6,15,21),(3,-1,14,22),(17,0,12,22),(24,1,11,17)],wal,.61,28,'y')
    for s in [-1,1]:
        trim([(-66,-30,2,19,s*13),(-51,-27,2.4,17,s*14.7),(-19,-9,2.3,14,s*14.6),
              (4,-2,2,12,s*12)],tape,.72,20,'y')
    pin(-21,-43,15.5,3)
    pin(0,1,13.5,3)
    trim([(-27,17,9,7),(-16,25,12,17),(7,32,13,26),(26,36,14,30),(43,36,14,30)],blue,.42,24,wear=iron)
    band(22,114,65,9,5,blue,wear=iron)
    band(17,111,15,10,9,blue)
    band(95,116,41,12,27,blue,wear=iron)
    muzzle(110,235,55,10)
    trim([(107,36,10,10),(148,35,10,10),(209,37,9,9),(232,41,8,5)],blue,.39,20,wear=iron)
    rod(116,192,37,3.5,iron,-8)
    band(108,234,66,6,3,blue,wear=iron)
    for i in [120,145,170,195]:
        band(i,i+19,65,6.1,1.7,tape)
    trim([(205,70,2,2),(217,73,2,6),(225,73,2,6),(229,71,2,3)],blue,.32,12)
    band(215,218,75,1.8,2.5,red)
    band(24,71,71,7,2.3,iron)
    for s in [-1,1]:band(53,64,75,2,4,blue,s*5)
    guard(57,-5,31,18)
    pin(20,26,13,3)
    pin(106,21,11,2)
    band(12,32,48,3,5,iron,-13,.7)
    part('Cylinder',(0,44,68))
    rod(41,97,44,17.5,blue,wear=iron)
    for z in [45,88]:rod(z,z+2,44,17.5,iron)
    for i in range(6):
        a=pi*i/3
        x,y=sin(a)*11,44+cos(a)*11
        rod(40,42,y,4.7,brass,x)
        rod(39.8,41,y,2,iron,x)
        # Dark oval reliefs following the drum.
        trim([(54,44+cos(a)*16,1,1,sin(a)*16),(60,44+cos(a)*16,2,2,sin(a)*16),
              (82,44+cos(a)*16,2,2,sin(a)*16),(85,44+cos(a)*16,1,1,sin(a)*16)],iron,1,16)
    part('Hammer',(0,53,23))
    trim([(-11,73,4,2),(0,70,4,5),(8,62,5,8),(20,53,5,10),(27,53,4,8)],iron,.53,20,wear=edge)
    part('Trigger',(0,0,55))
    trigger(55,3)
def rifle():
    stock(-298,-79,42,23,3,18,20)
    trim([(-57,4,15,19),(-43,0,17,25),(-27,-4,18,27),(-14,2,17,26),(10,19,17,22),
          (36,34,20,22),(150,34,22,24),(203,37,21,21),(270,39,21,20),
          (415,42,19,18),(467,44,18,16),(488,48,16,12)],wal,.61,28)
    rod(10,202,73,16,blue,wear=iron)
    band(9,166,56,17,8,blue)
    band(86,163,13,14,10,blue,wear=iron)
    guard(48,1,31,17)
    pin(34,37,20)
    pin(162,39,21)
    band(468,483,46,18,16,blue,p=.6,wear=iron)
    trim([(173,73,15,15),(208,73,14,14),(321,73,11,11),(490,73,10,10)],blue,1,28)
    muzzle(489,839,73,10)
    rod(788,810,73,11,blue,wear=iron)
    band(794,809,87,3,7,iron)
    # Stepped optic with mounting rings, knurled dial and recessed glass.
    trim([(-60,117,21,21),(-26,117,21,21),(-15,117,19,19),(0,117,13,13),
          (123,117,13,13),(159,117,26,26),(198,117,26,26)],blue,1,32,wear=iron)
    for z,r in [(-56,22),(-34,22),(165,26.5),(190,26.5)]:
        rod(z,z+5,117,r,iron if z==-34 else blue,wear=iron)
    for z in (14,99):
        band(z,z+15,94,11,9,blue)
        rod(z,z+15,117,16,blue,wear=iron)
    for z,r,side in [(-60,17,-1),(198,21,1)]:
        idx=len(current[3])
        loft([(z,117,r,r),(z+side*.8,117,r*.87,r*.87),(z+side*1.4,117,r*.55,r*.55),
              (z+side*1.7,117,r*.2,r*.2)],blue,1,28)
        for i in range(idx,len(current[3])):
            current[3][i]=(.963,.313)
        loft([(z,117,r+2,r+2),(z+side*2,117,r+2,r+2),(z+side*2,117,r,r),
              (z+side*.2,117,r,r)],blue,1,28,rim={1:iron})
        del current[2][-2:],current[3][-56:],current[4][-2:]
    rod(126,145,63,12,blue,axis='y',wear=iron)
    rod(-29.5,29.5,63,11,blue,117,'x',iron)
    for i in range(24):
        a=2*pi*i/24
        rod(136,143,63+11.8*cos(a),.75,iron,11.8*sin(a),'y')
    part('Bolt',(0,74,120))
    rod(42,134,74,8,iron,11,wear=edge)
    loft([(45,75,5,5,23),(54,77,4,4,23),(67,80,4,4,21),(73,80,5,5,15)],iron,1,20,'y')
    rod(69,82,46,7.5,blue,22,wear=iron)
    part('Trigger',(0,19,47))
    trigger(49,16)
def smg():
    stock(-362,-41,60,21,-80,44,22)
    trim([(-135,90,20,19),(-124,90,22,21),(132,90,22,21),(173,91,21,20),(211,92,18,18)],blue,.32,24,wear=iron)
    for x in [-14,14]:
        band(-110,134,110,2,1.6,blue,x,.73,12)
    for z in [-110,-49,87,143]:
        rod(109,111.5,z,3,iron,0,'y')
    for z in [-85,-65]:
        rod(-24,24,z,4,iron,87,'x')
    for z in [227,248,269,290]:
        for x in [-18,18]:
            band(z,z+4,55,1.8,9,wal,x,.65,12)
    trim([(-102,63,16,11),(-58,60,17,14),(23,59,17,15),(90,59,17,15),
          (110,52,19,22),(146,52,19,22),(160,60,17,14)],blue,.3,24,wear=iron)
    trim([(-61,-25,14,21),(-55,-25,16,23),(-44,-22,16,20),(-9,-6,14,18),(15,6,14,18),
          (32,8,15,21),(47,5,16,28)],wal,.6,24,'y')
    pin(-19,-38,15,3)
    pin(7,25,14,3)
    pin(-62,60,17,3)
    guard(62,31,31,19)
    band(-135,-95,112,12,3,iron)
    for s in (-1,1):band(-133,-116,118,2,4,blue,s*8)
    rod(-27.5,-20,24,8,iron,68,'x')
    band(-24,122,91,1,6,tape,21.2)
    band(-4,69,110,9,1.5,iron)
    for s in (-1,1):
        band(157,201,87,2,9,iron,s*20)
    muzzle(206,447,92,11)
    for i in range(215,286,8):rod(i,i+4,92,15,blue,wear=iron)
    rod(399,431,92,14,blue,wear=iron)
    band(405,422,112,3,10,blue)
    trim([(180,59,17,12),(214,55,19,17),(244,53,20,20),(289,56,19,18),
          (322,57,18,17),(341,61,15,14),(350,65,11,10)],wal,.6,24)
    for z in [215,318]:pin(z,57,18.5,3)
    part('Bolt',(1,84,40))
    rod(15,27,45,5,iron,91,'x')
    rod(24,27.5,45,8,blue,91,'x',iron)
    part('Magazine',(0,-6,120))
    band(-134,46,120,13,22,blue,axis='y',wear=iron)
    band(-134,-128,120,14,23,iron,axis='y')
    for s in (-1,1):
        for z in [111,129]:band(-121,22,z,1.2,2.5,iron,s*13,.65,12,'y')
    part('Trigger',(0,53,74))
    trigger(73,48)


def triangles(o):return len(o.data.loop_triangles)
def apply(o,mod):
    bpy.context.view_layer.objects.active=o
    bpy.ops.object.modifier_apply(modifier=mod.name)
def build(name,key,level,data,budget):
    pivot,v,f,uv,smooth=data
    title=name+('_'+key if key!='Body' else '')+'_LOD'+str(level)
    m=bpy.data.meshes.new(title)
    m.from_pydata(v,[],f)
    tex=m.uv_layers.new()
    for loop,co in zip(tex.data,uv):loop.uv=co
    for poly,s in zip(m.polygons,smooth):poly.use_smooth=s
    bm=bmesh.new()
    bm.from_mesh(m)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(m)
    bm.free()
    m.update()
    o=bpy.data.objects.new(title,m)
    o.location=world(pivot)
    scene.collection.objects.link(o)
    if triangles(o)>budget:
        dec=o.modifiers.new('Reduction','DECIMATE')
        dec.ratio=(budget-2)/triangles(o)
        dec.use_collapse_triangulate=True
        apply(o,dec)
    if not level:
        w=o.modifiers.new('Area','WEIGHTED_NORMAL')
        w.keep_sharp=True
        w.weight=30
        apply(o,w)
    o.data.materials.append(paint)
    return o

def export(name,objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,
        object_types={'EMPTY','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',
        use_mesh_modifiers=False,add_leaf_bones=False,bake_anim=False,path_mode='STRIP',use_custom_props=False)

def count(data):return sum(len(face)-2 for face in data[2])
def merge(parts):
    verts,faces,uvs,norms=[],[],[],[]
    for pivot,v,f,uv,smooth in parts.values():
        base=len(verts)
        verts.extend(pt+world(pivot) for pt in v)
        faces.extend(tuple(i+base for i in face) for face in f)
        uvs.extend(uv)
        norms.extend(smooth)
    return (Vector(),verts,faces,uvs,norms)
def generate(fn):
    global pieces,rng
    pieces={}
    rng=random.Random(195)
    part()
    fn()
    name=fn.__name__
    merged=merge(pieces)
    total=count(merged)
    levels=[]
    for lod,limit in enumerate([7970,1190,298]):
        group=pieces if lod==0 else {'Body':merged}
        levels.append([build(name,key,lod,data,int(limit*count(data)/total)) for key,data in group.items()])
    export(name,sum(levels,[]))
    verts=[pt.co+o.location for o in levels[0] for pt in o.data.vertices]
    lo,hi=[Vector(func(v[i] for v in verts) for i in range(3)) for func in (min,max)]
    stats=[sum(map(triangles,g)) for g in levels]
    sizes=[round((hi[i]-lo[i])*1000,2) for i in [0,2,1]]
    print(name,sizes,stats,flush=True)
    assert all(a<=b for a,b in zip(stats,(8000,1200,300)))
    log[name]=[sizes,stats,(out/(name+'.fbx')).stat().st_size]
    if 'render' in args:review(name,levels,(lo+hi)/2,hi-lo)
    for o in sum(levels,[]):bpy.data.objects.remove(o,do_unlink=True)
log={}
def run():
    for fn in [axe,crowbar,hammer,sledgehammer,bat,shotgun,revolver,rifle,smg]:
        if len(args)<3 or fn.__name__ in args:generate(fn)
    report=home/'numbers.json'
    previous=json.loads(report.read_text()) if report.exists() else {}
    report.write_text(json.dumps(previous|log,indent=2))



def studio():
    global cam,lights,background
    scene.render.engine='BLENDER_EEVEE'
    scene.eevee.taa_render_samples=20
    scene.render.resolution_percentage=100
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.world=bpy.data.worlds.new('Sweep')
    scene.world.use_nodes=True
    background=scene.world.node_tree.nodes.get('Background').inputs[0]
    cam=bpy.data.objects.new('View',bpy.data.cameras.new('Review'))
    scene.collection.objects.link(cam)
    scene.camera=cam
    cam.data.clip_start=.005
    lights=[]
    for pos,size in [((-.7,.3,1.1),1.3),((.5,-.6,.7),.65),((-.2,-.4,-.6),.7)]:
        l=bpy.data.lights.new('Strip','AREA')
        l.shape='RECTANGLE'
        l.size=size
        l.size_y=size*.42
        obj=bpy.data.objects.new('Softbox',l)
        scene.collection.objects.link(obj)
        obj.location=pos
        obj.rotation_euler=(-obj.location).to_track_quat('-Z','Y').to_euler()
        lights.append(l)
def hand(center):
    # 185 mm open hand, drawn in side elevation as a scale reference only.
    outline=[(0,-29),(36,-38),(78,-41),(113,-44),(143,-44),(149,-40),(149,-34),(145,-30),
        (100,-23),(108,-19),(167,-24),(174,-20),(174,-12),(168,-8),(107,-4),
        (109,0),(179,0),(185,5),(185,12),(180,16),(107,19),(107,22),(165,24),(171,29),
        (170,36),(162,40),(80,40),(68,44),(80,54),(107,71),(110,79),(105,85),(95,84),
        (60,70),(28,52),(0,35)]
    m=bpy.data.meshes.new('Scale')
    m.from_pydata([(0,center.y+(.092-x*.001),center.z+y*.001) for x,y in outline],[],[list(range(len(outline)))])
    o=bpy.data.objects.new('185 mm',m)
    scene.collection.objects.link(o)
    mat=bpy.data.materials.new('Scale')
    mat.diffuse_color=(.32,.3,.26,1)
    m.materials.append(mat)
    return o
def review(name,levels,center,dims):
    length=dims.y
    ref=hand(center-Vector((0,0,dims.z*.5+.11)))
    for view in ('quarter','side','eye','front','far','evening','night','middle'):
        for i,g in enumerate(levels):
            for o in g:o.hide_render=i!=(2 if view=='far' else 1 if view=='middle' else 0)
        ref.hide_render=view!='side'
        bg=(.19,.23,.27,1)
        powers=[34,52,11]
        colors=[(1,.91,.79),(.77,.87,1),(1,.83,.69)]
        if view=='evening':
            bg=(.15,.10,.08,1)
            powers=[7,18,4]
            colors[1]=(1,.49,.2)
        if view=='night':
            bg=(.014,.022,.046,1)
            powers=[13,4,1]
            colors[0]=(1,.71,.43)
        background.default_value=bg
        for l,p,c in zip(lights,powers,colors):l.energy=p;l.color=c
        aim=center.copy()
        direction=Vector((-1,.58,.41))
        width=max(length*1.06,(dims.z+length*.20)*2.24)
        w,h=1000,500
        cam.data.type='ORTHO'
        cam.data.sensor_fit="AUTO"
        if view=='side':
            direction=Vector((-1,0,0))
            aim.z-=.08
            width=max(length*1.12,(dims.z+.21)*1.72)
            h=650
        if view=='front':
            direction=Vector((-.09,-1,.05))
            width=max(dims.z*1.4,length*.25)
            w=h=480
        if view in ('eye','far'):
            cam.data.type='PERSP'
            cam.data.sensor_fit="VERTICAL"
            cam.data.angle_y=math.radians(60)
            w,h=960,540
            if view=='eye':
                if name in ('axe','bat','hammer','sledgehammer','crowbar'):
                    t=math.radians(55)
                    direction=Vector((0,cos(t),sin(t)))
                    elevation=min(.3,.48*length)
                    aim=Vector((.15,-elevation*sin(t),elevation*cos(t)))
                else:
                    aim=Vector((.025,0,dict(shotgun=.092,smg=.149,revolver=.106,rifle=.144)[name]))
                    direction=Vector((0,1,0))
                cam.location=aim+.4*direction
            else:
                direction=Vector((-1,.25,.1)).normalized()
                cam.location=aim+12*direction
        else:
            cam.location=aim+direction.normalized()
            cam.data.ortho_scale=width
        cam.rotation_euler=(-direction).to_track_quat('-Z','Y').to_euler()
        scene.render.resolution_x=w
        scene.render.resolution_y=h
        scene.render.filepath=str(home/'renders'/(name+'-'+view+'.png'))
        bpy.ops.render.render(write_still=True)
        print(name,view,flush=True)
    bpy.data.objects.remove(ref,do_unlink=True)
if 'render' in args:studio()
run()
