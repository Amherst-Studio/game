#if AMHERST_TESTS
using System.Collections;
using System.IO;
using Unity.Jobs;
using UnityEngine;
using S=Amherst.Deform124Solver;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int deform127ImpactFrame=-1;
        double deform127ImpactMs,deform127PeakMs;
        void Deform127Measure(int frame,double milliseconds){
            if(frame==deform127ImpactFrame)milliseconds+=deform127ImpactMs;
            deform127PeakMs=System.Math.Max(deform127PeakMs,milliseconds);
        }

        IEnumerator Deform124Pictures(Wreck31Car target,string name){
            var aim=target.at+target.turn*new Vector3(0,.68f,.08f);
            for(int side=-1;side<=1;side+=2){
                var offset=side<0?new Vector3(-5.6f,1.95f,3.2f):new Vector3(4.3f,3.1f,5.7f);
                if(name=="rear")offset.z=-offset.z;
                if(name=="roll"&&side>0)offset=new Vector3(1.5f,6.6f,2.4f);
                var eye=aim+target.turn*offset;
                HoldCamera(eye,aim,36);CutHistory();
                yield return null;
                yield return Crash8Shot(TestFolder,"deform124-"+name+(side<0?"-left":"-right"),eye,aim);
            }
        }

        IEnumerator Deform124Wait(){
            float end=Time.realtimeSinceStartup+30;
            do { yield return null; } while(Deform124Busy&&Time.realtimeSinceStartup<end);
        }

        // Measure the outer door, not the more deeply bent grid point behind it.
        IEnumerator Deform126FleetProbe(System.Action<bool,string> check){
            var w=new Deform124Worker();
            try{
                w.Init();
                for(int id=0;id<Cars18.Count;id++){
                    var car=new Wreck31Car(1,default,Quaternion.identity,id);
                    var b=Cars18.Body(id);
                    var box=Deform124Bounds(car);
                    var state=new Deform124State{bounds=box};
                    var record=new Wreck31Record{car=car,deform124=state};
                    var shell=town.Deform124Stock(id);var pane=town.Deform124Windows(id);
                    if(!shell||!pane||!shell.isReadable||!pane.isReadable||Cars18.Have21(id)!=id){
                        check(false,$"body {id} missing near mesh");continue;
                    }
                    using var skin=new Deform124Skin(shell,Matrix4x4.identity,box);
                    using var glass=new Deform124Skin(pane,Matrix4x4.identity,box);
                    for(int test=1;test<=3;test++){
                        w.cut126.Clear();w.job.bounds=box;
                        for(int i=0;i<S.Count;i++)w.job.offsets[i]=default;
                        var patch=S.Case(test,box);
                        if(test==1){
                            patch.a.point.z=b.pieces[0].Pivot.z-.54f;
                            patch.a.point.y=Mathf.Min(1,b.height*.53f);
                        }
                        w.job.patch=patch;
                        w.handle=w.job.Schedule();
                        yield return null;
                        w.handle.Complete();
                        state.result=w.job.result[0];record.damage.deform124Parts=state.result.parts;
                        var form=Deform126Form(record);
                        skin.Schedule(w.job.offsets,form);glass.Schedule(w.job.offsets,form);
                        w.handle=skin.Cut126(shell,form,w.cut126,false,false,true,true,default);
                        w.handle=glass.Cut126(pane,form,w.cut126,true,false,false,false,w.handle);
                        yield return null;
                        w.handle.Complete();
                        int removed=0;
                        for(int j=0;j<glass.Triangles.Length;j+=3)
                            if(glass.Shown126[j+1]!=glass.Triangles[j+1]||glass.Shown126[j+2]!=glass.Triangles[j+2])removed++;
                        if(test==1){
                            float depth=0;
                            for(int t=b.bodyIndices;t<b.bodyIndices+b.pieces[0].shell;t++){
                                int i=skin.Triangles[t];var v=skin.Rest[i];
                                if(v.y<b.height*.75f&&v.x< -b.width*.68f)depth=Mathf.Max(depth,skin.Work[i].x-v.x);
                            }
                            check(depth>=.15f&&depth<=.25f&&removed>0&&w.cut126.left.Length>0,
                                $"body {id} side {depth:F3} m, glass faces lost {removed}");
                        }else if(test==2){
                            check((form.flags&S.Grille126)!=0&&w.cut126.bulbL.Length+w.cut126.bulbR.Length>0,
                                $"body {id} broken grille, hood faces {w.cut126.hood.Length/3}");
                        }else check(removed>0&&state.result.top>.12f&&state.result.cage<=.02801f,
                            $"body {id} roof {state.result.top:F3} m, glass faces lost {removed}");
                    }
                }
            }finally{w.Dispose();}
        }

        // Replay the offline contact patches through the live queue, renderer and garage.
        IEnumerator Deform124Probe(){
            if(!Lord127Exclusive("-deform124Probe"))yield break;
            while(!ready||!street13On||!folkReady)yield return null;
            testThrottle=false;page=0;mute=true;crash8Scripted=true;
            Directory.CreateDirectory(TestFolder);
            Coop16OnRoad(coop16Town,0);
            yield return Guns27Wait(2);
            frozenTraffic=true;Guns27Empty();
            // The garage only reloads purchased cars. This change lives in the test save.
            if(!Owned78(0))Grant124(0,0,0);
            SelectVehicle(true);Pose(1);
            if(!crash8Built)Crash8Build();else Crash8Shape();
            Wreck31Forget(Wreck31Active);Wreck31Mend();
            yield return Deform124Wait();
            var target=Wreck31Here();
            var box=Deform124Bounds(target);
            int failures=0;
            void Check(bool ok,string message){
                if(!ok)failures++;
                Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"deform124 "+message);
            }
            yield return Deform126FleetProbe(Check);
            yield return Deform124Pictures(target,"before");
            crash8DentWorst=0;
            string[] names={"pole","side","head","roll","small","rear"};
            for(int test=0;test<names.Length;test++){
                string name=names[test];
                deform127PeakMs=0;
                int firstFrame=Time.frameCount;
                var patch=Deform124Solver.Case(test,box);
                float dv=0;
                for(int k=0;k<patch.count;k++)dv+=patch[k].dv;
                int hits=test==4?30:1;
                float first=0,ratio=0,cage=0;
                bool dissipated=true;
                Deform124Solver.Result r=default;
                for(int h=0;h<hits;h++){
                    deform127ImpactFrame=Time.frameCount;
                    long start=System.Diagnostics.Stopwatch.GetTimestamp();
                    Deform124Impact(target,patch,Wreck31Damage.Energy(dv),-1);
                    deform127ImpactMs=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                    Deform127Measure(deform127ImpactFrame,0);
                    yield return Deform124Wait();
                    if(Deform124Busy||!wreck31.TryGetValue(target.key,out var record)||record.deform124==null){
                        Check(false,$"{name} could not finish hit {h+1}");
                        ReleaseCamera();Application.Quit(3);yield break;
                    }
                    r=record.deform124.result;
                    if(h==0)first=r.peak;
                    ratio=Mathf.Max(ratio,r.ratio);cage=Mathf.Max(cage,r.cage);
                    dissipated&=r.remaining>=0&&r.remaining<r.initial&&r.peak>0;
                }
                float bend=test==1?r.left:test==3?r.top:test==5?r.rear:r.front;
                Check(deform127PeakMs>0&&deform127PeakMs<=1.5,
                    $"{name} impact and queue peak={deform127PeakMs:F3} ms frames={Time.frameCount-firstFrame}");
                Check(dissipated&&ratio<=1.00001f&&cage<=.02801f&&bend>0,
                    $"{name} hits={hits} last J={r.initial:F1} to {r.remaining:F1} limit={ratio:P1} cage={cage:F3} m bend={bend:F3} m");
                if(test==4)Check(first<.05f&&r.peak>first&&Wreck31Current.Power>0,
                    $"small hits first={first:F3} m final={r.peak:F3} m power={Wreck31Current.Power:F2}");
                var state=wreck31[target.key].deform124;
                if(test==1)Check((r.parts&S.LeftDoor)!=0&&bend>=.15f&&bend<=.25f,"side load reaches door latch");
                if(test==3)Check((r.parts&S.Roof126)!=0&&bend>.12f,"roof yields and glazing breaks");
                if(test==5)Check((r.parts&S.Lid126)!=0,"rear latch releases");
                Check(state.meshBytes>0&&Crash8Deepest>0,$"{name} mesh bytes={state.meshBytes} dent={Crash8Deepest:F3} m parts={r.parts}");
                yield return Deform124Pictures(target,name);
                if(test==2){
                    Check(Wreck31Current.cooling>0&&(Crash8LampBroken(1)||Crash8LampBroken(-1)),
                        "head-on affects cooling and headlights");
                    var store=new Valley.Store();
                    Wreck31Save(store);
                    string saved=Wreck31Current.Save();
                    float dent=Crash8Deepest;
                    Wreck31Load(store);
                    yield return Deform124Wait();
                    Check(!Deform124Busy&&Wreck31Current?.deform124?.Length==Deform124Bytes&&Wreck31Current.Save()==saved&&
                        Mathf.Abs(Crash8Deepest-dent)<.002f,"garage restores node offsets and visible depth");
                }
                bool steam=Wreck31Current.Stage>=Wreck31Damage.Step.Steam;
                bool repaired=Wreck31Repair();
                yield return Deform124Wait();
                Check(repaired&&!Deform124Busy&&Wreck31Current==null&&Crash8Deepest==0&&
                    !Crash8LampBroken(1)&&!Crash8LampBroken(-1),name+" shop repair");
                // Let this car's last steam particles expire before the next impact.
                if(steam)yield return new WaitForSeconds(1.7f);
            }
            Check(crash8DentWorst>0&&crash8DentWorst<=.6,$"main thread peak={crash8DentWorst:F3} ms");
            ReleaseCamera();
            Debug.Log($"DEFORM124 done failures={failures}");
            Application.Quit(failures==0?0:3);
        }
    }
}
#endif
