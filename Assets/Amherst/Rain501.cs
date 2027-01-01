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
            if(f.act==Doing.Bus)return RainHood501;
            if(f.jogger||(f.wear&(Dog22|Child22|Worker22|Parcel22))!=0)return 0;
            return Valley.Hash01(f.id,27)<.55f?RainUmbrella501:Valley.Hash01(f.id,28)<.65f?RainHood501:0;
        }
        static bool RainHolding501(Folk f)=>Has(f,StreetKit.Item.Umbrella)||f.rainOpen501>0;
        static void RainArrive501(Folk f,int wear){
            f.rainOpen501=(wear&RainUmbrella501)!=0?1:0;
            f.rainHood501=(wear&RainHood501)!=0?1:0;
        }
        static void RainFold501(Folk f,float dt){
            f.rainHood501=Mathf.MoveTowards(f.rainHood501,Has(f,StreetKit.Item.Hood)?1:0,dt*1.6f);
            f.rainOpen501=Mathf.MoveTowards(f.rainOpen501,Has(f,StreetKit.Item.Umbrella)?1:0,dt*2.4f);
        }
        static float RainPace501(float rain)=>1-.1f*Mathf.Clamp01(rain);
        static void RainStand501(Folk f){
            f.state=FolkState.Walking;f.act=Doing.None;f.clock=0;
            f.want=f.heading;f.think=.75f;f.pace=0;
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
                if(!wet&&!changed&&f.rainDue501==0)continue;
                if(changed){
                    f.rainDue501=now+.25f+3.5f*Valley.Hash01(f.id,wet?254:255);
                    f.rainSearch501=f.rainDue501;f.rainUntil501=0;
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

        bool RainCover501(Folk f,Vector2 p){
            if(folkWalks.Kind(p)!=FolkWalks.Walk||town.Blocked(p,.24f)||FolkOnRoad(p)||
                !FolkFree(p,.7f)||!Life21Path(f.map,p))return false;
            f.rainAim501=p;
            f.rainUntil501=Valley.Time+12;
            return true;
        }
        void RainSeek501(Folk f){
            int place=Valley.HashInt(f.id,3)-1;
            if(town.RainStop501(f.map,place,out var stop)&&RainCover501(f,stop))return;
            // The striped fronts on Main and South Pleasant. Keep the doorway open.
            for(int k=0;k<2;k++){
                var shop=fronts[k==0?0:8];
                if((shop.door-f.map).sqrMagnitude>16*16)continue;
                var outwards=(shop.lane-shop.door).normalized;
                var side=Right22(outwards)*((f.id&1)==0?1:-1);
                for(int j=0;j<3;j++){
                    var p=shop.door+outwards*(.75f+j*.32f)+side*(1.3f+.3f*place);
                    if(RainCover501(f,p))return;
                }
            }
        }
        // Supply only a heading and pace. Normal curb, crowd and car checks still run.
        bool RainWalk501(Folk f,ref float wanted,float dt){
            float now=Valley.Time;
            if(!rainFalling501||now<f.rainDue501||f.jogger||f.visit71!=0||!Life21CanStop(f))return false;
            if((f.wear&RainUmbrella501)!=0)return false;
            wanted=(f.wear&RainHood501)!=0?1.18f:1.36f;
            if(f.rainUntil501<=now&&now>=f.rainSearch501&&RainGear501(f)!=RainUmbrella501){
                f.rainSearch501=now+4+3*Valley.Hash01(f.id,501);
                RainSeek501(f);
            }
            if(f.rainUntil501<=now)return false;
            var delta=f.rainAim501-f.map;
            if(delta.sqrMagnitude<.16f){
                wanted=0;
                f.rainUntil501=now+2;f.think=0;
                return true;
            }
            f.want=Heading(delta);
            f.heading=FolkTurn(f.heading,f.want,5*dt);
            if(Vector2.Dot(Direction(f.heading),delta)<0)wanted=0;
            return true;
        }
    }
}
