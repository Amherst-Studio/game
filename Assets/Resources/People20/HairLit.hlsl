#ifndef PEOPLE_HAIR_LIT_INCLUDED
#define PEOPLE_HAIR_LIT_INCLUDED

// Only selected near renderers set this property. The two graphs share the include.
float _Face132Near;
float Face157Fade(float3 world)
{
    float3 d = GetCameraPositionWS() - world;
    return 1 - smoothstep(25, 49, dot(d, d));
}

// The cards run down V. The sheets pack different lengths into separate rows.
float HairRoot37(float2 uv, float rows)
{
    float y = 1 - uv.y;
    if (rows == 1) return uv.y;
    if (rows == 2) return 1 - frac(2 * y);
    if (uv.x > .5 && rows == 3) return 1 - frac(4 * y);
    if (y < .36) return saturate(1 - y / .36);
    if (rows == 3) return y < .75 ? (.75 - y) / .39 : (1 - y) * 4;
    if (y < .65) return (.65 - y) / .29;
    return y < .84 ? (.84 - y) / .19 : (1 - y) / .16;
}

void HairSurface_float(float3 world, float3 normalWS, float3 bitangentWS, float4 uv,
    UnityTexture2D look, float4 tone, float rows,
    out float3 albedo, out float3 n, out float smoothness, out float occlusion,
    out float3 sheen, out float3 specular, out float alpha, out float cutoff)
{
    float4 strand = SAMPLE_TEXTURE2D(look.tex, look.samplerstate, uv.xy);
    float length175 = HairRoot37(uv.xy, rows);
    float root = smoothstep(.55, 1, length175);
    // Keep variation within the lock around the distant mesh's color.
    float grain = clamp(Luminance(strand.rgb) / max(tone.a, .0001), .35, 2);
    albedo = tone.rgb * lerp(1, grain, .58) * (1 - .24 * root);
    n = SafeNormalize(normalWS);
    // Keep lamp reflections narrow on dense strands and off the transparent fringe.
    float fade = Face157Fade(world);
    float strand157 = saturate((grain - .35) / 1.65);
    smoothness = fade * (.29 + .15 * strand157 - .09 * root);
    specular = fade * (.014 - .009 * root) * saturate(2 * strand.a - .6);
    occlusion = 1;
    sheen = 0;
    alpha = strand.a;
    cutoff = .35;
    if (fade > 0)
    {
        // Let the last fine strands through but keep the dense cards at the scalp.
        float tips = (1 - root) * fade;
        cutoff -= .095 * tips;
        albedo *= 1 + .12 * tips * (1 - strand.a);
        if (rows == 4 && uv.x < .5)
        {
            // Keep fine roots across the part. Stagger the ends of the long forehead cards.
            float tip175 = .13 + .055 * sin(931 * uv.x) + .025 * sin(2183 * uv.x);
            alpha *= lerp(1, smoothstep(.018, tip175, length175), fade);
            cutoff -= fade * (.065 + .07 * root);
        }
        if (rows == 2)
        {
            // The short cards end squarely at the row borders. Vary the taper along each lock.
            float edge = .5 - abs(frac(uv.y * 2) - .5);
            float width = .07 + .025 * sin(521 * uv.x);
            alpha *= lerp(1, saturate(edge / width), fade);
        }
    }
#if !defined(SHADERGRAPH_PREVIEW) && (SHADERPASS != SHADERPASS_SHADOWCASTER) && (SHADERPASS != SHADERPASS_META)
    // No noise in the cutoff: multisampling or the temporal filter softens the edge, noise only left dots on brows and hairlines.
    float3 v = GetWorldSpaceNormalizeViewDir(world);
    n *= dot(n, v) < 0 ? -1 : 1;
    Light sun = GetMainLight(TransformWorldToShadowCoord(world));
    float3 h = SafeNormalize(v + sun.direction);
    float3 t = SafeNormalize(bitangentWS);
    // Two shifted strand lobes. Neither the card nor its back mirrors the sky.
    float th = dot(t, h), nh = saturate(dot(n, h));
    float2 shift = th + float2(.10, -.18) * nh;
    float2 lobes = exp2(-shift * shift * float2(115, 30));
    float facing = saturate(dot(n, sun.direction));
    float rim = saturate(-dot(v, sun.direction));
    float3 light = sun.color * (sun.distanceAttenuation * sun.shadowAttenuation);
    float3 glint = sqrt(albedo) * (.12 * lobes.x + .055 * lobes.y);
    sheen = light * (glint * facing * nh * (1 - .6 * root)
        + albedo * (.14 * rim * rim * (1 - strand.a)));
    // The sky as a soft band across the strands: without it dark hair in the shade is a flat black shape.
    float tv = dot(t, v) + .1;
    sheen += max(0, SampleSH(n)) * (sqrt(albedo) * .1 + .008) * exp2(-tv * tv * 9);
#endif
}
#endif
