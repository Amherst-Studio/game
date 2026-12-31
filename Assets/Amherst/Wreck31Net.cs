using UnityEngine;
using Amherst.Net16;
using Damage31=Amherst.Wreck31Damage;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Reliable changes, with a separate live blast opcode. Joining only ever sends state.
        const byte Wreck31State=0,Wreck31Blast=1,Wreck31Clear=2,Wreck31CrashAsk=3,
            Wreck31RepairAsk=4,Wreck31RollAsk=5,Wreck31WetAsk=6,Wreck31Bring=7,Wreck31Garage=8;
        readonly double[] wreck31After=new double[Net16Session.MaxPeers];
        readonly bool[] wreck31Brought=new bool[Net16Session.MaxPeers];
        readonly System.Collections.Generic.List<Wreck31Record> wreck31Private=new System.Collections.Generic.List<Wreck31Record>();
        void Wreck31Write(Net16Writer w,Damage31 d){
            w.F32(d.engine);w.F32(d.cooling);w.F32(d.fuel);w.F32(d.left);w.F32(d.right);w.F32(d.steeringOffset);
            for(int i=0;i<4;i++)w.F32(d.wheel[i]);
            w.F32(d.fire);w.F32(d.ash);w.F32(d.cycle);w.Bool(d.exploded);
        }
        static Damage31 Wreck31Read(Net16Reader r,Damage31 d=null){
            d??=new Damage31();
            d.engine=r.F32(0,1);d.cooling=r.F32(0,1);d.fuel=r.F32(0,1);d.left=r.F32(0,1);d.right=r.F32(0,1);d.steeringOffset=r.F32(-2.5f,2.5f);
            for(int i=0;i<4;i++)d.wheel[i]=r.F32(0,1);
            d.fire=r.F32(0,Damage31.Fuse);d.ash=r.F32(0,16);d.cycle=r.F32(0,6);d.exploded=r.Bool();return d;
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
                    int end=w.Length;w.F32(Coop29Safe(i)?0:Damage31.Harm((coop16Guests[i].map-c.Map).magnitude));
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
                if(!item.stored||InGarage124(item.car.key,seat))
                    Wreck31Send(item,false,seat);
        }
        int wreck31GuestSeat;
        int cleared85;
        void Wreck31BeginGuest(){
            cleared85=0;wreck31GuestSeat=Coop16Me; // Net16 clears MyId before the disconnect callback.
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31Bring);
            for(int i=0;i<4;i++)Wreck31Write(w,Wreck31At(DamageKey78(0,i))??new Damage31());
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
            Wreck31Write(w,Damage31.Load(wreck31GarageSave));Coop16Send(w);
        }
        void Wreck31HearGarage(int seat,Net16Reader reader){
            int garage=reader.U16();
            var d=Wreck31Read(reader);
            var item=coop29Imports[seat];
            if(!reader.Ok||reader.Left!=0||garage>>13!=seat||item.garage!=garage)return;
            coop29Imports[seat]=default;
            if(!d.GarageSave||d.Empty)return;
            bool driving=item.number==0;
            int index=Coop29Index(item.number);
            if(driving?coop29Loans[seat].garage!=garage:index<0||coop29Things[index].garage!=garage)return;
            var at=Coop29At(item);
            long key=driving?Wreck31Taken(seat):Wreck31Park(at);
            if(wreck31.ContainsKey(key))return;
            var r=Wreck31Get(new Wreck31Car(key,data.World(at,item.lift),data.Orientation(at,item.yaw),item.data&255));
            r.damage=d;r.stored=driving;
            if(!driving)Wreck31Send(r);
        }
        void Wreck31EndGuest(int seat){
            Repair128Result(repair128Key,false);
            var records78=new Damage31[damageKeys78.Length];
            for(int i=0;i<records78.Length;i++)records78[i]=Wreck31At(DamageKey78(seat,i));
            foreach(var item in wreck31Live)if(item.solid)Destroy(item.solid.gameObject);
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
        void Wreck31RequestImpact(Vector3 p,float dv,Vector3 normal,byte kind){
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31CrashAsk);
            w.F32(p.x);w.F32(p.y);w.F32(p.z);w.F32(Mathf.Min(40,dv));
            var n=car.InverseTransformDirection(normal).normalized;
            w.Byte(Mathf.RoundToInt(n.x*127)&255);w.Byte(Mathf.RoundToInt(n.z*127)&255);w.Byte(kind);
            Coop16Send(w);
        }
        void Wreck31RequestEnvironment(bool roll){
            var w=Coop16Begin16(C31Damage);w.Byte(roll?Wreck31RollAsk:Wreck31WetAsk);
            if(loaned78)w.I32((int)Wreck31Active);
            Coop16Send(w);
        }
        bool Wreck31RequestRepair(){
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31RepairAsk);
            w.I32((int)Wreck31Active);
            return w.Ok&&coop16.Send(0,w.Data,w.Length,true);
        }
        bool Wreck31Authority(int from,out long id){
            id=0;
            var g=coop16Guests[from];
            if(!g.heard||!g.here||!Coop16MayPassOn(from,Coop29Channel.News))return false;
            if((g.flags&(F16Riding|F16Triumph))!=0||Coop29Phone(g)||g.pose.pose==Lake27BoatPose)return false;
            id=Wreck31Peer(from);
            if(id==Wreck31Taken(from)&&coop29HeldCar[from]!=Coop29Paint(g.type,g.paint,g.pose.pose==Bus30DriverPose)+1)return false;
            if(g.loan>=0&&(missions13==null||g.loan>=missions13.CastCount||Coop16LoanHolder(g.loan)!=from||
                !missions13Actors[g.loan].here||missions13Actors[g.loan].kind!=Activities.Stuff.Vehicle||
                missions13Actors[g.loan].shape!=g.type))return false;
            return true;
        }
        bool Repair128Accept(int from,int key){
            if(!Wreck31Authority(from,out long id))return false;
            var g=coop16Guests[from];
            if(key!=id)return false;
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
            int op=reader.Byte();
            if(coop16Client){
                if(from!=0)return;
                if(op==Wreck31RepairAsk){
                    int result=reader.I32();
                    if(!reader.Ok||reader.Left!=0||result==int.MinValue||!Repair128Pending||-System.Math.Abs(result)!=repair128Key)return;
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
                var d=Wreck31Read(reader);float harm=op==Wreck31Blast?reader.F32(0,120):0;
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
                rec.damage=d;rec.cause=cause;
                if(d.Flats!=0&&!d.exploded)Wreck31Flat(rec);
                if(!was&&op==Wreck31Blast)Wreck31Shock(at+Vector3.up*.65f,harm,rec.burstShown);
                return;
            }
            if(from<=0||from>=coop16Guests.Length||!reader.Ok||!coop16.Peers[from].Live)return;
            var g=coop16Guests[from];
            if(op==Wreck31Garage){Wreck31HearGarage(from,reader);return;}
            if(op==Wreck31Bring&&!wreck31Brought[from]){
                var records78=new Damage31[4];
                for(int i=0;i<records78.Length;i++)records78[i]=Wreck31Read(reader);
                if(!reader.Ok||reader.Left!=0)return;
                wreck31Brought[from]=true;
                for(int i=0;i<records78.Length;i++){
                    var saved=records78[i];
                    saved.Cool();
                    long key=DamageKey78(from,i);
                    if(saved.Empty||wreck31.ContainsKey(key))continue;
                    // Storage has no world pose. The driver gets all saves, others see only deployed cars.
                    var own=Wreck31Get(new Wreck31Car(key,default,Quaternion.identity));
                    own.damage=saved;own.stored=true;Wreck31Send(own,false,from);
                }
                return;
            }
            if(op==Wreck31RepairAsk){
                int requested=reader.I32();
                if(!reader.Ok||reader.Left!=0||requested>=0||requested==int.MinValue)return;
                if(!Repair128Accept(from,requested))Repair128Reply(from,-requested);
                return;
            }
            if(!Wreck31Authority(from,out long id))return;
            if(g.dealer126Loan!=0&&op!=Wreck31CrashAsk&&(reader.I32()!=id||!reader.Ok))return;
            if((g.flags&F16Walking)!=0||Coop16Now<wreck31After[from]||Coop16Now-g.last>1)return;
            if(!g.track.Sample(Coop16Now,out var shown,out float yaw))return;
            var c=new Wreck31Car(id,shown,Quaternion.Euler(g.pitch,yaw*Mathf.Rad2Deg,g.roll),id==Wreck31Own(from)?-1:g.type);
            if(op==Wreck31CrashAsk){
                var p=new Vector3(reader.F32(),reader.F32(),reader.F32());
                float dv=reader.F32(0,40);
                int nx=(sbyte)reader.Byte(),nz=(sbyte)reader.Byte(),kind=reader.Byte();
                if(!reader.Ok||reader.Left!=0||(p-shown).sqrMagnitude>49||dv<2.5f||nx< -127||nz< -127||kind>Wreck31Post)return;
                var local=Quaternion.Inverse(c.turn)*(p-shown);
                if(Mathf.Abs(local.x)>c.width*.5f+.8f||Mathf.Abs(local.z)>c.length*.5f+.8f||Mathf.Abs(local.y)>2.5f)return;
                if(dv>=5)wreck31After[from]=Coop16Now+.12;
                Wreck31Crash(c,p,Mathf.Min(dv,Mathf.Abs(g.speed)+18),from,c.turn*new Vector3(nx,0,nz)/127f,kind);
            }else if(op==Wreck31RollAsk||op==Wreck31WetAsk){
                if(reader.Left!=0)return;
                if(op==Wreck31RollAsk&&(c.turn*Vector3.up).y>.35f)return;
                if(op==Wreck31WetAsk&&!town.Swim21Surface(g.map+WorldData.Direction(g.heading)*2,out _))return;
                wreck31After[from]=Coop16Now+.8;
                Wreck31Apply(c,op==Wreck31WetAsk?Damage31.Zone.Water:Damage31.Zone.Roof,0,.2f,-1);
            }
        }
    }
}
