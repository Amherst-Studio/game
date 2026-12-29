"""Blender -b --factory-startup -t 3 -P model.py -- WORK"""
import bpy, random, sys, math
from math import sin,cos,pi,tau
from mathutils import Vector as V, Euler
from pathlib import Path
work=Path(sys.argv[-1]).resolve()
uniform=random.uniform
bpy.ops.wm.read_factory_settings(use_empty=True)
tiles={'bark':(0,0,1024,640),'end':(1024,0,512,512),'iron':(1536,0,512,512),
       'tie':(0,640,1024,256),'split':(0,896,1024,256),'oak':(0,1152,1024,256),
       'cloth':(1024,512,1024,640),'stone':(1024,1152,1024,896),'char':(0,1408,512,320),'olive':(0,1728,512,192),'mark':(0,1920,512,128),'leaves':(0,0,2048,2048),'hide':(512,1408,256,256),'ball':(768,1408,128,256),
       'seam':(896,1408,128,256),'straw':(512,1664,512,384)}

def face(ids,key,coords,smooth=False):
    x,y,w,h=tiles[key]
    faces.append(ids)
    smoothing.append(smooth)
    uv.extend([((x+9+u*(w-18))/2048,(y+9+v*(h-18))/2048) for u,v in coords])

def points(seq):
    start=len(verts)
    verts.extend(seq)
    return list(range(start,len(verts)))

def loft(rings,skin,cap,coords,us=None,vs=None,smooth=False):
    # Cross sections are counterclockwise looking back at the first ring.
    n=len(rings[0])
    ids=[points(row) for row in rings]
    if cap:
        face(ids[0][::-1],cap,coords[::-1])
        face(ids[-1],cap,coords)
    for j in range(n):
        k=(j+1)%n
        key=skin[j] if isinstance(skin,list) else skin
        a,b=(us[j],us[j+1]) if us else (0,1)
        for i,(lo,hi) in enumerate(zip(ids,ids[1:])):
            c,d=(vs[i],vs[i+1]) if vs else (i/(len(ids)-1),(i+1)/(len(ids)-1))
            st=[(a,c),(b,c),(b,d),(a,d)]
            if key in ['tie','split','oak']: st=[(v,u) for u,v in st]
            face([lo[j],lo[k],hi[k],hi[j]],key,st,smooth)

def disk(n):
    return [(cos(tau*i/n),sin(tau*i/n)) for i in range(n)]

def tube(p,q,r,key='iron',n=20,end=None):
    a,b=V(p),V(q)
    rot=(b-a).to_track_quat('Z','Y')
    n=8 if far else n
    xy=disk(n)
    loft([[o+rot@V((x*r,y*r,0)) for x,y in xy] for o in (a,b)],key,None if name=='Chest' else end or key,
         [(.5+.48*x,.5+.48*y) for x,y in xy],[i/n for i in range(n+1)],smooth=True)

def beam(center,size,key,angles=(0,0,0),wear=0,simple=False):
    l,w,h=[v/2 for v in size]
    if name=='Chest' and max(size)<.69:simple=True
    long_edges=name in ['Chest','Barn'] and not simple
    b=min(.005,w*.28,h*.28,l*.28)
    rot=Euler(angles).to_matrix()
    xy=[(-w,-h),(w,-h),(w,h),(-w,h)] if far or simple else [
        (-w+b,-h),(w-b,-h),(w,-h+b),(w,h-b),(w-b,h),(-w+b,h),(-w,h-b),(-w,-h+b)]
    rings=[]
    for x in ([-l,l] if far or simple or long_edges else [-l,-l+b,l-b,l]):
        inset=b*.68 if abs(x)==l and not (far or simple or long_edges) else 0
        rings.append([V(center)+rot@V((x+uniform(-wear,wear) if abs(x)==l and not far else x,
                        y*(1-inset/w),z*(1-inset/h))) for y,z in xy])
    t=uniform(0,.23)
    end='end' if key in ['oak','tie','split'] else key
    sy,sz=random.choice([-1,1]),random.choice([-1,1])
    cy,cz=uniform(.33,.66),uniform(.33,.66)
    loft(rings,key,end,[(cy+sy*y*.31/w,cz+sz*z*.31/h) for y,z in xy],
         vs=[t,t+.76] if far or simple or long_edges else [t,t+.004,t+.756,t+.76])

def stump():
    n=10 if far else 76
    xy=disk(n)
    rings=[]
    levels=[(0,1.1),(.989,1),(1,.95)] if far else [
        (0,1.12),(.15,1.04),(.45,1),(.81,.987),(.972,1),(.994,.99),(1,.958)]
    for z,s in levels:
        row=[]
        for i,(x,y) in enumerate(xy):
            a=tau*i/n
            r=.293*s+.009*sin(5*a+z)+.006*sin(9*a)+.004*cos(3*a)
            if not far: r+=.004*cos(25*a+z*2)+.003*sin(31*a)+uniform(-.002,.002)
            row.append((r*x+.015*(1-z),r*y,z if z in (0,1) else z+uniform(-.005,.005)))
        rings.append(row)
    loft(rings,'bark','end',[(.5+.475*x,.5+.475*y) for x,y in xy],
         [i/n for i in range(n+1)],[z for z,s in levels],True)
    if far:return
    # Torn strips still attached to the bole, and splinters lying at its foot.
    for i in range(7):
        j=random.randrange(n)
        a=V(rings[2][j]); b=V(rings[3][j])
        p=a.lerp(b,uniform(-.65,.5))
        q=p+(b-a)*uniform(.28,.8)+V((*xy[j],0))*.018
        tube(p,q,.014,'bark',6,'oak')
    for i in range(2):
        a=uniform(0,tau); r=uniform(.34,.58)
        beam((r*cos(a),r*sin(a),.006),(uniform(.035,.134),uniform(.009,.033),.009),
            random.choice(['oak','split','bark']),(0,.04,a+uniform(-1,1)))

def firewood(covered):
    # Half rounds. Each course has a different mix of lengths, bark and split faces.
    for row in range(6):
        for col in range(8):
            x=(col-3.5)*.227+uniform(-.006,.006)
            y=uniform(-.033,.033)
            z=.006+row*.112
            if row==5 and col==7:continue
            r=uniform(.098,.117)
            rot=Euler((uniform(-.04,.04),uniform(-.06,.06),uniform(-.036,.036))).to_matrix()
            n=3 if far else 10
            shape=random.randrange(4)
            xy=[(cos(pi*j/n),sin(pi*j/n)) for j in range(n+1)]
            if shape==1:
                xy=[(a,min(b*1.48,1-.23*a)) for a,b in xy]
            if shape==2:
                xy=[(a*.9+.1*b,min(1.07,b*1.86)) for a,b in xy]
            if shape==3:
                xy=[(a,b*(1-.34*abs(a))) for a,b in xy]
            tilt=uniform(-.18,.18)
            rot=rot@Euler((0,tilt,0)).to_matrix()
            # Along -Y so x cross z points down the length.
            length=uniform(.244,.296)
            rings=[]
            for t in ([-1,1] if far else [-1,.976,1]):
                s=.96 if abs(t)==1 else 1
                rings.append([V((x,y,z))+rot@V((a*r*s,-length*t+uniform(-.002,.002),b*r*s*1.11+uniform(-.004,.004))) for a,b in xy])
            u=uniform(0,.58)
            skin=['bark']*n
            if shape in (1,2):
                for j in range(n//4,3*n//4):skin[j]='split'
            spin=uniform(0,tau)
            if covered and 0<col<7 and row>0 and not far:
                rings=[rings[0],rings[-1]]
            loft(rings,skin+['split'],'end',[(.5+.44*(a*cos(spin)-b*sin(spin)),.5+.44*(a*sin(spin)+b*cos(spin))) for a,b in xy],
                 [u+.4*j/n for j in range(n+1)]+[u], [0,1] if len(rings)==2 else [0,.987,1])
    if covered:tarp()

def tarp():
    rows=[(-.39,.41),(-.37,.68),(-.29,.78),(0,.80),(.3,.78),(.38,.67),(.4,.49)]
    if not far:
        rows=[(-.395,.39),(-.394,.41),(-.37,.54),(-.365,.66),(-.34,.735),(-.275,.775),
              (-.13,.79),(0,.798),(.15,.79),(.29,.77),(.35,.71),(.373,.6),(.4,.5),(.402,.48)]
    nx=5 if far else 25
    tops=[V(p) for p in verts if p[2]>.58]
    ids=[]
    for j,(y,z) in enumerate(rows):
        line=[]
        for i in range(nx):
            x=2*i/(nx-1)-1
            f=sin(x*27+y*3)+.45*sin(x*51+1)+.32*sin(x*69)
            drop=max(0,abs(x)-.86)
            px=x*1.009-drop*x*.31
            ceiling=max(p.z-.55*abs(px-p.x) for p in tops)
            rolled=z-.069+.012*sin(7*x)+.008*f-.48*drop+.037*cos(x*9)*max(0,.73-z)*3
            if abs(y)<.35:rolled=max(rolled,ceiling+.015)
            line.append((px,y+f*y*.049,rolled))
        ids.append(points(line))
    for j in range(len(ids)-1):
        for i in range(nx-1):
            q=[ids[j][i],ids[j][i+1],ids[j+1][i+1],ids[j+1][i]]
            st=[(u/(nx-1),v/(len(ids)-1)) for u,v in [(i,j),(i+1,j),(i+1,j+1),(i,j+1)]]
            face(q,'cloth',st,True)
            if far or j<3 or j>=len(ids)-4:
                face(points([V(verts[k])+V((0,.002 if j<3 else -.002,-.001)) for k in q[::-1]]),'cloth',st[::-1])
    if far:return
    # Turned-under hem with a rolled rope edge and crimped fasteners.
    for idx in [0,-1]:
        row=ids[idx]
        for a,b in zip(row,row[1:]):
            p,q=V(verts[a]),V(verts[b])
            v=V((0,.011 if idx==0 else -.011,.024))
            face(points([p,p+v,q+v,q]),'cloth',[(0,0),(0,.1),(.1,.1),(.1,0)])
        for i in [2,12,22]:
            p=V(verts[row[i]])+V((0,0,.028))
            face(points([p+V((.016*u,-.009 if idx==0 else .009,.016*v)) for u,v in disk(20)]),'iron',[(.5+.4*u,.5+.4*v) for u,v in disk(20)])
            face(points([p+V((.009*u,-.01 if idx==0 else .01,.009*v)) for u,v in disk(12)]),'char',[(.5+.4*u,.5+.4*v) for u,v in disk(12)])

def ties():
    for i in range(5):
        for j in range(2):
            x=uniform(-.065,.065)
            y=(j-.5)*.268+uniform(-.007,.007)
            z=.101+i*.2
            a=sin(i*8)*.04
            beam((x,y,z),(1.36,.257,.198),'tie',(0,0,a),.003)
            if not far and (i+j)%3!=0:
                # Old split-control irons driven across the checks in both ends.
                for side in [-1,1]:
                    c=V((x,y,z))
                    rot=Euler((0,0,a)).to_matrix()
                    for k in range(6):
                        def tip(t):
                            return c+rot@V((side*.681,.041*sin(t*tau),.132*(t-.5)))
                        tube(tip(k/6),tip((k+1)/6),.005,'iron',5)
    if not far:
        for x in [-.474,.45]:
            for y in [-.162,.162]:
                tube((x,y,.996),(x,y,1.0001),.015,'char')
                tube((x+.049,y,.996),(x+.049,y,1.0001),.011,'char')

def spike(x,y,z,az,lean):
    rot=Euler((lean,0,az)).to_matrix()
    # Wedge point, square shank, offset hooked head.
    rows=[]
    for h,w,d,o in [(-.16,.002,.007,0),(-.128,.009,.009,0),(-.012,.009,.009,0),
                     (-.006,.019,.021,-.006),(.004,.022,.021,-.006),(.013,.016,.018,-.003)]:
        rows.append([V((x,y,z))+rot@V((a*w,b*d+o,h+b*.003)) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]])
    loft(rows,'iron','iron',[(0,0),(1,0),(1,1),(0,1)])

def track(pried):
    for i in range(3):
        for j in range(3):
            angle=.176 if pried and i==2 and j==0 else 0
            beam((uniform(-.115,.115),.263*(j-1),.09+i*.18+angle*.89),(1.86,.249,.177),
                 'tie',(0,angle,uniform(-.026,.026)),.003)
    for x in [-.59,.59]:
        beam((x,.02,.557),(.34,.255,.03),'iron')
        for s in [-1,1]:
            beam((x+s*.087,.02,.581),(.023,.25,.023),'iron')
            if not far:
                for y in [-.059,.094]:
                    spike(x+s*.129,y,.595+uniform(0,.056),s*pi*.5,uniform(-.23,.23))
    if pried:
        # Dislodged tie plate wedged under the raised timber.
        beam((-.66,-.26,.475),(.31,.222,.032),'iron',(.25,-.84,.28))
    else:
        profile=[(-.075,0),(.075,0),(.075,.012),(.017,.028),(.009,.038),(.009,.114),
                 (.034,.124),(.036,.155),(.029,.164),(-.029,.164),(-.036,.155),(-.034,.124),
                 (-.009,.114),(-.009,.038),(-.017,.028),(-.075,.012)]
        rot=Euler((0,0,-.085)).to_matrix()
        loft([[V((.1,-.245,.54))+rot@V((x,y,z)) for y,z in profile] for x in [-.95,.95]],
             'iron','iron',[(.5+y*6,z*5.8) for y,z in profile])
    if not far:
        for i in range(6):
            spike(-.78+i*.237,.32,.555,uniform(-.94,.94),-pi*.5)

def stone(c,size,n=12,levels=5,key='stone',flat=False):
    xy=disk(n)
    profile=[(.05,.7),(.48,1),(.93,.65)] if levels==3 else [(0,.66),(.16,.94),(.54,1),(.84,.89),(1,.54)]
    if levels==2:profile=[(0,.84),(.76,.69)]
    if flat:profile=[(0,.9),(.27,1),(.72,.95),(.955,.74),(1,.57)]
    sx,sy,h=size
    rings=[]
    dx,dy=uniform(-.26,.26),uniform(-.22,.22)
    for z,s in profile:
        row=[]
        for i,(x,y) in enumerate(xy):
            r=s*(1+uniform(-.12,.11)+.08*sin(19*i/n))
            zz=z if flat and z in [0,1] else z+uniform(-.069,.069)
            if flat:zz=min(zz,1 if z==1 else .987)
            row.append(V(c)+V((sx*(x*r+dx*(z-1)),sy*(y*r+dy*(z-1)),h*zz)))
        rings.append(row)
    u,v=uniform(.24,.76),uniform(.24,.76)
    loft(rings,key,key,[(u+.23*x,v+.23*y) for x,y in xy],
         [i/n for i in range(n+1)],[z for z,s in profile],True)

def erratic():
    stone((0,0,0),(.707,.504,1),8 if far else 27,flat=True)
    if not far:
        for i in range(8):
            a=uniform(0,tau)
            stone((.67*cos(a),.53*sin(a),-.026),(.112,.11,uniform(.1,.24)),7,3)

def hearth():
    for i in range(12):
        a=i*tau/12
        stone((.636*cos(a),.636*sin(a),-.028),(.176,.174,uniform(.166,.288)),6 if far else 9,2 if far else 5)
    stone((0,0,-.018),(.594,.596,.056),14 if far else 30,3,'char')
    for i in range(3 if far else 5):
        a=i*2.35
        p=V((.32*cos(a),.32*sin(a),.071))
        q=V((.21*cos(a+2),.21*sin(a+2),.116+i*.012))
        tube(p,q,uniform(.031,.056),'char',20,'char')
        if not far:
            tube(p.lerp(q,.6),p.lerp(q,.7)+V((.1,.04,.093)),.019,'char',9)
    if not far:
        for i in range(9):
            a=uniform(0,tau);r=uniform(.21,.51)
            stone((r*cos(a),r*sin(a),.019),(.035,.036,.039),5,2,'stone' if i%3==0 else 'char')

def chair():
    # Crossed folding frame, riveted back, slung duck seat and bent arms.
    for s in [-1,1]:
        x=s*.267
        for a,b in [((x,-.31,.012),(x,.205,.492)),((x,.31,.012),(x,-.24,.474)),
                    ((x,.154,.402),(x,.36,1.036)),((x,-.139,.384),(x,-.15,.655))]:
            tube(a,b,.013)
        beam((x,.032,.66),(.494,.068,.028),'oak',(0,0,pi/2))
        if not far:
            for y,z in [(-.004,.298),(.179,.48),(-.15,.648)]:
                tube((x-.023,y,z),(x+.023,y,z),.019,'iron')
            for y in [-.31,.31]:tube((x,y,0),(x,y,.048),.019,'char')
    for y,z in [(-.239,.461),(.207,.482),(.35,1.023)]:
        tube((-.274,y,z),(.274,y,z),.013)
    for back in [False,True]:
        m,n=(3,2) if far else (16,8)
        ids=[]
        for j in range(n+1):
            v=j/n
            row=[]
            for i in range(m+1):
                u=i/m
                dip=sin(pi*u)*(.034+.008*sin(6*v))+.005*cos(u*31+v*3)*sin(v*pi)
                if back:row.append((.54*(u-.5),.242+v*.116+dip,.676+.35*v-.31*dip))
                else:row.append((.54*(u-.5),-.241+.45*v,.478+.019*v-dip*sin(v*pi)))
            ids.append(points(row))
        for j in range(n):
            for i in range(m):
                q=[ids[j][i],ids[j][i+1],ids[j+1][i+1],ids[j+1][i]]
                st=[(u/m,v/n) for u,v in [(i,j),(i+1,j),(i+1,j+1),(i,j+1)]]
                face(q,'cloth',st,True)
                face(points([verts[k] for k in q[::-1]]),'cloth',st[::-1])

def gravel():
    n=11 if far else 32
    xy=disk(n)
    rings=[]
    for z,r in [(-.044,1),(.042,.91),(.213,.606),(.399,.32),(.493,.101)]:
        rings.append([(.962*x*r*uniform(.9,1.1)+z*.22,.762*y*r*uniform(.88,1.13),z+uniform(-.031,.031)) for x,y in xy])
    loft(rings,'stone','stone',[(.5+x*.1,.5+y*.1) for x,y in xy],[i/n for i in range(n+1)])
    if far:return
    # Scatter chips on the actual triangles of the heap.
    import mathutils.bvhtree
    tree=mathutils.bvhtree.BVHTree.FromPolygons(verts,faces)
    for i in range(238):
        a=uniform(0,tau);r=math.sqrt(uniform(.01,1.44))
        x,y=.96*cos(a)*r,.748*sin(a)*r
        p=tree.ray_cast(V((x,y,2)),V((0,0,-1)))[0]
        h=uniform(.023,.064)
        z=max(0,p.z if p else 0)
        stone((x,y,z-h*.47),(h,h*.86,h),5,2,'stone' if i%7 else 'char')

def granite():
    for x,y,z,a in [(0,-.24,0,.047),(-.12,.23,0,-.02),(.054,.105,.324,-.153)]:
        rot=Euler((0,0,a)).to_matrix()
        def at(u,v,w):return V((x,y,z))+rot@V((u,v,w))
        # Split quarry face with shallow half-round drill channels.
        xy=[(-.784,-.193),(-.752,-.218)]
        if not far:
            for i in range(7):
                xy.extend([(-.66+i*.214-.023*cos(k*pi/7),-.218+.024*sin(k*pi/7)) for k in range(8)])
        xy.extend([(.76,-.218),(.787,-.185),(.787,.176),(.749,.218),(-.75,.218),(-.79,.174)])
        rings=[]
        for h,s in [(0,.95),(.027,1),(.29,1),(.326,.96)]:
            rings.append([at(s*u,s*v+uniform(-.004,.004),h+uniform(-.008,.008)) for u,v in xy])
        dist=[0.]
        for a0,b0 in zip(xy,xy[1:]+xy[:1]):dist.append(dist[-1]+math.dist(a0,b0))
        loft(rings,'stone','stone',[(.5+u*.58,.5+v*1.9) for u,v in xy],
             [k/dist[-1] for k in dist],[0,.009,.086,.1])
    if not far:
        for i in range(24):
            stone((uniform(-.78,.78),uniform(-.66,-.43),-.01),(.071,.061,.09),6,3)

def nail(p,axis,length=.091):
    d=V(axis).normalized()
    p=V(p)
    tube(p,p-d*length,.0024,'iron',8)
    tube(p,p+d*.003,.0057,'iron',20)

def trestle():
    for x in [-.51,.51]:
        for s in [-1,1]:
            beam((x,s*.192,.451),(.948,.086,.068),'oak',(-.0,-1.286,s*-pi/2))
        beam((x,0,.866),(.62,.091,.148),'split',(0,0,pi/2))
        beam((x+.048,0,.306),(.55,.041,.103),'oak',(0,0,pi/2))
        if not far:
            for y in [-.233,.233]:
                nail((x+.071,y,.31),(1,0,0))
    for j in [-1,0,1]:
        beam((uniform(-.024,.024),.213*j,.97),(1.364,.205,.06),'split',(0,0,.004*j),.002)
        if not far:
            for x in [-.51,.51]:
                for dy in [0]:
                    tube((x,j*.213+dy,.999),(x,j*.213+dy,1),.006,'iron')
    for s in [-1,1]:
        beam((0,s*.225,.48),(1.23,.028,.083),'oak',(0,s*.46,0))

def boards(loose):
    for x in [-.88,.88]:
        for y in [-.215,.215]:
            beam((x,y,.465),(.934,.103,.107),'oak',(0,pi/2,0))
        beam((x,0,.925),(.593,.113,.093),'oak',(0,0,pi/2))
        beam((x,0,.4),(.524,.055,.081),'oak',(0,0,pi/2))
    for j in [-1,0,1]:
        beam((0,j*.18,1.006+(.075 if loose and j==-1 else 0)),(2.35,.173,.069),'split',
             (0,.085 if loose and j==-1 else 0,0),.003)
        if not far:
            for x in [-.88,.88]:
                for dy in [-.048,.048]:
                    nail((x,j*.18+dy,1.04+(.075-.085*x if loose and j==-1 else 0)),(0,0,1))
    if loose and not far:
        beam((-.876,-.207,1.047),(.178,.174,.151),'tie',(0,.064,.11))
        for x in [-.89,-.851]:
            nail((x,-.18,1.235),(.16,0,1),.157)
    if not loose and not far:
        for i in range(15):
            a=uniform(0,tau)
            nail((uniform(-.86,.86),uniform(-.56,-.34),.006),(sin(a),cos(a),.032))

def studs():
    for z in [.024,2.376]:beam((0,0,z),(2.348,.118,.048),'oak')
    for i in range(7):
        x=(i-3)*.383
        beam((x,0,1.2),(2.304,.109,.046),'split',(0,pi/2,0))
        if i<6:beam((x+.1915,0,1.12+.074*(i%2)),(.337,.108,.046),'oak')
    beam((0,-.078,1.2),(3.164,.041,.112),'oak',(0,-.777,0))
    if not far:
        for i in [-3,-2,-1,0,1,2,3]:
            nail((i*.372,-.099,1.2+i*.366),(0,-1,0))

def lumber():
    for s in [-1,1]:
        beam((s*.85,0,.064),(.664,.12,.128),'tie',(0,0,pi/2))
    for i in range(8):
        for j in range(3):
            beam((uniform(-.046,.046),.19*(j-1),.171+i*.086),(2.35,.185,.085),'split',wear=.002,simple=j==1 and i<7)
    for x in [-.721,.749]:
        for s in [-1,1]:
            beam((x,.287*s,.47),(.696,.007,.036),'char',(0,pi/2,0),simple=True)
            beam((x,0,.47+.348*s),(.581,.036,.007),'char',(0,0,pi/2),simple=True)
        if not far:beam((x,-.296,.51),(.047,.016,.083),'iron',simple=True)

def privy():
    # Rotomolded shell. Chamfered corners lead into the raised skylight.
    outline=[(-.468,-.573),(.468,-.573),(.542,-.49),(.542,.49),(.468,.573),
             (-.468,.573),(-.542,.49),(-.542,-.49)]
    def shell(profile,key):
        loft([[(x*r,y*r,z) for x,y in outline] for z,r in profile],key,key,
             [(.5+x*.84,.5+y*.79) for x,y in outline])
    shell([(0,1.04),(.114,1.04),(.153,1)],'char')
    shell([(.15,1),(1.91,.97),(2,.935)],'cloth')
    shell([(1.983,.955),(2.019,1.022),(2.067,1.016),(2.169,.763),(2.212,.416)],'stone')
    beam((0,-.576,1.015),(.876,.037,1.784),'char')
    beam((0,-.595,1.012),(.844,.046,1.746),'cloth')
    if far:return
    for x in [-.318,-.213,.213,.318]:
        beam((x,-.621,.993),(1.362,.031,.046),'cloth',(0,pi/2,0))
    for z in [.29,1.025,1.73]:
        beam((.423,-.639,z),(.121,.034,.056),'iron')
        tube((.437,-.658,z-.046),(.437,-.658,z+.046),.015)
    for s in [-1,1]:
        for j in [-2,-1,0,1,2]:
            beam((.534*s,j*.184,.958),(1.541,.084,.059),'cloth',(0,pi/2+.015*s,0))
        for j in range(3):
            beam((s*.531,0,1.799+j*.052),(.733,.028,.03),'char',(0,0,pi/2))
        beam((s*.471,-.568,1.036),(1.793,.073,.068),'cloth',(0,pi/2,0))
    beam((-.334,-.648,1.028),(.119,.027,.224),'char')
    tube((-.334,-.705,.94),(-.334,-.705,1.12),.018)
    for z in [.94,1.12]:tube((-.334,-.704,z),(-.334,-.643,z),.016)
    tube((.424,.403,1.98),(.424,.403,2.31),.048,'char')
    tube((.424,.403,2.31),(.424,.403,2.343),.068,'iron')

def cabinet():
    # Freestanding outdoor disconnect, buckled door and breaker rail.
    beam((0,0,.075),(.81,.441,.15),'char')
    beam((0,.182,.777),(.805,.059,1.29),'cloth')
    for s in [-1,1]:
        beam((s*.395,0,.784),(1.312,.428,.034),'cloth',(0,pi/2,0))
        for i in range(6):
            beam((s*.412,-.004,.297+i*.044),(.245,.012,.021),'char',(0,0,pi/2))
    beam((0,0,1.423),(.852,.483,.044),'cloth',(.035,0,0))
    beam((0,0,.162),(.806,.431,.025),'cloth')
    beam((0,.125,.85),(.644,.046,.892),'iron')
    for z in [.69,1.02]:
        beam((0,.041,z),(.587,.109,.18),'char')
        if not far:
            for i in range(6):
                x=(i-2.5)*.093
                beam((x,-.021,z),(.079,.041,.159),'stone')
                beam((x,-.057,z+.022),(.057,.048,.045),'char',(uniform(-.36,.15),0,0))
    if not far:
        for i in range(4):
            x=(i-1.5)*.11
            tube((x,.015,.169),(x,.015,.612),.018,'char')
            tube((x,.015,.775),(x,.015,.951),.013,'iron')
    angle=2.17
    def hinge(x,y,z):
        return V((-.407,-.218,0))+Euler((0,0,-angle)).to_matrix()@V((x,y,z))
    path=[(0,0),(.58,0),(.716,-.04),(.8,-.098)]
    rings=[]
    for z in [.145,.172,.609,1.312,1.402]:
        rings.append([hinge(x,y*(1.45-z),z-x*.057) for x,y in path]+
                     [hinge(x,y*(1.45-z)+.029,z-x*.057) for x,y in reversed(path)])
    loft(rings,'cloth','cloth',[(i/8,0 if i<4 else 1) for i in range(8)])
    if not far:
        for z in [.29,1.27]:
            tube(hinge(0,0,z-.084),hinge(0,0,z+.084),.021)
        beam(hinge(.712,-.051,.79),(.058,.058,.218),'iron',(0,0,-angle))
        tube(hinge(.72,-.099,.701),hinge(.72,-.099,.845),.016)

def fence():
    def post(i,z):
        return V((1.8*i+(.16*i+.066)*z,.065*sin(i*3.2+1)*z,z))
    for i in [-1,0,1]:
        height=1.65 if i==0 else 1.016
        xy=disk(8 if far else 21)
        rings=[]
        for z in ([-.08,height] if far else [-.08,.11,height-.064,height]):
            rings.append([post(i,z)+V((x*.086,y*.086,uniform(-.018,.018) if z==height else 0)) for x,y in xy])
        loft(rings,'bark','end',[(.5+.46*x,.5+.46*y) for x,y in xy],[j/len(xy) for j in range(len(xy)+1)])
    for h in [.357,.625,.902]:
        for i in [-1,0]:
            p=post(i,h)-V((0,.087,0))
            q=post(i+1,h)-V((0,.087,0))
            steps=3 if far else 8
            def wire(j):
                t=j/steps
                return p.lerp(q,t)-V((0,0,4*t*(1-t)*(.077 if i==0 else .132)))
            if far:
                for j in range(steps):
                    a,b=wire(j),wire(j+1)
                    dz=V((0,0,.01))
                    face(points([a,b,b+dz,a+dz]),'iron',[(0,0),(1,0),(1,1),(0,1)])
                    face(points([b,a,a+dz,b+dz]),'iron',[(0,0),(1,0),(1,1),(0,1)])
            else:
                for j in range(steps):
                    tube(wire(j),wire(j+1),.004,'iron',6)
                    if j%2:
                        a=wire(j)
                        for s in [-1,1]:
                            d=V((.019,.012*s,.02*s))
                            tube(a-d,a+d,.0025,'iron',5)

def crate():
    # Battened shipping case. Lid flush with z=1, corner cleats below it.
    if far:
        beam((0,0,.462),(1.328,.64,.924),'oak')
        beam((0,0,.962),(1.356,.69,.076),'split')
        for s in [-1,1]:
            for x in [-.563,.563]:
                beam((x,s*.339,.467),(.934,.042,.093),'split',(0,pi/2,0))
            beam((0,s*.34,.473),(1.304,.043,.083),'split',(0,s*.641,0))
        return
    for s in [-1,1]:
        for i in range(6):
            z=.091+i*.152
            beam((0,.302*s,z),(1.262,.039,.149),'oak',wear=.002)
            beam((s*.65,0,z),(.635,.039,.149),'oak',(0,0,pi/2),.002)
        for side in [-1,1]:
            beam((s*.563,.339*side,.472),(.933,.048,.097),'split',(0,pi/2,0))
        beam((0,s*.34,.473),(1.304,.043,.083),'split',(0,s*.641,0))
        for z in [.077,.847]:
            beam((.691*s,0,z),(.699,.049,.084),'split',(0,0,pi/2))
        beam((.711*s,0,.569),(.259,.038,.064),'tie',(0,0,pi/2))
        if not far:
            for x in [-.564,.564]:
                for z in [.096,.831]:
                    tube((x,s*.357,z),(x,s*.366,z),.006,'iron')
    for j in range(5):
        beam((0,(j-2)*.142,.967),(1.356,.139,.066),'split',wear=.002)
    beam((0,0,.025),(1.305,.619,.05),'tie')

def parkbox():
    # Low seasonal equipment locker, slatted shell over a steel frame.
    for s in [-1,1]:
        for d in [-1,1]:
            beam((s*.598,d*.269,.47),(.94,.077,.071),'iron',(0,pi/2,0))
        for j in range(8):
            beam((0,s*.273,.135+j*.104),(1.136,.053,.097),'oak')
            beam((s*.596,0,.135+j*.104),(.469,.05,.097),'oak',(0,0,pi/2))
        for z in [.079,.893]:
            beam((0,s*.307,z),(1.269,.034,.039),'iron')
            beam((s*.613,0,z),(.617,.044,.041),'iron',(0,0,pi/2))
    beam((0,0,.964),(1.334,.679,.072),'cloth')
    beam((0,-.343,.888),(.103,.035,.192),'iron')
    if not far:
        for x in [-.464,.464]:
            tube((x-.083,.344,.934),(x+.083,.344,.934),.021)
            for z in [.082,.89]:
                tube((x,-.333,z),(x,-.321,z),.011)
        tube((-.037,-.378,.854),(.037,-.378,.854),.017)
        for x in [-.037,.037]:tube((x,-.378,.854),(x,-.344,.854),.013)
        for s in [-1,1]:
            for y in [-.084,.084]:
                tube((s*.631,y,.656),(s*.683,y,.656),.012)
            tube((s*.683,-.084,.656),(s*.683,.084,.656),.012)

def cases():
    for i in range(2):
        a=.09*i
        def board(c,size,rot=0):
            beam(Euler((0,0,a)).to_matrix()@V(c)+V((0,0,i*.48)),size,'oak',(0,0,rot))
        if far:board((0,0,.219),(.733,.54,.437))
        for s in [-1,1]:
            if not far:
                for j in range(3):board((0,s*.249,.075+j*.145),(.72,.05,.139))
                board((.346*s,0,.217),(.45,.037,.434),pi/2)
            for x in [-.285,.285]:
                beam(Euler((0,0,a)).to_matrix()@V((x,s*.289,.217))+V((0,0,i*.48)),
                     (.434,.037,.068),'split',(0,pi/2,a))
        board((0,0,.456),(.762,.619,.048))


def picnic():
    for i in range(-2,3):
        beam((0,i*.153,.969),(1.856,.148,.062),'oak',wear=.002)
    for s in [-1,1]:
        beam((s*.639,0,.875),(.748,.087,.126),'tie',(0,0,pi/2))
        beam((s*.643,0,.455),(1.66,.088,.121),'tie',(0,0,pi/2))
        for t in [-1,1]:
            beam((s*.638,t*.417,.436),(1.015,.117,.083),'oak',(0,-1.056,-t*pi/2))
        for i in range(2):
            beam((0,s*(.616+.156*i),.548),(1.861,.151,.065),'oak',wear=.002)
        if not far:
            for t in [-1,1]:
                tube((s*.688,t*.406,.461),(s*.704,t*.406,.461),.022)
        beam((s*.291,0,.699),(.779,.091,.084),'oak',(0,.589*s,0))

def folding():
    # Thin-wall folding chair, open tube ends under the seat sling.
    def bar(p,q):
        a,b=V(p),V(q)
        rot=(b-a).to_track_quat('Z','Y')
        xy=disk(8 if far else 20)
        loft([[v+rot@V((x*.014,y*.014,0)) for x,y in xy] for v in [a,b]],
             'iron',None,[],[j/len(xy) for j in range(len(xy)+1)],smooth=True)
    for s in [-1,1]:
        x=s*.26
        bar((x,-.291,.011),(x,.207,.46))
        bar((x,.29,.011),(x,-.21,.457))
        bar((x,.18,.43),(x,.336,.937))
        if not far:
            tube((x-.021,-.001,.27),(x+.021,-.001,.27),.017)
    for y,z in [(-.211,.448),(.204,.451),(.33,.928)]:bar((-.266,y,z),(.266,y,z))
    for back in [False,True]:
        n=2 if far else 10
        ids=[]
        for i in range(n+1):
            x=.52*(i/n-.5)
            dip=.045*sin(pi*i/n)
            if back:ids.append(points([(x,.25+dip,.644),(x,.33+dip*.32,.932)]))
            else:ids.append(points([(x,-.212,.46),(x,.206,.46)]))
        for i in range(n):
            a,b=ids[i];c,d=ids[i+1]
            st=[(i/n,0),((i+1)/n,0),((i+1)/n,1),(i/n,1)]
            face([a,c,d,b],'cloth',st)
            face(points([verts[k] for k in [b,d,c,a]]),'cloth',st[::-1])

def ballgame():
    # A worn catcher's pocket, four padded fingers, laced thumb web, wrist roll.
    def pad(p,q,r,key):
        a,b=V(p),V(q)
        rot=(b-a).to_track_quat('Z','Y')
        xy=disk(8 if far else 12)
        rings=[]
        for t,w in [(0,.52),(.18,.97),(.72,1),(.93,.76),(1,.22)]:
            rings.append([a.lerp(b,t)+rot@V((r*w*x,r*w*y,0)) for x,y in xy])
        loft(rings,key,key,[(.5+.42*x,.5+.42*y) for x,y in xy],[i/len(xy) for i in range(len(xy)+1)],smooth=True)
    if far:
        stone((0,0,0),(.116,.141,.094),7,3,'hide')
        stone((-.205,-.023,0),(.037,.037,.074),8,3,'ball')
        return
    pad((-.091,-.064,.045),(.098,-.064,.045),.045,'hide')
    pad((-.078,-.014,.049),(.104,-.014,.055),.056,'hide')
    for i in range(4):
        x=i*.044-.073
        pad((x,-.08,.031),(x*1.37-.023,.165-abs(i-2)*.022,.104),.029,'hide')
        for j in range(3):
            end=V((x*1.37-.023,.165-abs(i-2)*.022,.104))
            mid=V((x,-.08,.031)).lerp(end,.67+j*.093)
            tube(mid+V((-.019,-.004,.018)),mid+V((.018,.002,.019)),.003,'tie',6)
    pad((.061,-.07,.033),(.162,.078,.142),.042,'hide')
    for i in range(4):
        y=.032+i*.024
        tube((.055,y,.055+i*.011),(.14,y,.103+i*.008),.011,'tie',7)
    for i in range(6):
        x=-.072+i*.028
        tube((x,-.094,.062),(x+.013,-.066,.092),.004,'tie',6)
    # Regulation diameter and curved double seam on the scuffed hide.
    c=V((-.205,-.023,.037))
    xy=disk(20)
    loft([[c+V((x*cos(a),y*cos(a),sin(a)))*.037 for x,y in xy]
          for a in [-1.54+i*3.08/10 for i in range(11)]],
         'ball','ball',[(.5+.03*x,.5+.03*y) for x,y in xy],
         [.2+i*.07/20 for i in range(21)],[.2+i*.07/10 for i in range(11)],True)
    def seam(t):
        lat=.8*sin(t*2)
        return c+V((cos(t)*cos(lat),sin(t)*cos(lat),sin(lat)))*.037
    for i in range(28):tube(seam(i*tau/28),seam((i+1)*tau/28),.0014,'seam',4)


def tin(center,span,depth,pitch):
    rot=Euler((0,pitch,0)).to_matrix()
    def pos(x,y,z):return V(center)+rot@V((x,y,z))
    rows=1 if far else round(depth/.115)*2
    ids=[]
    for j in range(rows+1):
        y=depth*(j/rows-.5)
        z=(j%2)*.017
        ids.append(points([pos(x,y,z) for x in [-span/2,span/2]]))
    for j in range(rows):
        a,b=ids[j];c,d=ids[j+1]
        st=[(0,j/rows),(1,j/rows),(1,(j+1)/rows),(0,(j+1)/rows)]
        face([a,b,d,c],'iron',st)
        face(points([verts[k]-V((0,0,.008)) for k in [c,d,b,a]]),'iron',st[::-1])
    for s in [-1,1]:
        beam(pos(0,s*depth*.5,-.069),(span,.093,.148),'tie',(0,pitch,0))

def barn():
    # Open at -Y. Three wall center lines follow Arms29Walls.
    for side in [-1,0,1]:
        count=34 if side==0 else 26
        length=8 if side==0 else 6
        def wall(u,h):
            return (u,3,h) if side==0 else (side*4,u,h)
        if far:
            beam(wall(0,1.45),(length,.08,3.1),'oak',(0,0,pi/2 if side else 0))
        else:
            for i in range(count):
                u=length*((i+.5)/count-.5)
                top=3.05 if side else 4.02-abs(u)*.25
                foot=uniform(-.17,-.056)
                beam(wall(u,(top+foot)*.5),(top-foot,.054,length/count-uniform(.005,.016)),
                     random.choice(['oak','oak','tie']),(0,pi/2,pi/2 if side else 0),.003)
        for z in [.35,2.91]:
            c=V(wall(0,z))-V((side*.101,0 if side else .101,0))
            beam(c,(length,.144,.181),'tie',(0,0,pi/2 if side else 0))
    for y in [-2.898,0,2.898]:
        beam((0,y,2.928),(7.94,.16,.19),'tie')
        beam((0,y,3.436),(1.029,.134,.129),'oak',(0,pi/2,0))
        for s in [-1,1]:
            beam((s*3.87,y,1.45),(3.24,.168,.176),'tie',(0,pi/2,0))
            beam((s*2,y,3.453),(4.316,.134,.172),'oak',(0,s*.245,0))
            beam((s*3.387,y,2.37),(1.418,.139,.132),'oak',(0,s*.817,0))
    for s in [-1,1]:
        tin((s*2.114,0,3.553),4.37,6.451,s*.245)
    beam((0,0,4.093),(6.503,.209,.079),'iron',(0,0,pi/2))

def hay():
    n=4 if far else 20
    xy=[(-1,-1),(1,-1),(1,1),(-1,1)] if far else [
        (math.copysign(abs(x)**.34,x),math.copysign(abs(y)**.34,y)) for x,y in disk(n)]
    rings=[]
    levels=[-.6,.6] if far else [-.605,-.549,-.338,-.32,-.302,.02,.302,.32,.338,.553,.607]
    for x in levels:
        s=.935 if abs(x)==.32 else 1
        rings.append([(x+uniform(-.013,.013),y*s*.3+uniform(-.012,.012),.3+z*s*.3+uniform(-.01,.01)) for y,z in xy])
    loft(rings,'straw','straw',[(.5+.46*y,.5+.46*z) for y,z in xy],[i/n for i in range(n+1)],
         [(x+.61)/1.22 for x in levels])
    if far:return
    for x in [-.32,.32]:
        ids=[]
        for y,z in xy:
            ids.append(points([(x+d,y*.294,.3+z*.294) for d in [-.006,.006]]))
        for i in range(n):
            a,b=ids[i-1];c,d=ids[i]
            face([a,c,d,b],'char',[(0,0),(1,0),(1,1),(0,1)])
    for i in range(36):
        a=uniform(0,tau)
        y,z=xy[random.randrange(n)]
        p=V((uniform(-.56,.56),y*.3,.3+z*.3))
        q=p+V((.084*sin(a),.044*cos(a),.032))
        v=V((.004,.004,.004))
        face(points([p,q,q+v,p+v]),'straw',[(0,0),(.4,0),(.4,.03),(0,.03)])

def fork():
    tube((0,0,.309),(0,.309,1.86),.019,'oak')
    tube((0,-.018,.287),(0,.021,.436),.024)
    if far:
        for i in [-1,0,1]:tube((0,0,.325),(i*.113,-.142,.006),.009)
        return
    for i in range(-2,3):
        x=i*.061
        path=[(0,0,.325),(x,-.019,.259),(x,-.065,.121),(x,-.142,.006)]
        for a,b in zip(path,path[1:]):tube(a,b,.006,'iron',8)
    if far:return
    for i in range(65):
        a=uniform(0,tau)
        p=V((uniform(-.72,.72),uniform(-.54,.52),uniform(.002,.029)))
        v=V((.005,.005,.003))
        q=p+V((.173*cos(a),.173*sin(a),.008))
        face(points([p,q,q+v,p+v]),'straw',[(0,0),(.5,0),(.5,.04),(0,.04)])

def ruin():
    for i in range(13):
        h=uniform(1.72,2.31)
        beam((1.6,i*.23-1,h/2-.035),(h,.069,.211),'tie',(0,pi/2,pi/2),.005)
    for i in range(14):
        x=i*.23-1.54
        h=1.47+.38*x+uniform(-.16,.112)
        beam((x,2,h/2-.034),(h,.058,.207),'oak',(0,pi/2,0),.004)
    for y in [-.907,1.81]:
        beam((1.478,y,1.109),(2.341,.164,.17),'tie',(0,1.57,0))
        beam((0,y,1.452),(3.71,.136,.198),'tie',(0,-.428,0))
    tin((0,.56,1.618),3.76,3.296,-.428)
    for i in range(7):
        a=uniform(-.75,.75)
        beam((uniform(-1.62,1.54),uniform(-1.44,-.804),.035+i*.008),
             (uniform(.812,1.861),.137,.046),'oak',(0,.052,a),.008)


def stand():
    # A wind-broken snag, with two compression straps on the stand's back rail.
    xy=disk(8 if far else 32)
    rings=[]
    for z,r in [(-.12,.357),(.39,.265),(2.923,.23),(4.55,.211),(5.84,.171)]:
        rings.append([(r*x+.02*sin(z),.588+r*y,z+(uniform(-.213,.184) if z>5 else 0)) for x,y in xy])
    loft(rings,'bark','end',[(.5+x*.46,.5+y*.46) for x,y in xy],[i/len(xy) for i in range(len(xy)+1)],smooth=True)
    for i in range(4 if far else 5):
        a=i*2.38
        p=V((0,.588,4.679+i*.126))
        v=V((cos(a)*uniform(.44,.87),sin(a)*uniform(.42,.83),uniform(.17,.74)))
        tube(p,p+v,.064,'bark',20,'end')
        if not far:
            tube(p+v,p+v*1.35+V((.13,-.12,.23)),.038,'bark',20,'end')
            if i%3==0:tube(p+v*.73,p+v+V((-.121,.092,.271)),.022,'bark',20,'end')
    for s in [-1,1]:
        tube((s*.343,-.749,-.049),(s*.343,-.24,3.793),.029)
        tube((s*.343,-.284,3.467),(s*.443,.294,3.782),.023)
        tube((s*.421,-.32,3.747),(s*.421,-.32,4.27),.021)
        tube((s*.421,-.32,4.27),(s*.421,.366,4.27),.021)
        tube((s*.421,.366,3.72),(s*.421,.366,4.49),.023)
    for k in range(1,12):
        z=k*.326
        y=-.743+.132*z
        if far:beam((0,y,z),(.701,.035,.038),'iron')
        else:tube((-.357,y,z),(.357,y,z),.019)
    for k in range(6):beam((0,-.319+.127*k,3.767),(.952,.115,.058),'tie')
    beam((0,.129,4.071),(.81,.418,.078),'cloth')
    beam((0,.342,4.358),(.81,.067,.261),'cloth')
    if not far:
        for h in [3.707,4.326]:
            path=[(-.43,.317),(.43,.317),(.43,.386),(.163,.793),(-.163,.793),(-.43,.386)]
            loft([[(x,y,h+z) for x,y in path] for z in [-.031,.031]],'char',None,[])
            beam((-.391,.297,h),(.087,.023,.091),'iron')

def wagon():
    # Fixed axles and a dropped wheel on the negative-Z side of the right axle.
    if far:beam((0,0,.582),(2.5,1.16,.076),'oak')
    for j in range(0 if far else 7):beam((0,(j-3)*.166,.582),(2.5,.162,.076),'oak',wear=.002)
    for s in [-1,1]:
        beam((0,s*.423,.492),(2.41,.115,.124),'tie')
        beam((0,s*.549,.697),(2.49,.064,.157),'oak')
        beam((s*.86,0,.421),(1.305,.168,.193),'tie',(0,0,pi/2))
        tube((s*.86,-.779,.34),(s*.86,.779,.34),.041)
        for side in [-1,1]:
            broken=s==-1 and side==1
            center=V((s*.86,side*.7,.34))
            n=8 if far else 24
            def rim(a,r,b):return center+V((r*cos(a),b,r*sin(a)))
            for j in range(n):
                if broken and .57<j/n<.91:continue
                a,b=tau*j/n,tau*(j+1)/n
                corners=[(.343,-.038),(.343,.038),(.296,.038),(.296,-.038)]
                rings=[points([rim(t,r,w) for r,w in corners]) for t in [a,b]]
                for i,key in enumerate(['iron','oak','tie','oak']):
                    k=(i+1)%4
                    face([rings[0][i],rings[0][k],rings[1][k],rings[1][i]],key,[(0,0),(0,1),(.28,1),(.28,0)])
            for j in range(4 if far else 10):
                a=tau*j/(4 if far else 10)
                length=.124 if broken and sin(a)<-.47 else .301
                beam(rim(a,length*.5,0),(length,.043,.034),'oak',(0,-a,0),simple=True)
            tube(center-V((0,.068,0)),center+V((0,.068,0)),.079,'tie',20,'end')
            if not far:tube(center,center+V((0,.091*side,0)),.041)
            if broken:beam((s*.86,side*.7,.139),(.179,.171,.278),'tie')
    beam((1.872,0,.192),(2.135,.093,.092),'oak',(0,.139,0))
    tube((2.848,0,.059),(2.977,0,.047),.057)
    for s in [-1,1]:
        beam((1.203,s*.18,.296),(.832,.058,.058),'tie',(0,.134,-s*.459))
    # Second, closed crate near the headboard.
    if far:
        beam((.87,-.16,.88),(.59,.61,.52),'oak')
        return
    for s in [-1,1]:
        for j in range(4):
            beam((.87,-.16+s*.284,.686+j*.128),(.575,.031,.125),'oak',simple=True)
        beam((.87+s*.273,-.16,.868),(.561,.039,.503),'oak',(0,0,pi/2))
    beam((.87,-.16,1.13),(.59,.611,.042),'split')

def wagoncase():
    if far:
        beam((0,0,.5),(.81,.545,1),'oak')
        return
    for s in [-1,1]:
        for j in range(3):
            beam((0,s*.241,.156+j*.306),(.796,.04,.296),'oak',simple=True)
        beam((s*.381,0,.462),(.447,.044,.922),'oak',(0,0,pi/2),simple=True)
        for x in [-.305,.305]:
            beam((x,s*.262,.461),(.92,.021,.059),'split',(0,pi/2,0),simple=True)
    for j in [-1,0,1]:
        beam((0,j*.176,.958),(.81,.172,.084),'split')

def raft():
    for i in range(-3,4):
        xy=disk(8 if far else 22)
        rings=[]
        for x in [-1.175,1.175]:
            rings.append([(x+uniform(-.006,.006),.229*i+.116*y,.06+.125*z) for y,z in xy])
        loft(rings,'bark','end',[(.5+.468*y,.5+.468*z) for y,z in xy],[k/len(xy) for k in range(len(xy)+1)],smooth=True)
    for s in [-1,1]:
        beam((s*.57,0,.197),(1.598,.043,.031),'oak',(0,0,pi/2))
        for k in range(1 if far else 3):
            x=.57*s+.029*(k-1)
            path=[(-.803,.058),(-.777,-.031),(-.69,-.077),(.69,-.077),(.777,-.031),(.803,.058),
                  (.781,.174),(.714,.215),(-.714,.215),(-.781,.174)]
            rings=[]
            for j,(y,z) in enumerate(path):
                v=V(path[(j+1)%len(path)])-V(path[j-1])
                v.normalize()
                rings.append(points([(x+a*.014,y+v.y*b*.014,z-v.x*b*.014) for a,b in disk(6)]))
            for j,row in enumerate(rings):
                prev=rings[j-1]
                for i in range(6):
                    face([prev[i-1],prev[i],row[i],row[i-1]],'split',[(0,0),(0,1),(1,1),(1,0)])


def spin(profile,key):
    n=8 if far else 24
    xy=disk(n)
    loft([[(r*x,r*y,z) for x,y in xy] for z,r in profile],key,key,
         [(.5+.45*x,.5+.45*y) for x,y in xy],[i/n for i in range(n+1)],smooth=True)

def lantern():
    spin([(0,.081),(.012,.087),(.024,.078),(.066,.078),(.082,.056),(.087,.061)],'iron')
    spin([(.213,.042),(.225,.071),(.239,.068),(.249,.043),(.273,.041),(.278,.053),(.29,.027)],'iron')
    for s in [-1,1]:
        path=[(.059,.052),(.089,.081),(.089,.227),(.044,.253)]
        for (x,z),(u,v) in zip(path,path[1:]):
            tube((x*s,0,z),(u*s,0,v),.011)
    if far:return
    for i in range(12):
        a=i*pi/12
        b=(i+1)*pi/12
        tube((.092*cos(a),0,.216+.207*sin(a)),(.092*cos(b),0,.216+.207*sin(b)),.003,'iron',8)
    for s in [-1,1]:
        for t in [-1,1]:
            tube((-.086,0,.121),(.002,s*.066,.144+t*.034),.002,'iron',8)
            tube((.086,0,.169),(.002,s*.066,.144+t*.034),.002,'iron',8)
    tube((0,-.059,.049),(0,-.088,.066),.016,'char')

def globe():
    spin([(.085,.046),(.108,.061),(.14,.062),(.208,.043),(.215,.042)],'ball')

def flame():
    spin([(.089,.014),(.121,.022),(.144,.014),(.179,.002)],'ball')

def blind(leaves):
    # Keep both generators on the same fixed sequence, even across detail levels.
    rng=random.Random(241)
    for j in range(10):
        x=(j-4.5)*.261
        a=V((x,rng.uniform(-.13,.13),-.08))
        b=a+V((rng.uniform(-.26,.26),rng.uniform(-.18,.18),rng.uniform(1.04,1.43)))
        if not leaves:tube(a,b,.043,'bark',20,'end')
        for k in range(5):
            p=a.lerp(b,.18+k*.155)
            q=p+V((rng.uniform(-.35,.35),rng.uniform(-.21,.21),rng.uniform(.16,.41)))
            if not leaves:
                if not far:tube(p,q,.016,'bark',12,'end')
                continue
            direction=(q-p).normalized()
            width=direction.cross(V((.19,1,.13))).normalized()
            r=.311 if not far else .416
            if not far or k%2==0:
                face(points([p-width*r,p+width*r,p+direction*r*1.96+width*r,p+direction*r*1.96-width*r]),
                     'leaves',[(0,0),(1,0),(1,1),(0,1)])
    if not leaves:
        for h in [.43,.811]:tube((-1.28,.06,h),(1.28,.06,h+.042),.033,'bark',20,'end')

def chest():
    # Folded rim, hollow interior, shallow stamped ribs, bail handles and over-center clasps.
    beam((0,0,.021),(.713,.404,.042),'olive')
    for s in [-1,1]:
        beam((s*.344,0,.235),(.387,.022,.421),'olive',(0,0,pi/2))
        beam((0,s*.194,.235),(.707,.019,.421),'olive')
        if far:continue
        beam((0,s*.201,.423),(.719,.016,.021),'iron',simple=far)
        for z in [.078,.342]:
            beam((0,s*.204,z),(.636,.009,.021),'olive')
        for x in [-.265,.265]:
            beam((x,s*.207,.222),(.037,.013,.391),'olive')
        beam((s*.357,0,.282),(.219,.016,.071),'iron',(0,0,pi/2))
        for y in [-.088,.088]:
            tube((s*.364,y,.283),(s*.365,y,.152),.007)
        tube((s*.364,-.088,.152),(s*.364,.088,.152),.009,'char')
        x=s*.237
        beam((x,-.212,.365),(.071,.018,.103),'iron')
        beam((x,-.219,.381),(.043,.011,.109),'char',(.037,0,0))
        for z in [.337,.418]:tube((x-.031,-.217,z),(x+.031,-.217,z),.008)
        tube((x-.053,.211,.444),(x+.053,.211,.444),.011)
    face(points([(-.208,-.204,.15),(.208,-.204,.15),(.208,-.204,.273),(-.208,-.204,.273)]),
         'mark',[(0,0),(1,0),(1,1),(0,1)])

def lid():
    # Origin at the rear hinge. Negative local Y extends out to the clasps.
    beam((0,-.211,.029),(.75,.45,.054),'olive')
    if far:return
    for s in [-1,1]:
        beam((0,-.211+.213*s,.003),(.741,.022,.026),'iron')
        if not far:
            beam((0,-.211+s*.131,.056),(.594,.033,.009),'olive')
            beam((s*.278,-.211,.056),(.271,.033,.009),'olive',(0,0,pi/2))
            tube((s*.237-.019,0,0),(s*.237+.019,0,0),.013)
            beam((s*.237,-.427,.012),(.082,.016,.059),'iron')

def export(label,make,extra=None):
    global name,far,verts,faces,smoothing,uv
    name=label
    extra=extra or {}
    bpy.ops.object.select_all(action='DESELECT')
    for part,generate in {'':make,**extra}.items():
        for far in [False,True]:
            random.seed(324)
            verts,faces,smoothing,uv=[],[],[],[]
            generate.__globals__["far"]=far
            generate()
            mesh=bpy.data.meshes.new(name+('_'+part if part else '')+'_LOD'+str(int(far)))
            mesh.from_pydata(verts,[],faces)
            layer=mesh.uv_layers.new()
            for loop,st in zip(layer.data,uv):loop.uv=st
            for poly,s in zip(mesh.polygons,smoothing):poly.use_smooth=s
            mesh.update()
            obj=bpy.data.objects.new(mesh.name,mesh)
            bpy.context.collection.objects.link(obj)
            obj.select_set(True)
            bpy.context.view_layer.objects.active=obj
            if not far:
                mod=obj.modifiers.new('Weighted','WEIGHTED_NORMAL')
                mod.keep_sharp=True
                bpy.ops.object.modifier_apply(modifier=mod.name)
            print(mesh.name,len(mesh.loop_triangles),[round(k,3) for k in obj.dimensions])
    bpy.ops.export_scene.fbx(filepath=str(work/'out'/(name+'.fbx')),use_selection=True,object_types={'EMPTY','MESH'},
        apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
        axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,
        add_leaf_bones=False,bake_anim=False,path_mode='STRIP',use_custom_props=False)

if __name__=='__main__':
    parts={'Chest':{'Lid':lid},'Lantern':{'Glass':globe,'Wick':flame},'Blind':{'Leaves':lambda:blind(True)}}
    for name,make in [('Skid',lambda:beam((0,0,.5),(.47,.09,1),'oak',(0,0,pi/2),simple=True)),('Lantern',lantern),('Blind',lambda:blind(False)),('Chest',chest),('Stand',stand),('Wagon',wagon),('Produce',wagoncase),('Raft',raft),('Barn',barn),('Bale',hay),('Pitchfork',fork),('Ruin',ruin),('Picnic',picnic),('Folding',folding),('Ballgame',ballgame),('Shipping',crate),('Locker',parkbox),('Cases',cases),('Cabinet',cabinet),('Fence',fence),('Trestle',trestle),('Pry',lambda:boards(True)),('Nails',lambda:boards(False)),
                      ('Studs',studs),('Lumber',lumber),('Privy',privy),('Erratic',erratic),('Hearth',hearth),('Chair',chair),('Gravel',gravel),('Granite',granite),('Block',stump),('Cord',lambda:firewood(False)),('Cover',lambda:firewood(True)),
                      ('Ties',ties),('Salvage',lambda:track(True)),('Rail',lambda:track(False))]:
        export(name,make,parts.get(name))
