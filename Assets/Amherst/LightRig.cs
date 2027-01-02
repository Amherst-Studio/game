using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed class LightRig : MonoBehaviour
    {
        [Serializable]
        sealed class SkyPreset
        {
            public Material material;
            public float elevation;
            public float reflectionStrength;
            public Color horizon, ambientSky, ambientEquator, ambientGround;
        }

        public Light Sun;
        public Volume Day, Night;
        public float SunIntensity = 3.6f, MoonIntensity = .8f;
        public float SunKelvin = 5700, SunsetKelvin = 2300, MoonKelvin = 8000;
        public float Overcast = .08f;
        public float NightFrom = 6, NightFull = -3;
        [SerializeField] SkyPreset[] clearSkies;
        [SerializeField] SkyPreset overcastSky;

        const float MoonUp = -2.5f;
        static readonly int SkyTexture = Shader.PropertyToID("_Tex");
        SkyPreset activeSky;
        float dayShadow;

        internal Cubemap Environment { get; private set; }
        internal Color Horizon { get; private set; }

        void Awake()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            Sun.TownLight();
            dayShadow = Sun.shadowStrength;
            RenderSettings.sun = Sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            UseSky(clearSkies[^1]);
        }

        internal void Set(Vector3 toSun, Vector3 toMoon, float height, float cloud, float rain, float moon)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;

            bool day = height > MoonUp;
            Sun.transform.rotation = Quaternion.LookRotation(day ? -toSun : -toMoon, Vector3.up);
            Sun.intensity = day
                ? SunIntensity * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-1.5f, 3, height)) * Mathf.Lerp(1, Overcast, cloud)
                : MoonIntensity * .12f * moon * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(MoonUp, -4.5f, height));
            Sun.colorTemperature = day
                ? Mathf.Lerp(SunsetKelvin, SunKelvin, Mathf.InverseLerp(-1, 25, height))
                : MoonKelvin;
            Sun.shadowStrength = Mathf.Lerp(dayShadow, .48f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(MoonUp, -9, height)));
            Night.weight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(NightFrom, NightFull, height));

            int low = 0;
            while (low < clearSkies.Length - 2 && height > clearSkies[low + 1].elevation) low++;
            var before = clearSkies[low];
            var after = clearSkies[low + 1];
            float progress = Mathf.InverseLerp(before.elevation, after.elevation, height);
            var clear = progress < .5f ? before : after;
            float cover = Mathf.Max(cloud, rain) * Mathf.InverseLerp(0, 9, height);
            UseSky(cover >= .6f ? overcastSky : clear);
            Horizon = Color.Lerp(Color.Lerp(before.horizon, after.horizon, progress), overcastSky.horizon, cover);
        }

        void UseSky(SkyPreset preset)
        {
            if (activeSky == preset) return;
            activeSky = preset;
            RenderSettings.skybox = preset.material;
            Environment = preset.material.GetTexture(SkyTexture) as Cubemap;
            RenderSettings.customReflectionTexture = Environment;
            RenderSettings.reflectionIntensity = preset.reflectionStrength;
            RenderSettings.ambientSkyColor = preset.ambientSky;
            RenderSettings.ambientEquatorColor = preset.ambientEquator;
            RenderSettings.ambientGroundColor = preset.ambientGround;
        }
    }
}
