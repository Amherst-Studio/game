"""Run like shuttle.py with fireengine.npz in src beside townbus.npz."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).parent))
sys.dont_write_bytecode=True
import shuttle as k
from shuttle import (bpy,scene,pt,box,skin,tube,sign,kit,begin,bake,work,out,np,Vector,pi,cos,sin,
                     black,rubber,red,silver,white,steel,glass,yellow,trim,deck,amber,lamp)
k.npz=np.load(work/'src/fireengine.npz')
def pumper(lod):
    near=lod==0
    box(black,0,0,.445,1.38,5.41,.28,.09)
    box(red,0,-.012,1.074,1.969,5.376,.537,.107)
    # Rolled cab brow, dark drip rail and seam under the roof.
    profile=[(.435,2.475),(2.603,2.475),(2.603,2.58),(2.577,2.677),(2.506,2.746),(2.398,2.778),(.529,2.778),(.435,2.707)]
    skin([[pt(x,y,z) for y,z in profile] for x in [-.967,.967]],white)
    box(white,0,1.512,2.575,2.01,2.171,.195,.097)
    box(white,0,1.487,2.695,1.998,2.091,.092,.095)
    box(black,0,1.536,2.474,2.015,2.211,.049,.107)
    box(white,0,1.535,2.773,1.879,2.136,.066,.126)
    box(red,0,.42,1.78,1.96,.104,1.396)
    box(steel,0,1.53,.819,1.876,2.21,.065)
    box(black,0,2.51,1.298,1.791,.266,.22,.049)
    box(glass,0,2.611,1.935,1.865,.025,1.12)
    box(black,0,2.61,1.921,.061,.064,1.188)
    box(black,0,2.603,2.456,1.91,.1,.054)
    box(red,0,2.628,.874,1.98,.264,.866,.116)
    box(red,0,2.597,1.318,1.968,.237,.07,.105)
    box(rubber,0,2.647,1.36,1.879,.084,.028,.034)
    box(steel,0,2.757,.88,1.173,.035,.749,.069,1)
    if near:
        for s in (-1,1):
            box(rubber,s*.801,2.76,.889,.358,.028,.579,.038,1)
            for z in [.676,1.109]:
                box(silver,s*.788,2.78,z,.283,.018,.115,.027,1)
                box(red,s*.788,2.792,z,.252,.012,.087,.019,1)
            box(black,s*.531,2.841,.436,.205,.017,.103,.037,1)
            box(steel,s*.531,2.85,.436,.127,.002,.06,.014,1)
            for i in range(4):
                tube(steel,(s*(.21+i*.072),2.841,.459),(s*(.21+i*.072),2.849,.459),.018,8)
            box(black,s*.81,2.662,.573,.318,.204,.015,.025)
        box(black,0,2.842,.446,.341,.015,.146,.015,1)
        box(white,0,2.85,.446,.301,.002,.115,.015,1)
    box(white,0,2.752,1.195,1.937,.034,.104)
    box(black,0,2.769,.898,1.12,.038,.715,.051,1)
    box(silver,0,2.685,.442,2.017,.318,.245,.094)
    box(rubber,0,2.826,.379,1.624,.045,.068,.019)
    box(black,0,1.92,2.839,1.443,.338,.066,.03)
    for s in (-1,1):
        box(red if s<0 else lamp,s*.48,1.92,2.901,.42,.31,.078,.039)
        box(steel,s*.48,1.92,2.865,.438,.321,.018,.04)
        box(silver,s*.167,1.92,2.903,.315,.296,.07,.04)
        box(black,s*.922,2.536,1.907,.156,.2,1.17,.07)
        box(black,s*.949,.517,1.932,.106,.142,1.156)
        box(black,s*.973,1.547,1.929,.057,.111,1.168)
        box(black,s*.966,1.51,1.373,.068,1.976,.12)
        box(white,s*.969,1.515,1.225,.076,2.093,.098)
        for y,d in [(.999,.878),(2.04,.909)]:
            box(glass,s*.979,y,1.944,.022,d,.999)
            if lod!=2:
                for u in [-1,1]:
                    box(black,s*.994,y+u*(d/2-.013),1.93,.022,.045,1.051)
                    box(black,s*.986,y+u*(d/2-.012),1.069,.017,.01,.51)
                box(black,s*.994,y,2.447,.03,d,.062)
                box(black,s*.994,y,1.431,.03,d,.049)
                box(black,s*.993,y-.306,1.306,.022,.173,.056,.012,0)
                box(silver,s*1.004,y-.306,1.305,.012,.132,.017)
                if near:
                    box(deck,s*.515,y-.122,1.176,.496,.445,.136,.053)
                    box(black,s*.515,y-.326,1.496,.491,.123,.657,.072,1)
                    box(deck,s*.515,y-.291,1.876,.281,.137,.207,.052,1)
        box(black,s*.791,2.756,.915,.395,.053,.304,.041,1)
        box(lamp,s*.79,2.78,.914,.256,.024,.158,.027,1)
        box(amber,s*.95,2.78,.916,.051,.026,.151,.015,1)
        if lod!=2:
            sign(3,s*.994,1.61,1.044,1.564,.227,s)
            for y in [.665,2.464]:
                tube(silver,(s*1.004,y,.904),(s*1.004,y,1.374),.015)
            tube(steel,(s*.946,2.384,1.63),(s*1.068,2.376,1.679),.021)
            tube(steel,(s*1.069,2.376,1.679),(s*1.069,2.376,1.989),.017)
            box(black,s*1.065,2.359,1.873,.09,.177,.332,.035,0)
            box(silver,s*1.065,2.267,1.873,.076,.013,.299,.026,1)
            tube(black,(s*.47-.16,2.663,1.333),(s*.47+.166,2.654,1.63),.014)
            tube(black,(s*.47-.36,2.655,1.455),(s*.47+.334,2.655,1.69),.018)
            for x in (.72,.848):
                tube(steel,(s*x,2.79,.914),(s*x,2.799,.914),.064,16)
                tube(lamp,(s*x,2.799,.914),(s*x,2.803,.914),.049,16)
            for q in [.629,1.516,2.481]:
                for h in [.915,1.342]:
                    box(silver,s*.99,q,h,.022,.062,.056,.008,0)
            for z in [.367,.571]:box(silver,s*.886,1.119,z,.218,1.353,.055,.023)
            box(black,s*.795,1.137,.585,.097,1.362,.46)
            for i in range(6):box(steel,s*.928,.702+.152*i,.603,.149,.045,.009)
            box(black,s*.824,2.834,.455,.235,.027,.089,.028,1)
            box(amber,s*.824,2.849,.455,.142,.002,.051,.014,1)
        for y in [-1.77,2.24]:
            if not lod:box(rubber,s*.869,y-.421,.285,.253,.044,.29)
            if lod==2:continue
            for j in range(12):
                a,b=pi*j/12,pi*(j+1)/12
                ends=[(s*.97,y+.432*cos(t),.382+.432*sin(t)) for t in (a,b)]
                tube(silver,*ends,.031,6)
                p,q=ends
                i=len(k.vs)
                k.vs.extend([pt(*p),pt(*q),pt(q[0],q[1],.812),pt(p[0],p[1],.812)])
                k.face([i,i+1,i+2,i+3] if s<0 else [i+3,i+2,i+1,i],red)
    if near:
        kit(7,np.array([-.68,3.88,1.74]),np.array([-.515,2.267,1.489]),np.ones(3)*.824)
        tube(black,(-.515,2.267,1.489),(-.515,2.433,1.204),.055)
    if lod!=2:
        for i in range(13):box(silver,0,2.794,.602+.049*i,1.016,.024,.017)
        for x in [-.474,-.157,.157,.474]:box(steel,x,2.788,.905,.021,.022,.641)
        for x in [-.763,-.382,0,.382,.763]:box(amber,x,2.602,2.627,.108,.033,.059,.023,1)
        box(red,0,2.802,.907,.638,.019,.165,.022,1)
        sign(4,0,2.814,.907,.59,.146)
    # Pump console and three compartment shutters per flank.
    box(red,0,-1.168,1.58,1.959,3.094,1.407,.049)
    box(steel,0,-1.144,2.302,1.842,2.967,.053,.047)
    for s in (-1,1):
        box(red,s*.83,-.47,.607,.329,1.668,.45)
        box(red,s*.83,-2.438,.607,.329,.446,.45)
        box(silver,s*.869,-.479,.379,.272,1.711,.083)
        box(steel,s*.98,-.011,1.517,.037,.767,1.302)
        box(white,s*.992,-1.506,.882,.036,2.245,.068)
        for y in (-2.299,-1.55,-.801):
            box(black,s*.975,y,1.581,.021,.711,1.266)
            box(silver,s*.995,y,1.577,.02,.658,1.219)
            if lod!=2:
                box(black,s*1.007,y,1.063,.004,.308,.062)
                box(silver,s*1.01,y,1.058,.002,.242,.023)
                for i in range(14 if near else 5):
                    box(steel,s*1.007,y,1.128+i*(.074 if near else .204),.005,.637,.009)
        if lod==2:continue
        for i in range(3):
            y=-.253+i*.234
            n=20 if near else 8
            for c,x,r in [(black,.998,.092),(white,1.001,.074)]:
                tube(c,(s*x,y,1.934),(s*(x+.004),y,1.934),r,n)
            if near:
                tube(black,(s*1.007,y,1.934),(s*1.007,y-.038+i*.023,1.978),.006,6)
            for z,c in [(1.151,red),(1.404,yellow)]:
                tube(black,(s*.983,y,z),(s*1.001,y,z),.089,n)
                tube(c,(s*1.001,y,z),(s*1.006,y,z),.072,n)
                tube(silver,(s*1.006,y,z),(s*1.01,y,z),.044,8)
        if near:
            for y in [-.356,.322]:
                tube(silver,(s*.998,y,.911),(s*.998,y,2.177),.016,8)
            for h in [1.005,1.534,2.097]:
                box(silver,s*1.002,-.019,h,.011,.645,.018)
            for y in [-2.412,-1.004,-.457,.066]:
                box(steel,s*.993,y,.593,.011,.382,.323,.016,0)
                box(red,s*1.002,y,.593,.009,.358,.301,.013,0)
                box(black,s*1.008,y,.682,.004,.123,.035)
            for i in range(8):
                box(silver,s*.99,-1.17+i*.22,2.236,.026,.071,.042)
            for y in [-2.474,-1.172,.128]:
                box(amber,s*1.002,y,.818,.016,.124,.048,.02,0)
        for i in range(7):
            y=-.295+i*.094
            tube(black,(s*.998,y,1.695),(s*1.007,y,1.695),.033,8)
            box(lamp,s*1.004,y,1.609,.011,.065,.027)
        tube(silver,(s*.944,-2.639,2.401),(s*.944,.317,2.401),.022)
        for y in [-2.599,-1.17,.274]:tube(silver,(s*.944,y,2.231),(s*.944,y,2.401),.024)
    # Ladder rails, rungs and fabric hose lengths.
    for x in [-.824,-.349]:
        for z in (2.404,2.515):box(silver,x,-1.182,z,.056,3.019,.089,.013)
    if lod!=2:
        for i in range(12):tube(silver,(-.834,-2.568+i*.249,2.5),(-.345,-2.568+i*.249,2.5),.023)
    for i in range(5):
        x=-.142+.209*i
        tube(trim if i%2 else yellow,(x,-2.651,2.43),(x,.292,2.43),.094,20 if near else 8)
        if not lod:
            tube(steel,(x,-2.724,2.43),(x,-2.536,2.43),.099,20)
            tube(black,(x,-2.727,2.43),(x,-2.724,2.43),.074,16)
    box(red,0,-2.704,1.31,1.923,.054,1.911)
    box(silver,0,-2.734,.33,2.02,.192,.13,.046)
    for s in (-1,1):
        box(red,s*.784,-2.746,.6,.233,.032,.188,.042,1)
        box(amber,s*.94,-2.74,.6,.054,.037,.19,.012,1)
        box(red,s*.77,-2.751,2.08,.18,.033,.13,.026,1)
        if lod!=2:
            for i in range(6):
                z=.792+i*.213
                j=len(k.vs)
                k.vs.extend([pt(x,-2.741,h) for x,h in [(0,z),(.929*s,z-.378),(.929*s,z-.273),(0,z+.105)]])
                k.face([j,j+1,j+2,j+3] if s>0 else [j+3,j+2,j+1,j],yellow)
            for h in [.612,2.097]:
                box(black,s*.773,-2.749,h,.284,.029,.172,.031,1)
                box(red,s*.773,-2.769,h,.234,.017,.121,.018,1)
            tube(steel,(s*.893,-2.762,.692),(s*.893,-2.762,1.891),.019)
    if lod!=2:sign(4,0,-2.742,2.142,-.785,.228)
    # Angle the windshield and A-pillars, keeping the lower lights and bumper fixed.
    for p in k.vs:
        if p.y<-2.36 and 1.38<p.z<2.47:
            p.y+=.088*(p.z-1.38)
        p.y=max(-2.85,min(2.83,p.y))
        p.x=max(-1.11,min(1.11,p.x))


def make():
    for lod in range(3):
        k.lod=lod
        begin()
        pumper(lod)
        body=bake('Pumper_LOD'+str(lod),[16000,4500,750][lod])
        k.parts.append([body,None,None])
    # Local light cover at the pre-existing flash point. Two millimeters clear.
    k.lod=0
    begin()
    box(red,0,0,0,.424,.314,.082,.041)
    cover=bake('PumperLens_LOD0',260)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=str(out/'Pumper.fbx'),use_selection=True,object_types={'MESH'},
        apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
        axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,
        add_leaf_bones=False,bake_anim=False,path_mode='STRIP',use_custom_props=False)
    if 'render' not in sys.argv:return
    cover.hide_render=True
    for lod in range(3):
        k.lod=lod
        begin()
        k.wheel()
        k.parts[lod][1]=bake('CoachWheel_LOD'+str(lod),[900,200,48][lod])
    k.review('pumper',[('shoulder',(4.9,1.15,1.63),(0,0,1.37),73,0),('rear',(-4.8,-6.1,2.7),(0,-.3,1.39),56,0)])
if __name__=='__main__':make()
