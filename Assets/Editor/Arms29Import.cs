using UnityEditor;

// Import settings of the restored weapon art (Resources/Arms29, not in Git), by path.
sealed class Arms29Import : AssetPostprocessor
{
    bool Ours=>assetPath.StartsWith("Assets/Resources/Arms29/");
    void OnPreprocessTexture(){
        if(!Ours)return;
        var t=(TextureImporter)assetImporter;
        t.maxTextureSize=1024;
        if(assetPath.EndsWith("_normal.png"))t.textureType=TextureImporterType.NormalMap;
        if(assetPath.EndsWith("_mask.png"))t.sRGBTexture=false;
    }
    void OnPreprocessModel(){
        if(!Ours)return;
        var m=(ModelImporter)assetImporter;
        m.importAnimation=false;
        m.animationType=ModelImporterAnimationType.None;
        m.materialImportMode=ModelImporterMaterialImportMode.None;
    }
}
