// Shop glass with a room behind it (interior mapping), day and night. Opaque, unlit, display referred like
// FabricGlass; URP fog. Written for the shopfront sub-meshes Shops12Data.cs builds:
//   uv0  x = (kind*16 + seed)/256, y = half the shop's width in decimetres/256
//   uv1  metres: along from the shop's middle, up from its floor
// kind: 0 grocery, 1 clothing, 2 beauty and pharmacy, 3 food, 4 books and gifts, 5 bank phone office,
//       6 home and furniture, 7 shoes and sport.
Shader "Amherst/Fx/Shops12Glass" {
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
  HLSLINCLUDE
   #pragma target 4.5
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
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
   float4 _ValleyClimate,_ValleySun,_ValleyShops;   // night, dusk, wet, rain; sun; hour 12..36
   struct A{float3 p:POSITION;float3 n:NORMAL;float2 code:TEXCOORD0;float2 uv:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{
     float4 pos:SV_POSITION;
     float3 world:TEXCOORD0;                      // from the camera
     float2 at:TEXCOORD1;
     nointerpolation float3 n:TEXCOORD2;
     nointerpolation float3 shop:TEXCOORD3;       // kind, seed, half width
   };
   V Vert(A a){
     UNITY_SETUP_INSTANCE_ID(a);V o;
     float3 w=TransformObjectToWorld(a.p);
     o.pos=TransformWorldToHClip(w);o.world=w-_WorldSpaceCameraPos;o.at=a.uv;
     o.n=normalize(TransformObjectToWorldNormal(a.n));
     float code=floor(a.code.x*256.);
     o.shop=float3(floor(code/16.),fmod(code,16.),floor(a.code.y*256.)*.1);
     return o;
   }
   float Hash(float3 p){p=frac(p*.1031);p+=dot(p,p.zyx+31.32);return frac((p.x+p.y)*p.z);}
   float Above(float x,float edge,float fw){return saturate((x-edge)/fw+.5);}
   float Rect(float2 p,float2 c,float2 half,float2 fw){
     float2 d=half-abs(p-c);
     return saturate(d.x/fw.x+.5)*saturate(d.y/fw.y+.5);
   }
   float3 Goods(float pick){
     if(pick<.14)return float3(.42,.07,.05);
     if(pick<.28)return float3(.05,.16,.38);
     if(pick<.40)return float3(.50,.34,.04);
     if(pick<.52)return float3(.07,.27,.11);
     if(pick<.68)return float3(.55,.52,.44);
     if(pick<.80)return float3(.24,.10,.30);
     if(pick<.90)return float3(.06,.06,.07);
     return float3(.46,.20,.06);
   }
   float3 Muted(float pick){
     if(pick<.2)return float3(.07,.10,.17);
     if(pick<.4)return float3(.30,.27,.21);
     if(pick<.55)return float3(.24,.05,.05);
     if(pick<.7)return float3(.04,.04,.045);
     if(pick<.85)return float3(.10,.17,.12);
     return float3(.45,.44,.42);
   }
   // Rows of goods on shelves: s along the wall, y up. fine = 1 close by, 0 where the detail would alias.
   float3 Shelves(float s,float y,float top,float pitch,float wide,float3 wall,float3 board,float seed,float fine,float2 fw,bool mild){
     float row=floor(y/pitch),cell=floor(s/wide);
     float pick=Hash(float3(cell,row,seed));
     float fill=Hash(float3(row,cell,seed+7.));
     float h=(.45+.45*fill)*pitch;
     float local=y-row*pitch;
     float item=Above(h,local,fw.y)*step(.12,fill)*saturate((.46-abs(frac(s/wide)-.5))*wide/fw.x+.5);
     float3 col=mild?Muted(pick):Goods(pick);
     float3 c=lerp(wall*.55,col,item);
     c=lerp(c,board,Above(.045,local,fw.y)*1.);
     float3 mean=lerp(wall*.55,mild?float3(.17,.15,.13):float3(.24,.17,.13),.55);
     c=lerp(mean,c,fine);
     return lerp(c,wall,Above(y,top,fw.y));
   }
   // Hanging clothes on a rail: shoulders at the rail, ragged hems.
   float4 Rail(float s,float y,float rail,float seed,float fine,float2 fw){
     float cell=floor(s/.11);
     float pick=Hash(float3(floor(s/.55),rail,seed)),one=Hash(float3(cell,rail,seed+3.));
     float hem=rail-.62-.28*Hash(float3(floor(s/.55),3.,seed));
     float body=Above(y,hem+.04*one,fw.y)*Above(rail-.03-.09*abs(frac(s/.11)-.5),y,fw.y);
     float3 col=Muted(frac(pick+.12*step(.7,one)))*(.8+.4*one*fine);
     col*=1.-.3*fine*Above(abs(frac(s/.11)-.5),.38,fw.x*9.);
     float bar=Above(.012,abs(y-rail),fw.y);
     return float4(lerp(col,float3(.35,.35,.36),bar),max(body,bar));
   }
   // What covers the wall at the back (s along it, y up).
   float3 Wall(float kind,float s,float y,float3 paint,float seed,float fine,float2 fw){
     float3 c=paint;
     if(kind<.5){                                             // grocery
       c=Shelves(s,y,2.1,.42,.19,paint,float3(.62,.62,.6),seed,fine,fw,false);
       c=lerp(c,float3(.05,.22,.09),Above(y,2.55,fw.y)*Above(3.05,y,fw.y));
       c=lerp(c,float3(.75,.74,.68),Rect(float2(frac(s/2.6)*2.6,y),float2(1.3,2.8),float2(.6,.09),fw)*fine);
     }else if(kind<1.5){                                      // clothing
       float4 r=Rail(s,y,1.75,seed,fine,fw);c=lerp(c,r.rgb,r.a*step(.3,frac(s/3.4+seed*.13)));
       float post=Rect(float2(frac(s/3.4+seed*.13)*3.4,y),float2(.5,1.45),float2(.36,.6),fw);
       c=lerp(c,Muted(Hash(float3(floor(s/3.4),seed,9.)))*1.3,post);
       c=lerp(c,Shelves(s,y-2.25,.5,.5,.38,paint,float3(.3,.2,.12),seed+1.,fine,fw,true),Above(y,2.25,fw.y)*Above(2.75,y,fw.y));
     }else if(kind<2.5){                                      // beauty, pharmacy
       c=Shelves(s,y,2.3,.36,.09,float3(.66,.62,.60),float3(.80,.78,.75),seed,fine,fw,false);
       c=lerp(c,float3(.78,.45,.48)*(seed>7.?float3(.6,1.,1.35):float3(1,1,1)),Above(y,2.5,fw.y)*Above(3.0,y,fw.y));
       c=lerp(c,paint,Above(.14,abs(frac(s/2.2)*2.2-1.1)-.96,fw.x)*0.);
     }else if(kind<3.5){                                      // food: menu boards over a tiled wall
       float tile=max(Above(.02,abs(frac(s/.3)-.5)*.3-.13,fw.x),Above(.02,abs(frac(y/.15)-.5)*.15-.063,fw.y))*fine;
       c=lerp(seed>7.?float3(.42,.10,.07):float3(.55,.53,.47),paint*.6,tile*.6);
       c=lerp(c,paint,Above(y,1.9,fw.y));
       float x=frac(s/1.25)*1.25;
       float board=Rect(float2(x,y),float2(.62,2.45),float2(.54,.38),fw);
       float lines=Above(.025,abs(frac(y/.13)-.5)*.13,fw.y)*step(.35,Hash(float3(floor(x/.18),floor(y/.13),seed)))*fine;
       c=lerp(c,lerp(float3(.03,.035,.04),float3(.85,.7,.42),lines*.8),board);
     }else if(kind<4.5){                                      // books, cards, gifts: tall cases
       c=Shelves(s,y,2.55,.36,.065,float3(.50,.36,.21),float3(.42,.28,.15),seed,fine,fw,false);
       c=lerp(c,float3(.34,.22,.12),Above(abs(frac(s/1.3)-.5)*1.3,.6,fw.x)*Above(2.6,y,fw.y));
     }else if(kind<5.5){                                      // bank, phone, office
       c=lerp(paint,float3(.08,.20,.42),Rect(float2(frac(s/3.2)*3.2,y),float2(1.6,1.7),float2(.55,.55),fw)*step(.5,Hash(float3(floor(s/3.2),seed,1.))));
       c=lerp(c,float3(.02,.02,.03),Rect(float2(frac(s/3.2+.5)*3.2,y),float2(1.6,1.6),float2(.62,.37),fw));
       c=lerp(c,float3(.20,.42,.62),Rect(float2(frac(s/3.2+.5)*3.2,y),float2(1.6,1.6),float2(.56,.31),fw));
       c=lerp(c,float3(.10,.25,.50),Above(y,2.75,fw.y)*Above(2.95,y,fw.y));
     }else if(kind<6.5){                                      // home and furniture
       float cell=floor(s/1.4),pick=Hash(float3(cell,seed,4.));
       float2 p=float2(frac(s/1.4)*1.4,y);
       float frame=Rect(p,float2(.7,1.75),float2(.22+.2*pick,.3),fw);
       c=lerp(c,float3(.05,.03,.02),frame);
       c=lerp(c,Muted(pick)*1.5,Rect(p,float2(.7,1.75),float2(.17+.2*pick,.25),fw));
       c=lerp(c,Shelves(s,y,1.1,.5,.3,paint,float3(.25,.15,.08),seed,fine,fw,true),step(.62,pick)*Above(1.1,y,fw.y));
     }else{                                                   // shoes and sport: a wall of small shelves
       float pitch=.34,row=floor(y/pitch),cell=floor(s/.42);
       float2 p=float2(frac(s/.42)*.42,y-row*pitch);
       float shoe=max(Rect(p,float2(.21,.09),float2(.14,.045),fw),Rect(p,float2(.15,.14),float2(.07,.04),fw));
       float3 col=lerp(float3(.66,.65,.62),Goods(Hash(float3(cell,row,seed))),step(.35,Hash(float3(row,cell,seed))));
       float3 wall=lerp(paint,col,shoe);
       wall=lerp(wall,float3(.4,.3,.2),Above(.04,p.y,fw.y));
       c=lerp(c,lerp(lerp(paint,float3(.3,.25,.22),.4),wall,fine),Above(2.4,y,fw.y));
     }
     return c;
   }
   // What stands on the floor at one depth: rgb and cover.
   float4 Stand(float kind,float s,float y,float seed,float fine,float2 fw){
     float4 o=0;
     if(kind<.5){                                             // gondola ends and crates
       float x=frac(s/2.7+seed*.29)*2.7;
       float unit=Rect(float2(x,y),float2(1.35,.8),float2(.62,.8),fw);
       o=float4(Shelves(s,y,1.55,.34,.17,float3(.3,.3,.3),float3(.6,.6,.58),seed+2.,fine,fw,false),unit);
       float fruit=Rect(float2(x,y),float2(.2,.33),float2(.55,.33),fw);
       o=lerp(o,float4(lerp(float3(.12,.07,.03),Goods(Hash(float3(floor(s/.09),floor(y/.09),seed))),Above(y,.4,fw.y)),1),fruit*step(.5,Hash(float3(floor(s/2.7+seed*.29),seed,2.))));
     }else if(kind<1.5){                                      // racks
       float x=frac(s/2.3+seed*.37)*2.3;
       float4 r=Rail(s,y,1.38,seed+5.,fine,fw);
       float in_=Above(.75,abs(x-1.15),fw.x);
       o=float4(r.rgb,r.a*in_);
       float leg=Above(.02,abs(abs(x-1.15)-.74),fw.x)*Above(1.4,y,fw.y);
       o=lerp(o,float4(.25,.25,.26,1),leg);
     }else if(kind<2.5){                                      // low white stands
       float x=frac(s/2.4+seed*.21)*2.4;
       o=float4(.78,.76,.74,Rect(float2(x,y),float2(1.2,.42),float2(.68,.42),fw));
       float tops=Rect(float2(x,y),float2(1.2,1.0),float2(.6,.17),fw)*step(.45,Hash(float3(floor(s/.11),floor(y/.34),seed)))*saturate(.6+fine);
       o=lerp(o,float4(Goods(Hash(float3(floor(s/.11),1.,seed))),1),tops*Above(.035,abs(frac(s/.11)-.5)*.11,fw.x));
     }else if(kind<3.5){                                      // the counter, with its glass case and tills
       o=float4(seed>7.?float3(.16,.09,.05):float3(.07,.09,.10),Above(1.05,y,fw.y));
       o.rgb=lerp(o.rgb,float3(.55,.50,.40),Above(y,.98,fw.y));
       float x=frac(s/2.2+seed*.17)*2.2;
       o=lerp(o,float4(.42,.27,.12,1),Rect(float2(x,y),float2(.62,1.25),float2(.42,.2),fw)*.9);
       o=lerp(o,float4(.02,.02,.025,1),Rect(float2(x,y),float2(1.65,1.27),float2(.17,.16),fw));
       o=lerp(o,float4(.35,.55,.7,1),Rect(float2(x,y),float2(1.65,1.29),float2(.12,.09),fw));
     }else if(kind<4.5){                                      // tables of stacked books
       float x=frac(s/2.1+seed*.31)*2.1;
       o=float4(.17,.10,.05,max(Rect(float2(x,y),float2(1.05,.72),float2(.72,.045),fw),Rect(float2(abs(x-1.05),y),float2(.6,.36),float2(.04,.36),fw)));
       float stack=Rect(float2(x,y),float2(1.05,.87),float2(.64,.11),fw)*step(.2,Hash(float3(floor(s/.21),seed,6.)));
       o=lerp(o,float4(Goods(Hash(float3(floor(s/.21),floor(y/.05),seed))),1),stack);
     }else if(kind<5.5){                                      // desks and screens
       float x=frac(s/2.6+seed*.23)*2.6;
       o=float4(.45,.43,.40,max(Rect(float2(x,y),float2(1.3,.74),float2(.78,.04),fw),Rect(float2(x,y),float2(1.3,.36),float2(.62,.36),fw)));
       o.rgb=lerp(o.rgb,float3(.05,.12,.24),Above(.72,y,fw.y));
       o=lerp(o,float4(.03,.03,.035,1),Rect(float2(x,y),float2(1.05,1.02),float2(.27,.19),fw));
       o=lerp(o,float4(.45,.62,.75,1),Rect(float2(x,y),float2(1.05,1.03),float2(.23,.15),fw));
     }else if(kind<6.5){                                      // sofas and floor lamps
       float x=frac(s/3.1+seed*.19)*3.1;
       float3 cloth=Muted(Hash(float3(floor(s/3.1+seed*.19),seed,8.)))*1.3;
       o=float4(cloth,max(Rect(float2(x,y),float2(1.2,.34),float2(.95,.26),fw),Rect(float2(x,y),float2(1.2,.62),float2(.72,.3),fw)));
       o=lerp(o,float4(.06,.05,.04,1),Rect(float2(x,y),float2(2.55,.72),float2(.015,.72),fw));
       o=lerp(o,float4(2.2,1.6,.8,1),Rect(float2(x,y),float2(2.55,1.56),float2(.19,.14),fw));
     }else{                                                   // benches and display blocks
       float x=frac(s/2.0+seed*.41)*2.0;
       o=float4(.30,.19,.09,Rect(float2(x,y),float2(1.0,.24),float2(.6,.24),fw));
       o=lerp(o,float4(.62,.62,.6,1),Rect(float2(x,y),float2(1.0,.56),float2(.19,.07),fw));
     }
     return o;
   }
   float4 Frag(V i):SV_Target{
     float kind=i.shop.x,seed=i.shop.y,half_=i.shop.z+.2;
     float3 N=normalize(i.n),V0=-normalize(i.world);
     float3 T=normalize(float3(-N.z,0,N.x)+float3(1e-5,0,0));
     float3 D=-V0;
     float facing=saturate(dot(V0,N));
     // the view ray in room space: along the front, up, and into the room
     float3 d=float3(dot(D,T),D.y,max(-dot(D,N),.04));
     float3 from=float3(i.at.x,clamp(i.at.y,.02,3.6),0);
     float2 fwp=max(fwidth(i.at),.002);
     float deep=kind<.5?9.:kind<1.5?7.:kind<2.5?6.:kind<3.5?5.:kind<4.5?6.:kind<5.5?5.5:kind<6.5?7.5:6.;
     deep*=.85+.3*frac(seed*.377);
     float high=3.7;
     float tx=(d.x>0?half_-from.x:-half_-from.x)/(abs(d.x)<1e-4?1e-4:d.x);
     float ty=(d.y>0?high-from.y:-from.y)/(abs(d.y)<1e-4?1e-4:d.y);
     float tz=deep/d.z;
     float t=max(0,min(tz,min(tx,ty)));
     float3 p=from+d*t;
     float spread=1.+t*.14/max(facing,.25);
     float2 fw=fwp*spread+.004;
     float fine=saturate(1.6-max(fw.x,fw.y)*14.);
     // paint of this shop
     float tone=frac(seed*.618);
     float3 paint=tone<.25?float3(.62,.58,.50):tone<.5?float3(.50,.53,.55):tone<.75?float3(.56,.45,.33):float3(.38,.43,.38);
     if(kind>1.5&&kind<2.5)paint=float3(.60,.56,.55);
     if(kind>4.5&&kind<5.5)paint=float3(.58,.60,.63);
     float3 c;
     float lamp=0;                                            // ceiling panels: light of their own
     if(t==tz){
       c=Wall(kind,p.x+seed*1.7,p.y,paint,seed,fine,fw);
       c*=.62+.38*saturate(p.y/1.8)+.12*saturate((p.y-2.4)/1.);
     }else if(t==tx){
       c=Wall(kind,p.z+seed*3.1+(d.x>0?11.:0.),p.y,paint,seed+1.,fine,fw)*.72;
     }else if(d.y>0){                                         // ceiling
       float2 g=float2(p.x/1.7+seed*.13,p.z/1.6);
       float2 q=abs(frac(g)-.5)*float2(1.7,1.6);
       float2 lf=fw*(1.+t*.25);
       float panel=Above(.42,q.x,lf.x)*Above(.13,q.y,lf.y+.02);
       if(kind>2.5&&kind<3.5)panel=Above(.17,length(q),lf.x+lf.y);   // food: small round lamps
       lamp=lerp(.12,panel,saturate(1.5-max(lf.x,lf.y)*5.));
       c=paint*.45+.1;
     }else{                                                   // floor
       float2 g=float2(p.x,p.z);
       bool wood=kind>.5&&kind<1.5||kind>3.5&&kind<4.5||kind>5.5;
       if(wood){
         float plank=floor(g.x/.16);
         c=float3(.36,.23,.12)*(.8+.35*Hash(float3(plank,floor(g.y/1.3+plank*.37),seed))*fine);
       }else{
         float2 cell=floor(g/.6);
         float check=fmod(abs(cell.x+cell.y),2.);
         c=(kind>2.5&&kind<3.5?float3(.16,.11,.09):float3(.40,.39,.36))*(.9+.16*check*fine);
       }
       c*=.75+.45*exp(-pow((frac(p.z/1.6)-.5)*3.,2.));      // under the lamps
     }
     // things standing on the floor, at two depths
     for(int k=0;k<2;k++){
       float zp=k==0?deep*.6:(kind>2.5&&kind<3.5?deep*.45:1.15+.5*frac(seed*.71));
       float tp=zp/d.z;
       if(tp>=t)continue;
       float3 q=from+d*tp;
       if(q.y>2.2||abs(q.x)>half_-.05)continue;
       if(k==1&&kind>2.5&&kind<3.5){                          // cafe tables by the window in front of the counter
         float x=frac(q.x/1.9+seed*.43)*1.9;float2 lf=fwp*(1.+tp*.2)+.004;
         float a=max(Rect(float2(x,q.y),float2(.95,.74),float2(.34,.025),lf),Rect(float2(x,q.y),float2(.95,.37),float2(.025,.37),lf));
         a=max(a,Rect(float2(abs(x-.95),q.y),float2(.58,.45),float2(.17,.025),lf));
         a=max(a,Rect(float2(abs(x-.95),q.y),float2(.74,.62),float2(.02,.33),lf));
         c=lerp(c,float3(.09,.055,.035),a);t=a>.5?tp:t;lamp*=1.-a;
         continue;
       }
       float2 lf=fwp*(1.+tp*.14/max(facing,.25))+.004;
       float4 s=Stand(kind,q.x+(k==1?seed*2.3+1.1:0.),q.y,seed+k*3.,saturate(1.6-max(lf.x,lf.y)*14.),lf);
       c=lerp(c,s.rgb*(k==0?.85:1.),s.a);lamp*=1.-s.a;
       if(s.a>.5)t=tp;
     }
     // light: open shops are lit, closed ones keep a little by the back wall
     float hour=_ValleyShops.x;
     float closes=kind<.5?23.5:kind>2.5&&kind<3.5?23.:kind>4.5&&kind<5.5?18.:seed>14.5?20.:21.75+frac(seed*.29)*1.75;
     float open=hour>=31.||hour<closes?1.:0.;
     float night=smoothstep(.02,.45,max(_ValleyClimate.x,.5*_ValleyClimate.y));
     bool warm=kind>2.5&&kind<4.5||kind>5.5&&kind<6.5||kind>.5&&kind<1.5&&seed<8.;
     float3 tint=warm?float3(1.10,.90,.66):kind>6.5||kind>.5&&kind<1.5?float3(1.02,.98,.90):float3(.90,.98,1.05);
     float nearFront=1.-.25*saturate(1.-p.z/1.2);
     float3 lit=(c*(.78+.22*saturate(p.y/high))*nearFront+lamp*.9)*tint*(.82+.35*frac(seed*.53));
     float3 shut=c*float3(.17,.19,.25)+float3(.30,.25,.16)*c*exp(-abs(p.x-half_*(frac(seed*.3)-.5))*.9)*saturate(p.z/deep*2.-.8)*3.;
     float3 evening=lerp(shut,lit*1.14,open);
     float3 noon=c*(.30+.20*saturate(1.-p.z/3.))*(1.-.22*_ValleyClimate.w)+lamp*.42*open*tint;
     float3 inside=lerp(noon,evening,night);
     // the frame shades what is just inside it
     inside*=1.-.28*saturate(1.-(half_-.2-abs(i.at.x))/.18)*(1.-night*.6);
     // a few shop windows carry posters or an opening-hours card on the glass
     float h=Hash(float3(seed,kind,floor((i.at.x+40.)/1.9)));
     if(h>.74){
       float2 m=float2(frac((i.at.x+40.)/1.9)*1.9,i.at.y);
       float2 centre=float2(.95,h>.87?1.55:.95),size=h>.87?float2(.30,.40):float2(.16,.11);
       float on=Rect(m,centre,size,fwp);
       float3 ink=h>.87?lerp(Goods(frac(h*7.3)),float3(.75,.73,.66),Above(m.y-centre.y,-.08,fwp.y)*Above(.2,m.y-centre.y,fwp.y)):float3(.7,.68,.6);
       inside=lerp(inside,ink*lerp(.5,open>.5?.8:.08,night),on);
     }
     // ---- the reflection: sky over a tree line, the lot below; faint after dark
     float2 wave=float2(sin(i.at.y*3.1+seed*4.)+.6*sin(i.at.x*2.3),sin(i.at.x*1.9+seed*7.))*.005;
     float3 U=float3(0,1,0);
     float3 R=reflect(-V0,normalize(N+T*wave.x+U*wave.y));
     float dusk=_ValleyClimate.y,rain=_ValleyClimate.w;
     float3 sky=lerp(float3(.52,.62,.74),float3(.17,.30,.55),saturate(R.y*1.9));
     sky=lerp(sky,float3(.56,.40,.30),dusk*(1.-saturate(R.y*3.)));
     float cloud=saturate(sin(R.x*7.+R.y*13.)+sin(R.z*9.-R.y*17.)-.7);
     sky=lerp(sky,float3(.66,.68,.71),cloud*.55*saturate(R.y*5.));
     sky=lerp(sky,float3(.36,.39,.43),saturate(rain*1.4));
     float3 world=i.world+_WorldSpaceCameraPos;
     float station=dot(world,T)+dot(R,T)*19./max(.35,dot(R,N));
     float ridge=.11+.06*sin(station*.33)+.04*sin(station*.87+2.)+.02*sin(station*2.6);
     float edge=fwidth(R.y)+.02;
     float3 env=lerp(float3(.050,.068,.045),sky,Above(R.y,ridge,edge));
     env=lerp(float3(.13,.13,.125),env,Above(R.y,-.06,edge+.04));
     float g=1.-facing;
     float F=.13+.72*g*g*g;
     float3 mirror=env*(1.-smoothstep(.0,.35,_ValleyClimate.x)*.93);
     F*=1.-.65*night*open;
     return float4(BlendDistanceFog(inside*(1.-F)+mirror*F,i.pos),1);
   }
   ENDHLSL
  }
 }
}
