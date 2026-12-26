// The town's window glass by day (Fabric.cs swaps it in while it is light; after dark the mirror glass and
// HomeGlass are used as before). Opaque, unlit, display referred like MarketGlass; URP fog.
//   _Kit 1: a kit piece, instanced. The window is the piece's own SIZE (_Pane), bars by kind (_Style, _Bars).
//   _Kit 0: the painted glass of the shell meshes. uv = where on the pane (0..1) + twice its size in cm
//           (NightHomes.cs, HomePanes).
// What stands behind a pane comes from the same hash of its foot as HomeGlass uses, so a window with curtains
// by day has them at night and a kit window agrees with the painted one behind it.
Shader "Amherst/Fx/FabricGlass" {
 Properties{
  _Kit("Kit piece",Float)=0
  _Pane("Width, height, kind, painted bars",Vector)=(1,1,0,0)
  _Bars("Columns above, columns below, rows",Vector)=(1,1,1,0)
  _Sash("Bar colour (linear)",Vector)=(.72,.71,.66,1)
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
  HLSLINCLUDE
   #pragma target 4.5
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial) float4 _Pane,_Bars,_Sash;float _Kit; CBUFFER_END
  ENDHLSL
  Pass{
   Name "DepthOnly" Tags{"LightMode"="DepthOnly"}
   ZWrite On Cull Back ColorMask R
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   struct A{float3 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
   float4 Vert(A a):SV_POSITION{UNITY_SETUP_INSTANCE_ID(a);return TransformObjectToHClip(a.p);}
   float Frag(float4 pos:SV_POSITION):SV_Target{return pos.z;}
   ENDHLSL
  }
  Pass{
   Name "DepthNormals" Tags{"LightMode"="DepthNormals"}
   ZWrite On Cull Back
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
   struct A{float3 p:POSITION;float3 n:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float3 n:TEXCOORD0;};
   V Vert(A a){
     UNITY_SETUP_INSTANCE_ID(a);V o;
     o.pos=TransformObjectToHClip(a.p);o.n=TransformObjectToWorldNormal(a.n);return o;
   }
   half4 Frag(V i):SV_Target{
     float3 n=normalize(i.n);
     #if defined(_GBUFFER_NORMALS_OCT)
     float2 oct=saturate(PackNormalOctQuadEncode(n)*.5+.5);
     return half4(PackFloat2To888(oct),0);
     #else
     return half4(n,0);
     #endif
   }
   ENDHLSL
  }
  Pass{
   Name "Forward" Tags{"LightMode"="UniversalForwardOnly"}
   ZWrite On ZTest LEqual Cull Back
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
   
   float4 _ValleyClimate,_ValleySun;   // night, dusk, wet, rain; sun direction, hour
   struct A{float3 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{
     float4 pos:SV_POSITION;
     float3 world:TEXCOORD0;                      // from the camera
     float2 at:TEXCOORD1;                         // metres from the foot of the window, x from its middle
     nointerpolation float3 n:TEXCOORD2;
     nointerpolation float4 size:TEXCOORD3;       // width, height, kind, painted bars
     nointerpolation float4 seed:TEXCOORD4;       // style (HomeGlass), own, own, house
     nointerpolation float3 bars:TEXCOORD5;
   };
   float Hash(float3 p){p=frac(p*.1031);p+=dot(p,p.zyx+31.32);return frac((p.x+p.y)*p.z);}
   V Vert(A a){
     UNITY_SETUP_INSTANCE_ID(a);V o;
     float3 w=TransformObjectToWorld(a.p);
     float3 n=normalize(TransformObjectToWorldNormal(a.n));
     float3 foot;
     if(_Kit>.5){
       float2 scale=float2(length(TransformObjectToWorldDir(float3(1,0,0),false)),length(TransformObjectToWorldDir(float3(0,1,0),false)));
       o.at=a.p.xy*scale;
       o.size=float4(_Pane.xy*scale,_Pane.zw);o.bars=_Bars.xyz;
       foot=TransformObjectToWorld(float3(0,0,0));
     }else{
       float2 cm=floor(a.uv*.5+.001),q=a.uv-cm*2.;
       float2 size=max(cm*.01,.05);
       o.at=(q-float2(.5,0))*size;
       float large=max(step(2.3,size.x),step(2.3,size.y));
       o.size=float4(size,abs(n.y)>.6||cm.x<1.?2.:large,(large>.5?0.:1.)*(1.-_Bars.w));
       o.bars=float3(size.x>1.15?2:1,size.x>1.15?2:1,2);
       float3 t=normalize(float3(-n.z,0,n.x)+float3(1e-5,0,0));
       foot=w-t*o.at.x-float3(0,o.at.y,0)-n*.014;
     }
     float3 key=floor(foot*4.+.5);
     float3 house=floor(foot/17.);
     o.seed=float4(Hash(key.zxy+17.),Hash(key),Hash(key.yzx+5.),Hash(house+3.));
     o.pos=TransformWorldToHClip(w);o.world=w-_WorldSpaceCameraPos;o.n=n;
     return o;
   }
   // 0 below the edge .. 1 above it, one pixel wide
   float Above(float x,float edge,float fw){return saturate((x-edge)/fw+.5);}
   // Coverage of a line of half width h at distance d, never more than the line is wide.
   float Line(float d,float h,float fw){return saturate((h-d)/fw+.5)*saturate(2.*h/fw);}
   float3 Cloth(float pick){
     if(pick<.34)return float3(.36,.33,.27);      // off white
     if(pick<.56)return float3(.31,.255,.17);     // cream
     if(pick<.70)return float3(.27,.28,.29);      // pale grey
     if(pick<.82)return float3(.13,.175,.225);    // blue grey
     if(pick<.95)return float3(.155,.18,.125);    // sage
     return float3(.19,.095,.075);                // faded brick red
   }
   float4 Frag(V i):SV_Target{
     float W=i.size.x,H=i.size.y,kind=i.size.z;
     float3 N=normalize(i.n),V0=-normalize(i.world);
     float3 T=normalize(float3(-N.z,0,N.x)+float3(1e-5,0,0)),U=cross(T,N);
     if(U.y<0)U=-U;
     float x=i.at.x,y=i.at.y;
     float2 fw=max(fwidth(i.at),.0015);
     float style=i.seed.x,r=i.seed.y,q=i.seed.z,home=i.seed.w;
     float facing=saturate(dot(V0,N));
     // Looking in: metres moved across and up for each metre of depth.
     float2 sight=float2(dot(-V0,T),dot(-V0,U))/max(facing,.22);
     // ---- the room: back wall, floor, ceiling and side walls of a shallow box
     float deep=kind>.5&&kind<1.5?2.6:1.1;
     float2 back=i.at+sight*deep;
     float2 soft=fw+.05;
     float3 wall=lerp(float3(.030,.033,.036),float3(.085,.066,.047),home*.7+q*.3);
     float3 room=wall*(.55+.45*saturate(back.y/max(H,.5)));
     float side=Above(abs(back.x),W*.5+.22,soft.x);
     room=lerp(room,wall*.45,side);
     room=lerp(room,wall*.35,1.-Above(back.y,-.15,soft.y));             // floor
     room=lerp(room,wall*1.5,Above(back.y,H+.22,soft.y));               // ceiling catches the daylight
     float3 inside=room;
     if(kind<.5){
       // ---- a home
       float2 p=i.at+sight*.55;                   // furniture by the far wall
       float chair=(1.-Above(abs(p.x-(r-.5)*W*.7),W*(.13+.2*q),soft.x))*(1.-Above(p.y,H*(.16+.24*r),soft.y));
       inside=lerp(inside,float3(.012,.010,.009),chair*.8);
       float2 c=i.at+sight*.11;                   // cloth hangs just inside the glass
       float2 cw=fw+.008;
       float3 cloth=Cloth(frac(home*7.13+(q>.8?.37:0.)));
       float fold=1.-saturate(fw.x*28.-.25);
       float pleat=1.+fold*(.17*sin(c.x*52.+r*30.)+.09*sin(c.x*23.+q*17.));
       float hang=.82+.18*saturate(c.y/max(H,.3));
       if(style<.34){
         // drawn-back curtains, the room between them
         float gap=W*(.14+.19*r)*(1.+.5*saturate((c.y-H*.55)/H)*step(.5,q));
         float side2=Above(abs(c.x),gap,cw.x);
         inside=lerp(inside,cloth*pleat*hang,side2);
       }else if(style<.56){
         // a blind pulled part way down
         float2 b=i.at+sight*.06;
         float hem=(.52+.3*frac(style*31.))*1.45/1.45*H;
         float drawn=Above(b.y,hem,fw.y+.004);
         float3 blind=q<.62?float3(.37,.36,.32):q<.86?float3(.30,.235,.145):float3(.17,.19,.20);
         float slat=1.+(1.-saturate(fw.y*24.-.3))*.11*sin(b.y*125.)*step(.45,r);
         inside=lerp(inside,blind*slat,drawn);
         inside=lerp(inside,blind*.45,Line(abs(b.y-hem),.018,fw.y));    // its bottom rail
         inside=lerp(inside,cloth*pleat*hang,Above(abs(c.x),W*.39,cw.x)*step(.62,r));
       }else if(style<.72){
         // a dim room with a lamp standing in it
         float2 l=i.at+sight*.45-float2(.18,.28*H);
         float shade=(1.-Above(abs(l.x),.13-l.y*.35,soft.x*.6))*(1.-Above(abs(l.y-.1),.11,soft.y*.6));
         inside=lerp(inside,float3(.17,.135,.085),shade);
         inside=lerp(inside,cloth*pleat*hang,Above(abs(c.x),W*(.36+.06*q),cw.x));
       }else if(style<.83){
         // sheer curtain across the whole window
         // uneven gathers, and a parting where the two halves meet
         float thin=1.+fold*(.075*sin(c.x*29.+r*9.+2.2*sin(c.x*7.+q*11.))+.035*sin(c.x*61.+c.y*3.));
         float part=Above(abs(c.x-(q-.5)*.12),.012+.05*(1.-saturate(c.y/H))*r,cw.x);
         inside=lerp(inside,float3(.30,.30,.285)*thin*hang,(.62+.2*q)*part);
       }else if(style<.92){
         // a shade just showing at the head, and a low cafe curtain in some
         float drawn=Above(c.y,H*(.74+.16*r),cw.y);
         inside=lerp(inside,float3(.33,.30,.23),drawn);
         inside=lerp(inside,cloth*pleat,(1.-Above(c.y,H*.42,cw.y))*step(.55,q));
       }
     }else if(kind<1.5){
       // ---- shop, school or office: deep floor, ceiling lamps, some roller shades
       float cy=H+.3,up=max(sight.y,.0001),d=(cy-y)/up;
       if(sight.y>.02&&d<6.){
         float2 lamp=float2(x+sight.x*d,d);
         float fade=1.-saturate(fw.x*1.6);
         float strip=(1.-Above(abs(frac(lamp.x/2.4+home)-.5)*2.4,.45,fw.x+.05))*(1.-Above(abs(frac(lamp.y/1.9)-.5)*1.9,.11,fw.y*3.+.05));
         inside+=float3(.20,.19,.16)*lerp(.12,strip,fade);
       }
       float2 p=i.at+sight*1.4;
       float cell=floor(p.x/.8+r*9.);
       float tall=.55+.75*Hash(float3(cell,r*40.,2.));
       float stock=(1.-Above(p.y,tall,soft.y))*(1.-saturate(fw.x*4.-.5));
       inside=lerp(inside,lerp(float3(.014,.017,.020),float3(.075,.052,.034),Hash(float3(cell,7.,r*20.))),stock*.85);
       float shade=step(q,.46);
       float drawn=shade*Above(y+sight.y*.08,H*(.40+.52*frac(r*5.3)),fw.y+.004);
       inside=lerp(inside,float3(.25,.26,.255)*(.92+.16*home),drawn);
     }
     // the head and jambs shade what is just inside them
     inside*=1.-.38*Above(y,H-.11,fw.y+.06);
     inside*=1.-.22*Above(abs(x+sight.x*.07),W*.5-.09,fw.x+.04);
     // ---- the reflection: sky over a tree line, ground below; panes are never quite flat
     float2 tilt=float2(r-.5,q-.5)*.05;
     float upper=step(H*.5,y);
     tilt.y+=(upper-.5)*.018;
     float2 wave=float2(sin(y*4.3+r*40.)+.6*sin(x*6.1+q*23.),sin(x*3.7+q*31.)+.6*sin(y*5.3+r*11.))*.006;
     float3 n2=normalize(N+T*(tilt.x+wave.x)+U*(tilt.y+wave.y));
     float3 R=reflect(-V0,n2);
     float dusk=_ValleyClimate.y,rain=_ValleyClimate.w;
     float3 sky=lerp(float3(.52,.62,.74),float3(.17,.30,.55),saturate(R.y*1.9));
     sky=lerp(sky,float3(.56,.40,.30),dusk*(1.-saturate(R.y*3.)));
     float cloud=saturate(sin(R.x*7.+R.y*13.)+sin(R.z*9.-R.y*17.)-.7);
     sky=lerp(sky,float3(.66,.68,.71),cloud*.55*saturate(R.y*5.));
     sky=lerp(sky,float3(.36,.39,.43),saturate(rain*1.4));
     float3 world=i.world+_WorldSpaceCameraPos;
     float station=dot(world,T)+dot(R,T)*19./max(.35,dot(R,N));
     float ridge=.13+.075*sin(station*.33)+.048*sin(station*.87+2.)+.022*sin(station*2.6);
     float edge=fwidth(R.y)+.02;
     float open=Above(R.y,ridge,edge);
     float3 leaves=lerp(float3(.030,.048,.034),float3(.115,.125,.070),saturate(.5+.35*sin(station*1.7+R.y*31.)+.3*sin(station*.41)));
     float3 env=lerp(leaves,sky,open);
     env=lerp(float3(.105,.102,.094),env,Above(R.y,-.10,edge+.05));
     float g=1.-facing;
     float F=(kind>.5&&kind<1.5?.21:.14)+.02*r+.66*g*g*g;
     // Curtains on a sunlit front are brighter than those on a shaded one.
     inside*=.86+.22*saturate(dot(N,_ValleySun.xyz));
     float day=(1.-.22*rain)*(1.-smoothstep(.0,.3,_ValleyClimate.x)*.85);
     float3 color=(inside*(1.-F)+env*F)*day;
     // ---- bars, painted where the piece has none of its own (and on the shell's glass)
     if(i.size.w>.5){
       float cols=y>H*.5?i.bars.x:i.bars.y,rows=i.bars.z;
       float bar=0;
       if(cols>1.5){float s=(x/W+.5)*cols;bar=Line(abs(s-clamp(round(s),1.,cols-1.))*W/cols,.016,fw.x);}
       if(rows>2.5&&(y>H*.5||i.bars.y>1.5)){float s=y/H*rows;bar=max(bar,Line(abs(s-clamp(round(s),1.,rows-1.))*H/rows,.014,fw.y));}
       if(rows>1.5)bar=max(bar,Line(abs(y-H*.5),.034,fw.y));
       color=lerp(color,_Sash.rgb*.62*day*(.9+.2*saturate(dot(N,_ValleySun.xyz))),bar);
     }
     return float4(BlendDistanceFog(color,i.pos),1);
   }
   ENDHLSL
  }
 }
}
