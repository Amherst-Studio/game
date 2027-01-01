using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal static readonly string[] Gfx15Modes={"Off","Native resolution","Quality","Balanced","Performance","Ultra performance"};
        static readonly float[] Gfx15Scale={1,1,.667f,.588f,.5f,.334f};
        static readonly string[] Gfx15AA={"Off","FXAA","SMAA","TAA"};
        static readonly AntialiasingMode[] Gfx15Filters={
            AntialiasingMode.None,AntialiasingMode.FastApproximateAntialiasing,
            AntialiasingMode.SubpixelMorphologicalAntiAliasing,AntialiasingMode.TemporalAntiAliasing};
        readonly List<(string id,string name)> gfx15Upscalers=new List<(string,string)>();
        UniversalRenderPipeline gfx15Pipeline;
        UniversalRenderPipelineAsset gfx15Asset;
        SurfaceCacheGIRendererFeature gfx15Cache;
        Action gfx15Restore;

        // The URP asset of the quality level in use. It starts at native resolution with scaling disabled; its values are put back for editor play mode.
        bool Gfx15TakeAsset(){
            var asset=gfx15Asset=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(!asset){Debug.LogError("AMHERST gfx: quality level "+QualitySettings.names[QualitySettings.GetQualityLevel()]+" has no URP asset");return false;}
            float scale=asset.renderScale,sharp=asset.fsrSharpness;int samples=asset.msaaSampleCount;
            bool sharpen=asset.fsrOverrideSharpness,occlusion=asset.gpuResidentDrawerEnableOcclusionCullingInCameras;
            // All four levels use the same TownRenderer. Its feature state also survives a play session.
            asset.rendererDataList[0].TryGetRendererFeature(out gfx15Cache);
            bool cache=gfx15Cache&&gfx15Cache.isActive;
            var aa=lensData.antialiasing;
            gfx15Restore=()=>{
                if(asset){
                    asset.renderScale=scale;asset.msaaSampleCount=samples;asset.fsrOverrideSharpness=sharpen;asset.fsrSharpness=sharp;
                    asset.gpuResidentDrawerEnableOcclusionCullingInCameras=occlusion;
                }
                if(gfx15Cache)gfx15Cache.SetActive(cache);
                if(lensData)lensData.antialiasing=aa;
                if(gfx15Pipeline!=null&&gfx15Pipeline==RenderPipelineManager.currentPipeline)gfx15Pipeline.SetUpscaler("unity.auto");
            };
            return true;
        }
        void Gfx15BindPipeline(){
            gfx15Pipeline=RenderPipelineManager.currentPipeline as UniversalRenderPipeline;
            gfx15Upscalers.Clear();
            gfx15Upscalers.Add(("unity.auto","Auto"));
            if(gfx15Pipeline==null)return; // first render may follow PlayStart
            // Registration alone does not guarantee device support in Core's SetActiveUpscaler.
            foreach(string id in gfx15Pipeline.availableUpscalerIds){
                switch(id){
                    case "unity.bilinear":gfx15Upscalers.Add((id,"Bilinear"));break;
                    case "unity.point":gfx15Upscalers.Add((id,"Nearest"));break;
                    case "amd.fsr1":if(FSRUtils.IsSupported())gfx15Upscalers.Add((id,"FSR 1"));break;
                    case "unity.stp":if(STP.IsSupported())gfx15Upscalers.Add((id,"STP"));break;
                    case MetalTemporal:if(MetalFX18(true))gfx15Upscalers.Add((id,"MetalFX Temporal"));break;
                    case MetalSpatial:if(MetalFX18(false))gfx15Upscalers.Add((id,"MetalFX Spatial"));break;
                    case Dlss:if(Dlss20())gfx15Upscalers.Add((id,"NVIDIA DLSS"));break;
                }
            }
        }
        // Apple's upscalers, which Unity brings along (com.unity.modules.metalfx) and compiles for a Mac only. The temporal one
        // needs an Apple silicon Mac; it smooths edges itself, also at native resolution. The spatial one is the fallback.
        const string MetalTemporal="apple.metalfx-temporal",MetalSpatial="apple.metalfx-spatial";
        static bool MetalFX18(bool temporal){
#if UNITY_STANDALONE_OSX
            return temporal?new UnityEngine.Rendering.MetalFX.MetalFXTemporalUpscaler().isSupportedOnDevice:
                new UnityEngine.Rendering.MetalFX.MetalFXSpatialUpscaler().isSupportedOnDevice;
#else
            return false;
#endif
        }
        // NVIDIA's upscaler, which Unity brings along for Windows (com.unity.modules.nvidia); RTX cards only. At native
        // resolution it only smooths edges (DLAA).
        const string Dlss="nvidia.dlss4";
        static bool Dlss20(){
#if ENABLE_NVIDIA
            return SystemInfo.graphicsDeviceVendor.IndexOf("nvidia",StringComparison.OrdinalIgnoreCase)>=0&&
                new DLSSIUpscaler().isSupportedOnDevice;
#else
            return false;
#endif
        }
        // DLSS sets the size it draws at by its own quality level, not by the render scale. The pipeline makes the options
        // object itself and hands it to nobody, hence the search.
        void Dlss20Quality(){
#if ENABLE_NVIDIA
            var level=new[]{UnityEngine.NVIDIA.DLSSQuality.DLAA,UnityEngine.NVIDIA.DLSSQuality.DLAA,UnityEngine.NVIDIA.DLSSQuality.MaximumQuality,
                UnityEngine.NVIDIA.DLSSQuality.Balanced,UnityEngine.NVIDIA.DLSSQuality.MaximumPerformance,UnityEngine.NVIDIA.DLSSQuality.UltraPerformance}[gfx15.mode];
            foreach(var options in Resources.FindObjectsOfTypeAll<DLSSOptions>())options.dlssQualityMode=level;
#endif
        }
        // "Auto": a picture drawn smaller than the screen goes through DLSS or MetalFX where the computer has it and is not just stretched.
        static readonly string[] Gfx15Best={Dlss,MetalTemporal,MetalSpatial};
        string Gfx15Active(){
            string id=Gfx15UpscalerId();
            if(id!="unity.auto"||gfx15.mode<2)return id;
            foreach(var best in Gfx15Best)if(gfx15Upscalers.Exists(u=>u.id==best))return best;
            return id;
        }
        static bool Gfx15Temporal(string id)=>id=="unity.stp"||id==Dlss||id==MetalTemporal;
        int Gfx15Index()=>Mathf.Max(0,gfx15Upscalers.FindIndex(u=>u.id==gfx15.upscaler));
        string Gfx15UpscalerId()=>gfx15Upscalers[Gfx15Index()].id;
        string Gfx15UpscalerName()=>gfx15Upscalers[Gfx15Index()].name;
        void Gfx15Upscale(){
            string id=gfx15.mode==0?"unity.auto":Gfx15Active();
            if(gfx15Pipeline!=null&&!gfx15Pipeline.SetUpscaler(id)){
                Debug.LogWarning("AMHERST gfx: unavailable upscaler "+id);
                gfx15.upscaler=id="unity.auto";
                gfx15Pipeline.SetUpscaler(id);
            }
            if(id==Dlss)Dlss20Quality();
            gfx15Asset.renderScale=Gfx15Scale[gfx15.mode];
            gfx15Asset.fsrOverrideSharpness=id=="amd.fsr1";
            gfx15Asset.fsrSharpness=gfx15.sharp;
            lensData.antialiasing=Gfx15Temporal(id)?AntialiasingMode.TemporalAntiAliasing:Gfx15Filters[gfx15.aa];
            // Cut-out edges (hair, leaves, grass) are smoothed by MSAA. URP turns TAA, STP, DLSS and MetalFX off while MSAA is on, so those go without.
            gfx15Asset.msaaSampleCount=lensData.antialiasing==AntialiasingMode.TemporalAntiAliasing||gfx15.aa==0?1:4;
            CutHistory();
        }
        string Gfx15Running(){
            string active=gfx15.mode==0?"Native":gfx15Pipeline?.activeUpscalerName;
            return FormattableString.Invariant($"{active} / {gfx15Asset.renderScale:P0} / output {lens.pixelWidth}x{lens.pixelHeight}");
        }
    }
}
