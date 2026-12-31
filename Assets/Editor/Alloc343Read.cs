using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

// Batchmode reader for Alloc343Probe .raw profiler captures.
// Invoke with: -executeMethod Alloc343Read.Run and ALLOC343_DIR set to the capture folder.
public static class Alloc343Read
{
    const string TestMarkerName="Alloc343.Test";
    const string GcAllocMarkerName="GC.Alloc";
    const string GcCollectMarkerName="GC.Collect";
    const string UnresolvedSource="unresolved";
    const int FallbackMaxFrameCount=2000;

    sealed class SourceStats
    {
        public readonly string Source;
        public long Bytes;
        public long Count;
        public int Frames;
        public long MaxFrameBytes;
        int lastFrame=-1;
        long currentFrameBytes;

        public SourceStats(string source){Source=source;}

        public void Add(int frame,long bytes){
            Bytes+=bytes;
            Count++;
            if(frame!=lastFrame){
                lastFrame=frame;
                Frames++;
                currentFrameBytes=bytes;
            }else{
                currentFrameBytes+=bytes;
            }
            if(currentFrameBytes>MaxFrameBytes)MaxFrameBytes=currentFrameBytes;
        }
    }

    sealed class FrameSummary
    {
        public int FrameIndex;
        public float TimeMs;
        public long GameBytes;
        public long TestBytes;
        public bool HasGcCollect;
        public (string Source,long Bytes)[] TopSources;
    }

    sealed class CaptureReport
    {
        public string Name;
        public string FilePath;
        public bool Loaded;
        public int FirstFrame;
        public int LastFrame;
        public int FramesRead;
        public bool PossibleCut;
        public double TimeSum;
        public float TimeWorst;
        public long MainGameBytes;
        public long MainTestBytes;
        public long OtherGameBytes;
        public long OtherTestBytes;
        public long TestCount;
        public long UnresolvedGameCount;
        public long UnresolvedGameBytes;
        public long UnresolvedTestCount;
        public long UnresolvedTestBytes;
        public readonly Dictionary<string,SourceStats> GameSources=new Dictionary<string,SourceStats>(StringComparer.Ordinal);
        public readonly Dictionary<string,SourceStats> TestSources=new Dictionary<string,SourceStats>(StringComparer.Ordinal);
        public readonly List<FrameSummary> TopFrames=new List<FrameSummary>(11);

        public long GameBytes=>MainGameBytes+OtherGameBytes;
        public long TestBytes=>MainTestBytes+OtherTestBytes;
        public long TotalBytes=>GameBytes+TestBytes;
    }

    public static void Run(){
        string dir=Environment.GetEnvironmentVariable("ALLOC343_DIR");
        if(string.IsNullOrEmpty(dir)||!Directory.Exists(dir)){
            string msg="Alloc343Read: ALLOC343_DIR is missing or does not exist: "+(dir??"<null>");
            Debug.LogError(msg);
            throw new DirectoryNotFoundException(msg);
        }

        var rawFiles=new List<string>(Directory.GetFiles(dir,"*.raw",SearchOption.TopDirectoryOnly));
        if(rawFiles.Count==0){
            string msg="Alloc343Read: no .raw files found in "+dir;
            Debug.LogError(msg);
            throw new FileNotFoundException(msg);
        }
        rawFiles.Sort(CompareCapturePaths);

        int oldFrameCount=FrameCount;
        int historyBefore=ReadMaxHistoryLength(out bool hasMaxHistory);
        int requestedMax=ReadMaxAllowedFrameCount();
        try{
            FrameCount=requestedMax;
            int activeFrameCount=FrameCount;
            int historyAfter=ReadMaxHistoryLength(out _);
            int historyLimit=historyAfter>0?historyAfter:activeFrameCount;

            var reports=new List<CaptureReport>(rawFiles.Count);
            foreach(string path in rawFiles){
                reports.Add(ReadCapture(path,historyLimit));
            }

            string outPath=Path.Combine(dir,"alloc343.txt");
            WriteReport(outPath,dir,oldFrameCount,requestedMax,activeFrameCount,hasMaxHistory,historyBefore,historyAfter,reports);
            Debug.Log("Alloc343Read: wrote "+outPath+" for "+reports.Count+" captures");
        }finally{
            FrameCount=oldFrameCount;
        }
    }

    static int CompareCapturePaths(string a,string b){
        int Rank(string p){
            string n=CaptureName(p);
            if(string.Equals(n,"standing",StringComparison.OrdinalIgnoreCase))return 0;
            if(string.Equals(n,"flight",StringComparison.OrdinalIgnoreCase))return 1;
            if(string.Equals(n,"standing2",StringComparison.OrdinalIgnoreCase))return 2;
            return 3;
        }
        int ra=Rank(a),rb=Rank(b);
        return ra!=rb?ra.CompareTo(rb):StringComparer.OrdinalIgnoreCase.Compare(a,b);
    }

    static string CaptureName(string path){
        string stem=Path.GetFileNameWithoutExtension(path);
        const string prefix="alloc343_";
        if(stem.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)&&stem.Length>prefix.Length)
            return stem.Substring(prefix.Length);
        return stem;
    }

    // ProfilerDriver.maxHistoryLength may be non-public in some Editor assemblies; read it safely.
    static int ReadMaxHistoryLength(out bool found){
        var prop=typeof(ProfilerDriver).GetProperty("maxHistoryLength",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
        if(prop!=null&&prop.PropertyType==typeof(int)){
            found=true;
            return (int)prop.GetValue(null);
        }
        found=false;
        return -1;
    }

    // The setting is internal to the Editor. Without it a capture keeps only the newest frames.
    static System.Reflection.PropertyInfo FrameSetting=>typeof(ProfilerDriver).Assembly.GetType("UnityEditor.Profiling.ProfilerUserSettings")
        ?.GetProperty("frameCount",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
    static int FrameCount{
        get=>FrameSetting is {} setting?(int)setting.GetValue(null):-1;
        set{if(value>0&&FrameSetting is {CanWrite:true} setting)setting.SetValue(null,value);}
    }

    static int ReadMaxAllowedFrameCount()=>FallbackMaxFrameCount;

    static CaptureReport ReadCapture(string path,int historyLimit){
        var report=new CaptureReport{Name=CaptureName(path),FilePath=path};
        ProfilerDriver.ClearAllFrames();
        report.Loaded=ProfilerDriver.LoadProfile(path,false);
        if(!report.Loaded)return report;

        int first=ProfilerDriver.firstFrameIndex;
        int last=ProfilerDriver.lastFrameIndex;
        report.FirstFrame=first;
        report.LastFrame=last;
        if(first<0||last<first)return report;

        report.FramesRead=last-first+1;
        // Never hide a frame-ring cut: warn when LoadProfile hit the history cap or dropped early frames.
        report.PossibleCut=first>0||(historyLimit>0&&report.FramesRead>=historyLimit);

        var methodCache=new Dictionary<ulong,string>(4096);
        var callstack=new List<ulong>(64);
        var resolvedFrames=new List<string>(64);
        var frameSources=new Dictionary<string,long>(128,StringComparer.Ordinal);

        for(int frame=first;frame<=last;frame++){
            frameSources.Clear();
            long frameGameBytes=0,frameTestBytes=0;
            float frameTimeMs=0f;
            bool hasTime=false,hasGcCollect=false;

            for(int thread=0;;thread++){
                using var view=ProfilerDriver.GetRawFrameDataView(frame,thread);
                if(view==null||!view.valid)break;

                bool isMain=string.Equals(view.threadName,"Main Thread",StringComparison.OrdinalIgnoreCase)||
                    (string.IsNullOrEmpty(view.threadName)&&thread==0);
                if(isMain||!hasTime){
                    frameTimeMs=view.frameTimeMs;
                    if(isMain)hasTime=true;
                }

                int gcAllocId=view.GetMarkerId(GcAllocMarkerName);
                int testId=view.GetMarkerId(TestMarkerName);
                int gcCollectId=view.GetMarkerId(GcCollectMarkerName);
                if(gcAllocId==FrameDataView.invalidMarkerId&&gcCollectId==FrameDataView.invalidMarkerId)continue;

                int sampleCount=view.sampleCount;
                int testEnd=-1;
                for(int i=0;i<sampleCount;i++){
                    int markerId=view.GetSampleMarkerId(i);
                    if(testId!=FrameDataView.invalidMarkerId&&markerId==testId){
                        int end=i+view.GetSampleChildrenCountRecursive(i);
                        if(end>testEnd)testEnd=end;
                    }
                    if(gcCollectId!=FrameDataView.invalidMarkerId&&markerId==gcCollectId){
                        hasGcCollect=true;
                    }
                    if(gcAllocId==FrameDataView.invalidMarkerId||markerId!=gcAllocId)continue;

                    long bytes=view.GetSampleMetadataCount(i)>0?view.GetSampleMetadataAsLong(i,0):0;
                    bool inTest=i<=testEnd;
                    if(inTest){
                        report.TestCount++;
                        frameTestBytes+=bytes;
                        if(isMain)report.MainTestBytes+=bytes;else report.OtherTestBytes+=bytes;
                    }else{
                        frameGameBytes+=bytes;
                        if(isMain)report.MainGameBytes+=bytes;else report.OtherGameBytes+=bytes;
                    }

                    string source=ResolveSource(view,i,callstack,resolvedFrames,methodCache,out bool unresolved);
                    if(unresolved){
                        if(inTest){report.UnresolvedTestCount++;report.UnresolvedTestBytes+=bytes;}
                        else{report.UnresolvedGameCount++;report.UnresolvedGameBytes+=bytes;}
                    }

                    var table=inTest?report.TestSources:report.GameSources;
                    if(!table.TryGetValue(source,out var stats)){
                        stats=new SourceStats(source);
                        table[source]=stats;
                    }
                    stats.Add(frame,bytes);

                    if(!inTest){
                        frameSources.TryGetValue(source,out long existing);
                        frameSources[source]=existing+bytes;
                    }
                }
            }

            report.TimeSum+=frameTimeMs;report.TimeWorst=Mathf.Max(report.TimeWorst,frameTimeMs);
            ConsiderTopFrame(report.TopFrames,frame,frameTimeMs,frameGameBytes,frameTestBytes,hasGcCollect,frameSources);
        }
        return report;
    }

    static string ResolveSource(
        RawFrameDataView view,
        int sampleIndex,
        List<ulong> callstack,
        List<string> resolved,
        Dictionary<ulong,string> cache,
        out bool unresolved){

        callstack.Clear();
        resolved.Clear();
        view.GetSampleCallstack(sampleIndex,callstack);
        if(callstack.Count==0){
            unresolved=true;
            return UnresolvedSource;
        }

        int amherstIndex=-1;
        for(int i=0;i<callstack.Count;i++){
            ulong addr=callstack[i];
            if(!cache.TryGetValue(addr,out string name)){
                var info=view.ResolveMethodInfo(addr);
                name=info.methodName??"";
                cache[addr]=name;
            }
            if(!IsResolvedFrame(name))continue;
            if(amherstIndex<0&&IsAmherstMethod(name))amherstIndex=resolved.Count;
            resolved.Add(name);
        }

        if(resolved.Count==0){
            unresolved=true;
            return UnresolvedSource;
        }
        unresolved=false;

        // Pick the first Amherst method plus the two caller frames below it.
        if(amherstIndex>=0){
            int end=Math.Min(resolved.Count,amherstIndex+3);
            return JoinFrames(resolved,amherstIndex,end,null);
        }
        int fallbackEnd=Math.Min(resolved.Count,3);
        return JoinFrames(resolved,0,fallbackEnd,"[non-Amherst] ");
    }

    static bool IsResolvedFrame(string name){
        if(string.IsNullOrWhiteSpace(name))return false;
        if(name.StartsWith("0x",StringComparison.OrdinalIgnoreCase))return false;
        if(string.Equals(name,"<unknown>",StringComparison.OrdinalIgnoreCase))return false;
        return true;
    }

    static bool IsAmherstMethod(string methodName){
        int start=0;
        while(start<methodName.Length&&char.IsWhiteSpace(methodName[start]))start++;
        int limit=methodName.Length;
        for(int i=start;i<methodName.Length;i++){
            char c=methodName[i];
            if(c=='('||c=='<'){limit=i;break;}
        }
        // Strip Unity's optional "Assembly.dll!" or "[Assembly] " prefix before checking namespace.
        int bang=methodName.IndexOf('!',start,limit-start);
        if(bang>=0)start=bang+1;
        else if(start<limit&&methodName[start]=='['){
            int close=methodName.IndexOf(']',start,limit-start);
            if(close>=0){
                start=close+1;
                while(start<limit&&char.IsWhiteSpace(methodName[start]))start++;
            }
        }
        const string ns="Amherst.";
        return limit-start>=ns.Length&&string.Compare(methodName,start,ns,0,ns.Length,StringComparison.Ordinal)==0;
    }

    static string JoinFrames(List<string> frames,int start,int end,string prefix){
        var sb=new StringBuilder();
        if(!string.IsNullOrEmpty(prefix))sb.Append(prefix);
        for(int i=start;i<end;i++){
            if(i>start)sb.Append(" <- ");
            sb.Append(frames[i]);
        }
        return sb.ToString();
    }

    static void ConsiderTopFrame(
        List<FrameSummary> topFrames,
        int frameIndex,
        float timeMs,
        long gameBytes,
        long testBytes,
        bool hasGcCollect,
        Dictionary<string,long> frameSources){

        if(topFrames.Count>=10&&gameBytes<=topFrames[topFrames.Count-1].GameBytes)return;
        var summary=new FrameSummary{
            FrameIndex=frameIndex,
            TimeMs=timeMs,
            GameBytes=gameBytes,
            TestBytes=testBytes,
            HasGcCollect=hasGcCollect,
            TopSources=PickTopThree(frameSources)
        };
        int insert=topFrames.Count;
        while(insert>0&&gameBytes>topFrames[insert-1].GameBytes)insert--;
        topFrames.Insert(insert,summary);
        if(topFrames.Count>10)topFrames.RemoveAt(10);
    }

    static (string Source,long Bytes)[] PickTopThree(Dictionary<string,long> frameSources){
        var top=new (string Source,long Bytes)[Math.Min(3,frameSources.Count)];
        int count=0;
        foreach(var kv in frameSources){
            int pos=count<top.Length?count:top.Length-1;
            if(count==top.Length&&kv.Value<=top[pos].Bytes)continue;
            if(count<top.Length)count++;
            while(pos>0&&kv.Value>top[pos-1].Bytes){
                top[pos]=top[pos-1];
                pos--;
            }
            top[pos]=(kv.Key,kv.Value);
        }
        return top;
    }

    static List<SourceStats> SortByBytes(IEnumerable<SourceStats> items){
        var list=new List<SourceStats>(items);
        list.Sort((a,b)=>{
            int cmp=b.Bytes.CompareTo(a.Bytes);
            return cmp!=0?cmp:StringComparer.Ordinal.Compare(a.Source,b.Source);
        });
        return list;
    }

    static void WriteReport(
        string outPath,
        string dir,
        int oldFrameCount,
        int requestedMax,
        int activeFrameCount,
        bool hasMaxHistory,
        int historyBefore,
        int historyAfter,
        List<CaptureReport> reports){

        var inv=CultureInfo.InvariantCulture;
        using var w=new StreamWriter(outPath,false,new UTF8Encoding(false));
        w.WriteLine("ALLOC343 PROFILER REPORT");
        w.WriteLine("Directory: "+dir);
        w.WriteLine(string.Format(inv,"ProfilerUserSettings.frameCount: before={0} requested={1} active={2}",
            oldFrameCount,requestedMax,activeFrameCount));
        w.WriteLine(hasMaxHistory
            ?string.Format(inv,"ProfilerDriver.maxHistoryLength: before={0} after={1}",historyBefore,historyAfter)
            :"ProfilerDriver.maxHistoryLength: property not found on ProfilerDriver (using ProfilerUserSettings.frameCount)");
        w.WriteLine();

        foreach(var r in reports){
            w.WriteLine("================================================================================");
            w.WriteLine(string.Format(inv,"CAPTURE: {0} ({1})",r.Name,Path.GetFileName(r.FilePath)));
            if(!r.Loaded){
                w.WriteLine("ERROR: ProfilerDriver.LoadProfile returned false.");
                w.WriteLine();
                continue;
            }
            w.WriteLine(string.Format(inv,"Frames read: {0} (index {1}..{2}){3}",
                r.FramesRead,r.FirstFrame,r.LastFrame,
                r.PossibleCut?"  [WARNING: POSSIBLE CUT - reached history limit or firstFrameIndex > 0]":""));
            double denom=Math.Max(1,r.FramesRead);
            w.WriteLine(string.Format(inv,"Frame time with the Profiler on: mean {0:F2} ms, worst {1:F2} ms",r.TimeSum/denom,r.TimeWorst));
            double testPct=r.TotalBytes>0?100.0*r.TestBytes/r.TotalBytes:0.0;
            w.WriteLine(string.Format(inv,"Total bytes:        {0,14:N0}  ({1,10:F1} B/frame)",r.TotalBytes,r.TotalBytes/denom));
            w.WriteLine(string.Format(inv,"Game bytes:         {0,14:N0}  ({1,10:F1} B/frame)",r.GameBytes,r.GameBytes/denom));
            w.WriteLine(string.Format(inv,"Main thread:        {0,14:N0}  (game {1:N0}, test {2:N0}, game {3:F1} B/frame)",
                r.MainGameBytes+r.MainTestBytes,r.MainGameBytes,r.MainTestBytes,r.MainGameBytes/denom));
            w.WriteLine(string.Format(inv,"Other threads:      {0,14:N0}  (game {1:N0}, test {2:N0}, game {3:F1} B/frame)",
                r.OtherGameBytes+r.OtherTestBytes,r.OtherGameBytes,r.OtherTestBytes,r.OtherGameBytes/denom));
            w.WriteLine(string.Format(inv,"Test share ({0}): {1,14:N0}  ({2:F2}% of total, {3:F1} B/frame, {4} samples)",
                TestMarkerName,r.TestBytes,testPct,r.TestBytes/denom,r.TestCount));
            w.WriteLine(string.Format(inv,"Unresolved stacks:  game={0} samples ({1:N0} B), test={2} samples ({3:N0} B)",
                r.UnresolvedGameCount,r.UnresolvedGameBytes,r.UnresolvedTestCount,r.UnresolvedTestBytes));
            w.WriteLine();

            w.WriteLine("Top 40 game sources by bytes:");
            WriteSourceTable(w,inv,SortByBytes(r.GameSources.Values),40);
            w.WriteLine();

            if(r.TestSources.Count>0){
                w.WriteLine("Test ("+TestMarkerName+") sources (counted separately):");
                WriteSourceTable(w,inv,SortByBytes(r.TestSources.Values),20);
                w.WriteLine();
            }

            w.WriteLine("Top 10 frames by game bytes:");
            w.WriteLine(string.Format(inv,"{0,4} {1,7} {2,8} {3,12} {4,10} {5,9}  {6}",
                "#","frame","ms","gameBytes","testBytes","gcCollect","top 3 sources"));
            for(int i=0;i<r.TopFrames.Count;i++){
                var f=r.TopFrames[i];
                var topSb=new StringBuilder();
                for(int k=0;k<f.TopSources.Length;k++){
                    if(k>0)topSb.Append(" | ");
                    topSb.Append(string.Format(inv,"{0:N0} B: {1}",f.TopSources[k].Bytes,f.TopSources[k].Source));
                }
                w.WriteLine(string.Format(inv,"{0,4} {1,7} {2,8:F2} {3,12:N0} {4,10:N0} {5,9}  {6}",
                    i+1,f.FrameIndex,f.TimeMs,f.GameBytes,f.TestBytes,f.HasGcCollect?"YES":"no",topSb));
            }
            w.WriteLine();
        }

        // Compare flight against standing baselines (standing and standing2 when present).
        CaptureReport flight=null;
        var standing=new List<CaptureReport>();
        foreach(var r in reports){
            if(!r.Loaded)continue;
            if(string.Equals(r.Name,"flight",StringComparison.OrdinalIgnoreCase))flight=r;
            else if(r.Name.IndexOf("standing",StringComparison.OrdinalIgnoreCase)>=0)standing.Add(r);
        }

        w.WriteLine("================================================================================");
        if(flight==null||standing.Count==0){
            w.WriteLine("FLIGHT-ONLY SOURCES: skipped (need both a flight capture and at least one standing capture).");
            return;
        }

        var standingNames=new List<string>(standing.Count);
        foreach(var s in standing)standingNames.Add(s.Name);
        var flightOnly=new List<SourceStats>();
        long flightOnlyBytes=0;
        foreach(var kv in flight.GameSources){
            bool inStanding=false;
            for(int i=0;i<standing.Count;i++){
                if(standing[i].GameSources.TryGetValue(kv.Key,out var st)&&st.Bytes>0){
                    inStanding=true;break;
                }
            }
            if(!inStanding&&kv.Value.Bytes>0){
                flightOnly.Add(kv.Value);
                flightOnlyBytes+=kv.Value.Bytes;
            }
        }
        flightOnly=SortByBytes(flightOnly);
        w.WriteLine(string.Format(inv,"FLIGHT-ONLY GAME SOURCES (in {0}, absent from {1}): {2} sources, {3:N0} B",
            flight.Name,string.Join(", ",standingNames),flightOnly.Count,flightOnlyBytes));
        WriteSourceTable(w,inv,flightOnly,flightOnly.Count);
    }

    static void WriteSourceTable(StreamWriter w,CultureInfo inv,List<SourceStats> sorted,int limit){
        w.WriteLine(string.Format(inv,"{0,4} {1,14} {2,8} {3,7} {4,12}  {5}",
            "#","bytes","count","frames","maxFrame","source"));
        int n=Math.Min(limit,sorted.Count);
        for(int i=0;i<n;i++){
            var s=sorted[i];
            w.WriteLine(string.Format(inv,"{0,4} {1,14:N0} {2,8} {3,7} {4,12:N0}  {5}",
                i+1,s.Bytes,s.Count,s.Frames,s.MaxFrameBytes,s.Source));
        }
    }
}
