using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

// How smooth the game really runs.
//   While somebody plays: one line per second in <persistent data>/rides/ (frame times, place, speed; stays on this
//   computer, the last 12 rides are kept). Off with -norides18.
//   -amherstTest -detail -rideTest 60 [-rideFile ride.csv]
//   drives a recorded ride again, or without a file a tour through town as fast as the bends allow (up to 86 km/h).
namespace Amherst
{
    public sealed partial class Homecoming
    {
        readonly List<float> ride18Second=new List<float>(256);
        readonly StringBuilder ride18Text=new StringBuilder(8192);
        readonly FrameTiming[] ride18Timing=new FrameTiming[1];
        float ride19Dt,ride19Jump;Vector2 ride19Seen,ride19Before;int ride19Even;string ride18File;float ride18Span,ride18Cpu,ride18Gpu;double ride18Next;int ride18Swept,ride18Events;bool ride18Off;
        static string Ride18(float v,string form="F1")=>v.ToString(form,CultureInfo.InvariantCulture);
        // Every frame of play, from Update; the frame that has just ended took "seconds".
        void Ride18Frame(float seconds){
            if(ride18Off||testing||coop16ServerOn||page!=0||seconds<=0||seconds>5)return;
            if(ride18File==null)try{
                if(Valley.Off("rides18")){ride18Off=true;return;}
                string folder=Path.Combine(Application.persistentDataPath,"rides");Directory.CreateDirectory(folder);
                var old=Directory.GetFiles(folder,"ride-*.csv");Array.Sort(old,StringComparer.Ordinal);
                for(int i=0;i<old.Length-11;i++)File.Delete(old[i]);
                ride18File=Path.Combine(folder,"ride-"+DateTime.Now.ToString("yyyyMMdd-HHmmss",CultureInfo.InvariantCulture)+".csv");
                ride18Text.Append(FormattableString.Invariant($"# {Screen.width}x{Screen.height} preset {gfx15.preset} gi {gfx15.gi} shadow {gfx15.shadow} plants {gfx15.plants} sync {gfx15.sync} limit {gfx15.limit}\n"));
                ride18Text.Append("clock,x,y,heading,speed,walking,frames,mean,worst,over25,over50,cpu,gpu,events,sweeps,hour,weather,megabytes,sync,uneven,jump\n");
                ride18Next=Time.realtimeSinceStartupAsDouble+5;ride18Swept=GC.CollectionCount(0);
            }catch(Exception e){ride18Off=true;Debug.LogWarning("AMHERST rides off: "+e.Message);return;}
            ride18Second.Add(seconds*1000);ride18Span+=seconds;ride18Events|=town.StreamEvents;
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,ride18Timing)>0){
                ride18Cpu+=(float)(ride18Timing[0].cpuMainThreadFrameTime-ride18Timing[0].cpuMainThreadPresentWaitTime);ride18Gpu+=(float)ride18Timing[0].gpuFrameTime;
            }
            // How far the car on the screen leaves its even path, in pixels of a 1080 line picture, and uneven pictures.
            if(!walking&&lens!=null&&car!=null){
                Vector2 seen=lens.WorldToViewportPoint(car.position);seen=new Vector2(seen.x*1920,seen.y*1080);
                if(ride18Second.Count>2)ride19Jump=Mathf.Max(ride19Jump,(seen-2*ride19Seen+ride19Before).magnitude);
                ride19Before=ride19Seen;ride19Seen=seen;
            }
            if(ride18Second.Count>1&&Mathf.Abs(ride18Second[^1]-ride18Second[^2])>4)ride19Even++;
            if(ride18Span<1)return;
            int n=ride18Second.Count,over=0,far=0;float worst=0;
            foreach(float ms in ride18Second){worst=Mathf.Max(worst,ms);if(ms>25)over++;if(ms>50)far++;}
            int swept=GC.CollectionCount(0);
            ride18Text.Append(Ride18(Time.realtimeSinceStartup)).Append(',').Append(Ride18(player.x)).Append(',').Append(Ride18(player.y)).Append(',').Append(Ride18(heading,"F3")).Append(',')
                .Append(Ride18(speed)).Append(',').Append(walking?1:0).Append(',').Append(n).Append(',').Append(Ride18(ride18Span*1000/n)).Append(',').Append(Ride18(worst)).Append(',').Append(over).Append(',')
                .Append(far).Append(',').Append(Ride18(ride18Cpu/n)).Append(',').Append(Ride18(ride18Gpu/n)).Append(',').Append(ride18Events).Append(',').Append(swept-ride18Swept).Append(',')
                .Append(Ride18(Valley.Hour)).Append(',').Append(weather).Append(',').Append(UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong()>>20).Append(',').Append(QualitySettings.vSyncCount).Append(',').Append(ride19Even).Append(',').Append(Ride18(ride19Jump)).Append('\n');ride19Even=0;ride19Jump=0;
            ride18Second.Clear();ride18Span=ride18Cpu=ride18Gpu=0;ride18Events=0;ride18Swept=swept;
            if(Time.realtimeSinceStartupAsDouble<ride18Next)return;
            ride18Next=Time.realtimeSinceStartupAsDouble+5;
            string part=ride18Text.ToString(),file=ride18File;ride18Text.Clear();
            System.Threading.Tasks.Task.Run(()=>{try{File.AppendAllText(file,part);}catch(IOException){}});
        }

        IEnumerator Ride18Test(){
            Directory.CreateDirectory(TestFolder);
            mute=true;Gfx15Uncap();Gfx15Target();
            float.TryParse(Gfx15Word("-rideTest"),NumberStyles.Float,CultureInfo.InvariantCulture,out float seconds);if(seconds<=0)seconds=60;
            float.TryParse(Gfx15Word("-gfxHour")??"13",NumberStyles.Float,CultureInfo.InvariantCulture,out float hour);
            float.TryParse(Gfx15Word("-gfxWeather")??"0",NumberStyles.Float,CultureInfo.InvariantCulture,out float sky);
            Valley.RequestHour(hour,true);Valley.RequestWeather((int)sky,true);
            var path=new List<Vector4>();string file=Gfx15Word("-rideFile");       // clock, x, y, heading
            if(file!=null)foreach(string line in File.ReadAllLines(file)){
                var p=line.Split(',');
                if(p.Length<12||p[5]!="0"||!float.TryParse(p[0],NumberStyles.Float,CultureInfo.InvariantCulture,out float at))continue;
                float F(int k)=>float.Parse(p[k],NumberStyles.Float,CultureInfo.InvariantCulture);
                path.Add(new Vector4(at,F(1),F(2),F(3)));
            }
            if(path.Count<5){                       // no recording: a tour
                var stops=(Gfx15Word("-rideStops")??"-385,1700;-300,300;900,250;-380,1650;-2600,1900").Split(';');
                Vector2 Spot(int k){var w=stops[k].Split(',');return data.Snap(new Vector2(float.Parse(w[0],CultureInfo.InvariantCulture),float.Parse(w[1],CultureInfo.InvariantCulture)));}
                path.Clear();float clock=0,v=8;var here=Spot(0);
                for(int s=1;s<stops.Length;s++){
                    var way=data.Route(here,data.Pin(Spot(s),"ride"));if(way.Count==0)continue;
                    var guided=new GuidedPath(here,way);int k=0;
                    for(int guard=0;k<guided.points.Count&&guard<20000;guard++){
                        float left=v*.1f;
                        while(k<guided.points.Count){float d=Vector2.Distance(here,guided.points[k]);if(d>left){here+=(guided.points[k]-here)*(left/d);break;}left-=d;here=guided.points[k++];}
                        if(k>=guided.points.Count)break;
                        float most=Mathf.Min(24,guided.Speed(k,Vector2.Distance(here,guided.points[k])));
                        v=Mathf.MoveTowards(v,Mathf.Max(4,most),(most>v?.45f:.9f));clock+=.1f;
                        path.Add(new Vector4(clock,here.x,here.y,guided.Yaw(k,Vector2.Distance(here,guided.points[k]))));
                    }
                }
            }
            if(path.Count<5){Debug.Log("AMHERST ride FAILED: no path");yield break;}
            Place(new Vector2(path[0].y,path[0].z),path[0].w);
            yield return Settle(90);
            page=0;crash8Scripted=true;
            for(int i=0;i<90;i++)yield return null;
            Debug.Log(FormattableString.Invariant($"AMHERST ride {seconds:F0} s, {lens.pixelWidth}x{lens.pixelHeight}, {path.Count} points {(file!=null?"recorded":"tour")}"));
            Gfx15Clear();Load13.Clear();Load13.On=true;
            var before=new double[Load13.Count];var bad=new List<(float ms,string what)>();
            var times=new FrameTiming[9];int ask=-1,asked=0;            // timings of a frame arrive some frames later
            float gone=0,metres=0,first=path[0].x;int index=1,swept=GC.CollectionCount(0),over=0,far=0,picture=0;
            while(gone<seconds&&index<path.Count){
                float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);gone+=dt;
                while(index<path.Count&&path[index].x-first<gone)index++;
                if(index>=path.Count)break;
                var a=path[index-1];var b=path[index];float t=Mathf.Clamp01((gone+first-a.x)/Mathf.Max(.001f,b.x-a.x));
                var to=Vector2.Lerp(new Vector2(a.y,a.z),new Vector2(b.y,b.z),t);float step=Vector2.Distance(to,player);
                if(step>60)Place(to,b.w);
                metres+=step;speed=step/Mathf.Max(.001f,dt);player=to;heading=a.w+Angle(a.w,b.w)*t;
                yield return null;
                if(ask>=0&&--ask<0){
                    int got=(int)FrameTimingManager.GetLatestTimings((uint)times.Length,times);double main=0,wait=0,render=0,gpu=0;
                    for(int k=0;k<got;k++){main=Math.Max(main,times[k].cpuMainThreadFrameTime);wait=Math.Max(wait,times[k].cpuMainThreadPresentWaitTime);render=Math.Max(render,times[k].cpuRenderThreadFrameTime);gpu=Math.Max(gpu,times[k].gpuFrameTime);}
                    bad[asked]=(bad[asked].ms,bad[asked].what+FormattableString.Invariant($" | main {main:F0} waited {wait:F0} render thread {render:F0} gpu {gpu:F0}"));
                }
                Gfx15Sample();float ms=Time.unscaledDeltaTime*1000;int now=GC.CollectionCount(0);
                if(ms>25){
                    over++;if(ms>50)far++;if(ms>40&&ask<0){ask=6;asked=bad.Count;}
                    int most=Load13.Stream;for(int k=0;k<Load13.Count;k++)if((k<Load13.Stream||k>Load13.Late)&&Load13.Ms[k]-before[k]>Load13.Ms[most]-before[most])most=k;
                    bad.Add((ms,FormattableString.Invariant($"{ms:F0}ms at {gone:F1}s {player.x:F0},{player.y:F0} events {town.StreamEvents} sweeps {now-swept} most {Load13.Names[most]} {Load13.Ms[most]-before[most]:F1} stream {Load13.Ms[Load13.Stream]-before[Load13.Stream]:F1} draw {Load13.Ms[Load13.Draw]-before[Load13.Draw]:F1}")));
                }
                swept=now;Array.Copy(Load13.Ms,before,before.Length);
                if(Valley.Has("-gfxDriveShots")&&gone>picture*10+5){picture++;yield return Gfx15Picture("ride"+picture);yield return null;}
            }
            Load13.On=false;crash8Scripted=false;speed=0;
            float mean=0;foreach(float v in gfx15Frame)mean+=v;int frames=Mathf.Max(1,gfx15Frame.Count);mean/=frames;
            Debug.Log(FormattableString.Invariant($"AMHERST ride result: {metres:F0} m, top fps {1000/mean:F1}, frame {Gfx15At(gfx15Frame,.5f):F1} p95 {Gfx15At(gfx15Frame,.95f):F1} p99 {Gfx15At(gfx15Frame,.99f):F1} worst {Gfx15At(gfx15Frame,1):F0}, over25 {over} over50 {far}, main {Gfx15At(gfx15Cpu,.5f):F1} gpu {Gfx15At(gfx15Gpu,.5f):F1} p95 {Gfx15At(gfx15Gpu,.95f):F1}, memory {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong()>>20} MB"));
            bad.Sort((p,q)=>q.ms.CompareTo(p.ms));for(int i=0;i<Mathf.Min(14,bad.Count);i++)Debug.Log("AMHERST ride slow "+bad[i].what);
            var parts=new List<(double ms,string name)>();for(int k=0;k<Load13.Count;k++)parts.Add((Load13.Ms[k]/frames,Load13.Names[k]));
            parts.Sort((p,q)=>q.ms.CompareTo(p.ms));var top=new StringBuilder("AMHERST ride parts, ms per frame:");
            for(int i=0;i<14;i++)top.Append(FormattableString.Invariant($" {parts[i].name} {parts[i].ms:F2},"));
            Debug.Log(top.ToString());
        }
    }
}
