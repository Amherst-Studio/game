using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Amherst;

// The hero as the game has him, standing, photographed from the places of Epic's own pictures
// (MetaHuman-Test/Scripts/hero2_picture.py). -executeMethod HeroStudy.Batch -portraits <folder>
public static class HeroStudy
{
    public static void Batch(){
        try{Run();EditorApplication.Exit(0);}
        catch(System.Exception e){Debug.LogError("HEROSTUDY "+e);EditorApplication.Exit(1);}
    }
    static void Run(){
        var args=System.Environment.GetCommandLineArgs();string to=args[System.Array.IndexOf(args,"-portraits")+1];Directory.CreateDirectory(to);
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        var library=AssetDatabase.LoadAssetAtPath<People20Library>("Assets/Resources/People20/library.asset");
        var rig=Object.Instantiate(library.hero.prefab).GetComponent<People20Rig>();
        rig.Sample(library.clips.First(c=>c.name=="idle_neutral_01").clip,.1f);
        foreach(var s in rig.GetComponentsInChildren<SkinnedMeshRenderer>()){s.updateWhenOffscreen=true;if(s.enabled)Debug.Log($"HEROSTUDY part {s.name} {s.sharedMesh.triangles.Length/3} triangles, {s.sharedMaterial.name}");}
        var bones=rig.GetComponentsInChildren<Transform>().GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
        Vector3 head=bones["head"].position+Vector3.up*.06f,ahead=Vector3.ProjectOnPlane((bones["FACIAL_L_Eye"].position+bones["FACIAL_R_Eye"].position)/2-bones["head"].position,Vector3.up).normalized;
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=2;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.LookRotation(Quaternion.AngleAxis(25,Vector3.up)*-ahead)*Quaternion.Euler(38,0,0);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.45f,.45f,.45f);
        var eye=new GameObject("Eye").AddComponent<Camera>();eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.35f,.37f,.4f);eye.nearClipPlane=.05f;
        eye.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var picture=new RenderTexture(1400,1400,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        foreach(var (name,turn,far,lens,down) in new[]{("near",28f,.85f,34f,0f),("front",0f,.85f,34f,0f),("side",80f,.85f,34f,0f),("body",28f,4.8f,30f,.85f),("back",165f,3.2f,38f,.7f),("feet",60f,1.5f,34f,1.62f)}){
            var aim=head+Vector3.down*down;eye.fieldOfView=lens;eye.transform.position=aim+Quaternion.AngleAxis(-turn,Vector3.up)*ahead*far+(name=="feet"?Vector3.up*.4f:Vector3.zero);eye.transform.LookAt(aim);
            eye.targetTexture=picture;eye.Render();eye.Render();RenderTexture.active=picture;
            var read=new Texture2D(1400,1400,TextureFormat.RGB24,false);read.ReadPixels(new Rect(0,0,1400,1400),0,0);read.Apply();RenderTexture.active=null;File.WriteAllBytes($"{to}/{name}.png",read.EncodeToPNG());Object.DestroyImmediate(read);
        }
        Debug.Log("HEROSTUDY OK "+to);
    }
}
