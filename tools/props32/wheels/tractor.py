"""Field tractor. Run as shuttle.py after generating the labels."""
from pathlib import Path
import sys
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).parent))
import shuttle as k
from shuttle import (bpy,scene,pt,box,skin,tube,begin,bake,work,out,np,Vector,pi,cos,sin,
                     black,rubber,red,silver,white,steel,glass,yellow,trim,deck,amber,lamp)
green,pine,mud,cream=16,17,18,19
def tire(lod,rear):
    r,w=(.81,.203) if rear else (.47,.1625)
    n=32 if not lod else 16 if lod==1 else 10
    def pos(x,radius,t):return pt(x,r*radius*cos(t),r*radius*sin(t))
    def profile(rows,c,n):
        skin([[pos(x*w,d,2*pi*j/n) for j in range(n)] for x,d in rows],c,False)
    if lod==2:
        tube(rubber,(-w,0,0),(w*.88,0,0),r,12 if rear else 10)
        tube(cream,(w*.87,0,0),(w,0,0),r*.54,10 if rear else 9)
        return
    if not lod:
        profile([(-1,.51),(-1,.75),(-.88,.901),(-.66,.924),(.66,.924),(.88,.901),(1,.75),(.985,.57),(.97,.49)],rubber,n)
        profile([(.968,.527),(1,.516),(1,.5),(.766,.451),(.77,.37),(.852,.314),(.8,.236)],cream,24)
        profile([(.997,.665),(1,.657),(.996,.642)],black,24)
    else:
        profile([(-1,.45),(-.78,.94),(.78,.94),(1,.53)],rubber,n)
        profile([(1,.542),(.74,.197)],cream,12)
    tube(steel,(-w*.96,0,0),(.85*w,0,0),r*.244,n)
    tube(pine,(.85*w,0,0),(w,0,0),r*.15,n)
    if not lod:
        for i in range(8):
            a=pi*i/4
            y,z=cos(a)*r*.196,sin(a)*r*.196
            tube(silver,(.843*w,y,z),(.928*w,y,z),r*.024,6)
    count=(22 if rear else 16) if not lod else (11 if rear else 9)
    for j in range(count):
        a=j*2*pi/count
        for s in (-1,1):
            def ridge(h,t):
                return [pos(x*s*w,h,a+b+t0) for x,b,t0 in
                    [(0,-.086,-t),(.94,.092,-t),(.94,.092,t),(0,-.086,t)]]
            rings=[ridge(.884,.047),ridge(1,.041)]
            if s==1:rings=[row[::-1] for row in rings]
            skin(rings,mud if (j+int(s))%9==1 else black)
def tractor(lod):
    near=lod==0
    box(pine,0,.05,.699,.719,4.29,.41,.076)
    tube(steel,(-.742,1.66,.47),(.742,1.66,.47),.115,20)
    tube(steel,(-.747,-1.33,.81),(.747,-1.33,.81),.19,20)
    box(deck,0,2.238,.56,.918,.423,.262,.047)
    # Tapered hood crown. Raised nose surround follows its rake.
    def section(y,width,top):
        return [pt(x*width,y,z) for x,z in [(-.91,.822),(-1,.896),(-1,top-.139),(-.967,top-.057),
                (-.87,top-.011),(-.65,top),(.65,top),(.87,top-.011),(.967,top-.057),
                (1,top-.139),(1,.896),(.91,.822)]]
    skin([section(y,w,h) for y,w,h in [(.28,.566,1.347),(.63,.575,1.354),(1.93,.542,1.324),
          (2.188,.534,1.296),(2.291,.512,1.266),(2.342,.475,1.225)]],green)
    box(black,0,2.342,1.056,.835,.042,.339,.056,1)
    if lod!=2:
        for i in range(-6,7):box(steel,i*.059,2.365,1.061,.019,.021,.303,.008,1)
        for i in range(-3,4):box(black,i*.115,2.447,.554,.016,.006,.207)
        box(silver,0,2.372,.884,.779,.009,.021)
    box(pine,0,-.514,1.078,1.22,1.893,.365,.067)
    box(black,0,-.51,1.249,1.211,1.83,.072,.046)
    box(green,0,-.552,2.269,1.37,1.966,.112,.123)
    box(green,0,-.552,2.326,1.24,1.804,.028,.097)
    box(black,0,-.552,2.214,1.372,1.954,.046,.091)
    box(glass,0,.327,1.729,1.093,.013,.944)
    box(glass,0,-1.374,1.729,1.093,.013,.944)
    tube(steel,(0,-.35,2.337),(0,-.35,2.399),.093,20)
    tube(amber,(0,-.35,2.395),(0,-.35,2.49),.076,20)
    tube(steel,(.43,.688,1.23),(.43,.688,2.019),.07,20)
    tube(black,(.43,.688,2.018),(.43,.79,2.131),.051,20)
    if near:
        for z in [1.411,1.883]:tube(silver,(.43,.688,z),(.43,.688,z+.023),.074,20)
        tube(black,(-.41,.628,1.301),(-.41,.628,1.71),.048,20)
        tube(steel,(-.41,.628,1.705),(-.41,.628,1.747),.077,20)
        box(deck,0,-.76,1.376,.492,.459,.15,.063)
        box(black,0,-.982,1.629,.492,.106,.483,.066,1)
        box(deck,0,-.947,1.642,.451,.082,.407,.056,1)
        box(black,0,.228,1.375,.712,.19,.211,.069,1)
        tube(steel,(0,.169,1.273),(0,-.126,1.574),.033)
        points=[(.218*cos(i*pi/12),-.126+.146*sin(i*pi/12),1.574+.146*sin(i*pi/12)) for i in range(24)]
        for i in range(24):tube(black,points[i-1],points[i],.016,6)
        for i in [2,10,18]:tube(black,points[i],(0,-.126,1.574),.021,6)
        for x in [-.316,.339,.411]:
            tube(steel,(x,-.54,1.27),(x,-.41,1.528),.012)
            tube(amber if x<0 else black,(x,-.421,1.49),(x,-.399,1.55),.029)
        tube(black,(0,.38,2.18),(.193,.38,1.582),.011)
        tube(black,(-.112,.38,1.349),(.405,.38,1.784),.016)
    for s in [-1,1]:
        box(black,s*.52,2.307,.834,.204,.11,.184,.037,1)
        box(lamp,s*.523,2.34,.838,.166,.07,.156,.034,1)
        box(glass,s*.557,-.518,1.735,.015,1.694,.965)
        for y in [-1.374,-.358,.326]:
            box(black,s*.561,y,1.739,.073,.069,.957,.017)
        # Form a curved steel fender around the rolling radius.
        N=14 if not lod else 8
        sections=[]
        for i in range(N+1):
            a=.517+(pi-1.034)*i/N
            sections.append([pt(s*x,-1.33+r*cos(a),.81+r*sin(a)) for x,r in [(.49,.862),(.98,.862),(.98,.918),(.49,.918)]])
        if s>0:sections=[v[::-1] for v in sections]
        skin(sections,green)
        box(steel,s*.605,-.014,.694,.062,.418,.592)
        for h in [.373,.628,.869]:
            box(steel,s*.641,-.014,h,.352,.387,.051,.021)
            if near:
                for i in range(5):box(mud,s*.72,-.154+.069*i,h+.026,.159,.023,.007)
        box(steel,s*.532,-2.42,.58,.453,.072,.173,.027,1)
        box(red,s*.64,-2.47,.58,.196,.048,.121,.026,1)
        tube(steel,(s*.39,-1.489,.689),(s*.454,-2.416,.578),.055)
        tube(black,(s*.295,-1.528,1.06),(s*.454,-2.172,.619),.038)
        if lod!=2:
            box(black,s*.557,1.544,1.058,.023,.952,.19,.03,0)
            box(cream,s*.562,1.342,1.195,.026,1.484,.052)
            box(black,s*.602,-.251,1.576,.024,.154,.043)
            box(steel,s*.612,-.251,1.579,.018,.117,.018)
            tube(black,(s*.545,.319,2.116),(s*.739,.314,2.14),.016)
            box(black,s*.744,.291,2.032,.122,.061,.223,.026,1)
            box(silver,s*.744,.254,2.032,.095,.012,.197,.02,1)
            box(black,s*.481,.423,2.255,.205,.033,.093,.026,1)
            box(lamp,s*.481,.448,2.255,.165,.017,.064,.026,1)
            if near:
                for i in range(12):box(steel,s*.571,1.141+.072*i,1.058,.014,.024,.15,.006,0)
                for i in range(4):tube(steel,(s*.412,.763+i*.129,.579),(s*.412,.763+i*.129,.899),.049,12)
                tube(steel,(s*.612,-.297,1.016),(s*.612,-.297,1.73),.021)
                for y in [-2.018,-1.851]:
                    tube(silver,(s*.36,y,.617),(s*.475,y,.617),.047,12)
                box(mud,s*.768,-2.099,1.149,.396,.03,.282,.019,1)
    box(steel,0,-2.202,.613,.238,.595,.154,.02)
    tube(steel,(0,-2.33,.619),(0,-2.33,1.389),.043)
    for z,w,h,y,c in [(.986,.394,1.653,-2.394,red),(1.059,.274,1.522,-2.4,amber)]:
        i=len(k.vs)
        k.vs.extend([pt(-w,y,z),pt(0,y,h),pt(w,y,z)])
        k.face([i+2,i+1,i],c)
    tube(steel,(0,-2.319,1.16),(0,-2.399,1.16),.043)
    tube(steel,(0,-2.319,1.346),(0,-2.399,1.346),.043)
    if near:
        for s in (-1,1):
            # Hood hinges, latches, raised trim, cab seals, corner markers and link arms.
            for y in [.661,1.939]:
                box(steel,s*(.581 if y<1 else .549),y,.962,.018,.066,.105,.019,0)
                box(silver,s*(.59 if y<1 else .559),y,.962,.012,.039,.066,.009,0)
            for y in [.771,.831,.891]:
                box(black,s*.58,y,1.05,.014,.027,.184,.009,0)
            box(steel,s*.574,-.54,1.369,.026,1.704,.027)
            box(green,s*.573,-.522,1.189,.071,1.592,.072)
            for y in [-1.368,.304]:
                box(pine,s*.581,y,1.76,.033,.083,1.016,.019)
            box(black,s*.762,-2.03,1.471,.265,.091,.122,.022,1)
            box(amber,s*.762,-2.084,1.47,.207,.021,.078,.014,1)
            tube(pine,(s*.44,-1.48,.895),(s*.702,-1.641,1.513),.034)
            tube(steel,(s*.452,-1.712,1.19),(s*.397,-2.198,.643),.037)
            tube(steel,(s*.451,-1.738,.709),(s*.45,-2.012,.988),.021)
            tube(black,(s*.449,-1.998,.989),(s*.424,-2.135,1.105),.035)
            tube(steel,(s*.427,-2.106,1.08),(s*.161,-2.116,1.076),.028)
            tube(steel,(s*.294,-2.036,.559),(s*.294,-2.46,.502),.041)
            tube(silver,(s*.241,-2.459,.502),(s*.344,-2.459,.502),.039)
            box(mud,s*.439,.008,.497,.104,.65,.085,.021)
            for i in range(8):
                box(mud,s*.369,.39+.202*i,.57+.023*(i%3),.031,.122,.051,.016,0)
            box(steel,s*.526,2.293,.806,.209,.106,.041,.02)
            tube(silver,(s*.521,2.372,.837),(s*.521,2.38,.837),.069,20)
            tube(lamp,(s*.521,2.38,.837),(s*.521,2.385,.837),.056,20)
        box(pine,0,2.358,1.06,.827,.023,.027)
        box(black,0,2.431,.606,.216,.034,.116,.017,1)
        tube(steel,(0,2.374,.463),(0,2.374,.707),.035,12)
        for x in [-.309,.309]:
            tube(silver,(x,2.441,.599),(x,2.449,.599),.021,12)
        tube(black,(-.41,-1.406,1.381),(.347,-1.406,1.712),.014)
        tube(black,(0,-1.402,2.147),(.098,-1.402,1.606),.012)
    for p in k.vs:
        if p.y<-.48 and p.z>1.33:continue
        if p.z>1.284 and p.z<2.21 and -.39<p.y<-.273:p.y+=.118*(p.z-1.284)


for lod in range(3):
    k.lod=lod
    group=[]
    for name,budget in [('Tractor',[9000,2500,400]),('FieldFront',[1600,350,70]),('FieldRear',[2400,500,90])]:
        begin()
        if name=='Tractor':tractor(lod)
        else:tire(lod,name=='FieldRear')
        o=bake(name+'_LOD'+str(lod),budget[lod])
        if name!='Tractor':
            w,r=(.203,.81) if name=='FieldRear' else (.1625,.47)
            for v in o.data.vertices:
                p=v.co
                p.x=max(-w,min(w,p.x))
                d=(p.y*p.y+p.z*p.z)**.5
                if d>r:p.y*=r/d;p.z*=r/d
        if name=='Tractor':
            for v in o.data.vertices:
                p=v.co
                p.x=max(-.98,min(.98,p.x))
                p.y=max(-2.45,min(2.5,p.y))
                p.z=min(2.49,p.z)
        group.append(o)
    k.parts.append(group)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(out/'Tractor.fbx'),use_selection=True,object_types={'MESH'},
    apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,
    add_leaf_bones=False,bake_anim=False,path_mode='STRIP',use_custom_props=False)
if 'render' in sys.argv:k.review('tractor',[('rear',(0,-8,1.42),(0,-1,1.24),42,0),('walk',(3.5,3.57,1.66),(0,.5,1.15),72,0)])
