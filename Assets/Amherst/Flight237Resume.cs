#if AMHERST_TESTS
using System.Collections;
using System.Diagnostics;
using UnityEngine;

namespace Amherst
{
    // -flightPhases: time every coroutine resume, and name the slow ones. Unity's own timers only show their sum.
    static class Flight237
    {
        internal static readonly bool On=Valley.Has("-flightPhases");
        internal static IEnumerator Watch(IEnumerator run){
            string name=run.GetType().Name;
            while(true){
                long began=Stopwatch.GetTimestamp();
                bool more=run.MoveNext();
                double ms=(Stopwatch.GetTimestamp()-began)*1000d/Stopwatch.Frequency;
                if(ms>2)UnityEngine.Debug.Log(System.FormattableString.Invariant($"AMHERST flight237 {name} resumed for {ms:F2} ms, frame {Time.frameCount}"));
                if(!more)yield break;
                // Unity would run a nested routine by itself, outside this watch.
                yield return run.Current is IEnumerator inner&&!(run.Current is CustomYieldInstruction)?Watch(inner):run.Current;
            }
        }
    }
    public sealed partial class Homecoming
    {
        internal new Coroutine StartCoroutine(IEnumerator run)=>base.StartCoroutine(Flight237.On?Flight237.Watch(run):run);
    }
    sealed partial class Rooms19Host
    {
        internal new Coroutine StartCoroutine(IEnumerator run)=>base.StartCoroutine(Flight237.On?Flight237.Watch(run):run);
    }
    public sealed partial class Neighborhood
    {
        internal new Coroutine StartCoroutine(IEnumerator run)=>base.StartCoroutine(Flight237.On?Flight237.Watch(run):run);
    }
}
#endif
