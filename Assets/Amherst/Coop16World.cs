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

        struct Coop16Person { public bool on;public int id,rig,look,state,act,flags,wear,coat,trim;public float heading,pace,phase,scale,wide,lift;public Vector2 map; }
        readonly Coop16Person[] coop16Folk=new Coop16Person[FolkCapacity];
        readonly Coop16Track[] coop16FolkTracks=new Coop16Track[FolkCapacity];
        readonly int[] coop16Reported=new int[FolkCapacity];
        bool coop16FolkHeard,coop16FolkLocal=true;double coop16FolkLast;

        double coop16ClearedAt;
        int coop16PoliceFor=-1,coop16FarCars,coop16FarWant,coop16FarFolk,coop16Turn;
        bool coop16Chasing;         // host: the police are out after a guest
        int coop16ClockStamp,coop16CarsNewest,coop16FolkStamp,coop16PoliceStamp;     // guest: the newest heard of each
        readonly float[] coop16Heat=new float[Net16Session.MaxPeers];

        void Coop16WorldBegin(){
            coop16CarCount=0;coop16CarsHeard=coop16FolkHeard=false;coop16FolkLocal=true;coop16PoliceFor=-1;
            coop16FarCars=coop16FarWant=coop16FarFolk=0;
            Array.Clear(coop16Folk,0,coop16Folk.Length);Array.Clear(coop16Heat,0,coop16Heat.Length);
            for(int i=0;i<FolkCapacity;i++){if(coop16FolkTracks[i]==null)coop16FolkTracks[i]=new Coop16Track();coop16FolkTracks[i].Clear();coop16Reported[i]=0;}
            coop16Asked=-1;
            coop28Hour=Valley.Hour;coop28Weather=weather;coop28Day=clearDay;coop28Rain=rain;
            coop28Chased=false;
            coop16ClockStamp=coop16CarsNewest=coop16FolkStamp=coop16PoliceStamp=-1;
        }
        // What was overtaken on the way is old news, and would make things flicker.
        static bool Coop16Overtaken(ref int newest,int stamp){
            if(newest>=0&&!Coop16Newer(stamp,newest))return true;
            newest=stamp;return false;
        }
        // A guest's mirrored streets are thrown away and filled again by the game itself.
        void Coop16WorldEnd(bool guest){
            Coop16ChaseOver();
            coop16Chasing=false;
            coop16PoliceFor=-1;coop16FarCars=coop16FarWant=coop16FarFolk=0;
            foreach(var t in coop16CarTracks.Values){t.Clear();coop16Spare.Push(t);}
            coop16CarTracks.Clear();
            if(!guest)return;
            // The sky and the hour were the host's: our own come back, and are what gets saved.
            Valley.RequestHour(coop28Hour,true);weather=coop28Weather;clearDay=coop28Day;rain=coop28Rain;LightingPreset();
            Coop28HoldDays();
            StreetSetStars(0);
            if(folkReady){FolkClear();folkPrefill=2;}
            if(trafficLive){traffic.Clear();TrafficReset();}
        }

        // Coming into another world's clock, or back out of it, is not a night gone by: no rent, takings,
        // dividends or new daily limit for it. Held a moment, until the new hour has arrived.
        float coop28Hour,coop28Rain,coop28HoldUntil;int coop28Weather;bool coop28Day,coop28Chased;
        internal bool Coop28Guest=>coop16Client;
        void Coop28HoldDays(){coop28HoldUntil=Time.unscaledTime+2;}
        void Coop28Days(){
            if(Time.unscaledTime>coop28HoldUntil)return;
            Homes16Host.Coop28ForgetHour();Shops15Host.Coop28ForgetHour();Side15Host.Coop28ForgetHour();Market15Host.Coop28ForgetHour();
        }
        // The host is in a friend's car, where no police run for themselves: a wanted guest is still chased.
        void Coop28ChaseWhileAboard(float dt){
            if(!coop16On||coop16Client)return;
            if(Coop16Police(dt))coop28Chased=true;
            else if(coop28Chased){coop28Chased=false;Street13PoliceClear();}
        }

        // ------------------------------------------------------------ where the players are
        // Squared distance from a point to the nearest player, this one included.
        float Coop16Nearest2(Vector2 p){
            float best=(p-player).sqrMagnitude;
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g.here&&g.heard)best=Mathf.Min(best,(p-g.map).sqrMagnitude);
            }
            return best;
        }
        bool Coop16Away(int id,out Vector2 map){
            var g=coop16Guests[id];map=g.map;
            return g.here&&g.heard&&id!=Coop16Me&&(g.map-player).sqrMagnitude>220*220;
        }

        // ------------------------------------------------------------ traffic, host
        // Streets round a guest who is far from the host get their own share of cars.
        void Coop16CountCars(){
            coop16FarWant=coop16FarCars=0;
            var mine=player;
            for(int id=1;id<coop16Guests.Length;id++){
                if(!Coop16Away(id,out var map))continue;
                bool shared=false;
                for(int j=1;j<id;j++)if(Coop16Away(j,out var other)&&(other-map).sqrMagnitude<200*200)shared=true;
                if(shared)continue;
                player=map;coop16FarWant+=DensityTarget();player=mine;
            }
            coop16FarWant=Mathf.Min(coop16FarWant,PoolCars-4-Mathf.Min(trafficTarget,LiveCars));
            coop16FarWant=Mathf.Max(0,coop16FarWant);
            foreach(var car in traffic)if((car.lane-player).sqrMagnitude>320*320)coop16FarCars++;
        }
        void Coop16SpawnAround(){
            var mine=player;
            for(int k=1;k<Net16Session.MaxPeers;k++){      // a server's players are 1 to 4
                int id=1+(coop16Turn++%(Net16Session.MaxPeers-1));
                if(!Coop16Away(id,out var map))continue;
                int near=0;
                foreach(var car in traffic)if((car.lane-map).sqrMagnitude<285*285)near++;
                player=map;
                try{
                    if(near<DensityTarget()&&traffic.Count<PoolCars-2){
                        int count=GatherSites(near<4?30:75,285);
                        for(int i=0;i<12;i++)if(TrySpawn(count,near<4))break;
                    }
                }finally{player=mine;}
                return;
            }
        }
        // The other players, to the host's cars.
        void Coop16Obstacles(Neighbor car,Vector2 lane,Vector2 dir,Overpasses.Deck level,ref float following,ref bool wait){
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(!g.here||!g.heard||(g.flags&F16Riding)!=0)continue;
                var rel=g.map-lane;
                float ahead=Vector2.Dot(rel,dir);
                if(ahead>0&&ahead<30&&Mathf.Abs(rel.x*dir.y-rel.y*dir.x)<1.85f){
                    bool cycling=Bike29Peer(g);
                    float lead=cycling?Mathf.Max(0,g.speed*Vector2.Dot(dir,Direction(g.heading))):0;
                    following=Mathf.Min(following,QueueSpeed(ahead+(cycling?-.9f:(g.flags&F16Walking)!=0?1.5f:0),lead));
                    if(ahead<9)wait=true;
                }
            }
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
        void Coop16SendCars(int id,Vector2 map){
            if(!trafficLive)return;
            var w=Coop16Begin16(C16Cars);
            w.I32(Coop16Stamp);
            int countAt=w.Length,n=0;w.Byte(0);
            // Append duties after the original records so either peer can opt out.
            bool roles=RoutineOn22;
            for(int i=0;i<traffic.Count&&n<Coop16CarsMost&&w.Length+n<1060;i++){
                var car=traffic[i];
                if((car.lane-map).sqrMagnitude>Coop16CarReach*Coop16CarReach)continue;
                bool thrown=car.crash8!=0&&!Life21Rests(car);
                int paint=car.color<0?3:car.color%12;      // a friend's car has a paint of its own, which the wire cannot say
                w.U16(car.uid&0xffff);w.Byte(car.type*16+paint);w.Byte((car.braking?1:0)|(thrown?2:0)|Flags22(car));
                // After the records: the round (bits 0-3), the horn and an empty driver's seat.
                carRoles22[n]=(byte)((roles?(int)car.duty22|(car.flash22?8:0):0)|(car.horn23.Active23(Valley.Time)?16:0)|(DriverOut23(car)?32:0));
                w.U16(car.road.id&0xffff);w.Byte(car.road.id>>16);
                if(thrown){
                    var pose=Crash8Pose(car);var at=pose.GetColumn(3);var turn=pose.rotation;
                    w.Fixed32(at.x,100);w.Fixed32(at.y,100);w.Fixed32(at.z,100);
                    w.Fixed16(turn.x,32000);w.Fixed16(turn.y,32000);w.Fixed16(turn.z,32000);w.Fixed16(turn.w,32000);
                }else{
                    w.Fixed32(car.lane.x,100);w.Fixed32(car.lane.y,100);
                    w.Fixed16(Coop16Wrap(Heading(car.forward)),10000);
                    w.Byte(Mathf.Clamp(Mathf.RoundToInt(car.speed*10),0,255));
                }
                n++;
            }
            w.Data[countAt]=(byte)n;
            w.Bytes(carRoles22,0,n);
            coop16.Send(id,w.Data,w.Length,false);
        }
        static float Coop16Wrap(float a)=>Mathf.Repeat(a+Mathf.PI,Mathf.PI*2)-Mathf.PI;
        void Coop16SendFolk(int id,Vector2 map){
            if(!folkReady)return;
            var w=Coop16Begin16(C16Folk);
            w.I32(Coop16Stamp);
            // Too far from the host for it to have streets there: the guest keeps their own.
            bool local=(map-player).sqrMagnitude>Coop16Full*Coop16Full;
            w.Bool(local);
            int countAt=w.Length,n=0;w.Byte(0);
            for(int ring=0;ring<2&&!local;ring++)for(int i=0;i<folks.Length&&n<Coop16FolkMost&&w.Length<1060;i++){
                var f=folks[i];
                if(!f.alive)continue;
                float d=(f.map-map).sqrMagnitude;
                if(ring==0?d>=45*45:d<45*45||d>Coop16FolkReach*Coop16FolkReach)continue;
                w.Byte(i);w.U16(f.id&0xffff);w.Byte(f.rig);w.Byte(f.look);w.Byte((int)f.state|(Rage27Pursuer(f.id)?Rage27Remote:0));w.Byte((int)f.act);
                w.Byte((f.jogger?1:0)|(f.rag!=null?2:0)|Rage27Pose(f.id,Life21Bits(f)));
                w.Fixed32(f.map.x,100);w.Fixed32(f.map.y,100);
                w.Fixed16(Coop16Wrap(f.heading),10000);
                w.Byte((int)(Mathf.Clamp01(f.pace)*255));w.Byte((int)(Mathf.Repeat(f.phase,1)*255));
                w.Byte(Mathf.Clamp(Mathf.RoundToInt(f.scale*100),0,255));w.Byte(Mathf.Clamp(Mathf.RoundToInt(f.wide*100),0,255));
                w.Fixed16(f.lift,100);
                w.U16(f.wear);w.Byte(f.coat);w.Byte(f.trim);
                n++;
            }
            w.Data[countAt]=(byte)n;
            coop16.Send(id,w.Data,w.Length,false);
        }
        void Coop16SendPolice(int id,Vector2 map){
            if(!street13On)return;
            var w=Coop16Begin16(C16Police);
            w.I32(Coop16Stamp);w.Byte(coop16Guests[id].stars);
            int mask=0;
            for(int i=0;i<Street13CopCount;i++){var c=street13Cops[i];if(c!=null&&c.on&&(c.map-map).sqrMagnitude<300*300)mask|=1<<i;}
            w.Byte(mask);
            for(int i=0;i<Street13CopCount;i++)if((mask>>i&1)!=0){
                var c=street13Cops[i];
                w.Fixed32(c.map.x,100);w.Fixed32(c.map.y,100);w.Fixed16(Coop16Wrap(Heading(c.forward)),10000);
            }
            int men=0;
            for(int i=0;i<Street13OfficerCount;i++){var o=street13Officers[i];if(o!=null&&o.on&&o.rag==null&&(o.map-map).sqrMagnitude<150*150)men|=1<<i;}
            w.Byte(men);
            for(int i=0;i<Street13OfficerCount;i++)if((men>>i&1)!=0){
                var o=street13Officers[i];
                w.Fixed32(o.map.x,100);w.Fixed32(o.map.y,100);w.Fixed16(Coop16Wrap(o.heading),10000);w.Byte(o.cop);
            }
            coop16.Send(id,w.Data,w.Length,false);
        }

        // ------------------------------------------------------------ hearing, guest
        void Coop16HearStart(Net16Reader r){
            float x=r.F32(-Coop16Edge,Coop16Edge),y=r.F32(-Coop16Edge,Coop16Edge),bearing=r.F32(-100,100);
            float hour=r.F32(0,24);int sky=r.Byte();float wet=r.F32(0,2);
            if(!r.Ok||sky>3)return;
            Valley.RequestHour(hour,true);weather=sky;rain=wet;LightingPreset();
            Coop28HoldDays();
            Tell("Street encounters happen to the host only. The clock and the sky are the host's: sleeping does not pass time for you.",9);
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
        void Coop16HearCars(Net16Reader r){
            int stamp=r.I32(),n=r.Byte();
            if(n>Coop16CarsMost){r.Ok=false;return;}
            if(Coop16Overtaken(ref coop16CarsNewest,stamp))return;
            double now=Coop16Now;
            int count=0;
            for(int i=0;i<n&&r.Ok;i++){
                var c=new Coop16Car();
                c.uid=r.U16();int look=r.Byte();c.type=look/16;c.color=look%16;c.flags=r.Byte();
                c.road=r.U16();c.road|=r.Byte()<<16;
                if((c.flags&2)!=0){
                    c.at=new Vector3(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));
                    c.turn=new Quaternion(r.Fixed16(32000),r.Fixed16(32000),r.Fixed16(32000),r.Fixed16(32000));
                    if(c.turn.x*c.turn.x+c.turn.y*c.turn.y+c.turn.z*c.turn.z+c.turn.w*c.turn.w<.5f)r.Ok=false;else c.turn.Normalize();
                }else{
                    float x=r.Fixed32(100,Coop16Edge),y=r.Fixed32(100,Coop16Edge);
                    c.at=new Vector3(x,0,y);c.yaw=r.Fixed16(10000);c.speed=r.Byte()*.1f;
                }
                if(!r.Ok||c.type>=Cars18.Loaded||c.color>=12||c.road>=data.roads.Length||data.roads[c.road].points.Length<2){r.Ok=false;return;}
                if((c.flags&2)==0){
                    if(!coop16CarTracks.TryGetValue(c.uid,out var track)){
                        coop16CarTracks[c.uid]=track=coop16Spare.Count>0?coop16Spare.Pop():new Coop16Track();
                    }
                    track.Add(stamp,now,c.at,c.yaw);
                }
                coop16Cars[count++]=c;
            }
            if(!r.Ok)return;
            if(r.Left==count)for(int i=0;i<count;i++)coop16Cars[i].duty=r.Byte();
            coop16CarCount=count;coop16CarStamp=stamp;coop16CarsHeard=true;
            if(coop16CarTracks.Count>count+24){
                coop16Gone.Clear();
                foreach(var pair in coop16CarTracks){
                    bool kept=false;
                    for(int i=0;i<count&&!kept;i++)kept=coop16Cars[i].uid==pair.Key;
                    if(!kept)coop16Gone.Add(pair.Key);
                }
                foreach(int uid in coop16Gone){var t=coop16CarTracks[uid];t.Clear();coop16Spare.Push(t);coop16CarTracks.Remove(uid);}
            }
        }
        // In place of the guest's own traffic tick.
        void Coop16MirrorCars(float dt){
            double now=Coop16Now;
            Array.Clear(coop16Used,0,coop16Used.Length);
            traffic.Clear();
            for(int i=0;i<coop16CarCount;i++){
                var s=coop16Cars[i];
                if((s.flags&2)!=0)continue;
                int slot=-1;
                for(int k=0;k<PoolCars&&slot<0;k++)if(!coop16Used[k]&&carPool[k].uid==s.uid)slot=k;
                bool fresh=slot<0;
                for(int k=0;k<PoolCars&&slot<0;k++){
                    if(coop16Used[k])continue;
                    bool wanted=false;
                    for(int j=0;j<coop16CarCount&&!wanted;j++)wanted=coop16Cars[j].uid==carPool[k].uid;
                    if(!wanted)slot=k;
                }
                if(slot<0)continue;
                coop16Used[slot]=true;
                var car=carPool[slot];
                if(fresh){car.Fresh();car.uid=s.uid;}
                if(!coop16CarTracks.TryGetValue(s.uid,out var track)||!track.Sample(now,out var p,out float yaw))continue;
                if((s.duty&16)!=0)car.horn23.Request23(Valley.Time,1);else car.horn23=default;
                car.away23=(s.duty&32)!=0?car.uid:0;
                car.type=s.type;car.color=s.color;car.road=data.roads[s.road];car.step=1;car.to=1;
                car.lane=new Vector2(p.x,p.z);car.position=car.lane;car.forward=Direction(yaw);
                car.deck=data.spans.ForRoad(car.lane,car.road.id);
                car.speed=car.startSpeed=s.speed;car.traveled+=s.speed*dt;car.braking=(s.flags&1)!=0;
                if(RoutineOn22)MirrorCar22(car,s.duty,fresh);
                Mirror22(car,s.flags,dt);
                if(car.crash8!=0)Crash8Release(car.crash8-1);      // a blow to it is not ours to play out
                traffic.Add(car);
            }
            // The car a friend fetches us in is ours alone: it is not in what the host sends.
            if(rideCar14!=null){
                if(traffic.Count>=PoolCars)traffic.RemoveAt(traffic.Count-1);
                int slot=traffic.Count;traffic.Add(rideCar14);
                rideCar14.startSpeed=rideCar14.speed;Trace14(rideCar14,slot);
                if(!Crash8Drive(rideCar14,dt))Drive14(rideCar14,slot,dt);
            }
            PublishCars();
            SubmitCars(dt);
            for(int i=0;i<coop16CarCount;i++){
                var s=coop16Cars[i];
                if(LooseService22(s.flags)||LooseCoach22(s))continue;
                if((s.flags&2)!=0)town.passing.Add(new Neighborhood.PassingCar{type=s.type,paint=s.color,pose=Matrix4x4.TRS(s.at,s.turn,Vector3.one)});
            }
            SolidStep(dt);
        }

        void Coop16HearFolk(Net16Reader r){
            int stamp=r.I32();bool local=r.Bool();int n=r.Byte();
            if(n>Coop16FolkMost){r.Ok=false;return;}
            if(Coop16Overtaken(ref coop16FolkStamp,stamp))return;
            int pursuer=-1;
            double now=Coop16Now;
            for(int i=0;i<FolkCapacity;i++)coop16Folk[i].on=false;
            for(int k=0;k<n&&r.Ok;k++){
                int slot=r.Byte();
                var p=new Coop16Person{on=true,id=r.U16(),rig=r.Byte(),look=r.Byte(),state=r.Byte(),act=r.Byte(),flags=r.Byte()};
                p.map=new Vector2(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));
                p.heading=r.Fixed16(10000);p.pace=r.Byte()/255f;p.phase=r.Byte()/255f;p.scale=r.Byte()*.01f;p.wide=r.Byte()*.01f;
                if((p.state&Rage27Remote)!=0){pursuer=p.id;p.state&=~Rage27Remote;}
                p.lift=r.Fixed16(100);p.wear=r.U16();p.coat=r.Byte();p.trim=r.Byte();
                if(!r.Ok||slot>=FolkCapacity||p.rig>=FolkLooks.Rigs||p.look>=FolkLooks.PerRig||p.state>(int)FolkState.Sitting||
                   p.act>(int)Doing.Bus){r.Ok=false;return;}
                coop16Folk[slot]=p;
                coop16FolkTracks[slot].Add(stamp,now,new Vector3(p.map.x,p.lift,p.map.y),p.heading);
            }
            if(!r.Ok)return;
            rage27Mirror=pursuer;coop16FolkHeard=true;coop16FolkLocal=local;coop16FolkLast=now;
        }
        // In place of the guest's own crowd. False: run the ordinary one.
        bool Coop16MirrorFolk(float dt){
            bool local=!coop16FolkHeard||coop16FolkLocal||Coop16Now-coop16FolkLast>3;
            if(local)return false;
            double now=Coop16Now;
            FolkCells(FolkEye,false);
            folkCentre=FolkEye;folkPrefill=0;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];var s=coop16Folk[i];
                if(f.alive&&(!s.on||f.id!=s.id||f.rig!=s.rig||f.look!=s.look)){FolkRemove(i);coop16Reported[i]=0;}
                if(!s.on)continue;
                if(!f.alive){
                    f.alive=true;folkAlive++;f.Rag10Fresh();f.id=s.id;f.rig=s.rig;f.look=s.look;f.near=-1;f.partner=-1;
                    f.lead=-1;f.leadId=0;f.group=0;f.beside=0;f.vel=default;coop16Reported[i]=0;
                }
                f.look2+=dt;
                f.jogger=(s.flags&1)!=0;f.scale=s.scale;f.wide=s.wide;f.wear=s.wear;f.coat=s.coat;f.trim=s.trim;
                Life21Hear(f,s.flags,dt,i);
                if(f.rag!=null){
                    var hips=f.rag.doll.now[0];f.map=new Vector2(hips.x,-hips.z);f.pace=0;
                    // Down here and not at the host: we did it, so tell them.
                    if((s.flags&2)==0&&coop16Reported[i]!=f.id){
                        coop16Reported[i]=f.id;
                        var w=Coop16Begin16(C16Punch);w.U16(f.id);Coop16Send(w);
                    }
                    continue;
                }
                f.state=(FolkState)s.state;f.act=(Doing)s.act;
                if(coop16FolkTracks[i].Sample(now,out var p,out float yaw)){
                    var map=new Vector2(p.x,p.z);
                    f.vel=dt>0?(map-f.map)/dt:default;
                    if(f.vel.sqrMagnitude>36)f.vel=default;
                    f.map=map;f.from=f.goal=map;f.lift=p.y;f.heading=f.want=yaw;
                }
                f.pace=s.pace;
                f.phase=Mathf.Abs(Mathf.DeltaAngle(f.phase*360,s.phase*360))>60?s.phase:Mathf.Repeat(f.phase+f.vel.magnitude*dt/(f.jogger?2.36f:1.5f),1);
                if((s.flags&2)!=0&&coop16Reported[i]!=f.id){
                    coop16Reported[i]=f.id;
                    Rag10Hit(i,Vector3.up,1.5f);
                }
            }
            Rag10Tick(dt);
            FolkPublish();
            return true;
        }
        void Coop16HearPolice(Net16Reader r){
            int stamp=r.I32(),stars=r.Byte(),mask=r.Byte();
            if(stars>5||mask>=1<<Street13CopCount){r.Ok=false;return;}
            if(Coop16Overtaken(ref coop16PoliceStamp,stamp))return;
            if(!street13On)return;
            for(int i=0;i<Street13CopCount;i++){
                var c=street13Cops[i];
                if((mask>>i&1)==0){if(c.on){c.on=false;c.go.SetActive(false);}continue;}
                var map=new Vector2(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));float yaw=r.Fixed16(10000);
                if(!r.Ok)return;
                if(c.on&&(map-c.map).sqrMagnitude<400){c.travel+=(map-c.map).magnitude;c.speed=(map-c.map).magnitude*10;}
                c.on=true;c.map=map;c.forward=Direction(yaw);
                Street13Place(c);
            }
            int men=r.Byte();
            if(men>=1<<Street13OfficerCount){r.Ok=false;return;}
            for(int i=0;i<Street13OfficerCount;i++){
                var o=street13Officers[i];
                if((men>>i&1)==0){if(o.on){o.on=false;o.rig.body.gameObject.SetActive(false);}continue;}
                var map=new Vector2(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));float yaw=r.Fixed16(10000);int cop=r.Byte();
                if(!r.Ok||cop>=Street13CopCount){r.Ok=false;return;}
                o.cop=cop;
                float moved=o.on?Mathf.Min(2,(map-o.map).magnitude):0;
                if(!o.on){o.on=true;o.rig.body.gameObject.SetActive(true);o.rag=null;o.phase=o.clock=0;}
                o.map=map;o.heading=yaw;o.clock+=.1f;
                Street13Stand(o,moved);
            }
            if(Coop16Now-coop16ClearedAt>1.5&&street13Outcome==0){street13Stars=stars;if(stars>street13Heat||stars==0)street13Heat=stars;}
        }

        // ------------------------------------------------------------ crimes and wanted
        // True when the crime was passed on instead of counted here.
        bool Coop16Crime(float weight,float least,int victim){
            if(!coop16On)return false;
            if(coop16Client){
                var w=Coop16Begin16(C16Crime);w.F32(weight);w.F32(least);Coop16Send(w);
                return true;
            }
            var at=coop16PoliceFor>0?coop16Guests[coop16PoliceFor].map:player;
            var mine=player;player=at;
            bool seen=street13Outcome==0&&Street13Witnessed(at,victim);
            player=mine;
            if(seen)Coop16Raise(at,weight,least);
            return true;
        }
        // Everybody within 150 m of a crime is wanted for it.
        void Coop16Raise(Vector2 at,float weight,float least){
            if(!coop16ServerOn&&(player-at).sqrMagnitude<Coop16Shared*Coop16Shared&&coop16PoliceFor<=0){
                street13Heat=Mathf.Min(5.5f,Mathf.Max(street13Heat+weight,least));
                int stars=Mathf.Min(5,Mathf.FloorToInt(street13Heat));
                street13Hidden=0;street13Changed=false;
                if(stars>street13Stars){if(street13Stars==0){street13LastSeen=player;street13Searching=false;}street13Stars=stars;}
            }
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(!g.here||!g.heard||(g.map-at).sqrMagnitude>=Coop16Shared*Coop16Shared)continue;
                coop16Heat[id]=Mathf.Min(5.5f,Mathf.Max(coop16Heat[id]+weight,least));
                g.stars=Mathf.Max(g.stars,Mathf.Min(5,Mathf.FloorToInt(coop16Heat[id])));
            }
        }
        void Coop16Cleared(){
            if(!coop16On||!coop16Client)return;
            coop16ClearedAt=Coop16Now;
            Coop16Send(Coop16Begin16(C16Outcome));
        }
        // Nobody runs a pursuit at no stars, so what a guest's chase left out is taken away here.
        void Coop16ChaseOver(){
            if(!coop16Chasing||street13Stars!=0)return;
            coop16Chasing=false;Street13PoliceClear();
        }
        // The one police force goes after whoever is wanted most. True when it has been run here.
        bool Coop16Police(float dt){
            if(!coop16On||coop16PoliceFor>=0)return false;
            if(coop16Client){Street13PoliceSubmit();return true;}
            // Riding with a friend, the host's own stars wait; a host indoors does not outrank a guest.
            int best=0,most=aboard14||rooms19Room!=null?0:street13Stars;
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g.stars==0)coop16Heat[id]=0;
                if(g.here&&g.heard&&g.stars>most&&(g.flags&F16Indoors)==0){most=g.stars;best=id;}
            }
            // Nobody left to chase (knocked out, gone, or indoors): the force does not stay standing in the town.
            if(best==0){Coop16ChaseOver();return false;}
            coop16Chasing=true;
            var target=coop16Guests[best];
            var keepMap=player;float keepHeading=heading,keepSpeed=speed,keepHeat=street13Heat;bool keepWalking=walking;int keepStars=street13Stars;
            string keepToast=toast;float keepUntil=toastUntil;
            coop16PoliceFor=best;
            player=target.map;heading=target.heading;speed=target.speed;walking=(target.flags&F16Walking)!=0;
            street13Stars=target.stars;street13Heat=coop16Heat[best];
            if((street13LastSeen-player).sqrMagnitude>300*300)street13LastSeen=player;
            try{Street13PoliceTick(dt);}
            finally{
                // Lost them: the pursuit cleared the stars.
                if(street13Stars==0){target.stars=0;coop16Heat[best]=0;}
                player=keepMap;heading=keepHeading;speed=keepSpeed;walking=keepWalking;street13Stars=keepStars;street13Heat=keepHeat;
                toast=keepToast;toastUntil=keepUntil;
                coop16PoliceFor=-1;
            }
            return true;
        }
        bool Coop16GuestWanted(){
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g.here&&g.heard&&g.stars>0&&(g.flags&F16Indoors)==0)return true;
            }
            return false;
        }
        // Harm meant for the guest the police are after.
        bool Coop16Harm(float amount){
            if(coop16PoliceFor<=0)return false;
            var w=Coop16Begin16(C16Hurt);w.F32(amount);coop16.Send(coop16PoliceFor,w.Data,w.Length,true);
            return true;
        }
        bool Coop16Arrested(int outcome){
            if(coop16PoliceFor<=0||outcome!=2)return false;
            var g=coop16Guests[coop16PoliceFor];
            var w=Coop16Begin16(C16Arrest);coop16.Send(coop16PoliceFor,w.Data,w.Length,true);
            g.stars=0;coop16Heat[coop16PoliceFor]=0;Street13PoliceClear();
            return true;
        }
        void Coop16HearCrime(int from,Net16Reader r){
            float weight=r.F32(0,6),least=r.F32(0,6);
            var g=coop16Guests[from];
            if(r.Ok&&g.here&&g.heard)Coop16Raise(g.map,weight,least);
        }

        // ------------------------------------------------------------ what a guest does to the world
        void Coop16HearPunch(int from,Net16Reader r){
            int id=r.U16();var g=coop16Guests[from];
            if(!r.Ok||!folkReady||!g.heard)return;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||(f.id&0xffff)!=id||f.rag!=null||(f.map-g.map).sqrMagnitude>10*10)continue;
                var push=f.map-g.map;push=push.sqrMagnitude>.01f?push.normalized:Direction(g.heading);
                Rag10Hit(i,new Vector3(push.x,0,-push.y)*3,3);
                return;
            }
        }
        // A guest takes a car out of the traffic only once the host says it may.
        int coop16Asked=-1;Vector2 coop16AskedAt;float coop16AskedFacing;Overpasses.Deck coop16AskedDeck;int coop16AskedType,coop16AskedPaint;
        // True: the host has been asked. False: take it here and now.
        bool Coop16AskCar(Neighbor c){
            if(!coop16On||!coop16Client||!coop16CarsHeard)return false;
            if(coop16Asked>=0)return true;
            coop16Asked=c.uid&0xffff;coop16AskedAt=c.lane;coop16AskedFacing=Heading(c.forward);
            coop16AskedDeck=c.deck;coop16AskedType=c.type;coop16AskedPaint=c.color;
            var w=Coop16Begin16(C16TookCar);w.U16(coop16Asked);Coop16Send(w);
            return true;
        }
        void Coop16HearTaken(Net16Reader r){
            int uid=r.U16();bool yes=r.Bool();
            if(!r.Ok||uid!=coop16Asked)return;
            coop16Asked=-1;
            if(!yes){Tell("It got away",2);return;}
            for(int i=traffic.Count-1;i>=0;i--)if((traffic[i].uid&0xffff)==uid)Coop16RemoveCar(i);
            for(int i=0;i<coop16CarCount;i++)if(coop16Cars[i].uid==uid){coop16Cars[i]=coop16Cars[--coop16CarCount];break;}
            if(!Feet13||Move10Limp||street13Outcome!=0)return;
            var at=coop16AskedAt;var side=Direction(coop16AskedFacing+Mathf.PI*.5f);
            Street13Enter(at,coop16AskedFacing,coop16AskedDeck,coop16AskedType,coop16AskedPaint);
            if(Life21Mirroring)street13LastDriver=-1;else{Street13Driver(at-side*1.9f,at);Drivers23Match(uid);}
            Street13Crime(Street13HeatTake,1,street13LastDriver);
            Tell("You took the car",2.5f);
            Physics.SyncTransforms();
        }
        void Coop16RemoveCar(int i){
            var c=traffic[i];
            if(c.crash8!=0)Crash8Release(c.crash8-1);
            for(int k=0;k<SolidCount;k++)if(solids[k]!=null&&solids[k].car==c){solids[k].car=null;solids[k].go.SetActive(false);}
            traffic.RemoveAt(i);
        }
        void Coop16HearTook(int from,Net16Reader r){
            int uid=r.U16();var g=coop16Guests[from];
            if(!r.Ok)return;
            bool yes=false;
            for(int i=0;g.heard&&!yes&&i<traffic.Count;i++){
                var car=traffic[i];
                if((car.uid&0xffff)!=uid||car.ride14||(car.lane-g.map).sqrMagnitude>12*12)continue;     // the host's friend is not for taking
                var side=Direction(Heading(car.forward)+Mathf.PI*.5f)*1.9f;
                bool own21=Life21Owner(car,true);
                Coop16RemoveCar(i);
                if(!own21&&!DriverOut23(car)){Street13Driver(car.lane-side,car.lane);Drivers23Match(car.uid);}
                yes=true;
            }
            var w=Coop16Begin16(C16TookCar);w.U16(uid);w.Bool(yes);coop16.Send(from,w.Data,w.Length,true);
        }
        // A parked car from the map is gone for everybody.
        void Coop16TookMap(Vector3 where){
            if(!coop16On)return;
            var p=new Vector2(where.x,-where.z);
            coop16MapCars[Coop16CarKey(p)]=p;
            var w=Coop16Begin16(C16MapCar);w.U16(1);w.Fixed32(p.x,100);w.Fixed32(p.y,100);Coop16Send(w);
        }
        // One entry to a square metre: cars stand further apart, and nobody can make the set grow past the town.
        static Vector2Int Coop16CarKey(Vector2 p)=>new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y));
        const int Coop16Chunk=512;
        // All of them, for somebody joining.
        void Coop16SendMapCars(int to){
            int left=coop16MapCars.Count,room=0;Net16Writer w=null;
            foreach(var p in coop16MapCars.Values){
                if(room==0){room=Mathf.Min(left,Coop16Chunk);left-=room;w=Coop16Begin16(C16MapCar);w.U16(room);}
                w.Fixed32(p.x,100);w.Fixed32(p.y,100);
                if(--room==0)coop16.Send(to,w.Data,w.Length,true);
            }
        }
        void Coop16HearMapCar(int from,Net16Reader r){
            int n=r.U16();
            if(!r.Ok||n<1||n>(coop16Client?Coop16Chunk:1)){r.Ok=false;return;}
            for(int i=0;i<n;i++){
                var p=new Vector2(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));
                if(!r.Ok)return;
                if(!coop16Client){
                    if((coop16Guests[from].map-p).sqrMagnitude>15*15)return;
                    if(Coop16MayPassOn(from,false)){var w=Coop16Begin16(C16MapCar);w.U16(1);w.Fixed32(p.x,100);w.Fixed32(p.y,100);coop16.SendAll(w.Data,w.Length,true,from);}
                }
                coop16MapCars[Coop16CarKey(p)]=p;
                Coop16DropMapCar(p);
            }
        }
        void Coop16DropMapCar(Vector2 p){
            town.Coop16Gone(p);             // for a block that is not loaded yet
            float gap=2.5f;
            if(town.Street13MapCar(p,Valley.CarLength,Valley.CarWidth,ref gap,out _,out _,out var pose))town.Street13RemoveMapCar(pose);
        }

        // ------------------------------------------------------------ broken lamps, signs, meters and hydrants
        // One thing broken: where, what and how fast it was hit. The host passes a guest's on to the others.
        Net16Writer Coop16Write30(Vector2 map,Solid8Source source,Vector2 velocity){
            var w=Coop16Begin16(C16Broke30);
            w.Fixed32(map.x,100);w.Fixed32(map.y,100);w.Byte((int)source);
            w.Byte(Mathf.Clamp(Mathf.RoundToInt(velocity.x)+128,0,255));w.Byte(Mathf.Clamp(Mathf.RoundToInt(velocity.y)+128,0,255));
            return w;
        }
        void Coop16Broke30(Vector2 map,Solid8Source source,Vector2 velocity){
            if(coop16On)Coop16Send(Coop16Write30(map,source,velocity));
        }
        // Everything that lies broken, for somebody joining.
        void Coop16SendBroke30(int to){
            foreach(var g in gone30){var w=Coop16Write30(g.map,g.source,default);coop16.Send(to,w.Data,w.Length,true);}
        }
        void Coop16HearBroke30(int from,Net16Reader r){
            var map=new Vector2(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));
            var source=(Solid8Source)r.Byte();
            var velocity=new Vector2(r.Byte()-128,r.Byte()-128);
            if(!r.Ok||source!=Solid8Source.Pole&&source!=Solid8Source.Post&&source!=Solid8Source.Prop){r.Ok=false;return;}
            if(!coop16Client){
                if((coop16Guests[from].map-map).sqrMagnitude>25*25)return;
                if(Coop16MayPassOn(from,false)){var w=Coop16Write30(map,source,velocity);coop16.SendAll(w.Data,w.Length,true,from);}
            }
            if(solid8==null)return;
            Solid8Shape shape=null;
            int n=solid8.Query(map,.5f,solid8Found);
            for(int i=0;i<n;i++){
                var s=solid8Found[i];
                if(s.give!=Give30None&&s.source==source&&(s.c-map).sqrMagnitude<.04f){shape=s;break;}
            }
            // Where we have no shape it is only remembered, and left out when its cell is made.
            if(shape!=null)Break30(shape.c,source,shape,velocity,false);
            else if(solid8.broken.Add(Key30(map,source))){
                var cell=WorldData.Cell(map);
                gone30.Add(new Gone30{map=map,key=Key30(map,source),cell=cell,source=source,foot=data.World(map)});
                // A lamp post we can see but have no shape for yet still goes, and its light with it.
                var posts=source==Solid8Source.Pole?town.Posts30At(cell):null;
                if(posts!=null)foreach(var p in posts)if((p.map-map).sqrMagnitude<.04f){if(p.body)Destroy(p.body);Dark30(p.head);}
                if(source==Solid8Source.Pole)town.Lot30Redraw(Lots10.At(map));
            }
        }

        // ------------------------------------------------------------ people, host
        void Coop16FolkAround(){
            coop16FarFolk=0;
            foreach(var f in folks)if(f.alive&&(f.map-folkCentre).sqrMagnitude>FolkRetire*FolkRetire)coop16FarFolk++;
            for(int id=1;id<coop16Guests.Length;id++){
                if(!Coop16Away(id,out var map)||(map-player).sqrMagnitude>Coop16Full*Coop16Full)continue;
                FolkCells(map,false);
                int near=0;
                foreach(var f in folks)if(f.alive&&(f.map-map).sqrMagnitude<90*90)near++;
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
