#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;
using Damage31=Amherst.Wreck31Damage;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int wreck31Fails;
        void Wreck31Check(bool ok,string label){
            if(!ok)wreck31Fails++;
            Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"wreck31 "+label);
        }
        static byte[] Save133Shape(int marker){
            var bytes=new byte[Deform124Bytes];
            bytes[0]=(byte)marker;
            bytes[Deform124Bytes-2]=1;
            return bytes;
        }
        void Save133Dents(){
            const int seat=2;
            int[] slots={3,Slot124(100)};
            bool add=!Owned78(100);
            if(add)Grant124(100,1,0);
            int cash=StreetCash;
            for(int phase=0;phase<3;phase++){
                foreach(int slot in slots){
                    var car=new Wreck31Car(DamageKey78(0,slot),default,Quaternion.identity,ShapeOf78(ModelOfSlot124(slot)));
                    Wreck31Get(car).damage=new Damage31{engine=.1f,deform124=Save133Shape(slot)};
                }
                // Stop between the two reliable reads without depending on frame timing.
                Wreck31BeginGuest();
                coop16Client=true;wreck31GuestSeat=seat;
                foreach(int slot in slots){
                    var car=new Wreck31Car(DamageKey78(seat,slot),default,Quaternion.identity,ShapeOf78(ModelOfSlot124(slot)));
                    var record=Wreck31Get(car);
                    Deform124Mechanics(record.damage,new Damage31{engine=.2f});
                    if(phase>0)Deform124Restore(record,Save133Shape(slot+10));
                    if(phase==2){
                        Wreck128Clear(car.key);
                        Wreck31Check(Wreck31Get(car).damage.deform124==null,"save133 no old dents after clear");
                        Wreck128Clear(car.key);
                    }
                }
                Wreck31Save(extras);Street13StageCash();U4Save.Flush();
                var during=Save133Read(out _);
                coop16Client=false;
                Wreck31EndGuest(seat);
                Save();
                var after=Save133Read(out _);
                Wreck31Load(after);
                foreach(int slot in slots){
                    string expected=phase==2?"":new Damage31{engine=.2f,deform124=Save133Shape(slot+10*phase)}.Save();
                    Wreck31Check(during.GetString(damageKeys78[slot])==expected&&after.GetString(damageKeys78[slot])==expected&&
                        (GarageDamage85(slot)?.Save()??"")==expected&&during.GetInt(Street13CashKey,-1)==cash&&
                        after.GetInt(Street13CashKey,-1)==cash,$"save133 shape phase={phase} slot={slot}");
                }
            }
            if(add)titles124.Remove(TitleFor124(100));
        }
        IEnumerator Save133Repair(bool refuse){
            int price=Skills16.RepairPrice(Shops15Places.RepairPrice);
            var shop=Shops15Host.Show15Live;
            int garage=System.Array.FindIndex(Shops15Places.All,p=>p.kind==Shops15Places.Garage);
            StreetWallet.RestoreCash(900);
            Save();U4Save.Finish();
            StreetWallet.RestoreCash(1000);
            shop.Show15Open(garage);
            int model=OwnModel78,slot=OwnSlot78;
            // An order for a different car must be refused by the host.
            if(refuse)OwnModel78=model==100?0:100;
            if(shop.Shops15Pay(price,"repair",false))Repair128Order(price);
            OwnModel78=model;
            shop.Shops15Close();
            var pending=Save133Read(out _);
            if(!refuse)Coop16Check(knife20OwnFlat==1&&Wreck31Current!=null,"wreck31 repair waits for host");
            Coop16Check(Repair128Pending&&StreetCash==1000-price&&pending.GetInt(Street13CashKey)==1000&&
                pending.GetString(damageKeys78[slot]).Length>0,"save133 shop closed before receipt",$"fee={price}");
            Save();
            Coop16Check(Save133Read(out _).GetInt(Street13CashKey)==1000,"save133 one pending refund");
            yield return Coop16Until(()=>!Repair128Pending,10);
            var settled=Save133Read(out _);
            int expected=refuse?1000:1000-price;
            Coop16Check(coop16Waited&&StreetCash==expected&&settled.GetInt(Street13CashKey)==expected&&
                (settled.GetString(damageKeys78[slot]).Length>0)==refuse,"save133 repair receipt",$"refused={refuse} cash={StreetCash}");
        }
        IEnumerator Wreck31Picture(string step){
            yield return new WaitForEndOfFrame();
            var dir=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Application.persistentDataPath;
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,"wreck31-"+step+".png"));
            yield return null;yield return null;
        }
        void Wreck133Pileup(){
            Crash8CarsClear();
            traffic.Clear();
            var center=player+Vector2.right*20;
            var victims=new long[2];
            for(int i=0;i<Crash8Slots;i++){
                var spot=player+new Vector2(-18+i%4*4,i/4*5);
                var s=Crash8Spawn(2,data.World(spot),Quaternion.identity,Vector3.zero);
                s.parked=true;s.wreck31Key=Wreck31Park(spot);
                if(i>=2)continue;
                s.age=10+i;s.unseen=2;victims[i]=s.wreck31Key;
                Wreck31Get(new Wreck31Car(s.wreck31Key,s.body.position,Quaternion.identity,2)).damage.engine=.1f;
            }
            for(int i=0;i<2;i++){
                var n=new Neighbor{type=2,uid=63000+i,lane=center+Vector2.up*(i==0?6:-6),forward=Vector2.right,speed=4};
                traffic.Add(n);Wreck31Get(Wreck31Lane(n)).damage.engine=.1f;
            }
            Wreck31Collect(center,15);
            foreach(var c in wreck31Targets)if((c.Map-center).sqrMagnitude<225)Wreck31Get(c);
            var watch=Wreck31Get(new Wreck31Car(-900001,data.World(player),Quaternion.identity));
            for(int i=0;i<2;i++){
                var at=center+Vector2.right*i;
                Wreck31Get(new Wreck31Car(-900002-i,data.World(at),Quaternion.identity,2)).damage.fire=.001f;
            }
            int wakes=crash8Woken,blasts=wreck31Blasts;
            Wreck31Tick(.02f);
            Wreck31Check(wreck31Blasts==blasts+2&&crash8Woken==wakes+2&&traffic[0].crash8!=0&&traffic[1].crash8!=0&&
                Wreck31At(victims[0])==null&&Wreck31At(victims[1])==null,"two blasts retire two parked wrecks and wake each car once");
            Wreck31Check(watch.missing==.02f&&On(Valley.Sys.Play),"survivor ticked once and Play live");
            var next=new Wreck31Car(-900004,data.World(player),Quaternion.identity,2);
            Wreck31Apply(next,Damage31.Zone.Front,0,.1f,-1);
            Wreck31Check(Wreck31At(next.key)?.engine>0,"next car takes damage");
        }
        IEnumerator Wreck31Probe(){
            while(!ready||!street13On||!folkReady)yield return null;
            testThrottle=false;page=0;mute=true;
            Coop16OnRoad(coop16Town,0);
            yield return Guns27Wait(2);
            Save133Dents();
            var baseMap=player;guns27Along=Direction(heading);
            var side=Life21Right(guns27Along);
            guns27Spot=player-guns27Along*16;
            Guns27Stand();parked=baseMap;parkedHeading=Heading(guns27Along);
            frozenTraffic=true;Guns27Empty();Wreck31Forget(Wreck31Active);
            yield return Guns27Wait(.4f);
            Guns27View(baseMap,5,5,2.4f,43);
            yield return Wreck31Picture("sound");
            var target=Wreck31Here();
            var nose=target.at+target.turn*new Vector3(-.25f,.75f,2.1f);
            var store=new Valley.Store();
            for(int i=1;i<=5;i++){
                Wreck31Crash(target,nose,16,0);
                var d=Wreck31Current;
                Wreck31Check(d!=null&&(int)d.Stage==(i==4?5:i),$"frontal impacts {i} at 16 m/s, {d?.Stage}");
                if(i==3){
                    // The save already holds the dents that are still being worked out.
                    Wreck31Save(store);string before=store.GetString(damageKeys78[OwnSlot78]);Wreck31Load(store);
                    Wreck31Check(before.Length>0&&Wreck31Current?.Save()==before&&Wreck31Current.Stage==d.Stage,"save and load");
                }
                if(i<5){yield return Guns27Wait(.75f);yield return Wreck31Picture("crash-"+i);}
            }
            Wreck31Save(store);Wreck31Load(store);
            Wreck31Check(Wreck31Current.Dead&&!Wreck31Current.Burning,"no saved fire");
            Wreck31Check(Wreck31Repair(),"shop repair");
            var second=FreeCar();
            if(second==null){Wreck31Check(false,"traffic slot");Application.Quit(3);yield break;}
            second.Fresh();second.uid=++carSerial;second.type=1;second.color=2;second.road=data.roads[street.id];
            second.lane=second.position=baseMap+side*3.3f;second.forward=guns27Along;
            second.step=second.to=1;traffic.Add(second);
            yield return null;
            int stage=0;
            var ray=target.turn*Vector3.back;
            for(int i=1;i<=10;i++){
                var hit=Guns27Block(nose-ray*4,ray,8,true);
                Wreck31Check(hit.kind==3&&hit.wreck31Car.key==target.key,"shot ray "+i);
                Wreck31Shoot(hit,7,0);
                var d=Wreck31Current;
                if(d==null||stage==(int)d.Stage)continue;
                stage=(int)d.Stage;
                Wreck31Check(stage>=1&&stage<=5&&i==new[]{0,2,5,7,0,10}[stage],$"shot {i} {d.Stage}");
                if(stage<5){yield return Guns27Wait(.6f);yield return Wreck31Picture("shot-"+stage);}
            }
            if(Wreck31Current?.Burning!=true){Wreck31Check(false,"fire");Application.Quit(3);yield break;}
            float start=Valley.Time;int blasts=wreck31Blasts;
            yield return Guns27Wait(.6f);yield return Wreck31Picture("small-fire");
            yield return Guns27Wait(5);yield return Wreck31Picture("spread");
            float deadline=Time.realtimeSinceStartup+25;
            while(Wreck31Current.fire>.25f&&Time.realtimeSinceStartup<deadline)yield return null;
            int[] distances={2,6,12},slots=new int[3];
            for(int i=0;i<3;i++)slots[i]=Guns27Person(baseMap-side*distances[i],false);
            while(!Wreck31Current.exploded&&Time.realtimeSinceStartup<deadline){
                for(int i=0;i<3;i++)Guns27Hold(slots[i],baseMap-side*distances[i]);
                yield return null;
            }
            float elapsed=Valley.Time-start;
            Wreck31Check(wreck31Blasts==blasts+1&&elapsed>=14&&elapsed<=17,$"one blast after {elapsed:F2}s");
            for(int i=0;i<3;i++){
                var f=folks[slots[i]];float hurt=Guns27Dead(f)?100:f.guns27HurtId==f.id?f.guns27Hurt:0;
                Wreck31Check(Mathf.Abs(hurt-Damage31.Harm(distances[i]))<1,$"person {f.id} at {distances[i]}m hurt {hurt:F1}");
            }
            yield return Wreck31Picture("explosion");
            yield return Guns27Wait(.5f);
            var next=Wreck31At(Wreck31Traffic(second));
            Wreck31Check(next!=null&&next.Burning&&!next.exploded,"second car delayed");
            Wreck31Check(DriverOut23(second),"driver out");
            var box=wreck31[target.key].solid;
            Physics.SyncTransforms();
            Wreck31Check(box&&box.enabled&&!box.isTrigger&&box.Raycast(new Ray(target.at+Vector3.up*4,Vector3.down),out _,6)&&Wreck31Blocked(baseMap),"wreck solid");
            Wreck31Check(!Wreck31Repair(),"wreck cannot be repaired");
            yield return Guns27Wait(16);
            Wreck31Check(next!=null&&next.exploded&&wreck31Blasts==blasts+2,"two blasts total");
            yield return Guns27Wait(6);yield return Wreck31Picture("burnt");
            Wreck31Check(Wreck31Current.exploded&&Wreck31Current.ash==0&&box,"burnt wreck remains");
            Wreck133Pileup();
            ReleaseCamera();Application.Quit(wreck31Fails==0?0:3);
        }

        IEnumerator Wreck31Pair(bool host){
            var spot=coop16Town+new Vector2(97.25f,81.75f);
            long garage=Wreck31Park(spot);
            if(host){
                Coop16OnRoad(coop16Town,0);
                Wreck31Forget(Wreck31Own(0));
                Wreck31Apply(Wreck31Here(),Damage31.Zone.Front,0,.4f,-1);
            }else{
                Upgrades20Cars.Add(new Car20{x=spot.x,y=spot.y,type=1,paint=3});
                Wreck31Get(new Wreck31Car(garage,data.World(spot),Quaternion.identity,1)).damage.engine=.3f;
                if(!Owned78(100))Grant124(100,1,0);
                Wreck31Get(Wreck31Here()).damage=new Damage31{engine=.2f,deform124=Save133Shape(3)};
                Wreck31Get(new Wreck31Car(DamageKey78(0,Slot124(100)),default,Quaternion.identity,Cars18.Sedan))
                    .damage=new Damage31{engine=.1f,deform124=Save133Shape(4)};
                for(int attempt=0;attempt<10&&!coop16On;attempt++){
                    Coop16JoinTyped();yield return Coop16Until(()=>coop16On||coop16==null,12);
                    if(!coop16On)yield return Coop16Wait(2);
                }
            }
            // A dedicated host has no player car to damage or blow up.
            if(coop16Duo>0){
                yield return Coop16Until(()=>coop16On&&Wreck31Current?.engine==.2f&&
                    Wreck31At(DamageKey78(Coop16Me,Slot124(100)))?.engine==.1f,30);
                Coop16Check(coop16Waited,"save133 dedicated garage import");
                if(coop16Waited){
                    yield return Coop16Wait(1);
                    yield return Save133Repair(true);
                    knife20OwnFlat=1;
                    yield return Save133Repair(false);
                    Coop16Stop();
                    Save();
                    var copy=Save133Read(out _);
                    Coop16Check(copy.GetString(damageKeys78[OwnSlot78])==""&&
                        copy.GetString(damageKeys78[Slot124(100)])==new Damage31{engine=.1f,deform124=Save133Shape(4)}.Save(),
                        "save133 dedicated leave keeps only dealer dents");
                }
                Coop16Done();yield break;
            }
            yield return Coop16Until(()=>coop16On&&coop16Guests[host?1:0].heard&&Wreck31At(Wreck31Own(0))?.Stage==Damage31.Step.Steam,100);
            long key=Wreck31Own(0);
            Coop16Check(coop16Waited,"wreck31 late join sees existing damage");
            if(!coop16Waited){Coop16Done();yield break;}
            yield return Coop16Until(()=>Wreck31At(garage)?.engine==.3f&&Wreck31At(Wreck31Own(1))?.engine==.2f,10);
            Coop16Check(coop16Waited,"wreck31 personal and garage imports");
            yield return Coop16Stage(28,20);
            if(!host){
                yield return Save133Repair(true);
                knife20OwnFlat=1;
                yield return Save133Repair(false);
            }
            yield return Coop16Until(()=>Wreck31At(Wreck31Own(1))==null&&(host||knife20OwnFlat==0),30);
            Coop16Check(coop16Waited,"wreck31 repair confirmed");
            yield return Coop16Stage(29,20);
            if(!host){
                yield return Coop16Wait(.5f);
                Coop16Stop();
                Wreck31Get(Wreck31Here()).damage.engine=.5f;
                Wreck31Forget(garage);
                yield return Coop16Wait(1);
                Coop16JoinTyped();
            }else{
                yield return Coop16Until(()=>!coop16Guests[1].heard,10);
                Coop16Check(coop16Waited,"wreck31 guest left");
            }
            yield return Coop16Until(()=>coop16On&&coop16Guests[host?1:0].heard&&Wreck31At(garage)?.engine==.3f,20);
            Coop16Check(coop16Waited,"wreck31 rejoin keeps garage damage");
            if(!coop16Waited){Coop16Done();yield break;}
            yield return Coop16Stage(31,20);
            Coop16Check(Wreck31At(Wreck31Own(1))==null,"wreck31 stale import cannot undo repair");
            int was=wreck31Blasts;
            if(host)Wreck31Apply(Wreck31Here(),Damage31.Zone.Front,0,.42f,-1);
            yield return Coop16Until(()=>Wreck31At(key)?.Burning==true,10);
            Coop16Check(coop16Waited,"wreck31 burning");
            // Clear the blast radius on foot, keeping the damaged car where it was.
            yield return Coop16Wait(1);
            if(walking)player=lastPose=parked+Direction(parkedHeading)*18;
            yield return Coop16Until(()=>Wreck31At(key)?.exploded==true,25);
            Coop16Check(coop16Waited&&wreck31Blasts==was+1,"wreck31 single shared explosion");
            yield return Coop16Stage(32,20);
            Coop16Done();
        }
    }
}
#endif
