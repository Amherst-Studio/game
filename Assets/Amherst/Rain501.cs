using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // The open side is negative local Y. Leave the bench and back wall clear.
        internal bool RainStop501(Vector2 from,int place,out Vector2 aim){
            float best=18*18;
            aim=default;
            foreach(var s in stops){
                if(s.style==0)continue;
                var p=s.c+s.t*(place*.92f)+new Vector2(s.t.y,-s.t.x)*.38f;
                float d=(from-p).sqrMagnitude;
                if(d>=best)continue;
                best=d;aim=p;
            }
            return best<18*18;
        }
    }

    internal sealed partial class FolkWalks
    {
        // Keep both ends clear even when the signal has closed the link.
        internal bool RainCrossing501(Vector2 p){
            foreach(var c in crossings){
                var span=c.b-c.a;
                float t=Mathf.Clamp01(Vector2.Dot(p-c.a,span)/Mathf.Max(.001f,span.sqrMagnitude));
                if((p-c.a-span*t).sqrMagnitude<2.25f)return true;
            }
            foreach(var c in linked)
                if((Map(c.start)-p).sqrMagnitude<2.25f||(Map(c.end)-p).sqrMagnitude<2.25f)return true;
            return false;
        }
    }

    public sealed partial class Homecoming
    {
        const int RainUmbrella501=1<<(int)StreetKit.Item.Umbrella,RainHood501=1<<(int)StreetKit.Item.Hood;
        const int RainKit501=RainUmbrella501|RainHood501;
        // Straps are drawn from the backpack flag, leaving their wardrobe bit free.
        const int RainSoaked501=1<<(int)StreetKit.Item.Straps;
        float rainNext501;
        bool rainFalling501;
        sealed partial class Folk
        {
            internal float rainDue501,rainSearch501,rainUntil501,rainOpen501,rainHood501;
            internal Vector2 rainAim501;
        }
        static int RainGear501(Folk f){
            if(f.jogger||(f.wear&(Dog22|Child22|Worker22|Parcel22))!=0)return 0;
            if(f.act==Doing.Bus)return RainHood501;
            return Valley.Hash01(f.id,27)<.55f?RainUmbrella501:Valley.Hash01(f.id,28)<.65f?RainHood501:0;
        }
        static bool RainHolding501(Folk f)=>f.act!=Doing.Phone&&f.state!=FolkState.Sitting&&
            (Has(f,StreetKit.Item.Umbrella)||f.rainOpen501>0);
        static void RainArrive501(Folk f,int wear){
            f.rainOpen501=(wear&RainUmbrella501)!=0?1:0;
            f.rainHood501=(wear&RainHood501)!=0?1:0;
        }
        static void RainFold501(Folk f,float dt){
            // Some jobs replace the outfit picked at spawn before the first step.
            if(f.faction28!=0||f.park100!=null||f.life21!=0||f.jogger||(f.act==Doing.Bus&&f.state==FolkState.Crossing)||
                (f.wear&(Dog22|Child22|Worker22|Parcel22))!=0){
                RainArrive501(f,f.wear);
                return;
            }
            f.rainHood501=Mathf.MoveTowards(f.rainHood501,Has(f,StreetKit.Item.Hood)?1:0,dt*1.6f);
            f.rainOpen501=Mathf.MoveTowards(f.rainOpen501,Has(f,StreetKit.Item.Umbrella)?1:0,dt*2.4f);
        }
        static float RainPace501(float rain)=>1-.1f*Mathf.Clamp01(rain);
        static void RainStand501(Folk f){
            f.state=FolkState.Walking;f.act=Doing.None;f.clock=0;
            f.want=f.heading;f.think=0;f.pace=0;f.walkCorner=null;
        }
        // Give the nearest people the first turns, including those near guests.
        void RainCrowd501(float now){
            bool wet=Valley.Rain>(rainFalling501?.08f:.15f);
            bool changed=wet!=rainFalling501;
            rainFalling501=wet;
            Folk next=null,seat=null;
            float best=float.PositiveInfinity;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.faction28!=0||f.park100!=null)continue;
                if(f.seasonOwner22==f.id&&f.seasonWet22>now&&f.seasonWet22-now<=3.6f)f.wear|=RainSoaked501;
                else f.wear&=~RainSoaked501;
                if(!wet&&!changed&&(f.wear&RainKit501)==0&&f.rainDue501==0)continue;
                if(changed){
                    f.rainDue501=now+.25f+3.5f*Valley.Hash01(f.id,wet?254:255);
                    f.rainSearch501=f.rainDue501;
                    RainRelease501(f);
                }
                if(!wet&&(f.wear&RainKit501)==0){f.rainDue501=0;continue;}
                if(f.rag!=null||f.pinned||f.life21!=0||f.coop29Down>0||f.flee>0||now<f.rainDue501)continue;
                if(now<rainNext501)continue;
                if(wet&&f.state==FolkState.Sitting){
                    if(seat==null||f.rainDue501<seat.rainDue501)seat=f;
                    continue;
                }
                int gear=wet?RainGear501(f):0;
                if((f.wear&RainKit501)==gear||gear!=0&&(f.act==Doing.Phone||f.state==FolkState.Sitting))continue;
                float distance=coop16On?Coop16Nearest2(f.map):(f.map-folkCentre).sqrMagnitude;
                if(distance>=best)continue;
                best=distance;next=f;
            }
            if(seat!=null)RainStand501(seat);
            else if(next!=null)next.wear=(next.wear&~RainKit501)|(wet?RainGear501(next):0);
            else return;
            rainNext501=now+1.05f;
        }

        static void RainMirror501(Folk f){
            // A former crowd keeper must drop its old route when the host takes over.
            RainRelease501(f);
            if((f.wear&RainSoaked501)==0){f.seasonWet22=0;return;}
            if(f.seasonOwner22==f.id&&f.seasonWet22>0)return;
            f.seasonOwner22=f.id;f.seasonWet22=Valley.Time+3.6f;
        }

        // Shake off the water and throw up the free hand toward the driver.
        static void RainProtest501(Folk f,CastRig rig){
            float t=3.6f-(f.seasonWet22-Valley.Time);
            if(t<=0||t>1.65f||f.life21!=0||f.flee>0||f.pinned)return;
            float weight=Mathf.Sin(t*Mathf.PI/1.65f);
            rig.head.rotation=Quaternion.AngleAxis(18*weight*Mathf.Sin(15*t),Vector3.up)*rig.head.rotation;
            if((f.wear&(Dog22|Parcel22|Worker22))!=0)return;
            var hand=rig.left;
            var palm=hand.upper.position+(rig.body.forward*.37f-rig.body.right*.22f+Vector3.up*.18f)*f.scale;
            ArmTo(hand,Vector3.Lerp(hand.wrist.position,palm,weight),-rig.body.right-Vector3.up);
        }

        static float RainThrow501(float speed,float wet)=>Mathf.InverseLerp(3,20,speed)*Mathf.Clamp01(wet);
        void RainSpray501(Vector3 at,Vector3 forward,Vector3 travel,Vector3 side,float speed,int type,int id){
            float strength=RainThrow501(speed,Mathf.Max(Valley.Wet,season22.water));
            if(strength<.03f||Valley.CamDistance2(at)>42*42)return;
            float rate=(season22.low?7:14)*strength+2;
            if(!season22.Pulse(1/rate,Valley.Hash01(id,501)))return;
            var body=type>=0?Cars18.Body(type):null;
            var axle=at+forward*(Vector3.Dot(travel,forward)>0?body?.back??-1.34f:body?.front??1.28f);
            for(int sign=-1;sign<=1;sign+=2){
                var outwards=side*sign;
                var point=axle+outwards*(body?.track??.79f)+Vector3.up*.09f;
                var spray=travel*(speed*.27f)+Vector3.up*(.45f+strength)+outwards*(.45f+strength*.8f);
                kitSpray18.Tyre(2,point,spray,.12f+.15f*strength,.45f,.09f+.23f*strength);
            }
        }

        // Check the sidewalk itself, including marked crossings without a signal.
        bool RainRoom501(Vector2 p){
            if(folkWalks.Kind(p)!=FolkWalks.Walk||FolkOnRoad(p)||town.Paving(p)==1||
                folkWalks.RainCrossing501(p)||!StreetClear(p))return false;
            var cell=Cell(p);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var district=data.controls.Get(cell+new Vector2Int(i,j));
                if(district!=null)foreach(var bar in district.bars)if(bar.Occupied(p))return false;
            }
            var rooms=Rooms19Host.Live;
            if(rooms&&rooms.Count>0&&rooms.AtDoor(p,out _,out _)>=0)return false;
            foreach(var shop in Shops15Places.All)if((p-shop.door).sqrMagnitude<2.25f)return false;
            foreach(var home in Homes16Places.All)if((p-home.door).sqrMagnitude<2.25f)return false;
            foreach(var shop in fronts){
                var delta=p-shop.door;
                if(delta.sqrMagnitude<9&&Mathf.Abs(Vector2.Dot(delta,Right22((shop.lane-shop.door).normalized)))<1.3f)return false;
            }
            return true;
        }
        bool RainFree501(Folk f,Vector2 p){
            if(!FolkFree(p,.7f,f)||coop16On&&Coop16Nearest2(p)<=2.2f*2.2f)return false;
            // Two walkers can pick the same empty spot before either one arrives.
            foreach(var other in folks)
                if(other!=f&&other.alive&&other.rainUntil501>Valley.Time&&(other.rainAim501-p).sqrMagnitude<.7f*.7f)return false;
            return true;
        }
        bool RainCover501(Folk f,Vector2 p){
            if(!RainRoom501(p)||!RainFree501(f,p)||!folkWalks.Corner(f.map,p,out var next))return false;
            f.walkCorner=next;f.rainAim501=p;f.think=.2f;
            f.rainUntil501=Valley.Time+18;
            return true;
        }
        void RainSeek501(Folk f){
            int place=Valley.HashInt(f.id,3)-1;
            if(town.RainStop501(f.map,place,out var stop)&&RainCover501(f,stop))return;
            // The striped fronts on Main and South Pleasant.
            for(int k=0;k<2;k++){
                var shop=fronts[k==0?0:8];
                if((shop.door-f.map).sqrMagnitude>16*16)continue;
                var outwards=(shop.lane-shop.door).normalized;
                var side=Right22(outwards)*((f.id&1)==0?1:-1);
                for(int j=0;j<3;j++){
                    var p=shop.door+outwards*(.75f+j*.32f)+side*(1.85f+.2f*place);
                    if(RainCover501(f,p))return;
                }
            }
        }
        static void RainDelay501(Folk f,float now)=>f.rainSearch501=now+4+3*Valley.Hash01(f.id,501);
        static void RainRelease501(Folk f){
            if(f.rainUntil501==0)return;
            f.rainUntil501=0;f.walkCorner=null;f.think=0;
        }
        // Only set direction and pace. FolkStep still checks each step and separates walkers.
        bool RainWalk501(Folk f,ref float wanted,float dt){
            float now=Valley.Time;
            if(!rainFalling501||now<f.rainDue501||f.jogger||f.visit71!=0||!Life21CanStop(f)||
                (f.wear&(RainUmbrella501|Dog22|Child22|Worker22|Parcel22))!=0){
                RainRelease501(f);
                return false;
            }
            wanted=(f.wear&RainHood501)!=0?1.18f:1.36f;
            if(f.rainUntil501<=now){
                RainRelease501(f);
                if(now>=f.rainSearch501&&RainGear501(f)!=RainUmbrella501&&folkWalks.RoutesReady){
                    RainDelay501(f,now);
                    RainSeek501(f);
                }
                if(f.rainUntil501==0)return false;
            }
            var aim=f.rainAim501;
            bool close=(aim-f.map).sqrMagnitude<.09f;
            // Furniture can change, and a passing crowd can push someone off the spot.
            bool arriving=close&&f.walkCorner.HasValue;
            bool displaced=!close&&!f.walkCorner.HasValue;
            if(f.think<=0||arriving||displaced){
                // Keep the reservation and the actual stopping point clear.
                if(!RainFree501(f,aim)||close&&f.map!=aim&&!RainFree501(f,f.map)){
                    RainDelay501(f,now);
                    RainRelease501(f);
                    return false;
                }
                if(!RainRoom501(close?f.map:aim)){
                    RainRelease501(f);
                    return false;
                }
                if(!close&&(f.walkCorner is not Vector2 corner||(corner-f.map).sqrMagnitude<.04f||
                    !folkWalks.WalkLine(f.map,corner))){
                    if(!folkWalks.Corner(f.map,aim,out var next)){
                        RainRelease501(f);
                        return false;
                    }
                    f.walkCorner=next;
                }
                f.think=.25f;
            }
            if(close){
                f.walkCorner=null;f.pace=wanted=0;
                f.rainUntil501=now+2;
                return true;
            }
            var delta=f.walkCorner.Value-f.map;
            f.want=Heading(delta);
            f.heading=FolkTurn(f.heading,f.want,5*dt);
            if(Vector2.Dot(Direction(f.heading),delta)<0){
                if(!RainRoom501(f.map)){
                    RainRelease501(f);
                    return false;
                }
                wanted=0;
            }
            else wanted=Mathf.Min(wanted,delta.magnitude*3);
            return true;
        }
    }
}
