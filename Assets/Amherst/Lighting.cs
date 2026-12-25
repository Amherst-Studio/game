using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace Amherst
{
    public sealed partial class Homecoming
    {
        Light sun;
        // Use the fixed HDR sky for reflections. A moving HDRP probe caused
        // repeated flashes as its time-sliced cubemap refreshed along the road.
        Exposure cameraExposure;
        HDRISky sky;
        IndirectLightingController indirect;
        void SetLighting(){
            var cameraObject=new GameObject("Chase camera");
            cameraObject.tag="MainCamera";lens=cameraObject.AddComponent<Camera>();
            lens.nearClipPlane=.11f;lens.farClipPlane=7000;
            cameraObject.AddComponent<AudioListener>();
            var hd=cameraObject.AddComponent<HDAdditionalCameraData>();
            hd.antialiasing=HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            hd.taaSharpenStrength=.45f;
            hd.volumeLayerMask=1;
            var lightObject=new GameObject("Autumn sun");
            sun=lightObject.AddComponent<Light>();sun.type=LightType.Directional;
            var lamp=lightObject.AddComponent<HDAdditionalLightData>();
            // Four 1280px depth maps keep the full sun reach. At the pond
            // most shadow fragments are alpha-tested through several crowns.
            lamp.SetShadowResolution(1280);lamp.SetShadowResolutionOverride(true);
            sun.shadowStrength=1;sun.useColorTemperature=false;
            RenderSettings.sun=sun;
            sun.shadows=LightShadows.Soft;sun.lightUnit=LightUnit.Lux;
            var volume=gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=100;
            var profile=volume.profile;
            var world=profile.Add<VisualEnvironment>();
            world.skyType.Override((int)SkyType.HDRI);
            world.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            sky=profile.Add<HDRISky>();
            indirect=profile.Add<IndirectLightingController>();
            InitWeather();
            sky.rotation.Override(65);
            cameraExposure=profile.Add<Exposure>();
            cameraExposure.mode.Override(ExposureMode.Fixed);
            var tonemap=profile.Add<Tonemapping>();tonemap.mode.Override(TonemappingMode.ACES);
            var fog=atmosphere=profile.Add<Fog>();fog.enabled.Override(true);fog.enableVolumetricFog.Override(false);
            fog.baseHeight.Override(310);fog.maximumHeight.Override(650);fog.meanFreePath.Override(1910);
            fog.mipFogNear.Override(80);fog.mipFogFar.Override(1150);
            var blur=profile.Add<MotionBlur>();blur.intensity.Override(0);
            var shadows=profile.Add<HDShadowSettings>();shadows.maxShadowDistance.Override(108);
            shadows.cascadeShadowSplitCount.Override(4);
            shadows.cascadeShadowSplit2.Override(.43f);
            shadows.cascadeShadowSplit1.Override(.19f);
            shadows.cascadeShadowSplit0.Override(.07f);
            var ao=profile.Add<ScreenSpaceAmbientOcclusion>();ao.intensity.Override(1.22f);ao.radius.Override(.68f);
            var grade=grading=profile.Add<ColorAdjustments>();grade.saturation.Override(1);grade.contrast.Override(8);
            var vignette=profile.Add<Vignette>();vignette.intensity.Override(.153f);
            var bloom=profile.Add<Bloom>();bloom.intensity.Override(.09f);
            RigHooks();
            LightingPreset();
        }
        void LightingPreset(){
            if(PresetTaken())return;
            bool grey=weather>0,shower=weather==2,mist=weather==3;
            sky.hdriSky.Override(skies[grey?2:clearDay?1:0]);
            sun.transform.rotation=Quaternion.Euler(clearDay?48:27,clearDay?65:19,0);
            sun.color=grey?new Color(.87f,.927f,1):clearDay?new Color(1,.968f,.91f):new Color(1,.834f,.64f);
            sun.intensity=grey?(clearDay?3570:1760):clearDay?27400:13900;
            sun.shadowStrength=grey?.28f:1;
            cameraExposure.fixedExposure.Override(clearDay?12.1f:10.78f);
            sky.exposure.Override((clearDay?(grey?11.9f:12.93f):grey?10.51f:10.03f)+(grey?(shower?-.91f:-.63f):0));
            // Keep blue skylight in the shadows when taming the bright western sky.
            indirect.indirectDiffuseLightingMultiplier.Override(grey?1.13f:clearDay?1.32f:1.81f);
            indirect.reflectionLightingMultiplier.Override(grey?1.08f:clearDay?1.15f:1.39f);
            CabinSky();
            atmosphere.meanFreePath.Override(mist?113:shower?375:grey?1060:2260);
            atmosphere.mipFogNear.Override(mist?11:55);
            atmosphere.mipFogFar.Override(mist?132:shower?420:1150);
            grading.saturation.Override(shower?-10:mist?-13:clearDay?-7:-5);
            grading.contrast.Override(mist?1:grey?3:2);
            PresetHooks();
            if(town!=null)town.Sky(sky.hdriSky.value,clearDay,weather,-sun.transform.forward);
        }
    }
}
