using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// The Linux server for co-op, with its Docker files beside it (Server/README.md).
//   unity run . --editor-version 6000.7.0f1 -- -executeMethod BuildServer.Linux
public static class BuildServer
{
    const string Folder="../_builds/server"; // relative to the project: outside the repository

    [MenuItem("Amherst/Build the Linux server")]
    public static void Linux(){
        bool tests=BuildAmherst.Tests23;
        string to=Path.GetFullPath(tests?Folder+"-tests":Folder);
        if(!tests){
            // Test hooks and private Resources can end up inside compiled player data.
            if(PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Server).Split(';').Contains("AMHERST_TESTS"))
                throw new BuildFailedException("Remove AMHERST_TESTS from the server scripting symbols.");
            foreach(string path in new[]{"Assets/PrivateClothes","Assets/Resources/Store22","Assets/Resources/Arms29"})
                if(Directory.Exists(path))throw new BuildFailedException("Use a clean server checkout without "+path);
            if(Directory.Exists(to))throw new BuildFailedException("Move the previous server folder aside first: "+to);
        }
        string work=tests?to:to+"-local-"+Path.GetRandomFileName();
        var backend=PlayerSettings.GetScriptingBackend(NamedBuildTarget.Server);
        BuildReport report;
        try{
            var scenes=BuildAmherst.Ready(server:true);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Server,ScriptingImplementation.Mono2x);
            report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                extraScriptingDefines=tests?new[]{"AMHERST_TESTS"}:null,
                scenes=scenes,locationPathName=Path.Combine(work,"game","AmherstServer.x86_64"),
                target=BuildTarget.StandaloneLinux64,subtarget=(int)StandaloneBuildSubtarget.Server,options=BuildOptions.CompressWithLz4
            });
        }finally{
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Server,backend);
            AssetDatabase.SaveAssets();
        }
        Debug.Log($"AMHERST server build {report.summary.result}, {report.summary.totalSize/1048576} MiB, {report.summary.totalTime.TotalSeconds:F1} s");
        if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Server build failed");
        if(tests)return;
        // Private files must stay on the build machine, even when the whole package is copied.
        string package=Path.Combine(work,"release");
        Server130Stage(Path.Combine(work,"game"),Path.Combine(package,"game"));
        // Unix line ends whatever the checkout has: the entrypoint would not start with others.
        foreach(var name in new[]{"Dockerfile","entrypoint.sh","docker-compose.yml","README.md"})
            File.WriteAllText(Path.Combine(package,name),File.ReadAllText(Path.Combine("Server",name)).Replace("\r\n","\n"));
        File.WriteAllText(Path.Combine(package,".dockerignore"),
            "**\n!entrypoint.sh\n!game/\n!game/**\n**/.env*\n**/*_DoNotShip*\n**/*_BackUpThisFolder_ButDontShipItWithYourGame*\n"+
            "**/Private\n**/friends.local.json\n**/*.mp4\n**/*.ogg\n**/*.pdb\n**/*.key\n**/*.pem\n**/session-code\n");
        Directory.Move(package,to);
        Debug.Log("AMHERST server package "+to+" ready. Keep excluded files local in "+work);
    }

    static void Server130Stage(string source,string target){
        Directory.CreateDirectory(target);
        foreach(var entry in new DirectoryInfo(source).GetFileSystemInfos()){
            string name=entry.Name.ToLowerInvariant();
            if(name.StartsWith(".")||name.Contains("_donotship")||name.Contains("_backupthisfolder_butdontshipitwithyourgame")
                ||name is "private" or "privateclothes" or "friends.local.json" or "session-code" or "music"
                ||entry.Extension.ToLowerInvariant() is ".mp4" or ".ogg" or ".wav" or ".pdb" or ".mdb" or ".pem" or ".key" or ".log")
                continue;
            if((entry.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Unexpected link in server output: "+entry.Name);
            string dest=Path.Combine(target,entry.Name);
            if(entry is DirectoryInfo)Server130Stage(entry.FullName,dest);
            else File.Move(entry.FullName,dest);
        }
    }
}
