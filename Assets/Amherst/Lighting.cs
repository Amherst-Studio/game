using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The camera and the light rig (LightRig.cs). DayCycle.cs moves the sun.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        Light sun;
        UniversalAdditionalCameraData lensData;
        SurfaceCacheGIVolumeOverride bounceLight;
        void SetLighting(){
            var cameraObject=new GameObject("Chase camera");
            cameraObject.tag="MainCamera";lens=cameraObject.AddComponent<Camera>();
            lens.nearClipPlane=.11f;lens.farClipPlane=7000;lens.allowHDR=true;lens.clearFlags=CameraClearFlags.Skybox;
            cameraObject.AddComponent<AudioListener>();
            lensData=lens.GetUniversalAdditionalCameraData();
            lensData.renderPostProcessing=true;lensData.renderShadows=true;
            if(!Valley.Headless){
                RenderPipelineManager.beginCameraRendering+=BindInteriorVolumes;
                destroyCancellationToken.Register(()=>RenderPipelineManager.beginCameraRendering-=BindInteriorVolumes);
            }
            // Cars and people are drawn without motion vectors, so temporal smoothing would leave trails behind them.
            lensData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;lensData.antialiasingQuality=AntialiasingQuality.High;
            rig=Instantiate(Resources.Load<LightRig>("TownLight/LightRig"),transform);
            sun=rig.Sun;
            // An instance of the profile, because the graphics menu (Gfx15.cs) turns bounced light up, down or off.
            rig.Day.profile.TryGet(out bounceLight);
            InitWeather();
            RigHooks();
            LightingPreset();
        }
        void LightingPreset(){
            if(!PresetTaken())PresetHooks();            // DayCycle.cs answers this; it fails only when the rig is missing
        }
        // URP samples volumes just after this callback. Follow the feet (even in first person)
        // or the current car, never the chase camera on the other side of a doorway.
        void BindInteriorVolumes(ScriptableRenderContext context,Camera camera){
            if(camera!=lens)return;
            lensData.volumeTrigger=walking?walker:car;
            // The plaza and parking share map coordinates. Use the active actor's level,
            // not the parked car's, and keep the Default layer for the rig and graphics menu.
            bool parking=boltwoodPose.Surface is BoltwoodSupport.Level.Ramp or BoltwoodSupport.Level.Lower;
            bool inside=parking||(walking&&rooms19Room!=null);
            int mask=lensData.volumeLayerMask;
            lensData.volumeLayerMask=inside ? mask|Physics.IgnoreRaycastLayer : mask&~Physics.IgnoreRaycastLayer;
        }
        // Lamp output in candela stays the same at every hour.
        internal static float LampLight(float candela)=>candela/Mathf.PI/256;
        // A hard cut: forget what the last frames looked like.
        void CutHistory(){if(lensData)lensData.resetHistory=true;}
    }
}
