#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.LowLevel;

// -popin21Probe (with -amherstTest -detail, add -batchmode for steady frame times): what appears, vanishes or changes its
// form in view, and how far away, on a fixed route at 50 and 110 km/h. It reuses the watchers of -streamProbe
// (Watch13, Neighborhood.Watch, Stream13Watch), so it sees the street cells, Fabric houses and kit pieces, tree and
// shrub levels of the generated groves, street props, cars and walkers inside 200 m.
//   -popinSpeeds 13.9,30.6   speeds in m/s (default both)
//   -popinLegs 0,1,2,3       stretches of the stream route: 0 Cherry Lane, 1 downtown, 2 the campus, 3 the outer road
//   -popinStrip              one picture every 5 m along the downtown stretch (popin_strip_NNN.png, 960x540)
//   -popinTag name           file name tag, so that before and after runs sit side by side
//   -measure32 instead of -popin21Probe keeps growing watcher tables and PNG captures out of timings.
//   -measure32 -popinLegs 4 -popinSpeeds 28   residential approach, park, get out, get in, cross downtown
// Writes popin_<tag>.csv (every pop), popin_<tag>_summary.csv (per kind) and prints "AMHERST popin" lines.
// What this does not see: objects drawn in batches by their own code (grass, the far instanced trees, the far Fabric shells beyond
// 200 m, parked cars, lamps, skyline); those are listed from the code in the report, not measured.
namespace Amherst {
    // Drive samples refer to the preceding Unity frame. Squares measure between camera yields.
    sealed partial class Hitch36 : ResourcesAPI, IDisposable {
        internal static Hitch36 Current;
        readonly PlayerLoopSystem original;
        readonly ResourcesAPI previousAPI=ResourcesAPI.overrideAPI;
        readonly HashSet<Vector2Int> tiles=new(2048);
        readonly HashSet<int> vehicles=new(128);
        readonly HashSet<string> rooms=new(32),sounds=new(256);
        readonly List<(string kind,string path,int id,int y)> events=new(1024);
        readonly int thread=Environment.CurrentManagedThreadId;
        readonly bool drive;
        int gc,frame;
        // Every step of Unity's frame, by name: a long frame without a long part of ours lies in one of them.
        readonly List<string> stepNames=new(160);
        readonly List<double> stepMs=new(160);
        readonly List<long> stepStart=new(160);
        // Unity's own markers on all threads, development builds only (-hitchMarks).
        readonly List<(string name,Unity.Profiling.ProfilerRecorder time)> marks=new(4096);
        // The same for the card, and what was sent to it: the last frames before a long one tell what kept it busy.
        readonly List<(string name,Unity.Profiling.ProfilerRecorder time)> cardMarks=new(1024);
        readonly List<(string name,Unity.Profiling.ProfilerRecorder value)> sent=new(64);
        const int Before=5;
        long[,] sentBefore;
        readonly double[] msBefore=new double[Before],cardBefore=new double[Before];
        readonly FrameTiming[] timing=new FrameTiming[1];
        int beat;
        double physics;
        string place;
        Vector2 position;
        Vector3 lastEye;
        bool haveEye;
        float speed;

        internal Hitch36(bool drive,bool measure130=false){
            hitch130Measure=measure130;
            this.drive=drive;
            original=PlayerLoop.GetCurrentPlayerLoop();
            var loop=original;
            var phases=(PlayerLoopSystem[])loop.subSystemList.Clone();
            for(int i=0;i<phases.Length;i++){
                var steps=phases[i].subSystemList;
                if(steps==null)continue;
                var timed=new List<PlayerLoopSystem>(steps.Length*3+1);
                if(drive&&phases[i].type==typeof(UnityEngine.PlayerLoop.EarlyUpdate))
                    timed.Add(new PlayerLoopSystem{type=typeof(Hitch36),updateDelegate=Previous});
                if(measure130){
                    Hitch130Phase(timed,phases[i]);
                    phases[i].subSystemList=timed.ToArray();
                    continue;
                }
                foreach(var step in steps){
                    // Release players can strip profiler markers. Include every fixed step.
                    int k=stepNames.Count;
                    stepNames.Add(phases[i].type?.Name+"."+step.type?.Name);stepMs.Add(0);stepStart.Add(0);
                    timed.Add(new PlayerLoopSystem{type=typeof(Hitch36),updateDelegate=()=>stepStart[k]=System.Diagnostics.Stopwatch.GetTimestamp()});
                    timed.Add(step);
                    timed.Add(new PlayerLoopSystem{type=typeof(Hitch36),updateDelegate=()=>EndStep(k)});
                }
                phases[i].subSystemList=timed.ToArray();
            }
            if(measure130)Hitch130Prepare();
            loop.subSystemList=phases;
            PlayerLoop.SetPlayerLoop(loop);
            Current=this;
            ResourcesAPI.overrideAPI=this;
            Load13.On=true;
            if(Debug.isDebugBuild&&Valley.Has("-hitchMarks")){
                var all=new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>(4096);
                Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(all);
                foreach(var handle in all){
                    var about=Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(handle);
                    if(about.UnitType==Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds)
                    {
                        marks.Add((about.Name,Unity.Profiling.ProfilerRecorder.StartNew(about.Category,about.Name)));
                        if(about.Category==Unity.Profiling.ProfilerCategory.Render)
                            cardMarks.Add((about.Name,Unity.Profiling.ProfilerRecorder.StartNew(about.Category,about.Name,1,
                                Unity.Profiling.ProfilerRecorderOptions.Default|Unity.Profiling.ProfilerRecorderOptions.GpuRecorder)));
                    }
                    else if(about.Name.Contains("Upload In Frame")||about.Name.EndsWith("Memory",StringComparison.Ordinal)
                            ||about.Name is "Render Textures Count" or "Render Textures Bytes" or "Used Buffers Count" or "Used Buffers Bytes"
                                or "Used Textures Bytes" or "Shadow Casters Count" or "Visible Skinned Meshes Count")
                        sent.Add((about.Name,Unity.Profiling.ProfilerRecorder.StartNew(about.Category,about.Name)));
                }
                sentBefore=new long[Before,sent.Count];
                Debug.Log($"AMHERST hitch marks {marks.Count}, card {cardMarks.Count}, sent {sent.Count}");
            }
            Reset();
        }
        public void Dispose(){
            Current=null;
            if(hitch130Measure)Load13.Hitch130Active=false;
            ResourcesAPI.overrideAPI=previousAPI;
            PlayerLoop.SetPlayerLoop(original);
            Load13.On=false;
            foreach(var m in marks)m.time.Dispose();
            foreach(var m in cardMarks)m.time.Dispose();
            foreach(var m in sent)m.value.Dispose();
            marks.Clear();cardMarks.Clear();sent.Clear();
            Reset();
        }
        void EndStep(int k){
            double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-stepStart[k])*1000.0/System.Diagnostics.Stopwatch.Frequency;
            stepMs[k]+=ms;
            if(stepNames[k].Contains(".Physics"))physics+=ms;
        }
        internal void Lake(int step)=>events.Add(("lakeStep",null,step,0));
        internal void Read(Vector2Int cell)=>events.Add(("read",null,cell.x,cell.y));
        internal void Tile(Vector2Int cell)=>events.Add((tiles.Add(cell)?"tile":"reattach",null,cell.x,cell.y));
        internal void Guest(int rig)=>events.Add(("guestRig",null,rig,0));
        internal void Person(int id)=>events.Add(("person",null,id,0));
        internal void Vehicle(int type){if(vehicles.Add(type))events.Add(("vehicle",null,type,0));}
        internal void Sound(string path){if(sounds.Add(path))events.Add(("sound",path,0,0));}
        internal void Room(string name)=>events.Add((rooms.Add(name)?"room":"room-reload",name,0,0));
        protected override UnityEngine.Object Load(string path,Type type){
            if(thread!=Environment.CurrentManagedThreadId)return base.Load(path,type);
            events.Add(("Resources.Load",path,0,0));
            if(type==typeof(AudioClip))Sound(path);
            long start=Load13.Begin();
            try{return base.Load(path,type);}
            finally{Load13.End(Load13.Resource,start);}
        }
        protected override UnityEngine.Object[] LoadAll(string path,Type type){
            if(thread!=Environment.CurrentManagedThreadId)return base.LoadAll(path,type);
            events.Add(("Resources.LoadAll",path,0,0));
            if(type==typeof(AudioClip))Sound(path);
            long start=Load13.Begin();
            try{return base.LoadAll(path,type);}
            finally{Load13.End(Load13.Resource,start);}
        }
        protected override ResourceRequest LoadAsync(string path,Type type){
            if(thread==Environment.CurrentManagedThreadId&&type==typeof(AudioClip))Sound(path);
            return base.LoadAsync(path,type);
        }
        internal void Begin(string name,Vector2 at,float pace){
            place=name;position=at;speed=pace;haveEye=false;
            if(hitch130Measure)Hitch130Begin();
            Reset();
        }
        internal void Stop(){
            place=null;
            if(hitch130Measure)Load13.Hitch130Active=false;
        }
        void Previous(){
            if(hitch130Measure){
                if(place!=null)Hitch130Previous();
                else Reset();
                return;
            }
            if(place!=null&&Time.frameCount!=frame)Sample(Time.unscaledDeltaTime*1000,false);
            else Reset();
        }
        void Reset(){
            Load13.Clear();
            events.Clear();
            physics=0;
            for(int i=0;i<stepMs.Count;i++)stepMs[i]=0;
            gc=GC.CollectionCount(0);
            frame=Time.frameCount;
        }
        internal void Move(Vector2 at)=>position=at;
        internal void Move(Vector2 at,float pace){position=at;speed=pace;}
        internal void Square(double ms,bool cut,Vector3 eye){
            // Ignore the distance across a cut.
            speed=haveEye&&!cut&&ms>0?Vector3.Distance(lastEye,eye)*1000/(float)ms:0;
            lastEye=eye;haveEye=true;
            position=new Vector2(eye.x,-eye.z);
            Sample(ms,cut);
        }
        void Beat(double ms){
            if(sent.Count==0)return;
            int k=beat++%Before;
            FrameTimingManager.CaptureFrameTimings();
            msBefore[k]=ms;cardBefore[k]=FrameTimingManager.GetLatestTimings(1,timing)>0?timing[0].gpuFrameTime:0;
            for(int i=0;i<sent.Count;i++)sentBefore[k,i]=sent[i].value.LastValue;
        }
        void Sample(double ms,bool cut){
            Beat(ms);
            if(ms>25){
                var inv=CultureInfo.InvariantCulture;
                var line=new StringBuilder(1024);
                line.AppendFormat(inv,"HITCH36 frame={0} t={1:F3} ms={2:F2} place={3} x={4:F1} y={5:F1} m/s={6:F1} cut={7} gc={8} physicsMs={9:F3} shaderPrograms/PSOs=not documented",
                    drive?frame:Time.frameCount,Time.realtimeSinceStartupAsDouble,ms,place,position.x,position.y,speed,cut,GC.CollectionCount(0)-gc,physics);
                for(int i=0;i<Load13.Count;i++){
                    if(Load13.Calls[i]==0&&Load13.Ms[i]==0)continue;
                    line.AppendFormat(inv," {0}={1:F3}",Load13.Names[i],Load13.Ms[i]);
                    if(Load13.Calls[i]>1)line.AppendFormat(inv,"x{0}",Load13.Calls[i]);
                }
                foreach(var e in events){
                    line.Append(' ').Append(e.kind).Append('=');
                    if(e.path!=null)line.Append(e.path);
                    else if(e.kind=="tile"||e.kind=="read"||e.kind=="reattach")line.Append(e.id).Append(',').Append(e.y);
                    else line.Append(e.id);
                }
                foreach(int k in Enumerable.Range(0,stepMs.Count).Where(k=>stepMs[k]>=1).OrderByDescending(k=>stepMs[k]).Take(6))
                    line.AppendFormat(inv," step:{0}={1:F1}",stepNames[k],stepMs[k]);
                // Counts of calls come under the same unit as times: nothing in a frame takes a second.
                foreach(var m in cardMarks.Where(m=>m.time.LastValue is >=1000000 and <1000000000).OrderByDescending(m=>m.time.LastValue).Take(16))
                    line.AppendFormat(inv," card:{0}={1:F1}",m.name.Replace(' ','_'),m.time.LastValue*1e-6);
                for(int b=Math.Max(0,beat-Before);sent.Count>0&&b<beat;b++){
                    int k=b%Before;
                    line.AppendFormat(inv," before{0}:ms={1:F1},card={2:F1}",beat-1-b,msBefore[k],cardBefore[k]);
                    for(int i=0;i<sent.Count;i++)
                        if(sent[i].name.Contains("Upload")||b==beat-1||sentBefore[k,i]!=sentBefore[(b+Before-1)%Before,i])
                            line.AppendFormat(inv,",{0}={1}",sent[i].name.Replace(' ','_'),sentBefore[k,i]);
                }
                foreach(var m in marks.Where(m=>m.time.LastValue is >=2000000 and <1000000000).OrderByDescending(m=>m.time.LastValue).Take(24))
                    line.AppendFormat(inv," mark:{0}={1:F1}",m.name.Replace(' ','_'),m.time.LastValue*1e-6);
                Debug.Log(line.ToString());
            }
            Reset();
        }
    }

    public sealed partial class Homecoming {
        int perf132Groups;
        bool perf132Changed;
        double perf132WarmMs,perf132PeakMs;

        // Compare each synchronous compile slice before the next simulation tick can run.
        ulong Perf132State(){
            ulong hash=14695981039346656037UL;
            void Mix(int n)=>hash=unchecked((hash^(uint)n)*1099511628211UL);
            void Point(Vector2 p){Mix(BitConverter.SingleToInt32Bits(p.x));Mix(BitConverter.SingleToInt32Bits(p.y));}
            void PoseOf(Transform t){
                var p=t.localPosition;var r=t.localRotation;
                Point(p);Mix(BitConverter.SingleToInt32Bits(p.z));
                Point(new Vector2(r.x,r.y));Point(new Vector2(r.z,r.w));
            }
            Mix(traveler);Point(player);Mix(walking?1:0);Mix(board18Asked?1:0);Mix(board18Door);
            PoseOf(activePerson.body);
            foreach(var bone in activePerson.named.Values)if(bone)PoseOf(bone);
            if(lens)PoseOf(lens.transform);
            Mix(folkAlive);
            if(folks!=null)for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(f==null||!f.alive)continue;
                Mix(i);Mix(f.id);Mix((int)f.state);Point(f.map);Point(f.goal);
            }
            foreach(var w in life21Witnesses){Mix(w.id);Mix(w.role);Point(w.spot);}
            return hash;
        }
        void Perf132Report(Hitch36 hitch,List<string> lines){
            foreach(var row in hitch.perf132Frames){
                var line=FormattableString.Invariant($"PERF132 frame={row.number} total={row.wall:F3} overBudget={row.wall>16.7} walker-door-start={row.door:F3} footing-to-aim={row.soles:F3} finish-walk-camera={row.view:F3} begin={row.begin:F3} pose={row.pose:F3} camera={row.camera:F3} gc={row.collections} warmGroups={perf132Groups} warmMs={perf132WarmMs:F3} peakGroupMs={perf132PeakMs:F3} changed={perf132Changed}");
                lines.Add(line);Debug.Log(line);
            }
            Require(hitch.perf132Frames[0].number==hitch.perf132Exit+1&&hitch.perf132Frames[1].number==hitch.perf132Exit+2,
                "PERF132 missed an exit frame");
            foreach(var row in hitch.perf132Frames)
                Require(row.marks==4,"PERF132 incomplete third-person exit");
#if ENABLE_MONO
            Require(perf132Groups==3&&!perf132Changed,"PERF132 missing warm-up or changed pose, crowd or decision");
#endif
        }
        IEnumerator Popin21Probe(){
            if(coop16ServerOn||Valley.Headless)yield break;
            bool timingOnly=Valley.Has("-measure32");
            testing=true;page=0;crash8Scripted=true;mute=true;
            Directory.CreateDirectory(TestFolder);
            Gfx15Target();
            string tag=Popin21Arg("-popinTag","run");
            var speeds=Popin21Arg("-popinSpeeds","13.9,30.6").Split(',').Select(s=>float.Parse(s,CultureInfo.InvariantCulture)).ToArray();
            var legSet=Popin21Arg("-popinLegs","0,1,2,3").Split(',').Select(int.Parse).ToArray();
            bool strip=!timingOnly&&Valley.Has("-popinStrip");
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;Time.captureDeltaTime=0;
            clearDay=true;weather=0;rain=0;LightingPreset();Navigate(-1);
            using var hitch=timingOnly?new Hitch36(true,true):null;
            yield return Stream13Settle(60);
            var route=Stream13Route(out var along,out var marks);
            float total=along[along.Length-1];
            var stretches=new[]{(0f,550f),(marks[0]-275,marks[0]+275),(marks[1]-275,marks[1]+275),(total-550,total)};
            string[] names={"cherry","downtown","campus","outer","town130"};
            object end=Application.isBatchMode?null:(object)new WaitForEndOfFrame();
            var csv=new StringBuilder("leg,speed,frame,kind,distance,size,areaPct,faded\n");
            var summary=new StringBuilder("leg,speed,kind,count,distMin,distP10,distMedian,distMax,meanAreaPct,sumAreaPct,perKm,faded\n");
            var frameLines=new List<string>();
            foreach(float speedMs in speeds){
                foreach(int leg in legSet){
                    bool town130=leg==4;
                    Require(!town130||timingOnly&&speedMs>=25&&speedMs<=30,"leg 4 needs -measure32 and 25 to 30 m/s");
                    Require(speedMs>0&&!float.IsInfinity(speedMs),"invalid popin speed");
                    var watch=timingOnly?null:new Watch13();
                    using var counters=new Measure33();
                    // Six seconds parked. Braking and accelerating at 7 m/s^2 take the rest of the 90 s.
                    float distance130=84*speedMs-(speedMs-1)*(speedMs-1)/7;
                    float stop=Mathf.Min(total,town130?marks[0]+396:stretches[leg].Item2);
                    float s=Mathf.Max(0,town130?stop-distance130:stretches[leg].Item1),start=s;
                    var a=Stream13At(route,along,s);
                    float face=WorldData.Heading(Stream13At(route,along,s+8)-a);
                    Place(a,face);
                    Gfx15Clear(65536);
                    yield return Stream13Settle(150);
                    speed=speedMs;
                    bool left130=false,back130=false,shown130=board18Shown;
                    float pause130=0;
                    if(town130){
                        Require(stop-start>=distance130-1,"town130 route too short");
                        board18Shown=true;
                    }
                    Vector2 previous=player;
                    float distance=0;
                    int n=0;
                    float nextStrip=s;
                    hitch?.Begin(names[leg],player,speedMs);
                    using var jobs287=town130&&Valley.Has("-jobs287")?new Jobs287():null;
                    while(s<stop){
                        jobs287?.Tick();
                        float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
                        // Leg 4 follows the residential approach through the center, with one real door cycle.
                        float park130=marks[0]-125;
                        if(town130&&s>=park130&&(!back130||Board18Busy||pause130<6)){
                            speed=0;pause130+=dt;
                            if(!left130&&pause130>=.5f){
                                Board18Ask();ToggleCar();
                                Require(walking,"town130 exit failed");
                                hitch.perf132Exit=Time.frameCount;
                                left130=true;
                            }else if(left130&&!back130&&pause130>=3&&!Board18Busy&&!Move10Busy){
                                Board18Ask();ToggleCar();
                                Require(!walking,"town130 reentry failed");
                                back130=true;
                            }
                            Require(pause130<12,"town130 door timeout");
                        }else{
                            float pace=speedMs;
                            if(town130){
                                float gap=Mathf.Abs(park130-s);
                                pace=Mathf.Min(pace,Mathf.Sqrt(2*7*gap+1));
                            }
                            s=Mathf.Min(town130&&!left130?park130:stop,s+pace*dt);
                            var p=Stream13At(route,along,s);
                            var to=Stream13At(route,along,s+7)-p;
                            if(to.sqrMagnitude>.1f)face=WorldData.Heading(to);
                            player=p;heading=face;bodyAngle=face;speed=pace;gaze=pitch=0;
                        }
                        hitch?.Move(player,speed);
                        yield return end;
                        if(Application.isBatchMode)lens.Render();
                        distance+=Vector2.Distance(previous,player);previous=player;
                        if(watch!=null){
                            watch.frame=n;watch.leg=leg;watch.Look(lens);
                            town.Watch(watch);Stream13Watch(watch);
                            if(n==2)watch.prime=false;
                        }
                        // Unity reports GPU work four frames late.
                        if(n++>=4){
                            Gfx15Sample(counters);
                            hitch?.Hitch130Timing(gfx15Timing[0]);
                        }else if(timingOnly)FrameTimingManager.CaptureFrameTimings();
                        if(strip&&leg==1&&speedMs<20&&s>=nextStrip){
                            nextStrip+=5;
                            Popin21Save(Path.Combine(TestFolder,"popin_strip_"+((int)(s-start)).ToString("D3",CultureInfo.InvariantCulture)+".png"));
                        }
                    }
                    if(timingOnly){
                        // Finish the last interval and drain delayed GPU results before formatting anything.
                        yield return end;
                        hitch.Stop();
                        board18Shown=shown130;
                        if(town130)Require(left130&&back130&&!walking,"town130 missed its stop");
                        for(int drain=0;drain<4;drain++){
                            FrameTimingManager.CaptureFrameTimings();
                            if(FrameTimingManager.GetLatestTimings(1,gfx15Timing)>0)hitch.Hitch130Timing(gfx15Timing[0]);
                            yield return end;
                        }
                        string file=FormattableString.Invariant($"popin_{tag}_{names[leg]}_{speedMs:F1}_hitch130.txt");
                        frameLines.Add(hitch.Hitch130Report(Path.Combine(TestFolder,file),names[leg]));
                        if(town130)Perf132Report(hitch,frameLines);
                    }
                    float km=distance/1000f;
                    string details=FormattableString.Invariant($"speed={speedMs:F1} metres={distance:F1} over25={gfx15Frame.Count(x=>x>25)}");
                    var result=MeasureLine33(counters,names[leg],details);
                    frameLines.Add(result);
                    Debug.Log(result);
                    Require(distance>=500&&s-start>=500,"short popin stretch "+names[leg]+" "+details);
                    if(timingOnly)continue;
                    foreach(var pop in watch.pops)
                        csv.AppendLine(FormattableString.Invariant($"{names[leg]},{speedMs:F1},{pop.frame},{pop.kind},{pop.distance:F1},{pop.size:F3},{Watch13.Area(pop.size):F2},{(pop.faded?1:0)}"));
                    foreach(var g in watch.pops.GroupBy(x=>x.kind).OrderByDescending(g=>g.Sum(x=>Watch13.Area(x.size)))){
                        var d=g.Select(x=>x.distance).OrderBy(x=>x).ToList();
                        float sum=g.Sum(x=>Watch13.Area(x.size));
                        string line=FormattableString.Invariant($"{names[leg]},{speedMs:F1},{g.Key},{g.Count()},{d[0]:F0},{d[d.Count/10]:F0},{d[d.Count/2]:F0},{d[d.Count-1]:F0},{sum/g.Count():F2},{sum:F1},{g.Count()/Mathf.Max(.05f,km):F1},{g.Count(x=>x.faded)}");
                        summary.AppendLine(line);
                        Debug.Log("AMHERST popin "+line);
                    }
                }
            }
            speed=0;
            if(!timingOnly){
                File.WriteAllText(Path.Combine(TestFolder,"popin_"+tag+".csv"),csv.ToString());
                File.WriteAllText(Path.Combine(TestFolder,"popin_"+tag+"_summary.csv"),summary.ToString());
            }
            File.WriteAllLines(Path.Combine(TestFolder,"popin_"+tag+"_frames.txt"),frameLines);
            Debug.Log("AMHERST popin probe done");
        }

        static string Popin21Arg(string name,string fallback){
            var args=Environment.GetCommandLineArgs();
            int at=Array.FindIndex(args,a=>string.Equals(a,name,StringComparison.OrdinalIgnoreCase));
            return at>=0&&at+1<args.Length?args[at+1]:fallback;
        }

        // The camera's picture, 960x540.
        void Popin21Save(string path){
            var small=RenderTexture.GetTemporary(960,540,0,RenderTextureFormat.ARGB32);
            Graphics.Blit(auditTarget,small);
            var old=RenderTexture.active;RenderTexture.active=small;
            var read=new Texture2D(960,540,TextureFormat.RGB24,false);
            read.ReadPixels(new Rect(0,0,960,540),0,0);
            RenderTexture.active=old;RenderTexture.ReleaseTemporary(small);
            File.WriteAllBytes(path,read.EncodeToPNG());
            Destroy(read);
        }
    }
}
#endif
