"""Run letter.ps1, autumn.py then Blender -b --factory-startup -t 3 -P farm.py -- WORK FarmStand Wheelbarrow YardSign"""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).parent))
from autumn import *
from mathutils import Matrix
# Lower left quadrant stays compatible with the porch meshes. The corner at
# 0,0 is painted by Autumn21Mesh.BuildAtlas at runtime, including carved glow.
def sign(i):return (512*(i%4),1024+336*(i//4),512,336) if i<12 else (1024,336*(i-12),512,336)
regions={'fresh':(1024,672,1024,148),'pay':(1536,558,512,110),'label':(1536,401,512,130),
         'oak':(1024,824,1024,200),'worn':(512,0,512,124),'dark':(512,128,512,124),
         'roof':(512,256,512,256),'sign':sign(0)}
for i,key in enumerate(['apple','green','squash','gourd','stem','cider','cap','iron','tire','tray','silver','slot']):
    regions[key]=(1536+i%4*128,i//4*128,128,128)
def sample(key,u,v):
    x,y,w,h=regions[key]
    return ((x+4+(w-8)*u)/2048,(y+4+(h-8)*v)/2048)
def farm_atlas():
    rng=np.random.default_rng(321)
    grain=source('grain')
    letters=source('letters')
    base=np.zeros((2048,2048,4),'u1');base[:]=[104,75,49,255]
    norm=np.zeros((2048,2048,3),'u1');norm[:]=[128,128,254]
    mask=np.zeros_like(base);mask[:]=[0,246,0,68]
    for img,suf in [(base,'Base'),(norm,'Normal'),(mask,'Mask')]:
        page=bpy.data.images.load(str(out/('CornStalks_'+suf+'.png')))
        page.colorspace_settings.name='Non-Color';page.alpha_mode='CHANNEL_PACKED'
        a=np.empty(len(page.pixels),'f');page.pixels.foreach_get(a)
        img[:1024,:1024]=(a.reshape(1024,1024,4)[:,:,:img.shape[2]]*255+.5).astype('u1')
    def timber(w,h):
        y,x=np.indices((h,w));yy=y+3*np.sin(x*.018+y*.03)+1.5*np.sin(x*.004-y*.05)
        for i in range(max(2,w*h//18000)):
            u,v=rng.uniform(0,w),rng.uniform(0,h)
            radius=np.hypot((x-u)*.31,y-v)
            yy+=np.sign(y-v)*np.exp(-radius*.16)*9
        return (grain[yy.astype(int)%512,x%512]-.5)*87+rng.normal(0,3,x.shape)
    for i,(key,rect) in enumerate([(str(i),sign(i)) for i in range(14)]+list(regions.items())[:-13]):
        x,y,w,h=rect;sl=np.s_[y:y+h,x:x+w]
        yy,xx=np.indices((h,w))
        wood=timber(w,h)
        if key in ['worn','oak','dark','roof']:
            tone={'worn':[126,99,72],'oak':[163,118,74],'dark':[91,62,42],'roof':[72,68,61]}[key]
            seams=yy%42 if key=='roof' else yy
            light=wood+np.where(seams<4,-36,0)+np.where(seams==5,19,0)
            if key=='roof':light+=np.where((xx+(yy//42)*61)%119<3,-18,0)
            rgb=tone+light[:,:,None]
            dy,dx=np.gradient(light*.011)
            norm[sl]=np.stack([128-dx*99,128-dy*99,dx*0+245],2).clip(0,255)
        else:
            dark=key=='fresh' or i%4==1 and key not in ['label','pay']
            tone=[48,72,59] if dark else [211,198,158]
            ink=[222,206,161] if dark else [109,43,32] if i%3==0 else [41,60,51]
            border=np.minimum.reduce([xx,w-xx-1,yy,h-yy-1])
            a=np.maximum(letters[sl],((border>=10)&(border<15))*.9)
            a=np.clip(a*1.07-np.maximum(0,wood-13)*.018,0,1)
            rgb=np.array(tone)+(np.array(ink)-tone)*a[:,:,None]+(wood*.39)[:,:,None]
            for u in (22,w-23):
                for v in (22,h-23):
                    rgb[np.hypot(xx-u,yy-v)<5]=[77,68,51]
        base[sl][:,:,:3]=(rgb.clip(30,230)//5*5).astype('u1')
    for key,c in zip(list(regions)[-12:],[[165,44,35],[139,153,63],[201,150,79],[75,94,48],[75,51,33],
            [147,69,30],[144,43,33],[87,83,76],[40,41,39],[78,105,99],[161,153,132],[32,31,30]]):
        x,y,w,h=regions[key];sl=np.s_[y:y+h,x:x+w]
        yy,xx=np.indices((h,w));u=xx/w;v=yy/h
        light=rng.normal(0,6,xx.shape)+4*np.sin(u*22+v*7)
        if key in ['apple','green','squash','gourd']:
            light+=np.sin(44*u+.7*np.sin(v*6))*10+20*np.cos(7*u-v*2)-42*abs(v-.57)
        if key=='cider':light+=-52*np.maximum(0,.5-v)+42*(v>.72)+14*np.sin(u*40)
        if key=='tray':light+=np.where((v>.92)&(light>0),57,0)
        base[sl][:,:,:3]=np.clip(c+light[:,:,None],30,230)
        mask[sl]=[130 if key in ['silver','iron','tray'] else 0,246,0,167 if key in ['apple','green','silver','cider'] else 102]
    for suffix,img in [('Base',base),('Normal',norm),('Mask',mask)]:png(out/('Farm_'+suffix+'.png'),img)

class Farm(Mesh):
    def __init__(self,far):
        super().__init__();self.far=far;self.rng=np.random.default_rng(752)
    def joinsection(self,a,b,key,u,v):
        n=len(a)
        for i in range(n):
            j=(i+1)%n
            self.face([a[i],a[j],b[j],b[i]],[sample(key,s,t) for s,t in [(u,i/n),(u,(i+1)/n),(v,(i+1)/n),(v,i/n)]])
    def board(self,center,dimensions,key='oak',rot=None,ends=True):
        center=V(center);rot=rot or Matrix.Identity(3)
        axis=int(np.argmax(dimensions));b=(axis+1)%3;c=(axis+2)%3
        l,w,h=(dimensions[i]*.5 for i in [axis,b,c])
        r=min(.004,w*.28,h*.28)
        loop=[(-w,-h),(w,-h),(w,h),(-w,h)] if self.far else [(-w+r,-h),(w-r,-h),(w,-h+r),(w,h-r),(w-r,h),(-w+r,h),(-w,h-r),(-w,-h+r)]
        start=self.rng.uniform(.01,.37)
        for d in [-l,l]:
            pts=[]
            for u,v in loop:
                p=V((0,0,0));p[axis]=d;p[b]=u;p[c]=v
                pts.append(center+rot@p)
            ring=self.ring(pts)
            if d<0:
                prev=ring
                if ends:close(self,ring,sample(key,.22,.54),True)
            else:
                self.joinsection(prev,ring,key,start,.99)
                if ends:close(self,ring,sample(key,.65,.5))
                if self.far:
                    for i,j in zip(prev,ring):self.sharp.add(tuple(sorted((i,j))))
    def turned(self,key,at,profile,n=12,rot=None,cap=True):
        rot=rot or Matrix.Identity(3)
        last=None
        for i,(z,r) in enumerate(profile):
            ring=self.ring([V(at)+rot@(Z*z+radial(tau*j/n)*r) for j in range(n)])
            if last is not None:self.joinsection(last,ring,key,(i-1)/(len(profile)-1),i/(len(profile)-1))
            elif cap:close(self,ring,sample(key,.1,.5),True)
            last=ring
        if cap:close(self,last,sample(key,.8,.5))
    def pipe(self,key,points,r,n=6):
        pts=list(map(V,points));ref=X
        last=None
        for i,p in enumerate(pts):
            direction=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
            if abs(direction.dot(ref))>.98:ref=Y
            side=direction.cross(ref).normalized();ref=side.cross(direction)
            ring=self.ring([p+r*(ref*cos(tau*j/n)+side*sin(tau*j/n)) for j in range(n)])
            if last is not None:self.joinsection(last,ring,key,(i-1)/(len(pts)-1),i/(len(pts)-1))
            else:close(self,ring,sample(key,.32,.45),True)
            last=ring
        close(self,last,sample(key,.34,.47))
    def faceplate(self,key,center,width,height,reverse=False):
        h=height*.5*Z;w=width*.5*X*(-1 if reverse else 1);p=V(center)
        self.face(self.ring([p-h-w,p-h+w,p+h+w,p+h-w]),[sample(key,u,v) for u,v in [(0,0),(1,0),(1,1),(0,1)]])
    def fruit(self,key,p,rot):
        # Eight-sided profile, stem emerges from an inset at the crown.
        squash=key in ['squash','gourd']
        profile=[(-.052,.026),(-.029,.051),(.008,.049),(.044,.039),(.056,.013)] if squash else [
            (-.045,.022),(-.022,.045),(.018,.052),(.046,.033),(.038,.009)]
        self.turned(key,p,profile,7,rot)
        self.pipe('stem',[p+rot@(Z*(.052 if squash else .037)),p+rot@(X*.008+Z*(.078 if squash else .062))],.005,4)

def tilt(axis,angle):return Matrix.Rotation(math.radians(angle),3,axis)

def yardsign(far):
    m=Farm(far)
    m.board((0,.025,.46),(.065,.045,1.22),'worn',ends=not far)
    m.board((0,0,.86),(.68,.028,.44))
    m.faceplate('sign',(0,-.016,.86),.66,.42)
    m.faceplate('sign',(0,.016,.86),.66,.42,True)
    return m

def farmstand(far):
    m=Farm(far)
    for side in [-1,1]:
        m.board((side*1.18,-.56,.98),(.10,.10,2.46),'dark')
        m.board((side*1.18,.56,.86),(.10,.10,2.22),'dark')
        if not far:m.board((side*.99,-.56,1.85),(.07,.07,.55),'worn',tilt('Y',-side*43))
    roof=tilt('X',-11)
    m.board((0,-.04,2.12),(2.74,1.62,.09),'roof',roof)
    m.board((0,-.60,2.04),(2.44,.05,.24),'oak')
    m.faceplate('fresh',(0,-.627,2.04),1.79,.213)
    m.board((0,0,.30),(2.32,1.04,.05),'worn')
    count=1 if far else 6
    for i in range(count):
        m.board((0,(i+.5)*1.18/count-.59,.86),(2.46,1.18/count-.002,.07),'oak')
        m.board((0,-.53,.05+(i+.5)*.78/count),(2.36,.05,.78/count-.003),'worn')
        for s in [-1,1]:
            m.board((s*1.15,0,.05+(i+.5)*.78/count),(.05,1.1,.78/count-.003),'worn')
            if not far:m.turned('iron',(s*1.068,-.556,.05+(i+.5)*.78/count),[(0,.009),(.003,.007)],6,tilt('X',90))
    if not far:
        for side in [-1,1]:
            m.board(V((0,-.04,2.12))+roof@(Y*.787*side-Z*.042),(2.74,.047,.104),'dark',roof)
    for j,center in enumerate([(.82,-.12,.96),(.22,-.12,.96),(.52,.30,.95)]):
        q=tilt('X',14);p=V(center)
        def local(x,y,z):return p+q@V((x,y,z))
        m.board(center,(.52,.38,.04),'oak',q)
        for s in [-1,1]:
            m.board(local(s*.246,0,.094),(.026,.378,.174),'worn',q)
            if far:m.board(local(0,s*.18,.08),(.52,.025,.127),'oak',q)
            else:
                for h in [.045,.112]:m.board(local(0,s*.18,h),(.52,.019,.055),'oak',q)
                for k in [-1,1]:m.board(local(s*.224,k*.157,.09),(.026,.026,.17),'dark',q)
        if far:
            m.board(local(0,0,.139),(.44,.291,.12),['apple','green','squash'][j],q)
            continue
        m.board(local(0,0,.074),(.46,.319,.102),'worn',q)
        for a in range(2):
            for b in range(4):
                fruit=['apple','green' if (a+b)%2 else 'apple','gourd' if (a+b)%2 else 'squash'][j]
                m.fruit(fruit,local(-.165+.11*b,a*.13-.065,.17+m.rng.uniform(-.003,.006)),q@tilt('Y',m.rng.uniform(-16,16)))
    for j in range(5):
        x=-.22-.155*j;y=-.16 if j%2==0 else .06
        p=V((x,y,.896))
        if far:
            m.turned('cider',p,[(0,.061),(.214,.059),(.282,.024)],8)
            m.turned('cap',p,[(.282,.024),(.316,.024)],8)
            continue
        m.turned('cider',p,[(0,.054),(.014,.062),(.041,.062),(.195,.061),(.215,.059),(.238,.053),(.271,.025),(.291,.022)],16)
        m.turned('cap',p,[(.283,.025),(.31,.025),(.316,.022)],12)
        m.pipe('cider',[p+V((dx,0,z)) for dx,z in [(.046,.198),(.072,.22),(.072,.252),(.057,.276),(.021,.277)]],.009,6)
        for i in range(8):
            def wrap(u,z):return p+radial(-pi/2+1.75*(u-.5))*.063+Z*z
            corners=[(i/8,0),((i+1)/8,0),((i+1)/8,1),(i/8,1)]
            m.face(m.ring([wrap(u,.099+.048*v) for u,v in corners]),[sample('label',u,v) for u,v in corners])
    m.board((-.98,-.24,1),(.24,.20,.22),'dark')
    m.board((-.98,-.24,1.115),(.26,.22,.025),'oak')
    m.board((-.98,-.24,1.129),(.131,.018,.004),'slot')
    m.faceplate('pay',(-.98,-.341,1.01),.212,.065)
    return m


def wheelbarrow(far):
    m=Farm(far)
    hub=V((0,-.56,.21))
    n=10 if far else 24
    q=tilt('Y',90)
    profile=[(-.028,.142),(-.036,.20),(.034,.20),(.028,.142),(-.028,.142)] if far else [
        (-.026,.141),(-.039,.158),(-.04,.19),(-.025,.21),(.025,.21),(.04,.19),(.039,.158),(.026,.141),(-.026,.141)]
    m.turned('tire',hub,profile,n,q,False)
    if not far:
        m.turned('silver',hub,[(-.025,.147),(-.025,.126),(-.011,.106),(.011,.106),(.025,.126),(.025,.147)],20,q,False)
        m.turned('iron',hub,[(-.082,.026),(.082,.026)],12,q)
        for i in range(4):
            d=V((0,sin(i*pi/4),cos(i*pi/4)))*.12
            m.pipe('silver',[hub-d,hub+d],.008,4)
    for s in [-1,1]:
        m.pipe('oak',[(s*.07,-.56,.21),(s*.28,.72,.40)],.023,4 if far else 8)
        if not far:
            m.pipe('tire',[(s*.25,.54,.374),(s*.28,.72,.40)],.026,8)
            m.pipe('iron',[(s*.13,-.20,.26),(s*.16,-.20,.30)],.018,6)
        m.pipe('tray',[(s*.178,.10,.308),(s*.22,.26,.016),(s*.235,.32,.016),(s*.215,.36,.347)] if not far else
               [(s*.18,.2,.36),(s*.24,.29,.016)],.017,4)
    # One drawn steel shell with rounded corners, flared sides and rolled rim.
    last=None
    for k,(w,d,h) in enumerate([(.18,.25,.317),(.29,.375,.603),(.275,.36,.59),(.174,.24,.336)] if far else [
            (.168,.245,.312),(.19,.266,.327),(.217,.286,.365),(.296,.372,.594),(.307,.383,.604),
            (.304,.38,.613),(.292,.367,.611),(.284,.359,.598),(.207,.277,.374),(.18,.252,.333)]):
        points=[]
        for j in range(4 if far else 12):
            a=tau*(j+.5)/(4 if far else 12)
            x=w*math.copysign(abs(cos(a))**.32,cos(a))
            y=d*math.copysign(abs(sin(a))**.32,sin(a))
            points.append((x,y-.04,h+y*.14))
        ring=m.ring(points)
        if last is None:close(m,ring,sample('tray',.5,.5),True)
        else:m.joinsection(last,ring,'tray',k*.09,(k+1)*.09)
        last=ring
    close(m,last,sample('tray',.5,.5))
    if not far:
        for x,y,r,key in [(-.087,.10,.105,'squash'),(.099,-.017,.089,'gourd'),(-.052,-.154,.083,'squash')]:
            p=V((x,y,.351+y*.14+r*.82))
            m.turned(key,p,[(-.8*r,.39*r),(-.53*r,.86*r),(.02*r,r),(.69*r,.82*r),(.81*r,.22*r)],10)
            m.pipe('stem',[p+Z*.70*r,p+Z*r+X*.019],.009,5)
    return m

if __name__=='__main__':
    farm_atlas()
    for name in args[1:]:
        bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
        objs=[globals()[name.lower()](i).object(name+'_LOD'+str(i)) for i in range(2)]
        export(name,objs);render(name,objs)
