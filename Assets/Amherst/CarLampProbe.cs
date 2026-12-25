using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst {
    // Car lamp test drive: -amherstTest -detail -lampProbe (-lampCostOnly for just the GPU measurement). Scripted keys, one log line a second, pictures.
    public sealed partial class Homecoming {
        float lampProbeNext;
        void LampProbeLine(string phase){
            float cpu=lampFrames>0?lampTicks*1000f/System.Diagnostics.Stopwatch.Frequency/lampFrames:0;
            lampTicks=0;lampFrames=0;
            Debug.Log(FormattableString.Invariant($"AMHERST light probe {phase} hour {Valley.Hour:F2} night {Valley.Night:F2} v {speed:F1} mode {lampMode} head {(lampHeadOn?1:0)} tail {(lampTailOn?1:0)} brake {(lampBrakeOn?1:0)} reverse {(lampReverseOn?1:0)} turn {lampTurn} hazards {(lampHazards?1:0)} traffic {lampTrafficDrawn}/{Valley.CarCount} culled {lampCulled} pools {lampPoolsDrawn} beams {lampRealLights} glows {lampGlowHead.count},{lampGlowTail.count},{lampGlowBrake.count},{lampGlowReverse.count},{lampGlowAmber.count} cpu {cpu:F3} ms"));
        }
        void LampProbeEverySecond(string phase){
            if(Time.time<lampProbeNext)return;
            lampProbeNext=Time.time+1;
            LampProbeLine(phase);
        }
        IEnumerator LampShot(string name){
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            File.WriteAllBytes(Path.Combine(TestFolder,name+".png"),image.EncodeToPNG());
            Destroy(image);
            Debug.Log("AMHERST light probe shot "+Path.Combine(TestFolder,name+".png"));
        }
        IEnumerator LampTap(Key key){
            castTaps.Add(key);yield return null;castTaps.Remove(key);
            yield return null;
        }
        IEnumerator LampWait(float seconds,string phase){
            for(float t=0;t<seconds;t+=Time.deltaTime){yield return null;LampProbeEverySecond(phase);}
        }
        IEnumerator LampView(string name,Vector3 local,Vector3 aim,float fov){
            HoldCamera(car.TransformPoint(local),car.TransformPoint(aim),fov);
            yield return LampWait(.4f,name);
            yield return LampShot(name);
            ReleaseCamera();
        }
        // A picture of the traffic car nearest the player, from ahead of it or behind it.
        IEnumerator LampTrafficView(string name,float along,float side,bool braking){
            int found=-1;
            for(float t=0;t<25&&found<0;t+=Time.deltaTime){
                float best=250*250;
                for(int i=0;i<Valley.CarCount;i++){
                    float d=(Valley.Cars[i].map-player).sqrMagnitude;
                    if(d<best&&(!braking||Valley.Cars[i].braking)){best=d;found=i;}
                }
                if(found<0)yield return null;
            }
            if(found<0){Debug.Log("AMHERST light probe no traffic car for "+name);yield break;}
            int id=Valley.Cars[found].id;
            for(int frame=0;frame<20;frame++){
                for(int i=0;i<Valley.CarCount;i++)if(Valley.Cars[i].id==id){
                    var c=Valley.Cars[i];
                    var right=new Vector3(c.forward.z,0,-c.forward.x);
                    HoldCamera(c.pos+c.forward*along+right*side+Vector3.up*1.5f,c.pos+Vector3.up*.5f,45);
                }
                yield return null;
            }
            for(int i=0;i<Valley.CarCount;i++)if(Valley.Cars[i].id==id)
                Debug.Log($"AMHERST light probe {name} car type {Valley.Cars[i].type} braking {Valley.Cars[i].braking} speed {Valley.Cars[i].speed:F1}");
            yield return LampShot(name);
            ReleaseCamera();
        }
        // GPU and frame time with the lamps on and off, in short alternating blocks at one spot in town at 22 h.
        IEnumerator LampCost(){
            Time.captureFramerate=0;
            SelectVehicle(true);
            if(LaneNear(new Vector2(-392,1545),new Vector2(0,-1),out var lane,out float bearing))Place(lane,bearing);
            yield return Settle(60);
            yield return LampWait(10,"cost-settle");
            yield return LampShot("p20-town");
            var timing=new FrameTiming[1];
            var gpu=new double[5];var wall=new double[5];var count=new int[5];var seen=new int[5];var real=new int[5];
            string[] states={"all","no oncoming beams","no beams","off","oncoming forced plus player"};
            // Fifteen rounds, each state once a round in an order that turns, so drift hits all five alike.
            for(int block=0;block<75;block++){
                int cut=(block+block/5)%5;
                lampProbeCut=cut;
                for(int frame=0;frame<50;frame++){
                    yield return null;
                    FrameTimingManager.CaptureFrameTimings();
                    if(frame<12)continue;
                    wall[cut]+=Time.unscaledDeltaTime*1000;count[cut]++;
                    if(cut!=3)real[cut]+=lampRealLights;
                    if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].gpuFrameTime>0){gpu[cut]+=timing[0].gpuFrameTime;seen[cut]++;}
                }
            }
            lampProbeCut=0;
            for(int k=0;k<5;k++)Debug.Log(FormattableString.Invariant($"AMHERST light probe cost {states[k]} frames {count[k]} wall {wall[k]/Math.Max(1,count[k]):F2} ms gpu {gpu[k]/Math.Max(1,seen[k]):F2} ms (gpu samples {seen[k]}) real lights {(float)real[k]/Math.Max(1,count[k]):F2}"));
            LampProbeLine("cost-after");
            Time.captureFramerate=60;
        }
        IEnumerator LampProbe(){
            Time.captureFramerate=60;
            mute=true;
            if(!Valley.Has("-shotHud")&&auditTarget==null){
                auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
                lens.targetTexture=auditTarget;
            }
            yield return Settle(30);
            Valley.RequestHour(22,true);Valley.RequestWeather(0,true);
            Navigate(-1);
            if(Valley.Has("-lampCostOnly")){
                yield return LampCost();
                Debug.Log("AMHERST light probe passed");
                yield break;
            }
            if(!ProbeRoad()){Debug.LogError("AMHERST failed light probe: no straight road");yield break;}
            ProbeStart();
            yield return Settle(120);
            Require(lampReady,"lamps were never built");
            yield return LampWait(2,"parked");
            yield return LampShot("p01-chase-rest");
            // 300 m
            Vector2 from=player;float driven=0;Vector2 last=player;
            for(float t=0;t<60&&driven<300;t+=Time.deltaTime){
                ProbeKeys(speed<17?1:0,ProbeSteer());
                yield return null;
                driven+=Vector2.Distance(last,player);last=player;
                LampProbeEverySecond("drive");
            }
            Debug.Log($"AMHERST light probe driven {driven:F0} m");
            yield return LampShot("p02-chase-drive");
            bool shot=false;
            for(float t=0;t<12&&speed>.5f;t+=Time.deltaTime){
                ProbeKeys(-1,ProbeSteer());yield return null;LampProbeEverySecond("brake");
                if(!shot&&t>.8f){shot=true;LampProbeLine("brake-shot");yield return LampShot("p03-chase-brake");}
            }
            LampProbeLine("stopped");
            last=player;driven=0;shot=false;
            for(float t=0;t<15&&driven<10;t+=Time.deltaTime){
                ProbeKeys(-1,0);yield return null;
                if(speed<-.2f)driven+=Vector2.Distance(last,player);
                last=player;
                LampProbeEverySecond("reverse");
                if(!shot&&driven>5){shot=true;LampProbeLine("reverse-shot");yield return LampShot("p04-chase-reverse");}
            }
            Debug.Log($"AMHERST light probe reversed {driven:F1} m");
            for(float t=0;t<3;t+=Time.deltaTime){ProbeKeys(0,0,true);yield return null;LampProbeEverySecond("handbrake");}
            castHeld.Clear();
            yield return LampWait(1,"rest");
            // Indicators: right, then wind the wheel into the turn and let it return.
            yield return LampTap(Key.Period);
            LampProbeLine("indicate-right");
            yield return LampWait(.05f,"indicate");
            yield return LampShot("p05-indicator-right");
            castHeld.Add(Key.D);yield return LampWait(.6f,"wheel-in");
            castHeld.Clear();yield return LampWait(1,"wheel-out");
            LampProbeLine("after-self-cancel");
            yield return LampTap(Key.Slash);
            LampProbeLine("hazards-on");
            yield return LampView("p06-coupe-rear",new Vector3(1.6f,1.3f,-5.2f),new Vector3(0,.7f,-1.5f),40);
            yield return LampTap(Key.Slash);
            yield return LampView("p07-coupe-front",new Vector3(1.8f,1.2f,6.5f),new Vector3(0,.6f,1.5f),40);
            yield return LampView("p08-coupe-beam-high",new Vector3(0,9,-9),new Vector3(0,0,16),60);
            yield return LampView("p09-coupe-side",new Vector3(9,1.6f,1),new Vector3(0,.6f,1),55);
            yield return LampTap(Key.C);yield return LampTap(Key.C);
            yield return LampWait(1,"cockpit");
            yield return LampShot("p10-cockpit");
            for(float t=0;t<4;t+=Time.deltaTime){ProbeKeys(1,ProbeSteer());yield return null;LampProbeEverySecond("cockpit-drive");}
            yield return LampShot("p11-cockpit-drive");
            castHeld.Clear();
            yield return LampTap(Key.C);
            // L: auto, on, off, auto.
            yield return LampTap(Key.L);LampProbeLine("L-on");
            yield return LampTap(Key.L);LampProbeLine("L-off");
            yield return LampShot("p12-lamps-off");
            yield return LampTap(Key.L);LampProbeLine("L-auto");
            // The other car.
            SelectVehicle(false);ProbeStart();
            yield return Settle(60);
            yield return LampShot("p13-gt-chase");
            yield return LampView("p14-gt-rear",new Vector3(1.6f,1.3f,-5.2f),new Vector3(0,.7f,-1.5f),40);
            yield return LampView("p15-gt-front",new Vector3(1.8f,1.2f,6.5f),new Vector3(0,.6f,1.5f),40);
            SelectVehicle(true);
            yield return LampTrafficView("p16-traffic-front",11,2.2f,false);
            yield return LampTrafficView("p17-traffic-rear",-10,1.8f,false);
            yield return LampTrafficView("p18-traffic-brake",-10,1.8f,true);
            yield return LampCost();
            // Day: nothing lit, no light, nothing drawn.
            Valley.RequestHour(12,true);ProbeStart();
            yield return Settle(60);
            yield return LampWait(2,"noon");
            yield return LampShot("p19-noon");
            castHeld.Clear();
            Time.captureFramerate=0;
            Debug.Log("AMHERST light probe passed");
        }
    }
}
