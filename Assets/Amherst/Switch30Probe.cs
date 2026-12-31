#if AMHERST_TESTS
using System.Collections;
using System.IO;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine.Rendering;
using Clock168=System.Diagnostics.Stopwatch;
using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections.Generic;
using Object=UnityEngine.Object;
using static Amherst.WorldData;

namespace Amherst {
    sealed partial class Hitch36 {
        internal void Flight229Reset(){
            if(!drive)Reset();
            else if(!hitch130Measure)Load13.Clear();
        }
        internal void Flight229Times(out double update,out double late,out Neighborhood.Zoom138Part other){
            update=late=0;other=default;
            for(int i=0;i<stepNames.Count;i++){
                string label=stepNames[i];
                if(label=="scripts"||label=="Update.ScriptRunBehaviourUpdate")update+=stepMs[i];
                else if(label=="lateScripts"||label=="PreLateUpdate.ScriptRunBehaviourLateUpdate")late+=stepMs[i];
                // End-of-frame runs inside this step, so its completed sample belongs to the previous frame.
                else if(label!="render"&&label!="PostLateUpdate.FinishFrameRendering")other.Consider(label,stepMs[i]);
            }
        }
        internal void Flight197Phase(ref Neighborhood.Zoom138Part step){
            if(!drive){
                Flight229Times(out _,out _,out var other);
                step.Consider(other.name,other.ms);
                return;
            }
            for(int i=0;i<stepNames.Count;i++){
                string label=stepNames[i];
                if(label!="scripts"&&label!="lateScripts")step.Consider(label,stepMs[i]);
            }
        }
    }
    public sealed partial class Neighborhood {
        internal struct Zoom138Part {
            internal string name;
            internal double ms;
            internal Vector2Int cell;
            internal void Consider(string part,double elapsed,Vector2Int key=default){
                if(elapsed<=ms)return;
                name=part;ms=elapsed;cell=key;
            }
        }
        double water140Began;
        internal double Water140Ms {get;private set;}
        internal Zoom138Part Water140Part {get;private set;}
        internal Zoom138Part Water140Worker {get;private set;}
        internal bool Water140Live=>waterRunning;
        // The contact cases read the same clock as the flights.
        internal double Water143Ms=>Water140Ms;
        internal double Water143PartMs=>Water140Part.ms;
        internal double Water143WorkerMs=>Water140Worker.ms;
        internal string Water143Part=>Water140Part.name;
        internal bool Water143Cold=>!waterRunning&&!water140Pending&&!water140Preparing;
        internal bool Water143Current=>waterFrame==Time.frameCount;
        partial void Water140Begin(){
            water140Began=zoom138Start=Time.realtimeSinceStartupAsDouble;
            Water140Part=Water140Worker=default;
        }
        partial void Water140Mark(string part){
            var peak=Water140Part;
            double start=zoom138Start;
            Zoom138Mark(part);
            peak.Consider(part,(zoom138Start-start)*1000);
            Water140Part=peak;
        }
        partial void Water140End(){
            Water140Mark("water-end");
            Water140Ms=(zoom138Start-water140Began)*1000;
        }
        partial void Water140Clock(ref double stamp,ref double elapsed){
            double now=System.Diagnostics.Stopwatch.GetTimestamp()*(1000.0/System.Diagnostics.Stopwatch.Frequency);
            elapsed=now-stamp;stamp=now;
        }
        partial void Water140Record(double raster,double refine,double solve,double waves){
            Zoom138Part peak=default;
            peak.Consider("raster",raster);peak.Consider("refine",refine);
            peak.Consider("solver",solve);peak.Consider("waves",waves);
            Water140Worker=peak;
        }
        Zoom138Part zoom138Draw,zoom138Attach;
        double zoom138Start;
        partial void Zoom138Begin(bool reset){
            if(reset)zoom138Draw=default;
            zoom138Start=Time.realtimeSinceStartupAsDouble;
        }
        partial void Zoom138Mark(string part){
            double now=Time.realtimeSinceStartupAsDouble;
            zoom138Draw.Consider(part,(now-zoom138Start)*1000);
            zoom138Start=now;
        }
        int zoom138Frame=-1;
        static readonly string[] Zoom138Steps={
            "ground","roads","pavement","fronts","landmark","things","trees","trim-signals",
            "posts","wayside","roots","yard","lots-crossing","river-atlas","footprints","finish"
        };
        void Zoom138Step(Vector2Int cell,int phase,double start){
            if(zoom138Frame!=Time.frameCount){zoom138Frame=Time.frameCount;zoom138Attach=default;}
            zoom138Attach.Consider(Zoom138Steps[phase],(Time.realtimeSinceStartupAsDouble-start)*1000,cell);
        }
        internal Zoom138Part Zoom138Attach=>zoom138Frame==Time.frameCount?zoom138Attach:default;
        internal Zoom138Part Zoom138Draw(){
            var peak=zoom138Draw;
            for(int i=Load13.DrawPlants;i<=Load13.DrawBatches;i++){
                // Compare each group only once, using its separate calls when available.
                if(i is Load13.DrawPlants or Load13.DrawHomes or Load13.DrawFleet or Load13.DrawShadows
                    or Load13.DrawHomeLight or Load13.DrawBatches)continue;
                peak.Consider(Load13.Names[i],Load13.Ms[i]);
            }
            return peak;
        }
        internal bool Water143Live(Vector2 p){
            if(!waterRunning||(p-waterCentre).sqrMagnitude>64)return false;
            // A dry raster can publish a running field with only the original sheets.
            foreach(var s in waterSheets)
                if(s.live&&Water140Near(s,p,Swim21PondLevel(false))&&s.filter.sharedMesh!=s.original)return true;
            return false;
        }
        readonly List<Vector3> water143Vertices=new();
        readonly List<int> water143Indices=new();
        // Read the displayed triangles once. The worker may already be refining the next grid.
        internal float Water143Shown(Vector2 p,out bool fine){
            float top=float.NegativeInfinity;
            fine=false;
            foreach(var s in waterSheets){
                var box=s.bounds;
                if(Mathf.Abs(p.x-box.center.x)>box.extents.x||Mathf.Abs(p.y+box.center.z)>box.extents.z||
                    !s.filter||!s.filter.gameObject.activeInHierarchy)continue;
                var mesh=s.filter.sharedMesh;
                if(!mesh)continue;
                mesh.GetVertices(water143Vertices);
                mesh.GetTriangles(water143Indices,0);
                for(int i=0;i<water143Indices.Count;i+=3){
                    var a=water143Vertices[water143Indices[i]];
                    var b=water143Vertices[water143Indices[i+1]]-a;
                    var c=water143Vertices[water143Indices[i+2]]-a;
                    float x=p.x-a.x,z=-p.y-a.z,det=b.x*c.z-c.x*b.z;
                    if(det==0)continue;
                    float u=(x*c.z-z*c.x)/det,v=(z*b.x-x*b.z)/det;
                    if(u<-.0001f||v<-.0001f||u+v>1.0001f)continue;
                    float y=a.y+u*b.y+v*c.y;
                    if(y<=top)continue;
                    top=y;fine=s.live&&mesh!=s.original;
                }
            }
            return top;
        }
        // Freeze the denominator before the ring moves. A retired block must still count.
        readonly List<(Bounds box,Vector2Int key,MeshRenderer view,int home,bool fabric,bool cherry,bool flight233Entrance,string flight233Name)> roofs44=new();
        readonly List<(int roof,int picture,string reason)> misses49=new();
        readonly List<string> before49=new();
        readonly List<MeshFilter> meshes44=new();
        readonly Plane[] planes44=new Plane[6];
        // Several wall footprints share one authored house. Its renderer lives outside the tile.
        MeshRenderer CherryRoof49(Vector2Int key,Footprint f){
            if(key!=EastOwner&&key!=new Vector2Int(5,-8))return null;
            static bool Covers(MeshRenderer r,Vector2 p){
                if(!r)return false;
                var bounds=r.bounds;
                return bounds.Contains(new Vector3(p.x,bounds.center.y,-p.y));
            }
            if(key==EastOwner){
                var east=eastShell.GetComponent<MeshRenderer>();
                if(Covers(east,f.center))return east;
                foreach(Transform child in porchHome.transform){
                    if(child==porchNear.transform)continue;
                    var porch=child.GetComponent<MeshRenderer>();
                    if(Covers(porch,f.center))return porch;
                }
            }
            foreach(var lot in bendHouses.Values){
                if(lot.owner!=key)continue;
                var house=lot.house.GetComponent<MeshRenderer>();
                if(Covers(house,f.center))return house;
            }
            return null;
        }
        internal void RecordRoofs44(){
            roofs44.Clear();before49.Clear();misses49.Clear();
            foreach(var pair in active){
                var block=pair.Value;
                block.root.GetComponentsInChildren(true,meshes44);
                streetHomes.TryGetValue(pair.Key,out var homes);
                foreach(var f in block.tile.houses){
                    if(f.low||f.rally||f.tall>0||f.half.x<=1||f.half.y<=1)continue;
                    var box=new Bounds(Data.World(f.center),Vector3.zero);
                    if(f.poly!=null&&f.poly.Length>=3){
                        foreach(var p in f.poly)box.Encapsulate(Data.World(p));
                    }else{
                        var u=new Vector2(f.cos,f.sin)*f.half.x;
                        var v=new Vector2(-f.sin,f.cos)*f.half.y;
                        box.Encapsulate(Data.World(f.center+u+v));box.Encapsulate(Data.World(f.center+u-v));
                        box.Encapsulate(Data.World(f.center-u+v));box.Encapsulate(Data.World(f.center-u-v));
                    }
                    // Include the wall base above sloping ground.
                    box.Expand(new Vector3(0,2,0));
                    bool record=false;
                    var owner=pair.Key;
                    var center229=new Vector2(box.center.x,-box.center.z);
                    if(fabric!=null&&fabric.touch.TryGetValue(pair.Key,out var ids))foreach(int id in ids){
                        var b=fabric.buildings[id];
                        if(b.left)continue;
                        // Map revisions can move the roof across a cell edge while retaining the wall footprint.
                        if(f.poly!=null&&b.ring==f.poly||b.solids!=null&&Array.IndexOf(b.solids,f)>=0||
                            b.Holds(center229,0)&&b.Holds(f.center,0)){
                            record=true;owner=b.cell;break;
                        }
                    }
                    MeshRenderer view=record?null:CherryRoof49(pair.Key,f);
                    bool cherry49=view!=null;
                    bool entrance=false;
                    int home=-1;
                    if(!record&&!view&&homes!=null&&f.poly!=null)for(int i=0;i<homes.sites.Count;i++){
                        var m=homes.sites[i].matrix;
                        var center=homes.sites[i].center;
                        if(!f.Contains(new Vector2(m.m03,-m.m23),.5f,true)&&
                            !f.Contains(new Vector2(center.x,-center.z),.5f,true))continue;
                        home=i;break;
                    }
                    if(!record&&!view&&home<0)foreach(var filter in meshes44){
                        var mesh=filter.sharedMesh;
                        if(!mesh)continue;
                        var p=filter.transform.position;
                        if(mesh==block.details||PublicHall.Flight233Landmark(filter,block.details)){
                            view=filter.GetComponent<MeshRenderer>();
                            entrance=mesh!=block.details;
                        }
                        else if(f.poly!=null&&(mesh==models[38]||mesh==models[39]||mesh==models[40]||mesh==models[41]||mesh==models[42]||mesh==models[43])&&
                            (f.Contains(new Vector2(p.x,-p.z),.5f,true)||
                             f.Contains(Flight229Center(filter),.5f,true))){
                            view=filter.GetComponent<MeshRenderer>();entrance=false;break;
                        }
                    }
                    // Keep the name even if the source block retires before reporting.
                    string flight233Name=view?view.name:record?"Fabric":home>=0?"House":"Footprint";
                    roofs44.Add((box,owner,view,home,record,cherry49,entrance,flight233Name));
                    before49.Add(Missing49(roofs44.Count-1));
                }
            }
            meshes44.Clear();
            if(misses49.Capacity<3*roofs44.Count)misses49.Capacity=3*roofs44.Count;
        }
        static Vector2 Flight229Center(MeshFilter filter){
            var p=filter.transform.TransformPoint(filter.sharedMesh.bounds.center);
            return new Vector2(p.x,-p.z);
        }
        static bool Standing44(MeshRenderer view)=>view&&view.enabled&&!view.forceRenderingOff&&view.gameObject.activeInHierarchy&&
            view.GetComponent<MeshFilter>().sharedMesh;
        static bool Standing44(GameObject go)=>go&&Standing44(go.GetComponent<MeshRenderer>());
        string Missing49(int index){
            var roof=roofs44[index];
            if(roof.fabric){
                if(!fabricLive.TryGetValue(roof.key,out var live))return "Fabric not requested";
                if(Standing44(live.near)||Standing44(live.far))return null;
                return live.nearMesh||live.farMesh?"Fabric hidden":"Fabric pending";
            }
            if(roof.home>=0){
                var near=streetHomes[roof.key].near;
                if(near!=null&&Standing44(near[roof.home]))return null;
                if(!farCells18.TryGetValue(roof.key,out var far))return "home without shell cell";
                var shell=far.homes?.View44(roof.home);
                return Standing44(shell)?null:shell?"home shell hidden":"home shell not built";
            }
            if(!active.ContainsKey(roof.key))return "block retired";
            if(!roof.view)return "no matching landmark or kit";
            if(!roof.view.enabled)return "renderer disabled";
            if(roof.view.forceRenderingOff)return "forceRenderingOff";
            if(!roof.view.gameObject.activeInHierarchy)return "inactive hierarchy";
            if(!roof.view.TryGetComponent(out MeshFilter filter)||!filter.sharedMesh)return "missing mesh";
            return roof.view.bounds.Intersects(roof.box)?null:"block bounds miss";
        }
        internal void CountRoofs44(Camera camera,ref int seen,ref int standing,int picture){
            GeometryUtility.CalculateFrustumPlanes(camera,planes44);
            for(int i=0;i<roofs44.Count;i++){
                if(!GeometryUtility.TestPlanesAABB(planes44,roofs44[i].box))continue;
                seen++;
                var why=Missing49(i);
                if(why==null)standing++;
                if(why!=null||before49[i]!=null||roofs44[i].cherry||roofs44[i].flight233Entrance)misses49.Add((i,picture,why));
            }
        }
        internal void ReportRoofs49(string flight){
            foreach(var m in misses49){
                var r=roofs44[m.roof];
                string layer=r.cherry?"Cherry":r.fabric?"Fabric":r.home>=0?"street home":"landmark or kit";
                string source=r.flight233Entrance?"entrance mesh replaced original":r.home>=0?$"site {r.home}":"original";
                Debug.Log($"AMHERST roof49 {flight} picture={m.picture} roof={m.roof} name='{r.flight233Name}' layer={layer} "+
                    $"block={r.key} center={r.box.center} source='{source}' before={before49[m.roof]??"standing"} now={m.reason??"standing"}");
            }
        }
        int drawFrame41=-1,submitted41;
        internal Material Ground41=>ground41;
        internal int Workers41=>System.Threading.Volatile.Read(ref workers41);
        internal int Objects41=>(woods41==null?0:1)+(ground41?1:0)+(ridgeTint41==null?0:1)+(upload41.IsCreated?1:0)+
            (fill41==null?0:1)+Workers41;
        internal long Bytes41=>(upload41.IsCreated?upload41.Length*64L:0)+(woods41?.pages?.LongLength??0)*40+
            (woods41?.trees??0)*68L;
        internal int Drawn41=>drawFrame41==Time.frameCount?submitted41:0;
        // Check map candidates independently of submission, including the frame
        // when the camera first reaches a stand between the two live rings.
        internal bool Expected41(Vector2 map){
            if(!active.ContainsKey(Cell(map))&&Woods30Cover(map)>=.5f)return true;
            var route=woods41;
            if(route==null)return false;
            for(int i=0,n=route.ready;i<n;i++){
                ref readonly var page=ref route.pages[i];
                if(page.trees==null||active.ContainsKey(page.key)||!GeometryUtility.TestPlanesAABB(planes,page.bounds))continue;
                foreach(var tree in page.trees){
                    var m=tree.pose;
                    if(!stand18.ContainsKey(new Vector2(m.m03,m.m23))&&
                       GeometryUtility.TestPlanesAABB(planes,new Bounds(new Vector3(m.m03,m.m13+8,m.m23),Vector3.one)))return true;
                }
            }
            return false;
        }
    }
    public sealed partial class Homecoming {
        IEnumerator CheckReleased41(string label,Material material){
            double until=Time.realtimeSinceStartupAsDouble+1;
            while((material||town.Workers41!=0)&&Time.realtimeSinceStartupAsDouble<until)yield return null;
            int left=town.Objects41+(material?1:0);
            Switch30Check(left==0&&town.Bytes41==0&&town.Drawn41==0,
                $"{label} woods left objects={left} bytes={town.Bytes41} drawn={town.Drawn41}");
        }
        float Switch30Deadline;
        readonly WaitForEndOfFrame Switch30Frame=new WaitForEndOfFrame();
        int Switch30Passed,Switch30Failed;
        void Switch30Check(bool pass,string caption){
            Require(Time.realtimeSinceStartup<Switch30Deadline,"switch30 timeout");
            if(pass)Switch30Passed++;else Switch30Failed++;
            Debug.Log((pass?"PROBE PASS switch30 ":"PROBE FAIL switch30 ")+caption);
        }
        // Run the probe so that its last line is always the count, after a fault too.
        IEnumerator Switch30Run(){
            var stack=new Stack<IEnumerator>();
            stack.Push(Switch30Probe());
            long flight237Resume=0;
            while(stack.Count>0){
                bool more=false;object now=null;
                try{
                    more=stack.Peek().MoveNext();
                    if(more)now=stack.Peek().Current;
                }catch(Exception e){
                    Switch30Failed++;
                    Debug.LogException(e);
                    foreach(var part in stack)(part as IDisposable)?.Dispose();
                    ReleaseCamera();
                    break;
                }
                if(!more){stack.Pop();continue;}
                if(now is IEnumerator child){stack.Push(child);continue;}
                Load13.End(Load13.Flight237Resume,flight237Resume);
                yield return now;
                // Only null resumes in Update. Keep end-of-frame pictures out of this sample.
                flight237Resume=now==null?Load13.Begin():0;
                flight168?.Poll();
                Load13.Next(Load13.Flight237Poll,ref flight237Resume);
            }
            Debug.Log($"PROBE switch30 done, pass {Switch30Passed}, fail {Switch30Failed}");
            Application.Quit(Switch30Failed==0?0:3);
        }
        readonly List<UIDocument> switch31CheckPages=new List<UIDocument>();
        bool Switch30HudGone{
            get{
                if(!Hud.Hidden)return false;
                GetComponentsInChildren(switch31CheckPages);
                foreach(var page in switch31CheckPages){
                    var root=page.rootVisualElement;
                    if(page!=switch30Hud&&root!=null&&root.resolvedStyle.display!=DisplayStyle.None&&(root.style.opacity.keyword!=StyleKeyword.Undefined||root.style.opacity.value>0))return false;
                }
                return true;
            }
        }
        // How many of the picture's centre and four corners look down on nothing.
        int Switch30Holes(){
            int holes=0;
            for(int i=0;i<5;i++){
                var ray=lens.ViewportPointToRay(new Vector3(i==0?.5f:(i&1)==1?.02f:.98f,i==0?.5f:i<3?.02f:.98f));
                if(ray.direction.y>-.05f)continue;      // sky
                float t=0;var p=Vector2.zero;
                for(int k=0;k<4;k++){
                    p=new Vector2(ray.origin.x+ray.direction.x*t,-(ray.origin.z+ray.direction.z*t));
                    t=(data.Height(p)-ray.origin.y)/ray.direction.y;
                }
                if(t<3000&&!town.Switch30Under(p))holes++;
            }
            return holes;
        }
        void Switch30ReasonsProbe(){
            void Check(Switch30Conditions facts,Switch30Block expected){
                var reason=facts.Reason();
                Switch30Check(reason==expected&&Switch30Gate(Switch30Previous,reason)==expected&&
                    (expected==Switch30Block.Free||!string.IsNullOrEmpty(Switch30Reasons[(int)reason])),"gate "+expected);
            }
            Check(new(){mission=true},Switch30Block.Mission);
            Check(new(){mission=true,allowed=true},Switch30Block.Free);
            Check(new(){race=true},Switch30Block.Race);
            Check(new(){wanted=true},Switch30Block.Wanted);
            Check(new(){chased=true},Switch30Block.Chased);
            Check(new(){fight=true},Switch30Block.Fight);
            Check(new(){holdup=true},Switch30Block.Holdup);
            Check(new(){falling=true},Switch30Block.Falling);
            Check(new(){swimming=true},Switch30Block.Swimming);
            Check(new(){limp=true},Switch30Block.Limp);
            Check(new(){passenger=true},Switch30Block.Passenger);
            Check(new(){room=true},Switch30Block.Room);
            Check(new(){car=-1},Switch30Block.Car);
            Check(new(){motorcycle=1},Switch30Block.Motorcycle);
            Check(new(){bicycle=1},Switch30Block.Bicycle);
            Check(new(){boat=-1},Switch30Block.Boat);
            Check(new(){carry=true},Switch30Block.Carry);
            Check(new(){menu=true},Switch30Block.Menu);
            Check(new(){boarding=true},Switch30Block.Boarding);
            Check(default,Switch30Block.Free);
            bool locked=candidoLocked;candidoLocked=true;
            Switch30Check(Switch30Gate(3,0)==Switch30Block.Locked&&Switch30Gate(traveler,0)==Switch30Block.Current,"locked and current");
            candidoLocked=locked;
            var other=Switch30Lives[Switch30Previous];other.away=Valley.Time+45;
            Switch30Check(Switch30Gate(Switch30Previous,0)==Switch30Block.Hurt,"injured");
            other.away=0;
        }
        IEnumerator Switch30Probe(){
            Switch30Deadline=Time.realtimeSinceStartup+330;
            Directory.CreateDirectory(TestFolder);
            testThrottle=false;page=0;
            if(Valley.Has("-water143")){yield return Water143Pond();yield break;}
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            for(int i=0;i<10||town.Queued>0&&Time.realtimeSinceStartup<Switch30Deadline;i++)yield return null;
            while(Switch30Locked&&Time.realtimeSinceStartup<Switch30Deadline)yield return null;
            // Discover markers after the pipeline has rendered the town.
            using var capture=new Flight168Capture();
            flight168=capture;
            Switch30ReasonsProbe();
            if(walking)Place(parked,parkedHeading);
            p1Gas.Sample(1,false);p1Turn.Sample(1,false);throttle=1;
            Switch30Show(true);
            yield return null;
            Switch30Check(Switch30Open&&p1Gas.Take()==0&&p1Turn.Take()==0&&throttle==0&&p1Hand.Take()==0,
                "selector discards queued throttle and steering and coasts");
            var brakeKey=Actions.Legacy(Cmd.ReverseDrop);
            castHeld.Add(brakeKey);
            yield return null;
            Switch30Check(p1MenuBrake>0&&p1Gas.Take()==0,"selector keeps service brake without reverse");
            castHeld.Remove(brakeKey);
            Switch30Finish(-1);
            yield return null;
            Switch30Check(Switch30Glide(29.99f,true)&&!Switch30Glide(30,true)&&!Switch30Glide(12,false),"30 m sight boundary");
            Switch30Check(Switch30Up+Switch30Travel(0)+Switch30DownTime==4&&
                Switch30Up+Switch30Travel(12000)+Switch30DownTime==6&&Switch30Travel(12000)==2.5f,"flight bounds");
            Switch30Check(Switch30Altitude(.51f)==25&&Switch30Altitude(1.04f)==90&&Switch30Altitude(1.65f)==flightPeak41,"three lift stops");
            if(!walking)ToggleCar();
            yield return null;
            Switch30Check(walking&&Switch30Busy()==0,"free on foot "+Switch30Busy());
            float health=street13Health,calm=street13Calm,flash=street13Flash;
            Switch30Show(true);
            Street13Hurt(1);
            Switch30Check(Switch30Open&&street13Health==health,"selector blocks damage");
            switch30SafeUntil-=10;
            Street13Hurt(1);
            Switch30Check(street13Health<health,"selector safety expires after ten seconds");
            street13Health=health;street13Calm=calm;street13Flash=flash;
            Switch30Finish(-1);
            var since=street13SinceSwing;
            street13SinceSwing=0;Switch30Show(true);
            street13SinceSwing=since;
            Switch30Check(!Switch30Protected,"opening mid-fight cannot grant safety");
            Switch30Finish(-1);
            bool searching=street13Searching;
            street13Searching=true;Switch30Show(true);street13Searching=searching;
            Switch30Check(!Switch30Protected,"opening in pursuit cannot grant safety");
            Switch30Finish(-1);
            yield return null;
            int start=traveler;
            int near=(start+1)%3;
            Switch30Previous=near;
            var s=Switch30Lives[near]=Switch30Home(near);
            s.first=false;
            for(int i=0;i<48;i++){
                s.map=player+Direction(i*2.4f)*(3+i*.15f);
                if(!town.Blocked(s.map,.35f)&&Guns27Sight(data.spans.Position(player,floor,1.35f),Guns27Chest(s.map,1)))break;
            }
            var key=Actions.Legacy(Cmd.Traveler);
            page=Coop16PageId;
            castHeld.Add(key);castTaps.Add(key);Switch30Input();
            Switch30Check(!Switch30Pressed&&!Switch30Open,"name page ignores the traveler action");
            page=0;Switch30Input();
            Switch30Check(Switch30Pressed,"gameplay starts a hold");
            Switch30Down-=Switch30Hold;
            page=Coop16PageId;Switch30Input();
            Switch30Check(!Switch30Pressed&&!Switch30Open&&traveler==start,"name page cancels a pending hold");
            page=0;castHeld.Remove(key);castTaps.Remove(key);
            yield return null;
            castTaps.Add(key);
            yield return null;castTaps.Remove(key);
            Switch30Check(traveler==near&&Switch30Near&&!Switch30Locked&&Switch30Previous==start,"tap, immediate control, near "+Switch30Clock);
            Load13.Clear();Load13.On=true;
            flight168.Begin();
            try{yield return Switch30Measure("glide",true);}
            finally{Load13.On=false;}
            var pics=new RenderTexture[21];
            int w=auditTarget?auditTarget.width:Screen.width,h=auditTarget?auditTarget.height:Screen.height;
            Switch30Capture=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32);
            Switch30Capture.Create();
            int width=Mathf.Min(w,960);
            for(int i=0;i<pics.Length;i++){
                pics[i]=new RenderTexture(width,Mathf.Max(1,h*width/w),0,RenderTextureFormat.ARGB32);
                pics[i].Create();
            }
            try{
                for(int n=0;n<2;n++){
                    int id=(traveler+1)%3;
                    var life=Switch30Lives[id]=Switch30Home(id);
                    if((life.map-player).sqrMagnitude<500*500){
                        var site=Switch30Home(1);
                        life.map=site.map;life.car=site.car;life.bearing=site.bearing;
                    }
                    float began=Time.unscaledTime;
                    castHeld.Add(key);castTaps.Add(key);yield return null;castTaps.Remove(key);
                    while(!Switch30Open&&Time.unscaledTime-began<2)yield return null;
                    Switch30Check(Switch30Open&&Time.unscaledTime-began>=Switch30Hold,"strip open at "+(Time.unscaledTime-began));
                    int initial=Switch30Pick;
                    yield return CastKey(Actions.Legacy(Cmd.Next));
                    Switch30Check(Switch30Pick==(initial+1)%travelers.Length,"arrow moves selection");
                    yield return CastKey(Actions.Legacy(Cmd.Answer1+id));
                    Switch30Check(Switch30Pick==id,"number selects "+Switch30Name(id));
                    var told=new HashSet<string>();bool twice=false;
                    for(int i=0;i<travelers.Length;i++)if(i!=traveler)twice|=!told.Add(Switch30Doing(i));
                    Switch30Check(!twice,"no two characters do the same: "+string.Join(", ",told));
                    yield return Switch30Frame;SaveView("switch30-strip-"+n+".png");
                    yield return null;
                    town.RecordRoofs44();
                    bool phases=Valley.Has("-flightPhases");
                    bool marks=Valley.Has("-hitchMarks");
                    using var hitch=new Hitch36(phases||marks,phases);
                    var measure=Switch30Measure("flight"+n,false,pics,hitch);
                    // One full frame before release, through the end of the landing frame.
                    yield return Switch30Frame;
                    hitch.Begin("flight"+n,player,0);
                    Load13.On=true;
                    flight168.Begin();
                    switch31Release=Time.realtimeSinceStartupAsDouble;
                    switch31Bytes=GC.GetAllocatedBytesForCurrentThread();
                    castHeld.Remove(key);yield return null;
                    bool chosen=Switch30Flying&&!Switch30Near&&Switch30Target==id;
                    var busy=Switch30Busy();
                    yield return measure;
                    Switch30Check(chosen,"release to choose "+busy);
                    Switch30Check(traveler==id&&walking&&!Switch30Mask&&!shotCamera,"control returned");
                }
            }finally{
                Load13.On=false;
                foreach(var p in pics){p.Release();Destroy(p);}
                Switch30Capture.Release();Destroy(Switch30Capture);
            }
            // The same path with an early button. It cannot win during the first second.
            int previous=Switch30Previous;
            yield return CastKey(key);
            yield return CastKey(Actions.Legacy(Cmd.JumpBrake));
            Switch30Check(Switch30Flying&&!Switch30Skipped,"first second protected");
            if(gfx15.preset!=0){
                var material=town.Ground41;
                Switch30Check(material&&town.Bytes41>0,"woods allocated before interruption");
                int oldPage=page;
                try{page=2;yield return null;}finally{page=oldPage;}
                yield return CheckReleased41("menu interruption",material);
            }
            while(Switch30Flying&&Switch30Clock<1.05f&&Time.realtimeSinceStartup<Switch30Deadline)yield return null;
            yield return CastKey(Actions.Legacy(Cmd.JumpBrake));
            while(Switch30Transition&&Time.realtimeSinceStartup<Switch30Deadline)yield return null;
            Switch30Check(Switch30Skipped&&traveler==previous&&!Switch30Transition,"button shortens flight");
            yield return Switch30ScenesProbe();
            Save();
            U4Save.Finish();var copy=new ProgressFile(U4Folder,U4Migrate,U4Validate,Debug.LogError);
            var saved=JsonUtility.FromJson<Progress>(copy.Get(SaveKey));
            var old=Switch30Lives;
            var expected=player;
            player+=Vector2.one*2;
            Switch30Load(saved);
            Switch30Check((player-expected).sqrMagnitude<.01f&&Switch30Previous==saved.previous,"restore active position and history");
            for(int i=0;i<old.Length;i++){
                var item=Switch30Lives[i];
                Switch30Check(item!=old[i]&&JsonUtility.ToJson(item)==JsonUtility.ToJson(old[i]),"disk round trip "+Switch30Name(i));
            }
            int prior=Switch30Lives[traveler].last;
            Switch30Resume(true);yield return null;
            Switch30Check(Switch30ResumeLeft>0&&Switch30Lives[traveler].scene!=prior,"resume after load, different scene");
            castHeld.Add(Actions.Legacy(Cmd.Forward));yield return null;castHeld.Clear();
            Switch30Check(!Switch30Locked&&Switch30Weight>0,"early input blends back");
            yield return Water140Drive();
            Events16OnFoot();
            yield return Water143Pond();
            Debug.Log("AMHERST switch30 seconds "+(330+Time.realtimeSinceStartup-Switch30Deadline));
        }
        struct Water140Peak {
            double total;
            Neighborhood.Zoom138Part part,worker;
            Vector3 eye;
            int live,frames;
            internal void Sample(Neighborhood town,Vector3 position){
                frames++;
                if(town.Water140Live)live++;
                if(town.Water140Ms>total){total=town.Water140Ms;eye=position;}
                if(town.Water140Part.ms>part.ms)part=town.Water140Part;
                if(town.Water140Worker.ms>worker.ms)worker=town.Water140Worker;
            }
            internal bool Report(string route){
                Debug.Log($"AMHERST water140 {route} frames={frames} live={live} worstMs={total:F3} eye={eye:F1} step={part.name} stepMs={part.ms:F3} worker={worker.name??"none"} workerMs={worker.ms:F3}");
                return frames>0&&total>0&&total<=2;
            }
        }
        IEnumerator Water140Drive(){
            var forward=Actions.Legacy(Cmd.Forward);
            var stop=Destination(1);
            Place(stop.position-Direction(stop.heading)*12,stop.heading);
            var from=player;
            Water140Peak peak=default;
            float end=Time.realtimeSinceStartup+2.5f;
            castHeld.Add(forward);
            try{
                do{
                    yield return Switch30Frame;
                    peak.Sample(town,lens.transform.position);
                    yield return null;
                }while(Time.realtimeSinceStartup<end);
            }finally{castHeld.Remove(forward);}
            bool cost=peak.Report("drive");
            float travel=Vector2.Distance(player,from);
            Switch30Check(cost&&travel>1,$"water140 drive travel={travel:F1} within 2 ms");
        }

        IEnumerator Water143Pond(){
            // The switch suite normally opts out of swimming.
            swim21Known=swim21Live=true;
            Navigate(-1);
            while(!ready||Switch30Locked){
                Require(Time.realtimeSinceStartup<Switch30Deadline,"water143 waiting for control");
                yield return null;
            }
            var pond=new Vector2(-260,-3040);
            yield return Swim21Visit(pond);
            float depth=Swim21Deepest(pond,240,out var deep,Neighborhood.Swim21PondLevel(false));
            Switch30Check(depth>=Swim21Float,"water143 deep landing");
            if(depth<Swim21Float)yield break;
            yield return Swim21Open("Puffer's Pond",Swim21Depth(pond)>=Swim21Float?pond:deep);
            Switch30Check(swim21Found,"water143 open beach");
            if(!swim21Found)yield break;
            yield return Swim21Visit(swim21Dry);
            var edge=swim21Dry;
            for(int i=0;i<100&&Swim21Depth(edge+swim21Way*.1f)<=0;i++)edge+=swim21Way*.1f;
            // Favor the swimmer's line, then fan out for a clear approach.
            var way=swim21Way;
            float best=0;
            for(int k=0;k<25;k++){
                var dir=Direction(Heading(swim21Way)+(k%2==0?1:-1)*((k+1)/2)*.09f);
                float clear=0;
                for(float d=.5f;d<=20;d+=.5f){
                    var p=edge-dir*d;
                    float margin=d<4?.35f:1.2f;
                    if(Swim21Depth(p)>0||Move10Blocked(p,margin)||Move10House(p,margin))break;
                    clear=d;
                }
                if(clear>best){best=clear;way=dir;}
                if(best>=20)break;
            }
            try{
                yield return Water143Route("open",deep,swim21Way,true,true);
                yield return Water143Route("beach",swim21Dry,swim21Way,true,false);
                yield return Water143Route("run",edge-way*20,way,false,false);
            }finally{castHeld.Clear();castTaps.Clear();ReleaseCamera();}
        }

        bool Water143Contact(out Vector2 point,out float level){
            point=player;level=0;
            if(!Move10Active||floor!=null)return false;
            if(Swim21Level(player,out level)&&m10Y<=level)return true;
            if(activePerson==null)return false;
            for(int i=0;i<2;i++){
                var leg=i==0?activePerson.left:activePerson.right;
                if(!leg.ankle||!leg.toe)continue;
                var shoe=Vector3.Lerp(leg.ankle.position,leg.toe.position,.55f);
                var p=new Vector2(shoe.x,-shoe.z);
                if(Mathf.Abs(shoe.y-m10Y)<.52f&&(p-player).sqrMagnitude<1&&Swim21Level(p,out level)&&shoe.y<=level&&data.spans.At(p)==null){
                    point=p;return true;
                }
            }
            return false;
        }

        IEnumerator Water143Route(string label,Vector2 start,Vector2 way,bool glide,bool open){
            float bearing=Heading(way);
            var forward=Actions.Legacy(Cmd.Forward);
            var run=Actions.Legacy(Cmd.Run);
            castHeld.Clear();castTaps.Clear();
            // Drain the last job through the normal camera path before staging this approach.
            var target143=new Vector3(start.x,open?Neighborhood.Swim21PondLevel(false):data.Height(start),-start.y);
            HoldCamera(target143+Vector3.up*110,target143,60);
            yield return Swim21Visit(open?swim21Dry:start);
            yield return Swim21Put(open?swim21Dry:start,bearing);
            for(int i=0;i<60&&!town.Water143Cold;i++)yield return null;
            Switch30Check(town.Water143Cold,"water143 "+label+" cold start");
            if(glide)Move10Put(start,bearing);
            else ReleaseCamera();
            var facing=Quaternion.LookRotation(new Vector3(way.x,0,-way.y));
            var shoulder=target143+Vector3.up*1.65f-facing*Vector3.forward*3.12f;
            float step=1.04f,travel=0,liveAt=0,wetAt=0,fastest=0;
            double liveTime=-1,wetTime=-1,worst=0,part=0,worker=0;
            string expensive=null;
            int late=0,gaps=0,frames=0,wetFrames=0,missing=0,swimFrame=0;
            bool descending=glide,missedPlunge=false,fine=false,landed=false;
            float delta=float.NaN,peakHeight=0,physics=float.NaN,farthest=0;
            Vector2 first=default;
            Vector3 previous=target143+Vector3.up*(glide?90:0);
            double deadline=Time.realtimeSinceStartupAsDouble+16;
            do{
                if(descending){
                    FlightPose72(step,target143+Vector3.up*1.35f,facing.eulerAngles.y,shoulder,facing,60,
                        out var eye,out var look,out var view);
                    HoldCamera(eye,eye+look*Vector3.forward*10,view);
                    // Guide the glide only. The mover owns the last meter, plunge and swim.
                    float h=Switch30Altitude(step);
                    m10State=M10.Air;m10Y=m10Peak=m10ViewY=m10CamY=target143.y+Mathf.Max(1,h);
                    m10Vy=h>1?0:-6;
                    descending=h>1;
                }else if(!open&&(!glide||landed)){
                    castHeld.Add(forward);
                    if(!glide)castHeld.Add(run);
                }
                yield return null;
                yield return Switch30Frame;
                if(glide&&!descending&&shotCamera){
                    // In a real flight the player stands below and the shoulder is already there.
                    ResetSlide();ReleaseCamera();
                }
                step=Mathf.Max(0,step-Time.unscaledDeltaTime*Switch30Up/Switch30DownTime);
                peakHeight=Mathf.Max(peakHeight,lens.transform.position.y-target143.y);
                if(!glide&&frames>10)farthest=Mathf.Max(farthest,(Move10Map(lens.transform.position)-player).magnitude);
                frames++;
                if(frames%20==1){
                    var seen=lens.transform.position;
                    Debug.Log(FormattableString.Invariant($"AMHERST water143 trace {label} frame={frames} held={shotCamera} eyeUp={seen.y-target143.y:F1} eyeAway={(Move10Map(seen)-player).magnitude:F1} playerUp={(walking?m10Y:0)-target143.y:F1} boomUp={boomEye278.y-target143.y:F1} cold={town.Water143Cold} live={town.Water143Live(player)}"));
                }
                if(!town.Water143Current)missing++;
                else{
                    worst=Math.Max(worst,town.Water143Ms);
                    worker=Math.Max(worker,town.Water143WorkerMs);
                    if(town.Water143PartMs>part){part=town.Water143PartMs;expensive=town.Water143Part;}
                }
                double now=Time.realtimeSinceStartupAsDouble;
                var pos=new Vector3(player.x,walking?m10Y:data.Height(player),-player.y);
                travel+=Vector3.Distance(previous,pos);previous=pos;
                if(walking)fastest=Mathf.Max(fastest,m10Vel.magnitude);
                bool wet=Water143Contact(out var contact,out float level);
                bool live=town.Water143Live(wet?contact:player);
                if(!wet&&wetTime<0&&!descending&&m10State==M10.Ground)landed=true;
                if(wet&&wetTime<0){
                    wetTime=now;wetAt=travel;first=contact;physics=level;
                    delta=town.Water143Shown(contact,out fine)-level;
                    live&=fine;
                    if(!live)liveTime=-1;
                }else if(wetTime>=0&&liveTime<0&&live){
                    // A neighboring sheet cannot end a miss at the original contact.
                    town.Water143Shown(first,out live);
                }
                // A gap before contact cancels the earlier lead. Keep sampling a late publication.
                if(!live&&wetTime<0)liveTime=-1;
                if(live&&liveTime<0){liveTime=now;liveAt=travel;}
                if(wet){
                    if(liveTime<0)late++;
                    else if(!live)gaps++;
                    wetFrames++;
                    // Plunge starts at 90 cm of immersion, after the feet touch.
                    if(swimFrame==0&&Swim21Swimming)swimFrame=wetFrames;
                    if(open&&swimFrame==0&&(m10Y<=level-.9f||m10State!=M10.Air))missedPlunge=true;
                }
            }while(Time.realtimeSinceStartupAsDouble<deadline&&(wetFrames<30||liveTime<0));
            castHeld.Clear();castTaps.Clear();ReleaseCamera();
            bool measured=wetTime>=0&&liveTime>=0;
            float lead=measured?wetAt-liveAt:float.NaN;
            double seconds=measured?wetTime-liveTime:double.NaN;
            string shown=wetTime<0?"no-contact":float.IsNegativeInfinity(delta)?"missing":fine?"fine":"coarse";
            Debug.Log(FormattableString.Invariant($"AMHERST water143 {label} frames={frames} missingUpdates={missing} peakHeight={peakHeight:F2} travel={travel:F2} runSpeed={fastest:F2} swimWetFrame={swimFrame} first={first:F2} leadM={lead:F3} leadS={seconds:F4} wetFrames={wetFrames} wetBeforeLive={late} laterGaps={gaps} shown={shown} physicsM={physics:F4} shownMinusPhysicsM={delta:F4} worstMs={worst:F3} part={expensive} partMs={part:F3} workerMs={worker:F3}"));
            bool route=glide?peakHeight>=90&&(open?swimFrame>0&&!missedPlunge:landed):
                fastest>M10WalkSpeed&&wetAt>=19;
            Switch30Check(route&&wetFrames>0,"water143 "+label+" reached water");
            if(!glide)Switch30Check(farthest<5,FormattableString.Invariant($"water143 {label} camera stays with the player, farthest {farthest:F1} m"));
            Switch30Check(seconds>0&&lead>0&&late==0&&gaps==0&&fine,"water143 "+label+" live before contact");
            Switch30Check(Mathf.Abs(delta)<=.121f,"water143 "+label+" within wave limit");
            Switch30Check(missing==0&&worst>0&&worst<=2&&worker>0,"water143 "+label+" WaterUpdate within 2 ms");
        }
        Flight168Capture flight168;
        struct Flight197Peak {
            internal int frame;
            internal float clock,ms;
            internal Neighborhood.Zoom138Part step;
            public override string ToString()=>
                $"frame={frame} at={clock:F3}s {ms:F2}ms step={step.name??"unmarked"}/{step.ms:F2}ms";
        }
        readonly Flight197Peak[] flight197Top=new Flight197Peak[3];
        void Flight197Rank(float ms,Neighborhood.Zoom138Part draw,Neighborhood.Zoom138Part attach,Hitch36 hitch){
            int i=flight197Top.Length-1;
            if(ms<=flight197Top[i].ms)return;
            while(i>0&&ms>flight197Top[i-1].ms){
                flight197Top[i]=flight197Top[i-1];
                i--;
            }
            var step=draw;
            step.Consider(attach.name,attach.ms);
            hitch?.Flight197Phase(ref step);
            for(int k=0;k<Load13.Count;k++){
                // Skip totals and queue counts. The floor runs inside start on release.
                if(k==Load13.Attach||k>=Load13.Stream&&k<=Load13.Late||
                    k>=Load13.Hitch130NewBuffer&&k<Load13.Hitch131Early)continue;
                double part=Load13.Ms[k];
                if(k==Load13.Flight233Passage)part-=Load13.Ms[Load13.Flight233Door]+Load13.Ms[Load13.Flight233Facade];
                if(k==Load13.FlightStart)part-=Load13.Ms[Load13.FlightFloor];
                step.Consider(Load13.Names[k],part);
            }
            flight197Top[i]=new Flight197Peak{frame=Time.frameCount,clock=Switch30Clock,ms=ms,step=step};
        }

        // Defer all formatting until after landing.
        sealed class Flight168Row {
            internal readonly double[] parts=new double[Load13.Count];
            internal int frame,gcFrame,gc;
            internal double clock,ms,cpu,before,after,waterMs,context,camera;
            internal double flight229Update,flight229Late,flight229BeforeRender,flight229AfterRender;
            internal Neighborhood.Zoom138Part flight229Other;
            internal long bytes;
            internal ulong mips;
            internal Vector3 eye;
            internal Neighborhood.Zoom138Part drawPart,attachPart,water;
            internal FrameTiming timing;
            internal long[] values,calls;
            internal void Print(string name,string extra){
                    Debug.Log($"AMHERST slow30 {name} at {clock:F2} s: {ms:F0} ms threadCpu={cpu:F1} stream={parts[Load13.Stream]:F1} draw={parts[Load13.Draw]:F1} tick={parts[Load13.Tick]:F1} late={parts[Load13.Late]:F1} arrival={parts[Load13.FlightArrive]:F1} "+
                        $"prepare={parts[Load13.Prepare44]:F2} stand={parts[Load13.Stand44]:F2} vehicle={parts[Load13.Vehicle44]:F2} coat={parts[Load13.Coat44]:F2} "+
                        $"traveler={parts[Load13.Traveler44]:F2} traffic={parts[Load13.Traffic44]:F2} pose={parts[Load13.Pose44]:F2} reset={parts[Load13.FlightReset]:F2} "+
                        $"(world={parts[Load13.ResetWorld44]:F2} life={parts[Load13.ResetLife44]:F2} folk={parts[Load13.ResetFolk44]:F2} traffic={parts[Load13.ResetTraffic44]:F2} "+
                        $"carAudio={parts[Load13.ResetAudio44]:F2} play={parts[Load13.ResetPlay44]:F2} jobs={parts[Load13.ResetJobs44]:F2}) "+
                        $"repair={parts[Load13.FlightRepair]:F2} finish={parts[Load13.Finish44]:F2} attach={parts[Load13.Attach]:F2} solid={parts[Load13.SolidCell]:F2} "+
                        $"ground={parts[Load13.AttachGround]:F2} roads={parts[Load13.AttachRoads]:F2} mesh={parts[Load13.AttachMesh]:F2} things={parts[Load13.AttachThings]:F2} "+
                        $"trees={parts[Load13.AttachTrees]:F2} pages={parts[Load13.AttachPages]:F2} blit={parts[Load13.AttachBlit]:F2} standBlock={parts[Load13.AttachStand]:F2} contactWait={parts[Load13.ContactWait]:F2} "+
                        $"beforeUpdate={before:F2} updateToEnd={after:F2} GCframe={gcFrame} GC={gc} "+
                        $"drawPart={drawPart.name} drawMs={drawPart.ms:F2} eye={eye:F1} "+
                        $"waterMs={waterMs:F3} waterPart={water.name} waterStepMs={water.ms:F3} "+
                        $"attachPart={attachPart.name??"none"} stepMs={attachPart.ms:F2} cell={attachPart.cell} frame={frame} {extra}");
            }
        }

        sealed class Flight168Capture : IDisposable {
            internal readonly double[] worst=new double[Load13.Count];
            // More than twelve seconds of consecutive frames over budget.
            readonly Flight168Row[] rows=new Flight168Row[512];
            readonly List<(string name,ProfilerRecorder recorder,bool timed)> metrics=new();
            readonly FrameTiming[] latest=new FrameTiming[1];
            readonly string unavailable;
            int count,lastPoll=-1,renderFrame=-1,contextDepth,cameraDepth;
            long contextStart,cameraStart,contextTicks,cameraTicks,bytes,thread;
            double flight229FirstRender,flight229LastRender;
            ulong uploads,stamp;
            static double Ms(long ticks)=>ticks*(1000.0/Clock168.Frequency);

            internal Flight168Capture(){
                var handles=new List<ProfilerRecorderHandle>();
                ProfilerRecorderHandle.GetAvailable(handles);
                bool cull=false,record=false,gi=false,shader=false,pso=false,upload=false;
                foreach(var handle in handles){
                    var d=ProfilerRecorderHandle.GetDescription(handle);
                    string n=d.Name;
                    bool timed=d.UnitType==ProfilerMarkerDataUnit.TimeNanoseconds;
                    bool isCull=timed&&(n is "CullScriptable" or "ScriptableRenderContext.Cull"
                        or "CullResults.Cull" or "Cull" or "Camera.Cull" or "CullResults.CullScriptable");
                    bool isRecord=timed&&(n.Contains("RecordRenderGraph")||n.Contains("Record Render Graph")
                        ||n.Contains("RecordRenderPass")||n.Contains("RenderGraph.Record"));
                    bool isGI=n.Contains("SurfaceCache")||n.Contains("Surface Cache");
                    bool isShader=n.Contains("CreateGPUProgram")||n.Contains("Shader Variant")||n.Contains("CreateShader");
                    bool isPso=n.Contains("CreateGraphicsPipeline")||n.Contains("CreatePipelineState")||n.Contains("CreatePSO");
                    bool isUpload=n.Contains("Upload In Frame");
                    if(!(n is "Draw Calls Count" or "Shadow Casters Count" or "SetPass Calls Count"
                        or "GC Allocated In Frame" or "Used Buffers Count" or "Used Buffers Bytes"
                        or "Main Thread" or "Render Thread" or "Gfx.WaitForPresentOnGfxThread"
                        or "GC.Collect" or "GarbageCollector.CollectIncremental"
                        or "Shader.Parse" or "RenderPipelineManager.DoRenderLoop_Internal"
                        ||isCull||isRecord||isGI||isShader||isPso||isUpload))continue;
                    var recorder=new ProfilerRecorder(handle,1,ProfilerRecorderOptions.Default|
                        ProfilerRecorderOptions.StartImmediately|ProfilerRecorderOptions.SumAllSamplesInFrame);
                    if(!recorder.Valid)continue;
                    metrics.Add((n,recorder,timed));
                    cull|=isCull;record|=isRecord;gi|=isGI;shader|=isShader;pso|=isPso;upload|=isUpload;
                }
                unavailable=(cull?"":" cullMs=NA")+(record?"":" urpRecordMs=NA")+(gi?"":" surfaceCacheGI=NA")
                    +(shader?"":" shaderCreate=NA")+(pso?"":" psoCreate=NA")+(upload?"":" bufferUploads=NA");
                for(int i=0;i<rows.Length;i++)rows[i]=new Flight168Row{
                    values=new long[metrics.Count],calls=new long[metrics.Count]};
                Debug.Log($"AMHERST flight168 timingEnabled={FrameTimingManager.IsFeatureEnabled()} counters={metrics.Count} absent metrics unavailable. Context and camera spans overlap.");
                RenderPipelineManager.beginContextRendering+=BeginContext;
                RenderPipelineManager.endContextRendering+=EndContext;
                RenderPipelineManager.beginCameraRendering+=BeginCamera;
                RenderPipelineManager.endCameraRendering+=EndCamera;
            }
            public void Dispose(){
                RenderPipelineManager.beginContextRendering-=BeginContext;
                RenderPipelineManager.endContextRendering-=EndContext;
                RenderPipelineManager.beginCameraRendering-=BeginCamera;
                RenderPipelineManager.endCameraRendering-=EndCamera;
                foreach(var m in metrics)m.recorder.Dispose();
            }
            void BeginContext(ScriptableRenderContext c,List<Camera> cameras){
                if(renderFrame!=Time.frameCount){
                    renderFrame=Time.frameCount;
                    flight229FirstRender=Time.realtimeSinceStartupAsDouble;
                    contextTicks=cameraTicks=0;
                    contextDepth=cameraDepth=0;
                }
                if(contextDepth++==0)contextStart=Clock168.GetTimestamp();
            }
            void EndContext(ScriptableRenderContext c,List<Camera> cameras){
                if(--contextDepth==0){
                    contextTicks+=Clock168.GetTimestamp()-contextStart;
                    flight229LastRender=Time.realtimeSinceStartupAsDouble;
                }
            }
            void BeginCamera(ScriptableRenderContext c,Camera cam){
                if(cameraDepth++==0)cameraStart=Clock168.GetTimestamp();
            }
            void EndCamera(ScriptableRenderContext c,Camera cam){
                if(--cameraDepth==0)cameraTicks+=Clock168.GetTimestamp()-cameraStart;
            }
            internal void Begin(){
                count=0;
                Array.Clear(worst,0,worst.Length);
                uploads=Texture.streamingMipmapUploadCount;
                bytes=GC.GetAllocatedBytesForCurrentThread();
                thread=Hitch36.Hitch130Thread();
            }
            internal void EndFrame(Homecoming game,float ms,double now,double end,int gcFrame,int gc,
                Neighborhood.Zoom138Part draw,Neighborhood.Zoom138Part attach,Hitch36 hitch){
                long allocated=GC.GetAllocatedBytesForCurrentThread();
                ulong sent=Texture.streamingMipmapUploadCount;
                // Far below the frame time means the thread waited or was not given a core.
                long ran=Hitch36.Hitch130Thread();
                if(ms>25){
                    var row=rows[count++];
                    row.frame=Time.frameCount;row.timing=default;
                    hitch?.Flight229Times(out row.flight229Update,out row.flight229Late,out row.flight229Other);
                    row.flight229BeforeRender=renderFrame==row.frame?1000*(flight229FirstRender-game.updateStart):-1;
                    row.flight229AfterRender=renderFrame==row.frame?1000*(end-flight229LastRender):-1;
                    row.context=renderFrame==row.frame?Ms(contextTicks):-1;
                    row.camera=renderFrame==row.frame?Ms(cameraTicks):-1;
                    row.bytes=allocated-bytes;row.mips=sent>=uploads?sent-uploads:0;
                    Array.Fill(row.values,-1L);
                    row.clock=game.Switch30Clock;row.ms=ms;row.cpu=(ran-thread)*.0001;
                    row.before=1000*(game.updateStart-now);row.after=1000*(end-game.updateStart);
                    row.gcFrame=gcFrame;row.gc=gc;
                    row.drawPart=draw;row.attachPart=attach;row.eye=game.lens.transform.position;
                    row.waterMs=game.town.Water140Ms;row.water=game.town.Water140Part;
                    Array.Copy(Load13.Ms,row.parts,Load13.Count);
                }
                bytes=allocated;uploads=sent;thread=ran;
            }
            internal bool Pending=>count>0&&Time.frameCount<rows[count-1].frame+4;

            // Poll once per player frame, including the HUD and landing checks.
            internal void Poll(){
                int frame=Time.frameCount;
                if(frame==lastPoll)return;
                lastPoll=frame;
                FrameTimingManager.CaptureFrameTimings();
                bool fresh=FrameTimingManager.GetLatestTimings(1,latest)>0&&latest[0].frameStartTimestamp>stamp;
                if(fresh)stamp=latest[0].frameStartTimestamp;
                for(int k=count-1;k>=0;k--){
                    var row=rows[k];
                    int age=frame-row.frame;
                    if(age>4)break;
                    // Unity delays timings by four frames. Reject repeated timestamps.
                    if(age==4&&fresh)row.timing=latest[0];
                    if(age!=1)continue;
                    for(int i=0;i<metrics.Count;i++){
                        var r=metrics[i].recorder;
                        if(r.Count==0)continue;
                        var sample=r.GetSample(0);
                        row.values[i]=sample.Value;
                        row.calls[i]=sample.Count;
                    }
                }
            }
            internal void Report(string name){
                for(int k=0;k<count;k++){
                    var row=rows[k];
                    var t=row.timing;
                    var extra=new System.Text.StringBuilder();
                    extra.Append(t.frameStartTimestamp==0?"mainMs=NA renderMs=NA gpuMs=NA presentWaitMs=NA":
                        $"mainMs={t.cpuMainThreadFrameTime:F3} renderMs={t.cpuRenderThreadFrameTime:F3} gpuMs={t.gpuFrameTime:F3} presentWaitMs={t.cpuMainThreadPresentWaitTime:F3} stamp={t.frameStartTimestamp}");
                    extra.Append($" contextMs={row.context:F3} cameraMs={row.camera:F3} mipUploads={row.mips} mainAllocBytes={row.bytes}");
                    extra.Append($" flight229 updateToRenderMs={row.flight229BeforeRender:F3} afterRenderMs={row.flight229AfterRender:F3} scriptsMs={row.flight229Update:F3} lateScriptsMs={row.flight229Late:F3} otherLoop={row.flight229Other.name}/{row.flight229Other.ms:F3}ms");
                    extra.Append($" Doors207Passages={row.parts[Load13.Flight233Guests]:F3}ms Step162Aprons-build={row.parts[Load13.Flight233Apron]:F3}ms");
                    for(int k237=Load13.Flight237Scan;k237<=Load13.Flight237Resume;k237++)
                        extra.Append($" {Load13.Names[k237]}={row.parts[k237]:F3}ms");
                    for(int i=0;i<metrics.Count;i++){
                        var m=metrics[i];
                        extra.Append(" [").Append(m.name).Append("]=");
                        if(row.values[i]<0)extra.Append("NA");
                        else if(m.timed)extra.Append($"{row.values[i]*.000001:F3}ms/{row.calls[i]}calls");
                        else extra.Append(row.values[i]);
                    }
                    row.Print(name,extra.Append(unavailable).ToString());
                }
                count=0;
            }
        }

        double switch31Release;
        long switch31Bytes;
        RenderTexture Switch30Capture;
        IEnumerator Switch30Measure(string name,bool glide,RenderTexture[] pics=null,Hitch36 hitch=null){
            Water140Peak water140=default;
            var material41=town.Ground41;
            int seen44=0,standing44=0,pictures44=0;
            int wooded41=0,missing41=0,most41=0;
            long bytes41=0;
            float next=0,peak=0,jump=0,clearance=float.PositiveInfinity,highest=0;
            int frames=0,count=0,inside=0,slow=0,hud=0,holes=0,hudPictures=0,holePictures=0;
            var worst=flight168.worst;
            Neighborhood.Zoom138Part zoom138Draw=default,zoom138Attach=default;
            float zoom138Clock=0;
            long maxBytes=0,totalBytes=0;
            int collections=GC.CollectionCount(0),lastGC49=collections;
            var was=Switch30Eye;
            double now=Time.realtimeSinceStartupAsDouble;
            float range=Switch30Distance,up25=0,up90=0,top=0,down90=0,down25=0;
            double began=now-Switch30Clock;
            if(!glide)now=switch31Release;
            // A development build also says what Unity itself did in a long frame.
            // Install the loop timers before release so setup stays outside the flight.
            bool phases=!glide&&Valley.Has("-flightPhases");
            float own181=0;
            Array.Clear(flight197Top,0,flight197Top.Length);
            while(true){
                yield return Switch30Frame;
                double end=Time.realtimeSinceStartupAsDouble;
                float ms=frames++==0&&glide?0:(float)(1000*(end-now));
                peak=Mathf.Max(peak,ms);
                int gc49=GC.CollectionCount(0);
                water140.Sample(town,lens.transform.position);
                var drawPart=town.Zoom138Draw();
                var attachPart=town.Zoom138Attach;
                if(!glide)Flight197Rank(ms,drawPart,attachPart,hitch);
                // Keep the winner from the actual peak frame, even below the slow log threshold.
                if(Load13.Ms[Load13.Draw]>worst[Load13.Draw]){
                    zoom138Draw=drawPart;zoom138Clock=Switch30Clock;
                }
                if(attachPart.ms>zoom138Attach.ms)zoom138Attach=attachPart;
                if(ms>40)slow++;
                flight168.EndFrame(this,ms,now,end,gc49-lastGC49,gc49-collections,drawPart,attachPart,hitch);
                if(!glide){
                    long bytes=GC.GetAllocatedBytesForCurrentThread()-switch31Bytes;
                    totalBytes+=bytes;maxBytes=Math.Max(maxBytes,bytes);
                    for(int k=0;k<worst.Length;k++)worst[k]=Math.Max(worst[k],Load13.Ms[k]);
                }
                if(hitch!=null)hitch.Flight229Reset();
                else Load13.Clear();
                lastGC49=gc49;now=end;
                if(!Switch30Flying)break;
                var eye=lens.transform.position;
                jump=Mathf.Max(jump,(eye-was).magnitude);was=eye;
                Vector2 map=new Vector2(eye.x,-eye.z);
                float above=eye.y-data.Height(map);
                clearance=Mathf.Min(clearance,above);highest=Mathf.Max(highest,above);
                if(above<25&&town.InBuilding(map))inside++;
                float t=Switch30Clock;
                if(!glide&&gfx15.preset!=0){
                    bytes41=Math.Max(bytes41,town.Bytes41);
                    float fraction=(t-Switch30Up)/Switch30Cross;
                    if(fraction>=.3f&&fraction<=.7f&&town.Expected41(map)){
                        wooded41++;
                        most41=Math.Max(most41,town.Drawn41);
                        if(town.Drawn41==0)missing41++;
                    }
                }
                bool shown=false;int open=0;
                if(!glide){
                    shown=!Switch30HudGone;open=Switch30Holes();
                    if(shown)hud++;
                    holes+=open;
                }
                if(!glide){
                    float rise=eye.y-Switch30From.y,drop=eye.y-walker.position.y-1.35f;
                    if(t>=.48f&&t<=.56f)up25=rise;
                    if(t>=1.01f&&t<=1.09f)up90=rise;
                    if(t>=1.61f&&t<=Switch30Up)top=rise;
                    float left=(Switch30End-t)*Switch30Up/Switch30DownTime;
                    if(left>=.48f&&left<=.56f)down25=drop;
                    if(left>=1.01f&&left<=1.09f)down90=drop;
                }
                // Leave a frame of slack so the third picture is still in the first second.
                if(pics!=null&&Switch30Clock+Switch30Wait>=(next==1?.95f:next)&&count<pics.Length){
                    if(auditTarget)Graphics.Blit(auditTarget,pics[count]);
                    else{
                        ScreenCapture.CaptureScreenshotIntoRenderTexture(Switch30Capture);
                        // The capture is stored top row first on D3D and Metal: turn it back.
                        if(SystemInfo.graphicsUVStartsAtTop)Graphics.Blit(Switch30Capture,pics[count],new Vector2(1,-1),new Vector2(0,1));
                        else Graphics.Blit(Switch30Capture,pics[count]);
                    }
                    if(!glide&&t<=1){
                        town.CountRoofs44(lens,ref seen44,ref standing44,pictures44);
                        pictures44++;
                    }
                    if(shown)hudPictures++;
                    if(open>0)holePictures++;
                    count++;next+=.5f;
                }
                Require(Time.realtimeSinceStartup<Switch30Deadline,"switch30 deadline");
                switch31Bytes=GC.GetAllocatedBytesForCurrentThread();
                // The pictures and checks above are the test's own work. They don't belong to the next frame.
                double worked=Time.realtimeSinceStartupAsDouble;
                own181=Mathf.Max(own181,(float)(1000*(worked-now)));
                now=worked;
                yield return null;
            }
            water140.Report(name);
            if(phases){
                hitch.Stop();
                hitch.Hitch130Report(Path.Combine(TestFolder,"phases-"+name+".txt"),name);
            }
            if(!glide){
                Load13.On=false;
                Debug.Log($"AMHERST flight197 {name} top3 {flight197Top[0]} | {flight197Top[1]} | {flight197Top[2]}");
                Debug.Log($"AMHERST flight181 {name} test's own work per frame at most {own181:F2} ms, not counted");
                Debug.Log($"AMHERST flight31 {name} peak ms start={worst[Load13.FlightStart]:F2} floor={worst[Load13.FlightFloor]:F2} "+
                    $"arrive={worst[Load13.FlightArrive]:F2} reset={worst[Load13.FlightReset]:F2} repair={worst[Load13.FlightRepair]:F2} "+
                    $"retire={worst[Load13.Retire]:F2} attach={worst[Load13.Attach]:F2} blit={worst[Load13.AttachBlit]:F2} "+
                    $"wait={worst[Load13.ContactWait]:F2} horizon={worst[Load13.Horizon]:F2} fabric={worst[Load13.FabricPublish]:F2} "+
                    $"solid={worst[Load13.SolidCell]:F2} patches={worst[Load13.PatchWait]:F2} tick={worst[Load13.Tick]:F2} draw={worst[Load13.Draw]:F2} "+
                    $"bytes/frame={totalBytes/Math.Max(1,frames)} maxBytes={maxBytes} GC={GC.CollectionCount(0)-collections} "+
                    $"drawPart={zoom138Draw.name} drawMs={zoom138Draw.ms:F2} drawAt={zoom138Clock:F3} "+
                    $"attachPart={zoom138Attach.name} stepMs={zoom138Attach.ms:F2} cell={zoom138Attach.cell}");
            }
            float duration=(float)(now-began)-Switch30Wait,wait=Switch30Wait,slop=Mathf.Max(.08f,peak*.001f+.02f);
            string stats=$"{name} wall={now-began:F3} steps={up25:F1}/{up90:F1}/{top:F1}/{down90:F1}/{down25:F1} range={range:F1}m t={duration:F3} wait={wait:F3} cross={Switch30Cross:F3} peak={peak:F1}ms over40={slow}/{frames} jump={jump:F2}m clearance={clearance:F2}m maxHeight={highest:F1}m inside={inside} shots={count}";
            float resume=Switch30ResumeLeft;
            double landed=Time.realtimeSinceStartupAsDouble;
            if(!glide){
                while(Hud.Fade<1&&Time.realtimeSinceStartupAsDouble-landed<2)yield return null;
                double back=Time.realtimeSinceStartupAsDouble-landed;
                Switch30Check(Hud.Fade>=1&&back<=.4+peak*.001,name+" HUD back after "+back.ToString("F2")+" s");
                if(pics!=null)town.ReportRoofs49(name);
                if(pics!=null)Switch30Check(pictures44==3&&seen44>0&&standing44==seen44,
                    $"{name} first second: buildings standing {standing44}/{seen44} ({100f*standing44/Math.Max(1,seen44):F1}%) in {pictures44} pictures");
                Switch30Check(hud==0&&hudPictures==0,$"{name} HUD and bubbles off in flight: {hud} of {frames} frames, {hudPictures} of {count} pictures showed them");
                Switch30Check(holes==0&&holePictures==0,$"{name} ground under centre and corners: {holes} empty points, {holePictures} of {count} pictures");
                if(gfx15.preset!=0){
                    Switch30Check(wooded41>0&&missing41==0&&most41>0,
                        $"{name} middle wooded frames={wooded41} empty={missing41} max drawn={most41} peak woods payload={bytes41} bytes");
                    Switch30Check(peak<=25,$"{name} longest flight frame={peak:F2} ms (limit 25)");
                    yield return CheckReleased41(name+" landed",material41);
                }
            }
            while(Switch30Locked&&Time.realtimeSinceStartup<Switch30Deadline)yield return null;
            double resumed=Time.realtimeSinceStartupAsDouble-landed;
            while(flight168.Pending)yield return null;
            flight168.Report(name);
            var restore=RenderTexture.active;
            if(count>0){
                var tex=new Texture2D(pics[0].width,pics[0].height,TextureFormat.RGB24,false);
                for(int i=0;i<count;i++){
                    RenderTexture.active=pics[i];
                    tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0,false);
                    RenderTexture.active=restore;
                    File.WriteAllBytes(Path.Combine(TestFolder,$"switch30-{name}-{i:D2}.png"),tex.EncodeToPNG());
                    yield return null;
                }
                Destroy(tex);
            }
            Switch30Check(clearance>0&&inside==0&&frames>1&&wait<=4+slop&&
                (glide?Mathf.Abs(duration-.7f)<=slop:duration>=4-slop&&duration<=6+slop&&highest>flightPeak41-25&&
                Switch30Cross<=2.5f&&resume>=1&&resume<=2.5f&&count>=7),stats+" resume="+resume+" actual="+resumed);
        }
        IEnumerator Switch30ScenesProbe(){
            var s=Switch30Lives[traveler];
            for(int i=0;i<Switch30Clips.Length;i++){
                if(i==8){
                    Switch30Seats.Clear();KerbsideProps.Benches(player,200,Switch30Seats);
                    if(Switch30Seats.Count==0){Debug.LogWarning("switch30 no bench in probe area");continue;}
                    var b=Switch30Seats[0];player=b.position+b.forward*.95f;heading=Heading(b.forward);
                    Switch30Seat[traveler]=data.World(b.position,b.lift+.57f);Switch30Turn[traveler]=heading;
                }
                if(i==9){player=parked+Direction(parkedHeading+Mathf.PI*.5f)*1.38f;Switch30Turn[traveler]=parkedHeading+Mathf.PI*.5f;}
                if(i==10)Switch30Turn[traveler]=Heading(new Vector2(-313,-2930)-player);
                lastPose=player;move10Live=false;s.scene=i;s.last=-1;
                Switch30Resume(false);
                float span=Switch30ResumeLeft;
                // A call that comes in now waits for the end of the scene.
                bool rings=i==0&&missions13!=null&&missions13.State==Activities.State.Idle&&missions13Offer<0;
                if(rings)Missions13Event(new Activities.Event{Kind=Activities.EventKind.Message,A=0});
                yield return null;
                var at=activePerson.body.position+Vector3.up;
                HoldCamera(at+activePerson.body.right*3.2f+activePerson.body.forward*.65f,at,43);
                yield return null;yield return Switch30Frame;
                SaveView("switch30-side-"+i+"-"+Switch30Clips[i]+".png");
                ReleaseCamera();
                Switch30Check(span>=1&&span<=2.5f&&activePerson.body.gameObject.activeInHierarchy&&
                    people20.sets[0].clips.ContainsKey(Switch30Clips[i])&&people20.sets[1].clips.ContainsKey(Switch30Clips[i]),
                    Switch30Titles[i]+" "+Switch30Clips[i]+" "+span);
                if(rings)Switch30Check(missions13Offer<0&&missions13Later==0,"a call waits while the scene plays");
                while(Switch30Locked&&Time.realtimeSinceStartup<Switch30Deadline)yield return null;
                if(rings){
                    for(int f=0;f<30&&missions13Offer<0;f++)yield return null;
                    Switch30Check(missions13Offer==0,"the call comes after the scene");
                    missions13Offer=missions13Later=-1;
                }
            }
        }
    }
}
#endif
