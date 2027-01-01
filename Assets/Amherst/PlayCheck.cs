#if AMHERST_TESTS
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal float ReachPeak=>reach?.peak??0;
        internal float ReachFoam=>reach?.foam??0;
        internal float Wave107(Vector2 p)=>waterField.Sample(p);
        internal bool Shallow107(out Vector2 p){
            p=default;
            if(!waterRunning)return false;
            for(int y=12;y<WN-12;y+=2)for(int x=12;x<WN-12;x+=2){
                int i=y*WN+x;
                if(waterField.solid[i]||waterField.depth[i]<.1f)continue;
                p=waterField.origin+new Vector2(x,y)*WD;
                if(Data.spans.At(p)==null&&Swim21Surface(p,out float level)&&
                   level-FortGround(p) is >.1f and <1f&&Wave107(p)>-.08f)return true;
            }
            return false;
        }
        internal bool HasRails100(Vector2 p){
            if(riverRails.TryGetValue(WorldData.Cell(p),out var rails))
                foreach(var rail in rails)if((rail.centre-p).sqrMagnitude<1)return true;
            return false;
        }
        internal bool Rail100(Vector2 p)=>RiverRailHit(p,.13f)||Data.spans.ApproachRail(p,.13f);
    }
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
        partial void StartTests(){
            testing=Valley.Testing;
            if(!testing)return;
            // These AfterSceneLoad drivers return without starting on a null graphics device.
            if(Valley.Headless){
                Require(!Valley.Has("-civic124Probe"),"-civic124Probe requires graphics");
                Require(!Valley.Has("-season127Probe"),"-season127Probe requires graphics");
                Require(!Valley.Has("-wild127Probe"),"-wild127Probe requires graphics");
            }
            // Only the Coop16 host and guest scripts run Coop28. Match Coop16Boot's role flags.
            if(Valley.Has("-coop28All")||Valley.Has("-coop28Extra")){
                var args=Environment.GetCommandLineArgs();
                Require(Valley.Has("-coop16Probe")&&!coop16ServerOn&&
                    (Array.IndexOf(args,"-coop16Host")>=0||Array.IndexOf(args,"-coop16Join")>=0),
                    "-coop28All/-coop28Extra require -coop16Probe with -coop16Host or -coop16Join");
            }
            if(Application.isBatchMode&&!Valley.Headless&&Valley.Has("-offscreenTour"))
                StartCoroutine(OffscreenFrames347());
        }
        // Batch players have no automatic camera loop. During long loads and simulation
        // waits, URP loses its renderer change history after 64 frames without a draw.
        // Leave the probe's own draws alone whenever they keep the camera current.
        int lastDraw347;
        void Drawn347(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera){
            if(camera==lens)lastDraw347=Time.frameCount;
        }
        IEnumerator OffscreenFrames347(){
            lastDraw347=Time.frameCount;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=Drawn347;
            while(true){
                yield return null;
                if(lens&&lens.targetTexture&&Time.frameCount-lastDraw347>=32)lens.Render();
            }
        }
        partial void PlayTests(bool lightCheck)=>StartCoroutine(lightCheck?CheckLight():P1DriveTests());
        partial void EndTests(){
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering-=Drawn347;
            crash8Scripted=false;
        }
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
#if UNITY_STANDALONE_WIN
        sealed class MinimizeSample550 {
            internal volatile bool iconicBeforeRestore;
            internal bool lostFocus,paused,free;
        }
        MinimizeSample550 minimizeSample550;
        void RecordLoss550(bool focusEvent){
            var sample=minimizeSample550;
            if(sample==null||sample.iconicBeforeRestore)return;
            var mode=Cursor.lockState;
            bool visible=Cursor.visible;
            sample.lostFocus|=focusEvent||!Application.isFocused;
            // The UI may not draw the requested page until the window returns.
            sample.paused=page==3;
            sample.free=mode==CursorLockMode.None&&visible;
            Debug.Log($"PROBE display550 {(focusEvent?"OnApplicationFocus(false)":"OnApplicationPause(true)")}"+
                $" frame={Time.frameCount} realtime={Time.realtimeSinceStartupAsDouble:F3} lostFocus={sample.lostFocus}"+
                $" page={page} i2Page={i2Page} lock={mode} visible={visible}");
        }

        static class PlayerWindow550 {
            [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
            [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
            [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
            [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window,int command);
            [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr window,int command);
            [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
            [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr window);

            static bool Ours(IntPtr window)=>window!=IntPtr.Zero&&
                GetWindowThreadProcessId(window,out uint process)!=0&&process==GetCurrentProcessId();
            internal static IntPtr Player(out bool taken){
                var window=GetForegroundWindow();
                taken=false;
                if(window==IntPtr.Zero||GetWindowThreadProcessId(window,out uint process)==0)return IntPtr.Zero;
                taken=process!=GetCurrentProcessId();
                return taken?IntPtr.Zero:window;
            }
            internal static System.Threading.Timer Minimize(IntPtr window,MinimizeSample550 sample){
                // Exclusive mode can stop frames, including the coroutine that restores the window.
                var wake=new System.Threading.Timer(_=>{
                    sample.iconicBeforeRestore=Ours(window)&&IsIconic(window);
                    if(sample.iconicBeforeRestore)ShowWindowAsync(window,9);
                },null,7000,System.Threading.Timeout.Infinite);
                ShowWindow(window,6); // SW_MINIMIZE
                return wake;
            }
            internal static void Restore(IntPtr window){
                if(!Ours(window))return;
                ShowWindow(window,9); // SW_RESTORE
                SetForegroundWindow(window);
            }
        }
#endif
        int displayExit550=3;
        IEnumerator DisplayProbe550(){
            if(Valley.Headless||coop16ServerOn||Application.isBatchMode||Application.isEditor){
                Debug.LogError("PROBE FAIL display550 needs a focused standalone player");
                yield break;
            }
            bool ok=true;
            double began=Time.realtimeSinceStartupAsDouble;
#if UNITY_STANDALONE_WIN
            IntPtr window=IntPtr.Zero;
            bool Taken(){
                window=PlayerWindow550.Player(out bool taken);
                if(taken){
                    Debug.LogWarning("PROBE STOP display550 foreground taken by another program");
                    displayExit550=4;
                }
                return taken;
            }
            if(Taken())yield break;
#endif
            bool Free()=>Cursor.lockState==CursorLockMode.None&&Cursor.visible;
            bool Paused()=>page==3&&i2Page==3;
            void Check(bool pass,string label){
                ok&=pass;
                if(pass){Debug.Log("PROBE PASS display550 "+label);return;}
#if UNITY_STANDALONE_WIN
                label+=$" minimized={PlayerWindow550.IsIconic(window)}";
#endif
                Debug.Log($"PROBE FAIL display550 {label} isFocused={Application.isFocused} pause={Paused()} cursorFree={Free()}"+
                    $" lock={Cursor.lockState} visible={Cursor.visible} page={page} i2Page={i2Page} timeScale={Time.timeScale}"+
                    $" mode={Screen.fullScreenMode} frame={Time.frameCount} waited={Time.realtimeSinceStartupAsDouble-began:F3}s");
            }
            bool Showing(int expected)=>page==expected&&i2Page==expected&&(expected==0
                ?Cursor.lockState==CursorLockMode.Locked&&!Cursor.visible
                :Free());
            var saved=gfx15.Copy();
            var host=Pad16.Host;
            if(!Pad16.On||host.pad16Probe||host.pad16Virtual!=null){
                Check(false,"needs an available Pad16 host");
                yield break;
            }
            bool wasUsingPad=host.pad16UsingPad,wasStarted=host.pad16ProbeStarted;
            int before=page;
            int width=Screen.width,height=Screen.height;
            var mode=Screen.fullScreenMode;
            gfx15.window=1;Gfx15Size();
            yield return Settle(8);
            Check(Screen.fullScreenMode==FullScreenMode.Windowed,"windowed");
            Screen.SetResolution(800,600,FullScreenMode.Windowed);
            yield return Settle(8);
            int w=Screen.width,h=Screen.height;
            Gfx15Size();
            yield return Settle(4);
            Check(Screen.width==w&&Screen.height==h,"keep resized window");
            gfx15.window=0;gfx15.size=3;Gfx15Size();
            yield return Settle(8);
            var display=Screen.mainWindowDisplayInfo;
            Check(Screen.fullScreenMode==FullScreenMode.FullScreenWindow&&Screen.width==display.width&&Screen.height==display.height,"native full screen");
            var neutral=default(GamepadState);
            var view=default(GamepadState).WithButton(GamepadButton.Select);
            var pad=InputSystem.AddDevice<Gamepad>();
            IEnumerator Prepare(int expected){
                began=Time.realtimeSinceStartupAsDouble;
                InputSystem.QueueStateEvent(pad,neutral);
                CloseSearch();
                if(expected==1)OpenMap();
                else page=expected;
                // Let LateUpdate sync the document, cursor and clock before the next input.
                yield return null;
                yield return null;
            }
#if UNITY_STANDALONE_WIN
            var menu=default(GamepadState).WithButton(GamepadButton.Start);
            IEnumerator Menu(){
                InputSystem.QueueStateEvent(pad,menu);
                yield return null;
                InputSystem.QueueStateEvent(pad,neutral);
                yield return null;
            }
            int badFrame=-1,lastRendered=-1,samples=0;
            bool observing=false;
            float farthest=0,nearest=float.PositiveInfinity;
            void Observe(ScriptableRenderContext context,Camera camera){
                if(camera!=lens)return;
                lastRendered=Time.frameCount;
                var eye=camera.transform.position;
                float gap=Vector3.Distance(eye,car.position);
                float origin=new Vector2(eye.x,eye.z).magnitude;
                farthest=Mathf.Max(farthest,gap);
                nearest=Mathf.Min(nearest,origin);
                samples++;
                if(badFrame<0&&!(gap<=15&&origin>15))badFrame=Time.frameCount;
            }
#endif
            try{
                // Use normal pad sampling without starting the separate controller tour.
                host.pad16ProbeStarted=host.pad16Probe=true;
                host.pad16Virtual=pad;
                yield return Prepare(0);
#if UNITY_STANDALONE_WIN
                if(Taken())yield break;
#endif
                Check(Application.isFocused&&Showing(0),"focused gameplay");
#if UNITY_STANDALONE_WIN
                // End in gameplay on the ramp so the first throttle press follows a real focus loss.
                foreach(var (exclusive,paused) in new[]{(false,false),(false,true),(true,true),(true,false)}){
                    string start=(exclusive?"exclusive ":"borderless ")+(paused?"pause":"gameplay");
                    if(exclusive&&Screen.fullScreenMode!=FullScreenMode.ExclusiveFullScreen){
                        began=Time.realtimeSinceStartupAsDouble;
                        Screen.SetResolution(display.width,display.height,FullScreenMode.ExclusiveFullScreen);
                        yield return Settle(8);
                        if(Taken())yield break;
                        Check(Screen.fullScreenMode==FullScreenMode.ExclusiveFullScreen,"exclusive full screen");
                    }
                    yield return Prepare(0);
                    if(exclusive&&!paused&&data.boltwood!=null){
                        var edge=data.boltwood.contact;
                        Place(new Vector2((edge.Left+edge.Right)*.5f,edge.Toe-10),0,BoltwoodLayer);
                        SetView33(ViewNormal);
                        yield return Settle(20);
                    }
                    if(Taken())yield break;
                    if(paused){
                        yield return Menu();
                        Check(Showing(3),start+" Menu opens pause");
                        yield return Prepare(3);
                    }
                    if(Taken())yield break;
                    Check(window!=IntPtr.Zero&&Application.isFocused&&Showing(paused?3:0),start+" has the player window");
                    if(window==IntPtr.Zero||!Application.isFocused)continue;
                    int lastLock=lockedFrame550;
                    if(exclusive&&!paused){
                        RenderPipelineManager.endCameraRendering+=Observe;
                        observing=true;
                    }
                    began=Time.realtimeSinceStartupAsDouble;
                    var sample=minimizeSample550=new MinimizeSample550();
                    try{
                        using var wake=PlayerWindow550.Minimize(window,sample);
                        bool sawFrame=false,lostFocus=false,pauseShown=false,cursorFree=false;
                        do{
                            yield return null;
                            if(sample.iconicBeforeRestore)break;
                            if(!PlayerWindow550.IsIconic(window))continue;
                            sawFrame=true;
                            lostFocus=!Application.isFocused;
                            pauseShown=Paused();
                            cursorFree=Free();
                            if(lostFocus&&pauseShown&&cursorFree)break;
                        }while(Time.realtimeSinceStartupAsDouble-began<5);
                        bool iconic=sawFrame||sample.iconicBeforeRestore;
                        if(!sawFrame){
                            Debug.Log("PROBE display550 "+start+" no frame while minimized");
                            lostFocus=sample.lostFocus;
                            pauseShown=sample.paused;
                            cursorFree=sample.free;
                        }
                        Check(iconic,start+(iconic?" window minimized":" never iconic"));
                        Check(lostFocus,start+(lostFocus?" loses focus":" no focus loss"));
                        Check(pauseShown,start+(pauseShown?" pause showing":" no pause"));
                        Check(cursorFree,start+(cursorFree?" cursor free":" cursor still locked"));
                    }finally{
                        minimizeSample550=null;
                        PlayerWindow550.Restore(window);
                    }
                    began=Time.realtimeSinceStartupAsDouble;
                    bool stayed=true;
                    while((!Application.isFocused||PlayerWindow550.IsIconic(window))&&Time.realtimeSinceStartupAsDouble-began<5){
                        stayed&=Showing(3);
                        yield return null;
                    }
                    for(int i=0;i<4;i++){
                        yield return null;
                        stayed&=Application.isFocused&&Showing(3)&&lockedFrame550==lastLock;
                    }
                    Check(stayed&&!PlayerWindow550.IsIconic(window)&&
                        Screen.fullScreenMode==(exclusive?FullScreenMode.ExclusiveFullScreen:FullScreenMode.FullScreenWindow),
                        start+" stays paused in full screen on return");
                    if(!Application.isFocused||PlayerWindow550.IsIconic(window))yield break;
                    yield return Prepare(3);
                    yield return Menu();
                    Check(Application.isFocused&&Showing(0),"Menu resumes and locks after "+start);
                }
                yield return Prepare(0);
                if(Taken())yield break;
                bool ramp=observing&&boltwoodPose.Surface==BoltwoodSupport.Level.Ramp&&town.Switch30Ground(player);
                Check(ramp,"Boltwood ramp start");
                if(ramp){
                    var forward=Actions.Legacy(Cmd.Forward);
                    var from=player;
                    double drive=Time.timeAsDouble;
                    began=Time.realtimeSinceStartupAsDouble;
                    var end=new WaitForEndOfFrame();
                    castHeld.Add(forward);
                    try{
                        do{
                            yield return null;
                            yield return end;
                            if(badFrame<0&&lastRendered!=Time.frameCount)badFrame=Time.frameCount;
                        }while(Time.timeAsDouble-drive<3&&Time.realtimeSinceStartupAsDouble-began<10);
                    }finally{castHeld.Remove(forward);}
                    Check(Time.timeAsDouble-drive>=3&&motoring&&from.y-player.y>1&&Application.isFocused,"Boltwood accelerates for 3 s");
                    Check(samples>0&&badFrame<0,
                        $"Boltwood camera frames={samples} maxGap={farthest:F2}m minOrigin={nearest:F2}m badFrame={badFrame}");
                    RenderPipelineManager.endCameraRendering-=Observe;
                    observing=false;
                    Place(from,0,BoltwoodLayer);
                }
#endif
                for(int press=0;press<4;press++){
                    bool hold=press>=2;
                    int expected=press%2==0?1:0;
                    yield return Prepare(1-expected);
#if UNITY_STANDALONE_WIN
                    if(Taken())yield break;
#endif
                    Check(Application.isFocused&&Showing(1-expected),"View starts on page "+(1-expected));
                    // Both edges before Update catch a tap that an IsPressed poll would miss.
                    InputSystem.QueueStateEvent(pad,view);
                    if(!hold)InputSystem.QueueStateEvent(pad,neutral);
                    yield return null;
                    bool once=page==expected&&host.PadTap(Cmd.Map)&&Actions.Held(Cmd.OpenMap)==hold;
                    if(hold){
                        double until=Time.realtimeSinceStartupAsDouble+1;
                        do{
                            yield return null;
                            once&=Actions.Held(Cmd.OpenMap)&&!host.PadTap(Cmd.Map)&&Showing(expected);
                        }while(Time.realtimeSinceStartupAsDouble<until);
                        InputSystem.QueueStateEvent(pad,neutral);
                    }
                    for(int i=0;i<4;i++){
                        yield return null;
                        once&=!Actions.Held(Cmd.OpenMap)&&!host.PadTap(Cmd.Map)&&Showing(expected);
                    }
                    Check(once,(hold?"View hold":"View tap")+(expected==1?" opens map once":" closes map once"));
                }
            }finally{
#if UNITY_STANDALONE_WIN
                if(observing)RenderPipelineManager.endCameraRendering-=Observe;
#endif
                host.pad16Virtual=null;
                host.pad16UsingPad=wasUsingPad;
                host.pad16ProbeStarted=wasStarted;
                host.pad16Probe=false;
                InputSystem.RemoveDevice(pad);
                page=before;gfx15=saved;
                Screen.SetResolution(width,height,mode);
            }
            yield return Settle(8);
            displayExit550=ok?0:3;
        }

        // Self-tests that bring their own driver. The standard test must not move the player while one of them plays.
        // One a line, in alphabetical order, so that two branches can each add one.
        static readonly string[] ownTests={
            "-display550Probe",
            "-alloc343Probe",
            "-dents177Probe",
            "-dents217First",
            "-fronts128Probe",
            "-gore80Probe",
            "-weight134Probe",
            "-ground96Probe",
            "-day155Probe",
            "-night148Probe",
            "-lord124Probe",
            "-season127Probe",
            "-valley127Probe",
            "-verse127Probe",
            "-wild127Probe",
            "-campus124Probe",
            "-civic124Probe",
            "-exhibits124Probe",
            "-routes124Probe",
            "-events128Coop",
            "-odd84Probe",
            "-plants145Probe",
            "-pond84Probe","-park100Probe",
            "-road84Probe",
            "-shade145Probe",
            "-town84Probe",
            "-voices76PeopleProbe",
            "-dealer78Probe","-dealers124Probe",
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
            "-gloss151Probe",
            "-first31Probe",
            "-manners22Probe",
            "-name132Probe","-selfie132Probe","-selfie132Coop","-talk132Coop",
            "-coop16Probe","-weight134Pair","-friends85Probe",
            "-coop29Base","-shotsCoop","-lawCoop","-seenCoop","-sceneCoop",
            "-echo17Probe",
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
            "-face127Probe","-missions13Probe","-cine132Probe","-talk278Probe",
            "-life82Probe","-breakaway30Probe","-breakaway30PairProbe","-wreck31Probe",
            "-organizer30Probe","-pad16Probe","-senseProbe","-padmap30Probe",
            "-parking17Probe",
            "-phone31Probe",
            "-quest74Probe",
            "-pull94Probe","-police30Probe","-heli73Probe","-dogs81Probe",
            "-police28Probe",
            "-radar15Probe",
            "-radio15Probe",
            "-rage27Probe",
            "-rules440Probe","-rules440Pair",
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
            "-river100Probe",
            "-town71Probe",
            "-triumphProbe",
            "triumphProbe",
            "-umass23Probe",
            "-voices76PoliceProbe",
            "-dash22Probe",
            "-wild22Probe",
        };
        int riverFailures100;
        bool riverComplete100;
        IEnumerator RiverDeadline100(){
            yield return new WaitForSecondsRealtime(145);
            if(!riverComplete100){Debug.LogError("PROBE FAIL river100 timeout");Application.Quit(3);}
        }
        bool RiverNear100(Vector2 origin,int radius,out Vector2 wet){
            wet=origin;
            float best=float.MaxValue;
            for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++){
                int d=x*x+y*y;
                if(d>=best||d>radius*radius)continue;
                var p=origin+new Vector2(x,y);
                if(town.Swim21Surface(p,out float h)&&h-town.FortGround(p)>.15f){best=d;wet=p;}
            }
            return best<float.MaxValue;
        }
        // Locate the last wet point independently on each side of the channel.
        bool RiverBank100(Vector2 p,Vector2 dir,out Vector2 bank,out float gap){
            bank=p;gap=float.PositiveInfinity;
            if(!town.Swim21Surface(p,out float h))return false;
            for(int j=1;j<=1200;j++){
                var q=p+dir*(j*.25f);
                if(town.Swim21Surface(q,out float level)){bank=q;h=level;continue;}
                for(int i=0;i<10;i++){
                    var mid=(bank+q)*.5f;
                    if(town.Swim21Surface(mid,out level)){bank=mid;h=level;}else q=mid;
                }
                gap=Mathf.Abs(h-town.FortGround(q));
                bank=q+dir*.75f;
                return town.FortGround(bank)>h;
            }
            return false;
        }
        bool GuestWade107(Vector2 p){
            // Seed the receiving side with one new left shoe contact.
            var root=new GameObject("Guest step");
            var rig=new CastRig(0,root.transform);
            var at=new Vector3(p.x,town.FortGround(p),-p.y);
            var guest=new Coop16Guest{map=p,at=at,rig=rig,flags=F16Walking,speed=1.6f,footFrame76=Time.frameCount-1};
            rig.body.position=at;
            rig.left.ankle.position=at+Vector3.up*.08f;
            rig.steps48.gait.contact=1;
            float before=town.Wave107(p);
            PeerSteps76(guest,rig,1f/60);
            Destroy(root);
            return town.Wave107(p)<before-.001f;
        }
        IEnumerator RiverProbe100(){
            StartCoroutine(RiverDeadline100());
            mute=true;page=0;
            Valley.RequestWeather(0,true);
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            // FortFlow center samples at bends, then the exported deck and rail axes.
            var sites=new List<(string name,Vector2 at,Vector2 across)>{
                ("bend east",new(1770,1227),new(-1,1)),
                ("bend south",new(2130,2682),new(-1,1)),
                ("bend west",new(1314,3393),new(1,1)),
                ("bend north",new(-996,5256),new(-1,-1)),
                ("water",new(291,3435),new(1,1)),
                ("under",new(866.49f,3579.02f),new(.11f,-.99f)),
                ("atlas north",new(1652.76f,1467.66f),new(1,.06f)),
                ("atlas south",new(2065.77f,2862.51f),new(-.63f,-.78f)),
                ("beach",Beach,new(.43f,.903f))
            };
            var shelter=new Vector2(Shelter28Site.MapX,Shelter28Site.MapY);
            if(RiverNear100(shelter,80,out var stream))sites.Add(("shelter",stream,(shelter-stream).normalized));
            else Debug.Log("PROBE INFO river100 no stream within 80 m of shelter");
            sites.Add(("night",new(-1467,5304),new(1,-1)));
            int shot=0;
            bool tried107=false,wave107=false;
            foreach(var site in sites){
                shot++;
                Valley.RequestHour(site.name=="night"?22:12,true);
                var across=site.across.normalized;
                var along=new Vector2(-across.y,across.x);
                bool found=RiverNear100(site.at,site.name=="beach"?45:12,out var p);
                bool left=RiverBank100(p,across,out var a,out float ga);
                bool right=RiverBank100(p,-across,out var b,out float gb);
                bool afloat=site.name=="under"||site.name=="water";
                bool bridge=site.name.StartsWith("atlas",StringComparison.Ordinal);
                var eyeMap=afloat?p:site.name=="beach"?Beach:a+across*1.5f;
                // Stand outside the rail so the deck cannot hide the river.
                if(bridge)eyeMap+=along*(site.name=="atlas north"?10:15);
                var aimMap=afloat?p+along*12:bridge?site.at:p+along*2;
                Place(eyeMap+across*4,WorldData.Heading(-across));
                walking=true;parked=eyeMap+across*350;
                town.Swim21Surface(p,out float water);
                float floorY=afloat?water:data.Height(eyeMap);
                var eye=new Vector3(eyeMap.x,floorY+1.65f,-eyeMap.y);
                var aim=new Vector3(aimMap.x,bridge?data.Height(site.at)-.5f:water+.35f,-aimMap.y);
                HoldCamera(eye,aim,63);
                for(int f=0;f<90&&(f<14||town.Queued>0);f++)yield return null;
                int road=0,rail=0,lawn=0,missing=0;
                // Sweep a six-meter corridor across the banks and the camera path.
                void Scan(Vector2 start,Vector2 end){
                    int count=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(start,end)*4));
                    var d=(end-start).normalized;
                    var side=new Vector2(-d.y,d.x);
                    for(int i=0;i<=count;i++)for(int k=-12;k<=12;k++){
                        var q=Vector2.Lerp(start,end,(float)i/count)+side*(k*.25f);
                        if(town.Tile(q)==null){missing++;continue;}
                        if(!town.Swim21Surface(q,out float level)||level<=data.Height(q))continue;
                        if(FolkOnRoad(q)||town.Paving(q)==1)road++;
                        if(town.Rail100(q))rail++;
                        if(GroundKind(q)==Valley.Ground.Grass)lawn++;
                    }
                }
                Scan(a,b);Scan(eyeMap,aimMap);
                var camera=lens.transform.position;
                bool clear=camera.y>town.FortGround(new Vector2(camera.x,-camera.z))&&
                    (camera-eye).sqrMagnitude<.01f&&(site.name!="under"||camera.y<data.Height(eyeMap)-.3f);
                double start=Time.realtimeSinceStartupAsDouble;
                for(int f=0;f<12;f++)yield return null;
                double visible=(Time.realtimeSinceStartupAsDouble-start)*1000/12;
                yield return Shot("river100-"+shot);
                if(!tried107&&town.Shallow107(out var step107)){
                    tried107=true;
                    wave107=GuestWade107(step107);
                    town.ReachStrike(step107,along,1);
                    for(int j=0;j<18;j++)yield return null;
                    bool reactive=town.ReachPeak>.0001f&&town.ReachPeak<.25f&&town.ReachFoam>0;
                    Debug.Log($"PROBE {(reactive?"PASS":"FAIL")} ReachFlow elevation={town.ReachPeak:F5} foam={town.ReachFoam:F4}");
                    if(!reactive)riverFailures100++;
                }
                // Reverse toward dry land. Lift the low edge above water from midstream.
                var away=Vector3.ProjectOnPlane(eye-aim,Vector3.up).normalized;
                HoldCamera(eye,eye+away+Vector3.up*(afloat?.7f:.1f),63);
                for(int f=0;f<6;f++)yield return null;
                start=Time.realtimeSinceStartupAsDouble;
                for(int f=0;f<12;f++)yield return null;
                double awayMs=(Time.realtimeSinceStartupAsDouble-start)*1000/12;
                ReleaseCamera();
                bool ok=found&&(!bridge||town.HasRails100(site.at))&&left&&right&&ga<=.05f&&gb<=.05f&&clear&&missing+road+rail+lawn==0;
                if(!ok)riverFailures100++;
                Debug.Log($"PROBE {(ok?"PASS":"FAIL")} river100-{shot} {site.name} at={p} wet={found} banks={left}/{right} gap={ga:F3}/{gb:F3} road={road} rail={rail} lawn={lawn} missing={missing} eye={camera} clear={clear} viewMs={visible:F2} awayMs={awayMs:F2}");
            }
            if(!wave107)riverFailures100++;
            Debug.Log($"PROBE {(wave107?"PASS":"FAIL")} river100 guest wading reaches WaterKick shallow={tried107}");
            riverComplete100=true;
            Debug.Log($"PROBE river100 shots={shot} failures={riverFailures100}");
        }

        IEnumerator DriveTest(){
            if(Valley.Has("-selfie132Probe")||Valley.Has("-selfie132Coop")){
                yield return ShotGuard(Selfie132Probe(Valley.Has("-selfie132Coop")));
                Application.Quit();yield break;
            }
            if(Valley.Has("-name132Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(Name132Probe());
                Application.Quit(name132Finished&&coop16Fails==0?0:3);yield break;
            }
            if(Valley.Has("-face127Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(Face127Probe());
                Application.Quit(face127Passed?0:3);yield break;
            }
            if(Valley.Has("-talk278Probe")){
                yield return ShotGuard(Talk278Probe());
                Application.Quit(talkFailures278==0?0:3);yield break;
            }
            if(Valley.Has("-cine132Probe")){
                yield return ShotGuard(Cine132Probe());
                Application.Quit(cine132Failures==0?0:3);yield break;
            }
            if(Valley.Has("-gloss151Probe")){
                yield return ShotGuard(Gloss151Probe());
                Application.Quit(gloss151Passed?0:3);yield break;
            }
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
            if(Valley.Has("-plants145Probe")){yield return ShotGuard(Plants145Probe());Application.Quit();yield break;}
            if(Valley.Has("-shade145Probe")){yield return ShotGuard(Shade145Probe());Application.Quit();yield break;}
            if(Valley.Has("-day155Probe")){yield return ShotGuard(Day155Probe());Application.Quit(day155Passed?0:3);yield break;}
            if(Valley.Has("-night148Probe")){yield return ShotGuard(Night148Probe());Application.Quit();yield break;}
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
            if(Valley.Has("-alloc343Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(Alloc343Probe());
                Application.Quit(alloc343Passed?0:3);yield break;
            }
            if(Valley.Has("-river100Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(RiverProbe100());
                Application.Quit(riverComplete100&&riverFailures100==0?0:3);yield break;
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
            if(Valley.Has("-dealers124Probe")){Directory.CreateDirectory(TestFolder);yield return ShotGuard(Dealers124Probe());Application.Quit(failed78==0?0:3);yield break;}
            if(Valley.Has("-dealer78Probe")){Directory.CreateDirectory(TestFolder);yield return ShotGuard(DealerProbe78());Application.Quit(failed78==0?0:3);yield break;}
            if(Valley.Has("-dents177Probe")||Valley.Has("-dents217First")){yield return ShotGuard(Dent177Probe());Application.Quit(dent177Passed?0:3);yield break;}
            if(Valley.Has("-gore80Probe")){yield return ShotGuard(GoreProbe80());Application.Quit();yield break;}
            if(Valley.Has("-fronts128Probe")){yield return ShotGuard(Fronts128Probe());Application.Quit();yield break;}
            if(Valley.Has("-weight134Probe")){
                yield return ShotGuard(Move10Probe());
                Application.Quit(Weight134Finished&&move10Fails==0?0:3);yield break;
            }
            if(Valley.Has("-display550Probe")){yield return ShotGuard(DisplayProbe550());Application.Quit(displayExit550);yield break;}
            if(Valley.Has("-rules440Pair")){
                yield return ShotGuard(RulesPair440());
                Coop16Done();yield break;
            }
            if(Valley.Has("-rules440Probe")){
                Directory.CreateDirectory(TestFolder);
                yield return ShotGuard(Rules440Probe());
                Application.Quit(passed440?0:3);yield break;
            }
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
            if(Valley.Has("-props124Probe")){yield return ShotGuard(Props124Probe());Application.Quit(props124Passed?0:3);yield break;}
            if(Valley.Has("-steer30Probe")){yield return ShotGuard(Steer30Probe());Application.Quit();yield break;}
            if(Valley.Has("-pieces33Probe")){yield return ShotGuard(Pieces33Probe());Application.Quit();yield break;}
            if(Valley.Has("-cars20Probe")){yield return ShotGuard(Cars20Probe());Application.Quit();yield break;}
            if(Valley.Has("-cars128Probe")){yield return ShotGuard(Cars128Probe());Application.Quit(cars128Passed?0:3);yield break;}
            if(Valley.Has("-cars124Probe")){yield return ShotGuard(Cars124Probe());Application.Quit(course18Pass==7&&course18Fail==0?0:3);yield break;}
            if(Valley.Has("-course18Probe")){yield return ShotGuard(Course18Probe());Application.Quit();yield break;}
            if(Valley.Has("-crashFirst")){yield return ShotGuard(Crash16First());Application.Quit();yield break;}
            if(Valley.Has("-dents184Pictures")){yield return ShotGuard(Dent184Pictures());Application.Quit(dent184PicturesDone?0:3);yield break;}
            if(Valley.Has("-crashProbe")){yield return ShotGuard(Crash8Probe());Application.Quit();yield break;}
            if(Valley.Has("-lots10Probe")){yield return ShotGuard(Lots10Probe());Application.Quit();yield break;}
            if(Valley.Has("-moveProbe")){yield return ShotGuard(Move10Probe());Application.Quit();yield break;}
            if(Valley.Has("-ragProbe")){yield return ShotGuard(Rag10Probe());Application.Quit();yield break;}
            if(Valley.Has("-dealGifs310")){yield return ShotGuard(DealGifs310());Application.Quit(deal310Passed?0:3);yield break;}
            if(Valley.Has("-summon124Probe")){yield return ShotGuard(Summon124Probe());Application.Quit(summon124Fails==0?0:3);yield break;}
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
                " -cars128Probe -dealGifs310 -summon124Probe -props124Probe -cars124Probe -course18Probe -crashFirst -crashProbe -lots10Probe -moveProbe -ragProbe -phoneProbe -phoneShots" +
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
