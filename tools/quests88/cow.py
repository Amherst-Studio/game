"""From the project root: blender -b -t 4 --factory-startup -P tools/quests88/cow.py"""
from pathlib import Path
from math import sin, cos, tau
import bpy, bmesh, numpy as np
from mathutils import Vector as V

out=Path("Assets/Resources/Props32Town").resolve()
out.mkdir(exist_ok=True,parents=True)
shots=Path("../_builds/quests88").resolve()
shots.mkdir(exist_ok=True,parents=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete()

def atlas():
    # The barrel unwraps from the belly around the spine to the belly.
    rng=np.random.default_rng(88)
    y,x=np.indices((1024,1024),dtype=np.float32)
    def noise(a,b):
        m=rng.standard_normal((b+2,a+2),dtype=np.float32)
        i=(x*a/1024).astype(int);j=(y*b/1024).astype(int)
        u=x*a/1024-i;v=y*b/1024-j
        return (1-v)*((1-u)*m[j,i]+u*m[j,i+1])+v*((1-u)*m[j+1,i]+u*m[j+1,i+1])
    hair=noise(206,903)*6+noise(783,947)*5+noise(33,44)*4
    u=(x-20+noise(9,11)*13+noise(41,45)*4+hair*.24)/984
    v=(y-400+noise(12,9)*11+noise(33,56)*4+hair*.18)/602
    field=np.full_like(x,100.)
    for a,b,c,d in [(.06,.46,.21,.33),(.23,.56,.14,.195),(.2,.23,.067,.104),(.36,.33,.042,.04),
                    (.65,.6,.12,.29),(.57,.7,.105,.1),(.49,.79,.044,.057),(.56,.34,.10,.17),
                    (.65,.37,.069,.09),(.84,.48,.069,.225),(.98,.48,.13,.41),(.9,.75,.052,.13),
                    (.85,.19,.045,.051),(.35,.83,.037,.039),(.32,.76,.055,.064)]:
        field=np.minimum(field,((u-a)/c)**2+((v-b)/d)**2)
    def rgb(c):
        return np.array(c,dtype='f')
    light=(233,226,211);black=(36,33,33)
    base=np.where((field<1)[:,:,None],rgb(black),rgb(light))
    base*=np.clip(1.06-1.15*(v-.5)**2,.68,1)[:,:,None]
    # Irregular blaze from forehead to bridge of the nose.
    base[:362,:504]=np.where((abs((y[:362,:504]-181)+noise(20,20)[:362,:504]*5)<17+38*((x[:362,:504]-248)/248)**2)[:,:,None],rgb(light),rgb(black))
    for i,c in enumerate([light,black,(191,128,115),(222,163,140),(21,15,14),(84,65,56),(231,154,29),(95,54,45),
                          (134,104,86),(61,50,43),(12,10,9),(238,236,217)]):
        a=512+128*(i%4);b=120*(i//4)
        base[b:b+120,a:a+128]=c
    base+=hair[:,:,None]*np.clip(base/118,.34,1)
    rgba=np.ones((1024,1024,4),dtype='f')
    rgba[:,:,:3]=np.clip(base/255,0,1)
    img=bpy.data.images.new("Duchess88_Base",1024,1024,alpha=False)
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw=str(out/'Duchess88_Base.png')
    img.file_format='PNG';img.save()
    mat=bpy.data.materials.new("Piebald")
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    tex=nodes.new('ShaderNodeTexImage');tex.image=img
    shader=nodes.get("Principled BSDF")
    shader.inputs["Roughness"].default_value=.72
    mat.node_tree.links.new(tex.outputs[0],shader.inputs["Base Color"])
    return mat

mat=atlas()

def unity(x,y,z):
    return V((-x,-z,y))*.001

class Piece:
    def __init__(self,name,pivot=(0,0,0)):
        self.name=name
        self.pivot=unity(*pivot)
        self.verts=[];self.faces=[];self.uv=[]

    def loft(self,color,sections,n=12,axis='z',power=1):
        if far:
            n=max(4,(n//4)*2)
            if len(sections)>5:sections=sections[:1]+sections[1:-1:2]+sections[-1:]
        def uv(i,j):
            u=i/(len(sections)-1);v=j/n
            if color=='coat':return ((20+984*u)/1024,(400+602*v)/1024)
            if color=='face':return ((12+478*u)/1024,(16+330*v)/1024)
            return ((524+128*(color%4)+104*u)/1024,(12+120*(color//4)+96*v)/1024)
        def spow(x):return (1 if x>0 else -1)*abs(x)**power
        start=len(self.verts)
        for i,(x,y,z,w,h) in enumerate(sections):
            for j in range(n):
                a=spow(sin(tau*j/n))*w;b=-spow(cos(tau*j/n))*h
                p=unity(x+a,y+b,z) if axis=='z' else unity(x+a,y,z+b) if axis=='y' else unity(x,y+b,z+a)
                self.verts.append(p-self.pivot)
                if i:
                    l=start+(i-1)*n+j;r=start+(i-1)*n+(j+1)%n
                    self.faces.append([l,r,r+n,l+n])
                    self.uv.extend([uv(i-1,j),uv(i-1,j+1),uv(i,j+1),uv(i,j)])
        for i in [0,len(sections)-1]:
            self.faces.append([start+i*n+j for j in range(n)])
            self.uv.extend([uv(i,j) for j in range(n)])

    def finish(self):
        name=self.name+('Far' if far else 'Near')
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(self.verts,[],self.faces)
        layer=mesh.uv_layers.new()
        for loop,p in zip(layer.data,self.uv):loop.uv=p
        bm=bmesh.new();bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(mesh);bm.free()
        for p in mesh.polygons:p.use_smooth=len(p.vertices)==4
        obj=bpy.data.objects.new(name,mesh)
        bpy.context.collection.objects.link(obj)
        obj.location=self.pivot
        mesh.materials.append(mat)
        return obj

def model():
    barrel=Piece("Barrel")
    L=barrel.loft
    L('coat',[(0,1090,-942,54,146),(0,1060,-918,160,255),(0,1050,-844,248,338),
        (0,1040,-737,294,392),(0,1020,-626,323,435),(0,999,-525,325,464),
        (0,1014,-435,296,439),(0,980,-330,320,462),(0,954,-185,365,492),
        (0,938,0,380,508),(0,947,173,366,511),(0,964,323,323,508),
        (0,990,461,286,496),(0,995,573,272,487),(0,1015,670,245,433),
        (0,1048,750,193,325),(0,1078,790,119,222),(0,1100,812,52,94)],24,'z',.87)
    Y=lambda c,r,n=12,p=1:L(c,r,n,'y',p)
    Y(3,[(0,366,-528,67,88),(0,390,-534,122,161),(0,451,-542,166,205),
          (0,550,-550,175,246),(0,690,-568,149,223),(0,730,-595,80,101)],16)
    for s in [-1,1]:
        for z in [-592,-456]:
            Y(2,[(s*64,306,z,9,10),(s*63,314,z,16,15),(s*60,365,z,18,19),(s*53,417,z,32,32)],8)
        L(1,[(s*174,1170,-807,15,48),(s*200,1235,-690,72,147),(s*209,1291,-577,91,130),
             (s*212,1277,-519,84,111),(s*170,1233,-432,14,33)],12)
    neck=Piece("Neck",(0,1145,550))
    neck.loft(1,[(0,1130,408,147,253),(0,1122,553,249,347),(0,1137,676,237,326),(0,1166,790,205,270),
                 (0,1226,916,171,219),(0,1290,1040,149,188),(0,1336,1155,134,146),(0,1326,1231,93,85)],16)
    neck.loft(0,[(0,874,654,62,91),(0,901,761,75,103),(0,951,884,56,89),(0,1045,971,43,73),
                 (0,1130,1099,39,72),(0,1212,1181,36,51)],10)
    head=Piece("Skull",(0,1335,1110))
    L=head.loft
    L('face',[(0,1372,1022,71,92),(0,1360,1080,151,176),(0,1350,1147,183,216),
        (0,1347,1226,181,203),(0,1325,1295,163,180),(0,1294,1343,139,151),(0,1233,1409,115,128),
        (0,1180,1482,108,114),(0,1137,1545,114,103),(0,1101,1599,87,71)],20,'z',.85)
    L(1,[(0,1256,1121,100,99),(0,1190,1252,120,86),(0,1116,1432,95,67),(0,1045,1551,95,53),(0,1035,1623,69,34)])
    L(4,[(0,1072,1505,103,26),(0,1071,1560,122,24),(0,1064,1638,97,17),(0,1066,1653,73,10)])
    L(2,[(0,1121,1502,104,80),(0,1134,1550,135,86),(0,1122,1600,138,75),(0,1124,1651,109,60),(0,1124,1666,64,44)],16,'z',.78)
    for s in [-1,1]:
        def cross(c,rows,n=10):L(c,[(s*x,y,z,w,h) for x,y,z,w,h in rows],n,'x')
        cross(1,[(121,1443,1134,42,46),(185,1446,1131,49,42),(241,1450,1120,63,64),
                 (313,1468,1112,63,70),(380,1491,1092,38,52),(436,1506,1065,4,6)])
        cross(7,[(204,1451,1162,12,17),(265,1454,1167,28,45),(328,1478,1152,24,52),(391,1491,1111,12,24)])
        cross(1,[(123,1390,1288,91,68),(148,1398,1300,71,57),(177,1398,1300,51,36),(183,1396,1304,21,19)])
        cross(5,[(159,1384,1318,34,26),(182,1384,1318,32,24),(194,1385,1318,24,20)])
        cross(10,[(183,1385,1328,31,21),(195,1385,1328,26,17),(198,1385,1328,15,11)])
        L(4,[(s*82,1150,1630,38,25),(s*77,1148,1656,34,20),(s*67,1143,1665,25,17)],10)
        if not far:
            cross(11,[(196,1391,1333,5,5),(200,1391,1333,3,3)],6)
            L(0,[(s*85,1532,1108,41,18),(s*76,1550,1174,52,32),(s*57,1548,1224,32,19),(s*32,1497,1303,6,8)],8)
    L(6,[(265,1398,1177,38,41),(265,1398,1185,38,41)],8,'z',.29)
    L(6,[(265,1438,1171,11,26),(265,1438,1187,11,26)],8)
    L(5,[(265,1451,1181,7,7),(265,1451,1190,7,7)],8)
    tail=Piece("Switch",(0,1332,-861))
    tail.loft(1,[(0,1362,-827,46,56),(0,1322,-916,43,53),(0,1224,-965,36,35),
                 (0,1083,-979,26,27),(0,850,-963,20,25),(0,650,-946,18,21),(0,491,-931,15,18)],10,'y')
    tail.loft(0,[(0,631,-949,21,23),(0,532,-941,36,40),(0,410,-944,55,49),(0,328,-960,39,34),
                 (0,273,-988,19,16),(0,242,-1015,3,6)],10,'y')
    obs=[barrel,neck,head,tail]
    for fore in [True,False]:
        upper=Piece('Shoulder' if fore else 'Rump')
        lower=Piece('Knee' if fore else 'Hock')
        hip=565 if fore else -597
        joint=574 if fore else -728
        def leg(obj,c,rows,height,depth,n):
            obj.loft(c,[(0,y-height,z-depth,w,h) for y,z,w,h in rows],n,'y')
        leg(upper,1,[(1250,517,24,61),(1098,541,93,153),(913,538,105,169),(765,523,103,142),
            (638,516,83,100),(526,544,61,65),(445,574,51,59),(386,575,38,44)] if fore else [
            (1358,-640,34,88),(1249,-657,83,164),(1111,-654,106,212),(911,-615,118,232),
            (774,-579,111,195),(657,-580,86,146),(532,-672,64,110),(453,-724,59,74),(390,-736,39,41)],1000,hip,14)
        leg(lower,0,[(497,joint,42,47),(445,joint,55,65),(379,joint,44,50),(260,hip-24,36,40),
            (178,hip-28,43,50),(145,hip-21,49,52),(91,hip+3,45,41),(72,hip+17,39,38)],445,joint,10)
        if not far:
            leg(lower,5,[(166,hip-60,22,17),(130,hip-73,23,22),(105,hip-78,9,11)],445,joint,8)
        obs.extend([upper,lower])
    hoof=Piece("Hoof")
    for s in [-1,1]:
        hoof.loft(9,[(s*31,-86,36,29,90),(s*32,-71,36,30,94),(s*31,-31,23,30,78),
                     (s*25,4,5,26,54),(s*21,19,0,19,33)],8,'y',.61)
    return [obj.finish() for obj in obs+[hoof]]

allparts=[]
for far in [False,True]:
    parts=model()
    allparts+=parts
    total=sum(sum(len(f.vertices)-2 for f in obj.data.polygons)*instances for obj,instances in zip(parts,[1,1,1,1,2,2,2,2,4]))
    print('far',far,'triangles',total,flush=True)
    if not far:near=parts
    assert total<=12000
bpy.ops.object.select_all(action='SELECT')
for o in allparts:o.select_set(True)
bpy.context.view_layer.objects.active=near[0]
bpy.ops.export_scene.fbx(filepath=str(out/'Duchess88.fbx'),use_selection=True,object_types={'MESH'},
    apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,
    add_leaf_bones=False,bake_anim=False,path_mode='STRIP',use_custom_props=False)
for o in parts:o.hide_render=True
for i,s in enumerate([-1,1]):
    for j,z in enumerate([565,-597]):
        for index,y,d in [(4+j*2,1000,z),(5+j*2,445,-728 if j else 574),(8,86,z)]:
            o=near[index]
            if i or j and index==8:
                o=o.copy();bpy.context.collection.objects.link(o)
            reach=s*(106 if j else -82)
            joint=-728 if j else 574
            o.location=unity(s*(216 if j else 199),y,d+reach*({1000:0,445:.48,86:1}[y]))
            if index!=8:
                dz=joint-z if y==1000 else z-joint
                height=555 if y==1000 else 359
                offset=dz+reach*(.48 if y==1000 else .52)
                stretch=((height**2+offset**2-dz**2)**.5)/height
                o.scale.z=stretch
                o.rotation_euler=unity(0,-height*stretch,dz).rotation_difference(unity(0,-height,offset)).to_euler()

sc=bpy.context.scene
sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.use_denoising=True
sc.render.resolution_percentage=100
sc.render.resolution_x=810;sc.render.resolution_y=540
sc.view_settings.look='AgX - Medium High Contrast'
sc.world=bpy.data.worlds.new('Overcast')
sc.world.color=(.47,.51,.58)
bpy.ops.mesh.primitive_plane_add(size=80)
bpy.context.object.data.materials.append(bpy.data.materials.new("Ground"))
bpy.context.object.data.materials[0].diffuse_color=(.16,.16,.14,1)
target=V((0,-.295,.82))
for x,y,z,e,c in [(-3,-4,4,480,(1,.94,.88)),(1,2,3,440,(.78,.88,1)),(2,-2,1,100,(1,.95,.92))]:
    bpy.ops.object.light_add(type='AREA',location=(x,y,z))
    light=bpy.context.object
    light.data.energy=e
    light.data.size=2
    light.data.color=c
    light.rotation_euler=(target-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add()
cam=sc.camera=bpy.context.object
cam.data.type='ORTHO';cam.data.ortho_scale=3.05
for i,v in enumerate([(1,-.24,.065),(-.54,-1,.17),(.58,1,.11)],1):
    cam.location=target+V(v)*4
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=str(shots/f'cow{i}.png')
    bpy.ops.render.render(write_still=True)

