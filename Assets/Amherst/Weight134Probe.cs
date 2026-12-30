#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using static Amherst.WorldData;
using Debug=UnityEngine.Debug;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool Weight134Finished;
        const int Weight134Width=296,Weight134Height=350;
        Camera Weight134Camera;
        RenderTexture Weight134Frame;
        Texture2D Weight134Strip;

        void Weight134Picture(int column,Vector2 way,Transform who=null){
            var cam=Weight134Camera;
            cam.CopyFrom(lens);
            cam.enabled=false;
            cam.targetTexture=Weight134Frame;
            cam.rect=new Rect(0,0,1,1);
            cam.aspect=(float)Weight134Width/Weight134Height;
            cam.orthographic=false;
            cam.ResetWorldToCameraMatrix();
            cam.ResetProjectionMatrix();
            Vector3 at=(who?who:walker).position+Vector3.up*.93f;
            Vector3 side=new(-way.y,0,-way.x);
            float gap=3.7f;
            // A tree hid half of the old jog strip. Move in on this side of the obstruction.
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(s.y1<at.y-.68f||s.y0>at.y+.7f)continue;
                Vector2 offset=s.c-Move10Map(at);
                float sAlong=Vector2.Dot(offset,way);
                if(Mathf.Abs(sAlong)>s.Reach+.5f)continue;
                float d=Vector2.Dot(offset,new Vector2(-way.y,way.x));
                if(d>0)gap=Mathf.Min(gap,Mathf.Max(1.25f,d-s.Reach-.15f));
            }
            cam.fieldOfView=2*Mathf.Atan(1.12f/gap)*Mathf.Rad2Deg;
            cam.transform.SetPositionAndRotation(at+side*gap,Quaternion.LookRotation(-side));
            cam.Render();
            var old=RenderTexture.active;
            RenderTexture.active=Weight134Frame;
            Weight134Strip.ReadPixels(new Rect(0,0,Weight134Width,Weight134Height),column*Weight134Width,0,false);
            RenderTexture.active=old;
        }

        // Choose a lane by its actual surface and grade, independently of the timing results.
        bool Weight134Lane(Vector2 center,Weight134Surface kind,float length,out Vector2 at,out Vector2 way){
            at=way=default;
            for(int i=0;i<550;i++){
                var p=center+new Vector2(Valley.Hash01(i,32)-.5f,Valley.Hash01(i,69)-.5f)*170;
                var dir=Direction(Valley.Hash01(i,64)*Mathf.PI*2);
                if(kind==Weight134Surface.Asphalt){
                    if(!RoadNear(p,out var r)||r.width<2)continue;
                    p=r.point;
                    dir=Direction(r.heading)*(i%2==0?1:-1);
                }
                if(town.Tile(p)==null||data.spans.At(p)!=null||town.Blocked(p,.32f))continue;
                Move10Gather(p,6);
                if(Weight134Under(p)!=kind)continue;
                float h=Move10Base(p);
                bool clear=true;
                for(float s=.5f;s<=length;s+=.5f){
                    Vector2 q=p+dir*s;
                    float next=Move10Base(q);
                    if(Mathf.Abs(next-h)>.018f||town.Blocked(q,.32f)||Weight134Under(q)!=kind){clear=false;break;}
                    h=next;
                }
                if(!clear||Move10Run(p,dir,length)<length)continue;
                at=p;way=dir;
                return true;
            }
            return false;
        }

        IEnumerator Weight134Pass(string name,Vector2 at,Vector2 way,float demand,int drive,int tail,
            float cut=0,bool filmStop=false,bool terrain=false){
            Move10Put(at,Heading(way));
            if(name=="ledge")m10SafeY=m10ViewY=m10CamY=m10Y=m10Block.y1;
            folk9Traveler=-1;
            yield return Move10Frames(25);
            var end=new WaitForEndOfFrame();
            if(name=="tap")Weight134Rest();
            bool rear=name=="walk"||name=="jog"||name=="sprint";
            var posture=new Weight134Posture();
            Vector3 firstEye=default,lastEye=default;
            bool framed=true;
            var start=player;
            var hip=activePerson.pelvis.position;
            bool spot=name=="turn",sprint=demand>M10JogSpeed;
            Vector2 next=Move10Turn(way,cut*Mathf.Deg2Rad);
            int first=-1,weight=-1,taken=0,baseSteps=Weight134Motion.Steps,previous=baseSteps,brakeSteps=0;
            int resets=m10Resets,atBrake=0;
            float peak=0,full=-1,turn=-1,stop=-1,slide=0,rise=0,bank=0,effort=0,peakForce=0;
            float high=0,low=0,lastY=m10Y;
            bool grounded=true;
            Vector2 release=start;
            var log=new StringBuilder();
            log.AppendLine("frame,x,south,height,speed,yaw,support,phase,steps,lean,bank,loadN,forceN,mu,surface,slip,hipY,pitch,knee,headLead,leftPlant,rightPlant,heelL,heelR");
            int begin=filmStop||cut!=0&&!spot?drive-2:0;
            int span=name=="tap"?tail:filmStop||cut!=0&&!spot?tail:drive;
            if(spot||name=="down")span=drive+tail;
            if(name=="wall"){begin=42;span=64;}
            if(name=="stairs"||name=="stairs-down"){begin=47;span=drive-48;}
            for(int n=0;n<=drive+tail;n++){
                if(shotCamera)ReleaseCamera();
                bool going=n<drive;
                m10InDir=spot?default:going?way:cut!=0?next:default;
                m10InRun=sprint;
                m10InJog=demand==M10JogSpeed;
                if(spot){
                    // Keep looking at the target after the pivot. The old gaze requested a second 180.
                    heading=Heading(next);gaze=0;
                    if(going){Weight134TurnGoal=heading;Weight134Look=true;}
                }
                yield return end;
                var b=Weight134Motion;
                var ground=Weight134Floor;
                posture.Read(this,name,n,drive,demand);
                float speed=m10Vel.magnitude;
                if(n==drive){release=player;atBrake=b.Steps;}
                if(b.Active&&weight<0&&(activePerson.pelvis.position-hip).sqrMagnitude>6.25e-8f)weight=n;
                if(b.Steps>baseSteps&&first<0)first=n;
                if(previous!=b.Steps){
                    Debug.Log(Move10F($"weight134 {name} step {b.Steps} t={n/60f:F3} speed={b.StepSpeed:F2} length={b.StepLength:F3} support={b.Support}"));
                    previous=b.Steps;
                }
                if(speed>demand-.055f&&full<0)full=n/60f;
                if(n>drive&&peak>.1f&&speed<.04f&&stop<0)stop=(n-drive)/60f;
                if(cut!=0&&turn<0&&Mathf.Abs(Angle(bodyAngle,Heading(next)))<2*Mathf.Deg2Rad&&
                    (spot||n>drive&&Vector2.Dot(m10Vel,next)>.35f))turn=(n-(spot?0:drive))/60f;
                peak=Mathf.Max(peak,speed);
                if(b.Load>0)peakForce=Mathf.Max(peakForce,b.Force/(b.Load*ground.Shoe.Grip));
                else if(b.Force>0)peakForce=2;
                if(b.Slipping)slide+=speed/60;
                effort=Mathf.Max(effort,b.Lift);
                bank=Mathf.Max(bank,Mathf.Abs(b.Bank));
                high=Mathf.Max(high,b.Lean);
                low=Mathf.Min(low,b.Lean);
                rise+=m10Y-lastY;lastY=m10Y;
                grounded&=m10State==M10.Ground;
                log.AppendLine(Move10F($"{n},{player.x:F5},{player.y:F5},{m10Y:F4},{speed:F4},{bodyAngle*Mathf.Rad2Deg:F2},{b.Support},{b.Phase:F4},{b.Steps},{b.Lean:F3},{b.Bank:F3},{b.Load:F1},{b.Force:F1},{ground.Shoe.Grip:F3},{ground.Surface},{b.Slipping},{activePerson.pelvis.position.y:F5},{posture.pitch:F3},{posture.knee:F3},{posture.head:F5},{Weight134Left.Planted},{Weight134Right.Planted},{activePerson.left.ankle.position.y:F5},{activePerson.right.ankle.position.y:F5}"));
                if(taken<8&&n>=begin+Mathf.RoundToInt(taken*(span-1)/7f)){
                    if(rear){
                        framed&=Weight134Behind(taken,out lastEye);
                        if(taken==0)firstEye=lastEye;
                    }
                    Weight134Picture(taken++,way);
                }
                yield return null;
            }
            brakeSteps=Weight134Motion.Steps-atBrake;
            m10InDir=default;
            m10InRun=m10InJog=Weight134Look=false;
            string path=Path.Combine(TestFolder,"weight134-"+name);
            File.WriteAllText(path+".csv",log.ToString());
            Weight134Strip.Apply(false);
            File.WriteAllBytes(path+".png",Weight134Strip.EncodeToPNG());
            if(rear){
                float travel=Vector3.Distance(firstEye,lastEye);
                Move10Line(framed&&travel>.6f,Move10F($"weight134 {name} rear lens travel={travel:F2}m pelvis in frame={framed}"));
                Weight134Rear.Apply(false);
                File.WriteAllBytes(path+"-play.png",Weight134Rear.EncodeToPNG());
            }
            posture.Report(this,name);
            float dist=(player-release).magnitude;
            bool ok=grounded&&m10Resets==resets&&peakForce<=1.001f&&taken==8&&first>=14&&first<=25;
            if(!spot)ok&=weight>=0&&weight<=1;
            if(spot)ok&=turn>=.6f&&turn<=.81f&&(player-start).sqrMagnitude<.0001f;
            else if(cut!=0)ok&=turn>0&&turn<2&&bank>4&&(cut!=180||turn>=1.09f&&turn<=1.53f);
            else if(name=="curb")ok&=rise>.10f&&rise<.22f&&effort>.07f&&stop>0;
            else if(name=="ledge")ok&=Mathf.Abs(rise)<.01f&&stop>0&&
                (release-start).magnitude>1&&(player-start).magnitude<=m10Block.hz+.06f&&dist<.24f;
            else if(terrain)ok&=(player-start).magnitude>1&&stop>0&&
                (name=="down"?rise<-.1f:name=="stairs-down"?rise<-.85f:name=="stairs"?rise>.85f&&effort>.04f:name=="up"?rise>.1f:true);
            else if(name=="wall")ok&=peak>1&&stop>0&&(release-start).magnitude<3.2f;
            else if(name=="tap")ok&=(player-start).magnitude>.04f&&(player-start).magnitude<.33f&&stop>0;
            else{
                ok&=stop>0&&full>0;
                if(sprint)ok&=full>=2.45f&&full<=3.6f&&brakeSteps>=3&&brakeSteps<=4&&dist>=3.48f&&dist<=5.1f;
                else if(demand==M10JogSpeed)ok&=full>=.95f&&full<=1.4f&&brakeSteps==2;
                else ok&=full<=.82f&&brakeSteps==1;
            }
            Move10Line(ok,Move10F($"weight134 {name} loadFrame={weight} first={first/60f:F3}s peak={peak:F2} full={full:F3} stop={stop:F3}s {dist:F3}m steps={brakeSteps} turn={turn:F3} slide={slide:F2} rise={rise:F2} lift={effort:F3} lean={low:F1}/{high:F1} bank={bank:F1} traction={peakForce:F3}"));
        }

        // Reuse the climb probe's solid so the shell and the drawn edge agree.
        IEnumerator Weight134Obstacle(string name,Vector2 lane,Vector2 way,float offset,float length,float height){
            Vector2 center=lane+way*offset;
            float y=Move10Base(name=="curb"?lane+way*(offset-length):center);
            m10Block=new Solid8Shape{source=Solid8Source.Mesh,c=center,axis=new Vector2(-way.y,way.x),
                hx=2,hz=length,walk=M10Radius,y0=y-.2f,y1=y+height};
            m10HasBlock=true;
            var prop=Move10ShowWall();
            try{
                int frames=name=="wall"?117:name=="ledge"?60:146;
                yield return Weight134Pass(name,lane,way,name=="wall"?M10JogSpeed:M10WalkSpeed,frames,46);
            }finally{
                m10HasBlock=false;
                Destroy(prop);
            }
        }

        IEnumerator Weight134Probe(Vector2 lane,Vector2 way){
            if(Valley.Headless||coop16On){Move10Line(false,"weight134 needs an offline graphics player");yield break;}
            Weight134PacketProbe();
            Time.captureFramerate=60;
            trafficNone=true;
            crash8NoParked=true;
            var cam=Weight134Camera=new GameObject("Weight134 side").AddComponent<Camera>();
            cam.enabled=false;
            Weight134Play=new RenderTexture(Weight134RearW,Weight134RearH,24,RenderTextureFormat.ARGB32);
            Weight134Rear=new Texture2D(8*Weight134RearW,Weight134RearH,TextureFormat.RGB24,false);
            Weight134Frame=new RenderTexture(Weight134Width,Weight134Height,24,RenderTextureFormat.ARGB32);
            Weight134Strip=new Texture2D(8*Weight134Width,Weight134Height,TextureFormat.RGB24,false);
            try{
                bool road=false;
                foreach(var area in move10Areas){
                    yield return Move10Visit(area);FolkClear();
                    if(!Weight134Lane(area,Weight134Surface.Asphalt,28,out var p,out var d))continue;
                    lane=p;way=d;road=true;break;
                }
                Move10Line(road,Move10F($"weight134 dry asphalt lane {lane} heading {Heading(way):F3}"));
                yield return Move10Visit(lane);FolkClear();
                Weight134FootSamples=Weight134ActionSamples=0;
                Weight134FootCost=Weight134ActionCost=0;
                int count=m10CostCount;
                double cost=m10CostSum;
                yield return Weight134Pass("tap",lane,way,M10WalkSpeed,1,40);
                yield return Weight134Pass("walk",lane,way,M10WalkSpeed,90,52);
                yield return Weight134Pass("jog",lane,way,M10JogSpeed,121,78);
                yield return Weight134Pass("sprint",lane,way,M10SprintSpeed,208,96);
                yield return Weight134Pass("stop-walk",lane,way,M10WalkSpeed,96,65,filmStop:true);
                yield return Weight134Pass("stop-jog",lane,way,M10JogSpeed,126,90,filmStop:true);
                yield return Weight134Pass("stop-sprint",lane,way,M10SprintSpeed,217,120,filmStop:true);
                yield return Weight134Pass("turn",lane,way,0,45,60,180);
                foreach(int angle in new[]{45,90,180})yield return Weight134Pass("cut-"+angle,lane,way,M10SprintSpeed,203,108,angle);
                double average=(m10CostSum-cost)/Math.Max(1,m10CostCount-count);
                double feet=Move10Ms(Weight134FootCost)/Mathf.Max(1,Weight134FootSamples);
                double actions=Move10Ms(Weight134ActionCost)/Mathf.Max(1,Weight134ActionSamples);
                double total=average+feet+actions;
                Move10Line(total<=.25&&Weight134FootSamples>0&&Weight134ActionSamples>0,
                    Move10F($"weight134 motor {average:F4} feet {feet:F4} actions {actions:F4} combined {total:F4} ms over {m10CostCount-count} updates, limit .25"));
                yield return Weight134Obstacle("wall",lane,way,3,.1f,2.3f);
                yield return Weight134Obstacle("curb",lane,way,3.4f,2,.16f);
                yield return Weight134Obstacle("ledge",lane,way,0,1.22f,.8f);
                yield return Weight134Trials(lane,way);
                foreach(var kind in new[]{Weight134Surface.Grass,Weight134Surface.Concrete,Weight134Surface.Forest,Weight134Surface.Gravel}){
                    bool found=false;
                    foreach(var area in move10Areas){
                        yield return Move10Visit(area);FolkClear();
                        if(!Weight134Lane(area,kind,5,out var p,out var d))continue;
                        yield return Weight134Pass(kind.ToString(),p,d,M10JogSpeed,90,78,terrain:true);
                        found=true;break;
                    }
                    if(!found)Debug.Log($"weight134 no clear 5 m {kind} in survey");
                }
                foreach(bool steps in new[]{false,true}){
                    bool found=false;
                    foreach(var area in steps?new[]{new Vector2(733,-1130)}:move10Areas){
                        yield return Move10Visit(area);FolkClear();
                        if(!Walk23Rise(area,steps?area.x==733?6:55:60,steps,out var p,out var d,out _))continue;
                        Debug.Log(Move10F($"weight134 terrain start={p} direction={d}"));
                        yield return Weight134Pass(steps?"stairs":"up",p,d,M10WalkSpeed,steps?280:190,68,terrain:true);
                        if(steps)yield return Weight134Pass("stairs-down",p+d*3.55f,-d,M10WalkSpeed,245,68,terrain:true);
                        else yield return Weight134Pass("down",p+d*8,-d,M10WalkSpeed,190,108,terrain:true);
                        found=true;break;
                    }
                    Move10Line(found,steps?"weight134 stair flight found":"weight134 grade found");
                }
                Weight134Finished=true;
                Debug.Log($"AMHERST weight134 probe done, fails {move10Fails}");
            }finally{
                cam.targetTexture=null;
                Weight134Play.Release();Destroy(Weight134Play);Destroy(Weight134Rear);
                Weight134Frame.Release();
                Destroy(cam.gameObject);Destroy(Weight134Frame);Destroy(Weight134Strip);
            }
        }
    }
}
#endif
