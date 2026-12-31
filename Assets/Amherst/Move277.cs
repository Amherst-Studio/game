using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The first tangent is nonzero, so even a short tap moves the capsule.
        static readonly AnimationCurve move277Launch=new(
            new Keyframe(0,0,.66f,.66f),new Keyframe(.5f,.54f,1.32f,1.32f),new Keyframe(1,1,0,0));
        static readonly AnimationCurve move277Brake=new(
            new Keyframe(0,1,-.62f,-.62f),new Keyframe(.54f,.39f,-1.4f,-1.4f),new Keyframe(1,0,0,0));
        static float BrakeTime308(float speed)=>Mathf.Lerp(.25f,.5f,Mathf.InverseLerp(M10WalkSpeed,M10SprintSpeed,speed));
        // Integrate the motor curve once per stop so short taps use a shorter step.
        static float BrakeDistance308(float speed){
            float sum=0;
            for(int i=0;i<16;i++)sum+=move277Brake.Evaluate((i+.5f)/16);
            return Mathf.Max(.01f,speed*BrakeTime308(speed)*sum/16);
        }
        struct Speed277 {
            float target,from,elapsed,duration;
            internal float Sample(float now,float want,float dt){
                // Preserve the origin while the stick jitters within one percent.
                if(duration<=0||Mathf.Abs(target-want)>.035f||want==0&&target>0){
                    target=want;from=now;elapsed=0;
                    float high=Mathf.Max(from,want);
                    float rise=high<=M10JogSpeed?Mathf.Lerp(.25f,.45f,Mathf.InverseLerp(M10WalkSpeed,M10JogSpeed,high)):
                        Mathf.Lerp(.45f,.9f,Mathf.InverseLerp(M10JogSpeed,M10SprintSpeed,high));
                    float stop=BrakeTime308(high);
                    duration=Mathf.Max(.07f,(want>from?rise:stop)*Mathf.Abs(want-from)/Mathf.Max(.2f,high));
                }
                elapsed+=dt;
                float t=Mathf.Clamp01(elapsed/duration);
                return target>=from?Mathf.Lerp(from,target,move277Launch.Evaluate(t)):
                    Mathf.Lerp(target,from,move277Brake.Evaluate(t));
            }
        }
        Speed277 move277Curve;
        Vector2 move277Remainder,move277SoundAt;
        float move277HeightRate,move277Angular,move277Sign,move277Angle,move277TurnTime,move277TurnLength,move277From;
        float move277CutEnd,move277Blocked;
        bool move277Turning,move277Sound,Move277Look,move277Pivot;
        float Move277TurnGoal;
        bool Move277OnFoot=>Move10Active&&m10State==M10.Ground&&rooms19Room==null;
        static float Move277Stride(float speed,float scale){
            float v=speed/Mathf.Max(.5f,scale);
            return scale*(v<=M10WalkSpeed?Mathf.Lerp(1.18f,1.6f,v/M10WalkSpeed):
                v<M10JogSpeed?Mathf.Lerp(1.6f,2.592f,Mathf.InverseLerp(M10WalkSpeed,M10JogSpeed,v)):
                Mathf.Lerp(2.592f,3.68f,Mathf.InverseLerp(M10JogSpeed,M10SprintSpeed,v)));
        }

        void Move277Reset(bool respawn=false){
            if(respawn){
                Move277Reserves[traveler]=default;
                move277LastEffort[traveler]=0;
            }
            Move277Escape=0;Move277Candidate=Move277Checked=default;
            Move277CandidateY=m10SafeWait=move277Sign=move300VaultTime=Move277NextPass=0;
            move277Curve=default;
            move277Remainder=default;
            move277Angular=move277Recoil=Move277Lower=move277CutEnd=move277Blocked=0;
            Move277Crouched=false;
            move277Turning=Move277Look=move277Sound=Move277Person=move277Pivot=false;
            Move277Panel=null;
            Move277Noise=1;
        }

        float Move277Turn(float goal,float dt,bool allowed){
            if(dt<=0)return 1;
            bool expired=move277Turning&&move277CutEnd<=0;
            if(expired){
                move277Turning=false;move277Angular=0;
                move277Curve=default;
            }
            if(!allowed){
                if(move277Turning)move277Curve=default;
                move277Turning=false;move277Angular=0;return 1;
            }
            float off=Angle(bodyAngle,goal)*Mathf.Rad2Deg;
            if(move277Turning&&Mathf.Abs(Mathf.DeltaAngle(move277From+move277Angle,goal*Mathf.Rad2Deg))>26)
                {move277Turning=false;move277Curve=default;}
            if(!expired&&!move277Turning&&move277Blocked<=0&&Mathf.Abs(off)>=65){
                move277Pivot=m10Vel.sqrMagnitude<.04f;
                move277From=bodyAngle*Mathf.Rad2Deg;
                move277Angle=Mathf.Abs(180-Mathf.Abs(off))<=.5f&&move277Sign!=0?move277Sign*180:off;
                move277Sign=Mathf.Sign(move277Angle);
                move277TurnLength=Mathf.Lerp(.30f,.50f,Mathf.InverseLerp(65,180,Mathf.Abs(off)));
                move277TurnTime=0;
                move277Turning=true;
                move277CutEnd=.60f;
            }
            float step,scale=1;
            if(move277Turning){
                move277TurnTime+=dt;
                float t=Mathf.Clamp01(move277TurnTime/move277TurnLength);
                float aim=move277From+move277Angle*Mathf.SmoothStep(0,1,t);
                step=Mathf.DeltaAngle(bodyAngle*Mathf.Rad2Deg,aim);
                move277Angular=step/dt;
                float depth=Mathf.Lerp(.18f,.91f,Mathf.InverseLerp(90,175,Mathf.Abs(move277Angle)));
                float bell=Mathf.Sin(Mathf.PI*t);
                if(!move277Pivot)scale=1-depth*bell*bell;
                if(t>=1){move277Turning=false;move277Angular=0;}
            }else{
                step=Mathf.SmoothDampAngle(0,off,ref move277Angular,.085f,490,dt);
                if(Mathf.Abs(off)<.04f){step=off;move277Angular=0;}
            }
            bodyAngle+=step*Mathf.Deg2Rad;
            return scale;
        }

        (float demand,bool strafe) Move277Pace(Vector2 input){
            float radius=move10Scripted?Mathf.Min(1,input.magnitude):Move277Stick;
            bool analog=move10Scripted?radius<.9999f:radius>0;
            float demand=m10InRun?M10SprintSpeed*Skills16.SprintBoost:m10InJog||analog?M10JogSpeed:M10WalkSpeed;
            if(analog)demand*=radius;
            bool fight=street13Swing>=0||fight30Stomp>=0||street13SinceSwing<.65f;
            bool strafe=guns27Aiming||fight;
            if(guns27Aiming)demand=Mathf.Min(demand,Gun132Pace);
            if(fight)demand=Mathf.Min(demand,M10JogSpeed);
            demand=Mathf.Lerp(demand,Mathf.Min(1.14f,demand),Move277Lower);
            // Stair clips cover 0.56 m per cycle; moderate walk pace so releases finish before touchdown.
            if(player308.onStairs&&!m10InRun&&!m10InJog)demand=Mathf.Min(demand,1.12f);
            if(idle133ReachTime>0&&idle133Reach==Idle133Action.Pickup&&idle133Progress<.57f)demand=Mathf.Min(demand,.41f);
            demand=Hoops21Host.Hoops21Speed(demand*shelter28Pace)*Swim21Drag();
            return (demand,strafe);
        }

        Vector2 Move277Move(float dt,Vector2 input,bool pushing){
            Move277Person=false;
            move300VaultTime-=dt;
            move277Blocked-=dt;
            move277CutEnd-=dt;
            move277Recoil-=dt;
            Door149Split("motor entry");
            bool contact=move277Recoil>0||Move277Bodies(dt);
            Door149Split("people and bikes");
            if(!contact&&!Move277Door(Neighborhood.Player18))
                foreach(var door in Neighborhood.peers52)if(Move277Door(door))break;
            Door149Split("door contacts");
            var pace277=Move277Pace(input);
            float demand=pace277.demand;
            bool strafe=pace277.strafe;
            Door149Split("pace modifiers");
            ref var effort=ref Move277Reserves[traveler];
            float gap=Valley.Time-move277LastEffort[traveler];
            if(gap>dt*2)effort.Rest(gap-dt);
            move277LastEffort[traveler]=Valley.Time;
            effort.Training=Mathf.Clamp01((Skills16.SprintBoost-1)/.15f);
            effort.Carry=arms29Held>8||Shelter28Hands?1:Arms29Tool?.66f:0;
            demand-=Mathf.Max(0,demand-M10JogSpeed)*.36f*effort.Fatigue;

            Door149Split("pace and effort");
            float goal=pushing?Heading(input):Move277TurnGoal;
            float cut=Move277Turn(goal,dt,!strafe&&(pushing||Move277Look&&!Anim125Directed));
            Door149Split("turn");
            Move277Look=false;
            float speed=m10Vel.magnitude;
            float next=move277Curve.Sample(speed,pushing?demand:0,dt)*cut;
            // From rest, travel toward the command while the hips come around.
            bool direct=strafe||move277Turning&&move277Pivot;
            Vector2 dir=pushing?(direct?input.normalized:Direction(bodyAngle)):m10Vel.normalized;
            Vector2 target=dir*next;
            if(strafe||move277Recoil>0)target=Vector2.MoveTowards(m10Vel,target,dt*(strafe?18:12));
            m10Vel=target;
            effort.Exert(m10Speed,player308.grade,dt);
            Door149Split("heading and speed");
            if(!move277Sound||(player-move277SoundAt).sqrMagnitude>.16f){
                move277SoundAt=player;move277Sound=true;Move277Noise=Move277Under(player);
            }
            Door149Split("shoe material");
            return target==default?default:target*dt+move277Remainder;
        }

        void Move277Resolve(Vector2 move,Vector2 actual,float dt,bool hit){
            move277Remainder=hit||move==default?default:Vector2.ClampMagnitude(move-actual,.001f);
            if(!hit||move277Recoil>0||move==default||Vector2.Dot(actual,move)>=.96f*move.sqrMagnitude)return;
            // Do not keep running in place or replay a pivot against a post.
            if(Vector2.Dot(actual,move)<.22f*move.sqrMagnitude){
                move277Turning=move277Pivot=false;
                move277Angular=0;
                move277Blocked=.12f;
                m10Vel=default;
            }else m10Vel=dt>0?actual/dt:default;
            move277Curve=default;
        }
    }
}
