using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Power lines on the residential and country streets that have none. Worked out once, while the town loads, from the
// road centre lines, the building outlines and the drawn paving, and written as ordinary Wayside records, so that
// poles, arms, wires, collision, tree trimming, street lamps and night light are those of the lines that were there.
// The plan depends only on the map, so host and guests stand the same poles. A fault leaves the old lines as they were.
namespace Amherst
{
    internal sealed class Street20Network
    {
        public struct Post{public Vector2 p;public float yaw;public byte flags;public bool added;}
        public struct Span{public int a,b;public float yawA,yawB;public Vector2Int cell;public bool added;}
        public readonly List<Post> posts=new List<Post>(8192);
        public readonly List<Span> spans=new List<Span>(8192);
        public readonly System.Diagnostics.Stopwatch watch=System.Diagnostics.Stopwatch.StartNew();
        public byte[] bytes;
        public Dictionary<Vector2Int,(int start,int posts,int wires)> index;
        public float oldMetres,newMetres;
        public int oldPosts,newPosts,streets,buried;
    }

    public sealed partial class Neighborhood
    {
        sealed class Street20Raster{public ulong[] bits;public List<WorldData.Footprint> houses;}
        Dictionary<Vector2Int,Street20Raster> street20Rasters;
        Dictionary<Vector2Int,List<WorldData.Footprint>> street20Outlines;
        Dictionary<Vector2Int,List<(Vector2 a,Vector2 b,float wa,float wb)>> street20Roads;
        Dictionary<Vector2Int,List<Vector2>> street20JunctionBins,street20PostBins,street20Lots;

        static Vector2Int Street20Bin(Vector2 p,float size)=>new Vector2Int(Mathf.FloorToInt(p.x/size),Mathf.FloorToInt(p.y/size));
        static void Street20Put<T>(Dictionary<Vector2Int,List<T>> map,Vector2Int key,T value){
            if(!map.TryGetValue(key,out var list))map[key]=list=new List<T>(4);
            list.Add(value);
        }

        // Downtown, the campus, the college and the shopping strip have their lines in the ground.
        static bool Street20Buried(Vector2 p)=>
            (p-new Vector2(-380,1560)).sqrMagnitude<430*430||(p-new Vector2(-213,2112)).sqrMagnitude<330*330||
            (p-new Vector2(-1155,83)).sqrMagnitude<760*760||(p-new Vector2(-2689,3491)).sqrMagnitude<620*620;
        static uint Street20Hash(string s){uint h=2166136261;foreach(char c in s)h=(h^c)*16777619;return h;}
        // About a fifth of the streets were built with buried lines. The two the owner named keep theirs overhead.
        internal static bool Street20Underground(string name)=>
            !name.StartsWith("Lincoln",StringComparison.Ordinal)&&!name.StartsWith("Cherry",StringComparison.Ordinal)&&Street20Hash(name)%100<20;

        // ---------------------------------------------------------------- the plan
        Task<Street20Network> street20Plan;
        void Street20Begin(){
            if(fabric==null)return;
            try{
                // Resource loading and lazy lot initialization belong to Unity's main thread.
                var asset=Resources.Load<TextAsset>("NightPoles");
                string baked=asset?asset.text:null;
                var lots=Lots10Data();
                bool merge=!Valley.Has("-pieces33NoLines");
                street20Plan=Task.Run(()=>{
                    var net=new Street20Network();
                    Street20ReadExisting(net);
                    Street20Prepare(net,baked,lots);
                    Street20Lay(net);
                    Street20Join(net);
                    if(merge)Street20Merge(net);
                    net.watch.Stop();return net;
                });
            }catch(Exception e){Debug.LogException(e);}
        }
        internal System.Collections.IEnumerator Street20Finish(){
            var task=street20Plan;
            if(task!=null){
                while(!task.IsCompleted)yield return null;
                street20Plan=null;
                street20Rasters=null;street20Outlines=null;street20Roads=null;street20Lots=null;
                street20PostBins=null;street20JunctionBins=null;
                if(task.IsFaulted)Debug.LogException(task.Exception);
                else{
                    var net=task.Result;
                    if(net.index!=null){
                        waysideData=net.bytes;
                        waysideIndex.Clear();
                        foreach(var pair in net.index)waysideIndex.Add(pair.Key,pair.Value);
                    }
                    Homecoming.Pieces33Added.Clear();
                    foreach(var post in net.posts)if(post.added)Homecoming.Pieces33Added.Add(post.p);
                    Debug.Log($"AMHERST power lines ready: before {net.oldPosts} posts {net.oldMetres/1000:F1} km, added {net.newPosts} posts {net.newMetres/1000:F1} km on {net.streets} stretches ({net.buried} streets buried), {net.watch.Elapsed.TotalMilliseconds:F0} ms");
                }
            }
            AddStreetLamps();
            ReadClearances();
        }
        float Street20F(int pos)=>BitConverter.ToSingle(waysideData,pos);
        void Street20ReadExisting(Street20Network net){
            var find=new Dictionary<Vector2Int,int>(4096);
            foreach(var page in waysideIndex.Values)for(int k=0;k<page.posts;k++){
                int at=page.start+k*16;
                var p=new Vector2(Street20F(at),Street20F(at+4));
                find[Street20Bin(p,.25f)]=net.posts.Count;
                net.posts.Add(new Street20Network.Post{p=p,yaw=Street20F(at+8),flags=waysideData[at+12]});
            }
            net.oldPosts=net.posts.Count;
            int Find(Vector2 p){
                var b=Street20Bin(p,.25f);
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)
                    if(find.TryGetValue(b+new Vector2Int(x,y),out int i)&&(net.posts[i].p-p).sqrMagnitude<.04f)return i;
                return -1;
            }
            foreach(var pair in waysideIndex){
                var page=pair.Value;
                for(int k=0;k<page.wires;k++){
                    int at=page.start+page.posts*16+k*24;
                    Vector2 p=new Vector2(Street20F(at),Street20F(at+4)),q=new Vector2(Street20F(at+12),Street20F(at+16));
                    net.oldMetres+=Vector2.Distance(p,q);
                    int a=Find(p),b=Find(q);
                    if(a>=0&&b>=0)net.spans.Add(new Street20Network.Span{a=a,b=b,yawA=Street20F(at+8),yawB=Street20F(at+20),cell=pair.Key});
                }
            }
        }

        void Street20Prepare(Street20Network net,string baked,Lots10 lots){
            street20Roads=new Dictionary<Vector2Int,List<(Vector2,Vector2,float,float)>>(8192);
            var ends=new Dictionary<Vector2Int,(int n,Vector2 p)>(16384);
            foreach(var road in Data.roads){
                var line=road.points;
                for(int i=1;i<line.Length;i++){
                    Vector2 a=line[i-1],b=line[i];
                    float wa=road.widths!=null?road.widths[i-1]*.5f:WorldData.HalfWidths[road.type];
                    float wb=road.widths!=null?road.widths[i]*.5f:wa;
                    var lo=Street20Bin(Vector2.Min(a,b)-Vector2.one*12,32);var hi=Street20Bin(Vector2.Max(a,b)+Vector2.one*12,32);
                    for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++)Street20Put(street20Roads,new Vector2Int(x,y),(a,b,wa,wb));
                }
                // A junction: three or more named ways meet at one point. Unnamed ways are mostly driveways.
                if(string.IsNullOrEmpty(road.name)||line.Length<2)continue;
                for(int i=0;i<line.Length;i++){
                    var key=Street20Bin(line[i],.5f);
                    ends.TryGetValue(key,out var have);
                    ends[key]=(have.n+(i==0||i==line.Length-1?1:2),line[i]);
                }
            }
            street20JunctionBins=new Dictionary<Vector2Int,List<Vector2>>();
            foreach(var e in ends.Values)if(e.n>=3){Street20Put(street20JunctionBins,Street20Bin(e.p,32),e.p);}
            street20PostBins=new Dictionary<Vector2Int,List<Vector2>>();
            foreach(var post in net.posts)Street20Put(street20PostBins,Street20Bin(post.p,48),post.p);
            // Wooden poles that are part of the town's own mesh: those streets have their lines.
            if(baked!=null)foreach(var row in baked.Split('\n')){
                var f=row.Split(',');
                var plain=System.Globalization.CultureInfo.InvariantCulture;
                if(!row.StartsWith("#")&&f.Length==3)Street20Put(street20PostBins,Street20Bin(new Vector2(float.Parse(f[0],plain),float.Parse(f[2],plain)),48),
                    new Vector2(float.Parse(f[0],plain),float.Parse(f[2],plain)));
            }
            street20Lots=new Dictionary<Vector2Int,List<Vector2>>();
            if(lots!=null)foreach(var r in lots.records)Street20Put(street20Lots,Street20Bin(r.p,16),r.p);
            // The drawn paving of every cell a line could enter, boiled down to one bit per half metre.
            var wanted=new HashSet<Vector2Int>();
            foreach(var road in Data.roads){
                if(!Street20Street(road))continue;
                var line=road.points;
                for(int i=1;i<line.Length;i++){
                    float length=Vector2.Distance(line[i-1],line[i]);
                    for(float s=0;s<=length+30;s+=30){
                        var p=Vector2.Lerp(line[i-1],line[i],length>0?Mathf.Min(1,s/length):0);
                        var lo=WorldData.Cell(p-Vector2.one*14);var hi=WorldData.Cell(p+Vector2.one*14);
                        for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++)wanted.Add(new Vector2Int(x,y));
                    }
                }
            }
            var keys=new List<Vector2Int>(wanted);
            var made=new Street20Raster[keys.Count];
            Parallel.For(0,keys.Count,i=>made[i]=Street20Read(keys[i]));
            Parallel.For(0,keys.Count,i=>made[i].houses=Data.Street20Outlines(keys[i]));
            street20Rasters=new Dictionary<Vector2Int,Street20Raster>(keys.Count);
            for(int i=0;i<keys.Count;i++)street20Rasters[keys[i]]=made[i];
            // The outlines by 16 m square, each listed wherever it reaches (with 2 m to spare).
            street20Outlines=new Dictionary<Vector2Int,List<WorldData.Footprint>>(32768);
            foreach(var r in made)if(r.houses!=null)foreach(var h in r.houses){
                var reach=Vector2.one*(h.half.x+h.half.y+2);
                var lo=Street20Bin(h.center-reach,16);var hi=Street20Bin(h.center+reach,16);
                for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++)Street20Put(street20Outlines,new Vector2Int(x,y),h);
            }
        }
        static bool Street20Street(WorldData.Road road)=>road.type<=3&&road.points.Length>1&&!string.IsNullOrEmpty(road.name)&&!WorldData.OnMain(road.id);

        // Worker thread. Driveways as KerbsideDriveway reads them, asphalt and concrete as Paving reads them.
        Street20Raster Street20Read(Vector2Int cell){
            var made=new Street20Raster{bits=new ulong[(Aprons.Side*Aprons.Side+63)/64]};
            var apron=Data.aprons.Read(cell,null);
            var walk=Data.walks.Read(cell,null);
            var ground=Data.groundwork?.Read(cell,null);
            for(int i=0;i<Aprons.Side*Aprons.Side;i++){
                int k=i*4;
                bool no=apron!=null&&(apron[k]>=44&&apron[k]<=224||apron[k+1]>=73||apron[k+2]>=73||apron[k+3]>=83);
                if(!no&&ground!=null&&ground[k+3]>=128)no=ground[k]>=128||ground[k+1]>=128;
                else if(!no&&walk!=null)no=walk[k+2]>=65||walk[k+3]>=65;
                if(no)made.bits[i>>6]|=1UL<<(i&63);
            }
            return made;
        }
        bool Street20Paved(Vector2 p){
            var cell=WorldData.Cell(p);
            if(!street20Rasters.TryGetValue(cell,out var r))return true;
            var local=p-WorldData.Origin(cell);
            int x=1+Mathf.FloorToInt(local.x*2),y=1+Mathf.FloorToInt(local.y*2);
            if((uint)x>=Aprons.Side||(uint)y>=Aprons.Side)return true;
            int i=y*Aprons.Side+x;
            return (r.bits[i>>6]&1UL<<(i&63))!=0;
        }
        // Metres from the nearest painted edge of any road, up to 12.
        float Street20RoadClear(Vector2 p){
            float best=12;
            if(!street20Roads.TryGetValue(Street20Bin(p,32),out var list))return best;
            foreach(var s in list){
                Vector2 ab=s.b-s.a;
                float t=Mathf.Clamp01(Vector2.Dot(p-s.a,ab)/Mathf.Max(ab.sqrMagnitude,.001f));
                float d=(s.a+ab*t-p).magnitude-Mathf.Lerp(s.wa,s.wb,t);
                if(d<best)best=d;
            }
            return best;
        }
        bool Street20Near(Dictionary<Vector2Int,List<Vector2>> map,float size,Vector2 p,float reach){
            var b=Street20Bin(p,size);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)
                if(map.TryGetValue(b+new Vector2Int(x,y),out var list))foreach(var q in list)if((q-p).sqrMagnitude<reach*reach)return true;
            return false;
        }
        bool Street20InHouse(Vector2 p,float margin){
            if(fabric.touch.TryGetValue(WorldData.Cell(p),out var list))foreach(int i in list)if(fabric.buildings[i].Holds(p,margin))return true;
            if(street20Outlines!=null&&street20Outlines.TryGetValue(Street20Bin(p,16),out var near))
                foreach(var h in near)if(h.Contains(p,margin))return true;
            return false;
        }
        bool Street20Free(Vector2 p){
            if(Street20RoadClear(p)<.6f||Street20Paved(p))return false;
            for(int i=0;i<4;i++)if(Street20Paved(p+new Vector2(i<2?.4f:-.4f,(i&1)==0?.4f:-.4f)))return false;
            if(Street20InHouse(p,1.3f))return false;
            if(Street20Near(street20JunctionBins,32,p,9))return false;
            if(Street20Near(street20Lots,16,p,4))return false;
            if(Data.spans.At(p)!=null)return false;
            if(Data.lakes.Nearby(WorldData.Cell(p))&&Data.lakes.Distance(p)>-3)return false;
            return !Side15Host.Side15Landing56(p);
        }
        // The wires of one span stay high enough over the ground and clear of roofs.
        bool Street20SpanFits(Vector2 a,Vector2 b){
            float length=Vector2.Distance(a,b);
            if(length<14||length>64)return false;
            float ya=Data.Height(a),yb=Data.Height(b);
            for(int i=1;i<16;i++){
                float t=i/16f;
                var p=Vector2.Lerp(a,b,t);
                float wire=Mathf.Lerp(ya,yb,t)+6.572f-.023f*160*t*(1-t)*(length/40);   // the lowest, slackest cable
                if(wire-Data.Height(p)<5.1f||Street20InHouse(p,.3f))return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- laying the streets
        struct Street20Piece{public Vector2[] points;public float[] half;}
        // Road records of one street, joined end to end, so that a line runs on over cell borders.
        List<(string name,List<Vector2> points,List<float> half)> Street20Chains(){
            var named=new SortedDictionary<string,List<WorldData.Road>>(StringComparer.Ordinal);
            foreach(var road in Data.roads){
                if(!Street20Street(road))continue;
                if(!named.TryGetValue(road.name,out var list))named[road.name]=list=new List<WorldData.Road>();
                list.Add(road);
            }
            var chains=new List<(string,List<Vector2>,List<float>)>();
            foreach(var street in named){
                var ends=new Dictionary<Vector2Int,List<WorldData.Road>>();
                foreach(var road in street.Value){
                    Street20Put(ends,Street20Bin(road.points[0],1),road);
                    Street20Put(ends,Street20Bin(road.points[road.points.Length-1],1),road);
                }
                var used=new HashSet<int>();
                foreach(var first in street.Value){
                    if(!used.Add(first.id))continue;
                    var points=new List<Vector2>();var half=new List<float>();
                    void Add(WorldData.Road road,bool reverse,bool skip){
                        int n=road.points.Length;
                        for(int i=skip?1:0;i<n;i++){
                            int k=reverse?n-1-i:i;
                            points.Add(road.points[k]);
                            half.Add(road.widths!=null?road.widths[Mathf.Min(k,road.widths.Length-1)]*.5f:WorldData.HalfWidths[road.type]);
                        }
                    }
                    Add(first,false,false);
                    for(int pass=0;pass<2;pass++){
                        while(true){
                            var tip=points[points.Count-1];
                            var key=Street20Bin(tip,1);
                            WorldData.Road next=null;bool reverse=false;
                            for(int x=-1;x<=1&&next==null;x++)for(int y=-1;y<=1&&next==null;y++)
                                if(ends.TryGetValue(key+new Vector2Int(x,y),out var list))foreach(var road in list){
                                    if(used.Contains(road.id))continue;
                                    if((road.points[0]-tip).sqrMagnitude<.6f){next=road;reverse=false;break;}
                                    if((road.points[road.points.Length-1]-tip).sqrMagnitude<.6f){next=road;reverse=true;break;}
                                }
                            if(next==null)break;
                            used.Add(next.id);
                            Add(next,reverse,true);
                        }
                        points.Reverse();half.Reverse();
                    }
                    chains.Add((street.Key,points,half));
                }
            }
            return chains;
        }

        void Street20Lay(Street20Network net){
            var buried=new HashSet<string>();
            foreach(var chain in Street20Chains()){
                var points=chain.points;
                var arc=new float[points.Count];
                for(int i=1;i<points.Count;i++)arc[i]=arc[i-1]+Vector2.Distance(points[i-1],points[i]);
                float total=arc[points.Count-1];
                if(total<30)continue;
                if(Street20Underground(chain.name)){buried.Add(chain.name);continue;}
                uint hash=Street20Hash(chain.name);
                // One side of the street for all of it, whichever way the records run.
                var span=points[points.Count-1]-points[0];
                if(span.x<0||span.x==0&&span.y<0){
                    points.Reverse();chain.half.Reverse();
                    for(int i=1;i<points.Count;i++)arc[i]=arc[i-1]+Vector2.Distance(points[i-1],points[i]);
                }
                int side=(hash&1)==0?1:-1;
                void Sample(float s,out Vector2 p,out Vector2 out_,out float half){
                    int i=1;
                    while(i<points.Count-1&&arc[i]<s)i++;
                    float t=Mathf.Clamp01((s-arc[i-1])/Mathf.Max(arc[i]-arc[i-1],.001f));
                    var a=points[i-1];var b=points[i];
                    var d=(b-a).normalized;
                    p=Vector2.Lerp(a,b,t);half=Mathf.Lerp(chain.half[i-1],chain.half[i],t);
                    out_=new Vector2(-d.y,d.x)*side;
                }
                int previous=-1;
                float last=-41;
                var run=new List<int>();
                float at=12;
                while(at<total-4){
                    bool placed=false;
                    // 38 to 45 m from the last one; farther only to get over a junction, a driveway row or a lot.
                    float from=previous<0?at:last+38;
                    float to=previous<0?at:Mathf.Min(last+45,total-1);
                    for(int tryAt=0;tryAt<8&&!placed;tryAt++){
                        float s=previous<0?from:from+((tryAt%2==0?3+tryAt/2:2-tryAt/2))*1f;
                        if(previous>=0&&(s>total-1||s<last+38||s>to+.01f))continue;
                        Sample(s,out var centre,out var outward,out float half);
                        if(Street20Buried(centre)||Street20Near(street20PostBins,48,centre+outward*(half+1),30))continue;
                        for(float off=.8f;off<=3.6f;off+=.4f){
                            var p=centre+outward*(half+off);
                            if(!Street20Free(p))continue;
                            if(previous>=0&&!Street20SpanFits(net.posts[previous].p,p))continue;
                            // The cross arm lies across the line; its own +x, where a lamp reaches, points at the road.
                            var toRoad=centre-p;
                            float yaw=Mathf.Atan2(-toRoad.y,toRoad.x);
                            int index=net.posts.Count;
                            net.posts.Add(new Street20Network.Post{p=p,yaw=yaw,added=true});
                            Street20Put(street20PostBins,Street20Bin(p,48),p);
                            run.Add(index);
                            if(previous>=0)Street20Wire(net,previous,index);
                            previous=index;last=s;at=s+38;placed=true;
                            break;
                        }
                    }
                    if(placed)continue;
                    if(previous>=0&&to+4>=last+45){
                        // Nothing fits in the usual range: one longer span, or the line ends here.
                        float s=last+46;
                        for(;s<=Mathf.Min(last+62,total-1)&&!placed;s+=2){
                            Sample(s,out var centre,out var outward,out float half);
                            if(Street20Buried(centre)||Street20Near(street20PostBins,48,centre+outward*(half+1),30))continue;
                            for(float off=.8f;off<=3.6f;off+=.4f){
                                var p=centre+outward*(half+off);
                                if(!Street20Free(p)||!Street20SpanFits(net.posts[previous].p,p))continue;
                                var toRoad=centre-p;
                                int index=net.posts.Count;
                                net.posts.Add(new Street20Network.Post{p=p,yaw=Mathf.Atan2(-toRoad.y,toRoad.x),added=true});
                                Street20Put(street20PostBins,Street20Bin(p,48),p);
                                run.Add(index);
                                Street20Wire(net,previous,index);
                                previous=index;last=s;at=s+38;placed=true;
                                break;
                            }
                        }
                        if(!placed){previous=-1;at=last+46;last=-41;}
                        continue;
                    }
                    at=previous<0?at+4:at+total;   // the end of the street
                }
                if(run.Count>0)net.streets++;
            }
            net.buried=buried.Count;
            // A pole with no neighbour carries nothing: leave it out.
            var wired=new bool[net.posts.Count];
            foreach(var s in net.spans){wired[s.a]=true;wired[s.b]=true;}
            var map=new int[net.posts.Count];
            int keep=0;
            for(int i=0;i<net.posts.Count;i++){
                if(!net.posts[i].added||wired[i]){map[i]=keep;net.posts[keep++]=net.posts[i];}else map[i]=-1;
            }
            net.posts.RemoveRange(keep,net.posts.Count-keep);
            for(int i=0;i<net.spans.Count;i++){var s=net.spans[i];s.a=map[s.a];s.b=map[s.b];net.spans[i]=s;}
            net.newPosts=net.posts.Count-net.oldPosts;
            // A transformer on one in seven. Lamps are AddStreetLamps' business (Wayside.cs), as on every other pole.
            for(int i=net.oldPosts;i<net.posts.Count;i++){
                var post=net.posts[i];
                if(Valley.Hash01(post.p.x,post.p.y,2041)<.15f){post.flags|=4;net.posts[i]=post;}
            }
        }
        void Street20Wire(Street20Network net,int a,int b){
            var pa=net.posts[a].p;var pb=net.posts[b].p;
            float ya=net.posts[a].yaw,yb=net.posts[b].yaw;
            // The two arms must point the same way, or the wires would cross.
            var u=new Vector2(Mathf.Cos(ya),-Mathf.Sin(ya));var v=new Vector2(Mathf.Cos(yb),-Mathf.Sin(yb));
            if(Vector2.Dot(u,v)<0)yb+=Mathf.PI;
            net.spans.Add(new Street20Network.Span{a=a,b=b,yawA=ya,yawB=yb,cell=WorldData.Cell(pa),added=true});
            net.newMetres+=Vector2.Distance(pa,pb);
        }
        // New line ends tie in to a pole of the old lines where one is within a span.
        void Street20Join(Street20Network net){
            var degree=new int[net.posts.Count];
            foreach(var s in net.spans){degree[s.a]++;degree[s.b]++;}
            if(net.newPosts>0){
                var old=new Dictionary<Vector2Int,List<int>>();
                for(int i=0;i<net.oldPosts;i++)if((net.posts[i].flags&3)!=2)Street20Put(old,Street20Bin(net.posts[i].p,64),i);
                var taken=new HashSet<int>();
                for(int i=net.oldPosts;i<net.posts.Count;i++){
                    if(degree[i]!=1)continue;
                    var p=net.posts[i].p;
                    int best=-1;float near=62*62;
                    var bin=Street20Bin(p,64);
                    for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)if(old.TryGetValue(bin+new Vector2Int(x,y),out var list))foreach(int k in list){
                        float d=(net.posts[k].p-p).sqrMagnitude;
                        if(d<near&&!taken.Contains(k)&&Street20SpanFits(p,net.posts[k].p)){near=d;best=k;}
                    }
                    if(best>=0){taken.Add(best);Street20Wire(net,i,best);degree[i]++;degree[best]++;}
                }
            }
        }
        // Old and new records of each cell, in the form the file has.
        void Street20Merge(Street20Network net){
            var posts=new Dictionary<Vector2Int,List<int>>();
            var wires=new Dictionary<Vector2Int,List<int>>();
            for(int i=net.oldPosts;i<net.posts.Count;i++)Street20Put(posts,WorldData.Cell(net.posts[i].p),i);
            for(int i=0;i<net.spans.Count;i++)if(net.spans[i].added)Street20Put(wires,net.spans[i].cell,i);
            var keys=new HashSet<Vector2Int>(waysideIndex.Keys);
            keys.UnionWith(posts.Keys);keys.UnionWith(wires.Keys);
            var output=new MemoryStream(waysideData.Length*4);
            var w=new BinaryWriter(output);
            var index=new Dictionary<Vector2Int,(int,int,int)>(keys.Count);
            foreach(var key in keys){
                bool had=waysideIndex.TryGetValue(key,out var page);
                posts.TryGetValue(key,out var p);wires.TryGetValue(key,out var s);
                int start=(int)output.Position;
                if(had)w.Write(waysideData,page.start,page.posts*16);
                if(p!=null)foreach(int i in p){
                    var post=net.posts[i];
                    w.Write(post.p.x);w.Write(post.p.y);w.Write(post.yaw);w.Write((int)post.flags);
                }
                if(had)w.Write(waysideData,page.start+page.posts*16,page.wires*24);
                if(s!=null)foreach(int i in s){
                    var span=net.spans[i];var a=net.posts[span.a].p;var b=net.posts[span.b].p;
                    w.Write(a.x);w.Write(a.y);w.Write(span.yawA);w.Write(b.x);w.Write(b.y);w.Write(span.yawB);
                }
                index[key]=(start,(had?page.posts:0)+(p?.Count??0),(had?page.wires:0)+(s?.Count??0));
            }
            w.Flush();
            net.bytes=output.ToArray();
            net.index=index;
        }
    }

    public sealed partial class WorldData
    {
        // Only the building outlines of a cell, for the power lines' plan.
        internal List<Footprint> Street20Outlines(Vector2Int cell){
            if(!directory.TryGetValue(cell,out var spec))return null;
            using var file=new FileStream(Path.Combine(folder,"world.bin"),FileMode.Open,FileAccess.Read,FileShare.Read);
            file.Seek(spec[0]+2,SeekOrigin.Begin);
            using var br=new BinaryReader(new DeflateStream(file,CompressionMode.Decompress));
            var meta=JArray.Parse(Encoding.UTF8.GetString(br.ReadBytes(br.ReadInt32())));
            var into=new List<Footprint>();
            foreach(var item in meta[1])into.Add(new Footprint{center=new Vector2((float)item[0],(float)item[1]),
                half=new Vector2((float)item[2],(float)item[3])*.5f,cos=Mathf.Cos((float)item[4]),sin=Mathf.Sin((float)item[4]),poly=Decode(item[5])});
            return into;
        }
    }
}
