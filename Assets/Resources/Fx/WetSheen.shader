// The reflection of one lamp or shop window in a wet street. A box laid on the ground from below the light
// toward the camera is drawn from the inside; the shader takes the surface behind each pixel from the depth
// buffer, mirrors the view ray in it and adds light where the mirrored ray passes the source. Narrow across,
// long down the line of sight, as on real wet asphalt. Only surfaces that face up take it.
// Instance matrix: column 0 source position, column 1 colour, column 2 (box half width, box half length,
// source half width), column 3 box centre.
Shader "Amherst/Fx/WetSheen" {
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-28" "RenderType"="Transparent"}
  Pass{
   Name "Forward" Tags{"LightMode"="UniversalForwardOnly"}
   ZWrite Off ZTest GEqual Cull Front Blend One One, Zero One
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma instancing_options assumeuniformscaling nolightprobe nolightmap nolodfade
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   float4 _ValleyFog;
   struct A{float3 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;nointerpolation float3 source:TEXCOORD0;nointerpolation float3 tint:TEXCOORD1;
            nointerpolation float wide:TEXCOORD2;};
   V Vert(A a){
     UNITY_SETUP_INSTANCE_ID(a);V o;
     float4x4 m=GetObjectToWorldMatrix();                 // columns 0 and 3 are world positions
     float3 centre=m._m03_m13_m23-_WorldSpaceCameraPos,extent=float3(m._m02,1.1,m._m12);
     o.source=m._m00_m10_m20-_WorldSpaceCameraPos;
     o.tint=float3(m._m01,m._m11,m._m21);o.wide=m._m22;
     float2 along=normalize(o.source.xz+float2(1e-5,0)),across=float2(along.y,-along.x);
     float3 p=centre+float3(across.x*a.p.x*extent.x+along.x*a.p.z*extent.z,a.p.y*extent.y,across.y*a.p.x*extent.x+along.y*a.p.z*extent.z);
     o.pos=TransformWorldToHClip(p+_WorldSpaceCameraPos);
     return o;
   }
   float Hash(float2 p){
     float3 a=frac(float3(p.xyx)*.1031);
     a+=dot(a,a.yzx+33.33);
     return frac((a.x+a.y)*a.z);
   }
   float Noise(float2 p){
     float2 a=floor(p),b=frac(p);b=b*b*(3.-2.*b);
     return lerp(lerp(Hash(a),Hash(a+float2(1,0)),b.x),lerp(Hash(a+float2(0,1)),Hash(a+1),b.x),b.y);
   }
   float4 Frag(V i):SV_Target{
     float2 screen=i.pos.xy/_ScaledScreenParams.xy;
     float depth=SampleSceneDepth(screen);
     if(depth==UNITY_RAW_FAR_CLIP_VALUE)discard;
     float3 p=ComputeWorldSpacePosition(screen,depth,UNITY_MATRIX_I_VP)-_WorldSpaceCameraPos;
     float3 n=normalize(cross(ddy(p),ddx(p)));
     if(dot(n,p)>0.)n=-n;
     float up=smoothstep(.93,.98,n.y);
     if(up<=0.)discard;
     float dist=length(p);
     float3 ray=p/dist;                                   // camera at the origin
     float3 to=i.source-p;
     float run=length(to.xz),seen=length(ray.xz);
     if(run<.3||seen<.02||to.y<.2)discard;
     float2 r=ray.xz/seen,l=to.xz/run;
     if(dot(r,l)<=0.)discard;
     // The same patches of standing water the ground bake uses, in map metres.
     float3 site=p+_WorldSpaceCameraPos;
     float2 map=float2(site.x,-site.z);
     float pool=smoothstep(.46,.68,.57*Noise(map*.43)+.3*Noise(map*1.16)+.13*Noise(map*2.8));
     // Ripples break the image, more on the rough asphalt between puddles.
     float shake=Noise(map*float2(2.3,7.1))+Noise(map*6.3)-1.;
     float side=(r.x*l.y-r.y*l.x)*run+shake*lerp(.3,.08,pool);
     side/=i.wide*lerp(1.25,1.,pool);
     float rise=-ray.y/seen-to.y/run;
     float tall=lerp(.14,.055,pool);
     rise=(rise+shake*tall*.6)/(tall*(rise>0.?1.:1.6));
     float image=exp(-side*side-rise*rise);
     float grazing=1.-saturate(-ray.y);grazing*=grazing;
     float light=image*up*(.25+.75*grazing)*lerp(.55,1.25,pool)*exp(-dist*_ValleyFog.a);
     if(light<.002)discard;
     return float4(i.tint*light,0.);
   }
   ENDHLSL
  }
 }
}
