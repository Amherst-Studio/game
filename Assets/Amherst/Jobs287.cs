#if AMHERST_TESTS
using System;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

namespace Amherst {
    // Mark complete frames so binary log startup and shutdown stay out of the averages.
    sealed class Jobs287 : IDisposable {
        readonly double start=Time.realtimeSinceStartupAsDouble;
        readonly string path=Environment.GetEnvironmentVariable("AMHERST_JOBS287_RAW");
        int first=-1,armed=-1;
        bool recording,done;

        internal void Tick(){
            if(done)return;
            double elapsed=Time.realtimeSinceStartupAsDouble-start;
            if(elapsed<19.9)return;
            int frame=Time.frameCount;
            if(!recording){
                if(!Profiler.supported||string.IsNullOrEmpty(path))
                    throw new InvalidOperationException("Jobs287 needs a development player and AMHERST_JOBS287_RAW");
                Profiler.maxUsedMemory=512*1024*1024;
                Profiler.logFile=path;
                Profiler.enableBinaryLog=true;
                Profiler.enabled=true;
                recording=true;
                Profiler.SetAreaEnabled(ProfilerArea.CPU,true);
                Profiler.SetAreaEnabled(ProfilerArea.GPU,false);
                // Include native job categories registered by this player.
                var categories=new ProfilerCategory[Profiler.GetCategoriesCount()];
                Profiler.GetAllCategories(categories);
                foreach(var category in categories)
                    if(!category.Name.StartsWith("GPU",StringComparison.OrdinalIgnoreCase))
                        Profiler.SetCategoryEnabled(category,true);
                Profiler.SetAreaEnabled(ProfilerArea.GPU,false);
                armed=frame;
                return;
            }
            if(elapsed<20||frame==armed)return;
            if(first<0)first=frame;
            if(frame-first<300){
                Profiler.BeginSample("Jobs287.Drive");
                Profiler.EndSample();
            }else if(frame-first>=302){
                Dispose();
                Debug.Log("JOBS287 recorded 300 drive frames");
            }
        }

        public void Dispose(){
            if(!recording)return;
            Profiler.enabled=false;
            Profiler.enableBinaryLog=false;
            Profiler.logFile="";
            recording=false;
            done=true;
        }
    }
}
#endif
