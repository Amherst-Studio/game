using UnityEngine;
using static Amherst.WorldData;
using Damage31=Amherst.Wreck31Damage;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        long wreck31Abandoned=-100000;
        float wreck31WaterAt=-1;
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
            Wreck31Apply(Wreck31Here(),Damage31.Zone.Water,0,.22f,-1);
        }
        long Wreck31LooseKey(Crash8Car s)=>s.car!=null?Wreck31Traffic(s.car):
            s.collide16Owner>0&&s.collide16Owner<=Street13CopCount?Wreck31Police(s.collide16Owner-1):s.wreck31Key;
        internal void Wreck31LooseContact(int slot,Collision hit){
            if(coop16Client||hit.contactCount==0||hit.rigidbody==chassis)return;
            var s=crash8Cars[slot];
            if(s==null||!s.active)return;
            if(s.car!=null&&s.car.uid==s.uid&&hit.rigidbody!=null&&hit.relativeVelocity.sqrMagnitude>=Rage27Impact*Rage27Impact){
                // Both cars can be loose before they actually touch. Count the contact once.
                for(int j=slot+1;j<crash8Cars.Length;j++){
                    var other=crash8Cars[j];
                    if(other==null||!other.active||other.body!=hit.rigidbody||other.car==null||other.car.uid!=other.uid)continue;
                    var normal=-SolidMap(hit.GetContact(0).normal).normalized;
                    NpcHit440(s.car,other.car,s.car.Facing*s.car.speed,other.car.Facing*other.car.speed,normal);
                    break;
                }
            }
            if(s.wreck31Wait>0)return;
            var contact=hit.GetContact(0);
            if(contact.normal.y>.8f&&(s.body.rotation*Vector3.up).y>.7f)return;
            float dv=Mathf.Min(hit.impulse.magnitude/s.body.mass,hit.relativeVelocity.magnitude*1.25f);
            if(dv<=5)return;
            long key=Wreck31LooseKey(s);
            if(key==0)return;
            s.wreck31Wait=.18f;
            Wreck31Hit(new Wreck31Car(key,s.body.position,s.body.rotation,s.type),contact.point,Damage31.Energy(dv),-1);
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
                    wreck31[key].rolled=true;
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
            if(driver!=null){
                if(DriverOut23(driver)){r.outOfCar=true;return;}
                if(driver.ride14){Eject14();if(driverSeat14)driverSeat14.gameObject.SetActive(false);}
            }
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
            if(!coop16ServerOn){Wreck31Roll();Wreck31PaintOwn();}
            if(!coop16Client)Wreck31LooseTick(dt);
            wreck31Look.Clear();
            if(wreck31Live.Count==0){Wreck31Quiet();return;}
            Wreck31Mobile();
            int fx=0;
            Summon127Index();
            for(int i=wreck31Live.Count-1;i>=0;i--){
                var r=wreck31Live[i];var d=r.damage;
                bool present=wreck31Moving.TryGetValue(r.car.key,out var pose);
                if(present){r.car=pose;r.missing=0;if(pose.key>0)r.looseParked=true;}
                else r.missing+=dt;
                if(r.stored){
                    if(!present&&(d.Dead||!Summon127InTransit(r.car.key)))continue;
                    r.stored=false;Wreck31Send(r);
                }
                if(!coop16Client&&r.car.key<=-1000&&!d.Burning&&!d.exploded&&r.missing>3){Wreck31Forget(r.car.key);continue;}
                var c=r.car;
                if(!coop16Client&&present&&(c.key<=-21&&!GarageKey78(c.key)||c.key>0)&&!d.Dead){
                    float up=(c.turn*Vector3.up).y;
                    if(up<-.25f&&!r.rolled){Wreck31Apply(c,Damage31.Zone.Roof,0,.19f,-1);r.rolled=true;}
                    if(up>.6f)r.rolled=false;
                }
                // The other personal body is in storage. Its wreck must not block the selected car.
                if(!present&&GarageKey78(c.key)&&!d.Burning){
                    if(d.exploded)d.Advance(dt,false);
                    if(r.solid)r.solid.enabled=false;
                    continue;
                }
                if(d.Dead){
                    if(bus30Seat!=null&&c.key==Wreck31Traffic(bus30Seat))Bus30Evacuate(d.Burning);
                    if(c.key==Wreck31Phone(Coop16Me)&&aboard14){
                        Eject14();if(driverSeat14)driverSeat14.gameObject.SetActive(false);
                    }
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
                if(d.exploded)Wreck31Solid(r);
                if(!present&&(c.key< -20||r.looseParked)&&c.type>=0&&!coop16ServerOn&&(d.exploded||d.Burning)&&(c.Map-player).sqrMagnitude<400*400)
                    town.passing.Add(new Neighborhood.PassingCar{type=c.type,parked=true,pose=Matrix4x4.TRS(c.at,c.turn,Vector3.one)});
                if(!coop16ServerOn&&(d.Dead||d.Flats!=0))wreck31Look[Coop16CarKey(c.Map)]=r;
                if(!Valley.Headless&&(c.Map-player).sqrMagnitude<160*160)Wreck31Fx(r,dt,ref fx);
            }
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
        static Vector3 Wreck31Push(Vector2 delta){
            float force=Damage31.Pressure(delta.magnitude)*10;
            return (new Vector3(delta.x,0,-delta.y).normalized+Vector3.up*.45f)*force;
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
                if(walking&&!Coop16Riding&&!aboard14&&!Move10Limp&&Move10Knock(Wreck31Push(player-center),default,default,"blast"))
                    PlayerHit80(Damage31.Pressure((player-center).magnitude)*36,Wreck31Push(player-center));
            }
            int count=Physics.OverlapSphereNonAlloc(at,12,wreck31Hits,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),used=0;
            for(int i=0;i<count;i++){
                var body=wreck31Hits[i].attachedRigidbody;
                if(!body||body.isKinematic||coop16Client&&body!=chassis)continue;
                int j=0;while(j<used&&wreck31Bodies[j]!=body)j++;
                if(j<used)continue;
                wreck31Bodies[used++]=body;
                body.AddExplosionForce(body.mass>500?6:11,at,12,1.5f,ForceMode.VelocityChange);
            }
        }
        void Wreck31Explosion(Wreck31Record source){
            var c=source.car;var at=c.at+Vector3.up*.65f;int seat=source.cause;
            Wreck31Collect(c.Map,15);
            foreach(var n in traffic)if(Wreck31Traffic(n)!=c.key&&(n.lane-c.Map).sqrMagnitude<100&&n.crash8==0)Crash8Wake(n);
            foreach(var other in wreck31Targets){
                float distance=(other.at-c.at).magnitude;
                if(other.key==c.key||distance>=12||distance<.25f)continue;
                if(wreck31.TryGetValue(other.key,out var previous)&&(previous.damage.Burning||previous.damage.exploded))continue;
                var r=Wreck31Get(other);r.cause=seat;r.damage.Blast(distance);Wreck31Send(r);
                if(r.damage.Burning)SirenCall505(other.Map,true);
            }
            int stars=c.type==Street13PoliceType?3:1;
            if(folkReady)for(int i=0;i<folks.Length;i++){
                var f=folks[i];if(!f.alive||Guns27Dead(f)||Guns27Spared(i,f))continue;
                var delta=f.map-c.Map;float harm=Damage31.Harm(delta.magnitude);
                if(harm<=0)continue;
                var push=Wreck31Push(delta);
                if(Damage31.Pressure(delta.magnitude)*36>21&&(gore80!=2||coop16On))harm=Mathf.Max(Guns27Health,harm);
                if(Guns27Harm(i,harm,false,push,"blast"))stars=Mathf.Max(stars,2);
                else if(f.rag==null&&f.alive)Rag10Hit(i,push,3);
                FolkHit80(f,Damage31.Pressure(delta.magnitude)*36,push);
            }
            foreach(var o in street13Officers)if(o!=null&&o.on&&!o.guns27Dead){
                var delta=o.map-c.Map;float harm=Damage31.Harm(delta.magnitude);if(harm<=0)continue;
                stars=3;var push=Wreck31Push(delta);
                if(Damage31.Pressure(delta.magnitude)*36>21&&(gore80!=2||coop16On))harm=Mathf.Max(Guns27Health,harm);
                if(!Guns27HarmOfficer(o,harm,false,push)&&o.rag==null)Street13Floor(o,push);
                Hit80(o.rag,o.cop,o.impact80=Code80(Damage31.Pressure(delta.magnitude)*36,push),false);
            }
            if(seat>=0){
                if(coop16On)Coop16Raise(seat,1,stars);
                else Street13Crime(1,stars);
            }
            Wreck31Shock(at,coop16ServerOn||coop16On&&Coop29Safe(Coop16Me)||rooms19Room!=null?0:Damage31.Harm((player-c.Map).magnitude));
        }
    }
}
