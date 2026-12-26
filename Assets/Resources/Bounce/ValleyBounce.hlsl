// World-space bounce light and sky occlusion (BounceField.cs). The field is a small grid around the player:
// per texel the light thrown up by the ground, the light thrown sideways by walls, and how much sky is seen.
// Where URP brings its own live bounced light (_SCREEN_SPACE_IRRADIANCE), the field only holds back the sky's mirror image.
// Also the matte finish: less sky mirrored on rough things, and a little roughness variation.
#ifndef VALLEY_BOUNCE_INCLUDED
#define VALLEY_BOUNCE_INCLUDED
#if defined(TOWN_FORWARD)
TEXTURE3D(_BounceUp);     // rgb: ground radiance (nits), a: sky visibility
TEXTURE3D(_BounceSide);   // rgb: wall radiance (nits)
TEXTURE2D(_BounceBase);   // r: ground height, gb: direction towards the lit walls
float4 _BounceFrame;      // x,z of the grid corner (world), 1/size, 1 when the field is on
float4 _BounceGain;       // x: ground bounce, y: wall bounce, z: sky occlusion, w: matte finish

float ValleyHash(float2 p){ float3 a=frac(float3(p.xyx)*.1031); a+=dot(a,a.yzx+33.33); return frac((a.x+a.y)*a.z); }
float ValleyNoise(float2 p){
    float2 a=floor(p),b=frac(p); b=b*b*(3.-2.*b);
    return lerp(lerp(ValleyHash(a),ValleyHash(a+float2(1,0)),b.x),lerp(ValleyHash(a+float2(0,1)),ValleyHash(a+1),b.x),b.y);
}

// Sun shadows beyond the last shadow cascade (Light14Far.cs): a height field holds, for every four metres round the
// player, how high the shade of the ground, the buildings and the trees reaches.
TEXTURE2D(_L14Far);        // r: shade of ground and buildings, g: shade of crowns, metres above _L14FarBase.x
float4 _L14FarFrame;       // corner x,z (world), 1/size, strength (0: off)
float4 _L14FarBase;        // x: base height, y: metres over which a shadow edge fades, z: crown opacity
float TownFarShade(float3 world, float3 n) {
    if (_L14FarFrame.w <= 0.) return 1.;
    float past = GetMainLightShadowFade(world);
    if (past <= 0.) return 1.;
    float2 uv = (world.xz + n.xz * 3. - _L14FarFrame.xy) * _L14FarFrame.z;
    float2 edge = saturate(min(uv, 1. - uv) * 12.);
    float fade = edge.x * edge.y * _L14FarFrame.w * past;
    if (fade <= 0.) return 1.;
    float2 top = SAMPLE_TEXTURE2D_LOD(_L14Far, sampler_LinearClamp, uv, 0).rg;
    float y = world.y - _L14FarBase.x;
    float shade = saturate((top.r - y) / max(_L14FarBase.y, .01));
    shade = max(shade, saturate((top.g - y) / (_L14FarBase.y + 2.)) * _L14FarBase.z);
    return 1. - shade * fade;
}

void ValleyBounceApply(float3 world, inout TownSurf s) {
    float3 n = s.normal;
    #if !defined(SURF_WATER) && !defined(SURF_FALLS)
    if (_BounceGain.w > 0.) {
        // Roughness varies over a metre or so, and matte things mirror little of the sky at a slant.
        float vary = ValleyNoise(world.xz * 1.7 + world.y * 1.3) - .5;
        float smooth = s.smoothness;
        s.smoothness = saturate(smooth + vary * .09 * _BounceGain.w * step(smooth, .55));
        float matte = 1. - saturate((smooth - .12) / .48);
        s.mirror *= lerp(1., .4, matte * _BounceGain.w * (1. - s.metallic));
    }
    #endif
    if (_BounceFrame.w <= 0.) return;
    // Sampled a little out along the normal, so a wall reads the air in front of it and not its own footprint.
    float3 at = world + float3(n.x, 0, n.z) * 1.3;
    float2 uv = (at.xz - _BounceFrame.xy) * _BounceFrame.z;
    float2 edge = saturate(min(uv, 1. - uv) * 10.);
    float fade = edge.x * edge.y;
    if (fade <= 0.) return;
    float4 base = SAMPLE_TEXTURE2D_LOD(_BounceBase, sampler_LinearClamp, uv, 0);
    float h = max(world.y + n.y * .4 - base.r, 0.);
    // Layers stand 0.2, 1.6, 3.4, 6 and 11 m above the ground.
    float layer = h < 1.6 ? saturate((h - .2) / 1.4) : h < 3.4 ? 1. + (h - 1.6) / 1.8 : h < 6. ? 2. + (h - 3.4) / 2.6 : 3. + saturate((h - 6.) / 5.);
    float3 st = float3(uv, (layer + .5) / 5.);
    float4 up = SAMPLE_TEXTURE3D_LOD(_BounceUp, sampler_LinearClamp, st, 0);
    s.mirror *= lerp(1., up.a, .8 * fade * step(.001, _BounceGain.z));
    #if !defined(_SCREEN_SPACE_IRRADIANCE)
        float3 side = SAMPLE_TEXTURE3D_LOD(_BounceSide, sampler_LinearClamp, st, 0).rgb;
        float above = 1. - saturate((h - 9.) / 6.);
        float occlusion = s.occlusion;
        // Sky occlusion: the ambient light loses what trees, eaves and walls hide.
        s.occlusion *= lerp(1., up.a, _BounceGain.z * fade);
        // A plane of ground seen from a surface with normal n fills (1-n.y)/2 of what it sees.
        float ground = lerp(.5 * (1. - n.y), .12, saturate(n.y) * .5);   // up-facing leaves and clothes keep a trace
        float facing = saturate(.55 + .75 * dot(n.xz, base.gb)) * (1. - .6 * saturate(n.y));
        float3 light = up.rgb * ground * _BounceGain.x + side * facing * _BounceGain.y;
        s.emission += light * TownNits() * s.albedo * ((1. - s.metallic) * occlusion * fade * above);
    #endif
}
#endif
#endif
