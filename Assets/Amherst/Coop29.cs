using System;
using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Vector2 Coop29Home=>coop29Away?coop29Home:player;
        bool coop29Away,coop29HomeSafe;
        Vector2 coop29Home;
        Vector2 Coop29Nearest(Vector2 at)=>Coop29Nearest(at,out _);
        Vector2 Coop29Nearest(Vector2 at,out Coop16Guest peer){
            peer=null;
            if(!coop16On)return player;
            var best=coop16ServerOn?Vector2.positiveInfinity:Coop29Home;
            float distance=coop16ServerOn?float.PositiveInfinity:(best-at).sqrMagnitude;
            for(int i=coop16ServerOn?1:0;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(i==Coop16Me||!g.here||!g.heard)continue;
                float d=(g.map-at).sqrMagnitude;
                if(d<distance){best=g.map;distance=d;peer=g;}
            }
            return best;
        }
        bool Coop29Keeps(Vector2 place,float reach=350){
            if(!coop16On)return false;
            for(int i=coop16ServerOn?1:0;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(i!=Coop16Me&&g.here&&g.heard&&(g.map-place).sqrMagnitude<=reach*reach)return true;
            }
            return false;
        }

        // The ordinary fields are live while a seat is in use. Copy the small
        // Heat21 arrays by value, so no two seats can share a call or a clue.
        struct Coop29Record {
            // Each player keeps their own search progress.
            public Vector2 police30Going;
            public int police30Key;
            public float police30Earned,police30Unseen,police30Glimpse,heat21Stared;
            public int street13Stars,street13LastDriver,street13Dry,heat21PendCar,heat21CarWas,heat21CarLast,heat21Peak,heat21Told,heat21CircleLevel,heat21Give,heat21Mash,heat21Prompt,heat21Near,heat21Claim;
            public float street13Heat,street13Hidden,street13Look_,street13Spawn,street13Alert,heat21PendWeight,heat21PendLeast,heat21CircleLeft,heat21PatrolWait,heat21LookClock,heat21GiveClock,heat21Grace,guns27FiredAt;
            public bool street13Seen,street13Searching,street13Changed,heat21On,heat21Probing,heat21Tracked,heat21Sighted,heat21LookKnown,heat21CarKnown,heat21LookTrue,heat21CarTrue,heat21Circle,heat21Gave,heat21HadBat;
            public Vector2 street13LastSeen,heat21PendAt,heat21CarAt,heat21CircleAt;
            public string heat21PendCarName;
            public Heat21Call call0,call1;
            public int pend0,pend1,pend2,look0,look1,look2;
        }
        readonly Coop29Record[] coop29Records=new Coop29Record[Net16Session.MaxPeers];
        Coop29Record Coop29SaveRecord()=>new Coop29Record{
            police30Going=police30Going,police30Key=police30Key,
            police30Earned=police30Earned,police30Unseen=police30Unseen,police30Glimpse=police30Glimpse,heat21Stared=heat21Stared,
            street13Stars=street13Stars,
            street13LastDriver=street13LastDriver,
            street13Dry=street13Dry,
            heat21PendCar=heat21PendCar,
            heat21CarWas=heat21CarWas,
            heat21CarLast=heat21CarLast,
            heat21Peak=heat21Peak,
            heat21Told=heat21Told,
            heat21CircleLevel=heat21CircleLevel,
            heat21Give=heat21Give,
            heat21Mash=heat21Mash,
            heat21Prompt=heat21Prompt,
            heat21Near=heat21Near,
            heat21Claim=heat21Claim,
            street13Heat=street13Heat,
            street13Hidden=street13Hidden,
            street13Look_=street13Look_,
            street13Spawn=street13Spawn,
            street13Alert=street13Alert,
            heat21PendWeight=heat21PendWeight,
            heat21PendLeast=heat21PendLeast,
            heat21CircleLeft=heat21CircleLeft,
            heat21PatrolWait=heat21PatrolWait,
            heat21LookClock=heat21LookClock,
            heat21GiveClock=heat21GiveClock,
            heat21Grace=heat21Grace,
            guns27FiredAt=guns27FiredAt,
            street13Seen=street13Seen,
            street13Searching=street13Searching,
            street13Changed=street13Changed,
            heat21On=heat21On,
            heat21Probing=heat21Probing,
            heat21Tracked=heat21Tracked,
            heat21Sighted=heat21Sighted,
            heat21LookKnown=heat21LookKnown,
            heat21CarKnown=heat21CarKnown,
            heat21LookTrue=heat21LookTrue,
            heat21CarTrue=heat21CarTrue,
            heat21Circle=heat21Circle,
            heat21Gave=heat21Gave,
            heat21HadBat=heat21HadBat,
            street13LastSeen=street13LastSeen,
            heat21PendAt=heat21PendAt,
            heat21CarAt=heat21CarAt,
            heat21CircleAt=heat21CircleAt,
            heat21PendCarName=heat21PendCarName,
            call0=heat21Calls[0],
            call1=heat21Calls[1],
            pend0=heat21PendLook[0],
            pend1=heat21PendLook[1],
            pend2=heat21PendLook[2],
            look0=heat21LookWas[0],
            look1=heat21LookWas[1],
            look2=heat21LookWas[2],
        };
        void Coop29LoadRecord(in Coop29Record k){
            police30Going=k.police30Going;police30Key=k.police30Key;
            police30Earned=k.police30Earned;police30Unseen=k.police30Unseen;police30Glimpse=k.police30Glimpse;heat21Stared=k.heat21Stared;
            street13Stars=k.street13Stars;
            street13LastDriver=k.street13LastDriver;
            street13Dry=k.street13Dry;
            heat21PendCar=k.heat21PendCar;
            heat21CarWas=k.heat21CarWas;
            heat21CarLast=k.heat21CarLast;
            heat21Peak=k.heat21Peak;
            heat21Told=k.heat21Told;
            heat21CircleLevel=k.heat21CircleLevel;
            heat21Give=k.heat21Give;
            heat21Mash=k.heat21Mash;
            heat21Prompt=k.heat21Prompt;
            heat21Near=k.heat21Near;
            heat21Claim=k.heat21Claim;
            street13Heat=k.street13Heat;
            street13Hidden=k.street13Hidden;
            street13Look_=k.street13Look_;
            street13Spawn=k.street13Spawn;
            street13Alert=k.street13Alert;
            heat21PendWeight=k.heat21PendWeight;
            heat21PendLeast=k.heat21PendLeast;
            heat21CircleLeft=k.heat21CircleLeft;
            heat21PatrolWait=k.heat21PatrolWait;
            heat21LookClock=k.heat21LookClock;
            heat21GiveClock=k.heat21GiveClock;
            heat21Grace=k.heat21Grace;
            guns27FiredAt=k.guns27FiredAt;
            street13Seen=k.street13Seen;
            street13Searching=k.street13Searching;
            street13Changed=k.street13Changed;
            heat21On=k.heat21On;
            heat21Probing=k.heat21Probing;
            heat21Tracked=k.heat21Tracked;
            heat21Sighted=k.heat21Sighted;
            heat21LookKnown=k.heat21LookKnown;
            heat21CarKnown=k.heat21CarKnown;
            heat21LookTrue=k.heat21LookTrue;
            heat21CarTrue=k.heat21CarTrue;
            heat21Circle=k.heat21Circle;
            heat21Gave=k.heat21Gave;
            heat21HadBat=k.heat21HadBat;
            street13LastSeen=k.street13LastSeen;
            heat21PendAt=k.heat21PendAt;
            heat21CarAt=k.heat21CarAt;
            heat21CircleAt=k.heat21CircleAt;
            heat21PendCarName=k.heat21PendCarName;
            heat21Calls[0]=k.call0;
            heat21Calls[1]=k.call1;
            heat21PendLook[0]=k.pend0;
            heat21PendLook[1]=k.pend1;
            heat21PendLook[2]=k.pend2;
            heat21LookWas[0]=k.look0;
            heat21LookWas[1]=k.look1;
            heat21LookWas[2]=k.look2;
        }
        struct Coop29Kept {
            public bool active;
            public int seat;
            public Coop29Record record;
            public Vector2 player,parked,street13OwnMap;
            public float heading,speed,parkedHeading,street13OwnHeading,guns27Speed;
            public bool walking,street13Other,street13Bat,touring;
            public int street13Outcome,street13Type,street13Paint;
            public Overpasses.Deck floor,parkFloor,street13OwnDeck;
            public Vector3 forward;
        }
        bool coop29Nested,coop29Quiet,coop29FriendDown;
        int coop29Keeper=255,coop29Serial;
        bool Coop29Host=>!coop16On||!coop16Client;
        bool Coop29OwnCrowd=>!coop16Client||!coop16FolkHeard||coop29Keeper==Coop16Me;
        // 255 denotes the host. Law assigns groups and fills the sight masks.
        readonly byte[] coop29Keepers=new byte[Net16Session.MaxPeers],coop29Serials=new byte[Net16Session.MaxPeers];
        readonly (Coop29Fired flash,int next)[] fix128KeeperFire=new (Coop29Fired,int)[Net16Session.MaxPeers];
        readonly Coop29Cadence[] coop29Cadence=new Coop29Cadence[Net16Session.MaxPeers];
        readonly Coop29ExpectedShot[] coop29ExpectedShots=new Coop29ExpectedShot[Net16Session.MaxPeers*256];
        readonly Coop29SceneClock[] coop29Scenes=new Coop29SceneClock[256];
        int Coop29Keeper(int seat)=>coop29Keepers[seat];
        void Coop29AssignKeeper(int seat,int keeper,int serial){
            if(keeper!=coop29Keepers[seat]||serial!=coop29Serials[seat]){
                Array.Clear(coop29ExpectedShots,seat*256,256);
                int kept=0;
                for(int i=0;i<coop29WaitingCount;i++)if(coop29WaitingFired[i].index!=seat)
                    coop29WaitingFired[kept++]=coop29WaitingFired[i];
                coop29WaitingCount=kept;
            }
            coop29Keepers[seat]=(byte)keeper;coop29Serials[seat]=(byte)serial;
        }
        bool Coop29PlayerSeat(int seat)=>Coop29Seat(seat)&&(!coop16ServerOn||seat!=0);
        Coop16Guest Coop29Guest=>coop29Away?coop16Guests[coop16PoliceFor]:null;
        Coop29Kept Coop29As(int seat){
            if(coop16PoliceFor>=0){
                if(!coop29Nested)Debug.LogError("Coop29As cannot nest");
                coop29Nested=true;return default;
            }
            if(!coop16On||!Coop29PlayerSeat(seat)||seat==0&&coop16Client)return default;
            bool away=seat!=Coop16Me;
            var g=coop16Guests[seat];
            if(away&&(!g.here||!g.heard))return default;
            var k=new Coop29Kept{
                active=true,seat=seat,record=Coop29SaveRecord(),
                player=player,
                parked=parked,
                street13OwnMap=street13OwnMap,
                heading=heading,
                speed=speed,
                parkedHeading=parkedHeading,
                street13OwnHeading=street13OwnHeading,
                guns27Speed=guns27Speed,
                walking=walking,
                street13Other=street13Other,
                street13Bat=street13Bat,
                touring=touring,
                street13Outcome=street13Outcome,
                street13Type=street13Type,
                street13Paint=street13Paint,
                floor=floor,
                parkFloor=parkFloor,
                street13OwnDeck=street13OwnDeck,
                forward=Valley.PlayerForward,
            };
            coop16PoliceFor=seat;
            if(!away)return k;
            coop29HomeSafe=Coop29Safe(Coop16Me);coop29Home=player;coop29HomeSpeed94=speed;
            if(g.seat==Coop16Me)homeBody94=walking?null:Body94();
            coop29Away=true;
            if(!coop16Client&&!coop16ServerOn)coop29Records[0]=k.record;
            ref var record=ref coop29Records[seat];
            Coop29LoadRecord(record);
            if(g.stars==0&&street13Stars>0){Street13PoliceClear();Heat21Set(0);}
            if(g.stars>0&&street13Stars==0){
                Police30Fresh();street13LastSeen=g.map;street13Seen=street13Changed=false;police30Key=0;
            }
            street13Stars=g.stars;street13Heat=coop16Heat[seat];
            player=g.map;heading=g.heading;speed=g.speed;walking=(g.flags&F16Walking)!=0;
            floor=data.spans.At(player);
            // Out means knocked out or arrested (the guest says so), not merely knocked over. A keeper only has the flags.
            street13Outcome=(coop16Client?(g.flags&F16Down)!=0:Coop16Now<coop29OutUntil[seat])?1:0;
            var dir=Direction(heading);Valley.PlayerForward=new Vector3(dir.x,0,-dir.y);
            street13Other=(g.flags&F16Other)!=0;touring=(g.flags&F16Coupe)!=0;
            street13Type=g.type;street13Paint=g.paint;
            street13OwnMap=g.parkedMap;street13OwnHeading=g.parkedHeading;street13OwnDeck=data.spans.At(g.parkedMap);
            bool standing=(g.flags&(F16Walking|F16Riding|F16Triumph))!=0;
            parked=standing?g.parkedMap:player;parkedHeading=standing?g.parkedHeading:heading;parkFloor=standing?street13OwnDeck:floor;
            guns27Speed=Mathf.Min(12,Mathf.Abs(speed));street13Bat=g.pose.held==3;
            return k;
        }
        void Coop29Back(in Coop29Kept k){
            if(!k.active)return;
            int seat=k.seat;
            coop29Records[seat]=Coop29SaveRecord();
            coop16PoliceFor=-1;
            if(!coop29Away)return;
            coop29Away=false;
            coop16Guests[seat].stars=street13Stars;coop16Heat[seat]=street13Heat;
            Coop29LoadRecord(!coop16Client&&!coop16ServerOn?coop29Records[0]:k.record);
            player=k.player;
            parked=k.parked;
            street13OwnMap=k.street13OwnMap;
            heading=k.heading;
            speed=k.speed;
            parkedHeading=k.parkedHeading;
            street13OwnHeading=k.street13OwnHeading;
            guns27Speed=k.guns27Speed;
            walking=k.walking;
            street13Other=k.street13Other;
            street13Bat=k.street13Bat;
            touring=k.touring;
            street13Outcome=k.street13Outcome;
            street13Type=k.street13Type;
            street13Paint=k.street13Paint;
            floor=k.floor;
            parkFloor=k.parkFloor;
            street13OwnDeck=k.street13OwnDeck;
            Valley.PlayerForward=k.forward;
        }
        Vector3 Coop29Size(){
            var g=Coop29Guest;
            if(g==null)return chassis.GetComponent<BoxCollider>().size;
            if(Bike29Peer(g))return new Vector3(.65f,1,1.8f);
            if(g.pose.pose==Lake27BoatPose)return new Vector3(1.45f,1,4.2f);
            int shape78=street13Other?g.type:g.shape78;
            if(shape78>=0)return new Vector3(Valley.CarWidth[shape78],.76f,Valley.CarLength[shape78]);
            return touring?new Vector3(1.93f,.74f,4.32f):new Vector3(1.98f,.74f,4.09f);
        }
        readonly double[] coop29Grace=new double[Net16Session.MaxPeers];
        readonly bool[] coop29DownLast=new bool[Net16Session.MaxPeers];
        void Coop29Protection(int seat,bool down){
            if(coop29DownLast[seat]&&!down)coop29Grace[seat]=Coop16Now+3;
            coop29DownLast[seat]=down;
        }
        bool Coop29Safe(int seat){
            if(!coop16On||!Coop29PlayerSeat(seat)||Coop16Now<coop29Grace[seat])return true;
            if(seat!=Coop16Me){
                var g=coop16Guests[seat];
                return !g.here||!g.heard||(g.flags&(F16Safe|F16Down|F16Indoors))!=0;
            }
            if(coop29Away)return coop29HomeSafe;
            if(Cine132Active||Switch30Protected)return true;
            return street13Outcome!=0||page!=0||typing||Shops15Host.Pad16MenuUp||window16||coop16Menu||cleanFrame||rooms19Room!=null||aboard14||Move10Limp||
                Heist29Fades()||missions13FadeLeft>0||Events16Host.Live!=null&&Events16Host.Live.Events16TakesPart;
        }

        // Using the same track for local samples and relayed positions keeps the
        // interpolation, teleport cut and clock domain identical to the drawing.
        const int Coop29Self=FolkCapacity+Street13OfficerCount;
        readonly Coop16Track[] coop29History=new Coop16Track[Coop29Self+1];
        double coop29NextSample;
        void Coop29Sample(){
            double now=Coop16Now;
            if(now<coop29NextSample||!coop16Client&&coop16.Count<=1)return;
            coop29NextSample=Math.Max(now,coop29NextSample+.05);
            int stamp=Coop16Stamp;
            if(Coop29OwnCrowd&&folkReady)for(int i=0;i<folks.Length;i++){
                var f=folks[i];var t=coop29History[i];
                if(!f.alive||Factions28Member(f)){t.Clear();continue;}
                t.Add(stamp,now,data.World(f.map,f.lift),f.heading,f.id&65535);
            }
            if(!Coop29Host)return;
            for(int i=0;i<Street13OfficerCount;i++){
                var o=street13Officers[i];var t=coop29History[FolkCapacity+i];
                if(o==null||!o.on){t.Clear();continue;}
                t.Add(stamp,now,data.World(o.map,town.WalkLift(o.map)),o.heading,i);
            }
            if(!coop16ServerOn)coop29History[Coop29Self].Add(stamp,now,
                Bike29Riding?Bike29Body.position:TriumphRiding&&triumphModel?triumphModel.position:walking?walker.position:car.position,
                Bike29Riding?Bike29Bearing:Feet13?bodyAngle:heading,0);
        }
        bool Coop29Where(int kind,int index,int seenStamp,out Vector3 at,out float yaw){
            at=default;yaw=0;
            if(!coop16On||seenStamp<0)return false;
            Coop16Track t=null;
            if(kind==1&&folkReady&&Coop29OwnCrowd){
                for(int i=0;i<folks.Length;i++){
                    var f=folks[i];
                    if(f.alive&&(f.id&65535)==index&&!Factions28Member(f)){t=coop29History[i];break;}
                }
            }else if(kind==2&&(uint)index<Street13OfficerCount&&street13Officers[index]?.on==true)t=coop29History[FolkCapacity+index];
            else if(kind==5&&Coop29PlayerSeat(index)){
                if(index==0&&!coop16Client&&!coop16ServerOn)t=coop29History[Coop29Self];
                else if(coop16Guests[index].heard)t=coop16Guests[index].track;
            }
            return t!=null&&t.Coop29At(index,seenStamp,Coop16Now,out at,out yaw);
        }

        partial void Coop29ShotsBegin(bool client);
        partial void Coop29LawBegin(bool client);
        partial void Coop29SeenBegin(bool client);
        partial void Coop29SceneBegin(bool client);
        partial void Coop29ShotsEnd(bool guest);
        partial void Coop29LawEnd(bool guest);
        partial void Coop29SeenEnd(bool guest);
        partial void Coop29SceneEnd(bool guest);
        partial void Coop29ShotsJoined(int seat);
        partial void Coop29LawJoined(int seat);
        partial void Coop29SeenJoined(int seat);
        partial void Coop29SceneJoined(int seat);
        partial void Coop29ShotsGone(int seat);
        partial void Coop29LawGone(int seat);
        partial void Coop29SeenGone(int seat);
        partial void Coop29SceneGone(int seat);
        partial void Coop29ShotsTick(float dt);
        partial void Coop29LawTick(float dt);
        partial void Coop29SeenTick(float dt);
        partial void Coop29SceneTick(float dt);
        // Time of the last reported swing, even when a distant keeper judges the contact.
        readonly float[] coop29SwungAt=new float[Net16Session.MaxPeers];
        void Coop29ResetSeat(int seat,bool joining){
            lord124Peers[seat]=0;
            fix128KeeperFire[seat]=default;
            fix128KeeperPunch[seat]=fix128KeeperShot[seat]=0;
            Fix128ContactReset(seat);
            coop29Records[seat]=coop16ServerOn&&seat==0?default:new Coop29Record{street13Alert=Police30.Dispatch,street13LastDriver=-1,heat21Near=-1,heat21Claim=-9,
                guns27FiredAt=-99,heat21On=heat21On};
            Coop29AssignKeeper(seat,255,0);coop29Cadence[seat]=default;
            coop29Grace[seat]=joining&&Coop29PlayerSeat(seat)?Coop16Now+3:0;coop29DownLast[seat]=false;
            coop16Heat[seat]=0;coop29SwungAt[seat]=-Heat21NoPunch;
            coop29SayAt[seat]=0;coop29SayNext[seat]=default;Coop29ForgetAnswers(seat);
        }
        void Coop29Begin(bool client){
            for(int i=0;i<coop29History.Length;i++)(coop29History[i]??=new Coop16Track()).Clear();
            coop29NextSample=Coop16Now;coop29Dropped=0;
            for(int i=0;i<coop29Records.Length;i++)Coop29ResetSeat(i,i==Coop16Me);
            if(!client&&!coop16ServerOn)coop29Records[0]=Coop29SaveRecord();
            Coop29ShotsBegin(client);Coop29LawBegin(client);Coop29SeenBegin(client);Coop29SceneBegin(client);
        }
        // A fuse can outlast a guest. Keep the fire and damage with the car.
        void Fix128ForgetCause(int seat){
            foreach(var r in wreck31Live)if(r.cause==seat)r.cause=-1;
        }
        void Coop29End(bool guest){
            if(!guest)for(int i=1;i<coop16Guests.Length;i++){
                Fix128ForgetCause(i);
                Wreck31ReleaseSeat(i);
            }
            Array.Clear(coop29GarageOwners,0,coop29GarageOwners.Length);
            Array.Clear(coop29Imports,0,coop29Imports.Length);
            Coop29ShotsEnd(guest);Coop29LawEnd(guest);Coop29SeenEnd(guest);Coop29SceneEnd(guest);
            Array.Clear(coop29Records,0,coop29Records.Length);
            Array.Clear(coop29Grace,0,coop29Grace.Length);
            Array.Clear(coop29DownLast,0,coop29DownLast.Length);
            Array.Clear(coop16Heat,0,coop16Heat.Length);
            foreach(var t in coop29History)t?.Clear();
            Coop29ClearAsks();
            Array.Fill(coop29Keepers,(byte)255);Array.Clear(coop29Serials,0,coop29Serials.Length);
            Array.Clear(coop29ExpectedShots,0,coop29ExpectedShots.Length);coop29WaitingCount=0;
            Array.Clear(coop29Cadence,0,coop29Cadence.Length);
            Array.Clear(coop29Scenes,0,coop29Scenes.Length);
            Array.Clear(coop29SayAt,0,coop29SayAt.Length);Array.Clear(coop29SayNext,0,coop29SayNext.Length);coop29Blows=default;
            coop29Scene.text=null;coop29HomeSafe=false;coop29Home=default;
            coop29Away=coop29Nested=coop29Quiet=coop29FriendDown=false;
            coop29Keeper=255;coop29Serial=0;
            Coop29FreeFoes(-1);
        }
        void Coop29Joined(int seat){
            lord124Sent=-1;
            if(coop16.Count<=2)foreach(var track in coop29History)track.Clear();
            Coop29ResetSeat(seat,true);
            Lord124Join(seat);
            Coop29ShotsJoined(seat);Coop29LawJoined(seat);Coop29SeenJoined(seat);Coop29SceneJoined(seat);
        }
        void Coop29FreeFoes(int seat){
            for(int i=0;i<street13People.Length;i++){
                var p=street13People[i];
                if(p.mode==0||p.foe<=0||seat>=0&&p.foe!=seat)continue;
                if(Street13Alive(p,out var f))f.pinned=false;
                street13People[i]=default;
            }
        }
        void Coop29Gone(int seat){
            if(Coop29Host)Fix128ForgetCause(seat);
            Coop29Reap(seat,coop16.Peers[seat],true);
            Coop29ShotsGone(seat);Coop29LawGone(seat);Coop29SeenGone(seat);Coop29SceneGone(seat);
            if(Coop29Host)Wreck31Reuse(Wreck31Rally(seat));
            Coop29FreeFoes(seat);Coop29ResetSeat(seat,false);
        }
        void Coop29Tick(float dt){
            if(!coop16On)return;
            if(!coop16ServerOn)Coop29Protection(Coop16Me,Move10Limp||street13Outcome!=0);
            if(coop29WaitingCount>0)Coop29FlushFired();
            fireX46=fireY46=Vector4.positiveInfinity;
            if(Coop29Host)for(int i=1;i<coop16Guests.Length;i++)if(coop16Guests[i].here){
                Coop29Reap(i,coop16.Peers[i],false);
                Coop29FlushTell(i);
                var guest=coop16Guests[i];
                if(guest.server130Outcome>0)Server130Down(i,guest,Coop16Now);
                if(guest.here&&guest.heard&&(guest.flags&F16Indoors)==0){
                    fireX46[i-1]=guest.map.x;
                    fireY46[i-1]=guest.map.y;
                }
            }
            Coop29Sample();
            Coop29ShotsTick(dt);Coop29LawTick(dt);Coop29SeenTick(dt);Coop29SceneTick(dt);
        }

        // One package implements each declaration. A receiver may inspect a
        // reusable packet during the call only. Copy any state it needs later.
        partial void Coop29HearBlow(int from,in Coop29Blow blow);
        partial void Coop29HearShot(int from,in Coop29Shot shot);
        partial void Coop29HearFired(int from,in Coop29Fired fired);
        partial void Coop29Felt(in Coop29Hurt h);
        partial void Coop29HearKeeper(int from,in Coop29Folk folk);
        partial void Coop29HearHeat(in Coop29Heat heat);
        partial void Coop29HearCrime(int from,in Coop29Crime crime);
        partial void Coop29HearSay(int from,in Coop29Say say);
        partial void Coop29HearThrow(int from,in Coop29Throw thrown);
        partial void Coop29HearThing(in Coop29Thing thing);
        partial void Coop29HearLook(int from,in Coop29Look look);
        partial void Coop29HearBump(int from,in Coop29Bump bump);
        partial void Coop29HearPose(int seat,in Coop29Pose pose);
        partial void Coop29SendPose(ref Coop29Pose p);
        partial void Coop29Dress(Coop16Guest g,CastRig rig,float dt);
        partial void Coop29HearScene(int from,in Coop29Scene scene);
        partial void Coop29HearRunning(in Coop29Race race);
        Coop29Shot coop29Shot=new Coop29Shot{rays=new Coop29Ray[8]};
        Coop29Thing coop29Thing=new Coop29Thing{items=new Coop29Item[58]};
        Coop29Scene coop29Scene=new Coop29Scene{pictures=new Coop29Picture[24],points=new Coop29Mark[4],field=new Coop29FieldCar[6]};

        bool Coop29IsKeeper(int from)=>from>0&&Coop29Seat(from)&&coop16Guests[from].here&&coop16Guests[from].heard&&Coop29Keeper(from)==from;
        void Coop29SceneLeft(int seat){
            double now=Coop16Now;
            for(int i=1;i<coop29Scenes.Length;i++)coop29Scenes[i].Leave(seat,now);
        }
        bool Coop29AcceptShot(int from,in Coop29Shot s){
            if(s.seat!=from||!Coop29PlayerSeat(from))return false;
            for(int i=0;i<s.n;i++)if((s.rays[i].what&7)==5&&!Coop29PlayerSeat(s.rays[i].index))return false;
            return true;
        }
        // The spare ray bit keeps a yard index separate from crowd IDs.
        const int Fix126Gang=16;
        bool Fix128HostTarget(in Coop29Shot s){
            for(int i=0;i<s.n;i++)if((s.rays[i].what&~8) is 2 or 3 or 4 or 5 or 6 or 7 or Fix126Gang)return true;
            return false;
        }
        bool Coop29RelayFired(int from,in Coop29Fired f){
            if(f.shooter==2)return Coop29KeeperFlash(from,f);
            if(!Coop29IsKeeper(from)||f.shooter!=0||!Coop29Speaks(from,f.index)||
                !Coop29PlayerSeat(f.index)||f.what==5&&!Coop29Speaks(from,f.hit))return false;
            ref var pending=ref coop29ExpectedShots[f.index*256+f.seq];
            if(pending.queued||!pending.Matches(f,from,Coop29Keeper(f.index),coop29Serials[f.index],Coop16Now))return false;
            // Net16 has already acknowledged the verdict. A busy news channel
            // must delay it here, since the keeper will not send it again.
            if(coop29WaitingCount>0||!Coop16MayPassOn(from,Coop29Channel.News,true)){
                pending.queued=true;coop29WaitingFired[coop29WaitingCount++]=f;
            }else Coop29PassFired(from,f);
            return true;
        }
        // At most one queued verdict per expected seat/sequence.
        readonly Coop29Fired[] coop29WaitingFired=new Coop29Fired[Net16Session.MaxPeers*256];
        int coop29WaitingCount;
        void Coop29FlushFired(){
            for(int i=0;i<coop29WaitingCount;){
                var f=coop29WaitingFired[i];int from=Coop29Keeper(f.index);
                if(!Coop16MayPassOn(from,Coop29Channel.News,true)){i++;continue;}
                // Remove before Send, which can disconnect a peer and clear its queue.
                coop29WaitingCount--;
                Array.Copy(coop29WaitingFired,i+1,coop29WaitingFired,i,coop29WaitingCount-i);
                Coop29PassFired(from,f);
            }
        }
        void Coop29PassFired(int from,in Coop29Fired f){
            coop29ExpectedShots[f.index*256+f.seq]=default;
            var at=new Vector2(f.x,-f.z);
            var w=Coop16Begin16(C29Fired);f.Write(w);
            for(int i=1;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(g.here&&g.heard&&(i==f.index||(g.map-at).sqrMagnitude<=250*250))
                    coop16.Send(i,w.Data,w.Length,true);
            }
            if(!coop16ServerOn&&(Coop29Home-at).sqrMagnitude<=250*250)Coop29HearFired(from,f);
        }
        bool Coop29Speaks(int from,int seat)=>coop16Client||seat==from||
            Coop29IsKeeper(from)&&Coop29PlayerSeat(seat)&&coop16Guests[seat].here&&Coop29Keeper(seat)==from;
        bool Coop29KeeperAnswer(int from,in Coop29Request ask)=>Coop29CrowdAsk(ask.sub)&&
            Coop29IsKeeper(from)&&Coop29Speaks(from,ask.seat)&&ask.serial==coop29Serials[ask.seat];
        readonly double[] coop29SayAt=new double[Net16Session.MaxPeers];
        Coop29Rate coop29Blows;
        // Like the local toast, keep the latest line. Deliver at most two per second.
        readonly Coop29Say[] coop29SayNext=new Coop29Say[Net16Session.MaxPeers];
        void Coop29Tell(int seat,string text,float seconds){
            coop29SayNext[seat]=new Coop29Say{tenths=Mathf.Clamp(Mathf.RoundToInt(seconds*10),0,255),text=text};
            Coop29FlushTell(seat);
        }
        void Coop29FlushTell(int seat){
            if(coop29SayNext[seat].text==null||Coop16Now<coop29SayAt[seat])return;
            coop29SayAt[seat]=Coop16Now+.5;
            var w=Coop16Begin16(C29Say);
            coop29SayNext[seat].Write(w);coop29SayNext[seat]=default;
            coop16.Send(seat,w.Data,w.Length,true);
        }
        void Coop29SendOutcome(int what){
            var w=Coop16Begin16(C16Outcome);new Coop29Outcome{what=what}.Write(w);Coop16Send(w);
        }
        internal bool Respray124Request(int garage){
            if(coop29Pending[Coop29Escape].open)return false;
            return Coop29Ask(Coop29Escape,1,garage,player,GarageSlot78,Respray124Reply);
        }
        void Respray124Reply(bool ok,int result){
            Tell(ok?Respray124Text(result)??"New paint":"New paint. The police kept the description.",3);
        }
        bool Respray124Guest(in Coop29Request q,out int result){
            result=0;
            var peer=Coop29Guest;
            if(!Coop29Host||peer==null||Coop16Now-peer.last>2||peer.loan>=0||
                (peer.flags&(F16Down|F16Riding|F16Other|F16Triumph))!=0||peer.pose.pose==Lake27BoatPose||
                (uint)q.index>=Shops15Places.All.Length)return false;
            int slot=Fix127GuestSlot(peer);
            var garage=Shops15Places.All[q.index];
            if(slot!=q.value||garage.kind!=Shops15Places.Garage)return false;
            if(walking){
                if((peer.flags&F16Parked)==0||(player-garage.door).sqrMagnitude>4*4)return false;
            }else if(Mathf.Abs(speed)>Shops15WalkPace||(player-garage.park).sqrMagnitude>9*9)return false;
            result=Respray124Apply();
            return true;
        }
        void Coop29SendBlow(int target,int index,int how,float yaw,float speed,int seen){
            if(!coop16On||coop16ServerOn||!coop29Blows.Take(Coop16Now))return;
            var w=Coop16Begin16(C16Punch);
            new Coop29Blow{seat=Coop16Me,serial=coop29Serial,target=target,index=index,how=how,
                yaw=Coop16Wrap(yaw),speed=Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(speed)*5),0,255),seen=seen}.Write(w);
            Coop16Send(w);
        }
        bool Coop29ReportFolk(Folk f,int how,Vector2 dir,float speed){
            if(!coop16Client||Coop29OwnCrowd||Factions28Member(f))return false;
            int i=Array.IndexOf(folks,f);
            if(i<0||!coop16Folk[i].on||coop16Folk[i].id!=(f.id&65535))return false;
            if(how!=4)street13Counted[i]=f.id;
            Coop29SendBlow(1,f.id&65535,how,Heading(dir),speed,(int)Math.Round(coop16FolkTracks[i].Shown*1000));
            return true;
        }
        readonly double[] fix128KeeperPunch=new double[Net16Session.MaxPeers];
        readonly double[] fix128KeeperShot=new double[Net16Session.MaxPeers];
        bool Fix128KeeperHurt(int from,in Coop29Hurt h){
            if(!Coop29Exposed(h.seat))return false;
            var g=coop16Guests[h.seat];
            double now=Coop16Now;
            if(now<coop29OutUntil[h.seat]||now-g.last>.5||(g.flags&F16Walking)==0||g.pose.pose==Lake27BoatPose)return false;
            if(h.how==0){
                if(h.amount!=Street13FighterPunch||now<fix128KeeperPunch[h.seat])return false;
                fix128KeeperPunch[h.seat]=now+1.1;
                return true;
            }
            // The keeper's one armed pedestrian sends the flash immediately before a hit.
            var (flash,next)=fix128KeeperFire[from];
            if(h.how!=5||h.amount!=Guns27ArmedHarm/Street13Tough||now<fix128KeeperShot[from]||
                flash.shooter!=2||flash.seq!=coop29Serials[h.seat]||next!=coop16.ReliableId||now>coop29NpcFlashAt[from])return false;
            var muzzle=new Vector2(flash.x,-flash.z);
            var end=muzzle+Direction(flash.yaw)*(flash.distance*.01f*(float)Math.Cos(flash.pitch));
            if((end-g.map).sqrMagnitude>9||(muzzle-g.map).sqrMagnitude>(Guns27ArmedFar+3)*(Guns27ArmedFar+3))return false;
            fix128KeeperFire[from]=default;
            fix128KeeperShot[from]=now+Guns27ShotGap;
            return true;
        }
        // Only the host orders an arrest. A knockout can arrive before its down pose.
        void Server130Outcome(int seat,int what){
            var g=coop16Guests[seat];
            if(!g.here||!g.heard)return;
            double now=Coop16Now;
            if(what==0){
                if(now<coop29OutUntil[seat]&&g.server130Outcome<0){
                    g.server130Outcome=0;Coop29ClearGuest(seat);
                }
                return;
            }
            if(what==2||now<coop29OutUntil[seat]||now<g.server130DownUntil)return;
            g.server130Outcome=what;
            g.server130DownUntil=now+2;
            Server130Down(seat,g,now);
        }
        void Server130Down(int seat,Coop16Guest g,double now){
            if(now>=g.server130DownUntil){g.server130Outcome=0;return;}
            if(g.server130Outcome<=0||now-g.last>1||(g.flags&F16Down)==0)return;
            if(talk132Board!=null&&talk132Board.Leave(seat))Talk132Publish();
            if(g.server130Outcome==1)Coop16Taken(seat);
            else coop29OutUntil[seat]=now+Street13OutcomeTime;
            g.server130Outcome=-1;
        }

        void Coop29Hear(int kind,int from,Net16Reader r){
            switch(kind){
                case C16Punch:
                    Coop29Blow blow=default;
                    if(!blow.Read(r))return;
                    if((!coop16Client&&blow.seat!=from)||(blow.target==5&&!Coop29PlayerSeat(blow.index)))break;
                    if(!coop16Client&&blow.serial!=coop29Serials[from])return;
                    if(coop16Client&&(!Coop29OwnCrowd||!Coop29InGroup(blow.seat)||blow.serial!=coop29Serial))return;
                    if(!coop16Client&&blow.how!=4)coop29SwungAt[blow.seat]=Valley.Time;
#if AMHERST_TESTS
                    var watched=action30Watching33&&blow.target==1?Coop29Victim(blow.index):-1;
                    float hurt=watched>=0?folks[watched].guns27Hurt:0;
                    double next=fight30Next[blow.seat];
#endif
                    Coop29HearBlow(from,blow);
#if AMHERST_TESTS
                    if(action30Watching33&&blow.target==1)Action30Blow33(blow,watched,hurt,next);
#endif
                    return;
                case C16Crime:
                    Coop29Crime crime=default;
                    if(!crime.Read(r,from))return;
                    if(!coop16Client&&!Coop29Speaks(from,crime.seat))return;
                    Coop29HearCrime(from,crime);return;
                case C16Outcome:
                    Coop29Outcome outcome=default;
                    if(!outcome.Read(r))return;
                    if(coop16Client)break;
                    Server130Outcome(from,outcome.what);
                    return;
                case C16Hurt:
                    Coop29Hurt h=default;
                    if(!h.Read(r))return;
                    if(!coop16Client){
                        if(coop16.ReliableId<0||h.by!=255||h.bits!=0||h.seat==from||!Coop29IsKeeper(from)||!Coop29Speaks(from,h.seat))break;
                        if(!Fix128KeeperHurt(from,h)||!Coop16MayPassOn(from,Coop29Channel.News))return;
                        var w=Coop16Begin16(C16Hurt);h.Write(w);coop16.Send(h.seat,w.Data,w.Length,true);
                        return;
                    }else if(h.seat!=255&&h.seat!=Coop16Me)break;
                    if(street13Outcome!=0||Cine132Active||Switch30Protected)return;
                    float before=street13Health;
                    Street13Hurt(h.amount,BlowCause76(h.how));
                    if(before>0&&street13Health<=0)coop29FriendDown=h.by!=255;
                    Coop29Felt(h);return;
                case C16Arrest:
                    Coop29Arrest arrest=default;
                    if(!arrest.Read(r))return;
                    if(!coop16Client)break;
                    if(street13Outcome!=0)return;
                    // The host decided before our local scene started.
                    Cine132Stop();
                    heat21Gave=(arrest.bits&1)!=0;heat21HadBat=street13Bat;
                    Street13Begin(2);
                    if(street13Outcome!=2)heat21Gave=heat21HadBat=false;
                    return;
                case C29Shot:
                    if(!coop29Shot.Read(r))return;
                    if(!coop16Client){
                        if(!Coop29AcceptShot(from,coop29Shot))break;
                        int keeper=Coop29Keeper(from);
                        bool remote=Coop29IsKeeper(keeper);
                        ref var expected=ref coop29ExpectedShots[from*256+coop29Shot.seq];
                        bool current=coop29Shot.serial==coop29Serials[from];
                        if(remote&&expected.queued||!current&&!Fix128HostTarget(coop29Shot))return;
                        double now=Coop16Now;
                        if(!coop29Cadence[from].Take(coop29Shot,now))return;
                        if(remote&&current)expected.Remember(coop29Shot,keeper,now);
                    }
                    Coop29HearShot(from,coop29Shot);return;
                case C29Fired:
                    Coop29Fired fired=default;
                    if(!fired.Read(r))return;
                    if(coop16Client)Coop29HearFired(from,fired);
                    else if(!Coop29RelayFired(from,fired))break;
                    return;
                case C29Ask:
                    Coop29Request ask=default;
                    if(!ask.Read(r))return;
                    if(ask.answer){
                        if(coop16Client){
                            if(ask.seat!=Coop16Me)break;
                            // Scene grants encode grid and leader only for circuit entrants.
                            if(ask.yes&&ask.sub==Coop29StartScene&&
                                (coop29Pending[ask.sub].request.kind==Coop29Circuit)!=(ask.value>255))break;
                            Coop29Complete(ask);
                        }else{
                            if(!Coop29KeeperAnswer(from,ask))return;
                            Coop29KeeperReply(ask);
                        }
                    }else{
                        if(!coop16Client&&ask.seat!=from)break;
                        if(!Coop29RouteAsk(ask))Coop29Decide(ask);
                    }
                    return;
                case C29Say:
                    Coop29Say say=default;
                    if(!say.Read(r))return;
                    if(say.speaker==3){HearTraveler76(say,from);return;}
                    if(!coop16Client&&!Coop29IsKeeper(from))return;
                    if(coop16Client&&PoliceHear76(say))return;
                    if(say.speaker==0&&coop16Client)Tell(say.text,say.tenths*.1f);
                    else Coop29HearSay(from,say);
                    return;
                case C29Scene:
                    if(!coop29Scene.Read(r))return;
                    if(!Coop29PlayerSeat(coop29Scene.leader))break;
                    if(!coop16Client&&(coop29Scene.part==3?coop29Scene.seat:coop29Scene.leader)!=from)break;
                    // Don't let a leader end or advance the clock of a number it never leased.
                    if(!coop16Client&&coop29Leases[coop29Scene.leader].number!=coop29Scene.number)return;
                    if(coop29Scene.part==4&&(coop29Scene.reward>0)!=coop16Client)break;
                    if(!coop29Scenes[coop29Scene.number].Accept(coop29Scene,Coop16Now))return;
                    if(coop16Client||Coop16MayPassOn(from,coop29Scene.part==1||coop29Scene.part==6?Coop29Channel.Scene:Coop29Channel.News))
                        Coop29HearScene(from,coop29Scene);
                    return;
                case C29Throw:
                    Coop29Throw thrown=default;
                    if(!thrown.Read(r))return;
                    if(!coop16Client&&thrown.seat!=from)break;
                    if(coop16Client||Coop16MayPassOn(from,Coop29Channel.News))Coop29HearThrow(from,thrown);
                    return;
                case C29Thing:
                    if(!coop16Client)break;
                    if(coop29Thing.Read(r))Coop29HearThing(coop29Thing);
                    return;
                case C29Look:
                    Coop29Look look=default;
                    if(!look.Read(r))return;
                    if(!coop16Client&&look.seat!=from)break;
                    if(coop16Client||Coop16MayPassOn(from,Coop29Channel.News)){
                        coop29Description[look.seat]=look.hair|look.coat<<6|look.trousers<<12|look.band<<18|look.pin<<24;
                        Coop29HearLook(from,look);
                    }
                    return;
                case C29Bump:
                    Coop29Bump bump=default;
                    if(coop16Client)break;
                    if(bump.Read(r))Coop29HearBump(from,bump);
                    return;
            }
            r.Ok=false;
        }
    }
}
