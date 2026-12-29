using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class Bike29Build
{
    const string Bike29Folder = "Assets/Resources/Bike29/";
    const string Bike29Source = Bike29Folder + "bike.fbx";
    const string Bike29Prefab = Bike29Folder + "TownBike.prefab";

    static Material Bike29Lit(Material imported)
    {
        var name = imported.name;
        var fields = name.Split('_');
        if (fields.Length != 3 || !ColorUtility.TryParseHtmlString("#" + fields[2], out var color))
            throw new InvalidOperationException("Unknown bicycle finish " + name);
        var path = Bike29Folder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) throw new InvalidOperationException("URP Lit missing");
        if (!m) {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = shader;
        bool metal = fields[1] == "metal" || fields[1] == "chrome";
        bool enamel = fields[1] == "carpaint";
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metal ? .78f : enamel ? .18f : 0);
        m.SetFloat("_Smoothness", metal || enamel ? .72f : .36f);
        EditorUtility.SetDirty(m);
        return m;
    }

    [MenuItem("Amherst/Build town bicycle")]
    public static void Bike29Batch()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Bike29Source);
        importer.preserveHierarchy = true;
        importer.importAnimation = false;
        importer.importNormals = ModelImporterNormals.Import;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.SaveAndReimport();
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Bike29Source);
        var root = new GameObject("TownBike");
        try {
            // Keep the FBX conversion rotation on the meshes. The articulation axes
            // in the prefab are in Unity metres, with no inherited FBX rotation.
            var levels = new List<Renderer>[] { new(), new(), new() };
            var finishes = new Dictionary<Material, Material>();
            void Copy(Transform node, Transform parent)
            {
                var t = new GameObject(node.name).transform;
                t.SetParent(parent, false);
                t.position = node.position;
                if (node.TryGetComponent<MeshRenderer>(out var original)) {
                    t.rotation = node.rotation;
                    t.localScale = node.lossyScale;
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh = node.GetComponent<MeshFilter>().sharedMesh;
                    var renderer = t.gameObject.AddComponent<MeshRenderer>();
                    var mats = original.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) {
                        if (!finishes.TryGetValue(mats[i], out var lit))
                            finishes.Add(mats[i], lit = Bike29Lit(mats[i]));
                        mats[i] = lit;
                    }
                    renderer.sharedMaterials = mats;
                    levels[node.name[^1] - '0'].Add(renderer);
                }
                foreach (Transform child in node) Copy(child, t);
            }
            foreach (Transform node in source.transform) Copy(node, root.transform);
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(.105f, levels[0].ToArray()), new LOD(.036f, levels[1].ToArray()),
                                   new LOD(.006f, levels[2].ToArray()) });
            group.RecalculateBounds();
            Bike29Check(root);
            AssetDatabase.SaveAssets();
            Bike29Check(PrefabUtility.SaveAsPrefabAsset(root, Bike29Prefab));
            Debug.Log("Bike29 checked 8948 / 1418 / 196 triangles, 1.105 m wheelbase");
        } finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static void Bike29Check(GameObject root)
    {
        void Pivot(string path, float x, float y, float z)
        {
            var t = root.transform.Find("frame/" + path);
            if (!t || Vector3.Distance(t.position, new Vector3(x,y,z)) > .001f)
                throw new InvalidOperationException("Check FBX scale, axes and pivot " + path);
        }
        Pivot("wheel_rear", 0,.348f,-.5525f);
        Pivot("fork", 0,.6869f,.3596f);
        Pivot("fork/wheel_front", 0,.348f,.5525f);
        Pivot("crank", 0,.29f,-.1012f);
        Pivot("crank/pedal_l", -.066f,.2663f,-.2696f);
        Pivot("crank/pedal_r", .066f,.3137f,.0671f);
        Pivot("stand", -.075f,.295f,-.37f);
        var levels = root.GetComponent<LODGroup>().GetLODs();
        int[] totals = {8948,1418,196};
        if (levels.Length != 3) throw new InvalidOperationException("Missing LOD");
        for (int i = 0; i < levels.Length; i++) {
            int tris = 0;
            var bounds = new Bounds();
            foreach (var r in levels[i].renderers) {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                for (int j = 0; j < mesh.subMeshCount; j++) tris += (int)mesh.GetIndexCount(j)/3;
                foreach (var mat in r.sharedMaterials)
                    if (!mat || mat.shader.name != "Universal Render Pipeline/Lit")
                        throw new InvalidOperationException("Missing Lit material");
                bounds.Encapsulate(GeometryUtility.CalculateBounds(new[]{mesh.bounds.min, mesh.bounds.max},
                    r.transform.localToWorldMatrix));
            }
            if (tris != totals[i] || Mathf.Abs(bounds.size.z - 1.82f) > .09f ||
                Mathf.Abs(bounds.size.y - 1.04f) > .09f || Mathf.Abs(bounds.size.x - .612f) > .1f)
                throw new InvalidOperationException($"LOD {i} has {tris} triangles, bounds {bounds}");
        }
    }
}
