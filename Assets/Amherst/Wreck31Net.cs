using UnityEngine;
using System.Collections.Generic;
using Amherst.Net16;
using Damage31=Amherst.Wreck31Damage;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Reliable changes, with a separate live blast opcode. Joining only ever sends state.
        const byte Wreck31State=0,Wreck31Blast=1,Wreck31Clear=2,
            Wreck31RepairAsk=4,Wreck31RollAsk=5,Wreck31WetAsk=6,Wreck31Bring=7,Wreck31Garage=8;
        readonly double[] wreck31After=new double[Net16Session.MaxPeers];
        readonly bool[] wreck31Brought=new bool[Net16Session.MaxPeers];
        readonly List<Wreck31Record> wreck31Private=new();
        void Wreck31Write(Net16Writer w,Damage31 d){
            w.F32(d.engine);w.F32(d.cooling);w.F32(d.fuel);w.F32(d.left);w.F32(d.right);w.F32(d.steeringOffset);
            for(int i=0;i<4;i++)w.F32(d.wheel[i]);
            w.F32(d.fire);w.F32(d.ash);w.F32(d.cycle);w.Bool(d.exploded);
        }
        readonly Damage31 deform124Incoming=new Damage31();
        static void Wreck31Read(Net16Reader r,Damage31 d){
            d.engine=r.F32(0,1);d.cooling=r.F32(0,1);d.fuel=r.F32(0,1);
            d.left=r.F32(0,1);d.right=r.F32(0,1);d.steeringOffset=r.F32(-2.5f,2.5f);
            for(int i=0;i<4;i++)d.wheel[i]=r.F32(0,1);
            d.fire=r.F32(0,Damage31.Fuse);d.ash=r.F32(0,16);d.cycle=r.F32(0,6);d.exploded=r.Bool();
        }
        // Mechanical packets must leave the lattice and any running job alone.
        static void Deform124Mechanics(Damage31 target,Damage31 d){
            target.engine=d.engine;target.cooling=d.cooling;target.fuel=d.fuel;
            target.left=d.left;target.right=d.right;target.steeringOffset=d.steeringOffset;
            for(int i=0;i<4;i++)target.wheel[i]=d.wheel[i];
            target.fire=d.fire;target.ash=d.ash;target.cycle=d.cycle;target.exploded=d.exploded;
        }
        void Deform124WriteGarage(Net16Writer w,Damage31 d){
            Wreck31Write(w,d);
            bool bent=d.deform124!=null&&d.deform124.Length==Deform124Bytes;
            w.Bool(bent);
            if(bent)w.Bytes(d.deform124,0,Deform124Bytes);
        }
        // Validate a whole message before installing any of its cars. The packet owns
        // the lattice until a new wreck takes its own copy.
        sealed class Dealer127Row{
            internal readonly Damage31 damage=new();
            internal int offset;
        }
        static Dealer127Row[] Dealer127Rows(){
            var rows=new Dealer127Row[Capacity124];
            for(int i=0;i<rows.Length;i++)rows[i]=new Dealer127Row();
            return rows;
        }
        readonly Dealer127Row[] dealer127Rows=Dealer127Rows();
        readonly Damage31 dealer127Empty=new();
        Dealer127Row Deform124ReadGarage(Net16Reader r,int index){
            var d=dealer127Rows[index];
            Wreck31Read(r,d.damage);
            d.offset=-1;
            if(r.Bool()){
                if(r.Left<Deform124Bytes)r.Ok=false;
                else{d.offset=r.At;r.At+=Deform124Bytes;}
            }
            return d;
        }
        static void Dealer127Copy(Damage31 target,Dealer127Row row,byte[] packet){
            Deform124Mechanics(target,row.damage);
            if(row.offset>=0)System.Buffer.BlockCopy(packet,row.offset,target.deform124,0,Deform124Bytes);
            else target.deform124=null;
        }
        void Dealer127Install(Wreck31Record record,Dealer127Row row,byte[] packet){
            if(row.offset>=0)record.damage.deform124??=new byte[Deform124Bytes];
            Dealer127Copy(record.damage,row,packet);
            if(row.offset>=0)Deform124Restore(record,record.damage.deform124);
        }
        void Wreck31Send(Wreck31Record record,bool blast=false,int to=-1){
            if(!coop16On||coop16Client)return;
            var c=record.car;
            var w=Coop16Begin16(C31Damage);
            w.Byte(blast?Wreck31Blast:Wreck31State);w.I32((int)c.key);w.I32((int)(c.key>>32));
            w.F32(c.at.x);w.F32(c.at.y);w.F32(c.at.z);w.F32(c.turn.eulerAngles.y);w.Byte(c.type+1);
            w.Byte(record.cause+1);Wreck31Write(w,record.damage);
            if(record.damage.Burning){
                // Use the same wrapping millisecond clock as the packet header.
                if(record.detonate==0)record.detonate=Coop16Now+record.damage.fire;
                w.U16((int)((long)(record.detonate*1000)&65535));
            }
            if(blast){
                // Welcome precedes the first pose. Safe gives that seat zero harm.
                for(int i=1;i<coop16Guests.Length;i++)if(coop16.Peers[i].Live){
                    int end=w.Length;
                    w.F32(!Coop29Safe(i)&&coop16Guests[i].track.Sample(Coop16Now,out var at,out _)?
                        Damage31.Harm((at-c.at).magnitude):0);
                    coop16.Send(i,w.Data,w.Length,true);w.Length=end;
                }
            }else if(to>=0)coop16.Send(to,w.Data,w.Length,true);
            else Coop16Send(w);
        }
        void Wreck31RemoveNet(long key,int repair128Seat=-1){
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31Clear);w.I32((int)key);w.I32((int)(key>>32));
            coop16.SendAll(w.Data,w.Length,true,repair128Seat);
            if(repair128Seat>0)Repair128Reply(repair128Seat,(int)key);
        }
        void Repair128Reply(int seat,int result){
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31RepairAsk);w.I32(result);
            coop16.Send(seat,w.Data,w.Length,true);
        }
        void Wreck128Clear(long key){
            for(int i=0;i<damageKeys78.Length;i++)
                if(key==DamageKey78(wreck31GuestSeat,i))cleared85|=1<<i;
            Wreck31Forget(key);
            if(key==Wreck31Active)Wreck31Mend();
        }
        void Wreck31ReleaseSeat(int seat){
            Wreck128Left(seat);
            wreck31Brought[seat]=false;garageSent124[seat]=false;
            for(int i=0;i<3;i++)Wreck31Forget(Dealer126LoanKey(seat,i));
            for(int i=0;i<damageKeys78.Length;i++)Wreck31Reuse(DamageKey78(seat,i));
        }
        readonly List<(long key,Wreck31Record record)>[] wreck128Replay=new List<(long,Wreck31Record)>[Net16Session.MaxPeers];
        partial void Wreck128Left(int seat)=>wreck128Replay[seat]?.Clear();
        void Wreck31Joined(int seat){
            wreck31After[seat]=0;
            // On reconnect an absent record can mean the host already repaired it.
            if(wreck31Brought[seat])for(int i=0;i<damageKeys78.Length;i++){
                long key=DamageKey78(seat,i);
                if(wreck31.ContainsKey(key))continue;
                var w=Coop16Begin16(C31Damage);
                w.Byte(Wreck31Clear);w.I32((int)key);w.I32((int)(key>>32));
                coop16.Send(seat,w.Data,w.Length,true);
            }
            var work=wreck128Replay[seat]??=new(wreck31Live.Count);
            work.Clear();
            for(int i=wreck31Live.Count-1;i>=0;i--){
                var item=wreck31Live[i];
                if(!item.stored||InGarage124(item.car.key,seat))work.Add((item.car.key,item));
            }
        }
        void Wreck128Replay(){
            for(int seat=1;seat<wreck128Replay.Length;seat++){
                var work=wreck128Replay[seat];
                if(work==null||work.Count==0)continue;
                var peer=coop16.Peers[seat];
                if(!peer.Live){work.Clear();continue;}
                // Keep the pair together and leave room for live traffic while acks lag.
                for(int n=0;n<8&&work.Count>0&&peer.Waiting<=62;n++){
                    var (key,item)=work[^1];work.RemoveAt(work.Count-1);
                    if(!wreck31.TryGetValue(key,out var current)||current!=item||
                        item.stored&&!InGarage124(key,seat))continue;
                    Wreck31Send(item,false,seat);
                    Deform124SendSnapshot(item,seat);
                }
            }
        }
        int wreck31GuestSeat;
        int cleared85;
        // Mechanics can arrive a packet before the shape. Keep a private copy until then.
        void Save133SeedDents(Wreck31Record record){
            for(int slot=0;slot<damageKeys78.Length;slot++){
                if(record.car.key!=DamageKey78(wreck31GuestSeat,slot))continue;
                if(GarageDamage85(slot)?.deform124 is byte[] bytes)
                    record.damage.deform124=(byte[])bytes.Clone();
                return;
            }
        }
        void Wreck31BeginGuest(){
            cleared85=0;wreck31GuestSeat=Coop16Me; // Net16 clears MyId before the disconnect callback.
            foreach(var r in wreck31Live){
                r.damage.deform124=Deform124Snapshot(r);
                Deform124Release(r);
            }
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31Bring);
            for(int i=0;i<4;i++)Deform124WriteGarage(w,Wreck31At(DamageKey78(0,i))??dealer127Empty);
            Coop16Send(w);
            Bring124();
            // Kept cars return at their latest positions with the state saved by the garage.
            foreach(var c in Upgrades20Cars)if(c.own<0)
                Wreck31Forget(c==upgrades20Taken?Wreck31Taken(0):Wreck31Park(new Vector2(c.x,c.y)));
            foreach(var r in wreck31Live)if(r.solid)r.solid.enabled=false;
            wreck31Private.AddRange(wreck31Live);wreck31.Clear();wreck31Live.Clear();
        }
        // LeaveCar allows one outstanding offer. Reuse its callback across rate-limited retries.
        System.Action<bool,int> wreck31Granted;
        int wreck31GarageId;
        string wreck31GarageSave;
        System.Action<bool,int> Wreck31GarageGrant(Coop29Request q){
            wreck31GarageId=q.value&65535;
            var c=Coop29LocalCar(wreck31GarageId,Cars124Appearance(q.index));
            if(c==null)return null;
            wreck31GarageSave=c.wreck;
            return wreck31Granted??=Wreck31SendGarage;
        }
        void Wreck31SendGarage(bool ok,int value){
            if(!ok||!coop16Client||value==wreck31GarageId)return;
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31Garage);w.U16(wreck31GarageId);
            Deform124WriteGarage(w,Damage31.Load(wreck31GarageSave));Coop16Send(w);
        }
        readonly Damage31 garage128Clean=new();
        partial void Garage128Confirm(int seat,in Coop29Item item){
            if(seat==Coop16Me)return;
            long key=item.number==0?Wreck31Taken(seat):Wreck31Park(Coop29At(item));
            // The replay may still be queued. Finish this car before acknowledging its save.
            if(wreck31.TryGetValue(key,out var r)){
                Wreck31Send(r,false,seat);
                Deform124SendSnapshot(r,seat);
            }
            Garage128Receipt(seat,item.garage,r?.damage??garage128Clean);
        }
        void Garage128Receipt(int seat,int garage,Damage31 damage){
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31Garage);w.U16(garage);
            Deform124WriteGarage(w,damage);
            coop16.Send(seat,w.Data,w.Length,true);
        }
        void Wreck31HearGarage(int seat,Net16Reader reader){
            int garage=reader.U16();
            var item=coop29Imports[seat];
            if(!reader.Ok||garage>>13!=seat||item.garage!=garage)return;
            var row=Deform124ReadGarage(reader,0);
            var d=row.damage;
            if(!reader.Ok||reader.Left!=0||!d.GarageSave)return;
            if(row.offset>=0)for(int i=0;i<Deform124Bytes-2;i+=2)
                if(Mathf.Abs(Deform124ReadMm(reader.Data,row.offset+i))>.921f)return;
            bool driving=item.number==0;
            int index=Coop29Index(item.number);
            if(driving?coop29Loans[seat].garage!=garage:index<0||coop29Things[index].garage!=garage)return;
            var at=Coop29At(item);
            long key=driving?Wreck31Taken(seat):Wreck31Park(at);
            coop29Imports[seat]=default;
            if(wreck31.ContainsKey(key)||d.Empty&&row.offset<0){
                Garage128Confirm(seat,item);return;
            }
            var r=Wreck31Get(new Wreck31Car(key,data.World(at,item.lift),data.Orientation(at,item.yaw),item.data&255));
            Dealer127Install(r,row,reader.Data);r.stored=driving;
            if(driving)Garage128Confirm(seat,item);
            else{
                Wreck31Send(r);Deform124SendSnapshot(r);
                Garage128Receipt(seat,garage,r.damage);
            }
        }
        void Wreck31EndGuest(int seat){
            Repair128Result(repair128Key,false);
            var records78=new Damage31[damageKeys78.Length];
            for(int i=0;i<records78.Length;i++)records78[i]=Wreck31At(DamageKey78(seat,i));
            foreach(var item in wreck31Live){
                item.damage.deform124=Deform124Snapshot(item);
                Deform124Release(item);
                if(item.solid)Destroy(item.solid.gameObject);
            }
            wreck31.Clear();wreck31Live.Clear();
            foreach(var r in wreck31Private){wreck31[r.car.key]=r;wreck31Live.Add(r);}
            wreck31Private.Clear();
            if(upgrades20Book!=null)foreach(var c in upgrades20Book.cars){
                if(c.own>=0)continue;
                if(c==upgrades20Taken&&street13Other){
                    Wreck31Forget(Wreck31Taken(0));
                    if(!string.IsNullOrEmpty(c.wreck))Wreck31Get(Wreck31Here()).damage=Damage31.Load(c.wreck);
                }else Wreck31RestoreKept(c);
            }
            for(int i=0;i<records78.Length;i++){
                long id=DamageKey78(0,i);
                // A missing snapshot may still be in flight when the guest leaves.
                var d=records78[i];
                if(d==null&&(cleared85&(1<<i))==0)continue;
                Wreck31Forget(id);
                if(d!=null)Wreck31Get(new Wreck31Car(id,default,Quaternion.identity)).damage=d;
            }
        }
        void Wreck31RequestEnvironment(bool roll){
            var w=Coop16Begin16(C31Damage);w.Byte(roll?Wreck31RollAsk:Wreck31WetAsk);
            w.I32((int)Wreck31Active);
            Coop16Send(w);
        }
        bool Wreck31RequestRepair(){
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31RepairAsk);
            w.I32((int)Wreck31Active);
            return w.Ok&&coop16.Send(0,w.Data,w.Length,true);
        }
        bool Repair128Accept(int from,int key){
            if(!Deform124Authority(from,out long id)||key!=id)return false;
            var g=coop16Guests[from];
            if(id!=Wreck31Own(from)&&id!=Wreck31Taken(from))return false;
            if((g.flags&F16Walking)!=0&&(id!=Wreck31Own(from)||(g.flags&F16Parked)==0))return false;
            if(id==Wreck31Taken(from)&&coop29Imports[from].garage!=0&&coop29Imports[from].number==0)return false;
            var d=Wreck31At(id);
            if(d!=null&&!d.Repairable)return false;
            if(id==Wreck31Own(from))wreck31Brought[from]=true;
            if(d==null)Wreck31RemoveNet(id,from);
            else Wreck31Forget(id,from);
            return true;
        }
        void Wreck31Hear(int from,Net16Reader reader){
            if(coop16.ReliableId<0){reader.Ok=false;return;}
            int op=reader.Byte();
            if(coop16Client){
                if(from!=0)return;
                if(op==Wreck31Garage){
                    int garage=reader.U16();
                    var kept=Garage128Car(garage);
                    if(kept==null||!kept.garage128Pending)return;
                    var row=Deform124ReadGarage(reader,0);
                    if(!reader.Ok||reader.Left!=0)return;
                    // The row is shared, so the save gets a copy of its own.
                    var saved=new Damage31{deform124=row.offset>=0?new byte[Deform124Bytes]:null};
                    Dealer127Copy(saved,row,reader.Data);
                    kept.wreck=saved.Empty&&saved.deform124==null?null:saved.Save();
                    kept.garage128Pending=false;
                    return;
                }
                if(op==Wreck31RepairAsk){
                    int result=reader.I32();
                    if(!reader.Ok||reader.Left!=0||result==0||result==int.MinValue)return;
                    // Negative mobile keys confirm and clear in the same reliable message.
                    if(result<0)Wreck128Clear(result);
                    Repair128Result(-System.Math.Abs(result),result<0);
                    return;
                }
                if(op>Wreck31Clear)return;
                long key=(uint)reader.I32()|((long)reader.I32()<<32);
                if(!reader.Ok||key==0)return;
                if(op==Wreck31Clear){
                    if(reader.Left!=0)return;
                    Wreck128Clear(key);
                    return;
                }
                var at=new Vector3(reader.F32(),reader.F32(),reader.F32());
                float angle=reader.F32();int type=reader.Byte()-1,cause=reader.Byte()-1;
                var d=deform124Incoming;Wreck31Read(reader,d);
                float harm=op==Wreck31Blast?reader.F32(0,120):0;
                int deadline=d.Burning?reader.U16():0;
                if(!reader.Ok||reader.Left!=0||type>=Valley.CarWidth.Length||op==Wreck31Blast&&!d.exploded)return;
                bool was=Wreck31At(key)?.exploded==true;
                var rec=Wreck31Get(new Wreck31Car(key,at,Quaternion.Euler(0,angle,0),type));
                if(d.Burning){
                    // The packet timestamp moves forward on a retry, the deadline stays fixed.
                    var host=coop16.Peers[0];
                    float left=Mathf.Clamp(unchecked((short)(deadline-host.echo))*.001f-host.Ping*.0005f,0,d.fire);
                    double due=Coop16Now+left;
                    if(!rec.damage.Burning){rec.warned=false;rec.burstShown=false;rec.detonate=due;}
                    else rec.detonate=System.Math.Min(rec.detonate,due);
                    d.fire=Mathf.Max(.001f,(float)(rec.detonate-Coop16Now));
                }else rec.detonate=0;
                Deform124Mechanics(rec.damage,d);rec.cause=cause;
                if(d.Flats!=0&&!d.exploded)Wreck31Flat(rec);
                if(!was&&op==Wreck31Blast)Wreck128Blast(rec,harm);
                return;
            }
            if(from<=0||from>=coop16Guests.Length||!reader.Ok||!coop16.Peers[from].Live)return;
            var g=coop16Guests[from];
            if(op==Wreck31Garage){Wreck31HearGarage(from,reader);return;}
            if(op==Wreck31Bring&&!wreck31Brought[from]){
                for(int i=0;i<4;i++)Deform124ReadGarage(reader,i);
                if(!reader.Ok||reader.Left!=0)return;
                wreck31Brought[from]=true;
                for(int i=0;i<4;i++){
                    var row=dealer127Rows[i];
                    var saved=row.damage;
                    saved.Cool();
                    long key=DamageKey78(from,i);
                    if(saved.Empty&&row.offset<0||wreck31.ContainsKey(key))continue;
                    // Storage has no world pose. The driver gets all saves, others see only deployed cars.
                    var own=Wreck31Get(new Wreck31Car(key,default,Quaternion.identity));
                    Dealer127Install(own,row,reader.Data);own.stored=true;
                    Wreck31Send(own,false,from);Deform124SendSnapshot(own,from);
                }
                return;
            }
            if(op!=Wreck31RepairAsk&&op!=Wreck31RollAsk&&op!=Wreck31WetAsk)return;
            int requested=reader.I32();
            if(!reader.Ok||reader.Left!=0||requested>=0||requested==int.MinValue)return;
            if(op==Wreck31RepairAsk){
                // A clear can also mean a transfer. Only this receipt settles the bill.
                if(!Repair128Accept(from,requested))Repair128Reply(from,-requested);
                return;
            }
            if(Deform124Authority(from,out long id)&&requested==id&&Deform124Driver(from,id,out var c)){
                if(op==Wreck31RollAsk&&(c.turn*Vector3.up).y>.35f)return;
                if(op==Wreck31WetAsk){
                    // The car can stop or rebound before its next pose reaches us.
                    var way=WorldData.Direction(g.heading);
                    if(!town.Swim21Surface(g.map+way*1.92f,out _)&&!town.Swim21Surface(g.map-way*1.83f,out _))return;
                }
                wreck31After[from]=Coop16Now+.8;
                if(op==Wreck31WetAsk)Wreck31Apply(c,Damage31.Zone.Water,0,Wet126Damage,-1);
                else Wreck31Apply(c,Damage31.Zone.Roof,0,.2f,-1);
            }
        }
        void Wreck128Blast(Wreck31Record rec,float harm){
            if(coop16FolkHeard&&coop29Keeper==Coop16Me){
                int victim=Wreck128Crowd(rec.car);
                // The authority already counted the blast. Raise only the minimum.
                if(victim>=0&&Coop29InGroup(rec.cause))Coop29SendCrime(rec.cause,0,2,victim,true);
            }
            Wreck31Shock(rec.car.at+Vector3.up*.65f,harm,rec.burstShown);
        }
        bool Deform124Authority(int from,out long id){
            id=0;
            var g=coop16Guests[from];
            if(!g.heard||!g.here||!Coop16MayPassOn(from,Coop29Channel.News))return false;
            if((g.flags&(F16Riding|F16Triumph))!=0||Coop29Phone(g)||g.pose.pose==Lake27BoatPose||g.pose.pose==Bus30PassengerPose)return false;
            id=Wreck31Peer(from);
            if(id==Wreck31Taken(from)&&coop29HeldCar[from]!=Coop29Paint(g.type,g.paint,g.pose.pose==Bus30DriverPose)+1)return false;
            if(g.loan>=0&&(missions13==null||g.loan>=missions13.CastCount||Coop16LoanHolder(g.loan)!=from||
                !missions13Actors[g.loan].here||missions13Actors[g.loan].kind!=Activities.Stuff.Vehicle||
                missions13Actors[g.loan].shape!=g.type))return false;
            return true;
        }
        bool Deform124Driver(int from,long id,out Wreck31Car c){
            c=default;
            var g=coop16Guests[from];
            if((g.flags&F16Walking)!=0||Coop16Now<wreck31After[from]||Coop16Now-g.last>1)return false;
            if(!g.track.Sample(Coop16Now,out var shown,out float yaw))return false;
            c=new Wreck31Car(id,shown,Quaternion.Euler(g.pitch,yaw*Mathf.Rad2Deg,g.roll),id==Wreck31Own(from)?g.shape78:g.type);
            return true;
        }
    }
}
