using System;
using System.Diagnostics;

// Main-thread load timers for the streaming probe (-streamProbe). Keep frame slicing in every build.
namespace Amherst {
    internal static class Load13 {
        // Only while loading. Each step finishes a whole object or pose before we can yield.
        internal static System.Collections.IEnumerator Slices31(string stage,System.Collections.IEnumerable steps){
            double start=UnityEngine.Time.realtimeSinceStartupAsDouble,peak=0,work=0;
            int frames=1;
            foreach(var step in steps){
                double cost=UnityEngine.Time.realtimeSinceStartupAsDouble-start;
                if(cost<.006)continue;
                peak=Math.Max(peak,cost);work+=cost;frames++;
                yield return null;
                start=UnityEngine.Time.realtimeSinceStartupAsDouble;
            }
            double last=UnityEngine.Time.realtimeSinceStartupAsDouble-start;
            if(Valley.Testing)UnityEngine.Debug.Log($"AMHERST {stage}31 frames={frames} peak={Math.Max(peak,last)*1000:F2}ms work={(work+last)*1000:F1}ms");
        }
        internal const int Ring=0,Retire=1,Attach=2,Detail=3,Horizon=4,Night=5,Folk=6,Traffic=7,Kerbside=8,Roadwear=9,
            Nature=10,Errands=11,CellHooks=12,FabricStream=13,FabricPublish=14,FabricKit=15,Stream=16,Draw=17,Tick=18,Late=19,SysTick=20,SysLate=32,
            FolkRaster=44,FolkCrowd=45,FolkFurnish=46,FolkAnchors=47,FolkRag=48,FolkStep=49,FolkPublish=50,
            ColliderGround=51,ColliderDeck=52,
            // The parts of draw-total, in the order of Neighborhood.Draw.
            DrawPlants=53,DrawForest=54,DrawHomes=55,DrawSkyline=56,DrawCars=57,DrawLots=58,DrawGrove=59,DrawWayside=60,DrawKit=61,DrawFleet=62,
            DrawShadows=63,DrawNight=64,DrawFolk=65,DrawTraffic=66,DrawKerbside=67,DrawRoadwear=68,DrawNature=69,DrawErrands=70,
            DrawFabric=71,DrawHomeLight=72,DrawBounce=73,DrawTrees=74,DrawBatches=75,PatchWait=76,
            // The parts of attach, in the order of Neighborhood.Attach, and of a cell of SolidWorld.
            AttachGround=77,AttachShore=78,AttachRoads=79,AttachMesh=80,AttachThings=81,AttachTrees=82,AttachPages=83,AttachBlit=84,
            AttachStand=85,SolidCell=86,SolidPieces=87,SolidFaces=88,SolidFrame=89,
            // Baked ground: everything about it in a frame, and the part in which the main thread waits for a worker.
            ContactAll=90,ContactWait=91,FlightStart=92,FlightFloor=93,FlightArrive=94,FlightReset=95,FlightRepair=96,
            Lake=97,RoomStart=98,RoomPart=99,RoomSeat=100,Resource=101,IntroFill=102,IntroRidge=103,IntroPlace=104,
            FabricCopy=105,FabricPaint=106,FabricStand=107,FabricFinish=108,GroundMesh=109,GroundMaps=110,
            Prepare44=111,Stand44=112,Vehicle44=113,Coat44=114,Traveler44=115,Traffic44=116,Pose44=117,
            Finish44=118,ResetWorld44=119,ResetLife44=120,ResetFolk44=121,ResetTraffic44=122,
            ResetAudio44=123,ResetPlay44=124,ResetJobs44=125,Arrival72=126,Cars75=127,
            Hitch130Glass=128,Hitch130Wait=129,Hitch130Scan=130,Hitch130Retire=131,Hitch130Destroy=132,
            Hitch130Activate=133,Hitch130Fittings=134,Hitch130Ask=135,Hitch130Shops=136,Hitch130Small=137,
            Hitch130Pool=138,Hitch130Fill=139,Hitch130Grass=140,Hitch130Under=141,Hitch130Life=142,
            Hitch130Director=143,Hitch130Cars=144,Hitch130Disputes=145,Hitch130Heads=146,Hitch130Crowd=147,
            Hitch130Stream=148,Hitch130GrassTake=149,Hitch130UnderTake=150,Hitch130PublishWork=151,
            Hitch130NewBuffer=152,Hitch130SmallNew=153,Hitch130Queue=154,Hitch130ColdKit=155,Hitch130Pending=156,
            Hitch130Backlog=157,Hitch130Covered=158,Hitch130Uncovered=159,
            Hitch131Early=160,Hitch131Control=161,Hitch131Car=162,Hitch131Walker=163,Hitch131View=164,
            Hitch131After=165,Hitch131Roads=166,Hitch131HudBefore=167,Hitch131HudAfter=168,
            Hitch131Front=169,Hitch131Upload=170,Hitch131Garage=171,Hitch131Soles=172,
            Steps268Trim=173,Steps268Posts=174,Steps268Wayside=175,Steps268Roots=176,
            Steps268Yard=177,Steps268Lots=178,Steps268River=179,Steps268Footprints=180,
#if AMHERST_TESTS
            Flight259ToStream=181,Flight259Apron=182,Flight259Gather=183,Flight259Publish=184,
            Flight259Paving=185,Flight259Renderer=186,Flight259Scan=187,Flight259Resume=188,
            Flight301Solid=189,Flight301Take=190,Flight301Beds=191,Flight301Fronts=192,
            Flight301Walks=193,Flight301Park=194,Flight301Lots=195,Flight301Gather=196,
            Flight301Litter=197,Flight301Cover=198,Flight301Routine=199,Flight301Outfits=200,
            Begin312=201,Input312=202,Advance312=203,Menus312=204,Track312=205,Survey312=206,Props325=207,
            Clear312=208,Trace312=209,Stream312=210,Sites312=211,Spawn312=212,Publish312=213,Place312=214,Count=215;
#else
            Count=181;
#endif
#if AMHERST_TESTS
        internal static readonly string[] Names={"ring","retire","attach","ground-page","horizon","night-cell","folk-cell","traffic-cell",
            "kerbside-cell","roadwear-cell","nature-cell","errands-cell","cell-hooks","fabric-stream","fabric-publish","fabric-kitmesh",
            "stream-total","draw-total","tick-total","late-total",
            "tick-light","tick-night","tick-folk","tick-traffic","tick-carfeel","tick-audio","tick-kerbside","tick-roadwear","tick-nature","tick-play","tick-errands","tick-missions",
            "late-light","late-night","late-folk","late-traffic","late-carfeel","late-audio","late-kerbside","late-roadwear","late-nature","late-play","late-errands","late-missions",
            "folk-raster","folk-crowd","folk-furnish","folk-anchors","folk-rag","folk-step","folk-publish","collider-ground","collider-deck",
            "draw-plants","draw-forest","draw-homes","draw-skyline","draw-cars","draw-lots","draw-grove","draw-wayside","draw-kit","draw-fleet",
            "draw-shadows","draw-night","draw-folk","draw-traffic","draw-kerbside","draw-roadwear","draw-nature","draw-errands",
            "draw-fabric","draw-homelight","draw-bounce","draw-trees","draw-batches","patch-wait",
            "attach-ground","attach-shore","attach-roads","attach-mesh","attach-things","attach-trees","attach-pages","attach-blit",
            "attach-stand","solid-cell","solid-pieces","solid-faces","solid-frame","contact-all","contact-wait",
            "flight-start","flight-floor","flight-arrive","flight-reset","flight-repair",
            "lake","room-start","room-part","room-seat","resource","intro-fill","intro-ridge","intro-place",
            "fabric-copy","fabric-paint","fabric-stand","fabric-finish","ground-mesh","ground-maps",
            "prepare","stand","vehicle","coat","traveler","traffic","pose","finish",
            "reset-world","reset-life","reset-folk","reset-traffic","reset-car-audio","reset-play","reset-jobs","arrival72","vehicle-sounds",
            "glass","wait","scan","retireFabric","destroy","activate","fittings68","ask","shops","small","pool","fill",
            "grass","under","life","director","cars","disputes","heads","crowd","streamWall","grassTake","underTake",
            "uploadOther","newBuffer","newSmall","queued","coldKit","pending","backlog","farCovered","uncovered",
            "before-controls","frame-to-hooks","vehicle-pose","walker-door-start","finish-walk-camera",
            "camera-to-late","street-roads","late-to-gear-hud","late-after-gear-hud",
            "pit-shop-fronts","landmark-upload","garage-ground","footing-to-aim",
            "attach-trim","attach-posts","attach-wayside","attach-roots",
            "attach-yard","attach-lots","attach-river","attach-footprints"
            ,"late-to-stream","door-apron","solid-gather","solid-publish","paving-buffers","paving-renderer",
            "Step162Aprons-scan","Switch30Run-MoveNext",
            "flight-solid","nature-take","nature-beds","yard-fronts","yard-walks","folk-park","lots-stream","lots-gather",
            "nature-litter","nature-cover","folk-routine","folk-outfits",
            "controls-begin","switch-input","switch-advance","menus-input","track-traffic","flight-road-survey","flight-props",
            "traffic-clear","traffic-trace","traffic-stream-fill","traffic-sites","traffic-spawn","traffic-publish","traffic-place"
        };
        // The cut is inside Switch30Advance. Rank its children once in both reports.
        internal static double Flight312Part(double[] parts,int offset,int k){
            double ms=parts[offset+k];
            if(k==FlightArrive||k==FlightReset)return 0;
            if(k==Input312)ms-=parts[offset+FlightStart];
            if(k==Advance312){
                ms-=parts[offset+FlightArrive]+parts[offset+Flight301Solid]+parts[offset+Survey312]+parts[offset+Props325];
                if(parts[offset+FlightStart]==0)ms-=parts[offset+FlightFloor];
            }
            if(k==ResetTraffic44)
                for(int j=Clear312;j<=Place312;j++)ms-=parts[offset+j];
            return ms;
        }
        static long hitch131Bytes,hitch131Reads,hitch131Cursor,hitch131Arrays;
        static int hitch131Section;
        internal static void Hitch131Read(long bytes,long arrays){
            System.Threading.Interlocked.Add(ref hitch131Arrays,arrays);
            System.Threading.Interlocked.Add(ref hitch131Bytes,bytes);
            System.Threading.Interlocked.Increment(ref hitch131Reads);
        }
        internal static long Hitch131Arrays=>System.Threading.Interlocked.Read(ref hitch131Arrays);
        internal static long Hitch131Bytes=>System.Threading.Interlocked.Read(ref hitch131Bytes);
        internal static long Hitch131Reads=>System.Threading.Interlocked.Read(ref hitch131Reads);

        // These boundaries live in different components. Skip a missing boundary on paused frames.
        internal static void Hitch131Start(int part,long stamp){
            hitch131Section=part;hitch131Cursor=stamp;
        }
        internal static void Hitch131Step(int part,int next,long stamp=0){
            if(!Hitch130Active||hitch131Section!=part)return;
            if(stamp==0)stamp=Stopwatch.GetTimestamp();
            Ms[part]+=(stamp-hitch131Cursor)*Scale;Calls[part]++;
            Hitch131Start(next,stamp);
        }
        internal static bool Hitch130Active;
        static readonly long[] hitch130Start=new long[Count],hitch130Cycles=new long[Count];
        internal static readonly double[] Hitch130Cpu=new double[Count];
        static bool Hitch130Clock(int k)=>k==Hitch130Stream||k==Hitch130Grass||k==Hitch130Under;
        [Conditional("AMHERST_TESTS")]
        internal static void Hitch130Begin(int k){
            if(!Hitch130Active)return;
            hitch130Start[k]=Stopwatch.GetTimestamp();
            if(Hitch130Clock(k))hitch130Cycles[k]=Cycles();
        }
        [Conditional("AMHERST_TESTS")]
        internal static void Hitch130End(int k){
            if(!Hitch130Active)return;
            if(Hitch130Clock(k))Hitch130Cpu[k]+=(Cycles()-hitch130Cycles[k])*CyclesToMs();
            Ms[k]+=(Stopwatch.GetTimestamp()-hitch130Start[k])*Scale;
            Calls[k]++;
        }
        [Conditional("AMHERST_TESTS")]
        internal static void Hitch130Count(int k,int n=1){
            if(Hitch130Active)Calls[k]+=n;
        }
        internal static bool On;
        internal static readonly double[] Ms=new double[Count];
        internal static readonly int[] Calls=new int[Count];
        static readonly double Scale=1000.0/Stopwatch.Frequency;
        // Busy: count only the time this thread really had a processor, so that other programs on the computer do not
        // show up as our own work (-threads21Probe). Windows only; elsewhere the ordinary clock.
        internal static bool Busy;
        static double busyScale;
#if UNITY_STANDALONE_WIN
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool QueryThreadCycleTime(IntPtr thread,out ulong cycles);
        internal static long Cycles()=>QueryThreadCycleTime(GetCurrentThread(),out ulong c)?(long)c:0;
        // How many cycles a millisecond has: the best of some short loops that were not interrupted.
        internal static double CyclesToMs(){
            if(busyScale>0)return busyScale;
            double most=0;
            for(int i=0;i<40;i++){
                long t=Stopwatch.GetTimestamp(),c=Cycles(),end=t+Stopwatch.Frequency/1000;
                while(Stopwatch.GetTimestamp()<end){}
                most=Math.Max(most,(Cycles()-c)/((Stopwatch.GetTimestamp()-t)*Scale));
            }
            return busyScale=1/most;
        }
#else
        internal static long Cycles()=>Stopwatch.GetTimestamp();
        internal static double CyclesToMs()=>busyScale=Scale;
#endif
        internal static long Begin()=>On?Busy?Cycles():Stopwatch.GetTimestamp():0;
        // For steps that follow each other: ends one and begins the next.
        internal static void Next(int k,ref long from){
            if(from==0)return;
            End(k,from);from=Begin();
        }
        // Charge the same interval to the page total and its individual step.
        internal static void Steps268Page(int k,ref long from){
            if(from==0)return;
            double before=Ms[AttachPages];
            Next(AttachPages,ref from);
            Ms[k]+=Ms[AttachPages]-before;
            Calls[k]++;
        }
        internal static void End(int k,long from){
            if(from==0)return;
            if(Hitch130Active){
                if(k==Tick){
                    Hitch131Step(Track312,0,from);
                    Hitch131Start(Hitch131Car,Stopwatch.GetTimestamp());
                }else if(k==Late){
                    Hitch131Step(Hitch131After,0,from);
                    Hitch131Start(Flight259ToStream,Stopwatch.GetTimestamp());
                }else if(k==Stream){
                    Hitch131Step(Flight259ToStream,0,from);
                    Hitch131Start(Hitch131Roads,Stopwatch.GetTimestamp());
                }
            }
            Ms[k]+=Busy?(Cycles()-from)*CyclesToMs():(Stopwatch.GetTimestamp()-from)*Scale;Calls[k]++;
        }
        internal static void Clear(){Array.Clear(Ms,0,Count);Array.Clear(Calls,0,Count);}
#else
        internal const bool Hitch130Active=false;
        internal static long Begin()=>0;
        [Conditional("AMHERST_TESTS")] internal static void Next(int k,ref long from){}
        [Conditional("AMHERST_TESTS")] internal static void Steps268Page(int k,ref long from){}
        [Conditional("AMHERST_TESTS")] internal static void End(int k,long from){}
        [Conditional("AMHERST_TESTS")] internal static void Hitch130Begin(int k){}
        [Conditional("AMHERST_TESTS")] internal static void Hitch130End(int k){}
        [Conditional("AMHERST_TESTS")] internal static void Hitch130Count(int k,int n=1){}
#endif
    }
}
