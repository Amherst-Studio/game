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
        readonly byte[] lord128Wanted=new byte[Net16Session.MaxPeers];
        readonly double[] lord128Next=new double[Net16Session.MaxPeers];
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
            if(to>=0)coop16.Send(to,w.Data,w.Length,true);
            else if(coop16Client)Coop16Send(w);
            else coop16.SendAll(w.Data,w.Length,true,seat);
        }
        void Lord124Hear(int from,Net16Reader r){
            int seat=r.Byte(),value=r.Byte();
            if(!Coop29Done(r,coop16.ReliableId>=0&&Coop29PlayerSeat(seat)&&value<=1&&
                (coop16Client?from==0:seat==from&&from>0&&coop16.Peers[from].Live)))return;
            if(seat==Coop16Me)return;
            if(coop16Client)lord124Peers[seat]=(byte)value;
            else lord128Wanted[seat]=(byte)value;
        }
        // Publish only the latest change. A late join starts with the last published state.
        void Lord128Flush(){
            double now=Coop16Now;
            for(int i=0;i<lord124Peers.Length;i++){
                if(lord128Wanted[i]==lord124Peers[i]||now<lord128Next[i]||!coop16.Peers[i].Live)continue;
                lord128Next[i]=now+.25;
                lord124Peers[i]=lord128Wanted[i];
                Lord124Send(i,lord124Peers[i]);
            }
        }
        void Lord128Forget(int seat){
            lord124Peers[seat]=lord128Wanted[seat]=0;
            lord128Next[seat]=0;
            if(seat==Coop16Me)lord124Sent=-1;
        }
        void Lord124Join(int seat){
            if(!Coop29Host||seat==Coop16Me)return;
            Lord128Forget(seat);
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
                if(coop16Client)Lord124Send(local,worn);
                else lord128Wanted[local]=(byte)worn;
                lord124Sent=worn;
            }
            for(int i=0;i<lord124Caps.Length;i++){
                bool show=i==local?worn!=0:coop16On&&lord124Peers[i]!=0&&coop16Guests[i].here;
                var rig=show?(i==local?activePerson:coop16Guests[i].rig):null;
                if(lord124Heads[i]!=rig)Lord124Remove(i);
                if(rig==null||!rig.body)continue;
                Lord124Load();
                if(!lord124Kit.ready)continue;
                if(lord124Caps[i]==null){
                    lord124Heads[i]=rig;lord124Caps[i]=Lord124Cap(rig);
                }
                props32Dress.Step();
                lord124Caps[i].Show((rig.body.position-Valley.CamPos).sqrMagnitude);
            }
        }
    }
}
