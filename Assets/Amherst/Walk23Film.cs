#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using static Amherst.WorldData;
using Debug=UnityEngine.Debug;

// -detail -moveProbe -walk23Film: the walk from the side, the front, behind and above, one
// sheet of sixteen pictures per view, and every joint in every frame as numbers (walk23-*.csv)
// to measure: steady walk, jog and sprint, starts, stops, turns, a slope, stairs, and
// townspeople.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Walk23Across=16,Walk23Wide=210,Walk23Tall=330;
        static readonly string[] walk23Views={"side","front","back","top"};
        static readonly string[] walk23Bones={"Pelvis","Spine1","Spine2","Head","L Clavicle","R Clavicle","L UpperArm","R UpperArm","L Forearm","R Forearm","L Hand","R Hand",
            "L Thigh","R Thigh","L Calf","R Calf","L Foot","R Foot","L Toe0","R Toe0"};
        Camera walk23Lens;
        RenderTexture walk23Shot;
        Texture2D walk23Sheet;

        void Walk23Take(int column,Vector3 at,Vector2 dir,int columns=Walk23Across){
            if(!walk23Lens){
                walk23Lens=new GameObject("Walk23Film").AddComponent<Camera>();
                walk23Shot=new RenderTexture(Walk23Wide*2,Walk23Tall*2,24,RenderTextureFormat.ARGB32);
                walk23Sheet=new Texture2D(columns*Walk23Wide,walk23Views.Length*Walk23Tall,TextureFormat.RGB24,false);
            }
            walk23Lens.CopyFrom(lens);walk23Lens.enabled=false;walk23Lens.targetTexture=walk23Shot;
            walk23Lens.fieldOfView=25;walk23Lens.rect=new Rect(0,0,1,1);walk23Lens.ResetProjectionMatrix();walk23Lens.ResetWorldToCameraMatrix();
            Vector3 F=new Vector3(dir.x,0,-dir.y),R=Vector3.Cross(Vector3.up,F),aim=at+Vector3.up*.93f;
            var small=RenderTexture.GetTemporary(Walk23Wide,Walk23Tall,0,RenderTextureFormat.ARGB32);
            for(int v=0;v<walk23Views.Length;v++){
                var from=v==0?R*4.9f:v==1?F*4.9f:v==2?-F*4.9f:Vector3.up*4.6f;
                walk23Lens.transform.SetPositionAndRotation(aim+from,Quaternion.LookRotation(-from,v==3?F:Vector3.up));
                walk23Lens.Render();
                Graphics.Blit(walk23Shot,small);
                var was=RenderTexture.active;RenderTexture.active=small;
                walk23Sheet.ReadPixels(new Rect(0,0,Walk23Wide,Walk23Tall),column*Walk23Wide,(walk23Views.Length-1-v)*Walk23Tall,false);
                RenderTexture.active=was;
            }
            RenderTexture.ReleaseTemporary(small);
        }
        void Walk23Save(string name){
            walk23Sheet.Apply(false);
            File.WriteAllBytes(Path.Combine(TestFolder,"walk23-"+name+".png"),walk23Sheet.EncodeToPNG());
            walk23Sheet.SetPixels32(new Color32[walk23Sheet.width*walk23Sheet.height]);
        }
        // One line a frame: time, the body's place, pace and facing, the state, feet the clip has down, then every joint.
        static void Walk23Row(StringBuilder to,float time,Vector3 at,float speed,float facing,string state,int down,int asked,Dictionary<string,Transform> named){
            to.Append(FormattableString.Invariant($"{time:F4},{at.x:F4},{at.y:F4},{at.z:F4},{speed:F3},{facing:F2},{state.Replace(' ','_')},{down},{asked}"));
            foreach(var b in walk23Bones){
                var t=named["Bip01 "+b];var p=t.position;var q=t.rotation;
                to.Append(FormattableString.Invariant($",{p.x:F4},{p.y:F4},{p.z:F4},{q.x:F5},{q.y:F5},{q.z:F5},{q.w:F5}"));
            }
            to.Append('\n');
        }
        // A shoe that takes a small step of its own is not held to the ground.
        static int Walk23Held(int down,in Folk9Foot left,in Folk9Foot right)=>down&~((left.Stepping?1:0)|(right.Stepping?2:0));
        // The most level clear line nearby.
        bool Walk23Level(Vector2 around,out Vector2 at,out Vector2 way,out float grade){
            at=way=default;grade=1;
            for(int i=0;i<1500;i++){
                var p=around+new Vector2(Valley.Hash01(i,61)-.5f,Valley.Hash01(i,67)-.5f)*110;
                var dir=Direction(Valley.Hash01(i,71)*Mathf.PI*2);
                if(town.Blocked(p,.3f)||data.spans.At(p)!=null)continue;
                Move10Gather(p,9);
                float first=Move10Base(p),y=first,most=0;bool ok=true;
                for(float d=.1f;d<15&&ok;d+=.1f){
                    float h=Move10Base(p+dir*d);
                    if(Mathf.Abs(h-y)>.012f||town.Blocked(p+dir*d,.3f))ok=false;
                    y=h;most=Mathf.Max(most,Mathf.Abs(h-first));
                }
                if(ok&&most/15<grade){grade=most/15;at=p;way=dir;}
            }
            return grade<.012f;
        }
        static StringBuilder Walk23Head(){
            var to=new StringBuilder("t,x,y,z,speed,facing,state,down,asked");
            foreach(var b in walk23Bones)foreach(var c in new[]{"x","y","z","qx","qy","qz","qw"})to.Append(',').Append(b.Replace(' ','_')).Append('.').Append(c);
            return to.Append('\n');
        }
        // Sample the capsule after contact and the pelvis after posing. The drive callback runs
        // after Update, so the first row with the new command still shows the previous step.
        struct Move277Measure {
            internal Vector2 previous;
            internal Vector3 pelvis;
            internal Quaternion rotation;
            internal float facing,back,peak,full,approach,firstTurn,releaseYaw,settledYaw,leftBank,rightBank;
            internal int off,first,visible;
            internal bool plant,failed;

            internal void Sample(int n,int change,string name,float target,Vector2 at,float yaw,Transform hip,
                               Vector2 input,bool planting,bool ground,float bank){
                Vector2 delta=at-previous;
                float speed=delta.magnitude*60;
                float turn=Mathf.Abs(Mathf.DeltaAngle(facing,yaw))*60;
                previous=at;facing=yaw;
                if(first==0&&speed>.001f)first=n+1;
                if(visible==0&&((hip.position-pelvis).sqrMagnitude>=.00025f*.00025f||Quaternion.Angle(rotation,hip.rotation)>=5))visible=n+1;
                if(turn>.1f&&firstTurn==0)firstTurn=turn;
                peak=Mathf.Max(peak,turn);
                var forward=Direction(yaw*Mathf.Deg2Rad);
                if(speed>1&&Vector2.Angle(delta,forward)>25)off++;
                back+=Mathf.Max(0,-Vector2.Dot(delta,forward));
                plant|=planting;
                failed|= !ground;
                if(n==change)approach=speed;
                if(n<=change)return;
                if(name=="zigzag"){
                    leftBank=Mathf.Min(leftBank,bank);rightBank=Mathf.Max(rightBank,bank);
                    if(n>change+12)failed|=speed<target*.55f||Vector2.Dot(forward,delta)<=0;
                    return;
                }
                if(name=="release-reversal"){
                    if(n==change+18)releaseYaw=yaw;
                    // The torso can finish the current step but cannot start another turn.
                    if(n>change+18)failed|=planting||Mathf.Abs(Mathf.DeltaAngle(releaseYaw,yaw))>45;
                    if(n==change+36)settledYaw=yaw;
                    if(n>change+36)failed|=Mathf.Abs(Mathf.DeltaAngle(settledYaw,yaw))>1;
                    if(n>change+50)failed|=speed>.05f;
                    return;
                }
                bool circle=name=="small-circle";
                if(circle&&n>change+32)failed|=Mathf.Abs(speed-target)>.08f||turn>245;
                if(full==0&&speed>=target-.03f&&Vector2.Angle(delta,input)<(circle?25:3))full=(n-change)/60f;
            }
        }

        void Move277Result(string name,Move277Measure m,float target,int change){
            bool release=name=="release-reversal",spot=name=="spot-90"||name=="spot-180";
            bool zigzag=name=="zigzag";
            // Allow a planted turn and cap backward drift independently.
            bool pass= !m.failed&&m.off<=(zigzag?32:m.plant?23:8)&&m.back<=.14f&&m.first>0&&m.first<=(spot?48:9)&&m.visible>0&&m.visible<=2;
            if(change>0)pass&=Mathf.Abs(m.approach-target)<.05f;
            if(!zigzag&&!release)pass&=m.full>0;
            if(name=="jog-turn-180")pass&=m.full<=.95f;
            if(spot)pass&=m.peak>=235&&m.peak<=570&&m.firstTurn<m.peak*.6f;
            pass&=m.plant==(release||name=="jog-turn-180"||name=="sprint-turn-180");
            string full=release||zigzag?"n/a":m.full>0?Move10F($"{m.full:F3}s"):"missed";
            Move10Line(pass,Move10F($"walk23 {name} approach={m.approach:F3}/{target:F3} failed={m.failed} over25={m.off} back={m.back:F3}m full={full} first={m.first} visible={m.visible} peak={m.peak:F1}deg/s bank={m.leftBank:F1}/{m.rightBank:F1} plant={m.plant}"));
        }

        // 'warm' frames first; then sixteen pictures, 'every' frames apart, or with 0 spread over one stride.
        IEnumerator Walk23Case(string name,Vector2 start,Vector2 way,int warm,int frames,float every,Action<int> drive,int change=-1,float target=M10JogSpeed){
            Move10Put(start,Heading(way));
            m10InDir=default;m10InRun=m10InJog=false;
            var end=new WaitForEndOfFrame();
            for(int i=0;i<40;i++)yield return null;
            var hip=activePerson.named["Bip01 Pelvis"];
            var measure=new Move277Measure{previous=player,facing=bodyAngle*Mathf.Rad2Deg,pelvis=hip.position,rotation=hip.rotation};
            var log=Walk23Head();int taken=0;float next=warm,phase0=-1;
            for(int n=0;n<frames;n++){
                drive(n);
                if(shotCamera)ReleaseCamera();
                yield return end;
                if(change>=0)measure.Sample(n,change,name,target,player,bodyAngle*Mathf.Rad2Deg,hip,m10InDir,move277Turning&&Mathf.Abs(move277Angle)>125,m10State==M10.Ground,Vector3.SignedAngle(Vector3.up,Vector3.ProjectOnPlane(activePerson.spine.position-hip.position,walker.forward),walker.forward));
                Walk23Row(log,n/60f,walker.position,m10Speed,bodyAngle*Mathf.Rad2Deg,Step20Name+(step20Clip==null?"":"@"+step20Phase.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)),Walk23Held(folk9Gait.contact,folk9Left,folk9Right),m10InDir.sqrMagnitude>.01f?1:0,activePerson.named);
                if(n<warm||taken>=Walk23Across){yield return null;continue;}
                bool take;
                if(every>0)take=n>=next;
                else{
                    // From a landing of the left foot on, a sixteenth of a stride apart.
                    float phase=folk9Gait.phase;
                    if(phase0<0){if(Mathf.Repeat(phase,1)<.1f)phase0=Mathf.Floor(phase);}
                    take=phase0>=0&&Mathf.Repeat(phase-phase0+30,60)-30>=taken/(float)Walk23Across;
                }
                if(take){Walk23Take(taken,walker.position,way);taken++;next+=every;}
                yield return null;
            }
            m10InDir=default;m10InRun=m10InJog=false;
            Walk23Save(name);
            File.WriteAllText(Path.Combine(TestFolder,"walk23-"+name+".csv"),log.ToString());
            if(change>=0)Move277Result(name,measure,target,change);
            Debug.Log(Move10F($"AMHERST walk23 {name}: {taken} pictures, {frames} frames, ended at {m10Speed:F2} m/s, {m10State}"));
        }
        // Ground that rises steadily (steps: by treads) along a clear line.
        bool Walk23Rise(Vector2 around,float reach,bool steps,out Vector2 at,out Vector2 way,out float grade){
            at=way=default;grade=0;float best=0;
            if(steps)return around.x==733&&town.Move277Flight(out at,out way,out grade);
            for(int i=0;i<900;i++){
                var p=around+new Vector2((Valley.Hash01(i,31)-.5f),(Valley.Hash01(i,37)-.5f))*(reach*2);
                var dir=Direction(Valley.Hash01(i,41)*Mathf.PI*2);
                if(town.Blocked(p,.3f)||data.spans.At(p)!=null)continue;
                Move10Gather(p,7);
                const float length=9;
                float y=Move10Base(p),first=y;bool ok=true;
                for(float d=.05f;d<length&&ok;d+=.05f){
                    var q=p+dir*d;float h=Move10Base(q),up=h-y;
                    if(Mathf.Abs(up)>.025f||town.Blocked(q,.26f))ok=false;
                    y=h;
                }
                if(!ok)continue;
                float g=(y-first)/length;
                if(g>best&&g<.2f){best=g;at=p;way=dir;grade=g;}
            }
            return best>.05f;
        }
        IEnumerator Walk23Film(Vector2 lane,Vector2 way){
            if(coop16ServerOn||Valley.Headless)yield break;
            Time.captureFramerate=60;
            // A grade or a tree invalidates a comparison to the dry straight-line cap.
            bool paved=false;
            foreach(var area in move10Areas){
                yield return Move10Visit(area);FolkClear();
                if(!Move277Lane(area,32,out var start,out var forward))continue;
                lane=start+forward*3;
                way=forward;
                paved=true;
                break;
            }
            Move10Line(paved,Move10F($"walk23 clear pavement {lane} bearing {Heading(way):F3}"));
            yield return Move10Visit(lane);FolkClear();
            void Go(Vector2 d,int gait){m10InDir=d;m10InRun=gait==2;m10InJog=gait==1;}
            var side=new Vector2(-way.y,way.x);
            yield return Walk23Case("walk",lane,way,120,420,0,n=>Go(way,0));
            yield return Walk23Case("jog",lane,way,120,330,0,n=>Go(way,1));
            yield return Walk23Case("sprint",lane,way,215,337,0,n=>Go(way,2));
            yield return Walk23Case("walk-start",lane,way,9,150,4,n=>Go(n>=10?way:default,0));
            yield return Walk23Case("jog-start",lane,way,9,120,3,n=>Go(n>=10?way:default,1));
            yield return Walk23Case("walk-stop",lane,way,128,300,4,n=>Go(n<130?way:default,0));
            yield return Walk23Case("jog-stop",lane,way,128,300,4,n=>Go(n<130?way:default,1));
            yield return Walk23Case("turn-90",lane,way,128,260,4,n=>Go(n<130?way:side,0));
            yield return Walk23Case("turn-180",lane,way,128,260,4,n=>Go(n<130?way:-way,0));
            yield return Walk23Case("jog-turn-90",lane,way,98,260,5,n=>Go(n<100?way:side,1),100);
            yield return Walk23Case("jog-turn-180",lane,way,98,255,6,n=>Go(n<100?way:-way,1),100);
            yield return Walk23Case("sprint-turn-180",lane,way,223,520,12,n=>Go(n<225?way:-way,2),225,M10SprintSpeed*Skills16.SprintBoost);
            yield return Walk23Case("spot-90",lane,side,0,145,4,n=>Go(way,1),0);
            yield return Walk23Case("spot-180",lane+way,-way,0,165,5,n=>Go(way,1),0);
            yield return Walk23Case("zigzag",lane,way,98,240,8,n=>Go(n<100?way:(way+((n-100)/24%2==0?side:-side)).normalized,1),100);
            yield return Walk23Case("small-circle",lane,way,0,121,8,n=>Go(Move10Turn(way,n*Mathf.PI/60)*.25f,1),0,M10JogSpeed*.25f);
            yield return Walk23Case("release-reversal",lane,way,98,170,3,n=>Go(n<100?way:n<118?-way:default,1),100);
            foreach(var area in new[]{move10Areas[1],move10Areas[0],new Vector2(-315,1608)}){
                yield return Move10Visit(area);FolkClear();
                if(!Walk23Level(area,out var at,out var on,out float grade))continue;
                Debug.Log(Move10F($"AMHERST walk23 level to {grade*100:F1} % at ({at.x:F1},{at.y:F1})"));
                yield return Walk23Case("level-walk",at,on,120,420,0,n=>Go(on,0));
                yield return Walk23Case("level-jog",at,on,90,240,0,n=>Go(on,1));
                break;
            }
            foreach(bool steps in new[]{false,true})foreach(var area in steps?new[]{new Vector2(733,-1130)}:move10Areas){
                yield return Move10Visit(area);FolkClear();
                if(!Walk23Rise(area,steps?area.x==733?6:55:60,steps,out var at,out var up,out float grade))continue;
                Debug.Log(Move10F($"AMHERST walk23 {(steps?"stairs":"slope")} of {grade*100:F0} % at ({at.x:F1},{at.y:F1}) heading {Heading(up):F2}"));
                yield return Walk23Case(steps?"stairs":"uphill",at,up,steps?50:70,290,steps?13:0,n=>Go(up,0));
                if(!steps)yield return Walk23Case("downhill",at+up*8,-up,70,290,0,n=>Go(-up,0));
                break;
            }
            yield return Walk23Folk(lane,way);
            ReleaseCamera();
            Debug.Log("AMHERST walk23 film done");
        }
        // Townspeople: three paces, near enough for a full skeleton.
        IEnumerator Walk23Folk(Vector2 lane,Vector2 way){
            yield return Move10Visit(move10Areas[1]);FolkClear();
            var end=new WaitForEndOfFrame();
            Vector2 at=default,go=default;
            for(int i=0;i<3000&&go==default;i++){
                var p=player+new Vector2((Valley.Hash01(i,51)-.5f)*90,(Valley.Hash01(i,53)-.5f)*90);
                var dir=Direction(Valley.Hash01(i,57)*Mathf.PI*2);bool ok=true;
                for(float d=0;d<11&&ok;d+=.4f)ok=folkWalks.Kind(p+dir*d)!=FolkWalks.None&&!town.Blocked(p+dir*d,.3f);
                if(ok){at=p;go=dir;}
            }
            if(go==default){Debug.Log("AMHERST walk23 no clear walk for townspeople");yield break;}
            foreach(float pace in new[]{.9f,1.3f,1.7f}){
                FolkClear();
                Move10Put(at-new Vector2(-go.y,go.x)*3.2f+go*6,Heading(go));
                yield return null;
                var f=FolkMake(0,at,Heading(go));
                f.jogger=false;f.act=Doing.None;f.wear=0;f.speed=pace;
                var log=Walk23Head();int taken=0;float phase0=-1,was=0;
                for(int n=0;n<330;n++){
                    f.goal=at+go*30;f.want=f.heading=Heading(go);f.think=9;f.speed=pace;f.pace=1;
                    HoldCamera(data.World(f.map+new Vector2(-go.y,go.x)*4,1.5f),data.World(f.map,1),40);
                    yield return end;
                    if(!f.alive)break;
                    if(f.near<0){yield return null;continue;}
                    var rig=folkPool[f.near];
                    Walk23Row(log,n/60f,rig.body.position,f.vel.magnitude,f.heading*Mathf.Rad2Deg,"Folk",Walk23Held(folk9States[f.near].gait.contact,folk9States[f.near].soles.left,folk9States[f.near].soles.right),1,rig.named);
                    if(n>60&&taken<Walk23Across){
                        if(phase0<0&&f.phase<was)phase0=0;
                        else if(phase0>=0&&f.phase<was)phase0=1;
                        if(phase0>=0&&phase0+f.phase>=taken/(float)Walk23Across){Walk23Take(taken,rig.body.position,go);taken++;}
                    }
                    was=f.phase;
                    yield return null;
                }
                if(f.alive&&f.near>=0){
                    var watch=System.Diagnostics.Stopwatch.StartNew();var on=folkPool[f.near].body.position;
                    for(int k=0;k<600;k++)Folk9Near(f,on,1/60f);
                    Debug.Log(Move10F($"AMHERST walk23 cost of one near person at {pace:F1} m/s: {watch.Elapsed.TotalMilliseconds/600:F4} ms"));
                }
                string name=Move10F($"folk-{pace*10:F0}");
                Walk23Save(name);
                File.WriteAllText(Path.Combine(TestFolder,"walk23-"+name+".csv"),log.ToString());
                Debug.Log(Move10F($"AMHERST walk23 {name}: {taken} pictures, speed {f.vel.magnitude:F2} m/s"));
            }
            FolkClear();
            // Someone of an event or a mission.
            var cast=new Events16Rig();
            Events16CastMake(cast,0,Color.white);
            if(cast.held is CastRig who){
                var log=Walk23Head();int taken=0;
                Move10Put(at-new Vector2(-go.y,go.x)*3.2f+go*6,Heading(go));
                for(int n=0;n<240;n++){
                    var p=at+go*(1.3f*n/60);
                    cast.root.transform.SetPositionAndRotation(data.World(p,folkWalks.Lift(p)+.004f),Quaternion.Euler(0,Heading(go)*Mathf.Rad2Deg,0));
                    Events16CastPose(cast,1.3f,1/60f);
                    HoldCamera(data.World(p+new Vector2(-go.y,go.x)*4,1.5f),data.World(p,1),40);
                    yield return end;
                    Walk23Row(log,n/60f,who.body.position,1.3f,Heading(go)*Mathf.Rad2Deg,"Cast",Walk23Held(cast.gait.contact,cast.soles.left,cast.soles.right),1,who.named);
                    if(n>=80&&taken<Walk23Across&&n>=80+taken*4){Walk23Take(taken,who.body.position,go);taken++;}
                    yield return null;
                }
                Walk23Save("folk-cast");
                File.WriteAllText(Path.Combine(TestFolder,"walk23-folk-cast.csv"),log.ToString());
                UnityEngine.Object.Destroy(cast.root);
            }
        }
    }
}
#endif
