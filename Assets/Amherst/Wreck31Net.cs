using UnityEngine;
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
        readonly System.Collections.Generic.List<Wreck31Record> wreck31Private=new System.Collections.Generic.List<Wreck31Record>();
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
        void Wreck31RemoveNet(long key){
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31Clear);w.I32((int)key);w.I32((int)(key>>32));Coop16Send(w);
        }
        void Wreck31ReleaseSeat(int seat){
            wreck31Brought[seat]=false;garageSent124[seat]=false;
            for(int i=0;i<3;i++)Wreck31Forget(Dealer126LoanKey(seat,i));
            for(int i=0;i<damageKeys78.Length;i++)Wreck31Reuse(DamageKey78(seat,i));
        }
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
            foreach(var item in wreck31Live)
                if(!item.stored||InGarage124(item.car.key,seat)){
                    Wreck31Send(item,false,seat);
                    Deform124SendSnapshot(item,seat);
                }
        }
        int wreck31GuestSeat;
        int cleared85;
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
            if(!ok||!coop16Client)return;
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31Garage);w.U16(wreck31GarageId);
            Deform124WriteGarage(w,Damage31.Load(wreck31GarageSave));Coop16Send(w);
        }
        void Wreck31HearGarage(int seat,Net16Reader reader){
            int garage=reader.U16();
            var item=coop29Imports[seat];
            if(!reader.Ok||garage>>13!=seat||item.garage!=garage)return;
            var row=Deform124ReadGarage(reader,0);
            var d=row.damage;
            if(!reader.Ok||reader.Left!=0)return;
            coop29Imports[seat]=default;
            if(!d.GarageSave||d.Empty&&row.offset<0)return;
            bool driving=item.number==0;
            int index=Coop29Index(item.number);
            if(driving?coop29Loans[seat].garage!=garage:index<0||coop29Things[index].garage!=garage)return;
            var at=Coop29At(item);
            long key=driving?Wreck31Taken(seat):Wreck31Park(at);
            if(wreck31.ContainsKey(key))return;
            var r=Wreck31Get(new Wreck31Car(key,data.World(at,item.lift),data.Orientation(at,item.yaw),item.data&255));
            Dealer127Install(r,row,reader.Data);r.stored=driving;
            if(!driving){Wreck31Send(r);Deform124SendSnapshot(r);}
        }
        void Wreck31EndGuest(int seat){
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
            if(loaned78)w.I32((int)Wreck31Active);
            Coop16Send(w);
        }
        void Wreck31RequestRepair(){
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31RepairAsk);
            if(loaned78)w.I32((int)Wreck31Active);
            Coop16Send(w);
        }
        void Wreck31Hear(int from,Net16Reader reader){
            int op=reader.Byte();
            if(coop16Client){
                if(from!=0||op>Wreck31Clear)return;
                long key=(uint)reader.I32()|((long)reader.I32()<<32);
                if(!reader.Ok||key==0)return;
                if(op==Wreck31Clear){
                    if(reader.Left!=0)return;
                    for(int i=0;i<damageKeys78.Length;i++)
                        if(key==DamageKey78(wreck31GuestSeat,i))cleared85|=1<<i;
                    Wreck31Forget(key);
                    if(key==Wreck31Active)Wreck31Mend();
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
                if(!was&&op==Wreck31Blast)Wreck31Shock(at+Vector3.up*.65f,harm,rec.burstShown);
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
            if(!Deform124Authority(from,out long id))return;
            // A delayed report from the dealer must not follow the driver home.
            if(g.dealer126Loan!=0&&(reader.I32()!=id||!reader.Ok))return;
            if(op==Wreck31RepairAsk){
                // The garage also opens on foot for the driver's own parked car.
                if(reader.Left!=0||id!=Wreck31Own(from)&&id!=Wreck31Taken(from))return;
                if((g.flags&F16Walking)!=0&&(id!=Wreck31Own(from)||(g.flags&F16Parked)==0))return;
                if(id==Wreck31Own(from))wreck31Brought[from]=true;
                if(id==Wreck31Taken(from)&&coop29Imports[from].number==0)coop29Imports[from]=default;
                var d=Wreck31At(id);
                if(d==null)Wreck31RemoveNet(id); // dents alone still need confirmation
                else if(d.Repairable)Wreck31Forget(id);
                return;
            }
            if(op==Wreck31RollAsk||op==Wreck31WetAsk){
                if(!Deform124Driver(from,id,out var c))return;
                if(reader.Left!=0)return;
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
