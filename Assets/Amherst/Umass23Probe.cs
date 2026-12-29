#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Amherst
{
    // -amherstTest -detail -umass23Probe: the streets around UMass: University Drive, Massachusetts Avenue, the Fearing
    // Street roundabout, the places of the list of curbs in roads, and two downtown streets to compare with.
    // The wheels stand only on the bare terrain grid (Streaming.cs): curbs, slabs and walks are drawn and nothing else.
    // So the two things are measured apart. The player's own car is driven by the autopilot of the tests: up and down of
    // the body, speed lost without the brake, and anything the body touches. Then a ruler reads the drawn meshes under
    // both wheel tracks of the same line. First two controls on a curb that is there; if the ruler misses it, it all ends.
    // The map is only looked at. No traffic and no parked cars.
    public sealed partial class Homecoming
    {
        const float Umass23Step=.03f,Umass23Near=.30f;      // a step: more than 3 cm within 30 cm along the wheel's track
        const float Umass23Jolt=4;                          // m/s2 up or down, taken over 50 ms
        const float Umass23Loss=.5f;                        // m/s gone within 100 ms with no brake on: more than drag and engine can take
        const float Umass23Share=.9f;                       // of a stretch that must really be driven
        const float Umass23Pace=13.4f;                      // 30 mph; slower only in curves
        const float Umass23Apart=2;                         // m between the points of a line

        sealed class Umass23Worst{public float score=-1;public Vector2 at;public float heading;public string stretch;}
        readonly Dictionary<string,Umass23Worst> umass23Worst=new Dictionary<string,Umass23Worst>();
        readonly RaycastHit[] umass23Hits=new RaycastHit[16];
        float umass23Drawn,umass23Unread;Vector2 umass23DrawnAt;       // what the ruler found last
        bool umass23Seen;
        readonly List<string> umass23Touched=new List<string>();
        int umass23Passed,umass23Failed;

        sealed class Umass23Touch:MonoBehaviour{
            public List<string> into;
            void OnCollisionEnter(Collision c)=>Note(c.collider);
            void OnCollisionStay(Collision c)=>Note(c.collider);
            void Note(Collider c){
                var b=c.bounds;
                into.Add($"{c.name} ({c.GetType().Name}, {U23(b.size.x,"F2")} x {U23(b.size.y,"F2")} x {U23(b.size.z,"F2")} m at {U23(new Vector2(b.center.x,-b.center.z))})");
            }
        }

        static string U23(float v,string form="F1")=>v.ToString(form,CultureInfo.InvariantCulture);
        static string U23(Vector2 p)=>U23(p.x,"F0")+","+U23(p.y,"F0");

        IEnumerator Umass23Probe(){
            while(!ready)yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;
            Directory.CreateDirectory(TestFolder);
            int interval=UnityEngine.Rendering.OnDemandRendering.renderFrameInterval;
            int rate=Application.targetFrameRate,sync=QualitySettings.vSyncCount;
            float clock=Time.captureDeltaTime;
            double start=Time.realtimeSinceStartupAsDouble;
            try{
                // Sample every physics step. Only the pictures need a full render each frame.
                Gfx15Uncap();
                UnityEngine.Rendering.OnDemandRendering.renderFrameInterval=16;
                Time.captureDeltaTime=6*Time.fixedDeltaTime;
                yield return Umass23Routes();
            }finally{
                Time.captureDeltaTime=clock;
                UnityEngine.Rendering.OnDemandRendering.renderFrameInterval=interval;
                QualitySettings.vSyncCount=sync;
                Application.targetFrameRate=rate;
            }
            double elapsed=Time.realtimeSinceStartupAsDouble-start;
            if(!umass23Seen){trafficNone=false;yield break;}
            if(elapsed<350)umass23Passed++;else umass23Failed++;
            Debug.Log($"PROBE {(elapsed<350?"PASS":"FAIL")} umass23 routes took {elapsed:F1} s (limit 350 s)");
            Gfx15Target();
            var university=Umass23Named("University Drive",5427);
            yield return Umass23Junctions("s",Umass23Way(university,new Vector2(-1450,584),new Vector2(-1475,2590)),university);
            yield return Umass23Junctions("n",Umass23Way(university,new Vector2(-1462,2580),new Vector2(-1441,579)),university);
            foreach(var group in umass23Worst)yield return Umass23Look(group.Key,group.Value);
            trafficNone=false;
            Debug.Log($"PROBE umass23 done: {umass23Passed} passed, {umass23Failed} failed");
        }
        IEnumerator Umass23Routes(){
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            Valley.TrafficCap=0;crash8NoParked=true;trafficNone=true;Navigate(-1);ResetTraffic();SolidClear();
            yield return Settle(60);
            chassis.gameObject.AddComponent<Umass23Touch>().into=umass23Touched;

            var university=Umass23Named("University Drive",5427);        // 5427: its unnamed southern circle
            var massave=Umass23Named("Massachusetts Avenue");
            // The controls first: a probe that cannot see a curb says nothing about the streets.
            yield return Umass23Across();
            if(umass23Seen)yield return Umass23Curb();
            if(!umass23Seen){
                Debug.Log($"PROBE umass23 done: {umass23Passed} passed, {umass23Failed} failed (the ruler is blind, nothing else was tried)");
                yield break;
            }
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

            // The other places of _builds/curbs.csv (the point looked at): 60 m before to 60 m after, both ways, each in a
            // lane that may be driven that way.
            foreach(var (name,x,y) in new[]{("p01",-611f,390f),("p02",-1224f,560f),("p04",-1389f,1011f),("p05",-1392f,1042f),("p06",-997f,-617f),("p07",-951f,-590f),("p08",-291f,702f)}){
                var middle=Umass23Past(new Vector2(x,y),60,Vector2.zero,out Vector2 way,out string street);
                Debug.Log($"PROBE umass23 place {name} is on {street}");
                yield return Umass23Drive(name+"-there",null,middle==null?null:Umass23Lane(middle));
                var back=Umass23Past(new Vector2(x,y),60,-way,out _,out street);
                if(back==null){Debug.Log($"PROBE umass23 place {name}: one way, no lane the other way within 20 m");continue;}
                Debug.Log($"PROBE umass23 place {name} back is on {street}");
                yield return Umass23Drive(name+"-back",null,Umass23Lane(back));
            }

            var amity=new List<int>{4879};
            yield return Umass23Drive("downtown-amity","amity",Umass23Way(amity,new Vector2(-896,1657),new Vector2(-399,1574)));
            yield return Umass23Drive("downtown-pleasant","pleasant",Umass23Way(new List<int>{2541,923,2666,2665,2650,2651,2667,2668,5028,4747},new Vector2(-399,1594),new Vector2(-420,1091)));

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
        bool Umass23May(int road,int from,int to)=>data.controls.direction[road]==0||data.controls.direction[road]==(to>from?1:-1);
        // Along the lane nearest to a place that may be driven towards "want" (zero: any), straight on at every fork and
        // never against a one-way road, this far to either side. Null: no such lane within 20 m.
        List<(Vector2 p,int road)> Umass23Past(Vector2 place,float reach,Vector2 want,out Vector2 way,out string street){
            int road=-1,first=0,second=0;float near=20*20;var on=place;way=default;street=null;
            foreach(var r in data.roads){
                if(Array.IndexOf(data.spans.buried,r.id)>=0)continue;
                for(int i=1;i<r.points.Length;i++){
                    Vector2 a=r.points[i-1],ab=r.points[i]-a;
                    var p=a+ab*Mathf.Clamp01(Vector2.Dot(place-a,ab)/Mathf.Max(.0001f,ab.sqrMagnitude));
                    float d=(p-place).sqrMagnitude+(r.type<1?100:0);        // a street before a drive
                    if(d>=near)continue;
                    for(int turn=0;turn<2;turn++){
                        int from=turn==0?i-1:i,to=turn==0?i:i-1;
                        var dir=(r.points[to]-r.points[from]).normalized;
                        if(!Umass23May(r.id,from,to)||want!=Vector2.zero&&Vector2.Dot(dir,want)<.5f)continue;
                        near=d;road=r.id;on=p;first=from;second=to;way=dir;break;
                    }
                }
            }
            if(road<0)return null;
            var found=data.roads[road];
            street=$"{(string.IsNullOrEmpty(found.name)?"an unnamed drive":found.name)} (road {road}, {U23(Vector2.Distance(on,place))} m off)";
            List<(Vector2 p,int road)> Walk(Vector2 next,Vector2 ahead,int id,bool upstream){
                var walked=new List<(Vector2 p,int road)>();
                var here=on;float gone=0;var seen=new HashSet<Vector2>();
                while(true){
                    float length=Vector2.Distance(here,next);
                    if(gone+length>=reach){walked.Add((Vector2.Lerp(here,next,(reach-gone)/Mathf.Max(.001f,length)),id));break;}
                    walked.Add((next,id));gone+=length;
                    if(length>.01f)ahead=(next-here)/length;
                    if(!seen.Add(next))break;
                    float best=-.2f;var to=next;int by=id;                  // no turning back
                    foreach(var other in data.roads)for(int i=0;i<other.points.Length;i++){
                        if(other.points[i]!=next)continue;
                        for(int side=-1;side<=1;side+=2){
                            int k=i+side;if(k<0||k>=other.points.Length)continue;
                            if(!(upstream?Umass23May(other.id,k,i):Umass23May(other.id,i,k)))continue;
                            float straight=Vector2.Dot((other.points[k]-next).normalized,ahead)+(other.id==id?.05f:0);
                            if(straight>best){best=straight;to=other.points[k];by=other.id;}
                        }
                    }
                    if(to==next)break;
                    here=next;next=to;id=by;
                }
                return walked;
            }
            var line=Walk(found.points[first],-way,road,true);
            line.Reverse();line.Add((on,road));line.AddRange(Walk(found.points[second],way,road,false));
            return Umass23Dense(line);
        }

        // ---- the drive ----
        static Transform Umass23FleetRoot(){
            // Shell, glass and panels share a root outside the physics car.
            var panels=Neighborhood.Player18.shown52;
            return panels!=null&&panels.Length>0&&panels[0]?panels[0].parent:null;
        }
        bool Umass23Own(Transform t,Transform body)=>
            body&&t.IsChildOf(body)||car&&t.IsChildOf(car)||walker&&t.IsChildOf(walker)||t.IsChildOf(chassis.transform);

        // The collider under a point, above the surveyed ground: what a wheel can stand on. Only for the controls.
        float Umass23Collider(Vector2 p){
            int n=Physics.RaycastNonAlloc(new Vector3(p.x,data.Height(p)+1.5f,-p.y),Vector3.down,umass23Hits,4,~0,QueryTriggerInteraction.Ignore);
            float top=float.MinValue;
            var body=Umass23FleetRoot();
            for(int i=0;i<n;i++){
                var hit=umass23Hits[i];
                if(!hit.collider.attachedRigidbody&&!Umass23Own(hit.collider.transform,body))top=Mathf.Max(top,hit.point.y);
            }
            return top-data.Height(p);
        }

        // ---- the ruler: the drawn triangles ----
        readonly Dictionary<Vector2Int,List<(Vector3 a,Vector3 b,Vector3 c,string name)>> umass23Cells=new Dictionary<Vector2Int,List<(Vector3,Vector3,Vector3,string)>>();
        readonly HashSet<string> umass23Closed=new HashSet<string>();
        static Vector2Int Umass23Cell(float x,float y)=>new Vector2Int(Mathf.FloorToInt(x),Mathf.FloorToInt(y));
        // A diagonal route's bounding box includes entire lots outside the wheel tracks.
        bool Umass23OverTrack(Bounds box,Vector2 low,Vector2 high){
            var min=box.min;var max=box.max;
            if(max.x<low.x-1||min.x>high.x+1||-min.z<low.y-1||-max.z>high.y+1)return false;
            var from=Umass23Cell(Mathf.Max(low.x-1,min.x),Mathf.Max(low.y-1,-max.z));
            var to=Umass23Cell(Mathf.Min(high.x+1,max.x),Mathf.Min(high.y+1,-min.z));
            for(int x=from.x;x<=to.x;x++)for(int y=from.y;y<=to.y;y++)
                if(umass23Cells.ContainsKey(new Vector2Int(x,y)))return true;
            return false;
        }
        // Every drawn mesh near these points (map), as triangles in squares of 1 m. The car and the walker are no street.
        void Umass23Gather(List<Vector2> points){
            umass23Cells.Clear();
            Vector2 low=points[0],high=points[0];
            foreach(var p in points){
                low=Vector2.Min(low,p);high=Vector2.Max(high,p);
                var c=Umass23Cell(p.x,p.y);
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                    var key=c+new Vector2Int(i,j);
                    if(!umass23Cells.ContainsKey(key))umass23Cells[key]=new List<(Vector3,Vector3,Vector3,string)>();
                }
            }
            var body=Umass23FleetRoot();
            int mask=lens.cullingMask;
            foreach(var view in FindObjectsByType<MeshRenderer>()){
                if(!view.enabled||view.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)continue;
                var box=view.bounds;
                if(!Umass23OverTrack(box,low,high))continue;
                if((mask&1<<view.gameObject.layer)==0||!view.TryGetComponent<MeshFilter>(out var filter))continue;
                var t=view.transform;
                if(Umass23Own(t,body)||view.GetComponentInParent<Rigidbody>()!=null)continue;
                var mesh=filter.sharedMesh;
                if(!mesh||mesh.vertexCount==0||mesh.subMeshCount==0)continue;
                if(!Umass23Mesh(mesh,out var v,out var index)){
                    if(umass23Closed.Add(filter.name))Debug.Log($"PROBE umass23 ruler cannot read the mesh of {filter.name}");
                    continue;
                }
                var place=t.localToWorldMatrix;string name=filter.name;
                // Landmarks batches curbs, walks and driveways under one renderer.
                var materials=name=="Landmarks"?view.sharedMaterials:null;
                int part=0,end=0;
                // Shared vertices need only one transform per mesh instance.
                for(int i=0;i<v.Length;i++)v[i]=place.MultiplyPoint3x4(v[i]);
                for(int i=0;i+2<index.Count;i+=3){
                    while(materials!=null&&i>=end&&part<mesh.subMeshCount){
                        var sub=mesh.GetSubMesh(part);
                        var mat=part<materials.Length?materials[part]:null;
                        part++;
                        if(sub.topology!=MeshTopology.Triangles)continue;
                        end+=sub.indexCount;
                        name=mat&&mat.mainTexture?mat.mainTexture.name:mat?mat.name:"Landmarks";
                    }
                    Vector3 a=v[index[i]],b=v[index[i+1]],c=v[index[i+2]];
                    var from=Umass23Cell(Mathf.Max(low.x-1,Mathf.Min(a.x,Mathf.Min(b.x,c.x))),Mathf.Max(low.y-1,-Mathf.Max(a.z,Mathf.Max(b.z,c.z))));
                    var to=Umass23Cell(Mathf.Min(high.x+1,Mathf.Max(a.x,Mathf.Max(b.x,c.x))),Mathf.Min(high.y+1,-Mathf.Min(a.z,Mathf.Min(b.z,c.z))));
                    for(int x=from.x;x<=to.x;x++)for(int y=from.y;y<=to.y;y++)
                        if(umass23Cells.TryGetValue(new Vector2Int(x,y),out var list))list.Add((a,b,c,name));
                }
            }
        }
        // Most street meshes are only on the graphics card: they are read back from its buffers.
        static bool Umass23Mesh(Mesh mesh,out Vector3[] v,out List<int> index){
            v=null;index=new List<int>();
            try{
                if(mesh.isReadable){
                    v=mesh.vertices;
                    for(int s=0;s<mesh.subMeshCount;s++)if(mesh.GetTopology(s)==MeshTopology.Triangles)index.AddRange(mesh.GetTriangles(s));
                    return true;
                }
                const UnityEngine.Rendering.VertexAttribute position=UnityEngine.Rendering.VertexAttribute.Position;
                if(mesh.GetVertexAttributeFormat(position)!=UnityEngine.Rendering.VertexAttributeFormat.Float32)return false;
                using(var buffer=mesh.GetVertexBuffer(mesh.GetVertexAttributeStream(position))){
                    var bytes=new byte[buffer.count*buffer.stride];buffer.GetData(bytes);
                    int offset=mesh.GetVertexAttributeOffset(position);
                    v=new Vector3[mesh.vertexCount];
                    for(int i=0;i<v.Length;i++){
                        int at=i*buffer.stride+offset;
                        v[i]=new Vector3(BitConverter.ToSingle(bytes,at),BitConverter.ToSingle(bytes,at+4),BitConverter.ToSingle(bytes,at+8));
                    }
                }
                using(var buffer=mesh.GetIndexBuffer()){
                    var bytes=new byte[buffer.count*buffer.stride];buffer.GetData(bytes);
                    bool wide=mesh.indexFormat==UnityEngine.Rendering.IndexFormat.UInt32;
                    for(int s=0;s<mesh.subMeshCount;s++){
                        var part=mesh.GetSubMesh(s);
                        if(part.topology!=MeshTopology.Triangles)continue;
                        for(int k=part.indexStart;k<part.indexStart+part.indexCount;k++)
                            index.Add((wide?BitConverter.ToInt32(bytes,k*4):BitConverter.ToUInt16(bytes,k*2))+part.baseVertex);
                    }
                }
                return true;
            }catch(Exception e){Debug.Log("PROBE umass23 ruler: "+mesh.name+": "+e.Message);return false;}
        }
        // The top of what is drawn over a point, above the surveyed ground, so that a hill is no step.
        // More than 60 cm up is overhead (wires, crowns, signs).
        bool Umass23Seen(Vector2 p,out float above,out string what){
            above=float.MinValue;what="nothing";
            if(!umass23Cells.TryGetValue(Umass23Cell(p.x,p.y),out var list))return false;
            float ground=data.Height(p),x=p.x,z=-p.y;
            foreach(var (a,b,c,name) in list){
                float bx=b.x-a.x,bz=b.z-a.z,cx=c.x-a.x,cz=c.z-a.z,det=bx*cz-bz*cx;
                if(Mathf.Abs(det)<1e-7f)continue;
                float dx=x-a.x,dz=z-a.z,u=(dx*cz-dz*cx)/det,w=(dz*bx-dx*bz)/det;
                if(u<-.0001f||w<-.0001f||u+w>1.0001f)continue;
                float h=a.y+u*(b.y-a.y)+w*(c.y-a.y)-ground;
                if(h>above&&h<.6f&&h>-.5f){above=h;what=name;}
            }
            return above>float.MinValue;
        }
        // Under both wheel tracks of a line, every 5 cm, 100 m at a time with the streets there loaded.
        IEnumerator Umass23Rule(string name,Vector2[] line){
            umass23Drawn=0;umass23Unread=0;umass23DrawnAt=line[0];
            var under=new[]{new Queue<(float s,float h,string surface)>(),new Queue<(float s,float h,string surface)>()};
            var way=new float[2];int listed=0,read=0,unread=0;var listedAt=new Vector2(1e9f,0);
            for(int from=0;from<line.Length-1;from+=50){
                int to=Mathf.Min(line.Length-1,from+50);
                Place(line[(from+to)/2],WorldData.Heading(line[to]-line[from]));
                yield return Settle(20);
                var tracks=new List<(Vector2 p,int side,float s)>();
                for(int i=from;i<to;i++){
                    var along=(line[i+1]-line[i]).normalized;var right=new Vector2(-along.y,along.x);
                    for(int side=0;side<2;side++){
                        Vector2 a=line[i]+right*(side==0?-.8f:.8f),b=line[i+1]+right*(side==0?-.8f:.8f);
                        float length=Vector2.Distance(line[i],line[i+1]);
                        int parts=Mathf.Max(1,Mathf.CeilToInt(length/.05f));
                        for(int k=0;k<parts;k++)tracks.Add((Vector2.Lerp(a,b,(float)k/parts),side,way[side]+length*k/parts));
                        way[side]+=length;
                    }
                }
                var points=new List<Vector2>(tracks.Count);foreach(var t in tracks)points.Add(t.p);
                Umass23Gather(points);
                foreach(var (p,side,s) in tracks){
                    var q=under[side];
                    if(!Umass23Seen(p,out float h,out string what)){unread++;q.Clear();continue;}
                    read++;
                    while(q.Count>0&&s-q.Peek().s>Umass23Near)q.Dequeue();
                    float step=0;string previous=what;
                    foreach(var old in q){
                        float change=Mathf.Abs(h-old.h);
                        if(change>step){step=change;previous=old.surface;}
                    }
                    q.Enqueue((s,h,what));
                    if(step>umass23Drawn){umass23Drawn=step;umass23DrawnAt=p;}
                    if(step>Umass23Step&&listed<8&&(p-listedAt).sqrMagnitude>9){
                        listed++;listedAt=p;Debug.Log($"PROBE umass23 fault {name}: drawn step {U23(step*100)} cm from {previous} to {what} at {U23(p)}");
                    }
                }
                umass23Cells.Clear();
            }
            umass23Unread=unread/Mathf.Max(1f,read+unread);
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
            testLine=new List<Vector2>(line);testVertex=0;testPace=limit[0];testReach=8;testThrottle=true;
            umass23Touched.Clear();

            var covered=new bool[line.Length];
            var rise=new float[6];var pace10=new float[11];var brake10=new bool[11];
            float time=0,advanced=0,bigJolt=0,worst=-1;int at=0,steps=0,losses=0,touches=0,listed=0,off=0;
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
                for(int i=at;i<Mathf.Min(line.Length,at+9);i++){float d=(line[i]-player).sqrMagnitude;if(d<near){near=d;found=i;}}
                if(near<5*5){
                    if(found>at)advanced=time;
                    if(near<2.5f*2.5f)for(int i=at;i<=found;i++)covered[i]=true;else off++;
                    at=found;
                }else off++;
                testPace=limit[at];
                // Look less far ahead in a curve, or the car cuts across the island of the roundabout.
                testReach=Mathf.Clamp(limit[at]*.65f,3.5f,8);

                var v=chassis.linearVelocity;
                float flat=new Vector2(v.x,v.z).magnitude;
                rise[steps%6]=v.y;pace10[steps%11]=flat;brake10[steps%11]=braking;
                bool settled=time>1;
                if(settled&&steps>6){
                    float jolt=Mathf.Abs(v.y-rise[(steps-5)%6])/(5*Time.fixedDeltaTime);
                    bigJolt=Mathf.Max(bigJolt,jolt);Score(jolt/Umass23Jolt,player);
                    if(jolt>Umass23Jolt)Fault(player,$"jolt {U23(jolt)} m/s2 at {U23(flat*2.237f,"F0")} mph");
                }
                if(settled&&steps>11){
                    float lost=pace10[(steps-10)%11]-flat;bool braked=false;
                    foreach(bool b in brake10)braked|=b;
                    if(lost>Umass23Loss&&!braked&&time>quietLoss){
                        losses++;quietLoss=time+1;Score(lost/Umass23Loss,player);
                        Fault(player,$"{U23(lost)} m/s lost in 0.1 s without the brake");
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
            testThrottle=false;testPace=14.5f;testReach=8;speed=0;
            yield return Umass23Rule(name,line);
            float step=umass23Drawn;
            if(step/Umass23Step>worst){
                worst=step/Umass23Step;worstAt=umass23DrawnAt;
                int k=0;for(int i=1;i<line.Length;i++)if((line[i]-worstAt).sqrMagnitude<(line[k]-worstAt).sqrMagnitude)k=i;
                worstHeading=WorldData.Heading(line[Mathf.Min(line.Length-1,k+2)]-line[Mathf.Max(0,k-2)]);
            }

            float driven=0;for(int i=1;i<line.Length;i++)if(covered[i])driven+=Vector2.Distance(line[i-1],line[i]);
            bool far=driven>=length*Umass23Share;
            bool clean=step<=Umass23Step&&umass23Unread<=1-Umass23Share&&bigJolt<=Umass23Jolt&&losses==0&&touches==0;
            // The drive over the curb passes if the curb is seen under its tracks.
            bool pass=far&&(control?step>Umass23Step:clean);
            if(control)umass23Seen=pass;
            if(pass)umass23Passed++;else umass23Failed++;
            Debug.Log($"PROBE {(pass?"PASS":"FAIL")} umass23 {name}: driven {U23(driven,"F0")} of {U23(length,"F0")} m, largest drawn step {U23(step*100)} cm at {U23(umass23DrawnAt)}, not read {U23(umass23Unread*100,"F0")} %, largest jolt {U23(bigJolt)} m/s2, speed losses {losses}, contacts {touches}, off the line {U23(off*Time.fixedDeltaTime)} s{(control?" (a curb on purpose: passes when the step is seen)":"")}");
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
        // A curb that is there: Massachusetts Avenue near -1210,572, else along other streets. "at" is its foot,
        // "out" points over it. With "drive" the slanted way up to it must be free.
        IEnumerator Umass23Find(bool drive,Action<Vector2,Vector2,float> found){
            foreach(var near in new[]{new Vector2(-1210,572),new Vector2(-1100,563),new Vector2(-1330,549),new Vector2(-600,1578),new Vector2(-402,1450)}){
                int road=Umass23Nearest(near,1,out var on,out int segment);
                var dir=(data.roads[road].points[segment]-data.roads[road].points[segment-1]).normalized;
                foreach(float d in new[]{0f,10,-10,20,-20,30,-30}){
                    var mid=on+dir*d;
                    Place(mid,WorldData.Heading(dir));
                    yield return Settle(20);
                    for(int side=1;side>=-1;side-=2){
                        var out_=new Vector2(-dir.y,dir.x)*side;
                        var points=new List<Vector2>();for(float o=0;o<=13;o+=.05f)points.Add(mid+out_*o);
                        Umass23Gather(points);
                        var heights=new float[points.Count];
                        for(int i=0;i<heights.Length;i++)heights[i]=Umass23Seen(points[i],out float h,out _)?h:float.NaN;
                        for(int i=40;i+6<heights.Length;i++){
                            float up=heights[i+6]-heights[i];
                            if(!(up>.05f&&up<.3f))continue;
                            var at=points[i+3];
                            if(drive){
                                var along=new Vector2(out_.y,-out_.x);bool free=true;
                                for(float a=-36;a<=12;a+=Umass23Apart)free&=Umass23Clear(at+along*a+out_*Mathf.Lerp(-3.5f,2,Mathf.InverseLerp(-10,8,a)));
                                if(!free)break;
                            }
                            found(at,out_,up);yield break;
                        }
                    }
                }
            }
        }
        // Without driving: the ruler across a curb, beside what the colliders say there.
        IEnumerator Umass23Across(){
            Vector2 at=default,out_=default;float up=0;
            yield return Umass23Find(false,(a,o,u)=>{at=a;out_=o;up=u;});
            if(up>0){
                var points=new List<Vector2>();for(float o=-1;o<=1.0001f;o+=.05f)points.Add(at+out_*o);
                Umass23Gather(points);
                float big=0;var heights=new List<float>();
                for(int i=0;i<points.Count;i++){
                    bool ok=Umass23Seen(points[i],out float h,out string what);
                    heights.Add(ok?h:float.NaN);
                    if(i>=6&&ok&&!float.IsNaN(heights[i-6]))big=Mathf.Max(big,Mathf.Abs(h-heights[i-6]));
                    if(i%4==0)Debug.Log($"PROBE umass23 across {U23((i*.05f-1),"F2")} m: drawn {(ok?U23(h*100):"none")} cm on {what}, collider {U23(Umass23Collider(points[i])*100)} cm");
                }
                umass23Seen=big>Umass23Step;
                Debug.Log($"PROBE {(umass23Seen?"PASS":"FAIL")} umass23 curb-across: drawn step {U23(big*100)} cm at {U23(at)}");
            }else Debug.Log("PROBE FAIL umass23 curb-across: the ruler found no curb in any of the streets tried");
            if(umass23Seen)umass23Passed++;else umass23Failed++;
        }
        // Over a curb with the car: 26 m in the road, then at a slant over it.
        IEnumerator Umass23Curb(){
            Vector2 at=default,out_=default;float up=0;
            yield return Umass23Find(true,(a,o,u)=>{at=a;out_=o;up=u;});
            umass23Seen=false;
            if(up<=0){umass23Failed++;Debug.Log("PROBE FAIL umass23 curb-control: no curb with a free way over it");yield break;}
            var along=new Vector2(out_.y,-out_.x);                  // so that "out" is on the right
            var line=new List<Vector2>();
            for(float a=-36;a<=12;a+=Umass23Apart)line.Add(at+along*a+out_*Mathf.Lerp(-3.5f,2,Mathf.InverseLerp(-10,8,a)));
            Debug.Log($"PROBE umass23 curb of {U23(up*100)} cm at {U23(at)}");
            yield return Umass23Drive("curb-control",null,line.ToArray(),8,true);
        }

        // Flat faults, like gutter strips and edge lines across a mouth, can only be seen: every junction of a street,
        // from 2.6 m up in the lane 10 m before it.
        IEnumerator Umass23Junctions(string way,Vector2[] line,List<int> ids){
            if(line==null)yield break;
            var own=new HashSet<int>(ids);var mine=new HashSet<Vector2>();
            foreach(int id in ids)foreach(var p in data.roads[id].points)mine.Add(p);
            var at=new List<int>();
            foreach(var road in data.roads){
                if(own.Contains(road.id))continue;
                foreach(var p in road.points){
                    if(!mine.Contains(p))continue;
                    int k=0;for(int i=1;i<line.Length;i++)if((line[i]-p).sqrMagnitude<(line[k]-p).sqrMagnitude)k=i;
                    if((line[k]-p).sqrMagnitude<12*12)at.Add(k);
                }
            }
            at.Sort();
            int last=-100,n=0;
            foreach(int k in at){
                if((k-last)*Umass23Apart<20)continue;          // one picture for mouths close together
                last=k;n++;
                int eye=Mathf.Max(0,k-5),ahead=Mathf.Min(line.Length-1,k+5);
                Place(line[Mathf.Max(0,k-20)],WorldData.Heading(line[ahead]-line[eye]));
                yield return Settle(45);
                for(int i=0;i<30;i++){HoldCamera(data.World(line[eye],2.6f),data.World(line[ahead],.3f),70);yield return null;}
                string name=$"umass23-junction-{way}{n:00}";
                yield return Gfx15Picture(name);
                ReleaseCamera();
                Debug.Log($"PROBE umass23 picture {name} at {U23(line[k])}");
            }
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
