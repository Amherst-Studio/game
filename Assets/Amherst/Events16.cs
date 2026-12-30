using System;
using Stopwatch=System.Diagnostics.Stopwatch;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Street chance encounters. Starts itself; play, errands and missions hooks are taken.
// Probe: -events16Probe. E is the main action, hold E the second.
namespace Amherst
{
    public sealed partial class WorldData
    {
        // Start partway along the current link, even on a long block.
        internal struct RoadWalk49 {
            internal Match road;
            internal Vector2 point;
            internal int cursor,from,to,step,branch;
            internal float best,left;
        }
        internal bool? SceneRoad49(ref RoadWalk49 w,Vector2 forward,long until){
            if(w.step==0){
                if(!linksByCell.TryGetValue(Cell(w.point),out var nearby))return false;
                while(w.cursor<nearby.Count){
                    var (a,b)=nearby[w.cursor++];
                    if(edges.TryGetValue((a,b),out int id)&&id==w.road.id){
                        var d=nodes[b]-nodes[a];
                        var q=nodes[a]+d*Mathf.Clamp01(Vector2.Dot(w.point-nodes[a],d)/Mathf.Max(.001f,d.sqrMagnitude));
                        float error=(w.point-q).sqrMagnitude;
                        if(error<w.best){w.best=error;w.from=a;w.to=b;}
                    }
                    if(Stopwatch.GetTimestamp()>=until)return null;
                }
                if(w.to<0)return false;
                if(Vector2.Dot(nodes[w.to]-nodes[w.from],forward)<0)(w.from,w.to)=(w.to,w.from);
            }
            while(w.step++<96){
                var delta=nodes[w.to]-w.point;
                float length=delta.magnitude;
                var axis=(nodes[w.to]-nodes[w.from]).normalized;
                if(length>=w.left){w.point+=delta*(w.left/length);return true;}
                w.left-=length;w.point=nodes[w.to];
                int next=-1,alternate=-1;
                float score=-2;
                foreach(int n in links[w.to]){
                    if(n==w.from||banned.Contains((w.to,n)))continue;
                    float turn=Vector2.Dot(axis,(nodes[n]-w.point).normalized);
                    if(turn<-.25f)continue;
                    if(turn>score){alternate=next;next=n;score=turn;}
                    else alternate=n;
                }
                if(next<0)return false;
                if(w.branch>0&&alternate>=0&&--w.branch==0)next=alternate;
                w.from=w.to;w.to=next;
                if(Stopwatch.GetTimestamp()>=until)return null;
            }
            return false;
        }
    }

    public sealed partial class Homecoming
    {
        internal int SceneSeat42=>Coop16Runs?Coop16Me:0;
        internal float SceneHeading42=>walking?bodyAngle:heading;
        internal bool Cover42(Vector3 top){
            if(Valley.Headless||!Valley.Cam)return false;
            Vector3 eye=Valley.CamPos,line=top-eye;
            float length=line.magnitude;
            // The same terrain and building ray as aiming, excluding passing cars.
            return length>1&&Guns27Walls(eye,line/length,0,length).kind==4;
        }

        internal bool Events16Alive=>ready&&data!=null&&town!=null;
        internal bool Events16Walking=>walking;
        internal bool Events16Afoot=>walking&&!Lake27Mounted&&!aboard14&&!Coop16Riding;      // on their own two feet
        internal bool Events16Clean=>cleanFrame;
        internal bool Events16PhoneUp=>up14;
        internal bool Events16Aboard=>aboard14;
        internal bool Events16PhoneOver=>Over14();
        internal bool Events16Tap(Cmd command)=>GameOwnsInput&&I1Tap(command);
        internal bool Events16Held(Cmd command)=>GameOwnsInput&&I1Held(command);
        internal float Events16Speed=>speed;
        internal Vector2? coop29Helper;
        internal Vector2 Events16Player=>coop29Helper??player;
        internal float Events16Heading=>heading;
        internal int Events16Impacts=>crash8Impacts;
        internal float Events16LastDv=>crash8LastDv;
        internal bool Events16Server=>coop16ServerOn
#if AMHERST_TESTS
            ||events20ProbeServer
#endif
            ;
        internal bool Events16MissionBusy=>missions13!=null&&missions13.State!=Activities.State.Idle;
        internal bool Events16Resident(Vector2 map)=>town!=null&&town.Tile(map)!=null;
        internal bool Events16Clear(Vector2 at)=>town!=null&&!town.Blocked(at,.35f)&&!town.InBuilding(at);
        internal bool Events16Indoors(Vector2 at)=>town!=null&&town.InBuilding(at);
        internal int Events16MapDrawn;
        internal void Events16OnFoot(){
            if(walking)return;
            speed=0;ToggleCar();
            if(!walking){ParkPhysics();parked=player;parkedHeading=heading;walking=true;bodyAngle=heading;}
        }
        internal void Events16Board(){
            if(!walking)return;
            ToggleCar();
        }
        // The encounters' cars (the farmer's and the one that broke down) are drawn with the traffic, by the fleet's own models.
        void Events16SubmitCars(){
            var host=Events16Host.Live;
            if(host==null)return;
            for(int i=0;host.Events16Car(i,out bool car,out bool stranded,out var at,out float face,out float travel);i++)
                // Fleet lights the brake texture only on powered cars. Travel stays fixed.
                if(car)town.passing.Add(new Neighborhood.PassingCar{type=stranded?1:3,cars128Id=22000+i,paint=stranded?7:2,braking=stranded&&Breakdown45(at,face),travel=travel,
                    pose=Matrix4x4.TRS(data.spans.Position(at,null,.012f),data.spans.Rotation(at,face,null),Vector3.one)});
            Events20SubmitCars();
        }
        internal int Events16Body(int hash,bool woman)=>People20Body(hash/2,woman);
        internal bool Events16FolkReady=>folk9On&&folk9Library!=null&&folk9Prefabs!=null&&folk9Prefabs[0]!=null;
        internal bool Events16MissionWantsE{
            get{
                if(missions13Near>=0)return true;
                if(missions13!=null&&Missions13Listener()>=0)return true;
                return false;
            }
        }
        // Somebody asks to one's face, or a robbery is on: E and 1 to 3 are theirs, and an offered mission waits.
        internal bool Events16First=>Events16Host.Live!=null&&Events16Host.Live.Events16TakesKeys;
        internal bool Events16NearCar{
            get{
                if(!walking)return false;
                float d=Vector2.Distance(player,parked);
                return d>.45f&&d<=5f;
            }
        }
        internal void Events16UndoTurn(float dt){
            if(walking&&!inspecting&&!Swim21Swimming)heading-=dt*2;
        }

        internal sealed class Events16Rig
        {
            public GameObject root;
            public object held;                 // a CastRig, which only Homecoming may see
            public float clock,wave31,tilt48;
            public Folk9Gait gait=>((CastRig)held).steps48.gait;
            public Folk9Soles soles=>((CastRig)held).steps48.soles;
            public int folk=-1,body=-1;
            public bool seen;
            public Color tint=Color.white;
            public Material[] shared;
            public readonly List<Material> own=new List<Material>();
        }

        Events16Rig[] events16Cast;
        Transform events16CastRoot;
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
            Lord124Dispose();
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
            slot.root=null;slot.held=null;slot.shared=null;slot.body=-1;slot.folk=-1;
        }

        internal void Events16CastShow(int folk,int body,Color tint,Vector2 at,float face,float speed,bool down,float dt,bool greeting){
            if(events16Cast==null||!Events16FolkReady||(uint)folk>=Events16Host.Events16FolkMax)return;
            if(body<folk9Prefabs.Length||body>folk9Prefabs.Length+3)body=Mathf.Clamp(body,0,folk9Prefabs.Length-1);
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
            if(rig.folk!=folk&&rig.held is CastRig next){
                next.steps48.Clear48();next.body.localRotation=Quaternion.identity;
                if(down)next.idle.Apply(0);
                rig.clock=rig.wave31=0;rig.tilt48=down?-88:0;
            }
            rig.folk=folk;rig.seen=true;
            if(rig.root==null||rig.held==null)return;
            float lift=0;
            if(town!=null)lift=town.WalkLift(at);
            var world=data.World(at,lift);
            bool wave=greeting&&!down&&speed<.2f&&(player-at).sqrMagnitude<64;
            if(wave)face=WorldData.Heading(player-at);
            var turn=Quaternion.Euler(0,face*Mathf.Rad2Deg,0);
            // These two scripted knockdowns have no Rag10 body.
            rig.tilt48=InView48(world)?Mathf.MoveTowards(rig.tilt48,down?-88:0,dt*360):down?-88:0;
            turn*=Quaternion.Euler(rig.tilt48,0,0);
            if(!rig.root.activeSelf)rig.root.SetActive(true);
            rig.root.transform.SetPositionAndRotation(world,turn);
            if(down||rig.tilt48!=0){((CastRig)rig.held).steps48.Clear48();rig.wave31=0;return;}
            Events16CastPose(rig,speed,dt);
            Pose84((CastRig)rig.held,folk,dt);
            if(wave)Wave31((CastRig)rig.held,rig.wave31+=dt);
            else if(rig.wave31>0&&rig.wave31<1.55f)Wave31((CastRig)rig.held,rig.wave31+=dt);
            else rig.wave31=0;
            events16CastShown++;
        }

        void Events16CastMake(Events16Rig slot,int body,Color tint){
            if(!Events16FolkReady)return;
            slot.root=new GameObject("Street events person");
            slot.root.transform.SetParent(events16CastRoot,false);
            // Scale the whole rig like a walker so stride and sole heights use the same units.
            var prefab=body>=folk9Prefabs.Length?People20Traveler(body-folk9Prefabs.Length):folk9Prefabs[body];
            var cast=new CastRig(prefab,slot.root.transform,body,true);
            slot.held=cast;
            cast.body.localScale=Vector3.one*Stature27.Of(prefab.name);
            cast.body.gameObject.SetActive(true);
            slot.body=body;slot.clock=slot.wave31=slot.tilt48=0;
            Events16CastTint(slot,tint);
            Events16CastPose(slot,0,0,false);
        }

        static void Events16CastTint(Events16Rig slot,Color tint){
            if(slot.held==null||((CastRig)slot.held).body==null)return;
            Mugger20Hair((CastRig)slot.held,true);      // this body may have been the mugger
            // The tint picks one of the outfits.
            Color.RGBToHSV(tint,out float hue,out _,out _);
            ((CastRig)slot.held).person.Wear((int)(hue*17)%People20Rig.Outfits);
            slot.tint=tint;
        }

        void Events16CastPose(Events16Rig slot,float speed,float dt,bool stands=true){
            if(!(slot.held is CastRig rig))return;
            if(!stands){rig.steps48.Clear48();rig.idle.Apply(0);return;}
            // The parent carries today's heading. Discard yesterday's child turn.
            rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            slot.clock+=dt;
            FolkSteps48(rig,slot.clock,dt,speed);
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
        internal const string Events16SaveKey="amherst.events.v1";
        const float Events16HoldNeed=.6f;
        const float Events16Near=22f,Events16Ignore=90f,Events16Leave=250f;
        internal const float Events16WaitMin=180f,Events16WaitMax=300f;
        static Events16Host events16Live;
        static readonly Color Events16Milk=new Color(1,.956f,.838f);
        static readonly Color Events16Gold=new Color(1,.745f,.234f);
        static readonly Color Events16Mint=new Color(.34f,.906f,.814f);
        static readonly Color Events16Shade=new Color(.018f,.03f,.044f,.88f);
        static readonly string[] Events16KindName={
            "bag","stranded","visitor","dog","wallet","music","sprint","crates","student","taxi"
        };

        internal static Events16Host Live=>events16Live;

        Homecoming events16Game,events16Owner;
        bool events16On,events16Ready,events16Fault,events16Probe,events16Logged,events16Held;
        bool events16LiveOn,events16Joined,events16MarkOn,events16HoldArmed,events16HoldFired;
#if AMHERST_TESTS
        bool events16ProbeTap,events16ProbeHold;
#endif
        int events16Kind=-1,events16Last=-1,events16Phase,events16Rep,events16FolkN,events16PropN;
        int events16Cash0,events16Ask,events16AskRight,events16Got,events16Hits,events16Stake;
        float events16Wait,events16Age,events16Play,events16SayLeft,events16SaveClock;
        float events16Limit,events16Beat,events16Hold;
        Vector2 events16At,events16Goal,events16Home,events16Mark,events16LastMap=new Vector2(1e9f,1e9f);
        Vector2 events16Corner;
        string events16Near="",events16Say="",events16Who="",events16GoalLine="";
        string events16Ask0="",events16Ask1="",events16Ask2="",events16AskQ="";
        Material events16Lit,events16Dark,events16Wood,events16Apple,events16Leather,events16Strap;
        Material events16CoatA,events16CoatB,events16CoatC,events16CoatD;
        Mesh events16Ball,events16Crate,events16Bag,events16Dog,events16DogLeg,events16Wallet;
        readonly Events16Folk[] events16Folk=new Events16Folk[Events16FolkMax];
        readonly Events16Prop[] events16Prop=new Events16Prop[Events16PropMax];
        readonly List<Vector2> events16Marks=new List<Vector2>(8);
        readonly int[] events16Stop=new int[3];
        readonly int[] events16CastFolk=new int[Events16FolkMax];

        internal struct Events16Folk
        {
            public bool on,aboard,down;
            public byte role,act84;                 // act84: what a quest person does, 0 to 31, seen by friends too
            public Vector2 at,goal;
            public float face,pace,wait,travel;
            public Color tint;
        }
        internal struct Events16Prop
        {
            internal Homecoming.Steer79 steer79;
            public bool on;
            public byte kind;
            public Vector2 at;
            public float face,speed,travel;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Events16Boot(){
            if(events16Live!=null)return;
            bool probe=Valley.Probe("-events16Probe")||Valley.Probe("-events20Probe")||Valley.Probe("-town84Probe");
            var go=new GameObject("Street events");
            DontDestroyOnLoad(go);
            events16Live=go.AddComponent<Events16Host>();
            events16Live.events16Probe=probe;
#if AMHERST_TESTS
            if(Valley.Has("-odd84Probe")&&!Valley.Has("-coop16Probe"))events16Live.StartCoroutine(events16Live.RunOdd84());
            if(Valley.Has("-lord124Probe"))events16Live.StartCoroutine(events16Live.RunLord124());
            if(Valley.Has("-town84Probe")&&!Valley.Has("-coop16Probe"))events16Live.StartCoroutine(events16Live.RunTown84());
            if(Valley.Has("-scene31Probe")){
                events16Live.probing42=true;
                events16Live.StartCoroutine(events16Live.Probe42());
            }
#endif
        }

        void Awake(){
            Hud.Paint+=Events16Paint;
            Scene31+=SceneSignal45;
            for(int i=0;i<Events16FolkMax;i++)events16Folk[i]=default;
            Events16Load();
        }

        void Update(){
            if(events16Fault)return;
            try{
                Events16Tick();
                if(sceneActive45)SceneTick45(Valley.Paused?0:Valley.Dt);
            }
            catch(Exception e){Events16Fail(e);}
        }

        void LateUpdate(){
            if(events16Fault||!events16Ready)return;
            try{
                Events16DrawWorld();
                events16Game?.Lord124Wardrobe();
#if AMHERST_TESTS
                if(probing42)World42();
#endif
                events20Props.Finish();
                events16SaveClock+=Valley.RealDt;
                if(events16SaveClock>12){events16SaveClock=0;Events16Save();}
            }catch(Exception e){Events16Fail(e);}
        }

        void Events16Paint(){
            if(events16Fault||!events16Ready)return;
            try{Events16DrawHud();}
            catch(Exception e){Events16Fail(e);}
        }

        void OnApplicationQuit(){Events16Save();}
        void OnApplicationFocus(bool focus){if(!focus)Events16Save();}

        void OnDestroy(){
            Hud.Paint-=Events16Paint;
            Scene31-=SceneSignal45;
            StopSound45();
            Events16Dispose();
            if(events16Live==this)events16Live=null;
        }

        void Events16Fail(Exception e){
            if(events16Fault)return;
            events16Fault=true;
            Valley.Disable("events",e.GetType().Name+": "+e.Message);
            Debug.LogException(e);
            Events16Clear("fault");
            events20Props.Dispose();
#if AMHERST_TESTS
            if(events16Probe){
                Debug.Log("PROBE FAIL events boot 1 0");
                Application.Quit();
            }
#endif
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
            if(game.Events16Server||Valley.Headless){
                if(events16LiveOn)Events16Clear("server");
                return;
            }
            if(!events16Ready){Events16Start(game);return;}
            if(Valley.Failed("events"))return;
            if(coop29Mirror>=0){
                if(!Valley.Paused)Coop29Input(game,Valley.Dt);
                else if(Scene124OnFoot){events16HoldArmed=false;events16Hold=0;events16Near="";}
                return;
            }
            Events16WatchPlace(game);
            float dt=Valley.Paused?0:Valley.Dt;
            if(events16SayLeft>0&&dt>0)events16SayLeft-=dt;
            if(Pad16.Lost||!game.GameOwnsInput||Valley.Paused){events16HoldArmed=false;events16Hold=0;}      // an unplugged pad did not finish the press
            bool muggerPreempted=false;
            if(Mugger20IsAsking()&&Valley.Page==0&&!game.Events16PhoneUp&&!game.Events16Aboard&&!game.Events16PhoneOver){
                if(game.Mugger20WindowJustOpened){game.Mugger20ShutWindow();muggerPreempted=true;}
                if(game.Events16Tap(Cmd.Interact))game.Mugger20DismissOffer();
            }
            if((Valley.Paused&&!muggerPreempted)||game.Events16Clean||Valley.Page!=0)return;
            if(events16LiveOn&&!events16Joined&&game.LeavesOdd84()){Events16Clear("busy");return;}
            if(!Valley.Testing||events16Probe||Pad16.Testing)Events16ReadKeys(game,dt);
            if(Valley.Paused)return;
            if(pending49){
                if(!game.Calm31||game.WaitScene46||Echo17Host.Running||Events16Busy(game)||Events16Menu(game))Events16Clear("fresh");
                else ContinueLayout49(game);
                return;
            }
            if(events16LiveOn)Events16LiveTick(game,dt);
            else if(!events16Probe&&!Pad16.Testing)Events16Director(game,dt);
        }

        void Events16Start(Homecoming game){
            events16On=!Valley.Failed("events");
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

        bool Events16Busy(Homecoming game)=>game.OccupiedOdd84();

        bool Events16Menu(Homecoming game){
            return Valley.Paused||!game.GameOwnsInput;
        }

        internal static bool Events16NeedsPeople(int kind)=>kind!=Events16Wallet&&kind!=26;

        void Events16Director(Homecoming game,float dt){
            if(dt<=0||!game.Calm31||game.WaitScene46||Echo17Host.Running||Events16Busy(game)||Events16Menu(game)){
                search49=default;attempt42=0;return;
            }
#if AMHERST_TESTS
            if(Mugger20Force(game))return;
#endif
            bool first=game.SceneDue46;
            if(first&&!requested46){search49=default;events16Wait=0;attempt42=0;scan46=0;}
            requested46=first;
            events16Wait-=dt;
            if(events16Wait>0)return;
            if(search49.stage==0&&attempt42==0&&first){
                pick42=Events16Visitor;
                // A stationary walker may be facing a wall. Search both sides of that bearing.
                sweep46=scan46==0?0:((scan46+1)/2)*.22f*((scan46&1)==1?1:-1);
                scan46=(scan46+1)%11;
            }else if(search49.stage==0&&attempt42==0){
                events16Wait=5;
                if(Mugger20DirectorTry(game,Mugger20Roll()))return;
                events16Wait=0;
                pick42=Events16PickKind(game);
                if(pick42<0){events16Wait=5;return;}
            }
            // Resume the same candidate until it passes or fails.
            bool? result=TrySpot49(game,pick42,attempt42,ref search49);
            if(!result.HasValue)return;
            var spot=search49.at;float face=search49.face;
            search49=default;
            int next=attempt42+1;
            if(result.Value&&game.Events16Resident(spot)&&(spot-game.Events16Player).sqrMagnitude<=240*240&&
                (!first||Vector2.Dot(spot-game.Events16Player,WorldData.Direction(game.SceneHeading42))>0)){
                if(game.Coop16Runs){
                    attempt42=0;events16Wait=5;
                    Events16Begin(game,pick42,spot,face,false);
                    return;
                }
                // Prepare immediately. Keep the remaining sides if a cast member fails.
                if(Events16Begin(game,pick42,spot,face,false,next))return;
            }
            Retry50(next,first);
        }
        void Retry50(int next,bool first){
            attempt42=next;
            events16Wait=0;
            if(next>=(pick42==Events20Protest?2:Attempts42)){
                attempt42=0;events16Wait=first?1:5;
            }
        }

        bool requested46;
        int scan46;
        float sweep46;
        const int Attempts42=14;
        int attempt42,pick42;
        int resume50;
        bool near42,announced42,joined42;
        float idle42;
        Vector2 origin42;
        internal static event Action<int,Vector2,int> Scene31;

        void Notify42(){
            if(!events16LiveOn)return;
            if(!announced42){
                announced42=true;origin42=events16At;
                Scene31?.Invoke(events16Kind,origin42,0);
            }
            if(events16Joined&&!joined42){
                joined42=true;
                Scene31?.Invoke(events16Kind,origin42,1);
            }
        }

        enum Query50 { RoadNear,SceneRoad,SidewalkNear,SceneRoom42,Events16Clear,OnRoad,Water,WalkLift,Foot42,Unseen42,Cover42,Buildings,CarPoint }
        readonly struct Timer50:IDisposable {
#if AMHERST_TESTS
            readonly Events16Host host;
            readonly Query50 kind;
            readonly long start;
#endif
            internal Timer50(Events16Host owner,Query50 query){
#if AMHERST_TESTS
                host=owner;kind=query;start=Stopwatch.GetTimestamp();
#endif
            }
            public void Dispose(){
#if AMHERST_TESTS
                if(!host.measuring50)return;
                long elapsed=Stopwatch.GetTimestamp()-start;
                ref long worst=ref host.worst50[(int)kind];
                if(elapsed>worst)worst=elapsed;
#endif
            }
        }
        Timer50 Time50(Query50 kind)=>new Timer50(this,kind);
        bool Road50(Homecoming g,Vector2 p,out WorldData.Match road){
            using var timer=Time50(Query50.RoadNear);
            return g.RoadNear(p,out road);
        }
        float Lift50(Homecoming g,Vector2 p){
            using var timer=Time50(Query50.WalkLift);
            return g.TownView.WalkLift(p);
        }
        struct Ray50 {
            internal Vector3 eye,dir;
            internal float length,t;
        }
        struct Search49 {
            internal Ray50 ray;
            internal int stage,protest,tried;
            internal FootSearch49 foot;
            internal Vector2 here,forward,center,at;
            internal float face;
            internal WorldData.RoadWalk49 road;
        }
        Search49 search49;
        // Leave room for the last indivisible query and the timer itself.
        static long Deadline49(long start)=>start+Stopwatch.Frequency/8000;
        bool? TrySpot49(Homecoming g,int kind,int i,ref Search49 q){
            long start=Stopwatch.GetTimestamp();
#if AMHERST_TESTS
            measuring50=true;
#endif
            bool? result=Spot49(g,kind,i,ref q,Deadline49(start));
#if AMHERST_TESTS
            Sample49(start);
#endif
            return result;
        }
        bool? Spot49(Homecoming g,int kind,int i,ref Search49 q,long until){
            if(q.stage==0){
                q.here=g.Events16Player;
                q.forward=WorldData.Direction(g.SceneHeading42);
                if(g.Events16Walking){
                    float distance=i<6?65+i*14:154+(i-6)*8;
                    var bearing=g.SceneDue46?WorldData.Direction(g.SceneHeading42+sweep46):q.forward;
                    q.center=q.here+bearing*distance;
                    q.stage=2;
                }else{
                    if(g.Events16Speed<0)q.forward=-q.forward;
                    if(!Road50(g,q.here,out var road)||road.distance>road.width+6)return false;
                    float lead=Mathf.Clamp(Mathf.Abs(g.Events16Speed)*12,120,220);
                    if(i>=6)lead=lead>=200?lead-(i/2-2)*6:Mathf.Clamp(Mathf.Max(lead,156)+(i/2-3)*14,120,220);
                    q.road=new WorldData.RoadWalk49{road=road,point=road.point,best=float.MaxValue,to=-1,left=lead,branch=i<6?i/2:0};
                    q.stage=1;
                }
            }
            if(Stopwatch.GetTimestamp()>=until)return null;
            if(q.stage==1){
                using var timer=Time50(Query50.SceneRoad);
                var found=g.TownData.SceneRoad49(ref q.road,q.forward,until);
                if(found!=true)return found;
                q.center=q.road.point;q.stage=2;
            }
            if(Stopwatch.GetTimestamp()>=until)return null;
            if(q.stage==2){
                if(Quest84Of(kind) is Quest84 quest&&quest.Place(g,out var fixed84,out float turn84)){
                    q.at=fixed84;q.face=turn84;
                    float away=(q.at-q.here).sqrMagnitude;
                    if(away<45*45||away>240*240)return false;
                    q.stage=3;return null;
                }
                if(kind==Events20Protest){
                    var protest=ProtestSpot49(g,ref q,until);
                    if(protest!=true)return protest;
                    if(!g.Events16Walking&&(q.at-q.center).sqrMagnitude>35*35)return false;
                }else{
                    if(!Road50(g,q.center,out var road)||(road.point-q.center).sqrMagnitude>28*28)return false;
                    var axis=WorldData.Direction(road.heading);
                    if(Vector2.Dot(axis,q.forward)<0)axis=-axis;
                    if((i&1)!=0)axis=-axis;
                    q.at=road.point+new Vector2(-axis.y,axis.x)*(road.width+1.6f+(i>=10?1.5f:0));
                    q.face=WorldData.Heading(axis);
                }
                var offset=q.at-q.here;
                if(Vector2.Dot(offset,q.forward)<=0||offset.sqrMagnitude<60*60||offset.sqrMagnitude>240*240)return false;
                q.stage=3;
            }
            if(Stopwatch.GetTimestamp()>=until)return null;
            if(q.stage==3){
                if(g.Coop16Runs){
                    using var timer=Time50(Query50.SceneRoom42);
                    if(!g.SceneRoom42(kind,q.at,g.SceneSeat42))return false;
                }
                q.stage=4;
            }
            if(Stopwatch.GetTimestamp()>=until)return null;
            if(q.stage==4){
                if(!Foot42(g,q.at))return false;
                q.stage=5;
            }
            if(Stopwatch.GetTimestamp()>=until)return null;
            return Hidden50(g,q.at,ref q.ray,until);
        }

        bool Foot42(Homecoming g,Vector2 p){
            using var timer=Time50(Query50.Foot42);
            if(!Events20FootSafe(g,p))return false;
            using(Time50(Query50.Water))if(g.TownView.Crash8Water(p,.35f))return false;
            return Lift50(g,p)<1;
        }

        bool Unseen42(Homecoming g,Vector2 p,bool mugger=false){
            Ray50 ray=default;
            return Hidden50(g,p,ref ray,long.MaxValue,mugger)==true;
        }
        bool? Hidden50(Homecoming g,Vector2 p,ref Ray50 ray,long until,bool mugger=false){
            using var timer=Time50(Query50.Unseen42);
            float d=(p-g.Events16Player).sqrMagnitude;
            if(!g.Events16Walking&&Mathf.Abs(g.Events16Speed)>=20&&d<164*164){
#if AMHERST_TESTS
                if(pending49)short50++;
#endif
                return false;
            }
            if(d>=150*150)return true;
            if(Valley.Headless||!Valley.Cam)return false;
            using var cover=Time50(Query50.Cover42);
            if(ray.t==0){
                ray.eye=Valley.CamPos;
                var line=g.TownData.World(p,Lift50(g,p)+2.1f)-ray.eye;
                // A walker behind the camera needs no wall to hide him.
                if(mugger&&Vector3.Dot(Valley.Cam.transform.forward,line)<-2.5f)return true;
                ray.length=line.magnitude;
                if(ray.length<=1)return false;
                ray.dir=line/ray.length;ray.t=.3f;
                using(Time50(Query50.Buildings))
                    if(g.TownView.Guns27Built(ray.eye,ray.dir,0,ray.length)<ray.length)return true;
                if(Stopwatch.GetTimestamp()>=until)return null;
            }
            // Never publish a nearby cast on the strength of a stale camera ray.
            if((Valley.CamPos-ray.eye).sqrMagnitude>.25f)return false;
            return g.TerrainHit50(ray.eye,ray.dir,ray.length,ref ray.t,until);
        }

        Ray50 layoutRay50;
        bool groundReady50;
        bool pending49;
        int member49,point49;
        float previous49,mugger49;

        // Keep the cast private until every footprint has passed.
        bool? Layout49(Homecoming g,long until){
            int people=events16Folk.Length,cars=people+events20Cars.Length;
            do{
                Vector2 at;
                bool car=member49>=people;
                if(!car){
                    var f=events16Folk[member49];
                    if(!f.on){member49++;continue;}
                    at=f.at;
                    if(!groundReady50&&!Foot42(g,at))return false;
                }else{
                    float face;bool traffic;
                    if(member49<cars){
                        var c=events20Cars[member49-people];
                        if(!c.on){member49++;continue;}
                        at=c.at;face=c.face;traffic=true;
                    }else if(member49<cars+events16Prop.Length){
                        var p=events16Prop[member49-cars];
                        if(!p.on||p.kind is not (3 or 4)){member49++;continue;}
                        at=p.at;face=p.face;traffic=p.kind==3;
                    }else return true;
                    using var timer=Time50(Query50.CarPoint);
                    if(!groundReady50&&point49==0&&!Clear50(g,at))return false;
                    var axis=WorldData.Direction(face);
                    at+=axis*((point49/3-1)*2.5f)+new Vector2(-axis.y,axis.x)*(point49%3-1);
                    if(!groundReady50){
                        if(!g.Events16Resident(at)||g.Events16Indoors(at))return false;
                        using(Time50(Query50.Water))if(g.TownView.Crash8Water(at,.4f))return false;
                        if(!traffic&&Events20OnRoad(g,at)||Lift50(g,at)>=1)return false;
                    }
                }
                groundReady50=true;
                if(Stopwatch.GetTimestamp()>=until)return null;
                var hidden=Hidden50(g,at,ref layoutRay50,until,events16Kind==Events20Mugger);
                if(hidden!=true)return hidden;
                groundReady50=false;layoutRay50=default;
                if(!car||++point49==9){point49=0;member49++;}
            }while(Stopwatch.GetTimestamp()<until);
            return null;
        }

        bool Clear50(Homecoming g,Vector2 p){
            using var timer=Time50(Query50.Events16Clear);
            return g.Events16Clear(p);
        }

        bool ContinueLayout49(Homecoming game){
            long start=Stopwatch.GetTimestamp();
#if AMHERST_TESTS
            measuring50=true;
#endif
            bool? valid=Layout49(game,Deadline49(start));
#if AMHERST_TESTS
            Sample49(start);
#endif
            if(!valid.HasValue)return true;
            bool driving=resume50>0&&!game.Events16Walking;
            var offset=events16At-game.Events16Player;
            bool fixed84=Quest84Of(events16Kind)?.Place(game,out _,out _)??false;
            bool passed=resume50>0&&!fixed84&&Vector2.Dot(offset,WorldData.Direction(game.SceneHeading42))*(game.Events16Speed<0?-1:1)<=0;
            bool shortLead=driving&&Mathf.Abs(game.Events16Speed)>=20&&offset.sqrMagnitude<164*164;
            if(!valid.Value||passed||shortLead||!game.Events16Resident(events16At)||
                (game.Events16Player-events16At).sqrMagnitude>240*240){
#if AMHERST_TESTS
                rejected50++;
                if(passed)passed50++;
                if(shortLead&&valid.Value)short50++;
#endif
                int resume=resume50;
                Events16Clear("fresh");
                if(resume>0)Retry50(resume,game.SceneDue46);
                return false;
            }
            pending49=false;
            events16LiveOn=true;
            return Publish49(game,events16Kind,false);
        }

        float Events16NextWait(int salt){
#if AMHERST_TESTS
            if(probing42)return 20;
#endif
            float u=Valley.Hash01(salt+events16Game.SceneSeat42*31,events16Rep+17);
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

        internal bool Events16TakesKeys=>Events16Asking||Events16TakesPart;
        internal static bool Scene128OnFoot(int kind)=>kind>=40&&Quest84Of(kind)!=null;
        // Routes and Exhibits lend their speakers to other shows.
        internal bool Scene128Ambience(int speaker)=>speaker switch {
            124043=>Now84 is Season127Story or ShowWild127,
            124490 or 124491=>Now84 is ShowVerse127,
            127056=>true,
            _=>false
        };
        bool Scene124OnFoot=>Scene128OnFoot(events16Kind);
        internal static int Scene128Radius(int kind)=>Quest84Of(kind) switch {
            Civic124Story or ShowValley127=>32,
            ShowExhibits124=>28,
            _=>0
        };
        bool Scene124Blocked(Homecoming game)=>Scene124OnFoot&&!game.coop29Helper.HasValue&&
            (!game.RacingPond84||Events16Menu(game)||Pad16.Lost||Valley.Page!=0||
             coop29Mirror>=0&&!game.Scene124LeaderNear(coop29Mirror,events16Kind,events16At));
        bool Events16KeyTaken(Homecoming game){
            if(Scene124Blocked(game))return true;
            if(events16Joined||Mugger20IsAsking())return false;
            if(game.Events16MissionWantsE)return true;
            if(Shops15Host.Events16ShopWantsE)return true;
            if(game.Heat21HoldsE)return true;
            if(Rooms19Host.WantsE)return true;
            return false;
        }

        bool Events16TapUse(Homecoming game){
#if AMHERST_TESTS
            if(events16Probe&&events16ProbeTap){events16ProbeTap=false;return true;}
#endif
            return game.Events16Tap(Cmd.Interact);
        }

        bool Events16HeldUse(Homecoming game){
#if AMHERST_TESTS
            if(events16Probe&&events16ProbeHold)return true;
#endif
            return game.Events16Held(Cmd.Interact);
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
            if(Scene124Blocked(game)){events16HoldArmed=false;events16Hold=0;return;}
            if(!game.GameOwnsInput||game.Events16Aboard)return;
            if(!events16LiveOn)return;
            if(events16Kind==Lord124Kind&&events20Asking&&lord124Shown!=Lord124Page)return;
            if(events16Kind==Events20Mugger&&Mugger20IsAsking()&&Mugger20ReadInput(game,dt))return;
            if(events20Asking&&!Shops15Host.Pad16MenuUp&&!game.Mugger20InConversation&&Events20ReadSpecial(game,dt))return;
            if(Events16KeyTaken(game)){events16HoldArmed=false;events16Hold=0;return;}
            if(Events20ReadSpecial(game,dt))return;
            if(events16Kind==Events16Visitor&&events16Phase==2){
                for(int i=0;i<3;i++)if(game.Events16Tap(Cmd.Answer1+i)){Events16Answer(game,i);return;}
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

        internal bool Events16Begin(Homecoming game,int kind,Vector2 at,float face,bool force,int resume=0){
            if(Events16NeedsPeople(kind)&&!game.Events16FolkReady)return false;
            if(!force&&kind==Events20Mugger&&!Unseen42(game,at,true))return false;
            if(game.Coop16Runs){
                if(events16LiveOn||pending49)return false;
                return game.Coop29Encounter(kind,at,(yes,n)=>{
                    bool ready=yes&&game.Events16Alive&&!events16LiveOn&&!pending49&&
                        (game.Events16Player-at).sqrMagnitude<=240*240&&
                        (kind==26?SlipTown84&&game.Order126Ready():(force||game.Calm31)&&!Events16Busy(game));
                    if(yes&&!ready)game.Coop29ReleaseScene(n);
                    bool began=ready&&Coop29BeginLocal(game,kind,at,face,force,n);
                    if(kind==26)Shops15Host.Order126Reply(began);
                });
            }
            return Coop29BeginLocal(game,kind,at,face,force,0,resume);
        }
        bool Coop29BeginLocal(Homecoming game,int kind,Vector2 at,float face,bool force,int number,int resume=0){
            if(!force&&number!=0&&(!Unseen42(game,at,kind==Events20Mugger)||!Foot42(game,at)
                ||kind!=Events20Mugger&&!(Quest84Of(kind)?.Place(game,out _,out _)??false)&&Vector2.Dot(at-game.Events16Player,WorldData.Direction(game.SceneHeading42))
                    *(game.Events16Speed<0?-1:1)<=0)){
                game.Coop29ReleaseScene(number);return false;
            }
            Events16Clear("fresh");
            coop29Number=number;
            events16Kind=kind;events16LiveOn=true;events16Joined=false;
            events16Phase=0;events16Age=0;events16Play=0;events16Got=0;events16Hits=0;events16Ask=0;events16AskRight=0;events16Stake=0;
            events16At=at;events16Home=at;events16Mark=at;events16Goal=at;events16MarkOn=true;
            events16Cash0=game.StreetCash;
            events16Near="";events16GoalLine="";
            events16HoldArmed=false;events16Hold=0;events16HoldFired=false;
            Events20EnsureHistory();
            previous49=events20LastAt[kind];mugger49=mugger20LastAt;
            Events20OnBegin(kind,force);
            Events16SpawnKind(game,kind,at,face);
            if(!force){
                pending49=true;events16LiveOn=false;
                member49=point49=0;layoutRay50=default;groundReady50=false;
                resume50=resume;
#if AMHERST_TESTS
                layouts50++;
#endif
                // Validation gets the next frame's full search budget.
                return resume>0||ContinueLayout49(game);
            }
            return Publish49(game,kind,true);
        }

        bool Publish49(Homecoming game,int kind,bool force){
            events16Last=kind;events16Wait=Events16NextWait(Valley.Frame);
            game.SceneStarted46(kind);
            Events16Greet(game,kind);
            if(kind==26){forced84=false;events16Joined=true;}
            else if(force&&kind!=Events20Mugger)events16Joined=false;
            Notify42();
            return true;
        }

        void Events16LiveTick(Homecoming game,float dt){
            if(dt<=0)return;
            Notify42();
            if(events16Joined)events16Play+=dt;
            if(events16Joined)for(int i=0;i<Events16FolkMax;i++)
                if(events16Folk[i].on&&events16Folk[i].aboard){events16At=game.Events16Player;break;}      // they came along
            if(game.Events16MissionBusy){Events16Clear("mission");return;}
            float far=Vector2.Distance(game.Events16Player,events16At);
            if(events16Joined)far=Mathf.Min(far,Vector2.Distance(game.Events16Player,events16Mark));      // the way to the goal counts as staying
            if(!events16Joined){
                if(far<=120)near42=true;
                if(near42)events16Age+=dt;
                // Who stops or turns off before getting near must not wait for the next one for good.
                idle42+=dt;
                if(events16Age>=Mathf.Min(90,Events20IgnoreSeconds())||idle42>=150||far>=320){Events20Ignored(game);Events16Clear("ignored");return;}
            }else if(far>=Events16Leave+40f){Events16FailKind(game,"left");return;}
            Events16KindTick(game,dt);
            if(!events16LiveOn)return; // A close here must not rebuild the prompt for kind -1.
            Events16FolkTick(game,dt);
            Events16PropTick(game,dt);
            Events20LiveTick(game,dt);
            Notify42();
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
            if(Now84 is StreetTown84 street)street.Hint(game);
        }

        internal void Events16Say(string who,string line,float seconds){
            events16Who=who??"";
            events16Say=line??"";
            events16SayLeft=seconds;
        }

        // False, and nothing moves, when the player has less than is asked for.
        internal bool Events16Pay(Homecoming game,int dollars,string why){
            if(game==null)return false;
            if(dollars<0&&(game.coop29Helper.HasValue||game.StreetCash<-dollars))return false;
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
                    if(events16Kind==27&&events16Folk[i].act84==4||events16Kind==28&&i==0||events16Kind==25&&i==0&&events16Folk[i].act84==1||
                       events16Kind>=Quest84First&&events16Folk[i].act84>=20)continue;
                    var v=Events128Focus(i,player)-events16Folk[i].at;
                    if(v.sqrMagnitude<64f&&v.sqrMagnitude>.2f)
                        events16Folk[i].face+=Mathf.Clamp(Events16Angle(events16Folk[i].face,WorldData.Heading(v)),-3f*dt,3f*dt);
                    continue;
                }
                var was=events16Folk[i].at;
                if(events16Kind>=Events16KindCount)Events20WalkFoot(game,ref events16Folk[i].at,ref events16Folk[i].face,to,pace,dt,events16Kind==Events20Mugger||events16Kind>=Quest84First&&fights84[i]);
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
                    ref var truck=ref events16Prop[i];
                    float meters=Mathf.Min(to.magnitude,step);
                    var forward=WorldData.Direction(truck.face);
                    truck.steer79.Lane79(ref truck.at,ref forward,truck.at+to.normalized*meters,to.normalized,meters,Cars18.Pickup,dt,game);
                    truck.face=WorldData.Heading(forward);truck.travel=truck.steer79.travel79;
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
            Face127EventEnd();
            search49=default;
            if(pending49){
                pending49=false;
                events20LastAt[events16Kind]=previous49;mugger20LastAt=mugger49;
            }
            if(announced42){
                Notify42();
                if(joined42&&coop29Number!=0&&events16Game!=null)events16Game.SceneJoined42(coop29Number);
                Scene31?.Invoke(events16Kind,origin42,2);
            }
            // The wait counts from the end, whatever ended it.
            if(announced42&&!forced84&&(coop29Mirror<0||events16Joined)&&events16Kind>=0&&events16Kind!=Events20Mugger)events20LastAt[events16Kind]=Valley.Time;
            announced42=joined42=near42=false;attempt42=0;idle42=0;
            int number=coop29Number;
            coop29Number=0;coop29Mirror=-1;coop29Line=null;
            if(number!=0&&events16Game!=null)events16Game.Coop29ReleaseScene(number);
            Events20Clear(why);
            for(int i=0;i<Events16FolkMax;i++)events16Folk[i]=default;
            for(int i=0;i<Events16PropMax;i++)events16Prop[i]=default;
            events16FolkN=0;events16PropN=0;
            events16LiveOn=false;events16Joined=false;events16MarkOn=false;
            events16Kind=-1;events16Phase=0;events16Near="";events16GoalLine="";
            events16AskQ="";events16Ask0=events16Ask1=events16Ask2="";
            lord124Shown=0;
            events16Marks.Clear();
            // The closing line outlives the encounter. It goes only when the scene it was said in does.
            if(why=="unload"||why=="server"||why=="fault"||why=="fresh"||why=="left the place"){events16Say="";events16Who="";events16SayLeft=0;}
            events16HoldArmed=false;events16Hold=0;events16HoldFired=false;
            if(events16Game!=null)events16Game.Events16CastHide();
        }

        internal bool Events16Active=>events16LiveOn;
        internal bool Box46=>events16LiveOn&&(events16Near.Length>0||events16Joined&&events16GoalLine.Length>0);
        // A nearby encounter alone does not count as taking part.
        internal bool Events16TakesPart=>events16LiveOn&&events16Joined;
        internal Vector2 Events16MarkNow=>events16Mark;
        internal Vector2 Events16HomeNow=>events16Home;
#if AMHERST_TESTS
        internal int Events16PeopleLive{
            get{
                int n=0;
                for(int i=0;i<Events16FolkMax;i++)if(events16Folk[i].on)n++;
                for(int i=0;i<Events16PropMax;i++)if(events16Prop[i].on)n++;
                return n;
            }
        }
        internal int Events16KindNow=>events16Kind;
        internal int Events16PhaseNow=>events16Phase;
        internal int Events16RepNow=>events16Rep;
        internal Vector2 Events16GoalNow=>events16Goal;
        internal bool Events16JoinedNow=>events16Joined;
        internal string Events16NearNow=>events16Near;
        internal string Events16SayNow=>events16Say;
        internal bool Events16SayShowing=>events16SayLeft>0&&events16Say.Length>0;
        internal bool MuggerPending67=>pending49&&events16Kind==Events20Mugger;
        internal string Events16GoalShown=>events16GoalShown;
#endif
        // True while an event offers something: a greeting prompt then stays away (one prompt at a time).
        internal static bool Events16Offers=>events16Live!=null&&events16Live.events16LiveOn&&(events16Live.events16Near.Length>0||events16Live.Events16Asking);
        internal bool Events16Asking=>events16LiveOn&&(events16Kind==Events16Visitor&&events16Phase==2||Events20IsAsking());
        internal int Events16AskCount=>!Events16Asking?0:events16Ask2.Length>0?3:2;
#if AMHERST_TESTS
        internal int Events16AskNow=>events16Ask;
        internal int Events16GotNow=>events16Got;
        internal Vector2 Events16CornerNow=>events16Corner;
        internal void Events16SetRep(int v){events16Rep=Mathf.Clamp(v,-100,100);}
        internal void Events16ProbePress(){events16ProbeTap=true;}
        // For another system's test: end what is running and start nothing more.
        internal void Events16ProbeHush(){events16Wait=1e9f;if(events16LiveOn)Events16Clear("test");}
        internal void Events16ProbeHold(bool on){events16ProbeHold=on;}
        internal int Events16BodiesShown=>events16Game!=null?events16Game.Events16CastShown:0;
        internal Mesh Events16CrateMesh=>events16Crate;
        internal Mesh Events16BagMesh=>events16Bag;
        internal Mesh Events16DogMesh=>events16Dog;
        internal Mesh Events16DogLegMesh=>events16DogLeg;
        internal bool Events16FolkReadyNow=>events16Game!=null&&events16Game.Events16FolkReady;
#endif

        internal int Events16FindFolk(byte role){
            for(int i=0;i<Events16FolkMax;i++)if(events16Folk[i].on&&events16Folk[i].role==role)return i;
            return -1;
        }

#if AMHERST_TESTS
        internal Vector2 Events16FolkAt(int i)=> (uint)i<Events16FolkMax?events16Folk[i].at:events16At;
#endif

        public static void Events16Marks(List<Vector2> spots){
            if(spots==null)return;
            spots.Clear();
            var host=events16Live;
            if(host==null||!host.events16Ready||!host.events16LiveOn||!host.events16MarkOn)return;
            if(host.events16Game!=null&&host.events16Game.Events16Server)return;
            spots.Add(host.events16Mark);
            if((host.events16Goal-host.events16Mark).sqrMagnitude>16f)spots.Add(host.events16Goal);
        }

        void Events16DrawWorld(){
            if(!events16Ready||events16Game==null||Valley.Failed("events"))return;
            // Lord's hand props and cast must share the same postcard frame.
            if(events16Game.Events16Server||events16Game.Events16Clean&&!events16Game.exposingOdd84&&events16Kind!=Lord124Kind){
                events16Game.Events16CastHide();return;
            }
            if(!events16LiveOn){events16Game.Events16CastHide();return;}
            var data=events16Game.TownData;
            if(data==null)return;
            events16Game.Events16CastBegin();
            Events16BindCast();
            events16Game.Events16CastEnd();
            Events20DrawWorld(data);
            Face127EventLine();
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
                if(events16Kind==Lord124Kind&&i==0&&f.act84==5)continue;
                int hash=i*17+f.role*31+events16Kind*13;
                int body84=Now84?.Body(events16Game,i,f.role)??-1;
                bool woman=f.role==0||f.role==3||f.role==10||f.role==11||f.role==13?(hash&1)==0:f.role==5||f.role==16;
                int body=body84>=0?body84:f.role==Events20RoleMugger?events16Game.Mugger20Body():events16Game.Events16Body(hash,woman);
                Color tint=Color.Lerp(Color.white,f.tint*1.85f,.72f);
                events16Game.Events16CastShow(i,body,tint,f.at,f.face,f.pace,f.down,dt,
                    i==0&&!events16Joined&&events16Kind<Quest84First&&events16Kind!=Events20Mugger&&events16Kind!=Events20Protest&&events16Kind!=Events20Proposal);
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
                int thief=Events16FindFolk(1);
                if(thief>=0&&!events16Folk[thief].down&&
                    events16Game.Events20CastHand(thief,false,0,out var bag,out var facing,out _,19)){
                    foot=bag;turn=facing;
                }
                var pose=Matrix4x4.TRS(foot,turn,Vector3.one);
                Events16Put(events16Bag,events16Leather,pose,0);
                Events16Put(events16Bag,events16Strap,pose,1);
            }
        }

        Shown18 events16Shown;
        void Events16Put(Mesh mesh,Material material,Matrix4x4 pose,int sub=0){
            if(mesh==null||material==null)return;
            if(sub>=mesh.subMeshCount)return;
            if(!events16Shown)events16Shown=Shown18.New("Street event things",transform);
            events16Shown.Put(mesh,material,pose,sub);
        }

        void Events16DrawHud(){
            if(events16Game==null||events16Game.Events16Clean||events16Game.Events16Server)return;
            if(Valley.Failed("events"))return;
            if(Valley.Page==0){Events20DrawBubbles();Events16DrawPlay();}
        }

        // Near and goal share a 255-character printable scene packet with the dialogue and choices.
        // Keep the device alternatives local so each guest sees their own bindings.
        const string Events16AnswerPrompt="{Answers}";
        static string Events16Prompt(string prompt)=>Pad16.Text(prompt==Events16AnswerPrompt?
            Pad16Hints.Either("{Answer1} {Answer2} {Answer3} answer","{Wheel} + {Look}: answer 1, 2 or 3"):prompt);

        string events16GoalShown="";

        readonly string[] events16Answers=new string[3],events16Choices=new string[3];
        readonly int[] events16ChoiceKeys=new int[3];
        string Events16Choice(int index,string answer){
            bool mug=Mugger20IsAsking();
            int stamp=Pad16Hints.Stamp*2+(mug?1:0);
            if(events16Choices[index]==null||events16Answers[index]!=answer||events16ChoiceKeys[index]!=stamp){
                events16Answers[index]=answer;events16ChoiceKeys[index]=stamp;
                string key=index==0?Pad16Hints.Either("{Answer1}","{Wheel} + {Look} 1"):
                    index==1?Pad16Hints.Either("{Answer2}","{Wheel} + {Look} 2"):Pad16Hints.Either("{Answer3}","{Wheel} + {Look} 3");
                if(mug)key=(index==0?Pad16Hints.Either("{Interact}","{Talk}"):Pad16Hints.Either("{Primary}","{Punch}"))+" / "+key;
                events16Choices[index]=Pad16.Text(key)+"   "+answer;
            }
            return events16Choices[index];
        }

        (string line,int distance,bool feet,string direction) events16GoalKey;
        string Events16GoalText(){
            string line=Events16Prompt(events16GoalLine);
            float far=Vector2.Distance(events16Game.Events16Player,events16Mark);
            bool show=events16MarkOn&&far>16f,feet=far<152;
            int distance=show?Mathf.RoundToInt(feet?far*3.28084f:far/1609.344f*100):0;
            string direction=show?Events16Where(events16Game.Events16Player,events16Mark):"";
            var key=(line,distance,feet,direction);
            if(events16GoalKey==key)return events16GoalShown;
            events16GoalKey=key;
            return show?line+"   "+(feet?distance+" ft ":(far/1609.344f).ToString("0.00",CultureInfo.InvariantCulture)+" mi ")+direction:line;
        }

        int lord124Shown;
        int Lord124Page=>events16Ask2==Lord124.Lord124More?1:2;
        void Events16DrawPlay(){
            bool show128=events16Kind is >=40 and <=51 or >=53 and <=63;
            bool asking=Events16Asking&&events16AskQ.Length>0&&!Scene124Blocked(events16Game);
            // A remote reply can change the menu before this frame reads local input.
            lord124Shown=asking&&events16Kind==Lord124Kind?Lord124Page:0;
            bool task=events16LiveOn&&(events16Joined||events16Game.SideTask46&&!Side15Host.Events16SideBusy);
            if(task&&Now84 is StreetTown84 street&&street.Remaining.Length>0){
                Events16Fill(452,228,54,36,Events16Shade);
                Events16Text(street.Remaining,458,232,48,28,14,Events16Gold,true);
            }
            // A helper can arrive by bike while the leader is on foot.
            string prompt=events16Near;
            if(task&&!asking&&events16MarkOn){
                var g=events16Game;
                float d=(g.Events16Player-events16Mark).sqrMagnitude;
                if(Scene124OnFoot&&d<36){
                    if(!g.RacingPond84)prompt=Homecoming.Hint132Walk;
                    else if(coop29Mirror>=0&&!g.Scene124LeaderNear(coop29Mirror,events16Kind,events16At))
                        prompt="Wait for the leader to come back";
                }
                if(events16Kind>=Quest84First&&!events16Joined&&string.IsNullOrEmpty(prompt)&&d<64&&!Events16KeyTaken(g)&&!Events16Reach(g))
                    prompt="Move closer to the marker";
                if(events16Joined&&coop29Mirror<0){
                    if(events16Kind==Events16Crates&&!g.Events16Walking&&d<22*22)prompt=Homecoming.Hint132Walk;
                    if((events16Kind is Events16Stranded or Events16Student && d<144)||
                       (events16Kind==Events20LostStudent&&d<169))
                        prompt=g.Events16Walking?Homecoming.Hint132Car:Homecoming.Hint132Stop;
                }
            }
            if(task&&!string.IsNullOrEmpty(prompt)){
                events16Game.Task46();
                float x=26,y=show128?112:228,w=420;
                Events16Fill(x,y,w,36,Events16Shade);
                Events16Fill(x,y,3,36,Events16Gold);
                Events16Text(Events16Prompt(prompt),x+12,y+4,w-20,28,14,Events16Milk,true);
            }
            else if(task&&events16Joined&&events16GoalLine.Length>0){
                events16Game.Task46();
                float x=26,y=show128?112:268,w=420;
                Events16Fill(x,y,w,28,Events16Shade);
                events16GoalShown=Events16GoalText();
                Events16Text(events16GoalShown,x+12,y+2,w-20,24,13,Events16Mint,false);
            }
            if(!asking&&events16SayLeft>0&&events16Say.Length>0){
                float low=Hud.H-(show128?108:168);
                Events16Fill(Hud.W*.5f-290,low-78,580,72,Events16Shade);
                Events16Text(events16Who,Hud.W*.5f-274,low-74,548,20,13,Events16Mint,true);
                Events16Text(Pad16.Text(events16Say),Hud.W*.5f-274,low-52,548,40,16,Events16Milk,false);
            }
            if(asking){
                float top=Hud.H-268;
                if(!Mugger20IsAsking()){     // the mugger's words stand over his head; here only the time and the choice
                    Events16Fill(Hud.W*.5f-290,top,580,28,Events16Shade);
                    Events16Text(events16AskQ,Hud.W*.5f-278,top,556,28,15,Events16Gold,true);
                }
                Mugger20DrawHudBar(top);
                Events16Fill(Hud.W*.5f-290,top+30,580,24,Events16Shade);
                Events16Text(Events16Choice(0,events16Ask0),Hud.W*.5f-278,top+30,556,24,14,Events16Milk,false);
                Events16Fill(Hud.W*.5f-290,top+54,580,24,Events16Shade);
                Events16Text(Events16Choice(1,events16Ask1),Hud.W*.5f-278,top+54,556,24,14,Events16Milk,false);
                if(events16Ask2.Length>0){
                    Events16Fill(Hud.W*.5f-290,top+78,580,24,Events16Shade);
                    Events16Text(Events16Choice(2,events16Ask2),Hud.W*.5f-278,top+78,556,24,14,Events16Milk,false);
                }
            }
        }

        static void Events16Fill(float x,float y,float w,float h,Color c)=>Hud.Layer("events").Block(x,y,w,h,0,c);
        static void Events16Text(string s,float x,float y,float w,float h,int size,Color color,bool heavy)=>
            Hud.Layer("events").Word(s,x,y,w,h,size,color,heavy?"heavy":null,TextAnchor.MiddleLeft,true);

        void Events16MakeMeshes(){
            events16Lit=Valley.NewMaterial("Lit");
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
            events16Crate=Events16CrateMeshMake();
            events16Bag=Events16BagMeshMake();
            events16Dog=Events16DogMeshMake();
            events16DogLeg=Events16DogLegMeshMake();
            events16Wallet=Events16WalletMeshMake();
        }


        static Mesh Events16BallMesh(){
            var src=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var mesh=Object.Instantiate(src.GetComponent<MeshFilter>().sharedMesh);
            mesh.name="events16 ball";
            Object.Destroy(src);
            return mesh;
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
                // The inside and outside follow the arch, while the edges face along Z.
                var outward=Vector3.Cross(v[b]-v[a],Vector3.forward);
                Events16Tri(v,strap,a,b,a+1,-outward);
                Events16Tri(v,strap,a+1,b,b+1,-outward);
                Events16Tri(v,strap,a+2,a+3,b+2,outward);
                Events16Tri(v,strap,a+3,b+3,b+2,outward);
                Events16Tri(v,strap,a,a+2,b,Vector3.back);
                Events16Tri(v,strap,a+2,b+2,b,Vector3.back);
                Events16Tri(v,strap,a+1,b+1,a+3,Vector3.forward);
                Events16Tri(v,strap,a+3,b+1,b+3,Vector3.forward);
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

#if AMHERST_TESTS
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
#endif

        void Events16Dispose(){
            Events16Save();
            Events16Unload();
            events16Ready=false;events16Game=null;
        }

        // The people, meshes and materials made for one load of the game.
        void Events16Unload(){
            Events16Clear("unload");
            if(!ReferenceEquals(events16Owner,null))events16Owner.Events16CastDispose();      // also when Unity has destroyed it
            events16Owner=null;
            if(events16Shown){Object.Destroy(events16Shown.gameObject);events16Shown=null;}
            Events16DropAssets();
        }
        void Events16DropAssets(){
            Events16Drop(ref events16Lit);Events16Drop(ref events16Dark);
            Events16Drop(ref events16Wood);Events16Drop(ref events16Apple);Events16Drop(ref events16Leather);Events16Drop(ref events16Strap);
            Events16Drop(ref events16CoatA);Events16Drop(ref events16CoatB);Events16Drop(ref events16CoatC);Events16Drop(ref events16CoatD);
            Events16DropMesh(ref events16Ball);
            Events16DropMesh(ref events16Crate);
            Events16DropMesh(ref events16Bag);Events16DropMesh(ref events16Dog);
            Events16DropMesh(ref events16DogLeg);Events16DropMesh(ref events16Wallet);
            Events20DropAssets();
        }
        static void Events16Drop(ref Material m){if(m){Object.Destroy(m);m=null;}}
        static void Events16DropMesh(ref Mesh m){if(m){Object.Destroy(m);m=null;}}

        void Events16Save(){
            if(!events16Ready)return;
            Save84();
            Homecoming.U4Save.Set(Events16SaveKey,events16Rep.ToString(CultureInfo.InvariantCulture));
            Homecoming.U4Save.Flush();
        }
        void Events16Load(){
            Mugger20LoadOwed();
            Load84();
            if(Homecoming.U4Save.Get(Events16SaveKey)==null)return;
            int.TryParse(Homecoming.U4Save.Get(Events16SaveKey),NumberStyles.Integer,CultureInfo.InvariantCulture,out events16Rep);
            events16Rep=Mathf.Clamp(events16Rep,-100,100);
        }

#if AMHERST_TESTS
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
#endif
    }
}
