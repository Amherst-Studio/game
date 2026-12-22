Shader "Amherst/TireShade" {
 SubShader {
  Tags {"RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-29" "RenderType"="Transparent"}
  Pass {
   Name "ForwardOnly"
   Tags { "LightMode"="ForwardOnly" }
   ZWrite Off ZTest LEqual Cull Off
   Blend Zero OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   struct A{float3 p:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float2 local:TEXCOORD0;};
   V Vert(A p){
     UNITY_SETUP_INSTANCE_ID(p);
     V o;o.pos=TransformObjectToHClip(p.p);o.local=p.uv;
     return o;
   }
   float4 Frag(V i):SV_Target {
     float2 p=abs(i.local);
     float2 q=max(p-float2(.51,.69),0.)*float2(1.1,2.1);
     float body=1.-smoothstep(.11,.89,length(q));
     float tire=1.-smoothstep(.052,.244,length((p-float2(.849,.595))*float2(1.,1.61)));
     return float4(0.,0.,0.,body*.48+tire*.42);
   }
   ENDHLSL
  }
 }
}
