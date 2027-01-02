#ifndef PEOPLE_HAIR_LIT_INCLUDED
#define PEOPLE_HAIR_LIT_INCLUDED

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
    float root = smoothstep(.55, 1, HairRoot37(uv.xy, rows));
    // Keep variation within the lock around the distant mesh's color.
    float grain = clamp(Luminance(strand.rgb) / max(tone.a, .0001), .35, 2);
    albedo = tone.rgb * lerp(1, grain, .58) * (1 - .24 * root);
    n = SafeNormalize(normalWS);
    smoothness = .35;
    specular = .04;
    occlusion = 1;
    sheen = 0;
    alpha = strand.a;
    cutoff = .35;
#if !defined(SHADERGRAPH_PREVIEW) && (SHADERPASS != SHADERPASS_SHADOWCASTER) && (SHADERPASS != SHADERPASS_META)
    // Orient both sides of the cards for the Lit graph.
    float3 view = GetWorldSpaceNormalizeViewDir(world);
    n *= dot(n, view) < 0 ? -1 : 1;
#endif
}
#endif
