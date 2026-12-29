using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

// Takes the woods shelter in from the model export: files into Assets/Shelter28, materials in URP Lit, prefabs
// with box colliders into Assets/Shelter28/Resources/Shelter28 (Shelter28Kit.cs loads them). Run again for a
// refined model:
//   unity run . --editor-version 6000.7.0f1 -- -quit -executeMethod Shelter28Import.Run [-shelter28Export <folder>]
public static class Shelter28Import {
    const string Home="Assets/Shelter28",Model=Home+"/Model",Looks=Home+"/Materials",Out=Home+"/Resources/Shelter28";
    static readonly string[] Props={"log","board","axe","hammer","sawhorse","stump"};
    static readonly string[] Solid={"floor","siding","postf","postb","bench","step","beam"};

    [MenuItem("Amherst/Import the woods shelter")]
    public static void Run(){
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-shelter28Export");
        string from=Path.GetFullPath(at>=0&&at+1<args.Length?args[at+1]:"../_builds/shelter28/export");
        if(!File.Exists(Path.Combine(from,"shelter.fbx"))||!File.Exists(Path.Combine(from,"parts.json")))
            throw new FileNotFoundException("No shelter.fbx and parts.json in "+from);
        foreach(var folder in new[]{Model,Looks,Out})Directory.CreateDirectory(folder);
        // Copy over what is there, so that .meta files and their GUIDs stay.
        foreach(var file in Directory.GetFiles(from)){
            var ext=Path.GetExtension(file).ToLowerInvariant();
            if(ext!=".fbx"&&ext!=".png"&&ext!=".jpg"&&ext!=".tga")continue;
            File.Copy(file,Path.Combine(Model,Path.GetFileName(file)),true);
        }
        File.Copy(Path.Combine(from,"parts.json"),Out+"/parts.json",true);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach(var path in Directory.GetFiles(Model,"*.fbx"))Settings(path.Replace('\\','/'));
        var textures=Directory.GetFiles(Model).Select(p=>p.Replace('\\','/')).Where(p=>!p.EndsWith(".fbx")&&!p.EndsWith(".meta")).ToList();
        foreach(var path in textures)if(Is(path,"normal","nrm","_n")&&AssetImporter.GetAtPath(path) is TextureImporter t&&t.textureType!=TextureImporterType.NormalMap){
            t.textureType=TextureImporterType.NormalMap;t.SaveAndReimport();
        }
        foreach(var path in textures)if(Is(path,"mask")&&AssetImporter.GetAtPath(path) is TextureImporter mask&&mask.sRGBTexture){
            mask.sRGBTexture=false;mask.SaveAndReimport();                    // metal in red, shade in green, gloss in alpha
        }
        var parts=JArray.Parse(File.ReadAllText(Out+"/parts.json"));
        var kinds=parts.ToDictionary(p=>(string)p["name"],p=>(string)p["kind"]);
        Save("shelter","Shelter",textures,kinds);
        Save("shelter_worn","Worn",textures,kinds);
        foreach(var prop in Props)Save(prop,prop,textures,null);
        var far=Load("shelter_far",textures);
        if(far!=null){
            foreach(var (word,name) in new[]{("ruin","FarRuin"),("finish","FarFinished")}){
                var found=far.GetComponentsInChildren<Transform>(true).FirstOrDefault(c=>c.name.IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0&&c.GetComponentInChildren<MeshFilter>());
                if(found==null){Debug.LogWarning("Shelter28: shelter_far.fbx has no object with '"+word+"' in its name");continue;}
                var copy=UnityEngine.Object.Instantiate(found.gameObject);copy.name=name;
                copy.transform.SetPositionAndRotation(found.position,found.rotation);copy.transform.localScale=found.lossyScale;
                var root=new GameObject(name);copy.transform.SetParent(root.transform,true);
                PrefabUtility.SaveAsPrefabAsset(root,Out+"/"+name+".prefab");
                UnityEngine.Object.DestroyImmediate(root);
            }
            UnityEngine.Object.DestroyImmediate(far);
        }
        AssetDatabase.SaveAssets();
        Report(kinds);
    }
    static void Settings(string path){
        var m=(ModelImporter)AssetImporter.GetAtPath(path);
        bool changed=m.bakeAxisConversion||m.importAnimation||m.importCameras||m.importLights||m.animationType!=ModelImporterAnimationType.None;
        m.bakeAxisConversion=false;m.importAnimation=false;m.importCameras=false;m.importLights=false;m.animationType=ModelImporterAnimationType.None;
        if(changed)m.SaveAndReimport();
    }
    static bool Is(string path,params string[] ends){
        var name=Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
        return ends.Any(e=>name.EndsWith(e));
    }
    // One URP Lit material for each material name of the model, with the textures that carry its name.
    static Material Look(Material imported,List<string> textures){
        string name=imported?imported.name:"plain";
        string path=Looks+"/"+string.Concat(name.Split(Path.GetInvalidFileNameChars()))+".mat";
        var made=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!made){made=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(made,path);}
        string key=name.ToLowerInvariant().Replace("m_","").Replace("mat_","");
        var mine=textures.Where(t=>Path.GetFileNameWithoutExtension(t).ToLowerInvariant().Replace("t_","").StartsWith(key)).ToList();
        if(mine.Count==0)mine=textures;                                       // one atlas for every material
        var albedo=mine.FirstOrDefault(t=>Is(t,"albedo","basecolor","color","diffuse","_d","_a"))??mine.FirstOrDefault(t=>Path.GetFileNameWithoutExtension(t).ToLowerInvariant()==key);
        var normal=mine.FirstOrDefault(t=>Is(t,"normal","nrm","_n"));
        var colour=imported&&imported.HasProperty("_BaseColor")?imported.GetColor("_BaseColor"):imported&&imported.HasProperty("_Color")?imported.GetColor("_Color"):Color.gray;
        made.SetTexture("_BaseMap",albedo==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
        made.SetColor("_BaseColor",albedo==null?colour:Color.white);
        var bump=normal==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(normal);
        made.SetTexture("_BumpMap",bump);
        if(bump)made.EnableKeyword("_NORMALMAP");else made.DisableKeyword("_NORMALMAP");
        var packed=mine.FirstOrDefault(t=>Is(t,"mask","metallicsmoothness"));
        var gloss=packed==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(packed);
        made.SetTexture("_MetallicGlossMap",gloss);made.SetTexture("_OcclusionMap",gloss);
        if(gloss){made.EnableKeyword("_METALLICSPECGLOSSMAP");made.EnableKeyword("_OCCLUSIONMAP");}
        else{made.DisableKeyword("_METALLICSPECGLOSSMAP");made.DisableKeyword("_OCCLUSIONMAP");}
        made.SetFloat("_Smoothness",gloss?1:.12f);
        made.SetFloat("_Metallic",0);
        made.enableInstancing=true;
        EditorUtility.SetDirty(made);
        return made;
    }
    // The model in the scene, unpacked, wearing our materials. Null if the file is not there.
    static GameObject Load(string file,List<string> textures){
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Model+"/"+file+".fbx");
        if(!asset){Debug.LogWarning("Shelter28: no "+file+".fbx");return null;}
        var go=UnityEngine.Object.Instantiate(asset);go.name=file;
        foreach(var r in go.GetComponentsInChildren<Renderer>(true))r.sharedMaterials=r.sharedMaterials.Select(m=>Look(m,textures)).ToArray();
        return go;
    }
    static void Save(string file,string name,List<string> textures,Dictionary<string,string> kinds){
        var model=Load(file,textures);
        if(model==null)return;
        var root=new GameObject(name);
        model.transform.SetParent(root.transform,true);
        if(kinds!=null)foreach(var t in root.GetComponentsInChildren<Transform>(true))
            if(kinds.TryGetValue(t.name,out var kind)&&Solid.Contains(kind))
                foreach(var mesh in t.GetComponentsInChildren<MeshFilter>(true)){
                    var box=mesh.gameObject.AddComponent<BoxCollider>();
                    box.center=mesh.sharedMesh.bounds.center;box.size=mesh.sharedMesh.bounds.size;
                }
        PrefabUtility.SaveAsPrefabAsset(root,Out+"/"+name+".prefab");
        UnityEngine.Object.DestroyImmediate(root);
    }
    // What came out: the size against the plan, and parts that have no object.
    static void Report(Dictionary<string,string> kinds){
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Out+"/Shelter.prefab");
        var copy=UnityEngine.Object.Instantiate(prefab);
        var renderers=copy.GetComponentsInChildren<Renderer>();
        var all=renderers[0].bounds;
        foreach(var r in renderers)all.Encapsulate(r.bounds);
        var names=new HashSet<string>(copy.GetComponentsInChildren<Transform>().Select(t=>t.name));
        var missing=kinds.Keys.Where(k=>!names.Contains(k)).ToList();
        int tris=copy.GetComponentsInChildren<MeshFilter>().Sum(m=>m.sharedMesh.triangles.Length/3);
        var step=copy.GetComponentsInChildren<Renderer>().FirstOrDefault(r=>kinds.TryGetValue(r.name,out var k)&&k=="step");
        var front=step?step.bounds.center:Vector3.zero;                       // the steps are in front: +Z
        UnityEngine.Object.DestroyImmediate(copy);
        Debug.Log(FormattableString.Invariant($"SHELTER28 a step is at {front.x:F2} {front.y:F2} {front.z:F2}"));
        Debug.Log(FormattableString.Invariant($"SHELTER28 imported: {kinds.Count} parts, {missing.Count} without an object ({string.Join(" ",missing.Take(8))}), {renderers.Length} renderers, {tris} triangles, x {all.min.x:F2}..{all.max.x:F2} y {all.min.y:F2}..{all.max.y:F2} z {all.min.z:F2}..{all.max.z:F2}"));
    }
}
