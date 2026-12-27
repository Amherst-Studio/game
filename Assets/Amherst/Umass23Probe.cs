#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Amherst
{
    // -amherstTest -detail -umass23Probe: the player's own car, steered by the autopilot of the tests, over the repaired
    // streets around UMass: University Drive, Massachusetts Avenue, the Fearing Street roundabout and the places of the
    // list of curbs in roads. Two downtown streets to compare with, and last one drive over a real curb on purpose, which
    // has to be seen. Every physics step: the ground under each wheel, the body's up and down, speed lost that was not
    // asked for, and anything the body touches. The map is only looked at. No traffic and no parked cars.
    public sealed partial class Homecoming
    {
        const float Umass23Step=.03f,Umass23Near=.30f;      // a step: more than 3 cm within 30 cm of the wheel's way
        const float Umass23Jolt=4;                          // m/s2 up or down, taken over 50 ms
        const float Umass23Loss=.5f;                        // m/s gone within 100 ms while the throttle did not brake
        const float Umass23Share=.9f;                       // of a stretch that must really be driven
        const float Umass23Pace=13.4f;                      // 30 mph; slower only in curves
        const float Umass23Apart=2;                         // m between the points of a line

        sealed class Umass23Worst{public float score=-1;public Vector2 at;public float heading;public string stretch;}
        readonly Dictionary<string,Umass23Worst> umass23Worst=new Dictionary<string,Umass23Worst>();
        readonly RaycastHit[] umass23Hits=new RaycastHit[16];
        readonly List<string> umass23Touched=new List<string>();
        int umass23Passed,umass23Failed;

        sealed class Umass23Touch:MonoBehaviour{
            public List<string> into;
            void OnCollisionEnter(Collision c)=>into.Add(c.collider.name);
            void OnCollisionStay(Collision c)=>into.Add(c.collider.name);
        }

        static string U23(float v,string form="F1")=>v.ToString(form,CultureInfo.InvariantCulture);
        static string U23(Vector2 p)=>U23(p.x,"F0")+","+U23(p.y,"F0");

        IEnumerator Umass23Probe(){
            while(!ready)yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;
            Directory.CreateDirectory(TestFolder);Gfx15Target();
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            Valley.TrafficCap=0;crash8NoParked=true;trafficNone=true;Navigate(-1);ResetTraffic();SolidClear();
            yield return Settle(60);
            chassis.gameObject.AddComponent<Umass23Touch>().into=umass23Touched;

            var university=Umass23Named("University Drive",5427);        // 5427: its unnamed southern circle
            var massave=Umass23Named("Massachusetts Avenue");
            yield return Umass23Drive("university-south","university",Umass23Way(university,new Vector2(-1450,584),new Vector2(-1475,2590)));
            yield return Umass23Drive("university-north","university",Umass23Way(university,new Vector2(-1462,2580),new Vector2(-1441,579)));
            yield return Umass23Drive("massave-east","massave",Umass23Way(massave,new Vector2(-1526,608),new Vector2(-884,528)));
            yield return Umass23Drive("massave-west","massave",Umass23Way(massave,new Vector2(-831,483),new Vector2(-1526,608)));

            // The roundabout. The ring runs one way; each way in or out is named for the drive, so it can take no other.
            int[] ring={4048,5020,5021,5022,5023,5024,5025,5026,5027};
            Vector2 south=new Vector2(-1407,1191),north=new Vector2(-1382,848),east=new Vector2(-471,744),west=new Vector2(-1406,900);
            Vector2 a=new Vector2(-1384.1f,1036.7f),b=new Vector2(-1380,1021.6f),c=new Vector2(-1396.9f,1018.6f);
            Vector2[] Rotary(int[] arms,params Vector2[] through){
                var ids=new List<int>(ring);ids.AddRange(arms);
                var line=Umass23Way(ids,through);
                if(line==null)return null;
                var middle=new Vector2(-1390,1028);                       // 80 m around the ring is enough
                int from=0,to=line.Length;
                while(from<to&&(line[from]-middle).magnitude>80)from++;
                for(int i=from;i<to;i++)if((line[i]-middle).magnitude>80){to=i;break;}
                var cut=new Vector2[to-from];Array.Copy(line,from,cut,0,cut.Length);return cut;
            }
            yield return Umass23Drive("rotary-around","rotary",Rotary(new[]{4841,4880,4050,4051},south,a,b,c,a,south));
            // 594, 4052 in and 4053 out: Fearing Street. 4837, 4056 out and 4057 in: the unnamed drive to the west.
            // The map's profile has 4053 running inwards like 4052; it is the way out of a ring that turns this way.
            yield return Umass23Drive("rotary-south-east","rotary",Rotary(new[]{4841,4880,4050,4053,594},south,east));
            yield return Umass23Drive("rotary-east-west","rotary",Rotary(new[]{594,4052,4056,4837},east,west));
            yield return Umass23Drive("rotary-west-north","rotary",Rotary(new[]{4837,4057,4055,4840,4049},west,north));
            yield return Umass23Drive("rotary-north-south","rotary",Rotary(new[]{4049,4840,4054,4051,4841,4880},north,south));

            // The other places of _builds/curbs.csv (the point looked at): 60 m before to 60 m after, both ways.
            foreach(var (name,x,y) in new[]{("p01",-611f,390f),("p02",-1224f,560f),("p04",-1389f,1011f),("p05",-1392f,1042f),("p06",-997f,-617f),("p07",-951f,-590f),("p08",-291f,702f)}){
                var middle=Umass23Past(new Vector2(x,y),60,out string street);
                Debug.Log($"PROBE umass23 place {name} is on {street}");
                yield return Umass23Drive(name+"-there",null,Umass23Lane(middle));
                middle.Reverse();
                yield return Umass23Drive(name+"-back",null,Umass23Lane(middle));
            }

            var amity=new List<int>{4879};
            yield return Umass23Drive("downtown-amity","amity",Umass23Way(amity,new Vector2(-896,1657),new Vector2(-399,1574)));
            yield return Umass23Drive("downtown-pleasant","pleasant",Umass23Way(new List<int>{2541,923,2666,2665,2650,2651,2667,2668,5028,4747},new Vector2(-399,1594),new Vector2(-420,1091)));
            yield return Umass23Curb(Umass23Way(amity,false,new Vector2(-896,1657),new Vector2(-399,1574)));

            foreach(var group in umass23Worst)yield return Umass23Look(group.Key,group.Value);
            trafficNone=false;
            Debug.Log($"PROBE umass23 done: {umass23Passed} passed, {umass23Failed} failed");
        }

        // ---- lines from data.roads ----
        List<int> Umass23Named(string name,params int[] also){
            var ids=new List<int>(also);
            foreach(var road in data.roads)if(road.name==name)ids.Add(road.id);
            return ids;
        }
        // The shortest way through these points over these roads, one-way roads only their way round, in the right lane.
        Vector2[] Umass23Way(List<int> ids,params Vector2[] through){
            var line=Umass23Way(ids,false,through);
            return line==null?null:Umass23Lane(line);
        }
        // The same along the middle of the road, each point with its road.
        List<(Vector2 p,int road)> Umass23Way(List<int> ids,bool anyWay,params Vector2[] through){
            var graph=new Dictionary<Vector2,List<(Vector2 to,int road)>>();
            void Link(Vector2 from,Vector2 to,int road){
                if(!graph.TryGetValue(from,out var list))graph[from]=list=new List<(Vector2,int)>();
                list.Add((to,road));
                if(!graph.ContainsKey(to))graph[to]=new List<(Vector2,int)>();
            }
            foreach(int id in ids){
                var p=data.roads[id].points;
                // Arms of the roundabout are driven as this probe names them, see above.
                int way=anyWay||id==4053?0:data.controls.direction[id];
                for(int i=1;i<p.Length;i++){
                    if(way!=-1)Link(p[i-1],p[i],id);
                    if(way!=1)Link(p[i],p[i-1],id);
                }
            }
            Vector2 Node(Vector2 q){
                var best=q;float near=float.MaxValue;
                foreach(var n in graph.Keys){float d=(n-q).sqrMagnitude;if(d<near){near=d;best=n;}}
                return best;
            }
            var found=new List<(Vector2 p,int road)>();
            for(int leg=1;leg<through.Length;leg++){
                Vector2 from=Node(through[leg-1]),to=Node(through[leg]);
                var cost=new Dictionary<Vector2,float>{{from,0}};
                var back=new Dictionary<Vector2,(Vector2 p,int road)>();
                var open=new List<Vector2>{from};var closed=new HashSet<Vector2>();
                while(open.Count>0){
                    int pick=0;for(int i=1;i<open.Count;i++)if(cost[open[i]]<cost[open[pick]])pick=i;
                    var n=open[pick];open.RemoveAt(pick);
                    if(n==to)break;
                    if(!closed.Add(n))continue;
                    foreach(var (next,road) in graph[n]){
                        float c=cost[n]+Vector2.Distance(n,next);
                        if(cost.TryGetValue(next,out float had)&&had<=c)continue;
                        cost[next]=c;back[next]=(n,road);open.Add(next);
                    }
                }
                if(!back.ContainsKey(to)){Debug.Log($"PROBE umass23 no way from {U23(from)} to {U23(to)}");return null;}
                var part=new List<(Vector2 p,int road)>();
                for(var n=to;n!=from;n=back[n].p)part.Add((n,back[n].road));
                if(found.Count==0)found.Add((from,back[part[part.Count-1].p].road));
                part.Reverse();found.AddRange(part);
            }
            return Umass23Dense(found);
        }
        static List<(Vector2 p,int road)> Umass23Dense(List<(Vector2 p,int road)> line){
            var dense=new List<(Vector2 p,int road)>{line[0]};
            float left=Umass23Apart;
            for(int i=1;i<line.Count;i++){
                Vector2 a=line[i-1].p,b=line[i].p;float length=Vector2.Distance(a,b),at=left;
                for(;at<=length;at+=Umass23Apart)dense.Add((Vector2.Lerp(a,b,at/length),line[i].road));
                left=at-length;
            }
            return dense;
        }
        // Where a car keeps on these roads, smoothed over 8 m so that a change of lane width is no kink.
        Vector2[] Umass23Lane(List<(Vector2 p,int road)> middle){
            var lane=new Vector2[middle.Count];
            for(int i=0;i<lane.Length;i++){
                var along=(middle[Mathf.Min(lane.Length-1,i+1)].p-middle[Mathf.Max(0,i-1)].p).normalized;
                lane[i]=data.LanePoint(middle[i].road,middle[i].p,along);
            }
            var smooth=(Vector2[])lane.Clone();
            for(int i=2;i<lane.Length-2;i++)smooth[i]=(lane[i-2]+lane[i-1]+lane[i]+lane[i+1]+lane[i+2])/5;
            return smooth;
        }
        int Umass23Nearest(Vector2 q,int type,out Vector2 on,out int segment){
            int best=-1;float near=float.MaxValue;on=q;segment=1;
            foreach(var road in data.roads){
                if(road.type<type||Array.IndexOf(data.spans.buried,road.id)>=0)continue;
                for(int i=1;i<road.points.Length;i++){
                    Vector2 a=road.points[i-1],ab=road.points[i]-a;
                    var p=a+ab*Mathf.Clamp01(Vector2.Dot(q-a,ab)/Mathf.Max(.0001f,ab.sqrMagnitude));
                    float d=(p-q).sqrMagnitude;
                    if(d<near){near=d;best=road.id;on=p;segment=i;}
                }
            }
            return best;
        }
        // Along the road nearest to a place, straight on at every fork, this far to either side.
        List<(Vector2 p,int road)> Umass23Past(Vector2 place,float reach,out string street){
            int road=Umass23Nearest(place,1,out var on,out int segment);
            if(road<0||Vector2.Distance(on,place)>20)road=Umass23Nearest(place,0,out on,out segment);
            var r=data.roads[road];
            street=$"{(string.IsNullOrEmpty(r.name)?"an unnamed drive":r.name)} (road {road}, {U23(Vector2.Distance(on,place))} m off)";
            List<(Vector2 p,int road)> Walk(Vector2 next,Vector2 behind,int id){
                var way=new List<(Vector2 p,int road)>();
                Vector2 here=on,ahead=(next-behind).normalized;float gone=0;var seen=new HashSet<Vector2>();
                while(true){
                    float length=Vector2.Distance(here,next);
                    if(gone+length>=reach){way.Add((Vector2.Lerp(here,next,(reach-gone)/Mathf.Max(.001f,length)),id));break;}
                    way.Add((next,id));gone+=length;
                    if(length>.01f)ahead=(next-here)/length;
                    if(!seen.Add(next))break;
                    float best=-.2f;Vector2 to=next;int by=id;                   // no turning back
                    foreach(var other in data.roads)for(int i=0;i<other.points.Length;i++){
                        if(other.points[i]!=next)continue;
                        for(int side=-1;side<=1;side+=2){
                            int k=i+side;if(k<0||k>=other.points.Length)continue;
                            float straight=Vector2.Dot((other.points[k]-next).normalized,ahead)+(other.id==id?.05f:0);
                            if(straight>best){best=straight;to=other.points[k];by=other.id;}
                        }
                    }
                    if(to==next)break;
                    here=next;next=to;id=by;
                }
                return way;
            }
            var line=Walk(r.points[segment-1],r.points[segment],road);
            line.Reverse();line.Add((on,road));line.AddRange(Walk(r.points[segment],r.points[segment-1],road));
            return Umass23Dense(line);
        }

        // ---- the drive ----
        // The top of what stands under a wheel, above the surveyed ground, so that a hill is no step.
        bool Umass23Ground(Vector2 p,float from,out float above,out string what){
            int n=Physics.RaycastNonAlloc(new Vector3(p.x,from,-p.y),Vector3.down,umass23Hits,4,~0,QueryTriggerInteraction.Ignore);
            float top=float.MinValue;what="nothing";
            for(int i=0;i<n;i++){
                var h=umass23Hits[i];
                if(h.collider.attachedRigidbody!=null||h.point.y<=top)continue;
                top=h.point.y;what=h.collider.name;
            }
            above=top-data.Height(p);
            return top>float.MinValue;
        }
        float[] Umass23Limits(Vector2[] line,float pace){
            var limit=new float[line.Length];
            for(int i=line.Length-1;i>=0;i--){
                int back=Mathf.Max(0,i-4),on=Mathf.Min(line.Length-1,i+4);
                float most=pace;
                if(back<i&&on>i){
                    float bend=Mathf.Abs(Angle(WorldData.Heading(line[i]-line[back]),WorldData.Heading(line[on]-line[i])));
                    float radius=(on-back)*.5f*Umass23Apart/Mathf.Max(.01f,bend);
                    most=Mathf.Max(4.5f,Mathf.Min(pace,Mathf.Sqrt(2.6f*radius)));
                }
                if(i+1<line.Length)most=Mathf.Min(most,Mathf.Sqrt(limit[i+1]*limit[i+1]+2*2.5f*Umass23Apart));
                limit[i]=most;
            }
            return limit;
        }
        IEnumerator Umass23Drive(string name,string group,Vector2[] line,float pace=Umass23Pace,bool control=false){
            if(line==null||line.Length<10){
                umass23Failed++;Debug.Log($"PROBE FAIL umass23 {name}: no line to drive");yield break;
            }
            float length=0;for(int i=1;i<line.Length;i++)length+=Vector2.Distance(line[i-1],line[i]);
            var limit=Umass23Limits(line,pace);
            testThrottle=false;
            Place(line[0],WorldData.Heading(line[3]-line[0]));
            yield return Settle(30);
            page=0;SolidWorldLive=true;speed=Mathf.Min(8,limit[0]);Engage();
            testLine=new List<Vector2>(line);testVertex=0;testPace=limit[0];testGas=0;testThrottle=true;
            umass23Touched.Clear();

            var covered=new bool[line.Length];
            var under=new Queue<(float s,float h)>[4];var wheelAt=new Vector2[4];var wheelWay=new float[4];
            for(int i=0;i<4;i++){under[i]=new Queue<(float,float)>();wheelAt[i]=new Vector2(float.NaN,0);}
            var rise=new float[6];var pace10=new float[11];var gas10=new float[11];
            float time=0,advanced=0,bigStep=0,bigJolt=0,worst=-1;int at=0,steps=0,losses=0,touches=0,listed=0,off=0;
            float quietLoss=0,quietTouch=0;Vector2 worstAt=line[0],listedAt=new Vector2(1e9f,0);float worstHeading=0;
            var wait=new WaitForFixedUpdate();
            void Fault(Vector2 where,string what){
                if(listed>=8||(where-listedAt).sqrMagnitude<9)return;
                listed++;listedAt=where;Debug.Log($"PROBE umass23 fault {name}: {what} at {U23(where)}");
            }
            void Score(float score,Vector2 where){
                if(score<=worst)return;
                worst=score;worstAt=where;worstHeading=heading;
            }
            while(at<line.Length-3&&time<length/4+30&&time-advanced<10){
                yield return wait;
                time+=Time.fixedDeltaTime;page=0;steps++;
                street13Health=Street13MaxHealth;if(street13Stars>0)StreetSetStars(0);
                float near=float.MaxValue;int found=at;
                for(int i=at;i<Mathf.Min(line.Length,at+16);i++){float d=(line[i]-player).sqrMagnitude;if(d<near){near=d;found=i;}}
                if(near<2.5f*2.5f){
                    for(int i=at;i<=found;i++)covered[i]=true;
                    if(found>at)advanced=time;
                    at=found;
                }else off++;
                testPace=limit[at];

                // The ground under each wheel, every 5 cm of its own way.
                var turn=chassis.rotation;
                for(int w=0;w<4;w++){
                    var hub=chassis.position+turn*tires[w].transform.localPosition;
                    var now=new Vector2(hub.x,-hub.z);
                    var was=float.IsNaN(wheelAt[w].x)?now:wheelAt[w];
                    float moved=Vector2.Distance(was,now);
                    int parts=Mathf.Clamp(Mathf.CeilToInt(moved/.05f),1,10);
                    for(int k=1;k<=parts;k++){
                        var p=Vector2.Lerp(was,now,(float)k/parts);
                        float s=wheelWay[w]+moved*k/parts;
                        if(!Umass23Ground(p,hub.y+.8f,out float h,out string what)){Fault(p,"no ground under a wheel");bigStep=Mathf.Max(bigStep,1);Score(100,p);continue;}
                        var q=under[w];
                        while(q.Count>0&&s-q.Peek().s>Umass23Near)q.Dequeue();
                        float step=0;foreach(var old in q)step=Mathf.Max(step,Mathf.Abs(h-old.h));
                        q.Enqueue((s,h));
                        bigStep=Mathf.Max(bigStep,step);Score(step/Umass23Step,p);
                        if(step>Umass23Step)Fault(p,$"step {U23(step*100)} cm on {what}");
                    }
                    wheelAt[w]=now;wheelWay[w]+=moved;
                }

                var v=chassis.linearVelocity;
                float flat=new Vector2(v.x,v.z).magnitude;
                rise[steps%6]=v.y;pace10[steps%11]=flat;gas10[steps%11]=testGas;
                bool settled=time>1;
                if(settled&&steps>6){
                    float jolt=Mathf.Abs(v.y-rise[(steps-5)%6])/(5*Time.fixedDeltaTime);
                    bigJolt=Mathf.Max(bigJolt,jolt);Score(jolt/Umass23Jolt,player);
                    if(jolt>Umass23Jolt)Fault(player,$"jolt {U23(jolt)} m/s2 at {U23(flat*2.237f,"F0")} mph");
                }
                if(settled&&steps>11){
                    float lost=pace10[(steps-10)%11]-flat,gas=1;
                    foreach(float g in gas10)gas=Mathf.Min(gas,g);
                    if(lost>Umass23Loss&&gas>-.12f&&time>quietLoss){
                        losses++;quietLoss=time+1;Score(lost/Umass23Loss,player);
                        Fault(player,$"{U23(lost)} m/s lost in 0.1 s");
                    }
                }
                if(umass23Touched.Count>0){
                    if(settled&&time>quietTouch){
                        touches++;Score(10,player);
                        Fault(player,"the body touches "+umass23Touched[0]);
                    }
                    if(settled)quietTouch=time+.5f;
                    umass23Touched.Clear();
                }
                if(!motoring)break;
            }
            testThrottle=false;testPace=14.5f;speed=0;

            float driven=0;for(int i=1;i<line.Length;i++)if(covered[i])driven+=Vector2.Distance(line[i-1],line[i]);
            bool far=driven>=length*Umass23Share;
            bool clean=bigStep<=Umass23Step&&bigJolt<=Umass23Jolt&&losses==0&&touches==0;
            // The drive over the curb passes if the fault is seen.
            bool pass=control?bigStep>Umass23Step:far&&clean;
            if(pass)umass23Passed++;else umass23Failed++;
            Debug.Log($"PROBE {(pass?"PASS":"FAIL")} umass23 {name}: driven {U23(driven,"F0")} of {U23(length,"F0")} m, largest step {U23(bigStep*100)} cm, largest jolt {U23(bigJolt)} m/s2, speed losses {losses}, contacts {touches}, off the line {U23(off*Time.fixedDeltaTime)} s, worst at {U23(worstAt)}{(control?" (a curb on purpose: passes when the step is seen)":"")}");
            if(group!=null){
                if(!umass23Worst.TryGetValue(group,out var kept))umass23Worst[group]=kept=new Umass23Worst();
                if(worst>kept.score){kept.score=worst;kept.at=worstAt;kept.heading=worstHeading;kept.stretch=name;}
            }
        }

        // ---- a real curb, to prove that a fault is seen ----
        bool Umass23Clear(Vector2 p){
            if(town.Blocked(p,1.3f))return false;
            float h=data.Height(p);int n=solid8.Query(p,1.3f,solid8Found);
            for(int i=0;i<n;i++){
                var f=solid8Found[i];var away=p-f.c;
                float x=f.circle?away.magnitude-f.r:Mathf.Max(Mathf.Abs(Vector2.Dot(away,f.axis))-f.hx,Mathf.Abs(away.x*f.axis.y-away.y*f.axis.x)-f.hz);
                if(x<1.3f&&f.y1>h+.2f&&f.y0<h+2)return false;
            }
            return true;
        }
        IEnumerator Umass23Curb(List<(Vector2 p,int road)> street){
            if(street!=null)for(int s=25;s<street.Count-12;s+=4){        // Amity Street, a candidate every 8 m
                Place(street[s].p,WorldData.Heading(street[s+1].p-street[s].p));
                yield return Settle(5);
                for(int side=1;side>=-1;side-=2){
                    var along=(street[s+2].p-street[s-2].p).normalized*side;
                    var right=new Vector2(-along.y,along.x);
                    Umass23Nearest(street[s].p,0,out _,out int segment);
                    float half=WorldData.HalfRoad(data.roads[street[s].road],Mathf.Min(segment,data.roads[street[s].road].points.Length-1),0);
                    var heights=new List<float>();
                    for(float o=half-1.5f;o<=half+2.5f;o+=.05f)
                        heights.Add(Umass23Ground(street[s].p+right*o,data.Height(street[s].p)+2,out float h,out _)?h:0);
                    float up=0;for(int i=6;i<heights.Count;i++)up=Mathf.Max(up,heights[i]-heights[i-6]);
                    if(up<.05f)continue;
                    // 30 m in the lane, then 16 m at a slant over the curb.
                    var way=new List<(Vector2 p,int road)>();
                    for(float d=-36;d<=12;d+=Umass23Apart){
                        float out_=Mathf.Lerp(1.6f,half+2,Mathf.InverseLerp(-8,8,d));
                        way.Add((street[s].p+along*d+right*out_,0));
                    }
                    bool free=true;foreach(var w in way)free&=Umass23Clear(w.p);
                    if(!free)continue;
                    var line=new Vector2[way.Count];for(int i=0;i<line.Length;i++)line[i]=way[i].p;
                    Debug.Log($"PROBE umass23 curb of {U23(up*100)} cm at {U23(street[s].p+right*half)}");
                    yield return Umass23Drive("curb-control",null,line,8,true);
                    yield break;
                }
            }
            umass23Failed++;Debug.Log("PROBE FAIL umass23 curb-control: no free curb found on Amity Street");
        }

        // From a driver's height, 8 m before the worst place of a street.
        IEnumerator Umass23Look(string group,Umass23Worst worst){
            var ahead=WorldData.Direction(worst.heading);
            Place(worst.at-ahead*30,worst.heading);
            yield return Settle(45);
            var eye=data.World(worst.at-ahead*8,2.6f);var aim=data.World(worst.at,.1f);
            for(int i=0;i<30;i++){HoldCamera(eye,aim,62);yield return null;}
            yield return Gfx15Picture("umass23-"+group);
            ReleaseCamera();
            Debug.Log($"PROBE umass23 picture umass23-{group} of {worst.stretch} at {U23(worst.at)}");
        }
    }
}
#endif
