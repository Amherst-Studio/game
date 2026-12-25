// Night light imposters: camera-facing coronas and ground light pools, one additive draw.
// Every instance is described by its instance matrix alone, so no per-instance properties are needed:
//   column 3  world position of the light (corona) or of the ground point (pool)
//   column 0  (radius in metres, a, b)   corona: a = pull toward the camera in metres, b = stretch along screen up
//                                         pool:   a,b = ground slope normal x,z with y taken as 1
//   column 1  colour, display referred (1 = paper white before tonemapping), already faded by the caller
//   column 2  (mode, 0, 1)                mode 0 corona, 1 ground pool
// The colour is written without the exposure multiplier, so a lamp reads the same on screen whatever
// exposure the clock has chosen: the caller fades it with Valley.Night.
Shader "Amherst/Fx/NightGlow" {
 Properties{_Gain("Gain",Float)=1}
 SubShader{
  Tags{"RenderPipeline"="HDRenderPipeline" "Queue"="Transparent+40" "RenderType"="Transparent"}
  Pass{
   Name "ForwardOnly" Tags{"LightMode"="ForwardOnly"}
   ZWrite Off ZTest LEqual Cull Off Blend One One
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma instancing_options assumeuniformscaling nolightprobe nolightmap nolodfade
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   float _Gain;
   float4 _ValleyFog;
   struct A{float3 p:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float3 uv:TEXCOORD0;float3 tint:TEXCOORD1;};
   V Vert(A a){
     UNITY_SETUP_INSTANCE_ID(a);
     V o;
     float4x4 m=GetObjectToWorldMatrix();            // translation is camera relative
     float3 anchor=m._m03_m13_m23;
     float radius=max(m._m00,.001);
     float2 extra=float2(m._m10,m._m20);
     float3 tint=float3(m._m01,m._m11,m._m21);
     float mode=m._m02;
     float dist=max(length(anchor),.05);
     float3 w;
     if(mode<.5){
       // One pixel at this distance, in metres. Far lamps never fall below about a pixel and a half:
       // they keep part of their energy instead, so a distant street still reads as a string of lights.
       float pixel=dist*2./(abs(UNITY_MATRIX_P._m11)*max(_ScreenSize.y,1.));
       float shown=max(radius,pixel*3.2);
       tint*=max(radius/shown,.22);
       float3 right=UNITY_MATRIX_V[0].xyz,up=UNITY_MATRIX_V[1].xyz;
       float3 toward=-anchor/dist;
       w=anchor+toward*min(extra.x,dist*.5)+(right*a.p.x+up*a.p.y*(1.+extra.y))*shown*2.;
     }else{
       float3 n=normalize(float3(extra.x,1.,extra.y));
       float3 t=normalize(cross(n,float3(0.,0.,1.)));
       float3 b=cross(t,n);
       w=anchor+(t*a.p.x+b*a.p.y)*radius*2.;
     }
     o.pos=TransformWorldToHClip(w);
     o.uv=float3(a.uv*2.-1.,mode);
     o.tint=tint*_Gain*exp(-dist*_ValleyFog.a);
     return o;
   }
   float4 Frag(V i):SV_Target{
     float d=length(i.uv.xy);
     float shape;
     if(i.uv.z<.5){
       float core=exp(-d*d*26.);
       float halo=saturate(1.-d);
       shape=core+halo*halo*halo*.2;
     }else{
       float k=saturate(1.-d*d);
       shape=k*k;
     }
     return float4(i.tint*shape,1.);
   }
   ENDHLSL
  }
 }
}
