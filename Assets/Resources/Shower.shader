Shader "Amherst/Shower" {
 Properties { _Rain("Rain", Range(0,1))=0 }
 SubShader {
   Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
   Pass {
    Name "ForwardOnly"
    Tags { "LightMode"="ForwardOnly" }
    ZWrite Off ZTest LEqual Cull Off
    Blend SrcAlpha OneMinusSrcAlpha
    HLSLPROGRAM
    #pragma target 4.5
    #pragma vertex Vert
    #pragma fragment Frag
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    float _Rain;
    struct V{float4 pos:SV_POSITION;float3 data:TEXCOORD0;};
    V Vert(float3 positionOS:POSITION,float2 uv:TEXCOORD0){
      V o;
      o.pos=TransformObjectToHClip(positionOS);
      o.data=float3(uv,length(positionOS));return o;
    }
    float4 Frag(V i):SV_Target {
      float d=i.data.z;
      float a=smoothstep(.85,3.,d)*(1-smoothstep(10.,17.,d));
      float w=saturate(1-i.data.y-abs(i.data.x))*smoothstep(0.,.2,i.data.y);
      return float4(.61,.73,.88,w*a*_Rain*.65);
    }
    ENDHLSL
   }
 }
}
