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
// in the next NatureDraw. After a jump the main thread covers the view while the crew fills the outer rings.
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

        struct Yard126Sample {
            internal int requested,completed,stale,missed,main,firstMissing,draws;
            internal double cpu,wait;
            internal string Since(Yard126Sample from){
                int count=draws-from.draws;
                double scale=1.0/Math.Max(1,count);
                int asks=requested-from.requested;
                double waitMs=(wait-from.wait)*scale;
                return FormattableString.Invariant($"yard126 draws {count} requested {asks} meanQueue {asks*scale:F2} completed {completed-from.completed} stale {stale-from.stale} missedBatches {missed-from.missed} main {main-from.main} firstMissing {firstMissing-from.firstMissing} wait {waitMs:F4} ms inclWait {(cpu-from.cpu)*scale+waitMs:F4} ms");
            }
        }
        Yard126Sample yard126Stats,yard126Window,yard126Probe,yard126Jump;
        int yard126Misses;

        // Before anything changes the blocks, their houses, walks and trees, the record town's floors, or the beds.
        internal void Patches21Stop(){
            if(!patches21Out)return;
            long t21=Load13.Begin();
            patches21Out=false;
            grassCrew21.Stop();underCrew21.Stop();
            long start=Valley.Testing?System.Diagnostics.Stopwatch.GetTimestamp():0;
            yardCrew21.Stop();
            if(Valley.Testing)yard126Stats.wait+=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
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
            long start=Valley.Testing?System.Diagnostics.Stopwatch.GetTimestamp():0;
            for(int i=yardAsks21.Count-1;i>=0;i--)if(!YardCellReady(yardAsks21[i].cell,eye))yardAsks21.RemoveAt(i);
            // A block that has gone takes its lists with it.
            var bed=bedsJob21;
            if(bed!=null&&(!active.TryGetValue(bed.key,out var home)||home!=bed.block||!fabricLive.TryGetValue(bed.key,out var live)||
                live.groups==null||live.nearMesh!=bed.source))bedsJob21=null;
            if(yardAsks21.Count>0||bedsJob21!=null&&!bedsJob21.done)yardCrew21.Go();
            if(Valley.Testing)yard126Stats.cpu+=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        }
        void YardWork21(Crew21 crew){
            var bed=bedsJob21;
            while(bed!=null&&!bed.done){
                if(!bed.steps.MoveNext())bed.done=true;
                if(!crew.Goes)return;
            }
            int n=0;
            while(n<yardAsks21.Count&&crew.Goes){
                var (key,cell)=yardAsks21[n++];
                yardReady21.Add(MakePatch(key,cell));
            }
        }
        // In NatureDraw, before anything asks for a patch.
        void Patches21Take(){
            Patches21Stop();
            if(!patches21&&yardAsks21.Count==0&&yardCrew21==null)return;
            long start=Valley.Testing?System.Diagnostics.Stopwatch.GetTimestamp():0;
            int stale=0;
            foreach(var patch in yardReady21){
                if(active.TryGetValue(patch.cell,out var block)&&block.tile==patch.tile&&
                    (!yardPatches.TryGetValue(patch.key,out var current)||current.tile!=block.tile))yardPatches[patch.key]=patch;
                else stale++;
            }
            // An empty patch counts as progress. A replaced tile or a missed slice doesn't.
            if(yardAsks21.Count>0&&yardReady21.Count==stale){
                yard126Misses++;
                yard126Stats.missed++;
            }else{
                yard126Misses=0;
                if(yardCrew21!=null&&(bedsJob21==null||bedsJob21.done))yardCrew21.missed=0;
            }
            yardBuilt+=yardReady21.Count;
            yard126Stats.requested+=yardAsks21.Count;
            yard126Stats.completed+=yardReady21.Count;
            yard126Stats.stale+=stale;
            yardReady21.Clear();yardAsks21.Clear();
            Yard126Fault(grassCrew21);
            Yard126Fault(underCrew21);
            Yard126Fault(yardCrew21);
            if(Valley.Testing)yard126Stats.cpu+=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        }
        static void Yard126Fault(Crew21 crew){
            if(crew?.fault==null)return;
            var fault=crew.fault;
            crew.fault=null;
            throw new InvalidOperationException("patch worker: "+fault.Message,fault);
        }
        // For the probe: is what the workers laid out exactly what the main thread lays out at the same place?
        internal string Patches21Check(){
            Patches21Stop();
            int yards=0,wrong=0;
            foreach(var patch in new List<YardPatch>(yardPatches.Values)){
                if(!active.TryGetValue(patch.cell,out var block)||block.tile!=patch.tile)continue;
                var again=MakePatch(patch.key,patch.cell);yards++;
                bool same=again.litter.Length==patch.litter.Length;
                for(int i=0;same&&i<again.litter.Length;i++){
                    ref var a=ref again.litter[i];
                    ref var b=ref patch.litter[i];
                    same=a.mesh==b.mesh&&BitConverter.SingleToInt32Bits(a.pick)==BitConverter.SingleToInt32Bits(b.pick);
                    for(int k=0;same&&k<16;k++)same=BitConverter.SingleToInt32Bits(a.m[k])==BitConverter.SingleToInt32Bits(b.m[k]);
                }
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
            string sample=yard126Stats.Since(yard126Probe);
            yard126Probe=yard126Stats;
            return $"beds of {beds} cells checked, {badBeds} different; yard patches {yards} checked, {wrong} different; grass {grass18?.Check21()}; undergrowth {under18?.Check21()}; {sample}";
        }
    }
}
