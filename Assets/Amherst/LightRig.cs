using UnityEngine;
using UnityEngine.Rendering;

// The light of the world outside, as the prefab Resources/TownLight/LightRig. Every value is set in the Inspector:
//   Sun     one directional light, which is the moon after dark
//   Day     global Volume with the look of the day; always on
//   Night   global Volume above it with Unity's night exposure; its weight fades in as the sun gets low
//   Sky     one of Unity's reflection probes that sees the sky alone, for everything that mirrors it
// DayCycle.cs says where the sun stands and how grey the sky is. Street lamps, windows and cars are lights of their own
// that follow the clock (NightLights.cs, NightHomes.cs, CarLamps.cs); nothing here knows about them.
namespace Amherst
{
    public sealed class LightRig:MonoBehaviour
    {
        public Light Sun;
        public Volume Day,Night;
        public ReflectionProbe Sky;
        public Material ClearSky,GreySky;
        [Header("Light")]
        public float SunIntensity=6.28f;
        public float MoonIntensity=.2f;
        public float SunKelvin=5700,SunsetKelvin=2500,MoonKelvin=8000;
        [Tooltip("What an overcast sky leaves of the sun")] public float Overcast=.15f;
        [Header("Sky")]
        public float ClearExposure=2.6f;
        public float GreyExposure=1.5f,RainExposure=1,NightExposure=.2f;
        [Tooltip("What is left of an overcast or rainy sky after dusk. Clouds take the same share at every hour, and a clear evening keeps a tenth of its light at 8 degrees")]
        public float GreyNight=.1f;
        [Header("Height of the sun in degrees at which Night begins and is complete")]
        public float NightFrom=6,NightFull=-3;
        [Header("Twilight of a clear sky")]
        [Tooltip("Thickness of the air the sun still lights at MoonUp. After sunset that is only the high, thin air: the blue hour")]
        public float DuskAir=.55f;
        [Tooltip("Sky at MoonUp, lit by the sun below the horizon")] public float DuskExposure=4.6f;
        [Tooltip("The same sky once the moon is its light. It ends in NightExposure at MoonFull")] public float DuskMoonExposure=.95f;

        // Heights of the sun. Civil twilight ends at -6 degrees: there sun and moon change places, and the sky is as bright and as blue with either.
        // Astronomical twilight ends at -18 degrees: until then the sky fades while the moon comes up.
        internal const float MoonUp=-6;
        const float MoonFull=-18;
        static readonly int Exposure=Shader.PropertyToID("_Exposure"),Air=Shader.PropertyToID("_AtmosphereThickness");
        Material clear,grey;
        int ticket=-1;
        float since;

        void Awake(){
            clear=new Material(ClearSky);grey=new Material(GreySky);
            RenderSettings.sun=Sun;RenderSettings.skybox=clear;
            RenderSettings.ambientMode=AmbientMode.Skybox;RenderSettings.ambientIntensity=1;
            RenderSettings.defaultReflectionMode=DefaultReflectionMode.Skybox;RenderSettings.reflectionIntensity=1;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;
        }
        void OnDestroy(){Destroy(clear);Destroy(grey);}

        // height: of the sun, in degrees. cloud: 0 fair to 1 overcast. rain: 0 to 1. now: the clock has jumped.
        internal void Set(Vector3 toSun,Vector3 toMoon,float height,float cloud,float rain,bool now,bool bounced){
            bool day=height>MoonUp;
            float open=Mathf.Lerp(1,Overcast,cloud);
            Sun.transform.rotation=Quaternion.LookRotation(day?-toSun:-toMoon,Vector3.up);
            Sun.intensity=(day?SunIntensity*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-1,4,height)):
                MoonIntensity*Mathf.SmoothStep(0,1,Mathf.InverseLerp(MoonUp,MoonFull,height)))*open;
            Sun.colorTemperature=day?Mathf.Lerp(SunsetKelvin,SunKelvin,Mathf.InverseLerp(-2,14,height)):MoonKelvin;
            Night.weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(NightFrom,NightFull,height));

            // The sky's own sun is the light above, so after dark, when that is the moon, the sky is turned down.
            float dusk=Mathf.InverseLerp(-1,MoonUp,height);
            clear.SetFloat(Exposure,day?Mathf.Lerp(ClearExposure,DuskExposure,dusk):Mathf.Lerp(DuskMoonExposure,NightExposure,Mathf.InverseLerp(MoonUp,MoonFull,height)));
            clear.SetFloat(Air,day?Mathf.Lerp(1,DuskAir,dusk):1);
            grey.SetFloat(Exposure,Mathf.Lerp(GreyExposure,RainExposure,rain)*Mathf.Lerp(GreyNight,1,Mathf.InverseLerp(-6,8,height)));
            var sky=cloud>.5f?grey:clear;
            if(RenderSettings.skybox!=sky){RenderSettings.skybox=sky;now=true;}
            Reflect(now,bounced);
        }
        // A jump of the clock takes the sky at once. While time passes the probe draws one face a frame, every three seconds.
        void Reflect(bool now,bool bounced){
            since+=Time.unscaledDeltaTime;
            if(ticket>=0&&Sky.IsFinishedRendering(ticket))ticket=-1;
            if(now||ticket<0&&since>3){
                Sky.timeSlicingMode=now?ReflectionProbeTimeSlicingMode.NoTimeSlicing:ReflectionProbeTimeSlicingMode.IndividualFaces;
                ticket=Sky.RenderProbe();since=0;
            }
            var seen=Sky.texture;
            if(seen&&RenderSettings.customReflectionTexture!=seen){
                RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflectionTexture=seen;
            }
            // Ambient light, for when bounced light is off. It halts the card on Metal, so only on a jump otherwise.
            if(now||!bounced&&Time.frameCount%1200==0)DynamicGI.UpdateEnvironment();
        }
    }
}
