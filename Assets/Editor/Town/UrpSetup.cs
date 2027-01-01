using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Safe to repeat. Run: tools/bake.sh <lab> --method Amherst.Town.UrpSetup.Run
namespace Amherst.Town
{
    public static class UrpSetup {
        const string Home="Assets/Town/Settings",DataPath=Home+"/TownRenderer.asset";
        public static void Run(){
            try{Apply();AssetDatabase.SaveAssets();if(Application.isBatchMode)EditorApplication.Exit(0);}
            catch(Exception e){Debug.LogException(e);Debug.Log("AMHERST setup FAILED");if(Application.isBatchMode)EditorApplication.Exit(1);}
        }
        [MenuItem("Amherst/URP settings")]
        public static void Apply(){
            // Gfx15Level selects these by index. Check the saved references without changing the active level.
            string[] levels={"Low","Medium","High","Ultra"};
            if(!QualitySettings.names.SequenceEqual(levels))
                throw new InvalidOperationException("ProjectSettings/QualitySettings.asset must hold the levels "+string.Join(", ",levels));
            var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(DataPath);
            if(!data||data.renderingMode!=RenderingMode.ForwardPlus||data.depthPrimingMode!=DepthPrimingMode.Auto)
                throw new InvalidOperationException(DataPath+" needs Forward+ and Auto depth priming");
            Require<SurfaceCacheGIRendererFeature>(data);
            Require<ScreenSpaceReflectionRendererFeature>(data);
            Require<ScreenSpaceAmbientOcclusion>(data);
            Require<DecalRendererFeature>(data);
            for(int i=0;i<levels.Length;i++){
                string level=levels[i],path=Home+"/TownURP"+(level=="Ultra"?"":"-"+level)+".asset";
                var pipe=QualitySettings.GetRenderPipelineAssetAt(i) as UniversalRenderPipelineAsset;
                if(!pipe||AssetDatabase.GetAssetPath(pipe)!=path)
                    throw new InvalidOperationException(level+" must use "+path);
                if(pipe.rendererDataList.Length!=1||pipe.rendererDataList[0]!=data)
                    throw new InvalidOperationException(path+" must use "+DataPath);
                if(!pipe.volumeProfile||!pipe.volumeProfile.Has<ScreenSpaceAmbientOcclusionVolumeOverride>())
                    throw new InvalidOperationException(path+" needs its contact shade profile");
                if(!pipe.useRenderingLayers)throw new InvalidOperationException(path+" needs Rendering Layers");
                if(!pipe.useSRPBatcher||pipe.gpuResidentDrawerMode!=GPUResidentDrawerMode.InstancedDrawing)
                    throw new InvalidOperationException(path+" needs SRP Batcher and GPU Resident Drawer");
            }
            if(GraphicsSettings.defaultRenderPipeline!=QualitySettings.GetRenderPipelineAssetAt(levels.Length-1)
                ||!GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>())
                throw new InvalidOperationException("Graphics Settings must reference Ultra and the URP global settings");

            // A clean checkout still needs Raw mesh buffers for Surface Cache and BRG variants for the drawer.
            if(PlayerSettings.GetStaticBatchingForPlatform(BuildTarget.StandaloneOSX))
                PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneOSX,false);
            if(EditorGraphicsSettings.defaultMeshBufferTarget!=DefaultMeshBufferTarget.Raw)
                EditorGraphicsSettings.defaultMeshBufferTarget=DefaultMeshBufferTarget.Raw;
            if(EditorGraphicsSettings.batchRendererGroupShaderStrippingMode!=BatchRendererGroupStrippingMode.KeepAll){
                using var graphics=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
                graphics.FindProperty("m_BrgStripping").intValue=(int)BatchRendererGroupStrippingMode.KeepAll;
                graphics.ApplyModifiedPropertiesWithoutUndo();
            }
            if(EditorGraphicsSettings.batchRendererGroupShaderStrippingMode!=BatchRendererGroupStrippingMode.KeepAll
                ||EditorGraphicsSettings.defaultMeshBufferTarget!=DefaultMeshBufferTarget.Raw)
                throw new InvalidOperationException("Graphics Settings need Keep All BRG variants and Raw mesh buffers");
            Debug.Log($"AMHERST setup Succeeded: {string.Join(", ",levels)}, {data.renderingMode}, {data.name}");
        }
        static void Require<T>(UniversalRendererData data) where T:ScriptableRendererFeature {
            if(!data.TryGetRendererFeature<T>(out var feature)||!feature.isActive)
                throw new InvalidOperationException(DataPath+" needs an active "+typeof(T).Name);
        }
    }
}
