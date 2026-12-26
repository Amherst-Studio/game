using System;
using System.Diagnostics;

// Main-thread load timers for the streaming probe (-streamProbe). Off (one bool test) unless the probe turns it on.
namespace Amherst {
    internal static class Load13 {
        internal const int Ring=0,Retire=1,Attach=2,Detail=3,Horizon=4,Night=5,Folk=6,Traffic=7,Kerbside=8,Roadwear=9,
            Nature=10,Errands=11,CellHooks=12,FabricStream=13,FabricPublish=14,FabricKit=15,Stream=16,Draw=17,Tick=18,Late=19,SysTick=20,SysLate=32,
            FolkRaster=44,FolkCrowd=45,FolkFurnish=46,FolkAnchors=47,FolkRag=48,FolkStep=49,FolkPublish=50,
            ColliderGround=51,ColliderDeck=52,Count=53;
        internal static readonly string[] Names={"ring","retire","attach","ground-page","horizon","night-cell","folk-cell","traffic-cell",
            "kerbside-cell","roadwear-cell","nature-cell","errands-cell","cell-hooks","fabric-stream","fabric-publish","fabric-kitmesh",
            "stream-total","draw-total","tick-total","late-total",
            "tick-light","tick-night","tick-folk","tick-traffic","tick-carfeel","tick-audio","tick-kerbside","tick-roadwear","tick-nature","tick-play","tick-errands","tick-missions",
            "late-light","late-night","late-folk","late-traffic","late-carfeel","late-audio","late-kerbside","late-roadwear","late-nature","late-play","late-errands","late-missions",
            "folk-raster","folk-crowd","folk-furnish","folk-anchors","folk-rag","folk-step","folk-publish","collider-ground","collider-deck"};
        internal static bool On;
        internal static readonly double[] Ms=new double[Count];
        internal static readonly int[] Calls=new int[Count];
        static readonly double Scale=1000.0/Stopwatch.Frequency;
        internal static long Begin()=>On?Stopwatch.GetTimestamp():0;
        internal static void End(int k,long from){
            if(from==0)return;
            Ms[k]+=(Stopwatch.GetTimestamp()-from)*Scale;Calls[k]++;
        }
        internal static void Clear(){Array.Clear(Ms,0,Count);Array.Clear(Calls,0,Count);}
    }
}
