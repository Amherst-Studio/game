using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Amherst.Net16;
using static Amherst.WorldData;
using Object=UnityEngine.Object;

// The other players: what is sent about oneself, the bodies, cars and names drawn for the
// others, their marks on the maps, and riding along.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Rage27Occupied=2048;
        const int F16Walking=1,F16Triumph=2,F16Other=4,F16Horn=8,F16Braking=16,F16Coupe=32,F16Down=64,F16Riding=128,F16Parked=256,F16Indoors=512,F16Knife=1024,F16Slash=4096;
        static readonly Color[] coop16Colors={new Color(.93f,.33f,.28f),new Color(.3f,.6f,.95f),new Color(.38f,.82f,.42f),new Color(.93f,.76f,.22f),new Color(.75f,.48f,.93f)};

        // Where something was, a moment ago and now, on the sender's clock.
        sealed class Coop16Track {
            const int Keep=16;
            readonly int[] ids=new int[Keep];
            readonly byte[] armed34=new byte[Keep];
            readonly double[] when=new double[Keep];readonly Vector3[] at=new Vector3[Keep];readonly float[] turn=new float[Keep];
            int count,head;double offset;public double Shown;
            int plane79;
            int fire128Stamp=-1,fire128Weapon;
            public void Clear(){count=head=0;Shown=0;plane79=0;fire128Stamp=-1;}
            internal void Fire128Pair(int stamp,int weapon){
                fire128Stamp=stamp;fire128Weapon=weapon;
            }
            public void Add(int stamp,double now,Vector3 p,float yaw,int id=-1,int weapon=0,int arc79=0){
                if(count>0&&(ids[head]!=id||plane79!=arc79))Clear();
                double t=stamp*.001;
                if(count>0&&t<=when[head]){if(when[head]-t<5)return;Clear();}     // older than what we have
                // Car packets use map Y (+1) or world Z (-1). Keep the bearing while parked.
                plane79=arc79;
                if(arc79!=0&&count>0&&p.x==at[head].x&&p.z==at[head].z)yaw=turn[head];
                double sample=now-t;
                if(count==0||Math.Abs(sample-offset)>.5)offset=sample;else offset+=(sample-offset)*.08;
                head=count==0?0:(head+1)%Keep;ids[head]=id;when[head]=t;at[head]=p;turn[head]=yaw;if(count<Keep)count++;
                // Keep a fall or the act of holstering distinct from an empty hand.
                armed34[head]=weapon<0||weapon==0&&count>1&&Coop29GunRange(armed34[(head+Keep-1)%Keep])>0?
                    byte.MaxValue:(byte)weapon;
            }
            // What the shooter was at the moment of firing: the pose before it, at most four ticks old. Never search past a down or disarmed pose.
            public bool Shooter34(int stamp,int weapon,double now,Vector3 muzzle){
                double t=stamp*.001;
                if(count<2||Math.Abs(now-offset-t)>.5)return false;      // a lost packet and its second try take longer than .2 s
                for(int k=0;k<count;k++){
                    int i=(head-k+Keep)%Keep;
                    if(when[i]>t)continue;
                    // The draw can be the only missing update after switching from melee.
                    bool drew=(armed34[i] is 0 or 1 or 3 or >=32 and <=35)&&when[i]<t&&
                        stamp==fire128Stamp&&weapon==fire128Weapon&&Coop29GunRange(weapon)>0;
                    return t-when[i]<=.2&&(armed34[i]==weapon||drew)&&(muzzle-at[i]).sqrMagnitude<=9;
                }
                return false;
            }
            public bool Coop29At(int id,int stamp,double now,out Vector3 p,out float yaw){
                p=default;yaw=0;
                double t=stamp*.001;
                if(count==0||ids[head]!=id||now-offset-t>Coop29RewindSeconds+.000001||t>when[head])return false;
                int b=head;
                for(int k=0;k<count;k++){
                    int a=(head-k+Keep)%Keep;
                    if(when[a]<=t){
                        Between79(a,b,t,out p,out yaw);
                        return true;
                    }
                    b=a;
                }
                return false;
            }
            // What was heard of a moment on the sender's clock (for the probe).
            public bool At(double t,out Vector3 p){
                p=default;
                for(int k=0;k<count-1;k++){
                    int b=(head-k+Keep)%Keep,a=(b-1+Keep)%Keep;
                    if(t<=when[b]&&t>=when[a]){Between79(a,b,t,out p,out _);return true;}
                }
                return false;
            }
            // Advance position and bearing through the same fraction of a circular arc.
            void Between79(int a,int b,double t,out Vector3 p,out float yaw){
                // A teleport takes effect on its own timestamp, including during rewind.
                if(t>=when[b]){p=at[b];yaw=turn[b];return;}
                if(t<=when[a]||(at[b]-at[a]).sqrMagnitude>30*30){p=at[a];yaw=turn[a];return;}
                float f=(float)((t-when[a])/(when[b]-when[a]));
                float angle=Mathf.DeltaAngle(turn[a]*Mathf.Rad2Deg,turn[b]*Mathf.Rad2Deg)*Mathf.Deg2Rad;
                p=Vector3.LerpUnclamped(at[a],at[b],f);
                yaw=turn[a]+angle*f;
                if(plane79==0||Mathf.Abs(angle)<.0001f)return;
                var chord=at[b]-at[a];
                float half=angle*.5f,offset=(2*f-1)*half;
                float along=f,side=-half*f*(1-f);
                if(Mathf.Abs(half)>.025f){
                    float inv=.5f/Mathf.Sin(half);
                    along=.5f+Mathf.Sin(offset)*inv;
                    side=(Mathf.Cos(half)-Mathf.Cos(offset))*inv;
                }
                p.x=at[a].x+along*chord.x-side*plane79*chord.z;
                p.z=at[a].z+along*chord.z+side*plane79*chord.x;
            }
            // About 100 ms behind what was last heard.
            public bool Sample(double now,out Vector3 p,out float yaw){
                p=default;yaw=0;if(count==0)return false;
                // A late packet can change the clock estimate. Never replay a jump backward.
                double t=Math.Max(Shown,now-offset-.1);
                int newer=head;
                if(t>=when[head]){Shown=when[head];p=at[head];yaw=turn[head];return true;}
                for(int k=1;k<count;k++){
                    int older=(head-k+Keep)%Keep;
                    if(when[older]<=t){
                        Shown=t;
                        Between79(older,newer,t,out p,out yaw);
                        return true;
                    }
                    newer=older;
                }
                Shown=when[newer];p=at[newer];yaw=turn[newer];return true;
            }
        }
        const int Vault144Aim=144;
        sealed class Coop16Guest {
            internal Coop29Rate server130Build,server130Sound,server130Mission;
            internal double server130DownUntil;
            internal int server130Outcome;
            internal int cars128Id;
            internal readonly Neighborhood.Seat124View seat124=new();
            internal CastRig double85;
            internal Vector2 echoAt85;
            internal float echoYaw85,echoStep85,echoSpeed85;
            internal int echoPerson85=-1;
            internal bool echoOn85;
            internal int motion77,sample77;
            internal Weight134HitEdge Weight134Hit;
            internal readonly Weight134Peer Weight134Track=new();
            internal float progress77,firedAt77=-1;
            internal int bailKind70;
            internal Vector2 bailMap70;
            internal float bailYaw70,bailSpeed70,bailDoor70;
            internal readonly Boarding52 boarding52=new Boarding52();
            internal readonly Neighborhood.Open18 open52=new Neighborhood.Open18();
            internal readonly Doors18.Swing swing52=new Doors18.Swing();
            internal float elapsed52=-1;
            internal int door127Driver=-1;
            internal int stamp52;
            internal void Stop52(){
                elapsed52=-1;door127Driver=-1;boarding52.settling=false;
                swing52.Stop();
                if(open52.on){open52.on=false;Neighborhood.peers52.Remove(open52);}
            }
            public bool here,heard;
            public Coop29Pose pose;public int ride,stompPhase=-1;public float stomp;
            internal Vector3 Vault144Edge,Vault144Forward;
            internal Vector3 Door149Goal;
            internal float Vault144Ground;
            public string name="";
            internal int shape78=-1;
            internal bool faded124;
            internal long dealer126Loan;
            internal Dealer128Grant dealer128Grant;
            internal int dealer128Titles;
            public int flags,person,finish,type,paint,loan=-1,seat=-1,race,gate,stars,raceDone;
            public float lift,takenLift;public Motion18 motion;
            public Vector2 map,parkedMap;public float heading,parkedHeading,pitch,roll,speed,steer,pace,run,stride,lean,hit,ping;
            public double last;public int stamp,gen=-1;
            internal Overpasses.Deck parkDeck124;
            internal int seat133Interior;
            public int shotId34=-1,shotStamp34,shotWeapon34;
            public double passedAt;public float moves=40,news=30,scenes=15,crowds=15;    // host: how much of theirs may still be passed on
            public readonly Coop16Track track=new Coop16Track();
            public Vector3 at;public float yaw;          // what is drawn
            public int coop29Id;
            internal int? loan135RetiredAt;
            internal int footFrame76=-2,footMask76,movePose76,movePhase76,movePerson76;
            internal float peak76,lastHeight76,runSeconds76;
            public int bus30Ride=-1;
            public float coop29Smoke;
            public Rag10Body coop29Fall;
            public CastRig coop29Driver;public int coop29DriverId=-1;
            public Transform coop29Phone;
            public bool coop29Style;
            public Material coop29Glass,coop29Wheel;
            internal Transform deform124Model;
            public Switch30Departure Switch30Leaving;
            public CastRig rig;public int rigPerson=-1;
            public Bike29Model Bike29Cycle;
            public float Bike29Spin;
            public Swim30Peer swim30;
            public int Bike29PoseFailures;
            public bool Bike29Rang;
            public Transform shell,bike;public bool shellCoupe;public int shellFinish=-1;public Material coat;
            public bool wreck31Burnt;
            public int rallyLoan31;
            public Transform[] hubs,carriers;public Vector3[] hubHome;public float travel,idle,seatClock,hornClock,slashClock;
            public GUIContent label;
        }
        readonly Coop16Guest[] coop16Guests=new Coop16Guest[Net16Session.MaxPeers];
        Transform coop16Root;
        readonly HashSet<Vector2Int> coop16MapCars=new HashSet<Vector2Int>();
        int coop16Seat=-1;float coop16RosterClock;
        readonly byte[] coop16Gen=new byte[Net16Session.MaxPeers];    // host: who sits in a slot, counted per join
        // Sender's clocks are 31-bit milliseconds.
        static bool Coop16Newer(int stamp,int than)=>unchecked((stamp-than)<<1)>0;

        internal bool Coop16Riding=>coop16Seat>=0;

        readonly Street20Props coop16KnifeProps=new();
        void Coop16PlayersBegin(){
            coop16Root=new GameObject("Coop16").transform;
            for(int i=0;i<coop16Guests.Length;i++)coop16Guests[i]=new Coop16Guest{coop29Id=i};
            coop16Seat=-1;coop16RosterClock=0;coop16MapCars.Clear();lastPoseStamp34=-1;
        }
        void Coop16PlayersEnd(){
            door127Local.Stop52();
            coop16KnifeProps.Dispose();
            Coop16GetOut(false);
            for(int i=0;i<coop16Guests.Length;i++)if(coop16Guests[i]!=null)Coop16Forget(i);
            town.passing.RemoveAll(c=>c.paint>=11004&&c.paint<12000);
            if(coop16Root)Destroy(coop16Root.gameObject);
            coop16Root=null;
        }
        void Coop16Forget(int id){
            cine132Crew&=~(1<<id);
            Talk132Forget(id);
            Summon124Forget(id);
            var g=coop16Guests[id];if(g==null)return;
            if(g.dealer126Loan!=0)Wreck31Forget(g.dealer126Loan);
            if(coop16On)Coop29SceneLeft(id);
            if(coop16Seat==id)Coop16GetOut(false);
            if(g.double85?.body)Destroy(g.double85.body.gameObject);
            Shelter28Guest(g,null);
            g.Stop52();
            Coop29DisposeGuest(g);coop29Dressed[id]=false;
            coop29Aimed[id]=coop29Ran[id]=0;
            if(g.rig!=null&&g.rig.body)Destroy(g.rig.body.gameObject);
            g.Switch30Leaving?.Dispose();
            if(g.shell)Destroy(g.shell.gameObject);
            if(g.bike)Destroy(g.bike.gameObject);
            if(g.Bike29Cycle?.Bike29Root)Destroy(g.Bike29Cycle.Bike29Root.gameObject);
            if(g.coat)Destroy(g.coat);
            coop16Guests[id]=new Coop16Guest{coop29Id=id,loan135RetiredAt=coop16MissionStamp};
        }

        // ------------------------------------------------------------ sending
        float coop16MyStride;
        int lastPoseStamp34=-1;
        void Coop16SendPlayers(bool firing=false){
            if(coop16==null||coop16.MyId<0)return;
            bool triumph=TriumphRiding||Bike29Riding,riding=Coop16Riding,phone=aboard14&&rideCar14!=null;
            bool foot=walking&&!triumph&&!phone&&!lake27Riding&&bus30Seat==null;
            int flags=(foot?F16Walking:0)|(triumph?F16Triumph:0)|(touring?F16Coupe:0)|(riding||aboard14?F16Riding:0);
            var map=player;
            Vector3 at=foot?walker.position:car.position;
            float yaw=foot?bodyAngle:heading,pitchNow=0,rollNow=0;
            if(!foot){
                var e=car.eulerAngles;yaw=e.y*Mathf.Deg2Rad;pitchNow=Mathf.DeltaAngle(0,e.x);rollNow=Mathf.DeltaAngle(0,e.z);
            }
            int type=0,paint=0;
            if(bus30Seat!=null){
                var pose=CarPose14(bus30Seat);
                at=pose.GetPosition();map=bus30Seat.lane;yaw=Heading(bus30Seat.forward);
                pitchNow=rollNow=0;
            }else if(phone){
                var pose=CarPose14(rideCar14);var e=pose.rotation.eulerAngles;
                map=rideCar14.lane;at=pose.GetPosition();type=rideCar14.type;paint=rideCar14.color;
                yaw=e.y*Mathf.Deg2Rad;pitchNow=Mathf.DeltaAngle(0,e.x);rollNow=Mathf.DeltaAngle(0,e.z);
                if(rideCar14.braking)flags|=F16Braking;
            }else if(lake27Riding){
                var boat=Lake27Boat.Live.body;at=boat.transform.position;var e=boat.transform.eulerAngles;
                map=TriumphMap(at);yaw=e.y*Mathf.Deg2Rad;pitchNow=Mathf.DeltaAngle(0,e.x);rollNow=Mathf.DeltaAngle(0,e.z);
            }else if(riding){
                var d=coop16Guests[coop16Seat];at=d.at;yaw=d.yaw;
            }else if(Bike29Riding){
                type=Bike29Type;at=Bike29Body.position;yaw=Bike29Bearing;
                pitchNow=-Bike29Core.Pitch*Mathf.Rad2Deg;rollNow=-Bike29Core.Lean*Mathf.Rad2Deg;
                if(Bike29Core.Braking>0||Bike29RearBrake)flags|=F16Braking;
                if(Bike29Bell>.25f)flags|=F16Horn;
            }else if(triumph&&triumphModel){at=triumphModel.position;var e=triumphModel.eulerAngles;yaw=e.y*Mathf.Deg2Rad;pitchNow=Mathf.DeltaAngle(0,e.x);rollNow=Mathf.DeltaAngle(0,e.z);}
            if(!walking&&!triumph){
                if(street13Other){flags|=F16Other;type=street13Type;paint=street13Paint;}
                else if(missions13LoanActor>=0){flags|=F16Other;type=missions13LoanShape;paint=3;}
                else if(FleetOwn78){type=OwnShape78;paint=FleetPaint78(enamel);}
                if(braking)flags|=F16Braking;
                if(Burnout20Smoking){
                    if(Burnout20Driven(2))flags|=F16Smoke1;
                    if(Burnout20Driven(0))flags|=F16Smoke2;
                }
                if(Held(Key.E))flags|=F16Horn;
            }
            if(!active72&&(Move10Limp||street13Outcome!=0))flags|=F16Down;
            if(QuestOn84||Events16MissionBusy||RaceBusy23||Side15Host.Events16SideBusy)flags|=Rage27Occupied;
            if(Knife20Drawn)flags|=F16Knife;
            if(Knife20Slashing)flags|=F16Slash;
            if(rooms19Room!=null)flags|=F16Indoors;
            // The own car stands where it was left.
            bool left=(walking||riding||aboard14||street13Other||triumph)&&!missions13Lent;
            if(left&&!Summon124Moving)flags|=F16Parked;
            if(!Bike29Riding)type=Mathf.Clamp(type,0,Cars18.Loaded-1);
            paint=(paint%12+12)%12;     // what the reader allows
            // Personal cars use finish for color. FleetPaint78 never emits 11.
            if(loaned78&&!street13Other&&!missions13Lent)paint=11;
            if(Coop29Safe(Coop16Me))flags|=F16Safe;
            if(!walking&&Drive10On&&!Burnout20Smoking){
                for(int i=2;i<4;i++)if(drive10Wheels[i].grounded&&drive10Wheels[i].power>9000&&drive10Wetness<.5f)
                    flags|=F16Smoke1;
            }
            // At rest the sprung offset is visual only. Send the same body origin as at speed.
            if(!motoring&&!walking&&!triumph&&!riding&&!phone&&!lake27Riding)at+=car.up*Upgrades20Lift;
            var own=street13Other?street13OwnMap:parked;
            // A shot and a holster can share a millisecond. Preserve their order on the guest clock.
            int stamp=Coop16Stamp;
            if(coop16Client){
                if(lastPoseStamp34>=0&&!Coop16Newer(stamp,lastPoseStamp34))stamp=(lastPoseStamp34+1)&int.MaxValue;
                lastPoseStamp34=stamp;
            }
            var p=new Coop29Player{
                seat=Coop16Me,stamp=stamp,flags=flags,person=traveler,finish=enamel+(OwnModel78>=100?18+OwnShape78*12+(Wear124>0?6:0):FleetOwn78?OwnModel78==2?12:6:0),type=type,paint=paint,
                loan=(Bike29Riding?Bike29Loan:missions13LoanActor)+1,ride=(coop16Seat+1)|(phone?64:0)|(riding?Coop29SeatNumber(coop16Seat)<<4:0)|(candidoLocked?0:128),x=at.x,y=at.y,z=at.z,mapX=map.x,mapY=map.y,
                yaw=Coop16Wrap(yaw),pitch=pitchNow,roll=rollNow,speed=phone?rideCar14.speed:lake27Riding?Lake27Speed:Bike29Riding?Bike29Core.U:foot?Swim21Swimming?m10Vel.magnitude:pace*FootSpeed(runWeight>.5f):triumph?TriumphSpeed:speed,
                steer=Bike29Riding?Bike29Core.Steer*Mathf.Rad2Deg:lake27Riding?lake27Steer:steering,
                pace=(int)(Mathf.Clamp01(Bike29Riding?Bike29Core.Throttle:pace)*255),run=(int)(Mathf.Clamp01(Bike29Riding?Bike29Effort:runWeight)*255),
                stride=(int)(Mathf.Repeat((Bike29Riding?Bike29Core.Crank:stride)/(Mathf.PI*2),1)*255),parkX=own.x,parkY=own.y,
                parkYaw=Coop16Wrap(street13Other?street13OwnHeading:parkedHeading),lean=(int)(Mathf.Clamp01(missions13Lean/2)*255),
                pose=new Coop29Pose{aim=90,held=Knife20Drawn?1:street13Bat?3:0}
            };
            p.generation124=coop16Client?0:coop16Gen[Coop16Me];
            p.seat133Park=Seat133Park(parkedInterior,street13Other?street13OwnDeck:parkFloor);
            if(foot&&(flags&F16Down)!=0){
                p.pace=playerHit80;
                p.stride=m10Doll?.hit132Launch??0;
            }
            p.race=Coop16RaceNow(out p.gate)+1;
            if(active72&&foot){p.speed=0;p.pace=p.run=0;p.pose=new Coop29Pose{aim=90};}
            else Coop29SendPose(ref p.pose);
            if(foot&&!riding&&!phone&&!bailRoll70&&p.pose.pose==0&&p.pose.held==0&&p.pose.aim==90&&
                idle133ReachTime>0&&idle133Reach is Idle133Action.Door or Idle133Action.Pickup){
                // As for vaults, send the contact relative to the walker in the unused car channels.
                var offset=idle133Goal-at;
                p.pose.aim=idle133Reach==Idle133Action.Door?Door149Handle:Door149Pickup;
                p.pose.phase=Coop29Phase(idle133Progress);
                p.pitch=offset.x;p.roll=offset.y;p.steer=offset.z;
            }
            if(foot&&!riding&&!phone)Weight134Send(ref p);
            if(bus30Seat!=null){
                p.pose.pose=Bus30PassengerPose;p.pose.phase=bus30Uid&255;p.stride=(bus30Uid>>8)&255;
                p.speed=bus30Seat.speed;
            }else if((flags&F16Other)!=0&&(street13Other?bus30Taken:MissionBus56))p.pose.pose=Bus30DriverPose;
            // Stride is unused behind the wheel. Mark a temporary rally body separately from its reserved grant.
            if((flags&F16Other)!=0)p.stride=InLoan21?rallyLoanId31:0;
            if(phone)p.pose.phase=driverId14>=0?driverId14:(traveler+1)%CandidoRoster;
            // Seat bits and steering are unused on foot. Keep the empty car separate from the walker.
            if(foot&&!riding){
                if(p.pose.pose==10&&Vault144Plant){
                    // On foot these three car channels are free. Send the ledge relative to this packet.
                    p.pose.aim=Vault144Aim;
                    p.pitch=Vector3.Dot(m10Edge-at,Hit132World(m10Dir))+Mathf.Min(.051f,m10Depth*.38f);
                    p.roll=m10TopY-at.y;
                    p.steer=m10TopY-Mathf.Lerp(m10FromY,m10ToY,p.pose.phase/255f);
                }
                if(Move10Limp&&m10LastKnock=="jump out"){
                    p.speed=bailLaunch70.magnitude;
                    p.yaw=Coop16Wrap(Mathf.Atan2(bailLaunch70.x,bailLaunch70.z));
                }
                if(bailRoll70){
                    p.ride|=street13Other||missions13LoanActor>=0?32:16;p.steer=p1Along;p.pitch=bailSwing70;
                    p.parkX=parked.x;p.parkY=parked.y;p.parkYaw=Coop16Wrap(parkedHeading);
                    if(street13Other){p.type=street13Type;p.paint=(street13Paint%12+12)%12;}
                    else if(missions13LoanActor>=0){p.type=missions13LoanShape;p.paint=3;}
                }
            }
            if(street13Other)p.cars128Id=cars128Taken;
            Pack85(ref p);
            var w=Coop16Begin16(C16Player);p.Write(w);
            Coop16Send(w,firing);
#if AMHERST_TESTS
            if(!firing)coop16PoseStamp=stamp;
#endif
        }
        void Coop16HearPlayer(int from,Net16Reader r){
            Coop29Player p=default;
            if(!p.Read(r))return;
            int id=p.seat,stamp=p.stamp,flags=p.flags,person=p.person,finishNow=p.finish,type=p.type,paint=p.paint;
            int loan=p.loan-1,seat=(p.ride&15)-1,race=p.race-1,gate=p.gate;
            if(!coop16Client&&id!=from||id==Coop16Me||person>=travelers.Length||finishNow>=18&&!Dealer126Model(100+(finishNow-18)/12)){r.Ok=false;return;}
            if(!coop16Client&&(p.generation124.GetValueOrDefault()!=0||
               seat>=0&&(seat==from||!Coop29PlayerSeat(seat)||(flags&F16Riding)==0))){
                r.Ok=false;return;
            }
            // Six finishes per body group. The personal car remains identifiable while a street car is in use.
            bool faded=finishNow>=18&&(finishNow-18)%12>=6;
            int shape78=finishNow>=18?(finishNow-18)/12:finishNow<6?-1:finishNow<12?Cars18.Hatchback:Cars18.Muscle;
            finishNow%=finishes.Length;
            var at=new Vector3(p.x,p.y,p.z);var map=new Vector2(p.mapX,p.mapY);var parkAt=new Vector2(p.parkX,p.parkY);
            float yaw=p.yaw,pitchNow=p.pitch,rollNow=p.roll,speedNow=p.speed,steer=p.steer,parkYaw=p.parkYaw;
            float paceNow=p.pace/255f,runNow=p.run/255f,strideNow=p.stride/255f,lean=p.lean/255f*2;
            var g=coop16Guests[id];
            // An unreliable pose can cross a reliable roster change in either direction.
            if(coop16Client&&p.generation124!=g.gen)return;
            int weapon=(flags&(F16Walking|F16Riding|F16Down|F16Indoors))==F16Walking?p.pose.held:-1;
            if(!coop16Client&&coop16.ReliableId>=0){
                // The firing pose dates the next reliable shot. It cannot rewrite movement history.
                g.shotId34=(ushort)(coop16.ReliableId+1);
                g.shotStamp34=stamp;
                g.shotWeapon34=weapon;
                g.track.Fire128Pair(stamp,person==g.person&&p.pose.Gun?weapon:0);
                return;
            }
            // The roster resets the slot on rejoin. Late packets cannot start a new clock.
            if(g.heard&&!Coop16Newer(stamp,g.stamp))return;
            // A claimed mission car would move the actor and redirect damage to it.
            bool denied128=false;
            if(Coop29Host&&loan>=0&&loan!=g.loan){
                bool valid=missions13?.Now!=null&&loan<missions13.CastCount&&!Loan128Reserved(loan);
                if(valid){
                    var actor=missions13Actors[loan];
                    valid=actor.model=="bicycle"?(flags&F16Triumph)!=0&&type==Bike29Type:
                        (flags&(F16Other|F16Walking|F16Riding|F16Triumph))==F16Other&&type==actor.shape&&
                        Missions13Borrowable(loan)&&(map-actor.at).sqrMagnitude<=8*8;
                }
                if(!valid){
                    // Keep movement live without granting a rally or street car instead.
                    denied128=true;loan=-1;p.loan=0;
                    if((flags&F16Other)!=0)p.stride=0;
                }
            }
            // Only accepted packets can start a transition. Keep movement history intact for hit tests.
            bool forced94=stops94[id].gripped&&!stops94[id].high&&(flags&(F16Walking|F16Riding))==F16Walking&&
                (g.flags&F16Riding)!=0;
            bool passenger127=((g.flags^flags)&F16Riding)!=0&&(flags&g.flags&F16Walking)!=0;
            if(g.heard&&passenger127&&!forced94){
                g.Stop52();
                bool into=(flags&F16Riding)!=0;
                if(!coop16ServerOn&&g.rig!=null&&g.rig.body.gameObject.activeInHierarchy&&g.person==person&&
                   ((flags|g.flags)&(F16Down|F16Indoors|F16Triumph))==0&&
                   g.pose.pose!=Lake27BoatPose&&p.pose.pose!=Lake27BoatPose&&(map-g.map).sqrMagnitude<30){
                    Door127Ride(g,into?seat:g.seat,((into?p.ride:g.ride)>>4)&3,into,into?g.rig.pelvis.position:at);
                    g.stamp52=stamp;
                }
            }else if(g.heard&&(((g.flags^flags)&F16Walking)!=0||forced94)){
                g.Stop52();
                bool into=(flags&F16Walking)==0;
                int vehicle=into?flags:g.flags;
                if(g.rig!=null&&g.rig.body.gameObject.activeInHierarchy&&person==g.person&&
                    ((flags|g.flags)&(F16Down|F16Indoors))==0&&
                    (((flags|g.flags)&(F16Triumph|F16Riding))==0||!into&&stops94[id].gripped)&&
                    g.pose.pose!=Lake27BoatPose&&p.pose.pose!=Lake27BoatPose&&(map-g.map).sqrMagnitude<30){
                    int fleet78=(vehicle&F16Other)!=0?into?type:g.type:into?shape78:g.shape78;
                    var body=fleet78>=0&&(vehicle&(F16Triumph|F16Riding))==0?Cars18.Body(fleet78):null;
                    var turn=into?Quaternion.Euler(pitchNow,yaw*Mathf.Rad2Deg,rollNow):Quaternion.Euler(g.pitch,g.yaw*Mathf.Rad2Deg,g.roll);
                    var motion=g.boarding52;
                    if(into)Fx76("seat",g.rig.pelvis.position,.4f);
                    motion.Capture(g.rig,Mathf.Abs(g.speed)<.1f);
                    motion.Begin(into,body,(vehicle&F16Coupe)!=0,(vehicle&(F16Triumph|F16Riding))==0&&g.shell?g.shell.GetChild(0):null,
                        into?at:g.at,turn,into?g.rig.pelvis.position:at);
                    g.elapsed52=!into&&stops94[id].gripped&&!stops94[id].high?Open18Long:0;
                    if(g.elapsed52>0)motion.Forced94((vehicle&F16Triumph)!=0);
                    g.stamp52=stamp;
                    if(motion.door>=0){
                        g.open52.on=true;g.open52.at=motion.origin;
                        System.Array.Clear(g.open52.door,0,g.open52.door.Length);
                        Neighborhood.peers52.Add(g.open52);
                    }
                }
            }
            // Only an accepted driver-to-foot transition beside the car can sound its door.
            if(g.heard&&g.pose.pose!=Lake27BoatPose&&(g.flags&(F16Walking|F16Triumph|F16Riding))==0&&(flags&(F16Walking|F16Riding))==F16Walking
                &&(map-g.map).sqrMagnitude<25)townAudio?.CarDoor23(g.at,PeerVehicle23(g),0,1.2f);
            // Several packets may arrive between updates. Keep the final riding sample
            // even if the next packet already shows the rider on foot.
            if(coop29Mounts[Coop29Cycle].number==0&&g.heard&&Bike29Peer(g)&&!Bike29Riding&&Bike29Actor<0&&(flags&F16Triumph)==0)
                Bike29Park(g.map,g.heading);
            if(g.heard&&g.person!=person){
                Coop29DropDoll(g);g.coop29Style=false;
                // A change of body also marks a teleport for the interpolation buffer, even across a street.
                g.track.Clear();
                if(g.rig!=null&&g.rig.body.gameObject.activeInHierarchy){
                    g.Switch30Leaving?.Dispose();
                    g.Switch30Leaving=new Switch30Departure(g.rig,g.at,g.yaw);
                    g.rig=null;
                }
            }
            // Import a car the guest already had on joining. Later ownership
            // changes only on reliable grants, never from delayed movement.
            int rallyLoan=(flags&F16Other)!=0&&loan<0?p.stride:0;
            if(Coop29Host&&g.rallyLoan31!=0&&g.rallyLoan31!=rallyLoan)Wreck31Forget(Wreck31Rally(id));
            g.rallyLoan31=rallyLoan;
            int demoModel=shape78==Cars18.Muscle?2:shape78>=0?100+shape78:(flags&F16Coupe)!=0?0:1;
            long demo=paint==11&&(flags&(F16Other|F16Riding|F16Triumph))==0?Dealer126LoanKey(id,demoModel):0;
            if(Coop29Host&&demo!=0&&(flags&(F16Walking|F16Down|F16Indoors))==0&&(shape78<0||type==shape78))
                Dealer128Demo(g,demo,demoModel,finishNow,faded);
            if(demo!=g.dealer126Loan){
                if(g.dealer126Loan!=0)Wreck31Forget(g.dealer126Loan);
                g.dealer126Loan=demo;g.shellFinish=-1;
            }
            if(!denied128&&rallyLoan==0&&!g.heard&&Coop29Host&&coop29HeldCar[id]==0&&(flags&F16Other)!=0&&loan<0&&(p.ride&64)==0)
                coop29HeldCar[id]=Coop29Paint(type,paint,p.pose.pose==Bus30DriverPose)+1;
            int coast70=(flags&(F16Walking|F16Riding|F16Indoors|F16Triumph))==F16Walking&&
                ((flags&F16Parked)!=0||loan>=0)?p.ride&48:0;
            // A coasting car can only continue from a recent vehicle sample.
            if(coast70!=0){
                var from70=g.bailKind70!=0?g.bailMap70:g.map;
                float span70=Mathf.Clamp((float)(Coop16Now-g.last),0,1.5f);
                float max70=Mathf.Abs(g.bailKind70!=0?g.bailSpeed70:g.speed)+5;
                if(!g.heard||g.bailKind70==0&&(g.flags&F16Walking)!=0||
                    Mathf.Abs(steer)>max70||Vector2.Distance(from70,parkAt)>6+span70*max70)coast70=0;
                else{
                    g.bailMap70=parkAt;g.bailYaw70=parkYaw;g.bailSpeed70=steer;g.bailDoor70=Mathf.Clamp01(pitchNow);
                    if(coast70==32&&loan<0){parkAt=g.parkedMap;parkYaw=g.parkedHeading;}
                }
            }
            PeerHeld82(g,flags,p.pose.held,at);
            g.bailKind70=coast70;
            g.stamp=stamp;
            g.here=true;
            if(p.cars128Id!=0){
                if(!coop16Client&&coop29HeldCar[id]!=0&&rallyLoan==0){
                    if(coop29Loans[id].cars128Id==0)coop29Loans[id].cars128Id=p.cars128Id;
                    p.cars128Id=coop29Loans[id].cars128Id;
                }
                g.cars128Id=p.cars128Id;
            }
            g.heard=true;g.flags=flags;g.person=person;g.shape78=shape78;g.faded124=faded;g.finish=finishNow;g.type=type;g.paint=paint;g.loan=loan;g.seat=seat;
            g.bus30Ride=(flags&F16Riding)!=0&&p.pose.pose==Bus30PassengerPose?(p.stride<<8)|p.pose.phase:-1;
            guestY73[id]=at.y;
            if(Door149Reach(p.pose)&&(flags&(F16Walking|F16Riding|F16Down|F16Triumph))==F16Walking){
                if(g.pose.aim!=p.pose.aim||p.pose.phase<g.pose.phase)
                    g.Door149Goal=at+Vector3.ClampMagnitude(new Vector3(p.pitch,p.roll,p.steer),3);
                pitchNow=rollNow=steer=0;
            }
            if(p.pose.pose==10&&p.pose.aim==Vault144Aim&&(flags&(F16Walking|F16Riding|F16Down))==F16Walking){
                // Latch once so packet rounding and the delayed root cannot drag the hand.
                if(g.pose.pose!=10||g.pose.aim!=Vault144Aim||p.pose.phase<g.pose.phase){
                    g.Vault144Forward=Hit132World(Direction(yaw));
                    g.Vault144Edge=at+g.Vault144Forward*Mathf.Clamp(p.pitch,-4,1.2f)+Vector3.up*Mathf.Clamp(p.roll,-.2f,3.3f);
                }
                g.Vault144Ground=g.Vault144Edge.y-Mathf.Clamp(p.steer,0,3.3f);
                pitchNow=rollNow=steer=0;
            }
            g.map=map;g.heading=yaw;g.pitch=pitchNow;g.roll=rollNow;g.speed=speedNow;g.steer=steer;
            g.pace=paceNow;g.run=runNow;g.stride=strideNow;g.parkedMap=parkAt;g.parkedHeading=parkYaw;g.lean=lean;g.race=race;g.gate=gate;
            Seat133Parked(g,p.seat133Park);
            g.last=Coop16Now;g.track.Add(stamp,Coop16Now,at,yaw,id,weapon,(p.ride&64)!=0?-1:0);
            Hear85(g,in p);
            g.Weight134Track.Read(stamp,person,speedNow,p.stride,p.pose,
                (flags&(F16Walking|F16Down|F16Riding|F16Triumph))==F16Walking);
            g.Weight134Hit.Receive(p.pose);g.pose=p.pose;g.ride=p.ride;Coop29Protection(id,(flags&F16Down)!=0);Coop29HearPose(id,p.pose);
            // Only the authority knows which join owns this seat.
            if(!coop16Client&&Coop16MayPassOn(id,Coop29Channel.Movement)){
                p.generation124=coop16Gen[id];
                var relay=Coop16Begin16(C16Player);p.Write(relay);
                coop16.SendAll(relay.Data,relay.Length,false,id);
            }
        }

        // Only the authority assigns suffixes, including on simultaneous joins.
        void Name132Assign(int id,string requested){
            string name=requested;
            for(int number=2;;number++){
                bool taken=false;
                foreach(var peer in coop16.Peers){
                    if(!peer.Live||peer.Id==id||coop16ServerOn&&peer.Id==0)continue;
                    if(string.Equals(name,peer.Name,StringComparison.OrdinalIgnoreCase)){taken=true;break;}
                }
                if(!taken)break;
                string suffix=" "+number;
                name=requested.Substring(0,Math.Min(requested.Length,Net16Session.NameLength-suffix.Length)).TrimEnd(' ')+suffix;
            }
            if(id==0)coop16.Name132Host(name);
            else coop16.Peers[id].Name=name;
            var g=coop16Guests[id];
            g.name=name;g.label=null;
            coop16RosterClock=0;
        }

        // A guest may return just its own row. No other field is writable.
        void Name132Rename(string name){
            int id=Coop16Me;
            if(!coop16Client){Name132Assign(id,name);return;}
            var w=Coop16Begin16(C16Roster);
            w.Byte(1);w.Byte(id);w.Byte(coop16Guests[id].gen);w.Text(name,Net16Session.NameLength);w.U16(0);
            Coop16Send(w);
        }
        void Name132Request(int from,Net16Reader r){
            int count=r.Byte(),id=r.Byte(),gen=r.Byte();
            string name=r.Text(Net16Session.NameLength);
            int ping=r.U16();
            if(!r.Ok||r.Left!=0||count!=1||id!=from||gen!=coop16Gen[from]||ping!=0||Name132Error(name)!=null){
                r.Ok=false;return;
            }
            if(Coop16MayPassOn(from,Coop29Channel.News))Name132Assign(from,name);
        }

        void Coop16SendRoster(){
            coop16RosterClock-=.05f;if(coop16RosterClock>0)return;coop16RosterClock=1;
            var w=Coop16Begin16(C16Roster);
            w.Byte(coop16.Count-(coop16ServerOn?1:0));      // a server is nobody in the list
            foreach(var p in coop16.Peers)if(p.Live&&!(coop16ServerOn&&p.Id==0)){w.Byte(p.Id);w.Byte(coop16Gen[p.Id]);w.Text(p.Name,Net16Session.NameLength);w.U16((int)Mathf.Clamp(p.Ping,0,60000));}
            Coop16Send(w);
        }
        void Coop16HearRoster(Net16Reader r){
            int n=r.Byte(),seen=0;
            for(int i=0;i<n&&r.Ok;i++){
                int id=r.Byte(),gen=r.Byte();string name=r.Text(Net16Session.NameLength);int ping=r.U16();
                if(!r.Ok||id>=Net16Session.MaxPeers){r.Ok=false;return;}
                seen|=1<<id;
                var g=coop16Guests[id];
                if(id!=Coop16Me&&g.gen>=0&&g.gen!=gen){Coop16Say(g.name+" left");Coop16Forget(id);g=coop16Guests[id];}
                g.gen=gen;g.ping=ping;
                if(g.name!=name){
                    bool first=g.name.Length==0;
                    g.name=Net16Session.CleanName(name);g.label=null;
                    coop16.Peers[id].Name=g.name;
                    if(first&&id!=0&&id!=Coop16Me)Coop16Say(g.name+" is here");
                }
                if(id==Coop16Me)continue;
                g.here=true;
            }
            for(int id=0;id<coop16Guests.Length;id++)if((seen>>id&1)==0&&coop16Guests[id].here){
                Coop16Say(coop16Guests[id].name+" left");Coop16Forget(id);
            }
        }

        // ------------------------------------------------------------ drawing the others
        void Coop16PlayersFrame(float dt){
            town.passing.RemoveAll(coop16Mine);
            double now=Coop16Now;
            for(int id=0;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(!g.here||!g.heard||id==Coop16Me)continue;
                bool late=now-g.last>1.5;
                if(late&&Time.unscaledTime>coop16LineUntil)Coop16Say(g.name+" is lagging");
                var previous79=g.at;
                g.track.Sample(now,out g.at,out g.yaw);
                if(Coop29Phone(g)){
                    var delta=g.at-previous79;
                    if(delta.sqrMagnitude<400)g.travel+=delta.magnitude*Mathf.Sign(Vector2.Dot(new Vector2(delta.x,-delta.z),Direction(g.yaw)));
                }
                if(g.elapsed52>=0){
                    if(g.elapsed52>=g.boarding52.walk+Open18Long+Climb18Long+Shut18Long||
                       (g.flags&(F16Down|F16Triumph))!=0||g.person!=g.rigPerson||
                       (g.flags&F16Riding)!=0&&g.door127Driver<0)g.Stop52();
                    else if(g.boarding52.entering&&g.track.Shown<g.stamp52*.001){
                        g.at=g.boarding52.origin;g.yaw=g.heading;
                    }
                }
                if(g.Switch30Leaving!=null&&g.Switch30Leaving.Tick(dt))g.Switch30Leaving=null;
                Coop16ShowPlayer(g,dt);
                ShowEcho85(g,late);
            }
            coop16KnifeProps.Finish();
            if(Coop16Riding)Coop16RideAlong();
        }
        static readonly Predicate<Neighborhood.PassingCar> coop16Mine=c=>c.paint>=11004&&c.paint<12000;

        static byte Seat133Park(int layer,Overpasses.Deck deck)=>layer switch {
            -3=>2,-4=>3,_=>deck!=null?(byte)1:(byte)0
        };
        void Seat133Parked(Coop16Guest g,int surface){
            g.parkDeck124=surface==1?data.spans.At(g.parkedMap):null;
            g.seat133Interior=surface==2?-3:surface==3?-4:0;
        }
        void ParkPose124(Coop16Guest g,out Vector3 at,out Quaternion turn){
            // Sample the parked car's floor independently of the viewer's.
            if(g.seat133Interior!=0&&InteriorAt(g.parkedMap,g.seat133Interior,out var site)){
                at=new Vector3(g.parkedMap.x,site.Height-.012f,-g.parkedMap.y);
                Vector3 Point(Vector2 p)=>InteriorAt(p,g.seat133Interior,out var s)?
                    new Vector3(p.x,s.Height,-p.y):data.spans.Position(p,null);
                Vector3 Axis(Vector2 v)=>Point(g.parkedMap+v)-Point(g.parkedMap-v);
                var f=Direction(g.parkedHeading);
                var forward=Axis(f);
                turn=Quaternion.LookRotation(forward,Vector3.Cross(forward,Axis(new Vector2(-f.y,f.x))));
                return;
            }
            at=data.spans.Position(g.parkedMap,g.parkDeck124,-.012f);
            turn=data.spans.Rotation(g.parkedMap,g.parkedHeading,g.parkDeck124);
        }
        bool Seat124Near(Coop16Guest g)=>(g.map-player).sqrMagnitude<170*170;
        void Coop16ShowPlayer(Coop16Guest g,float dt){
            bool foot=(g.flags&F16Walking)!=0,triumph=(g.flags&F16Triumph)!=0,riding=(g.flags&F16Riding)!=0;
            var turn=foot?Quaternion.Euler(0,g.yaw*Mathf.Rad2Deg,0):Quaternion.Euler(g.pitch,g.yaw*Mathf.Rad2Deg,g.roll);
            bool near=(g.map-player).sqrMagnitude<300*300;
            bool phone=Coop29Phone(g);
            bool own=!foot&&!triumph&&!riding&&g.pose.pose!=Lake27BoatPose&&(g.flags&F16Other)==0;
            bool parked=!own&&(g.flags&F16Parked)!=0&&(g.parkedMap-player).sqrMagnitude<400*400;
            // A parked personal car and a borrowed car can be visible at the same time.
            g.seat124.shell=null;
            g.seat124.glass=windshield;
            var driver124=!phone&&Seat124Near(g)?g.seat124:null;
            if((!foot&&!triumph&&!riding&&!own&&g.pose.pose!=Lake27BoatPose||phone)&&near){
                if(!phone)g.travel+=g.speed*dt;
                var pose=Matrix4x4.TRS(g.at,turn,Vector3.one);
                // Their place already counts the height: the wheels go back down to the road.
                if(!phone){
                    g.motion.lean=Lean20Shape(g.type);
                    g.motion.Step(in pose,2.8f,dt);
                    g.motion.lift=Vector4.one*-g.takenLift;
                    Neighborhood.Motion18Give(in pose,in g.motion);
                }
                if(!Bus30Driver(g))town.passing.Add(new Neighborhood.PassingCar{type=g.type,seat124=driver124,cars128Id=phone?Cars128Phone(g.coop29Id):g.loan>=0?21000+g.loan:g.cars128Id,paint=11004+g.paint,travel=g.travel,braking=(g.flags&F16Braking)!=0,pose=pose});
            }
            bool shell=own&&near||parked;
            var shellAt=g.at;
            var shellTurn=turn;
            if(parked)ParkPose124(g,out shellAt,out shellTurn);
            if(shell&&g.shape78>=0){
                shell=false;
                var pose=Matrix4x4.TRS(shellAt,shellTurn,Vector3.one);
                if(!parked){
                    g.travel+=g.speed*dt;
                    g.motion.lean=Lean20Shape(g.shape78);g.motion.Step(in pose,2.8f,dt);
                    g.motion.lift=Vector4.one*-g.lift;Neighborhood.Motion18Give(in pose,in g.motion);
                }
                int spray78=coop29Dressed[g.coop29Id]?coop29Looks[g.coop29Id].paint:0;
                town.passing.Add(new Neighborhood.PassingCar{type=g.shape78,seat124=parked?null:driver124,cars128Id=Cars128Own(g.coop29Id,g.shape78),paint=11600+(spray78>0?5+spray78:g.finish+(g.faded124?Faded124:0)),travel=g.travel,
                    braking=!parked&&(g.flags&F16Braking)!=0,parked=parked,pose=pose,lift=parked?g.lift:0});
            }
            if(g.elapsed52<0&&g.open52.on&&Preview94(g.coop29Id,out _)<=0&&(g.bailKind70!=32||g.bailDoor70<=0||!near))g.Stop52();
            if(g.bailKind70!=0){
                g.travel+=g.bailSpeed70*dt;
                if(g.bailKind70==32&&(g.bailMap70-player).sqrMagnitude<400*400){
                    var pose=Matrix4x4.TRS(data.World(g.bailMap70),data.Orientation(g.bailMap70,g.bailYaw70),Vector3.one);
                    if(g.bailDoor70>0&&near){
                        int door=BailPanel70(Cars18.Body(g.type));
                        if(door>=0&&door<g.open52.door.Length){
                            if(!g.open52.on){
                                g.open52.on=true;Neighborhood.peers52.Add(g.open52);
                                System.Array.Clear(g.open52.door,0,g.open52.door.Length);
                            }
                            g.open52.at=pose.GetPosition();g.open52.door[door]=g.bailDoor70;
                        }
                    }
                    town.passing.Add(new Neighborhood.PassingCar{type=g.type,cars128Id=g.cars128Id,paint=11004+g.paint,travel=g.travel,pose=pose});
                }
            }
            if(shell){
                Coop16Shell(g);
                if(parked)shellAt.y+=g.lift;
                else g.travel+=g.speed*dt;
                g.shell.SetPositionAndRotation(shellAt,shellTurn);
                if(!parked)g.seat124.shell=g.shell;
                Summon124Wheels(g,parked,Wreck31At(Wreck31Own(g.coop29Id)));
            }
            if(shell){
                var damage=Wreck31At(Wreck31Own(g.coop29Id));
                int flats=damage?.DriveFlats??0;
                for(int i=0;i<4;i++)if(g.hubs[i])g.hubs[i].localScale=(flats&(1<<i))==0?Vector3.one:new Vector3(1.05f,.74f,.74f);
                bool burnt=damage?.exploded==true;
                if(g.wreck31Burnt!=burnt){
                    g.shell.GetComponentsInChildren(true,wreck31PeerPanels);
                    Wreck31Char(wreck31PeerPanels,burnt);g.wreck31Burnt=burnt;
                }
            }
            if(shell&&parked&&g.elapsed52<0&&(g.bailKind70==16||g.swing52.On))
                g.swing52.Pose(g.shell.GetChild(0),g.shellCoupe?doors18Coupe:doors18GT,g.shellCoupe?62:56,0,g.bailKind70==16?g.bailDoor70:0);
            if(g.shell&&g.shell.gameObject.activeSelf!=shell)g.shell.gameObject.SetActive(shell);
            Coop29Driver(g,phone&&near&&!Wreck31Dead(Wreck31Phone(g.coop29Id)),turn,dt);
            bool motorcycle=triumph&&!Bike29Peer(g);
            if(motorcycle&&near&&triumphModel){
                if(!g.bike){g.bike=Instantiate(triumphModel.gameObject,coop16Root).transform;Coop16Strip(g.bike);}
                g.bike.SetPositionAndRotation(g.at,turn);
            }
            if(g.bike&&g.bike.gameObject.activeSelf!=(motorcycle&&near))g.bike.gameObject.SetActive(motorcycle&&near);
            Coop16Body(g,foot,triumph,riding,turn,near,dt);
            Bike29ShowPeer(g,near,turn,dt);
            Idle133Peer(g,dt);
        }
        static void Coop16Strip(Transform root){
            foreach(var c in root.GetComponentsInChildren<Collider>(true))Destroy(c);
            foreach(var c in root.GetComponentsInChildren<Light>(true))c.enabled=false;
        }
        // A copy of the garage's own coupe or GT, in their paint, solid to our car.
        readonly System.Collections.Generic.List<MeshRenderer> wreck31PeerPanels=new System.Collections.Generic.List<MeshRenderer>(200);
        void Coop16Shell(Coop16Guest g){
            bool coupeNow=(g.flags&F16Coupe)!=0;
            if(g.shell&&g.shellCoupe==coupeNow&&g.shellFinish==g.finish)return;
            g.swing52.Stop();
            Coop29ReleaseShell(g);
            if(g.shell)Destroy(g.shell.gameObject);
            if(g.coat)Destroy(g.coat);
            var root=new GameObject("Coop16 car").transform;root.SetParent(coop16Root,false);
            var model=Instantiate((coupeNow?coupe:concept).gameObject,root).transform;
            model.localPosition=Vector3.zero;model.localRotation=Quaternion.identity;model.gameObject.SetActive(true);
            Coop16Strip(model);
            var mine=coupeNow?coachwork[14]:finish[11];
            g.coat=new Material(mine);
            ColorUtility.TryParseHtmlString("#"+finishes[g.finish],out var colour);g.coat.SetColor("_BaseColor",colour);Flaked18(g.coat,g.finish);
            foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                r.forceRenderingOff=false;
                var set=r.sharedMaterials;bool changed=false;
                for(int i=0;i<set.Length;i++)if(set[i]==mine){set[i]=g.coat;changed=true;}
                if(changed)r.sharedMaterials=set;
            }
            // The source model may be on compressed springs or a different ride height.
            g.hubs=new Transform[4];g.carriers=new Transform[4];g.hubHome=new Vector3[4];
            for(int i=0;i<4;i++){
                g.hubs[i]=model.Find((coupeNow?"Hub ":"Wheel ")+i);
                g.carriers[i]=model.Find((coupeNow?"Touring carrier ":"GT caliper ")+i);
                g.hubHome[i]=coupeNow?sockets[i]:Original(i);
            }
            Coop29FinishCar(g,model,coupeNow);
            g.wreck31Burnt=false;g.shell=root;g.shellCoupe=coupeNow;g.shellFinish=g.finish;
        }
        void Coop16Body(Coop16Guest g,bool foot,bool triumph,bool riding,Quaternion turn,bool near,float dt){
            if(g.rig==null||g.rigPerson!=g.person){
                if(g.rig!=null&&g.rig.body)Destroy(g.rig.body.gameObject);
                g.rig=new CastRig(g.person,coop16Root);g.coop29Style=false;g.rigPerson=g.person;
            }
            var rig=g.rig;
            if(g.coop29Phone)g.coop29Phone.gameObject.SetActive(false);
            if((g.flags&F16Down)==0||!near){Rag10End(g.coop29Fall);g.coop29Fall=null;}
            if(!near||!foot||riding||triumph||(g.flags&F16Down)!=0||g.coop29Fall!=null){
                if(g.elapsed52<0)rig.steps48.Clear48();
                if(g.swim30!=null){g.swim30.seen=g.swim30.swimming=false;g.swim30.pose.leaving=0;}
            }
            if(g.coop29Fall!=null){P1DrawDoll(g.coop29Fall);return;}
            bool boat=g.pose.pose==Lake27BoatPose;
            bool bus=g.bus30Ride>=0;
            int rideShape124=Coop29Phone(g)?g.type:-1;
            // Whose seat are they in?
            Vector3 at=g.at;Quaternion facing=turn;bool seated=!foot;
            if(riding){
                seated=true;
                if(bus){
                    var c=Bus30Find(g.bus30Ride);
                    if(c==null)near=false;
                    else{var pose=CarPose14(c);at=pose.GetPosition();facing=pose.rotation;}
                }else if(g.seat>=0&&g.seat<Net16Session.MaxPeers){
                    if(g.seat==Coop16Me){
                        boat=lake27Riding;
                        if(boat){var t=Lake27Boat.Live.body.transform;at=t.position;facing=t.rotation;}
                        else if(aboard14&&rideCar14!=null){var pose=CarPose14(rideCar14);at=pose.GetPosition();facing=pose.rotation;rideShape124=rideCar14.type;}
                        else{at=car.position;facing=car.rotation;if(Taken18)rideShape124=DrivenShape56;}
                    }else{
                        var d=coop16Guests[g.seat];at=d.at;facing=Quaternion.Euler(d.pitch,d.yaw*Mathf.Rad2Deg,d.roll);boat=d.pose.pose==Lake27BoatPose;
                        rideShape124=Seat133Shape(d);
                    }
                }else if(!Coop29Phone(g))near=false;
            }
            bool show=near&&Seat124Near(g);
            if(rig.body.gameObject.activeSelf!=show)rig.body.gameObject.SetActive(show);
            if(!show){g.Stop52();rig.steps48.Clear48();Shelter28Guest(g,null);return;}
            rig.body.localScale=Vector3.one;
            if(seated){
                g.seatClock=Mathf.Repeat(g.seatClock+dt,rig.seat.duration);
                bool driving52=!riding&&!triumph&&!boat&&!bus&&!Bus30Driver(g);
                bool borrowed=(g.flags&F16Other)!=0;
                int fleet78=borrowed?g.type:g.shape78;
                // A rare street car carries its coupe or GT body in the paint byte.
                int rare124=driving52&&borrowed?RareModel78(g.type,g.paint):-1;
                bool gt=rare124==1||!riding&&g.shape78<0&&(g.flags&(F16Coupe|F16Other))==0;
                var seat=triumph?new Vector3(0,.8f,-.25f):riding?new Vector3(0,.39f,.11f):gt?new Vector3(0,.266f,.499f):new Vector3(-.355f,.386f,.111f);
                var body52=driving52&&fleet78>=0&&rare124<0?Cars18.Body(fleet78):null;
                if(driving52&&fleet78>=0){
                    // Follow the same pitch and roll as the cushion and wheel.
                    var pose=Matrix4x4.TRS(at,facing,Vector3.one);
                    var cabin=g.motion.Body(in pose);
                    at=cabin.GetPosition();facing=cabin.rotation;
                    if(body52!=null)seat=body52.Seat+new Vector3(0,.088f,.005f);
                }
                if(bus)seat=Bus30Place(g.coop29Id);
                else if(boat)seat=riding?Coop29Passenger((g.ride>>4)&3,true):Lake27Table.Seat+new Vector3(0,.1f,.02f);
                else if(riding){
                    int place=(g.ride>>4)&3;
                    seat=rideShape124>=Cars18.Juniper124?Cars18.Passenger124(rideShape124,place):Coop29Passenger(place,false);
                }
                if(!triumph&&!riding&&!boat)seat+=Stature27.SeatShift(rig.stature);
                if(!triumph&&!boat)rig.body.localScale=Vector3.one*(gt?.85f:.9f);
                rig.body.SetPositionAndRotation(at,facing);
                rig.seat.Apply(g.seatClock/rig.seat.duration,1,.32f);
                rig.body.position+=at+facing*seat-rig.pelvis.position;
                if(driving52){
                    if(body52!=null)rig.body.position-=facing*Vector3.up*
                        Over18(rig,at,facing*Vector3.up,.239f*rig.WorldSize,body52.roofInside);
                    var column=body52?.Wheel??(gt?new Vector3(.001f,.653f,.934f):coupeColumn);
                    var hub=at+facing*column;
                    var rim=facing*(body52!=null?Quaternion.LookRotation(-Cars18.V(body52.wheelAxis)):Quaternion.Euler(20,0,0))
                        *Quaternion.AngleAxis(-g.steer*48.4f,Vector3.forward);
                    var across=rim*Vector3.right*(body52?.wheelSize??(gt?.144f:.177f));
                    PlaceArm(rig.left,hub-across,rim,facing);PlaceArm(rig.right,hub+across,rim,facing);
                }
                Shelter28Guest(g,null);
                Coop29Dress(g,rig,dt);
                PoseFriend52(g,turn,dt);
                return;
            }
            rig.body.SetPositionAndRotation(at,facing);
            if((g.flags&F16Down)!=0){
                Shelter28Guest(g,null);
                var launch=Hit132Push(Mathf.RoundToInt(g.stride*255));
                g.coop29Fall=Rag10Start(rig,rig.person.female?1:0,launch!=default?launch:turn*Vector3.forward*g.speed,default,default);
                int code80=Mathf.RoundToInt(g.pace*255);
                if(code80<96)Hit80(g.coop29Fall,g.person,code80,false);
                if(g.coop29Fall==null){rig.body.rotation=facing*Quaternion.Euler(-88,0,0);rig.body.position+=Vector3.up*.15f;}
                return;
            }
            CoopSteps48(g,rig,dt);
            PeerSteps76(g,rig,dt);
            Shelter28Guest(g,rig,dt);
            Coop29Dress(g,rig,dt);
            PoseFriend52(g,turn,dt);
        }
        void PoseFriend52(Coop16Guest g,Quaternion turn,float dt){
            var m=g.boarding52;
            if(g.elapsed52<0){
                PreviewPeer94(g);
                return;
            }
            if(m.rig!=g.rig){g.Stop52();return;}
            bool rider=g.door127Driver>=0;
            if(rider){
                if(!Door127Car(g.door127Driver,out var at,out var rotation,out _,out _,out _)||
                   (at-m.origin).sqrMagnitude>1){g.Stop52();return;}
                if(m.entering){m.origin=at;m.frame=rotation;}
            }else if(m.entering){m.origin=g.at;m.frame=turn;}
            float swing=m.Swing(g.elapsed52-m.walk);
            if(m.door>=0){
                var o=g.open52;o.at=m.origin;o.door[m.door]=swing;
                m.ReadPanel(o);
            }else if(rider){
                g.swing52.Pose(m.model,m.door127Coupe?doors18Coupe:doors18GT,m.door127Coupe?62:56,m.side<0?0:1,swing);
                m.ReadPanel(g.swing52);
            }else if(!m.bike94&&g.shell&&g.shell.gameObject.activeSelf){
                m.model=g.shell.GetChild(0);
                if(m.panel.box.size.z==0)m.panel=Doors18.PanelFor52(m.model,m.side<0?0:1);
                g.swing52.Pose(m.model,g.shellCoupe?doors18Coupe:doors18GT,g.shellCoupe?62:56,m.side<0?0:1,swing);
                m.ReadPanel(g.swing52);
            }
            m.Pose(this,m.origin,m.frame,g.elapsed52,dt);
            g.elapsed52=rider?g.elapsed52+dt:Door127Advance(m,g.elapsed52,dt);
        }
        void CoopSteps48(Coop16Guest g,CastRig rig,float dt){
            g.idle+=dt;
            var facing=rig.body.rotation;
            var point=new Vector2(g.at.x,-g.at.z);
            float level=0;
            bool wet=(g.flags&F16Indoors)==0&&Swim21Level(point,out level)&&level>g.at.y&&data.spans.At(point)==null;
            bool water=wet&&g.pose.pose is 14 or 15;
            if(water){rig.steps48.Clear48();rig.idle.Apply(g.idle/rig.idle.duration);}
            else if(g.pose.pose==16)rig.steps48.Clear48();
            else{
                rig.steps48.Weight134Copy=g.Weight134Track.Show(this,g,rig,dt);
                bool vault144=g.pose.pose==10&&g.pose.aim==Vault144Aim&&g.Vault144Forward!=default&&
                    (g.Vault144Edge-g.at).sqrMagnitude<30;
                float t=g.pose.phase/255f;
                float fraction=vault144?Mathf.Lerp(M10VaultFrom,M10VaultTo,t):t;
                FolkSteps48(rig,g.idle,dt,Mathf.Abs(g.speed),stride:g.stride,
                grounded:!(g.pose.pose is 11 or 12 or 13 or 27 or Coop29PronePose),action:g.pose.pose==28&&g.pose.aim is >=1 and <=64?0:g.pose.pose,fraction:fraction,guest:true);
                rig.steps48.Weight134Copy=null;
                if(vault144){
                    var edge=g.Vault144Edge;
                    rig.body.position+=Vector3.up*(Vault144Rise(fraction,g.Vault144Ground,edge.y)-rig.body.position.y);
                    Vault144Hand(rig,t,Vault144Point(rig,edge,g.Vault144Forward),g.Vault144Forward);
                }
            }
            Swim30PeerPose(g.swim30??=new Swim30Peer(),rig,point,g.at,facing,wet?level:g.at.y,g.pose.pose,dt);
        }
        // ------------------------------------------------------------ riding along
        // F on foot beside another player's car. True when the key was about that.
        static bool Coop29Phone(Coop16Guest g)=>(g.ride&64)!=0;
        static Vector3 Coop29Passenger(int seat,bool boat)=>boat?
            new Vector3(seat==1?-.32f:.32f,.45f,seat==0?.95f:-.16f):
            new Vector3(seat==1?-.36f:.36f,.39f,seat==0?.11f:-.82f);
        int Coop29SeatNumber(int driver){
            int n=Coop29Phone(coop16Guests[driver])?1:0;
            for(int i=0;i<Coop16Me;i++)if(coop16Guests[i].here&&coop16Guests[i].seat==driver)n++;
            return Mathf.Min(2,n);
        }
        bool RideDead124(int id)=>coop16Guests[id].pose.pose!=Lake27BoatPose&&Wreck31Dead(Wreck31Peer(id));
        readonly Coop16Guest door127Local=new();
        static int Seat133Shape(Coop16Guest d)=>Coop29Phone(d)||(d.flags&F16Other)!=0?d.type:d.shape78;
        bool Door127Car(int id,out Vector3 at,out Quaternion turn,out int shape,out Transform model,out bool coupe127){
            at=default;turn=default;shape=-1;model=null;coupe127=false;
            if((uint)id>=coop16Guests.Length)return false;
            if(id==Coop16Me){
                if(aboard14&&rideCar14!=null){
                    var pose=CarPose14(rideCar14);
                    at=pose.GetPosition();turn=pose.rotation;shape=rideCar14.type;
                    return true;
                }
                if(walking||aboard14||!car)return false;
                at=car.position;turn=car.rotation;shape=Taken18?DrivenShape56:-1;
                coupe127=touring;model=touring?coupe:concept;
            }else{
                var d=coop16Guests[id];
                if(d==null||!d.here||!d.heard||d.pose.pose==Lake27BoatPose||Bus30Driver(d))return false;
                at=d.at;turn=Quaternion.Euler(d.pitch,d.yaw*Mathf.Rad2Deg,d.roll);
                shape=Seat133Shape(d);
                if(Coop29Phone(d))return true;
                coupe127=(d.flags&F16Coupe)!=0;
                if(d.shell&&d.shell.childCount>0)model=d.shell.GetChild(0);
            }
            return shape>=0||model;
        }
        void Door127Ride(Coop16Guest rider,int id,int place,bool into,Vector3 outside){
            if(!Door127Car(id,out var at,out var turn,out int shape,out var model,out bool coupe127))return;
            var m=rider.boarding52;
            m.Capture(rider.rig,true);
            m.Begin(into,shape<0?null:Cars18.Body(shape),coupe127,model,at,turn,outside,place);
            rider.door127Driver=id;rider.elapsed52=0;
            if(m.door>=0){
                rider.open52.at=at;rider.open52.on=true;
                System.Array.Clear(rider.open52.door,0,rider.open52.door.Length);
                Neighborhood.peers52.Add(rider.open52);
            }
        }

        // The local rider has no driver transform. Use the same seat as the other screens.
        void Door127LocalPose(CastRig rig,float dt){
            var rider=door127Local;
            var m=rider.boarding52;
            if(rider.elapsed52>=m.walk+Open18Long+Climb18Long+Shut18Long)rider.Stop52();
            if(Coop16Riding&&!coop29OnBoat&&Door127Car(coop16Seat,out var at,out var turn,out int shape,out _,out _)){
                int place=Coop29SeatNumber(coop16Seat);
                var seat=shape>=Cars18.Juniper124?Cars18.Passenger124(shape,place):Coop29Passenger(place,false);
                rig.body.localScale=Vector3.one*.9f;
                rig.body.SetPositionAndRotation(at,turn);
                rig.seat.Apply(0,1,.32f);
                rig.body.position+=at+turn*seat-rig.pelvis.position;
            }
            if(rider.elapsed52>=0)PoseFriend52(rider,Quaternion.identity,dt);
        }
        // The rendered body trails the packet. Compare heights at the packet's map point.
        void Seat133Surface(Vector2 p,float y,out Overpasses.Deck deck,out BoltwoodSupport.Pose site){
            site=default;
            deck=data.spans.At(p);
            float gap=Mathf.Abs(y-data.Height(p));
            if(deck!=null){
                float delta=Mathf.Abs(y-data.spans.Position(p,deck).y);
                if(delta>gap)deck=null;
                else gap=delta;
            }
            var tunnels=data.tunnels;
            if(tunnels!=null&&WorldData.Cell(p)==ServiceTunnels.Cell){
                var bore=tunnels.Mouth(p);
                if(bore==null){
                    if(tunnels.east.Inside(p)&&Mathf.Abs(y-tunnels.east.Height(p))<gap){
                        bore=tunnels.east;gap=Mathf.Abs(y-bore.Height(p));
                    }
                    if(tunnels.south.Inside(p)&&Mathf.Abs(y-tunnels.south.Height(p))<gap)bore=tunnels.south;
                }
                if(bore!=null){site=bore.At(p);deck=null;}
            }else if(data.boltwood!=null&&data.boltwood.Sample(p,true,out var garage)&&
                     (data.boltwood.Opening(p)||Mathf.Abs(y-garage.Height)<gap)){
                site=garage;deck=null;
            }
        }
        bool Seat133Reach(Vector2 p,float y){
            Seat133Surface(p,y,out var deck,out var site);
            return floor==deck&&BoltwoodStep(p,out var step)&&step.Surface==site.Surface;
        }
        bool Seat133Exit(Vector2 p){
#if AMHERST_TESTS
            if(seat135Narrow&&Mathf.Abs(Vector2.Dot(p-player,seat135Wall))>.6f)return false;
#endif
            return !BridgeBarrier(p,.3f)&&!BoltwoodDoorBlocked(p)&&
                (floor==null||floor.Contains(p)&&!floor.Contact(p,.3f,true))&&
                BoltwoodStep(p,out var step)&&step.Surface==boltwoodPose.Surface;
        }
        bool Seat135Landing(Coop16Guest driver,Vector2 side,bool voluntary,out Vector2 stand){
            int place=Coop29SeatNumber(coop16Seat);
            for(int i=0;i<2;i++,side=-side){
                stand=driver.map+side;
                if(voluntary&&activePerson!=null&&!Move10Limp){
                    door127Local.rig=activePerson;
                    var outside=BoltwoodAt(stand,out var site)?new Vector3(stand.x,site.Height,-stand.y):data.spans.Position(stand,floor);
                    Door127Ride(door127Local,coop16Seat,place,false,outside);
                    if(door127Local.elapsed52>=0){
                        var motion=door127Local.boarding52;
                        var mark=Move10Map(motion.origin+motion.frame*motion.stand);
                        if((mark-driver.map).sqrMagnitude>1&&Seat133Exit(mark)){stand=mark;return true;}
                        door127Local.Stop52();
                    }
                }
                if(Seat133Exit(stand)&&(voluntary||Seat133Exit(driver.map+side*.5f)))return true;
            }
            stand=driver.map;
            if(voluntary)return false;
            // A lost driver cannot wait for more room. Follow clear ground past either bumper.
            for(int i=0;i<16;i++){
                var step=Direction(driver.heading+(i%2)*Mathf.PI+(i/2)*Mathf.PI/8)*.4f;
                for(int j=1;j<=9;j++){
                    var p=driver.map+step*j;
                    if(!Seat133Exit(p))break;
                    if(j==9){stand=p;return true;}
                    if((p-driver.map).sqrMagnitude>(stand-driver.map).sqrMagnitude)stand=p;
                }
            }
            return true;
        }
        bool Coop16Door(){
            if(!coop16On)return false;
            if(Coop16Riding){
                var d=coop16Guests[coop16Seat];
                if(Mathf.Abs(d.speed)>BailSpeed70){BailPassenger70(d);return true;}
                Coop16GetOut(true,voluntary:true);
                return true;
            }
            if(!walking||aboard14||Move10Busy&&!Swim21Swimming||Move10Limp||Lake27Mounted)return false;
            float best=4;int found=-1;
            for(int id=0;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(!g.here||!g.heard||id==Coop16Me||!Coop29Phone(g)&&(g.flags&(F16Walking|F16Triumph|F16Riding))!=0||Mathf.Abs(g.speed)>2)continue;
                float d=Vector2.Distance(player,g.map);
                if(d<best&&!RideDead124(id)&&(g.pose.pose==Lake27BoatPose?!BoltwoodBelow&&floor==null:
                    Seat133Reach(g.map,guestY73[id]))){best=d;found=id;}
            }
            if(found<0||floor==parkFloor&&BoltwoodBelow==boltwoodParked&&
                (!BoltwoodBelow||InteriorLayer(boltwoodPose.Surface)==parkedInterior)&&(parked-player).magnitude<best)return false;
            coop29OnBoat=coop16Guests[found].pose.pose==Lake27BoatPose;
            if(coop29OnBoat)Lake27Hold(true);
            Swim21Reset();coop16Seat=found;speed=pace=runWeight=0;cruise=false;move10Live=false;
            if(!coop29OnBoat&&activePerson!=null){
                door127Local.rig=activePerson;
                Door127Ride(door127Local,found,Coop29SeatNumber(found),true,activePerson.pelvis.position);
                board18Asked=false;
            }
            Tell(Pad16Hints.Either("    /    {EnterExit} to get out","    /    {Board} to get out"),literal:"Riding with "+coop16Guests[found].name);
            return true;
        }
        bool coop29OnBoat;
        void Coop16GetOut(bool told,bool voluntary=false){
            if(coop16Seat<0)return;
            bool left127=!coop29OnBoat&&Coop29SeatNumber(coop16Seat)==1;
            door127Local.Stop52();
            var d=coop16Guests[coop16Seat];
            var side=Direction(d.heading+Mathf.PI*.5f)*(forceSide94<0||forceSide94==0&&left127?-1.9f:1.9f);
            if(coop29OnBoat){
                floor=null;boltwoodPose=default;
                player=lastPose=town.Blocked(d.map+side,.3f)?d.map-side:d.map+side;
            }else{
                var oldFloor=floor;var oldSite=boltwoodPose;var oldPlayer=player;
                Seat133Surface(d.map,guestY73[d.coop29Id],out floor,out boltwoodPose);
                player=d.map;
                if(!Seat135Landing(d,side,voluntary,out var stand)){
                    player=oldPlayer;floor=oldFloor;boltwoodPose=oldSite;
                    Tell("Find a little more room to park");
                    return;
                }
                if(BoltwoodStep(stand,out var step))boltwoodPose=step;
                player=lastPose=stand;
                if(activePerson!=null)activePerson.body.localScale=Vector3.one;
                if(voluntary)board18Asked=false;
            }
            coop16Seat=-1;
            walker.gameObject.SetActive(true);
            if(coop29OnBoat){
                coop29OnBoat=false;Lake27Hold(false);
                walker.rotation=Quaternion.Euler(0,heading*Mathf.Rad2Deg,0);
                if(Move10On){
                    Move10Begin();
                    if(town.Swim21Surface(player,out float level))Coop29EnterWater(player,level);
                }
            }
            ReleaseCamera();
        }
        void Coop16RideAlong(){
            if(RideDead124(coop16Seat)){Coop16GetOut(true);return;}
            var d=coop16Guests[coop16Seat];
            if(d.here&&d.bailKind70!=0){BailPassenger70(d);return;}
            if(!d.here||coop29OnBoat!=(d.pose.pose==Lake27BoatPose)||!Coop29Phone(d)&&(d.flags&(F16Walking|F16Triumph|F16Riding))!=0){Coop16GetOut(true);return;}
            if(Coop29Phone(d)){
                int rank=0;
                for(int i=0;i<Coop16Me;i++)if(coop16Guests[i].here&&coop16Guests[i].seat==coop16Seat)rank++;
                if(rank>=2){Coop16GetOut(true);Tell("No more room");return;}
            }
            var map=new Vector2(d.at.x,-d.at.z);
            player=lastPose=map;walking=true;
            if(!coop29OnBoat)Seat133Surface(d.map,guestY73[d.coop29Id],out floor,out boltwoodPose);
            heading+=Angle(heading,d.yaw)*Mathf.Min(1,Time.unscaledDeltaTime*3);bodyAngle=heading;
            walker.gameObject.SetActive(coop29OnBoat||Door127Car(coop16Seat,out _,out _,out _,out _,out _));
            if(coop29OnBoat&&activePerson!=null){
                var rig=activePerson;
                walker.SetPositionAndRotation(d.at,Quaternion.Euler(d.pitch,d.yaw*Mathf.Rad2Deg,d.roll));
                if(rig.body.parent!=walker)rig.body.SetParent(walker,false);
                rig.body.localPosition=Vector3.zero;rig.body.localRotation=Quaternion.identity;
                rig.seat.Apply(0);
                rig.pelvis.position=walker.TransformPoint(Coop29Passenger(Coop29SeatNumber(coop16Seat),true));
            }
            var turn=Quaternion.Euler(0,d.yaw*Mathf.Rad2Deg,0);
            HoldCamera(d.at+turn*new Vector3(0,2.4f,-6.4f),d.at+turn*new Vector3(0,.9f,5),58);
        }

        // ------------------------------------------------------------ maps and names
        internal bool Coop16Player(int id,out Vector2 map,out Color colour){
            map=default;colour=default;
            if(!coop16On||id==Coop16Me)return false;
            var g=coop16Guests[id];if(!g.here||!g.heard)return false;
            map=g.map;colour=coop16Colors[id];return true;
        }
        void Coop16Names(){
            if(!coop16On||lens==null)return;
            for(int id=0;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(!g.here||!g.heard||id==Coop16Me||(g.map-player).sqrMagnitude>40*40)continue;
                var head=g.at+Vector3.up*((g.flags&F16Walking)!=0?2.1f*(g.rig?.stature??1):1.9f);
                var p=lens.WorldToScreenPoint(head);
                if(p.z<=0)continue;
                float x=p.x/scale,y=H-p.y/scale;
                float width=Mathf.Max(132,14*g.name.Length+12);
                x-=width*.5f;
                Fill(x,y-22,width,20,new Color(.018f,.03f,.044f,.8f));Fill(x,y-2,width,2,coop16Colors[id]);
                Center(g.name,x,y-22,width,20,13,Milk,bold);
                if(Talk132Speaking(id))Talk132Bars(x+width+4,y-19,Talk132Level(id));
            }
        }
    }
}
