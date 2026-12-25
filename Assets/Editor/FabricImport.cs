using UnityEditor;

// Detail maps for the record-built town: linear data (HDRP detail map layout), tiled, mipmapped.
sealed class FabricImport : AssetPostprocessor
{
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/Fabric/"))return;
        var t=(TextureImporter)assetImporter;
        t.textureType=TextureImporterType.Default;
        t.sRGBTexture=false;
        t.alphaSource=TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency=false;
        t.wrapMode=UnityEngine.TextureWrapMode.Repeat;
        t.filterMode=UnityEngine.FilterMode.Trilinear;
        t.mipmapEnabled=true;
        t.anisoLevel=8;
        t.maxTextureSize=1024;
        t.textureCompression=TextureImporterCompression.CompressedHQ;
    }
}
