using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Graphics options: presets, the parts they switch, saving, the first choice by graphics card.
//   -gfx low|medium|high|ultra    a preset for one run (nothing is saved)
//   -gfxSet upscaler=nvidia.dlss4,mode=2,gi=1    single options on top of it
//   -gfxTune key=v,key=v          any number of the look (Gfx15Look.cs) for one run
//   -nogfx15                      the game as it was before
// Gfx15Upscale.cs holds the upscalers, Gfx15FrameGen.cs the frame generation hook, Gfx15Look.cs the light and
// colour, Gfx15Menu.cs the page in the pause menu, Gfx15Bench.cs the measuring.
namespace Amherst
{
    [Serializable] sealed class Gfx15Options
    {
        public int preset=2;            // 0 low .. 3 ultra, 4 own mix
        public string upscaler="";      // id of Gfx15Upscalers, "" the best one this computer has
        public int mode=2;              // 0 off, 1 native AA, 2 quality, 3 balanced, 4 performance, 5 ultra performance
        public bool frameGen;
        public int gi=1,reflect=1,shadow=2,fog=1,plants=2;
        public float crowd=1;           // most traffic, people and small detail (Valley.Quality), set by the preset
        public float sharp=.45f,fov;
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
        const string Gfx15Save="amherst.gfx15.v1";
        internal static readonly string[] Gfx15Presets={"Low","Medium","High","Ultra","Custom"};
        Gfx15Options gfx15=new Gfx15Options();
        bool gfx15On,gfx15Pinned;       // pinned: from the command line, not to be saved
        Volume gfx15Volume;
        HDAdditionalCameraData gfx15Lens;
        GlobalIllumination gfx15Gi;ScreenSpaceReflection gfx15Mirror;HDShadowSettings gfx15Shadow;
        ScreenSpaceAmbientOcclusion gfx15Ao;Bloom gfx15Bloom;DepthOfField gfx15Focus;

        partial void PlayStart(){
            if(Valley.Off("gfx15")||lens==null)return;
            G15.Read(Gfx15Word("-gfxTune"));
            gfx15Lens=lens.GetComponent<HDAdditionalCameraData>();
            Gfx15FindUpscalers();
            Gfx15Choose();
            var go=new GameObject("Graphics options");go.transform.SetParent(transform,false);
            gfx15Volume=go.AddComponent<Volume>();gfx15Volume.isGlobal=true;gfx15Volume.priority=200;
            var profile=gfx15Volume.profile;
            gfx15Gi=profile.Add<GlobalIllumination>(true);
            gfx15Mirror=profile.Add<ScreenSpaceReflection>(true);
            gfx15Ao=profile.Add<ScreenSpaceAmbientOcclusion>(true);
            gfx15Bloom=profile.Add<Bloom>(true);
            gfx15Focus=profile.Add<DepthOfField>(true);gfx15Focus.focusMode.value=DepthOfFieldMode.Off;
            gfx15Shadow=profile.Add<HDShadowSettings>();
            gfx15On=true;
            Gfx15LookStart();
            Gfx15Apply();
            Debug.Log($"AMHERST gfx ready: {Gfx15Line()}, upscalers {string.Join(", ",gfx15Upscalers.ConvertAll(u=>u.name+" ("+u.id+")"))}, {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsMemorySize} MB, {SystemInfo.graphicsDeviceType}, frame generation {(Gfx15FrameGen.Ready?Gfx15FrameGen.Plugin.Name:"needs plugin")}");
        }
        partial void PlayDispose(){
            if(!gfx15On)return;
            gfx15On=false;
            Gfx15UpscaleEnd();
            Neighborhood.gfx15Thin=4;Neighborhood.gfx15Reach=Neighborhood.gfx15Leaf=Neighborhood.gfx15Far=1;
            if(gfx15Volume!=null)Destroy(gfx15Volume.gameObject);
        }
        string Gfx15Line()=>FormattableString.Invariant($"preset {Gfx15Presets[gfx15.preset]}, upscaler {Gfx15UpscalerName()} {Gfx15Modes[gfx15.mode]}, gi {gfx15.gi}, reflections {gfx15.reflect}, shadows {gfx15.shadow}, fog {gfx15.fog}, plants {gfx15.plants}");

        // The card's memory and family, no benchmark: a wrong guess is one click away from right.
        static int Gfx15Guess(){
            string card=SystemInfo.graphicsDeviceName.ToLowerInvariant();int memory=SystemInfo.graphicsMemorySize;
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Metal)return 1;
            bool shared=card.Contains("intel")&&!card.Contains("arc")||card.Contains("radeon(tm) graphics")||card.Contains("vega");
            if(shared||memory<5500)return 0;
            return memory<9500?1:2;
        }
        internal static void Gfx15Preset(Gfx15Options o,int preset){
            o.preset=preset;
            o.mode=preset==0?4:preset==3?1:2;
            o.gi=preset<2?0:preset-1;
            o.reflect=preset<1?0:preset<3?1:2;
            o.shadow=preset;
            o.fog=preset<1?0:preset<3?1:2;
            o.plants=Mathf.Min(preset,2);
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
                    if(read!=null)gfx15=read;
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
            gfx15.fog=Mathf.Clamp(gfx15.fog,0,2);gfx15.plants=Mathf.Clamp(gfx15.plants,0,2);gfx15.sharp=Mathf.Clamp01(gfx15.sharp);
            gfx15.fov=Mathf.Clamp(gfx15.fov,-10,20);gfx15.crowd=Mathf.Clamp(gfx15.crowd,.35f,1);
        }
        void Gfx15Store(){
            if(gfx15Pinned)return;
            PlayerPrefs.SetString(Gfx15Save,JsonUtility.ToJson(gfx15));PlayerPrefs.Save();
        }

        static readonly int[] Gfx15ShadowSize={1024,1280,2048,2048};
        static readonly float[] Gfx15ShadowFar={80,118,165,230};
        // Everything takes effect with the next frame; nothing here needs a restart.
        void Gfx15Apply(){
            if(!gfx15On)return;
            var o=gfx15;
            gfx15Gi.enable.value=o.gi>0;
            gfx15Gi.quality.value=o.gi>1?1:0;
            gfx15Gi.fullResolutionSS.value=o.gi>1;
            gfx15Gi.depthBufferThickness.value=G15.Get("giThick",.12f);
            gfx15Gi.rayMiss.value=RayMarchingFallbackHierarchy.Sky;   // the project has no reflection probes
            gfx15Mirror.enabled.value=o.reflect>0;
            gfx15Mirror.enabledTransparent.value=false;
            gfx15Mirror.usedAlgorithm.value=ScreenSpaceReflectionAlgorithm.PBRAccumulation;
            gfx15Mirror.quality.value=o.reflect>1?2:1;
            gfx15Mirror.minSmoothness=o.reflect>1?.35f:.5f;gfx15Mirror.smoothnessFadeStart=o.reflect>1?.5f:.65f;
            gfx15Mirror.depthBufferThickness.value=.02f;
            gfx15Ao.rayTracing.value=false;
            gfx15Ao.quality.value=o.preset==0?0:o.shadow>2?2:1;
            gfx15Ao.intensity.value=G15.Get("ao",1.9f);gfx15Ao.radius.value=G15.Get("aoRadius",1.9f);
            gfx15Ao.directLightingStrength.value=G15.Get("aoDirect",.22f);
            gfx15Bloom.quality.value=o.preset==0?0:1;
            gfx15Shadow.maxShadowDistance.Override(Gfx15ShadowFar[o.shadow]);
            gfx15Shadow.cascadeShadowSplit0.Override(o.shadow<2?.062f:.045f);
            gfx15Shadow.cascadeShadowSplit1.Override(o.shadow<2?.165f:.13f);
            gfx15Shadow.cascadeShadowSplit2.Override(o.shadow<2?.42f:.38f);
            var lamp=sun.GetComponent<HDAdditionalLightData>();
            lamp.SetShadowResolution(Gfx15ShadowSize[o.shadow]);
            gfx15Shadow.cascadeShadowSplitCount.Override(o.shadow==0?2:4);
            if(o.shadow==0)gfx15Shadow.cascadeShadowSplit0.Override(.22f);
            if(!Valley.Has("-quality"))Valley.Quality=o.crowd;
            Neighborhood.gfx15Leaf=o.plants==0?3.5f:o.plants==1?1.6f:1;
            Neighborhood.gfx15Far=o.plants==0?.4f:1;
            Neighborhood.gfx15Thin=o.plants==0?2:o.plants==1?3:4;
            Neighborhood.gfx15Reach=o.plants==0?.6f:o.plants==1?.8f:1;
            Gfx15LookApply();
            Gfx15Upscale();
            Gfx15Pace();
            if(!Gfx15FrameGen.Ready)o.frameGen=false;
        }
        // The screen's pace. Test harnesses keep their own.
        void Gfx15Pace(){
            if(testing&&!Valley.Has("-gfxPace"))return;
            paceDisplay=gfx15.sync==1;
            if(paceDisplay)lastSync=0;else QualitySettings.vSyncCount=gfx15.sync==2?1:0;
            Application.targetFrameRate=gfx15.sync==0&&gfx15.limit>0?gfx15.limit:-1;
            // The governor reads long frames as a slow computer: a chosen low limit is not one.
            governorOff=Valley.Has("-quality")||Valley.Off("governor")||gfx15.sync==0&&gfx15.limit>0&&gfx15.limit<58;
        }
        partial void PlayCamera(float dt,int view,ref Vector3 eye,ref Vector3 aim,ref float fov,ref bool handled){
            if(!gfx15On||view>3||Mathf.Abs(gfx15.fov)<.5f)return;
            fov=Mathf.Clamp(fov+gfx15.fov,30,110);handled=true;
        }
        partial void PlayLate(float dt){
            if(!gfx15On)return;
            if(Valley.Quality>gfx15.crowd&&!Valley.Has("-quality"))Valley.Quality=gfx15.crowd;
            Gfx15LookFrame();
            Gfx15FrameGen.Tick(gfx15.frameGen&&page==0,Valley.RealDt);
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
