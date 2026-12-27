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
            lensData.renderPostProcessing=true;lensData.renderShadows=true;lensData.volumeLayerMask=1;
            // Cars and people are drawn without motion vectors, so temporal smoothing would leave trails behind them.
            lensData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;lensData.antialiasingQuality=AntialiasingQuality.High;
            rig=Instantiate(Resources.Load<LightRig>("TownLight/LightRig"),transform);
            sun=rig.Sun;
            // An instance of the profile, because the graphics menu (Gfx15.cs) turns bounced light up, down or off.
            rig.Day.profile.TryGet(out bounceLight);
            InitWeather();Contact18.Begin(this);
            RigHooks();
            LightingPreset();
        }
        void LightingPreset(){
            if(!PresetTaken())PresetHooks();            // DayCycle.cs answers this; it fails only when the rig is missing
        }
        // Lamps are given in candela; the light of a lamp is the same at every hour, and nothing corrects the picture afterwards.
        internal static float LampLight(float candela)=>candela/Mathf.PI/256;
        // A hard cut: forget what the last frames looked like.
        void CutHistory(){if(lensData)lensData.resetHistory=true;}
    }
}
