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
        Anim124Sample anim128Probe;
        sealed class Anim124Sample {
            static Transform Anim128Joint(CastRig rig,int i)=>i switch{
                0=>rig.pelvis,1=>rig.spine,2=>rig.head,3=>rig.left.thigh,4=>rig.right.thigh,
                5=>rig.left.knee,6=>rig.right.knee,7=>rig.left.ankle,_=>rig.right.ankle
            };
            struct Anim128Peak {
                internal int frame,sample;
                internal Transform joint;
                internal float mix,feet;
                internal Step20 step131From,step131To;
                internal Step131Weights step131Before,step131After;
            }
            struct Step131Weights {
                internal float blend,left,right,phase;
                internal Folk9Clip clip;
            }
            Step131Weights step131Before,step131After;
            Step20 step131To;
            readonly Anim128Peak[] anim128Peaks=new Anim128Peak[17];
            readonly Quaternion[] anim128Previous=new Quaternion[18];
            readonly float[] anim128Angles=new float[18];
            int anim128DropFrame,anim128DropSign;
            // Compare the same world-space joint before and after contact.
            internal void Anim128Layer(CastRig rig,int layer){
                for(int i=0;i<9;i++){
                    int k=layer*9+i;
                    var now=Anim128Joint(rig,i).rotation;
                    anim128Angles[k]=Quaternion.Angle(anim128Previous[k],now);
                    anim128Previous[k]=now;
                }
            }
            void Anim128Keep(CastRig rig,int slot,int i){
                anim128Peaks[slot]=new Anim128Peak{
                    frame=Time.frameCount,sample=frames-1,joint=Anim128Joint(rig,i),
                    mix=anim128Angles[i],feet=anim128Angles[9+i],
                    step131From=last,step131To=step131To,step131Before=step131Before,step131After=step131After
                };
            }
            internal string Step131Detail(int slot){
                var p=anim128Peaks[slot];
                if(!p.joint)return "";
                var a=p.step131Before;var b=p.step131After;
                string detail=Move10F($" frame={p.frame} sample={p.sample} joint={p.joint.name} {p.step131From}->{p.step131To} weight={a.blend:F4}->{b.blend:F4} outgoing={1-b.blend:F4} incoming={b.blend:F4} gripL={a.left:F3}->{b.left:F3} gripR={a.right:F3}->{b.right:F3}");
                if(b.clip!=null)detail+=Move10F($" clip={a.clip?.name}@{a.phase:F3}->{b.clip.name}@{b.phase:F3} mixer={p.mix:F2} feet={p.feet:F2}");
                return detail;
            }
            internal void Anim128Report(string name){
                for(int i=0;i<anim128Peaks.Length;i++){
                    var p=anim128Peaks[i];
                    if(!p.joint)continue;
                    string label=i==16?"peak":$"{(Step20)(i/4)} to {(Step20)(i%4)}";
                    Debug.Log(Move10F($"anim128 {name} {label}{Step131Detail(i)} final={(i==16?peak:jumps[i]):F2}"));
                }
                Debug.Log(Move10F($"anim128 {name} ankle drop={anim125Drop:F2} mm side={anim128DropSign} frame={anim128DropFrame}"));
            }
            readonly Quaternion[] previous=new Quaternion[9];
            internal readonly float[] jumps=new float[16];
            internal readonly int[] changes=new int[16];
            FootMeasure48 left,right;
            Step20 last;
            bool ready,stepping;
            internal float peak;
            float anim125LeftY,anim125RightY;
            internal float anim125Drop;
            internal int steps,frames;
            internal void Gap(){
                if(!ready)return;
                ready=false;stepping=false;
                left=right=default;
            }
            internal float Slip=>10*Mathf.Max(left.worst,right.worst);
            internal int Plants=>left.steps+right.steps;
            internal void Read(CastRig rig,Step20 state,in Folk9Foot a,in Folk9Foot b,Folk9Fade motion=null){
                frames++;
                step131To=state;
                step131Before=step131After;
                step131After=new Step131Weights{blend=motion?.Step131Weight??rig.steps48.fade48.Step131Weight,left=motion==null?a.Grip:a.Planted?1:0,right=motion==null?b.Grip:b.Planted?1:0};
                // Crowd rigs reuse one mixer, so only the player still owns the sampled layers.
                var pose=rig.person.last;
                if(motion!=null&&pose!=null&&pose.count>0){
                    step131After.clip=pose.layers[0].clip;
                    step131After.phase=pose.layers[0].phase;
                }
                left.Read(rig.left,a,false);right.Read(rig.right,b,false);
                float ly=rig.left.ankle.position.y,ry=rig.right.ankle.position.y;
                float drop=1000*Mathf.Max(anim125LeftY-ly,anim125RightY-ry);
                if(ready&&drop>anim125Drop){
                    anim125Drop=drop;anim128DropFrame=Time.frameCount;
                    anim128DropSign=anim125LeftY-ly>anim125RightY-ry?-1:1;
                }
                anim125LeftY=ly;anim125RightY=ry;
                bool swing=motion!=null?!a.Planted||!b.Planted:a.Stepping||b.Stepping;
                if(swing&&!stepping)steps++;
                stepping=swing;
                float jump=0;int joint=0;
                for(int i=0;i<previous.Length;i++){
                    var now=Anim128Joint(rig,i).rotation;
                    float angle=ready?Quaternion.Angle(previous[i],now):0;
                    if(angle>jump){joint=i;jump=angle;}
                    previous[i]=now;
                }
                if(ready&&last!=state){
                    int k=4*(int)last+(int)state;
                    if(changes[k]==0||jump>jumps[k])Anim128Keep(rig,k,joint);
                    jumps[k]=Mathf.Max(jumps[k],jump);changes[k]++;
                }
                if(jump>peak)Anim128Keep(rig,16,joint);
                peak=Mathf.Max(peak,jump);last=state;ready=true;
            }
        }

        void Anim124Sheet(string name){
            walk23Sheet.Apply(false);
            File.WriteAllBytes(Path.Combine(TestFolder,"anim124-"+name+".png"),walk23Sheet.EncodeToPNG());
        }

        IEnumerator Anim124Case(string name,Vector2 start,Vector2 way,int turn=0,bool jog=false,bool terrain=false){
            Move10Put(start,Heading(way));folk9Traveler=-1;
            var sample=anim128Probe=new Anim124Sample();
            yield return Move10Frames(45);
            var end=new WaitForEndOfFrame();
            int first=0,taken=0,stop=terrain?188:130;
            var origin=player;
            float startYaw=bodyAngle;
            bool spot=turn!=0,idle=name=="idle",reverse=name=="reverse";
            bool freeLook=spot&&turn*Mathf.Deg2Rad<=1.9f,held=true;
            sample.Read(activePerson,step20,folk9Left,folk9Right,fade308);
            // A partial stick requests walking speed.
            Vector2 stick=way*(jog||terrain?1:M10WalkSpeed/M10JogSpeed);
            int gap=spot?Mathf.Max(4,turn/18+1):terrain?18:7;
            bool ground=true;
            var hip=activePerson.pelvis.position;
            int transfer=-1,move132Frame=Time.frameCount;
            for(int n=0;n<(idle?750:spot?155:stop+135);n++){
                if(spot)heading=startYaw+turn*Mathf.Deg2Rad;
                else{
                    m10InDir=idle||n>=stop?default:reverse&&n>=70?-stick:stick;
                    m10InJog=jog&&n<stop;
                }
                yield return end;
                if(spot&&(freeLook||n<34))held&=Mathf.Abs(Angle(startYaw,bodyAngle))<.01f;
                if(transfer<0&&m10Vel.sqrMagnitude>0&&(activePerson.pelvis.position-hip).sqrMagnitude>6.25e-8f)
                    transfer=Time.frameCount-move132Frame;
                if(first==0&&(player-origin).sqrMagnitude>1e-8f){
                    first=n+1;
                }
                ground&=m10State==M10.Ground;
                sample.Read(activePerson,step20,folk9Left,folk9Right,fade308);
                int next=idle?10+taken*100:reverse?66+taken*8:spot?34+taken*gap:terrain?30+taken*gap:
                    taken<4?taken*gap:stop-2+(taken-4)*gap;
                if(taken<8&&n>=next)Walk23Take(taken++,walker.position,way,8);
                yield return null;
            }
            anim128Probe=null;
            sample.Anim128Report(name);
            Anim124Sheet(name);
            float yaw=Mathf.Abs(Angle(startYaw,bodyAngle)*Mathf.Rad2Deg);
            bool ok=idle||freeLook?first==0:spot?Mathf.Abs(turn-yaw)<2&&sample.steps>0&&first==0:first>0&&transfer>=0&&transfer<=1;
            ok&=held;
            for(int i=0;i<16;i++)if(sample.changes[i]>0)
                Debug.Log(Move10F($"anim124 {name} {(Step20)(i/4)} to {(Step20)(i%4)} peak {sample.jumps[i]:F2} degrees/frame"));
            Move10Line(ok&&ground&&taken==8&&sample.Plants>=2&&sample.Slip<15,
                Move10F($"anim124 {name} first={first} yaw={yaw:F1} steps={sample.steps} plants={sample.Plants} worst slide={sample.Slip:F2} mm peak={sample.peak:F2} degrees/frame ground={ground}"));
        }

        static Step20 Anim125FolkState(Folk9State s)=>s.moving48?(s.edge48==null?Step20.Move:Step20.Start):
            s.edge48==null?Step20.Rest:Step20.Stop;

        // Force the short stops and restarts that a random crowd can miss.
        IEnumerator Anim125FolkEdges(Vector2 lane,Vector2 way){
            var cast=new Events16Rig();
            Events16CastMake(cast,0,Color.white);
            if(!(cast.held is CastRig rig)){Move10Line(false,"anim125 missing walker");yield break;}
            var sample=new Anim124Sample();
            var s=rig.steps48;
            const float dt=1/60f;
            for(int n=0;n<340;n++){
                bool move=n>=20&&n<30||n>=42&&n<170;
                if(move)lane+=way*(1.3f*dt);
                cast.root.transform.SetPositionAndRotation(data.World(lane,.004f),Quaternion.Euler(0,Heading(way)*Mathf.Rad2Deg,0));
                rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                FolkSteps48(rig,n*dt,dt,move?1.3f:0,cadence59:1);
                sample.Read(rig,Anim125FolkState(s),s.soles.left,s.soles.right);
                yield return null;
            }
            Destroy(cast.root);
            foreach(int k in new[]{1,7,13,6,11,12})
                Move10Line(sample.changes[k]>0&&sample.jumps[k]<=15,
                    Move10F($"anim125 walker {(Step20)(k/4)} to {(Step20)(k%4)} n={sample.changes[k]} peak={sample.jumps[k]:F2} degrees/frame")+sample.Step131Detail(k));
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
            double sum=0,anim128Peak=0;int frames=0,anim128Frame=0;
            long priorSteer=0,priorSeek=0,priorBody=0;
            int priorCount=0,peakCount=0,peakSample=0;
            double peakSteer=0,peakSeek=0,peakBody=0;
            for(int n=0;n<210;n++){
                HoldCamera(data.World(focus.map+right*4,1.45f),data.World(focus.map,1),40);
                if(n==30){
                    folkCostPeak=0;sum=folkCostSum;frames=folkCostFrames;Move277PeopleCost=Move277PeopleSteps=0;
                    priorCount=stepCount105;priorSteer=stepPart105[1];priorSeek=stepPart105[2];
                }
                yield return end;
                if(n>=30){
                    if(folkCostPeak>anim128Peak){
                        anim128Peak=folkCostPeak;anim128Frame=Time.frameCount;
                        peakSample=n;peakCount=stepCount105-priorCount;
                        peakSteer=Move10Ms(stepPart105[1]-priorSteer);
                        peakSeek=Move10Ms(stepPart105[2]-priorSeek);
                        peakBody=Move10Ms(Move277PeopleCost-priorBody);
                    }
                    priorCount=stepCount105;priorSteer=stepPart105[1];priorSeek=stepPart105[2];priorBody=Move277PeopleCost;
                    minimum=Mathf.Min(minimum,folkAlive);
                    for(int i=0;i<count;i++){
                        var person=folks[i];var sample=people[i];
                        if(!person.alive||person.near<0){sample.Gap();continue;}
                        var rig=folkPool[person.near];var s=rig.steps48;
                        if(!s.visible48||s.frame48!=Time.frameCount||s.seat48>0){sample.Gap();continue;}
                        var state=Anim125FolkState(s);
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
            double additional=Move10Ms(Move277PeopleCost)/System.Math.Max(1,frames);
            Move10Line(Move277PeopleSteps>0&&additional<=.15,Move10F($"anim277 nearby pedestrians {Move277PeopleSteps} steps in {frames} frames, mean pose and feet {additional:F4} ms limit .15"));
            for(int k=0;k<16;k++){
                int changes=0,worst=0;float jump=0;
                for(int i=0;i<count;i++){
                    changes+=people[i].changes[k];
                    if(people[i].jumps[k]>jump){worst=i;jump=people[i].jumps[k];}
                }
                if(changes>0)Move10Line(jump<=15,Move10F($"anim124 crowd {(Step20)(k/4)} to {(Step20)(k%4)} n={changes} peak={jump:F2} degrees/frame")+(jump<=15?"":people[worst].Step131Detail(k)));
            }
            Move10Line(minimum>=20&&frames>0&&mean<=1&&folkCostPeak<=1.8&&taken==8&&plants>1&&slip<=30,
                Move10F($"anim124 crowd min={minimum} frames={frames} mean={mean:F3} peak={folkCostPeak:F3} ms near={seen} plants={plants} slide={slip:F2} mm peak={peak:F2} degrees/frame"));
            Debug.Log(Move10F($"anim128 crowd peak frame={anim128Frame} survey={folkPeakParts.x:F3} spawn={folkPeakParts.y:F3} step={folkPeakParts.z:F3} ms collections={folkPeakParts.w:F0} sample={peakSample} steer={peakSteer:F3}/{peakCount} crossing={peakSeek:F3} body={peakBody:F3}"));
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
            yield return Anim125FolkEdges(lane,way);
            foreach(bool steps in new[]{false,true}){
                bool found=false;
                foreach(var area in steps?new[]{new Vector2(733,-1130)}:move10Areas){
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
            yield return Move10Visit(lane);
            yield return Anim124Crowd();
            walk23Lens.targetTexture=null;walk23Shot.Release();
            Destroy(walk23Lens.gameObject);Destroy(walk23Shot);Destroy(walk23Sheet);
            Debug.Log($"AMHERST anim124 probe done, fails {move10Fails}");
            move132Finished=true;
        }
        bool move132Finished;
    }
}
#endif
