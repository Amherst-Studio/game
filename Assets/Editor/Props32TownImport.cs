using UnityEditor;
using UnityEngine;

public static class Props32Town {
    internal const string Home="Assets/Resources/Props32Town/";

    [MenuItem("Amherst/Make town props 32")]
    public static void Make(){
        MakeMaterial(Home+"Acorn");
        MakeMaterial(Home+"Market");
        MakeMaterial(Home+"Shop");
        MakeMaterial(Home+"Realty");
        MakeMaterial(Home+"Garage");
        MakeMaterial(Home+"Wild");
        MakeMaterial(Home+"Wild",true);
        foreach(string name in new[]{"Bench","LitterBin","Firewood","HoseReel","CornStalks"})
            MakeMaterial(PropsImport.Home+name+"/"+name);
        AssetDatabase.SaveAssets();
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }

    static void MakeMaterial(string path,bool fringe=false){
        Texture2D Map(string suffix)=>AssetDatabase.LoadAssetAtPath<Texture2D>(path+"_"+suffix+".png");
        var color=Map("Base");var normal=Map("Normal");var mask=Map("Mask");
        if(!color||!normal||!mask){Debug.LogError("Incomplete town maps at "+path);return;}
        if(fringe)path+="Fringe";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path+".mat");
        bool create=!m;
        if(create)m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.enableInstancing=true;
        m.SetTexture("_BaseMap",color);m.SetColor("_BaseColor",Color.white);
        m.SetTexture("_BumpMap",normal);m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_MetallicGlossMap",mask);m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Smoothness",1);
        m.SetTexture("_OcclusionMap",mask);m.EnableKeyword("_OCCLUSIONMAP");m.SetFloat("_OcclusionStrength",1);
        if(path.EndsWith("/Market")){m.SetFloat("_Cull",0);m.doubleSidedGI=true;}
        if(fringe||path.EndsWith("/CornStalks")){
            m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.45f);m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue=2450;m.SetFloat("_Cull",0);m.doubleSidedGI=true;
        }
        if(create)AssetDatabase.CreateAsset(m,path+".mat");
        else EditorUtility.SetDirty(m);
    }
}

// The CornStalks mesh also participates in the merged autumn yards.
sealed class Props32TownAssets:AssetPostprocessor {
    public override uint GetVersion()=>2; // Raise it when these settings change, so cached models import again.
    public override int GetPostprocessOrder()=>10;
    bool Corn=>assetPath.StartsWith(PropsImport.Home+"CornStalks/",System.StringComparison.Ordinal);
    bool Ours=>Corn||assetPath.StartsWith(Props32Town.Home,System.StringComparison.Ordinal);
    void OnPreprocessModel(){
        if(!Ours)return;
        var m=(ModelImporter)assetImporter;
        m.materialImportMode=ModelImporterMaterialImportMode.None;
        m.importAnimation=false;
        // Without a rig Unity drops the bone weights. The cyclist's coat hangs on the body's bones.
        m.animationType=assetPath.EndsWith("/Rider88.fbx")?ModelImporterAnimationType.Generic:ModelImporterAnimationType.None;
        m.importCameras=m.importLights=false;m.isReadable=Porch||assetPath.EndsWith("/Shepherd81.fbx")||assetPath.EndsWith("/Rider88.fbx")||
            assetPath.EndsWith("/FarmStand.fbx")||assetPath.EndsWith("/Wheelbarrow.fbx")||assetPath.EndsWith("/YardSign.fbx");
        // The export already points every front along +Z. Baking the axes again turns it around.
        m.bakeAxisConversion=false;m.useFileScale=true;
    }
    bool Porch=>Corn||assetPath.EndsWith("/HaySquare.fbx")||assetPath.EndsWith("/Wreath.fbx")||
        assetPath.StartsWith(Props32Town.Home+"Mum",System.StringComparison.Ordinal);

    // The 1024 porch page is embedded at (0,0) in the shared 2048 farm atlas.
    void OnPostprocessModel(GameObject model){
        if(!Ours)return;
        // FrontArt22 faces local -Z. It borrows the raw meshes without their FBX transforms.
        bool facade=assetPath.EndsWith("/Shop.fbx")||assetPath.EndsWith("/Garage.fbx");
        if(!Porch&&!facade)return;
        var seen=new System.Collections.Generic.HashSet<Mesh>();
        foreach(var part in model.GetComponentsInChildren<MeshFilter>(true)){
            var mesh=part.sharedMesh;
            if(!mesh||!seen.Add(mesh))continue;
            if(facade){
                var v=mesh.vertices;var n=mesh.normals;
                var turn=Quaternion.Euler(0,180,0);
                for(int i=0;i<v.Length;i++){v[i]=turn*v[i];n[i]=turn*n[i];}
                mesh.vertices=v;mesh.normals=n;
                mesh.RecalculateTangents();mesh.RecalculateBounds();
                continue;
            }
            var uv=mesh.uv;
            for(int i=0;i<uv.Length;i++)uv[i]*=.5f;
            mesh.uv=uv;
        }
    }
    void OnPreprocessTexture(){
        if(!Ours)return;
        var t=(TextureImporter)assetImporter;
        if(Corn&&assetPath.EndsWith("_Base.png")){t.isReadable=true;t.ignoreMipmapLimit=true;}
        bool normal=assetPath.Contains("_Normal"),mask=assetPath.Contains("_Mask");
        t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        t.sRGBTexture=!normal&&!mask;t.mipmapEnabled=true;t.filterMode=FilterMode.Trilinear;
        t.anisoLevel=4;t.maxTextureSize=2048;
        t.textureCompression=normal?TextureImporterCompression.CompressedHQ:TextureImporterCompression.Compressed;
    }
}
