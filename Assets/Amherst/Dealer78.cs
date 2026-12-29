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
        readonly string[] specs78=new string[3];
        string Specs78(int model){
            if(specs78[model]!=null)return specs78[model];
            var row=model==0?VehicleTables.Coupe:model==1?VehicleTables.Roadster:Tune18Row(Cars18.Muscle);
            var gears=model==0?coupeGears.top:model==1?gtGears.top:row.Gears;
            var figures=Upgrades20Figures(row,null);
            return specs78[model]=$"Top {gears[gears.Length-1]*2.237f:F0} mph   /   0-62 mph {figures.sprint:F1} s   /   Grip {row.GripY[0]:F2} g";
        }
        internal static readonly string[] SalesLines78={
            "The windows are free. Everything behind them costs extra.",
            "We take cash. We stopped taking promises.",
            "Three minutes. The clock has no sense of humor.",
            "Here are the keys. Yours is out front.",
            "All four wheels came back. That's a good start."
        };
        const int Deposit78=500;
        readonly I3Menu counter78=new I3Menu();
        int closedFrame78=-1,choice78,finish78,near78=-1,dealerBlockedFrame78=-1,door78=-1;
        bool seated78,greeted78;
        float testLeft78,alarm78,doorOpen78;
        internal bool DealerUp78=>counter78.Root!=null;

        void Earned78(int amount,string why){
            if(amount<=0||U4Save==null||U4Save.invited78||testing||coop16ServerOn)return;
            switch(why){
                case "Garage refund":case "deposit":case "shares":case "returned":
                case "recovered":case "old part":case "sold part":case "taken":return;
            }
            U4Save.earned78=(int)System.Math.Min(10000L,(long)U4Save.earned78+amount);
            if(U4Save.earned78<10000)return;
            U4Save.invited78=true;
            PhoneNote78("First $10,000 earned! See the cars at Zbylut Motor Works, 398 Northampton Rd. Open 9 AM to 6 PM.");
        }

        void Speak78(int line){
            var head=new Vector3(Desk78.x,town.Floor78+1.66f,-2741.65f);
            // The counter owns the text while the bubble is hidden.
            if(DealerUp78)Named76(320,SalesLines78[line],4.5f,head);
            else Talk16Host.Instance?.Talk23(head,SalesLines78[line],320);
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
            if(town.DealerFound78&&walking&&!up14&&!typing&&!window16&&page==0&&!Switch30Transition&&!Move10Limp&&
                !Bike29Riding&&!aboard14&&!Coop16Riding&&(player-DealerPin78).sqrMagnitude<400){
                desk=(player-Desk78).sqrMagnitude<6.25f;
                float best=8.41f;
                for(int i=0;i<3;i++){
                    var delta=DisplayAt78(i)-player;
                    if(delta.sqrMagnitude>=best||!DisplayBody78(i)||!DisplayBody78(i).gameObject.activeInHierarchy)continue;
                    best=delta.sqrMagnitude;near78=i;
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
                if(was!=near78)Tell("Zbylut Motor Works   /   Open 9 AM to 6 PM",3);
            }
            int open=-1;
            if(!DealerUp78&&DealerOpen78&&near78>=0&&(inspecting||
                Vector2.Dot(Direction(heading),DisplayAt78(near78)-player)>.7f))open=near78;
            if(door78!=open&&door78>=0){DisplayDoor78(door78,0,0);doorOpen78=0;}
            door78=open;
            if(open>=0&&doorOpen78<1){
                doorOpen78=Mathf.MoveTowards(doorOpen78,1,dt*3);
                DisplayDoor78(open,0,doorOpen78);
            }
        }

        void OpenDealer78(int model){
            if(DealerUp78||!DealerOpen78||!DisplayBody78(model))return;
            Window16Open(CloseDealer78);
            if(!counter78.Open(transform,"Dealer78")){Window16Close();return;}
            inspecting=false;
            if(door78>=0)DisplayDoor78(door78,0,0);
            door78=-1;doorOpen78=0;
            choice78=model;finish78=stockPaint78[model];seated78=false;
            counter78.Bind("close78",CloseDealer78);
            var first=counter78.Bind("model78",()=>{
                ClearPreview78();
                choice78=(choice78+1)%3;finish78=stockPaint78[choice78];RefreshDealer78();
            });
            counter78.Bind("paint78",()=>{finish78=(finish78+1)%finishes.Length;RefreshDealer78();});
            counter78.Bind("sit78",()=>{
                seated78=!seated78;
                if(seated78)Fx76("seat",DisplayBody78(choice78).position+Vector3.up,.46f);
                DisplayDoor78(choice78,0,seated78?1:0);
                RefreshDealer78();
            });
            counter78.Bind("drive78",()=>Deal78(false));
            counter78.Bind("buy78",()=>Deal78(true));
            RefreshDealer78();
            I3Menu.FocusShown(first);
        }

        void RefreshDealer78(){
            var root=counter78.Root;
            RepaintDisplay78(choice78,finish78);
            root.Q<Label>("name78").text=Models78[choice78];
            root.Q<Label>("stats78").text=Specs78(choice78);
            root.Q<Label>("price78").text=$"${Prices78[choice78]:N0}     /     Cash  ${StreetCash:N0}";
            root.Q<Button>("paint78").text="PAINT    /    "+paintNames[finish78];
            root.Q<Button>("sit78").text=seated78?"STEP OUT":"SIT INSIDE";
            root.Q<Button>("buy78").text=Owned78(choice78)?"OWNED":"BUY";
            root.Q<Label>("said78").text=SalesLines78[0];
        }

        void ClearPreview78(){
            DisplayDoor78(choice78,0,0);
            RepaintDisplay78(choice78,stockPaint78[choice78]);
            seated78=false;
        }
        readonly int[] stockPaint78={0,2,3};
        internal void CloseDealer78(){
            if(!DealerUp78)return;
            waiting85=false;closedFrame78=Time.frameCount;
            ClearPreview78();counter78.Close();Window16Close();
        }

        // Prefer different spaces even when two purchases land on the same network tick.
        Vector2 Bay78(){
            if(!coop16On)return Delivery78;
            int slot=FreeBay85(Coop16Me);
            return slot<0?default:BayAt85(slot);
        }
        void Deal78(bool buy,int slot85=-1){
            if(!DealerUp78||!DealerOpen78||loaned78||!walking||street13Other||missions13Lent)return;
            var label=counter78.Root.Q<Label>("said78");
            if(buy&&Owned78(choice78)){label.text="Already in your garage.";return;}
            string busy=Busy21();
            if(busy!=null){label.text=busy;return;}
            if(coop16On&&slot85<0){
                if(waiting85||coop29Pending[Coop29Bay85].open)return;
                if(StreetCash>=(buy?Prices78[choice78]:Deposit78)){
                    requested85=Coop16Now;model85=choice78;finish85=finish78;buying85=buy;waiting85=true;
                    if(!Coop29Ask(Coop29Bay85,choice78,finish78,player,buy?1:0,BayReply85)){
                        waiting85=false;label.text="Try again in a moment.";
                    }
                    return;
                }
            }
            var bay=slot85<0?Delivery78:BayAt85(slot85);
            int due=buy?Prices78[choice78]:Deposit78;
            if(!StreetWallet.TrySpend(due,buy?Models78[choice78]:"deposit")){
                Speak78(1);
                label.text=SalesLines78[1]+$"   Short ${due-StreetCash:N0}.";return;
            }
            if(buy){
                if(coop16On)Coop29Ask(Coop29Stock85,choice78,finish78,player,0,null);
                else stockPaint78[choice78]=(finish78+1)%finishes.Length;
            }
            CloseDealer78();
            Deliver78(choice78,finish78,bay,0,buy);
            Speak78(buy?3:2);
            if(buy){
                Save();
                Tell(Models78[choice78]+"   /   Keys received. Parked out front.",5);
            }else{
                testLeft78=180;
                walking=onFootView=false;
                player=lastPose=parked;floor=parkFloor;heading=bodyAngle=yaw=parkedHeading;
                speed=gaze=pitch=0;Pose(1);
                Tell("Test drive   /   3 minutes. Stop and step out to return early.",5);
            }
        }

        void EndDrive78(){
            bool recall=street13Outcome==0&&!street13Other&&!Coop16Riding&&!aboard14;
            if(recall){
                ParkPhysics();
                walking=true;speed=gaze=pitch=pace=runWeight=0;
                var bay=Bay78();
                if(bay==default)bay=Delivery78;
                player=lastPose=bay+Vector2.right*1.6f;
                parked=bay;parkedHeading=0;parkFloor=floor=null;
                heading=bodyAngle=yaw=-Mathf.PI*.5f;
                ResetSlide();town.Stream(player,true);
            }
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
                lens.transform.SetPositionAndRotation(body.TransformPoint(model==1?new Vector3(0,.92f,.38f):new Vector3(-.36f,1.03f,-.24f)),body.rotation);
                lens.fieldOfView=68;
                return;
            }
            Vector3 eye=DealerUp78?aim+new Vector3(model==1?1.95f:2.35f,1.25f,4.5f):
                aim+Quaternion.Euler(-tilt*Mathf.Rad2Deg,orbit*Mathf.Rad2Deg,0)*Vector3.forward*Mathf.Lerp(4.4f,1.65f,detail);
            var rotation=Quaternion.LookRotation(aim-eye);
            if(DealerUp78)rotation*=Quaternion.Euler(0,-17,0);
            lens.transform.SetPositionAndRotation(eye,rotation);
            lens.fieldOfView=DealerUp78?56:52;
        }
    }
}
