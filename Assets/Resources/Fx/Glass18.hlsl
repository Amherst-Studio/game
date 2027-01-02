#ifndef AMHERST_GLASS18_INCLUDED
#define AMHERST_GLASS18_INCLUDED

#include "Assets/Resources/Fx/PaneDepth.hlsl"

// The room painted behind the glass of shops, schools, houses and town windows (workspace issue 112).
// Why a custom function: Shader Graph has no node that follows the view ray into a room and finds shelves,
// counters and curtains there. Everything else is Unity's Lit: the reflection of street and sky, sun, shade,
// lamps and fog. So nothing here draws a reflection, a Fresnel edge or fog.
//
// Paint: the colours of the room as Lit's base colour. Daylight that falls through the glass shows them, so a
//        pane in the shade is darker than one in the sun.
// Glow:  the lamps of the room, as Lit's emission. 1 is white on screen, whatever the hour.
//
// Glass18.cs sets both once a frame, for every pane in town.
float4 _Glass18Room;     // x: strength of all the lamps behind glass (the one setting), y: 0 by day .. 1 at night
float4 _Glass18Town;     // town windows. x: share that is lit, y: how bright
float4 _Glass18Sash;     // ground/upper lit shares, emission strength, world clock
TEXTURE2D(_Glass18SashMap);
SAMPLER(sampler_Glass18SashMap);
// NightTown.cs and NightLights.cs, as before.
float4 _ValleyHomes;     // share of homes awake, share of their windows lit, -, on
float4 _ValleyShops;     // hour on a 12..36 clock, on

// What stands behind the pane. The same numbers are in Glass18.cs.
#define GLASS18_SHOP 0.
#define GLASS18_MARKET 1.
#define GLASS18_CLASS 2.
#define GLASS18_HOUSE 3.
#define GLASS18_CHERRY 4.
#define GLASS18_TOWN 5.
#define GLASS18_SASH 6.
bool Glass18Is(float kind,float which){return abs(kind-which)<.5;}

// ---------------------------------------------------------------------------------------------------------
// Shop fronts from the building records. UV0 packs kind, seed and half width, UV1 is metres on the storefront.
// ---------------------------------------------------------------------------------------------------------
float Glass18Hash(float3 p){p=frac(p*.1031);p+=dot(p,p.zyx+31.32);return frac((p.x+p.y)*p.z);}
float Glass18Above(float x,float edge,float fw){return saturate((x-edge)/fw+.5);}
float Glass18Rect(float2 p,float2 c,float2 extent,float2 fw){
  float2 d=extent-abs(p-c);
  return saturate(d.x/fw.x+.5)*saturate(d.y/fw.y+.5);
}
float3 Glass18Goods(float pick){
  if(pick<.14)return float3(.42,.07,.05);
  if(pick<.28)return float3(.05,.16,.38);
  if(pick<.40)return float3(.50,.34,.04);
  if(pick<.52)return float3(.07,.27,.11);
  if(pick<.68)return float3(.55,.52,.44);
  if(pick<.80)return float3(.24,.10,.30);
  if(pick<.90)return float3(.06,.06,.07);
  return float3(.46,.20,.06);
}
float3 Glass18Muted(float pick){
  if(pick<.2)return float3(.07,.10,.17);
  if(pick<.4)return float3(.30,.27,.21);
  if(pick<.55)return float3(.24,.05,.05);
  if(pick<.7)return float3(.04,.04,.045);
  if(pick<.85)return float3(.10,.17,.12);
  return float3(.45,.44,.42);
}
// Rows of goods on shelves: s along the wall, y up. fine = 1 close by, 0 where the detail would alias.
float3 Glass18Shelves(float s,float y,float top,float pitch,float wide,float3 wall,float3 board,float seed,float fine,float2 fw,bool mild){
  float row=floor(y/pitch),cell=floor(s/wide);
  float pick=Glass18Hash(float3(cell,row,seed));
  float fill=Glass18Hash(float3(row,cell,seed+7.));
  float h=(.45+.45*fill)*pitch;
  float local=y-row*pitch;
  float item=Glass18Above(h,local,fw.y)*step(.12,fill)*saturate((.46-abs(frac(s/wide)-.5))*wide/fw.x+.5);
  float3 col=mild?Glass18Muted(pick):Glass18Goods(pick);
  float3 c=lerp(wall*.55,col,item);
  c=lerp(c,board,Glass18Above(.045,local,fw.y));
  float3 mean=lerp(wall*.55,mild?float3(.17,.15,.13):float3(.24,.17,.13),.55);
  c=lerp(mean,c,fine);
  return lerp(c,wall,Glass18Above(y,top,fw.y));
}
// Hanging clothes on a rail: shoulders at the rail, ragged hems.
float4 Glass18Rail(float s,float y,float rail,float seed,float fine,float2 fw){
  float cell=floor(s/.11);
  float pick=Glass18Hash(float3(floor(s/.55),rail,seed)),one=Glass18Hash(float3(cell,rail,seed+3.));
  float hem=rail-.62-.28*Glass18Hash(float3(floor(s/.55),3.,seed));
  float body=Glass18Above(y,hem+.04*one,fw.y)*Glass18Above(rail-.03-.09*abs(frac(s/.11)-.5),y,fw.y);
  float3 col=Glass18Muted(frac(pick+.12*step(.7,one)))*(.8+.4*one*fine);
  col*=1.-.3*fine*Glass18Above(abs(frac(s/.11)-.5),.38,fw.x*9.);
  float bar=Glass18Above(.012,abs(y-rail),fw.y);
  return float4(lerp(col,float3(.35,.35,.36),bar),max(body,bar));
}
// What covers the wall at the back (s along it, y up).
float3 Glass18Wall(float kind,float s,float y,float3 paint,float seed,float fine,float2 fw){
  float3 c=paint;
  if(kind<.5){                                             // grocery
    c=Glass18Shelves(s,y,2.1,.42,.19,paint,float3(.62,.62,.6),seed,fine,fw,false);
    c=lerp(c,float3(.05,.22,.09),Glass18Above(y,2.55,fw.y)*Glass18Above(3.05,y,fw.y));
    c=lerp(c,float3(.75,.74,.68),Glass18Rect(float2(frac(s/2.6)*2.6,y),float2(1.3,2.8),float2(.6,.09),fw)*fine);
  }else if(kind<1.5){                                      // clothing
    float4 r=Glass18Rail(s,y,1.75,seed,fine,fw);c=lerp(c,r.rgb,r.a*step(.3,frac(s/3.4+seed*.13)));
    float post=Glass18Rect(float2(frac(s/3.4+seed*.13)*3.4,y),float2(.5,1.45),float2(.36,.6),fw);
    c=lerp(c,Glass18Muted(Glass18Hash(float3(floor(s/3.4),seed,9.)))*1.3,post);
    c=lerp(c,Glass18Shelves(s,y-2.25,.5,.5,.38,paint,float3(.3,.2,.12),seed+1.,fine,fw,true),Glass18Above(y,2.25,fw.y)*Glass18Above(2.75,y,fw.y));
  }else if(kind<2.5){                                      // beauty, pharmacy
    c=Glass18Shelves(s,y,2.3,.36,.09,float3(.66,.62,.60),float3(.80,.78,.75),seed,fine,fw,false);
    c=lerp(c,float3(.78,.45,.48)*(seed>7.?float3(.6,1.,1.35):float3(1,1,1)),Glass18Above(y,2.5,fw.y)*Glass18Above(3.0,y,fw.y));
  }else if(kind<3.5){                                      // food: menu boards over a tiled wall
    float tile=max(Glass18Above(.02,abs(frac(s/.3)-.5)*.3-.13,fw.x),Glass18Above(.02,abs(frac(y/.15)-.5)*.15-.063,fw.y))*fine;
    c=lerp(seed>7.?float3(.42,.10,.07):float3(.55,.53,.47),paint*.6,tile*.6);
    c=lerp(c,paint,Glass18Above(y,1.9,fw.y));
    float x=frac(s/1.25)*1.25;
    float board=Glass18Rect(float2(x,y),float2(.62,2.45),float2(.54,.38),fw);
    float lines=Glass18Above(.025,abs(frac(y/.13)-.5)*.13,fw.y)*step(.35,Glass18Hash(float3(floor(x/.18),floor(y/.13),seed)))*fine;
    c=lerp(c,lerp(float3(.03,.035,.04),float3(.85,.7,.42),lines*.8),board);
  }else if(kind<4.5){                                      // books, cards, gifts: tall cases
    c=Glass18Shelves(s,y,2.55,.36,.065,float3(.50,.36,.21),float3(.42,.28,.15),seed,fine,fw,false);
    c=lerp(c,float3(.34,.22,.12),Glass18Above(abs(frac(s/1.3)-.5)*1.3,.6,fw.x)*Glass18Above(2.6,y,fw.y));
  }else if(kind<5.5){                                      // bank, phone, office
    c=lerp(paint,float3(.08,.20,.42),Glass18Rect(float2(frac(s/3.2)*3.2,y),float2(1.6,1.7),float2(.55,.55),fw)*step(.5,Glass18Hash(float3(floor(s/3.2),seed,1.))));
    c=lerp(c,float3(.02,.02,.03),Glass18Rect(float2(frac(s/3.2+.5)*3.2,y),float2(1.6,1.6),float2(.62,.37),fw));
    c=lerp(c,float3(.20,.42,.62),Glass18Rect(float2(frac(s/3.2+.5)*3.2,y),float2(1.6,1.6),float2(.56,.31),fw));
    c=lerp(c,float3(.10,.25,.50),Glass18Above(y,2.75,fw.y)*Glass18Above(2.95,y,fw.y));
  }else if(kind<6.5){                                      // home and furniture
    float cell=floor(s/1.4),pick=Glass18Hash(float3(cell,seed,4.));
    float2 p=float2(frac(s/1.4)*1.4,y);
    float frame=Glass18Rect(p,float2(.7,1.75),float2(.22+.2*pick,.3),fw);
    c=lerp(c,float3(.05,.03,.02),frame);
    c=lerp(c,Glass18Muted(pick)*1.5,Glass18Rect(p,float2(.7,1.75),float2(.17+.2*pick,.25),fw));
    c=lerp(c,Glass18Shelves(s,y,1.1,.5,.3,paint,float3(.25,.15,.08),seed,fine,fw,true),step(.62,pick)*Glass18Above(1.1,y,fw.y));
  }else{                                                   // shoes and sport: a wall of small shelves
    float pitch=.34,row=floor(y/pitch),cell=floor(s/.42);
    float2 p=float2(frac(s/.42)*.42,y-row*pitch);
    float shoe=max(Glass18Rect(p,float2(.21,.09),float2(.14,.045),fw),Glass18Rect(p,float2(.15,.14),float2(.07,.04),fw));
    float3 col=lerp(float3(.66,.65,.62),Glass18Goods(Glass18Hash(float3(cell,row,seed))),step(.35,Glass18Hash(float3(row,cell,seed))));
    float3 wall=lerp(paint,col,shoe);
    wall=lerp(wall,float3(.4,.3,.2),Glass18Above(.04,p.y,fw.y));
    c=lerp(c,lerp(lerp(paint,float3(.3,.25,.22),.4),wall,fine),Glass18Above(2.4,y,fw.y));
  }
  return c;
}
// What stands on the floor at one depth: rgb and cover.
float4 Glass18Stand(float kind,float s,float y,float seed,float fine,float2 fw){
  float4 o=0;
  if(kind<.5){                                             // gondola ends and crates
    float x=frac(s/2.7+seed*.29)*2.7;
    float unit=Glass18Rect(float2(x,y),float2(1.35,.8),float2(.62,.8),fw);
    o=float4(Glass18Shelves(s,y,1.55,.34,.17,float3(.3,.3,.3),float3(.6,.6,.58),seed+2.,fine,fw,false),unit);
    float fruit=Glass18Rect(float2(x,y),float2(.2,.33),float2(.55,.33),fw);
    o=lerp(o,float4(lerp(float3(.12,.07,.03),Glass18Goods(Glass18Hash(float3(floor(s/.09),floor(y/.09),seed))),Glass18Above(y,.4,fw.y)),1),fruit*step(.5,Glass18Hash(float3(floor(s/2.7+seed*.29),seed,2.))));
  }else if(kind<1.5){                                      // racks
    float x=frac(s/2.3+seed*.37)*2.3;
    float4 r=Glass18Rail(s,y,1.38,seed+5.,fine,fw);
    o=float4(r.rgb,r.a*Glass18Above(.75,abs(x-1.15),fw.x));
    float leg=Glass18Above(.02,abs(abs(x-1.15)-.74),fw.x)*Glass18Above(1.4,y,fw.y);
    o=lerp(o,float4(.25,.25,.26,1),leg);
  }else if(kind<2.5){                                      // low white stands
    float x=frac(s/2.4+seed*.21)*2.4;
    o=float4(.78,.76,.74,Glass18Rect(float2(x,y),float2(1.2,.42),float2(.68,.42),fw));
    float tops=Glass18Rect(float2(x,y),float2(1.2,1.0),float2(.6,.17),fw)*step(.45,Glass18Hash(float3(floor(s/.11),floor(y/.34),seed)))*saturate(.6+fine);
    o=lerp(o,float4(Glass18Goods(Glass18Hash(float3(floor(s/.11),1.,seed))),1),tops*Glass18Above(.035,abs(frac(s/.11)-.5)*.11,fw.x));
  }else if(kind<3.5){                                      // the counter, with its glass case and tills
    o=float4(seed>7.?float3(.16,.09,.05):float3(.07,.09,.10),Glass18Above(1.05,y,fw.y));
    o.rgb=lerp(o.rgb,float3(.55,.50,.40),Glass18Above(y,.98,fw.y));
    float x=frac(s/2.2+seed*.17)*2.2;
    o=lerp(o,float4(.42,.27,.12,1),Glass18Rect(float2(x,y),float2(.62,1.25),float2(.42,.2),fw)*.9);
    o=lerp(o,float4(.02,.02,.025,1),Glass18Rect(float2(x,y),float2(1.65,1.27),float2(.17,.16),fw));
    o=lerp(o,float4(.35,.55,.7,1),Glass18Rect(float2(x,y),float2(1.65,1.29),float2(.12,.09),fw));
  }else if(kind<4.5){                                      // tables of stacked books
    float x=frac(s/2.1+seed*.31)*2.1;
    o=float4(.17,.10,.05,max(Glass18Rect(float2(x,y),float2(1.05,.72),float2(.72,.045),fw),Glass18Rect(float2(abs(x-1.05),y),float2(.6,.36),float2(.04,.36),fw)));
    float stack=Glass18Rect(float2(x,y),float2(1.05,.87),float2(.64,.11),fw)*step(.2,Glass18Hash(float3(floor(s/.21),seed,6.)));
    o=lerp(o,float4(Glass18Goods(Glass18Hash(float3(floor(s/.21),floor(y/.05),seed))),1),stack);
  }else if(kind<5.5){                                      // desks and screens
    float x=frac(s/2.6+seed*.23)*2.6;
    o=float4(.45,.43,.40,max(Glass18Rect(float2(x,y),float2(1.3,.74),float2(.78,.04),fw),Glass18Rect(float2(x,y),float2(1.3,.36),float2(.62,.36),fw)));
    o.rgb=lerp(o.rgb,float3(.05,.12,.24),Glass18Above(.72,y,fw.y));
    o=lerp(o,float4(.03,.03,.035,1),Glass18Rect(float2(x,y),float2(1.05,1.02),float2(.27,.19),fw));
    o=lerp(o,float4(.45,.62,.75,1),Glass18Rect(float2(x,y),float2(1.05,1.03),float2(.23,.15),fw));
  }else if(kind<6.5){                                      // sofas and floor lamps
    float x=frac(s/3.1+seed*.19)*3.1;
    float3 cloth=Glass18Muted(Glass18Hash(float3(floor(s/3.1+seed*.19),seed,8.)))*1.3;
    o=float4(cloth,max(Glass18Rect(float2(x,y),float2(1.2,.34),float2(.95,.26),fw),Glass18Rect(float2(x,y),float2(1.2,.62),float2(.72,.3),fw)));
    o=lerp(o,float4(.06,.05,.04,1),Glass18Rect(float2(x,y),float2(2.55,.72),float2(.015,.72),fw));
    o=lerp(o,float4(2.2,1.6,.8,1),Glass18Rect(float2(x,y),float2(2.55,1.56),float2(.19,.14),fw));
  }else{                                                   // benches and display blocks
    float x=frac(s/2.0+seed*.41)*2.0;
    o=float4(.30,.19,.09,Glass18Rect(float2(x,y),float2(1.0,.24),float2(.6,.24),fw));
    o=lerp(o,float4(.62,.62,.6,1),Glass18Rect(float2(x,y),float2(1.0,.56),float2(.19,.07),fw));
  }
  return o;
}
void Glass18Shop(float3 world,float3 normal,float4 uv0,float4 uv1,out float3 paint,out float3 glow){
  float code=floor(uv0.x*256.);
  float kind=floor(code/16.),seed=fmod(code,16.),half_=floor(uv0.y*256.)*.1+.2;
  float2 at=uv1.xy;
  float3 N=normalize(normal),D=normalize(world-_WorldSpaceCameraPos);
  float3 T=normalize(float3(-N.z,0,N.x)+float3(1e-5,0,0));
  float facing=saturate(-dot(D,N));
  // the view ray in room space: along the front, up, and into the room
  float3 d=float3(dot(D,T),D.y,max(-dot(D,N),.04));
  float3 from=float3(at.x,clamp(at.y,.02,3.6),0);
  float2 fwp=max(fwidth(at),.002);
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
  float3 coat=tone<.25?float3(.62,.58,.50):tone<.5?float3(.50,.53,.55):tone<.75?float3(.56,.45,.33):float3(.38,.43,.38);
  if(kind>1.5&&kind<2.5)coat=float3(.60,.56,.55);
  if(kind>4.5&&kind<5.5)coat=float3(.58,.60,.63);
  float3 c;
  float lamp=0;                                            // ceiling panels: light of their own
  if(t==tz){
    c=Glass18Wall(kind,p.x+seed*1.7,p.y,coat,seed,fine,fw);
    c*=.62+.38*saturate(p.y/1.8)+.12*saturate(p.y-2.4);
  }else if(t==tx){
    c=Glass18Wall(kind,p.z+seed*3.1+(d.x>0?11.:0.),p.y,coat,seed+1.,fine,fw)*.72;
  }else if(d.y>0){                                         // ceiling
    float2 g=float2(p.x/1.7+seed*.13,p.z/1.6);
    float2 q=abs(frac(g)-.5)*float2(1.7,1.6);
    float2 lf=fw*(1.+t*.25);
    float panel=Glass18Above(.42,q.x,lf.x)*Glass18Above(.13,q.y,lf.y+.02);
    if(kind>2.5&&kind<3.5)panel=Glass18Above(.17,length(q),lf.x+lf.y);   // food: small round lamps
    lamp=lerp(.12,panel,saturate(1.5-max(lf.x,lf.y)*5.));
    c=coat*.45+.1;
  }else{                                                   // floor
    float2 g=float2(p.x,p.z);
    bool wood=kind>.5&&kind<1.5||kind>3.5&&kind<4.5||kind>5.5;
    if(wood){
      float plank=floor(g.x/.16);
      c=float3(.36,.23,.12)*(.8+.35*Glass18Hash(float3(plank,floor(g.y/1.3+plank*.37),seed))*fine);
    }else{
      float2 cell=floor(g/.6);
      float check=fmod(abs(cell.x+cell.y),2.);
      c=(kind>2.5&&kind<3.5?float3(.16,.11,.09):float3(.40,.39,.36))*(.9+.16*check*fine);
    }
    float under=(frac(p.z/1.6)-.5)*3.;
    c*=.75+.45*exp(-under*under);                          // under the lamps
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
      float a=max(Glass18Rect(float2(x,q.y),float2(.95,.74),float2(.34,.025),lf),Glass18Rect(float2(x,q.y),float2(.95,.37),float2(.025,.37),lf));
      a=max(a,Glass18Rect(float2(abs(x-.95),q.y),float2(.58,.45),float2(.17,.025),lf));
      a=max(a,Glass18Rect(float2(abs(x-.95),q.y),float2(.74,.62),float2(.02,.33),lf));
      c=lerp(c,float3(.09,.055,.035),a);t=a>.5?tp:t;lamp*=1.-a;
      continue;
    }
    float2 lf=fwp*(1.+tp*.14/max(facing,.25))+.004;
    float4 s=Glass18Stand(kind,q.x+(k==1?seed*2.3+1.1:0.),q.y,seed+k*3.,saturate(1.6-max(lf.x,lf.y)*14.),lf);
    c=lerp(c,s.rgb*(k==0?.85:1.),s.a);lamp*=1.-s.a;
    if(s.a>.5)t=tp;
  }
  // The room's own light: open shops are lit, closed ones keep a little by the back wall. NightTown.cs has the same hours.
  float hour=_ValleyShops.x;
  float closes=kind<.5?23.5:kind>2.5&&kind<3.5?23.:kind>4.5&&kind<5.5?18.:seed>14.5?20.:22.+floor(frac(seed*.29)*4.)*.5;
  float open=hour>=31.||hour<closes?1.:0.;
  bool warm=kind>2.5&&kind<4.5||kind>5.5&&kind<6.5||kind>.5&&kind<1.5&&seed<8.;
  float3 tint=warm?float3(1.10,.90,.66):kind>6.5||kind>.5&&kind<1.5?float3(1.02,.98,.90):float3(.90,.98,1.05);
  float nearFront=1.-.25*saturate(1.-p.z/1.2);
  float3 lit=(c*(.78+.22*saturate(p.y/high))*nearFront+lamp*.9)*tint*(.82+.35*frac(seed*.53));
  float3 shut=c*float3(.17,.19,.25)+float3(.30,.25,.16)*c*exp(-abs(p.x-half_*(frac(seed*.3)-.5))*.9)*saturate(p.z/deep*2.-.8)*3.;
  glow=lerp(shut,lit*1.14,open);
  // Little daylight finds its way in and out again, most of it at the front. So by day the street in the glass wins.
  paint=min(c,1.)*(.09+.13*saturate(1.-p.z/3.));
  // the frame shades what is just inside it
  float rim=saturate(1.-(half_-.2-abs(at.x))/.18);
  paint*=1.-.28*rim;glow*=1.-.12*rim;
  // a few shop windows carry posters or an opening-hours card on the glass
  float h=Glass18Hash(float3(seed,kind,floor((at.x+40.)/1.9)));
  if(h>.74){
    float2 m=float2(frac((at.x+40.)/1.9)*1.9,at.y);
    float2 centre=float2(.95,h>.87?1.55:.95),size=h>.87?float2(.30,.40):float2(.16,.11);
    float on=Glass18Rect(m,centre,size,fwp);
    float3 ink=h>.87?lerp(Glass18Goods(frac(h*7.3)),float3(.75,.73,.66),Glass18Above(m.y-centre.y,-.08,fwp.y)*Glass18Above(.2,m.y-centre.y,fwp.y)):float3(.7,.68,.6);
    paint=lerp(paint,ink*.6,on);
    glow=lerp(glow,ink*(open>.5?.7:.06),on);
  }
}

// ---------------------------------------------------------------------------------------------------------
// Hand-made buildings. The pane's number (UV0.x) says which window it is, UV0.y is the height.
// Two lanes run side by side: 'paint' is the room without its lamps, 'room' the same with them on.
// ---------------------------------------------------------------------------------------------------------
float Glass18Noise(float a){return frac(29.75*frac(a*.131)*frac(a*.257));}
float Glass18Band(float a,float w){
  float edge=max(fwidth(a)*.58,.004);
  return 1.-smoothstep(w-edge,w+edge,abs(frac(a)-.5));
}
struct Glass18Ray{float3 world;float2 pane;float3 eye;float3 tangent;float facing;float2 ray;};

// The nine homes of Cherry Lane share one material. The mirrored map turns their U round.
void Glass18Cherry(Glass18Ray i,out float3 paint,out float3 glow){
  float key=floor(i.pane.x);
  float2 uv=float2(frac(i.pane.x),i.pane.y);
  float seed=Glass18Noise(key+27.),draw=Glass18Noise(key+82.),dye=Glass18Noise(key+9.);
  float lit=step(.49,Glass18Noise(key+13.)),bright=.8;
  if(_ValleyHomes.w>.5){
    // Hourly, like the record-built houses. A few keep late hours.
    float late=step(length(i.world.xz-float2(661.5,1018.)),11.);
    float house=lerp(Glass18Noise(dot(floor(i.world.xz/21.),float2(7.,53.))+5.),.3,late);
    // An asleep cell keeps a few lamps, so no house reads as abandoned.
    float awake=step(house,_ValleyHomes.x);
    lit=step(Glass18Noise(key+13.),_ValleyHomes.y*lerp(.35,1.,awake)*lerp(1.,1.3,late));
    bright=1.9;
  }
  // xyz: colour without the lamp. w: how much of the lamp reaches it.
  float2 sight=i.ray*float2(-.93,.68);
  float2 back=uv+sight*1.94;
  float bounce=saturate(1.-.52*abs(back.x-.25-.48*draw)-.64*abs(back.y-.53));
  float shelf=1.-smoothstep(.12,.22,back.y+.36*seed);
  float4 room=float4(lerp(float3(.016,.022,.025),float3(.066,.057,.045),bounce),.16+.72*bounce)*(1.-.49*shelf);
  float2 cloth=uv+sight*.245;
  float2 aa=max(.003,.65*fwidth(cloth));
  float track=abs(cloth.x-.43-.15*dye);
  float opening=.075+.49*draw;
  float curtain=smoothstep(opening-aa.x,opening+aa.x,track);
  float fold=cos(cloth.x*71.+dye*4.)*(1.-smoothstep(.012,.032,aa.x));
  float4 fabric=float4(lerp(float3(.115,.078,.057),float3(.145,.161,.164),dye),.65)*(.79+.185*fold)*(.66+.34*saturate(cloth.y));
  room=lerp(room,fabric,.89*curtain);
  float2 shade=uv+sight*.161;
  float drop=.28+.96*seed;
  float hem=smoothstep(drop-aa.y,drop+aa.y,shade.y);
  float ribs=cos(shade.y*159.)*(1.-smoothstep(.005,.014,aa.y));
  float4 linen=float4(lerp(float3(.201,.178,.134),float3(.13,.139,.135),dye),.51)*(.88+.105*ribs);
  room=lerp(room,linen,hem*.91);
  float2 behind=.5-abs(uv+sight*.115-.5);
  float edge=min(behind.x,behind.y);
  float stop=max(aa.x,aa.y);
  float sill=1.-smoothstep(-stop,stop,uv.y+sight.y*.115);
  float4 liner=float4(float3(.038,.034,.029)+sill*float3(.091,.081,.067),.13);
  room=lerp(liner,room,smoothstep(-stop,stop,edge));
  float2 rim=.5-abs(uv-.5);
  room*=.64+.36*smoothstep(0.,.072,min(rim.x,rim.y));
  paint=room.rgb;
  glow=(room.rgb+float3(.38,.196,.068)*room.w)*lit*bright*_Glass18Room.y;
}

void Glass18Places(float kind,Glass18Ray i,out float3 paint,out float3 glow){
  bool classroom=Glass18Is(kind,GLASS18_CLASS),houseMode=Glass18Is(kind,GLASS18_HOUSE),market=!classroom&&!houseMode;
  // Perspective interpolation can put a constant shop ID on either side of a room boundary.
  if(market && i.pane.x >= 999.5) i.pane.x=round(i.pane.x);
  float s=dot(i.world,i.tangent),h=i.pane.y;
  float2 here=float2(s,h);
  // Two distances behind the glass give the lights and the displays different parallax.
  float2 q=here+i.ray*5.9,front=here+i.ray*1.22;
  float lamp=Glass18Band(q.x*.48,.31)*(1.-smoothstep(.058,.094+fwidth(q.y),abs(q.y-3.09)));
  float rack=Glass18Noise(floor(front.x*.89));
  float display=smoothstep(.28,.36,front.y)*(1.-smoothstep(1.02,1.15,front.y-.91*rack));
  paint=lerp(float3(.009,.017,.022),float3(.054,.039,.029),Glass18Noise(floor(q.x*.32)));
  paint+=display*Glass18Band(front.x*.89,.414)*lerp(float3(.028,.056,.082),float3(.176,.07,.032),rack);
  paint+=.025*Glass18Band(q.x*.56,.031)*step(.08,q.y);
  float3 room=paint+lamp*float3(.81,.64,.43);
  float3 shopRoom=0;
  float shopOpen=0;
  if(market&&i.pane.x>=1000.){
    // Painted district shops start at 1000: a display in front, a row of pendants, a deeper counter.
    float shop=fmod(i.pane.x,1000.);
    bool stacks=i.pane.x>=2000.&&i.pane.x<3000.,doorway=i.pane.x>=3000.;
    float seed=Glass18Noise(shop+5.);
    float2 mid=here+i.ray*2.97,nearCase=here+i.ray*.624;
    const float dayWarm=.51,nightWarm=1.09;
    float3 gold=float3(.98,.58,.23);
    float timber=Glass18Band(q.x*1.07,.048);
    float counter=smoothstep(.12,.17,mid.y)*(1.-smoothstep(.96,1.08,mid.y));
    float3 base=lerp(float3(.013,.023,.026),float3(.106,.059,.033),seed)*(1.-.41*timber);
    float ht=mid.y-2.21-.48*seed;
    float off=abs(frac(mid.x*(.28+.216*seed))-.5)*2.14;
    float pool=1.-smoothstep(.048,.45,length(float2(off,ht)));
    float fixture=1.-smoothstep(.086,.11+fwidth(ht),abs(ht));
    float shade=1.-smoothstep(.073,.099+fwidth(off),off+ht*(.41+.51*seed));
    float cord=1.-.58*step(.08,ht)*(1.-smoothstep(.001,.013+fwidth(off),off));
    paint=(base*dayWarm+gold*.069*counter)*cord;
    room=(base*nightWarm+gold*.069*counter+gold*nightWarm*(pool*.22+fixture*shade*1.36)*step(.35,seed))*cord;
    float2 shelf=nearCase*float2(11.18,2.71);
    float spine=Glass18Noise(floor(shelf.x)+87.*floor(shelf.y));
    float mask=smoothstep(.26,.31,nearCase.y)*(1.-smoothstep(1.46,1.53,nearCase.y));
    float3 cover=lerp(float3(.044,.164,.192),float3(.45,.081,.032),spine);
    cover=lerp(cover,float3(.63,.534,.311),step(.7,Glass18Noise(floor(shelf.x)*1.71+floor(shelf.y))));
    cover*=.23+.62*Glass18Band(shelf.x,.44)*step(frac(shelf.y),.61+.32*spine);
    cover+=Glass18Band(shelf.y+.5,.054)*float3(.246,.153,.092);
    cover+=Glass18Band(shelf.y-.092,.039)*.143;
    float2 seat=front*float2(.87,1.);
    float seatBack=Glass18Band(seat.x,.28)*smoothstep(.43,.51,seat.y)*(1.-smoothstep(.75,.89,seat.y));
    float foliage=Glass18Band(seat.x*.57,.12)*(1.-smoothstep(.07,.38,abs(seat.y-.84)))*(.7+.3*sin(seat.x*49.));
    // Books and stacked goods share the case. Dining rooms stay open above their window seats.
    float full=mask*(stacks?1.:0.)*(1.-smoothstep(.41,1.35,fwidth(shelf.x)));
    if(!stacks&&!doorway){
      float3 seats=float3(.18,.077,.041)*seatBack+float3(.029,.089,.026)*foliage;
      paint=lerp(paint,seats,.27*mask);room=lerp(room,seats,.27*mask);
    }
    if(doorway){paint*=.37;room*=.37;}
    paint=lerp(paint,cover*dayWarm,full);room=lerp(room,cover*nightWarm,full);
    room+=lamp*float3(.185,.128,.068);
    // Most close near 22:00, one in four later. NightTown.cs has the same rule for the light on the sidewalk.
    if(_ValleyShops.y>.5){
      float closes=seed<.75?22.:seed<.875?23.:23.5;
      shopOpen=(_ValleyShops.x>=31.||_ValleyShops.x<closes)?1.:0.;
      float3 wall=lerp(float3(.50,.33,.17),float3(.44,.36,.25),Glass18Noise(shop+31.));
      wall*=(.55+.55*smoothstep(.2,2.9,mid.y))*(1.-.45*timber);
      shopRoom=wall+room*1.7+gold*(pool*.3+fixture*shade*.9)+lamp*float3(.3,.24,.16);
      if(stacks)shopRoom=lerp(shopRoom,cover*1.35+.05,mask*.8);
      if(doorway)shopRoom*=.75;
      shopRoom*=(.8+.4*Glass18Noise(shop+17.))*float3(1.05,.91,.7);
    }
  }
  if(classroom&&i.pane.x>511.5){
    // Notices, low cabinets and a back wall. All stay anchored in the room as the viewer moves.
    float key=floor(i.pane.x+.5)-512.;
    float2 deep=here+i.ray*5.4,cabinet=here+i.ray*1.42,notice=here+i.ray*.072;
    float seed=Glass18Noise(key+14.);
    float panel=Glass18Band(deep.x*.252,.347)*smoothstep(.97,1.09,deep.y)*(1.-smoothstep(2.11,2.26,deep.y));
    float3 wall=lerp(float3(.111,.102,.084),float3(.042,.071,.068),panel);
    wall+=float3(.05,.048,.039)*smoothstep(2.5,3.05,deep.y);
    wall*=.58+.42*smoothstep(-.46,.68,deep.y);
    float shelf=1.-smoothstep(.85,.92,cabinet.y);
    float seam=Glass18Band(cabinet.x*1.23,.45);
    float lip=1.-smoothstep(.016,.04+fwidth(cabinet.y),abs(cabinet.y-.907));
    paint=lerp(wall,float3(.085,.062,.042)*(.62+.38*seam),shelf)+float3(.078,.061,.042)*lip;
    float2 tile=float2(s,0)+float2(dot(-i.eye,i.tangent),i.facing)*(3.08-h)/max(.04,-i.eye.y);
    float lum=Glass18Band(tile.x*.43,.234)*Glass18Band(tile.y*.403,.087)*smoothstep(.09,.28,-i.eye.y)*(1.-smoothstep(4.4,6.8,tile.y));
    room=paint+float3(.32,.285,.218)*lum;
    // A few paper sheets above the sash. Their small details fade as they reach pixel size.
    float station=notice.x*1.81+.8*seed+.5;
    float slot=floor(station);
    float card=Glass18Noise(slot+1.23*key),shape=Glass18Noise(.71*slot+.251*key+42.),tilt=Glass18Noise(1.43*slot+key);
    float2 sheet=float2((frac(station)-.5-.29*(shape-.5))/1.81,notice.y-1.46-.18*tilt-.105*(seed-.5));
    sheet+=float2(sheet.y,-sheet.x)*(.24*shape-.12);
    float2 halfSize=lerp(float2(.079,.118),float2(.128,.083),step(.62,shape))*(.79+.42*tilt);
    float2 aa=max(.003,.66*fwidth(notice));
    float2 edge=1.-smoothstep(halfSize-aa,halfSize+aa,abs(sheet));
    float mask=edge.x*edge.y*step(.59,card)*(1.-smoothstep(.11,.35,fwidth(station)));
    float3 paper=lerp(float3(.265,.224,.172),float3(.159,.221,.245),smoothstep(.68,.92,card));
    float ink=Glass18Band(sheet.y*24.+shape,.18)*(1.-smoothstep(.011,.031,aa.y));
    float dab=length(sheet-float2(.044*(tilt-.5),.035*(shape-.5)));
    paper*=1.-lerp(.26*ink,.31*(1.-smoothstep(.022,.038+aa.y,dab)),step(.53,tilt));
    paint=lerp(paint,paper,mask);
    room=lerp(room,paper,mask)*(.55+.54*step(.55,seed));
  }else if(classroom){
    // The school's entrance glass: an inner reveal and a ceiling diffuser behind the real trim.
    float2 hall=here+i.ray*2.48;
    float reveal=Glass18Band(hall.x*.96,.455);
    float inset=smoothstep(.58,.89,hall.y)*(1.-smoothstep(2.17,2.36,hall.y));
    paint=lerp(float3(.027,.031,.036),lerp(float3(.093,.080,.064),float3(.035,.054,.061),inset),reveal);
    float2 ceiling=float2(s,0)+float2(dot(-i.eye,i.tangent),i.facing)*(3.1-h)/max(.04,-i.eye.y);
    float lighting=Glass18Band(ceiling.x*.42,.222)*Glass18Band(ceiling.y*.423,.086)*smoothstep(.08,.22,-i.eye.y)*(1.-smoothstep(3.4,5.2,ceiling.y));
    room=paint+lighting*float3(.24,.213,.172);
  }
  if(houseMode){
    // Curtains inside the trim, and a second layer of warm light on the back wall.
    float id=floor(i.pane.x);
    float variation=Glass18Noise(id+7.);
    float2 uv=float2(frac(i.pane.x),h);
    float2 drape=uv+i.ray*float2(.105,.07),back=uv+i.ray*float2(1.84,1.27);
    float drawn=smoothstep(.295,.348,abs(drape.x-.5)+.11*variation);
    float folds=.67+.22*sin(drape.x*93.)+.08*cos(drape.x*54.);
    float light=step(.34,Glass18Noise(id+13.));
    float3 warm=float3(.98,.54,.21);
    float wash=1.-smoothstep(.08,.82,length(back-float2(.23+variation*.36,.64)));
    paint=float3(.013,.021,.028)+.016*Glass18Band(back.x*.56,.327);
    room=paint+(.06+.49*wash)*warm*light;
    float3 cloth=float3(.063,.063,.058);
    paint=lerp(paint,cloth*folds,drawn);
    room=lerp(room,lerp(cloth,warm*.59,light)*folds,drawn);
    float blinds=smoothstep(.94-.37*variation,.96-.37*variation,drape.y);
    float slats=Glass18Band(drape.y*39.,.21)*(1.-smoothstep(.008,.036,fwidth(drape.y)));
    float3 blind=(.064+.035*slats)*float3(1.,.97,.87);
    paint=lerp(paint,blind,blinds);room=lerp(room,blind+.2*warm*light,blinds);
    float jamb=.68+.32*smoothstep(.01,.066,min(uv.x,1.-uv.x));
    paint*=jamb;room*=jamb;
    if(i.pane.x>=256.&&i.pane.x<507.){
      // Panes with a shade and a drape at depths of their own.
      float seed=Glass18Noise(id+31.),tilt=Glass18Noise(id+63.);
      float2 closeUV=uv+i.ray*float2(.055,.071),curtain=uv+i.ray*float2(.14,.19);
      float gauze=smoothstep(.25,.63,tilt);
      float drapeEdge=lerp(.10,.49,seed);
      float pulled=smoothstep(drapeEdge-.015,drapeEdge+.015,abs(curtain.x-(.47+.14*seed)));
      float fade=1.-smoothstep(.009,.043,fwidth(curtain.x));
      float pleat=.81+fade*(.146*cos(curtain.x*92.)+.064*sin(curtain.x*41.));
      float3 heavy=lerp(float3(.113,.099,.08),float3(.131,.142,.138),tilt)*pleat*(.7+.43*smoothstep(.03,.92,curtain.y));
      float3 lampTone=float3(.46,.254,.108)*step(.35,Glass18Noise(id+13.));
      float a=saturate(pulled+.18*gauze)*.91;
      paint=lerp(paint,heavy,a);room=lerp(room,heavy+lampTone,a);
      float roll=lerp(.16,1.08,Glass18Noise(id+73.));
      float hem=smoothstep(roll-.008,roll+.008,closeUV.y)*.88;
      float louver=Glass18Band(closeUV.y*32.,.27)*(1.-smoothstep(.008,.033,fwidth(closeUV.y)));
      float3 linen=(.098+.046*louver)*float3(1.,.967,.88);
      paint=lerp(paint,linen,hem);room=lerp(room,linen+lampTone*.71,hem);
    }
  }
  if(market&&i.pane.x<-1900.){
    // Town Hall's inset glazing: a dimmer room with cloth blinds and a second plane behind the sash.
    float along=i.pane.x+2048.;
    float2 recess=float2(along,h)+i.ray*.38,deep=float2(along,h)+i.ray*3.6;
    float bay=Glass18Noise(floor((along+32.)*.72));
    float drawn=smoothstep(9.7,10.,recess.y+bay*1.87)*step(.38,bay);
    float linen=.72+.16*cos(recess.x*15.7)+.08*cos(recess.x*23.5);
    float shaft=Glass18Band(deep.x*.315,.14)*smoothstep(7.,8.,deep.y);
    paint=float3(.012,.017,.019)+float3(.16,.098,.033)*shaft*.12;
    room=float3(.012,.017,.019)+float3(.16,.098,.033)*shaft*.8;
    paint=lerp(paint,linen*float3(.19,.16,.119),drawn*.67);room=lerp(room,linen*float3(.19,.16,.119),drawn*.67);
  }
  // Only the warm, lamp-lit parts of a room give light. The rest is seen by the light that falls in.
  glow=room*lerp(.08,.75,saturate((room.r-room.b-.03)*7.));
  glow=lerp(glow,shopRoom,shopOpen);
  if(houseMode)glow*=_Glass18Room.y;                       // nobody has the lamps on at noon
  // Earlier market panes also carry whole IDs. Town Hall and homes pack a continuous U.
  float paneId=(market && i.pane.x>=-1900.) ? round(i.pane.x) : floor(i.pane.x+(classroom?.5:0.));
  float vary=.89+.12*Glass18Noise(paneId);
  paint*=vary;glow*=vary;
}

// ---------------------------------------------------------------------------------------------------------
// Plain windows of the town model. One triangle can cover several storeys, so the room is found in the world.
// ---------------------------------------------------------------------------------------------------------
float Glass18Pick(float2 p){
  float3 q=frac(float3(p.xyx)*.1031);
  q+=dot(q,q.yzx+33.33);
  return frac((q.x+q.y)*q.z);
}
float3 Glass18TownGlow(float3 site){
  float3 grid=site/float3(2.6,3.1,2.6)+float3(.13,.37,.71);
  float3 room=floor(grid);
  float on=step(Glass18Pick(room.xz+room.y*19.19),_Glass18Town.x*.8)*step(.0001,_Glass18Town.y);
  float other=Glass18Pick(room.zx*1.7+room.y*7.3+3.1);
  float3 tone=float3(1.,.72,.44)*lerp(float3(1,1,1),float3(.86,1.12,1.7),step(.8,other));
  return on*tone*(.55+.45*frac(grid.y))*(.55+.7*frac(other*5.3))*_Glass18Town.y;
}

float Glass18SashSeed(float4x4 pose){
  return Glass18Pick(float2(pose._m00*613.7+pose._m11*71.3,pose._m20*419.9));
}
void Glass18Sash(float4 uv,out float3 paint,out float3 glow){
  paint=SAMPLE_TEXTURE2D(_Glass18SashMap,sampler_Glass18SashMap,uv.xy).rgb;
  glow=0.;
  if(_Glass18Sash.z<=0.)return;
  float house=Glass18SashSeed(GetObjectToWorldMatrix());
  bool ground=uv.w<2.;
  float share=ground?_Glass18Sash.x:_Glass18Sash.y;
  if(frac(house*13.7)<.11||frac(uv.z+house)>share)return;
  float alt=frac(uv.w+house*7.31);
  float3 tone=alt>=.93?float3(.82,.90,1.):alt>.46?float3(1.,.75,.47):float3(1.,.64,.35);
  float brightness=.7+.55*frac(alt*3.7);
  if(ground&&frac(alt*5.3+house*3.1)>=.84){
    tone=float3(.4,.55,1.);
    float tick=floor(_Glass18Sash.w*(4.+5.*alt)+house*40.);
    brightness*=.38+.62*Glass18Pick(float2(tick,house*91.+alt*17.));
  }
  float frame=paint.b<=paint.r*1.02?smoothstep(.45,.62,paint.r):0.;
  float mask=min(1.25,(1.-frame)*(.42+2.4*dot(paint,float3(.3,.59,.11))));
  glow=tone*mask*brightness*(1.6*_Glass18Sash.z);
}

// ---------------------------------------------------------------------------------------------------------
// The two functions of Glass18.shadergraph.
// ---------------------------------------------------------------------------------------------------------
void Glass18Depth_float(float3 PositionOS,float Kind,out float3 Biased)
{
#if defined(SHADERPASS_META)&&(SHADERPASS==SHADERPASS_META)
    Biased=PositionOS;
#else
    // Shop glass lies a few millimetres in front of the old wall colour and hand-made panes lie on it, so both
    // are drawn a touch nearer to the eye. Town windows are the wall itself and stay where they are.
    if(Glass18Is(Kind,GLASS18_SHOP))PaneDepth_float(PositionOS,Biased);
    else if(Glass18Is(Kind,GLASS18_TOWN)||Glass18Is(Kind,GLASS18_SASH))Biased=PositionOS;
    else TownDepth_float(PositionOS,Biased);
#endif
}

void Glass18_float(float3 PositionWS,float3 NormalWS,float4 UV0,float4 UV1,float Kind,out float3 Paint,out float3 Glow)
{
    // What a plain window of the town looks like by day, and the average of a room for the bounced light.
    Paint=float3(.079,.11,.128);
    Glow=0;
#if defined(SHADERPASS_META)&&(SHADERPASS==SHADERPASS_META)
    // Bounced light asks for one colour per material, with no eye and no windows, so a room cannot be drawn here.
    // The light on the sidewalk in front of a lit window is drawn by NightTown.cs and would count twice.
    return;
#else
    if(Glass18Is(Kind,GLASS18_SASH)){Glass18Sash(UV0,Paint,Glow);return;}
    if(Glass18Is(Kind,GLASS18_TOWN)){Glow=Glass18TownGlow(PositionWS);return;}
    if(Glass18Is(Kind,GLASS18_SHOP))Glass18Shop(PositionWS,NormalWS,UV0,UV1,Paint,Glow);
    else{
        Glass18Ray i;
        // Undo TownDepth: the exact point on the pane.
        i.world=PositionWS+(PositionWS-_WorldSpaceCameraPos)*(.001/.999);
        i.pane=UV0.xy;
        float3 N=normalize(NormalWS);
        i.eye=normalize(_WorldSpaceCameraPos-i.world);
        i.facing=max(.14,dot(i.eye,N));
        i.tangent=float3(N.z,0,-N.x);
        i.ray=float2(dot(-i.eye,i.tangent),-i.eye.y)/i.facing;
        if(Glass18Is(Kind,GLASS18_CHERRY))Glass18Cherry(i,Paint,Glow);
        else Glass18Places(Kind,i,Paint,Glow);
    }
    Glow*=_Glass18Room.x;
#endif
}

#endif
