"""Blender -b --factory-startup -t 3 -P atlas.py -- WORK
WORK/input contains Bark.png and Rooms19/{grain,concrete,weave}.png.
Coordinates below run from the lower left, as in the mesh UVs.
"""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from maps import N,work,base,normal,mask,noise,paint,gray,read,png,patch,rng,np
x,y,w,h,rect,fine,cloud,photo=patch(0,0,1024,640,'Bark')
furrow=noise(6,50)+noise(3,18)*.55+.3*noise(2,8)
d=photo*14+cloud*6+furrow*10
lichen=np.clip((noise(24)+photo*.25-1.45)*2,0,1)
paint([88,72,58]+gray(d)+gray(lichen)*[23,39,29],d*.051,36+d*.35,ao=232+d*.6)

x,y,w,h,rect,fine,cloud,photo=patch(1024,0,512,512,'grain')
xx=x-265; yy=y-239
r=np.hypot(xx,yy)
angle=np.arctan2(yy,xx)
rad=r*(1+.028*np.sin(angle*5)+.018*np.cos(angle*3))+cloud*1.15
ring=(rad*.81+2*np.sin(rad*.061))%(2*np.pi)
late=np.exp(-((ring-1)*2)**2)
cuts=np.zeros_like(r)
for i in range(29):
    a=rng.uniform(-np.pi,np.pi)
    dist=abs(np.sin(angle-a)*r+noise(16)*1.4)
    cuts+=np.clip(2-dist,0,1)*(np.cos(angle-a)*r>rng.uniform(48,225))
for i in range(42):
    a=rng.normal(1,.44)
    u=x-rng.normal(256,51); v=y-rng.normal(256,45)
    cuts+=np.maximum(0,1-abs(u*np.sin(a)-v*np.cos(a))/rng.uniform(1,5)-abs(u*np.cos(a)+v*np.sin(a))/rng.uniform(30,120))
d=cloud*6+fine*6-25*late+photo*3-82*np.minimum(cuts,1)+np.clip((rad-173)*.85,0,29)
paint([165,126,86]+gray(d),d*.025,49,ao=246-48*cuts)

x,y,w,h,rect,fine,cloud,photo=patch(1536,0,512,512,'concrete')
rust=np.clip((cloud+.4*photo-.38)*1.7,0,1)
d=photo*11+cloud*7+fine*5
paint([76,75,72]+gray(d)+gray(rust)*[30,-12,-31],d*.023+rust*.4,116-68*rust,190-172*rust)

for j,color in enumerate(([83,64,48],[172,133,91],[119,93,68])):
    x,y,w,h,rect,fine,cloud,photo=patch(0,640+j*256,1024,256,'grain')
    line=y+4*noise(92,64)+2*noise(128,12)
    for a,b in [(251,82),(802,191)]:
        radius=np.hypot((x-a)*.4,y-b)
        line+=(y-b)*np.exp(-radius/27)*1.3
    row=np.clip(line.astype(int),0,h-1)
    crack=np.clip(noise(115,2)[row,x]-1.1,0,1)
    d=photo[row,x]*9+noise(33,2)*6+cloud*8+fine*5-37*crack
    paint(color+gray(d),d*.026,40+cloud*5,ao=239-36*crack)
x,y,w,h,rect,fine,cloud,photo=patch(1024,512,1024,640,'weave')
grain=(x%2+y%2-1)*3+photo*4
d=grain+cloud*5+noise(4,70)*2
paint([108,118,122]+gray(d),grain*.023+cloud*.3,88+cloud*6)

x,y,w,h,rect,fine,cloud,photo=patch(1024,1152,1024,896,'concrete')
d=cloud*13+photo*12+fine*12+noise(4)*9
paint([135,128,116]+gray(d),d*.022,41,ao=237+d*.43)
x,y,w,h,rect,fine,cloud,photo=patch(0,1408,1024,640,'concrete')
d=photo*9+fine*6+cloud*5
paint([51,48,44]+gray(d),d*.022,50)
x,y,w,h,rect,fine,cloud,photo=patch(512,1408,256,256,'weave')
d=photo*5+fine*3+cloud*10
paint([133,73,41]+gray(d),d*.015,77+cloud*9)
x,y,w,h,rect,fine,cloud,photo=patch(768,1408,128,256,'weave')
d=photo*4+fine*3+cloud*6
paint([215,204,176]+gray(d),d*.017,64)
x,y,w,h,rect,fine,cloud,photo=patch(896,1408,128,256,'grain')
d=photo*4+fine*5+cloud*7
paint([118,45,37]+gray(d),d*.019,63)
x,y,w,h,rect,fine,cloud,photo=patch(512,1664,512,384,'grain')
d=photo*8+fine*8+cloud*7+noise(14,2)*15+noise(3,9)*9
for i in range(3700):
    a=rng.uniform(-1.1,1.1)
    k=np.arange(rng.integers(9,77))
    yy=np.int32(rng.integers(h)+k*np.sin(a))%h
    xx=np.int32(rng.integers(w)+k*np.cos(a))%w
    d[yy,xx]=rng.uniform(-57,51)
paint([174,142,78]+gray(d),d*.019,39,ao=229+d*.35)
x,y,w,h,rect,fine,cloud,photo=patch(0,1728,512,320,'concrete')
d=cloud*5+fine*4+photo*5
chips=np.clip((photo+cloud*.63-2.4)*2,0,1)
scratch=np.clip((noise(4,37)-2.15)*2,0,1)
wear=np.maximum(chips,scratch)
paint([83,89,57]+gray(d)+gray(wear)*[69,38,23],d*.012-wear*.39,89+wear*41,45+wear*142)
x,y,w,h,rect,fine,cloud,photo=patch(0,1920,512,128,'stencil')
letters=np.clip(photo,0,1)*np.clip(1.24+fine*.27+cloud*.13,0,1)
paint([83,89,57]+gray(cloud*5+fine*4)+gray(letters)*[117,101,85],photo*.1+fine*.036,78,33)
for name,a in [('Base',base),('Normal',normal),('Mask',mask)]: png(name,a)
# One cutout for dogwood sprays. Draw individual leaves with a midrib and paired veins.
N=512
from maps import grid
base=np.zeros((N,N,4),np.uint8)
normal=np.zeros((N,N,3),np.uint8)
mask=np.zeros((N,N,4),np.uint8)
x,y=grid(N,N);cloud=noise(15);fine=noise(1)
base[:]=[74,91,41,0];normal[:]=[128,128,254];mask[:]=[0,246,0,45]
def stroke(x0,y0,x1,y1,r):
    dx=x1-x0;dy=y1-y0
    t=np.clip(((x-x0)*dx+(y-y0)*dy)/(dx*dx+dy*dy),0,1)
    base[(x-x0-t*dx)**2+(y-y0-t*dy)**2<r*r]=[98,69,41,255]
def leaf(x0,y0,a,length):
    u=((x-x0)*np.cos(a)+(y-y0)*np.sin(a))/length
    v=(-(x-x0)*np.sin(a)+(y-y0)*np.cos(a))/length
    sel=(u>0)&(u<1)&(abs(v)<.219*np.sin(np.pi*u)+.007*np.sin(u*96))
    k=cloud[sel]*6+fine[sel]*6+u[sel]*17+24*(abs(v[sel])<.011)+9*((u[sel]-abs(v[sel])*.8)%.13<.014)
    base[sel,:3]=np.clip([rng.uniform(42,89),rng.uniform(67,103),32]+gray(k[:,None])[:,0,:],30,220)
    base[sel,3]=255
    normal[sel,1]=128+np.sign(v[sel])*36
for i in range(5):
    u=68+i*91
    v=267+190*np.sin(i*.81)
    stroke(251,10,u,v,3)
    for j in range(1,6):
        f=j/6
        for s in [-1,1]:
            a=np.arctan2(v-10,u-251)+s*rng.uniform(.58,1.29)
            leaf(251+(u-251)*f,10+(v-10)*f,a,rng.uniform(57,98))
for name,a in [('Base',base),('Normal',normal),('Mask',mask)]:png('Leaves_'+name,a)
