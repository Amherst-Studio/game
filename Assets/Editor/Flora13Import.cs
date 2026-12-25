using UnityEditor;
using UnityEngine;

// The new plants' sheets: leaf coverage kept through the mips, normals as normal maps.
sealed class Flora13Import : AssetPostprocessor
{
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/Flora13/"))return;
        var t=(TextureImporter)assetImporter;
        bool normal=assetPath.Contains("_normal"),bark=assetPath.Contains("/bark_"),shrub=assetPath.Contains("/shrub3");
        t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        t.sRGBTexture=!normal;
        t.mipmapEnabled=true;
        t.wrapMode=bark?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
        t.filterMode=FilterMode.Trilinear;
        t.anisoLevel=bark?8:4;
        t.textureCompression=TextureImporterCompression.CompressedHQ;
        t.maxTextureSize=normal?(bark||shrub?512:1024):bark||shrub?1024:2048;
        if(normal)return;
        t.alphaSource=TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency=!bark;
        t.mipMapsPreserveCoverage=!bark;
        t.alphaTestReferenceValue=.5f;
    }
}
