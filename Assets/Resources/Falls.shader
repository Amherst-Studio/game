// The falling water at the weir of the Mill River: see Bounce/TownWater.hlsl.
Shader "Amherst/Mill River cascade"
{
    Properties
    {
        [HideInInspector] _Gust("Rain, unused", Float) = 0
        // Set by the game's scripts; light and haze now come from the scene.
        _Grey("Clouds, unused", Float) = 0
        _Mist("Visibility, unused", Float) = 0
        _Evening("Evening, unused", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        HLSLINCLUDE
        #define SURF_FALLS 1
        ENDHLSL
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            Blend One OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #define TOWN_FORWARD 1
            #include_with_pragmas "Assets/Resources/Bounce/TownForward.hlsl"
            ENDHLSL
        }
    }
}
