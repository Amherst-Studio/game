#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using Debug=UnityEngine.Debug;
using Stopwatch=System.Diagnostics.Stopwatch;

// -amherstTest -detail -threads21Probe     where the main thread's time goes on three drives, and what makes the long frames
//   -threads21Metres 600                   length of each drive
//   -threads21Speed 22                     metres a second
//   -offscreenTour                         into a texture, without the window and the interface
// A release build strips Unity's own profiler markers. So this puts a clock behind every step of Unity's player loop: the
// steps add up to the whole frame, waiting included. Our own steps come from Load13. Writes threads21_frames.csv.
// The car is moved along the same line at the same speed each time, so two runs can be laid side by side by metres.
namespace Amherst {
    static class Loop21 {
        internal static readonly List<string> Names=new List<string>();
        internal static double[] Ms=new double[0];     // by the clock on the wall
        internal static double[] Own=new double[0];    // only while this thread had a processor: no waiting, no other programs
        internal static double RenderMs;             // the C# part of drawing, inside FinishFrameRendering
        static long last,lastOwn,renderFrom;
        static PlayerLoopSystem before;
        static readonly double Scale=1000.0/Stopwatch.Frequency;
        internal static void Install(){
            before=PlayerLoop.GetCurrentPlayerLoop();
            var loop=before;Names.Clear();
            var phases=(PlayerLoopSystem[])loop.subSystemList.Clone();
            for(int p=0;p<phases.Length;p++){
                var steps=phases[p].subSystemList;
                if(steps==null||steps.Length==0)continue;
                var timed=new List<PlayerLoopSystem>(steps.Length*2);
                foreach(var step in steps){
                    int slot=Names.Count;
                    Names.Add((phases[p].type?.Name??"?")+"."+(step.type?.Name??"?"));
                    timed.Add(step);
                    timed.Add(new PlayerLoopSystem{type=typeof(Loop21),updateDelegate=()=>{
                        long now=Stopwatch.GetTimestamp();Ms[slot]+=(now-last)*Scale;last=now;
                        long own=Load13.Cycles();Own[slot]+=(own-lastOwn)*Load13.CyclesToMs();lastOwn=own;
                    }});
                }
                phases[p].subSystemList=timed.ToArray();
            }
            loop.subSystemList=phases;
            Ms=new double[Names.Count];Own=new double[Names.Count];Load13.CyclesToMs();last=Stopwatch.GetTimestamp();lastOwn=Load13.Cycles();
            PlayerLoop.SetPlayerLoop(loop);
            RenderPipelineManager.beginContextRendering+=Begin;RenderPipelineManager.endContextRendering+=End;
        }
        internal static void Remove(){
            PlayerLoop.SetPlayerLoop(before);
            RenderPipelineManager.beginContextRendering-=Begin;RenderPipelineManager.endContextRendering-=End;
        }
        static void Begin(ScriptableRenderContext c,List<Camera> l)=>renderFrom=Load13.Cycles();
        static void End(ScriptableRenderContext c,List<Camera> l)=>RenderMs+=(Load13.Cycles()-renderFrom)*Load13.CyclesToMs();
        internal static void Clear(){Array.Clear(Ms,0,Ms.Length);Array.Clear(Own,0,Own.Length);RenderMs=0;}

        // Processor time used by the whole game and by this thread alone, in seconds. 0 where it cannot be read.
#if UNITY_STANDALONE_WIN
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
        [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr p,out long made,out long ended,out long kernel,out long user);
        [DllImport("kernel32.dll")] static extern bool GetThreadTimes(IntPtr t,out long made,out long ended,out long kernel,out long user);
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
        internal static double Process()=>GetProcessTimes(GetCurrentProcess(),out _,out _,out long k,out long u)?(k+u)*1e-7:0;
        internal static double Thread()=>GetThreadTimes(GetCurrentThread(),out _,out _,out long k,out long u)?(k+u)*1e-7:0;
        // All programs together, idle time left out.
        internal static double Computer()=>GetSystemTimes(out long i,out long k,out long u)?(k+u-i)*1e-7:0;
#else
        internal static double Process()=>0;
        internal static double Thread()=>0;
        internal static double Computer()=>0;
#endif
    }

    public sealed partial class Homecoming {
        sealed class Frame21 {
            internal int leg,collections;
            internal float metres,ms,own,render,gfxThread;
            internal long heap;
            internal Vector2 at;
            internal float[] loop,wall,load;
        }
        IEnumerator Threads21Probe(){
            testing=true;page=0;crash8Scripted=true;mute=true;
            Directory.CreateDirectory(TestFolder);
            float metres=600,pace=22;
            if(float.TryParse(Gfx15Word("-threads21Metres"),NumberStyles.Float,CultureInfo.InvariantCulture,out float m21))metres=m21;
            if(float.TryParse(Gfx15Word("-threads21Speed"),NumberStyles.Float,CultureInfo.InvariantCulture,out float v21))pace=v21;
            // -threads21Plain: grass, yards, beds and solid cells all on the main thread, to compare.
            if(Valley.Has("-threads21Plain"))Neighborhood.patches21=solid21=false;
            // -threads21NoBurst: the trees too, with the workers as they are.
            if(Valley.Has("-threads21Plain")||Valley.Has("-threads21NoBurst"))Burst21.On=false;
            Gfx15Uncap();Time.captureDeltaTime=0;
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);Navigate(-1);
            Debug.Log(FormattableString.Invariant($"AMHERST threads21 {SystemInfo.processorType}, {SystemInfo.processorCount} threads, job workers {Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount}, drawing {SystemInfo.renderingThreadingMode}, {SystemInfo.graphicsDeviceType}, incremental collection {UnityEngine.Scripting.GarbageCollector.isIncremental} {UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds/1e6:F1} ms, picture {lens.pixelWidth}x{lens.pixelHeight}, quality {Valley.Quality:F2}"));
            // Downtown northwards along South and North Pleasant Street, Cherry Lane outwards, the woods on the way to the pond.
            var legs=new (string name,Vector2 from,Vector2 to,bool end)[]{
                ("downtown",new Vector2(-385,1760),new Vector2(-380,600),false),
                ("cherry lane",new Vector2(662,-1016),new Vector2(-380,1560),false),
                ("rural",new Vector2(-380,1560),new Vector2(-390,-2847),true)};
            // -threads21Bridges: also towards, over and past the decks of the highway, whose colliders the other three never meet.
            if(Valley.Has("-threads21Bridges")){
                var deck=data.spans.spans[0];
                foreach(var b in data.spans.spans)if(b.Center.sqrMagnitude<deck.Center.sqrMagnitude)deck=b;
                Vector2 before=data.Snap(deck.Center-deck.Axis*650),after=data.Snap(deck.Center+deck.Axis*650);
                Debug.Log(FormattableString.Invariant($"AMHERST threads21 bridge {deck.name} at {deck.x:F0},{deck.z:F0}: from {before.x:F0},{before.y:F0} to {after.x:F0},{after.y:F0}, {data.spans.spans.Length} decks in all"));
                Array.Resize(ref legs,4);legs[3]=("bridges",before,after,false);
            }
            var frames=new List<Frame21>(16384);
            var timing=new FrameTiming[1];
            var used=new List<string>();
            Loop21.Install();
            for(int leg=0;leg<legs.Length;leg++){
                var road=RouteBetween(data.Snap(legs[leg].from),legs[leg].to);
                Require(road!=null&&road.Count>1,"no road for "+legs[leg].name);
                if(legs[leg].end)road.Reverse();
                var line=Threads21Line(road,metres);
                if(legs[leg].end)line.Reverse();
                Vector2 At(float s){int i=Mathf.Clamp((int)(s*.5f),0,line.Count-2);return Vector2.Lerp(line[i],line[i+1],Mathf.Clamp01(s*.5f-i));}
                float length=(line.Count-1)*2;
                Place(At(0),WorldData.Heading(At(8)-At(0)));
                yield return Stream13Settle(240);
                Load13.Busy=Load13.On=true;Load13.Clear();Loop21.Clear();
                int swept=GC.CollectionCount(0);long heap=Profiler.GetMonoUsedSizeLong();
                double wall=Time.realtimeSinceStartupAsDouble,all=Loop21.Process(),mine=Loop21.Thread(),pc=Loop21.Computer();
                int first=frames.Count;
                for(float s=0;s<length-8;){
                    s+=pace*Mathf.Min(Time.unscaledDeltaTime,.05f);
                    var p=At(s);var to=At(s+7)-p;
                    if(to.sqrMagnitude>.1f)heading=bodyAngle=WorldData.Heading(to);
                    player=p;speed=pace;gaze=pitch=0;
                    yield return null;
                    // Here one whole turn of the loop has gone by: from this step of the last frame to the same step of this one.
                    var f=new Frame21{leg=leg,metres=s,at=p,render=(float)Loop21.RenderMs,loop=new float[Loop21.Ms.Length],wall=new float[Loop21.Ms.Length],load=new float[Load13.Count]};
                    double sum=0,busy=0;
                    for(int k=0;k<f.loop.Length;k++){f.wall[k]=(float)Loop21.Ms[k];f.loop[k]=(float)Loop21.Own[k];sum+=Loop21.Ms[k];busy+=Loop21.Own[k];}
                    for(int k=0;k<f.load.Length;k++)f.load[k]=(float)Load13.Ms[k];
                    f.ms=(float)sum;f.own=(float)busy;Loop21.Clear();Load13.Clear();
                    int gc=GC.CollectionCount(0);f.collections=gc-swept;swept=gc;
                    long now=Profiler.GetMonoUsedSizeLong();f.heap=Math.Max(0,now-heap);heap=now;
                    FrameTimingManager.CaptureFrameTimings();
                    if(FrameTimingManager.GetLatestTimings(1,timing)>0)f.gfxThread=(float)timing[0].cpuRenderThreadFrameTime;
                    frames.Add(f);
                }
                wall=Time.realtimeSinceStartupAsDouble-wall;all=Loop21.Process()-all;mine=Loop21.Thread()-mine;pc=Loop21.Computer()-pc;
                Load13.Busy=Load13.On=false;speed=0;
                used.Add("AMHERST threads21 patches "+legs[leg].name+": "+town.Patches21Check()+"; "+Solid21Check());
                used.Add(FormattableString.Invariant($"AMHERST threads21 cores {legs[leg].name}: the game used {all/wall:F2} processor threads on average, the main thread {mine/wall*100:F0}% of one, the whole computer {pc/wall:F1} of {SystemInfo.processorCount}"));
                Threads21Report(legs[leg].name,frames.GetRange(first,frames.Count-first));
            }
            // Far jumps, as from the map: what the ground costs until everything stands, with the longest single frame.
            if(Valley.Has("-threads21Jumps")){
                var goals=new[]{new Vector2(-385,1660),new Vector2(662,-1016),new Vector2(-390,-2300),data.spans.spans[0].Center,new Vector2(-380,600),new Vector2(-380,-1200)};
                for(int j=0;j<goals.Length*2;j++){
                    var goal=data.Snap(goals[j%goals.Length]);
                    Load13.Busy=false;Load13.On=true;Load13.Clear();
                    double t=Time.realtimeSinceStartupAsDouble;
                    Place(goal,0);
                    t=(Time.realtimeSinceStartupAsDouble-t)*1000;
                    double ground=0,deck=0,all21=0,wait=0,longest=t;
                    for(int k=0;k<90;k++){
                        ground+=Load13.Ms[Load13.ColliderGround];deck+=Load13.Ms[Load13.ColliderDeck];all21+=Load13.Ms[Load13.ContactAll];wait+=Load13.Ms[Load13.ContactWait];
                        Load13.Clear();
                        yield return null;
                        if(k>0)longest=Math.Max(longest,Time.unscaledDeltaTime*1000);
                    }
                    ground+=Load13.Ms[Load13.ColliderGround];deck+=Load13.Ms[Load13.ColliderDeck];all21+=Load13.Ms[Load13.ContactAll];wait+=Load13.Ms[Load13.ContactWait];
                    used.Add(FormattableString.Invariant($"AMHERST threads21 jump {j} to {goal.x:F0},{goal.y:F0}: the jump itself {t:F1} ms, longest frame {longest:F1}, ground {ground:F2}, decks {deck:F2}, contact-all {all21:F2}, contact-wait {wait:F2}"));
                }
                Load13.On=false;
            }
            Loop21.Remove();
            foreach(string line in used)Debug.Log(line);
            using(var o=new StreamWriter(Path.Combine(TestFolder,"threads21_frames.csv"))){
                o.WriteLine("leg,metres,ms,busy_ms,render_csharp,render_thread,collections,heap_bytes,x,z,"+string.Join(",",Loop21.Names.Select(n=>"loop:"+n))+","+string.Join(",",Loop21.Names.Select(n=>"wall:"+n))+","+string.Join(",",Load13.Names));
                var row=new StringBuilder();
                foreach(var f in frames){
                    row.Clear();
                    row.Append(FormattableString.Invariant($"{legs[f.leg].name},{f.metres:F2},{f.ms:F3},{f.own:F3},{f.render:F3},{f.gfxThread:F3},{f.collections},{f.heap},{f.at.x:F1},{f.at.y:F1}"));
                    foreach(float v in f.loop)row.Append(',').Append(v.ToString("F3",CultureInfo.InvariantCulture));
                    foreach(float v in f.wall)row.Append(',').Append(v.ToString("F3",CultureInfo.InvariantCulture));
                    foreach(float v in f.load)row.Append(',').Append(v.ToString("F3",CultureInfo.InvariantCulture));
                    o.WriteLine(row);
                }
            }
            Debug.Log("AMHERST threads21 probe done");
        }
        // The road as points 2 m apart, corners rounded, no longer than asked.
        static List<Vector2> Threads21Line(List<Vector2> road,float metres){
            var even=new List<Vector2>();float carry=0;
            for(int i=1;i<road.Count&&even.Count*2<=metres;i++){
                float len=Vector2.Distance(road[i-1],road[i]);
                for(;carry<len&&even.Count*2<=metres;carry+=2)even.Add(Vector2.Lerp(road[i-1],road[i],carry/len));
                carry-=len;
            }
            for(int pass=0;pass<8;pass++)for(int i=1;i+1<even.Count;i++)even[i]=(even[i-1]+even[i]*2+even[i+1])*.25f;
            return even;
        }
        static void Threads21Report(string name,List<Frame21> f){
            var inv=CultureInfo.InvariantCulture;
            var ms=f.Select(x=>x.ms).OrderBy(x=>x).ToList();
            float At(List<float> v,float share)=>v[Mathf.Clamp((int)(v.Count*share),0,v.Count-1)];
            Debug.Log(string.Format(inv,"AMHERST threads21 {0}: {1} frames, mean {2:F2} ms, median {3:F2}, p99 {4:F2}, worst {5:F1}, over 16.7 ms {6}, over 20 ms {7}, over 25 ms {8}, collections {9}, new memory {10:F0} kB a frame",
                name,f.Count,ms.Average(),At(ms,.5f),At(ms,.99f),ms[ms.Count-1],ms.Count(x=>x>16.7f),ms.Count(x=>x>20),ms.Count(x=>x>25),f.Sum(x=>x.collections),f.Average(x=>(double)x.heap)/1024));
            var own=f.Select(x=>x.own).OrderBy(x=>x).ToList();
            Debug.Log(string.Format(inv,"AMHERST threads21 {0} main thread at work: mean {1:F2} ms, median {2:F2}, p99 {3:F2}, worst {4:F1}, over 16.7 ms {5}, over 20 ms {6}, over 25 ms {7}",
                name,own.Average(),At(own,.5f),At(own,.99f),own[own.Count-1],own.Count(x=>x>16.7f),own.Count(x=>x>20),own.Count(x=>x>25)));
            // The table, working time only: Unity's steps first, then our own (which lie inside Update).
            var rows=new List<(string,List<float>)>();
            for(int k=0;k<Loop21.Names.Count;k++){int at=k;rows.Add(("unity "+Loop21.Names[k],f.Select(x=>x.loop[at]).OrderBy(x=>x).ToList()));}
            rows.Add(("unity C# part of drawing",f.Select(x=>x.render).OrderBy(x=>x).ToList()));
            for(int k=0;k<Load13.Count;k++){int at=k;rows.Add(("own "+Load13.Names[k],f.Select(x=>x.load[at]).OrderBy(x=>x).ToList()));}
            foreach(var (what,v) in rows.Where(r=>r.Item2.Average()>.03f||r.Item2[r.Item2.Count-1]>4).OrderByDescending(r=>r.Item2.Average()))
                Debug.Log(string.Format(inv,"AMHERST threads21 {0} | {1} | mean {2:F3} | p99 {3:F2} | worst {4:F2} | over 4 ms {5}",name,what,v.Average(),At(v,.99f),v[v.Count-1],v.Count(x=>x>4)));
            // What was longer than usual in the long frames.
            foreach(var x in f.Where(x=>x.own>16).OrderByDescending(x=>x.own).Take(25)){
                var parts=new List<(float,string)>();
                for(int k=0;k<x.loop.Length;k++)if(x.loop[k]>2)parts.Add((x.loop[k],Loop21.Names[k]));
                var ours=new List<(float,string)>();
                for(int k=0;k<x.load.Length;k++)if(x.load[k]>1)ours.Add((x.load[k],Load13.Names[k]));
                Debug.Log(string.Format(inv,"AMHERST threads21 long {0} {1:F1} ms ({9:F1} by the wall clock) at {2:F0} m ({3:F0},{4:F0}) gc {5} heap {6} kB: {7} | {8}",name,x.ms,x.metres,x.at.x,x.at.y,x.collections,x.heap/1024,
                    string.Join(", ",parts.OrderByDescending(p=>p.Item1).Take(5).Select(p=>string.Format(inv,"{0} {1:F1}",p.Item2,p.Item1))),
                    string.Join(", ",ours.OrderByDescending(p=>p.Item1).Take(8).Select(p=>string.Format(inv,"{0} {1:F1}",p.Item2,p.Item1))),x.ms));
            }
        }
    }
}
#endif
