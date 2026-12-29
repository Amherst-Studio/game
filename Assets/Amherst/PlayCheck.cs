#if AMHERST_TESTS
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        List<Vector2> testLine;
        int testVertex;
        // Supply ordinary throttle and steering to Drive(), including its
        // acceleration, collision checks and steering lag. Never set the pose.
        float testPace=14.5f,testReach=8;          // testReach: how far ahead the autopilot looks, m
        partial void FollowTestLine(ref float gas,ref float turn){
            while(testVertex+1<testLine.Count && Vector2.Distance(player,testLine[testVertex])<testReach) testVertex++;
            Vector2 aim=testLine[testVertex];
            if(testVertex>0){
                var prev=testLine[testVertex-1];
                var span=aim-prev;
                float t=Vector2.Dot(player-prev,span)/Mathf.Max(.01f,span.sqrMagnitude);
                aim=prev+span*Mathf.Clamp01(t+testReach/Mathf.Max(.1f,span.magnitude));
            }
            turn=Mathf.Clamp(Angle(heading,WorldData.Heading(aim-player))*2.5f,-1,1);
            float targetMps=Mathf.Lerp(testPace,Mathf.Min(8,testPace),Mathf.Abs(turn));
            gas=Mathf.Clamp((targetMps-speed)*.3f+.06f,-1,1);
        }
        partial void StartTests()=>testing=Valley.Testing;
        partial void PlayTests(bool lightCheck)=>StartCoroutine(lightCheck?CheckLight():P1DriveTests());
        partial void EndTests()=>crash8Scripted=false;
        IEnumerator P1DriveTests(){
            try{yield return DriveTest();}
            finally{crash8Scripted=false;}
        }
        // Keep diagnostic frames off the display. Measure mean luminance and
        // the fraction of each frame that jumps brighter or darker at once.
        IEnumerator CheckLight(){
            Directory.CreateDirectory(TestFolder);
            yield return Settle(65);
            bool manual=Array.IndexOf(Environment.GetCommandLineArgs(),"-manualDrive")>=0;
            testLine=new List<Vector2>(route);
            float meters=remaining,travel=0,furthest=0;
            var previous=player;
            var small=new RenderTexture(160,90,0,RenderTextureFormat.ARGB32);
            var buf=new Texture2D(160,90,TextureFormat.RGBA32,false);
            // A static contact sheet every 2 m lets us distinguish an occluded
            // camera from exposure changes without replaying flashes onscreen.
            var sheet=new Texture2D(1600,1800,TextureFormat.RGBA32,false);
            int sample=0;
            var old=new int[160*90];
            using(var log=new StreamWriter(Path.Combine(TestFolder,"brightness.csv"))){
                log.WriteLine("frame,meters,mean,bright,dark,car,road,sky");
                for(int f=0;f<7600&&(f<1180||travel<405);f++){
                    if(f==130){
                        if(manual)testThrottle=true;
                        else GuidedRide();
                    }
                    yield return new WaitForEndOfFrame();
                    travel+=Vector2.Distance(previous,player);previous=player;
                    furthest=Mathf.Max(furthest,street.distance);
                    var restore=RenderTexture.active;
                    Graphics.Blit(auditTarget,small);
                    RenderTexture.active=small;
                    buf.ReadPixels(new Rect(0,0,160,90),0,0,false);
                    RenderTexture.active=restore;
                    if(sample<200&&travel>=sample*2){
                        sheet.SetPixels32(sample%10*160,(19-sample/10)*90,160,90,buf.GetPixels32());
                        sample++;
                    }
                    var rgb=buf.GetRawTextureData<Color32>();
                    int sum=0,brighter=0,darker=0,road=0,sky=0,car=0;
                    for(int i=0;i<rgb.Length;i++){
                        int y=(rgb[i].r*54+rgb[i].g*183+rgb[i].b*19)>>8;
                        if(y-old[i]>35)brighter++;
                        if(y-old[i]< -35)darker++;
                        sum+=y;old[i]=y;
                        int v=i/160,u=i%160;
                        if(v>=12&&v<34&&u>=67&&u<93)car+=y;
                        if(v>=35&&v<46&&u>=61&&u<99)road+=y;
                        if(v>=70)sky+=y;
                    }
                    log.WriteLine(FormattableString.Invariant($"{f},{meters-travel:F2},{sum/14400f:F2},{brighter},{darker},{car/572f:F2},{road/418f:F2},{sky/3200f:F2}"));
                }
            }
            File.WriteAllBytes(Path.Combine(TestFolder,"drive-sheet.png"),sheet.EncodeToPNG());
            Debug.Log($"AMHERST offscreen lighting sample complete manual={manual} travel={travel:F1}m maxOffset={furthest:F2}m");
            Require(travel>=400&&(!manual||!cruise),"incomplete light test drive");
            Application.Quit();
        }
        // A test's picture as a file. Without a window there is no screen to copy: say so and go on with the test.
        void SaveView(string file){
            var image=CaptureView();
            if(image==null){Debug.Log("AMHERST no picture without a window: "+file);return;}
            try{File.WriteAllBytes(Path.Combine(TestFolder,file),image.EncodeToPNG());}
            finally{Destroy(image);}
        }
        IEnumerator Shot(string id){
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            // A headless player can report a real device and a full-size
            // render target even when the camera never draws a single pixel.
            if(auditTarget!=null){
                float lo=1,hi=0;
                for(int y=8;y<image.height;y+=24)for(int x=8;x<image.width;x+=24){
                    float l=image.GetPixel(x,y).grayscale;
                    lo=Mathf.Min(lo,l);hi=Mathf.Max(hi,l);
                }
                Require(hi-lo>.03f,"empty camera capture "+id);
            }
            File.WriteAllBytes(Path.Combine(TestFolder,id+".png"),image.EncodeToPNG());
            Destroy(image);
        }
        IEnumerator Settle(int min=15){
            for(int i=0;i<min||town.Queued>0;i++)yield return null;
        }
        void Require(bool condition,string message){
            if(condition)return;
            Debug.LogError("AMHERST failed "+message);Application.Quit(3);
            throw new InvalidOperationException(message);
        }
#if DEVELOPMENT_BUILD
        UnityEngine.Rendering.GraphicsStateCollection routeTrace;
        IEnumerator CaptureRouteStates(){
            Require(auditTarget!=null&&testing,"trace only in the offscreen player");
            mute=true;
            // Native camera positions from the Cherry Lane to Puffer's Pond
            // frame log, including the two first-use shader stalls.
            foreach(var (east,south,degrees) in new[]{
                (660f,-1045f,-30f),(646.51f,-1090.99f,-66.19f),(538f,-1149f,-48f),
                (462f,-1328f,-7f),(309f,-1414f,-81f),(155f,-1444f,4f),
                (108f,-1608f,-62f),(17f,-1661f,7f),(53f,-1962f,7f),
                (83.14f,-2164.71f,10.12f),(100.37f,-2258.45f,10.79f),
                (150f,-2526f,5f),(43f,-2560f,-71f),(-178f,-2623f,-58f),
                (-327f,-2764f,-57f),(-177f,-2839f,85f)}){
                Place(new Vector2(east,south),degrees*Mathf.Deg2Rad);
                yield return Settle(10);
            }
            ToggleCar();yield return Settle(12);
            for(int i=1;i<=3;i++){ChangeWeather(i);yield return Settle(24);}
            ChangeWeather(0);clearDay=true;LightingPreset();
            foreach(int stop in new[]{0,2,3,4,6,7}){
                Jump(stop);yield return Settle(12);
            }
            OpenMap();yield return Settle(12);page=0;
        }
        // Any test run with -traceAmherst leaves its states behind; copy the file to Resources/Warmup.
        void SaveRouteStates(){
            if(routeTrace==null||!routeTrace.isTracing)return;
            routeTrace.EndTrace();
            string name=Path.GetFileName(TestFolder.TrimEnd('/','\\'));
            bool saved=routeTrace.totalGraphicsStateCount>0&&routeTrace.SaveToFile(Path.Combine(TestFolder,name+".graphicsstate"));
            Debug.Log($"AMHERST trace saved {saved} {name} {routeTrace.totalGraphicsStateCount} states {routeTrace.variantCount} variants");
        }
#endif
        // Self-tests that bring their own driver. The standard test must not move the player while one of them plays.
        // One a line, in alphabetical order, so that two branches can each add one.
        static readonly string[] ownTests={
            "-gore80Probe",
            "-ground96Probe",
            "-odd84Probe",
            "-pond84Probe","-park100Probe",
            "-road84Probe",
            "-town84Probe",
            "-voices76PeopleProbe",
            "-dealer78Probe",
            "-steer79Probe",
            "-start72Probe",
            "-drive83Probe",
            "-sound75Probe",
            "-bike29Probe",
            "-board52Probe", "-cabin64Probe",
            "-candidoProbe",
            "-collide16Probe",
            "-danny27Probe",
            "-drivers23Probe",
            "-first31Probe",
            "-manners22Probe",
            "-coop16Probe","-friends85Probe",
            "-coop29Base","-shotsCoop","-lawCoop","-seenCoop","-sceneCoop",
            "-echo17Probe",
            "-coop28All",
            "-coop28Extra",
            "-scene31Probe",
            "-events16Probe",
            "-events20Probe",
            "-fight30Probe",
            "-factions28Probe",
            "-front22Probe","-houses68Probe",
            "-guns27Probe",
            "-arms30Probe","-wheel70Probe","-grip77Probe",
            "-heat21Probe",
            "-height27Probe",
            "-heist29Crew",
            "-heist29Lot",
            "-heist29Probe",
            "-hits36Probe",
            "-live23Probe",
            "-rally21Probe",
            "-dirt29Probe",
            "-homes16Probe",
            "-life21Probe",
            "-hoops21Probe",
            "-lake27Probe",
            "-icons29Probe",
            "-market15Probe",
            "-missions13Probe",
            "-life82Probe","-breakaway30Probe","-breakaway30PairProbe","-wreck31Probe","-talk32Film",
            "-organizer30Probe","-pad16Probe","-senseProbe","-padmap30Probe",
            "-parking17Probe",
            "-phone31Probe",
            "-quest74Probe",
            "-pull94Probe","-police30Probe","-heli73Probe","-dogs81Probe",
            "-police28Probe",
            "-radar15Probe",
            "-radio15Probe",
            "-rage27Probe",
            "-routine22Probe",
            "-rooms19Probe",
            "-score17Probe",
            "-season22Probe",
            "-shelter28Probe",
            "-shops15Probe",
            "-sidejobs15Probe",
            "-skills16Probe",
            "-world80Probe",
            "-sounds76Probe",
            "-steps48Probe",
            "-store30Probe",
            "-street13Probe",
            "-swim21Probe",
            "-swim30Probe",
            "-talk16Probe",
            "-talk22Probe",
            "-stuck86Probe",
            "-town71Probe",
            "-triumphProbe",
            "triumphProbe",
            "-umass23Probe",
            "-voices76PoliceProbe",
            "-dash22Probe",
            "-wild22Probe",
        };
        IEnumerator DriveTest(){
            if(Valley.Has("-park100Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(RunPark100Probe());
                Application.Quit(park100Fails==0?0:3);yield break;
            }
            if(Valley.Has("-steer79Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(SteerProbe79());
                Application.Quit(failures79==0?0:3);yield break;
            }
            if(Valley.Has("-voices76PoliceProbe")){
                Directory.CreateDirectory(TestFolder);
                yield return RunPoliceVoices76();
                Application.Quit(policeFailures76==0?0:3);yield break;
            }
            if(Valley.Has("-world80Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(Probe80());
                Application.Quit(passed80?0:3);yield break;
            }
            if(Valley.Has("-sounds76Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(SoundsProbe76());
                Application.Quit(soundsPassed76?0:3);yield break;
            }
            if(Valley.Has("-dogs81Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(RunDogs81());
                Application.Quit(fails81==0?0:3);yield break;
            }
            if(Valley.Has("-chase86Probe")){
                var run86=ShotGuard(Chase86Probe());
                float end86=Time.realtimeSinceStartup+420;
                while(run86.MoveNext()){
                    if(Time.realtimeSinceStartup>=end86){Debug.Log("PROBE FAIL chase86 timeout");police30Fails++;break;}
                    yield return run86.Current;
                }
                Application.Quit(police30Fails==0?0:3);yield break;
            }
            if(Valley.Has("-heli73Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return RunAir73();
                Application.Quit(heliFails73==0?0:3);yield break;
            }
            if(Valley.Has("-drive83Probe")){
                var run83=ShotGuard(DriveProbe83());
                float until83=Time.realtimeSinceStartup+420;
                while(run83.MoveNext()){
                    if(Time.realtimeSinceStartup>=until83){Debug.Log("PROBE FAIL drive83 seconds=420");break;}
                    yield return run83.Current;
                }
                Application.Quit(passed83?0:3);yield break;
            }
            if(Valley.Has("-sound75Probe")){
                yield return ShotGuard(SoundProbe75());
                Application.Quit(soundPassed75?0:3);yield break;
            }
            if(Valley.Has("-ground96Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(GroundProbe96());
                Application.Quit(groundPassed96==13?0:3);yield break;
            }
            if(Valley.Has("-stuck86Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(StuckProbe86());
                Application.Quit(passed86==StuckCases86?0:3);yield break;
            }
            if(Valley.Has("-town71Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(TownProbe71());
                Application.Quit(townFailures71==0?0:3);yield break;
            }
            if(Valley.Has("-start72Probe"))yield break;
            if(Valley.Has("-cabin64Probe")){
                yield return ShotGuard(CabinProbe64());
                Application.Quit(passed64?0:3);yield break;
            }
            if(Valley.Has("-board52Probe")){
                yield return ShotGuard(BoardProbe52());
                Application.Quit(passed52?0:3);yield break;
            }
            if(Valley.Has("-steps48Probe")){
                if(Valley.Headless||Life21Dedicated){
                    Debug.Log("steps48 skipped on server or headless");
                    if(!Life21Dedicated)Application.Quit(0);
                    yield break;
                }
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(StepsProbe48());
                Application.Quit(passed48?0:3);yield break;
            }
            if(Valley.Has("-voices76PeopleProbe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(PeopleProbe76());
                Application.Quit(finished76&&failed76==0?0:3);yield break;
            }
            if(Valley.Has("-quest74Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(QuestProbe74());
                Application.Quit(failures74==0&&finished74?0:3);yield break;
            }
            if(Valley.Has("-phone31Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(PhoneProbe47());
                Application.Quit(failures47==0?0:3);yield break;
            }
            if(Valley.Has("-first31Probe")){Directory.CreateDirectory(TestFolder);yield return ShotGuard(FirstProbe46());Application.Quit(missions13ProbeFails==0?0:3);yield break;}
            if(Valley.Has("-hits36Probe")){yield return ShotGuard(HitsProbe36());Application.Quit(hitsFails36==0?0:3);yield break;}
            if(Valley.Has("-intro32SquareProbe")){yield return ShotGuard(Intro32SquareProbe());yield break;}
            if(Valley.Has("-markers31Probe")){yield return ShotGuard(Markers31Probe());Application.Quit();yield break;}
            if(Valley.Has("-switch30Probe")){yield return Switch30Run();yield break;}
            if(Valley.Has("-height27Probe")){yield return ShotGuard(Height27Probe());Application.Quit();yield break;}
            if(Valley.Has("-bus30Probe")){yield return ShotGuard(Bus30Probe());Application.Quit(bus30Failures==0?0:3);yield break;}
            if(Valley.Has("-bike29Probe")){yield return Bike29Probe();yield break;}
            if(Valley.Has("-umass23Probe")){Directory.CreateDirectory(TestFolder);yield return ShotGuard(Umass23Probe());Application.Quit();yield break;}
            if(Valley.Has("-dealer78Probe")){Directory.CreateDirectory(TestFolder);yield return ShotGuard(DealerProbe78());Application.Quit(failed78==0?0:3);yield break;}
            if(Valley.Has("-gore80Probe")){yield return ShotGuard(GoreProbe80());Application.Quit();yield break;}
            foreach(var own in ownTests)if(Valley.Has(own)){Directory.CreateDirectory(TestFolder);yield break;}
            Directory.CreateDirectory(TestFolder);
            if(Valley.Has("-pace17Probe")){yield return ShotGuard(Pace17Probe());yield break;}
            if(Valley.Has("-openingProbe")||Valley.Has("-intro30Probe")){yield return ShotGuard(OpeningProbe());yield break;}
            if(Valley.Has("-dayProbe")){yield return DayProbe();Application.Quit();yield break;}
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-feelProbe")>=0){yield return ShotGuard(FeelProbe());Application.Quit();yield break;}
            if(Valley.Has("-audioProbe")){yield return AudioProbe();Application.Quit();yield break;}
            if(Valley.Has("-trafficProbe")){yield return ShotGuard(LivingTrafficProbe());Application.Quit();yield break;}
            if(Valley.Has("-folkProbe9")){yield return ShotGuard(Folk9Probe());Application.Quit();yield break;}
            if(Valley.Has("-folkProbe")){yield return FolkProbe();Application.Quit();yield break;}
            if(Valley.Has("-solidProbe")){yield return ShotGuard(SolidProbe());Application.Quit();yield break;}
            if(Valley.Has("-driveProbe")){yield return ShotGuard(Drive10Probe());Application.Quit();yield break;}
            if(Valley.Has("-props32RacesProbe")){yield return ShotGuard(Props32RacesProbe());Application.Quit();yield break;}
            if(Valley.Has("-props32PeopleProbe")){yield return ShotGuard(Props32PeopleProbe());Application.Quit();yield break;}
            if(Valley.Has("-props32WheelsProbe")){yield return ShotGuard(Props32WheelsProbe());Application.Quit(wheels32Failures==0?0:3);yield break;}
            if(Valley.Has("-props32TownProbe")){yield return ShotGuard(Props32TownProbe());Application.Quit(props32TownFailures==0?0:3);yield break;}
            if(Valley.Has("-steer30Probe")){yield return ShotGuard(Steer30Probe());Application.Quit();yield break;}
            if(Valley.Has("-pieces33Probe")){yield return ShotGuard(Pieces33Probe());Application.Quit();yield break;}
            if(Valley.Has("-cars20Probe")){yield return ShotGuard(Cars20Probe());Application.Quit();yield break;}
            if(Valley.Has("-course18Probe")){yield return ShotGuard(Course18Probe());Application.Quit();yield break;}
            if(Valley.Has("-crashFirst")){yield return ShotGuard(Crash16First());Application.Quit();yield break;}
            if(Valley.Has("-crashProbe")){yield return ShotGuard(Crash8Probe());Application.Quit();yield break;}
            if(Valley.Has("-lots10Probe")){yield return ShotGuard(Lots10Probe());Application.Quit();yield break;}
            if(Valley.Has("-moveProbe")){yield return ShotGuard(Move10Probe());Application.Quit();yield break;}
            if(Valley.Has("-ragProbe")){yield return ShotGuard(Rag10Probe());Application.Quit();yield break;}
            if(Valley.Has("-phoneProbe")||Valley.Has("-phoneShots")){yield return ShotGuard(PhoneProbe14());Application.Quit();yield break;}
            if(Valley.Has("-threads21Probe")){yield return ShotGuard(Threads21Probe());Application.Quit();yield break;}
            if(Valley.Has("-streamProbe")){yield return ShotGuard(StreamProbe13());Application.Quit();yield break;}
            if(Valley.Has("-woods30Probe")){yield return ShotGuard(Woods30Probe());Application.Quit();yield break;}
            if(Valley.Has("-popin21Probe")||Valley.Has("-measure32")){yield return ShotGuard(Popin21Probe());Application.Quit();yield break;}
            if(Valley.Has("-burst21Probe")){yield return ShotGuard(Burst21Probe());Application.Quit();yield break;}
            if(Valley.Has("-live18")){yield return ShotGuard(Live18());Application.Quit();yield break;}
            if(Valley.Has("-menuTour")){yield return ShotGuard(MenuTour21());Application.Quit();yield break;}
            if(Valley.Has("-shakeTest")){yield return ShotGuard(Shake19Test());Application.Quit();yield break;}
            if(Valley.Has("-groundEdges")){yield return ShotGuard(GroundEdgeProbe());Application.Quit();yield break;}
            if(Valley.Has("-rideTest")){yield return ShotGuard(Ride18Test());Application.Quit();yield break;}
            if(Valley.Has("-blurProbe")){yield return ShotGuard(Gfx15BlurProbe());Application.Quit();yield break;}
            if(Valley.Has("-gfxBench")||Valley.Has("-gfxDrive")){yield return ShotGuard(Valley.Has("-gfxDrive")?Gfx15Drive():Gfx15Bench());Application.Quit();yield break;}
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-shotTour")>=0){yield return ShotTour();Application.Quit();yield break;}
#if DEVELOPMENT_BUILD
            if(routeTrace!=null){yield return CaptureRouteStates();Application.Quit();yield break;}
#endif
            Debug.Log("AMHERST -amherstTest requires one of " + string.Join(" ",ownTests) +
                " -lightCheck -pace17Probe -dayProbe -feelProbe -audioProbe -trafficProbe -folkProbe9 -folkProbe -solidProbe -driveProbe -steer30Probe" +
                " -course18Probe -crashFirst -crashProbe -lots10Probe -moveProbe -ragProbe -phoneProbe -phoneShots" +
                " -streamProbe -measure32 -live18 -menuTour -shakeTest -rideTest -groundEdges -gfxBench -gfxDrive -blurProbe -shotTour"
#if DEVELOPMENT_BUILD
                + " -traceAmherst"
#endif
            );
            Application.Quit();
        }
    }
}
#endif
