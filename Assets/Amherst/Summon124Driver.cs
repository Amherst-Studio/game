using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Traffic submits before the wreck tick rebuilds the display lookup.
        readonly (long key,Vector3 at)[] summon127Fleet=new (long,Vector3)[Net16.Net16Session.MaxPeers];
        void Summon127Index(){
            foreach(var entry in summon127Fleet){
                if(entry.key==0||!wreck31.TryGetValue(entry.key,out var r))continue;
                wreck31Look[Coop16CarKey(Move10Map(entry.at))]=r;
            }
        }
        // Publish stored damage to observers without making the title a second target.
        bool Summon127InTransit(long key){
            if(!coop16On||coop16Client)return false;
            if(Summon124Moving&&!summon124Repair&&key==Summon124Key(Coop16Me,summon124Model))return true;
            for(int i=0;i<summon124Peers.Length;i++){
                var p=summon124Peers[i];
                if(p!=null&&p.active&&!p.packet.repair&&key==Summon124Key(i,p.packet.model)&&Coop16Now-p.heard<=3)return true;
            }
            return false;
        }
        byte Dealer126Flat(int seat,int model,bool repair,Vector3 at){
            if(repair||!wreck31.TryGetValue(Summon124Key(seat,model),out var record))return 0;
            // Draw the stored dents. Impacts still belong to the delivery driver until handoff.
            if(record.damage.deform124!=null){
                if(record.deform124==null||record.deform124.sleeping){
                    record.car.type=Summon124Shape(model);
                    record.car.at=at;
                    if(record.deform124==null)Deform124Restore(record,record.damage.deform124);
                    else Deform124Distance(record,(record.car.Map-player).sqrMagnitude);
                }
                summon127Fleet[seat]=(record.car.key,at);
            }
            return (byte)record.damage.Flats;
        }
        bool Summon124Body(Neighbor c,Matrix4x4 pose){
            if(summon124Model!=0&&summon124Model!=1){
                town.passing.Add(new Neighborhood.PassingCar{type=c.type,paint=c.color,cars128Id=Cars128Own(Coop16Me,c.type),travel=c.traveled,braking=c.braking,
                    pose=pose,lift=dealer126Lift,flat=Dealer126Flat(Coop16Me,summon124Model,summon124Repair,pose.GetPosition()),rack79=c.steer79.wheel79});
                return true;
            }
            var p=Summon124PeerAt(Coop16Me);
            Summon124Shell(p,summon124Model,summon124Paint,pose.GetPosition(),pose.rotation,c.traveled);
            return true;
        }
        bool summon127Pending;
        void Summon124Shell(Summon124Peer p,int model,int paint,Vector3 at,Quaternion turn,float travel){
            var g=p.view;
            g.flags=model==0?F16Coupe:0;g.finish=paint;g.travel=travel;
            int seat=g.coop29Id;
            bool mine=seat==Coop16Me;
            g.lift=mine?dealer126Lift:coop16Guests[seat].lift;
            bool repair=mine?summon124Repair:p.packet.repair;
            var key=Summon124Key(seat,model);
            var damage=wreck31.TryGetValue(key,out var record)&&!repair?record.damage:null;
            if(mine&&damage!=null){
                // A saved body may finish its first mesh upload after dispatch.
                if(record.deform124==null&&damage.deform124!=null)Deform124Restore(record,damage.deform124);
                bool pending=record.deform124!=null&&(!record.deform124.ready||record.deform124.running!=null);
                if(summon127Pending&&!pending)g.shellFinish=-1;
                summon127Pending=pending;
            }
            Coop16Shell(g);
            if(!g.shell.gameObject.activeSelf)g.shell.gameObject.SetActive(true);
            g.shell.SetPositionAndRotation(at+Vector3.up*g.lift,turn);
            Summon124Wheels(g,false,damage);
            int flats=damage?.DriveFlats??0;
            for(int i=0;i<4;i++)if(g.hubs[i])g.hubs[i].localScale=(flats&(1<<i))==0?Vector3.one:new Vector3(1.05f,.74f,.74f);
        }
        static void Summon124Wheels(Coop16Guest g,bool parked,Wreck31Damage alignment124=null){
            for(int i=0;i<4;i++){
                var hub=g.hubHome[i]-Vector3.up*g.lift;
                var steer=Deform124Alignment(alignment124,i)*Quaternion.Euler(0,!parked&&i<2?g.steer*22:0,0);
                var rest=Quaternion.Euler(0,!g.shellCoupe&&i<2?30:0,0);
                var spin=parked&&g.bailKind70!=16?Quaternion.identity:Quaternion.Euler(g.travel/(g.shellCoupe?.359f:.3837f)*Mathf.Rad2Deg,0,0);
                if(g.hubs[i])g.hubs[i].SetLocalPositionAndRotation(hub,steer*spin*rest);
                if(g.carriers[i])g.carriers[i].SetLocalPositionAndRotation(hub,steer*rest);
            }
        }

        // A stable seat key keeps the same adult and clothes on both sides of the door.
        const int Summon124First=-12400;
        static bool Summon124DriverKey(int key)=>(uint)(Summon124First-key)<Net16.Net16Session.MaxPeers;
        void Summon124Drivers(Vector3 eye){
            if(Summon124Moving){
                var c=rideCar14;
                var pose=CarPose14(c);
                Drivers23Add(Summon124First-Coop16Me,c.type,pose.GetPosition(),pose.rotation,c.speed,eye);
            }
            if(!coop16On)return;
            for(int i=0;i<summon124Peers.Length;i++){
                var p=summon124Peers[i];
                if(p==null||!p.active)continue;
                Drivers23Add(Summon124First-i,Summon124Shape(p.packet.model),p.at,
                    Quaternion.Euler(0,p.yaw*Mathf.Rad2Deg,0),p.packet.speed,eye);
            }
        }
        void Summon124ExitPose(float dt){
            foreach(var fig in figures23){
                if(fig==null||!Summon124DriverKey(fig.key))continue;
                int seat=Summon124First-fig.key;
                bool mine=seat==Coop16Me;
                var p=Summon124PeerAt(seat);
                float elapsed=mine?summon124Exit:p.packet.exit;
                if(elapsed<=0)continue;
                int model=mine?summon124Model:p.packet.model;
                var g=p.view;
                var rig=fig.rig;
                var at=fig.root.position;
                var turn=fig.root.rotation;
                if(g.rig!=rig||g.elapsed52<0){
                    g.Stop52();g.rig=rig;
                    bool sports=model==0||model==1;
                    var motion=g.boarding52;
                    motion.Capture(rig,true);
                    motion.Begin(false,sports?null:Cars18.Body(fig.type),model==0,
                        sports&&g.shell?g.shell.GetChild(0):null,at,turn,at-turn*Vector3.right*1.7f);
                    if(motion.door>=0){
                        g.open52.on=true;g.open52.at=at;
                        System.Array.Clear(g.open52.door,0,g.open52.door.Length);
                        Neighborhood.peers52.Add(g.open52);
                    }
                }
                g.elapsed52=elapsed;
                rig.body.localScale=Vector3.one;
                rig.body.SetPositionAndRotation(at,turn);rig.idle.Apply(0);
                PoseFriend52(g,turn,dt);
            }
        }

        void Summon124Release(int seat,Vector2 at,float yaw,int type,bool delivered){
            var p=summon124Peers[seat];
            var forward=Direction(yaw);
            var outside=at-Right14(forward)*(Cars18.Body(type).width+.74f);
            if(p!=null){
                if(p.view.elapsed52>=0){
                    var m=p.view.boarding52;
                    outside=Move10Map(m.origin+m.frame*m.stand);
                }
                Summon124Hide(p);
            }
            if(delivered&&!Valley.Headless)Sounds128Keys(outside);
            // Only the player or server running this crowd adds a walker. The existing folk stream takes over.
            if(!folkReady||!Coop29OwnCrowd||coop16On&&(coop16Client?!Coop29InGroup(seat)&&seat!=Coop16Me:
                seat!=Coop16Me&&Coop29Keeper(seat)!=255))return;
            if(!delivered&&Wreck31Dead(Wreck31Phone(seat)))return;
            if(town.Blocked(outside,.24f))outside=at+Right14(forward)*(Cars18.Body(type).width+.74f);
            int slot=FolkSlot();
            if(slot<0){
                for(int i=0;i<folks.Length;i++){
                    var other=folks[i];
                    if(!other.alive||other.rag!=null||Protected22(i,other)||(other.map-player).sqrMagnitude<60*60)continue;
                    FolkRemove(i);slot=i;break;
                }
            }
            if(slot<0)return;
            var f=FolkMake(slot,outside,yaw);
            f.jogger=false;f.speed=1.35f;
            int key=Summon124First-seat;
            if(folk9On){
                FolkChangeBody(f,Drivers23Rig(key,Seat23.Driver));
                f.look=Mathf.Min(Drivers23Look(key,Seat23.Driver,false),FolkLooks.PerRig-1);
            }
            if(!delivered)Street13Flee(f,outside-at,at);
            else townAudio?.CarDoor23(data.World(at,0),DriverVehicle23(),0,1.2f);
        }
    }
}
