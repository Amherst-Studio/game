using System.IO;
using UnityEditor.Build;
using UnityEngine;
using Amherst.Net16;

// Every player build, the Linux server's too, carries the stamp of the scripts it was built from,
// so that co-op refuses a different build (Net16Stamp, Coop16Hash).
public sealed class Coop16Stamp : BuildPlayerProcessor
{
    public override void PrepareForBuild(BuildPlayerContext context){
        const string file="Library/"+Net16Stamp.Name;
        string stamp=Net16Stamp.Of(Path.Combine(Application.dataPath,"Amherst"));
        File.WriteAllText(file,stamp);
        context.AddAdditionalPathToStreamingAssets(file,Net16Stamp.Name);
        Debug.Log("AMHERST build stamp "+stamp);
    }
}
