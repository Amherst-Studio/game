#ifndef PATCH18_INCLUDED
#define PATCH18_INCLUDED
// One tuft or small plant of a patch, looked up by its instance number (Grass18.cs, Under18.cs).
// Why a custom function: Shader Graph has the Instance ID node but no node that reads a buffer. This is the way
// Unity documents for Graphics.RenderMeshPrimitives, whose instances have no matrix of their own.
// Reading a buffer in the vertex stage needs shader model 4.5. Unity ignores pragmas in a file that is only #included,
// so the file named in the graph's custom function must say it: see the first line of Grass18.hlsl.
#include "Assets/Resources/GroundLayers/Grass9Turf.hlsl"

struct Tuft18
{
    float4 place;    // world position of the root, turn about the vertical in radians
    float4 shape;    // rise of the ground per metre along world x and z, height, own random number 0..1
};
StructuredBuffer<Tuft18> _Tufts18;
float4 _Range18;     // first tuft of this draw, how many this kind has in the patch, grown 0..1, reach in metres
float4 _Plants18;    // share of the plants kept by the plants setting, share of the reach where all of them stand

float4 _Grass9Feet;    // world position of the walker's feet, reach
float4 _Grass9Car;     // world x, z of the car, its forward x, z
float4 _Grass9CarSize; // half length, half width, ground height, on
float4 _PlantWind;     // world x, z, gust
float4 _PatchFlow18;   // ripple displacement in world x, z metres and active seconds
float4 _ValleySun;     // sun direction, hour (Valley)

// The share of the plants still standing at a distance, x = distance / reach. Plants18.Keep in Grass18.cs is the same curve.
float Keep18(float x)
{
    return x<.2?1.:x<.43?lerp(1.,.5,(x-.2)/.23):x<.714?lerp(.5,.2,(x-.43)/.284):lerp(.2,0.,saturate((x-.714)/.286));
}
Tuft18 Read18(float instance){ return _Tufts18[(uint)(_Range18.x+instance+.5)]; }
// The tufts lie in random order. The last of those still drawn are sunk into the ground, so none ever pops.
float Alive18(float instance,float d)
{
    float rank=(instance+.5)/max(_Range18.y,1.);
    float x=d/max(_Range18.w,.1);
    float keep=Keep18(max(0.,x-_Plants18.y)/(1.-_Plants18.y))*_Plants18.x;
    return saturate((keep*1.12-rank)/.12)*_Range18.z;
}
// Unity's own sense of turning about the vertical.
float2 Turn18(float2 v,float a){ float s,c; sincos(a,s,c); return float2(c*v.x+s*v.y,c*v.y-s*v.x); }

// How far wind, feet and the car push a point sideways, and how far they press it down.
// high: metres above its root, t: 0 root .. 1 tip, own: random number, give: how easily it bends.
void Bend18(float3 root,float high,float t,float own,float give,out float2 push,out float squash)
{
    push=0; squash=1.;
    float2 wind=_PlantWind.xy, pw=root.xz;
    float speed=length(wind);
    // Continuous through calm without normalizing a zero vector.
    float2 drift=wind/max(speed,1.);
    float roll=Grass9Noise((pw-_PatchFlow18.xy)*.45);
    // Keep phase local to the blade. Projecting world position onto a changing
    // wind direction made distant fields flicker every time the wind turned.
    float flutter=sin(_PatchFlow18.z*(.9+own*.68)+own*39.);
    float bend=(.05+.09*speed*(.35+_PlantWind.z))*(roll*1.6-.35)+flutter*(.03+.012*speed);
    push+=drift*bend*high*t*give;
    float2 away=pw-_Grass9Feet.xz;
    float near=saturate(1.-length(away)/max(_Grass9Feet.w,.01))*step(abs(root.y-_Grass9Feet.y),.7);
    if(near>0.)
    {
        push+=normalize(away+1e-4)*near*high*1.3*t;
        squash*=1.-.55*near;
    }
    if(_Grass9CarSize.w>.5 && abs(root.y-_Grass9CarSize.z)<1.2)
    {
        float2 q=pw-_Grass9Car.xy, f=_Grass9Car.zw, r=float2(f.y,-f.x);
        float2 at=float2(dot(q,r),dot(q,f));
        float2 beyond=abs(at)-float2(_Grass9CarSize.y,_Grass9CarSize.x);
        float under=1.-saturate(max(beyond.x,beyond.y)/.3+.5);
        if(under>0.)
        {
            squash*=1.-.8*under;
            push+=(r*(at.x>0.?1.:-1.))*under*high*.7*t;
        }
    }
    squash*=1.-.25*saturate(length(push)/max(high,.01));
}
#endif
