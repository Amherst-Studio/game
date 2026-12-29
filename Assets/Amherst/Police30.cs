using UnityEngine;

// The rules of a police chase, and nothing else: how many cars, how fast, how far they see, and the one clock
// that ends it. No scene and no game state in here, so that the same file runs in the console model of the chase
// (_builds/next30/police30-sim), where these numbers were tuned.  Street13Police.cs plays them.
namespace Amherst
{
    internal static class Police30
    {
        // ------------------------------------------------------------ by star, 0 to 5
        internal static readonly int[] Cars={0,1,2,3,4,6};
        // Only confirmed ground sightings delay release.
        internal static readonly float[] Shake={0,25,40,60,90,130};
        // Metres a second on a straight, watts a kilogram, and metres a second squared to the side in a bend.
        internal static readonly float[] Pace={24,30,32,40,43,48};
        // The same in the small streets, where people live.
        internal static readonly float[] Town={16,17,18,21,22.5f,24};
        // Seconds between two cars that join, and how far ahead of the place last seen they look for somebody who drove off.
        internal static readonly float[] Every={3,3,2.5f,1.5f,1.2f,1};
        internal static readonly float[] Lead={0,0,0,.3f,.5f,.7f};
        internal static readonly float[] Pull={50,58,60,68,74,92};
        internal static readonly float[] Hold={4,4,4.2f,4.9f,5.3f,5.7f};
        // Officers on foot. The player runs 3.95.
        internal static readonly float[] Run={3.4f,3.5f,3.6f,3.75f,3.8f,3.9f};
        // Radius of the area they search, round the place last seen.
        internal static readonly float[] Area={140,90,110,140,170,200};
        const float Brake=8,Launch=5;
        internal const int RamFrom=4;

        // ------------------------------------------------------------ eyes
        internal const float Near=25,Day=90,Dark=60,ConeCos=.5f;       // 120 degrees
        internal const float Glance=.5f,LostCar=3,LostFoot=2;
        internal const float Cover=14;                                  // metres of wood nobody sees through
        internal const float Leave=350,Arrive=40,Dispatch=12,FirstRoad=330;
        internal const float AirSearch=10,AirRange=180,AirCar=105,Join=120,FirstFoot=35,FirstFootMax=60;

        // ------------------------------------------------------------ the clock
        internal enum Turn{None,Glimpsed,Sighted,Searching,Free}
        internal struct Chase{
            internal float Earned,Unseen,Glimpse,Wait;
            internal bool Seen,Searching;
            internal void Begin(){this=default(Chase);Wait=Dispatch;}
            // view: an officer has a clear line now. near: within 25 m. arrived: a car stands where the report was.
            internal Turn Step(float dt,int stars,bool view,bool near,bool foot,bool changed,bool arrived){
                if(view){
                    Glimpse+=dt;
                    if(!Seen&&!near&&Glimpse<Glance)return Turn.Glimpsed;
                    if(Searching)Earned*=.5f;               // once per sighting
                    else Earned=System.Math.Max(0,Earned-dt);     // and what is left goes while they keep looking
                    Seen=true;Searching=false;Unseen=Wait=0;
                    return Turn.Sighted;
                }
                Seen=false;
                Glimpse=0;
                // Dispatch directs the first car without delaying escape.
                Wait=arrived?0:System.Math.Max(0,Wait-dt);
                Unseen+=dt;Earned+=changed?2*dt:dt;              // another car or other clothes: the rest in half the time
                if(Earned>=Shake[stars])return Turn.Free;
                bool began=!Searching&&Unseen>=(foot?LostFoot:LostCar);
                Searching|=began;
                return began?Turn.Searching:Turn.None;
            }
        }

        internal static bool Draw(int stars,bool weapon,bool resisting){
            return stars>=4||stars>0&&(weapon||stars>=2&&resisting);
        }

        internal static float Range(float night,bool lamps)=>lamps?Day:Mathf.Lerp(Day,Dark,night);
        // Geometry only: what stands between is asked of the town.
        internal static bool Looks(Vector2 eye,Vector2 forward,Vector2 at,float range){
            var to=at-eye;float d2=to.sqrMagnitude;
            if(d2<Near*Near)return true;
            if(d2>range*range)return false;
            float along=Vector2.Dot(to,forward);
            return along>0&&along*along>ConeCos*ConeCos*d2;
        }

        // ------------------------------------------------------------ driving
        // What a car can carry through a corner of the route: the bend it can cut within its lane, or the curve the points describe.
        internal static float Bend(Vector2 a,Vector2 b,Vector2 c,float hold){
            Vector2 x=b-a,y=c-b;
            float m=x.magnitude,n=y.magnitude;
            if(m<.5f||n<.5f)return 99;
            float cos=Mathf.Clamp(Vector2.Dot(x,y)/(m*n),-1,1);
            if(cos>.9995f)return 99;
            float angle=Mathf.Acos(cos),half=Mathf.Max(0,Mathf.Cos(angle*.5f));
            float cut=3*half/Mathf.Max(.001f,1-half),curve=.5f*(m+n)/angle;
            return Mathf.Max(4,Mathf.Sqrt(hold*Mathf.Min(cut,curve)));
        }
        internal static float Before(float corner,float metres)=>Mathf.Sqrt(corner*corner+2*Brake*Mathf.Max(0,metres));
        internal static float Gain(float speed,int stars)=>Mathf.Min(Launch,Pull[stars]/Mathf.Max(1,speed));

        // ------------------------------------------------------------ who joins, and where
        // at: a place on a road. going: where the player is heading, or nothing. looked: somebody has been there to look.
        // The first ones come from all round the
        // place reported. After that from the place last seen, never ahead of somebody nobody sees; whoever is in sight is
        // met from behind up to three stars.
        internal static bool Joins(Vector2 at,Vector2 player,Vector2 going,Vector2 last,bool seen,bool looked,int stars){
            var off=at-player;float d=off.magnitude;
            if(d<Join||d>Leave-30)return false;
            bool ahead=Vector2.Dot(off,going)>.2f*d;
            if(!looked)return !ahead&&(at-last).sqrMagnitude<250*250;
            if(seen)return d<250&&(stars>3||!ahead);
            return !ahead&&(at-last).sqrMagnitude<Area[stars]*Area[stars];
        }
    }
}
