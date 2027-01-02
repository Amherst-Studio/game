#ifndef SKIN_LIT_INCLUDED
#define SKIN_LIT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"

// Both graphs use this file's stable Unity reference.
#include "HairLit.hlsl"

static const float SkinReflectance = .028;

float SkinInset37(float2 p, float2 center, float2 size)
{
    float2 d = (p - center) / size;
    return 1 - smoothstep(.35, 1, dot(d, d));
}

// Face sheets use the same landmarks as the upper left quarter of a crowd sheet.
void SkinFace37(float2 p, float3 tone, float scalp, inout float3 color, out float dull)
{
    p.x = abs(p.x - .5);
    float lip = SkinInset37(p, float2(0, .586), float2(.083, .008));
    float nose = SkinInset37(p, float2(.038, .501), float2(.014, .013));
    float duct = SkinInset37(p, float2(.079, .381), float2(.012, .007));
    // The inner mouth is split across the two corners, away from the lip seam.
    float mouth = smoothstep(.378, .392, p.x) * (1 - smoothstep(.072, .081, p.y));
    float inset = max(max(lip, mouth), max(nose, duct));
    // Stop above the ears and clear of the mouth islands at the top corners.
    float edge = .126 + .18 * smoothstep(.16, .36, p.x);
    float cap = (1 - smoothstep(edge - .035, edge, p.y)) *
        (1 - smoothstep(.33, .43, p.x) * (1 - smoothstep(.07, .15, p.y))) * scalp;
    color = lerp(color, tone, cap) * (1 - .9 * inset);
    dull = max(inset, cap);
}

void SkinSurface_float(float3 world, float3 normalWS, float3 tangentWS, float3 bitangentWS, float4 uv,
    UnityTexture2D look, UnityTexture2D bump, UnityTexture2D pores, UnityTexture2D mask, float4 tint,
    float gloss, float bumpScale, float poreTiling, float poreScale, float scatter,
    float layout, float scalp, float grazing, float4 hairTone,
    out float3 albedo, out float3 n, out float smoothness, out float occlusion, out float3 through, out float3 specular)
{
    float4 sheet = SAMPLE_TEXTURE2D(look.tex, look.samplerstate, uv.xy);
    albedo = sheet.rgb * tint.rgb;
    float2 fineUV = uv.xy * poreTiling;
    float3 round = SafeNormalize(normalWS);
    float3x3 frame = float3x3(tangentWS, bitangentWS, round);
    float3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(bump.tex, bump.samplerstate, uv.xy), bumpScale);
    float2 p = float2(uv.x, 1 - uv.y);
    float dull = 0;
    through = 0;
    // The crowd shares one material for skin, hair, eyes and clothing.
    if (layout >= 2)
    {
        n = SafeNormalize(mul(ts, frame));
        smoothness = sheet.a * gloss;
        specular = .04;
        occlusion = 1;
        if (layout == 3 || (p.x >= .5 && p.x < .75 && p.y >= .75 && p.y < .875))
        {
            // The eye surface is glossy so Lit can reflect the scene lights.
            smoothness = .9;
        }
        else if (p.x < .5 && p.y < .5)
        {
            SkinFace37(p * 2, hairTone.rgb, scalp, albedo, dull);
            smoothness *= 1 - dull;
            specular = SkinReflectance * (1 - dull);
        }
        else if (p.x >= .75 && p.y >= .5 && p.y < .75)
        {
            smoothness = 0;
            specular = 0;
        }
        return;
    }
    if (layout == 1) SkinFace37(p, hairTone.rgb, scalp, albedo, dull);
    float4 m = SAMPLE_TEXTURE2D(mask.tex, mask.samplerstate, uv.xy);
    occlusion = m.g;
    float3 fine = UnpackNormalScale(SAMPLE_TEXTURE2D(pores.tex, pores.samplerstate, fineUV), poreScale);
    n = SafeNormalize(mul(BlendNormalRNM(normalize(ts), normalize(fine)), frame));
    smoothness = m.a * gloss * (1 - dull);
    specular = SkinReflectance * (1 - dull);
}
#endif
