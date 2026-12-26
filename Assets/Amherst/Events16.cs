using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Street chance encounters. Starts itself; play, errands and missions hooks are taken.
// Off with -noevents. Probe: -events16Probe. E is the main action, hold E the second.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool Events16Alive=>ready&&data!=null&&town!=null;
        internal bool Events16Walking=>walking;
        internal bool Events16Afoot=>walking&&!TriumphRiding&&!aboard14&&!Coop16Riding;      // on their own two feet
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
        internal bool Events16Guest=>coop16Client||events20ProbeGuest;
        internal bool Events16MissionBusy=>missions13!=null&&missions13.State!=Activities.State.Idle;
        internal void Events16Tell(string message,float seconds=3)=>Tell(message,seconds);
        internal bool Events16Resident(Vector2 map)=>town!=null&&town.Tile(map)!=null;
        internal bool Events16Clear(Vector2 at)=>town!=null&&!town.Blocked(at,.35f)&&!town.InBuilding(at);
        internal bool Events16Indoors(Vector2 at)=>town!=null&&town.InBuilding(at);
        // The encounter's goals on the full map, in gold like the other goals.
        readonly List<Vector2> events16MapSpots=new List<Vector2>(2);
        internal int Events16MapDrawn;
        void Events16Map(in Valley.MapView view){
            Events16Host.Events16Marks(events16MapSpots);
            int drawn=0;
            foreach(var spot in events16MapSpots){
                var p=view.Project(spot);
                if(!view.Inside(p,-6))continue;
                float r=view.small?4:7;
                Circle(p,r+2,Ink,dot);Circle(p,r,Gold,dot);drawn++;
            }
            if(!view.small)Events16MapDrawn=drawn;
        }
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
        // The encounters' cars (the farmer's and the one that broke down) are drawn with the traffic, by the fleet's own models.
        void Events16SubmitCars(){
            var host=Events16Host.Live;
            if(host==null)return;
            for(int i=0;host.Events16Car(i,out bool car,out bool stranded,out var at,out float face,out float travel);i++)
                if(car)town.passing.Add(new Neighborhood.PassingCar{type=stranded?1:3,paint=stranded?7:2,parked=stranded,travel=travel,
                    pose=Matrix4x4.TRS(data.spans.Position(at,null,.012f),data.spans.Rotation(at,face,null),Vector3.one)});
            Events20SubmitCars();
        }
        internal bool Events16FolkReady=>folk9On&&folk9Library!=null&&folk9Prefabs!=null&&folk9Prefabs[0]!=null;
        internal bool Events16MissionWantsE{
            get{
                if(missions13Near>=0)return true;
                if(missions13!=null&&Missions13Listener()>=0)return true;
                return false;
            }
        }
        internal bool Events16NearCar{
            get{
                if(!walking)return false;
                float d=Vector2.Distance(player,parked);
                return d>.45f&&d<=5f;
            }
        }
        internal void Events16UndoTurn(float dt){
            if(walking&&!inspecting)heading-=dt*2;
        }

        internal sealed class Events16Rig
        {
            public GameObject root;
            public object held;                 // a CastRig, which only Homecoming may see
            public Folk9Body skeleton;
            public Folk9Library.Set clips;
            public float clock,phase,move;
            public int folk=-1,body=-1;
            public bool seen;
            public Color tint=Color.white;
            public Material[] shared;
            public readonly List<Material> own=new List<Material>();
        }

        Events16Rig[] events16Cast;
        Transform events16CastRoot;
        readonly Folk9Pose events16CastPose=new Folk9Pose();
        int events16CastShown,events16CastMade;

        internal int Events16CastShown=>events16CastShown;

        internal void Events16CastStart(){
            if(events16CastRoot!=null||!Events16FolkReady)return;
            events16CastRoot=new GameObject("Street events cast").transform;
            events16Cast=new Events16Rig[Events16Host.Events16FolkMax];
            for(int i=0;i<events16Cast.Length;i++)events16Cast[i]=new Events16Rig();
        }

        internal void Events16CastHide(){
            events16CastShown=0;
            if(events16Cast==null)return;
            for(int i=0;i<events16Cast.Length;i++){
                var slot=events16Cast[i];
                if(slot==null)continue;
                slot.folk=-1;slot.seen=false;
                if(slot.root!=null)slot.root.SetActive(false);
            }
        }

        internal void Events16CastBegin(){
            events16CastShown=0;events16CastMade=0;
            if(events16Cast==null)return;
            for(int i=0;i<events16Cast.Length;i++)if(events16Cast[i]!=null)events16Cast[i].seen=false;
        }

        internal void Events16CastEnd(){
            if(events16Cast==null)return;
            for(int i=0;i<events16Cast.Length;i++){
                var slot=events16Cast[i];
                if(slot==null||slot.seen)continue;
                slot.folk=-1;
                if(slot.root!=null&&slot.root.activeSelf)slot.root.SetActive(false);
            }
        }

        internal void Events16CastDispose(){
            Events16CastHide();
            if(events16Cast!=null){
                for(int i=0;i<events16Cast.Length;i++)Events16CastDrop(events16Cast[i]);
                events16Cast=null;
            }
            if(events16CastRoot!=null){Object.Destroy(events16CastRoot.gameObject);events16CastRoot=null;}
        }

        static void Events16CastDrop(Events16Rig slot){
            if(slot==null)return;
            for(int i=0;i<slot.own.Count;i++)if(slot.own[i])Object.Destroy(slot.own[i]);
            slot.own.Clear();
            if(slot.root)Object.Destroy(slot.root);
            slot.root=null;slot.held=null;slot.skeleton=null;slot.clips=null;slot.shared=null;slot.body=-1;slot.folk=-1;
        }

        internal void Events16CastShow(int folk,int body,Color tint,Vector2 at,float face,float speed,bool down,float dt){
            if(events16Cast==null||!Events16FolkReady||(uint)folk>=Events16Host.Events16FolkMax)return;
            body=Mathf.Clamp(body,0,folk9Prefabs.Length-1);
            int slot=-1;
            for(int i=0;i<events16Cast.Length;i++)if(events16Cast[i].folk==folk){slot=i;break;}
            if(slot<0)for(int i=0;i<events16Cast.Length;i++)if(events16Cast[i].folk<0&&events16Cast[i].root!=null&&events16Cast[i].body==body){slot=i;break;}
            if(slot<0)for(int i=0;i<events16Cast.Length;i++)if(events16Cast[i].folk<0){slot=i;break;}
            if(slot<0)return;
            var rig=events16Cast[slot];
            if(rig.root==null||rig.body!=body){
                if(events16CastMade>0)return;
                events16CastMade++;
                Events16CastDrop(rig);
                Events16CastMake(rig,body,tint);
            }else if(rig.tint!=tint)Events16CastTint(rig,tint);
            rig.folk=folk;rig.seen=true;
            if(rig.root==null||rig.held==null)return;
            float lift=0;
            if(town!=null)lift=town.WalkLift(at);
            var world=data.World(at,lift);
            var turn=Quaternion.Euler(0,face*Mathf.Rad2Deg,0);
            if(down)turn*=Quaternion.Euler(-88,0,0);
            if(!rig.root.activeSelf)rig.root.SetActive(true);
            rig.root.transform.SetPositionAndRotation(world,turn);
            Events16CastPose(rig,down?0:speed,dt);
            events16CastShown++;
        }

        void Events16CastMake(Events16Rig slot,int body,Color tint){
            if(!Events16FolkReady||folk9Prefabs[body]==null)return;
            slot.root=new GameObject("Street events person");
            slot.root.transform.SetParent(events16CastRoot,false);
            slot.held=new CastRig(folk9Prefabs[body],slot.root.transform,body);
            ((CastRig)slot.held).body.gameObject.SetActive(true);
            int gender=folk9Female[body];
            slot.clips=folk9Library.sets[gender];
            slot.skeleton=new Folk9Body(folk9Library,gender,((CastRig)slot.held).body,((CastRig)slot.held).named);
            slot.body=body;slot.clock=slot.phase=slot.move=0;
            var skin=((CastRig)slot.held).body.GetComponentInChildren<SkinnedMeshRenderer>(true);
            slot.shared=skin!=null?skin.sharedMaterials:null;
            Events16CastTint(slot,tint);
            Events16CastPose(slot,0,0);
        }

        static void Events16CastTint(Events16Rig slot,Color tint){
            if(slot.held==null||((CastRig)slot.held).body==null)return;
            var skin=((CastRig)slot.held).body.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if(skin==null)return;
            for(int i=0;i<slot.own.Count;i++)if(slot.own[i])Object.Destroy(slot.own[i]);
            slot.own.Clear();
            var set=slot.shared!=null?(Material[])slot.shared.Clone():skin.sharedMaterials;
            for(int s=0;s<set.Length;s++){
                if(set[s]==null||!set[s].name.Contains("_body"))continue;
                var copy=new Material(set[s]);
                copy.SetColor("_BaseColor",tint);
                set[s]=copy;slot.own.Add(copy);
            }
            skin.sharedMaterials=set;
            slot.tint=tint;
        }

        void Events16CastPose(Events16Rig slot,float speed,float dt){
            if(slot.skeleton==null||slot.clips==null)return;
            slot.clock+=dt;
            slot.move=Mathf.MoveTowards(slot.move,speed>.15f?1:0,dt*3);
            var walk=slot.clips["walk_neutral"];
            var run=slot.clips["run_neutral"];
            float stride=Mathf.Max(.5f,(speed>2.3f?run.cycle:walk.cycle)*slot.skeleton.ratio);
            slot.phase+=speed*dt/stride;
            var rest=slot.clips["idle_neutral_01"];
            var pose=events16CastPose;pose.Begin();
            float runW=Mathf.Clamp01((speed-2.1f)/1.2f);
            pose.Add(rest,slot.clock/Mathf.Max(.2f,rest.length),1-slot.move);
            pose.Add(walk,slot.phase,slot.move*(1-runW));
            pose.Add(run,slot.phase,slot.move*runW);
            pose.Apply(slot.skeleton);
        }
    }

    public sealed partial class Side15Host
    {
        internal static bool Events16SideBusy=>side15Live!=null&&(side15Live.side15JobOn||side15Live.side15RaceOn);
    }

    public sealed partial class Shops15Host
    {
        internal static bool Events16ShopWantsE=>shops15Live!=null&&(shops15Live.shops15Near>=0||shops15Live.shops15Open);
    }

    [DefaultExecutionOrder(90)]
    public sealed partial class Events16Host:MonoBehaviour
    {
        internal const int Events16KindCount=10;
        internal const int Events16Bag=0,Events16Stranded=1,Events16Visitor=2,Events16Dog=3,Events16Wallet=4;
        internal const int Events16Music=5,Events16Sprint=6,Events16Crates=7,Events16Student=8,Events16Taxi=9;
        internal const int Events16FolkMax=12,Events16PropMax=12;
        const string Events16SaveKey="amherst.events.v1";
        const Key Events16UseKey=Key.E;
        const float Events16HoldNeed=.6f;
        static readonly Key[] Events16AskKeys={Key.Digit1,Key.Digit2,Key.Digit3};
        const float Events16Near=22f,Events16Ignore=90f,Events16Leave=250f;
        internal const float Events16WaitMin=180f,Events16WaitMax=300f;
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

        Homecoming events16Game,events16Owner;
        bool events16On,events16Ready,events16Fault,events16Probe,events16Logged,events16Held;
        bool events16LiveOn,events16Joined,events16MarkOn,events16HoldArmed,events16HoldFired;
        bool events16ProbeTap,events16ProbeHold;
        int events16Kind=-1,events16Last=-1,events16Phase,events16Rep,events16FolkN,events16PropN;
        int events16Cash0,events16Ask,events16AskRight,events16Got,events16Hits,events16Stake;
        float events16Wait,events16Age,events16Play,events16SayLeft,events16SaveClock,events16Scale=1,events16W=1280,events16H=720;
        float events16Limit,events16Beat,events16Hold;
        Vector2 events16At,events16Goal,events16Home,events16Mark,events16LastMap=new Vector2(1e9f,1e9f);
        Vector2 events16Corner;
        string events16Near="",events16Say="",events16Who="",events16GoalLine="";
        string events16Ask0="",events16Ask1="",events16Ask2="",events16AskQ="";
        GUIStyle events16Label;
        Font events16Normal,events16Bold;
        Material events16Lit,events16Glow,events16Dark,events16Wood,events16Apple,events16Leather,events16Strap;
        Material events16CoatA,events16CoatB,events16CoatC,events16CoatD;
        Mesh events16Ball,events16Ring,events16Crate,events16Bag,events16Dog,events16DogLeg,events16Wallet;
        readonly Events16Folk[] events16Folk=new Events16Folk[Events16FolkMax];
        readonly Events16Prop[] events16Prop=new Events16Prop[Events16PropMax];
        readonly List<Vector2> events16Marks=new List<Vector2>(8);
        readonly int[] events16Stop=new int[3];
        readonly int[] events16CastFolk=new int[Events16FolkMax];

        internal struct Events16Folk
        {
            public bool on,aboard,down;
            public byte role;
            public Vector2 at,goal;
            public float face,pace,wait,travel;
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
            bool probe=Valley.Has("-events16Probe")||Valley.Has("-events20Probe");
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
            if(!ReferenceEquals(events16Owner,null)&&!ReferenceEquals(events16Owner,game))Events16Unload();
            if(!events16Ready){Events16Start(game);return;}
            if(Valley.Off("events")&&!events16Probe)return;
            if(game.Events16Guest){
                if(events16LiveOn)Events16Clear("guest");
                return;
            }
            Events16WatchPlace(game);
            float dt=Valley.Paused?0:Valley.Dt;
            if(events16SayLeft>0&&dt>0)events16SayLeft-=dt;
            if(Pad16.Lost){events16HoldArmed=false;events16Hold=0;}      // an unplugged pad did not finish the press
            bool muggerPreempted=false;
            if(Mugger20IsAsking()&&Valley.Page==0&&!game.Events16PhoneUp&&!game.Events16Aboard&&!game.Events16PhoneOver){
                if(game.Mugger20WindowJustOpened){game.Mugger20ShutWindow();muggerPreempted=true;}
                if(game.Events16Tap(Events16UseKey))game.Mugger20DismissOffer();
            }
            if((Valley.Paused&&!muggerPreempted)||game.Events16Clean||Valley.Page!=0)return;
            if(!Valley.Testing||events16Probe||Pad16.Testing)Events16ReadKeys(game,dt);
            if(Valley.Paused)return;
            if(events16LiveOn)Events16LiveTick(game,dt);
            else if(!events16Probe&&!Pad16.Testing)Events16Director(game,dt);
        }

        void Events16Start(Homecoming game){
            events16On=!Valley.Off("events")||events16Probe;
            if(!events16On)return;
            Events16DropAssets();
            events16Owner=game;
            Events16MakeMeshes();
            Events20MakeAssets();
            game.Events16CastStart();
            events16Wait=Events16NextWait(3);
            events16Ready=true;
            if(!events16Logged){
                events16Logged=true;
                Debug.Log("AMHERST events ready: kinds "+Events20TotalKinds+" reputation "+events16Rep);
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

        internal static bool Events16NeedsPeople(int kind)=>kind!=Events16Wallet;

        void Events16Director(Homecoming game,float dt){
            if(dt<=0||Events16Busy(game)||Events16Menu(game))return;
            if(Mugger20DirectorTry(game,false))return;
            events16Wait-=dt;
            if(events16Wait>0)return;
            events16Wait=Events16NextWait(Valley.Frame);
            if(Mugger20DirectorTry(game,true))return;
            int kind=Events16PickKind(game);
            if(kind<0)return;
            if(Events16NeedsPeople(kind)&&!game.Events16FolkReady)return;
            Vector2 spot;float face;
            if(kind==Events20Protest){if(!Events20FindProtestSpot(game,out spot,out face))return;}
            else if(!Events16FindSpot(game,out spot,out face))return;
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

        internal int Events16PickKind(Homecoming game){
            int band=Events16PlaceBand(game,game.Events16Player);
            float hour=Valley.Hour;
            int weather=Valley.Weather;
            int best=-1,bestW=0;
            for(int k=0;k<Events20TotalKinds;k++){
                if(k==events16Last||Events20TooSoon(k))continue;
                if(Events16NeedsPeople(k)&&!game.Events16FolkReady)continue;
                int w=k<Events16KindCount?Events16Weight(k,band,hour,weather,events16Rep):Events20Weight(game,k,band,hour,weather,events16Rep);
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

        bool Events16KeyTaken(Homecoming game){
            if(Mugger20IsAsking())return false;
            if(game.Events16MissionWantsE)return true;
            if(Shops15Host.Events16ShopWantsE)return true;
            return false;
        }

        bool Events16TapUse(Homecoming game){
            if(events16Probe&&events16ProbeTap){events16ProbeTap=false;return true;}
            return !game.Events16Mask(Events16UseKey)&&game.Events16Tap(Events16UseKey);
        }

        bool Events16HeldUse(Homecoming game){
            if(events16Probe&&events16ProbeHold)return true;
            return !game.Events16Mask(Events16UseKey)&&game.Events16Held(Events16UseKey);
        }

        // Whether E, tapped or held, does anything here. Elsewhere it stays the key that turns the view.
        internal bool Events16Reach(Homecoming game){
            if(!events16LiveOn)return false;
            if(events16Kind>=Events16KindCount)return Events20Reach(game);
            var me=game.Events16Player;
            bool Within(Vector2 at,float r)=>(me-at).sqrMagnitude<r*r;
            if(!events16Joined)return Within(events16At,Events16Near);
            switch(events16Kind){
                case Events16Bag:return events16Phase==2&&(Within(events16Goal,Events16Near)||Within(events16At,8f));
                case Events16Wallet:return events16Phase==2&&(Within(events16Goal,Events16Near)||Within(events16Home,8f));
                case Events16Dog:{int dog=Events16FindFolk(4);return events16Phase<2&&dog>=0&&Within(events16Folk[dog].at,30f);}
                case Events16Crates:
                    for(int i=0;i<Events16PropMax;i++)if(events16Prop[i].on&&events16Prop[i].kind==1&&Within(events16Prop[i].at,4f))return true;
                    return false;
                default:return false;
            }
        }

        void Events16ReadKeys(Homecoming game,float dt){
            if(game.Events16PhoneUp||game.Events16Aboard||game.Events16PhoneOver)return;
            if(!events16LiveOn)return;
            if(events16Kind==Events20Mugger&&Mugger20IsAsking()&&Mugger20ReadInput(game,dt))return;
            if(events20Asking&&!Shops15Host.Pad16MenuUp&&!game.Mugger20InConversation&&Events20ReadSpecial(game,dt))return;
            if(Events16KeyTaken(game)){events16HoldArmed=false;events16Hold=0;return;}
            if(Events20ReadSpecial(game,dt))return;
            if(events16Kind==Events16Visitor&&events16Phase==2){
                for(int i=0;i<3;i++)if(!game.Events16Mask(Events16AskKeys[i])&&game.Events16Tap(Events16AskKeys[i])){Events16Answer(game,i);return;}
            }
            if(!Events16Reach(game)){events16HoldArmed=false;events16Hold=0;return;}
            bool held=Events16HeldUse(game);
            bool tap=Events16TapUse(game);
            if(held)game.Events16UndoTurn(dt);
            bool alt=Events16HasAlt();
            if(tap){events16HoldArmed=true;events16Hold=0;events16HoldFired=false;}
            if(events16HoldArmed&&held){
                events16Hold+=dt;
                if(alt&&events16Hold>=Events16HoldNeed&&!events16HoldFired){
                    events16HoldFired=true;events16HoldArmed=false;
                    Events16Alt(game);
                }else if(!alt&&tap){
                    events16HoldArmed=false;
                    Events16Help(game);
                }
            }
            if(events16HoldArmed&&!held){
                if(!events16HoldFired&&events16Hold<Events16HoldNeed)Events16Help(game);
                events16HoldArmed=false;events16Hold=0;
            }
        }

        internal bool Events16HasAlt(){
            if(!events16LiveOn)return false;
            if(events16Kind>=Events16KindCount)return Events20HasAlt(events16Game);
            if(events16Kind==Events16Bag&&events16Phase==2)return true;
            if(events16Kind==Events16Wallet&&events16Phase==2)return true;
            if(events16Kind==Events16Music&&!events16Joined)return true;
            if(events16Kind==Events16Sprint&&!events16Joined)return true;
            return false;
        }

        internal bool Events16Begin(Homecoming game,int kind,Vector2 at,float face,bool force){
            if(Events16NeedsPeople(kind)&&!game.Events16FolkReady)return false;
            Events16Clear("fresh");
            events16Kind=kind;events16Last=kind;events16LiveOn=true;events16Joined=false;
            events16Phase=0;events16Age=0;events16Play=0;events16Got=0;events16Hits=0;events16Ask=0;events16AskRight=0;events16Stake=0;
            events16At=at;events16Home=at;events16Mark=at;events16Goal=at;events16MarkOn=true;
            events16Cash0=game.StreetCash;
            events16Near="";events16GoalLine="";
            events16HoldArmed=false;events16Hold=0;events16HoldFired=false;
            Events20OnBegin(kind,force);
            Events16SpawnKind(game,kind,at,face);
            Events16Greet(game,kind);
            if(force&&kind!=Events20Mugger)events16Joined=false;
            return true;
        }

        void Events16LiveTick(Homecoming game,float dt){
            if(dt<=0)return;
            events16Age+=dt;
            if(events16Joined)events16Play+=dt;
            if(events16Joined)for(int i=0;i<Events16FolkMax;i++)
                if(events16Folk[i].on&&events16Folk[i].aboard){events16At=game.Events16Player;break;}      // they came along
            if(game.Events16MissionBusy){Events16Clear("mission");return;}
            float far=Vector2.Distance(game.Events16Player,events16At);
            if(events16Joined)far=Mathf.Min(far,Vector2.Distance(game.Events16Player,events16Mark));      // the way to the goal counts as staying
            if(!events16Joined){
                if(events16Age>=Events20IgnoreSeconds()||far>=Events16Leave){Events20Ignored(game);Events16Clear("ignored");return;}
            }else if(far>=Events16Leave+40f){Events16FailKind(game,"left");return;}
            if(Events16Busy(game)&&!events16Joined){Events16Clear("busy");return;}
            Events16KindTick(game,dt);
            Events16FolkTick(game,dt);
            Events16PropTick(game,dt);
            Events20LiveTick(game,dt);
            Events16RefreshNear(game);
        }

        void Events16RefreshNear(Homecoming game){
            float d=Vector2.Distance(game.Events16Player,events16Mark);
            if(d>Events16Near&&!events16Joined){events16Near="";return;}
            if(Events16KeyTaken(game)){events16Near="";return;}
            events16Near=Events16NearText();
            if(events16Phase>=2&&(events16Kind==Events16Bag||events16Kind==Events16Wallet)&&!Events16Reach(game))
                events16Near=events16Kind==Events16Bag?"Take the bag back to them":"Take the wallet to the address";
            Events20RefreshNear(game);
        }

        internal void Events16Say(string who,string line,float seconds){
            events16Who=who??"";
            events16Say=line??"";
            events16SayLeft=seconds;
        }

        // False, and nothing moves, when the player has less than is asked for.
        internal bool Events16Pay(Homecoming game,int dollars,string why){
            if(game==null)return false;
            if(dollars<0&&game.StreetCash<-dollars)return false;
            if(dollars!=0)game.StreetPay(dollars,why);
            return true;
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

        // False past the last prop.
        internal bool Events16Car(int i,out bool car,out bool stranded,out Vector2 at,out float face,out float travel){
            car=stranded=false;at=default;face=travel=0;
            if(i>=Events16PropMax)return false;
            ref var p=ref events16Prop[i];
            stranded=p.kind==4;car=p.on&&(stranded||p.kind==3);at=p.at;face=p.face;travel=p.travel;
            return true;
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
                var was=events16Folk[i].at;
                if(events16Kind>=Events16KindCount)Events20WalkFoot(game,ref events16Folk[i].at,ref events16Folk[i].face,to,pace,dt,events16Kind==Events20Mugger);
                else Events16Walk(game,ref events16Folk[i].at,ref events16Folk[i].face,to,pace,dt);
                events16Folk[i].travel+=(events16Folk[i].at-was).magnitude;
            }
        }

        void Events16PropTick(Homecoming game,float dt){
            int thief=Events16FindFolk(1);
            for(int i=0;i<Events16PropMax;i++){
                if(!events16Prop[i].on)continue;
                if(events16Prop[i].kind==5&&thief>=0){
                    events16Prop[i].at=events16Folk[thief].at+WorldData.Direction(events16Folk[thief].face+1.2f)*.28f;
                    events16Prop[i].face=events16Folk[thief].face;
                    continue;
                }
                if(events16Prop[i].kind!=3)continue;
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
            bool stuck=!game.Events16Clear(at);      // set down in something: any step that is not into a house gets out
            for(int i=0;i<9;i++){
                float turn=want+(i==0?0:(i+1)/2*((i&1)==1?.75f:-.75f));
                var next=at+WorldData.Direction(turn)*step;
                if(game.Events16Clear(next)||stuck&&!game.Events16Indoors(next)){
                    at=next;face+=Mathf.Clamp(Events16Angle(face,turn),-8f*dt,8f*dt);
                    return false;
                }
            }
            return false;      // boxed in: wait
        }

        static float Events16Angle(float from,float to)=>Mathf.DeltaAngle(from*Mathf.Rad2Deg,to*Mathf.Rad2Deg)*Mathf.Deg2Rad;

        internal void Events16Clear(string why){
            Events20Clear(why);
            for(int i=0;i<Events16FolkMax;i++)events16Folk[i]=default;
            for(int i=0;i<Events16PropMax;i++)events16Prop[i]=default;
            events16FolkN=0;events16PropN=0;
            events16LiveOn=false;events16Joined=false;events16MarkOn=false;
            events16Kind=-1;events16Phase=0;events16Near="";events16GoalLine="";
            events16AskQ="";events16Ask0=events16Ask1=events16Ask2="";
            events16Marks.Clear();
            // The closing line outlives the encounter. It goes only when the scene it was said in does.
            if(why=="unload"||why=="guest"||why=="fault"||why=="fresh"||why=="left the place"){events16Say="";events16Who="";events16SayLeft=0;}
            events16HoldArmed=false;events16Hold=0;events16HoldFired=false;
            if(events16Game!=null)events16Game.Events16CastHide();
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
        internal bool Events16SayShowing=>events16SayLeft>0&&events16Say.Length>0;
        internal string Events16GoalShown=>events16GoalShown;
        internal bool Events16Asking=>events16LiveOn&&(events16Kind==Events16Visitor&&events16Phase==2||Events20IsAsking());
        internal int Events16AskCount=>!Events16Asking?0:events16Ask2.Length>0?3:2;
        internal int Events16AskNow=>events16Ask;
        internal int Events16GotNow=>events16Got;
        internal Vector2 Events16CornerNow=>events16Corner;
        internal void Events16SetRep(int v){events16Rep=Mathf.Clamp(v,-100,100);}
        internal void Events16ProbePress(){events16ProbeTap=true;}
        internal void Events16ProbeHold(bool on){events16ProbeHold=on;}
        internal int Events16BodiesShown=>events16Game!=null?events16Game.Events16CastShown:0;
        internal Mesh Events16CrateMesh=>events16Crate;
        internal Mesh Events16BagMesh=>events16Bag;
        internal Mesh Events16DogMesh=>events16Dog;
        internal Mesh Events16DogLegMesh=>events16DogLeg;
        internal bool Events16FolkReadyNow=>events16Game!=null&&events16Game.Events16FolkReady;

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
            if(events16Game.Events16Clean||events16Game.Events16Guest){events16Game.Events16CastHide();return;}
            if(!events16LiveOn){events16Game.Events16CastHide();return;}
            var data=events16Game.TownData;
            if(data==null)return;
            events16Game.Events16CastBegin();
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
            Events16BindCast();
            events16Game.Events16CastEnd();
            Events20DrawWorld(data);
            for(int i=0;i<Events16FolkMax;i++){
                if(!events16Folk[i].on||events16Folk[i].aboard)continue;
                if(events16Folk[i].role==4)Events16DrawDog(data,events16Folk[i]);
            }
            for(int i=0;i<Events16PropMax;i++){
                if(!events16Prop[i].on)continue;
                Events16DrawProp(data,events16Prop[i]);
            }
        }

        void Events16BindCast(){
            if(events16Game==null||!events16Game.Events16FolkReady)return;
            events16Game.Events16CastStart();
            var player=events16Game.Events16Player;
            for(int n=0;n<Events16FolkMax;n++)events16CastFolk[n]=-1;
            int got=0;
            for(int pass=0;pass<Events16FolkMax&&got<Events16FolkMax;pass++){
                int best=-1;float bestD=1e9f;
                for(int i=0;i<Events16FolkMax;i++){
                    if(!events16Folk[i].on||events16Folk[i].aboard||events16Folk[i].role==4)continue;
                    bool used=false;
                    for(int k=0;k<got;k++)if(events16CastFolk[k]==i)used=true;
                    if(used)continue;
                    float d=(events16Folk[i].at-player).sqrMagnitude;
                    if(d<bestD){bestD=d;best=i;}
                }
                if(best<0)break;
                events16CastFolk[got++]=best;
            }
            float dt=Valley.Paused?0:Valley.Dt;
            for(int n=0;n<got;n++){
                int i=events16CastFolk[n];
                var f=events16Folk[i];
                int hash=i*17+f.role*31+events16Kind*13;
                bool woman=f.role==0||f.role==3||f.role==10||f.role==11||f.role==13?(hash&1)==0:f.role==5||f.role==16;
                int body=(Mathf.Abs(hash)/2%6)*2+(woman?0:1);
                Color tint=Color.Lerp(Color.white,f.tint*1.85f,.72f);
                events16Game.Events16CastShow(i,body,tint,f.at,f.face,f.pace,f.down,dt);
            }
        }

        void Events16DrawDog(WorldData data,in Events16Folk f){
            var foot=data.World(f.at,0);
            if(!Valley.Visible(foot+Vector3.up*.4f,2.2f))return;
            var turn=Quaternion.Euler(0,f.face*Mathf.Rad2Deg,0);
            bool brown=(events16Kind+Mathf.RoundToInt(f.at.x))%2==0;
            var coat=brown?events16CoatA:events16CoatC;
            var trim=brown?events16CoatB:events16CoatD;
            var pose=Matrix4x4.TRS(foot,turn,Vector3.one);
            Events16Put(events16Dog,coat,pose,0);
            Events16Put(events16Dog,trim,pose,1);
            float swing=Mathf.Sin(f.travel*9.2f)*28f;
            Events16Put(events16DogLeg,coat,pose*Matrix4x4.TRS(new Vector3(-.09f,.28f,.16f),Quaternion.Euler(swing,0,0),Vector3.one));
            Events16Put(events16DogLeg,coat,pose*Matrix4x4.TRS(new Vector3(.09f,.28f,.16f),Quaternion.Euler(-swing,0,0),Vector3.one));
            Events16Put(events16DogLeg,coat,pose*Matrix4x4.TRS(new Vector3(-.09f,.28f,-.16f),Quaternion.Euler(-swing,0,0),Vector3.one));
            Events16Put(events16DogLeg,coat,pose*Matrix4x4.TRS(new Vector3(.09f,.28f,-.16f),Quaternion.Euler(swing,0,0),Vector3.one));
        }

        void Events16DrawProp(WorldData data,in Events16Prop p){
            var foot=data.World(p.at,0);
            if(!Valley.Visible(foot+Vector3.up*.4f,2.4f))return;
            var turn=Quaternion.Euler(0,p.face*Mathf.Rad2Deg,0);
            if(p.kind==1){
                var pose=Matrix4x4.TRS(foot,turn,Vector3.one);
                Events16Put(events16Crate,events16Wood,pose,0);
                Events16Put(events16Crate,events16Apple,pose,1);
            }else if(p.kind==2){
                Events16Put(events16Wallet,events16Dark,Matrix4x4.TRS(foot+Vector3.up*.03f,turn,Vector3.one));
            }else if(p.kind==5){
                var pose=Matrix4x4.TRS(foot,turn,Vector3.one);
                Events16Put(events16Bag,events16Leather,pose,0);
                Events16Put(events16Bag,events16Strap,pose,1);
            }
        }

        static void Events16Put(Mesh mesh,Material material,Matrix4x4 pose,int sub=0){
            if(mesh==null||material==null)return;
            if(sub>=mesh.subMeshCount)return;
            Graphics.RenderMesh(new RenderParams(material){receiveShadows=true,shadowCastingMode=ShadowCastingMode.On},mesh,sub,pose);
        }

        void Events16DrawHud(){
            if(events16Game==null||events16Game.Events16Clean||events16Game.Events16Guest)return;
            if(Valley.Off("events")&&!events16Probe)return;
            events16Scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            events16W=Screen.width/events16Scale;events16H=Screen.height/events16Scale;
            var keep=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(events16Scale,events16Scale,1));
            if(Valley.Page==0){Events20DrawBubbles();Events16DrawPlay();}
            GUI.matrix=keep;
        }

        string events16GoalShown="";

        // A prompt names the control in use.
        internal string Events16Keys(string s){
            if(!Pad16.UsingPad||events16Game==null)return s;
            string e=events16Game.Events16Walking?"D-pad right":"L-stick click";
            s=s.Replace("hold E ","hold "+e+": ");
            s=s.Replace("1  2  3  answer","LB + stick: answer 1, 2 or 3");
            if(s.StartsWith("E ",StringComparison.Ordinal))s=e+": "+s.Substring(2).TrimStart();
            return s;
        }

        string Events16GoalText(){
            string line=Events16Keys(events16GoalLine);
            float far=Vector2.Distance(events16Game.Events16Player,events16Mark);
            if(events16MarkOn&&far>16f)
                line+="   "+(far<152?Mathf.RoundToInt(far*3.28084f)+" ft ":(far/1609.344f).ToString("0.00",CultureInfo.InvariantCulture)+" mi ")+Events16Where(events16Game.Events16Player,events16Mark);
            return line;
        }

        void Events16DrawPlay(){
            bool asking=Events16Asking&&events16AskQ.Length>0;
            if(events16LiveOn&&events16Near.Length>0){
                float x=26,y=228,w=420;
                Events16Fill(x,y,w,36,Events16Shade);
                Events16Fill(x,y,3,36,Events16Gold);
                Events16Text(Events16Keys(events16Near),x+12,y+4,w-20,28,14,Events16Milk,events16Bold);
            }
            if(events16LiveOn&&events16Joined&&events16GoalLine.Length>0){
                float x=26,y=268,w=420;
                Events16Fill(x,y,w,28,Events16Shade);
                events16GoalShown=Events16GoalText();
                Events16Text(events16GoalShown,x+12,y+2,w-20,24,13,Events16Mint,events16Normal);
            }
            if(!asking&&events16SayLeft>0&&events16Say.Length>0){
                float low=events16H-168;
                Events16Fill(events16W*.5f-290,low-78,580,72,Events16Shade);
                Events16Text(events16Who,events16W*.5f-274,low-74,548,20,13,Events16Mint,events16Bold);
                Events16Text(events16Say,events16W*.5f-274,low-52,548,40,16,Events16Milk,events16Normal);
            }
            if(asking){
                float top=events16H-268;
                Events16Fill(events16W*.5f-290,top,580,28,Events16Shade);
                Events16Text(events16AskQ,events16W*.5f-278,top,556,28,15,Events16Gold,events16Bold);
                Mugger20DrawHudBar(top);
                Events16Fill(events16W*.5f-290,top+30,580,24,Events16Shade);
                Events16Text(Pad16.Text("1  "+events16Ask0),events16W*.5f-278,top+30,556,24,14,Events16Milk,events16Normal);
                Events16Fill(events16W*.5f-290,top+54,580,24,Events16Shade);
                Events16Text(Pad16.Text("2  "+events16Ask1),events16W*.5f-278,top+54,556,24,14,Events16Milk,events16Normal);
                if(events16Ask2.Length>0){
                    Events16Fill(events16W*.5f-290,top+78,580,24,Events16Shade);
                    Events16Text(Pad16.Text("3  "+events16Ask2),events16W*.5f-278,top+78,556,24,14,Events16Milk,events16Normal);
                }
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
            if(events16Glow!=null){events16Glow.SetColor("_BaseColor",new Color(.85f,.62f,.18f));LitGlow.Set(events16Glow,new Color(.9f,.62f,.16f)*900);}
            events16Dark=Valley.NewMaterial("Lit");
            if(events16Dark!=null){events16Dark.SetColor("_BaseColor",new Color(.08f,.07f,.06f));events16Dark.SetFloat("_Smoothness",.25f);}
            events16Wood=Valley.NewMaterial("Lit");
            if(events16Wood!=null){events16Wood.SetColor("_BaseColor",new Color(.46f,.29f,.14f));events16Wood.SetFloat("_Smoothness",.18f);}
            events16Apple=Valley.NewMaterial("Lit");
            if(events16Apple!=null){events16Apple.SetColor("_BaseColor",new Color(.72f,.16f,.12f));events16Apple.SetFloat("_Smoothness",.42f);}
            events16Leather=Valley.NewMaterial("Lit");
            if(events16Leather!=null){events16Leather.SetColor("_BaseColor",new Color(.38f,.22f,.12f));events16Leather.SetFloat("_Smoothness",.28f);}
            events16Strap=Valley.NewMaterial("Lit");
            if(events16Strap!=null){events16Strap.SetColor("_BaseColor",new Color(.22f,.12f,.07f));events16Strap.SetFloat("_Smoothness",.22f);}
            events16CoatA=Valley.NewMaterial("Lit");
            if(events16CoatA!=null){events16CoatA.SetColor("_BaseColor",new Color(.42f,.26f,.12f));events16CoatA.SetFloat("_Smoothness",.2f);}
            events16CoatB=Valley.NewMaterial("Lit");
            if(events16CoatB!=null){events16CoatB.SetColor("_BaseColor",new Color(.78f,.68f,.48f));events16CoatB.SetFloat("_Smoothness",.18f);}
            events16CoatC=Valley.NewMaterial("Lit");
            if(events16CoatC!=null){events16CoatC.SetColor("_BaseColor",new Color(.18f,.16f,.14f));events16CoatC.SetFloat("_Smoothness",.2f);}
            events16CoatD=Valley.NewMaterial("Lit");
            if(events16CoatD!=null){events16CoatD.SetColor("_BaseColor",new Color(.72f,.7f,.64f));events16CoatD.SetFloat("_Smoothness",.18f);}
            events16Ball=Events16BallMesh();
            events16Ring=Events16RingMesh();
            events16Crate=Events16CrateMeshMake();
            events16Bag=Events16BagMeshMake();
            events16Dog=Events16DogMeshMake();
            events16DogLeg=Events16DogLegMeshMake();
            events16Wallet=Events16WalletMeshMake();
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
                t[k++]=i;t[k++]=j;t[k++]=i+n;
                t[k++]=j;t[k++]=j+n;t[k++]=i+n;
            }
            var m=new Mesh{name="events16 ring",vertices=v,triangles=t};
            m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }

        static void Events16Tri(List<Vector3> v,List<int> t,int a,int b,int c,Vector3 outward){
            var n=Vector3.Cross(v[b]-v[a],v[c]-v[a]);
            if(Vector3.Dot(n,outward)<0){t.Add(a);t.Add(c);t.Add(b);}
            else{t.Add(a);t.Add(b);t.Add(c);}
        }

        static void Events16BoxAdd(List<Vector3> v,List<int> t,Vector3 a,Vector3 b){
            int o=v.Count;
            v.Add(new Vector3(a.x,a.y,a.z));v.Add(new Vector3(b.x,a.y,a.z));v.Add(new Vector3(b.x,b.y,a.z));v.Add(new Vector3(a.x,b.y,a.z));
            v.Add(new Vector3(a.x,a.y,b.z));v.Add(new Vector3(b.x,a.y,b.z));v.Add(new Vector3(b.x,b.y,b.z));v.Add(new Vector3(a.x,b.y,b.z));
            int[] q={0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,2,3,7,2,7,6,0,4,7,0,7,3,1,2,6,1,6,5};
            for(int i=0;i<36;i++)t.Add(o+q[i]);
        }

        static void Events16Ellipsoid(List<Vector3> v,List<int> t,Vector3 mid,Vector3 rad,int slices,int stacks){
            int o=v.Count;
            for(int y=0;y<=stacks;y++){
                float vv=y/(float)stacks;
                float phi=vv*Mathf.PI;
                float sy=Mathf.Cos(phi),sr=Mathf.Sin(phi);
                for(int x=0;x<=slices;x++){
                    float u=x/(float)slices;
                    float th=u*Mathf.PI*2;
                    var n=new Vector3(sr*Mathf.Cos(th),sy,sr*Mathf.Sin(th));
                    v.Add(mid+new Vector3(n.x*rad.x,n.y*rad.y,n.z*rad.z));
                }
            }
            int stride=slices+1;
            for(int y=0;y<stacks;y++)for(int x=0;x<slices;x++){
                int a=o+y*stride+x,b=a+1,c=a+stride,d=c+1;
                var midFace=(v[a]+v[b]+v[c]+v[d])*.25f;
                var outward=midFace-mid;
                if(outward.sqrMagnitude<1e-8f)outward=Vector3.up;
                Events16Tri(v,t,a,c,b,outward);
                Events16Tri(v,t,b,c,d,outward);
            }
        }

        static Mesh Events16Finish(string name,List<Vector3> v,List<int> t0,List<int> t1=null){
            var m=new Mesh{name=name};
            m.SetVertices(v);
            if(t1==null)m.SetTriangles(t0,0);
            else{m.subMeshCount=2;m.SetTriangles(t0,0);m.SetTriangles(t1,1);}
            m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }

        static Mesh Events16CrateMeshMake(){
            var v=new List<Vector3>(256);
            var wood=new List<int>(512);
            var fruit=new List<int>(256);
            Events16BoxAdd(v,wood,new Vector3(-.28f,0,-.22f),new Vector3(.28f,.04f,.22f));
            for(int i=0;i<4;i++){
                float x=i<2?-.27f:.23f,z=(i&1)==0?-.21f:.17f;
                Events16BoxAdd(v,wood,new Vector3(x,0,z),new Vector3(x+.04f,.34f,z+.04f));
            }
            for(int s=0;s<3;s++){
                float y=.06f+s*.09f;
                Events16BoxAdd(v,wood,new Vector3(-.28f,y,-.22f),new Vector3(.28f,y+.045f,-.19f));
                Events16BoxAdd(v,wood,new Vector3(-.28f,y,.19f),new Vector3(.28f,y+.045f,.22f));
                Events16BoxAdd(v,wood,new Vector3(-.28f,y,-.19f),new Vector3(-.25f,y+.045f,.19f));
                Events16BoxAdd(v,wood,new Vector3(.25f,y,-.19f),new Vector3(.28f,y+.045f,.19f));
            }
            Events16Ellipsoid(v,fruit,new Vector3(-.1f,.38f,-.06f),new Vector3(.07f,.065f,.07f),8,6);
            Events16Ellipsoid(v,fruit,new Vector3(.08f,.39f,.04f),new Vector3(.065f,.06f,.065f),8,6);
            Events16Ellipsoid(v,fruit,new Vector3(.02f,.38f,-.1f),new Vector3(.06f,.055f,.06f),8,6);
            Events16Ellipsoid(v,fruit,new Vector3(-.04f,.4f,.08f),new Vector3(.055f,.05f,.055f),8,6);
            return Events16Finish("events16 crate",v,wood,fruit);
        }

        static Mesh Events16BagMeshMake(){
            var v=new List<Vector3>(192);
            var body=new List<int>(384);
            var strap=new List<int>(192);
            Events16Ellipsoid(v,body,new Vector3(0,.16f,0),new Vector3(.16f,.14f,.1f),12,8);
            Events16Ellipsoid(v,body,new Vector3(0,.28f,0),new Vector3(.12f,.05f,.08f),10,6);
            const int n=10;
            int o=v.Count;
            for(int i=0;i<=n;i++){
                float a=Mathf.PI*i/n;
                float x=Mathf.Cos(a)*.13f,y=.28f+Mathf.Sin(a)*.16f;
                v.Add(new Vector3(x,y,-.015f));
                v.Add(new Vector3(x,y,.015f));
                v.Add(new Vector3(x*.92f,y+.012f,-.015f));
                v.Add(new Vector3(x*.92f,y+.012f,.015f));
            }
            for(int i=0;i<n;i++){
                int a=o+i*4,b=a+4;
                Events16Tri(v,strap,a,b,a+1,Vector3.forward);
                Events16Tri(v,strap,a+1,b,b+1,Vector3.forward);
                Events16Tri(v,strap,a+2,a+3,b+2,Vector3.back);
                Events16Tri(v,strap,a+3,b+3,b+2,Vector3.back);
                Events16Tri(v,strap,a,a+2,b,Vector3.left);
                Events16Tri(v,strap,a+2,b+2,b,Vector3.left);
                Events16Tri(v,strap,a+1,b+1,a+3,Vector3.right);
                Events16Tri(v,strap,a+3,b+1,b+3,Vector3.right);
            }
            return Events16Finish("events16 bag",v,body,strap);
        }

        static Mesh Events16DogMeshMake(){
            var v=new List<Vector3>(384);
            var coat=new List<int>(768);
            var trim=new List<int>(384);
            Events16Ellipsoid(v,coat,new Vector3(0,.34f,-.02f),new Vector3(.13f,.12f,.28f),12,8);
            Events16Ellipsoid(v,trim,new Vector3(0,.3f,.1f),new Vector3(.11f,.1f,.12f),10,7);
            Events16Ellipsoid(v,coat,new Vector3(0,.46f,.26f),new Vector3(.09f,.085f,.09f),10,7);
            Events16Ellipsoid(v,trim,new Vector3(0,.42f,.36f),new Vector3(.045f,.035f,.07f),8,6);
            Events16Ellipsoid(v,coat,new Vector3(-.07f,.54f,.24f),new Vector3(.03f,.05f,.025f),8,5);
            Events16Ellipsoid(v,coat,new Vector3(.07f,.54f,.24f),new Vector3(.03f,.05f,.025f),8,5);
            Events16Ellipsoid(v,coat,new Vector3(0,.4f,-.32f),new Vector3(.025f,.025f,.1f),8,5);
            return Events16Finish("events16 dog",v,coat,trim);
        }

        static Mesh Events16DogLegMeshMake(){
            var v=new List<Vector3>(64);
            var t=new List<int>(128);
            Events16Ellipsoid(v,t,new Vector3(0,-.12f,0),new Vector3(.028f,.13f,.028f),8,6);
            Events16Ellipsoid(v,t,new Vector3(0,-.24f,.02f),new Vector3(.032f,.025f,.04f),8,5);
            return Events16Finish("events16 dog leg",v,t);
        }

        static Mesh Events16WalletMeshMake(){
            var v=new List<Vector3>(32);
            var t=new List<int>(72);
            Events16BoxAdd(v,t,new Vector3(-.09f,0,-.06f),new Vector3(.09f,.025f,.06f));
            Events16BoxAdd(v,t,new Vector3(-.085f,.02f,-.055f),new Vector3(.085f,.032f,.01f));
            return Events16Finish("events16 wallet",v,t);
        }

        internal static bool Events16Outward(Mesh mesh,int sub,out float dot){
            dot=0;
            if(mesh==null||sub<0||sub>=mesh.subMeshCount)return false;
            var v=mesh.vertices;var t=mesh.GetTriangles(sub);
            if(t.Length<3)return false;
            // Volume with a sign: every closed part that is wound the wrong way takes away from it.
            var mid=mesh.bounds.center;
            for(int i=0;i<t.Length;i+=3)dot+=Vector3.Dot(v[t[i]]-mid,Vector3.Cross(v[t[i+1]]-mid,v[t[i+2]]-mid))/6;
            var size=mesh.bounds.size;dot/=Mathf.Max(1e-6f,size.x*size.y*size.z);
            return dot>.02f;
        }

        void Events16Dispose(){
            if(!Valley.Testing)Events16Save();
            Events16Unload();
            events16Ready=false;events16Game=null;
        }

        // The people, meshes and materials made for one load of the game.
        void Events16Unload(){
            Events16Clear("unload");
            if(!ReferenceEquals(events16Owner,null))events16Owner.Events16CastDispose();      // also when Unity has destroyed it
            events16Owner=null;
            Events16DropAssets();
        }
        void Events16DropAssets(){
            Events16Drop(ref events16Lit);Events16Drop(ref events16Glow);Events16Drop(ref events16Dark);
            Events16Drop(ref events16Wood);Events16Drop(ref events16Apple);Events16Drop(ref events16Leather);Events16Drop(ref events16Strap);
            Events16Drop(ref events16CoatA);Events16Drop(ref events16CoatB);Events16Drop(ref events16CoatC);Events16Drop(ref events16CoatD);
            Events16DropMesh(ref events16Ball);
            Events16DropMesh(ref events16Ring);Events16DropMesh(ref events16Crate);
            Events16DropMesh(ref events16Bag);Events16DropMesh(ref events16Dog);
            Events16DropMesh(ref events16DogLeg);Events16DropMesh(ref events16Wallet);
            Events20DropAssets();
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
