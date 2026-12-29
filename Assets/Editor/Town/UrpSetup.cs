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
        const string Home="Assets/Town/Settings",DataPath=Home+"/TownRenderer.asset";
        // The quality levels of ProjectSettings/QualitySettings.asset, in its order. Each has its own URP asset; they differ in the shadows of the sun, in contact shade
        // (their volume profiles) and in box projection of reflection probes, which High and Ultra have.
        // The game picks one in Gfx15Apply (Gfx15.cs).
        static readonly (string name,string path,float far,int size,int cascades,Vector3 split,bool box)[] Levels={
            ("Low",Home+"/TownURP-Low.asset",80,1024,2,new Vector3(.062f,.165f,.42f),false),
            ("Medium",Home+"/TownURP-Medium.asset",118,2048,4,new Vector3(.062f,.165f,.42f),false),
            ("High",Home+"/TownURP-High.asset",165,4096,4,new Vector3(.045f,.13f,.38f),true),
            ("Ultra",Home+"/TownURP.asset",230,4096,4,new Vector3(.045f,.13f,.38f),true)};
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
            graphics.FindProperty("m_BrgStripping").intValue=(int)BatchRendererGroupStrippingMode.KeepAll;
            // Scene detection misses the exponential fog enabled at runtime.
            graphics.FindProperty("m_FogStripping").intValue=1;
            graphics.FindProperty("m_FogKeepExp").boolValue=true;
            graphics.FindProperty("m_FogKeepLinear").boolValue=false;
            graphics.FindProperty("m_FogKeepExp2").boolValue=false;
            graphics.ApplyModifiedPropertiesWithoutUndo();
            var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(DataPath);
            if(!data){
                var make=typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
                make.Invoke(null,new object[]{DataPath,RendererType.UniversalRenderer,false,"Renderer"});
                data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(DataPath);
            }
            data.renderingMode=RenderingMode.ForwardPlus;data.depthPrimingMode=DepthPrimingMode.Auto;     // why: Gfx15.cs
            Feature<SurfaceCacheGIRendererFeature>(data,"Surface Cache");Feature<ScreenSpaceReflectionRendererFeature>(data,"Screen Space Reflection");
            Feature<ScreenSpaceAmbientOcclusion>(data,"Screen Space Ambient Occlusion");   // its values: the volume profile inside the URP asset of each quality level
            Feature<DecalRendererFeature>(data,"Decal");
            // Left to itself URP picks the DBuffer on a Mac. Why not: Marks18.cs
            var decals=new SerializedObject(data.rendererFeatures.OfType<DecalRendererFeature>().First());
            Set(decals,"m_Settings.technique",p=>p.intValue=2);        // screen space
            Set(decals,"m_Settings.screenSpaceSettings.normalBlend",p=>p.intValue=0);Set(decals,"m_Settings.maxDrawDistance",p=>p.floatValue=250);
            decals.ApplyModifiedPropertiesWithoutUndo();
            if(!QualitySettings.names.SequenceEqual(Levels.Select(l=>l.name)))
                throw new InvalidOperationException("ProjectSettings/QualitySettings.asset must hold the levels "+string.Join(", ",Levels.Select(l=>l.name)));
            var pipes=Levels.Select(l=>Pipe(data,l.path,l.far,l.size,l.cascades,l.split,l.box)).ToArray();
            for(int i=0;i<pipes.Length;i++){QualitySettings.SetQualityLevel(i,false);QualitySettings.renderPipeline=pipes[i];}
            var pipe=pipes[pipes.Length-1];
            GraphicsSettings.defaultRenderPipeline=pipe;EditorUtility.SetDirty(data);
            typeof(UniversalRenderPipeline).Assembly.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineGlobalSettings")
                .GetMethod("Ensure",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public).Invoke(null,new object[]{true});
            AssetDatabase.SaveAssets();
            bool ok=GraphicsSettings.defaultRenderPipeline==pipe&&Enumerable.Range(0,pipes.Length).All(i=>QualitySettings.GetRenderPipelineAssetAt(i)==pipes[i])&&data.renderingMode==RenderingMode.ForwardPlus&&pipe.gpuResidentDrawerMode==GPUResidentDrawerMode.InstancedDrawing
                &&EditorGraphicsSettings.batchRendererGroupShaderStrippingMode==BatchRendererGroupStrippingMode.KeepAll&&data.rendererFeatures.OfType<SurfaceCacheGIRendererFeature>().Any()
                &&data.rendererFeatures.OfType<ScreenSpaceReflectionRendererFeature>().Any()
                &&data.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().Any()&&data.rendererFeatures.OfType<DecalRendererFeature>().Any();
            Debug.Log($"AMHERST setup {(ok?"Succeeded":"INCOMPLETE")}: {string.Join(", ",pipes.Select(p=>p.name))}, {data.renderingMode}, drawer {pipe.gpuResidentDrawerMode}, variants {EditorGraphicsSettings.batchRendererGroupShaderStrippingMode}, buffers {EditorGraphicsSettings.defaultMeshBufferTarget}, features {string.Join(", ",data.rendererFeatures.Select(f=>f.GetType().Name))}");
        }
        static UniversalRenderPipelineAsset Pipe(UniversalRendererData data,string path,float far,int size,int cascades,Vector3 split,bool box){
            var pipe=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if(!pipe){pipe=UniversalRenderPipelineAsset.Create(data);AssetDatabase.CreateAsset(pipe,path);}
            pipe.supportsHDR=true;pipe.msaaSampleCount=4;pipe.useSRPBatcher=true;pipe.supportsCameraDepthTexture=true;
            pipe.gpuResidentDrawerMode=GPUResidentDrawerMode.InstancedDrawing;
            pipe.shadowDistance=far;pipe.shadowCascadeCount=cascades;pipe.cascade2Split=.22f;pipe.cascade4Split=split;
            var set=new SerializedObject(pipe);
            Set(set,"m_MainLightShadowmapResolution",p=>p.intValue=size);Set(set,"m_SoftShadowsSupported",p=>p.boolValue=true);Set(set,"m_ReflectionProbeBoxProjection",p=>p.boolValue=box);
            set.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(pipe);
            return pipe;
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
