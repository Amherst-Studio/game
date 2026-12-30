using System;
using static System.MathF;

namespace Amherst
{
    // Angles are measured from the pelvis to the shoulder midpoint in the body's frame.
    internal struct Weight134Stance
    {
        internal float Pitch,Roll,Seat,Bend,Dip,Walk,Jog,Guard;
        internal float Push,Still,Shift,Arm,ArmWeight;
        // Relative to stature, from the loaded leg on the first full-speed reversing step.
        internal const float CutHeight=.35f,CutReach=.39f;
        float drive;
        bool ready;

        static float Blend(float a,float b,float t)=>a+(b-a)*t;
        static float Ease(float a,float b,float x){
            float u=Math.Clamp((x-a)/(b-a),0,1);
            return u*u*(3-2*u);
        }

        internal void Follow(in Weight134Body b,float grade,float breath,float clock,float dt){
            float speed=b.Speed;
            Walk=Ease(0,1.6f,speed);
            Jog=Ease(1.6f,3.6f,speed);
            float sprint=Ease(3.6f,6.9f,speed);
            float down=Ease(.045f,.29f,-grade);
            float slide=b.Recovering?0:b.Spread;
            float braking=b.Braking?Ease(.7f,4.6f,speed)*(1-slide):0;
            float cut=b.Reversing?1:Ease(1.4f,4.6f,Abs(b.YawRate))*Jog;
            float stand=!b.Active&&!b.Falling?1:0;
            float w=ready?1-Exp(-dt*16):1;
            Still+=(stand-Still)*(ready?1-Exp(-dt*(stand>0?10:18)):1);
            ready=true;
            Shift=b.Shift+Still*b.Support*.026f;
            float firstWalk=b.Starting&&b.Launch==0&&!b.ShortStep?1:0;
            float reach=b.Active&&!b.Turning&&!b.ShortStep&&!b.Braking?Ease(0,.4f-.15f*firstWalk,b.DriveSteps+b.Phase):0;
            ArmWeight+=(reach*(1-Jog)-ArmWeight)*w;
            // A new contact changes both the side and the sign of the cosine.
            float beat=b.Phase+firstWalk*.13f*Sin(PI*b.Phase);
            float counter=b.Support*Cos(PI*beat)*(14+11*b.Launch)*(1-.21f*b.Effort.Fatigue);
            Arm+=(counter-Arm)*(1-Exp(-dt*28));
            // A trip pitches the body past the toes. Reach forward while the next foot comes under it.
            float guard=Max(b.Trip,Max(b.Land*.56f,b.Recovering?Ease(2,14,b.Lean)*.68f:0));
            Guard+=(guard-Guard)*(1-Exp(-dt*(guard>Guard?19:9)));
            Seat+=(Max(braking,cut)-Seat)*w;
            float push=b.Reversing?Ease(2.8f,.6f,speed):0;
            float target=1+Walk*2.2f+5*Jog+6*sprint+b.Lean+breath*2.5f;
            // Unwind the push as the second walking step takes the load. Retain the uphill inclination.
            if(!b.Braking&&!b.ShortStep&&!b.Recovering&&!b.Turning&&b.Launch==0)
                target-=Max(0,b.Lean-Max(0,b.Grade*19))*Ease(.6f,1.42f,speed)*(1-Jog);
            target-=braking*12+down*(4+5*Jog);
            // Keep the trunk in line with the extending leg. The hip takes the first push.
            float progress=b.DriveSteps+b.Phase;
            float effort=b.Launch*Ease(0,.62f,progress);
            drive+=(effort-drive)*w;
            float hip=.161f*drive*b.Height/1.78f;
            Push+=(hip-Push)*w;
            target=Blend(target,Min(target+3*drive,4+15*drive),b.Launch);
            target+=(2-target)*slide;
            target+=b.Trip*6;
            target+=push*14;
            if(b.ShortStep)target=6+b.Lean*.38f;
            if(!b.Active)target=1+.38f*Sin(clock*1.8f);
            target+=b.Effort.Fatigue*3.6f+breath*(1.2f*Sin(clock*4.2f)+(b.Active?0:2.5f));
            Pitch+=(Math.Clamp(target,-14,29)-Pitch)*w;
            Roll+=(Math.Clamp(b.Bank,-24,24)-Roll)*w;
            Bend=10-2*Walk+Jog*18+6*sprint+15*down+17*Seat+(b.ShortStep?20:0);
            Bend=Blend(Bend,9,drive*(1-Jog));
            Bend+=(27-Bend)*slide;
            Bend=Blend(Bend,7,Still);
            Dip=Max(0,b.Drop-.022f*Walk)*(1-.68f*drive)+Seat*.039f+b.Effort.Fatigue*.012f;
        }

        internal float Height(float upper,float lower,float horizontalSquared){
            return Sqrt(Max(.09f,upper*upper+lower*lower+2*upper*lower*Cos(Bend*PI/180)-horizontalSquared));
        }

        internal static float Length(float a,float b,float bend)=>
            Sqrt(a*a+b*b+2*a*b*Cos(bend*PI/180));

        internal float Flex(in Weight134Shoe shoe){
            if(shoe.Planted)return 0;
            // Retract the shin during flight. A completely straight knee has no room to catch a landing.
            float bell=4*shoe.Swing*(1-shoe.Swing);
            return 7+17*Jog+(19+30*Jog)*bell;
        }

        internal static System.Numerics.Vector3 Landing(in Weight134Body b,in Weight134Shoe swing,float heel){
            float time=b.Remaining;
            if(b.Braking&&b.Speed>.01f)time*=Max(.5f,1-2.8f*time/b.Speed);
            var shift=b.Velocity*time;
            return swing.Site+new System.Numerics.Vector3(-shift.X,heel,-shift.Y);
        }

        // Meet the floor before heel strike. Waiting until contact would drop the hips in one frame.
        internal void Lower(float remaining,float predicted,ref float level,ref float ceiling){
            float arrival=predicted-Dip;
            float approach=Ease(0,.17f,remaining);
            // Leave room for the shoe to choose a lower tread without pulling the pelvis down at once.
            float early=Max(0,remaining-.10f);
            float cushion=early*early*7;
            level=Min(level,arrival+.122f*approach+cushion);
            ceiling=Min(ceiling,arrival+remaining*(.72f+.65f*Jog)+cushion);
        }

        internal float Level(float left,float right,bool l,bool r,float clip,out float ceiling){
            float top=Min(left,right);
            float stance=l?r?top:left:r?right:float.PositiveInfinity;
            ceiling=stance+Max(0,(Bend-7)*.00048f);
            return (!l&&!r?clip+.036f:Min(stance,top+.048f))-Dip;
        }
    }
}
