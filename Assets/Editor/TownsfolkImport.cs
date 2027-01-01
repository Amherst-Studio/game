using UnityEditor;

// People20Build attaches the imported middle skin to the crowd rig's skeleton.
sealed class TownsfolkImport : AssetPostprocessor
{
    public override uint GetVersion() => 1;

    void OnPreprocessModel()
    {
        const string people = "Assets/MetaHumans/People/";
        if (!assetPath.StartsWith(people, System.StringComparison.Ordinal) ||
            !assetPath.EndsWith("_mid.fbx", System.StringComparison.Ordinal) ||
            assetPath.StartsWith(people + "Cameron/", System.StringComparison.Ordinal)) return;

        var model = (ModelImporter)assetImporter;
        model.isReadable = true;
        model.generateMeshLods = true;
        model.maximumMeshLod = 1;
        model.meshLodGenerationFlags = 0; // Keep LOD1 even if Discard Odd Levels was set.
    }
}
