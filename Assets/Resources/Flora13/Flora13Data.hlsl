#ifndef PLANT_LIT_INCLUDED
#define PLANT_LIT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _PlantWind, _AmherstLeafCut;
float _DisableNearFade, _TreeSway;
// _Tree of the material: 0 sways as _Flora says, 1 a Trees18 tree (leaves and wood), -1 a tree that lies on the ground (stays still).

// A gentle sway without any branch data in the models: everything follows from the place in the tree.
//   trunk   the whole tree leans with the wind, more with height, each tree in its own time
//   boughs  parts far from the trunk rise and fall in slow waves
//   leaves  a small flutter on top
// Wood and leaves of the trees (_Flora, _Tree) share the first two, so no leaf leaves its branch, and shadows and
// depth use the same function. A tree that has been knocked over (_Tree -1) stands still.
void PlantPosition_float(float3 positionOS, float leaf, out float3 result)
{
    float3 world = TransformObjectToWorld(positionOS);
    if (_TreeSway > 0 && _Tree > -.5)
    {
        float3 root = TransformObjectToWorld(float3(0,0,0)), off = world - root;
        float height = max(0, off.y), wind = min(length(_PlantWind.xy), 4.), t = _Time.y;
        float2 dir = _PlantWind.xy / max(length(_PlantWind.xy), .01);
        float3 move = 0;
        if (_Flora > .5 || _Tree > .5)
        {
            float own = dot(root.xz, float2(.31,.23));
            float lean = wind * (.006 + .008 * _PlantWind.z) * height * height / (height + 6.);
            move.xz = lean * (dir * (.4 + .6 * sin(t * 1.1 + own)) + float2(-dir.y,dir.x) * .35 * sin(t * .83 + own * 1.7));
            float bough = wind * (.004 + .005 * _PlantWind.z) * length(off.xz) * saturate(height * .5);
            float wave = t * 1.9 + own * 2. + dot(off, float3(.9,.55,.8));
            move.y += bough * sin(wave);
            move.xz += dir * bough * .5 * sin(wave * .73 + 1.);
        }
        float flutter = wind * (.004 + .006 * _PlantWind.z) * saturate(height) * leaf;
        move.xz += dir * flutter * sin(t * 4.7 + dot(world, float3(2.1,1.3,1.7)));
        world += move * _TreeSway;
    }
    result = TransformWorldToObject(world);
}

void PlantSurface_float(float3 world, float3 normalWS, float3 tangentWS, float3 bitangentWS,
    float4 uv, float4 data, UnityTexture2D atlas, UnityTexture2D bump, float4 tint,
    float scale, float gloss, float cutoff, float transmission, float flora,
    float4 ceiling, float4 band, float lift,
    out float3 albedo, out float3 n, out float smoothness, out float alpha,
    out float threshold, out float3 through, out float3 specular)
{
    float4 texel = SAMPLE_TEXTURE2D(atlas.tex, atlas.samplerstate, uv.xy) * tint;
    albedo = texel.rgb;
    alpha = texel.a;
    threshold = cutoff;
    smoothness = gloss * saturate(ceiling.z);
    n = SafeNormalize(normalWS);
    through = 0;
    // Rough cards and bark mirror only a share of the sky (ceiling.z). URP Lit has no such factor, but the reflected sky is
    // reflectivity (the Specular colour) at the front and smoothness + reflectivity at a slant, so the share goes into both.
    // The same inputs also feed the direct highlight of sun and lamps, so that is cut too (the old shader kept it).
    // Adding the sun part back changed the mean brightness by under 1 % at 10:00 and 16:00, and where it showed it paled the
    // sunlit rim of a yellow crown. So it stays out.
    specular = .04 * saturate(ceiling.z);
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

// The wood of the Trees18 trees (WoodLit.shadergraph, which moves with PlantPosition above): the picture of URP's Lit with a
// base map and a normal map, never dissolved near the lens. The arguments are those of PlantSurface, so that both graphs
// have the same node; only the textures, the scale and the gloss are used.
void WoodSurface_float(float3 world, float3 normalWS, float3 tangentWS, float3 bitangentWS,
    float4 uv, float4 data, UnityTexture2D atlas, UnityTexture2D bump, float4 tint,
    float scale, float gloss, float cutoff, float transmission, float flora,
    float4 ceiling, float4 band, float lift,
    out float3 albedo, out float3 n, out float smoothness, out float alpha,
    out float threshold, out float3 through, out float3 specular)
{
    albedo = (SAMPLE_TEXTURE2D(atlas.tex, atlas.samplerstate, uv.xy) * tint).rgb;
    float3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(bump.tex,bump.samplerstate,uv.xy),scale);
    n = SafeNormalize(tangentWS * ts.x + bitangentWS * ts.y + SafeNormalize(normalWS) * ts.z);
    smoothness = gloss;
    alpha = 1;
    threshold = 0;
    through = 0;
    specular = .04;
}
#endif
