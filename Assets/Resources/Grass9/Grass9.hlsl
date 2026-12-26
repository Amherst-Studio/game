#ifndef BLADE_LIT_INCLUDED
#define BLADE_LIT_INCLUDED
// Grass blades (Grass9.cs): the stock Lit surface, so blades take the same sun, shadow and bounce as the
// ground, with their own vertex movement and colour.
// Mesh: POSITION the blade's centre line, uv2 half the width (x,z), uv1 the root (x,z), uv0 (kind, height 0..1),
// colour (random, fade distance / 32, dryness, unused). kind: 0 mown, 1 verge, 2 field, 3 woods, 4 broad leaf.
#include "Assets/Resources/GroundLayers/Grass9Turf.hlsl"


float4 _Grass9Feet;    // world position of the walker's feet, reach
float4 _Grass9Car;     // world x, z of the car, its forward x, z
float4 _Grass9CarSize; // half length, half width, ground height, on
float4 _PlantWind;    // world x, z, gust
float4 _ValleySun;     // sun direction, hour (Valley)

float3 Grass9Page(float2 p, UnityTexture2D page, float4 cell, float4 wetTint){
    return SAMPLE_TEXTURE2D_LOD(page.tex,sampler_LinearClamp,(p-cell.xy)/144.,1.).rgb*wetTint.rgb;
}
float Grass9Green(float3 tint){
    return smoothstep(1.2,1.55,tint.g/(tint.b+.001))*smoothstep(.77,.92,tint.g/(tint.r+.001));
}

void BladePosition_float(float3 positionOS, float4 uv0, float4 uv1, float4 uv2, float4 data,
    UnityTexture2D page, float4 cell, float4 wetTint, out float3 result)
{
    float4x4 M=GetObjectToWorldMatrix();
    float3 rootOS=float3(uv1.x,0,uv1.y);
    float3 root=mul(M,float4(rootOS,1)).xyz;
    float3 rootAbs=root;
    float2 p=float2(rootAbs.x,-rootAbs.z);
    float kind=floor(uv0.x+.5), t=uv0.y;
    float fade=max(data.g*32.,.01);
    float d=length(root.xz-GetCameraPositionWS().xz);
    float alive=saturate((fade-d)/(fade*.22+.4));
    // No blade where the page under its root is painted as drive, walk or bare soil.
    if(alive>0. && kind!=3.) alive*=step(.3,Grass9Green(Grass9Page(p,page,cell,wetTint)));
    float3 offset=positionOS-rootOS;
    float2 side=uv2.xy;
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
    float2 wind=_PlantWind.xy;
    float speed=length(wind);
    float2 dir=speed>.01?wind/speed:float2(1,0);
    float2 pw=rootAbs.xz;
    float time=_Time.y;
    float roll=Grass9Noise((pw-dir*time*(1.2+speed*.5))*.45);
    float flutter=sin(time*(2.6+data.r*2.2)+data.r*39.+dot(pw,dir)*1.7);
    float bend=(.05+.09*speed*(.35+_PlantWind.z))*(roll*1.6-.35)+flutter*(.03+.012*speed);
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
    result=rootOS+offset;
}

// Recover the two root-dependent values from the original attributes.
void BladeSurface_float(float3 world, float3 normalWS, float4 uv0, float4 uv1, float4 data,
    UnityTexture2D page, float4 cell, float4 wetTint,
    out float3 baseColor, out float3 surfaceNormal, out float gloss, out float ao)
{
    float3 V=GetWorldSpaceNormalizeViewDir(world);
    float2 root=TransformObjectToWorld(float3(uv1.x,0,uv1.y)).xz;
    float fade=max(data.g*32.,.01);
    data.g=saturate((length(root-GetCameraPositionWS().xz)-fade*.62)/(fade*.38));
    data.a=Grass9Noise(float2(root.x,-root.y)*.19+41.);
    float2 p=float2(world.x,-world.z);
    float kind=floor(uv0.x+.5), t=saturate(uv0.y);
    float rand=data.r, far=data.g, dry=data.b, clump=data.a;
    float wet=saturate((1.-wetTint.r)*3.);
    float3 tint=Grass9Page(p,page,cell,wetTint);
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
    float3 n=SafeNormalize(normalWS);
    if(n.y<0.) n=-n;
    // The clump is sheared to the slope: its floor gives the lawn's own normal. By lamp and headlight,
    // which come in low, blades take that normal almost whole; otherwise half of them go black.
    float4x4 M=GetObjectToWorldMatrix();
    float3 slope=normalize(cross(float3(M._m02,M._m12,M._m22),float3(M._m00,M._m10,M._m20)));
    float lamps=1.-saturate(sun.y*8.);
    n=normalize(lerp(n,slope,max(.35+.6*far,.88*lamps)));
    n=normalize(lerp(n,sun,back*.45));
    float occlusion=lerp(lerp(.42,.75,far),1.,saturate(t*1.3));
    baseColor=max(albedo,0.);
    surfaceNormal=n;
    gloss=lerp(.1,.34,wet);
    ao=occlusion;
}
#endif
