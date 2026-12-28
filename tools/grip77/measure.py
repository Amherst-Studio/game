"""Blender FBX measurements. Pass -- sections volume for sections and geometric centers."""
import bpy, subprocess, tempfile, sys
from pathlib import Path
from mathutils import Vector as V, Matrix
import numpy as np
def load(name):
    path='Assets/'+('MetaHumans/People/Cameron/Cameron_near' if name=='hero' else 'Resources/Props32Wheels/'+name)+'.fbx'
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with tempfile.TemporaryDirectory(dir='tools/grip77') as d:
        f=Path(d)/'model.fbx'
        f.write_bytes(subprocess.check_output(['git','show','HEAD:'+path]))
        bpy.ops.import_scene.fbx(filepath=str(f.resolve()),use_anim=False)
    return list(bpy.context.scene.objects)
if __name__=='__main__' and '--' not in sys.argv:
    for name in 'axe bat hammer crowbar sledgehammer rifle shotgun smg revolver hero'.split():
        for o in load(name):
            if o.type=='ARMATURE':
                for b in o.data.bones:
                    if b.name.endswith('_r') and any(x in b.name for x in ['hand','index','middle','pinky','thumb','ring']):
                        print(b.name, np.round(o.matrix_world@b.head_local*1000,1))
            if o.type!='MESH' or name!='hero' and 'LOD0' not in o.data.name:continue
            a=np.array([o.matrix_world@v.co for v in o.data.vertices])*1000
            print(name,o.data.name,a.min(0).round(1),a.max(0).round(1))
            if o.data.name==name+'_LOD0':
                for z in range(-150,351,25):
                    s=a[abs(a[:,1]-z)<13]
                    if len(s):print(z,np.round([abs(s[:,0]).max(),s[:,2].min(),s[:,2].max()],1))
if 'sections' in sys.argv:
    for name in ['rifle','shotgun','smg','revolver','axe','hammer','bat','crowbar','sledgehammer','hero']:
        for o in load(name):
            if o.type=='ARMATURE':
                bones=o.data.bones
                def p(n):return o.matrix_world@bones[n+'_r'].head_local*1000
                w=p('hand')
                z=(p('index_01')-p('pinky_01')).normalized()
                a=p('middle_01')-w
                y=-a.cross(z).normalized()
                x=y.cross(z).normalized()
                m=Matrix([x,y,z])
                print('frame',x,y,z)
                for f in ['index','middle','ring','pinky','thumb']:
                    print(f,[tuple(round(t,1) for t in m@(p(f+'_0'+str(j))-w)) for j in (1,2,3)])
                continue
            if o.type!='MESH' or not o.data.name.endswith('LOD0'):continue
            a=np.array([o.matrix_world@v.co for v in o.data.vertices])*1000
            a=a[:,[0,2,1]]*[-1,1,-1]
            e=np.array([tuple(i.vertices) for i in o.data.edges])
            print(name,o.name)
            axis=1 if name in ('smg','revolver') else 2
            for d in (range(-50,41,15) if axis==1 else [-230,-100,-50,-30,-10,0,20,40,65,100,170,200,220,250,290]):
                u,v=a[e[:,0]],a[e[:,1]]
                s=(u[:,axis]<d)!=(v[:,axis]<d)
                u,v=u[s],v[s]
                if len(u):
                    q=u+(v-u)*((d-u[:,axis])/(v-u)[:,axis])[:,None]
                    if axis==1:q=q[q[:,2]<35]
                    if name=='rifle':q=q[q[:,1]<48]
                    if len(q):print(d,round(abs(q[:,0]).max(),1),q[:,3-axis].min().round(1),q[:,3-axis].max().round(1))
if 'volume' in sys.argv:
    for name in 'axe bat crowbar hammer sledgehammer rifle shotgun revolver smg'.split():
        total=0
        moment=0
        for o in load(name):
            if o.type!='MESH' or not o.data.name.endswith('LOD0'):continue
            a=np.array([o.matrix_world@v.co for v in o.data.vertices])*1000
            t=a[np.array([tri.vertices[:] for tri in o.data.loop_triangles])]
            vol=np.linalg.det(t)
            total+=vol.sum()
            moment+=(t.sum(1)*vol[:,None]).sum(0)/4
        print(name,(moment/total).round(2))
if 'digits' in sys.argv:
    os=load('hero')
    arm=next(o for o in os if o.type=='ARMATURE')
    o=next(o for o in os if o.name.endswith('headbody'))
    for b in arm.data.bones:
        if '_03_r' in b.name:
            n=b.name
            g=o.vertex_groups.get(n)
            pts=[o.matrix_world@v.co for v in o.data.vertices if any(k.group==g.index and k.weight>.4 for k in v.groups)]
            p=arm.matrix_world@b.head_local
            print(n,b.head_local,b.tail_local, 'local',b.matrix_local.to_3x3().inverted()@(sum(pts,V())/len(pts)-p)*1000,'world', (sum(pts,V())/len(pts)-p)*1000)
    print(arm.matrix_world)
    for b in arm.pose.bones:
        if b.name.startswith(('pinky_01_r','index_01_r','hand_r','middle_01_r')):print(b.name,b.head)
