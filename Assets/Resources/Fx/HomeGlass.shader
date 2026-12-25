// Lit windows of the record-built houses, added over the dark glass.
//   _Shell 0: window kit pieces, one instance per lit window (the choice was made on the CPU). Tone, curtain and
//             blind come from a number hashed from the window's world position, so they never change.
//   _Shell 1: the painted glass of the shell meshes. Each pane carries its house and window rank in normal.w
//             (NightHomes.cs, HomeRank) and collapses unless both are under the shares of the hour.
// Colour is display referred, like NightPane: the caller fades it with Valley.Night.
Shader "Amherst/Fx/HomeGlass" {
 Properties{
  _Shell("Painted shell glass",Float)=0
  _Homes("Home share, window share, brightness",Vector)=(0,0,0,0)
 }
 SubShader{
  Tags{"RenderPipeline"="HDRenderPipeline" "Queue"="Transparent+30" "RenderType"="Transparent"}
  Pass{
   Name "ForwardOnly" Tags{"LightMode"="ForwardOnly"}
   ZWrite Off ZTest LEqual Cull Back Offset -1,-1 Blend One One
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   float _Shell;
   float4 _Homes,_ValleyFog;
   struct A{float3 p:POSITION;float4 n:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float2 local:TEXCOORD0;float3 glow:TEXCOORD1;nointerpolation float style:TEXCOORD2;};
   float Hash(float3 p){p=frac(p*.1031);p+=dot(p,p.zyx+31.32);return frac((p.x+p.y)*p.z);}
   V Vert(A a){
     UNITY_SETUP_INSTANCE_ID(a);V o;
     float3 w=TransformObjectToWorld(a.p);
     float on=1,seed,style;
     if(_Shell>.5){
       float rank=floor(a.n.w*127.+127.5);
       float house=floor(rank/16.),window=rank-house*16.;
       on=step((house+.5)/16.,_Homes.x)*step((window+.5)/16.,_Homes.y);
       seed=Hash(float3(rank,rank*.37,7.));style=0.;
     }else{
       float3 origin=GetAbsolutePositionWS(TransformObjectToWorld(float3(0,0,0)));
       float3 key=floor(origin*4.+.5);
       seed=Hash(key);style=Hash(key.zxy+17.);
     }
     float3 tone=lerp(float3(1.,.38,.07),float3(1.,.55,.2),smoothstep(0.,.55,seed));
     tone=lerp(tone,float3(1.,.72,.42),step(.8,seed));
     tone=lerp(tone,float3(.46,.6,.95),step(.95,seed));
     float bright=.5+.62*frac(seed*13.7);
     float dist=max(length(w),.05);
     o.pos=on>.5?TransformWorldToHClip(w-w/dist*min(.006+.0007*dist,.12)):float4(0,0,0,0);
     o.local=a.p.xy;o.style=style;
     o.glow=tone*(bright*_Homes.z*exp(-dist*_ValleyFog.a*.7));
     return o;
   }
   float4 Frag(V i):SV_Target{
     float3 c=i.glow;
     if(_Shell<.5){
       // a kit window stands on y=0, about 1.4 m tall, centred on x
       float up=saturate(i.local.y/1.45),side=saturate(abs(i.local.x)*2.1);
       if(i.style<.34){
         // drawn curtains: a bright gap down the middle
         c*=lerp(1.,float3(.62,.42,.3),smoothstep(.18,.62,side+(1.-up)*.12));
       }else if(i.style<.56){
         // blind half down
         float blind=step(.52+.3*frac(i.style*31.),up);
         c*=lerp(1.,float3(.46,.34,.24),blind);
       }else if(i.style<.72){
         // one lamp low in the room
         c*=.3+.9*exp(-((i.local.x-.18)*(i.local.x-.18)*5.+(up-.28)*(up-.28)*5.));
       }else c*=.72+.38*up;
     }
     return float4(c,1);
   }
   ENDHLSL
  }
 }
}
