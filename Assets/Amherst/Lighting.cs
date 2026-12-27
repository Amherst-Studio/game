using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The camera, the one directional light and the volume profile, with URP's own parts. DayCycle.cs sets their values.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        Light sun;
        UniversalAdditionalCameraData lensData;
        SurfaceCacheGIVolumeOverride bounceLight;
        ColorAdjustments grading;                        // DayCycle.cs sets its exposure by the hour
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
            sun.useColorTemperature=true;sun.color=Color.white;sun.shadows=LightShadows.Soft;sun.shadowStrength=1;
            RenderSettings.sun=sun;
            var volume=gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=100;
            var profile=volume.profile;
            bounceLight=profile.Add<SurfaceCacheGIVolumeOverride>();
            bounceLight.enabled.Override(true);bounceLight.ApplyPreset(SurfaceCacheGIVolumeOverride.PresetQuality.Medium);
            bounceLight.volumeSize.Override(256);bounceLight.volumeCascadeCount.Override(4);bounceLight.volumeDistanceFallback.Override(true);
            bounceLight.lightTransportRenderingLayerMask.Override(~(Town.TownLight.CrownLayer|LitMesh.Out));
            // lightTransportBouncePatchAllocation stays off, as Unity ships it: it is meant for small interiors
            // and doubled the graphics time of the town. The graphics menu (Gfx15.cs) turns bounced light on or off.
            profile.Add<ScreenSpaceReflectionVolumeSettings>().mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesAndTransparents);
            // The picture of Unity's URP Terrain sample (its "PostProcess Profile"), value for value, without its colour curves.
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var tone=profile.Add<ShadowsMidtonesHighlights>();
            tone.shadows.Override(new Vector4(1,1,1,-.0254f));tone.highlights.Override(new Vector4(1,1,1,.037f));
            tone.shadowsEnd.Override(.28f);tone.highlightsStart.Override(.52f);
            var lift=profile.Add<LiftGammaGain>();lift.lift.Override(new Vector4(1,1,1,-.0123f));lift.gain.Override(new Vector4(1,1,1,.0911f));
            grading=profile.Add<ColorAdjustments>();grading.saturation.Override(20);
            var bloom=profile.Add<Bloom>();bloom.threshold.Override(2);bloom.intensity.Override(.53f);bloom.scatter.Override(.405f);
            bloom.tint.Override(new Color(1,.85490197f,.5882353f));
            var edge=profile.Add<Vignette>();edge.intensity.Override(.261f);edge.smoothness.Override(.632f);
            profile.Add<ChromaticAberration>().intensity.Override(.027f);
            InitWeather();Contact18.Begin(this);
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
