using System.Collections.Generic;
using UnityEngine;
using Unity.Collections;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using static Amherst.WorldData;

namespace Amherst {
    public sealed partial class Neighborhood {
        // At most 40 cells touch the Low view disk. Nine slots remain for landing.
        bool Switch30Keep(Vector2Int key)=>Intro32Keep(key)||host!=null&&host.Flying44&&
            (Gap2(key,host.Eye44)<=host.ReachSquared44||InTakeoff49(key));
        bool InTakeoff49(Vector2Int key)=>host!=null&&(host.Rising49||host.Switch30Strip)&&active.TryGetValue(key,out var block)&&Valley.Visible(block.bounds);
        // The destination stands when its cell and the eight around it do.
        internal bool Switch30Ground(Vector2 p){
            var cell=Cell(p);
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
                if(!active.TryGetValue(cell+new Vector2Int(i,j),out var block))return false;
                if(i==0&&j==0&&block.contact==null)return false;
            }
            return true;
        }

        // The valley mesh leaves a hole where the live cells belong, and a flight moves the cells. Until the ring
        // stands again, a coarse ground 3 m under the real one lies along the whole way, so no cell shows without.
        const float Switch30Step=24,Switch30Half=816;
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct Flight259Vertex {
            public Vector3 point,normal;
            public Vector2 uv;
        }
        static readonly VertexAttributeDescriptor[] flight259Layout={
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2)
        };
        GameObject switch30Floor;
        Vector2 switch30Start,switch30End,switch30Along;
        NativeArray<Flight259Vertex> flight259Verts;
        NativeArray<int> flight259Indices;
        Mesh flight259Mesh;
        Vector3 flight259Min,flight259Max;
        int flight259Wide,flight259Rows,flight259Done,flight259Stage,flight259Hold;
        internal void Switch30Floor(Vector2 from,Vector2 to,bool woods41,bool stage=false){
            Switch30FloorDrop();
            if(woods41)StartWoods41(from,to);
            switch30Start=from;switch30End=to;
            float length=Vector2.Distance(from,to);
            switch30Along=length>1?(to-from)/length:Vector2.up;
            flight259Wide=(int)(Switch30Half*2/Switch30Step)+1;
            flight259Rows=Mathf.CeilToInt((length+Switch30Half*2)/Switch30Step)+1;
            flight259Verts=new NativeArray<Flight259Vertex>(flight259Wide*flight259Rows,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            flight259Min=Vector3.positiveInfinity;flight259Max=Vector3.negativeInfinity;
            flight259Done=0;flight259Hold=0;flight259Stage=1;
            if(stage)Flight259SampleSlice(.0009);
            else Flight259Finish();
        }
        void Flight259SampleSlice(double budget){
            double until=Time.realtimeSinceStartupAsDouble+budget;
            var along=switch30Along;
            var across=new Vector2(along.y,-along.x);
            float south=Data.lake27==null?-9300:Lake27Data.Y0;
            var verts=flight259Verts;
            int wide=flight259Wide,end=flight259Rows,j=flight259Done;
            var min=flight259Min;var max=flight259Max;
            while(j<end){
                int row=j*wide;
                for(int i=0;i<wide;i++){
                    var p=switch30Start+along*(j*Switch30Step-Switch30Half)+across*(i*Switch30Step-Switch30Half);
                    p=new Vector2(Mathf.Clamp(p.x,-10800,22188),Mathf.Clamp(p.y,south,14088));
                    var pt=new Vector3(p.x,Switch30FloorHeight(p),-p.y);
                    min=Vector3.Min(min,pt);max=Vector3.Max(max,pt);
                    verts[row+i]=new Flight259Vertex{point=pt,normal=Vector3.up,uv=ValleyUV(p)};
                }
                j++;
                if(budget>0&&j<end&&(j&3)==0&&Time.realtimeSinceStartupAsDouble>=until)break;
            }
            flight259Min=min;flight259Max=max;
            flight259Done=j;
            if(flight259Done>=end)flight259Stage=2;
        }
        // Central differences on the regular grid avoid Unity's RecalculateNormals cost.
        void Flight259NormalsAndIndices(){
            int wide=flight259Wide,rows=flight259Rows;
            flight259Indices=new NativeArray<int>(6*(wide-1)*(rows-1),Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            var verts=flight259Verts;
            var order=flight259Indices;
            for(int j=0,n=0;j<rows;j++){
                int j0=j>0?j-1:j,j1=j+1<rows?j+1:j;
                int row=j*wide,row0=j0*wide,row1=j1*wide;
                for(int i=0;i<wide;i++){
                    int i0=i>0?i-1:i,i1=i+1<wide?i+1:i;
                    int k=row+i;
                    var v=verts[k];
                    var normal=Vector3.Cross(verts[row+i1].point-verts[row+i0].point,verts[row1+i].point-verts[row0+i].point);
                    v.normal=normal.sqrMagnitude>1e-6f?normal.normalized:Vector3.up;
                    verts[k]=v;
                    if(i==wide-1||j==rows-1)continue;
                    order[n++]=k;order[n++]=k+1;order[n++]=k+wide;
                    order[n++]=k+wide;order[n++]=k+1;order[n++]=k+wide+1;
                }
            }
        }
        void Flight259BuildMesh(){
            int vertexCount=flight259Verts.Length,indexCount=flight259Indices.Length;
            const MeshUpdateFlags quick=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
            var bounds=new Bounds();
            bounds.SetMinMax(flight259Min,flight259Max);
            var mesh=new Mesh{name="Switch30 ground",indexFormat=IndexFormat.UInt32};
            mesh.SetVertexBufferParams(vertexCount,flight259Layout);
            mesh.SetVertexBufferData(flight259Verts,0,0,vertexCount,0,quick);
            mesh.SetIndexBufferParams(indexCount,IndexFormat.UInt32);
            mesh.SetIndexBufferData(flight259Indices,0,0,indexCount,quick);
            mesh.subMeshCount=1;
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,indexCount){bounds=bounds,vertexCount=vertexCount},quick);
            mesh.bounds=bounds;
            mesh.UploadMeshData(true);
            flight259Verts.Dispose();flight259Verts=default;
            flight259Indices.Dispose();flight259Indices=default;
            flight259Mesh=mesh;
        }
        void Flight259Attach(){
            var mesh=flight259Mesh;
            flight259Mesh=null;
            if(!mesh)return;
            switch30Floor=Make(transform,"Switch30 ground",mesh,ground41?ground41:slope);
            var view=switch30Floor.GetComponent<MeshRenderer>().Unbounced();
            view.shadowCastingMode=ShadowCastingMode.Off;
        }
        internal bool Flight259Step(bool slice=true){
            switch(flight259Stage){
                case 0:return true;
                case 1:
                    // Cap row sampling at three hold frames so the whole sequence finishes within six.
                    Flight259SampleSlice(slice&&++flight259Hold<3?.001:0);
                    return false;
                case 2:
                    Flight259NormalsAndIndices();
                    flight259Stage=3;
                    return false;
                case 3:
                    Flight259BuildMesh();
                    flight259Stage=4;
                    return false;
                default:
                    Flight259Attach();
                    flight259Stage=0;
                    return true;
            }
        }
        internal void Flight259Finish(){
            while(flight259Stage!=0&&!Flight259Step(false)){}
        }
        void Flight259Release(){
            if(flight259Verts.IsCreated){flight259Verts.Dispose();flight259Verts=default;}
            if(flight259Indices.IsCreated){flight259Indices.Dispose();flight259Indices=default;}
            if(flight259Mesh){Destroy(flight259Mesh);flight259Mesh=null;}
            flight259Stage=flight259Done=flight259Hold=0;
        }
        // Its points are 24 m apart: from a high bank it would cut across a pond above the bed and show through the
        // water. Around the two ponds it stays well under their surface.
        float Switch30FloorHeight(Vector2 p){
            float y=Data.Height(p)-3;
            bool puffers=p.x>-568&&p.x<40&&p.y>-3336&&p.y<-2760;
            bool campus=p.x>-1200&&p.x<-816&&p.y>-192&&p.y<336;
            return puffers||campus?Mathf.Min(y,Swim21PondLevel(campus)-8):y;
        }
        internal void Switch30FloorDrop(){
            Flight259Release();
            StopWoods41();
            if(!switch30Floor)return;
            Destroy(switch30Floor.GetComponent<MeshFilter>().sharedMesh);
            switch30Floor.SetActive(false);Destroy(switch30Floor);
            switch30Floor=null;
        }
#if AMHERST_TESTS
        // Is there ground at this place: a live cell, the strip, or the valley mesh well away from its holes?
        internal bool Switch30Under(Vector2 p){
            if(active.ContainsKey(Cell(p)))return true;
            if(!switch30Floor||!switch30Floor.activeInHierarchy)return false;
            var r=p-switch30Start;
            float along=Vector2.Dot(r,switch30Along),across=Vector2.Dot(r,new Vector2(switch30Along.y,-switch30Along.x));
            if(along>=-Switch30Half&&along<=Vector2.Distance(switch30Start,switch30End)+Switch30Half&&Mathf.Abs(across)<=Switch30Half)return true;
            static float Square(Vector2 v)=>Mathf.Max(Mathf.Abs(v.x),Mathf.Abs(v.y));
            return Mathf.Min(Square(r),Square(p-switch30End))>600;
        }
#endif
    }
    public sealed partial class Homecoming {
        internal bool Flying44=>Switch30Flying&&!Switch30Near&&!Valley.Headless;
        internal bool Rising49=>Flying44&&Switch30Clock<=1;
        internal Vector2 Eye44{get;private set;}
        internal float ReachSquared44=>flightPeak41==320?400*400:295*295;
        const float Switch30Up=1.72f,Switch30DownTime=1.78f;
        bool Switch30Flying,Switch30Near,Switch30Skipped;
        int Switch30Target;
        float Switch30Distance;
        static bool Switch30Glide(float metres,bool visible)=>metres<30&&visible;
        static float Switch30Travel(float metres)=>Mathf.Clamp(.5f+metres/2000,.5f,2.5f);
        float Switch30Clock,Switch30Wait,Switch30Cross,Switch30Wind,Switch30Fov;
        Vector3 Switch30Eye,Switch30From;
        Quaternion Switch30Facing;
        internal bool Switch30Landing31=>Switch30Flying&&!Switch30Near&&traveler!=Switch30Target;
        Vector2 Switch30Stream=>Switch30Flying&&!Switch30Near&&!flight259Pending?Switch30Lives[Switch30Target].map:player;
        internal Vector2 Flight259DoorFocus=>Flying44&&!Coop16Runs?Switch30Stream:Rooms19Player;
        internal bool Flight259Busy=>Flying44&&(town.Flight259Busy||Flight259Cut);
        int flight259Heavy=-1;
        internal bool Flight259Cut=>flight259Heavy==Time.frameCount;
        float Switch30End=>Switch30Near?.7f:Switch30Up+Switch30Cross+Switch30DownTime;
        internal bool Flight301Solo=>Flying44&&!Coop16Runs;
        // Resume full updates before a long flight reaches street level.
        internal bool Flight275High=>Flight301Solo&&Switch30Clock>=.48f&&
            Switch30End-Switch30Clock>.48f*Switch30DownTime/Switch30Up;
        int flight301Charged=-1;
        double flight301Spent;
        internal double Flight301Spent=>flight301Charged==Time.frameCount?flight301Spent:0;
        void Flight301Charge(double start){
            flight301Spent=Flight301Spent+(Time.realtimeSinceStartupAsDouble-start);
            flight301Charged=Time.frameCount;
        }
        bool flight275FolkTurn;
        float flight275Folk,flight275Traffic,flight275Kerb;
        int flight275Cars;

        void Flight275Folk(float dt){
            if(Flight275High&&!flight275FolkTurn&&flight275Folk==0&&dt<=.033f){
                flight275Folk=dt;
                return;
            }
            float held=flight275Folk;
            flight275Folk=0;
            // A hitch can push two frames past the normal simulation limit.
            if(held+dt>.066f){FolkTick(held);held=0;}
            FolkTick(dt+held);
        }

        void Flight275Traffic(float dt){
            if(steps268TrafficFilled==Time.frameCount){flight275Cars=town.passing.Count;return;}
            if(Flight275High&&flight275FolkTurn&&flight275Traffic==0&&dt<=.033f&&trafficLive){
                flight275Traffic=dt;
                // Missions and the player's cars append fresh poses after this hook.
                var cars=town.passing;
                if(cars.Count>flight275Cars)cars.RemoveRange(flight275Cars,cars.Count-flight275Cars);
                return;
            }
            float held=flight275Traffic;
            flight275Traffic=0;
            // After the cut, traffic and the new street furniture share the same turn.
            double start=Flight275High&&traveler==Switch30Target?Time.realtimeSinceStartupAsDouble:0;
            if(held+dt>.066f){TrafficTick(held);held=0;}
            TrafficTick(dt+held);
            if(start>0)Flight301Charge(start);
        }

        void Flight275Kerb(float dt){
            if(Flight275High&&flight275FolkTurn&&dt>0){flight275Kerb+=dt;return;}
            float held=flight275Kerb;
            flight275Kerb=0;
            double start=Flight275High?Time.realtimeSinceStartupAsDouble:0;
            KerbsideLate(dt+held);
            if(start>0)Flight301Charge(start);
        }

        bool Switch30Park(){
            if(Bike29Riding)Bike29Off(false);
            else if(TriumphRiding)return TriumphDismount();
            else if(lake27Riding)Lake27Out(Lake27Boat.Live,false);
            else if(!walking){
                ToggleCar();
                if(walking&&street13Other)Street13Leave(parked,parkedHeading,parkFloor);
            }
            return walking&&!Lake27Mounted;
        }
        int flight259Release;
        float flight259Elapsed;
        bool flight259Pending,flight259Scanned;
        void Switch30Start(int id){
            long start31=Load13.Begin();
            Switch30Eye=lens.transform.position;Switch30Facing=lens.transform.rotation;Switch30Fov=lens.fieldOfView;
            if(!Switch30Park())return;
            var old=Switch30Lives[traveler];
            Switch30Remember(old);
            if(Swim21Swimming){
                // An anchored boat can be offshore. Keep it there, return on land.
                Swim21Reset();old.map=waterside[1].lane;old.first=true;old.onFoot=true;old.layer=-1;
            }
            Switch30ChooseScene(traveler);
            Switch30ResumeLeft=0;
            Switch30From=data.spans.Position(player,floor,1.35f);
            var next=Switch30Lives[id];
            float range=Switch30Distance=Vector2.Distance(player,next.map);
            Switch30Near=town.Tile(next.map)!=null&&range<30&&Switch30Glide(range,
                Guns27Sight(Switch30From,data.spans.Position(next.map,next.layer>0?data.spans.At(next.map):null,
                    town.WalkLift(next.map)+1.38f*travelers[id].stature)));
            Switch30Clock=Switch30Wait=0;Switch30Skipped=false;
            Switch30Target=id;Switch30Flying=true;Eye44=player;
            flight259Pending=!Switch30Near&&!Valley.Headless;
            flight259Release=Time.frameCount;
            flight259Elapsed=0;flight259Scanned=false;flight312Stage=0;
            if(!Switch30Near){
                long floor31=Load13.Begin();
                flightPeak41=gfx15.preset==0||Valley.Headless?320:180;
                flightPeers41=Coop16Runs?coop16.Count:0;
                town.Switch30Floor(player,next.map,flightPeak41==180,flight259Pending);
                Load13.End(Load13.FlightFloor,floor31);
                Hud.Paint-=Switch30Caption;Hud.Paint+=Switch30Caption;
            }else town.Switch30FloorDrop();
            Switch30Cross=Switch30Travel(range);
            if(Switch30Near)Switch30Arrive();
            else Switch30Weight=1;
            Load13.End(Load13.FlightStart,start31);
        }
        void Switch30Arrive(){
            if(Flying44)flight259Heavy=Time.frameCount;
            long start31=Load13.Begin();
            var s=Switch30Lives[Switch30Target];
            Switch30Prepare(Switch30Target);
            long part44=start31;
            Load13.Next(Load13.Prepare44,ref part44);
            Switch30Previous=traveler;
            Switch30PhoneProp(traveler,false);
            ParkPhysics();ResetSlide();ResetTiming();
            Switch30Stand(s);
            parked=s.car;parkedHeading=s.bearing;parkFloor=s.deck>0?data.spans.At(parked):null;
            RestoreParked(s.deck);
            Load13.Next(Load13.Stand44,ref part44);
            int model78=s.selection78-1;
            SelectOwn78(Owned78(model78)?model78:-1);
            Load13.Next(Load13.Vehicle44,ref part44);
            if(model78<0){enamel=s.paint;Coat();}
            Load13.Next(Load13.Coat44,ref part44);
            Switch30Weight=Switch30Near?0:1;
            ChooseTraveler(Switch30Target);
            Load13.Next(Load13.Traveler44,ref part44);
            if(!Coop16Runs)ResetTraffic();
            Load13.Next(Load13.Traffic44,ref part44);
            Pose(1);
            Load13.End(Load13.Pose44,part44);
            // Coop16Nearest2 and the host's remote spawn rings keep serving
            // other streets. A full reset here would wipe out their populations.
            long reset31=Load13.Begin();
            ResetHooks(Coop16Runs);
            Load13.Next(Load13.FlightReset,ref reset31);
            Crash8Repair();
            Load13.Next(Load13.FlightRepair,ref reset31);
            if(Events16Host.Live!=null&&!coop16Client)Events16Host.Live.Events16Clear("left the place");
            if(target>=0){
                // Track can route on its next update after the traffic reset.
                if(Flying44){route.Clear();next=0;remaining=0;guidePath=null;cruise=false;recheck=Time.time+.05f;}
                else Navigate(target);
            }
            lastActivity=Time.realtimeSinceStartupAsDouble;
            Load13.End(Load13.Finish44,reset31);
            Load13.End(Load13.FlightArrive,start31);
        }
        static float Switch30Ease(float start,float end,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));
        int flightPeak41=320,flightPeers41;
        float Switch30Altitude(float t)=>25*Switch30Ease(0,.48f,t)+65*Switch30Ease(.56f,1.01f,t)+(flightPeak41-90)*Switch30Ease(1.09f,1.61f,t);
        bool Switch30Any(){
            foreach(var button in Actions.Buttons)if(button.WasPressedThisFrame())return true;
            return testing&&castTaps.Count!=0;
        }
        bool switch30PagesDirty=true;
        void OnTransformChildrenChanged(){switch30PagesDirty=true;}
        bool Switch30PagesHidden(){
            if(switch30PagesDirty)return false;
            foreach(var page in Switch30Pages){
                var root=page.rootVisualElement;
                if(root==null)continue;
                var opacity=root.style.opacity;
                if(opacity.keyword!=StyleKeyword.Undefined||opacity.value!=0)return false;
            }
            return true;
        }
        // A flight shows the world and one name. Everything else fades back in once it has landed.
        readonly List<UIDocument> Switch30Pages=new List<UIDocument>();
        UIDocument switch30Hud;
        void Switch30Fade(float dt){
            float fade=active72&&!bus72||Switch30Flying&&!Switch30Near&&!Pad16.Lost?0:Mathf.MoveTowards(Hud.Fade,1,dt/.35f);
            if(fade!=Hud.Fade)Hud.Fade=fade;
        }
        float pageOpacity36=1;
        internal void FadePages36(float fade){
            if(fade==pageOpacity36&&(fade>=1||fade==0&&Switch30PagesHidden()))return;
            pageOpacity36=fade;
            if(!switch30Hud&&TryGetComponent<Hud>(out var hud))switch30Hud=hud.Document;
            // Pages of their own beside the Hud: race cards, the phone. One may open during a flight.
            if(switch30PagesDirty){
                // Include hidden pages so reactivation does not require another hierarchy traversal.
                GetComponentsInChildren(true,Switch30Pages);
                Switch30Pages.RemoveAll(static page=>page.gameObject.name=="Hud"||page.gameObject.name=="Intro30"||page.gameObject.name=="Arrival72");
                switch30PagesDirty=false;
            }
            foreach(var page in Switch30Pages)
                if(page!=switch30Hud&&page.rootVisualElement!=null){
                    var opacity=page.rootVisualElement.style.opacity;
                    if(opacity.keyword!=StyleKeyword.Undefined||opacity.value!=fade)page.rootVisualElement.style.opacity=fade;
                }
        }
        void Switch30Caption(){
            if(!Switch30Flying){Hud.Paint-=Switch30Caption;return;}
            var panel=Hud.Layer("switch");
            string name=Switch30Name(Switch30Target);
            panel.Word(name,Hud.W-339,Hud.H-75,300,30,22,new Color(0,0,0,.7f),"heavy",TextAnchor.MiddleRight);
            panel.Word(name,Hud.W-340,Hud.H-76,300,30,22,new Color(1,.98f,.92f),"heavy",TextAnchor.MiddleRight);
        }
        void Switch30Advance(float dt){
            Switch30Fade(dt);
            if(!Switch30Flying){
                if(flight259Pending){flight259Pending=false;flight259Elapsed=0;town.Switch30FloorDrop();}
                else if(town.Queued==0)town.Switch30FloorDrop();
                return;
            }
            // Drop woods immediately on menu or peer changes, even during the strip hold.
            if(!Switch30Near&&(page!=0||window16||flightPeers41!=(Coop16Runs?coop16.Count:0)))
                town.StopWoods41();
            // Hold the shoulder until the strip covers both rings. Keep the original landing time.
            if(flight259Pending){
                if(Time.frameCount==flight259Release){flight259Elapsed=dt;return;}
                double start=Time.realtimeSinceStartupAsDouble;
                long floor=Load13.Begin();
                bool done=town.Flight259Step();
                Load13.End(Load13.FlightFloor,floor);
                Flight301Charge(start);
                if(!done){flight259Elapsed+=dt;return;}
                flight259Pending=false;
                dt+=flight259Elapsed;
                flight259Elapsed=0;
            }
            if(!Switch30Near&&Switch30Clock>=1&&!Switch30Skipped&&Switch30Any())Switch30Skipped=true;
            float rate=Switch30Skipped?Mathf.Max(1,(Switch30End-1.45f)/.68f):1;
            float t=Switch30Clock+dt*(Switch30Clock<Switch30End-.5f?rate:1);
            // A hiding place at the landing otherwise loads its meshes during the traffic reset.
            if(Flying44&&(!flight259Scanned&&Switch30Clock>=.38f&&t<Switch30Up||Props32AsyncPending)){
                double start=Time.realtimeSinceStartupAsDouble;
#if AMHERST_TESTS
                long part325=Load13.Begin();
#endif
                if(!flight259Scanned&&Switch30Clock>=.38f&&t<Switch30Up){
                    flight259Scanned=true;
                    foreach(var site in arms29Sites){
                        if((site.point-Switch30Stream).sqrMagnitude>250*250)continue;
                        string support=Flight259Support(site.id);
                        if(support==null)continue;
                        Props32BeginAsync(support);
                        break;
                    }
                }
                if(Props32AsyncPending)Props32PollAsync();
#if AMHERST_TESTS
                Load13.End(Load13.Props325,part325);
#endif
                Flight301Charge(start);
            }
            if(Switch30Landing31&&Flight301Solo&&trafficLive&&flight312Stage<Flight312Done&&Switch30Clock>=.65f&&
                (t<Switch30Up||Switch30Wait<4&&!town.Switch30Ground(Switch30Stream))&&!Flight259Cut){
                double start=Time.realtimeSinceStartupAsDouble;
#if AMHERST_TESTS
                long part312=Load13.Begin();
#endif
                Flight312Survey(Switch30Stream);
#if AMHERST_TESTS
                Load13.End(Load13.Survey312,part312);
#endif
                Flight301Charge(start);
            }
            // Have the existing solid worker gather the parked car's neighbors before the cut.
            if(Switch30Landing31&&Flight301Solo&&solid8!=null&&t<Switch30Up&&!Flight259Cut){
                double start=Time.realtimeSinceStartupAsDouble;
#if AMHERST_TESTS
                long warm=Load13.Begin();
#endif
                Solid8Ensure(Switch30Lives[Switch30Target].car,62,1);
#if AMHERST_TESTS
                Load13.End(Load13.Flight301Solid,warm);
#endif
                Flight301Charge(start);
            }
            if(!Switch30Near&&traveler!=Switch30Target&&t>=Switch30Up){
                if(!town.Switch30Ground(Switch30Stream)&&Switch30Wait<4){
                    Switch30Wait=Mathf.Min(4,Switch30Wait+dt);t=Switch30Up;
                }else Switch30Arrive();
            }
            Switch30Clock=Mathf.Min(t,Switch30End);
        }
        void FlightPose72(float step,Vector3 focus,float yaw,Vector3 end,Quaternion facing,float fov,
            out Vector3 eye,out Quaternion look,out float view){
            float blend=Switch30Ease(0,.54f,step);
            float h=Switch30Altitude(step);
            var overhead=Quaternion.Euler(Mathf.Lerp(89,83,Switch30Ease(12,90,h)),yaw,0);
            eye=Vector3.Lerp(end,focus-overhead*Vector3.forward*h,blend);
            look=Quaternion.Slerp(facing,overhead,blend);
            view=Mathf.Lerp(fov,60,blend);
        }
        void Switch30Camera(){
            if(!Switch30Flying)return;
            float t=Switch30Clock;
            if(t>=Switch30End){
                town.StopWoods41();
                Switch30Flying=false;Switch30Wind=0;ReleaseCamera();
                if(!Switch30Near)Switch30Resume(false);
                return;
            }
            // Pose has just produced this frame's actual shoulder (also while walking during a glide).
            Vector3 end=lens.transform.position,eye;
            Quaternion facing=lens.transform.rotation,look;
            float fov=lens.fieldOfView;
            if(Switch30Near){
                float u=Switch30Ease(0,.7f,t);
                eye=Vector3.Lerp(Switch30Eye,end,u);
                look=Quaternion.Slerp(Switch30Facing,facing,u);
                fov=Mathf.Lerp(Switch30Fov,fov,u);
            }else{
                float cross=Switch30Ease(Switch30Up,Switch30Up+Switch30Cross,t);
                bool rising=t<=Switch30Up;
                float left=Switch30End-t;
                float step=Mathf.Min(t,left*Switch30Up/Switch30DownTime);
                float h=Switch30Altitude(step);
                var to=traveler==Switch30Target?walker.position+Vector3.up*1.35f:Switch30From;
                var focus=Vector3.Lerp(Switch30From,to,cross);
                float yaw=Switch30Facing.eulerAngles.y+22*Switch30Ease(0,Switch30End,t);
                FlightPose72(step,focus,yaw,rising?Switch30Eye:end,rising?Switch30Facing:facing,
                    rising?Switch30Fov:fov,out eye,out look,out fov);
                town.Overhead41(h);
                Switch30Wind=Switch30Ease(8,225,h);
            }
            var map=new Vector2(eye.x,-eye.z);
            if(Switch30Near){
                // The shoulders can see each other while the offset eyes straddle a corner.
                var pivot=Vector2.Lerp(new Vector2(Switch30From.x,-Switch30From.z),player,Switch30Ease(0,.7f,t));
                Vector2 delta=map-pivot;
                float length=delta.magnitude;
                if(length>.05f){
                    float free=town.CameraRange(pivot,delta/length,length,true);
                    map=pivot+delta*(Mathf.Clamp(free,0,length)/length);
                    eye.x=map.x;eye.z=-map.y;
                }
            }
            eye.y=Mathf.Max(eye.y,data.Height(map)+.45f);
            // Keep a low glide outside corners even if the shoulder is offset from the sight line.
            if(eye.y<data.Height(map)+25&&town.InBuilding(map)){
                var safe=Switch30Near?Vector3.Lerp(Switch30From,walker.position+Vector3.up*1.5f,Switch30Ease(0,.7f,t)):
                    t<Switch30Up?Switch30From:walker.position+Vector3.up*1.5f;
                eye.x=safe.x;eye.z=safe.z;eye.y=Mathf.Max(safe.y,eye.y);
            }
            Eye44=new Vector2(eye.x,-eye.z);
            HoldCamera(eye,eye+look*Vector3.forward*10,fov);
        }
    }
}
