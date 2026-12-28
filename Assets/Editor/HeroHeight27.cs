using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Amherst;

// Makes the hero Stature27.Hero tall: the size is set where his meshes are imported, with his avatar, and the
// same factor goes to the bone positions stored in the prefab. Run as often as you like.
//   unity run . -- -executeMethod HeroHeight27.Batch        (or menu Amherst/Set the hero's height)
public static class HeroHeight27
{
    const string Hero="Cameron";

    [MenuItem("Amherst/Set the hero's height")]
    public static void Apply(){
        // In shirt and shorts, and where the private clothes are, in those too.
        float changed=Fit($"Assets/MetaHumans/People/{Hero}/",$"Assets/Resources/People20/{Hero}.prefab");
        Fit($"Assets/PrivateClothes/{Hero}/",$"Assets/PrivateClothes/Resources/People20Private/{Hero}.prefab");
        var library=AssetDatabase.LoadAssetAtPath<People20Library>("Assets/Resources/People20/library.asset");
        if(library&&changed!=1){
            library.hero.back*=changed;library.hero.front*=changed;library.hero.shoulder*=changed;
            EditorUtility.SetDirty(library);
        }
        AssetDatabase.SaveAssets();
    }
    public static void Batch(){
        try{Apply();EditorApplication.Exit(0);}
        catch(Exception e){Debug.LogException(e);Debug.Log("HEIGHT27 FAILED "+e.Message);EditorApplication.Exit(1);}
    }
    static Transform Pelvis(GameObject of)=>of.GetComponentsInChildren<Transform>(true).First(t=>t.name=="pelvis");

    // Returns the factor by which the prefab changed (1: it had the size already).
    static float Fit(string dir,string at){
        string near=$"{dir}{Hero}_near.fbx",mid=$"{dir}{Hero}_mid.fbx";
        if(!File.Exists(near)||!File.Exists(at)){Debug.Log("HEIGHT27 not here: "+at);return 1;}
        foreach(var file in new[]{near,mid}){
            var model=(ModelImporter)AssetImporter.GetAtPath(file);
            if(!Mathf.Approximately(model.globalScale,Stature27.HeroImport)){model.globalScale=Stature27.HeroImport;model.SaveAndReimport();}
            if(model.animationType!=ModelImporterAnimationType.Human)continue;
            // The avatar keeps its own copy of where the bones are.
            var human=model.humanDescription;
            float grown=Pelvis(AssetDatabase.LoadAssetAtPath<GameObject>(file)).localPosition.magnitude
                /human.skeleton.First(b=>b.name=="pelvis").position.magnitude;
            if(Mathf.Abs(grown-1)<1e-4f)continue;
            var bones=human.skeleton;
            for(int i=0;i<bones.Length;i++)bones[i].position*=grown;
            human.skeleton=bones;model.humanDescription=human;model.SaveAndReimport();
        }
        var avatar=AssetDatabase.LoadAllAssetsAtPath(near).OfType<Avatar>().FirstOrDefault();
        if(!avatar||!avatar.isValid||!avatar.isHuman)throw new Exception("no human skeleton in "+near);
        var body=PrefabUtility.LoadPrefabContents(at);
        try{
            var rig=body.GetComponent<People20Rig>();
            var top=rig.animator.transform;
            float factor=Pelvis(AssetDatabase.LoadAssetAtPath<GameObject>(near)).localPosition.magnitude/Pelvis(top.gameObject).localPosition.magnitude;
            if(Mathf.Abs(factor-1)<1e-4f){Debug.Log($"HEIGHT27 {at} has the size already");return 1;}
            foreach(var t in top.GetComponentsInChildren<Transform>(true))if(t!=top)t.localPosition*=factor;
            PrefabUtility.SaveAsPrefabAsset(body,at);
            Debug.Log($"HEIGHT27 {at} scaled by {factor:F4}");
            return factor;
        }finally{PrefabUtility.UnloadPrefabContents(body);}
    }
}
