"""Headwear family. Blender -b --factory-startup -t 3 -P millinery.py -- WORK"""
import bpy,sys,math,pathlib,struct,zlib
from math import sin,cos,pi,sqrt,exp
import numpy as np
from mathutils import Vector
root=pathlib.Path(sys.argv[sys.argv.index('--')+1]).resolve()
out=root/'out'
def maps():
    weave=bpy.data.images.load(str(root/'weave.png'))
    weave.colorspace_settings.name='Non-Color'
    w=np.array(weave.pixels[:]).reshape(weave.size[1],weave.size[0],4)[:,:,0]
    rng=np.random.default_rng(412)
    base=np.zeros((1024,1024,3))
    height=np.zeros((1024,1024))
    mask=np.zeros((1024,1024,4))
    y,x=np.indices((256,256))
    yarn=w[y%len(w),x%w.shape[1]]
    yarn=(yarn-yarn.mean())/yarn.std()
    for i,(c,s,m) in enumerate([
        ((184,142,85),51,0),((80,49,41),54,0),((206,201,181),38,0),((41,43,48),144,0),
        ((181,136,68),151,168),((80,76,67),42,0),((81,46,52),34,0),((217,214,202),33,0),
        ((80,113,105),65,0),((196,86,39),122,0),((51,41,37),46,0),((93,68,51),65,0),
        ((181,83,39),71,0),((81,82,49),44,0),((70,71,76),126,172),((154,58,43),36,0)]):
        at=np.s_[256*(i//4):256*(i//4+1),256*(i%4):256*(i%4+1)]
        rough=rng.normal(size=x.shape)
        cloud=np.sin(.07*x+.055*y+np.cos(.12*x))*np.cos(.115*y)+np.sin(.028*x-.086*y)
        value=cloud*2.2+rough*2.1+yarn*3
        relief=rough*.032+yarn*.07
        if i==0:
            # Two-over-two braid and darker occluded reed crossings.
            a=(x+y*.64)*pi/4
            b=(x-y*.64)*pi/4
            plait=np.where(np.sin(a*.5)*np.sin(b*.5)>0,np.cos(a),np.cos(b))
            value+=plait*18+np.sin(y*1.85)*7+np.sin(.24*y)*6
            relief+=plait*.44
        if i==4:
            braid=np.sin((x+y*.36)*.74)
            value+=braid*15
            relief+=braid*.26
        if i==10:
            strand=np.sin(x*2.2+.75*np.sin(.065*y)+.015*y)
            value+=strand*7+np.sin(x*.35+np.sin(.04*y))*5
            relief+=strand*.17
        if i==12:
            speck=np.maximum(0,rough-1.4)
            value+=cloud*5+np.sin(x*.16+.5*np.sin(y*.035))*4-speck*19
            relief+=speck*.13
        if i==13:
            value+=np.sin(x*.38+np.sin(.058*y))*18
            relief+=np.sin(x*.38+np.sin(.058*y))*.48
        if i==5:
            stripe=np.cos((abs(x%12-6)+y)*1.57)
            value+=stripe*10+np.sin(x*.13)*4
            relief+=stripe*.15
        if i in (3,9,14):
            relief*=.23
            value*=.53
            scratches=np.maximum(0,np.cos(y*2.26+.15*np.sin(x*.19))-.982)*np.maximum(0,cloud)*460
            value+=scratches
            relief-=scratches*.008
        if i in (1,2,3,5,6,7,8,9):
            for row in [10,16,239,245]+([53,89,126,163,199] if i==8 else []):
                line=np.exp(-.78*(y-row)**2)
                stitch=line*(x%4<3)
                value+=stitch*32-line*14
                relief+=stitch*.47-line*.23
        base[at]=c+value[:,:,None]
        if i==11:
            # Manila, corrugated stock and a two-ink tomato roundel.
            base[at]=[181,145,97]+value[:,:,None]
            rad=np.hypot(x-128,y-128)
            seal=(rad<90)&(rad>83)|(rad<76)&(rad>73)
            tomato=np.hypot((x-128)*.91,y-122)<48
            stem=((abs(x-128)<5)&(abs(y-175)<14))|((abs(x-128)<27)&(abs(y-159-.4*abs(x-128))<6))
            base[at][seal|tomato]=[144,53,40]+value[seal|tomato,None]
            base[at][stem]=[62,84,58]+value[stem,None]
        height[at]=relief
        mask[at]=[m,245,0,s]
        mask[at][:,:,1]-=np.clip(-value*.55,0,38)
        mask[at][:,:,3]+=rough*4+cloud*5
    dy,dx=np.gradient(height)
    normal=np.stack((-dx,-dy,np.ones_like(x,shape=height.shape)),axis=2)
    normal/=np.linalg.norm(normal,axis=2,keepdims=True)
    def save(name,pixels):
        def chunk(t,data):
            return struct.pack('>I',len(data))+t+data+struct.pack('>I',zlib.crc32(t+data))
        raw=b''.join(b'\0'+row.tobytes() for row in np.clip(pixels,0,255).astype('B')[::-1])
        (out/('Trims_'+name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',1024,1024,8,6 if pixels.shape[2]==4 else 2,0,0,0))+chunk(b'IDAT',zlib.compress(raw,7))+chunk(b'IEND',b''))
    save('Base',np.clip(base,30,230));save('Normal',127.5+127.5*normal);save('Mask',mask)
def model(name,far):
    vs=[];faces=[];uv=[]
    def patch(n,m,kind,point,repeat=1,reverse=False):
        start=len(vs)
        for j in range(m+1):
            for i in range(n+1):
                u=i/n;v=j/m
                vs.append(point(u,v))
                a=1-abs(1-u*repeat%2)
                uv.append(((256*(kind%4)+5+a*246)/1024,(256*(kind//4)+5+v*246)/1024))
                k=len(vs)-1
                if i*j:
                    face=(k-n-2,k-n-1,k,k-1)
                    faces.append(face[::-1] if reverse else face)
    def ring(kind,profile,n,shape=None,repeat=2):
        def point(u,v):
            a=2*pi*u
            rad,z,*extra=profile[round(v*(len(profile)-1))]
            r=rad*.001
            q=(extra[0]*.001 if extra else r)
            p=Vector((r*sin(a),-q*cos(a),z*.001))
            return shape(a,v,p) if shape else p
        patch(n,len(profile)-1,kind,point,repeat)
    def brim(kind,w,d,drop,n,rows):
        def point(u,v):
            a=(u-.5)*2.84
            t=sin(v*pi*.5)
            fac=cos(a*1.08)
            z=.011-drop*t-.010*sin(a)**2*t-.002*v**6
            return ((.101+(w-.101)*t)*sin(a),-(.107+(d-.107)*t)*cos(a),z)
        patch(n,rows,kind,point,2,True)
    if name=='Straw':
        def reed(a,t,p):
            f=max(0,(p.xy.length-.115)/.095)
            p.z+=.034*max(0,-cos(a))**10+.009*cos(a)+f*(.019*sin(a)**2-.018*cos(a)+.007*sin(3*a+.8)+.005*cos(5*a+.32))+.002*sin(4*a+t*5)
            return p
        ring(0,[(208,-3,199),(210,0,201),(206,4,197),(175,5,169),(137,3,141),(99,4,116)] if not far else [(210,0,201),(103,4,117)],14 if far else 32,reed,4)
        def crown(a,t,p):
            p.x*=1-.05*cos(2*a)*sin(t*pi)
            p.z+=.008*max(0,-cos(a))**6*(1-t)+.004*sin(3*a+.2)*t-.014*max(0,1-p.xy.length/.064)
            return p
        ring(0,[(103,1,119),(103,12,118),(99,48,114),(94,91,109),(89,105,104),(80,110,95),(65,109,78),(42,102,48),(.5,104)] if not far else [(103,2,118),(94,94,107),(70,109,83),(.5,99)],14 if far else 32,crown)
        ring(1,[(104,8,120),(105,10,121),(103,33,119),(102,36,117)] if not far else [(105,8,121),(103,36,119)],14 if far else 32,crown)
        if not far:
            for side in [-1,1]:
                patch(7,4,1,lambda u,v:(.106+.016*sin(u*pi)+.005*sin(2*pi*v),side*u*.061-.01,.021+(v-.5)*(.012+.027*u)+side*.007*u))
            patch(4,3,1,lambda u,v:(.114+.004*sin(u*pi),-.02+.02*u,.007+.03*v))
    if name=='Captain':
        def mil(a,t,p):
            p.y-=.017*t
            p.z+=.016*cos(a)*sin(t*pi)+.002*sin(7*a)*sin(t*pi)
            return p
        ring(3,[(106,0,117),(108,5,119),(113,36,125),(112,40,124)] if not far else [(105,0,116),(112,40,124)],12 if far else 24)
        ring(2,[(103,33,112),(125,61,129),(138,82,139),(140,94,140),(135,100,136),(121,103,125),(78,108,80),(.5,105)] if not far else [(102,32,115),(140,93,140),(.5,110)],12 if far else 28,mil)
        brim(3,.113,.166,.021,10 if far else 24,2 if far else 5)
        if not far:
            ring(3,[(140,90,141),(141,93,142),(139,96,140)],28,lambda a,t,p:mil(a,.43,p))
            for row in (0,1):
                patch(24,3,4,lambda u,v:(.113*sin((u-.5)*2.97),-(.125+.003*sin(pi*v))*cos((u-.5)*2.97),.014+.007*row+.006*v+.012*(2*u-1)**2))
    if name=='Driver':
        def slant(a,t,p):
            p.y-=.021*sin(pi*t)
            p.z-=.026*cos(a)*sin(t*pi)+.002*cos(8*a)*sin(pi*t)
            return p
        ring(5,[(101,0,115),(109,7,119),(110,18,120),(128,35,133),(135,51,137),(128,70,130),(97,87,101),(52,97,58),(.5,98)] if not far else [(102,0,116),(135,50,137),(93,84,99),(.5,98)],12 if far else 28,slant)
        brim(3,.107,.163,.006,10 if far else 20,2 if far else 4)
        if not far:
            ring(3,[(98,-3,110),(105,0,119),(108,6,121),(110,14,123)],24)
            ring(5,[(9,96),(8,100),(.5,102)],20)
            for a in [pi*.5,pi*1.5]:
                patch(2,6,5,lambda u,v:((.136*cos(v*1.54)+.002)*sin(a),-.021+u*.006,.052+.048*sin(v*1.54)))
    if name=='Beret':
        def tilt(a,v,p):
            p.x+=.021*v
            p.z+=.012*sin(a)*sin(v*pi)+.004*cos(5*a+.4)*sin(v*pi)
            return p
        ring(3,[(99,0,115),(103,12,118)],10 if far else 24)
        ring(6,[(101,7,116),(128,8,131),(139,15,138),(140,32,138),(125,48,123),(84,59,90),(42,64),(.5,62)] if not far else [(101,7,116),(141,15,137),(127,48,123),(.5,62)],10 if far else 28,tilt)
        if not far:ring(6,[(6,61),(4,73),(.5,74)],20,lambda a,t,p:p+Vector((.028,0,0)))
    if name=='Toque':
        ring(7,[(103,0,114),(105,5,115),(103,58,113),(106,65,116)] if not far else [(104,0,114),(106,66,116)],12 if far else 28)
        def pleat(a,t,p):
            f=1+(.02 if far else .079)*cos(15*a)*sin(pi*t)+.017*sin(5*a)
            p.x*=f;p.y*=f;p.z+=.007*cos(4*a+.55)*t
            return p
        ring(7,[(101,55,112),(108,78,114),(112,130,116),(112,191,116),(110,221,113),(102,230,107),(79,235,82),(46,232),(.5,228)] if not far else [(102,55,112),(113,185,117),(101,231,107),(.5,232)],16 if far else 60,pleat)
    if name=='Bucket':
        def curl(a,t,p):
            p.z+=(.008*sin(3*a)+.006*cos(5*a))*max(0,(p.xy.length-.1)/.06)
            return p
        ring(8,[(158,0,161),(160,4,163),(133,25,142),(109,47,123),(105,53,119),(99,106,112),(96,123,106),(91,128,101),(72,131,80),(.5,128)] if not far else [(160,2,163),(108,45,120),(93,126,102),(.5,129)],12 if far else 28,curl,3)
        ring(3,[(112,45,126),(111,52,124),(109,64,121)] if not far else [(112,45,126),(109,64,121)],12 if far else 24)
        if not far:
            ring(8,[(161,0,164),(160,3,163)],28,curl)
    if name=='Hardhat':
        def shell(a,t,p):
            p.z+=max(0,1-abs(sin(a))*3)*.009*t
            p.y-=.023*max(0,cos(a))**6*max(0,1-t*5)
            p.z-=.008*max(0,cos(a))**6*max(0,1-t*5)
            return p
        ring(9,[(132,2,146),(132,8,146),(113,19,128),(112,44,126),(108,84,120),(92,116,108),(65,139,74),(37,149,42),(.5,152)] if not far else [(131,2,146),(113,19,128),(102,104,115),(65,137,74),(.5,153)],12 if far else 28,shell)

        if not far:
            for x in (-.041,0,.041):
                def ridge(u,v):
                    a=(v-.5)*2.15
                    return (x+(u-.5)*.023,.119*sin(a),.044+(.103-.27*abs(x)+.017*sin(pi*u))*cos(a))
                patch(6,12,9,ridge)
            ring(9,[(115,17,130),(114,25,129)],24)
    if name=='Wig':
        def lock(u,v):
            a=2*pi*u+.26*sin(pi*v)
            edge=.25*cos(a)+.37*max(0,cos(a))**3-.09
            theta=edge+(1.566-edge)*v
            puff=.014*sin(3*a+v)+.006*cos(13*a-1.8*v)
            r=(.12+puff)*cos(theta)
            return (r*sin(a)-.014*v,-r*cos(a)*1.1-.003,.119+.155*sin(theta)-.038*max(0,-cos(a))*(1-v))
        patch(16 if far else 40,7 if far else 12,10,lock,4)
        for side in (-1,1):
            def brow(u,v):
                x=.012+.051*u
                return (side*x,-.113+.026*u*u-.005*sin(pi*v),.148+.009*sin(u*pi)-.003*u+.015*(v-.5))
            patch(5 if far else 13,1 if far else 4,10,brow)
        if not far:
            for i in range(16):
                def strand(u,v):
                    a=(i+.1+.96*u)/16
                    p=Vector(lock(a,.035+.89*v))
                    d=Vector((p.x,p.y,p.z-.11)).normalized()
                    return p+d*(.002+.011*sin(u*pi)*sin(v*pi)) +Vector((0,0,-(.011+.019*sin(5*i+u*2)**2)*(1-v)**4))
                patch(4,9,10,strand)
    if name in ('LanternHead','Gourd','StemCap'):
        suit=name=='Gourd'
        if name=='StemCap':
            ring(12,[(109,0,121),(112,12,123),(104,42,116),(89,65,101),(61,79,72),(.5,83)] if not far else [(111,0,121),(82,66,96),(.5,83)],10 if far else 24,lambda a,t,p:p+Vector((0,0,.004*cos(9*a))))
        else:
            n=(16 if suit else 12) if far else (44 if suit else 40)
            m=(10 if suit else 8) if far else (19 if suit else 16)
            def skin(u,v):
                a=2*pi*u
                theta=(v-.5)*(2.28 if suit else 2.91)
                ribs=12 if suit else 10
                bump=.928+.075*cos(ribs*a+.13*sin(theta*4))+.011*sin(a*3)
                r=cos(theta)**.78*bump
                return ((.424 if suit else .21)*r*sin(a),-(.371 if suit else .21)*r*cos(a),(.375 if suit else .169)*(1+sin(theta)/(.909 if suit else 1))+.008*cos(ribs*a)*cos(theta))
            start=len(faces)
            patch(n,m,12,skin,4)
            fs=faces[start:];del faces[start:]
            omitted=set()
            for j in range(m):
                for i in range(n):
                    x=(i+.5)/n;z=(j+.5)/m
                    if suit:
                        cut=((abs(x-.5)-.25)/.054)**2+((z-.603)/.321)**2<1
                    else:
                        across=min(x,1-x)
                        cut=((across-.05)/.028)**2+((z-.505)/.072)**2<1
                        if far:cut=across<.079 and .5<z<.625
                    if cut:omitted.add((i,j))
                    else:faces.append(fs[j*n+i])
            if not far:
                edge=set()
                for i,j in sorted(omitted):
                    face=fs[j*n+i]
                    for k,(ii,jj) in enumerate([(i,j-1),(i+1,j),(i,j+1),(i-1,j)]):
                        if (ii%n,jj) not in omitted:edge.update((face[k],face[(k+1)%4]))
                for index in edge:
                    i=index%(n+1);j=index//(n+1)
                    cx=(.25 if i<n/2 else .75) if suit else (.05 if i<n/2 else .95)
                    cy=.603 if suit else .518
                    rx,ry=(.058,.317) if suit else (.029,.055)
                    phi=math.atan2((j/m-cy)/ry,(i/n-cx)/rx)
                    vs[index]=skin(cx+rx*cos(phi),cy+ry*sin(phi))
                for i,j in sorted(omitted):
                    face=fs[j*n+i]
                    for k,(ii,jj) in enumerate([(i,j-1),(i+1,j),(i,j+1),(i-1,j)]):
                        if (ii%n,jj) in omitted:continue
                        a,b=Vector(vs[face[k]]),Vector(vs[face[(k+1)%4]])
                        def lip(u,v):
                            p=a.lerp(b,u)
                            return (p.x*(1-.072*v),p.y*(1-.072*v),p.z)
                        patch(1,2,1 if suit else 0,lip)
                if suit:
                    def welt(u,v):
                        p=Vector(skin(u,.972+v*.028));p.x*=1.016;p.y*=1.016;return p
                    patch(44,2,13,welt,4)
        if not suit:
            def stem(a,v,p):
                p.x+=.018*v*v
                p.y+=.006*v
                p.z+=.078 if name=='StemCap' else .33
                return p
            ring(13,[(32,0),(19,9),(13,24),(14,48),(.5,49)] if not far else [(27,0),(13,48),(.5,48)],8 if far else 20,stem)
    if name in ('Cello','Pack'):
        cello=name=='Cello'
        # A double-curved back shell. Coordinates are millimeters from the case bottom.
        def section(rows,n,kind,exponent=.63,offset=(0,0,0)):
            def point(u,v):
                f=u*2*pi
                x,y,z=rows[round((len(rows)-1)*v)]
                def signed(a):return math.copysign(abs(a)**exponent,a)
                return ((x*signed(sin(f))+offset[0])*.001,(-y*signed(cos(f))+offset[1])*.001,(z+offset[2])*.001)
            patch(n,len(rows)-1,kind,point,3)
        def tape(points,width,kind,across=(1,0,0)):
            def point(u,v):
                p=Vector(points[round((len(points)-1)*v)])
                return (p+Vector(across)*((u-.5)*width))*.001
            patch(1,len(points)-1,kind,point)
        if cello:
            profile=[(1,1,0),(135,77,4),(184,105,26),(213,121,68),(225,133,146),(219,135,218),
                     (201,132,279),(161,125,333),(144,119,386),(149,119,426),(178,122,478),(182,118,560),
                     (169,110,625),(138,101,673),(90,87,709),(72,74,749),(62,64,872),(58,61,1011),
                     (74,76,1065),(79,79,1164),(72,72,1213),(58,62,1239),(35,37,1248),(1,1,1250)]
            section([profile[i] for i in [0,2,4,6,8,11,13,15,17,18,20,22,23]] if far else profile,12 if far else 24,3,.74)
            if not far:
                for sign in (-1,1):
                    tape([(sign*(x+2),0,z) for x,y,z in profile],8,14,(0,1,0))
                    for x,z in [(222,142),(203,273),(181,560),(64,887),(78,1140)]:
                        section([(1,1,-15),(6,17,-12),(6,17,13),(1,1,16)],8,14,.43,(x*sign,0,z))
                    tape([(sign*x,y+1,z) for x,y,z in [(42,97,23),(52,130,130),(45,131,277),(35,121,433),(43,120,507),(36,112,625),(15,85,710)]],7,14)
                tape([(-148,0,396),(-187,0,398),(-201,0,416),(-208,0,500),(-193,0,513),(-180,0,513)],33,11,(0,1,0))
        else:
            body=[(1,1,0),(132,75,4),(161,106,29),(167,108,148),(155,107,228),(158,98,326),(164,110,467),(154,100,538),(114,73,580),(1,1,588)]
            section(body[::2]+[body[-1]] if far else body,12 if far else 20,6,.55)
            section([(125,89,492),(165,114,520),(173,118,585),(134,90,615),(1,1,620)] if not far else [(163,110,505),(166,119,597),(1,1,620)],10 if far else 20,8,.44)
            section([(1,1,0),(119,28,21),(127,32,194),(121,29,218),(1,1,229)] if not far else [(110,31,0),(124,32,199),(1,1,217)],8 if far else 16,8,.39,(0,123,63))
            if not far:
                for sign in [-1,1]:
                    section([(1,1,0),(32,68,14),(35,74,182),(30,69,216),(1,1,223)],14,6,.53,(sign*154,0,32))
                    tape([(sign*91,y,z) for y,z in [(119,589),(125,536),(117,459),(112,370),(117,294),(157,271),(159,196),(158,105),(134,67),(97,32)]],21,3)
                    section([(1,1,-21),(17,6,-18),(17,6,18),(1,1,21)],8,3,.4,(sign*91,120,395))
                    tape([(sign*91,128,389),(sign*91,128,401)],26,14)
                    for z in [126,286]:
                        tape([(sign*91,162,z),(sign*153,109,z+12),(sign*192,41,z+18),(sign*192,-51,z+22),(sign*119,-102,z+42)],18,3,(0,0,1))
                for z in (226,250,274):
                    tape([(-121,150,z),(0,157,z+2),(121,150,z)],7,3,(0,0,1))
                tape([(-55,119,557),(0,122,554),(55,119,557)],12,11,(0,0,1))
        for sign in [-1,1]:
            path=[(49,-20,491),(82,-133,554),(113,-241,595),(124,-333,577),(127,-407,491),(121,-444,385),(120,-446,300),(148,-386,217),(191,-295,160),(166,-161,108),(100,-44,94)]
            if cello:path=[(x,y-32,z+307) for x,y,z in path]
            if far:path=path[::2]
            def strap(u,v):
                x,y,z=path[round(v*(len(path)-1))]
                roll=max(0,min(1,(v-.58)*6))
                width=.037 if cello else .046
                return (sign*(x*.001+(u-.5)*width*(1-roll)),y*.001,z*.001+roll*(u-.5)*width)
            patch(1,len(path)-1,3,strap)
            if not far:
                tape([(sign*x,y-4,z+4) for x,y,z in path[1:7]],32 if not cello else 26,11 if cello else 8)
                x,y,z=path[6]
                section([(1,1,-16),(23,5,-12),(23,5,12),(1,1,16)],8,14,.4,(sign*x,y-4,z))
    def cable(points,r,kind,sides=5):
        def point(u,v):
            i=round(v*(len(points)-1))
            tangent=(Vector(points[min(i+1,len(points)-1)])-Vector(points[max(0,i-1)])).normalized()
            axis=tangent.cross(Vector((0,1,0))).normalized()
            if axis.length<.01:axis=Vector((1,0,0))
            bit=tangent.cross(axis)
            return Vector(points[i])+r*(cos(2*pi*u)*axis+sin(2*pi*u)*bit)
        patch(sides,len(points)-1,kind,point)
    def paper(w,h,d,pos,angle,kind,cut=0):
        x,y,z=pos
        def point(u,v):
            a,b=[(-w,-h),(w,-h),(w,h),(-w,h),(-w,-h)][round(u*4)]
            return (x+a*cos(angle)-b*sin(angle),y+(v-.5)*d,z+h+b*cos(angle)+a*sin(angle))
        start=len(vs)
        patch(4,1,kind,point)
        for off in [0,5]:
            indices=[]
            for i in range(4):
                indices.append(len(vs));vs.append(vs[start+i+off])
                uv.append(((256*(kind%4)+10+(235 if i in (1,2) else 0))/1024,(256*(kind//4)+10+(235 if i>1 else 0))/1024))
            if kind==11 and name!='Pizza':
                for k in indices:
                    a,b=uv[k]
                    uv[k]=(a,(512+6+((b*1024-512)*.105))/1024)
            faces.append(tuple(indices[::-1] if off else indices))
    if name=='Folder':
        paper(.158,.114,.002,(0,.013,0),0,11)
        paper(.151,.112,.02,(.001,0,.006),.01,7)
        paper(.16,.105,.002,(0,-.013,.002),0,11)
        paper(.044,.013,.002,(-.09,.013,.212),0,11)
        if not far:
            for i in range(6):paper(.145,.11,.0006,((i-2)*.002,.002*i-.009,.011+.002*sin(i)),.027*cos(4*i),7 if i!=2 else 2)
            paper(.032,.007,.001,(-.088,.011,.222),0,7)
            paper(.159,.004,.029,(0,0,.001),0,11)
            # Folded nickel paper clip at the upper edge.
            for i in range(1):
                cable([(.108,-.015,.174),(.108,-.015,.218),(.113,-.015,.224),(.119,-.015,.218),(.119,-.015,.188),(.113,-.015,.185),(.112,-.015,.211)][:7-i*3],.0011,14,4)
    if name=='Phones':
        for side in [-1,1]:
            profile=[(.071,.012),(.072,.041),(.081,.046),(.088,.043),(.09,.039),(.098,.039),(.102,.034),(.103,.021),(.104,.001)] if not far else [(.07,.041),(.094,.042),(.102,.001)]
            def pad(u,v):
                x,r=profile[round(v*(len(profile)-1))];x*=.915
                return (side*x,r*cos(2*pi*u),.05+r*1.14*sin(2*pi*u))
            patch(8 if far else 20,len(profile)-1,3,pad)
            if not far:
                patch(20,1,14,lambda u,v:(side*(.089+.004*v),.04*cos(2*pi*u),.05+.046*sin(2*pi*u)))
        def band(u,v):
            a=(v-.5)*pi
            return (.089*sin(a),.034*(u-.5),.068+.118*cos(a)+.003*sin(u*pi))
        patch(1 if far else 3,10 if far else 22,3,band)
        if not far:
            patch(1,18,11,lambda u,v:(.084*sin((v-.5)*2.4),.039*(u-.5),.068+.114*cos((v-.5)*2.4)))
    if name=='Whistle':
        # The whistle hangs by its mouthpiece. Cord origin is the sternum.
        for sign in (-1,1):
            pts=[(0,0,.04),(sign*.035,.011,.112),(sign*.065,.057,.211),(sign*.09,.123,.274),(sign*.095,.19,.286),(sign*.068,.255,.266),(0,.269,.256)]
            cable([pts[0],pts[3]] if far else pts,.0027,3,3 if far else 4)
        paper(.009,.017,.014,(0,0,.017),0,14)
        def drum(u,v):
            x,r=[(-.011,.001),(-.011,.013),(.011,.013),(.011,.001)][round(3*v)]
            return (x,r*cos(2*pi*u),.013+r*sin(2*pi*u))
        patch(8 if far else 20,3,14,drum)
        if not far:
            paper(.007,.004,.001,(0,-.008,.027),0,3)
            ring(4,[(6,42),(6,47),(2,51)],20)
            cable([(.007*sin(i*pi/8),0,.05+.007*cos(i*pi/8)) for i in range(17)],.0014,14,5)
    if name=='Yarn':
        def ball(u,v):
            f=(v-.5)*3.116;a=u*pi*2
            r=.0495+.0015*cos(11*a+5*f)
            return (r*cos(f)*sin(a),r*cos(f)*cos(a),.05+r*sin(f))
        patch(8 if far else 20,5 if far else 9,6,ball,3)
        for sign in [-1,1]:
            cable([(sign*-.012,0,.041),(sign*.061,.008,.21)],.003,4,4 if far else 10)
        def knit(u,v):
            return ((u-.5)*.127+.055,.035-.107*sin(v*pi*.59)+.008*sin(u*7),.087-.202*v+.006*cos(4*u*pi))
        patch(3 if far else 9,2 if far else 8,6,knit)
        if not far:
            for i in range(4):
                cable([(.049*cos(j*pi/6)*cos(i*.47),.049*cos(j*pi/6)*sin(i*.47),.05+.049*sin(j*pi/6)) for j in range(13)],.0018,15,3)
    if name=='Slipper':
        def boot(a,t,p):
            p.y-=.084-.072*max(0,(t-.51)/.49) if p.z>.02 else .084
            p.x=math.copysign(.063*(abs(p.x)/.063)**.53,p.x)
            p.x+=.003*sin(a)*cos(a)
            return p
        ring(3,[(58,1,145),(60,16,145)],8 if far else 20,boot)
        def upper(a,t,p):
            p=boot(a,t,p)
            p.z-=.02*max(0,-cos(a))*t
            return p
        ring(6,[(62,13,145),(63,38,145),(62,61,137),(62,94,119),(61,111,92),(60,123,79),(58,128,74)] if not far else [(62,13,145),(63,70,139),(59,125,82)],8 if far else 20,upper)
    if name=='Pizza':
        # Folded corrugated flaps. A slightly proud lid and a half-moon thumb tab.
        paper(.208,.208,.043,(0,0,0),0,2)
        paper(.21,.21,.007,(0,-.025,-.002),0,11)
        if not far:
            paper(.055,.008,.001,(0,-.029,.371),0,15)
            for sign in [-1,1]:
                paper(.034,.001,.018,(sign*.11,-.001,0),0,3)
                paper(.019,.001,.007,(sign*.175,-.006,.417),0,3)
            paper(.043,.003,.015,(0,-.019,.003),0,11)
            for sign in [-1,1]:paper(.035,.009,.002,(sign*.162,-.03,.01),0,15)
        for k,(x,y,z) in enumerate(vs):vs[k]=(x,z-.208,.022-y)
    if name=='Placard':
        paper(.26,.2,.009,(0,0,0),0,11)
        for side in (-1,1):
            pts=[(side*.18,-.008,.373),(side*.18,.015,.407),(side*.08,.125,.557),(side*.071,.201,.59),(0,.24,.571)]
            cable([pts[0],pts[3]] if far else pts,.003,3,4 if far else 6)
            if not far:
                paper(.016,.014,.002,(side*.18,-.006,.36),0,11)
                paper(.022,.005,.002,(side*.224,-.006,.024),side*.19,2)
        if not far:paper(.258,.002,.008,(0,0,.398),0,1)
    if name=='Goose':
        # The campus bird's own control rings and stance, sampled more densely.
        import runpy
        class Plumage:
            def poly(self,q,slot,color,smooth=False):
                kind={'#2a2724':10,'#6d5d4b':10,'#7a6854':1,'#8b7965':1,'#b3a68f':2,'#e8e4da':7}.get(color,3)
                ids=[]
                for x,y,z in q:
                    ids.append(len(vs));vs.append((x,y,z))
                    uv.append(((kind%4*256+122+x*230)/1024,(kind//4*256+119+y*110+z*67)/1024))
                faces.append(tuple(ids))
            def tube(self,a,b,r,s,n,slot,color,caps=True):
                a=Vector(a);b=Vector(b)
                if not caps:return
                if a.z>.7:
                    def bill(u,v):
                        height=.014*(1-v)+.006*v
                        return ((.023-.01*v)*sin(2*pi*u),-.355-.099*v,.795-.014*v+height*cos(2*pi*u))
                    patch(8 if far else 20,2,3,bill)
                    return
                axis=(b-a).normalized()
                t=axis.cross(Vector((1,0,0))).normalized()
                offset=t.cross(axis)
                def point(u,v):
                    return a.lerp(b,v)+(t*cos(u*2*pi)+offset*sin(u*2*pi))*(r+(s-r)*v)
                patch(8 if far else 20,1,3,point)
        bird=runpy.run_path(str(pathlib.Path(__file__).with_name('goose.py')))
        bird['lod0'](Plumage(),8 if far else 24)
        def feather(x,y,z,w,d,h,kind):
            def point(u,v):
                a=2*pi*u;f=(v-.5)*3.136
                return (x+w*sin(a)*cos(f),y+d*sin(f),z+h*cos(a)*cos(f)+.046*sin(f)*d/.25)
            patch(8 if far else 20,3 if far else 6,kind,point)
        def neck(u,v):
            rows=[(-.19,.362,.085),(-.226,.41,.076),(-.261,.468,.054),(-.282,.525,.04),(-.291,.618,.032),(-.292,.705,.029),(-.297,.756,.032),(-.312,.788,.038)]
            y,z,r=rows[round(v*(len(rows)-1))]
            return (r*sin(2*pi*u),y-r*cos(2*pi*u),z)
        patch(8 if far else 20,7,10,neck)
        feather(0,-.323,.79,.043,.061,.047,10)
        for side in (-1,1):
            feather(side*.04,-.34,.808,.007,.007,.007,3)
            feather(side*.039,-.323,.778,.006,.034,.013,7)
            if not far:
                feather(side*.106,.029,.371,.055,.226,.094,10)
                for k in range(4):
                    feather(side*(.136-.009*k),.15+.034*k,.345+.018*k,.019,.132,.024,10 if k>1 else 5)
                patch(5,2,10,lambda u,v:(side*.05+(u-.5)*.059*v,.019-.082*v+.008*sin(pi*u)*v,.02-.012*v))
                for k in (-1,0,1):cable([(side*.05,.018,.02),(side*.05+.027*k,-.066,.008)],.004,10,6)
    mesh=bpy.data.meshes.new(name+'_LOD'+str(int(far)))
    mesh.from_pydata(vs,[],faces);mesh.update()
    uvmap=mesh.uv_layers.new()
    for loop in mesh.loops:uvmap.data[loop.index].uv=uv[loop.vertex_index]
    # Weld the repeat seam for continuous weighted shading. Keep UVs on face corners.
    import bmesh
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00001)
    bm.to_mesh(mesh);bm.free()
    for face in mesh.polygons:face.use_smooth=True
    obj=bpy.data.objects.new(mesh.name,mesh)
    bpy.context.collection.objects.link(obj)
    target=dict(Captain=.12,Driver=.10,Beret=.07,Bucket=.13,Hardhat=.16)
    if name in target:
        scale=target[name]/obj.dimensions.z
        for v in mesh.vertices:v.co.z*=scale
    if name=='Hardhat':
        for v in mesh.vertices:v.co.y*=.95
    mesh.update()
    bpy.context.view_layer.update()
    mesh.set_sharp_from_angle(angle=math.radians(54))
    print(mesh.name,len(mesh.loop_triangles),[round(v,3) for v in obj.dimensions])
    return obj
def export(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    objects=[model(name,far) for far in (False,True)]
    for o in objects:o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'EMPTY','MESH'},
        apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
        axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,
        add_leaf_bones=False,bake_anim=False,path_mode='STRIP',use_custom_props=False)
if __name__=='__main__':
    maps()
    for name in ['Goose','Yarn','Slipper','Pizza','Placard','Folder','Whistle','Phones','Cello','Pack','Wig','LanternHead','Gourd','StemCap','Straw','Captain','Driver','Beret','Toque','Bucket','Hardhat']:export(name)
