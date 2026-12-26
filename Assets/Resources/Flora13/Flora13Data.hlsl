#ifndef PLANT_LIT_INCLUDED
#define PLANT_LIT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _PlantWind, _AmherstLeafCut;
float _DisableNearFade;

// The procedural cards have no SpeedTree branch weights. Anchor the base and
// bend the crown in world metres, including in shadow and depth passes.
void PlantPosition_float(float3 positionOS, float leaf, out float3 result)
{
    float3 world = TransformObjectToWorld(positionOS);
    float height = max(0, world.y - TransformObjectToWorld(float3(0,0,0)).y);
    float phase = dot(world.xz, float2(.45,.32)) + _Time.y * 2.;
    float sway = (.008 + .014 * _PlantWind.z) * sin(phase) + .004 * sin(phase * 2.7);
    world.xz += _PlantWind.xy * sway * saturate(height) * leaf;
    result = TransformWorldToObject(world);
}

void PlantSurface_float(float3 world, float3 normalWS, float3 tangentWS, float3 bitangentWS,
    float4 uv, float4 data, UnityTexture2D atlas, UnityTexture2D bump, float4 tint,
    float scale, float gloss, float cutoff, float transmission, float flora,
    float4 ceiling, float4 band, float lift,
    out float3 albedo, out float3 n, out float smoothness, out float alpha,
    out float threshold, out float3 through)
{
    float4 texel = SAMPLE_TEXTURE2D(atlas.tex, atlas.samplerstate, uv.xy) * tint;
    albedo = texel.rgb;
    alpha = texel.a;
    threshold = cutoff;
    smoothness = gloss;
    n = SafeNormalize(normalWS);
    through = 0;
    float3 p = world - GetCameraPositionWS();
    float4 screen = ComputeScreenPos(TransformWorldToHClip(world));
    float noise = InterleavedGradientNoise(floor(screen.xy / max(screen.w,.0001) * _ScreenParams.xy), 0);
    if (flora > .5)
    {
        float3 origin = TransformObjectToWorld(float3(0,0,0));
        float2 at = floor(origin.xz * 4.);
        float variation = lerp(.85,1.1,frac(sin(dot(at,float2(12.9898,78.233))) * 43758.5453));
        albedo *= data.rgb * data.rgb * variation * (1. + lift);
        float lum = dot(albedo,float3(.2126,.7152,.0722)), room = ceiling.y - ceiling.x;
        if (room > 0 && lum > ceiling.x)
            albedo *= (ceiling.x + room * (1. - exp(-(lum - ceiling.x) / room))) / lum;
        float d = distance(origin,GetCameraPositionWS());
        if (band.x > 0 && noise >= saturate(1. + (d-band.x)/max(.01,band.z))) alpha = 0;
        if (band.y > 0 && noise < saturate((d-band.y)/max(.01,band.w))) alpha = 0;
        float3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(bump.tex,bump.samplerstate,uv.xy),scale);
        n = SafeNormalize(tangentWS * ts.x + bitangentWS * ts.y + n * ts.z);
        float3 view = SafeNormalize(-p);
        n = SafeNormalize(n + view * max(0.,ceiling.w-dot(n,view)));
    }
#if !defined(SHADERGRAPH_PREVIEW) && (SHADERPASS != SHADERPASS_SHADOWCASTER) && (SHADERPASS != SHADERPASS_META)
    if (flora > .5 || _DisableNearFade < .5)
    {
        float keep = smoothstep(1.2,1.5,length(p));
        if (_AmherstLeafCut.w > .5)
        {
            float3 to = _AmherstLeafCut.xyz - GetCameraPositionWS();
            float along = dot(p,to) / max(dot(to,to),.01);
            if (along > 0. && along < .93) keep = min(keep,smoothstep(.6,.95,length(p-to*along)));
        }
        if (keep <= noise) alpha = 0;
    }
    // Add only transmitted direct light to Lit. Never bake it as emission.
    if (transmission > 0)
    {
        Light sun = GetMainLight(TransformWorldToShadowCoord(world));
        through = .3 * transmission * albedo * sun.color * saturate(-dot(n,sun.direction))
            * sun.shadowAttenuation * sun.distanceAttenuation;
    }
#endif
}
#endif
