#if AMHERST_TESTS
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Ambient occlusion in the graphics bench: the same view with other values, for -gfxTry (Gfx15Bench.cs).
//   aomode 0 SSAO, 1 GTAO, 2 GTAO by compute shader, 3 the same with its temporal filter
//   aoquality 0 Low, 1 Medium, 2 High;  aostrength, aoradius (m), aodirect 0..1, aopixels
// What the game itself uses stands in the URP asset of each quality level (Assets/Town/Settings).
namespace Amherst
{
    public sealed partial class Homecoming
    {
        ScreenSpaceAmbientOcclusionVolumeOverride ao28;
        bool Ao28Key(string key,float v,out float old){
            old=0;
            if(!key.StartsWith("ao"))return false;
            if(ao28==null){
                var now=VolumeManager.instance.stack.GetComponent<ScreenSpaceAmbientOcclusionVolumeOverride>();
                var go=new GameObject("Ambient occlusion test");go.transform.SetParent(transform,false);
                var volume=go.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1000;
                ao28=volume.profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true);
                for(int i=0;i<ao28.parameters.Count;i++)ao28.parameters[i].SetValue(now.parameters[i]);
                Debug.Log($"AMHERST ao in the game: {ao28.mode} {ao28.quality}, strength {ao28.intensity}, radius {ao28.radius}, direct {ao28.directLightingStrength}");
            }
            switch(key){
                case "aomode":
                    old=ao28.mode==ScreenSpaceAmbientOcclusionMode.SSAO?0:!ao28.useComputeShader?1:!ao28.temporalFilter?2:3;
                    ao28.mode=v>0?ScreenSpaceAmbientOcclusionMode.GTAO:ScreenSpaceAmbientOcclusionMode.SSAO;
                    ao28.useComputeShader=v>1;ao28.temporalFilter=v>2;return true;
                case "aoquality":old=(int)ao28.quality;ao28.quality=(ScreenSpaceAmbientOcclusionQuality)(int)v;return true;
                case "aostrength":old=ao28.intensity;ao28.intensity=v;return true;
                case "aoradius":old=ao28.radius;ao28.radius=v;return true;
                case "aodirect":old=ao28.directLightingStrength;ao28.directLightingStrength=v;return true;
                case "aopixels":old=ao28.minimumRadiusInPixels;ao28.minimumRadiusInPixels=(int)v;return true;
            }
            return false;
        }
    }
}
#endif
