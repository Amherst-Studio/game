using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Shade where things meet: under cars, along walls, below porches and plants. It is URP's own screen space
// ambient occlusion, the feature in TownRenderer.asset, and this file only sets its volume (workspace issue 111).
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
        // Follow changes to shadow quality during play.
        void LateUpdate()=>Follow();
        void OnDestroy()=>Painted=1;

        void Follow(){
            int level=town.LevelContact18;
            float strength=level>0?2:0;
            shade.intensity=strength;
            Painted=strength>0?.7f:1;
            if(strength<=0)return;
            // The strength of 2 also grounds the shoes of people in the sun. The rest are Unity's defaults.
            shade.mode=ScreenSpaceAmbientOcclusionMode.SSAO;
            shade.quality=level>1?ScreenSpaceAmbientOcclusionQuality.High:ScreenSpaceAmbientOcclusionQuality.Medium;
            shade.radius=.3f;
            shade.directLightingStrength=.25f;
            shade.falloffDistance=100;
            shade.minimumRadiusInPixels=40;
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
