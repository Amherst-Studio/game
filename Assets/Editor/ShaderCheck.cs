using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ShaderCheck {
    // One pass for everybody: every shader of ours, with its compiler errors.
    public static void Run(){
        int bad=0,seen=0;
        foreach(var path in AssetDatabase.FindAssets("t:Shader",new[]{"Assets"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".shader")).OrderBy(p=>p)){
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(path);seen++;
            var data=ShaderUtil.GetShaderData(shader);string pipe=null;
            for(int s=0;s<data.SubshaderCount;s++)for(int p=0;p<data.GetSubshader(s).PassCount;p++){
                var pass=data.GetSubshader(s).GetPass(p);
                foreach(var stage in new[]{UnityEditor.Rendering.ShaderType.Vertex,UnityEditor.Rendering.ShaderType.Fragment}){
                    if(!pass.HasShaderStage(stage))continue;
                    var made=pass.CompileVariant(stage,Array.Empty<string>(),UnityEditor.Rendering.ShaderCompilerPlatform.Metal,BuildTarget.StandaloneOSX);
                    if(made.Success)continue;
                    foreach(var m in made.Messages.Where(m=>m.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).Take(3))
                        pipe+=$"\n   pass {pass.Name} {stage}: {m.message} ({Path.GetFileName(m.file)}:{m.line})";
                }
            }
            if(pipe!=null){bad++;Debug.Log("AMHERST shader BAD "+path+pipe);}
        }
        Debug.Log($"AMHERST shaders: {seen} seen, {bad} bad");
        if(Application.isBatchMode)EditorApplication.Exit(bad==0?0:3);
    }
}
