// Lamp light lying on the road. It multiplies what is already there (dst * (1 + pool)), so asphalt grain
// and paint stay visible. The instance matrix holds the slice: x axis = width, z axis = length, position =
// centre; the unused y column carries (start, end) of the slice along the whole pool and a strength.
Shader "Amherst/Fx/CarLampPool" {
 Properties{
  _Tint("Gain",Color)=(1,1,1,1)
  _Shape("0 beam ahead, 1 soft pool",Float)=0
  _Add("Flat lift",Float)=0
 }
 SubShader{
  Tags{"RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-20" "RenderType"="Transparent"}
  Pass{
   Name "ForwardOnly" Tags{"LightMode"="ForwardOnly"}
   ZWrite Off ZTest LEqual Cull Off Blend DstColor One
   Offset -1,-1
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   float4 _Tint,_ValleyFog;
   float _Shape;
   struct A{float3 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float2 pool:TEXCOORD0;float power:TEXCOORD1;};
   V Vert(A a){
     UNITY_SETUP_INSTANCE_ID(a);V o;
     float4x4 m=GetObjectToWorldMatrix();
     float3 data=float3(m._m01,m._m11,m._m21);
     float3 w=TransformObjectToWorld(float3(a.p.x,0,a.p.z));
     o.pos=TransformWorldToHClip(w);
     o.pool=float2(a.p.x*2,lerp(data.x,data.y,a.p.z+.5));
     o.power=data.z*exp(-length(w)*_ValleyFog.a*1.6);
     return o;
   }
   float4 Frag(V i):SV_Target{
     float u=i.pool.x,v=saturate(i.pool.y);
     float a;
     if(_Shape<.5){
       float half=lerp(.34,1,saturate(v*1.6));
       float x=u/half;
       a=exp(-x*x*3.6)*smoothstep(0,.2,v)*(1-smoothstep(.3,1,v))*(1-smoothstep(.5,1,abs(u)));
     }else{
       float2 q=float2(u,(v-.3)*1.7);
       a=exp(-dot(q,q)*2.8)*smoothstep(0,.08,v)*(1-smoothstep(.6,1,v))*(1-smoothstep(.55,1,abs(u)));
     }
     return float4(_Tint.rgb*(a*i.power),0);
   }
   ENDHLSL
  }
 }
}
