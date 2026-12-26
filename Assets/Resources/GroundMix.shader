Shader "Hidden/Amherst/GroundMix" {
 Properties {
    _MainTex ("Land use", 2D)="white"{}
    _Asphalt ("Asphalt", 2D)="gray"{}
    _Edge ("Offset from road edge", 2D)="black"{}
    _HasEdge ("Uses road edge", Float)=0
    _Verge ("Curb, grass, asphalt walks and concrete walks", 2D)="black"{}
    _HasVerge ("Uses raised edge", Float)=0
    _Frontage ("Lot, dryness, mowing and contact", 2D)="black"{}
    _HasFrontage ("Has front lawns", Float)=0
    _Aprons ("Road returns, drives, gravel and private walks", 2D)="black"{}
    _HasAprons ("Has town paving", Float)=0
    _Mown ("Mown turf and foundation beds", 2D)="black"{}
    _HasMown ("Has mown yards", Float)=0
    _HasCondition ("Has condition survey", Float)=0
    _Condition ("Surface age, extent, edge and traffic", 2D)="black"{}
    _Yard ("Cherry Lane beds and apron wear", 2D)="black"{}
    _Foot ("Plant contact", 2D)="black"{}
    _Duff ("Forest litter", 2D)="gray"{}
    _Soil ("Rocky soil", 2D)="gray"{}
    _Grass ("Grass", 2D)="gray"{}
    _BankDepth ("Signed water distance", 2D)="black"{}
    _PondLand ("Jackson Trail and beaches", 2D)="black"{}
    _NorthShade ("Contact shade", 2D)="white"{}
    _HasBank ("Touches pond", Float)=0
    _Groundwork ("Asphalt, walk, gravel distance and authority", 2D)="black"{}
    _GroundSeal ("Street edge distance and drive mouths", 2D)="black"{}
    _HasGroundwork ("Has public record ground", Float)=0
    _Layered ("Macro colour only", Float)=0
    _Rally21 ("Rally track in this page", Float)=0
 }
 SubShader {
    Cull Off ZTest Always ZWrite Off
    CGINCLUDE
    // Wildwood PARKING 999. Read its signed verge in both terrain bake
    // passes. Land classes, traction and the placement seed remain intact.
    sampler2D _Verge;
    // Fraction of the surrounding half-metre taps belonging to the lawn.
    // Only used when baking one school's diffuse surface. The sample positions
    // straddle the ends of the mowing strip but never move a pavement edge.
    float yardRing(float2 uv,float radius){
        float2 d=float2(radius/290.,0.);
        float4 taps=float4(tex2D(_Verge,uv+d.xy).g,tex2D(_Verge,uv-d.xy).g,
                           tex2D(_Verge,uv+d.yx).g,tex2D(_Verge,uv-d.yx).g);
        return smoothstep(.012,.85,min(min(taps.x,taps.y),min(taps.z,taps.w)));
    }
    float3 WildwoodIsland(float3 source,float2 p,float g,float2 uv) {
        // SWALK 7330, bicycle slab, classroom lawn and their actual
        // street boundaries. Ignore the grass occupancy bit on its own.
        // Leave the last old island tap south of 281.75 m independent.
        if(g>.005 && p.x>45. && p.x<119. && p.y>282. && p.y<335.) {
            float center=tex2D(_Verge,(floor(uv*288.)+1.5)/290.).g;
            if(center<=.005)return source;
            if(g<.5 && center<.795)return float3(.0999,.093,.1301);
            return float3(.159,.258,.056);
        }
        if(g>.005 && p.x>71. && p.x<170. && p.y>196. && p.y<283. && p.x+p.y>300.) {
            float2 q=p-float2(155.9,253.65);
            float2 local=float2(dot(q,float2(.78070695,-.62489732)),
                                dot(q,float2(.62489732,.78070695)));
            float2 d=local-float2(clamp(local.x,-55.,17.),-32.);
            // The central island has mown turf. The perimeter meets the
            // surrounding meadow. Both use the same surveyed G contour.
            if(dot(d,d)<156.25)
                return g>=.5 ? float3(.159,.258,.056) : float3(.0999,.093,.1301);
            // The far end of the field drops from 254 to unset. Check
            // its own half-metre sample to avoid a false asphalt halo.
            float center=tex2D(_Verge,(floor(uv*288.)+1.5)/290.).g;
            if(center<=.005)return source;
            if(g<.5 && center<.795)return float3(.0999,.093,.1301);
            // Preserve the established planting bed and path across the
            // northern return. Only continue them outside the apron.
            if((local.x> -38. && local.x< -30. && local.y> -58. && local.y< -54.7)
               ||(local.x> -48. && local.x< -41. && source.b>.18))return source;
            return float3(.2874,.3278,.056);
        }
        return source;
    }
    ENDCG
    Pass {
      CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment frag
      #pragma target 4.0
      #include "UnityCG.cginc"
      sampler2D _MainTex, _Asphalt, _Grass, _NorthShade, _Foot, _Duff, _Soil;
      sampler2D _Edge,_Yard,_PondLand;
      float _HasEdge,_HasVerge,_HasCondition;
      sampler2D _Condition,_Frontage;
      // Sixteen samplers are the limit: the half-metre paving pages share one.
      Texture2D _Aprons,_Groundwork,_GroundSeal;
      SamplerState sampler_linear_clamp;
      float _HasAprons;
      sampler2D _Mown;
      float _HasMown;
      float _Campus10;
      float _HasFrontage;
      sampler2D _BankDepth;
      float _HasBank;
      float _HasGroundwork;
      float _Rally21;
      float2 _Tile;
      float4 _WallAxis[32];
      int _WallCount;
      // With layers on (GroundLayers.cs) the page keeps macro and meso colour
      // only: detail near its 14 cm pixel comes from the tiling materials.
      float _Layered;
      float _YardLitter;
      float3 MacroRGB(sampler2D t,float bias,float2 uv){return tex2Dbias(t,float4(uv,0,_Layered*bias)).rgb;}
      float4 Macro(sampler2D t,float bias,float2 uv){return tex2Dbias(t,float4(uv,0,_Layered*bias));}
      float Fine(float v){return lerp(v,.5,_Layered);}
      float hash(float2 p) {
          float3 a=frac(float3(p.xyx)*.1031);
          a+=dot(a,a.yzx+33.33);
          return frac((a.x+a.y)*a.z);
      }
      float noise(float2 p) {
          float2 a=floor(p),b=frac(p);b=b*b*(3.-2.*b);
          return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
      }
      // The bake stores the 2016 C-CAP class in alpha at 1 m resolution.
      // Sample the centers so interpolation never mixes IDs at parcel edges.
      float land(float2 cell) {
          return round(255.*tex2Dlod(_MainTex,float4((cell+.5)/144.,0,0)).a);
      }
      float paved(float2 cell) { return 1.-step(.5,abs(land(cell)-2.)); }
      float treeCell(float2 cell) {
          float c=land(cell);
          return c==9.||c==10.||c==13. ? 1. : 0.;
      }
      // Interpolate membership after classification. Mixing the original
      // numeric land-cover codes would invent unrelated surface classes.
      float forest(float2 p) {
          float2 a=floor(p-.5),f=frac(p-.5);
          return lerp(lerp(treeCell(a),treeCell(a+float2(1,0)),f.x),
                      lerp(treeCell(a+float2(0,1)),treeCell(a+1),f.x),f.y);
      }
      // The street asphalt: binder, aggregate, age, joints and cracks.
      float3 Blacktop(float3 c,float2 p,float2 uv,float wear){
      float3 asphalt=Macro(_Asphalt,7.,p/7.).rgb;
      c=(c*.22+asphalt*1.49+.015)*(.79+.38*noise(p*.75));
      if(_Layered<.5 && hash(floor(p*7.))>.991 && noise(p*1.2)>.30)c*=.39;
      // A cooler binder with worn, less saturated aggregate.
      float grit=dot(c,float3(.29,.59,.12));
      c=lerp(c,grit.xxx,.64)*float3(.933,.993,1.069);
      c*=.91+.13*noise(p*.042);
      // Follow the actual lane curves. Small-scale mottling keeps
      // polished aggregate from reading as solid painted lines.
      c*=1.-wear*(.115+.163*noise(p*.59)+.048*Fine(noise(p*3.2)));
      float2 skew=p+float2(noise(p*.56),noise(p.yx*1.46))*.46;
      float seam=abs(noise(skew*.346)-.503);
      float crack=(1.-smoothstep(.001,.018,seam))*smoothstep(.56,.69,noise(p*.11));
      if(_HasCondition>.5) {
          // Weave the new binder and older exposed stone through the
          // same tile bake as the original terrain. The lane field
          // is identical in the one-metre gutter of adjacent pages.
          float4 sampleRoad=tex2D(_Condition,(uv*144.+1.)/146.);
          float age=sampleRoad.r;
          float joint=1.-smoothstep(.24,.54,sampleRoad.b);
          float use=saturate(.56*sampleRoad.a+.88*wear);
          float streak=noise(p*.128)*.53+noise(p*.66)*.31+Fine(noise(p*3.71))*.16;
          float chalk=smoothstep(.28,.78,streak+.35*(age-.43));
          float grit=Fine(hash(floor(p*6.)));
          float3 washed=lerp(float3(.79,.821,.87),float3(1.28,1.21,1.12),age);
          float3 wearing=c*washed*lerp(.84,1.18,chalk);
          wearing*=1.-.12*use-.13*joint;
          wearing=lerp(wearing,float3(.173,.136,.089)*(.55+.76*grit),
               joint*smoothstep(.3,.86,streak+.23*(grit-.5))*.51);
          wearing*=1.-(.09+.52*age)*crack;
          c=lerp(c*(1.-.39*crack),wearing,sampleRoad.g);
      }else c*=1.-.39*crack;
          return c;
      }
      // Public-record pages own the ground where authority is high. The same
      // ragged threshold is used by both passes.
      bool GroundOwned(float authority,float2 p){
          return authority>.5+(noise(p*2.3)-.5)*.1;
      }
      float4 frag(v2f_img i):SV_Target {
          float2 p=(i.uv+_Tile)*144.;
          float2 uv=i.uv+float2(noise(p*4.2)-.5,noise(p.yx*4.1)-.5)*.00093;
          float3 c=tex2D(_MainTex,uv).rgb;
          float3 oldField=c;
          float4 verge=0;
          if(_HasVerge>.5)verge=tex2D(_Verge,(i.uv*288.+1.)/290.);
          c=WildwoodIsland(c,p,verge.g,i.uv);
          float4 lot=0.;
          if(_HasAprons>.5)lot=_Aprons.Sample(sampler_linear_clamp,(i.uv*288.+1.)/290.)*255.;
          bool baseAsphalt=distance(c.gb,float2(.093,.1301))<.01&&c.r<.11;
          bool meadow=c.g>c.b*1.75 && c.r<c.g*1.28;
          float pathDistance=(max(lot.g,max(lot.b,lot.a))-128.)/101.6;
          
          float wear=saturate((.0999-c.r)*46.)*(1.-smoothstep(.003,.014,
                       distance(c.gb,float2(.093,.1301))));
          if (distance(c,float3(.0999,.093,.1301))<.059)c=float3(.0999,.093,.1301);
          float4 ground=0;
          bool own=false;
          if(_HasGroundwork>.5){
              ground=_Groundwork.Sample(sampler_linear_clamp,(i.uv*288.+1.)/290.);
              own=GroundOwned(ground.a,p);
          }
          if(own){
              // Outside the surveyed paving there is only lawn, meadow or
              // forest floor. Water and field rows keep their raster colour.
              bool vegetation=c.g>c.b*1.75 && c.r<c.g*1.28;
              bool water=c.b>c.r*1.65, farm=distance(c,float3(.47932,.36131,.08022))<.055;
              if(!vegetation && !water && !farm)c=float3(.2874,.3278,.056);
          }
          float f=noise(p*.09);
          float2 publicDist=(255.*verge.ba-128.)/120.;
          float walkEdge=max(publicDist.x,publicDist.y);
          // The base raster marks walking paths with a broad beige stroke.
          // Recover the verge alongside a surveyed path before paving it.
          bool pathTint=distance(c,float3(.61,.462,.266))<.122||
              distance(c,float3(.395,.318,.201))<.089;
          if(walkEdge> -1.06&&pathTint){
              float3 bank=Macro(_Grass,3.,p/7.08).rgb;
              c=lerp(c,(bank+float3(.033,.053,.014))*float3(.75,.86,.67),
                  smoothstep(-1.06,-.48,walkEdge));
          }
          if(c.b>c.r*1.65) {
              float2 wind=float2(.82*p.x+.57*p.y,.82*p.y-.57*p.x);
              float w=noise(p*float2(1.8,4.1))*.48+noise(wind*float2(1.34,3.3))*.52;
              c=lerp(float3(.024,.074,.066),float3(.091,.18,.198),w*.74+f*.26)+.075*smoothstep(.76,.93,w);
          } else if(distance(c,float3(.47932,.36131,.08022))<.055){
              // The farm mask is a fixed sRGB code in the terrain pack.
              // Shade harvested rows in metric space, across tile seams.
              // This pass runs when a terrain tile is composed.
              float2 row=float2(.977*p.x-.213*p.y,.213*p.x+.977*p.y);
              float chaff=noise(p*2.38);
              float loam=noise(row*float2(.23,.064));
              float ridge=sin(7.52*row.x+.84*loam+.37*chaff);
              float broad=sin(1.26*row.x+.43*loam);
              float tracks=smoothstep(.77,.98,cos(row.x*.521+1.15*loam));
              float3 bed=Macro(_Soil,3.,row/6.5).rgb*float3(.94,.89,.78);
              float3 cut=Macro(_Grass,3.,p.yx/5.8).rgb*float3(1.65,1.12,.87);
              float3 straw=float3(.28,.187,.086)*(.48+chaff);
              float harvest=saturate(.28+.31*loam+.12*broad+.16*ridge-.23*tracks);
              c=lerp(bed,lerp(cut,straw,.56),harvest)*(.69+.34*f+.24*chaff);
              // Mixed grasses along the headland behind the Pine walk.
              if(p.x> -555. && p.x< -381. && p.y< -2270.){
                  float fringe=p.y+2328.+(p.x+503.)*.157;
                  float margin=1.-smoothstep(10.,13.,fringe+loam*1.71);
                  float3 green=Macro(_Grass,3.,p/6.64).rgb*float3(1.08,.92,.71);
                  c=lerp(c,green*(.72+.58*chaff),margin);
              }
          } else if(c.g>c.b*1.75 && c.r<c.g*1.28) {
              // Keep authored lawns clear of automated paving infill.
              bool schoolLawn=distance(c,float3(.159,.258,.056))<.009;
              float cutMix=1.;
              // At the edge of SWALK 7330 fade the mown grass into existing
              // meadow over 2.3 m. Leave restored turf over old road paint,
              // the bike pad and the classroom apron fully opaque.
              if(schoolLawn && p.x>45. && p.x<119. && p.y>282. && p.y<335. &&
                 oldField.g>oldField.b*1.75 && oldField.r<oldField.g*1.28 &&
                 distance(oldField,float3(.159,.258,.056))>.009) {
                  float2 fieldUV=(i.uv*288.+1.)/290.;
                  cutMix=yardRing(fieldUV,1.32)*.29+yardRing(fieldUV,2.83)*.4+yardRing(fieldUV,4.55)*.31;
                  c=lerp(oldField,c,cutMix);
              }
              float lawn=1.-smoothstep(1.,1.14,length((p-float2(663.,-1077.))/float2(98.,76.)));
              c=lerp(c,float3(.206,.266,.063),lawn);
              float3 a=Macro(_Grass,3.,p/8.).rgb;
              float3 b=Macro(_Grass,3.,p.yx/15.).rgb;
              float2 grid=uv*144.;
              float kind=land(floor(grid));
              c=(c*.29+lerp(a,b,f)*1.06)*lerp(.77,1.14,f);
              float2 jitter=grid+(float2(noise(p*.48),noise(p.yx*.48))-.5)*2.4;
              float canopy=(forest(jitter)+forest(jitter+float2(2,1))+forest(jitter-float2(2,1))
                  +forest(jitter+float2(1,-2))+forest(jitter+float2(-1,2)))*.2;
              // Shift from turf to litter where the surveyed tree cover
              // closes. Two rotated scales and a coarse field break up tiling.
              float3 turfBase=c*float3(.81,1.05,.91);
              float2 oblique=float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y);
              float field=noise(p*.27)*.53+noise(p*1.66)*.27+noise(p*3.24)*.20;
              float3 leaves=lerp(Macro(_Duff,3.,p/6.25).rgb,Macro(_Duff,3.,oblique/8.65).rgb,smoothstep(.25,.76,field));
              float3 soil=Macro(_Soil,3.,p.yx/7.45).rgb;
              float3 floorColor=lerp(soil*float3(1.08,.96,.81),leaves*float3(.72,.69,.67),smoothstep(.29,.73,field));
              floorColor*=.61+.26*f+.22*field;
              if(_YardLitter>.5){
                  // Fallen leaf mould in broad drifts, with moss between.
                  float mould=noise(p*.83+7.)*.62+noise(p*2.9)*.38;
                  float3 tan=lerp(float3(.105,.068,.028),float3(.19,.125,.035),noise(p*.37+3.));
                  floorColor=lerp(floorColor,tan*(.8+.4*mould),.55*smoothstep(.3,.7,mould));
                  float moss=smoothstep(.5,.7,noise(p*.47+19.)*.72+noise(p*1.9)*.28);
                  floorColor=lerp(floorColor,float3(.052,.082,.022)*(.75+.5*noise(p*3.7)),.85*moss);
                  floorColor=lerp(floorColor,turfBase*.72,.45*smoothstep(.45,.75,noise(p*.29+41.)));
              }
              float cover=smoothstep(.19,.91,canopy+.47*(field-.5));
              // An overhead crown can shade a mown front yard. Keep the
              // continuous grass surface on authored lawns and the loop.
              float canopyYard=.84*(1.-smoothstep(.49,.91,canopy));
              float yard=schoolLawn?lerp(canopyYard,1.,cutMix):max(max(lawn,verge.g),canopyYard);
              float3 shade=lerp(lerp(turfBase*.56,floorColor,.89),
                                  turfBase*float3(.76,.79,.81),yard);
              c=lerp(turfBase,shade,cover);
              if(schoolLawn && (p.x < -860. || p.y < -975. || (p.x>0. && p.x<288. && p.y>144. && p.y<432.))) {
                  float mottling=noise(p*.43)*.57+noise(p*.17)*.43;
                  float mow=.98+.046*sin(p.y*2.47+p.x*.79);
                  float3 finish=lerp(float3(.49,.71,.54),float3(.86,.93,.79),mottling)*mow;
                  c*=lerp(float3(1.,1.,1.),finish,cutMix*(1.-lawn));
              }
              if(kind==6.)c*=float3(1.12,.981,.84)*(.95+.06*sin(p.y*3.84+p.x*.58));
              float2 cell=floor(grid-.5),t=frac(grid-.5);
              float coverage=lerp(lerp(paved(cell),paved(cell+float2(1,0)),t.x),
                         lerp(paved(cell+float2(0,1)),paved(cell+1),t.x),t.y);
              float3 paving=Macro(_Asphalt,7.,p/5.8).rgb*1.28+.036;
              // All nine driveways here have their own pavement and grade.
              // Exclude the coarser land-cover inference from the lawns.
              // Coarse impervious land cover also includes tennis courts
              // and rubber track. Keep their actual edges in the draped mesh.
              float2 stad=p-float2(-50.95,1047.02);
              float2 turn=abs(float2(dot(stad,float2(.97732,-.21178)),dot(stad,float2(.21178,.97732))));
              float2 nearCourt=p-float2(199.43,467.5);
              float2 court=abs(float2(dot(nearCourt,float2(.99001,.14103)),dot(nearCourt,float2(-.14103,.99001))));
              bool sports=(turn.x<104. && turn.y<62.) || (court.x<25.5 && court.y<74.)
                  || (p.x>52. && p.x<112. && p.y>1140. && p.y<1324.)
                  || (p.x>230. && p.x<304. && p.y>440. && p.y<520.);
              float2 lawnData=0.;
              if(_HasMown>.5)lawnData=tex2D(_Mown,(i.uv*144.+1.)/146.).rg;
              // Campus lawns are one kept turf: no lot-by-lot patches.
              float campusW=_Campus10*(1.-smoothstep(700.,760.,length(p-float2(-1155.,83.))));
              float tended=smoothstep(.02,.54,lawnData.x)*(1.-campusW);
              float mapped=max(smoothstep(-1.25,-.62,pathDistance),smoothstep(0.,42.,lot.r));
              // Restore the original surface at the feathered limits. A hard
              // branch here used to leave a rectangle in unmown grass.
              float originalWeight=schoolLawn?1.-cutMix:1.;
              float vergeWeight=schoolLawn?verge.g*cutMix:verge.g;
              if(originalWeight>0.&&!sports&&!own)c=lerp(c,paving,smoothstep(.27,.83,coverage+.22*(field-.5))*(1.-max(lawn,vergeWeight))*(1.-max(mapped,tended))*originalWeight);
              if(originalWeight>0. && !sports && tended>0.){
                  float lush=saturate((lawnData.x-.42)*1.24+.94*(field-.5)+.55*(f-.5));
                  float3 dryGrass=float3(.155,.15,.059);
                  float3 sod=lerp(dryGrass,float3(.039,.101,.028),lush);
                  sod*=.57+1.57*a.g;
                  sod*=1.-.29*cover;
                  float3 bed=lerp(soil*.68,leaves*.53,.33+.35*field);
                  sod=lerp(sod,bed,.82*smoothstep(.31,.66,lawnData.y+.29*(field-.5)));
                  c=lerp(c,sod,tended*.91*originalWeight);
                  c*=1.-.61*lawnData.y*originalWeight;
              }
              if(p.x> -160. && p.x<350. && p.y>350. && p.y<1340.){
                  float2 fieldA=abs(p-float2(55.,984.))-float2(179.,99.);
                  float2 fieldB=abs(p-float2(86.,1228.))-float2(56.,82.);
                  float2 fieldC=abs(p-float2(201.,469.))-float2(99.,48.);
                  float edge=min(min(max(fieldA.x,fieldA.y),max(fieldB.x,fieldB.y)),max(fieldC.x,fieldC.y));
                  float stadiumCut=max(turn.x-90.,turn.y-41.);
                  float courtCut=max(court.x-18.,court.y-56.);
                  float mown=1.-smoothstep(-3.,16.,min(edge,min(stadiumCut,courtCut)));
                  float strip=sin(p.x*.74-p.y*.163);
                  float3 grass=lerp(float3(.068,.129,.029),float3(.172,.213,.044),.52*field+.48*f);
                  grass*=.69+1.87*a.g+.044*strip;
                  if(sports || own || coverage<.38)c=lerp(c,grass,mown);
              }
              if(lawn>0.){
                  float grass=.48*noise(p*.37)+.32*noise(p*1.8)+.2*noise(p*3.3);
                  float r=length(p-float2(681.45,-1073.5));
                  float thicket=1.-smoothstep(21.,28.,r+4.6*(f-.5)+1.4*grass);
                  float3 earth=lerp(float3(.052,.033,.017),float3(.167,.125,.059),grass);
                  float4 beds=tex2D(_Yard,(p-float2(552.,-1176.))/float2(216.,192.));
                  float stripe=.959+.449*(beds.a-.5)+.042*(noise(p*2.21)-.5);
                  float3 turf=c*lerp(float3(.48,.61,.53),float3(.88,.92,.79),grass)*stripe;
                  turf*=1.-.27*smoothstep(.65,.84,noise(p*.212)+grass*.16);
                  // Bake contact under clapboards and fade the pavement
                  // shoulder into the worn turf. All values in world metres.
                  turf*=lerp(float3(1.07,.915,.78),float3(.89,1.,.93),smoothstep(.19,.86,beds.a));
                  float3 mulch=lerp(leaves*.61,earth,.43);
                  turf=lerp(turf,mulch,saturate(beds.g*(.53+.73*field)));
                  turf*=1.-.65*beds.r;
                  turf*=lerp(1.,.91+.23*grass,beds.b);
                  c=lerp(c,lerp(turf,earth,.75*thicket),lawn);
              }
              if(_HasFrontage>.5){
                  float4 plot=tex2D(_Frontage,(i.uv*288.+1.)/290.);
                  // Fit the cut grass to each facade and follow the driveway
                  // all the way to its flared end. Keep the loop garden beds.
                  float dry=saturate(.58*plot.g+.42*f+.63*(field-.5));
                  float3 blade=lerp(float3(.052,.111,.036),float3(.185,.185,.062),dry);
                  float3 nap=lerp(a,b,field);
                  float stripes=1.+.095*(plot.b-.5);
                  blade*=stripes*(.61+1.63*nap.g)*(.91+.17*field);
                  blade*=1.-.21*cover;
                  float edge=smoothstep(.21,.84,plot.a+.28*(field-.5));
                  float3 trim=lerp(blade,soil*float3(.67,.61,.49),edge*.51);
                  trim*=1.-.35*plot.a;
                  float amount=plot.r*(1.-lawn*.71)*(1.-verge.g)*(1.-campusW);
                  c=lerp(c,trim,amount);
              }
              if(p.x>32. && p.x<288. && p.y> -2176. && p.y< -1920.){
                  float2 r=p-float2(66.,-2067.2);
                  float2 uvN=float2(dot(r,float2(.989506,.144492)),dot(r,float2(-.144492,.989506)));
                  float field=1.-smoothstep(0.,5.,max(abs(uvN.x-90.)-82.,abs(uvN.y)-69.));
                  float cut=.94+.06*sin(uvN.y*1.441)+.17*(noise(.118*p)-.5);
                  float markerShade=tex2D(_NorthShade,float2(p.x-32.,-p.y-1920.)/256.).r;
                  float3 grass=lerp(float3(.094,.13,.029),float3(.216,.239,.073),.6*noise(.23*p)+.4*noise(p*.71));
                  grass*=cut*(.57+.43*markerShade)*(.72+1.19*a.g);
                  c=lerp(c,grass,field);
              }
              if(campusW>0.){
                  // Kept campus lawn: greener, mown in stripes, worn in places.
                  float strip=smoothstep(-.4,.4,sin(dot(p,float2(.93,.37))*2.55))*2.-1.;
                  float worn=noise(p*.061+5.)*.65+noise(p*.23)*.35;
                  float3 turf=c*float3(.70,.88,.82)*(1.+.05*strip)*lerp(.86,1.1,smoothstep(.2,.8,worn));
                  c=lerp(c,turf,campusW*(1.-.5*cover));
              }
          } else if (c.b>c.r*.82 && c.b>c.g*.82) {
              c=Blacktop(c,p,i.uv,wear);
          }
          if(_HasEdge>.5 && !own) {
              // Keep the mapped pavement width through bends. The metre
              // survey cannot resolve the boundary between gravel and grass.
              float2 edgeData=tex2D(_Edge,(i.uv*288.+1.)/290.).rg;
              float gap=edgeData.r*4.75-1.75;
              float mixIn=edgeData.g*smoothstep(-1.59,-.59,gap)*(1.-smoothstep(.76,2.91,gap));
              float broad=noise(p*.49),crumble=noise(p*3.2);
              gap+=.146*(crumble-.5)+.12*(broad-.5);
              float3 road=Macro(_Asphalt,7.,p/7.).rgb*1.49+.037;
              float binder=dot(road,float3(.29,.59,.12));
              road=lerp(road,binder.xxx,.64)*float3(.93,.99,1.06)*(.7+.35*noise(p*.75));
              float3 bed=Macro(_Soil,3.,p/6.15).rgb*float3(.89,.93,.92);
              float3 gravel=lerp(road,bed,.36+.41*broad+.16*crumble);
              float3 duff=Macro(_Duff,3.,p.yx/6.).rgb*float3(.69,.66,.64);
              float3 margin=lerp(gravel,lerp(duff,bed,.34),smoothstep(.15,.42+broad,gap));
              float3 result=lerp(road,margin,smoothstep(-.09,.08,gap));
              result*=.97+.23*(crumble-.5)-.095*(1.-smoothstep(0.,.23,abs(gap)));
              c=lerp(c,result,mixIn);
          }
          if(_HasAprons>.5 && !own && (lot.r>38. || pathDistance>-.55)) {
              float grit=noise(p*3.26),salts=noise(p*.54);
              float3 asphalt=Macro(_Asphalt,7.,p/7.).rgb;
              float3 stone=lerp(asphalt,dot(asphalt,float3(.29,.59,.12)).xxx,.68);
              float3 paving=(stone*1.49+.037)*float3(.93,.99,1.06)*(.71+.35*noise(p*.75));
              if(!baseAsphalt) {
                  float3 clay=Macro(_Soil,3.,p.yx/5.61).rgb;
                  float worn=(grit-.5)*.095+(salts-.5)*.058;
                  float3 binder=lerp(paving,clay,.11+.11*f)*(.84+.22*salts);
                  float3 gravel=lerp(stone*1.86,clay*1.32,.55)*float3(1.09,1.01,.91);
                  gravel*=(.82+.44*grit);
                  float3 concrete=(.096+stone*1.77)*float3(1.07,1.04,.95)*(.84+grit*.22+f*.14);
                  float d=pathDistance+worn;
                  float3 track=lerp(binder,gravel,smoothstep(115.,143.,lot.b));
                  track=lerp(track,concrete,smoothstep(120.,136.,lot.a));
                  float vergeFade=smoothstep(-.46,-.08,d)*.37;
                  if(meadow)c=lerp(c,clay*float3(.91,.83,.72),vergeFade);
                  track*=.8+.2*smoothstep(.01,.25,d);
                  c=lerp(c,track,smoothstep(-.12,.11,d));
                  c=lerp(c,paving,smoothstep(71.,89.,lot.r+worn*64.));
              }
              if(lot.r>168.){
                  float d=(lot.r-208.)/38.4;
                  float3 turf=Macro(_Grass,3.,p/8.).rgb*float3(.81,1.,.64);
                  float3 soil=Macro(_Soil,3.,p/5.6).rgb;
                  float3 edge=lerp(soil*.87,turf*(.87+.32*salts),smoothstep(.08,.49,d+.25*(grit-.5)));
                  c=lerp(c,edge,smoothstep(-.13,.08,d+.08*(grit-.5)));
              }
          }
          if(_HasBank>.5) {
              float bank=-tex2D(_BankDepth,(i.uv*48.+.5)/49.).r;
              float grain=hash(floor(p*33.));
              float m=noise(p*1.15)*.63+noise(p*.178)*.37;
              float tideMark=bank+.31*(m-.5)+.092*(grain-.5);
              float south=smoothstep(-199.,-190.,p.x)*(1.-smoothstep(-164.,-153.,p.x))*smoothstep(-2947.,-2938.,p.y);
              float north=(1.-smoothstep(-363.,-356.,p.x))*smoothstep(-3036.,-3025.,p.y)*(1.-smoothstep(-3007.,-2998.,p.y));
              float beach=_HasBank>1.5?0:max(south,north);
              float3 soil=lerp(float3(.031,.029,.015),float3(.079,.087,.029),m);
              float3 sand=lerp(float3(.271,.192,.115),float3(.47,.393,.261),m);
              float3 ground=lerp(soil,sand,beach)*(.67+.61*grain);
              float dry=smoothstep(.01,.95,tideMark);
              ground*=lerp(float3(.28,.32,.32),float3(1.,1.,1.),dry);
              float width=p.x< -860.?6.3:lerp(17.,10.,beach);
              if(_HasBank>1.5){
                  // Mixed pebbles and a darker stain just above the water.
                  float3 litter=Macro(_Duff,3.,p.yx/4.6).rgb;
                  float3 stone=Macro(_Soil,3.,p/2.31).rgb;
                  float openSlope=step(13700.,p.x)*step(p.x,14405.)*step(11506.,p.y);
                  float mottled=noise(p*3.7)*.68+grain*.32;
                  float3 shingle=lerp(stone,lerp(stone.rrr,litter,.42),mottled)*(.68+.61*grain);
                  ground=shingle*lerp(float3(.26,.27,.29),float3(.87,1.,.95),dry);
                  width=lerp(4.6,11.5,openSlope);
                  if(c.b>c.r*1.65&&bank>0.)c=litter;
              }
              c=lerp(ground,c,smoothstep(width*.55,width,tideMark+2.*(m-.5)));
          }
          if(own) {
              float3 metres=(ground.rgb*255.-128.)/60.;
              float aa=clamp(fwidth(p.x)*.32,.02,.06);
              float grit=Fine(noise(p*3.26)), salts=noise(p*.54), patchy=noise(p*1.35);
              float fleck=Fine(hash(floor(p*17.)));
              // A slightly ragged edge, shared by every paved material.
              float rag=(noise(p*7.3)-.5)*.07+(noise(p*2.1)-.5)*.05;
              float3 clay=Macro(_Soil,3.,p.yx/5.61).rgb;
              float3 aggregate=Macro(_Asphalt,7.,p/7.).rgb;
              float3 stone=lerp(aggregate,dot(aggregate,float3(.29,.59,.12)).xxx,.68);
              float3 blade=Macro(_Grass,3.,p/3.3).rgb*float3(.93,1.04,.62);
              float3 lawn=c;
              // Gravel and dirt tracks.
              float gravelD=metres.b+rag*1.8;
              float gravelIn=smoothstep(-aa-.04,aa+.04,gravelD);
              // A rally track has no kept edge: earth and grass creep in, stones lie outside.
              bool rally=_Rally21>.5 && ground.a>.66 && ground.a<.945;
              if(rally)gravelIn=smoothstep(-.34,.3,metres.b+(grit-.5)*.55+(noise(p*1.3)-.5)*.5+(fleck-.5)*.3);
              float3 gravel=lerp(stone*1.86,clay*1.32,.55)*float3(1.09,1.01,.91)*(.7+.34*grit+.3*fleck);
              gravel=lerp(gravel,clay*.8,.35*smoothstep(.55,.8,patchy));
              // Rally track (Rally21Track.cs): A marks it, lower for mud; R wheel lines, G loose stones.
              if(rally) {
                  float ruts=saturate(ground.r*4.25), stones=saturate(ground.g*4.25), mud=1.-smoothstep(.79,.89,ground.a);
                  gravel=lerp(gravel,stone*2.1*(.45+1.1*fleck),stones*.6);
                  gravel*=1.-.27*ruts;
                  gravel=lerp(gravel,clay*float3(.5,.4,.3)*(.75+.5*patchy)*(1.-.3*ruts),mud);
              }
              c=lerp(c,gravel,gravelIn);
              // Asphalt with the street's own cracks and condition.
              float d=metres.r+rag;
              float paved=smoothstep(-aa,aa,d);
              // Scuffed soil at the foot of the edge, under the grass.
              c=lerp(c,clay*float3(.82,.7,.56),.55*(1.-paved)*(1.-gravelIn)*smoothstep(-.3,-.04,d)*smoothstep(.3,.65,patchy));
              if(paved>0.) {
                  float3 black=Blacktop(float3(.0999,.093,.1301),p,i.uv,wear);
                  // A thin worn band of sand and leaf litter along the edge.
                  float band=1.-smoothstep(.12,.34+.24*patchy,d);
                  float3 sand=float3(.19,.145,.09)*(.6+.75*fleck)*(.8+.4*grit);
                  black=lerp(black,sand,band*smoothstep(.26,.66,noise(p*4.4)+.25*(patchy-.5))*.85);
                  float leaf=(1.-_Layered)*step(.8,noise(p*8.7))*step(.45,noise(p*.83));
                  black=lerp(black,float3(.16,.075,.022)*(.6+.8*fleck),band*leaf*.85);
                  c=lerp(c,black,paved);
                  float2 seal=_GroundSeal.Sample(sampler_linear_clamp,(i.uv*288.+1.)/290.).rg;
                  float joint=(1.-smoothstep(.04,.04+2.*aa,abs(seal.r*255.-128.)/128.))*smoothstep(.45,.75,seal.g);
                  c*=1.-.3*joint*paved*(.7+.5*salts);
              }
              // Concrete walks: pale, with a joint every metre and a half
              // across the run of the walk.
              float walkD=metres.g+rag*.55;
              float walkIn=smoothstep(-aa,aa,walkD);
              if(walkIn>0.) {
                  float2 wuv=(i.uv*288.+1.)/290.;
                  float2 slope=float2(
                      abs(_Groundwork.Sample(sampler_linear_clamp,wuv+float2(2./290.,0)).g-_Groundwork.Sample(sampler_linear_clamp,wuv).g)
                        +abs(_Groundwork.Sample(sampler_linear_clamp,wuv-float2(2./290.,0)).g-_Groundwork.Sample(sampler_linear_clamp,wuv).g),
                      abs(_Groundwork.Sample(sampler_linear_clamp,wuv+float2(0,2./290.)).g-_Groundwork.Sample(sampler_linear_clamp,wuv).g)
                        +abs(_Groundwork.Sample(sampler_linear_clamp,wuv-float2(0,2./290.)).g-_Groundwork.Sample(sampler_linear_clamp,wuv).g));
                  float along=slope.x>slope.y?p.y:p.x;
                  float binder=dot(aggregate,float3(.28,.62,.1));
                  float3 concrete=(binder*.72+.245)*float3(1.045,1.,.925);
                  float slab=hash(floor(float2(along/1.52,slope.x>slope.y?p.x/6.:p.y/6.)));
                  concrete*=.83+.1*salts+.11*grit+.06*fleck+.08*slab;
                  float seam=abs(frac(along/1.52)-.5)*1.52;
                  concrete*=1.-.36*(1.-smoothstep(.012,.012+1.6*aa,seam));
                  concrete*=.8+.2*smoothstep(0.,.1,walkD);
                  c=lerp(c,concrete,walkIn);
              }
              // Grass creeping 6 to 10 cm over whichever edge is outermost.
              float inside=max(max(metres.r+rag,metres.g+rag*.55),metres.b+rag*1.8);
              float reach=.055+.06*noise(p*3.9);
              float creep=(1.-smoothstep(reach-aa,reach+aa,inside))*smoothstep(-aa,aa,inside)
                  *smoothstep(.38,.62,noise(p*9.3));
              float green=step(lawn.b*1.75,lawn.g);
              c=lerp(c,lerp(lawn,blade,.45),creep*green*.9);
          }
          if(_HasVerge>.5) {
              float dust=noise(p*1.18)*.45+.55*noise(p*5.46);
              float grain=Fine(hash(floor(p*13.)));
              // Reset the irregular Eastman lawn edges from signed distance.
              // Both slivers meet beneath the walkway. The sampled 1 m
              // cover class jumps between turf and paved under the path.
              if(p.y> -970. && p.y< -879. && p.x> -98. && p.x<9. && verge.g>.005) {
                  float3 turf=lerp(Macro(_Grass,3.,p/8.).rgb,Macro(_Grass,3.,p.yx/15.).rgb,f);
                  float cut=.94+.038*sin(dot(p,float2(-1.4,1.96)))+.17*(noise(p*.43)-.5);
                  turf=(turf*1.04+float3(.041,.071,.015))*float3(.66,.89,.73)*lerp(.77,1.14,f)*cut;
                  float inside=smoothstep(.345,.64,verge.g+.125*(dust-.5));
                  c=lerp(c,turf,inside);
              }
              float joint=smoothstep(.38,.99,verge.r+.16*(dust-.5));
              float debris=smoothstep(.6,.82,dust+.22*(grain-.5));
              c*=1.-verge.r*(.24+.23*dust)-.16*joint;
              c=lerp(c,float3(.184,.090,.027)*(.44+.91*grain),debris*joint*.74);
          }
          // Apply paths after coarse tree and pavement inference. At the
          // lake the same metric map defines wet sand, marsh and clearing.
          if(p.x>-480. && p.x<32. && p.y> -3264. && p.y< -2752.){
              float4 zone=tex2D(_PondLand,(p-float2(-480.,-3264.))/512.);
              float grit=noise(p*9.4),dust=hash(floor(p*28.7));
              float rough=.38*grit+.36*noise(p*3.3)+.26*noise(p*.75);
              float shift=(rough-.52)*.85+.14*(dust-.5);
              float3 soil=Macro(_Soil,3.,p.yx/5.73).rgb;
              float3 sand=lerp(float3(.32,.222,.102),float3(.52,.431,.278),f*.56+grit*.44);
              float bank=_HasBank>.5?-tex2D(_BankDepth,(i.uv*48.+.5)/49.).r:15.;
              float wet=smoothstep(.17,1.67,bank+shift+.3*grit);
              sand=lerp(sand,soil*float3(1.65,1.45,1.25),.28)*(.73+.5*dust)*lerp(.42,1.,wet);
              float3 gravel=lerp(soil*float3(1.24,1.07,.93),Macro(_Asphalt,7.,p/4.7).rgb*1.66,.33);
              float3 foot=lerp(gravel,float3(.31,.239,.159),.38+rough*.27)*(.71+.5*dust);
              float3 pave=Macro(_Asphalt,7.,p/7.).rgb*1.26+float3(.039,.041,.044);
              float trail=smoothstep(.09,.85,zone.r+shift*min(1.,zone.r*3.));
              if(p.y< -3035.||p.x> -143.)foot*=float3(.74,.685,.614);
              c=lerp(c,foot,trail);
              c=lerp(c,sand,smoothstep(.09,.83,zone.g+shift*min(1.,zone.g*3.)));
              c=lerp(c,pave*(.8+.42*noise(p*.48)),smoothstep(.1,.91,zone.b));
              c=lerp(c,lerp(float3(.096,.093,.023),float3(.29,.23,.08),rough)*(.62+.59*dust),zone.a);
          }
          if(_WallCount>0){
              float apart=90.,side=0.;
              [loop]for(int k=0;k<_WallCount;k++){
                  float4 axis=_WallAxis[k];
                  float2 off=i.uv*144.-axis.xy;
                  float2 v=axis.zw;
                  float2 leg=off-v*saturate(dot(off,v)/dot(v,v));
                  float dist=length(leg);
                  if(dist<apart){apart=dist;side=sign(dot(leg,float2(-v.y,v.x)));}
              }
              float radius=distance(p,float2(14413.5,11535.45));
              float contour=min(apart-4.58,radius-14.14);
              float noiseA=noise(p*.65)*.56+.44*noise(p*4.);
              float grit=hash(floor(p*26.));
              float3 soil=Macro(_Soil,3.,p.yx/4.85).rgb;
              float3 turf=Macro(_Grass,3.,p.yx/8.5).rgb*float3(.96,1.06,.81);
              float3 stone=lerp(soil.rrr,soil,.43)*(.72+.43*noiseA);
              float3 margin=side<0.?stone:turf*(.91+.16*noise(p*.093));
              margin*=1.-.36*(1.-smoothstep(.12,.8,abs(contour)));
              float3 road=Macro(_Asphalt,7.,p/6.41).rgb;
              road=lerp(road,dot(road,float3(.25,.6,.15)).xxx,.63)*1.51+.036;
              float joint=1.-smoothstep(.09,.68,abs(contour));
              road*=.82+.22*noiseA+.09*grit-.34*joint;
              float3 pavement=lerp(road,margin,smoothstep(-.08,.12,contour+.08*(grit-.5)));
              pavement=lerp(turf,pavement,smoothstep(1.36,1.58,radius));
              float influence=(1.-smoothstep(9.,14.,contour))*smoothstep(13923.,13938.,p.x);
              // Mown downstream slope ends before the parallel service lane.
              if(side>0.)influence=max(influence,(1.-smoothstep(38.,47.,apart))*smoothstep(13940.,13978.,p.x));
              influence*=1.-smoothstep(14411.,14422.,p.x);
              influence=max(influence,1.-smoothstep(13.2,14.8,radius));
              c=lerp(c,pavement,influence);
          }
          if(_HasMown>.5 && lot.g>112.) {
              float contact=tex2D(_Mown,(i.uv*144.+1.)/146.).g;
              c*=1.-.57*contact*smoothstep(112.,160.,lot.g);
          }
          // Walks meet the same sloped ground as driveways. Compose this
          // once on arrival or promotion, before root/contact shadows.
          // Clip against the fitted street widths at bake time. A coarser
          // service-road or driveway pixel must not break a continuous path.
          if(walkEdge>-.57 && !own) {
              float grit=Fine(noise(p*3.64)),grasses=noise(p*.63);
              float3 blendStone=Macro(_Asphalt,7.,p.yx/4.85).rgb;
              float binder=dot(blendStone,float3(.28,.62,.1));
              float3 blacktop=(binder*1.36+.032)*float3(.966,1.0,1.026);
              float3 limestone=(binder*.98+.214)*float3(1.034,1.,.933);
              float edgeM=walkEdge+.064*(grit-.5)+.032*(grasses-.5);
              float3 mixWalk=lerp(blacktop,limestone,smoothstep(-.07,.07,publicDist.y));
              float flecks=Fine(hash(floor(p*17.)));
              mixWalk*=.84+.115*grasses+.143*grit+.071*flecks;
              mixWalk*=.73+.27*smoothstep(-.03,.16,edgeM);
              float3 edgeSoil=Macro(_Soil,3.,p/4.15).rgb;
              if(pathDistance<-.06)c=lerp(c,edgeSoil*.78,.48*smoothstep(-.41,-.07,edgeM));
              c=lerp(c,mixWalk,smoothstep(-.087,.071,edgeM));
          }
          float root=tex2D(_Foot,i.uv).r;
          float2 border=min(i.uv,1.-i.uv);
          float edge=smoothstep(0.,.008,min(border.x,border.y));
          c*=1.-edge*root*(.55+.19*noise(p*1.8));
          return float4(c,1);
      }
      ENDCG
    }
    Pass {
      CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment mask
      #include "UnityCG.cginc"
      sampler2D _MainTex,_BankDepth,_Condition,_Groundwork;
      float _HasGroundwork;
      float _Rally21;
      float _HasVerge;
      sampler2D _Aprons;
      float _HasAprons;
      float _HasCondition;
      float _HasBank;
      float2 _Tile;
      float hash(float2 p){
          float3 a=frac(float3(p.xyx)*.1031);
          a+=dot(a,a.yzx+33.33);
          return frac((a.x+a.y)*a.z);
      }
      float noise(float2 p){
          float2 a=floor(p),b=frac(p);b=b*b*(3.-2.*b);
          return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
      }
      float4 mask(v2f_img i):SV_Target {
          float2 p=(i.uv+_Tile)*144.;
          float3 c=tex2D(_MainTex,i.uv).rgb;
          float4 verge=0;
          if(_HasVerge>.5)verge=tex2D(_Verge,(i.uv*288.+1.)/290.);
          c=WildwoodIsland(c,p,verge.g,i.uv);
          bool paved=c.b>max(c.r,c.g)*.78&&c.b<c.r*1.65;
          float pool=smoothstep(.46,.68,.57*noise(p*.43)+.3*noise(p*1.16)+.13*noise(p*2.8));
          float track=saturate((.0999-c.r)*46.)*(1.-smoothstep(.003,.014,distance(c.gb,float2(.093,.1301))));
          float gloss=paved?.48+.37*pool+.14*track:c.b>c.r*1.65?.89:.09;
          if(_HasCondition>.5&&paved){
              float4 profile=tex2D(_Condition,(i.uv*144.+1.)/146.);
              gloss=saturate(gloss+profile.g*(.13*profile.a+.05-.18*profile.r));
          }
          float4 ground=0;
          bool own=false;
          if(_HasGroundwork>.5){
              ground=tex2D(_Groundwork,(i.uv*288.+1.)/290.);
              own=ground.a>.5+(noise(p*2.3)-.5)*.1;
          }
          if(own){
              float3 metres=(ground.rgb*255.-128.)/60.;
              if(c.b<=c.r*1.65)gloss=.09;
              gloss=lerp(gloss,.17+.19*pool,smoothstep(-.1,.1,metres.b));
              // Rally mud shines when it is wet.
              if(_Rally21>.5 && ground.a>.66)gloss=lerp(gloss,.52+.4*pool,(1.-smoothstep(.79,.89,ground.a))*smoothstep(-.1,.1,metres.b));
              float black=.48+.37*pool+.14*track;
              if(_HasCondition>.5){
                  float4 profile=tex2D(_Condition,(i.uv*144.+1.)/146.);
                  black=saturate(black+profile.g*(.13*profile.a+.05-.18*profile.r));
              }
              gloss=lerp(gloss,black,smoothstep(-.07,.07,metres.r));
              gloss=lerp(gloss,.33+.22*pool,smoothstep(-.07,.07,metres.g));
          }
          if(_HasAprons>.5 && !own){
              float4 lot=tex2D(_Aprons,(i.uv*288.+1.)/290.)*255.;
              if(!paved){
                  gloss=lerp(gloss,.17+.19*pool,smoothstep(113.,143.,lot.b));
                  gloss=lerp(gloss,.38+.27*pool,smoothstep(113.,143.,lot.a));
                  gloss=lerp(gloss,.48+.37*pool,smoothstep(113.,143.,max(lot.r*1.6,lot.g)));
              }
              gloss=lerp(gloss,.092,smoothstep(202.,214.,lot.r));
          }
          if(_HasVerge>.5 && !own){
              float2 walk=verge.ba*255.;
              gloss=lerp(gloss,.433+.235*pool,smoothstep(114.,142.,walk.x));
              gloss=lerp(gloss,.321+.188*pool,smoothstep(114.,142.,walk.y));
          }
          if(_HasBank>.5){
              float bank=-tex2D(_BankDepth,(i.uv*48.+.5)/49.).r;
              gloss=lerp(.74,gloss,smoothstep(0.,1.26,bank));
          }
          return float4(0,1,1,gloss);
      }
      ENDCG
    }
 }
}
