#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Profiling;
using Debug=UnityEngine.Debug;

// -streamProbe (with -amherstTest -detail -offscreenTour): the standing gate for draw distance, pop-in, load
// hitches and memory. A fixed route from Cherry Lane through downtown and the UMass centre to Hampshire Mall at
// 25 m/s (four 550 m stretches, about 90 s; -streamFull drives all of it), then a 180 degree turn on foot
// downtown. Writes stream_frames.csv, stream_pops.csv, stream_textures.csv and before/after pairs of the five
// largest pops into AMHERST_OUTPUT, and prints one "AMHERST stream" line per measure.
// stream_summary.csv covers timed samples only. stream_checkpoints.csv and the two full-size reference
// PNGs are taken on untimed revisits after the drive, never during a measured stretch.
// Use -streamBaseline in a separate launch to measure the same player without mip streaming.
// Match presentation mode across runs. Keep a windowed player focused and the screen awake.
// In batch mode the probe renders offscreen itself, without presentation or GPU timings. Reject
// runs with Render Graph exceptions, including the Surface Cache startup failure tracked in #347.
// Memory: Mac uses libproc physical footprint and resident size. Elsewhere the probe prints Unity Profiler
// reserved, allocated and Mono used, and on Windows the process working set. Those numbers are not the Mac
// footprint, so Mac footprint limits are not applied off the Mac.
namespace Amherst {
    // One thing that appeared, vanished or changed detail on screen inside 200 m.
    struct Pop13 {
        internal int frame,leg;
        internal string kind;
        internal float distance,size;
        internal bool faded;
        internal Vector3 at;
        internal float radius;
    }

    // What was on screen last frame, and what changed since.
    sealed class Watch13 {
        internal const float Within=200;
        internal readonly List<Pop13> pops=new List<Pop13>(65536);
        internal int frame,leg;
        internal bool prime=true;
        Vector3 eye;
        Plane[] planes=new Plane[6];
        float halfTan;
        internal void Look(Camera cam){
            eye=cam.transform.position;
            GeometryUtility.CalculateFrustumPlanes(cam,planes);
            halfTan=Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
        }
        internal Vector3 Eye=>eye;
        internal void Note(string kind,Vector3 at,float radius,bool faded=false){
            if(prime)return;
            float to=Vector3.Distance(at,eye),near=Mathf.Max(0,to-radius);
            if(near>=Within)return;
            for(int i=0;i<6;i++)if(planes[i].GetDistanceToPoint(at)< -radius)return;
            float size=Mathf.Min(1,radius/(Mathf.Max(to,radius)*halfTan));
            pops.Add(new Pop13{frame=frame,leg=leg,kind=kind,distance=near,size=size,faded=faded,at=at,radius=radius});
        }
        internal static float Area(float size)=>100*size*size*9/16;   // rough share of the screen, percent

        internal readonly Dictionary<Vector2Int,int> blocks=new Dictionary<Vector2Int,int>();
        internal readonly Dictionary<Vector2Int,int> fabric=new Dictionary<Vector2Int,int>();
        internal readonly Dictionary<object,byte[]> kits=new Dictionary<object,byte[]>();
        internal readonly Dictionary<(Vector2Int,int),int> homes=new Dictionary<(Vector2Int,int),int>();
        internal readonly Dictionary<(Vector2Int,int),int> trees=new Dictionary<(Vector2Int,int),int>();
        internal readonly Dictionary<(Vector2Int,int),int> props=new Dictionary<(Vector2Int,int),int>();
        internal Dictionary<int,Vector3> cars=new Dictionary<int,Vector3>(),carsNow=new Dictionary<int,Vector3>();
        internal List<Vector3> folk=new List<Vector3>(),folkNow=new List<Vector3>();
    }

    public sealed partial class Homecoming {
        // Memory of this process in MB. Figures from different systems are not comparable.
        struct Stream13Mem {
            internal double resident,footprint,reserved,allocated,mono,working;
            internal double Primary=>
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
                footprint;
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                working;
#else
                reserved;
#endif
        }
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
        [DllImport("/usr/lib/libproc.dylib")] static extern int proc_pid_rusage(int pid,int flavor,[Out] byte[] info);
        readonly byte[] stream13Usage=new byte[512];
        int stream13Pid;
#endif
#if UNITY_STANDALONE_WIN
        // Process.WorkingSet64 is 0 under Unity's Mono. PROCESS_MEMORY_COUNTERS, 64 bit: WorkingSetSize at byte 16.
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern int K32GetProcessMemoryInfo(IntPtr process,[Out] byte[] info,int size);
        readonly byte[] hitch17Usage=new byte[72];
#endif
        static string Stream13MemoryMeasure=>
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            "mac process footprint";
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            "windows working set";
#else
            "unity reserved";
#endif
        static bool Stream13MacFootprint=>
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            true;
#else
            false;
#endif
        Stream13Mem Stream13Memory(){
            var m=new Stream13Mem{
                reserved=Profiler.GetTotalReservedMemoryLong()/1048576.0,
                allocated=Profiler.GetTotalAllocatedMemoryLong()/1048576.0,
                mono=Profiler.GetMonoUsedSizeLong()/1048576.0
            };
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            // (resident, physical footprint) of the whole process, graphics allocations included.
            if(stream13Pid==0)stream13Pid=System.Diagnostics.Process.GetCurrentProcess().Id;
            if(proc_pid_rusage(stream13Pid,2,stream13Usage)==0){
                m.resident=BitConverter.ToUInt64(stream13Usage,64)/1048576.0;
                m.footprint=BitConverter.ToUInt64(stream13Usage,72)/1048576.0;
            }
#elif UNITY_STANDALONE_WIN
            if(K32GetProcessMemoryInfo(GetCurrentProcess(),hitch17Usage,hitch17Usage.Length)!=0)
                m.working=BitConverter.ToUInt64(hitch17Usage,16)/1048576.0;
#endif
            return m;
        }

        sealed class Stream13Frame {
            internal int leg,collections,attached,published,folkPops,carPops;
            internal float time,ms,probe,metres;
            internal ulong current,desired,target,nonStreaming;
            internal Vector2 at;
            internal double footprint;
            internal float cpuMain,cpuWait,cpuRender,gpu;
            internal bool focused,resident;
            internal readonly float[] load=new float[Load13.Count];
        }

        // The town route: road centre lines joined, evenly spaced and rounded.
        static readonly Vector2[] StreamStops13={new Vector2(662,-1016),new Vector2(-380,1560),new Vector2(-1155,83),new Vector2(-2689,3491)};
        List<Vector2> Stream13Route(out float[] along,out float[] marks){
            var stops=StreamStops13;
            var line=new List<Vector2>();var ends=new List<int>();
            for(int c=0;c+1<stops.Length;c++){
                var leg=RouteBetween(c==0?player:line[line.Count-1],stops[c+1]);
                Require(leg!=null&&leg.Count>1,"no route for stream probe leg "+c);
                foreach(var p in leg)if(line.Count==0||(p-line[line.Count-1]).sqrMagnitude>.25f)line.Add(p);
                ends.Add(line.Count-1);
            }
            var even=new List<Vector2>();var stopAt=new List<int>();float carry=0;
            for(int i=1;i<line.Count;i++){
                float len=Vector2.Distance(line[i-1],line[i]);
                for(;carry<len;carry+=2)even.Add(Vector2.Lerp(line[i-1],line[i],carry/len));
                carry-=len;
                if(ends.Contains(i))stopAt.Add(even.Count-1);
            }
            var pts=even.ToArray();
            for(int pass=0;pass<8;pass++)for(int i=1;i+1<pts.Length;i++)pts[i]=(pts[i-1]+pts[i]*2+pts[i+1])*.25f;
            along=new float[pts.Length];
            for(int i=1;i<pts.Length;i++)along[i]=along[i-1]+Vector2.Distance(pts[i-1],pts[i]);
            marks=new float[stopAt.Count];
            for(int i=0;i<marks.Length;i++)marks[i]=along[stopAt[i]];
            return new List<Vector2>(pts);
        }
        static Vector2 Stream13At(List<Vector2> pts,float[] along,float s){
            int i=Array.BinarySearch(along,s);
            if(i<0)i=~i;
            if(i<=0)return pts[0];
            if(i>=pts.Count)return pts[pts.Count-1];
            return Vector2.Lerp(pts[i-1],pts[i],Mathf.InverseLerp(along[i-1],along[i],s));
        }

        IEnumerator Stream13Settle(int frames){
            // Allow a complete renderer sweep after the last cell publishes. Do not wait away
            // pending mip loads: moving objects can keep these nonzero even at a fixed camera.
            int quiet=0;
            ulong batch=(ulong)Math.Max(1,QualitySettings.streamingMipmapsRenderersPerFrame);
            for(int i=1;i<=1800;i++){
                yield return null;
                if(Application.isBatchMode)lens.Render();
                quiet=town.Queued==0&&town.Settled13?quiet+1:0;
                if(i>=frames&&quiet>=2&&(!QualitySettings.streamingMipmapsActive||(ulong)(quiet-1)*batch>=Texture.streamingRendererCount))yield break;
            }
            Require(false,"stream settle timed out");
        }

        IEnumerator StreamProbe13(){
            Require(!Valley.Headless,"stream probe needs graphics");
            // Test-only control. Use a separate player launch so the measured run keeps the preset unchanged.
            if(Valley.Has("-streamBaseline"))QualitySettings.streamingMipmapsActive=false;
            testing=true;page=0;crash8Scripted=true;mute=true;
            Directory.CreateDirectory(TestFolder);
            if(auditTarget==null){
                // Same 1920x1080 offscreen target as -offscreenTour; Windows desktop size is not used.
                auditTarget=TestPicture(1920,1080);
                lens.targetTexture=auditTarget;
            }
            Debug.Log($"AMHERST stream camera {lens.pixelWidth}x{lens.pixelHeight} offscreen={(auditTarget!=null?1:0)} folder {TestFolder}");
            // Frame cap, for finding where slow frames come from: -streamNoCap13 none, -streamSync13 as the tour runs.
            bool sync13=Valley.Has("-streamSync13"),still13=Valley.Has("-streamStill13"),blind13=Valley.Has("-streamNoWatch13");
            QualitySettings.vSyncCount=sync13?1:0;Application.targetFrameRate=sync13||Valley.Has("-streamNoCap13")?-1:60;Time.captureDeltaTime=0;
            var timing13=new FrameTiming[1];
            if(!Application.isBatchMode)Debug.LogWarning("AMHERST stream: keep the window focused and the screen awake to avoid throttling");
            clearDay=true;weather=0;rain=0;LightingPreset();Navigate(-1);
            var startMemory=Stream13Memory();
            yield return Stream13Settle(60);

            Require(DistrictOf(player)==Valley.District.Home,"stream must start at Cherry Lane");
            var route=Stream13Route(out var along,out var marks);
            Require(marks.Length==3&&marks[0]>0&&marks[1]>marks[0]&&marks[2]>marks[1],"incomplete stream route");
            float total=along[along.Length-1];
            bool full=Valley.Has("-streamFull");
            var stretches=full?new[]{(0f,total)}:new[]{
                (0f,550f),(marks[0]-275,marks[0]+275),(marks[1]-275,marks[1]+275),(total-550,total)};
            Debug.Log(FormattableString.Invariant($"AMHERST stream route {total:F0} m, stops at {string.Join(" ",marks.Select(m=>m.ToString("F0",CultureInfo.InvariantCulture)))} m, {stretches.Length} stretches{(full?" (full)":"")}, mip limit {QualitySettings.globalTextureMipmapLimit}, quality level {QualitySettings.GetQualityLevel()}, mip streaming {QualitySettings.streamingMipmapsActive}"));

            var watch=new Watch13();
            // Reserve the frame records (including their Load13 arrays) before the capped run.
            int capacity=full&&!still13?Mathf.CeilToInt(total/25*65)+1024:8192;
            var frames=new List<Stream13Frame>(capacity);
            for(int i=0;i<capacity;i++)frames.Add(new Stream13Frame());
            int sampled=0;
            var gfx=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Gfx Used Memory");
            var unity=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Total Used Memory");
            double footStart=0,footPeak=0,residentStart=0,residentPeak=0,gfxPeak=0,unityPeak=0,driverPeak=0;
            double reservedStart=0,reservedPeak=0,allocatedStart=0,allocatedPeak=0,monoStart=0,monoPeak=0,workingStart=0,workingPeak=0;
            var shots=new Stream13Pairs();
            var began=Time.realtimeSinceStartupAsDouble;
            var probeClock=new System.Diagnostics.Stopwatch();
            int collected=GC.CollectionCount(0);
            // WaitForEndOfFrame never returns under -batchmode, which is used to run with no window at all.
            object end=Application.isBatchMode?null:(object)new WaitForEndOfFrame();
            int turns=0;

            // One measured frame: what changed on screen, what was loaded, how long it took.
            void Sample(int leg,Vector2? previous=null){
                // Under -batchmode nothing renders by itself: draw the same picture into the same texture,
                // with no window and nothing to present.
                if(Application.isBatchMode)lens.Render();
                probeClock.Restart();
                if(sampled==frames.Count)frames.Add(new Stream13Frame());
                var f=frames[sampled];
                f.leg=leg;f.time=(float)(Time.realtimeSinceStartupAsDouble-began);f.ms=Time.unscaledDeltaTime*1000;f.at=player;
                f.resident=town.Resident(WorldData.Cell(player));
                if(previous.HasValue)f.metres=Vector2.Distance(previous.Value,player);
                f.current=Texture.currentTextureMemory;f.desired=Texture.desiredTextureMemory;
                f.target=Texture.targetTextureMemory;f.nonStreaming=Texture.nonStreamingTextureMemory;
                for(int k=0;k<Load13.Count;k++)f.load[k]=(float)Load13.Ms[k];
                f.attached=Load13.Calls[Load13.Attach];f.published=Load13.Calls[Load13.FabricPublish];
                Load13.Clear();
                FrameTimingManager.CaptureFrameTimings();
                if(FrameTimingManager.GetLatestTimings(1,timing13)>0){
                    f.cpuMain=(float)timing13[0].cpuMainThreadFrameTime;f.cpuWait=(float)timing13[0].cpuMainThreadPresentWaitTime;
                    f.cpuRender=(float)timing13[0].cpuRenderThreadFrameTime;f.gpu=(float)timing13[0].gpuFrameTime;
                }
                f.focused=Application.isFocused;
                int gc=GC.CollectionCount(0);f.collections=gc-collected;collected=gc;
                watch.frame=sampled;watch.leg=leg;watch.Look(lens);
                int before=watch.pops.Count;
                if(!blind13){
                    town.Watch(watch);
                    Stream13Watch(watch);
                    shots.Frame(auditTarget,lens,watch.pops,before,sampled);
                }
                if(sampled%6==0){
                    var mem=Stream13Memory();
                    f.footprint=mem.Primary;
                    if(footStart==0){
                        footStart=mem.Primary;residentStart=Stream13MacFootprint?mem.resident:mem.Primary;
                        reservedStart=mem.reserved;allocatedStart=mem.allocated;monoStart=mem.mono;workingStart=mem.working;
                    }
                    footPeak=Math.Max(footPeak,mem.Primary);residentPeak=Math.Max(residentPeak,Stream13MacFootprint?mem.resident:mem.Primary);
                    reservedPeak=Math.Max(reservedPeak,mem.reserved);allocatedPeak=Math.Max(allocatedPeak,mem.allocated);
                    monoPeak=Math.Max(monoPeak,mem.mono);workingPeak=Math.Max(workingPeak,mem.working);
                    gfxPeak=Math.Max(gfxPeak,gfx.LastValue/1048576.0);
                    unityPeak=Math.Max(unityPeak,unity.LastValue/1048576.0);
                    driverPeak=Math.Max(driverPeak,Profiler.GetAllocatedMemoryForGraphicsDriver()/1048576.0);
                }
                f.probe=(float)probeClock.Elapsed.TotalMilliseconds;
                sampled++;
            }

            // -streamStill13: 45 s without moving at the start, then 12 s downtown after a jump.
            if(still13){
                var downtown=route[0];
                for(int i=1;i<along.Length;i++)if(along[i]>=marks[0]-60){downtown=route[i];break;}
                for(int leg=0;leg<2;leg++){
                    if(leg==1)Place(downtown,WorldData.Heading(Stream13At(route,along,marks[0]-52)-downtown));
                    else Place(route[0],WorldData.Heading(route[4]-route[0]));
                    yield return Stream13Settle(leg==0?60:150);
                    watch.prime=true;Load13.On=true;Load13.Clear();
                    double from=Time.realtimeSinceStartupAsDouble;int n=0;
                    while(Time.realtimeSinceStartupAsDouble-from<(leg==0?45:12)){
                        speed=0;yield return end;Sample(leg);
                        if(++n==3)watch.prime=false;
                    }
                    Load13.On=false;
                    Debug.Log($"AMHERST stream still {leg} {n} frames");
                }
            }
            for(int leg=0;leg<(still13?0:stretches.Length);leg++){
                float s=Mathf.Max(0,stretches[leg].Item1),stop=Mathf.Min(total,stretches[leg].Item2);
                var a=Stream13At(route,along,s);
                float face=WorldData.Heading(Stream13At(route,along,s+8)-a);
                Place(a,face);
                yield return Stream13Settle(150);
                speed=25;
                float lastFace=face,swung=0;
                watch.prime=true;
                Load13.On=true;Load13.Clear();
                int n=0;
                while(s<stop){
                    s=Mathf.Min(stop,s+25*Mathf.Min(Time.unscaledDeltaTime,.05f));
                    var p=Stream13At(route,along,s);
                    var to=Stream13At(route,along,s+7)-p;
                    if(to.sqrMagnitude>.1f)face=WorldData.Heading(to);
                    player=p;heading=face;bodyAngle=face;speed=25;gaze=pitch=0;
                    // A sharp turn: more than 60 degrees of heading inside a short stretch.
                    swung=swung*.985f+Mathf.Abs(Angle(lastFace,face));lastFace=face;
                    if(swung>1.05f){turns++;swung=0;}
                    yield return end;
                    Sample(leg,a);a=player;
                    if(++n==3)watch.prime=false;
                }
                Load13.On=false;speed=0;
                Debug.Log(FormattableString.Invariant($"AMHERST stream stretch {leg} {s-stretches[leg].Item1:F0} m, {n} frames"));
            }

            // On foot downtown: stand, look back over the shoulder, look ahead again.
            if(!still13){
                var spot=route[0];float face=0;
                for(int i=1;i<along.Length;i++)if(along[i]>=marks[0]-60){spot=route[i];face=WorldData.Heading(route[Mathf.Min(route.Count-1,i+4)]-route[i]);break;}
                Place(spot,face);
                yield return Settle(12);
                ToggleCar();
                yield return Stream13Settle(180);
                int leg=stretches.Length;
                watch.prime=true;Load13.On=true;Load13.Clear();
                float t=0,from=heading;int n=0;
                while(t<7){
                    t+=Mathf.Min(Time.unscaledDeltaTime,.05f);
                    float turned=t<1?0:t<2.5f?Mathf.SmoothStep(0,1,(t-1)/1.5f):t<4.5f?1:t<6?1-Mathf.SmoothStep(0,1,(t-4.5f)/1.5f):0;
                    heading=from+Mathf.PI*turned;gaze=0;
                    yield return end;
                    Sample(leg);
                    if(++n==3)watch.prime=false;
                }
                Load13.On=false;
                Debug.Log($"AMHERST stream foot turn {n} frames, walking {walking}");
            }
            var endMemory=Stream13Memory();
            yield return null;
            frames.RemoveRange(sampled,frames.Count-sampled);
            Stream13Report(frames,watch,turns,still13?"still":full?"full":"stretches",total);
            Stream13MemoryReport(startMemory,endMemory,footStart,footPeak,residentStart,residentPeak,reservedStart,reservedPeak,allocatedStart,allocatedPeak,monoStart,monoPeak,workingStart,workingPeak,unityPeak,gfxPeak,driverPeak);
            gfx.Dispose();unity.Dispose();
            Stream13Textures();
            shots.Save(TestFolder);
            if(!still13)yield return Stream13Checkpoints(StreamStops13,frames,stretches.Length,end);
            Application.targetFrameRate=-1;
            Debug.Log("AMHERST stream probe done");
        }

        // Moving people and cars, street furniture: what Neighborhood does not own.
        void Stream13Watch(Watch13 w){
            var eye=w.Eye;
            w.carsNow.Clear();
            for(int i=0;i<Valley.CarCount;i++){
                var car=Valley.Cars[i];
                if((car.pos-eye).sqrMagnitude>210*210)continue;
                w.carsNow[car.id]=car.pos+Vector3.up*.8f;
                if(!w.cars.ContainsKey(car.id)&&(car.pos-eye).sqrMagnitude<195*195)w.Note("car-appear",car.pos+Vector3.up*.8f,2.4f);
            }
            foreach(var old in w.cars)if(!w.carsNow.ContainsKey(old.Key)&&(old.Value-eye).sqrMagnitude<195*195)w.Note("car-vanish",old.Value,2.4f);
            (w.cars,w.carsNow)=(w.carsNow,w.cars);
            w.folkNow.Clear();
            for(int i=0;i<Valley.WalkerCount;i++){
                var at=Valley.Walkers[i].pos;
                if((at-eye).sqrMagnitude>135*135)continue;   // the townsfolk draw range
                at+=Vector3.up*.9f;
                w.folkNow.Add(at);
                bool seen=false;
                foreach(var old in w.folk)if((old-at).sqrMagnitude<4){seen=true;break;}
                if(!seen)w.Note("walker-appear",at,.9f);
            }
            foreach(var old in w.folk){
                if((old-eye).sqrMagnitude>130*130)continue;
                bool seen=false;
                foreach(var at in w.folkNow)if((old-at).sqrMagnitude<4){seen=true;break;}
                if(!seen)w.Note("walker-vanish",old,.9f);
            }
            (w.folk,w.folkNow)=(w.folkNow,w.folk);
            kerbside?.field.Watch13(eye,Watch13.Within,Valley.Quality,(cell,i,state,at,radius)=>{
                var key=(cell,i);
                w.props.TryGetValue(key,out int was);
                if(state==was)return;
                w.props[key]=state;
                w.Note(was==0?"prop-appear":state==0?"prop-vanish":"prop-lod",at,radius);
            });
        }

        // The five frames with the most screen changing at once (trees apart: they have their own owner).
        sealed class Stream13Pairs {
            const int Keep=5;
            RenderTexture last;
            internal readonly List<(float score,int frame,RenderTexture before,RenderTexture after,string what,Vector3[] boxes)> best=
                new List<(float,int,RenderTexture,RenderTexture,string,Vector3[])>();
            static RenderTexture Copy(RenderTexture from,RenderTexture into){
                if(into==null)into=new RenderTexture(960,540,0,RenderTextureFormat.ARGB32);
                Graphics.Blit(from,into);
                return into;
            }
            internal void Frame(RenderTexture screen,Camera cam,List<Pop13> pops,int from,int frame){
                float score=0;
                for(int i=from;i<pops.Count;i++){
                    var p=pops[i];
                    if(p.faded||p.kind.StartsWith("tree")||p.kind=="ground-page")continue;
                    score+=Watch13.Area(p.size)*(p.kind.EndsWith("lod")?.25f:1);
                }
                if(score>0&&last!=null&&(best.Count<Keep||score>best[best.Count-1].score)&&!best.Any(b=>Mathf.Abs(b.frame-frame)<30&&b.score>=score)){
                    var here=pops.Skip(from).Where(p=>!p.kind.StartsWith("tree")&&p.kind!="ground-page").OrderByDescending(p=>p.size).ToList();
                    var boxes=new List<Vector3>();
                    foreach(var p in here.Take(6)){
                        var v=cam.WorldToViewportPoint(p.at);
                        if(v.z>0)boxes.Add(new Vector3(v.x,v.y,p.size*.5f));
                    }
                    var what=string.Join(", ",here.GroupBy(p=>p.kind).Select(g=>FormattableString.Invariant($"{g.Count()} {g.Key} from {g.Min(p=>p.distance):F0} m")));
                    best.RemoveAll(b=>Mathf.Abs(b.frame-frame)<30);
                    best.Add((score,frame,Copy(last,null),Copy(screen,null),what,boxes.ToArray()));
                    best.Sort((a,b)=>b.score.CompareTo(a.score));
                    while(best.Count>Keep)best.RemoveAt(best.Count-1);
                }
                last=Copy(screen,last);
            }
            internal void Save(string folder){
                var read=new Texture2D(960,540,TextureFormat.RGB24,false);
                var old=RenderTexture.active;
                for(int i=0;i<best.Count;i++){
                    var b=best[i];
                    foreach(var (rt,name) in new[]{(b.before,"before"),(b.after,"after")}){
                        RenderTexture.active=rt;
                        read.ReadPixels(new Rect(0,0,960,540),0,0);
                        File.WriteAllBytes(Path.Combine(folder,$"pop{i+1}_{name}.png"),read.EncodeToPNG());
                        // The same with the changed things boxed.
                        foreach(var box in b.boxes){
                            int cx=(int)(box.x*960),cy=(int)(box.y*540),r=Mathf.Clamp((int)(box.z*540),6,260);
                            for(int k=-r;k<=r;k++)foreach(var (x,y) in new[]{(cx+k,cy-r),(cx+k,cy+r),(cx-r,cy+k),(cx+r,cy+k)})
                                if(x>=0&&y>=0&&x<960&&y<540)read.SetPixel(x,y,Color.magenta);
                        }
                        File.WriteAllBytes(Path.Combine(folder,$"pop{i+1}_{name}_marked.png"),read.EncodeToPNG());
                    }
                    Debug.Log(FormattableString.Invariant($"AMHERST stream pair pop{i+1} frame {b.frame} screen area {b.score:F1}%: {b.what}"));
                }
                RenderTexture.active=old;
                UnityEngine.Object.Destroy(read);
            }
        }

        void Stream13MemoryReport(Stream13Mem startMemory,Stream13Mem endMemory,double footStart,double footPeak,double residentStart,double residentPeak,
            double reservedStart,double reservedPeak,double allocatedStart,double allocatedPeak,double monoStart,double monoPeak,
            double workingStart,double workingPeak,double unityPeak,double gfxPeak,double driverPeak){
            if(Stream13MacFootprint){
                // Same wording as the Mac gate: process footprint and resident size from libproc.
                Debug.Log(FormattableString.Invariant($"AMHERST stream memory MB process footprint start {footStart:F0} peak {footPeak:F0} end {endMemory.footprint:F0} (before settle {startMemory.footprint:F0}), resident start {residentStart:F0} peak {residentPeak:F0} end {endMemory.resident:F0}"));
            }else{
                Debug.Log("AMHERST stream memory gate: mac process footprint limits not applied; printed measures are not the mac footprint");
            }
            Debug.Log(FormattableString.Invariant($"AMHERST stream memory MB measure unity reserved start {reservedStart:F0} peak {reservedPeak:F0} end {endMemory.reserved:F0} (before settle {startMemory.reserved:F0})"));
            Debug.Log(FormattableString.Invariant($"AMHERST stream memory MB measure unity allocated start {allocatedStart:F0} peak {allocatedPeak:F0} end {endMemory.allocated:F0} (before settle {startMemory.allocated:F0})"));
            Debug.Log(FormattableString.Invariant($"AMHERST stream memory MB measure mono used start {monoStart:F0} peak {monoPeak:F0} end {endMemory.mono:F0} (before settle {startMemory.mono:F0})"));
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            Debug.Log(FormattableString.Invariant($"AMHERST stream memory MB measure windows working set start {workingStart:F0} peak {workingPeak:F0} end {endMemory.working:F0} (before settle {startMemory.working:F0})"));
#endif
            Debug.Log(FormattableString.Invariant($"AMHERST stream memory MB peak Unity total used {unityPeak:F0}, Gfx used {gfxPeak:F0}, graphics driver {driverPeak:F0}"));
            Debug.Log(FormattableString.Invariant($"AMHERST stream memory comparable MB unity allocated peak {allocatedPeak:F0}, unity reserved peak {reservedPeak:F0}, mono used peak {monoPeak:F0}, Unity total used peak {unityPeak:F0}, Gfx used peak {gfxPeak:F0}, graphics driver peak {driverPeak:F0}"));
        }

        void Stream13Report(List<Stream13Frame> frames,Watch13 watch,int turns,string mode,float total){
            var inv=CultureInfo.InvariantCulture;
            int n=frames.Count;
            // A frame's duration is read one frame later.
            var ms=new float[n];var work=new float[n];
            for(int i=0;i<n;i++){
                bool next=i+1<n&&frames[i+1].leg==frames[i].leg;
                ms[i]=next?frames[i+1].ms:frames[i].ms;
                work[i]=Mathf.Max(1000f/60,ms[i]-frames[i].probe);
            }
            bool Timed(int i)=>i>0&&i+1<n&&frames[i-1].leg==frames[i].leg&&frames[i+1].leg==frames[i].leg;
            var usable=Enumerable.Range(0,n).Where(Timed).ToList();
            Require(usable.Count>0,"no timed stream frames");
            var sorted=usable.Select(i=>ms[i]).OrderBy(v=>v).ToList();
            float Pct(List<float> v,float q)=>v[Mathf.Min(v.Count-1,(int)(v.Count*q))];
            var lean=usable.Select(i=>work[i]).OrderBy(v=>v).ToList();
            Debug.Log(string.Format(inv,"AMHERST stream frames {0}: median {1:F1} ms, p99 {2:F1}, worst {3:F1}; over 25 ms {4}, over 33.4 ms {5} (less the probe's own time: p99 {6:F1}, worst {7:F1}, over 25 ms {8}); probe mean {9:F2} ms; sharp turns {10}, p95 {11:F1} ms",
                usable.Count,Pct(sorted,.5f),Pct(sorted,.99f),sorted[sorted.Count-1],usable.Count(i=>ms[i]>25),usable.Count(i=>ms[i]>33.4f),
                Pct(lean,.99f),lean[lean.Count-1],usable.Count(i=>work[i]>25),frames.Average(f=>f.probe),turns,Pct(sorted,.95f)));
            using(var o=new StreamWriter(Path.Combine(TestFolder,"stream_summary.csv"))){
                o.WriteLine("mode,route_m,driven_m,resident_m,samples,timed,p50_ms,p95_ms,p99_ms,over_25_ms,over_33_4_ms,over_50_ms,over_100_ms,peak_current_bytes,peak_desired_bytes,peak_target_bytes,peak_non_streaming_bytes,streaming,budget_mb,mip_limit,quality,detail,fps_cap,vsync,watch,batch");
                o.Write(FormattableString.Invariant($"{mode},{total:F2},{frames.Sum(f=>(double)f.metres):F2},{frames.Where(f=>f.resident).Sum(f=>(double)f.metres):F2},"));
                o.Write(FormattableString.Invariant($"{n},{usable.Count},{Pct(sorted,.5f):F3},{Pct(sorted,.95f):F3},{Pct(sorted,.99f):F3},"));
                o.Write(FormattableString.Invariant($"{sorted.Count(v=>v>25)},{sorted.Count(v=>v>33.4f)},{sorted.Count(v=>v>50)},{sorted.Count(v=>v>100)},"));
                o.Write(FormattableString.Invariant($"{frames.Max(f=>f.current)},{frames.Max(f=>f.desired)},{frames.Max(f=>f.target)},{frames.Max(f=>f.nonStreaming)},"));
                o.Write(FormattableString.Invariant($"{QualitySettings.streamingMipmapsActive},{QualitySettings.streamingMipmapsMemoryBudget},{QualitySettings.globalTextureMipmapLimit},{QualitySettings.GetQualityLevel()},"));
                o.WriteLine(FormattableString.Invariant($"{Valley.Quality},{Application.targetFrameRate},{QualitySettings.vSyncCount},{!Valley.Has("-streamNoWatch13")},{Application.isBatchMode}"));
            }
            // One parseable line per hitch. Load13 is the project's Stopwatch timer for our own steps.
            foreach(int i in usable){
                if(ms[i]<=25)continue;
                var steps=new StringBuilder();
                for(int k=0;k<Load13.Count;k++){
                    float v=frames[i].load[k];
                    if(v<=0)continue;
                    if(steps.Length>0)steps.Append(' ');
                    steps.Append(Load13.Names[k]).Append('=').Append(v.ToString("F2",inv));
                }
                Debug.Log(string.Format(inv,"AMHERST stream hitch frame={0} ms={1:F2} at={2:F1},{3:F1} probe={4:F2} gc={5}{6}{7}",
                    i,ms[i],frames[i].at.x,frames[i].at.y,frames[i].probe,frames[i].collections,steps.Length>0?" ":"",steps));
            }
            // What was being loaded in the slow frames (that frame and the one before it).
            var blame=new Dictionary<string,int>();
            foreach(int i in usable.Where(i=>work[i]>25).OrderByDescending(i=>work[i])){
                var parts=new List<(float,string)>();
                for(int k=0;k<Load13.Count;k++){
                    if(k==Load13.Stream||k==Load13.Draw||k==Load13.Tick||k==Load13.Late||k==Load13.Ring)continue;
                    float v=Mathf.Max(frames[i].load[k],frames[i-1].load[k]);
                    if(v>.5f)parts.Add((v,Load13.Names[k]));
                }
                string key=parts.Count==0?"nothing loading":parts.OrderByDescending(p=>p.Item1).First().Item2;
                if(frames[i].collections>0)key="gc";
                blame[key]=blame.TryGetValue(key,out int c)?c+1:1;
            }
            Debug.Log("AMHERST stream slow frames by biggest load in them: "+(blame.Count==0?"none":string.Join(", ",blame.OrderByDescending(b=>b.Value).Select(b=>$"{b.Key} {b.Value}"))));
            foreach(int i in usable.OrderByDescending(i=>work[i]).Take(5)){
                var parts=new List<string>();
                for(int k=0;k<Load13.Count;k++)if(frames[i].load[k]>1)parts.Add(string.Format(inv,"{0} {1:F1}",Load13.Names[k],frames[i].load[k]));
                Debug.Log(string.Format(inv,"AMHERST stream slow frame {0} {1:F1} ms (probe {2:F1}) leg {3} at {4:F0},{5:F0} attached {6} published {7} gc {8}: {9}",
                    i,ms[i],frames[i].probe,frames[i].leg,frames[i].at.x,frames[i].at.y,frames[i].attached,frames[i].published,frames[i].collections,string.Join(", ",parts)));
            }
            for(int k=0;k<Load13.Count;k++){
                var v=usable.Select(i=>frames[i].load[k]).OrderBy(x=>x).ToList();
                if(v[v.Count-1]<=0)continue;
                Debug.Log(string.Format(inv,"AMHERST stream load {0}: total {1:F0} ms, p99 {2:F2}, worst {3:F2} ms, frames over 2 ms {4}",
                    Load13.Names[k],v.Sum(),Pct(v,.99f),v[v.Count-1],v.Count(x=>x>2)));
            }
            foreach(var g in watch.pops.GroupBy(p=>p.kind).OrderByDescending(g=>g.Sum(p=>Watch13.Area(p.size)))){
                var d=g.Select(p=>p.distance).OrderBy(x=>x).ToList();
                Debug.Log(string.Format(inv,"AMHERST stream pop {0}: {1} inside 200 m on screen, {2} in one frame, screen area in one frame {3:F0}%, largest {4:F0}% of screen height, distance median {5:F0} m nearest {6:F0} m",
                    g.Key,g.Count(),g.Count(p=>!p.faded),g.Where(p=>!p.faded).Sum(p=>Watch13.Area(p.size)),g.Max(p=>p.size)*100,Pct(d,.5f),d[0]));
            }
            bool Mine(Pop13 p)=>!p.kind.StartsWith("tree")&&p.kind!="ground-page";
            var hard=watch.pops.Where(p=>!p.faded&&Mine(p)).ToList();
            Debug.Log(string.Format(inv,"AMHERST stream pop total (trees and ground page apart): {0} one-frame changes, area {1:F0}%, {2} beyond 2% of screen height, worst single frame {3:F1}%",
                hard.Count,hard.Sum(p=>Watch13.Area(p.size)),hard.Count(p=>p.size>.02f),
                hard.Count==0?0:hard.GroupBy(p=>p.frame).Max(g=>g.Sum(p=>Watch13.Area(p.size)))));
            Debug.Log("AMHERST stream csv footprint_mb measure "+Stream13MemoryMeasure);
            using(var o=new StreamWriter(Path.Combine(TestFolder,"stream_frames.csv"))){
                o.WriteLine("frame,leg,time,ms,probe_ms,east,south,collections,attached,published,footprint_mb,cpu_main,cpu_present_wait,cpu_render,gpu,focused,"+string.Join(",",Load13.Names)+",timed,step_m,resident,current_bytes,desired_bytes,target_bytes,non_streaming_bytes");
                for(int i=0;i<n;i++){
                    var f=frames[i];
                    var line=new StringBuilder(string.Format(inv,"{0},{1},{2:F2},{3:R},{4:F2},{5:F1},{6:F1},{7},{8},{9},{10:F0}",i,f.leg,f.time,ms[i],f.probe,f.at.x,f.at.y,f.collections,f.attached,f.published,f.footprint));
                    line.Append(string.Format(inv,",{0:F2},{1:F2},{2:F2},{3:F2},{4}",f.cpuMain,f.cpuWait,f.cpuRender,f.gpu,f.focused?1:0));
                    for(int k=0;k<Load13.Count;k++)line.Append(',').Append(f.load[k].ToString("F2",inv));
                    line.Append(FormattableString.Invariant($",{(Timed(i)?1:0)},{f.metres:F4},{(f.resident?1:0)},{f.current},{f.desired},{f.target},{f.nonStreaming}"));
                    o.WriteLine(line.ToString());
                }
            }
            using(var o=new StreamWriter(Path.Combine(TestFolder,"stream_pops.csv"))){
                o.WriteLine("frame,leg,kind,distance_m,screen_height,faded,x,y,z");
                foreach(var p in watch.pops)o.WriteLine(string.Format(inv,"{0},{1},{2},{3:F1},{4:F4},{5},{6:F1},{7:F1},{8:F1}",p.frame,p.leg,p.kind,p.distance,p.size,p.faded?1:0,p.at.x,p.at.y,p.at.z));
            }
        }

        // Revisit fixed road pins after all timing. Report how close the drive itself came,
        // excluding jumps, the foot turn and these stationary visits.
        IEnumerator Stream13Checkpoints(Vector2[] stops,List<Stream13Frame> frames,int legs,object end){
            using var o=new StreamWriter(Path.Combine(TestFolder,"stream_checkpoints.csv"));
            o.WriteLine("site,drive_nearest_resident_m,eye_x,eye_y,eye_z,forward_x,forward_y,forward_z,fov,hour,weather,current_bytes,desired_bytes,target_bytes,non_streaming_bytes,streaming_textures,checked,unknown,misses,worst_mip_gap,pending,loading,uploads_since_start");
            void Record(string site,string nearest){
                int valid=0,unknown=0,misses=0,worst=0;
                void Check(int loaded,int desired,int levels){
                    if(loaded<0||desired<0||loaded>=levels||desired>=levels){unknown++;return;}
                    valid++;
                    if(loaded>desired){misses++;worst=Math.Max(worst,loaded-desired);}
                }
                // A disabled streamer has no observations. A coarser loaded level is a miss
                // against pre-budget demand, even if Unity has reached its budgeted target.
                if(QualitySettings.streamingMipmapsActive)foreach(var t in Resources.FindObjectsOfTypeAll<Texture>()){
                    if(t is Texture2D a&&a.streamingMipmaps)Check(a.loadedMipmapLevel,a.desiredMipmapLevel,a.mipmapCount);
                    if(t is Cubemap b&&b.streamingMipmaps)Check(b.loadedMipmapLevel,b.desiredMipmapLevel,b.mipmapCount);
                }
                var eye=lens.transform.position;var d=lens.transform.forward;
                o.Write(FormattableString.Invariant($"{site},{nearest},{eye.x:F4},{eye.y:F4},{eye.z:F4},{d.x:F6},{d.y:F6},{d.z:F6},{lens.fieldOfView},{Valley.Hour},{Valley.Weather},"));
                o.Write(FormattableString.Invariant($"{Texture.currentTextureMemory},{Texture.desiredTextureMemory},{Texture.targetTextureMemory},{Texture.nonStreamingTextureMemory},"));
                o.Write(FormattableString.Invariant($"{Texture.streamingTextureCount},{valid},{unknown},{(valid>0?(int?)misses:null)},{(valid>0?(int?)worst:null)},"));
                o.WriteLine(FormattableString.Invariant($"{Texture.streamingTexturePendingLoadCount},{Texture.streamingTextureLoadingCount},{Texture.streamingMipmapUploadCount}"));
            }
            IEnumerator Detail(string site,Vector3 eye,Vector3 aim,float fov){
                HoldCamera(eye,aim,fov);
                yield return Stream13Settle(60);
                if(!Application.isBatchMode)yield return end;
                Require((lens.transform.position-eye).sqrMagnitude<.001f&&Mathf.Abs(lens.fieldOfView-fov)<.01f&&
                    Vector3.Dot(lens.transform.forward,(aim-eye).normalized)>.9999f,"stream camera "+site);
                Record(site,"");
                var image=CaptureView();
                try{
                    Require(image&&image.width==1920&&image.height==1080,"stream picture "+site);
                    float lo=1,hi=0;
                    for(int y=8;y<image.height;y+=24)for(int x=8;x<image.width;x+=24){
                        float l=image.GetPixel(x,y).grayscale;
                        lo=Mathf.Min(lo,l);hi=Mathf.Max(hi,l);
                    }
                    Require(hi-lo>.03f,"empty stream picture "+site);
                    File.WriteAllBytes(Path.Combine(TestFolder,"stream_"+site+".png"),image.EncodeToPNG());
                    if(site=="shop_sign"){
                        // White lettering on the green panel. Count distinct bright strokes across
                        // the centre of the line, so an empty facade or occluder fails the capture.
                        int strokes=0;
                        bool ink=false;
                        for(int x=430;x<1120;x+=2){
                            bool bright=image.GetPixel(x,455).grayscale>.15f;
                            if(bright&&!ink)strokes++;
                            ink=bright;
                        }
                        Require(strokes>=10,"North Pleasant sign illegible, strokes "+strokes);
                    }
                }finally{Destroy(image);ReleaseCamera();}
            }
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            string[] names={"cherry_lane","downtown","umass","hampshire_mall"};
            for(int i=0;i<stops.Length;i++){
                var pin=data.Pin(stops[i],names[i]);
                var closest=frames.Where(f=>f.leg<legs&&f.resident).OrderBy(f=>(f.at-stops[i]).sqrMagnitude).FirstOrDefault();
                Require(closest!=null&&DistrictOf(closest.at)==DistrictOf(stops[i]),"stream missed "+names[i]);
                float nearest=Vector2.Distance(closest.at,stops[i]);
                Place(pin.position,pin.heading);
                yield return Stream13Settle(60);
                Require(town.Resident(WorldData.Cell(pin.position)),"stream cell "+names[i]);
                Record(names[i],nearest.ToString("F2",CultureInfo.InvariantCulture));
            }

            // Antonio's belongs to the street mesh (PizzaFront), outside the fabric lighting registry.
            // Keep the same surveyed framing in both runs so a different shop cannot pass by proximity.
            var shop=new Vector2(-387.21f,1532.7f);
            var street=new Vector2(-392.6f,1532.65f);
            Place(street-(shop-street).normalized*5,Mathf.Atan2(street.x-shop.x,shop.y-street.y));
            yield return Stream13Settle(60);
            Require(town.Resident(PizzaFront.Cell),"North Pleasant street mesh missing");
            yield return Detail("shop_sign",data.World(street,3.2f),data.World(shop,3.99f),44);

            // Day155Probe's surveyed white stripe, asphalt and shoulder.
            var at=new Vector2(83,-2145);
            Place(at,0);
            var road=town.Street(at);
            var along=WorldData.Direction(road.heading);
            var side=new Vector2(-along.y,along.x);
            if(Vector2.Dot(side,at-road.point)<0)side=-side;
            var eye=at-along*3-side*.85f;
            Place(eye-(at-eye).normalized*5,road.heading);
            yield return Detail("lane_paint",data.World(eye,1.62f),data.World(at,.03f),51);
        }

        // What the textures in memory are, for the question of what mip streaming could reach.
        void Stream13Textures(){
            var sums=new Dictionary<string,double>();
            using(var o=new StreamWriter(Path.Combine(TestFolder,"stream_textures.csv"))){
                o.WriteLine("name,class,width,height,depth,mips,format,streaming,mb");
                foreach(var t in Resources.FindObjectsOfTypeAll<Texture>()){
                    int depth=1,mips=t.mipmapCount;string kind;
                    double bytes;
                    if(t is RenderTexture rt){
                        kind="render target";depth=Mathf.Max(1,rt.volumeDepth);
                        bytes=rt.graphicsFormat==GraphicsFormat.None?0:GraphicsFormatUtility.ComputeMipmapSize(rt.width,rt.height,rt.graphicsFormat);
                        if(rt.useMipMap)bytes*=4.0/3;
                        bytes=(bytes*depth+(rt.depth>0?rt.width*(double)rt.height*4:0))*Mathf.Max(1,rt.antiAliasing);
                        if(!rt.IsCreated())bytes=0;
                    }else{
                        int faces=t is Cubemap||t is CubemapArray?6:1;
                        if(t is Texture2DArray a){depth=a.depth;kind="array";}
                        else if(t is Texture3D v){depth=v.depth;kind="3d";}
                        else if(t is Cubemap||t is CubemapArray)kind="cube";
                        else kind="2d";
                        bytes=0;
                        for(int m=0;m<mips;m++)bytes+=GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(1,t.width>>m),Mathf.Max(1,t.height>>m),t.graphicsFormat);
                        bytes*=depth*faces;
                        if(t.isReadable)bytes*=2;
                    }
                    bool streams=t is Texture2D two&&two.streamingMipmaps;
                    sums[kind]=(sums.TryGetValue(kind,out double s)?s:0)+bytes/1048576;
                    if(t is Texture2D&&t.isReadable)sums["2d readable"]=(sums.TryGetValue("2d readable",out double r)?r:0)+bytes/1048576;
                    o.WriteLine(FormattableString.Invariant($"\"{t.name}\",{kind},{t.width},{t.height},{depth},{mips},{t.graphicsFormat},{(streams?1:0)},{bytes/1048576:F2}"));
                }
            }
            Debug.Log("AMHERST stream textures MB (estimate): "+string.Join(", ",sums.OrderByDescending(s=>s.Value).Select(s=>FormattableString.Invariant($"{s.Key} {s.Value:F0}"))));
        }
    }

    public sealed partial class Neighborhood {
        // Nothing still being read or published for the record-built town.
        internal bool Settled13=>fabric==null||fabricPending==0&&fabricDone.IsEmpty;
        internal void Watch(Watch13 w){
            var eye=w.Eye;
            var home=new Vector2Int(Mathf.FloorToInt(eye.x/144),Mathf.FloorToInt(-eye.z/144));
            foreach(var pair in active){
                var b=pair.Value;
                const int state=1;
                w.blocks.TryGetValue(pair.Key,out int was);
                if(state!=was){
                    var centre=Data.World(WorldData.Origin(pair.Key)+Vector2.one*72);
                    var near=b.bounds;near.center=new Vector3(near.center.x,centre.y,near.center.z);near.size=new Vector3(144,1,144);
                    float gap=Mathf.Sqrt(near.SqrDistance(eye));
                    var closest=near.ClosestPoint(eye);
                    if(gap<Watch13.Within){
                        if(was==0)w.Note("tile-appear",closest,20);
                        // A ground page seen at a slant: a thin band, sized as a 6 m patch at its near edge.
                        else if(state==2)w.Note("ground-page",closest,3);
                    }
                    w.blocks[pair.Key]=state;
                }
                var grove=b.grove;
                for(int i=0;i<grove.Count;i++){
                    var tree=grove[i];var m=tree.pose;
                    float dx=m.m03-eye.x,dy=m.m13-eye.y,dz=m.m23-eye.z,d=dx*dx+dy*dy+dz*dz;
                    if(d>210*210)continue;
                    int tier=tree.brushRange>0?d<tree.brushRange*tree.brushRange?1:0:d<tree.close2?3:d<tree.middle2?2:1;
                    var key=(pair.Key,i);
                    bool known=w.trees.TryGetValue(key,out int old);
                    if(known&&tier==old)continue;
                    w.trees[key]=tier;
                    if(known)w.Note(tree.brushRange>0?old==0?"tree-shrub-appear":"tree-shrub-vanish":"tree-lod",
                        new Vector3(m.m03,m.m13+(tree.brushRange>0?.6f:4),m.m23),tree.brushRange>0?.8f:5);
                }
            }
            if(fabric!=null){
                for(int j=-3;j<=3;j++)for(int i=-3;i<=3;i++){
                    var key=home+new Vector2Int(i,j);
                    if(!fabric.cells.TryGetValue(key,out var cell))continue;
                    fabricLive.TryGetValue(key,out var live);
                    int state=live==null?0:live.near!=null&&live.near.activeSelf?2:live.far!=null&&live.far.activeSelf?1:0;
                    w.fabric.TryGetValue(key,out int was);
                    if(state!=was){
                        w.fabric[key]=state;
                        string kind=was==0?state==2?"fabric-appear":"fabric-appear-far":state==0?"fabric-vanish":state==2?"fabric-detail-up":"fabric-detail-down";
                        bool faded=Faded13(key);
                        for(int b=cell.first;b<cell.first+cell.count;b++){
                            var building=fabric.buildings[b];
                            var mid=(building.lo+building.hi)*.5f;
                            float ground=float.IsNaN(building.datum)?Data.Height(mid):building.datum;
                            w.Note(kind,new Vector3(mid.x,ground+4,-mid.y),Mathf.Clamp((building.hi-building.lo).magnitude*.5f,5,60),faded);
                        }
                    }
                    if(live==null||live.groups==null)continue;
                    float near2=live.bounds.SqrDistance(eye);
                    foreach(var group in live.groups){
                        var kit=fabric.kits[group.kit];
                        float range=FabricRange13(kit),full=FabricFull13(kit);
                        var poses=group.poses;
                        bool known=w.kits.TryGetValue(group,out var states);
                        if(!known){
                            if(!live.nearShown||near2>range*range)continue;
                            w.kits[group]=states=new byte[poses.Length];
                        }
                        float radius=.5f*Mathf.Max(kit.width,kit.height,.6f);
                        bool cellShown=live.nearShown&&near2<=range*range;
                        for(int p=0;p<poses.Length;p++){
                            byte now=0;
                            if(cellShown){
                                float dx=poses[p].m03-eye.x,dy=poses[p].m13-eye.y,dz=poses[p].m23-eye.z,d2=dx*dx+dy*dy+dz*dz;
                                if(d2<=range*range){
                                    int lod=d2<full*full?0:1;
                                    // Not built yet counts as absent once it is in front of the player.
                                    if(kit.Batch(group.scheme,group.lit,lod)!=null)now=(byte)(lod+1);
                                }
                            }
                            if(now==states[p])continue;
                            w.Note(states[p]==0?"kit-appear":now==0?"kit-vanish":"kit-lod",(Vector3)poses[p].GetColumn(3),radius,KitFaded13(kit,poses[p],eye));
                            states[p]=now;
                        }
                    }
                }
            }
            foreach(var pair in streetHomes){
                if(Mathf.Abs(pair.Key.x-home.x)>2||Mathf.Abs(pair.Key.y-home.y)>2)continue;
                var sites=pair.Value.sites;
                for(int i=0;i<sites.Count;i++){
                    var site=sites[i];
                    if(site.custom&&cherry.activeSelf)continue;
                    var m=site.matrix;
                    float dx=m.m03-eye.x,dy=m.m13-eye.y,dz=m.m23-eye.z;
                    int state=dx*dx+dy*dy+dz*dz<site.radius2*gfx15Near*gfx15Near?2:1;
                    var key=(pair.Key,i);
                    bool known=w.homes.TryGetValue(key,out int was);
                    if(known&&was==state)continue;
                    w.homes[key]=state;
                    if(known)w.Note("house-lod",site.center,site.reach*.7f);
                }
            }
        }
        bool Faded13(Vector2Int key)=>false;
        bool KitFaded13(FabricKit kit,in Matrix4x4 pose,Vector3 eye)=>false;
    }
}
#endif
