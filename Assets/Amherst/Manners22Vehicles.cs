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
        readonly Mesh[] shuttle=new Mesh[3],doors=new Mesh[3],roadTyres=new Mesh[3];
        readonly Mesh[] pumper=new Mesh[3],tractor=new Mesh[3],frontTyres=new Mesh[3],rearTyres=new Mesh[3];
        Mesh fireLens;
        internal bool PumperReady { get; private set; }
        internal bool TractorReady { get; private set; }
        readonly Material transit,window;
        readonly Material[] glazed;
        internal bool ShuttleReady { get; private set; }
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
            internal float steer79;
            internal Vehicle vehicle;
        }
        readonly Vehicle[] fleet=new Vehicle[Capacity];
        readonly Seen[] current=new Seen[Capacity];
        int count;
        internal int seated30=-1;

        internal Manners22Vehicles(){
            if(!Valley.Headless){
                transit=Resources.Load<Material>("Props32Wheels/Transit");
                window=Valley.NewMaterial("LitTransparent");
                if(transit&&window){
                    window.SetColor("_BaseColor",new Color(.045f,.11f,.14f,.34f));
                    window.SetFloat("_Smoothness",.82f);
                    window.SetFloat("_Cull",0);
                    window.SetShaderPassEnabled("MOTIONVECTORS",true);
                    transit.SetShaderPassEnabled("MOTIONVECTORS",true);
                    glazed=new[]{transit,window};
                    ShuttleReady=Load("Shuttle",shuttle,"ShuttleDoor",doors,"CoachWheel",roadTyres);
                    PumperReady=Load("Pumper",pumper)&&roadTyres[0]&&roadTyres[1]&&roadTyres[2];
                    TractorReady=Load("Tractor",tractor,"FieldFront",frontTyres,"FieldRear",rearTyres);
                }else Debug.LogError("Missing Transit paint or LitTransparent glass");
            }
            props=new Props22("Manners22 service fleet",Capacity*7,true);
            for(int i=0;i<Capacity;i++){
                var v=fleet[i]=new Vehicle();
                for(int j=0;j<v.parts.Length;j++)v.parts[j]=props.Rent();
            }
        }
        bool Load(string name,Mesh[] body,string a=null,Mesh[] first=null,string b=null,Mesh[] second=null){
            var model=Resources.Load<GameObject>("Props32Wheels/"+name);
            if(model){
                foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true)){
                    var mesh=filter.sharedMesh;
                    if(!mesh)continue;
                    if(mesh.name=="PumperLens_LOD0")fireLens=mesh;
                    for(int level=0;level<3;level++){
                        string suffix="_LOD"+level;
                        if(mesh.name==name+suffix)body[level]=mesh;
                        if(first!=null&&mesh.name==a+suffix)first[level]=mesh;
                        if(second!=null&&mesh.name==b+suffix)second[level]=mesh;
                    }
                }
                bool valid=name!="Pumper"||fireLens;
                for(int level=0;level<3;level++){
                    int count=level==0?2:1;
                    if(!body[level]||body[level].subMeshCount!=count||
                       first!=null&&(!first[level]||first[level].subMeshCount!=(name=="Shuttle"?count:1))||
                       second!=null&&(!second[level]||second[level].subMeshCount!=1))valid=false;
                }
                if(valid)return true;
            }
            Debug.LogError("Missing or incomplete Props32Wheels/"+name);
            return false;
        }

        // LampsFor22 supplies the blink phase and its existing red and white materials.
        internal void FireFlash(Props22 signals,in Matrix4x4 pose,bool red,Material ink){
            if(!PumperReady||!ink)return;
            var center=new Vector3(red?-.48f:.48f,2.901f,1.92f);
            signals.Next(fireLens,ink,pose*Matrix4x4.Translate(center));
        }

#if AMHERST_TESTS
        internal int MissionBuses58(out Vector2 map){
            map=default;
            int drawn=0;
            foreach(var v in fleet){
                if(v.uid> -56||v.uid<= -100||v.role!=2)continue;
                var view=v.parts[0].View58;
                if(!view||!view.enabled||view.forceRenderingOff||!view.gameObject.activeInHierarchy)continue;
                var at=view.transform.position;
                map=new Vector2(at.x,-at.z);
                drawn++;
            }
            return drawn;
        }
#endif
        internal void Begin(){
            count=0;
            foreach(var v in fleet)v.used=false;
        }
        internal void Add(int uid,int role,Matrix4x4 pose,float travel,float door,float steer79=0){
            if(count>=Capacity||(role!=2&&role!=5&&role!=6))return;
            ref var car=ref current[count++];
            car=new Seen{uid=uid,role=role,pose=pose,travel=travel,door=Mathf.Clamp01(door),steer79=steer79};
            foreach(var v in fleet)if(v.visible&&!v.used&&v.uid==uid){
                v.used=true;car.vehicle=v;break;
            }
        }
        internal void Draw(){
            int free=0;
            Vector3 eye=Valley.Cam?Valley.Cam.transform.position:Vector3.zero;
            if(transit)LitGlow.Set(transit,Color.white*Mathf.Lerp(210,1740,Valley.Night));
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
                float distance=(at-eye).sqrMagnitude;
                int level=car.uid==seated30||distance<625?0:distance<4900?1:2;
                if(!(car.role==2?ShuttleReady:car.role==5?PumperReady:TractorReady)){
                    foreach(var part in parts)part.Show(false);
                    continue;
                }
                if(car.role==2){
                    TransitPart(parts[0],shuttle[level],car.pose);
                    float lift=Mathf.SmoothStep(0,.065f,car.door*5);
                    float slide=Mathf.SmoothStep(0,.5f,(car.door-.15f)/.85f);
                    for(int s=-1;s<=1;s+=2)
                        TransitPart(parts[s<0?5:6],doors[level],car.pose*Matrix4x4.Translate(new Vector3(1.038f+lift,0,1.30f+s*(.25f+slide))));
                }else{
                    TransitPart(parts[0],car.role==5?pumper[level]:tractor[level],car.pose);
                    parts[5].Show(false);parts[6].Show(false);
                }
                if(car.role==6){
                    Axle(frontTyres[level],car,1,1.66f,.745f,.47f);
                    Axle(rearTyres[level],car,3,-1.33f,.747f,.81f);
                }else{
                    Axle(roadTyres[level],car,1,2.24f,.876f,RoadRadius);
                    Axle(roadTyres[level],car,3,-1.77f,.876f,RoadRadius);
                }
            }
            foreach(var v in fleet)if(v.visible&&!v.used){
                foreach(var part in v.parts)part.Show(false);
                v.visible=false;
            }
        }
        void TransitPart(Props22.Slot slot,Mesh mesh,in Matrix4x4 pose){
            if(!mesh||!transit||!window){slot.Show(false);return;}
            slot.Bind(mesh,transit,pair:mesh.subMeshCount==2?glazed:null);
            slot.Place(pose);
        }
        void Axle(Mesh wheels,in Seen car,int first,float z,float x,float radius){
            var spin=Quaternion.AngleAxis(car.travel*Mathf.Rad2Deg/radius,Vector3.right);
            if(first==1)spin=Quaternion.AngleAxis(car.steer79*Mathf.Rad2Deg,Vector3.up)*spin;
            var centre=new Vector3(x,radius,z);
            var right=car.pose*Matrix4x4.TRS(centre,spin,Vector3.one);
            TransitPart(car.vehicle.parts[first],wheels,right);
            centre.x=-x;
            var left=car.pose*Matrix4x4.TRS(centre,spin*new Quaternion(0,1,0,0),Vector3.one);
            TransitPart(car.vehicle.parts[first+1],wheels,left);
        }
        internal void Dispose(){
            props.Dispose();
            Object.Destroy(window);
        }
    }
}
