using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Only distance the capsule covered advances the stride.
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
        Player308 player308;
        byte poseReset536;
        readonly Folk9Fade fade308=new();
        Step20 step20=>player308.step;
        Folk9Clip step20Clip=>player308.edge;
        float step20Phase=>player308.phase;
        internal string Step20Name=>step20+(step20Clip==null?"":" "+step20Clip.name);

        float Folk9Stroll(CastRig rig,float dt){
            var body=folk9Travelers[traveler]??=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
            var set=folk9Library.players[body.gender];
            var delta=walker.position-move277Root;
            bool snap=dt>.25f||folk9Traveler!=traveler||delta.sqrMagnitude>1&&player308.air==null;
            if(snap){
                // Keep the reset visible even if the first packet from the new spot is lost.
                poseReset536=(byte)((poseReset536+1)&7);
                folk9Traveler=traveler;folk9Metres=0;anim128Player.Reset();
                player308=default;fade308.Reset();
                anim124Floor.Clear();anim124TurnRate=anim124LookTime=folk9TurnWait=0;
                folk9Gait.Reset48(0,0);folk9Turning=false;delta=default;
            }
            move277Root=walker.position;
            folk9Dt=snap?0:dt;
            float metres=folk9Metres;folk9Metres=0;
            float actual=folk9Dt>0?metres/folk9Dt:pace*folk9Gait.speed;
            bool wants=Move277OnFoot&&!OnThreshold?m10InDir.sqrMagnitude>.01f&&move277Blocked<=0:actual>.2f;
            bool fast=actual>2.4f||Move10Active&&wants&&(m10InRun||m10InJog);
            folk9Clock+=folk9Dt;
            player308.Ground(this,rig,walker,set,folk9Me,fade308,ref folk9Gait,actual,metres,body.ratio,
                folk9Clock,folk9Dt,delta,wants,fast,Move277Lower,null,true);
            gaitBlend=step20==Step20.Rest?0:step20==Step20.Stop?Mathf.Clamp01(actual):1;
            if(!walker.gameObject.activeSelf)return player308.grade;
            folk9Me.Apply(body);
#if AMHERST_TESTS
            Play308Raw();
#endif
            Folk9Turn(folk9Dt);
            Anim124Look(folk9Dt);
            return player308.grade;
        }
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
        bool Anim125Directed=>OnThreshold||ShopCart.Pushing||guns27Aiming||Board18Busy||PondAiming||PondThrowTime>=0||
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
