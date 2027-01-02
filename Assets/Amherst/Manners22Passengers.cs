using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // One person at a time through a shuttle's front door. The host moves the
        // ordinary crowd slots, so guests get the same people, gait and foot height.
        struct BusVisit22 {
            public int uid,slot,person;
            public float heard,elapsed;
            public Vector2 door,right,inside,step,walk;
            public bool boarding,atStep,insideCabin;
            internal bool rescue505,tending505;
            internal float tended505;
            internal int patientSlot505,patientId505;
            internal Vector2 scene505;
        }
        readonly BusVisit22[] mannersVisits22=new BusVisit22[6];
        readonly Solid8Shape[] mannersFootHits22=new Solid8Shape[64];
        int mannersBoarded22,mannersAlighted22;

        void MannersEmpty22(bool keepRescue505=false){
            // A host camera cut can leave the crew working beside another player.
            System.Array.Clear(mannersVisits22,0,mannersVisits22.Length-(keepRescue505?2:0));
            System.Array.Clear(mannersFootHits22,0,mannersFootHits22.Length);
        }

        void MannersBus22(int uid,Vector2 lane,Vector2 facing,Vector2 pole,float elapsed){
            if(!mannersLive22||uid==0||!folkReady||!StreetLife||coop16Client||!On(Valley.Sys.Folk))return;
            var right=new Vector2(-facing.y,facing.x);
            var door=lane+facing*1.30f+right*1.05f;
            int pick=-1;
            for(int i=0;i<mannersVisits22.Length-2;i++){
                ref var old=ref mannersVisits22[i];
                if(old.uid==uid){pick=i;break;}
                if(old.uid==0||Valley.Time-old.heard>1)pick=i;
            }
            if(pick<0)return;
            ref var v=ref mannersVisits22[pick];
            if(v.uid!=uid||elapsed<v.elapsed||(v.door-door).sqrMagnitude>=.09f){
                if(elapsed>.75f||!town.Resident(Cell(door))||data.spans.At(door)!=null||
                   (coop16On?Coop16Nearest2(door):(door-FolkEye).sqrMagnitude)>85*85)return;
                v=new BusVisit22{uid=uid,door=door,right=right,inside=door-right*.59f,step=door+right*.38f,slot=-1};
                // Appear inside the closed cabin. Walk out only once the panels have parted.
                if(elapsed<.15f&&MannersLanding22(ref v,facing)){
                    int slot=StreetNewAt(v.inside,Heading(v.step-v.inside));
                    if(slot>=0){
                        var f=folks[slot];
                        f.wear&=~(1<<(int)StreetKit.Item.Umbrella);
                        f.lift=.26f;
                        MannersStartStep22(ref v,slot);
                    }
                }
            }
            v.heard=Valley.Time;
            v.elapsed=elapsed;
            if(v.slot>=0){
                var f=folks[v.slot];
                if(!f.alive||f.id!=v.person||Interrupted22(f)||f.act!=Doing.Bus||f.state!=FolkState.Crossing)v.slot=-1;
                else if(v.insideCabin&&elapsed>=12){FolkRemove(v.slot);v.slot=-1;mannersBoarded22++;}
            }
            // From when the one getting off is down until there is just time to get aboard before the doors close.
            if(elapsed<5.5f||elapsed>8.5f||v.boarding||v.slot>=0)return;
            // Only a waiting passenger can board, from the pavement too. An open umbrella won't fit through the door.
            int chosen=-1;
            float best=4.65f*4.65f;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.state!=FolkState.Standing||f.act!=Doing.Bus||Assigned22(f)||Interrupted22(f)||Talking22(i,f)||f.seasonJump22>0||
                   Has(f,StreetKit.Item.Umbrella)||(f.map-pole).sqrMagnitude>30||Vector2.Dot(f.map-v.door,right)<.65f)continue;
                float d=(f.map-v.step).sqrMagnitude;
                if(d>=best||folkWalks.Kind(f.map)!=FolkWalks.Walk||FolkOnRoad(f.map)||!MannersAisle22(in v,f.map,i))continue;
                best=d;chosen=i;
            }
            if(chosen<0)return;
            v.boarding=true;
            v.walk=folks[chosen].map;
            MannersStartStep22(ref v,chosen);
        }

        void MannersStartStep22(ref BusVisit22 v,int slot){
            var f=folks[slot];
            v.person=f.id;v.slot=slot;v.atStep=false;
            f.walkCorner=null;
            f.act=Doing.Bus;f.state=FolkState.Crossing;f.from=f.map;f.goal=v.walk;
            f.speed=1.48f;f.pace=0;f.vel=default;f.clock=0;
        }

        bool MannersLanding22(ref BusVisit22 v,Vector2 facing){
            for(int k=0;k<3;k++){
                var origin=v.door+facing*(k==0?0:k==1?.95f:-.95f);
                for(int j=0;j<10;j++){
                    var p=origin+v.right*(.85f+j*.40f);
                    if(folkWalks.Kind(p)!=FolkWalks.Walk||FolkOnRoad(p)||town.Paving(p)==1||!StreetRoom(p))continue;
                    if(!MannersAisle22(in v,p,-1))break;
                    v.walk=p;return true;
                }
            }
            return false;
        }

        // Sample just the short walk from the stair to the footpath, once per exchange.
        bool MannersAisle22(in BusVisit22 v,Vector2 end,int except){
            float distance=Vector2.Distance(v.step,end);
            if(distance<.1f||distance>(v.rescue505?11:4.65f))return false;
            var mid=(v.step+end)*.5f;
            int count=solid8==null?0:solid8.Query(mid,distance*.5f+.32f,mannersFootHits22);
            if(count==mannersFootHits22.Length)return false;
            int n=Mathf.Max(1,Mathf.CeilToInt(distance/.32f));
            for(int k=0;k<=n;k++){
                var p=Vector2.Lerp(v.step,end,k/(float)n);
                if(town.KerbsideBarrier(p,.25f)||town.InBuilding(p)||data.spans.At(p)!=null||ParkedAt(p,.3f))return false;
                float ground=data.Height(p);
                for(int i=0;i<count;i++){
                    var shape=mannersFootHits22[i];
                    if(shape.y1>ground+.3f&&shape.y0<ground+1.8f&&shape.Distance(p,out _) < .29f)return false;
                }
                propScratch.Clear();KerbsideProps.Near(p,.25f,propScratch);
                if(propScratch.Count!=0||!MannersFootRoom22(p,except,v.uid))return false;
            }
            return true;
        }

        bool MannersFootRoom22(Vector2 p,int except,int uid){
            if(!coop16ServerOn&&(p-player).sqrMagnitude<(walking?.65f*.65f:2.6f*2.6f))return false;
            if(walking&&!coop16ServerOn&&(parked-p).sqrMagnitude<2.6f*2.6f)return false;
            if(coop16On)for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g==null||!g.here||!g.heard)continue;
                if((g.flags&F16Parked)!=0&&(g.parkedMap-p).sqrMagnitude<2.6f*2.6f)return false;
                if((g.flags&F16Riding)==0&&(g.map-p).sqrMagnitude<((g.flags&F16Walking)!=0?.65f*.65f:2.6f*2.6f))return false;
            }
            for(int i=0;i<folks.Length;i++)
                if(i!=except&&folks[i].alive&&(folks[i].map-p).sqrMagnitude<.60f*.60f)return false;
            for(int i=0;i<Valley.CarCount&&i<Valley.Cars.Length;i++){
                ref readonly var c=ref Valley.Cars[i];
                if(c.id!=uid&&(c.map-p).sqrMagnitude<36&&FolkCarGap(c,p)<.30f)return false;
            }
            return true;
        }

        bool MannersPassenger22(int index,Folk f,float dt){
            if(f.state!=FolkState.Crossing||dt<=0)return false;
            if(!mannersLive22){f.act=Doing.None;return false;}
            long mark=StartCost22();
            bool moved=MannersFootStep22(index,f,dt);
            EndCost22(mark);
            return moved;
        }
        bool MannersFootStep22(int index,Folk f,float dt){
            for(int i=0;i<mannersVisits22.Length;i++){
                ref var v=ref mannersVisits22[i];
                if(v.uid==0||v.slot!=index||v.person!=f.id)continue;
                if(Valley.Time-v.heard>.25f||!v.rescue505&&!v.insideCabin&&v.elapsed>10.85f||!town.Resident(Cell(v.walk))){
                    // A collision or a retired bus must never take a visible passenger with it.
                    if(v.rescue505)SirenRelease505(f);
                    v.slot=-1;f.act=Doing.None;f.goal=v.walk;return false;
                }
                if(v.elapsed<.8f||v.insideCabin)return true;
                if(v.tending505){
                    f.heading=f.want=FolkTurn(f.heading,Heading(v.scene505-f.map),dt*4);
                    if((v.tended505+=dt)<5)return true;
                    if(v.patientId505!=0)SirenAid505(in v,f);
                    v.tending505=v.atStep=false;v.boarding=true;f.life21Pose=Life21Pose.None;
                }
                var to=(v.atStep?v.boarding?v.inside:v.walk:v.step)-f.map;
                float left=to.magnitude;
                f.heading=f.want=FolkTurn(f.heading,Heading(to),6*dt);
                float target=v.atStep?Mathf.Min(1,Mathf.Sqrt(3*left)):1;
                f.pace=Mathf.MoveTowards(f.pace,target,dt*3.5f);
                float move=Mathf.Min(left,dt*f.pace*f.speed);
                var next=f.map+to.normalized*move;
                if(!MannersFootRoom22(next,index,v.uid)){f.pace=0;f.vel=default;return true;}
                f.vel=(next-f.map)/dt;f.map=next;
                f.phase=Mathf.Repeat(f.phase+move/Folk9Stride(f),1);
                // The shuttle's tread tops are .155 and .25 m above its chassis origin.
                float side=Vector2.Dot(f.map-v.door,v.right);
                float lift=Mathf.Lerp(folkWalks.Lift(f.map),.165f,Mathf.InverseLerp(.21f,-.03f,side));
                lift=Mathf.Lerp(lift,.26f,Mathf.InverseLerp(-.12f,-.32f,side));
                f.lift=Mathf.MoveTowards(f.lift,lift,dt*1.8f);
                if(move<left)return true;
                if(!v.atStep){v.atStep=true;return true;}
                // Stay in view until the doors have closed around the passenger.
                if(v.boarding){v.insideCabin=true;f.pace=0;f.vel=default;return true;}
                if(v.rescue505){
                    v.tending505=true;f.vel=default;f.pace=0;
                    f.life21Pose=Life21Pose.Crouch;f.life21PoseIn=0;
                    return true;
                }
                v.slot=-1;
                f.act=Doing.None;f.state=FolkState.Walking;f.think=0;f.clock=0;
                mannersAlighted22++;
                return true;
            }
            // Lost the visit on reset. The ordinary crossing finishes at v.walk.
            f.act=Doing.None;
            return false;
        }
    }
}
