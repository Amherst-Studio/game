"""Blender -b --factory-startup -t 3 -P print.py -- WORK
Generate the shirt quarter only. The rest of the character atlas stays in memory.
"""
from pathlib import Path
import bpy,sys,numpy as np,zlib,struct
work=Path(sys.argv[-1]).resolve()
rng=np.random.default_rng(845)
y,x=np.indices((512,512))
motif=np.zeros((512,512,3),'f')+[43,96,103]
for j in range(-1,9):
    for i in range(-1,9):
        dx=x-i*64-((j%2)*32)
        dy=y-j*64
        f=np.arctan2(dy,dx)+(i%8)*1.13+(j%8)*.72
        r=np.hypot(dx,dy)
        leaf=(np.abs(np.sin(f*3))<.19)&(r<29)&(r>12)
        motif[leaf]=[103,155,121]
        petal=r<16+6*np.cos(f*5)+1.1*np.sin(f*10)
        motif[petal]=[203,94,72] if (i+j)%2 else [203,163,74]
        motif[r<7]=[222,201,157]
        motif[(r<12)&(np.sin(f*10)>.77)]=[162,75,56]
weave=bpy.data.images.load(str(work/'weave.png'))
weave.colorspace_settings.name='Non-Color'
w=np.array(weave.pixels[:]).reshape(weave.size[1],weave.size[0],4)[:,:,0]
grain=w[y%len(w),x%w.shape[1]]
motif+=((grain-grain.mean())*5/grain.std()+rng.normal(0,2,x.shape))[:,:,None]
def chunk(t,data):
    return struct.pack('>I',len(data))+t+data+struct.pack('>I',zlib.crc32(t+data))
rows=b''.join(b'\0'+row.tobytes() for row in np.clip(motif,30,230).astype('B')[::-1])
(work/'out'/'Print.png').write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',512,512,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(rows))+chunk(b'IEND',b''))