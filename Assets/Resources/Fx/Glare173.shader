Shader "Amherst/Glare173" {
 Properties { _Profile("Lamp profile",Float)=0 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   Tags { "LightMode"="UniversalForwardOnly" }
   ZWrite Off ZTest LEqual Cull Off
   Blend One One, Zero One
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float _Profile;
   CBUFFER_END
   struct A { float3 p:POSITION; float2 uv:TEXCOORD0; float3 center:TEXCOORD1; float4 tint:COLOR; };
   struct V { float4 pos:SV_POSITION; float2 xy:TEXCOORD0; float3 light:TEXCOORD1; };
   float Visibility(float2 uv,float depth){
    float scene=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
    return smoothstep(0,.075,scene-depth);
   }
   V Vert(A a){
    V o;
    o.pos=TransformObjectToHClip(a.p);
    o.xy=a.uv*2-1;
    // A hidden lens must not leave a crescent around the occluder.
    float4 center=TransformObjectToHClip(a.center);
    float2 uv=ComputeScreenPos(center).xy/max(.001,center.w);
    o.light=a.tint.rgb*a.tint.a*Visibility(uv,center.w);
    return o;
   }
   float4 Frag(V i):SV_Target{
    float d=dot(i.xy,i.xy), edge=saturate(1-d);
    float gain;
    if(_Profile>1.5) gain=edge*edge/(1+320*d);
    else if(_Profile>.5){
     float t=saturate(1-sqrt(d));
     gain=(exp(-26*d)*edge+.2*t*t*t)/1.2;
    }else gain=(exp(-26*d)+.13*exp(-4.5*d))*edge/1.13;
    float3 light=i.light*gain*Visibility(GetNormalizedScreenSpaceUV(i.pos),i.pos.w);
    // Stable noise vanishes with the light, including at the rim.
    float noise=frac(52.982*frac(dot(i.pos.xy,float2(.06711056,.00583715))))-.5;
    return float4(light+noise*min(light*.12,.0012),0);
   }
   ENDHLSL
  }
 }
}
