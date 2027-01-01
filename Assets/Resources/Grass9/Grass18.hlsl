// For the buffer in Patch18.hlsl. The graph includes this file with its pragmas.
#pragma target 4.5
#ifndef GRASS18_INCLUDED
#define GRASS18_INCLUDED
// Grass blades of Grass18.cs: the original blade shapes and colours, with each tuft's place read from the patch's buffer.
// A blade is so small that its colour is worked out at its three to five points and not again in every pixel.
// Mesh: POSITION the blade's centre line, uv0 (kind, height 0..1), uv1 the root (x,z), uv2 half the width (x,z),
// colour (random, close blade, dryness, unused). kind: 0 mown, 1 verge, 2 field, 3 woods, 4 broad leaf.
#include "Assets/Resources/Grass9/Patch18.hlsl"

// Map center, squared radius. Covers the nearest lawn without rebuilding patches.
int _Park100Count;
float4 _Park100Clear[7];

float3 Page18(float2 p, UnityTexture2D page, float4 cell, float4 wetTint){
    return SAMPLE_TEXTURE2D_LOD(page.tex,sampler_LinearClamp,(p-cell.xy)/144.,1.).rgb*wetTint.rgb;
}
float Green18(float3 tint){
    return smoothstep(1.2,1.55,tint.g/(tint.b+.001))*smoothstep(.77,.92,tint.g/(tint.r+.001));
}

void GrassVertex18_float(float3 positionOS, float3 normalOS, float4 uv0, float4 uv1, float4 uv2, float4 data, float instance,
    UnityTexture2D page, float4 cell, float4 wetTint,
    out float3 position, out float3 normal, out float4 colour)
{
    Tuft18 tuft=Read18(instance);
    float2 slope=tuft.shape.xy;
    float turn=tuft.place.w, seed=tuft.shape.w;
    float kind=floor(uv0.x+.5), t=saturate(uv0.y);
    float woods=kind==3.?saturate(_Plants18.w):0.;
    float group=woods*_Plants18.z;
    // Pull the three fans together and offset their common center inside the square.
    float2 foot=Turn18(lerp(uv1.xy,uv1.xy*.39+float2(.077,0),group),turn);
    float3 root=tuft.place.xyz+float3(foot.x,dot(slope,foot),foot.y);
    float2 p=float2(root.x,-root.z);
    float rand=frac(data.r+seed), dry=data.b;
    float3 cam=GetCameraPositionWS();
    float d=length(root.xz-cam.xz), x=d/max(_Range18.w,.1);
    // One distance for the whole tuft, the same that Grass18.cs counts with.
    float alive=Alive18(instance,length(tuft.place.xz-cam.xz));
    // Extra fans disappear before the cheaper lawn mesh takes over.
    if(kind==0. && data.g>.5) alive*=1.-smoothstep(7.,12.,d);
    // All fans share one fixed clearing mask, independent of camera and wind.
    float stand=0.;
    if(group>0.){
        stand=Grass9Noise(tuft.place.xz*.77+23.);
        // Tall roadside stands already have clearings from the ground mask.
        float drift=smoothstep(1.65,3.25,tuft.shape.z);
        alive*=lerp(1.,max(drift,smoothstep(.43,.62,stand+.24*(seed-.5))),group);
    }
    float3 tint=Page18(p,page,cell,wetTint);
    float green=Green18(tint);
    // No blade where the page under its root is painted as drive, walk or bare soil.
    if(kind!=3.) alive*=step(.3,green);

    [loop] for(int lawn=0;lawn<_Park100Count;lawn++){
        float2 delta=p-_Park100Clear[lawn].xy;
        alive*=step(_Park100Clear[lawn].z,dot(delta,delta));
    }

    float3 offset=float3(0,0,0), n=float3(0,1,0);
    colour=float4(tint,1);
    if(alive>0.)
    {
        offset=positionOS-float3(uv1.x,0,uv1.y);
        offset.xz=Turn18(offset.xz,turn);
        float2 side=Turn18(uv2.xy,turn);
        // Fewer blades far off, each wider, and never thinner than about a pixel (1080p, 60 degrees): thinner ones flicker.
        float wide=max(1.+min(max(0.,d-2.5)*.16,3.2),d*.118);
        // Clumps about half a metre across, on a slower swell: not one even nap.
        if(group==0.) stand=Grass9Noise(p*.4);
        float tall=.45+1.05*smoothstep(.25,.75,Grass9Noise(p*1.9+3.))+.45*(stand-.5);
        if(kind==0.){
            float closeLawn=_Plants18.z*(1.-smoothstep(8.,12.,d));
            tall=lerp(tall,clamp(.59+.91*tall,.86,1.84),_Plants18.z)*(1.+.22*closeLawn);
            wide*=lerp(1.+.18*closeLawn,1.667,smoothstep(3.,11.,d));
        }
        offset*=float3(1,tall*tuft.shape.z,1)*alive;
        float2 push; float squash;
        Bend18(root,offset.y,t,rand,kind==2.?1.5:1.1,push,squash);
        offset.y=offset.y*squash+dot(slope,offset.xz);
        offset.xz+=side*wide*saturate(alive*2.)+push;

        // The blade's colour, from the ground's own under its root.
        float clump=Grass9Noise(p*.19+41.);
        float3 turf=Grass9Turf(tint,p);
        float lum=dot(turf,float3(.25,.6,.15));
        // The blades end in the ground's colour: no ring where the last ones stand.
        float far=smoothstep(.35,.92,x);
        // The page already mixes green and dry grass in the ground material's proportions.
        if(kind==0.) turf=lerp(turf,tint,.72+.28*far);
        float3 blade=turf*lerp(.45,1.55,t);
        blade*=lerp(.8,1.2,rand);
        float3 straw=lum*float3(1.35,1.12,.7)*(.8+.45*rand);
        float dead=step(1.-dry,kind==0. ? rand : frac(rand*7.31));
        if(kind==0.){
            blade=turf*lerp(float3(.51,.58,.49),float3(1.23,1.14,1.03),t)*(.89+.22*rand);
        }else if(kind==2.){
            float tan_=smoothstep(.34,.62,clump+(rand-.5)*.35);
            blade=lerp(blade,straw*lerp(.6,1.25,t),tan_*.85);
        }else if(kind==3.){
            blade=lerp(turf*.7,lum*float3(1.5,1.2,.65),dead)*lerp(.6,1.3,t);
            // The page describes dark litter. A live blade reflects more green than its bed.
            float strawMix=smoothstep(.38,.78,clump+.37*(rand-.5));
            float3 reed=lerp(float3(.103,.146,.051),float3(.206,.174,.086),strawMix);
            blade=lerp(blade,reed*wetTint.rgb*lerp(.76,1.24,t)*(.88+.24*rand),woods);
        }
        if(kind!=3.) blade=lerp(blade,straw*lerp(.7,1.15,t),dead);
        // Meadow keeps its own look longer, because it stands above the ground, but it too ends in the ground's colour.
        float melt=far*(kind==2.?lerp(.6,1.,smoothstep(.7,1.,x)):1.);
        float3 albedo=lerp(blade,(kind==3.?tint:turf)*(.96+.08*rand),melt);
        if(kind>3.5) albedo=turf*float3(.82,1.08,.85)*(.8+.45*rand)*lerp(.75,1.2,t);
        if(kind!=3.) albedo=lerp(tint,albedo,max(green,.4));

        // Light through the blade when the sun is beyond it. It is still the sun's light: none in shadow or at night.
        float3 sun=_ValleySun.xyz, V=normalize(cam-root);
        float back=pow(saturate(dot(-V,sun)),3.)*saturate(t*1.3)*(1.-far)*saturate(sun.y*8.);
        albedo*=1.+(kind==0. ? .28 : 1.)*back*float3(.9,.95,.2);

        // Mesh normals lean from straight up. By lamp and headlight, which come in low, blades take the ground's
        // normal almost whole; otherwise half of them go black.
        n=normalOS; n.xz=Turn18(n.xz,turn);
        float3 ground=normalize(float3(-slope.x,1,-slope.y));
        float lamps=1.-saturate(sun.y*8.);
        n=normalize(lerp(n,ground,max(.35+.6*far,.88*lamps)));
        n=normalize(lerp(n,sun,back*.45));
        float rootAO=kind==0. ? .62 : lerp(.42,.73,woods);
        colour=float4(max(albedo,0.),lerp(lerp(rootAO,.75,far),1.,saturate(t*1.3)));
    }
    // The tufts are placed in the world. Going back through the object's own matrix is right whatever Unity puts there.
    position=TransformWorldToObject(root+offset);
    normal=TransformWorldToObjectNormal(n);
}

void GrassSurface18_float(float4 colour, float3 normalWS, float4 wetTint,
    out float3 baseColor, out float3 surfaceNormal, out float gloss, out float ao)
{
    baseColor=colour.rgb;
    surfaceNormal=normalize(normalWS);
    gloss=lerp(.1,.34,saturate((1.-wetTint.r)*3.));
    ao=colour.a;
}
#endif
