using UnityEditor;
using UnityEngine;

// The doe of Wild22: one skin on a generic rig with five clips, made by tools/wild22/make-doe.py.
sealed class Wild22Import : AssetPostprocessor
{
    bool Ours => assetPath.StartsWith("Assets/Resources/Wild22/");
    // Bump after a change below, or models already imported keep the old settings.
    public override uint GetVersion() => 1;

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        t.sRGBTexture = true; t.mipmapEnabled = true; t.maxTextureSize = 1024;
        t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.globalScale = .23f;                    // .95 m at the withers
        m.animationType = ModelImporterAnimationType.Generic;
        m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        m.importAnimation = true;
        m.animationCompression = ModelImporterAnimationCompression.Optimal;
        m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None;
        m.importCameras = m.importLights = false; m.isReadable = false;
        m.materialImportMode = ModelImporterMaterialImportMode.None;
        m.generateMeshLods = true;               // Unity's own levels of detail
    }

    void OnPreprocessAnimation()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        var clips = m.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
            c.loopTime = !c.name.StartsWith("Fall");
        }
        m.clipAnimations = clips;
    }
}
