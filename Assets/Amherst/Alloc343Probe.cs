#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        static readonly ProfilerMarker alloc343Marker=new ProfilerMarker("Alloc343.Test");
        const int Alloc343MinMemory=512*1024*1024;
        bool alloc343Passed;

        struct Alloc343CaptureState
        {
            internal bool active,oldEnabled,oldBinaryLog,oldCallstacks;
            internal int oldMaxUsedMemory,gcBefore;
            internal long monoBefore;
            internal string oldLogFile,basePath,rawPath;
            internal ProfilerArea[] areas;
            internal bool[] oldAreas;
        }

        void Alloc343BeginCapture(string name,ref Alloc343CaptureState state){
            state.basePath=Path.Combine(TestFolder,"alloc343_"+name);
            state.rawPath=state.basePath+".raw";
            if(File.Exists(state.rawPath))File.Delete(state.rawPath);
            state.oldEnabled=Profiler.enabled;
            state.oldBinaryLog=Profiler.enableBinaryLog;
            state.oldCallstacks=Profiler.enableAllocationCallstacks;
            state.oldMaxUsedMemory=Profiler.maxUsedMemory;
            state.oldLogFile=Profiler.logFile;
            state.areas=(ProfilerArea[])Enum.GetValues(typeof(ProfilerArea));
            state.oldAreas=new bool[state.areas.Length];
            for(int i=0;i<state.areas.Length;i++){
                var area=state.areas[i];
                state.oldAreas[i]=Profiler.GetAreaEnabled(area);
                Profiler.SetAreaEnabled(area,area==ProfilerArea.CPU||area==ProfilerArea.Memory);
            }
            Profiler.maxUsedMemory=Math.Max(state.oldMaxUsedMemory,Alloc343MinMemory);
            Profiler.enableAllocationCallstacks=true;
            Profiler.logFile=state.basePath;
            Profiler.enableBinaryLog=true;
            state.gcBefore=GC.CollectionCount(0);
            state.monoBefore=Profiler.GetMonoUsedSizeLong();
            state.active=true;
            Profiler.enabled=true;
        }

        void Alloc343EndCapture(ref Alloc343CaptureState state,out int gcDelta,out long monoAfter){
            gcDelta=GC.CollectionCount(0)-state.gcBefore;
            monoAfter=Profiler.GetMonoUsedSizeLong();
            if(!state.active)return;
            state.active=false;
            Profiler.enabled=false;
            Profiler.enableBinaryLog=false;
            // Clearing logFile flushes and closes the binary stream before checking the .raw file.
            Profiler.logFile="";
            if(!string.IsNullOrEmpty(state.oldLogFile))Profiler.logFile=state.oldLogFile;
            Profiler.enableBinaryLog=state.oldBinaryLog;
            Profiler.enableAllocationCallstacks=state.oldCallstacks;
            Profiler.maxUsedMemory=state.oldMaxUsedMemory;
            if(state.areas!=null&&state.oldAreas!=null){
                for(int i=0;i<state.areas.Length;i++)Profiler.SetAreaEnabled(state.areas[i],state.oldAreas[i]);
            }
            Profiler.enabled=state.oldEnabled;
        }

        bool Alloc343ReportCapture(string name,in Alloc343CaptureState state,int frames,int gcDelta,long monoAfter){
            long size=0;
            bool ok=File.Exists(state.rawPath);
            if(ok){
                size=new FileInfo(state.rawPath).Length;
                ok=size>0;
            }
            Debug.Log(FormattableString.Invariant(
                $"PROBE INFO alloc343 {name} frames={frames} gc0={gcDelta} monoBefore={state.monoBefore} monoAfter={monoAfter} rawBytes={size}"));
            if(ok)Debug.Log("PROBE PASS alloc343 captured "+name);
            else Debug.Log("PROBE FAIL alloc343 captured "+name+" missing or empty "+state.rawPath);
            return ok;
        }

        IEnumerator Alloc343Probe(){
            alloc343Passed=false;
            if(!Debug.isDebugBuild){
                Debug.Log("PROBE FAIL alloc343 needs a development build");
                yield break;
            }
            mute=true;page=0;
            Valley.RequestWeather(0,true);Valley.RequestHour(13,true);
            yield return Settle(10);
            while(Switch30Locked)yield return null;
            // Match Switch30Probe and standing2 after landing by starting on foot.
            if(!walking){ToggleCar();yield return Settle(5);}
            // Wait 5 s standing still so background streaming and caches settle before baseline.
            double settleUntil=Time.realtimeSinceStartupAsDouble+5.0;
            while(Time.realtimeSinceStartupAsDouble<settleUntil)yield return null;

            var state=default(Alloc343CaptureState);
            Key switchKey=Actions.Legacy(Cmd.Traveler);
            Key pickKey=Key.None;
            bool okStanding=false,okFlight=false,okStanding2=false,flew=false;
            try{
                // Capture 1: 4 s standing baseline.
                Alloc343BeginCapture("standing",ref state);
                yield return null;
                double end1=0;
                int frames1=0;
                alloc343Marker.Begin();
                end1=Time.realtimeSinceStartupAsDouble+4.0;
                alloc343Marker.End();
                while(true){
                    bool done;
                    alloc343Marker.Begin();
                    frames1++;
                    done=Time.realtimeSinceStartupAsDouble>=end1;
                    alloc343Marker.End();
                    if(done)break;
                    yield return null;
                }
                Alloc343EndCapture(ref state,out int gc1,out long mono1);
                yield return null;
                okStanding=Alloc343ReportCapture("standing",in state,frames1,gc1,mono1);
                yield return null;
                yield return null;

                // Stage a distant target (>500 m) before Capture 2, matching Switch30Probe's first flight.
                int id=(traveler+1)%3;
                var life=Switch30Lives[id]=Switch30Home(id);
                if((life.map-player).sqrMagnitude<500*500){
                    var site=Switch30Home(1);
                    life.map=site.map;life.car=site.car;life.bearing=site.bearing;
                }
                pickKey=Actions.Legacy(Cmd.Answer1+id);

                // Capture 2: full character switch (hold, pick, release, flight) plus 1 s after landing.
                Alloc343BeginCapture("flight",ref state);
                yield return null;
                int frames2=0;
                double began=0;
                alloc343Marker.Begin();
                frames2++;
                began=Time.unscaledTime;
                castHeld.Add(switchKey);
                castTaps.Add(switchKey);
                alloc343Marker.End();
                yield return null;

                alloc343Marker.Begin();
                frames2++;
                castTaps.Remove(switchKey);
                alloc343Marker.End();

                while(true){
                    bool openOrTimeout;
                    alloc343Marker.Begin();
                    openOrTimeout=Switch30Open||Time.unscaledTime-began>=2.0;
                    alloc343Marker.End();
                    if(openOrTimeout)break;
                    yield return null;
                    alloc343Marker.Begin();
                    frames2++;
                    alloc343Marker.End();
                }

                bool stripOpen;
                alloc343Marker.Begin();
                stripOpen=Switch30Open;
                if(stripOpen)castTaps.Add(pickKey);
                alloc343Marker.End();
                if(stripOpen){
                    yield return null;
                    alloc343Marker.Begin();
                    frames2++;
                    castTaps.Remove(pickKey);
                    castHeld.Remove(switchKey);
                    alloc343Marker.End();
                    yield return null;

                    alloc343Marker.Begin();
                    frames2++;
                    flew=Switch30Flying&&!Switch30Near&&Switch30Target==id;
                    double flightDeadline=Time.realtimeSinceStartupAsDouble+30.0;
                    alloc343Marker.End();

                    while(true){
                        bool stillFlying;
                        alloc343Marker.Begin();
                        stillFlying=Switch30Flying&&Time.realtimeSinceStartupAsDouble<flightDeadline;
                        alloc343Marker.End();
                        if(!stillFlying)break;
                        yield return null;
                        alloc343Marker.Begin();
                        frames2++;
                        alloc343Marker.End();
                    }
                    double afterLanding=0;
                    alloc343Marker.Begin();
                    afterLanding=Time.realtimeSinceStartupAsDouble+1.0;
                    alloc343Marker.End();
                    while(true){
                        bool done;
                        alloc343Marker.Begin();
                        done=Time.realtimeSinceStartupAsDouble>=afterLanding;
                        alloc343Marker.End();
                        if(done)break;
                        yield return null;
                        alloc343Marker.Begin();
                        frames2++;
                        alloc343Marker.End();
                    }
                }else{
                    alloc343Marker.Begin();
                    castHeld.Remove(switchKey);
                    alloc343Marker.End();
                }

                Alloc343EndCapture(ref state,out int gc2,out long mono2);
                yield return null;
                okFlight=Alloc343ReportCapture("flight",in state,frames2,gc2,mono2);
                if(!flew)Debug.Log("PROBE FAIL alloc343 flight did not start busy="+Switch30Busy());
                yield return null;
                yield return null;

                // Capture 3: 4 s standing at the new place.
                Alloc343BeginCapture("standing2",ref state);
                yield return null;
                double end3=0;
                int frames3=0;
                alloc343Marker.Begin();
                end3=Time.realtimeSinceStartupAsDouble+4.0;
                alloc343Marker.End();
                while(true){
                    bool done;
                    alloc343Marker.Begin();
                    frames3++;
                    done=Time.realtimeSinceStartupAsDouble>=end3;
                    alloc343Marker.End();
                    if(done)break;
                    yield return null;
                }
                Alloc343EndCapture(ref state,out int gc3,out long mono3);
                yield return null;
                okStanding2=Alloc343ReportCapture("standing2",in state,frames3,gc3,mono3);
                alloc343Passed=okStanding&&okFlight&&okStanding2&&flew;
            }finally{
                castHeld.Remove(switchKey);
                castTaps.Remove(switchKey);
                if(pickKey!=Key.None)castTaps.Remove(pickKey);
                if(state.active)Alloc343EndCapture(ref state,out _,out _);
            }
        }
    }
}
#endif
