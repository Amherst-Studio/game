#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using static Amherst.WorldData;
using Timer277=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool anim277Finished,anim277Aim,anim277Measure;
        long anim277Ticks,anim277Began;
        int anim277Samples;
        float anim277Camera,anim277Before;

        void Anim277Begin(){
            if(!anim277Measure)return;
            anim277Before=lens.transform.position.y;
            anim277Began=Timer277.GetTimestamp();
        }
        void Anim277End(){
            if(!anim277Measure)return;
            anim277Ticks+=Timer277.GetTimestamp()-anim277Began;
            anim277Samples++;
            anim277Camera=Mathf.Max(anim277Camera,Mathf.Abs(lens.transform.position.y-anim277Before));
        }

        Solid8Shape Move277Box(Vector2 at,Vector2 way,float extent,float height){
            float y=Move10Base(at);
            return new Solid8Shape{source=Solid8Source.Mesh,c=at,axis=new Vector2(-way.y,way.x),
                hx=2,hz=extent,walk=M10Radius,y0=y-.2f,y1=y+height};
        }

        bool Move277Lane(Vector2 center,float length,out Vector2 at,out Vector2 way){
            at=way=default;
            for(int i=0;i<550;i++){
                var p=center+new Vector2(Valley.Hash01(i,32)-.5f,Valley.Hash01(i,69)-.5f)*170;
                if(!RoadNear(p,out var road)||road.width<2)continue;
                p=road.point;
                var dir=Direction(road.heading)*(i%2==0?1:-1);
                if(town.Tile(p)==null||data.spans.At(p)!=null||town.Blocked(p,.32f))continue;
                if(Move10Run(p,dir,length)<length)continue;
                at=p;way=dir;
                return true;
            }
            return false;
        }

        // Sample unmixed poses on a second copy of the same traveler. Resample the
        // angular displacement at the measured speed, separately for each joint.
        sealed class Anim277Reference {
            const int Rows=64;
            readonly Quaternion[][] samples=new Quaternion[(int)Clip277.Count][];
            internal readonly bool[] keep;
            readonly int count;
            internal Anim277Reference(Transform[] bones){
                count=bones.Length;
                keep=new bool[count];
                for(int i=0;i<count;i++){
                    string name=bones[i].name.ToLowerInvariant();
                    keep[i]=!name.StartsWith("facial_")&&!name.Contains("eyelid")&&!name.Contains("twist")&&
                        !name.Contains("finger")&&!name.Contains("thumb")&&!name.Contains("index")&&
                        !name.Contains("pinky")&&!name.Contains("middle")&&!name.Contains("ring_");
                }
            }
            internal void Save(Clip277 clip,int row,Transform[] bones){
                var list=samples[(int)clip]??=new Quaternion[(Rows+1)*count];
                for(int i=0;i<count;i++)if(keep[i])list[row*count+i]=bones[i].localRotation;
            }
            internal float Peak(Clip277 clip,int bone,float speed,float size,float run){
                float seconds=clip switch{
                    Clip277.Idle=>4,Clip277.Squat=>3.6f,Clip277.Start=>.4f,Clip277.Stop=>.32f,
                    Clip277.Build=>.9f,Clip277.Brake=>.5f,
                    Clip277.Stand90 or Clip277.Walk90 or Clip277.Run90=>.344f,
                    Clip277.Stand180 or Clip277.Walk180 or Clip277.Run180=>.5f,
                    Clip277.Jump=>.7f,Clip277.Leap=>.818f,Clip277.Fall=>1.1f,
                    Clip277.Soft=>.2f,Clip277.Hard=>.68f,Clip277.Climb=>1.17f,Clip277.Vault=>1.04f,
                    _=>0
                };
                bool loop=seconds==0||clip is Clip277.Idle or Clip277.Squat or Clip277.Fall;
                if(seconds==0){
                    if(speed<=.001f)return 0;
                    float cycle=clip switch{
                        Clip277.Back=>1.32f*size,Clip277.Side=>.83f*size,Clip277.Low=>1.254f*size,
                        Clip277.Up or Clip277.Down when run>.12f=>2*run,
                        _=>Move277Stride(speed,size)
                    };
                    seconds=cycle/speed;
                }
                var list=samples[(int)clip];
                float step=Rows/(seconds*60),least=1;
                for(int row=0;row<Rows;row++){
                    float to=row+step;
                    if(!loop&&to>Rows)break;
                    if(loop)to=Mathf.Repeat(to,Rows);
                    int next=Mathf.Min((int)to,Rows-1);
                    var q=Quaternion.SlerpUnclamped(list[next*count+bone],list[(next+1)*count+bone],to-next);
                    least=Mathf.Min(least,Mathf.Abs(Quaternion.Dot(list[row*count+bone],q)));
                }
                return 2*Mathf.Acos(least)*Mathf.Rad2Deg;
            }
        }
        Anim277Reference anim277Reference;
        float anim277Run;

        IEnumerator Anim277Baselines(){
            var host=new GameObject("Animation reference");
            host.transform.position=Vector3.down*500;
            var rig=new CastRig(traveler,host.transform);
            rig.body.gameObject.SetActive(true);
            var source=folk9Travelers[traveler]??=new Folk9Body(folk9Library,activePerson.person.female?1:0,
                activePerson.body,activePerson.named);
            var set=folk9Library.sets[source.gender];
            var body=new Folk9Body(folk9Library,source.gender,rig.body,rig.named);
            var bones=new Transform[source.joints.Length];
            for(int i=0;i<bones.Length;i++){
                foreach(var joint in body.joints)if(joint.name==source.joints[i].name){bones[i]=joint;break;}
                if(!bones[i])throw new System.InvalidOperationException(source.joints[i].name);
            }
            anim277Reference=new Anim277Reference(bones);
            var pose=new Folk9Pose();
            try{
                for(Clip277 clip=0;clip<Clip277.Count;clip++){
                    float speed=clip switch{
                        Clip277.Jog=>M10JogSpeed,
                        Clip277.Sprint or Clip277.Build or Clip277.Brake or Clip277.Run90 or Clip277.Run180=>M10SprintSpeed,
                        _=>M10WalkSpeed
                    };
                    for(int i=0;i<=64;i++){
                        float phase=i/64f;
                        float t=Mathf.Min(phase,.99999f);
                        var sample=new Motion277{time=phase*.9f,low=1};
                        var gait=new Folk9Gait{phase=phase};
                        rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                        pose.Begin(true);
                        switch(clip){
                            case Clip277.Idle:case Clip277.Stand90:case Clip277.Stand180:case Clip277.Squat:
                                pose.Add(set["idle_neutral_01"],phase,1);break;
                            case Clip277.Start:case Clip277.Build:pose.Add(set[clip==Clip277.Start?"walk_start":"run_start"],t,1);break;
                            case Clip277.Stop:case Clip277.Brake:pose.Add(set[clip==Clip277.Stop?"walk_stop":"run_stop"],t,1);break;
                            case Clip277.Jump:case Clip277.Leap:pose.Add(set["jump"],Mathf.Min(.98f,.12f+t),1);break;
                            case Clip277.Fall:case Clip277.Climb:pose.Add(set["fall_loop"],phase,1);break;
                            case Clip277.Hard:case Clip277.Soft:pose.Add(set["land"],Mathf.Lerp(.04f,.95f,t),1);break;
                            case Clip277.Vault:pose.Add(set["vault"],Mathf.Lerp(M10VaultFrom,M10VaultTo,t),1);break;
                            default:Folk9Gait.Steady(set,pose,speed,phase,1);break;
                        }
                        if(clip is Clip277.Low or Clip277.Squat)pose.Over(set["crouch_idle"],0,.84f);
                        pose.Apply(body);
                        if(clip is >=Clip277.Jump and <=Clip277.Climb){
                            bool wall=clip is Clip277.Vault or Clip277.Climb;
                            var track=new Sample277(tracks277,clip,phase);
                            Shape277(rig,rig.body,track,wall?0:.46f,wall?.26f:.42f,wall?.18f:.32f,false,true);
                            if(wall){
                                var origin=host.transform.position;
                                var edge=origin+Vector3.forward*.55f+Vector3.up*(clip==Clip277.Vault?.88f:1.44f);
                                if(clip==Clip277.Vault){
                                    float at=Mathf.Lerp(M10VaultFrom,M10VaultTo,t);
                                    rig.body.position+=Vector3.up*(Vault144Rise(at,origin.y,edge.y)-origin.y)+
                                        Vector3.forward*(1.2f*(.35f*Move10Ease(0,1,t)+.65f*t));
                                    Vault144Hand(rig,t,Vault144Point(rig,edge+Vector3.forward*.051f,Vector3.forward),Vector3.forward);
                                }else{
                                    var root=origin+Vector3.up*(1.44f*Move10Ease(.24f,.74f,t))+
                                        Vector3.forward*(.25f*Move10Ease(0,.25f,t)+.72f*Move10Ease(.55f,.95f,t));
                                    Move10Climbing(rig,root,Vector3.forward,Vector3.right,Vector3.up,.94f*body.ratio,t,edge,origin.y,0);
                                    Move277ClimbHands(rig,edge,Vector3.forward,t,1.44f);
                                }
                            }
                        }else sample.GroundShape277(this,rig,rig.body,ref gait,clip,phase,speed,true,false);
                        anim277Reference.Save(clip,i,bones);
                        if(i%8==7)yield return null;
                    }
                }
            }finally{Destroy(host);}
        }

        Clip277 Anim277Current()=>m10State switch{
            M10.Air=>!m10Leapt||m10Time>=.818f?Clip277.Fall:m10Vel.magnitude>2?Clip277.Leap:Clip277.Jump,
            M10.Land when !Move10Running=>m10LastLandFall>1.15f?Clip277.Hard:Clip277.Soft,
            M10.Vault=>Clip277.Vault,M10.Mantle=>Clip277.Climb,_=>motion277.clip
        };

        float Anim277Added(Clip277 from,Clip277 to,int bone,float measured){
            float size=folk9Travelers[traveler].ratio;
            float a=anim277Reference.Peak(from,bone,m10Speed,size,anim277Run);
            float b=anim277Reference.Peak(to,bone,m10Speed,size,anim277Run);
            return Mathf.Max(0,measured-Mathf.Max(a,b));
        }

        struct Plant277 {
            bool planted,toe;
            Vector3 origin;
            internal float worst;
            internal int samples;
            internal void Read(BodySide leg,in Folk9Foot foot,bool ground){
                if(!ground||!foot.Planted){planted=false;return;}
                var point=foot.OnToe?leg.toe.position:leg.ankle.position;
                if(!planted||toe!=foot.OnToe){origin=point;toe=foot.OnToe;planted=true;return;}
                var delta=point-origin;
                delta.y=0;
                worst=Mathf.Max(worst,delta.magnitude);
                samples++;
            }
        }

        IEnumerator Anim277Take(Clip277 clip,Vector2 lane,Vector2 way,bool film){
            bool stand=clip is Clip277.Stand90 or Clip277.Stand180;
            bool turn=stand||clip is Clip277.Walk90 or Clip277.Walk180 or Clip277.Run90 or Clip277.Run180;
            bool reverse=clip is Clip277.Stand180 or Clip277.Walk180 or Clip277.Run180;
            bool sprint=clip is Clip277.Sprint or Clip277.Build or Clip277.Brake or Clip277.Run90 or Clip277.Run180 or Clip277.Leap;
            bool still=stand||clip is Clip277.Idle or Clip277.Squat or Clip277.Jump or Clip277.Soft or Clip277.Hard or Clip277.Fall or Clip277.Climb or Clip277.Vault;
            bool launch=clip is Clip277.Leap or Clip277.Jump or Clip277.Soft;
            bool stop=clip is Clip277.Stop or Clip277.Brake;
            bool wall=clip is Clip277.Climb or Clip277.Vault;
            bool drop=clip is Clip277.Fall or Clip277.Hard;
            bool terrain=clip is Clip277.Up or Clip277.Down or Clip277.Rise or Clip277.Descend;
            Vector2 side=Move10Turn(way,Mathf.PI*.5f);
            Vector2 dir=clip==Clip277.Side?side:clip==Clip277.Back?-way:way;
            if(clip is Clip277.Side or Clip277.Back)lane+=way*5;
            player=lane;bodyAngle=Heading(way);
            Move277Reserves[traveler]=default;
            Move10Begin();
            m10LandTime=9;m10Posed=M10.Ground;
            m10InDir=default;m10InRun=m10InJog=m10InJump=m10InDrop=false;
            folk9Traveler=-1;
            var end=new WaitForEndOfFrame();
            GameObject shown=null;
            if(wall){
                float extent=clip==Clip277.Vault?.09f:1;
                m10Block=Move277Box(lane+way*(extent+.55f),way,extent,clip==Clip277.Vault?.88f:1.44f);
                m10HasBlock=true;
                if(film)shown=Move10ShowWall();
            }
            yield return Move10Frames(22);
            yield return end;
            var body=folk9Travelers[traveler];
            var joints=body.joints;
            var last=new Quaternion[joints.Length];
            for(int i=0;i<joints.Length;i++)last[i]=joints[i].localRotation;
            var hip=body.pelvis.position;
            Vector3 velocity=default;
            Plant277 left=default,right=default;
            int lead=stop||turn&&!stand||clip==Clip277.Leap?68:0;
            int frames=clip==Clip277.Idle?240:terrain?155:wall||drop?115:turn||stop?70:120;
            int reaction=-1,full=-1,rest=-1,worstFrame=0,bone=0,edges=0,taken=0;
            int allBone=0,allFrame=0,rawFrame277=0;
            float rawPeak277=0;
            Transform rawBone277=null;
            float peak=0,accel=0,all=0,loopPeak=0,palm=0,transitionRaw=0;
            int handSamples=0,loopSamples=0,turnFrames=0,hipFrame=0;
            Clip277 current=Anim277Current(),from=current;
            float initialY=m10Y;
            int landingSamples=0;
            bool airborne=false;
            float minKnee=180,maxKnee=0,minElbow=180,maxElbow=0;
            float strike=0,minLean=90,maxLean=-90,drive=0,extension=180;
            int strikes=0;
            bool saw=false;
            int key=step20Count+motion277.key;
            var state=m10State;
            int remaining=0;
            float edgePeak=0,entrySpeed=0,entryAngle=0;
            float goal=sprint?M10SprintSpeed*Skills16.SprintBoost:clip==Clip277.Jog?M10JogSpeed:M10WalkSpeed;
            anim277Aim=clip is Clip277.Back or Clip277.Side;
            anim277Camera=0;anim277Ticks=anim277Samples=0;
            anim277Measure=true;
            for(int n=-lead;n<frames;n++){
                if(n==0){
                    entrySpeed=m10Vel.magnitude;
                    entryAngle=bodyAngle;
                    if(drop){
                        // Translate the baseline by the fixture height, retaining every fall and landing frame.
                        float height=clip==Clip277.Hard?2.1f:3.2f;
                        hip.y+=height;
                        m10State=M10.Air;m10Time=0;m10Vy=0;m10Peak=m10Y+=height;
                    }
                    if(clip is Clip277.Low or Clip277.Squat)Move277Crouched=true;
                    if(wall||launch)m10InJump=true;
                    if(turn)dir=reverse?-way:side;
                }
                if(stand){Move277Look=true;Move277TurnGoal=Heading(dir);}
                m10InDir=still||stop&&n>=0?default:dir;
                m10InRun=sprint&&m10InDir!=default;
                m10InJog=clip==Clip277.Jog;
                yield return end;
                if(n>=0&&reaction<0){
                    bool reacted=turn?Mathf.Abs(Angle(entryAngle,bodyAngle))>.00001f:
                        stop?m10Vel.magnitude<entrySpeed-.001f:
                        launch||wall||drop?m10State!=M10.Ground:
                        clip is Clip277.Low or Clip277.Squat?Move277Lower>0:m10Vel.sqrMagnitude>.000001f;
                    if(reacted)reaction=n+1;
                }
                if(full<0&&m10Vel.magnitude>=goal*.995f)full=n+lead+1;
                if(stop&&n>=0&&rest<0&&m10Vel.magnitude<.02f)rest=n+1;
                saw|=clip switch{
                    Clip277.Jump or Clip277.Leap=>m10State==M10.Air&&m10Vy>0,
                    Clip277.Fall=>m10State==M10.Air&&m10Vy<0,
                    Clip277.Soft or Clip277.Hard=>m10State==M10.Land,
                    Clip277.Climb=>m10State==M10.Mantle,
                    Clip277.Vault=>m10State==M10.Vault,
                    _=>motion277.clip==clip
                };
                int now=step20Count+motion277.key;
                var next=Anim277Current();
                if(turn&&n>=0&&move277Turning)turnFrames=n+1;
                if(now!=key||m10State!=state||current!=next){
                    from=current;current=next;
                    if(remaining>0)Move10Line(edgePeak<=10,Move10F($"anim277 {clip} switch {edges} added={edgePeak:F2}deg"));
                    edgePeak=0;
                    remaining=step20==Step20.Rest?20:13;edges++;key=now;state=m10State;
                }
                bool steady=remaining==0&&current==clip&&m10State==M10.Ground&&
                    clip is Clip277.Walk or Clip277.Jog or Clip277.Sprint&&Mathf.Abs(m10Speed-goal)<.08f;
                for(int i=0;i<joints.Length;i++){
                    if(!anim277Reference.keep[i])continue;
                    var q=joints[i].localRotation;
                    float angle=Quaternion.Angle(q,last[i]);
                    if(angle>all){all=angle;allBone=i;allFrame=n;}
                    if(steady)loopPeak=Mathf.Max(loopPeak,angle);
                    if(remaining>0&&angle>edgePeak){
                        float added=Anim277Added(from,current,i,angle);
                        edgePeak=Mathf.Max(edgePeak,added);
                        if(added>peak){peak=added;transitionRaw=angle;worstFrame=n;bone=i;}
                    }
                    last[i]=q;
                }
                if(clip==Clip277.Vault&&m10State==M10.Vault&&activePerson.idle133!=null){
                    var transfer=activePerson.idle133.Move277Shown;
                    if(transfer.Move277RawAngle>rawPeak277){
                        rawPeak277=transfer.Move277RawAngle;rawBone277=transfer.Move277RawBone;rawFrame277=n;
                    }
                }
                if(steady){
                    loopSamples++;
                    var leg=folk9Gait.phase%1<.5f?activePerson.left:activePerson.right;
                    float phase=Mathf.Repeat(folk9Gait.phase,.5f);
                    if(clip==Clip277.Walk&&Mathf.Abs(phase-.25f)<.025f){
                        float knee=Vector3.Angle(leg.knee.position-leg.thigh.position,leg.ankle.position-leg.knee.position);
                        minKnee=Mathf.Min(knee,minKnee);maxKnee=Mathf.Max(knee,maxKnee);
                    }
                    if(clip==Clip277.Walk&&phase<.022f){
                        strikes++;
                        strike=Mathf.Max(strike,Vector3.Angle(leg.knee.position-leg.thigh.position,leg.ankle.position-leg.knee.position));
                    }
                    if(clip==Clip277.Sprint){
                        var axis=(activePerson.left.upper.position+activePerson.right.upper.position)*.5f-activePerson.pelvis.position;
                        float lean=Mathf.Atan2(Vector3.Dot(axis,walker.forward),axis.y)*Mathf.Rad2Deg;
                        minLean=Mathf.Min(minLean,lean);maxLean=Mathf.Max(maxLean,lean);
                    }
                    if(clip==Clip277.Sprint)for(int i=0;i<2;i++){
                        var arm=i==0?activePerson.left:activePerson.right;
                        var thigh=arm.knee.position-arm.thigh.position;
                        drive=Mathf.Max(drive,Mathf.Atan2(Vector3.Dot(thigh,walker.forward),-thigh.y)*Mathf.Rad2Deg);
                        if(Vector3.Dot(thigh,walker.forward)<0)
                            extension=Mathf.Min(extension,Vector3.Angle(thigh,arm.ankle.position-arm.knee.position));
                        float elbow=Vector3.Angle(arm.upper.position-arm.lower.position,arm.wrist.position-arm.lower.position);
                        minElbow=Mathf.Min(elbow,minElbow);maxElbow=Mathf.Max(elbow,maxElbow);
                    }
                }
                if(wall&&m10State is M10.Vault or M10.Mantle){
                    float t=m10Time/m10Length;
                    if(t>=.25f&&t<=.60f){
                        var f=Hit132World(m10Dir);
                        for(int i=clip==Clip277.Vault?1:0;i<2;i++){
                            var arm=i==0?activePerson.left:activePerson.right;
                            var goalPoint=clip==Clip277.Vault?Move277VaultPoint(activePerson):
                                Move277ClimbPoint(activePerson,m10Edge,f,arm.sign);
                            var pad=Move277Pad(arm);
                            // Check the rendered box as well as the solver's intended contact.
                            float depth=Vector2.Dot(Move10Map(pad)-m10Block.c,way)+m10Block.hz;
                            float edgeError=new Vector2(depth,pad.y-m10Block.y1).magnitude;
                            palm=Mathf.Max(palm,Mathf.Max(edgeError,Vector3.Distance(pad,goalPoint)));handSamples++;
                        }
                    }
                }
                if(remaining>0&&(--remaining==0||n==frames-1))
                    Move10Line(edgePeak<=10,Move10F($"anim277 {clip} switch {edges} added={edgePeak:F2}deg"));
                var newHip=body.pelvis.position;
                var v=(newHip-hip)*60;
                float acceleration=(v-velocity).magnitude*60;
                if(n+lead>0&&acceleration>accel){accel=acceleration;hipFrame=n;}
                velocity=v;hip=newHip;
                if(n>=0&&state is M10.Vault or M10.Mantle or M10.Air)airborne=true;
                if(airborne&&state==M10.Ground&&(folk9Left.Planted||folk9Right.Planted))landingSamples++;
                left.Read(activePerson.left,folk9Left,state==M10.Ground);
                right.Read(activePerson.right,folk9Right,state==M10.Ground);
                if(film&&n>=0&&taken<10&&n>=taken*(wall?72:frames)/10)
                    Walk23Take(taken++,activePerson.pelvis.position-Vector3.up*.93f,way,10);
            }
            anim277Measure=anim277Aim=m10InRun=m10InJog=Move277Crouched=m10HasBlock=false;
            m10InDir=default;
            if(shown)Destroy(shown);
            if(film)Walk23Save("anim277-"+clip);
            float slip=100*Mathf.Max(left.worst,right.worst);
            float cap=sprint||clip==Clip277.Jog?3:1.5f;
            bool timed=clip is Clip277.Walk or Clip277.Jog or Clip277.Sprint;
            float seconds=clip==Clip277.Walk?.25f:clip==Clip277.Jog?.45f:.9f;
            bool ok=saw&&anim277Samples>0&&anim277Camera<.0001f&&peak<=10&&slip<=cap;
            if(rawBone277)Debug.Log(Move10F($"anim277 {clip} before release limit={rawPeak277:F2}deg {rawBone277.name} frame={rawFrame277}"));
            if(wall)Move10Line(handSamples>=(clip==Clip277.Vault?20:44)&&palm<=.03f,Move10F($"anim277 {clip} palm={palm*100:F2}/3cm samples={handSamples}"));
            if(wall||launch)ok&=landingSamples>0;
            if(turn)ok&=turnFrames>0&&turnFrames<=36;
            if(drop)ok&=accel<=400;
            if(clip is Clip277.Up or Clip277.Down)ok&=(m10Y-initialY)*(clip==Clip277.Up?1:-1)>.9f;
            if(timed){
                float limit=clip==Clip277.Walk?9:clip==Clip277.Jog?20:24;
                Move10Line(loopSamples>0&&loopPeak<=limit,Move10F($"anim277 {clip} steady={loopPeak:F2}/{limit}deg frames={loopSamples}"));
            }
            if(clip==Clip277.Walk)Move10Line(minKnee>=5&&maxKnee<=8&&strikes>0&&strike<=10,Move10F($"anim277 passing knee={minKnee:F1}..{maxKnee:F1} strike={strike:F1}"));
            if(clip==Clip277.Sprint)Move10Line(minElbow>=80&&maxElbow<=100&&minLean>=10&&maxLean<=18,
                Move10F($"anim277 elbow={minElbow:F1}..{maxElbow:F1} lean={minLean:F1}..{maxLean:F1} thigh={drive:F1} rear bend={extension:F1}"));
            if(!still||stand||launch||wall||clip==Clip277.Squat)ok&=reaction==1;
            if(timed)ok&=full>0&&Mathf.Abs(full/60f-seconds)<.09f&&left.samples+right.samples>0;
            if(stop)ok&=rest>0&&rest<=31;
            double own=Move10Ms(anim277Ticks)/Mathf.Max(1,anim277Samples);
            Move10Line(ok,Move10F($"anim277 {clip} seen={saw} reaction={reaction}f speed={full}f rest={rest}f plant={slip:F2}/{cap:F1}cm samples={left.samples+right.samples} switches={edges} added={peak:F2}/10deg raw={transitionRaw:F2}deg {joints[bone].name} frame={worstFrame} all={all:F2}deg {joints[allBone].name} frame={allFrame} hip={accel:F1}m/s2 at={hipFrame} turn={turnFrames}f landing={landingSamples}f camera={anim277Camera*1000:F3}mm pose={own:F4}ms"));
        }

        // The route tests clear the crowd. Use one real rig so an empty street cannot score zero.
        IEnumerator Anim277People(Vector2 lane,Vector2 way){
            var cast=new Events16Rig();
            Events16CastMake(cast,0,Color.white);
            try{
                if(!(cast.held is CastRig rig)){Move10Line(false,"anim277 missing pedestrian");yield break;}
                const float dt=1/60f;
                var facing=Quaternion.Euler(0,Heading(way)*Mathf.Rad2Deg,0);
                for(int pass=0;pass<2;pass++){
                    var point=lane+way*(pass==0?1:26);
                    long ticks=0,allocated=0;
                    int count=0;
                    for(int n=0;n<120;n++){
                        point+=way*(M10WalkSpeed*dt);
                        cast.root.transform.SetPositionAndRotation(data.World(point,.004f),facing);
                        rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                        long bytes=System.GC.GetAllocatedBytesForCurrentThread();
                        long start=Timer277.GetTimestamp();
                        FolkSteps48(rig,n*dt,dt,M10WalkSpeed,cadence59:1);
                        long cost=Timer277.GetTimestamp()-start;
                        if(n>=30){
                            ticks+=cost;allocated+=System.GC.GetAllocatedBytesForCurrentThread()-bytes;count++;
                        }
                        yield return null;
                    }
                    Move10Line(count==90&&ticks>0&&allocated==0,Move10F($"anim277 pedestrian distance={(rig.body.position-Valley.CamPos).magnitude:F1}m n={count} mean={Move10Ms(ticks)/count:F4}ms allocated={allocated}B"));
                }
            }finally{if(cast.root)Destroy(cast.root);}
        }

        // Change speed without a rest pose, then break out of a stop and a reversal.
        IEnumerator Anim277Interrupt(Vector2 lane,Vector2 way){
            player=lane;bodyAngle=Heading(way);
            Move277Reserves[traveler]=default;
            Move10Begin();
            m10LandTime=9;m10Posed=M10.Ground;
            m10InDir=default;m10InRun=m10InJog=m10InJump=m10InDrop=false;
            folk9Traveler=-1;
            yield return Move10Frames(22);
            var end=new WaitForEndOfFrame();
            yield return end;
            var joints=folk9Travelers[traveler].joints;
            var last=new Quaternion[joints.Length];
            for(int i=0;i<joints.Length;i++)last[i]=joints[i].localRotation;
            Clip277 from=Anim277Current(),current=from;
            int[] lengths={40,45,62,8,35,9,38,40};
            for(int part=0;part<lengths.Length;part++){
                float peak=0;
                int bone=0;
                m10InDir=part is 3 or 7?default:part==5?-way:way;
                m10InJog=part==1;
                m10InRun=part is 2 or 4 or 5 or 6;
                for(int n=0;n<lengths[part];n++){
                    yield return end;
                    var next=Anim277Current();
                    if(next!=current){from=current;current=next;}
                    for(int i=0;i<joints.Length;i++){
                        if(!anim277Reference.keep[i])continue;
                        var q=joints[i].localRotation;
                        float angle=Quaternion.Angle(q,last[i]);
                        if(angle>peak){
                            float added=Anim277Added(from,current,i,angle);
                            if(added>peak){peak=added;bone=i;}
                        }
                        last[i]=q;
                    }
                }
                Move10Line(peak<=10&&m10State==M10.Ground,Move10F($"anim277 continuous command {part} added={peak:F2}deg {joints[bone].name} speed={m10Speed:F2}m/s"));
            }
        }

        // A post close to the return line must never trigger a vault or a mantle.
        IEnumerator Anim277BlockedTurn(Vector2 lane,Vector2 way){
            Move10Put(lane,Heading(way));
            folk9Traveler=-1;
            yield return Move10Frames(22);
            m10InDir=way;m10InRun=true;
            yield return Move10Frames(68);
            int attempts=m10Vaults+m10Mantles;
            m10InDir=-way;
            var end=new WaitForEndOfFrame();
            int duration=0;
            bool stopped=false;
            float pitch=0;
            try{
                for(int n=0;n<115;n++){
                    yield return end;
                    if(move277Turning)duration=n+1;
                    if(n==30){
                        m10Block=Move277Box(player-way*.65f,way,.075f,1.13f);
                        m10Block.hx=.09f;
                        m10HasBlock=true;
                    }
                    if(n>30&&move277Blocked>0)stopped=true;
                    if(n>60){
                        var line=activePerson.head.position-activePerson.pelvis.position;
                        pitch=Mathf.Max(pitch,Vector3.Angle(line,Vector3.up));
                    }
                }
                Move10Line(stopped&&duration>0&&duration<=36&&attempts==m10Vaults+m10Mantles&&pitch<30&&m10State==M10.Ground,
                    Move10F($"anim277 blocked turn stopped={stopped} duration={duration}f peak tilt={pitch:F1} traversals={m10Vaults+m10Mantles-attempts}"));
            }finally{m10HasBlock=m10InRun=false;m10InDir=default;}
        }

        IEnumerator Anim277Probe(Vector2 lane,Vector2 way){
            Time.captureFramerate=60;
            bool film=Valley.Has("-anim277Film");
            for(int i=0;i<180&&!Ready277();i++)yield return null;
            Move10Line(tracks277!=null,"anim277 clip table loaded");
            if(tracks277==null)yield break;
            try{
                yield return Anim277Baselines();
                yield return Anim277People(lane,way);
                yield return Anim277Interrupt(lane,way);
                yield return Anim277BlockedTurn(lane,way);
                for(var clip=Clip277.Idle;clip<Clip277.Count;clip++){
                    if(clip is Clip277.Up or Clip277.Down or Clip277.Rise or Clip277.Descend)continue;
                    yield return Anim277Take(clip,lane,way,film);
                }
                foreach(bool stairs in new[]{false,true}){
                    bool found=false;
                    foreach(var area in stairs?new[]{new Vector2(733,-1130)}:move10Areas){
                        yield return Move10Visit(area);
                        if(!Walk23Rise(area,60,stairs,out var start,out var up,out _))continue;
                        anim277Run=stairs?town.Move277Run(start+up*1.1f,up,out _):0;
                        if(stairs&&anim277Run<=.12f)continue;
                        found=true;
                        yield return Anim277Take(stairs?Clip277.Up:Clip277.Rise,start,up,film);
                        yield return Anim277Take(stairs?Clip277.Down:Clip277.Descend,start+up*(stairs?1.1f+9.5f*anim277Run:7),-up,film);
                        break;
                    }
                    Move10Line(found,stairs?"anim277 stair flight":"anim277 slope");
                }
                double mean=m10CostSum/System.Math.Max(1,m10CostCount);
                Move10Line(m10CostCount>0&&mean<=.3&&m10CostWorst<=2,
                    Move10F($"anim277 step mean={mean:F4}ms worst={m10CostWorst:F3}ms step={door149Worst.step} part={door149Worst.part} bytes={door149Worst.totalBytes}"));
                anim277Finished=true;
            }finally{
                anim277Reference=null;
                anim277Measure=anim277Aim=m10HasBlock=false;
                if(walk23Lens)Destroy(walk23Lens.gameObject);
                if(walk23Shot)Destroy(walk23Shot);
                if(walk23Sheet)Destroy(walk23Sheet);
            }
        }
    }
}
#endif
