// Read the actual native page after Neighborhood has completed its initial
// Cherry Lane load. Editor-only, on a new batch instance and no save access.
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections;
using System.Reflection;
using System.IO;
using System;

[InitializeOnLoad]
public static class BendBake {
    const string Session="Amherst.BendBake";
    static BendBake(){
        if(Application.isBatchMode && SessionState.GetBool(Session,false))Hook();
    }
    static void Hook(){
        EditorApplication.update-=Poll;
        EditorApplication.update+=Poll;
    }
    static string Out=>Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
    public static void Run(){
        var args=Environment.GetCommandLineArgs();
        if(!Application.isBatchMode||Array.IndexOf(args,"-amherstTest")<0||string.IsNullOrEmpty(Out)||!Directory.Exists(Out))
            throw new InvalidOperationException("Bend ground capture requires a dedicated test session");
        EditorSceneManager.OpenScene("Assets/Amherst.unity");
        SessionState.SetBool(Session,true);
        Hook();
        EditorApplication.isPlaying=true;
    }
    static void Poll(){
        if(!EditorApplication.isPlaying||!EditorApplication.isPlayingOrWillChangePlaymode)return;
        try{
            var town=UnityEngine.Object.FindFirstObjectByType<Amherst.Neighborhood>();
            if(town==null)return;
            var blocks=(IDictionary)typeof(Amherst.Neighborhood).GetField("active",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(town);
            var b=blocks[new Vector2Int(4,-8)];
            if(b==null)return;
            var page=b.GetType().GetField("baked").GetValue(b) as RenderTexture;
            if(!page || !page.IsCreated())return;
            if(page.width!=1024||!page.sRGB)throw new InvalidDataException("Expected full sRGB page");
            var before=RenderTexture.active;
            RenderTexture.active=page;
            var x=new Texture2D(page.width,page.height,TextureFormat.RGBA32,false,false);
            x.ReadPixels(new Rect(0,0,page.width,page.height),0,0,false);
            x.Apply(false);
            RenderTexture.active=before;
            using(var f=new FileStream(Path.Combine(Out,"bend.rgba"),FileMode.CreateNew,FileAccess.Write)){
                var bytes=x.GetRawTextureData();
                f.Write(bytes,0,bytes.Length);
            }
            Debug.Log("AMHERST GroundMix 4,-8 first row z=-1152 1024x1024 "+page.graphicsFormat+" "+SystemInfo.graphicsDeviceType);
            End(0);
        }catch(Exception ex){Debug.LogException(ex);End(1);}
    }
    static void End(int code){
        SessionState.EraseBool(Session);
        EditorApplication.update-=Poll;
        EditorApplication.Exit(code);
    }
}
