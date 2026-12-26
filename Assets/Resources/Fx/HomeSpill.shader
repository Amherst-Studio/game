// Light that lands: porch lamps and lit front windows. A box around the light is drawn from the inside; the
// shader reads the depth buffer, finds the surface behind each pixel (wall, porch floor, step, lawn, walk) and
// lights it. Nothing can float (no surface, no light) and the light only leaves into the half space in front of
// its own wall. Instance matrix: column 3 position, column 0 outward direction, column 1 colour,
// column 2 (radius, how much reaches back to its own wall, gain on what is already there).
//   result = added warm wash + what was there * (1 + gain)
Shader "Amherst/Fx/HomeSpill" {
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-30" "RenderType"="Transparent"}
  Pass{
   Name "Forward" Tags{"LightMode"="UniversalForwardOnly"}
   ZWrite Off ZTest GEqual Cull Front Blend One SrcAlpha, Zero One
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma instancing_options assumeuniformscaling nolightprobe nolightmap nolodfade
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   float4 _ValleyFog;
   struct A{float3 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;nointerpolation float3 lamp:TEXCOORD0;nointerpolation float3 ahead:TEXCOORD1;
            nointerpolation float3 tint:TEXCOORD2;nointerpolation float3 shape:TEXCOORD3;};
   V Vert(A a){
     UNITY_SETUP_INSTANCE_ID(a);V o;
     float4x4 m=GetObjectToWorldMatrix();                 // column 3 is a world position
     o.lamp=m._m03_m13_m23-_WorldSpaceCameraPos;          // from the camerao.ahead=float3(m._m00,m._m10,m._m20);
     o.tint=float3(m._m01,m._m11,m._m21);o.shape=float3(m._m02,m._m12,m._m22);
     o.pos=TransformWorldToHClip(o.lamp+_WorldSpaceCameraPos+a.p*o.shape.x);
     return o;
   }
   float4 Frag(V i):SV_Target{
     float2 screen=i.pos.xy/_ScaledScreenParams.xy;
     float depth=SampleSceneDepth(screen);
     if(depth==UNITY_RAW_FAR_CLIP_VALUE)discard;
     float3 p=ComputeWorldSpacePosition(screen,depth,UNITY_MATRIX_I_VP)-_WorldSpaceCameraPos;
     float3 d=p-i.lamp;
     float radius=i.shape.x,dist2=dot(d,d);
     float reach=saturate(1.-dist2/(radius*radius));
     float side=saturate(dot(d,i.ahead)*1.8+i.shape.y);
     float fall=reach*reach*side;
     if(fall<=.0005)discard;
     float3 n=normalize(cross(ddy(p),ddx(p)));
     if(dot(n,p)>0.)n=-n;
     float facing=saturate(dot(n,-d*rsqrt(max(dist2,.0004))));
     float light=fall*(.3+.7*facing)*(1.6/(1.+dist2*.22))*exp(-length(p)*_ValleyFog.a);
     return float4(i.tint*light,1.+i.shape.z*light);
   }
   ENDHLSL
  }
 }
}
