// Light14: the dark where a thing meets the ground. A low box round each car, person, bench, bin, pole and trunk;
// the ground point behind each pixel comes from the depth buffer and is darkened by its distance to the footprint.
// Instance matrix: column 0 the footprint's half width as a vector, column 2 its half length as a vector,
// column 1 (halo in metres, strength, corner radius; a negative radius marks a car, which has wheels), column 3
// the centre on the ground.
Shader "Amherst/Light14/Contact" {
 SubShader{
  Tags{"RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-29" "RenderType"="Transparent"}
  Pass{
   Name "ForwardOnly" Tags{"LightMode"="ForwardOnly"}
   ZWrite Off ZTest GEqual Cull Front Blend Zero OneMinusSrcAlpha, Zero One
   HLSLPROGRAM
   #pragma target 4.5
   #pragma multi_compile_instancing
   #pragma instancing_options assumeuniformscaling nolightprobe nolightmap nolodfade
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   float4 _ValleyFog;
   struct A{float3 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;nointerpolation float3 centre:TEXCOORD0;nointerpolation float4 x:TEXCOORD1;
            nointerpolation float4 z:TEXCOORD2;nointerpolation float4 k:TEXCOORD3;};
   V Vert(A a){
     UNITY_SETUP_INSTANCE_ID(a);V o;
     float4x4 m=GetObjectToWorldMatrix();                 // translation is camera relative
     float3 x=m._m00_m10_m20,z=m._m02_m12_m22,k=m._m01_m11_m21,c=m._m03_m13_m23;
     float hx=max(length(x),.01),hz=max(length(z),.01);x/=hx;z/=hz;
     float3 up=normalize(cross(z,x));
     o.centre=c;o.x=float4(x,hx);o.z=float4(z,hz);
     // Cars keep their shade to 85 m, small things to 45.
     float far=length(c);
     o.k=float4(k.x,k.y*(1.-(k.z<0.?smoothstep(70.,88.,far):smoothstep(32.,45.,far))),k.z,0.);
     float3 p=c+x*(a.p.x*(hx+k.x))+z*(a.p.z*(hz+k.x))+up*(a.p.y>0.?.42:-.3);
     o.pos=o.k.y>.004?TransformWorldToHClip(p):float4(2,2,2,1);
     return o;
   }
   float4 Frag(V i):SV_Target{
     float depth=LoadCameraDepth(i.pos.xy);
     if(depth==UNITY_RAW_FAR_CLIP_VALUE)discard;
     float3 p=ComputeWorldSpacePosition(i.pos.xy*_ScreenSize.zw,depth,UNITY_MATRIX_I_VP)-i.centre;
     float3 up=normalize(cross(i.z.xyz,i.x.xyz));
     float h=dot(p,up);
     float2 q=float2(dot(p,i.x.xyz),dot(p,i.z.xyz)),wide=float2(i.x.w,i.z.w);
     bool car=i.k.z<0.;
     float r=min(abs(i.k.z),min(wide.x,wide.y));
     float2 e=abs(q)-wide+r;
     float d=length(max(e,0.))+min(max(e.x,e.y),0.)-r;    // metres outside the footprint, negative beneath it
     float halo=i.k.x;
     float a=saturate(1.-(d+halo*.6)/(halo*1.6));a*=a*(3.-2.*a);
     float reach=car?.3:.24;
     a*=i.k.y*saturate(1.-h/reach)*smoothstep(-.3,-.12,h);
     if(car){
       float2 t=abs(q)-wide*float2(.83,.60);
       float tyre=1.-smoothstep(.06,.34,length(t*float2(1.,.72)));
       a=max(a,tyre*.93*saturate(1.-h/.2));
     }
     a*=exp(-length(p+i.centre)*_ValleyFog.a);
     if(a<.004)discard;
     return float4(0,0,0,a);
   }
   ENDHLSL
  }
 }
}
