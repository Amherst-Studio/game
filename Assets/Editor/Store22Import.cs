using UnityEditor;
using UnityEngine;

// Only the selected, locally licensed textures. Do not import the demo settings or scenes.
sealed class Store22Import : AssetPostprocessor {
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/Store22/",System.StringComparison.Ordinal))return;
        var t=(TextureImporter)assetImporter;
        bool sky=assetPath.EndsWith(".exr");
        bool fx=assetPath.EndsWith("Puff.png")||assetPath.EndsWith("PuffSmall.png")||assetPath.EndsWith("Particle.tif");
        // GroundSlope decodes an RGB normal map sampled as sRGB. road_N is unmarked colour.
        t.textureType=TextureImporterType.Default;
        t.textureShape=sky?TextureImporterShape.TextureCube:TextureImporterShape.Texture2D;
        if(sky)t.generateCubemap=TextureImporterGenerateCubemap.Cylindrical;
        t.sRGBTexture=!sky;
        t.alphaSource=fx?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
        t.alphaIsTransparency=fx;
        t.maxTextureSize=fx?512:1024;
        t.mipmapEnabled=!sky;
        t.filterMode=sky?FilterMode.Bilinear:FilterMode.Trilinear;
        t.wrapMode=fx||sky?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
        t.isReadable=false;
        if(sky)t.textureCompression=TextureImporterCompression.Uncompressed;
    }
    void OnPostprocessTexture(Texture2D image){
        if(!assetPath.StartsWith("Assets/Resources/Store22/",System.StringComparison.Ordinal))return;
        var t=(TextureImporter)assetImporter;
        Debug.Log("AMHERST store22 import "+assetPath+" alpha="+t.DoesSourceTextureHaveAlpha());
    }
}
