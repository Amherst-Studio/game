Shader "Amherst/Mill River cascade" {
 Properties {
    _Grey("Clouds",float)=0
    _Mist("Visibility",float)=0
    _Evening("Evening",float)=0
 }
 SubShader {
  Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
  Pass {
    Name "ForwardOnly"
    Tags { "LightMode"="ForwardOnly" }
    ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
    HLSLPROGRAM
    #pragma target 4.5
    #pragma vertex Vert
    #pragma fragment Frag
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    float _Grey,_Mist,_Evening;
    float4 _ValleyClimate;float _AmherstCycle;
    struct V {float4 pos:SV_POSITION;float3 absolute:TEXCOORD0;float2 flow:TEXCOORD1;};
    V Vert(float3 p:POSITION,float2 uv:TEXCOORD0) {
      V o;o.pos=TransformObjectToHClip(p);o.absolute=p;o.flow=uv;return o;
    }
    float hash(float2 p){
      float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
      q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);
    }
    float noise2d(float2 p){
      float2 a=floor(p),b=frac(p);b=b*b*(3.-2.*b);
      return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
    }
    float4 Frag(V i):SV_Target {
      float age=i.flow.y,u=i.flow.x,time=_Time.y;
      float3 white=float3(.79,.86,.88),water=float3(.036,.081,.083);
      float alpha,light;
      if(age<0.){
        float2 w=float2(u,-age);
        float side=smoothstep(-1.8,.85,u)*(1.-smoothstep(14.3,17.6,u));
        float eddy=noise2d(w*1.19-time*float2(.22,.71));
        float wave=noise2d(w*3.92+eddy-time*float2(-.16,1.78));
        float fleck=noise2d(w*13.+1.7*wave-time*float2(.57,3.83));
        float r=abs(w.y-3.85);
        float f=saturate(1.-r*.127+eddy*.54+wave*.37+fleck*.27-.54);
        alpha=side*smoothstep(.12,.76,f)*smoothstep(1.,2.1,w.y);
        light=f*(.48+.26*wave+.21*fleck);
      }else{
        float path=age-time;
        float broad=noise2d(float2(u*1.32,.48*time));
        float lane=u+.064*age*(broad-.5);
        float streak=noise2d(float2(lane*5.4,path*2.89));
        float fine=noise2d(float2(lane*16.73,path*6.89));
        float grain=noise2d(float2(lane*25.1,path*14.2));
        float tongue=noise2d(float2(lane*2.53,.22*time));
        float tier=.19*broad+.33*streak+.28*fine+.13*grain+.07*tongue;
        float warp=smoothstep(.02,.27,age);
        float thickness=smoothstep(.04,.45,tongue+.38*fine);
        light=saturate((tier-.13)*(.53+1.01*warp)+.23*age)*(.47+.53*thickness);
        alpha=saturate(.29+tier+.18*age)*smoothstep(.0,.16,min(u,15.24-u))*(.39+.61*thickness);
      }
      float3 col=lerp(water,white,light);
      float d=distance(i.absolute,_WorldSpaceCameraPos);
      col*=lerp(float3(.93,.96,1.),float3(.89,.756,.611),_Evening)*(1.-.65*_Grey);
      col=lerp(col,float3(.259,.29,.347),1.-exp(-d*lerp(.00115,.009,_Mist)));
      col*=lerp(1.,.09,_ValleyClimate.x);
      return float4(col,alpha);
    }
    ENDHLSL
  }
 }
}
