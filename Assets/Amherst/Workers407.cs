using System;
using Unity.Jobs.LowLevel.Unsafe;
using UnityEngine;

namespace Amherst
{
    // Unity starts one worker for every processor thread. A frame here is made of many small jobs: past eight workers they
    // mostly wait for each other. Measured on 28 threads, a drive through town: 27 workers 8.6 ms a frame and 75 ms of
    // processor time, 8 workers 8.2 ms and 51 ms. Computers with fewer threads keep Unity's own number.
    static class Workers407
    {
        const int Most=8;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin(){
            int usual=JobsUtility.JobWorkerCount,count=Mathf.Min(usual,Most);
#if AMHERST_TESTS
            // -workers407 27 -amherstTest: the same run with another number, to compare.
            var words=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(words,"-workers407");
            if(at>=0&&at+1<words.Length&&int.TryParse(words[at+1],out int asked))count=Mathf.Clamp(asked,1,JobsUtility.JobWorkerMaximumCount);
            Application.quitting+=()=>{
                var process=System.Diagnostics.Process.GetCurrentProcess();process.Refresh();
                Debug.Log(FormattableString.Invariant($"AMHERST workers407 count={JobsUtility.JobWorkerCount} usual={usual} processor={process.TotalProcessorTime.TotalSeconds:F1} s in {Time.realtimeSinceStartupAsDouble:F1} s, {Time.frameCount} frames"));
            };
#endif
            if(count!=usual)JobsUtility.JobWorkerCount=count;
        }
    }
}
