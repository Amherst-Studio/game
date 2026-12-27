using System;
using System.IO;
using System.Linq;
using Amherst;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Only the named character. Never rebuild the roster, the clips, or Cameron's materials.
public static class Danny27Build
{
    const string Folder="Assets/MetaHumans/People/Danny/",Source="Assets/MetaHumans/People/Cameron/";
    const string Library="Assets/Resources/People20/library.asset";
    const int MaxMap=2048,Anisotropy=4;
    const float HairCut=.35f,BrowCut=.2f,Height=1.93f,MinHeight=1.7f,MaxHeight=2.1f,NearShare=.14f;
    const float RimMetal=.06f,RimGloss=.52f,WireMetal=.8f,WireGloss=.72f,LensGloss=.92f;
    const int FrameLimit=1500;
    static readonly Color32 Rim=new Color32(39,23,24,255),Wire=new Color32(163,131,106,255),Lens=new Color32(194,219,228,9);
    static T Read<T>(string path) where T:UnityEngine.Object =>
        AssetDatabase.LoadAssetAtPath<T>(path)??throw new FileNotFoundException(path);

    public static void Batch(){
        try{
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var library=Read<People20Library>(Library);
            if(library.people.Any(p=>p.name=="Danny"))throw new InvalidOperationException("Danny in crowd");
            foreach(var file in Directory.GetFiles(Folder,"Danny_*.png")){
                string path=file.Replace('\\','/');
                var t=(TextureImporter)AssetImporter.GetAtPath(path);
                t.sRGBTexture=!path.EndsWith("_mask.png");
                t.maxTextureSize=MaxMap;t.mipmapEnabled=true;t.streamingMipmaps=true;
                t.anisoLevel=Anisotropy;t.filterMode=FilterMode.Trilinear;
                t.textureCompression=TextureImporterCompression.CompressedHQ;
                if(path.Contains("_hair_")||path.Contains("_brows_")){
                    t.alphaIsTransparency=true;t.mipMapsPreserveCoverage=true;
                    t.alphaTestReferenceValue=path.Contains("_hair_")?HairCut:BrowCut;
                }
                t.SaveAndReimport();
            }
            var idle=library.clips.First(c=>c.name=="idle_neutral_01"&&c.gender!=1);
            var person=People20Build.Person("Danny",outfit:Outfit,fit:rig=>Fit(rig,idle));
            AssetDatabase.SaveAssets();
            Debug.Log($"DANNY27 OK {AssetDatabase.GetAssetPath(person.prefab)} scale {person.prefab.transform.localScale.x:F5}");
            EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }

    // Sample a throwaway copy so the prefab retains the exact imported bind pose.
    static void Fit(People20Rig rig,People20Library.Clip idle){
        var copy=UnityEngine.Object.Instantiate(rig);
        var mesh=new Mesh();
        try{
            copy.Sample(idle.clip,0,idle.name);
            float low=float.MaxValue,high=float.MinValue;
            foreach(var s in copy.GetComponentsInChildren<SkinnedMeshRenderer>()){
                if(s==copy.mid)continue;
                if(s.sharedMesh.subMeshCount!=s.sharedMaterials.Length||s.sharedMaterials.Any(m=>!m))
                    throw new InvalidDataException(s.name);
                s.BakeMesh(mesh,true);          // the imported renderer is scaled by 100; TransformPoint applies that
                foreach(var v in mesh.vertices){
                    float y=s.transform.TransformPoint(v).y;
                    low=Mathf.Min(low,y);high=Mathf.Max(high,y);
                }
            }
            float span=high-low;
            if(!(span>MinHeight&&span<MaxHeight))throw new InvalidDataException($"Danny height {span}");
            rig.transform.localScale=Vector3.one*(Height/span);
            var near=rig.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s!=rig.mid).ToArray();
            var frames=near.Single(s=>s.name.EndsWith("_frames"));
            var bones=frames.bones;
            if(frames.sharedMesh.triangles.Length/3>=FrameLimit||frames.sharedMesh.boneWeights.Any(w=>
                w.weight0!=1||bones[w.boneIndex0].name!="head"))throw new InvalidDataException("Danny glasses");
            // Unity selects the middle mesh for small figures, including the moving race car.
            rig.mid.enabled=true;
            var group=rig.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[]{new LOD(NearShare,near),new LOD(0,new Renderer[]{rig.mid})});
            group.localReferencePoint=Vector3.up*((low+high)*.5f);
            group.size=span;
            Debug.Log($"DANNY27 standing {span:F4} m before fitting");
        }finally{
            UnityEngine.Object.DestroyImmediate(copy.gameObject);
            UnityEngine.Object.DestroyImmediate(mesh);
        }
    }

    static Material[] Outfit(string part){
        if(part=="mid")return People20Build.Mids.Concat(new[]{"rim","wire"}).Select(k=>
            Read<Material>(PathFor(k))).ToArray();
        if(part=="frames")return new[]{Frame("rim",Rim,RimMetal,RimGloss),
            Frame("wire",Wire,WireMetal,WireGloss),Frame("glass",Lens,0,LensGloss)};
        string map=part switch{
            "head"=>"face","headbody"=>"body","top"=>"shirt","trousers"=>"shorts","headshoes"=>"shoes",
            "hair"=>"hair","hairbrows"=>"brows",_=>null};
        string kind=part=="top"?"coat":part;
        var source=Read<Material>(Source+kind+".mat");
        if(map==null)return new[]{source};
        var m=Write(kind,source);
        m.SetTexture("_BaseMap",Read<Texture2D>(Folder+"Danny_"+map+"_color.png"));
        m.SetColor("_BaseColor",Color.white);
        if(map=="shirt"||map=="shorts"){
            var mask=Read<Texture2D>(Folder+"Danny_"+map+"_mask.png");
            m.SetTexture("_MetallicGlossMap",mask);m.SetTexture("_OcclusionMap",mask);
        }
        return new[]{m};
    }
    static string PathFor(string part)=>(part.StartsWith("headeye")?Source:Folder)+(part=="top"?"coat":part)+".mat";

    static Material Write(string kind,Material source){
        string path=Folder+kind+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(source);AssetDatabase.CreateAsset(m,path);}
        else{m.shader=source.shader;m.CopyPropertiesFromMaterial(source);}
        m.name=kind;EditorUtility.SetDirty(m);
        return m;
    }

    static Material Frame(string kind,Color32 tint,float metal,float gloss){
        var clean=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        var m=Write(kind,clean);UnityEngine.Object.DestroyImmediate(clean);
        m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",gloss);
        if(kind=="glass"){
            m.SetFloat("_Surface",1);m.SetFloat("_Blend",1);m.SetFloat("_ZWrite",0);
            m.SetFloat("_SrcBlend",(int)BlendMode.One);m.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha",(int)BlendMode.One);m.SetFloat("_DstBlendAlpha",(int)BlendMode.OneMinusSrcAlpha);
            m.SetOverrideTag("RenderType","Transparent");m.renderQueue=(int)RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetShaderPassEnabled("ShadowCaster",false);m.SetShaderPassEnabled("DepthOnly",false);
        }
        return m;
    }
}
