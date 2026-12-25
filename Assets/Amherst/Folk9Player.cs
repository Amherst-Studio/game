using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Sprint 9 player motion: walk, jog and sprint blended by speed, a relaxed
    // idle, turning on the spot, and shoes that stay where they land. Movement
    // and collision are untouched; this only poses the body. Off with -nofolk9.
    public sealed partial class Homecoming
    {
        readonly Folk9Body[] folk9Travelers=new Folk9Body[3];
        readonly Folk9Pose folk9Me=new Folk9Pose();
        Folk9Gait folk9Gait;
        Folk9Foot folk9Left,folk9Right;
        float folk9Metres,folk9Clock,folk9Fade=1,folk9Dt,folk9TurnWait;
        int folk9Idle,folk9Was,folk9Traveler=-1;
        bool folk9Turning;
        static readonly string[] folk9Rests={"idle_neutral_01","idle_neutral_02","idle_breathe_01","idle_neutral_01","idle_look_around_01","idle_neutral_03"};

        // Step 2, still being tuned: today's player unless asked for.
        bool folk9Walker;   // the new player motion
        // Returns the stair blend the rest of the posing needs.
        float Folk9Stroll(CastRig rig,float dt){
            int gender=traveler==1?1:0;
            var set=folk9Library.sets[gender];
            // The baked idle resets every bone, the face included.
            rig.idle.Apply(rig.joints,idleTime/rig.idle.duration);
            var body=folk9Travelers[traveler]??=new Folk9Body(folk9Library,gender,rig.body,rig.named);
            bool snap=dt>.25f||folk9Traveler!=traveler;
            if(snap){
                folk9Traveler=traveler;folk9Left.Clear();folk9Right.Clear();folk9Metres=0;
                folk9Gait=new Folk9Gait{move=pace,speed=pace>0?FootSpeed(runWeight>.5f):0};folk9Fade=1;folk9Turning=false;
            }
            folk9Dt=snap?0:dt;
            float metres=0;
            if(folk9Dt>0){metres=folk9Metres;folk9Metres=0;}
            float actual=folk9Dt>0?metres/folk9Dt:pace*folk9Gait.speed;
            var mix=folk9Gait.Step(set,set["walk_neutral"],actual,metres,body.ratio,folk9Dt);
            gaitBlend=folk9Gait.move;landingSide=0;landingLift=0;
            // Standing rests change every so often.
            folk9Clock+=folk9Dt;
            int rest=(int)(folk9Clock/13)%folk9Rests.Length;
            if(rest!=folk9Idle&&folk9Fade>=1){folk9Was=folk9Idle;folk9Idle=rest;folk9Fade=0;}
            folk9Fade=Mathf.Min(1,folk9Fade+folk9Dt*1.4f);
            float w=Mathf.SmoothStep(0,1,folk9Gait.move),t=Mathf.SmoothStep(0,1,folk9Fade);
            var pose=folk9Me;pose.Begin();
            var now=set[folk9Rests[folk9Idle]];
            if(t<1){var was=set[folk9Rests[folk9Was]];pose.Add(was,folk9Clock/was.length,(1-w)*(1-t));}
            pose.Add(now,folk9Clock/now.length,(1-w)*t);
            pose.Add(mix.walk,folk9Gait.phase,w*mix.w);pose.Add(mix.jog,folk9Gait.phase,w*mix.j);pose.Add(mix.sprint,folk9Gait.phase,w*mix.s);
            Move10Stride(pose);
            pose.Apply(body);
            Move10Lean(rig);
            float stair=0;
            float sprint=Mathf.SmoothStep(0,1,runWeight),drive=Mathf.SmoothStep(0,1,gaitBlend);
            if(drive>0&&floor==null&&sprint<1){
                float stairs=town.HawthornCadence(walker.position,walker.forward,out float cycle,out float grade);
                if(stairs>0){
                    float blend=drive*(1-sprint)*stairs;
                    rig.walk.Apply(rig.joints,cycle,blend);
                    stair=blend*grade;
                }
            }
            Folk9Turn(folk9Dt);
            return stair;
        }
        // Standing with the view swung well behind: step round to face it.
        void Folk9Turn(float dt){
            if(pace>0||inspecting||floor!=null){folk9Turning=false;folk9TurnWait=0;return;}
            float off=Angle(bodyAngle,heading+gaze);
            folk9TurnWait=Mathf.Abs(off)>1.9f?folk9TurnWait+dt:0;
            if(folk9TurnWait>.6f)folk9Turning=true;
            if(!folk9Turning)return;
            bodyAngle+=Mathf.Clamp(off,-2.6f*dt,2.6f*dt);
            if(Mathf.Abs(off)<.12f)folk9Turning=false;
        }
        // The flat correction that keeps one of the player's shoes where it landed.
        Vector3 Folk9Pin(BodySide side,Vector3 ankle,Vector3 toe,float baseY,out float lift,out bool down){
            bool left=side.sign<0;
            down=(folk9Gait.contact&(left?1:2))!=0;
            ref Folk9Foot foot=ref left?ref folk9Left:ref folk9Right;
            bool other=left?folk9Right.Stepping:folk9Left.Stepping;
            var move=foot.Solve(ankle,toe,ankle.y-side.heelHeight-baseY,toe.y-side.toeHeight-baseY,down,
                folk9Gait.move>.5f?.24f:.12f,!other,folk9Dt);
            lift=foot.lift;side.planted=foot.Planted;
            return move;
        }
    }
}
