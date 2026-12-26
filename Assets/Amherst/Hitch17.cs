using System.Collections;
using System.IO;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

// Direct3D 12 builds a pipeline the first time something is drawn with it, which stalls that frame by 50 to 130 ms
// at the first sight of a new area. A recorded GraphicsStateCollection builds them behind the opening card instead,
// as the Metal one does (Homecoming.cs).
//   -hitch17Trace   record from launch until the program ends, into AMHERST_OUTPUT (or AmherstPlayCheck in the
//                   temporary cache). A file already there is added to, so several runs make one collection.
// The file then goes to Assets/Resources/ValleyDriveD3D12.graphicsstate.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const string Hitch17Name="ValleyDriveD3D12";
        const float Hitch17Limit=20;                     // seconds behind the card, then on in the background
        GraphicsStateCollection hitch17Trace;

        void Hitch17TraceStart(){
            if(!Valley.Has("-hitch17Trace"))return;
            var trace=new GraphicsStateCollection();
            if(!trace.BeginTrace()){Debug.LogWarning("AMHERST pipeline trace could not start");return;}
            hitch17Trace=trace;
            Application.quitting+=Hitch17TraceSave;
            Debug.Log("AMHERST pipeline trace started");
        }
        void Hitch17TraceSave(){
            Application.quitting-=Hitch17TraceSave;
            var trace=hitch17Trace;hitch17Trace=null;
            trace.EndTrace();
            if(trace.totalGraphicsStateCount==0){Debug.LogWarning("AMHERST pipeline trace is empty: nothing saved");return;}
            Directory.CreateDirectory(TestFolder);
            var api=SystemInfo.graphicsDeviceType;
            string path=Path.Combine(TestFolder,(api==GraphicsDeviceType.Direct3D12?Hitch17Name:"ValleyDrive"+api)+".graphicsstate");
            if(File.Exists(path)){
                var all=new GraphicsStateCollection();
                if(all.LoadFromFile(path)&&all.Append(trace))trace=all;
                else Debug.LogWarning("AMHERST pipeline trace: could not add to the file there, replacing it");
            }
            if(trace.SaveToFile(path))Debug.Log($"AMHERST pipeline trace saved {trace.totalGraphicsStateCount} states {trace.variantCount} variants to {path}");
            else Debug.LogWarning("AMHERST pipeline trace could not be saved to "+path);
        }
        IEnumerator Hitch17Warm(){
            if(hitch17Trace!=null)yield break;           // a recording run starts cold
            var collection=Resources.Load<GraphicsStateCollection>(Hitch17Name);
            if(collection==null||collection.graphicsDeviceType!=SystemInfo.graphicsDeviceType
                    ||collection.runtimePlatform!=Application.platform){
                Debug.Log("AMHERST Direct3D12 no recorded pipelines for this platform: they are built at first sight");
                yield break;
            }
            status="Preparing the drive";
            double began=Time.realtimeSinceStartupAsDouble;
            var handle=collection.WarmUp(default);
            JobHandle.ScheduleBatchedJobs();
            while(!handle.IsCompleted&&Time.realtimeSinceStartupAsDouble-began<Hitch17Limit)yield return null;
            if(handle.IsCompleted)Hitch17Warmed(collection,handle,began);
            else{
                Debug.Log($"AMHERST Direct3D12 warm-up goes on in the background after {Hitch17Limit:F0} s");
                StartCoroutine(Hitch17Finish(collection,handle,began));
            }
        }
        IEnumerator Hitch17Finish(GraphicsStateCollection collection,JobHandle handle,double began){
            while(!handle.IsCompleted)yield return null;
            Hitch17Warmed(collection,handle,began);
        }
        static void Hitch17Warmed(GraphicsStateCollection collection,JobHandle handle,double began){
            handle.Complete();
            Debug.Log($"AMHERST Direct3D12 ready {collection.completedWarmupCount}/{collection.totalGraphicsStateCount} states {collection.variantCount} variants in {Time.realtimeSinceStartupAsDouble-began:F3}s");
        }
    }
}
