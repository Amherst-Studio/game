"""Blender -b --factory-startup -t 3 -P autumn.py -- WORK CornStalks HaySquare MumGold MumRust MumPurple Wreath"""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).parent))
from town import *

# The lower half is reserved for the game's pumpkin, scarecrow and sign painter.
def atlas():
    rng=np.random.default_rng(217)
    base=np.zeros((1024,1024,4),'u1');base[:]=[90,70,48,255]
    normal=np.zeros((1024,1024,3),'u1');normal[:]=[128,128,255]
    mask=np.zeros_like(base);mask[:]=[0,246,0,67]
    def put(region,rgb,alpha,height):
        dy,dx=np.gradient(height)
        normal[region]=np.stack([128-115*dx,128-115*dy,dx*0+250],2).clip(0,255)
        base[region][:,:,:3]=rgb.clip(30,230)
        base[region][:,:,3]=np.where(alpha,255,0)
    y,x=np.indices((256,512))
    grain=source('grain')
    hay=np.zeros_like(y,dtype='f')
    for i in range(5500):
        u,v=rng.integers(512),rng.integers(256)
        d=np.arange(rng.integers(9,83))
        row=(v+d*rng.normal(0,.27)+.8*np.sin(d*.09)).astype(int)%256
        col=(u+d)%512
        hay[row,col]=rng.normal(-11,23)
        hay[(row+1)%256,col]=hay[row,col]+24
    hay+=rng.normal(0,6,y.shape)+9*np.sin(x*.1)
    put(np.s_[512:768,:512],np.array([169,130,68])+hay[:,:,None],True,hay*.013)
    y,x=np.indices((128,128));u=x/127;v=y/127
    X=u*2-1;Y=v*2-1;angle=np.arctan2(Y,X);r=np.hypot(X,Y)
    palette=[(185,149,87),(180,151,89),(187,145,78),(104,68,39),
             (203,139,50),(134,65,42),(183,94,50),(121,84,42),
             (208,152,54),(143,72,43),(123,70,106),(57,79,39),
             (81,100,46),(146,78,53),(117,44,42),(84,59,41),
             (167,60,39),(204,117,42),(190,147,44),(113,115,48),
             (154,43,36),(98,66,48),(163,130,78),(188,144,70)]
    for i,c in enumerate(palette):
        noise=rng.normal(size=x.shape)
        tone=noise*6
        a=np.ones_like(x,dtype=bool)
        if i in (0,1,2,3,7,15,21,22,23):
            tone+=128*(grain[(y+136*i)%512,(x*3)%512]-.5)
        if i==1:
            a=abs(Y)<(.13+.75*np.sin(pi*u)**.68)*(1-.5*u)
            tone+=24*np.exp(-Y*Y*340)-20*abs(Y)+8*np.sin(49*Y+4*u)
            a&=~((np.sin(u*37)>.98)&(Y>.29))
        if i==2:
            a=abs(Y)<.038
            for j in range(24):
                t=.08+j*.037
                a|=(abs(Y-(-1)**j*(u-t)*(1.4+.8*sin(j*7)))<.026)&(u>t)&(u<t+.23*(1-t)+.024)
        if i in [4,5,6]:
            xx=x/6;yy=(y+x*.05)/9
            g=np.hypot(xx%1-.5,yy%1-.5)
            tone+=34-96*g+rng.normal(0,24,(24,24))[yy.astype(int),xx.astype(int)]
            tone+=np.exp(-((g-.27)/.08)**2)*24
        if i in [8,9,10]:
            a=r<.81+.07*np.cos(angle*22)+.04*np.sin(15*angle)
            tone+=-44*r-24*np.cos(22*r+np.sin(angle*19)*2.5)+noise*2+7
            for ring,n in enumerate([8,14,20,25]):
                phi=angle*n+ring*1.61
                blade=(r-.13-ring*.174-.090*np.cos(phi)-.036*np.sin(angle*6+ring))
                tone+=np.exp(-blade**2*1100)*52-14*np.sin(phi+1)*np.exp(-blade**2*48)
            tone+=np.where(r<.17,noise*19-47,0)
        if i in [11,12]:
            tone+=14*np.cos(x*.23+np.sin(y*.23)*3)+12*np.sin(y*.52)
            if i==12:
                a=abs(Y)<np.sin(pi*u)*(.73+.13*np.sin(x*1.1))
                tone+=24*np.cos(Y*25+abs(X)*12)
        if i==13:tone+=13*np.sin(10*u)+8*np.cos(19*v)+20*(v-.6)
        if i==14:tone+=24*np.sin(12*Y)+14*np.sin(6*Y+4*X)+12*np.sin(y*2)
        if i in [16,17,18,19]:
            t=angle-pi/2
            length=.66+.208*np.cos(5*t)+.052*np.cos(10*t)+.044*np.cos(39*t)
            a=(r<length)&(Y>-.57+abs(X)*.12)
            a|=(abs(X)<.027)&(Y<0)
            tone+=27*np.exp(-np.square(np.sin(2.5*t)*r*56))+13*np.sin(34*r+np.sin(t*5)*9)+18*X
        if i==20:
            a=r<.89
            tone+=32-82*r*r+93*np.exp(-((X+.26)**2+(Y-.36)**2)*44)
        if i==23:
            a=np.zeros_like(x,dtype=bool)
            for j in range(46):
                a|=(np.abs(Y-rng.uniform(-.9,.9)-rng.uniform(-.44,.44)*X)<rng.uniform(.006,.021))&(u<rng.uniform(.4,1))
        col=i%4+4 if i<8 else i%8
        row=4+i//4 if i<8 else 5+i//8
        put(np.s_[row*128:(row+1)*128,col*128:(col+1)*128],np.array(c)+tone[:,:,None],a,tone*.009)
    for suffix,img in [('Base',base),('Normal',normal),('Mask',mask)]:png(out/('CornStalks_'+suffix+'.png'),img)

def uv(tile,u,v):
    if tile==-1:return (.009+.48*u,.51+.23*v)
    col=tile%4+4 if tile<8 else tile%8
    row=4+tile//4 if tile<8 else 5+tile//8
    return ((col+.03+u*.94)/8,(row+.03+v*.94)/8)

Z=V((0,0,1));X=V((1,0,0));Y=V((0,1,0))
def radial(t):return X*cos(t)+Y*sin(t)
class Plant(Mesh):
    def strip(self,tile,centers,wide):
        if isinstance(wide,V):wide=[wide]*len(centers)
        rings=[self.ring([p-w,p+w]) for p,w in zip(centers,wide)]
        for j in range(len(rings)-1):
            self.face(rings[j]+rings[j+1][::-1],[uv(tile,a/(len(rings)-1),b) for a,b in [(j,0),(j,1),(j+1,1),(j+1,0)]])
    def card(self,tile,p,along,wide):
        self.strip(tile,[p-along,p+along],wide)
    def tube(self,tile,centers,radii,n,cap=False,ref=X):
        last=None
        for i,at in enumerate(centers):
            tangent=(centers[min(i+1,len(centers)-1)]-centers[max(i-1,0)]).normalized()
            side=tangent.cross(ref).normalized();across=side.cross(tangent)
            ring=self.ring([at+radii[i]*(cos(tau*j/n)*across+sin(tau*j/n)*side) for j in range(n)])
            if last:
                for j in range(n):
                    k=(j+1)%n
                    self.face([last[j],last[k],ring[k],ring[j]],[uv(tile,a/(len(centers)-1),b/n) for a,b in [(i-1,j),(i-1,j+1),(i,j+1),(i,j)]])
            elif cap:close(self,ring,uv(tile,.1,.5),True)
            last=ring
        if cap:close(self,last,uv(tile,.9,.5))

def cornstalks(far):
    m=Plant();rng=np.random.default_rng(320)
    for i in range(8 if far else 16):
        a=i*2.39996;r=radial(a);s=radial(a+pi/2)
        h=rng.uniform(1.36,1.77)
        foot=r*rng.uniform(.13,.244);waist=r*.072+Z*.81;tip=r*rng.uniform(.17,.305)+Z*h
        m.tube(0,[foot,waist,tip],[.016,.012,.006],3 if far else 4)
        for j in range(2 if far else 6):
            angle=a+j*2.37
            d=radial(angle);side=radial(angle+pi/2)
            start=waist.lerp(tip,.09+(j%4)*.213) if j<4 else foot.lerp(waist,.45 if j==4 else .76)
            t=rng.uniform(.76,1.18)
            mid=start+d*(.17*t)+Z*.135
            end=mid+d*(.135*t)-Z*rng.uniform(.145,.35)
            if far:m.strip(1,[start,mid,end],side*.069)
            else:m.strip(1,[start,start.lerp(mid,.5)+Z*.029,mid,mid.lerp(end,.55)+d*.041+Z*.043,end],
                    [side*.03,side*.053,side*.048+Z*.02,side*.045-Z*.015,side*.023])
        for j in range(1 if far else 2):
            m.strip(2,[tip-Z*.035,tip+Z*.152+r*.027],(s if j==0 else r)*.085)
    if not far:
        for j in range(2):
            z=.75+.072*j
            m.tube(7,[Z*z,Z*(z+.008),Z*(z+.028),Z*(z+.034)],[.104,.108,.108,.104],18)
        for j in range(3):
            a=(j-1)*.83-pi/2;d=radial(a);side=radial(a+pi/2)
            p=d*.093+Z*.818
            m.tube(4+j,[p,p+d*.026+Z*.037,p+d*.042+Z*.15,p+d*.046+Z*.192,p+d*.046+Z*.2],
                [.013,.034,.028,.014,.004],9,True)
            for sign in [-1,1]:m.strip(1,[p,p+side*sign*.049+Z*.068,p+side*sign*.086+Z*.119],d*.032)
    else:m.tube(7,[Z*.745,Z*.84],[.108,.108],8)
    # Preserve the measured maximum clearance either side of the old kerbside bundle.
    size=np.max(np.abs(m.v),axis=0)
    m.v=[(x*.4874/size[0],y*.5615/size[1],max(0,z*1.9/size[2])) for x,y,z in m.v]
    return m

def mum(far,color):
    m=Plant()
    prof=[(0,.113),(.20,.153),(.24,.168)] if far else [(0,.107),(.009,.114),(.035,.116),(.196,.155),
        (.201,.165),(.207,.168),(.238,.168),(.244,.163),(.245,.15),(.225,.144)]
    m.tube(13,[Z*z for z,r in prof],[r for z,r in prof],8 if far else 20,True)
    m.tube(11,[Z*z for z in [.215,.275,.365,.431,.469]],[.137,.218,.212,.16,.062],6 if far else 16)
    count=26 if far else 120
    for i in range(count):
        a=i*2.399963+.055*sin(i*42);d=radial(a);side=radial(a+pi/2);f=(i+.5)/count
        t=math.acos(1-1.17*f)
        p=d*(.218+.006*sin(i*7))*sin(t)+Z*(.308+.17*cos(t)+.006*sin(i*17))
        up=Z*sin(t)-d*cos(t);rot=sin(i*112)*2
        size=.073 if far else .026+.013*(.5+.5*cos(i*87))
        m.card(color,p,(side*cos(rot)+up*sin(rot))*size,(up*cos(rot)-side*sin(rot))*size)
        if not far:
            m.strip(11,[p-d*.042*sin(t)-Z*.045*cos(t),p],side*.008)
            m.card(12,p-d*.017-Z*.017,up*.037+side*.025,side*.028)
            if i%3==0:m.card(12,p-Z*.054,d*.032+Z*.014,side*.042)
    return m

def mumgold(far):return mum(far,8)
def mumrust(far):return mum(far,9)
def mumpurple(far):return mum(far,10)


def haysquare(far):
    m=Plant();rng=np.random.default_rng(88)
    loop=[(-.206,.006),(.206,.006),(.229,.032),(.229,.408),(.206,.432),(-.206,.432),(-.229,.408),(-.229,.032)]
    rings=[-.47,-.445,.445,.47] if far else [-.47,-.454,-.424,-.34,-.27,-.257,-.243,-.23,-.14,0,.14,.23,.243,.257,.27,.34,.424,.454,.47]
    prev=None
    for x in rings:
        r=.91 if abs(x)==.47 else .948 if abs(abs(x)-.25)<.01 else 1
        ring=m.ring([(x,y*r+rng.uniform(-.004,.004),.22+(z-.22)*r+rng.uniform(-.004,.004)) for y,z in loop])
        if prev:
            for j in range(8):
                k=(j+1)%8
                def point(x,j):return uv(-1,x+.5,(.5+loop[j][0]*1.9) if j in [0,1,4,5] else loop[j][1]*2.15)
                m.face([prev[j],prev[k],ring[k],ring[j]],[point(old,j),point(old,k),point(x,k),point(x,j)])
        else:m.face(ring[::-1],[uv(-1,y+.5,z*2) for y,z in loop[::-1]])
        prev,old=ring,x
    m.face(prev,[uv(-1,y+.5,z*2) for y,z in loop])
    if not far:
        for x in [-.25,.25]:
            m.strip(7,[V((x,y*.982,.22+(z-.22)*.982)) for y,z in loop+loop[:1]],X*.006)
        for i in range(222):
            d=1 if i%2==0 else -1
            x=rng.uniform(-.434,.434);z=rng.uniform(.015,.426)
            p=V((x,d*.226,z));along=(X*rng.choice([-1,1])+Y*.21*d+Z*rng.uniform(-.51,.51))*.045
            if i%4==1:
                p=V((x,rng.uniform(-.206,.206),.427));along=X*.045+Z*.012
                m.card(23,p,along,Y*.025)
            else:m.card(23,p,along,Z*.018)
    v=np.array(m.v)
    m.v=list((v-v.min(0))/np.ptp(v,axis=0)*[.94,.48,.44]-[.47,.24,0])
    return m

def wreath(far):
    m=Plant();rng=np.random.default_rng(29)
    def outward(a):return X*cos(a)+Z*sin(a)
    for j in range(1 if far else 4):
        pts=[]
        n=10 if far else 23
        for i in range(n+1):
            a=tau*i/n
            pts.append(Z*.30+outward(a)*(.218+(.0 if far else .024*cos(5*a+1.57*j)))+Y*.021*sin(5*a+1.57*j))
        m.tube(15,pts,[.047 if far else .022]*(n+1),3 if far else 4,ref=Y)
    for i in range(19 if far else 122):
        a=i*2.39996;d=outward(a);side=outward(a+pi/2)
        p=Z*.3+d*rng.uniform(.188,.25)-Y*rng.uniform(.024,.052)
        t=rng.uniform(-1.4,1.4)
        size=.082 if far else rng.uniform(.034,.063)
        m.card(16+(i*7)%4,p,(d*cos(t)-side*sin(t)+Y*.36)*size,(d*sin(t)+side*cos(t)-Y*.47)*size)
        if not far and i%6==0:
            for j in range(3):m.card(20,p-Y*.014+outward(tau*j/3)*.011,X*.011+Y*.006,Z*.011+Y*.003)
    knot=Z*.094-Y*.067
    for sign in [-1,1]:
        d=X*sign
        if far:
            m.card(14,knot+d*.048,d*.056,Z*.028)
            m.card(14,knot+d*.028-Z*.06,Z*.078,d*.018)
            continue
        m.strip(14,[knot,knot+d*.05+Z*.017-Y*.031,knot+d*.094+Z*.026-Y*.022,knot+d*.097+Z*.024+Y*.016,
                    knot+d*.05+Y*.028,knot+Y*.012],[Z*.014,Z*.032,Z*.039,Z*.034,Z*.027,Z*.01])
        m.strip(14,[knot,knot+d*.024-Z*.039+Y*.016,knot+d*.033-Z*.08,knot+d*.059-Z*.137-Y*.008],d*.02)
    m.tube(14,[knot-X*.019,knot+X*.019],[.024,.024],4 if far else 8,True,Z)
    v=np.array(m.v)
    m.v=list((v-v.min(0))/np.ptp(v,axis=0)*[.60,.126,.60]-[.30,.046,0])
    return m

def build(name):
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
    objs=[globals()[name.lower()](i).object(name+'_LOD'+str(i)) for i in range(2)]
    export(name,objs)
    render(name,objs)
if __name__=='__main__':
    atlas()
    for name in args[1:]:build(name)
