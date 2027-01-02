using System;
using System.Collections;
using System.IO;
using UnityEngine;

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
        float haze32=1,sunElevation;
#endif
        float dayHour=16.75f,dayRate,hourFrom,hourSpan,hourBlend=1;
        Vector4 skyMix=new Vector4(1,0,0,0);      // fair, overcast, rain, valley fog
        float dayRainSeen;
        int townWeather=-1;
        bool dayReady,daySnap=true,dayStarted,dayClearSeen,lampsOn;

        LightRig rig;

        partial void LightRig(){
            if(rig==null){Debug.LogError("AMHERST light: rig missing");return;}
            dayClearSeen=clearDay;
            dayRate=Valley.Testing?0:HoursPerSecond;
            Valley.ClockOwned=true;
            dayReady=true;
        }
        partial void LightStart(){
            if(!dayReady)return;
            dayStarted=true;dayClearSeen=clearDay;
            Debug.Log(FormattableString.Invariant($"AMHERST light ready: sky {RenderSettings.skybox?.name ?? "none"}, hour {dayHour:F2}"));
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
        }
        partial void LightDispose(){
            Valley.ClockOwned=false;dayReady=false;
            if(rig!=null)Destroy(rig.gameObject);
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
        float MoonVisibility(float altitude){
            float clear=skyMix.x*(1-Mathf.Clamp01(rain*3));
            return Mathf.Clamp01(clear+skyMix.y*.06f)*Ramp(-.01f,.05f,altitude);
        }

        void DayStep(float dt){
            float real=Mathf.Min(Valley.RealDt,.1f);
            if(Valley.TakeHour(out float wanted,out bool snap)){
                if(snap){dayHour=wanted;hourBlend=1;daySnap=true;}else BlendHour(wanted);
            }
            float rainChange=Mathf.Abs(rain-dayRainSeen);
            if(rainChange>.5f)daySnap=true;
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
#if AMHERST_TESTS
            sunElevation=el;
#endif
            var moonAt=MoonVector();
            float night=1-Ramp(-10,1,el);
            float dusk=1-Ramp(0,10,Mathf.Abs(el-1));

            bool byDay=el>-2.5f;
            rig.Set(sunAt,moonAt,el,grey,Mathf.Max(shower,mist),MoonVisibility(moonAt.y));

            // Exponential fog; on a fair day hills a few miles off are still seen.
            float density=fair*.00028f+skyMix.y/1600+shower/450+mist/140;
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
            if(town!=null&&(daySnap||townWeather!=weather||switched)){
                townWeather=weather;
                town.Sky(rig.Environment,clearDay,weather,-sun.transform.forward);
                if(daySnap||switched)LightingChanged();
            }
            if(rainChange>0)CabinSky();
            daySnap=false;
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
            // Record clear and rainy skies above fixed street views.
            ChangeWeather(0);
            yield return SkyView("dusk-west",18.4f,0,SkyVector(18.15f-SolarNoon,Declination));
            yield return SkyView("dusk-late-west",18.75f,0,SkyVector(18.15f-SolarNoon,Declination));
            yield return SkyView("dawn-east",6.8f,0,SkyVector(7.1f-SolarNoon,Declination));
            var nightView=new Vector3(0,.5f,.86f);
            yield return SkyView("night-north",23,0,nightView);
            yield return SkyView("rain-night-north",23,2,nightView);
            ReleaseCamera();
            Debug.Log("AMHERST light probe passed");
        }
        IEnumerator SkyView(string name,float hour,int sky,Vector3 toward){
            Valley.RequestHour(hour,true);Valley.RequestWeather(sky,true);
            yield return Settle(10);
            // Keep trees in the lower part of the frame.
            var view=new Vector3(toward.x,Mathf.Clamp(toward.y+.02f,.22f,.8f),toward.z).normalized;
            var eye=lens.transform.position+Vector3.up*6;
            HoldCamera(eye,eye+view*100,62);
            float start=Time.unscaledTime;
            while(Time.unscaledTime-start<2.5f)yield return null;
            ProbeLine(name,0);
            yield return new WaitForEndOfFrame();
            // CaptureView also records very dark or even-toned skies.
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
