// World-space bounce light and sky occlusion (BounceField.cs). The field is a small grid around the player:
// per texel the light thrown up by the ground, the light thrown sideways by walls, and how much sky is seen.
// Also the matte finish: less sky mirrored on rough things, and a little roughness variation.
#ifndef VALLEY_BOUNCE_INCLUDED
#define VALLEY_BOUNCE_INCLUDED

TEXTURE3D(_BounceUp);     // rgb: ground radiance (nits), a: sky visibility
TEXTURE3D(_BounceSide);   // rgb: wall radiance (nits)
TEXTURE2D(_BounceBase);   // r: ground height, gb: direction towards the lit walls
float4 _BounceFrame;      // x,z of the grid corner (world), 1/size, 1 when the field is on
float4 _BounceGain;       // x: ground bounce, y: wall bounce, z: sky occlusion, w: matte finish
float _PlainShow;         // a test (Plain16.cs): the surface colour drawn as light, 0 in the game

#if (SHADERPASS == SHADERPASS_FORWARD)
#include "Assets/Resources/Light14/Light14.hlsl"
#endif
float ValleyHash(float2 p){ float3 a=frac(float3(p.xyx)*.1031); a+=dot(a,a.yzx+33.33); return frac((a.x+a.y)*a.z); }
float ValleyNoise(float2 p){
    float2 a=floor(p),b=frac(p); b=b*b*(3.-2.*b);
    return lerp(lerp(ValleyHash(a),ValleyHash(a+float2(1,0)),b.x),lerp(ValleyHash(a+float2(0,1)),ValleyHash(a+1),b.x),b.y);
}

void ValleyBounceApply(FragInputs input, inout SurfaceData surfaceData, inout BuiltinData builtinData)
{
#if (SHADERPASS == SHADERPASS_FORWARD)
    float3 world = GetAbsolutePositionWS(input.positionRWS);
    float3 n = surfaceData.normalWS;
    if (_PlainShow > 0.0)
    {
        builtinData.emissiveColor = surfaceData.baseColor * (1.0 - surfaceData.metallic) * _PlainShow;
        surfaceData.baseColor = 0.0; surfaceData.metallic = 0.0; surfaceData.specularOcclusion = 0.0; surfaceData.ambientOcclusion = 0.0;
        return;
    }
    if (_BounceGain.w > 0.0)
    {
        // Roughness varies over a metre or so, and matte things mirror little of the sky at a slant.
        float vary = ValleyNoise(world.xz * 1.7 + world.y * 1.3) - 0.5;
        float smooth = surfaceData.perceptualSmoothness;
        surfaceData.perceptualSmoothness = saturate(smooth + vary * 0.09 * _BounceGain.w * step(smooth, 0.55));
        float matte = 1.0 - saturate((smooth - 0.12) / 0.48);
        surfaceData.specularOcclusion *= lerp(1.0, 0.4, matte * _BounceGain.w * (1.0 - surfaceData.metallic));
    }
    Light14Far(input.positionRWS, surfaceData);
    if (_BounceFrame.w <= 0.0) return;
    // Sampled a little out along the normal, so a wall reads the air in front of it and not its own footprint.
    float3 at = world + float3(n.x, 0, n.z) * 1.3;
    float2 uv = (at.xz - _BounceFrame.xy) * _BounceFrame.z;
    float2 edge = saturate(min(uv, 1.0 - uv) * 10.0);
    float fade = edge.x * edge.y;
    if (fade <= 0.0) return;
    float4 base = SAMPLE_TEXTURE2D_LOD(_BounceBase, s_linear_clamp_sampler, uv, 0);
    float h = max(world.y + n.y * 0.4 - base.r, 0.0);
    // Layers stand 0.2, 1.6, 3.4, 6 and 11 m above the ground.
    float layer = h < 1.6 ? saturate((h - 0.2) / 1.4) : h < 3.4 ? 1.0 + (h - 1.6) / 1.8 : h < 6.0 ? 2.0 + (h - 3.4) / 2.6 : 3.0 + saturate((h - 6.0) / 5.0);
    float3 st = float3(uv, (layer + 0.5) / 5.0);
    float4 up = SAMPLE_TEXTURE3D_LOD(_BounceUp, s_linear_clamp_sampler, st, 0);
    float3 side = SAMPLE_TEXTURE3D_LOD(_BounceSide, s_linear_clamp_sampler, st, 0).rgb;
    float above = 1.0 - saturate((h - 9.0) / 6.0);
    float occlusion = surfaceData.ambientOcclusion;
    // Sky occlusion: the ambient probe and the sky's mirror image lose what trees, eaves and walls hide.
    float sky = lerp(1.0, up.a, _BounceGain.z * fade);
    surfaceData.ambientOcclusion *= sky;
    surfaceData.specularOcclusion *= lerp(1.0, up.a, 0.8 * fade * step(0.001, _BounceGain.z));
    // A plane of ground seen from a surface with normal n fills (1-n.y)/2 of what it sees.
    float ground = 0.5 * (1.0 - n.y);
    ground = lerp(ground, 0.12, saturate(n.y) * 0.5); // up-facing leaves and clothes keep a trace
    float2 toWalls = base.gb;
    float facing = saturate(0.55 + 0.75 * dot(n.xz, toWalls)) * (1.0 - 0.6 * saturate(n.y));
    float3 light = up.rgb * ground * _BounceGain.x + side * facing * _BounceGain.y;
    float3 albedo = surfaceData.baseColor * (1.0 - surfaceData.metallic);
    // Added with the emissive light: HDRP's forward light loop works the sky's own indirect light out again after
    // this function, so a bounce written into bakeDiffuseLighting would be thrown away.
    builtinData.emissiveColor += light * albedo * occlusion * fade * above;
#endif
}
#endif
