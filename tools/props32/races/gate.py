import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from maps import N,work,base,normal,mask,noise,paint,gray,read,png,patch,rng,np
import math
from math import cos,sin,pi,tau
from mathutils import Vector as V,Euler
from model import tiles,disk,loft,beam,tube,points,face,export,uniform

# The feather flags use the checked ends of the Bay Road banner.
tiles.update(alloy=(1024,768,512,512),dark=(1536,768,256,256),check=(60,32,512,320),
             piping=(1792,768,256,256),blue=(1920,1472,96,64))

def strip(p,q,width,key):
    a,b=V(p),V(q)
    d=(b-a).normalized()
    edge=V((d.z,0,-d.x))*width/2
    face(points([a-edge,a+edge,b+edge,b-edge]),key,[(0,0),(1,0),(1,1),(0,1)])

def bar(p,q,width,key,cheap=False):
    a,b=V(p),V(q)
    if far:strip(a,b,width,key)
    else:beam((a+b)*.5,((b-a).length,width,width),key,(b-a).to_track_quat('X','Z').to_euler(),simple=cheap)

def gate():
    for s in [-1,1]:
        x=s*3.25
        for i in range(3):
            a=i*tau/3+.36
            toe=(x+.497*cos(a),.497*sin(a),.045)
            bar((x,0,.645),toe,.069,'dark')
            if not far:
                bar((x,0,.249),(x+.311*cos(a),.311*sin(a),.261),.023,'alloy',True)
                beam(toe,(.137,.101,.071),'dark',(0,0,a),simple=True)
        beam((x,0,1.945),(2.94,.124,.28),'alloy',(0,pi/2,0))
        if not far:
            for h in [.51,.722,3.35]:beam((x,0,h),(.306,.153,.085),'dark',simple=h==.722)
            for y in [-.07,.07]:
                beam((x,y,2.006),(2.502,.024,.164),'dark',(0,pi/2,0))
        # Double-layer curved sail with a hem, bowed away from the mast.
        stations=[(.78,.06),(1.15,.365),(1.57,.445),(2.26,.459),(2.87,.44),(3.18,.394),(3.342,.312),(3.41,.12),(3.412,.01)]
        if far:stations=stations[::2]
        rows=[]
        for j,(z,w) in enumerate(stations):
            u=j/(len(stations)-1)
            rows.append(points([(x+s*(.151+w*t),.08*sin(6*u)*t+.078*t*(1-t),z+.105*t*(1-u)) for t in [0,.08,.94,1]]))
        for j,(a,b) in enumerate(zip(rows,rows[1:])):
            for i,k in [(0,'dark'),(1,'check'),(2,'dark')]:
                lo=j%4/4;hi=lo+.25
                face([a[i],a[i+1],b[i+1],b[i]],k,[(lo,0),(lo,1),(hi,1),(hi,0)])
    n=6 if far else 12
    def cord(i):
        t=i/n
        return (-3.25+6.5*t,0,3.42-.109*sin(pi*t))
    for i in range(n):strip(cord(i),cord(i+1),.024,'dark')
    if not far:
        for i in range(1,n):
            x,y,z=cord(i)
            beam((x,0,z-.038),(.079,.075,.073),'dark',simple=True)

def glow():
    for s in [-1,1]:
        for y in [-.084,.084]:
            beam((s*3.25,y,2.01),(2.41,.012,.093),'alloy',(0,pi/2,0),simple=True)
    for i in range(1,12):
        x=-3.25+6.5*i/12
        h=3.327-.109*sin(pi*i/12)
        if far:strip((x,0,h-.038),(x,0,h+.038),.073,'alloy')
        else:
            xy=disk(8)
            loft([[(x+r*u,r*v,z) for u,v in xy] for z,r in [(h-.028,.016),(h+.022,.038)]],'alloy','alloy',
                 [(.5+.45*u,.5+.45*v) for u,v in xy],smooth=True)

export('StreetGate',gate,{'Lights':glow})
