"""Run like render.py. Reimport FBXs for per-model totals and flat-ground site checks.
Supply site codes before WORK to redraw only those views.
"""
from pathlib import Path
from collections import defaultdict
import csv,sys,runpy
here=Path(__file__).resolve().parent
pick=set(sys.argv[sys.argv.index('--')+1:-1])
sys.argv=sys.argv[:sys.argv.index('--')+1]+[sys.argv[-1]]
globals().update(runpy.run_path(str(here/'render.py')))
models=defaultdict(list)
counts=defaultdict(lambda:[0,0])
report=[]
for file in sorted((work/'out').glob('*.fbx')):
    bpy.ops.import_scene.fbx(filepath=str(file),use_custom_normals=True)
    lo,hi=V((90,90,90)),V((-90,-90,-90))
    for o in bpy.context.selected_objects:
        assert o.name.endswith(('_LOD0','_LOD1')) and o.name.startswith(file.stem+'_'),o.name
        assert o.data.uv_layers and len(o.data.loop_triangles)
        far=int(o.name[-1])
        counts[file.stem][far]+=len(o.data.loop_triangles)*(5 if '_Lens_' in o.name else 1)
        o.hide_render=True
        if far:continue
        o.data.materials.clear()
        o.data.materials.append(leaf if '_Leaves' in o.name else glass if '_Glass' in o.name else wick if '_Wick' in o.name else mat)
        if '_Lid' in o.name:o.matrix_world=Matrix.Translation((0,.211,.444))@o.matrix_world
        if '_Lens_' in o.name:o.matrix_world=Matrix.Translation((0,.05,3.45))@o.matrix_world
        models[file.stem].append(o)
        for p in o.data.vertices:
            v=o.matrix_world@p.co
            for j in range(3):
                lo[j]=min(lo[j],v[j]);hi[j]=max(hi[j],v[j])
    assert counts[file.stem][0]>=counts[file.stem][1]>0
    report.append([file.stem,*[round(i,3) for i in hi-lo],*counts[file.stem],round(file.stat().st_size/1e6,4)])
with open(work/'models.csv','w',newline='') as f:
    writer=csv.writer(f);writer.writerow(['Model','Width m','Depth m','Height m','Near','Far','MB'])
    writer.writerows(report)
    for path in sorted((work/'out').glob('*.png')):writer.writerow([path.stem,'','','','','',round(path.stat().st_size/1e6,4)])
scenes={
'T02':['Block',('Cover',-.26,1.23)],'T03':['Block',('Hearth',-1.3,1),('Chair',.9,1,-76)],
'T04':['Block',('Cord',-.26,1.23,9)],'T06':['Ties',('Salvage',-.26,1.23)],
'T07':['Trestle',('Pry',0,1.2)],'T08':['Trestle',('Cabinet',-1,1,180)],
'T09':['Trestle',('Studs',0,2)],'T10':['Trestle',('Lumber',0,1.2),('Privy',-1.87,.5,155)],
'T11':['Trestle',('Nails',0,1.2)],'T13':['Ties',('Rail',-.26,1.23)],
'T14':['Erratic',('Granite',-1.3,1)],'T15':['Block',('Fence',0,1)],
'T16':['Erratic',('Gravel',-1.3,1)],'T17':['Shipping',('Cases',-1,1)],
'T22':['Picnic',('Folding',-1,1.34,135),('Folding',1,1.34,-145),('Ballgame',.53,.18,0,.92)],
'G01':['Block',('Barn',0,0),('Bale',-2,1.9),('Bale',-2,1.03,6),('Bale',-2,.16,-8),('Pitchfork',-3.56,.72,90)],
'G02':['Erratic',('Ruin',0,.6)],'G03':['Block',('Stand',0,1.43,180)],'G04':['Block',('Stand',0,1.43,180)],
'G05':['Produce',('Wagon',0,0)],'G06':['Ties',('Lantern',-.54,0,0,.92)],'G07':['Block',('Blind',0,1)],
'G08':['Shipping',('Raft',0,0)],'B01':['Shipping'],'B02':['Locker']}
boxes='T02 T04 T13 T14 T15 T16 G01 G02 G03 G04 G05 G06 G07 G08'.split()
for o in figure:o.hide_render=True
sun.rotation_euler=(.81,.22,-.53)
sun.data.color=(1,.92,.8)
bg.inputs[0].default_value=(.58,.74,1,1)
cam.data.lens=28
bpy.ops.object.light_add(type='POINT',location=(.54,0,1.066))
glow=bpy.context.object
glow.data.color=(1,.52,.18)
glow.data.shadow_soft_size=.1
rows=[]
for site,(support,*parts) in scenes.items():
    active=[]
    total=[0,0]
    def put(name,x,z,angle=0,h=0,scale=(1,1,1),visible=True):
        for k in [0,1]:total[k]+=counts[name][k]
        if not visible:return
        for source in models[name]:
            obj=source.copy()
            scene.collection.objects.link(obj)
            obj.hide_render=False
            obj.matrix_world=Matrix.Translation((-x,-z,h))@Matrix.Rotation(math.radians(-angle),4,'Z')@Matrix.Diagonal((*scale,1))@source.matrix_world
            active.append(obj)
    h={'G05':.62,'G08':.185}.get(site,-.015)
    scale=(.918,.943,.92-h) if site=='G08' else (1,1,.92-h)
    put(support,0,0,0,h,scale)
    for part in parts:put(*part)
    if site in boxes:
        a=math.radians(-45 if site=='G04' else 0)
        put('Chest',2*math.cos(a),2*math.sin(a),0,0,visible=site!='G08')
        for s in [-1,1]:put('Skid',2+s*.27,0,0,-.03,(1,1,.05),False)
    print('SITE',site,total)
    assert total[0]<=(12000 if site=='G01' else 6000) and total[1]<=900
    rows.append([site,*total])
    cam.location=V((-1.6,3.666,1.62))
    if site=='G01':cam.location=V((-1.6,-3.666,1.62))
    aim=V((.17,-.46,.70))
    if site in ('G03','G04'):aim.z=2.05
    if site=='G02':cam.location=V((.7,-3.94,1.62))
    if site in ('T06','T13','T14','T16'):cam.location=V((3.74,-1.42,1.62))
    cam.rotation_euler=(aim-cam.location).to_track_quat('-Z','Y').to_euler()
    glow.data.energy=13 if site=='G06' else 0
    for night in ([False,True] if site in ('G06','G08') else [False]):
        bg.inputs[1].default_value=.054 if night else .71
        lamp.data.energy=104 if night else 0
        sun.data.energy=0 if night else 3
        scene.render.filepath=str(work/'renders'/(site+('-night' if night else '-day')+'.png'))
        if not pick or site in pick:bpy.ops.render.render(write_still=True)
    for obj in active:bpy.data.objects.remove(obj,do_unlink=True)
with open(work/'sites.csv','w',newline='') as f:
    writer=csv.writer(f);writer.writerow(['Site','Near','Far']);writer.writerows(rows)
