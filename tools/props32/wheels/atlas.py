"""blender -b --factory-startup -t 3 -P atlas.py -- Rooms19 output"""
import sys, bpy, numpy as np
from pathlib import Path
source, out = map(Path, sys.argv[-2:])
rng=np.random.default_rng(329)
W,H=2048,256
y,x=np.mgrid[:H,:W]
def sample(name):
    img=bpy.data.images.load(str(source/(name+'.png')))
    w,h=img.size
    a=np.empty(w*h*4,np.float32)
    img.pixels.foreach_get(a)
    a=a.reshape(h,w,4)[:,:,:3].mean(2)
    if name=='grain' and np.diff(a,axis=1).std()>np.diff(a,axis=0).std(): a=a.T
    return (a-a.mean())/max(.001,a.std())
grain,tin,cloth=map(sample,['grain','tin','weave'])
maps=[[],[],[]]
# ash, walnut, oxide blue, worn steel, polished edge, grip, enamel, brass
for i,(rgb,metal,gloss) in enumerate([
 ((188,136,78),0,101),((118,61,34),0,124),((60,72,83),210,153),
 ((110,114,115),207,120),((184,182,174),240,173),((47,44,41),0,57),
 ((155,50,36),32,100),((200,148,75),212,158)]):
    base=grain if i<2 else cloth if i==5 else tin
    a,b=base.shape
    def noise(s):
        return rng.normal(size=(H//s+1,W//s+1))[y//s,x//s]
    fine=noise(1)
    warp=7*np.sin(x*.009+y*.022)+3*np.sin(x*.026)+14*np.sin(.003*x+y*.02)
    if i<2:
        v=base[((y+warp)*1.4).astype(int)%a,(x//2)%b]
        v=12*v+6*np.sin(.65*(y+warp))+fine*4
    elif i==5:
        v=5*base[y%a,x%b]+4*fine+4*np.sin(1.7*(x+y))*np.sin(1.7*(x-y))
    else:
        v=base[y%a,x%b]*6+fine*3+3*np.sin(y*.12+x*.03)
        for _ in range(1100):
            j,k=rng.integers([H,W])
            l=rng.integers(2,55)
            z=np.arange(l)
            v[(j+z*rng.uniform(-.5,.5)).astype(int)%H,(k+z)%W]+=rng.uniform(-24,51)*np.sin(z*np.pi/l)
    v+=np.sin(x*.029+np.sin(y*.13))*3
    col=rgb+v[:,:,None]
    if i==6: col[v>18]=[132,122,100]
    dy,dx=np.gradient(v*(.009 if i==5 else .004))
    n=np.dstack((-dx,-dy,np.ones_like(v)))
    n=n/np.linalg.norm(n,axis=2)[:,:,None]
    mask=np.stack([metal+0*v,244+v*.55,0*v,gloss+v*1.3],2)
    if i==2:
        col[:,1930:]=[33,55,67]
        mask[:,1930:]=[167,242,0,235]
        n[:,1930:]=[0,0,1]
    for target,data in zip(maps,[np.clip(col,30,230),127.5*(n+1),mask]):
        target.append(data)
for key,rows in zip(['Base','Normal','Mask'],maps):
    data=np.clip(np.vstack(rows)/255,0,1)
    if key!='Mask':data=np.dstack((data,np.ones((W,W))))
    img=bpy.data.images.new(key,width=W,height=W,alpha=key=='Mask')
    img.colorspace_settings.name='Non-Color'
    img.alpha_mode='CHANNEL_PACKED'
    img.pixels.foreach_set(data.astype(np.float32).ravel())
    img.filepath_raw=str(out/('Found_'+key+'.png'))
    img.file_format='PNG'
    img.save()
