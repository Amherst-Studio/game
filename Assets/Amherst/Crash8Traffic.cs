using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Other cars get shoved. A car about to be struck leaves its kinematic lane
    // box for a loose body of its own mass, comes to rest, waits with hazards and
    // either rejoins its lane or stays until nobody is looking.
    public sealed partial class Homecoming
    {
        partial class Neighbor {
            public int crash8;            // loose slot + 1, 0 while on its lane
            public int crash8Past;        // uid of a wreck being driven round
            public float crash8Want,crash8Swerve;
            public Vector2 crash8Blend;   // decaying offset after rejoining
            public float crash8Back;      // metres still to back up, to get the nose out
            internal Wreck124 wreck124;
            public void Crash8Fresh(){
                wreck124=default;
                crash8=crash8Past=0;offset86=crash8Want=crash8Swerve=crash8Back=0;crash8Blend=facing18=default;life21=0;
                steer79=default;odo79=recover79=0;backing79=false;
            }
        }
        const int Crash8Slots=16;
        sealed class Crash8Car {
            internal int cars128Id;
            public GameObject go;public Rigidbody body;public BoxCollider box;public readonly SphereCollider[] wheels=new SphereCollider[4];
            public Neighbor car;public int uid,type,color;
            public bool active,parked,wreck,waiting;
            public long wreck31Key;public float wreck31Wait,wreck31Water;
            public float age,still,unseen,wait,travel,damage;
            public int collide16Owner;     // police car or opponent + 1 (Collide16.cs)
            public Car20 kept;            // a bought or worked-on car, to be stood again where it comes to rest (Upgrades20.cs)
        }
        readonly Crash8Car[] crash8Cars=new Crash8Car[Crash8Slots];
        PhysicsMaterial crash8Tyre,crash8Panel;
        bool crash8NoParked; // probe only
        int crash8Woken,crash8Rejoined,crash8Retired;

        void Crash8CarsBuild(){
            crash8Tyre=new PhysicsMaterial("Loose tyre"){dynamicFriction=0,staticFriction=0,bounciness=0,frictionCombine=PhysicsMaterialCombine.Minimum};
            crash8Panel=new PhysicsMaterial("Loose panel"){dynamicFriction=.35f,staticFriction=.4f,bounciness=.1f,bounceCombine=PhysicsMaterialCombine.Maximum};
            for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i]=new Crash8Car();
                s.go=new GameObject("Crash8 loose car "+i);
                s.body=s.go.AddComponent<Rigidbody>();
                s.go.AddComponent<Crash8Body>().looseSlot=i;
                s.body.interpolation=RigidbodyInterpolation.Interpolate;
                s.body.mass=1500;s.body.linearDamping=.05f;s.body.angularDamping=.3f;
                s.body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                s.body.maxDepenetrationVelocity=3;
                s.box=s.go.AddComponent<BoxCollider>();s.box.sharedMaterial=crash8Panel;
                for(int w=0;w<4;w++){s.wheels[w]=s.go.AddComponent<SphereCollider>();s.wheels[w].sharedMaterial=crash8Tyre;}
                s.go.SetActive(false);
            }
        }
        int Crash8Free(){
            for(int i=0;i<Crash8Slots;i++)if(!crash8Cars[i].active)return i;
            // All in use: give up the oldest wreck that nobody sees.
            int best=-1;float oldest=8;
            for(int i=0;i<Crash8Slots;i++)if(crash8Cars[i].unseen>1&&crash8Cars[i].age>oldest){oldest=crash8Cars[i].age;best=i;}
            if(best>=0)Crash8Retire(best);
            return best;
        }
        Crash8Car Crash8Spawn(int type,Vector3 at,Quaternion turn,Vector3 velocity){
            if(crash8Cars[0]==null)Crash8CarsBuild();
            int i=Crash8Free();
            if(i<0)return null;
            var s=crash8Cars[i];
            float length=Valley.CarLength[type%Valley.CarLength.Length],width=Valley.CarWidth[type%Valley.CarWidth.Length];
            s.box.size=new Vector3(width,.95f,length);s.box.center=new Vector3(0,.88f,0);
            for(int w=0;w<4;w++){
                s.wheels[w].radius=.36f;
                s.wheels[w].center=new Vector3((w%2==0?1:-1)*(width*.5f-.3f),.36f,(w<2?1:-1)*(length*.5f-.85f));
            }
            s.go.SetActive(true);
            s.body.position=at;s.body.rotation=turn;
            s.body.centerOfMass=new Vector3(0,.55f,0);
            s.body.inertiaTensor=new Vector3(2400,2700,800);s.body.inertiaTensorRotation=Quaternion.identity;
            s.body.linearVelocity=velocity;s.body.angularVelocity=Vector3.zero;
            Collide16Spawned(s,length,width);
            s.wreck31Wait=.15f;s.wreck31Water=0;s.wreck31Key=0;s.active=true;s.parked=s.wreck=s.waiting=false;s.age=s.still=s.unseen=s.wait=s.damage=0;
            s.type=type;s.car=null;s.kept=null;s.cars128Id=Cars128Park(new Vector2(at.x,-at.z));
            crash8Woken++;
            return s;
        }
        // A lane car becomes a loose body.
        bool Crash8Wake(Neighbor c){
            if(coop16Client&&!c.ride14){Coop29Push(c);return false;}
            if(c.crash8!=0)return true;
            var turn=data.spans.Rotation(c.lane,Heading(c.Facing),c.deck);
            var s=Crash8Spawn(c.type,data.spans.Position(c.lane,c.deck,0),turn,turn*Vector3.forward*c.speed);
            if(s==null)return false;
            s.car=c;s.uid=c.uid;s.color=c.color;s.travel=c.traveled;
            c.crash8=System.Array.IndexOf(crash8Cars,s)+1;
            c.holding=c.want=-1;c.crash8Past=0;c.crash8Want=0;
            for(int i=0;i<SolidCount;i++)if(solids[i]!=null&&solids[i].car==c){solids[i].car=null;solids[i].go.SetActive(false);}
            Physics.SyncTransforms();
            return true;
        }
        // A kerbside car is made loose where it stands, and leaves the parked list.
        bool Coop29Shove(in ParkedSlot slot,int kind,int id){
            if(coop29Pending[Coop29LeaveCar].open||coop29Returns.Count>0)return false;
            return Coop29Ask(Coop29LeaveCar,kind,Coop29CarCode(slot.type,slot.paint,Heading(slot.forward)),slot.map,id,null);
        }
        bool Crash8WakeParked(in ParkedSlot slot){
            if(Wreck31Dead(Wreck31Park(slot.map)))return false;
            if(coop16On){
                int i=Coop29Find(0,slot.map);
                return i<0?Coop29Shove(slot,8,slot.roadKey):Coop29Shove(slot,2,coop29Things[i].number);
            }
            var turn=slot.pose.rotation;
            var at=(Vector3)slot.pose.GetColumn(3)-Vector3.up*.012f;
            var s=Crash8Spawn(slot.type,at,turn,Vector3.zero);
            if(s==null)return false;
            s.wreck31Key=Wreck31Park(slot.map);s.parked=true;s.wreck=true;s.color=slot.paint;
            if(slot.cars128Id!=0)s.cars128Id=slot.cars128Id;
            s.kept=Upgrades20Woken(in slot);
            RareTaken78(slot.map);
            var key=WorldData.Cell(slot.map);
            if(parkedCells.TryGetValue(key,out var list))
                for(int i=list.Count-1;i>=0;i--)if(Coop16CarKey(list[i].map)==Coop16CarKey(slot.map))list.RemoveAt(i);
            for(int i=parkedNear.Count-1;i>=0;i--)if(Coop16CarKey(parkedNear[i].map)==Coop16CarKey(slot.map))parkedNear.RemoveAt(i);
            Physics.SyncTransforms();
            return true;
        }
        // Just before a step: anything about to be hit hard enough goes loose first,
        // so that the solver shares the momentum.
        void Crash8Watch(){
            if(BoltwoodBelow)return;
            SolidShell();
            Collide16Watch();
            Shove18();
            var v=chassis.linearVelocity;
            var mine=new Vector2(v.x,-v.z);
            if(solidLive)for(int i=0;i<SolidCount;i++){
                var s=solids[i];var c=s.car;
                if(c==null||!s.near||c.uid!=s.uid||c.deck!=floor||c.crash8!=0)continue;
                if((c.lane-shellMap).sqrMagnitude>8*8)continue;
                float gap=BoxGap(shellMap,shellForward,shellLength,shellWidth,c.lane,c.forward,BodyLength(c),BodyWidth(c),out var normal);
                float closing=Vector2.Dot(mine-c.forward*c.speed,normal);
                if(closing>1&&gap<.12f+closing*Step*3){
                    Strike(c,closing);
                    Crash8Wake(c);
                }
            }
            if(mine.sqrMagnitude<1||crash8NoParked)return;
            if(Lots10Watch(mine))return;
            for(int i=0;i<parkedNear.Count;i++){
                var p=parkedNear[i];
                if((p.map-shellMap).sqrMagnitude>8*8)continue;
                // Wider than the "stop short" test for parked cars, so this comes first.
                float gap=BoxGap(shellMap,shellForward,shellLength+.8f,shellWidth+.12f,p.map,p.forward,p.length,p.width,out var normal);
                if(Vector2.Dot(mine,normal)>1&&gap<.12f+mine.magnitude*Step*3){Crash8WakeParked(in p);break;}
            }
            // A sliding loose car can strike others still on their lanes.
            if(solidLive)for(int k=0;k<Crash8Slots;k++){
                var l=crash8Cars[k];
                if(l==null||!l.active||l.body.linearVelocity.sqrMagnitude<4)continue;
                var at=SolidMap(l.body.position);var lv=SolidMap(l.body.linearVelocity);
                var lf=SolidMap(l.body.rotation*Vector3.forward).normalized;
                for(int i=0;i<SolidCount;i++){
                    var c=solids[i].car;
                    if(c==null||c.crash8!=0||(c.lane-at).sqrMagnitude>7*7)continue;
                    float gap=BoxGap(at,lf,Valley.CarLength[l.type],Valley.CarWidth[l.type],c.lane,c.forward,BodyLength(c),BodyWidth(c),out var normal);
                    float closing=Vector2.Dot(lv-c.forward*c.speed,normal);
                    if(closing>1.5f&&gap<.1f+closing*Step*3)Crash8Wake(c);
                }
            }
        }
        // Tyre forces for the loose cars: grip across, the driver on the brakes.
        void Crash8CarsStep(bool watch){
            if(watch)Crash8Watch();
            for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s==null||!s.active||s.car!=null&&s.car.life21!=0&&s.body.IsSleeping())continue;
                var body=s.body;
                var turn=body.rotation;
                if((turn*Vector3.up).y<.7f)continue;
                var v=body.linearVelocity;
                var right=turn*Vector3.right;var ahead=turn*Vector3.forward;
                float across=Vector3.Dot(v,right),along=Vector3.Dot(v,ahead);
                // Only on the ground.
                if(v.y>1.5f)continue;
                bool eased=Shove18Eases(body.position);
                float hold=(eased?1.2f:7)*Step,roll=(eased?1:s.parked?5f:3.5f)*Step;
                // Ease an abandoned wreck sideways under its own collision checks. Never steer a live impact.
                float push=s.car!=null&&s.car.life21==2&&s.wreck&&v.sqrMagnitude<1&&
                    body.angularVelocity.sqrMagnitude<.01f&&(turn*Vector3.up).y>.9f?Traffic128Push(s.car):0;
                body.AddForce(right*Mathf.Clamp(push-across,-hold,hold)-ahead*Mathf.Clamp(along,-roll,roll),ForceMode.VelocityChange);
                var spin=body.angularVelocity;
                spin.y*=1-1.6f*Step;
                // Four tires scrub a standing car's turn to a stop. In a fast slide they are busy with the slide.
                spin.y=Mathf.MoveTowards(spin.y,0,(eased?1.2f:5.5f/(1+v.magnitude/6))*Step);
                body.angularVelocity=spin;
            }
        }
        bool P1LooseBodies(){
            if(Rag10Loose)return true;
            if(crash8Built||coop16ServerOn&&crash8Cars[0]!=null)for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s!=null&&s.active&&!s.body.IsSleeping())return true;
            }
            return false;
        }
        // Contact from the player's side: remember the damage done to the other car.
        void Crash8Struck(Collider other){
            if(other==null)return;
            var body=other.attachedRigidbody;
            if(body==null)return;
            for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s==null||s.body!=body)continue;
                if(crash8Best>.7f)PatrolImpact76(Coop16Me,false);
                s.still=0;s.waiting=false;
                return;
            }
        }
        void Crash8CarsTick(float dt){
            for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s==null||!s.active||s.collide16Owner!=0)continue;
                var body=s.body;
                var p=body.position;
                var map=new Vector2(p.x,-p.z);
                if(s.car!=null&&(s.car.uid!=s.uid||s.car.crash8!=i+1||!traffic.Contains(s.car))){Crash8Release(i);continue;}
                if(float.IsNaN(p.x+p.y+p.z)||p.y<data.Height(map)-2){Crash8Retire(i);continue;}
                s.age+=dt;
                var nearest=Coop29Nearest(map);
                float far=(map-nearest).magnitude;
                bool seen=far<300&&Valley.Visible(p+Vector3.up*.9f,3.5f);
                s.unseen=seen?0:s.unseen+dt;
                bool still=body.linearVelocity.sqrMagnitude<.12f&&body.angularVelocity.sqrMagnitude<.09f;
                s.still=still?s.still+dt:0;
                // A kept car does not stay a wreck: once at rest and clear of the player's car it is parked there.
                if(s.kept!=null&&s.still>1&&(walking||far>6)){Crash8Retire(i);continue;}
                if(s.car!=null&&s.car.life21!=0){s.age=s.unseen=0;continue;}
                if(s.car!=null&&!s.wreck&&s.still>.8f){
                    if(!s.waiting){s.waiting=true;s.wait=3+3*Valley.Hash01(s.uid,83);}
                    if(!Crash8CanDrive(s)){s.wreck=true;s.waiting=false;}
                    else if((s.wait-=dt)<=0&&(map-nearest).sqrMagnitude>4.6f*4.6f){Crash8Rejoin(i);continue;}
                }
                if(far>350||s.unseen>4&&far>28&&(s.wreck||s.age>30)||s.parked&&s.unseen>6&&far>60)Crash8Retire(i);
            }
        }
        bool Crash8CanDrive(Crash8Car s){
            if(s.damage>=2.5f||s.car!=null&&Wreck31Dead(Wreck31Traffic(s.car)))return false;
            var turn=s.body.rotation;
            if((turn*Vector3.up).y<.9f)return false;
            var c=s.car;
            if(c.ride14)return true;
            var lane=c.curving?OnCurve(c,c.along,out var dir):TrafficLane(c,c.position,c.to,out dir);
            var rel=SolidMap(s.body.position)-lane;
            return Mathf.Abs(rel.x*dir.y-rel.y*dir.x)<4&&Mathf.Abs(Vector2.Dot(rel,dir))<12;
        }
        void Crash8Rejoin(int i){
            var s=crash8Cars[i];var c=s.car;
            if(!c.ride14)PoseCar(c);
            var map=SolidMap(s.body.position);
            c.facing18=SolidMap(s.body.rotation*Vector3.forward).normalized;
            c.at18=map;c.odo79=c.traveled;c.steer79=default;
            float ahead=Vector2.Dot(map-c.lane,c.forward);
            Crash8Release(i);
            if(ahead>0&&!c.curving&&!c.ride14){MoveCar(c,ahead);PoseCar(c);}
            c.crash8Blend=map-c.lane;c.lane=map;
            if(!c.ride14&&Vector2.Dot(c.forward,c.Facing)<.91f)c.recover79=.001f;
            c.speed=c.startSpeed=0;c.holdFor=.8f;c.stuck=0;
            crash8Rejoined++;
        }
        void Crash8Release(int i){
            var s=crash8Cars[i];
            if(s.kept!=null)Upgrades20Rest(s);
            if(s.collide16Owner!=0)Collide16Released(s);
            if(s.car!=null&&s.car.crash8==i+1)s.car.crash8=0;
            s.car=null;s.active=false;
            // Quitting tears the cars down in any order: this one may already be gone.
            if(s.go!=null)s.go.SetActive(false);
        }
        void Crash8Retire(int i){
            var s=crash8Cars[i];
            var c=s.car;
            // Release moves a kept car's damage to its new parking spot.
            if(!coop16On&&s.parked&&s.kept==null&&s.wreck31Key>0&&
                Wreck31At(s.wreck31Key) is Wreck31Damage d&&!d.Burning&&!d.exploded)
                Wreck31Forget(s.wreck31Key);
            Crash8Release(i);
            if(c!=null)traffic.Remove(c);
            crash8Retired++;
        }
        void Crash8CarsClear(){
            for(int i=0;i<Crash8Slots;i++)if(crash8Cars[i]!=null&&crash8Cars[i].active)Crash8Release(i);
        }
        void Crash8CarsDispose(){
            // Leaving the game: Save has written where the kept ones are.
            for(int i=0;i<Crash8Slots;i++)if(crash8Cars[i]!=null)crash8Cars[i].kept=null;
            Crash8CarsClear();
            if(crash8Cars[0]==null)return;
            for(int i=0;i<Crash8Slots;i++){Destroy(crash8Cars[i].go);crash8Cars[i]=null;}
            Destroy(crash8Tyre);Destroy(crash8Panel);
        }
        // DriveCar's place for a loose car: publish the body's state to the others.
        bool Crash8Drive(Neighbor car,float dt){
            if(car.crash8==0)return false;
            var s=crash8Cars[car.crash8-1];
            var p=s.body.position;
            car.lane=new Vector2(p.x,-p.z);
            var f=s.body.rotation*Vector3.forward;
            var flat=new Vector2(f.x,-f.z);
            if(flat.sqrMagnitude>.05f)car.forward=flat.normalized;
            var v=s.body.linearVelocity;
            car.speed=Mathf.Max(0,v.x*car.forward.x-v.z*car.forward.y);
            car.braking=true;
            car.stuck=car.speed<.1f?car.stuck+dt:0;
            return true;
        }
        // A lane box is kinematic and would hurl a loose car: stop short of any
        // that lies in the way, whatever angle it came to rest at.
        float Crash8Limit(Neighbor car,float meters){
            var right=new Vector2(-car.forward.y,car.forward.x);
            for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s==null||!s.active||s.car==car)continue;
                var p=s.body.position;
                var rel=new Vector2(p.x,-p.z)-car.lane;
                float ahead=Vector2.Dot(rel,car.forward);
                if(ahead<=0||ahead>20||Mathf.Abs(p.y-data.Height(car.lane))>3&&car.deck==null)continue;
                var f=s.body.rotation*Vector3.forward;
                var flat=new Vector2(f.x,-f.z).normalized;
                float along=Mathf.Abs(Vector2.Dot(flat,car.forward)),across=Mathf.Abs(Vector2.Dot(flat,right));
                float length=Valley.CarLength[s.type%Valley.CarLength.Length],width=Valley.CarWidth[s.type%Valley.CarWidth.Length];
                if(Mathf.Abs(Vector2.Dot(rel,right))>.5f*(length*across+width*along+BodyWidth(car))+.2f)continue;
                float room=Mathf.Max(0,ahead-.5f*(length*along+width*across+BodyLength(car))-.9f);
                if(room>=meters+car.speed*car.speed/12)continue;
                if(car.curving&&CurveClears18(car,new Vector2(p.x,-p.z),flat,length,width))continue;
                meters=Mathf.Min(meters,room);
                car.speed=Mathf.Min(car.speed,Mathf.Sqrt(12*room));
                car.braking=true;
            }
            return RampRoom(car,WreckOncoming88(car,meters));
        }
        // One decision for both streams, before any driver moves. Keep the exit even
        // if the first wreck drives away while somebody is still beside it.
        internal struct Wreck124 {
            internal int site,partner;
            internal float cap,back,batch,release;
            internal Vector2 exit,axis;
            internal bool passing=>axis!=default;
        }
        static bool Wreck124Body(Neighbor c)=>c.life21!=0&&c.crash8!=0;
        static bool Wreck124Rounds(Neighbor c,Neighbor o)=>c.wreck124.passing&&
            (o.uid==c.crash8Past||o.uid==c.wreck124.partner)&&Wreck124Body(o);
        static void Wreck124Stop(Neighbor c,Neighbor w,float room){
            float cap=QueueSpeed(QueueStand92+room,0);
            if(c.wreck124.site!=0&&cap>=c.wreck124.cap)return;
            c.wreck124.site=w.uid;c.wreck124.cap=cap;
        }
        static float Wreck124Pace(Neighbor c,float pace){
            if(c.wreck124.site!=0)pace=Mathf.Min(pace,c.wreck124.cap);
            if(c.wreck124.passing)pace=Mathf.Min(pace,PassSpeed89);
            return pace;
        }
        void Wreck124Plan(float dt){
            foreach(var c in traffic){
                ref var m=ref c.wreck124;
                m.site=0;m.back=0;
                if(!m.passing)continue;
                float beyond=Vector2.Dot(c.lane-m.exit,m.axis);
                if(c.crash8!=0||c.gone||c.curving||beyond>BodyLength(c)*.5f+2){
                    c.crash8Past=0;c.crash8Want=0;
                    if(c.crash8!=0||c.gone||c.curving||Mathf.Abs(c.crash8Swerve)<.1f)m=default;
                }
            }
            foreach(var w in traffic){
                if(!Wreck124Body(w))continue;
                Neighbor mate=null;
                foreach(var o in traffic){
                    if(o==w||!Wreck124Body(o)||o.deck!=w.deck||(o.lane-w.lane).sqrMagnitude>81||
                       Vector2.Dot(w.forward,o.forward)<.8f)continue;
                    mate=o;break;
                }
                if(mate!=null&&mate.uid<w.uid)continue;
                Wreck124Site(w,mate,dt);
            }
            // A rejoining wreck can shorten or remove the site while the last driver is still passing.
            foreach(var c in traffic){
                ref var m=ref c.wreck124;
                if(m.passing)Traffic128Gap(c,m.exit,m.axis,c.lane,true,true);
            }
        }
        bool Traffic128Gap(Neighbor owner,Vector2 exit,Vector2 axis,Vector2 from,bool passing,bool ask){
            bool clear=true;
            foreach(var c in traffic){
                if(c==owner||c.crash8!=0||c.deck!=owner.deck)continue;
                var d=c.lane-exit;
                float heading=Vector2.Dot(c.forward,axis);
                if(heading>-.65f){
                    // Keep the merge slot clear when a driver restarts beside the last passing car.
                    if(passing&&heading>.8f&&!c.wreck124.passing&&Mathf.Abs(Vector2.Dot(d,Life21Right(axis)))<2.5f){
                        float gap=Vector2.Dot(from-c.lane,axis);
                        if(gap>0&&gap<32)Wreck124Stop(c,owner,gap-QueueStand92);
                    }
                    continue;
                }
                float room=Vector2.Dot(d,axis)-BodyLength(c)*.5f;
                if(room>75||Mathf.Abs(Vector2.Dot(d,Life21Right(axis)))>6||Vector2.Dot(c.lane-from,axis)<=0)continue;
                if(room<18){
                    clear=false;
                    if(ask&&c.stuck>=2){
                        Wreck124Room(c,23-room);
                        if(!passing&&c.backing79)owner.wreck124.batch=0;
                    }
                    continue;
                }
                // Let moving traffic inside braking distance clear before the first pass.
                if(!passing&&room-18<c.speed*c.speed/6.8f){clear=false;continue;}
                Wreck124Stop(c,owner,room-23);
            }
            return clear;
        }
        void Wreck124Site(Neighbor w,Neighbor mate,float dt){
            var f=w.forward;var right=Life21Right(f);
            float rear=-BodyLength(w)*.5f,front=-rear,edge=-BodyWidth(w)*.5f;
            if(mate!=null){
                var d=mate.lane-w.lane;
                float a=Vector2.Dot(d,f),half=Half22(mate,right);
                rear=Mathf.Min(rear,a-half);front=Mathf.Max(front,a+half);
                edge=Mathf.Min(edge,Vector2.Dot(d,right)-Half22(mate,f));
            }
            Neighbor first=null;
            float nearest=60;
            bool busy=false,opposed=false;
            foreach(var c in traffic){
                var d=c.lane-w.lane;
                if(c.crash8!=0||c.deck!=w.deck||d.sqrMagnitude>85*85)continue;
                float side=Vector2.Dot(d,right),a=Vector2.Dot(d,f);
                if(side< -6||side>3)continue;
                float heading=Vector2.Dot(c.forward,f);
                if(c.wreck124.passing){
                    if(heading>.65f&&a<front+21&&a>rear-25)busy=true;
                    continue;
                }
                if(heading<-.65f){
                    float room=a-front-BodyLength(c)*.5f;
                    if(a>rear-7&&room<50)opposed=true;
                    continue;
                }
                float gap=rear-a-BodyLength(c)*.5f;
                if(heading<.8f||Mathf.Abs(side)>2.5f||a>=rear||gap>50)continue;
                if(side+BodyWidth(c)*.5f+.3f<edge)continue;
                Wreck124Stop(c,w,gap-11);
                if(gap<nearest||gap==nearest&&c.uid<first.uid){nearest=gap;first=c;}
            }
            ref var gate=ref w.wreck124;
            // Let a batch finish, then open the other end long enough to start its queue.
            if(!busy)gate.release=Mathf.Max(0,gate.release-dt);
            if(!opposed||gate.release>0)gate.batch=0;
            else if((busy||first!=null&&nearest<=24)&&(gate.batch+=dt)>=12)gate.release=5;
            bool ready=first!=null&&!first.gone&&!first.curving&&!first.held&&first.crash8Past==0&&
                first.manners22.move==Move22.Lane&&first.pull22==0&&first.recover79<=0&&
                (!first.ride14||!stand14&&retreat14<=0&&passWant14==0);
            bool open=ready&&nearest<=24&&gate.release<=0&&
                !Wreck124Leaving(w)&&!Wreck124Leaving(mate);
            bool linedUp=open&&nearest>=9&&nearest<=16&&first.speed<=8;
            bool clear=open&&Traffic128Gap(w,w.lane+f*front,f,w.lane+f*(rear-7),false,linedUp&&first.stuck>1.5f);
            if(!ready)return;
            if(nearest<9&&first.stuck>1.5f){
                Wreck124Room(first,11-nearest);
                return;
            }
            if(!linedUp||!clear)return;
            float want=Offset89(edge-Vector2.Dot(first.lane-w.lane,right),BodyWidth(first),0);
            if(want< -4.6f||want>=0)return;
            // Keep enough space to follow the preceding car even as it leaves our lane.
            foreach(var c in traffic){
                if(c==first||c==w||c==mate||c.deck!=w.deck)continue;
                var d=c.lane-first.lane;
                float ahead=Vector2.Dot(d,f);
                if(ahead>0&&ahead<.5f*(BodyLength(first)+BodyLength(c))+5&&
                   Mathf.Abs(Vector2.Dot(d,right))<4)return;
                float heading=Vector2.Dot(c.forward,f);
                if(heading>-.65f&&heading<.8f&&ahead> -5&&ahead<front-rear+38&&
                   Mathf.Abs(Vector2.Dot(d,right)-want)<2.1f)return;
            }
            first.wreck124.axis=f;first.wreck124.exit=w.lane+f*front;
            first.wreck124.partner=mate!=null?mate.uid:0;
            first.wreck124.site=0;
            first.crash8Past=w.uid;first.crash8Want=want;
            first.meeting=default;
        }
        // Pass the request down the line. Each driver still checks the actual rear clearance.
        void Wreck124Room(Neighbor c,float need){
            for(int n=0;n<traffic.Count&&need>0;n++){
                if(c.curving||c.gone||c.crash8!=0||c.held||c.speed>.2f||c.wreck124.passing||
                   c.holdFor>0||c.walk12Hit>0||c.ride14&&stand14||
                   c.duty22!=Duty22.None||c.manners22.move!=Move22.Lane)return;
                c.wreck124.back=Mathf.Max(c.wreck124.back,need);
                Neighbor behind=null;float gap=need+1;
                foreach(var o in traffic){
                    if(o==c||o.deck!=c.deck||Vector2.Dot(o.forward,c.forward)<.8f)continue;
                    var d=c.lane-o.lane;
                    float a=Vector2.Dot(d,c.forward);
                    if(a<=0||Mathf.Abs(Vector2.Dot(d,Life21Right(c.forward)))>2.3f)continue;
                    float room=a-.5f*(BodyLength(c)+BodyLength(o));
                    if(room<gap){gap=room;behind=o;}
                }
                if(behind==null)return;
                need-=Mathf.Max(0,gap-1);c=behind;
            }
        }
        float WreckOncoming88(Neighbor car,float meters){
            if(car.curving)return meters;
            var right=new Vector2(-car.forward.y,car.forward.x);
            for(int k=0;k<traffic.Count;k++){
                var o=traffic[k];
                if(o.wreck124.passing||o==car||o.crash8Swerve>-.8f||o.crash8Past==RampPast||o.deck!=car.deck||
                    (o.lane-car.lane).sqrMagnitude>70*70||Vector2.Dot(o.forward,car.forward)>-.8f)continue;
                for(int i=0;i<traffic.Count;i++){
                    var w=traffic[i];
                    if(w.crash8==0||w.life21!=0||w.crash8Past!=0||w.deck!=car.deck||(w.lane-o.lane).sqrMagnitude>20*20)continue;
                    var at=w.lane-car.lane;
                    if(Mathf.Abs(Vector2.Dot(at,right))>6)continue;
                    float room=Vector2.Dot(at,car.forward)-25;
                    if(room<0&&room>-4&&car.speed<.5f)room=0;      // stands there already, a little too far on
                    // Too close to stop: through, before the passer comes that far.
                    if(room<car.speed*car.speed/16||room>=meters+car.speed*car.speed/12)continue;
                    car.speed=Mathf.Min(car.speed,Mathf.Sqrt(12*room));car.braking=true;
                    meters=Mathf.Min(meters,room);
                }
            }
            return meters;
        }
        // Halfway round a corner "straight ahead" is not where a car goes, and it cannot swerve there either: a wreck
        // beside the bend held it, and everyone behind it, for good. Does its own path lead past that box?
        static bool CurveClears18(Neighbor car,Vector2 at,Vector2 facing,float length,float width){
            var off=car.lane-OnCurve(car,car.along,out _);                  // a swerve or a rejoin still running out
            float end=car.arc[CurveSteps];
            for(int k=0;k<=8;k++){
                float s=Mathf.Min(car.along+k,end);
                var here=OnCurve(car,s,out var dir)+off;
                if(BoxGap(here,dir,BodyLength(car),BodyWidth(car),at,facing,length,width,out _)<.08f)return false;
                if(s>=end)break;
            }
            return true;
        }
        // A stunt ramp on this car's side of the street: how far off, and how far left to pass it.
        const int RampPast=-77;
        bool RampAhead(Neighbor car,float swerved,out float ahead,out float want){
            ahead=want=0;
            if(!Side15Host.Side15RampsUp||car.curving)return false;
            var right=new Vector2(-car.forward.y,car.forward.x);
            float reach=Side15Host.Side15RampWide*.5f+BodyWidth(car)*.5f;
            for(int i=0;i<Side15Host.Side15RampAt.Length;i++){
                var rel=Side15Host.Side15RampAt[i]-car.lane;
                if(rel.sqrMagnitude>45*45||Mathf.Abs(Vector2.Dot(Side15Host.Side15RampWay[i],car.forward))<.9f)continue;
                ahead=Vector2.Dot(rel,car.forward);
                float side=Vector2.Dot(rel,right)+swerved;                // from the lane, not from where the swerve has put it
                if(ahead<-(Side15Host.Side15RampLen+BodyLength(car))*.5f-1||Mathf.Abs(side)>reach+.15f)continue;
                // Round on the left, unless the ramp is well over to the left already: then a little to the right does it.
                want=side<-1.5f?side+reach+.35f:side-reach-.35f;
                return true;
            }
            return false;
        }
        float RampRoom(Neighbor car,float meters){
            meters=RampOncoming(car,meters);
            // Compare the actual body to the ramp, even when the wheels trail the lane target.
            float actual=car.crash8Past==RampPast?car.offset86:car.crash8Swerve;
            if(!RampAhead(car,actual,out float ahead,out float want)||ahead<0)return meters;
            if(car.crash8Past==RampPast&&want*car.crash8Want<0)
                want+=Mathf.Sign(car.crash8Want)*(Side15Host.Side15RampWide+BodyWidth(car)+.7f);
            if(want<0?actual<want+.2f:actual>want-.2f)return meters;
            // Not yet cleared to pull out: wait far enough back to do it, since the car only moves across while rolling.
            float across=car.crash8Past==RampPast?0:Mathf.Abs(want-car.crash8Swerve)/.45f+4;
            float room=Mathf.Max(0,ahead-(Side15Host.Side15RampLen+BodyLength(car))*.5f-1.5f-across);
            if(room<.01f)room=0;
            if(room>=meters+car.speed*car.speed/12)return meters;
            car.speed=Mathf.Min(car.speed,Mathf.Sqrt(12*room));car.braking=true;
            return Mathf.Min(meters,room);
        }
        // A car that is out round a ramp has the road until it is back in: oncoming traffic stands 26 m short of the
        // ramp, which leaves it room to pull back in. Without this, one that was too far off to be seen when it pulled out meets it nose to nose for good.
        float RampOncoming(Neighbor car,float meters){
            if(!Side15Host.Side15RampsUp||car.curving)return meters;
            var right=new Vector2(-car.forward.y,car.forward.x);
            for(int k=0;k<traffic.Count;k++){
                var o=traffic[k];
                if(o==car||Mathf.Min(o.crash8Swerve,o.crash8Want)>-.8f||o.deck!=car.deck||Vector2.Dot(o.forward,car.forward)>-.5f)continue;
                var out_=o.lane+new Vector2(-o.forward.y,o.forward.x)*(o.crash8Want-o.crash8Swerve)-car.lane;
                if((o.lane-car.lane).sqrMagnitude>100*100||Mathf.Min(Mathf.Abs(Vector2.Dot(out_,right)),Mathf.Abs(Vector2.Dot(o.lane-car.lane,right)))>2.2f)continue;
                for(int i=0;i<Side15Host.Side15RampAt.Length;i++){
                    if((Side15Host.Side15RampAt[i]-o.lane).sqrMagnitude>60*60||Mathf.Abs(Vector2.Dot(Side15Host.Side15RampWay[i],car.forward))<.9f)continue;
                    float room=Vector2.Dot(Side15Host.Side15RampAt[i]-car.lane,car.forward)-26-BodyLength(car)*.5f;
                    if(room<0||room>=meters+car.speed*car.speed/12)continue;          // already alongside: drive on out of it
                    car.speed=Mathf.Min(car.speed,Mathf.Sqrt(12*room));car.braking=true;
                    meters=Mathf.Min(meters,room);
                }
            }
            return meters;
        }
        // Pulled up too close to get its nose out: back, as a driver would, and come at it again.
        bool Crash8Back(Neighbor c,float dt){
            if(c.crash8Back<=0)return false;
            if(c.crash8Past==0||c.curving){c.crash8Back=0;return false;}
            // Back with opposite lock so the nose points toward the opening.
            var right=new Vector2(-c.forward.y,c.forward.x);
            var lane=TrafficLane(c,c.position,c.to,out _);
            float actual=Vector2.Dot(c.at18-lane,right);
            float offset=actual-Mathf.Sign(c.crash8Want-actual)*.75f;
            if(!Reverse86(c,ref c.crash8Back,dt,offset,1.2f)){c.crash8Back=0;return false;}
            c.offset86=Vector2.Dot(c.at18-lane,right);
            c.stuck+=dt;
            return true;
        }
        // Going round one wreck, it goes round whatever else stands on that side of it too.
        bool Parked86(Neighbor c)=>Standing14(c)||Unloading22(c)||c.gone&&c.speed<.1f;
        bool Rounds22(Neighbor c,Neighbor other){
            if(c.crash8Past==0||c.crash8Past==RampPast||!Parked86(other))return false;
            var right=new Vector2(-c.forward.y,c.forward.x);
            float side=Vector2.Dot(other.lane-c.lane,right)+c.crash8Swerve-c.crash8Want;   // from the line it is moving to
            return side>Half22(other,c.forward)+BodyWidth(c)*.5f+.1f;
        }
        // Half of a body's width as seen along a heading.
        static float Half22(Neighbor c,Vector2 along)=>
            .5f*(BodyLength(c)*Mathf.Abs(Vector2.Dot(c.forward,new Vector2(-along.y,along.x)))+BodyWidth(c)*Mathf.Abs(Vector2.Dot(c.forward,along)));
        const float PassSpeed89=5.5f;
        static float RunUp89(float length,float obstacle)=>.5f*(length+obstacle)+11;
        static bool InReach92(float ahead,float length,float obstacle)=>ahead>=0&&ahead<=RunUp89(length,obstacle)+1.5f;
        static float ServiceSide92(Neighbor car,Neighbor van)=>.5f*(BodyWidth(car)+BodyWidth(van))+.7f;
        static float ServiceQueue92(Neighbor car,Neighbor van,float gap,float lead,ref bool wait){
            float stop=RunUp89(BodyLength(car),BodyLength(van));
            if(car.speed>3&&car.speed*car.speed>12*Mathf.Max(0,gap-stop))wait=true;
            return QueueSpeed(gap-stop+QueueStand92,lead);
        }
        static float Return89(float length,float obstacle)=>.5f*(length+obstacle)+2;
        static float Offset89(float side,float width,float half)=>side-half-width*.5f-1.15f;
        static float PassTime89(float distance,float pace,float throttle){
            // From rest, allow for the throttle ramp and time to straighten.
            return distance/pace+.5f*pace/Mathf.Max(1.5f,throttle)+1;
        }
        static bool Gap89(float ahead,float speed,float end,float seconds)=>
            ahead>=end+speed*seconds;

        static float YieldSpeed89(Neighbor car){
            return Mathf.Sqrt(5*Mathf.Max(0,car.manners22.stop89-car.traveled));
        }

        bool Clear89(Neighbor car,Neighbor van,float ahead,float want,Vector2 right){
            ref var m=ref car.manners22;
            float end=ahead+Return89(BodyLength(car),BodyLength(van))+14;
            float seconds=PassTime89(end,Mathf.Clamp(m.cap,2,PassSpeed89),m.throttle71);
            Neighbor yield=null;
            float nearest=float.PositiveInfinity;
            bool blocked=false;
            for(int k=0;k<traffic.Count;k++){
                var o=traffic[k];
                if(o==car||o==van||o.deck!=car.deck)continue;
                var at=o.lane-car.lane;
                float a=Vector2.Dot(at,car.forward),b=Vector2.Dot(at,right);
                float half=.5f*(BodyLength(o)+BodyLength(car));
                if(a< -half-1)continue;
                float width=.5f*(BodyWidth(car)+BodyWidth(o))+.7f;
                if(Mathf.Abs(b-want)>width){
                    // Leave the queue in order and keep the return lane clear.
                    // A second wreck there is passed the same way, one after the other.
                    if(a>0&&a<end&&Mathf.Abs(b)<width&&o.crash8Past!=van.uid&&o.life21!=2)blocked=true;
                    continue;
                }
                float facing=Vector2.Dot(o.forward,car.forward);
                if(facing>.8f&&o.crash8Past==van.uid&&a>half+4)continue;
                float room=a-half-end;
                if(facing>-.8f||o.crash8!=0){
                    if(room<0)blocked=true;
                    continue;
                }
                if(room<0){blocked=true;continue;}
                if(o.manners22.yield89<=0&&Gap89(a-half,Mathf.Max(o.speed,5),end,seconds))continue;
                // A driver too close to stop must go through before the one who yields.
                if(room<o.speed*o.speed/6&&o.manners22.yield89<=0){blocked=true;continue;}
                if(room<nearest){nearest=room;yield=o;}
            }
            if(yield==null)return !blocked;
            if(car.stuck<20&&yield.manners22.yield89<=0||yield.duty22!=Duty22.None||yield.manners22.Priority||yield.ride14||
                yield.manners22.move!=Move22.Lane)return false;
            // Ask the next driver who can brake comfortably. The queue behind follows.
            ref var offer=ref yield.manners22;
            if(offer.yield89<=0)offer.stop89=yield.traveled+Mathf.Max(0,nearest-5);
            offer.yield89=Mathf.Max(.6f,offer.yield89);
            if(blocked||yield.speed>.15f||YieldSpeed89(yield)>0)return false;
            offer.yield89=Mathf.Max(seconds,offer.yield89);
            Flash22(yield);
            return true;
        }
        // Held up behind a wreck: go round on the left when that side is free.
        void Crash8Round(Neighbor car){
            if(car.wreck124.passing||car.wreck124.site!=0)return;
            if(!coop16ServerOn&&OwnRound16(car))return;
            if(RampAhead(car,0,out float near,out float round)){           // just posed on its lane, not yet offset
                // Kept up to date: from 45 m back, round a bend, the ramp can look further out of the lane than it is.
                if(car.crash8Past==RampPast){
                    if(round*car.crash8Want<0)round+=Mathf.Sign(car.crash8Want)*(Side15Host.Side15RampWide+BodyWidth(car)+.7f);
                    car.crash8Want=round;return;
                }
                // Only into a free lane; until then the car waits in front of the ramp (see RampRoom).
                var across=new Vector2(-car.forward.y,car.forward.x);
                for(int k=0;k<traffic.Count;k++){
                    var o=traffic[k];if(o==car||o.deck!=car.deck)continue;
                    var at=o.lane-car.lane;
                    float a=Vector2.Dot(at,car.forward),b=Vector2.Dot(at,across);
                    if(a>-6&&a<near+45&&Mathf.Abs(b-round)<2.1f&&Vector2.Dot(o.forward,car.forward)<.5f){
                        if(o.speed<.2f&&a>near+24)continue;
                        car.waitReason62="oncoming";car.waitUid62=o.uid;return;
                    }
                }
                car.crash8Past=RampPast;car.crash8Want=round;
                return;
            }
            if(car.crash8Past==RampPast){car.crash8Past=0;car.crash8Want=0;}
            if(car.crash8Past!=0){
                bool keep=false;
                for(int j=0;j<traffic.Count;j++){
                    var other=traffic[j];
                    if(other.uid!=car.crash8Past)continue;
                    if(other.crash8==0&&!Parked86(other)&&other.manners22.move!=Move22.Merge)continue;
                    // Who still stands behind a bus or van that signals to pull out lets it go first.
                    if(other.manners22.move==Move22.Merge&&car.crash8Swerve==0&&car.speed<.2f)continue;
                    float tail=Return89(BodyLength(car),BodyLength(other));
                    keep|=Vector2.Dot(other.lane-car.lane,car.forward)>-tail&&(other.lane-car.lane).sqrMagnitude<26*26;
                }
                if(!keep){car.crash8Past=0;car.crash8Want=0;return;}
                var across=new Vector2(-car.forward.y,car.forward.x);
                for(int j=0;j<traffic.Count;j++){
                    var other=traffic[j];
                    if(other==car||other.deck!=car.deck||!Parked86(other))continue;
                    var rel=other.lane-car.lane;
                    float ahead=Vector2.Dot(rel,car.forward);
                    if(ahead<0||ahead>13)continue;
                    float want=Offset89(Vector2.Dot(rel,across),BodyWidth(car),Half22(other,car.forward));
                    if(want<car.crash8Want&&want>=-4.6f&&Mathf.Abs(Vector2.Dot(rel,across))<2.6f)car.crash8Want=want;
                }
                return;
            }
            ref var m=ref car.manners22;
            if(car.curving||car.held||car.gone||car.crash8Swerve!=0||car.speed>.1f||m.retry>0||
                car.stuck<1&&!m.Priority)return;
            var right=new Vector2(-car.forward.y,car.forward.x);
            for(int j=0;j<traffic.Count;j++){
                var wreck=traffic[j];
                if(wreck==car||wreck.deck!=car.deck||!Parked86(wreck)||Wreck124Body(wreck))continue;
                bool service=Unloading22(wreck)||wreck.gone&&wreck.speed<.1f;
                if(!service&&car.stuck<3.5f)continue;
                var rel=wreck.lane-car.lane;
                float ahead=Vector2.Dot(rel,car.forward),side=Vector2.Dot(rel,right);
                if(ahead<0||Mathf.Abs(side)>(service?ServiceSide92(car,wreck):2.6f))continue;
                if(service){
                    if(!InReach92(ahead,BodyLength(car),BodyLength(wreck))||
                        Vector2.Dot(car.forward,wreck.forward)<=.8f)continue;
                    float wait=m.driver==Driver22.Hurried?1:m.driver==Driver22.Careful||m.driver==Driver22.Senior71?3:2;
                    if(!m.Priority&&Unloading22(wreck)&&car.hornIn<=0){Sound(car,1,.75f);car.hornIn=9;}
                    if(!m.Priority&&car.stuck<wait+Valley.Hash01(car.uid,89))continue;
                    float offset=Offset89(side,BodyWidth(car),Half22(wreck,car.forward));
                    if(offset< -4.6f||offset>0)continue;
                    if(car.duty22==Duty22.None&&!car.ride14)m.retry=.25f;
                    if(!Clear89(car,wreck,ahead,offset,right)){
                        car.waitReason62="passing gap";car.waitUid62=wreck.uid;continue;
                    }
                    car.crash8Past=wreck.uid;car.crash8Want=offset;
                    return;
                }
                if(ahead>15)continue;
                float want=side-Half22(wreck,car.forward)-BodyWidth(car)*.5f-.45f;
                if(want< -4.6f||want>0)continue;
                // Nobody coming the other way.
                bool clear=true;
                for(int k=0;k<traffic.Count&&clear;k++){
                    var o=traffic[k];
                    if(o==car||o==wreck||o.crash8!=0)continue;
                    var at=o.lane-car.lane;
                    float a=Vector2.Dot(at,car.forward),b=Vector2.Dot(at,right);
                    if(o.deck==car.deck&&a>-5&&a<38&&Mathf.Abs(b-want)<2.1f)clear=false;
                }
                if(!clear&&!Clear89(car,wreck,ahead,want,right)){
                    car.waitReason62="passing gap";car.waitUid62=wreck.uid;continue;
                }
                car.crash8Past=wreck.uid;car.crash8Want=want;
                return;
            }
        }
        // After the lane pose is set: the swerve round a wreck and the rejoin offset.
        void Crash8Offset(Neighbor car,float meters,float dt){
            if(car.crash8Swerve!=0||car.crash8Want!=0){
                car.crash8Swerve=Mathf.MoveTowards(car.crash8Swerve,car.crash8Want,
                    meters*(car.crash8Past!=0?.7f:Mathf.Min(.42f,.1f+.3f*Mathf.Abs(car.crash8Swerve-car.crash8Want))));   // only while rolling
                car.lane+=new Vector2(-car.forward.y,car.forward.x)*car.crash8Swerve;
            }
            if(car.crash8Blend!=default){
                car.crash8Blend=Vector2.MoveTowards(car.crash8Blend,default,meters*.35f);
                car.lane+=car.crash8Blend;
            }
        }
        // Drawn pose of a loose car, and the kerbside cars that have gone loose.
        static Matrix4x4 P1WreckPose(Transform t)=>Matrix4x4.TRS(t.position+Vector3.up*.012f,t.rotation,Vector3.one);
        Matrix4x4 Crash8Pose(Neighbor car)=>P1WreckPose(crash8Cars[car.crash8-1].go.transform);
        Mesh Crash8Shell(Neighbor car){
            if(crash8Dents==0||!wreck31.TryGetValue(Wreck31Traffic(car),out var r))return null;
            var state=r.deform124;
            return state!=null&&state.ready&&state.shape!=null&&state.shape.parts.Count>0?state.shape.parts[0].copy:null;
        }
        void Crash8SubmitParked(){
            for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s==null||!s.active||!s.parked)continue;
                town.passing.Add(new Neighborhood.PassingCar{type=s.type,paint=s.color,cars128Id=s.cars128Id,parked=true,
                    pose=P1WreckPose(s.go.transform),blur129Loose=!s.body.IsSleeping()});
            }
        }
    }
}
