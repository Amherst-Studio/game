// Leaf and needle cards that crowd the lens (under 1.5 m), or stand between it and the walking character,
// dissolve in a screen-space dither. Shadows are left alone, so nothing else in the picture changes.
#define GetSurfaceAndBuiltinData GetSurfaceAndBuiltinDataLit
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitData.hlsl"
#undef GetSurfaceAndBuiltinData
#include "Assets/Resources/Bounce/ValleyBounce.hlsl"

float4 _AmherstLeafCut; // xyz: the character's chest (world), w: 1 while the walking camera looks at it

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData)
{
#if (SHADERPASS != SHADERPASS_SHADOWS) && (SHADERPASS != SHADERPASS_LIGHT_TRANSPORT)
    float3 p = input.positionRWS;
    float keep = smoothstep(1.2, 1.5, length(p));
    if (_AmherstLeafCut.w > 0.5)
    {
        float3 to = _AmherstLeafCut.xyz - GetAbsolutePositionWS(float3(0, 0, 0));
        float along = dot(p, to) / max(dot(to, to), 0.01);
        if (along > 0 && along < 0.93)
            keep = min(keep, smoothstep(0.6, 0.95, length(p - to * along)));
    }
    if (keep < 1 && keep <= InterleavedGradientNoise(posInput.positionSS, 0))
        clip(-1);
#endif
    GetSurfaceAndBuiltinDataLit(input, V, posInput, surfaceData, builtinData);
    ValleyBounceApply(input, surfaceData, builtinData);
}
