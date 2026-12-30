#ifndef SKIN_LIT_INCLUDED
#define SKIN_LIT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
// Both graphs use this file's stable Unity reference.
#include "HairLit.hlsl"

// URP has no skin: its Lit shader stops all light where it lands. In skin light travels on for a while, red the furthest.
// URP Lit still does everything here (sun, lamps, sky, reflections, shadows). This only works out how the sunlight looks
// after it has spread, and hands the difference to Lit's Emission. Not documented by Unity for URP; the method is
//   Matt Pettineo, "Approximating Subsurface Scattering With Spherical Gaussians" (therealmjp.github.io/posts/sss-sg),
//   with softer bumps per colour as in Penner's pre-integrated skin.
// How far light spreads, in metres: the mean of the skin profile in GPU Gems 3, chapter 14 (d'Eon and Luebke).
#define SKIN_SPREAD float3(.00118, .00026, .00016)
#define SKIN_F0 .028    // the same chapter: skin has an index of refraction of 1.4

TEXTURE2D(_Face132Pores);
SAMPLER(sampler_Face132Pores);
float _Smear189PoresReady;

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
float SkinInset37(float2 p, float2 center, float2 size)
{
    float2 d = (p - center) / size;
    return 1 - smoothstep(.35, 1, dot(d, d));
}

// Face sheets use the same landmarks as the upper left quarter of a crowd sheet.
void SkinFace37(float2 p, float3 tone, float scalp, bool crowd, inout float3 color, out float dull)
{
    p.x = abs(p.x - .5);
    float lip = SkinInset37(p, float2(0, .586), float2(.083, .008));
    float nose = SkinInset37(p, float2(.038, .501), float2(.014, .013));
    float duct = SkinInset37(p, float2(.079, .381), float2(.012, .007));
    // The inner mouth is split across the two corners, away from the lip seam.
    float mouth = smoothstep(.378, .392, p.x) * (1 - smoothstep(.072, .081, p.y));
    float inset = max(max(lip, mouth), max(nose, duct));
    // Sparse cards need roots down to the nape. The ears end at .38 on the folded atlas.
    float edge = .126 + .18 * smoothstep(.16, .36, p.x);
    float corner = smoothstep(.33, .43, p.x) * (1 - smoothstep(.07, .15, p.y));
    if (crowd)
    {
        edge += .045 * smoothstep(.14, .27, p.x) + .225 * smoothstep(.383, .463, p.x);
        // The inner mouth and eyelids occupy two separate islands above the crown.
        corner = max(mouth, smoothstep(.445, .46, p.x) * (1 - smoothstep(.126, .14, p.y)));
    }
    float cap = (1 - smoothstep(edge - .035, edge, p.y)) * (1 - corner) * scalp;
    color = lerp(color, tone, cap) * (1 - .9 * inset);
    dull = max(inset, cap);
}

void Face157Skin(float2 p, float3 world, float3x3 frame, float3 ts, float dull,
    inout float3 color, inout float3 n, inout float shine, inout float3 specular)
{
    float amount = Face157Fade(world) * (1 - dull);
    if (amount <= 0) return;
    float2 poreUV = p * 32;
    p.x = abs(p.x - .5);
    float nose = SkinInset37(p, float2(0, .475), float2(.059, .053));
    float ear = SkinInset37(p, float2(.348, .44), float2(.066, .119));
    float lip = SkinInset37(p, float2(0, .589), float2(.079, .033));
    float cheek = SkinInset37(p, float2(.145, .47), float2(.113, .105));
    float warmth = amount * (nose + ear + .32 * cheek);
    color *= 1 + float3(.115, -.035, -.043) * warmth;
    // Preserve the painted variation as the pores mip away.
    float brow157 = SkinInset37(p, float2(0, .236), float2(.166, .086));
    float bridge157 = SkinInset37(p, float2(0, .393), float2(.033, .103));
    float surface = .38 + .16 * brow157 + .20 * max(nose, .68 * bridge157) - .02 * cheek;
    shine = lerp(shine, lerp(.30 * shine + .70 * surface, .59, lip), amount);
    specular = lerp(specular, .039, lip * amount);
    amount *= 1 - smoothstep(12.25, 20.25, dot(world - GetCameraPositionWS(), world - GetCameraPositionWS()));
    if (_Smear189PoresReady <= 0 || amount <= 0) return;
    float3 detail = SAMPLE_TEXTURE2D(_Face132Pores, sampler_Face132Pores, poreUV).rgb;
    shine -= .035 * detail.b * amount * (1 - lip);
    float2 slope = (detail.rg - 128.0 / 255.0) * .33 * (1 - lip);
    float3 pores = normalize(float3(slope, 1));
    float3 soft = normalize(float3(ts.xy * .74, max(ts.z, .001)));
    float3 bumped = mul(BlendNormalRNM(soft, pores), frame);
    n = SafeNormalize(lerp(n, bumped, amount));
}

void SkinBrightest37(Light lamp, float3 n, inout float3 best, inout float3 direction)
{
    float3 c = lamp.color * (lamp.distanceAttenuation * lamp.shadowAttenuation * saturate(dot(n, lamp.direction)));
    if (Luminance(c) > Luminance(best)) { best = c; direction = lamp.direction; }
}

float3 SkinEye37(float3 world, float3 n, float3 view)
{
    float3 best = 0, direction = 0;
#if !defined(SHADERGRAPH_PREVIEW) && (SHADERPASS != SHADERPASS_SHADOWCASTER) && (SHADERPASS != SHADERPASS_META)
    SkinBrightest37(GetMainLight(TransformWorldToShadowCoord(world)), n, best, direction);
    #if defined(_ADDITIONAL_LIGHTS)
        InputData inputData = (InputData)0;
        inputData.positionWS = world;
        float4 screen = ComputeScreenPos(TransformWorldToHClip(world));
        inputData.normalizedScreenSpaceUV = screen.xy / max(screen.w, .0001);
        uint count = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(count)
            SkinBrightest37(GetAdditionalLight(lightIndex, world), n, best, direction);
        LIGHT_LOOP_END
    #endif
#endif
    return best * (.65 * pow(saturate(dot(n, SafeNormalize(view + direction))), 256));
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
    float3 view = GetWorldSpaceNormalizeViewDir(world);
    float2 p = float2(uv.x, 1 - uv.y);
    float dull = 0;
    // The crowd shares one material for skin, hair, eyes and clothing. Skip pore and scatter work.
    if (layout >= 2)
    {
        n = SafeNormalize(mul(ts, frame));
        smoothness = sheet.a * gloss;
        specular = .04;
        occlusion = 1;
        through = 0;
        if (layout == 3 || (p.x >= .5 && p.x < .75 && p.y >= .75 && p.y < .875))
        {
            smoothness = 0;
            specular = 0;
            through = SkinEye37(world, n, view);
            float amount = Face157Fade(world);
            if (amount > 0)
            {
                float2 eye = layout == 3 ? p : frac(p * 8);
                float lid = 1 - smoothstep(.33, .49, eye.y + .85 * abs(eye.x - .5) * abs(eye.x - .5));
                // Keep the iris dark and take the glare off the sclera.
                albedo *= 1 - amount * (.36 * lid + .12 * saturate(Luminance(albedo) * 2));
                // The tear film reflects the sky even when the sun is behind the head.
                n = SafeNormalize(lerp(n, round, .86 * amount));
                smoothness = .82 * amount;
                specular = .022 * amount;
                through *= 1 - .75 * amount;
                #if !defined(SHADERGRAPH_PREVIEW) && (SHADERPASS != SHADERPASS_SHADOWCASTER) && (SHADERPASS != SHADERPASS_META)
                    float3 reflected = reflect(-view, n);
                    float3 skyDir = SafeNormalize(view + float3(0, .48, 0) + .32 * cross(view, float3(0, 1, 0)));
                    float sky = pow(saturate(dot(reflected, skyDir)), 68);
                    through += max(0, SampleSH(reflected)) * (sky * amount * (1 - .7 * lid));
                #endif
            }
        }
        else if (p.x < .5 && p.y < .5)
        {
            SkinFace37(p * 2, hairTone.rgb, scalp, true, albedo, dull);
            float edge = saturate(dot(n, view) * 3);
            smoothness *= (1 - dull) * lerp(.45 * grazing, 1, edge);
            specular = SKIN_F0 * (1 - dull) * lerp(grazing, 1, edge);
            Face157Skin(p * 2, world, frame, ts, dull, albedo, n, smoothness, specular);
        }
        else if (p.x >= .75 && p.y >= .5 && p.y < .75)
        {
            smoothness = 0;
            specular = 0;
        }
        return;
    }
    if (layout == 1) SkinFace37(p, hairTone.rgb, scalp, false, albedo, dull);
    float4 m = SAMPLE_TEXTURE2D(mask.tex, mask.samplerstate, uv.xy);
    occlusion = m.g;
    float3 fine = UnpackNormalScale(SAMPLE_TEXTURE2D(pores.tex, pores.samplerstate, fineUV), poreScale);
    n = SafeNormalize(mul(BlendNormalRNM(normalize(ts), normalize(fine)), frame));
    float edge = saturate(dot(n, view) * 3);
    smoothness = m.a * gloss * (1 - dull) * lerp(.45 * grazing, 1, edge);
    specular = SKIN_F0 * (1 - dull) * lerp(grazing, 1, edge);
    if (layout == 1)
        Face157Skin(p, world, frame, ts, dull, albedo, n, smoothness, specular);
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
