using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;
using Damage31=Amherst.Wreck31Damage;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // The same streamed poses used by Street13MapCar, including baked cars.
        internal void Wreck31Map(List<Homecoming.Wreck31Car> cars,Vector2 eye,float range){
            float reach=range*range;
            foreach(var block in active.Values){
                if(block.fixedCars!=null)foreach(var car in block.fixedCars)
                    if((new Vector2(car.pose.m03,-car.pose.m23)-eye).sqrMagnitude<reach)
                        cars.Add(Homecoming.Wreck31Standing(car.pose,car.type));
                for(int id=44;id<50;id++)if(block.elements.TryGetValue(id,out var list))
                    foreach(var p in list)if((new Vector2(p.m03,-p.m23)-eye).sqrMagnitude<reach)
                        cars.Add(Homecoming.Wreck31Standing(p,Cars18.Stand(p)));
            }
        }
    }

    public sealed partial class Homecoming
    {
        // Negative keys are mobile. Parked cars use centimetres as on the Thing wire.
        static long Wreck31Own(int seat,bool coupe)=>(coupe?-1:-6)-System.Math.Max(0,seat);
        static readonly string[] damageKeys78=DamageNames124();
        static string[] DamageNames124(){
            var keys=new string[4+Cars18.Count];
            keys[0]="wreck31.coupe";keys[1]="wreck31.gt";keys[2]="wreck78.v8";keys[3]="wreck78.hatch";
            for(int i=4;i<keys.Length;i++)keys[i]="wreck124."+(i-4);
            return keys;
        }
        static long DamageKey78(int seat,int slot)=>slot>=4?-500-5*(slot-4)-System.Math.Max(0,seat):slot<2?Wreck31Own(seat,slot==0):(slot==2?-51:-56)-System.Math.Max(0,seat);
        static bool GarageKey78(long key)=>key<0&&key>=-10||key<=-51&&key>=-60||key<=-500&&key>-500-5*Cars18.Count;
        // A demonstration car has no save slot, even when it matches a title.
        static long Dealer126LoanKey(int seat,int model)=>(model==0?-61:model==1?-66:-71)-seat;
        static int Fix127GuestSlot(Coop16Guest g)=>g.shape78==Cars18.Muscle?2:g.shape78==Cars18.Hatchback?3:g.shape78>=0?4+g.shape78:(g.flags&F16Coupe)!=0?0:1;
        long Wreck31Own(int seat){
            if(!coop16On||seat==Coop16Me)return loaned78?Dealer126LoanKey(seat,OwnModel78):DamageKey78(seat,OwnSlot78);
            var g=coop16Guests[seat];
            if(g.dealer126Loan!=0)return g.dealer126Loan;
            return DamageKey78(seat,Fix127GuestSlot(g));
        }
        static long Wreck31Rally(int seat)=>-41-seat;
        static long Wreck31Taken(int seat)=>-11-seat;
        static long Wreck31Police(int i)=>-21-i;
        static long Wreck31Job(int k)=>-100-k;
        static long Wreck31Phone(int seat)=>-31-seat;
        long Wreck31Traffic(Neighbor c)=>c.ride14?Wreck31Phone(Coop16Me):-1000-(c.uid&65535);
        static long Wreck31Park(Vector2 p)=>((long)(Mathf.RoundToInt(p.x*100)+5000000)<<32)|(uint)(Mathf.RoundToInt(p.y*100)+5000000);
        long Wreck31Active=>missions13LoanActor>=0?Wreck31Job(missions13LoanActor):
            UsingLoan31?Wreck31Rally(Coop16Me):street13Other?Wreck31Taken(Coop16Me):Wreck31Own(Coop16Me);
        long Wreck31Peer(int seat){
            var g=coop16Guests[seat];
            if(Coop29Phone(g))return Wreck31Phone(seat);
            return (g.flags&F16Other)==0&&g.bailKind70!=32?Wreck31Own(seat):
                missions13!=null&&g.loan>=0&&g.loan<missions13.CastCount?Wreck31Job(g.loan):g.rallyLoan31!=0?Wreck31Rally(seat):Wreck31Taken(seat);
        }
        internal struct Wreck31Car {
            public long key;
            public Vector3 at;
            public Quaternion turn;
            public float width,length;
            public int type;
            public Vector2 Map=>new Vector2(at.x,-at.z);
            public Vector2 Way=>Move10Map(turn*Vector3.forward).normalized;
            public Wreck31Car(long key,Vector3 at,Quaternion turn,int type=-1){
                this.key=key;this.at=at;this.turn=turn;this.type=type<0?-1:type%Valley.CarLength.Length;
                width=type<0?1.95f:Valley.CarWidth[type%Valley.CarWidth.Length];length=type<0?4.3f:Valley.CarLength[type%Valley.CarLength.Length];
            }
        }
        internal static Wreck31Car Wreck31Standing(Matrix4x4 pose,int type)=>
            new Wreck31Car(Wreck31Park(new Vector2(pose.m03,-pose.m23)),pose.GetPosition(),pose.rotation,type);
        sealed class Wreck31Record {
            public Wreck31Car car;
            public Damage31 damage=new Damage31();
            public int cause=-1;
            public bool outOfCar,warned,rolled,looseParked,stored;
            public float emit,alarm,missing;
            internal double detonate;
            internal bool burstShown;
            internal int flatsHeard122;
            public BoxCollider solid;
            internal Deform124State deform124;
        }
        readonly Dictionary<long,Wreck31Record> wreck31=new Dictionary<long,Wreck31Record>(128);
        readonly List<Wreck31Record> wreck31Live=new List<Wreck31Record>(128);
        readonly List<Wreck31Car> wreck31Ray=new List<Wreck31Car>(256);
        readonly List<Wreck31Car> wreck31Targets=new List<Wreck31Car>(512);
        readonly Dictionary<long,Wreck31Car> wreck31Moving=new Dictionary<long,Wreck31Car>(128);
        readonly Dictionary<Vector2Int,Wreck31Record> wreck31Look=new Dictionary<Vector2Int,Wreck31Record>(128);
        // Fast check so standing parked cars skip per-car damage lookups when no car is damaged.
        internal bool Wreck31Any316=>wreck31Look.Count>0;
        Damage31 Wreck31At(long key)=>wreck31.TryGetValue(key,out var r)?r.damage:null;
        internal Damage31 Wreck31Current=>Wreck31At(Wreck31Active);
        bool Wreck31Dead(long key)=>Wreck31At(key)?.Dead==true;
        Wreck31Record Wreck31Get(Wreck31Car car){
            if(wreck31.TryGetValue(car.key,out var r)){r.car=car;return r;}
            r=new Wreck31Record{car=car};
            if(coop16Client&&GarageKey78(car.key))Save133SeedDents(r);
            wreck31.Add(car.key,r);wreck31Live.Add(r);
            return r;
        }
        void Wreck31Forget(long key,int repair128Seat=-1){
            if(!wreck31.TryGetValue(key,out var r))return;
            Deform124Release(r);
            if(r.solid)Destroy(r.solid.gameObject);
            wreck31.Remove(key);wreck31Live.Remove(r);
            if(coop16On&&!coop16Client)Wreck31RemoveNet(key,repair128Seat);
        }
        void Wreck31Move(long key,long to){
            if(coop16Client||key==to)return;
            Wreck31Forget(to);
            if(wreck31.TryGetValue(key,out var r)){
                wreck31.Remove(key);
                if(coop16On)Wreck31RemoveNet(key);
                r.car.key=to;r.looseParked=r.stored=false;
                if(to>0){
                    var p=new Vector2(((to>>32)-5000000)*.01f,((int)to-5000000)*.01f);
                    r.car.at=data.World(p,0);
                }
                wreck31[to]=r;
                Wreck31Send(r);
                Deform124SendSnapshot(r);
            }
        }
        long repair128Key;
        int repair128Price,repair128Limit;
        int Repair128Restored(int cash)=>Mathf.Min(repair128Limit,cash+repair128Price);
        internal bool Repair128Pending=>repair128Key!=0;
        internal void Repair128Order(int price){
            // Keep the quote if the shop closes or the driver changes cars.
            long key=repair128Key=Wreck31Active;
            repair128Price=price;
            // Older wallets may already exceed the current cash limit.
            repair128Limit=Mathf.Max(Wallet.CashLimit,StreetCash+price);
            bool accepted=Wreck31Repair();
            if(!accepted||!coop16Client)Repair128Result(key,accepted);
        }
        void Repair128Result(long key,bool success){
            if(key==0||key!=repair128Key)return;
            int refund=Repair128Restored(StreetCash);
            repair128Key=0;repair128Price=repair128Limit=0;
            if(success)Save();
            else{
                if(refund>Wallet.CashLimit)StreetWallet.RestoreCash(refund);
                else StreetPay(refund-StreetCash,"Garage refund");
                Street13StageCash();U4Save.Flush();
            }
            Tell(success?"Panels set":"Repair canceled. Cash returned.");
        }
        internal bool Wreck31Repair(){
            var d=Wreck31Current;
            if(d!=null&&!d.Repairable)return false;
            if(coop16Client)return Wreck31RequestRepair();
            Wreck31Forget(Wreck31Active);
            Wreck31Mend();return true;
        }
        void Wreck31Mend(){knife20OwnFlat=0;Crash8Repair();}
        void Wreck31Load(Valley.Store store){
            for(int i=0;i<damageKeys78.Length;i++){
                long id=DamageKey78(Coop16Me,i);
                Wreck31Forget(id);
                int model=ModelOfSlot124(i);
                string s=store.GetString(damageKeys78[i]);
                if(Dealer126Stored(model) is Title124 away){away.dealer126Damage=s;continue;}
                if(!Owned78(model))continue;
                if(s.Length>0)Wreck31Get(new Wreck31Car(id,default,Quaternion.identity)).damage=Damage31.Load(s);
            }
        }
        Damage31 GarageDamage85(int slot)=>Fix127GarageRecord(slot)?.damage;
        Wreck31Record Fix127GarageRecord(int slot){
            long key=DamageKey78(coop16Client?wreck31GuestSeat:0,slot);
            if(wreck31.TryGetValue(key,out var current)||!coop16Client||(cleared85&(1<<slot))!=0)return current;
            key=DamageKey78(0,slot);
            foreach(var saved in wreck31Private)if(saved.car.key==key)return saved;
            return null;
        }
        void Wreck31Save(Valley.Store store){
            for(int i=0;i<damageKeys78.Length;i++)
                store.SetString(damageKeys78[i],Dealer126Stored(ModelOfSlot124(i))?.dealer126Damage??Fix127SaveDamage(Fix127GarageRecord(i))??"");
            store.Remove("wreck31.own");
        }

        Wreck31Car Wreck31Here()=>new Wreck31Car(Wreck31Active,car.position,car.rotation,Missions13Kind);
        Wreck31Car Wreck31Lane(Neighbor n){
            if(n.crash8==0)return new Wreck31Car(Wreck31Traffic(n),data.spans.Position(n.lane,n.deck,0),data.spans.Rotation(n.lane,Heading(n.Facing),n.deck),n.type);
            var pose=Crash8Pose(n);
            return new Wreck31Car(Wreck31Traffic(n),pose.GetPosition(),pose.rotation,n.type);
        }
        void Wreck31Mobile(bool all=false){
            wreck31Moving.Clear();
            if(town!=null&&town.DealerFound78)for(int i=0;i<(DealerOpen78?3:2);i++){
                long key=Wreck31Park(DisplayAt78(i));
                if(all||wreck31.ContainsKey(key))wreck31Moving[key]=DisplayTarget78(i);
            }
            if(!coop16ServerOn&&car&&!Summon124Moving){
                long own=Wreck31Own(Coop16Me);
                if(street13Other){
                    wreck31Moving[own]=new Wreck31Car(own,data.World(street13OwnMap,0),data.Orientation(street13OwnMap,street13OwnHeading));
                }
                if(!aboard14&&!Coop16Riding&&!Wreck31NonCar)wreck31Moving[Wreck31Active]=Wreck31Here();
                else wreck31Moving[own]=new Wreck31Car(own,data.World(parked,0),data.Orientation(parked,parkedHeading));
            }
            for(int i=0;coop16On&&i<coop29SolidCount;i++){
                ref var b=ref coop29Solids[i];
                if(b.seat<0||b.size.x<1||!coop16Guests[b.seat].heard)continue;
                long k=b.size.y<1?Wreck31Own(b.seat):Wreck31Peer(b.seat);
                wreck31Moving[k]=new Wreck31Car(k,b.at,b.turn,b.size.y<1?coop16Guests[b.seat].shape78:coop16Guests[b.seat].type);
            }
            Summon124Targets();
            foreach(var n in traffic){
                long k=Wreck31Traffic(n);
                if(all||wreck31.ContainsKey(k))wreck31Moving[k]=Wreck31Lane(n);
            }
            if(coop16Client)for(int i=0;i<coop16CarCount;i++){
                var n=coop16Cars[i];if((n.flags&2)==0)continue;
                long k=-1000-n.uid;wreck31Moving[k]=new Wreck31Car(k,n.at,n.turn,n.type);
            }
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];if(c==null||!c.on)continue;
                long k=Wreck31Police(i);wreck31Moving[k]=new Wreck31Car(k,c.at,c.turn,Street13PoliceType);
            }
            for(int i=0;missions13!=null&&i<missions13.CastCount;i++){
                var a=missions13Actors[i];long k=Wreck31Job(i);
                if(a==null||!a.here||a.kind!=Activities.Stuff.Vehicle||a.model=="bicycle"||wreck31Moving.ContainsKey(k))continue;
                wreck31Moving[k]=new Wreck31Car(k,data.World(a.at,a.lift),data.Orientation(a.at,a.facing),a.shape);
            }
            foreach(var s in crash8Cars)if(s!=null&&s.active&&s.parked&&s.wreck31Key!=0)
                wreck31Moving[s.wreck31Key]=new Wreck31Car(s.wreck31Key,s.body.position,s.body.rotation,s.type);
        }
        bool Wreck31NonCar=>Lake27Mounted||Bike29Riding||TriumphRiding;
        bool Wreck31Van(out Wreck31Car van){
            van=default;
            if(!factions28YardBuilt||factions28YardBroken||Valley.Failed("factions28"))return false;
            van=Wreck31Standing(factions28VanPose,Cars18.Van);
            return true;
        }
        readonly HashSet<long> blast128Keys=new HashSet<long>(512);
        void Wreck31Collect(Vector2 eye,float range){
            Wreck31Mobile(true);
            wreck31Targets.Clear();
            foreach(var c in wreck31Moving.Values)wreck31Targets.Add(c);
            int moving=wreck31Targets.Count;
            // A guest can leave a car far beyond the host's parking radius.
            if(coop16On)foreach(var s in street13Left)
                if((s.map-eye).sqrMagnitude<range*range)wreck31Targets.Add(Wreck31Standing(s.pose,s.type));
            if(Wreck31Van(out var van)&&(van.Map-eye).sqrMagnitude<range*range)wreck31Targets.Add(van);
            foreach(var s in parkedNear)if((s.map-eye).sqrMagnitude<range*range)wreck31Targets.Add(Wreck31Standing(s.pose,s.type));
            if(town.lots10!=null)foreach(var s in town.lots10Near)
                if(!s.gone&&(s.map-eye).sqrMagnitude<range*range)wreck31Targets.Add(Wreck31Standing(s.pose,s.type));
            town.Wreck31Map(wreck31Targets,eye,range);
            // The moving crash body wins over any copies of its parking spot.
            blast128Keys.Clear();
            int kept=moving;
            for(int i=moving;i<wreck31Targets.Count;i++){
                var car=wreck31Targets[i];
                if(!wreck31Moving.ContainsKey(car.key)&&blast128Keys.Add(car.key))wreck31Targets[kept++]=car;
            }
            wreck31Targets.RemoveRange(kept,wreck31Targets.Count-kept);
        }
        void Wreck31Hit(Wreck31Car c,Vector3 point,float amount,int responsible,bool shot=false){
            if(coop16Client||amount<=0||c.key==0||c.length<=0||c.width<=0)return;
            var p=Quaternion.Inverse(c.turn)*(point-c.at);
            var zone=Damage31.Locate(p.x*2/c.width,p.z*2/c.length,p.y,out int corner);
            Wreck31Apply(c,zone,corner,amount,responsible,shot);
        }
        void Wreck31Apply(Wreck31Car c,Damage31.Zone zone,int corner,float amount,int responsible,bool shot=false){
            if(coop16Client)return;
            var r=Wreck31Get(c);
            if(r.damage.Burning||r.damage.exploded)return;
            if(zone==Damage31.Zone.Roof){
                if(r.rolled)return;
                r.rolled=true;
                var box=Deform124Bounds(c);
                float side=(c.turn*Vector3.right).y>0?-1:1;
                var top=box.center+new Vector3(side*.25f,box.extents.y,.12f);
                Deform124Impact(c,Deform124Patch.Single(top,Vector3.down,10),0,-1);
            }
            int old=r.damage.Flats;
            r.damage.Impact(zone,corner,amount,shot);
            if(old!=r.damage.Flats)Wreck31Flat(r);
            if(responsible>=0)r.cause=responsible;
            if(r.damage.Burning)r.warned=false;
            Wreck31Send(r);
        }
        void Wreck31Flat(Wreck31Record r){
            // Parked tires have no engine audio. Ignore repeated damage packets.
            if(r.car.key>0&&(r.damage.Flats&~r.flatsHeard122)!=0)
                LifeFx82("fx.flat82",r.car.at+Vector3.up*.32f,.31f);
            r.flatsHeard122=r.damage.Flats;
            if(r.car.key==Wreck31Own(Coop16Me)&&walking)knife20OwnFlat=(byte)r.damage.Flats;
            else if(r.car.key>0)Coop29Flat(r.car.Map,(byte)r.damage.Flats);
        }
        void Wreck31Slash(Vector2 map,int mask){
            if(coop16Client)return;
            Wreck31Collect(map,5);
            foreach(var c in wreck31Targets){
                if((c.Map-map).sqrMagnitude>.04f)continue;
                for(int i=0;i<4;i++)if((mask&(1<<i))!=0&&(Wreck31At(c.key)?.wheel[i^1]??0)<1)
                    Wreck31Apply(c,Damage31.Zone.Wheel,i^1,.12f,-1,true);
                return;
            }
        }
        const byte Wreck31Post=2; // 0 static contact, 1 moving body, 2 breakaway
        void Wreck31Impact(Vector3 point,Vector3 normal,float dv,byte kind,Deform124Patch patch=default){
            if(dv<2.5f||!car||walking||Wreck31NonCar)return;
            dv=Mathf.Min(40,dv);
            var mine=Wreck31Here();
            if(chassis){mine.at=chassis.position;mine.turn=chassis.rotation;}
            if(patch.count==0)patch=Deform124Local(mine,point,normal,dv);
            if(coop16Client){Wreck31RequestImpact(point,dv,normal,kind,patch);return;}
            Wreck31Crash(mine,point,dv,Coop16Me,normal,kind,patch);
        }
        void Wreck31Crash(Wreck31Car mine,Vector3 point,float dv,int seat,Vector3 normal=default,int kind=0,Deform124Patch patch=default){
            if(dv<2.5f||coop16Client)return;
            if(patch.count==0)patch=Deform124Local(mine,point,normal,dv);
            float amount=Damage31.Energy(dv);
            Deform124Impact(mine,patch,amount,-1);
            if(kind==Wreck31Post)return;
            if(seat==Coop16Me&&kind==1&&deform124Other.key!=0){
                Deform124Impact(deform124Other,deform124Opposite,Damage31.Energy(deform124OtherDv),seat);
                return;
            }
            if(kind==0&&seat==Coop16Me&&crash8Other&&!crash8Other.attachedRigidbody)return;
            Wreck31Collect(Move10Map(point),7);
            float best=.8f;Wreck31Car other=default;
            foreach(var c in wreck31Targets){
                if(c.key==mine.key||Mathf.Abs(point.y-c.at.y)>2||Vector3.Dot(c.at-point,normal)>.8f)continue;
                float gap=Street13BoxGap(Move10Map(point),c.Map,c.Way,c.length,c.width);
                if(gap<best){best=gap;other=c;}
            }
            if(other.key==0)return;
            if(coop16On&&seat>0){
                // A reported point alone is no evidence of contact with a second car.
                if(Mathf.Abs(mine.at.y-other.at.y)>1.4f||mine.Way.sqrMagnitude<.9f||other.Way.sqrMagnitude<.9f)return;
                float gap=BoxGap(mine.Map,mine.Way,mine.length,mine.width,other.Map,other.Way,other.length,other.width,out var axis);
                float closing=Vector2.Dot(mine.Way,axis)*coop16Guests[seat].speed;
                amount=Damage31.ContactEnergy(gap,closing,dv);
                if(amount<=0)return;
                Deform124Scale(ref patch,Mathf.Min(closing,dv));
            }
            // The second car gets the opposite contact in its own frame.
            var back=Quaternion.Inverse(other.turn);
            var reflected=patch;
            for(int i=0;i<reflected.count;i++){
                var p=patch[i];
                var local=back*(mine.at+mine.turn*p.point-other.at);
                local.x=Mathf.Clamp(local.x,-other.width*.5f,other.width*.5f);
                local.z=Mathf.Clamp(local.z,-other.length*.5f,other.length*.5f);
                p.point=local;p.inward=back*(mine.turn*-p.inward);
                reflected[i]=p;
            }
            Deform124Impact(other,reflected,amount,seat);
        }
        void Wreck31Shoot(Guns27Hit hit,int row,int seat){
            if(coop16Client||hit.kind!=3)return;
            ref readonly var gun=ref Arms29.Rows[row];
            Wreck31Hit(hit.wreck31Car,hit.point,1.001f/(gun.magazine*gun.pellets),seat,true);
        }
    }
}
