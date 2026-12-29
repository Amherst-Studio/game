"""After letter.ps1, Blender -b --factory-startup -t 3 -P market.py -- WORK MarketApples MarketBread MarketFlowers Parcel"""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
import farm
from farm import Farm, tilt, X, Y, Z, radial
from town import *

def market_atlas():
    rng=np.random.default_rng(323)
    letters=source('chalk')
    grain=source('grain')
    base=np.full((1024,1024,3),88,'u1')
    norm=np.zeros_like(base);norm[:]=[128,128,254]
    mask=np.zeros((1024,1024,4),'u1');mask[:]=[0,244,0,63]
    def fill(key,x,y,w,h,color,relief,metal=0,gloss=64):
        farm.regions[key]=(2*x,2*y,2*w,2*h)
        r=np.s_[y:y+h,x:x+w]
        base[r]=(color.clip(30,230)//4*4).clip(30,230)
        dy,dx=np.gradient(relief)
        norm[r]=np.stack([128-88*dx,128-88*dy,dx*0+251],2).clip(0,255)
        mask[r]=[metal,245,0,gloss]
    for i,tone in enumerate([[42,101,84],[155,59,46],[204,143,67],[211,196,162]]):
        y,x=np.indices((256,256))
        t=rng.normal(0,3,x.shape)+2*((y%2)+(x%2))+5*np.sin(x*.072+np.sin(y*.024))
        t+=np.where((x<7)|(x>248),-18,0)+np.where(((x==9)|(x==246))&(y%6<4),21,0)
        t+=np.where((y<10)|(y>245),-10,0)
        fill('cloth'+str(i),i*256,768,256,256,tone+t[:,:,None],t*.012)
    for i in range(3):
        y,x=np.indices((128,256));t=rng.normal(0,5,x.shape)
        a=letters[384:512,256*i:256*(i+1)]*rng.uniform(.73,1.1,x.shape)
        a+=.7*(np.minimum.reduce([x,y,255-x,127-y])==6)
        fill('board'+str(i),256*i,384,256,128,[45,55,52]+(t+a*159)[:,:,None],t*.005)
    y,x=np.indices((256,1024))
    t=(grain[y%512,x%512]-.5)*100+5*np.sin(y*.15)+rng.normal(0,3,x.shape)
    fill('oak',0,512,1024,256,[151,105,66]+t[:,:,None],t*.012)
    y,x=np.indices((128,256));t=rng.normal(0,2,x.shape)
    t-=128*((x>23)&(x<220)&(y<51)&(y>12)&(rng.random(256)[x]>.47))
    for k in [80,93,105]:t-=99*((x>30)&(x<rng.integers(113,217))&(abs(y-k)<2))
    fill('label',768,384,256,128,[212,203,181]+t[:,:,None],t*.0005)
    for i,(key,tone) in enumerate(dict(steel=[150,157,157],iron=[56,60,54],apple=[171,50,38],pear=[156,161,61],
            bread=[177,103,51],honey=[152,83,33],cap=[183,141,76],paper=[199,179,149],stem=[70,84,49],
            petals=[218,156,57],rose=[177,64,59],bucket=[115,132,127],box=[158,120,82],tape=[186,144,92],
            leaf=[75,111,60],center=[76,54,37]).items()):
        y,x=np.indices((128,128));t=rng.normal(0,5,x.shape)
        metal=key in ['steel','iron','cap','bucket']
        if metal:t+=9*np.sin(y*.12)+12*np.cos(y*.3)+14*(x<10)
        if key=='bread':
            score=(abs((x+y*.32)%25-12)<3)&(y>14)&(y<75)
            t+=27*np.sin(x*.024)+score*47+rng.normal(0,8,x.shape)
        if key in ['apple','pear','honey']:t+=np.cos(y*.12)*13+11*np.sin(x*.042)
        if key in ['box','tape']:t+=3*(y%3)-16*(x<6)-17*(y>119)
        if key=='paper':t-=75*((x%31<3)&(y<92))
        fill(key,i%8*128,i//8*128,128,128,tone+t[:,:,None],t*.006,152 if metal else 0,
             161 if metal or key in ['honey','tape','apple'] else 66)
    for s,a in [('Base',base),('Normal',norm),('Mask',mask)]:png(out/('Market_'+s+'.png'),a)

def patch(m,key,a,b,c,d):
    m.face(m.ring([a,b,c,d]),[farm.sample(key,u,v) for u,v in [(0,0),(1,0),(1,1),(0,1)]])

def parcel(far):
    m=Farm(far)
    m.board((0,0,.117),(.34,.275,.234),'box')
    for face in [0,9 if not far else 5]:
        # Project the exposed end grain of the carton over its whole patch.
        start=sum(map(len,m.f[:face]))
        for i,v in enumerate(m.f[face]):
            _,y,z=m.v[v]
            m.uv[start+i]=farm.sample('box',.5+y/.275,z/.234)
    m.board((0,0,.117),(.052,.278,.238),'tape')
    p=V((.091,0,.235));x=.047*X;y=.063*Y
    patch(m,'label',p-x-y,p+x-y,p+x+y,p-x+y)
    if not far:
        for s in [-1,1]:
            m.board((s*.108,0,.2342),(.122,.002,.001),'center')
            patch(m,'box',(-.026,s*.1394,.15),(.026,s*.1394,.15),(.026,s*.1394,.152),(-.026,s*.1394,.152))
    return m

def tent(far,style):
    m=Farm(far)
    cloth='cloth'+str(style)
    for s in [-1,1]:
        for d in [-1,1]:
            x=s*1.15;y=d*.77
            m.board((x,y,1),(.041,.041,2.28),'steel',ends=False)
            if not far:
                m.board((x,y,1.987),(.071,.068,.128),'iron')
                m.board((x,y,.86),(.055,.055,.067),'iron')
                m.board((x,y,.019),(.098,.09,.038),'iron')
                m.board((x*.94,y,1.9),(.036,.036,.404),'steel',tilt('Y',-s*35))
        m.board((0,s*.77,2.081),(2.34,.052,.056),'iron',ends=False)
        if not far:
            m.board((s*1.15,0,2.083),(.044,1.71,.048),'iron')
            for d in [-1,1]:
                m.board((s*1.15,d*.45,2.252),(.036,1,.041),'steel',tilt('X',-d*19))
        for d in [-1,1]:
            m.board((s*.89,-.42,.401),(.032,.053,.934),'steel',tilt('X',d*30),ends=False)
        m.board((s*.89,-.42,.021),(.05,.61,.042),'iron')
    m.board((0,-.42,.808),(2.25,.65,.056),'oak')
    # Sewn panels share hems. Each half falls slightly between ridge and eaves.
    n=1 if far else 4
    for i in range(7):
        key=cloth if i%2==0 else 'cloth3'
        for d in [-1,1]:
            def roof(u,v):
                return V((-.38*3.5+.38*(i+u),d*v*1.015,2.47-.35*v-.046*sin(pi*v)-.012*sin(pi*u)))
            for j in range(n):
                l=j/n;r=(j+1)/n
                for k in range(1 if far else 3):
                    v=k/(1 if far else 3);w=(k+1)/(1 if far else 3)
                    patch(m,key,roof(l,v),roof(r,v),roof(r,w),roof(l,w))
                a=roof(l,1);b=roof(r,1)
                patch(m,key,a-Z*(.152+.052*sin(pi*l)),b-Z*(.152+.052*sin(pi*r)),b,a)
    for s in [-1,1]:
        a=X*(s*1.328)+Z*2.119
        m.face(m.ring([a-Y*1.015,a+Y*1.015,a+Z*.35]),[farm.sample(cloth,u,v) for u,v in [(0,0),(1,0),(.5,1)]])
        for j in range(6):
            p=a+Y*((j-3)*.338);q=p+Y*.338
            patch(m,cloth if j%2==0 else 'cloth3',p-.165*Z,q-.165*Z,q,p)
    # Tablecloth, with a loose hem and an uneven drape at each end.
    patch(m,'cloth3',(-1.124,-.75,.84),(1.124,-.75,.84),(1.124,-.09,.84),(-1.124,-.09,.84))
    steps=4 if far else 32
    def skirt(i,t):
        u=i/steps
        return (-1.124+2.248*u,-.75-t*(.012+.019*sin(u*81)),.84-t*(.46+.014*sin(17*u)+.04*abs(2*u-1)**6))
    for i in range(steps):patch(m,cloth,skirt(i,1),skirt(i+1,1),skirt(i+1,0),skirt(i,0))
    for s in [-1,1]:
        x=1.124*s
        patch(m,cloth,(x,-.75,.339),(x,-.09,.418),(x,-.09,.84),(x,-.75,.84))
    # Small price board on two clipped legs.
    p=V((.84,-.596,1.025))
    m.board(p,(.455,.025,.259),'oak')
    m.faceplate('board'+str(style),p-.014*Y,.424,.227)
    for s in [-1,1]:m.board(p+s*X*.166-Z*.093+Y*.042,(.022,.026,.196),'oak',tilt('X',19),False)
    return m

def market(far,style):
    m=tent(far,style)
    if style==2 and not far:
        for x,y in [(.711,-.262),(.853,-.295),(.989,-.256),(.78,-.41),(.923,-.41)]:
            q=V((x,y,.84))
            m.turned('honey',q,[(0,.049),(.017,.062),(.185,.061),(.211,.045)],14)
            m.turned('cap',q,[(.208,.05),(.232,.05)],14)
            m.turned('paper',q,[(.064,.063),(.141,.063)],14,cap=False)
    for j,x in enumerate([-.786,-.225,.335]):
        p=V((x,-.405,.844))
        if far:
            if style==2:
                m.turned('bucket',p,[(0,.108),(.30,.14)],8)
                m.turned('petals' if j%2 else 'rose',p,[(.27,.078),(.441,.217),(.55,.077)],8)
            else:
                m.board(p+Z*.074,(.521,.472,.148),'oak')
                m.board(p+Z*.19,(.457,.401,.101),['apple','pear','apple'][j] if style==0 else 'honey' if j else 'bread')
            continue
        if style==2:
            m.turned('bucket',p,[(0,.103),(.014,.115),(.28,.148),(.292,.159),(.303,.148),(.28,.139)],20)
            for k in range(12):
                off=radial(tau*k/8+.45*j)*.132 if k<8 else radial(tau*k/4)*.055
                center=p+off+Z*(.50+m.rng.uniform(-.036,.029) if k<8 else .56)
                m.pipe('stem',[p+off*.46+Z*.25,center],.005,4)
                for side in [-1,1]:
                    end=center+radial(k*5)*side*.106-Z*.06
                    a=center-Z*.139;b=(a+end)*.5;w=radial(k*5+pi/2)*.031
                    patch(m,'leaf',a,b+w,end,b-w)
                normal=(Z*.7+off*9-Y*.5).normalized()
                u=normal.cross(X).normalized();v=normal.cross(u)
                def petal(a):return cos(a)*u+sin(a)*v
                for i in range(7):
                    d=petal(tau*i/7)
                    e=petal(tau*i/7+pi/2)*.022
                    q=center+d*.064+normal*.013
                    patch(m,'petals' if j==1 or k%4==1 else 'rose',center,q-e,q+d*.013,q+e)
                ring=m.ring([center+petal(tau*i/7)*.024+normal*.01 for i in range(7)])
                close(m,ring,farm.sample('center',.5,.5))
            continue
        m.board(p+Z*.055,(.486,.43,.097),'oak')
        for s in [-1,1]:
            m.board(p+X*.251*s+Z*.086,(.022,.453,.172),'oak')
            for h in [.039,.117]:m.board(p+Y*.22*s+Z*h,(.49,.019,.065),'oak')
        if style==0:
            for k in range(8):
                q=p+X*((k%4-1.5)*.113)+Y*((k//4-.5)*.158)+Z*.157
                rot=tilt('Y',m.rng.uniform(-19,19))
                if j==1:
                    m.turned('pear',q,[(-.054,.022),(-.026,.05),(.004,.05),(.048,.024),(.076,.014)],7,rot)
                    m.pipe('stem',[q+rot@(Z*.07),q+rot@(Z*.099+X*.009)],.004,4)
                else:m.fruit('apple',q,rot)
        elif j==0:
            for k in range(5):
                m.turned('bread',p+X*((k-2)*.084)+Z*.205,[(-.214,.018),(-.185,.045),(0,.049),(.183,.045),(.213,.016)],12,tilt('X',69+k*2)@tilt('Z',82))
        else:
            for k in range(6):
                q=p+X*((k%3-1)*.135)+Y*((k//3-.5)*.162)+Z*.106
                m.turned('honey',q,[(0,.045),(.016,.057),(.144,.058),(.161,.046)],10)
                m.turned('cap',q,[(.16,.052),(.183,.052)],10)
                m.turned('paper',q,[(.064,.059),(.126,.059)],10,cap=False)
    return m

if __name__=='__main__':
    market_atlas()
    for name in args[1:]:
        bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
        objs=[]
        for lod in range(2):
            m=parcel(lod) if name=='Parcel' else market(lod,['MarketApples','MarketBread','MarketFlowers'].index(name))
            objs.append(m.object(name+'_LOD'+str(lod)))
        export(name,objs);render(name,objs)
