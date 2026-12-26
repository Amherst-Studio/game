using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Shade where things meet: under cars, along walls, below porches and plants. It is URP's own screen space
// ambient occlusion, the feature in TownRenderer.asset, and this file only sets its volume (workspace issue 111).
//   -gfxTune contact18=0            the game without it
//   -gfxTry "none:@contact18=0|small:@contactRadius=.2|unpainted:@contactPaint=0"   compared by the bench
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
            float strength=level>0?Mathf.Max(0,G15.Get("contactStrength",.5f)):0;
            shade.intensity=strength;
            Painted=strength>0?Mathf.Clamp01(G15.Get("contactPaint",.7f)):1;
            if(strength<=0)return;
            // The older of the two methods: its radius stays the same size in the world. The other one, GTAO, never
            // goes below a number of pixels, which draws dark rims round far people and poles.
            shade.mode=ScreenSpaceAmbientOcclusionMode.SSAO;
            shade.radius=G15.Get("contactRadius",.35f);
            shade.directLightingStrength=G15.Get("contactSun",.15f);       // mostly the light of the sky, little of the sun
            shade.falloffDistance=G15.Get("contactFar",60);                // moving leaves far away get none
            // Blue noise changes with every frame and needs temporal smoothing to settle, which this game has not.
            shade.method=ScreenSpaceAmbientOcclusionNoiseMethod.InterleavedGradient;
            shade.afterOpaque=false;
            shade.quality=ScreenSpaceAmbientOcclusionQuality.Custom;       // the four below count only with this
            shade.downsample=G15.Get("contactHalf",level<3?1:0)>.5f;
            shade.sampleCount=level<2?ScreenSpaceAmbientOcclusionSampleCount.Medium:ScreenSpaceAmbientOcclusionSampleCount.High;
            // Compares normals, so the shade of a wall does not run over its edge.
            shade.blurQuality=ScreenSpaceAmbientOcclusionBlurQuality.High;
            // The normals are drawn already, for bounced light and reflections.
            shade.depthSource=ScreenSpaceAmbientOcclusionDepthSource.DepthNormals;
        }
    }
    public sealed partial class Homecoming
    {
        // 0 none, 1 and 2 at half size, 3 at full size. It goes with the shadow quality, which every preset sets.
        internal int LevelContact18=>gfx15On?gfx15.shadow:1;
    }
}
