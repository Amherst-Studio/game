// The large-scale colour of turf, shared by the ground (GroundLayers.hlsl) and the blades (Patch18.hlsl),
// so that the blades and the ground beyond them agree. Needs GroundNoise-like noise of its own.
float Grass9Hash(float2 p){ float3 a=frac(float3(p.xyx)*.1031); a+=dot(a,a.yzx+33.33); return frac((a.x+a.y)*a.z); }
float Grass9Noise(float2 p){
    float2 a=floor(p),b=frac(p); b=b*b*(3.-2.*b);
    return lerp(lerp(Grass9Hash(a),Grass9Hash(a+float2(1,0)),b.x),lerp(Grass9Hash(a+float2(0,1)),Grass9Hash(a+1),b.x),b.y);
}
// tint: the baked page colour; p: map metres.
float3 Grass9Turf(float3 tint,float2 p){
    float3 turf=lerp(tint,dot(tint,float3(.25,.6,.15)).xxx,.14);
    // Gentle drier and damper places, not blotches.
    float damp=smoothstep(.25,.75,Grass9Noise(p*.085+17.)*.6+Grass9Noise(p*.37)*.4);
    turf*=lerp(float3(1.06,1.,.88),float3(.93,.98,.97),damp);
    turf*=.95+.1*Grass9Noise(p*1.3);
    // Small stands a metre or two across: darker clover, and thatch going tan.
    turf*=lerp(float3(1.,1.,1.),float3(.76,.9,.8),smoothstep(.56,.76,Grass9Noise(p*.8+5.)));
    turf*=lerp(float3(1.,1.,1.),float3(1.2,1.08,.78),smoothstep(.55,.78,Grass9Noise(p*.34+31.)));
    return turf;
}
