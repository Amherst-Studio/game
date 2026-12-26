// The pond, river and lake surface (StillWater.shader) and the falling sheet at the weir (Falls.shader).
// The original waves, rain rings and foam; light, reflected sky, sun and fog come from URP.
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
#if defined(SURF_WATER)
TownSurf TownSurface(TownPixel i, bool front, float3 view) {
      float inland=i.uv.x,open=i.uv.y;
      if(open<.5&&i.world.y> -30. && i.world.z>2832. && i.world.z<2867.)
        clip(i.world.x+352.3-(2866.1-i.world.z)*.08276);
      float d=max(.01,distance(GetCameraPositionWS(),i.world));
      float2 p=i.world.xz-float2(-180,2940);
      float t=_Time.y;
      float broad=shape(p*.36+float2(.023,.14)*t);
      float2 q=p+float2(broad,shape(p*.2+.06*t))*.78
              +.075*float2(shape(p*2.43+.24*t),shape(p*2.07-.28*t));
      float2 n=slope(q,float2(.27,.96),5.17,t,.032)+slope(q,float2(-.53,.84),8.31,t,.028)
        +slope(q,float2(.82,.57),15.32,t,.031)+slope(q,float2(.12,.99),24.4,t,.044)
        +slope(q,float2(-.45,.89),33.4,t,.035)+slope(q,float2(.94,-.34),50.1,t,.02);
      if(open>.5){
        n+=slope(p,float2(.83,.56),1.62,t,.023)+slope(p,float2(-.29,.96),3.06,t,.026);
        if(open>1.5)n+=slope(p,float2(.92,-.39),.92,t,.052);
      }
      n*=.42+_Gust*.64;
      float filterWidth=length(fwidth(p));
      if(_Gust>.01&&d<31.){
        float visible=(1.-smoothstep(.019,.128,filterWidth))*(1.-smoothstep(18.,31.,d));
        n+=.091*visible*_Gust*(impact(p*1.31,t)+impact(p.yx*1.64+3.5,t*.87).yx);
      }
      TownSurf s=(TownSurf)0;
      s.normal=normalize(float3(n.x,1,n.y));
      float3 deep=float3(.013,.043,.042)*(.85+broad*.33);
      if(open>.5)deep=lerp(deep,float3(.012,.068,.085),.29+.26*step(1.5,open));
      float3 bed=float3(.105,.087,.043)*(.74+.38*shape(p*5.5)+.12*shape(p*29.));
      s.albedo=lerp(bed,deep,smoothstep(-.05,2.9,inland));
      // The wooded bank stands in front of the low sky: the mirror image is dark there, less so on open water.
      float3 r=reflect(-view,s.normal);
      float2 polar=normalize(r.xz+float2(.00001,0));
      float tree=shape(polar*21.+.26*n),foliage=shape(polar*55.);
      float limit=.065+tree*.063+foliage*.031;
      float sky=smoothstep(limit-.019,limit+.017,r.y);
      if(open>.5)sky=lerp(lerp(sky,1.,.32+.52*step(1.5,open)),1.,smoothstep(120.,520.,d));
      s.mirror=lerp(.16+.14*tree*foliage,1.,sky);
      s.alpha=1.;s.smoothness=.94;s.occlusion=1.;
      return s;
}
#else
TownSurf TownSurface(TownPixel i, bool front, float3 view) {
      float age=i.uv.y,u=i.uv.x,time=_Time.y;
      float3 white=float3(.79,.86,.88),water=float3(.036,.081,.083);
      float alpha,light;
      if(age<0.){
        float2 w=float2(u,-age);
        float side=smoothstep(-1.8,.85,u)*(1.-smoothstep(14.3,17.6,u));
        float eddy=shape(w*1.19-time*float2(.22,.71));
        float wave=shape(w*3.92+eddy-time*float2(-.16,1.78));
        float fleck=shape(w*13.+1.7*wave-time*float2(.57,3.83));
        float r=abs(w.y-3.85);
        float f=saturate(1.-r*.127+eddy*.54+wave*.37+fleck*.27-.54);
        alpha=side*smoothstep(.12,.76,f)*smoothstep(1.,2.1,w.y);
        light=f*(.48+.26*wave+.21*fleck);
      }else{
        float path=age-time;
        float broad=shape(float2(u*1.32,.48*time));
        float lane=u+.064*age*(broad-.5);
        float streak=shape(float2(lane*5.4,path*2.89));
        float fine=shape(float2(lane*16.73,path*6.89));
        float grain=shape(float2(lane*25.1,path*14.2));
        float tongue=shape(float2(lane*2.53,.22*time));
        float tier=.19*broad+.33*streak+.28*fine+.13*grain+.07*tongue;
        float warp=smoothstep(.02,.27,age);
        float thickness=smoothstep(.04,.45,tongue+.38*fine);
        light=saturate((tier-.13)*(.53+1.01*warp)+.23*age)*(.47+.53*thickness);
        alpha=saturate(.29+tier+.18*age)*smoothstep(.0,.16,min(u,15.24-u))*(.39+.61*thickness);
      }
      TownSurf s=(TownSurf)0;
      s.albedo=lerp(water,white,light);
      s.alpha=saturate(alpha);
      s.normal=normalize(float3(view.x,.8,view.z)+float3(0,.001,0));
      s.smoothness=.35;s.occlusion=1.;s.mirror=.5;
      return s;
}
#endif
