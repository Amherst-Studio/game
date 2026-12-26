// The one function of Ground.shadergraph (URP Lit): true-scale ground layers over the baked page of a square.
// The page stays the large-scale tint; signed distances give the edges. The bounced light (Meta pass) sees the page itself.
// The layer textures are the same for every square and are set once, as globals (GroundLayers.cs).
TEXTURE2D(_GroundAsphalt); TEXTURE2D(_GroundAsphaltN); TEXTURE2D(_GroundGrit);
TEXTURE2D(_GroundGrass); TEXTURE2D(_GroundGrassN); TEXTURE2D(_GroundSoil); TEXTURE2D(_GroundConcrete);
SAMPLER(sampler_GroundGrass);
float _GrassStudy, _RoadStudy;
float _Grass9;   // 1: real blades stand on the turf (Grass9.cs)
#include "Assets/Resources/GroundLayers/Grass9Turf.hlsl"
float _Seam13Old; // -noseam13: the glossy, unbroken seal lines
float _EdgeSoft; // 1: asphalt breaks up into the turf, with a little dirt (EdgeClean.cs)

float GroundHash(float2 p){ float3 a=frac(float3(p.xyx)*.1031); a+=dot(a,a.yzx+33.33); return frac((a.x+a.y)*a.z); }
float GroundNoise(float2 p){
    float2 a=floor(p),b=frac(p); b=b*b*(3.-2.*b);
    return lerp(lerp(GroundHash(a),GroundHash(a+float2(1,0)),b.x),lerp(GroundHash(a+float2(0,1)),GroundHash(a+1),b.x),b.y);
}
// The layers are read inside branches, where the chip cannot work out the blur level by itself: it drew
// dashed green and sandy outlines wherever neighbouring pixels took different branches. So the steps
// between pixels (groundDx, groundDy) are taken once, before any branch. Tiles are 's' metres wide.
#define GROUND_P(t,s) SAMPLE_TEXTURE2D_GRAD(t,sampler_GroundGrass,p/(s),groundDx/(s),groundDy/(s))
#define GROUND_Q(t,s) SAMPLE_TEXTURE2D_GRAD(t,sampler_GroundGrass,q/(s),GroundTurn(groundDx)/(s),GroundTurn(groundDy)/(s))
#define GROUND_MEAN(t) SAMPLE_TEXTURE2D_LOD(t,sampler_GroundGrass,float2(.5,.5),12).rgb
float GroundLum(float3 c){ return dot(c,float3(.25,.6,.15)); }
float2 GroundTurn(float2 p){ return float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y); }
float2 GroundSlope(float4 texel){ // the normal maps are imported as colour
    float3 n=LinearToSRGB(texel.rgb)*2.-1.; return n.xy/max(n.z,.35);
}
float3 GroundDistances(UnityTexture2D dist,float2 local){
    return (SAMPLE_TEXTURE2D_LOD(dist.tex,dist.samplerstate,(local*2.+1.)/290.,0).rgb*255.-128.)/60.;
}

float _Rain9Pool;
// Standing water keeps a little roughness and fades in; returns the dark damp margin round it.
float Rain9Pool(inout float smooth,float top){
    if(_Rain9Pool<.5 || top<.7) return 0.;
    float s=saturate(smooth);
    // Up to .88 at 1. Above 1 (street probes on, Wet18.cs) pools come closer to a mirror: .94 at 1.6.
    if(s>.42) smooth=.42+(.36+.1*clamp(_Rain9Pool,1.,2.))*smoothstep(.42,1.08,s);
    return smoothstep(.36,.66,s)*(1.-.5*smoothstep(.8,1.,s));
}

struct GroundSurf { float3 albedo,normal; float smoothness,occlusion; };
void GroundApply(float3 world,float3 facing,float2 uv,UnityTexture2D page0,UnityTexture2D dist,float4 cell,float3 wash,float smoothTop,inout GroundSurf s){
    float2 p=float2(world.x,-world.z);
    float2 local=p-cell.xy;
    float2 groundDx=ddx(p),groundDy=ddy(p),pageDx=ddx(uv),pageDy=ddy(uv);
    float aa=clamp(max(fwidth(p.x),fwidth(p.y))*.5,.006,.5);
    bool edged=false;
    float uni=-2., conc=0., grav=0.;
    float2 push=0;
    float rag=(GroundNoise(p*7.)-.5)*.05+(GroundNoise(p*1.7)-.5)*.07;
    // Fragments on the seam between two blocks land a hair outside their cell. Without the clamp
    // they took the unsurveyed look and drew a dotted pale line straight across drives and lawns.
    if(_EdgeSoft>.5 && all(local>=-.6) && all(local<=144.6)) local=clamp(local,0.,144.);
    if(cell.z>.5 && all(local>=0.) && all(local<=144.)){
        float4 page=SAMPLE_TEXTURE2D_LOD(dist.tex,dist.samplerstate,(local*2.+1.)/290.,0);
        if(page.a>.5+(GroundNoise(p*2.3)-.5)*.4){
            edged=true;
            float3 m=(page.rgb*255.-128.)/60.;
            uni=max(m.r,max(m.g,m.b));
            conc=smoothstep(-.02,.02,m.g-m.r)*step(m.b,max(m.g,m.r));
            grav=step(max(m.g,m.r),m.b);
            if(abs(uni)<.3){
                float3 dx=GroundDistances(dist,local+float2(.3,0))-GroundDistances(dist,local-float2(.3,0));
                float3 dy=GroundDistances(dist,local+float2(0,.3))-GroundDistances(dist,local-float2(0,.3));
                float2 g=grav>.5?float2(dx.b,dy.b):conc>.5?float2(dx.g,dy.g):float2(dx.r,dy.r);
                push=g/max(length(g),.001);
            }
        }
    }
    // Grass height field: bright blades stand above the dark gaps.
    float3 grassTex=GROUND_P(_GroundGrass,1.7).rgb;
    float3 grassMean=max(GROUND_MEAN(_GroundGrass),.01);
    float blade=saturate(GroundLum(grassTex)/GroundLum(grassMean)-.75);
    float paved=0,edgeAt=-2.,edgeLoose=0.;
    float3 tint;
    if(edged){
        float d=uni+rag+(GroundNoise(p*13.)-.5)*.07*saturate(1.-aa*12.)-blade*.11;
        // Asphalt against turf ends broken and soft, not as a knife cut.
        float loose=_EdgeSoft*(1.-conc)*(1.-grav)*step(abs(uni),.35);
        d+=loose*((GroundNoise(p*3.3+11.)-.5)*.11+(GroundNoise(p*23.)-.5)*.07*saturate(1.-aa*20.));
        float soft=aa+.014*loose;
        paved=smoothstep(-soft,soft,d);
        edgeAt=d;edgeLoose=loose;
        // Read each side's colour a step away from the blurred join.
        float reach=max(0.,.34-abs(uni))*(d>0.?1.:-1.);
        float2 at=uv+push*(reach/144.);
        tint=SAMPLE_TEXTURE2D_GRAD(page0.tex,page0.samplerstate,at,pageDx,pageDy).rgb;
    }else tint=SAMPLE_TEXTURE2D_GRAD(page0.tex,page0.samplerstate,uv,pageDx,pageDy).rgb;
    tint*=wash;

    float top=max(tint.r,max(tint.g,tint.b))+.001;
    float green=smoothstep(1.25,1.65,tint.g/(tint.b+.001))*smoothstep(.8,.95,tint.g/(tint.r+.001));
    float water=smoothstep(1.5,1.75,tint.b/(tint.r+.001));
    // Paving is grey, soil is brown: worn asphalt in warm tones is still paving. Asking for as much blue as red
    // laid the woods soil, tufts and all, over downtown streets.
    float greyish=(1.-smoothstep(.24,.36,(top-min(tint.r,min(tint.g,tint.b)))/top))*(1.-water);
    float wA,wC,wG,wS;
    if(edged){
        wA=paved*(1.-conc)*(1.-grav);
        wC=paved*conc;
        float open=1.-paved;
        wG=open*green;
        wS=open*(1.-green)+paved*grav;
    }else{
        float hard=greyish;
        float pale=smoothstep(.15,.22,GroundLum(tint));
        wG=green;
        wA=hard*(1.-pale)*(1.-wG);
        wC=hard*pale*(1.-wG);
        wS=saturate(1.-wG-wA-wC)*(1.-water);
    }

    float3 albedo=tint;
    float2 slope=0;
    float cavity=1., smooth=.12, weight=0;
    float2 q=GroundTurn(p);
    UNITY_BRANCH if(wA>.004){
        // Road surface in metres. Keep the baked lane wear and the signed pavement edge,
        // so recutting a street needs no new UVs or centreline, even at intersections.
        float asphaltSize=lerp(2.2,1.25,_RoadStudy);
        float grit=GroundLum(GROUND_P(_GroundAsphalt,asphaltSize).rgb)/GroundLum(max(GROUND_MEAN(_GroundAsphalt),.004));
        float fine=GroundLum(GROUND_Q(_GroundGrit,lerp(1.3,1.5,_RoadStudy)).rgb)/GroundLum(max(GROUND_MEAN(_GroundGrit),.004));
        float broad=GroundLum(GROUND_Q(_GroundGrit,lerp(11.,9.,_RoadStudy)).rgb)/GroundLum(max(GROUND_MEAN(_GroundGrit),.004));
        float r=clamp(1.+(grit-1.)*.39+(fine-1.)*.48,.68,1.38)*clamp(1.+(broad-1.)*.92,.83,1.18);
        float age=GroundNoise(p*.11);
        float macro=.84+.32*age+.12*(GroundNoise(p*.43)-.5);
        float dust=edged ? .45*(1.-smoothstep(.05,.68,uni))*saturate(.75+(broad-1.)*2.) : 0.;
        // Binder and dust share one hue: a bluish binder under yellow dust read as moss on the road.
        float3 grey=lerp(tint,GroundLum(tint).xxx,.45);
        float3 binder=grey*.66;
        if(_RoadStudy<.5){
            r=clamp(1.+(grit-1.)*.55+(fine-1.)*.75,.62,1.65)*clamp(1.+(broad-1.)*1.3,.8,1.25);
            macro=.9+.2*age+.1*(GroundNoise(p*.43)-.5);
            binder=tint*1.08;
            dust=0.;
        }
        float3 base=lerp(binder,_RoadStudy>.5?grey*.9:tint,dust)*r*macro;
        albedo=lerp(albedo,base,wA);
        slope+=GroundSlope(GROUND_P(_GroundAsphaltN,asphaltSize))*(lerp(.6,.41,_RoadStudy)*wA);
        cavity=lerp(cavity,saturate(.72+.28*r),wA);
        // Meso: sawn repairs, sealed cracks and drips, at sizes a car can see.
        float2 bend=p+float2(GroundNoise(p*.9),GroundNoise(p.yx*.9+5.))*1.1;
        float patch=GroundNoise(bend*.21+31.)*.85+GroundNoise(p*1.3)*.15;
        float mended=smoothstep(.695-aa*.2,.695+aa*.2,patch);
        float fresh=_RoadStudy>.5?lerp(.64,.89,age):(GroundNoise(floor(p*.021)+3.)>.5?.8:1.14);
        albedo*=lerp(1.,fresh,mended*wA);
        albedo*=1.-.16*wA*(1.-smoothstep(.004,.004+max(aa*.2,.006),abs(patch-.695)));
        float seam=GroundNoise(bend*.47)*.8+GroundNoise(p*3.1)*.2;
        float wide=max(fwidth(seam),.007);
        // A level line of smooth noise closes on itself: unbroken and glossy, it shone like a contour
        // drawn round a patch when the sun was low. So the seals are ragged with the chippings, stop and
        // start along the patch noise, and stay matt. No extra noise: every road pixel runs this.
        float fresh13=1.-_Seam13Old;
        float crack=(1.-smoothstep(wide*.4,wide*1.4,abs(seam+(r-1.)*.022*fresh13-.5)))*smoothstep(.55,.72,GroundNoise(p*.085+9.))*saturate(.03/max(fwidth(seam),.001));
        crack*=lerp(1.,smoothstep(.3,.55,abs(frac(patch*7.)-.5)*2.),fresh13);
        albedo*=1.-.3*crack*wA;
        float drip=smoothstep(.73,.9,GroundNoise(p*1.9+71.))*smoothstep(.55,.8,GroundNoise(p*.16+2.));
        albedo*=1.-.3*drip*wA;
        // Tyres polish the dark lanes.
        float polish=saturate((.085-GroundLum(tint))*22.);
        smooth=lerp(smooth,.13+.15*polish+.05*(GroundNoise(p*.9)-.5)+.09*crack*_Seam13Old+.1*drip+.04*mended,wA);
    }
    UNITY_BRANCH if(wC>.004){
        float3 c=GROUND_P(_GroundConcrete,2.6).rgb;
        float r=GroundLum(c)/GroundLum(max(GROUND_MEAN(_GroundConcrete),.01));
        float fine=GroundLum(GROUND_Q(_GroundGrit,1.1).rgb)/GroundLum(max(GROUND_MEAN(_GroundGrit),.004));
        r=clamp(1.+(r-1.)*.9+(fine-1.)*.45,.6,1.4)*(.92+.16*GroundNoise(p*.6));
        albedo=lerp(albedo,tint*r,wC);
        slope+=GroundSlope(GROUND_Q(_GroundAsphaltN,1.6))*(.3*wC);
        smooth=lerp(smooth,.22,wC);
    }
    UNITY_BRANCH if(wG>.004){
        float3 big=GROUND_Q(_GroundGrass,6.3).rgb/grassMean;
        float3 r=lerp(1.,grassTex/grassMean,.85)*lerp(1.,big,.35);
        float3 turf=tint*clamp(r,.3,2.4);
        turf=lerp(turf,GroundLum(turf).xxx,.16);
        // Macro: dry, straw-coloured ground against damp green, 5 to 20 m.
        float damp=smoothstep(.3,.72,GroundNoise(p*.085+17.)*.7+GroundNoise(p*.31)*.3);
        turf*=lerp(float3(1.13,1.01,.8),float3(.82,.94,.92),damp);
        turf*=.88+.24*GroundNoise(p*.9);
        if(_Grass9>.5){
            // Fine blade grain close up, and the blades' own colour: no broad blotches.
            float3 fine=lerp(1.,grassTex/grassMean,.55)*lerp(1.,big,.12);
            turf=Grass9Turf(tint,p)*clamp(fine,.45,1.9);
        }
        albedo=lerp(albedo,turf,wG);
        slope+=GroundSlope(GROUND_P(_GroundGrassN,1.7))*(lerp(1.1,.42,_GrassStudy)*wG);
        cavity=lerp(cavity,.6+.4*saturate(blade*2.2),wG);
        smooth=lerp(smooth,.07,wG);
    }
    UNITY_BRANCH if(wS>.004){
        float3 soil=GROUND_P(_GroundSoil,2.4).rgb/max(GROUND_MEAN(_GroundSoil),.01);
        // Pale ground is sand or trodden grit: far less stone than the woods floor.
        float sandy=smoothstep(.09,.17,GroundLum(tint));
        float3 r=lerp(1.,soil,.85-.55*sandy);
        albedo=lerp(albedo,tint*clamp(r,.35,2.2),wS);
        slope+=GroundSlope(GROUND_Q(_GroundGrassN,2.4))*(lerp(.55,.27,_GrassStudy)*wS*(1.-.6*sandy));
        cavity=lerp(cavity,saturate(.55+.45*GroundLum(r)),wS);
        smooth=lerp(smooth,.09,wS);
    }
    if(edged){
        // Fallen leaves and dust collect in the last 40 cm of road.
        float gutter=paved*(1.-smoothstep(.08,.45,uni))*(1.-grav);
        float litter=gutter*smoothstep(.5,.72,GroundNoise(p*2.6))*smoothstep(1.05,1.35,GroundLum(grassTex)/GroundLum(grassMean));
        albedo=lerp(albedo,grassTex*float3(.98,.74,.54),litter*.85);
        albedo*=1.-.14*gutter;
        // Contact shade in the step between turf and paving.
        albedo*=1.-.28*(1.-paved)*smoothstep(-.09,0.,uni)*wG;
    }
    UNITY_BRANCH if(edgeLoose>0. && abs(edgeAt)<.3){
        // Trodden dirt just off the edge and a film of it on the first few centimetres.
        float worn=smoothstep(.32,.68,GroundNoise(p*1.9+5.))*.75+.25;
        float outside=(1.-paved)*smoothstep(-.24,-.03,edgeAt)*wG;
        float inside=paved*(1.-smoothstep(.02,.16,edgeAt));
        float3 dirt=float3(.145,.105,.066)*(.65+.7*GroundNoise(p*17.));
        albedo=lerp(albedo,dirt,edgeLoose*worn*(.6*outside+.34*inside));
    }
    weight=saturate(wA+wC+wG+wS);
    float wet=saturate((smoothTop-.32)/.62);
    float3 n=SafeNormalize(facing);
    float flatness=saturate((n.y-.7)*5.);
    s.albedo=max(albedo,0.);
    s.normal=normalize(n+float3(slope.x,0,-slope.y)*(.85*flatness*(1.-.55*wet)));
    s.smoothness=lerp(s.smoothness,lerp(smooth,max(smooth,s.smoothness),wet),weight);
    s.occlusion=cavity;
}

void Ground_float(float3 World,float3 Normal,float4 UV,UnityTexture2D Page,UnityTexture2D Mask,UnityTexture2D Dist,float4 Cell,float4 Tint,
    float SmoothFrom,float SmoothTo,out float3 BaseColor,out float3 NormalWS,out float Smoothness,out float Occlusion)
{
    GroundSurf s;
    s.normal=SafeNormalize(Normal);s.occlusion=1.;s.smoothness=.1;s.albedo=.5;
#if defined(SHADERGRAPH_PREVIEW) || SHADERPASS==SHADERPASS_META
    s.albedo=SAMPLE_TEXTURE2D(Page.tex,Page.samplerstate,UV.xy).rgb*Tint.rgb;
#else
    // DepthNormals reads only the mask. Metal strips the unused base map and its sampler.
    s.smoothness=lerp(SmoothFrom,SmoothTo,SAMPLE_TEXTURE2D(Mask.tex,Mask.samplerstate,UV.xy).a);
    float damp=Rain9Pool(s.smoothness,SmoothTo);
    #if SHADERPASS==SHADERPASS_FORWARD || SHADERPASS==SHADERPASS_GBUFFER
    GroundApply(World,Normal,UV.xy,Page,Dist,Cell,Tint.rgb,SmoothTo,s);
    s.albedo*=1.-.3*damp;
    #else
    // The depth and normal passes would run the layers a second time for nothing.
    if(SmoothTo<.34) s.smoothness=.1;
    #endif
#endif
    BaseColor=s.albedo;NormalWS=s.normal;Smoothness=saturate(s.smoothness);Occlusion=s.occlusion;
}
