"""Blender -b --factory-startup -t 3 -P circuit.py -- WORK, after print.ps1."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from maps import N,work,base,normal,mask,noise,paint,gray,read,png,patch,rng,np
banner=read('banner')
signs=read('signs')
base[:]=[73,69,62];mask[:]=[0,239,0,63];normal[:]=[128,128,254]
for i in range(2):
    x,y,w,h,rect,fine,cloud,photo=patch(0,384*i,2048,384,'weave')
    d=np.round((cloud*2+photo*1.7+noise(18,120)*2)/2)*2
    paint(banner[:,i*w:(i+1)*w]+gray(d),cloud*.067+photo*.018,79)
for i in range(4):
    x,y,w,h,rect,fine,cloud,photo=patch(0,768+192*i,1024,192,'grain')
    d=photo*5+cloud*6+noise(34,2)*5
    worn=np.clip((noise(14,2)+cloud*.16-1.81)*2,0,1)
    if i:worn=np.maximum(worn,np.clip(.84-np.minimum(y,h-1-y)*.05+fine*.14,0,1))
    paint(signs[(3-i)*192:(4-i)*192]*gray(1-worn)+gray(worn)*[137,103,66]+gray(d),d*.026,47)
x,y,w,h,rect,fine,cloud,photo=patch(0,1536,1024,256,'grain')
d=photo*11+cloud*9+noise(41,2)*6
paint([124,92,62]+gray(d),d*.027,46)
x,y,w,h,rect,fine,cloud,photo=patch(0,1792,1024,256,'concrete')
d=cloud*12+photo*12+fine*5
paint([130,124,114]+gray(d),d*.017,39)
x,y,w,h,rect,fine,cloud,photo=patch(1024,768,512,512,'concrete')
d=photo*4+cloud*5+fine*3
paint([173,174,171]+gray(d),d*.009,142+cloud*11,196)
x,y,w,h,rect,fine,cloud,photo=patch(1536,768,512,512,'weave')
d=photo*2+cloud*3+fine*2
paint([42,43,45]+gray(d),d*.007,79,45)
# Alpha-clipped truss strip at distance.
x,y,w,h,rect,fine,cloud,photo=patch(1024,1280,128,768,'concrete')
d=cloud*6+fine*3
paint([167,171,170]+gray(d),d*.012,132,164)
alpha=np.full((N,N),255,np.uint8)
offset=abs((y/93)%2-1)*87+21
alpha[rect]=np.where((abs(x-offset)<7)|((x<29)|(x>99)),255,0)
x,y,w,h,rect,fine,cloud,photo=patch(1152,1280,896,192,'weave')
d=cloud*3+photo*2
paint(np.where(gray(((x+y*.46)//121)%2)>0,[180,56,45],[218,213,197])+gray(d),d*.013,92)
# Nine palette samples are shared by the manager's desk, car numbers and flag.
for i,rgb in enumerate([[222,222,214],[36,36,37],[184,54,42],[223,185,47],[192,161,86],[112,82,52],[34,84,58],[32,66,128],[120,122,126]]):
    base[1472:1536,1152+i*96:1248+i*96]=rgb
alpha[1536:,1024:]=read('letters')[:,:,0]
base[1536:,1024:]=[222,220,208]
x,y,w,h,rect,fine,cloud,photo=patch(1536,768,256,256,'weave')
paint([41,42,41]+gray(cloud*2+photo*2),photo*.008,57)
x,y,w,h,rect,fine,cloud,photo=patch(1792,768,256,256,'weave')
stripe=np.where((abs(x-66)<9)|(abs(x-194)<9),1,0)
paint([210,206,193]+gray(stripe)*[-56,-159,-150]+gray(photo*2),photo*.002,177)
x,y,w,h,rect,fine,cloud,photo=patch(1536,1024,512,256,'grain')
d=cloud*7+noise(2,47)*12+photo*7+noise(3,15)*7
film=np.clip(noise(2,46)+noise(3,15)*.5,0,2)
d+=film*10

for i in range(4800):
    angle=rng.uniform(-1.38,1.38)
    k=np.arange(rng.integers(3,41))
    yy=np.int32(rng.integers(h)+k*np.sin(angle))%h
    xx=np.int32(rng.integers(w)+k*np.cos(angle))%w
    d[yy,xx]+=rng.uniform(-48,58)
d[69:73]-=93;d[183:187]-=93
paint([164,136,83]+gray(d),d*.011,113+film*36)
x,y,w,h,rect,fine,cloud,photo=patch(1792,1280,256,192,'weave')
d=np.minimum(1,(y/181)**3)
paint([34,42,51]+gray(d)*[43,61,72]+gray(photo*2),photo*.002,217,123)
# Keep distant mipmaps stable and the second atlas compact.
for key,a in [('Base',np.dstack((base,alpha))),('Mask',mask),('Normal',normal)]:
    a[:,:,:3]=a[:,:,:3]//4*4
    if key=='Mask':a[:,:,3]=a[:,:,3]//8*8
    png('Circuit_'+key,a)

import math
from math import cos,sin,pi,tau
from mathutils import Vector as V,Euler
from model import tiles,disk,loft,beam,tube,points,face,export,uniform
tiles.update({'left':(-9,0,2066,384),'right':(-9,384,2066,384),'paddock':(0,768,1024,192),
              'red':(0,960,1024,192),'black':(0,1152,1024,192),'blue':(0,1344,1024,192),
              'oak':(0,1536,1024,256),'end':(0,1536,1024,256),'stone':(0,1792,1024,256),
              'alloy':(1024,768,512,512),'dark':(1536,768,256,256),'web':(1024,1280,128,768),
              'tape':(1152,1280,640,192)})
tiles.update({'shell':(1792,768,256,256),'blacktrim':(1248,1472,96,64),'glass':(1792,1280,256,192),
              'suit':(1536,768,256,256),'wrap':(1536,1024,512,256)})
post=math.hypot(9.04,7.89)/2

def hollow(p,q,r,key='alloy',n=20):
    a,b=V(p),V(q)
    rot=(b-a).to_track_quat('Z','Y')
    n=8 if far else n
    loft([[v+rot@V((x*r,y*r,0)) for x,y in disk(n)] for v in (a,b)],key,None,[],[i/n for i in range(n+1)],smooth=True)

def arch():
    for s in [-1,1]:
        x=post*s
        beam((x,0,.139),(.866,.792,.278),'stone')
        beam((x,0,.297),(.544,.543,.044),'alloy')
        if not far:
            for a in [-1,1]:
                for b in [-1,1]:
                    hollow((x+a*.122,b*.122,.308),(x+a*.122,b*.122,4.802),.027)
                    tube((x+a*.213,b*.213,.319),(x+a*.213,b*.213,.366),.028,'dark',6)
        ring=[(x-.122,-.122),(x+.122,-.122),(x+.122,.122),(x-.122,.122)]
        for j,(u,v) in enumerate(ring):
            w,h=ring[(j+1)%4]
            if far:
                face(points([(u,v,.31),(w,h,.31),(w,h,4.8),(u,v,4.8)]),'web',[(0,0),(1,0),(1,1),(0,1)])
            else:
                for k in range(10):
                    a,b=((u,v),(w,h)) if k%2==0 else ((w,h),(u,v))
                    hollow((*a,.316+k*.448),(*b,.316+(k+1)*.448),.016,'alloy',12)
        for z in [.326,3.668,4.781]:
            beam((x,0,z),(.319,.321,.041),'alloy',simple=far)
    for z in [3.73,4.768]:
        for y in [-.114,.114]:hollow((-post,y,z),(post,y,z),.027)
    # Independently printed faces at both approaches, crease at the center splice.
    for side in [-1,1]:
        for i,key in enumerate(['left','right']):
            a=(i-1)*(post-.146);b=i*(post-.146)
            def pt(x,z):return (-side*x,side*(.153+.019*abs(x)/post),z)
            face(points([pt(a,3.7),pt(b,3.7),pt(b,4.8),pt(a,4.8)]),key,[(0,0),(1,0),(1,1),(0,1)])
    for i in range(-2,3):
        x=i*.55
        beam((x,.019,3.687),(.081,.114,.213),'dark',simple=True)
        # Lens points toward +Y, on the grid approach.
        hollow((x,-.071,3.45),(x,.099,3.45),.184,'dark')
        if not far:
            tube((x,-.079,3.45),(x,-.071,3.45),.184,'dark',20)
            ids=[]
            for k in range(13):
                a=pi*k/12
                ids.append(points([(x+.185*cos(a),y,3.45+.185*sin(a)) for y in [.081,.14+.116*sin(a)]]))
            for a,b in zip(ids,ids[1:]):
                face([a[0],a[1],b[1],b[0]],'dark',[(0,0),(1,0),(1,1),(0,1)])

def lens():
    n=8 if far else 24
    xy=disk(n)
    rings=[[(r*x,y,-r*z) for x,z in xy] for y,r in ([(.049,.169),(.064,.148)] if far else [(.049,.169),(.06,.159),(.073,.123),(.084,.055)])]
    loft(rings,'alloy','alloy',[(.5+.43*x,.5+.43*z) for x,z in xy],[i/n for i in range(n+1)],smooth=True)

def sign(road):
    for s in [-1,1]:
        beam(((1.25 if road else .9)*s,0,.935),(2.214 if road else 1.976,.11,.114),'oak',(0,pi/2,0))
    for i,key in enumerate(['blue','black','red'] if road else ['paddock']):
        width=2.9-.04*i if road else 2.1
        z=1.22+.43*i if road else 1.75
        height=.417 if road else .6
        mid=V(((i-1)*.03 if road else 0,.091,z))
        tilt=math.radians((i-1)*.7) if road else 0
        beam(mid,(width,.064,height),'oak',(0,tilt,0))
        rot=Euler((0,tilt,0)).to_matrix()
        for s in [-1,1]:
            face(points([mid+rot@V((-s*x*width*.498,s*.0329,h*height*.492)) for x,h in
                  [(-1,-1),(1,-1),(1,1),(-1,1)]]),key,[(0,0),(1,0),(1,1),(0,1)])
            if not far:
                for x in [-1,1]:
                    a=mid+rot@V((x*(width*.5-.069),s*.032,z*0))
                    tube(a,a+V((0,s*.009,0)),.016,'alloy',8)

def results():
    for s in [-1,1]:
        beam((s*1.71,0,1.88),(4.02,.145,.146),'oak',(0,pi/2,0))
        beam((s*1.856,0,2.59),(2.47,.178,.097),'oak',(0,pi/2,0))
        beam((0,0,2.59+1.19*s),(3.81,.178,.103),'oak')
        beam((0,.164*s,3.907),(4.09,.358,.056),'alloy',(-s*.362,0,0))
        if not far:
            for x in [-1.71,1.71]:
                for z in [1.399,3.781]:tube((x,s*.081,z),(x,s*.103,z),.022,'alloy',8)
    beam((0,0,2.59),(3.65,.134,2.31),'dark')

def helmet():
    n=8 if far else 24
    xy=disk(n)
    prof=[(-.113,.81),(-.029,1),(.081,.84),(.139,.36)] if far else [
        (-.121,.778),(-.107,.846),(-.068,.945),(.003,1),(.061,.947),(.1,.774),(.135,.454),(.147,.176)]
    rings=[[(.14*x*r,.152*y*r-min(0,y)*min(0,z)*.38,z) for x,y in xy] for z,r in prof]
    loft(rings,'shell','shell',[(.5+.46*x,.5+.46*y) for x,y in xy],[i/n for i in range(n+1)],smooth=True)
    # Curved visor with an overhanging brow and side pivots.
    for key,z0,z1,r in [('glass',-.034,.054,1.053),('blacktrim',.054,.068,1.063)]:
        row=[]
        k=5 if far else 16
        for j in range(k+1):
            a=2.81*(j/k-.5)
            row.append(points([(.14*r*sin(a),-.167*r*cos(a),z*(1-.41*(j/k-.5)**2*4)) for z in [z0,z1]]))
        for a,b in zip(row,row[1:]):
            face([a[0],b[0],b[1],a[1]],key,[(0,0),(1,0),(1,1),(0,1)],True)
    if not far:
        for s in [-1,1]:
            tube((s*.128,-.029,.016),(s*.151,-.029,.016),.022,'blacktrim',20)
            for k in range(3):
                beam((s*(.021+.021*k),-.165+.007*k,-.068),(.012,.008,.029),'blacktrim',(0,.34*s,.31*s),simple=True)
    # Preserve the driver's shoulder silhouette and seat anchor.
    m=8 if far else 16
    uv=disk(m)
    prof=[(-.458,.73),(-.284,1),(-.125,.35)] if far else [(-.463,.71),(-.324,1),(-.213,.96),(-.146,.783),(-.096,.337)]
    loft([[(.234*x*r,.04+.137*y*r,z-.043*abs(x)*r) for x,y in uv] for z,r in prof],'suit','suit',
         [(.5+.47*x,.5+.47*y) for x,y in uv],[i/m for i in range(m+1)],smooth=True)

def wrapped():
    # One unit of the merged row. The field generator repeats this cross section along the course.
    n=8 if far else 20
    xy=[(math.copysign(abs(x)**.34,x),math.copysign(abs(y)**.34,y)) for x,y in disk(n)]
    rows=[]
    levels=[-.6,.6] if far else [-.6,-.567,-.338,-.32,-.302,.02,.302,.32,.338,.567,.6]
    for z in levels:
        s=.954 if abs(z)==.32 else (.946 if not far and abs(z)==.6 else 1)
        rows.append([(.3*x*s+uniform(-.009,.009),.3*y*s+uniform(-.009,.009),z+uniform(-.007,.007)) for x,y in xy])
    loft(rows,'wrap','wrap',[(.5+.46*x,.5+.46*y) for x,y in xy],[i/n for i in range(n+1)],[(z+.6)/1.2 for z in levels])

def course_tape():
    beam((0,0,.407),(1.1,.06,.06),'oak',(0,pi/2,0))
    prev=None
    beam((0,3,.407),(1.1,.06,.06),'oak',(0,pi/2,0))
    for i in range(9):
        t=i/8
        h=.85-.52*t*(1-t)
        pair=points([(.035,3*t,h+d) for d in [-.05,.05]])
        if prev:
            face([prev[0],pair[0],pair[1],prev[1]],'tape',[(t-.125,0),(t,0),(t,1),(t-.125,1)])
        prev=pair

parts={'BayArch':{'Lens':lens}}
for name,make in [('Results',results),('Helmet',helmet),('Wrapped',wrapped),('Tape',course_tape),('BayArch',arch),('Entrance',lambda:sign(True)),('Paddock',lambda:sign(False))]:
    export(name,make,parts.get(name))
