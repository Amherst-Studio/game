using System.Linq;
using UnityEditor;
using UnityEngine;

// The trees: Poly Haven's "Tree Small 02", "Pine Tree 01" and "Fir Sapling Medium" (CC0); the shrubs: its "Othonna Cerarioides",
// "Didelta Spinosa", "Searsia Lucida" and "Wild Rooibos Bush" (CC0). Their leaves and needles are baked onto
// cards (town/flora/ready). Makes the prefabs with Unity's LOD Group from the FBX files. No picture is recoloured.
static class Trees18Import
{
    const string Home="Assets/Resources/Trees18/";
    [MenuItem("Amherst/Make trees")]
    public static void Make(){
        One("StreetTree","StreetTreeGreen","Trunk","Limbs","LeavesGreen","Leaves_normal",Color.white);
        foreach(var name in new[]{"WhitePine","Hemlock"})One(name,name+"Tree","Trunk"+name,name=="Hemlock"?"TrunkHemlock":"Limbs"+name,"Leaves"+name,"Leaves"+name+"_normal",Color.white);
        foreach(var (name,source) in new[]{("Hedge","Searsia"),("BurningBush","Searsia"),("Evergreen","Othonna"),("Rhododendron","Didelta"),("Hydrangea","Didelta"),("BareShrub","Rooibos")})
            One(name,name+"Plant","Stems"+source,"Stems"+source,"Leaves"+source,"Leaves"+source+"_normal",Color.white,true);
        AssetDatabase.SaveAssets();
        Debug.Log("AMHERST trees made");if(Application.isBatchMode)EditorApplication.Exit(0);
    }
    // The prefab needs another name than its FBX: both are GameObjects, and Resources.Load would find either.
    static void One(string model,string name,string trunkName,string limbsName,string leafName,string leafNormal,Color leaf,bool shrub=false){
        var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(Home+model+".fbx");
        var plant=Resources.Load<Material>("Flora13/Flora13Leaf");
        Material Wood(string n){
            // A Shader Graph (Lit) with the sway of the plants, so that the wood moves with its leaves; looks as URP Lit did.
            var m=new Material(Shader.Find("Plants/WoodLit")){name=n,enableInstancing=true};
            m.SetTexture("_BaseMap",Map(n+"_albedo"));m.SetColor("_BaseColor",Color.white);
            bool normal=Map(n+"_normal");if(normal)m.SetTexture("_BumpMap",Map(n+"_normal"));
            m.SetFloat("_Smoothness",.12f);m.SetFloat("_Tree",1);m.SetFloat("_Transmission",0);m.SetFloat("_BumpScale",normal?1:0);
            return Save(m);
        }
        var trunk=Wood(trunkName);var limbs=Wood(limbsName);
        {
            var m=new Material(plant){name=leafName,enableInstancing=true};
            m.SetTexture("_BaseMap",Map(leafName+"_albedo"));m.SetTexture("_BumpMap",Map(leafNormal));
            m.SetFloat("_Flora",0);m.SetFloat("_Tree",1);m.SetVector("_Flora13Ceil",new Vector4(0,0,.3f,0));m.SetFloat("_Transmission",1);m.SetFloat("_Cutoff",.45f);m.SetFloat("_BumpScale",.8f);m.SetFloat("_Smoothness",.05f);m.SetColor("_BaseColor",leaf);
            m=Save(m);
            var go=(GameObject)Object.Instantiate(fbx);go.name=name;
            var all=go.GetComponentsInChildren<MeshRenderer>();
            if(shrub)foreach(var r in all)r.name=r.name.Substring(model.Length);
            foreach(var r in all){
                bool crown=r.name.StartsWith("Crown");
                r.sharedMaterials=r.sharedMaterials.Select(x=>crown?m:x&&x.name.StartsWith("Limbs")?limbs:trunk).ToArray();
                // All of it only receives bounced light. The light would take the leaf cards for solid boards, and trace the wood of all four levels at once.
                r.renderingLayerMask=1u<<6;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            }
            var group=go.GetComponent<LODGroup>();if(!group)group=go.AddComponent<LODGroup>();
            group.fadeMode=LODFadeMode.CrossFade;group.animateCrossFading=false;   // the GPU Resident Drawer blends by distance only
            if(shrub){
                LOD Level(int i,float height)=>new LOD(height,all.Where(r=>r.name.EndsWith("_LOD"+i)).Cast<Renderer>().ToArray());
                group.SetLODs(Eighths(Level(0,.35f),Level(1,.08f),Level(2,.012f)));group.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(go,Home+go.name+".prefab");Object.DestroyImmediate(go);return;
            }
            // The near trees would draw every leaf card again for each shadow range. A simpler level casts for them.
            var casters=all.Where(r=>r.name.EndsWith("_LOD2")).Select(r=>{
                var c=(MeshRenderer)Object.Instantiate(r,r.transform.parent);c.name=r.name.Replace("_LOD2","_Shadow");
                c.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;c.renderingLayerMask=1u<<6;return (Renderer)c;}).ToArray();
            foreach(var r in all)if(r.name.EndsWith("_LOD0")||r.name.EndsWith("_LOD1"))r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            LOD At(int i,float height)=>new LOD(height,all.Where(r=>r.name.EndsWith("_LOD"+i)).Cast<Renderer>().Concat(i<2?casters:new Renderer[0]).ToArray());
            // Shares of the screen height at the quality level the game runs with (Ultra, LOD bias 2): really half of these.
            group.SetLODs(Eighths(At(0,.99f),At(1,.8f),At(2,.34f),At(3,.012f)));group.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(go,Home+go.name+".prefab");Object.DestroyImmediate(go);
        }
    }
    // Each level blends into the next over the last eighth of its distance. Unity wants that as a part of the level's span of height.
    static LOD[] Eighths(params LOD[] lods){
        float above=1;
        for(int i=0;i<lods.Length;i++){float h=lods[i].screenRelativeTransitionHeight;lods[i].fadeTransitionWidth=Mathf.Clamp01(.136f*h/Mathf.Max(1e-6f,above-h));above=h;}
        return lods;
    }
    static Texture2D Map(string n)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Home+n+".png")??AssetDatabase.LoadAssetAtPath<Texture2D>(Home+n+".jpg");
    static Material Save(Material m){
        string at=Home+m.name+".mat";var old=AssetDatabase.LoadAssetAtPath<Material>(at);
        if(old){EditorUtility.CopySerialized(m,old);return old;}
        AssetDatabase.CreateAsset(m,at);return m;
    }
}
sealed class Trees18Assets : AssetPostprocessor
{
    public override uint GetVersion()=>1; // reimport existing trees for the shelter cuts
    bool Ours=>assetPath.StartsWith("Assets/Resources/Trees18/");
    void OnPreprocessTexture(){
        if(!Ours)return;
        var t=(TextureImporter)assetImporter;bool normal=assetPath.Contains("_normal"),leaf=assetPath.Contains("Leaves");
        t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;t.sRGBTexture=!normal;t.mipmapEnabled=true;
        t.wrapMode=leaf?TextureWrapMode.Clamp:TextureWrapMode.Repeat;t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;
        t.textureCompression=TextureImporterCompression.CompressedHQ;t.maxTextureSize=leaf&&!normal?2048:1024;
        if(leaf&&!normal){t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=true;t.mipMapsPreserveCoverage=true;t.alphaTestReferenceValue=.45f;}
    }
    void OnPreprocessModel(){
        if(!Ours)return;
        var m=(ModelImporter)assetImporter;m.importNormals=ModelImporterNormals.Import;m.importTangents=ModelImporterTangents.CalculateMikk;
        m.importAnimation=false;m.importCameras=m.importLights=false;
        // The shelter samples and cuts bark on the three tree models. Shrubs stay GPU-only.
        m.isReadable=assetPath.EndsWith("/StreetTree.fbx")||assetPath.EndsWith("/WhitePine.fbx")||assetPath.EndsWith("/Hemlock.fbx");
        m.meshCompression=ModelImporterMeshCompression.Low;m.materialImportMode=ModelImporterMaterialImportMode.ImportViaMaterialDescription;
    }
}
