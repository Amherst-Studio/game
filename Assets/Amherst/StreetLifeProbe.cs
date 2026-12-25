using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // -amherstTest -detail -lifeProbe [-lifeCount] [-lifeMotion] [-lifeCost] [-lifeDrive]
    // People and cars round the player, things they walk through, and what it costs.
    // Run it again with -nostreetlife for the same numbers without the additions.
    public sealed partial class Homecoming
    {
        static readonly (string name,float x,float z,float tx,float tz)[] lifePlaces={
            ("downtown",-389.5f,1568,-392,1500),
            ("campus",-998,140,-998,115),
            ("college",-201,2112,-190,2140),
            ("plaza",-2560,3560,-2600,3610),
            ("residential",670,-1040,640,-1040),
            ("lane",-619.5f,1095,-628.5f,1056)};

        IEnumerator LifeProbe(){
            Require(testing,"life probe needs test mode");
            Directory.CreateDirectory(TestFolder);
            mute=true;page=0;
            if(auditTarget==null){auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);lens.targetTexture=auditTarget;}
            bool all=!Valley.Has("-lifeCount")&&!Valley.Has("-lifeMotion")&&!Valley.Has("-lifeCost")&&!Valley.Has("-lifeDrive");
            yield return Settle(20);
            float step=Time.captureDeltaTime;
            if(all||Valley.Has("-lifeCount")){
                Time.captureDeltaTime=1f/30;
                foreach(var place in lifePlaces)foreach(float hour in new[]{8f,12f,17.5f,21f}){
                    yield return LifeStand(place,hour,0);
                    yield return LifeCount(place.name+" "+hour,90);
                    Debug.Log($"AMHERST life doing {place.name} {hour}: {LifeStats()}");
                    if(hour==12f)for(int i=0,shown=0;i<folks.Length&&shown<4;i++)if(folks[i].alive&&(folks[i].state==FolkState.Sitting||folks[i].act==Doing.Phone)){
                        var d=Direction(folks[i].heading);shown++;
                        Debug.Log($"AMHERST life at {place.name} {folks[i].state} {folks[i].act} {folks[i].map.x:F1},{folks[i].map.y:F1} facing {d.x:F2},{d.y:F2}");
                    }
                }
                yield return LifeStand(lifePlaces[0],12,2);
                yield return LifeCount("downtown-rain 12",90);
                LifeStops();
            }
            if(all||Valley.Has("-lifeMotion")){
                Time.captureDeltaTime=1f/30;
                foreach(var (i,hour) in new[]{(0,17.5f),(1,10f),(2,12f)}){
                    yield return LifeStand(lifePlaces[i],hour,0);
                    yield return LifeMotion(lifePlaces[i].name,70);
                }
            }
            Time.captureDeltaTime=0;
            if(all||Valley.Has("-lifeCost")){
                foreach(int i in new[]{0,1}){
                    yield return LifeStand(lifePlaces[i],17.5f,0);
                    yield return LifeCost(lifePlaces[i].name,600);
                }
            }
            if(all||Valley.Has("-lifeDrive")){
                yield return LifeStand(("drive",-389.5f,1760,-389.5f,1700),17.5f,0);
                yield return LifeDrive();
            }
            Time.captureDeltaTime=step;
            Debug.Log("AMHERST life probe passed");
        }
        bool LifeSeated(int i)=>folks[i].state==FolkState.Sitting;
        string LifeStats(){
            int sit=0,talk=0,phone=0,bus=0,pair=0,run=0;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive)continue;
                if(f.state==FolkState.Sitting)sit++;else if(f.act==Doing.Talk)talk++;else if(f.act==Doing.Phone)phone++;else if(f.act==Doing.Bus)bus++;
                if(f.lead>=0)pair++;if(f.jogger)run++;
            }
            return $"| sit {sit} talk {talk} phone {phone} bus {bus} pairs {pair} runners {run} | parked drawn {parkedNear.Count} slots {parkedSlots} cells {parkedBuilt} worst {parkedWorst:F2} ms | furnished {furnished} worst {furnishWorst:F2} ms kit {(streetKit==null?0:streetKit.drawn)}";
        }
        void LifeStops(){
            var list=new List<(Vector2 pole,Vector2 along,int style)>();
            town.LifeStopList(list);
            foreach(var s in list)if((s.pole-new Vector2(-380,1560)).sqrMagnitude<600*600)Debug.Log($"AMHERST life stop {s.pole.x:F1},{s.pole.y:F1} style {s.style}");
        }
        IEnumerator LifeStand((string name,float x,float z,float tx,float tz) place,float hour,int weather){
            Valley.RequestHour(hour,true);Valley.RequestWeather(weather,true);
            page=0;
            var at=new Vector2(place.x,place.z);
            var look=(new Vector2(place.tx,place.tz)-at).normalized;
            Place(at,Heading(look));
            yield return Settle(6);
            walking=true;cruise=hood=onFootView=false;speed=gaze=pitch=0;bodyAngle=heading;
            ParkAside(at-look*30,look);
            Pose(1);
            FolkReset();
            yield return Settle(20);
        }
        IEnumerator LifeCount(string label,int warm){
            for(int i=0;i<warm;i++)yield return null;
            float people=0,moving=0,cars=0;int samples=0,still=0;
            for(int s=0;s<12;s++){
                for(int i=0;i<20;i++)yield return null;
                samples++;
                for(int i=0;i<Valley.WalkerCount;i++)if((Valley.Walkers[i].map-player).sqrMagnitude<80*80){
                    people++;if(Valley.Walkers[i].vel.sqrMagnitude<.04f)still++;
                }
                for(int i=0;i<Valley.CarCount;i++)if((Valley.Cars[i].map-player).sqrMagnitude<80*80){cars++;if(Valley.Cars[i].speed>.5f)moving++;}
            }
            Debug.Log($"AMHERST life count {label}: people {people/samples:F1} (standing {(float)still/samples:F1}) cars moving {moving/samples:F1} in traffic {cars/samples:F1} total folk {Valley.WalkerCount} traffic {Valley.CarCount}");
        }
        IEnumerator LifeMotion(string label,float seconds){
            for(int i=0;i<60;i++)yield return null;
            var near=new List<KerbsideProps.Hit>(16);
            var why=new Dictionary<string,int>();
            void Note(string what,Folk f){
                string key=$"{what}:{f.state}/{f.act}{(f.lead>=0?"/follow":"")}{(f.jogger?"/run":"")}/k{folkWalks.Kind(f.map)}/{(folkWalks.Get(Cell(f.map))?.furnished>0?"cut":"raw")}";
                why.TryGetValue(key,out int n);why[key]=n+1;
            }
            int samples=0,people=0,building=0,barrier=0,trunk=0,prop=0,pairs=0,road=0,carPairs=0,carsSeen=0,stopped=0;
            float began=Valley.Time,next=Valley.Time;
            while(Valley.Time-began<seconds){
                yield return null;
                if(page!=0)page=0;
                if(Valley.Time<next)continue;
                next+=.5f;samples++;
                for(int i=0;i<folks.Length;i++){
                    var f=folks[i];
                    if(!f.alive)continue;
                    people++;
                    bool crossing=f.state==FolkState.Crossing;
                    if(town.InBuilding(f.map)){building++;Note("building",f);}
                    if(!crossing&&town.KerbsideBarrier(f.map,.15f)){barrier++;Note("barrier "+town.LifeWhich(f.map),f);}
                    if(town.KerbsideTrunk(f.map,.3f))trunk++;
                    near.Clear();KerbsideProps.Near(f.map,.1f,near);
                    if(!LifeSeated(i)&&near.Count>0){prop++;Note($"prop r{near[0].radius:F2} loose {near[0].loose}",f);}
                    if(!crossing&&folkWalks.Kind(f.map)!=FolkWalks.Walk&&folkWalks.Kind(f.map)!=FolkWalks.Drive&&FolkOnRoad(f.map)){road++;Note("road",f);}
                    for(int j=i+1;j<folks.Length;j++)if(folks[j].alive&&(folks[j].map-f.map).sqrMagnitude<.42f*.42f)pairs++;
                }
                for(int i=0;i<Valley.CarCount;i++){
                    var a=Valley.Cars[i];
                    carsSeen++;if(a.speed<.3f)stopped++;
                    for(int j=i+1;j<Valley.CarCount;j++){
                        var b=Valley.Cars[j];
                        if(a.upper==b.upper&&Overlap(a.map,new Vector2(a.forward.x,-a.forward.z),a.length,a.width,b.map,new Vector2(b.forward.x,-b.forward.z),b.length,b.width))carPairs++;
                    }
                    carPairs+=LifeParkedHits(a);
                }
            }
            Debug.Log($"AMHERST life motion {label}: seconds {seconds} samples {samples} person-samples {people} inbuilding {building} barrier {barrier} trunk {trunk} prop {prop} overlapping-people {pairs} onroad {road} car-samples {carsSeen} stopped {stopped} overlapping-cars {carPairs}");
            var worst=new List<KeyValuePair<string,int>>(why);
            worst.Sort((x,y)=>y.Value-x.Value);
            for(int i=0;i<worst.Count&&i<14;i++)Debug.Log($"AMHERST life why {label} {worst[i].Value} {worst[i].Key}");
        }
        readonly FrameTiming[] lifeTiming=new FrameTiming[1];
        IEnumerator LifeCost(string label,int frames){
            for(int i=0;i<200;i++)yield return null;
            double cpu=0,gpu=0,frame=0;int n=0,g=0;
            folkCostSum=folkCostPeak=0;folkCostFrames=folkHitches=0;
            var gpus=new List<float>(frames);var cpus=new List<float>(frames);
            for(int i=0;i<frames;i++){
                yield return null;
                frame+=Time.unscaledDeltaTime*1000;n++;
                FrameTimingManager.CaptureFrameTimings();
                if(FrameTimingManager.GetLatestTimings(1,lifeTiming)>0){
                    cpus.Add((float)lifeTiming[0].cpuMainThreadFrameTime);gpus.Add((float)lifeTiming[0].gpuFrameTime);
                }
            }
            gpus.Sort();cpus.Sort();
            float gm=gpus.Count>0?gpus[gpus.Count/2]:0,cm=cpus.Count>0?cpus[cpus.Count/2]:0;
            Debug.Log($"AMHERST life cost {label}: frame mean {frame/n:F2} ms cpu median {cm:F2} gpu median {gm:F2} folk cpu mean {folkCostSum/Mathf.Max(1,folkCostFrames):F3} peak {folkCostPeak:F2} walkers {Valley.WalkerCount} cars {Valley.CarCount} {LifeStats()}");
        }
        // Straight through the middle of town at 15 m/s, so blocks stream in.
        IEnumerator LifeDrive(){
            walking=false;Pose(1);
            for(int i=0;i<60;i++)yield return null;
            var times=new List<float>(8000);
            var from=new Vector2(-389.5f,1760);var to=new Vector2(-398,200);
            float length=Vector2.Distance(from,to),gone=0;
            heading=bodyAngle=Heading(to-from);
            folkCostSum=folkCostPeak=0;folkCostFrames=folkHitches=0;
            while(gone<length){
                yield return null;
                if(page!=0)page=0;
                float dt=Time.unscaledDeltaTime;
                times.Add(dt*1000);
                gone+=Mathf.Min(dt,.05f)*15;
                player=Vector2.Lerp(from,to,gone/length);
                Pose(Mathf.Min(dt,.05f));
            }
            times.Sort();
            int over=0,far=0;float sum=0;
            foreach(var t in times){sum+=t;if(t>33)over++;if(t>50)far++;}
            Debug.Log($"AMHERST life drive: frames {times.Count} mean {sum/times.Count:F2} p95 {times[(int)(times.Count*.95f)]:F1} p99 {times[(int)(times.Count*.99f)]:F1} max {times[times.Count-1]:F1} over33 {over} over50 {far} folk cpu mean {folkCostSum/Mathf.Max(1,folkCostFrames):F3} peak {folkCostPeak:F2} {LifeStats()}");
        }
    }
    public sealed partial class Neighborhood
    {
        internal string LifeWhich(Vector2 p){
            string at=$"{p.x:F0},{p.y:F0} ";
            if(YardBarrier(p,.15f))return at+"yard";if(TransitBlocked(p,.15f))return at+"transit";if(Winsor.Barrier(p,.15f))return at+"winsor";
            if(RiverBlocked(p,.15f))return at+"river";if(NorthBlocked(p,.15f))return at+"north";if(FieldBlocked(p,.15f))return at+"field";
            if(ShoreObstacle(p,.15f))return at+"shore";if(AtFootbridge(p))return at+"footbridge";
            return at+(Data.lakes.Distance(p)>-1.5f?"watersedge":"other");
        }
        internal void LifeStopList(List<(Vector2 pole,Vector2 along,int style)> into){
            foreach(var s in stops)into.Add((s.pole,s.t,s.style));
        }
    }
}
