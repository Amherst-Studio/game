#if AMHERST_TESTS
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Solid8Shape Weight134Wedge;
        Weight134Surface? Weight134SoleTest;
        bool Weight134Sight;

        IEnumerator Weight134Trials(Vector2 at,Vector2 way){
            foreach(string trial in new[]{"crouch","jump","fight","aim","fatigue","hard-land","wedge","trip"})
                yield return Weight134Trial(trial,at,way);
            yield return Weight134VaultTest(at,way,.88f,true,"vault");
            yield return Weight134VaultTest(at,way,.5f,false,"vault-low-stand");
            yield return Weight134VaultTest(at,way,1.2f,false,"vault-high-stand");
            yield return Weight134VaultTest(at,way,.5f,true,"vault-low-run");
            yield return Weight134VaultTest(at,way,1.2f,true,"vault-high-run");
            yield return Weight134WalkerTest(at,way);
            for(int n=1;n<=6;n++)yield return Weight134CatchTest("push-"+n,at,way,n);
            yield return Weight134CatchTest("rail",at,way,6);
            yield return Weight134CatchTest("wall-push",at,way,6);
            yield return Weight134CatchTest("door",at,way,1);
            // Isolate traction on the same measured road. These are labeled shoe tests, not map samples.
            for(var kind=Weight134Surface.Asphalt;kind<=Weight134Surface.Metal;kind++)
                yield return Weight134BrakeTest(at,way,kind);
        }

        Solid8Shape Weight134Box(Vector2 at,Vector2 way,float extent,float height){
            float y=Move10Base(at);
            return new Solid8Shape{source=Solid8Source.Mesh,c=at,axis=new Vector2(-way.y,way.x),
                hx=2,hz=extent,walk=M10Radius,y0=y-.2f,y1=y+height};
        }

        bool Weight134OnRail(BodySide arm){
            var at=Weight134Pad(arm);
            return Mathf.Abs(at.y-m10Block.y1)<.025f&&m10Block.Distance(Move10Map(at),out _)<=.01f&&
                Mathf.Abs(Vector3.Dot(Along77(arm).normalized,Vector3.up))<.20f;
        }

        IEnumerator Weight134CatchTest(string name,Vector2 at,Vector2 way,int kick){
            var end=new WaitForEndOfFrame();
            bool rail=name=="rail"||name=="wall-push",door=name=="door";
            bool fall=kick>=5&&!rail;
            Move10Put(at,Heading(way));
            GameObject prop=null;
            if(rail){
                m10HasBlock=true;
                m10Block=Weight134Box(at+way*.55f,way,.105f,name=="rail"?1.13f:2.2f);
                prop=Move10ShowWall();
            }
            try{
                yield return Move10Frames(32);
                int catches=Weight134Catches,braces=Weight134Braces,falls=Weight134Falls;
                int rises=m10Recovered,restores=m10Resets,failed=m10Forced;
                int photos=0,steps=0,planted=0,frame=-1,railFrames=0;
                float spread=0,reach=0,brace=0,rest=0,hand=0;
                float force=Weight134Motion.Mass*kick;
                var trace=new StringBuilder("frame,x,south,speed,capture,step,loaded,spread,brace,fallTime,doll,rising,handChange,leftChange,headChange,leftFootChange,rightFootChange\n");
                var wrist=activePerson.right.wrist.position;
                var leftWrist=activePerson.left.wrist.position;
                var skull=activePerson.head.position;
                var leftFoot=activePerson.left.ankle.position;
                var rightFoot=activePerson.right.ankle.position;
                var root=walker.position;
                if(door){
                    prop=Weight134Marker();
                    var panel=prop.transform;
                    panel.SetPositionAndRotation(new Vector3(at.x,m10Y+.98f,-at.y)-Hit132World(way)*.19f,
                        Quaternion.LookRotation(Vector3.Cross(Vector3.up,Hit132World(way))));
                    panel.localScale=new Vector3(.095f,.88f,.96f);
                    var open=new Neighborhood.Open18{on=true,shown52=new[]{panel},at=panel.position,
                        panels52=new[]{new Doors18.Panel52{box=new Bounds(default,Vector3.one)}}};
                    open.door[0]=.64f;
                    Weight134Door(open);
                }else Weight134Impact(way*force,1.26f);
                for(int n=0;n<(fall?878:107);n++){
                    yield return end;
                    var b=Weight134Motion;
                    bool down=m10Doll!=null,rising=down&&m10Doll.rising;
                    float gap=(b.Capture-b.Center).Length();
                    var shift=walker.position-root;
                    float Change(Transform joint,ref Vector3 last){
                        var now=joint.position;
                        float distance=(now-last-shift).magnitude;
                        last=now;
                        return distance;
                    }
                    float delta=Change(activePerson.right.wrist,ref wrist);
                    float leftDelta=Change(activePerson.left.wrist,ref leftWrist);
                    float headDelta=Change(activePerson.head,ref skull);
                    float leftStep=Change(activePerson.left.ankle,ref leftFoot);
                    float rightStep=Change(activePerson.right.ankle,ref rightFoot);
                    root=walker.position;
                    if(m10Recovered>rises){
                        if(frame<0)frame=n;
                        hand=Mathf.Max(hand,delta);
                    }
                    trace.AppendLine(Move10F($"{n},{player.x:F4},{player.y:F4},{b.Speed:F4},{gap:F4},{b.Recoveries},{b.Planted},{b.Spread:F3},{Weight134Brace:F3},{Weight134Lost:F3},{down},{rising},{delta:F4},{leftDelta:F4},{headDelta:F4},{leftStep:F4},{rightStep:F4}"));
                    steps=Mathf.Max(steps,b.Recoveries);
                    spread=Mathf.Max(spread,b.Spread);
                    reach=Mathf.Max(reach,gap);
                    brace=Mathf.Max(brace,Weight134Brace);
                    if(b.Recovering&&b.Planted&&(Weight134Left.Planted||Weight134Right.Planted))planted++;
                    if(name=="rail"&&Weight134OnRail(activePerson.left)&&Weight134OnRail(activePerson.right))railFrames++;
                    if(!down&&m10Vel.magnitude<.04f&&!b.Active&&rest==0)rest=(n+1)/60f;
                    bool shoot=fall?photos switch{
                        0=>true,1=>n>=3,2=>n>=6,3=>down,4=>down&&m10LimpTime>.42f,
                        5=>rising,6=>frame>=0,7=>frame>=0&&n-frame>=25,_=>false
                    }:photos<8&&n>=Mathf.RoundToInt(photos*(kick>=3&&!rail?9:5.5f));
                    if(shoot)Weight134Picture(photos++,way);
                    yield return null;
                    if(frame>=0&&n-frame>=30)break;
                }
                File.WriteAllText(Path.Combine(TestFolder,"weight134-"+name+".csv"),trace.ToString());
                if(photos==8)Weight134SaveStrip(name);
                bool ok=photos==8&&catches+1==Weight134Catches&&m10Resets==restores&&failed==m10Forced;
                if(fall)ok&=falls+1==Weight134Falls&&rises+1==m10Recovered&&hand<.17f&&steps==(kick==5?4:0);
                else ok&=falls==Weight134Falls&&steps>=1&&steps<=4&&planted>0&&rest>0&&rest<1.55f&&spread>.32f&&
                    (rail?Weight134Braces==braces+1&&brace>.55f:door||steps==kick);
                if(name=="rail")ok&=railFrames>=6;
                Move10Line(ok,Move10F($"weight134 {name} railFrames={railFrames} capture={reach:F3}m recovery={steps} loadFrames={planted} arms={spread:F2} brace={brace:F2} rest={rest:F2}s distance={(player-at).magnitude:F3}m falls={Weight134Falls-falls} stood={frame} hand={hand:F3}"));
            }finally{
                m10HasBlock=false;
                if(prop)Destroy(prop);
            }
        }

        IEnumerator Weight134Trial(string name,Vector2 at,Vector2 way){
            var end=new WaitForEndOfFrame();
            bool tired=name=="fatigue",low=name=="crouch",jump=name=="jump",fall=name=="hard-land";
            bool aim=name=="aim",fight=name=="fight",trip=name=="trip",wedge=name=="wedge";
            Vector2 across=new(-way.y,way.x);
            int count=tired?284:trip||wedge?202:137;
            int prior=arms29Held;
            GameObject prop=null,second=null;
            Move10Put(at,Heading(way));
            try{
                if(wedge){
                    var corner=at+way*3.3f;
                    var left=Move10Turn(way,.59f);
                    var right=Move10Turn(way,-.59f);
                    m10Block=Weight134Box(corner+left*.08f,left,.08f,2.3f);
                    m10HasBlock=true;
                    second=Move10ShowWall();
                    Weight134Wedge=m10Block;
                    m10Block=Weight134Box(corner+right*.08f,right,.08f,2.3f);
                    prop=Move10ShowWall();
                }else if(trip){
                    m10Block=Weight134Box(at+way*11.5f,way,5.5f,.184f);
                    m10Block.y1=Move10Base(at+way*6)+.184f;
                    m10HasBlock=true;
                    prop=Move10ShowWall();
                }
                yield return Move10Frames(24);
                if(tired)Weight134Motion.Effort.Work=24;
                if(aim||fight){
                    Arms29Give(aim?7:2,20);
                    Arms29Draw(aim?7:2);
                    Weight134Sight=aim;
                    yield return Move10Frames(25);
                }
                if(fall){m10State=M10.Air;m10Time=m10Vy=0;m10Y+=2.25f;m10Peak=m10Y;}
                float initial=activePerson.pelvis.position.y;
                float speed1=0,peak=0,lowest=0,stance=0,load=0,shake=0,miss=0;
                int hits=Weight134Catches,trips=Weight134Trips,resets=m10Resets,falls=Weight134Falls;
                int quick=0,air=-1,hit=-1,photos=0,recovery=0,held=0,grips=0;
                float gripError=0;
                var blocked=at;
                var dir=aim||fight?across:way;
                int start=trip?103:fall?22:0;
                int span=trip?68:fall?67:wedge?130:tired?269:jump?64:115;
                for(int n=0;n<count;n++){
                    if(low)Weight134Crouched=n<74;
                    if(fight)street13SinceSwing=.2f;
                    if(aim&&n==48)Weight134Impact(-dir*81,1.28f,wound:true);
                    m10InJump=jump&&n==0;
                    m10InRun=tired||wedge||trip;
                    m10InDir=fall||jump?default:low?n>=20&&n<58?dir:default:
                        n<(wedge?count:trip?150:tired?205:69)?dir:default;
                    yield return end;
                    var b=Weight134Motion;
                    peak=Mathf.Max(peak,b.Speed);
                    if(n==59)speed1=b.Speed;
                    if(n<20)lowest=Mathf.Max(lowest,initial-activePerson.pelvis.position.y);
                    if(n==count-1)miss=initial-activePerson.pelvis.position.y;
                    stance=Mathf.Max(stance,Weight134Lower);
                    load=Mathf.Max(load,b.Effort.Fatigue);
                    if(b.ShortStep)quick++;
                    if(aim?guns27Aiming&&arms29Held==7:fight&&arms29Held==2)held++;
                    if(aim&&n>=48&&n<76&&poseRow70==7){
                        var grip=WeaponGrip81(7);
                        var pistol=arms29Pose.MultiplyPoint3x4(grip.right77);
                        var palm=Center77(activePerson.right,grip.radius77*arms29Pose.lossyScale.x);
                        grips++;
                        gripError=Mathf.Max(gripError,Vector3.Distance(pistol,palm));
                    }
                    if(m10State==M10.Air&&air<0)air=n;
                    if(hits!=Weight134Catches&&hit<0)hit=n;
                    recovery=Mathf.Max(recovery,b.Recoveries);
                    if(n==count-36)blocked=player;
                    if(n>count-36)shake=Mathf.Max(shake,(player-blocked).magnitude);
                    if(photos<8&&n>=start+Mathf.RoundToInt(photos*span/7f))Weight134Picture(photos++,dir);
                    yield return null;
                }
                bool ok=photos==8&&resets==m10Resets&&falls==Weight134Falls&&m10State==M10.Ground;
                if(low)ok&=lowest>.145f&&stance>.98f&&Weight134Lower<.01f&&Mathf.Abs(miss)<.09f&&peak<=1.22f;
                if(jump)ok&=air>=6&&air<=10&&lowest>.012f;
                if(fall)ok&=hit>0&&hit<69&&recovery>=1&&recovery<=4;
                if(aim||fight)ok&=held>55&&quick>45&&peak>.82f&&peak<=(aim?1.66f:3.66f)&&
                    Mathf.Abs(Vector2.Dot(player-at,way))<.22f;
                if(aim)Move10Line(grips==28&&gripError<.008f&&hit==48&&recovery>=1,
                    Move10F($"weight134 aimed recoil grip={gripError*1000:F2} mm over {grips} frames, limit 8 mm, hit={hit} catches={recovery}"));
                if(tired)ok&=load>.8f&&peak>5.25f&&peak<6.84f&&speed1<2.96f;
                if(trip)ok&=Weight134Trips==trips+1&&hit>0&&recovery>=1&&recovery<=4;
                if(wedge)ok&=shake<.008f&&m10Vel.magnitude<.075f&&(player-at).magnitude>2;
                if(photos==8)Weight134SaveStrip(name);
                Move10Line(ok,Move10F($"weight134 {name} peak={peak:F2} speed1={speed1:F2} exhausted={load:F2} crouch={stance:F2} dip={lowest:F3} end={miss:F3} airFrame={air} impact={hit} catches={recovery} quick={quick} held={held} drift={shake:F4}"));
            }finally{
                Weight134Sight=m10InJog=m10InRun=m10InJump=m10HasBlock=false;
                Weight134Wedge=null;
                m10InDir=default;
                street13SinceSwing=9;
                if(aim||fight)Arms29Draw(prior);
                if(aim)Hit132Clear();
                if(prop)Destroy(prop);
                if(second)Destroy(second);
            }
        }

        IEnumerator Weight134VaultTest(Vector2 at,Vector2 way,float height,bool run,string strip){
            Move10Put(at,Heading(way));
            m10Block=Weight134Box(at+way*(run?4.75f:.64f),way,.09f,height);
            if(!run)m10Block.y1=m10Y+height;
            m10HasBlock=true;
            var prop=Move10ShowWall();
            try{
                yield return Move10Frames(18);
                var end=new WaitForEndOfFrame();
                int vaults=m10Vaults,resets=m10Resets,photos=0,began=-1,left=-1,landed=-1;
                float arrival=100,gripTravel=0,nearest=10,worst=0;
                int planted=0,continuous=0,previous=-1;
                Vector3 lastPalm=default;
                bool saved=false;
                var across=new Vector2(-way.y,way.x);
                for(int n=0;n<260;n++){
                    m10InRun=run&&left<0;
                    m10InJump=!run&&n==0;
                    m10InDir=left<0?(run?way:default):n==left+15?across:default;
                    yield return end;
                    if(Weight134Order.Taking&&began<0)began=n;
                    if(m10State==M10.Vault){
                        if(left<0)left=n;
                        var hand=Weight134Pad(activePerson.right);
                        float miss=(hand-Weight134VaultPoint(activePerson)).magnitude;
                        nearest=Mathf.Min(nearest,miss);
                        float phase=m10Time/m10Length;
                        if(phase>=.25f&&phase<=.46f)worst=Mathf.Max(worst,miss);
                        if(miss<=.028f&&Weight134OnRail(activePerson.right)){
                            if(previous==n-1)gripTravel=Mathf.Max(gripTravel,(lastPalm-hand).magnitude);
                            continuous=previous==n-1?continuous+1:1;
                            planted=Mathf.Max(planted,continuous);
                            lastPalm=hand;previous=n;
                        }
                    }
                    if(left>=0&&m10State==M10.Ground&&landed<0){
                        landed=n;
                        arrival=(player-m10To).magnitude;
                        saved=Weight134Order.Queued;
                    }
                    int sample=photos switch{0=>0,1=>11,2=>21,3=>26,4=>30,5=>40,6=>58,_=>79};
                    if(began>=0&&photos<8&&n-began>=sample)Weight134Picture(photos++,way);
                    yield return null;
                    if(landed>=0&&n>landed+42)break;
                }
                if(photos==8)Weight134SaveStrip(strip);
                Move10Line(photos==8&&m10Resets==resets&&m10Vaults==vaults+1&&began>=0&&left-began>=4&&
                    left-began<=8&&landed>left+40&&arrival<.025f&&saved&&!Weight134Order.Queued&&planted>=4&&gripTravel<.025f&&worst<=.028f,
                    Move10F($"weight134 {strip} load={began} launch={left} land={landed} mark={arrival:F4}m tapHeld={saved} planted={planted} palmMiss={nearest*1000:F1}mm palmMotion={gripTravel*1000:F1}mm worstHold={worst*1000:F1}mm"));
            }finally{
                m10InDir=default;m10InRun=m10HasBlock=false;Destroy(prop);
            }
        }

        IEnumerator Weight134WalkerTest(Vector2 at,Vector2 way){
            Move10Put(at,Heading(way));
            FolkClear();
            Folk person=null;
            int slot=-1;
            for(int i=0;i<12;i++){
                var who=FolkMake(i,at+way*2.68f,Heading(-way));
                if((who.wear&Child22)==0&&Weight134Near(who)&&who.act==Doing.None){
                    slot=i;person=who;break;
                }
                FolkRemove(i);
            }
            if(person==null){Move10Line(false,"weight134 adult contact fixture unavailable");yield break;}
            try{
                person.state=FolkState.Standing;
                person.think=person.clock=8;
                person.pace=0;
                person.vel=default;
                var end=new WaitForEndOfFrame();
                int impacts=Weight134Catches,falls=Weight134Falls,steps=0,other=0,photos=0,touch=-1;
                float distance=0,guard=0;
                yield return Move10Frames(24);
                var origin=person.map;
                for(int n=0;n<155;n++){
                    m10InJog=true;m10InDir=touch<0?way:default;
                    yield return end;
                    if(touch<0&&Weight134Catches!=impacts)touch=n;
                    if(touch<0&&Weight134Shield>.6f){
                        var side=Weight134Side<0?activePerson.left:activePerson.right;
                        var hand=side.wrist.position;
                        if(hand.y>walker.position.y+1.02f)
                            guard=Mathf.Max(guard,Vector3.Dot(hand-side.upper.position,walker.forward));
                    }
                    steps=Mathf.Max(steps,Weight134Motion.Recoveries);
                    other=Mathf.Max(other,person.Weight134Walk.body.Recoveries);
                    distance=Mathf.Max(distance,(person.map-origin).magnitude);
                    if(photos<8&&n>=61+photos*8)Weight134Picture(photos++,way);
                    yield return null;
                }
                if(photos==8)Weight134SaveStrip("person");
                Move10Line(photos==8&&Weight134Catches==impacts+1&&Weight134Falls==falls&&touch>0&&steps>=1&&steps<=4&&
                    guard>.16f&&other>=1&&other<=4&&distance>.035f&&person.rag==null,
                    Move10F($"weight134 adult contact frame={touch} forearm={guard:F3}m player={steps} pedestrian={other} displacement={distance:F3}m"));
            }finally{
                m10InDir=default;m10InJog=false;
                if(person.alive)FolkRemove(slot);
            }
        }

        struct Weight134StopSample {
            internal int ticks,step;
            internal float phase,grade,riser,speed,load,force,travel;
            internal double predicted,velocity;
        }

        IEnumerator Weight134BrakeTest(Vector2 at,Vector2 way,Weight134Surface kind){
            Move10Put(at,Heading(way));
            var end=new WaitForEndOfFrame();
            yield return Move10Frames(14);
            try{
                var start=player;
                m10Vel=way*M10SprintSpeed;
                Weight134Begin();
                Weight134SoleTest=kind;
                var study=new Weight134BrakeStudy{Speed=m10Vel.magnitude};
                float peakError=0,expected=-1;
                int pictures=0,loaded=0,steps=0;
                float slip=0,force=0,rest=-1;
                bool clean=true;
                var entry=Weight134Footing.On(kind);
                float duration=M10SprintSpeed/Mathf.Min(5.78f,9.81f*entry.Grip);
                int frames=Mathf.CeilToInt((duration+.48f)*60);
                var trace=new Weight134StopSample[frames];
                int count=0;
                for(int i=0;i<frames;i++){
                    yield return end;
                    var b=Weight134Motion;
                    // The coroutine can resume before the first motor update on the new material.
                    if(b.Time<=0){yield return null;continue;}
                    int ticks=(int)System.Math.Round(b.Time*Weight134Body.Hz);
                    float grade=System.Numerics.Vector2.Dot(Weight134Floor.Gradient,Weight134Map(way));
                    study.Read(ticks,grade,Weight134Floor);
                    if(expected<0&&study.Speed<.04)expected=(float)b.Time;
                    float travel=(player-start).magnitude;
                    peakError=Mathf.Max(peakError,Mathf.Abs((float)study.Distance-travel));
                    trace[count++]=new Weight134StopSample{
                        ticks=ticks,step=b.Steps,phase=b.Phase,grade=grade,riser=Weight134Floor.Riser,
                        speed=b.Speed,load=b.Load,force=b.Force,travel=travel,predicted=study.Distance,velocity=study.Speed
                    };
                    if(b.Speed<.04f&&rest<0)rest=(float)b.Time;
                    if(b.Slipping)slip+=b.Speed/60;
                    if(b.Load>0)force=Mathf.Max(force,b.Force/(entry.Grip*b.Load));
                    else if(b.Force>0)clean=false;
                    if(b.Active&&b.Planted)loaded++;
                    steps=b.Steps;
                    clean&=m10State==M10.Ground&&Weight134Floor.Surface==kind;
                    if(pictures<8&&i>=Mathf.RoundToInt(pictures*(frames-5)/7f))Weight134Picture(pictures++,way);
                    yield return null;
                }
                Weight134SaveStrip("traction-"+kind);
                // Keep the actual support samples. Heights rounded in the picture logs can hide a change of grade.
                var csv=new StringBuilder("ticks,step,phase,grade,riser,loadN,forceN,speed,expectedSpeed,meters,expectedMeters,errorMm\n");
                for(int j=0;j<count;j++){
                    var a=trace[j];
                    csv.AppendLine(Move10F($"{a.ticks},{a.step},{a.phase:F5},{a.grade:R},{a.riser:R},{a.load:F3},{a.force:F3},{a.speed:F6},{a.velocity:F6},{a.travel:F6},{a.predicted:F6},{(a.travel-a.predicted)*1000:F3}"));
                }
                File.WriteAllText(Path.Combine(TestFolder,"weight134-traction-"+kind+".csv"),csv.ToString());
                float distance=(player-start).magnitude;
                // Half a tick of travel, plus two map quantization residuals.
                float resolution=.5f*M10SprintSpeed/Weight134Body.Hz+.002f;
                bool ok=clean&&force<=1.001f&&pictures==8&&loaded>8&&rest>0&&expected>0&&Mathf.Abs(rest-expected)<=1.001f/60&&
                    study.Speed<.001&&peakError<=resolution&&(entry.Grip>=.59f||slip>.5f);
                Move10Line(ok,Move10F($"weight134 traction fixture {kind} {steps} steps {distance:F3}m integral={study.Distance:F3}m peakError={peakError*1000:F2}mm limit={resolution*1000:F2}mm stop={rest:F3}/{expected:F3}s slip={slip:F3}m force={force:F3} clean={clean}"));
            }finally{Weight134SoleTest=null;Weight134Plant=-1;}
        }
    }
}
#endif
