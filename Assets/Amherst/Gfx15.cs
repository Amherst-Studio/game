using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Graphics options: presets, the parts they switch, saving, the first choice by graphics card.
//   -gfx low|medium|high|ultra    a preset for one run (nothing is saved)
//   -gfxSet upscaler=unity.stp,mode=2,gi=1    single options on top of it
//   -gfxTune key=v,key=v          any number of the look (Gfx15Look.cs) for one run
//   -nogfx15                      the game as it was before
// Gfx15Upscale.cs holds the upscalers, Gfx15Look.cs the light and
// colour, Gfx15Menu.cs the page in the pause menu, Gfx15Bench.cs the measuring.
namespace Amherst
{
    [Serializable] sealed class Gfx15Options
    {
        public int preset=2;            // 0 low .. 3 ultra, 4 own mix
        public string upscaler="";      // id of Gfx15Upscalers, "" uses automatic spatial filtering
        public int mode=2;              // 0 off, 1 native AA, 2 quality, 3 balanced, 4 performance, 5 ultra performance
        public int aa=2;
        public int size=-1;             // picture height: index into Gfx15Heights, -1 chosen by computer
        public int gi=1,reflect=1,shadow=2,plants=2;
        public float crowd=1;           // most traffic, people and small detail (Valley.Quality), set by the preset
        public float sharp=.45f,fov;
        public int trees;               // tree detail: the last preset chosen plus one, 0 not yet known
        public int sync=1,limit;        // sync: 0 off, 1 the game's own pacing, 2 every refresh. limit: frames per second, 0 none
        public Gfx15Options Copy()=>(Gfx15Options)MemberwiseClone();
    }
    static class G15
    {
        static readonly Dictionary<string,float> set=new Dictionary<string,float>();
        public static float Get(string key,float standard)=>set.Count>0&&set.TryGetValue(key,out float v)?v:standard;
        public static float Set(string key,float v){float old=Get(key,float.NaN);if(float.IsNaN(v))set.Remove(key);else set[key]=v;return old;}
        public static void Read(string list){
            if(string.IsNullOrEmpty(list))return;
            foreach(var item in list.Split(',')){
                var pair=item.Split('=');
                if(pair.Length==2&&float.TryParse(pair[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float v))set[pair[0].Trim()]=v;
            }
        }
    }
    public sealed partial class Homecoming
    {
        static string Gfx15Word(string flag){
            var line=Environment.GetCommandLineArgs();
            int at=Array.FindIndex(line,a=>string.Equals(a,flag,StringComparison.OrdinalIgnoreCase));
            return at>=0&&at+1<line.Length?line[at+1]:null;
        }

        // Changes one thing by name and returns what it was. Used by the bench and by -gfxTune.
        float Gfx15Key(string key,float v){
            float old;
            int Turn(ref int part,int to){int was=part;part=to;Gfx15Apply();return was;}
            switch(key){
                case "size":return Turn(ref gfx15.size,Mathf.Clamp((int)v,-1,3));
                case "mode":return Turn(ref gfx15.mode,Mathf.Clamp((int)v,0,5));
                case "gi":return Turn(ref gfx15.gi,Mathf.Clamp((int)v,0,2));
                case "reflect":return Turn(ref gfx15.reflect,Mathf.Clamp((int)v,0,2));
                case "shadows":return Turn(ref gfx15.shadow,Mathf.Clamp((int)v,0,3));
                case "plants":return Turn(ref gfx15.plants,Mathf.Clamp((int)v,0,2));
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
                case "look":old=gfx15Look?1:0;gfx15Look=v>.5f;Gfx15Apply();return old;
                case "bloom":{
                    var profile=GetComponent<Volume>().profile;
                    if(!profile.TryGet<Bloom>(out var bloom))return 0;
                    old=bloom.active?1:0;
                    bloom.active=gfx15BloomOn=v>.5f;
                    if(gfx15Bloom)gfx15Bloom.active=gfx15Look&&gfx15BloomOn;
                    return old;}
                case "shadow":old=sun.shadows==LightShadows.None?0:1;sun.shadows=v>.5f?LightShadows.Soft:LightShadows.None;return old;
                case "trees":old=town.testHideTrees?0:1;town.testHideTrees=v<.5f;return old;
                case "distance":old=town.testHideDistance?0:1;town.testHideDistance=v<.5f;return old;
                case "aa":
                case "taa":return Turn(ref gfx15.aa,Mathf.Clamp((int)v,0,Gfx15AA.Length-1));
                case "quality":old=Valley.Quality;Valley.Quality=v;return old;
            }
            // Any number of the look: @name.
            if(key.StartsWith("@",StringComparison.Ordinal)){old=G15.Set(key.Substring(1),v);Gfx15Apply();return old;}
            Debug.LogWarning("AMHERST gfx: no key "+key);
            return v;
        }

        const string Gfx15Save="amherst.gfx15.v1";
        internal static readonly string[] Gfx15Presets={"Low","Medium","High","Ultra","Custom"};
        Gfx15Options gfx15=new Gfx15Options();
        bool gfx15On,gfx15Pinned;       // pinned: from the command line, not to be saved
        Volume gfx15Volume;
        ScreenSpaceReflectionVolumeSettings gfx15Mirror;
        Bloom gfx15Bloom;
        DepthOfField gfx15Focus;
        ColorAdjustments gfx15Grade;
        ShadowsMidtonesHighlights gfx15Shade;

        void Gfx15PlayStart(){
            if(Valley.Headless||Valley.Off("gfx15")||lens==null)return;
            G15.Read(Gfx15Word("-gfxTune"));
            gfx15Asset=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(!gfx15Asset||!lensData)return;
            Gfx15FindUpscalers();
            Gfx15Choose();
            var go=new GameObject("Graphics options");go.transform.SetParent(transform,false);
            gfx15Volume=go.AddComponent<Volume>();gfx15Volume.isGlobal=true;gfx15Volume.priority=200;
            var profile=gfx15Volume.profile;
            gfx15Mirror=profile.Add<ScreenSpaceReflectionVolumeSettings>();
            Town.TownLight.Mirrors(gfx15Mirror);
            gfx15Bloom=profile.Add<Bloom>();
            gfx15Focus=profile.Add<DepthOfField>();
            gfx15Grade=profile.Add<ColorAdjustments>();
            gfx15Shade=profile.Add<ShadowsMidtonesHighlights>();
            gfx15On=true;
            Gfx15LookStart();
            Gfx15Apply();
            Debug.Log($"AMHERST gfx ready: {Gfx15Line()}, upscalers {string.Join(", ",gfx15Upscalers.ConvertAll(u=>u.name+" ("+u.id+")"))}, {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsMemorySize} MB, {SystemInfo.graphicsDeviceType}");
        }
        void Gfx15PlayDispose(){
            if(!gfx15On)return;
            gfx15On=false;
            gfx15Restore?.Invoke();gfx15Restore=null;
            Neighborhood.gfx15Thin=4;Neighborhood.gfx15Reach=Neighborhood.gfx15Leaf=Neighborhood.gfx15Far=1;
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
            o.mode=preset==0?4:1;
            o.gi=preset<2?1:2;                                      // never off by itself: the shade is still black without it
            o.reflect=preset<1?0:preset<3?1:2;
            o.shadow=preset;
            o.aa=preset==0?1:2;
            o.plants=preset==0?0:2;
            o.crowd=preset==0?.5f:preset==1?.8f:1;
        }
        void Gfx15Choose(){
            gfx15=new Gfx15Options();
            Gfx15Preset(gfx15,Gfx15Guess());
            string word=Gfx15Word("-gfx"),single=Gfx15Word("-gfxSet");
            gfx15Pinned=Valley.Testing||word!=null||single!=null;
            if(!gfx15Pinned&&PlayerPrefs.HasKey(Gfx15Save)){
                try{
                    var read=JsonUtility.FromJson<Gfx15Options>(PlayerPrefs.GetString(Gfx15Save));
                    if(read!=null){gfx15=read;if(read.preset>=0&&read.preset<4)Gfx15Preset(gfx15,read.preset);}
                }catch(Exception e){Debug.LogWarning("AMHERST gfx: options unreadable, starting fresh: "+e.Message);}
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
            gfx15.gi=Mathf.Clamp(gfx15.gi,0,2);gfx15.reflect=Mathf.Clamp(gfx15.reflect,0,2);gfx15.shadow=Mathf.Clamp(gfx15.shadow,0,3);
            gfx15.sync=Mathf.Clamp(gfx15.sync,0,2);gfx15.aa=Mathf.Clamp(gfx15.aa,0,3);gfx15.plants=Mathf.Clamp(gfx15.plants,0,2);gfx15.sharp=Mathf.Clamp01(gfx15.sharp);
            gfx15.fov=Mathf.Clamp(gfx15.fov,-10,20);gfx15.crowd=Mathf.Clamp(gfx15.crowd,.35f,1);
        }
        void Gfx15Store(){
            if(gfx15Pinned)return;
            PlayerPrefs.SetString(Gfx15Save,JsonUtility.ToJson(gfx15));PlayerPrefs.Save();
        }

        static readonly int[] Gfx15ShadowSize={1024,2048,4096,4096};
        static readonly float[] Gfx15ShadowFar={80,118,165,230};
        // Everything takes effect with the next frame; nothing here needs a restart.
        void Gfx15Apply(){
            if(!gfx15On)return;
            var o=gfx15;
            bounceLight.enabled.Override(!Valley.Off("bounce")&&o.gi>0);
            bounceLight.ApplyPreset(o.gi==2?SurfaceCacheGIVolumeOverride.PresetQuality.Medium:SurfaceCacheGIVolumeOverride.PresetQuality.Low);
            // With the volume off and the feature still active, URP hands every surface a black light map (SurfaceCacheZeroGIPass).
            // With the feature off as well, the ordinary sky light fills the shade.
            bool shade18=New18.On(New18.Shade);
            foreach(var part in gfx15Asset.rendererDataList)if(part!=null)foreach(var feature in part.rendererFeatures)
                if(feature is SurfaceCacheGIRendererFeature)feature.SetActive(!shade18||bounceLight.enabled.value);
            // The depth of everything solid is drawn first in any case, for contact shade and bounced light. With depth priming only
            // the front surface is lit then: leaves lie in many layers, and each layer looked up the bounced light.
            if(gfx15Asset.scriptableRenderer is UniversalRenderer drawer)drawer.depthPrimingMode=G15.Get("priming",1)>.5f?DepthPrimingMode.Auto:DepthPrimingMode.Disabled;
            RenderSettings.ambientIntensity=o.gi>0?1:G15.Get("ambient",shade18?1:2.2f);DynamicGI.UpdateEnvironment();
            bounceLight.volumeDistanceFallback.Override(G15.Get("giFar",1)>0);
            bounceLight.volumeSize.Override(G15.Get("giSize",256));bounceLight.volumeCascadeCount.Override((int)G15.Get("giCascades",4));
            // Unity's manual (surface-cache-gi/troubleshoot) on black patches while the camera moves fast: raise the defrag count. At the preset's 2 to 4, a
            // drive through town left walls, kerbs and people black; at 16 they are lit. giFree=0 is the preset's own value.
            float dial=G15.Get("giFree",16);if(dial>0)bounceLight.lightTransportDefragCount.Override((int)dial);
            dial=G15.Get("giWarm",0);if(dial>0)bounceLight.lightTransportWarmupSampleMultiplier.Override((int)dial);
            dial=G15.Get("giSmooth",0);if(dial>0)bounceLight.patchFilteringTemporalSmoothing.Override(dial);
            dial=G15.Get("giSpread",0);if(dial>0)bounceLight.patchFilteringSpatialEnabled.Override(true);
            dial=G15.Get("giLook",0);if(dial>0)bounceLight.screenFilteringLookupSampleCount.Override((int)dial);
            dial=G15.Get("giClean",0);if(dial>0)bounceLight.screenFilteringDenoisingPassCount.Override((int)dial);
            dial=G15.Get("giRays",0);if(dial>0)bounceLight.lightTransportSampleCount.Override((int)dial);
            dial=G15.Get("giGrid",0);if(dial>0)bounceLight.volumeResolution.Override((int)dial);
            gfx15Mirror.mode.Override(o.reflect==0||Valley.Off("mirrors")?ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled:
                Valley.Off("townglass")?ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesOnly:
                ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesAndTransparents);
            gfx15Mirror.maxRayLength.Override(o.reflect==2?90:60);
            gfx15Asset.shadowDistance=G15.Get("shadowFar",Gfx15ShadowFar[o.shadow]);
            gfx15Asset.mainLightShadowmapResolution=Gfx15ShadowSize[o.shadow];
            gfx15Asset.shadowCascadeCount=(int)G15.Get("cascades",o.shadow==0?2:4);
            gfx15Asset.cascade2Split=.22f;
            gfx15Asset.cascade4Split=o.shadow<2?new Vector3(.062f,.165f,.42f):new Vector3(.045f,.13f,.38f);
            if(!Valley.Has("-quality"))Valley.Quality=o.crowd;
            Neighborhood.gfx15Leaf=(o.plants==0?3.5f:o.plants==1?1.6f:1)*G15.Get("leafNear",1);      // 2: trees change to simpler shapes at 70 % of the distance
            Neighborhood.gfx15Far=o.plants==0?.4f:1;
            Neighborhood.gfx15Thin=o.plants==0?2:o.plants==1?3:4;
            Neighborhood.gfx15Reach=o.plants==0?.6f:o.plants==1?.8f:1;
            town.Pace17Trees(o.trees>0?o.trees-1:o.preset<4?o.preset:Gfx15Guess());
            Gfx15LookApply();
            Gfx15Size();
            Gfx15Upscale();
            Gfx15Pace();
        }
        // The size of the picture, in the shape of the screen. A Mac draws every pixel of a Retina
        // desktop otherwise, up to four times 1080p.
        internal static readonly int[] Gfx15Heights={720,1080,1440,0};
        internal static readonly string[] Gfx15SizeNames={"720p","1080p","1440p","Full screen"};
        int Gfx15SizeIndex()=>gfx15.size>=0?Mathf.Min(gfx15.size,3):SystemInfo.graphicsDeviceType==GraphicsDeviceType.Metal?1:3;
        void Gfx15Size(){
            if(testing&&!Valley.Has("-gfxScreen")||Application.isBatchMode||Application.isEditor)return;
            int wide=Display.main.systemWidth,high=Display.main.systemHeight,want=Gfx15Heights[Gfx15SizeIndex()];
            if(wide<=0||high<=0)return;
            if(want>0&&want<high){wide=Mathf.RoundToInt(wide*(float)want/high/2)*2;high=want;}
            if(Screen.width==wide&&Screen.height==high||!Screen.fullScreen)return;
            Screen.SetResolution(wide,high,FullScreenMode.FullScreenWindow);
            Debug.Log($"AMHERST gfx screen {wide}x{high} of {Display.main.systemWidth}x{Display.main.systemHeight}");
        }
        // The screen's pace. Test harnesses keep their own.
        void Gfx15Pace(){
            if(testing&&!Valley.Has("-gfxPace"))return;
            paceDisplay=gfx15.sync==1;
            if(paceDisplay)lastSync=0;else QualitySettings.vSyncCount=gfx15.sync==2?1:0;
            Application.targetFrameRate=gfx15.sync==0&&gfx15.limit>0?gfx15.limit:-1;
            governorOff=Valley.Has("-quality")||Valley.Off("governor");
        }
        partial void PlayCamera(float dt,int view,ref Vector3 eye,ref Vector3 aim,ref float fov,ref bool handled){
            if(!gfx15On||view>3||Mathf.Abs(gfx15.fov)<.5f)return;
            fov=Mathf.Clamp(fov+gfx15.fov,30,110);handled=true;
        }
        void Gfx15PlayLate(float dt){
            if(!gfx15On)return;
            if(Valley.Quality>gfx15.crowd&&!Valley.Has("-quality"))Valley.Quality=gfx15.crowd;
            Gfx15LookFrame();
            if(gfx15Pipeline!=RenderPipelineManager.currentPipeline){Gfx15BindPipeline();Gfx15Upscale();}
        }
    }
    public sealed partial class Homecoming
    {
        // Townsfolk past the rigged ones are drawn one by one: with last frame's pose they leave no trail behind them.
        sealed partial class Folk{public Matrix4x4 gfx15Was;public int gfx15Frame=-9;}
        static Neighborhood.Car10Pose Gfx15Step(Folk f,Matrix4x4 now){
            var was=f.gfx15Frame==Time.frameCount-1&&((Vector3)(f.gfx15Was.GetColumn(3)-now.GetColumn(3))).sqrMagnitude<1?f.gfx15Was:now;
            f.gfx15Was=now;f.gfx15Frame=Time.frameCount;
            return new Neighborhood.Car10Pose{objectToWorld=now,prevObjectToWorld=was};
        }
    }
    public sealed partial class Neighborhood
    {
        // Share of the grass clumps drawn (of four) and how far, for the vegetation option (Grass9.cs).
        internal static int gfx15Thin=4;
        internal static float gfx15Reach=1;
        // Squared distance to a tree counts this many times when its level of detail is picked (GatherGrove).
        internal static float gfx15Leaf=1;
        // Share of the squared range the valley forest is drawn to (DrawForest).
        internal static float gfx15Far=1;
    }
}
