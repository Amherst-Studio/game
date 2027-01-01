using System.IO;
using UnityEditor;
using UnityEngine;

// Street furniture by Poly Haven (CC0) and our own (town/props/street in the workspace), one folder for each kind in Resources/Props29: <Name>.fbx with the levels of detail,
// <Name>_Base, <Name>_Normal and <Name>_Mask (metallic, occlusion, -, smoothness, as URP Lit wants them).
static class PropsImport{
    internal const string Home="Assets/Resources/Props29/";
    [MenuItem("Amherst/Make street props")]
    public static void Make(){
        foreach(string folder in Directory.GetDirectories(Home)){
            string name=Path.GetFileName(folder),at=Home+name+"/"+name;
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};
            Texture2D Map(string kind){foreach(string end in new[]{".png",".jpg"}){var t=AssetDatabase.LoadAssetAtPath<Texture2D>(at+kind+end);if(t)return t;}return null;}
            var mask=Map("_Mask");
            m.SetTexture("_BaseMap",Map("_Base"));m.SetColor("_BaseColor",Color.white);
            m.SetTexture("_BumpMap",Map("_Normal"));m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap",mask);m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Smoothness",1);
            m.SetTexture("_OcclusionMap",mask);m.EnableKeyword("_OCCLUSIONMAP");m.SetFloat("_OcclusionStrength",1);
            if(name=="Planter"){m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.45f);m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=2450;}
            if(name=="Planter"||name=="CafeSet"){m.SetFloat("_Cull",0);m.doubleSidedGI=true;}      // leaves, and boards of one face
            AssetDatabase.CreateAsset(m,at+".mat");
        }
        AssetDatabase.SaveAssets();Debug.Log("AMHERST props made");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
sealed class PropsAssets:AssetPostprocessor{
    bool Ours=>assetPath.StartsWith(PropsImport.Home,System.StringComparison.Ordinal);
    void OnPreprocessTexture(){
        // The parked club bikes share the rider's color sheet.
        if(assetPath=="Assets/Resources/Factions28/bike.png"){
            ((TextureImporter)assetImporter).maxTextureSize=1024;
            return;
        }
        bool In(string root)=>assetPath.StartsWith(root,System.StringComparison.Ordinal);
        if(!Ours&&!In(Props32People.Home)&&!In(Props32Town.Home)&&!In(Props32Wheels.Home)&&!In(Props32Races.Home))return;
        var t=(TextureImporter)assetImporter;
        // Autumn yards read this atlas on the CPU before merging stalks.
        if(In(PropsImport.Home+"CornStalks/")&&assetPath.EndsWith("_Base.png")){
            t.isReadable=true;
            t.ignoreMipmapLimit=true;
        }
        bool normal=assetPath.Contains("_Normal"),mask=assetPath.Contains("_Mask");
        t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        t.sRGBTexture=!normal&&!mask;t.mipmapEnabled=true;t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;t.maxTextureSize=2048;
        t.textureCompression=normal?TextureImporterCompression.CompressedHQ:TextureImporterCompression.Compressed;
    }
    // The mailbox comes with its door to the side; in the game the door looks along +z, at the street.
    void OnPostprocessModel(GameObject made){
        if(!Ours||!assetPath.EndsWith("/Mailbox.fbx"))return;
        var turn=Quaternion.Euler(0,-90,0);
        foreach(var part in made.GetComponentsInChildren<MeshFilter>()){
            var mesh=part.sharedMesh;var v=mesh.vertices;var n=mesh.normals;var t=mesh.tangents;
            for(int i=0;i<v.Length;i++){
                v[i]=turn*v[i];n[i]=turn*n[i];
                if(t.Length>0){var d=turn*(Vector3)t[i];t[i]=new Vector4(d.x,d.y,d.z,t[i].w);}
            }
            mesh.vertices=v;mesh.normals=n;if(t.Length>0)mesh.tangents=t;mesh.RecalculateBounds();
        }
    }
    void OnPreprocessModel(){
        if(!Ours)return;
        var m=(ModelImporter)assetImporter;
        m.materialImportMode=ModelImporterMaterialImportMode.None;m.importAnimation=false;m.animationType=ModelImporterAnimationType.None;
        m.importCameras=m.importLights=false;m.isReadable=false;m.bakeAxisConversion=true;m.useFileScale=true;
    }
}
