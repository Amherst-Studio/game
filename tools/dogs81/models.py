"""From the project root run blender -b -t 4 -P tools/dogs81/models.py -- ../_builds/dogs81 both
Use 'dog' or 'rifle' for one model. Review pictures before copying out/*.fbx.
"""
import sys, subprocess, math, random, bpy
from mathutils import Vector as V
from pathlib import Path

work = Path(sys.argv[sys.argv.index('--')+1]).resolve()
which = sys.argv[-1]
out = work/'out'
out.mkdir(exist_ok=True, parents=True)
for directory, name in [('Town','Wild'), ('Wheels','Found')]:
    for layer in ('Base','Mask','Normal'):
        path = out/(name+'_'+layer+'.png')
        if not path.exists():
            path.write_bytes(subprocess.check_output(
                ['git','show','HEAD:Assets/Resources/Props32'+directory+'/'+path.name]))
sys.dont_write_bytecode = True
lib = Path(__file__).resolve().parents[1]/'props32'
sys.path[:0] = [str(lib/'town'),str(lib/'wheels')]
# Keep found's command line generator from rebuilding the other models.
sys.argv[sys.argv.index('--')+1:] = [str(work),'only','carbine']
import found as f
import wild as w
from found import blue, tape, iron, red, loft, trim, band, rod, part

def review(name, target, width):
    sc = bpy.context.scene
    sc.render.engine='CYCLES'
    sc.cycles.samples=5
    sc.cycles.use_denoising=True
    sc.render.resolution_percentage=100
    sc.render.resolution_x=960
    sc.render.resolution_y=640
    sc.view_settings.look='AgX - Medium High Contrast'
    sc.world=bpy.data.worlds.new('Softbox')
    sc.world.color=(.35,.39,.44)
    for x,y,z,e,c in [(-2,-3,4,450,(1,.92,.8)),(1,2,2,330,(.75,.85,1)),(1,-2,1,95,(1,.95,.92))]:
        bpy.ops.object.light_add(type='AREA',location=(x,y,z))
        light=bpy.context.object
        light.data.energy=e
        light.data.size=2
        light.data.color=c
        light.rotation_euler=(target-light.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.camera_add()
    cam=sc.camera=bpy.context.object
    cam.data.type='ORTHO'
    for view,x,y,z in [('right',-1,0,.02),('left',1,0,.02),('front',0,-1,0),('back',.52,1,.2)]:
        cam.location=target+V((x,y,z))*3
        cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
        cam.data.ortho_scale=width if view!='front' else (1.65 if name=='shepherd' else .56)
        sc.render.filepath=str(work/(name+'-'+view+'.png'))
        bpy.ops.render.render(write_still=True)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()

def carbine():
    f.pieces={}
    f.rng=random.Random(81)
    part()
    def block(a,b,y,w,h,c=blue,x=0,axis='z',p=.26,n=8):
        loft([(a,y,w,h,x),(b,y,w,h,x)],c,p,n,axis)
    trim([(-335,35,18,59),(-320,35,19,60),(-302,40,18,55),
          (-240,62,20,29),(-139,68,18,20)],tape,.43,16)
    band(-338,-323,35,20,60,blue,n=12)
    rod(-154,-38,67,15,blue,wear=iron)
    for s in [-1,1]:
        block(-304,-157,69,2,9,blue,s*18)
        block(-309,-274,32,2,7,blue,s*17)
        block(-302,-279,32,2,4,tape,s*18)
    trim([(-55,67,16,17),(-41,66,20,23),(118,66,20,24),(151,68,19,20)],blue,.38,16)
    trim([(-39,49,15,7),(-14,44,17,9),(71,43,17,10),(82,32,19,24),
          (144,36,18,24),(154,53,16,11)],blue,.27,12)
    trim([(-66,-21,15,22),(-57,-19,16,21),(10,4,15,19),
          (30,9,15,21),(42,7,15,27)],tape,.63,16,'y')
    for y in range(-51,14,9):
        block(y,y+2,y*.32,16,20,blue,axis='y',p=.56,n=12)
    f.guard(54,26,28,14)
    # Cutouts sit below the rail to keep the top silhouette readable.
    trim([(149,67,21,23),(164,67,24,24),(406,67,22,23),(411,67,21,22)],blue,.58,16)
    block(-39,411,92,11,3)
    for z in range(-39,405,11):
        block(z,z+6,96,12,2.6)
    for s in [-1,1]:
        for i in range(8):
            z=173+i*29
            block(z,z+21,67,1.3,5,tape,s*(24-i*.26))
        for z in (-23,11,126,157):
            block(s*19-2,s*19+2,z,4,4,iron,54,'x',1,10)
        block(-26,3,63,2.2,3,tape,s*20)
    rod(398,497,67,10,blue)
    block(470,482,67,13,13,iron,p=1,n=12)
    for i in range(3):
        z=483+14*i
        block(z,z+6,67,15,15,blue,p=1,n=14)
        for y in (56,78):
            block(z,z+14,y,9,4)
    f.muzzle(524,534,67,15)
    band(24,103,101,16,6,tape,n=12)
    block(39,88,111,12,9)
    rod(32,98,128,19,blue,wear=iron)
    for z in (29,98):
        block(z,z+3,128,17,17,tape,p=1,n=16)
        block(z-.2,z+3.2,128,2,2,red,p=1)
    block(16,25,64,8,8,blue,128,'x',1,14)
    part('Magazine',(0,0,112))
    curve=[(-139,152),(-116,141),(-88,130),(-52,120),(-10,114),(27,112)]
    trim([(y,z,14,32) for y,z in curve],tape,.26,14,'y')
    for s in [-1,1]:
        for dz in (-21,-7,7,21):
            loft([(y,z+dz,1.5,3,s*14) for y,z in curve],blue,.45,6,'y')
    band(-142,-134,152,16,34,blue,axis='y',n=12)
    part('Bolt',(0,72,60))
    block(19,98,72,2,9,tape,19)
    block(26,91,72,2,6,iron,20)
    block(-32,-17,55,5,5,blue,73,'x',1,12)
    part('Trigger',(0,38,51))
    f.trigger(52,37)
    levels=[]
    merged=f.merge(f.pieces)
    for level,limit in enumerate((6000,1180,295)):
        group=f.pieces if level==0 else {'Body':merged}
        levels.append([f.build('carbine',k,level,data,int(limit*f.count(data)/f.count(merged)))
                       for k,data in group.items()])
    print('Carbine LODs',[sum(map(f.triangles,g)) for g in levels],flush=True)
    f.export('carbine',sum(levels,[]))
    for obj in levels[1]+levels[2]:
        obj.hide_render=True
    review('carbine',V((0,-.1,0)),1.02)

if which in ('rifle','both'):
    carbine()

def patches(coat):
    # One curved patch on each flank. The letters share the vest's draw call.
    bpy.ops.object.text_add()
    text=bpy.context.object
    text.data.body='POLICE'
    text.data.align_x='CENTER'
    text.data.align_y='CENTER'
    text.data.offset=.016
    text.data.resolution_u=3
    bpy.context.view_layer.update()
    bpy.ops.object.convert(target='MESH')
    for s in (-1,1):
        def vertex(x,y,raise_by):
            return w.B((s*(154+raise_by-.001*x*x-.002*y*y),508+y,12+s*x))*.001
        base=len(coat.v)
        for pt in text.data.vertices:
            coat.v.append(vertex(pt.co.x*59,pt.co.y*67,2))
        for p in text.data.polygons:
            coat.face([i+base for i in p.vertices],[w.patch(31,.5,.5)]*len(p.vertices))
        for y in (-36,36):
            for x in range(-100,100,20):
                coat.face(coat.ring([vertex(x+i,y+j,1) for i,j in [(0,0),(20,0),(20,2),(0,2)]]),
                          [w.patch(27,.5,.5)]*4)
        for y in range(-40,40,20):
            for x in range(-100,100,20):
                coat.face(coat.ring([vertex(x+i,y+j,0) for i,j in [(0,0),(20,0),(20,20),(0,20)]]),
                          [w.patch(13,i,j) for i,j in [(0,0),(1,0),(1,1),(0,1)]])
    bpy.data.objects.remove(text,do_unlink=True)

def shepherd():
    coat,head,jaw,tail,front,rear,fore,hind,paw=[w.Skin(False) for i in range(9)]
    vertical=(0,0,1)
    # High withers, a tucked belly, tapered black saddle and a fuller throat.
    coat.loft(24,[(0,474,-372,27,32),(0,464,-341,89,90),(0,470,-285,115,120),
                  (0,482,-186,112,116),(0,478,-110,99,115),(0,452,26,126,158),
                  (0,452,150,135,183),(0,465,238,127,164),(0,474,300,96,127),
                  (0,506,353,56,67)],24)
    coat.loft(13,[(0,516,-368,38,32),(0,527,-300,112,66),(0,534,-231,113,69),
                  (0,540,-127,100,65),(0,543,-76,94,59)],16)
    coat.loft(22,[(0,419,214,107,108),(0,476,255,128,126),(0,545,295,117,123),
                  (0,623,330,102,106),(0,700,356,89,95),(0,744,370,60,66)],20,vertical)
    coat.loft(13,[(0,588,213,70,48),(0,617,247,95,64),(0,673,300,76,61),
                  (0,730,336,61,58)],16,vertical)
    coat.loft(13,[(0,606,321,111,119),(0,613,324,114,122),
                  (0,644,340,106,113),(0,648,341,101,110)],24,vertical)
    coat.bead(27,0,583,435,18,22,9,12)
    coat.loft(27,[(0,589,434,5,5),(0,610,443,5,5)],8,vertical)
    coat.loft(12,[(0,476,-141,107,124),(0,476,-118,113,133),(0,470,-65,122,142),
                  (0,464,28,139,163),(0,466,124,145,180),(0,471,156,140,177)],24)
    for z,y,r,h in [(-116,477,121,142),(129,466,151,185)]:
        coat.loft(13,[(0,y,z-16,r,h),(0,y,z+16,r,h)],24)
    coat.loft(28,[(0,616,-43,14,9),(0,665,-27,13,10),
                  (0,683,66,13,10),(0,638,88,13,10)],10)
    for s in (-1,1):
        coat.loft(13,[(s*125,511,145,20,31),(s*144,494,219,13,26),
                      (s*146,476,271,15,28),(s*108,458,348,16,23),(s*39,451,386,23,21),
                      (0,450,389,16,22)],12)
        coat.bead(28,s*146,492,225,9,32,28,8)
    patches(coat)
    head.loft(22,[(0,48,-69,26,37),(0,49,-58,63,68),(0,53,-24,91,96),(0,52,36,102,104),
                  (0,48,81,89,86),(0,52,122,66,55),(0,50,142,55,36)],22)
    head.loft(13,[(0,86,-60,40,35),(0,95,-33,65,48),(0,109,12,88,53),(0,104,67,83,45),
                  (0,83,120,58,37),(0,67,153,43,27)],18)
    head.loft(13,[(0,61,97,68,53),(0,59,132,61,43),(0,58,169,52,39),
                  (0,56,218,44,32),(0,60,247,37,25)],18)
    head.loft(5,[(0,66,223,32,17),(0,68,241,38,24),(0,64,258,28,19),
                 (0,64,262,19,14)],14)
    for s in (-1,1):
        head.bead(13,s*18,68,259,8,5,3,8)
        head.bead(13,s*60,89,106,23,20,18,10)
        head.bead(20,s*61,91,121,12,10,7,10)
        head.bead(5,s*60,91,126,8,8,5,10)
        head.bead(31,s*57,96,130,2,2,1,6)
        head.bead(22,s*58,112,106,18,8,12,8)
        head.loft(13,[(s*49,123,18,38,32),(s*66,158,20,44,27),(s*79,202,13,32,19),
                      (s*88,246,4,17,9),(s*92,272,-4,4,3)],14,vertical)
        head.loft(6,[(s*62,152,42,28,8),(s*76,185,34,28,8),
                     (s*86,227,18,13,7),(s*91,252,9,3,2)],12,vertical)
        head.loft(31,[(s*34,38,209,7,8),(s*35,22,207,5,6),(s*36,9,203,1,1)],8,vertical)
    jaw.loft(13,[(0,1,-25,50,40),(0,-9,23,58,27),(0,-11,74,49,22),
                 (0,-11,122,37,18),(0,-8,144,28,13)],14)
    jaw.loft(15,[(0,6,19,37,12),(0,8,82,35,10),(0,7,127,28,6)],12)
    for s in (-1,1):
        jaw.loft(31,[(s*28,2,128,6,6),(s*29,16,129,4,5),(s*30,24,127,1,1)],8,vertical)
    tail.loft(24,[(0,0,25,35,36),(0,0,-24,50,52),(0,-47,-97,56,65),
                  (0,-140,-178,54,68),(0,-237,-265,49,56),(0,-284,-347,38,42),
                  (0,-291,-408,20,23),(0,-277,-443,4,4)],14)
    tail.loft(13,[(0,-278,-353,35,40),(0,-292,-401,28,32),(0,-279,-441,16,17),
                  (0,-259,-472,3,4)],10)
    for mesh,sections in [
        (front,[(90,4,30,47),(34,7,62,82),(-55,0,64,80),(-142,-4,49,65),
                (-210,-8,34,45),(-253,0,32,37),(-280,0,17,18)]),
        (rear,[(67,-14,12,20),(58,-14,36,54),(27,-20,58,88),(-18,-20,67,104),(-65,-10,69,109),(-139,0,62,90),
               (-210,7,45,61),(-252,0,38,47),(-281,0,23,27)]),
        (fore,[(30,1,15,18),(0,0,32,35),(-65,9,30,34),(-146,9,22,26),
               (-209,-1,21,22),(-231,-4,23,24),(-267,0,19,21)]),
        (hind,[(29,0,19,24),(0,0,37,43),(-49,-12,36,48),(-122,-44,26,35),
               (-156,-46,27,29),(-215,-20,21,25),(-266,1,19,20)])]:
        mesh.loft(22,[(0,y,z,a,b) for y,z,a,b in sections],14,vertical)
    paw.loft(21,[(0,0,-29,19,20),(0,-1,-12,32,34),(0,-7,12,38,28),
                 (0,-14,42,35,21),(0,-21,58,22,12)],12)
    for i in (-1,0,1):
        paw.bead(22,i*22,-22,47-abs(i)*7,16,18,26,8)
        paw.bead(5,i*22,-29,68-abs(i)*7,5,6,9,6)
    pieces=[coat,head,jaw,tail,front,rear,fore,hind,paw]
    obs=[mesh.object(name+'81') for mesh,name in zip(pieces,
         'Coat Head Jaw Tail Front Rear Foreleg Hindleg Paw'.split())]
    print('Shepherd triangles',sum(f.triangles(o)*n for o,n in zip(obs,[1,1,1,1,2,2,2,2,4])),flush=True)
    w.export('Shepherd81',obs)
    mat=w.painted('Wild')
    for o in obs:
        o.data.materials.append(mat)
    obs[1].location=w.B((0,.68,.35))
    obs[2].location=w.B((0,.705,.44))
    obs[2].rotation_euler.x=.37
    obs[3].location=w.B((0,.51,-.355))
    for i,s in enumerate((1,-1)):
        for j,d in enumerate((1,-1)):
            a=w.B((s*.085,.52,d*.25))
            b=w.B((s*.085,.285,d*.165))
            c=w.B((s*.085,.04,d*.25))
            for k,pos,tip in [(4+j,a,b),(6+j,b,c),(8,c,None)]:
                o=obs[k]
                if i or k==8 and j:
                    o=o.copy()
                    bpy.context.collection.objects.link(o)
                o.location=pos
                if tip is not None:
                    o.rotation_euler=V((0,0,-1)).rotation_difference(tip-pos).to_euler()
    review('shepherd',V((0,.09,.49)),1.81)

if which in ('dog','both'):
    shepherd()
