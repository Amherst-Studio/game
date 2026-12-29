using Amherst.Net16;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const byte C16Dealer124=48;
        readonly bool[] garageSent124=new bool[Net16Session.MaxPeers];
        static bool InGarage124(long key,int seat){
            for(int i=0;i<damageKeys78.Length;i++)if(key==DamageKey78(seat,i))return true;
            return false;
        }

        // Keep the original four snapshots intact. Only bring damaged street cars.
        void Bring124(){
            var w=Coop16Begin16(C16Dealer124);
            w.Byte(0);
            foreach(var title in titles124){
                if(title.id<100)continue;
                var damage=Wreck31At(DamageKey78(0,title.damageKey));
                if(damage==null||damage.Empty&&damage.deform124==null)continue;
                w.Byte(title.damageKey);
                Deform124WriteGarage(w,damage);
            }
            Coop16Send(w);
        }
        // Wear starts below the first engine warning and persists through the normal repair system.
        void Condition124(int seat,int slot,int wear)=>Dealer126Condition(DamageKey78(seat,slot),slot-4,wear);
        void Dealer126Condition(long key,int shape,int wear){
            Wreck31Forget(key);
            if(wear==0)return;
            var record=Wreck31Get(new Wreck31Car(key,default,Quaternion.identity,shape));
            record.stored=true;
            record.damage.engine=wear*.002f;
            for(int i=0;i<4;i++)record.damage.wheel[i]=wear*.01f;
            if(coop16On&&!coop16Client)Wreck31Send(record);
        }
        void ClearDamage124(int slot,int wear=0){
            Condition124(Coop16Me,slot,wear);
            if(!coop16Client)return;
            cleared85|=1<<slot;
            var w=Coop16Begin16(C16Dealer124);
            w.Byte(1);w.Byte(dealer124);w.Byte(slot);w.Byte(wear);
            Coop16Send(w);
        }
        readonly int[] dealer127Slots=new int[Capacity124];
        void HearDealer124(int from,Net16Reader r){
            if(coop16Client||from<=0||from>=coop16Guests.Length||!coop16.Peers[from].Live)return;
            int op=r.Byte();
            if(op==1){
                int index=r.Byte(),slot=r.Byte(),wear=r.Byte();
                var peer=coop16Guests[from];
                if(!r.Ok||r.Left!=0||wear>62||index>=dealers124.Length||slot>=damageKeys78.Length||slot==3||
                    !peer.here||!peer.heard||(peer.flags&F16Walking)==0)return;
                var shop=dealers124[index];
                if((peer.map-shop.Pin).sqrMagnitude>484&&(peer.map-shop.center).sqrMagnitude>484)return;
                if(wear>0){
                    if(shop.kind!=Market124.Used||slot<4||wear!=UsedWear124(index,slot-4))return;
                }
                Condition124(from,slot,wear);
                return;
            }
            if(op!=0||!r.Ok||garageSent124[from])return;
            int count=0,seen=0;
            while(r.Left>0){
                int slot=r.Byte();
                if(!r.Ok||slot<4||slot>=damageKeys78.Length||!Dealer126Model(ModelOfSlot124(slot))||
                    (seen&(1<<slot))!=0||count>=Capacity124-1)return;
                seen|=1<<slot;
                dealer127Slots[count]=slot;
                Deform124ReadGarage(r,count++);
                if(!r.Ok)return;
            }
            garageSent124[from]=true;
            for(int j=0;j<count;j++){
                int i=dealer127Slots[j];
                long key=DamageKey78(from,i);
                if(wreck31.ContainsKey(key))continue;
                var row=dealer127Rows[j];
                row.damage.Cool();
                var record=Wreck31Get(new Wreck31Car(key,default,Quaternion.identity,i-4));
                Dealer127Install(record,row,r.Data);record.stored=true;
                Wreck31Send(record,false,from);Deform124SendSnapshot(record,from);
            }
        }
    }
}
