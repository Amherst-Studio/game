using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using Obj=UnityEngine.Object;

// The player's transition clips (crouch, run start, run stop), sampled like
// Folk9Bake's and written to Resources/Move10/clips.bytes. Each is held in
// place over the ground: the game moves the body itself.
public static class Move10Bake {
    const string Source="Assets/Move10/",Out="Assets/Resources/Move10/",Version="move10-v1";
    static readonly string[] Names={"crouch_in","run_start","run_stop"};
    public static void Ensure(){
        try{
            if(!Directory.Exists(Source+"Moves")||!Directory.Exists("Assets/Folk9/People"))return;
            var stamp=Out+"stamp.txt";
            if(File.Exists(stamp)&&File.ReadAllText(stamp)==Version&&File.Exists(Out+"clips.bytes"))return;
            Directory.CreateDirectory(Out);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Clips();
            File.WriteAllText(stamp,Version);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("AMHERST move10 bake complete");
        }catch(System.Exception e){
            Debug.LogError("AMHERST build extras failed: move10 "+e.Message);Debug.LogException(e);
        }
    }
    static void Clips(){
        using var w=new BinaryWriter(File.Open(Out+"clips.bytes",FileMode.Create));
        for(int g=0;g<2;g++){
            string prefix=g==0?"m_":"f_";
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Folk9/People/"+(g==0?"p01":"p00")+"/model.fbx");
            var a=Obj.Instantiate(source);
            var clipper=a.GetComponent<Animation>();if(clipper)Obj.DestroyImmediate(clipper);
            a.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            var all=a.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Bip01")).ToList();
            var head=all.First(t=>t.name=="Bip01 Head");
            var bones=all.Where(t=>t==head||!t.IsChildOf(head)).ToArray();
            var rest=bones.Select(t=>t.localRotation).ToArray();
            var root=bones.First(t=>t.name=="Bip01");
            var pelvis=bones.First(t=>t.name=="Bip01 Pelvis");
            Transform Find(string n)=>bones.First(t=>t.name==n);
            var feet=new[]{Find("Bip01 L Foot"),Find("Bip01 R Foot"),Find("Bip01 L Toe0"),Find("Bip01 R Toe0")};
            var restHigh=feet.Select(f=>f.position.y).ToArray();
            var restPelvis=pelvis.position;
            w.Write(bones.Length);foreach(var b in bones)w.Write(b.name);
            w.Write(pelvis.position.y);
            w.Write(Names.Length);
            foreach(var name in Names){
                var clip=AssetDatabase.LoadAllAssetsAtPath(Source+"Moves/"+prefix+name+".fbx").OfType<AnimationClip>().First(q=>!q.name.StartsWith("__"));
                int count=Mathf.Max(2,Mathf.RoundToInt(clip.length*30));
                var turns=new Quaternion[count*bones.Length];var roots=new Vector3[count];var hips=new Vector3[count];
                float floor=99,low=99,high=-99;
                for(int k=0;k<count;k++){
                    for(int z=0;z<bones.Length;z++)bones[z].localRotation=rest[z];
                    clip.SampleAnimation(a,(float)k/(count-1)*(clip.length-.00003f));
                    for(int z=0;z<bones.Length;z++)turns[k*bones.Length+z]=bones[z].localRotation;
                    var drift=pelvis.position-restPelvis;drift.y=0;
                    roots[k]=root.position-drift;
                    hips[k]=pelvis.localPosition;
                    for(int s=0;s<4;s++)floor=Mathf.Min(floor,feet[s].position.y-restHigh[s]);
                    low=Mathf.Min(low,pelvis.position.y);high=Mathf.Max(high,pelvis.position.y);
                }
                for(int k=0;k<count;k++)roots[k].y-=floor;
                w.Write(name);w.Write(30f);w.Write(clip.length);w.Write(0f);w.Write(count);
                for(int k=0;k<count;k++){
                    for(int z=0;z<bones.Length;z++){
                        var q=turns[k*bones.Length+z];
                        w.Write((short)Mathf.RoundToInt(q.x*32767));w.Write((short)Mathf.RoundToInt(q.y*32767));
                        w.Write((short)Mathf.RoundToInt(q.z*32767));w.Write((short)Mathf.RoundToInt(q.w*32767));
                    }
                    Vector3 r=roots[k];w.Write(r.x);w.Write(r.y);w.Write(r.z);
                    Vector3 h=hips[k];w.Write(h.x);w.Write(h.y);w.Write(h.z);
                    w.Write((byte)3);
                }
                Debug.Log($"AMHERST move10 clip {prefix}{name} frames {count} length {clip.length:F2} pelvis {low:F2}..{high:F2} floor {floor:F3}");
            }
            Obj.DestroyImmediate(a);
        }
    }
}
// Same model settings as the Folk9 motion files.
public class Move10Import : AssetPostprocessor {
    public override uint GetVersion()=>1;
    void OnPreprocessModel(){
        if(!assetPath.StartsWith("Assets/Move10/"))return;
        var m=(ModelImporter)assetImporter;
        m.animationType=ModelImporterAnimationType.Legacy;
        m.importAnimation=true;m.animationCompression=ModelImporterAnimationCompression.Off;
        m.importCameras=false;m.importLights=false;m.importBlendShapes=false;
        m.materialImportMode=ModelImporterMaterialImportMode.None;
    }
}
