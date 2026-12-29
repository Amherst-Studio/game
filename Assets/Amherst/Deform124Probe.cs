#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        IEnumerator Deform124Pictures(Wreck31Car target,string name){
            var aim=target.at+target.turn*new Vector3(0,.68f,.08f);
            for(int side=-1;side<=1;side+=2){
                var eye=aim+target.turn*(side<0?new Vector3(-5.2f,1.95f,2.8f):new Vector3(3.9f,3.1f,5.3f));
                HoldCamera(eye,aim,36);CutHistory();
                yield return null;
                yield return Crash8Shot(TestFolder,"deform124-"+name+(side<0?"-left":"-right"),eye,aim);
            }
        }

        IEnumerator Deform124Wait(){
            float end=Time.realtimeSinceStartup+30;
            do { yield return null; } while(Deform124Busy&&Time.realtimeSinceStartup<end);
        }

        // Replay the offline contact patches through the live queue, renderer and garage.
        IEnumerator Deform124Probe(){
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
            yield return Deform124Pictures(target,"before");
            crash8DentWorst=0;
            string[] names={"pole","side","head","roll","small"};
            for(int test=0;test<names.Length;test++){
                string name=names[test];
                var patch=Deform124Solver.Case(test,box);
                float dv=0;
                for(int k=0;k<patch.count;k++)dv+=patch[k].dv;
                int hits=test==4?30:1;
                float first=0,ratio=0,cage=0;
                bool dissipated=true;
                Deform124Solver.Result r=default;
                for(int h=0;h<hits;h++){
                    Deform124Impact(target,patch,Wreck31Damage.Energy(dv),-1);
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
                float bend=test==1?r.left:test==3?r.top:r.front;
                Check(dissipated&&ratio<=1.00001f&&cage<=.02801f&&bend>0,
                    $"{name} hits={hits} last J={r.initial:F1} to {r.remaining:F1} limit={ratio:P1} cage={cage:F3} m bend={bend:F3} m");
                if(test==4)Check(first<.05f&&r.peak>first&&Wreck31Current.Power>0,
                    $"small hits first={first:F3} m final={r.peak:F3} m power={Wreck31Current.Power:F2}");
                var state=wreck31[target.key].deform124;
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
                bool repaired=Wreck31Repair();
                yield return Deform124Wait();
                Check(repaired&&!Deform124Busy&&Wreck31Current==null&&Crash8Deepest==0&&
                    !Crash8LampBroken(1)&&!Crash8LampBroken(-1),name+" shop repair");
            }
            Check(crash8DentWorst>0&&crash8DentWorst<=.6,$"main thread peak={crash8DentWorst:F3} ms");
            ReleaseCamera();
            Debug.Log($"DEFORM124 done failures={failures}");
            Application.Quit(failures==0?0:3);
        }
    }
}
#endif
