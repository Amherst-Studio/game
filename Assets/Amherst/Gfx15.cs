using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Graphics options: presets, the parts they switch, saving, the first choice by graphics card.
//   -gfx low|medium|high|ultra    a preset for one run (nothing is saved)
//   -gfxSet upscaler=unity.stp,mode=2,gi=1    single options on top of it
namespace Amherst
{
    [Serializable] sealed class Gfx15Options
    {
        public int preset=2;            // 0 low .. 3 ultra, 4 own mix
        public string upscaler="";      // id of Gfx15Upscalers, "" uses automatic spatial filtering
        public int mode=2;              // 0 off, 1 native AA, 2 quality, 3 balanced, 4 performance, 5 ultra performance
        public int aa=2;
        public int size=-1;             // picture height: index into Gfx15Heights, -1 chosen by computer
        public int window;              // 0 full screen, 1 a window
        public int gi=1,reflect=1,shadow=2,plants=2;
        public float crowd=1;           // most traffic, people and small detail (Valley.Quality), set by the preset
        public float sharp=.45f,fov;
        public int trees;               // tree detail: the last preset chosen plus one, 0 not yet known
        public int ao=-1;               // ambient occlusion: 0 off, 1 standard (SSAO), 2 GTAO, -1 not yet known
        public bool intro30Off;
        public int blur=1;              // Keep saved 1 at full strength. Low uses 2.
        public int sync=1,limit;        // sync: 0 off, 1 the game's own pacing, 2 every refresh. limit: frames per second, 0 none
        public Gfx15Options Copy()=>(Gfx15Options)MemberwiseClone();
    }
    public sealed partial class Homecoming
    {
        static string Gfx15Word(string flag){
            var line=Environment.GetCommandLineArgs();
            int at=Array.FindIndex(line,a=>string.Equals(a,flag,StringComparison.OrdinalIgnoreCase));
            return at>=0&&at+1<line.Length?line[at+1]:null;
        }

        // Changes one thing by name and returns what it was. Used by the bench and by -gfxSet.
        float Gfx15Key(string key,float v){
            float old;
            int Turn(ref int part,int to){int was=part;part=to;Gfx15Apply();return was;}
            switch(key){
                case "size":return Turn(ref gfx15.size,Mathf.Clamp((int)v,-1,3));
                case "window":return Turn(ref gfx15.window,Mathf.Clamp((int)v,0,1));
                case "mode":return Turn(ref gfx15.mode,Mathf.Clamp((int)v,0,5));
                case "gi":return Turn(ref gfx15.gi,Mathf.Clamp((int)v,0,2));
                case "reflect":return Turn(ref gfx15.reflect,Mathf.Clamp((int)v,0,2));
                case "shadows":return Turn(ref gfx15.shadow,Mathf.Clamp((int)v,0,3));
                case "plants":return Turn(ref gfx15.plants,Mathf.Clamp((int)v,0,2));
                case "ao":return Turn(ref gfx15.ao,Mathf.Clamp((int)v,0,2));
                case "blur":return Turn(ref gfx15.blur,Mathf.Clamp((int)v,0,2));
                case "sharp":old=gfx15.sharp;gfx15.sharp=Mathf.Clamp01(v);Gfx15Apply();return old;
                case "fov":old=gfx15.fov;gfx15.fov=v;return old;
                case "up":{                        // number in the list of upscalers this computer has
                    old=Gfx15Index();
                    if(v>=0&&v<gfx15Upscalers.Count)gfx15.upscaler=gfx15Upscalers[(int)v].id;
                    Gfx15Apply();return old;}
                case "gfx":{                       // a whole preset; undone by the preset number only
                    old=gfx15.preset;if(v>=0&&v<4)Gfx15Preset(gfx15,(int)v);Gfx15Apply();return old;}
                case "sync":return Turn(ref gfx15.sync,Mathf.Clamp((int)v,0,2));
                case "limit":return Turn(ref gfx15.limit,(int)v);
                case "photo":old=cleanFrame?1:0;cleanFrame=v>.5f;return old;
                case "bloom":{
                    var profile=rig.Day.profile;
                    if(!profile.TryGet<Bloom>(out var bloom))return 0;
                    old=bloom.active?1:0;
                    bloom.active=v>.5f;
                    return old;}
                case "msaa":old=auditTarget.antiAliasing;auditTarget.Release();auditTarget.antiAliasing=(int)v;return old;   // of the test's own texture
                case "shadow":old=sun.shadows==LightShadows.None?0:1;sun.shadows=v>.5f?LightShadows.Soft:LightShadows.None;return old;
                case "trees":old=town.testHideTrees?0:1;town.testHideTrees=v<.5f;return old;
                case "props":                      // street furniture, all of it
                    foreach(var part in FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                        if(part.name=="Street furniture")part.gameObject.SetActive(v>.5f);
                    return 1;
                case "distance":old=town.testHideDistance?0:1;town.testHideDistance=v<.5f;return old;
                case "aa":
                case "taa":return Turn(ref gfx15.aa,Mathf.Clamp((int)v,0,Gfx15AA.Length-1));
                case "occlusion":                  // Unity's GPU occlusion culling, on the asset in use
                    old=gfx15Asset.gpuResidentDrawerEnableOcclusionCullingInCameras?1:0;
                    gfx15Asset.gpuResidentDrawerEnableOcclusionCullingInCameras=v>.5f;return old;
                case "near":old=Neighborhood.gfx15Near;Neighborhood.gfx15Near=v;return old;      // reach of the near forms (popin21)
                case "fade":old=QualitySettings.enableLODCrossFade?1:0;QualitySettings.enableLODCrossFade=v>.5f;return old;   // Unity's cross-fade between levels of detail
                case "aniso":old=(int)QualitySettings.anisotropicFiltering;QualitySettings.anisotropicFiltering=(AnisotropicFiltering)(int)v;return old;
                case "quality":old=Valley.Quality;Valley.Quality=v;return old;
            }
#if AMHERST_TESTS
            if(Ao28Key(key,v,out old))return old;
#endif
            Debug.LogWarning("AMHERST gfx: no key "+key);
            return v;
        }

        const string Gfx15Save="amherst.gfx15.v1";
        internal static readonly string[] Gfx15Presets={"Low","Medium","High","Ultra","Custom"};
        Gfx15Options gfx15=new Gfx15Options();
        bool gfx15On,gfx15Pinned;       // pinned: from the command line, not to be saved
        Volume gfx15Volume;
        ScreenSpaceReflectionVolumeSettings gfx15Mirror;
        MotionBlur gfx15Blur;
        DepthOfField focusTalk32;
        ScreenSpaceAmbientOcclusionVolumeOverride gfx15Meet;

        void Gfx15PlayStart(){
            if(Valley.Headless||lens==null)return;
            if(!lensData||!Gfx15TakeAsset())return;
            Gfx15BindPipeline();
            Gfx15Choose();
            var go=new GameObject("Graphics options");go.transform.SetParent(transform,false);
            gfx15Volume=go.AddComponent<Volume>();gfx15Volume.isGlobal=true;gfx15Volume.priority=200;
            var profile=gfx15Volume.profile;
            gfx15Mirror=profile.Add<ScreenSpaceReflectionVolumeSettings>();
            gfx15Mirror.mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesOnly);
            gfx15Meet=profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true);
            gfx15Meet.active=false;
            gfx15Blur=profile.Add<MotionBlur>();
            gfx15Blur.mode.Override(MotionBlurMode.CameraAndObjects);       // by each thing's own movement: the car you drive stays sharp
            gfx15Blur.quality.Override(MotionBlurQuality.Medium);
            gfx15Blur.intensity.Override(0);
            gfx15Blur.active=false;
            focusTalk32=profile.Add<DepthOfField>();
            focusTalk32.active=false;
            focusTalk32.mode.Override(DepthOfFieldMode.Bokeh);
            focusTalk32.focalLength.Override(50);
            focusTalk32.aperture.Override(4);
            gfx15On=true;
            Gfx15Apply();
            Debug.Log($"AMHERST gfx ready: {Gfx15Line()}, upscalers {string.Join(", ",gfx15Upscalers.ConvertAll(u=>u.name+" ("+u.id+")"))}, {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsMemorySize} MB, {SystemInfo.graphicsDeviceType}");
        }
        void Gfx15PlayDispose(){
            if(!gfx15On)return;
            Zoom132Dispose();
            gfx15On=false;
            gfx15Restore?.Invoke();gfx15Restore=null;
            Neighborhood.gfx15CarShade=60;
            Neighborhood.gfx15Thin=4;Neighborhood.gfx15Reach=Neighborhood.gfx15Leaf=Neighborhood.gfx15Far=Neighborhood.gfx15Near=1;Neighborhood.gfx15NearLead=0;
            if(gfx15Volume!=null)Destroy(gfx15Volume.gameObject);
        }
        string Gfx15Line()=>FormattableString.Invariant($"preset {Gfx15Presets[gfx15.preset]}, upscaler {Gfx15UpscalerName()} {Gfx15Modes[gfx15.mode]}, gi {gfx15.gi}, reflections {gfx15.reflect}, shadows {gfx15.shadow}, AA {Gfx15AA[gfx15.aa]}, plants {gfx15.plants}");

        // The card's memory and family, no benchmark: a wrong guess is one click away from right.
        static int Gfx15Guess(){
            string card=SystemInfo.graphicsDeviceName.ToLowerInvariant();int memory=SystemInfo.graphicsMemorySize;
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Metal)return 1;
            bool shared=card.Contains("intel")&&!card.Contains("arc")||card.Contains("radeon(tm) graphics")||card.Contains("vega");
            if(shared||memory<5500)return 0;
            return memory<9500?1:2;
        }
        internal static void Gfx15Preset(Gfx15Options o,int preset){
            o.preset=preset;o.trees=preset+1;
            o.blur=preset==0?0:preset==1?2:1;
            o.mode=preset==0?4:1;
            o.gi=preset<2?1:2;                                      // never off by itself: the shade is still black without it
            o.reflect=preset<1?0:preset<3?1:2;
            o.shadow=preset;
            o.ao=preset==0?0:1;                                     // GTAO is the player's own choice
            o.aa=preset==0?1:2;
            o.plants=preset==0?0:2;
            o.crowd=preset==0?.5f:preset==1?.8f:1;
        }
        static Gfx15Options Gfx15Read(){
            if(!PlayerPrefs.HasKey(Gfx15Save))return null;
            try{return JsonUtility.FromJson<Gfx15Options>(PlayerPrefs.GetString(Gfx15Save));}
            catch(Exception e){Debug.LogWarning("AMHERST gfx: options unreadable, starting fresh: "+e.Message);return null;}
        }
        void Gfx15Choose(){
            gfx15=new Gfx15Options();
            Gfx15Preset(gfx15,Gfx15Guess());
            string word=Gfx15Word("-gfx"),single=Gfx15Word("-gfxSet");
            gfx15Pinned=Valley.Testing||word!=null||single!=null;
            if(!gfx15Pinned){
                var read=Gfx15Read();
                if(read!=null){
                    int savedBlur129=Mathf.Clamp(read.blur,0,2);
                    gfx15=read;
                    if(read.preset>=0&&read.preset<4)Gfx15Preset(gfx15,read.preset);
                    gfx15.blur=savedBlur129;
                }
            }
            if(word!=null){
                int at=Array.FindIndex(Gfx15Presets,p=>string.Equals(p,word,StringComparison.OrdinalIgnoreCase));
                if(at>=0&&at<4)Gfx15Preset(gfx15,at);else Debug.LogWarning("AMHERST gfx: no preset "+word);
            }
            if(single!=null)foreach(var item in single.Split(',')){
                var kv=item.Split('=');if(kv.Length!=2)continue;
                if(kv[0]=="upscaler")gfx15.upscaler=kv[1];
                else if(float.TryParse(kv[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float v))Gfx15Key(kv[0],v);
            }
            gfx15.preset=Mathf.Clamp(gfx15.preset,0,4);gfx15.mode=Mathf.Clamp(gfx15.mode,0,5);
            gfx15.ao=gfx15.ao<0?gfx15.shadow>0?1:0:Mathf.Min(gfx15.ao,2);
            gfx15.gi=Mathf.Clamp(gfx15.gi,0,2);gfx15.reflect=Mathf.Clamp(gfx15.reflect,0,2);gfx15.shadow=Mathf.Clamp(gfx15.shadow,0,3);
            gfx15.sync=Mathf.Clamp(gfx15.sync,0,2);gfx15.aa=Mathf.Clamp(gfx15.aa,0,3);gfx15.plants=Mathf.Clamp(gfx15.plants,0,2);gfx15.sharp=Mathf.Clamp01(gfx15.sharp);
            gfx15.fov=Mathf.Clamp(gfx15.fov,-10,20);gfx15.crowd=Mathf.Clamp(gfx15.crowd,.35f,1);
        }
        void Gfx15Store(){
            if(gfx15Pinned)return;
            PlayerPrefs.SetString(Gfx15Save,JsonUtility.ToJson(gfx15));PlayerPrefs.Save();
        }

        // The shadows option is Unity's quality level: Low, Medium, High or Ultra, each with its own URP asset (Assets/Editor/Town/UrpSetup.cs).
        // Unity's manual: change it at the start or in a menu, because the renderer is made anew.
        void Gfx15Level(int level){
            if(QualitySettings.GetQualityLevel()==level)return;
            gfx15Restore();
            int sync=QualitySettings.vSyncCount;            // the pace of the screen is not part of a level
            QualitySettings.SetQualityLevel(level,true);
            QualitySettings.vSyncCount=sync;
            Gfx15TakeAsset();
        }
        // Everything takes effect with the next frame; nothing here needs a restart.
        void Gfx15Apply(){
            if(!gfx15On)return;
            var o=gfx15;
            Gfx15Level(o.shadow);
            bounceLight.enabled.Override(o.gi>0);
            bounceLight.ApplyPreset(o.gi==2?SurfaceCacheGIVolumeOverride.PresetQuality.Medium:SurfaceCacheGIVolumeOverride.PresetQuality.Low);
            // With the volume off and the feature still active, URP hands every surface a black light map (SurfaceCacheZeroGIPass).
            // With the feature off as well, the ordinary sky light fills the shade.
            foreach(var part in gfx15Asset.rendererDataList)if(part!=null)foreach(var feature in part.rendererFeatures)
                if(feature is SurfaceCacheGIRendererFeature)feature.SetActive(bounceLight.enabled.value);
            // The depth of everything solid is drawn first in any case, for contact shade and bounced light. With depth priming only
            // the front surface is lit then: leaves lie in many layers, and each layer looked up the bounced light.
            if(gfx15Asset.scriptableRenderer is UniversalRenderer drawer)drawer.depthPrimingMode=DepthPrimingMode.Auto;
            RenderSettings.ambientIntensity=1;DynamicGI.UpdateEnvironment();
            bounceLight.volumeDistanceFallback.Override(true);
            // Unity stores bounced light in at most 65536 places. A drive through woods at 30 pictures a second filled them all, and shaded trunks,
            // grass and ground without a place went black for a moment. Unity's manual (urp/surface-cache-gi-troubleshoot) says: a lower resolution
            // and a higher defrag count. The fifth cascade keeps the smallest cell at 1 m, as with 32 cells in four cascades.
            bounceLight.volumeSize.Override(256);bounceLight.volumeResolution.Override(16);bounceLight.volumeCascadeCount.Override(o.gi==2?5:4);
            bounceLight.lightTransportDefragCount.Override(32);
            gfx15Mirror.mode.Override(o.reflect==0?ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled:
                ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesAndTransparents);
            gfx15Mirror.maxRayLength.Override(o.reflect==2?90:60);
            // Keep the existing half-size trace. Give thin hits more tolerance and filter the gaps.
            gfx15Mirror.objectThickness.Override(.02f);
            gfx15Mirror.roughnessScale.Override(-1);
            Ao28Apply(o);
            if(!Valley.Has("-quality"))Valley.Quality=o.crowd;
            Neighborhood.gfx15Leaf=o.plants==0?3.5f:o.plants==1?1.6f:1;      // 2: trees change to simpler shapes at 70 % of the distance
            Neighborhood.gfx15Far=o.plants==0?.4f:1;
            Neighborhood.gfx15Thin=o.plants==0?2:o.plants==1?3:4;
            Neighborhood.gfx15CarShade=o.shadow==0?36:o.shadow==1?60:90;
            Neighborhood.gfx15Reach=o.plants==0?.6f:o.plants==1?.8f:1;
            // Pop-in (popin21): how much further the near forms of houses, kit pieces, props and parked cars are held, and the
            // head start (m) the near houses are asked for. Low is as it was; the card mostly waits (PERFORMANCE.md).
            Neighborhood.gfx15Near=o.preset==1?1.15f:o.preset==2?1.3f:o.preset==3?1.5f:1;
            Neighborhood.gfx15NearLead=o.preset==1?50:o.preset==2?70:o.preset==3?90:0;
            if(Valley.Has("-popinOff")){Neighborhood.gfx15Near=1;Neighborhood.gfx15NearLead=0;}   // the old reach, for side-by-side runs
            town.Pace17Trees(o.trees>0?o.trees-1:o.preset<4?o.preset:Gfx15Guess());
            Gfx15Size();
            Gfx15Upscale();
            Gfx15Pace();
        }
        // The size of the picture, in the shape of the screen. A Mac draws every pixel of a Retina
        // desktop otherwise, up to four times 1080p.
        internal static readonly int[] Gfx15Heights={720,1080,1440,0};
        internal static readonly string[] Gfx15SizeNames={"720p","1080p","1440p","Native"};
        int Gfx15SizeIndex()=>gfx15.size>=0?Mathf.Min(gfx15.size,3):SystemInfo.graphicsDeviceType==GraphicsDeviceType.Metal?1:3;
        void Gfx15Size(){
            if(testing&&!Valley.Has("-gfxScreen")||Application.isBatchMode||Application.isEditor)return;
            int wide=Display.main.systemWidth,high=Display.main.systemHeight,want=Gfx15Heights[Gfx15SizeIndex()];
            if(wide<=0||high<=0)return;
            if(want>0&&want<high){wide=Mathf.RoundToInt(wide*(float)want/high/2)*2;high=want;}
            if(gfx15.window==1){
                if(!Screen.fullScreen)return;          // the player drags a window to size
                high=Mathf.Min(high,Mathf.RoundToInt(Display.main.systemHeight*.75f));
                wide=Mathf.Min(wide,Mathf.RoundToInt(high*16f/9));
                Screen.SetResolution(wide,high,FullScreenMode.Windowed);
                return;
            }
            // Unity starts in the window of the last run. The choice in our own menu counts.
            if(Screen.width==wide&&Screen.height==high&&Screen.fullScreenMode==FullScreenMode.FullScreenWindow)return;
            Screen.SetResolution(wide,high,FullScreenMode.FullScreenWindow);
            Debug.Log($"AMHERST gfx screen {wide}x{high} of {Display.main.systemWidth}x{Display.main.systemHeight}");
        }
        // The screen's pace. Test harnesses keep their own.
        void Gfx15Pace(){
            if(testing&&!Valley.Has("-gfxPace"))return;
            paceDisplay=gfx15.sync==1;
            if(paceDisplay)lastSync=0;else QualitySettings.vSyncCount=gfx15.sync==2?1:0;
            Application.targetFrameRate=gfx15.sync==0&&gfx15.limit>0?gfx15.limit:-1;
            governorOff=Valley.Has("-quality");
        }
        partial void PlayCamera(float dt,int view,ref Vector3 eye,ref Vector3 aim,ref float fov,ref bool handled){
            if(gfx15On&&view<=3&&Mathf.Abs(gfx15.fov)>=.5f){
                fov=Mathf.Clamp(fov+gfx15.fov,30,110);handled=true;
            }
            if(returningTalk32)ReturnTalk32(dt,ref eye,ref aim,ref fov,ref handled);
        }
        void Gfx15PlayLate(float dt){
            if(introShotIndex>=0||returningTalk32)FrameTalk32(dt);
            if(!gfx15On)return;
            if(Valley.Quality>gfx15.crowd&&!Valley.Has("-quality"))Valley.Quality=gfx15.crowd;
            if(gfx15Pipeline!=RenderPipelineManager.currentPipeline){Gfx15BindPipeline();Gfx15Upscale();}
        }
        void FocusTalk32(float distance,float weight){
            if(!focusTalk32)return;
            int quality=gfx15.preset==4?gfx15.shadow:gfx15.preset;
            focusTalk32.active=weight>0&&quality>=1;
            if(!focusTalk32.active)return;
            focusTalk32.focusDistance.Override(distance);
            // Scale the pupil, since changing volume weight would also fade reflections and AO.
            focusTalk32.aperture.Override(4/weight);
        }
        int blur129Frame=-2,blur129Traveler;
        Vector3 blur129Eye;
        Quaternion blur129Turn;
        float blur129Fov;
        bool blur129Stopped,blur129Walking;

        // The combined URP pass doubles UV velocity before spreading samples over one shutter.
        static float Blur129Exposure(int level,bool foot,float pace,float degreesPerSecond){
            if(level==0)return 0;
            float grow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(12,38,Mathf.Abs(pace)));
            float seconds=foot?.010f:.004f*grow;
            // Camera and object motion share a single multiplier. Close the shutter on a pan.
            float pan=Mathf.InverseLerp(foot?1:4,foot?4:24,degreesPerSecond);
            return seconds*(level==2?.5f:1f)*Mathf.SmoothStep(1,0,pan);
        }

        void Blur129Frame(float dt){
            if(!gfx15On)return;
            int frame=Time.frameCount;
            float elapsed=Time.unscaledDeltaTime;
            lens.transform.GetPositionAndRotation(out var eye,out var turn);
            var q=turn*Quaternion.Inverse(blur129Turn);
            float angle=2*Mathf.Rad2Deg*Mathf.Asin(Mathf.Clamp01(Mathf.Sqrt(q.x*q.x+q.y*q.y+q.z*q.z)));
            bool stopped=dt<=0||Time.timeScale==0;
#if AMHERST_TESTS
            // Use the same rigid test poses that the probe projects at the pixel centers.
            if(blur129Vectors&&town.car10Feed?.Count==1)Neighborhood.Motion18Give(town.car10Feed[0].pose,default);
#endif
            // The first new skinned pose still has a pre-cut buffer on the following frame.
            bool sceneCut=frame-cine134CutFrame<=1;
            bool cut=sceneCut||blur129Frame!=frame-1||blur129Traveler!=traveler||blur129Walking!=walking||
                blur129Stopped!=stopped||elapsed>.2f||angle>35||Mathf.Abs(blur129Fov-lens.fieldOfView)>8||
                (eye-blur129Eye).sqrMagnitude>Mathf.Max(16,elapsed*elapsed*14400);
            // URP passes this camera reset to the temporal upscaler.
            if(cut&&!lensData.resetHistory)CutHistory();
            Blur129.cut=cut||lensData.resetHistory||stopped;
            blur129Frame=frame;blur129Eye=eye;blur129Turn=turn;blur129Fov=lens.fieldOfView;
            blur129Traveler=traveler;blur129Walking=walking;blur129Stopped=stopped;
            bool zoom132=Zoom132Frame();
            float exposure=Blur129.cut||elapsed<=0||page!=0||active72||zoom132?0:Blur129Exposure(gfx15.blur,walking,speed,angle/elapsed);
            Blur129.blur130Shutter=exposure;
            gfx15Blur.active=exposure>0;
            gfx15Blur.intensity.value=exposure>0?Mathf.Clamp01(.5f*exposure/elapsed):0;
            gfx15Blur.quality.value=gfx15.blur==2?MotionBlurQuality.Low:MotionBlurQuality.Medium;
        }
    }
    public sealed partial class Homecoming
    {
        // Townsfolk past the rigged ones are drawn one by one: with last frame's pose they leave no trail behind them.
        sealed partial class Folk{
            internal Matrix4x4 gfx15Was;
            internal int gfx15Frame=-9,blur129Tier,blur129Id;
            internal int smear203Rig,smear203Pose;
            internal bool smear203First;
        }
        static Neighborhood.Car10Pose Gfx15Step(Folk f,Matrix4x4 now,int tier,bool valid,int frame,out int previousPose){
            bool same=valid&&!Blur129.cut&&f.gfx15Frame==Time.frameCount-1&&f.blur129Tier==tier&&f.blur129Id==f.id&&
                f.smear203Rig==f.rig&&(f.gfx15Was.GetPosition()-now.GetPosition()).sqrMagnitude<1;
            previousPose=same?f.smear203Pose:frame;
            f.smear203Pose=frame;f.smear203Rig=f.rig;f.smear203First=!same;
            var was=same?f.gfx15Was:now;
            f.gfx15Was=now;f.gfx15Frame=Time.frameCount;f.blur129Id=f.id;f.blur129Tier=tier;
            return new Neighborhood.Car10Pose{objectToWorld=now,prevObjectToWorld=was};
        }
    }
    public sealed partial class Neighborhood
    {
        // Share of the grass clumps drawn (of four) and how far, for the vegetation option (Grass9.cs).
        internal static int gfx15Thin=4;
        internal static float gfx15Reach=1;
        internal static float gfx15CarShade=60;
        // Squared distance to a tree counts this many times when its level of detail is picked (GatherGrove).
        internal static float gfx15Leaf=1;
        // Share of the squared range the valley forest is drawn to (DrawForest).
        internal static float gfx15Far=1;
        // Reach of the near forms (popin21), and the head start in metres for asking the near house meshes.
        internal static float gfx15Near=1,gfx15NearLead=0;
    }
}
