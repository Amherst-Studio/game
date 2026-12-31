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
            float peak=0,accel=0,all=0;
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
                    if(drop){m10State=M10.Air;m10Time=0;m10Vy=0;m10Peak=m10Y+=clip==Clip277.Hard?2.1f:3.2f;}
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
                if(now!=key||m10State!=state){
                    if(remaining>0)Move10Line(edgePeak<=12,Move10F($"anim277 {clip} switch {edges} peak={edgePeak:F2}deg"));
                    edgePeak=0;
                    remaining=18;edges++;key=now;state=m10State;
                }
                for(int i=0;i<joints.Length;i++){
                    var q=joints[i].localRotation;
                    float angle=Quaternion.Angle(q,last[i]);
                    all=Mathf.Max(all,angle);
                    if(remaining>0)edgePeak=Mathf.Max(edgePeak,angle);
                    if(remaining>0&&angle>peak){peak=angle;worstFrame=n;bone=i;}
                    last[i]=q;
                }
                if(remaining>0&&(--remaining==0||n==frames-1))
                    Move10Line(edgePeak<=12,Move10F($"anim277 {clip} switch {edges} peak={edgePeak:F2}deg"));
                var newHip=body.pelvis.position;
                var v=(newHip-hip)*60;
                if(n+lead>0)accel=Mathf.Max(accel,(v-velocity).magnitude*60);
                velocity=v;hip=newHip;
                left.Read(activePerson.left,folk9Left,state==M10.Ground);
                right.Read(activePerson.right,folk9Right,state==M10.Ground);
                if(film&&n>=0&&taken<10&&n>=taken*frames/10)Walk23Take(taken++,walker.position,way,10);
            }
            anim277Measure=anim277Aim=m10InRun=m10InJog=Move277Crouched=m10HasBlock=false;
            m10InDir=default;
            if(shown)Destroy(shown);
            if(film)Walk23Save("anim277-"+clip);
            float slip=100*Mathf.Max(left.worst,right.worst);
            float cap=sprint||clip==Clip277.Jog?3:1.5f;
            bool timed=clip is Clip277.Walk or Clip277.Jog or Clip277.Sprint;
            float seconds=clip==Clip277.Walk?.25f:clip==Clip277.Jog?.45f:.9f;
            bool ok=saw&&anim277Samples>0&&anim277Camera<.0001f&&peak<=12&&slip<=cap;
            if(!still||stand||launch||wall||clip==Clip277.Squat)ok&=reaction==1;
            if(timed)ok&=full>0&&Mathf.Abs(full/60f-seconds)<.09f&&left.samples+right.samples>0;
            if(stop)ok&=rest>0&&rest<=31;
            double own=Move10Ms(anim277Ticks)/Mathf.Max(1,anim277Samples);
            Move10Line(ok,Move10F($"anim277 {clip} seen={saw} reaction={reaction}f speed={full}f rest={rest}f plant={slip:F2}/{cap:F1}cm samples={left.samples+right.samples} switches={edges} transition={peak:F2}/12deg {joints[bone].name} frame={worstFrame} all={all:F2}deg hip={accel:F1}m/s2 camera={anim277Camera*1000:F3}mm pose={own:F4}ms"));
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
            m10InDir=default;m10InRun=m10InJog=m10InJump=m10InDrop=false;
            folk9Traveler=-1;
            yield return Move10Frames(22);
            var end=new WaitForEndOfFrame();
            yield return end;
            var joints=folk9Travelers[traveler].joints;
            var last=new Quaternion[joints.Length];
            for(int i=0;i<joints.Length;i++)last[i]=joints[i].localRotation;
            int[] lengths={40,45,62,8,35,9,38,40};
            for(int part=0;part<lengths.Length;part++){
                float peak=0;
                int bone=0;
                m10InDir=part is 3 or 7?default:part==5?-way:way;
                m10InJog=part==1;
                m10InRun=part is 2 or 4 or 5 or 6;
                for(int n=0;n<lengths[part];n++){
                    yield return end;
                    for(int i=0;i<joints.Length;i++){
                        var q=joints[i].localRotation;
                        float angle=Quaternion.Angle(q,last[i]);
                        if(n<18&&angle>peak){peak=angle;bone=i;}
                        last[i]=q;
                    }
                }
                Move10Line(peak<=12&&m10State==M10.Ground,Move10F($"anim277 continuous command {part} peak={peak:F2}deg {joints[bone].name} speed={m10Speed:F2}m/s"));
            }
        }

        IEnumerator Anim277Probe(Vector2 lane,Vector2 way){
            Time.captureFramerate=60;
            bool film=Valley.Has("-anim277Film");
            for(int i=0;i<180&&!Ready277();i++)yield return null;
            Move10Line(tracks277!=null,"anim277 clip table loaded");
            if(tracks277==null)yield break;
            try{
                yield return Anim277People(lane,way);
                yield return Anim277Interrupt(lane,way);
                for(var clip=Clip277.Idle;clip<Clip277.Count;clip++){
                    if(clip is Clip277.Up or Clip277.Down or Clip277.Rise or Clip277.Descend)continue;
                    yield return Anim277Take(clip,lane,way,film);
                }
                foreach(bool stairs in new[]{false,true}){
                    bool found=false;
                    foreach(var area in stairs?new[]{new Vector2(733,-1130)}:move10Areas){
                        yield return Move10Visit(area);
                        if(!Walk23Rise(area,60,stairs,out var start,out var up,out _))continue;
                        found=true;
                        yield return Anim277Take(stairs?Clip277.Up:Clip277.Rise,start,up,film);
                        yield return Anim277Take(stairs?Clip277.Down:Clip277.Descend,start+up*(stairs?5:7),-up,film);
                        break;
                    }
                    Move10Line(found,stairs?"anim277 stair flight":"anim277 slope");
                }
                anim277Finished=true;
            }finally{
                anim277Measure=anim277Aim=m10HasBlock=false;
                if(walk23Lens)Destroy(walk23Lens.gameObject);
                if(walk23Shot)Destroy(walk23Shot);
                if(walk23Sheet)Destroy(walk23Sheet);
            }
        }
    }
}
#endif
