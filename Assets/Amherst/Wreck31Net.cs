using UnityEngine;
using Amherst.Net16;
using Damage31=Amherst.Wreck31Damage;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Reliable changes, with a separate live blast opcode. Joining only ever sends state.
        const byte Wreck31State=0,Wreck31Blast=1,Wreck31Clear=2,Wreck31CrashAsk=3,
            Wreck31RepairAsk=4,Wreck31RollAsk=5,Wreck31WetAsk=6,Wreck31Bring=7;
        readonly double[] wreck31After=new double[Net16Session.MaxPeers];
        readonly bool[] wreck31Brought=new bool[Net16Session.MaxPeers];
        readonly System.Collections.Generic.List<Wreck31Record> wreck31Private=new System.Collections.Generic.List<Wreck31Record>();
        void Wreck31Write(Net16Writer w,Damage31 d){
            w.F32(d.engine);w.F32(d.cooling);w.F32(d.fuel);w.F32(d.left);w.F32(d.right);w.F32(d.steeringOffset);
            for(int i=0;i<4;i++)w.F32(d.wheel[i]);
            w.F32(d.fire);w.F32(d.ash);w.F32(d.cycle);w.Bool(d.exploded);
        }
        static Damage31 Wreck31Read(Net16Reader r){
            var d=new Damage31{engine=r.F32(0,1),cooling=r.F32(0,1),fuel=r.F32(0,1),left=r.F32(0,1),right=r.F32(0,1),steeringOffset=r.F32(-2.5f,2.5f)};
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
            if(blast){
                for(int i=1;i<coop16Guests.Length;i++)if(Coop29Present(i)){
                    int end=w.Length;w.F32(Coop29Safe(i)?0:Damage31.Harm((coop16Guests[i].map-c.Map).magnitude));
                    coop16.Send(i,w.Data,w.Length,true);w.Length=end;
                }
            }else if(to>=0)coop16.Send(to,w.Data,w.Length,true);
            else Coop16Send(w);
        }
        void Wreck31RemoveNet(long key){
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31Clear);w.I32((int)key);w.I32((int)(key>>32));Coop16Send(w);
        }
        void Wreck31Joined(int seat){
            wreck31Brought[seat]=false;wreck31After[seat]=0;
            foreach(var item in wreck31Live)Wreck31Send(item,false,seat);
        }
        void Wreck31BeginGuest(){
            var own=Wreck31At(Wreck31Own(0));
            foreach(var r in wreck31Live)if(r.solid)r.solid.enabled=false;
            wreck31Private.AddRange(wreck31Live);wreck31.Clear();wreck31Live.Clear();
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31Bring);Wreck31Write(w,own??new Damage31());Coop16Send(w);
        }
        void Wreck31EndGuest(int seat){
            var own=Wreck31At(Wreck31Own(seat));
            foreach(var item in wreck31Live)if(item.solid)Destroy(item.solid.gameObject);
            wreck31.Clear();wreck31Live.Clear();
            foreach(var r in wreck31Private){wreck31[r.car.key]=r;wreck31Live.Add(r);}
            wreck31Private.Clear();
            Wreck31Forget(Wreck31Own(0));
            if(own!=null)Wreck31Get(new Wreck31Car(Wreck31Own(0),default,Quaternion.identity)).damage=own;
        }
        void Wreck31RequestImpact(Vector3 p,float dv){
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31CrashAsk);w.F32(p.x);w.F32(p.y);w.F32(p.z);w.F32(Mathf.Min(40,dv));Coop16Send(w);
        }
        void Wreck31RequestEnvironment(bool roll){
            var w=Coop16Begin16(C31Damage);w.Byte(roll?Wreck31RollAsk:Wreck31WetAsk);Coop16Send(w);
        }
        void Wreck31RequestRepair(){
            var w=Coop16Begin16(C31Damage);w.Byte(Wreck31RepairAsk);Coop16Send(w);
        }
        void Wreck31Hear(int from,Net16Reader reader){
            int op=reader.Byte();
            if(coop16Client){
                if(from!=0||op>Wreck31Clear)return;
                long key=(uint)reader.I32()|((long)reader.I32()<<32);
                if(!reader.Ok||key==0)return;
                if(op==Wreck31Clear){Wreck31Forget(key);return;}
                var at=new Vector3(reader.F32(),reader.F32(),reader.F32());
                float angle=reader.F32();int type=reader.Byte()-1,cause=reader.Byte()-1;
                var d=Wreck31Read(reader);float harm=op==Wreck31Blast?reader.F32(0,120):0;
                if(!reader.Ok||type>=Valley.CarWidth.Length)return;
                bool was=Wreck31At(key)?.exploded==true;
                var rec=Wreck31Get(new Wreck31Car(key,at,Quaternion.Euler(0,angle,0),type));
                if(d.Burning&&!rec.damage.Burning)rec.warned=false;
                rec.damage=d;rec.cause=cause;
                if(d.Flats!=0&&!d.exploded)Wreck31Flat(rec);
                if(!was&&op==Wreck31Blast)Wreck31Shock(at+Vector3.up*.65f,harm);
                return;
            }
            if(from<=0||from>=coop16Guests.Length||!reader.Ok)return;
            var g=coop16Guests[from];
            if(op==Wreck31Bring&&!wreck31Brought[from]){
                var saved=Wreck31Read(reader);
                if(!reader.Ok)return;
                // A guest brings mechanical damage only. It cannot bring a running fuse or a blast.
                if(saved.fire>0)saved.engine=Mathf.Max(.8f,saved.engine);
                saved.fire=saved.ash=0;
                wreck31Brought[from]=true;
                if(saved.Stage==Damage31.Step.Sound&&saved.engine==0&&saved.left==0&&saved.right==0&&saved.fuel==0&&saved.steeringOffset==0&&saved.wheel[0]+saved.wheel[1]+saved.wheel[2]+saved.wheel[3]==0)return;
                var own=Wreck31Get(new Wreck31Car(Wreck31Own(from),data.World(g.map,0),Quaternion.identity));
                own.damage=saved;Wreck31Send(own);return;
            }
            if(!g.heard||!g.here||Coop16Now<wreck31After[from]||!Coop16MayPassOn(from,Coop29Channel.News))return;
            long id=Wreck31Peer(from);
            if(op==Wreck31RepairAsk){
                var d=Wreck31At(id);if(d!=null&&!d.Burning&&!d.exploded)Wreck31Forget(id);
                return;
            }
            if((g.flags&(F16Walking|F16Riding|F16Triumph))!=0||g.pose.pose==Lake27BoatPose)return;
            if(!g.track.Sample(Coop16Now,out var shown,out float yaw))return;
            var c=new Wreck31Car(id,shown,Quaternion.Euler(g.pitch,yaw*Mathf.Rad2Deg,g.roll),id==Wreck31Own(from)?-1:g.type);
            if(op==Wreck31CrashAsk){
                var p=new Vector3(reader.F32(),reader.F32(),reader.F32());
                float dv=reader.F32(0,40);
                if(!reader.Ok||(p-shown).sqrMagnitude>49||dv<=5)return;
                wreck31After[from]=Coop16Now+.12;
                Wreck31Crash(c,p,Damage31.Energy(Mathf.Min(dv,Mathf.Abs(g.speed)+18)),from);
            }else if(op==Wreck31RollAsk||op==Wreck31WetAsk){
                if(op==Wreck31RollAsk&&(c.turn*Vector3.up).y>.35f)return;
                if(op==Wreck31WetAsk&&!town.Swim21Surface(g.map+WorldData.Direction(g.heading)*2,out _))return;
                wreck31After[from]=Coop16Now+.8;
                Wreck31Apply(c,op==Wreck31WetAsk?Damage31.Zone.Water:Damage31.Zone.Roof,0,.2f,-1);
            }
        }
    }
}
