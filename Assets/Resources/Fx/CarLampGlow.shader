// Camera facing lamp glow, one instance per lamp. The instance matrix holds the lamp position, the direction
// the lamp faces (+z) and a size multiplier (length of x). _Tint is written as seen on screen.
Shader "Amherst/Fx/CarLampGlow" {
 Properties{
  _Tint("Tint",Color)=(1,1,1,1)
  _Size("Half size in metres",Float)=.4
  _MinAngle("Smallest half size per metre of distance",Float)=.0045
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent"}
  Pass{
   Name "Forward" Tags{"LightMode"="UniversalForwardOnly"}
   ZWrite Off ZTest LEqual Cull Off Blend One One
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial) float4 _Tint;float _Size,_MinAngle; CBUFFER_END
   float4 _ValleyFog;
   struct A{float3 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float power:TEXCOORD1;};
   V Vert(A a){
     UNITY_SETUP_INSTANCE_ID(a);V o;
     float3 foot=TransformObjectToWorld(float3(0,0,0));
     float3 c=foot-_WorldSpaceCameraPos;                  // from the camera
     float3 ahead=TransformObjectToWorld(float3(0,0,1))-foot;
     float scale=length(TransformObjectToWorld(float3(1,0,0))-foot);
     float3 dir=normalize(ahead);
     float d=max(length(c),.01);
     float3 toEye=-c/d;
     float facing=smoothstep(-.02,.5,dot(dir,toEye));
     float size=_Size*scale;
     float grown=max(size,d*_MinAngle);
     // Pull the sprite out of the body it sits on, keeping the same size on screen.
     float push=min(.32,d*.4);
     float near=(d-push)/d;
     float3 w=c+toEye*push;
     float3 right=UNITY_MATRIX_V[0].xyz,up=UNITY_MATRIX_V[1].xyz;
     w+=(right*a.p.x+up*a.p.y)*(grown*near*(facing>0?1:0));
     o.pos=TransformWorldToHClip(w+_WorldSpaceCameraPos);
     o.uv=a.p.xy;
     o.power=facing*sqrt(saturate(size/grown))*exp(-d*_ValleyFog.a*.7);
     return o;
   }
   float4 Frag(V i):SV_Target{
     float r2=dot(i.uv,i.uv);
     float a=(exp(-r2*26)+.13*exp(-r2*4.5))*saturate(1-r2);
     return float4(_Tint.rgb*(a*i.power),0);
   }
   ENDHLSL
  }
 }
}
