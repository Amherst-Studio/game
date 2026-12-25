Shader "Amherst/ShelterPane" {
 Properties {
   _SkyLayer("Sky",Cube)="grey"{}
   _Grey("Clouds",float)=0
   _Evening("Evening",float)=0
 }
 SubShader {
   Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
   Pass {
    Name "ForwardOnly"
    Tags { "LightMode"="ForwardOnly" }
    Blend SrcAlpha OneMinusSrcAlpha
    ZWrite Off ZTest LEqual Cull Off
    HLSLPROGRAM
    #pragma target 4.5
    #pragma vertex Vert
    #pragma fragment Frag
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    TEXTURECUBE(_SkyLayer);
    SAMPLER(sampler_SkyLayer);
    float _Grey,_Evening;
    float4 _ValleyClimate;float _AmherstCycle;
    struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float2 pane:TEXCOORD2;};
    V Vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
       V o;o.pos=TransformObjectToHClip(p);o.world=p;o.n=n;o.pane=uv;return o;
    }
    float4 Frag(V i):SV_Target {
       float3 N=normalize(i.n),E=normalize(_WorldSpaceCameraPos-i.world);
       float3 R=reflect(-E,N);
       float3 dir=float3(.423*R.x+.906*R.z,max(.035,R.y),.423*R.z-.906*R.x);
       float3 sky=SAMPLE_TEXTURECUBE_LOD(_SkyLayer,sampler_SkyLayer,normalize(dir),2.4).rgb;
       sky=lerp(sky/(.7+sky),float3(.38,.43,.45),.26+_Grey*.35);
       float3 tint=lerp(float3(.045,.103,.105),sky,smoothstep(.005,.26,R.y));
       float2 uv=i.pane*20.;
       float blur=max(.014,length(fwidth(uv))*.52);
       float y=i.pane.y;
       float radius=.095+.21*smoothstep(1.67,1.34,y);
       float dots=1.-smoothstep(radius-blur,radius+blur,length(frac(uv)-.5));
       dots=lerp(dots,3.14159*radius*radius,smoothstep(.24,.54,blur));
       dots*=smoothstep(1.06,1.11,y)*(1.-smoothstep(1.51,1.72,y));
       float grazing=pow(1.-saturate(abs(dot(E,N))),3.);
       float3 c=lerp(tint,float3(.63,.69,.67),dots*.77);
       float evening=_AmherstCycle>.5?saturate(_ValleyClimate.x+_ValleyClimate.y*.5):_Evening;
       return float4(c*(1.-.56*evening)*lerp(1.,.09,_ValleyClimate.x),saturate(.245+.43*grazing+.44*dots));
    }
    ENDHLSL
   }
 }
}
