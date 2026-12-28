import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from maps import N,work,base,normal,mask,noise,paint,gray,read,png,patch,rng,np
import math
from math import cos,sin,pi,tau
from mathutils import Vector as V,Euler
from model import tiles,disk,loft,beam,tube,points,face,export,uniform

tiles.update(club=(0,896,2048,256),arrow=(0,320,512,320),warning=(512,320,512,320),
             apples=(0,0,1024,320),tape=(1024,0,1024,320),net=(0,1152,1024,256),
             oak=(0,1408,1024,256),bark=(0,1664,1024,384),end=(1024,1152,256,256),
             iron=(1280,1152,768,256),apple=(1024,1408,512,256),pumpkin=(1536,1408,512,256),
             green=(1024,1664,512,384),cream=(1536,1664,512,384))
alpha=np.full((N,N),255,np.uint8)
x,y,w,h,rect,fine,cloud,photo=patch(0,0,2048,1152,'weave')
paint(read('rally')+gray(3*cloud+3*photo+fine*2),.09*photo+.04*fine+.2*cloud,92)
for key,rgb,src,sh,mt in [
 ('net',[208,89,38],'weave',98,0),('oak',[146,118,82],'grain',50,0),
 ('bark',[92,76,58],'Bark',46,0),('end',[156,134,102],'grain',43,0),
 ('iron',[144,145,137],'concrete',143,180),('apple',[159,45,36],'weave',162,0),
 ('pumpkin',[196,95,37],'weave',106,0),('green',[46,79,68],'weave',104,0),
 ('cream',[202,196,178],'weave',93,0)]:
    x,y,w,h,rect,fine,cloud,photo=patch(*tiles[key],src)
    shade=cloud*6+photo*4+fine*2
    relief=photo*.08+cloud*.31+fine*.05
    if key=='net':
        u=(x-9+1.1*cloud)%25.15/25.15-.5
        v=(y-9+.6*cloud)%17/17-.5
        alpha[rect]=255*((u/.425)**6+(v/.382)**6>=1)
    if key in ['bark','oak','end']:
        grain=noise(39,2)
        shade+=grain*8+photo*10
        relief+=grain*.32+photo*.29
        if key=='end':shade+=12*np.sin(np.hypot(x-115,y-100)*.66+cloud)
    if key=='iron':shade+=np.where(np.minimum.reduce([x,y,w-x,h-y])<14,32,0)
    if key in ['apple','pumpkin']:
        shade+=17*np.sin(x*.124+noise(5,80)*.68)+26*np.cos(y*.022)
    paint(rgb+gray(shade),relief,sh,mt)
for key,a in [('Base',base),('Normal',normal),('Mask',mask)]:
    step=4 if key=='Base' else 8
    a[:,:,:3]=a[:,:,:3]//step*step
    if key=='Base':a=np.dstack((np.clip(a,30,230),alpha))
    if key=='Mask':a[:,:,3]=a[:,:,3]//8*8
    png('Rally_'+key,a)

def panel(key,width,z,h,y,side=1,flip=False):
    a=side*width*.5
    st=[(0,0),(1,0),(1,1),(0,1)]
    face(points([(a,y,z),(-a,y,z),(-a,y,z+h),(a,y,z+h)]),key,
         [(1-u,v) if flip else (u,v) for u,v in st])

def post(x,y,z,w=.068):
    if far:
        face(points([(x+w/2,y,-.29),(x-w/2,y,-.29),(x-w/2,y,z),(x+w/2,y,z)]),'oak',[(0,0),(0,1),(1,1),(1,0)])
        return
    a=w*.5;b=a-.005
    xy=[(-a,-b),(-b,-a),(b,-a),(a,-b),(a,b),(b,a),(-b,a),(-a,b)]
    loft([[(x+dx,y+dy,t+dx*.2) for dx,dy in xy] for t in [-.29,z]],'oak','end',[(.5+dx/w,.5+dy/w) for dx,dy in xy])

def boundary(tape=False):
    for x in ([-1.97,1.97] if tape else [-1.97,0,1.97]):post(x,0,1.012 if tape else 1.15)
    count=3 if far else 18
    prev=None
    for i in range(count+1):
        t=i/count
        d=sin(pi*t*(1 if tape else 2))**2
        z=(.932-.15*d) if tape else (1.032-.083*d)
        y=.036+.033*sin(t*4*pi)+.012*sin(t*19)
        pair=points([(2-4*t,y,z-(.079 if tape else .82)),(2-4*t,y+.022*d,z)])
        if prev:face([prev[0],pair[0],pair[1],prev[1]],'tape' if tape else 'net',[(t-1/count,0),(t,0),(t,1),(t-1/count,1)])
        prev=pair

def rails():
    for x in [-1.91,0,1.91]:
        if far:post(x,-.075,.84,.16)
        else:tube((x,-.075,-.33),(x,-.075,.84),.082,'bark',end='end')
    for z in [.35,.682]:
        xy=disk(8 if far else 20)
        loft([[(x,.067+.093*u,z+.09*v) for u,v in xy] for x in [-2,2]],'bark',None if far else 'end',
             [(.5+.46*u,.5+.46*v) for u,v in xy],[i/len(xy) for i in range(len(xy)+1)],smooth=True)

def road(key,w,h,z,flip=False):
    for s in [-1,1]:post(s*w*.34,-.04,z+h*.88,.078)
    beam((0,.013,z+h*.5),(w,.034,h),'iron')
    panel(key,w-.01,z+.005,h-.01,.031,flip=flip)
    if not far:
        for s in [-1,1]:
            for t in [.78]:
                beam((s*w*.34,.034,z+t*h),(.021,.006,.021),'iron',simple=True)

def arch():
    for s in [-1,1]:
        xy=disk(8 if far else 24)
        levels=[(-.32,.175),(4.86,.175)] if far else [(-.32,.173),(.025,.181),(.046,.19),(.22,.19),(.23,.176),
               (.71,.174),(.72,.17),(.738,.174),(1.95,.174),(1.96,.169),(1.98,.174),(3.47,.175),(4.76,.178),(4.84,.135),(4.86,.085)]
        loft([[(s*4+x*r,y*r,z) for x,y in xy] for z,r in levels],'cream','green',[(.5+.495*x,.5+.495*y) for x,y in xy],
              [i/len(xy) for i in range(len(xy)+1)],smooth=True)
        if not far:
            for z in [.45,1.52,2.59,3.66]:
                loft([[(s*4+x*.176,y*.176,h) for x,y in xy] for h in [z,z+.38]],'green',None,[],[i/24 for i in range(25)],smooth=True)
        if not far:
            # Sewn corner gussets and reinforced foot collars.
            for y in [-.106,.106]:
                face(points([(s*3.88,y,3.14),(s*3.88,y,3.63),(s*3.33,y,3.63)]),'green',[(0,0),(0,1),(1,1)])
            for z in [.035,.185,3.5]:
                loft([[(s*4+x*.192,y*.192,h) for x,y in xy] for h in [z,z+.033]],'green',None,[],[i/24 for i in range(25)],smooth=True)
    beam((0,0,4.194),(7.8,.195,1.29),'green')
    for s in [1,-1]:
        panel('club',7.68,4.157,.659,s*.1,s)
        panel('title',2.15,3.59,.545,s*.101,s)
        if not far:
            for x in [-3.8,3.8]:
                for z in [3.664,4.543]:
                    beam((x,s*.103,z),(.26,.009,.067),'cream',simple=True)

def fruit(x,y,r,pump):
    key='pumpkin' if pump else 'apple'
    n=5 if far else (20 if pump else 10)
    xy=disk(n)
    stages=[(0,.54),(.83,1),(1.54,.38)] if far else ([(0,.53),(.31,.89),(.88,1),(1.45,.82),(1.59,.48),(1.41,.12)] if pump else [(0,.42),(.54,.88),(1.25,1),(1.78,.62),(1.58,.12)])
    rings=[]
    lean=uniform(-.18,.19)
    stretch=uniform(.91,1.08)
    for z,k in stages:
        rings.append([(x+lean*z*r+r*k*u*(.89 if pump and i%2 else 1),y+r*k*v*(.89 if pump and i%2 else 1),.88+r*z*stretch) for i,(u,v) in enumerate(xy)])
    loft(rings,key,key,[(.5+.47*u,.5+.47*v) for u,v in xy],[i/n for i in range(n+1)],smooth=True)
    if not far:
        beam((x+r*(lean*1.55+.065),y,.88+r*stretch*1.71),(.15*r,.14*r,.49*r),'bark',(0,lean+.29,.12),simple=True)

def stand():
    for s in [-1,1]:
        for y in [-.37,.37]:beam((s*.82,y,.264),(1.116,.076,.076),'oak',(0,pi/2,0))
        if not far:
            beam((s*.82,0,.7),(.92,.067,.14),'oak',(0,0,pi/2))
            beam((s*.636,.367,.518),(.522,.049,.075),'oak',(0,s*.778,0))
            beam((0,s*.36,.74),(1.59,.034,.151),'oak')
        beam((s*.915,-.448,1.395),(1.06,.069,.066),'oak',(0,pi/2,0))
    if far:beam((0,0,.85),(1.9,.96,.06),'oak')
    else:
        for i in range(5):beam((0,(i-2)*.193,.85),(1.9,.186,.06),'oak',wear=.003)
    beam((0,-.393,1.75),(1.9,.045,.3),'oak')
    panel('apples',1.89,1.605,.29,-.369)
    for i in range(3):fruit(-.56+.55*i,-.165,[.16,.19,.147][i],True)
    if not far:
        for i in range(5):fruit(.73-.22*i,.245+uniform(-.115,.104),uniform(.054,.078),False)

export('RallyFence',boundary)
export('RallyTape',lambda:boundary(True))
export('RallyBarrier',rails)
export('RallyTable',stand)
export('RallyRight',lambda:road('arrow',1.5,.8,.55))
export('RallyLeft',lambda:road('arrow',1.5,.8,.55,True))
export('RallyWarning',lambda:road('warning',1.2,.75,1))
for i in range(8):
    tiles['distance']=(1024+i%4*256,480-i//4*160,256,160)
    export('Distance'+str(250*(i+1)),lambda:road('distance',1.1,.55,1))
for i,title in enumerate(['START','FINISH','SPLIT1','SPLIT2']):
    tiles['title']=(i*512,640,512,256)
    export('Rally'+title,arch)
