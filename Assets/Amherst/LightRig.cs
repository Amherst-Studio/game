using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The light of the world outside, as the prefab Resources/TownLight/LightRig. Every value is set in the Inspector:
//   Sun     one directional light, which is the moon after dark
//   Day     global Volume with the look of the day; always on
//   Night   global Volume above it with Unity's night exposure; its weight fades in as the sun gets low
//   Sky     one of Unity's reflection probes that sees the sky alone, for everything that mirrors it
//   Skybox  Unity's cubemap sky. Its pictures are photographs by Poly Haven (CC0) in Resources/TownLight/Skies, one for each
//           height of the sun, without the disc of the sun, which is the light above. In all of them a white card that lies
//           in the shade reads 1 and the sun stands in the same direction, so that the sky turns with ours.
// DayCycle.cs says where the sun stands and how grey the sky is. Street lamps, windows and cars are lights of their own
// that follow the clock (NightLights.cs, NightHomes.cs, CarLamps.cs); nothing here knows about them.
namespace Amherst
{
    public sealed class LightRig:MonoBehaviour
    {
        public Light Sun;
        public Volume Day,Night;
        public ReflectionProbe Sky;
        public Material Skybox;
        [Header("Light")]
        public float SunIntensity=3.6f;
        public float MoonIntensity=.8f;
        public float SunKelvin=5700,SunsetKelvin=2300,MoonKelvin=8000;
        [Tooltip("What an overcast sky leaves of the sun")] public float Overcast=.08f;
        [Header("Sky: how bright a white card in the shade is")]
        public float WhiteDay=.8f;
        public float WhiteLow=.85f,WhiteGold=.9f,WhiteDusk=.6f,WhiteNight=.05f,WhiteGrey=.8f,WhiteRain=.5f;
        [Tooltip("Degrees between the sun in the pictures and the x axis; Unity puts the middle column of a panorama at +z")] public float SkyTurn=90;
        [Header("Height of the sun in degrees at which Night begins and is complete")]
        public float NightFrom=6,NightFull=-3;
        internal Color Horizon{get;private set;}        // the haze of the far distance takes this colour

        const float MoonUp=-2.5f;                       // sun and moon change places here, when both are dark
        static readonly int Exposure=Shader.PropertyToID("_Exposure"),Rotation=Shader.PropertyToID("_Rotation"),Picture=Shader.PropertyToID("_Tex");
        // The height of the sun at which each sky is shown alone, and the colour of its horizon.
        static readonly (string name,float height,Color horizon)[] stops={
            ("Night",-9,new Color(.9f,1.05f,1.35f)),("Dusk",-1.5f,new Color(1.9f,1.35f,1.15f)),("Gold",5,new Color(1.34f,1.09f,.94f)),
            ("Low",13,new Color(1.5f,1.7f,1.85f)),("Day",24,new Color(.95f,1.02f,1.23f))};
        static readonly Color overcast=new Color(.53f,.56f,.63f);
        readonly Cubemap[] skies=new Cubemap[stops.Length];
        Cubemap grey;
        RenderTexture fair,mixed;                       // Unity blends two skies into one with ReflectionProbe.BlendCubemap
        Material sky;
        float shownStep=-1,shownCloud=-1,blendedAt=-9;
        int ticket=-1;
        float since,night148DayShadow;
        Color night148DayTint;
        ColorAdjustments night150Grade;
        LiftGammaGain night150Fabric;
        ShadowsMidtonesHighlights night150Shade;
        static readonly int Night148Tint=Shader.PropertyToID("_Tint");

        void Awake(){
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
            for(int i=0;i<stops.Length;i++)skies[i]=Resources.Load<Cubemap>("TownLight/Skies/"+stops[i].name);
            grey=Resources.Load<Cubemap>("TownLight/Skies/Overcast");
            int side=grey.width;
            fair=Sheet(side);mixed=Sheet(side);
            sky=new Material(Skybox);
            night148DayTint=sky.GetColor(Night148Tint);
            night148DayShadow=Sun.shadowStrength;
            var profile=Night.profile;
            if(!profile.TryGet(out night150Grade))night150Grade=profile.Add<ColorAdjustments>();
            night150Grade.postExposure.Override(-.2f);
            if(!profile.TryGet(out night150Fabric))night150Fabric=profile.Add<LiftGammaGain>();
            if(!profile.TryGet(out night150Shade))night150Shade=profile.Add<ShadowsMidtonesHighlights>();
            night150Shade.shadowsStart.Override(.002f);
            night150Shade.shadowsEnd.Override(.018f);
            Night150Grade(0);
            RenderSettings.sun=Sun;RenderSettings.skybox=sky;
            RenderSettings.ambientMode=AmbientMode.Skybox;RenderSettings.ambientIntensity=1;
            RenderSettings.defaultReflectionMode=DefaultReflectionMode.Skybox;RenderSettings.reflectionIntensity=1;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;
        }
        void Night150Grade(float night){
            // The first green LUT step is already above .018. Use gamma alone after twilight.
            night150Shade.shadows.Override(new Vector4(1,1,1,.85f*(1-night)));
            night150Fabric.gamma.Override(new Vector4(1,1,1,Mathf.Lerp(.19f,.30f,night)));
            night150Grade.saturation.Override(Mathf.Lerp(-16,-22,night));
            // Fill shaded surfaces from the sky without raising black or brightening the sky itself.
            RenderSettings.ambientIntensity=Mathf.Lerp(1,5.5f,night);
        }
        static RenderTexture Sheet(int side){
            var t=new RenderTexture(side,side,0,RenderTextureFormat.RGB111110Float){name="Sky",dimension=TextureDimension.Cube,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            t.Create();return t;
        }
        void OnEnable()=>RenderPipelineManager.beginCameraRendering+=Begin;
        void OnDisable()=>RenderPipelineManager.beginCameraRendering-=Begin;
        void OnDestroy(){Destroy(sky);Destroy(fair);Destroy(mixed);}

        // The sky probe sees nothing but the sky, so the four shadow maps of the sun were drawn for nothing.
        void Begin(ScriptableRenderContext context,Camera cam){
            if(!Sky||cam.cameraType!=CameraType.Reflection||cam.cullingMask!=Sky.cullingMask||
                (cam.transform.position-Sky.transform.position).sqrMagnitude>1)return;
            cam.GetUniversalAdditionalCameraData().renderShadows=false;
        }

        // height: of the sun, in degrees. cloud: 0 fair to 1 overcast. rain: 0 to 1. now: the clock has jumped.
        internal void Set(Vector3 toSun,Vector3 toMoon,float height,float cloud,float rain,bool now,bool bounced,float moon){
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
            bool day=height>MoonUp;
            float open=Mathf.Lerp(1,Overcast,cloud);
            Sun.transform.rotation=Quaternion.LookRotation(day?-toSun:-toMoon,Vector3.up);
            float dark=Mathf.SmoothStep(0,1,Mathf.InverseLerp(MoonUp,-9,height));
            float night=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-6,-10,height));
            Night150Grade(night);
            Sun.intensity=day?SunIntensity*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-1.5f,3,height))*open:
                MoonIntensity*.12f*moon*Mathf.SmoothStep(0,1,Mathf.InverseLerp(MoonUp,-4.5f,height));
            Sun.colorTemperature=day?Mathf.Lerp(SunsetKelvin,SunKelvin,Mathf.InverseLerp(-1,25,height)):MoonKelvin+Mathf.Lerp(3500,700,night);
            Sun.shadowStrength=Mathf.Lerp(night148DayShadow,.48f,dark);
            Night.weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(NightFrom,NightFull,height));

            // Which two skies, and how far from the first to the second.
            int k=0;
            while(k<stops.Length-2&&height>stops[k+1].height)k++;
            float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(stops[k].height,stops[k+1].height,height)),step=k+t;
            // A server without a graphics device draws no sky, and blending one there has crashed the player.
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null){}
            else if(now||Mathf.Abs(step-shownStep)+Mathf.Abs(cloud-shownCloud)>.004f&&Time.unscaledTime-blendedAt>.2f){
                shownStep=step;shownCloud=cloud;blendedAt=Time.unscaledTime;
                Texture seen=t<=0?skies[k]:t>=1?skies[k+1]:fair;
                if(seen==fair)ReflectionProbe.BlendCubemap(skies[k],skies[k+1],t,fair);
                if(cloud>=.996f)seen=grey;
                else if(cloud>.004f){ReflectionProbe.BlendCubemap(seen,grey,cloud,mixed);seen=mixed;}
                sky.SetTexture(Picture,seen);
            }
            float White(int i)=>i==0?WhiteNight:i==1?WhiteDusk:i==2?WhiteGold:i==3?WhiteLow:WhiteDay;
            float white=Mathf.Lerp(Mathf.Lerp(White(k),White(k+1),t),Mathf.Lerp(WhiteGrey,WhiteRain,rain)*Mathf.Lerp(.03f,1,Mathf.InverseLerp(-6,12,height)),cloud);
            // Skylight stays available under trees even when the moon is down.
            white+=dark*Mathf.Lerp(.038f,.052f,cloud);
            var skyTint=Color.Lerp(new Color(.75f,.87f,1),new Color(.94f,.97f,1),night);
            sky.SetColor(Night148Tint,night148DayTint*Color.Lerp(Color.white,skyTint,dark));
            sky.SetFloat(Exposure,white);
            sky.SetFloat(Rotation,Mathf.Repeat(Mathf.Atan2(toSun.z,toSun.x)*Mathf.Rad2Deg-SkyTurn,360));
            Horizon=Color.Lerp(Color.Lerp(stops[k].horizon,stops[k+1].horizon,t),overcast,cloud)
                // The sky shader reads its exposure as a gamma value, so the haze takes the same. At night the haze keeps its own.
                *Mathf.Lerp(Mathf.GammaToLinearSpace(white),white,Night.weight);
            Horizon=Color.Lerp(Horizon,new Color(.004f,.007f,.013f),dark);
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
