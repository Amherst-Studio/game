"""Blender 5.2 -b --factory-startup -t 3 -P cloth.py -- WORK
Copy Rooms19/weave.png to WORK first. Coordinates below start at the hem.
"""
import bpy, numpy as np, sys, pathlib, zlib, struct
root=pathlib.Path(sys.argv[-1]).resolve()
out=root/'out'
out.mkdir(exist_ok=True)
img=bpy.data.images.load(str(root/'weave.png'))
img.colorspace_settings.name='Non-Color'
weave=np.array(img.pixels[:],dtype='f').reshape(img.size[1],img.size[0],4)[:,:,0]
weave=(weave-weave.mean())/weave.std()
rng=np.random.default_rng(2312)
def noise(n):
    # Periodic smooth value noise in the warp and weft.
    grid=rng.normal(size=(n,n)).astype('f')
    t=np.arange(2048,dtype='f')*(n/2048)
    i=t.astype(int)
    f=t-i
    f=(f*f*(3-2*f)).astype('f')
    def scale(a):return (a[:,i]*(1-f)+a[:,(i+1)%n]*f).T
    return scale(scale(grid))
def png(name,a):
    def chunk(t,data):
        return struct.pack('>I',len(data))+t+data+struct.pack('>I',zlib.crc32(t+data))
    raw=b''.join(b'\0'+row.tobytes() for row in a[::-1])
    (out/('Cloth_'+name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',2048,2048,8,6 if a.shape[2]==4 else 2,0,0,0))+chunk(b'IDAT',zlib.compress(raw,7))+chunk(b'IEND',b''))
y,x=np.indices((2048,2048),dtype='f')
thread=weave[y.astype(int)%len(weave),x.astype(int)%weave.shape[1]]
coarse=noise(14)
mid=noise(64)
grain=noise(420)
fine=rng.standard_normal(x.shape,dtype='f')
base=np.empty((2048,2048,3),'f')
mask=np.empty((2048,2048,4),'f')
height=np.zeros_like(x)
for index,(color,smooth) in enumerate([((203,147,43),153),((207,202,184),43),((124,78,48),51)]):
    region=slice(index*680,(index+1)*680)
    oil=index==0
    u=x-index*680-340
    fold=np.sin(u*.105+mid*.35+coarse*.5+y*.012)
    crease=np.exp(-4*(fold+.64)**2)*np.maximum(0,coarse+.15)
    dirt=np.maximum(0,grain*.4+mid*.45+coarse*.55+fine*.3-.48)
    wear=np.exp(-abs(y-18)/48)*(dirt*21+8)
    value=coarse*3+mid*2+grain*1.7+fine*1.5+thread*(1.6 if oil else 7)-crease*6-wear
    h=thread*(.033 if oil else .115)+grain*.05+fine*.022-crease*.72+mid*.23
    # Double turned hem and topstitching. Reserve the upper strip for pocket flaps.
    for d,run in [(y-23,u),(y-30,u),(y-753,u),(y-761,u),(y-852,u),(y-858,u)]:
        line=np.exp(-d*d*.64)
        stitch=line*(np.mod(run,4)<3)
        h+=stitch*.46-line*.2
        value+=stitch*24-line*35
    if oil:
        for d in (abs(u)-14,abs(u)-10):
            line=np.exp(-d*d*.55)*(y<690)
            h+=line*(.5*(y%4<3)-.35)
            value+=line*(19*(y%4<3)-37)
        edge=np.exp(-((u-17)/2.5)**2)*(y<690)
        value-=edge*62
        h-=edge*1.45
    base[:,region]=color+value[:,region,None]
    mask[:,region,0]=0
    mask[:,region,1]=np.clip(247-dirt[:,region]*11-crease[:,region]*12,125,255)
    mask[:,region,2]=0
    mask[:,region,3]=(smooth+grain*6+mid*7+fine*3-wear*.55)[:,region]
    height[:,region]=h[:,region]
# Aged gunmetal snaps, keep the center dark and polish the rolled rim.
r=np.hypot(x-64,y-1024)
q=r<54
shine=np.exp(-((r-29)/5)**2)
base[q]=np.array([72,66,53])+((shine*94+grain*6+fine*4)[q,None])
mask[q]=[211,245,0,173]
height[q]=(shine*3+fine*.04)[q]
# Denim. Warp twill, abrasion at the knee, double rows of ocher topstitch.
u=x-340
v=y-1592
q=(v>=-8)&(x<680)
weft=np.sin((x+y*.5)*2.094)
worn=np.exp(-((v-173)/54)**2-(u/70)**2)
value=thread*5+coarse*4+mid*3+fine*4+grain*3+weft*6+worn*16
base[q]=[53,78,99]+value[q,None]
height[q]=(thread*.096+weft*.12+grain*.03)[q]
mask[q]=[0,238,0,58]
for d,run in [(v-12,u),(v-17,u),(v-294,u),(v-299,u),(abs(u)-83,v),(abs(u)-88,v)]:
    fade=np.exp(-.13*d*d)
    stitch=np.exp(-d*d*1.7)*(run%4<3)
    base[q]+=fade[q,None]*12+stitch[q,None]*[108,52,2]
    height[q]+=(stitch*.69-fade*.6)[q]
r=np.hypot(x-615,y-1970)
q=r<52
shine=np.exp(-((r-31)/4)**2)
base[q]=[162,114,54]+(shine*49+grain*11+fine*3)[q,None]
mask[q]=[217,244,0,156]
height[q]=(shine*4+fine*.04)[q]
# Eight swatches above the canvas patterns, each 340 x 448, with gutters.
for idx,(color,gloss) in enumerate([((125,154,156),24),((40,39,44),52),((35,49,79),81),((111,92,71),36),
                                   ((99,58,49),27),((43,51,61),66),((192,147,66),115),((209,193,53),56)]):
    sx=680+idx%4*340
    sy=1144+idx//4*448
    at=np.s_[sy:sy+448,sx:sx+340]
    u=x[at]-sx
    v=y[at]-sy
    noise1=thread[at]
    pile=grain[at]
    fuzz=fine[at]
    grainy=coarse[at]*2.6+mid[at]*2+pile*2+fuzz*1.7
    value=grainy+noise1*3.3
    h=noise1*.068+fuzz*.03+pile*.085
    if idx==0:
        value+=fuzz*8+pile*5
        h+=fuzz*.18+pile*.13
    if idx==3:
        chevron=np.sin((np.abs(u%26-13)+v)*1.56)
        value+=chevron*12+np.sin(u*.19)*4+np.cos(v*.19)*4
        h+=chevron*.14
    if idx==4:
        rib=np.cos(u*1.16+np.sin(v*.89)*.64)
        value+=rib*9+noise1*4
        h+=rib*.29
    if idx==5:
        value+=np.cos(u*.56)**16*8
    base[at]=color+value[:,:,None]
    height[at]=h
    mask[at]=[0,246,0,gloss]
    if idx==2:
        xx=(u+(v//72%2)*32)%64-32
        yy=v%72-36
        a=(np.arctan2(xx,yy)+np.pi/5)%(np.pi*.4)-np.pi/5
        star=np.hypot(xx,yy)*(np.cos(a)+2.23*np.abs(np.sin(a)))<16
        base[at][star]=[207,167,86]+value[star,None]
        height[at][star]+=.45
        mask[at][star]=[128,252,0,156]
    if idx==6:
        mask[at][:,:,0]=82
    if idx==7:
        band=((v>72)&(v<111))|((v>154)&(v<193))
        base[at][band]=[195,198,190]+value[band,None]*.53
        mask[at][band]=[83,249,0,186]
    # Reverse and edge tapes along the selvage.
    base[at][:,:20]*=.65
    height[at][:,14:16]+=.55
# A red wool inset in the brown canvas waste, between pocket and strap UVs.
at=np.s_[812:1118,1376:1594]
base[at]=[158,44,43]+(thread*4+fine*2+grain*1.7+coarse*3)[at][:,:,None]
height[at]=(thread*.075+fine*.034+grain*.05)[at]
mask[at]=[0,243,0,49]
dy,dx=np.gradient(height)
normal=np.stack((-dx,-dy,np.ones_like(x)),axis=2)
normal/=np.linalg.norm(normal,axis=2,keepdims=True)
png('Base',np.clip(base,30,230).astype('B'))
png('Mask',np.clip(mask,0,255).astype('B'))
png('Normal',np.clip(127.5+127.5*normal,0,255).astype('B'))