"""Blender -b --factory-startup -t 3 -P hose.py -- WORK HoseReel"""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).parent))
from town import *

def atlas(name):
    y,x=np.indices((512,512),dtype='f')
    rng=np.random.default_rng(831)
    noise=rng.normal(size=x.shape)
    shade=rng.normal(size=(32,32)).repeat(16,axis=0).repeat(16,axis=1)
    for _ in range(9):shade=(shade+np.roll(shade,1,0)+np.roll(shade,1,1))*.33333
    band=(y//128).astype(int)
    rgb=np.array([[57,92,70],[66,75,76],[157,118,72],[48,47,42]])[band]
    sheen=np.take([113,128,162,79],band)
    metal=np.take([0,91,198,0],band)
    w=shade*4+noise*5
    w+=np.where((y%128>102)&(noise>.6),35,0)
    hose=(band==0)
    w[hose]+=np.where(abs(y[hose]-62)<3,46,0)
    relief=.04*noise+.03*(np.sin((x+y)*1.2)+np.sin((x-y)*1.2))
    dy,dx=np.gradient(relief)
    png(out/(name+'_Base.png'),(rgb+w[:,:,None]).clip(30,230))
    png(out/(name+'_Normal.png'),np.stack([128-127*dx,128-127*dy,x*0+254],2))
    png(out/(name+'_Mask.png'),np.stack([metal,238+shade*9,x*0,sheen+w],2))

def hosereel(far):
    m=Mesh()
    # Tube with parallel transported frames so the hose stripe follows the reel.
    def sweep(points,radii,paint,n,closed=True):
        if isinstance(radii,(int,float)):radii=[radii]*len(points)
        pts=list(map(V,points));last=None;axis=V((1,0,0));length=0
        for i,at in enumerate(pts):
            d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
            if abs(axis.dot(d))>.995:axis=V((0,1,0))
            side=d.cross(axis).normalized();axis=side.cross(d)
            ring=m.ring([at+radii[i]*(axis*cos(tau*j/n)+side*sin(tau*j/n)) for j in range(n)])
            if last is None:
                if closed:close(m,ring,(.5,(paint+.5)/4),True)
            else:
                l=length+(at-pts[i-1]).length
                for j in range(n):
                    k=(j+1)%n
                    def uv(a,b):return (a*1.2,(paint+.09+.80*b/n)/4)
                    m.face([last[j],last[k],ring[k],ring[j]],[uv(length,j),uv(length,j+1),uv(l,j+1),uv(l,j)])
                length=l
            last=ring
        if closed:close(m,last,(.5,(paint+.5)/4))
    for s in [-1,1]:
        x=.18*s
        if far:
            sweep([(x,-.2,.012),(x,0,.37),(x,.2,.012)],.016,1,5)
            sweep([(x-.008,0,.36),(x+.008,0,.36)],.192,1,10)
            continue
        sweep([(x,-.2,.012),(x,-.167,.029),(x,-.038,.337),(x,-.018,.372),
               (x,.008,.379),(x,.039,.35),(x,.179,.038),(x,.21,.012)],.013,1,8)
        # Hemmed outer flange and an inset hub, stamped as one skin.
        profile=[(.154,.063),(.157,.176),(.153,.2),(.166,.2),
                 (.169,.186),(.162,.138),(.176,.06),(.183,.031)]
        last=None
        for i,(dx,r) in enumerate(profile if s>0 else profile[::-1]):
            ring=m.ring([(s*dx,r*cos(tau*j/24),.36+r*sin(tau*j/24)) for j in range(24)])
            if last is not None:m.join(last,ring,np.linspace(0,1,25),.27+.032*(i-1),.27+.032*i)
            last=ring
        sweep([(s*.161,0,.36),(s*.203,0,.36),(s*.207,0,.36)],[.034,.036,.026],3,12)
        for t in [-1,1]:
            sweep([(x-.028,t*.19,.014),(x+.028,t*.19,.014)],.014,3,8)
    for t in [-1,1]:
        sweep([(-.18,t*.19,.014),(.18,t*.19,.014)],.012,1,5 if far else 8)
    if far:
        sweep([(-.16,0,.36),(.16,0,.36)],.162,0,12)
        sweep([(.074,0,.23),(.19,-.3,.021),(-.055,-.34,.018)],.017,0,4)
        return [m]
    sweep([(-.16,0,.36),(.16,0,.36)],.131,0,20)
    # The last coil flows into the free hose and the brass shutoff.
    pts=[(-.132,-.093,.425),(-.132,-.133,.401)]
    for j in range(8*15+1):
        a=j*tau/15+pi
        pts.append((-.132+j*.264/120,.147*cos(a),.36+.147*sin(a)))
    pts.extend([(.145,-.157,.227),(.169,-.178,.135),(.189,-.211,.063),(.194,-.241,.036),(.194,-.258,.027),(.19,-.279,.021),
                (.178,-.30,.018),(.16,-.318,.018),(.141,-.328,.018),(.116,-.336,.018),(.082,-.34,.018),(.031,-.338,.018)])
    sweep(pts,.0165,0,6,True)
    sweep([(.04,-.338,.018),(.025,-.338,.018),(.015,-.338,.018),(-.02,-.338,.018),(-.03,-.338,.018),(-.06,-.338,.018)],
          [.019,.019,.015,.016,.012,.01],2,12)
    sweep([(.199,0,.36),(.213,0,.36),(.219,-.07,.419),(.22,-.079,.427)],.012,2,8)
    sweep([(.214,-.079,.427),(.23,-.079,.427),(.233,-.079,.427)],[.017,.019,.013],3,10)
    sweep([(-.226,0,.36),(-.215,0,.36),(-.2,0,.36)],[.017,.021,.017],2,10)
    return [m]

if __name__=='__main__':
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
    atlas('HoseReel')
    objs=[hosereel(lod)[0].object('HoseReel_LOD'+str(lod)) for lod in range(2)]
    export('HoseReel',objs);render('HoseReel',objs)
