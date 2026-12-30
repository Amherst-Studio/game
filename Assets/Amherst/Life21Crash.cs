using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        enum Life21Stage { Idle,Approach,Miss,Hit,Shock,Out,Look,Talk,Call,Quarrel,Watch,Back,Leave }
        struct Life21Driver {
            public Neighbor car;
            public int uid,actor,way;
            public float still,phone,side;
            internal float shove129Wait;
            public bool broken,inside,exited,stolen,phoning;
            public Vector2 door,corner,kerb,gate,spot;
        }
        struct Life21Wreck {
            public Neighbor car;
            public int uid;
            public float unseen,traffic128Retry;
        }
        readonly Life21Driver[] life21Pair=new Life21Driver[2];
        readonly Life21Wreck[] life21Left=new Life21Wreck[2];
        enum Life21Refusal { Gate, Slots, Range, Sight, Pair, Bend, Ground, Traffic, Room, Repeat, Braking, Count }
        readonly int[] life21Refused=new int[(int)Life21Refusal.Count];
        Life21Stage life21Stage;
        Vector2 life21At,life21Dir,life21Stand;
        float life21Time,life21Since,life21InterruptedAt,life21Brake,life21Target,life21Turn,life21Delay,life21Closing;
        int life21Frame,life21Talker,life21Ticket,life21Push;
        bool life21Near,life21Braking,life21Pushed,life21Quarrel;
        string life21Cause;
        Vector3 life21Point;

        static Vector2 Life21Right(Vector2 dir)=>new Vector2(-dir.y,dir.x);
        bool Life21Valid(Neighbor c,int uid)=>c!=null&&c.uid==uid&&traffic.Contains(c);
        Crash8Car Life21Loose(Neighbor c){
            if(c==null||(uint)(c.crash8-1)>=crash8Cars.Length)return null;
            var s=crash8Cars[c.crash8-1];
            return s!=null&&s.active&&s.car==c&&s.uid==c.uid?s:null;
        }
        bool Life21Rests(Neighbor c,float speedSquared=.01f){
            if(c.life21==0)return false;
            var s=Life21Loose(c);
            return s!=null&&s.body.linearVelocity.sqrMagnitude<speedSquared&&(s.body.rotation*Vector3.up).y>.9f;
        }
        bool Life21Drives(Neighbor c,float dt)=>c.life21==1&&life21Stage!=Life21Stage.Idle;
        // Move both cars together after TrafficTick. Their relative speed and bumper gap
        // must come from the same instant, regardless of the order of the traffic list.
        bool Life21Route(Neighbor c)=>c.road?.points!=null&&(uint)c.to<c.road.points.Length&&(c.step==1||c.step==-1);
        bool Life21Candidate(Neighbor c)=>Life21Route(c)&&c.duty22==Duty22.None&&c.manners22.job==Job22.Car&&c.manners22.move==Move22.Lane&&!c.ride14&&!c.gone&&!c.curving&&!c.held&&c.holdFor<=0&&
            c.stops128Wait<=0&&c.holding<0&&c.crash8==0&&c.crash8Past==0&&c.crash8Swerve==0&&c.crash8Want==0&&
            c.crash8Blend==default&&c.deck==null&&c.type!=8&&c.type!=10&&c.type!=11&&c.walk12Hit<=0;
        // A straight map segment can still have a bend around kerbside parking.
        bool Life21Aligned(Neighbor a,Neighbor b)=>Vector2.Dot(a.forward,b.forward)>.995f&&
            Mathf.Abs(Vector2.Dot(a.lane-b.lane,Life21Right(a.forward)))<=.55f;
        bool Life21Straight(Neighbor c){
            if(c.planned&&ToNode(c)<34)return false;
            var q=carProbe;
            q.position=c.position;q.to=c.to;q.road=c.road;q.step=c.step;q.offset=c.offset;
            for(int i=1;i<=3;i++){
                Advance(q,7);
                var p=TrafficLane(q,q.position,q.to,out var dir);
                if(Vector2.Dot(dir,c.forward)<=.995f||(p-c.lane-c.forward*(7*i)).sqrMagnitude>1)return false;
            }
            return true;
        }
        bool Life21Ground(Vector2 p)=>Physics.Raycast(data.World(p,.32f),Vector3.down,.75f,GroundSpray18,QueryTriggerInteraction.Ignore);
        bool Life21ClearRoad(Neighbor a,Neighbor b){
            var right=Life21Right(a.forward);
            var own=(walking?parkedMap:player)-b.lane;
            float behind=-Vector2.Dot(own,b.forward);
            if(own.sqrMagnitude<484||(player-b.lane).sqrMagnitude<484||
               behind>=0&&behind<40&&Mathf.Abs(Vector2.Dot(own,right))<2.5f)return false;
            foreach(var c in traffic){
                if(c==a||c==b||c.deck!=null)continue;
                var rel=c.lane-a.lane;
                float along=Vector2.Dot(rel,a.forward);
                if(along> -Vector2.Distance(a.lane,b.lane)&&along<12&&Mathf.Abs(Vector2.Dot(rel,right))<3)return false;
            }
            for(int i=0;i<Valley.WalkerCount&&i<Valley.Walkers.Length;i++){
                var rel=Valley.Walkers[i].map-a.lane;
                float along=Vector2.Dot(rel,a.forward);
                if(along> -20&&along<21&&Mathf.Abs(Vector2.Dot(rel,right))<1.65f)return false;
            }
            return true;
        }
        // Onlookers may already be on the pavement when the drivers get out: they are not in the way of choosing it.
        static readonly float[] life21Along={0,1.5f,-1.5f,3,-3,4.5f,-4.5f,6,-6};
        bool Life21Standing(Vector2 at,Vector2 dir){
            var right=Life21Right(dir);
            foreach(float along in life21Along)for(float d=1.5f;d<=8;d+=.5f){
                var p=at+dir*along+right*d;
                if(ParkedAt(p,.3f))break;
                var front=p+dir*.75f;var rear=p-dir*.75f;
                if(folkWalks.Kind(p)==FolkWalks.Walk&&folkWalks.Kind(front)==FolkWalks.Walk&&folkWalks.Kind(rear)==FolkWalks.Walk&&
                   StreetClear(p)&&StreetClear(front)&&StreetClear(rear)){
                    life21Stand=p;return true;
                }
            }
            return false;
        }
        string Life21Reason(Vector2 at){
            if(Valley.Rain>.15f)return "slid";
            foreach(var f in folks)if(f.alive&&(f.map-at).sqrMagnitude<36)return "walker";
            return (at-new Vector2(-484.35f,1550.35f)).sqrMagnitude<150*150?"tourist":"phone";
        }
        float Life21Bumpers(Neighbor a,Neighbor b)=>BoxGap(b.lane,b.forward,BodyLength(b),BodyWidth(b),
            a.lane,a.forward,BodyLength(a),BodyWidth(a),out _);
        bool Life21Ride=>aboard14||rideCar14!=null&&ride14.Wanted;
        void Life21Find(){
            if(!Living||!crash8Built||Life21Ride||crash8Dents>2){
                life21Refused[(int)Life21Refusal.Gate]++;return;
            }
            int free=0;
            foreach(var s in crash8Cars)if(s==null||!s.active)free++;
            if(free<6){life21Refused[(int)Life21Refusal.Slots]++;return;}
            bool visible=life21Search[1]<=15;
            foreach(var a in traffic){
                if(a.life21!=0||Crash8Shell(a)!=null||!Life21Candidate(a))continue;
                float d=(a.lane-player).sqrMagnitude;
                if(d<35*35||d>(visible?70*70:60*60)){life21Refused[(int)Life21Refusal.Range]++;continue;}
                if(visible==Life21Hidden(a.lane)||visible&&!Street13Line(player,a.lane)){life21Refused[(int)Life21Refusal.Sight]++;continue;}
                foreach(var b in traffic){
                    if(a==b||b.road!=a.road||b.step!=a.step||b.life21!=0||Crash8Shell(b)!=null||b.speed<7.5f||
                       !Life21Candidate(b))continue;
                    float gap=Vector2.Dot(a.lane-b.lane,a.forward);
                    if(gap<9||gap>16||!Life21Aligned(a,b)){
                        life21Refused[(int)Life21Refusal.Pair]++;continue;
                    }
                    if(!Life21Straight(a)||!Life21Straight(b)){life21Refused[(int)Life21Refusal.Bend]++;continue;}
                    if(!Life21ClearRoad(a,b)){life21Refused[(int)Life21Refusal.Traffic]++;continue;}
                    if(!town.Resident(Cell(a.lane))||!town.Resident(Cell(b.lane))||!Life21Ground(a.lane)||!Life21Ground(b.lane)){life21Refused[(int)Life21Refusal.Ground]++;continue;}
                    var at=a.lane+a.forward*(a.speed*a.speed/16-BodyLength(a)*.5f);
                    string cause=Life21Reason(at);
                    if(Life21Event(at)||!Life21Novel(at,cause)){life21Refused[(int)Life21Refusal.Repeat]++;continue;}
                    if(!Life21Standing(at,a.forward)){life21Refused[(int)Life21Refusal.Room]++;continue;}
                    float brake=Valley.Rain>.15f?4.5f:7;
                    bool miss=Valley.Hash01(a.uid^b.uid,life21Serial+21)>(life21Misses==0?.2f:life21Misses==1?.5f:.9f);
                    float target=miss?0:5.5f+2*Valley.Hash01(b.uid,212);
                    float remaining=Life21Bumpers(a,b)+a.speed*a.speed/16;
                    float need=(b.speed*b.speed-target*target)/(2*brake);
                    // The target is a closing speed only after A comes to rest.
                    float contact=(remaining-need)/b.speed+(b.speed-target)/brake;
                    // Reserve enough space even if both cars later fail their lane tests.
                    if(!miss&&(life21Left[0].car!=null||life21Left[1].car!=null)){
                        life21Refused[(int)Life21Refusal.Slots]++;continue;
                    }
                    if(remaining<need+(miss?.8f+.3f*b.speed:0)||contact>3.4f||!miss&&contact<a.speed/8+.08f){
                        life21Refused[(int)Life21Refusal.Braking]++;continue;
                    }
                    Life21Start(1,at,cause);
                    life21At=at;life21Dir=a.forward;life21Cause=cause;
                    life21Brake=brake;life21Target=target;life21Near=miss;life21Braking=false;
                    life21Since=life21Push=0;life21Pushed=false;life21Ticket=-1;
                    life21Quarrel=Valley.Hash01(a.uid,219)<Life21CrashQuarrel;
                    a.life21=b.life21=1;
                    life21Pair[0]=new Life21Driver{car=a,uid=a.uid,actor=-1,inside=true};
                    life21Pair[1]=new Life21Driver{car=b,uid=b.uid,actor=-1,inside=true};
                    Life21Change(Life21Stage.Approach);
                    return;
                }
            }
        }

        void Life21Change(Life21Stage next){
            if(life21Stage==Life21Stage.Quarrel&&next!=Life21Stage.Quarrel&&life21Ticket>=0){
                bool complete=true;
                Life21DisputeState(life21Ticket,ref complete);
                if(!complete)Life21DisputeDrop();
                life21Ticket=-1;
            }
            if(life21ProbeMode&&next==Life21Stage.Back)Debug.Log(System.FormattableString.Invariant(
                $"LIFE21 back from {life21Stage} at {life21Time:F1} s, drivers at step {life21Pair[0].way}/{life21Pair[1].way}"));
            life21Stage=next;life21Time=0;life21Frame=0;
#if AMHERST_TESTS
            if(life21Audit!=null)life21Audit.entered|=1<<(int)next;
#endif
            if(next==Life21Stage.Talk){life21Turn=0;life21Talker=life21Cause=="tourist"?1:0;}
            if(next==Life21Stage.Approach)life21InterruptedAt=-1;
            if(next==Life21Stage.Back){
                Life21GatherDrop();
                for(int i=0;i<2;i++){
                    ref var d=ref life21Pair[i];
                    if(d.car!=null&&d.exited&&!d.inside&&Life21Has(d.actor,out _)){
                        d.way=0;
                        shove129Routes[i].count=0;
                        shove129Routes[i].retry=0;
                        life21Cast[d.actor].moving=false;
                        life21Cast[d.actor].stalls=0;
                    }
                    Life21Pose_(d.actor,Life21Pose.None);
                }
            }
            if(next==Life21Stage.Leave){
                life21Delay=0;
                foreach(var d in life21Pair){
                    var s=Life21Loose(d.car);
                    if(s!=null)s.wreck=false;
                }
            }
        }
        bool Life21Blocked(Neighbor c,float meters){
            if(meters<=0)return false;
            var next=c.lane+c.forward*(meters+.15f);
            return SolidBlocks(c,next,c.forward,c.deck)||Collide16Blocks(c,next,c.forward)||
                Crash8Limit(c,meters)<meters||Street13Limit(c,meters)<meters;
        }
        void Life21Horn(Neighbor b){
            if(b.crash8!=0)return;
            b.hornIn=1.2f;Sound(b,1,.85f);
        }
        void Life21Approach(float dt){
            var a=life21Pair[0].car;var b=life21Pair[1].car;
            if(life21Time>3.5f||crash8Dents>2||!town.Resident(Cell(a.lane))||!town.Resident(Cell(b.lane))||!Life21Candidate(a)||!Life21Candidate(b)||!Life21ClearRoad(a,b)||
               a.road!=b.road||a.step!=b.step||Vector2.Dot(a.forward,b.forward)<=.995f){
                Life21Finish("blocked");return;
            }
            float gap=Life21Bumpers(a,b);
            float remaining=gap+a.speed*a.speed/16;
            float threshold=(b.speed*b.speed-life21Target*life21Target)/(2*life21Brake)+(life21Near?.8f:0);
            float coast=life21Braking?0:Mathf.Clamp((remaining-threshold)/Mathf.Max(.1f,b.speed),0,dt);
            if(coast<dt&&!life21Braking){
                life21Braking=true;Life21Noise(b.lane,Life21Sound.Skid);
            }
            float va=Mathf.Max(0,a.speed-8*dt),vb=Mathf.Max(0,b.speed-life21Brake*(dt-coast));
            float da=(a.speed+va)*.5f*dt,db=b.speed*coast+(b.speed+vb)*.5f*(dt-coast);
            if(life21Near)db=Mathf.Min(db,Mathf.Max(0,gap+da-.45f));
            if(Life21Blocked(a,da)||Life21Blocked(b,db)){Life21Finish("obstacle");return;}
            a.braking=true;b.braking=life21Braking;
            a.speed=va;b.speed=vb;
            if(!life21Near&&gap<.12f+db-da&&vb>va){
                if(!Life21Ground(a.lane)||!Life21Ground(b.lane)){Life21Finish("ground");return;}
                if(Crash8Wake(a)&&Crash8Wake(b)){
                    life21Misses=0;life21Closing=vb-va;
                    life21At=a.lane-a.forward*(BodyLength(a)*.5f);
                    life21Point=data.World(life21At,.74f);
                    Life21Change(Life21Stage.Hit);
                    var dir=new Vector3(a.forward.x,0,-a.forward.y);
                    for(int k=0;k<6;k++)
                        Crash8Emit(Crash8Sparky,life21Point,dir*2+Crash8Scatter()*3+Vector3.up*2,.07f,.32f);
                    Life21Heard(life21Closing>6.5f?"car/bump_hard":"car/bump_mid",life21At,0);
                    Net124StreetCue(Net124Crash,life21At,0,life21Closing>6.5f);
                    Life21Noise(life21At,Life21Sound.Crash);
                    Life21Gather(life21At,4,30);return;
                }
                if(a.crash8!=0)Crash8Release(a.crash8-1);
                if(b.crash8!=0)Crash8Release(b.crash8-1);
                a.speed=b.speed=0;life21Near=true;
            }else{
                MoveCar(a,da);PoseCar(a);MoveCar(b,db);PoseCar(b);
            }
            if(life21Near&&b.speed<.1f){
                life21Misses++;Life21Change(Life21Stage.Miss);Life21Horn(b);
            }
        }
        void Life21Hit(){
            int i=life21Frame++;
            if((uint)i>=life21Pair.Length){Life21Finish("hit frame");return;}
            var s=Life21Loose(life21Pair[i].car);
            if(s==null){Life21Finish("lost body");return;}
            var normal=new Vector3(life21Dir.x,0,-life21Dir.y)*(i==0?-1:1);
            var vehicle=Wreck31Lane(s.car);
            Deform124Impact(vehicle,Deform124Local(vehicle,life21Point,-normal,life21Closing),Wreck31Damage.Energy(life21Closing),-1);
            if(i==0)return;
            int places=0;
            foreach(var w in life21Left)if(w.car==null)places++;
            for(int j=0;j<2;j++){
                ref var d=ref life21Pair[j];
                var loose=Life21Loose(d.car);
                d.broken=places>0&&Valley.Hash01(d.uid,215)<.25f;
                if(d.broken)places--;
                loose.damage=d.broken?3:1;loose.wreck=true;
                d.phone=25+35*Valley.Hash01(d.uid,216);
            }
            Life21Change(Life21Stage.Shock);
        }
        bool Life21Paired(Neighbor c)=>c!=null&&c.life21==1&&
            life21Pair[0].car?.uid==life21Pair[0].uid&&life21Pair[1].car?.uid==life21Pair[1].uid&&
            (life21Pair[0].car==c||life21Pair[1].car==c);
        bool Life21Beside(Neighbor passing,Neighbor other){
            if(passing.crash8Past==0||!Life21Paired(other))return false;
            return passing.crash8Past==life21Pair[life21Pair[0].car==other?1:0].uid;
        }
        float Life21Extra(Neighbor wreck)=>Life21Paired(wreck)?24:0;
        float Life21Round(Neighbor passing,Neighbor wreck){
            if(!Life21Paired(wreck))return float.PositiveInfinity;
            var c=life21Pair[life21Pair[0].car==wreck?1:0].car;
            var right=Life21Right(passing.forward);
            float half=.5f*(BodyLength(c)*Mathf.Abs(Vector2.Dot(c.forward,right))+BodyWidth(c)*Mathf.Abs(Vector2.Dot(c.forward,passing.forward)));
            return Vector2.Dot(c.lane-passing.lane,right)-half-BodyWidth(passing)*.5f-.45f;
        }
        bool Life21Queue(out bool stuck){
            bool passing=false,beside=false;stuck=false;
            // Drivers ready to leave wait for whoever is going round them, but not for a car that is stuck there itself:
            // it waits for them, and both stood until the scene ran out of time.
            bool leaving=life21Stage==Life21Stage.Leave&&life21Time>=12;
            foreach(var c in traffic){
                if(c.life21!=0||c.deck!=null)continue;
                var delta=c.lane-life21At;
                float along=Vector2.Dot(delta,life21Dir),side=Mathf.Abs(Vector2.Dot(delta,Life21Right(life21Dir)));
                // Crash8Offset can turn only .7 m per metre rolled. A normal
                // 7.25 m queue gap can leave less than 1.3 m to turn before
                // Crash8Limit stops the passer. Brake at 12.5 m plus stopping distance.
                if(c.crash8==0&&c.crash8Past==0&&side<1.9f&&along<0&&Vector2.Dot(c.forward,life21Dir)>.9f){
                    var rear=life21Pair[1].car??life21Pair[0].car;
                    if(rear!=null&&Standing14(rear)){
                        float gap=Vector2.Dot(rear.lane-c.lane,c.forward);
                        if(gap>0&&gap<=12.5f+c.speed*c.speed/(c.ride14?28:20)){
                            c.stops128Wait=Mathf.Max(.15f,c.stops128Wait);
#if AMHERST_TESTS
                            c.stops129HeldBy=rear.uid;
#endif
                        }
                    }
                }
                bool stands=leaving&&c.speed<.4f&&(c.stuck>6||life21Time>=30);
                if(!stands&&c.crash8Past!=0&&(c.crash8Past==life21Pair[0].uid||c.crash8Past==life21Pair[1].uid))passing=true;
                if(!stands&&side>1.5f&&side<5&&Mathf.Abs(along)<9)beside=true;
                if(c.stuck>45&&side<5&&Mathf.Abs(along)<60&&along*Vector2.Dot(c.forward,life21Dir)<0)stuck=true;
            }
            return passing||beside;
        }

        // The way to the pavement: past the bumper, and along the parked cars to the first gap between them.
        bool Life21Gap(Vector2 end,Vector2 away,Vector2 right,out Vector2 kerb,out Vector2 gate){
            for(float s=0;s<=9;s+=.75f){
                // Stay behind the bumper until the gap. A diagonal cuts through parked cars.
                kerb=end+away*s;
                for(float d=0;d<=8.6f;d+=.4f){
                    gate=kerb+right*d;
                    if(ParkedAt(gate,.3f)||FolkBumps(kerb,gate))break;
                    if(d<1.6f)continue;
                    if(folkWalks.Kind(gate)==FolkWalks.Walk&&folkWalks.Kind(gate+right*.4f)==FolkWalks.Walk)return true;
                }
            }
            kerb=gate=end+right*1.6f;           // no pavement here: the edge of the road
            return !ParkedAt(kerb,.3f);
        }
        // From where the car is now: it may have been pushed since its driver got out.
        bool Life21Points(int i){
            ref var d=ref life21Pair[i];
            var c=d.car;var right=Life21Right(c.forward);          // a loose car's lane and heading are its body's
            d.door=c.lane+right*((BodyWidth(c)*.5f+.42f)*d.side);
            var end=c.lane+c.forward*((BodyLength(c)*.5f+.65f)*(i==0?1:-1));
            d.corner=end+right*(1.45f*d.side);
            return Life21Gap(end,c.forward*(i==0?1:-1),right,out d.kerb,out d.gate);
        }
        bool Life21Door(int i){
            ref var d=ref life21Pair[i];
            var c=d.car;var right=Life21Right(c.forward);
            float side=-1;                  // the driver's own door, the other one when traffic keeps coming
            if(life21Time>6)side=1;
            d.side=side;
            if(!Life21Points(i))return false;
            var door=d.door;
            d.spot=life21Stand+life21Dir*(i==0?.75f:-.75f);
            if(ParkedAt(d.corner,.3f)||!Life21Rests(c))return false;
            // Do not open into an overtaking car or moving oncoming traffic.
            foreach(var other in traffic){
                if(other==c||other.deck!=null)continue;
                var rel=door-other.lane;
                float along=Vector2.Dot(rel,other.forward);
                if(along< -3||along>3+other.speed*1.5f)continue;
                if(Mathf.Abs(Vector2.Dot(rel,Life21Right(other.forward)))<BodyWidth(other)*.5f+.6f)return false;
            }
            var seat=c.lane+right*(.36f*side);
            d.actor=Life21Make(seat,Heading(c.forward),1,12,Life21SeatLift);
            if(d.actor<0)return false;
            ref var a=ref life21Cast[d.actor];
            a.slide=1;a.slid=0;a.seat=seat;a.door=door;
            if(Life21Has(d.actor,out var driver))Drivers23StepOut(c,driver);
            d.exited=true;d.inside=false;d.way=0;
            Life21Pose_(d.actor,Life21Pose.Crouch);
            Life21Go(d.actor,d.corner,1.65f,true);
            return true;
        }
        // Only the two crash drivers need a path from the sidewalk to a live door.
        struct Shove129Point {
            internal Vector2 at;
            internal float cost;
            internal int parent;
            internal bool visited;
        }
        sealed class Shove129Route {
            internal readonly Shove129Point[] points=new Shove129Point[48];
            internal int count,source,check,leg;
            internal float retry;
            internal Vector2 center,forward;
            internal void Add(Vector2 p){
                if(count<points.Length)points[count++]=new Shove129Point{at=p,cost=float.PositiveInfinity};
            }
            internal void Around(Vector2 at,Vector2 dir,float length,float width){
                if((at-center).sqrMagnitude>100||count+4>points.Length)return;
                var end=dir*(length*.5f+.55f);
                var side=Life21Right(dir)*(width*.5f+.55f);
                Add(at+end+side);Add(at+end-side);Add(at-end+side);Add(at-end-side);
            }
        }
        readonly Shove129Route[] shove129Routes={new Shove129Route(),new Shove129Route()};

        bool Shove129Player(Vector2 from,Vector2 next,bool planning){
            float gap=Coop16Nearest2(next);
            float radius=planning?.74f:.65f;
            return gap<radius*radius&&gap<Coop16Nearest2(from)||Shove129Vehicle(next,planning?.39f:.3f);
        }
        bool Shove129Vehicle(Vector2 next,float margin,bool playersOnly=false){
            if(!coop16ServerOn&&car!=null&&Street13BoxGap(next,shellMap,shellForward,shellLength,shellWidth)<margin)return true;
            if(coop16On)for(int j=0;j<coop29SolidCount;j++){
                ref var box=ref coop29Solids[j];
                if(playersOnly&&box.seat<0)continue;
                if(Street13BoxGap(next,box.map,box.forward,box.size.z,box.size.x)<margin)return true;
            }
            return false;
        }
        // A player can cover the only door left clear by a parked car.
        bool Shove129Held(Neighbor c){
            var offset=Life21Right(c.forward)*(BodyWidth(c)*.5f+.42f);
            var left=c.lane-offset;var right=c.lane+offset;
            bool a=Coop16Nearest2(left)<.65f*.65f||Shove129Vehicle(left,.3f,true);
            bool b=Coop16Nearest2(right)<.65f*.65f||Shove129Vehicle(right,.3f,true);
            return a&&(b||ParkedAt(right,.24f))||b&&ParkedAt(left,.24f);
        }
        void Shove129Start(int i,Folk f,Shove129Route route){
            ref var d=ref life21Pair[i];
            var c=d.car;
            route.center=c.lane;route.forward=c.forward;
            route.count=route.source=route.leg=0;route.check=1;
            var right=Life21Right(c.forward);
            d.side=Vector2.Dot(f.map-c.lane,right)<0?-1:1;
            Life21Points(i);
            route.Add(f.map);route.points[0].cost=0;
            route.Add(d.door);route.Add(c.lane-(d.door-c.lane));
            route.Around(c.lane,c.forward,BodyLength(c),BodyWidth(c));
            // A shove toward the driver can leave them against the panel.
            float along=Vector2.Dot(f.map-c.lane,c.forward);
            route.Add(d.door+c.forward*along);
            route.Add(f.map+c.forward*((along<0?-1:1)*(BodyLength(c)*.5f+.55f)-along));
            route.Add(d.kerb);route.Add(d.gate);
            if(!coop16ServerOn){
                if(car!=null)route.Around(shellMap,shellForward,shellLength,shellWidth);
                if(walking)route.Around(Coop29Home,c.forward,.5f,.5f);
            }
            if(coop16On){
                for(int j=0;j<coop16Guests.Length;j++){
                    var g=coop16Guests[j];
                    if(j!=Coop16Me&&g.here&&g.heard&&(g.flags&F16Walking)!=0)route.Around(g.map,c.forward,.5f,.5f);
                }
                for(int j=0;j<coop29SolidCount;j++){
                    ref var box=ref coop29Solids[j];
                    route.Around(box.map,box.forward,box.size.z,box.size.x);
                }
            }
            foreach(var parkedCar in parkedNear)
                route.Around(parkedCar.map,parkedCar.forward,parkedCar.length,parkedCar.width);
        }
        // Test a few sight lines per tick. Try the nearer door first, then the far one.
        bool Shove129Plan(Folk f,Shove129Route route){
            var points=route.points;
            for(int budget=4;budget>0;){
                ref var start=ref points[route.source];
                if(route.check>=route.count){
                    start.visited=true;
                    float best=float.PositiveInfinity;
                    int pick=-1;
                    for(int n=3;n<route.count;n++){
                        ref var p=ref points[n];
                        if(p.visited||p.cost>=best)continue;
                        float score=p.cost+Mathf.Min(Vector2.Distance(p.at,points[1].at),Vector2.Distance(p.at,points[2].at));
                        if(score<best){best=score;pick=n;}
                    }
                    if(pick<0){route.count=0;route.retry=life21Time+.3f;return false;}
                    route.source=pick;route.check=1;
                    continue;
                }
                int index=route.check++;
                ref var end=ref points[index];
                float cost=start.cost+Vector2.Distance(start.at,end.at);
                if(index==route.source||end.visited||cost>=end.cost)continue;
                budget--;
                if(index<=2&&Coop16Nearest2(end.at)<.65f*.65f)continue;
                if(!Wreck124WalkClear(f,start.at,end.at,true))continue;
                end.cost=cost;end.parent=route.source;
                if(index>2)continue;
                // Reverse the links so each arrival advances exactly one leg.
                int next=0;
                while(index!=0){
                    int parent=points[index].parent;
                    points[index].parent=next;next=index;index=parent;
                }
                route.leg=next;
                return true;
            }
            return false;
        }
        bool Shove129AtDoor(int i,Folk f){
            ref var d=ref life21Pair[i];
            ref var a=ref life21Cast[d.actor];
            var route=shove129Routes[i];
            var c=d.car;
            if(route.count>0&&((c.lane-route.center).sqrMagnitude>.0025f||(c.forward-route.forward).sqrMagnitude>.0004f)){
                route.count=0;a.moving=false;
            }
            if(a.moving)return false;
            if(route.count>0&&route.leg!=0){
                // A stall also clears moving. Never advance a leg until we got there.
                if((f.map-a.goal).sqrMagnitude>.0004f)route.count=0;
                else if(route.leg<=2){
                    if(Coop16Nearest2(d.door)>=.65f*.65f&&!Shove129Vehicle(d.door,.3f))return true;
                    route.count=0;
                }
                else route.leg=route.points[route.leg].parent;
            }
            if(route.count==0){
                d.way=0;
                if(life21Time<route.retry)return false;
                Shove129Start(i,f,route);
            }
            if(route.leg==0&&!Shove129Plan(f,route))return false;
            int leg=route.leg;
            if(leg<=2){
                d.side=Vector2.Dot(route.points[leg].at-c.lane,Life21Right(c.forward))<0?-1:1;
                d.door=route.points[leg].at;
            }
            d.way=leg<=2?4:1;
            Life21Go(d.actor,route.points[leg].at,leg<=2?1.55f:1.7f,true);
            return false;
        }
        bool Life21WalkDriver(int i,bool back){
            ref var d=ref life21Pair[i];
            if(d.car==null)return true;
            if(!back&&!d.exited){
                if(i==1&&(!life21Pair[0].exited||life21Time<life21Delay))return false;
                if(!Life21Door(i))return false;
                if(i==0)life21Delay=life21Time+1;
                return false;
            }
            if(d.inside)return true;
            if(!Life21Has(d.actor,out var f)||f.life21!=1||f.rag!=null||f.flee>0||f.bump>0)return false;
            if(life21Cast[d.actor].slide>0)return false;
            if(!back&&f.life21Pose==Life21Pose.Crouch)Life21Pose_(d.actor,Life21Pose.None);
            if(back){
                ref var a=ref life21Cast[d.actor];
                if(a.slide==0){
                    if(!Shove129AtDoor(i,f))return false;
                    a.seat=d.car.lane+Life21Right(d.car.forward)*(.36f*d.side);
                    a.slide=-1;a.slid=1;a.door=f.map;Life21Pose_(d.actor,Life21Pose.Crouch);
                }
                if(a.slid>0)return false;
                Life21Release(d.actor,f,true);d.actor=-1;d.inside=true;d.car.away23=0;
                return true;
            }
            if(!Life21There(d.actor))return false;
            if(d.way<2)Life21Points(i);
            if(d.way==0){d.way++;Life21Go(d.actor,d.kerb,1.65f,true);return false;}
            if(d.way==1){d.way++;Life21Go(d.actor,d.gate,1.65f,true);return false;}
            if(d.way==2){d.way++;Life21Go(d.actor,d.spot,1.65f,true);return false;}
            // A blocked final step is no place to wait for the other driver.
            if(folkWalks.Kind(f.map)!=FolkWalks.Walk){
                Life21Go(d.actor,d.spot,1.65f,true);
                return false;
            }
            if((f.map-d.spot).sqrMagnitude>.36f&&(f.map-life21At).sqrMagnitude>49)return false;
            life21Cast[d.actor].road=f.life21Road=false;
            Life21Face(d.actor,life21At);Life21Pose_(d.actor,Life21Pose.Look);
            return true;
        }
        void Life21Talk(float dt){
            if(life21Quarrel&&life21Time>=8){
                life21Quarrel=false;
                int first=life21Cause=="tourist"?0:1;
                Life21DisputeBegin(life21Pair[first].actor,life21Pair[1-first].actor,"crash",.55f,ref life21Ticket);
                if(life21Ticket>=0){Life21Change(Life21Stage.Quarrel);return;}
            }
            if((life21Turn-=dt)<=0){
                life21Talker=1-life21Talker;life21Frame++;
                life21Turn=3.1f+1.6f*Life21Random(217);
                int who=life21Pair[life21Talker].actor,other=life21Pair[1-life21Talker].actor;
                if(Life21Has(other,out var g))Life21Face(who,g.map);
                if(Life21Has(who,out var f))Life21Face(other,f.map);
                Life21Pose_(who,Life21Pose.Speak);Life21Pose_(other,Life21Pose.Listen);
                bool said=false;
                Life21Say(who,life21Time>17?"crash.settle":life21Talker==0?"crash.front":"crash.rear",ref said);
            }
            if(life21Turn<.5f)Life21Pose_(life21Pair[life21Talker].actor,Life21Pose.Listen);
            else if(life21Turn<1.6f)Life21Pose_(life21Pair[life21Talker].actor,
                life21Frame%3==0?Life21Pose.Arms:life21Frame%3==1?Life21Pose.Point:Life21Pose.Palms);
            if(life21Time>=13)Life21Phone(life21Pair[1].actor);
            if(life21Time>=22)Life21Change(Life21Stage.Back);
        }
        bool Life21Owner(Neighbor c)=>Life21Owner(c,false);
        bool Life21Owner(Neighbor c,bool guest){
            if(c.life21==0)return false;
            if(c.life21==2){
                if(!guest)Street13Crime(Street13HeatTake,1);
                return true;
            }
            for(int i=0;i<2;i++){
                ref var d=ref life21Pair[i];
                if(d.car!=c||d.uid!=c.uid)continue;
                if(d.inside)return false;
                if(d.stolen)return true;
                d.stolen=true;
                bool owner=Life21Has(d.actor,out var f)&&f.life21==1;
                int victim=owner?f.id:-1;
                if(!guest)Street13Crime(Street13HeatTake,1,victim);
                if(owner){
                    Life21ClearBlow(f);
                    ref var a=ref life21Cast[d.actor];
                    a.scene=f.life21=5;a.age=0;a.chasing=true;
                    Life21Pose_(d.actor,Life21Pose.None);
                    Life21Go(d.actor,f.map+c.forward*8,3.4f,true);
                }
                return true;
            }
            return false;
        }
        void Life21Abandon(int i){
            ref var d=ref life21Pair[i];
            if(d.car==null)return;
            if(!d.stolen&&Life21Has(d.actor,out var f)&&f.life21==1)Life21Give(d.actor,Life21Exit.Walk,life21At);
            bool empty=false;
            if(d.car.uid==d.uid&&d.car.life21==1){
                d.car.life21=0;
                var s=Life21Loose(d.car);
                if(s!=null&&life21Stage>=Life21Stage.Hit&&traffic.Contains(d.car)){
                    s.wreck=true;s.waiting=false;empty=true;
                    for(int j=0;j<life21Left.Length;j++)if(life21Left[j].car==null){
                        life21Left[j]=new Life21Wreck{car=d.car,uid=d.uid};d.car.life21=2;break;
                    }
                }
            }
            if(!empty&&d.car.uid==d.uid)d.car.away23=0;
            d=default;d.actor=-1;
        }
        static bool Life21Moving(Crash8Car s)=>s!=null&&s.body.linearVelocity.sqrMagnitude>=.01f;
        // Long enough at the kerb: nobody new starts round a car that is about to drive off.
        bool Life21Leaving(Neighbor c)=>life21Stage==Life21Stage.Leave&&life21Time>=12&&Life21Paired(c);
        // The scene has run out of time: whoever sits in a car that can drive, drives on.
        bool Life21DriveOff(){
            bool any=false;
            foreach(var d in life21Pair)any|=d.car!=null&&d.inside&&!d.broken;
            if(!any)return false;
            for(int i=0;i<2;i++)if(life21Pair[i].car!=null&&(!life21Pair[i].inside||life21Pair[i].broken))Life21Abandon(i);
            Life21GatherDrop();
            Life21Change(Life21Stage.Leave);
            return true;
        }
        bool Life21Lane(Neighbor c,Crash8Car s){
            if(s==null||!Life21Route(c))return false;
            var lane=TrafficLane(c,c.position,c.to,out var dir);
            var delta=SolidMap(s.body.position)-lane;
            return !Wreck31Dead(Wreck31Traffic(c))&&s.damage<2.5f&&Life21Rests(c)&&Mathf.Abs(Vector2.Dot(delta,Life21Right(dir)))<2.6f&&
                Vector2.Dot(delta,dir)>-5.5f&&Vector2.Dot(delta,dir)<12&&(s.body.rotation*Vector3.up).y>.9f;
        }
        void Life21Leave(int i){
            ref var d=ref life21Pair[i];
            var c=d.car;
            if(c==null||!d.inside)return;
            var s=Life21Loose(c);
            if(Life21Moving(s))return;                  // still sliding, or being pushed
            if(!Life21Lane(c,s)){Life21Abandon(i);return;}
            if(Coop16Nearest2(c.lane)<=4.6f*4.6f)return;
            Crash8Rejoin(c.crash8-1);c.life21=0;
            d=default;d.actor=-1;
            if(i==0)life21Delay=life21Time+2.5f;
        }
        // Stop at the paved edge. A parked car or a pedestrian can cut the push short.
        bool Traffic128CurbRoom(Neighbor c,out float room){
            room=0;
            if(c.deck!=null||!RoadNear(c.lane,out var road)||road.id!=c.road.id||
               Vector2.Dot(Direction(road.heading),c.forward)*c.step<.95f)return false;
            room=CurbRoom22(road,c.lane,Life21Right(c.forward),BodyWidth(c)*.5f);
            return true;
        }
        float Traffic128Push(Neighbor c){
            if(!Traffic128CurbRoom(c,out float room)||room<=.06f)return 0;
            var next=c.lane+Life21Right(c.forward)*Mathf.Min(.18f,room);
            if(!Surface22(c,next,c.forward,false)||Obstacle22(c,next,c.forward,close:true))return 0;
            return Mathf.Min(.65f,room*3);
        }
        void Life21Cleanup(float dt,bool reset){
            for(int i=0;i<life21Left.Length;i++){
                ref var w=ref life21Left[i];
                if(w.car==null)continue;
                if(!reset&&Life21Valid(w.car,w.uid)&&Life21Loose(w.car) is Crash8Car s){
                    float dist=Coop16Nearest2(w.car.lane);
                    w.unseen=!Coop29Keeps(w.car.lane,300)&&Life21Hidden(w.car.lane)?w.unseen+dt:0;
                    if(town.Resident(Cell(w.car.lane))&&dist<=300*300&&(dist<=40*40||w.unseen<4)){
                        if((w.traffic128Retry-=dt)<=0&&s.body.IsSleeping()){
                            w.traffic128Retry=.5f;
                            if(Traffic128Push(w.car)>0)s.body.WakeUp();
                        }
                        continue;
                    }
                    Crash8Retire(w.car.crash8-1);
                }
                if(w.car.uid==w.uid){w.car.life21=0;if(reset)w.car.away23=0;}
                w=default;
            }
        }
        void Life21Finish(string why){
#if AMHERST_TESTS
            if(why=="cap"&&life21Audit!=null){
                life21Audit.stops128Caps++;
                life21Audit.Check(false,$"crash cap in {life21Stage} after {life21Since:F1}s");
            }
#endif
            if(life21Stage==Life21Stage.Quarrel)Life21DisputeDrop();
            life21Ticket=-1;
            if(life21ProbeMode)Debug.Log($"LIFE21 crash scene over: {why}, stage {life21Stage} at {life21Time:F1} s, {life21Since:F0} s after the hit");
            for(int i=0;i<2;i++)Life21Abandon(i);
            Life21GatherDrop();Life21Done(1,why);life21Stage=Life21Stage.Idle;
        }
        void Life21CrashReset(){
            // Traffic can already have been cleared or refilled during a teleport.
            foreach(var d in life21Pair)if(d.car!=null&&d.car.uid==d.uid){d.car.life21=0;d.car.away23=0;}
            System.Array.Clear(life21Pair,0,life21Pair.Length);
            life21Stage=Life21Stage.Idle;life21Ticket=-1;
            life21Time=life21Since=life21Delay=life21Frame=0;
            life21InterruptedAt=-1;
            Life21Cleanup(0,true);
            foreach(var c in traffic)c.life21=0;
        }

        void Life21CrashTick(float dt,Life21Stop stop){
            Life21Cleanup(dt,false);
            if(life21Stage==Life21Stage.Idle){
                // Only the traffic authority can commit both cars to the crash.
                if(!coop16Client&&Life21Ask(1))Life21Find();
                return;
            }
            life21Time+=dt;
            bool end=stop==Life21Stop.EndNow||Life21Event(life21At)||!Living||
                rideCar14!=null&&(rideCar14.lane-life21At).sqrMagnitude<80*80;
            bool approach=life21Stage<=Life21Stage.Miss;
            if(!approach)life21Since+=dt;
            bool pushed=false,rest=true;
            for(int i=0;i<2;i++){
                ref var d=ref life21Pair[i];
                var c=d.car;
                if(c==null)continue;
                if(!Life21Valid(c,d.uid)||c.life21!=1||d.stolen){
                    Life21Abandon(i);end=true;continue;
                }
                if(approach){
                    if(c.crash8!=0)end=true; // a real collision took over during braking or the horn pause
                    continue;
                }
                var s=Life21Loose(c);
                if(s==null){Life21Abandon(i);end=true;continue;}
                float dist=Coop16Nearest2(c.lane);
                if(!town.Resident(Cell(c.lane))||dist>300*300||dist>160*160&&!Coop29Keeps(c.lane,300)&&Life21Hidden(c.lane)){
                    Crash8Retire(c.crash8-1);Life21Abandon(i);end=true;continue;
                }
                if(Life21Rests(c)){
                    d.still+=dt;
                    if(d.still>=1&&!s.body.IsSleeping())s.body.Sleep();
                }else{d.still=0;rest=false;}
                if(s.body.linearVelocity.sqrMagnitude>4)pushed=true;
                if(d.inside)continue;
                if(!Life21Has(d.actor,out var f)||f.life21!=1){
                    Life21Abandon(i);end=true;continue;
                }
                if(f.rag!=null){
                    var at=f.map;
                    Life21Abandon(i);
                    int other=life21Pair[1-i].actor;
                    if(life21Stage<Life21Stage.Back&&Life21Has(other,out var witness)){
                        Life21Go(other,witness.map,0);
                        Life21Face(other,at);Life21Pose_(other,Life21Pose.Listen);
                        Life21Change(Life21Stage.Watch);
                    }else end=true;
                    continue;
                }
                // A roadside strip is enough to inspect a dent, never to hold a long conversation or a call.
                if(life21Stage>=Life21Stage.Look&&life21Stage<=Life21Stage.Watch&&(life21Stage!=Life21Stage.Look||life21Time>=5)&&
                   folkWalks.Kind(f.map)!=FolkWalks.Walk)end=true;
                if(d.broken&&life21Stage>=Life21Stage.Look){
                    if(!d.phoning){
                        d.phoning=true;
                        bool said=false;
                        Life21Say(d.actor,"crash.phone",ref said);
                    }
                    Life21Phone(d.actor);
                    if((d.phone-=dt)<=0||end||life21Since>=75){Life21Abandon(i);end=true;}
                }
            }
            if(life21Pair[0].car==null&&life21Pair[1].car==null){Life21Finish("clear");return;}
            if(approach){
                if(end||Life21Ride){
                    if(life21ProbeMode)Debug.Log($"LIFE21 approach gate={life21Why} event={Life21Event(life21At)} traffic={Living} ride={Life21Ride} nearby={rideCar14!=null&&(rideCar14.lane-life21At).sqrMagnitude<80*80} cars={life21Pair[0].car?.crash8}/{life21Pair[1].car?.crash8}");
                    Life21Finish("interrupted");return;
                }
                if(life21Stage==Life21Stage.Approach)Life21Approach(dt);
                else{
                    var b=life21Pair[1].car;
                    b.hornIn=Mathf.Max(0,b.hornIn-dt);
                    if(life21Time>=.85f&&life21Frame==0){life21Frame++;Life21Horn(b);}
                    if(life21Time>=1.8f)Life21Finish("miss");
                }
                return;
            }
            if(life21Since>=95&&life21Stage!=Life21Stage.Leave&&!Life21DriveOff()){Life21Finish("cap");return;}
            bool passing=Life21Queue(out bool stuck);
            if(!end&&life21Stage>=Life21Stage.Out&&life21Stage<Life21Stage.Watch&&pushed&&!life21Pushed){
                if(++life21Push>1||!life21Pair[0].exited||!life21Pair[1].exited)end=true;
                else{
                    for(int i=0;i<2;i++)if(Life21Has(life21Pair[i].actor,out var f))
                        Life21Go(life21Pair[i].actor,f.map+(f.map-life21Pair[i].car.lane).normalized*1.3f,1.9f,true,true);
                    Life21Change(Life21Stage.Look);
                }
            }
            life21Pushed=pushed;
            if((end||stuck)&&life21InterruptedAt<0)life21InterruptedAt=life21Since;
            if(life21InterruptedAt>=0&&life21Since-life21InterruptedAt>=14.8f&&life21Stage!=Life21Stage.Leave&&
               !Life21DriveOff()){Life21Finish("interrupted");return;}
            if((end||stuck||life21Since>=75)&&life21Stage<Life21Stage.Back)Life21Change(Life21Stage.Back);
            switch(life21Stage){
                case Life21Stage.Hit:Life21Hit();break;
                case Life21Stage.Shock:
                    if(life21Time>=4){
                        bool room=rest&&Life21Standing(life21At,life21Dir);
                        Life21Change(room?Life21Stage.Out:Life21Stage.Back);
                    }
                    break;
                case Life21Stage.Out:
                    if(Life21WalkDriver(0,false)&Life21WalkDriver(1,false))Life21Change(Life21Stage.Look);
                    else if(life21Time>=23)Life21Change(Life21Stage.Back);
                    break;
                case Life21Stage.Look:
                    for(int i=0;i<2;i++){
                        int actor=life21Pair[i].actor;
                        Life21Face(actor,life21At);
                        if(!life21Pair[i].broken)Life21Pose_(actor,i==1&&life21Time>2&&life21Time<3?Life21Pose.Shake:Life21Pose.Look);
                    }
                    if(life21Time>=5)Life21Change(life21Push>0?Life21Stage.Back:Life21Stage.Talk);
                    break;
                case Life21Stage.Talk:
                    if(!life21Pair[0].broken&&!life21Pair[1].broken)Life21Talk(dt);
                    else{
                        // Wait for the call in bounded turns. The other driver watches
                        // the damage until the caller leaves or the scene cap wins.
                        if(life21Time>=22)Life21Change(Life21Stage.Call);
                        foreach(var d in life21Pair)if(!d.broken){
                            Life21Face(d.actor,life21At);
                            Life21Pose_(d.actor,life21Time<6?Life21Pose.Look:Life21Pose.Arms);
                        }
                    }
                    break;
                case Life21Stage.Call:
                    if(life21Time>=38)Life21Change(Life21Stage.Back);
                    break;
                case Life21Stage.Quarrel:
                    bool over=true;
                    Life21DisputeState(life21Ticket,ref over);
                    if(over||life21Time>=30)Life21Change(Life21Stage.Back);
                    break;
                case Life21Stage.Watch:
                    if(life21Time>=5)Life21Change(Life21Stage.Back);
                    break;
                case Life21Stage.Back:
                    bool ready=true,doorsHeld=false;
                    for(int i=0;i<2;i++){
                        ref var d=ref life21Pair[i];
                        if(d.car==null)continue;
                        if(!d.broken&&Life21Moving(Life21Loose(d.car))&&life21Time<20){
                            if(!d.inside)life21Cast[d.actor].moving=false;
                            ready=false;continue;
                        }
                        if(d.broken||!Life21Lane(d.car,Life21Loose(d.car))){
                            if(!d.broken||d.inside||end||stuck||life21Since>=75||life21Time>=20)Life21Abandon(i);
                            else ready=false;
                        }else if(!d.inside&&life21Cast[d.actor].slide==0&&Shove129Held(d.car)){
                            // Neither door is available. Wait without spending the walk budget.
                            life21Cast[d.actor].moving=false;
                            shove129Routes[i].count=0;
                            d.shove129Wait+=dt;doorsHeld=true;ready=false;
                        }else if(!Life21WalkDriver(i,true)){
                            if(life21Time-d.shove129Wait>=20)Life21Abandon(i);else ready=false;
                        }
                    }
                    // Count a blocked frame once for both drivers. Keep the 95-second cap.
                    if(doorsHeld&&life21InterruptedAt>=0)life21InterruptedAt+=dt;
                    if(ready)Life21Change(Life21Stage.Leave);
                    break;
                case Life21Stage.Leave:
                    if(life21Time>=240){Life21Finish("cap");return;}      // never held for good, whatever stands in the way
                    if(passing)return;
                    Life21Leave(0);
                    if(life21Pair[0].car==null&&life21Time>=life21Delay)Life21Leave(1);
                    if(life21Pair[1].car==null&&life21Pair[0].car==null)Life21Finish("rejoined");
                    break;
            }
        }
    }
}
