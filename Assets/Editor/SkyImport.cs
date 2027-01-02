using UnityEditor;
using UnityEngine;

// The photographs of the sky (Poly Haven, CC0) as Unity cubemaps in the format for light of any brightness.
sealed class SkyImport:AssetPostprocessor{
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/TownLight/Skies/",System.StringComparison.Ordinal))return;
        var t=(TextureImporter)assetImporter;
        t.textureType=TextureImporterType.Default;t.textureShape=TextureImporterShape.TextureCube;
        t.generateCubemap=TextureImporterGenerateCubemap.Cylindrical;
        t.sRGBTexture=false;t.alphaSource=TextureImporterAlphaSource.None;
        // LightRig also uses each sky as its specular reflection. Convolution needs the full mip chain.
        t.mipmapEnabled=true;
        t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;t.isReadable=false;
        t.maxTextureSize=4096;t.textureCompression=TextureImporterCompression.CompressedHQ;
    }
}
