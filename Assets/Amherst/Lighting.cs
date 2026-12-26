using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The camera, the one directional light and the volume profile, with URP's own parts. DayCycle.cs sets their values.
// -nobounce leaves the bounced light (Surface Cache) out, -nomirrors the reflections of what is on screen.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        Light sun;
        UniversalAdditionalCameraData lensData;
        SurfaceCacheGIVolumeOverride bounceLight;
        ColorAdjustments grading;
        WhiteBalance whiteBalance;
        ShadowsMidtonesHighlights shade;
        void SetLighting(){
            var cameraObject=new GameObject("Chase camera");
            cameraObject.tag="MainCamera";lens=cameraObject.AddComponent<Camera>();
            lens.nearClipPlane=.11f;lens.farClipPlane=7000;lens.allowHDR=true;lens.clearFlags=CameraClearFlags.Skybox;
            cameraObject.AddComponent<AudioListener>();
            lensData=lens.GetUniversalAdditionalCameraData();
            lensData.renderPostProcessing=true;lensData.renderShadows=true;lensData.volumeLayerMask=1;
            // Cars and people are drawn without motion vectors, so temporal smoothing would leave trails behind them.
            lensData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;lensData.antialiasingQuality=AntialiasingQuality.High;
            var lightObject=new GameObject("Autumn sun");
            sun=lightObject.AddComponent<Light>();sun.type=LightType.Directional;
            sun.useColorTemperature=false;sun.shadows=LightShadows.Soft;sun.shadowStrength=1;
            RenderSettings.sun=sun;
            var volume=gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=100;
            var profile=volume.profile;
            bounceLight=profile.Add<SurfaceCacheGIVolumeOverride>();
            bounceLight.enabled.Override(!Valley.Off("bounce"));bounceLight.ApplyPreset(SurfaceCacheGIVolumeOverride.PresetQuality.Medium);
            bounceLight.volumeSize.Override(512);bounceLight.volumeCascadeCount.Override(6);bounceLight.volumeDistanceFallback.Override(true);
            bounceLight.lightTransportRenderingLayerMask.Override(~Town.TownLight.CrownLayer);
            // Light goes on from walls that are off screen too: an alley is lit by its other wall.
            bounceLight.lightTransportBouncePatchAllocation.Override(true);
            // Measuring only: "-giTune noalloc,near,single" switches off one costly part each.
            var tune=","+LineWord("-giTune")+",";
            if(tune.Contains(",noalloc,"))bounceLight.lightTransportBouncePatchAllocation.Override(false);
            if(tune.Contains(",near,")){bounceLight.volumeSize.Override(128);bounceLight.volumeCascadeCount.Override(4);}
            if(tune.Contains(",single,"))bounceLight.lightTransportMultiBounce.Override(false);
            if(tune.Contains(",nofar,"))bounceLight.volumeDistanceFallback.Override(false);
            var mirrors=profile.Add<ScreenSpaceReflectionVolumeSettings>();Town.TownLight.Mirrors(mirrors);
            if(Valley.Off("mirrors"))mirrors.mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled);
            else if(!Valley.Off("townglass"))mirrors.mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesAndTransparents);
            // URP has no eye adaptation, and an eye opens in deep shade. DayCycle.cs sets how much by the hour.
            shade=profile.Add<ShadowsMidtonesHighlights>();shade.shadowsStart.Override(0);shade.shadowsEnd.Override(.05f);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            whiteBalance=profile.Add<WhiteBalance>();grading=profile.Add<ColorAdjustments>();
            var bloom=profile.Add<Bloom>();bloom.intensity.Override(.14f);bloom.scatter.Override(.62f);bloom.threshold.Override(1.1f);
            profile.Add<Vignette>().intensity.Override(.12f);
            InitWeather();
            RigHooks();
            LightingPreset();
        }
        void LightingPreset(){
            // DayCycle.cs answers this. It fails only when the sky is missing, and then the sun alone stays.
            if(PresetTaken())return;
            sun.transform.rotation=Quaternion.Euler(48,65,0);sun.color=Color.white;sun.intensity=1.2f;
            Shader.SetGlobalFloat(Town.TownLight.NitsId,1);
            PresetHooks();
        }
        // Lamps are given in candela. URP's Lit leaves out the 1/pi, and like the sun they are divided by what shows as white.
        internal static float LampLight(float candela)=>candela/Mathf.PI/Mathf.Max(1,Shader.GetGlobalFloat(Town.TownLight.NitsId));
        // A hard cut: forget what the last frames looked like.
        void CutHistory(){if(lensData)lensData.resetHistory=true;}
        static string LineWord(string flag){
            var line=Environment.GetCommandLineArgs();int at=Array.IndexOf(line,flag);
            return at>=0&&at+1<line.Length?line[at+1]:null;
        }
    }
}
