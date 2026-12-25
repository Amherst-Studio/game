// Leaves and bark of the new plants. Vertex colour (sqrt stored, ambient occlusion already in it) times a tint
// from the place; neighbouring levels of detail dissolve into each other in a screen-space dither; and, as with
// the old leaves, what crowds the lens or hides the walking character dissolves too (NearLeafData.hlsl).
#define GetSurfaceAndBuiltinData GetSurfaceAndBuiltinDataLit
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitData.hlsl"
#undef GetSurfaceAndBuiltinData
#include "Assets/Resources/Bounce/ValleyBounce.hlsl"

float4 _AmherstLeafCut;  // xyz: the character's chest (world), w: 1 while the walking camera looks at it
float4 _Flora13Band;     // distance this level comes in, goes out (0: never), and half widths of the two dissolves
float _Flora13Lift;
float4 _Flora13Ceil;     // albedo luminance knee and ceiling, share of the sky mirrored, least N.V

AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
    float3 origin = TransformObjectToWorld(float3(0, 0, 0));   // camera-relative
    float2 at = floor(GetAbsolutePositionWS(origin).xz * 4.0);
    float tint = lerp(0.85, 1.1, frac(sin(dot(at, float2(12.9898, 78.233))) * 43758.5453)) * (1.0 + _Flora13Lift);
    input.color.rgb = input.color.rgb * input.color.rgb * tint;
    // Alpha carries the dissolve: positive while coming in, negative while going out, 1 when whole.
    float d = length(origin), keep = 1.0;
    // The coming level fills in before the switch distance and the old one leaves after it, so that one of the two
    // is always whole and the crown never thins to a speckle.
    if (_Flora13Band.x > 0) keep = saturate((d - _Flora13Band.x) / _Flora13Band.z + 1.0);
    if (_Flora13Band.y > 0)
    {
        float gone = saturate((d - _Flora13Band.y) / _Flora13Band.w);
        if (gone > 0) keep = -max(gone, 0.001);
    }
    input.color.a = keep;
    return input;
}

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData)
{
#if (SHADERPASS != SHADERPASS_LIGHT_TRANSPORT)
    float fade = input.color.a;
    if (fade < 0.999)
    {
        // The pattern moves each frame on screen, so TAA blends the two levels; it holds still in the shadow maps.
#if (SHADERPASS == SHADERPASS_SHADOWS)
        float n = InterleavedGradientNoise(posInput.positionSS, 0);
#else
        float n = InterleavedGradientNoise(posInput.positionSS, _TaaFrameInfo.z);
#endif
        clip(fade >= 0 ? fade - n - 0.0001 : n + fade);
    }
#endif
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
    surfaceData.baseColor *= input.color.rgb;
    float light = dot(surfaceData.baseColor, float3(0.2126, 0.7152, 0.0722)), room = _Flora13Ceil.y - _Flora13Ceil.x;
    if (room > 0 && light > _Flora13Ceil.x)
        surfaceData.baseColor *= (_Flora13Ceil.x + room * (1.0 - exp(-(light - _Flora13Ceil.x) / room))) / light;
    surfaceData.specularOcclusion *= _Flora13Ceil.z;
    // A card seen from the side its normal points away from would mirror the low sun at full strength (Fresnel is 1
    // on transmitting surfaces) and turn near white. Lean the normal to the viewer: against the sun it is then
    // simply a backlit leaf.
    float facing = dot(surfaceData.normalWS, V);
    if (facing < _Flora13Ceil.w)
        surfaceData.normalWS = normalize(surfaceData.normalWS + V * (_Flora13Ceil.w - facing));
    ValleyBounceApply(input, surfaceData, builtinData);
}
