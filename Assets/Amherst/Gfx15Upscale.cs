using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Upscalers through HDRP's own framework (IUpscaler). DLSS and FSR come with Unity's NVIDIA and AMD modules and are
// registered by the render pipeline only where they can exist; everything here asks at run time and by name, so the
// Mac build needs none of them. HDRP does the jitter, the texture sharpness bias and the resolution; the HUD is drawn
// after it at full size.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal static readonly string[] Gfx15Modes={"Off","Native AA","Quality","Balanced","Performance","Ultra performance"};
        static readonly float[] Gfx15Percent={100,100,66.7f,58.8f,50,33.4f};
        const string Gfx15Taau="taau";
        internal struct Gfx15Upscaler{public string id,name;}
        readonly List<Gfx15Upscaler> gfx15Upscalers=new List<Gfx15Upscaler>();
        static readonly (string id,string name)[] Gfx15Known={
            ("nvidia.dlss4","DLSS"),("amd.fsr4","FSR 4"),("amd.fsr3","FSR 3"),("apple.metalfx-temporal","MetalFX"),("unity.stp","STP")};
        List<string> gfx15Names,gfx15NamesWere;
        static float gfx15Scale=100;

        // The pipeline keeps its upscalers to itself: internal fields, read by reflection (Mono player).
        static object Gfx15Framework(){
            var pipeline=RenderPipelineManager.currentPipeline as HDRenderPipeline;
            return pipeline==null?null:typeof(HDRenderPipeline).GetField("upscaling",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)?.GetValue(pipeline);
        }
        void Gfx15FindUpscalers(){
            gfx15Upscalers.Clear();
            try{
                if(Gfx15Framework() is Upscaling frame)foreach(var known in Gfx15Known){
                    var one=frame.GetIUpscalerById(known.id);
                    if(one!=null&&one.isSupportedOnDevice)gfx15Upscalers.Add(new Gfx15Upscaler{id=known.id,name=known.name});
                    else if(testing)Debug.Log($"AMHERST gfx: {known.name} {(one==null?"is not in this build":"is not supported by this computer")}");
                }else Debug.LogWarning("AMHERST gfx: the upscaling framework was not found");
            }catch(Exception e){Debug.LogWarning("AMHERST gfx: upscalers unreadable: "+e.Message);}
            gfx15Upscalers.Add(new Gfx15Upscaler{id=Gfx15Taau,name="TAA upscaling"});
            var settings=((HDRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).currentPlatformRenderPipelineSettings.dynamicResolutionSettings;
            gfx15Names=settings.advancedUpscalerNames;            // the asset's own list, which the pipeline reads every frame
            gfx15NamesWere=new List<string>(gfx15Names);
            if(!settings.enabled)Debug.LogWarning("AMHERST gfx: dynamic resolution is off in the pipeline asset, no upscaler can run");
            DynamicResolutionHandler.SetDynamicResScaler(()=>gfx15Scale,DynamicResScalePolicyType.ReturnsPercentage);
        }
        void Gfx15UpscaleEnd(){
            if(gfx15Names!=null){gfx15Names.Clear();gfx15Names.AddRange(gfx15NamesWere);}
            if(gfx15Lens!=null)gfx15Lens.allowDynamicResolution=false;
        }
        string Gfx15UpscalerId(){
            foreach(var u in gfx15Upscalers)if(u.id==gfx15.upscaler)return u.id;
            return gfx15Upscalers.Count>0?gfx15Upscalers[0].id:Gfx15Taau;
        }
        string Gfx15UpscalerName(){
            string id=Gfx15UpscalerId();
            foreach(var u in gfx15Upscalers)if(u.id==id)return u.name;
            return id;
        }
        void Gfx15Upscale(){
            string id=Gfx15UpscalerId();
            bool on=gfx15.mode>0&&!(id==Gfx15Taau&&gfx15.mode==1);
            gfx15Lens.taaSharpenStrength=gfx15.sharp;
            gfx15Scale=Gfx15Percent[gfx15.mode];
            gfx15Names.Clear();
            if(on&&id!=Gfx15Taau){
                gfx15Names.Add(id);
                try{Gfx15Quality(id);}catch(Exception e){Debug.LogWarning("AMHERST gfx: "+id+" options: "+e.Message);}
            }
            if(id==Gfx15Taau)DynamicResolutionHandler.SetUpscaleFilter(lens,DynamicResUpscaleFilter.TAAU);
            gfx15Lens.allowDynamicResolution=on;
        }
        void Gfx15Quality(string id){
            var frame=(Upscaling)Gfx15Framework();
            var options=frame.GetGlobalOptions(frame.GetIUpscalerById(id));
            if(options==null)return;
            options.injectionPoint=DynamicResolutionHandler.UpsamplerScheduleType.BeforePost;
            options.resolutionMode=UpscalerResolutionMode.QualityMode;
            foreach(var part in options.GetType().GetProperties()){
                if(part.PropertyType.IsEnum&&part.Name.EndsWith("QualityMode",StringComparison.Ordinal)){
                    string want=id.StartsWith("nvidia",StringComparison.Ordinal)
                        ?new[]{"","DLAA","MaximumQuality","Balanced","MaximumPerformance","UltraPerformance"}[gfx15.mode]
                        :new[]{"","NativeAA","Quality","Balanced","Performance","UltraPerformance"}[gfx15.mode];
                    part.SetValue(options,Enum.Parse(part.PropertyType,want));
                }else if(part.Name=="enableSharpening")part.SetValue(options,gfx15.sharp>.01f);
                else if(part.Name=="sharpness")part.SetValue(options,gfx15.sharp);
            }
        }
        // What really ran in the last frame, from the pipeline itself: for the menu's live line and the log.
        string Gfx15Running(){
            var handler=DynamicResolutionHandler.instance;
            string active="none";
            const BindingFlags inside=BindingFlags.Instance|BindingFlags.NonPublic;
            if((bool)typeof(HDAdditionalCameraData).GetField("cameraCanRenderIUpscaler",inside).GetValue(gfx15Lens))active=((Upscaling)Gfx15Framework()).activeUpscaler?.name??"none";
            else if(gfx15Lens.allowDynamicResolution)active="TAAU";
            var hd=HDCamera.GetOrCreate(lens);
            return FormattableString.Invariant($"{active}, {hd.actualWidth}x{hd.actualHeight} to {lens.pixelWidth}x{lens.pixelHeight}");
        }
    }
}
