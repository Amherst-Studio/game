#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections.Generic;
using Object=UnityEngine.Object;
using static Amherst.WorldData;

namespace Amherst {
    sealed partial class Hitch36 {
        internal void Flight259Phase(ref Homecoming.Flight259Peak peak){
            for(int i=0;i<stepNames.Count;i++){
                string label=stepNames[i];
                // Rendering ends after the end-of-frame sample.
                if(label=="scripts")peak.update=stepMs[i];
                else if(label=="lateScripts")peak.late=stepMs[i];
                else if(label!="render")peak.Consider(label,stepMs[i]);
            }
        }
    }
    public sealed partial class Neighborhood {
        double water143Start,water143Last;
        internal double Water143Ms,Water143PartMs,Water143WorkerMs;
        internal string Water143Part;
        internal bool Water143Cold=>!waterRunning&&!water140Pending&&!water140Preparing;
        internal bool Water143Current=>waterFrame==Time.frameCount;
        partial void Water140Begin(){
            water143Start=water143Last=Time.realtimeSinceStartupAsDouble;
            Water143PartMs=Water143WorkerMs=0;
            Water143Part=null;
        }
        partial void Water140Mark(string part){
            double now=Time.realtimeSinceStartupAsDouble,ms=(now-water143Last)*1000;
            if(ms>Water143PartMs){Water143Part=part;Water143PartMs=ms;}
            water143Last=now;
        }
        partial void Water140End(){
            Water140Mark("water-end");
            Water143Ms=(water143Last-water143Start)*1000;
        }
        partial void Water140Clock(ref double stamp,ref double elapsed){
            double now=System.Diagnostics.Stopwatch.GetTimestamp()*(1000.0/System.Diagnostics.Stopwatch.Frequency);
            elapsed=now-stamp;stamp=now;
        }
        partial void Water140Record(double raster,double refine,double solve,double waves){
            Water143WorkerMs=raster+refine+solve+waves;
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
        readonly List<(Bounds box,Vector2Int key,MeshRenderer view,int home,bool fabric,bool cherry,bool flight259Entrance,string flight259Name)> roofs44=new();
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
                    var center259=new Vector2(box.center.x,-box.center.z);
                    if(fabric!=null&&fabric.touch.TryGetValue(pair.Key,out var ids))foreach(int id in ids){
                        var b=fabric.buildings[id];
                        if(b.left)continue;
                        // Map revisions can move the roof across a cell edge while retaining the wall footprint.
                        if(f.poly!=null&&b.ring==f.poly||b.solids!=null&&Array.IndexOf(b.solids,f)>=0||
                            b.Holds(center259,0)&&b.Holds(f.center,0)){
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
                        if(mesh==block.details||Flight259Entrance(filter,block)){
                            view=filter.GetComponent<MeshRenderer>();
                            entrance=mesh!=block.details;
                        }
                        else if(f.poly!=null&&(mesh==models[38]||mesh==models[39]||mesh==models[40]||mesh==models[41]||mesh==models[42]||mesh==models[43])&&
                            (f.Contains(new Vector2(p.x,-p.z),.5f,true)||
                             f.Contains(Flight259Center(filter),.5f,true))){
                            view=filter.GetComponent<MeshRenderer>();entrance=false;break;
                        }
                    }
                    // Keep the name even if the source block retires before reporting.
                    string flight259Name=view?view.name:record?"Fabric":home>=0?"House":"Footprint";
                    roofs44.Add((box,owner,view,home,record,cherry49,entrance,flight259Name));
                    before49.Add(Missing49(roofs44.Count-1));
                }
            }
            meshes44.Clear();
            if(misses49.Capacity<3*roofs44.Count)misses49.Capacity=3*roofs44.Count;
        }
        // A doorway keeps the block's landmark renderer and the original bounds.
        static bool Flight259Entrance(MeshFilter filter,Block block)=>
            block.details&&filter.transform.parent==block.root.transform&&filter.name=="Landmarks"&&
            filter.sharedMesh.bounds==block.details.bounds&&filter.sharedMesh.name==block.details.name+" (entrance)";
        static Vector2 Flight259Center(MeshFilter filter){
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
                if(why!=null||before49[i]!=null||roofs44[i].cherry)misses49.Add((i,picture,why));
            }
        }
        internal void ReportRoofs49(string flight){
            foreach(var m in misses49){
                var r=roofs44[m.roof];
                string layer=r.cherry?"Cherry":r.fabric?"Fabric":r.home>=0?"street home":"landmark or kit";
                string source=r.flight259Entrance?"entrance mesh replaced original":r.home>=0?$"site {r.home}":"original";
                Debug.Log($"AMHERST roof49 {flight} picture={m.picture} roof={m.roof} name='{r.flight259Name}' layer={layer} "+
                    $"block={r.key} center={r.box.center} source='{source}' before={before49[m.roof]??"standing"} now={m.reason??"standing"}");
            }
        }
        int drawFrame41=-1,submitted41;
        internal Material Ground41=>ground41;
        internal int Workers41=>System.Threading.Volatile.Read(ref workers41);
        internal int Objects41=>(woods41==null?0:1)+(ground41?1:0)+(ridgeTint41==null?0:1)+
            (flightTreeStore==null?0:1)+flightTreePages.Count+Workers41;
        internal long Bytes41{
            get{
                long bytes=(woods41?.pages?.LongLength??0)*40+(woods41?.trees??0)*68L;
                foreach(var page in flightTreePages.Values)foreach(var piece in page.pieces){
                    var mesh=piece.form.sharedMesh;
                    bytes+=(long)mesh.vertexCount*mesh.GetVertexBufferStride(0);
                    bytes+=(long)mesh.GetIndexCount(0)*4;
                }
                return bytes;
            }
        }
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
            long resume=0;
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
                Load13.End(Load13.Flight259Resume,resume);
                yield return now;
                // Only null resumes in Update.
                resume=now==null?Load13.Begin():0;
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
            castTaps.Add(key);
            yield return null;castTaps.Remove(key);
            Switch30Check(traveler==near&&Switch30Near&&!Switch30Locked&&Switch30Previous==start,"tap, immediate control, near "+Switch30Clock);
            yield return Switch30Measure("glide",true);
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
                    string flight="flight"+n;
                    using var hitch=new Hitch36(true,true);
                    var measure=Switch30Measure(flight,false,pics,hitch);
                    // One full frame before release, through the end of the landing frame.
                    yield return Switch30Frame;
                    hitch.Begin(flight,player,0);
                    switch31Release=Time.realtimeSinceStartupAsDouble;
                    switch31Bytes=GC.GetAllocatedBytesForCurrentThread();
                    castHeld.Remove(key);yield return null;
                    Switch30Check(Switch30Flying&&!Switch30Near&&Switch30Target==id,"release to choose "+Switch30Busy());
                    yield return measure;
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
            Debug.Log("AMHERST switch30 seconds "+(330+Time.realtimeSinceStartup-Switch30Deadline));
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
            float delta=float.NaN,peakHeight=0,physics=float.NaN;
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
                if(glide&&!descending)ReleaseCamera();
                step=Mathf.Max(0,step-Time.unscaledDeltaTime*Switch30Up/Switch30DownTime);
                peakHeight=Mathf.Max(peakHeight,lens.transform.position.y-target143.y);
                frames++;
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
            Switch30Check(seconds>0&&lead>0&&late==0&&gaps==0&&fine,"water143 "+label+" live before contact");
            Switch30Check(Mathf.Abs(delta)<=.121f,"water143 "+label+" within wave limit");
            Switch30Check(missing==0&&worst>0&&worst<=2&&worker>0,"water143 "+label+" WaterUpdate within 2 ms");
        }
        double switch31Release;
        long switch31Bytes;
        RenderTexture Switch30Capture;
        internal struct Flight259Peak {
            internal int frame;
            internal float clock,ms;
            internal double update,late,stream,attach,kerb,lots,folk,traffic,nature,solid;
            internal double raster,crowd,people,publish,grass,under;
            string step;
            double cost;
            internal string control312;
            internal double controlMs312;
            internal void Consider(string label,double elapsed){
                if(elapsed<=cost)return;
                step=label;cost=elapsed;
            }
            public override string ToString()=>
                $"frame={frame} at={clock:F3}s {ms:F2}ms step={step??"unmarked"}/{cost:F2}ms scriptsMs={update:F2} lateScriptsMs={late:F2}"+
                $" controls={control312}/{controlMs312:F2}ms"+
                $" stream={stream:F2} attach={attach:F2} kerb={kerb:F2} lots={lots:F2} folk={folk:F2} traffic={traffic:F2} nature={nature:F2} solid={solid:F2}"+
                $" folkRaster={raster:F2} folkCrowd={crowd:F2} folkStep={people:F2} folkPublish={publish:F2}"+
                $" grass={grass:F2} under={under:F2} yard={nature-grass-under:F2}";
        }
        readonly Flight259Peak[] flight259Top=new Flight259Peak[3];
        void Flight259Rank(float ms,Hitch36 hitch){
            int i=flight259Top.Length-1;
            if(ms<=flight259Top[i].ms)return;
            while(i>0&&ms>flight259Top[i-1].ms){
                flight259Top[i]=flight259Top[i-1];
                i--;
            }
            var peak=new Flight259Peak{frame=Time.frameCount,clock=Switch30Clock,ms=ms};
            hitch.Flight259Phase(ref peak);
            var parts=Load13.Ms;
            peak.stream=parts[Load13.Stream];peak.attach=parts[Load13.Attach];
            peak.kerb=parts[Load13.SysLate+6];peak.lots=parts[Load13.DrawLots];
            peak.folk=parts[Load13.SysTick+2];peak.traffic=parts[Load13.SysTick+3];
            peak.nature=parts[Load13.DrawNature];peak.solid=parts[Load13.SolidCell];
            peak.raster=parts[Load13.FolkRaster];peak.crowd=parts[Load13.FolkCrowd];
            peak.people=parts[Load13.FolkStep];peak.publish=parts[Load13.FolkPublish];
            peak.grass=parts[Load13.Hitch130Grass];peak.under=parts[Load13.Hitch130Under];
            for(int k=0;k<Load13.Count;k++){
                // Rank individual steps, excluding totals and queue counts.
                if(k==Load13.Attach||k>=Load13.Stream&&k<=Load13.Late||k==Load13.Hitch130Stream||
                    k>=Load13.Hitch130NewBuffer&&k<Load13.Hitch131Early)continue;
                double part=Load13.Flight312Part(parts,0,k);
                if(k==Load13.SysTick+2){
                    for(int j=Load13.FolkRaster;j<=Load13.FolkPublish;j++)part-=parts[j];
                    part-=parts[Load13.Flight301Park]+parts[Load13.Flight301Routine]+parts[Load13.Flight301Outfits];
                }
                if(k==Load13.DrawNature)part-=parts[Load13.Hitch130Grass]+parts[Load13.Hitch130Under]+parts[Load13.Flight301Take]+
                    parts[Load13.Flight301Beds]+parts[Load13.Flight301Litter]+parts[Load13.Flight301Cover];
                if(k==Load13.Hitch130Grass)part-=parts[Load13.Hitch130GrassTake];
                if(k==Load13.Hitch130Under)part-=parts[Load13.Hitch130UnderTake];
                if(k==Load13.DrawLots)part-=parts[Load13.Flight301Lots]+parts[Load13.Flight301Gather];
                if(k==Load13.Steps268Yard)part-=parts[Load13.Flight301Fronts]+parts[Load13.Flight301Walks];
                if(k==Load13.Flight301Solid)part-=parts[Load13.Flight259Gather]+parts[Load13.Flight259Publish];
                if(k==Load13.FlightStart)part-=parts[Load13.FlightFloor];
                if(k==Load13.AttachMesh)part-=parts[Load13.Hitch131Front]+parts[Load13.Hitch131Upload];
                if(k==Load13.AttachPages)
                    for(int j=Load13.Steps268Trim;j<=Load13.Steps268Footprints;j++)part-=parts[j];
                if(k==Load13.AttachGround)part-=parts[Load13.Hitch131Garage];
                if(k==Load13.AttachBlit)part-=parts[Load13.GroundMesh]+parts[Load13.GroundMaps];
                if(k==Load13.GroundMesh)part-=parts[Load13.Flight259Paving]+parts[Load13.Flight259Renderer];
                if(k==Load13.Hitch131HudBefore)part-=parts[Load13.SolidFrame];
                if(k==Load13.SolidFrame)part-=parts[Load13.SolidCell];
                if(k==Load13.SolidCell)part-=parts[Load13.Flight259Gather]+parts[Load13.Flight259Publish]+parts[Load13.SolidFaces];
                if((k==Load13.Hitch131Control||k>=Load13.Begin312&&k<=Load13.Place312||
                    k>=Load13.Prepare44&&k<=Load13.ResetJobs44||k>=Load13.FlightStart&&k<=Load13.FlightRepair)
                    &&part>peak.controlMs312){
                    peak.control312=Load13.Names[k];peak.controlMs312=part;
                }
                peak.Consider(Load13.Names[k],part);
            }
            flight259Top[i]=peak;
        }
        // Work held back for the landing must not turn into a hitch on the first steps.
        IEnumerator Landing337(string name,Hitch36 hitch){
            double began=Time.realtimeSinceStartupAsDouble,last=began;
            double longest=0,at=0;int frames=0,over=0;
            while(last-began<1.5){
                yield return null;
                yield return Switch30Frame;
                double now=Time.realtimeSinceStartupAsDouble,ms=(now-last)*1000;
                if(ms>longest){longest=ms;at=now-began;}
                if(ms>25)over++;
                frames++;last=now;
                if(frames>4)continue;
                FrameTimingManager.CaptureFrameTimings();
                if(FrameTimingManager.GetLatestTimings(1,gfx15Timing)>0)hitch.Hitch130Timing(gfx15Timing[0]);
            }
            Debug.Log(FormattableString.Invariant($"AMHERST flight337 {name} after landing frames={frames} longest={longest:F2} ms at {at:F2} s over25={over}"));
            hitch.Hitch130Report(System.IO.Path.Combine(TestFolder,name+"_hitch130.txt"),name);
        }

        IEnumerator Switch30Measure(string name,bool glide,RenderTexture[] pics=null,Hitch36 hitch=null){
            var material41=town.Ground41;
            int seen44=0,standing44=0,pictures44=0;
            int wooded41=0,missing41=0,most41=0;
            long bytes41=0;
            float next=0,peak=0,jump=0,clearance=float.PositiveInfinity,highest=0;
            int frames=0,count=0,inside=0,slow=0,hud=0,holes=0,hudPictures=0,holePictures=0;
            var worst=new double[Load13.Count];
            long maxBytes=0,totalBytes=0;
            int collections=GC.CollectionCount(0),lastGC49=collections;
            var was=Switch30Eye;
            double now=Time.realtimeSinceStartupAsDouble;
            float range=Switch30Distance,up25=0,up90=0,top=0,down90=0,down25=0;
            double began=now-Switch30Clock;
            if(!glide)now=switch31Release;
            Array.Clear(flight259Top,0,flight259Top.Length);
            while(true){
                yield return Switch30Frame;
                double end=Time.realtimeSinceStartupAsDouble;
                float ms=frames++==0&&glide?0:(float)(1000*(end-now));
                peak=Mathf.Max(peak,ms);
                int gc49=GC.CollectionCount(0);
                if(ms>25){
                    if(ms>40)slow++;
                    Debug.Log($"AMHERST slow30 {name} at {Switch30Clock:F2} s: {ms:F0} ms stream={Load13.Ms[Load13.Stream]:F1} draw={Load13.Ms[Load13.Draw]:F1} tick={Load13.Ms[Load13.Tick]:F1} late={Load13.Ms[Load13.Late]:F1} arrival={Load13.Ms[Load13.FlightArrive]:F1} "+
                        $"prepare={Load13.Ms[Load13.Prepare44]:F2} stand={Load13.Ms[Load13.Stand44]:F2} vehicle={Load13.Ms[Load13.Vehicle44]:F2} coat={Load13.Ms[Load13.Coat44]:F2} "+
                        $"traveler={Load13.Ms[Load13.Traveler44]:F2} traffic={Load13.Ms[Load13.Traffic44]:F2} pose={Load13.Ms[Load13.Pose44]:F2} reset={Load13.Ms[Load13.FlightReset]:F2} "+
                        $"(world={Load13.Ms[Load13.ResetWorld44]:F2} life={Load13.Ms[Load13.ResetLife44]:F2} folk={Load13.Ms[Load13.ResetFolk44]:F2} traffic={Load13.Ms[Load13.ResetTraffic44]:F2} "+
                        $"carAudio={Load13.Ms[Load13.ResetAudio44]:F2} play={Load13.Ms[Load13.ResetPlay44]:F2} jobs={Load13.Ms[Load13.ResetJobs44]:F2}) "+
                        $"repair={Load13.Ms[Load13.FlightRepair]:F2} finish={Load13.Ms[Load13.Finish44]:F2} attach={Load13.Ms[Load13.Attach]:F2} solid={Load13.Ms[Load13.SolidCell]:F2} "+
                        $"ground={Load13.Ms[Load13.AttachGround]:F2} roads={Load13.Ms[Load13.AttachRoads]:F2} mesh={Load13.Ms[Load13.AttachMesh]:F2} things={Load13.Ms[Load13.AttachThings]:F2} "+
                        $"trees={Load13.Ms[Load13.AttachTrees]:F2} pages={Load13.Ms[Load13.AttachPages]:F2} blit={Load13.Ms[Load13.AttachBlit]:F2} standBlock={Load13.Ms[Load13.AttachStand]:F2} contactWait={Load13.Ms[Load13.ContactWait]:F2} "+
                        $"beforeUpdate={1000*(updateStart-now):F2} updateToEnd={1000*(end-updateStart):F2} GCframe={gc49-lastGC49} GC={gc49-collections}");
                }
                if(!glide){
                    long bytes=GC.GetAllocatedBytesForCurrentThread()-switch31Bytes;
                    totalBytes+=bytes;maxBytes=Math.Max(maxBytes,bytes);
                    for(int k=0;k<worst.Length;k++)worst[k]=Math.Max(worst[k],Load13.Ms[k]);
                    Flight259Rank(ms,hitch);
                    // Main, render and GPU time arrive four frames late.
                    FrameTimingManager.CaptureFrameTimings();
                    if(FrameTimingManager.GetLatestTimings(1,gfx15Timing)>0)hitch.Hitch130Timing(gfx15Timing[0]);
                }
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
                yield return null;
            }
            if(!glide){
                Load13.On=false;
                hitch.Stop();
                StartCoroutine(Landing337(name,hitch));
                Debug.Log($"AMHERST flight197 {name} top3 {flight259Top[0]} | {flight259Top[1]} | {flight259Top[2]}");
                Debug.Log($"AMHERST flight31 {name} peak ms start={worst[Load13.FlightStart]:F2} floor={worst[Load13.FlightFloor]:F2} "+
                    $"arrive={worst[Load13.FlightArrive]:F2} reset={worst[Load13.FlightReset]:F2} repair={worst[Load13.FlightRepair]:F2} "+
                    $"retire={worst[Load13.Retire]:F2} attach={worst[Load13.Attach]:F2} blit={worst[Load13.AttachBlit]:F2} "+
                    $"wait={worst[Load13.ContactWait]:F2} horizon={worst[Load13.Horizon]:F2} fabric={worst[Load13.FabricPublish]:F2} "+
                    $"solid={worst[Load13.SolidCell]:F2} patches={worst[Load13.PatchWait]:F2} tick={worst[Load13.Tick]:F2} draw={worst[Load13.Draw]:F2} "+
                    $"bytes/frame={totalBytes/Math.Max(1,frames)} maxBytes={maxBytes} GC={GC.CollectionCount(0)-collections}");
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
