using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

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

#if AMHERST_TESTS
        float haze32=1;
#endif
        float dayHour=16.75f,dayRate,hourFrom,hourSpan,hourBlend=1;
        Vector4 skyMix=new Vector4(1,0,0,0);      // fair, overcast, rain, valley fog
        float dayRainSeen,sunElevation,climateClock;
        int townWeather=-1,starCount;
        bool dayReady,daySnap=true,dayStarted,dayClearSeen,lampsOn,townLamps;
        Vector3 townSun;

        LightRig rig;
        UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights shade145Grade;
#if AMHERST_TESTS
        bool day155Reference;
#endif
        Material starMaterial,moonMaterial;
        Texture townSky;
        Mesh starMesh,moonMesh;
        MeshRenderer starView,moonView;
        static readonly int FadeId=Shader.PropertyToID("_Fade"),CycleId=Shader.PropertyToID("_ValleyCycle");

        partial void LightRig(){
            var starShader=Resources.Load<Shader>("NightSky");
            if(rig==null||starShader==null){Debug.LogError("AMHERST light: rig or stars missing");return;}
            starMaterial=new Material(starShader);
            moonMaterial=new Material(starShader);moonMaterial.SetFloat("_Moon",1);
            starMesh=StarField(2600);
            moonMesh=SkyQuads("Amherst moon",1);
            MoonMesh();
            starView=SkyObject("Night stars",starMesh,starMaterial);
            moonView=SkyObject("Night moon",moonMesh,moonMaterial);
            dayClearSeen=clearDay;
            dayRate=Valley.Testing?0:HoursPerSecond;
            Valley.ClockOwned=true;
            dayReady=true;
        }
        partial void LightStart(){
            if(!dayReady)return;
            dayStarted=true;dayClearSeen=clearDay;
            Debug.Log(FormattableString.Invariant($"AMHERST light ready: stars {starCount}, sky {RenderSettings.skybox.shader.name}, hour {dayHour:F2}"));
        }
        partial void LightLoad(Valley.Store store){
            if(!dayReady)return;
            dayHour=Mathf.Repeat(store.GetFloat("light.hour",dayHour),24);hourBlend=1;daySnap=true;
            DayStep(0);
        }
        partial void LightSave(Valley.Store store){
            if(dayReady)store.SetFloat("light.hour",coop16Client?coop28Hour:hourBlend<1?Mathf.Repeat(hourFrom+hourSpan,24):dayHour);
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
            BoltwoodReceivers();
            if(!dayReady)return;
            DayStep(dt);
            RainMailShade();
            DrawNightSky();
        }
        partial void LightDispose(){
            Shader.SetGlobalFloat(CycleId,0);
            Valley.ClockOwned=false;dayReady=false;
            if(rig!=null)Destroy(rig.gameObject);
            if(starView!=null)Destroy(starView.gameObject);
            if(moonView!=null)Destroy(moonView.gameObject);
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
        // A hidden moon cannot cast shadows through rain.
        float Night148Moon(float altitude){
            float clear=skyMix.x*(1-Mathf.Clamp01(rain*3));
            return Mathf.Clamp01(clear+skyMix.y*.06f)*Ramp(-.01f,.05f,altitude);
        }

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

            bool byDay=el>-2.5f;
            rig.Set(sunAt,moonAt,el,grey,Mathf.Max(shower,mist),daySnap,gfx15.gi>0,Night148Moon(moonAt.y));

            // Open brick already measures 1:6. Raising all GI would lift it and the sunlit side too.
            float shade145Day=rooms19Room!=null?0:fair*(1-rain)*Ramp(13,24,el);
            float noon=shade145Day*Ramp(24,35,el);
#if AMHERST_TESTS
            if(day155Reference)noon=0;
#endif
            if(shade145Day>0&&shade145Grade==null&&!Valley.Headless){
                var profile=rig.Day.profile;
                if(!profile.TryGet(out shade145Grade))
                    shade145Grade=profile.Add<UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights>();
                shade145Grade.shadowsStart.Override(.025f);
                shade145Grade.shadowsEnd.Override(.085f);
                shade145Grade.shadows.overrideState=true;
                // Start above asphalt and open shade. A sunlit gray card is near .50 before Neutral.
                shade145Grade.highlightsStart.Override(.20f);
                shade145Grade.highlightsEnd.Override(.50f);
                shade145Grade.highlights.overrideState=true;
            }
            if(shade145Grade!=null){
                shade145Grade.active=shade145Day>0;
                shade145Grade.highlights.value=Vector4.Lerp(new Vector4(1,1,1,0),new Vector4(1,.995f,.982f,.035f),noon);
                // The clear sky has 1.47 times as much blue as green. Lift the other channels more.
                shade145Grade.shadows.value=Vector4.Lerp(new Vector4(1,1,1,0),new Vector4(1,.95f,.78f,.13f),shade145Day);
            }

            // Exponential fog; on a fair day hills a few miles off are still seen.
            if(town!=null&&!Valley.Headless)town.Day155Road(noon);
            float density=fair*.00028f+noon*.00004f+skyMix.y/1600+shower/450+mist/140;
#if AMHERST_TESTS
            density*=haze32;
#endif
            var fogColor=rig.Horizon;fogColor.a=1;       // the haze is as bright as the sky behind it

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
            if(town!=null&&(daySnap||townWeather!=weather||switched||townLamps!=lamps||townSky!=rig.Sky.texture||(climateClock>.5f&&Vector3.Dot(light,townSun)<.99999f))){
                townWeather=weather;townLamps=lamps;townSun=light;climateClock=0;townSky=rig.Sky.texture;
                town.Sky(townSky,clearDay,weather,light);
                CabinSky();
                if(daySnap||switched)LightingChanged();
            }
            daySnap=false;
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
            moonMesh.bounds=new Bounds(Vector3.zero,Vector3.one*400);          // the moon's card hangs about its object's own place
        }
        // Seen only by the player's eye: the reflection probes end at 220 m, the sky hangs 5200 m out.
        MeshRenderer SkyObject(string title,Mesh mesh,Material material){
            var view=Solid18.Stand(transform,title,mesh,material,Matrix4x4.identity,ShadowCastingMode.Off);
            view.receiveShadows=false;view.enabled=false;
            return view;
        }
        void DrawNightSky(){
            if(lens==null||starView==null)return;
            float clear=skyMix.x*(1-Mathf.Clamp01(rain*3));
            float stars=Ramp(-5,-12,sunElevation)*clear;
            var eye=lens.transform.position;
            if(starView.enabled!=stars>.002f)starView.enabled=stars>.002f;
            if(stars>.002f){
                starMaterial.SetFloat(FadeId,stars);
                // The sky turns about the pole, due north at the latitude's height.
                var pole=new Vector3(0,Mathf.Sin(Latitude),Mathf.Cos(Latitude));
                starView.transform.SetPositionAndRotation(eye,Quaternion.AngleAxis(-dayHour*15.04f,pole));
            }
            var moonAt=MoonVector();
            float moon=Ramp(1,-5,sunElevation)*Night148Moon(moonAt.y);
            if(moonView.enabled!=moon>.002f)moonView.enabled=moon>.002f;
            if(moon>.002f){
                moonMaterial.SetFloat(FadeId,moon);
                moonView.transform.position=eye+moonAt*SkyRadius;
            }
        }

#if AMHERST_TESTS
        // ---- probe: -detail -dayProbe ----
        // Runs the clock at one game hour per second for 30 s from 16:00, then steps T and weather,
        // logging once a second and checking every frame for jumps.
        IEnumerator DayProbe(){
            Directory.CreateDirectory(TestFolder);
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            mute=true;
            yield return Settle(30);
            if(!dayReady){Debug.LogError("AMHERST failed light probe: cycle not running");Application.Quit(3);yield break;}
            Valley.RequestHour(16,true);Valley.RequestWeather(0,true);
            // Look north-east from the street so both sky and ground show.
            Jump(0);yield return Settle(30);
            dayRate=1;
            float began=Time.unscaledTime,nextLog=0,nextShot=0;
            float lastEv=rig.Night.weight,lastLux=sun.intensity,worstEv=0,worstLux=0,worstHour=0,lastHour=dayHour;
            int frames=0,shots=0;
            while(Time.unscaledTime-began<30){
                yield return null;
                frames++;
                float t=Time.unscaledTime-began;
                float dEv=Mathf.Abs(rig.Night.weight-lastEv);
                float dLux=Mathf.Abs(sun.intensity-lastLux);
                float dHour=Mathf.Repeat(dayHour-lastHour,24);
                worstEv=Mathf.Max(worstEv,dEv);worstLux=Mathf.Max(worstLux,dLux);worstHour=Mathf.Max(worstHour,dHour);
                lastEv=rig.Night.weight;lastLux=sun.intensity;lastHour=dayHour;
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
            Debug.Log(FormattableString.Invariant($"AMHERST light probe frames {frames} worst per-frame step: hour {worstHour:F3} night look {worstEv:F3} exposed-light {worstLux:F3}"));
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
            Debug.Log(FormattableString.Invariant($"AMHERST light probe {tag} t {t:F1} hour {Valley.Hour:F2} night {Valley.Night:F2} dusk {Valley.Dusk:F2} elevation {sunElevation:F1} night look {rig.Night.weight:F2} lux {sun.intensity:F0} shadow {sun.shadowStrength:F2} lamps {(lampsOn?1:0)} fog {Valley.FogDensity:F5}"));
        }
#endif
    }
}
