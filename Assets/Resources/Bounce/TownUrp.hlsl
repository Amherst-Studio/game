// The one pass file of the town's own surface shaders (TownLit, GroundLit, Grass9, Flora13, YardCover, NearLeaf,
// StillWater, Falls) in URP. A shader says what it is (SURF_LIT, SURF_GROUND, SURF_GRASS, SURF_FLORA, SURF_YARD,
// SURF_LEAF, SURF_WATER, SURF_FALLS) and which pass (TOWN_FORWARD, TOWN_SHADOW, TOWN_DEPTH, TOWN_NORMAL, TOWN_META,
// TOWN_MOTION), and includes this with include_with_pragmas. Its surface file fills a TownSurf.
#pragma target 4.5
#pragma multi_compile_instancing
#pragma instancing_options renderinglayer
#pragma vertex TownVertex
#pragma fragment TownFragment
#pragma shader_feature_local _ALPHATEST_ON
#pragma shader_feature_local_fragment _SURFACE_TYPE_TRANSPARENT
#pragma shader_feature_local_fragment _NORMALMAP
#pragma shader_feature_local_fragment _MASKMAP
#pragma shader_feature_local_fragment _DETAIL_MAP
#pragma shader_feature_local_fragment _EMISSIVE_COLOR_MAP
#pragma shader_feature_local_fragment _MATERIAL_FEATURE_TRANSMISSION

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#if defined(TOWN_MOTION)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"
#endif

struct TownMesh {
    float3 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 tangentOS : TANGENT;
    float2 uv0 : TEXCOORD0;
    float2 uv1 : TEXCOORD1;
    float2 uv2 : TEXCOORD2;
#if defined(TOWN_MOTION)
    float3 positionOld : TEXCOORD4;
#endif
    float4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct TownPixel {
    float4 positionCS : SV_POSITION;
    float3 world : TEXCOORD0;
    float3 normal : TEXCOORD1;
    float4 tangent : TEXCOORD2;
    float4 uv : TEXCOORD3;      // uv0, uv1
    float4 color : COLOR;
#if defined(TOWN_MOTION)
    float4 nowCS : TEXCOORD4;
    float4 oldCS : TEXCOORD5;
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};
struct TownSurf {
    float3 albedo;
    float3 normal;          // world
    float3 emission;        // already in the lighting's own scale (TownNits)
    float alpha, metallic, smoothness;
    float occlusion;        // of all indirect light
    float mirror;           // of the reflected sky only
    float transmission;     // sunlight let through a leaf
};

// The same content in every pass and in every shader of the family that has these properties.
CBUFFER_START(UnityPerMaterial)
#if defined(SURF_WATER) || defined(SURF_FALLS)
    float _Gust;
#else
    float4 _BaseColorMap_ST, _DetailMap_ST, _BaseColor, _EmissiveColor, _DoubleSidedConstants, _UVDetailsMappingMask;
    float _Metallic, _Smoothness, _MetallicRemapMin, _MetallicRemapMax, _SmoothnessRemapMin, _SmoothnessRemapMax;
    float _AORemapMin, _AORemapMax, _NormalScale, _DetailAlbedoScale, _DetailNormalScale, _DetailSmoothnessScale;
    float _LinkDetailsWithBase, _AlphaCutoff, _EmissiveExposureWeight, _DoubleSidedEnable, _TransmissionMask;
    #if defined(SURF_GROUND)
        float4 _GroundCell;   // map origin x, y, has distance page, unused
    #elif defined(SURF_GRASS) || defined(SURF_YARD)
        float4 _YardCell;     // map origin of the ground page
        float4 _YardWet;      // the ground material's own tint
    #elif defined(SURF_FLORA)
        float4 _Flora13Band;  // distance this level comes in, goes out (0: never), and half widths of the two dissolves
        float4 _Flora13Ceil;  // albedo luminance knee and ceiling, share of the sky mirrored, least N.V
        float _Flora13Lift;
    #endif
#endif
CBUFFER_END

// Lamps and the bounce field are still given in nits. _TownNits is how many of them make 1 (light code), 0 or 1: none.
float _TownNits;
float TownNits(){ return _TownNits>0. ? 1./_TownNits : 1.; }

#if !defined(SURF_WATER) && !defined(SURF_FALLS)
TEXTURE2D(_BaseColorMap); SAMPLER(sampler_BaseColorMap);
TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
TEXTURE2D(_EmissiveColorMap); SAMPLER(sampler_EmissiveColorMap);

// The plain surface: base, mask, normal, detail and emission maps as the game's materials use them.
TownSurf TownStock(TownPixel i, bool front) {
    TownSurf s = (TownSurf)0;
    float2 uv = i.uv.xy * _BaseColorMap_ST.xy + _BaseColorMap_ST.zw;
    float4 base = SAMPLE_TEXTURE2D(_BaseColorMap, sampler_BaseColorMap, uv) * _BaseColor;
    #if defined(_ALPHATEST_ON)
        clip(base.a - _AlphaCutoff);
    #endif
    s.albedo = base.rgb;
    s.alpha = 1.;
    #if defined(_SURFACE_TYPE_TRANSPARENT)
        s.alpha = saturate(base.a);
    #endif
    s.metallic = _Metallic;
    s.smoothness = _Smoothness;
    s.occlusion = 1.;
    s.mirror = 1.;
    float detailShare = 1.;
    #if defined(_MASKMAP)
        float4 masks = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv);
        s.metallic = lerp(_MetallicRemapMin, _MetallicRemapMax, masks.r);
        s.occlusion = lerp(_AORemapMin, _AORemapMax, masks.g);
        s.smoothness = lerp(_SmoothnessRemapMin, _SmoothnessRemapMax, masks.a);
        detailShare = masks.b;
    #endif
    float2 tilt = 0.;
    #if defined(_NORMALMAP)
        float3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv), _NormalScale);
        tilt = bump.xy / max(bump.z, .05);
    #endif
    #if defined(_DETAIL_MAP)
        float2 at = (_UVDetailsMappingMask.y > .5 ? i.uv.zw : i.uv.xy) * _DetailMap_ST.xy + _DetailMap_ST.zw;
        if (_LinkDetailsWithBase > 0.) at = at * _BaseColorMap_ST.xy + _BaseColorMap_ST.zw;
        float4 detail = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, at);
        float shade = detail.r * 2. - 1., polish = detail.b * 2. - 1.;
        float speed = saturate(abs(shade) * _DetailAlbedoScale);
        float3 overlay = lerp(sqrt(max(s.albedo, 0.)), shade < 0. ? 0. : 1., speed * speed);
        s.albedo = lerp(s.albedo, saturate(overlay * overlay), detailShare);
        s.smoothness = lerp(s.smoothness, lerp(s.smoothness, polish < 0. ? 0. : 1., saturate(abs(polish) * _DetailSmoothnessScale)), detailShare);
        float3 fine = UnpackNormalAG(detail, _DetailNormalScale);
        tilt += fine.xy / max(fine.z, .05) * detailShare;
    #endif
    float3 ts = float3(tilt, 1.);
    if (!front && _DoubleSidedEnable > .5) ts *= _DoubleSidedConstants.xyz;
    float3 n = SafeNormalize(i.normal), t = i.tangent.xyz;
    s.normal = SafeNormalize(t * ts.x + cross(n, t) * i.tangent.w * ts.y + n * ts.z);
    s.emission = _EmissiveColor.rgb;
    #if defined(_EMISSIVE_COLOR_MAP)
        s.emission *= SAMPLE_TEXTURE2D(_EmissiveColorMap, sampler_EmissiveColorMap, uv).rgb;
    #endif
    #if defined(TOWN_FORWARD)
        s.emission *= lerp(GetInvPreExposureMultiplier(), TownNits(), _EmissiveExposureWeight);
    #else
        s.emission *= TownNits() * _EmissiveExposureWeight;
    #endif
    #if defined(_MATERIAL_FEATURE_TRANSMISSION)
        s.transmission = .3 * _TransmissionMask;
    #endif
    return s;
}
#endif

// Leaf and needle cards that crowd the lens (under 1.5 m), or stand between it and the walking character,
// dissolve in a screen-space dither. Shadows are left alone, so nothing else in the picture changes.
#if defined(SURF_FLORA) || defined(SURF_LEAF)
float4 _AmherstLeafCut; // xyz: the character's chest (world), w: 1 while the walking camera looks at it
void TownLeafCut(TownPixel i) {
    #if !defined(TOWN_SHADOW) && !defined(TOWN_META)
        float3 p = i.world - GetCameraPositionWS();
        float keep = smoothstep(1.2, 1.5, length(p));
        if (_AmherstLeafCut.w > .5) {
            float3 to = _AmherstLeafCut.xyz - GetCameraPositionWS();
            float along = dot(p, to) / max(dot(to, to), .01);
            if (along > 0. && along < .93) keep = min(keep, smoothstep(.6, .95, length(p - to * along)));
        }
        if (keep < 1. && keep <= InterleavedGradientNoise(i.positionCS.xy, 0)) clip(-1.);
    #endif
}
#endif

#include "Assets/Resources/Bounce/ValleyBounce.hlsl"
#if defined(SURF_LIT)
    #include "Assets/Resources/Bounce/TownLitData.hlsl"
#elif defined(SURF_GROUND)
    #include "Assets/Resources/GroundLayers/GroundLayers.hlsl"
#elif defined(SURF_GRASS)
    #include "Assets/Resources/Grass9/Grass9.hlsl"
#elif defined(SURF_FLORA)
    #include "Assets/Resources/Flora13/Flora13Data.hlsl"
#elif defined(SURF_YARD)
    #include "Assets/Resources/Yard/YardCover.hlsl"
#elif defined(SURF_LEAF)
    #include "Assets/Resources/Fx/NearLeafData.hlsl"
#elif defined(SURF_WATER) || defined(SURF_FALLS)
    #include "Assets/Resources/Bounce/TownWater.hlsl"
#endif

float3 _LightDirection, _LightPosition;
TownPixel TownVertex(TownMesh a) {
    TownPixel o = (TownPixel)0;
    UNITY_SETUP_INSTANCE_ID(a);
    UNITY_TRANSFER_INSTANCE_ID(a, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    #if defined(SURF_GRASS) || defined(SURF_FLORA)
        TownBend(a);
    #endif
    o.world = TransformObjectToWorld(a.positionOS);
    #if defined(SURF_WATER) || defined(SURF_FALLS)
        o.normal = float3(0, 1, 0);   // these meshes carry positions and flow only
        o.tangent = float4(1, 0, 0, 1);
    #else
        o.normal = TransformObjectToWorldNormal(a.normalOS);
        o.tangent = float4(TransformObjectToWorldDir(a.tangentOS.xyz), a.tangentOS.w * GetOddNegativeScale());
    #endif
    o.uv = float4(a.uv0, a.uv1);
    o.color = a.color;
    #if defined(TOWN_SHADOW)
        #if _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 toLight = normalize(_LightPosition - o.world);
        #else
            float3 toLight = _LightDirection;
        #endif
        o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world, o.normal, toLight)));
    #elif defined(TOWN_META)
        o.positionCS = MetaVertexPosition(float4(a.positionOS, 1), a.uv1, a.uv2, unity_LightmapST, unity_DynamicLightmapST);
    #else
        o.positionCS = TransformWorldToHClip(o.world);
    #endif
    #if defined(TOWN_MOTION)
        float4 old = float4(unity_MotionVectorsParams.x == 1 ? a.positionOld : a.positionOS, 1);
        o.nowCS = mul(_NonJitteredViewProjMatrix, float4(o.world, 1));
        o.oldCS = mul(_PrevViewProjMatrix, mul(UNITY_PREV_MATRIX_M, old));
    #endif
    return o;
}

#if defined(TOWN_FORWARD)
// URP's own light loop (UniversalFragmentPBR), written out so that the sky's mirror image can be held back on
// rough ground, grass and leaves, sunlight can pass through leaves, and shade goes on beyond the shadow maps.
float3 TownLight(InputData inputData, TownSurf s, bool transparent) {
    SurfaceData surface = (SurfaceData)0;
    surface.albedo = s.albedo;
    surface.metallic = s.metallic;
    surface.smoothness = s.smoothness;
    surface.occlusion = s.occlusion;
    surface.normalTS = half3(0, 0, 1);
    surface.alpha = 1;
    BRDFData brdf = InitializeBRDFData(surface, false, false);
    half4 shadowMask = CalculateShadowMask(inputData);
    AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(inputData, surface, transparent);
    uint layers = GetMeshRenderingLayer();
    float3 n = inputData.normalWS, v = inputData.viewDirectionWS;

    Light sun = GetMainLight(inputData, shadowMask, ao, true, transparent);
    MixRealtimeAndBakedGI(sun, inputData.normalWS, inputData.bakedGI);
    sun.shadowAttenuation *= TownFarShade(inputData.positionWS, n);

    half rim = Pow4(1. - saturate(dot(n, v)));
    float3 sky = GlossyEnvironmentReflection(reflect(-v, n), inputData.positionWS, brdf.perceptualRoughness, half(1.), inputData.normalizedScreenSpaceUV, true);
    float3 c = (inputData.bakedGI * brdf.diffuse + sky * EnvironmentBRDFSpecular(brdf, rim) * s.mirror) * ao.indirectAmbientOcclusion;

    if (IsMatchingLightLayer(sun, layers)) {
        c += LightingPhysicallyBased(brdf, sun, inputData.normalWS, inputData.viewDirectionWS, true, false);
        c += brdf.diffuse * sun.color * (saturate(-dot(n, sun.direction)) * s.transmission * sun.shadowAttenuation * sun.distanceAttenuation);
    }
    #if defined(_ADDITIONAL_LIGHTS)
        uint pixelLightCount = GetAdditionalLightsCount();
        #if USE_CLUSTER_LIGHT_LOOP
        [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++) {
            CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
            Light moon = GetAdditionalLight(lightIndex, inputData, shadowMask, ao, true, transparent);
            if (IsMatchingLightLayer(moon, layers))
                c += LightingPhysicallyBased(brdf, moon, inputData.normalWS, inputData.viewDirectionWS, true, false);
        }
        #endif
        LIGHT_LOOP_BEGIN(pixelLightCount)
            Light lamp = GetAdditionalLight(lightIndex, inputData, shadowMask, ao, true, transparent);
            if (IsMatchingLightLayer(lamp, layers))
                c += LightingPhysicallyBased(brdf, lamp, inputData.normalWS, inputData.viewDirectionWS, true, false);
        LIGHT_LOOP_END
    #endif
    return c;
}
#endif

#if defined(TOWN_FORWARD) || defined(TOWN_META)
float4 TownFragment(TownPixel i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC
#else
half4 TownFragment(TownPixel i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC
#endif
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outLayers : SV_Target1
#endif
) : SV_Target0 {
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    #ifdef _WRITE_RENDERING_LAYERS
        outLayers = EncodeMeshRenderingLayer();
    #endif
    bool front = IS_FRONT_VFACE(face, true, false);
    #if defined(TOWN_META)
        float3 view = float3(0, 1, 0);
    #else
        float3 view = GetWorldSpaceNormalizeViewDir(i.world);
    #endif
    TownSurf s = TownSurface(i, front, view);
    #if defined(TOWN_SHADOW) || defined(TOWN_DEPTH)
        return 0;
    #elif defined(TOWN_MOTION)
        return half4(CalcNdcMotionVectorFromCsPositions(i.nowCS, i.oldCS), 0, 0);
    #elif defined(TOWN_NORMAL)
        return half4(PackNormalWSToTexture(s.normal), s.smoothness);
    #elif defined(TOWN_META)
        MetaInput meta = (MetaInput)0;
        meta.Albedo = s.albedo * (1. - .5 * s.metallic);
        meta.Emission = s.emission;
        return MetaFragment(meta);
    #else
        bool transparent = false;
        #if defined(_SURFACE_TYPE_TRANSPARENT) || defined(SURF_FALLS)
            transparent = true;
        #endif
        ValleyBounceApply(i.world, s);
        InputData d = (InputData)0;
        d.positionWS = i.world;
        d.positionCS = i.positionCS;
        d.normalWS = s.normal;
        d.viewDirectionWS = view;
        d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
        d.preExposureMultiplier = GetPreExposureMultiplier();
        d.shadowCoord = TransformWorldToShadowCoord(i.world, transparent);
        GIParams gi = (GIParams)0;
        gi.positionWS = d.positionWS;
        gi.normalWS = d.normalWS;
        gi.viewDirWS = d.viewDirectionWS;
        gi.positionSS = i.positionCS.xy;
        gi.isSurfaceTypeTransparent = transparent;
        InitializeBakedGI(gi, d.bakedGI, d.shadowMask);
        float3 c = (TownLight(d, s, transparent) + s.emission) * s.alpha;
        c = BlendDistanceFogColor(c, i.positionCS, float3(unity_FogColor.rgb * s.alpha));   // premultiplied
        return float4(ClampExposed(d.preExposureMultiplier * c), s.alpha);
    #endif
}
