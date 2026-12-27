using System;
using System.Collections;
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

        float dayHour=16.75f,dayRate,hourFrom,hourSpan,hourBlend=1;
        Vector4 skyMix=new Vector4(1,0,0,0);      // fair, overcast, rain, valley fog
        float dayRainSeen,sunElevation,dayExposure,dayNits=1,climateClock;
        int townWeather=-1,starCount;
        bool dayReady,daySnap=true,dayStarted,dayClearSeen,lampsOn,townLamps;
        Vector3 townSun;

        ReflectionProbe skyProbe;
        int skyTicket=-1;
        float ambientRead,mirrorClock;
        Material clearSky,greySky,starMaterial,moonMaterial;
        Texture townSky;
        Mesh starMesh,moonMesh;
        static readonly int SkyExposureId=Shader.PropertyToID("_Exposure"),FadeId=Shader.PropertyToID("_Fade"),CycleId=Shader.PropertyToID("_ValleyCycle");

        partial void LightRig(){
            // Unity's own skies: Skybox/Procedural follows the sun light, Skybox/Cubemap shows a photographed grey sky.
            var clear=Resources.Load<Material>("TownLight/ClearSky");var grey=Resources.Load<Material>("TownLight/GreySky");
            var starShader=Resources.Load<Shader>("NightSky");
            if(clear==null||grey==null||starShader==null){Debug.LogError("AMHERST light: sky resources missing");return;}
            clearSky=new Material(clear);greySky=new Material(grey);
            RenderSettings.skybox=clearSky;RenderSettings.ambientMode=AmbientMode.Skybox;RenderSettings.ambientIntensity=1;
            RenderSettings.defaultReflectionMode=DefaultReflectionMode.Skybox;RenderSettings.reflectionIntensity=1;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;
            // What everything mirrors: the sky alone, taken by one of Unity's reflection probes, which also blurs it by roughness.
            // The probe itself touches nothing; its picture is the default reflection, and the street probes (Wet18.cs) go before it.
            var probeObject=new GameObject("Sky probe");probeObject.transform.SetParent(transform,false);probeObject.transform.position=Vector3.down*3000;
            skyProbe=probeObject.AddComponent<ReflectionProbe>();
            skyProbe.mode=ReflectionProbeMode.Realtime;skyProbe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
            skyProbe.clearFlags=ReflectionProbeClearFlags.Skybox;skyProbe.cullingMask=0;skyProbe.hdr=true;skyProbe.resolution=512;
            skyProbe.size=Vector3.one*.01f;skyProbe.nearClipPlane=.3f;skyProbe.farClipPlane=10;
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
            Debug.Log(FormattableString.Invariant($"AMHERST light ready: stars {starCount}, sky {clearSky.shader.name}, hour {dayHour:F2}"));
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
            townWeather=-1;daySnap=true;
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
            if(skyProbe!=null)Destroy(skyProbe.gameObject);
            if(clearSky!=null)Destroy(clearSky);
            if(greySky!=null)Destroy(greySky);
            if(starMaterial!=null)Destroy(starMaterial);
            if(moonMaterial!=null)Destroy(moonMaterial);
            if(starMesh!=null)Destroy(starMesh);
            if(moonMesh!=null)Destroy(moonMesh);
        }
        void BlendHour(float goal){hourFrom=dayHour;hourSpan=Mathf.Repeat(goal-dayHour,24);hourBlend=0;}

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

        // Stops of Post Exposure over the sun's height in degrees, set so the shaded street stays readable at every hour.
        static readonly AnimationCurve ExposureByHeight=new AnimationCurve(new Keyframe(-9,.5f),new Keyframe(-2.5f,2.6f),new Keyframe(1,3.2f),
            new Keyframe(5,3.1f),new Keyframe(10,2.6f),new Keyframe(20,1.6f),new Keyframe(39,1));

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

            // One directional light: the sun until it is below the horizon, then the moon. Both are dark at the switch.
            // 3.14 is the sun of Unity's Standard scene for URP, which uses the same sky; 5700 K that of the terrain sample.
            // Unity has no light by the hour, so the curves over the sun's height are ours: strength, warmth, the night sky and, as URP has no
            // automatic exposure, the Post Exposure of Color Adjustments.
            bool byDay=el>-2.5f;
            float open=Mathf.Lerp(1,.15f,grey);
            var toward=byDay?sunAt:moonAt;
            if(byDay){
                sun.intensity=Mathf.PI*Ramp(-1,4,el)*open;
                sun.colorTemperature=Mathf.Lerp(2500,5700,Ramp(-2,14,el));
            }else{
                sun.intensity=.8f*Ramp(-2.5f,-8,el)*open;
                sun.colorTemperature=8000;
            }
            sun.transform.rotation=Quaternion.LookRotation(-toward,Vector3.up);
            // Lamps and lit windows are given in candela and divided by this (LampLight, LitGlow.cs).
            // A longer exposure would brighten them too, so it is taken out here.
            dayExposure=ExposureByHeight.Evaluate(el);grading.postExposure.Override(dayExposure);
            dayNits=TownLight.At(sunAt,grey,Mathf.Lerp(1,.6f,shower)*Mathf.Lerp(1,.8f,mist)).Nits*Mathf.Pow(2,dayExposure);
            Shader.SetGlobalFloat(TownLight.NitsId,dayNits);

            // Surface Cache looks at the sky again by itself when the sun or a value of the sky material changes.
            float shown=Mathf.Lerp(.12f,1,Ramp(-2.5f,1,el));
            clearSky.SetFloat(SkyExposureId,1.3f*shown);
            greySky.SetFloat(SkyExposureId,Mathf.Lerp(1.3f,.8f,Mathf.Max(shower,mist))*Mathf.Lerp(.04f,1,Ramp(-6,8,el)));
            var sky=grey>.5f?greySky:clearSky;
            bool cut=RenderSettings.skybox!=sky;
            if(cut)RenderSettings.skybox=sky;
            MirrorSky(daySnap||cut,real);

            // Exponential fog with the density and colour of the terrain sample on a fair day.
            float density=fair*.0005f+skyMix.y/1060+shower/375+mist/113;
            var haze=new Color(.9292453f,.95911235f,1).linear*fair+new Color(.6f,.64f,.69f)*skyMix.y+new Color(.47f,.51f,.55f)*shower+new Color(.66f,.69f,.71f)*mist;
            var fogColor=Color.Lerp(new Color(.02f,.025f,.04f),haze*Mathf.Pow(2,1-dayExposure),Ramp(-6,8,el));fogColor.a=1;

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
            if(town!=null&&(daySnap||townWeather!=weather||switched||townLamps!=lamps||townSky!=skyProbe.texture||(climateClock>.5f&&Vector3.Dot(light,townSun)<.99999f))){
                townWeather=weather;townLamps=lamps;townSun=light;climateClock=0;townSky=skyProbe.texture;
                town.Sky(townSky,clearDay,weather,light);
                CabinSky();
                if(daySnap||switched)LightingChanged(false);
            }
            daySnap=false;
        }

        // A jump of the clock takes the sky at once. While time passes the probe draws one face or one blurred step a frame.
        void MirrorSky(bool now,float real){
            mirrorClock+=real;
            if(skyTicket>=0&&skyProbe.IsFinishedRendering(skyTicket))skyTicket=-1;
            if(now||skyTicket<0&&mirrorClock>3){
                skyProbe.timeSlicingMode=now?ReflectionProbeTimeSlicingMode.NoTimeSlicing:ReflectionProbeTimeSlicingMode.IndividualFaces;
                skyTicket=skyProbe.RenderProbe();mirrorClock=0;
            }
            var seen=skyProbe.texture;
            if(seen&&RenderSettings.customReflectionTexture!=seen){
                RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflectionTexture=seen;
            }
            // Ambient light reads the sky back and halts the card on Metal. Bounced light covers it, so only on a jump or without that.
            if(now||gfx15.gi==0&&Time.unscaledTime-ambientRead>20){ambientRead=Time.unscaledTime;DynamicGI.UpdateEnvironment();}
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
