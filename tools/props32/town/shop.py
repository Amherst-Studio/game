"""Run shoptype.ps1 first. Blender -b --factory-startup -t 3 -P shop.py -- WORK"""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
from town import *
import farm
from farm import Farm,tilt,X,Y,Z
from market import patch

# Tube centerlines in millimeters. Each letter has its own return to the backing.
def loops():
    yield 'blue',[(222*cos(tau*i/64),112*sin(tau*i/64)) for i in range(65)]
    yield 'red',[(-122+31*cos(tau*i/28),52*sin(tau*i/28)) for i in range(29)]
    yield 'red',[(-71,-51),(-71,51),(-39,51),(-28,48),(-20,42),(-15,31),(-15,15),(-20,6),(-28,0),(-39,-2),(-70,-2)]
    yield 'red',[(64,51),(10,51),(10,-51),(64,-51)]
    yield 'red',[(11,1),(56,1)]
    yield 'red',[(88,-51),(88,51),(146,-51),(146,51)]

def shop_atlas():
    rng=np.random.default_rng(88)
    letters=source('shoptype')
    base=np.full((512,1024,3),45,'u1')
    mask=np.zeros((512,1024,4),'u1');mask[:]=[0,246,0,128]
    normal=np.zeros_like(base);normal[:]=[128,128,252]
    glow=np.zeros_like(base)
    def tile(key,x,y,w,h,c,ink=None,metal=0,gloss=110,emit=None):
        r=np.s_[y:y+h,x:x+w];yy,xx=np.indices((h,w))
        farm.regions[key]=(x*2,y*4,w*2,h*4)
        t=rng.normal(0,2,(h,w))
        if metal:t+=np.where((xx<4)|(yy<4),14,0)
        page=c+t[:,:,None]
        if ink is not None:
            a=letters[r][:,:,None]
            page=page*(1-a)+ink*a
        base[r]=np.clip(page,30,230)
        mask[r]=[metal,245,0,gloss]
        if key in ('navy','seven','hours','dash','colon') or key.startswith('d'):
            mask[r]=[80,245,0,133]
            base[r]=np.where((letters[r]>.01)[:,:,None],base[r],np.array([34,52,70]))
        if emit is not None:
            core=np.exp(-((yy-h/2)/8)**2)
            glow[r]=np.clip(emit*(.46+.54*core[:,:,None])+core[:,:,None]*[25,38,37],0,255)
    tile('card',0,0,512,200,[217,206,181],[130,39,38])
    for n in [11,16]:
        for x in [n,511-n]:base[n:200-n,x:x+2]=[134,44,39]
        for y in [n,199-n]:base[y:y+2,n:512-n]=[134,44,39]
    for key,x,y,w,h in [('hours',0,250,320,70),('seven',0,341,320,115),('dash',324,341,62,115),('colon',389,341,62,115)]+[
            ('d'+str(i),512+64*(i%5),245+i//5*122,64,122) for i in range(10)]:
        tile(key,x,y,w,h,[34,52,70],[221,210,181],45,151)
    for i,(key,c) in enumerate([('navy',[34,52,70]),('ink',[31,34,37]),('zinc',[143,144,138]),('edge',[200,188,147]),
        ('red',[226,48,42]),('blue',[39,95,230]),('clear',[177,177,162]),('cord',[57,51,42])]):
        tile(key,864+i%2*80,220+i//2*72,80,72,c,None,97 if i<4 else 0,187 if i>3 else 135,
             [255,22,13] if i==4 else [24,76,255] if i==5 else None)
    tile('neon',512,0,512,216,[31,34,37])
    y,x=np.indices((216,512));x=(x-256)*.46/508;y=(y-108)*.24/212
    for key,line in loops():
        for (a,b),(c,d) in zip(line,line[1:]):
            u=(c-a)/1000;v=(d-b)/1000
            t=np.clip(((x-a/1000)*u+(y-b/1000)*v)/(u*u+v*v),0,1)
            hit=np.hypot(x-a/1000-u*t,y-b/1000-v*t)<.006
            glow[:216,512:][hit]=[255,22,13] if key=='red' else [24,76,255]
            base[:216,512:][hit]=[225,45,34] if key=='red' else [39,95,230]
    for s,img in [('Base',base),('Mask',mask),('Normal',normal),('Glow',glow)]:png(out/('Shop_'+s+'.png'),img)

def plate(m,key,w,h,depth,y,r):
    last=None
    for offset,s in [(depth,0),(.002,0),(0,.002)]:
        ring=[]
        for i in range(4):
            for j in range(5):
                a=(i+j/4)*pi*.5
                ring.append(((w*.5-r)*(1 if i in (0,3) else -1)+(r-s)*cos(a),y+offset,
                             (h*.5-r)*(1 if i<2 else -1)+(r-s)*sin(a)))
        ring=m.ring(ring)
        if last is None:farm.close(m,ring,farm.sample(key,.5,.5),True)
        else:m.joinsection(last,ring,key,.3,.7)
        last=ring
    farm.close(m,last,farm.sample(key,.42,.5))

def hours(far):
    m=Farm(far)
    if far:m.faceplate('navy',(0,.003,0),.64,.344)
    else:
        plate(m,'navy',.64,.344,.022,.003,.023)
        for s in [-1,1]:
            for d in [-1,1]:
                at=V((s*.296,.003,d*.145))
                m.turned('zinc',at,[(0,.007),(.002,.007),(.004,.004)],20,tilt('X',90))
                m.board(at-Y*.004,(.008,.0008,.0012),'ink',tilt('Y',s*d*29))
        for s in [-1,1]:m.board((s*.277,.001,-.091),(.002,.002,.093),'edge')
    for key,x,z,w,h in [('hours',0,-.14,.14,.035),('seven',-.158,-.091,.216,.063),('dash',-.021,-.091,.049,.063),('colon',.133,-.091,.043,.063)]:
        m.faceplate(key,(x,.001,z),w,h)
    return m

def opened(far):
    m=Farm(far)
    if far:m.faceplate('neon',(0,-.014,0),.46,.24)
    else:
        plate(m,'ink',.46,.24,.008,-.009,.113)
        for key,line in loops():
            # A bright core runs along a glossy, colored glass sleeve.
            path=[V((x/1000,-.018,z/1000)) for x,z in line]
            # Duplicate tangent stations either side of each elbow. Map the
            # bright center stripe along the front of the curved glass.
            smooth=[path[0]]
            for a,b,c in zip(path,path[1:],path[2:]):
                r=min(.007,(a-b).length*.38,(c-b).length*.38)
                if (b-a).normalized().dot((c-b).normalized())>.86:
                    smooth.append(b)
                else:
                    start=b+(a-b).normalized()*r
                    end=b+(c-b).normalized()*r
                    for t in [0,.25,.5,.75,1]:
                        smooth.append((1-t)**2*start+2*t*(1-t)*b+t*t*end)
            smooth.append(path[-1])
            last=None
            for i,p in enumerate(smooth):
                tangent=(smooth[min(i+1,len(smooth)-1)]-smooth[max(i-1,0)]).normalized()
                side=tangent.cross(Y).normalized()
                ring=m.ring([p+.0049*(Y*cos(tau*k/8)+side*sin(tau*k/8)) for k in range(8)])
                if last is not None:m.joinsection(last,ring,key,(i-1)/len(smooth),i/len(smooth))
                last=ring
            for p in path[::12]:
                m.turned('zinc',p+Y*.009,[(0,.006),(.005,.005)],8,tilt('X',90))
        m.pipe('cord',[(.191,-.004,-.03),(.206,-.005,-.054),(.218,-.006,-.086),(.225,-.003,-.095),(.226,0,-.097)],.0035,8)
    return m

def closed(far):
    m=Farm(far)
    if not far:
        plate(m,'edge',.353,.141,.004,-.011,.009)
        m.v=[(x,y,z-.035) for x,y,z in m.v]
        m.turned('clear',(0,0,.098),[(0,.019),(.004,.018),(.01,.009),(.018,.006)],20,tilt('X',90))
        m.pipe('zinc',[(0,-.011,.097),(0,-.023,.09),(0,-.025,.10)],.002,8)
        m.pipe('cord',[(-.119,-.014,.02),(0,-.021,.094),(.119,-.014,.02)],.0015,6)
        for s in [-1,1]:m.turned('zinc',(s*.119,-.012,.02),[(0,.0045),(.003,.0045)],12,tilt('X',90))
    m.faceplate('card',(0,-.012,-.035),.349,.136)
    return m

def build():
    shop_atlas()
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
    parts=[]
    for lod in range(2):
        for name,fn in [('Hours',hours),('Open',opened),('Closed',closed)]:
            parts.append(fn(lod).object('Shop_'+name+'_LOD'+str(lod)))
        for i in range(10):
            m=Farm(lod)
            m.faceplate('d'+str(i),(.018,.002,-.046),.041,.060)
            parts.append(m.object('Shop_Digit'+str(i)+'_LOD'+str(lod)))
    export('Shop',parts)
    for part in parts:bpy.context.collection.objects.unlink(part)
    for state in ['Open','Closed']:
        scene=[]
        for part in parts:
            key=part.name.split('_')[1]
            if key not in ('Hours',state) and not key.startswith('Digit'):continue
            for x in ([0] if not key.startswith('Digit') else [x for d,x in zip('2130',[.019,.067,.163,.211]) if key=='Digit'+d]):
                obj=part.copy();obj.data=part.data.copy();obj.name="Preview_"+part.name
                obj.location=(x,0,.052 if key==state else -.045 if key.startswith('Digit') else 0)
                obj.location.z+=1.5
                scene.append(obj)
        bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
        for obj in scene:bpy.context.collection.objects.link(obj)
        render('Shop'+state,scene)
if __name__=='__main__':build()
