using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Homes and small businesses. Starts itself, waits for Homecoming.Game.
// E opens the menu at a door. Probe: -homes16Probe.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool Homes16PhoneUp=>up14;
        internal bool Homes16Aboard=>aboard14;
        internal bool Homes16PhoneOver=>Over14();
        internal bool Homes16Walking=>walking;
        internal bool Homes16Ready=>ready;
        internal int Homes16Page{get=>page;set=>page=value;}
        internal bool Homes16Clean=>cleanFrame;
        internal Vector2 Homes16Player=>player;
        internal float Homes16Health{get=>street13Health;set=>street13Health=Mathf.Clamp(value,0,Street13MaxHealth);}
        internal bool Homes16Testing=>testing;
        internal void Homes16Tell(string message)=>Tell(message);
        internal void Homes16OnFoot()
        {
            if(walking)return;
            speed=0;ToggleCar();
            if(!walking){ParkPhysics();parked=player;parkedHeading=heading;walking=true;bodyAngle=heading;}
        }
        internal void Homes16CastTap(Key key){castTaps.Add(key);}
        internal void Homes16CastClear(){castTaps.Clear();}
    }

    public sealed partial class Homes16Host:MonoBehaviour
    {
        internal const string Homes16Key="amherst.homes.v1";
        const float Homes16Reach=3.6f,Homes16Mark=80f;
        const float Homes16EventGap=1200f,Homes16BannerGap=60f,Homes16FadeTime=2.4f;
        static Homes16Host homes16Live;

        Homecoming homes16Game;
        bool homes16On,homes16Ready,homes16Open,homes16Logged,homes16Probe,homes16Probed;
        bool homes16Ask,homes16Sleeping,homes16LimpAny;
        int homes16Near=-1,homes16Owned,homes16TillShown=-1;
        int homes16EventPlace=-1,homes16EventKind,homes16SleepPick=0;
        float homes16Hour=99f,homes16EventWait,homes16BannerWait=99f,homes16Fade,homes16SaveClock;
        float homes16SleepTo=7f,homes16LastMapX=1e9f,homes16LastMapY=1e9f;
        readonly int[] homes16Till=new int[Homes16Places.Count];
        readonly byte[] homes16Up=new byte[Homes16Places.Count];
        readonly byte[] homes16Limp=new byte[Homes16Places.Count];
        readonly int[] homes16Taken=new int[Homes16Places.Count];
        Material homes16Paint;
        enum Realty32 { Post,Mat,ForSale,Business,Sold,Count }
        readonly Mesh[,] homes16Art=new Mesh[(int)Realty32.Count,2];
        string homes16TillText="",homes16Banner;
        readonly string[] homes16NameLine=new string[Homes16Places.Count];
        readonly Matrix4x4[] homes16Pose=new Matrix4x4[Homes16Places.Count];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Homes16Boot()
        {
            if(homes16Live!=null)return;
            bool probe=Valley.Probe("-homes16Probe");
            var go=new GameObject("Homes");
            DontDestroyOnLoad(go);
            homes16Live=go.AddComponent<Homes16Host>();
            homes16Live.homes16Probe=probe;
        }

        public static void Homes16Marks(List<Vector2> own,List<Vector2> forSale)
        {
            if(own!=null)own.Clear();
            if(forSale!=null)forSale.Clear();
            if(homes16Live==null||!homes16Live.homes16Ready)return;
            int bits=homes16Live.homes16Owned;
            for(int i=0;i<Homes16Places.All.Length;i++)
            {
                var door=Homes16Places.All[i].door;
                if((bits&(1<<i))!=0){if(own!=null)own.Add(door);}
                else if(forSale!=null)forSale.Add(door);
            }
        }

        void Update()
        {
            if(homes16Game==null)
            {
                // Keep the game only once it has loaded: remembering it earlier would skip the start for good.
                var game=Homecoming.Game;
                if(game==null||!game.Homes16Ready||game.TownData==null)return;
                homes16Game=game;
                Homes16Start();
            }
#if AMHERST_TESTS
            if(homes16Probe&&!homes16Probed){homes16Probed=true;StartCoroutine(Homes16ProbePlay());return;}
#endif
            if(!homes16On||homes16Game==null)return;
            try{Homes16Tick();}
            catch(Exception e){Homes16Fail(e);}
        }

        void LateUpdate()
        {
            if(!homes16On||homes16Game==null)return;
            try
            {
                if(homes16Open&&homes16Game.Homes16Page!=0)
                {
                    homes16Game.Homes16Page=0;
                    Homes16Close();
                }
                if(homes16Open)
                {
                    if(homes16Game.I3WindowTap(Cmd.Pause)||homes16Game.I3WindowTap(Cmd.Interact))Homes16Close();
                    else i3Home.Sync();
                }
                Homes16DrawWorld();
                homes16SaveClock+=Valley.RealDt;
                if(homes16SaveClock>12f){homes16SaveClock=0f;Homes16Store();}
            }
            catch(Exception e){Homes16Fail(e);}
        }

        // An open menu sets the clean frame, whichever feature opened it.
        void Homes16Paint()
        {
            if(!homes16On||homes16Game==null||homes16Open)return;
            try
            {
                if(homes16Sleeping)Homes16DrawFade();
                if(Valley.Page==0&&!homes16Game.Homes16Clean&&!homes16Game.Homes16PhoneUp)Homes16DrawHud();
            }
            catch(Exception e){Homes16Fail(e);}
        }

        void OnApplicationQuit(){Homes16Store();}
        void OnApplicationFocus(bool focus){if(!focus)Homes16Store();}

        void OnDestroy()
        {
            Hud.Paint-=Homes16Paint;
            Homes16Close();
            Homes16Release();
            if(homes16Live==this)homes16Live=null;
        }

        void Homes16Start()
        {
            homes16On=!Valley.Failed("homes");
            if(!homes16On)return;
            Hud.Paint-=Homes16Paint;Hud.Paint+=Homes16Paint;
            Homes16MakeWorld();
            for(int i=0;i<Homes16Places.Count;i++)homes16NameLine[i]=Homes16Places.All[i].name;
            Homes16Load();
            homes16Hour=Valley.Hour;
            homes16Ready=true;
            if(!homes16Logged)
            {
                homes16Logged=true;
                Debug.Log("AMHERST homes ready: "+Homes16Places.Homes+" homes, "+Homes16Places.Shops+" businesses");
            }
        }

        void Homes16Tick()
        {
            float real=Valley.RealDt;
            if(real>0f)
            {
                if(homes16EventWait<Homes16EventGap)homes16EventWait+=real;
                homes16BannerWait+=real;
            }
            Homes16WatchJump();
            Homes16Income();
            Homes16MaybeEvent();
            if(homes16Sleeping)
            {
                Homes16SleepStep(real);
                return;
            }
            if(homes16Open)return;
            if(Valley.Paused||Valley.Testing&&!homes16Probe&&!Pad16.Testing)return;
            if(homes16Game.Homes16PhoneUp||homes16Game.Homes16Aboard||homes16Game.Homes16PhoneOver)return;
            homes16Near=Homes16Find();
            if(homes16Near<0){
                if(!homes16Game.Homes16Walking&&homes16Game.I3MenuTap(Cmd.Interact)){
                    foreach(var place in Homes16Places.All)
                        if((place.door-homes16Game.Homes16Player).sqrMagnitude<Homes16Reach*Homes16Reach){
                            homes16Game.Hint132Notice(Homecoming.Hint132Walk);break;
                        }
                }
                return;
            }
            if(homes16Game.QuestOn84){
                homes16Near=-1;
                if(homes16Game.I3MenuTap(Cmd.Interact))homes16Game.RefuseOdd84(Homecoming.LaneOdd84.Shop);
                return;
            }
            if(homes16Game.Heat21HoldsE)return;
            if((!Valley.Testing||homes16Probe||Pad16.Testing)&&homes16Game.I3MenuTap(Cmd.Interact))Homes16Open(homes16Near);
        }

        internal static bool Pad16MenuUp=>homes16Live!=null&&homes16Live.homes16Open;
        internal static void Pad16CloseMenu(){if(homes16Live!=null)homes16Live.Homes16Close();}

        void Homes16WatchJump()
        {
            var p=homes16Game.Homes16Player;
            if(homes16LastMapX<1e8f)
            {
                float dx=p.x-homes16LastMapX,dy=p.y-homes16LastMapY;
                if(dx*dx+dy*dy>90f*90f)Homes16Close();
            }
            homes16LastMapX=p.x;homes16LastMapY=p.y;
        }

        // True when the clock ran or was put (sleep) over midnight, not when it was only set back a little.
        internal static bool Homes16CrossedMidnight(float prev,float now)
        {
            if(prev<0f||prev>24f||now>=prev)return false;
            if(now<=.05f)return true;
            if(prev>=18f&&now<12f)return true;
            if(prev>=16f&&now<10f)return true;
            return prev-now>12f;
        }

        int sleep124Homes;
        void Homes16Income()
        {
            if(Rally21.SkyHeld)return;
            float hour=Valley.Hour;
            if(homes16Game.Sleep124Passed(ref sleep124Homes)||Homes16CrossedMidnight(homes16Hour,hour))Homes16NewDay();
            homes16Hour=hour;
        }

        internal void Homes16NewDay()
        {
            for(int i=0;i<Homes16Places.All.Length;i++)
            {
                if(Homes16Places.All[i].kind!=Homes16Places.Business)continue;
                if((homes16Owned&(1<<i))==0)continue;
                int add=Homes16Places.Homes16DayPay(i,homes16Up[i],homes16Limp[i]!=0);
                int cap=Homes16Places.Homes16TillCap(i,homes16Up[i]);
                int next=homes16Till[i]+add;
                homes16Till[i]=next>cap?cap:next;
            }
            Homes16Store();
        }

        void Homes16MaybeEvent()
        {
            if(homes16EventPlace>=0)return;
            if(homes16EventWait<Homes16EventGap)return;
            if(Valley.Paused)return;
            int owned=0;
            for(int i=0;i<Homes16Places.All.Length;i++)
                if(Homes16Places.All[i].kind==Homes16Places.Business&&(homes16Owned&(1<<i))!=0)owned++;
            if(owned<=0)return;
            int pick=(int)(Valley.Hash01(Valley.Frame,17)*owned);
            int seen=0,place=-1;
            for(int i=0;i<Homes16Places.All.Length;i++)
            {
                if(Homes16Places.All[i].kind!=Homes16Places.Business||(homes16Owned&(1<<i))==0)continue;
                if(seen==pick){place=i;break;}
                seen++;
            }
            if(place<0)return;
            int kind=1+(int)(Valley.Hash01(Valley.Frame,91)*3f);
            if(kind>3)kind=3;
            Homes16BeginEvent(place,kind);
        }

        internal void Homes16BeginEvent(int place,int kind)
        {
            homes16EventPlace=place;
            homes16EventKind=kind;
            homes16EventWait=0f;
            Homes16OfferBanner(Homes16Places.All[place].name+": "+Homes16Places.EventTitle[kind]);
        }

        void Homes16OfferBanner(string text)
        {
            if(string.IsNullOrEmpty(text)||homes16BannerWait<Homes16BannerGap)return;
            homes16Banner=text;
            homes16BannerWait=0f;
        }

        internal void Homes16Resolve(bool yes)
        {
            int i=homes16EventPlace;
            if(i<0||i>=Homes16Places.Count)return;
            int kind=homes16EventKind;
            int cap=Homes16Places.Homes16TillCap(i,homes16Up[i]);
            if(kind==Homes16Places.Late)
            {
                if(yes)
                {
                    int fee=Homes16Places.Homes16CourierFee(i);
                    if(!Homes16Pay(fee,"courier"))return;
                }
                else
                {
                    int loss=Mathf.Max(1,homes16Till[i]*30/100);
                    homes16Till[i]=Mathf.Max(0,homes16Till[i]-loss);
                    homes16Game.Homes16Tell("The till lost $"+loss);
                }
            }
            else if(kind==Homes16Places.Rush)
            {
                if(yes)
                {
                    int bonus=Mathf.Max(1,Homes16Places.Homes16DayPay(i,homes16Up[i],false)*40/100);
                    int next=homes16Till[i]+bonus;
                    homes16Till[i]=next>cap?cap:next;
                    homes16Game.Homes16Tell("Rush paid $"+bonus+" into the till");
                }
                else
                {
                    int loss=Mathf.Max(1,cap*10/100);
                    homes16Till[i]=Mathf.Max(0,homes16Till[i]-loss);
                    homes16Game.Homes16Tell("Turned away, till -$"+loss);
                }
            }
            else if(kind==Homes16Places.Broken)
            {
                if(yes)
                {
                    int fee=Homes16Places.Homes16RepairFee(i);
                    if(!Homes16Pay(fee,"repair"))return;
                    homes16Limp[i]=0;
                }
                else
                {
                    homes16Limp[i]=1;
                    homes16LimpAny=true;
                    homes16Game.Homes16Tell("Income halved until a repair");
                }
            }
            homes16EventPlace=-1;
            homes16EventKind=0;
            homes16EventWait=0f;
            Homes16Store();
        }

        int Homes16Find()
        {
            if(!homes16Game.Homes16Walking)return -1;
            var at=homes16Game.Homes16Player;
            int best=-1;float bestD=Homes16Reach*Homes16Reach;
            for(int i=0;i<Homes16Places.All.Length;i++)
            {
                float d=(Homes16Places.All[i].door-at).sqrMagnitude;
                if(d<bestD){bestD=d;best=i;}
            }
            return best;
        }

        void Homes16Open(int index)
        {
            homes16Near=index;
            homes16Game.Window16Open(Homes16Close);
            homes16Open=true;
            homes16Ask=false;
            Homes16MenuOpen(index);
        }

        internal void Homes16Close()
        {
            if(!homes16Open)return;
            homes16Open=false;
            i3Home.Close();
            homes16Ask=false;
            if(homes16Game!=null)homes16Game.Window16Close();
            Homes16Store();
        }

        internal void Homes16BeginSleep(float hour)
        {
            if(homes16Sleeping)return;
            homes16Sleeping=true;
            Homecoming.Fx76("house",homes16Game.StandingPoint(homes16Game.Homes16Player,1));
            homes16SleepTo=hour;
            homes16Fade=0f;
            Homes16Close();
        }

        void Homes16SleepStep(float real)
        {
            if(real<=0f)real=Valley.RealDt;
            homes16Fade+=real;
            if(homes16Fade>=Homes16FadeTime*.5f&&homes16Fade-real<Homes16FadeTime*.5f)
            {
                bool guest=homes16Game.Coop28Guest;
                if(guest)homes16Game.Sleep85(1,homes16Near,(int)homes16SleepTo);
                else Shops15Host.Shops15SleepTo(homes16SleepTo);
                homes16Game.Homes16Health=100f;
                if(!guest)homes16Game.Homes16Tell("Rested");
                Homes16Store();
            }
            if(homes16Fade>=Homes16FadeTime)homes16Sleeping=false;
        }

        void Homes16DrawWorld()
        {
            if(!homes16Paint||homes16Game.TownData==null||homes16Game.Homes16Clean&&!homes16Open)return;
            var data=homes16Game.TownData;
            var player=homes16Game.Homes16Player;
            for(int i=0;i<Homes16Places.All.Length;i++)
            {
                var beside=Homes16Places.Homes16Beside(i);
                if((beside-player).sqrMagnitude>Homes16Mark*Homes16Mark)continue;
                var world=data.World(beside,0f);
                if(!Valley.Visible(world,2.2f))continue;
                var toward=Homes16Places.All[i].park-Homes16Places.All[i].door;
                if(toward.sqrMagnitude<1e-4f)toward=new Vector2(1f,0f);
                var fwd=new Vector3(toward.x,0f,-toward.y);
                if(fwd.sqrMagnitude<1e-6f)fwd=Vector3.forward;
                var rot=Quaternion.LookRotation(fwd.normalized,Vector3.up);
                homes16Pose[i]=Matrix4x4.TRS(world,rot,Vector3.one);
                bool owned=(homes16Owned&(1<<i))!=0;
                bool home=Homes16Places.All[i].kind==Homes16Places.Home;
#if AMHERST_TESTS
                if(i==props32PreviewPlace)owned=props32PreviewOwned;
#endif
                int level=Valley.CamDistance2(world)<18*18?0:1;
                var board=owned?Realty32.Sold:home?Realty32.ForSale:Realty32.Business;
                Homes16Put(homes16Art[(int)Realty32.Post,level],homes16Paint,homes16Pose[i]);
                Homes16Put(homes16Art[(int)board,level],homes16Paint,homes16Pose[i]);
                Homes16Put(homes16Art[(int)Realty32.Mat,level],homes16Paint,Matrix4x4.TRS(data.World(beside,.0055f),rot,Vector3.one));
            }
        }

        Shown18 homes16Shown;
        void Homes16Put(Mesh mesh,Material material,Matrix4x4 pose)
        {
            if(mesh==null||material==null)return;
            if(!homes16Shown)homes16Shown=Shown18.New("Home signs",transform);
            homes16Shown.Put(mesh,material,pose);
        }

        void Homes16MakeWorld()
        {
            if(Valley.Headless)return;
            const string path="Props32Town/Realty";
            var model=Resources.Load<GameObject>(path);
            var paint=Resources.Load<Material>(path);
            if(!model||!paint){Debug.LogError("Missing real estate signs");return;}
            var parts=model.GetComponentsInChildren<MeshFilter>(true);
            for(int i=0;i<(int)Realty32.Count;i++){
                string key="Realty_"+(Realty32)i;
                foreach(var part in parts){
                    if(part.name==key+"_LOD0")homes16Art[i,0]=part.sharedMesh;
                    if(part.name==key+"_LOD1")homes16Art[i,1]=part.sharedMesh;
                }
                if(!homes16Art[i,0]||!homes16Art[i,1]){Debug.LogError("Missing real estate mesh "+key);return;}
            }
            homes16Paint=paint;
        }

        void Homes16Release()
        {
            if(homes16Shown){Destroy(homes16Shown.gameObject);homes16Shown=null;}
            homes16Paint=null;
            Array.Clear(homes16Art,0,homes16Art.Length);
            homes16Ready=false;
        }

        void Homes16Fail(Exception e)
        {
            homes16On=false;
            Homes16Close();
            Valley.Disable("homes",e.GetType().Name+": "+e.Message);
        }

        internal bool Homes16Pay(int dollars,string why)
        {
            if(dollars<=0)return false;
            if(homes16Game.StreetCash<dollars){homes16Game.Homes16Tell("Not enough cash");return false;}
            homes16Game.StreetPay(-dollars,why);
            return true;
        }

        internal bool Homes16Buy(int index)
        {
            if(index<0||index>=Homes16Places.Count)return false;
            if((homes16Owned&(1<<index))!=0)return false;
            int price=Homes16Places.All[index].price;
            if(!Homes16Pay(price,"deed"))return false;
            homes16Owned|=1<<index;
            homes16Ask=false;
            Homes16Store();
            homes16Game.Homes16Tell(Homes16Places.All[index].name);
            return true;
        }

        internal int Homes16Collect(int index)
        {
            if(index<0||index>=Homes16Places.Count)return 0;
            if(Homes16Places.All[index].kind!=Homes16Places.Business)return 0;
            if((homes16Owned&(1<<index))==0)return 0;
            int n=homes16Till[index];
            if(n<=0){homes16Game.Homes16Tell("The till is empty");return 0;}
            homes16Till[index]=0;
            homes16Taken[index]+=n;
            homes16Game.StreetPay(n,"till");
            Homecoming.Fx76("register",homes16Game.StandingPoint(Homes16Places.All[index].door,1),.7f);
            Homes16Store();
            homes16Game.Homes16Tell("Collected $"+n);
            return n;
        }

        internal bool Homes16Upgrade(int index)
        {
            if(index<0||(homes16Owned&(1<<index))==0)return false;
            if(Homes16Places.All[index].kind!=Homes16Places.Business)return false;
            int next=homes16Up[index];
            if(next>=3){homes16Game.Homes16Tell("Fully fitted");return false;}
            int price=Homes16Places.Homes16UpgradePrice(index,next);
            if(!Homes16Pay(price,"upgrade"))return false;
            homes16Up[index]=(byte)(next+1);
            Homes16Store();
            homes16Game.Homes16Tell(Homes16Places.UpgradeName[next]);
            return true;
        }

        void Homes16Load()
        {
            if(Homecoming.U4Save.Get(Homes16Key)==null)return;
            try
            {
                var bits=Homecoming.U4Save.Get(Homes16Key).Split('|');
                if(bits.Length<4)return;
                int.TryParse(bits[0],out homes16Owned);
                Homes16ReadInts(bits[1],homes16Till);
                Homes16ReadBytes(bits[2],homes16Up);
                Homes16ReadBytes(bits[3],homes16Limp);
                if(bits.Length>4)Homes16ReadInts(bits[4],homes16Taken);
                if(bits.Length>5)int.TryParse(bits[5],out homes16EventPlace);
                if(bits.Length>6)int.TryParse(bits[6],out homes16EventKind);
                homes16Owned&=(1<<Homes16Places.Count)-1;
                homes16LimpAny=false;
                for(int i=0;i<Homes16Places.Count;i++)
                {
                    homes16Till[i]=Mathf.Max(0,homes16Till[i]);
                    if(homes16Up[i]>3)homes16Up[i]=3;
                    if(homes16Limp[i]!=0)homes16LimpAny=true;
                }
                if(homes16EventPlace<0||homes16EventPlace>=Homes16Places.Count)homes16EventPlace=-1;
            }
            catch(Exception e){Debug.LogWarning("AMHERST homes save unreadable: "+e.Message);}
        }

        static void Homes16ReadInts(string packed,int[] into)
        {
            if(string.IsNullOrEmpty(packed))return;
            var p=packed.Split(',');
            for(int i=0;i<into.Length&&i<p.Length;i++)int.TryParse(p[i],out into[i]);
        }

        static void Homes16ReadBytes(string packed,byte[] into)
        {
            if(string.IsNullOrEmpty(packed))return;
            var p=packed.Split(',');
            for(int i=0;i<into.Length&&i<p.Length;i++)byte.TryParse(p[i],out into[i]);
        }

        void Homes16Store()
        {
            if(!homes16Ready)return;
            var till=Homes16Pack(homes16Till);
            var up=Homes16Pack(homes16Up);
            var limp=Homes16Pack(homes16Limp);
            var taken=Homes16Pack(homes16Taken);
            homes16Game.Street13StageCash();
            Homecoming.U4Save.Set(Homes16Key,homes16Owned+"|"+till+"|"+up+"|"+limp+"|"+taken+"|"+homes16EventPlace+"|"+homes16EventKind);
            Homecoming.U4Save.Flush();
        }

        static string Homes16Pack(int[] v)
        {
            var s=v[0].ToString();
            for(int i=1;i<v.Length;i++)s+=","+v[i];
            return s;
        }

        static string Homes16Pack(byte[] v)
        {
            var s=v[0].ToString();
            for(int i=1;i<v.Length;i++)s+=","+v[i];
            return s;
        }

#if AMHERST_TESTS
        System.Collections.IEnumerator Homes16ProbePlay()
        {
            int fails=0;
            void Line(bool pass,string what,int a,int b)
            {
                if(pass)Debug.Log("PROBE PASS "+what);
                else{fails++;Debug.Log("PROBE FAIL "+what+" "+a+" "+b);}
            }
            float wait=Time.time;
            while((homes16Game==null||!homes16Ready)&&Time.time-wait<20f)yield return null;
            Line(homes16Ready&&homes16Game!=null,"boot",homes16Ready?1:0,homes16Game!=null?1:0);

            int homes=0,shops=0;
            for(int i=0;i<Homes16Places.All.Length;i++)
            {
                if(Homes16Places.All[i].kind==Homes16Places.Home)homes++;
                else if(Homes16Places.All[i].kind==Homes16Places.Business)shops++;
            }
            Line(Homes16Places.Homes16PriceOk()&&homes==6&&shops==8,"places",homes,shops);
            var first=Homes16Places.All[0].door;
            Line(Mathf.Abs(first.x+561.8f)<.01f&&Mathf.Abs(first.y-1094.9f)<.01f,"doors",(int)first.x,(int)first.y);
            int day0=Homes16Places.Homes16DayPay(6,0,false);
            float mins=Homes16Places.All[6].price/(float)day0*48f;
            Line(mins>560f&&mins<592f,"payback",(int)mins,day0);

            var own=new List<Vector2>(16);
            var sale=new List<Vector2>(16);
            Homes16Marks(own,sale);
            Line(sale.Count+own.Count==14,"marks for sale",sale.Count,own.Count);

            if(homes16Game!=null)homes16Game.StreetPay(400000,"probe");
            yield return Homes16ProbeVisit(0,"home",Line);
            yield return Homes16ProbeVisit(6,"wash",Line);

            int cash0=homes16Game!=null?homes16Game.StreetCash:0;
            int poor=0;
            if(homes16Game!=null)
            {
                int keep=homes16Game.StreetCash;
                if(keep>0)homes16Game.StreetPay(-keep,"probe empty");
                poor=homes16Game.StreetCash;
                Homes16Buy(1);
                Line(homes16Game.StreetCash==0&&(homes16Owned&(1<<1))==0,"broke buy",homes16Game.StreetCash,homes16Owned);
                homes16Game.StreetPay(keep,"probe restore");
            }
            else Line(false,"broke buy",poor,cash0);

            Homes16Marks(own,sale);
            Line(own.Count>=1&&sale.Count==14-own.Count,"marks owned",own.Count,sale.Count);

            Line(fails==0,"homes16",fails,0);
            Application.Quit();
        }

        System.Collections.IEnumerator Homes16ProbeVisit(int index,string tag,Action<bool,string,int,int> line)
        {
            float began=Time.time;
            if(homes16Game==null){line(false,tag+" place",-1,0);yield break;}
            var door=Homes16Places.All[index].door;
            homes16Game.Teleport(door,0);
            homes16Game.Homes16OnFoot();
            yield return null;
            homes16Game.Homes16OnFoot();
            float walk=Time.time;
            while((homes16Game.Homes16Player-door).sqrMagnitude>2.2f*2.2f&&Time.time-walk<8f)
            {
                var p=homes16Game.Homes16Player;
                var step=Vector2.MoveTowards(p,door,1.4f);
                homes16Game.Teleport(step,0);
                homes16Game.Homes16OnFoot();
                yield return null;
            }
            line(homes16Game.Homes16Walking&&(homes16Game.Homes16Player-door).sqrMagnitude<Homes16Reach*Homes16Reach,
                tag+" walk",(int)Vector2.Distance(homes16Game.Homes16Player,door),(int)(Time.time-began));
            homes16Near=Homes16Find();
            if(homes16Game.Homes16Testing)
            {
                homes16Game.Homes16CastClear();
                homes16Game.Homes16CastTap(Actions.Legacy(Cmd.Interact));
                yield return null;
                homes16Game.Homes16CastClear();
                yield return null;
            }
            line(homes16Open&&homes16Near==index,tag+" E",homes16Open?1:0,index);
            if(!homes16Open&&homes16Near==index)Homes16Open(index);
            if(!homes16Open){line(false,tag+" buy",0,index);yield break;}

            int cash0=homes16Game.StreetCash;
            int price=Homes16Places.All[index].price;
            i3Home.ProbeSubmit("buy");
            bool asked=homes16Ask;
            yield return null;
            i3Home.ProbeSubmit("confirm");
            line(asked&&(homes16Owned&(1<<index))!=0&&homes16Game.StreetCash==cash0-price,tag+" buy",homes16Game.StreetCash,cash0-price);

            yield return null;
            if(Homes16Places.All[index].kind==Homes16Places.Home)
            {
                homes16Game.Homes16Health=40f;
                float health0=homes16Game.Homes16Health;
                float hour0=Valley.Hour;
                float want=Mathf.Abs(hour0-12f)<.4f?18f:12f;
                i3Home.ProbeSubmit(want==12f?"hour-1":"hour-2");
                i3Home.ProbeSubmit("sleep");
                float sleep=Time.time;
                while(homes16Sleeping&&Time.time-sleep<6f)yield return null;
                yield return null;
                yield return null;
                float hour1=Valley.Hour;
                float dh=Mathf.Abs(hour1-want);
                if(dh>12f)dh=24f-dh;
                line(dh<1.2f&&homes16Game.Homes16Health>health0+20f,tag+" sleep",(int)(hour1*10),(int)homes16Game.Homes16Health);
            }
            else
            {
                int till0=homes16Till[index];
                Homes16NewDay();
                int day=Homes16Places.Homes16DayPay(index,0,false);
                line(homes16Till[index]==Mathf.Min(till0+day,Homes16Places.Homes16TillCap(index,0)),tag+" day",homes16Till[index],day);
                int cash1=homes16Game.StreetCash;
                int got=homes16Till[index];
                i3Home.ProbeSubmit("collect");
                line(got>0&&homes16Game.StreetCash==cash1+got&&homes16Till[index]==0,tag+" collect",homes16Game.StreetCash,got);

                Homes16NewDay();
                int before=homes16Till[index];
                Homes16BeginEvent(index,Homes16Places.Late);
                yield return null;
                i3Home.ProbeSubmit("no");
                line(homes16Till[index]<before&&homes16EventPlace<0,tag+" late",homes16Till[index],before);

                int up0=homes16Up[index];
                int cash2=homes16Game.StreetCash;
                int upPrice=Homes16Places.Homes16UpgradePrice(index,0);
                i3Home.ProbeSubmit("upgrade");
                line(homes16Up[index]==up0+1&&homes16Game.StreetCash==cash2-upPrice,tag+" upgrade",homes16Up[index],homes16Game.StreetCash);
            }
            if(homes16Open)i3Home.ProbeSubmit("close");
            line(Time.time-began<28f,tag+" time",(int)((Time.time-began)*10),280);
        }
#endif
    }
}
