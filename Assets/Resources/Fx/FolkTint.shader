// Start-up blit that re-dresses a traveler atlas for one pedestrian "look":
// two clothing tints inside UV rectangles, a skin tone and a hair colour.
Shader "Amherst/Fx/FolkTint" {
 Properties{_MainTex("Atlas",2D)="white"{}}
 SubShader{
  Pass{
   ZWrite Off ZTest Always Cull Off
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment Frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _A0,_A1,_A2,_B0,_B1,_S0,_S1,_S2,_X0;   // rectangles: u0,v0,u1,v1
   float4 _TintA,_TintB,_Tone,_Hair;            // tint rgb, a = 1/mean luminance (0 = keep)
   float _Head;
   float In(float2 uv,float4 r){return step(r.x,uv.x)*step(r.y,uv.y)*step(uv.x,r.z)*step(uv.y,r.w);}
   fixed4 Frag(v2f_img i):SV_Target{
     float2 uv=i.uv;
     float4 c=tex2D(_MainTex,uv);
     float lum=dot(c.rgb,float3(.2126,.7152,.0722));
     if(_Head>.5){
       // Eyes and mouth sit in the lower left of every head atlas.
       float keep=In(uv,_X0);
       // Only the scalp: the top of the atlas and its outer edges.
       float scalp=saturate(step(.74,uv.y)+step(uv.x,.17)+step(.83,uv.x))*step(.45,uv.y);
       float hair=(1-smoothstep(.03,.085,lum))*scalp*(1-keep)*_Hair.a;
       float3 skin=c.rgb*lerp(_Tone.rgb,1,keep);
       c.rgb=lerp(skin,lum*_Hair.rgb,hair);
       return c;
     }
     float skinMask=saturate(In(uv,_S0)+In(uv,_S1)+In(uv,_S2));
     float b=saturate(In(uv,_B0)+In(uv,_B1))*(1-skinMask);
     float a=saturate(In(uv,_A0)+In(uv,_A1)+In(uv,_A2))*(1-b)*(1-skinMask)*(1-In(uv,_X0));
     if(_TintA.a>0)c.rgb=lerp(c.rgb,saturate(_TintA.rgb*min(lum*_TintA.a,3)),a);
     if(_TintB.a>0)c.rgb=lerp(c.rgb,saturate(_TintB.rgb*min(lum*_TintB.a,3)),b);
     c.rgb*=lerp(1,_Tone.rgb,skinMask);
     return c;
   }
   ENDCG
  }
 }
}
