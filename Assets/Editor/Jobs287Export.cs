using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace Amherst {
    public static class Jobs287Export {
        static readonly string[] groups={"Job.Worker","Main","Render","Thread pool","Other"};
        static readonly string[] jobs={"Compiled21","SurveyJob21","KeepJob21","SlabJob21","GroveJob21",
            "ForestSeen21","ForestPlace21","ForestFill21","Deform124Solver","Deform126Cut","Dent151Bind",
            "Dent151Bend","Dent208Seams","Dent208PaintJob","Face127Fit","Face132Pores","U2Bake","Water140Job"};
        sealed class Stat {
            internal string category;
            internal double ms;
            internal long calls;
        }
        sealed class Group {
            internal readonly Dictionary<string,Stat> markers=new();
            internal readonly SortedSet<string> threads=new(StringComparer.Ordinal);
        }
        static bool Has(string s,string part)=>s.IndexOf(part,StringComparison.OrdinalIgnoreCase)>=0;
        static int GroupOf(string name,string group){
            if(Has(name,"Main Thread"))return 1;
            if(Has(name,"Render Thread")||Has(name,"RenderThread"))return 2;
            if(Has(group,"Job.Worker")||Has(name,"Job.Worker")||Has(name,"JobWorker")||
                (Has(group,"Job")&&Has(name,"Worker")))return 0;
            if(Has(name,"ThreadPool")||Has(name,"Thread Pool")||Has(group,"ThreadPool")||Has(group,"Thread Pool"))return 3;
            return 4;
        }
        static bool Idle(string s)=>s=="Idle"||Has(s,"Semaphore.WaitForSignal")||s=="Job.WorkerIdle";
        static string SystemOf(string s,string category){
            if(Idle(s))return "Idle / wait";
            foreach(string job in jobs)if(Has(s,job))return "Amherst / "+job;
            if(Has(s,"SurfaceCache")||Has(s,"Surface Cache"))return "GI surface cache";
            if(Has(s,"Skin")||Has(s,"MeshDeform"))return "Skinning";
            if(Has(s,"Shadow")&&Has(s,"Cull"))return "Shadow culling";
            if(Has(s,"Cull")||Has(s,"Frustum")||Has(s,"Occlusion"))return "Culling";
            if(Has(s,"Animat")||Has(s,"Playable")||Has(s,"Mecanim"))return "Animation";
            if(Has(s,"Phys")||Has(s,"Collider")||Has(s,"Broadphase"))return "Physics";
            if(Has(s,"Particle")||Has(s,"VFX"))return "Particles";
            if(Has(s,"SRPBatch")||Has(s,"SRP Batch")||Has(s,"Draw")||Has(s,"BatchRenderer")||
                Has(s,"RenderLoop")||Has(s,"Batcher"))return "SRP batcher / draw commands";
            if(Has(s,"Streaming")||Has(s,"AsyncRead")||Has(s,"Preload")||Has(s,"AsyncUpload"))return "Streaming";
            return string.IsNullOrEmpty(category)?"Unknown":"Unity / "+category;
        }

        // Raw samples are in preorder. Charge each duration to its immediate parent only.
        static void Read(RawFrameDataView view,Group group){
            group.threads.Add(view.threadGroupName+"/"+view.threadName);
            var stack=new Stack<(Stat parent,int remaining)>();
            for(int i=1;i<view.sampleCount;i++){
                string name=view.GetSampleName(i);
                if(!group.markers.TryGetValue(name,out var stat)){
                    string category=view.GetCategoryInfo(view.GetSampleCategoryIndex(i)).name;
                    group.markers.Add(name,stat=new Stat{category=category});
                }
                double ms=view.GetSampleTimeNs(i)*1e-6;
                stat.ms+=ms;
                stat.calls++;
                if(stack.Count>0){
                    var (parent,left)=stack.Pop();
                    parent.ms-=ms;
                    if(left>1)stack.Push((parent,left-1));
                }
                int children=view.GetSampleChildrenCount(i);
                if(children>0)stack.Push((stat,children));
            }
            if(stack.Count!=0)throw new InvalidDataException("Incomplete profiler sample tree");
        }

        static bool Tagged(int frame){
            using var main=ProfilerDriver.GetRawFrameDataView(frame,0);
            if(!main.valid)return false;
            int id=main.GetMarkerId("Jobs287.Drive");
            if(id<0)return false;
            for(int i=1;i<main.sampleCount;i++)if(main.GetSampleMarkerId(i)==id)return true;
            return false;
        }

        public static void Run(){
            string raw=Environment.GetEnvironmentVariable("AMHERST_JOBS287_RAW");
            if(!File.Exists(raw)||!ProfilerDriver.LoadProfile(raw,false))
                throw new InvalidDataException("Cannot load "+raw);
            var data=groups.Select(_=>new Group()).ToArray();
            int frames=0,last=-1;
            for(int f=ProfilerDriver.firstFrameIndex;f<=ProfilerDriver.lastFrameIndex;f++){
                if(!Tagged(f))continue;
                if(frames>0&&f!=last+1)throw new InvalidDataException("Gap in drive frames");
                last=f;
                frames++;
                for(int t=0;;t++){
                    using var view=ProfilerDriver.GetRawFrameDataView(f,t);
                    if(!view.valid)break;
                    Read(view,data[GroupOf(view.threadName,view.threadGroupName)]);
                }
            }
            if(frames!=300||data[0].markers.Count==0)
                throw new InvalidDataException($"Expected 300 drive frames with job workers, got {frames} frames and {data[0].markers.Count} worker markers");
            Write(raw,data,frames);
            Debug.Log("JOBS287 exported 300 drive frames");
        }

        static string Csv(string s)=>"\""+s.Replace("\"","\"\"")+"\"";
        static string Cell(string s)=>s.Replace("|","\\|").Replace("\n"," ").Replace("\r"," ");
        static string Number(double n)=>n.ToString("0.000000",CultureInfo.InvariantCulture);
        static void Write(string raw,Group[] data,int frames){
            using var csv=new StreamWriter(Path.ChangeExtension(raw,"csv"));
            using var md=new StreamWriter(Path.ChangeExtension(raw,"md"));
            csv.WriteLine("group,section,rank,marker,system,self_ms_per_frame,calls_per_frame,group_percent");
            md.WriteLine($"# Drive profile over {frames} frames\n");
            md.WriteLine("Self time sums across threads. Share includes all recorded marker self time in that group, including waits. Synthetic roots and unmarked gaps are excluded. Wait duration is elapsed time and cannot establish CPU use. System labels are inferred from marker names. Unity / indicates the recorded category when the name is inconclusive. Other includes unrecognized threads.\n");
            for(int g=0;g<groups.Length;g++){
                var group=data[g];
                md.WriteLine($"## {groups[g]}\n");
                if(group.markers.Count==0){
                    md.WriteLine("No marker data recorded.\n");
                    continue;
                }
                md.WriteLine(Cell(string.Join(", ",group.threads))+"\n");
                double total=group.markers.Values.Sum(v=>v.ms);
                foreach(bool idle in new[]{false,true}){
                    string section=idle?"Idle / wait":"Work";
                    var rows=group.markers.Where(p=>Idle(p.Key)==idle).OrderByDescending(p=>p.Value.ms).ThenBy(p=>p.Key,StringComparer.Ordinal).ToList();
                    md.WriteLine($"### {section} · {Number(rows.Sum(p=>p.Value.ms)/frames)} ms/frame\n");
                    if(rows.Count==0)continue;
                    md.WriteLine("| Marker | System | Self ms/frame | Calls/frame | Group % |\n|---|---|---:|---:|---:|");
                    int rank=0;
                    foreach(var p in rows.Take(60)){
                        string system=SystemOf(p.Key,p.Value.category),ms=Number(p.Value.ms/frames),calls=Number((double)p.Value.calls/frames);
                        string pct=Number(total>0?100*p.Value.ms/total:0);
                        csv.WriteLine($"{groups[g]},{section},{++rank},{Csv(p.Key)},{Csv(system)},{ms},{calls},{pct}");
                        md.WriteLine($"| {Cell(p.Key)} | {system} | {ms} | {calls} | {pct} |");
                    }
                    md.WriteLine();
                }
            }
        }
    }
}
