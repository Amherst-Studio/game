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
            // Clean and unavailable cars still take up space when a quest offers a car.
            int mask=0,bit=1,room=Capacity124-OwnCount78;
            for(int slot=0;slot<damageKeys78.Length;slot++){
                int model=ModelOfSlot124(slot);
                if(!Dealer126Model(model))continue;
                if(Owned78(model))mask|=bit;
                else if(room>0&&Dealer126Stored(model)!=null){mask|=bit;room--;}
                bit<<=1;
            }
            var w=Coop16Begin16(C16Dealer124);
            w.Byte(1);w.Byte(Dealer128Titles);w.U16(mask);Coop16Send(w);
            w=Coop16Begin16(C16Dealer124);
            w.Byte(0);
            foreach(var title in titles124){
                if(title.id<100)continue;
                var damage=Wreck31At(DamageKey78(0,title.damageKey));
                if(damage==null||damage.Empty)continue;
                w.Byte(title.damageKey);
                Wreck31Write(w,damage);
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
        const int Dealer128Titles=31,Dealer128Release=63;
        partial void Save133PrizeTitle(int seat){
            var peer=coop16Guests[seat];
            int titles=peer.dealer128Titles;
            if(titles==0||(titles&(1<<2))!=0)return;
            int count=0;
            for(int bits=titles;bits!=0;bits&=bits-1)count++;
            if(count<Capacity124)peer.dealer128Titles|=1<<2;
        }
        struct Dealer128Grant {
            internal double until;
            internal int dealer,seq,slot,wear,paint,release;
            internal bool buy,sell;
        }
        // The buyer names the car. A row number alone can mean another car on this machine.
        static Offer124 Offer128(int dealer,int row,int model){
            for(int i=0;i<2;i++){
                var stock=Lineup124(dealer,i==0);
                if((uint)row<stock.Length&&stock[row]?.id==model)return stock[row];
            }
            return null;
        }
        bool Dealer128Approve(Coop16Guest peer,int dealer,int choice,int offered,int paint,int seq,bool buy,bool sell){
            var intent=peer.dealer128Grant;
            peer.dealer128Grant=default;
            int release=intent.wear==Dealer128Release&&intent.seq==seq&&intent.dealer==dealer&&
                Coop16Now<intent.until?intent.release:-1;
            if(sell&&release<0||release>=0&&(!buy&&!sell||(peer.dealer128Titles&(1<<release))==0))return false;
            int model=-1,wear=0;
            if(!sell){
                if(dealer==0&&choice<3){
                    if(offered!=choice)return false;
                    model=choice;
                }else{
                    var offer=Offer128(dealer,choice-(dealer==0?3:0),offered);
                    if(offer==null)return false;
                    model=offer.id;wear=offer.wear;
                }
                if(!Dealer126Model(model)||(peer.dealer128Titles&(1<<Slot124(model)))!=0)return false;
            }
            peer.dealer128Grant=new Dealer128Grant{until=Coop16Now+5,dealer=dealer,seq=seq,slot=Slot124(model),
                wear=wear,paint=paint,release=release,buy=buy,sell=sell};
            return true;
        }
        void Dealer128Demo(Coop16Guest peer,long key,int model,int paint,bool faded){
            var grant=peer.dealer128Grant;
            if(grant.until<=Coop16Now){peer.dealer128Grant=default;return;}
            if(grant.buy||grant.sell||grant.wear==Dealer128Release||grant.slot!=Slot124(model)||
                grant.paint!=paint||faded!=(grant.wear>0))return;
            peer.dealer128Grant=default;
            Dealer126Condition(key,ShapeOf78(model),grant.wear);
        }
        // The spare bits of the three condition bytes carry the bay request sequence.
        void Dealer128Send(int slot,int wear,int seq){
            var w=Coop16Begin16(C16Dealer124);
            w.Byte(1);w.Byte(dealer124|((seq&7)<<5));w.Byte(slot|((seq&56)<<2));w.Byte(wear|(seq&192));
            Coop16Send(w);
        }
        void ClearDamage124(int slot,int wear=0,bool release=false){
            // A used replacement can create a fresh record for this slot.
            if(coop16Client)cleared85|=1<<slot;
            Condition124(Coop16Me,slot,wear);
            if(!coop16Client)return;
            // A trade commits both slots together when the incoming title arrives.
            if(!release||dealer128Selling)Dealer128Send(slot,wear,coop29Seq[Coop29Bay85]);
        }
        readonly int[] dealer127Slots=new int[Capacity124];
        void HearDealer124(int from,Net16Reader r){
            if(coop16Client||from<=0||from>=coop16Guests.Length||!coop16.Peers[from].Live)return;
            int op=r.Byte();
            if(op==1){
                int index=r.Byte(),slot=r.Byte(),wear=r.Byte();
                var peer=coop16Guests[from];
                if(!r.Ok||r.Left!=0)return;
                if(index==Dealer128Titles){
                    if(peer.dealer128Titles!=0)return;
                    int mask=slot|(wear<<8),titles=1<<3,titleCount=1;
                    for(int i=0;i<damageKeys78.Length;i++)if(Dealer126Model(ModelOfSlot124(i))){
                        if((mask&1)!=0){titles|=1<<i;titleCount++;}
                        mask>>=1;
                    }
                    if(mask==0&&titleCount<=Capacity124)peer.dealer128Titles=titles;
                    return;
                }
                int seq=(index>>5)|((slot>>2)&56)|(wear&192);
                index&=31;slot&=31;wear&=63;
                if(index>=dealers124.Length||slot>=damageKeys78.Length||slot==3||!Dealer126Model(ModelOfSlot124(slot))||
                    !peer.here||!peer.heard||Coop16Now-peer.last>2||(peer.flags&(F16Walking|F16Down|F16Riding))!=F16Walking)return;
                var shop=dealers124[index];
                if((peer.map-shop.Pin).sqrMagnitude>484&&(peer.map-shop.center).sqrMagnitude>484)return;
                if(wear==Dealer128Release){
                    // A declaration alone never changes a title or clears damage.
                    peer.dealer128Grant=new Dealer128Grant{until=Coop16Now+5,dealer=index,seq=seq,wear=wear,release=slot};
                    return;
                }
                var grant=peer.dealer128Grant;
                if(grant.until<=Coop16Now||grant.seq!=seq||grant.dealer!=index||grant.wear!=wear||
                    !(grant.sell?grant.release==slot:grant.buy&&grant.slot==slot))return;
                if(wear>0&&(shop.kind!=Market124.Used||slot<4||wear!=UsedWear124(shop.stockSeed,slot-4)))return;
                peer.dealer128Grant=default;
                if(grant.release>=0){
                    peer.dealer128Titles&=~(1<<grant.release);
                    Condition124(from,grant.release,0);
                }
                if(grant.sell)return;
                peer.dealer128Titles|=1<<slot;
                Condition124(from,slot,wear);
                return;
            }
            if(op!=0||!r.Ok||garageSent124[from])return;
            var rows=new Wreck31Damage[Capacity124];
            int count=0,seen=0;
            while(r.Left>0){
                int slot=r.Byte();
                if(!r.Ok||slot<4||slot>=damageKeys78.Length||!Dealer126Model(ModelOfSlot124(slot))||
                    (seen&(1<<slot))!=0||count>=Capacity124-1)return;
                seen|=1<<slot;
                dealer127Slots[count]=slot;
                rows[count++]=Wreck31Read(r);
                if(!r.Ok)return;
            }
            garageSent124[from]=true;
            for(int j=0;j<count;j++){
                int i=dealer127Slots[j];
                long key=DamageKey78(from,i);
                if(wreck31.ContainsKey(key))continue;
                var row=rows[j];
                row.Cool();
                var record=Wreck31Get(new Wreck31Car(key,default,Quaternion.identity,i-4));
                record.damage=row;record.stored=true;
                Wreck31Send(record,false,from);
            }
        }
    }
}
