using System;

namespace Amherst
{
    // Map headings are radians clockwise from north. Integrate the arc before the capsule tests it.
    internal struct Move33
    {
        const float Degree=(float)Math.PI/180;
        internal const float Walk=1.6f,Jog=3.6f,Sprint=6.9f; // Gait speeds in m/s. The stride follows the distance, so feet stay planted.
        internal const float RunDelay=.8f;                 // Holding run beyond this many seconds starts sprinting.
        internal const float Brake=10;                      // m/s² for a stop or a plant.
        const float Push=9,SprintPush=5.5f;                 // m/s² up to a jog, then up to a sprint.
        const float Grip=11;                               // Lateral m/s² limits the bend to v² / grip.
        const float Reverse=120*Degree;                     // Brake before turning across the planted foot.
        internal const float PlantSpeed=1;                 // Start the pivot below this speed in m/s.
        const float RunSpeed=2.4f;                         // The existing gait's running threshold in m/s.
        const float Pivot=680*Degree,Standing=420*Degree;   // Peak rad/s with and without a running approach.
        const float Ease=.055f;                            // Seconds to wind up or stop a turn.
        const float Settle=.04f;                           // Ease the last few degrees without jerking on a circle.
        const float Opposite=179*Degree;                   // Keep the same foot through stick noise at 180 degrees.
        const float PushAngle=52*Degree;                    // Push off as the far foot comes around.
        const float FirstStep=.4f;                         // m/s while stepping around from rest.
        const float Tick=1f/720;                           // Divides 30, 60 and 144 Hz evenly.

        float turnRate,plantGoal;
        internal bool Planted {get;private set;}
        internal bool Braking {get;private set;}

        // The pad selects a continuous speed across the walk and jog clips.
        internal static float Demand(float gait,float radius){return radius*(gait==Walk?Jog:gait);}

        static float Delta(float from,float to){
            float d=(to-from)%(2*(float)Math.PI);
            if(d>Math.PI)d-=2*(float)Math.PI;
            if(d< -Math.PI)d+=2*(float)Math.PI;
            return d;
        }

        static float TurnLimit(float peak,float speed)=>Math.Min(peak,Grip/Math.Max(speed,FirstStep));

        // A slide uses the same turn budget as a free step.
        internal static float Slide(float start,float heading,float speed,float dt){
            float limit=TurnLimit(Standing,speed)*dt;
            return start+Math.Clamp(Delta(start,heading),-limit,limit);
        }

        internal void Step(float dt,float goal,float want,ref float speed,ref float travel,out float dx,out float dy){
            dx=dy=0;
            float angle=Delta(travel,goal);
            // At exactly opposite headings the last bit of a stick sample must not pick a new foot.
            if(Math.Abs(angle)>Opposite&&(turnRate<0)!=(angle<0))angle-=Math.Sign(angle)*2*(float)Math.PI;
            if(want<=0||Math.Abs(Delta(plantGoal,goal))>PushAngle||speed>PlantSpeed&&Math.Abs(angle)<=Reverse)Planted=false;
            if(want>0&&speed>RunSpeed&&Math.Abs(angle)>Reverse){
                Planted=true;plantGoal=goal;
            }
            if(want<=0)angle=0;
            if(Math.Abs(angle)<.00001f&&speed==want){
                turnRate=0;Braking=Planted=false;
                dx=(float)Math.Sin(travel)*speed*dt;
                dy=-(float)Math.Cos(travel)*speed*dt;
                return;
            }
            int steps=Math.Max(1,(int)Math.Ceiling(dt/Tick-.0001f));
            float h=dt/steps;
            for(int i=0;i<steps;i++){
                float left=Math.Abs(angle);
                bool brake=left>Reverse&&speed>PlantSpeed;
                Braking=Planted&&left>PushAngle;
                bool pivot=Planted&&speed<=PlantSpeed;
                float target=brake||Braking?0:want;
                if(!Planted&&speed<=PlantSpeed&&left>PushAngle)target=Math.Min(target,FirstStep);
                float rate=target<speed?Brake:speed<Jog?Push:SprintPush;
                float next=speed+Math.Max(-rate*h,Math.Min(rate*h,target-speed));
                float mean=(speed+next)*.5f;
                float turn=0;
                if(brake||left==0)turnRate=0;
                else{
                    float peak=pivot?Pivot:Standing;
                    float limit=TurnLimit(peak,mean);
                    float accel=peak/Ease;
                    float aim=Math.Sign(angle)*Math.Min(limit,left/Settle);
                    turnRate+=Math.Max(-accel*h,Math.Min(accel*h,aim-turnRate));
                    turnRate=Math.Max(-limit,Math.Min(limit,turnRate));
                    turn=turnRate*h;
                    if(Math.Abs(turn)>=left&&turn*angle>0){turn=angle;turnRate=0;}
                }
                float mid=travel+turn*.5f;
                dx+=(float)Math.Sin(mid)*mean*h;
                dy-=(float)Math.Cos(mid)*mean*h;
                speed=next;travel+=turn;angle-=turn;
                if(Math.Abs(angle)<Degree)Planted=false;
            }
        }
    }
}
