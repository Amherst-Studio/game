Shader "Amherst/Puffers" {
 Properties {
    _SkyLayer("Sky",Cube)="grey"{}
    _Grey("Clouds",float)=0
    _Mist("Visibility",float)=0
    _Gust("Rain",float)=0
    _Evening("Evening",float)=0
    _SunVector("Sun",Vector)=(0,1,0,0)
 }
 SubShader {
  Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
  Pass {
    Name "ForwardOnly"
    Tags { "LightMode"="ForwardOnly" }
    ZWrite On ZTest LEqual Cull Off
    HLSLPROGRAM
    #pragma target 4.5
    #pragma vertex Vert
    #pragma fragment Frag
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    TEXTURECUBE(_SkyLayer);
    SAMPLER(sampler_SkyLayer);
    float _Grey,_Mist,_Evening,_Gust;
    float4 _SunVector;
    float4 _ValleyClimate;float _AmherstCycle;
    struct V {float4 pos:SV_POSITION;float3 lakePosition:TEXCOORD0;float inland:TEXCOORD1;float openLake:TEXCOORD2;};
    V Vert(float3 p:POSITION,float2 uv:TEXCOORD0) {
      V o;o.pos=TransformObjectToHClip(p);o.lakePosition=p;o.inland=uv.x;o.openLake=uv.y;return o;
    }
    float hash(float2 p){
      float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
      q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);
    }
    float shape(float2 p){
      float2 a=floor(p),b=frac(p);b=b*b*(3.-2.*b);
      return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
    }
    // Directional ripples. Integrate short wavelengths out as their
    // projected width falls below one pixel.
    float2 slope(float2 p,float2 dir,float k,float t,float steep){
      float phase=dot(dir,p)*k+sqrt(9.81*k)*t;
      return dir*cos(phase)*steep*(1-smoothstep(1.,3.14,fwidth(phase)));
    }
    // Each impact spawns a short, expanding wave train in world space.
    // Contain it within one cell and suppress it below pixel resolution.
    float2 impact(float2 p,float t){
      float2 cell=floor(p);
      float phase=hash(cell+.74);
      float age=frac(phase+t*1.74);
      float2 center=.29+.42*float2(hash(cell+11.),hash(cell-7.));
      float2 delta=frac(p)-center;
      float radius=length(delta);
      float ring=radius-.282*sqrt(age);
      float wave=sin(146.*ring)*exp(-ring*ring*615.)*(1.-age)*smoothstep(.0,.065,age);
      return delta/max(radius,.006)*wave*(1.-smoothstep(.247,.287,radius));
    }
    // Project a ray to the far shore, then refine once with opaque depth.
    // Restrict the lookup to distant scenery. Reject the player, the lake
    // floor and off-screen samples, retaining the weather sky at the edges.
    float3 shoreImage(float3 origin,float3 r,float3 fallback){
      float3 start=GetCameraRelativePositionWS(origin);
      float2 hit=ComputeNormalizedDeviceCoordinates(start+r*154.,UNITY_MATRIX_VP);
      float z=LinearEyeDepth(SampleCameraDepth(clamp(hit,.001,.999)),_ZBufferParams);
      float dist=(z+TransformWorldToView(start).z)/max(.24,-TransformWorldToViewDir(r).z);
      hit=ComputeNormalizedDeviceCoordinates(start+r*clamp(dist,8.,380.),UNITY_MATRIX_VP);
      float2 edge=saturate(min(hit,1.-hit)*16.);
      float3 col=SampleCameraColor(saturate(hit),1.65);
      float confidence=edge.x*edge.y*smoothstep(2.,23.,dist)*smoothstep(-.03,.044,r.y);
      confidence*=smoothstep(.0002,.003,dot(col,1.));
      return lerp(fallback,min(col,1.7),confidence*.92);
    }
    float4 Frag(V i):SV_Target {
      if(i.openLake<.5&&i.lakePosition.y> -30. && i.lakePosition.z>2832. && i.lakePosition.z<2867.)
        clip(i.lakePosition.x+352.3-(2866.1-i.lakePosition.z)*.08276);
      float3 eye=_WorldSpaceCameraPos-i.lakePosition;
      float d=max(.01,length(eye));eye/=d;
      float2 p=i.lakePosition.xz-float2(-180,2940);
      float t=_Time.y;
      float broad=shape(p*.36+float2(.023,.14)*t);
      float2 q=p+float2(broad,shape(p*.2+.06*t))*.78
              +.075*float2(shape(p*2.43+.24*t),shape(p*2.07-.28*t));
      float2 n=slope(q,float2(.27,.96),5.17,t,.032)+slope(q,float2(-.53,.84),8.31,t,.028)
        +slope(q,float2(.82,.57),15.32,t,.031)+slope(q,float2(.12,.99),24.4,t,.044)
        +slope(q,float2(-.45,.89),33.4,t,.035)+slope(q,float2(.94,-.34),50.1,t,.02);
      if(i.openLake>.5){
        n+=slope(p,float2(.83,.56),1.62,t,.023)+slope(p,float2(-.29,.96),3.06,t,.026);
        if(i.openLake>1.5)n+=slope(p,float2(.92,-.39),.92,t,.052);
      }
      n*=.42+_Gust*.64;
      float filterWidth=length(fwidth(p));
      if(_Gust>.01&&d<31.){
        float visible=(1.-smoothstep(.019,.128,filterWidth))*(1.-smoothstep(18.,31.,d));
        n+=.091*visible*_Gust*(impact(p*1.31,t)+impact(p.yx*1.64+3.5,t*.87).yx);
      }
      float3 N=normalize(float3(n.x,1,n.y));
      float3 r=reflect(-eye,N);
      float glancing=pow(1.-saturate(dot(N,eye)),4.);
      float2 polar=normalize(r.xz+float2(.00001,0));
      float3 skyDir=float3(.423*polar.x+.906*polar.y,max(.018,r.y),.423*polar.y-.906*polar.x);
      float3 env=SAMPLE_TEXTURECUBE_LOD(_SkyLayer,sampler_SkyLayer,normalize(skyDir),2.4).rgb;
      env=env/(.37+env);
      // Painted colours darken with the night; samples of the rendered scene are already exposed.
      float gain=lerp(1.,.08,_ValleyClimate.x);
      float evening=_AmherstCycle>.5?saturate(_ValleyClimate.x+_ValleyClimate.y*.5):_Evening;
      float3 sky=lerp(float3(.27,.42,.59),float3(.62,.47,.34),_AmherstCycle>.5?_ValleyClimate.y:_Evening)*gain;
      sky=lerp(sky,env,.48);
      sky=lerp(sky,float3(.19,.21,.225)*gain,_Grey*.78);
      float tree=shape(polar*21.+.26*n);
      float foliage=shape(polar*55.);
      float limit=.065+tree*.063+foliage*.031;
      float3 bank=lerp(float3(.026,.046,.039),float3(.148,.133,.054),tree*foliage)*gain;
      float3 reflected=lerp(bank,sky,smoothstep(limit-.019,limit+.017,r.y));
      if(i.openLake>.5){
        float wide=step(1.5,i.openLake);
        reflected=lerp(reflected,sky,.32+.52*wide);
        reflected=lerp(reflected,sky,smoothstep(120.,520.,d));
      }
      // Fade from screen-space bank reflections into the environment
      // over open water. A hard stop used to draw a band across Quabbin.
      if(d<660. || i.openLake<.5){
        float weight=i.openLake<.5?1.:1.-smoothstep(260.,660.,d);
        reflected=lerp(reflected,shoreImage(i.lakePosition,r,reflected),weight);
      }
      // The cascade renders after the opaque colour pyramid. Intersect the
      // reflected ray with the falling sheet in dam coordinates so its image
      // breaks into the same moving ripples as the trees.
      if(i.openLake<.5&&i.lakePosition.y< -33.&&i.lakePosition.x> -386.){
        float2 axis=normalize(float2(2.4,-29.));
        float2 downstream=float2(axis.y,-axis.x);
        float2 rel=i.lakePosition.xz-float2(-352.3,2866.1);
        float range=dot(rel,downstream);
        float hit=(range-3.25)/max(.025,-dot(r.xz,downstream));
        float h=hit*r.y,u=dot(rel+r.xz*hit,axis);
        float image=smoothstep(.35,2.4,hit)*(1.-smoothstep(4.3,5.3,h))*smoothstep(.0,.85,h)
                    *smoothstep(-.2,.38,u)*(1.-smoothstep(14.8,15.42,u));
        float streak=shape(float2(u*3.6,h*.64+t*2.1));
        reflected=lerp(reflected,float3(.31,.36,.37)*gain*(.58+.57*streak),image*.92);
      }
      float3 deep=float3(.013,.043,.042)*(.85+broad*.33);
      if(i.openLake>.5)deep=lerp(deep,float3(.012,.068,.085),.29+.26*step(1.5,i.openLake));
      float3 bed=float3(.105,.087,.043)*(.74+.38*shape(p*5.5)+.12*shape(p*29.));
      float3 base=lerp(bed,deep,smoothstep(-.05,2.9,i.inland))*gain;
      float3 col=lerp(base,reflected,.085+.72*glancing);
      col+=pow(max(0.,dot(r,_SunVector.xyz)),280.)*float3(2.4,2.03,1.48)*(1-_Grey)*lerp(1.,.06,_ValleyClimate.x);
      col*=1.-_Grey*.31;
      float3 haze=lerp(float3(.36,.45,.52),float3(.53,.47,.386),evening)*gain;
      col=lerp(col,haze*.64,1.-exp(-d*lerp(.00115,.009,_Mist)));
      // The transparent surface can reach the far clip at Quabbin.
      // Blend back into the already fogged ridge and sky at the horizon.
      if(i.openLake>.5) {
        float visibility=lerp(1.,.054,_Mist);
        float horizon=smoothstep(1350.*visibility,4720.*visibility,d);
        if(horizon>.001){
          float3 distant=SampleCameraColor(saturate(i.pos.xy*_ScreenSize.zw),.4);
          col=lerp(col,distant,horizon);
        }
      }
      return float4(col,1);
    }
    ENDHLSL
  }
 }
}
