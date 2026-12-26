using UnityEngine;

namespace Amherst
{
    // Which way a traffic car's body points. Its place comes from the lane line, which has small kinks where
    // the surveyed points of a road meet, and steps aside for swerves and after crashes. The body follows
    // like a real one: the rear axle is drawn along behind, and it never turns tighter than a car can.
    // -nofacing18 points the body along the lane line, as before.
    public sealed partial class Homecoming
    {
        const float Facing18Axle=1.4f,Facing18Turn=1/3.7f;      // rear axle behind the middle, m; most turning per metre
        static readonly bool facing18Off=Valley.Has("-nofacing18");
        partial class Neighbor {
            public Vector2 facing18,at18;
            // Direction of the drawn and solid body. "forward" stays the direction of the lane.
            public Vector2 Facing=>facing18==default?forward:facing18;
        }
        // Once a frame for every car, after it has moved.
        void Facing18(Neighbor car){
            // Loose cars and a friend's car have a heading of their own.
            if(facing18Off){car.facing18=default;return;}
            if(car.facing18==default||car.crash8!=0||car.ride14||(car.lane-car.at18).sqrMagnitude>9){car.facing18=car.forward;car.at18=car.lane;return;}
            float far=Vector2.Distance(car.lane,car.at18);
            if(far<.0005f)return;
            var drawn=car.lane-car.at18+car.facing18*Facing18Axle;
            float turn=Mathf.Clamp(Vector2.SignedAngle(car.facing18,drawn)*Mathf.Deg2Rad,-far*Facing18Turn,far*Facing18Turn);
            float c=Mathf.Cos(turn),s=Mathf.Sin(turn);
            car.facing18=new Vector2(car.facing18.x*c-car.facing18.y*s,car.facing18.x*s+car.facing18.y*c).normalized;
            car.at18=car.lane;
        }
    }
}
