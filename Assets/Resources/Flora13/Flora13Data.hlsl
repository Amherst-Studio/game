#ifndef PLANT_LIT_INCLUDED
#define PLANT_LIT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _PlantWind, _AmherstLeafCut;
float _DisableNearFade, _TreeSway;
// _Tree of the material: 0 sways as _Flora says, 1 a Trees18 tree (leaves and wood), -1 a tree that lies on the ground (stays still).

// A gentle sway without any branch data in the models: everything follows from the place in the tree.
//   trunk   the whole tree leans with the wind, more with height, each tree in its own time
//   boughs  parts far from the trunk rise and fall in slow waves
//   leaves  a small flutter on top
// Wood and leaves of the trees (_Flora, _Tree) share the first two, so no leaf leaves its branch, and shadows and
// depth use the same function. A tree that has been knocked over (_Tree -1) stands still.
void PlantPosition_float(float3 positionOS, float leaf, out float3 result)
{
    float3 world = TransformObjectToWorld(positionOS);
    if (_TreeSway > 0 && _Tree > -.5)
    {
        float3 root = TransformObjectToWorld(float3(0,0,0)), off = world - root;
        float height = max(0, off.y), wind = min(length(_PlantWind.xy), 4.), t = _Time.y;
        float2 dir = _PlantWind.xy / max(length(_PlantWind.xy), .01);
        float3 move = 0;
        if (_Flora > .5 || _Tree > .5)
        {
            float own = dot(root.xz, float2(.31,.23));
            float lean = wind * (.006 + .008 * _PlantWind.z) * height * height / (height + 12.);
            move.xz = lean * (dir * (.4 + .6 * sin(t * 1.1 + own)) + float2(-dir.y,dir.x) * .35 * sin(t * .83 + own * 1.7));
            float bough = wind * (.004 + .005 * _PlantWind.z) * length(off.xz) * saturate(height * .5);
            float wave = t * 1.9 + own * 2. + dot(off, float3(.9,.55,.8));
            move.y += bough * sin(wave);
            move.xz += dir * bough * .5 * sin(wave * .73 + 1.);
        }
        float flutter = wind * (.004 + .006 * _PlantWind.z) * saturate(height) * leaf;
        move.xz += dir * flutter * sin(t * 4.7 + dot(world, float3(2.1,1.3,1.7)));
        world += move * _TreeSway;
    }
    result = TransformWorldToObject(world);
}

// The forest materials use band.w for ridge, hardwood, birch and evergreen.
float3 Woods156Bark(float3 rgb, float depth)
{
    // The broadleaf map averages .143, .108, .083 linear. Preserve the grain and lift cooler shade.
    float gray = dot(rgb,float3(.22,.71,.07));
    float3 bark = lerp(gray * float3(1.12,1.,.85),rgb,.14);
    return lerp(bark * .56, (.36 * gray).xxx * float3(.94,1.,.92), depth);
}

void PlantSurface_float(float3 world, float3 normalWS, float3 tangentWS, float3 bitangentWS,
    float4 uv, float4 data, UnityTexture2D atlas, UnityTexture2D bump, float4 tint,
    float scale, float gloss, float cutoff, float transmission, float flora,
    float4 ceiling, float4 band, float lift,
    out float3 albedo, out float3 n, out float smoothness, out float alpha,
    out float threshold, out float3 through, out float3 specular)
{
    float4 texel = SAMPLE_TEXTURE2D(atlas.tex, atlas.samplerstate, uv.xy) * tint;
    albedo = texel.rgb;
    alpha = texel.a;
    threshold = cutoff;
    smoothness = gloss * saturate(ceiling.z);
    n = SafeNormalize(normalWS);
    through = 0;
    // Rough cards and bark mirror only a share of the sky (ceiling.z). URP Lit has no such factor, but the reflected sky is
    // reflectivity (the Specular colour) at the front and smoothness + reflectivity at a slant, so the share goes into both.
    // The same inputs also feed the direct highlight of sun and lamps, so that is cut too (the old shader kept it).
    // Adding the sun part back changed the mean brightness by under 1 % at 10:00 and 16:00, and where it showed it paled the
    // sunlit rim of a yellow crown. So it stays out.
    specular = .04 * saturate(ceiling.z);
    float3 p = world - GetCameraPositionWS();
    float4 screen = ComputeScreenPos(TransformWorldToHClip(world));
    float noise = InterleavedGradientNoise(floor(screen.xy / max(screen.w,.0001) * _ScreenParams.xy), 0);
    // As in Unity's SpeedTree shaders: the leaves' own relief and the crown's depth from the vertex colour.
    // Shrub materials opt in. The same root seeds every level of a plant.
    if (lift > .5)
    {
        float2 root145 = TransformObjectToWorld(float3(0,0,0)).xz;
        float seed145 = frac(dot(root145,float2(.75487767,.56984029)));
        // Vary brightness in linear light. A few crowns lean toward yellow.
        float warm147 = frac(dot(root145,float2(.317,.823))) - .5;
        albedo *= lerp(.74,1.26,seed145) * float3(1.+.11*warm147,1.,1.-.13*warm147);
    }
    float3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(bump.tex,bump.samplerstate,uv.xy),scale);
    n = SafeNormalize(tangentWS * ts.x + bitangentWS * ts.y + n * ts.z);
    albedo *= lerp(1., data.r, .6);
    if (band.w > .5 && band.w < 1.5)
    {
        // Only the brown, low-green parts of the ridge atlas carry bark.
        float stem = smoothstep(.92,1.12,texel.r / max(.001,texel.g));
        albedo = lerp(albedo * .72,Woods156Bark(albedo,1.),stem);
    }
    else if (band.w > 1.5)
        albedo *= lerp(1.,.72,smoothstep(16.,94.,length(p)));
#if !defined(SHADERGRAPH_PREVIEW) && (SHADERPASS != SHADERPASS_SHADOWCASTER) && (SHADERPASS != SHADERPASS_META)
    if (_DisableNearFade < .5)
    {
        float keep = smoothstep(1.2,1.5,length(p));
        if (_AmherstLeafCut.w > .5)
        {
            float3 to = _AmherstLeafCut.xyz - GetCameraPositionWS();
            float along = dot(p,to) / max(dot(to,to),.01);
            if (along > 0. && along < .93) keep = min(keep,smoothstep(.6,.95,length(p-to*along)));
        }
        if (keep <= noise) alpha = 0;
    }
    // Light through the leaves, as Unity's SpeedTree shader has it: strongest looking towards the sun, and a share of the
    // light from all round, so the shaded side of a crown is not black. Never bake it as emission.
    if (transmission > 0)
    {
        Light sun = GetMainLight(TransformWorldToShadowCoord(world));
        float3 inside = transmission * albedo;
        float towards = D_GGX(saturate(dot(sun.direction,SafeNormalize(p))), .7 - gloss * .5);
        through = inside * (sun.color * towards * sun.shadowAttenuation * sun.distanceAttenuation + .25 * SampleSH(n));
    }
#endif
}

// The wood of the Trees18 trees (WoodLit.shadergraph, which moves with PlantPosition above): the picture of URP's Lit with a
// base map and a normal map, never dissolved near the lens. The arguments are those of PlantSurface, so that both graphs
// have the same node; only the textures, the scale and the gloss are used.
void WoodSurface_float(float3 world, float3 normalWS, float3 tangentWS, float3 bitangentWS,
    float4 uv, float4 data, UnityTexture2D atlas, UnityTexture2D bump, float4 tint,
    float scale, float gloss, float cutoff, float transmission, float flora,
    float4 ceiling, float4 band, float lift,
    out float3 albedo, out float3 n, out float smoothness, out float alpha,
    out float threshold, out float3 through, out float3 specular)
{
    // Both meshes sample the same grain where they overlap, even on a slope.
    bool root = uv.x < -1.;
    float3 up = SafeNormalize(normalWS);
    float3 origin = TransformObjectToWorld(float3(0,0,0));
    float width = max(.01,length(TransformObjectToWorldDir(float3(1,0,0),false)));
    float foot = root ? 1. : (band.x > 0. ? 1. - smoothstep(.38,.78,(world.y-origin.y)/width) : 0.);
    float3 q = float3(world.x-origin.x,world.y,world.z-origin.z) / width;
    float3 axis = float3(.8,0,.6), rise = float3(-.36,.8,.48);
    float2 grain = float2(dot(q,axis),dot(q,rise))*band.x;
    float2 coord = root ? grain : uv.xy;
    albedo = (SAMPLE_TEXTURE2D(atlas.tex, atlas.samplerstate, coord) * tint).rgb;
    float3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(bump.tex,bump.samplerstate,coord),scale);
    n = SafeNormalize(tangentWS * ts.x + bitangentWS * ts.y + up * ts.z);
    if (foot > 0.)
    {
        if (!root)
        {
            albedo = lerp(albedo,(SAMPLE_TEXTURE2D(atlas.tex,atlas.samplerstate,grain)*tint).rgb,foot);
            ts = UnpackNormalScale(SAMPLE_TEXTURE2D(bump.tex,bump.samplerstate,grain),scale);
        }
        float3 relief = axis*ts.x + rise*ts.y;
        n = SafeNormalize(lerp(n,up*ts.z + relief - up*dot(up,relief),foot));
    }
    if (band.w > 1.5)
    {
        float depth = smoothstep(16.,94.,distance(world,GetCameraPositionWS()));
        float gain = band.w < 2.5 ? 1. : band.w < 3.5 ? 1.85 : 1.62;
        albedo = Woods156Bark(albedo,depth) * gain;
        specular = lerp(.018,.009,depth);
    }
    else specular = .04;
    if (root)
    {
        float2 p = world.xz*19.;
        float flecks = sin(p.x+sin(p.y*2.3)) + cos(p.y*1.7+sin(p.x*3.1)) + .55*sin(dot(p,float2(4.3,5.6)));
        float moss = smoothstep(.58,.91,up.y)*smoothstep(.9,1.85,flecks)*smoothstep(.22,.46,uv.y);
        albedo = lerp(albedo,albedo*float3(.61,1.22,.43),moss);
    }
    smoothness = gloss;
    alpha = 1;
    threshold = 0;
    through = 0;
}
#endif
