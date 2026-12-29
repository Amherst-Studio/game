using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // People on a crossing and the cars that stand on it. They used to look only before the first step, at cars on
    // their way; one that stopped across the line they walked was walked through. Now they go round it.
    public sealed partial class Homecoming
    {
        // Metres from a point to the body of a car, below zero inside.
        static float FolkCarGap(in Valley.Car car,Vector2 p){
            var d=p-car.map;var f=Direction(car.heading);
            return Mathf.Max(Mathf.Abs(Vector2.Dot(d,f))-car.length*.5f,Mathf.Abs(d.x*f.y-d.y*f.x)-car.width*.5f);
        }
        // Does a car stand across the whole way over?
        static bool FolkCarAcross(Vector2 from,Vector2 to){
            for(int i=0;i<Valley.CarCount&&i<Valley.Cars.Length;i++){
                ref readonly var car=ref Valley.Cars[i];
                if((car.map-(from+to)*.5f).sqrMagnitude>16*16)continue;
                for(float t=0;t<=1;t+=.04f)if(FolkCarGap(car,Vector2.Lerp(from,to,t))<.35f)return true;
            }
            return false;
        }
        // Would this step go into a car, or deeper into one?
        static bool FolkCarStep(Vector2 from,Vector2 to,float clearance=.25f){
            for(int i=0;i<Valley.CarCount&&i<Valley.Cars.Length;i++){
                ref readonly var car=ref Valley.Cars[i];
                if((car.map-to).sqrMagnitude>16)continue;
                float gap=FolkCarGap(car,to);
                if(gap<clearance&&gap<FolkCarGap(car,from)-.0001f)return true;
            }
            return false;
        }
        // On the way over: let a moving car go by, and walk round the nearer end of a standing one.
        void FolkRound(Folk f,ref float wanted,float dt){
            var to=f.goal-f.map;float left=to.magnitude;
            if(left<.3f)return;
            to/=left;
            for(int i=0;i<Valley.CarCount&&i<Valley.Cars.Length;i++){
                ref readonly var car=ref Valley.Cars[i];
                if((car.map-f.map).sqrMagnitude>8*8)continue;
                bool hit=false;
                for(float t=.25f;t<Mathf.Min(left,3)&&!hit;t+=.25f)hit=FolkCarGap(car,f.map+to*t)<.35f;
                if(!hit)continue;
                if(car.speed>.4f){wanted=0;return;}
                var along=Direction(car.heading);var right=new Vector2(-along.y,along.x);
                var rel=f.map-car.map;
                float a=Vector2.Dot(rel,along),side=Vector2.Dot(rel,right)<0?-1:1;
                float half=car.length*.5f,wide=side*(car.width*.5f+.6f),best=50;Vector2 aim=default;
                for(int e=-1;e<=1;e+=2){
                    Vector2 near=car.map+along*(e*(half+.6f))+right*wide,far=near-right*(wide*2);
                    bool past=a*e>half+.4f;
                    float cost=Vector2.Distance(f.map,past?far:near)+Vector2.Distance(far,f.goal);
                    for(int k=0;k<Valley.CarCount&&k<Valley.Cars.Length;k++)if(k!=i&&(FolkCarGap(Valley.Cars[k],near)<.2f||FolkCarGap(Valley.Cars[k],far)<.2f))cost+=50;
                    if(cost<best){best=cost;aim=past?far:near;}
                }
                if(best>=50){wanted=0;return;}
                // Twice the turn that was just made towards the goal.
                f.heading=FolkTurn(f.heading,Heading(aim-f.map),10*dt);
                return;
            }
        }
    }
}
