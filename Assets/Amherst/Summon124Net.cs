using Amherst.Net16;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Each owner runs the existing ride driver. The host forwards its pose, including on a dedicated server.
        const byte C16Summon124=49;
        enum Summon124Phase:byte { Driving,Exiting,Delivered,Canceled }
        struct Summon124Packet {
            internal int seat,stamp,model,paint;
            internal byte summon128Generation;
            internal Summon124Phase phase;
            internal Vector3 at;
            internal float yaw,speed,exit;
            internal bool repair,summon133Final;
            internal bool Done=>phase==Summon124Phase.Delivered||phase==Summon124Phase.Canceled;
            internal void Write(Net16Writer w){
                // The seat and phase have five and three spare bits for the roster generation.
                w.Byte(seat|((summon128Generation&31)<<3));w.I32(stamp);w.Byte(model+1);w.Byte(paint);
                w.Byte((int)phase|((summon128Generation>>5)<<2)|(summon133Final?32:0));
                w.Fixed32(at.x,100);w.Fixed32(at.y,100);w.Fixed32(at.z,100);
                w.Fixed16(yaw,10000);w.Fixed16(speed,100);w.U16(Mathf.RoundToInt(exit*1000));w.Bool(repair);
            }
            internal bool Read(Net16Reader r){
                int slot=r.Byte();stamp=r.I32();model=r.Byte()-1;paint=r.Byte();int state=r.Byte();
                seat=slot&7;phase=(Summon124Phase)(state&3);
                summon133Final=(state&32)!=0;
                summon128Generation=(byte)((slot>>3)|(((state&31)>>2)<<5));
                at=new Vector3(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));
                yaw=r.Fixed16(10000);speed=r.Fixed16(100);exit=r.U16()*.001f;int fix=r.Byte();repair=fix==1;
                return r.Ok&&r.Left==0&&state<64&&(!summon133Final||Done&&repair)&&fix<=1&&seat<Net16Session.MaxPeers&&stamp>=0&&
                    (model<=2||Dealer126Model(model))&&paint<PaintCount78&&((model!=0&&model!=1)||paint<finishes.Length)&&
                    phase<=Summon124Phase.Canceled&&Mathf.Abs(speed)<80&&exit<Summon124Exit+1;
            }
        }
        sealed class Summon124Peer {
            internal Summon124Packet packet;
            internal readonly Coop16Track track=new Coop16Track();
            internal readonly Coop16Guest view=new Coop16Guest();
            internal int stamp=-1;
            internal double heard;
            internal double summon133Due;
            internal Vector3 at;
            internal float yaw,travel;
            internal bool active;
        }
        readonly Summon124Peer[] summon124Peers=new Summon124Peer[Net16Session.MaxPeers];
        double summon124Next;
        int summon124Stamp=-1;
        Summon124Packet summon133Request;
        double summon133Deadline;
        bool Summon133Confirm(bool arrived){
            var m=summon133Request;
            m.summon133Final=true;
            m.phase=arrived?Summon124Phase.Delivered:Summon124Phase.Canceled;
            var w=Coop16Begin16(C16Summon124);m.Write(w);
            return w.Ok&&coop16.Send(0,w.Data,w.Length,true);
        }
        Summon124Peer Summon124PeerAt(int seat){
            var p=summon124Peers[seat]??=new Summon124Peer();
            p.view.coop29Id=seat;
            return p;
        }
        void Summon124Send(Summon124Phase phase,bool reliable){
            if(!coop16On)return;
            var c=rideCar14;
            int stamp=Coop16Stamp;
            if(summon124Stamp>=0&&!Coop16Newer(stamp,summon124Stamp))stamp=(summon124Stamp+1)&int.MaxValue;
            summon124Stamp=stamp;summon124Next=Coop16Now+.1;
            var packet=new Summon124Packet{seat=Coop16Me,stamp=stamp,model=summon124Model,paint=Dealer126DeliveryPaint,
                summon128Generation=coop16Client?(byte)0:coop16Gen[Coop16Me],
                at=data.spans.Position(c.lane,c.deck,.012f),yaw=Coop16Wrap(Heading(c.Facing)),phase=phase,
                speed=c.speed,exit=summon124Exit,repair=summon124Repair};
            if(coop16Client&&phase==Summon124Phase.Delivered){
                summon128Pending=stamp;summon133Request=packet;summon133Deadline=Coop16Now+10;
            }
            var w=Coop16Begin16(C16Summon124);packet.Write(w);Coop16Send(w,reliable);
        }
        void Summon133Receipt(Summon124Packet m){
            if(!m.Done||!summon124Active||m.stamp!=summon128Pending||m.model!=summon124Model||
               m.paint!=Dealer126DeliveryPaint||m.repair!=summon124Repair)return;
            bool accepted=m.phase==Summon124Phase.Delivered;
            Summon124End(accepted?null:"Delivery canceled.",accepted);
        }
        void Summon124Hear(int from,Net16Reader r){
            var m=new Summon124Packet();
            if(!m.Read(r)||m.Done&&coop16.ReliableId<0||
               (coop16Client?from!=0:from!=m.seat||from==0||m.summon128Generation!=0)){r.Ok=false;return;}
            var g=coop16Guests[m.seat];
            if(coop16Client){
                if(g.gen!=m.summon128Generation||m.summon133Final)return;
                // The roster sets our generation but marks only other players as present.
                if(m.seat==Coop16Me){
#if AMHERST_TESTS
                    if(summon133Hold&&m.Done){summon133Held=m;return;}
#endif
                    Summon133Receipt(m);
                    return;
                }
                if(!g.here)return;
            }else{
                if(!coop16.Peers[from].Live)return;
                m.summon128Generation=coop16Gen[from];
            }
            var p=Summon124PeerAt(m.seat);
            if(m.summon133Final){
                if(p.summon133Due>0&&m.stamp==p.stamp&&m.model==p.packet.model&&m.paint==p.packet.paint)
                    Summon133Resolve(p,m.phase==Summon124Phase.Delivered&&Coop16Now<p.summon133Due);
                return;
            }
            if(p.stamp>=0&&!Coop16Newer(m.stamp,p.stamp))return;
            if(p.summon133Due>0){
                if(m.phase!=Summon124Phase.Driving)return;
                Summon133Resolve(p,false);
            }
            Vector2 map=Move10Map(m.at);
            if(!coop16Client){
                // Hiding a silent car must not retire its ordered exit and handoff.
                bool pending=p.stamp>=0&&!p.packet.Done;
                bool matches=pending&&p.packet.model==m.model&&p.packet.paint==m.paint&&p.packet.repair==m.repair;
                if(!g.here||!g.heard||(pending&&!matches)||!pending&&m.phase!=Summon124Phase.Driving){
                    if(m.phase==Summon124Phase.Delivered){
                        m.phase=Summon124Phase.Canceled;
                        var reply=Coop16Begin16(C16Summon124);m.Write(reply);
                        coop16.Send(from,reply.Data,reply.Length,true);
                    }
                    return;
                }
                if(!m.Done&&(g.stars>2||(g.flags&F16Indoors)!=0||(g.map-map).sqrMagnitude>3000*3000))return;
                if(p.active&&Coop16Now-p.heard>3)Summon124Hide(p);
                if(pending&&!m.Done){
                    if(Coop16Now-p.heard<.04&&m.phase==p.packet.phase)return;
                    float maxStep=8+40*(float)(Coop16Now-p.heard);
                    if((m.at-p.packet.at).sqrMagnitude>maxStep*maxStep)return;
                }
                bool requested=m.phase==Summon124Phase.Delivered;
                if(requested){
                    long key=Summon124Key(from,m.model);
                    if(m.exit<Summon124Exit-.01f||m.speed!=0||(m.at-p.packet.at).sqrMagnitude>25||
                        (g.flags&(F16Walking|F16Indoors|F16Down|F16Riding))!=F16Walking||g.stars>2||
                        p.packet.phase!=Summon124Phase.Exiting||m.repair!=Wreck31Dead(key)||Wreck31At(key)?.Burning==true){
                        m.phase=Summon124Phase.Canceled;
                    }
                }
                var w=Coop16Begin16(C16Summon124);m.Write(w);
                // The owner can still lose eligibility before the receipt arrives.
                if(requested&&!coop16.Send(from,w.Data,w.Length,true))return;
                if(m.phase==Summon124Phase.Delivered&&m.repair){
                    p.stamp=m.stamp;p.packet=m;p.heard=Coop16Now;p.summon133Due=p.heard+20;
                    return;
                }
                coop16.SendAll(w.Data,w.Length,m.Done,from);
                if(m.Done)Wreck31Reuse(Wreck31Phone(from));
            }
            p.stamp=m.stamp;p.heard=Coop16Now;p.packet=m;
            if(m.Done){
                Summon124Release(m.seat,map,m.yaw,Summon124Shape(m.model),m.phase==Summon124Phase.Delivered);
                return;
            }
            if(!p.active){p.at=m.at;p.yaw=m.yaw;p.travel=0;p.track.Clear();}
            p.active=true;
            p.track.Add(m.stamp,p.heard,m.at,m.yaw,m.model,arc79:-1);
        }
        void Summon133Resolve(Summon124Peer p,bool delivered){
            p.summon133Due=0;
            if(!delivered)p.packet.phase=Summon124Phase.Canceled;
            var m=p.packet;
            var w=Coop16Begin16(C16Summon124);m.Write(w);
            coop16.SendAll(w.Data,w.Length,true,m.seat);
            if(delivered)Wreck31Forget(Summon124Key(m.seat,m.model));
            Wreck31Reuse(Wreck31Phone(m.seat));
            Summon124Release(m.seat,Move10Map(m.at),m.yaw,Summon124Shape(m.model),delivered);
        }
        // -1 is a parked car. Lower values identify deliveries without treating the owner as an occupant.
        void Summon124Boxes(){
            for(int seat=0;seat<summon124Peers.Length;seat++){
                var p=summon124Peers[seat];
                if(p!=null&&p.summon133Due>0&&Coop16Now>=p.summon133Due)Summon133Resolve(p,false);
                if(p==null||!p.active||Coop16Now-p.heard>3)continue;
                var m=p.packet;
                var at=coop16ServerOn?m.at:p.at;
                var yaw=coop16ServerOn?m.yaw:p.yaw;
                Coop29Box(at,Quaternion.Euler(0,yaw*Mathf.Rad2Deg,0),Summon124Shape(m.model),-2-seat,m.speed);
            }
        }
        void Summon124Targets(){
            if(!coop16On)return;
            for(int i=0;i<summon124Peers.Length;i++){
                var p=summon124Peers[i];
                if(p==null||!p.active||Coop16Now-p.heard>3)continue;
                long key=Wreck31Phone(i);
                wreck31Moving[key]=new Wreck31Car(key,p.packet.at,Quaternion.Euler(0,p.packet.yaw*Mathf.Rad2Deg,0),Summon124Shape(p.packet.model));
            }
        }
        void Summon124Mirrors(float dt){
            System.Array.Clear(summon127Fleet,0,summon127Fleet.Length);
            if(!coop16On||coop16ServerOn)return;
            for(int i=0;i<summon124Peers.Length;i++){
                var p=summon124Peers[i];
                if(p==null||!p.active)continue;
                if(Coop16Now-p.heard>3){Summon124Hide(p);continue;}
                if(!p.track.Sample(Coop16Now,out p.at,out p.yaw))continue;
                var m=p.packet;
                var turn=Quaternion.Euler(0,p.yaw*Mathf.Rad2Deg,0);
                p.travel+=dt*m.speed;
                if(m.model==0||m.model==1)Summon124Shell(p,m.model,m.paint,p.at,turn,p.travel);
                else town.passing.Add(new Neighborhood.PassingCar{type=Summon124Shape(m.model),paint=BodyPaint78(m.paint),cars128Id=Cars128Own(i,Summon124Shape(m.model)),
                    travel=p.travel,lift=coop16Guests[i].lift,flat=Dealer126Flat(i,m.model,m.repair,p.at),pose=Matrix4x4.TRS(p.at,turn,Vector3.one),braking=m.speed<.2f});
            }
        }
        void Summon124Hide(Summon124Peer p){
            p.active=false;p.view.shellFinish=-1;p.view.Stop52();p.view.rig=null;
            if(p.view.shell)p.view.shell.gameObject.SetActive(false);
        }
        void Summon124Forget(int seat){
            Lord128Forget(seat);
            var p=summon124Peers[seat];
            if(p==null)return;
            Summon124Hide(p);
            var v=p.view;
            Coop29ReleaseShell(v);
            if(v.shell)Destroy(v.shell.gameObject);
            if(v.coat)Destroy(v.coat);
            summon124Peers[seat]=null;
        }
        void Summon124Dispose(){
            for(int i=0;i<summon124Peers.Length;i++)Summon124Forget(i);
        }
    }
}
