using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float M10WalkSpeed=1.6f,M10JogSpeed=3.6f,M10SprintSpeed=6.9f;

        // The first tangent is nonzero, so even a short tap moves the capsule.
        static readonly AnimationCurve move277Launch=new(
            new Keyframe(0,0,.66f,.66f),new Keyframe(.5f,.54f,1.32f,1.32f),new Keyframe(1,1,0,0));
        static readonly AnimationCurve move277Brake=new(
            new Keyframe(0,1,-.62f,-.62f),new Keyframe(.54f,.39f,-1.4f,-1.4f),new Keyframe(1,0,0,0));
        static float BrakeTime308(float speed)=>Mathf.Lerp(.25f,.5f,Mathf.InverseLerp(M10WalkSpeed,M10SprintSpeed,speed));
        // Contact and travel keys are end samples at 60 Hz.
        const float HalfSample536=1f/120;
        // Integrate the motor curve once per stop so short taps use a shorter step.
        static float BrakeDistance308(float speed){
            float sum=0;
            for(int i=0;i<16;i++)sum+=move277Brake.Evaluate((i+.5f)/16);
            return Mathf.Max(.01f,speed*(BrakeTime308(speed)*sum/16-HalfSample536));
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
        float move277Angular,move277Sign,move277Angle,move277TurnTime,move277TurnLength,move277From;
        float move277CutEnd,move277Blocked;
        bool move277Turning,move277Pivot;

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

        static float Demand536(bool run,bool jog,bool analog,float radius,float boost){
            float demand=run?M10SprintSpeed*boost:jog||analog?M10JogSpeed:M10WalkSpeed;
            return analog?demand*radius:demand;
        }

        // Contacts and equipment set the demand before this step.
        Vector2 Advance536(float dt,Vector2 input,bool pushing,float demand,bool strafe,bool recoil,bool look,float lookGoal){
            if(dt<=0)return default;
            float goal=pushing?Heading(input):lookGoal;
            float cut=Move277Turn(goal,dt,!strafe&&(pushing||look));
            float speed=m10Vel.magnitude;
            float next=move277Curve.Sample(speed,pushing?demand:0,dt)*cut;
            // From rest, travel toward the command while the hips come around.
            bool direct=strafe||move277Turning&&move277Pivot;
            Vector2 dir=pushing?(direct?input.normalized:Direction(bodyAngle)):m10Vel.normalized;
            Vector2 target=dir*next;
            if(strafe||recoil)target=Vector2.MoveTowards(m10Vel,target,dt*(strafe?18:12));
            // Keep the clip's half-sample lead independent of render rate.
            var move=target*dt+(m10Vel-target)*(.5f*dt-HalfSample536);
            // A sub-sample release can reach zero before the end of the frame.
            if(dt<2*HalfSample536&&(target==default||Vector2.Dot(move,target)<0))move=default;
            m10Vel=target;
            return move;
        }
    }
}
