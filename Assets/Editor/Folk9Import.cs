using UnityEngine;
using UnityEditor;

// Import settings for the Rocketbox bodies and motion clips under Assets/Folk9
// (Microsoft Rocketbox, MIT: Assets/Folk9/LICENSE-Rocketbox.txt).
public class Folk9Import : AssetPostprocessor {
    bool Mine=>assetPath.StartsWith("Assets/Folk9/");
    public override uint GetVersion()=>2;
    void OnPreprocessModel(){
        if(!Mine)return;
        bool move=assetPath.StartsWith("Assets/Folk9/Moves/");
        var m=(ModelImporter)assetImporter;
        m.animationType=ModelImporterAnimationType.Legacy;
        m.importAnimation=move;m.animationCompression=ModelImporterAnimationCompression.Off;
        m.isReadable=true;m.importCameras=false;m.importLights=false;
        m.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        m.importNormals=ModelImporterNormals.Import;
        m.importTangents=ModelImporterTangents.CalculateMikk;
        m.importBlendShapes=false;
    }
    void OnPreprocessTexture(){
        var t=(TextureImporter)assetImporter;
        // The recoloured tops Folk9Bake writes: small and opaque.
        if(assetPath.StartsWith("Assets/Resources/Folk9/")){
            t.maxTextureSize=1024;t.anisoLevel=4;t.filterMode=FilterMode.Trilinear;
            t.alphaSource=TextureImporterAlphaSource.None;t.textureCompression=TextureImporterCompression.Compressed;
            return;
        }
        if(!Mine)return;
        if(assetPath.EndsWith("_normal.png")){t.textureType=TextureImporterType.NormalMap;t.flipGreenChannel=true;}
        t.maxTextureSize=1024;t.anisoLevel=4;t.mipmapEnabled=true;
        t.filterMode=FilterMode.Trilinear;
        t.textureCompression=TextureImporterCompression.CompressedHQ;
        if(assetPath.EndsWith("_mask.png")){t.sRGBTexture=false;t.alphaSource=TextureImporterAlphaSource.FromGrayScale;}
        if(assetPath.EndsWith("opacity_color.png")){
            t.alphaIsTransparency=true;t.mipMapsPreserveCoverage=true;t.alphaTestReferenceValue=.4f;
        }
    }
}
