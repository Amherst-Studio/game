#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // -amherstTest -detail -trafficProbe [-probeShort]
    // Parks the player beside busy junctions under a fixed overhead camera and
    // measures the living traffic every frame, reporting once a second.
    public sealed partial class Homecoming
    {
        // Probe only: heap growth and worst time of each part of the step.
        static readonly string[] partNames={"density","retire","spawn","plan","drive","publish"};
        readonly long[] partBytes=new long[6];
        readonly double[] partWorst=new double[6];
        // The same, counting this thread only: other systems' threads do not show.
        readonly long[] partMine=new long[6];
        long markBytes,markTime,markMine;
        int markCollections;
        partial void Mark(int part){
            if(!probing)return;
            long bytes=System.GC.GetTotalMemory(false),time=System.Diagnostics.Stopwatch.GetTimestamp();
            long mine=System.GC.GetAllocatedBytesForCurrentThread();
            partMine[part]+=mine-markMine;markMine=mine;
            partBytes[part]+=System.Math.Max(0,bytes-markBytes);
            partWorst[part]=System.Math.Max(partWorst[part],(time-markTime)*1000.0/System.Diagnostics.Stopwatch.Frequency);
            markBytes=bytes;markTime=time;
        }
        long tickBytes,tickBegan;
        partial void TrafficTimed(){
            tickBytes=probing?System.GC.GetTotalMemory(false):0;tickBegan=System.Diagnostics.Stopwatch.GetTimestamp();
            if(probing){markMine=System.GC.GetAllocatedBytesForCurrentThread();markBytes=tickBytes;markTime=tickBegan;markCollections=System.GC.CollectionCount(0);}
        }
        partial void TrafficTimedEnd(){
            double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-tickBegan)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            probeTicks++;probeTickSum+=ms;if(ms>probeTickMax&&probeTicks>60)probeTickMax=ms;
            if(probing){
                probeBytes+=System.Math.Max(0,System.GC.GetTotalMemory(false)-tickBytes);
                if(ms>2)probeSlow++;
                if(ms>10){
                    probeVerySlow++;
                    if(probeVerySlow<=12)Debug.Log($"AMHERST traffic probe slow tick {ms:F1} ms, collections {System.GC.CollectionCount(0)-markCollections}");
                }
            }
        }
        double probeTickSum,probeTickMax;
        long probeTicks,probeBytes,probeSlow,probeVerySlow;
        bool probing;
        IEnumerator LivingTrafficProbe(){
            Require(testing,"traffic probe needs test mode");
            Directory.CreateDirectory(TestFolder);
            mute=true;page=0;
            float saved=Time.captureDeltaTime;
            Time.captureDeltaTime=1f/30;
            yield return Settle(10);
            Require(Living,"living traffic is not running");
            // The second-pass measurements, each run by its own extra flag.
            bool seeing=Valley.Has("-trafficView"),costing=Valley.Has("-trafficCost"),hitting=Valley.Has("-trafficSolid"),counting=Valley.Has("-trafficAlloc");
            if(seeing||costing||hitting||counting){
                if(counting){Place(new Vector2(-398,1500),0);Valley.RequestHour(17.5f,true);yield return Settle(20);ProbeAllocation();}
                if(seeing)yield return ProbeView();
                if(hitting)yield return ProbeSolid();
                if(costing){Time.captureDeltaTime=0;yield return ProbeCost();}
                Time.captureDeltaTime=saved;
                Debug.Log("AMHERST traffic probe finished");
                yield break;
            }
            // Narrow country roads: do two cars get past each other, and do they stay on the pavement?
            if(Valley.Has("-trafficNarrow")){
                yield return ProbeNarrow("harkness",new Vector2(3422.9f,1828.6f),20);
                yield return ProbeNarrow("roosevelt",new Vector2(-2663.4f,-351.5f),20);
                yield return ProbeNarrow("rocky-hill",new Vector2(-1914.5f,1815.2f),20);
                yield return ProbeNarrow("knightly",new Vector2(-3212.6f,-820.3f),20);
                yield return ProbeNarrow("pratt-corner",new Vector2(3404.7f,-3031.5f),20);
                yield return ProbeNarrow("rifle-range",new Vector2(1792.8f,-490),20);
                Time.captureDeltaTime=saved;
                Debug.Log("AMHERST traffic probe finished");
                yield break;
            }
            bool brief=Valley.Has("-probeShort");
            probing=true;
            long counter=GC.GetTotalMemory(false);
            var sample=new byte[100000];
            Debug.Log("AMHERST traffic probe allocation counter saw "+(GC.GetTotalMemory(false)-counter)+" bytes for "+sample.Length);
            counter=GC.GetAllocatedBytesForCurrentThread();
            sample=new byte[100000];
            Debug.Log("AMHERST traffic probe thread counter saw "+(GC.GetAllocatedBytesForCurrentThread()-counter)+" bytes for "+sample.Length);
            yield return ProbeWalker();
            yield return ProbeStops(new Vector2(-905,908),brief?30:70);
            yield return ProbeAt("eastman",new Vector2(-54,-944),17.5f,brief?30:90);
            yield return ProbeAt("downtown",new Vector2(-398,1585),8,brief?30:90);
            yield return ProbeAt("route9",new Vector2(-2941,3571),17,brief?20:60);
            yield return ProbeAt("downtown-noon",new Vector2(-398,1585),12,brief?10:30);
            yield return ProbeAt("downtown-night",new Vector2(-398,1585),3,brief?10:40);
            Time.captureDeltaTime=saved;
            Debug.Log(FormattableString.Invariant($"AMHERST traffic probe cost ticks {probeTicks} mean {probeTickSum/Math.Max(1,probeTicks):F3} ms max {probeTickMax:F3} ms heap growth {probeBytes} bytes, ticks over 2 ms {probeSlow} over 10 ms {probeVerySlow}"));
            for(int i=0;i<partNames.Length;i++)
                Debug.Log(FormattableString.Invariant($"AMHERST traffic probe part {partNames[i]} heap growth {partBytes[i]} bytes this thread {partMine[i]} worst {partWorst[i]:F2} ms"));
            Debug.Log("AMHERST traffic probe finished");
        }
        // Traffic by the width of its road, all within 400 m: how far bodies reach past the pavement, and the air between
        // two cars that meet. Cars that turn at a crossing are left out.
        IEnumerator ProbeNarrow(string name,Vector2 at,int seconds){
            Valley.RequestHour(17,true);Valley.RequestWeather(0,true);
            Place(at,0);yield return Settle(8);
            var over=new float[3];var time=new int[3];var outside=new int[3];var air=new[]{99f,99f,99f};var meets=new HashSet<long>();int hits=0,stuck=0;var words="";
            var side=new List<(Neighbor car,float side,float half,Vector2 way)>();
            for(int f=0;f<seconds*30;f++){
                yield return null;
                side.Clear();
                foreach(var c in traffic){
                    if(c.curving||(c.lane-player).sqrMagnitude>160000)continue;
                    var road=c.road;float best=float.PositiveInfinity,off=0,half=0;Vector2 way=default;
                    for(int j=1;j<road.points.Length;j++){
                        var a=road.points[j-1];var ab=road.points[j]-a;float t=Mathf.Clamp01(Vector2.Dot(c.lane-a,ab)/Mathf.Max(.001f,ab.sqrMagnitude));
                        var d=c.lane-a-t*ab;if(d.sqrMagnitude>=best)continue;
                        best=d.sqrMagnitude;off=d.magnitude;way=ab.normalized;
                        half=road.widths==null?WorldData.HalfWidths[road.type]:.5f*Mathf.Lerp(road.widths[j-1],road.widths[j],t);
                    }
                    side.Add((c,off,half,way));
                    int k=half<2.5f?0:half<3.5f?1:2;float past=off+BodyWidth(c)*.5f-half;
                    time[k]++;if(past>.05f)outside[k]++;
                    if(past>over[k]){over[k]=past;if(k<2)words=FormattableString.Invariant($"{road.name} type {c.type} width {BodyWidth(c):F2} side {off:F2} half {half:F2} at {c.lane.x:F0} {c.lane.y:F0}");}
                    if(c.stuck>25)stuck++;
                }
                for(int i=0;i<side.Count;i++)for(int j=i+1;j<side.Count;j++){
                    var(a,_,h,way)=side[i];var b=side[j].car;
                    if(a.road!=b.road||a.deck!=b.deck||Vector2.Dot(a.forward,b.forward)>-.8f)continue;
                    var rel=b.lane-a.lane;
                    if(Mathf.Abs(Vector2.Dot(rel,way))>(BodyLength(a)+BodyLength(b))*.5f)continue;
                    float gap=Mathf.Abs(rel.x*way.y-rel.y*way.x)-(BodyWidth(a)+BodyWidth(b))*.5f;int k=h<2.5f?0:h<3.5f?1:2;
                    air[k]=Mathf.Min(air[k],gap);if(gap<0)hits++;
                    meets.Add(((long)Mathf.Min(a.uid,b.uid)<<32)|(uint)Mathf.Max(a.uid,b.uid));
                }
            }
            for(int k=0;k<3;k++)if(time[k]>0)Debug.Log(FormattableString.Invariant($"AMHERST traffic narrow {name} {(k==0?"under 5 m":k==1?"5 to 7 m":"wider")}: car pictures {time[k]}, past the pavement {100f*outside[k]/time[k]:F1} % worst {over[k]:F2} m, least air between meeting cars {(air[k]>90?"none met":air[k].ToString("F2",System.Globalization.CultureInfo.InvariantCulture))}"));
            Debug.Log(FormattableString.Invariant($"AMHERST traffic narrow {name} meetings {meets.Count}, pictures with cars inside each other {hits}, stuck {stuck}; worst: {words}"));
        }
        // Many steps inside one frame, so that nothing else on the main thread
        // runs between the two readings. Other threads can still add to them.
        void ProbeAllocation(){
            for(int round=1;round<=4;round++){
                int spawned=spawnedCars,collections=GC.CollectionCount(0);
                long before=GC.GetTotalMemory(false);
                for(int i=0;i<300;i++)TrafficTick(1f/30);
                long grew=GC.GetTotalMemory(false)-before;
                Debug.Log(FormattableString.Invariant($"AMHERST traffic probe allocation round {round} steps 300 heap growth {grew} bytes spawned {spawnedCars-spawned} cars {traffic.Count} collections {GC.CollectionCount(0)-collections}"));
            }
        }
        // Put a person on the road ahead of a moving car, then take them away.
        // The people are published anew every frame, so the test's person goes in with them (FolkPublish).
        IEnumerator ProbeWalker(){
            Valley.RequestHour(12,true);
            yield return Settle(3);
            Place(new Vector2(-398,1500),0);
            walking=true;parked=player+new Vector2(300,300);
            int tried=0,passed=0;
            for(int frame=0;frame<30*90&&tried<6;frame++){
                yield return null;
                Neighbor car=null;
                for(int i=0;i<traffic.Count&&car==null;i++){
                    var c=traffic[i];
                    if(c.speed<6||c.curving||c.planned&&ToNode(c)<50||(c.lane-player).sqrMagnitude<60*60||(c.lane-player).sqrMagnitude>220*220)continue;
                    bool clear=true;
                    for(int j=0;j<traffic.Count;j++){
                        var rel=traffic[j].lane-c.lane;
                        if(j!=i&&rel.sqrMagnitude<45*45&&Vector2.Dot(rel,c.forward)>0){clear=false;break;}
                    }
                    if(clear)car=c;
                }
                if(car==null)continue;
                tried++;
                int slot=traffic.IndexOf(car),uid=car.uid;
                TracePath(car,slot);
                var at=pathPoint[slot*PathSteps+8];
                float from=car.speed;
                probeWalker=new Valley.Walker{map=at,pos=data.World(at),crossing=true};probeWalks=true;
                float closest=float.PositiveInfinity,stoppedAt=-1;
                for(int f=0;f<30*7&&car.uid==uid&&traffic.Contains(car);f++){
                    yield return null;
                    float d=Vector2.Distance(car.lane,at);
                    closest=Mathf.Min(closest,d);
                    if(car.speed<.1f&&stoppedAt<0)stoppedAt=d;
                }
                probeWalks=false;
                for(int f=0;f<30*4;f++)yield return null;
                if(stoppedAt>0&&closest>3&&car.speed>1)passed++;
                Debug.Log(FormattableString.Invariant($"AMHERST traffic probe walker {tried} from {from:F1} m/s placed {Vector2.Distance(at,at-car.forward*24):F0} m ahead stopped at {stoppedAt:F2} m closest {closest:F2} m speed 4 s after leaving {car.speed:F1}"));
                frame+=30*11;
            }
            Debug.Log($"AMHERST traffic probe walker summary stopped-and-restarted {passed} of {tried}");
        }
        // Count how many cars come to rest before entering an all-way stop.
        IEnumerator ProbeStops(Vector2 near,int seconds){
            int node=-1;float best=float.PositiveInfinity;
            for(int i=0;i<roadNodes.Length;i++){
                if(roadNodes[i].legs<4)continue;
                float d=(roadNodes[i].point-near).sqrMagnitude;
                if(d<best){best=d;node=i;}
            }
            var centre=roadNodes[node].point;
            Valley.RequestHour(8,true);
            yield return Settle(3);
            Place(centre+new Vector2(12,12),0);
            walking=true;parked=centre+new Vector2(300,300);
            HoldCamera(data.World(centre+new Vector2(4,28),32),data.World(centre,0),55);
            var lowest=new Dictionary<int,float>();var seenAt=new Dictionary<int,float>();var done=new HashSet<int>();
            int entered=0,rested=0,together=0;
            for(int f=0;f<seconds*30;f++){
                yield return null;
                int inside=0;
                for(int i=0;i<traffic.Count;i++){
                    var c=traffic[i];
                    float d=Vector2.Distance(c.lane,centre);
                    if(d<6)inside++;
                    if(done.Contains(c.uid)||d>30||Vector2.Dot(centre-c.lane,c.forward)<0)continue;
                    if(!seenAt.ContainsKey(c.uid))seenAt[c.uid]=d;
                    if(d>6){
                        lowest[c.uid]=lowest.TryGetValue(c.uid,out var low)?Mathf.Min(low,c.speed):c.speed;
                    }else if(lowest.TryGetValue(c.uid,out var low)){
                        done.Add(c.uid);entered++;if(low<.5f)rested++;
                        else Debug.Log(FormattableString.Invariant($"AMHERST traffic probe rolled through uid {c.uid} lowest {low:F1} first seen {seenAt[c.uid]:F1} m from node, road {c.road.id} curving {c.curving}"));
                    }
                }
                together=Mathf.Max(together,inside);
                if(f==seconds*15){
                    yield return new WaitForEndOfFrame();
                    SaveView("probe-allway.png");
                }
            }
            Debug.Log(FormattableString.Invariant($"AMHERST traffic probe all-way {centre.x:F0} {centre.y:F0} seconds {seconds} entered {entered} came-to-rest-first {rested} most-within-6m {together}"));
            ReleaseCamera();
        }
        IEnumerator ProbeAt(string name,Vector2 junction,float hour,int seconds){
            // Snap to the nearest mapped junction node.
            int node=-1;float best=float.PositiveInfinity;
            for(int i=0;i<roadNodes.Length;i++){
                if(roadNodes[i].legs<3)continue;
                float d=(roadNodes[i].point-junction).sqrMagnitude;
                if(d<best){best=d;node=i;}
            }
            var centre=roadNodes[node].point;
            Valley.RequestHour(hour,true);Valley.RequestWeather(0,true);
            yield return Settle(3);
            var stand=centre+new Vector2(14,16);
            Place(stand,0);
            yield return Settle(8);
            parkFloor=null;parked=centre+new Vector2(300,300);walking=true;cruise=hood=onFootView=false;speed=0;
            HoldCamera(data.World(centre+new Vector2(4,30),38),data.World(centre,0),55);
            yield return null;
            countAt=centre;countRadius=30;
            wentStraight=wentLeft=wentRight=0;
            var last=new Dictionary<int,Vector2>();
            int tight=0,overlapFrames=0,worstOverlap=0,snaps=0,maxCars=0,approaching=0,frames=0;
            float worstGap=float.PositiveInfinity,sumCars=0,sumSpeed=0,sumStopped=0;
            for(int second=1;second<=seconds;second++){
                float gap=float.PositiveInfinity,mean=0;
                int stopped=0,near=0,pairsNow=0;
                for(int f=0;f<30;f++){
                    yield return null;
                    frames++;
                    int pairs=0;
                    for(int i=0;i<traffic.Count;i++){
                        var a=traffic[i];
                        if(last.TryGetValue(a.uid,out var was)&&Vector2.Distance(was,a.lane)>a.speed/30f*1.6f+.12f){
                            snaps++;
                            if(snaps<=8)Debug.Log(FormattableString.Invariant($"AMHERST traffic probe snap {Vector2.Distance(was,a.lane):F2} m speed {a.speed:F1} road {a.road.id} curving {a.curving} at {a.lane.x:F1} {a.lane.y:F1}"));
                        }
                        last[a.uid]=a.lane;
                        for(int j=i+1;j<traffic.Count;j++){
                            var b=traffic[j];
                            if(a.deck!=b.deck)continue;
                            var rel=b.lane-a.lane;
                            if(Overlap(a.lane,a.forward,BodyLength(a),BodyWidth(a),b.lane,b.forward,BodyLength(b),BodyWidth(b)))pairs++;
                            if(Vector2.Dot(a.forward,b.forward)>.9f&&Mathf.Abs(rel.x*a.forward.y-rel.y*a.forward.x)<1.5f&&rel.sqrMagnitude<900){
                                float bumper=Mathf.Abs(Vector2.Dot(rel,a.forward))-(BodyLength(a)+BodyLength(b))*.5f;
                                gap=Mathf.Min(gap,bumper);
                                if(bumper<.8f&&++tight<=4)Debug.Log(FormattableString.Invariant($"AMHERST traffic probe tight {bumper:F2} m side {Mathf.Abs(rel.x*a.forward.y-rel.y*a.forward.x):F2} speeds {a.speed:F1}/{b.speed:F1} roads {a.road.id}/{b.road.id} curving {a.curving}/{b.curving}"));
                            }
                        }
                    }
                    if(pairs>0)overlapFrames++;
                    worstOverlap=Mathf.Max(worstOverlap,pairs);pairsNow=Mathf.Max(pairsNow,pairs);
                    if(Traffic.Approaching(centre,40))approaching++;
                }
                for(int i=0;i<traffic.Count;i++){
                    var c=traffic[i];
                    mean+=c.speed;
                    if(c.speed<.3f)stopped++;
                    if((c.lane-centre).sqrMagnitude<40*40)near++;
                }
                int within=0;
                for(int i=0;i<traffic.Count;i++)if((traffic[i].lane-player).sqrMagnitude<300*300)within++;
                mean/=Mathf.Max(1,traffic.Count);
                maxCars=Mathf.Max(maxCars,traffic.Count);
                sumCars+=within;sumSpeed+=mean;sumStopped+=stopped;
                worstGap=Mathf.Min(worstGap,gap);
                Debug.Log(FormattableString.Invariant($"AMHERST traffic probe {name} t {second} hour {Valley.Hour:F1} cars {traffic.Count} within300 {within} target {trafficTarget} junction40 {near} mingap {(float.IsInfinity(gap)?-1:gap):F2} overlaps {pairsNow} stopped {stopped} mean {mean:F1} straight {wentStraight} left {wentLeft} right {wentRight}"));
                if(second==20||second==seconds){
                    yield return new WaitForEndOfFrame();
                    SaveView("probe-"+name+"-"+second+".png");
                }
                // A car standing for a long time points at a deadlock.
                if(second%15==0)for(int i=0;i<traffic.Count;i++){
                    var c=traffic[i];
                    if(c.stuck>25&&(c.lane-centre).sqrMagnitude<80*80)
                        Debug.Log(FormattableString.Invariant($"AMHERST traffic probe stuck {c.stuck:F0}s uid {c.uid} at {c.lane.x-centre.x:F1} {c.lane.y-centre.y:F1} dir {c.forward.x:F2} {c.forward.y:F2} holding {c.holding} want {c.want} gone {c.gone} curving {c.curving} waits {c.waitReason62} uid {c.waitUid62} move {c.manners22.move} shift {c.manners22.shift:F2} duty {c.duty22} passing {c.manners22.passing}"));
                }
            }
            Debug.Log(FormattableString.Invariant($"AMHERST traffic probe summary {name} node {centre.x:F1} {centre.y:F1} seconds {seconds} within300 mean {sumCars/seconds:F1} max {maxCars} mingap {worstGap:F2} overlapframes {overlapFrames} worstpairs {worstOverlap} snaps {snaps} stopped mean {sumStopped/seconds:F1} speed {sumSpeed/seconds:F1} straight {wentStraight} left {wentLeft} right {wentRight} approachingframes {approaching}/{frames} spawned {spawnedCars} retired {retiredCars}"));
            Debug.Log(FormattableString.Invariant($"AMHERST traffic probe cost after {name}: ticks {probeTicks} mean {probeTickSum/Math.Max(1,probeTicks):F3} ms max {probeTickMax:F3} ms allocated {probeBytes} bytes"));
            ReleaseCamera();
            countRadius=float.PositiveInfinity;
        }
    }
}
#endif
