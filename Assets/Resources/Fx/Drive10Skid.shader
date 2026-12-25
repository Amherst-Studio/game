// Tyre marks: darkens what is under it (multiply), so it sits right in any light. Vertex colour is the
// mark's tint and strength, uv is (across, metres along), uv1 the time it was laid.
Shader "Amherst/Fx/Drive10Skid" {
 Properties{_Drive10Now("Now",Float)=0}
 SubShader{
  Tags{"RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-20" "RenderType"="Transparent"}
  Pass{
   Name "ForwardOnly" Tags{"LightMode"="ForwardOnly"}
   ZWrite Off ZTest LEqual Cull Off Blend DstColor Zero
   Offset -1,-2
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   float _Drive10Now;float4 _ValleyFog;
   struct A{float3 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;float born:TEXCOORD1;};
   struct V{float4 pos:SV_POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;float fade:TEXCOORD1;};
   V Vert(A a){
     V o;
     float3 w=TransformObjectToWorld(a.p);
     o.pos=TransformWorldToHClip(w);o.c=a.c;o.uv=a.uv;
     o.fade=(1-smoothstep(60,150,_Drive10Now-a.born))*exp(-length(w)*_ValleyFog.a*.6);
     return o;
   }
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float4 Frag(V i):SV_Target{
     float x=i.uv.x;
     float edge=smoothstep(0,.16,x)*smoothstep(0,.16,1-x);
     float groove=1-.45*smoothstep(.55,.9,cos(x*25.13));      // tread grooves
     float grain=.72+.55*Hash(floor(float2(x*14,i.uv.y*22)));
     float a=saturate(i.c.a*edge*groove*grain*i.fade*.92);
     return float4(lerp(float3(1,1,1),i.c.rgb,a),1);
   }
   ENDHLSL
  }
 }
}
