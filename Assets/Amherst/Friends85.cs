using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The clock refreshes all three display colors, including for late arrivals.
        int privateStock85;
        int Stock85=>stockPaint78[0]+6*(stockPaint78[1]+6*stockPaint78[2]);
        void ShowStock85(int stock){
            for(int i=0;i<3;i++,stock/=6){
                if(stockPaint78[i]==stock%6)continue;
                stockPaint78[i]=stock%6;
                if(site78&&(!DealerUp78||choice78!=i))RepaintDisplay78(i,stock%6);
            }
        }

        readonly double[] bays85=new double[3*dealers124.Length];
        readonly double[] saleUntil85=new double[Amherst.Net16.Net16Session.MaxPeers];
        readonly int[] salePaint85=new int[Amherst.Net16.Net16Session.MaxPeers];
        double requested85;
        int model85,finish85;
        bool buying85,waiting85,dealer128Selling;
        static Vector2 BayAt85(int slot,int dealer=0)=>dealer>0?dealers124[dealer].Spot(dealers124[dealer].count+slot):Delivery78+Vector2.right*(slot==0?0:slot==1?5.6f:8.35f);
        int FreeBay85(int seat,int dealer=0){
            for(int n=0;n<3;n++){
                int slot=(seat+n)%3;
                if(bays85[3*dealer+slot]>Coop16Now)continue;
                var bay=BayAt85(slot,dealer);
                if(!coop16ServerOn&&seat!=Coop16Me&&((player-bay).sqrMagnitude<6||
                    walking&&(parked-bay).sqrMagnitude<6))continue;
                bool free=true;
                for(int i=0;i<coop16Guests.Length;i++){
                    var peer=coop16Guests[i];
                    if(i==seat||!peer.here||!peer.heard)continue;
                    if((peer.map-bay).sqrMagnitude<6||(peer.flags&F16Parked)!=0&&(peer.parkedMap-bay).sqrMagnitude<6){
                        free=false;break;
                    }
                }
                if(free)return slot;
            }
            return -1;
        }
        void BayReply85(bool ok,int slot){
            if(!waiting85)return;
            waiting85=false;
            if(!DealerUp78||choice78!=model85||finish78!=finish85||trade124!=pendingTrade124||dealer124!=pendingShop124)return;
            if(ok&&Coop16Now-requested85>=5){Tell("Delivery space expired. Try again.",3);return;}
            if(ok&&(uint)slot<3){
                if(dealer128Selling)Dealer128Sell(true);
                else Deal78(buying85,slot);
            }
            else Tell(slot==Dealer128Refused?"The sale was refused. Pick the car again.":"The lot is full. Try again in a moment.",3);
        }
        // Choice nine has no delivery. A standalone sale still needs the host's approval.
        const int Dealer128Sale=9,Dealer128Refused=1;
        bool Dealer128Ask(bool buy,bool sell){
            if(coop29Pending[Coop29Bay85].open)return false;
            requested85=Coop16Now;model85=choice78;finish85=finish78;buying85=buy;dealer128Selling=sell;waiting85=true;
            pendingTrade124=trade124;pendingShop124=dealer124;
            bool release=coop16Client&&(buy||sell)&&trade124>0;
            if(release)
                Dealer128Send(Slot124(ModelAt78(trade124)),Dealer128Release,unchecked((byte)(coop29Seq[Coop29Bay85]+1)));
            if(Coop29Ask(Coop29Bay85,dealer124*10+(sell?Dealer128Sale:choice78),finish78,player,buy?1:0,BayReply85,sell?0:Id124(choice78)))return true;
            // A rate-limited request must never lend its trade to the next purchase.
            if(release)unchecked{coop29Seq[Coop29Bay85]++;}
            waiting85=false;
            return false;
        }
        double nextStudy85;
        internal void Sleep85(int kind,int index,int hour){
            if(!Coop29Ask(Coop29Sleep85,kind,index,player,hour,Rested85))
                Rested85(false,0);
        }
        void Rested85(bool ok,int unused)=>Tell(ok?"Rested":"Rested. The time stayed the same.",3);

        internal void Study85(int room,int action){
            if(!coop16On)AdvanceHour85();
            else Coop29Ask(Coop29Study85,room,action,player,0,null);
        }
        static void AdvanceHour85()=>Valley.RequestHour(Mathf.Repeat(Valley.Hour+1,24),true);

        partial void Decide85(in Coop29Request request,ref bool yes,ref int value){
            int seat=request.seat;
            if(!Coop29Host||!Coop29PlayerSeat(seat))return;
            bool mine=seat==Coop16Me;
            var peer=coop16Guests[seat];
            if(!mine&&(!peer.here||!peer.heard||Coop16Now-peer.last>2))return;
            var at=mine?player:peer.map;
            int kind=request.kind,index=request.index;
            switch(request.sub){
                case Coop29Bay85:
                case Coop29Stock85:
                    int dealer=kind/10;
                    if(!DealerOpen78||(uint)dealer>=dealers124.Length)return;
                    var shop=dealers124[dealer];
                    bool sell=request.sub==Coop29Bay85&&kind%10==Dealer128Sale&&request.value==0;
                    if((at-shop.Pin).sqrMagnitude>22*22&&(at-shop.center).sqrMagnitude>22*22||
                        !sell&&(uint)(kind%10)>=shop.count+(dealer==0?3:0)||request.sub==Coop29Stock85&&(uint)kind>=3||
                        (uint)index>=6||!mine&&(peer.flags&(F16Walking|F16Down|F16Riding))!=F16Walking)return;
                    if(request.sub==Coop29Bay85){
                        if(!mine&&!Dealer128Approve(peer,dealer,kind%10,request.cars128Id,index,request.seq,request.value==1,sell)){
                            value=Dealer128Refused;return;
                        }
                        if(sell){yes=true;return;}
                        int slot=FreeBay85(seat,dealer);
                        if(slot<0){peer.dealer128Grant=default;return;}
                        // Cover the gap before the first pose with the new car.
                        bays85[3*dealer+slot]=Coop16Now+5;value=slot;yes=true;
                        saleUntil85[seat]=request.value==1?bays85[3*dealer+slot]:0;
                        salePaint85[seat]=kind*6+index;
                        return;
                    }
                    if(Coop16Now>=saleUntil85[seat]||salePaint85[seat]!=kind*6+index)return;
                    saleUntil85[seat]=0;
                    int next=(index+1)%6;
                    ShowStock85(Stock85+(next-stockPaint78[kind])*(kind==0?1:kind==1?6:36));
                    yes=true;
                    break;
                case Coop29Sleep85:
                    if(mine||Coop16Now<nextStudy85||(peer.flags&(F16Walking|F16Down|F16Riding))!=F16Walking||
                        (uint)request.value>=24||Missions13OnJob||Coop29RaceBusy)return;
                    if(kind==0){
                        if((uint)index>=Shops15Places.All.Length)return;
                        var home=Shops15Places.All[index];
                        if(home.kind!=Shops15Places.Home||(home.door-at).sqrMagnitude>20.25f)return;
                    }else{
                        if(kind!=1||(uint)index>=Homes16Places.All.Length)return;
                        var house=Homes16Places.All[index];
                        if(house.kind!=Homes16Places.Home||(house.door-at).sqrMagnitude>20.25f||
                            System.Array.IndexOf(Homes16Places.SleepHour,(float)request.value)<0)return;
                    }
                    nextStudy85=Coop16Now+2;
                    yes=Shops15Host.Shops15SleepTo(request.value);
                    break;
                case Coop29Study85:
                    var rooms=Rooms19Host.Live;
                    if(!rooms||Coop16Now<nextStudy85||(uint)kind>=rooms.Count||
                        (mine?rooms.InsideIndex!=kind:(peer.flags&F16Indoors)==0))return;
                    var room=rooms.Room(kind);
                    if(!room.Open(Valley.Hour)||(uint)index>=room.actions.Length)return;
                    var action=room.actions[index];
                    if(!action.label.Contains("time passes")||
                        (room.Local(at)-new Vector2(action.x,action.y)).sqrMagnitude>2.25f)return;
                    nextStudy85=Coop16Now+2;
                    AdvanceHour85();yes=true;
                    break;
                case Coop29Skip85:
                    if(!bus30Ready)return;
                    var bus=Bus30Find(index);
                    if(bus==null||(mine?bus30Seat!=bus:peer.bus30Ride!=index)||
                        (bus.lane-at).sqrMagnitude>30*30||bus.crash8!=0||Wreck31Dead(Wreck31Traffic(bus))||
                        (uint)bus.bus30Next>=bus30Calls.Length||Bus30Open(bus))return;
                    value=bus.bus30Next;
                    yes=(bus30Calls[value].point-bus.lane).sqrMagnitude>95*95;
                    break;
            }
        }

        // Leave the shared bus on its route for the other passengers.
        int stop85;
        void SkipReply85(bool ok,int stop){
            stop85=ok&&(uint)stop<bus30Calls.Length?stop:-1;
        }
    }
}
