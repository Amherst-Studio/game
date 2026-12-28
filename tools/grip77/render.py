"""Run from the worktree with blender -b --factory-startup -P tools/grip77/render.py -- render."""
from pathlib import Path
import math, re, sys
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).parent))
from measure import bpy, V, Matrix, load
from mathutils.bvhtree import BVHTree
out=Path('../_builds/grip77/after').resolve()
out.mkdir(exist_ok=True)
def color(o,rgb):
    m=bpy.data.materials.new('clay')
    m.use_nodes=True
    m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(*rgb,1)
    m.diffuse_color=(*rgb,1)
    o.data.materials.clear()
    o.data.materials.append(m)
def unit(a):return a.normalized()
def flat(a,z):return a-z*a.dot(z)
def aim(b,old,new):
    b.matrix=Matrix.Translation(b.head)@old.rotation_difference(new).to_matrix().to_4x4()@Matrix.Translation(-b.head)@b.matrix
    bpy.context.view_layer.update()
bad=[]
for name,row in [('axe',5),('hammer',3),('revolver',8),('rifle',10)]:
    parts=[]
    for o in load(name):
        if o.type=='MESH' and o.data.name.endswith('LOD0'):
            parts.append((len(o.data.vertices),[o.matrix_world@v.co for v in o.data.vertices],[list(p.vertices) for p in o.data.polygons]))
    os=load('hero')
    arm=next(o for o in os if o.type=='ARMATURE')
    skin=next(o for o in os if o.name.endswith('headbody'))
    for o in os:o.hide_render=o!=skin
    color(skin,(.6,.31,.19))
    def bone(f,j=1):return arm.pose.bones[f+'_0'+str(j)+'_r']
    w=arm.pose.bones['hand_r'].head
    import bmesh
    bm=bmesh.new()
    bm.from_mesh(skin.data)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if (skin.matrix_world@v.co-w).length>.28],context='VERTS')
    bm.to_mesh(skin.data)
    bm.free()
    z=unit(bone('index').head-bone('pinky').head)
    a=bone('middle').head-w
    y=-unit(a.cross(z))
    x=unit(y.cross(z))
    size=flat(a,z).length
    table=Path('Assets/Amherst/Arms29Hands.cs').read_text()
    line=table.split('Frame77[] grips77={')[1].splitlines()[row+1].replace('Vector3.forward','new(0,0,1)')
    def vec(s):return V(tuple(float(t.strip('f')) for t in s.split(',')))
    vs=[vec(s) for s in re.findall(r'new\(([^()]+)\)',line)]
    flare=float(line.split('flare:')[1].split(')')[0])*.001 if 'flare:' in line else 0
    radius=float(line.split('),')[1].split(',')[0].strip('f'))*.001
    c=w+x*size*1.09+y*(radius+size*.31)+z*(.5*(bone('index').head+bone('pinky').head)-w).dot(z)
    def model(p):
        u,v,t=p
        return V((-u,-t,v))
    k=unit(model(vs[1]))
    j=unit(flat(V((0,-1,0)) if row>=7 else V((0,0,-1)),k))
    # Unity's right vector points away from the palm.
    h=j.cross(k)
    def world(p):
        p-=model(vs[0])*.001
        return c+x*j.dot(p)-y*h.dot(p)+z*k.dot(p)
    points=[]
    polygons=[]
    for _,vertices,faces in parts:
        data=bpy.data.meshes.new(name)
        data.from_pydata([world(p.copy()) for p in vertices],[],faces)
        obj=bpy.data.objects.new(name,data)
        bpy.context.collection.objects.link(obj)
        base=len(points)
        points.extend(v.co.copy() for v in data.vertices)
        polygons.extend([[base+i for i in face] for face in faces])
        color(obj,(.19,.09,.035) if row!=8 else (.12,.15,.18))
    tree=BVHTree.FromPolygons(points,polygons)
    for i,f in enumerate(('thumb','index','middle','ring','pinky')):
        bones=[bone(f,n) for n in (1,2,3)]
        thick=size*((.26 if radius<size*.19 else .22) if i==0 else .17 if i==4 else .082 if i==1 else .135)
        for n,b in enumerate(bones):
            d=bones[n+1].head-b.head if n<2 else unit(b.head-bones[1].head)*size*(.19 if i==0 else .145)
            r=flat(b.head-c,z)
            lift=min(.68,max(-.68,((c+z*size*.28-b.head).dot(z)/d.length)*.7)) if i==0 else 0
            length=d.length*math.sqrt(1-lift*lift)
            contact=radius+thick+(flare if i==4 else 0)
            cosine=math.sqrt(max(0,1-(contact/max(contact,r.length))**2))
            if n==2:cosine=min(1,max(0,(r.length_squared+length**2-contact**2)/(2*r.length*length)))
            tangent=z.cross(unit(r))*(1 if i else -1)
            target=(-unit(r)*cosine+tangent*math.sqrt(1-cosine*cosine))*length+z*lift*d.length
            if i==1 and row>=7:
                forward=x*(-j.y)+z*(-k.y)
                guard=unit(forward+y*.17)
                if n==0:
                    u=d.length
                    v=(bones[2].head-bones[1].head).length
                    span=u+v-.0005
                    reach=(u*u-v*v+span*span)/(2*span)
                    pivot=guard*reach+unit(flat(-y,guard))*math.sqrt(u*u-reach*reach)
                    target=pivot
                else:target=guard*span-pivot if n==1 else guard
            aim(b,d,target)
        pad=b.head+unit(target)*d.length
        distance=tree.find_nearest(pad)[3]
        gap=1000*(distance-(size*.22 if i==0 else thick))
        if not -4<=gap<8:bad.append((name,f,'pad',gap))
        print(name,f,'pad mm',round(gap,2))
    mesh=skin.evaluated_get(bpy.context.evaluated_depsgraph_get())
    for f in ['thumb','index','middle','ring','pinky']:
        ids={skin.vertex_groups[f+'_0'+str(n)+'_r'].index for n in (1,2,3)}
        gaps=[]
        for v in mesh.data.vertices:
            if any(g.group in ids and g.weight>.45 for g in v.groups):
                pt=mesh.matrix_world@v.co
                pos,normal,_,dist=tree.find_nearest(pt)
                gaps.append(math.copysign(dist*1000,normal.dot(pt-pos)))
        if not -4<=min(gaps)<8:bad.append((name,f,'skin',min(gaps)))
        print(name,f,'nearest mm',round(min(gaps),2),sum(d<-4 for d in gaps),flush=True)
    if 'quick' in sys.argv:continue
    scene=bpy.context.scene
    scene.render.engine='CYCLES'
    scene.cycles.samples=4
    scene.cycles.use_denoising=True
    scene.render.resolution_x=scene.render.resolution_y=520
    scene.render.resolution_percentage=100
    scene.world=bpy.data.worlds.new('Studio')
    scene.world.color=(.48,.52,.59)
    bpy.ops.object.camera_add()
    cam=scene.camera=bpy.context.object
    cam.data.lens=95
    for sign,side in [(1,'inside'),(-1,'outside')]:
        cam.location=c+unit(y*sign+x*.42+z*.14)*.70
        cam.rotation_euler=(c-cam.location).to_track_quat('-Z','Y').to_euler()
        bpy.ops.object.light_add(type='AREA',location=cam.location+z*.28)
        light=bpy.context.object
        light.data.energy=13
        light.data.shape='DISK'
        light.data.size=.52
        light.rotation_euler=(c-light.location).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath=str(out/(name+'-'+side+'.png'))
        bpy.ops.render.render(write_still=True)
        light.hide_render=True

if bad:raise ValueError(bad)
print('GRIP77 PASS: 20 pads and 20 skin patches')
