using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

// What the cars cost to draw, without a window: the same views drawn again and again at 1920x1080, each time waiting
// until the graphics chip has finished. For comparing two builds on one Mac, not a frame rate.
//   -batchmode -amherstTest -detail -course18Probe -course18 cost
namespace Amherst
{
    public sealed partial class Homecoming
    {
        IEnumerator Course18Cost(){
            if(auditTarget==null){auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);lens.targetTexture=auditTarget;}
            // The fullest square of car park in town.
            Vector2 lot=player;int most=0;
            if(town.lots10!=null)foreach(var cell in town.lots10.cells.Values){
                int n=0;var sum=Vector2.zero;
                foreach(int id in cell){var r=town.lots10.records[id];if(r.kind==Lots10.Kind.Car){n++;sum+=r.p;}}
                if(n>most){most=n;lot=sum/n;}
            }
            var views=new (string name,Vector2 at,float back,float up)[]{("street",new Vector2(-380,1420),9,3),("main street",new Vector2(-390,1640),14,5),("car park",lot,26,7)};
            foreach(var v in views){
                trafficNone=false;ResetTraffic();
                Place(v.at,0);town.Stream(player,true);
                yield return Settle(90);
                var eye=data.World(player,v.up)+new Vector3(0,0,v.back);
                HoldCamera(eye,data.World(player,.8f)-new Vector3(0,0,v.back),60);
                yield return Course18Draw(40);
                var times=new List<double>();double shapes=0,calls=0;
                using(var tri=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count"))
                using(var draw=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count"))
                for(int i=0;i<240;i++){
                    long began=Stopwatch.GetTimestamp();
                    lens.Render();
                    AsyncGPUReadback.Request(auditTarget,0,0,1,0,1,0,1).WaitForCompletion();
                    times.Add((Stopwatch.GetTimestamp()-began)*1000.0/Stopwatch.Frequency);
                    yield return null;
                    shapes=Math.Max(shapes,tri.LastValue);calls=Math.Max(calls,draw.LastValue);
                }
                times.Sort();
                int near=0;foreach(var c in traffic)if((c.lane-player).sqrMagnitude<80*80)near++;
                UnityEngine.Debug.Log(FormattableString.Invariant($"COURSE18 cost {v.name}: draw {times[120]:F2} ms, p95 {times[228]:F2}, best {times[0]:F2}; {near} moving cars within 80 m, {parkedNear.Count} at the kerb, {town.lots10Near.Count} in car parks; {shapes/1e6:F2} million triangles, {calls:F0} draw calls"));
                Course18Save(TestFolder,"cost-"+v.name.Replace(' ','-'));
                ReleaseCamera();
            }
            trafficNone=true;ResetTraffic();
        }
    }
}
