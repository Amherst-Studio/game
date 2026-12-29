"""Bake five seamless, equirectangular leather and felt patterns. Run before labels.ps1."""
import numpy as np
import sys
from pathlib import Path
def bake():
    v,u=np.mgrid[0:272,0:512]
    a=(u-6)*2*np.pi/500
    b=(136-v)*np.pi/260
    x,y,z=np.cos(a)*np.cos(b),np.sin(a)*np.cos(b),np.sin(b)
    rng=np.random.default_rng(32)
    def paint(ground,ink,mask,scale=5):
        rgb=np.where(mask[:,:,None],ink,ground)
        return np.clip(rgb+rng.normal(0,scale,(*u.shape,1)),26,230)
    groove=np.minimum(np.minimum(abs(x),abs(z)),abs(abs(y)-.655-.15*z*z))
    yield paint([196,97,41],[47,36,31],groove<.027,9)
    # Twenty panel centers on the sphere and twelve dark pentagonal insets.
    from itertools import combinations
    t=(1+np.sqrt(5))/2
    nodes=np.array([np.roll([i,t*j,0],k) for k in range(3) for i in (-1,1) for j in (-1,1)])/np.sqrt(1+t*t)
    faces=[(nodes[i]+nodes[j]+nodes[k]) for i,j,k in combinations(range(12),3)
           if min(nodes[i]@nodes[j],nodes[j]@nodes[k],nodes[k]@nodes[i])>.44]
    faces=np.array(faces)/np.linalg.norm(faces,axis=1)[:,None]
    pts=np.stack([x,y,z],axis=2)
    scores=np.sort(np.concatenate([pts@nodes.T-.026,pts@faces.T],axis=2),axis=2)
    line=scores[:,:,-1]-scores[:,:,-2]
    yield paint(np.where((line<.009)[:,:,None],[97,104,111],[219,217,202]),[39,51,67],(pts@nodes.T).max(2)-.026>=(pts@faces.T).max(2))
    stripes=(abs(abs(x)-.69)<.046)
    laces=(abs(x)<.32)&(abs(y)<.17)&(z>0)&((abs(y)<.025)|(abs(np.sin(32*x))<.53))
    yield paint(np.where((np.minimum(abs(y),abs(z))<.015)[:,:,None],[57,37,32],[116,63,43]),[223,210,178],stripes|laces,10)
    yield paint([169,184,62],[224,221,189],abs(b-.69*np.cos(2*a))<.069,10)
    winding=np.cos(3*a+1.6*z)
    yield paint(np.where((winding<-.14)[:,:,None],[60,92,133],[221,217,200]),[207,162,59],
                (winding>.47)&(winding<.67))
if __name__=='__main__':
    pixels=np.vstack(list(bake())).astype(np.uint8)
    rgba=np.full((*pixels.shape[:2],4),255,dtype=np.uint8)
    rgba[:,:,:3]=pixels[:,:,::-1]
    rgba.tofile(Path(sys.argv[1])/'src/panels.bgra')
