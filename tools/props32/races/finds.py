import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from maps import N,work,base,normal,mask,noise,paint,gray,read,png,patch,rng,np
import math
from math import cos,sin,pi,tau
from mathutils import Vector as V,Euler
from model import tiles,disk,loft,beam,tube,points,face,export,uniform

# One 1024 atlas. The extra mapped emission is confined to polished trim and a single glint.
emit=np.zeros((1024,1024,3),np.uint8)
for i,(key,rgb,mt,gloss) in enumerate([
 ('tin',[155,47,37],95,163),('steel',[173,166,145],205,161),
 ('rubber',[43,39,34],8,80),('brass',[202,147,64],205,176),
 ('copper',[151,85,53],194,138),('wood',[93,54,38],4,123),
 ('breast',[108,65,44],3,82),('head',[35,81,73],8,135),
 ('feather',[136,127,105],6,95),('beak',[195,147,52],0,103),
 ('ivory',[209,200,181],0,109),('glass',[35,58,64],149,225),
 ('rim',[212,168,84],149,194),('spark',[223,213,185],90,199),
 ('wing',[53,63,81],1,105),('dark',[50,46,41],10,50)]):
    X=i%4*256;Y=i//4*256
    tiles[key]=(X*2,Y*2,512,512)
    x,y,w,h,rect,fine,cloud,photo=patch(X,Y,256,256,'grain' if mt<20 else 'concrete')
    d=cloud*7+photo*6+fine*2
    if key in ['feather','wing','breast','wood','head']:d+=noise(39,2)*8+np.sin(y*.77+np.sin(x*.075)*2)*6
    if key=='rubber':d+=7*np.sin(y*.87)*np.sin(x*.87)
    dist=np.minimum.reduce([x,y,w-x,h-y])
    color=rgb+gray(d)
    if key=='tin':
        color[(dist<12+cloud*4)&(fine>-.1)]=[173,159,145]
        color[(abs(y-32)<4)|(abs(y-221)<4)]=[213,192,154]
    if key=='copper':
        oxide=np.clip(cloud-.65+.38*photo,0,1)
        color=color*gray(1-oxide)+gray(oxide)*[69,122,103]
        mt=190*(1-oxide)
    if key=='brass':color+=gray(2*np.sin(y*.714)+17*np.cos(x*.026))
    if key in ['spark','rim']:emit[rect]=226 if key=='spark' else 34
    paint(color,d*.013,gloss+cloud*6,mt)
for key,a in [('Base',base),('Mask',mask),('Normal',normal),('Glow',emit)]:
    png('Finds_'+key,a[:1024,:1024])

def glint(x,y,z):
    size=.48 if z>.18 else .77
    for a in [0,pi/2]:
        pts=[(x+size*t*cos(a),y+size*t*sin(a),z+size*h) for t,h in [(0,.019),(-.004,.004),(-.016,0),(-.004,-.004),(0,-.019),(.004,-.004),(.016,0),(.004,.004)]]
        face(points(pts),'spark',[(.5+t,.5+h) for t,_,h in pts])

def turn(x,y,profile,key,n=24,axis=False):
    n=8 if far else n
    xy=disk(n)
    def p(z,r,u,v):return (z,x+u*r,y+v*r) if axis else (x+u*r,y+v*r,z)
    loft([[p(z,r,u,v) for u,v in xy] for z,r in profile],key,key,
         [(.5+u*.49,.5+v*.49) for u,v in xy],[i/n for i in range(n+1)],smooth=True)

def lunch():
    def shell(z0,z1,r,key):
        xy=[]
        for i in range(4):
            a=pi/2*i
            for j in range(2 if far else 6):
                b=a+pi/2*j/(1 if far else 5)
                xy.append(((.173-r)*cos(a+pi*.25)*1.414+r*cos(b),(.074-r)*sin(a+pi*.25)*1.414+r*sin(b)))
        lobes=[(z0,1),(z1,1)] if far else [(z0,.978),(z0+.004,1),(z1-.004,1),(z1,.978)]
        loft([[(x*k,y*k,z) for x,y in xy] for z,k in lobes],key,key,[(.5+x*2.78,.5+y*6.4) for x,y in xy])
    shell(0,.157,.023,'tin')
    shell(.158,.213,.019,'tin')
    if not far:
        for z in [.008,.157,.203]:
            beam((0,0,z),(.351,.151,.009),'rim' if z==.157 else 'steel')
    for s in [-1,1]:
        beam((s*.064,0,.234),(.015,.024,.047),'steel',simple=far)
        if not far:
            beam((s*.108,.078,.157),(.027,.011,.052),'steel')
            beam((s*.108,.085,.161),(.018,.006,.028),'rubber',simple=True)
            beam((s*.108,.089,.153),(.023,.005,.009),'rim',simple=True)
    beam((0,0,.262),(.155,.039,.027),'rubber')
    glint(-.111,.092,.163)

def bell():
    if far:
        turn(0,0,[(.019,.131),(.11,.079),(.193,.048),(.224,.02),(.405,.029)],'brass')
    else:
        xy=disk(20)
        # Open skirt with an inner wall and a cast lip.
        profile=[(.18,.01),(.136,.057),(.055,.093),(.012,.125),(.014,.133),(.023,.133),(.029,.123),(.033,.118),(.078,.09),(.132,.074),(.169,.065),(.191,.042),(.196,.023)]
        loft([[(u*r,v*r,z) for u,v in xy] for z,r in profile],'brass',None,[],[j/20 for j in range(21)],smooth=True)
        turn(0,0,[(.029,.124),(.035,.121)],'rim',20)
        turn(0,0,[(.196,.031),(.207,.032),(.218,.02),(.239,.018),(.31,.026),(.357,.035),(.382,.029),(.392,.037),(.41,.017)],'wood',20)
        turn(0,0,[(.194,.03),(.215,.031)],'brass',20)
        turn(0,0,[(.001,.008),(.022,.02),(.05,.01),(.15,.005)],'rubber',20)
    glint(.043,.11,.036)

def scope():
    def sleeve(x0,x1,r,key):
        turn(0,.064,[(x0,r),(x1,r)] if far else [(x0,r*.93),(x0+.002,r),(x1-.002,r),(x1,.93*r)],key,20,True)
    if far:
        turn(0,.064,[(-.23,.023),(-.039,.036),(-.038,.054),(.226,.06)],'brass',8,True)
        sleeve(.226,.228,.048,'glass')
    else:
        sleeve(-.227,-.138,.022,'brass')
        sleeve(-.14,-.038,.033,'brass')
        sleeve(-.042,.204,.052,'wood')
        sleeve(.164,.225,.061,'brass')
        turn(0,.064,[(.225,.051),(.227,.046)],'glass',20,True)
        sleeve(-.233,-.211,.03,'rubber')
        for x,r,key in [(-.143,.035,'rim'),(-.049,.053,'brass'),(.13,.055,'brass'),(.214,.063,'rim')]:
            turn(0,.064,[(x,r),(x+.011,r)],key,20,True)
    glint(.218,.06,.092)

def duck():
    def hull(profile,key,n=20):
        n=6 if far else 18
        xy=disk(n)
        loft([[(x,y*u,h+z*v) for u,v in xy] for x,y,z,h in profile],key,key,
            [(.5+.48*u,.5+.48*v) for u,v in xy],[i/n for i in range(n+1)],smooth=True)
    body=[(-.223,.012,.008,.125),(-.136,.069,.056,.073),(-.046,.086,.068,.068),(.077,.078,.068,.069),(.151,.043,.046,.071),(.169,.013,.019,.088)]
    hull(body[::2]+[body[-1]] if far else body[:3]+[(.048,.081,.068,.068),(.089,.064,.045,.069)],'feather')
    if not far:hull([(.044,.082,.067,.069),(.097,.079,.073,.077),(.142,.059,.064,.083),(.17,.035,.041,.09),(.181,.008,.013,.097)],'breast')
    turn(.106,0,[(.113,.042),(.18,.045),(.222,.027)] if far else [(.107,.044),(.147,.04),(.165,.046),(.186,.054),(.212,.047),(.23,.026),(.235,.012)],'head',20)
    hull([(.136,.026,.013,.183),(.223,.018,.004,.17)] if far else [(.134,.025,.016,.186),(.161,.029,.012,.181),(.211,.025,.008,.174),(.223,.013,.004,.17)],'beak')
    if not far:
        turn(.106,0,[(.137,.044),(.146,.042)],'ivory',20)
        for s in [-1,1]:
            tube((.128,s*.044,.199),(.128,s*.052,.199),.007,'rubber')
            # An inset shoulder and trailing blue speculum, carved from the flank.
            xy=disk(10)
            sections=[(-.186,.027,.116,.007,.006),(-.131,.051,.093,.017,.018),
                      (-.066,.076,.079,.018,.037),(.003,.076,.082,.018,.036),(.042,.066,.086,.014,.016)]
            loft([[(x,s*y+ry*u,z+rz*v) for u,v in xy] for x,y,z,ry,rz in sections],
                 ['feather' if j not in ([8,9] if s>0 else [5,6]) else 'wing' for j in range(10)],
                 'feather',[(.5+u*.48,.5+v*.48) for u,v in xy],[i/10 for i in range(11)],smooth=True)
    glint(.088,.047,.144)

def rooster():
    # Hammered sheet profile in the XZ plane, pitched tail and scalloped comb.
    silhouette=[(-.052,.225),(-.105,.255),(-.155,.244),(-.118,.272),(-.081,.286),(-.147,.291),(-.19,.26),(-.165,.318),
     (-.116,.34),(-.083,.325),(-.126,.361),(-.177,.357),(-.125,.39),(-.071,.373),(-.034,.312),(.018,.296),
     (.052,.336),(.047,.371),(.028,.407),(.067,.396),(.083,.431),(.097,.399),(.119,.414),(.122,.379),(.163,.354),
     (.125,.348),(.124,.321),(.104,.309),(.094,.324),(.088,.306),(.11,.271),(.096,.234),(.063,.209),(.027,.195),(-.021,.2)]
    def sheet(coords,y,key):
        for s in [1,-1]:
            face(points([(x,s*y,z) for x,z in coords][::s]),key,[(.5+x*2.3,(z-.135)*3) for x,z in coords][::s])
    if not far:
        curve=[]
        for i,(x,z) in enumerate(silhouette):
            for j in [-1,1]:
                q=.075 if i in [2,5,6,11,18,20,22,24] else .265
                u,v=silhouette[(i+j)%len(silhouette)]
                curve.append((x*(1-q)+q*u,z*(1-q)+q*v))
        silhouette=curve
    sheet(silhouette if not far else silhouette[::2],.006,'copper')
    if not far:
        for j,(x,z) in enumerate(silhouette):
            u,v=silhouette[j-1]
            face(points([(u,-.006,v),(x,-.006,z),(x,.006,z),(u,.006,v)]),'rim',[(0,0),(1,0),(1,1),(0,1)])
        sheet([(-.069,.279),(.022,.29),(.059,.262),(.031,.23),(-.028,.228)],.009,'brass')
        for j in range(3):
            beam((-.014,0,.243+j*.013),(.061,.02,.004),'copper',(0,.14,0),simple=True)
        tube((.101,-.009,.364),(.101,.009,.364),.006,'dark')
        turn(0,0,[(0,.04),(.019,.039),(.032,.014),(.05,.012),(.061,.027),(.088,.034),(.113,.015),(.128,.01)],'brass',20)
        for s in [-1,1]:
            beam((s*.027,0,.186),(.009,.008,.061),'copper',(0,s*.21,0))
    beam((0,0,.105),(.016,.016,.21),'copper')
    beam((0,0,.155),(.4,.012,.012),'brass')
    sheet([(.214,.155),(.15,.186),(.163,.155),(.15,.124)],.009,'rim')
    sheet([(-.211,.183),(-.133,.18),(-.118,.155),(-.133,.13),(-.211,.127),(-.186,.155)],.009,'copper')
    glint(.18,.011,.157)

for label,make in [('Handbell',bell),('Spyglass',scope),('Lunchbox',lunch),('Decoy',duck),('Vane',rooster)]:
    export(label,make)
