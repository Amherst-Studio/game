using UnityEditor;
using UnityEngine;

public static class Props32People {
    internal const string Home="Assets/Resources/Props32People/";

    [MenuItem("Amherst/Make mission clothes")]
    public static void Make(){
        bool ok=Atlas("Cloth")&&Atlas("Trims")&&Atlas("Desk")&&Atlas("Things");
        AssetDatabase.SaveAssets();
        if(Application.isBatchMode)EditorApplication.Exit(ok?0:1);
    }
    static bool Atlas(string name){
        string path=Home+name;
        var color=AssetDatabase.LoadAssetAtPath<Texture2D>(path+"_Base.png");
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(path+"_Normal.png");
        var mask=AssetDatabase.LoadAssetAtPath<Texture2D>(path+"_Mask.png");
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(!color||!normal||!mask||!shader){
            Debug.LogError("Props32People needs three maps for "+name+" and URP Lit");
            return false;
        }
        var m=AssetDatabase.LoadAssetAtPath<Material>(path+".mat");
        if(!m){
            m=new Material(shader){name=name};
            AssetDatabase.CreateAsset(m,path+".mat");
        }
        m.shader=shader;m.enableInstancing=true;
        m.SetTexture("_BaseMap",color);m.SetColor("_BaseColor",Color.white);
        m.SetTexture("_BumpMap",normal);m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_MetallicGlossMap",mask);m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Smoothness",1);
        m.SetTexture("_OcclusionMap",mask);m.EnableKeyword("_OCCLUSIONMAP");m.SetFloat("_OcclusionStrength",1);
        m.SetFloat("_Cull",0);m.doubleSidedGI=true;
        EditorUtility.SetDirty(m);
        return true;
    }
}

sealed class Props32PeopleAssets:AssetPostprocessor {
    public override uint GetVersion()=>1; // Raise it when these settings change, so cached models import again.
    void OnPreprocessModel(){
        if(!assetPath.StartsWith(Props32People.Home,System.StringComparison.Ordinal))return;
        var m=(ModelImporter)assetImporter;
        m.materialImportMode=ModelImporterMaterialImportMode.None;
        m.importAnimation=false;m.animationType=ModelImporterAnimationType.None;
        m.importCameras=m.importLights=false;
        m.isReadable=assetPath.EndsWith("/Cape.fbx",System.StringComparison.Ordinal)||
            assetPath.EndsWith("/Gourd.fbx",System.StringComparison.Ordinal);
        // The export already points every front along +Z. Baking the axes again turns it around.
        m.bakeAxisConversion=false;m.useFileScale=true;
    }
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith(Props32People.Home,System.StringComparison.Ordinal))return;
        var t=(TextureImporter)assetImporter;
        bool normal=assetPath.Contains("_Normal"),mask=assetPath.Contains("_Mask");
        t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        t.sRGBTexture=!normal&&!mask;t.mipmapEnabled=true;t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;t.maxTextureSize=2048;
        t.textureCompression=normal?TextureImporterCompression.CompressedHQ:TextureImporterCompression.Compressed;
    }
}
