// Light14: one face of the sky cube. With _L14.w at 0 it is the old sky (SkyBlend.shader) to the last digit.
// With it on, the photographed skies give the clouds and a daylight gradient gives the air: deep above, pale and
// hazy at the horizon, bright round the sun. The photographs alone are navy away from the sun.
Shader "Hidden/Amherst/Sky14" {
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
   float4 _L14;          // clear day, golden hour, overcast gain, on
   float4 _L14Sun;       // direction to the sun, level that keeps the sky's brightness when the exposure moves
   float4 _L14Zen,_L14Hor,_L14Ground,_L14GoldZen,_L14GoldHor,_L14GoldAway;   // Zen.w falloff, Hor.w cloud amount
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
     float3 low=SAMPLE_TEXTURECUBE_LOD(_Sunset,sampler_Day,d,0).rgb;
     float3 over=SAMPLE_TEXTURECUBE_LOD(_Over,sampler_Day,d,0).rgb;
     float3 grad=lerp(_Horizon.rgb,_Zenith.rgb,sqrt(saturate(w.y)));
     grad*=lerp(1.,.45,saturate(-w.y*7.));
     float l=dot(day,float3(.3,.5,.2));
     grad*=1.+_Cloud*(l/(l+.5)-.4);
     float toward=dot(normalize(w.xz+.0001),_SunAz.xz)*.5+.5;
     float3 glow=_Glow.rgb*(pow(toward,5.)*.85+.15)*exp(-abs(w.y)*5.);
     float3 c;
     if(_L14.w<.5)c=day*_DayGain.rgb+low*_SunsetGain.rgb+over*_OverGain.rgb;
     else{
       float up=max(w.y,0.),near=saturate(dot(w,_L14Sun.xyz));
       // Clear air.
       float3 air=lerp(_L14Zen.rgb,_L14Hor.rgb,exp(-up*_L14Zen.w));
       air+=float3(1.,.95,.86)*(pow(near,6.)*.13+pow(near,40.)*.28+pow(near,400.)*1.6);
       // Clouds: where the photograph is not blue. Their shading is kept, squeezed into daylight's range.
       float blue=saturate((day.b-day.r)/max(day.b,1e-4));
       float cloud=(1.-smoothstep(_L14GoldZen.w,_L14GoldHor.w,blue))*_L14Hor.w*(1.-exp(-up*9.));
       float3 puff=float3(1.,.99,.975)*(.36+.92*l/(l+.3))*_L14Ground.w;
       air=lerp(air,puff,cloud);
       // Evening: a warm band toward the sun, a mauve one behind, blue overhead.
       float side=pow(max(toward,1e-4),2.2);   // opposite the sun rounding can put it below nothing
       float3 rim=lerp(_L14GoldAway.rgb,_L14GoldHor.rgb,side);
       float3 eve=lerp(_L14GoldZen.rgb,rim,exp(-up*lerp(4.4,3.2,side)));
       eve+=float3(1.,.66,.32)*(pow(near,10.)*.35+pow(near,120.)*1.1);
       float m=dot(low,float3(.3,.5,.2));
       eve*=lerp(1.,clamp(m/(.35+.65*m)*.95,.7,1.35),.6);
       c=(air*_L14.x+eve*_L14.y)+over*_OverGain.rgb*_L14.z;
       // Below the horizon the haze gives way to the land, so nothing is lit from beneath by a mirrored sky.
       float lit=saturate(_L14.x+_L14.y);
       c=lerp(c,_L14Ground.rgb*lit+c*(1.-lit)*.6,saturate(-w.y*5.));
       c*=_L14Sun.w;
     }
     return float4(min((c+grad+glow)*_Scale,60000.),1);
   }
   ENDHLSL
  }
 }
}
