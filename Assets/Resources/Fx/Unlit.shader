// Plain unlit colour with a texture and vertex colour, for signs, sparks and rain. Keeps the property names the game sets.
Shader "Amherst/Fx/Unlit" {
    Properties {
        [HDR]_UnlitColor("Colour",Color)=(1,1,1,1) _UnlitColorMap("Texture",2D)="white"{}
        [HDR]_EmissiveColor("Added light",Color)=(0,0,0,1)
        _AlphaCutoff("Cutoff",Range(0,1))=.5 _AlphaCutoffEnable("Cut out",Float)=0 _SurfaceType("Transparent",Float)=0 _BlendMode("Blend",Float)=0
        [Enum(UnityEngine.Rendering.BlendMode)]_SrcBlend("Src",Float)=1 [Enum(UnityEngine.Rendering.BlendMode)]_DstBlend("Dst",Float)=0
        _ZWrite("Depth",Float)=1 [Enum(UnityEngine.Rendering.CullMode)]_CullMode("Cull",Float)=2
    }
    SubShader {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass {
            Name "Unlit" Tags{"LightMode"="UniversalForwardOnly"} Blend[_SrcBlend][_DstBlend] ZWrite[_ZWrite] Cull[_CullMode]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_UnlitColorMap);SAMPLER(sampler_UnlitColorMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _UnlitColor,_UnlitColorMap_ST,_EmissiveColor;float _AlphaCutoff,_AlphaCutoffEnable,_SurfaceType,_BlendMode;
            CBUFFER_END
            struct In{float3 at:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Mid{float4 at:SV_POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            Mid Vert(In i){Mid o;UNITY_SETUP_INSTANCE_ID(i);UNITY_TRANSFER_INSTANCE_ID(i,o);o.at=TransformObjectToHClip(i.at);o.uv=TRANSFORM_TEX(i.uv,_UnlitColorMap);return o;}
            float4 Frag(Mid i):SV_Target{
                float4 c=SAMPLE_TEXTURE2D(_UnlitColorMap,sampler_UnlitColorMap,i.uv)*_UnlitColor;
                if(_AlphaCutoffEnable>.5)clip(c.a-_AlphaCutoff);
                c.rgb+=_EmissiveColor.rgb;
                if(_SurfaceType<.5)c.a=1;else c.rgb*=c.a;     // both blend modes take colour already times alpha
                return c;
            }
            ENDHLSL
        }
    }
}
