// Lit windows. Drawn additively over the window panes of a building with the building's own instance
// matrix, so there is one instance per house and the choice of which panes are lit happens here.
//   TEXCOORD0  the pane's own texture coordinates (the sash atlas for houses)
//   TEXCOORD1  x: a random number per window, y: a second one plus 2 x the room kind
//              (kind 0 ground floor, 1 upper floor, 2 shop or office)
//   _Lit       share of windows lit for kind 0, 1, 2 and (w) the overall brightness, display referred
// _World is for the dark glass of town buildings, which carries no window numbers: the room is then
// picked per fragment from a fixed grid of space (about one window wide and one storey high).
// A window is lit when its number, shifted by a number hashed from the house position, falls below the
// share for its kind: the same windows light every run, and they go dark one by one as the share drops.
Shader "Amherst/Fx/NightPane" {
 Properties{
  _MainTex("Pane texture",2D)="white"{}
  _Lit("Lit share: ground, upper, shop; brightness",Vector)=(0,0,0,0)
  _Plain("Ignore the pane texture",Float)=0
  _World("Town building glass: one room per cell of space",Float)=0
 }
 SubShader{
  Tags{"RenderPipeline"="HDRenderPipeline" "Queue"="Transparent+30" "RenderType"="Transparent"}
  Pass{
   Name "ForwardOnly" Tags{"LightMode"="ForwardOnly"}
   ZWrite Off ZTest LEqual Cull Off Blend One One
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma instancing_options nolightprobe nolightmap nolodfade
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
   float4 _Lit;
   float _Plain,_World;
   float4 _ValleyTime,_ValleyFog;
   struct A{float3 p:POSITION;float2 uv:TEXCOORD0;float2 win:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 glow:TEXCOORD1;float3 site:TEXCOORD2;};
   float Hash(float2 p){
     float3 q=frac(float3(p.xyx)*.1031);
     q+=dot(q,q.yzx+33.33);
     return frac((q.x+q.y)*q.z);
   }
   V Vert(A a){
     UNITY_SETUP_INSTANCE_ID(a);
     V o;
     // A number for this building from its own axes (turn and size). Those do not move with the camera,
     // unlike its camera-relative position, so it is the same every frame and every run.
     float3 across=TransformObjectToWorldDir(float3(1.,0.,0.),false);
     float tall=TransformObjectToWorldDir(float3(0.,1.,0.),false).y;
     float house=Hash(float2(across.x*613.7+tall*71.3,across.z*419.9));
     float kind=floor(a.win.y*.5);
     float pick=frac(a.win.x+house);
     float alt=frac(a.win.y+house*7.31);
     float share=kind<.5?_Lit.x:kind<1.5?_Lit.y:_Lit.z;
     float on=step(pick,share)*step(.0001,_Lit.w);
     // About one home in nine is dark all night: nobody in.
     if(kind<1.5)on*=step(.11,frac(house*13.7));
     float3 tone=lerp(float3(1.,.61,.29),float3(1.,.79,.53),alt);
     tone=lerp(tone,float3(.82,.9,1.),step(.93,alt));
     // A television behind a few ground floor windows: cold, and changing a few times a second.
     float tv=step(.84,frac(alt*5.3+house*3.1))*step(kind,.5);
     float tick=floor(_ValleyTime.x*(4.+5.*alt)+house*40.);
     float flick=.38+.62*Hash(float2(tick,house*91.+alt*17.));
     tone=lerp(tone,float3(.4,.55,1.)*flick,tv);
     float3 w=TransformObjectToWorld(a.p);
     o.site=GetAbsolutePositionWS(w);
     if(_World>.5){tone=float3(1.,.72,.44);on=step(.0001,_Lit.w);}
     float dist=max(length(w),.05);
     // Step toward the eye along the view ray: no change on screen, clear of the pane underneath.
     w-=w/dist*min(.04+.004*dist,dist*.5);
     o.pos=on>.5?TransformWorldToHClip(w):float4(0.,0.,0.,0.);
     o.uv=a.uv;
     o.glow=tone*(_Lit.w*(_World>.5?1.:.7+.55*frac(alt*3.7))*exp(-dist*_ValleyFog.a*.7));
     return o;
   }
   float4 Frag(V i):SV_Target{
     if(_World>.5){
       float3 room=floor(float3(i.site.x/2.6+.13,i.site.y/3.1+.37,i.site.z/2.6+.71));
       float pick=Hash(room.xz+room.y*19.19);
       clip(_Lit.y*.8-pick);
       float other=Hash(room.zx*1.7+room.y*7.3+3.1);
       float3 tone=lerp(i.glow,i.glow*float3(.86,1.12,1.7),step(.8,other));
       // Brighter toward the ceiling lamp, a little uneven from room to room.
       float high=frac(i.site.y/3.1+.37);
       return float4(tone*(.55+.45*high)*(.55+.7*frac(other*5.3)),1.);
     }
     float3 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
     float lum=dot(tex,float3(.3,.59,.11));
     // Painted sash bars stay dark against the room; curtains and blinds glow more than bare glass.
     float frame=smoothstep(.45,.62,tex.r)*step(tex.b,tex.r*1.02);
     float body=min((1.-frame)*(.42+2.4*lum),1.25);
     body=lerp(body,1.,_Plain);
     return float4(i.glow*body,1.);
   }
   ENDHLSL
  }
 }
}
