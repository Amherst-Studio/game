#if AMHERST_TESTS
using System;
using System.Text;
using UnityEngine;
using Debug=UnityEngine.Debug;

// What holds a walker at a post, and whether the walker the player really has (Move10) is held there too.
// -solidSlides prints the totals for both; -walk12Why also lists the shapes at every place a walk ended.
namespace Amherst
{
    public sealed partial class Neighborhood {
        // -amherstTest -hitch131Compare runs before the first placement, with no live player or other reads.
        bool hitch131Compare=Valley.Testing&&Valley.Has("-hitch131Compare");
        int hitch131Pair;
        int hitch131Expected;
        HashCode hitch131Hash;
        WorldData.Tile hitch131Tile;

        // Upload discards the CPU copy. Include the actual source buffers before returning the loan.
        void Hitch131Surface(SurfaceBuffers src){
            hitch131Hash.Add(src.vertexCount);
            for(int i=0;i<src.vertexCount;i++){
                hitch131Hash.Add(src.vertices[i]);hitch131Hash.Add(src.normals[i]);hitch131Hash.Add(src.uv[i]);
            }
            for(int i=0;i<src.groupCount;i++){
                hitch131Hash.Add(src.groups[i].Count);
                foreach(int index in src.groups[i])hitch131Hash.Add(index);
            }
        }
        void Hitch131Ground(GroundCut cut){
            foreach(var point in cut.points){
                hitch131Hash.Add(point.p);hitch131Hash.Add(point.normal);hitch131Hash.Add(point.tangent);hitch131Hash.Add(point.uv);
            }
            foreach(var list in cut.faces){
                hitch131Hash.Add(list.Count);
                foreach(int index in list)hitch131Hash.Add(index);
            }
            void Color(Color32 c)=>hitch131Hash.Add(c.r|(c.g<<8)|(c.b<<16)|(c.a<<24));
            if(cut.wear39!=null)foreach(var c in cut.wear39)Color(c);
            foreach(var c in cut.cover)Color(c);
            foreach(var c in cut.tint)Color(c);
        }
        int Hitch131Result(Block b){
            hitch131Hash.Add(b.lower);hitch131Hash.Add(b.upper);hitch131Hash.Add(b.glassIndex);
            foreach(var h in b.tile.houses){
                hitch131Hash.Add(h.center);hitch131Hash.Add(h.half);hitch131Hash.Add(h.sin);hitch131Hash.Add(h.cos);
                hitch131Hash.Add(h.low);hitch131Hash.Add(h.radiusAware);hitch131Hash.Add(h.tall);hitch131Hash.Add(h.rally);
                if(h.poly!=null)foreach(var v in h.poly)hitch131Hash.Add(v);
            }
            foreach(var t in b.grove){
                hitch131Hash.Add(t.species);hitch131Hash.Add(t.pose);hitch131Hash.Add(t.trim);
                hitch131Hash.Add(t.model13);hitch131Hash.Add(t.yardRoot);hitch131Hash.Add(t.treeWell);
            }
            foreach(var batch in b.elements){
                hitch131Hash.Add(batch.Key);
                foreach(var pose in batch.Value)hitch131Hash.Add(pose);
            }
            if(b.front22!=null)foreach(var front in b.front22){
                hitch131Hash.Add(front.kind);hitch131Hash.Add(front.at);hitch131Hash.Add(front.face);
                hitch131Hash.Add(front.roll);hitch131Hash.Add(front.width);hitch131Hash.Add(front.close);
            }
            if(b.fixedCars!=null)foreach(var car in b.fixedCars)hitch131Hash.Add(car);
            if(b.walks!=null)foreach(var p in b.walks)hitch131Hash.Add(p);
            if(b.details){
                int next=0;
                for(int i=0;i<b.details.subMeshCount;i++){
                    var part=b.details.GetSubMesh(i);
                    if(part.indexStart!=next||part.firstVertex!=next||part.vertexCount!=part.indexCount)
                        throw new InvalidOperationException($"HITCH131 landmark range {i}");
                    hitch131Hash.Add(part.bounds);
                    next+=part.indexCount;
                }
                if(next!=b.details.vertexCount)throw new InvalidOperationException("HITCH131 landmark coverage");
            }
            if(b.detailSlots!=null)foreach(int slot in b.detailSlots)hitch131Hash.Add(slot);
            // Only cut beds and the garage still have a ground mesh. Elsewhere the terrain carries the wheels.
            if(b.ground!=null){
                foreach(var v in b.ground.vertices)hitch131Hash.Add(v);
                foreach(var index in b.ground.triangles)hitch131Hash.Add(index);
            }
            foreach(var box in b.root.GetComponentsInChildren<BoxCollider>(true)){
                hitch131Hash.Add(box.center);hitch131Hash.Add(box.size);
            }
            foreach(var filter in b.root.GetComponentsInChildren<MeshFilter>(true)){
                var mesh=filter.sharedMesh;
                hitch131Hash.Add(filter.transform.localToWorldMatrix);
                if(!mesh)continue;
                hitch131Hash.Add(mesh.bounds);hitch131Hash.Add(mesh.vertexCount);hitch131Hash.Add(mesh.subMeshCount);
                for(int i=0;i<mesh.subMeshCount;i++)hitch131Hash.Add(mesh.GetIndexCount(i));
            }
            return hitch131Hash.ToHashCode();
        }
        void Hitch131Pair(){
            if(Valley.Headless||host||active.Count!=0)throw new InvalidOperationException("HITCH131 needs a fresh graphics run");
            int n=hitch131Pair/2;
            bool sliced=(hitch131Pair&1)!=0;
            var key=n<42?new Vector2Int(n%6-6,6+n/6):new Vector2Int(n-38,-8);
            var at=WorldData.Origin(key)+Vector2.one*72;
            if(hitch131Tile==null){
                hitch131Hash=default;
                if(!sliced)hitch131Tile=Prepare(Data,key,ForCell(key),TakePixels());
                else{
                    if(!jobs.TryGetValue(key,out var task)){Request(key);return;}
                    if(!task.IsCompleted)return;
                    hitch131Tile=task.GetAwaiter().GetResult();
                    jobs.Remove(key);
                }
            }
            if(!Attach(hitch131Tile,at,sliced)){
                if(!sliced||active.ContainsKey(key)||building49.root.activeSelf)throw new InvalidOperationException("HITCH131 partial block visible "+key);
                return;
            }
            if(!active[key].root.activeSelf||active[key].tile.scratch!=null||building49!=null)
                throw new InvalidOperationException("HITCH131 incomplete publication "+key);
            Fill18();
            int result=Hitch131Result(active[key]);
            Retire(key);
            hitch131Tile=null;
            if(!sliced)hitch131Expected=result;
            else if(hitch131Expected!=result)throw new InvalidOperationException($"HITCH131 mismatch {key} {hitch131Expected:X8} {result:X8}");
            if(++hitch131Pair<88)return;
            Debug.Log("HITCH131 matched 44 complete and resumed blocks");
            hitch131Compare=false;
            Application.Quit(0);
        }
    }

    public sealed partial class Homecoming
    {
        static bool Walk12Site(int si){
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-walk12Sites");
            return i<0||i+1>=args.Length||(","+args[i+1]+",").Contains(","+si+",");
        }
        int walk12Real,walk12Tries,walk12OldWalker,walk12Fair,walk12RealHeld,walk12OldHeld,walk12PathHeld;
        readonly int[] walk12Grid=new int[64*64],walk12Queue=new int[64*64];
        // Is there a way past at all for a body of this size, within the length of the walk? A fence or a
        // close row of posts has none, and stopping there is what it is for.
        bool Walk12Way((string kind,Vector2 p,float r,Vector2 normal) o,Vector2 from,Vector2 dir){
            const float Cell=.1f;const int N=64,Most=40;
            int n=Solid8Around(o.p,5);
            var origin=o.p-Vector2.one*(N*.5f*Cell);
            System.Array.Clear(walk12Grid,0,walk12Grid.Length);
            int start=Mathf.RoundToInt((from.y-origin.y)/Cell)*N+Mathf.RoundToInt((from.x-origin.x)/Cell);
            walk12Grid[start]=1;walk12Queue[0]=start;int head=0,tail=1;
            while(head<tail){
                int at=walk12Queue[head++],steps=walk12Grid[at];
                if(steps>Most)break;
                int x=at%N,y=at/N;
                var here=origin+new Vector2(x,y)*Cell;
                if(Vector2.Dot(here-o.p,dir)>.3f&&(here-o.p).magnitude>o.r)return true;
                for(int k=0;k<8;k++){
                    int u=x+(k==0||k==4||k==5?1:k==1||k==6||k==7?-1:0),v=y+(k==2||k==4||k==6?1:k==3||k==5||k==7?-1:0);
                    if(u<0||v<0||u>=N||v>=N||walk12Grid[v*N+u]!=0)continue;
                    var p=origin+new Vector2(u,v)*Cell;bool free=true;
                    for(int i=0;i<n&&free;i++)free=solid8Close[i].Distance(p,out _)>=solid8Close[i].walk-.01f;
                    if(free)free=!town.Blocked(p,.24f)&&!BridgeBarrier(p,.24f);
                    walk12Grid[v*N+u]=free?steps+1:-1;
                    if(free)walk12Queue[tail++]=v*N+u;
                }
            }
            return false;
        }

        bool Walk12RealPast((string kind,Vector2 p,float r,Vector2 normal) o,Vector2 from,Vector2 dir,out Vector2 end){
            var keep=player;var keepFloor=floor;float keepY=m10Y;
            player=from;floor=null;m10AskCount=m10AskNext=0;
            Move10Gather(player,6);
            m10Y=Move10Top(player,Move10Base(player),Move10Base(player)+.3f,.05f);
            for(int i=0;i<120;i++){
                if(i%8==0)Move10Gather(player,6);
                Move10Travel(dir*.04f,false,out _);
            }
            end=player;player=keep;floor=keepFloor;m10Y=keepY;m10GatherAt=new Vector2(1e9f,0);
            return Vector2.Dot(end-o.p,dir)>.3f&&(end-o.p).magnitude>o.r;
        }
        void Walk12Note((string kind,Vector2 p,float r,Vector2 normal) o,Vector2 from,Vector2 end,Vector2 dir,bool ok,string site){
            walk12Tries++;
            bool real=Walk12RealPast(o,from,dir,out var realEnd);
            if(real)walk12Real++;
            if(ok)walk12OldWalker++;
            // As the probe counts: a walk that the game holds even without these shapes is nobody's fault.
            if(!ok||!real){
                var q=from;
                Solid8Alone(()=>{for(int i=0;i<120;i++)q=Solid8Walk(q,dir);return true;});
                if(Vector2.Dot(q-o.p,dir)>.3f){walk12Fair++;if(!real){walk12RealHeld++;if(Walk12Way(o,from,dir)){walk12PathHeld++;if(Valley.Has("-walk12Why"))Debug.Log(FormattableString.Invariant($"AMHERST walk12 way {o.kind} {o.p.x:F3},{o.p.y:F3} from {from.x:F3},{from.y:F3} site {site}"));}}if(!ok)walk12OldHeld++;}
            }else walk12Fair++;
            if((!ok||!real)&&Valley.Has("-walk12Why")){
                Walk12Why(o,"old",ok,from,end,dir,site);
                if(!real)Walk12Why(o,"real",false,from,realEnd,dir,site);
            }
        }
        void Walk12Why((string kind,Vector2 p,float r,Vector2 normal) o,string who,bool ok,Vector2 from,Vector2 end,Vector2 dir,string site){
            if(ok)return;
            var say=new StringBuilder(FormattableString.Invariant($"AMHERST walk12 why {who} {site} {o.kind} o {o.p.x:F3},{o.p.y:F3} r {o.r:F3} from {from.x:F3},{from.y:F3} end {end.x:F3},{end.y:F3} dir {dir.x:F3},{dir.y:F3}"));
            var next=end+dir*.04f;
            var keep=player;player=end;
            say.Append(FormattableString.Invariant($" bar {(BridgeBarrier(next,.24f)?"bridge,":"")}{(town.Blocked(next,.24f)?"town,":"")}{(InParkedCar(next)?"car,":"")}{(GroveLedge(next)?"ledge,":"")}{(WalkBarred(next)?"walkbarred,":"")}"));
            player=keep;
            int n=solid8.Query(end,1.6f,solid8Found);
            for(int i=0;i<n;i++){
                var s=solid8Found[i];float d=s.Distance(end,out _);
                if(d>1.2f)continue;
                say.Append(FormattableString.Invariant($" |{s.source} {(s.circle?"c":"b")} {s.c.x:F3},{s.c.y:F3} {(s.circle?s.r:s.hx):F3},{(s.circle?0:s.hz):F3} a {s.axis.x:F3},{s.axis.y:F3} w {s.walk:F2} y {s.y0-data.Height(end):F2},{s.y1-data.Height(end):F2} d {d:F3}"));
            }
            Debug.Log(say.ToString());
        }
    }
}
#endif
