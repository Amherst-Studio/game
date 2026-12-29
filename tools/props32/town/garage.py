"""Blender -b --factory-startup -t 3 -P garage.py -- WORK Garage"""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
from town import *
from farm import Farm,X,Y,Z,tilt,radial
from market import patch
import farm

def garage_atlas():
    rng=np.random.default_rng(299)
    base=np.full((512,1024,3),55,'u1')
    norm=np.zeros_like(base);norm[:]=[128,128,252]
    mask=np.zeros((512,1024,4),'u1');mask[:]=[0,245,0,78]
    glow=np.zeros_like(base)
    grain=source('grain');tin=source('tin')
    def fill(key,x,y,w,h,c,t,metal=0,gloss=80):
        farm.regions[key]=(2*x,4*y,2*w,4*h)
        r=np.s_[y:y+h,x:x+w]
        base[r]=np.clip(c+t[:,:,None],30,230)
        dy,dx=np.gradient(t*.009)
        norm[r]=np.stack([128-88*dx,128-88*dy,dx*0+248],2).clip(0,255)
        mask[r]=[metal,245,0,gloss]
    yy,xx=np.indices((320,704))
    u=xx/704*1.42-.82;v=yy/320*.655+1.007
    holes=np.hypot(xx%13-6,yy%13-6)
    t=(grain[yy%512,xx%512]-.5)*37+rng.normal(0,4,u.shape)-78*(holes<2)+32*((holes>=2)&(holes<2.5))
    for i in range(6):
        x=-.723+i*.093;h=.29-i*.022
        stamp=(abs(u-x)<.016)&(v<1.49)&(v>1.49-h)
        for z in [1.49,1.49-h]:stamp|=np.hypot(u-x,v-z)<.036-i*.002
        t-=stamp*52
    t-=((abs(u+.052)<.026)&(abs(v-1.318)<.184)|(abs(u+.052)<.11)&(abs(v-1.493)<.04))*55
    for i in range(4):
        x=.146+i*.096
        t-=((abs(u-x)<.023)&(abs(v-1.30)<.084)|(abs(u-x)<.012)&(abs(v-1.445)<.081))*51
    fill('peg',0,192,704,320,[151,114,77],t)
    y,x=np.indices((192,768))
    t=(grain[y%512,x%512]-.5)*118+rng.normal(0,3,x.shape)
    for i in range(38):t-=np.abs(y-rng.integers(0,192)-x*rng.uniform(-.15,.15))<1
    fill('oak',0,0,768,192,[161,111,67],t)
    for i,(key,c) in enumerate(dict(red=[148,43,34],frame=[59,71,71],steel=[163,165,155],iron=[44,46,45],tire=[43,42,40],
           blue=[45,83,97],gold=[194,123,47],white=[204,193,168],cloth=[93,117,135],oil=[46,63,59],lamp=[221,217,196],black=[33,34,35]).items()):
        x=704+i%3*104;y=192+i//3*80
        yy,xx=np.indices((80,104))
        t=(tin[yy%tin.shape[0],xx%tin.shape[1]]-.5)*30+rng.normal(0,4,xx.shape)
        t+=((xx<6)|(yy<5)|(yy>74))*rng.uniform(0,38,xx.shape)
        if key=='tire':t=3*np.sin(yy*.23)+rng.normal(0,2,xx.shape)-10*((yy+abs(xx-52)*.5)%5<2)
        if key=='cloth':t+=14*np.sin(yy*.38)+2*(xx%3)+15*((yy>12)&(yy<17))
        if key=='lamp':glow[y:y+80,x:x+104]=[255,236,217]
        fill(key,x,y,104,80,c,t,146 if key in ['steel','iron','frame'] else 0,155 if key in ['steel','oil','red'] else 76)
    for suffix,page in [('Base',base),('Normal',norm),('Mask',mask),('Glow',glow)]:png(out/('Garage_'+suffix+'.png'),page)

def garage(far):
    m=Farm(far)
    def box(key,x,y,z,w,d,h,rot=None,ends=True):m.board((x,y,z),(w,d,h),key,rot,ends)
    # Full-height powder coated roller cabinet and steel trestle.
    box('frame',-.13,-.34,.815,1.45,.382,.048)
    box('oak',-.13,-.34,.873,1.48,.4,.08)
    box('red',-.59,-.327,.433,.473,.362,.751)
    box('black',-.59,-.512,.44,.453,.011,.702)
    for side in [-1,1]:
        box('frame',.53,-.34+side*.14,.41,.063,.055,.821)
        box('iron',-.59,-.339+side*.136,.043,.427,.047,.086)
    box('frame',.53,-.34,.166,.041,.326,.055)
    box('frame',.08,-.174,.15,.903,.04,.054)
    box('oak',-.111,-.163,1.334,1.423,.028,.66)
    m.faceplate('peg',(-.11,-.179,1.334),1.419,.654)
    box('frame',-.11,-.213,1.703,1.426,.119,.046)
    box('lamp',-.11,-.255,1.667,1.29,.041,.032)
    for i in range(6):
        h=.093 if i<4 else .151
        z=.733-i*.103 if i<4 else .291-(i-4)*.159
        box('red',-.59,-.522,z,.438,.019,h,ends=not far)
        if not far:box('steel',-.59,-.54,z+h*.26,.32,.023,.017)
    # Bench vise with a slide, jaws, spindle and hanging tommy bar.
    box('blue',-.304,-.42,.966,.204,.197,.104)
    box('blue',-.304,-.42,1.017,.126,.073,.097)
    box('blue',-.304,-.562,1.016,.131,.049,.091)
    if not far:
        for y in [-.433,-.55]:box('steel',-.304,y,1.062,.137,.031,.022)
        m.turned('steel',(-.305,-.518,.994),[(0,.024),(.098,.024)],20,tilt('X',90))
        m.pipe('steel',[(-.33,-.61,.865),(-.29,-.61,1.055)],.007,8)
    # Tire leans on the trestle. The inside wall stays open.
    rot=tilt('Z',-21)@tilt('X',76)
    center=V((.833,-.577,.34))
    profile=[(-.092,.205),(-.092,.331),(.092,.331),(.092,.205)] if far else [
        (-.083,.191),(-.099,.222),(-.099,.289),(-.078,.326),(-.066,.335),(.066,.335),
        (.078,.326),(.099,.289),(.099,.222),(.083,.191)]
    m.turned('tire',center,profile+[profile[0]],8 if far else 28,rot,False)
    if far:return m
    for s in [-1,1]:
        box('frame',-.11+s*.707,-.19,1.304,.022,.027,.801)
        box('iron',-.11+s*.651,-.25,1.665,.043,.056,.048)
    for i in range(6):
        x=-.723+i*.093;z=1.49;h=.29-i*.022;r=.027-i*.002
        m.pipe('iron',[(x,-.178,z+r*.71),(x,-.219,z+r*.71),(x,-.221,z+r)],.004,4)
        box('steel',x,-.206,z-h/2,.019,.012,h)
        for side in [-1,1]:
            p=V((x,-.206,z if side==1 else z-h))
            span=1.06 if side==1 else .02
            pts=[p+V((sin(a)*r,0,side*cos(a)*r)) for a in np.linspace(span,tau-span,10)]
            m.pipe('steel',pts,.008,4)
    box('oak',-.052,-.208,1.317,.038,.031,.37,tilt('Y',-3))
    box('iron',-.06,-.212,1.49,.173,.044,.052)
    box('steel',-.156,-.212,1.49,.035,.061,.059)
    for i in range(4):
        x=.146+i*.096
        m.turned('gold' if i%2 else 'red',(x,-.204,1.226),[(0,.015),(.02,.022),(.104,.021),(.131,.015)],8)
        box('steel',x,-.205,1.438,.008,.009,.174)
    box('frame',.291,-.22,1.357,.404,.043,.018)
    for j in range(3):
        x=.212+j*.117
        box('oil' if j!=1 else 'red',x,-.291,1.017,.097,.132,.205)
        m.turned('oil' if j!=1 else 'red',(x,-.291,1.115),[(0,.049),(.022,.037),(.029,.025)],8)
        box('white',x,-.361,1.023,.08,.004,.089)
        box('gold',x,-.364,1.045,.081,.003,.024)
        m.turned('iron',(x-.009,-.289,1.156),[(-.021,.02),(.01,.019)],10)
    # Shop towel folded over the lip.
    def rag(i,j):
        return (-.063+i*.040,-.31-.062*min(j,4)-.012*sin(2*i+j),.92-.052*max(0,j-4)+.007*cos(i*3+j))
    for i in range(5):
        for j in range(8):patch(m,'cloth',rag(i,j),rag(i+1,j),rag(i+1,j+1),rag(i,j+1))
    return m

if __name__=='__main__':
    garage_atlas()
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
    objs=[garage(i).object('Garage_LOD'+str(i)) for i in range(2)]
    export('Garage',objs);render('Garage',objs)
