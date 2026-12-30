using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // Each bucket covers 100 ms of the game clock. A previous update's
        // work belongs to the interval ending now. Keep this in memory only.
        struct Slice {
            internal long slot;
            internal int updates,late,peakEvent;
            internal float total,peak,streamAtPeak;
        }
        readonly Slice[] history=new Slice[100];
        long lastSlot=-1;
        bool trackingInterval;
        float precedingStream;
        int precedingEvent;
        void ResetTiming(){
            trackingInterval=false;
            if(lastSlot<0)return;
            System.Array.Clear(history,0,history.Length);
            lastSlot=-1;
        }
        void FrameInterval(double now,float seconds){
#if AMHERST_TESTS
            Load13.Hitch131Step(Load13.Hitch131Early,Load13.Hitch131Control);
#endif
            if(!trackingInterval||seconds<=0)return;
            trackingInterval=false;
            long slot=(long)(now*10);
            ref Slice s=ref history[slot%history.Length];
            if(s.slot!=slot)s=new Slice{slot=slot};
            float ms=seconds*1000;
            s.updates++;s.total+=ms;
            if(seconds>1f/30)s.late++;
            if(ms>s.peak){s.peak=ms;s.streamAtPeak=precedingStream;s.peakEvent=precedingEvent;}
            lastSlot=slot;
        }
        bool TimingActive=>page==0&&!typing&&!cleanFrame&&(testing||Application.isFocused);
        void FinishWork(double streamStart,double drawStart){
#if AMHERST_TESTS
            Load13.Hitch131Step(Load13.Hitch131Roads,0);
#endif
            if(!TimingActive)return;
            precedingStream=(float)((drawStart-streamStart)*1000);
            precedingEvent=town.StreamEvents;
            trackingInterval=true;
        }
        static string TimingLabel(int code)=>code switch {
            1=>"Retire",2=>"Load",4=>"Detail",8=>"Distance",16=>"Contact",32=>"Horizon",_=>"Drive"
        };
        void TimingPanel(){
            float x=W-338,y=23;
            Fill(x,y,312,128,new Color(.018f,.034f,.054f,.92f));
            Fill(x+16,y+37,280,41,new Color(.10f,.16f,.19f,1));
            Fill(x+16,y+57,280,1,new Color(.86f,.84f,.71f,.66f));
            int frames=0,late=0;
            float seconds=0;
            Slice slowest=default;
            for(int i=0;i<history.Length;i++){
                long slot=lastSlot-(history.Length-1-i);
                if(slot<0)continue;
                ref Slice s=ref history[slot%history.Length];
                if(s.slot!=slot||s.updates==0)continue;
                frames+=s.updates;seconds+=s.total*.001f;late+=s.late;
                if(s.peak>slowest.peak)slowest=s;
                float high=Mathf.Min(41,s.peak*.6f);
                Fill(x+16+i*2.8f,y+78-high,2.45f,high,s.late==0?Mint:Gold);
            }
            Text(frames==0?"WARMING UP":$"{frames/seconds:F0} FPS",x+16,y+6,111,25,18,Milk,bold);
            Right($"{Screen.width} × {Screen.height}     /     {town.LiveCount} blocks",x+113,y+7,183,23,14,Muted);
            Text($"10 sec    /    {late} over 33.3 ms",x+16,y+81,184,19,14,late>0?Gold:Muted);
            Right($"Peak {slowest.peak:F1} ms",x+191,y+81,105,19,14,Milk,bold);
            Text($"At peak    {TimingLabel(slowest.peakEvent)}",x+16,y+101,125,20,14,Mint,bold);
            Right($"Stream + roads   {slowest.streamAtPeak:F2} ms",x+132,y+101,164,20,14,Milk);
        }
    }
}

#if AMHERST_TESTS
namespace Amherst {
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Text;
    using UnityEngine.LowLevel;
    using Clock=System.Diagnostics.Stopwatch;

    public sealed partial class Homecoming {
        // Life clears its totals every two seconds. Recover the last tick from the completed average.
        readonly long[] hitch130LifeBefore=new long[5];
        int hitch130LifeFrames;
        void Hitch130LifeBegin(){
            hitch130LifeFrames=life21Frames;
            Array.Copy(life21Costs,hitch130LifeBefore,5);
            Load13.Hitch130Begin(Load13.Hitch130Life);
        }
        void Hitch130LifeEnd(){
            Load13.Hitch130End(Load13.Hitch130Life);
            double scale=1000.0/Clock.Frequency;
            for(int i=0;i<5;i++){
                double end=life21Frames==0&&hitch130LifeFrames>0?life21Average[i]*(hitch130LifeFrames+1):life21Costs[i]*scale;
                Load13.Ms[Load13.Hitch130Director+i]+=Math.Max(0,end-hitch130LifeBefore[i]*scale);
            }
        }
    }

    sealed partial class Hitch36 {
        readonly bool hitch130Measure;
        const int Hitch130Limit=8192,Hitch130Top=10;
        static readonly double hitch130Ms=1000.0/Clock.Frequency;
        struct Hitch130Row {
            internal int frame,gc,first,count;
            internal long bytes,hitch131Worker,hitch131Reads,hitch131All;
            internal string hitch131Late,hitch131Update;
            internal double hitch131LateMs,hitch131UpdateMs;
            internal double wall,delta,cpu,cycles,streamCpu,grassCpu,underCpu,covered,streamGap,scriptsGap;
            internal Vector2 at;
            internal float speed;
            internal FrameTiming timing;
            internal string mark;
            internal double markMs;
        }
        Hitch130Row[] hitch130Rows;
        (string kind,string path,int id,int y)[] hitch130Events;
        int[] hitch130Recent;
        double[] hitch130Times,hitch130Parts;
        int hitch130Stride,hitch130Count,hitch130Slow,hitch130Fast,hitch130Used,hitch130Dropped;
        long hitch130Start,hitch130Thread,hitch130Cycles,hitch130Bytes,hitch130Cost,hitch130Allocated;
        int hitch130QueuePeak,hitch130QueueEnd,hitch130Backlog,hitch130Covered,hitch130Uncovered,hitch130Kits,hitch130Buffers;
        ulong hitch130Stamp;
        bool hitch130Armed;
        long hitch131Worker,hitch131Reads,hitch131WorkerStart,hitch131ReadsStart,hitch131ArrayStart;
        int hitch131All=-1;
        double hitch131AttachPeak;
        int hitch131AttachOver,hitch131Resumes,hitch131Longest;
        int hitch131LastFrame=-1;
        // Keep both exit frames even when they fall below the slow frame cutoff.
        internal int perf132Exit=-1;
        internal struct Perf132Frame {
            internal int number,collections,marks;
            internal double wall,door,soles,view,begin,pose,camera;
        }
        internal readonly Perf132Frame[] perf132Frames=new Perf132Frame[2];
        long perf132Stamp;
        // These three intervals cross the old WalkLift boundary. Report them separately.
        internal void Perf132Mark(int step){
            if(perf132Exit<0)return;
            int i=frame-perf132Exit-1;
            if((uint)i>=2)return;
            if(perf132Frames[i].marks!=step)return;
            perf132Frames[i].marks++;
            long now=Clock.GetTimestamp();
            double ms=(now-perf132Stamp)*hitch130Ms;
            perf132Stamp=now;
            if(step==1)perf132Frames[i].begin=ms;
            if(step==2)perf132Frames[i].pose=ms;
            if(step==3)perf132Frames[i].camera=ms;
        }
        Vector2Int hitch131LastCell;
        internal void Hitch131Resume(Vector2Int key){
            if(!hitch130Measure||!Load13.Hitch130Active)return;
            events.Add(("resumeTile",null,key.x,key.y));
            hitch131Resumes=key==hitch131LastCell&&Time.frameCount==hitch131LastFrame+1?hitch131Resumes+1:1;
            hitch131LastFrame=Time.frameCount;hitch131LastCell=key;
            hitch131Longest=Math.Max(hitch131Longest,hitch131Resumes);
        }
        double hitch130Scale;
#if UNITY_STANDALONE_WIN
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern bool GetThreadTimes(IntPtr thread,out long created,out long exited,out long kernel,out long user);
        // The current thread pseudo-handle requires no allocation or close.
        internal static long Hitch130Thread()=>GetThreadTimes(new IntPtr(-2),out _,out _,out long k,out long u)?k+u:-1;
#else
        internal static long Hitch130Thread()=>-1;
#endif
        // Group adjacent steps to avoid hundreds of managed callbacks per frame.
        void Hitch130Phase(List<PlayerLoopSystem> timed,PlayerLoopSystem phase){
            var steps=phase.subSystemList;
            string group=phase.type?.Name??"loop";
            string Label(Type type)=>type?.Name switch {
                "ScriptRunBehaviourUpdate"=>"scripts",
                _ when group=="Update"=>"Update."+(type?.Name??"unnamed"),
                "PhysicsFixedUpdate"=>"physics","ScriptRunBehaviourFixedUpdate"=>"fixedScripts",
                "ScriptRunBehaviourLateUpdate"=>"lateScripts","FinishFrameRendering"=>"render",
                "PresentAfterDraw"=>"present","UpdateAllRenderers"=>"renderers",
                "UpdateAllSkinnedMeshes"=>"skinning","UpdateAudio"=>"audio",
                _=>group
            };
            for(int i=0;i<steps.Length;){
                int k=stepNames.Count;
                string label=Label(steps[i].type);
                stepNames.Add(label);stepStart.Add(0);stepMs.Add(0);
                bool scripts=label=="scripts",late=label=="lateScripts";
                timed.Add(new PlayerLoopSystem{type=typeof(Hitch36),updateDelegate=()=>{
                    stepStart[k]=Clock.GetTimestamp();
                    if(scripts||late)Load13.Hitch131Start(late?Load13.Hitch131HudBefore:Load13.Hitch131Early,stepStart[k]);
                }});
                do{timed.Add(steps[i++]);}while(group!="Update"&&i<steps.Length&&Label(steps[i].type)==label);
                timed.Add(new PlayerLoopSystem{type=typeof(Hitch36),updateDelegate=()=>{
                    long end=Clock.GetTimestamp();
                    stepMs[k]+=(end-stepStart[k])*hitch130Ms;
                    if(late)Load13.Hitch131Step(Load13.Hitch131HudAfter,0,end);
                    if(scripts||late)Load13.Hitch131Start(0,0);
                }});
            }
        }
        internal void Flight233Collection(string step)=>events.Add(("groundGC",step,0,0));
        void Hitch130Prepare(){
            hitch130Stride=Load13.Count+stepNames.Count;
            hitch130Rows=new Hitch130Row[Hitch130Limit+Hitch130Top];
            hitch130Parts=new double[hitch130Rows.Length*hitch130Stride];
            hitch130Events=new (string,string,int,int)[65536];
            hitch130Recent=new int[8];
            hitch130Times=new double[65536];
#if UNITY_STANDALONE_WIN
            hitch130Scale=Load13.CyclesToMs();
#endif
            Hitch130Thread();
            GC.GetAllocatedBytesForCurrentThread();
            // The probe already disposes both lists. Script samples can be stripped from players.
            var handles=new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
            Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(handles);
            bool allMarks=Debug.isDebugBuild&&Valley.Has("-hitchMarks");
            foreach(var h in handles){
                var d=Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h);
                if(d.Name=="GC Allocated In Frame"){
                    hitch131All=sent.Count;
                    sent.Add((d.Name,Unity.Profiling.ProfilerRecorder.StartNew(d.Category,d.Name)));
                }else if(!allMarks&&d.UnitType==Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds&&
                    (d.Name.Contains(".LateUpdate(")||d.Name.Contains(".Update("))){
                    marks.Add((d.Name,Unity.Profiling.ProfilerRecorder.StartNew(d.Category,d.Name)));
                }
            }
        }
        void Hitch130Begin(){
            perf132Exit=-1;
            Array.Clear(perf132Frames,0,perf132Frames.Length);
            hitch130Count=hitch130Slow=hitch130Fast=hitch130Used=hitch130Dropped=0;
            hitch130QueuePeak=hitch130QueueEnd=hitch130Backlog=hitch130Covered=hitch130Uncovered=hitch130Kits=hitch130Buffers=0;
            hitch130Stamp=0;hitch130Cost=hitch130Allocated=0;
            Array.Fill(hitch130Recent,-1);
            hitch131ArrayStart=Load13.Hitch131Arrays;
            hitch131WorkerStart=hitch131Worker=Load13.Hitch131Bytes;
            hitch131ReadsStart=hitch131Reads=Load13.Hitch131Reads;
            hitch131AttachPeak=0;hitch131AttachOver=hitch131Longest=0;hitch131LastFrame=-1;
            hitch130Armed=true;
        }
        void Hitch130Previous(){
            long now=Clock.GetTimestamp(),bytes=GC.GetAllocatedBytesForCurrentThread();
            long cpu=Hitch130Thread(),cycles=Load13.Cycles();
            long worker=Load13.Hitch131Bytes,reads=Load13.Hitch131Reads;
            if(!hitch130Armed&&frame!=Time.frameCount){
                double attach=Load13.Ms[Load13.Attach];
                hitch131AttachPeak=Math.Max(hitch131AttachPeak,attach);
                if(attach>3)hitch131AttachOver++;
                double wall=(now-hitch130Start)*hitch130Ms;
                int exitIndex=frame-perf132Exit-1;
                if(perf132Exit>=0&&(uint)exitIndex<2){
                    ref var exit=ref perf132Frames[exitIndex];
                    exit.number=frame;exit.wall=wall;exit.collections=GC.CollectionCount(0)-gc;
                    exit.door=Load13.Ms[Load13.Hitch131Walker];exit.soles=Load13.Ms[Load13.Hitch131Soles];
                    exit.view=Load13.Ms[Load13.Hitch131View];
                }
                hitch130Times[hitch130Count++]=wall;
                var counts=Load13.Calls;
                hitch130QueueEnd=counts[Load13.Hitch130Queue];
                hitch130QueuePeak=Math.Max(hitch130QueuePeak,hitch130QueueEnd);
                hitch130Backlog=Math.Max(hitch130Backlog,counts[Load13.Hitch130Backlog]);
                hitch130Covered+=counts[Load13.Hitch130Covered];hitch130Uncovered+=counts[Load13.Hitch130Uncovered];
                hitch130Kits+=counts[Load13.Hitch130ColdKit];hitch130Buffers+=counts[Load13.Hitch130NewBuffer];
                int slot=Hitch130Slot(wall);
                hitch130Recent[frame&7]=slot;
                if(slot>=0){
                    Hitch130Save(slot,wall,cpu,cycles,bytes);
                    hitch130Rows[slot].hitch131Worker=worker-hitch131Worker;
                    hitch130Rows[slot].hitch131Reads=reads-hitch131Reads;
                }
            }
            hitch131Worker=worker;hitch131Reads=reads;
            hitch130Armed=false;
            Reset();
            Array.Clear(Load13.Hitch130Cpu,0,Load13.Count);
            Load13.Hitch130Active=true;
            hitch130Start=now;hitch130Thread=cpu;hitch130Cycles=cycles;hitch130Bytes=bytes;
            hitch130Allocated+=GC.GetAllocatedBytesForCurrentThread()-bytes;
            hitch130Cost+=Clock.GetTimestamp()-now;
        }
        // Even at 12 ms every frame, a 90 s leg fits. Retain ten shorter examples for a clean run.
        int Hitch130Slot(double wall){
            if(wall>12){
                if(hitch130Slow==Hitch130Limit)throw new InvalidOperationException("Hitch130 slow frame buffer full");
                return hitch130Slow++;
            }
            if(hitch130Slow>=Hitch130Top)return -1;
            if(hitch130Fast<Hitch130Top)return Hitch130Limit+hitch130Fast++;
            int least=Hitch130Limit;
            for(int i=Hitch130Limit+1;i<hitch130Rows.Length;i++)
                if(hitch130Rows[i].wall<hitch130Rows[least].wall)least=i;
            return wall>hitch130Rows[least].wall?least:-1;
        }
        void Hitch130Save(int slot,double wall,long cpu,long cycles,long bytes){
            ref var row=ref hitch130Rows[slot];
            row=new Hitch130Row{frame=frame,wall=wall,delta=Time.unscaledDeltaTime*1000.0,at=position,speed=speed,
                gc=GC.CollectionCount(0)-gc,bytes=bytes-hitch130Bytes,first=hitch130Used,
                cpu=cpu<0||hitch130Thread<0?-1:(cpu-hitch130Thread)*.0001,
                cycles=hitch130Scale>0?(cycles-hitch130Cycles)*hitch130Scale:-1,
                streamCpu=Load13.Hitch130Cpu[Load13.Hitch130Stream],grassCpu=Load13.Hitch130Cpu[Load13.Hitch130Grass],
                underCpu=Load13.Hitch130Cpu[Load13.Hitch130Under]};
            int offset=slot*hitch130Stride;
            Array.Copy(Load13.Ms,0,hitch130Parts,offset,Load13.Count);
            // Leave the scan and the queue overhead exclusive of their timed children.
            hitch130Parts[offset+Load13.Hitch130Scan]-=Load13.Ms[Load13.Hitch130Activate]+Load13.Ms[Load13.Hitch130Retire];
            hitch130Parts[offset+Load13.Hitch130PublishWork]-=Load13.Ms[Load13.Hitch130Wait]+Load13.Ms[Load13.FabricPublish];
            for(int i=Load13.Hitch130NewBuffer;i<=Load13.Hitch130Uncovered;i++)hitch130Parts[offset+i]=Load13.Calls[i];
            var parts=Load13.Ms;
            row.streamGap=parts[Load13.Hitch130Stream]-parts[Load13.Hitch130Glass]-parts[Load13.Hitch130PublishWork]
                -parts[Load13.Hitch130Scan]-parts[Load13.Hitch130Fittings]-parts[Load13.Hitch130Ask]-parts[Load13.Hitch130Shops];
            for(int i=0;i<stepMs.Count;i++){
                hitch130Parts[offset+Load13.Count+i]=stepMs[i];
                row.covered+=stepMs[i];
                if(stepNames[i]=="scripts")row.scriptsGap+=stepMs[i];
            }
            row.scriptsGap-=parts[Load13.Stream]+parts[Load13.Draw]+parts[Load13.Tick]+parts[Load13.Late];
            for(int k=Load13.Hitch131Early;k<=Load13.Hitch131Roads;k++)row.scriptsGap-=parts[k];
            row.scriptsGap-=parts[Load13.Hitch131Soles]+parts[Load13.Flight233ToStream];
            row.scriptsGap-=parts[Load13.RoomStart]+parts[Load13.RoomPart]+parts[Load13.RoomSeat]+parts[Load13.Flight233Passage];
            hitch130Parts[offset+Load13.Flight233Passage]-=parts[Load13.Flight233Door]+parts[Load13.Flight233Facade];
            row.hitch131All=hitch131All<0?-1:sent[hitch131All].value.LastValue;
            for(int i=0;i<events.Count;i++){
                if(hitch130Used==hitch130Events.Length){hitch130Dropped++;continue;}
                hitch130Events[hitch130Used++]=events[i];row.count++;
            }
            foreach(var m in marks){
                double ms=m.time.LastValue*1e-6;
                if(ms>row.hitch131LateMs&&m.name.Contains(".LateUpdate(")){row.hitch131Late=m.name;row.hitch131LateMs=ms;}
                if(ms>row.hitch131UpdateMs&&m.name.Contains(".Update(")){row.hitch131Update=m.name;row.hitch131UpdateMs=ms;}
                if(ms>row.markMs){row.mark=m.name;row.markMs=ms;}
            }
        }
        // This is the sample already captured by Gfx15Sample. Ignore repeated or unavailable results.
        internal void Hitch130Timing(FrameTiming timing130){
            if(timing130.frameStartTimestamp<=hitch130Stamp)return;
            hitch130Stamp=timing130.frameStartTimestamp;
            int wanted=Time.frameCount-4,slot=hitch130Recent[wanted&7];
            if(slot>=0&&hitch130Rows[slot].frame==wanted)hitch130Rows[slot].timing=timing130;
        }
        string Hitch130Cause(int slot){
            var row=hitch130Rows[slot];
            int offset=slot*hitch130Stride;
            double Part(int k)=>hitch130Parts[offset+k];
            double Sum(int first,int last){
                double sum=0;
                for(int i=first;i<=last;i++)sum+=Part(i);
                return sum;
            }
            string name="unmeasured";
            double peak=Math.Max(0,row.wall-row.covered);
            void Consider(string label,double ms){
                if(ms>peak){peak=ms;name=label;}
            }
            // Compare siblings. The enclosing draw, stream, tick and late totals overlap their children.
            for(int i=0;i<stepNames.Count;i++)
                if(stepNames[i]!="scripts"&&(stepNames[i]!="lateScripts"||Part(Load13.Hitch131HudAfter)==0))
                    Consider(stepNames[i],Part(Load13.Count+i));
            for(int i=Load13.Hitch131Early;i<Load13.Count;i++){
                double ms=Part(i);
                if(i==Load13.Hitch131HudBefore)ms-=Part(Load13.SolidFrame);
                Consider(Load13.Names[i],ms);
            }
            Consider("scripts-other",row.scriptsGap);
            Consider("stream-gap",row.streamGap);
            Consider("tick-other",Part(Load13.Tick)-Sum(Load13.SysTick,Load13.SysLate-1)-Part(Load13.Hitch130Life));
            Consider("late-other",Part(Load13.Late)-Sum(Load13.SysLate,Load13.FolkRaster-1));
            Consider("draw-other",Part(Load13.Draw)-Sum(Load13.DrawPlants,Load13.DrawBatches));
            Consider("yard",Part(Load13.DrawNature)-Part(Load13.Hitch130Grass)-Part(Load13.Hitch130Under));
            Consider("scan",Part(Load13.Hitch130Scan));
            Consider("fabric-other",Part(Load13.DrawFabric)-Part(Load13.Hitch130Stream)-Part(Load13.Hitch130Small)-Part(Load13.Hitch130Destroy));
            Consider("small",Part(Load13.Hitch130Small)-Part(Load13.Hitch130Pool)-Part(Load13.Hitch130Fill));
            Consider("stream-other",Part(Load13.Stream)-Sum(Load13.Ring,Load13.Horizon)-Part(Load13.ContactAll));
            Consider("attach-other",Part(Load13.Attach)-Sum(Load13.AttachGround,Load13.AttachStand));
            for(int i=0;i<Load13.Hitch130NewBuffer;i++){
                if(i==Load13.DrawFabric||i==Load13.DrawNature||i==Load13.Attach||i==Load13.Hitch130Scan||
                   i==Load13.Hitch130Small||i==Load13.Hitch130Life||i==Load13.Hitch130Stream||
                   i>=Load13.FabricStream&&i<=Load13.Late||i==Load13.ContactAll)continue;
                double ms=Part(i);
                if(i==Load13.AttachBlit)ms-=Part(Load13.GroundMesh)+Part(Load13.GroundMaps);
                if(i==Load13.GroundMesh)ms-=Part(Load13.Flight233Paving)+Part(Load13.Flight233Renderer);
                if(i==Load13.SolidFrame)ms-=Part(Load13.SolidCell);
                if(i==Load13.SolidCell)ms-=Part(Load13.Flight233Gather)+Part(Load13.Flight233Publish)+Part(Load13.SolidFaces);
                if(i==Load13.AttachMesh)ms-=Part(Load13.Hitch131Front)+Part(Load13.Hitch131Upload);
                if(i==Load13.AttachPages)ms-=Part(Load13.Hitch131Posts);
                if(i==Load13.AttachGround)ms-=Part(Load13.Hitch131Garage);
                if(i==Load13.Hitch130Grass)ms-=Part(Load13.Hitch130GrassTake);
                if(i==Load13.Hitch130Under)ms-=Part(Load13.Hitch130UnderTake);
                Consider(Load13.Names[i],ms);
            }
            Consider("presentWait",row.timing.cpuMainThreadPresentWaitTime);
            string hint="";
            if(hitch130Scale>0){
                if(Part(Load13.Hitch130Stream)>5&&row.streamCpu<Part(Load13.Hitch130Stream)*.3)hint="/stream-wait-or-preemption";
                else if(Part(Load13.Hitch130Grass)>5&&row.grassCpu<Part(Load13.Hitch130Grass)*.3)hint="/grass-wait-or-preemption";
                else if(Part(Load13.Hitch130Under)>5&&row.underCpu<Part(Load13.Hitch130Under)*.3)hint="/under-wait-or-preemption";
            }
            return FormattableString.Invariant($"{name}/{peak:F3}ms{hint}");
        }
        string Hitch130Line(int slot,string leg){
            var r=hitch130Rows[slot];var t=r.timing;
            var inv=CultureInfo.InvariantCulture;
            string TimeMs(double ms,bool valid=true)=>valid&&ms>=0?ms.ToString("F3",inv):"na";
            bool valid=t.frameStartTimestamp!=0;
            var line=new StringBuilder(1536);
            line.AppendFormat(inv,"HITCH130 frame={0} leg={1} x={2:F1} y={3:F1} speed={4:F1} total={5:F3} delta={6:F3} main={7} render={8} gpu={9} presentWait={10} ftmTotal={11}",
                r.frame,leg,r.at.x,r.at.y,r.speed,r.wall,r.delta,TimeMs(t.cpuMainThreadFrameTime,t.cpuMainThreadFrameTime>0),
                TimeMs(t.cpuRenderThreadFrameTime,t.cpuRenderThreadFrameTime>0),TimeMs(t.gpuFrameTime,t.gpuFrameTime>=.015),
                TimeMs(t.cpuMainThreadPresentWaitTime,valid),TimeMs(t.cpuFrameTime,valid));
            line.AppendFormat(inv," threadCpu={0} cycleMs={1} gc={2} allocBytes={3} coveredPct={4:F2} gap={5:F3} largest={6}",
                TimeMs(r.cpu),TimeMs(r.cycles),r.gc,r.bytes,100*r.covered/r.wall,r.wall-r.covered,Hitch130Cause(slot));
            line.AppendFormat(inv," scriptsOther={0:F3} streamGap={1:F3}",r.scriptsGap,r.streamGap);
            line.AppendFormat(inv," streamCpu={0} grassCpu={1} underCpu={2}",TimeMs(r.streamCpu,hitch130Scale>0),
                TimeMs(r.grassCpu,hitch130Scale>0),TimeMs(r.underCpu,hitch130Scale>0));
            int offset=slot*hitch130Stride;
            for(int i=0;i<stepMs.Count;i++)
                line.AppendFormat(inv," loop.{0}.{1}={2:F3}",stepNames[i],i,hitch130Parts[offset+Load13.Count+i]);
            for(int i=0;i<Load13.Count;i++){
                double ms=hitch130Parts[offset+i];
                if(i<Load13.Hitch130Glass&&ms==0&&i!=Load13.FabricPublish&&i!=Load13.PatchWait)continue;
                if(i>=Load13.Hitch131Early&&ms==0)continue;
                line.AppendFormat(inv,i<Load13.Hitch130NewBuffer||i>Load13.Hitch130Uncovered?" {0}={1:F3}":" {0}={1:0}",Load13.Names[i],ms);
            }
            line.AppendFormat(inv," tileReads={0} tileWorkerBytes={1} allAllocBytes={2}",r.hitch131Reads,r.hitch131Worker,r.hitch131All);
            if(r.hitch131Late!=null)line.AppendFormat(inv," lateMarker={0}/{1:F3}",r.hitch131Late,r.hitch131LateMs);
            if(r.hitch131Update!=null)line.AppendFormat(inv," updateMarker={0}/{1:F3}",r.hitch131Update,r.hitch131UpdateMs);
            if(r.mark!=null)line.AppendFormat(inv," marker={0}/{1:F3}",r.mark,r.markMs);
            for(int i=r.first;i<r.first+r.count;i++){
                var e=hitch130Events[i];
                line.Append(' ').Append(e.kind).Append('=');
                if(e.path!=null)line.Append(e.path.Replace('\n',' ').Replace('\r',' '));
                else if(e.kind=="tile"||e.kind=="read"||e.kind=="reattach"||e.kind=="resumeTile")line.Append(e.id).Append(',').Append(e.y);
                else line.Append(e.id);
            }
            return line.ToString();
        }
        internal string Hitch130Report(string path,string leg){
            int n=hitch130Count;
            if(n==0)throw new InvalidOperationException("No complete frames on "+leg);
            int Over(double threshold){
                int count=0;
                for(int i=0;i<n;i++)if(hitch130Times[i]>threshold)count++;
                return count;
            }
            Array.Sort(hitch130Times,0,n);
            var top=new List<int>(hitch130Slow+hitch130Fast);
            int unexplained=0,missing=0;
            using var output=new StreamWriter(path,false,new UTF8Encoding(false));
            for(int i=0;i<hitch130Slow;i++){
                top.Add(i);
                var row=hitch130Rows[i];
                if(Math.Abs(row.wall-row.covered)+Math.Abs(row.scriptsGap)+Math.Abs(row.streamGap)>.10*row.wall)unexplained++;
                if(row.timing.frameStartTimestamp==0)missing++;
                output.WriteLine(Hitch130Line(i,leg));
            }
            for(int i=0;i<hitch130Fast;i++)top.Add(Hitch130Limit+i);
            top.Sort((a,b)=>hitch130Rows[b].wall.CompareTo(hitch130Rows[a].wall));
            var summary=new StringBuilder(640);
            summary.AppendFormat(CultureInfo.InvariantCulture,
                "HITCH130 SUMMARY leg={0} frames={1} over12={2} over16.7={3} over25={4} over33={5} over50={6} p99={7:F3} p99.9={8:F3} outside90={9} noTiming={10} droppedEvents={11} captureMeanMs={12:F5} captureBytes={13} worst10=",
                leg,n,hitch130Slow,Over(16.7),Over(25),Over(33),Over(50),hitch130Times[(n*99-1)/100],
                hitch130Times[(n*999-1)/1000],unexplained,missing,hitch130Dropped,hitch130Cost*hitch130Ms/n,hitch130Allocated);
            for(int i=0;i<Math.Min(Hitch130Top,top.Count);i++){
                int slot=top[i];
                var r=hitch130Rows[slot];
                summary.AppendFormat(CultureInfo.InvariantCulture," {0}/{1:F3}ms/{2}/cpu={3:F2}/gpu={4}/gc={5}",
                    r.frame,r.wall,Hitch130Cause(slot),r.cycles,r.timing.gpuFrameTime>=.015?r.timing.gpuFrameTime.ToString("F2",CultureInfo.InvariantCulture):"na",r.gc);
            }
            summary.AppendFormat(CultureInfo.InvariantCulture,
                " newBuffers={0} coldKits={1} queuedPeak={2} queuedEnd={3} backlogPeak={4} farCovered={5} uncovered={6}",
                hitch130Buffers,hitch130Kits,hitch130QueuePeak,hitch130QueueEnd,hitch130Backlog,hitch130Covered,hitch130Uncovered);
            summary.AppendFormat(CultureInfo.InvariantCulture," attachPeak={0:F3} attachOver3={1} tileReads={2} tileWorkerBytes={3} tileArrayMinBytes={4} maxResumes={5}",
                hitch131AttachPeak,hitch131AttachOver,hitch131Reads-hitch131ReadsStart,hitch131Worker-hitch131WorkerStart,Load13.Hitch131Arrays-hitch131ArrayStart,hitch131Longest);
            string result=summary.ToString();
            output.WriteLine(result);
            Debug.Log(result+" file="+path);
            Array.Clear(hitch130Events,0,hitch130Used);
            return result;
        }
    }
}
#endif
