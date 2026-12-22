Shader "Amherst/FieldWire" {
 SubShader {
  Tags {"RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-24" "RenderType"="Transparent"}
  Pass {
   Name "ForwardOnly"
   Tags { "LightMode"="ForwardOnly" }
   ZWrite Off ZTest LEqual Cull Off
   Blend Zero OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   struct A {float3 p:POSITION; float2 uv:TEXCOORD0;};
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
   V Vert(A p){
      V v; v.pos=TransformObjectToHClip(p.p);v.uv=p.uv;return v;
   }
   float4 Frag(V f):SV_Target {
     // Integrate a periodic stripe over the footprint in both directions.
     // At distance return its average coverage, suppressing moire on pans.
     float2 p=float2(f.uv.x+f.uv.y,f.uv.x-f.uv.y);
     float2 w=max(fwidth(p),.001);
     const float thickness=.092;
     float2 a=p-.5*w,b=p+.5*w;
     float2 c=(thickness*(floor(b)-floor(a))+min(frac(b),thickness)-min(frac(a),thickness))/w;
     c=lerp(c,thickness.xx,smoothstep(.65,1.65,w));
     return float4(0.,0.,0.,.94*saturate(c.x+c.y-c.x*c.y));
   }
   ENDHLSL
  }
 }
}
