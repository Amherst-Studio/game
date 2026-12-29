// Package 2, on Homecoming. All points and directions are in map space (east, south).
// Intro32Load(center, eye, forward, keep, stand) starts a solo load. With friends request only the player's cell.
// Intro32Cells counts destination cells. Keep pins the old 3x3 around that point and holds the skyline.
// Intro32Ready includes ground and a prepared horizon. Intro32Full means all 49 cells stand.
// Intro32Take() publishes on this cut. Only an optional stand moves the solo player and calls Place.
// The lake's docks and boats only come in under its own view: load it under sky, without keep.
// Poll Intro32End() on a skip or at the end. Pass true to stay at the last stand. Release input only on true.
using Unity.Profiling;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst {
    public sealed partial class Homecoming {
        Switch30Life intro32Home;
        bool intro32Moved,intro32WasClean;
        Vector2? intro32Stand;

        // Friends get a local arrival camera over their own live square. Never move the shared simulation.
        Vector2 Intro32Stream {
            get {
                if(!town.Intro32On)return Switch30Stream;
                if(Coop16Runs){
                    bool away=intro32Moved;
                    town.Intro32Release();
                    Intro32Resume();
                    // A friend came in while the player stood at a film location: they go home at once.
                    if(away)Intro32Home();
                    return Switch30Stream;
                }
                return town.Intro32View;
            }
        }
        internal bool Intro32Load(Vector2 center,Vector2 eye,Vector2 forward,Vector2? keep=null,Vector2? stand=null){
            if(coop16ServerOn||Valley.Headless||Switch30Flying||!ready||town.Intro32Returning)return false;
            if(Coop16Runs)return Cell(center)==Cell(player)&&!town.Intro32On;
            if(!town.Intro32Fits(center,eye,stand??center))return false;
            if(!town.Intro32On){
                intro32Home??=new Switch30Life();
                Switch30Remember(intro32Home);
                intro32WasClean=cleanFrame;
                cleanFrame=true;
            }
            intro32Stand=stand;
            town.Intro32Request(center,eye,forward,keep,stand??center,false);
            return true;
        }
        internal int Intro32Cells=>Coop16Runs?town.Intro32LocalCount(player):town.Intro32Count;
        internal bool Intro32Ready=>Coop16Runs?Intro32Full:town.Intro32Ready&&!town.Intro32Returning;
        internal bool Intro32Full=>Coop16Runs?!town.Intro32On&&town.Intro32HomeReady(player):town.Intro32Full;
        internal bool Intro32Take(float bearing=0,int layer=0){
            if(coop16ServerOn||Valley.Headless||!Intro32Ready)return false;
            if(Coop16Runs){CutHistory();return true;}
            town.Intro32Cut();
            if(intro32Stand.HasValue){
                intro32Moved=true;
                long start=Load13.Begin();
                Place(intro32Stand.Value,bearing,layer);
                Load13.End(Load13.IntroPlace,start);
            }
            CutHistory();
            return true;
        }
        internal bool Intro32End(bool stay=false){
            if(coop16ServerOn||Valley.Headless)return true;
            if(!town.Intro32On)return town.Intro32HomeReady(player);
            if(Coop16Runs)return false; // The next Stream hands the live session back its own ring.
            if(!town.Intro32Returning){
                var home=stay||!intro32Moved?player:intro32Home.map;
                town.Intro32Request(home,home,Direction(heading),null,home,true);
                if(stay)intro32Moved=false;
            }
            if(!town.Intro32Ready)return false;
            town.Intro32Cut();
            if(intro32Moved)Intro32Home();
            town.Intro32Release();
            CutHistory();
            Intro32Resume();
            return true;
        }
        void Intro32Home(){
            long start=Load13.Begin();
            Place(intro32Home.map,intro32Home.yaw,intro32Home.layer);
            Load13.End(Load13.IntroPlace,start);
            if(intro32Home.onFoot)Switch30RestoreFoot(intro32Home);
        }
        void Intro32Resume(){
            intro32Moved=false;
            intro32Stand=null;
            cleanFrame=intro32WasClean;
            if(!cleanFrame)P1Resume();
        }
    }

    public sealed partial class Neighborhood {
        internal bool Intro32On{get;private set;}
        internal bool Intro32Waiting{get;private set;}
        internal bool Intro32Returning{get;private set;}
        internal bool Intro32Ready{get;private set;}
        internal Vector2 Intro32View{get;private set;}
        internal int Intro32Count{get;private set;}
        internal bool Intro32Full=>Intro32On&&intro32Settled&&unfilled==0&&(!Intro32Waiting||Intro32Ready);
        internal int Intro32LocalCount(Vector2 at)=>previous==Cell(at)?Window-unfilled:0;
        internal bool Intro32Fits(Vector2 center,Vector2 eye,Vector2 foot)=>
            Distance(Cell(center),Cell(eye))<=NearCells&&Distance(Cell(center),Cell(foot))<=NearCells;
        Vector2 intro32Center,intro32Eye,intro32Forward,intro32Foot;
        Vector2Int intro32Ring;
        Vector2Int? intro32Pin;
        int intro32Held;
        bool intro32Settled;
        ProfilerRecorder intro32Memory;
        long intro32Ram;
        const int Intro32Readers=6;

        // Three more staging areas can each hold 98,304 vertices plus paint, collision and uploads.
        // Leave room for a large civic block. Unknown capacity gets the driving budget.
        int Intro32Limit {
            get {
                if(!Intro32On||!intro32Memory.Valid||intro32Memory.Count==0)return MaxReads;
                long used=intro32Memory.LastValue;
                return used>0&&intro32Ram-used>=(2L<<30)?Intro32Readers:MaxReads;
            }
        }
        internal void Intro32Request(Vector2 center,Vector2 eye,Vector2 forward,Vector2? keep,Vector2 foot,bool returning){
            if(!Intro32On){
                intro32Ring=previous;
                Intro32View=samplePosition;
                intro32Ram=(long)SystemInfo.systemMemorySize<<20;
                intro32Memory=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"System Total Used Memory");
                Intro32On=true;
            }
            Intro32Waiting=true;
            Intro32Returning=returning;
            Intro32Ready=intro32Settled=false;
            intro32Center=center;
            intro32Eye=eye;
            intro32Forward=forward.normalized;
            intro32Foot=foot;
            intro32Pin=keep.HasValue?Cell(keep.Value):(Vector2Int?)null;
            // Under sky the lake can already bring in one dock or boat a frame.
            if(!keep.HasValue)Intro32View=center;
            intro32Held=0;
            Intro32Count=0;
            var target=Cell(center);
            foreach(var key in active.Keys)
                if(Distance(key,target)<=NearCells)Intro32Count++;
                else if(Intro32Keep(key))intro32Held++;
        }
        bool Intro32Keep(Vector2Int key)=>intro32Pin.HasValue&&Distance(key,intro32Pin.Value)<=1;

        // The eye can be on the rim. Read through the lens first, then cover the hole in the valley mesh.
        float Intro32Order(Vector2Int key){
            if(key==Cell(intro32Eye))return -1;
            var d=Origin(key)+Vector2.one*72-intro32Eye;
            float along=Vector2.Dot(d,intro32Forward);
            float side=Mathf.Abs(d.x*intro32Forward.y-d.y*intro32Forward.x);
            bool front=along>=-102&&side<=102+along*.75f;
            float gap=Gap2(key,intro32Eye);
            bool near=Distance(key,previous)<=2||Distance(key,Cell(intro32Foot))<=1||front&&gap<300*300;
            return gap+(front?0:1000000)+(near?0:2000000);
        }
        bool IntroFill36(){
            long start=Load13.Begin();
            bool done=Fill18(Time.realtimeSinceStartupAsDouble+.002);
            Load13.End(Load13.IntroFill,start);
            return done;
        }
        // Only the loader sees the new center before the cut.
        void Intro32Step(){
            var visible=previous;
            previous=intro32Ring;
            try{
                bool contacts=StreamRingCore(intro32Center,Cell(intro32Center),false,false);
                Intro32Count=Window-unfilled;
                bool lake=Data.lake27!=null&&(intro32Center-lake27Middle).sqrMagnitude<Lake27Near*Lake27Near;
                intro32Settled=contacts&&unfilled==intro32Held&&retiring.Count==intro32Held&&jobs.Count==0
                    &&active.TryGetValue(Cell(intro32Foot),out var block)&&block.contact!=null
                    &&active.ContainsKey(Cell(intro32Eye))&&(!lake||intro32Pin.HasValue||Lake27Ready)
                    &&(intro32Settled||IntroFill36());
                bool ridgeReady=pendingRidge!=null?ridgeCell==previous&&pendingRidge.IsCompleted
                    :ridgePublished31&&intro32PublishedCell==previous;
                Intro32Ready=Intro32Waiting&&intro32Settled&&ridgeReady;
            }finally{
                intro32Ring=previous;
                if(Intro32Waiting)previous=visible;
            }
        }
        internal void Intro32Cut(){
            Patches21Stop();
            previous=intro32Ring;
            long start=Load13.Begin();
            if(pendingRidge!=null)PublishHorizon(previous);
            Load13.End(Load13.IntroRidge,start);
            Intro32View=intro32Center;
            intro32Pin=null;
            intro32Held=0;
            Intro32Waiting=Intro32Returning=Intro32Ready=false;
        }
        internal bool Intro32HomeReady(Vector2 at)=>previous==Cell(at)&&active.Count==Window&&Queued==0&&Switch30Ground(at)
            &&pendingRidge==null&&ridgePublished31&&intro32PublishedCell==previous;
        internal void Intro32Release(){
            if(intro32Memory.Valid)intro32Memory.Dispose();
            if(!Intro32On)return;
            previous=intro32Ring;
            intro32Pin=null;
            intro32Held=0;
            Intro32On=Intro32Waiting=Intro32Returning=Intro32Ready=intro32Settled=false;
            Intro32Count=0;
            while(packets.Count>MaxReads+1)packets.Pop();
        }
    }
}
