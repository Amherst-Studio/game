// For the buffer in Patch18.hlsl. The graph includes this file with its pragmas.
#pragma target 4.5
#ifndef UNDER18_INCLUDED
#define UNDER18_INCLUDED
// Ferns, nettles and clover of Under18.cs. Each plant's place is read from the patch's buffer, as for the grass (Patch18.hlsl).
// Mesh: metres, y up, standing on y = 0; normals already lean outwards from the plant, so leaves light softly from both sides.
#include "Assets/Resources/Grass9/Patch18.hlsl"

void UnderVertex18_float(float3 positionOS, float3 normalOS, float instance, UnityTexture2D page, float4 cell, float4 wetTint,
    out float3 position, out float3 normal, out float4 colour)
{
    Tuft18 plant=Read18(instance);
    float2 slope=plant.shape.xy;
    float turn=plant.place.w, own=plant.shape.w;
    float3 root=plant.place.xyz;
    float3 cam=GetCameraPositionWS();
    float alive=Alive18(instance,length(root.xz-cam.xz));
    float3 offset=positionOS*plant.shape.z*alive;
    offset.xz=Turn18(offset.xz,turn);
    float high=max(offset.y,0.);
    // Each leaf bends by where it is itself, so feet part a fern and do not push it over whole.
    float2 push; float squash;
    Bend18(float3(root.x+offset.x,root.y,root.z+offset.z),high,saturate(high/.45),own,.8,push,squash);
    offset.y=offset.y*squash+dot(slope,offset.xz);
    offset.xz+=push;

    // The picture's own green, drawn towards the ground's colour here, with some plants already turning.
    float2 p=float2(root.x,-root.z);
    float3 tint=SAMPLE_TEXTURE2D_LOD(page.tex,sampler_LinearClamp,(p-cell.xy)/144.,1.).rgb*wetTint.rgb;
    float lum=max(dot(tint,float3(.25,.6,.15)),.005);
    float3 leaf=lerp(float3(1,1,1),clamp(tint/lum,.4,1.8),.35)*clamp(lum/.09,.7,1.25);
    leaf*=lerp(float3(.88,.98,.9),float3(1.14,1.,.8),own);
    float old=smoothstep(.62,1.,frac(own*5.3)+.4*(Grass9Noise(p*.23)-.5));
    leaf*=lerp(float3(1,1,1),float3(1.65,1.05,.6),old*.6);

    float3 sun=_ValleySun.xyz, V=normalize(cam-root);
    leaf*=1.+.5*pow(saturate(dot(-V,sun)),3.)*saturate(high/.2)*saturate(sun.y*8.);

    // Lamps and headlights come in low: leaves then take more of the ground's normal, or half of them go black.
    float3 n=normalOS; n.xz=Turn18(n.xz,turn);
    n=normalize(lerp(n,normalize(float3(-slope.x,1,-slope.y)),.75*(1.-saturate(sun.y*8.))));

    colour=float4(max(leaf,0.),lerp(.5,1.,saturate(high/.2)));
    position=TransformWorldToObject(root+offset);
    normal=TransformWorldToObjectNormal(n);
}

void UnderSurface18_float(float4 uv, float4 colour, float3 normalWS, UnityTexture2D leaves, float4 wetTint,
    out float3 baseColor, out float3 surfaceNormal, out float gloss, out float ao, out float alpha)
{
    float4 leaf=SAMPLE_TEXTURE2D(leaves.tex,leaves.samplerstate,uv.xy);
    // A little greyer than the pictures: calm autumn growth.
    baseColor=lerp(leaf.rgb,dot(leaf.rgb,float3(.25,.6,.15)).xxx,.15)*colour.rgb;
    surfaceNormal=normalize(normalWS);
    gloss=lerp(.16,.42,saturate((1.-wetTint.r)*3.));
    ao=colour.a;
    alpha=leaf.a;
}
#endif
