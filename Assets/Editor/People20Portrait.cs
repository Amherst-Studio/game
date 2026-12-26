using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Amherst;

// Faces of the finished people without a build: -executeMethod People20Portrait.Batch -portraits <folder>
public static class People20Portrait
{
    public static void Batch(){
        try{Run();EditorApplication.Exit(0);}
        catch(System.Exception e){Debug.LogError("PEOPLE20 portrait "+e);EditorApplication.Exit(1);}
    }
    static void Run(){
        var args=System.Environment.GetCommandLineArgs();
        string to=args[System.Array.IndexOf(args,"-portraits")+1];Directory.CreateDirectory(to);
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        var library=AssetDatabase.LoadAssetAtPath<People20Library>("Assets/Resources/People20/library.asset");
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=2;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(38,205,0);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.42f,.46f,.52f);
        var eye=new GameObject("Eye").AddComponent<Camera>();eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.55f,.62f,.7f);eye.nearClipPlane=.05f;
        eye.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var picture=new RenderTexture(900,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        foreach(var who in new[]{library.hero}.Concat(library.people)){
            var body=Object.Instantiate(who.prefab);var head=body.GetComponent<People20Rig>().animator.GetBoneTransform(HumanBodyBones.Head).position+Vector3.up*.06f;
            // As close as the hero test, then as far as someone across the pavement.
            foreach(var (name,far,lens) in new[]{("near",.85f,34f),("far",4f,14f)}){
                eye.fieldOfView=lens;eye.transform.position=head+Quaternion.Euler(0,28,0)*Vector3.forward*far;eye.transform.LookAt(head);
                eye.targetTexture=picture;eye.Render();eye.Render();
                RenderTexture.active=picture;var read=new Texture2D(900,900,TextureFormat.RGB24,false);read.ReadPixels(new Rect(0,0,900,900),0,0);read.Apply();RenderTexture.active=null;
                File.WriteAllBytes($"{to}/{who.name}-{name}.png",read.EncodeToPNG());Object.DestroyImmediate(read);
            }
            Object.DestroyImmediate(body);
        }
        Debug.Log("PEOPLE20 portraits in "+to);
    }
}
