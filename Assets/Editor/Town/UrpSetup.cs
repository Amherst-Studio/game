using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The project settings the move to URP needs (URP.md): URP with Forward+, GPU Resident Drawer, Surface Cache,
// Screen Space Reflection, Screen Space Ambient Occlusion, decals.
// Safe to repeat. Run: tools/bake.sh <lab> --method Amherst.Town.UrpSetup.Run
namespace Amherst.Town
{
    public static class UrpSetup {
        const string Home="Assets/Town/Settings",PipePath=Home+"/TownURP.asset",DataPath=Home+"/TownRenderer.asset";
        internal static void Folder(string path){
            if(AssetDatabase.IsValidFolder(path))return;
            var up=System.IO.Path.GetDirectoryName(path).Replace('\\','/');Folder(up);AssetDatabase.CreateFolder(up,System.IO.Path.GetFileName(path));
        }
        public static void Run(){
            try{Apply();if(Application.isBatchMode)EditorApplication.Exit(0);}
            catch(Exception e){Debug.LogException(e);Debug.Log("AMHERST setup FAILED");if(Application.isBatchMode)EditorApplication.Exit(1);}
        }
        [MenuItem("Amherst/URP settings")]
        public static void Apply(){
            Folder(Home);
            // Surface Cache and the Resident Drawer both want these.
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneOSX,false);
            EditorGraphicsSettings.defaultMeshBufferTarget=DefaultMeshBufferTarget.Raw;
            var graphics=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            graphics.FindProperty("m_BrgStripping").intValue=(int)BatchRendererGroupStrippingMode.KeepAll;graphics.ApplyModifiedPropertiesWithoutUndo();
            var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(DataPath);
            if(!data){
                var make=typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
                make.Invoke(null,new object[]{DataPath,RendererType.UniversalRenderer,false,"Renderer"});
                data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(DataPath);
            }
            data.renderingMode=RenderingMode.ForwardPlus;data.depthPrimingMode=DepthPrimingMode.Auto;     // why: Gfx15.cs
            Feature<SurfaceCacheGIRendererFeature>(data,"Surface Cache");Feature<ScreenSpaceReflectionRendererFeature>(data,"Screen Space Reflection");
            Feature<ScreenSpaceAmbientOcclusion>(data,"Screen Space Ambient Occlusion");   // its values: Contact18.cs
            Feature<DecalRendererFeature>(data,"Decal");
            // Left to itself URP picks the DBuffer on a Mac. Why not: Marks18.cs
            var decals=new SerializedObject(data.rendererFeatures.OfType<DecalRendererFeature>().First());
            Set(decals,"m_Settings.technique",p=>p.intValue=2);        // screen space
            Set(decals,"m_Settings.screenSpaceSettings.normalBlend",p=>p.intValue=0);Set(decals,"m_Settings.maxDrawDistance",p=>p.floatValue=250);
            decals.ApplyModifiedPropertiesWithoutUndo();
            var pipe=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipePath);
            if(!pipe){pipe=UniversalRenderPipelineAsset.Create(data);AssetDatabase.CreateAsset(pipe,PipePath);}
            pipe.supportsHDR=true;pipe.msaaSampleCount=1;pipe.useSRPBatcher=true;pipe.supportsCameraDepthTexture=true;
            pipe.shadowDistance=150;pipe.shadowCascadeCount=4;
            pipe.gpuResidentDrawerMode=GPUResidentDrawerMode.InstancedDrawing;
            var set=new SerializedObject(pipe);
            Set(set,"m_MainLightShadowmapResolution",p=>p.intValue=4096);Set(set,"m_SoftShadowsSupported",p=>p.boolValue=true);
            set.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(pipe);EditorUtility.SetDirty(data);
            GraphicsSettings.defaultRenderPipeline=pipe;QualitySettings.renderPipeline=pipe;
            typeof(UniversalRenderPipeline).Assembly.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineGlobalSettings")
                .GetMethod("Ensure",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public).Invoke(null,new object[]{true});
            AssetDatabase.SaveAssets();
            bool ok=GraphicsSettings.defaultRenderPipeline==pipe&&data.renderingMode==RenderingMode.ForwardPlus&&pipe.gpuResidentDrawerMode==GPUResidentDrawerMode.InstancedDrawing
                &&EditorGraphicsSettings.batchRendererGroupShaderStrippingMode==BatchRendererGroupStrippingMode.KeepAll&&data.rendererFeatures.OfType<SurfaceCacheGIRendererFeature>().Any()
                &&data.rendererFeatures.OfType<ScreenSpaceReflectionRendererFeature>().Any()
                &&data.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().Any()&&data.rendererFeatures.OfType<DecalRendererFeature>().Any();
            Debug.Log($"AMHERST setup {(ok?"Succeeded":"INCOMPLETE")}: {pipe.name}, {data.renderingMode}, drawer {pipe.gpuResidentDrawerMode}, variants {EditorGraphicsSettings.batchRendererGroupShaderStrippingMode}, buffers {EditorGraphicsSettings.defaultMeshBufferTarget}, features {string.Join(", ",data.rendererFeatures.Select(f=>f.GetType().Name))}");
        }
        static void Set(SerializedObject o,string name,Action<SerializedProperty> how){
            var p=o.FindProperty(name);if(p==null)throw new InvalidOperationException("no property "+name);how(p);
        }
        static void Feature<T>(UniversalRendererData data,string name) where T:ScriptableRendererFeature {
            if(data.rendererFeatures.OfType<T>().Any())return;
            var f=ScriptableObject.CreateInstance<T>();f.name=name;AssetDatabase.AddObjectToAsset(f,data);AssetDatabase.SaveAssets();
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f,out _,out long id);
            var o=new SerializedObject(data);var list=o.FindProperty("m_RendererFeatures");var map=o.FindProperty("m_RendererFeatureMap");
            int n=list.arraySize;list.arraySize=n+1;list.GetArrayElementAtIndex(n).objectReferenceValue=f;
            map.arraySize=n+1;map.GetArrayElementAtIndex(n).longValue=id;o.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
