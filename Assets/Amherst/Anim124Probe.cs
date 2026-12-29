#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // -amherstTest -detail -moveProbe -anim124Probe. Use the same four views as the walk recordings.
    public sealed partial class Homecoming
    {
        sealed class Anim124Sample {
            readonly Quaternion[] previous=new Quaternion[9];
            internal readonly float[] jumps=new float[16];
            internal readonly int[] changes=new int[16];
            FootMeasure48 left,right;
            Step20 last;
            bool ready,stepping;
            internal float peak;
            internal int steps,frames;
            internal void Gap(){
                if(!ready)return;
                ready=false;stepping=false;
                left=right=default;
            }
            internal float Slip=>10*Mathf.Max(left.worst,right.worst);
            internal int Plants=>left.steps+right.steps;
            internal void Read(CastRig rig,Step20 state,in Folk9Foot a,in Folk9Foot b){
                frames++;
                left.Read(rig.left,a,false);right.Read(rig.right,b,false);
                bool swing=a.Stepping||b.Stepping;
                if(swing&&!stepping)steps++;
                stepping=swing;
                float jump=0;
                for(int i=0;i<previous.Length;i++){
                    var bone=i switch{
                        0=>rig.pelvis,1=>rig.spine,2=>rig.head,3=>rig.left.thigh,4=>rig.right.thigh,
                        5=>rig.left.knee,6=>rig.right.knee,7=>rig.left.ankle,_=>rig.right.ankle
                    };
                    var now=bone.rotation;
                    if(ready)jump=Mathf.Max(jump,Quaternion.Angle(previous[i],now));
                    previous[i]=now;
                }
                if(ready&&last!=state){
                    int k=4*(int)last+(int)state;
                    jumps[k]=Mathf.Max(jumps[k],jump);changes[k]++;
                }
                peak=Mathf.Max(peak,jump);last=state;ready=true;
            }
        }

        void Anim124Sheet(string name){
            walk23Sheet.Apply(false);
            File.WriteAllBytes(Path.Combine(TestFolder,"anim124-"+name+".png"),walk23Sheet.EncodeToPNG());
        }

        // Historical world rotations in s34-walk/walk23-{walk,jog}-stop.csv, sampled at 60 Hz.
        static float Anim124Before(int change,bool jog)=>change switch{
            1=>jog?.90f:.49f,6=>jog?11.79f:10.14f,11=>jog?9.85f:11.29f,12=>jog?.43f:.11f,_=>-1
        };

        IEnumerator Anim124Case(string name,Vector2 start,Vector2 way,int turn=0,bool jog=false,bool terrain=false){
            Move10Put(start,Heading(way));folk9Traveler=-1;
            yield return Move10Frames(45);
            var end=new WaitForEndOfFrame();
            var sample=new Anim124Sample();
            int first=0,taken=0,stop=terrain?188:130;
            var origin=player;
            float startYaw=bodyAngle;
            bool spot=turn!=0,idle=name=="idle",reverse=name=="reverse";
            // Use the stick radius that requests a walk through Move33.Demand.
            Vector2 stick=way*(jog||terrain?1:Move33.Walk/Move33.Jog);
            int gap=spot?Mathf.Max(4,turn/18+1):terrain?18:7;
            bool ground=true;
            for(int n=0;n<(idle?750:spot?155:stop+135);n++){
                if(spot)heading=startYaw+turn*Mathf.Deg2Rad;
                else{
                    m10InDir=idle||n>=stop?default:reverse&&n>=70?-stick:stick;
                    m10InJog=jog&&n<stop;
                }
                yield return end;
                if(first==0&&(player-origin).sqrMagnitude>1e-8f)first=n+1;
                ground&=m10State==M10.Ground;
                sample.Read(activePerson,step20,folk9Left,folk9Right);
                int next=idle?10+taken*100:reverse?66+taken*8:spot?21+taken*gap:terrain?30+taken*gap:
                    taken<4?taken*gap:stop-2+(taken-4)*gap;
                if(taken<8&&n>=next)Walk23Take(taken++,walker.position,way,8);
                yield return null;
            }
            Anim124Sheet(name);
            float yaw=Mathf.Abs(Angle(startYaw,bodyAngle)*Mathf.Rad2Deg);
            bool ok=idle?first==0:spot?Mathf.Abs(turn-yaw)<2&&sample.steps>=2&&first==0:first>0&&first<=2;
            if(!spot&&!idle&&!reverse)ok&=sample.changes[1]>0&&sample.changes[6]>0&&sample.changes[11]>0&&sample.changes[12]>0;
            for(int i=0;i<16;i++){
                if(sample.changes[i]==0)continue;
                float before=name switch{
                    "stairs"=>i==1?.49f:i==6?9.58f:-1,
                    "slope"=>i==1?.41f:i==6?13.8f:-1,
                    "downhill"=>i==1?.65f:i==6?8.14f:-1,
                    "walk" or "jog"=>Anim124Before(i,jog),
                    _=>-1
                };
                string old=before<0?"n/a":Move10F($"{before:F2}");
                Move10Line(sample.jumps[i]<=15,Move10F($"anim124 {name} {(Step20)(i/4)} to {(Step20)(i%4)} degrees/frame archived {old} now {sample.jumps[i]:F2}"));
            }
            Move10Line(ok&&ground&&taken==8&&sample.Plants>=2&&sample.Slip<=(terrain?30:20),
                Move10F($"anim124 {name} first={first} yaw={yaw:F1} steps={sample.steps} plants={sample.Plants} worst slide={sample.Slip:F2} mm peak={sample.peak:F2} degrees/frame ground={ground}"));
        }

        IEnumerator Anim124Crowd(){
            yield return Move10Visit(move10Areas[1]);
            FolkClear();folkPrefill=folkTarget=0;folkCheck=anchorClock=1e6f;
            int count=0;
            for(int i=0;i<2400&&count<20;i++){
                var point=player+new Vector2(Valley.Hash01(i,41)-.5f,Valley.Hash01(i,53)-.5f)*32;
                if(folkWalks.Kind(point)==FolkWalks.None||town.Blocked(point,.35f)||!FolkFree(point,1))continue;
                float distance=FolkBestRun(point,out float bearing);
                if(distance<3)continue;
                var f=FolkMake(count++,point,bearing);
                f.goal=point+Direction(bearing)*distance;f.think=2;f.speed=1.32f;
            }
            if(count<20){Move10Line(false,$"anim124 found only {count} clear walks");yield break;}
            var focus=folks[0];
            var way=Direction(focus.heading);
            var right=new Vector2(-way.y,way.x);
            var end=new WaitForEndOfFrame();
            var people=new Anim124Sample[count];
            for(int i=0;i<count;i++)people[i]=new Anim124Sample();
            float slip=0,peak=0;
            int taken=0,seen=0,minimum=int.MaxValue,plants=0;
            double sum=0;int frames=0;
            for(int n=0;n<210;n++){
                HoldCamera(data.World(focus.map+right*4,1.45f),data.World(focus.map,1),40);
                if(n==30){folkCostPeak=0;sum=folkCostSum;frames=folkCostFrames;}
                yield return end;
                if(n>=30){
                    minimum=Mathf.Min(minimum,folkAlive);
                    for(int i=0;i<count;i++){
                        var person=folks[i];var sample=people[i];
                        if(!person.alive||person.near<0){sample.Gap();continue;}
                        var rig=folkPool[person.near];var s=rig.steps48;
                        if(!s.visible48||s.frame48!=Time.frameCount||s.seat48>0){sample.Gap();continue;}
                        var state=s.moving48?(s.edge48==null?Step20.Move:Step20.Start):
                            s.edge48==null?Step20.Rest:Step20.Stop;
                        if(sample.frames==0)seen++;
                        int before=sample.Plants;
                        sample.Read(rig,state,s.soles.left,s.soles.right);
                        plants+=sample.Plants-before;
                        slip=Mathf.Max(slip,sample.Slip);peak=Mathf.Max(peak,sample.peak);
                        if(i==0&&taken<8&&n>=30+taken*12)Walk23Take(taken++,rig.body.position,way,8);
                    }
                }
                yield return null;
            }
            frames=folkCostFrames-frames;
            double mean=(folkCostSum-sum)/System.Math.Max(1,frames);
            for(int k=0;k<16;k++){
                int changes=0;float jump=0;
                for(int i=0;i<count;i++){
                    changes+=people[i].changes[k];jump=Mathf.Max(jump,people[i].jumps[k]);
                }
                if(changes>0)Move10Line(jump<=15,Move10F($"anim124 crowd {(Step20)(k/4)} to {(Step20)(k%4)} n={changes} peak={jump:F2} degrees/frame"));
            }
            Move10Line(minimum>=20&&frames>0&&mean<=1&&folkCostPeak<=1.8&&taken==8&&plants>1&&slip<=30,
                Move10F($"anim124 crowd min={minimum} frames={frames} mean={mean:F3} peak={folkCostPeak:F3} ms near={seen} plants={plants} slide={slip:F2} mm peak={peak:F2} degrees/frame"));
            if(taken==8)Anim124Sheet("crowd");
            ReleaseCamera();FolkClear();
        }

        IEnumerator Anim124Probe(Vector2 lane,Vector2 way){
            if(Valley.Headless||coop16On){Move10Line(false,"anim124 needs an offline camera");yield break;}
            Time.captureFramerate=60;
            yield return Anim124Case("walk",lane,way);
            yield return Anim124Case("jog",lane,way,jog:true);
            yield return Anim124Case("reverse",lane,way,jog:true);
            yield return Anim124Case("idle",lane,way);
            foreach(int turn in new[]{45,90,180})yield return Anim124Case("spot-"+turn,lane,way,turn);
            foreach(bool steps in new[]{false,true}){
                bool found=false;
                foreach(var area in steps?new[]{new Vector2(733,-1130),move10Areas[2],move10Areas[3]}:move10Areas){
                    yield return Move10Visit(area);FolkClear();
                    if(!Walk23Rise(area,steps?area.x==733?6:55:60,steps,out var at,out var up,out float grade))continue;
                    found=true;
                    Debug.Log(Move10F($"anim124 grade={grade:F3} at {at}"));
                    yield return Anim124Case(steps?"stairs":"slope",at,up,terrain:true);
                    if(!steps)yield return Anim124Case("downhill",at+up*8,-up,terrain:true);
                    break;
                }
                Move10Line(found,steps?"anim124 stairs":"anim124 slope");
            }
            yield return Anim124Crowd();
            walk23Lens.targetTexture=null;walk23Shot.Release();
            Destroy(walk23Lens.gameObject);Destroy(walk23Shot);Destroy(walk23Sheet);
            Debug.Log($"AMHERST anim124 probe done, fails {move10Fails}");
        }
    }
}
#endif