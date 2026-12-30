using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Places to spend money. Starts itself, waits for Homecoming.Game.
// E opens the menu at a door. Probe: -shops15Probe.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool Shops15PhoneUp=>up14;
        internal bool Shops15Aboard=>aboard14;
        internal bool Shops15Walking=>walking;
        internal int ShopRow78=>OwnRow78;
        internal bool Shops15Clean=>cleanFrame;
        internal bool Shops15Inspecting=>inspecting;
        internal bool Shops15PhoneOver=>Over14();
        internal bool Shops15Ready=>ready;
        internal int Shops15Page{get=>page;set=>page=value;}
        internal Vector2 Shops15Player=>player;
        internal int Shops15Traveler=>traveler;
        // Readers tick on both sides of DayStep. Wait for the snap before consuming a night.
        int sleep124Nights;
        float sleep124From;
        internal void Sleep124Night(int nights=1){
            sleep124From=Valley.Hour;
            sleep124Nights=unchecked(sleep124Nights+nights);
        }
        internal bool Sleep124Passed(ref int seen){
            if(seen==sleep124Nights||Valley.Hour==sleep124From)return false;
            // Each reader handles one day per tick, including a midnight on this snap.
            sleep124From=-1;
            seen=unchecked(seen+1);
            return true;
        }
        internal int Shops15Travelers=>travelers!=null&&travelers.Length>0?travelers.Length:3;
        // Stops repeated SLEEP clicks or T-key laps from farming rent, while still paying a midnight soon after a sleep.
        internal static float Shops15RentGap=>300f;
        internal bool Shops15Guest=>coop16Client;
        // A job offered by phone is answered with 1 and 2 wherever the player is: E stays the shop's.
        internal bool Shops15MissionWantsE=>Events16MissionWantsE&&!(missions13Near>=0&&Missions13Turned(missions13Near));
        internal bool Shops15LoanCar=>missions13LoanActor>=0||missions13Lent;
        internal static float Shops15WalkPace=>FootSpeed(false);
        internal float Shops15Speed=>speed;
        internal float Shops15Health{get=>street13Health;set=>street13Health=Mathf.Clamp(value,0,Street13MaxHealth);}
        internal float Shops15Hidden{get=>street13Hidden;set=>street13Hidden=value;}
        internal bool Shops15Searching=>street13Searching;
        internal Vector2 Shops15Parked{get=>parked;set=>parked=value;}
        internal bool Shops15CanRepair=>Wreck31Current==null||!Wreck31Current.Burning&&!Wreck31Current.exploded;
        internal void Shops15Repair()=>Wreck31Repair();
        internal void Shops15SaveGame()=>Save();
        internal void Shops15Tell(string message)=>Tell(message);
        internal Material Shops15BodyPaint()
        {
            if(FleetOwn78)return null;
            if(touring)return coachwork.TryGetValue(14,out var coupe)?coupe:null;
            return finish.TryGetValue(11,out var gt)?gt:null;
        }
        internal Material I3Windshield=>windshield;
        internal Transform Shops15Wheel(int i)=>touring?coupeWheels[i]:rims[i];
        internal Transform Shops15Person()=>activePerson!=null?activePerson.body:null;
        internal bool Shops15SeenByPolice()
        {
            if(street13Stars<=0)return false;
            if(Street13PoliceWithin(player,Street13WitnessPolice)&&street13Seen)return true;
            return street13Seen;
        }
        internal void Shops15Sprint(float dt)
        {
            if(!walking||dt<=0f||m10Vel.sqrMagnitude<20f)return;
            var extra=m10Vel.normalized*(1.15f*dt);
            var next=player+extra;
            if(town!=null&&(town.Blocked(next,.24f)||town.InBuilding(next)))return;
            player=next;
        }
        internal bool Shops15Clear(Vector2 at)=>town!=null&&!town.Blocked(at,.4f)&&!town.InBuilding(at);
        internal void Shops15OnFoot(){
            if(walking)return;
            speed=0;ToggleCar();
            if(!walking){ParkPhysics();parked=player;parkedHeading=heading;walking=true;bodyAngle=heading;}
        }
#if AMHERST_TESTS
        internal bool Shops15HourBlending=>hourBlend<1f;
        internal void Shops15PressT(){clearDay=!clearDay;LightingPreset();}
        internal int Shops15MissionOffer{get=>missions13Offer;set=>missions13Offer=value;}
        // The last one turned down; -1 forgets them all.
        internal int Shops15MissionDeclined{
            get=>missions13Declined.Count>0?missions13Declined[missions13Declined.Count-1]:-1;
            set{if(value<0)missions13Declined.Clear();else Missions13Decline(value);}
        }
        internal int Shops15CouchIndex=>missions13Book!=null?missions13Book.Find("couch"):-1;
        internal bool Shops15PrepCouch(out int couchIdx,out int[] timesSaved,out bool openSaved,out int declinedSaved)
        {
            couchIdx=Shops15CouchIndex;timesSaved=null;openSaved=false;declinedSaved=Shops15MissionDeclined;
            if(couchIdx<0||missions13==null||missions13Book==null)return false;
            timesSaved=(int[])missions13.Times.Clone();
            openSaved=missions13.Open[couchIdx];
            var a=missions13Book.Activities[couchIdx];
            foreach(int before in a.After)missions13.Times[before]=Mathf.Max(1,missions13.Times[before]);
            for(int i=0,n=0;i<missions13.Times.Length&&n<a.AfterCount;i++)if(i!=couchIdx){missions13.Times[i]=Mathf.Max(1,missions13.Times[i]);n++;}
            missions13.Times[couchIdx]=0;
            missions13.Open[couchIdx]=true;
            missions13Offer=-1;Shops15MissionDeclined=-1;
            return true;
        }
        internal void Shops15RestoreCouch(int couchIdx,int[] timesSaved,bool openSaved,int declinedSaved)
        {
            missions13Offer=-1;Shops15MissionDeclined=-1;Shops15MissionDeclined=declinedSaved;
            if(missions13==null||timesSaved==null)return;
            Array.Copy(timesSaved,missions13.Times,Mathf.Min(timesSaved.Length,missions13.Times.Length));
            if(couchIdx>=0&&couchIdx<missions13.Open.Length)missions13.Open[couchIdx]=openSaved;
        }
        internal void Shops15SetTakenCar(bool taken)
        {
            street13Other=taken;
            if(!taken)Street13Show();
        }
        internal void Shops15GetLoanState(out int actor,out bool lent){actor=missions13LoanActor;lent=missions13Lent;}
        internal void Shops15SetLoanState(int actor,bool lent){missions13LoanActor=actor;missions13Lent=lent;}
        internal float Shops15HornWait{get=>rag10HornWait;set=>rag10HornWait=value;}
        internal bool Shops15Rag10On=>Rag10On;
        internal void Shops15InCar(Vector2 at,float carSpeed=0f){
            if(walking){walking=onFootView=false;parked=at;parkFloor=floor;}
            Place(at,0f);
            speed=carSpeed;
        }
        // Read the test profile again from disk before closing the menu or quitting can save it.
        internal bool Shops15ProbeBalances(){
            if(!Valley.Testing)return false;
            U4Save.Finish();var file=new ProgressFile(U4Folder,_=>{},U4Validate,Debug.LogError);
            var fields=file.Get(Shops15Host.Shops15Key)?.Split('|');
            var saved=new Valley.Store();
            saved.FromJson(file.Get(ExtrasKey));
            return fields!=null&&fields.Length>=8&&int.TryParse(fields[0],out int bank)&&bank==StreetWallet.Bank
                &&saved.GetInt(Street13CashKey,-1)==StreetCash&&street13CashText=="$"+StreetCash;
        }
#endif
        internal void Shops15CastTap(Key key){castTaps.Add(key);}
        internal void Shops15CastClear(){castTaps.Clear();}
        internal bool Shops15Testing=>testing;
    }

    // Runs after Pad16Host (-200) and before Homecoming (0) so a drive-up garage consumes E before the car horn.
    [DefaultExecutionOrder(-10)]
    public sealed partial class Shops15Host:MonoBehaviour
    {
        internal const string Shops15Key="amherst.shops.v1";
        const float Shops15Reach=3.6f,Shops15CarReach=8f;
        static Shops15Host shops15Live;
        static readonly int Shops15Base=Shader.PropertyToID("_BaseColor");
        static readonly int Shops15Metal=Shader.PropertyToID("_Metallic");
        static readonly int Shops15Smooth=Shader.PropertyToID("_Smoothness");
        static readonly int Shops15Coat=Shader.PropertyToID("_ClearCoatMask");

        Homecoming shops15Game;
        bool shops15On,shops15Ready,shops15Open,shops15Logged,shops15Probe,shops15Probed;
        int shops15Near=-1,shops15Owned;
        Wallet shops15Wallet;
        int shops15Bank=>shops15Wallet.Bank;
        float shops15Sprint,shops15Calm,shops15Hour=99f,shops15Turn,shops15LastRentTime=float.NegativeInfinity,shops15TestClock=-1f;
        byte[] shops15Hair=new byte[4],shops15Coat=new byte[4],shops15Leg=new byte[4],shops15Band=new byte[4],shops15Pin=new byte[4];
        int shops15Paint=0,shops15Finish=1,shops15Glass,shops15Wheel,shops15Who=-1;
        bool shops15Painted,shops15Styled;
        Material shops15GlassCopy;
        readonly Material[] shops15PersonMats=new Material[24];
        int shops15PersonMatCount;
        string shops15CashText="$0",shops15CashLabel="",shops15StoredLabel="";
        readonly string[] shops15Line=new string[8];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Shops15Boot()
        {
            if(shops15Live!=null)return;
            bool probe=Valley.Probe("-shops15Probe");
            var go=new GameObject("Shops");
            DontDestroyOnLoad(go);
            shops15Live=go.AddComponent<Shops15Host>();
            shops15Live.shops15Probe=probe;
        }

        void Update()
        {
            if(shops15Game==null)
            {
                // Keep the game only once it has loaded: remembering it earlier would skip the start for good.
                var game=Homecoming.Game;
                if(game==null||!game.Shops15Ready||game.TownData==null)return;
                shops15Game=game;
                Shops15Start();
            }
#if AMHERST_TESTS
            if(shops15Probe&&!shops15Probed){shops15Probed=true;StartCoroutine(Shops15ProbePlay());return;}
#endif
            if(!shops15On||shops15Game==null)return;
            try{Shops15Tick();}
            catch(Exception e){Shops15Fail(e);}
        }

        void LateUpdate()
        {
            if(!shops15On||shops15Game==null)return;
            try
            {
                if(shops15Open)
                {
                    if(shops15Game.Shops15Page!=0)
                    {
                        shops15Game.Shops15Page=0;
                        Shops15Close();
                    }
                    else if(shops15Game.I3WindowTap(Cmd.Pause)||
                        (shops15Kind!=Shops15Places.Look&&shops15Game.I3WindowTap(Cmd.Interact)))Shops15Close();
                    else
                    {
                        if(store30Up)store30Menu.Sync();
                        else{Shops15Preview();i3Shop.Sync();}
                    }
                }
            }
            catch(Exception e){Shops15Fail(e);}
        }

        // An open menu sets the clean frame, whichever feature opened it.
        void Shops15Paint()
        {
            if(!shops15On||shops15Game==null||Valley.Page!=0||shops15Game.Shops15Clean||shops15Game.Shops15PhoneUp)return;
            try{Shops15DrawHud();}
            catch(Exception e){Shops15Fail(e);}
        }

        void OnDestroy()
        {
            Hud.Paint-=Shops15Paint;
            if(shops15Wallet!=null)shops15Wallet.Changed-=Shops15BalanceChanged;
            Shops15Close();
            Shops15Release();
            if(shops15Live==this)shops15Live=null;
        }

        void Shops15Start()
        {
            shops15On=!Valley.Failed("shops");
            if(!shops15On)return;
            Hud.Paint-=Shops15Paint;Hud.Paint+=Shops15Paint;
            Shops15EnsureLooks(Shops15TravelerCount());
            shops15Wallet=shops15Game.StreetWallet;
            Shops15Load();
            ReadCoat78();
            shops15Wallet.Changed+=Shops15BalanceChanged;
            Shops15BalanceChanged(0,null);
            shops15Who=shops15Game.Shops15Traveler;
            if(shops15Styled)Shops15ApplyLook(shops15Who);
            if(shops15Painted)Shops15ApplyCar();
            shops15Ready=true;
            if(!shops15Logged)
            {
                shops15Logged=true;
                Debug.Log("AMHERST shops ready: "+Shops15Places.Count+" places");
            }
        }

        void Shops15Tick()
        {
            float dt=Valley.Dt;
            if(shops15Sprint>0f)shops15Sprint=Mathf.Max(0f,shops15Sprint-dt);
            if(shops15Calm>0f)shops15Calm=Mathf.Max(0f,shops15Calm-dt);
            if(dt>0f&&shops15Sprint>0f)shops15Game.Shops15Sprint(dt);
            if(dt>0f&&shops15Calm>0f&&shops15Game.Shops15Searching)
                shops15Game.Shops15Hidden+=dt*.25f;       // the search clock runs a quarter faster (Police30.cs)
            Shops15Income();
            if(shops15Who!=shops15Game.Shops15Traveler)
            {
                shops15Who=shops15Game.Shops15Traveler;
                if(shops15Styled)Shops15ApplyLook(shops15Who);
            }
            if(coatSlot78!=shops15Game.GarageSlot78){
                ReadCoat78();
                if(shops15Painted)Shops15ApplyCar();
            }
            if(shops15Painted)Shops15KeepPaint();
            if(shops15Open)return;
            if(!Shops15CanHint()||Valley.Testing&&!shops15Probe&&!Pad16.Testing){shops15Near=-1;return;}
            bool hadHint=shops15Near>=0;
            shops15Near=Rooms19ShopFilter(Shops15Find());
            if(shops15Near<0){
                var g=shops15Game;
                if(!g.Shops15Walking&&g.I3MenuTap(Cmd.Interact)&&!Rooms19Host.WantsE&&!g.Events16MissionWantsE){
                    foreach(var p in Shops15Places.All){
                        if(p.kind==Shops15Places.Garage&&(p.park-g.Shops15Player).sqrMagnitude<Shops15CarReach*Shops15CarReach){
                            g.Hint132Notice(g.StreetInOtherCar||g.Shops15LoanCar?"Bring your own car for service":Homecoming.Hint132Stop);
                            break;
                        }
                        if((p.door-g.Shops15Player).sqrMagnitude<Shops15Reach*Shops15Reach){
                            g.Hint132Notice(Homecoming.Hint132Walk);break;
                        }
                    }
                }
                return;
            }
            if(shops15Game.QuestOn84){
                shops15Near=-1;
                if(shops15Game.I3MenuTap(Cmd.Interact))shops15Game.RefuseOdd84(Homecoming.LaneOdd84.Shop);
                return;
            }
            bool allowOpen=shops15Game.Shops15Walking||hadHint;
            if(allowOpen&&(!Valley.Testing||shops15Probe||Pad16.Testing)&&shops15Game.I3MenuTap(Cmd.Interact))Shops15Open(shops15Near);
        }

        internal static bool Coop29ReadStyle(int who,out int outfit,out int paint,out bool styled){
            outfit=paint=0;styled=false;var h=shops15Live;
            if(!h||!h.shops15Ready)return false;
            who=h.Shops15WhoIndex(who);
            styled=h.shops15Styled;
            Heat21Look(who,out outfit);
            paint=h.shops15Painted?h.shops15Game.spray78|(h.shops15Finish<<8)|(h.shops15Glass<<16)|(h.shops15Wheel<<24):0;
            return true;
        }
        internal static bool Pad16MenuUp=>shops15Live!=null&&(shops15Live.shops15Open||shops15Live.shops15Game!=null&&shops15Live.shops15Game.DealerUp78);
        internal static void Pad16CloseMenu(){
            if(shops15Live==null)return;
            if(shops15Live.shops15Game!=null&&shops15Live.shops15Game.DealerUp78)shops15Live.shops15Game.CloseDealer78();
            else shops15Live.Shops15Close();
        }

        bool Shops15CanHint()=>!shops15Open&&shops15Game!=null&&shops15Game.GarageSlot78>=0&&shops15Game.Shops15Page==0&&!shops15Game.Shops15Clean
            &&!shops15Game.Shops15PhoneUp&&!shops15Game.Shops15Aboard&&!shops15Game.Shops15Inspecting&&!shops15Game.Shops15PhoneOver
            &&!(shops15Game.Shops15Walking&&shops15Game.Shops15MissionWantsE);
        bool Shops15HintOn()=>Shops15CanHint()&&shops15Near>=0;

        internal int Shops15TravelerCount()=>shops15Game!=null?shops15Game.Shops15Travelers:shops15Hair.Length;

        void Shops15EnsureLooks(int count)
        {
            int want=Mathf.Max(3,count);
            if(shops15Hair.Length>=want)return;
            Array.Resize(ref shops15Hair,want);
            Array.Resize(ref shops15Coat,want);
            Array.Resize(ref shops15Leg,want);
            Array.Resize(ref shops15Band,want);
            Array.Resize(ref shops15Pin,want);
        }

        internal int Shops15WhoIndex(int who)
        {
            int n=Shops15TravelerCount();
            Shops15EnsureLooks(n);
            return Mathf.Clamp(who,0,n-1);
        }

        float Shops15RentClock()=>shops15TestClock>=0f?shops15TestClock:Valley.Time;

        // True on normal midnight rollover (23.9 -> 0.1) and forward evening-to-morning jumps across midnight,
        // false on the first frame (prev outside [0, 24)) and when set backward within the same day.
        internal static bool Shops15CrossedMidnight(float prev,float now)
        {
            if(prev<0f||prev>=24f||now<0f||now>=24f)return false;
            if(now>=prev)return false;
            if(prev-now>12f)return true;
            return prev>=16f&&now<10f;
        }

        // Only the host changes the shared hour. An earlier wake time means tomorrow.
        internal static bool Shops15SleepTo(float targetHour)
        {
            float to=Mathf.Repeat(targetHour,24f);
            float cur=Mathf.Repeat(Valley.Hour,24f);
            if(Mathf.Abs(cur-to)<.05f)return false;
            var game=Homecoming.Game;
            if(game!=null&&game.Shops15Guest)return false;
            if(to<cur&&game!=null){
                game.Sleep124Night();
                game.Sleep124Mission(to);
            }
            Valley.RequestHour(to,true);
            return true;
        }

        int sleep124Shops;
        void Shops15Income()
        {
            if(Rally21.SkyHeld)return;
            float hour=Valley.Hour;
            bool crossed=shops15Game.Sleep124Passed(ref sleep124Shops)||Shops15CrossedMidnight(shops15Hour,hour);
            shops15Hour=hour;
            if(crossed)Shops15PayRent();
        }

        bool Shops15PayRent()
        {
            if(shops15Game==null||shops15Hour<0f||shops15Hour>=24f)return false;
            float now=Shops15RentClock();
            if(now-shops15LastRentTime<Homecoming.Shops15RentGap)return false;
            int pay=0;
            for(int i=0;i<Shops15Places.All.Length;i++)
                if(Shops15Places.All[i].kind==Shops15Places.Home&&(shops15Owned&(1<<i))!=0)pay+=Shops15Places.All[i].income;
            if(pay<=0)return false;
            shops15LastRentTime=now;
            shops15Game.StreetPay(pay,"rent");
            Shops15Store();
            return true;
        }

        int Shops15Find()
        {
            var at=shops15Game.Shops15Player;
            if(shops15Game.Shops15Walking)
            {
                int best=-1;float bestD=Shops15Reach*Shops15Reach;
                for(int i=0;i<Shops15Places.All.Length;i++)
                {
                    float d=(Shops15Places.All[i].door-at).sqrMagnitude;
                    if(d<bestD){bestD=d;best=i;}
                }
                return best;
            }
            if(shops15Game.StreetInOtherCar||shops15Game.Shops15LoanCar)return -1;
            if(Mathf.Abs(shops15Game.Shops15Speed)>Homecoming.Shops15WalkPace)return -1;
            int carBest=-1;float carBestD=Shops15CarReach*Shops15CarReach;
            for(int i=0;i<Shops15Places.All.Length;i++)
            {
                if(Shops15Places.All[i].kind!=Shops15Places.Garage)continue;
                float d=(Shops15Places.All[i].park-at).sqrMagnitude;
                if(d<carBestD){carBestD=d;carBest=i;}
            }
            return carBest;
        }

        void Shops15Open(int index)
        {
            shops15Near=index;
            shops15Game.Window16Open(Shops15Close);
            shops15Open=true;
            shops15Turn=0f;
            Shops15MenuOpen(index);
            if(shops15Open&&!Homecoming.Rooms19Inside&&shops15Kind==Shops15Places.Garage)
                Homecoming.Fx76("garage",shops15Game.StandingPoint(Shops15Places.All[index].door,1));
            if(shops15Open&&shops15Kind==Shops15Places.Look)Shops15Preview();
        }

        internal void Shops15Close()
        {
            if(!shops15Open)return;
            shops15Open=false;rooms19Title=null;rooms19Barber=false;
            i3Shop.Close();
            Store30Close();
            if(shops15Game!=null)
            {
                shops15Game.ReleaseCamera();
                shops15Game.Window16Close();
            }
            Shops15Store();
        }

        void Shops15Preview()
        {
            if(shops15Game==null||Shops15Places.All[shops15Near].kind!=Shops15Places.Look)return;
            var body=shops15Game.Shops15Person();
            Vector3 aim=body!=null?body.position+Vector3.up*1.15f:shops15Game.StandingPoint(shops15Game.Shops15Player,1.15f);
            shops15Turn+=Valley.RealDt*.7f;
            var eye=aim+new Vector3(Mathf.Sin(shops15Turn)*2.3f,.35f,Mathf.Cos(shops15Turn)*2.3f);
            shops15Game.HoldCamera(eye,aim,38f);
        }

        void Shops15Release()
        {
            if(shops15GlassCopy)Destroy(shops15GlassCopy);
            shops15GlassCopy=null;
            for(int i=0;i<shops15PersonMatCount;i++)if(shops15PersonMats[i])Destroy(shops15PersonMats[i]);
            shops15PersonMatCount=0;
        }

        void Shops15Fail(Exception e)
        {
            shops15On=false;
            Shops15Close();
            Valley.Disable("shops",e.GetType().Name+": "+e.Message);
        }

        void Shops15BalanceChanged(int moved,string why)
        {
            shops15CashLabel="Cash  $"+shops15Wallet.Cash;
            shops15CashText="$"+shops15Bank;
            shops15StoredLabel="Stored  "+shops15CashText;
        }

        void Shops15Transfer(int amount,bool deposit)
        {
            if(!shops15Game.Street13CanBank){shops15Game.Shops15Tell("Bank unavailable");return;}
            int moved=deposit?shops15Wallet.Deposit(amount):shops15Wallet.Withdraw(amount);
            if(moved==0){
                shops15Game.Shops15Tell(deposit?(shops15Wallet.Cash==0?"No cash to store":"Bank full")
                    :(shops15Bank==0?"Nothing stored":"Wallet full"));
                return;
            }
            Homecoming.LifeFx82("fx.slot82",shops15Game.StandingPoint(shops15Game.Shops15Player,1),.23f);
            Shops15Store();
        }

        internal bool Shops15Pay(int dollars,string why,bool store=true)
        {
            if(dollars<=0)return false;
            if(!shops15Wallet.TrySpend(dollars,why)){shops15Game.Shops15Tell("Not enough cash");return false;}
            string cue=why switch{
                "repair" or "upgrade"=>"fx.wrench82","wheels"=>"fx.impact82",
                "respray"=>"fx.paint82","glass"=>"fx.glassfilm82",
                "car" or "home"=>"fx.receipt82",_=>"fx.coins"
            };
            Homecoming.LifeFx82(cue,shops15Game.StandingPoint(shops15Game.Shops15Player,1),.19f);
            if(store)Shops15Store();
            return true;
        }

        int coatSlot78=-1;
        void ReadCoat78(){
            coatSlot78=shops15Game.GarageSlot78;
            shops15Painted=false;shops15Game.spray78=0;
            shops15Paint=shops15Glass=shops15Wheel=0;shops15Finish=1;
            if(coatSlot78<0)return;
            foreach(var car in shops15Game.Upgrades20Cars)if(car.own==coatSlot78&&car.coat78!=0){
                shops15Game.spray78=Mathf.Min(car.coat78&255,Shops15Places.Paints);
                shops15Paint=Mathf.Max(0,shops15Game.spray78-1);
                shops15Finish=(car.coat78>>8)&3;shops15Glass=(car.coat78>>16)&3;
                shops15Wheel=((car.coat78>>24)&255)%Shops15Places.Cloth.Length;
                shops15Painted=true;
                return;
            }
        }
        void SaveCoat78(){
            if(coatSlot78<0)return;
            shops15Painted=true;
            shops15Game.Street13StageCash();
            shops15Game.Upgrades20Own(coatSlot78).coat78=shops15Game.spray78|(shops15Finish<<8)|(shops15Glass<<16)|(shops15Wheel<<24);
            shops15Game.Upgrades20Save();
        }
        void Shops15Load()
        {
            if(Homecoming.U4Save.Get(Shops15Key)==null)return;
            try
            {
                var bits=Homecoming.U4Save.Get(Shops15Key).Split('|');
                if(bits.Length<8)return;
                int.TryParse(bits[0],out int stored);
                int.TryParse(bits[1],out shops15Owned);
                int.TryParse(bits[2],out shops15Paint);
                int.TryParse(bits[3],out shops15Finish);
                int.TryParse(bits[4],out shops15Glass);
                int.TryParse(bits[5],out shops15Wheel);
                Shops15ReadLooks(bits[6]);
                shops15Wallet.RestoreBank(stored);
                shops15Paint=Mathf.Clamp(shops15Paint,0,Shops15Places.Paints-1);
                shops15Finish=Mathf.Clamp(shops15Finish,0,2);
                shops15Glass=Mathf.Clamp(shops15Glass,0,3);
                shops15Wheel=Mathf.Clamp(shops15Wheel,0,Shops15Places.Cloth.Length-1);
                shops15Painted=bits.Length>7&&bits[7]=="2";
                shops15Styled=true;
            }
            catch(Exception e){Debug.LogWarning("AMHERST shops save unreadable: "+e.Message);}
        }

        internal void Shops15ReadLooks(string packed)
        {
            if(string.IsNullOrEmpty(packed))return;
            var p=packed.Split(',');
            int saved=Mathf.Min(16,p.Length/5);
            Shops15EnsureLooks(Mathf.Max(Shops15TravelerCount(),saved));
            for(int i=0;i<shops15Hair.Length;i++)
            {
                shops15Hair[i]=shops15Coat[i]=shops15Leg[i]=shops15Band[i]=shops15Pin[i]=0;
                int o=i*5;
                if(o+4>=p.Length)continue;
                byte.TryParse(p[o],out shops15Hair[i]);
                byte.TryParse(p[o+1],out shops15Coat[i]);
                byte.TryParse(p[o+2],out shops15Leg[i]);
                byte.TryParse(p[o+3],out shops15Band[i]);
                byte.TryParse(p[o+4],out shops15Pin[i]);
            }
        }

        internal string Shops15PackLooks()
        {
            int n=Mathf.Max(Shops15TravelerCount(),shops15Hair.Length);
            Shops15EnsureLooks(n);
            var sb=new System.Text.StringBuilder(n*16);
            for(int i=0;i<n;i++)
            {
                if(i>0)sb.Append(',');
                sb.Append(shops15Hair[i]).Append(',')
                  .Append(shops15Coat[i]).Append(',')
                  .Append(shops15Leg[i]).Append(',')
                  .Append(shops15Band[i]).Append(',')
                  .Append(shops15Pin[i]);
            }
            return sb.ToString();
        }

        void Shops15Store()
        {
            if(!shops15Ready)return;
            var look=Shops15PackLooks();
            shops15Game.Street13StageCash();
            Homecoming.U4Save.Set(Shops15Key,shops15Bank+"|"+shops15Owned+"|"+Mathf.Max(0,shops15Game.spray78-1)+"|"+shops15Finish+"|"+shops15Glass+"|"+shops15Wheel+"|"+look+"|"+(shops15Painted?"2":"1"));
            Homecoming.U4Save.Flush();
        }

#if AMHERST_TESTS
        System.Collections.IEnumerator Shops15ProbePlay()
        {
            int fails=0;
            void Line(bool pass,string what,int a,int b)
            {
                if(pass)Debug.Log("PROBE PASS "+what);
                else{fails++;Debug.Log("PROBE FAIL "+what+" "+a+" "+b);}
            }
            int food=0,look=0,garage=0,home=0,bank=0;
            for(int i=0;i<Shops15Places.All.Length;i++)
            {
                byte k=Shops15Places.All[i].kind;
                if(k==Shops15Places.Food)food++;
                else if(k==Shops15Places.Look)look++;
                else if(k==Shops15Places.Garage)garage++;
                else if(k==Shops15Places.Home)home++;
                else if(k==Shops15Places.Bank)bank++;
            }
            bool places=Shops15Places.Shops15PriceOk()&&food==8&&look==3&&garage==4&&home==4&&bank==6;
            Line(places,"places",food,bank);
            bool doors=true;
            for(int i=0;i<Shops15Places.All.Length;i++)
            {
                var d=Shops15Places.All[i].door;
                if(float.IsNaN(d.x+d.y)||d.sqrMagnitude<.01f)doors=false;
            }
            var book=Shops15Places.All[0].door;
            doors&=Mathf.Abs(book.x+374.7f)<.01f&&Mathf.Abs(book.y-1580.4f)<.01f;
            Line(doors,"doors",(int)book.x,(int)book.y);
            bool prices=Shops15Places.FoodPrice[0]==3&&Shops15Places.FoodPrice[Shops15Places.FoodPrice.Length-1]==24&&Shops15Places.All[14].price==2500&&Shops15Places.All[17].price==45000;
            Line(prices,"prices",Shops15Places.FoodPrice[0],Shops15Places.All[17].price);
            bool cash=shops15Game!=null&&shops15Game.StreetCash>=0;
            Line(cash,"cash",shops15Game!=null?shops15Game.StreetCash:-1,shops15Bank);

            if(shops15Game!=null)shops15Game.StreetPay(60000,"probe");
            yield return Shops15ProbeRent(Line);
            Shops15ProbeCandido(Line);
            Shops15ProbeLookRows(Line);
            yield return Shops15ProbeCouchDoor(Line);
            yield return Shops15ProbeCarGarage(Line);
            yield return Shops15ProbeVisit(Shops15Places.Food,"food",Line);
            yield return Shops15ProbeVisit(Shops15Places.Garage,"garage",Line);
            yield return Shops15ProbeVisit(Shops15Places.Look,"barber",Line);
            yield return Shops15ProbeVisit(Shops15Places.Home,"home",Line);
            yield return Shops15ProbeVisit(Shops15Places.Bank,"cash machine",Line);
            Line(fails==0,"shops15",fails,0);
            Application.Quit();
        }

        System.Collections.IEnumerator Shops15ProbeRent(System.Action<bool,string,int,int> line)
        {
            if(shops15Game==null){line(false,"rent game",0,0);yield break;}
            int ownedWas=shops15Owned;
            float hourWas=Valley.Hour,lastRentWas=shops15LastRentTime;
            // Hobart house (index 16) pays $40 daily rent.
            const int homeIdx=16;
            int expect=Shops15Places.All[homeIdx].income;
            float gap=Homecoming.Shops15RentGap;
            line(Mathf.Abs(gap-300f)<1f,"rent gate 300s",(int)gap,300);

            shops15Owned=1<<homeIdx;
            shops15TestClock=0f;
            shops15LastRentTime=float.NegativeInfinity;

            System.Collections.IEnumerator SetHour(float h)
            {
                Valley.RequestHour(h,true);
                for(int k=0;k<3;k++)yield return null;
            }
            void OpenGate(){shops15TestClock+=gap+1f;}

            // First frame after loading must never pay even at 00:03.
            yield return SetHour(.05f);
            shops15Hour=99f;
            shops15LastRentTime=float.NegativeInfinity;
            int c0=shops15Game.StreetCash;
            for(int k=0;k<4;k++)yield return null;
            int first=shops15Game.StreetCash-c0;
            line(first==0,"rent first frame",first,0);

            // Normal midnight rollover through the real frame order (Shops15 -> Homecoming/Missions -> DayCycle).
            yield return SetHour(23.95f);
            OpenGate();
            c0=shops15Game.StreetCash;
            Valley.RequestHour(.05f,true);
            for(int k=0;k<5;k++)yield return null;
            int roll=shops15Game.StreetCash-c0;
            line(roll==expect,"rent midnight rollover",roll,expect);

            // Sleep 22 to 8 through the shop SLEEP handler: pays once and closes the shop window.
            yield return SetHour(22f);
            OpenGate();
            Shops15Open(homeIdx);
            shops15HourPick=8;
            c0=shops15Game.StreetCash;
            Shops15DoSleep();
            bool closedAfterSleep=!shops15Open;
            for(int k=0;k<5;k++)yield return null;
            int sleep22to8=shops15Game.StreetCash-c0;
            line(closedAfterSleep&&sleep22to8==expect,"rent sleep 22 to 8",sleep22to8,closedAfterSleep?expect:-1);

            // Sleep 23:40 to 0:00: pays once even though the clock wraps next frame.
            yield return SetHour(23f+40f/60f);
            OpenGate();
            c0=shops15Game.StreetCash;
            Shops15SleepTo(0f);
            for(int k=0;k<5;k++)yield return null;
            int sleep2340=shops15Game.StreetCash-c0;
            line(sleep2340==expect,"rent sleep 23:40 to 0:00",sleep2340,expect);

            // Sleep 14 to 7 (also matches Homes16 daytime-to-morning sleep).
            yield return SetHour(14f);
            OpenGate();
            c0=shops15Game.StreetCash;
            Shops15SleepTo(7f);
            for(int k=0;k<5;k++)yield return null;
            int sleep14to7=shops15Game.StreetCash-c0;
            line(sleep14to7==expect,"rent sleep 14 to 7",sleep14to7,expect);

            // T key from night to morning: pays once, and a second T lap before the gate opens pays nothing.
            yield return SetHour(22.5f);
            OpenGate();
            c0=shops15Game.StreetCash;
            if(shops15Game.Shops15Testing)
            {
                shops15Game.Shops15CastClear();
                shops15Game.Shops15CastTap(Key.T);
                yield return null;
                shops15Game.Shops15CastClear();
            }
            else shops15Game.Shops15PressT();
            float tWait=Time.realtimeSinceStartup;
            while(shops15Game.Shops15HourBlending&&Time.realtimeSinceStartup-tWait<8f)yield return null;
            for(int k=0;k<4;k++)yield return null;
            int paidT1=shops15Game.StreetCash-c0;

            yield return SetHour(22.5f);
            int cT2=shops15Game.StreetCash;
            if(shops15Game.Shops15Testing)
            {
                shops15Game.Shops15CastClear();
                shops15Game.Shops15CastTap(Key.T);
                yield return null;
                shops15Game.Shops15CastClear();
            }
            else shops15Game.Shops15PressT();
            tWait=Time.realtimeSinceStartup;
            while(shops15Game.Shops15HourBlending&&Time.realtimeSinceStartup-tWait<8f)yield return null;
            for(int k=0;k<4;k++)yield return null;
            int paidT2=shops15Game.StreetCash-cT2;
            line(paidT1==expect&&paidT2==0,"rent T night to morning",paidT1,paidT2);

            // Sleep at 20 to 18, then the real midnight 720 s later: two payments.
            yield return SetHour(20f);
            OpenGate();
            c0=shops15Game.StreetCash;
            Shops15SleepTo(18f);
            for(int k=0;k<5;k++)yield return null;
            int sleep20to18=shops15Game.StreetCash-c0;
            yield return SetHour(23.95f);
            shops15TestClock+=720f;
            Valley.RequestHour(.05f,true);
            for(int k=0;k<5;k++)yield return null;
            int sleepThenMidnight=shops15Game.StreetCash-c0;
            line(sleep20to18==expect&&sleepThenMidnight==expect*2,"rent sleep 20 to 18 then midnight 720s",sleepThenMidnight,expect*2);

            // Ten SLEEP clicks in a row: only the first pays.
            yield return SetHour(22f);
            OpenGate();
            c0=shops15Game.StreetCash;
            for(int k=0;k<10;k++){Shops15SleepTo(21f-k);yield return null;}
            for(int k=0;k<4;k++)yield return null;
            int tenClicks=shops15Game.StreetCash-c0;
            line(tenClicks==expect,"rent ten sleep clicks",tenClicks,expect);

            // Picking the hour it already is counts as no sleep even with the gate open.
            yield return SetHour(8f);
            OpenGate();
            c0=shops15Game.StreetCash;
            bool sameSlept=Shops15SleepTo(8f);
            for(int k=0;k<4;k++)yield return null;
            int samePaid=shops15Game.StreetCash-c0;
            line(!sameSlept&&samePaid==0,"rent same hour no sleep",samePaid,sameSlept?1:0);

            // Backward jumps within the same day never pay even with the gate open.
            int back=0;
            float[] bFrom={16f,23f,14f,2f,18f};
            float[] bTo={12.5f,22f,8f,0f,12f};
            for(int k=0;k<bFrom.Length;k++)
            {
                yield return SetHour(bFrom[k]);
                OpenGate();
                c0=shops15Game.StreetCash;
                Valley.RequestHour(bTo[k],true);
                for(int f=0;f<4;f++)yield return null;
                back+=shops15Game.StreetCash-c0;
            }
            line(back==0,"rent backward never pays",back,0);

            shops15Owned=ownedWas;
            shops15TestClock=-1f;
            shops15LastRentTime=lastRentWas;
            yield return SetHour(hourWas);
        }

        void Shops15ProbeCandido(System.Action<bool,string,int,int> line)
        {
            string saved=Shops15PackLooks();
            int count=Shops15TravelerCount();
            bool capOk=shops15Hair.Length>=count&&Shops15WhoIndex(count-1)==count-1;
            Shops15ReadLooks("1,2,3,4,1,2,3,4,5,0,3,4,5,6,1");
            bool threeOk=shops15Hair[0]==1&&shops15Pin[2]==1&&(shops15Hair.Length<4||shops15Hair[3]==0);
            Shops15ReadLooks("1,2,3,4,1,2,3,4,5,0,3,4,5,6,1,4,5,6,7,1");
            string repacked=Shops15PackLooks();
            bool fourOk=shops15Hair.Length>=4&&shops15Hair[3]==4&&shops15Coat[3]==5&&shops15Leg[3]==6&&shops15Band[3]==7&&shops15Pin[3]==1
                &&repacked.IndexOf(",4,5,6,7,1",StringComparison.Ordinal)>=0;
            int s2Before=Skills16LookState(2),s3Before=Skills16LookState(3);
            bool styleOk=true;
            if(count>=4)
            {
                Shops15LookAdvance(3,0,false);
                styleOk=Skills16LookState(3)!=s3Before&&Skills16LookState(2)==s2Before;
            }
            line(capOk&&threeOk&&fourOk&&styleOk,"candido looks and saves",count,styleOk?shops15Hair.Length:-1);
            Shops15ReadLooks(saved);
        }

        System.Collections.IEnumerator Shops15ProbeCouchDoor(System.Action<bool,string,int,int> line)
        {
            if(shops15Game==null||!shops15Game.Shops15PrepCouch(out int couchIdx,out var timesSaved,out bool openSaved,out int declinedSaved))
            {
                line(false,"hobart couch mission E",shops15Game!=null?shops15Game.Shops15CouchIndex:-1,0);
                yield break;
            }
            // A job offered by phone is answered with 1 and 2: with one on screen, E still opens the shop at the door.
            int counter=Shops15ProbePlace63(Shops15Places.Food);
            if(counter<0)line(false,"street counter for phone offer",counter,0);
            else if(shops15Game.Shops15Testing)
            {
                shops15Game.Teleport(Shops15Places.All[counter].door,0f);
                shops15Game.Shops15OnFoot();
                for(int k=0;k<3;k++)yield return null;
                shops15Game.Shops15MissionOffer=couchIdx;
                shops15Game.Shops15CastClear();
                shops15Game.Shops15CastTap(Actions.Legacy(Cmd.Interact));
                yield return null;
                shops15Game.Shops15CastClear();
                yield return null;
                line(shops15Open&&shops15Near==counter,"a phone offer leaves E to the shop",shops15Open?shops15Near:-1,counter);
                Shops15Close();
                shops15Game.Shops15MissionOffer=-1;shops15Game.Shops15MissionDeclined=-1;
                yield return null;
            }
            // Stand on foot at Hobart house door (index 16), which is also the couch mission start (hobart_walk).
            var door=Shops15Places.All[16].door;
            shops15Game.Teleport(door,0f);
            shops15Game.Shops15OnFoot();
            yield return null;
            shops15Game.Shops15OnFoot();
            yield return null;
            yield return null;
            bool wantsE=shops15Game.Shops15MissionWantsE;
            bool hintSuppressed=!Shops15HintOn()&&shops15Near<0;
            bool missionOffered=false,shopStayedClosed=true;
            if(shops15Game.Shops15Testing)
            {
                shops15Game.Shops15CastClear();
                shops15Game.Shops15CastTap(Key.E);
                yield return null;
                shops15Game.Shops15CastClear();
                yield return null;
                shopStayedClosed=!shops15Open;
                missionOffered=shops15Game.Shops15MissionOffer==couchIdx;
            }
            else missionOffered=wantsE;
            line(wantsE&&hintSuppressed&&shopStayedClosed&&missionOffered,"hobart couch mission wins E",
                (wantsE?1:0)|(hintSuppressed?2:0)|(shopStayedClosed?4:0)|(missionOffered?8:0),15);

            // Decline the couch offer: the shop hint appears and E opens the Hobart house without re-offering.
            if(shops15Game.Shops15Testing)
            {
                shops15Game.Shops15CastClear();
                shops15Game.Shops15CastTap(Key.Digit2);
                yield return null;
                shops15Game.Shops15CastClear();
                yield return null;
            }
            else
            {
                shops15Game.Shops15MissionDeclined=couchIdx;
                shops15Game.Shops15MissionOffer=-1;
                yield return null;
            }
            bool declined=shops15Game.Shops15MissionOffer<0&&shops15Game.Shops15MissionDeclined==couchIdx;
            bool shopHintAfterDecline=Shops15HintOn()&&shops15Near==16;
            bool houseOpened=false,noMissionSameFrame=false;
            if(shops15Game.Shops15Testing)
            {
                shops15Game.Shops15CastClear();
                shops15Game.Shops15CastTap(Key.E);
                yield return null;
                shops15Game.Shops15CastClear();
                yield return null;
                houseOpened=shops15Open&&shops15Near==16;
                noMissionSameFrame=shops15Game.Shops15MissionOffer<0;
            }
            else
            {
                if(shopHintAfterDecline)Shops15Open(16);
                houseOpened=shops15Open&&shops15Near==16;
                noMissionSameFrame=shops15Game.Shops15MissionOffer<0;
            }
            Shops15Close();
            yield return null;

            // Walk 10 m away and back: the decline is forgotten and E offers the couch again.
            shops15Game.Teleport(door+new Vector2(0f,10f),0f);
            shops15Game.Shops15OnFoot();
            yield return null;
            yield return null;
            bool declineForgotten=shops15Game.Shops15MissionDeclined<0;
            shops15Game.Teleport(door,0f);
            shops15Game.Shops15OnFoot();
            yield return null;
            shops15Game.Shops15OnFoot();
            yield return null;
            yield return null;
            bool shopSuppressedAgain=!Shops15HintOn()&&shops15Near<0;
            bool reoffered=false;
            if(shops15Game.Shops15Testing)
            {
                shops15Game.Shops15CastClear();
                shops15Game.Shops15CastTap(Key.E);
                yield return null;
                shops15Game.Shops15CastClear();
                yield return null;
                reoffered=!shops15Open&&shops15Game.Shops15MissionOffer==couchIdx;
            }
            else reoffered=shops15Game.Shops15MissionWantsE;
            int mask=(declined?1:0)|(shopHintAfterDecline?2:0)|(houseOpened?4:0)|(noMissionSameFrame?8:0)
                |(declineForgotten?16:0)|(shopSuppressedAgain?32:0)|(reoffered?64:0);
            line(mask==127,"hobart decline opens house and walk away resets",mask,127);

            Shops15Close();
            shops15Game.Shops15RestoreCouch(couchIdx,timesSaved,openSaved,declinedSaved);
        }

        void Shops15ProbeLookRows(System.Action<bool,string,int,int> line)
        {
            string saved=Shops15PackLooks();
            Shops15EnsureLooks(Shops15TravelerCount());
            shops15Hair[0]=shops15Coat[0]=shops15Leg[0]=shops15Band[0]=shops15Pin[0]=0;
            bool countsOk=Shops15Places.LookName.Length==5&&Shops15Places.LookPrice.Length==5;
            int seen=0;bool distinct=true;
            for(int r=0;r<Shops15Places.LookName.Length;r++)
            {
                byte h0=shops15Hair[0],c0=shops15Coat[0],l0=shops15Leg[0],b0=shops15Band[0],p0=shops15Pin[0];
                bool stepped=Shops15LookAdvance(0,r,false);
                int hit=0;
                if(shops15Hair[0]!=h0)hit|=1;
                if(shops15Coat[0]!=c0)hit|=2;
                if(shops15Leg[0]!=l0)hit|=4;
                if(shops15Band[0]!=b0)hit|=8;
                if(shops15Pin[0]!=p0)hit|=16;
                if(!stepped||hit==0||(hit&(hit-1))!=0||(seen&hit)!=0)distinct=false;
                seen|=hit;
            }
            line(countsOk&&distinct&&seen==31,"barber distinct rows",seen,Shops15Places.LookName.Length);
            Shops15ReadLooks(saved);
        }

        System.Collections.IEnumerator Shops15ProbeCarGarage(System.Action<bool,string,int,int> line)
        {
            if(shops15Game==null){line(false,"garage car game",0,0);yield break;}
            int g=-1;
            for(int i=0;i<Shops15Places.All.Length;i++)if(Shops15Places.All[i].kind==Shops15Places.Garage){g=i;break;}
            var park=Shops15Places.All[g].park;
            shops15Game.Shops15InCar(park,0f);
            shops15Near=-1;
            yield return null;
            bool hintReady=!shops15Game.Shops15Walking&&shops15Near==g&&Shops15HintOn();
            bool openedInCar=hintReady,noHorn=true;
            if(shops15Game.Shops15Testing)
            {
                shops15Game.Shops15HornWait=0f;
                shops15Game.Shops15CastClear();
                shops15Game.Shops15CastTap(Key.E);
                yield return null;
                shops15Game.Shops15CastClear();
                openedInCar=hintReady&&shops15Open&&shops15Near==g;
                noHorn=shops15Game.Shops15HornWait<=0f;
            }
            else if(hintReady){Shops15Open(g);openedInCar=shops15Open&&shops15Near==g;}
            line(openedInCar&&noHorn,"garage from car wins E",openedInCar?1:0,noHorn?1:0);
            Shops15Close();

            // Taken car must not open a drive-up garage.
            shops15Game.Shops15InCar(park,0f);
            shops15Game.Shops15SetTakenCar(true);
            shops15Near=-1;
            yield return null;
            bool takenBlocked=shops15Near<0&&!Shops15HintOn();
            if(shops15Game.Shops15Testing)
            {
                shops15Game.Shops15CastClear();
                shops15Game.Shops15CastTap(Key.E);
                yield return null;
                shops15Game.Shops15CastClear();
                takenBlocked&=!shops15Open;
            }
            shops15Game.Shops15SetTakenCar(false);
            line(takenBlocked,"garage blocked in taken car",takenBlocked?1:0,0);

            // Vehicle borrowed in a mission must not open a drive-up garage.
            shops15Game.Shops15GetLoanState(out int loanActorWas,out bool lentWas);
            shops15Game.Shops15InCar(park,0f);
            shops15Game.Shops15SetLoanState(0,true);
            shops15Near=-1;
            yield return null;
            bool loanBlocked=shops15Near<0&&!Shops15HintOn();
            if(shops15Game.Shops15Testing)
            {
                shops15Game.Shops15CastClear();
                shops15Game.Shops15CastTap(Key.E);
                yield return null;
                shops15Game.Shops15CastClear();
                loanBlocked&=!shops15Open;
            }
            shops15Game.Shops15SetLoanState(loanActorWas,lentWas);
            bool loanRestored=Shops15Find()==g;
            line(loanBlocked&&loanRestored,"garage blocked in borrowed mission car",loanBlocked?1:0,loanRestored?1:0);

            shops15Game.Shops15InCar(park,Homecoming.Shops15WalkPace+2f);
            bool fastBlocked=Shops15Find()<0;
            shops15Game.Shops15InCar(park+new Vector2(Shops15CarReach+2f,0f),0f);
            shops15Near=-1;
            yield return null;
            bool farBlocked=shops15Near<0;
            bool hornAllowed=!shops15Open;
            if(shops15Game.Shops15Testing)
            {
                shops15Game.Shops15HornWait=0f;
                shops15Game.Shops15CastTap(Key.E);
                yield return null;
                shops15Game.Shops15CastClear();
                hornAllowed=!shops15Open&&(!shops15Game.Shops15Rag10On||shops15Game.Shops15HornWait>0f);
            }
            line(fastBlocked&&farBlocked&&hornAllowed,"garage off-hint leaves E to horn",fastBlocked?1:0,hornAllowed?1:0);

            bool othersFootOnly=true;
            byte[] footKinds={Shops15Places.Food,Shops15Places.Look,Shops15Places.Home,Shops15Places.Bank};
            for(int k=0;k<footKinds.Length&&othersFootOnly;k++)
            {
                int idx=-1;
                for(int i=0;i<Shops15Places.All.Length;i++)if(Shops15Places.All[i].kind==footKinds[k]){idx=i;break;}
                if(idx<0)continue;
                shops15Game.Shops15InCar(Shops15Places.All[idx].door,0f);
                if(Shops15Find()>=0){othersFootOnly=false;break;}
                shops15Game.Shops15InCar(Shops15Places.All[idx].park,0f);
                if(Shops15Find()>=0){othersFootOnly=false;break;}
            }
            line(othersFootOnly,"non-garage stays on foot",othersFootOnly?1:0,0);
        }

        static int Shops15ProbePlace63(byte kind)
        {
            // At an open bookstore, Interact enters the room instead of opening a street counter.
            for(int i=0;i<Shops15Places.All.Length;i++)
                if(Shops15Places.All[i].kind==kind&&(kind!=Shops15Places.Food||!Rooms19Host.LeadsIn(i)))return i;
            return -1;
        }
        System.Collections.IEnumerator Shops15ProbeVisit(byte kind,string tag,System.Action<bool,string,int,int> line)
        {
            float limit=24f,began=Time.time;
            int index=Shops15ProbePlace63(kind);
            line(index>=0,tag+" place",index,0);
            if(index<0||shops15Game==null)yield break;
            var door=Shops15Places.All[index].door;
            shops15Game.Teleport(door,0);
            shops15Game.Shops15OnFoot();
            yield return null;
            shops15Game.Shops15OnFoot();
            float walk=Time.time;
            while((shops15Game.Shops15Player-door).sqrMagnitude>2.2f*2.2f&&Time.time-walk<8f)
            {
                var p=shops15Game.Shops15Player;
                var step=Vector2.MoveTowards(p,door,1.4f);
                shops15Game.Teleport(step,0);
                shops15Game.Shops15OnFoot();
                yield return null;
            }
            line(shops15Game.Shops15Walking&&(shops15Game.Shops15Player-door).sqrMagnitude<Shops15Reach*Shops15Reach,tag+" walk",(int)Vector2.Distance(shops15Game.Shops15Player,door),(int)(Time.time-began));
            shops15Near=Shops15Find();
            if(shops15Game.Shops15Testing)
            {
                shops15Game.Shops15CastClear();
                shops15Game.Shops15CastTap(Actions.Legacy(Cmd.Interact));
                yield return null;
                shops15Game.Shops15CastClear();
                yield return null;
            }
            if(!shops15Open&&shops15Near==index)Shops15Open(index);
            line(shops15Open&&shops15Near==index,tag+" E",shops15Open?1:0,index);
            if(!shops15Open)yield break;
            int cash0=shops15Game.StreetCash;
            float health0=shops15Game.Shops15Health;
            int paint0=shops15Paint,owned0=shops15Owned,bank0=shops15Bank;
            byte hair0=shops15Hair[Shops15WhoIndex(shops15Game.Shops15Traveler)];
            if(kind==Shops15Places.Food)
            {
                int place=0;for(int i=0;i<index;i++)if(Shops15Places.All[i].kind==Shops15Places.Food)place++;
                int slot=Shops15Places.Shops15FoodSlot(place,0);
                shops15Game.Shops15Health=Mathf.Min(shops15Game.Shops15Health,70f);
                health0=shops15Game.Shops15Health;
                i3Shop.ProbeSubmit("meal-0");
                line(shops15Game.StreetCash==cash0-Shops15Places.FoodPrice[slot]&&shops15Game.Shops15Health>health0,tag+" buy",shops15Game.StreetCash, (int)shops15Game.Shops15Health);
            }
            else if(kind==Shops15Places.Garage)
            {
                i3Shop.ProbeSubmit("paint-"+((paint0+1)%Shops15Places.Paints));
                i3Shop.ProbeSubmit("respray");
                line(shops15Painted&&shops15Paint!=paint0&&shops15Game.StreetCash==cash0-Shops15Places.ResprayPrice,tag+" paint",shops15Paint,shops15Game.StreetCash);
            }
            else if(kind==Shops15Places.Look)
            {
                int who=Shops15WhoIndex(shops15Game.Shops15Traveler);
                int row=Look124Outfits()>0?1:0;
                byte coat=shops15Coat[who];
                i3Shop.ProbeSubmit("look-"+row);
                bool changed=row==1?shops15Coat[who]!=coat:shops15Hair[who]!=hair0;
                line(changed&&shops15Game.StreetCash==cash0-LookPrice57(row),tag+" buy",row,shops15Game.StreetCash);
            }
            else if(kind==Shops15Places.Home)
            {
                int price=Shops15Places.All[index].price;
                if((shops15Owned&(1<<index))==0)i3Shop.ProbeSubmit("buy-home");
                line((shops15Owned&(1<<index))!=0&&(owned0==shops15Owned||shops15Game.StreetCash==cash0-price),tag+" saved home",shops15Owned,shops15Game.StreetCash);
            }
            else
            {
                int n=Mathf.Min(20,shops15Game.StreetCash);
                i3Shop.ProbeSubmit("store");
                line(shops15Bank==bank0+n&&shops15Game.StreetCash==cash0-n,tag+" cash",shops15Game.StreetCash,shops15Bank);
                if(Valley.Testing){
                    bool Current()=>shops15Game.Shops15ProbeBalances()&&shops15CashLabel=="Cash  $"+shops15Game.StreetCash
                        &&shops15StoredLabel=="Stored  $"+shops15Bank;
                    line(Current(),tag+" deposit saved and displayed",shops15Game.StreetCash,shops15Bank);
                    Shops15Transfer(n,false);
                    line(shops15Bank==bank0&&shops15Game.StreetCash==cash0&&Current(),tag+" withdrawal saved and displayed",shops15Game.StreetCash,shops15Bank);
                    Shops15Transfer(int.MaxValue,true);
                    line(shops15Bank==bank0+cash0&&shops15Game.StreetCash==0&&Current(),tag+" store all",shops15Game.StreetCash,shops15Bank);
                    Shops15Transfer(cash0,false);
                }
            }
            i3Shop.ProbeSubmit("close");
            line(Time.time-began<limit,tag+" time",(int)((Time.time-began)*10),(int)(limit*10));
        }
#endif
    }
}
