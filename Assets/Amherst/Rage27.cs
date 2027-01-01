using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // C# binds the instance method from Guns27Armed when the packages are joined.
    // The standalone build has no armed response.
    internal static class Rage27Unarmed
    {
        internal static bool Guns27Draws(this Homecoming game,int slot)=>false;
    }

    public sealed partial class Homecoming
    {
        const float Rage27Contact=.09f,Rage27Impact=3,Rage27Window=12,Rage27Away=25,
            Rage27Stop=1,Rage27Near=12,Rage27Stay=3,Rage27Odds=.15f,Rage27Cooldown=240,
            Rage27Limit=90,Rage27Range=220,Rage27Blind=20,Rage27Scan=.2f,Rage27Open=28,
            Rage27Ratio=1.15f,Rage27Average=3,Rage27Minimum=8,Rage27Maximum=32,
            Rage27Horn=5,Rage27Brake=20,Rage27Nudge=4,Rage27Bump=.75f,Rage27Aligned=.94f,
            Rage27Buffer=2,Rage27Gap=7,Rage27Side=1.6f,Rage27Exit=14,Rage27Park=.25f,
            Rage27Foot=40,Rage27Run=4.4f,Rage27Walk=1.65f,Rage27Door=.65f,
            Rage27Knock=8,Rage27Beat=1.7f,Rage27Still=.1f,Rage27ExitSide=1.94f,
            Rage27Hand=.75f,Rage27Radius=.35f,Rage27Turn=8,Rage27Wait=.8f,
            Rage27Look=1.4f,Rage27Margin=.65f,Rage27Step=1,Rage27Short=.01f;
        const byte Rage27Held=3; // Reserved traffic car. Life21 owns 1 (pair) and 2 (abandoned).
        const int Rage27Remote=128,Rage27Swing=64,Rage27HornTaps=2;
        const string Rage27SerialKey="rage27.v1.crashes",Rage27ReadyKey="rage27.v1.cooldown";
        const float Rage27FootLimit=25,Rage27Stall=5,Rage27ContactAge=1;
        const float Rage27Predict=.5f,Rage27Yield=1.4f,Rage27StandBack=1,Rage27HeadingBias=7;
        const float Rage27GuestLength=4.3f,Rage27GuestWidth=1.93f;
        enum Rage27Stage { Idle, Chase, Door, Fight, Back, Left, Argument440 }        // Left: the car stands without its driver
        struct Rage27Crash {
            public Neighbor car;
            public int uid;
            internal Response440 response440;
            public Coop16Guest guest;
            public float age,stopped;
        }
        readonly Rage27Crash[] rage27Hits=new Rage27Crash[PoolCars];
        readonly RouteWork rage27Route=new RouteWork();
        readonly Street13Cop rage27Pilot=new Street13Cop(); // steering data only, never a police car
        int rage27Count,rage27Serial,rage27Uid,rage27Slot=-1,rage27Id;
        Neighbor rage27Car;
        Coop16Guest rage27Guest;
        int rage27Peer,rage27Mirror=-1;
        Vector2 Rage27Target=>target440?.lane??rage27Guest?.map??player;
        float Rage27Velocity=>target440?.speed??rage27Guest?.speed??speed;
        bool Rage27Feet=>target440==null&&(rage27Guest==null?Feet13:(rage27Guest.flags&F16Walking)!=0);
        bool Rage27Down=>rage27Guest==null?street13Outcome==1||street13Health<=0:(rage27Guest.flags&F16Down)!=0;
        Rage27Stage rage27Stage;
        Vector2 rage27SeenAt;
        float rage27WalkTime,rage27Blocked;
        float rage27Ready,rage27Time,rage27Lost,rage27Scan,rage27Pace,rage27Horn,rage27Knock,rage27Beat;
        bool rage27Sight,rage27Nudged,rage27Handled;
        string rage27Line;
        void Rage27Load(Valley.Store store){
            Rage27Reset();
            rage27Serial=store.GetInt(Rage27SerialKey);
            rage27Ready=Valley.Time+Mathf.Clamp(store.GetFloat(Rage27ReadyKey),0,Rage27Cooldown);
        }
        void Rage27Save(Valley.Store store){
            if(coop16Client)return;
            store.SetInt(Rage27SerialKey,rage27Serial);
            store.SetFloat(Rage27ReadyKey,Mathf.Max(0,rage27Ready-Valley.Time));
        }
        partial void Rage27ProbeBegin();
        partial void Rage27Force(ref bool chase);
        partial void Rage27Measure(bool begin);
        internal partial void Rage27Attack(int slot,ref bool handled);
        internal partial void Rage27Attack(int slot,ref bool handled){
            if(!handled)handled=this.Guns27Draws(slot);
        }
        bool Rage27Driver(int id)=>rage27Slot>=0&&rage27Id==id;
        internal bool Rage27Pursuer(int folkId)=>coop16Client?Life21Mirroring&&rage27Mirror==folkId:
            Rage27Driver(folkId)&&rage27Stage!=Rage27Stage.Back;
        // A mirrored attacker takes the same punch message as any other guest victim.
        // Wait for the host's ragdoll snapshot rather than starting a second fight.
        bool Rage27ReportHit(Folk f,int how,Vector2 dir){
            if(!coop16Client||!Rage27Pursuer(f.id)||!Coop29ReportFolk(f,how,dir,0))return false;
            Street13Thump(f.map,how);return true;
        }
        void Rage27Blow(){
            var w=Coop16Begin16(C16Hurt);w.F32(Street13FighterPunch);
            coop16.Send(rage27Peer,w.Data,w.Length,true);
        }
        int Rage27Pose(int id,int flags){
            if(!Rage27Pursuer(id))return flags;
            foreach(var p in street13People)if(p.id==id&&p.mode==3&&p.swing>0)return flags|Rage27Swing;
            return flags;
        }
        bool Rage27Driving(Neighbor c)=>!coop16Client&&(c==rage27Car&&c.uid==rage27Uid||
            c==target440&&c.uid==targetId440&&rage27Stage==Rage27Stage.Argument440);
        bool Rage27Busy(Coop16Guest guest)=>!street13On||coop16Client||SceneBusy440||
            NearOdd84(guest?.map??player)||(guest==null?SceneLive46||Life21Dedicated||aboard14||Coop16Riding||Lake27Mounted||street13Outcome!=0||
                street13Stars!=0||RaceBusy23||Side15Host.Events16SideBusy:
                !coop16On||!guest.here||!guest.heard||guest.stars!=0||guest.loan>=0||guest.race>=0||
                (guest.flags&(F16Triumph|F16Riding|F16Down|Rage27Occupied))!=0);
        bool Coop29RoadGuest(Coop16Guest guest){
            int seat=System.Array.IndexOf(coop16Guests,guest);
            return seat>0&&Coop29Keeper(seat)==255;
        }
        static bool Rage27Eligible(Neighbor c)=>!c.gone&&!c.ride14&&c.bus30Leg<0&&c.duty22==Duty22.None&&
            c.manners22.job==Job22.Car&&c.type!=Cars18.Police&&c.type!=Cars18.Ambulance&&(c.type<Cars18.WhiteSedan||c.type>=Cars18.Juniper124);
        static bool Rage27Draw(int uid,int number,float temper=1,bool impact=true)=>
            Valley.Hash01(uid,number)<temper*(impact?Rage27Odds:.08f);

        // Crash8 converts a lane car to a loose body several steps BEFORE a possible
        // impact. Wait for contact with that body so a last-second miss never counts.
        void Rage27ContactBody(Rigidbody body,float closing,float into){
            if(body==null)return;
            if(coop16Client){
                foreach(var box in solids){
                    if(box==null||box.body!=body||box.car==null||box.car.uid!=box.uid)continue;
                    Coop29Push(box.car,closing,into);
                    break;
                }
                return;
            }
            if(rage27Car!=null){
                foreach(var box in solids)if(box!=null&&box.body==body&&box.car==rage27Car)rage27Nudged=true;
                return;
            }
            if(closing<Rage27Impact||into<=0)return;
            foreach(var loose in crash8Cars){
                if(loose==null||!loose.active||loose.body!=body||loose.wreck||loose.age>Rage27ContactAge||
                    loose.car==null||loose.car.uid!=loose.uid)continue;
                Rage27Hit(loose.car,closing,into);return;
            }
        }
        // Remember each car once, including in a pile-up. Never roll again on a later tick.
        void Rage27Hit(Neighbor c,float closing,float into,int peer=0){
            var guest=peer>0?coop16Guests[peer]:null;
            string refused=closing<Rage27Impact?"closing speed":into<=0?"moving away":
                guest==null&&(walking||cruise)?"not driving":rage27Car!=null?"pursuit active":
                Valley.Time<rage27Ready?"cooldown":Rage27Busy(guest)?"busy":!Rage27Eligible(c)?"ineligible":
                DriverOut23(c)?"empty":c.life21!=0?"reserved":rage27Count==rage27Hits.Length?"full":null;
            for(int i=0;refused==null&&i<rage27Count;i++)if(rage27Hits[i].uid==c.uid)refused="duplicate";
            if(refused!=null){
#if AMHERST_TESTS
                if(checkingPair440&&guest!=null)Refused440(c,guest,refused,closing,into);
#endif
                return;
            }
            int number=++rage27Serial;
            if(c.driver.waiting!=null)number=Key440(c.driver.waiting)^44039;
            rage27Hits[rage27Count++]=new Rage27Crash{car=c,uid=c.uid,guest=guest,
                response440=Reaction440(c,number,true)};
#if AMHERST_TESTS
            if(checkingPair440&&guest!=null)
                Debug.Log($"AMHERST rules440Pair response={rage27Hits[rage27Count-1].response440} driver={c.uid} seat={peer} closing={closing:F2} into={into:F2}");
#endif
        }
        void Rage27Watch(float dt){
            for(int i=rage27Count-1;i>=0;i--){
                ref var h=ref rage27Hits[i];
                var c=h.car;
                if(!Rage27Busy(h.guest)&&(h.age+=dt)<=Rage27Window&&Life21Valid(c,h.uid)&&Rage27Eligible(c)&&
                    c.life21==0&&!DriverOut23(c)&&Life21Loose(c)?.wreck!=true){
                    var guest=h.guest;
                    float d=((guest?.map??player)-c.lane).magnitude;
                    bool foot=guest==null?walking:(guest.flags&F16Walking)!=0;
                    h.stopped=d<=Rage27Near&&(foot||Mathf.Abs(guest?.speed??speed)<Rage27Stop)?h.stopped+dt:0;
                    if(h.stopped<Rage27Stay){
                        if(d<=Rage27Away)continue;
                        bool chase=h.response440==Response440.Chase;
                        Rage27Force(ref chase);
                        if(d<=Rage27Range&&(chase||h.response440==Response440.Follow)){
                            Begin440(c,null,guest,!chase);return;
                        }
                    }
                }
                h=rage27Hits[--rage27Count];
            }
        }
        void Rage27Tick(float dt){
            if(rage27Count==0&&rage27Car==null)return;
            Rage27Measure(true);
            try{
                if(rage27Car==null){Rage27Watch(dt);return;}
                var c=rage27Car;
                if(coop16Client||!Life21Valid(c,rage27Uid)||!Rage27Eligible(c)){
                    Rage27Finish(false);return;
                }
                if(target440!=null){
                    if(PairBusy440(c,target440)){Rage27Finish(true);return;}
                    if(rage27Stage==Rage27Stage.Argument440){Talk440(dt);return;}
                    if(!Ready440(target440)){
                        if(rage27Car!=null&&(rage27Time+=dt)>30)Rage27Finish(true);
                        return;
                    }
                }else if(SceneBusy440||Rage27Down||rage27Guest!=null&&
                    (!coop16On||!rage27Guest.here||!rage27Guest.heard||coop16Guests[rage27Peer]!=rage27Guest)){
                    Rage27Finish(true);return;
                }
                if(rage27Stage!=Rage27Stage.Chase){Rage27Outside(c,dt);return;}
                float d=(Rage27Target-c.lane).magnitude;
                if((rage27Scan-=dt)<=0){
                    rage27Scan=Rage27Scan;
                    rage27Sight=Street13Line(c.lane,Rage27Target);
                }
                rage27Lost=rage27Sight?0:rage27Lost+dt;
                rage27Time+=dt;
                float limit=following440?9:target440!=null?30:Rage27Limit;
                if(target440==null&&Rage27Busy(rage27Guest)||rage27Time>=limit||d>Rage27Range||rage27Lost>=Rage27Blind){
                    Rage27Finish(true);return;
                }
                // The solver keeps the car until it settles. Never drive a wreck or teleport it to its old lane.
                if(c.crash8!=0){
                    if(c.life21==Rage27Held){Rage27Rejoin(c);c.life21=0;}
                    var loose=Life21Loose(c);
                    if(loose==null||loose.wreck){Rage27Finish(false);return;}
                    if(loose.still<Rage27Wait)return;
                    if(!Crash8CanDrive(loose)){Rage27Finish(false);return;}
                    c.lane=c.at18=SolidMap(loose.body.position);
                    c.forward=c.facing18=SolidMap(loose.body.rotation*Vector3.forward).normalized;
                    rage27Pilot.steer79=default;
                    Crash8Release(c.crash8-1);
                }
                c.life21=Rage27Held;
                if((rage27Horn-=dt)<=0){Sound(c,Rage27HornTaps,1);rage27Horn=Rage27Horn;}
                rage27Pace=Mathf.Lerp(rage27Pace,Mathf.Abs(Rage27Velocity),dt/Rage27Average);
                if(rage27Sight)rage27SeenAt=Rage27Target;
                var pilot=rage27Pilot;
                pilot.map=c.lane;pilot.forward=c.Facing;pilot.speed=c.speed;pilot.travel=c.traveled;
                bool planned=false;
                Street13Drive(pilot,Collide16Movers,dt,ref planned,c);
                if(rage27Sight&&d<=Rage27Exit&&Mathf.Abs(c.speed)<=Rage27Park&&(Rage27Feet||Mathf.Abs(Rage27Velocity)<Rage27Stop))
                {
                    if(following440)Rage27Finish(true);
                    else if(target440!=null)Argue440(c);
                    else Rage27StepOut(c);
                }
            }finally{Rage27Measure(false);}
        }

        float Rage27Speed(Neighbor c,float d,bool direct,ref Vector2 target){
            float want=Mathf.Clamp(rage27Pace*Rage27Ratio,Rage27Minimum,Rage27Maximum);
            if(!direct&&(rage27Pilot.route==null||rage27Pilot.next>=rage27Pilot.route.Count)){
                // The old destination may be a block behind by now. Replan before cutting across.
                rage27Pilot.repath=Mathf.Min(rage27Pilot.repath,Rage27Wait);
                return 0;
            }
            if(direct){
                if(Rage27Feet||Mathf.Abs(Rage27Velocity)<Rage27Stop){
                    target+=Life21Right(c.forward)*Rage27Side;
                    want=Mathf.Min(want,Mathf.Max(0,d-Rage27Gap));
                }else if(d<Rage27Exit){
                    want=Mathf.Min(want,Mathf.Max(0,Rage27Velocity)+Rage27Nudge);
                }
            }
            if(Collide16Live&&want>0)
                Collide16Steer(Collide16Movers,c.lane,c.forward,c.speed,BodyLength(c),BodyWidth(c),false,Rage27Brake,ref want,ref target);
            return want;
        }
        void Rage27Advance(Neighbor c,float dt,Vector2 target,float want){
            var pilot=rage27Pilot;
            var dir=pilot.forward;
            float pace=want,half=BodyLength(c)*.5f,width=BodyWidth(c)*.5f;
            var right=Life21Right(dir);
            // Only the first approach squarely behind a rolling car may touch its bumper.
            SolidShell();
            var noseDir=target440?.Facing??(rage27Guest==null?shellForward:Direction(rage27Guest.heading));
            float gap=BoxGap(c.lane,dir,half*2,width*2,target440?.lane??rage27Guest?.map??shellMap,noseDir,
                target440!=null?BodyLength(target440):rage27Guest==null?shellLength:Rage27GuestLength,
                target440!=null?BodyWidth(target440):rage27Guest==null?shellWidth:Rage27GuestWidth,out var normal);
            if(gap<Rage27Exit&&Vector2.Dot(normal,dir)>0){
                bool rear=!Rage27Feet&&Rage27Velocity>Rage27Stop&&Vector2.Dot(dir,noseDir)>Rage27Aligned&&
                    Vector2.Dot(normal,noseDir)>Rage27Aligned;
                bool tap=rear&&!following440&&target440==null&&!rage27Nudged;
                float lead=rear?Rage27Velocity:0;
                float allowance=tap?Mathf.Min(Rage27Nudge,Mathf.Max(Rage27Bump,gap)):gap-Rage27Buffer;
                pace=Mathf.Min(pace,Mathf.Max(0,lead+allowance));
                if(tap&&gap<=0)rage27Nudged=true;
            }
            if(Feet13)Rage27BrakeFor(player,c.lane,dir,right,half,width,ref pace);
            if(coop16On)foreach(var guest in coop16Guests)
                if(guest!=null&&guest.here&&guest.heard&&(guest.flags&F16Walking)!=0)
                    Rage27BrakeFor(guest.map,c.lane,dir,right,half,width,ref pace);
            for(int i=0;i<Valley.WalkerCount;i++){
                ref var walker=ref Valley.Walkers[i];
                Rage27BrakeFor(walker.map,c.lane,dir,right,half,width,ref pace);
                if(walker.vel!=default)Rage27BrakeFor(walker.map+walker.vel*Rage27Predict,c.lane,dir,right,half,width,ref pace);
            }
            c.driver.rolls71=false;
            var bar=data.controls.Ahead440(c.lane,dir,half,width,previous:c.driver.waiting);
            float signal=c.driver.Limit440(bar,c.lane,dir,half,width,Mathf.Abs(c.speed),town.RoadTime,dt,
                bar!=null&&Crossing440(bar,c),false,false);
            var steer=pilot.steer79;
            Pursue79(pilot,Collide16Movers,target,Mathf.Min(pace,signal),dt,c);
            if(c.driver.held440&&bar.Gap440(pilot.map,pilot.forward,half,width)<0||
               !PedestrianClear440(c.lane,pilot.map,pilot.forward,half,width)){
                pilot.steer79=steer;pilot.map=c.lane;pilot.forward=dir;pilot.travel=c.traveled;pilot.speed=0;
            }
            c.braking=pilot.speed<c.speed;c.speed=pilot.speed;c.forward=c.facing18=pilot.forward;
            c.lane=c.at18=pilot.map;c.traveled=pilot.travel;c.steer79=pilot.steer79;
        }
        static void Rage27BrakeFor(Vector2 at,Vector2 map,Vector2 dir,Vector2 right,float half,float width,ref float pace){
            var rel=at-map;
            float front=Vector2.Dot(rel,dir);
            if(front<=0||Mathf.Abs(Vector2.Dot(rel,right))>width+Rage27Margin)return;
            pace=Mathf.Min(pace,Mathf.Max(0,(front-half-Rage27Look)*Rage27Yield));
        }

        static Vector2 Rage27Seat(Neighbor c)=>c.lane-Life21Right(c.forward)*(BodyWidth(c)*.5f+Rage27Door);
        void Rage27StepOut(Neighbor c){
            if(!folkReady||rage27Guest==null&&Board18Busy||rage27Guest!=null&&!Coop29RoadGuest(rage27Guest))return;
            var door=Rage27Seat(c);
            if(town.Blocked(door,Rage27Radius)||ParkedAt(door,Rage27Radius)||!FolkFree(door,Rage27Radius)||
                FolkCarStep(c.lane,door)||Swim21Holds(door))return;
            int slot=FolkSlot();
            if(slot<0)return;
            var f=FolkMake(slot,door,Heading(Rage27Target-door));
            f.jogger=false;f.speed=Rage27Walk;f.wear=0;f.pinned=true;
            Drivers23StepOut(c,f);
            c.speed=0;c.braking=true;
            rage27Slot=slot;rage27Id=f.id;rage27Stage=Rage27Stage.Door;
            rage27Line="rage.exit";rage27Beat=rage27Knock=rage27WalkTime=rage27Blocked=0;
        }
        void Rage27Outside(Neighbor c,float dt){
            if(rage27Stage==Rage27Stage.Left){
                if(c.crash8!=0)Rage27Finish(false);
                else if((rage27Time+=dt)>=Rage27Limit||Life21Hidden(c.lane))Rage27Finish(true);
                return;
            }
            var f=folks[rage27Slot];
            // Nobody is left to drive the car away.
            if(!f.alive||f.id!=rage27Id){Rage27Leave();return;}
            if(rage27Line!=null&&f.rag==null&&Life21SpeakLine(rage27Slot,f,rage27Line))rage27Line=null;
            if(rage27Stage!=Rage27Stage.Back){
                if(Rage27Down)rage27Line="rage.done";
                rage27WalkTime+=dt;
                if(Rage27Busy(rage27Guest)||Rage27Down||f.rag!=null||f.flee>0||c.crash8!=0||
                    rage27WalkTime>=Rage27FootLimit||rage27Blocked>=Rage27Stall||
                    (Rage27Target-f.map).sqrMagnitude>Rage27Foot*Rage27Foot||rage27Guest==null&&Swim21Swimming||
                    !Rage27Feet&&(rage27Stage==Rage27Stage.Fight||Mathf.Abs(Rage27Velocity)>=Rage27Stop)){
                    Rage27Return(f);
                }
            }
            if(rage27Stage==Rage27Stage.Back){
                // Dead, shut out of the car, or walking round it for good; and nobody gets into a wreck.
                if((rage27WalkTime+=dt)>=Rage27FootLimit||Life21Loose(c)?.wreck==true){Rage27Leave();return;}
                if(f.rag!=null)return; // Rag10 owns the fall and stand-up.
                f.pinned=true;f.gawk=f.flee=0;
                if(Rage27Approach(f,Rage27Seat(c),Rage27Walk,dt)||
                    rage27Blocked>=Rage27Stall&&Life21Hidden(f.map)&&Life21Hidden(c.lane)){
                    FolkRemove(rage27Slot);
                    Rage27Finish(true);
                }
                return;
            }
            if(rage27Stage==Rage27Stage.Fight){
                if(!rage27Handled&&!Life21Claimed(rage27Slot,f.id))Rage27Return(f);
                return;
            }
            if(Rage27Feet){
                if(rage27Guest==null&&Board18Busy)return;
                rage27Stage=Rage27Stage.Fight;
                Rage27Attack(rage27Slot,ref rage27Handled);
                if(!rage27Handled)Street13Fighter(rage27Slot,f,rage27Peer);
                return;
            }
            var dir=Direction(rage27Guest?.heading??heading);
            var door=Rage27Target-Life21Right(dir)*Rage27ExitSide;
            // Stand aft of the door, leaving the landing clear for the normal exit.
            if(!Rage27Approach(f,door-dir*Rage27StandBack,Rage27Run,dt))return;
            f.heading=Heading(Rage27Target-f.map);
            rage27Knock+=dt;
            if((rage27Beat-=dt)<=0){
                rage27Beat=Rage27Beat;Street13Thump(door);
                if(rage27Line==null)rage27Line="rage.knock";
            }
            if(rage27Knock<Rage27Knock)return;
            if(rage27Guest==null&&!Board18Busy&&!inspecting&&Mathf.Abs(Rage27Velocity)<=Rage27Still&&
                (!motoring||chassis.linearVelocity.sqrMagnitude<=Rage27Still*Rage27Still)&&
                Rage27ClearDoor(door)&&(!street13Other||Rage27ClearDoor(door+dir*Cars18.Body(street13Type).Stand.z))){
                Board18Ask();ToggleCar();
            }
            if(!Rage27Feet)Rage27Return(f);
        }
        void Rage27KnockPose(){
            if(rage27Stage!=Rage27Stage.Door||rage27Beat<=Rage27Beat-Street13PunchTime)return;
            var f=folks[rage27Slot];
            if(f.alive&&f.id==rage27Id&&f.near>=0&&f.rag==null)
                Street13Arm(folkPool[f.near],1,(Rage27Beat-rage27Beat)/Street13PunchTime);
        }
        bool Rage27ClearDoor(Vector2 at){
            if(town.Blocked(at,Rage27Radius)||BridgeBarrier(at,Rage27Radius)||floor!=null&&!floor.Contains(at)||
                ParkedAt(at,Rage27Radius)||Swim21Holds(at))return false;
            foreach(var c in traffic)
                if(BoxGap(at,c.forward,Rage27Hand,Rage27Hand,c.lane,c.forward,BodyLength(c),BodyWidth(c),out _)<0)return false;
            foreach(var f in folks)if(f.alive&&(f.map-at).sqrMagnitude<Rage27Hand*Rage27Hand)return false;
            return true;
        }
        bool Rage27Approach(Folk f,Vector2 goal,float pace,float dt){
            var to=goal-f.map;
            if(to.sqrMagnitude<=Rage27Park*Rage27Park)return true;
            f.heading=FolkTurn(f.heading,Heading(to),Rage27Turn*dt);
            var before=f.map;
            f.goal=goal;
            FolkRound(f,ref pace,dt);
            var move=Direction(f.heading)*Mathf.Min(to.magnitude,pace*dt);
            var next=Solid8Step(before,before+move);
            if(FolkCarStep(before,next)||Swim21Holds(next))next=before;
            Rag10Walk(f,(next-before)/dt,dt,false);
            rage27Blocked=f.map==before?rage27Blocked+dt:0;
            return false;
        }
        void Rage27Return(Folk f){
            rage27Stage=Rage27Stage.Back;rage27Blocked=rage27WalkTime=0;
            if(rage27Line!="rage.done")rage27Line=null;
            for(int i=0;i<street13People.Length;i++)
                if(street13People[i].slot==rage27Slot&&street13People[i].id==f.id)street13People[i]=default;
            f.pinned=true;f.flee=0;
        }
        void Rage27Reset(){
            rage27Count=0;
            System.Array.Clear(drivers440,0,drivers440.Length);
            if(rage27Car!=null)Rage27Finish(Life21Valid(rage27Car,rage27Uid));
        }
        // The driver goes on as an ordinary person, or stays where they lie.
        void Rage27LetGo(){
            if(rage27Slot<0||!folkReady)return;
            var f=folks[rage27Slot];
            if(!f.alive||f.id!=rage27Id)return;
            Rage27Return(f);f.pinned=false;
            if(f.rag==null)Street13Flee(f,f.map-Rage27Target,Rage27Target);
        }
        // They do not come back to the car. It stands empty until nobody sees it, then it is ordinary traffic again.
        void Rage27Leave(){
            Rage27LetGo();
            rage27Slot=-1;rage27Line=null;rage27Stage=Rage27Stage.Left;
        }
        void Rage27Finish(bool resume){
            var c=rage27Car;
            Rage27LetGo();
            ReleasePair440();
            if(c.uid==rage27Uid){
                c.away23=0;
                if(c.life21==Rage27Held){
                    c.life21=0;
                    if(resume&&c.crash8==0)Rage27Rejoin(c);
                }
            }
            rage27Car=null;rage27Guest=null;rage27Peer=0;rage27Slot=-1;rage27Stage=Rage27Stage.Idle;rage27Line=null;
        }

        // Recover the nearest legal directed segment, preserving the exact pose. Traffic's
        // existing post-crash blend takes up the lateral offset as the wheels roll.
        void Rage27Rejoin(Neighbor c){
            var here=c.lane;
            var cell=Cell(here);
            float best=float.PositiveInfinity;
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!roadCells.TryGetValue(cell+new Vector2Int(x,y),out var links))continue;
                foreach(var link in links){
                    var road=data.roads[link.road];
                    int index=link.index;
                    var a=road.points[index-1];var span=road.points[index]-a;
                    if(span.sqrMagnitude<Rage27Short)continue;
                    int step=data.controls.direction[link.road];
                    if(step==0)step=Vector2.Dot(span,c.forward)>=0?1:-1;
                    float t=Mathf.Clamp(Vector2.Dot(here-a,span)/span.sqrMagnitude,Rage27Short,1-Rage27Short);
                    var p=a+span*t;
                    float score=(p-here).sqrMagnitude+Rage27HeadingBias*(1-step*Vector2.Dot(span.normalized,c.forward));
                    if(score>=best)continue;
                    best=score;c.road=road;c.position=p;c.step=step;c.to=step>0?index:index-1;
                }
            }
            c.driver.Reset();
            c.holding=c.want=c.planAt=c.planNode=-1;c.planned=c.held=c.curving=false;c.exit=null;
            c.crash8Past=0;c.crash8Want=c.crash8Swerve=c.crash8Back=c.stuck=c.holdFor=0;c.meeting=default;
            c.offset=SideOffset(c.road);
            c.crash8Blend=here-TrafficLane(c,c.position,c.to,out _);
        }
    }
}
