Shader "Amherst/Phone14Glass" {
 // Car panes seen from the seats: a faint tint, the coloured band at the top of the windscreen, a little
 // reflection at a flat angle. Colour and strength of each kind of pane stand in the car's own table.
 Properties { _Colours("Colours",2D)="black"{} }
 SubShader {
  Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-14" "RenderType"="Transparent" }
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
   TEXTURE2D(_Colours);
   SAMPLER(sampler_Colours);
   float4 _ValleyClimate;
   struct A{float3 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;float3 toEye:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;};
   V Vert(A p){
     V o;
     float3 world=TransformObjectToWorld(p.p);
     o.pos=TransformWorldToHClip(world);
     o.toEye=_WorldSpaceCameraPos-GetAbsolutePositionWS(world);
     o.normal=TransformObjectToWorldNormal(p.n);
     o.uv=p.uv;
     return o;
   }
   float4 Frag(V i):SV_Target {
     float gain=lerp(1.,.07,_ValleyClimate.x);
     float4 pane=SAMPLE_TEXTURE2D_LOD(_Colours,sampler_Colours,i.uv,0);
     float flat=pow(1.-saturate(abs(dot(normalize(i.toEye),normalize(i.normal)))),4.);
     float shine=.22*flat;
     float alpha=saturate(pane.a+shine);
     float3 color=(pane.rgb*pane.a+float3(.26,.31,.35)*shine)/max(.001,alpha);
     return float4(color*gain,alpha);
   }
   ENDHLSL
  }
 }
}
