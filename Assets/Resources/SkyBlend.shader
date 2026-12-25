// DayCycle: writes one face of the blended sky cube (photographed skies + twilight and night gradients).
Shader "Hidden/Amherst/SkyBlend" {
 SubShader {
  Cull Off ZTest Always ZWrite Off
  Pass {
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   TEXTURECUBE(_Day); TEXTURECUBE(_Sunset); TEXTURECUBE(_Over);
   SAMPLER(sampler_Day);
   float4 _DayGain,_SunsetGain,_OverGain,_Zenith,_Horizon,_Glow,_SunAz;
   float _Face,_Cloud,_Scale;
   struct V{float4 pos:SV_POSITION;float2 p:TEXCOORD0;};
   V Vert(uint id:SV_VertexID){
     V o;float2 p=float2((id<<1)&2,id&2)*2.-1.;
     o.pos=float4(p,0,1);o.p=float2(p.x,-p.y);return o;
   }
   float4 Frag(V i):SV_Target{
     float u=i.p.x,v=i.p.y;
     int f=(int)(_Face+.5);
     float3 d=f==0?float3(1,-v,-u):f==1?float3(-1,-v,u):f==2?float3(u,1,v):f==3?float3(u,-1,-v):f==4?float3(u,-v,1):float3(-u,-v,-1);
     d=normalize(d);
     // The HDRI sky is turned 65 degrees; this is the world direction that looks up this texel.
     float3 w=float3(.4226*d.x-.9063*d.z,d.y,.9063*d.x+.4226*d.z);
     float3 day=SAMPLE_TEXTURECUBE_LOD(_Day,sampler_Day,d,0).rgb;
     float3 c=day*_DayGain.rgb
             +SAMPLE_TEXTURECUBE_LOD(_Sunset,sampler_Day,d,0).rgb*_SunsetGain.rgb
             +SAMPLE_TEXTURECUBE_LOD(_Over,sampler_Day,d,0).rgb*_OverGain.rgb;
     float3 grad=lerp(_Horizon.rgb,_Zenith.rgb,pow(saturate(w.y),.5));
     grad*=lerp(1.,.45,saturate(-w.y*7.));
     float l=dot(day,float3(.3,.5,.2));
     grad*=1.+_Cloud*(l/(l+.5)-.4);
     float toward=dot(normalize(w.xz+.0001),_SunAz.xz)*.5+.5;
     float3 glow=_Glow.rgb*(pow(toward,5.)*.85+.15)*exp(-abs(w.y)*5.);
     return float4(min((c+grad+glow)*_Scale,60000.),1);
   }
   ENDHLSL
  }
 }
}
