// Weathering laid over the record-built shells: a second draw of the same triangles that only multiplies what
// is already there (2x multiply: .5 leaves it alone). No textures, so there is nothing to tile.
Shader "Amherst/Fx/FabricWear" {
 Properties{_Kind("0 wall, 1 roof, 2 none, 3 sill streak",Float)=0 _Strength("Strength",Float)=1}
 SubShader{
  Tags{"RenderPipeline"="HDRenderPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
  Pass{
   Name "ForwardOnly" Tags{"LightMode"="ForwardOnly"}
   ZWrite Off ZTest LEqual Cull Back Offset -1,-1 Blend DstColor SrcColor
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   float _Kind,_Strength;
   struct A{float3 p:POSITION;float4 n:NORMAL;float2 uv:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float3 uvh:TEXCOORD2;float dist:TEXCOORD3;};
   V Vert(A a){UNITY_SETUP_INSTANCE_ID(a);V o;
     float3 w=TransformObjectToWorld(a.p);
     o.pos=TransformWorldToHClip(w);o.world=GetAbsolutePositionWS(w);o.n=TransformObjectToWorldDir(a.n.xyz);
     o.uvh=float3(a.uv,a.uv.y+a.n.w*4);o.dist=length(w);
     if(_Kind>1.5&&_Kind<2.5)o.pos=float4(0,0,0,0);
     return o;}
   float Hash(float3 p){p=frac(p*.1031);p+=dot(p,p.zyx+31.32);return frac((p.x+p.y)*p.z);}
   float Noise(float3 p){float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);
     return lerp(lerp(lerp(Hash(i),Hash(i+float3(1,0,0)),f.x),lerp(Hash(i+float3(0,1,0)),Hash(i+float3(1,1,0)),f.x),f.y),
                 lerp(lerp(Hash(i+float3(0,0,1)),Hash(i+float3(1,0,1)),f.x),lerp(Hash(i+float3(0,1,1)),Hash(i+float3(1,1,1)),f.x),f.y),f.z);}
   float4 Frag(V i):SV_Target{
     float fade=saturate((170-i.dist)/80)*_Strength;
     float3 f=1;
     float3 p=i.world;
     if(_Kind>2.5){
       // under a sill: two or three thin runs that die out downwards
       float u=i.uvh.x,t=i.uvh.y;                       // metres along the sill, 0..1 down the run
       float run=smoothstep(.45,.78,Noise(float3(u*11,p.x*.7,p.z*.7)))*saturate(1-t/(.45+.55*Noise(float3(u*5,p.x,p.z))));
       float drip=(1-smoothstep(0,.18,t))*.45;
       float some=smoothstep(.3,.75,Noise(p*.8+11));
       f=lerp(1,float3(.68,.66,.61),saturate(run+drip*Noise(float3(u*4,p.x,p.z)))*some);
     }else{
       float wide=Noise(p/5.5),middle=Noise(p/1.7),fine=Noise(p*3.1);
       float warm=Noise(p/11+17)-.5;
       f*=1+(wide-.5)*.34+(middle-.5)*.16+(fine-.5)*.07;
       f*=1+warm*float3(.09,.01,-.09);
       if(_Kind<.5){
         float h=i.uvh.z;
         // splash and damp: an uneven line a hand to a knee high, greener on the north side
         float edge=.22+.34*Noise(float3(i.uvh.x*2.3,p.x*.4,p.z*.4))+.10*fine;
         float splash=(1-smoothstep(edge-.18,edge+.06,h))*(.7+.3*middle);
         float north=saturate(i.n.z);
         f*=lerp(1,lerp(float3(.66,.62,.55),float3(.55,.64,.44),north*smoothstep(.35,.65,wide)),splash);
         f*=1-.11*(1-smoothstep(.2,1.9,h));
         // rain runs: narrow, long, broken
         float runs=smoothstep(.58,.82,Noise(float3(i.uvh.x*8.5,i.uvh.y*.45,p.x*.13+p.z*.11)))*smoothstep(.42,.7,Noise(float3(i.uvh.x*1.1,i.uvh.y*.6,7)));
         f*=lerp(1,float3(.80,.79,.76),runs);
         // the south face has had the sun
         f*=1+saturate(-i.n.z)*smoothstep(.3,.75,wide)*float3(.10,.085,.06);
       }else{
         float patchy=smoothstep(.52,.72,Noise(p/2.6+31));
         f*=lerp(1,float3(1.20,1.17,1.12),patchy*.7);
         float down=smoothstep(.55,.95,Noise(float3(i.uvh.x*7.5,i.uvh.y*.35,p.x*.09+p.z*.07)))*(.4+.6*middle);
         f*=lerp(1,float3(.87,.865,.85),down);
         float moss=saturate(i.n.z*2.2)*smoothstep(.5,.75,Noise(p/1.9+5))*smoothstep(.35,.65,Noise(p*2.4));
         f*=lerp(1,float3(.72,.93,.55),moss);
       }
     }
     f=lerp(1,f,fade);
     return float4(saturate(f*.5),1);
   }
   ENDHLSL
 }}}
