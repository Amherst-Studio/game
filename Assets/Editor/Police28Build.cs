using System;
using System.IO;
using System.Linq;
using Amherst;
using UnityEditor;
using UnityEngine;

public static class Police28Build
{
    const string People="Assets/MetaHumans/People/",Folder=People+"Police/";
    static readonly string[] Cast={"Zuri","Walter","Grace","Omari"};

    static T Read<T>(string path) where T:UnityEngine.Object =>
        AssetDatabase.LoadAssetAtPath<T>(path)??throw new FileNotFoundException(path);

    public static void Batch(){
        try{
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var library=Read<People20Library>("Assets/Resources/People20/library.asset");
            var uniform=Patrol();
            for(int i=0;i<Cast.Length;i++){
                string name=Cast[i],id="Officer"+i;
                var source=library.people.Single(p=>p.name==name);
                if(library.people.Any(p=>p.name==id||p.prefab.name==id))throw new InvalidDataException(id+" in crowd");
                var skin=Read<Material>($"{People}{name}/look0.mat");
                var hair=Read<Material>($"{People}{name}/hair.mat");
                Material[] Outfit(string part)=>part switch{
                    "head"=>new[]{skin},"hair"=>new[]{hair},"mid"=>new[]{skin,uniform},
                    "uniform" or "Holster"=>new[]{uniform},_=>throw new InvalidDataException(part)
                };
                People20Build.Person(id,outfit:Outfit,fit:r=>Fit(r,source),modelStem:Folder+name+"_officer");
            }
            RetirePaint(library);
            AssetDatabase.SaveAssets();
            Debug.Log("POLICE28 OK");
            EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }

    static Material Patrol(){
        Texture2D Map(string kind){
            string path=Folder+"Patrol_"+kind+".png";
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            t.textureType=kind=="normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
            t.sRGBTexture=kind=="color";t.alphaSource=TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency=false;t.maxTextureSize=2048;t.anisoLevel=4;
            t.mipmapEnabled=true;t.streamingMipmaps=true;t.filterMode=FilterMode.Trilinear;
            t.textureCompression=TextureImporterCompression.CompressedHQ;t.SaveAndReimport();
            return Read<Texture2D>(path);
        }
        string at=Folder+"Patrol.mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(at);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,at);}
        m.name="Patrol";m.SetColor("_BaseColor",Color.white);m.SetTexture("_BaseMap",Map("color"));
        m.SetTexture("_BumpMap",Map("normal"));m.EnableKeyword("_NORMALMAP");
        var mask=Map("mask");
        m.SetTexture("_MetallicGlossMap",mask);m.SetTexture("_OcclusionMap",mask);
        m.SetFloat("_Smoothness",1);m.SetFloat("_SmoothnessTextureChannel",0);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");m.EnableKeyword("_OCCLUSIONMAP");
        m.enableInstancing=true;EditorUtility.SetDirty(m);
        return m;
    }

    static void Fit(People20Rig rig,People20Library.Person source){
        rig.female=source.female;
        var all=rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var holster=all.Single(s=>s.name=="Holster");
        // One empty shell for both distances. The pistol is drawn into it (Police28.cs).
        holster.transform.SetParent(rig.transform,true);
        var near=all.Where(s=>s!=rig.mid&&s!=holster).ToArray();
        foreach(var s in all)
            if(s.sharedMesh.subMeshCount!=s.sharedMaterials.Length||s.sharedMaterials.Any(m=>!m)||s.bones.Any(b=>!b))
                throw new InvalidDataException(s.name);
        int Triangles(SkinnedMeshRenderer s)=>s.sharedMesh.triangles.Length/3;
        int close=near.Sum(Triangles)+Triangles(holster),mid=Triangles(rig.mid)+Triangles(holster);
        if(close>30000||mid>5000||near.Length!=3||rig.mid.sharedMesh.subMeshCount!=2)
            throw new InvalidDataException($"{source.name} {close}/{mid}");
        rig.mid.enabled=true;
        var group=rig.gameObject.AddComponent<LODGroup>();
        group.SetLODs(new[]{new LOD(.14f,near),new LOD(0,new Renderer[]{rig.mid})});
        float height=rig.animator.GetBoneTransform(HumanBodyBones.Head).position.y+.2f;
        group.localReferencePoint=Vector3.up*(height*.5f);group.size=height;
        Debug.Log($"POLICE28 {rig.name} {source.name} female={rig.female} triangles={close}/{mid}");
    }

    // The fourth sheet was the painted police uniform. Its references are the civilian prefab and its roster entry.
    static void RetirePaint(People20Library library){
        foreach(var person in library.people){
            if(person.name=="Jorge")continue;          // his is the mugger's dark sheet (People20Rig.dark)
            string dir=People+person.name+"/",path=dir+"look3.mat";
            var paint=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!paint)continue;
            string file=AssetDatabase.GetAssetPath(person.prefab);
            using(var scope=new PrefabUtility.EditPrefabContentsScope(file)){
                var rig=scope.prefabContentsRoot.GetComponent<People20Rig>();
                rig.looks=rig.looks.Where(m=>m!=paint).ToArray();
            }
            person.looks=person.looks.Where(m=>m!=paint).ToArray();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            foreach(string asset in new[]{path,dir+person.name+"_look3.png"})
                if(File.Exists(asset)&&!AssetDatabase.DeleteAsset(asset))throw new IOException(asset);
        }
    }
}
