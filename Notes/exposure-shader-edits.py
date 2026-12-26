# Applies the exposure edits of the unlit shaders in the lab. Asserts every match before writing anything.
import os
R='PROJECT'
INC='#include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"'
out={}
def f(name,*pairs):
    s=open(R+name).read()
    assert s.count(INC)>=1,name
    i=s.rindex(INC)+len(INC); s=s[:i]+'\n   #include "Assets/Resources/Light16.hlsl"'+s[i:]
    for a,b in pairs:
        assert s.count(a)==1,(name,s.count(a),a)
        s=s.replace(a,b)
    out[name]=s
out['Light16.hlsl']='''// Real units for the shaders that paint their own colour (glass, water, rain, lamps' glow).
// They used to write finished screen colours, so they stayed the same when the camera's exposure changed.
// Light16 (C#) fills _Light16 each frame; while x is 0 every shader keeps its old look.
#ifndef LIGHT16_INCLUDED
#define LIGHT16_INCLUDED
float4 _Light16;   // nits of: x a white surface in the open now, y a white surface under shop lamps,
                   // z a white curtain just behind a shaded window now, w a painted glow of 1
bool Lit16(){return _Light16.x>0.;}
// Between these two calls a colour is a share of x, so paint keeps its usual 0..1 values.
float3 Sky16(float3 r,float blur){r.y=max(r.y,.02);return SampleSkyTexture(normalize(r),blur,0).rgb/_Light16.x;}
float3 Out16(float3 c){return c*_Light16.x*GetCurrentExposureMultiplier();}
// Both faces of one pane reflect 8 % head on (glass, n = 1.5) and everything at a grazing angle.
float Mirror16(float facing){return .08+.92*pow(1.-saturate(facing),5.);}
// What lies behind a window: daylight through the glass, and lamps when they are on.
float Room16(float lamps){return (_Light16.z+_Light16.y*lamps)/_Light16.x;}
// A picture of the screen is already exposed: bring it back to shares of x.
float3 Seen16(float3 c){return Lit16()?c/max(1e-6,_Light16.x*GetCurrentExposureMultiplier()):c;}
float3 Glow16(float3 c){return Lit16()?c*_Light16.w*GetCurrentExposureMultiplier():c;}
#endif
'''
f('AutoGlass.shader',
 ('     float horizon=.12+','     if(Lit16()){sky=Sky16(r,1.5);gain=1.;evening=0.;}\n     float horizon=.12+'),
 ('       pane+=pow(saturate','       if(Lit16())pane=view*Mirror16(dot(e,n))/(.33+.53*fresnel)+float3(.002,.003,.003);\n       pane+=pow(saturate'),
 ('return float4(pane*gain,opacity);','return float4(Lit16()?Out16(pane):pane*gain,opacity);'),
 ('     color+=pow(saturate','     if(Lit16())color=view*Mirror16(dot(e,n))/(.71+.27*fresnel)+float3(.002,.003,.003);\n     color+=pow(saturate'),
 ('     float f=1.-exp(-d*lerp(.00059,.0085,_Mist));\n','     float f=1.-exp(-d*lerp(.00059,.0085,_Mist));\n     if(Lit16())return float4(Out16(color),saturate(.71+.27*fresnel+smoothstep(38.,100.,d)*.17));\n'))
f('MarketGlass.shader',
 ('       interior*=lerp(gain,bright,lit);','''       if(Lit16()){
          float3 seen=lerp(leaves,Sky16(R,2.),canopy);
          seen=lerp(float3(.079,.081,.077),seen,smoothstep(-.19,-.018,R.y));
          float F=Mirror16(facing);
          return float4(Out16(interior*Room16(.4*lit)*(1.-F)+seen*F),1.);
       }
       interior*=lerp(gain,bright,lit);'''),
 ('       float a=atan2(R.x,R.z)*22.;','       if(Lit16())sky=Sky16(R,2.);\n       float a=atan2(R.x,R.z)*22.;'),
 ('       inside*=lerp(gain,.75,warmLit);','''       if(Lit16()){
          float F=Mirror16(facing);
          float3 behind=lerp(inside*Room16(warmLit),shopRoom*Room16(1.),shopOpen*_Evening);
          return float4(Out16(behind*(1.-F)+env*F),1);
       }
       inside*=lerp(gain,.75,warmLit);'''))
f('Phone14Glass.shader',
 ('     return float4(color*gain,alpha);','''     if(Lit16()){
       float3 v=normalize(i.toEye),n=normalize(i.normal);if(dot(v,n)<0.)n=-n;
       float F=Mirror16(dot(v,n));alpha=saturate(pane.a+F);
       return float4(Out16((pane.rgb*pane.a*.5+Sky16(reflect(-v,n),1.5)*F)/max(.001,alpha)),alpha);
     }
     return float4(color*gain,alpha);'''))
f('ShelterPane.shader',
 ('       float3 tint=lerp(','       if(Lit16())sky=Sky16(R,1.5);\n       float3 tint=lerp('),
 ('       float evening=','''       if(Lit16()){
          float F=Mirror16(abs(dot(E,N))),a=saturate(F+.9*dots);
          return float4(Out16((lerp(float3(.05,.07,.06),sky,smoothstep(.005,.26,R.y))*F+float3(.63,.69,.67)*.4*dots)/max(.001,a)),a);
       }
       float evening='''))
f('Fx/FabricGlass.shader',
 ('     float3 world=GetAbsolutePositionWS(i.world);\n     float station','     if(Lit16())sky=Sky16(R,1.);\n     float3 world=GetAbsolutePositionWS(i.world);\n     float station'),
 ('     float3 color=(inside*(1.-F)+env*F)*day;','''     float3 color=(inside*(1.-F)+env*F)*day;
     if(Lit16()){day=1.;F=Mirror16(facing);color=inside*Room16(0.)*(1.+2.*saturate(dot(N,_ValleySun.xyz)))*(1.-F)+env*F;}'''),
 ('     return float4(color,1);','     return float4(Lit16()?Out16(color):color,1);'))
f('Fx/Shops12Glass.shader',
 ('     float3 inside=lerp(noon,evening,night);\n','''     float3 inside=lerp(noon,evening,night);
     // ceiling panels are about 3000 nits; daylight reaches a few steps in
     if(Lit16())inside=(c*(_Light16.z*.6*exp(-p.z*.5)+_Light16.y*lerp(.12,1.,open)*nearFront)+lamp*open*3000.)*tint/_Light16.x;
'''),
 ('inside=lerp(inside,ink*lerp(.5,open>.5?.8:.08,night),on);','inside=lerp(inside,ink*(Lit16()?Room16(.5*open):lerp(.5,open>.5?.8:.08,night)),on);'),
 ('     float3 world=GetAbsolutePositionWS(i.world);\n     float station','     if(Lit16())sky=Sky16(R,1.);\n     float3 world=GetAbsolutePositionWS(i.world);\n     float station'),
 ('     return float4(inside*(1.-F)+mirror*F,1);','     if(Lit16()){F=Mirror16(facing);return float4(Out16(inside*(1.-F)+env*F),1);}\n     return float4(inside*(1.-F)+mirror*F,1);'))
f('Fx/HomeGlass.shader',('     return float4(c,1);','     return float4(Glow16(c),1);'))
f('Fx/NightPane.shader',
 ('return float4(tone*(.55+.45*high)*(.55+.7*frac(other*5.3)),1.);','return float4(Glow16(tone*(.55+.45*high)*(.55+.7*frac(other*5.3))),1.);'),
 ('return float4(i.glow*body,1.);','return float4(Glow16(i.glow*body),1.);'))
f('Fx/WetSheen.shader',('return float4(i.tint*light,0.);','return float4(Glow16(i.tint*light),0.);'))
f('Fx/HomeSpill.shader',('return float4(i.tint*light,1.+i.shape.z*light);','return float4(Glow16(i.tint*light),1.+i.shape.z*light);'))
f('Fx/NightGlow.shader',('return float4(i.tint*shape,1.);','return float4(Glow16(i.tint*shape),1.);'))
f('Fx/CarLampGlow.shader',('return float4(_Tint.rgb*(a*i.power),0);','return float4(Glow16(_Tint.rgb*(a*i.power)),0);'))
f('NightSky.shader',
 ('return float4(i.col.rgb*s*i.col.a,0);','return float4(Glow16(i.col.rgb*s*i.col.a),0);'),
 ('return float4(c,disc*i.col.a*.96);','return float4(Glow16(c),disc*i.col.a*.96);'))
f('Fx/Drive10Puff.shader',('return float4(lit*a,a);','return float4((Lit16()?Out16(lit*.7):lit)*a,a);'))
f('Falls.shader',
 ('      col=lerp(col,float3(.259,.29,.347)','      if(Lit16())return float4(Out16(lerp(water,white,light)*.7),alpha);\n      col=lerp(col,float3(.259,.29,.347)'))
f('Shower.shader',
 ('      return float4(float3(.61,.73,.88)*','      if(Lit16())return float4(Out16(float3(.8,.86,.92)),saturate(w*a*_Rain*.4*(1.+.7*_Boost)));\n      return float4(float3(.61,.73,.88)*'))
f('StillWater.shader',
 ('      float3 col=SampleCameraColor(saturate(hit),1.65);','      float3 col=Seen16(SampleCameraColor(saturate(hit),1.65));'),
 ('      float3 sky=lerp(float3(.27,.42,.59)','      if(Lit16()){gain=1.;evening=0.;}\n      float3 sky=lerp(float3(.27,.42,.59)'),
 ('      float tree=shape(polar*21.+.26*n);','      if(Lit16())sky=Sky16(r,1.);\n      float tree=shape(polar*21.+.26*n);'),
 ('      float3 col=lerp(base,reflected,.085+.72*glancing);','      // Water reflects 2 % looking straight down (n = 1.33).\n      float3 col=lerp(base,reflected,Lit16()?.02+.98*glancing:.085+.72*glancing);'),
 ('      col=lerp(col,haze*.64,','      if(!Lit16())col=lerp(col,haze*.64,'),
 ('          float3 distant=SampleCameraColor(saturate(i.pos.xy*_ScreenSize.zw),.4);','          float3 distant=Seen16(SampleCameraColor(saturate(i.pos.xy*_ScreenSize.zw),.4));'),
 ('      return float4(col,1);','      return float4(Lit16()?Out16(col):col,1);'))
import sys
if '--write' in sys.argv:
    for n,s in out.items(): open(R+n,'w').write(s)
print(len(out),'files','written' if '--write' in sys.argv else 'checked')
