using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming : MonoBehaviour
    {
        WorldData data;
        Neighborhood town;
        Camera lens;
        Transform car;
        Soundscape sound;
        Vector2 player, parked;
        Overpasses.Deck floor,parkFloor;
        Vector2 lastPose;
        bool BridgeBarrier(Vector2 p,float radius){
            var b=data.spans.At(p);
            return (b!=null&&b.Contact(p,radius,floor==b))||data.spans.ApproachRail(p,radius);
        }
        void Layer(){
            if(!motoring&&(data.boltwood!=null||data.tunnels!=null)){
                if(BoltwoodStep(player,out var nextSite))boltwoodPose=nextSite;
                else if((lastPose-player).sqrMagnitude>25)BoltwoodPlace(player,0);
            }
            var b=data.spans.At(player);
            if(b==null)floor=null;
            else if(floor!=b&&!b.Contains(lastPose))
                // Upper travel enters from an abutment. Crossing the footprint
                // sideways never promotes a vehicle on a skewed lower street.
                floor=Mathf.Abs(b.Along(lastPose))>=b.end-.01f?b:null;
            lastPose=player;
        }
        float heading, parkedHeading, speed, yaw, bodyAngle, gaze, pitch, steering, wheelAngle;
        float footDistance=3.12f;
        bool walking, cruise, hood, onFootView, clearDay, ready, mute, cleanFrame, showStats;
        string status="Loading the Pioneer Valley", toast="";
        float toastUntil, recheck, nextSave;
        int target=-1, next, page, visited, photos;
        float remaining;
        Match street;
        List<Vector2> route=new List<Vector2>();
        const string SaveKey="amherst.homecoming.v1";
        // Window16Tap also indexes Keys. Idle detection stays on the device.
        sealed class I1Keys {
            internal UnityEngine.InputSystem.Controls.AnyKeyControl anyKey=>Keyboard.current.anyKey;
            internal readonly struct Press {
                internal readonly bool wasPressedThisFrame;
                internal Press(Key key){wasPressedThisFrame=Actions.Tap(Actions.Command(key));}
            }
            internal Press this[Key key]=>new Press(key);
        }
        readonly I1Keys i1Keys=new I1Keys();
        I1Keys Keys=>testing||Keyboard.current==null?null:i1Keys;
        bool Tap(Key key)=>I1Tap(Actions.Command(key),key);
        bool Held(Key key)=>I1Held(Actions.Command(key),key);
        bool I1Tap(Cmd action)=>I1Tap(action,Actions.Legacy(action));
        bool I1Held(Cmd action)=>I1Held(action,Actions.Legacy(action));
        bool I1Tap(Cmd action,Key key)=>!Switch30Mask&&!openingOn&&!Coop16Mask(key)&&!Mask14(key)&&
            ((testing?castTaps.Contains(key):Actions.Tap(action))||ExtraTap(key));
        bool I1Held(Cmd action,Key key)=>!Switch30Mask&&!openingOn&&!Coop16Mask(key)&&!Mask14(key)&&
            ((testing?castHeld.Contains(key):Actions.Held(action))||ExtraHeld(key));
        static float Angle(float from,float to)=>Mathf.DeltaAngle(from*Mathf.Rad2Deg,to*Mathf.Rad2Deg)*Mathf.Deg2Rad;
        string toastLiteral,toastSuffix,toastDisplay;
        // Leave player-authored text outside the hint parser, including names next to a control.
        string ToastDisplay(){
            string suffix=Pad16.Text(toast);
            if(toastLiteral==null)return suffix;
            if(toastDisplay==null||toastSuffix!=suffix){
                toastSuffix=suffix;
                toastDisplay=toastLiteral+suffix;
            }
            return toastDisplay;
        }
        readonly Queue<(string message,float seconds,string literal)> notices36=new Queue<(string,float,string)>(16);
        void Tell(string message,float seconds=3,string literal=null){
            if(coop29Away){Coop29Tell(coop16PoliceFor,literal==null?message:literal+message,seconds);return;}
            if(HoldNotices36){
                notices36.Enqueue((message,seconds,literal));
                return;
            }
            notice46=false;toastLiteral=literal;toastDisplay=null;
            toast=message;toastUntil=Time.unscaledTime+seconds;
        }
        [Serializable] class Progress {
            public Switch30Life[] lives;
            public string pinName;
            public Vector2 pinPoint;
            public int previous;
            public float x,z,heading;
            public int visited,photos,goal,chapter,layer;
            public int first46; public float elapsed46; public bool tourOff46;
            public bool mute,day,opening;public int weather;
        }
        internal static ProgressFile U4Save {get;private set;}

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void U4Open(){
            // Hosts can load in Awake. Choose the destination once, before any of them run.
            U4Save=new ProgressFile(U4Folder,U4Migrate,U4Validate,message=>Debug.LogError("AMHERST "+message));
            Application.quitting+=U4Save.Close;
        }

        static string U4Folder(){
            if(Coop16ServerArgs())return null;
#if AMHERST_TESTS
            if(Valley.Testing&&Valley.Has("-first31Probe"))return null;
#endif
            if(!Valley.Testing)return Application.persistentDataPath;

            // Match PlayCheck.TestFolder. Reject a misconfigured output inside the live profile.
            string output=Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Path.Combine(Application.temporaryCachePath,"AmherstPlayCheck");
            string DirectoryPrefix(string path)=>Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(DirectoryPrefix(output).StartsWith(DirectoryPrefix(Application.persistentDataPath),StringComparison.OrdinalIgnoreCase))
                throw new IOException("Test output overlaps the player save folder.");
            return output;
        }

        static void U4Migrate(JObject entries){
            if(Valley.Testing)return;
            foreach(string key in new[]{SaveKey,AppearanceKey,ExtrasKey,Events16Host.Events16SaveKey,
                Homes16Host.Homes16Key,Market15Host.Market15SaveKey,Shops15Host.Shops15Key,
                Side15Host.Side15SaveKey,Skills16.Skills16SaveKey,Radio15.Radio15Save,Radar15.Radar15SaveKey}){
                if(!PlayerPrefs.HasKey(key))continue;
                string value=PlayerPrefs.GetString(key);
                try{U4Validate(key,value);entries[key]=value;}
                catch(Newtonsoft.Json.JsonException e){Debug.LogError("AMHERST skipped invalid legacy entry "+key+": "+e.Message);}
            }
            if(PlayerPrefs.HasKey(CandidoKey))entries[CandidoKey]=PlayerPrefs.GetInt(CandidoKey).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if(PlayerPrefs.HasKey(SkipKey))entries[SkipKey]=PlayerPrefs.GetInt(SkipKey).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        static void U4Validate(string key,string value){
            if(key!=SaveKey&&key!=AppearanceKey&&key!=ExtrasKey)return;
            if(!(Activities.Json.Parse(value) is JObject))throw new Newtonsoft.Json.JsonException("Invalid progress object "+key);
            try{
                if(key==SaveKey)JsonUtility.FromJson<Progress>(value);
                else if(key==AppearanceKey)JsonUtility.FromJson<Appearance>(value);
                else new Valley.Store().FromJson(value);
            }catch(ArgumentException e){throw new Newtonsoft.Json.JsonException("Invalid progress object "+key,e);}
        }

        IEnumerator Start(){
            StartTests();
            coop16ServerOn=Coop16ServerArgs();              // no player of this computer is read or saved
            Valley.ReadHeadless();                          // before anything is streamed
            if(!coop16ServerOn)Actions.Start(testing);
            showStats=testing&&Array.IndexOf(Environment.GetCommandLineArgs(),"-timingOverlay")>=0;
            Application.runInBackground=testing;
            Application.targetFrameRate=-1;QualitySettings.vSyncCount=1;
            paceDisplay=!testing||Array.IndexOf(Environment.GetCommandLineArgs(),"-pacedRide")>=0;
#if DEVELOPMENT_BUILD && AMHERST_TESTS
            if(testing&&Array.IndexOf(Environment.GetCommandLineArgs(),"-traceAmherst")>=0){
                routeTrace=new UnityEngine.Rendering.GraphicsStateCollection();
                Require(routeTrace.BeginTrace(),"Metal state trace unavailable");
                Application.quitting+=SaveRouteStates;
            }
#endif
            PrepareUI();
            SetLighting();
            use72=!coop16ServerOn&&!Valley.Headless&&(!testing||Valley.Has("-start72Probe"));
            if(use72)Cover72();
#if AMHERST_TESTS
            if(testing&&Valley.Has("-start72Probe"))StartCoroutine(ShotGuard(Probe72()));
#endif
            Intro30Begin();
            while(Intro30Covers&&!intro30Started)yield return null;
            bool lightCheck=testing&&Array.IndexOf(Environment.GetCommandLineArgs(),"-lightCheck")>=0;
            if(lightCheck||(testing&&Array.IndexOf(Environment.GetCommandLineArgs(),"-offscreenTour")>=0)){
                auditTarget=TestPicture(lightCheck?960:1920,lightCheck?540:1080);
                lens.targetTexture=auditTarget;
                mute=true;
                // Diagnostic only. Keep the ordinary player and the reference
                // run synchronized with the display.
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-timingProbe")>=0)
                    QualitySettings.vSyncCount=0;
            }
            string root=Path.Combine(Application.streamingAssetsPath,"Amherst");
            string rules=Resources.Load<TextAsset>("RoadRules").text;
            var loader=Task.Run(()=>new WorldData(root,rules));
            // Read the independent building directory and request the two large
            // Resources assets while the map is being decoded.
            double requests31=Time.realtimeSinceStartupAsDouble;
            var buildings=Neighborhood.ReadFabric31(root);
            var distant=Resources.LoadAsync<Texture2D>("DistantStreets");
            var people=Resources.LoadAsync<People20Library>("People20/library");
            while(!loader.IsCompleted)yield return null;
            if(loader.IsFaulted){
                Dispose72();Intro30Dispose();
                if(intro30Blocked){intro30Blocked=false;Actions.Intro30Gameplay(true);}
                status="Could not read town data";Debug.LogException(loader.Exception);yield break;
            }
            data=loader.Result;Shader.SetGlobalFloat("_Campus10",Campus10.On?1:0); // the loader runs off the main thread
            status="Opening Cherry Lane";
            double wait31=Time.realtimeSinceStartupAsDouble;
            while(!buildings.IsCompleted||!distant.isDone||!people.isDone)yield return null;
            if(testing)Debug.Log($"AMHERST assets31 wall={(Time.realtimeSinceStartupAsDouble-requests31)*1000:F0}ms afterMap={(Time.realtimeSinceStartupAsDouble-wait31)*1000:F0}ms");
            yield return null;
            town=gameObject.AddComponent<Neighborhood>();
            yield return Load13.Slices31("town",town.Initialize(data,buildings,(Texture2D)distant.asset));
            // No streaming, lamps or clearance queries until the complete directory is published.
            yield return town.Street20Finish();
            if(!coop16ServerOn&&!Valley.Headless){
                yield return town.LakeWarm36();
                yield return Rooms19Look.Warm36();
            }
            LightingPreset();
            yield return null;
            BuildGarage();
            yield return null;
            CreateTravelers((People20Library)people.asset);
            // Prepare one rig per frame before the player can switch.
            if(!coop16ServerOn&&U4Save.Get(AppearanceKey)!=null){
                var style=JsonUtility.FromJson<Appearance>(U4Save.Get(AppearanceKey));
                if(style!=null){
                    ChooseTraveler(Mathf.Clamp(style.person,0,travelers.Length-1));
                    LoadCar78(style);
                }
            }
            sound=gameObject.AddComponent<Soundscape>();
            Progress save=null;
            if(!coop16ServerOn&&U4Save.Get(SaveKey)!=null)save=JsonUtility.FromJson<Progress>(U4Save.Get(SaveKey));
            LoadFirst46(save);
            if(save==null){
                yield return PreparePlace31(Destination(0).position,"start");
                Jump(0);
            }else{
                visited=save.visited;photos=save.photos;
                mute=save.mute;clearDay=save.day;weather=Mathf.Clamp(save.weather,0,3);rain=weather==2?1:0;LightingPreset();
                yield return Switch30PlaceSave(save);
                ResumeStop46(save);
                Tell(Pad16Hints.Either("Welcome back    /    {Traveler} Switch / hold to choose    /    {SwapCar} Car    /    {Paint} Paint","Welcome back    /    {Wheel} + {Look}: Switch, Swap car, Paint"),6);
            }
            // Start only after the shaders referenced by the world, car
            // and weather are resident. Keep driving and saving disabled
            // until the Metal jobs have completed behind the opening card.
            // Resources/Warmup holds what real rides asked of the card, recorded with -traceAmherst.
            if(!Array.Exists(Environment.GetCommandLineArgs(),a=>a=="-traceAmherst")){
                double began=Time.realtimeSinceStartupAsDouble;
                foreach(var collection in Resources.LoadAll<UnityEngine.Rendering.GraphicsStateCollection>("Warmup")){
                    if(collection.graphicsDeviceType!=SystemInfo.graphicsDeviceType||collection.runtimePlatform!=Application.platform)continue;
                    status="Preparing the drive";
                    var handle=collection.WarmUp(default,testing);
                    while(!handle.IsCompleted)yield return null;
                    handle.Complete();
                    warmed.Add(collection);
                    Debug.Log($"AMHERST warmup {collection.name} {collection.completedWarmupCount}/{collection.totalGraphicsStateCount} states {collection.variantCount} variants, {Time.realtimeSinceStartupAsDouble-began:F2} s so far");
                }
                if(testing)Application.quitting+=()=>{foreach(var c in warmed)Debug.Log($"AMHERST warmup {c.name} missed {(c.cacheMissCollection!=null?c.cacheMissCollection.totalGraphicsStateCount:0)}");};
            }
            yield return StartHooks();
            MigrateGarage78(save!=null);
            if(!coop16ServerOn&&townAudio!=null){
                long start75=Load13.Begin();
                yield return townAudio.LoadCars75();
                while(Voice76.Loading76)yield return null;
                if(townAudio.Live){
                    wreck31Loops[0]=townAudio.Clip75("cars/implement");
                    wreck31Loops[1]=townAudio.Clip75("cars/hiss");
                    wreck31Loops[2]=townAudio.Clip75("cars/fire");
                }
                Load13.End(Load13.Cars75,start75);
            }
            if(!coop16ServerOn)yield return town.FabricWarm36(player);
            yield return Crash16Warm();
            yield return Props32FinishCast();        // the cast is dressed while the screen is still dark
            if(!coop16ServerOn)Switch30Load(save);
            ready=true;
            Coop16Boot();
            OpeningStart(save);

#if AMHERST_TESTS
            if(testing&&Valley.Has("-conteDrive")&&town.conteRoad!=null){
                // Local, isolated free-play session. Leave the regular opening and save alone.
                var path=town.conteRoad;
                var start=Valley.Has("-conteLot")?new Vector2(-4102.3f,5386.5f):path[19];
                var forward=Valley.Has("-conteLot")?new Vector2(-.24f,-.97f):(path[22]-path[19]).normalized;
                if(!Valley.Has("-conteLot")&&LaneNear(start,forward,out var lane,out _))start=lane;
                Place(start,Heading(forward));
                if(!Valley.Has("-conteLot")){
                    previewPin=pin=data.Pin(town.conteDrive[0],"Silvio O. Conte • Fort River Trail");
                    Navigate(PinId);
                }
                Debug.Log($"Fort River free play {player}, route nodes={route.Count} remaining={remaining:F0} m");
                testing=false;
            }
#endif
            if(!openingOn){
                if(use72)Begin72(false,coop16!=null&&Valley.Has("-coop16Join"));
                else{
                    while(Intro30Covers)yield return null;
                    Intro30Handover();Switch30Resume(true);
                }
            }
            if(testing)PlayTests(lightCheck);
        }
        readonly System.Collections.Generic.List<UnityEngine.Rendering.GraphicsStateCollection> warmed=new System.Collections.Generic.List<UnityEngine.Rendering.GraphicsStateCollection>();
        const string AppearanceKey="amherst.appearance.v1";
        [Serializable] class Appearance {
            public int person,selection78,owned78;
            public int[] paints78;
            public System.Collections.Generic.List<Title124> titles124;
        }
        void Save(){
            if(!ready||coop16ServerOn||openingOn||active72)return;
            var p=walking?parked:player;
            var save=new Progress{x=p.x,z=p.y,layer=BoltwoodCarBelow?CarInterior:(walking?parkFloor:floor)==null?-1:1,heading=walking?parkedHeading:heading,visited=visited,photos=photos,chapter=chapter,first46=(int)stage46,elapsed46=elapsed46,tourOff46=tourOff46,goal=target,mute=mute,day=coop16Client?coop28Day:clearDay,weather=coop16Client?coop28Weather:weather,opening=openingSeen};
            if(target==PinId&&pin!=null){save.pinPoint=pin.position;save.pinName=pin.name;}
            Switch30Save(save);
            U4Save.Set(SaveKey,JsonUtility.ToJson(save));
            U4Save.Set(AppearanceKey,JsonUtility.ToJson(new Appearance{
                person=traveler,selection78=SavedModel78+1,titles124=Dealer126Save()
            }));
            SaveHooks();
            U4Save.Flush();
        }
        void OnDestroy(){Props124.Dispose();DealerSiteDispose78();Dispose72();Intro30Dispose();Hud.Paint-=I4Paint;Hud.Paint-=Switch30Caption;EndTests();Actions.Stop();Coop16Dispose();Crash8Dispose();DisposeHooks();ReleaseLights();}
        void OnApplicationQuit(){Save();DriveSave();driveSaving.Wait(500);}
        void OnApplicationFocus(bool active){Intro30Focus(active);if(!active&&ready&&!testing&&!active72&&!openingOn){Save();if(page==0&&!cleanFrame)page=3;}}
        bool preparingPlace31;
        IEnumerator PreparePlace31(Vector2 at,string stage){
            preparingPlace31=true;
            double began=Time.realtimeSinceStartupAsDouble,peak=0;
            int frames=0;
            try{
                // Let the overlay present before any teardown. A replay can begin inside Update.
                do{
                    yield return null;
                    double start=Time.realtimeSinceStartupAsDouble;
                    bool done=town.PreparePlace31(at);
                    peak=Math.Max(peak,Time.realtimeSinceStartupAsDouble-start);
                    frames++;
                    if(done)break;
                }while(true);
            }finally{preparingPlace31=false;}
            if(testing)Debug.Log($"AMHERST place31 {stage} frames={frames} peak={peak*1000:F2}ms wall={(Time.realtimeSinceStartupAsDouble-began)*1000:F0}ms");
        }
        void Place(Vector2 position,float bearing,int layer=0){
            double began31=Time.realtimeSinceStartupAsDouble;
            if(Bike29Riding){Bike29Leave();Bike29Park(Bike29At,Bike29Bearing);}
            ResetTiming();
            lastActivity=Time.realtimeSinceStartupAsDouble;
            ParkPhysics();player=parked=position;heading=parkedHeading=bodyAngle=yaw=bearing;
            inspecting=walking=cruise=hood=onFootView=false;
            footDistance=3.12f;ResetSlide();
            pitch=speed=steering=gaze=0;
            pace=runWeight=0;
            BoltwoodPlace(player,layer);
            lastPose=player;parkFloor=floor=layer<0?null:layer>0?data.spans.At(player):data.spans.Enter(player,Direction(heading));
            town.Stream(player,true);street=town.Street(player,floor);
            ResetTraffic();Pose(1);ResetHooks();Crash8Repair();
            if(Coop16Runs)Window16Shut();
            if(testing&&(!ready||openingOn))Debug.Log($"AMHERST place31 final={(Time.realtimeSinceStartupAsDouble-began31)*1000:F2}ms");
        }
        void Jump(int id){
            var stop=Destination(id);page=0;Navigate(-1);
            // The old chapel pin faced sideways across the one-way loop.
            Place(stop.position,id==7?WorldData.Heading(CollegeRow[0].dir):stop.heading);
            if((street.type>=2||stop.approach||street.id==3438)&&Mathf.Abs(Vector2.Dot(Direction(street.heading),Direction(heading)))>.85f){
                player=parked=data.LanePoint(street.id,street.point,Direction(heading));
                Pose(1);
            }
            // Keep the road heading for driving, look toward the actual entrance.
            if(id>=2&&id<=4){
                var entry=id==2?new Vector2(122.64f,280.27f):id==3?new Vector2(351.2f,668.3f):new Vector2(231.5f,1101.8f);
                gaze=Angle(heading,WorldData.Heading(entry-player));pitch=-1.16f;Pose(1);
            }
            if(id==PinId&&FaceFront(stop.name))Pose(1);
            if(id==7)LookOnCampus(CollegeRow[0]);
            else if(id==PinId&&QuadStop(stop.name) is QuadPlace campus)LookOnCampus(campus);
            if(id==PinId&&stop.name==GroveStop){
                gaze=Angle(heading,Heading(new Vector2(144.02f,-404.99f)-player));pitch=-.36f;Pose(1);
            }
            if(id==PinId&&stop.name==EastCourtStop){
                gaze=Angle(heading,Heading(new Vector2(157.3f,-468f)-player));pitch=-.46f;Pose(1);
            }
            if(id==PinId&&stop.name==CourtStop){
                gaze=Angle(heading,Heading(new Vector2(123f,-483f)-player));pitch=-.73f;Pose(1);
            }
            if(id==PinId&&stop.name==HallName){
                FaceTownHall();Pose(1);
            }
            if(id==PinId&&stop.name==Waterfall){
                FaceWaterfall();Pose(1);
            }
            Discover(id);Tell(stop.name+"    /    "+stop.area);
        }
        void FaceTownHall(){
            gaze=Angle(heading,Heading(new Vector2(-315.2f,1608.77f)-player));pitch=-1.53f;
        }
        void FaceWaterfall(){
            gaze=Angle(heading,Heading(new Vector2(-351,-2853)-player));pitch=.8f;
        }
        void Recover(){
            if(summon124Active){Tell("Your car is on the way.");return;}
            if(BoltwoodRecover()||Recover21())return;
            var p=street.distance<32?street.point:data.Snap(player);
            float a=street.distance<32?street.heading:heading;
            if(Mathf.Abs(Angle(heading,a))>Mathf.PI*.5f)a+=Mathf.PI;
            Place(p,a);Navigate(target);Tell("Back on the road");
        }
        void Navigate(int id){
            cruise=false;guidePath=null;target=id;next=0;remaining=0;route.Clear();
            if(target<0)return;
            route=data.Route(player,Destination(target),floor);
            if(route.Count==0){target=-1;Tell("No connected route here");return;}
            remaining=Length(route,player);recheck=Time.time+.35f;
        }
        readonly Streets.Driver guide=new Streets.Driver();
        void GuidedRide(bool routeReady=false){
            if(walking){Tell("Get back in the car to start a guided ride");return;}
            if(cruise){cruise=false;Tell("You’re driving");return;}
            if(Missions13OnJob&&(target<0||target!=PinId)){Tell("Finish the job first, or set a pin on the map");return;}
            if(!routeReady)Navigate(target<0?SuggestedStop():target);
            if(route.Count==0)return;
            if(street.distance>25){Tell(Pad16Hints.Either("Press {Recover} to return to the road first","Use Recover on the {Wheel} wheel to reach the road first"));return;}
            guidePath=new GuidedPath(player,route);
            if(guidePath.points.Count==0){Arrive();return;}
            route=guidePath.points;remaining=guidePath.Remaining(0,player);
            ParkPhysics();guide.Reset();guideWait=default;guideStart=player;cruise=true;speed=Mathf.Max(0,speed);gaze=0;
            Tell("Guided ride    /    Steer or brake to take over");
        }
        void Advance(float dt){
            float travel=speed*dt;
            bool curved=route==guidePath?.points;
            var before=player;int index=next;float yawBefore=heading;
            if(guideWait.yieldTo!=0&&curved){
                var other=ById22(guideWait.yieldTo);
                if(other==null||other.meeting.first!=OwnUid16||other.deck!=floor||Vector2.Dot(player-other.lane,other.forward)<-4){
                    guideWait=default;return;
                }
                if(guideWait.back<=0||other.curving&&CurveClears18(other,shellMap,shellForward,shellLength,shellWidth))return;
                var behind=next==0?guideStart:route[next-1];
                if(next>0&&(behind-player).sqrMagnitude<.000001f){
                    next--;behind=next==0?guideStart:route[next-1];
                }
                float step=Mathf.Min(guideWait.back,dt*1.2f);
                player=Vector2.MoveTowards(player,behind,step);
                heading=guidePath.Yaw(next,Vector2.Distance(route[next],player));
            }else while(next<route.Count){
                var delta=route[next]-player;
                float d=delta.magnitude;
                if(curved)heading=guidePath.Yaw(next,Mathf.Max(0,d-travel));
                else if(d>.01f)heading=Heading(delta);
                if(d>travel){player+=delta*(travel/d);break;}
                travel-=d;player=route[next++];
            }
            if(!TrafficGuideClear(before,yawBefore)){
                player=before;next=index;heading=yawBefore;speed=0;braking=true;return;
            }
            if(guideWait.yieldTo!=0)guideWait.back-=Vector2.Distance(before,player);
            remaining=curved?guidePath.Remaining(next,player):Length(route,player,next);
            if(next==route.Count){cruise=false;speed=0;Arrive();}
        }
        bool P1Guided(float dt,float gas,float turn,bool stop){
            if(gas!=0||turn!=0||stop||Wreck31Current?.Power<1)cruise=false;
            if(cruise){
                float limit=street.type>=2?19:12;
                int mph=data.controls.Speed(street.id,player,WorldData.Direction(heading));
                if(mph>0)limit=Mathf.Min(limit,mph*.44704f);
                float cap=guide.Limit(data.controls,player,Direction(heading),speed,town.RoadTime,dt);
                limit=Mathf.Min(limit,cap);
                if(route==guidePath?.points&&next<route.Count){
                    limit=Mathf.Min(limit,guidePath.Speed(next,Vector2.Distance(player,route[next])));
                }else if(next+1<route.Count){
                    float bend=Mathf.Abs(Angle(Heading(route[next]-player),Heading(route[next+1]-route[next])));
                    if(bend>.38f)limit=Mathf.Min(limit,5f+Vector2.Distance(player,route[next])*.5f);
                }
                float targetSpeed=TrafficGuideLimit(Mathf.Min(limit,Mathf.Sqrt(remaining*9)+.5f));
                braking=speed>targetSpeed+.31f||cap<.3f;
                speed=Mathf.MoveTowards(speed,targetSpeed,(speed>targetSpeed?7:4.2f)*dt);
                Advance(dt);return true;
            }
            return false;
        }
        void ToggleCar(bool jump70=false){
            if(rooms19Room!=null)return;         // inside a room the car is out of reach (Rooms19Walk.cs)
            if(!BoltwoodBelow&&(TriumphDoor()||Lake27Door()))return;               // the motorcycle (TriumphRide.cs), the boat (Lake27Ride.cs)
            if(!BoltwoodBelow&&Door14())return;                  // a friend's car (Phone14Cabin.cs)
            if(Coop16Door())return;              // another player's car (Coop16Players.cs)
            if(walking&&(Move10Busy||bailRoll70))return;
            if(!walking){
                if(jump70&&BailDriver70()){BailOpen70();return;}
                if(Mathf.Abs(speed)>3){Tell("Brake to a stop to step out");return;}
                parkedHeading=heading;parked=player;parkFloor=floor;
                Vector2 side=Direction(heading+Mathf.PI*.5f)*1.94f;
                if(forceSide94>0)side=-side;
                if(BoltwoodDoorBlocked(player-side)||BridgeBarrier(player-side,.3f)||(floor!=null&&!floor.Contains(player-side)))side=-side;
                if(BoltwoodDoorBlocked(player-side)||BridgeBarrier(player-side,.3f)||(floor!=null&&!floor.Contains(player-side))){Tell("Find a little more room to park");return;}
                // First-person and scripted exits skip the boarding animation.
                if(!board18Asked)townAudio?.CarDoor23(car.position,DriverVehicle23(),0,1.2f);
                boltwoodParked=BoltwoodBelow;ParkPhysics();player-=side;
                Beside18(side);
                walking=true;cruise=hood=onFootView=false;speed=gaze=pitch=0;bodyAngle=heading;
                if(Tour46&&chapter==0&&Near(1,70))Tell("Walk down the sandy path and "+Pad16Hints.Either("press {Postcard} by the pond","use Postcard on the {Wheel} wheel by the pond"),6);
                else Tell(Move10On?Pad16Hints.Either("{Forward} {Left} {ReverseDrop} {Right} Walk  /  {Run} Run  /  {JumpBrake} Jump, climb  /  {EnterExit} Get in","{Move} Walk  /  {Sprint} Run  /  {Jump} Jump  /  {Board} Get in"):
                    Pad16Hints.Either("{Forward} {Left} {ReverseDrop} {Right} Walk    /    {Run} Run    /    {Traveler} Switch / hold to choose    /    {EnterExit} Get in","{Move} Walk    /    {Sprint} Run    /    {Wheel} + {Look}: Switch    /    {Board} Get in"),5);
            }else if(Summon124Moving){Tell("Wait for the driver to step out.");
            }else if(BoltwoodBelow==boltwoodParked&&(!BoltwoodBelow||InteriorLayer(boltwoodPose.Surface)==CarInterior)&&Vector2.Distance(player,parked)<=5){
                if(Wreck31Dead(Wreck31Active)){Tell("The engine is dead");return;}
                walking=onFootView=false;player=lastPose=parked;floor=parkFloor;heading=parkedHeading;speed=gaze=pitch=0;Navigate(target);
            }else Tell("Return to the car ("+DistanceText(Vector2.Distance(player,parked))+") or "+Pad16Hints.Either("press {Recover} to bring it here","use Recover on the {Wheel} wheel to bring it"));
        }
        // Block the actual length and width of the parked car. A circle
        // around the cabin lets the walker pass through both bumpers.
        bool InParkedCar(Vector2 p){
            if(Summon124Moving)return false;
            var v=p-parked;
            var forward=Direction(parkedHeading);
            float along=Vector2.Dot(v,forward)-OwnOffset78;
            float across=v.x*forward.y-v.y*forward.x;
            float x=Mathf.Max(0,Mathf.Abs(across)-OwnWidth78*.5f);
            float z=Mathf.Max(0,Mathf.Abs(along)-OwnLength78*.5f);
            return x*x+z*z<.28f*.28f;
        }
        bool GroveLedge(Vector2 next){
            // The sides of the three 3515 stoops rise up to .44 m above
            // the lawn. Use actual foot contacts, leaving the graded path
            // and the lower, traversable parts of each tread accessible.
            if(next.x<143.5f||next.x>148.2f||next.y< -417f||next.y> -393.5f)return false;
            float from=data.Height(player)+town.WalkLift(player);
            float to=data.Height(next)+town.WalkLift(next);
            // At the .066 s movement cap, sprint travel (.261 m) is
            // shorter than even the shortest .275 m tread.
            return Mathf.Abs(to-from)>.21f;
        }
        // Keep the 5 cm school-route sampler in lockstep with normal movement.
        static float FootSpeed(bool running)=>running?3.95f:1.63f;
        void Walk(float dt,float forward,float strafe){
            if(ThresholdWalk(dt,forward,strafe)){Move277ClearOrder();return;}
            if(rooms19Room!=null){Rooms19Walk(dt,forward,strafe);return;}
            if(Move10On){Move10Walk(dt,forward,strafe);return;}
            Vector2 dir=Direction(heading)*forward+Direction(heading+Mathf.PI/2)*strafe;
            bool running=I1Held(Cmd.Run)||I1Held(Cmd.RunAlt)||runInput;
            bool moving=false;
            if(dir.sqrMagnitude>.01f){
                dir.Normalize();bodyAngle+=Angle(bodyAngle,Heading(dir))*Mathf.Min(1,dt*17);
                float amount=dt*FootSpeed(running);
                var p=Solid8Step(player,player+dir*amount);   // slides along what is solid
                // Somebody in the way: step round them.
                if(p!=player&&WalkBarred(p))for(int i=0;i<6;i++){
                    float turn=(i%2==0?1:-1)*(.6f+.55f*(i/2)),c=Mathf.Cos(turn),s=Mathf.Sin(turn);
                    var round=Solid8Step(player,player+new Vector2(dir.x*c-dir.y*s,dir.x*s+dir.y*c)*amount);
                    if(round!=player&&!WalkBarred(round)&&!town.Blocked(round,.24f)){p=round;break;}
                }
                if(p!=player&&!BoltwoodFootBlocked(p,.24f)&&!BridgeBarrier(p,.24f)&&!town.Blocked(p,.24f)&&!InParkedCar(p)&&!GroveLedge(p)&&!WalkBarred(p)){
                    player=p;AdvanceStride(amount,running);moving=true;
                }
            }
            pace=Mathf.MoveTowards(pace,moving?1:0,dt*9);
            runWeight=Mathf.MoveTowards(runWeight,moving&&running?1:0,dt*6);
        }
        // Local surface of the front steps and gallery. The survey remains
        // unchanged so the road, map and driveway all retain their true grade.
        float FrontDeck(Vector2 p){
            Vector2 rel=p-new Vector2(662,-1016);
            if(rel.sqrMagnitude>19*19)return 0;
            const float a=-2.851f;
            float x=rel.x*Mathf.Cos(a)+rel.y*Mathf.Sin(a),z=rel.y*Mathf.Cos(a)-rel.x*Mathf.Sin(a);
            if(x>=-3.13f&&x<=9.30f&&z<=-4.25f&&z>=-8.26f){
                if(z< -7.62f&&Mathf.Abs(x-2.7f)>.91f)return 0;
                float rise=data.Height(new Vector2(662,-1016))+.34f-data.Height(p);
                return Mathf.Max(0,rise*Mathf.Clamp01((z+8.26f)/.64f));
            }
            if(x< -6.45f||x>9.45f||z<4.65f||z>8.526f)return 0;
            if(z>7.03f&&Mathf.Abs(x-2.7f)>1.41f)return 0;
            // Board and cap heights are local to the surveyed house anchor.
            // Center the transition over each nosing. On the last cap
            // the receiving surface is the sloped approach, not a fifth step.
            float datum=-12.367f-data.Height(p);
            if(z<=7.03f)return Mathf.Max(0,datum+.3395f);
            for(int i=0;i<4;i++){
                float nose=7.446f+i*.315f;
                if(z>nose+.0675f)continue;
                float level=datum+.324f-i*.16f;
                float below=i==3?town.WalkLift(p):level-.16f;
                return Mathf.Max(0,Mathf.Lerp(level,below,(z-nose+.0675f)/.135f));
            }
            return 0;
        }
        // 4591. Follow the same eased step surface as the walking rig.
        // The ordinary road and lawn camera blend back outside the stoops.
        void HawthornAim(Vector2 cam,float deck,float range,ref Vector3 eye,ref Vector3 aim){
            float rear=(player-new Vector2(732.84f,-1130.19f)).sqrMagnitude;
            float front=(player-new Vector2(722.86f,-1117.70f)).sqrMagnitude;
            float influence=Mathf.Max(Mathf.Clamp01((9f-rear)/5f),Mathf.Clamp01((4f-front)/3f));
            if(influence<=0)return;
            float weight=Mathf.SmoothStep(0,1,influence);
            float rise=Mathf.Max(0,deck-(front<4?.036f:0));
            // Preserve the player's composition if the lens itself must
            // clear an uphill tread when looking down the stairs.
            float guard=data.Height(cam)+town.WalkLift(cam)+.32f;
            float lift=Mathf.Max(rise,guard-eye.y);
            eye.y+=weight*lift;
            aim.y+=weight*(rise+(rise-lift)*2.34f/Mathf.Max(.2f,range));
        }
        float view19Speed;
        void Pose(float dt){
            Layer();
            LeafCutOff();
            if(!walking)steady=boomReady278=false;
            if(!walking){move10Live=false;Move10Upright();}
            if(!active72&&walking&&!Move10Active&&!aboard14&&!Bike29Riding&&rooms19Room==null&&!OnThreshold)PropPush();
            var p=walking?parked:player;
            var surfaceRoad=walking?parkFloor:floor;
            if(motoring)car.SetPositionAndRotation(chassis.transform.position,chassis.transform.rotation);
            else car.SetPositionAndRotation(BoltwoodPosition(p,surfaceRoad,-.012f),BoltwoodRotation(p,walking?parkedHeading:heading,surfaceRoad));
            Wheels(dt);
            if(rooms19Room!=null&&Rooms19Pose(dt)){RoomEye278(dt);FinishEye278(dt);return;}
            float porch=walking?FrontDeck(player):0;
            float deck=walking?Mathf.Max(Mathf.Max(porch,town.WalkLift(player)),Shelter28Lift(player)):0;
            if(walking&&floor!=null)deck=Mathf.Abs(floor.Across(player))>floor.carriageway*.5f?.19f:0;
            bool eyes=walking&&!inspecting&&!Move10Limp&&(onFootView||porch>.23f||Neighborhood.RidgeEyes(player,deck)||EastEyes(player)||EastRearEyes(player));
            CameraCut(eyes);
            walker.gameObject.SetActive(walking&&(!eyes||onFootView&&BodyVisible77||ShoulderVisible36)&&!aboard14);
            // Step onto a porch or down off it over a few frames, and carry the camera with the traveler.
            float floorRise=walking?town.FabricFloor(player,data.Height(player))-data.Height(player):0;
            floorLift=dt>=.5f?floorRise:Mathf.MoveTowards(floorLift,floorRise,dt*Mathf.Max(3,Mathf.Abs(floorRise-floorLift)*14));
            if(walking)deck+=floorLift-floorRise;
            if(Move10Active)Move10Lift(ref deck,porch);
            else if(walking&&BoltwoodAt(player,out var site))deck=site.Height-data.Height(player);
            if(OnThreshold)deck=floorLift=thresholdY-data.spans.Position(player,floor,0).y;
            if(walking){
                var feet278=data.spans.Position(player,floor,deck);
                SteadyCamera(dt,ref feet278);
            }
            walker.SetPositionAndRotation(data.spans.Position(player,floor,deck+.009f),Quaternion.Euler(0,bodyAngle*Mathf.Rad2Deg,0));
            Board18Start();
            PosePerson(dt);
            if(inspecting){InspectCamera();if(walking)FinishEye278(dt);return;}
            float follow=heading+gaze;
            yaw+=Angle(yaw,follow)*(1-Mathf.Exp(-dt*(walking?19:6.8f)));
            if(eyes){
                lens.transform.SetPositionAndRotation(FirstEye278(),
                    Quaternion.Euler(3-pitch*12,yaw*Mathf.Rad2Deg,0));
                lens.fieldOfView=62;
                ThresholdView(dt);
                Guns27Camera(dt,true);
                FinishEye278(dt);
                return;
            }
            // The distance of the view follows the speed gently: a crash must not throw the camera forward.
            view19Speed=walking||dt>=.5f?Mathf.Abs(speed):Mathf.Lerp(view19Speed,Mathf.Abs(speed),1-Mathf.Exp(-dt*2.5f));
            float v=view19Speed;
            float range=walking?3.12f*StrollRange33:hood?-1.25f:(6.32f+v*.049f)*ChaseRange33;
            var offset=Direction(yaw);
            float civicLook=!walking&&!hood&&Mathf.Abs(player.x+329)<5&&Mathf.Abs(player.y-1609)<7?
                Mathf.Clamp01(1-Mathf.Abs(Angle(yaw,1.57f))/.77f)*Mathf.Clamp01(1-Mathf.Abs(speed)/3):0;
            range+=11.9f*civicLook;
            var pivot=walking?anchorMap278:player;float tight=0;
            if(walking){
                bool onFoot=deck<=.16f&&!Move10Limp&&!Swim21Swimming&&!Lake27Mounted&&!BoltwoodBelow
                    &&!aboard14&&!Coop16Riding&&rooms19Room==null;
                bool sprint=m10Speed>(M10JogSpeed+M10SprintSpeed)*.5f;
                runPhase32=onFoot&&!guns27Aiming&&guns27AimW<=0
                    ?Mathf.MoveTowards(runPhase32,sprint?1:0,dt/(sprint?.5f:.8f)):0;
                run32=Mathf.SmoothStep(0,1,runPhase32);
                range+=.35f*run32;
                SlideCamera(dt,range,onFoot,ref pivot,ref offset,out tight);
                float maximum=town.CameraRange(pivot,-offset,range,!noSlide);
                maximum=GalleryRange(pivot,-offset,range,maximum);
                maximum=Neighborhood.RidgeRange(pivot,-offset,range,maximum);
                maximum=Neighborhood.EastRange(pivot,-offset,range,maximum);
                maximum=Store30.CameraRange(pivot,-offset,maximum);
                range=maximum;
            }
            Vector2 camAt=pivot-offset*range;
            if(!hood&&!walking)for(float i=.6f;i<range;i+=.48f){
                Vector2 q=player-offset*i;
                if(town.InBuilding(q)){camAt=player-offset*(i-.45f);break;}
            }
            float lift=walking?StrollLift33*PlayerSize:hood?1.32f:ChaseLift33(2.18f+v*.018f);
            var eye=walking?new Vector3(camAt.x,anchor278.y+lift+pitch,-camAt.y):data.spans.Position(player,floor,lift+pitch)+new Vector3(camAt.x-player.x,0,player.y-camAt.y);
            eye.y=Mathf.Max(eye.y,data.Height(camAt)+(hood?.64f:walking?1.53f*PlayerSize:ChaseFloor33));
            eye.y=data.shelter.CameraHeight(camAt,eye.y);
            var look=pivot+offset*(walking?Mathf.Lerp(2.34f,.55f,tight):hood?20:6+v*.13f);
            var ahead=floor;
            if(ahead==null){
                var b=data.spans.At(look);
                if(b!=null&&!b.Contains(player)&&Mathf.Abs(Vector2.Dot(offset,b.Axis))>.86f)ahead=b;
            }
            var aim=data.spans.Position(look,ahead,walking?Mathf.Lerp(StrollAim33,1.32f,tight)*PlayerSize:hood?.95f:ChaseAim33);
            if(walking)OverShoulder(dt,range,tight,ref eye);
            if(walking)eye=Shelter28Eye(dt,eye);
            if(walking)Store30.CameraOut(anchorMap278,ref eye);
            var roof=data.spans.At(camAt);
            if(roof!=null&&floor==null&&Mathf.Abs(roof.Along(camAt))<roof.end-6&&Mathf.Abs(Vector2.Dot(offset,roof.Axis))<.83f)
                eye.y=Mathf.Min(eye.y,roof.Height(roof.Along(camAt))-1.37f);
            if(!hood)aim.y+=Mathf.Max(0,-pitch-.9f)*1.64f;
            eye.y+=1.1f*civicLook;
            aim.y+=7.35f*civicLook;
            if(!walking&&!hood&&Mathf.Abs(gaze)>.1f&&Near(0,65)&&Mathf.Abs(speed)<1){
                var homeAngle=Heading(new Vector2(662,-1016)-player);
                aim.y+=.64f*Mathf.Clamp01(1-Mathf.Abs(Angle(yaw,homeAngle))/.62f);
            }
            if(!walking&&!hood&&Mathf.Abs(speed)<1&&Mathf.Abs(player.x+390)<9&&Mathf.Abs(player.y+2847)<17)
                aim.y+=1.96f*Mathf.Clamp01(1-Mathf.Abs(Angle(yaw,1.49f))/.87f);
            if(walking)GalleryAim(anchor278,range,ref eye,ref aim);
            if(walking){
                HawthornAim(camAt,deck,range,ref eye,ref aim);
                Neighborhood.RidgeAim(anchor278,range,ref eye,ref aim);
                Neighborhood.EastAim(anchor278,range,ref eye,ref aim);
                EastRearAim(anchorMap278,anchor278.y,range,pitch,ref eye,ref aim);
                Neighborhood.RidgeRearAim(anchorMap278,camAt,anchor278.y,range,pitch,ref eye,ref aim);
            }
            BoltwoodCamera(ref eye,ref aim);
            if(walking){
                // Follow the wall slide without changing the player's look input or pitch.
                float down=(StrollLift33-StrollAim33)*PlayerSize+pitch-Mathf.Max(0,-pitch-.9f)*1.64f;
                float tilt278=Mathf.Atan2(down,3.12f*StrollRange33+2.34f)*Mathf.Rad2Deg;
                float viewYaw511=slid&&!guns27Aiming&&guns27AimW<=0?Mathf.Atan2(aim.x-eye.x,aim.z-eye.z):yaw;
                lens.transform.SetPositionAndRotation(eye,Quaternion.Euler(tilt278,viewYaw511*Mathf.Rad2Deg,0));
            }else lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
            lens.fieldOfView=walking?53+4*run32-(event81!=null?5*Mathf.Clamp01(elapsed81*4):0):hood?63:48.5f+v*.25f;
            if(walking){ThresholdView(dt);Guns27Camera(dt,false);FinishEye278(dt);FinishWalkCamera(dt);}
            else if(hood)Cabin21(dt);
        }
        double lastUpdate,updateStart;
        void Update(){
            // On a variable-refresh Mac display, Unity can report 8.33 ms
            // for minutes even when actual frames are 17–25 ms apart.
            // Sample while paused too, so a menu never accumulates travel.
            if(Intro30Playing||active72)Intro30Tick();
            if(black72==1&&!Intro30Covers)waitRing72?.MarkDirtyRepaint();
            lastUpdate=updateStart;
            updateStart=Time.realtimeSinceStartupAsDouble;
            if(town!=null)town.Patches21Stop();
            bool fixedCapture=Time.captureDeltaTime>0||(testing&&auditTarget!=null);
            float elapsed=lastUpdate>0&&!fixedCapture
                ?Mathf.Max(0,(float)(updateStart-lastUpdate)):Time.unscaledDeltaTime;
            if(!ready||preparingPlace31)return;
            DealerSiteTick78();
            Props124Tick();
            if(coop16ServerOn){Coop16ServerUpdate(elapsed);return;}
            if(paceDisplay)PaceDisplay(updateStart);
            if(!TimingActive)trackingInterval=false;
            else FrameInterval(updateStart,elapsed);
            Ride18Frame(elapsed);
            // Keep the existing stall cap and the original film/QA clock.
            float dt=Mathf.Min(.066f,fixedCapture?Time.deltaTime:Pace19Even(elapsed)*Time.timeScale);ride19Dt=dt;
            if(live80&&dt>0)Tick80(dt);
            if(dt>0)WarmCuts80();
#if AMHERST_TESTS
            Load13.Hitch131Step(Load13.Hitch131Control,Load13.Begin312);
#endif
            BeginHooks(dt,elapsed);
            Coop16Pre(dt);
            DealerTick78(dt);
#if AMHERST_TESTS
            Load13.Hitch131Step(Load13.Begin312,Load13.Input312);
#endif
            Switch30ResumeTick(dt);
            Switch30Input();
#if AMHERST_TESTS
            Load13.Hitch131Step(Load13.Input312,Load13.Advance312);
#endif
            Switch30Advance(elapsed);
#if AMHERST_TESTS
            Load13.Hitch131Step(Load13.Advance312,Load13.Menus312);
#endif
            if(notices36.Count>0&&!HoldNotices36&&page==0&&Time.unscaledTime>=toastUntil){
                var note=notices36.Dequeue();
                Tell(note.message,note.seconds,note.literal);
            }
            bool coop16Typed=typing&&Coop16Runs;
            if(page!=1)CloseSearch();
            if(typing){
                if(I1Tap(Cmd.Pause))CloseSearch();
                else if(I1Tap(Cmd.Select)&&results.Count>0)FindStreet(results[0]);
                // Search freezes the car, but pending tile loads must still
                // be attached if the map opened immediately after a jump.
                if(town.Queued>0)town.Stream(player);
                if(!Coop16Runs){LateHooks(0);town.Draw(lens);return;}
            }
            if(!window16&&!coop16Typed&&closedFrame78!=Time.frameCount&&!DealerUp78&&I1Tap(Cmd.Pause)){
                if(inspecting)inspecting=false;
                else if(page==0)page=3;
                else if(Pad16.On&&Pad16.Host.PadTap(Cmd.Pause)){page=0;Lower14();}
                else I4Back();
            }
            if(I1Tap(Cmd.Map)){if(page==1)page=0;else OpenMap();}
            if(I1Tap(Cmd.Journal))page=page==2?0:2;
            if(I1Tap(Cmd.Stats))showStats=!showStats;
            if(page!=0||cleanFrame)inspecting=false;
            coop16Menu=Coop16Runs&&(page!=0||typing||window16);     // in a session menus and windows do not stop the world
            bool play=(page==0||Coop16Runs)&&!World16Frozen;
            if(play&&!Switch30Mask&&!Cine132Active){
                InspectControls();
                GarageControls();BoltwoodLift();
                Local94(dt);Board18Tick(dt);BailTick70(dt);
                Bike29Update(dt);
                if(exit94<=0&&!Bike29Claim&&I1Tap(Cmd.EnterExit)&&!Board18Busy&&!DealerLock78()){Board18Ask();ToggleCar(true);}
                if(walking&&I1Tap(Cmd.Crossing))CallWalk();
                if(I1Tap(Cmd.Home)&&!walking&&Near(0,65)){
                    ParkPhysics();speed=0;cruise=hood=false;
                    gaze=Mathf.Abs(gaze)>.1f?0:Angle(heading,Heading(new Vector2(662,-1016)-player));
                    pitch=gaze==0?0:.59f;
                }
                if(I1Tap(Cmd.Camera)){NextView33();gaze=pitch=0;}
                if(I1Tap(Cmd.Guided)&&!Move10Limp&&!BoltwoodBelow)GuidedRide();
                if(I1Tap(Cmd.Recover)&&!(Guns27Out&&Actions.Tap(Cmd.Reload)))Recover();   // R reloads a drawn pistol
                if(I1Tap(Cmd.Postcard))StartCoroutine(Postcard());
                if(I1Tap(Cmd.TimeOfDay)){clearDay=!clearDay;LightingPreset();}
                if(I1Tap(Cmd.Weather))ChangeWeather((weather+1)%conditions.Length);
                if(I1Tap(Cmd.Mute)){mute=!mute;Tell(mute?"Sound off":"Sound on");}
                var mouse=wheelOpen70||testing||coop16Menu||Over14()?null:Mouse.current;
                // Let the first stick movement cancel recentering in this frame.
                TiltView70();
                bool chaseLook=ChaseLook32&&speed>=-1;
                if(chaseLook)Pad16.Look(this,dt);
                else look32=0;
                if(inspecting)OrbitInput(mouse,dt);
                else if(!InTalk36&&mouse!=null&&(!Answers278||Row278(AnswerPointer278(),Count278)<0)&&(Actions.Held(Cmd.Primary)||Actions.Held(Cmd.Secondary))){
                    Vector2 d=Actions.Vector(Cmd.Motion);
                    if(chaseLook&&d.sqrMagnitude>0)look32=1.2f;
                    if(walking)heading+=d.x*.005f*Arms29LookScale;
                    else gaze+=d.x*.005f;
                    Tilt70(d.y*.009f*Arms29LookScale);
                }else if(!walking&&Mathf.Abs(speed)>1){
                    look32=Mathf.Max(0,look32-dt);
                    if(look32==0){
                        gaze+=Angle(gaze,0)*Mathf.Min(1,dt*(chaseLook?1.6f:3.2f));
                        pitch=Mathf.Lerp(pitch,0,dt*(chaseLook?1.5f:3));
                    }
                }
                if(!chaseLook)Pad16.Look(this,dt);
                bool forward=I1Held(Cmd.Forward)||I1Held(Cmd.Up),back=I1Held(Cmd.ReverseDrop)||I1Held(Cmd.Down);
                bool right=I1Held(Cmd.Right)||I1Held(Cmd.Next),left=I1Held(Cmd.Left)||I1Held(Cmd.Previous);
                float gas=Pad16.Gas((forward?1:0)-(back?1:0));
                float turn=Pad16.Turn((right?1:0)-(left?1:0));
                // A key can be pressed and released inside one input update.
                // Send the pulse through the same masks and hooks as held input.
                bool gasPulse=false,turnPulse=false;
                if(!walking&&!crash8Scripted&&!(testing&&testThrottle)){
                    if(!forward&&!back&&gas==0){
                        gas=(I1Tap(Cmd.Forward)||I1Tap(Cmd.Up)?1:0)-(I1Tap(Cmd.ReverseDrop)||I1Tap(Cmd.Down)?1:0);
                        gasPulse=gas!=0;
                    }
                    if(!right&&!left&&turn==0){
                        turn=(I1Tap(Cmd.Right)||I1Tap(Cmd.Next)?1:0)-(I1Tap(Cmd.Left)||I1Tap(Cmd.Previous)?1:0);
                        turnPulse=turn!=0;
                    }
                }
                if(testing&&testThrottle)FollowTestLine(ref gas,ref turn);
                InputHooks(dt,ref gas,ref turn);
            if(On(Valley.Sys.Missions))Missions13MirrorInput(ref turn);
                Board18Hold(ref gas,ref turn);
                Pedals21(ref gas,ref turn);      // the rally: countdown, damage (Rally21Event.cs)
                Manual20Input(ref gas);Burnout20Input();
                if(coop16Menu)gas=turn=0;
                if(Bike29Riding)Bike29Input(gas,turn,dt);
                else if(walking){
                    if(event81==null&&!inspecting&&!wheelOpen70)heading+=dt*2*((I1Held(Cmd.Interact)&&!Swim21Swimming?1:0)-(I1Held(Cmd.LookBack)?1:0));
                    if(!aboard14&&!Coop16Riding){
                        bool limp278=m10Doll!=null;
                        float bearing278=heading,tilt278=pitch;
                        Walk(dt,gas,turn);
                        // Getting up can turn the body all the way around.
                        if(limp278&&m10Doll==null){heading=yaw=bearing278;pitch=tilt278;}
                    }
                }else if(!crash8Scripted&&GameOwnsInput){
                    bool stop=I1Held(Cmd.JumpBrake)||handbrakeInput;
                    bool handTap=!stop&&I1Tap(Cmd.JumpBrake);
                    if(!P1Guided(dt,gas,turn,stop||handTap))P1Drive(gas,turn,stop,gasPulse,turnPulse,handTap);
                }
            }
            if(event81!=null&&(!play||!GameOwnsInput))StopEvent81();
            if(!GameOwnsInput)P1MenuInput(play);
            else p1MenuBrake=0;
            if(play){
#if AMHERST_TESTS
            Load13.Hitch131Step(Load13.Menus312,Load13.Track312);
#endif
                Track();UpdateTraffic();long k13=Load13.Begin();TickHooks(dt);Swim21Tick(dt);Load13.End(Load13.Tick,k13);P1Draw(dt);Street13OtherSubmit(dt);SubmitOwn78(dt);Move10After(dt);Board18Camera();Bike29Draw();
                if(Time.time>nextSave&&!Switch30Flying){Save();nextSave=Time.time+12;}
            }
            Switch30Neighbors(dt);
            if(cine132Row>=0)Cine132Tick(dt);
            if(returningTalk32&&play)ReturnTalk32(dt);
            Switch30Camera();
            DealerCamera78();
            if(active72){long gate72=Load13.Begin();Frame72();Load13.End(Load13.Arrival72,gate72);}
            coop16Menu=false;
            Window16Watch();
            bool live=page==0||Coop16Runs;
            long l13=Load13.Begin();LateHooks(live&&!World16Frozen?dt:0);Load13.End(Load13.Late,l13);
            Sample278(dt);
            Coop16Frame(dt);                             // the other players (Coop16.cs)
            Switch30ParkedCars();
            double startStream=Time.realtimeSinceStartupAsDouble;
            long m13=Load13.Begin();town.Stream(Intro32Stream);Load13.End(Load13.Stream,m13);street=town.Street(player,floor);town.TickRoads(live?dt:0);
            double startDraw=Time.realtimeSinceStartupAsDouble;
            FinishWork(startStream,startDraw);
            long d13=Load13.Begin();town.Draw(lens);Load13.End(Load13.Draw,d13);DriveRecord(elapsed);
            Climate(live?dt:0);
        }
    }
}
