using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Distance keeps the recorded stride and the authored targets in phase.
    public sealed partial class Homecoming
    {
        readonly Folk9Body[] folk9Travelers=new Folk9Body[4];
        readonly Folk9Pose folk9Me=new Folk9Pose();
        Folk9Gait folk9Gait;
        ref Folk9Foot folk9Left=>ref anim124Floor.left;
        ref Folk9Foot folk9Right=>ref anim124Floor.right;
        float folk9Metres,folk9Clock,folk9Dt,folk9TurnWait;
        int folk9Traveler=-1;
        bool folk9Turning;
        Vector3 move277Root;
        Folk9Soles anim124Floor;
        float anim124TurnRate,anim124LookWait,anim124LookTime;
        int anim124Passer=-1,anim124Idle;
        float anim124IdleTime,anim124LookYaw;
        enum Step20{Rest,Start,Move,Stop}
        Step20 step20;
        Folk9Clip step20Clip;
        float step20Phase,step20Rest;
        int step20Count;                       // a new clip is a new blend
        // Read by the probe.
        internal string Step20Name=>step20+(step20Clip==null?"":" "+step20Clip.name);

        void Step20Go(Step20 next,Folk9Clip clip){
            if(next==Step20.Rest&&step20!=next)anim124Idle=(anim124Idle+1)%3;
            step20=next;step20Clip=clip;step20Phase=0;step20Rest=0;step20Count++;
        }
        // Returns the stair blend the rest of the posing needs.
        float Folk9Stroll(CastRig rig,float dt){
            var body=folk9Travelers[traveler]??=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
            var set=folk9Library.sets[body.gender];
            bool snap=dt>.25f||folk9Traveler!=traveler||(walker.position-move277Root).sqrMagnitude>1&&m10Posed==M10.Ground&&m10LandTime>.5f;
            if(snap){
                motion277=default;
                folk9Traveler=traveler;folk9Metres=0;anim128Player.Reset();
                anim124Floor.Clear();anim124TurnRate=anim124LookTime=folk9TurnWait=0;
                folk9Gait.Reset48(pace>0?FootSpeed(runWeight>.5f):0,0);folk9Gait.move=pace;folk9Turning=false;
                Step20Go(pace>.5f?Step20.Move:Step20.Rest,null);
            }
            move277Root=walker.position;
            folk9Dt=snap?0:dt;
            float metres=0;
            if(folk9Dt>0){metres=folk9Metres;folk9Metres=0;}
            float actual=folk9Dt>0?metres/folk9Dt:pace*folk9Gait.speed,size=body.ratio;
            bool wants=Move277OnFoot&&!OnThreshold?m10InDir.sqrMagnitude>.01f&&move277Blocked<=0:actual>.2f;
            bool fast=actual>2.4f||Move10Active&&wants&&(m10InRun||m10InJog);
            folk9Clock+=folk9Dt;
            step20Rest+=folk9Dt;
            var step131From=step20;
            float cycle277=motion277.Cycle277(this,walker,actual,size,Hit132World(m10Vel),Move277Lower);
            folk9Gait.Step(set,null,actual,metres,size,folk9Dt,cycle277);
            if(wants&&(actual>.01f||m10Vel.sqrMagnitude>.000001f)&&(step20==Step20.Rest||step20==Step20.Stop)){
                Step20Go(Step20.Start,StartClip48(rig,set,fast));
                step20Phase=step20Clip.PhaseAt(.012f);
                folk9Gait.Anim128Phase(step20Clip.StrideAt(step20Phase));
            }else if(!wants&&(step20==Step20.Start||step20==Step20.Move)){
                var stop=set[fast?"run_stop":"walk_stop"];
                if((stop.Contact(.1f)&folk9Gait.contact)==0)stop=set[fast?"run_stop_other":"walk_stop_other"];
                Step20Go(Step20.Stop,stop);
            }else if(step20==Step20.Stop&&actual<.06f)Step20Go(Step20.Rest,null);
            if(step20==Step20.Start&&actual<.01f&&step20Rest>.16f)Step20Go(Step20.Rest,null);
            if(step20==Step20.Rest&&actual>.8f)Step20Go(Step20.Move,null);
            float into=0;
            if(step20==Step20.Start){
                float at=step20Clip.Travelled(step20Phase)+metres/size;
                step20Phase=Mathf.Min(step20Clip.PhaseAt(at),step20Phase+Walk23Rush*folk9Dt/step20Clip.length);
                into=Move10Ease(.085f,fast?.32f:.25f,step20Rest);
                if(into>=1||step20Phase>=.98f)Step20Go(Step20.Move,null);
            }else if(step20==Step20.Stop){
                float left=actual*Mathf.Max(0,(fast?.5f:.25f)-step20Rest)*.5f/size;
                float length=step20Clip.Travelled(1);
                into=Move10Ease(length*.67f,length,left);
                step20Phase=Mathf.Max(step20Phase,step20Clip.PhaseAt(Mathf.Max(0,length-left)));
            }
            var pose=folk9Me;pose.Begin(true);
            if(step20==Step20.Rest){
                anim124IdleTime+=folk9Dt;
                if(anim124IdleTime>5.5f+traveler*.37f){
                    anim124IdleTime=0;anim124Idle=(anim124Idle+1)%3;step20Count++;
                }
            }else anim124IdleTime=0;
            var idle=set[anim124Idle switch{1=>"idle_breathe_01",2=>"idle_neutral_03",_=>"idle_neutral_01"}];
            gaitBlend=step20==Step20.Rest?0:step20==Step20.Stop?Mathf.Clamp01(actual):1;landingSide=0;landingLift=0;
            if(step20==Step20.Rest){pose.Add(idle,folk9Clock/idle.length,1);folk9Gait.contact=3;}
            else if(step20==Step20.Move){
                folk9Gait.Add(set,null,pose,1);
            }else{
                pose.Add(step20Clip,Mathf.Min(step20Phase,.999f),1-into);
                if(into>0)folk9Gait.Add(set,null,pose,into);
                if(into<.5f)folk9Gait.contact=actual<.05f&&step20==Step20.Stop&&step20Phase>.8f?(byte)3:step20Clip.Contact(step20Phase);
            }
            Move10OverStride(set,pose,folk9Dt);
            if(Move277OnFoot&&Move277Lower>0)pose.Over(set["crouch_idle"],0,Move277Lower*.84f);
            if(Switch30Weight>0)Switch30Layer(pose,traveler,Switch30Weight);
            pose.Apply(body);
            float rise=walker.position.y-move277LastHeight;
            move277LastHeight=walker.position.y;
            bool pivot277=motion277.clip is >=Clip277.Stand90 and <=Clip277.Run180;
            int previous277=motion277.key;
            motion277.Ground(this,rig,walker,ref folk9Gait,step20,actual,folk9Dt,folk9Clock,Move277Lower,
                !Anim125Directed&&arms29Held==0&&!Shelter28Hands,snap?0:rise,Hit132World(m10Vel),fast);
            if(m10LandTime<.32f&&!walk12Roll&&tracks277!=null){
                var land=new Sample277(tracks277,m10LastLandFall>1.15f?Clip277.Hard:Clip277.Soft,m10LandTime/.32f);
                Shape277(rig,walker,land,0,0,.24f,false);
            }
#if AMHERST_TESTS
            anim128Probe?.Anim128Layer(rig,0);
#endif
            float seconds=step20==Step20.Rest?.32f:step20==Step20.Start?.18f:.21f;
            if(pivot277&&!move277Turning)seconds=.095f;
            bool step131Settle=step131From!=step20||previous277!=motion277.key;
            folk9Gait.contact=anim128Player.Apply(body,100+step20Count+motion277.key,motion277.Fade300(seconds),folk9Dt,folk9Gait.contact,step131Settle,rig.idle133?.Move277Visible);
#if AMHERST_TESTS
            anim128Probe?.Anim128Layer(rig,1);
#endif
            Folk9Turn(folk9Dt);
            Anim124Look(folk9Dt);
            return motion277.grade;
        }
        float move277LastHeight;
        // Only scan occupied near slots, and leave a pause between people.
        void Anim124Look(float dt){
            anim124LookTime-=dt;anim124LookWait-=dt;
            if(step20!=Step20.Rest||inspecting||Anim125Directed||anim125Talking||folkPoolUser==null){anim124LookTime=0;return;}
            if(anim124LookWait>0)return;
            anim124LookWait=.32f;
            float best=20;int last=anim124Passer;
            for(int i=0;i<folkPoolUser.Length;i++){
                int slot=folkPoolUser[i];
                if(slot<0)continue;
                var f=folks[slot];var offset=f.map-player;
                if(!f.alive||f.id==last||f.vel.sqrMagnitude<.25f||offset.sqrMagnitude>=best||f.rag!=null)continue;
                float angle=Angle(bodyAngle,Heading(offset))*Mathf.Rad2Deg;
                if(Mathf.Abs(angle)>64)continue;
                best=offset.sqrMagnitude;anim124Passer=f.id;anim124LookYaw=angle*.56f;
                anim124LookTime=.85f;anim124LookWait=3.4f;
            }
        }
        // How far a start or stop may run ahead of its own pace to keep up with the ground.
        const float Walk23Rush=1.6f;
        // These actions set bodyAngle themselves. The planted shoes still step around with the body.
        bool Anim125Directed=>guns27Aiming||Board18Busy||PondAiming||PondThrowTime>=0||
            shelter28Doing!=Shelter28Job.None||Hoops21Host.Hoops21Owns||street13Swing>=0||fight30Stomp>=0;
        bool anim125Talking;
        void Folk9Turn(float dt){
            anim125Talking=false;
            if(pace>0||inspecting||Anim125Directed||m10InDir.sqrMagnitude>.01f){
                folk9Turning=false;folk9TurnWait=anim124TurnRate=0;return;
            }
            float target=heading+gaze;
            if(current22.scene!=null&&current22.Exchange&&TalkBody22(current22.a,out var at,out _)&&
                (at-player).sqrMagnitude>.01f){
                target=Heading(at-player);
                anim125Talking=true;
            }
            float off=Angle(bodyAngle,target);
            if(anim125Talking){
                folk9Turning=false;folk9TurnWait=0;
            }else{
                if(floor!=null){folk9Turning=false;folk9TurnWait=anim124TurnRate=0;return;}
                folk9TurnWait=Mathf.Abs(off)>1.25f?folk9TurnWait+dt:0;
                if(folk9TurnWait>.6f)folk9Turning=true;
                if(!folk9Turning){anim124TurnRate=0;return;}
            }
            if(Move277OnFoot){
                Move277Look=true;
                Move277TurnGoal=target;
            }else{
                float step=Mathf.SmoothDampAngle(0,off*Mathf.Rad2Deg,ref anim124TurnRate,.15f,180,dt);
                bodyAngle+=step*Mathf.Deg2Rad;
            }
            if(Mathf.Abs(off)<Mathf.Deg2Rad&&Mathf.Abs(move277Angular)<3){
                folk9Turning=false;anim124TurnRate=0;
            }
        }

    }
}
