using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Light and colour on top of the day cycle, grade and light14, as the last word of every frame. It only reads what they
// wrote and changes the result, so all of it can be switched off (key "look") and the old picture is back.
//   clear air with the haze low in the valley, blue skylight against a warm sun, deeper contact, light in the fog,
//   dusk that keeps its blue, and nights lit by lamps and windows instead of a green moon.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool gfx15Look=true;
        Light[] gfx15Lamps;
        float gfx15Candela,gfx15Pool,gfx15Glow,gfx15Window;
        HDAdditionalLightData gfx15Sun;

        void Gfx15LookStart(){
            gfx15Sun=sun.GetComponent<HDAdditionalLightData>();
            var root=GameObject.Find("Night lamp pool");
            gfx15Lamps=root?root.GetComponentsInChildren<Light>(true):new Light[0];
            var rig=town?town.nightRig:null;
            if(rig!=null){gfx15Candela=rig.candela;gfx15Pool=rig.poolGain;gfx15Glow=rig.glowGain;gfx15Window=rig.windowGain;}
        }
        void Gfx15LookApply(){
            bool on=gfx15Look;
            gfx15Volume.enabled=on;
            bool air=on&&gfx15.fog>0;
            atmosphere.enableVolumetricFog.Override(air);
            if(air){
                atmosphere.anisotropy.Override(G15.Get("forward",.62f));
                atmosphere.depthExtent.Override(G15.Get("airFar",120));
                atmosphere.sliceDistributionUniformity.Override(.55f);
                atmosphere.quality.Override(gfx15.fog>1?2:1);
                atmosphere.denoisingMode.Override(FogDenoisingMode.Both);
            }
            if(!on){atmosphere.baseHeight.Override(310);atmosphere.maximumHeight.Override(650);gfx15Sun.volumetricDimmer=1;}
            var rig=town?town.nightRig:null;
            if(rig!=null){
                rig.candela=gfx15Candela*(on?G15.Get("lamp",1.3f):1);
                rig.more=on&&gfx15.preset>0?gfx15.shadow>2?16:8:0;
                rig.poolGain=gfx15Pool*(on?G15.Get("pool",2):1);
                rig.glowGain=gfx15Glow*(on?G15.Get("glow",1.8f):1);
                rig.windowGain=gfx15Window*(on?G15.Get("window",3):1);
            }
            foreach(var light in gfx15Lamps){
                var hd=light.GetComponent<HDAdditionalLightData>();
                light.color=on?new Color(1,G15.Get("lampG",.68f),G15.Get("lampB",.38f)):new Color(1,.76f,.49f);
                hd.affectsVolumetric=air;hd.volumetricDimmer=air?G15.Get("lampAir",3):0;
            }
        }
        void Gfx15LookFrame(){
            if(!gfx15Look||!dayReady)return;
            float el=sunElevation,low=1-Ramp(8,24,el),dark=Ramp(2,-8,el),day=1-dark;
            float grey=Mathf.Clamp01(1-skyMix.x),mist=skyMix.w,sunny=day*(1-grey);
            float gold=low*sunny;                                   // the sun is up, warm and slanting

            // Air. The haze used to fill everything up to 300 m evenly; now it lies in the valley and thins with height.
            float clear=sunny*(1-mist);
            float far=Mathf.Lerp(G15.Get("air",1.35f),G15.Get("airGold",1.2f),low);
            atmosphere.meanFreePath.Override(atmosphere.meanFreePath.value*Mathf.Lerp(1,far,clear)*Mathf.Lerp(1,G15.Get("airNight",.9f),dark*(1-mist)));
            float ground=Mathf.Lerp(310,GroundHeight(player)+G15.Get("airBase",18),clear);
            atmosphere.baseHeight.Override(ground);
            atmosphere.maximumHeight.Override(Mathf.Lerp(650,ground+G15.Get("airTop",300),clear));
            var tint=atmosphere.tint.value;
            atmosphere.tint.Override(Color.Lerp(tint,new Color(.80f,.92f,1.10f)*G15.Get("airTint",.92f),clear*(1-low)));
            gfx15Sun.volumetricDimmer=Mathf.Lerp(1,Mathf.Lerp(G15.Get("shaft",2.2f),G15.Get("shaftGold",5),low),sunny);

            // Sun against sky: more of the one, less and bluer of the other.
            sun.intensity*=Mathf.Lerp(1,Mathf.Lerp(G15.Get("sun",1.3f),G15.Get("sunGold",.7f),low),sunny)*Mathf.Lerp(1,G15.Get("moon",.15f),dark);
            float fill=Mathf.Lerp(1,Mathf.Lerp(G15.Get("fill",.82f),G15.Get("fillGold",.72f),low),sunny)*Mathf.Lerp(1,G15.Get("fillNight",.55f),dark);
            indirect.indirectDiffuseLightingMultiplier.Override(indirect.indirectDiffuseLightingMultiplier.value*fill);
            indirect.reflectionLightingMultiplier.Override(indirect.reflectionLightingMultiplier.value*Mathf.Lerp(1,G15.Get("shine",1.15f),day));
            cameraExposure.fixedExposure.Override(cameraExposure.fixedExposure.value
                +sunny*Mathf.Lerp(G15.Get("ev",.18f),G15.Get("evGold",.4f)*Ramp(3,14,el)+G15.Get("evSet",-.3f)*(1-Ramp(-1,7,el)),low)+dark*G15.Get("evNight",-.9f)+day*grey*G15.Get("evGrey",0));

            // Colour. Dusk was one orange filter over everything: the light stays warm, the shade goes back to blue.
            if(gradeOn){
                float keep=gold*G15.Get("duskFilter",.8f);
                grading.colorFilter.Override(Color.Lerp(grading.colorFilter.value,Color.white,keep));
                gradeBalance.temperature.Override(Mathf.Lerp(gradeBalance.temperature.value,G15.Get("duskWarm",-4),gold));
                atmosphere.tint.Override(Color.Lerp(atmosphere.tint.value,new Color(1.02f,.95f,.92f),gold*.7f));
                gradeTones.shadows.Override(Vector4.Lerp(gradeTones.shadows.value,new Vector4(.93f,.98f,1.10f,G15.Get("liftGold",0)),gold*G15.Get("duskShade",1)));
                gradeTones.highlights.Override(Vector4.Lerp(gradeTones.highlights.value,new Vector4(1.05f,1,.93f,0),gold));
            }
            // Moonlit grass came out green: the night leans to blue.
            if(gradeOn)gradeBalance.tint.Override(G15.Get("tintNight",26)*dark);
            grading.saturation.Override(grading.saturation.value+G15.Get("sat",-7)*sunny+G15.Get("satNight",-12)*dark);
            grading.contrast.Override(grading.contrast.value+G15.Get("con",4)*day*(1-mist)*(1-.5f*grey)+G15.Get("conNight",8)*dark);

            gfx15Bloom.intensity.value=Mathf.Lerp(Mathf.Lerp(G15.Get("bloom",.16f),G15.Get("bloomGold",.24f),low),G15.Get("bloomNight",.42f),dark);
            gfx15Bloom.scatter.value=Mathf.Lerp(.66f,.74f,dark);
            // A soft background, only in postcards.
            bool photo=cleanFrame&&gfx15.preset!=0;
            gfx15Focus.focusMode.value=photo?DepthOfFieldMode.Manual:DepthOfFieldMode.Off;
            if(photo){
                float near=walking?3.2f:7;
                gfx15Focus.nearFocusStart.value=0;gfx15Focus.nearFocusEnd.value=near*.3f;
                gfx15Focus.farFocusStart.value=near*12;gfx15Focus.farFocusEnd.value=near*170;
            }
        }
    }
}
