Shader "Amherst/AutoGlass" {
 Properties {
   _Cabin("Driver",float)=0
   _Drops("Beads",float)=0
   _SkyLayer("Sky",Cube)="grey"{}
   _Grey("Clouds",float)=0
   _Mist("Visibility",float)=0
   _Evening("Evening",float)=0
   _SunVector("Light direction",Vector)=(0,1,0,0)
 }
 SubShader {
  Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-14" "RenderType"="Transparent" }
  Pass {
   Name "ForwardOnly"
   Tags { "LightMode"="ForwardOnly" }
   ZWrite On ZTest LEqual Cull Back
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   TEXTURECUBE(_SkyLayer);
   SAMPLER(sampler_SkyLayer);
   float _Grey,_Mist,_Evening;
   float4 _SunVector,_CarCenter;
   float4 _TreeCaps[24];
   float _Cabin,_Drops;
   float4 _ValleyClimate;float _AmherstCycle;
   struct A{float3 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float3 toEye:TEXCOORD0;float3 normal:TEXCOORD1;float2 pane:TEXCOORD2;float3 local:TEXCOORD3;};
   V Vert(A p){
     UNITY_SETUP_INSTANCE_ID(p);
     V o;
     float3 world=TransformObjectToWorld(p.p);
     o.pos=TransformWorldToHClip(world);
     o.toEye=_WorldSpaceCameraPos-GetAbsolutePositionWS(world);
     o.normal=TransformObjectToWorldNormal(p.n);
     o.pane=p.uv;o.local=p.p;
     return o;
   }
   float4 Frag(V i):SV_Target {
     float gain=lerp(1.,.07,_ValleyClimate.x);
     float evening=_AmherstCycle>.5?saturate(_ValleyClimate.x+_ValleyClimate.y*.5):_Evening;
     float d=length(i.toEye);
     float3 e=normalize(i.toEye),n=normalize(i.normal);
     float3 r=reflect(-e,n);
     float fresnel=pow(1.-saturate(dot(e,n)),3.1);
     float3 env=normalize(float3(.423*r.x+.906*r.z,max(.018,r.y),.423*r.z-.906*r.x));
     float3 sky=SAMPLE_TEXTURECUBE_LOD(_SkyLayer,sampler_SkyLayer,env,1.55).rgb;
     sky=lerp(float3(.3,.45,.54),sky/(.48+sky),.68);
     sky=lerp(sky,float3(.29,.34,.376),_Grey*.66);
     float horizon=.12+.028*sin(dot(r.xz,float2(24.,19.)))+.039*sin(r.z*14.)+.018*sin(r.x*73.);
     float3 tint=float3(.011,.021,.026);
     float3 view=lerp(float3(.045,.062,.057),sky,smoothstep(horizon-.096,horizon+.092,r.y));
     view=lerp(float3(.107,.105,.093),view,smoothstep(-.13,.02,r.y));
     if(_Cabin>.5){
       // Spherical crowns in the reflected ray, in metres relative to
       // the moving vehicle. The sky cube stays fixed as the car moves.
       float3 from=_WorldSpaceCameraPos-i.toEye-_CarCenter.xyz;
       float obstruction=0.;
       float scallop=sin(r.x*48.+r.z*2.)*sin(r.z*43.+r.y*27.)*.073+sin(r.y*158.+r.z*53.)*.032;
       [loop] for(int j=0;j<24;j++){
         float4 cap=_TreeCaps[j];
         float3 t=cap.xyz-from;
         float k=dot(t,r);
         float dist2=dot(t,t);
         float hit=1.-smoothstep(.48,1.1,(dist2-k*k)/max(.02,cap.w*cap.w)+scallop);
         obstruction=max(obstruction,hit*step(1.,k)*step(.01,cap.w)*(1.-smoothstep(330.,1200.,dist2)));
       }
       float3 boughs=lerp(float3(.029,.048,.039),float3(.118,.147,.064),saturate(.42+scallop*3.+.44*dot(r,_SunVector.xyz)));
       view=lerp(view,boughs,obstruction*.91);
       float3 pane=(.152+.442*fresnel)*view+float3(.007,.016,.02);
       pane+=pow(saturate(dot(r,_SunVector.xyz)),270.)*(1.-_Grey)*(1.-obstruction)*.32;
       pane*=1.-evening*.33-_Grey*.13;
       // Cabin glass above the lamp clusters. Preserve the rear hatch tint,
       // soften near-normal front and side angles, keep grazing reflections.
       float front=smoothstep(-.77,-.20,i.local.z)*smoothstep(.794,.85,i.local.y);
       float opacity=lerp(.51+.4*fresnel,.33+.53*fresnel,front);
       pane*=1.+.18*front*(1.-fresnel);
       // Fine horizontal heater elements on the rear pane only.
       float t=i.local.z*10.;
       float heat=(1.-smoothstep(.02,.044+fwidth(t)*.6,abs(frac(t)-.5)))*(1.-smoothstep(.28,.69,fwidth(t)));
       if(i.local.z<-.49 && abs(i.local.x)<.67)pane=lerp(pane,float3(.042,.027,.016),heat*.29);
       if(_Drops>0.){
         float2 cell=i.local.xz*float2(82.,74.)+i.local.yy*47.;
         float2 q=floor(cell);
         float f=frac(52.982*frac(dot(q,float2(.06711056,.00583715))));
         float2 delta=frac(cell)-.5-(float2(f,frac(f*27.))-.5)*.67;
         float drop=(1.-smoothstep(.07,.205,length(delta)))*step(.57,f)*_Drops;
         pane+=drop*(.056+delta.y*.5);
       }
       return float4(pane*gain,opacity);
     }
     float3 color=tint+(.137+.59*fresnel)*view;
     color+=pow(saturate(dot(r,_SunVector.xyz)),500.)*(1.-_Grey)*.52;
     color*=1.-evening*.41-_Grey*.23;
     color*=1.-.29*smoothstep(.78,.99,i.pane.y);
     float f=1.-exp(-d*lerp(.00059,.0085,_Mist));
     return float4(lerp(color,float3(.282,.32,.345),f)*gain,saturate(.71+.27*fresnel+smoothstep(38.,100.,d)*.17));
   }
   ENDHLSL
  }
 }
}
