using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    // -audioProbe: drives set scenes, records the final stereo mix to WAV files in AMHERST_OUTPUT
    // and logs callback and main-thread cost. The speakers stay silent (the tap is before the mute).
    public sealed partial class Homecoming
    {
        float[] probeTap;
        readonly StringBuilder probeTrace=new StringBuilder("scene,sample,rpm,gear,speed,load,skid,loose,region,canopy\n");
        List<Vector2> probeLine;
        int probeRoad;
        Vector2 probeFrom,probeDir;

        IEnumerator AudioProbe(){
            UnityEngine.Debug.Log("AMHERST audio probe start mix="+(mix!=null));
            Require(mix!=null,"audio probe needs the mix");
            Directory.CreateDirectory(TestFolder);
            mix.silent=true;mute=false;
            // A covered test window must not be throttled to the display.
            QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
            probeTap=new float[mix.sampleRate*2*30];
            Valley.TrafficCap=0;
            yield return Settle(30);
            FindStraight();

            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            yield return OnRoad(0);
            yield return Record("a_idle",4);

            // Full throttle from rest, then lift.
            yield return OnRoad(0);
            yield return Record("b_throttle",15,t=>{
                castHeld.Clear();
                if(t<12)castHeld.Add(Key.W);
                SteerKeys();
            });
            // Handbrake turn at speed.
            yield return OnRoad(0);
            yield return Record("h_skid",8,t=>{
                castHeld.Clear();
                if(t<5){castHeld.Add(Key.W);SteerKeys();}
                else if(t<6.8f){castHeld.Add(Key.Space);castHeld.Add(Key.D);}
            });
            // Onto the verge.
            yield return OnRoad(0);
            yield return Record("i_verge",9,t=>{
                castHeld.Clear();
                if(t<2.5f){castHeld.Add(Key.W);SteerKeys();}
                else if(t<8){if(speed<9)castHeld.Add(Key.W);if(t<3.6f)castHeld.Add(Key.D);else if(t<4.4f)castHeld.Add(Key.A);}
            });
            castHeld.Clear();

            // Steady cruise on asphalt.
            yield return OnRoad(0);
            testLine=probeLine;testVertex=0;testThrottle=true;
            yield return Run(5);
            yield return Record("c_cruise",6);
            testThrottle=false;

            // The other car, then an engine start, a bump and the UI chime.
            SelectVehicle(false);
            yield return OnRoad(0);
            yield return Record("j_gt",7,t=>{castHeld.Clear();if(t<6){castHeld.Add(Key.W);SteerKeys();}});
            SelectVehicle(true);
            yield return OnFootAt(new Vector2(-399,1590),new Vector2(0,-1));
            int done=0;
            yield return Record("k_start",5,t=>{
                if(done==0&&t>.5f){done=1;Place(data.LanePoint(probeRoad,probeFrom+probeDir*8,probeDir),Heading(probeDir));}
                else if(done==1&&t>2.5f){done=2;AudioImpact(new Valley.Impact{forwardSpeed=8});}
                else if(done==2&&t>3.5f){done=3;mix.chime++;}
            });

            var woods=DeepWoods(data.stops[12].position);
            foreach(int hour in new[]{6,13,20,2}){
                Valley.RequestHour(hour,true);Valley.RequestWeather(0,true);
                yield return OnFootAt(woods,new Vector2(1,0));
                yield return Record("d_woods_"+hour.ToString("00"),14);
            }
            Valley.RequestHour(13,true);
            yield return OnFootAt(new Vector2(-399,1590),new Vector2(0,-1));
            yield return Record("e_downtown_13",14);

            Valley.RequestWeather(2,true);
            yield return OnRoad(0);
            testLine=probeLine;testVertex=0;testThrottle=true;
            yield return Run(5);
            yield return Record("f_rain_car",8);
            testThrottle=false;
            yield return OnFootAt(new Vector2(-399,1590),new Vector2(0,-1));
            yield return Record("f_rain_foot",8);

            Valley.RequestWeather(0,true);
            yield return OnFootAt(new Vector2(-355,-2838),new Vector2(0,-1));
            yield return Record("g_falls",6);
            yield return OnFootAt(data.stops[1].position,new Vector2(0,-1));
            yield return Record("g_pond",10);
            mute=true;
            yield return null;yield return null;
            yield return Run(.8f);
            yield return Record("m_muted",2);
            mute=false;

            File.WriteAllText(Path.Combine(TestFolder,"trace.csv"),probeTrace.ToString());
            double toUs=1e6/Stopwatch.Frequency;
            var m=mix;
            double bufferUs=1e6*m.lastLength/m.sampleRate;
            double mean=m.ticks*toUs/Math.Max(1,m.calls);
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe callback calls {m.calls} frames {m.lastLength} channels {m.lastChannels} rate {m.sampleRate} buffer {bufferUs:F0} us mean {mean:F0} us worst {m.worstTicks*toUs:F0} us load {100*mean/bufferUs:F1} percent over10ms {m.late} nans {m.nans}"));
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe main thread mean {audioMainTicks*toUs/1000/Math.Max(1,audioMainCalls):F4} ms worst {audioMainWorst*toUs/1000:F3} ms frames {audioMainCalls} over1ms {audioMainSlow} collections {GC.CollectionCount(0)}"));
            // Allocation on the main path, measured directly.
            long before=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<600;i++)Listen(.016f);
            long mainBytes=GC.GetAllocatedBytesForCurrentThread()-before;
            var scratch=new float[2048];
            var spare=new MixBus(m.sampleRate,4207);
            spare.state.master=.9f;spare.state.engineOn=1;spare.state.rpm=3000;spare.state.speed=20;spare.state.rain=1;spare.state.rainNear=1;
            spare.state.roofRain=1;spare.state.crickets=1;spare.state.leaves=1;spare.state.murmur=1;spare.state.skid=1;
            spare.air.Sing(1,.05f,0,1,.5f);
            spare.Render(scratch,2);
            before=GC.GetAllocatedBytesForCurrentThread();
            long start=Stopwatch.GetTimestamp();
            for(int i=0;i<400;i++){if(i%20==0)spare.air.Sing(i/20%9,.05f,0,1,.5f);spare.Render(scratch,2);}
            double heavy=(Stopwatch.GetTimestamp()-start)*toUs/400;
            long audioBytes=GC.GetAllocatedBytesForCurrentThread()-before;
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe allocation main 600 calls {mainBytes} bytes, render 400 buffers {audioBytes} bytes; all layers at once {heavy:F0} us per 1024 frames ({100*heavy/(1024e6/m.sampleRate):F1} percent)"));
            UnityEngine.Debug.Log("AMHERST audio probe passed");
        }
        // The most wooded dry spot on rings round a point (the tiles there must be loaded first).
        Vector2 DeepWoods(Vector2 near){
            Place(near,0);
            float best=-1;var found=near;
            for(int ring=0;ring<=6;ring++)for(int i=0;i<16;i++){
                var q=near+new Vector2(Mathf.Cos(i*.3927f),Mathf.Sin(i*.3927f))*ring*30;
                if(town.Tile(q)==null||town.Blocked(q,.5f))continue;
                float trees=Canopy(q,0);
                if(trees>best){best=trees;found=q;}
            }
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe woods at {found.x:F0},{found.y:F0} canopy {best:F2}"));
            return found;
        }
        // The longest nearly straight stretch of road, for full-throttle runs.
        void FindStraight(){
            float best=0;
            for(int r=0;r<data.roads.Length;r++){
                var p=data.roads[r].points;
                for(int i=0;i+1<p.Length;i++){
                    var first=(p[i+1]-p[i]).normalized;
                    float length=0;
                    int j=i;
                    while(j+1<p.Length){
                        var d=p[j+1]-p[j];
                        var off=p[j+1]-p[i];
                        if(Vector2.Dot(d.normalized,first)<.995f||Mathf.Abs(off.x*first.y-off.y*first.x)>6||data.spans.At(p[j+1])!=null)break;
                        length+=d.magnitude;j++;
                    }
                    if(length>best&&data.roads[r].name!=null&&data.roads[r].name.Length>0){best=length;probeRoad=r;probeFrom=p[i];probeDir=first;}
                }
            }
            probeLine=new List<Vector2>();
            for(float d=0;d<best;d+=6){
                var at=probeFrom+probeDir*d;
                probeLine.Add(data.LanePoint(probeRoad,at,probeDir));
            }
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe straight road '{data.roads[probeRoad].name}' {best:F0} m from {probeFrom.x:F0},{probeFrom.y:F0}"));
        }
        IEnumerator OnRoad(float along){
            castHeld.Clear();testThrottle=false;
            Place(data.LanePoint(probeRoad,probeFrom+probeDir*(along+8),probeDir),Heading(probeDir));
            yield return Run(2.5f);
        }
        IEnumerator OnFootAt(Vector2 at,Vector2 look){
            castHeld.Clear();testThrottle=false;
            look.Normalize();
            Place(at,Heading(look));
            yield return Settle(20);
            Vector2 stand=town.Blocked(at+look*2,.3f)?at:at+look*2;
            Place(stand,Heading(look));
            parkFloor=null;
            if(LaneNear(at-look*30,look,out var lane,out float bearing)){parked=lane;parkedHeading=bearing;}
            walking=true;cruise=hood=onFootView=false;speed=0;Pose(1);
            yield return Run(3);
        }
        void SteerKeys(){
            int nearest=0;float best=float.MaxValue;
            for(int i=0;i<probeLine.Count;i++){float d=(probeLine[i]-player).sqrMagnitude;if(d<best){best=d;nearest=i;}}
            var aim=probeLine[Mathf.Min(probeLine.Count-1,nearest+4)];
            float off=Angle(heading,Heading(aim-player));
            if(off>.015f)castHeld.Add(Key.D);else if(off<-.015f)castHeld.Add(Key.A);
        }
        IEnumerator Run(float seconds){
            float until=Time.unscaledTime+seconds;
            while(Time.unscaledTime<until){page=0;yield return null;}
        }
        IEnumerator Record(string name,float seconds,Action<float> script=null){
            var m=mix;
            m.tap=probeTap;m.tapCount=0;
            float began=Time.unscaledTime;
            m.tapping=true;
            int drawn=0;
            float peakRpm=0,peakSpeed=0;
            while(Time.unscaledTime-began<seconds){
                page=0;
                script?.Invoke(Time.unscaledTime-began);
                yield return null;
                drawn++;
                var s=m.state;
                peakRpm=Mathf.Max(peakRpm,s.rpm);peakSpeed=Mathf.Max(peakSpeed,s.speed);
                probeTrace.Append(name).Append(',').Append(m.tapCount/2).Append(',').Append(s.rpm.ToString("F0",CultureInfo.InvariantCulture))
                    .Append(',').Append(audioGear).Append(',').Append(s.speed.ToString("F1",CultureInfo.InvariantCulture))
                    .Append(',').Append(s.load.ToString("F2",CultureInfo.InvariantCulture)).Append(',').Append(s.skid.ToString("F2",CultureInfo.InvariantCulture))
                    .Append(',').Append((s.looseLeft+s.looseRight).ToString("F2",CultureInfo.InvariantCulture))
                    .Append(',').Append(Valley.Region).Append(',').Append(canopy.ToString("F2",CultureInfo.InvariantCulture)).Append('\n');
            }
            m.tapping=false;
            castHeld.Clear();
            yield return null;
            int count=m.tapCount;
            using(var file=new BinaryWriter(File.Create(Path.Combine(TestFolder,name+".wav")))){
                file.Write(Encoding.ASCII.GetBytes("RIFF"));file.Write(36+count*2);file.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                file.Write(16);file.Write((short)1);file.Write((short)2);file.Write(m.sampleRate);file.Write(m.sampleRate*4);file.Write((short)4);file.Write((short)16);
                file.Write(Encoding.ASCII.GetBytes("data"));file.Write(count*2);
                for(int i=0;i<count;i++)file.Write((short)Mathf.RoundToInt(Mathf.Clamp(probeTap[i],-1,1)*32767));
            }
            UnityEngine.Debug.Log(FormattableString.Invariant($"AMHERST audio probe {name} frames {count/2} seconds {count/2f/m.sampleRate:F1} hour {Valley.Hour:F1} weather {Valley.Weather} region {Valley.Region} canopy {canopy:F2} foot {Valley.OnFoot} peak rpm {peakRpm:F0} peak speed {peakSpeed:F1} fps {drawn/Mathf.Max(.1f,Time.unscaledTime-began):F0} wall {Time.unscaledTime-began:F1} sung {m.air.sung} engineOwned {Valley.EngineOwned}"));
        }
    }
}
