// DayCycle: stars and the moon disc. Pixel-sized quads on a far sphere round the camera, hidden by depth.
Shader "Amherst/NightSky" {
 Properties { _Fade("Fade",Float)=0 _Moon("Moon",Float)=0 }
 SubShader {
  Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-100" "RenderType"="Transparent" }
  Pass {
   Name "ForwardOnly"
   Tags { "LightMode"="ForwardOnly" }
   ZWrite Off ZTest LEqual Cull Off
   Blend One OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   float _Fade,_Moon;
   struct A{float3 p:POSITION;float2 uv:TEXCOORD0;float4 col:COLOR;float2 size:TEXCOORD1;};
   struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 col:COLOR;};
   V Vert(A a){
     V o;
     float3 w=TransformObjectToWorld(a.p);
     float up=normalize(GetAbsolutePositionWS(w)-_WorldSpaceCameraPos).y;
     o.pos=TransformWorldToHClip(w);
     o.pos.xy+=a.uv*a.size.x*(_ScreenSize.y/1080.)*2.*_ScreenSize.zw*o.pos.w;
     o.uv=a.uv;o.col=a.col;
     o.col.a*=smoothstep(.015,.14,up)*_Fade;
     return o;
   }
   float4 Frag(V i):SV_Target{
     float r=length(i.uv);
     if(_Moon<.5){
       float s=saturate(1.-r*r);
       return float4(i.col.rgb*s*i.col.a,0);
     }
     // The quad is 3.2 disc radii wide: disc plus a faint halo.
     float q=r*3.2;
     float aa=max(fwidth(q),.001);
     float disc=1.-smoothstep(1.-aa,1.+aa,q);
     float2 m=i.uv*3.2;
     float maria=.5*smoothstep(.55,.1,length(m-float2(-.28,.22)))+.4*smoothstep(.42,.08,length(m-float2(.22,.34)))
                +.35*smoothstep(.5,.1,length(m-float2(.1,-.3)))+.25*smoothstep(.3,.05,length(m-float2(-.45,-.25)));
     float shade=(1.-.42*saturate(maria))*(.78+.22*sqrt(saturate(1.-q*q)))*smoothstep(-.95,-.45,m.x+sqrt(saturate(1.-m.y*m.y))*.2);
     float halo=exp(-max(q-1.,0.)*2.4)*.05*(1.-disc);
     float3 c=i.col.rgb*(disc*shade+halo)*i.col.a;
     return float4(c,disc*i.col.a*.96);
   }
   ENDHLSL
  }
 }
}
