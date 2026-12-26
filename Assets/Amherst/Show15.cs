using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using A13=Amherst.Activities;

namespace Amherst
{
    // Photo shoot: Amherst -amherstTest -detail -show15
    // AMHERST_OUTPUT receives one 1920x1080 PNG per scene, HUD included.
    [DefaultExecutionOrder(200)]
    public sealed class Show15:MonoBehaviour
    {
        const float Show15Limit=25f;
        static Show15 show15Live;
        static readonly string[] Show15Names={
            "candido_street","candido_walk","wanted","stolen_car","radio_wheel","race",
            "mission","mission_play","shop_menu","garage_menu","stats_page","big_map",
            "night_drive","phone","market_list","market_chart"
        };
        static readonly Vector2 Show15Downtown=new Vector2(-380f,1560f);
        bool show15RadioWheel,show15StatsHold;
        string show15Folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Show15Boot(){
            if(!Valley.Has("-show15")||!Valley.Has("-amherstTest")||!Valley.Has("-detail"))return;
            if(show15Live!=null)return;
            var go=new GameObject("Show15");
            DontDestroyOnLoad(go);
            show15Live=go.AddComponent<Show15>();
        }

        void Start(){StartCoroutine(Show15Run());}

        void LateUpdate(){
            if(show15RadioWheel)Show15SetRadioWheel(true);
            if(show15StatsHold){
                var side=Side15Host.Show15Live;
                if(side!=null)side.Show15Stats(true);
            }
        }

        IEnumerator Show15Run(){
            Homecoming game=null;
            float wait=Time.realtimeSinceStartup;
            while((game=Homecoming.Game)==null||!game.Show15Ready){
                if(Time.realtimeSinceStartup-wait>60f){Application.Quit();yield break;}
                yield return null;
            }
            game.StopAllCoroutines();
            game.Show15Mute=true;
            game.Show15Page=0;
            game.Show15Clean=false;
            Screen.SetResolution(1920,1080,false);
            show15Folder=Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(string.IsNullOrEmpty(show15Folder))show15Folder=Path.Combine(Application.temporaryCachePath,"AmherstShow15");
            Directory.CreateDirectory(show15Folder);
            yield return Show15Settle(game,16);
            for(int i=0;i<Show15Names.Length;i++){
                string name=Show15Names[i];
                yield return Show15One(game,name,i);
            }
            Show15Rest(game);
            Application.Quit();
        }

        IEnumerator Show15One(Homecoming game,string name,int index){
            float until=Time.realtimeSinceStartup+Show15Limit;
            IEnumerator scene=Show15Scene(game,index);
            bool failed=false;
            while(true){
                object current=null;
                bool more=false;
                try{
                    more=scene.MoveNext();
                    if(more)current=scene.Current;
                }catch(Exception e){
                    failed=true;
                    Debug.Log("SHOW "+name+" failed: "+e.GetType().Name+": "+e.Message);
                    Debug.LogException(e);
                }
                if(failed)break;
                if(!more)break;
                if(Time.realtimeSinceStartup>until){
                    Debug.Log("SHOW "+name+" failed: 25 s limit");
                    break;
                }
                if(current is IEnumerator child){
                    // Nested waits stay inside the same 25 s budget.
                    var nest=child;
                    while(true){
                        bool nested=false;object inner=null;
                        try{nested=nest.MoveNext();if(nested)inner=nest.Current;}
                        catch(Exception e){
                            failed=true;
                            Debug.Log("SHOW "+name+" failed: "+e.GetType().Name+": "+e.Message);
                            Debug.LogException(e);
                        }
                        if(failed||!nested)break;
                        if(Time.realtimeSinceStartup>until){
                            failed=true;
                            Debug.Log("SHOW "+name+" failed: 25 s limit");
                            break;
                        }
                        yield return inner;
                    }
                    if(failed)break;
                    continue;
                }
                yield return current;
            }
            Show15Rest(game);
        }

        IEnumerator Show15Scene(Homecoming game,int index){
            switch(index){
                case 0:return Show15CandidoStreet(game);
                case 1:return Show15CandidoWalk(game);
                case 2:return Show15Wanted(game);
                case 3:return Show15StolenCar(game);
                case 4:return Show15RadioWheel(game);
                case 5:return Show15Race(game);
                case 6:return Show15Mission(game);
                case 7:return Show15MissionPlay(game);
                case 8:return Show15ShopMenu(game);
                case 9:return Show15GarageMenu(game);
                case 10:return Show15StatsPage(game);
                case 11:return Show15BigMap(game);
                case 12:return Show15NightDrive(game);
                case 13:return Show15Phone(game);
                case 14:return Show15MarketList(game);
                default:return Show15MarketChart(game);
            }
        }

        IEnumerator Show15CandidoStreet(Homecoming game){
            Show15Sky(16f,0);
            Vector2 stand=Show15WalkSpot(game,Show15Downtown);
            float face=Show15Face(game,stand);
            game.Show15Put(stand,face);
            yield return Show15Settle(game,10);
            game.Show15OnFoot();
            game.Show15Traveler(3);
            yield return Show15Settle(game,8);
            Show15FrontCamera(game);
            yield return Show15Settle(game,20);
            yield return Show15Save(game,"candido_street");
        }

        IEnumerator Show15CandidoWalk(Homecoming game){
            Show15Sky(16f,0);
            Vector2 door=Shops15Places.All[0].door;
            Vector2 stand=Show15WalkSpot(game,door+new Vector2(0,8f));
            float face=Show15Face(game,stand);
            game.Show15Put(stand,face);
            yield return Show15Settle(game,10);
            game.Show15OnFoot();
            game.Show15Traveler(3);
            game.ReleaseCamera();
            game.Show15Hold(Key.W,true);
            float walked=0;var last=game.Show15Player;
            while(walked<7f){
                yield return null;
                walked+=Vector2.Distance(game.Show15Player,last);
                last=game.Show15Player;
            }
            game.Show15Hold(Key.W,false);
            yield return Show15Settle(game,8);
            yield return Show15Save(game,"candido_walk");
        }

        IEnumerator Show15Wanted(Homecoming game){
            Show15Sky(16f,0);
            Vector2 stand=Show15WalkSpot(game,Show15Downtown);
            game.Show15Put(stand,Show15Face(game,stand));
            yield return Show15Settle(game,10);
            game.Show15OnFoot();
            game.Show15Traveler(3);
            game.ReleaseCamera();
            game.Show15WantedClose();
            float t=0;
            while(t<6f&&!game.Show15PoliceClose()){t+=Time.unscaledDeltaTime;yield return null;}
            yield return Show15Settle(game,12);
            yield return Show15Save(game,"wanted");
        }

        IEnumerator Show15StolenCar(Homecoming game){
            Show15Sky(15.5f,0);
            Vector2 lane=Show15Downtown;float along=0;
            game.Show15Lane(Show15Downtown,WorldData.Direction(0),out lane,out along);
            var dir=WorldData.Direction(along);
            var across=new Vector2(-dir.y,dir.x);
            game.Show15Put(lane,along);
            yield return Show15Settle(game,10);
            game.Show15OnFoot();
            game.Show15ParkSedan(lane+dir*3.2f,dir);
            game.Show15PutWalk(lane+dir*3.2f+across*(Valley.CarWidth[0]*.5f+.85f),along);
            yield return Show15Settle(game,6);
            if(!game.Show15TakeCar())throw new Exception("no sedan to take");
            game.ReleaseCamera();
            game.Show15Hold(Key.W,true);
            float t=0;
            while(t<2.4f){t+=Time.unscaledDeltaTime;yield return null;}
            yield return Show15Settle(game,8);
            yield return Show15Save(game,"stolen_car");
            game.Show15Hold(Key.W,false);
        }

        IEnumerator Show15RadioWheel(Homecoming game){
            Show15Sky(16f,0);
            Vector2 lane=Show15Downtown;float along=0;
            game.Show15Lane(Show15Downtown,WorldData.Direction(0),out lane,out along);
            game.Show15Put(lane,along);
            yield return Show15Settle(game,12);
            game.ReleaseCamera();
            show15RadioWheel=true;
            Show15SetRadioWheel(true);
            yield return Show15Settle(game,10);
            yield return Show15Save(game,"radio_wheel");
            show15RadioWheel=false;
            Show15SetRadioWheel(false);
        }

        IEnumerator Show15Race(Homecoming game){
            Show15Sky(16f,0);
            var side=Side15Host.Show15Live;
            float wait=0;
            while((side==null||!side.Show15RaceBuilt)&&wait<8f){
                wait+=Time.unscaledDeltaTime;yield return null;side=Side15Host.Show15Live;
            }
            if(side==null||!side.Show15RaceBuilt)throw new Exception("races not built");
            Vector2 start=side.Show15RaceStart(1);
            float head=side.Show15RaceHead(1);
            game.Show15Put(start,head);
            yield return Show15Settle(game,12);
            side.Show15Race(game,1);
            game.ReleaseCamera();
            yield return Show15Settle(game,10);
            yield return Show15Save(game,"race");
        }

        IEnumerator Show15Mission(Homecoming game){
            Show15Sky(16f,0);
            int id=game.Show15FirstMission();
            if(id<0)throw new Exception("no mission giver");
            Vector2 at=game.Show15MissionStart(id);
            Vector2 stand=Show15WalkSpot(game,at);
            if((stand-at).sqrMagnitude>16f)stand=at+WorldData.Direction(0)*2.2f;
            game.Show15Put(stand,WorldData.Heading(at-stand));
            yield return Show15Settle(game,10);
            game.Show15OnFoot();
            game.Show15Traveler(3);
            game.ReleaseCamera();
            float t=0;
            while(t<4f&&!game.Show15MissionPrompt()){t+=Time.unscaledDeltaTime;yield return null;}
            yield return Show15Settle(game,16);
            yield return Show15Save(game,"mission");
        }

        IEnumerator Show15MissionPlay(Homecoming game){
            Show15Sky(16f,0);
            int id=game.Show15FirstMission();
            if(id<0)id=0;
            Vector2 at=game.Show15MissionStart(id);
            game.Show15Put(at,0);
            yield return Show15Settle(game,8);
            game.Show15OnFoot();
            if(!game.Show15BeginMission(id))throw new Exception("activity did not start");
            game.ReleaseCamera();
            yield return Show15Settle(game,18);
            yield return Show15Save(game,"mission_play");
        }

        IEnumerator Show15ShopMenu(Homecoming game){
            Show15Sky(15.5f,0);
            int food=0;
            Vector2 door=Shops15Places.All[food].door;
            game.Show15Put(door,0);
            yield return Show15Settle(game,10);
            game.Show15OnFoot();
            game.Show15PutWalk(door,0);
            yield return Show15Settle(game,6);
            var shops=Shops15Host.Show15Live;
            if(shops==null)throw new Exception("shops missing");
            shops.Show15Open(food);
            yield return Show15Settle(game,10);
            yield return Show15Save(game,"shop_menu");
        }

        IEnumerator Show15GarageMenu(Homecoming game){
            Show15Sky(16f,0);
            int garage=-1;
            for(int i=0;i<Shops15Places.All.Length;i++)
                if(Shops15Places.All[i].kind==Shops15Places.Garage){garage=i;break;}
            if(garage<0)throw new Exception("no garage");
            Vector2 door=Shops15Places.All[garage].door;
            game.Show15Put(door,0);
            yield return Show15Settle(game,10);
            game.Show15OnFoot();
            game.Show15PutWalk(door,0);
            yield return Show15Settle(game,6);
            var shops=Shops15Host.Show15Live;
            if(shops==null)throw new Exception("shops missing");
            shops.Show15Open(garage);
            yield return Show15Settle(game,10);
            yield return Show15Save(game,"garage_menu");
        }

        IEnumerator Show15StatsPage(Homecoming game){
            Show15Sky(16f,0);
            Vector2 stand=Show15WalkSpot(game,Show15Downtown);
            game.Show15Put(stand,Show15Face(game,stand));
            yield return Show15Settle(game,10);
            game.Show15OnFoot();
            game.ReleaseCamera();
            show15StatsHold=true;
            var side=Side15Host.Show15Live;
            if(side==null)throw new Exception("side jobs missing");
            side.Show15Stats(true);
            yield return Show15Settle(game,8);
            yield return Show15Save(game,"stats_page");
            show15StatsHold=false;
        }

        IEnumerator Show15BigMap(Homecoming game){
            Show15Sky(16f,0);
            Vector2 stand=Show15WalkSpot(game,Show15Downtown);
            game.Show15Put(stand,Show15Face(game,stand));
            yield return Show15Settle(game,10);
            game.Show15Waypoint(stand+new Vector2(80f,-40f));
            game.Show15OpenMap();
            yield return Show15Settle(game,12);
            yield return Show15Save(game,"big_map");
            game.Show15Page=0;
        }

        IEnumerator Show15NightDrive(Homecoming game){
            Show15Sky(21.5f,2);
            Vector2 lane=Show15Downtown;float along=0;
            game.Show15Lane(Show15Downtown,WorldData.Direction(0),out lane,out along);
            game.Show15Put(lane,along);
            yield return Show15Settle(game,12);
            game.ReleaseCamera();
            game.Show15Hold(Key.W,true);
            float t=0;
            while(t<3.2f||Valley.Wet<.45f&&t<8f){t+=Time.unscaledDeltaTime;yield return null;}
            yield return Show15Settle(game,16);
            yield return Show15Save(game,"night_drive");
            game.Show15Hold(Key.W,false);
        }

        IEnumerator Show15Phone(Homecoming game){
            Show15Sky(16f,0);
            Vector2 stand=Show15WalkSpot(game,Show15Downtown);
            game.Show15Put(stand,Show15Face(game,stand));
            yield return Show15Settle(game,10);
            game.Show15OnFoot();
            game.Show15Traveler(3);
            game.ReleaseCamera();
            game.Show15RaisePhone();
            float t=0;
            while(t<1.2f){t+=Time.unscaledDeltaTime;yield return null;}
            yield return Show15Settle(game,10);
            yield return Show15Save(game,"phone");
        }

        IEnumerator Show15MarketList(Homecoming game){
            Show15Sky(16f,0);
            Vector2 stand=Show15WalkSpot(game,Show15Downtown);
            game.Show15Put(stand,Show15Face(game,stand));
            yield return Show15Settle(game,10);
            game.Show15OnFoot();
            game.Show15Traveler(3);
            game.ReleaseCamera();
            game.Show15RaisePhone();
            game.Show15MarketList();
            float t=0;
            while(t<1.2f){t+=Time.unscaledDeltaTime;yield return null;}
            yield return Show15Settle(game,10);
            yield return Show15Save(game,"market_list");
        }

        IEnumerator Show15MarketChart(Homecoming game){
            Show15Sky(16f,0);
            Vector2 stand=Show15WalkSpot(game,Show15Downtown);
            game.Show15Put(stand,Show15Face(game,stand));
            yield return Show15Settle(game,10);
            game.Show15OnFoot();
            game.Show15Traveler(3);
            game.ReleaseCamera();
            game.Show15RaisePhone();
            game.Show15MarketChart();
            float t=0;
            while(t<1.2f){t+=Time.unscaledDeltaTime;yield return null;}
            yield return Show15Settle(game,10);
            yield return Show15Save(game,"market_chart");
        }

        static void Show15Sky(float hour,int weather){
            Valley.RequestHour(hour,true);
            Valley.RequestWeather(weather,true);
        }

        static Vector2 Show15WalkSpot(Homecoming game,Vector2 near){
            if(game.SidewalkNear(near,out var walk))return walk;
            if(game.Show15Lane(near,WorldData.Direction(0),out var lane,out _))return lane;
            return near;
        }

        static float Show15Face(Homecoming game,Vector2 stand){
            if(game.RoadNear(stand,out var road))return road.heading;
            return 0;
        }

        static void Show15FrontCamera(Homecoming game){
            var map=game.Show15Player;
            float heading=game.Show15Heading;
            var fwd=WorldData.Direction(heading);
            var right=new Vector2(fwd.y,-fwd.x);
            Vector3 feet=game.Show15World(map,.05f);
            Vector3 eye=game.Show15World(map+fwd*3.6f+right*1.55f,1.52f);
            Vector3 aim=feet+Vector3.up*.92f;
            game.HoldCamera(eye,aim,42f);
        }

        IEnumerator Show15Settle(Homecoming game,int min){
            for(int i=0;i<min||game.Show15Queued>0;i++)yield return null;
            float hold=0;
            while(hold<1.6f){hold+=Time.unscaledDeltaTime;yield return null;}
        }

        IEnumerator Show15Save(Homecoming game,string name){
            yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            try{
                if(image.width!=1920||image.height!=1080)
                    Debug.LogWarning("SHOW "+name+" is "+image.width+"x"+image.height+", expected 1920x1080");
                File.WriteAllBytes(Path.Combine(show15Folder,name+".png"),image.EncodeToPNG());
            }finally{Destroy(image);}
            Debug.Log("SHOW "+name+" saved");
        }

        void Show15Rest(Homecoming game){
            show15RadioWheel=false;show15StatsHold=false;
            Show15SetRadioWheel(false);
            game.Show15Hold(Key.W,false);
            game.ReleaseCamera();
            game.Show15Page=0;
            game.Show15Clean=false;
            game.Show15LowerPhone();
            game.StreetSetStars(0);
            game.Show15QuitMission();
            var shops=Shops15Host.Show15Live;
            if(shops!=null)shops.Shops15Close();
            var side=Side15Host.Show15Live;
            if(side!=null){side.Show15Stats(false);side.Show15RaceClear();}
        }

        static void Show15SetRadioWheel(bool on){
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
            var live=typeof(Radio15).GetField("radio15Live",flags)?.GetValue(null);
            if(live==null)return;
            typeof(Radio15).GetField("radio15Wheel",flags)?.SetValue(live,on);
            if(on)typeof(Radio15).GetField("radio15Pick",flags)?.SetValue(live,1);
        }
    }

    public sealed partial class Homecoming
    {
        internal bool Show15Ready=>ready;
        internal bool Show15Mute{get=>mute;set=>mute=value;}
        internal int Show15Page{get=>page;set=>page=value;}
        internal bool Show15Clean{get=>cleanFrame;set=>cleanFrame=value;}
        internal Vector2 Show15Player=>player;
        internal float Show15Heading=>heading;
        internal int Show15Queued=>town!=null?town.Queued:0;
        internal Vector3 Show15World(Vector2 map,float lift)=>data.World(map,lift);
        internal void Show15Put(Vector2 map,float bearing)=>Place(map,bearing);
        internal void Show15Traveler(int index)=>ChooseTraveler(index);
        internal void Show15OnFoot(){
            if(walking)return;
            speed=0;ToggleCar();
            if(!walking){ParkPhysics();walking=true;cruise=hood=onFootView=false;bodyAngle=heading;}
        }
        internal void Show15PutWalk(Vector2 map,float bearing){
            player=lastPose=map;heading=bodyAngle=bearing;walking=true;speed=0;
        }
        internal bool Show15Lane(Vector2 map,Vector2 toward,out Vector2 lane,out float bearing)=>
            LaneNear(map,toward,out lane,out bearing);
        internal void Show15Hold(Key key,bool on){
            if(on)castHeld.Add(key);else castHeld.Remove(key);
        }
        internal void Show15OpenMap()=>OpenMap();
        internal void Show15Waypoint(Vector2 at){
            pin=data.Pin(at,"Show15");
            Navigate(PinId);
        }
        internal void Show15RaisePhone()=>Raise14();
        internal void Show15LowerPhone()=>Lower14();
        internal void Show15MarketList()=>Go14(Screen14.Market,true);
        internal void Show15MarketChart(){Go14(Screen14.Market,true);Market15ShowCompany(0);}
        internal void Show15ParkSedan(Vector2 at,Vector2 along){
            var slot=new ParkedSlot{
                map=at,forward=along,type=0,paint=3,roll=0,
                length=Valley.CarLength[0],width=Valley.CarWidth[0],
                pose=Matrix4x4.TRS(data.spans.Position(at,null,.012f),data.spans.Rotation(at,WorldData.Heading(along),null),Vector3.one)
            };
            street13Left.Add(slot);
        }
        internal bool Show15TakeCar()=>Street13Take();
        internal void Show15WantedClose(){
            StreetSetStars(3);
            street13LastSeen=player;street13Searching=false;street13Seen=true;
            for(int n=0;n<4;n++)Street13SpawnCop();
            int k=0;
            var ahead=WorldData.Direction(heading);
            var side=new Vector2(-ahead.y,ahead.x);
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(c==null||!c.on)continue;
                c.map=player+ahead*(9f+k*3.4f)+side*((k&1)==0?3.4f:-3.4f);
                c.forward=(player-c.map).normalized;
                c.speed=0;c.sent=false;
                Street13Place(c);
                if(walking)Street13Deploy(c,i);
                k++;
            }
        }
        internal bool Show15PoliceClose(){
            int cars=0,men=0;
            for(int i=0;i<street13Cops.Length;i++)
                if(street13Cops[i]!=null&&street13Cops[i].on&&(street13Cops[i].map-player).sqrMagnitude<28f*28f)cars++;
            for(int i=0;i<street13Officers.Length;i++)
                if(street13Officers[i]!=null&&street13Officers[i].on)men++;
            return cars>0&&men>0;
        }
        internal int Show15FirstMission(){
            if(missions13==null||missions13HasStart==null)return -1;
            for(int i=0;i<missions13HasStart.Length;i++)
                if(missions13HasStart[i]&&Missions13Waiting(i))return i;
            return -1;
        }
        internal Vector2 Show15MissionStart(int i)=>
            missions13Starts!=null&&(uint)i<(uint)missions13Starts.Length?missions13Starts[i]:player;
        internal bool Show15BeginMission(int i)=>Missions13Begin(i);
        internal bool Show15MissionPrompt()=>missions13Near>=0;
        internal void Show15QuitMission(){
            if(missions13==null)return;
            if(missions13.State!=A13.State.Idle)missions13.Quit();
        }
    }

    public sealed partial class Shops15Host
    {
        internal static Shops15Host Show15Live=>shops15Live;
        internal void Show15Open(int index)=>Shops15Open(index);
    }

    public sealed partial class Side15Host
    {
        internal static Side15Host Show15Live=>side15Live;
        internal bool Show15RaceBuilt=>side15RaceBuilt;
        internal Vector2 Show15RaceStart(int race)=>side15RaceStart[race];
        internal float Show15RaceHead(int race)=>side15RaceHead[race];
        internal void Show15Race(Homecoming game,int race)=>Side15RaceBegin(game,race);
        internal void Show15Stats(bool on)=>side15Stats=on;
        internal void Show15RaceClear()=>Side15RaceClear(false);
    }
}
