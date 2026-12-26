using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Jobs.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine;

// Loops of plain arithmetic that ran on the main thread and now run on the other cores, compiled by Burst.
//   -noburst21      the old loops, which stay in the code
//   -burst21Probe   compares both, thing by thing, and times the main thread (Burst21Probe.cs)
// A job is given copies of what it needs and touches nothing of Unity, so blocks may come and go while one runs.
//   Trees (Burst21Trees.cs)   scheduled at the start of Neighborhood.Draw, when the camera and the loaded blocks are final
//                             for this frame, and taken in as late in the same Draw as the result allows. The headless
//                             server never draws and so never schedules them.
//   Walks (Burst21Crowd.cs)   a cell's walk raster; runs over several frames and is only asked whether it is done.
// The kerbside props' raster of the landmark meshes has the same switch but is a plain worker task (KerbsideProps.Faces21).
namespace Amherst {
    static class Burst21{
        internal static bool On=!Valley.Has("-noburst21");
        // Persistent arrays: made once, made again larger when the town needs it, freed in OnDestroy.
        internal static void Renew<T>(ref NativeArray<T> array,int length) where T:unmanaged{
            Free(ref array);array=new NativeArray<T>(length,Allocator.Persistent,NativeArrayOptions.ClearMemory);
        }
        internal static void Free<T>(ref NativeArray<T> array) where T:unmanaged{
            if(array.IsCreated)array.Dispose();
            array=default;
        }
        static bool told;
        internal static bool Compiled{get;private set;}      // known after Tell
        internal static void Tell(){
            if(told)return;
            told=true;
            var says=new NativeArray<int>(1,Allocator.Persistent);
            new Compiled21{says=says}.Schedule().Complete();
            Compiled=says[0]==1;
            Debug.Log($"AMHERST burst21 {(On?"on":"off")}, compiled by Burst: {(Compiled?"yes":"NO, the jobs run as ordinary code")}, {JobsUtility.JobWorkerCount} workers");
            says.Dispose();
        }
    }
    // Burst leaves the marked call out, so the answer tells which of the two is running.
    [BurstCompile] struct Compiled21:IJob{
        public NativeArray<int> says;
        public void Execute(){int v=1;Ordinary(ref v);says[0]=v;}
        [BurstDiscard] static void Ordinary(ref int v)=>v=2;
    }

    public sealed partial class Neighborhood{
        NativeArray<float4> burst21Clip;     // the planes PrepareGrove made: canopy, shade, and the camera's own
        // From Draw, after PrepareGrove. False: the old loops have to run.
        bool Burst21Begin(Vector3 eye){
            Burst21.Tell();
            // A Draw that broke off half way may have left these.
            grove21Job.Complete();forest21Job.Complete();grove21Out=forest21Out=false;
            if(!Burst21.On)return false;
            if(!burst21Clip.IsCreated)Burst21.Renew(ref burst21Clip,18);
            for(int i=0;i<6;i++){
                burst21Clip[i]=canopyPlanes[i];burst21Clip[6+i]=shadePlanes[i];
                Vector3 v=planes[i].normal;burst21Clip[12+i]=new float4(v.x,v.y,v.z,planes[i].distance);
            }
            if(testHideTrees)return true;
            Grove21Begin(eye);
            if(!testHideDistance)Forest21Begin(eye);
            JobHandle.ScheduleBatchedJobs();     // start now, not when the main thread first waits
            return true;
        }
        void Burst21Release(){
            Trees21Release();
            Burst21.Free(ref burst21Clip);
        }
    }
}
