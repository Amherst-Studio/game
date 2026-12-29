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
            internal Summon124Phase phase;
            internal Vector3 at;
            internal float yaw,speed,exit;
            internal bool repair;
            internal bool Done=>phase==Summon124Phase.Delivered||phase==Summon124Phase.Canceled;
            internal void Write(Net16Writer w){
                w.Byte(seat);w.I32(stamp);w.Byte(model+1);w.Byte(paint);w.Byte((int)phase);
                w.Fixed32(at.x,100);w.Fixed32(at.y,100);w.Fixed32(at.z,100);
                w.Fixed16(yaw,10000);w.Fixed16(speed,100);w.U16(Mathf.RoundToInt(exit*1000));w.Bool(repair);
            }
            internal bool Read(Net16Reader r){
                seat=r.Byte();stamp=r.I32();model=r.Byte()-1;paint=r.Byte();phase=(Summon124Phase)r.Byte();
                at=new Vector3(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));
                yaw=r.Fixed16(10000);speed=r.Fixed16(100);exit=r.U16()*.001f;repair=r.Bool();
                return r.Ok&&r.Left==0&&seat<Net16Session.MaxPeers&&stamp>=0&&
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
            internal Vector3 at;
            internal float yaw,travel;
            internal bool active;
        }
        readonly Summon124Peer[] summon124Peers=new Summon124Peer[Net16Session.MaxPeers];
        double summon124Next;
        int summon124Stamp=-1;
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
                at=data.spans.Position(c.lane,c.deck,.012f),yaw=Coop16Wrap(Heading(c.Facing)),phase=phase,
                speed=c.speed,exit=summon124Exit,repair=summon124Repair};
            var w=Coop16Begin16(C16Summon124);packet.Write(w);Coop16Send(w,reliable);
        }
        void Summon124Hear(int from,Net16Reader r){
            var m=new Summon124Packet();
            if(!m.Read(r)||(coop16Client?from!=0:from!=m.seat||from==0)){r.Ok=false;return;}
            if(m.seat==Coop16Me)return;
            var g=coop16Guests[m.seat];
            var p=Summon124PeerAt(m.seat);
            if(p.stamp>=0&&!Coop16Newer(m.stamp,p.stamp))return;
            Vector2 map=Move10Map(m.at);
            if(!coop16Client){
                if(!g.here||!g.heard||!coop16.Peers[from].Live)return;
                if(!m.Done&&(g.stars>2||(g.flags&F16Indoors)!=0||(g.map-map).sqrMagnitude>3000*3000))return;
                if(p.active&&Coop16Now-p.heard>3)Summon124Hide(p);
                if(p.active&&(p.packet.model!=m.model||p.packet.paint!=m.paint||p.packet.repair!=m.repair))return;
                if(!m.Done&&Coop16Now-p.heard<.04&&p.active&&m.phase==p.packet.phase)return;
                if(m.Done&&!p.active)return;
                if(!p.active&&m.phase!=Summon124Phase.Driving)return;
                if(p.active&&!m.Done){
                    float maxStep=8+40*(float)(Coop16Now-p.heard);
                    if((m.at-p.packet.at).sqrMagnitude>maxStep*maxStep)return;
                }
                if(m.phase==Summon124Phase.Delivered){
                    if(m.exit<Summon124Exit-.01f||m.speed!=0||(m.at-p.packet.at).sqrMagnitude>25||
                        (g.flags&F16Walking)==0||g.stars>2||p.packet.phase!=Summon124Phase.Exiting){
                        m.phase=Summon124Phase.Canceled;
                    }
                    long key=Summon124Key(from,m.model);
                    if(m.phase==Summon124Phase.Delivered&&m.repair&&Wreck31Dead(key)&&Wreck31At(key)?.Burning!=true)Wreck31Forget(key);
                }
                if(m.Done)Wreck31Reuse(Wreck31Phone(from));
                var w=Coop16Begin16(C16Summon124);m.Write(w);
                coop16.SendAll(w.Data,w.Length,m.Done,from);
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
        // -1 is a parked car. Lower values identify deliveries without treating the owner as an occupant.
        void Summon124Boxes(){
            for(int seat=0;seat<summon124Peers.Length;seat++){
                var p=summon124Peers[seat];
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
                else town.passing.Add(new Neighborhood.PassingCar{type=Summon124Shape(m.model),paint=BodyPaint78(m.paint),
                    travel=p.travel,lift=coop16Guests[i].lift,flat=Dealer126Flat(i,m.model,m.repair,p.at),pose=Matrix4x4.TRS(p.at,turn,Vector3.one),braking=m.speed<.2f});
            }
        }
        void Summon124Hide(Summon124Peer p){
            p.active=false;p.view.shellFinish=-1;p.view.Stop52();p.view.rig=null;
            if(p.view.shell)p.view.shell.gameObject.SetActive(false);
        }
        void Summon124Forget(int seat){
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
