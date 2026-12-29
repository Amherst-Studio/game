// Fog on a multiply card would darken the road even outside the beam.
Shader "Amherst/RoadMultiply" {
 Properties { _BaseMap("Shape",2D)="white"{} }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass {
   Name "ForwardOnly"
   Tags { "LightMode"="UniversalForwardOnly" }
   ZWrite Off ZTest LEqual Cull Off
   Blend DstColor Zero, Zero One
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   struct A{float3 p:POSITION;float2 uv:TEXCOORD0;float4 col:COLOR;};
   struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 col:COLOR;};
   V Vert(A a){V o;o.pos=TransformObjectToHClip(a.p);o.uv=a.uv;o.col=a.col;return o;}
   float4 Frag(V i):SV_Target{
     float a=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a*i.col.a;
     return float4(lerp(float3(1,1,1),i.col.rgb,a),1);
   }
   ENDHLSL
  }
 }
}
