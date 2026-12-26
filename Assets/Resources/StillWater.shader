// Pond, river and reservoir: see Bounce/TownWater.hlsl. Opaque in URP, so it takes part in the depth passes.
Shader "Amherst/Puffers"
{
    Properties
    {
        _Gust("Rain", Float) = 0
        // Set by the game's scripts; the sky, sun and haze now come from the scene.
        _SkyLayer("Sky, unused", Cube) = "grey" {}
        _Grey("Clouds, unused", Float) = 0
        _Mist("Visibility, unused", Float) = 0
        _Evening("Evening, unused", Float) = 0
        _SunVector("Sun, unused", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+50" "RenderType"="Opaque" }
        HLSLINCLUDE
        #define SURF_WATER 1
        ENDHLSL
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #define TOWN_FORWARD 1
            #include_with_pragmas "Assets/Resources/Bounce/TownForward.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull Off
            ColorMask 0
            HLSLPROGRAM
            #define TOWN_SHADOW 1
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include_with_pragmas "Assets/Resources/Bounce/TownUrp.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull Off
            ColorMask R
            HLSLPROGRAM
            #define TOWN_DEPTH 1
            #include_with_pragmas "Assets/Resources/Bounce/TownUrp.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #define TOWN_NORMAL 1
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Assets/Resources/Bounce/TownUrp.hlsl"
            ENDHLSL
        }
    }
}
