using System;
using static System.MathF;

namespace Amherst
{
    // Angles are measured from the pelvis to the shoulder midpoint in the body's frame.
    internal struct Weight134Stance
    {
        internal float Pitch,Roll,Seat,Bend,Dip,Walk,Jog;
        float drive;
        bool ready;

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
            float w=ready?1-Exp(-dt*16):1;
            ready=true;
            Seat+=(Max(braking,cut)-Seat)*w;
            float push=b.Reversing?Ease(2.8f,.6f,speed):0;
            float target=1+Walk*2.2f+5*Jog+6*sprint+b.Lean+breath*2.5f;
            target-=braking*12+down*(4+5*Jog);
            float starting=!b.Braking&&b.DriveSteps<3?Ease(5,13,b.Lean):0;
            drive+=(starting-drive)*w;
            target+=starting*7;
            target+=(2-target)*slide;
            target+=push*14;
            if(b.ShortStep)target=6+b.Lean*.38f;
            if(!b.Active)target=1+.38f*Sin(clock*1.8f);
            Pitch+=(Math.Clamp(target,-14,29)-Pitch)*w;
            Roll+=(Math.Clamp(b.Bank,-24,24)-Roll)*w;
            Bend=10-2*Walk+Jog*18+6*sprint+15*down+17*Seat+18*drive+(b.ShortStep?20:0);
            Bend+=(27-Bend)*slide;
            Dip=Max(0,b.Drop-.022f*Walk)+Seat*.039f;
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
