// Grass blades (Grass9.cs): the stock Lit surface, so blades take the same sun, shadow and bounce as the
// ground, with their own vertex movement and colour.
// Mesh: POSITION the blade's centre line, uv2 half the width (x,z), uv1 the root (x,z), uv0 (kind, height 0..1),
// colour (random, fade distance / 32, dryness, unused). kind: 0 mown, 1 verge, 2 field, 3 woods, 4 broad leaf.
#define GetSurfaceAndBuiltinData Grass9StockSurface
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitData.hlsl"
#undef GetSurfaceAndBuiltinData
#include "Assets/Resources/Bounce/ValleyBounce.hlsl"
#include "Assets/Resources/GroundLayers/Grass9Turf.hlsl"

TEXTURE2D(_YardPage);
float4 _YardCell; // map origin of the ground page
float4 _YardWet;  // the ground material's own tint
float4 _Grass9Feet;    // world position of the walker's feet, reach
float4 _Grass9Car;     // world x, z of the car, its forward x, z
float4 _Grass9CarSize; // half length, half width, ground height, on
float4 _Grass9Wind;    // world x, z, gust
float4 _ValleySun;     // sun direction, hour (Valley)

float3 Grass9Page(float2 p){
    return SAMPLE_TEXTURE2D_LOD(_YardPage,s_linear_clamp_sampler,(p-_YardCell.xy)/144.,1.).rgb*_YardWet.rgb;
}
float Grass9Green(float3 tint){
    return smoothstep(1.2,1.55,tint.g/(tint.b+.001))*smoothstep(.77,.92,tint.g/(tint.r+.001));
}

AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters
#ifdef USE_CUSTOMINTERP_SUBSTRUCT
    , inout VaryingsMeshToDS varyings
#endif
)
{
    float4x4 M=GetObjectToWorldMatrix(); // camera-relative
    float3 rootOS=float3(input.uv1.x,0,input.uv1.y);
    float3 root=mul(M,float4(rootOS,1)).xyz;
    float3 rootAbs=GetAbsolutePositionWS(root);
    float2 p=float2(rootAbs.x,-rootAbs.z);
    float kind=floor(input.uv0.x+.5), t=input.uv0.y;
    float fade=input.color.g*32.;
    float d=length(root.xz);
    float alive=saturate((fade-d)/(fade*.22+.4));
    // No blade where the page under its root is painted as drive, walk or bare soil.
    if(alive>0. && kind!=3.) alive*=step(.3,Grass9Green(Grass9Page(p)));
    float3 offset=input.positionOS-rootOS;
    float2 side=input.uv2;
    // Fewer blades far off, each a little wider, so the ground stays covered.
    float wide=1.+min(max(0.,d-2.5)*.3,3.);
    // Clumps about half a metre across, on a slower swell: not one even nap.
    float tall=.45+1.05*smoothstep(.25,.75,Grass9Noise(p*1.9+3.))+.45*(Grass9Noise(p*.4)-.5);
    offset*=float3(1,tall,1)*alive;
    offset.xz+=side*wide*saturate(alive*2.);

    // Object axes in the world, to turn world pushes back into the mesh's own space.
    float3 ax=float3(M._m00,M._m10,M._m20), az=float3(M._m02,M._m12,M._m22);
    float2 inv=float2(1./max(dot(ax.xz,ax.xz),1e-4),1./max(dot(az.xz,az.xz),1e-4));
    float high=offset.y*length(float3(M._m01,M._m11,M._m21));
    float2 push=0; float squash=1.;
    // Wind: a slow travelling gust and each blade's own flutter.
    float2 wind=_Grass9Wind.xy;
    float speed=length(wind);
    float2 dir=speed>.01?wind/speed:float2(1,0);
    float2 pw=rootAbs.xz;
    float time=timeParameters.x;
    float roll=Grass9Noise((pw-dir*time*(1.2+speed*.5))*.45);
    float flutter=sin(time*(2.6+input.color.r*2.2)+input.color.r*39.+dot(pw,dir)*1.7);
    float bend=(.05+.09*speed*(.35+_Grass9Wind.z))*(roll*1.6-.35)+flutter*(.03+.012*speed);
    push+=dir*bend*high*t*(kind==2.?1.5:1.1);
    // The walker's feet part it.
    float2 away=pw-_Grass9Feet.xz;
    float near=saturate(1.-length(away)/max(_Grass9Feet.w,.01))*step(abs(rootAbs.y-_Grass9Feet.y),.7);
    if(near>0.){
        push+=normalize(away+1e-4)*near*high*1.3*t;
        squash*=1.-.55*near;
    }
    if(_Grass9CarSize.w>.5 && abs(rootAbs.y-_Grass9CarSize.z)<1.2){
        float2 q=pw-_Grass9Car.xy, f=_Grass9Car.zw, r=float2(f.y,-f.x);
        float2 local=float2(dot(q,r),dot(q,f));
        float2 out2=abs(local)-float2(_Grass9CarSize.y,_Grass9CarSize.x);
        float under=1.-saturate(max(out2.x,out2.y)/.3+.5);
        if(under>0.){
            squash*=1.-.8*under;
            push+=(r*(local.x>0.?1.:-1.))*under*high*.7*t;
        }
    }
    offset.x+=dot(push,ax.xz)*inv.x;
    offset.z+=dot(push,az.xz)*inv.y;
    offset.y*=squash*(1.-.25*saturate(length(push)/max(high,.01)));
    input.positionOS=rootOS+offset;
    // For the colour: how far this blade has gone over to the ground's own colour.
    input.color.g=saturate((d-fade*.62)/(fade*.38));
    input.color.a=Grass9Noise(p*.19+41.);
    return input;
}

void Grass9Apply(FragInputs input, float3 V, inout SurfaceData surfaceData){
    float3 world=GetAbsolutePositionWS(input.positionRWS);
    float2 p=float2(world.x,-world.z);
    float kind=floor(input.texCoord0.x+.5), t=saturate(input.texCoord0.y);
    float rand=input.color.r, far=input.color.g, dry=input.color.b, clump=input.color.a;
    float wet=saturate((1.-_YardWet.r)*3.);
    float3 tint=Grass9Page(p);
    float green=Grass9Green(tint);
    float3 turf=Grass9Turf(tint,p);
    float lum=dot(turf,float3(.25,.6,.15));
    // Dark down among the stems, lighter and a little yellow at the tip.
    float3 blade=turf*lerp(float3(.34,.45,.4),float3(2.3,2.12,1.4),t);
    blade*=lerp(float3(.66,.86,.8),float3(1.42,1.18,.76),rand);
    float3 straw=lum*float3(1.9,1.45,.72)*(.8+.45*rand);
    float dead=step(1.-dry,frac(rand*7.31));
    if(kind==2.){
        // Meadow: tan stands and green ones.
        float tan_=smoothstep(.34,.62,clump+(rand-.5)*.35);
        blade=lerp(blade,straw*lerp(.6,1.25,t),tan_*.85);
    }else if(kind==3.) blade=lerp(turf*.7,lum*float3(1.5,1.2,.65),dead)*lerp(.6,1.3,t);
    if(kind!=3.) blade=lerp(blade,straw*lerp(.7,1.15,t),dead);
    float3 albedo=lerp(blade,turf*(.96+.08*rand),far*(kind==2.?.7:1.));
    if(kind>3.5) albedo=turf*float3(.82,1.08,.85)*(.8+.45*rand)*lerp(.75,1.2,t);
    if(kind!=3.) albedo=lerp(tint,albedo,max(green,.4));
    // Light through the blade when the sun is beyond it. It is still the sun's light: none in shadow or at night.
    float3 sun=_ValleySun.xyz;
    float back=pow(saturate(dot(-V,sun)),3.)*saturate(t*1.3)*(1.-far)*saturate(sun.y*8.);
    albedo*=1.+back*float3(.9,.95,.2);

    // Mesh normals lean from straight up; keep the upper side whichever face is seen.
    float3 n=input.tangentToWorld[2];
    if(n.y<0.) n=-n;
    // The clump is sheared to the slope: its floor gives the lawn's own normal. By lamp and headlight,
    // which come in low, blades take that normal almost whole; otherwise half of them go black.
    float4x4 M=GetObjectToWorldMatrix();
    float3 slope=normalize(cross(float3(M._m02,M._m12,M._m22),float3(M._m00,M._m10,M._m20)));
    float lamps=1.-saturate(sun.y*8.);
    n=normalize(lerp(n,slope,max(.35+.6*far,.88*lamps)));
    n=normalize(lerp(n,sun,back*.45));
    float occlusion=lerp(lerp(.42,.75,far),1.,saturate(t*1.3));
    surfaceData.baseColor=max(albedo,0.);
    surfaceData.normalWS=n;
    surfaceData.geomNormalWS=n;
    surfaceData.perceptualSmoothness=lerp(.1,.34,wet);
    surfaceData.ambientOcclusion=occlusion;
    surfaceData.specularOcclusion=occlusion*occlusion*.2;
    surfaceData.metallic=0;
}

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData)
{
    Grass9StockSurface(input,V,posInput,surfaceData,builtinData);
#if (SHADERPASS == SHADERPASS_FORWARD)
    Grass9Apply(input,V,surfaceData);
#else
    surfaceData.perceptualSmoothness=.1;
#endif
    ValleyBounceApply(input,surfaceData,builtinData);
}
