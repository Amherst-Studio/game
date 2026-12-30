using UnityEngine;
using static Amherst.WorldData;
using Damage31=Amherst.Wreck31Damage;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        long wreck31Abandoned=-100000;
        float wreck31WaterAt=-1;
        const float Wet126Damage=.22f;
        int wreck31Blasts;
        void Wreck31Reuse(long id){
            if(!wreck31.TryGetValue(id,out var r))return;
            if(!r.stored&&(r.damage.Burning||r.damage.exploded))Wreck31Move(id,--wreck31Abandoned);
            else Wreck31Forget(id);
        }
        void Wreck31Water(Vector2 p){
            if(Valley.Time<wreck31WaterAt||!town.Resident(Cell(p))||Wreck31NonCar||!town.Swim21Surface(p,out _))return;
            wreck31WaterAt=Valley.Time+1;
            if(coop16Client){Wreck31RequestEnvironment(false);return;}
            Wreck31Apply(Wreck31Here(),Damage31.Zone.Water,0,Wet126Damage,-1);
        }
        long Wreck31LooseKey(Crash8Car s)=>s.car!=null?Wreck31Traffic(s.car):
            s.collide16Owner>0&&s.collide16Owner<=Street13CopCount?Wreck31Police(s.collide16Owner-1):s.wreck31Key;
        internal void Wreck31LooseContact(int slot,Collision hit){
            if(coop16Client||hit.contactCount==0||hit.rigidbody==chassis)return;
            var s=crash8Cars[slot];
            if(s==null||!s.active||s.wreck31Wait>0)return;
            var contact=hit.GetContact(0);
            if(contact.normal.y>.8f&&(s.body.rotation*Vector3.up).y>.7f)return;
            float dv=Mathf.Min(hit.impulse.magnitude/s.body.mass,hit.relativeVelocity.magnitude*1.25f);
            if(dv<2.5f)return;
            long key=Wreck31LooseKey(s);
            if(key==0)return;
            s.wreck31Wait=.18f;
            var loose=new Wreck31Car(key,s.body.position,s.body.rotation,s.type);
            Deform124Impact(loose,Deform124Capture(hit,loose,Mathf.Min(40,dv),1),Damage31.Energy(dv),-1);
        }
        void Wreck31LooseTick(float dt){
            foreach(var s in crash8Cars){
                if(s==null||!s.active)continue;
                s.wreck31Wait-=dt;
                long key=Wreck31LooseKey(s);
                if(key==0||Wreck31Dead(key))continue;
                var c=new Wreck31Car(key,s.body.position,s.body.rotation,s.type);
                if((s.body.rotation*Vector3.up).y<-.25f&&!wreck31.ContainsKey(key)){
                    Wreck31Apply(c,Damage31.Zone.Roof,0,.19f,-1);
                }
                if((s.wreck31Water-=dt)>0)continue;
                s.wreck31Water=1;
                if(town.Swim21Surface(c.Map,out float y)&&y>c.at.y+.42f)Wreck31Apply(c,Damage31.Zone.Water,0,.25f,-1);
            }
        }
        bool wreck31Inverted;
        void Wreck31Roll(){
            bool upside=motoring&&chassis&&(chassis.rotation*Vector3.up).y<-.25f;
            if(upside&&!wreck31Inverted&&!Wreck31NonCar){
                if(coop16Client)Wreck31RequestEnvironment(true);
                else Wreck31Apply(Wreck31Here(),Damage31.Zone.Roof,0,.19f,-1);
            }
            if(!motoring||!chassis||(chassis.rotation*Vector3.up).y>.6f)wreck31Inverted=false;
            else if(upside)wreck31Inverted=true;
        }
        void Wreck31Out(Wreck31Record r){
            if(r.outOfCar)return;
            var c=r.car;
            Neighbor driver=null;
            foreach(var n in traffic)if(Wreck31Traffic(n)==c.key){driver=n;break;}
            bool police=c.key<=-21&&c.key>-21-Street13CopCount;
            bool phone=c.key<=-31&&c.key>-31-coop16Guests.Length;
            if(driver==null&&!police&&!phone)return;
            if(driver!=null&&DriverOut23(driver)){r.outOfCar=true;return;}
            if(police){
                int i=(int)(-21-c.key);
                var patrol=street13Cops[i];
                if(!patrol.sent)Street13Deploy(patrol,i,true);
                r.outOfCar=patrol.sent;return;
            }
            var side=Life21Right(c.Way);
            Street13Driver(c.Map-side*(c.width*.5f+.85f),c.Map,true);
            if(street13LastDriver<0)return;
            foreach(var f in folks)if(f.alive&&f.id==street13LastDriver){
                if(driver!=null)Drivers23StepOut(driver,f);
                r.outOfCar=true;break;
            }
        }
        bool Wreck31Escape(Street13Officer o,float dt){
            foreach(var r in wreck31Live){
                if(!r.damage.Burning&&r.damage.ash<9)continue;
                var away=o.map-r.car.Map;
                if(away.sqrMagnitude>16*16)continue;
                o.arrest=0;o.guns27Drawn=false;
                var dir=away.sqrMagnitude<.01f?Vector2.up:away.normalized;
                float step=5*dt;
                var next=o.map+dir*step;
                if(town.InBuilding(next)||Swim21Holds(next)){
                    dir=Life21Right(dir);next=o.map+dir*step;
                }
                if(!town.InBuilding(next)&&!Swim21Holds(next))o.map=next;
                o.heading=Heading(dir);Street13Stand(o,step);return true;
            }
            return false;
        }
        void Wreck31Flee(Vector2 at){
            if(!folkReady)return;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.rag!=null||Guns27Dead(f)||Guns27Spared(i,f)||(f.map-at).sqrMagnitude>18*18)continue;
                Street13Flee(f,f.map-at,at);f.flee=Mathf.Max(f.flee,4);
            }
        }
        void Wreck31Local(Wreck31Record r){
            if(coop16ServerOn||r.car.key!=Wreck31Active||walking||aboard14||Coop16Riding||Wreck31NonCar)return;
            if(Switch30Open)Switch30Finish(-1);
            if(Switch30Locked)return;
            if(!r.warned){
                Tell(r.damage.Burning?"The engine is on fire! Get out and run!":"Engine dead. Pull over.",5);r.warned=true;
            }
            cruise=false;
            if(Mathf.Abs(speed)<=3&&!Board18Busy&&rooms19Room==null){
                ToggleCar();
                if(walking&&r.damage.Burning)Tell("Fire! Run away from the car!",5);
            }
        }
        void Wreck31Tick(float dt){
            if(coop16On&&!coop16Client)Wreck128Replay();
            Crash8DamageTick();
            Deform126Sweep(dt);
            if(!coop16ServerOn){Wreck31Roll();Wreck31PaintOwn();}
            if(!coop16Client)Wreck31LooseTick(dt);
            fireNear46=false;
            wreck31Look.Clear();
            if(wreck31Live.Count==0){Wreck31Quiet();return;}
            // A guest's pickup leaves the host's traffic when its passenger gets out.
            if(coop16On&&!coop16Client)for(int i=1;i<coop16Guests.Length;i++)
                if(!Coop29Phone(coop16Guests[i])&&summon124Peers[i]?.active!=true)Wreck31Reuse(Wreck31Phone(i));
            Wreck31Mobile();
            long submitted127=!coop16ServerOn&&(street13Other?!bus30Taken:FleetOwn78&&!missions13Lent)?Wreck31Active:0;
            int fx=0;
            blast126Cars.Clear();
            blast133Count=0;
            for(int i=wreck31Live.Count-1;i>=0;i--){
                var r=wreck31Live[i];var d=r.damage;
                bool present=wreck31Moving.TryGetValue(r.car.key,out var pose);
                if(present){r.car=pose;r.missing=0;if(pose.key>0)r.looseParked=true;}
                else r.missing+=dt;
                if(r.stored){
                    if(!present&&(d.Dead||!Summon127InTransit(r.car.key)))continue;
                    r.stored=false;Wreck31Send(r);Deform124SendSnapshot(r);
                }
                if(!coop16Client&&r.car.key<=-1000&&!d.Burning&&!d.exploded&&r.missing>3){Wreck31Forget(r.car.key);continue;}
                var c=r.car;
                if(!Valley.Headless&&r.deform124?.shape is Crash8Shape_ shape&&(present||shape.sprung126>0))
                    Deform126Flap(r,dt);
                if(!coop16Client&&present&&!d.Dead){
                    float up=(c.turn*Vector3.up).y;
                    if(up<-.25f&&!r.rolled)Wreck31Apply(c,Damage31.Zone.Roof,0,.19f,-1);
                    if(up>.6f)r.rolled=false;
                }
                // The other personal body is in storage. Its wreck must not block the selected car.
                if(!present&&GarageKey78(c.key)&&!d.Burning){
                    if(d.exploded)d.Advance(dt,false);
                    if(r.solid)r.solid.enabled=false;
                    continue;
                }
                if(d.Dead){
                    Wreck31Local(r);
                    if(!coop16Client){
                        if(present)Wreck31Out(r);
                        if(d.Burning&&(r.alarm-=dt)<=0){r.alarm=.5f;Wreck31Flee(c.Map);}
                    }
                }
                // Frame caps differ across peers. Only the shared fuse uses real time.
                float step=dt;
                if(d.Burning&&coop16On){
                    double now=Coop16Now;
                    if(r.detonate==0)r.detonate=now+d.fire;
                    step=Mathf.Clamp(d.fire-(float)(r.detonate-now),0,d.fire);
                    if(coop16Client&&!r.burstShown&&now>=r.detonate){
                        r.burstShown=true;
                        Wreck31ShowBurst(c.at+Vector3.up*.65f);
                    }
                }else r.detonate=0;
                if(d.Advance(step,!coop16Client)){
                    Wreck31Send(r,true);
                    Wreck31Explosion(r);
                }
                if(d.Burning&&!fireNear46)fireNear46=FireNear46(c.Map);
                if(d.exploded)Wreck31Solid(r);
                if(!present&&(c.key< -20||r.looseParked)&&c.type>=0&&!coop16ServerOn&&(d.exploded||d.Burning)&&(c.Map-player).sqrMagnitude<400*400)
                    town.passing.Add(new Neighborhood.PassingCar{type=c.type,parked=true,pose=Matrix4x4.TRS(c.at,c.turn,Vector3.one)});
                if(r.deform124==null&&d.deform124!=null&&(present||!GarageKey78(c.key)))Deform124Restore(r,d.deform124);
                if(!Valley.Headless&&r.deform124!=null)Deform124Distance(r,(c.Map-player).sqrMagnitude);
                if(!coop16ServerOn&&c.key!=submitted127&&(d.Dead||d.Flats!=0||r.deform124!=null))wreck31Look[Coop16CarKey(c.Map)]=r;
                if(!Valley.Headless&&(c.Map-player).sqrMagnitude<160*160)Wreck31Fx(r,dt,ref fx);
            }
            // Waking a car can retire a parked record from wreck31Live.
            foreach(var (n,uid,first) in blast126Cars){
                if(n.uid!=uid||n.crash8!=0||!traffic.Contains(n)||!Crash8Wake(n))continue;
                // The overlap queries ran before this body existed.
                var body=crash8Cars[n.crash8-1].body;
                for(int j=first;j<blast133Count;j++)
                    body.AddExplosionForce(6,blast133Origins[j],12,1.5f,ForceMode.VelocityChange);
            }
            if(!coop16ServerOn)Summon127Index();
            Wreck31Quiet(fx);
        }
        void Wreck31Solid(Wreck31Record r){
            var c=r.car;
            // Loose cars already have a compound collider. Do not insert a static box inside it.
            foreach(var s in crash8Cars)if(s!=null&&s.active&&Wreck31LooseKey(s)==c.key){
                if(r.solid)r.solid.enabled=false;
                return;
            }
            if(!r.solid){
                var go=new GameObject("Burnt car");
                go.transform.SetParent(transform,false);
                r.solid=go.AddComponent<BoxCollider>();
                r.solid.size=new Vector3(c.width,1.12f,c.length);
                r.solid.center=Vector3.up*.76f;
            }
            r.solid.transform.SetPositionAndRotation(c.at,c.turn);
            r.solid.enabled=!(c.key==Wreck31Active&&motoring&&(!walking||bailRoll70));
        }
        bool Wreck31Blocked(Vector2 at){
            foreach(var r in wreck31Live)if(r.damage.exploded&&r.solid&&r.solid.enabled&&(r.car.Map-at).sqrMagnitude<25&&
                Street13BoxGap(at,r.car.Map,r.car.Way,r.car.length,r.car.width)<.3f)return true;
            return false;
        }
        Vector3 Blast126Position(){
            if(bus30Seat!=null)return CarPose14(bus30Seat).GetPosition();
            if(aboard14&&rideCar14!=null)return CarPose14(rideCar14).GetPosition();
            if(Coop16Riding)return coop16Guests[coop16Seat].at;
            if(Bike29Riding)return Bike29Body.position;
            if(TriumphRiding&&triumphModel)return triumphModel.position;
            if(lake27Riding)return Lake27Boat.Live.body.transform.position;
            return walking?walker.position:car.position;
        }
        static Vector3 Wreck31Push(Vector2 delta,float pressure,out float impact){
            // At five meters, float roundoff can turn 21 m/s into a lethal hit.
            impact=Mathf.Round(pressure*36*1000)/1000;
            return (new Vector3(delta.x,0,-delta.y).normalized+Vector3.up*.45f)*(pressure*10);
        }
        readonly Collider[] wreck31Hits=new Collider[128];
        readonly Rigidbody[] wreck31Bodies=new Rigidbody[128];
        void Wreck31ShowBurst(Vector3 at){
            wreck31Blasts++;
            if(townAudio!=null&&townAudio.Live){
                var director75=townAudio.Director23;
                int blast75=director75.bank.Find((at-Valley.CamPos).sqrMagnitude<900?"cars/near":"cars/far");
                if(blast75>=0)director75.Once(blast75,at.x,-at.z,.65f,13);
            }
            if(!Valley.Headless)Wreck31Burst(at);
        }
        void Wreck31Shock(Vector3 at,float harm,bool shown=false){
            if(!shown)Wreck31ShowBurst(at);
            var center=Move10Map(at);
            if(!coop16ServerOn&&harm>0&&!Switch30Open&&!Switch30Locked){
                Street13Hurt(harm/Street13Tough);
                // The player may have moved since the host measured the blast.
                float pressure=harm/Damage31.Harm(0);
                var push=Wreck31Push(player-center,pressure,out float impact);
                if(walking&&!Coop16Riding&&!aboard14&&!Move10Limp&&Move10Knock(push,default,default,"blast"))
                    PlayerHit80(impact,push);
            }
            int count=Physics.OverlapSphereNonAlloc(at,12,wreck31Hits,~0,QueryTriggerInteraction.Ignore),used=0;
            for(int i=0;i<count;i++){
                var body=wreck31Hits[i].attachedRigidbody;
                if(!body||body.isKinematic||coop16Client&&body!=chassis)continue;
                int j=0;while(j<used&&wreck31Bodies[j]!=body)j++;
                if(j<used)continue;
                wreck31Bodies[used++]=body;
                body.AddExplosionForce(body.mass>500?6:11,at,12,1.5f,ForceMode.VelocityChange);
            }
        }
        int Wreck128Crowd(Wreck31Car c){
            int victim=-1;
            if(folkReady)for(int i=0;i<folks.Length;i++){
                var f=folks[i];if(!f.alive||Guns27Dead(f)||Guns27Spared(i,f))continue;
                var delta=f.map-c.Map;if(delta.sqrMagnitude>=144)continue;
                float distance=(data.World(f.map,f.lift)-c.at).magnitude;
                float harm=Damage31.Harm(distance);
                if(harm<=0)continue;
                var push=Wreck31Push(delta,Damage31.Pressure(distance),out float impact);
                if(impact>21)harm=Mathf.Max(Guns27Health,harm);
                if(Guns27Harm(i,harm,false,push,"blast"))victim=f.id;
                else if(f.rag==null&&f.alive)Rag10Hit(i,push,3);
                FolkHit80(f,impact,push);
            }
            return victim;
        }
        readonly System.Collections.Generic.List<(Neighbor car,int uid,int first)> blast126Cars=new(PoolCars);
        readonly Vector3[] blast133Origins=new Vector3[128];
        int blast133Count;
        void Wreck31Explosion(Wreck31Record source){
            var c=source.car;var at=c.at+Vector3.up*.65f;int seat=source.cause;
            Wreck31Collect(c.Map,15);
            foreach(var n in traffic){
                long key=Wreck31Traffic(n);
                if(n.crash8!=0||key==c.key||!wreck31Moving.TryGetValue(key,out var pose)||(pose.at-c.at).sqrMagnitude>=100)continue;
                int i=0;
                while(i<blast126Cars.Count&&blast126Cars[i].car!=n)i++;
                if(i==blast126Cars.Count&&i<PoolCars)blast126Cars.Add((n,n.uid,blast133Count));
            }
            if(blast126Cars.Count>0&&blast133Count<blast133Origins.Length)blast133Origins[blast133Count++]=at;
            foreach(var other in wreck31Targets){
                float distance=(other.at-c.at).magnitude;
                if(other.key==c.key||distance>=12||distance<.25f)continue;
                if(wreck31.TryGetValue(other.key,out var previous)&&(previous.damage.Burning||previous.damage.exploded))continue;
                var r=Wreck31Get(other);r.cause=seat;r.damage.Blast(distance);Wreck31Send(r);
            }
            int stars=c.type==Street13PoliceType?3:1;
            if(Wreck128Crowd(c)>=0)stars=Mathf.Max(stars,2);
            foreach(var o in street13Officers)if(o!=null&&o.on&&!o.guns27Dead){
                var delta=o.map-c.Map;if(delta.sqrMagnitude>=144)continue;
                float distance=(data.World(o.map,town.WalkLift(o.map))-c.at).magnitude;
                float harm=Damage31.Harm(distance);if(harm<=0)continue;
                stars=3;var push=Wreck31Push(delta,Damage31.Pressure(distance),out float impact);
                if(impact>21)harm=Mathf.Max(Guns27Health,harm);
                if(!Guns27HarmOfficer(o,harm,false,push)&&o.rag==null)Street13Floor(o,push);
                Hit80(o.rag,o.cop,o.impact80=Code80(impact,push),false);
            }
            if(seat>=0){
                if(coop16On)Coop16Raise(seat,1,stars);
                else Street13Crime(1,stars);
            }
            Wreck31Shock(at,coop16ServerOn||coop16On&&Coop29Safe(Coop16Me)||rooms19Room!=null?0:Damage31.Harm((Blast126Position()-c.at).magnitude));
        }
    }
}
