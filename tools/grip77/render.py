"""blender -b --factory-startup -P tools/grip77/render.py [-- quick | measure]
Static poses, in rig meters before the uniform Stature27 scale. No game clips.
"""
import bpy, json, math, re, subprocess, tempfile, sys
poses={}
from pathlib import Path
from mathutils import Vector as V, Matrix, Quaternion as Q
from mathutils.bvhtree import BVHTree
out=Path('../_builds/grip77/round2').resolve()
out.mkdir(exist_ok=True)
def load(path):
    with tempfile.TemporaryDirectory(dir='tools/grip77') as folder:
        file=Path(folder)/'model.fbx'
        file.write_bytes(subprocess.check_output(['git','show','HEAD:Assets/'+path+'.fbx']))
        bpy.ops.import_scene.fbx(filepath=str(file.resolve()),use_anim=False)
    return list(bpy.context.selected_objects)
bpy.ops.wm.read_factory_settings(use_empty=True)
X,Y,Z=map(V,[(1,0,0),(0,1,0),(0,0,1)])
B=Matrix((-X,-Z,Y))
def unit(v):return v.normalized()
def flat(v,n):return v-n*v.dot(n)
def rot(n,a):return Q(n,math.radians(a))
def frame(z,y):
    z=unit(z)
    x=unit(y.cross(z))
    return Matrix((x,z.cross(x),z)).transposed().to_quaternion()
def limit(v,d):return unit(v)*min(v.length,d)
def clamp(x,l=0,h=1):return max(l,min(x,h))
def smooth(x):return clamp(x)**2*(3-2*clamp(x))
def nums(s):return [float(t.strip('f ')) for t in s.split(',')]
table=Path('Assets/Amherst/Arms29Hands.cs').read_text()
def vectors(s):return [V(nums(v)) for v in re.findall(r'new\(([^()]+)\)',s)]
def grip(row):
    line=table.split('Frame77[] grips77={')[1].splitlines()[row+1].replace('Vector3.forward','new(0,0,1)')
    v=vectors(line)
    radii=[float(t)*.001 for t in re.findall(r'\),([\d.]+)f?,',line)]
    return v[0]*.001,unit(v[1]),v[2]*.001,radii[0],radii[1],v[-1 if row==7 else 4]*.001 if row>=7 else V(),v[5]*.001 if row>=9 else V()
def clay(o,c):
    m=bpy.data.materials.new('clay')
    m.diffuse_color=(*c,1)
    o.data.materials.clear()
    o.data.materials.append(m)
def prop(name):
    pts,faces=[],[]
    if name=='pistol':
        text=Path('Assets/Amherst/Guns27Art.cs').read_text()
        for args in re.findall(r'Box\(steel,([^)]*)\)',text):
            x,a,b,c,d=nums(args)
            i=len(pts)
            pts.extend(V((u,v,w)) for w in (c,d) for v in (a,b) for u in (-x,x))
            faces.extend([i+j for j in face] for face in [(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)])
        i=len(pts)
        pts.extend(vectors(text.split('int o=v.Count;')[1].split('int[] q=')[0].replace('new Vector3','new')))
        indices=[i+int(n) for n in text.split('int[] q={')[1].split('}')[0].split(',')]
        faces.extend(indices[j:j+3] for j in range(0,len(indices),3))
    else:
        for o in load('Resources/Props32Wheels/'+name):
            o.hide_render=True
            if o.type!='MESH' or not o.data.name.endswith('LOD0'):continue
            i=len(pts)
            pts.extend(B.transposed()@(o.matrix_world@v.co) for v in o.data.vertices)
            faces.extend([i+j for j in reversed(p.vertices)] for p in o.data.polygons)
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([B@p for p in pts],[],[f[::-1] for f in faces])
    o=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(o)
    clay(o,(.05,.065,.085) if row>=7 else (.44,.22,.075))
    o.hide_render=True
    return o,BVHTree.FromPolygons(pts,faces)

# Apply world rotations to the imported bind hierarchy. B flips handedness.
def pos(n):return worlds[n][0]
def turn(n,q):
    anchor=pos(n)
    for k in children[n]:
        p,t=worlds[k]
        worlds[k]=(anchor+q@(p-anchor),q@t)
def apply():
    for n,(p,q) in worlds.items():
        b=bones[n]
        for parent in b.parent_recursive:
            if parent.name in worlds:
                q=worlds[parent.name][1].inverted()@q
                break
        a=b.bone.matrix_local.to_quaternion()
        b.rotation_mode='QUATERNION'
        b.rotation_quaternion=a.inverted()@Q((q.w,*(B@-V(q[1:]))))@a
def collar(side,direction,amount):
    n='clavicle_'+side
    v=pos('upperarm_'+side)-pos(n)
    q=v.rotation_difference(direction)
    turn(n,Q().slerp(q,min(1,math.radians(amount)/max(.00001,q.angle))))
def reach(a,b,c,goal,pole):
    u=(pos(b)-pos(a)).length
    v=(pos(c)-pos(b)).length
    line=goal-pos(a)
    d=clamp(line.length,abs(u-v)+.0005,u+v-.0005)
    line=unit(line)
    t=(u*u-v*v+d*d)/(2*d)
    pivot=line*t+unit(flat(pole,line))*math.sqrt(max(0,u*u-t*t))
    turn(a,(pos(b)-pos(a)).rotation_difference(pivot))
    turn(b,(pos(c)-pos(b)).rotation_difference(line*d-pivot))
def hand(side,center,axis,along,radius,pole=None):
    sign=1 if side=='r' else -1
    a,b,c=[n+'_'+side for n in ('upperarm','lowerarm','hand')]
    digits=[[f+'_0'+str(j)+'_'+side for j in (1,2,3)] for f in ('thumb','index','middle','ring','pinky')]
    index,middle,pinky=[pos(digits[i][0]) for i in (1,2,4)]
    across=unit(index-pinky)
    length=flat(middle-pos(c),across)
    size=length.length
    delta=frame(axis,along)@frame(across,length).inverted()
    offset=delta@(length*1.09+unit(length).cross(across)*sign*(radius+size*.31)+across*((index+pinky)*.5-pos(c)).dot(across))
    line=center-offset-pos(a)
    goal=pos(a)+limit(line,((pos(b)-pos(a)).length+(pos(c)-pos(b)).length)*.975)
    if pole=='offset':return center-offset
    if pole is None:return goal-pos(a)-line
    knuckles=delta@(middle-pos(c))
    target=delta@worlds[c][1]
    down=unit(flat(-Y,unit(line)))
    pole=flat(unit(pole),unit(line))
    if center.y<pos(a).y+.25:pole+=down*max(0,.24-pole.dot(down))
    reach(a,b,c,goal,pole)
    bend=math.degrees((pos(c)-pos(b)).angle(knuckles))
    if bend>48:
        down=unit(flat(-Y,unit(line)))
        wish=flat(-unit(knuckles),unit(line))
        if center.y<pos(a).y+.25:wish-=down*min(0,wish.dot(down))
        reach(a,b,c,goal,pole+wish*(.38*smooth((bend-48)/15)))
    fore=unit(pos(c)-pos(b))
    twist=target@worlds[c][1].inverted()
    roll=Q((twist.w,*(fore*fore.dot(V(twist[1:]))))).normalized()
    turn(b,Q().slerp(roll,.55))
    turn(c,target@worlds[c][1].inverted())
    center=pos(c)+offset
    palm=unit(delta@length).cross(axis)*sign
    cylinder=q@shaft if sign>0 else axis
    gaps=[]
    for i,joints in enumerate(digits):
        skin=size*(.22,.082,.135,.135,.17)[i]
        contact=radius+skin+(.005 if i==4 and row==8 and sign>0 else .003 if i==4 and row==5 and sign>0 else 0)
        if i==0 and radius<size*.19:contact+=size*.04
        if sign<0 and i==0 and row>=9:contact+=.007 if row==9 else .016
        if sign<0 and row==9 and i==2:contact+=.005
        if sign>0 and row==10 and i==0:contact+=.007
        if sign>0 and row==9 and i in (0,4):contact+=.002
        if sign>0 and row==7 and i==3:contact+=.004
        one,two,last=joints
        distal=unit(pos(last)-pos(two))
        tip=size*(.19 if i==0 else .145)
        if i==1 and sign>0 and gun:
            forward=q@Z
            guard=unit(forward+palm*(.12 if row==9 else .22+.115*small if row==11 else .17+(.15 if row==8 else .065)*small))
            span=(pos(two)-pos(one)).length+(pos(last)-pos(two)).length
            goal=center+q@(trigger-right)-palm*(skin+(.003 if row==10 else 0))
            hinge=goal-unit(forward*.45+palm)*tip if aim else pos(one)+guard*span
            old=worlds[last][1]
            reach(one,two,last,hinge,-palm)
            target=unit(goal-pos(last)) if aim else guard
            turn(last,(worlds[last][1]@old.inverted()@distal).rotation_difference(target))
        else:
            old=worlds[last][1]
            for j,n in enumerate(joints):
                segment=pos(joints[j+1])-pos(n) if j<2 else worlds[last][1]@old.inverted()@distal*tip
                radial=flat(pos(n)-center,cylinder)
                d=max(.0001,radial.length)
                lift=clamp((center+cylinder*(size*.28)-pos(n)).dot(cylinder)*.7/segment.length,-.68,.68) if not i else 0
                span=segment.length*math.sqrt(1-lift*lift)
                cos=clamp((d*d+span*span-contact*contact)/(2*d*span)) if j==2 else math.sqrt(max(0,1-(contact/d)**2))
                tangent=unit(radial).cross(cylinder)*(-sign if i==0 else sign)
                target=(-unit(radial)*cos+tangent*math.sqrt(1-cos*cos))*span+cylinder*(lift*segment.length)
                turn(n,segment.rotation_difference(target))
        pad=pos(last)+unit(target)*tip
        pt=q.inverted()@(pad-center)+(right if sign>0 else left)
        near,normal,_,dist=tree.find_nearest(pt)
        # A pistol's outer grip encloses the firing fingers.
        gap=math.copysign(dist,(pt-near).dot(normal))-skin
        if sign<0 and row in (7,8):gap=flat(pad-center,axis).length-radius-skin
        gaps.append(round(1000*gap,1))
    across=flat(pos(b)-pos(a),unit(pos(c)-pos(a)))
    angle=round(math.degrees(math.atan2(-across.y,sign*across.x)))
    edge=1000
    if eyes:
        cam=Y*1.648+(X*.15+Z*.095 if stock else Z*.16)
        t=math.tan(math.radians(((45 if row==10 else 50 if row==11 else 48) if aim else 62)/2))
        for k in range(21):
            pt=pos(a).lerp(pos(b),k/20)-cam
            edge=min(edge,round(1000*max(abs(pt.x)-t*pt.z*16/9,abs(pt.y)-t*pt.z)))
    print(who,name,stage,eyes,side,'edge',edge,'angle',angle,'bend',round(math.degrees(fore.angle(knuckles))),'height',round(1000*(pos(b)-pos(a)).y),'pads',gaps,flush=True)
    return center

def pose():
    global q,worlds,small
    worlds={n:(p,Q()) for n,p in rest.items()}
    cam=Y*1.648+(X*.15+Z*.095 if stock else Z*.16)
    small=clamp((.56-((pos('upperarm_r')-pos('lowerarm_r')).length+(pos('lowerarm_r')-pos('hand_r')).length))/.12)
    if gun:
        if aim:
            for k in children['pelvis']:worlds[k]=(pos(k)-Y*.028,worlds[k][1])
            turn('spine_03',rot(Y,30 if stock else 10)@rot(X,8))
            if stock:turn('neck_01',rot(Z,-19)@rot(X,12))
            turn('head',rot(Z,-16 if stock else -5)@rot(X,14 if stock else 4)@worlds['head'][1].inverted())
            collar('r',Z+Y,17 if stock else 12)
        chest=(pos('upperarm_r')+pos('upperarm_l'))*.5
        pocket=pos('upperarm_r')+Z*(.059+.03*small)+X*(-.031+.075*small)+Y*.039
        center=(pocket+right-butt if stock else chest+Z*min(.565,.98*((pos('upperarm_r')-pos('lowerarm_r')).length+(pos('lowerarm_r')-pos('hand_r')).length))+Y*(.116-.028*small)+X*.072) if aim else pos('pelvis')+(V((.14+.035*small,.235-.13*small,.422+.065*small)) if stock else V((.065,.19,.47)))
        q=Q() if aim else frame(Z-Y*(.84-.12*small)-X*(.17 if stock else .04),Y)
        if eyes:
            height=[.053,.055,.033,.073,.092][row-7]-right.y+(.022 if row==7 else .05 if row==10 else .028)
            center=cam+(V((0,-height,right.z-butt.z+.025 if stock else .45)) if aim else V((.145 if stock else .095,-.15,.38 if stock else .41)))
            q=Q() if aim else rot(Y,-32 if stock else -4)@rot(X,36-small)
        along=q@(Z-X*(.55 if stock else .16))
    else:
        wind,hit,follow=stage=='wind',stage=='hit',stage=='follow'
        strike=smooth(.1/.65) if wind else float(hit or follow)
        weight=0 if stage=='carry' else 1-smooth(.02/(1-.19-{2:.13/.46,5:.32/.8,6:.50/1.15}[row])) if follow else 1
        if wind or hit or follow:
            twist=(22-30*strike-22*follow)*weight
            turn('pelvis',rot(Y,twist*.3))
            turn('spine_03',rot(Y,twist*.7))
            turn('head',worlds['head'][1].inverted())
        chest=(pos('upperarm_r')+pos('upperarm_l'))*.5
        arc=V((.19+.04*small,-.06,.285)).lerp(V((0,-.15,.445)),strike).lerp(V((-.075-.016*small,-.235+.09*small,.29-.095*small)),float(follow))
        center=(pos('pelvis')+V((.13,.105,.33))).lerp(chest+arc,weight)
        cut=unit(V((.1,1,-.26))).slerp(unit(V((-.18,.12,1))),strike)
        axis=unit(V((-.62,.54,.48))).slerp(cut.slerp(unit(V((-.84,-.31+.39*small,.65+.04*small))),float(follow)),weight)
        if eyes:
            center=cam+V((.145,-.15,.345)).lerp(V((.04,-.115,.36)),weight*strike)
            center+=weight*((1-strike)*V((.025,.012,-.022))+float(follow)*V((-.09,-.024,0)))
            axis=unit(V((-.76,.55,.24) if row==6 else (-.42,.83,.35))).slerp(unit(V((-.43,.02,.90) if follow else (-.29,.13,.95))),weight*strike)
        along=unit(X.cross(axis))
        q=frame(axis,-along)
        if stage!='carry':collar('r',center-pos('upperarm_r'),12*weight)
    axis=q@(unit(Y+Z*.58) if row in (9,10) else shaft)
    direction=q@X if stock else q@(Z+X*.39) if gun else along
    support=q@Z if stock else axis
    if not gun:
        amount=weight*strike
        direction=rot(axis,12+amount*(101-14*small))@along
        along=rot(axis,-amount*(125-22*small if stage=='follow' and not eyes else 118))@along
    if stock and aim and not eyes:
        left.z-=small*(.075 if row==11 else .05)
    goal=center+q@(left-right)
    collar('l',goal-pos('upperarm_l'),20)
    if eyes:
        for side,point,ax,way,radius,sign in [('r',center,axis,along,r1,1),('l',goal,support,direction,r2,-1)]:
            n='upperarm_'+side
            b=pos('lowerarm_'+side)
            length=(b-pos(n)).length+(b-pos('hand_'+side)).length
            wrist=hand(side,point,ax,way,radius,'offset')
            shift=wrist+(V((.51,-.04,-.79)) if sign==1 and not gun else V((sign*(.32+.17*small),.075*small,-.917+.075*small)) if sign==1 or gun and not stock else V((-.22,-.195,-.805)))*length-pos(n)
            for k in children[n]:worlds[k]=(pos(k)+shift,worlds[k][1])
            bones[n].location=bones[n].bone.matrix_local.to_quaternion().inverted()@(B@(worlds[n][1].inverted()@shift))
    else:
        for side in ('r','l'):bones['upperarm_'+side].location=V()
        center+=hand('l',goal,support,direction,r2)
    spread=.84 if eyes else (.73 if stock else 1.24) if aim else (.73+small*.88 if stock else .73) if gun else .8
    outside=q@X if gun else X
    origin=hand('r',center,axis,along,r1,outside*spread-Y)-q@right
    hand('l',origin+q@left,support,direction,r2,-outside*(.18 if stock else spread)-Y)
    obj.matrix_world=Matrix.Translation(B@origin)@(B@q.to_matrix()@B.transposed()).to_4x4()
    if stock:
        back=origin+q@butt
        chest=pos('spine_05') if eyes else (pos('upperarm_r')+pos('upperarm_l'))*.5
        def clearance(pt,a,b,r):
            d=b-a
            return (pt-a-d*clamp((pt-a).dot(d)/d.length_squared)).length-r
        def gap(p):
            return min(clearance(p,pos('pelvis'),chest,.125),clearance(p,pos('lowerarm_r'),pos('hand_r'),.05),1 if eyes else (p-pos('head')).length-.083)
        print('stock',who,name,stage,eyes,'back',back,'chest',chest,round(1000*min(gap(back.lerp(origin+q@muzzle,k/32)) for k in range(33))))
    poses[tag+('eyes' if eyes else 'world')]={
        'origin':list(origin),'rotationWXYZ':list(q),
        'bones':{n:{'position':list(p),'bindDeltaWXYZ':list(t)} for n,(p,t) in worlds.items()}}
    apply()
    bones['pelvis'].location=bones['pelvis'].bone.matrix_local.to_quaternion().inverted()@(B@(-Y*.028 if aim else V()))
    bones['head'].scale=(.001,)*3 if eyes else (1,)*3
    return cam

scene=bpy.context.scene
scene.render.engine='BLENDER_WORKBENCH'
shade=scene.display.shading
shade.light='STUDIO'
shade.color_type='MATERIAL'
shade.show_cavity=True
shade.cavity_type='WORLD'
scene.world=bpy.data.worlds.new('Studio')
scene.world.color=(.31,.36,.42)
shade.background_type='WORLD'
scene.render.resolution_percentage=100
bpy.ops.object.camera_add()
camera=scene.camera=bpy.context.object
camera.data.clip_start=.015
def shot(tag,at,direction,fov,width=640,height=360):
    scene.render.resolution_x=width
    scene.render.resolution_y=height
    camera.location=B@at
    camera.rotation_euler=(B@direction).to_track_quat('-Z','Y').to_euler()
    camera.data.lens=18*height/width/math.tan(math.radians(fov/2))
    scene.render.filepath=str(out/(tag+'.png'))
    bpy.ops.render.render(write_still=True)
props={}
for row,name in [(9,'shotgun'),(7,'pistol'),(8,'revolver'),(10,'rifle'),(11,'smg'),(2,'bat'),(5,'axe'),(6,'sledgehammer')]:
    props[row]=(name,*prop(name))
for who in ['Cameron','Grace']:
    objs=load('MetaHumans/People/'+who+'/'+who+'_near')
    for o in objs:
        if o.type=='MESH':
            clay(o,(.56,.285,.17) if o.name.endswith('headbody') or o.name in ('Grace_near','Cameron_near') else (.045,.025,.02) if 'hair' in o.name else (.105,.165,.26))
    arm=next(o for o in objs if o.type=='ARMATURE')
    bones=arm.pose.bones
    rest={b.name:B.transposed()@b.head for b in bones if b.name in ('head','spine_03','spine_05','neck_01','pelvis') or re.match('^(clavicle|upperarm|lowerarm|hand|thumb|index|middle|ring|pinky)_',b.name)}
    children={n:[k for k in rest if k==n or bones[n] in bones[k].parent_recursive] for n in rest}
    for row,(name,obj,tree) in props.items():
        gun,stock=row>=7,row>=9
        right,shaft,left,r1,r2,trigger,butt=grip(row)
        muzzle=vectors(table.split('muzzle70={')[1].split('};')[0])[row-7] if gun else V()
        obj.hide_render=False
        for stage in (['aim','carry'] if gun else ['carry','wind','hit','follow']):
            aim=stage=='aim'
            tag=who+'-'+name+'-'+stage+'-'
            for eyes in (False,True):
                left=grip(row)[2]
                cam=pose()
                if 'measure' in sys.argv:continue
                if eyes:
                    shot(tag+'eyes',cam,Z,(45 if row==10 else 50 if row==11 else 48) if aim else 62)
                else:
                    target=Y*(1.46 if who=='Cameron' else 1.24)+Z*.40
                    if stock and not aim:target-=Y*.19
                    if stage=='wind':target+=Y*.14
                    for view,direction in [('front',-Z),('right',-X)]:
                        shot(tag+view,target-direction*2.6,direction,34 if stock and not aim else 29 if gun else 39)
                    if aim and who=='Cameron':
                        if row==9:
                            shot('match1',V((.95,1.72,2.25)),V((-.37,-.09,-1)),32,800,450)
                        if row==7:
                            shot('match2',V((.29,1.615,-.62)),Z,30,633,243)
                            shot('match3',V((.50,1.68,-1.75)),Z,45,824,464)
                        if row==10:shot('match4',V((.437,1.64,-1.36)),Z,35,773,422)
            if 'quick' in sys.argv and row==7:break
        obj.hide_render=True
        if 'quick' in sys.argv and row==7:break
    for o in objs:o.hide_render=True
    if 'quick' in sys.argv:break
if 'quick' not in sys.argv:
    (out/'poses.json').write_text(json.dumps(poses,indent=2))
