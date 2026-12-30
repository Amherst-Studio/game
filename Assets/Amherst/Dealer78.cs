using UnityEngine;
using UnityEngine.UIElements;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const string DealerName78="Zbylut Motor Works";
        static readonly Vector2 DealerPin78=new Vector2(-1643.6f,2730.9f);
        static readonly string[] Models78={"Touring coupe","Valley GT","Pioneer V8"};
        static readonly int[] Prices78={240000,185000,110000};
        readonly string[] specs78=new string[100+Cars18.Count];
        string Specs78(int model){
            if(specs78[model]!=null)return specs78[model];
            var row=model==0?VehicleTables.Coupe:model==1?VehicleTables.Roadster:Tune18Row(ShapeOf78(model));
            var gears=model==0?coupeGears.top:model==1?gtGears.top:row.Gears;
            var figures=Upgrades20Figures(row,null);
            return specs78[model]=$"Top {gears[gears.Length-1]*2.237f:F0} mph   /   0-62 mph {figures.sprint:F1} s   /   Grip {row.GripY[0]:F2} g";
        }
        const int Deposit78=500;
        readonly I3Menu counter78=new I3Menu();
        int closedFrame78=-1,choice78,finish78,near78=-1,dealerBlockedFrame78=-1,door78=-1;
        bool seated78,greeted78;
        bool dealer127WaitingForBay;
        float testLeft78,alarm78,doorOpen78;
        internal bool DealerUp78=>counter78.Root!=null;

        void Earned78(int amount,string why){
            if(amount<=0||U4Save==null||U4Save.invited78||testing||coop16ServerOn)return;
            switch(why){
                case "car sale":case "Garage refund":case "deposit":case "shares":case "returned":
                case "recovered":case "old part":case "sold part":case "taken":return;
            }
            U4Save.earned78=(int)System.Math.Min(10000L,(long)U4Save.earned78+amount);
            if(U4Save.earned78<10000)return;
            U4Save.invited78=true;
            PhoneNote78("First $10,000 earned! See the cars at Zbylut Motor Works, 398 Northampton Rd. Open 9 AM to 6 PM.");
        }

        Vector3 DealerVoice127Head(int index)=>index==0?new Vector3(Desk78.x,town.Floor78+1.66f,-2741.65f):
            data.World(dealers124[index].Desk,1.66f);
        void Speak78(int line){
            string words=Line124(line);
            var head=DealerVoice127Head(dealer124);
            int voice=320+dealers124[dealer124].voice;
            if(DealerUp78||Talk16Host.Instance?.Talk23(head,words,voice)!=true)
                Named76(voice,words,4.5f,head);
            if(!coop16On)return;
            var say=new Coop29Say{speaker=3,index=Coop16Me,text=words,tenths=45};
            if(coop16Client){
                var w=Coop16Begin16(C29Say);say.Write(w);Coop16Send(w);
            }else Coop29ShareLine(say,Shop124.Desk);
        }
        bool DealerVoice127Hear(in Coop29Say say,Vector2 source){
            // The server has no audio bank. Only relay a scripted line from its own lot.
            for(int i=0;i<dealers124.Length;i++){
                var shop=dealers124[i];
                if((source-shop.Desk).sqrMagnitude>40*40)continue;
                for(int j=0;j<Dealers126Lines.Rows.GetLength(1);j++){
                    if(say.text!=Dealers126Lines.Rows[i,j])continue;
                    if(!coop16Client)Coop29ShareLine(say,shop.Desk);
                    if(!coop16ServerOn&&(shop.Desk-player).sqrMagnitude<=40*40)
                        Named76(320+dealers124[i].voice,say.text,4.5f,DealerVoice127Head(i));
                    return true;
                }
            }
            return false;
        }

        bool DealerLock78(){
            if(near78<0||!walking||DealerUp78||Vector2.SqrMagnitude(player-parked)<9)return false;
            dealerBlockedFrame78=Time.frameCount;
            alarm78=5;
            townAudio?.OwnHorn();
            if(coop16Client)Coop29SendCrime(Coop16Me,0,2,-1,true);
            else if(coop16On)Coop16Raise(Coop16Me,0,2);
            else StreetSetStars(Mathf.Max(StreetStars,2));
            Tell("Locked   /   Security alarm",3);
            return true;
        }

        void DealerTick78(float dt){
            if(alarm78>0){
                int pulse=(int)(alarm78*2);
                alarm78-=dt;
                if((int)(alarm78*2)!=pulse)townAudio?.OwnHorn();
            }
            if(loaned78&&!World16Frozen&&(page==0||Coop16Runs)){
                float before=testLeft78;
                testLeft78-=dt;
                if(before>30&&testLeft78<=30)Tell("Test drive   /   30 seconds left",4);
                if(street13Outcome!=0||street13Other||walking||testLeft78<=0)
                    EndDrive78();
            }
            if(DealerUp78){
                if(!DealerOpen78||page!=0||I3WindowTap(Cmd.Pause)||I3WindowTap(Cmd.Interact)){
                    page=0;CloseDealer78();
                }else counter78.Sync();
                return;
            }
            int was=near78;
            near78=-1;
            bool desk=false;
            if(walking&&!up14&&!typing&&!window16&&page==0&&!Switch30Transition&&!Move10Limp&&
                !Bike29Riding&&!aboard14&&!Coop16Riding&&!loaned78&&!CandidoTalkable&&!CandidoBusy){      // his scene plays beside Torque Lane's row: the dealer waits
                float best=8.41f;
                for(int index=0;index<dealers124.Length;index++){
                    var shop=dealers124[index];
                    if(!Ready124(index))continue;
                    if((player-shop.Desk).sqrMagnitude<6.25f){desk=true;dealer124=index;near78=-2;break;}
                    if(index==0&&town.DealerFound78)for(int i=0;i<3;i++){
                        float d=(DisplayAt78(i)-player).sqrMagnitude;
                        if(d>=best||!show78[i]||!show78[i].gameObject.activeInHierarchy)continue;
                        best=d;near78=i;dealer124=index;
                    }
                    if((player-shop.center).sqrMagnitude>900)continue;
                    for(int i=0;i<shop.count;i++){
                        float d=(shop.Spot(i)-player).sqrMagnitude;
                        if(d>=best)continue;
                        best=d;near78=index==0?i+3:i;dealer124=index;
                    }
                }
            }
            if(!desk&&near78<0&&!loaned78&&!CandidoBusy&&!CandidoTalkable&&I1Tap(Cmd.Interact)){
                foreach(var shop in dealers124)if((player-shop.Desk).sqrMagnitude<25){
                    Hint132Notice(!walking||Bike29Riding||Coop16Riding?Hint132Walk:"Step closer to the desk   {Use}");
                    break;
                }
            }
            if(!desk)greeted78=false;
            if(desk&&near78<0)near78=-2;
            if(QuestOn84&&(desk||near78>=0)){
                if(I1Tap(Cmd.Interact))RefuseOdd84(LaneOdd84.Dealer);
                return;
            }
            if(DealerOpen78&&(desk||near78>=0)){
                if(desk&&!greeted78){Speak78(0);greeted78=true;}
                if(near78!=was){
                    Tell(Pad16Hints.Either("{Interact} View cars    /    {Inspect} Look inside","{Interact} View cars    /    {Wheel} Inspect"),3);
                }
                if(I1Tap(Cmd.Interact)&&!Board18Busy&&!loaned78){
                    var busy=Busy21();
                    if(busy!=null)Tell(busy,3);
                    else if(!street13Other&&!missions13Lent)OpenDealer78(near78<0?0:near78);
                }
            }else if(desk||near78>=0){
                if(was!=near78)Tell(Shop124.name+"   /   Open 9 AM to 6 PM",3);
            }
            int open=-1;
            if(!DealerUp78&&DealerOpen78&&near78>=0&&Original124(near78)&&(inspecting||
                Vector2.Dot(Direction(heading),DisplayAt78(near78)-player)>.7f))open=near78;
            if(door78!=open&&door78>=0){DisplayDoor78(door78,0,0);doorOpen78=0;}
            door78=open;
            if(open>=0&&doorOpen78<1){
                doorOpen78=Mathf.MoveTowards(doorOpen78,1,dt*3);
                DisplayDoor78(open,0,doorOpen78);
            }
        }

        int trade124,compare124=-1;
        bool confirm124;
        string Line124(int line)=>Dealers126Lines.Rows[dealer124,line];
        bool Ready124(int index)=>lots124[index]?.built==dealers124[index].count;
        internal void TuningCounter124(int index){
            if(!DealerOpen78||!Ready124(index)){Tell("Sales   /   9 AM to 6 PM");return;}
            var busy=Busy21();
            if(busy!=null||!walking||street13Other||missions13Lent||loaned78){
                Tell(busy??"Walk over after returning the borrowed car.");return;
            }
            dealer124=index;OpenDealer78(0);
        }
        void OpenDealer78(int model){
            Stock124(dealer124);
            if(DealerUp78||!DealerOpen78||!Ready124(dealer124)||!DisplayBody78(model))return;
            Window16Open(CloseDealer78);
            if(!counter78.Open(transform,"Dealer78")){Window16Close();return;}
            inspecting=false;
            if(door78>=0)DisplayDoor78(door78,0,0);
            door78=-1;doorOpen78=0;
            choice78=model;finish78=PaintAt124(model);seated78=false;
            trade124=0;compare124=-1;
            counter78.Bind("close78",CloseDealer78);
            var first=counter78.Bind("model78",()=>{
                ClearPreview78();
                choice78=(choice78+1)%Count124;finish78=PaintAt124(choice78);RefreshDealer78();
            });
            counter78.Bind("compare124",()=>{compare124=compare124==choice78?-1:choice78;RefreshDealer78();});
            counter78.Bind("paint78",()=>{finish78=(finish78+1)%finishes.Length;RefreshDealer78();});
            counter78.Bind("sit78",()=>{
                seated78=!seated78;
                if(seated78)Fx76("seat",DisplayBody78(choice78).position+Vector3.up,.46f);
                if(Original124(choice78))DisplayDoor78(choice78,0,seated78?1:0);
                RefreshDealer78();
            });
            counter78.Bind("trade124",()=>{trade124=(trade124+1)%OwnCount78;RefreshDealer78();});
            counter78.Bind("sell124",Sell124);
            counter78.Bind("drive78",()=>Deal78(false));
            counter78.Bind("buy78",()=>Deal78(true));
            RefreshDealer78();I3Menu.FocusShown(first);
        }
        int Credit124(){
            if(trade124<=0||trade124>=OwnCount78)return 0;
            var title=titles124[trade124];
            var d=GarageDamage85(title.damageKey);
            float harm=d==null?0:d.Dead?1:Mathf.Clamp01(d.engine+d.cooling*.4f+(d.left+d.right)*.2f);
            int paid=title.paid>0?title.paid:List124(title.id);
            return Mathf.RoundToInt(paid*(.78f-.0015f*title.wear)*(1-.85f*harm));
        }
        void Release124(){
            var title=titles124[trade124];
            ClaimModel78(title.id);
            titles124.RemoveAt(trade124);trade124=0;
            ClearDamage124(Slot124(title.id),0,true);
            var parts=Upgrades20Book.cars;
            for(int i=parts.Count-1;i>=0;i--)if(parts[i].own==title.damageKey)parts.RemoveAt(i);
            if(title.id==OwnModel78){SelectOwn78(-1);Pose(1);}
        }
        void Sell124()=>Dealer128Sell(false);
        void Dealer128Sell(bool approved){
            if(!DealerUp78||waiting85||!DealerOpen78||loaned78||street13Other||!walking||Busy21()!=null)return;
            var label=counter78.Root.Q<Label>("said78");
            if(trade124==0){label.text="Choose a trade first. Keep your starter hatch.";return;}
            int credit=Credit124();
            if(credit>Wallet.CashLimit-StreetCash){label.text="Deposit some cash first.";return;}
            if(!confirm124){
                confirm124=true;
                label.text=$"Sell {NameOf78(ModelAt78(trade124))} for ${credit:N0} with all parts? Press SELL again.";
                return;
            }
            if(coop16Client&&!approved){
                if(!Dealer128Ask(false,true))label.text="Try again in a moment.";
                return;
            }
            Release124();StreetPay(credit,"car sale");Street13StageCash();Save();
            RefreshDealer78();Speak78(5);label.text=$"Sold for ${credit:N0}.   {Line124(5)}";
        }
        void RefreshDealer78(){
            var root=counter78.Root;
            confirm124=false;
            int id=Id124(choice78),price=Price124(choice78),wear=WearAt124(choice78);
            if(Original124(choice78))RepaintDisplay78(choice78,finish78);
            else preview124=choice78-(dealer124==0?3:0);
            string state=wear>0?$"USED   {wear}% WEAR":Shop124.kind==Market124.Manual?"MANUAL":"NEW";
            root.Q<Label>("brand78").text=Shop124.name.ToUpperInvariant()+"    /    "+state;
            root.Q<Label>("name78").text=NameOf78(id);
            root.Q<Label>("stats78").text=Specs78(id);
            root.Q<Label>("price78").text=$"${price:N0}     /     Cash  ${StreetCash:N0}";
            root.Q<Button>("model78").text=$"NEXT CAR   {choice78+1} / {Count124}";
            root.Q<Button>("compare124").text=compare124==choice78?"UNPIN":"COMPARE";
            root.Q<Label>("versus124").text=compare124<0?"Pin a car, then choose the next one.":
                $"{NameOf78(Id124(compare124))}    ${Price124(compare124):N0}    /    {WearAt124(compare124)}% wear\n{Specs78(Id124(compare124))}";
            root.Q<Button>("paint78").text=paintNames[finish78].ToUpperInvariant();
            root.Q<Button>("sit78").text=seated78?"STEP OUT":"SIT INSIDE";
            root.Q<Button>("trade124").text=trade124==0?"TRADE    /    NONE":$"{NameOf78(ModelAt78(trade124))}   ${Credit124():N0}";
            int due=price-Credit124();
            root.Q<Button>("buy78").text=Owned78(id)?"OWNED":due>=0?$"BUY    /    ${due:N0}":$"TRADE    /    GET ${-due:N0} BACK";
            root.Q<Label>("said78").text=Shop124.who+"   /   "+Line124(0);
        }
        void ClearPreview78(){
            if(Original124(choice78)){
                DisplayDoor78(choice78,0,0);
                RepaintDisplay78(choice78,stockPaint78[choice78]);
            }
            preview124=-1;seated78=false;
        }
        readonly int[] stockPaint78={0,2,3};
        internal void CloseDealer78(){
            if(!DealerUp78)return;
            waiting85=false;closedFrame78=Time.frameCount;
            ClearPreview78();counter78.Close();Window16Close();
        }

        int pendingTrade124,pendingShop124;
        void Deal78(bool buy,int slot85=-1){
            if(!DealerUp78||!DealerOpen78||loaned78||!walking||street13Other||missions13Lent||waiting85)return;
            var label=counter78.Root.Q<Label>("said78");
            int id=Id124(choice78),price=Price124(choice78),wear=WearAt124(choice78);
            if(Owned78(id)||Dealer126Stored(id)!=null){label.text="Already in your garage.";return;}
            if(Wreck31Current?.Burning==true){label.text="Get clear of the fire first.";return;}
            if(buy&&Dealer126Full&&trade124==0){label.text="Garage full. Choose a car to trade or sell.";return;}
            string busy=Busy21();
            if(busy!=null){label.text=busy;return;}
            int due=buy?price-Credit124():Deposit78;
            if(due<0&&-due>Wallet.CashLimit-StreetCash){label.text="Deposit some cash first.";return;}
            if(due>StreetCash){
                Speak78(1);label.text=Line124(1)+$"   Short ${due-StreetCash:N0}.";return;
            }
            if(coop16On&&slot85<0){
                if(!Dealer128Ask(buy,false))label.text="Try again in a moment.";
                return;
            }
            var bay=BayAt85(Mathf.Max(0,slot85),dealer124);
            if(due>0&&!StreetWallet.TrySpend(due,buy?NameOf78(id):"deposit"))return;
            if(buy){
                if(trade124>0)Release124();
                if(due<0)StreetPay(-due,"car sale");
                if(Original124(choice78)){
                    if(coop16On)Coop29Ask(Coop29Stock85,choice78,finish78,player,0,null);
                    else stockPaint78[choice78]=(finish78+1)%finishes.Length;
                }
            }
            CloseDealer78();
            Deliver78(id,finish78,bay,Shop124.yaw,buy,wear,Shop124.kind==Market124.Manual);
            Speak78(buy?3:2);
            if(buy){
                TitleFor124(id).paid=price;
                Street13StageCash();Save();
                Tell(NameOf78(id)+"   /   Keys received. Parked out front.",5);
            }else{
                testLeft78=180;
                walking=onFootView=false;
                player=lastPose=parked;floor=parkFloor;heading=bodyAngle=yaw=parkedHeading;
                speed=gaze=pitch=0;Pose(1);
                Tell("Test drive   /   3 minutes. Stop and step out to return early.",5);
            }
        }
        void EndDrive78(){
            if(!loaned78)return;
            bool recall=street13Outcome==0&&!street13Other&&!Coop16Riding&&!aboard14;
            if(recall){
                // The exit camera still follows the car at the old stop.
                if(walking&&Playing55&&!board18In)return;
                int slot=coop16On?FreeBay85(Coop16Me,dealer124):0;
                if(slot<0){
                    if(!dealer127WaitingForBay)Tell("Lot full. Waiting for a return space.",4);
                    dealer127WaitingForBay=true;
                    testLeft78=0;
                    return;
                }
                ParkPhysics();
                walking=true;speed=gaze=pitch=pace=runWeight=0;
                var bay=BayAt85(slot,dealer124);
                player=lastPose=bay+Shop124.across*1.6f;
                parked=bay;parkedHeading=Shop124.yaw;parkFloor=floor=null;
                heading=bodyAngle=yaw=-Mathf.PI*.5f;
                ResetSlide();town.Stream(player,true);
            }
            dealer127WaitingForBay=false;
            RestoreCar78();
            StreetPay(Deposit78,"deposit");
            if(recall)Speak78(4);
            Tell("Test drive over   /   $500 deposit returned",4);
            Save();
        }

        void DealerCamera78(){
#if AMHERST_TESTS
            if(frame78){
                lens.transform.SetPositionAndRotation(eye78,Quaternion.LookRotation(aim78-eye78));
                lens.fieldOfView=58;return;
            }
#endif
            int model=DealerUp78?choice78:inspecting&&DealerOpen78?near78:-1;
            if(model<0)return;
            var body=DisplayBody78(model);
            if(!body)return;
            Vector3 aim=body.position+Vector3.up*.72f;
            if(DealerUp78&&seated78){
                var seat=model==1?new Vector3(0,.92f,.38f):new Vector3(-.36f,1.03f,-.24f);
                if(!Original124(model)){
                    var shell=Cars18.Body(Id124(model)-100);
                    seat=shell.Seat;seat.y=Mathf.Min(seat.y+.64f,shell.roofInside-.12f);
                }
                lens.transform.SetPositionAndRotation(body.TransformPoint(seat),body.rotation);
                lens.fieldOfView=68;
                return;
            }
            Vector3 eye=DealerUp78?aim+body.rotation*new Vector3(model==1?1.95f:2.35f,1.25f,Original124(model)?4.5f:5.4f):
                aim+Quaternion.Euler(-tilt*Mathf.Rad2Deg,orbit*Mathf.Rad2Deg,0)*Vector3.forward*Mathf.Lerp(4.4f,1.65f,detail);
            var rotation=Quaternion.LookRotation(aim-eye);
            if(DealerUp78)rotation*=Quaternion.Euler(0,-17,0);
            lens.transform.SetPositionAndRotation(eye,rotation);
            lens.fieldOfView=DealerUp78?56:52;
        }
    }
}
