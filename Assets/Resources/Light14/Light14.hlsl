// Light14: sun shadows beyond the last shadow cascade (Light14Far.cs). A height field holds, for every four
// metres round the player, how high the shade of the ground, the buildings and the trees reaches; a surface below
// that height has no sun. The sun's own shadow maps hand over exactly where their last sphere ends.
#ifndef LIGHT14_INCLUDED
#define LIGHT14_INCLUDED
TEXTURE2D(_L14Far);        // r: shade of ground and buildings, g: shade of crowns, metres above _L14FarFrame.w's base
float4 _L14FarFrame;       // corner x,z (world), 1/size, strength (0: off)
float4 _L14FarSun;         // direction to the sun, sunlight over skylight on level ground
float4 _L14FarBase;        // x: base height, y: metres over which a shadow edge fades, z: crown opacity
void Light14Far(float3 positionRWS,inout SurfaceData surfaceData)
{
    if (_L14FarFrame.w <= 0.0) return;
    float4 last = _HDDirectionalShadowData[0].sphereCascades[max((int)_CascadeShadowCount - 1, 0)];
    float3 off = positionRWS - last.xyz;
    if (dot(off, off) <= last.w) return;
    float3 world = GetAbsolutePositionWS(positionRWS);
    float3 n = surfaceData.normalWS;
    float2 uv = (world.xz + n.xz * 3.0 - _L14FarFrame.xy) * _L14FarFrame.z;
    float2 edge = saturate(min(uv, 1.0 - uv) * 12.0);
    float fade = edge.x * edge.y * _L14FarFrame.w;
    if (fade <= 0.0) return;
    float2 top = SAMPLE_TEXTURE2D_LOD(_L14Far, s_linear_clamp_sampler, uv, 0).rg;
    float y = world.y - _L14FarBase.x;
    float shade = saturate((top.r - y) / _L14FarBase.y);
    shade = max(shade, saturate((top.g - y) / (_L14FarBase.y + 2.0)) * _L14FarBase.z) * fade;
    // The light loop adds the sun without a shadow out here, so its share is taken out of the surface colour.
    float ndl = saturate(dot(n, _L14FarSun.xyz));
#ifdef _MATERIAL_FEATURE_TRANSMISSION
    ndl = max(ndl, 0.45);
#endif
    float sun = _L14FarSun.w * ndl;
    float left = ((1.0 - shade) * sun + 1.0) / (sun + 1.0);
    surfaceData.baseColor *= left;
    surfaceData.specularOcclusion *= left;
}
#endif
