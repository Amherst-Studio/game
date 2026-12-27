// DayCycle: writes one face of the sky cube from two photographed clear skies (their suns cut out), a photographed grey sky,
// gradients for clear air, twilight and night, and the sun's disc. Values are already divided by _TownNits.
Shader "Hidden/Amherst/SkyBlend" {
 SubShader {
  Cull Off ZTest Always ZWrite Off
  Pass {
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   TEXTURE2D(_Day); TEXTURE2D(_Sunset); TEXTURECUBE(_Over);
   SAMPLER(sampler_Day); SAMPLER(sampler_Over);
   float4 _DayGain,_SunsetGain,_OverGain,_Zenith,_Horizon,_Glow,_SunAz,_SunAt,_SunInk;
   float4 _Turn;       // xy: compass turn of the two clear skies, as a share of a full circle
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
     // SkyCube.mat turns this cube by 65 degrees; w is the world direction that looks up this texel.
     float3 w=float3(.4226*d.x-.9063*d.z,d.y,.9063*d.x+.4226*d.z);
     float around=-atan2(w.z,w.x)/6.2831853,high=1.-acos(clamp(w.y,-1.,1.))/3.14159265;
     float3 day=SAMPLE_TEXTURE2D_LOD(_Day,sampler_Day,float2(around+_Turn.x,high),0).rgb;
     float3 low=SAMPLE_TEXTURE2D_LOD(_Sunset,sampler_Day,float2(around+_Turn.y,high),0).rgb;
     // Only use sky above the photographed buildings. The ground and sun belong to Amherst.
     float3 skyRay=d;
     if(_OverGain.w>0.)skyRay.y=max(0.,d.y)+_OverGain.w*max(.001,length(d.xz));
     float3 c=day*_DayGain.rgb+low*_SunsetGain.rgb
             +SAMPLE_TEXTURECUBE_LOD(_Over,sampler_Over,skyRay,0).rgb*_OverGain.rgb;
     float3 grad=lerp(_Horizon.rgb,_Zenith.rgb,pow(saturate(w.y),.5));
     grad*=lerp(1.,.45,saturate(-w.y*7.));
     float l=dot(day,float3(.3,.5,.2));
     grad*=1.+_Cloud*(l/(l+.5)-.4);
     float toward=dot(normalize(w.xz+.0001),_SunAz.xz)*.5+.5;
     float3 glow=_Glow.rgb*(pow(toward,5.)*.85+.15)*exp(-abs(w.y)*5.);
     float away=length(w-_SunAt.xyz);                      // radians, near the sun; the disc is .0047 wide, a little more here
     float3 sun=_SunInk.rgb*(1.-smoothstep(.0055,.0075,away)+.004*exp(-away*28.));
     return float4(min((c+grad+glow+sun)*_Scale,1000.),1);
   }
   ENDHLSL
  }
 }
}
