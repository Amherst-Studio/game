using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The light outside by the hour, in real units and with Unity's own parts: one directional light, a photographed skybox and
// bounced light from Surface Cache. Sun and sky follow the IES Lighting Handbook, exposure follows Krawczyk, Myszkowski and
// Seidel, 2005. Everything that gives light is divided by the global _TownNits, the brightness that shows as 1 on screen.
// At() is used by the running game (DayCycle.cs); the component lights the scene Light.unity in the editor.
namespace Amherst.Town
{
    [ExecuteAlways]
    public sealed class TownLight:MonoBehaviour {
        public const uint CrownLayer=1u<<1;                 // Rendering Layer 1, as Pieces.FoliageLayer: tree crowns, left out of the bounced light
        public static readonly int NitsId=Shader.PropertyToID("_TownNits");
        // Where the photographed sun stands across each picture, and the light the picture gives level ground without its sun.
        public const float HighSunAt=.595f,LowSunAt=.599f,HighLight=1.46f,LowLight=2.313f,GreyLight=4.04f;
        const float SunAboveAir=128000,FairClouds=.2f,Dust=.12f,Latitude=42.37f*Mathf.Deg2Rad,Declination=-8.5f*Mathf.Deg2Rad,SolarNoon=12.6f;
        public const float NightEv=8;                       // the eye does not open further than this

        public struct Day {
            public Color SunColor;                          // for Light.color
            public float SunLux,SkyLux,Nits;                // on a surface facing the sun; on level ground from the sky; shown as 1
            public float Sun=>SunLux/Mathf.PI/Nits;         // for Light.intensity: URP's Lit leaves out the 1/pi
        }
        // grey: 0 clear .. 1 overcast. dim: what rain or fog takes from an overcast sky.
        public static Day At(Vector3 toSun,float grey=0,float dim=1){
            float up=toSun.y,over=Mathf.Max(up,.02f);
            Color t=Mathf.CorrelatedColorTemperatureToRGB(5778);float k=up<=0?0:SunAboveAir/(.2126729f*t.r+.7151522f*t.g+.072175f*t.b);
            var lux=new Vector3(t.r*Mathf.Exp(-(.066f+Dust)/over),t.g*Mathf.Exp(-(.138f+Dust)/over),t.b*Mathf.Exp(-(.306f+Dust)/over))*(k*Mathf.Lerp(1,.03f,grey));
            float most=Mathf.Max(lux.x,Mathf.Max(lux.y,lux.z)),rise=Mathf.Max(up,0);
            float fair=Mathf.Lerp(800+15500*Mathf.Sqrt(rise),300+45000*rise,FairClouds),cover=(300+21000*rise)*dim;
            float sky=Mathf.Lerp(fair,cover,grey);
            if(up<0)sky*=Mathf.Pow(10,Mathf.Asin(up)*Mathf.Rad2Deg/2.4f);                    // twilight: ten times darker every 2.4 degrees
            float level=(.2126729f*lux.x+.7151522f*lux.y+.072175f*lux.z)*rise+sky,nits=.18f*level/Mathf.PI;
            return new Day{SunColor=most>0?new Color(lux.x/most,lux.y/most,lux.z/most).gamma:Color.white,SunLux=most,SkyLux=sky,
                Nits=nits/(.18f*Mathf.Max(Adapt(nits),.01f))+Mathf.Pow(2,NightEv)};
        }
        // Unity's Screen Space Reflection: wet roads and glass mirror what is on screen, the sky cube fills in the rest.
        public static void Mirrors(ScreenSpaceReflectionVolumeSettings mirrors){
            mirrors.mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesOnly);
            mirrors.clampReflectedColor.Override(true);mirrors.maxColorValue.Override(20);
            mirrors.minimumSmoothness.Override(.3f);mirrors.smoothnessFadeStart.Override(.45f);mirrors.maxRayLength.Override(60);
        }
        static float Adapt(float nits)=>(1.03f-2/(2+Mathf.Log10(nits+1)))/(1.03f-2/(2+Mathf.Log10(4101)));
        public static Vector3 SunAt(float hour){               // world: x east, y up, z north
            float t=(hour-SolarNoon)*15*Mathf.Deg2Rad,cd=Mathf.Cos(Declination),sd=Mathf.Sin(Declination),cl=Mathf.Cos(Latitude),sl=Mathf.Sin(Latitude);
            return new Vector3(-cd*Mathf.Sin(t),sl*sd+cl*cd*Mathf.Cos(t),cl*sd-sl*cd*Mathf.Cos(t)).normalized;
        }

        public Light Sun;
        public VolumeProfile Profile;
        [Tooltip("Photographed sky for a high sun, and for a sun below 22 degrees")] public Material HighSky,LowSky;
        [Range(5,20)] public float Hour=12.6f;
        Material sky;Material skyFrom;Vector3 drawn;
        void OnEnable(){drawn=Vector3.zero;Set();}
        void OnDisable(){if(sky)DestroyImmediate(sky);}
        void Update(){Set();}
        void Set(){
            if(!Sun||!HighSky||!LowSky)return;
            var at=SunAt(Hour);
            // A sky change makes Unity take the surroundings again, so only when the sun has moved half a degree.
            if(drawn!=Vector3.zero&&Vector3.Angle(at,drawn)<.5f)return;
            drawn=at;var day=At(at);Shader.SetGlobalFloat(NitsId,day.Nits);
            Sun.enabled=day.SunLux>0;Sun.intensity=day.Sun;Sun.color=day.SunColor;Sun.transform.rotation=Quaternion.LookRotation(-at);
            bool low=at.y<Mathf.Sin(22*Mathf.Deg2Rad);var from=low?LowSky:HighSky;
            if(!sky||skyFrom!=from){if(sky)DestroyImmediate(sky);sky=new Material(from){hideFlags=HideFlags.DontSave};skyFrom=from;}
            // Skybox/Panoramic shows picture x tint x 4.595 x exposure; a tint of .5 is .214 in linear light.
            sky.SetColor("_Tint",new Color(.5f,.5f,.5f,.5f));sky.SetFloat("_Exposure",day.SkyLux/day.Nits/(low?LowLight:HighLight)/(.21404f*4.59479f));
            float photo=-((low?LowSunAt:HighSunAt)-.5f)*360;sky.SetFloat("_Rotation",Mathf.Repeat(Mathf.Atan2(at.z,at.x)*Mathf.Rad2Deg-photo,360));
            RenderSettings.skybox=sky;RenderSettings.sun=Sun;RenderSettings.ambientMode=AmbientMode.Skybox;RenderSettings.ambientIntensity=1;DynamicGI.UpdateEnvironment();
        }
    }
}
