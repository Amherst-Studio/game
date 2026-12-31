#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using System.Threading;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;

namespace Amherst
{
    public sealed partial class WorldData
    {
        // Pick 5 real blocks alternating large and small tiles, including an empty pavement tile.
        internal Vector2Int[] Alloc343PickBlocks(FabricData fabric){
            Vector2Int large1=default,large2=default,small1=default,small2=default,empty=new Vector2Int(999,999);
            long large1Score=-1,large2Score=-1,small1Score=long.MaxValue,small2Score=long.MaxValue,emptyScore=long.MaxValue;
            int large1Pave=0,large2Pave=0;
            bool haveLarge1=false,haveLarge2=false,haveSmall1=false,haveSmall2=false,haveEmpty=false;
            foreach(var kv in directory){
                var key=kv.Key;
                int pave=pavement.Alloc343Bytes(key);
                int geom=GeometryBound(key);
                bool hasFabric=fabric!=null&&fabric.cells.ContainsKey(key);
                if(pave<=0){
                    // Prefer an empty pavement packet (bytes==0) so Pavement.Load executes its empty path.
                    long score=(pave==0?0L:1L<<40)+(geom<=0?0L:1L<<30)+Math.Max(0,geom);
                    if(!haveEmpty||score<emptyScore){empty=key;emptyScore=score;haveEmpty=true;}
                    continue;
                }
                long bigScore=(geom>0?1L<<42:0)+(hasFabric?1L<<40:0)+pave+Math.Max(0,geom);
                if(!haveLarge1||bigScore>large1Score){
                    if(haveLarge1){large2=large1;large2Score=large1Score;large2Pave=large1Pave;haveLarge2=true;}
                    large1=key;large1Score=bigScore;large1Pave=pave;haveLarge1=true;
                }else if(!haveLarge2||bigScore>large2Score){
                    large2=key;large2Score=bigScore;large2Pave=pave;haveLarge2=true;
                }
            }
            int smallCap=haveLarge2?large2Pave:haveLarge1?large1Pave:int.MaxValue;
            foreach(var kv in directory){
                var key=kv.Key;
                if(haveLarge1&&key==large1||haveLarge2&&key==large2||haveEmpty&&key==empty)continue;
                int pave=pavement.Alloc343Bytes(key);
                if(pave<=0||pave>=smallCap)continue;
                int geom=GeometryBound(key);
                bool hasFabric=fabric!=null&&fabric.cells.ContainsKey(key);
                long tinyScore=(geom>0?0L:1L<<42)+(hasFabric?0L:1L<<40)+pave+Math.Max(0,geom);
                if(!haveSmall1||tinyScore<small1Score){
                    if(haveSmall1){small2=small1;small2Score=small1Score;haveSmall2=true;}
                    small1=key;small1Score=tinyScore;haveSmall1=true;
                }else if(!haveSmall2||tinyScore<small2Score){
                    small2=key;small2Score=tinyScore;haveSmall2=true;
                }
            }
            return new[]{large1,small1,large2,empty,small2};
        }
    }

    public sealed partial class Neighborhood
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)]
        struct Alloc343FloatBits
        {
            [System.Runtime.InteropServices.FieldOffset(0)] internal float f;
            [System.Runtime.InteropServices.FieldOffset(0)] internal uint u;
        }
        internal struct Alloc343Digest
        {
            internal int paveVerts,paveIndices,surfVerts,surfIndices,solidCount,groundBytes,fabricVerts,fabricIndices,houses68Verts,houses68Indices;
            internal Bounds paveBounds,surfBounds,fabricBounds,houses68Bounds;
            internal ulong paveHash,surfHash,solidHash,groundHash,fabricHash,houses68Hash;
        }

        const ulong Alloc343Basis=14695981039346656037UL,Alloc343Prime=1099511628211UL;
        static uint Alloc343Bits(float v)=>new Alloc343FloatBits{f=v}.u;
        static ulong Alloc343Mix(ulong h,ulong v)=>(h^v)*Alloc343Prime;
        static ulong Alloc343MixInt(ulong h,int v)=>Alloc343Mix(h,(uint)v);
        static ulong Alloc343MixFloat(ulong h,float v)=>Alloc343Mix(h,Alloc343Bits(v));
        static ulong Alloc343MixV2(ulong h,Vector2 v)=>Alloc343MixFloat(Alloc343MixFloat(h,v.x),v.y);
        static ulong Alloc343MixV3(ulong h,Vector3 v)=>Alloc343MixFloat(Alloc343MixFloat(Alloc343MixFloat(h,v.x),v.y),v.z);
        static ulong Alloc343MixV4(ulong h,Vector4 v)=>Alloc343MixFloat(Alloc343MixFloat(Alloc343MixFloat(Alloc343MixFloat(h,v.x),v.y),v.z),v.w);
        static ulong Alloc343MixBounds(ulong h,Bounds b)=>Alloc343MixV3(Alloc343MixV3(h,b.min),b.max);
        static ulong Alloc343MixBytes(ulong h,byte[] data,int count){
            if(data==null)return Alloc343MixInt(h,-1);
            h=Alloc343MixInt(h,count);
            for(int i=0;i<count;i++)h=(h^data[i])*Alloc343Prime;
            return h;
        }
        static ulong Alloc343MixInts(ulong h,int[] data){
            if(data==null)return Alloc343MixInt(h,-1);
            h=Alloc343MixInt(h,data.Length);
            for(int i=0;i<data.Length;i++)h=Alloc343MixInt(h,data[i]);
            return h;
        }
        static ulong Alloc343MixVertex(ulong h,in FabricVertex v){
            h=Alloc343MixV3(h,v.position);
            h=Alloc343Mix(h,v.normal);
            h=Alloc343Mix(h,v.tangent);
            h=Alloc343MixV2(h,v.at);
            return Alloc343MixV2(h,v.uv);
        }
        static bool Alloc343SameBounds(Bounds a,Bounds b)=>
            Alloc343Bits(a.center.x)==Alloc343Bits(b.center.x)&&
            Alloc343Bits(a.center.y)==Alloc343Bits(b.center.y)&&
            Alloc343Bits(a.center.z)==Alloc343Bits(b.center.z)&&
            Alloc343Bits(a.extents.x)==Alloc343Bits(b.extents.x)&&
            Alloc343Bits(a.extents.y)==Alloc343Bits(b.extents.y)&&
            Alloc343Bits(a.extents.z)==Alloc343Bits(b.extents.z);

        static string Alloc343Compare(in Alloc343Digest a,in Alloc343Digest b){
            if(a.paveVerts!=b.paveVerts||a.paveIndices!=b.paveIndices||!Alloc343SameBounds(a.paveBounds,b.paveBounds)||a.paveHash!=b.paveHash)
                return $"pavement v={a.paveVerts}/{b.paveVerts} i={a.paveIndices}/{b.paveIndices} b={a.paveBounds}/{b.paveBounds} h={a.paveHash:X16}/{b.paveHash:X16}";
            if(a.surfVerts!=b.surfVerts||a.surfIndices!=b.surfIndices||!Alloc343SameBounds(a.surfBounds,b.surfBounds)||a.surfHash!=b.surfHash)
                return $"surface v={a.surfVerts}/{b.surfVerts} i={a.surfIndices}/{b.surfIndices} b={a.surfBounds}/{b.surfBounds} h={a.surfHash:X16}/{b.surfHash:X16}";
            if(a.solidCount!=b.solidCount||a.solidHash!=b.solidHash)
                return $"solid8 n={a.solidCount}/{b.solidCount} h={a.solidHash:X16}/{b.solidHash:X16}";
            if(a.groundBytes!=b.groundBytes||a.groundHash!=b.groundHash)
                return $"ground bytes={a.groundBytes}/{b.groundBytes} h={a.groundHash:X16}/{b.groundHash:X16}";
            if(a.fabricVerts!=b.fabricVerts||a.fabricIndices!=b.fabricIndices||!Alloc343SameBounds(a.fabricBounds,b.fabricBounds)||a.fabricHash!=b.fabricHash)
                return $"fabric v={a.fabricVerts}/{b.fabricVerts} i={a.fabricIndices}/{b.fabricIndices} b={a.fabricBounds}/{b.fabricBounds} h={a.fabricHash:X16}/{b.fabricHash:X16}";
            if(a.houses68Verts!=b.houses68Verts||a.houses68Indices!=b.houses68Indices||!Alloc343SameBounds(a.houses68Bounds,b.houses68Bounds)||a.houses68Hash!=b.houses68Hash)
                return $"houses68 v={a.houses68Verts}/{b.houses68Verts} i={a.houses68Indices}/{b.houses68Indices} b={a.houses68Bounds}/{b.houses68Bounds} h={a.houses68Hash:X16}/{b.houses68Hash:X16}";
            return null;
        }

        Alloc343Digest Alloc343DigestBlock(Vector2Int cell,byte[] pixels,MeshStaging staging,byte[] ground,FabricReader reader){
            var d=default(Alloc343Digest);
            bool hasGround=ground!=null&&Data.groundwork!=null&&Data.groundwork.Has(cell);
            var tile=Data.Read(cell,pixels,staging,groundPage:hasGround?ground:null);
            try{
                if(tile.repairs!=null){
                    var s=tile.repairs;
                    ulong h=Alloc343MixBytes(Alloc343Basis,s.field,s.field?.Length??0);
                    h=Alloc343MixBytes(h,s.frontage,s.frontage?.Length??0);
                    if(s.vertices!=null){
                        int n=s.vertices.Length;
                        d.paveVerts=n;
                        d.paveIndices=s.index!=null?s.index.Length:0;
                        Bounds b=n>0?new Bounds(s.vertices[0],Vector3.zero):default;
                        for(int i=0;i<n;i++){
                            b.Encapsulate(s.vertices[i]);
                            h=Alloc343MixV3(h,s.vertices[i]);
                            h=Alloc343MixV2(h,s.uv[i]);
                            h=Alloc343MixV2(h,s.detail[i]);
                            h=Alloc343MixV4(h,s.tangents[i]);
                        }
                        for(int i=0;i<d.paveIndices;i++)h=Alloc343MixInt(h,s.index[i]);
                        d.paveBounds=b;
                    }
                    d.paveHash=h;
                }
                if(tile.ground!=null){
                    d.groundBytes=tile.ground.Length;
                    d.groundHash=Alloc343MixBytes(Alloc343Basis,tile.ground,tile.ground.Length);
                }
                if(tile.surfaces!=null){
                    var sb=tile.surfaces;
                    int vn=sb.vertexCount;
                    d.surfVerts=vn;
                    ulong sh=Alloc343MixInt(Alloc343Basis,vn);
                    Bounds b=vn>0?new Bounds(sb.vertices[0],Vector3.zero):default;
                    for(int i=0;i<vn;i++){
                        b.Encapsulate(sb.vertices[i]);
                        sh=Alloc343MixV3(sh,sb.vertices[i]);
                        if(sb.normals!=null)sh=Alloc343MixV3(sh,sb.normals[i]);
                        sh=Alloc343MixV2(sh,sb.uv[i]);
                    }
                    int idxTotal=0;
                    if(sb.groups!=null){
                        sh=Alloc343MixInt(sh,sb.groupCount);
                        for(int g=0;g<sb.groupCount;g++){
                            var list=sb.groups[g];
                            sh=Alloc343MixInt(sh,list.Count);
                            idxTotal+=list.Count;
                            for(int i=0;i<list.Count;i++)sh=Alloc343MixInt(sh,list[i]);
                        }
                    }else if(sb.order!=null){
                        idxTotal=vn;
                        for(int i=0;i<vn;i++)sh=Alloc343MixInt(sh,sb.order[i]);
                    }
                    d.surfIndices=idxTotal;d.surfBounds=b;d.surfHash=sh;
                    var solid=Solid8Mesh.Surfaces(Data,sb);
                    d.solidCount=solid.Count;
                    ulong solidH=Alloc343MixInt(Alloc343Basis,solid.Count);
                    for(int i=0;i<solid.Count;i++){
                        var seg=solid[i];
                        solidH=Alloc343MixV2(solidH,seg.a);
                        solidH=Alloc343MixV2(solidH,seg.b);
                        solidH=Alloc343MixFloat(solidH,seg.lo);
                        solidH=Alloc343MixFloat(solidH,seg.hi);
                    }
                    d.solidHash=solidH;
                }
            }finally{
                staging?.Reset();
            }
            if(fabric!=null&&fabric.cells.ContainsKey(cell)){
                using var built=reader.Read(cell,true);
                d.fabricVerts=built.vertexCount;
                d.fabricIndices=built.indexCount;
                d.fabricBounds=built.bounds;
                ulong fh=Alloc343MixInt(Alloc343MixInt(Alloc343Basis,built.vertexCount),built.indexCount);
                fh=Alloc343MixBounds(fh,built.bounds);
                for(int i=0;i<built.vertexCount;i++)fh=Alloc343MixVertex(fh,built.vertices[i]);
                for(int i=0;i<built.indexCount;i++)fh=Alloc343Mix(fh,built.indices[i]);
                fh=Alloc343MixInts(fh,built.slots);
                fh=Alloc343MixInts(fh,built.counts);
                fh=Alloc343MixInts(fh,built.paints);
                if(built.groups!=null){
                    fh=Alloc343MixInt(fh,built.groups.Length);
                    for(int g=0;g<built.groups.Length;g++){
                        var group=built.groups[g];
                        fh=Alloc343MixInt(fh,group.kit);
                        fh=Alloc343MixInt(fh,group.scheme);
                        fh=Alloc343MixInt(fh,group.lit?1:0);
                        fh=Alloc343MixInt(fh,group.poses.Length);
                        for(int i=0;i<group.poses.Length;i++)
                            for(int c=0;c<16;c++)fh=Alloc343MixFloat(fh,group.poses[i][c]);
                        fh=Alloc343MixBytes(fh,group.rank,group.rank?.Length??0);
                    }
                }
                if(built.sillPosition!=null){
                    fh=Alloc343MixInt(fh,built.sillPosition.Length);
                    for(int i=0;i<built.sillPosition.Length;i++)fh=Alloc343MixV3(fh,built.sillPosition[i]);
                }
                fh=Alloc343MixInts(fh,built.sillIndex);
                if(built.treads36!=null){
                    fh=Alloc343MixInt(fh,built.treads36.Length);
                    for(int i=0;i<built.treads36.Length;i++)fh=Alloc343MixV3(fh,built.treads36[i]);
                }
                d.fabricHash=fh;
                if(built.houses68!=null){
                    int hv=0,hi=0;
                    Bounds hb=default;
                    bool hasHb=false;
                    ulong hh=Alloc343MixInt(Alloc343Basis,built.houses68.parts68.Count);
                    for(int p=0;p<built.houses68.parts68.Count;p++){
                        var part=built.houses68.parts68[p];
                        hh=Alloc343MixV3(hh,part.center68);
                        for(int s=0;s<2;s++){
                            var skin=s==0?part.close68:part.low68;
                            int vc=skin.vertices68.Count,ic=skin.indices68.Count;
                            hv+=vc;hi+=ic;
                            hh=Alloc343MixInt(Alloc343MixInt(hh,vc),ic);
                            if(vc>0){
                                if(!hasHb){hb=skin.bounds68;hasHb=true;}
                                else hb.Encapsulate(skin.bounds68);
                                hh=Alloc343MixBounds(hh,skin.bounds68);
                                for(int i=0;i<vc;i++)hh=Alloc343MixVertex(hh,skin.vertices68[i]);
                                for(int i=0;i<ic;i++)hh=Alloc343MixInt(hh,skin.indices68[i]);
                            }
                        }
                    }
                    d.houses68Verts=hv;d.houses68Indices=hi;d.houses68Bounds=hb;d.houses68Hash=hh;
                }
            }
            return d;
        }

        // Read the same 5 blocks (large, small, large, empty, small) on fresh threads and twice with reused buffers.
        internal bool Alloc343VerifyReuse(){
            var cells=Data.Alloc343PickBlocks(fabric);
            var fresh=new Alloc343Digest[cells.Length];
            var pass1=new Alloc343Digest[cells.Length];
            var pass2=new Alloc343Digest[cells.Length];
            Exception error=null;
            // Fresh thread per tile starts with empty [ThreadStatic] scratch and fresh loader allocations.
            for(int i=0;i<cells.Length;i++){
                int slot=i;
                var thread=new Thread(()=>{
                    try{
                        var reader=fabric!=null?new FabricReader(fabric,Data):null;
                        fresh[slot]=Alloc343DigestBlock(cells[slot],null,null,null,reader);
                    }catch(Exception e){error=e;}
                });
                thread.Start();
                thread.Join();
                if(error!=null){Debug.LogException(error);Debug.Log("PROBE FAIL alloc343 reuse fresh threw "+error.Message);return false;}
            }
            // One worker thread runs both passes to exercise buffer reuse across alternating sizes and an empty tile.
            var worker=new Thread(()=>{
                try{
                    var pixels=new byte[WorldData.Pixels*WorldData.Pixels*4];
                    var ground=new byte[Aprons.Bytes];
                    var staging=new MeshStaging(393216);
                    var reader=fabric!=null?new FabricReader(fabric,Data):null;
                    for(int i=0;i<cells.Length;i++)pass1[i]=Alloc343DigestBlock(cells[i],pixels,staging,ground,reader);
                    for(int i=0;i<cells.Length;i++)pass2[i]=Alloc343DigestBlock(cells[i],pixels,staging,ground,reader);
                }catch(Exception e){error=e;}
            });
            worker.Start();
            worker.Join();
            if(error!=null){Debug.LogException(error);Debug.Log("PROBE FAIL alloc343 reuse worker threw "+error.Message);return false;}
            bool ok=fresh[0].paveVerts>fresh[1].paveVerts&&fresh[2].paveVerts>fresh[4].paveVerts&&fresh[3].paveVerts==0&&fresh[3].paveIndices==0;
            if(!ok)Debug.Log($"PROBE FAIL alloc343 reuse tile sizes large1={fresh[0].paveVerts} small1={fresh[1].paveVerts} large2={fresh[2].paveVerts} empty={fresh[3].paveVerts} small2={fresh[4].paveVerts}");
            for(int i=0;i<cells.Length;i++){
                string diff1=Alloc343Compare(in fresh[i],in pass1[i]);
                if(diff1!=null){ok=false;Debug.Log($"PROBE FAIL alloc343 reuse fresh!=pass1 cell={cells[i]} {diff1}");}
                string diff2=Alloc343Compare(in pass1[i],in pass2[i]);
                if(diff2!=null){ok=false;Debug.Log($"PROBE FAIL alloc343 reuse pass1!=pass2 cell={cells[i]} {diff2}");}
            }
            if(ok)Debug.Log($"PROBE PASS alloc343 reuse 5 blocks matched fresh/pass1/pass2 ({cells[0]}={fresh[0].paveVerts}v,{cells[1]}={fresh[1].paveVerts}v,{cells[2]}={fresh[2].paveVerts}v,{cells[3]}={fresh[3].paveVerts}v,{cells[4]}={fresh[4].paveVerts}v)");
            return ok;
        }
    }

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
                bool okReuse=town.Alloc343VerifyReuse();
                alloc343Passed=okStanding&&okFlight&&okStanding2&&flew&&okReuse;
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
