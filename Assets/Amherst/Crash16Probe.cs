using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // -crashTrace (with -crashProbe): every solid the car touches, where and how hard.
        static readonly bool crash16Trace=Valley.Has("-crashTrace");
        static readonly bool crash16Old=Valley.Has("-nocrashbound");   // as it was before Sprint 16
        int crash16Lines;
        Collider crash16Last;
        string Crash16Name(Collider c){
            if(c==null)return "nothing";
            for(int k=0;k<4;k++)foreach(var slot in solid8Pool[k])
                if(slot.t==c.transform&&slot.shape!=null){
                    var s=slot.shape;
                    return $"{s.source} element {s.element} at {Crash16Road(new Vector3(s.c.x,s.y0,-s.c.y))} {(s.circle?"radius "+Crash8F(s.r):Crash8F(s.hx*2)+" x "+Crash8F(s.hz*2))} height {Crash8F(s.y1-s.y0)} strength {Crash8F(s.strength)}";
                }
            return c.name+" layer "+c.gameObject.layer;
        }
        // Along the probe road, to its right, above the ground.
        string Crash16Road(Vector3 p){
            var d=new Vector2(p.x,-p.z)-crash8Origin;
            return $"({Crash8F(Vector2.Dot(d,crash8Along))}, {Crash8F(Vector2.Dot(d,crash8Side))}, {Crash8F(p.y-data.Height(new Vector2(p.x,-p.z)))})";
        }
        void Crash16Touch(Collision hit,Vector3 point,Vector3 normal,float dv,Collider other){
            if(crash16Lines>=160||other==crash16Last&&dv<1.5f)return;
            crash16Last=other;crash16Lines++;
            var up=chassis.rotation*Vector3.up;
            UnityEngine.Debug.Log($"CRASHTRACE step {crash8StepCount}: {Crash16Name(other)} with {hit.GetContact(0).thisCollider.name}, at {Crash16Road(point)} normal {normal:F2}, solver {Crash8F(hit.impulse.magnitude/chassis.mass)} counted {Crash8F(dv)}, approach {Crash8F(hit.relativeVelocity.magnitude)}, before {crash8PreVelocity:F1} after {chassis.linearVelocity:F1}, spin {crash8PreSpin:F1}, car {Crash16Road(chassis.position)} up {Crash8F(up.y)}");
        }

        // -crashFirst: the first crash after a start, frame by frame, then the same one again. The game
        // moves on the real clock. Run with -batchmode, so that a locked screen cannot slow the frames.
        // Metal keeps compiled pipelines per app: for a true first time give the app an unused bundle id.
        IEnumerator Crash16First(){
            testing=true;page=0;crash8Scripted=true;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
            crash8Home=player;
            yield return Crash16Frames(60,null);
            SolidWorldLive=true;trafficNone=true;ResetTraffic();SolidClear();crash8NoParked=true;
            if(!ProbeRoad()){UnityEngine.Debug.Log("CRASHFIRST no straight road");yield break;}
            Crash8Straight();
            crash8Probing=Valley.NewMaterial("Lit");crash8Probing.SetColor("_BaseColor",new Color(.36f,.2f,.15f));
            UnityEngine.Debug.Log($"CRASHFIRST batch {Application.isBatchMode}, warm {Crash8F((float)crash16Warm)} ms, incremental collector {UnityEngine.Scripting.GarbageCollector.isIncremental}");
            for(int round=0;round<2;round++){
                yield return Crash16Hit("wall "+round,()=>Crash8Wall(56,0,9,0));
                yield return Crash16Hit("parked car "+round,()=>{
                    var spot=Crash8At(56,.5f);
                    var other=Crash8Spawn(0,new Vector3(spot.x,data.Height(spot),-spot.y),Crash8Turn(20),default);
                    other.parked=other.wreck=true;other.color=3;
                });
                // What a hit knocks over: the nearest of each kind, felled in front of the car.
                foreach(var source in new[]{Solid8Source.Tree,Solid8Source.Prop,Solid8Source.Mailbox,Solid8Source.Post}){
                    Crash8Clear();Crash8CarsClear();
                    Place(crash8Home,heading);
                    yield return Crash16Frames(90,null);
                    Solid8Slot found=null;float near=80;
                    for(int k=2;k<4;k++)foreach(var slot in solid8Pool[k])
                        if(slot.shape!=null&&slot.shape.source==source&&!slot.shape.dead&&(slot.shape.c-player).magnitude<near){found=slot;near=(slot.shape.c-player).magnitude;}
                    if(found==null){UnityEngine.Debug.Log($"CRASHFIRST {source} {round}: none within 80 m of {Crash16Pools()}");continue;}
                    var way=(found.shape.c-player).normalized;
                    Place(found.shape.c-way*7,Mathf.Atan2(way.x,-way.y));
                    yield return Crash16Frames(90,null);
                    var times=new List<float>();crash16Parts.Clear();
                    if(found.shape!=null)found.breakable.Break(found.t.position,new Vector3(way.x,0,-way.y)*900);
                    yield return Crash16Frames(45,times);
                    Crash16Say(source.ToString().ToLowerInvariant()+" "+round,times,0);
                }
            }
        }
        string Crash16Pools(){
            var kinds=new Dictionary<string,int>();
            for(int k=0;k<4;k++)foreach(var slot in solid8Pool[k])if(slot.shape!=null){var key=k+" "+slot.shape.source;kinds.TryGetValue(key,out int n);kinds[key]=n+1;}
            return string.Join(", ",kinds.Select(p=>p.Key+" "+p.Value));
        }
        readonly List<string> crash16Parts=new List<string>();
        IEnumerator Crash16Frames(int count,List<float> times){
            var watch=new System.Diagnostics.Stopwatch();
            for(int i=0;i<count||times==null&&town.Queued>0&&i<900;i++){
                watch.Restart();
                if(motoring&&crash8Scripted)Motor(Mathf.Min(.05f,Time.unscaledDeltaTime),0,0,false);
                double steps=watch.Elapsed.TotalMilliseconds;
                yield return null;
                double rest=watch.Elapsed.TotalMilliseconds-steps;
                if(Application.isBatchMode)lens.Render();
                if(times==null)continue;
                times.Add(Time.unscaledDeltaTime*1000);
                crash16Parts.Add($"{steps:F0}/{rest:F0}/{watch.Elapsed.TotalMilliseconds-steps-rest:F0}");
            }
        }
        IEnumerator Crash16Hit(string name,Action build){
            Crash8Clear();Crash8CarsClear();
            Crash8Start(20,0,0,0);
            build();
            yield return Crash16Frames(240,null);
            Crash8Start(43,0,0,11);
            crash16Parts.Clear();
            int before=crash8Impacts,wait=0,gc=GC.CollectionCount(0);
            var times=new List<float>();
            while(crash8Impacts==before&&wait++<150)yield return Crash16Frames(1,times);
            int at=times.Count;
            yield return Crash16Frames(60,times);
            Crash16Say(name,times,at,GC.CollectionCount(0)-gc);
        }
        // at: the first frame that could show the hit.
        void Crash16Say(string name,List<float> times,int at,int collections=0){
            var before=times.Take(Mathf.Max(0,at-1)).DefaultIfEmpty(0).ToArray();
            var after=times.Skip(Mathf.Max(0,at-1)).ToArray();
            UnityEngine.Debug.Log($"CRASHFIRST {name}: before worst {before.Max():F1} ms, after worst {after.Max():F1} ms at frame {Array.IndexOf(after,after.Max())}, collections {collections}, frames {string.Join(" ",after.Take(24).Select(f=>f.ToString("F0")))}; steps/rest/draw {string.Join(" ",crash16Parts.Skip(Mathf.Max(0,at-1)).Take(8))}");
        }
    }
}
