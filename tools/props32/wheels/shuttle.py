"""Blender 5.2 -b --factory-startup -t 3 -P shuttle.py -- <work> [render]
Copy townbus.npz to work/src and run signs.ps1 first.
Local coordinates below are right, forward, up.
"""
import bpy,bmesh,sys,math,numpy as np
from pathlib import Path
from mathutils import Vector
from math import pi,cos,sin
work=Path(sys.argv[sys.argv.index('--')+1])
out=work/'out'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
npz=np.load(work/'src/townbus.npz')
def pt(x,y,z):return Vector((-x,-y,z))
white,teal,mint,black,rubber,silver,steel,glass,amber,red,lamp,seat,yellow,trim,deck,light=range(16)
colors=['deded7','13686c','64bba6','1e2125','292a2c','acafb0','525d62','304753',
        'df8423','bb3123','d6dddc','20747b','deb236','b8b9ae','41444a','e6e0c8']
def atlas():
    y,x=np.mgrid[:1024,:1024]
    ids=x//256+4*(y//192)
    noise=np.random.default_rng(955).normal(size=x.shape)
    rgb=np.array([list(bytes.fromhex(c)) for c in colors])[np.minimum(ids,15)]
    value=2*noise+3*np.sin(x*.013+y*.02)+np.where(ids==seat,8*np.sin(x*2)*np.sin(y*2),0)
    value+=np.where(ids==deck,6*np.sin(x*.9),0)
    value-=np.maximum(0,22-(y%192))*.32
    base=np.clip(rgb+value[:,:,None],30,230)
    metal=np.where(ids==silver,211,np.where(ids==steel,156,5))
    smooth=np.choose(np.minimum(ids,15),[154,160,145,101,58,164,128,218,180,180,195,52,98,80,50,92])
    mask=np.dstack([metal,243+value,0*x,smooth+value])
    dy,dx=np.gradient(value*.008)
    normal=np.dstack([128-126*dx,128-126*dy,254+0*x])
    glow=np.zeros_like(base)
    glow[ids==light]=[241,231,208]
    pic=bpy.data.images.load(str(work/'src/signs.png'))
    raw=np.empty(1024*640*4,np.float32)
    pic.pixels.foreach_get(raw)
    text=raw.reshape(640,1024,4)[:,:,3]
    base[768:]=[222,222,215]
    mask[768:]=[0,250,0,154]
    normal[768:]=[128,128,255]
    for i,(x0,w) in enumerate([(0,328),(336,580),(916,108)]):
        a=text[512-128*i:640-128*i,0:w,None] if i!=2 else text[256:384,6:114,None]
        c,d=([30,32,32],[229,158,47]) if not i else ([222,222,215],[30,87,91])
        base[768:896,x0:x0+w]=np.array(c)*(1-a)+np.array(d)*a
        if not i:glow[768:896,:w]=a*[238,143,32]
    for i,(x0,w) in enumerate([(0,642),(642,382)]):
        a=text[128-128*i:256-128*i,0:w,None]
        base[896:,x0:x0+w]=np.array([187,49,35])*(1-a)+np.array([230,217,174])*a
    # Reserve the top margin above the fire lettering for tractor enamel.
    for i,c in enumerate([(73,119,61),(46,73,44),(90,74,55),(199,173,101)]):
        a=slice(1000,1024)
        base[a,i*250:(i+1)*250]=np.array(c)+value[a,i*250:(i+1)*250,None]*1.8
        mask[a,i*250:(i+1)*250]=[8,233,0,67 if i==2 else 138]
    for key,data in zip(('Base','Normal','Mask','Glow'),(base,normal,mask,glow)):
        img=bpy.data.images.new(key,1024,1024,alpha=key=='Mask')
        img.colorspace_settings.name='Non-Color'
        img.alpha_mode='CHANNEL_PACKED'
        if data.shape[2]==3:data=np.dstack((data,255+0*x))
        img.pixels.foreach_set(np.clip(data/255,0,1).astype(np.float32).ravel())
        img.filepath_raw=str(out/('Transit_'+key+'.png'))
        img.file_format='PNG'
        img.save()
atlas()
paint=bpy.data.materials.new('Transit')
paint.use_nodes=True
nodes=paint.node_tree.nodes
link=paint.node_tree.links.new
bs=nodes.get('Principled BSDF')
for k,inp in [('Base','Base Color'),('Glow','Emission Color')]:
    t=nodes.new('ShaderNodeTexImage')
    t.image=bpy.data.images.load(str(out/('Transit_'+k+'.png')))
    link(t.outputs[0],bs.inputs[inp])
bs.inputs['Emission Strength'].default_value=.35
pane=bpy.data.materials.new('Pane')
pane.use_nodes=True
p=pane.node_tree.nodes.get('Principled BSDF')
p.inputs['Base Color'].default_value=(.055,.12,.15,1)
p.inputs['Alpha'].default_value=.36
p.inputs['Roughness'].default_value=.17
pane.surface_render_method='BLENDED'
def begin():
    global vs,fs,inks,uv
    vs,fs,inks,uv=[],[],[],[]
def face(ids,c,custom=None):
    fs.append(ids)
    inks.append(c)
    if custom:
        uv.extend(custom)
        return
    v=[vs[i] for i in ids]
    a=(v[1]-v[0]).normalized()
    b=a.cross(v[-1]-v[0]).cross(a).normalized()
    for q in v:
        d=q-v[0]
        u=.5+.44*math.tanh(d.dot(a)*2)
        t=.5+.44*math.tanh(d.dot(b)*2)
        if c>=16:uv.append(((5+(c-16)*250+240*u)/1024,(1004+15*t)/1024))
        else:uv.append(((c%4+u)/4,(c//4+t)*192/1024))
def skin(rings,c,caps=True):
    n=len(rings[0])
    start=len(vs)
    for row in rings:vs.extend(row)
    for j in range(len(rings)-1):
        for i in range(n):
            a=start+n*j+i
            b=start+n*j+(i+1)%n
            face([a,b,b+n,a+n],c)
    if caps:
        face(list(range(start,start+n))[::-1],c)
        face(list(range(len(vs)-n,len(vs))),c)
def box(c,x,y,z,w,d,h,r=0,axis=2):
    if lod==2:r=0
    a,b,t=[(d,h,w),(h,w,d),(w,d,h)][axis]
    a*=.5;b*=.5;t*=.5
    r=min(a*.98,b*.98,r)
    outline=[]
    for i,(sx,sy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
        if r:
            steps=2 if lod==0 and r>.035 else 1
            for j in range(steps+1):
                ang=(i+j/steps)*pi*.5
                outline.append((sx*(a-r)+r*cos(ang),sy*(b-r)+r*sin(ang)))
        else:outline.append((a*sx,b*sy))
    def vertex(u,v,q):
        dx,dy,dz=((q,u,v),(v,q,u),(u,v,q))[axis]
        return pt(x+dx,y+dy,z+dz)
    skin([[vertex(u,v,q) for u,v in outline] for q in [-t,t]],c)
def tube(c,a,b,r,n=8):
    a,b=pt(*a),pt(*b)
    direction=(b-a).normalized()
    u=direction.orthogonal().normalized()*r
    v=direction.cross(u)
    skin([[q+u*cos(i*2*pi/n)+v*sin(i*2*pi/n) for i in range(n)] for q in (a,b)],c)
def sign(i,x,y,z,w,h,side=0):
    u,v=[(2,325),(338,912),(917,1023),(1,641),(643,1023)][i]
    offset=128 if i>2 else 0
    idx=len(vs)
    for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]:
        vs.append(pt(x if side else x-a*w*.5,y+side*a*w*.5,z+b*h*.5))
    face([idx,idx+1,idx+2,idx+3],white,[(a/1024,(min(996,b+offset))/1024) for a,b in [(u,771),(v,771),(v,893),(u,893)]])
def kit(part,origin,target,scale):
    pts=npz['pos0']
    colors=npz['color0']
    for i in np.flatnonzero(npz['part0'][::3]==part)*3:
        idx=len(vs)
        for point in pts[i:i+3]:vs.append(pt(*((point-origin)*scale+target)))
        face([idx,idx+1,idx+2],rubber if colors[i]<20 else steel if colors[i]<32 else silver)
def wheel():
    if lod==0:
        # Profiled casing, rolled rim, recessed ventilation holes and cap nuts.
        def lathe(profile,c,n):
            skin([[pt(x,r*cos(2*pi*j/n),r*sin(2*pi*j/n)) for j in range(n)] for x,r in profile],c,False)
        lathe([(-.12,.192),(-.123,.313),(-.096,.365),(.093,.365),(.12,.335),(.123,.265),(.115,.199)],rubber,24)
        lathe([(.114,.203),(.12,.199),(.119,.184),(.088,.158),(.106,.098)],silver,20)
        tube(steel,(-.12,0,0),(.108,0,0),.1,16)
        tube(silver,(.108,0,0),(.123,0,0),.064,12)
        for j in range(8):
            a=pi*j/4
            y,z=cos(a),sin(a)
            for x,r,d,c in [(.104,.138,.023,black),(.118,.079,.011,silver)]:
                k=len(vs)
                vs.extend(pt(x,r*y+d*cos(t*pi/3),r*z+d*sin(t*pi/3)) for t in range(6))
                face(list(range(k,k+6)),c)
        for j in range(24):
            a=pi*j/12
            k=len(vs)
            vs.extend(pt(x,.365*cos(a+t),.365*sin(a+t)) for x,t in [(-.09,-.05),(.09,.05),(.09,.077),(-.09,-.023)])
            face([k+3,k+2,k+1,k],black)
    elif lod==1:
        tube(rubber,(-.123,0,0),(.112,0,0),.365,20)
        tube(silver,(.112,0,0),(.116,0,0),.205,16)
        tube(steel,(.116,0,0),(.123,0,0),.092,12)
    else:
        tube(rubber,(-.123,0,0),(.123,0,0),.365,8)
        tube(silver,(.122,0,0),(.123,0,0),.21,6)
def door():
    panel=glass
    for s in (-1,1):box(black,0,s*.221,1.311,.048,.049,2.293,0 if lod else .009)
    for z,h in ([(.32,.311),(2.37,.175),(1.11,.074)] if not lod else [(.32,.311),(2.37,.175)]):
        box(rubber,0,0,z,.05,.402,h,0 if lod else .009)
    if not lod:
        tube(yellow,(-.086,0,.88),(-.086,0,1.67),.016,20)
        for z in (.88,1.67):tube(steel,(-.086,0,z),(0,0,z),.018)
        for z in [.773,1.715]:box(panel,0,0,z,.012,.404,.605 if z<1 else 1.14,.02,0)
    else:box(panel,0,0,1.38,.012,.402,1.82)
def cabin():
    box(deck,0,-.06,.38,1.94,5.25,.06)
    box(rubber,0,-.47,.414,.46,4.12,.008)
    for s in (-1,1):
        for z in (1.32,2.3):
            box(trim,s*.928,-.913,z,.045,3.417,.05,.014,0)
        for y in (-2.38,-1.49,-.36,.75):
            tube(steel,(s*.915,y,1.29),(s*.915,y,2.35),.019,10)
        box(yellow,s*.225,-.47,.419,.014,4.12,.004)
        box(trim,s*.82,-.39,2.47,.25,4.45,.14,.05,0)
        box(light,s*.46,-.14,2.52,.12,4.47,.013,.043)
        tube(yellow,(s*.37,-2.33,2.21),(s*.37,.6,2.21),.018,20)
        for y in (-2.31,-.61,.58):
            tube(steel,(s*.37,y,2.21),(s*.37,y,2.56),.016)
        for y in (-1.88,-1.12,-.31,.37):
            for a in (-1,1):tube(black,(s*.37,y,2.21),(s*.37,y+a*.073,1.985),.011)
            tube(yellow,(s*.37,y-.08,1.985),(s*.37,y+.08,1.985),.018,12)
        for y in (-2.05,-1.24,-.43):
            box(steel,s*.59,y,.631,.11,.22,.44,.03)
            box(black,s*.59,y,.854,.75,.415,.062,.026)
            for x in (.408,.772):
                box(seat,s*x,y,.914,.35,.43,.092,.044)
                box(black,s*x,y-.22,1.156,.354,.082,.51,.051,1)
                box(seat,s*x,y-.188,1.165,.341,.085,.468,.059,1)
                box(teal,s*x,y-.17,1.355,.32,.067,.103,.04,1)
            tube(yellow,(s*.29,y-.23,1.435),(s*.89,y-.23,1.435),.016,12)
            for x in (.29,.89):tube(yellow,(s*x,y-.23,1.38),(s*x,y-.23,1.44),.016)
    box(black,-.55,1.9,.66,.24,.24,.48,.04)
    box(deck,-.55,1.9,.94,.5,.45,.12,.054)
    box(deck,-.55,1.68,1.25,.51,.119,.69,.07,1)
    box(steel,-.32,2.52,1.042,1.24,.34,.19,.067)
    box(black,-.55,2.415,1.173,.53,.14,.144,.055,1)
    for x in [-.66,-.48]:
        tube(silver,(x,2.32,1.173),(x,2.35,1.173),.061,20)
        tube(black,(x,2.316,1.173),(x,2.32,1.173),.054,20)
        tube(lamp,(x,2.313,1.173),(x-.02,2.313,1.205),.004)
    kit(7,np.array([-.62,4.8,1.19]),np.array([-.55,2.215,1.19]),np.ones(3)*.84)
    tube(black,(-.55,2.22,1.19),(-.55,2.36,.86),.053,20)
    box(steel,.17,1.96,.81,.255,.24,.8,.044)
    box(black,.17,1.96,1.23,.27,.27,.12,.03)
    box(mint,.17,1.96,1.292,.16,.094,.005)
    for y in (.71,1.875):tube(yellow,(.69,y,.4),(.69,y,2.52),.024,20)


def body():
    # Floor, stairwell and wheel housings leave the specified doorway clear.
    box(black,0,-.12,.315,1.46,5.18,.128,.11)
    # Radiused crown in the longitudinal section.
    profile=[(-2.705,2.525),(2.684,2.525),(2.685,2.584),(2.662,2.629),
             (2.616,2.665),(2.544,2.679),(-2.532,2.679),(-2.645,2.657),(-2.705,2.603)]
    skin([[pt(x,y,z) for y,z in profile] for x in (-.985,.985)],white)
    for s in (-1,1):
        box(white,s*.988,-.035,2.581,.044,5.271,.106,.018,0)
        box(trim,s*.993,-.036,2.543,.031,5.251,.011)
        box(black,s*.966,2.614,1.803,.055,.126,1.224,.026)
        box(rubber,s*.925,2.643,1.241,.094,.121,.188,.038)
    box(white,0,-.04,2.688,1.974,5.364,.085,.146)
    box(black,.982,1.3,2.483,.056,1.005,.099)
    box(black,.982,1.3,2.45,.056,1.005,.033)
    box(black,0,2.616,2.527,1.92,.177,.107,.08)
    for s in [-1,1]:
        box(teal,s*.936,-2.645,.593,.144,.134,.51,.033)
        box(white,s*.928,-2.643,1.067,.16,.137,.31,.04)
        box(black,s*.925,-2.621,1.817,.166,.185,1.176,.042)
        box(trim,s*.921,2.622,1.235,.132,.128,.104,.049)
        if not lod:
            for y in [-1.29,-.52,.28,.74]:
                box(steel,s*1.01,y,.56,.006,.009,.414)
            for y in [-.9,-.13,.51]:
                box(black,s*1.012,y,.704,.008,.149,.042,.016,0)
                box(silver,s*1.017,y,.708,.006,.102,.012)
            for i in range(8):
                box(black,s*1.012,-2.428,.415+.041*i,.008,.293,.02,.008,0)
            box(black,s*.99,2.123,1.005,.032,.149,.04,.015,0)
            box(silver,s*.985,2.129,.997,.036,.085,.024)
            box(black,s*.997,-.919,.333,.021,1.36,.045)
            box(black,s*.952,-.502,2.532,.03,2.509,.023)
            box(black,s*.988,2.14,2.405,.07,.52,.088,.026,0)
            for i in range(5):
                box(silver,s*.986,.24-.59*i,2.064,.017,.06,.029)

    box(white,0,-.045,2.746,1.84,5.1,.048,.14)
    box(trim,0,-1.42,2.803,1.34,1.59,.074,.11)
    if not lod:
        for i in range(12):box(steel,0,-1.99+.105*i,2.839,1.05,.046,.002,.018)
        cabin()
    box(black,.86,1.3,.164,.31,.998,.085,.021)
    box(yellow,1,1.3,.209,.032,.986,.009)
    box(deck,.783,1.3,.287,.135,.998,.09)
    box(yellow,.846,1.3,.335,.022,.98,.008)
    for s in (1,-1):
        def wall(a,b,low,high,c,x=.975,t=.07):
            box(c,s*x,(a+b)/2,(low+high)/2,t,b-a,high-low)
        ranges=[(-2.61,.80),(1.8,2.59)] if s==1 else [(-2.61,2.59)]
        for a,b in ranges:
            wall(a,b,.808,.917,teal)
            wall(a,b,.917,.959,mint)
            wall(a,b,.959,1.207,white)
            wall(a,b,1.207,1.26,black)
            wall(a,b,2.323,2.536,black)
        for a,b in [(-2.61,-2.2),(-1.34,.8 if s==1 else 1.81),(2.67,2.72)]:
            wall(a,b,.345,.808,teal)
            if not lod:wall(a,b,.291,.365,rubber,.966,.079)
        for y in [-1.77,2.24]:
            if not lod:
                box(deck,s*.833,y,.77,.304,.87,.076,.035)
                box(black,s*.724,y,.56,.045,.86,.46,.061,0)
                box(rubber,s*.875,y-.427,.287,.234,.036,.287)
            if lod==2:continue
            for j in range(12):
                a,b=pi*j/12,pi*(j+1)/12
                def arch(t,r):return (y+r*cos(t),.383+r*sin(t))
                y1,z1=arch(a,.423)
                y2,z2=arch(b,.423)
                k=len(vs)
                vs.extend([pt(s*1.008,m,n) for m,n in [(y1,z1),(y2,z2),(y2,.813),(y1,.813)]])
                face([k,k+1,k+2,k+3] if s==-1 else [k+3,k+2,k+1,k],teal)
                tube(rubber,(s*.997,y1,z1),(s*.997,y2,z2),.022,6)
        windows=[-2.61,-1.485,-.36,.80] if s==1 else [-2.61,-1.485,-.36,.80,1.8,2.59]
        for a,b in list(zip(windows,windows[1:]))+([(1.8,2.59)] if s==1 else []):
            for q in [a+.026,b-.026]:wall(q-.026,q+.026,1.259,2.325,black)
            wall(a+.052,b-.052,1.258,2.325,glass,.99,.009)
            if not lod:
                wall(a+.04,b-.04,2.051,2.078,rubber,.994,.03)
                for q in [a+.052,b-.052]:wall(q-.009,q+.009,1.26,2.326,rubber,.996,.037)
        if lod!=2:
            sign(1,s*1.011,-.63,1.084,1.45,.224,s)
            sign(2,s*1.011,-2.39,1.084,.15,.212,s)
            if s==1:sign(0,1.012,-.106,2.425,.66,.198,1)
            for y in (-2.455,.61,2.461):wall(y-.059,y+.059,.844,.888,amber,1.01,.012)
            tube(black,(s*.947,2.554,2.2),(s*1.068,2.46,2.18),.021)
            tube(black,(s*1.068,2.46,2.18),(s*1.068,2.46,1.95),.018)
            box(black,s*1.065,2.46,1.852,.09,.156,.317,.04,0)
            box(silver,s*1.065,2.381,1.852,.071,.007,.285,.03,1)
        for a in (-1,1):
            box(white,s*.912,a*2.602,1.002,.196,.274,.397,.068)
            box(black,s*.911,a*2.592,1.887,.198,.192,1.342,.094)
    # Front mask, destination, sealed glass, slatted intake and inset lamps.
    box(white,0,2.658,.841,1.978,.208,.66,.096)
    box(teal,0,2.747,1.128,1.956,.044,.058,.017)
    box(mint,0,2.747,1.084,1.956,.044,.023,.011)
    box(black,0,2.688,1.799,.032,.04,1.035)
    if not lod:
        box(steel,0,2.847,.372,.434,.004,.166,.021,1)
        box(lamp,0,2.849,.374,.366,.002,.127,.011,1)
        for x in [-.74,.74]:
            box(rubber,x,2.843,.402,.294,.01,.101,.03,1)
            box(silver,x,2.849,.406,.168,.002,.045,.018,1)
        for s in (-1,1):
            for i in range(5):box(steel,s*(.625+i*.073),2.767,.664,.046,.015,.081,.017,1)
        for x in [-.392,0,.392]:box(steel,x,2.78,.82,.025,.02,.444)
        for s in (-1,1):
            box(steel,s*.639,-2.732,1.086,.014,.022,.27)
            for i in range(6):box(steel,s*.595,-2.73,.84+i*.038,.087,.022,.009)
        box(black,0,2.493,2.295,.337,.071,.102,.036,1)
        box(silver,0,2.456,2.295,.303,.008,.079,.027,1)
        tube(steel,(0,2.51,2.287),(0,2.54,2.53),.013)
    box(black,0,2.676,1.231,1.924,.161,.176,.079)
    box(black,0,2.628,2.43,1.936,.151,.291,.075)
    box(glass,0,2.667,1.805,1.78,.014,.98)
    box(rubber,0,2.762,.423,2.02,.166,.209,.063)
    box(silver,0,2.834,.49,1.82,.029,.04)
    box(black,0,2.762,.826,1.061,.043,.463,.067,1)
    if lod!=2:
        sign(0,0,2.706,2.421,.894,.266)
        for i in range(7):box(silver,0,2.791,.64+i*.06,.98,.018,.016)
        for x in [-.79,-.4,0,.4,.79]:box(amber,x,2.672,2.619,.095,.036,.051,.017,1)
        for x in [-.44,.44]:
            tube(black,(x-.18,2.751,1.264),(x+.12,2.713,1.524),.013)
            tube(rubber,(x-.316,2.71,1.39),(x+.33,2.71,1.586),.017)
    for s in (-1,1):
        box(black,s*.793,2.758,.914,.396,.043,.238,.046,1)
        box(lamp,s*.776,2.782,.914,.277,.014,.174,.041,1)
        box(amber,s*.95,2.78,.916,.059,.022,.174,.018,1)
        if not lod:
            for q in [.711,.837]:
                tube(silver,(s*q,2.788,.914),(s*q,2.801,.914),.064,20)
                tube(lamp,(s*q,2.802,.914),(s*q,2.806,.914),.052,20)
    box(white,0,-2.643,.858,1.965,.187,.851,.083)
    box(black,0,-2.641,1.327,1.89,.144,.19,.061)
    box(black,0,-2.623,2.444,1.84,.151,.211,.05)
    box(glass,0,-2.67,1.88,1.74,.013,.93)
    box(black,0,-2.743,.363,2.02,.174,.152,.053)
    box(teal,0,-2.739,.85,1.932,.012,.115)
    box(mint,0,-2.739,.922,1.928,.012,.036)
    for s in (-1,1):
        box(red,s*.784,-2.74,.6,.236,.03,.216,.048,1)
        box(amber,s*.94,-2.74,.6,.06,.027,.2,.019,1)
    if not lod:
        box(black,0,-2.742,.596,.456,.04,.177,.02,1)
        for i in range(7):box(steel,0,-2.765,.524+i*.024,.425,.018,.008)

def bake(key,limit):
    m=bpy.data.meshes.new(key)
    m.from_pydata(vs,[],fs)
    m.materials.append(paint)
    if not lod and glass in inks:m.materials.append(pane)
    for poly,c in zip(m.polygons,inks):
        if c==glass and not lod:poly.material_index=1
    tex=m.uv_layers.new()
    for loop,co in zip(tex.data,uv):loop.uv=co
    bm=bmesh.new()
    bm.from_mesh(m)
    if 'Wheel' in key or not lod:bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00005)
    # Only recalculate closed kit islands. The front lettering is one-sided.
    if 'Wheel' in key and lod:bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(m)
    bm.free()
    m.update()
    o=bpy.data.objects.new(key,m)
    scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active=o
    if not lod and 'Wheel' not in key:
        mod=o.modifiers.new('Soft lips','BEVEL')
        mod.width=.006
        mod.segments=1
        mod.limit_method='ANGLE'
        mod.angle_limit=.91
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if len(m.loop_triangles)>limit:
        mod=o.modifiers.new('Reduce','DECIMATE')
        mod.ratio=(limit-3)/len(m.loop_triangles)
        mod.use_collapse_triangulate=True
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if 'Door' in key:
        for v in m.vertices:
            v.co.y=max(-.2455,min(.2455,v.co.y))
            v.co.z=max(.1645,min(2.4575,v.co.z))
    if 'Wheel' in key:
        for v in m.vertices:
            v.co.x=max(-.123,min(.123,v.co.x))
            r=math.hypot(v.co.y,v.co.z)
            if r>.365:v.co.y*=.365/r;v.co.z*=.365/r
    if 'Shuttle_LOD' in key:
        for v in m.vertices:
            v.co.x=max(-1.11,min(1.11,v.co.x))
            v.co.y=max(-2.85,min(2.83,v.co.y))
            v.co.z=min(2.84,v.co.z)
    if 'Wheel' in key and lod==1:
        for v in m.vertices:
            y,z=v.co.y,v.co.z
            v.co.y=y*cos(pi/20)-z*sin(pi/20)
            v.co.z=y*sin(pi/20)+z*cos(pi/20)
    m.update()
    print(key,len(m.loop_triangles),[round(x,4) for x in o.dimensions],flush=True)
    return o
parts=[]
for lod in range(3) if __name__=='__main__' else ():
    group=[]
    for fn,name,limits in [(body,'Shuttle',[16000,4000,700]),(wheel,'CoachWheel',[900,200,48]),(door,'ShuttleDoor',[500,60,60])]:
        begin()
        fn()
        group.append(bake(name+'_LOD'+str(lod),limits[lod]))
    parts.append(group)
bpy.ops.object.select_all(action='SELECT')
if __name__=='__main__':bpy.ops.export_scene.fbx(filepath=str(out/'Shuttle.fbx'),use_selection=True,object_types={'MESH'},
    apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,
    add_leaf_bones=False,bake_anim=False,path_mode='STRIP',use_custom_props=False)


def review(vehicle="bus",extra=()):
    scene.render.engine='BLENDER_EEVEE'
    scene.eevee.taa_render_samples=12
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.render.resolution_percentage=100
    scene.render.resolution_x=1024
    scene.render.resolution_y=600
    scene.world=bpy.data.worlds.new('Sky')
    scene.world.use_nodes=True
    sky=scene.world.node_tree.nodes.get('Background').inputs[0]
    cam=bpy.data.objects.new('Passenger',bpy.data.cameras.new('Passenger'))
    scene.collection.objects.link(cam)
    scene.camera=cam
    cam.data.clip_start=.025
    bpy.ops.mesh.primitive_plane_add(size=200)
    road=bpy.context.object
    roadmat=bpy.data.materials.new('Road')
    roadmat.diffuse_color=(.122,.13,.14,1)
    road.data.materials.append(roadmat)
    def lamp_at(name,pos,kind):
        data=bpy.data.lights.new(name,kind)
        obj=bpy.data.objects.new(name,data)
        scene.collection.objects.link(obj)
        obj.location=pt(*pos)
        return obj
    sun=lamp_at('Key',(3,4,7),'SUN')
    sun.data.angle=.14
    spot=lamp_at('Stop',(2,2,5),'AREA')
    spot.data.size=2
    spot.data.color=(1,.76,.51)
    ceiling=lamp_at('Cabin',(0,0,2.4),'AREA')
    ceiling.data.size=2
    for group in parts:
        for obj in group:
            if obj:obj.hide_render=True
    # 1.80 m standing scale reference.
    begin()
    tube(steel,(-1.51,2.1,.87),(-1.51,2.1,1.48),.174,16)
    for s in [-1,1]:
        for x,z,h,r in [(-1.51+s*.096,.012,.87,.08),(-1.51+s*.2,.82,.66,.054)]:
            tube(steel,(x,2.1,z),(x,2.1,z+h),r,12)
    tube(steel,(-1.51,2.1,1.48),(-1.51,2.1,1.57),.07,12)
    tube(steel,(-1.51,2.1,1.57),(-1.51,2.1,1.8),.11,16)
    person=bake('Reference',1000)
    for view,eye,aim,fov,level in [
        ('quarter',(5.9,6.85,2.16),(0,.38,1.39),49,0),
        ('side',(8.8,0,1.5),(0,0,1.4),43,0),
        ('front',(0,7.2,1.4),(0,2,1.4),58,0),
        ('open',(3.38,4.66,1.72),(.72,1.59,1.32),86,0),
        ('seat',(.59,-1.24,1.65),(0,2,1.4),96,0),
        ('interior',(-.59,-1.24,1.65),(.1,1.8,1.39),96,0),
        ('passing',(9.6,-3.5,1.58),(0,0,1.4),45,0),
        ('middle',(7.9,6.55,2.14),(0,.47,1.4),42,1),
        ('far',(68,42,1.6),(0,0,1.4),53,2),
        ('evening',(5.9,6.85,2.16),(0,.38,1.39),49,0),
        ('night',(5.9,6.85,2.16),(0,.38,1.39),49,0),*extra]:
        if vehicle!='bus' and view in ('open','seat','interior'):continue
        person.hide_render=view!='front'
        night=view in ('night','interior')
        dusk=view=='evening'
        sky.default_value=(.018,.026,.056,1) if night else (.29,.18,.13,1) if dusk else (.35,.425,.53,1)
        sun.data.energy=0 if night else 3.9
        sun.data.color=(1,.49,.28) if dusk else (1,.95,.83)
        sun.rotation_euler=Vector((.26,.83,-.23 if dusk else -.64)).to_track_quat('-Z','Y').to_euler()
        spot.data.energy=245 if night else 0
        ceiling.data.energy=42 if night else 0
        bs.inputs['Emission Strength'].default_value=2 if night else .34
        objs=[]
        main,wheel,door=parts[level]
        main.hide_render=False
        for s in (-1,1):
            for y in ((-1.33,1.66) if vehicle=="tractor" else (-1.77,2.24)):
                o=(door if vehicle=="tractor" and y<0 else wheel).copy()
                scene.collection.objects.link(o)
                o.location=pt((.747 if y<0 else .745)*s,y,.81 if y<0 else .47) if vehicle=="tractor" else pt(.876*s,y,.365)
                o.rotation_euler.z=pi if s<0 else 0
                objs.append(o)
            if door is None or vehicle=="tractor":continue
            o=door.copy()
            scene.collection.objects.link(o)
            o.location=pt(1.103 if view=='open' else 1.038,1.30+s*(.75 if view=='open' else .25),0)
            objs.append(o)
        for o in objs:o.hide_render=False
        cam.location=pt(*eye)
        cam.rotation_euler=(pt(*aim)-cam.location).to_track_quat('-Z','Y').to_euler()
        cam.data.angle=math.radians(fov)
        scene.render.filepath=str(work/'renders'/(vehicle+'-'+view+'.png'))
        bpy.ops.render.render(write_still=True)
        main.hide_render=True
        for o in objs:bpy.data.objects.remove(o,do_unlink=True)
if __name__=='__main__' and 'render' in sys.argv:review()
