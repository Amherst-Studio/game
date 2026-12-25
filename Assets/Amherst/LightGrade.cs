using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// The look on top of the day cycle: a stronger sun against a quieter sky, occlusion and contact shadows where
// things meet, sharper near shadows, haze between planes of depth, warm highlights and cool shadows.
// -nograde (and -classic) leave the cycle as it was.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool gradeOn;
        WhiteBalance gradeBalance;
        ShadowsMidtonesHighlights gradeTones;

        void GradeRig(){
            if(Valley.Off("grade"))return;
            var profile=GetComponent<Volume>().profile;
            if(profile.TryGet<ScreenSpaceAmbientOcclusion>(out var ao)){
                ao.intensity.Override(1.4f);ao.radius.Override(1.05f);ao.directLightingStrength.Override(.1f);
            }
            if(profile.TryGet<HDShadowSettings>(out var shadows)){
                shadows.maxShadowDistance.Override(118);
                shadows.cascadeShadowSplit0.Override(.062f);
                shadows.cascadeShadowSplit1.Override(.165f);
                shadows.cascadeShadowSplit2.Override(.42f);
            }
            if(!Valley.Off("contact")){
            var contact=profile.Add<ContactShadows>();
            contact.enable.Override(true);contact.length.Override(.28f);contact.opacity.Override(.85f);
            contact.maxDistance.Override(30);contact.fadeDistance.Override(8);contact.sampleCount=6;
            var touch=sun.GetComponent<HDAdditionalLightData>().useContactShadow;
            touch.useOverride=true;touch.@override=true;
            var hd=lens.GetComponent<HDAdditionalCameraData>();
            hd.customRenderingSettings=true;
            hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.ContactShadows]=true;
            hd.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.ContactShadows,true);
            }
            if(profile.TryGet<Bloom>(out var bloom)){bloom.intensity.Override(.14f);bloom.scatter.Override(.62f);}
            if(profile.TryGet<Vignette>(out var vignette))vignette.intensity.Override(.12f);
            gradeBalance=profile.Add<WhiteBalance>();
            gradeTones=profile.Add<ShadowsMidtonesHighlights>();
            gradeOn=true;
            Debug.Log("AMHERST grade ready: sun ratio, occlusion, contact shadows, cascades, haze, tones");
        }
        // Called at the end of every DayStep, after it has written the plain values.
        void GradeDay(float low,float dark,float grey,float mist,float shower){
            if(!gradeOn)return;
            float day=1-dark,sunny=day*(1-grey);
            sun.intensity*=1+.30f*sunny;
            cameraExposure.fixedExposure.Override(dayExposure+.03f*sunny);
            float fill=indirect.indirectDiffuseLightingMultiplier.value;
            indirect.indirectDiffuseLightingMultiplier.Override(fill*Mathf.Lerp(1.15f,Mathf.Lerp(.98f,.93f,low),day)*Mathf.Lerp(1,1.08f,grey*day));
            atmosphere.meanFreePath.Override(atmosphere.meanFreePath.value*Mathf.Lerp(1,.66f,sunny));
            atmosphere.tint.Override(Color.Lerp(Color.white,new Color(.86f,.95f,1.1f),sunny*(1-low*.7f)));
            grading.saturation.Override(grading.saturation.value+7*day*(1-mist)*(1-shower*.5f));
            grading.contrast.Override(grading.contrast.value+3*day*(1-mist)*(1-grey*.5f));
            gradeBalance.temperature.Override(Mathf.Lerp(0,5,day)*(1-grey*.7f));
            gradeTones.shadows.Override(new Vector4(.97f,.99f,1.04f,0));
            gradeTones.highlights.Override(Vector4.Lerp(new Vector4(1,1,1,0),new Vector4(1.05f,1.005f,.94f,0),sunny+dark));
        }
    }
}
