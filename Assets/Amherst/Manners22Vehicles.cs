using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Local +Z is the nose. The two cab-overs use the box truck envelope and
    // lamp centres, the tractor the pickup's. No fleet meshes are changed.
    internal sealed class Manners22Vehicles
    {
        const int Capacity=52;
        const float RoadRadius=.365f;
        readonly Material paint;
        readonly Texture2D colours;
        readonly Mesh shuttle,cabin30,pumper,tractor,doors,roadTyres,farmTyres;
        readonly Props22 props;
        // Keep a vehicle on the same seven transforms across changes in traffic
        // order. Unity supplies previous transforms for object motion vectors.
        sealed class Vehicle
        {
            internal int uid,role;
            internal bool used,visible,moving;
            internal Vector3 at;
            internal readonly Props22.Slot[] parts=new Props22.Slot[7];
        }
        struct Seen
        {
            internal int uid,role;
            internal Matrix4x4 pose;
            internal float travel,door;
            internal Vehicle vehicle;
        }
        readonly Vehicle[] fleet=new Vehicle[Capacity];
        readonly Seen[] current=new Seen[Capacity];
        int count;
        internal int seated30=-1;

        internal Manners22Vehicles(){
            colours=Palette();
            paint=Neighborhood.NewLit(colours,.42f);
            paint.SetShaderPassEnabled("MOTIONVECTORS",true);
            var b=new Builder();
            Shuttle(b);shuttle=b.Bake("Town shuttle");
            Cabin30(b);cabin30=b.Bake("Copper Loop interior");
            Pumper(b);pumper=b.Bake("Pumper");
            Tractor(b);tractor=b.Bake("Field tractor");
            Door(b);doors=b.Bake("Shuttle door");
            Tyre(b,false);roadTyres=b.Bake("Coach tyre");
            Tyre(b,true);farmTyres=b.Bake("Field tyre");
            props=new Props22("Manners22 service fleet",Capacity*7,true);
            for(int i=0;i<Capacity;i++){
                var v=fleet[i]=new Vehicle();
                for(int j=0;j<v.parts.Length;j++)v.parts[j]=props.Rent();
            }
        }
        internal void Begin(){
            count=0;
            foreach(var v in fleet)v.used=false;
        }
        internal void Add(int uid,int role,Matrix4x4 pose,float travel,float door){
            if(count>=Capacity||(role!=2&&role!=5&&role!=6))return;
            ref var car=ref current[count++];
            car=new Seen{uid=uid,role=role,pose=pose,travel=travel,door=Mathf.Clamp01(door)};
            foreach(var v in fleet)if(v.visible&&!v.used&&v.uid==uid){
                v.used=true;car.vehicle=v;break;
            }
        }
        internal void Draw(){
            int free=0;
            for(int i=0;i<count;i++){
                ref var car=ref current[i];
                // A reassigned renderer or a camera cut has no travel history.
                Vector3 at=car.pose.GetColumn(3);
                bool moving=car.vehicle!=null&&car.vehicle.role==car.role&&(car.vehicle.at-at).sqrMagnitude<4;
                if(car.vehicle==null){
                    while(fleet[free].used)free++;
                    car.vehicle=fleet[free++];
                    car.vehicle.uid=car.uid;
                    car.vehicle.used=true;
                }
                car.vehicle.visible=true;
                var parts=car.vehicle.parts;
                car.vehicle.role=car.role;car.vehicle.at=at;
                if(car.vehicle.moving!=moving){
                    car.vehicle.moving=moving;
                    foreach(var part in parts)part.Motion(moving?MotionVectorGenerationMode.Object:MotionVectorGenerationMode.Camera);
                }
                Put(parts[0],car.role==2?(car.uid==seated30?cabin30:shuttle):car.role==5?pumper:tractor,car.pose);
                if(car.role==2){
                    float lift=Mathf.SmoothStep(0,.065f,car.door*5);
                    float slide=Mathf.SmoothStep(0,.5f,(car.door-.15f)/.85f);
                    for(int s=-1;s<=1;s+=2)
                        Put(parts[s<0?5:6],doors,car.pose*Matrix4x4.Translate(new Vector3(1.038f+lift,0,1.30f+s*(.25f+slide))));
                }else{parts[5].Show(false);parts[6].Show(false);}
                if(car.role==6){
                    Axle(farmTyres,car,1,1.66f,.745f,.47f,.325f);
                    Axle(farmTyres,car,3,-1.33f,.747f,.81f,.406f);
                }else{
                    Axle(roadTyres,car,1,2.24f,.876f,RoadRadius,.246f);
                    Axle(roadTyres,car,3,-1.77f,.876f,RoadRadius,.246f);
                }
            }
            foreach(var v in fleet)if(v.visible&&!v.used){
                foreach(var part in v.parts)part.Show(false);
                v.visible=false;
            }
        }
        void Put(Props22.Slot part,Mesh mesh,in Matrix4x4 pose){
            part.Bind(mesh,paint);
            part.Place(pose);
        }
        void Axle(Mesh wheels,in Seen car,int first,float z,float x,float radius,float width){
            var scale=new Vector3(width,radius,radius);
            var spin=Quaternion.AngleAxis(car.travel*Mathf.Rad2Deg/radius,Vector3.right);
            var centre=new Vector3(x,radius,z);
            Put(car.vehicle.parts[first],wheels,car.pose*Matrix4x4.TRS(centre,spin,scale));
            centre.x=-x;
            Put(car.vehicle.parts[first+1],wheels,car.pose*Matrix4x4.TRS(centre,spin*new Quaternion(0,1,0,0),scale));
        }
        internal void Dispose(){
            props.Dispose();
            Object.Destroy(cabin30);Object.Destroy(shuttle);Object.Destroy(pumper);Object.Destroy(tractor);
            Object.Destroy(doors);Object.Destroy(roadTyres);Object.Destroy(farmTyres);
            Object.Destroy(paint);Object.Destroy(colours);
        }

        // One narrow swatch per finish, graded from sill to roof. Dark window
        // bands have a cooler top edge to suggest the sky above the tree line.
        const int Black=0,Rubber=1,Iron=2,Alloy=3,White=4,Glass=5,Teal=6,Mint=7,
            Red=8,Crimson=9,Amber=10,Lens=11,Green=12,Pine=13,Cream=14,Orange=15,Blue=16;
        static Texture2D Palette(){
            int[] rgb={0x14181c,0x242629,0x48535a,0xaeb9bb,0xf1eee4,0x3a5867,0x12656b,0x63bfae,
                0xcb2928,0x871d21,0xffbd37,0xdbe5ea,0x678451,0x344e3c,0xe9cd91,0xf06923,0x283d98};
            var tex=new Texture2D(rgb.Length,2,TextureFormat.RGBA32,false,false){
                name="Service fleet",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[2*rgb.Length];
            for(int i=0;i<rgb.Length;i++){
                int v=rgb[i];
                var tone=new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);
                pixels[i]=i==Glass?new Color32(20,33,42,255):Color.Lerp(Color.black,tone,.83f);
                pixels[i+rgb.Length]=tone;
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return tex;
        }

        // Baked once. Duplicate corners along folds for a crisp change of normal.
        sealed class Builder
        {
            readonly List<Vector3> vertices=new List<Vector3>(6000),normals=new List<Vector3>(6000);
            readonly List<Vector2> uv=new List<Vector2>(6000);
            readonly List<int> indices=new List<int>(9000);
            void Vertex(int colour,Vector3 p,Vector3 n){
                vertices.Add(p);normals.Add(n);
                float grade=colour==Glass?Mathf.InverseLerp(1.42f,2.42f,p.y):
                    (colour==Rubber||colour==Iron||colour==Alloy||colour==Cream||colour==Pine)?.7f:Mathf.Clamp01(p.y*.55f);
                uv.Add(new Vector2((colour+.5f)/(Blue+1),.25f+.5f*grade));
            }
            internal void Face(int c,Vector3 a,Vector3 b,Vector3 d,Vector3? e=null){
                int i=vertices.Count;
                var n=Vector3.Cross(b-a,d-a).normalized;
                Vertex(c,a,n);Vertex(c,b,n);Vertex(c,d,n);
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);
                if(e.HasValue){
                    Vertex(c,e.Value,n);indices.Add(i);indices.Add(i+2);indices.Add(i+3);
                }
            }
            internal void Box(int c,float x,float y,float z,float w,float h,float l,Quaternion? rotation=null){
                var q=rotation??Quaternion.identity;
                var p=new Vector3(x,y,z);
                var a=q*new Vector3(w*.5f,0,0);var b=q*new Vector3(0,h*.5f,0);var d=q*new Vector3(0,0,l*.5f);
                Face(c,p-a-b+d,p+a-b+d,p+a+b+d,p-a+b+d);
                Face(c,p+a-b-d,p-a-b-d,p-a+b-d,p+a+b-d);
                Face(c,p+a-b+d,p+a-b-d,p+a+b-d,p+a+b+d);
                Face(c,p-a-b-d,p-a-b+d,p-a+b+d,p-a+b-d);
                Face(c,p-a+b+d,p+a+b+d,p+a+b-d,p-a+b-d);
                Face(c,p-a-b-d,p+a-b-d,p+a-b+d,p-a-b+d);
            }
            // Chamfer the four corners and rake the windscreen back at the top.
            internal void Cabin(int c,float half,float bottom,float top,float back,float front,float rake){
                const float bevel=.092f;
                Vector3 Corner(int i,float y,float end){
                    float x=(i==0||i==3||i==4||i==7?half-bevel:half)*(i>=4?-1:1);
                    float z=i==0||i==7?end:i==1||i==6?end-bevel:i==2||i==5?back+bevel:back;
                    return new Vector3(x,y,z);
                }
                for(int i=0;i<8;i++){
                    int j=(i+1)%8;
                    var a=Corner(i,bottom,front);var b=Corner(j,bottom,front);
                    var d=Corner(j,top,front-rake);var e=Corner(i,top,front-rake);
                    Face(c,a,b,d,e);
                    Face(c,new Vector3(0,bottom,(back+front)*.5f),b,a);
                    Face(c,new Vector3(0,top,(back+front-rake)*.5f),e,d);
                }
            }
            internal void Tube(int c,Vector3 a,Vector3 b,float radius,int sides=12){
                var axis=(b-a).normalized;
                var x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized*radius;
                var y=Vector3.Cross(axis,x);
                var p=x;
                for(int i=1;i<=sides;i++){
                    float angle=2*Mathf.PI*i/sides;
                    var q=x*Mathf.Cos(angle)+y*Mathf.Sin(angle);
                    Face(c,a+p,a+q,b+q,b+p);Face(c,b,b+p,b+q);Face(c,a,a+q,a+p);p=q;
                }
            }
            internal Mesh Bake(string label){
                var mesh=new Mesh{name=label,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
                mesh.UploadMeshData(true);
                vertices.Clear();normals.Clear();uv.Clear();indices.Clear();
                return mesh;
            }
        }

        // Axle is X. The machined rim faces out along +X. Farm tyres have two
        // mirrored rows of traction bars whose tips give the rolling radius.
        static void Tyre(Builder b,bool farm){
            int rim=farm?Cream:Alloy;
            void Disk(int c,float a,float end,float r,int n=16)=>b.Tube(c,new Vector3(a,0,0),new Vector3(end,0,0),r,n);
            Disk(Rubber,-.5f,.5f,farm?.91f:.958f,24);
            Disk(Black,-.398f,.398f,farm?.95f:1,24);
            Disk(rim,.492f,.52f,.63f,20);Disk(Iron,.518f,.53f,.54f,20);
            Disk(rim,.526f,.552f,.39f);Disk(farm?Pine:Alloy,.55f,.58f,.214f);
            for(int k=0;k<6;k++){
                float a=k*Mathf.PI/3;
                b.Box(Black,.555f,.3f*Mathf.Cos(a),.3f*Mathf.Sin(a),.034f,.07f,.07f);
            }
            if(farm)for(int k=0;k<16;k++){
                float angle=k*22.5f;
                var spin=Quaternion.AngleAxis(angle,Vector3.right);
                var p=spin*new Vector3(0,.96f,0);
                for(int s=-1;s<=1;s+=2)b.Box(Rubber,s*.225f,p.y,p.z,.49f,.065f,.12f,spin*Quaternion.Euler(0,25*s,0));
            }
        }

        static void Chassis(Builder b,bool bus){
            int coat=bus?White:Red,skirt=bus?Teal:Crimson;
            b.Box(Black,0,.58f,-.953f,1.44f,.32f,3.49f);
            b.Box(Black,0,.58f,2.25f,1.44f,.32f,.889f);
            b.Box(coat,0,1.045f,-.965f,2.02f,.58f,3.56f);
            b.Box(coat,0,1.045f,2.265f,2.02f,.58f,.96f);
            if(!bus)b.Box(coat,0,1.045f,1.30f,2.02f,.58f,1.01f);
            b.Box(skirt,0,.574f,-2.45f,2.01f,.37f,.54f);
            b.Box(skirt,0,.574f,-.28f,2.01f,.37f,2.16f);
            b.Box(coat,0,.585f,2.68f,1.98f,.35f,.13f);
            b.Box(Black,0,.388f,2.753f,2.056f,.166f,.167f);
            b.Box(Alloy,0,.446f,2.822f,1.92f,.052f,.04f);
            b.Box(Black,0,.347f,-2.733f,2.056f,.134f,.19f);
            b.Box(Alloy,0,.422f,-2.77f,2.01f,.036f,.15f);
            b.Box(Lens,0,.564f,-2.761f,.313f,.16f,.041f);
            b.Box(Black,0,.862f,2.749f,1.09f,.504f,.045f);
            for(int i=0;i<6;i++)b.Box(Alloy,0,.679f+.072f*i,2.778f,1.02f,.022f,.032f);
            for(int s=-1;s<=1;s+=2){
                float x=s*.792f;
                b.Box(Black,x,.914f,2.754f,.392f,.245f,.035f);
                b.Box(Lens,x,.914f,2.778f,.328f,.178f,.026f);
                b.Box(Amber,s*.95f,.916f,2.778f,.043f,.178f,.027f);
                b.Box(Red,s*.784f,.599f,-2.743f,.255f,.22f,.029f);
                b.Box(Amber,s*.94f,.6f,-2.741f,.053f,.214f,.029f);
                b.Box(Black,s*.93f,.734f,-1.77f,.185f,.05f,.84f);
                b.Box(Black,s*.93f,.734f,2.24f,.185f,.05f,.84f);
                b.Box(Iron,s*1.02f,1.69f,2.417f,.12f,.041f,.038f);
                b.Box(Black,s*1.079f,1.773f,2.398f,.067f,.276f,.127f);
                b.Box(Alloy,s*1.08f,1.773f,2.33f,.061f,.251f,.012f);
            }
            // The dark surround carries a pair of raked screens and wiper blades.
            b.Cabin(Black,1.005f,1.334f,2.455f,1.793f,2.754f,.135f);
            for(int s=-1;s<=1;s+=2){
                b.Box(Glass,s*.454f,1.895f,2.69f,.861f,1.005f,.024f,Quaternion.Euler(-6.87f,0,0));
                b.Box(Glass,s*1.006f,1.906f,2.208f,.024f,.936f,.565f);
                b.Box(Black,s*.47f,1.516f,2.758f,.58f,.022f,.024f,Quaternion.Euler(0,0,s*10));
            }
        }

        static void Door(Builder b){
            b.Box(Black,0,1.311f,0,.037f,2.293f,.491f);
            b.Box(Glass,.019f,1.89f,0,.009f,.96f,.409f);
            b.Box(Glass,.019f,.887f,0,.009f,.826f,.409f);
            b.Box(Amber,.024f,.369f,0,.013f,.04f,.41f);
            b.Box(Alloy,.026f,1.31f,0,.016f,.035f,.427f);
        }
        // Same slot, paint and pivots as the outside. Leave real openings
        // between the pillars so the seated camera can see the passing street.
        static void Cabin30(Builder b){
            b.Box(Rubber,0,.34f,0,2.04f,.14f,5.48f);
            b.Box(Cream,0,2.52f,0,2.04f,.17f,5.5f);
            b.Box(Iron,0,1.17f,2.47f,2,.43f,.52f);
            b.Box(Teal,0,.86f,-2.69f,2,.97f,.1f);
            b.Box(Black,0,1.9f,2.66f,.045f,1.14f,.08f);
            for(int s=-1;s<=1;s+=2){
                b.Box(White,s*.99f,.875f,-.975f,.075f,.95f,3.55f);
                b.Box(Teal,s*.958f,1.32f,-.975f,.075f,.12f,3.55f);
                b.Box(White,s*.99f,.88f,2.25f,.075f,.94f,.92f);
                b.Box(Black,s*.98f,1.91f,2.66f,.11f,1.15f,.11f);
                b.Box(Black,s*.98f,1.91f,1.83f,.075f,1.15f,.08f);
                for(int k=0;k<=4;k++)
                    b.Box(Black,s*.984f,1.89f,-2.67f+.864f*k,.08f,1.15f,.055f);
                for(int k=0;k<3;k++){
                    float z=-2.05f+.81f*k;
                    b.Box(Iron,s*.59f,.61f,z,.16f,.46f,.22f);
                    b.Box(Teal,s*.59f,.89f,z,.65f,.14f,.56f);
                    b.Box(Teal,s*.59f,1.18f,z-.29f,.65f,.62f,.1f);
                    b.Box(Mint,s*.59f,1.49f,z-.29f,.65f,.065f,.12f);
                }
                b.Tube(Amber,new Vector3(s*.37f,2.29f,-2.6f),new Vector3(s*.37f,2.29f,1.79f),.018f);
                b.Tube(Amber,new Vector3(s*.37f,.4f,.77f),new Vector3(s*.37f,2.29f,.77f),.018f);
            }
            b.Box(White,-.99f,.88f,1.3f,.075f,.94f,1.02f);
            b.Box(Iron,-.53f,1.14f,1.54f,.66f,.83f,.15f);
        }
        static void Shuttle(Builder b){
            Chassis(b,true);
            b.Cabin(Black,1.006f,1.334f,2.455f,-2.746f,.809f,0);
            b.Box(Glass,0,1.911f,-2.747f,1.754f,.949f,.022f);
            b.Box(White,0,2.557f,-.066f,2.026f,.206f,5.36f);
            b.Cabin(White,.963f,2.658f,2.767f,-2.68f,2.55f,.052f);
            b.Box(Alloy,0,2.8f,-1.025f,1.312f,.076f,1.06f);
            for(int k=0;k<8;k++)b.Box(Iron,0,2.838f,-1.43f+.115f*k,1.04f,.008f,.048f);
            // Only the street side is continuous. On the curb side the jambs
            // surround a recessed stepwell, clear for the walking passenger.
            b.Box(White,-.704f,.828f,1.3f,.61f,1.02f,1.018f);
            b.Box(Black,-.71f,1.89f,1.3f,.593f,1.126f,1.018f);
            b.Box(Glass,-1.006f,1.906f,1.295f,.023f,.942f,.924f);
            b.Box(Black,-.163f,1.341f,1.3f,.576f,2.221f,1.004f);
            // MannersBus22 brings the passenger up 25 cm across this threshold.
            b.Box(Iron,.885f,.121f,1.3f,.294f,.067f,1.01f);
            b.Box(Amber,1.014f,.138f,1.3f,.04f,.041f,1.01f);
            b.Box(Iron,.428f,.187f,1.3f,.68f,.126f,1.008f);
            b.Box(Amber,.762f,.233f,1.3f,.034f,.039f,1.01f);
            for(int s=-1;s<=1;s+=2){
                b.Box(Black,.935f,1.298f,1.3f+.532f*s,.16f,2.316f,.093f);
                for(int k=0;k<4;k++){
                    float z=-2.206f+.844f*k;
                    b.Box(Glass,s*1.007f,1.906f,z,.022f,.955f,.789f);
                    b.Box(Black,s*1.02f,2.141f,z,.009f,.026f,.79f);
                }
                b.Box(Teal,s*1.011f,.994f,-.97f,.013f,.453f,3.53f);
                b.Box(Mint,s*1.012f,1.271f,-.97f,.013f,.048f,3.53f);
                b.Box(Amber,s*1.012f,.495f,-2.441f,.03f,.077f,.121f);
                b.Box(Amber,s*1.012f,.495f,.49f,.03f,.077f,.121f);
                b.Tube(Amber,new Vector3(.876f,.15f,1.3f+.437f*s),new Vector3(.876f,1.797f,1.3f+.437f*s),.019f,8);
            }
            b.Box(Teal,0,.993f,-2.749f,1.997f,.45f,.016f);
            b.Box(Black,0,2.552f,2.623f,1.432f,.194f,.028f);
            // Amber destination board. Five columns per letter, low bit at the top.
            int[] local={31,16,16,16,16,14,17,17,17,14,14,17,17,17,17,30,5,5,5,30,31,16,16,16,16};
            for(int i=0;i<local.Length;i++)for(int j=0;j<5;j++)
                if((local[i]&(1<<j))!=0)b.Box(Amber,(14-i-i/5)*.036f,2.615f-j*.032f,2.64f,.029f,.025f,.015f);
        }

        static void Pumper(Builder b){
            Chassis(b,false);
            b.Cabin(White,1.009f,1.334f,2.464f,.539f,1.8f,0);
            b.Cabin(White,1.012f,2.455f,2.838f,.54f,2.63f,.054f);
            b.Box(Black,0,2.872f,1.92f,1.392f,.07f,.309f);
            b.Box(Red,-.48f,2.932f,1.92f,.41f,.112f,.289f);
            b.Box(Blue,.48f,2.932f,1.92f,.41f,.112f,.289f);
            b.Cabin(Red,1.015f,1.334f,2.26f,-2.738f,.575f,0);
            b.Box(Crimson,0,2.279f,-1.08f,1.916f,.063f,3.22f);
            b.Box(Red,0,.559f,1.319f,2.026f,.394f,1.04f);
            for(int s=-1;s<=1;s+=2){
                b.Box(Black,s*1.013f,1.914f,1.204f,.02f,1.012f,1.063f);
                b.Box(Glass,s*1.025f,1.914f,1.204f,.011f,.908f,.936f);
                b.Box(White,s*1.012f,1.209f,1.651f,.019f,.095f,2.162f);
                b.Box(Iron,s*1.021f,1.053f,.838f,.03f,.063f,.249f);
                // Roll-up lockers, grab handles, pump manifold and pressure dials.
                for(int k=0;k<2;k++){
                    float z=-2.031f+k*1.085f;
                    b.Box(Iron,s*1.017f,1.505f,z,.017f,1.276f,1.009f);
                    b.Box(Alloy,s*1.029f,1.526f,z,.011f,1.183f,.937f);
                    for(int j=0;j<10;j++)b.Box(Iron,s*1.035f,1.018f+j*.108f,z,.008f,.013f,.944f);
                    b.Box(Black,s*1.046f,1.097f,z,.031f,.065f,.362f);
                }
                b.Box(Iron,s*1.014f,1.42f,.119f,.024f,1.433f,.754f);
                for(int i=0;i<3;i++){
                    float z=-.121f+i*.233f;
                    b.Tube(White,new Vector3(1.027f*s,1.907f,z),new Vector3(1.043f*s,1.907f,z),.078f);
                    b.Tube(i==1?Blue:Crimson,new Vector3(1.026f*s,1.343f,z),new Vector3(1.071f*s,1.343f,z),.092f);
                    b.Tube(Alloy,new Vector3(1.071f*s,1.343f,z),new Vector3(1.082f*s,1.343f,z),.068f);
                }
                b.Box(Alloy,s*.347f,2.616f,-1.091f,.063f,.099f,3.218f);
                b.Box(Alloy,s*.347f,2.768f,-1.091f,.067f,.087f,3.218f);
                for(int k=0;k<3;k++)b.Box(Iron,s*.347f,2.691f,-2.434f+1.32f*k,.049f,.138f,.052f);
                b.Box(Alloy,s*.842f,1.729f,-2.76f,.034f,1.306f,.064f);
                for(int k=0;k<3;k++){
                    float x=s*(.462f+.166f*k);
                    b.Tube(k==2?Crimson:Cream,new Vector3(x,2.39f,-2.711f),new Vector3(x,2.39f,.484f),.077f);
                    b.Tube(Alloy,new Vector3(x,2.39f,-2.786f),new Vector3(x,2.39f,-2.631f),.084f);
                }
                for(int k=0;k<4;k++)b.Box(Amber,s*.37f,1.012f+.272f*k,-2.758f,.846f,.128f,.038f,Quaternion.Euler(0,0,-s*28));
            }
            for(int k=0;k<11;k++)b.Box(Alloy,0,2.703f,-2.626f+.303f*k,.69f,.04f,.061f);
            for(int k=0;k<3;k++)b.Box(Iron,0,2.452f,-2.434f+1.32f*k,1.855f,.273f,.068f);
        }

        static void Tractor(Builder b){
            b.Box(Pine,0,.694f,.051f,.721f,.413f,4.343f);
            b.Box(Iron,0,.47f,1.66f,1.489f,.169f,.195f);
            b.Box(Iron,0,.809f,-1.33f,1.577f,.31f,.352f);
            b.Cabin(Green,.575f,.84f,1.307f,.247f,2.353f,.143f);
            b.Box(Black,0,1.056f,2.307f,.779f,.394f,.048f,Quaternion.Euler(-17,0,0));
            for(int i=-4;i<=4;i++)b.Box(Iron,.076f*i,1.056f,2.337f,.023f,.357f,.029f,Quaternion.Euler(-17,0,0));
            b.Box(Iron,0,.564f,2.226f,.908f,.237f,.38f);
            for(int i=-3;i<=3;i++)b.Box(Black,i*.113f,.562f,2.421f,.018f,.227f,.019f);
            b.Cabin(Pine,.635f,.935f,1.283f,-1.558f,.476f,0);
            b.Cabin(Glass,.583f,1.263f,2.237f,-1.46f,.439f,.119f);
            b.Cabin(Green,.699f,2.231f,2.34f,-1.544f,.434f,.049f);
            b.Tube(Iron,new Vector3(0,2.338f,-.35f),new Vector3(0,2.395f,-.35f),.097f);
            b.Tube(Amber,new Vector3(0,2.394f,-.35f),new Vector3(0,2.488f,-.35f),.076f);
            b.Tube(Iron,new Vector3(.43f,1.22f,.688f),new Vector3(.43f,2.016f,.688f),.07f);
            b.Tube(Black,new Vector3(.43f,2,.688f),new Vector3(.43f,2.132f,.786f),.051f);
            for(int s=-1;s<=1;s+=2){
                b.Box(Lens,s*.523f,.838f,2.34f,.166f,.156f,.07f);
                b.Box(Cream,s*.574f,1.186f,1.392f,.016f,.07f,1.593f);
                b.Box(Black,s*.575f,1.079f,1.73f,.016f,.086f,.866f);
                b.Box(Pine,s*.583f,1.753f,-1.378f,.058f,.982f,.065f);
                b.Box(Pine,s*.573f,1.754f,.292f,.052f,1.008f,.056f,Quaternion.Euler(-7,0,0));
                b.Box(Pine,s*.583f,1.74f,-.276f,.045f,.978f,.049f);
                b.Box(Green,s*.752f,1.683f,-1.33f,.451f,.095f,1.164f);
                for(int e=-1;e<=1;e+=2)b.Box(Green,s*.752f,1.485f,-1.33f+.672f*e,.452f,.103f,.447f,Quaternion.Euler(55*e,0,0));
                b.Box(Iron,s*.587f,.638f,.031f,.041f,.616f,.277f);
                for(int k=0;k<2;k++)b.Box(Iron,s*.574f,.38f+.292f*k,.035f,.322f,.054f,.358f);
                b.Box(Pine,s*.442f,.614f,-2.29f,.095f,.138f,.378f);
                b.Box(Iron,s*.527f,.58f,-2.423f,.459f,.166f,.069f);
                b.Box(Red,s*.64f,.58f,-2.47f,.197f,.121f,.039f);
            }
            b.Box(Iron,0,.61f,-2.205f,.238f,.162f,.582f);
            b.Box(Iron,0,.971f,-2.346f,.079f,.844f,.074f);
            // Rear-facing slow vehicle triangle with its red reflective border.
            b.Face(Red,new Vector3(-.394f,.986f,-2.394f),new Vector3(0,1.653f,-2.394f),new Vector3(.394f,.986f,-2.394f));
            b.Face(Orange,new Vector3(-.274f,1.059f,-2.4f),new Vector3(0,1.522f,-2.4f),new Vector3(.274f,1.059f,-2.4f));
        }
    }
}
