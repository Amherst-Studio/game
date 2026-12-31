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
        const float Coop16CarReach=350,Coop16FolkReach=120,Coop16Shared=150;
        const int Coop16CarsMost=52,Coop16FolkMost=44;

        struct Coop16Car { public int uid,type,color,road,flags,duty;public Vector3 at;public float yaw,speed;public Quaternion turn; }
        readonly Coop16Car[] coop16Cars=new Coop16Car[Coop16CarsMost];
        int coop16CarCount,coop16CarStamp;bool coop16CarsHeard;
        readonly Dictionary<int,Coop16Track> coop16CarTracks=new Dictionary<int,Coop16Track>(128);
        readonly Stack<Coop16Track> coop16Spare=new Stack<Coop16Track>(128);
        readonly List<int> coop16Gone=new List<int>(128);
        readonly bool[] coop16Used=new bool[PoolCars];

        struct Coop16Person { public bool on,dead,held,drawn;public int id,rig,look,state,act,flags,wear,coat,trim;public float heading,pace,phase,scale,wide,lift;public Vector2 map; }
        readonly Coop16Person[] coop16Folk=new Coop16Person[FolkCapacity];
        readonly Coop16Track[] coop16FolkTracks=new Coop16Track[FolkCapacity];
        readonly int[] coop16Reported=new int[FolkCapacity];
        readonly int[] crowdCursor71=new int[Net16Session.MaxPeers];
        readonly double[] crowdHeard71=new double[FolkCapacity];
        // Since when a person waits, unseen, for the guest to look away.
        readonly double[] crowdHeld101=new double[FolkCapacity];
        readonly int[] crowdHeldId101=new int[FolkCapacity];
        readonly bool[] crowdSent71=new bool[FolkCapacity];
        bool coop16FolkHeard,coop16FolkLocal=true;double coop16FolkLast;

        int coop16PoliceFor=-1,coop16FarCars,coop16FarWant,coop16FarFolk,coop16Turn;
        bool coop16Chasing;         // host: the police are out after a guest
        int coop16ClockStamp,coop16CarsNewest,coop16FolkStamp,coop16PoliceStamp;     // guest: the newest heard of each
        readonly float[] coop16Heat=new float[Net16Session.MaxPeers];

        void Coop16WorldBegin(){
            Net124ResetMail();
            // Two disjoint snapshots plus the 24 tracks kept for brief dropouts.
            Array.Clear(stops94,0,stops94.Length);
            if(coop16Client)while(coop16Spare.Count+coop16CarTracks.Count<2*Coop16CarsMost+24)coop16Spare.Push(new Coop16Track());
            if(coop16Client&&bus30Seat!=null)Bus30Leave(false);
            coop16CarCount=0;coop16CarsHeard=coop16FolkHeard=false;coop16FolkLocal=true;coop16PoliceFor=-1;
            heat132Caller=heat132Other=-1;     // the next session can give their numbers to someone else
            coop16FarCars=coop16FarWant=coop16FarFolk=0;
            Array.Clear(coop16Folk,0,coop16Folk.Length);Array.Clear(coop16Heat,0,coop16Heat.Length);
            for(int i=0;i<FolkCapacity;i++){if(coop16FolkTracks[i]==null)coop16FolkTracks[i]=new Coop16Track();coop16FolkTracks[i].Clear();coop16Reported[i]=-1;}
            coop16Asked=-1;
            guide85=Coop16Me;nextStudy85=0;waiting85=false;
            Array.Clear(bays85,0,bays85.Length);Array.Clear(saleUntil85,0,saleUntil85.Length);
            privateStock85=Stock85;
            coop28Hour=Valley.Hour;coop28Weather=weather;coop28Day=clearDay;coop28Rain=rain;
            sleep124Host=-1;
            coop16ClockStamp=coop16CarsNewest=coop16FolkStamp=coop16PoliceStamp=-1;
        }
        // What was overtaken on the way is old news, and would make things flicker.
        static bool Coop16Overtaken(ref int newest,int stamp){
            if(newest>=0&&!Coop16Newer(stamp,newest))return true;
            newest=stamp;return false;
        }
        // A guest's mirrored streets are thrown away and filled again by the game itself.
        void Coop16WorldEnd(bool guest){
            Net124ResetMail();
            Array.Clear(stops94,0,stops94.Length);
            if(guest&&bus30Seat!=null)Bus30Leave(false);
            waiting85=false;
            ResetHeli73();
            Coop16ChaseOver();
            coop16Chasing=false;
            coop16PoliceFor=-1;coop16FarCars=coop16FarWant=coop16FarFolk=0;
            foreach(var t in coop16CarTracks.Values){t.Clear();coop16Spare.Push(t);}
            coop16CarTracks.Clear();
            if(!guest)return;
            // The sky and the hour were the host's: our own come back, and are what gets saved.
            ShowStock85(privateStock85);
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
        int sleep124Host;
        void Coop28HoldDays(){coop28HoldUntil=Time.unscaledTime+2;Coop28Days();}
        void Coop28Days(){
            if(Time.unscaledTime>coop28HoldUntil)return;
            Homes16Host.Coop28ForgetHour();Shops15Host.Coop28ForgetHour();Side15Host.Coop28ForgetHour();Market15Host.Coop28ForgetHour();
            event21?.Days124ForgetRally();
            live23?.Days124ForgetCircuit();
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
            w.U16(Stock85);w.Byte(Guide85(id));
            season22?.WriteFilm(w);
            if(RoutineOn22)SendClock22(w);
            // Repeat the sleep count so a lost clock packet cannot lose a night.
            w.Byte(sleep124Nights&255);
            coop16.Send(id,w.Data,w.Length,false);
        }
        static float Coop16Wrap(float a)=>Mathf.Repeat(a+Mathf.PI,Mathf.PI*2)-Mathf.PI;
        Coop29Folk coop29Folk=new Coop29Folk{people=new Coop29Person[Coop16FolkMost]};
        Coop29Police coop29Police=new Coop29Police{air73=new AirWire73[Net16Session.MaxPeers],cars=new Coop29Unit[Street13CopCount],officers=new Coop29Unit[Street13OfficerCount]};
        void Coop16SendFolk(int id,Vector2 map){
            if(!folkReady)return;
            int keeper=coop16Client?Coop16Me:Coop29Keeper(id);
            bool local=!coop16Client&&keeper==id;
            if(!coop16Client&&!local&&keeper!=255)return; // the keeper sends the snapshot
            int group=coop16Client?coop29Group:coop29Groups[id];
            ref var m=ref coop29Folk;
            m.stamp=Coop16Stamp;m.local=local;m.n=0;m.keeper=keeper;m.serial=coop16Client?coop29Serial:coop29Serials[id];m.group=group;
            // Keep close interactions at 10 Hz. Rotate the remaining slots inside one datagram.
            Array.Clear(crowdSent71,0,crowdSent71.Length);
            int start=crowdCursor71[id];
            for(int ring=0;ring<2&&!local;ring++)for(int j71=0;j71<folks.Length&&m.n<Coop29FolkLimit;j71++){
                int i=ring==0?j71:(start+j71)%folks.Length;
                var f=folks[i];
                if(!f.alive||Factions28Member(f)||crowdSent71[i])continue;
                float d=(f.map-map).sqrMagnitude;
                if(coop16Client)for(int j=1;j<coop16Guests.Length;j++)
                    if(j!=Coop16Me&&Coop29InGroup(j)&&Coop29Present(j))d=Mathf.Min(d,(f.map-coop16Guests[j].map).sqrMagnitude);
                if(d>Coop16FolkReach*Coop16FolkReach)continue;
                if(ring==0){
                    if(m.n>=14)break;
                    if(d>=25*25&&f.park100?.role!=0&&f.rag==null&&!Coop29Held(i)&&!Rage27Pursuer(f.id))continue;
                }else crowdCursor71[id]=(i+1)%folks.Length;
                crowdSent71[i]=true;
                m.people[m.n++]=new Coop29Person{
                    slot=i,id=f.id&65535,rig=f.rig,look=f.look,state=(int)f.state|(Rage27Pursuer(f.id)?Rage27Remote:0)|(Guns27Dead(f)?8:0)|
                        (guns27Shooter.slot==i&&guns27Shooter.id==f.id&&guns27Shooter.state>=2?16:0)|(Coop29Held(i)?32:0),
                    act=(int)f.act,flags=(f.jogger?1:0)|(f.rag!=null||f.coop29Down>0?2:0)|Rage27Pose(f.id,Life21Bits(f)),
                    x=f.map.x,y=f.map.y,yaw=Coop16Wrap(f.heading),pace=Hit132Pace(f),
                    phase=Hit132Phase(f),scale=Mathf.Clamp(Mathf.RoundToInt(f.scale*100),0,255),
                    wide=Mathf.Clamp(Mathf.RoundToInt(f.wide*100),0,255),lift=f.lift,wear=f.wear,coat=f.park100?.key??Coat104(f),trim=f.park100?.signal??f.trim
                };
            }
            var w=Coop16Begin16(C16Folk);m.Write(w);coop16.Send(id,w.Data,w.Length,false);
        }
        void Coop16SendPolice(int id,Vector2 map){
            if(!street13On)return;
            ref var m=ref coop29Police;
            int seat=id;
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
                m.officers[i]=new Coop29Unit{x=o.map.x,y=o.map.y,yaw=o.impact80>0&& (o.rag!=null||o.coop29Down>0)?o.impact80*.02f:Coop16Wrap(o.heading),
                    cop=o.cop|(o.impact80>0?64:0)|(o.rag!=null||o.coop29Down>0?16:0)|(o.guns27Dead?32:0)|(o.guns27Drawn?8:0)|(o.carbine81?128:0)};
                Pack94(o,ref m.officers[i]);
                Hit132PackOfficer(o,ref m.officers[i]);
            }
            PackAir73(ref m,map);
            var w=Coop16Begin16(C16Police);m.Write(w);coop16.Send(id,w.Data,w.Length,false);
        }

        // ------------------------------------------------------------ hearing, guest
        void Coop16HearStart(Net16Reader r){
            float x=r.F32(-Coop16Edge,Coop16Edge),y=r.F32(-Coop16Edge,Coop16Edge),bearing=r.F32(-100,100);
            float hour=r.F32(0,24);int sky=r.Byte();float wet=r.F32(0,2);
            if(!r.Ok||sky>3)return;
            Valley.RequestHour(hour,true);weather=sky;rain=wet;LightingPreset();
            Coop28HoldDays();
            if(!walking){speed=0;cruise=false;}
            var side=Direction(bearing+Mathf.PI*.5f)*(3f*Coop16Me);
            var at=new Vector2(x,y)+side;
            if(town.Blocked(at,.3f))at=new Vector2(x,y)-Direction(bearing)*(6f*Coop16Me);
            Coop16Place(at,bearing);
            if(use72)Begin72(false,false);
            Coop16Say("Joined the game");
        }
        // Beside somebody, in the own car.
        void Coop16Place(Vector2 at,float bearing){
            Coop16GetOut(false);
            Teleport(at,bearing);
        }
        void Coop16HearClock(Net16Reader r){
            int stamp85=r.I32();
            float hour=r.F32(0,24);int sky=r.Byte();bool day=r.Bool();float wet=r.F32(0,2),road=r.F32(0,1e7f);
            int stock=r.U16(),guide=r.Byte();
            if(!r.Ok||sky>3||stock>=216||!Coop29Seat(guide)){r.Ok=false;return;}
            if(stamp85<0||Coop16Overtaken(ref coop16ClockStamp,stamp85))return;
            guide85=guide;
            if(stock!=Stock85)ShowStock85(stock);
            // Film is tagged 22, whereas a routine-only tail starts with day 0..6.
            if(season22!=null)season22.ReadFilm(r);
            else if(r.Left>=3&&r.Data[r.At]==22)r.At+=3;
            if(RoutineOn22)HearClock22(r);
            bool slept=false;
            if(r.Ok&&r.Left==1){
                int nights=r.Byte();
                if(sleep124Host<0)Coop28HoldDays();
                else if(nights!=sleep124Host){
                    // The packet stamp already ruled out older clocks.
                    Sleep124Night((nights-sleep124Host)&255);
                    slept=true;
                }
                sleep124Host=nights;
            }
            if(slept||Mathf.Abs(Mathf.DeltaAngle(hour*15,Valley.Hour*15))>.5f)Valley.RequestHour(hour,true);
            if(sky!=weather||day!=clearDay){weather=sky;clearDay=day;rain=wet;LightingPreset();}
            rain=wet;
            if(Mathf.Abs(road-town.RoadTime)>.25f)town.TickRoads(road-town.RoadTime);
        }

        void Coop16HearFolk(int from,Net16Reader r){
            ref var m=ref coop29Folk;
            if(!m.Read(r))return;
            if(!coop16Client){
                if(!Coop29IsKeeper(from))return;
                if(Coop16MayPassOn(from,Coop29Channel.Crowd))Coop29HearKeeper(from,m);
                return;
            }
            bool rotating=m.n==Coop29FolkLimit&&coop16FolkHeard&&m.serial==coop29Serial&&!m.local;
            if(!Coop29AcceptCrowd(m)||Coop16Overtaken(ref coop16FolkStamp,m.stamp))return;
            int pursuer=-1;
            double now=Coop16Now;
            // At least 24 rotating records per tick, even with 14 close interactions.
            double expiry=m.keeper==255?1.4:2.2;
            for(int i=0;i<FolkCapacity;i++){
                if(!rotating||now-crowdHeard71[i]>expiry)coop16Folk[i].on=false;
                else if(coop16Folk[i].on&&coop16Folk[i].id==rage27Mirror)pursuer=rage27Mirror;
            }
            for(int k=0;k<m.n;k++){
                var q=m.people[k];
                crowdHeard71[q.slot]=now;
                if(coop16Folk[q.slot].on&&coop16Folk[q.slot].id==pursuer)pursuer=-1;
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
                    // Only the receiving camera knows which side of a guest's street is visible.
                    // A courier steps out of the van the guest is looking at. A caller must show, or nobody can talk them out of it.
                    if(!s.dead&&!s.held&&!s.drawn&&(s.flags&~1)==0&&(s.wear&Worker22)==0&&s.id!=rage27Mirror&&s.id!=heat132Caller&&s.id!=heat132Other&&folkAlive>=20&&CrowdSeen99(s.map)){
                        if(crowdHeldId101[i]!=s.id){crowdHeldId101[i]=s.id;crowdHeld101[i]=Coop16Now;}
                        // A street the guest keeps watching fills from its far end.
                        if(Coop16Now-crowdHeld101[i]<4||(s.map-FolkEye).sqrMagnitude<60*60)continue;
                    }
                    f.alive=true;folkAlive++;f.Rag10Fresh();f.id=s.id;f.speed=1.35f;f.clock=f.think=0;f.hidden=0;f.rig=s.rig;f.look=s.look;f.near=-1;f.partner=-1;
                    f.lead=-1;f.leadId=0;f.group=0;f.beside=0;f.vel=default;coop16Reported[i]=-1;
                }
                folkSerial=Mathf.Max(folkSerial,f.id);
                f.look2+=dt;
                f.jogger=(s.flags&1)!=0;f.speed=f.jogger?2.8f:1.35f;f.scale=s.scale;f.wide=s.wide;f.wear=s.wear;f.coat=s.coat;f.trim=s.trim;
                Life21Hear(f,s.flags,dt,i);
                if(f.park100!=null&&(s.dead||(s.flags&2)!=0))Park100Release(f,true);
                if(s.dead&&!Guns27Dead(f)){
                    f.guns27DeadId=f.id;f.guns27DiedAt=Valley.Time;
                    if(f.rag!=null&&f.rag.rising){Rag10End(f.rag);f.rag=null;}
                    if(f.rag==null)coop16Reported[i]=-1;
                }
                if(f.rag!=null){
                    // Local physics can land meters away. Move the falling skeleton as one
                    // to the same sample the host will check when a boot lands.
                    var doll=f.rag.doll;
                    if(coop16FolkTracks[i].Sample(now,out var shown,out _)&&!f.rag.rising&&(s.flags&2)!=0){
                        var hips=doll.now[0];
                        var shift=new Vector3(shown.x-hips.x,0,-shown.z-hips.z);
                        if(shift.sqrMagnitude>.0004f){
                            shift.y=Rag10Ground(hips+shift)-Rag10Ground(hips);
                            if(shift.sqrMagnitude>.25f)Blur130FolkReset(f);
                            for(int bone=0;bone<doll.count;bone++){
                                doll.now[bone]+=shift;doll.was[bone]+=shift;
                                doll.body[bone].position=doll.now[bone];
                            }
                        }
                    }
                    f.map=new Vector2(doll.now[0].x,-doll.now[0].z);f.pace=0;
                    continue;
                }
                f.state=(FolkState)s.state;f.act=(Doing)s.act;
                if(f.park100!=null||f.act==Doing.Park)Park100Mirror(i,f,s);
                if(coop16FolkTracks[i].Sample(now,out var p,out float yaw)){
                    var map=new Vector2(p.x,p.z);
                    f.vel=dt>0?(map-f.map)/dt:default;
                    if(f.vel.sqrMagnitude>36||(map-f.map).sqrMagnitude>.25f||Mathf.Abs(p.y-f.lift)>.5f)
                        Blur130FolkReset(f);
                    if(f.vel.sqrMagnitude>36)f.vel=default;
                    f.map=map;f.from=f.goal=map;f.lift=p.y;f.heading=f.want=yaw;
                }
                if(f.state==FolkState.Sitting)Sit215Mirror(f,s.map);
                bool caught=Hit132Mirror(f,s);
                f.pace=caught||now-coop16FolkLast>.3?0:s.pace;
                if(!caught&&(s.flags&2)==0)f.phase=Mathf.Abs(Mathf.DeltaAngle(f.phase*360,s.phase*360))>60?s.phase:Mathf.Repeat(f.phase+f.vel.magnitude*dt/(f.jogger?2.36f:1.5f),1);
                if((s.flags&2)==0&&!s.dead)coop16Reported[i]=-1;
                else if(coop16Reported[i]!=f.id){
                    int code80=(s.flags&2)!=0?Mathf.RoundToInt(s.pace*255):0;
                    f.pace=0;
                    var push=Hit132Push(Mathf.RoundToInt(s.phase*255));
                    if(Rag10Hit(i,push,Mathf.Max(3,push.magnitude))){
                        coop16Reported[i]=f.id;
                        if((f.wear&Child22)==0)Hit80(f.rag,f.id,code80,false);
                    }
                }
            }
            Park100MirrorTick(dt);
            Rag10Tick(dt);
            FolkPublish();
            return true;
        }
        void Blur130FolkReset(Folk f){
            f.gfx15Frame=-9;
            if(f.near>=0&&folkPool[f.near].body.TryGetComponent<Blur129>(out var history))
                history.Blur129Restart();
        }
        void Coop16HearPolice(Net16Reader r){
#if AMHERST_TESTS
            if(heat132Late)return;
#endif
            ref var m=ref coop29Police;
            if(!m.Read(r)||Coop16Overtaken(ref coop16PoliceStamp,m.stamp)||!street13On)return;
            HearAir73(in m);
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
                t.Add(m.stamp,now,new Vector3(q.x,0,q.y),q.yaw,arc79:1);
            }
            Array.Clear(stops94,0,stops94.Length);
            for(int i=0;i<Street13OfficerCount;i++){
                var o=street13Officers[i];var t=coop29MenTrack[i];
                if((m.men>>i&1)==0){t.Clear();if(o.on)Guns27Bury(o);continue;}
                var q=m.officers[i];
                int hit132=Hit132ReadOfficer(o,ref q);
                Read94(o,ref q);
                if(o.cop!=(q.cop&7)||o.coop29Down>0||(q.cop&48)!=0)o.rig.steps48.Clear48();
                if(!o.on||o.cop!=(q.cop&7)||o.carbine81!=((q.cop&128)!=0))o.Equip81((q.cop&128)!=0?5:0);
                o.cop=q.cop&7;
                o.impact80=(q.cop&64)!=0?Mathf.Clamp(Mathf.RoundToInt(q.yaw*50),0,111):0;
                bool down=(q.cop&48)!=0;
                t.Add(m.stamp,now,new Vector3(q.x,0,q.y),down&&(q.cop&64)!=0?o.heading:q.yaw,o.cop);
                o.guns27Dead=(q.cop&32)!=0;o.guns27Drawn=(q.cop&8)!=0;
                o.coop29Down=down?1:0;
                if(hit132>0&&o.hit132Packet!=hit132)Hit132Replay(null,o,hit132-1);
                o.hit132Packet=hit132;
                if(o.rag!=null&&!down){Rag10End(o.rag);o.rag=null;}
            }
        }
        readonly Coop16Track[] coop29CarsTrack=new Coop16Track[Street13CopCount],coop29MenTrack=new Coop16Track[Street13OfficerCount];
        // Snapshots have no reverse bit. Recover the sign and wheel angle from the arc on screen.
        float Roll79(Vector2 move,Vector2 before,Vector2 after,int shape,float dt,ref Steer79 steer){
            if(move.sqrMagnitude>400||before==default){steer=default;return 0;}
            if(move.sqrMagnitude<1e-10f)return 0;
            float distance=move.magnitude*Mathf.Sign(Vector2.Dot(move,before+after));
            float yaw=Vector2.SignedAngle(before,after)*Mathf.Deg2Rad;
            var axle=town.Axles18(shape);
            float angle=Mathf.Atan((axle.z-axle.w)*yaw/distance);
            steer.wheel79=Mathf.MoveTowards(steer.wheel79,Mathf.Clamp(angle,-34*Mathf.Deg2Rad,34*Mathf.Deg2Rad),dt*2.4f);
            return distance;
        }
        void Coop29PoliceSample(float dt){
            double now=Coop16Now;
            for(int i=0;i<Street13CopCount;i++){
                if(!coop29CarsTrack[i].Sample(now,out var p,out float yaw))continue;
                var c=street13Cops[i];var map=new Vector2(p.x,p.z);
                var forward=Direction(yaw);
                // A correction changes the car's position without rolling the wheels.
                var delta=map-c.map;
                bool snap=!c.on||delta.sqrMagnitude>=16;
                if(snap)c.motion=default;
                float moved=Roll79(delta,snap?default:c.forward,forward,Street13PoliceType,dt,ref c.steer79);
                c.speed=dt>0?moved/dt:0;c.travel+=moved;c.on=true;c.map=map;c.forward=forward;
                Street13Place(c);
            }
            for(int i=0;i<Street13OfficerCount;i++){
                if(!coop29MenTrack[i].Sample(now,out var p,out float yaw))continue;
                var o=street13Officers[i];var map=new Vector2(p.x,p.z);
                float moved=o.on?Mathf.Min(2,(map-o.map).magnitude):0;
                if(moved>.5f&&o.rig.body.TryGetComponent<Blur129>(out var history))history.Blur129Restart();
                if(!o.on){o.rig.steps48.Clear48();o.on=true;o.rig.body.gameObject.SetActive(true);o.phase=o.clock=0;}
                if(o.clock==0){
                    var car=street13Cops[o.cop];
                    var offset=map-car.map;
                    float across=Vector2.Dot(offset,Life21Right(car.forward));
                    // A late join can first see an officer already on patrol.
                    o.door127Side=car.on&&Mathf.Abs(Mathf.Abs(across)-1.7f)<.12f&&
                        Mathf.Abs(Vector2.Dot(offset,car.forward))<.18f?(across<0?-1:1):0;
                }
                o.map=map;o.heading=yaw;o.clock+=dt;
                if(o.clock>=Door127Duration||o.coop29Down>0||moved>.12f)o.door127Side=0;
                if(o.rag==null){
                    Street13Stand(o,moved,dt);
                    if(o.coop29Down>0){Street13Floor(o,Hit132Push(o.hit132Fall));Hit80(o.rag,o.cop,o.impact80,false);}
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
                pose.carsClear=game.coop29CarsClear|(game.Signal94?128:0);pose.menClear=game.coop29MenClear;
            }
        }
        void Coop29Sight(){
            if(Coop16Now<coop29SightAt)return;
            coop29SightAt=Coop16Now+.25;coop29CarsClear=coop29MenClear=0;
            // Six cars and four officers leave room for camera bearing and local cover.
            coop29MenClear|=(Mathf.RoundToInt(Mathf.Atan2(Valley.CamForward.x,Valley.CamForward.z)*8/Mathf.PI)&15)<<4;
            if(street13Stars>=3){
                var air=fleet73[Coop16Me];
                if(air.active73&&!air.leaving73&&!air.falling73&&!air.wreck73){
                    var target=data.World(player,1.25f);
                    if(floor!=null)target.y=floor.Height(floor.Along(player))+1.25f;
                    if(Covered73(air.pos73,target))coop29CarsClear|=64;
                }
            }
            for(int i=0;i<Street13CopCount;i++){
                var c=street13Cops[i];
                if(c.on&&(c.map-player).sqrMagnitude<=150*150&&Police30Line(c.map,player))coop29CarsClear|=1<<i;
            }
            for(int i=0;i<Street13OfficerCount;i++){
                var o=street13Officers[i];
                // As far as an officer can see at all (Police30.Looks judges the rest on the host).
                if(o.on&&(o.map-player).sqrMagnitude<=Police30.Day*Police30.Day&&Police30Line(o.map,player))coop29MenClear|=1<<i;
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
        // 42 is a guest's impact claim. Only the host publishes state (Thing 4).
        static bool Coop29Post(int code){
            var source=(Solid8Source)(code&255);
            return (code>>8) switch {
                Give30Lamp=>source==Solid8Source.Pole,
                Give30Sign=>source==Solid8Source.Post,
                Give30Hydrant or Give30Meter=>source==Solid8Source.Prop,
                _=>false
            };
        }
        void Coop16HearBroke30(int from,Net16Reader r){
            var map=new Vector2(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));
            int code=r.U16();
            var velocity=new Vector2(r.Fixed16(100),r.Fixed16(100));
            if(!Coop29Done(r,!coop16Client&&Coop29Post(code)))return;
            var g=coop16Guests[from];
            if(!g.here||!g.heard||(g.flags&(F16Walking|F16Riding|F16Down|F16Indoors))!=0||
               (g.map-map).sqrMagnitude>25*25||velocity.magnitude<Give30Speed-.01f||
               velocity.magnitude>Mathf.Abs(g.speed)+18||!Coop16MayPassOn(from,Coop29Channel.News))return;
            var s=Coop29Breakable(map,code&255);
            // An old collider cell can outlive its block. Furniture streams in later still.
            var cell=WorldData.Cell(map);
            if(s!=null){
                if(s.give!=(code>>8)||s.Key!=Key30(map,s.source))return;
            }else if(solid8!=null&&solid8.cells.TryGetValue(cell,out var built)&&built.block==town.Solid8Block(cell)&&
                ((code&255)!=(int)Solid8Source.Prop||built.props>0))return;
            Coop29PostHit(s?.c??map,code,velocity);
        }
        bool Coop29PostHit(Vector2 map,int code,Vector2 velocity){
            if(Coop29Find(4,map)>=0)return false;
            return Coop29ThingAdd(4,map,velocity.magnitude,Mathf.Atan2(velocity.x,velocity.y),code)!=0;
        }

        // ------------------------------------------------------------ people, host
        int CrowdShare99(Vector2 map){
            int target=FolkWanted(map);
            if(!coop16On||!Coop29OwnCrowd)return target;
            // Count independent neighborhoods only within this keeper's group.
            // The server fills around its center guest just as a host fills around the camera.
            var center=FolkEye;
            int demand=FolkWanted(center);
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(id==Coop16Me||!g.here||!g.heard||(coop16Client?!Coop29InGroup(id):Coop29Keeper(id)!=255))continue;
                if((g.map-center).sqrMagnitude<80*80)continue;
                demand+=FolkWanted(g.map);
            }
            return demand>CrowdLimit99?Mathf.FloorToInt(target*(float)CrowdLimit99/demand):target;
        }
        int crowdTurn99;
        void Coop16FolkAround(){
            coop16FarFolk=0;
            foreach(var f in folks)if(f.alive&&!Factions28Member(f)&&(f.map-folkCentre).sqrMagnitude>FolkRetire*FolkRetire)coop16FarFolk++;
            // Survey one guest per frame so three distant fills cannot coincide.
            for(int seat=1;seat<coop16Guests.Length;seat++){
                int id=crowdTurn99=crowdTurn99%(coop16Guests.Length-1)+1;
                var g=coop16Guests[id];
                if(id==Coop16Me||!g.here||!g.heard||(coop16Client?!Coop29InGroup(id):Coop29Keeper(id)!=255))continue;
                var map=g.map;
                if((map-folkCentre).sqrMagnitude<80*80)continue;
                FolkCells(map,false);
                int target=CrowdShare99(map);
                int radius=CrowdRadius99(map,target,out int near);
                if(near<target&&CrowdRoom99>0)FolkSpawn(map,false,target,target-near);
                else if(near>target||radius>0&&DistrictOf(map)==Valley.District.Downtown){
                    // Return surplus outer walkers as the evening thins or another seat joins.
                    for(int i=0;i<folks.Length;i++){
                        var f=folks[i];
                        if(!f.alive||f.park100!=null||Factions28Member(f)||(f.map-map).sqrMagnitude>=120*120||
                            Coop16Nearest2(f.map)<94*94||Interrupted22(f)||Protected22(i,f)||
                            Coop29Held(i)||Rage27Driver(f.id)||f.state==FolkState.Crossing||CrowdSeen99(f.map))continue;
                        FolkRemove(i);break;
                    }
                }
                break;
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
        internal void Coop16Gone(Vector2 center){
            street13Taken.Add(Street13Key(center));
            if(active.TryGetValue(WorldData.Cell(center),out var block))Parking128Cull(block);
        }
    }
}
