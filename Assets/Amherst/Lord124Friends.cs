using Amherst.Net16;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Scene leases own actions, actors and payment. Only the hat outlives the scene.
        const byte C16Lord124=51;
        const string Lord124HatKey="amherst.lord124.tricorn";
        readonly byte[] lord124Peers=new byte[Net16Session.MaxPeers];
        readonly Props32Dress.Gear[] lord124Caps=new Props32Dress.Gear[Net16Session.MaxPeers];
        readonly CastRig[] lord124Heads=new CastRig[Net16Session.MaxPeers];
        int lord124Sent=-1,lord124Wear=-1;
        internal bool Lord124Owned{
            get{
                if(lord124Wear<0&&U4Save!=null)
                    lord124Wear=U4Save.Get(Lord124HatKey) switch{"on"=>2,"off"=>1,_=>0};
                return lord124Wear>0;
            }
        }
        internal bool Lord124Wearing=>Lord124Owned&&lord124Wear==2;
        internal void Lord124Award(){
            if(Lord124Owned)return;
            lord124Wear=2;
            U4Save.Set(Lord124HatKey,"on");
            Lord124Notice("Tricorn found. Change it at a clothing shop.");
        }
        internal void Lord124Toggle(){
            if(!Lord124Owned)return;
            lord124Wear=lord124Wear==2?1:2;
            U4Save.Set(Lord124HatKey,lord124Wear==2?"on":"off");
        }
        void Lord124Send(int seat,int value,int to=-1){
            var w=Coop16Begin16(C16Lord124);
            w.Byte(seat);w.Byte(value);
            if(to<0)Coop16Send(w);
            else coop16.Send(to,w.Data,w.Length,true);
        }
        void Lord124Hear(int from,Net16Reader r){
            int seat=r.Byte(),value=r.Byte();
            if(!Coop29Done(r,Coop29PlayerSeat(seat)&&value<=1&&(coop16Client?from==0:seat==from)))return;
            if(seat==Coop16Me)return;
            lord124Peers[seat]=(byte)value;
            if(!coop16Client)Lord124Send(seat,value);
        }
        void Lord124Join(int seat){
            if(!Coop29Host||seat==Coop16Me)return;
            for(int i=0;i<lord124Peers.Length;i++)
                if(i!=seat&&lord124Peers[i]!=0)Lord124Send(i,1,seat);
        }
        void Lord124Remove(int i){
            if(lord124Caps[i]?.filter)Destroy(lord124Caps[i].filter.gameObject);
            lord124Caps[i]=null;lord124Heads[i]=null;
        }
        internal void Lord124Wardrobe(){
            if(Valley.Headless||coop16ServerOn)return;
            int local=coop16On?Coop16Me:0;
            int worn=Lord124Wearing?1:0;
            if(!coop16On)lord124Sent=-1;
            else if(lord124Sent!=worn){
                Lord124Send(local,worn);
                lord124Sent=worn;lord124Peers[local]=(byte)worn;
            }
            for(int i=0;i<lord124Caps.Length;i++){
                bool show=i==local?worn!=0:coop16On&&lord124Peers[i]!=0&&coop16Guests[i].here;
                var rig=show?(i==local?activePerson:coop16Guests[i].rig):null;
                if(lord124Heads[i]!=rig)Lord124Remove(i);
                if(rig==null||!rig.body)continue;
                Lord124Load();
                if(!lord124Kit.ready)continue;
                if(lord124Caps[i]==null){
                    lord124Heads[i]=rig;lord124Caps[i]=Lord124Cap(rig,2);
                }
                props32Dress.Step();
                lord124Caps[i].Show((rig.body.position-Valley.CamPos).sqrMagnitude);
            }
        }
    }
}
