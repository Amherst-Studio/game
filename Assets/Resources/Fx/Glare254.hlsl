#ifndef AMHERST_GLARE254_INCLUDED
#define AMHERST_GLARE254_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

float Glare254Visible(float4 screen)
{
#ifdef SHADERGRAPH_PREVIEW
    return 1;
#else
    float scene = LinearEyeDepth(SampleSceneDepth(screen.xy / max(.001, screen.w)), _ZBufferParams);
    return smoothstep(0, .075, scene - screen.w);
#endif
}

void Glare254Lens_float(float4 Center, float4 Tint, out float4 Radiance254)
{
    // All four corners test the lens so a hidden bulb leaves no crescent.
    float4 screen = ComputeScreenPos(TransformObjectToHClip(Center.xyz));
    Radiance254 = float4(Tint.rgb * Tint.a * Glare254Visible(screen), 0);
}

void Glare254Card_float(float4 UV, float4 Screen, float4 Radiance254, float Profile,
                        out float3 RGB, out float Alpha)
{
    float2 xy = UV.xy * 2 - 1;
    float d=dot(xy,xy), edge=saturate(1-d);
    float gain;
    if(Profile>1.5) gain=edge*edge/(1+320*d);
    else if(Profile>.5){
     float t=saturate(1-sqrt(d));
     gain=(exp(-26*d)*edge+.2*t*t*t)/1.2;
    }else gain=(exp(-26*d)+.13*exp(-4.5*d))*edge/1.13;
    float3 light = Radiance254.rgb * gain * Glare254Visible(Screen);
    float2 pixel = Screen.xy * GetScaledScreenParams().xy / max(.001, Screen.w);
    float noise = frac(52.982 * frac(dot(pixel, float2(.06711056, .00583715)))) - .5;
    light += noise * min(light * .12, .0012);

    // URP adds alpha too. Use the smallest normal half, increasing only to keep HDR in range.
    float peak = max(light.r, max(light.g, light.b));
    float weight = max(1.0 / 16384, peak / 32768);
    Alpha = peak > 0 ? weight : 0;
    RGB = light / weight;
}
#endif
