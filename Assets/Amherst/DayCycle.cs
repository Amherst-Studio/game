using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Amherst.Town;

namespace Amherst
{
    // A continuous day and night for Amherst in mid October. Owns the clock and writes
    // Valley.Hour, Night, Dusk, SunDir, FogColor and FogDensity every frame.
    public sealed partial class Homecoming
    {
        const float Latitude=42.37f*Mathf.Deg2Rad,Declination=-8.5f*Mathf.Deg2Rad;
        const float SolarNoon=12.6f;              // Eastern daylight time, mid October
        const float HoursPerSecond=24f/(48f*60f); // one game day in 48 real minutes
        static readonly float[] DaySteps={6.95f,12.5f,17.25f,18.3f,22.5f};
        static readonly string[] DayStepNames={"Dawn","Noon","Golden hour","Dusk","Night"};

        // Moonlight lifted a little and less blue, so lawns, road edges and roofs can be read.
        bool softNight;
        float dayHour=16.75f,dayRate,hourFrom,hourSpan,hourBlend=1;
        Vector4 skyMix=new Vector4(1,0,0,0);      // fair, overcast, rain, valley fog
        float dayRainSeen,sunElevation,dayExposure,dayNits=1,ambientClock,ambientDrift,climateClock;
        int faceNext=-1,townWeather=-1,starCount;
        bool dayReady,daySnap=true,dayStarted,dayClearSeen,lampsOn,townLamps,skyDirty=true;
        Vector3 townSun;

        RenderTexture skyCube;
        float ambientRead;
        Material skyBlend,skyBox,starMaterial,moonMaterial;
        bool storeOvercast;
        Mesh starMesh,moonMesh;
        CommandBuffer skyCommands;
        MaterialPropertyBlock faceBlock;
        // What the cube was last baked from: gains, gradients, glow, sun azimuth, scale, the sun and its disc.
        readonly Vector4[] bake=new Vector4[10],baked=new Vector4[10];
        static readonly int[] BakeIds={Shader.PropertyToID("_DayGain"),Shader.PropertyToID("_SunsetGain"),Shader.PropertyToID("_OverGain"),
            Shader.PropertyToID("_Zenith"),Shader.PropertyToID("_Horizon"),Shader.PropertyToID("_Glow"),Shader.PropertyToID("_SunAz"),Shader.PropertyToID("_Cloud"),
            Shader.PropertyToID("_SunAt"),Shader.PropertyToID("_SunInk")};
        static readonly int FaceId=Shader.PropertyToID("_Face"),ScaleId=Shader.PropertyToID("_Scale"),SkyExposureId=Shader.PropertyToID("_Exposure"),FadeId=Shader.PropertyToID("_Fade"),
            CycleId=Shader.PropertyToID("_AmherstCycle");

        // Tuning, overridable for one run with "-lightTune moon=200,gain=1.2".
        float tuneMoon=450,tuneNightSky=2.4f,tuneNightFill=3,tuneGain=1;

        partial void LightRig(){
            var blendShader=Resources.Load<Shader>("SkyBlend");
            var starShader=Resources.Load<Shader>("NightSky");
            var box=Resources.Load<Material>("TownLight/SkyCube");   // Unity's Skybox/Cubemap, turned as SkyBlend.shader writes the cube
            var high=Resources.Load<Texture2D>("TownLight/HighSky");var low=Resources.Load<Texture2D>("TownLight/LowSky");
            var grey=Store22.Load<Cubemap>("TreasureIslandWhiteBalancedNoSun");
            storeOvercast=grey!=null;
            if(!storeOvercast)grey=Resources.Load<Cubemap>("kloofendal_overcast_puresky");
            if(blendShader==null||starShader==null||box==null||high==null||low==null||grey==null){
                Debug.LogError("AMHERST light: sky resources missing");return;
            }
            ReadTuning();
            softNight=!Valley.Off("nighthomes");
            int size=1024;
            skyCube=new RenderTexture(size,size,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear){
                name="Amherst day sky",dimension=TextureDimension.Cube,useMipMap=true,autoGenerateMips=false,
                filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
            skyCube.Create();
            skyBlend=new Material(blendShader);
            skyBlend.SetTexture("_Day",high);skyBlend.SetTexture("_Sunset",low);skyBlend.SetTexture("_Over",grey);
            skyBox=new Material(box);skyBox.SetTexture("_Tex",skyCube);
            RenderSettings.skybox=skyBox;RenderSettings.ambientMode=AmbientMode.Skybox;RenderSettings.ambientIntensity=1;
            RenderSettings.defaultReflectionMode=DefaultReflectionMode.Skybox;RenderSettings.defaultReflectionResolution=256;RenderSettings.reflectionIntensity=1;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;
            skyCommands=new CommandBuffer{name="Amherst day sky"};
            faceBlock=new MaterialPropertyBlock();
            starMaterial=new Material(starShader);
            moonMaterial=new Material(starShader);moonMaterial.SetFloat("_Moon",1);
            starMesh=StarField(2600);
            moonMesh=SkyQuads("Amherst moon",1);
            MoonMesh();
            dayClearSeen=clearDay;
            dayRate=Valley.Testing?0:HoursPerSecond;
            Valley.ClockOwned=true;
            dayReady=true;
        }
        partial void LightStart(){
            if(!dayReady)return;
            dayStarted=true;dayClearSeen=clearDay;
            Debug.Log(FormattableString.Invariant($"AMHERST light ready: stars {starCount}, sky sources 3, cube {skyCube.width}, hour {dayHour:F2}"));
        }
        partial void LightLoad(Valley.Store store){
            if(!dayReady)return;
            dayHour=Mathf.Repeat(store.GetFloat("light.hour",dayHour),24);hourBlend=1;daySnap=true;
            DayStep(0);
        }
        partial void LightSave(Valley.Store store){
            if(dayReady)store.SetFloat("light.hour",hourBlend<1?Mathf.Repeat(hourFrom+hourSpan,24):dayHour);
        }
        partial void LightPreset(ref bool handled){
            if(!dayReady)return;
            handled=true;
            // The T key still flips clearDay; this system never leaves it flipped, so a flip means "next time of day".
            if(dayStarted&&clearDay!=dayClearSeen){
                clearDay=dayClearSeen;
                float from=hourBlend<1?Mathf.Repeat(hourFrom+hourSpan,24):dayHour;
                int next=0;
                for(int i=0;i<DaySteps.Length;i++)if(DaySteps[i]>from+.2f){next=i;break;}
                BlendHour(DaySteps[next]);
                Tell(DayStepNames[next],2.2f);
            }
            skyDirty=true;townWeather=-1;
            DayStep(0);
        }
        partial void LightLate(float dt){
            if(!dayReady)return;
            DayStep(dt);
            RainMailShade();
            DrawNightSky();
        }
        partial void LightDispose(){
            Shader.SetGlobalFloat(CycleId,0);
            Shader.SetGlobalFloat(TownLight.NitsId,1);
            Valley.ClockOwned=false;dayReady=false;
            if(skyCube!=null){skyCube.Release();Destroy(skyCube);}
            if(skyBlend!=null)Destroy(skyBlend);
            if(skyBox!=null)Destroy(skyBox);
            if(starMaterial!=null)Destroy(starMaterial);
            if(moonMaterial!=null)Destroy(moonMaterial);
            if(starMesh!=null)Destroy(starMesh);
            if(moonMesh!=null)Destroy(moonMesh);
            skyCommands?.Release();
        }
        void BlendHour(float goal){hourFrom=dayHour;hourSpan=Mathf.Repeat(goal-dayHour,24);hourBlend=0;}
        void ReadTuning(){
            var line=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(line,"-lightTune");
            if(at<0||at+1>=line.Length)return;
            foreach(var item in line[at+1].Split(',')){
                var pair=item.Split('=');
                if(pair.Length!=2||!float.TryParse(pair[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float v))continue;
                if(pair[0]=="moon")tuneMoon=v;else if(pair[0]=="gain")tuneGain=v;
                else if(pair[0]=="nightSky")tuneNightSky=v;else if(pair[0]=="nightFill")tuneNightFill=v;
            }
        }

        // ---- curves ----
        static float Ramp(float a,float b,float x){float t=Mathf.Clamp01((x-a)/(b-a));return t*t*(3-2*t);}
        // Unit world vector (x east, y up, z north) of a body at the given hour angle.
        static Vector3 SkyVector(float hoursFromTransit,float declination){
            float h=hoursFromTransit*15*Mathf.Deg2Rad;
            float cd=Mathf.Cos(declination),sd=Mathf.Sin(declination),cl=Mathf.Cos(Latitude),sl=Mathf.Sin(Latitude);
            return new Vector3(-cd*Mathf.Sin(h),sl*sd+cl*cd*Mathf.Cos(h),cl*sd-sl*cd*Mathf.Cos(h));
        }
        // A stylised near-full moon: highest half an hour after midnight.
        Vector3 MoonVector()=>SkyVector(dayHour-.5f,12*Mathf.Deg2Rad);

        void DayStep(float dt){
            float real=Mathf.Min(Valley.RealDt,.1f);
            if(Valley.TakeHour(out float wanted,out bool snap)){
                if(snap){dayHour=wanted;hourBlend=1;daySnap=true;}else BlendHour(wanted);
            }
            if(Mathf.Abs(rain-dayRainSeen)>.5f)daySnap=true;
            dayRainSeen=rain;
            if(hourBlend<1){
                hourBlend=Mathf.Min(1,hourBlend+real/2.5f);
                dayHour=Mathf.Repeat(hourFrom+hourSpan*Mathf.SmoothStep(0,1,hourBlend),24);
            }else dayHour=Mathf.Repeat(dayHour+dt*dayRate,24);

            var goal=new Vector4(weather==0?1:0,weather==1?1:0,weather==2?1:0,weather==3?1:0);
            skyMix=daySnap?goal:Vector4.MoveTowards(skyMix,goal,real/2.5f*1.415f);
            float fair=skyMix.x,shower=skyMix.z,mist=skyMix.w,grey=Mathf.Clamp01(1-fair);

            var sunAt=SkyVector(dayHour-SolarNoon,Declination);
            float el=Mathf.Asin(Mathf.Clamp(sunAt.y,-1,1))*Mathf.Rad2Deg;
            sunElevation=el;
            var moonAt=MoonVector();
            float night=1-Ramp(-10,1,el);
            float dusk=1-Ramp(0,10,Mathf.Abs(el-1));
            float dawnMist=(dayHour<SolarNoon?1:0)*Ramp(4.5f,6.3f,dayHour)*(1-Ramp(7.6f,9.4f,dayHour))*(1-mist)*(1-shower*.6f);

            // One directional light: the sun until it is below the horizon, then the moon. Both are dark at the switch.
            bool byDay=el>-2.5f;
            float strength;
            Vector3 toward;
            // TownLight says what sun and sky give at this height, and how bright the picture may be. All light is divided by that.
            var day=TownLight.At(sunAt,grey,Mathf.Lerp(1,.6f,shower)*Mathf.Lerp(1,.8f,mist));
            dayNits=day.Nits/tuneGain;dayExposure=Mathf.Log(dayNits,2);
            Shader.SetGlobalFloat(TownLight.NitsId,dayNits);
            if(byDay){
                toward=Lifted(sunAt,4.5f);
                sun.intensity=day.SunLux/Mathf.PI/dayNits*Ramp(-2.5f,-.5f,el);
                sun.color=day.SunColor;
                strength=Ramp(-2.5f,2,el)*Mathf.Lerp(1,.28f,grey);
            }else{
                toward=Lifted(moonAt,14);
                sun.intensity=tuneMoon*(softNight?1.5f:1)*Ramp(-2.5f,-8,el)*Mathf.Lerp(1,.95f,grey)/Mathf.PI/dayNits;
                sun.color=softNight?new Color(.68f,.79f,1):new Color(.55f,.7f,1);
                strength=Ramp(-2.5f,-8,el)*Mathf.Lerp(.75f,.2f,grey);
            }
            sun.transform.rotation=Quaternion.LookRotation(-toward,Vector3.up);
            sun.shadowStrength=strength;

            // The disc is far brighter than the picture can show; forty times white is enough to glow.
            bake[8]=sunAt;bake[9]=(Vector4)(day.SunColor.linear*(40*fair*Ramp(-.6f,.4f,el)));
            SkyRecipe(el,sunAt,fair,grey,shower,mist,night,dusk,day.SkyLux/dayNits);
            BakeSky(1,real);

            float low=1-Ramp(8,24,el);
            float dark=Ramp(2,-8,el);
            // The night was drawn for more fill than its sky gives.
            bounceLight.intensity.Override(Mathf.Lerp(1,tuneNightFill,dark));

            float density=fair/1300+skyMix.y/1060+shower/375+mist/113;
            density+=dawnMist*(1f/520-1f/1300);density*=G15.Get("fog",1);

            // The eye takes the light of the hour as white, most of it by day; a low sun stays warm.
            float warmth=(Valley.Off("autumnlight")?Mathf.Lerp(-21,2,low):Mathf.Lerp(3,30,low))+G15.Get("warm",0);
            whiteBalance.temperature.Override(Mathf.Lerp(warmth,0,Mathf.Max(dark,grey)));
            whiteBalance.tint.Override(Mathf.Lerp(-6.1f,0,Mathf.Max(low,Mathf.Max(dark,grey))));
            // Compensate after lighting so the sky, lamps and Surface Cache stay in the same units.
            float daylightEV=Mathf.Lerp(.95f,.7f,low)*fair*Ramp(-4,6,el);
            grading.postExposure.Override(Valley.Off("hourexposure")?0:daylightEV+G15.Get("evnight",.1f)*dark+G15.Get("evday",0));
            grading.contrast.Override(Valley.Off("streetcontrast")?0:Mathf.Lerp(18*fair,9,dark)+G15.Get("contrast",0));
            grading.saturation.Override(Mathf.Lerp(-6*shower-8*mist,softNight?-30:-18,dark)+G15.Get("satur",0));

            shade.shadows.Override(new Vector4(1,1,1,Valley.Off("shadecontrast")?.16f*(1-dark):0));

            var haze=Color.Lerp(new Color(.62f,.72f,.84f),new Color(.78f,.62f,.5f),low);
            haze=haze*fair+new Color(.6f,.64f,.69f)*skyMix.y+new Color(.47f,.51f,.55f)*shower+new Color(.66f,.69f,.71f)*mist;
            var nightHaze=Color.Lerp(new Color(.035f,.045f,.07f),new Color(.05f,.052f,.058f),grey);
            var fogColor=Color.Lerp(haze,nightHaze,night);fogColor.a=1;

            Valley.Hour=dayHour;Valley.Night=night;Valley.Dusk=dusk;
            Valley.SunDir=byDay?sunAt:moonAt;
            Valley.FogColor=fogColor;Valley.FogDensity=density;
            RenderSettings.fogColor=fogColor.gamma;RenderSettings.fogDensity=density;
            // Street lenses and lit interiors follow the existing evening switch.
            bool lamps=el<(lampsOn?2.3f:1.7f);
            bool switched=lamps!=lampsOn;
            lampsOn=lamps;
            clearDay=!lamps;dayClearSeen=clearDay;
            Shader.SetGlobalFloat(CycleId,1);
            climateClock+=real;
            var light=-sun.transform.forward;
            if(town!=null&&(daySnap||townWeather!=weather||switched||townLamps!=lamps||(climateClock>.5f&&Vector3.Dot(light,townSun)<.99999f))){
                townWeather=weather;townLamps=lamps;townSun=light;climateClock=0;
                town.Sky(skyCube,clearDay,weather,light);
                CabinSky();
                if(daySnap||switched)LightingChanged(false);
            }
            daySnap=false;
        }
        // The body's direction, kept at least 'degrees' above the horizon so shadows stay finite.
        static Vector3 Lifted(Vector3 v,float degrees){
            float min=Mathf.Sin(degrees*Mathf.Deg2Rad);
            // Smooth floor: no kink as the body crosses the limit.
            float y=.5f*(v.y+min+Mathf.Sqrt((v.y-min)*(v.y-min)+.004f));
            var flat=new Vector2(v.x,v.z);
            flat=flat.sqrMagnitude<1e-6f?Vector2.up:flat.normalized;
            float r=Mathf.Sqrt(Mathf.Max(0,1-y*y));
            return new Vector3(flat.x*r,y,flat.y*r);
        }

        // ---- sky ----
        // All colours are in "screen" space: the value that reaches the tonemapper, before the cube's scale.
        void SkyRecipe(float el,Vector3 sunAt,float fair,float grey,float shower,float mist,float night,float dusk,float light){
            // light: what the sky gives level ground, on the picture's own scale. Each photograph is set to give that much.
            float golden=1-Ramp(14,26,el);
            bake[0]=Vector4.one*(G15.Get("skyphoto",.8f)*light*fair*(1-golden)/TownLight.HighLight);
            bake[1]=Vector4.one*(G15.Get("skylow",.6f)*light*fair*golden/TownLight.LowLight);
            // Cosine-weighted integral of the visible cap of the sunless EXR, in linear Rec.709.
            bake[2]=Vector4.one*(light*grey/(storeOvercast?1.787f:TownLight.GreyLight));
            bake[2].w=storeOvercast?1.05f:0;
            // Each clear sky stands where its hours need the sun: the high one south, the low one east or west.
            bool morning=dayHour<SolarNoon;
            var side=TownLight.SunAt(morning?8.4f:16.8f);
            skyBlend.SetVector("_Turn",new Vector4(TownLight.HighSunAt-.25f,TownLight.LowSunAt+Mathf.Atan2(side.z,side.x)/(2*Mathf.PI),0,0));

            // Blue hour peaks when the sun is about five degrees down, night is complete at thirteen.
            float blue=Ramp(3,-3,el)*(1-Ramp(-7,-14,el));
            float deep=Ramp(-7,-14,el);
            var zenith=new Vector3(.055f,.11f,.3f)*blue+new Vector3(.0085f,.0145f,.034f)*(deep*tuneNightSky);
            var horizon=new Vector3(.27f,.24f,.32f)*blue+new Vector3(.024f,.036f,.064f)*(deep*tuneNightSky);
            var flatZenith=new Vector3(.09f,.1f,.13f)*blue+new Vector3(.027f,.030f,.038f)*(deep*tuneNightSky);
            var flatHorizon=new Vector3(.14f,.145f,.17f)*blue+new Vector3(.040f,.042f,.048f)*(deep*tuneNightSky);
            // Clear air in front of the photograph: it is nearly black away from its sun.
            float air=light*fair*G15.Get("skyair",1);
            bake[3]=Vector3.Lerp(zenith,flatZenith,grey)*.7f+new Vector3(.07f,.12f,.2f)*air;
            bake[4]=Vector3.Lerp(horizon,flatHorizon,grey)*.7f+Vector3.Lerp(new Vector3(.15f,.21f,.27f),new Vector3(.3f,.22f,.16f),golden)*air;
            float glow=(1-Ramp(2,11,Mathf.Abs(el+1.5f)))*(1-grey*.9f);
            bake[5]=(morning?new Vector3(1.15f,.5f,.34f):new Vector3(1.6f,.55f,.12f))*(.7f*glow);
            var flat=new Vector2(sunAt.x,sunAt.z).normalized;
            bake[6]=new Vector4(flat.x,0,flat.y,0);
            bake[7]=new Vector4(Mathf.Lerp(.8f,.45f,grey),0,0,0);
        }
        void BakeSky(float scale,float real){
            float change=0;
            for(int i=0;i<7;i++){
                var d=bake[i]-baked[i];
                float size=Mathf.Abs(d.x)+Mathf.Abs(d.y)+Mathf.Abs(d.z);
                // Night gradients are tiny numbers: weigh them up so they are not left stale.
                change+=i==3||i==4?size*8:i==6?size*(bake[5].x+.02f):size;
            }
            change+=Mathf.Abs(scale-baked[7].y)*.5f+Mathf.Abs(bake[7].x-baked[7].x);
            bool all=daySnap||skyDirty;
            // The disc moves on by a twentieth of a degree. That changes the picture, not the light of the sky.
            float disc=Mathf.Max(bake[9].x,baked[9].x)>.01f?((Vector3)(bake[8]-baked[8])).magnitude*7:0;
            ambientClock+=real;
            if(faceNext<0&&(all||change>.006f||disc>.006f)){
                ambientDrift+=change;
                for(int i=0;i<10;i++)baked[i]=bake[i];
                baked[7].y=scale;
                faceNext=0;
            }
            if(faceNext>=0){
                // Small steps go one face a frame; jumps and quick blends redraw the whole cube.
                int count=all||change>.05f?6:1;
                if(all){for(int i=0;i<10;i++)baked[i]=bake[i];baked[7].y=scale;faceNext=0;}
                for(int i=0;i<7;i++)skyBlend.SetVector(BakeIds[i],baked[i]);
                skyBlend.SetFloat(BakeIds[7],baked[7].x);
                skyBlend.SetVector(BakeIds[8],baked[8]);skyBlend.SetVector(BakeIds[9],baked[9]);
                skyBlend.SetFloat(ScaleId,baked[7].y);
                skyCommands.Clear();
                for(int i=0;i<count&&faceNext<6;i++,faceNext++){
                    faceBlock.SetFloat(FaceId,faceNext);
                    skyCommands.SetRenderTarget(skyCube,0,(CubemapFace)faceNext);
                    skyCommands.DrawProcedural(Matrix4x4.identity,skyBlend,0,MeshTopology.Triangles,3,1,faceBlock);
                }
                if(faceNext>=6){skyCommands.GenerateMips(skyCube);faceNext=-1;}
                Graphics.ExecuteCommandBuffer(skyCommands);
            }
            // Ambient light and reflections are re-convolved only when the sky has really moved.
            // On Metal the re-convolution reads the sky back and halts the card, so while time passes
            // reflections take the live sky cube itself; bounced light looks at the sky on its own.
            bool live=G15.Get("skyLive",1)>0;
            if(live&&RenderSettings.customReflectionTexture!=skyCube){
                RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflectionTexture=skyCube;
            }
            if(all||(faceNext<0&&ambientDrift>.04f&&ambientClock>1.5f)){
                // Surface Cache looks at the sky again when its material changes, not when the cube in it does.
                if(all||G15.Get("skyAgain",1)>0)skyBox.SetFloat(SkyExposureId,skyBox.GetFloat(SkyExposureId)>1?1:1.0001f);
                if(Valley.Testing)Debug.Log($"AMHERST sky read again at {Time.realtimeSinceStartupAsDouble:F2} drift {ambientDrift:F3}");
                if(!live||all||gfx15.gi==0&&Time.unscaledTime-ambientRead>20){ambientRead=Time.unscaledTime;DynamicGI.UpdateEnvironment();}
                ambientDrift=0;ambientClock=0;
            }
            skyDirty=false;
        }

        // ---- stars and moon ----
        const float SkyRadius=5200;
        static Mesh SkyQuads(string name,int count){
            var mesh=new Mesh{name=name};
            if(count*4>65000)mesh.indexFormat=IndexFormat.UInt32;
            return mesh;
        }
        Mesh StarField(int count){
            var mesh=SkyQuads("Amherst stars",count);
            var p=new Vector3[count*4];var uv=new Vector2[count*4];var size=new Vector2[count*4];
            var col=new Color[count*4];var index=new int[count*6];
            for(int i=0;i<count;i++){
                float y=Valley.Hash01(i,101)*2-1,a=Valley.Hash01(i,102)*Mathf.PI*2,r=Mathf.Sqrt(1-y*y);
                var dir=new Vector3(r*Mathf.Cos(a),y,r*Mathf.Sin(a));
                // Many faint, few bright.
                float m=Mathf.Pow(Valley.Hash01(i,103),7);
                float warmth=Valley.Hash01(i,104);
                var c=Color.Lerp(new Color(.72f,.82f,1),new Color(1,.86f,.66f),warmth)*(.09f+1.25f*m);
                c.a=1;
                float px=1.15f+1.3f*m;
                for(int k=0;k<4;k++){
                    int v=i*4+k;
                    p[v]=dir*SkyRadius;col[v]=c;size[v]=new Vector2(px,0);
                    uv[v]=new Vector2((k==1||k==2)?1:-1,k>=2?1:-1);
                }
                int t=i*6,b=i*4;
                index[t]=b;index[t+1]=b+1;index[t+2]=b+2;index[t+3]=b;index[t+4]=b+2;index[t+5]=b+3;
            }
            mesh.vertices=p;mesh.uv=uv;mesh.uv2=size;mesh.colors=col;mesh.triangles=index;
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*SkyRadius*2.1f);
            mesh.UploadMeshData(true);
            starCount=count;
            return mesh;
        }
        void MoonMesh(){
            var p=new Vector3[4];var uv=new Vector2[4];var size=new Vector2[4];var col=new Color[4];
            for(int k=0;k<4;k++){
                uv[k]=new Vector2((k==1||k==2)?1:-1,k>=2?1:-1);
                col[k]=new Color(1.05f,1.02f,.93f,1);size[k]=new Vector2(12*3.2f,0);
            }
            moonMesh.vertices=p;moonMesh.uv=uv;moonMesh.uv2=size;moonMesh.colors=col;
            moonMesh.triangles=new[]{0,1,2,0,2,3};
            moonMesh.bounds=new Bounds(Vector3.zero,Vector3.one*200);
        }
        void DrawNightSky(){
            if(lens==null)return;
            float clear=skyMix.x*(1-Mathf.Clamp01(rain*3));
            float stars=Ramp(-5,-12,sunElevation)*clear;
            var eye=lens.transform.position;
            if(stars>.002f){
                starMaterial.SetFloat(FadeId,stars);
                // The sky turns about the pole, due north at the latitude's height.
                var pole=new Vector3(0,Mathf.Sin(Latitude),Mathf.Cos(Latitude));
                var args=new RenderParams(starMaterial){camera=lens,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,
                    worldBounds=new Bounds(eye,Vector3.one*SkyRadius*2.1f)};
                Graphics.RenderMesh(args,starMesh,0,Matrix4x4.TRS(eye,Quaternion.AngleAxis(-dayHour*15.04f,pole),Vector3.one));
            }
            var moonAt=MoonVector();
            float moon=Ramp(1,-5,sunElevation)*Mathf.Clamp01(clear+skyMix.y*.06f)*Ramp(-.01f,.05f,moonAt.y);
            if(moon>.002f){
                moonMaterial.SetFloat(FadeId,moon);
                var at=eye+moonAt*SkyRadius;
                var args=new RenderParams(moonMaterial){camera=lens,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,
                    worldBounds=new Bounds(at,Vector3.one*400)};
                Graphics.RenderMesh(args,moonMesh,0,Matrix4x4.Translate(at));
            }
        }

        // ---- probe: -detail -dayProbe ----
        // Runs the clock at one game hour per second for 30 s from 16:00, then steps T and weather,
        // logging once a second and checking every frame for jumps.
        IEnumerator DayProbe(){
            Directory.CreateDirectory(TestFolder);
            if(auditTarget==null){auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);lens.targetTexture=auditTarget;}
            mute=true;
            yield return Settle(30);
            if(!dayReady){Debug.LogError("AMHERST failed light probe: cycle not running");Application.Quit(3);yield break;}
            Valley.RequestHour(16,true);Valley.RequestWeather(0,true);
            // Look north-east from the street so both sky and ground show.
            Jump(0);yield return Settle(30);
            dayRate=1;
            float began=Time.unscaledTime,nextLog=0,nextShot=0;
            float lastEv=dayExposure,lastLux=sun.intensity,worstEv=0,worstLux=0,worstHour=0,lastHour=dayHour;
            int frames=0,shots=0;
            while(Time.unscaledTime-began<30){
                yield return null;
                frames++;
                float t=Time.unscaledTime-began;
                float dEv=Mathf.Abs(dayExposure-lastEv);
                float dLux=Mathf.Abs(sun.intensity-lastLux);
                float dHour=Mathf.Repeat(dayHour-lastHour,24);
                worstEv=Mathf.Max(worstEv,dEv);worstLux=Mathf.Max(worstLux,dLux);worstHour=Mathf.Max(worstHour,dHour);
                lastEv=dayExposure;lastLux=sun.intensity;lastHour=dayHour;
                if(t>=nextLog){
                    nextLog+=1;
                    ProbeLine("run",t);
                }
                if(t>=nextShot&&shots<10){
                    nextShot+=3;
                    yield return Shot("probe-"+shots.ToString("00")+"-h"+Mathf.RoundToInt(dayHour*10));
                    shots++;
                }
            }
            Debug.Log(FormattableString.Invariant($"AMHERST light probe frames {frames} worst per-frame step: hour {worstHour:F3} ev {worstEv:F3} exposed-light {worstLux:F3}"));
            // T key path: flip clearDay as the key handler does, and watch the blend.
            dayRate=0;
            Valley.RequestHour(12.5f,true);yield return Settle(20);
            for(int press=0;press<5;press++){
                clearDay=!clearDay;LightingPreset();
                float start=Time.unscaledTime,big=0,first=dayHour,blendSeconds=0;lastHour=dayHour;
                int blendFrames=0;
                while(hourBlend<1&&Time.unscaledTime-start<30){
                    yield return null;
                    blendFrames++;blendSeconds+=Mathf.Min(Valley.RealDt,.1f);
                    big=Mathf.Max(big,Mathf.Repeat(dayHour-lastHour,24));lastHour=dayHour;
                }
                Debug.Log(FormattableString.Invariant($"AMHERST light probe T press {press+1}: hour {first:F2} to {dayHour:F2} frames {blendFrames} blend {blendSeconds:F2} s wall {Time.unscaledTime-start:F2} s largest step {big:F3} h elevation {sunElevation:F1} night {Valley.Night:F2}"));
                yield return Settle(6);
                yield return Shot("probe-T"+(press+1));
            }
            Valley.RequestHour(12.5f,true);yield return Settle(20);
            ChangeWeather(1);
            float w=Time.unscaledTime,half=-1,full=-1;
            float played=0;
            while(full<0&&Time.unscaledTime-w<30){
                yield return null;
                played+=Mathf.Min(Valley.RealDt,.1f);
                if(half<0&&skyMix.y>.5f)half=played;
                if(skyMix.y>.999f)full=played;
            }
            Debug.Log(FormattableString.Invariant($"AMHERST light probe weather blend fair to overcast: half {half:F2} s full {full:F2} s"));
            // Where the sun sets, the moon and the stars: fixed cameras looking up from the street.
            ChangeWeather(0);
            yield return SkyView("dusk-west",18.4f,0,SkyVector(18.15f-SolarNoon,Declination));
            yield return SkyView("dusk-late-west",18.75f,0,SkyVector(18.15f-SolarNoon,Declination));
            yield return SkyView("dawn-east",6.8f,0,SkyVector(7.1f-SolarNoon,Declination));
            yield return SkyView("moon",22,0,Vector3.zero);
            yield return SkyView("stars-north",23,0,new Vector3(0,.5f,.86f));
            yield return SkyView("rain-moon",22,2,Vector3.zero);
            ReleaseCamera();
            Debug.Log("AMHERST light probe passed");
        }
        // A zero direction means "look at the moon".
        IEnumerator SkyView(string name,float hour,int sky,Vector3 toward){
            Valley.RequestHour(hour,true);Valley.RequestWeather(sky,true);
            yield return Settle(10);
            if(toward==Vector3.zero)toward=MoonVector();
            // Keep trees in the lower part of the frame.
            var view=new Vector3(toward.x,Mathf.Clamp(toward.y+.02f,.22f,.8f),toward.z).normalized;
            var eye=lens.transform.position+Vector3.up*6;
            HoldCamera(eye,eye+view*100,62);
            float start=Time.unscaledTime;
            while(Time.unscaledTime-start<2.5f)yield return null;
            ProbeLine(name,0);
            yield return new WaitForEndOfFrame();
            // Not Shot(): an overcast night sky is legitimately one flat colour.
            var image=CaptureView();
            File.WriteAllBytes(Path.Combine(TestFolder,"sky-"+name+".png"),image.EncodeToPNG());
            Destroy(image);
        }
        void ProbeLine(string tag,float t){
            Debug.Log(FormattableString.Invariant($"AMHERST light probe {tag} t {t:F1} hour {Valley.Hour:F2} night {Valley.Night:F2} dusk {Valley.Dusk:F2} elevation {sunElevation:F1} ev {dayExposure:F2} lux {sun.intensity:F0} shadow {sun.shadowStrength:F2} lamps {(lampsOn?1:0)} fog {Valley.FogDensity:F5}"));
        }
    }
}
