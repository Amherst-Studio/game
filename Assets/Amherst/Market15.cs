using System;
using System.Globalization;
using UnityEngine;

namespace Amherst
{
    // Valley exchange: invented companies, game cash only, no network.
    // Starts itself. Probe: -market15Probe.
    [DefaultExecutionOrder(90)]
    public sealed class Market15Host:MonoBehaviour
    {
        public const int Market15Count=16,Market15Sectors=6,Market15NewsCap=24,Market15HeadlineN=48;
        public const int Market15DayN=288,Market15WeekN=336,Market15MonthN=360;
        public const float Market15Step=10f,Market15Spread=.003f,Market15Fee=.005f;
        internal const string Market15SaveKey="amherst.market.v1";
        const int Market15CatchCap=32;
        static Market15Host market15Live;

        public static Market15Host Live=>market15Live;
        internal static void Coop28ForgetHour(){if(market15Live!=null)market15Live.market15HaveHour=false;}

        public readonly string[] Market15Symbol={
            "HBRK","NSHD","BAYR","IRON","WARD","LAMP","TRAC","HAUL",
            "KETL","LOAF","ORCH","PIER","QUAR","FERN","MILL","VALE"};
        public readonly string[] Market15Name={
            "Harbrook Mutual","Northshade Cover","Baywell Repair","Ironwell Parts",
            "Wardline Watch","Latchlamp Guard","Trackmill Tyres","Haulhail Rides",
            "Kettle Row","Loaf and Ladle","Orchard Bell","Pierglass Works",
            "Quarry Hill","Fernbank Paper","Millrace Power","Valebrook Lending"};
        public readonly string[] Market15About={
            "Town insurance for homes and hired cars.",
            "Cover for shops along the river streets.",
            "Body shop and glass for dented panels.",
            "Axles, lamps and used panels by the mill.",
            "Night watch and alarm boxes for shops.",
            "Door locks, cameras and a desk that answers.",
            "Tyres and wheels for valley roads.",
            "Hired cars that wait at the kerb.",
            "Soup, bread and a long counter downtown.",
            "Loaves for the morning walk to work.",
            "Milk and butter from the east orchards.",
            "Window glass cut for houses and shops.",
            "Stone and gravel from the north pit.",
            "Paper and bags for the town printers.",
            "Power for lamps, mills and the night buses.",
            "Small loans for shops and first houses."};
        public readonly string[] Market15SectorName={"Insurance","Repair","Security","Motors","Food","Works"};
        public readonly byte[] Market15Sector={0,0,1,1,2,2,3,3,4,4,4,5,5,5,5,5};
        public readonly float[] Market15Base={86,42,28,54,118,33,47,19,22,14,9,210,64,38,155,312};
        public readonly float[] Market15Vol={.018f,.022f,.028f,.024f,.020f,.026f,.030f,.034f,.022f,.020f,.025f,.016f,.021f,.023f,.015f,.014f};
        public readonly float[] Market15SecSens={.70f,.62f,.80f,.74f,.78f,.72f,.84f,.88f,.70f,.66f,.68f,.55f,.60f,.58f,.50f,.64f};
        public readonly float[] Market15MktSens={.55f,.50f,.48f,.46f,.52f,.44f,.60f,.58f,.42f,.40f,.38f,.62f,.50f,.48f,.70f,.74f};
        public readonly float[] Market15Drift={.00004f,.00003f,.00005f,.00004f,.00003f,.00004f,.00006f,.00005f,.00004f,.00003f,.00003f,.00002f,.00003f,.00003f,.00002f,.00002f};
        public readonly float[] Market15Div={.12f,0,0,0,0,0,.08f,0,.06f,0,0,0,0,0,.18f,0};

        public readonly float[] market15Price=new float[Market15Count];
        public readonly float[] market15Open=new float[Market15Count];
        public readonly float[] market15Prev=new float[Market15Count];
        public readonly int[] market15Shares=new int[Market15Count];
        public readonly float[] market15Avg=new float[Market15Count];
        public readonly byte[] market15LimSide=new byte[Market15Count];
        public readonly int[] market15LimShares=new int[Market15Count];
        public readonly float[] market15LimPrice=new float[Market15Count];
        readonly bool[] market15LimTold=new bool[Market15Count];
        public readonly float[] market15Day=new float[Market15Count*Market15DayN];
        public readonly float[] market15Week=new float[Market15Count*Market15WeekN];
        public readonly float[] market15Month=new float[Market15Count*Market15MonthN];
        public readonly int[] market15DayHead=new int[Market15Count];
        public readonly int[] market15WeekHead=new int[Market15Count];
        public readonly int[] market15MonthHead=new int[Market15Count];
        public readonly int[] market15DayFill=new int[Market15Count];
        public readonly int[] market15WeekFill=new int[Market15Count];
        public readonly int[] market15MonthFill=new int[Market15Count];
        public readonly string[] market15NewsHead=new string[Market15NewsCap];
        public readonly sbyte[] market15NewsCo=new sbyte[Market15NewsCap];
        public readonly sbyte[] market15NewsSec=new sbyte[Market15NewsCap];
        public readonly float[] market15NewsShock=new float[Market15NewsCap];
        public readonly float[] market15NewsLife=new float[Market15NewsCap];
        public readonly float[] market15NewsAge=new float[Market15NewsCap];
        public readonly int[] market15DayHits=new int[8];

        public int market15Tick,market15NewsN,market15NewsHeadAt,market15Serial,market15DayId;
        public uint market15Seed=1,market15Rng=1;
        public float market15Clock,market15Hour=-1,market15BannerWait=99,market15SaveWait;
        public string market15Banner,market15FillNote;
        public bool market15Ready,market15Fault,market15Logged,market15Loaded,market15Caught;

        Homecoming market15Game;
        bool market15On,market15Probing,market15HaveHour,market15WasOther;
        int market15SeenTaken,market15SeenWreck,market15SeenStars,market15SeenFares,market15SeenFoods;
        int market15SeenRace,market15SeenStunt,market15SeenMission,market15SeenCash,market15SeenImpacts;
        float market15SectorShock,market15MarketShock;

        static readonly string[] Market15Heads={
            "Harbrook raises cover after a week of scraped paint.",
            "Northshade says shop claims came in thicker.",
            "Baywell keeps the night bay open for bent wings.",
            "Ironwell sells a crate of lamps before noon.",
            "Wardline adds a second desk for after-dark calls.",
            "Latchlamp fits new cameras on the mill lane.",
            "Trackmill rolls a softer tyre for wet leaves.",
            "Haulhail puts two more cars on the evening rank.",
            "Kettle Row runs out of the thick soup by two.",
            "Loaf and Ladle sends extra trays to the campus.",
            "Orchard Bell fills the morning churn early.",
            "Pierglass cuts a long pane for the library stair.",
            "Quarry Hill loads stone for the river wall.",
            "Fernbank wraps a fresh run of brown bags.",
            "Millrace holds the night load without a flicker.",
            "Valebrook writes three small shop loans.",
            "A quiet morning leaves the whole board still.",
            "Rain keeps buyers indoors and the tape slow.",
            "Fog on the river road delays the parts van.",
            "A warm afternoon lifts the food counters.",
            "Campus crowds empty the bread shelves.",
            "The night rank stays busy past the last bus.",
            "A lamp failure on Mill Street brings the watch out.",
            "Glass orders pick up after a windy night.",
            "Gravel trucks queue at the north pit gate.",
            "Paper prices ease as the printers restock.",
            "Power holds steady through the supper peak.",
            "Lenders see more shopkeepers asking for spring stock.",
            "Repair bays fill after a clumsy parking hour.",
            "Insurance desks take a stack of cracked-lamp claims.",
            "A race on the east road sells a set of tyres.",
            "Hired cars wait in a line by the common.",
            "Dairy carts reach the shops before the frost.",
            "A locksmith rush follows a lost-key morning.",
            "The mill whistle starts the early shift on time.",
            "Stone dust settles and the pit gate opens.",
            "A late frost nips the orchard rows.",
            "Campus kitchens order an extra churn of milk.",
            "The common market wants more paper bags.",
            "Night buses draw a heavier load from the station.",
            "A stolen hatchback sends two claims to Harbrook.",
            "A wrecked sedan fills the Baywell bay.",
            "Blue lamps on the avenue keep Wardline awake.",
            "A won race sends Trackmill a fresh order.",
            "A clean jump over the rail lifts the tyre talk.",
            "A bought meal fills the Kettle Row till.",
            "A paid fare keeps Haulhail on the rank.",
            "A finished town job moves the firm that fits it."};

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Market15Boot(){
            if(market15Live!=null)return;
            bool probe=Valley.Probe("-market15Probe");
            var go=new GameObject("market");
            DontDestroyOnLoad(go);
            market15Live=go.AddComponent<Market15Host>();
            market15Live.market15Probing=probe;
        }

        void Awake(){
            Market15ResetBook(Valley.Testing?1u:Market15FreshSeed());
            Market15Load();
        }

        void OnDestroy(){
            Market15SaveNow();
            if(market15Live==this)market15Live=null;
        }

        void OnApplicationQuit(){Market15SaveNow();}
        void OnApplicationFocus(bool focus){if(!focus)Market15SaveNow();}

        void Update(){
            if(market15Fault)return;
            try{Market15TickHost();}
            catch(Exception e){Market15Fail(e);}
        }

        void Market15Fail(Exception e){
            if(market15Fault)return;
            market15Fault=true;
            Valley.Disable("market",e.GetType().Name+": "+e.Message);
            Debug.LogException(e);
            if(market15Probing){
                Debug.Log("PROBE FAIL market boot 1 0");
                Application.Quit();
            }
        }

        void Market15TickHost(){
            var game=Homecoming.Game;
            if(game==null||!game.Market15Ready){
                if(market15Ready)Market15HostReset();
                market15Game=null;
                return;
            }
            if(market15Game!=game){market15Game=game;Market15HostReset();}
            if(!market15Ready){
                market15Ready=true;
                market15On=!Valley.Failed("market");
                if(!market15Logged){
                    market15Logged=true;
                    Debug.Log("AMHERST market ready: "+Market15Count+" companies, "+Market15Sectors+" sectors, "+Market15HeadlineN+" headlines");
                }
            }
            if(!market15On)return;
            if(!Rally21.SkyHeld&&!market15Caught&&Valley.Frame>=2){Market15CatchHour();market15Caught=true;}
            Market15WatchWorld(game);
            Market15Advance(Valley.Paused?0:Valley.Dt,Valley.Hour,Valley.Night);
            market15BannerWait+=Valley.RealDt;
            market15SaveWait+=Valley.RealDt;
            if(market15SaveWait>=12f){market15SaveWait=0;Market15SaveNow();}
        }

        void Market15HostReset(){
            market15HaveHour=false;
        }

        public void Market15ResetBook(uint seed){
            market15Seed=seed==0?1u:seed;market15Rng=market15Seed;
            market15Tick=0;market15Clock=0;market15Serial++;
            market15NewsN=0;market15NewsHeadAt=0;market15DayId=0;
            market15SectorShock=market15MarketShock=0;
            market15Hour=-1;market15HaveHour=false;market15Caught=false;
            market15Banner=null;market15FillNote=null;market15BannerWait=99;
            market15SeenTaken=market15SeenWreck=market15SeenStars=market15SeenFares=market15SeenFoods=0;
            market15SeenRace=market15SeenStunt=market15SeenMission=market15SeenCash=market15SeenImpacts=0;
            market15WasOther=false;
            for(int i=0;i<8;i++)market15DayHits[i]=0;
            for(int n=0;n<Market15NewsCap;n++){
                market15NewsHead[n]=null;market15NewsCo[n]=-1;market15NewsSec[n]=-1;
                market15NewsShock[n]=0;market15NewsLife[n]=0;market15NewsAge[n]=0;
            }
            for(int s=0;s<Market15Sectors;s++)market15SecScratch[s]=0;
            for(int i=0;i<Market15Count;i++){
                market15Price[i]=market15Open[i]=market15Prev[i]=Market15Base[i];
                market15Shares[i]=0;market15Avg[i]=0;
                market15LimSide[i]=0;market15LimShares[i]=0;market15LimPrice[i]=0;market15LimTold[i]=false;
                market15DayHead[i]=market15WeekHead[i]=market15MonthHead[i]=0;
                market15DayFill[i]=market15WeekFill[i]=market15MonthFill[i]=0;
                Market15Push(i,Market15Base[i]);
            }
        }

        int sleep124Market;
        public void Market15Advance(float dt,float hour,float night){
            if(dt<0)dt=0;
            bool paid=false;
            if(!Rally21.SkyHeld){
                bool slept=market15Game!=null&&market15Game.Sleep124Passed(ref sleep124Market);
                float dh=market15HaveHour?hour-market15Hour:0;
                if(slept||dh<-12f){
                    if(dh<0)dh+=24f;
                    paid=Market15NewDay();
                }
                float expect=dt*(24f/(48f*60f));
                if(dh>expect+.08f)market15Clock+=(dh-expect)*120f;
                market15Hour=hour;market15HaveHour=true;
            }
            market15Clock+=dt;
            if(paid)Market15SaveNow();
            int steps=0;
            float pace=night>.5f?.5f:1f;
            while(market15Clock>=Market15Step&&steps<Market15CatchCap){
                market15Clock-=Market15Step;
                Market15StepOnce(pace,night);
                steps++;
            }
        }

        public void Market15CatchHours(float hours,float night){
            if(hours<=0)return;
            market15Clock+=hours*120f;
            int steps=0;
            float pace=night>.5f?.5f:1f;
            while(market15Clock>=Market15Step&&steps<20000){
                market15Clock-=Market15Step;
                Market15StepOnce(pace,night);
                steps++;
            }
        }

        void Market15CatchHour(){
            if(!market15Loaded||market15Hour<0)return;
            float now=Valley.Hour;
            float dh=now-market15Hour;
            if(dh<-12f)dh+=24f;
            if(dh>.08f)market15Clock+=dh*120f;
            market15Hour=now;market15HaveHour=true;
        }

        bool Market15NewDay(){
            bool paid=false;
            market15DayId++;
            for(int i=0;i<8;i++)market15DayHits[i]=0;
            for(int i=0;i<Market15Count;i++){
                market15Open[i]=market15Price[i];
                if(Market15Div[i]>0&&market15Shares[i]>0&&market15Game!=null){
                    int pay=Mathf.Max(1,Mathf.RoundToInt(Market15Div[i]*market15Shares[i]));
                    market15Game.StreetPay(pay,"dividend");paid=true;
                }
            }
            market15Serial++;
            return paid;
        }

        void Market15StepOnce(float pace,float night){
            market15Tick++;
            market15MarketShock=Market15Gauss()*.012f*pace;
            float[] sec=market15SecScratch;
            for(int s=0;s<Market15Sectors;s++)sec[s]=Market15Gauss()*.010f*pace;
            if(Market15Next01()<.045f*pace)Market15FireNews(Market15HashPick(Market15HeadlineN-8),-1,-1,0);
            for(int n=0;n<Market15NewsCap;n++){
                if(market15NewsLife[n]<=0)continue;
                market15NewsAge[n]+=Market15Step;
                float left=1f-market15NewsAge[n]/Mathf.Max(.01f,market15NewsLife[n]);
                if(left<=0){market15NewsLife[n]=0;continue;}
                float shock=market15NewsShock[n]*left*.35f;
                if(market15NewsCo[n]>=0)Market15Nudge(market15NewsCo[n],shock);
                else if(market15NewsSec[n]>=0){
                    for(int i=0;i<Market15Count;i++)if(Market15Sector[i]==market15NewsSec[n])Market15Nudge(i,shock*.7f);
                }else{
                    for(int i=0;i<Market15Count;i++)Market15Nudge(i,shock*.35f);
                }
            }
            for(int i=0;i<Market15Count;i++){
                market15Prev[i]=market15Price[i];
                float logp=Mathf.Log(Mathf.Max(.5f,market15Price[i]));
                float logb=Mathf.Log(Market15Base[i]);
                float revert=.08f*(logb-logp)*pace;
                float walk=Market15Vol[i]*Market15Gauss()*pace;
                float drift=Market15Drift[i]*pace;
                float shock=Market15SecSens[i]*sec[Market15Sector[i]]+Market15MktSens[i]*market15MarketShock;
                logp+=drift+revert+walk+shock;
                float next=Mathf.Exp(logp);
                next=Mathf.Clamp(next,Market15Base[i]*.35f,Market15Base[i]*2.4f);
                if(next<4f)next=4f;if(next>480f)next=480f;
                market15Price[i]=next;
                Market15Push(i,next);
                Market15TryLimit(i);
                Market15MaybeBanner(i);
            }
            market15Serial++;
        }

        readonly float[] market15SecScratch=new float[Market15Sectors];

        void Market15Nudge(int i,float shock){
            if((uint)i>=Market15Count)return;
            market15Price[i]=Mathf.Clamp(market15Price[i]*(1f+shock),4f,480f);
        }

        void Market15Push(int i,float price){
            int d=market15DayHead[i];
            market15Day[i*Market15DayN+d]=price;
            market15DayHead[i]=(d+1)%Market15DayN;
            if(market15DayFill[i]<Market15DayN)market15DayFill[i]++;
            if(market15Tick%6==0){
                int w=market15WeekHead[i];
                market15Week[i*Market15WeekN+w]=price;
                market15WeekHead[i]=(w+1)%Market15WeekN;
                if(market15WeekFill[i]<Market15WeekN)market15WeekFill[i]++;
            }
            if(market15Tick%24==0){
                int m=market15MonthHead[i];
                market15Month[i*Market15MonthN+m]=price;
                market15MonthHead[i]=(m+1)%Market15MonthN;
                if(market15MonthFill[i]<Market15MonthN)market15MonthFill[i]++;
            }
        }

        public float Market15Hist(int i,int range,int k,int n){
            if((uint)i>=Market15Count||n<=0)return Market15Base[Mathf.Clamp(i,0,Market15Count-1)];
            int fill,head,cap;float[] buf;
            if(range==1){fill=market15WeekFill[i];head=market15WeekHead[i];cap=Market15WeekN;buf=market15Week;}
            else if(range==2){fill=market15MonthFill[i];head=market15MonthHead[i];cap=Market15MonthN;buf=market15Month;}
            else{fill=market15DayFill[i];head=market15DayHead[i];cap=Market15DayN;buf=market15Day;}
            if(fill<=0)return market15Price[i];
            int use=Mathf.Min(n,fill);
            int idx=k*use/Mathf.Max(1,n);
            if(idx>=use)idx=use-1;
            int at=(head-use+idx+cap*4)%cap;
            return buf[i*cap+at];
        }

        public int Market15HistN(int i,int range){
            if((uint)i>=Market15Count)return 0;
            return range==1?market15WeekFill[i]:range==2?market15MonthFill[i]:market15DayFill[i];
        }

        public float Market15Change(int i){
            float o=market15Open[i];
            return o>0?(market15Price[i]-o)/o:0;
        }

        public float Market15PortValue(){
            float v=0;
            for(int i=0;i<Market15Count;i++)v+=market15Shares[i]*market15Price[i];
            return v;
        }

        public float Market15PortOpen(){
            float v=0;
            for(int i=0;i<Market15Count;i++)v+=market15Shares[i]*market15Open[i];
            return v;
        }

        public int Market15BuyCostAt(float price,int shares){
            if(price<=0f||shares<=0)return 0;
            float ask=price*(1f+Market15Spread);
            return Mathf.Max(1,Mathf.CeilToInt(shares*ask*(1f+Market15Fee*Skills16.MarketFee)));
        }

        public int Market15BuyCost(int i,int shares){
            if((uint)i>=Market15Count||shares<=0)return 0;
            return Market15BuyCostAt(market15Price[i],shares);
        }

        public int Market15SellGain(int i,int shares){
            if((uint)i>=Market15Count||shares<=0)return 0;
            float bid=market15Price[i]*(1f-Market15Spread);
            return Mathf.Max(0,Mathf.FloorToInt(shares*bid*(1f-Market15Fee*Skills16.MarketFee)));
        }

        public int Market15MaxBuyAt(float price,int cash){
            if(cash<=0||price<=0f)return 0;
            int hi=cash,lo=0;
            while(lo<hi){
                int mid=(lo+hi+1)>>1;
                if(Market15BuyCostAt(price,mid)<=cash)lo=mid;else hi=mid-1;
            }
            return lo;
        }

        public int Market15MaxBuy(int i,int cash){
            if((uint)i>=Market15Count)return 0;
            return Market15MaxBuyAt(market15Price[i],cash);
        }

        public bool Market15Buy(Homecoming game,int i,int shares,out string why,bool fill=false){
            if(!market15Ready||game==null||game!=market15Game||!game.Street13CanBank){why="Market unavailable";return false;}
            why="";
            if((uint)i>=Market15Count||shares<=0){why="No trade";return false;}
            int cost=Market15BuyCost(i,shares);
            if(game.StreetCash<cost){why="Not enough cash";return false;}
            game.StreetPay(-cost,"shares");
            float paid=cost/(float)shares;
            int had=market15Shares[i];
            market15Avg[i]=had<=0?paid:(market15Avg[i]*had+paid*shares)/(had+shares);
            market15Shares[i]=had+shares;
            market15Serial++;
            if(fill)Market15CancelLimit(i);
            Market15SaveNow();
            why="Bought "+shares+" "+Market15Symbol[i];
            return true;
        }

        public bool Market15Sell(Homecoming game,int i,int shares,out string why,bool fill=false){
            if(!market15Ready||game==null||game!=market15Game||!game.Street13CanBank){why="Market unavailable";return false;}
            why="";
            if((uint)i>=Market15Count||shares<=0){why="No trade";return false;}
            if(market15Shares[i]<shares){why="Not enough shares";return false;}
            int gain=Market15SellGain(i,shares);
            if(gain>Wallet.CashLimit-game.StreetCash){why="Wallet full";return false;}
            if(gain>0)game.StreetPay(gain,"shares");
            market15Shares[i]-=shares;
            if(market15Shares[i]==0)market15Avg[i]=0;
            market15Serial++;
            if(fill)Market15CancelLimit(i);
            Market15SaveNow();
            why="Sold "+shares+" "+Market15Symbol[i];
            return true;
        }

        public bool Market15PlaceLimit(int i,int side,int shares,float price,out string why){
            why="";
            if((uint)i>=Market15Count||shares<=0||(side!=1&&side!=2)){why="No order";return false;}
            if(side==2&&market15Shares[i]<shares){why="Not enough shares";return false;}
            market15LimSide[i]=(byte)side;market15LimShares[i]=shares;market15LimPrice[i]=price;market15LimTold[i]=false;
            market15Serial++;
            why=(side==1?"Limit buy ":"Limit sell ")+shares+" "+Market15Symbol[i];
            return true;
        }

        public void Market15CancelLimit(int i){
            if((uint)i>=Market15Count)return;
            market15LimSide[i]=0;market15LimShares[i]=0;market15LimPrice[i]=0;market15LimTold[i]=false;
            market15Serial++;
        }

        void Market15TryLimit(int i){
            int side=market15LimSide[i];
            if(side==0||market15Game==null)return;
            float px=market15Price[i],lim=market15LimPrice[i];
            bool hit=side==1?px<=lim:px>=lim;
            if(!hit)return;
            int shares=market15LimShares[i];
            string why;
            bool ok=side==1?Market15Buy(market15Game,i,shares,out why,true):Market15Sell(market15Game,i,shares,out why,true);
            if(ok){
                market15FillNote=why;
                Market15OfferBanner(why+" filled");
            }else if(side==1&&why=="Not enough cash"){
                if(!market15LimTold[i]){
                    market15LimTold[i]=true;
                    string msg="Limit buy "+Market15Symbol[i]+" waiting: not enough cash";
                    market15FillNote=msg;
                    market15Game.Market15Tell(msg);
                    Market15OfferBanner(msg);
                }
            }else{
                market15LimSide[i]=0;market15LimShares[i]=0;market15LimPrice[i]=0;market15LimTold[i]=false;
            }
        }

        void Market15MaybeBanner(int i){
            if(market15Shares[i]<=0)return;
            float ch=Market15Change(i);
            if(Mathf.Abs(ch)<.08f)return;
            string sign=ch>=0?"+":"";
            Market15OfferBanner(Market15Symbol[i]+"  "+sign+(ch*100f).ToString("0.0",CultureInfo.InvariantCulture)+"% today");
        }

        public void Market15OfferBanner(string text){
            if(string.IsNullOrEmpty(text)||market15BannerWait<60f)return;
            market15Banner=text;market15BannerWait=0;
        }

        void Market15WatchWorld(Homecoming game){
            int taken=game.TownView!=null?game.TownView.Market15Taken:0;
            if(taken>market15SeenTaken)Market15Player(0,2,1,.045f,"A taken car lifts the cover desks.");
            market15SeenTaken=taken;
            bool other=game.StreetInOtherCar;
            if(other&&!market15WasOther)Market15Player(0,2,1,.030f,"A borrowed car is on the street.");
            market15WasOther=other;

            int wreck=game.Market15Wrecks();
            if(wreck>market15SeenWreck)Market15Player(1,2,1,.040f,"A wrecked car fills a repair bay.");
            market15SeenWreck=wreck;
            int impacts=game.Market15Impacts();
            if(impacts>market15SeenImpacts&&game.Market15LastDv()>6f)Market15Player(1,0,1,.018f,"A hard knock sends work to the insurers.");
            market15SeenImpacts=impacts;

            int stars=game.StreetStars;
            if(stars>market15SeenStars)Market15Player(2,4,-1,.038f,"A chase on the avenue keeps the watch busy.");
            market15SeenStars=stars;

            var side=Side15Host.Market15Live;
            if(side!=null){
                if(side.Market15RaceWins>market15SeenRace)Market15Player(3,6,-1,.042f,"A won race sends Trackmill a fresh order.");
                market15SeenRace=side.Market15RaceWins;
                if(side.Market15Stunts>market15SeenStunt)Market15Player(4,6,-1,.028f,"A clean stunt lifts the tyre talk.");
                market15SeenStunt=side.Market15Stunts;
                if(side.Market15Fares>market15SeenFares)Market15Player(6,7,-1,.032f,"A paid fare keeps Haulhail on the rank.");
                market15SeenFares=side.Market15Fares;
                if(side.Market15FoodRuns>market15SeenFoods)Market15Player(5,8,4,.026f,"A supper run fills a food till.");
                market15SeenFoods=side.Market15FoodRuns;
            }

            var shops=Shops15Host.Market15Live;
            int cash=game.StreetCash;
            if(shops!=null&&shops.Market15FoodOpen&&cash<market15SeenCash){
                int spent=market15SeenCash-cash;
                if(spent>=3&&spent<=24)Market15Player(5,8,4,.030f,"A bought meal fills the food chain.");
            }
            market15SeenCash=cash;

            int done=game.Market15MissionTimes();
            if(done>market15SeenMission){
                int id=game.Market15LastMission();
                int co=Market15MissionCompany(game,id);
                Market15Player(7,co,-1,.036f,"A finished town job moves the firm that fits it.");
            }
            market15SeenMission=done;
        }

        int Market15MissionCompany(Homecoming game,int id){
            string kind=game.Market15MissionKind(id);
            if(kind=="race")return 6;
            if(kind=="job")return id%2==0?8:7;
            if(kind=="favour")return 2;
            if(kind=="mission")return 14;
            return 15;
        }

        public void Market15Player(int kind,int company,int sector,float shock,string head){
            if(kind<0||kind>=market15DayHits.Length)return;
            int n=market15DayHits[kind]++;
            float scale=1f/(1f+n);
            float use=shock*scale;
            if(use<.002f)return;
            Market15FireNews(-1,company,sector,use,head);
            if(company>=0)Market15Nudge(company,use);
            else if(sector>=0)for(int i=0;i<Market15Count;i++)if(Market15Sector[i]==sector)Market15Nudge(i,use*.7f);
            market15Serial++;
        }

        void Market15FireNews(int head,int company,int sector,float shock,string text=null){
            int at=market15NewsHeadAt;
            market15NewsHeadAt=(market15NewsHeadAt+1)%Market15NewsCap;
            if(market15NewsN<Market15NewsCap)market15NewsN++;
            if(text==null){
                int h=head<0?Market15HashPick(Market15HeadlineN):Mathf.Clamp(head,0,Market15HeadlineN-1);
                text=Market15Heads[h];
                if(company<0&&sector<0){
                    if(h<16)company=h;
                    else if(h<40)sector=h%Market15Sectors;
                }
                if(shock==0)shock=(Market15Next01()-.42f)*.05f;
            }
            market15NewsHead[at]=text;
            market15NewsCo[at]=(sbyte)company;
            market15NewsSec[at]=(sbyte)sector;
            market15NewsShock[at]=shock;
            market15NewsLife[at]=80f+Market15Next01()*70f;
            market15NewsAge[at]=0;
        }

        public string Market15NewsAt(int row){
            if(row<0||row>=market15NewsN)return "";
            int at=(market15NewsHeadAt-1-row+Market15NewsCap*4)%Market15NewsCap;
            return market15NewsHead[at]??"";
        }

        uint Market15Next(){
            market15Rng=Valley.Hash(market15Rng+1u);
            if(market15Rng==0)market15Rng=1;
            return market15Rng;
        }
        float Market15Next01()=>(Market15Next()>>8)*(1f/16777216f);
        int Market15HashPick(int n)=>n<=0?0:(int)(Market15Next()%(uint)n);
        float Market15Gauss(){
            float u=Mathf.Max(1e-6f,Market15Next01()),v=Market15Next01();
            return Mathf.Sqrt(-2f*Mathf.Log(u))*Mathf.Cos(6.2831853f*v);
        }

        static uint Market15FreshSeed(){
            uint s=Valley.Hash(unchecked((uint)Environment.TickCount)|1u);
            return s==0?1u:s;
        }

        public void Market15SaveNow(){
            if(!market15Ready||market15Game==null||!market15Game.Street13CanBank)return;
            try{
                var inv=CultureInfo.InvariantCulture;
                var sb=new System.Text.StringBuilder(2048);
                sb.Append(market15Seed).Append('|').Append(market15Rng).Append('|').Append(market15Tick).Append('|');
                sb.Append(market15Clock.ToString("R",inv)).Append('|').Append(market15Hour.ToString("R",inv)).Append('|');
                sb.Append(market15DayId).Append('|');
                for(int i=0;i<Market15Count;i++){
                    if(i>0)sb.Append(',');
                    sb.Append(market15Price[i].ToString("R",inv)).Append(':').Append(market15Open[i].ToString("R",inv)).Append(':');
                    sb.Append(market15Shares[i]).Append(':').Append(market15Avg[i].ToString("R",inv)).Append(':');
                    sb.Append(market15LimSide[i]).Append(':').Append(market15LimShares[i]).Append(':').Append(market15LimPrice[i].ToString("R",inv));
                }
                sb.Append('|');
                for(int i=0;i<8;i++){if(i>0)sb.Append(',');sb.Append(market15DayHits[i]);}
                // The wallet, holdings and any consumed order share one atomic file replacement.
                string book=sb.ToString();
                market15Game.Street13StageCash();
                Homecoming.U4Save.Set(Market15SaveKey,book);
                Homecoming.U4Save.Flush();
            }catch(Exception){}
        }

        void Market15Load(){
            if(Homecoming.U4Save.Get(Market15SaveKey)==null)return;
            try{
                var inv=CultureInfo.InvariantCulture;
                var p=Homecoming.U4Save.Get(Market15SaveKey).Split('|');
                if(p.Length<7)return;
                uint.TryParse(p[0],NumberStyles.Integer,inv,out market15Seed);
                uint.TryParse(p[1],NumberStyles.Integer,inv,out market15Rng);
                int.TryParse(p[2],NumberStyles.Integer,inv,out market15Tick);
                float.TryParse(p[3],NumberStyles.Float,inv,out market15Clock);
                float.TryParse(p[4],NumberStyles.Float,inv,out market15Hour);
                int.TryParse(p[5],NumberStyles.Integer,inv,out market15DayId);
                var cos=p[6].Split(',');
                for(int i=0;i<Market15Count&&i<cos.Length;i++){
                    var c=cos[i].Split(':');
                    if(c.Length<7)continue;
                    float.TryParse(c[0],NumberStyles.Float,inv,out market15Price[i]);
                    float.TryParse(c[1],NumberStyles.Float,inv,out market15Open[i]);
                    int.TryParse(c[2],NumberStyles.Integer,inv,out market15Shares[i]);
                    float.TryParse(c[3],NumberStyles.Float,inv,out market15Avg[i]);
                    byte.TryParse(c[4],NumberStyles.Integer,inv,out market15LimSide[i]);
                    int.TryParse(c[5],NumberStyles.Integer,inv,out market15LimShares[i]);
                    float.TryParse(c[6],NumberStyles.Float,inv,out market15LimPrice[i]);
                    market15LimTold[i]=false;
                    market15Price[i]=Mathf.Clamp(market15Price[i],4f,480f);
                    market15Prev[i]=market15Price[i];
                    market15DayFill[i]=market15WeekFill[i]=market15MonthFill[i]=0;
                    market15DayHead[i]=market15WeekHead[i]=market15MonthHead[i]=0;
                    Market15Push(i,market15Price[i]);
                }
                var hits=p.Length>7?p[7].Split(','):null;
                if(hits!=null)for(int i=0;i<8&&i<hits.Length;i++)int.TryParse(hits[i],NumberStyles.Integer,inv,out market15DayHits[i]);
                if(market15Seed==0)market15Seed=1;
                if(market15Rng==0)market15Rng=market15Seed;
                market15Loaded=true;
                market15HaveHour=market15Hour>=0;
            }catch(Exception){}
        }

        public int Market15HeadlineCount=>Market15HeadlineN;
        public static string Market15Key=>Market15SaveKey;
    }

    public sealed partial class Homecoming
    {
        internal bool Market15Ready=>ready;
        internal int Market15Impacts()=>crash8Impacts;
        internal float Market15LastDv()=>crash8LastDv;
        internal int Market15Wrecks(){
            int n=0;
            if(crash8Cars==null)return 0;
            for(int i=0;i<crash8Cars.Length;i++)if(crash8Cars[i]!=null&&crash8Cars[i].active&&crash8Cars[i].wreck&&(crash8Cars[i].car==null||crash8Cars[i].car.life21==0))n++;
            return n;
        }
        internal int Market15LastMission()=>missions13LastDone;
        internal int Market15MissionTimes(){
            if(missions13==null||missions13.Times==null)return 0;
            int n=0;for(int i=0;i<missions13.Times.Length;i++)n+=missions13.Times[i];
            return n;
        }
        internal string Market15MissionKind(int id){
            if(missions13Book==null||missions13Book.Activities==null||(uint)id>=(uint)missions13Book.Activities.Length)return "";
            return missions13Book.Activities[id].Kind??"";
        }
        internal void Market15Tell(string message)=>Tell(message,2.8f);
    }

    public sealed partial class Neighborhood
    {
        internal int Market15Taken=>street13Taken!=null?street13Taken.Count:0;
    }

    public sealed partial class Side15Host
    {
        internal static Side15Host Market15Live=>side15Live;
        internal int Market15Fares=>side15Fares;
        internal int Market15FoodRuns=>side15Foods;
        internal int Market15RaceWins=>side15RaceWins;
        internal int Market15Stunts=>side15StuntPays;
    }

    public sealed partial class Shops15Host
    {
        internal static Shops15Host Market15Live=>shops15Live;
        internal bool Market15FoodOpen=>shops15Open&&shops15Kind==Shops15Places.Food;
    }
}
