// The skybox of the running game: DayCycle's sky cube, and the sun's disc on it.
Shader "Amherst/TownSky" {
 Properties { [NoScaleOffset] _Tex("Sky cube",Cube)="black"{} _SunInk("Sun",Vector)=(0,0,0,0) _SunAt("Sun direction",Vector)=(0,1,0,0) }
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Cull Off ZWrite Off
  Pass {
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURECUBE(_Tex); SAMPLER(sampler_Tex);
   CBUFFER_START(UnityPerMaterial)
   float4 _SunInk,_SunAt;
   CBUFFER_END
   struct A{float3 p:POSITION;};
   struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;};
   V Vert(A a){V o;o.pos=TransformObjectToHClip(a.p);o.w=a.p;return o;}
   float4 Frag(V i):SV_Target{
     float3 w=normalize(i.w);
     float3 d=float3(.4226*w.x+.9063*w.z,w.y,-.9063*w.x+.4226*w.z);
     float3 c=SAMPLE_TEXTURECUBE_LOD(_Tex,sampler_Tex,d,0).rgb;
     float away=length(w-_SunAt.xyz);                      // radians, near the sun; the disc is .0047 wide, a little more here
     c+=_SunInk.rgb*(1.-smoothstep(.0055,.0075,away))+_SunInk.rgb*.004*exp(-away*28.);
     return float4(c,1);
   }
   ENDHLSL
  }
 }
}
