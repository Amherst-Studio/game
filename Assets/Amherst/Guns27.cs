using System.Diagnostics;
using UnityEngine;
using static Amherst.WorldData;

// Guns, health and death. Officers and townspeople have health; at zero they stay down.
// This file: tuning, health, death, the ground pickups, saving and the tick.
// Guns27Aim.cs is the player's pistol, Guns27Armed.cs the officers and the hidden guns,
// Guns27Art.cs the models, sounds and poses, Guns27Probe.cs the test (-guns27Probe).
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // ------------------------------------------------------------ tuning
        const float Guns27Health=100,Guns27Fist=10,Guns27ThirdFist=14,Guns27Knife=50,Guns27Body=40,Guns27Head=100;
        const float Guns27CarFrom=9,Guns27CarKills=18;              // m/s
        const float Guns27BodyStays=60,Guns27BodyFar=45;            // s, m
        const float Guns27DropStays=180,Guns27DropReach=1.3f;
        const int Guns27Magazine=12,Guns27Most=60,Guns27OfficerRounds=12,Guns27FolkRounds=6,Guns27Drops=8;
        const float Guns27KillWeight=.5f,Guns27FolkStars=3,Guns27OfficerStars=4,Guns27ShotStars=2;
        const float Guns27Heard=120;

        sealed partial class Folk { public int guns27HurtId,guns27DeadId;public float guns27Hurt,guns27DiedAt; }
        sealed partial class Street13Officer {
            public float guns27Hurt,guns27DiedAt,guns27Cool;
            internal float draw77;
            public bool guns27Dead,guns27Drawn,guns27Warned;
        }
        struct Guns27Drop { public bool on;public Vector2 map;public Vector3 at;public int rounds,number;internal int row81;public float age,yaw; }
        readonly Guns27Drop[] guns27Drops=new Guns27Drop[Guns27Drops];
        bool guns27Bury,guns27Raw;                  // raw: the test reads devices itself
        Vector2 guns27WasAt;float guns27Speed;
        int guns27Serial,guns27Kills;
        double guns27Ms,guns27Worst;int guns27Frames;
        readonly Stopwatch guns27Watch=new Stopwatch();

        bool Guns27Live=>street13On&&!Valley.Failed("guns27");
        static bool Guns27Dead(Folk f)=>f.guns27DeadId==f.id;
        // Children, and whoever a job, a talk or a phone call is holding on to.
        // The first punch breaks up a conversation without taking health. Rag10Free ends the talk.
        // A car does not wait for the end of a talk: only children and people with a part to play survive it,
        // and they do not break apart either.
        bool Guns27Kept(Folk f)=>(f.wear&Child22)!=0||f.life21!=0||f.seasonJump22>0||Heat21OnPhone(f);
        bool Guns27Spared(int slot,Folk f)=>(f.wear&Child22)!=0||
            (fight30Bare?Fight30Held(slot,f)||Fight30Pair35(f):Protected22(slot,f));
        static float Guns27CarHarm(float speed)=>Mathf.Abs(speed)<Guns27CarFrom?0:
            Guns27Health*(Mathf.Abs(speed)-Guns27CarFrom)/(Guns27CarKills-Guns27CarFrom);

        // ------------------------------------------------------------ harm
        // True: that was the last of their health, or it was gone already.
        bool Guns27Harm(int slot,float damage,bool mine,Vector3 push,string cause76=null){
            if(!Guns27Live||!folkReady)return false;
            var f=folks[slot];
            if(!f.alive)return false;
            if(Guns27Dead(f))return true;
            if((cause76=="runover"?Guns27Kept(f):Guns27Spared(slot,f))||damage<=0)return false;
            if(f.guns27HurtId!=f.id){f.guns27HurtId=f.id;f.guns27Hurt=0;}
            f.guns27Hurt+=damage;
            if((cause76==null||cause76=="stabbed")&&push.sqrMagnitude<30)
                Wound80(f.rag!=null?f.rag.doll.hips.position:data.World(f.map,f.lift+1.32f*f.scale),push.normalized,false);
            Voice76.StopCivilian76(100000+f.id);
            // Words when they still can, otherwise a cry.
            bool words76=f.guns27Hurt<Guns27Health&&f.guns27Hurt>=Guns27Health*.5f&&React76(slot,Hurt76);
            if(!Valley.Headless&&!words76){
                string reaction76=f.guns27Hurt>=Guns27Health?"dying":cause76??(damage>Guns27Fist?"hard":"light");
                HitBody76(f.id,reaction76,f.rag!=null?f.rag.doll.hips.position:data.World(f.map,f.lift+1.4f*f.scale));
            }
            if(f.guns27Hurt<Guns27Health){
                if(cause76=="shot"&&mine)Hit132Bullet(f,null,push,damage);
                if(mine)Guns27Provoke(slot);
                return false;
            }
            Guns27Die(slot,mine,push);
            return true;
        }
        void Guns27Die(int slot,bool mine,Vector3 push){
            var f=folks[slot];int id=f.id;
            Guns27ShooterDown(slot,id);
            f.guns27DeadId=id;f.guns27DiedAt=Valley.Time;guns27Kills++;
            f.pinned=false;f.flee=f.gawk=f.bump=f.flinch=0;f.partner=-1;
            for(int i=0;i<street13People.Length;i++)
                if(street13People[i].mode!=0&&street13People[i].slot==slot&&street13People[i].id==id)street13People[i]=default;
            street13Counted[slot]=id;
            if(f.rag==null&&f.coop29Down<=0&&(Rag10On||coop16ServerOn)&&!Rag10Hit(slot,push,3)){Guns27FreeRag();Rag10Hit(slot,push,3);}
            if(mine)Street13Crime(Guns27KillWeight,Guns27FolkStars,id);
            if(f.alive&&f.id==id&&f.rag==null&&f.coop29Down<=0)FolkRemove(slot);      // nothing to lie down with
        }
        bool Guns27HarmOfficer(Street13Officer o,float damage,bool mine,Vector3 push){
            if(!Guns27Live||!o.on)return false;
            if(o.guns27Dead)return true;
            if(damage<=0)return false;
            o.guns27Hurt+=damage;
            FootHit76(o,o.guns27Hurt>=Guns27Health);
            if(o.guns27Hurt<Guns27Health){
                if(mine&&!fight30Bare&&push.sqrMagnitude>5.9f&&push.sqrMagnitude<6.6f)
                    Hit132Bullet(null,o,push,damage);
                return false;
            }
            int row81=o.carbine81?Arms29.Carbine81:7;
            if(mine)Street13Crime(Guns27KillWeight,Guns27OfficerStars);
            o.guns27Dead=true;o.guns27DiedAt=Valley.Time;o.arrest=0;o.guns27Drawn=false;guns27Kills++;
            if(o.rag==null){
                Street13Floor(o,push);
                if(o.rag==null){Guns27FreeRag();Street13Floor(o,push);}
                if(o.rag==null)o.rig.body.rotation=o.rig.body.rotation*Quaternion.Euler(-90,0,0);
            }
            Guns27DropAt(o.map,Arms29.Rows[row81].officerDrop,row81);
            return true;
        }
        // All the rag dolls are lying somewhere: the oldest body goes.
        void Guns27FreeRag(){
            int oldest=-1;float at=float.MaxValue;
            for(int i=0;i<folks.Length;i++)
                if(folks[i].alive&&Guns27Dead(folks[i])&&folks[i].rag!=null&&folks[i].guns27DiedAt<at){at=folks[i].guns27DiedAt;oldest=i;}
            if(oldest>=0){FolkRemove(oldest);return;}
            foreach(var o in street13Officers)if(o!=null&&o.on&&o.guns27Dead&&o.rag is {used:true}){Guns27Bury(o);return;}
        }
        // A car ran into somebody (Rag10Folk.cs).
        void Guns27RunDown(int slot,Rigidbody body,float speedIn){
            if(body==chassis&&!walking)PatrolImpact76(Coop16Me,true);
            bool rolling=body==chassis&&bailRoll70;
            if(!Guns27Harm(slot,Guns27CarHarm(speedIn),body==chassis&&(!walking||rolling),default,"runover")&&rolling&&street13On){
                street13Counted[slot]=folks[slot].id;
                TalkDeed22(TalkWord22.ranover);
                Street13Crime(Street13HeatRunOver,1,folks[slot].id);
            }
        }
        // A body stays a minute, and goes only when nobody sees it.
        bool Guns27BodyGone(float diedAt,Vector3 at)=>
            Valley.Time-diedAt>=Guns27BodyStays&&(new Vector2(at.x,-at.z)-Coop29Nearest(new Vector2(at.x,-at.z))).sqrMagnitude>Guns27BodyFar*Guns27BodyFar&&!Valley.Visible(at,1.2f);

        void Guns27Bury(Street13Officer o){guns27Bury=true;Street13Dismiss(o);guns27Bury=false;}
        void Guns27Corpses(){
            foreach(var o in street13Officers){
                if(o==null||!o.on||!o.guns27Dead)continue;
                if(o.rag!=null){
                    if(!o.rag.used)o.rag=null;
                    else{var hips=o.rag.doll.hips.position;o.map=new Vector2(hips.x,-hips.z);}
                }
                if(Guns27BodyGone(o.guns27DiedAt,data.World(o.map,.3f)))Guns27Bury(o);
            }
        }

        // ------------------------------------------------------------ on the ground
        bool Guns27Dry(Vector2 p)=>!town.InBuilding(p)&&!Swim21Holds(p);
        void Guns27DropAt(Vector2 at,int rounds,int row81=7){
            var spot=at;float turn=Valley.Hash01(++guns27Serial,2711)*Mathf.PI*2;
            for(int k=0;k<12;k++){
                var q=at+Direction(turn+k*Mathf.PI/6)*(k<6?.85f:.5f);
                if(Guns27Dry(q)&&Guns27Dry((q+at)*.5f)){spot=q;break;}
            }
            if(coop16On){
                Coop29Drop(5,spot,town.WalkLift(spot)+.025f,turn,Coop29Item.Gun(rounds,row81));
                return;
            }
            int slot=0;
            for(int i=0;i<guns27Drops.Length;i++){
                if(!guns27Drops[i].on){slot=i;break;}
                if(guns27Drops[i].age>guns27Drops[slot].age)slot=i;
            }
            guns27Drops[slot]=new Guns27Drop{on=true,map=spot,at=data.World(spot,town.WalkLift(spot)+.025f),rounds=rounds,row81=row81,yaw=turn*Mathf.Rad2Deg};
        }
        void Guns27DropTick(float dt){
            for(int i=0;i<guns27Drops.Length;i++){
                if(!guns27Drops[i].on||guns27Drops[i].number!=0)continue;
                guns27Drops[i].age+=dt;
                if(guns27Drops[i].age>Guns27DropStays){guns27Drops[i].on=false;continue;}
                if(!Guns27Live||!Feet13||Move10Limp||(guns27Drops[i].map-player).sqrMagnitude>Guns27DropReach*Guns27DropReach)continue;
                int row81=guns27Drops[i].row81;
                if(Arms29Owns(row81)&&arms29Rounds[row81]>=Arms29.Rows[row81].most)continue;
                guns27Drops[i].on=false;
                Guns27Give(guns27Drops[i].rounds,row81);
            }
        }

        // ------------------------------------------------------------ saving and losing
        void Guns27Save(Valley.Store store){
            store.SetBool("guns27.v1.owned",guns27Owned);
            store.SetInt("guns27.v1.rounds",arms29Rounds[7]);
            Arms29SaveTo(store);
        }
        void Guns27Load(Valley.Store store){
            guns27Owned=store.GetBool("guns27.v1.owned",false);
            arms29Rounds[7]=guns27Owned?Mathf.Clamp(store.GetInt("guns27.v1.rounds",0),0,Guns27Most):0;
            arms29Mag[7]=Mathf.Min(Guns27Magazine,arms29Rounds[7]);
            for(int i=0;i<guns27Drops.Length;i++)guns27Drops[i].on=false;
            Guns27Holster();
            Arms29LoadFrom(store);
        }
        // Arrested: the pistol is taken. Knocked out: it is still in the jacket.
        void Guns27Arrested(){
            Guns27Holster();
            Arms29Take(Arms29.FirstGun,Arms29.Count-1);
        }

        // ------------------------------------------------------------ frame
        void Guns27Start(){Guns27ArtStart();guns27WasAt=player;Arms29ArtStart();}
        void Guns27Dispose(){Guns27Clear();Guns27ArtDispose();Arms29Dispose();}
        // A new place, or the end: nobody is aiming at anybody. Bodies and guns stay where they are.
        void Guns27Clear(){
            if(!coop16On||guns27Shooter.foe==Coop16Me)Guns27Release();
            Guns27Holster();
            guns27WasAt=player;
        }
        void Guns27Tick(float dt){
            guns27Watch.Restart();
            guns27Speed=Mathf.Min(12,(player-guns27WasAt).magnitude/dt);guns27WasAt=player;
            Guns27Weapon(dt);
            if(Guns27Live){if(!coop16On){Guns27Corpses();Guns27ShooterTick(dt);}Guns27DropTick(dt);}
            else Guns27Withdraw();
            guns27Watch.Stop();
            guns27Ms=guns27Watch.Elapsed.TotalMilliseconds;
            Arms29Tick(dt);
        }
        // The system is disabled: the bodies go, nobody stays wounded or held.
        // Guns on the ground are kept, unseen and not ageing, and lie there again afterwards.
        void Guns27Withdraw(){
            Guns27Release();
            foreach(var o in street13Officers){
                if(o==null)continue;
                if(o.on&&o.guns27Dead)Guns27Bury(o);
                o.guns27Hurt=0;o.guns27Drawn=o.guns27Warned=false;
            }
            if(folkReady)for(int i=0;i<folks.Length;i++)if(folks[i].alive&&Guns27Dead(folks[i]))FolkRemove(i);
        }
        void Guns27Late(float dt){
            guns27Watch.Restart();
            Guns27Draw(dt);
            Arms29HandLate(dt);
            guns27Watch.Stop();
            double ms=guns27Ms+guns27Watch.Elapsed.TotalMilliseconds;guns27Ms=0;
            guns27Frames++;guns27CostSum+=ms;if(ms>guns27Worst)guns27Worst=ms;
            Arms29PlacesLate(dt);
        }
        double guns27CostSum;
    }

    public sealed partial class Neighborhood
    {
        // How far a line runs before something built is in the way; 'range' if nothing is.
        // A shot at an aircraft can pass above a roof. Keep tall mesh facades solid.
        internal float Guns27Built(Vector3 from,Vector3 dir,float least,float range){
            var o=new Vector2(from.x,-from.z);var d=new Vector2(dir.x,-dir.z);
            var end=o+d*range;Vector2 low=Vector2.Min(o,end),high=Vector2.Max(o,end);
            foreach(var block in active.Values){
                if(high.x<block.lower.x-.22f||low.x>block.upper.x+.22f||high.y<block.lower.y-.22f||low.y>block.upper.y+.22f)continue;
                foreach(var h in block.tile.houses){
                    // In the footprint's own frame.
                    var q=o-h.center;
                    float x=q.x*h.cos+q.y*h.sin,y=q.y*h.cos-q.x*h.sin,dx=d.x*h.cos+d.y*h.sin,dy=d.y*h.cos-d.x*h.sin;
                    float enter=least,leave=range;
                    if(!Guns27Side(x,dx,h.half.x+.15f,ref enter,ref leave)||!Guns27Side(y,dy,h.half.y+.15f,ref enter,ref leave))continue;
                    float t=enter;
                    if(h.poly.Length>0&&!h.Contains(o+d*enter,0)){
                        t=float.MaxValue;
                        for(int i=0,j=h.poly.Length-1;i<h.poly.Length;j=i++){
                            Vector2 a=h.poly[j],edge=h.poly[i]-a,to=a-o;
                            float cross=d.x*edge.y-d.y*edge.x;
                            if(Mathf.Abs(cross)<1e-6f)continue;
                            float along=(to.x*edge.y-to.y*edge.x)/cross,on=(to.x*d.y-to.y*d.x)/cross;
                            if(on>=0&&on<=1&&along>=enter&&along<t)t=along;
                        }
                        if(t>leave)continue;
                    }
                    if(h.low){
                        float top=Data.Height(h.center)+(h.tall>0?h.tall:1.45f);
                        if(Mathf.Min(from.y+dir.y*t,from.y+dir.y*leave)>top)continue;
                    }else if(dir.y>.12f&&from.y+dir.y*t>Data.Height(h.center)+Mathf.Max(19,h.tall)&&
                        !Physics.Raycast(from+dir*Mathf.Max(0,t-.25f),dir,leave-t+.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                        continue;
                    }
                    range=t;
                }
            }
            return range;
        }
        static bool Guns27Side(float o,float d,float half,ref float enter,ref float leave){
            if(Mathf.Abs(d)<1e-6f)return Mathf.Abs(o)<=half;
            float a=(-half-o)/d,b=(half-o)/d;
            if(a>b){var s=a;a=b;b=s;}
            enter=Mathf.Max(enter,a);leave=Mathf.Min(leave,b);
            return enter<=leave;
        }
    }

    public sealed partial class Events16Host
    {
        // A protest sign fills the hand.
        internal bool Guns27HandsFull=>events20PlayerSign;
    }
}
