"""Blender -b --factory-startup -t 3 -P atlas.py -- WORK
WORK/input contains Bark.png and Rooms19/{grain,concrete,weave}.png.
Coordinates below run from the lower left, as in the mesh UVs.
"""
import bpy, sys, struct, zlib
import numpy as np
from pathlib import Path
work=Path(sys.argv[-1]).resolve()
rng=np.random.default_rng(3207)
N=2048
base=np.zeros((N,N,3),np.uint8)
mask=np.zeros((N,N,4),np.uint8)
normal=np.zeros_like(base)
def png(name,a):
    def u(n): return struct.pack('>I',n)
    def chunk(k,b): return u(len(b))+k+b+u(zlib.crc32(k+b))
    raw=b''.join(b'\0'+row.tobytes() for row in a[::-1])
    (work/'out'/(('' if name.startswith(('Leaves_','Circuit_','Rally_','Finds_')) else 'Timber_')+name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+
        chunk(b'IHDR',u(a.shape[1])+u(a.shape[0])+bytes([8,6 if a.shape[2]==4 else 2,0,0,0]))+
        chunk(b'IDAT',zlib.compress(raw,6))+chunk(b'IEND',b''))

def noise(dx,dy=None):
    dy=dy or dx
    a=rng.normal(size=(h//dy+2,w//dx+2))
    i,j=x//dx,y//dy
    u,v=x%dx/dx,y%dy/dy
    return (a[j,i]*(1-u)+a[j,i+1]*u)*(1-v)+(a[j+1,i]*(1-u)+a[j+1,i+1]*u)*v

def grid(W,H):
    global x,y,w,h
    w,h=W,H
    y,x=np.mgrid[:h,:w]
    return x,y

def patch(X,Y,W,H,src):
    global rect,fine,cloud,photo
    grid(W,H)
    rect=np.s_[Y:Y+h,X:X+w]
    im=bpy.data.images.load(str(work/'input'/(src+'.png')))
    im.colorspace_settings.name='Non-Color'
    im.scale(w,h)
    a=np.empty(w*h*4,np.float32)
    im.pixels.foreach_get(a)
    a=a.reshape(h,w,4)[:,:,:3].mean(axis=2)
    photo=(a-a.mean())/max(.001,a.std())
    fine=noise(1)
    cloud=noise(61)+.6*noise(17)+.35*noise(5)
    bpy.data.images.remove(im)
    return x,y,w,h,rect,fine,cloud,photo

def paint(rgb,height,smooth,metal=0,ao=245):
    base[rect]=np.clip(rgb,30,230)
    mask[rect]=np.clip(np.stack(np.broadcast_arrays(metal,ao,0,smooth+fine*3),2),0,255)
    dy,dx=np.gradient(height)
    n=np.stack([-dx,-dy,np.ones_like(dx)],2)
    normal[rect]=128+126*n/np.linalg.norm(n,axis=2,keepdims=True)

def gray(k): return k[:,:,None]
def read(name):
    im=bpy.data.images.load(str(work/'input'/(name+'.png')))
    im.colorspace_settings.name='Non-Color'
    w,h=im.size
    ar=np.empty(w*h*4,np.float32)
    im.pixels.foreach_get(ar)
    return ar.reshape(h,w,4)[:,:,:3]*255
