using UnityEngine;
using UnityEngine.Rendering.Universal;

// Ambient occlusion, the soft shade where things meet, as chosen in the graphics menu. Both ways are Unity's own.
// Standard is SSAO with the values in the URP asset of the quality level (Assets/Town/Settings). GTAO is rounder, reaches
// further and costs more. Off means a strength of 0, and URP then adds no pass at all.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Ao28Strength=.4f,Ao28Radius=.3f,Ao28Direct=.25f;          // SSAO on Low shadows, whose asset has none
        const float Ao28GtaoStrength=1,Ao28GtaoRadius=1,Ao28GtaoDirect=.25f;
        internal static bool ao28On=true;      // the dark patch painted under cars is weaker with it (Fleet.cs)

        void Ao28Apply(Gfx15Options o){
            ao28On=o.ao>0;
            var meet=gfx15Meet;
            // Every value of this component counts once it is active, so all that matter are set here.
            meet.active=o.ao!=1||o.shadow==0;
            if(!meet.active)return;
            bool gtao=o.ao==2;
            meet.mode=gtao?ScreenSpaceAmbientOcclusionMode.GTAO:ScreenSpaceAmbientOcclusionMode.SSAO;
            meet.quality=o.shadow>1?ScreenSpaceAmbientOcclusionQuality.High:ScreenSpaceAmbientOcclusionQuality.Medium;
            meet.intensity=o.ao==0?0:gtao?Ao28GtaoStrength:Ao28Strength;
            meet.radius=gtao?Ao28GtaoRadius:Ao28Radius;
            meet.directLightingStrength=gtao?Ao28GtaoDirect:Ao28Direct;
            meet.falloffDistance=100;meet.afterOpaque=false;
            meet.useComputeShader=meet.temporalFilter=gtao&&SystemInfo.supportsComputeShaders;
        }
    }
}
