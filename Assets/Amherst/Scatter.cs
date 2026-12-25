using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Light through things and the screen-space extras, and the bench that measured them.
//   -noscatter  no light through leaves
//   -nowetssr   no screen-space reflections when the roads are wet
//   -lightLab   with -amherstTest and AMHERST_SHOTS: at each view, switch features in turn and print GPU time
namespace Amherst
{
    public sealed partial class Homecoming
    {
        GlobalIllumination scatterGi;
        ScreenSpaceReflection scatterSsr;
        HDAdditionalCameraData scatterCamera;

        void ScatterRig(){
            var profile=GetComponent<Volume>().profile;
            scatterCamera=lens.GetComponent<HDAdditionalCameraData>();
            scatterCamera.customRenderingSettings=true;
            scatterGi=profile.Add<GlobalIllumination>(true);
            scatterGi.enable.Override(false);
            scatterSsr=profile.Add<ScreenSpaceReflection>(true);
            scatterSsr.enabled.Override(false);
            ScatterFrame(FrameSettingsField.SSGI,false);
            ScatterFrame(FrameSettingsField.SSR,false);
            ScatterFrame(FrameSettingsField.SubsurfaceScattering,false);
            ScatterFrame(FrameSettingsField.Volumetrics,false);
            ScatterFrame(FrameSettingsField.Transmission,!Valley.Off("scatter"));
            scatterWet=Valley.Off("wetssr");
            scatterWetOn=false;
        }
        bool scatterWet,scatterWetOn,scatterBench;
        // Reflections cost a millisecond or more, so they run only while there is water to reflect in.
        void ScatterTick(){
            RainMailShade();
            if(scatterWet||scatterBench)return;
            bool wet=Valley.Wet>(scatterWetOn?.15f:.25f);
            if(wet==scatterWetOn)return;
            scatterWetOn=wet;
            ScatterReflect(wet,false);
            Debug.Log(wet?"AMHERST scatter: wet road reflections on":"AMHERST scatter: wet road reflections off");
        }
        void ScatterFrame(FrameSettingsField field,bool on){
            scatterCamera.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field]=true;
            scatterCamera.renderingPathCustomFrameSettings.SetEnabled(field,on);
        }
        void ScatterSsgi(bool on,bool full,int steps){
            ScatterFrame(FrameSettingsField.SSGI,on);
            scatterGi.quality.Override(3);
            scatterGi.enable.Override(on);
            scatterGi.fullResolutionSS.Override(full);
            scatterGi.maxRaySteps=steps;
            scatterGi.denoiseSS=true;
            scatterGi.halfResolutionDenoiserSS=!full;
            scatterGi.secondDenoiserPassSS=true;
        }
        void ScatterReflect(bool on,bool pbr){
            ScatterFrame(FrameSettingsField.SSR,on);
            scatterSsr.quality.Override(3);
            scatterSsr.enabled.Override(on);
            scatterSsr.usedAlgorithm.Override(pbr?ScreenSpaceReflectionAlgorithm.PBRAccumulation:ScreenSpaceReflectionAlgorithm.Approximation);
            scatterSsr.minSmoothness=.45f;scatterSsr.smoothnessFadeStart=.55f;
            scatterSsr.rayMaxIterations=32;
            if(on)RainPaint();
        }

        // ---- bench ----
        struct ScatterCase{public string name;public bool field,through,sss,ssr,pbr,ssgi,full,shafts,noContact;public int steps;}
        static ScatterCase[] ScatterCases(){
            var off=new ScatterCase{name="off",steps=32};
            ScatterCase With(string name,Func<ScatterCase,ScatterCase> change){var c=off;c.name=name;return change(c);}
            return new[]{
                off,
                With("bounce",c=>{c.field=true;return c;}),
                With("leaves",c=>{c.through=true;return c;}),
                With("skin",c=>{c.sss=true;c.through=true;return c;}),
                With("ssgiHalf16",c=>{c.ssgi=true;c.steps=16;return c;}),
                With("ssgiHalf48",c=>{c.ssgi=true;c.steps=48;return c;}),
                With("ssgiFull32",c=>{c.ssgi=true;c.full=true;return c;}),
                With("ssr",c=>{c.ssr=true;return c;}),
                With("ssrPbr",c=>{c.ssr=true;c.pbr=true;return c;}),
                With("shafts",c=>{c.shafts=true;return c;}),
                With("noContact",c=>{c.noContact=true;return c;}),
                // What ships: the field, light through leaves, no contact shadows, reflections only on wet roads.
                With("final",c=>{c.field=true;c.through=true;c.noContact=true;c.ssr=Valley.Wet>.25f;return c;}),
            };
        }
        void ScatterApply(ScatterCase c){
            BounceShow(c.field);
            ScatterFrame(FrameSettingsField.Transmission,c.through);
            ScatterFrame(FrameSettingsField.SubsurfaceScattering,c.sss);
            ScatterReflect(c.ssr,c.pbr);
            ScatterSsgi(c.ssgi,c.full,c.steps);
            ScatterFrame(FrameSettingsField.Volumetrics,c.shafts);
            ScatterFrame(FrameSettingsField.ReprojectionForVolumetrics,c.shafts);
            atmosphere.enableVolumetricFog.Override(c.shafts);
            atmosphere.depthExtent.Override(60);atmosphere.anisotropy.Override(.55f);
            ThriftContact(!c.noContact);
        }
        IEnumerator ScatterLab(){
            string list=Environment.GetEnvironmentVariable("AMHERST_SHOTS");
            var rows=ReadShots(list);
            Directory.CreateDirectory(TestFolder);
            if(auditTarget==null){auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);lens.targetTexture=auditTarget;}
            mute=true;scatterBench=true;
            yield return Settle(20);
            var cases=ScatterCases();
            string wanted=ScatterWord("-lightCases");
            if(wanted!=null)cases=Array.FindAll(cases,c=>c.name=="off"||Array.IndexOf(wanted.Split(','),c.name)>=0);
            var total=new double[cases.Length];var count=new int[cases.Length];
            foreach(var row in rows){
                ScatterApply(cases[0]);
                yield return TakeShot(row);
                var here=new double[cases.Length];var n=new int[cases.Length];
                for(int pass=0;pass<2;pass++)for(int k=0;k<cases.Length;k++){
                    int i=pass==1?k:cases.Length-1-k;
                    ScatterApply(cases[i]);
                    for(int f=0;f<24;f++)yield return null;
                    for(int f=0;f<40;f++){
                        yield return null;
                        FrameTimingManager.CaptureFrameTimings();
                        if(FrameTimingManager.GetLatestTimings(1,shotTiming)>0&&shotTiming[0].gpuFrameTime>0){here[i]+=shotTiming[0].gpuFrameTime;n[i]++;}
                    }
                    if(pass==1){
                        yield return new WaitForEndOfFrame();
                        var image=CaptureView();
                        File.WriteAllBytes(Path.Combine(TestFolder,row.name+"_"+cases[i].name+".png"),image.EncodeToPNG());
                        Destroy(image);
                    }
                }
                double zero=n[0]>0?here[0]/n[0]:0;
                for(int i=0;i<cases.Length;i++){
                    double gpu=n[i]>0?here[i]/n[i]:0;
                    Debug.Log(FormattableString.Invariant($"AMHERST lab {row.name} {cases[i].name} gpu {gpu:F2} delta {gpu-zero:F2} frames {n[i]}"));
                    if(n[i]>0&&n[0]>0){total[i]+=gpu-zero;count[i]++;}
                }
                Debug.Log(FormattableString.Invariant($"AMHERST lab {row.name} memory {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576} MB gfx {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver()/1048576} MB"));
            }
            for(int i=0;i<cases.Length;i++)if(count[i]>0)
                Debug.Log(FormattableString.Invariant($"AMHERST lab mean {cases[i].name} delta {total[i]/count[i]:F2} ms over {count[i]} views"));
            ReleaseCamera();
            Debug.Log("AMHERST lab passed");
        }
        static string ScatterWord(string flag){
            var line=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(line,flag);
            return at>=0&&at+1<line.Length?line[at+1]:null;
        }
    }
}
