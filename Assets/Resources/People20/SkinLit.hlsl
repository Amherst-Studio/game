#ifndef SKIN_LIT_INCLUDED
#define SKIN_LIT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// URP has no skin: its Lit shader stops all light where it lands. In skin light travels on for a while, red the furthest.
// URP Lit still does everything here (sun, lamps, sky, reflections, shadows). This only works out how the sunlight looks
// after it has spread, and hands the difference to Lit's Emission. Not documented by Unity for URP; the method is
//   Matt Pettineo, "Approximating Subsurface Scattering With Spherical Gaussians" (therealmjp.github.io/posts/sss-sg),
//   with softer bumps per colour as in Penner's pre-integrated skin.
// How far light spreads, in metres: the mean of the skin profile in GPU Gems 3, chapter 14 (d'Eon and Luebke).
#define SKIN_SPREAD float3(.00118, .00026, .00016)
#define SKIN_F0 .028    // the same chapter: skin has an index of refraction of 1.4

// Light from one direction, spread over a sphere: Pettineo's fitted irradiance of a normalised spherical Gaussian.
float SkinSpread(float facing, float sharpness)
{
    float eml = exp(-sharpness), em2l = eml * eml, rl = rcp(sharpness);
    float scale = 1 + 2 * em2l - rl, bias = (eml - em2l) * rl - em2l;
    float x = sqrt(max(1 - scale, 1e-6)), x0 = .36 * facing, x1 = x / (4 * .36), sum = x0 + x1;
    float y = abs(x0) <= x1 ? sum * sum / x : saturate(facing);
    return max(0, (scale * y + bias) / (1 - em2l));
}
float3 SkinBumps(UnityTexture2D bump, UnityTexture2D pores, float2 uv, float2 fineUV, float scale, float fineScale, float4 lods)
{
    float3 big = UnpackNormalScale(SAMPLE_TEXTURE2D_LOD(bump.tex, bump.samplerstate, uv, lods.x), scale);
    float3 fine = UnpackNormalScale(SAMPLE_TEXTURE2D_LOD(pores.tex, pores.samplerstate, fineUV, lods.y), fineScale);
    return normalize(BlendNormalRNM(normalize(big), normalize(fine)));
}
void SkinSurface_float(float3 world, float3 normalWS, float3 tangentWS, float3 bitangentWS, float4 uv,
    UnityTexture2D look, UnityTexture2D bump, UnityTexture2D pores, UnityTexture2D mask, float4 tint,
    float gloss, float bumpScale, float poreTiling, float poreScale, float scatter,
    out float3 albedo, out float3 n, out float smoothness, out float occlusion, out float3 through, out float3 specular)
{
    albedo = SAMPLE_TEXTURE2D(look.tex, look.samplerstate, uv.xy).rgb * tint.rgb;
    float4 m = SAMPLE_TEXTURE2D(mask.tex, mask.samplerstate, uv.xy);    // g shade, a shine: the same map as URP Lit
    smoothness = m.a * gloss;
    occlusion = m.g;
    specular = SKIN_F0;
    float2 fineUV = uv.xy * poreTiling;
    float3 round = SafeNormalize(normalWS);
    float3x3 frame = float3x3(tangentWS, bitangentWS, round);
    float3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(bump.tex, bump.samplerstate, uv.xy), bumpScale);
    float3 fine = UnpackNormalScale(SAMPLE_TEXTURE2D(pores.tex, pores.samplerstate, fineUV), poreScale);
    n = SafeNormalize(mul(BlendNormalRNM(normalize(ts), normalize(fine)), frame));
    through = 0;
#if !defined(SHADERGRAPH_PREVIEW) && (SHADERPASS != SHADERPASS_SHADOWCASTER) && (SHADERPASS != SHADERPASS_META)
    Light sun = GetMainLight(TransformWorldToShadowCoord(world));
    float3 spread = SKIN_SPREAD * scatter;
    float3 px = ddx(world), py = ddy(world);
    float step = max(sqrt(dot(px, px) + dot(py, py)), 1e-6);

    // Bumps smaller than the spread are blurred away, so each colour reads the bump maps at the size that light reaches.
    float2 ux = ddx(uv.xy), uy = ddy(uv.xy);
    float2 texels = sqrt(float2(max(dot(ux * bump.texelSize.zw, ux * bump.texelSize.zw), dot(uy * bump.texelSize.zw, uy * bump.texelSize.zw)),
        max(dot(ux * pores.texelSize.zw, ux * pores.texelSize.zw), dot(uy * pores.texelSize.zw, uy * pores.texelSize.zw)) * poreTiling * poreTiling));
    texels = max(texels, 1e-6);                                         // map texels in one pixel
    float2 sharp = max(0, log2(texels));
    float2 red = max(sharp, log2(max(texels * spread.r / step, 1e-6))), green = max(sharp, log2(max(texels * spread.g / step, 1e-6)));
    float3 nr = SafeNormalize(mul(SkinBumps(bump, pores, uv.xy, fineUV, bumpScale, poreScale, red.xyxy), frame));
    float3 ng = SafeNormalize(mul(SkinBumps(bump, pores, uv.xy, fineUV, bumpScale, poreScale, green.xyxy), frame));
    float3 facing = float3(dot(nr, sun.direction), dot(ng, sun.direction), dot(n, sun.direction));

    // On a tight curve (nose, lips, ears) the light gets further round than on a flat cheek. Not tighter than 4 mm.
    float3 rx = ddx(round), ry = ddy(round);
    float radius = clamp(step / max(sqrt(dot(rx, rx) + dot(ry, ry)), 1e-6), .004, 1);
    float3 sharpness = clamp(radius * radius / (spread * spread), 1, 4000);  // flat: plain light
    float3 soft = float3(SkinSpread(facing.r, sharpness.r), SkinSpread(facing.g, sharpness.g), SkinSpread(facing.b, sharpness.b));

    float3 plain = saturate(dot(n, sun.direction));
    through = albedo * (1 - SKIN_F0) * sun.color * sun.distanceAttenuation * sun.shadowAttenuation * (soft - plain);
#endif
}
#endif
