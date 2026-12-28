using UnityEditor;
using UnityEngine;

static class Props32Races
{
    internal const string Home = "Assets/Resources/Props32Races/";

    [MenuItem("Amherst/Make woodland and race props")]
    public static void Make()
    {
        bool success = MakeMaterial("Timber") & MakeMaterial("Leaves") & MakeMaterial("Circuit") & MakeMaterial("Rally") & MakeMaterial("Finds");
        if (success) success = MakeCourseTemplates();
        AssetDatabase.SaveAssets();
        if (Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1);
    }

    // The source FBXs retain the same GPU-only import settings as other street props.
    // Only these two small templates need CPU data when the course is laid over terrain.
    // Generate them with the joint import and keep their local IDs on subsequent runs.
    static bool MakeCourseTemplates()
    {
        var path = Home + "Circuit.mat";
        if (!AssetDatabase.LoadAssetAtPath<Material>(path)) return false;
        foreach (var name in new[] { "Wrapped", "Tape" })
        {
            var sources = AssetDatabase.LoadAllAssetsAtPath(Home + name + ".fbx");
            for (int level = 0; level < 2; level++)
            {
                string key = name + "_LOD" + level;
                var source = System.Array.Find(sources, asset => asset is Mesh && asset.name == key) as Mesh;
                if (!source)
                {
                    Debug.LogError("Missing course template " + key);
                    return false;
                }
                var target = System.Array.Find(AssetDatabase.LoadAllAssetsAtPath(path),
                    asset => asset is Mesh && asset.name == key) as Mesh;
                bool create = !target;
                if (create) target = new Mesh { name = key };
                else target.Clear();
                target.vertices = source.vertices;
                target.normals = source.normals;
                target.tangents = source.tangents;
                target.uv = source.uv;
                target.triangles = source.triangles;
                if (create) AssetDatabase.AddObjectToAsset(target, path);
                else EditorUtility.SetDirty(target);
            }
        }
        return true;
    }

    static bool MakeMaterial(string name)
    {
        string root = Home + name;
        Texture2D Map(string suffix) => AssetDatabase.LoadAssetAtPath<Texture2D>(root + suffix + ".png");
        var color = Map("_Base");
        var normal = Map("_Normal");
        var mask = Map("_Mask");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!color || !normal || !mask || !shader)
        {
            Debug.LogError("Props32Races requires URP Lit and atlas " + name);
            return false;
        }

        var material = AssetDatabase.LoadAssetAtPath<Material>(root + ".mat");
        bool create = !material;
        if (create) material = new Material(shader) { name = name };
        material.enableInstancing = true;
        material.SetTexture("_BaseMap", color);
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BumpMap", normal);
        material.EnableKeyword("_NORMALMAP");
        material.SetTexture("_MetallicGlossMap", mask);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.SetFloat("_Smoothness", 1);
        material.SetTexture("_OcclusionMap", mask);
        material.EnableKeyword("_OCCLUSIONMAP");
        material.SetFloat("_OcclusionStrength", 1);
        if (name == "Leaves" || name == "Circuit" || name == "Rally")
        {
            material.SetFloat("_AlphaClip", 1);
            material.SetFloat("_Cutoff", .45f);
            material.SetFloat("_Cull", 0);
            material.EnableKeyword("_ALPHATEST_ON");
            material.doubleSidedGI = true;
            material.renderQueue = 2450;
        }
        if (name == "Finds")
        {
            var glow = Map("_Glow");
            if (!glow) { Debug.LogError("Missing finds emission map"); return false; }
            material.SetTexture("_EmissionMap", glow);
            material.EnableKeyword("_EMISSION");
            material.SetFloat("_Cull", 0);
        }
        if (create) AssetDatabase.CreateAsset(material, root + ".mat");
        else EditorUtility.SetDirty(material);
        return true;
    }
}

sealed class Props32RacesAssets : AssetPostprocessor
{
    public override uint GetVersion()=>1; // Raise it when these settings change, so cached models import again.
    bool Ours => assetPath.StartsWith(Props32Races.Home, System.StringComparison.Ordinal);

    void OnPreprocessTexture()
    {
        if (!Ours) return;
        var t = (TextureImporter)assetImporter;
        bool normal = assetPath.Contains("_Normal"), mask = assetPath.Contains("_Mask");
        t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.sRGBTexture = !normal && !mask;
        t.mipmapEnabled = true;
        t.filterMode = FilterMode.Trilinear;
        t.anisoLevel = 4;
        t.maxTextureSize = 2048;
        t.textureCompression = normal ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
    }

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var m = (ModelImporter)assetImporter;
        m.materialImportMode = ModelImporterMaterialImportMode.None;
        m.importAnimation = false;
        m.animationType = ModelImporterAnimationType.None;
        m.importCameras = m.importLights = false;
        m.isReadable = false;
        // The export already points every front along +Z. Baking the axes again turns it around.
        m.bakeAxisConversion = false;
        m.useFileScale = true;
    }
}

