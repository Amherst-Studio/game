// Nearly every surface in town: base, mask, normal, detail and emission maps, cut-out, leaf or transparent.
// The passes are in Bounce/TownUrp.hlsl.
Shader "Amherst/TownLit"
{
    Properties
    {
        [MainColor] _BaseColor("Base colour", Color) = (1,1,1,1)
        [MainTexture] _BaseColorMap("Base colour map", 2D) = "white" {}
        _Metallic("Metallic", Range(0, 1)) = 0
        _Smoothness("Smoothness", Range(0, 1)) = 0.5
        _MaskMap("Mask map: metallic, occlusion, detail, smoothness", 2D) = "white" {}
        _MetallicRemapMin("Metallic from", Float) = 0
        _MetallicRemapMax("Metallic to", Float) = 1
        _SmoothnessRemapMin("Smoothness from", Float) = 0
        _SmoothnessRemapMax("Smoothness to", Float) = 1
        _AORemapMin("Occlusion from", Float) = 0
        _AORemapMax("Occlusion to", Float) = 1
        [Normal] _NormalMap("Normal map", 2D) = "bump" {}
        _NormalScale("Normal scale", Range(0, 8)) = 1
        _DetailMap("Detail map: value, normal y, smoothness, normal x", 2D) = "linearGrey" {}
        _DetailAlbedoScale("Detail colour", Range(0, 2)) = 1
        _DetailNormalScale("Detail normal", Range(0, 2)) = 1
        _DetailSmoothnessScale("Detail smoothness", Range(0, 2)) = 1
        [Enum(UV0, 0, UV1, 1)] _UVDetail("UV set for detail", Float) = 0
        [HideInInspector] _UVDetailsMappingMask("UV set for detail, as a mask", Vector) = (1, 0, 0, 0)
        _LinkDetailsWithBase("Detail tiles with the base map", Float) = 1
        [HDR] _EmissiveColor("Emission (nits)", Color) = (0, 0, 0)
        _EmissiveColorMap("Emission map", 2D) = "white" {}
        _EmissiveExposureWeight("Emission follows exposure", Range(0, 1)) = 1
        _AlphaCutoffEnable("Alpha test", Float) = 0
        _AlphaCutoff("Alpha cutoff", Range(0, 1)) = 0.5
        _MaterialID("Material type (5: leaf)", Int) = 1
        _TransmissionMask("Sunlight let through", Range(0, 1)) = 1
        _Thickness("Thickness", Float) = 1
        _DoubleSidedEnable("Double sided", Float) = 0
        [HideInInspector] _DoubleSidedConstants("Normal of the back side", Vector) = (1, 1, -1, 0)
        _SurfaceType("Transparent", Float) = 0
        [HideInInspector] _SrcBlend("Source", Float) = 1
        [HideInInspector] _DstBlend("Destination", Float) = 0
        [HideInInspector] _AlphaSrcBlend("Alpha source", Float) = 1
        [HideInInspector] _AlphaDstBlend("Alpha destination", Float) = 0
        [HideInInspector] _ZWrite("Depth write", Float) = 1
        [HideInInspector] _CullMode("Cull", Float) = 2
        [HideInInspector] _CullModeForward("Cull, set together with the other", Float) = 2
        // Still set or read by the game's scripts, without effect here.
        [HideInInspector] _EnableBlendModePreserveSpecularLighting("Unused", Float) = 1
        [HideInInspector] _ReceivesSSR("Unused", Float) = 1
        [HideInInspector] _StencilRefDepth("Unused", Int) = 0
        [HideInInspector] _StencilRefGBuffer("Unused", Int) = 2
        [HideInInspector] _StencilRefMV("Unused", Int) = 32
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #define SURF_LIT 1
        ENDHLSL
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }
            Cull [_CullMode]
            Blend [_SrcBlend] [_DstBlend], [_AlphaSrcBlend] [_AlphaDstBlend]
            ZWrite [_ZWrite]
            HLSLPROGRAM
            #define TOWN_FORWARD 1
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Assets/Resources/Bounce/TownForward.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull [_CullMode]
            ColorMask 0
            HLSLPROGRAM
            #define TOWN_SHADOW 1
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include_with_pragmas "Assets/Resources/Bounce/TownUrp.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull [_CullMode]
            ColorMask R
            HLSLPROGRAM
            #define TOWN_DEPTH 1
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Assets/Resources/Bounce/TownUrp.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull [_CullMode]
            HLSLPROGRAM
            #define TOWN_NORMAL 1
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Assets/Resources/Bounce/TownUrp.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode"="MotionVectors" }
            Cull [_CullMode]
            ColorMask RG
            HLSLPROGRAM
            #define TOWN_MOTION 1
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Assets/Resources/Bounce/TownUrp.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Meta"
            Tags { "LightMode"="Meta" }
            Cull Off
            HLSLPROGRAM
            #define TOWN_META 1
            #include_with_pragmas "Assets/Resources/Bounce/TownUrp.hlsl"
            ENDHLSL
        }
    }
}
