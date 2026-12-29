using UnityEditor;
using UnityEngine;

public static class Props32Wheels
{
    internal const string Home="Assets/Resources/Props32Wheels/";

    [MenuItem("Amherst/Make Props32 wheels")]
    public static void Make(){
        bool ready=MakeMaterial("Found") & MakeMaterial("Transit");
        AssetDatabase.SaveAssets();
        if(Application.isBatchMode)EditorApplication.Exit(ready?0:1);
    }

    static bool MakeMaterial(string name){
        string path=Home+name;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        var color=AssetDatabase.LoadAssetAtPath<Texture2D>(path+"_Base.png");
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(path+"_Normal.png");
        var mask=AssetDatabase.LoadAssetAtPath<Texture2D>(path+"_Mask.png");
        var emission=name=="Transit"?AssetDatabase.LoadAssetAtPath<Texture2D>(path+"_Glow.png"):null;
        if(!shader||!color||!normal||!mask||name=="Transit"&&!emission){
            Debug.LogError("Missing URP Lit shader or texture for Props32Wheels/"+name);
            return false;
        }
        var m=AssetDatabase.LoadAssetAtPath<Material>(path+".mat");
        bool create=!m;
        if(create)m=new Material(shader){name=name};
        m.shader=shader;
        m.enableInstancing=true;
        m.SetTexture("_BaseMap",color);
        m.SetColor("_BaseColor",Color.white);
        m.SetTexture("_BumpMap",normal);
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_MetallicGlossMap",mask);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetFloat("_Smoothness",1);
        m.SetTexture("_OcclusionMap",mask);
        m.EnableKeyword("_OCCLUSIONMAP");
        m.SetFloat("_OcclusionStrength",1);
        if(emission){
            m.SetTexture("_EmissionMap",emission);
            // A black emission makes Unity drop the keyword on saving, and the player then lacks the shader: LitGlow turns it on later.
            m.SetColor("_EmissionColor",Color.white);
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
            m.EnableKeyword("_EMISSION");
        }
        if(create)AssetDatabase.CreateAsset(m,path+".mat");
        else EditorUtility.SetDirty(m);
        return true;
    }
}
sealed class Props32WheelsAssets:AssetPostprocessor{
    public override uint GetVersion()=>2; // Reimport cached models and sheets when these settings change.
    bool Ours=>assetPath.StartsWith(Props32Wheels.Home,System.StringComparison.Ordinal);
    void OnPreprocessTexture(){
        // The parked club bikes share this color sheet. Keep the rider's detail map intact.
        if(assetPath=="Assets/Resources/Factions28/bike.png"){
            ((TextureImporter)assetImporter).maxTextureSize=1024;
            return;
        }
        if(!Ours)return;
        var t=(TextureImporter)assetImporter;
        bool normal=assetPath.Contains("_Normal"),mask=assetPath.Contains("_Mask");
        t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        t.sRGBTexture=!normal&&!mask;t.mipmapEnabled=true;t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;t.maxTextureSize=2048;
        t.textureCompression=normal?TextureImporterCompression.CompressedHQ:TextureImporterCompression.Compressed;
    }
    void OnPreprocessModel(){
        if(!Ours)return;
        var m=(ModelImporter)assetImporter;
        m.materialImportMode=ModelImporterMaterialImportMode.None;m.importAnimation=false;m.animationType=ModelImporterAnimationType.None;
        m.importCameras=m.importLights=false;m.isReadable=false;m.useFileScale=true;
        // The export already points muzzle and nose along +Z. Baking the axes again turns them around.
        m.bakeAxisConversion=false;
    }
}
