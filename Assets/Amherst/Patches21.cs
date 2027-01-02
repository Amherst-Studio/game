using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

// Grass, undergrowth and yard litter are laid out by workers instead of the main thread.
//
// Laying out a patch is a lot of questions to the map (houses, walks, floors, beds, trunks, the ground page) and was the
// largest cost of a drive: 2 to 5 ms a frame, with a hundred patches still waiting. Nothing about it needs Unity's objects,
// and each patch depends on its place alone, so it is the same whoever makes it and whenever.
//
// The map lists it reads are only changed by the main thread, in known places. So the workers get the part of the frame in
// which nothing changes: from the end of Neighborhood.Draw, while Unity draws, to the next Update. Every place that changes
// those lists calls Patches21Stop first, which ends the work after the square in hand. The finished patches are taken over
// in the next NatureDraw. After a jump the main thread makes them as before, behind the settling picture.
namespace Amherst {
    public sealed partial class Neighborhood {
        internal static bool patches21=SystemInfo.processorCount>=4;     // only the probe changes it, to compare
        const double Patches21Ms=2.5;                 // of a worker's time a frame

        // What the questions about one place need. One set for each thread.
        sealed class Scratch21 {
            internal readonly List<WorldData.Footprint> houses=new List<WorldData.Footprint>(64);
            internal readonly List<Vector3> floors=new List<Vector3>(512),walks=new List<Vector3>(512);
            internal readonly List<Trunk> trunks=new List<Trunk>(64);
            internal readonly List<Planting> beds=new List<Planting>(64);
            internal readonly List<Vector2> homes=new List<Vector2>(64);
            internal readonly byte[] grid=new byte[81];
        }
        [ThreadStatic] static Scratch21 scratch21;
        static Scratch21 Near21=>scratch21??=new Scratch21();
        static List<WorldData.Footprint> nearHouses=>Near21.houses;
        static List<Vector3> nearFloors=>Near21.floors;
        static List<Vector3> nearWalks=>Near21.walks;
        static List<Trunk> nearTrunks=>Near21.trunks;
        static List<Planting> nearBeds=>Near21.beds;
        static List<Vector2> grass9Houses=>Near21.homes;
        static byte[] grass9Grid=>Near21.grid;

        // One kind of work for one worker at a time.
        sealed class Crew21 {
            const int Idle=0,Asked=1,Works=2;
            readonly Action<Crew21> work;
            readonly WaitCallback run;
            int state;
            bool stop;
            long end;
            internal Exception fault;
            internal int missed;                      // frames in a row in which no worker was free in time
            internal Crew21(Action<Crew21> work){this.work=work;run=Run;}
            // True until the time is up or the main thread wants its lists back.
            internal bool Goes=>!Volatile.Read(ref stop)&&System.Diagnostics.Stopwatch.GetTimestamp()<end;
            internal void Go(){
                end=System.Diagnostics.Stopwatch.GetTimestamp()+(long)(Patches21Ms*.001*System.Diagnostics.Stopwatch.Frequency);
                Volatile.Write(ref stop,false);
                Volatile.Write(ref state,Asked);
                ThreadPool.UnsafeQueueUserWorkItem(run,null);
            }
            void Run(object _){
                // Taken back before a worker was free, or an older call that comes late.
                if(Interlocked.CompareExchange(ref state,Works,Asked)!=Asked)return;
                try{work(this);}catch(Exception e){fault=e;}
                Volatile.Write(ref state,Idle);
            }
            internal void ThrowIfFaulted(){
                var error=fault;
                if(error==null)return;
                fault=null;
                throw new InvalidOperationException("patch worker: "+error.Message,error);
            }
            internal void Stop(){
                if(Volatile.Read(ref state)==Idle)return;
                Volatile.Write(ref stop,true);
                if(Interlocked.CompareExchange(ref state,Idle,Asked)==Asked){missed++;return;}
                missed=0;
                // Never a sleep here: Windows would give this thread back a whole millisecond or more too late.
                for(int turn=0;Volatile.Read(ref state)!=Idle;turn++)if(turn<200)Thread.SpinWait(40);else Thread.Yield();
            }
        }
        Crew21 grassCrew21,underCrew21,yardCrew21;
        bool patches21Out;
        readonly List<(Vector2Int key,Vector2Int cell)> yardAsks21=new List<(Vector2Int,Vector2Int)>(16);
        // The shrub beds along the houses of one cell. Until they are there the cell gets no yard patches, as before.
        sealed class BedsJob21 {
            internal Vector2Int key;
            internal Block block;
            internal Mesh source;
            internal IEnumerator<int> steps;
            internal readonly List<Planting> items=new List<Planting>();
            internal bool done;
        }
        BedsJob21 bedsJob21;
        readonly Bounds[] brushBounds21=new Bounds[3];
        readonly List<YardPatch> yardReady21=new List<YardPatch>(16);

        // Before anything changes the blocks, their houses, walks and trees, the record town's floors, or the beds.
        internal void Patches21Stop(){
            if(!patches21Out)return;
            long t21=Load13.Begin();
            patches21Out=false;
            grassCrew21.Stop();underCrew21.Stop();yardCrew21.Stop();
            Load13.End(Load13.PatchWait,t21);
        }
        // The last thing in Draw.
        void Patches21Start(Vector3 eye){
            if(!patches21||host==null)return;         // also without yard cover: grass and undergrowth still come from here
            grassCrew21??=new Crew21(crew=>grass18.Work21(crew));
            underCrew21??=new Crew21(crew=>under18.Work21(crew));
            yardCrew21??=new Crew21(YardWork21);
            patches21Out=true;
            if(grass18!=null&&grass18.Plan21(eye))grassCrew21.Go();
            if(under18!=null&&under18.Plan21(eye))underCrew21.Go();
            for(int i=yardAsks21.Count-1;i>=0;i--)if(!YardCellReady(yardAsks21[i].cell,eye))yardAsks21.RemoveAt(i);
            // A block that has gone takes its lists with it.
            var bed=bedsJob21;
            if(bed!=null&&(!active.TryGetValue(bed.key,out var home)||home!=bed.block||!fabricLive.TryGetValue(bed.key,out var live)||
                live.groups==null||live.nearMesh!=bed.source))bedsJob21=null;
            if(yardAsks21.Count>0||bedsJob21!=null&&!bedsJob21.done)yardCrew21.Go();
        }
        void YardWork21(Crew21 crew){
            var bed=bedsJob21;
            while(bed!=null&&!bed.done){
                if(!bed.steps.MoveNext())bed.done=true;
                if(!crew.Goes)return;
            }
            int n=0;
            if(yardAsks21.Count>0)do{var (key,cell)=yardAsks21[n];yardReady21.Add(MakePatch(key,cell));}while(++n<yardAsks21.Count&&crew.Goes);
        }
        // In NatureDraw, before anything asks for a patch.
        void Patches21Take(){
            if(!patches21)return;
            Patches21Stop();
            foreach(var patch in yardReady21)
                if(!yardPatches.ContainsKey(patch.key)&&active.TryGetValue(patch.cell,out var block)&&block.tile==patch.tile)yardPatches[patch.key]=patch;
            yardReady21.Clear();yardAsks21.Clear();
            grassCrew21?.ThrowIfFaulted();
            underCrew21?.ThrowIfFaulted();
            yardCrew21?.ThrowIfFaulted();
        }
        // For the probe: is what the workers laid out exactly what the main thread lays out at the same place?
        internal string Patches21Check(){
            Patches21Stop();
#if AMHERST_TESTS
            var views=new HashSet<MeshRenderer>();
            foreach(var (piece,scale) in yardLast.Values)
                if(!views.Add(piece.view)||!piece.view.enabled||!piece.form.sharedMesh||!piece.view.sharedMaterial||
                    piece.view.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off||!piece.view.receiveShadows||scale<=0||scale>1)
                    throw new InvalidOperationException("Invalid or duplicate yard renderer");
            if(yardStore!=null)foreach(var view in yardStore.Root.GetComponentsInChildren<MeshRenderer>())
                if(view.enabled&&!views.Contains(view))throw new InvalidOperationException("Unclaimed yard renderer");
#endif
            int yards=0,wrong=0;
            foreach(var patch in new List<YardPatch>(yardPatches.Values)){
                if(!active.TryGetValue(patch.cell,out var block)||block.tile!=patch.tile)continue;
                var again=MakePatch(patch.key,patch.cell);yards++;
                bool same=again.litter.Length==patch.litter.Length;
                for(int i=0;same&&i<again.litter.Length;i++)same=again.litter[i].m==patch.litter[i].m&&again.litter[i].mesh==patch.litter[i].mesh&&again.litter[i].pick==patch.litter[i].pick;
                if(!same)wrong++;
            }
            int beds=0,badBeds=0;
            foreach(var pair in cellBeds){
                if(!active.TryGetValue(pair.Key,out var block)||!fabricLive.TryGetValue(pair.Key,out var live)||live.groups==null||live.nearMesh!=pair.Value.source)continue;
                var again=new List<Planting>();var steps=PlantHouses(pair.Key,block,live.groups,again);while(steps.MoveNext()){}
                var have=pair.Value.items;beds++;
                bool same=have.Count==again.Count;
                for(int i=0;same&&i<have.Count;i++)same=have[i].p==again[i].p&&have[i].bed==again[i].bed&&have[i].mesh==again[i].mesh&&have[i].shrub==again[i].shrub;
                if(!same)badBeds++;
            }
            return $"beds of {beds} cells checked, {badBeds} different; yard patches {yards} checked, {wrong} different; grass {grass18?.Check21()}; undergrowth {under18?.Check21()}";
        }
    }
}
