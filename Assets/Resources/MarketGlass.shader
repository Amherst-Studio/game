Shader "Amherst/ShopWindows" {
 Properties {
   _SkyLayer("Sky",Cube)="grey"{}
   _Grey("Clouds",float)=0
   _Mist("Visibility",float)=0
   _Evening("Evening",float)=0
   _Classroom("Classroom",float)=0
   _House("Residential",float)=0
   _Cherry("Cherry Lane",float)=0
 }
 SubShader {
   Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-25" "RenderType"="Transparent" }
   Pass {
    Name "ForwardOnly"
    Tags { "LightMode"="ForwardOnly" }
    ZWrite On ZTest LEqual Cull Back
    HLSLPROGRAM
    #pragma target 4.5
    #pragma vertex Vert
    #pragma fragment Frag
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    TEXTURECUBE(_SkyLayer);
    SAMPLER(sampler_SkyLayer);
    float _Grey,_Mist,_Evening,_Classroom,_House;
    float _Cherry;
    float4 _ValleyClimate;float _AmherstCycle;
    // Set by NightTown.cs. Zero (feature off) keeps the old fixed choice.
    float4 _ValleyHomes;   // share of homes awake, share of their windows lit, -, on
    float4 _ValleyShops;   // hour on a 12..36 clock, on
    struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float2 pane:TEXCOORD2;};
    // The static site vertices are already absolute, with their own normals.
    V Vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0) {
      V o;o.pos=TransformObjectToHClip(p);o.world=p;o.n=n;o.pane=uv;return o;
    }
    float noise1(float a){return frac(29.75*frac(a*.131)*frac(a*.257));}
    float band(float a,float w){
       float edge=max(fwidth(a)*.58,.004);
       return 1.-smoothstep(w-edge,w+edge,abs(frac(a)-.5));
    }
    // Cherry Lane's nine lots use one shared material. Pane IDs and
    // continuous UVs come from the two triangles of each original sash.
    // The world Z flip puts increasing U opposite the general shop axis.
    float4 CherryGlass(V i,float3 R,float3 tangent,float facing,float2 ray,float dist){
       float key=floor(i.pane.x);
       float2 uv=float2(frac(i.pane.x),i.pane.y);
       float seed=noise1(key+27.);
       float draw=noise1(key+82.);
       float dye=noise1(key+9.);
       float lit=_Evening*step(.49,noise1(key+13.));
       float bright=.8;
       if(_ValleyHomes.w>.5){
          // Hourly, like the record-built houses. 175 Cherry keeps late hours.
          float own=step(length(i.world.xz-float2(661.5,1018.)),11.);
          float house=lerp(noise1(dot(floor(i.world.xz/21.),float2(7.,53.))+5.),.3,own);
          // An asleep cell keeps a few lamps, so no house reads as abandoned.
          float awake=step(house,_ValleyHomes.x);
          lit=_Evening*step(noise1(key+13.),_ValleyHomes.y*lerp(.35,1.,awake)*lerp(1.,1.3,own));
          bright=1.9;
       }
       float3 amber=float3(.38,.196,.068)*lit;
       float2 sight=ray*float2(-.93,.68);
       // Three depths. An unobstructed strip of warm back wall remains
       // visible below the linen blind. Off-axis rays meet the jamb.
       float2 back=uv+sight*1.94;
       float bounce=saturate(1.-.52*abs(back.x-.25-.48*draw)-.64*abs(back.y-.53));
       float shelf=1.-smoothstep(.12,.22,back.y+.36*seed);
       float3 room=lerp(float3(.016,.022,.025),float3(.066,.057,.045),bounce);
       room=(room+amber*(.16+.72*bounce))*(1.-.49*shelf);
       float2 cloth=uv+sight*.245;
       float2 aa=max(.003,.65*fwidth(cloth));
       float track=abs(cloth.x-.43-.15*dye);
       float opening=.075+.49*draw;
       float curtain=smoothstep(opening-aa.x,opening+aa.x,track);
       float fold=cos(cloth.x*71.+dye*4.)*(1.-smoothstep(.012,.032,aa.x));
       float3 fabric=lerp(float3(.115,.078,.057),float3(.145,.161,.164),dye);
       fabric=(fabric+.65*amber)*(.79+.185*fold)*(.66+.34*saturate(cloth.y));
       room=lerp(room,fabric,.89*curtain);
       float2 shade=uv+sight*.161;
       float drop=.28+.96*seed;
       float hem=smoothstep(drop-aa.y,drop+aa.y,shade.y);
       float ribs=cos(shade.y*159.)*(1.-smoothstep(.005,.014,aa.y));
       float3 linen=lerp(float3(.201,.178,.134),float3(.13,.139,.135),dye);
       room=lerp(room,(linen+.51*amber)*(.88+.105*ribs),hem*.91);
       float2 behind=.5-abs(uv+sight*.115-.5);
       float edge=min(behind.x,behind.y);
       float stop=max(aa.x,aa.y);
       float sill=1.-smoothstep(-stop,stop,uv.y+sight.y*.115);
       float3 liner=float3(.038,.034,.029)+sill*float3(.091,.081,.067)+.13*amber;
       float3 interior=lerp(liner,room,smoothstep(-stop,stop,edge));
       float2 rim=.5-abs(uv-.5);
       interior*=.64+.36*smoothstep(0.,.072,min(rim.x,rim.y));

       // Reflect a soft tree line anchored to the existing central grove.
       // Use one mip-filtered sample of the weather sky, with a bounded
       // highlight. No time, probes, screen history or sun disc here.
       float3 dir=float3(.423*R.x+.906*R.z,max(.035,R.y),.423*R.z-.906*R.x);
       float3 env=SAMPLE_TEXTURECUBE_LOD(_SkyLayer,sampler_SkyLayer,normalize(dir),3.25).rgb;
       env=lerp(float3(.205,.285,.379),env/(.74+env),.58);
       env=lerp(env,float3(.28,.306,.324),_Grey*.57);
       float2 toward=float2(681.45,1073.5)-i.world.xz;
       float along=dot(toward,R.xz);
       float across=dot(toward,float2(-R.z,R.x));
       float grove=smoothstep(3.,18.,along)*(1.-smoothstep(12.,27.,abs(across)));
       float station=dot(i.world,tangent)+dot(R,tangent)*16./max(.36,facing);
       float ridge=.062+.13*grove+.076*sin(station*.43)+.049*cos(station*.92);
       float canopy=smoothstep(ridge-.072,ridge+.092,R.y);
       float3 leaves=lerp(float3(.039,.060,.052),float3(.102,.094,.064),.42+.37*sin(station*.68));
       float3 reflection=lerp(leaves,env,canopy);
       reflection=lerp(float3(.079,.081,.077),reflection,smoothstep(-.19,-.018,R.y));
       float glancing=1.-saturate(facing);
       float fresnel=.258+.045*seed+.51*glancing*glancing*glancing;
       float gain=lerp(1.,.08,_ValleyClimate.x);
       float evening=_AmherstCycle>.5?saturate(_ValleyClimate.x+_ValleyClimate.y*.5):_Evening;
       interior*=lerp(gain,bright,lit);
       float3 color=lerp(interior,reflection*gain*(1.-.52*evening-.115*_Grey),fresnel);
       color=lerp(color,float3(.283,.32,.35)*gain,1.-exp(-dist*lerp(.00076,.0083,_Mist)));
       return float4(color,1.);
    }
    float4 Frag(V i):SV_Target {
       float3 N=normalize(i.n);
       float3 eye=_WorldSpaceCameraPos-i.world;
       float dist=max(.1,length(eye));eye/=dist;
       float3 R=reflect(-eye,N);
       float facing=max(.14,dot(eye,N));
       float3 tangent=float3(N.z,0,-N.x);
       float s=dot(i.world,tangent),h=i.pane.y;
       // Two different distances behind the glass give the lights and
       // displays different parallax. Filter the strips at driving distance.
       float2 ray=float2(dot(-eye,tangent),-eye.y)/facing;
       if(_Cherry>.5)return CherryGlass(i,R,tangent,facing,ray,dist);
       float2 q=float2(s,h)+ray*5.9;
       float2 front=float2(s,h)+ray*1.22;
       float lamp=band(q.x*.48,.31)*(1.-smoothstep(.058,.094+fwidth(q.y),abs(q.y-3.09)));
       float rack=noise1(floor(front.x*.89));
       float display=smoothstep(.28,.36,front.y)*(1.-smoothstep(1.02,1.15,front.y-.91*rack));
       float3 inside=lerp(float3(.009,.017,.022),float3(.054,.039,.029),noise1(floor(q.x*.32)));
       inside+=display*band(front.x*.89,.414)*lerp(float3(.028,.056,.082),float3(.176,.07,.032),rack);
       inside+=lamp*float3(.81,.64,.43);
       inside+=.025*band(q.x*.56,.031)*step(.08,q.y);
       // Painted district shop IDs start at 1000. View rays intersect a
       // foreground display, a row of pendants and a deeper counter.
       bool store=i.pane.x>=1000.&&_House<.5&&_Classroom<.5;
       float3 shopRoom=0;float shopOpen=0;
       if(store){
          float shop=fmod(i.pane.x,1000.);
          bool stacks=i.pane.x>=2000.&&i.pane.x<3000.;
          bool doorway=i.pane.x>=3000.;
          float seed=noise1(shop+5.);
          float2 mid=float2(s,h)+ray*2.97;
          float2 nearCase=float2(s,h)+ray*.624;
          float warm=.51+.58*_Evening;
          float3 gold=float3(.98,.58,.23);
          float timber=band(q.x*1.07,.048);
          float counter=smoothstep(.12,.17,mid.y)*(1.-smoothstep(.96,1.08,mid.y));
          inside=lerp(float3(.013,.023,.026),float3(.106,.059,.033),seed)*warm;
          inside*=1.-.41*timber;
          inside+=gold*.069*counter;
          float ht=mid.y-2.21-.48*seed;
          float off=abs(frac(mid.x*(.28+.216*seed))-.5)*2.14;
          float glow=1.-smoothstep(.048,.45,length(float2(off,ht)));
          float fixture=1.-smoothstep(.086,.11+fwidth(ht),abs(ht));
          float shade=1.-smoothstep(.073,.099+fwidth(off),off+ht*(.41+.51*seed));
          inside+=gold*warm*(glow*.22+fixture*shade*1.36)*step(.35,seed);
          inside*=1.-.58*step(.08,ht)*(1.-smoothstep(.001,.013+fwidth(off),off));
          float2 shelf=nearCase*float2(11.18,2.71);
          float spine=noise1(floor(shelf.x)+87.*floor(shelf.y));
          float mask=smoothstep(.26,.31,nearCase.y)*(1.-smoothstep(1.46,1.53,nearCase.y));
          float3 cover=lerp(float3(.044,.164,.192),float3(.45,.081,.032),spine);
          cover=lerp(cover,float3(.63,.534,.311),step(.7,noise1(floor(shelf.x)*1.71+floor(shelf.y))));
          cover*=.23+.62*band(shelf.x,.44)*step(frac(shelf.y),.61+.32*spine);
          cover+=band(shelf.y+.5,.054)*float3(.246,.153,.092);
          cover+=band(shelf.y-.092,.039)*.143;
          // Books and stacked merchandise share the case. Keep dining
          // rooms open above their lower window seats.
          float stock=stacks?1.:0.;
          float2 seat=front*float2(.87,1.);
          float seatBack=band(seat.x,.28)*smoothstep(.43,.51,seat.y)*(1.-smoothstep(.75,.89,seat.y));
          float foliage=band(seat.x*.57,.12)*(1.-smoothstep(.07,.38,abs(seat.y-.84)))*(.7+.3*sin(seat.x*49.));
          if(!stacks&&!doorway)inside=lerp(inside,float3(.18,.077,.041)*seatBack+float3(.029,.089,.026)*foliage,.27*mask);
          if(doorway)inside*=.37;
          inside=lerp(inside,cover*warm,mask*stock*(1.-smoothstep(.41,1.35,fwidth(shelf.x))));
          inside+=lamp*float3(.185,.128,.068);
          // Open shops: most close near 22:00, one in four later. The same
          // rule runs in NightTown.cs for the light on the sidewalk.
          if(_ValleyShops.y>.5){
             float closes=seed<.75?21.75+seed*.66:23.+(seed-.75)*4.;
             shopOpen=max(1.-smoothstep(closes-.04,closes+.04,_ValleyShops.x),smoothstep(30.9,31.1,_ValleyShops.x));
             float3 wall=lerp(float3(.50,.33,.17),float3(.44,.36,.25),noise1(shop+31.));
             wall*=(.55+.55*smoothstep(.2,2.9,mid.y))*(1.-.45*timber);
             shopRoom=wall+inside*1.7+gold*(glow*.3+fixture*shade*.9)+lamp*float3(.3,.24,.16);
             if(stacks)shopRoom=lerp(shopRoom,cover*1.35+.05,mask*.8);
             if(doorway)shopRoom*=.75;
             shopRoom*=(.8+.4*noise1(shop+17.))*float3(1.05,.91,.7);
          }
       }
       // Only Wildwood classroom windows carry 512+ keys. The low keys
       // identify the door lights, sidelights and transoms.
       bool teaching=_Classroom>.5&&i.pane.x>511.5;
       if(teaching){
          // Look through a near row of notices, low cabinets and a back
          // wall. All three stay anchored in the room as the viewer moves.
          float key=floor(i.pane.x+.5)-512.;
          float2 deep=float2(s,h)+ray*5.4;
          float2 cabinet=float2(s,h)+ray*1.42;
          float2 notice=float2(s,h)+ray*.072;
          float seed=noise1(key+14.);
          float panel=band(deep.x*.252,.347)*smoothstep(.97,1.09,deep.y)
                     *(1.-smoothstep(2.11,2.26,deep.y));
          float3 wall=lerp(float3(.111,.102,.084),float3(.042,.071,.068),panel);
          wall+=float3(.05,.048,.039)*smoothstep(2.5,3.05,deep.y);
          wall*=.58+.42*smoothstep(-.46,.68,deep.y);
          float shelf=(1.-smoothstep(.85,.92,cabinet.y));
          float seam=band(cabinet.x*1.23,.45);
          float lip=1.-smoothstep(.016,.04+fwidth(cabinet.y),abs(cabinet.y-.907));
          float3 wood=float3(.085,.062,.042)*(.62+.38*seam);
          inside=lerp(wall,wood,shelf)+float3(.078,.061,.042)*lip;
          // Daylight on the diffuser and a quieter glow at dusk.
          float2 tile=float2(s,0)+float2(dot(-eye,tangent),facing)*(3.08-h)/max(.04,-eye.y);
          float lum=band(tile.x*.43,.234)*band(tile.y*.403,.087)
             *smoothstep(.09,.28,-eye.y)*(1.-smoothstep(4.4,6.8,tile.y));
          inside+=float3(.32,.285,.218)*lum;
          // A few irregular paper sheets sit above the actual horizontal
          // sash. Fade their small details as they approach pixel size.
          float station=notice.x*1.81+.8*seed+.5;
          float slot=floor(station);
          float card=noise1(slot+1.23*key);
          float shape=noise1(.71*slot+.251*key+42.);
          float tilt=noise1(1.43*slot+key);
          float2 sheet=float2((frac(station)-.5-.29*(shape-.5))/1.81,
                              notice.y-1.46-.18*tilt-.105*(seed-.5));
          sheet+=float2(sheet.y,-sheet.x)*(.24*shape-.12);
          float2 halfSize=lerp(float2(.079,.118),float2(.128,.083),step(.62,shape))*(.79+.42*tilt);
          float2 aa=max(.003,.66*fwidth(notice));
          float2 edge=1.-smoothstep(halfSize-aa,halfSize+aa,abs(sheet));
          float mask=edge.x*edge.y*step(.59,card)*(1.-smoothstep(.11,.35,fwidth(station)));
          float3 paper=lerp(float3(.265,.224,.172),float3(.159,.221,.245),smoothstep(.68,.92,card));
          float ink=band(sheet.y*24.+shape,.18)*(1.-smoothstep(.011,.031,aa.y));
          float dab=length(sheet-float2(.044*(tilt-.5),.035*(shape-.5)));
          paper*=1.-lerp(.26*ink,.31*(1.-smoothstep(.022,.038+aa.y,dab)),step(.53,tilt));
          inside=lerp(inside,paper,mask);
          inside*=lerp(.91,.55+.54*step(.55,seed),_Evening);
       }
       else if(_Classroom>.5) {
          // Wildwood entrance glass. An inner reveal and a ceiling
          // diffuser have independent parallax behind the actual trim.
          float2 hall=float2(s,h)+ray*2.48;
          float reveal=band(hall.x*.96,.455);
          float inset=smoothstep(.58,.89,hall.y)*(1.-smoothstep(2.17,2.36,hall.y));
          float3 lining=lerp(float3(.093,.080,.064),float3(.035,.054,.061),inset);
          inside=lerp(float3(.027,.031,.036),lining,reveal);
          float2 ceiling=float2(s,0)+float2(dot(-eye,tangent),facing)*(3.1-h)/max(.04,-eye.y);
          float lighting=band(ceiling.x*.42,.222)*band(ceiling.y*.423,.086)
              *smoothstep(.08,.22,-eye.y)*(1.-smoothstep(3.4,5.2,ceiling.y));
          inside+=lighting*float3(.24,.213,.172)*(.61+.39*_Evening);
       }
       if(_House>.5){
          // The curtains sit inside the trim, with a second layer of warm
          // light on the back wall. Stable pane seeds and filtered slats.
          float id=floor(i.pane.x);
          float variation=noise1(id+7.);
          float2 uv=float2(frac(i.pane.x),h);
          float2 drape=uv+ray*float2(.105,.07);
          float2 back=uv+ray*float2(1.84,1.27);
          float drawn=smoothstep(.295,.348,abs(drape.x-.5)+.11*variation);
          float folds=.67+.22*sin(drape.x*93.)+.08*cos(drape.x*54.);
          float light=step(.34,noise1(id+13.))*_Evening;
          float3 warm=float3(.98,.54,.21);
          float glow=1.-smoothstep(.08,.82,length(back-float2(.23+variation*.36,.64)));
          inside=float3(.013,.021,.028)+(.06+.49*glow)*warm*light;
          inside+=.016*band(back.x*.56,.327);
          float3 cloth=lerp(float3(.063,.063,.058),warm*.59,light)*folds;
          inside=lerp(inside,cloth,drawn);
          float blinds=smoothstep(.94-.37*variation,.96-.37*variation,drape.y);
          float slats=band(drape.y*39.,.21)*(1.-smoothstep(.008,.036,fwidth(drape.y)));
          inside=lerp(inside,(.064+.035*slats)*float3(1.,.97,.87)+.2*warm*light,blinds);
          inside*=.68+.32*smoothstep(.01,.066,min(uv.x,1.-uv.x));
       }
       // Fixed sky selected by the weather preset. No live probe, screen
       // readback or time-varying exposure for this reflection.
       float3 dir=float3(.423*R.x+.906*R.z,max(.035,R.y),.423*R.z-.906*R.x);
       float3 sky=SAMPLE_TEXTURECUBE_LOD(_SkyLayer,sampler_SkyLayer,normalize(dir),3.).rgb;
       sky=lerp(float3(.3,.43,.52),sky/(.6+sky),.58);
       sky=lerp(sky,float3(.37,.39,.42),_Grey*.58);
       float a=atan2(R.x,R.z)*22.;
       float crown=.051+.029*sin(a)+.026*cos(1.91*a)+.018*sin(5.57*a);
       float3 env=lerp(float3(.049,.066,.062),sky,smoothstep(crown-.025,crown+.024,R.y));
       env=lerp(env,float3(.104,.108,.115),1.-smoothstep(-.11,-.037,R.y));
       float fresnel=.275+.57*pow(1.-facing,3.);
       // Residential pane keys 256..506. Modulate the interior behind
       // a continuous street reflection. Keep sight lines fixed to the
       // facade as the player walks, with separate shade and drape depths.
       if(_House>.5 && i.pane.x>=256. && i.pane.x<507.){
          float key=floor(i.pane.x);
          float seed=noise1(key+31.);
          float tilt=noise1(key+63.);
          float2 pane=float2(frac(i.pane.x),h);
          float2 closeUV=pane+ray*float2(.055,.071);
          float2 curtain=pane+ray*float2(.14,.19);
          float gauze=smoothstep(.25,.63,tilt);
          float track=abs(curtain.x-(.47+.14*seed));
          float drapeEdge=lerp(.10,.49,seed);
          float pulled=smoothstep(drapeEdge-.015,drapeEdge+.015,track);
          float fade=1.-smoothstep(.009,.043,fwidth(curtain.x));
          float pleat=.81+fade*(.146*cos(curtain.x*92.)+.064*sin(curtain.x*41.));
          float3 cloth=lerp(float3(.113,.099,.08),float3(.131,.142,.138),tilt);
          cloth*=pleat*(.7+.43*smoothstep(.03,.92,curtain.y));
          float3 lampTone=float3(.46,.254,.108)*_Evening*step(.35,noise1(key+13.));
          inside=lerp(inside,cloth+lampTone,saturate(pulled+.18*gauze)*.91);
          float roll=lerp(.16,1.08,noise1(key+73.));
          float hem=smoothstep(roll-.008,roll+.008,closeUV.y);
          float louver=band(closeUV.y*32.,.27)*(1.-smoothstep(.008,.033,fwidth(closeUV.y)));
          inside=lerp(inside,(.098+.046*louver)*float3(1.,.967,.88)+lampTone*.71,hem*.88);
          float3 highSky=lerp(float3(.165,.209,.223),sky,.5);
          float canopy=.058+.042*sin(s*.31+R.x*2.)+.038*cos(s*.94+R.z);
          float3 street=lerp(float3(.049,.068,.056),highSky,smoothstep(canopy-.115,canopy+.133,R.y));
          env=lerp(street,env,.18);
          fresnel=.248+.60*pow(1.-saturate(facing),3.);
       }
       // A negative coordinate marks Town Hall's inset glazing. Vertical
       // rails are physical geometry. The glass looks into a dimmer room
       // with fabric blinds and a second plane behind the sash.
       if(i.pane.x < -1900. && _House<.5 && _Classroom<.5){
          float along=i.pane.x+2048.;
          float2 recess=float2(along,h)+ray*.38;
          float2 deep=float2(along,h)+ray*3.6;
          float bay=noise1(floor((along+32.)*.72));
          float drawn=smoothstep(9.7,10.,recess.y+bay*1.87)*step(.38,bay);
          float linen=.72+.16*cos(recess.x*15.7)+.08*cos(recess.x*23.5);
          float dusk=lerp(.12,.8,_Evening);
          float shaft=band(deep.x*.315,.14)*smoothstep(7.,8.,deep.y);
          inside=float3(.012,.017,.019)+float3(.16,.098,.033)*shaft*dusk;
          inside=lerp(inside,linen*float3(.19,.16,.119),drawn*.67);
          float dust=.97+.03*noise1(floor(along*3.)+floor(h*2.)*11.);
          env*=float3(.66,.73,.79)*dust;
          fresnel=.21+.45*pow(1.-facing,2.);
       }
       if(_Classroom>.5){
          // Replace the schematic tree peaks with a soft skyline. Keep
          // the shared HDR sky, haze, rain and time-of-day controls.
          float skylineHeight=.029+.017*sin(.38*s+R.z)+.014*cos(.76*s+R.x);
          float3 ground=lerp(float3(.107,.109,.11),float3(.071,.091,.078),
             smoothstep(-.21,-.045,R.y));
          float3 cloud=lerp(float3(.172,.201,.23),sky,.57);
          env=lerp(ground,cloud,smoothstep(skylineHeight-.10,skylineHeight+.138,R.y));
          fresnel=.295+.525*pow(1.-saturate(facing),3.);
       }
       if(store){
          float2 opposite=float2(dot(R,tangent),R.y)*20./facing;
          float brick=band((s+opposite.x)*.301,.195)*band((h+opposite.y)*.293,.328);
          float edge=1.-smoothstep(8.,10.,h+opposite.y);
          float3 across=lerp(float3(.216,.136,.091),float3(.089,.126,.152),brick);
          env=lerp(env,across,edge*.63*smoothstep(.15,1.89,h+opposite.y));
          fresnel=.32+.51*pow(1.-facing,2.);
       }
       // At night only warm lamp-lit parts of a room keep their brightness.
       float gain=lerp(1.,.08,_ValleyClimate.x);
       float evening=_AmherstCycle>.5?saturate(_ValleyClimate.x+_ValleyClimate.y*.5):_Evening;
       float warmLit=_Evening*saturate((inside.r-inside.b-.03)*7.);
       inside*=lerp(gain,.75,warmLit);
       float shopping=shopOpen*_Evening*saturate(max(_ValleyClimate.x,_ValleyClimate.y*.8));
       inside=lerp(inside,shopRoom,shopping);
       fresnel=lerp(fresnel,.1,shopping);
       float3 color=inside*(1.-fresnel)+env*gain*fresnel*(1.-evening*.43-_Grey*.14);
       color*=.89+.12*noise1(floor(i.pane.x+(_Classroom>.5 ? .5 : 0.)));
       color=lerp(color,float3(.283,.32,.35)*gain,1.-exp(-dist*lerp(.00076,.0083,_Mist)));
       return float4(color,1);
    }
    ENDHLSL
   }
 }
}
