// The stock Lit surface, then the colour of one piece of yard cover: a grass blade takes the colour of the
// baked ground page under it (matched to GroundLayers.hlsl), leaves and litter carry their own.
// uv.x is the kind, uv.y its height or shade (YardCover.cs).
#define GetSurfaceAndBuiltinData YardStockSurface
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitData.hlsl"
#undef GetSurfaceAndBuiltinData
#include "Assets/Resources/Bounce/ValleyBounce.hlsl"

TEXTURE2D(_YardPage); TEXTURE2D(_GroundGrass);
SAMPLER(sampler_GroundGrass);
float4 _YardCell; // map origin of the ground page
float4 _YardWet;  // the ground material's own tint

float YardHash(float2 p){ float3 a=frac(float3(p.xyx)*.1031); a+=dot(a,a.yzx+33.33); return frac((a.x+a.y)*a.z); }
float YardNoise(float2 p){
    float2 a=floor(p),b=frac(p); b=b*b*(3.-2.*b);
    return lerp(lerp(YardHash(a),YardHash(a+float2(1,0)),b.x),lerp(YardHash(a+float2(0,1)),YardHash(a+1),b.x),b.y);
}

void YardApply(FragInputs input, inout SurfaceData surfaceData){
    float3 world=GetAbsolutePositionWS(input.positionRWS);
    float2 p=float2(world.x,-world.z);
    float kind=floor(input.texCoord0.x+.5);
    float value=input.texCoord0.y;
    float wet=saturate((1.-_YardWet.r)*3.);
    float3 albedo=0; float occlusion=1., smooth=.07;
    if(kind<.5){
        float3 tint=SAMPLE_TEXTURE2D_LOD(_YardPage,s_linear_clamp_sampler,(p-_YardCell.xy)/144.,1.).rgb*_YardWet.rgb;
        float green=smoothstep(1.25,1.65,tint.g/(tint.b+.001))*smoothstep(.8,.95,tint.g/(tint.r+.001));
        float3 mean=max(SAMPLE_TEXTURE2D_LOD(_GroundGrass,sampler_GroundGrass,float2(.5,.5),12).rgb,.01);
        float3 near=SAMPLE_TEXTURE2D_LOD(_GroundGrass,sampler_GroundGrass,p/1.7,3.).rgb;
        float3 turf=tint*clamp(lerp(1.,near/mean,.6),.5,1.8);
        turf=lerp(turf,dot(turf,float3(.25,.6,.15)).xxx,.16);
        float damp=smoothstep(.3,.72,YardNoise(p*.085+17.)*.7+YardNoise(p*.31)*.3);
        turf*=lerp(float3(1.13,1.01,.8),float3(.82,.94,.92),damp);
        turf*=.88+.24*YardNoise(p*.9);
        // Dark at the root, lit and a little yellow at the tip.
        // No blades where the page is painted as drive, walk or bare soil. The material is alpha
        // tested so the depth prepass gets the position and clips the same pixels.
        clip(green-.35);
        turf=lerp(tint,turf,green);
        albedo=turf*lerp(float3(.74,.78,.74),float3(1.6,1.52,1.12),value);
        albedo*=.9+.2*YardHash(floor(p*37.));
        occlusion=lerp(.68,1.,saturate(value*1.4));
    }else if(kind<1.5){
        float colour=floor(value), shade=frac(value);
        // yellow, orange, rust, red, olive, tan, brown, dark brown
        float3 c=colour<.5?float3(.33,.21,.028):colour<1.5?float3(.3,.11,.014):colour<2.5?float3(.17,.05,.014):
                 colour<3.5?float3(.22,.028,.012):colour<4.5?float3(.17,.145,.03):colour<5.5?float3(.21,.13,.052):
                 colour<6.5?float3(.11,.057,.024):float3(.055,.032,.017);
        float blotch=YardNoise(p*38.+shade*91.);
        // Brown spots coming through the colour.
        c=lerp(c,float3(.09,.045,.018),smoothstep(.52,.8,blotch)*saturate(shade*1.6-.2));
        float rib=saturate(1.-(input.texCoord0.x-1.)*14.), rim=saturate((input.texCoord0.x-1.)*3.4);
        albedo=c*(.72+.5*frac(shade*7.31))*(.84+.32*YardNoise(p*75.));
        albedo=lerp(albedo,albedo*1.35+.025,rib*.6)*(1.-.28*rim*frac(shade*3.7));
        smooth=.14;
    }else if(kind<2.5){
        albedo=lerp(float3(.13,.052,.014),float3(.29,.155,.047),value);
    }else if(kind<4.5){
        // Bark mulch: ragged chips a few centimetres long, lying every way.
        float2 q=p*30.+float2(YardNoise(p*11.),YardNoise(p*11.+7.))*1.7;
        float2 base=floor(q), f=frac(q);
        float best=9., second=9., chip=0;
        for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){
            float2 id=base+float2(x,y);
            float2 d=float2(x,y)+float2(YardHash(id),YardHash(id+19.))-f;
            float a=YardHash(id+41.)*3.1416, c=cos(a), sn=sin(a);
            float len=length(float2(d.x*c+d.y*sn,(d.y*c-d.x*sn)*2.1));
            if(len<best){second=best;best=len;chip=YardHash(id+5.);}else second=min(second,len);
        }
        float gap=smoothstep(.02,.22,second-best), grain=YardNoise(p*90.);
        albedo=lerp(float3(.045,.022,.01),float3(.17,.085,.036),chip*chip)*(.7+.6*grain)*lerp(.45,1.,gap);
        occlusion=lerp(.55,1.,gap);
    }else{
        float n=YardNoise(p*26.)*.6+YardNoise(p*6.)*.4;
        albedo=float3(.085,.062,.042)*(.6+.8*n)*(.8+.4*value);
        albedo=lerp(albedo,float3(.05,.085,.02),.6*smoothstep(.55,.8,YardNoise(p*3.3+5.)));
    }
    surfaceData.baseColor=max(albedo,0.);
    surfaceData.perceptualSmoothness=lerp(smooth,.45,wet);
    surfaceData.ambientOcclusion=occlusion;
    surfaceData.specularOcclusion=occlusion*occlusion*.6;
    surfaceData.metallic=0;
}

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData)
{
    YardStockSurface(input,V,posInput,surfaceData,builtinData);
    YardApply(input,surfaceData);
    ValleyBounceApply(input,surfaceData,builtinData);
}
