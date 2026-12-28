using System;
using System.Collections.Generic;
using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

// The shared world. The host simulates it and tells each guest what is near them; the guest
// does not simulate traffic, people or police, but shows them about 100 ms behind with the
// game's own drawing code. The host keeps streets alive round every player.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Coop16CarReach=350,Coop16FolkReach=110,Coop16Shared=150;
        const int Coop16CarsMost=52,Coop16FolkMost=44;

        struct Coop16Car { public int uid,type,color,road,flags,duty;public Vector3 at;public float yaw,speed;public Quaternion turn; }
        readonly Coop16Car[] coop16Cars=new Coop16Car[Coop16CarsMost];
        int coop16CarCount,coop16CarStamp;bool coop16CarsHeard;
        readonly Dictionary<int,Coop16Track> coop16CarTracks=new Dictionary<int,Coop16Track>(128);
        readonly Stack<Coop16Track> coop16Spare=new Stack<Coop16Track>(128);
        readonly List<int> coop16Gone=new List<int>(64);
        readonly bool[] coop16Used=new bool[PoolCars];

        struct Coop16Person { public bool on,dead,held,drawn;public int id,rig,look,state,act,flags,wear,coat,trim;public float heading,pace,phase,scale,wide,lift;public Vector2 map; }
        readonly Coop16Person[] coop16Folk=new Coop16Person[FolkCapacity];
        readonly Coop16Track[] coop16FolkTracks=new Coop16Track[FolkCapacity];
        readonly int[] coop16Reported=new int[FolkCapacity];
        bool coop16FolkHeard,coop16FolkLocal=true;double coop16FolkLast;

        int coop16PoliceFor=-1,coop16FarCars,coop16FarWant,coop16FarFolk,coop16Turn;
        bool coop16Chasing;         // host: the police are out after a guest
        int coop16ClockStamp,coop16CarsNewest,coop16FolkStamp,coop16PoliceStamp;     // guest: the newest heard of each
        readonly float[] coop16Heat=new float[Net16Session.MaxPeers];

        void Coop16WorldBegin(){
            if(coop16Client&&bus30Seat!=null)Bus30Leave(false);
            coop16CarCount=0;coop16CarsHeard=coop16FolkHeard=false;coop16FolkLocal=true;coop16PoliceFor=-1;
            coop16FarCars=coop16FarWant=coop16FarFolk=0;
            Array.Clear(coop16Folk,0,coop16Folk.Length);Array.Clear(coop16Heat,0,coop16Heat.Length);
            for(int i=0;i<FolkCapacity;i++){if(coop16FolkTracks[i]==null)coop16FolkTracks[i]=new Coop16Track();coop16FolkTracks[i].Clear();coop16Reported[i]=-1;}
            coop16Asked=-1;
            coop28Hour=Valley.Hour;coop28Weather=weather;coop28Day=clearDay;coop28Rain=rain;
            coop16ClockStamp=coop16CarsNewest=coop16FolkStamp=coop16PoliceStamp=-1;
        }
        // What was overtaken on the way is old news, and would make things flicker.
        static bool Coop16Overtaken(ref int newest,int stamp){
            if(newest>=0&&!Coop16Newer(stamp,newest))return true;
            newest=stamp;return false;
        }
        // A guest's mirrored streets are thrown away and filled again by the game itself.
        void Coop16WorldEnd(bool guest){
            if(guest&&bus30Seat!=null)Bus30Leave(false);
            Coop16ChaseOver();
            coop16Chasing=false;
            coop16PoliceFor=-1;coop16FarCars=coop16FarWant=coop16FarFolk=0;
            foreach(var t in coop16CarTracks.Values){t.Clear();coop16Spare.Push(t);}
            coop16CarTracks.Clear();
            if(!guest)return;
            // The sky and the hour were the host's: our own come back, and are what gets saved.
            Valley.RequestHour(coop28Hour,true);weather=coop28Weather;clearDay=coop28Day;rain=coop28Rain;LightingPreset();
            Coop28HoldDays();
            foreach(var o in street13Officers)if(o!=null&&o.on&&o.guns27Dead)Guns27Bury(o);
            StreetSetStars(0);
            if(heat21On&&!Valley.Testing)Heat21Load();
            if(folkReady){FolkClear();folkPrefill=2;}
            if(trafficLive){traffic.Clear();TrafficReset();}
        }

        // Coming into another world's clock, or back out of it, is not a night gone by: no rent, takings,
        // dividends or new daily limit for it. Held a moment, until the new hour has arrived.
        float coop28Hour,coop28Rain,coop28HoldUntil;int coop28Weather;bool coop28Day;
        internal bool Coop28Guest=>coop16Client;
        void Coop28HoldDays(){coop28HoldUntil=Time.unscaledTime+2;}
        void Coop28Days(){
            if(Time.unscaledTime>coop28HoldUntil)return;
            Homes16Host.Coop28ForgetHour();Shops15Host.Coop28ForgetHour();Side15Host.Coop28ForgetHour();Market15Host.Coop28ForgetHour();
        }
        // ------------------------------------------------------------ where the players are
        // Use the same real seats even in shoes or between server centre changes.
        float Coop16Nearest2(Vector2 p)=>(p-Coop29Nearest(p)).sqrMagnitude;
        bool Coop16Away(int id,out Vector2 map){
            var g=coop16Guests[id];map=g.map;
            return g.here&&g.heard&&id!=Coop16Me&&(g.map-player).sqrMagnitude>220*220;
        }


        // ------------------------------------------------------------ sending, host
        void Coop16SendWorld(){
            for(int id=1;id<Net16Session.MaxPeers;id++){
                var g=coop16Guests[id];
                if(!coop16.Peers[id].Live||!g.here)continue;
                var map=g.heard?g.map:player;
                if(coop16Tick%4==0)Coop16SendClock(id);
                Coop16SendCars(id,map);
                if(coop16Tick%2==0)Coop16SendFolk(id,map);
                if(coop16Tick%2==1)Coop16SendPolice(id,map);
            }
        }
        void Coop16SendClock(int id){
            var w=Coop16Begin16(C16Clock);
            w.I32(Coop16Stamp);
            w.F32(Valley.Hour);w.Byte(weather);w.Bool(clearDay);w.F32(rain);w.F32(town.RoadTime);
            season22?.WriteFilm(w);
            if(RoutineOn22)SendClock22(w);
            coop16.Send(id,w.Data,w.Length,false);
        }
        static float Coop16Wrap(float a)=>Mathf.Repeat(a+Mathf.PI,Mathf.PI*2)-Mathf.PI;
        Coop29Folk coop29Folk=new Coop29Folk{people=new Coop29Person[Coop16FolkMost]};
        Coop29Police coop29Police=new Coop29Police{cars=new Coop29Unit[Street13CopCount],officers=new Coop29Unit[Street13OfficerCount]};
        void Coop16SendFolk(int id,Vector2 map){
            if(!folkReady)return;
            int keeper=coop16Client?Coop16Me:Coop29Keeper(id);
            bool local=!coop16Client&&keeper==id;
            if(!coop16Client&&!local&&keeper!=255)return; // the keeper sends the snapshot
            int group=coop16Client?coop29Group:coop29Groups[id];
            ref var m=ref coop29Folk;
            m.stamp=Coop16Stamp;m.local=local;m.n=0;m.keeper=keeper;m.serial=coop16Client?coop29Serial:coop29Serials[id];m.group=group;
            for(int ring=0;ring<2&&!local;ring++)for(int i=0;i<folks.Length&&m.n<Coop29FolkLimit;i++){
                var f=folks[i];
                if(!f.alive||Factions28Member(f))continue;
                float d=(f.map-map).sqrMagnitude;
                if(coop16Client)for(int j=1;j<coop16Guests.Length;j++)
                    if(j!=Coop16Me&&Coop29InGroup(j)&&Coop29Present(j))d=Mathf.Min(d,(f.map-coop16Guests[j].map).sqrMagnitude);
                if(ring==0?d>=45*45:d<45*45||d>Coop16FolkReach*Coop16FolkReach)continue;
                m.people[m.n++]=new Coop29Person{
                    slot=i,id=f.id&65535,rig=f.rig,look=f.look,state=(int)f.state|(Rage27Pursuer(f.id)?Rage27Remote:0)|(Guns27Dead(f)?8:0)|
                        (guns27Shooter.slot==i&&guns27Shooter.id==f.id&&guns27Shooter.state>=2?16:0)|(Coop29Held(i)?32:0),
                    act=(int)f.act,flags=(f.jogger?1:0)|(f.rag!=null||f.coop29Down>0?2:0)|Rage27Pose(f.id,Life21Bits(f)),
                    x=f.map.x,y=f.map.y,yaw=Coop16Wrap(f.heading),pace=(int)(Mathf.Clamp01(f.pace)*255),
                    phase=(int)(Mathf.Repeat(f.phase,1)*255),scale=Mathf.Clamp(Mathf.RoundToInt(f.scale*100),0,255),
                    wide=Mathf.Clamp(Mathf.RoundToInt(f.wide*100),0,255),lift=f.lift,wear=f.wear,coat=f.coat,trim=f.trim
                };
            }
            var w=Coop16Begin16(C16Folk);m.Write(w);coop16.Send(id,w.Data,w.Length,false);
        }
        void Coop16SendPolice(int id,Vector2 map){
            if(!street13On)return;
            ref var m=ref coop29Police;
            int seat=Coop29Driver(id);
            var record=seat==0?Coop29SaveRecord():coop29Records[seat];
            m.stamp=Coop16Stamp;m.stars=Coop29Stars(seat);m.mask=m.men=0;m.heat=Coop29HeatOf(record);
            for(int i=0;i<Street13CopCount;i++){
                var c=street13Cops[i];
                if(c==null||!c.on||(c.map-map).sqrMagnitude>=300*300)continue;
                if(c.who==seat)m.heat.own|=1<<i;
                m.mask|=1<<i;m.cars[i]=new Coop29Unit{x=c.map.x,y=c.map.y,yaw=Coop16Wrap(Heading(c.forward))};
            }
            for(int i=0;i<Street13OfficerCount;i++){
                var o=street13Officers[i];
                if(o==null||!o.on||(o.map-map).sqrMagnitude>=150*150)continue;
                m.men|=1<<i;
                m.officers[i]=new Coop29Unit{x=o.map.x,y=o.map.y,yaw=Coop16Wrap(o.heading),
                    cop=o.cop|(o.rag!=null||o.coop29Down>0?16:0)|(o.guns27Dead?32:0)|(o.guns27Drawn?8:0)};
            }
            var w=Coop16Begin16(C16Police);m.Write(w);coop16.Send(id,w.Data,w.Length,false);
        }

        // ------------------------------------------------------------ hearing, guest
        void Coop16HearStart(Net16Reader r){
            float x=r.F32(-Coop16Edge,Coop16Edge),y=r.F32(-Coop16Edge,Coop16Edge),bearing=r.F32(-100,100);
            float hour=r.F32(0,24);int sky=r.Byte();float wet=r.F32(0,2);
            if(!r.Ok||sky>3)return;
            Valley.RequestHour(hour,true);weather=sky;rain=wet;LightingPreset();
            Coop28HoldDays();
            Tell("The clock and the sky are the host's: sleeping does not pass time for you.",9);
            if(!walking){speed=0;cruise=false;}
            var side=Direction(bearing+Mathf.PI*.5f)*(3f*Coop16Me);
            var at=new Vector2(x,y)+side;
            if(town.Blocked(at,.3f))at=new Vector2(x,y)-Direction(bearing)*(6f*Coop16Me);
            Coop16Place(at,bearing);
            Coop16Say("Joined the game");
        }
        // Beside somebody, in the own car.
        void Coop16Place(Vector2 at,float bearing){
            Coop16GetOut(false);
            Teleport(at,bearing);
        }
        void Coop16HearClock(Net16Reader r){
            if(Coop16Overtaken(ref coop16ClockStamp,r.I32()))return;
            float hour=r.F32(0,24);int sky=r.Byte();bool day=r.Bool();float wet=r.F32(0,2),road=r.F32(0,1e7f);
            if(!r.Ok||sky>3){r.Ok=false;return;}
            if(Mathf.Abs(Mathf.DeltaAngle(hour*15,Valley.Hour*15))>.5f)Valley.RequestHour(hour,true);
            if(sky!=weather||day!=clearDay){weather=sky;clearDay=day;rain=wet;LightingPreset();}
            rain=wet;
            if(Mathf.Abs(road-town.RoadTime)>.25f)town.TickRoads(road-town.RoadTime);
            // Film is tagged 22, whereas a routine-only tail starts with day 0..6.
            if(season22!=null)season22.ReadFilm(r);
            else if(r.Left>=3&&r.Data[r.At]==22)r.At+=3;
            if(RoutineOn22)HearClock22(r);
        }

        void Coop16HearFolk(int from,Net16Reader r){
            ref var m=ref coop29Folk;
            if(!m.Read(r))return;
            if(!coop16Client){
                if(!Coop29IsKeeper(from))return;
                if(Coop16MayPassOn(from,Coop29Channel.Crowd))Coop29HearKeeper(from,m);
                return;
            }
            if(!Coop29AcceptCrowd(m)||Coop16Overtaken(ref coop16FolkStamp,m.stamp))return;
            int pursuer=-1;
            double now=Coop16Now;
            for(int i=0;i<FolkCapacity;i++)coop16Folk[i].on=false;
            for(int k=0;k<m.n;k++){
                var q=m.people[k];
                if((q.state&Rage27Remote)!=0)pursuer=q.id;
                var p=new Coop16Person{on=true,id=q.id,rig=q.rig,look=q.look,state=q.state&7,act=q.act,flags=q.flags,dead=(q.state&8)!=0,held=(q.state&32)!=0,drawn=(q.state&16)!=0,
                    map=new Vector2(q.x,q.y),heading=q.yaw,pace=q.pace/255f,phase=q.phase/255f,scale=q.scale*.01f,
                    wide=q.wide*.01f,lift=q.lift,wear=q.wear,coat=q.coat,trim=q.trim};
                coop16Folk[q.slot]=p;
                coop16FolkTracks[q.slot].Add(m.stamp,now,new Vector3(p.map.x,p.lift,p.map.y),p.heading,p.id);
            }
            rage27Mirror=pursuer;coop16FolkHeard=true;coop16FolkLocal=m.local;coop16FolkLast=now;
        }
        // In place of the guest's own crowd. False: run the ordinary one.
        bool Coop16MirrorFolk(float dt){
            if(Coop29OwnCrowd)return false;
            double now=Coop16Now;
            FolkCells(FolkEye,false);
            folkCentre=FolkEye;folkPrefill=0;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];var s=coop16Folk[i];
                if(f.alive&&f.faction28!=0&&Factions28Keeps(i,s.on))continue;
                if(f.alive&&(!s.on||f.id!=s.id||f.rig!=s.rig||f.look!=s.look)){FolkRemove(i);coop16Reported[i]=-1;}
                if(!s.on)continue;
                if(!f.alive){
                    f.alive=true;folkAlive++;f.Rag10Fresh();f.id=s.id;f.speed=1.35f;f.clock=f.think=0;f.hidden=0;f.rig=s.rig;f.look=s.look;f.near=-1;f.partner=-1;
                    f.lead=-1;f.leadId=0;f.group=0;f.beside=0;f.vel=default;coop16Reported[i]=-1;
                }
                folkSerial=Mathf.Max(folkSerial,f.id);
                f.look2+=dt;
                f.jogger=(s.flags&1)!=0;f.speed=f.jogger?2.8f:1.35f;f.scale=s.scale;f.wide=s.wide;f.wear=s.wear;f.coat=s.coat;f.trim=s.trim;
                Life21Hear(f,s.flags,dt,i);
                if(s.dead&&!Guns27Dead(f)){
                    f.guns27DeadId=f.id;f.guns27DiedAt=Valley.Time;
                    if(f.rag!=null&&f.rag.rising){Rag10End(f.rag);f.rag=null;}
                    if(f.rag==null)coop16Reported[i]=-1;
                }
                if(f.rag!=null){
                    var hips=f.rag.doll.now[0];f.map=new Vector2(hips.x,-hips.z);f.pace=0;
                    continue;
                }
                f.state=(FolkState)s.state;f.act=(Doing)s.act;
                if(coop16FolkTracks[i].Sample(now,out var p,out float yaw)){
                    var map=new Vector2(p.x,p.z);
                    f.vel=dt>0?(map-f.map)/dt:default;
                    if(f.vel.sqrMagnitude>36)f.vel=default;
                    f.map=map;f.from=f.goal=map;f.lift=p.y;f.heading=f.want=yaw;
                }
                f.pace=now-coop16FolkLast>.3?0:s.pace;
                f.phase=Mathf.Abs(Mathf.DeltaAngle(f.phase*360,s.phase*360))>60?s.phase:Mathf.Repeat(f.phase+f.vel.magnitude*dt/(f.jogger?2.36f:1.5f),1);
                if((s.flags&2)==0&&!s.dead)coop16Reported[i]=-1;
                else if(coop16Reported[i]!=f.id){
                    if(Rag10Hit(i,Vector3.up,1.5f))coop16Reported[i]=f.id;
                }
            }
            Rag10Tick(dt);
            FolkPublish();
            return true;
        }
        void Coop16HearPolice(Net16Reader r){
            ref var m=ref coop29Police;
            if(!m.Read(r)||Coop16Overtaken(ref coop16PoliceStamp,m.stamp)||!street13On)return;
            if(street13Outcome==0){
                street13Stars=m.stars;street13Heat=m.stars;
                Coop29HearHeat(m.heat);
            }
            double now=Coop16Now;
            for(int i=0;i<Street13CopCount;i++){
                var c=street13Cops[i];var t=coop29CarsTrack[i];
                if((m.mask>>i&1)==0){t.Clear();if(c.on){c.on=false;c.go.SetActive(false);}continue;}
                var q=m.cars[i];
                c.who=(m.heat.own>>i&1)!=0?Coop16Me:-1;
                t.Add(m.stamp,now,new Vector3(q.x,0,q.y),q.yaw,c.who);
            }
            for(int i=0;i<Street13OfficerCount;i++){
                var o=street13Officers[i];var t=coop29MenTrack[i];
                if((m.men>>i&1)==0){t.Clear();if(o.on)Guns27Bury(o);continue;}
                var q=m.officers[i];
                o.cop=q.cop&7;
                t.Add(m.stamp,now,new Vector3(q.x,0,q.y),q.yaw,o.cop);
                bool down=(q.cop&48)!=0;
                o.guns27Dead=(q.cop&32)!=0;o.guns27Drawn=(q.cop&8)!=0;
                o.coop29Down=down?1:0;
                if(o.rag!=null&&!down){Rag10End(o.rag);o.rag=null;}
            }
        }
        readonly Coop16Track[] coop29CarsTrack=new Coop16Track[Street13CopCount],coop29MenTrack=new Coop16Track[Street13OfficerCount];
        void Coop29PoliceSample(float dt){
            double now=Coop16Now;
            for(int i=0;i<Street13CopCount;i++){
                if(!coop29CarsTrack[i].Sample(now,out var p,out float yaw))continue;
                var c=street13Cops[i];var map=new Vector2(p.x,p.z);
                float moved=c.on?(map-c.map).magnitude:0;
                if(moved>20)moved=0;
                c.speed=moved/dt;c.travel+=moved;c.on=true;c.map=map;c.forward=Direction(yaw);
                Street13Place(c);
            }
            for(int i=0;i<Street13OfficerCount;i++){
                if(!coop29MenTrack[i].Sample(now,out var p,out float yaw))continue;
                var o=street13Officers[i];var map=new Vector2(p.x,p.z);
                float moved=o.on?Mathf.Min(2,(map-o.map).magnitude):0;
                if(!o.on){o.on=true;o.rig.body.gameObject.SetActive(true);o.phase=o.clock=0;}
                o.map=map;o.heading=yaw;o.clock+=dt;
                if(o.rag==null){
                    Street13Stand(o,moved);
                    if(o.coop29Down>0)Street13Floor(o,default);
                }
            }
        }
        // The shooter and the police use the same officer indices and guest walls.
        int coop29CarsClear,coop29MenClear;
        double coop29SightAt;
        partial struct Coop29Player {
            partial void Coop29LocalSight(){
                var game=Homecoming.Game;
                if(game==null||!game.coop16Client||seat!=game.Coop16Me)return;
                pose.carsClear=game.coop29CarsClear;pose.menClear=game.coop29MenClear;
            }
        }
        void Coop29Sight(){
            if(Coop16Now<coop29SightAt)return;
            coop29SightAt=Coop16Now+.25;coop29CarsClear=coop29MenClear=0;
            for(int i=0;i<Street13CopCount;i++){
                var c=street13Cops[i];
                if(c.on&&(c.map-player).sqrMagnitude<=150*150&&Police30Line(c.map,player))coop29CarsClear|=1<<i;
            }
            for(int i=0;i<Street13OfficerCount;i++){
                var o=street13Officers[i];
                if(o.on&&(o.map-player).sqrMagnitude<=60*60&&Police30Line(o.map,player))coop29MenClear|=1<<i;
            }
        }
        bool Coop29Clear(int seat,int kind,int number){
            if(!coop16On||coop16Client||seat<=0||Coop29Keeper(seat)==255)return true;
            var pose=coop16Guests[seat].pose;
            return (((kind==2?pose.menClear:pose.carsClear)>>number)&1)!=0;
        }
        bool Coop29PoliceLine(int kind,int number,Vector2 eye)=>coop29Away&&Coop29Keeper(Coop29Quarry)!=255?
            Coop29Clear(Coop29Quarry,kind,number):Police30Line(eye,player);

        // ------------------------------------------------------------ broken lamps, signs, meters and hydrants
        // One thing broken, or standing again: where, what, its key and how fast it was hit. The host passes a guest's on.
        // The key goes as its two whole decimetre numbers: made again from a rounded position it can differ.
        Net16Writer Coop16Write30(Vector2 map,long key,Solid8Source source,Vector2 velocity,bool stands){
            var w=Coop16Begin16(C16Broke30);
            w.Fixed32(map.x,100);w.Fixed32(map.y,100);w.Byte((int)source);
            int x=(int)(key>>32)^((int)source<<24),y=(int)key;     // Solid8Shape.Key, taken apart
            w.I32(x);w.I32(y);
            w.Byte(Mathf.Clamp(Mathf.RoundToInt(velocity.x)+128,0,255));w.Byte(Mathf.Clamp(Mathf.RoundToInt(velocity.y)+128,0,255));
            w.Bool(stands);
            return w;
        }
        void Coop16Broke30(Vector2 map,Solid8Source source,Vector2 velocity,bool stands=false){
            if(coop16On)Coop16Send(Coop16Write30(map,Key30(map,source),source,velocity,stands));
        }
        // Everything that lies broken, for somebody joining.
        void Coop16SendBroke30(int to){
            foreach(var g in gone30){var w=Coop16Write30(g.map,g.key,g.source,default,false);coop16.Send(to,w.Data,w.Length,true);}
        }
        void Coop16HearBroke30(int from,Net16Reader r){
            var map=new Vector2(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));
            var source=(Solid8Source)r.Byte();
            int x=r.I32(),y=r.I32();
            var velocity=new Vector2(r.Byte()-128,r.Byte()-128);
            bool stands=r.Bool();
            if(!r.Ok||source!=Solid8Source.Pole&&source!=Solid8Source.Post&&source!=Solid8Source.Prop||
               Mathf.Abs(x-map.x*10)>1.1f||Mathf.Abs(y-map.y*10)>1.1f){r.Ok=false;return;}
            long key=((long)x<<32)^(uint)y^((long)source<<56);
            if(stands){
                if(!coop16Client)return;               // only the host counts the day
                for(int i=gone30.Count-1;i>=0;i--)if(gone30[i].key==key)Stand30(i);
                if(solid8!=null)solid8.broken.Remove(key);
                return;
            }
            if(!coop16Client){
                // A guest also reports what the traffic and the police around it run over, up to 60 m away.
                if((coop16Guests[from].map-map).sqrMagnitude>75*75)return;
                if(Coop16MayPassOn(from,Coop29Channel.News)){var w=Coop16Write30(map,key,source,velocity,false);coop16.SendAll(w.Data,w.Length,true,from);}
            }
            if(solid8==null)return;
            Solid8Shape shape=null;
            int n=solid8.Query(map,.5f,solid8Found);
            for(int i=0;i<n;i++){
                var s=solid8Found[i];
                if(s.give!=Give30None&&s.Key==key){shape=s;break;}
            }
            // Where we have no shape it is only remembered, and left out when its cell is made.
            if(shape!=null)Break30(shape.c,source,shape,velocity,false);
            else if(solid8.broken.Add(key)){
                var cell=WorldData.Cell(map);
                gone30.Add(new Gone30{map=map,key=key,cell=cell,source=source,foot=data.World(map)});
                // A lamp post we can see but have no shape for yet still goes, and its light with it.
                var posts=source==Solid8Source.Pole?town.Posts30At(cell):null;
                if(posts!=null)foreach(var p in posts)if(!p.held&&Key30(p.map,source)==key){if(p.body)Destroy(p.body);p.body=null;Dark30(p.head);}
                if(source==Solid8Source.Pole)town.Lot30Redraw(Lots10.At(map));
            }
        }

        // ------------------------------------------------------------ people, host
        void Coop16FolkAround(){
            coop16FarFolk=0;
            foreach(var f in folks)if(f.alive&&!Factions28Member(f)&&(f.map-folkCentre).sqrMagnitude>FolkRetire*FolkRetire)coop16FarFolk++;
            for(int id=1;id<coop16Guests.Length;id++){
                if(!Coop16Away(id,out var map)||(coop16Client?!Coop29InGroup(id):Coop29Keeper(id)!=255))continue;
                FolkCells(map,false);
                int near=0;
                foreach(var f in folks)if(f.alive&&!Factions28Member(f)&&(f.map-map).sqrMagnitude<90*90)near++;
                if(near<Mathf.Min(22,FolkWanted(map))&&folkAlive<FolkCapacity-6)FolkSpawn(map,near<6);
            }
        }
    }
    public sealed partial class Homes16Host{
        internal static void Coop28ForgetHour(){if(homes16Live!=null)homes16Live.homes16Hour=99f;}
    }
    public sealed partial class Shops15Host{
        internal static void Coop28ForgetHour(){if(shops15Live!=null)shops15Live.shops15Hour=99f;}
    }
    public sealed partial class Side15Host{
        internal static void Coop28ForgetHour(){if(side15Live!=null)side15Live.side15DayHour=-1;}
    }
    public sealed partial class Neighborhood{
        internal void Coop16Gone(Vector2 center)=>street13Taken.Add(Street13Key(center));
    }
}
