Shader "Hidden/Amherst/Zoom132"
{
    Properties { _Zoom132Strength ("Zoom strength", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Zoom132"
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Zoom132
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Zoom132Strength;
            CBUFFER_END

            half4 Zoom132(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                // Symmetric samples keep the focus still in both directions.
                // At full strength a point at the edge of a 3440 picture is drawn out by about 80 pixels,
                // what a half-open shutter would show of this climb.
                float2 stepUV = (uv - 0.5) * (0.02 * _Zoom132Strength);
                // Half a step of dither joins the samples into one streak.
                float shift = InterleavedGradientNoise(input.positionCS.xy, 0) - 0.5;
                half4 center = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0);
                half3 color = center.rgb * 7.0h;
                [unroll] for (int i = 1; i <= 6; ++i)
                {
                    float2 delta = stepUV * (i + shift);
                    half3 a = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv - delta, 0).rgb;
                    half3 b = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + delta, 0).rgb;
                    color += (a + b) * (7 - i);
                }
                return half4(color / 49.0h, center.a);
            }
            ENDHLSL
        }
    }
}
