#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using static Amherst.WorldData;
using Debug=UnityEngine.Debug;

// -parking17Probe (with -amherstTest -detail): stands in streets with kerbside parking all
// over town, checks every parked car against the ground and the lanes, watches traffic
// pass them, times the building of spaces and takes pictures (AMHERST_OUTPUT).
namespace Amherst
{
    internal sealed class Parking17Host : MonoBehaviour
    {
        bool begun;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Parking17Boot(){
            if(!Valley.Has("-parking17Probe"))return;
            var go=new GameObject("Parking17Probe");
            DontDestroyOnLoad(go);
            go.AddComponent<Parking17Host>();
        }
        void Update(){
            var game=Homecoming.Game;
            if(begun||game==null||!game.Side15Alive||Valley.Frame<60)return;
            begun=true;
            game.StartCoroutine(game.Parking17Probe());
        }
    }

    public sealed partial class Homecoming
    {
        int parking17Fails,parking17Picture;
        void Parking17Line(bool pass,string what,string numbers){
            if(!pass)parking17Fails++;
            Debug.Log((pass?"PROBE PASS ":"PROBE FAIL ")+what+" "+numbers);
        }
        // Hash of every street space now listed round the player.
        long Parking17Hash(out int count){
            long hash=0;count=0;
            var centre=WorldData.Cell(player);
            for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++)if(parkedCells.TryGetValue(centre+new Vector2Int(i,j),out var list))
                foreach(var s in list)if(s.parking17Street){
                    count++;
                    unchecked{hash+=(Mathf.RoundToInt(s.map.x*100)*73856093L)^(Mathf.RoundToInt(s.map.y*100)*19349663L)^(s.type*83492791L+s.paint*15485863L);}
                }
            return hash;
        }
        void Parking17Rebuild(){
            parkedMaking=null;
            var centre=WorldData.Cell(player);
            for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++)parkedCells.Remove(centre+new Vector2Int(i,j));
            ParkedFill();
        }
        static long Parking17PlanHash(Parking17Plan plan){
            long h=17;
            foreach(var street in plan.all){
                unchecked{
                    h=h*31+street.road*7+street.side;
                    foreach(var s in street.spaces)h=h*31+Mathf.RoundToInt(s.s*100)+s.type*7+s.paint*131;
                    foreach(var r in street.runs)h=h*31+Mathf.RoundToInt(r*100);
                }
            }
            return h;
        }
        // Smallest gap left between a car of the widest kind driving either lane and any space of the plan.
        void Parking17Sweep(){
            var plan=data.parking17;
            int spaces=0,streets=0;float closest=99;int narrow=0;float freeMin=99;Vector2 worst=default;
            foreach(var street in plan.all){
                streets++;
                foreach(var space in street.spaces){
                    spaces++;
                    float width=1.98f,lateral=space.half-space.gap-width*.5f;
                    var n=new Vector2(-space.along.y,space.along.x)*street.side;
                    var p=space.point+space.along*space.nudge+n*lateral;
                    freeMin=Mathf.Min(freeMin,space.half*2-space.gap-width);
                    float gap=plan.Gap(street,space);
                    if(gap<closest){closest=gap;worst=p;}
                    if(gap<0)narrow++;
                }
            }
            Parking17Line(narrow==0&&freeMin>=Parking17Plan.Free-.01f,"town-wide",
                $"streets {streets} spaces {spaces}, least gap of a 1.98 m lane car to a 1.98 m parked car {closest:F2} m at {worst}, spaces a lane runs into {narrow}, least free asphalt {freeMin:F2} m");
            var watch=Stopwatch.StartNew();
            var again=new Parking17Plan(data);
            watch.Stop();
            Parking17Line(Parking17PlanHash(again)==Parking17PlanHash(plan),"plan twice the same",$"hash {Parking17PlanHash(plan)}, made in {watch.Elapsed.TotalMilliseconds:F0} ms (loading thread)");
        }
        List<(Parking17Plan.Street street,float s)> Parking17Places(){
            var all=new List<(Parking17Plan.Street street,float s,float score,Vector2 at)>();
            var centre=new Vector2(-380,1560);
            foreach(var street in data.parking17.all){
                if(street.spaces.Count<4)continue;
                float s=street.spaces[street.spaces.Count/2].s;
                var at=street.At(s,out _,out _);
                all.Add((street,s,street.spaces.Count/(1+(at-centre).magnitude/900),at));
            }
            all.Sort((a,b)=>b.score.CompareTo(a.score));
            var picked=new List<(Parking17Plan.Street,float)>();
            var seen=new List<Vector2>();
            foreach(var c in all){
                if(picked.Count>=12)break;
                bool near=false;
                foreach(var p in seen)if((p-c.at).sqrMagnitude<320*320)near=true;
                if(near)continue;
                seen.Add(c.at);picked.Add((c.street,c.s));
            }
            // Two far from the middle of town.
            int far=0;
            foreach(var c in all){
                if(far>=2)break;
                if((c.at-centre).magnitude<2500)continue;
                bool near=false;
                foreach(var p in seen)if((p-c.at).sqrMagnitude<600*600)near=true;
                if(near)continue;
                seen.Add(c.at);picked.Add((c.street,c.s));far++;
            }
            return picked;
        }
        // The player's car is left well off the street, on the side without parking.
        IEnumerator Parking17Go(Parking17Plan.Street street,float s){
            var at=street.At(s,out var way,out float half);
            var n=new Vector2(-way.y,way.x)*street.side;
            page=0;
            Teleport(at-n*(half+7),Heading(way));
            float began=Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(1.5f);
            while((town.Queued>0||!town.Resident(WorldData.Cell(at)))&&Time.realtimeSinceStartup-began<40)yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            Parking17Rebuild();
            yield return null;yield return null;
        }
        void Parking17Check(string name){
            int cars=0,close=0,lane=0,driveway=0,bridge=0,offAsphalt=0,junction=0,building=0;
            float free=99,kerbLow=99,kerbHigh=0,nearest=999;
            foreach(var car in parkedNear){
                if(!car.parking17Street)continue;
                cars++;
                if((car.map-player).sqrMagnitude<150*150)close++;
                var side=new Vector2(-car.forward.y,car.forward.x);
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j+=2){
                    var c=car.map+car.forward*(i*(car.length*.5f-.25f))+side*(j*(car.width*.5f-.1f));
                    if(town.Paving(c)!=1)offAsphalt++;
                    if(data.spans.At(c)!=null)bridge++;
                    if(town.InBuilding(c))building++;
                }
                if(town.KerbsideDriveway(car.map))driveway++;
                if(Parking17InLane(car.map,car.forward,car.length,car.width,0))lane++;
                Parking17Plan.Street own=null;float best=99,width=0;
                foreach(var street in data.parking17.all){
                    if((street.points[0]-car.map).sqrMagnitude>(street.Length+20)*(street.Length+20))continue;
                    street.Project(car.map,out var way,out float half,out float distance);
                    if(distance<best&&Mathf.Abs(Vector2.Dot(way,car.forward))>.95f){best=distance;own=street;width=half;}
                }
                if(own!=null){
                    free=Mathf.Min(free,best-car.width*.5f+width);
                    float kerb=width-best-car.width*.5f;
                    kerbLow=Mathf.Min(kerbLow,kerb);kerbHigh=Mathf.Max(kerbHigh,kerb);
                }else free=0;
                // Junctions as the plan counts them: driveways mapped as unnamed service ways are not.
                var cell=WorldData.Cell(car.map);
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)if(roadCells.TryGetValue(cell+new Vector2Int(i,j),out var list))
                    foreach(var link in list)for(int e=0;e<2;e++){
                        var corner=data.roads[link.road].points[link.index-e];
                        float d=(corner-car.map).magnitude;
                        if(d>=nearest)continue;
                        int node=NodeAt(corner);
                        if(node<0)continue;
                        int legs=0;
                        for(int k=roadNodes[node].first;k<roadNodes[node].first+roadNodes[node].count;k++){
                            var l=roadLinks[k];var r=data.roads[l.road];
                            if(r.type<1&&string.IsNullOrEmpty(r.name))continue;
                            if(l.index>0)legs++;
                            if(l.index<r.points.Length-1)legs++;
                        }
                        if(legs>=3){nearest=d;if(d<15)junction++;}
                    }
            }
            bool pass=cars>0&&lane==0&&driveway==0&&bridge==0&&offAsphalt==0&&junction==0&&building==0&&free>=Parking17Plan.Free-.05f;
            Parking17Line(pass,name,$"street cars {cars} ({close} within 150 m), on a lane {lane}, in a driveway {driveway}, bridge {bridge}, corner off asphalt {offAsphalt}, in a building {building}, nearer 15 m to a junction {junction} (nearest {nearest:F1} m), least free {free:F2} m, kerb gap {kerbLow:F2}..{kerbHigh:F2} m");
        }
        void Parking17Shot(string name){
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/"+(parking17Picture++)+"-"+name+".png");
        }
        IEnumerator Parking17Look(Parking17Plan.Street street,float s,string name,float height){
            var at=street.At(s,out var way,out float half);
            var n=new Vector2(-way.y,way.x)*street.side;
            // Stand at the near end of the run that holds s, looking down it.
            float from=s;
            foreach(var space in street.spaces)if(space.s<=s&&s-space.s<45)from=Mathf.Min(from,space.s);
            var eye=street.At(Mathf.Max(0,from-12),out _,out _)-n*1.2f;
            var aim=street.At(Mathf.Min(street.Length,from+22),out _,out _)+n*1.2f;
            HoldCamera(data.World(eye,height),data.World(aim,.6f),62);
            yield return new WaitForSecondsRealtime(2.5f);
            Parking17Shot(name);
            yield return new WaitForSecondsRealtime(.7f);
            ReleaseCamera();
        }
        // Nothing may come or go in view within 60 m, even when the share of spaces in use jumps.
        IEnumerator Parking17Steady(Parking17Plan.Street street,float s){
            var at=street.At(s,out var way,out float half);
            HoldCamera(data.World(at-way*25,2),data.World(at,.8f),62);
            yield return null;yield return null;
            var was=new HashSet<Vector2Int>();var now=new HashSet<Vector2Int>();
            int changed=0,unseen=0,before=0,total=0;
            float[] shares={.3f,1,0,1};
            for(int step=0;step<shares.Length;step++){
                parking17Forced=shares[step];
                for(int frame=0;frame<6;frame++){
                    yield return null;
                    now.Clear();total=0;
                    foreach(var car in parkedNear){
                        if(!car.parking17Street)continue;
                        total++;
                        if((car.map-player).sqrMagnitude<60*60&&Valley.Visible(car.pose.GetColumn(3),1))now.Add(Vector2Int.RoundToInt(car.map*10));
                    }
                    if(step>0||frame>0){
                        foreach(var key in now)if(!was.Contains(key))changed++;
                        foreach(var key in was)if(!now.Contains(key))changed++;
                        unseen+=Mathf.Abs(total-before);
                    }
                    before=total;
                    was.Clear();was.UnionWith(now);
                }
            }
            parking17Forced=-1;
            ReleaseCamera();
            Parking17Line(changed==0,"nothing comes or goes in view",$"changes in view within 60 m {changed}, changes elsewhere {unseen}, watched in view {was.Count}");
        }
        IEnumerator Parking17Traffic(Parking17Plan.Street street,float s,string name,float seconds){
            yield return Parking17Go(street,s);
            var standing=new Dictionary<int,float>();
            var passed=new HashSet<long>();
            var cars=new HashSet<int>();
            int overlaps=0,stopped=0;float longest=0;Vector2 where=default;string first="";
            float began=Time.time;int frames=0;
            while(Time.time-began<seconds){
                yield return null;
                if(page!=0)page=0;
                frames++;
                foreach(var car in traffic){
                    if(car.crash8!=0||car.ride14)continue;
                    var f=car.forward.normalized;
                    float length=BodyLength(car),width=BodyWidth(car);
                    bool waits=false;
                    for(int i=0;i<parkedNear.Count;i++){
                        var p=parkedNear[i];
                        if((p.map-car.lane).sqrMagnitude>12*12||car.deck!=null)continue;
                        cars.Add(car.uid);
                        passed.Add(car.uid*100000L+Mathf.RoundToInt(p.map.x)*317+Mathf.RoundToInt(p.map.y));
                        if(Overlap(car.lane,f,length-.1f,width-.1f,p.map,p.forward,p.length-.1f,p.width-.1f)){
                            overlaps++;
                            if(first=="")first=$"car at {car.lane} parked at {p.map} speed {car.speed:F1} curving {car.curving} street {p.parking17Street}";
                        }
                        if(car.speed<.1f)for(int d=1;d<=6&&!waits;d++)
                            waits=Overlap(car.lane+f*d,f,length,width-.2f,p.map,p.forward,p.length,p.width-.2f);
                    }
                    standing.TryGetValue(car.uid,out float t);
                    standing[car.uid]=t=waits?t+Time.deltaTime:0;
                    if(t>longest){longest=t;where=car.lane;}
                    if(t>5&&t-Time.deltaTime<=5)stopped++;
                }
            }
            Parking17Line(overlaps==0&&stopped==0,name,
                $"traffic {seconds:F0} s: cars that passed parked cars {cars.Count} (car-slot passes {passed.Count}), frames driving through one {overlaps}, stopped for one over 5 s {stopped} (longest {longest:F1} s at {where}) {first}");
        }
        // A guided way along a street must not run through its parked cars.
        void Parking17Guided(Parking17Plan.Street street,string name){
            var a=street.At(2,out var way,out _);
            var b=street.At(street.Length-2,out var last,out _);
            var path=data.Route(data.LanePoint(street.road,a,way),data.Pin(data.LanePoint(street.road,b,last),"Parking17"));
            var guide=new GuidedPath(data.LanePoint(street.road,a,way),path);
            int hits=0,samples=0;
            for(int i=1;i<guide.points.Count;i++){
                Vector2 from=guide.points[i-1],to=guide.points[i],dir=(to-from).normalized;
                for(float d=0;d<Vector2.Distance(from,to);d+=1){
                    samples++;
                    if(ParkedHitsCar(from+dir*d,dir,.6f,1.9f))hits++;
                }
            }
            Parking17Line(hits==0,name,$"guided way {path.Count} points, {samples} samples, through a parked car {hits}");
        }

        internal IEnumerator Parking17Probe(){
            yield return new WaitForSecondsRealtime(3);
            if(data.parking17==null){
                Teleport(new Vector2(-960,1343),0);
                yield return new WaitForSecondsRealtime(8);
                Parking17Hash(out int none);
                Parking17Line(none==0,"switched off",$"street spaces {none}");
                Application.Quit();yield break;
            }
            Parking17Sweep();
            var places=Parking17Places();
            Parking17Line(places.Count>=10,"places",places.Count.ToString());
            var sight=new List<int>();
            var looks=new List<(Parking17Plan.Street street,float s)>();
            for(int k=0;k<places.Count;k++){
                var (street,s)=places[k];
                var at=street.At(s,out var way,out _);
                string name=$"place{k} {data.roads[street.road].name} road {street.road} at {Mathf.RoundToInt(at.x)},{Mathf.RoundToInt(at.y)}";
                System.Array.Clear(parking17Refused,0,parking17Refused.Length);
                yield return Parking17Go(street,s);
                Parking17Check(name);
                string refused="";
                for(int i=0;i<parking17Refused.Length;i++)refused+=$" {parking17Reasons[i]} {parking17Refused[i]}";
                if(town.Paving(at)<0||refused.Length>0){
                    var half=new Vector2(-way.y,way.x)*street.side;
                    Debug.Log($"PROBE NOTE {name} paving at centre {town.Paving(at)}, 2 m {town.Paving(at+half*2)}, 3 m {town.Paving(at+half*3)}, 4 m {town.Paving(at+half*4)}");
                }
                long first=Parking17Hash(out int a);
                Parking17Rebuild();
                long second=Parking17Hash(out int b);
                int day=0,night=0;
                foreach(var list in parkedCells.Values)foreach(var car in list)if(car.parking17Street&&(car.map-at).sqrMagnitude<150*150){
                    if(car.roll<=.62f)day++;
                    night++;
                }
                Parking17Line(first==second&&a==b,name,$"two builds the same ({a} and {b} spaces); within 150 m by day {day} by night {night}; refused:{refused}");
                Parking17Guided(street,name);
                if(k<5){looks.Add((street,s));yield return Parking17Look(street,s,$"place{k}",1.7f);}
                if(k==0){
                    yield return Parking17Look(street,s,"place0-above",14);
                    yield return Parking17Steady(street,s);
                }
            }
            // Cost of building, a slice at a time, as it happens on the road.
            double total=0,worst=0;int frames=0,cells=0;
            for(int k=0;k<3&&k<places.Count;k++){
                yield return Parking17Go(places[k].street,places[k].s);
                var centre=WorldData.Cell(player);
                for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++)parkedCells.Remove(centre+new Vector2Int(i,j));
                parkedMaking=null;parkedWorst=0;parking17Ms=0;
                int built=parkedBuilt;
                for(float t=0;t<8;t+=Time.unscaledDeltaTime){yield return null;frames++;}
                total+=parking17Ms;worst=System.Math.Max(worst,parkedWorst);cells+=parkedBuilt-built;
            }
            Parking17Line(total/Mathf.Max(1,frames)<=.3,"build cost",$"{total:F1} ms for {cells} cells over {frames} frames: {total/Mathf.Max(1,frames):F3} ms a frame on average, {total/Mathf.Max(1,cells):F2} ms a cell, longest slice {worst:F2} ms");
            var draw=Stopwatch.StartNew();
            for(int i=0;i<200;i++){town.passing.Clear();ParkedSubmit();}
            Debug.Log($"PROBE NOTE submit {draw.Elapsed.TotalMilliseconds/200:F3} ms a frame with {parkedNear.Count} parked cars listed");
            for(int k=0;k<3&&k<places.Count&&!Valley.Has("-parking17Quick");k++){
                var (street,s)=places[k];
                yield return Parking17Traffic(street,s,$"place{k} {data.roads[street.road].name}",90);
                yield return Parking17Look(street,s,$"place{k}-after",1.7f);
            }
            Debug.Log($"PROBE DONE parking17, {parking17Fails} failed");
            yield return new WaitForSecondsRealtime(1);
            Application.Quit();
        }
    }
}
#endif
