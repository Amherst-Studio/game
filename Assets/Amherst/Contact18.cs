using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Shade where things meet: under cars, along walls, below porches and plants. It is URP's own screen space
// ambient occlusion, the feature in TownRenderer.asset, and this file only sets its volume (workspace issue 111).
//   -gfxTune contact18=0            the game without it
//   -gfxTry "none:@contact18=0|high:@contactHigh=1|gtao:@contactOld=0|unpainted:@contactPaint=0"   compared by the bench
// DefaultVolumeProfile.asset turns the effect on for every camera as soon as the renderer has the feature.
// So off means an intensity of 0 here, and URP then adds no pass at all.
namespace Amherst
{
    sealed class Contact18:MonoBehaviour
    {
        // How much of the dark patch painted under every car is drawn: all of it without the effect.
        internal static float Painted{get;private set;}=1;

        Homecoming town;
        ScreenSpaceAmbientOcclusionVolumeOverride shade;

        internal static void Begin(Homecoming town){
            var go=new GameObject("Contact shade");go.transform.SetParent(town.transform,false);
            var volume=go.AddComponent<Volume>();volume.isGlobal=true;volume.priority=300;   // above the graphics options (200)
            var rig=go.AddComponent<Contact18>();rig.town=town;
            // The setters of this component leave the override marks alone, so all of them are set here.
            rig.shade=volume.profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true);
            rig.Follow();
        }
        // The preset and the bench change while the game runs.
        void LateUpdate()=>Follow();
        void OnDestroy()=>Painted=1;

        void Follow(){
            int level=New18.On(New18.Contact)?Mathf.Clamp((int)G15.Get("contactLevel",town.LevelContact18),0,3):0;
            float strength=level>0?Mathf.Max(0,G15.Get("contactStrength",2)):0;
            shade.intensity=strength;
            Painted=strength>0?Mathf.Clamp01(G15.Get("contactPaint",.7f)):1;
            if(strength<=0)return;
            // Unity's own ambient occlusion. Its manual (6000.7, Ambient occlusion modes) starts with GTAO, but GTAO turned
            // awnings, canopies and some car mirrors black: their faces are lit from the wrong side, and URP does not
            // turn the light round for the back of a two-sided face. SSAO leaves them as they are at the same cost.
            // -gfxTune contactOld=0 is GTAO, the one to go back to when those models are right.
            // The strength of 2 also grounds the shoes of people in the sun. The rest are Unity's defaults.
            shade.mode=G15.Get("contactOld",1)>.5f?ScreenSpaceAmbientOcclusionMode.SSAO:ScreenSpaceAmbientOcclusionMode.GTAO;
            shade.quality=G15.Get("contactHigh",level>1?1:0)>.5f?ScreenSpaceAmbientOcclusionQuality.High:ScreenSpaceAmbientOcclusionQuality.Medium;
            shade.radius=G15.Get("contactRadius",.3f);
            shade.directLightingStrength=G15.Get("contactSun",.25f);
            shade.falloffDistance=G15.Get("contactFar",100);
            shade.minimumRadiusInPixels=(int)G15.Get("contactPixels",40);
            shade.method=ScreenSpaceAmbientOcclusionNoiseMethod.InterleavedGradient;
            shade.afterOpaque=false;shade.useComputeShader=false;
        }
    }
    public sealed partial class Homecoming
    {
        // 0 none, 1 Unity's Medium preset, 2 and 3 its High preset. It goes with the shadow quality, which every preset sets.
        internal int LevelContact18=>gfx15On?gfx15.shadow:1;
    }
}
