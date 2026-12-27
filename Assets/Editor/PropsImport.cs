using System.IO;
using UnityEditor;
using UnityEngine;

// Street furniture by Poly Haven (CC0), one folder for each kind in Resources/Props29: <Name>.fbx with the levels of detail,
// <Name>_Base, <Name>_Normal and <Name>_Mask (metallic, occlusion, -, smoothness, as URP Lit wants them).
static class PropsImport{
    internal const string Home="Assets/Resources/Props29/";
    [MenuItem("Amherst/Make street props")]
    public static void Make(){
        foreach(string folder in Directory.GetDirectories(Home)){
            string name=Path.GetFileName(folder),at=Home+name+"/"+name;
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};
            Texture2D Map(string kind){foreach(string end in new[]{".png",".jpg"}){var t=AssetDatabase.LoadAssetAtPath<Texture2D>(at+kind+end);if(t)return t;}return null;}
            var mask=Map("_Mask");
            m.SetTexture("_BaseMap",Map("_Base"));m.SetColor("_BaseColor",Color.white);
            m.SetTexture("_BumpMap",Map("_Normal"));m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap",mask);m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Smoothness",1);
            m.SetTexture("_OcclusionMap",mask);m.EnableKeyword("_OCCLUSIONMAP");m.SetFloat("_OcclusionStrength",1);
            if(name=="Planter"){m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.45f);m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=2450;}
            if(name=="Planter"||name=="CafeSet"){m.SetFloat("_Cull",0);m.doubleSidedGI=true;}      // leaves, and boards of one face
            AssetDatabase.CreateAsset(m,at+".mat");
        }
        AssetDatabase.SaveAssets();Debug.Log("AMHERST props made");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
sealed class PropsAssets:AssetPostprocessor{
    bool Ours=>assetPath.StartsWith(PropsImport.Home,System.StringComparison.Ordinal);
    void OnPreprocessTexture(){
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
        m.importCameras=m.importLights=false;m.isReadable=false;m.bakeAxisConversion=true;m.useFileScale=true;
    }
}
