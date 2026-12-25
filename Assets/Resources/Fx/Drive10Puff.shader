// Tyre smoke, dust and spray: camera facing soft cards. The instance matrix holds the position,
// the half size (m00) and the opacity (m11). _Tint is written as seen on screen.
Shader "Amherst/Fx/Drive10Puff" {
 Properties{_Tint("Tint",Color)=(1,1,1,1)}
 SubShader{
  Tags{"RenderPipeline"="HDRenderPipeline" "Queue"="Transparent+8" "RenderType"="Transparent"}
  Pass{
   Name "ForwardOnly" Tags{"LightMode"="ForwardOnly"}
   ZWrite Off ZTest LEqual Cull Off Blend One OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   float4 _Tint,_ValleyFog;
   struct A{float3 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float alpha:TEXCOORD1;float seed:TEXCOORD2;};
   V Vert(A a){
     UNITY_SETUP_INSTANCE_ID(a);V o;
     float3 c=TransformObjectToWorld(float3(0,0,0));
     float size=length(TransformObjectToWorld(float3(1,0,0))-c);
     o.alpha=length(TransformObjectToWorld(float3(0,1,0))-c);
     float3 w=c+(UNITY_MATRIX_V[0].xyz*a.p.x+UNITY_MATRIX_V[1].xyz*a.p.y)*size;
     o.pos=TransformWorldToHClip(w);o.uv=a.p.xy;
     o.seed=frac(o.alpha*913.7)*7+size*3.1;
     o.alpha*=saturate((length(c)-1.2)*.6)*exp(-length(c)*_ValleyFog.a*.6);
     return o;
   }
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
     return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
   float4 Frag(V i):SV_Target{
     float lump=Noise(i.uv*2.3+i.seed)*.65+Noise(i.uv*5.1+i.seed*2)*.35;
     float a=saturate((1-length(i.uv))*1.5);
     a=saturate(a*a*(lump*1.5+.15))*i.alpha;
     float3 lit=_Tint.rgb*(.86+.24*lump+.1*i.uv.y);
     return float4(lit*a,a);
   }
   ENDHLSL
  }
 }
}
