using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Street chance encounters. Starts itself; play, errands and missions hooks are taken.
// Off with -noevents. Probe: -events16Probe. Digit0 helps, Minus keeps or declines, 1-3 answer.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool Events16Alive=>ready&&data!=null&&town!=null;
        internal bool Events16Walking=>walking;
        internal bool Events16Clean=>cleanFrame;
        internal int Events16Page=>page;
        internal bool Events16PhoneUp=>up14;
        internal bool Events16Aboard=>aboard14;
        internal bool Events16PhoneOver=>Over14();
        internal bool Events16Mask(Key key)=>Mask14(key);
        internal bool Events16Tap(Key key)=>Tap(key);
        internal bool Events16Held(Key key)=>Held(key);
        internal float Events16Speed=>speed;
        internal Vector2 Events16Player=>player;
        internal float Events16Heading=>heading;
        internal int Events16Impacts=>crash8Impacts;
        internal float Events16LastDv=>crash8LastDv;
        internal bool Events16Guest=>coop16Client;
        internal bool Events16MissionBusy=>missions13!=null&&missions13.State!=Activities.State.Idle;
        internal void Events16Tell(string message,float seconds=3)=>Tell(message,seconds);
        internal bool Events16Resident(Vector2 map)=>town!=null&&town.Tile(map)!=null;
        internal bool Events16Clear(Vector2 at)=>town!=null&&!town.Blocked(at,.35f)&&!town.InBuilding(at);
        internal void Events16OnFoot(){
            if(walking)return;
            speed=0;ToggleCar();
            if(!walking){ParkPhysics();parked=player;parkedHeading=heading;walking=true;bodyAngle=heading;}
        }
        internal void Events16Board(){
            if(!walking)return;
            ToggleCar();
        }
        internal void Events16CastTap(Key key){castTaps.Add(key);}
        internal void Events16CastClear(){castTaps.Clear();}
        internal bool Events16Testing=>testing;
        internal Mesh Events16Shell(int type)=>town!=null?town.Street13Shell(type):null;
    }

    public sealed partial class Side15Host
    {
        internal static bool Events16SideBusy=>side15Live!=null&&(side15Live.side15JobOn||side15Live.side15RaceOn);
    }

    [DefaultExecutionOrder(90)]
    public sealed partial class Events16Host:MonoBehaviour
    {
        internal const int Events16KindCount=10;
        internal const int Events16Bag=0,Events16Stranded=1,Events16Visitor=2,Events16Dog=3,Events16Wallet=4;
        internal const int Events16Music=5,Events16Sprint=6,Events16Crates=7,Events16Student=8,Events16Taxi=9;
        internal const int Events16FolkMax=10,Events16PropMax=8;
        const string Events16SaveKey="amherst.events.v1";
        const Key Events16HelpKey=Key.Digit0,Events16AltKey=Key.Minus;
        static readonly Key[] Events16AskKeys={Key.Digit1,Key.Digit2,Key.Digit3};
        const float Events16Near=22f,Events16Ignore=90f,Events16Leave=250f;
        const float Events16WaitMin=240f,Events16WaitMax=540f;
        static Events16Host events16Live;
        static readonly Color Events16Ink=new Color(.045f,.092f,.136f,.95f);
        static readonly Color Events16Milk=new Color(1,.956f,.838f);
        static readonly Color Events16Gold=new Color(1,.745f,.234f);
        static readonly Color Events16Mint=new Color(.34f,.906f,.814f);
        static readonly Color Events16Mute=new Color(.68f,.765f,.77f);
        static readonly Color Events16Shade=new Color(.018f,.03f,.044f,.88f);
        static readonly string[] Events16KindName={
            "bag","stranded","visitor","dog","wallet","music","sprint","crates","student","taxi"
        };

        internal static Events16Host Live=>events16Live;

        Homecoming events16Game;
        bool events16On,events16Ready,events16Fault,events16Probe,events16Logged,events16Held;
        bool events16LiveOn,events16Joined,events16MarkOn;
        int events16Kind=-1,events16Last=-1,events16Phase,events16Rep,events16FolkN,events16PropN;
        int events16Cash0,events16Ask,events16AskRight,events16Got,events16Hits,events16Stake;
        float events16Wait,events16Age,events16Play,events16SayLeft,events16SaveClock,events16Scale=1,events16W=1280,events16H=720;
        float events16Limit,events16Beat;
        Vector2 events16At,events16Goal,events16Home,events16Mark,events16LastMap=new Vector2(1e9f,1e9f);
        Vector2 events16Corner;
        string events16Near="",events16Say="",events16Who="",events16GoalLine="";
        string events16Ask0="",events16Ask1="",events16Ask2="",events16AskQ="";
        GUIStyle events16Label;
        Font events16Normal,events16Bold;
        Material events16Lit,events16Glow,events16Dark;
        readonly Material[] events16Paint=new Material[6];
        Mesh events16Cube,events16Ball,events16Ring,events16Spike;
        readonly Events16Folk[] events16Folk=new Events16Folk[Events16FolkMax];
        readonly Events16Prop[] events16Prop=new Events16Prop[Events16PropMax];
        readonly List<Vector2> events16Marks=new List<Vector2>(8);
        readonly int[] events16Stop=new int[3];

        internal struct Events16Folk
        {
            public bool on,aboard,down;
            public byte role;
            public Vector2 at,goal;
            public float face,pace,wait;
            public Color tint;
        }
        internal struct Events16Prop
        {
            public bool on;
            public byte kind;
            public Vector2 at;
            public float face,speed,travel;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Events16Boot(){
            if(events16Live!=null)return;
            bool probe=Valley.Has("-events16Probe");
            if(!probe&&Valley.Off("events"))return;
            var go=new GameObject("Street events");
            DontDestroyOnLoad(go);
            events16Live=go.AddComponent<Events16Host>();
            events16Live.events16Probe=probe;
        }

        void Awake(){
            events16Normal=Resources.Load<Font>("barlow600");
            events16Bold=Resources.Load<Font>("barlow800");
            events16Label=new GUIStyle{clipping=TextClipping.Clip,padding=new RectOffset(),wordWrap=false};
            for(int i=0;i<Events16FolkMax;i++)events16Folk[i]=default;
            if(!Valley.Testing)Events16Load();
        }

        void Update(){
            if(events16Fault)return;
            try{Events16Tick();}
            catch(Exception e){Events16Fail(e);}
        }

        void LateUpdate(){
            if(events16Fault||!events16Ready)return;
            try{
                Events16DrawWorld();
                if(!Valley.Testing){
                    events16SaveClock+=Valley.RealDt;
                    if(events16SaveClock>12){events16SaveClock=0;Events16Save();}
                }
            }catch(Exception e){Events16Fail(e);}
        }

        void OnGUI(){
            if(events16Fault||!events16Ready||Event.current==null||Event.current.type!=EventType.Repaint)return;
            try{Events16DrawHud();}
            catch(Exception e){Events16Fail(e);}
        }

        void OnApplicationQuit(){if(!Valley.Testing)Events16Save();}
        void OnApplicationFocus(bool focus){if(!focus&&!Valley.Testing)Events16Save();}

        void OnDestroy(){
            Events16Dispose();
            if(events16Live==this)events16Live=null;
        }

        void Events16Fail(Exception e){
            if(events16Fault)return;
            events16Fault=true;
            Valley.Disable("events",e.GetType().Name+": "+e.Message);
            Debug.LogException(e);
            Events16Clear("fault");
            if(events16Probe){
                Debug.Log("PROBE FAIL events boot 1 0");
                Application.Quit();
            }
        }

        void Events16Tick(){
            var game=Homecoming.Game;
            if(game==null||!game.Events16Alive){
                if(events16Ready)Events16ResetLocal();
                events16Game=null;
                return;
            }
            if(events16Game!=game){events16Game=game;events16Ready=false;}
            if(!events16Ready){Events16Start(game);return;}
            if(Valley.Off("events")&&!events16Probe)return;
            if(game.Events16Guest){
                if(events16LiveOn)Events16Clear("guest");
                return;
            }
            Events16WatchPlace(game);
            float dt=Valley.Paused?0:Valley.Dt;
            if(events16SayLeft>0&&dt>0)events16SayLeft-=dt;
            if(Valley.Paused||game.Events16Clean||Valley.Page!=0)return;
            if(!events16Probe)Events16ReadKeys(game);
            if(events16LiveOn)Events16LiveTick(game,dt);
            else if(!events16Probe)Events16Director(game,dt);
        }

        void Events16Start(Homecoming game){
            events16On=!Valley.Off("events")||events16Probe;
            if(!events16On)return;
            Events16MakeMeshes();
            events16Wait=Events16NextWait(3);
            events16Ready=true;
            if(!events16Logged){
                events16Logged=true;
                Debug.Log("AMHERST events ready: kinds "+Events16KindCount+" reputation "+events16Rep);
            }
        }

        void Events16ResetLocal(){
            Events16Clear("left the place");
            events16LastMap=new Vector2(1e9f,1e9f);
        }

        void Events16WatchPlace(Homecoming game){
            var map=game.Events16Player;
            if(!events16Probe&&(map-events16LastMap).sqrMagnitude>90*90&&events16LastMap.x<1e8f)Events16ResetLocal();
            events16LastMap=map;
        }

        bool Events16Busy(Homecoming game){
            if(game.Events16MissionBusy)return true;
            if(Side15Host.Events16SideBusy)return true;
            if(game.StreetStars>0)return true;
            if(game.Events16Aboard)return true;
            return false;
        }

        bool Events16Menu(Homecoming game){
            return Valley.Page!=0||Valley.Paused||game.Events16Clean||game.Events16PhoneUp||game.Events16PhoneOver;
        }

        void Events16Director(Homecoming game,float dt){
            if(dt<=0||Events16Busy(game)||Events16Menu(game))return;
            events16Wait-=dt;
            if(events16Wait>0)return;
            events16Wait=Events16NextWait(Valley.Frame);
            int kind=Events16PickKind(game);
            if(kind<0)return;
            if(!Events16FindSpot(game,out var spot,out var face))return;
            Events16Begin(game,kind,spot,face,false);
        }

        float Events16NextWait(int salt){
            float u=Valley.Hash01(salt,events16Rep+17);
            return Mathf.Lerp(Events16WaitMin,Events16WaitMax,u);
        }

        int Events16PlaceBand(Homecoming game,Vector2 map){
            var d=game.DistrictOf(map);
            if(d==Valley.District.Downtown||d==Valley.District.Commercial||d==Valley.District.College)return 0;
            if(d==Valley.District.Campus)return 1;
            if(d==Valley.District.Residential||d==Valley.District.Home)return 2;
            return 3;
        }

        int Events16PickKind(Homecoming game){
            int band=Events16PlaceBand(game,game.Events16Player);
            float hour=Valley.Hour;
            int weather=Valley.Weather;
            int best=-1,bestW=0;
            for(int k=0;k<Events16KindCount;k++){
                if(k==events16Last)continue;
                int w=Events16Weight(k,band,hour,weather,events16Rep);
                if(w<=0)continue;
                int roll=Valley.HashInt(Valley.Frame*13+k*7+events16Rep,100);
                int score=w*10+roll;
                if(score>bestW){bestW=score;best=k;}
            }
            return best;
        }

        internal static int Events16Weight(int kind,int band,float hour,int weather,int rep){
            bool day=hour>=7.2f&&hour<19.4f;
            bool morn=hour>=7.4f&&hour<16.2f;
            bool eve=hour>=16.5f||hour<6.2f;
            bool wet=weather==2||weather==3;
            int w=0;
            switch(kind){
                case Events16Bag:w=(band<=2&&day)?8:2;break;
                case Events16Stranded:w=wet?10:5;break;
                case Events16Visitor:w=(band<=1&&day)?8:1;break;
                case Events16Dog:w=(band>=1)?7:3;break;
                case Events16Wallet:w=(band<=2)?6:2;break;
                case Events16Music:w=(!wet&&day&&band<=1)?8:0;break;
                case Events16Sprint:w=(!wet&&day&&band<=2)?6:1;break;
                case Events16Crates:w=(band==3&&hour>=6f&&hour<19f)?10:0;break;
                case Events16Student:w=(band<=1&&morn)?9:0;break;
                case Events16Taxi:w=(band==0&&eve)?8:1;break;
            }
            if(rep<=-25){
                if(kind==Events16Taxi||kind==Events16Bag)w+=5;
                if(kind==Events16Music||kind==Events16Visitor)w=Mathf.Max(0,w-4);
            }else if(rep>=25){
                if(kind==Events16Visitor||kind==Events16Dog||kind==Events16Stranded)w+=3;
                if(kind==Events16Taxi)w=Mathf.Max(0,w-3);
            }
            return w;
        }

        bool Events16FindSpot(Homecoming game,out Vector2 spot,out float face){
            spot=game.Events16Player;face=game.Events16Heading;
            var here=game.Events16Player;
            var ahead=WorldData.Direction(game.Events16Heading);
            for(int i=0;i<14;i++){
                float dist=Mathf.Lerp(60f,140f,Valley.Hash01(Valley.Frame+i,41));
                float side=(Valley.Hash01(Valley.Frame+i,73)-.5f)*18f;
                var guess=here+ahead*dist+new Vector2(-ahead.y,ahead.x)*side;
                if(!Events16Plant(game,guess,out var at))continue;
                float d=Vector2.Distance(here,at);
                if(d<60f||d>140f)continue;
                var world=game.TownData.World(at,1.1f);
                if(Valley.Visible(world,3.2f))continue;
                spot=at;face=WorldData.Heading(here-at);
                return true;
            }
            return false;
        }

        internal bool Events16Plant(Homecoming game,Vector2 guess,out Vector2 at){
            at=guess;
            if(!game.Events16Resident(guess))return false;
            if(game.SidewalkNear(guess,out var walk)&&game.Events16Resident(walk)){at=walk;return game.Events16Clear(at)||game.TownView.Paving(at)==2;}
            if(game.RoadNear(guess,out var road)){
                var axis=WorldData.Direction(road.heading);
                var n=new Vector2(-axis.y,axis.x);
                var side=guess-road.point;
                if(Vector2.Dot(n,side)<0)n=-n;
                at=road.point+n*(road.width+1.4f);
                return game.Events16Resident(at)&&!game.TownView.InBuilding(at);
            }
            return false;
        }

        void Events16ReadKeys(Homecoming game){
            if(Valley.Testing||game.Events16PhoneUp||game.Events16Aboard||game.Events16PhoneOver)return;
            if(!events16LiveOn)return;
            float dist=Vector2.Distance(game.Events16Player,events16At);
            bool near=dist<Events16Near||events16Joined;
            if(!near)return;
            if(!game.Events16Mask(Events16HelpKey)&&game.Events16Tap(Events16HelpKey))Events16Help(game);
            if(!game.Events16Mask(Events16AltKey)&&game.Events16Tap(Events16AltKey))Events16Alt(game);
            if(events16Kind==Events16Visitor&&events16Phase==2){
                for(int i=0;i<3;i++)if(!game.Events16Mask(Events16AskKeys[i])&&game.Events16Tap(Events16AskKeys[i]))Events16Answer(game,i);
            }
        }

        internal void Events16Begin(Homecoming game,int kind,Vector2 at,float face,bool force){
            Events16Clear("fresh");
            events16Kind=kind;events16Last=kind;events16LiveOn=true;events16Joined=false;
            events16Phase=0;events16Age=0;events16Play=0;events16Got=0;events16Hits=0;events16Ask=0;events16AskRight=0;
            events16At=at;events16Home=at;events16Mark=at;events16Goal=at;events16MarkOn=true;
            events16Cash0=game.StreetCash;
            events16Near="";events16GoalLine="";events16Say="";events16Who="";
            Events16SpawnKind(game,kind,at,face);
            Events16Greet(game,kind);
            if(force)events16Joined=false;
        }

        void Events16LiveTick(Homecoming game,float dt){
            if(dt<=0)return;
            events16Age+=dt;
            if(events16Joined)events16Play+=dt;
            float far=Vector2.Distance(game.Events16Player,events16At);
            if(!events16Joined){
                if(events16Age>=Events16Ignore||far>=Events16Leave){Events16Clear("ignored");return;}
            }else if(far>=Events16Leave+40f){Events16FailKind(game,"left");return;}
            if(Events16Busy(game)&&!events16Joined){Events16Clear("busy");return;}
            Events16KindTick(game,dt);
            Events16FolkTick(game,dt);
            Events16PropTick(game,dt);
            Events16RefreshNear(game);
        }

        void Events16RefreshNear(Homecoming game){
            float d=Vector2.Distance(game.Events16Player,events16Mark);
            if(d>Events16Near&&!events16Joined){events16Near="";return;}
            events16Near=Events16NearText();
        }

        internal void Events16Say(string who,string line,float seconds){
            events16Who=who??"";
            events16Say=line??"";
            events16SayLeft=seconds;
        }

        internal void Events16Pay(Homecoming game,int dollars,string why){
            if(dollars==0||game==null)return;
            if(dollars<0&&game.StreetCash<-dollars)return;
            game.StreetPay(dollars,why);
        }

        internal int Events16Tip(int basePay){
            return Mathf.Clamp(basePay+events16Rep/12,Mathf.Max(4,basePay-8),basePay+18);
        }

        internal void Events16AddRep(int delta){
            events16Rep=Mathf.Clamp(events16Rep+delta,-100,100);
        }

        internal int Events16FolkAdd(byte role,Vector2 at,float face,Color tint){
            for(int i=0;i<Events16FolkMax;i++){
                if(events16Folk[i].on)continue;
                events16Folk[i]=new Events16Folk{on=true,role=role,at=at,goal=at,face=face,pace=0,tint=tint};
                events16FolkN++;
                return i;
            }
            return -1;
        }

        internal int Events16PropAdd(byte kind,Vector2 at,float face){
            for(int i=0;i<Events16PropMax;i++){
                if(events16Prop[i].on)continue;
                events16Prop[i]=new Events16Prop{on=true,kind=kind,at=at,face=face};
                events16PropN++;
                return i;
            }
            return -1;
        }

        internal void Events16FolkDrop(int i){
            if((uint)i>=Events16FolkMax||!events16Folk[i].on)return;
            events16Folk[i]=default;
            events16FolkN=Mathf.Max(0,events16FolkN-1);
        }

        internal void Events16PropDrop(int i){
            if((uint)i>=Events16PropMax||!events16Prop[i].on)return;
            events16Prop[i]=default;
            events16PropN=Mathf.Max(0,events16PropN-1);
        }

        void Events16FolkTick(Homecoming game,float dt){
            var player=game.Events16Player;
            for(int i=0;i<Events16FolkMax;i++){
                if(!events16Folk[i].on)continue;
                if(events16Folk[i].aboard){events16Folk[i].at=player;continue;}
                if(events16Folk[i].down)continue;
                var to=events16Folk[i].goal;
                float pace=events16Folk[i].pace;
                if(pace<=.05f){
                    var v=player-events16Folk[i].at;
                    if(v.sqrMagnitude<64f&&v.sqrMagnitude>.2f)
                        events16Folk[i].face+=Mathf.Clamp(Events16Angle(events16Folk[i].face,WorldData.Heading(v)),-3f*dt,3f*dt);
                    continue;
                }
                Events16Walk(game,ref events16Folk[i].at,ref events16Folk[i].face,to,pace,dt);
            }
        }

        void Events16PropTick(Homecoming game,float dt){
            for(int i=0;i<Events16PropMax;i++){
                if(!events16Prop[i].on||events16Prop[i].kind!=3)continue;
                float step=events16Prop[i].speed*dt;
                var to=events16Home-events16Prop[i].at;
                if(to.sqrMagnitude>.2f){
                    events16Prop[i].face=WorldData.Heading(to);
                    float left=to.magnitude;
                    events16Prop[i].at+=to/left*Mathf.Min(left,step);
                    events16Prop[i].travel+=step;
                }
            }
        }

        internal bool Events16Walk(Homecoming game,ref Vector2 at,ref float face,Vector2 to,float pace,float dt){
            var v=to-at;float left=v.magnitude;
            if(left<.4f)return true;
            float step=Mathf.Min(left,pace*dt),want=WorldData.Heading(v);
            for(int i=0;i<5;i++){
                float turn=want+(i==0?0:(i+1)/2*((i&1)==1?.75f:-.75f));
                var next=at+WorldData.Direction(turn)*step;
                if(game.Events16Clear(next)||i==4){
                    at=next;face+=Mathf.Clamp(Events16Angle(face,turn),-8f*dt,8f*dt);
                    return false;
                }
            }
            return false;
        }

        static float Events16Angle(float from,float to)=>Mathf.DeltaAngle(from*Mathf.Rad2Deg,to*Mathf.Rad2Deg)*Mathf.Deg2Rad;

        internal void Events16Clear(string why){
            for(int i=0;i<Events16FolkMax;i++)events16Folk[i]=default;
            for(int i=0;i<Events16PropMax;i++)events16Prop[i]=default;
            events16FolkN=0;events16PropN=0;
            events16LiveOn=false;events16Joined=false;events16MarkOn=false;
            events16Kind=-1;events16Phase=0;events16Near="";events16Say="";events16Who="";events16GoalLine="";
            events16AskQ="";events16Ask0=events16Ask1=events16Ask2="";
            events16Marks.Clear();
            events16SayLeft=0;
        }

        internal int Events16PeopleLive{
            get{
                int n=0;
                for(int i=0;i<Events16FolkMax;i++)if(events16Folk[i].on)n++;
                for(int i=0;i<Events16PropMax;i++)if(events16Prop[i].on)n++;
                return n;
            }
        }
        internal bool Events16Active=>events16LiveOn;
        internal int Events16KindNow=>events16Kind;
        internal int Events16PhaseNow=>events16Phase;
        internal int Events16RepNow=>events16Rep;
        internal Vector2 Events16MarkNow=>events16Mark;
        internal Vector2 Events16HomeNow=>events16Home;
        internal Vector2 Events16GoalNow=>events16Goal;
        internal bool Events16JoinedNow=>events16Joined;
        internal string Events16NearNow=>events16Near;
        internal string Events16SayNow=>events16Say;
        internal int Events16AskNow=>events16Ask;
        internal int Events16GotNow=>events16Got;
        internal Vector2 Events16CornerNow=>events16Corner;
        internal void Events16SetRep(int v){events16Rep=Mathf.Clamp(v,-100,100);}

        internal int Events16FindFolk(byte role){
            for(int i=0;i<Events16FolkMax;i++)if(events16Folk[i].on&&events16Folk[i].role==role)return i;
            return -1;
        }

        internal Vector2 Events16FolkAt(int i)=> (uint)i<Events16FolkMax?events16Folk[i].at:events16At;

        public static void Events16Marks(List<Vector2> spots){
            if(spots==null)return;
            spots.Clear();
            var host=events16Live;
            if(host==null||!host.events16Ready||!host.events16LiveOn||!host.events16MarkOn)return;
            if(host.events16Game!=null&&host.events16Game.Events16Guest)return;
            spots.Add(host.events16Mark);
            if((host.events16Goal-host.events16Mark).sqrMagnitude>16f)spots.Add(host.events16Goal);
        }

        void Events16DrawWorld(){
            if(!events16Ready||events16Game==null||Valley.Off("events")&&!events16Probe)return;
            if(events16Game.Events16Clean||events16Game.Events16Guest)return;
            if(!events16LiveOn)return;
            var data=events16Game.TownData;
            if(data==null)return;
            if(events16MarkOn){
                var at=data.World(events16Mark,.02f+Mathf.Sin(Valley.Time*3.1f)*.02f);
                if(Valley.Visible(at,2f)){
                    var pose=Matrix4x4.TRS(at,Quaternion.Euler(0,Valley.Time*28f,0),new Vector3(1.15f,1f,1.15f));
                    Events16Put(events16Ring,events16Glow,pose);
                }
                if((events16Goal-events16Mark).sqrMagnitude>16f){
                    var g=data.World(events16Goal,.02f);
                    if(Valley.Visible(g,2f))
                        Events16Put(events16Ring,events16Glow,Matrix4x4.TRS(g,Quaternion.identity,new Vector3(.9f,1f,.9f)));
                }
            }
            for(int i=0;i<Events16FolkMax;i++){
                if(!events16Folk[i].on||events16Folk[i].aboard)continue;
                Events16DrawFolk(data,events16Folk[i]);
            }
            for(int i=0;i<Events16PropMax;i++){
                if(!events16Prop[i].on)continue;
                Events16DrawProp(data,events16Prop[i]);
            }
        }

        void Events16DrawFolk(WorldData data,in Events16Folk f){
            var foot=data.World(f.at,0);
            if(!Valley.Visible(foot+Vector3.up,2.2f))return;
            var turn=Quaternion.Euler(0,f.face*Mathf.Rad2Deg,0);
            if(f.down)turn*=Quaternion.Euler(-80,0,0);
            if(f.role==4){
                Events16Put(events16Ball,events16Paint[3],Matrix4x4.TRS(foot+Vector3.up*.28f,turn,new Vector3(.28f,.22f,.46f)));
                Events16Put(events16Ball,events16Paint[3],Matrix4x4.TRS(foot+turn*new Vector3(0,.42f,.28f),turn,new Vector3(.18f,.16f,.18f)));
                Events16Put(events16Cube,events16Dark,Matrix4x4.TRS(foot+turn*new Vector3(0,.46f,.4f),turn,new Vector3(.06f,.05f,.1f)));
                return;
            }
            int paint=f.role==1?4:f.role==2?1:f.role==5?2:0;
            Events16Put(events16Cube,events16Paint[paint],Matrix4x4.TRS(foot+Vector3.up*.72f,turn,new Vector3(.38f,.9f,.24f)));
            Events16Put(events16Ball,events16Paint[5],Matrix4x4.TRS(foot+Vector3.up*1.38f,turn,new Vector3(.22f,.24f,.22f)));
            if(f.role==5)Events16Put(events16Cube,events16Paint[2],Matrix4x4.TRS(foot+turn*new Vector3(.22f,.7f,.12f),turn,new Vector3(.08f,.42f,.06f)));
        }

        void Events16DrawProp(WorldData data,in Events16Prop p){
            var foot=data.World(p.at,0);
            if(!Valley.Visible(foot+Vector3.up*.4f,2.4f))return;
            var turn=Quaternion.Euler(0,p.face*Mathf.Rad2Deg,0);
            if(p.kind==1){
                Events16Put(events16Cube,events16Paint[2],Matrix4x4.TRS(foot+Vector3.up*.22f,turn,new Vector3(.42f,.36f,.42f)));
            }else if(p.kind==2){
                Events16Put(events16Cube,events16Dark,Matrix4x4.TRS(foot+Vector3.up*.04f,turn,new Vector3(.16f,.04f,.22f)));
            }else if(p.kind==3){
                var shell=events16Game!=null?events16Game.Events16Shell(0):null;
                if(shell!=null)Events16Put(shell,events16Paint[1],Matrix4x4.TRS(foot,turn,Vector3.one));
                else Events16Put(events16Cube,events16Paint[1],Matrix4x4.TRS(foot+Vector3.up*.55f,turn,new Vector3(1.7f,.7f,3.6f)));
            }else if(p.kind==4){
                Events16Put(events16Cube,events16Paint[4],Matrix4x4.TRS(foot+Vector3.up*.5f,turn,new Vector3(1.6f,.65f,3.4f)));
            }
        }

        static void Events16Put(Mesh mesh,Material material,Matrix4x4 pose){
            if(mesh==null||material==null)return;
            Graphics.RenderMesh(new RenderParams(material){receiveShadows=true,shadowCastingMode=ShadowCastingMode.On},mesh,0,pose);
        }

        void Events16DrawHud(){
            if(events16Game==null||events16Game.Events16Clean||events16Game.Events16Guest)return;
            if(Valley.Off("events")&&!events16Probe)return;
            events16Scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            events16W=Screen.width/events16Scale;events16H=Screen.height/events16Scale;
            var keep=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(events16Scale,events16Scale,1));
            if(Valley.Page==0)Events16DrawPlay();
            GUI.matrix=keep;
        }

        void Events16DrawPlay(){
            if(events16LiveOn&&events16Near.Length>0){
                float x=26,y=228,w=300;
                Events16Fill(x,y,w,36,Events16Shade);
                Events16Fill(x,y,3,36,Events16Gold);
                Events16Text(events16Near,x+12,y+4,w-20,28,14,Events16Milk,events16Bold);
            }
            if(events16LiveOn&&events16Joined&&events16GoalLine.Length>0){
                float x=26,y=268,w=300;
                Events16Fill(x,y,w,28,Events16Shade);
                Events16Text(events16GoalLine,x+12,y+2,w-20,24,13,Events16Mint,events16Normal);
            }
            if(events16SayLeft>0&&events16Say.Length>0){
                float low=events16H-168;
                Events16Fill(events16W*.5f-290,low-78,580,72,Events16Shade);
                Events16Text(events16Who,events16W*.5f-274,low-74,548,20,13,Events16Mint,events16Bold);
                Events16Text(events16Say,events16W*.5f-274,low-52,548,40,16,Events16Milk,events16Normal);
            }
            if(events16Kind==Events16Visitor&&events16Phase==2&&events16AskQ.Length>0){
                float top=events16H-268;
                Events16Fill(events16W*.5f-290,top,580,28,Events16Shade);
                Events16Text(events16AskQ,events16W*.5f-278,top,556,28,15,Events16Gold,events16Bold);
                Events16Fill(events16W*.5f-290,top+30,580,24,Events16Shade);
                Events16Text("1  "+events16Ask0,events16W*.5f-278,top+30,556,24,14,Events16Milk,events16Normal);
                Events16Fill(events16W*.5f-290,top+54,580,24,Events16Shade);
                Events16Text("2  "+events16Ask1,events16W*.5f-278,top+54,556,24,14,Events16Milk,events16Normal);
                Events16Fill(events16W*.5f-290,top+78,580,24,Events16Shade);
                Events16Text("3  "+events16Ask2,events16W*.5f-278,top+78,556,24,14,Events16Milk,events16Normal);
            }
        }

        void Events16Fill(float x,float y,float w,float h,Color c){
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Events16Text(string s,float x,float y,float w,float h,int size,Color color,Font font){
            if(events16Label==null)events16Label=new GUIStyle{clipping=TextClipping.Clip,padding=new RectOffset()};
            events16Label.font=font??events16Normal;events16Label.fontSize=size;events16Label.alignment=TextAnchor.MiddleLeft;
            events16Label.normal.textColor=color;events16Label.wordWrap=true;
            GUI.Label(new Rect(x,y,w,h),s??"",events16Label);
        }

        void Events16MakeMeshes(){
            events16Lit=Valley.NewMaterial("Lit");
            events16Glow=Valley.NewMaterial("LitEmissive");
            if(events16Glow!=null){events16Glow.SetColor("_BaseColor",new Color(.85f,.62f,.18f));events16Glow.SetColor("_EmissiveColor",new Color(.9f,.62f,.16f)*900);}
            events16Dark=Valley.NewMaterial("Lit");
            if(events16Dark!=null){events16Dark.SetColor("_BaseColor",new Color(.08f,.07f,.06f));events16Dark.SetFloat("_Smoothness",.25f);}
            Color[] paints={
                new Color(.28f,.42f,.62f),new Color(.62f,.28f,.22f),new Color(.72f,.58f,.22f),
                new Color(.42f,.28f,.16f),new Color(.18f,.2f,.24f),new Color(.55f,.38f,.28f)
            };
            for(int i=0;i<6;i++){
                events16Paint[i]=Valley.NewMaterial("Lit");
                if(events16Paint[i]!=null){events16Paint[i].SetColor("_BaseColor",paints[i]);events16Paint[i].SetFloat("_Smoothness",.28f);}
            }
            events16Cube=Events16BoxMesh();
            events16Ball=Events16BallMesh();
            events16Ring=Events16RingMesh();
            events16Spike=Events16BoxMesh();
        }

        static Mesh Events16BoxMesh(){
            var m=new Mesh{name="events16 box"};
            var v=new Vector3[8];var t=new int[36];
            Events16BoxInto(v,t,0,new Vector3(-.5f,-.5f,-.5f),new Vector3(.5f,.5f,.5f));
            m.vertices=v;m.triangles=t;m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }

        static void Events16BoxInto(Vector3[] v,int[] t,int vo,Vector3 a,Vector3 b){
            v[vo]=new Vector3(a.x,a.y,a.z);v[vo+1]=new Vector3(b.x,a.y,a.z);v[vo+2]=new Vector3(b.x,b.y,a.z);v[vo+3]=new Vector3(a.x,b.y,a.z);
            v[vo+4]=new Vector3(a.x,a.y,b.z);v[vo+5]=new Vector3(b.x,a.y,b.z);v[vo+6]=new Vector3(b.x,b.y,b.z);v[vo+7]=new Vector3(a.x,b.y,b.z);
            int[] q={0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,2,3,7,2,7,6,0,4,7,0,7,3,1,2,6,1,6,5};
            int to=vo/8*36;
            for(int i=0;i<36;i++)t[to+i]=vo+q[i];
        }

        static Mesh Events16BallMesh(){
            var src=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var mesh=Object.Instantiate(src.GetComponent<MeshFilter>().sharedMesh);
            mesh.name="events16 ball";
            Object.Destroy(src);
            return mesh;
        }

        // Flat ring on the ground. Top face is clockwise seen from above.
        static Mesh Events16RingMesh(){
            const int n=20;
            var v=new Vector3[n*2];
            var t=new int[n*6];
            for(int i=0;i<n;i++){
                float a=i/(float)n*Mathf.PI*2;
                float c=Mathf.Cos(a),s=Mathf.Sin(a);
                v[i]=new Vector3(c*.42f,0,s*.42f);
                v[i+n]=new Vector3(c*.72f,0,s*.72f);
            }
            int k=0;
            for(int i=0;i<n;i++){
                int j=(i+1)%n;
                // Clockwise from above. First face: inner, next inner, outer. Cross product points +Y.
                t[k++]=i;t[k++]=j;t[k++]=i+n;
                t[k++]=j;t[k++]=j+n;t[k++]=i+n;
            }
            var m=new Mesh{name="events16 ring",vertices=v,triangles=t};
            m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }

        void Events16Dispose(){
            Events16Clear("dispose");
            if(!Valley.Testing)Events16Save();
            Events16Drop(ref events16Lit);Events16Drop(ref events16Glow);Events16Drop(ref events16Dark);
            for(int i=0;i<events16Paint.Length;i++)Events16Drop(ref events16Paint[i]);
            Events16DropMesh(ref events16Cube);Events16DropMesh(ref events16Ball);
            Events16DropMesh(ref events16Ring);Events16DropMesh(ref events16Spike);
            events16Ready=false;events16Game=null;
        }
        static void Events16Drop(ref Material m){if(m){Object.Destroy(m);m=null;}}
        static void Events16DropMesh(ref Mesh m){if(m){Object.Destroy(m);m=null;}}

        void Events16Save(){
            if(Valley.Testing||!events16Ready)return;
            PlayerPrefs.SetString(Events16SaveKey,events16Rep.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }
        void Events16Load(){
            if(!PlayerPrefs.HasKey(Events16SaveKey))return;
            int.TryParse(PlayerPrefs.GetString(Events16SaveKey,"0"),NumberStyles.Integer,CultureInfo.InvariantCulture,out events16Rep);
            events16Rep=Mathf.Clamp(events16Rep,-100,100);
        }

        internal bool Events16ForceSpot(Homecoming game,out Vector2 spot,out float face){
            spot=game.Events16Player;face=game.Events16Heading;
            var here=game.Events16Player;
            var ahead=WorldData.Direction(game.Events16Heading);
            for(int i=0;i<18;i++){
                float dist=70f+i*3.5f;
                var guess=here+ahead*dist;
                if(!Events16Plant(game,guess,out var at))continue;
                float d=Vector2.Distance(here,at);
                if(d<40f)continue;
                spot=at;face=WorldData.Heading(here-at);
                return true;
            }
            if(Events16Plant(game,here+ahead*80f,out spot)){face=WorldData.Heading(here-spot);return true;}
            spot=here+ahead*80f;face=game.Events16Heading+Mathf.PI;
            return game.Events16Resident(spot);
        }
    }
}
