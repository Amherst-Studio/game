using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Amherst;

public static class BuildAmherst
{
    const string MainScene="Assets/Amherst.unity";
    const string PipelinePath="Assets/ValleyHDRP.asset";
    const string MaterialPath="Assets/Resources/TownSurface.mat";
    static void Texture(string file,int size,bool sky=false){
        var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/"+file);
        importer.maxTextureSize=size;
        importer.wrapMode=sky||file.EndsWith("png")?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
        importer.mipmapEnabled=true;
        if(sky){
            importer.textureShape=TextureImporterShape.TextureCube;
            importer.generateCubemap=TextureImporterGenerateCubemap.AutoCubemap;
            importer.sRGBTexture=false;
        }
        importer.SaveAndReimport();
    }
    [MenuItem("Amherst/Prepare player")]
    public static void Prepare(){
        PlayerSettings.productName="Amherst";
        PlayerSettings.companyName="Long Way Home";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"local.amherst.homecoming");
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1920;PlayerSettings.defaultScreenHeight=1080;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=false;
        PlayerSettings.allowHDRDisplaySupport=false;
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ValleyIcon.png");
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Application);
        // OSXStandalone comes with Mac Build Support, which a Windows editor need not have.
        // Windows keeps Unity's own choice of Direct3D version.
#if UNITY_EDITOR_OSX
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneOSX,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneOSX,new[]{GraphicsDeviceType.Metal});
        UnityEditor.OSXStandalone.UserBuildSettings.architecture=OSArchitecture.ARM64;
#endif
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone,ManagedStrippingLevel.Minimal);
        var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var input=settings.FindProperty("activeInputHandler");
        if(input!=null){input.intValue=1;settings.ApplyModifiedPropertiesWithoutUndo();}
        Texture("qwantani_sunset_puresky.hdr",1024,true);
        Texture("streetSigns.png",4096);Texture("Central.png",4096);Texture("PioneerValley.png",4096);
        var pipeline=AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(PipelinePath);
        if(!pipeline){
            pipeline=ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
            AssetDatabase.CreateAsset(pipeline,PipelinePath);
        }
        var options=pipeline.currentPlatformRenderPipelineSettings;
        options.supportedLitShaderMode=RenderPipelineSettings.SupportedLitShaderMode.ForwardOnly;
        options.supportShadowMask=false;options.supportSSR=true;options.supportSSGI=false;
        options.supportSSAO=true;options.supportSubsurfaceScattering=false;
        options.supportVolumetrics=false;options.supportVolumetricClouds=false;
        options.supportDecals=false;options.supportDistortion=false;
        options.supportWater=false;options.supportRayTracing=false;
        options.supportLightLayers=false;options.supportMotionVectors=true;
        options.supportCustomPass=false;options.msaaSampleCount=MSAASamples.None;
        pipeline.currentPlatformRenderPipelineSettings=options;
        EditorUtility.SetDirty(pipeline);
        GraphicsSettings.defaultRenderPipeline=pipeline;
        QualitySettings.renderPipeline=pipeline;
        QualitySettings.vSyncCount=0;QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
        var surface=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if(!surface){
            surface=new Material(Shader.Find("HDRP/Lit"));
            AssetDatabase.CreateAsset(surface,MaterialPath);
        }
        surface.enableInstancing=true;surface.SetFloat("_DoubleSidedEnable",1);
        surface.SetFloat("_CullMode",0);surface.SetFloat("_CullModeForward",0);
        HDMaterial.ValidateMaterial(surface);
        EditorUtility.SetDirty(surface);
        const string detailPath="Assets/Resources/PavementDetail.png";
        var micro=(TextureImporter)AssetImporter.GetAtPath(detailPath);
        micro.sRGBTexture=false;micro.alphaIsTransparency=false;micro.mipmapEnabled=true;
        micro.wrapMode=TextureWrapMode.Repeat;micro.anisoLevel=12;micro.SaveAndReimport();
        const string groundPath="Assets/Resources/Roadbed.mat";
        var ground=AssetDatabase.LoadAssetAtPath<Material>(groundPath);
        if(!ground){ground=new Material(surface);AssetDatabase.CreateAsset(ground,groundPath);}
        ground.SetTexture("_DetailMap",AssetDatabase.LoadAssetAtPath<Texture2D>(detailPath));
        ground.SetTextureScale("_DetailMap",new Vector2(21,21));
        ground.SetFloat("_LinkDetailsWithBase",0);
        ground.SetFloat("_DetailAlbedoScale",1.36f);ground.SetFloat("_DetailNormalScale",.95f);
        ground.SetFloat("_Smoothness",.3f);
        HDMaterial.ValidateMaterial(ground);EditorUtility.SetDirty(ground);
        const string leavesPath="Assets/Resources/Canopy.mat";
        const string imagePath="Assets/Resources/northern_foliage.png";
        var leafTex=(TextureImporter)AssetImporter.GetAtPath(imagePath);
        leafTex.mipMapsPreserveCoverage=true;leafTex.alphaTestReferenceValue=.42f;
        leafTex.alphaIsTransparency=true;leafTex.SaveAndReimport();
        var leaves=AssetDatabase.LoadAssetAtPath<Material>(leavesPath);
        if(!leaves){leaves=new Material(surface);AssetDatabase.CreateAsset(leaves,leavesPath);}
        leaves.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(imagePath));
        leaves.SetFloat("_AlphaCutoffEnable",1);leaves.SetFloat("_AlphaCutoff",.42f);
        leaves.SetFloat("_DoubleSidedNormalMode",2);leaves.SetFloat("_Smoothness",.21f);
        leaves.enableInstancing=true;
        HDMaterial.ValidateMaterial(leaves);EditorUtility.SetDirty(leaves);
        if(!File.Exists(MainScene)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Amherst").AddComponent<Homecoming>();
            EditorSceneManager.SaveScene(scene,MainScene);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(MainScene,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("AMHERST prepared "+pipeline.name);
    }
    static bool Preview=>System.Environment.GetEnvironmentVariable("AMHERST_PREVIEW")=="bridges";
    [MenuItem("Amherst/Build for Apple Silicon")]
    public static void Mac()=>Player(BuildTarget.StandaloneOSX,Preview?"../Amherst Bridges.app":"../Amherst.app");
    // Lands in Builds/, which Git ignores. scripts/build-windows.ps1 runs this from a command line.
    [MenuItem("Amherst/Build for Windows")]
    public static void Windows()=>Player(BuildTarget.StandaloneWindows64,Preview?"Builds/Windows-Preview/Amherst.exe":"Builds/Windows/Amherst.exe");
    static void Player(BuildTarget target,string place){
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))
            throw new BuildFailedException("This Unity has no build support for "+target+". Add it in Unity Hub under Installs, Add modules.");
        if(!File.Exists(MainScene))Prepare();
        PrepareLaneFilter.Ensure(AssetDatabase.LoadAssetAtPath<Material>(MaterialPath));
        PlayerSettings.defaultScreenWidth=1920;PlayerSettings.defaultScreenHeight=1080;
        PlayerSettings.enableFrameTimingStats=true;
        var track=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Cinder.jpg");
        if(track.maxTextureSize!=4096)Texture("Cinder.jpg",4096);
        foreach(string file in new[]{"Fronds.png","TrailGrass.png"}){
            var fronds=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/"+file);
            if(!fronds.mipMapsPreserveCoverage||!fronds.alphaIsTransparency||fronds.wrapMode!=TextureWrapMode.Clamp){
                fronds.mipmapEnabled=true;fronds.alphaIsTransparency=true;
                fronds.mipMapsPreserveCoverage=true;fronds.alphaTestReferenceValue=.38f;
                fronds.wrapMode=TextureWrapMode.Clamp;fronds.filterMode=FilterMode.Trilinear;fronds.anisoLevel=8;
                fronds.SaveAndReimport();
            }
        }
        foreach(string file in new[]{"kloofendal_48d_partly_cloudy_puresky.hdr","kloofendal_overcast_puresky.hdr"}){
            var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/"+file);
            if(importer.textureShape!=TextureImporterShape.TextureCube)Texture(file,1024,true);
        }
        // A real material asset keeps the HDRP alpha-test/detail variant
        // in the Metal player. UV1 uses the terrain detail scale.
        const string detail="Assets/Resources/AsphaltWork.png";
        const string layer="Assets/Resources/RoadRepairs.mat";
        var pavement=(TextureImporter)AssetImporter.GetAtPath(detail);
        if(!pavement.alphaIsTransparency||pavement.anisoLevel!=12||pavement.wrapMode!=TextureWrapMode.Clamp){
            pavement.mipmapEnabled=true;pavement.alphaIsTransparency=true;
            pavement.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
            pavement.maxTextureSize=2048;pavement.anisoLevel=12;pavement.wrapMode=TextureWrapMode.Clamp;
            pavement.textureCompression=TextureImporterCompression.CompressedHQ;
            pavement.SaveAndReimport();
        }
        var repairs=AssetDatabase.LoadAssetAtPath<Material>(layer);
        if(repairs==null){
            repairs=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Roadbed.mat"));
            AssetDatabase.CreateAsset(repairs,layer);
        }
        repairs.SetFloat("_AlphaCutoffEnable",1);repairs.SetFloat("_AlphaCutoff",.37f);
        repairs.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(detail));
        repairs.SetFloat("_UVDetail",1);
        repairs.SetVector("_UVDetailsMappingMask",new Vector4(0,1,0,0));
        repairs.SetFloat("_DetailAlbedoScale",1.35f);repairs.SetFloat("_DetailNormalScale",.84f);
        HDMaterial.ValidateMaterial(repairs);EditorUtility.SetDirty(repairs);
        const string wetPath="Assets/Resources/Weatherbed.mat";
        var wet=AssetDatabase.LoadAssetAtPath<Material>(wetPath);
        if(wet==null){
            wet=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Roadbed.mat"));
            wet.SetTexture("_MaskMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/PavementDetail.png"));
            AssetDatabase.CreateAsset(wet,wetPath);
            HDMaterial.ValidateMaterial(wet);EditorUtility.SetDirty(wet);AssetDatabase.SaveAssets();
        }
        // Ensure HDRP keeps the instanced metallic, smoothness and
        // emission variant used by the fleet's color lookup tables.
        const string fleetPath="Assets/Resources/AutoFinish.mat";
        var auto=AssetDatabase.LoadAssetAtPath<Material>(fleetPath);
        if(auto==null){
            auto=new Material(AssetDatabase.LoadAssetAtPath<Material>(MaterialPath));
            auto.SetTexture("_MaskMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/PavementDetail.png"));

            auto.SetColor("_EmissiveColor",Color.white);
            auto.enableInstancing=true;
            AssetDatabase.CreateAsset(auto,fleetPath);
            HDMaterial.ValidateMaterial(auto);EditorUtility.SetDirty(auto);AssetDatabase.SaveAssets();
        }
        if(!auto.IsKeywordEnabled("_EMISSIVE_COLOR_MAP")){
            // A persistent texture reference is required for the Lit keyword
            // to survive asset serialization. Runtime fills in the lamp table.
            auto.SetTexture("_EmissiveColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/PavementDetail.png"));
            HDMaterial.ValidateMaterial(auto);
            if(!auto.IsKeywordEnabled("_EMISSIVE_COLOR_MAP"))throw new BuildFailedException("Missing vehicle emission map");
            EditorUtility.SetDirty(auto);
        }
        // Drawn by RenderMeshInstanced. Without serialized instanced materials
        // Unity strips the Metal variants and draws every pane at the origin.
        foreach(var part in new[]{"AutoGlass","TireShade"}){
            string path="Assets/Resources/"+part+".mat";
            if(AssetDatabase.LoadAssetAtPath<Material>(path)!=null)continue;
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/"+part+".shader");
            AssetDatabase.CreateAsset(new Material(shader){enableInstancing=true},path);
        }
        BuildExtras.Ensure();
        AssetDatabase.SaveAssets();
        var options=BuildOptions.CompressWithLz4;
        // Metal graphics-state capture requires a development player. Keep
        // it separate from both the normal build and any existing saves.
        if(System.Environment.GetEnvironmentVariable("AMHERST_TRACE")=="1"){
            if(!Preview)
                throw new BuildFailedException("Use a preview player for the state trace");
            options|=BuildOptions.Development;
        }
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{MainScene},locationPathName=Path.GetFullPath(place),
            target=target,options=options
        });
        Debug.Log($"AMHERST build {report.summary.result}, {target}, {report.summary.totalSize/1048576} MiB, {report.summary.totalTime.TotalSeconds:F1} s");
        if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(target+" build failed");
    }
}
