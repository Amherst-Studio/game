using System;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Collections;
using UnityEngine;
using Kind=Amherst.KerbsideKit.Kind;
using Debug=UnityEngine.Debug;

// Everything that looks solid is solid. One list of simple shapes (circles and
// oriented boxes), gathered per streamed cell from what the game draws, serves
// both the walker (plain 2D maths, with sliding) and the car (a pool of real
// static colliders kept around it). -solidShow draws it.
namespace Amherst
{
    // A small thing that gives way. Break hides the instanced original and drops a
    // loose copy of the same mesh. 'strength' is the impulse in N s that fells it.
    public sealed class SolidBreakable : MonoBehaviour {
        public float strength;
        public bool broken;
        internal Solid8Shape shape;
        public void Break(Vector3 point,Vector3 impulse){
            if(broken)return;
            // A test prop has no drawn original to hide: it just goes.
            if(shape==null){broken=true;gameObject.SetActive(false);return;}
            if(shape.dead)return;
            broken=true;
            Homecoming.Game?.Solid8Break(this,point,impulse);
        }
        void OnCollisionEnter(Collision c){
            var body=c.rigidbody;
            if(body==null||broken||body.gameObject.layer==14&&strength>160)return;   // 14: a person (Rag10)
            var v=body.linearVelocity;
            float speed=Mathf.Max(v.magnitude,c.relativeVelocity.magnitude);
            if(speed<Mathf.Max(1.2f,strength/1490f))return;
            var along=v.sqrMagnitude>.01f?v.normalized:-c.relativeVelocity.normalized;
            Break(c.contactCount>0?c.GetContact(0).point:transform.position,along*(speed*Mathf.Max(20,strength*.05f)));
        }
    }

    internal enum Solid8Source:byte{Building,Tree,Pole,Post,Prop,Mailbox,Car,Rail,Mesh,Porch,Transit}

    internal sealed class Solid8Shape{
        public Vector2 c,axis;          // axis: local x of a box, unit
        public float hx,hz,r;           // box half extents, or circle radius when circle
        public float y0,y1,walk;        // vertical extent (world) and the walker's body radius against it
        public bool circle,dead;
        internal bool boulder444;
        public byte give;               // Homecoming.Give30...: breaks off under a vehicle (Breakaway30.cs)
        public Solid8Source source;
        public float strength;          // >0: breakable
        // A shape has at most one live proxy. Only physical proxies have a pool index.
        internal Homecoming.Solid8Slot proxy;
        public int slot=>proxy?.index??-1;
        public int stamp;
        internal GameObject cameraOwner;
        public bool traced;
        // How to find and hide the drawn original of a breakable.
        public Vector2Int cell;
        public int element=int.MinValue;   // element id, or Kind for a street prop, or species for a tree
        public Matrix4x4 pose;
        // Round to wire precision first, so a streamed-in prop and its replay use the same key.
        public static long KeyAt(Vector2 at,int source){
            int x=Mathf.RoundToInt(at.x*100),y=Mathf.RoundToInt(at.y*100);
            return ((long)Mathf.RoundToInt(x*.1f)<<32)^(uint)Mathf.RoundToInt(y*.1f)^((long)source<<56);
        }
        public long Key=>give!=0?Homecoming.Key30(c,source):KeyAt(c,(int)source);
        public float Reach=>circle?r:Mathf.Sqrt(hx*hx+hz*hz);
        // Signed distance from p to the surface, and the outward direction there.
        public float Distance(Vector2 p,out Vector2 n){
            var d=p-c;
            if(circle){
                float m=d.magnitude;
                n=m>1e-5f?d/m:Vector2.right;
                return m-r;
            }
            float u=d.x*axis.x+d.y*axis.y,v=d.y*axis.x-d.x*axis.y;
            float ex=Mathf.Abs(u)-hx,ez=Mathf.Abs(v)-hz;
            var z=new Vector2(-axis.y,axis.x);
            if(ex>0||ez>0){
                float ax=Mathf.Max(ex,0),az=Mathf.Max(ez,0),len=Mathf.Sqrt(ax*ax+az*az);
                n=(axis*(Mathf.Sign(u)*ax)+z*(Mathf.Sign(v)*az))/len;
                return len;
            }
            if(ex>ez){n=axis*(u<0?-1:1);return ex;}
            n=z*(v<0?-1:1);return ez;
        }
    }

    internal struct Solid8Seg{public Vector2 a,b;public float lo,hi,halfWidth444;}

    // Turns drawn triangles into wall segments: the upright faces near ground level,
    // projected to the plan and joined along their lines. Safe on a worker thread.
    internal static class Solid8Mesh{
        struct Run{public float t0,t1,lo,hi;}
        sealed class Lines{
            readonly Dictionary<long,List<Run>> lines=new Dictionary<long,List<Run>>(512);
            const float Turn=Mathf.PI/60,Step=.08f;
            public void Add(WorldData data,Vector3 a,Vector3 b,Vector3 c){
                var n=Vector3.Cross(b-a,c-a);
                float len=n.magnitude;
                if(len<2e-4f||Mathf.Abs(n.y)>len*.5f)return;
                float lo=Mathf.Min(a.y,Mathf.Min(b.y,c.y)),hi=Mathf.Max(a.y,Mathf.Max(b.y,c.y));
                Vector2 p=new Vector2(a.x,-a.z),q=new Vector2(b.x,-b.z),s=new Vector2(c.x,-c.z);
                float ground=data.Height((p+q+s)/3);
                if(lo-ground>1.25f||hi-ground<.2f)return;
                float pq=(p-q).sqrMagnitude,ps=(p-s).sqrMagnitude,qs=(q-s).sqrMagnitude;
                if(ps>=pq&&ps>=qs)q=s;else if(qs>=pq&&qs>=ps)p=s;
                var d=q-p;
                float m=d.magnitude;
                if(m<.012f||m>60)return;
                float angle=Mathf.Atan2(d.y,d.x);if(angle<0)angle+=Mathf.PI;
                int k=Mathf.RoundToInt(angle/Turn)%60;
                var dir=new Vector2(Mathf.Cos(k*Turn),Mathf.Sin(k*Turn));
                var mid=(p+q)*.5f;
                float off=Vector2.Dot(mid,new Vector2(-dir.y,dir.x)),t=Vector2.Dot(mid,dir);
                // Offsets are taken from the map origin: two degrees of rounding would move a wall far
                // away, so key on the offset the segment really has along the rounded normal.
                long key=((long)k<<40)^(long)(uint)Mathf.RoundToInt(off/Step);
                if(!lines.TryGetValue(key,out var list))lines[key]=list=new List<Run>(2);
                list.Add(new Run{t0=t-m*.5f,t1=t+m*.5f,lo=lo,hi=hi});
            }
            public void Finish(WorldData data,List<Solid8Seg> into){
                foreach(var line in lines){
                    int k=(int)(line.Key>>40);
                    float off=unchecked((int)(uint)line.Key)*Step;
                    var dir=new Vector2(Mathf.Cos(k*Turn),Mathf.Sin(k*Turn));
                    var normal=new Vector2(-dir.y,dir.x);
                    var list=line.Value;
                    // First stack faces covering the same stretch, then join neighbours of like height.
                    list.Sort((x,y)=>{int c=Mathf.RoundToInt(x.t0*20).CompareTo(Mathf.RoundToInt(y.t0*20));if(c!=0)return c;
                        c=Mathf.RoundToInt(x.t1*20).CompareTo(Mathf.RoundToInt(y.t1*20));return c!=0?c:x.lo.CompareTo(y.lo);});
                    int keep=0;
                    for(int i=1;i<list.Count;i++){
                        Run top=list[keep],next=list[i];
                        if(Mathf.Abs(next.t0-top.t0)<.06f&&Mathf.Abs(next.t1-top.t1)<.06f&&next.lo<=top.hi+.12f){
                            top.hi=Mathf.Max(top.hi,next.hi);top.lo=Mathf.Min(top.lo,next.lo);list[keep]=top;
                        }else list[++keep]=next;
                    }
                    list.RemoveRange(keep+1,list.Count-keep-1);
                    list.Sort((x,y)=>x.t0.CompareTo(y.t0));
                    var run=list[0];
                    for(int i=1;i<=list.Count;i++){
                        if(i<list.Count){
                            var next=list[i];
                            if(next.t0<=run.t1+.12f&&Mathf.Abs(next.hi-run.hi)<.35f&&Mathf.Abs(next.lo-run.lo)<.7f){
                                run.t1=Mathf.Max(run.t1,next.t1);run.lo=Mathf.Min(run.lo,next.lo);run.hi=Mathf.Max(run.hi,next.hi);
                                continue;
                            }
                        }
                        var a=normal*off+dir*run.t0;var b=normal*off+dir*run.t1;
                        float ground=data.Height((a+b)*.5f);
                        if(run.hi-ground>=.42f&&run.lo-ground<=1.25f&&run.hi-run.lo>=.32f)
                            into.Add(new Solid8Seg{a=a,b=b,lo=run.lo,hi=run.hi});
                        if(i<list.Count)run=list[i];
                    }
                }
            }
        }
        // The map packs each boulder as 20 faces. Projecting only steep faces leaves a hollow shell.
        static bool Boulder444(WorldData data,Vector3[] v,List<int> indices,int at,List<Solid8Seg> into){
            const string faces="ABCBDCDECEFCFACBGDAHBFIAEJFDKEGHLHILIJLJKLKGLGBHHAIIFJJEKKDG";
            if(at+faces.Length>indices.Count)return false;
            // DecodeSurface reverses each triangle's winding.
            int first=indices[at];
            if(first+60>v.Length||v[first+1]!=v[first+3]||v[first+2]!=v[first+5])return false;
            Span<Vector3> corners=stackalloc Vector3[12];
            int count=0;
            for(int j=0;j<faces.Length;j++){
                if(indices[at+j]!=first+j+(j%3==1?1:j%3==2?-1:0))return false;
                int k=faces[j]-'A';
                if(k==count)corners[count++]=v[first+j];
                else if(corners[k]!=v[first+j])return false;
            }
            Vector2 Map(Vector3 p)=>new Vector2(p.x,-p.z);
            var mid=(Map(corners[0])+Map(corners[10]))*.5f;
            var axis=(Map(corners[0])-Map(corners[6])).normalized;
            var normal=new Vector2(-axis.y,axis.x);
            float x=0,z=0,lo=float.PositiveInfinity,hi=float.NegativeInfinity;
            for(int j=0;j<count;j++){
                var p=Map(corners[j])-mid;
                x=Mathf.Max(x,Mathf.Abs(Vector2.Dot(axis,p)));
                z=Mathf.Max(z,Mathf.Abs(Vector2.Dot(normal,p)));
                lo=Mathf.Min(lo,corners[j].y);hi=Mathf.Max(hi,corners[j].y);
            }
            if(x<.35f||z<.1f||x>2||z>2||hi-lo<.32f)return false;
            // The downhill edge sets the step for the whole rock. Consume low rocks too,
            // or their individual faces can still turn into walls.
            float low=data.Height(mid),high=low;
            void Sample(Vector2 p){
                float h=data.Height(p);
                low=Mathf.Min(low,h);high=Mathf.Max(high,h);
            }
            void Edge(Vector2 a,Vector2 b){
                Sample(a);
                // Height is linear between the edges of the 3 m terrain triangles.
                void Cuts(float start,float end){
                    for(float t=(Mathf.Floor(Mathf.Min(start,end)/3)+1)*3;t<Mathf.Max(start,end);t+=3)
                        Sample(a+(b-a)*((t-start)/(end-start)));
                }
                Cuts(a.x,b.x);Cuts(a.y,b.y);Cuts(a.x+a.y,b.x+b.y);
            }
            var u=axis*x;var w=normal*z;
            Edge(mid-u-w,mid+u-w);Edge(mid+u-w,mid+u+w);
            Edge(mid+u+w,mid-u+w);Edge(mid-u+w,mid-u-w);
            if(hi<low+.4f||lo>high+1.5f)return true;
            into.Add(new Solid8Seg{a=mid-axis*x,b=mid+axis*x,halfWidth444=z,lo=lo,hi=hi});
            return true;
        }
        public static double WorkerTotal,WorkerWorst;
        public static int WorkerCells;
        public static List<Solid8Seg> Surfaces(WorldData data,Neighborhood.SurfaceBuffers s){
            var watch=System.Diagnostics.Stopwatch.StartNew();
            var into=new List<Solid8Seg>(256);
            var lines=new Lines();
            var v=s.vertices;
            if(s.groups!=null)for(int g=0;g<s.groupCount;g++){
                var t=s.groups[g];
                for(int i=0;i+2<t.Count;i+=3){
                    if(g==0&&Boulder444(data,v,t,i,into)){i+=57;continue;}
                    lines.Add(data,v[t[i]],v[t[i+1]],v[t[i+2]]);
                }
            }else if(s.order!=null)for(int i=0;i+2<s.vertexCount;i+=3)lines.Add(data,v[s.order[i]],v[s.order[i+1]],v[s.order[i+2]]);
            lines.Finish(data,into);
            double ms=watch.Elapsed.TotalMilliseconds;
            WorkerTotal+=ms;WorkerWorst=System.Math.Max(WorkerWorst,ms);WorkerCells++;
            return into;
        }
        // Raw packed triangles: positions in the first half, 36 bytes each.
        public static List<Solid8Seg> Raw(WorldData data,byte[] raw){
            var into=new List<Solid8Seg>(256);
            var lines=new Lines();
            var f=System.Runtime.InteropServices.MemoryMarshal.Cast<byte,float>(raw.AsSpan(0,raw.Length/72*72));
            int n=raw.Length/72*3;
            for(int i=0;i+2<n;i+=3){
                int k=i*3;
                lines.Add(data,new Vector3(f[k],f[k+1],-f[k+2]),new Vector3(f[k+3],f[k+4],-f[k+5]),new Vector3(f[k+6],f[k+7],-f[k+8]));
            }
            lines.Finish(data,into);
            return into;
        }
        public static List<Solid8Seg> Triangles(WorldData data,List<Vector3> world){
            var into=new List<Solid8Seg>(256);
            var lines=new Lines();
            for(int i=0;i+2<world.Count;i+=3)lines.Add(data,world[i],world[i+1],world[i+2]);
            lines.Finish(data,into);
            return into;
        }
    }

    // Shapes gathered per cell and hashed in four metre buckets.
    internal sealed class Solid8World{
        public const float Bucket=4;
        public sealed class CellShapes{
            public object block,fabric;
            public KerbsideProps.CellData street;
            public int props,parts;
            internal float? lotShare425;   // Only cells with parking depend on the time of day.
            internal Solid8World gathering312;
            public readonly List<Solid8Shape> shapes=new List<Solid8Shape>(256);
            public System.Threading.Tasks.Task work;   // the drawn faces, by a worker (solid21)
        }
        // A cell made ahead: its shapes are collected in a world of their own and join this one all at once.
        public readonly bool loose;
        public CellShapes next;
        public Vector2Int nextKey;
        public int nextAsked;                        // the last frame somebody still wanted it
        internal List<Vector2> stems312;
        internal List<WorldData.Footprint> outlines312;
        internal int house312,frame312;
        public Solid8World(HashSet<long> known=null){
            loose=known!=null;broken=known??new HashSet<long>();
            // Unpublished shapes never enter the live spatial index.
            if(!loose){
                cells=new Dictionary<Vector2Int,CellShapes>(64);
                buckets=new Dictionary<Vector2Int,List<Solid8Shape>>(4096);
            }
        }
        public void Publish(Vector2Int key,CellShapes cell){
            Drop(key);
            cells[key]=cell;
            // Broken while the cell was in the making.
            cell.shapes.RemoveAll(s=>s.strength>0&&broken.Contains(s.Key));
            foreach(var s in cell.shapes)Spread(s,true);
        }
        public readonly Dictionary<Vector2Int,CellShapes> cells;
        public readonly Dictionary<Vector2Int,List<Solid8Shape>> buckets;
        public readonly HashSet<long> broken;
        public double worstBuild,buildTotal;
        public int builds,stamp;
        static Vector2Int At(Vector2 p)=>new Vector2Int(Mathf.FloorToInt(p.x/Bucket),Mathf.FloorToInt(p.y/Bucket));
        void Spread(Solid8Shape s,bool add){
            var reach=s.circle?new Vector2(s.r,s.r):new Vector2(
                Mathf.Abs(s.axis.x)*s.hx+Mathf.Abs(s.axis.y)*s.hz,Mathf.Abs(s.axis.y)*s.hx+Mathf.Abs(s.axis.x)*s.hz);
            Vector2Int a=At(s.c-reach),b=At(s.c+reach);
            for(int x=a.x;x<=b.x;x++)for(int y=a.y;y<=b.y;y++){
                var k=new Vector2Int(x,y);
                if(!buckets.TryGetValue(k,out var list)){if(!add)continue;buckets[k]=list=new List<Solid8Shape>(4);}
                if(add)list.Add(s);
                else{list.Remove(s);if(list.Count==0)buckets.Remove(k);}
            }
        }
        public void Add(CellShapes cell,Solid8Shape s){cell.shapes.Add(s);if(!loose)Spread(s,true);}
        public void Kill(Solid8Shape s){if(!s.dead){s.dead=true;Spread(s,false);}}
        public void Drop(Vector2Int key){
            if(next!=null&&nextKey==key)next=null;
            if(!cells.TryGetValue(key,out var cell))return;
            foreach(var s in cell.shapes)Kill(s);
            cells.Remove(key);
        }
        // Every live shape whose buckets touch the square around p. Appends each once.
        public int Query(Vector2 p,float radius,Solid8Shape[] into,float floor=float.NegativeInfinity){
            stamp++;
            int n=0;
            Vector2Int a=At(p-new Vector2(radius,radius)),b=At(p+new Vector2(radius,radius));
            for(int x=a.x;x<=b.x;x++)for(int y=a.y;y<=b.y;y++){
                if(!buckets.TryGetValue(new Vector2Int(x,y),out var list))continue;
                for(int i=0;i<list.Count;i++){
                    var s=list[i];
                    if(s.stamp==stamp||n>=into.Length||s.y1<floor)continue;
                    s.stamp=stamp;into[n++]=s;
                }
            }
            return n;
        }
    }

    public sealed partial class Neighborhood{
        // Faces of landmarks and hand-built scenery, found while their bytes are in hand.
        internal readonly Dictionary<Vector2Int,List<Solid8Seg>> solid8Baked=new Dictionary<Vector2Int,List<Solid8Seg>>();
        void Solid8Raw(byte[] raw){
            foreach(var s in Solid8Mesh.Raw(Data,raw)){
                var k=WorldData.Cell((s.a+s.b)*.5f);
                if(!solid8Baked.TryGetValue(k,out var list))solid8Baked[k]=list=new List<Solid8Seg>();
                list.Add(s);
            }
        }
        readonly Dictionary<object,List<Solid8Seg>[]> solid8Kits=new Dictionary<object,List<Solid8Seg>[]>();

        internal object Solid8Block(Vector2Int k)=>active.TryGetValue(k,out var b)&&b.tile!=null?b:null;
        internal object Solid8Fabric(Vector2Int k)=>fabric!=null&&fabricLive.TryGetValue(k,out var live)?live.groups:null;
        internal int Solid8Parts(Vector2Int k)=>active.TryGetValue(k,out var b)&&b.tile!=null?b.tile.houses.Count+b.grove.Count:0;


        static bool Solid8Near(List<Vector2> points,Vector2 p,float r){
            foreach(var q in points)if((q-p).sqrMagnitude<r*r)return true;
            return false;
        }
        Solid8Shape Solid8Circle(Solid8World w,Solid8World.CellShapes into,Solid8Source source,Vector2 c,float r,float y0,float y1,float walk,float strength=0){
            var s=new Solid8Shape{circle=true,c=c,r=r,y0=y0,y1=y1,walk=walk,source=source,strength=strength};
            if(strength>0&&w.broken.Contains(s.Key))return s;
            w.Add(into,s);return s;
        }
        Solid8Shape Solid8Rect(Solid8World w,Solid8World.CellShapes into,Solid8Source source,Vector2 c,Vector2 axis,float hx,float hz,float y0,float y1,float walk,float strength=0){
            var s=new Solid8Shape{c=c,axis=axis,hx=hx,hz=hz,y0=y0,y1=y1,walk=walk,source=source,strength=strength};
            if(into.block is Block owner && source is (Solid8Source.Mesh or Solid8Source.Porch or Solid8Source.Rail))
                s.cameraOwner=owner.root;
            if(strength>0&&w.broken.Contains(s.Key))return s;
            w.Add(into,s);return s;
        }
        // A wall from a to b, cut into pieces short enough to follow the slope.
        void Solid8Wall(Solid8World w,Solid8World.CellShapes into,Solid8Source source,Vector2 a,Vector2 b,float thick,float height,float walk){
            var d=b-a;float len=d.magnitude;
            if(len<.02f)return;
            var axis=d/len;
            int n=Mathf.Max(1,Mathf.CeilToInt(len/4));
            for(int i=0;i<n;i++){
                var mid=a+axis*(len*(i+.5f)/n);
                float g=Data.Height(mid);
                Solid8Rect(w,into,source,mid,axis,len/n*.5f,thick,g-.6f,g+height,walk);
            }
        }
        void Solid8Outline(Solid8World w,Solid8World.CellShapes into,Solid8Source source,WorldData.Footprint f,float height){
            // The walker meets an outline exactly as Blocked() does: a polygon at its edge, a box with his radius.
            if(f.poly!=null&&f.poly.Length>2){
                for(int i=0,j=f.poly.Length-1;i<f.poly.Length;j=i++)
                    Solid8Wall(w,into,source,f.poly[j],f.poly[i],.04f,height,f.radiusAware?.2f:.06f);
                return;
            }
            var u=new Vector2(f.cos,f.sin)*f.half.x;var v=new Vector2(-f.sin,f.cos)*f.half.y;
            var c=f.center;
            Solid8Wall(w,into,source,c-u-v,c+u-v,.04f,height,.2f);Solid8Wall(w,into,source,c+u-v,c+u+v,.04f,height,.2f);
            Solid8Wall(w,into,source,c+u+v,c-u+v,.04f,height,.2f);Solid8Wall(w,into,source,c-u+v,c-u-v,.04f,height,.2f);
        }
        static bool Solid8Within(WorldData.Footprint f,Vector2 p,float margin){
            if(f.Contains(p,0))return true;
            if(f.poly==null||f.poly.Length<3)return f.Contains(p,margin);
            if((p-f.center).sqrMagnitude>(f.half.sqrMagnitude+margin*margin+2*margin*f.half.magnitude))return false;
            for(int i=0,j=f.poly.Length-1;i<f.poly.Length;j=i++){
                Vector2 a=f.poly[j],e=f.poly[i]-a;
                if((p-a-e*Mathf.Clamp01(Vector2.Dot(p-a,e)/Mathf.Max(1e-4f,e.sqrMagnitude))).sqrMagnitude<margin*margin)return true;
            }
            return false;
        }

        // Upright drawn faces: thin walls, and compact clumps of short faces as one post.
        sealed class Solid8Scratch {   // one for each thread
            internal readonly Dictionary<Vector2Int,List<int>> ends=new Dictionary<Vector2Int,List<int>>();
            internal readonly List<Vector3> triangles=new List<Vector3>(4096);
            internal int[] root=new int[1024];
        }
        [ThreadStatic] static Solid8Scratch solid8Scratch;
        static int Solid8Find(int[] root,int i){while(root[i]!=i)i=root[i]=root[root[i]];return i;}
        void Solid8Segments(Solid8World w,Solid8World.CellShapes into,Solid8Source source,List<Solid8Seg> segs,List<WorldData.Footprint> solid){
            if(segs==null||segs.Count==0)return;
            var scratch=solid8Scratch??=new Solid8Scratch();
            var solid8Ends=scratch.ends;
            solid8Ends.Clear();
            if(scratch.root.Length<segs.Count)scratch.root=new int[segs.Count*2];
            var solid8Root=scratch.root;
            for(int i=0;i<segs.Count;i++)solid8Root[i]=i;
            var keep=new bool[segs.Count];
            for(int i=0;i<segs.Count;i++){
                var s=segs[i];
                var mid=(s.a+s.b)*.5f;
                bool covered=false;
                // Faces on or inside a building are behind its wall already.
                if(solid!=null)foreach(var f in solid){
                    float reach=f.half.x+f.half.y+2;
                    if(Mathf.Abs(mid.x-f.center.x)>reach||Mathf.Abs(mid.y-f.center.y)>reach)continue;
                    if(Solid8Within(f,s.a,.3f)&&Solid8Within(f,s.b,.3f)){covered=true;break;}
                }
                if(covered)continue;
                if(s.halfWidth444>0){
                    var delta=s.b-s.a;
                    Solid8Rect(w,into,source,mid,delta.normalized,delta.magnitude*.5f,s.halfWidth444,s.lo,s.hi,.14f).boulder444=true;
                    continue;
                }
                keep[i]=true;
                if((s.a-s.b).sqrMagnitude>.7f*.7f)continue;
                for(int e=0;e<2;e++){
                    var p=e==0?s.a:s.b;
                    var at=new Vector2Int(Mathf.FloorToInt(p.x*5),Mathf.FloorToInt(p.y*5));
                    for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)
                        if(solid8Ends.TryGetValue(at+new Vector2Int(x,y),out var others))foreach(int j in others){
                            var o=segs[j];
                            if(o.lo>s.hi+.4f||s.lo>o.hi+.4f)continue;
                            if((o.a-p).sqrMagnitude<.04f||(o.b-p).sqrMagnitude<.04f)solid8Root[Solid8Find(solid8Root,i)]=Solid8Find(solid8Root,j);
                        }
                    if(!solid8Ends.TryGetValue(at,out var list))solid8Ends[at]=list=new List<int>(4);
                    list.Add(i);
                }
            }
            var clumps=new Dictionary<int,(Vector2 lo,Vector2 hi,float y0,float y1,int n)>();
            for(int i=0;i<segs.Count;i++){
                var s=segs[i];
                if(!keep[i]||(s.a-s.b).sqrMagnitude>.7f*.7f)continue;
                int root=Solid8Find(solid8Root,i);
                Vector2 lo=Vector2.Min(s.a,s.b),hi=Vector2.Max(s.a,s.b);
                if(clumps.TryGetValue(root,out var c))
                    clumps[root]=(Vector2.Min(c.lo,lo),Vector2.Max(c.hi,hi),Mathf.Min(c.y0,s.lo),Mathf.Max(c.y1,s.hi),c.n+1);
                else clumps[root]=(lo,hi,s.lo,s.hi,1);
            }
            foreach(var pair in clumps){
                var c=pair.Value;
                var size=c.hi-c.lo;
                if(c.n<3||size.sqrMagnitude>1.1f*1.1f)continue;
                var mid=(c.lo+c.hi)*.5f;
                if(Mathf.Max(size.x,size.y)<2*Mathf.Max(.05f,Mathf.Min(size.x,size.y)))
                    Solid8Circle(w,into,source,mid,Mathf.Max(.04f,(size.x+size.y)*.25f),c.y0,c.y1,.18f);
                else Solid8Rect(w,into,source,mid,Vector2.right,Mathf.Max(.03f,size.x*.5f),Mathf.Max(.03f,size.y*.5f),c.y0,c.y1,.18f);
            }
            for(int i=0;i<segs.Count;i++){
                var s=segs[i];
                if(!keep[i])continue;
                var d=s.b-s.a;float len=d.magnitude;
                if(len<=.7f){
                    var c=clumps[Solid8Find(solid8Root,i)];
                    if(c.n>=3&&(c.hi-c.lo).sqrMagnitude<=1.1f*1.1f)continue;
                }
                if(len<.08f)continue;
                int n=Mathf.Max(1,Mathf.CeilToInt(len/4));
                var axis=d/len;
                for(int k=0;k<n;k++)Solid8Rect(w,into,source,s.a+axis*(len*(k+.5f)/n),axis,len/n*.5f,.03f,s.lo,s.hi,.14f);
            }
        }

        // Porch posts, rails and other record-built pieces that stand on the ground.
        void Solid8Pieces(Solid8World w,Solid8World.CellShapes into,FabricGroup[] groups,List<WorldData.Footprint> solid){
            if(groups==null)return;
            var solid8Triangles=(solid8Scratch??=new Solid8Scratch()).triangles;
            solid8Triangles.Clear();
            foreach(var group in groups){
                var kit=fabric.kits[group.kit];
                if(kit.name.StartsWith("steps_",StringComparison.Ordinal)||Lake27Piece(kit))continue;
                var shape=kit.lods[0];
                var p=shape.position;var idx=shape.index;
                foreach(var m in group.poses){
                    var at=new Vector2(m.m03,-m.m23);
                    float above=m.m13-Data.Height(at);
                    if(above>1.6f||above<-3)continue;
                    bool behind=false;
                    if(solid!=null)foreach(var f in solid){
                        float reach=f.half.x+f.half.y+1;
                        if(Mathf.Abs(at.x-f.center.x)<reach&&Mathf.Abs(at.y-f.center.y)<reach&&Solid8Within(f,at,.35f)){behind=true;break;}
                    }
                    if(behind)continue;
                    for(int i=0;i<idx.Length;i++)solid8Triangles.Add(m.MultiplyPoint3x4(p[idx[i]]));
                }
            }
            Solid8Segments(w,into,Solid8Source.Porch,Solid8Mesh.Triangles(Data,solid8Triangles),solid);
        }

        static float Solid8Prop(Kind kind){
            switch(kind){
                case Kind.Mailbox:return 700;case Kind.BinGrey:case Kind.BinBlue:return 250;case Kind.Crate:return 80;
                case Kind.LitterBin:return 600;case Kind.Bollard:return 4000;
                case Kind.NewsRed:case Kind.NewsYellow:return 200;case Kind.CafeSet:return 150;case Kind.AFrame:return 40;
                case Kind.Pumpkins:return 30;case Kind.CornStalks:return 30;case Kind.HoseReel:return 60;case Kind.LawnChair:return 50;
                default:return 0;
            }
        }

        // Only something broken before is taken out of the block's lists here. The workers that read those lists for grass
        // and undergrowth have to stop first, and only then.
        internal void Solid8Gather(Solid8World w,Vector2Int key,Solid8World.CellShapes into,bool slice=false){
            long start=slice?Stopwatch.GetTimestamp():0;
            w.stems312=new List<Vector2>();
            w.outlines312=new List<WorldData.Footprint>();
            w.house312=0;                            // the live world gathers one cell after another
            Solid312Props(w,key,into);
            Solid312Houses(w,key,into,start);
        }
        void Solid312Props(Solid8World w,Vector2Int key,Solid8World.CellShapes into){
            var block=active[key];
            Props124.Gather(w,key,into);
            var tile=block.tile;
            var stems=w.stems312;
            // Trees.
            for(int i=block.grove.Count-1;i>=0;i--){
                var tree=block.grove[i];
                if(tree.brushRange>0||tree.species>=18)continue;
                var m=tree.pose;
                var p=new Vector2(m.m03,-m.m23);
                float wide=new Vector2(m.m00,m.m20).magnitude;
                float r=Canopy.Radius[tree.species]*wide*1.08f,height=Canopy.Heights[tree.species]*m.m11;
                if(height<.8f||r<.015f)continue;
                bool sapling=height<4.6f||r<.065f;
                stems.Add(p);
                var s=new Solid8Shape{circle=true,c=p,r=Mathf.Max(.05f,r),y0=m.m13-.4f,y1=m.m13+height,walk=.24f,source=Solid8Source.Tree,
                    strength=sapling?Mathf.Clamp(r*30000,800,2500):0,cell=key,element=tree.species,pose=m};
                if(sapling&&w.broken.Contains(s.Key)){
                    Patches21Stop();
                    RemoveStand18(new Vector2(m.m03,m.m23));
                    block.grove.RemoveAt(i);tile.houses.RemoveAll(f=>f.center==p);continue;
                }
                w.Add(into,s);
            }
            // Utility and lamp poles.
            if(tile.roadside!=null)foreach(ref readonly var part in tile.roadside.AsSpan()){
                if(part.kind>2)continue;
                var p=new Vector2(part.pose.m03,-part.pose.m23);
                stems.Add(p);
                Solid8Circle(w,into,Solid8Source.Pole,p,part.kind==2?.26f:.16f,part.pose.m13-.4f,part.pose.m13+8,.24f);
            }
            // Sign posts, signal hardware, mailboxes and other placed models.
            foreach(var batch in block.elements){
                int id=batch.Key;
                if(id>=24&&id<50||SmallLanding(id)||id==stepModel)continue;
                Mesh mesh=id==-1?solids[1]:id==-2||id==-3?solids[0]:id<=Overhead?(hardware.TryGetValue(id,out var h)?h:null):id>=0&&id<models.Count?models[id]:null;
                if(mesh==null)continue;
                bool post=id==-1||id==-2||id==-3,mail=id>=postKit&&id<postKit+3;
                var b=mesh.bounds;
                for(int i=batch.Value.Count-1;i>=0;i--){
                    var m=batch.Value[i];
                    var centre=m.MultiplyPoint3x4(b.center);
                    var e=b.extents;
                    float ex=Mathf.Abs(m.m00)*e.x+Mathf.Abs(m.m01)*e.y+Mathf.Abs(m.m02)*e.z;
                    float ey=Mathf.Abs(m.m10)*e.x+Mathf.Abs(m.m11)*e.y+Mathf.Abs(m.m12)*e.z;
                    float ez=Mathf.Abs(m.m20)*e.x+Mathf.Abs(m.m21)*e.y+Mathf.Abs(m.m22)*e.z;
                    var p=new Vector2(centre.x,-centre.z);
                    float g=Data.Height(p);
                    if(centre.y-ey>g+1.1f||centre.y+ey<g+.5f||ex>3||ez>3)continue;
                    if(post){
                        if(ex>.3f||ez>.3f)continue;
                        float r=Mathf.Max(.045f,Mathf.Min(ex,ez));
                        bool sign=r<.07f&&(id==-1||id==-2);
                        float strength=sign?Homecoming.Give30Strength:r<.07f?1400:0;
                        var s=new Solid8Shape{circle=true,c=p,r=r,y0=centre.y-ey,y1=centre.y+ey,walk=.2f,source=Solid8Source.Post,strength=strength,cell=key,element=id,pose=m,
                            give=sign?Homecoming.Give30Sign:Homecoming.Give30None};
                        if(sign)stems.Add(p);                  // no second, solid outline at its foot
                        if(strength>0&&w.broken.Contains(s.Key)){
                            if(!sign){Patches21Stop();batch.Value.RemoveAt(i);PropGone18(block,id,i);}
                            continue;
                        }
                        w.Add(into,s);
                    }else{
                        var axis=new Vector2(m.m00,-m.m20).normalized;
                        float hx=e.x*new Vector3(m.m00,m.m10,m.m20).magnitude,hz=e.z*new Vector3(m.m02,m.m12,m.m22).magnitude;
                        var s=new Solid8Shape{c=p,axis=axis,hx=Mathf.Max(.05f,hx),hz=Mathf.Max(.05f,hz),y0=centre.y-ey,y1=centre.y+ey,walk=.2f,
                            source=mail?Solid8Source.Mailbox:Solid8Source.Post,strength=mail?700:0,cell=key,element=id,pose=m};
                        if(mail&&w.broken.Contains(s.Key)){Patches21Stop();batch.Value.RemoveAt(i);PropGone18(block,id,i);tile.houses.RemoveAll(f=>(f.center-p).sqrMagnitude<.09f);continue;}
                        if(mail)stems.Add(p);
                        w.Add(into,s);
                    }
                }
            }
            // Street furniture and yard things.
            var kerb=host.kerbside;
            if(kerb?.Standing30(key) is {} yard){
                for(int i=0;i<yard.placed.Count;i++){
                    var p=yard.placed[i];
                    var mesh=kerb.field.Near((int)p.kind);
                    var b=mesh.bounds;
                    float y=Data.Height(p.position)+p.lift;
                    byte give=p.kind==Kind.Hydrant?Homecoming.Give30Hydrant:p.kind==Kind.Meter?Homecoming.Give30Meter:Homecoming.Give30None;
                    float strength=give!=0?Homecoming.Give30Strength:Solid8Prop(p.kind);
                    var forward=p.forward.normalized;
                    var side=new Vector2(forward.y,-forward.x);   // local +x in map space
                    var centre=KerbsideProps.Centre30(p.position,forward,b.center);
                    bool round=p.kind==Kind.Hydrant||p.kind==Kind.Bollard||p.kind==Kind.Meter||p.kind==Kind.LitterBin||p.kind==Kind.Pumpkins||p.kind==Kind.HoseReel||p.kind==Kind.CornStalks;
                    var s=new Solid8Shape{circle=round,c=centre,axis=side,r=Mathf.Max(.08f,Mathf.Min(b.extents.x,b.extents.z)),hx=b.extents.x,hz=b.extents.z,
                        y0=y-.1f,y1=y+Mathf.Max(.55f,b.max.y),walk=.22f,source=Solid8Source.Prop,strength=strength,give=give,cell=key,element=(int)p.kind,
                        pose=Matrix4x4.TRS(Data.World(p.position,p.lift-.005f),Quaternion.LookRotation(new Vector3(forward.x,0,-forward.y),Vector3.up),Vector3.one)};
                    if(give!=0)stems.Add(centre);
                    if(strength>0&&w.broken.Contains(s.Key)){
                        if(give==0){Patches21Stop();Solid8Unprop(kerb,key,p.position);i--;}
                        continue;
                    }
                    w.Add(into,s);
                }
            }
            // Lamp posts cut out of the drawn town (Breakaway30.cs).
            if(tile.posts30!=null)for(int i=0;i<tile.posts30.Count;i++){
                var post=tile.posts30[i];
                stems.Add(post.map);
                var s=new Solid8Shape{circle=true,c=post.map,r=post.radius,y0=post.foot.y-.4f,y1=post.foot.y+post.height,walk=.2f,
                    source=Solid8Source.Pole,strength=post.held?0:Homecoming.Give30Strength,
                    give=post.held?Homecoming.Give30None:Homecoming.Give30Lamp,cell=key,element=i};
                if(w.broken.Contains(s.Key))continue;
                w.Add(into,s);
            }
        }
        internal void Solid312Houses(Solid8World w,Vector2Int key,Solid8World.CellShapes into,long start){
            var houses=active[key].tile.houses;
            var stems=w.stems312;
            var solid=w.outlines312;
            for(;w.house312<=houses.Count;w.house312++){
                if(start!=0&&((w.house312&15)==0||w.house312==houses.Count)&&Stopwatch.GetTimestamp()-start>=Stopwatch.Frequency/800){
                    into.gathering312=w;
                    w.frame312=Time.frameCount;
                    return;
                }
                if(w.house312==houses.Count)break;
                var f=houses[w.house312];
                bool small=(f.poly==null||f.poly.Length==0)&&f.half.x<.6f&&f.half.y<.6f;
                if(small){
                    // Trunk and pole squares are in the lists above already.
                    if(Solid8Near(stems,f.center,.3f))continue;
                    var axis=new Vector2(f.cos,f.sin);
                    float g=Data.Height(f.center);
                    Solid8Rect(w,into,Solid8Source.Post,f.center,axis,f.half.x,f.half.y,g-.4f,g+(f.tall>0?f.tall:2),.2f);
                    continue;
                }
                bool car=(f.poly==null||f.poly.Length==0)&&f.half.x<1.4f&&f.half.y>2&&f.half.y<3;
                if(car){
                    float g=Data.Height(f.center);
                    Solid8Rect(w,into,Solid8Source.Car,f.center,new Vector2(f.cos,f.sin),f.half.x*.95f,f.half.y*.97f,g-.2f,g+1.5f,.24f);
                    continue;
                }
                solid.Add(f);
                // Arcade planters stop movement at the rim while the camera sees over them.
                bool planter=f.low&&f.poly!=null&&f.poly.Length>=3;
                int first=into.shapes.Count;
                Solid8Outline(w,into,planter?Solid8Source.Prop:Solid8Source.Building,f,planter?.55f:3.5f);
                if(!f.low&&into.block is Block owner)
                    for(int i=first;i<into.shapes.Count;i++)into.shapes[i].cameraOwner=owner.root;
            }
            into.gathering312=null;
            Solid312Finish(w,key,into,stems,solid);
            w.stems312=null;w.outlines312=null;
        }
        void Solid312Finish(Solid8World w,Vector2Int key,Solid8World.CellShapes into,List<Vector2> stems,List<WorldData.Footprint> solid){
            var tile=active[key].tile;
            LaneContacts(w,key,into);
            // Fences, rails and walls known only to the walking and driving tests.
            Vector2 from=WorldData.Origin(key);
            bool Mine(Vector2 p)=>WorldData.Cell(p)==key;
            if(yardRails!=null)foreach(var f in yardRails)if(Mine(f.center))Solid8Outline(w,into,Solid8Source.Rail,f,1.1f);
            if(cover!=null)for(int i=0,j=cover.Length-1;i<cover.Length;j=i++)
                if(Mine((cover[i]+cover[j])*.5f))Solid8Wall(w,into,Solid8Source.Rail,cover[j],cover[i],.04f,2,.2f);
            if(rails!=null)foreach(var f in rails)if(Mine(f.center))Solid8Outline(w,into,Solid8Source.Rail,f,1.3f);
            if(shoreProps!=null)foreach(var f in shoreProps)if(Mine(f.center))Solid8Outline(w,into,Solid8Source.Rail,f,1);
            var north=NorthCell(from+Vector2.one*72);
            var seen=new HashSet<WorldData.Footprint>();
            for(int x=-3;x<=3;x++)for(int y=-3;y<=3;y++)if(northBins.TryGetValue(north+new Vector2Int(x,y),out var list))
                foreach(var f in list)if(Mine(f.center)&&seen.Add(f)&&!Solid8Near(stems,f.center,.6f))Solid8Outline(w,into,Solid8Source.Rail,f,1.2f);
            foreach(var stop in stops){
                if(stop==null)continue;
                if(Mine(stop.pole))Solid8Circle(w,into,Solid8Source.Transit,stop.pole,.05f,Data.Height(stop.pole)-.2f,Data.Height(stop.pole)+2.5f,.2f);
                if(stop.style==0||!Mine(stop.c))continue;
                var t=stop.t;var across=new Vector2(-t.y,t.x);
                Vector2 P(float u,float v)=>stop.c+t*u+across*v;
                Solid8Wall(w,into,Solid8Source.Transit,P(-1.8f,.778f),P(1.8f,.778f),.05f,2.4f,.2f);
                Solid8Wall(w,into,Solid8Source.Transit,P(-1.8f,-.778f),P(-1.8f,.778f),.05f,2.4f,.2f);
                Solid8Wall(w,into,Solid8Source.Transit,P(1.8f,-.778f),P(1.8f,.778f),.05f,2.4f,.2f);
            }
            if(key==WorldData.Cell(new Vector2(-368.29f,1604.59f)))for(int k=0;k<7;k++){
                bool bike=k==1||k==3||k==6;
                var c=new Vector2(-368.29f+.987f*(k-3)+3*.987f-3*.987f,1604.59f-.032f*.987f*k);
                c.x=-368.29f+.987f*k;
                float g=Data.Height(c);
                Solid8Rect(w,into,Solid8Source.Transit,c+new Vector2(0,bike?.677f:.004f),Vector2.right,bike?.19f:.122f,bike?.88f:.21f,g-.2f,g+1.1f,.2f);
            }
            // Drawn geometry: the landmark mesh of the cell, the hand built scenery and the record town's pieces.
            // They need nothing but the lists named here, which do not change: a worker can do them.
            var faces=tile.solid8;
            var pieces=fabric!=null&&fabricLive.TryGetValue(key,out var live)?live.groups:null;
            solid8Baked.TryGetValue(key,out var baked);
            if(w.loose){into.work=System.Threading.Tasks.Task.Run(()=>Drawn());return;}
            long t21=Load13.Begin();
            Drawn();
            Load13.End(Load13.SolidFaces,t21);
            Lots10Solid(w,key,into);
            Hoops21Poles(w,key,into);
            Heist29Poles(w,key,into);
            Arms29Walls(w,key,into);
            void Drawn(){
                Solid8Segments(w,into,Solid8Source.Mesh,faces,solid);
                if(baked!=null)Solid8Segments(w,into,Solid8Source.Mesh,baked,solid);
                Solid8Pieces(w,into,pieces,solid);
            }
        }

        static void Solid8Unprop(KerbsideProps kerb,Vector2Int key,Vector2 at){
            if(kerb.Standing30(key) is {} cell)
                for(int i=0;i<cell.placed.Count;i++)if((cell.placed[i].position-at).sqrMagnitude<.01f){cell.placed.RemoveAt(i);break;}
            var items=kerb.field.Cell(key).items;
            for(int i=0;i<items.Count;i++){
                var m=items[i].pose;
                float dx=m.m03-at.x,dz=m.m23+at.y;
                if(dx*dx+dz*dz<.01f){items.RemoveAt(i);break;}
            }
        }

        // Take a breakable's drawn original away and hand back what a loose copy is made of.
        internal bool Solid8Hide(Solid8Shape s,out Mesh mesh,out Material material,out Mesh crown,out Material leaves,out Matrix4x4 pose,out GameObject whole){
            whole=null;mesh=crown=null;material=leaves=null;pose=s.pose;
            if(s.source==Solid8Source.Prop&&s.element==Props124.Element)
                return Props124.Take(s,out mesh,out material,out crown,out leaves);
            Patches21Stop();
            if(s.source==Solid8Source.Prop){
                var kerb=host.kerbside;
                if(kerb==null)return false;
                mesh=kerb.field.Near(s.element);material=kerb.field.Look(s.element);   // its own paint, loose as standing
                if(s.give==0)Solid8Unprop(kerb,s.cell,new Vector2(s.pose.m03,-s.pose.m23));
                return true;
            }
            if(!active.TryGetValue(s.cell,out var block))return false;
            if(s.source==Solid8Source.Tree){
                Tree old=default;
                for(int i=0;i<block.grove.Count;i++){
                    var m=block.grove[i].pose;
                    if(m.m03!=s.pose.m03||m.m23!=s.pose.m23)continue;
                    old=block.grove[i];
                    block.grove.RemoveAt(i);break;
                }
                block.tile.houses.RemoveAll(f=>(f.center-s.c).sqrMagnitude<.01f);
                mesh=models[highResWood+s.element];material=bark;crown=models[highResLeaves+s.element];leaves=foliage;
                if(old.model13>0&&old.model13<=Trees13&&plants13)whole=Tree18Fell(old,out pose);
                return mesh!=null;
            }
            if(!block.elements.TryGetValue(s.element,out var poses))return false;
            for(int i=0;s.give==0&&i<poses.Count;i++){
                if(poses[i].m03!=s.pose.m03||poses[i].m13!=s.pose.m13||poses[i].m23!=s.pose.m23)continue;
                poses.RemoveAt(i);PropGone18(block,s.element,i);break;
            }
            if(s.give==0)block.tile.houses.RemoveAll(f=>(f.center-s.c).sqrMagnitude<.09f&&f.half.x<.6f&&f.half.y<.6f);
            if(s.element<0){mesh=s.element==-1?solids[1]:solids[0];material=s.element==-3?black:metal;}
            else{mesh=models[s.element];material=walls;}
            return true;
        }
        // Sign plates are separate objects on a frame at the foot of their post.
        internal void Solid8Plates(Solid8Shape s,Transform onto){
            if(s.source!=Solid8Source.Post||s.element>=0||!active.TryGetValue(s.cell,out var block))return;
            var root=block.root.transform;
            for(int i=root.childCount-1;i>=0;i--){
                var child=root.GetChild(i);
                if(child.name!="Road control")continue;
                var p=child.position;
                if((new Vector2(p.x,-p.z)-s.c).sqrMagnitude>=.06f)continue;
                // Keep the original for a repair while this block is still loaded.
                if(s.give!=0)Instantiate(child,onto,true);
                else child.SetParent(onto,true);
            }
        }
    }

    public sealed partial class Homecoming{
        const int Solid8Layer=10,Solid8WheelLayer=11,Solid8DebrisLayer=12,Solid8ProbeLayer=13;
        // True once the walls around the car are real colliders: the driving code may rely on physics for them.
        public static bool SolidWorldLive{get;private set;}
        internal Solid8World solid8;

        internal sealed class Solid8Slot{
            public readonly Transform t;
            public readonly BoxCollider box;
            public readonly CapsuleCollider capsule;
            public readonly SolidBreakable breakable;
            public readonly int index;
            public Collider collider=>box!=null?(Collider)box:capsule;

            public Solid8Slot(string name,int layer,Transform parent=null,int kind=0,int index=-1){
                var go=new GameObject(name){layer=layer};
                go.SetActive(false);
                t=go.transform;
                if(parent)t.SetParent(parent,false);
                if((kind&1)==0)box=go.AddComponent<BoxCollider>();
                else capsule=go.AddComponent<CapsuleCollider>();
                if(kind>=2){breakable=go.AddComponent<SolidBreakable>();collider.hasModifiableContacts=true;}
                this.index=index;
            }
            internal float next82;
            public Solid8Shape shape;
            public int seen;
        }
        // 0 boxes, 1 capsules, 2 breakable boxes, 3 breakable capsules.
        readonly List<Solid8Slot>[] solid8Pool={new List<Solid8Slot>(),new List<Solid8Slot>(),new List<Solid8Slot>(),new List<Solid8Slot>()};
        static readonly int[] solid8Sizes={900,450,200,200};
        readonly Stack<Solid8Slot>[] solid8Free={new Stack<Solid8Slot>(),new Stack<Solid8Slot>(),new Stack<Solid8Slot>(),new Stack<Solid8Slot>()};
        readonly Solid8Shape[] solid8Found=new Solid8Shape[8192],solid8Wanted=new Solid8Shape[8192],solid8Close=new Solid8Shape[256];
        readonly float[] solid8Rank=new float[8192];
        readonly Solid8Shape[] solid8Parked=new Solid8Shape[96];
        readonly Solid8Shape[] factions28Solids=new Solid8Shape[64];
        int solid8ParkedCount,solid8WantedCount,solid8Cursor,solid8Epoch,solid8Placed;
        Vector2 solid8Centre=new Vector2(1e9f,1e9f);
        float solid8Since;
        Transform solid8Root;
        readonly Stopwatch solid8Watch=new Stopwatch();
        double solid8Sum,solid8Worst,solid8Gather,solid8Assign;
        int solid8Frames,solid8Broken;
        readonly List<Vector2> solid8BrokenAt=new List<Vector2>(256);
        bool solid8Ignore;   // the probe asks what the game alone would do

        void Solid8Init(){
            solid8=new Solid8World();
            solid8Root=new GameObject("Solid world").transform;
            for(int i=0;i<solid8Parked.Length;i++)solid8Parked[i]=new Solid8Shape{source=Solid8Source.Car,walk=.24f,dead=true};
            Physics.IgnoreLayerCollision(Solid8Layer,Solid8WheelLayer);
            Physics.IgnoreLayerCollision(Solid8DebrisLayer,Solid8WheelLayer);
            Physics.IgnoreLayerCollision(Solid8Layer,Solid8Layer);
            Physics.IgnoreLayerCollision(Solid8ProbeLayer,0);
            for(int i=0;i<4;i++)if(tires[i]!=null)tires[i].gameObject.layer=Solid8WheelLayer;
            Physics.ContactModifyEvent+=Solid8Soften;
            // Make the colliders now, asleep, so nothing is created while driving.
            for(int kind=0;kind<4;kind++)for(int i=0;i<solid8Sizes[kind];i++){
                var slot=new Solid8Slot("Solid",Solid8Layer,solid8Root,kind,i);
                if(!Valley.Headless)solids82[slot.collider]=slot;
                solid8Pool[kind].Add(slot);solid8Free[kind].Push(slot);
            }
            Debug.Log($"AMHERST solid ready: pool {solid8Sizes[0]}+{solid8Sizes[1]} fixed, {solid8Sizes[2]}+{solid8Sizes[3]} breakable");
        }
        internal void Solid8End(){
            CameraClearWalls();
            Physics.ContactModifyEvent-=Solid8Soften;
            SolidWorldLive=false;
            if(solid8Shown)Destroy(solid8Shown.gameObject);
        }
        // A fast hit on a breakable is capped, so a bin does not stop a car dead before it gives way.
        static bool Solid8RectHit(Solid8Shape s,Vector2 c,Vector2 fwd,float halfLong,float halfWide){
            var right=new Vector2(-fwd.y,fwd.x);
            if(s.circle){
                var d=s.c-c;
                float a=Mathf.Max(0,Mathf.Abs(Vector2.Dot(d,fwd))-halfLong),b=Mathf.Max(0,Mathf.Abs(Vector2.Dot(d,right))-halfWide);
                return a*a+b*b<s.r*s.r;
            }
            var x=s.axis;var z=new Vector2(-x.y,x.x);
            bool Apart(Vector2 axis){
                float me=Mathf.Abs(Vector2.Dot(fwd,axis))*halfLong+Mathf.Abs(Vector2.Dot(right,axis))*halfWide;
                float it=Mathf.Abs(Vector2.Dot(x,axis))*s.hx+Mathf.Abs(Vector2.Dot(z,axis))*s.hz;
                return Mathf.Abs(Vector2.Dot(s.c-c,axis))>me+it;
            }
            return !(Apart(fwd)||Apart(right)||Apart(x)||Apart(z));
        }
        static void Solid8Soften(PhysicsScene scene,NativeArray<ModifiableContactPair> pairs){
            for(int i=0;i<pairs.Length;i++){
                var pair=pairs[i];
                if((pair.bodyVelocity-pair.otherBodyVelocity).sqrMagnitude<1.44f)continue;
                if(Neighborhood.groundIds.Contains(pair.colliderEntityId)||Neighborhood.groundIds.Contains(pair.otherColliderEntityId))continue;     // the ground does not give way
                for(int k=0;k<pair.contactCount;k++)pair.SetMaxImpulse(k,260);
            }
        }

        // ---------------------------------------------------------------- cells
        // In steps, for a cell that is not needed this moment ('later'): the lists of the block here, the thousands of
        // drawn faces by a worker, and when it is done all of it at once in place of the old.
        internal static bool solid21=true;           // only the probe changes it, to compare
        static bool Solid312Away(Vector2Int key,Vector2 at){
            Vector2 p=at-WorldData.Origin(key);
            return p.x< -24||p.y< -24||p.x>WorldData.Size+24||p.y>WorldData.Size+24;
        }
        void Solid8Cell(Vector2Int key,bool later=false){
            object block=town.Solid8Block(key);
            if(block==null){solid8.Drop(key);return;}
            var yard=kerbside?.Standing30(key);
            int props=yard!=null&&yard.done?yard.placed.Count+1:0;
            object fabricPieces=town.Solid8Fabric(key);
            if(solid8.cells.TryGetValue(key,out var have)&&have.block==block&&have.street==yard&&have.props==props&&have.fabric==fabricPieces&&
                have.parts==town.Solid8Parts(key)&&(!have.lotShare425.HasValue||have.lotShare425==town.Lots10Occupancy425))return;
            // Keep the previous cell live. Never prolong a gap at the walker's or car's feet.
            bool slice=later&&(have?.block==block||Solid312Away(key,player)&&Solid312Away(key,parked));
            if(solid8.next!=null&&solid8.nextKey==key){
                solid8.nextAsked=Time.frameCount;
                var next=solid8.next;
                if(next.block==block&&next.street==yard&&next.props==props&&next.fabric==fabricPieces&&next.parts==town.Solid8Parts(key)){
                    if(next.gathering312 is {} pending){
                        if(slice&&pending.frame312==Time.frameCount)return;
#if AMHERST_TESTS
                        long resume=Load13.Begin();
#endif
                        town.Solid312Houses(pending,key,next,slice?Stopwatch.GetTimestamp():0);
#if AMHERST_TESTS
                        Load13.End(Load13.Flight259Gather,resume);
                        Load13.End(Load13.SolidCell,resume);
#endif
                        if(later)return;
                    }
                    if(later&&!next.work.IsCompleted)return;
                    long t=Load13.Begin(),at=Stopwatch.GetTimestamp();
#if AMHERST_TESTS
                    Load13.Hitch130Begin(Load13.Flight259Publish);
#endif
                    next.work.GetAwaiter().GetResult();
                    var rest=new Solid8World(solid8.broken);
                    town.Lots10Solid(rest,key,next);town.Hoops21Poles(rest,key,next);town.Heist29Poles(rest,key,next);
                    solid8.Publish(key,next);
#if AMHERST_TESTS
                    Load13.Hitch130End(Load13.Flight259Publish);
#endif
                    Load13.End(Load13.SolidCell,t);
                    Solid8Built(at,key);
                    return;
                }
                solid8.next=null;
            }
            if(later&&solid21&&(have!=null||WorldData.Cell(player)!=key)){
                // One cell is made ahead at a time. When the car has left it behind nobody asks for it again: give it up,
                // or no other cell gets its turn. Its last published shapes stay, and a worker still busy with it writes to
                // its own list. The drive and the flight between characters may ask in turns, so wait a few frames.
                if(solid8.next!=null&&Time.frameCount-solid8.nextAsked<8)return;
                long t=Load13.Begin();
                var next=new Solid8World.CellShapes{block=block,street=yard,props=props,fabric=fabricPieces};
#if AMHERST_TESTS
                Load13.Hitch130Begin(Load13.Flight259Gather);
#endif
                town.Solid8Gather(new Solid8World(solid8.broken),key,next,slice);
#if AMHERST_TESTS
                Load13.Hitch130End(Load13.Flight259Gather);
#endif
                next.parts=town.Solid8Parts(key);
                solid8.next=next;solid8.nextKey=key;solid8.nextAsked=Time.frameCount;
                Load13.End(Load13.SolidCell,t);
                return;
            }
            long began=Stopwatch.GetTimestamp(),t21=Load13.Begin();
            solid8.Drop(key);
            var cell=new Solid8World.CellShapes{block=block,street=yard,props=props,fabric=fabricPieces};
            solid8.cells[key]=cell;
            town.Solid8Gather(solid8,key,cell);
            cell.parts=town.Solid8Parts(key);
            Load13.End(Load13.SolidCell,t21);
            Solid8Built(began,key);
        }
        void Solid8Built(long began,Vector2Int key){
            // A late join can receive the break before the kerb has been built.
            // Wait for the real prop so it gets a loose body, just like a local hit.
            if(coop16On)for(int i=0;i<coop29Count;i++){
                ref var t=ref coop29Things[i];
                if(t.kind==4&&t.data==(int)Solid8Source.Prop&&WorldData.Cell(Coop29At(t))==key)
                    Coop29Broken(t,true);
            }
            double ms=(Stopwatch.GetTimestamp()-began)*1000.0/Stopwatch.Frequency;
            solid8.worstBuild=Math.Max(solid8.worstBuild,ms);solid8.buildTotal+=ms;solid8.builds++;
        }
        // Bring the cells touching a circle up to date: all at once, or at most 'budget' of them.
        internal void Solid8Ensure(Vector2 p,float radius,int budget=99){
            Vector2Int a=WorldData.Cell(p-Vector2.one*radius),b=WorldData.Cell(p+Vector2.one*radius);
            int before=solid8.builds;
            // Nearest first.
            var mid=WorldData.Cell(p);
            Solid8Cell(mid,budget==1);
            for(int x=a.x;x<=b.x&&solid8.builds-before<budget;x++)for(int y=a.y;y<=b.y&&solid8.builds-before<budget;y++)
                if(x!=mid.x||y!=mid.y)Solid8Cell(new Vector2Int(x,y),budget==1);
        }
        // For the probe: every cell gathered again, all here, and compared.
        internal string Solid21Check(){
            if(solid8==null)return "no solid cells";
            int looked=0,wrong=0,shapes=0;
            foreach(var pair in new List<KeyValuePair<Vector2Int,Solid8World.CellShapes>>(solid8.cells)){
                var have=pair.Value;
                if(town.Solid8Block(pair.Key)!=have.block||town.Solid8Fabric(pair.Key)!=have.fabric||town.Solid8Parts(pair.Key)!=have.parts)continue;
                var again=new Solid8World.CellShapes();var world=new Solid8World();
                town.Solid8Gather(world,pair.Key,again);
                looked++;shapes+=have.shapes.Count;
                bool same=again.shapes.Count==have.shapes.Count;
                for(int i=0;same&&i<have.shapes.Count;i++){
                    Solid8Shape a=have.shapes[i],b=again.shapes[i];
                    same=a.c==b.c&&a.axis==b.axis&&a.hx==b.hx&&a.hz==b.hz&&a.r==b.r&&a.y0==b.y0&&a.y1==b.y1
                        &&a.source==b.source&&a.strength==b.strength&&a.walk==b.walk&&a.boulder444==b.boulder444;
                }
                if(!same)wrong++;
            }
            return $"solid cells {looked} checked ({shapes} shapes), {wrong} different";
        }

        // ---------------------------------------------------------------- the collider pool
        int Solid8Pick(Vector2 at,Vector2 ahead){
            int found=solid8.Query(at+ahead*12,52,solid8Found),n=0;
            for(int i=0;i<found;i++){
                var s=solid8Found[i];
                var d=s.c-at;
                float away=Mathf.Max(0,d.magnitude-s.Reach),forward=Vector2.Dot(d,ahead);
                if(away>(forward>away*.6f?48:24))continue;
                solid8Rank[n]=away-Mathf.Max(0,forward)*.3f;solid8Wanted[n++]=s;
            }
            for(int i=0;i<solid8ParkedCount;i++){solid8Rank[n]=(solid8Parked[i].c-at).magnitude-3;solid8Wanted[n++]=solid8Parked[i];}
            Array.Sort(solid8Rank,solid8Wanted,0,n);
            return n;
        }
        static int Solid8Kind(Solid8Shape s)=>(s.circle?1:0)+(s.strength>0?2:0);
        void Solid8Release(Solid8Slot slot,int kind){
            if(slot.shape?.proxy==slot)slot.shape.proxy=null;
            slot.shape=null;
            slot.t.gameObject.SetActive(false);
            solid8Free[kind].Push(slot);
        }
        void Solid8Set(Solid8Slot slot,Solid8Shape s){
            float height=Mathf.Clamp(s.y1-s.y0,.3f,6),y=Mathf.Max(s.y0,s.y1-30)+height*.5f;
            s.proxy=slot;slot.shape=s;slot.next82=0;
            slot.seen=slot.index<0?solid8.stamp:solid8Epoch;
            if(slot.breakable!=null){slot.breakable.shape=s;slot.breakable.strength=s.strength;slot.breakable.broken=false;}
            // A thing that gives way is never softened: below its speed it stops a car like any post.
            if(slot.breakable!=null)slot.collider.hasModifiableContacts=s.give==0;
            if(slot.box!=null){
                slot.t.SetPositionAndRotation(new Vector3(s.c.x,y,-s.c.y),Quaternion.LookRotation(new Vector3(-s.axis.y,0,-s.axis.x),Vector3.up));
                slot.box.size=new Vector3(Mathf.Max(.06f,s.hx*2),height,Mathf.Max(.06f,s.hz*2));
            }else{
                slot.t.SetPositionAndRotation(new Vector3(s.c.x,y,-s.c.y),Quaternion.identity);
                slot.capsule.radius=s.r;slot.capsule.height=Mathf.Max(height,s.r*2);
            }
            slot.t.gameObject.SetActive(true);
        }
        // Start on a new set of wanted shapes: keep what is already standing, free the rest.
        void Solid8Want(Vector2 at,Vector2 ahead){
            solid8WantedCount=Solid8Pick(at,ahead);
            solid8Epoch++;
            Span<int> room=stackalloc int[4]{solid8Sizes[0],solid8Sizes[1],solid8Sizes[2],solid8Sizes[3]};
            for(int i=0;i<solid8WantedCount;i++){
                var s=solid8Wanted[i];
                int kind=Solid8Kind(s);
                if(room[kind]<=0){solid8Wanted[i]=null;continue;}
                room[kind]--;
                if(s.slot>=0)s.proxy.seen=solid8Epoch;
            }
            for(int kind=0;kind<4;kind++){
                var pool=solid8Pool[kind];
                for(int i=0;i<pool.Count;i++)if(pool[i].shape!=null&&(pool[i].seen!=solid8Epoch||pool[i].shape.dead))Solid8Release(pool[i],kind);
            }
            solid8Cursor=0;solid8Placed=0;
        }
        // Stand up to 'budget' missing colliders, nearest first.
        bool Solid8Fill(int budget){
            while(solid8Cursor<solid8WantedCount&&budget>0){
                var s=solid8Wanted[solid8Cursor++];
                if(s==null||s.dead||s.slot>=0)continue;
                if(!solid8Free[Solid8Kind(s)].TryPop(out var slot))continue;
                if(s.proxy!=null)CameraReleaseWall(s);
                Solid8Set(slot,s);budget--;solid8Placed++;
            }
            CameraCoverWalk();
            return solid8Cursor>=solid8WantedCount;
        }
        // Parked cars that come and go with the hour, and the player's own car while on foot.
        void Solid8Cars(Vector2 at){
            int n=0;
            for(int i=0;i<parkedNear.Count&&n<solid8Parked.Length;i++){
                var p=parkedNear[i];
                if((p.map-at).sqrMagnitude>70*70)continue;
                var s=solid8Parked[n];
                var c=p.map;
                if(!s.dead&&(s.c-c).sqrMagnitude<.01f){n++;continue;}
                if(s.slot>=0)Solid8Release(s.proxy,Solid8Kind(s));
                s.source=Solid8Source.Car;s.walk=.24f;s.circle=false;       // the place may have held a Factions28 shape
                s.c=c;s.axis=new Vector2(-p.forward.y,p.forward.x);s.hx=p.width*.5f-.04f;s.hz=p.length*.5f-.05f;
                float g=data.Height(c);s.y0=g-.2f;s.y1=g+1.5f;s.dead=false;
                n++;
            }
            // Factions28: van, bikes and yard things stop cars too. Copies, in the same places as the parked cars.
            int added=Factions28Shapes(at,70,factions28Solids,0);
            for(int i=0;i<added&&n<solid8Parked.Length;i++,n++){
                var f=factions28Solids[i];var s=solid8Parked[n];
                if(!s.dead&&s.source==f.source&&s.circle==f.circle&&s.walk==f.walk&&s.c==f.c&&s.axis==f.axis
                        &&s.hx==f.hx&&s.hz==f.hz&&s.r==f.r&&s.y0==f.y0&&s.y1==f.y1)continue;
                if(s.slot>=0)Solid8Release(s.proxy,Solid8Kind(s));
                s.source=f.source;s.circle=f.circle;s.walk=f.walk;s.c=f.c;s.axis=f.axis;
                s.hx=f.hx;s.hz=f.hz;s.r=f.r;s.y0=f.y0;s.y1=f.y1;s.dead=false;
            }
            for(int i=n;i<solid8ParkedCount;i++){
                var s=solid8Parked[i];
                if(s.slot>=0)Solid8Release(s.proxy,Solid8Kind(s));
                s.dead=true;
            }
            solid8ParkedCount=n;
        }
        // All at once, around a point: at a teleport, and for the probe.
        internal void Solid8Rebuild(Vector2 at,Vector2 ahead){
            Solid8Ensure(at,62);
            Solid8Cars(at);
            Solid8Want(at,ahead);
            Solid8Fill(100000);
            solid8Centre=at;solid8Since=0;
            Physics.SyncTransforms();
        }
        internal void Solid8Frame(){
            if(!ready||town==null||data==null)return;
            if(solid8==null){
                Solid8Init();
                for(int i=0;i<coop29Count;i++)if(coop29Things[i].kind==4)Coop29Apply(coop29Things[i],true);
            }
            solid8Watch.Restart();
            var at=walking?parked:player;
            float moved=(at-solid8Centre).magnitude;
            solid8Since+=Time.unscaledDeltaTime;
            var forward=WorldData.Direction(walking?parkedHeading:heading);
            if(!walking&&speed<-.5f)forward=-forward;
            if(moved>30||!SolidWorldLive){
                Solid8Rebuild(at,forward);
                SolidWorldLive=true;
                solid8Watch.Reset();
            }else{
                // One stale cell a frame, then a little of the pool.
                long mark=Stopwatch.GetTimestamp();
                int builds=solid8.builds;
                Solid8Ensure(player,62,1);
                if(moved>3||solid8Since>.5f||builds!=solid8.builds){
                    Solid8Cars(at);Solid8Want(at,forward);solid8Centre=at;solid8Since=0;
                }
                long mid=Stopwatch.GetTimestamp();
                Solid8Fill(120);
                solid8Gather+=(mid-mark)*1000.0/Stopwatch.Frequency;
                solid8Assign+=(Stopwatch.GetTimestamp()-mid)*1000.0/Stopwatch.Frequency;
                double ms=solid8Watch.Elapsed.TotalMilliseconds;
                solid8Sum+=ms;solid8Worst=Math.Max(solid8Worst,ms);solid8Frames++;
            }
            Solid8Debris();
            Break30Frame();
            if(solid8Show)Solid8Draw();
        }

        // ---------------------------------------------------------------- on foot
        float Solid8Feet(Vector2 p){
            var deck=data.spans.At(p);
            if(deck!=null&&(walking?parkFloor:floor)==deck)return data.spans.Position(p,deck,0).y;
            return data.Height(p)+Mathf.Max(FrontDeck(p),town.WalkLift(p));   // porches and decks, as the body is placed
        }
        // The shapes a walker at p could touch, at his height.
        int Solid8Around(Vector2 p,float reach){
            int found=solid8.Query(p,reach,solid8Found),n=0;
            float feet=float.NaN;
            for(int i=0;i<found&&n<solid8Close.Length;i++){
                var s=solid8Found[i];
                float radius=s.Reach+reach;
                if((s.c-p).sqrMagnitude>radius*radius)continue;
                if(!s.boulder444){
                    if(float.IsNaN(feet))feet=Solid8Feet(p);
                    if(s.y1<feet+.4f||s.y0>feet+1.5f)continue;
                }
                solid8Close[n++]=s;
            }
            for(int i=0;i<solid8ParkedCount&&n<solid8Close.Length;i++)
                if((solid8Parked[i].c-p).sqrMagnitude<(4+reach)*(4+reach))solid8Close[n++]=solid8Parked[i];
            n=Factions28Shapes(p,reach,solid8Close,n);
            Autumn21Solids(p,reach,solid8Close,ref n);   // farm stands, scarecrows, hay bales
            return n;
        }
        // The body radius a shape asks for, never more than the room the walker already has.
        static float Solid8Keep(Solid8Shape s,float now)=>Mathf.Min(s.walk,now);
        // Where a step from 'from' toward 'to' ends: unchanged when clear, turned along whatever is in the way.
        internal Vector2 Solid8Step(Vector2 from,Vector2 to){
            if(solid8==null||solid8Ignore)return to;
            float length=(to-from).magnitude;
            if(length<1e-5f)return to;
            if((from-solid8Centre).sqrMagnitude>400||!solid8.cells.ContainsKey(WorldData.Cell(from)))Solid8Ensure(from,6);
            int n=Solid8Around(from,length+1);
            if(n==0)return to;
            int steps=Mathf.CeilToInt(length/.045f);
            var move=(to-from)/steps;
            var at=from;
            bool direct=false;
            for(int step=0;step<steps;step++){
                var next=Solid8Push(n,at,move,out bool turned,out bool face);
                direct|=face;
                // A filled rock already has a continuous face. Blending nearby faces
                // or choosing a way around a post can reverse the slide at a corner.
                if(turned&&!direct&&Walk12Along(solid8Close,n,at,move,false,0,0,out var along)){
                    var round=Solid8Push(n,at,along,out _,out bool contact);
                    if(!contact&&(round-at).sqrMagnitude>move.sqrMagnitude*.01f&&!Solid8Barred(n,at,round))next=round;
                }
                if(turned&&face&&Vector2.Dot(next-at,move)<move.sqrMagnitude*.01f)break;
                if(Solid8Barred(n,at,next))break;
                at=next;
            }
            if(!direct)at=Walk12Round(from,to,at);
            if(solid8Trace&&(at-to).sqrMagnitude>1e-6f)for(int i=0;i<n;i++){
                var s=solid8Close[i];
                if(s.Distance(to,out _)>=s.walk||s.traced)continue;
                s.traced=true;float feet=Solid8Feet(from);
                Debug.Log(FormattableString.Invariant($"AMHERST solid held a step at ({from.x:F2},{from.y:F2}): {s.source} at ({s.c.x:F2},{s.c.y:F2}) {(s.circle?s.r:s.hx):F2}x{s.hz:F2} y {s.y0-feet:F2}..{s.y1-feet:F2} element {s.element}"));
            }
            return at;
        }
        Vector2 Solid8Push(int n,Vector2 at,Vector2 move,out bool hit,out bool direct){
            var next=at+move;hit=direct=false;
            for(int pass=0;pass<3;pass++){
                bool turned=false;
                for(int i=0;i<n;i++){
                    var s=solid8Close[i];
                    float then=s.Distance(next,out _);
                    if(then>=s.walk)continue;
                    float now=s.Distance(at,out var normal);
                    direct|=s.boulder444;
                    if(now<0){
                        // The signed distance normal points to the nearest exit. Allow
                        // motion along it or across the face, never through the middle.
                        direct=true;
                        float outwards=Vector2.Dot(next-at,normal);
                        if(outwards<0){next-=normal*outwards;turned=hit=true;}
                        continue;
                    }
                    float keep=Solid8Keep(s,now);
                    if(then>=keep-.0005f)continue;
                    float into=Vector2.Dot(next-at,normal),room=now-keep;
                    if(into< -room){next+=normal*(-room-into);turned=true;hit=true;}
                }
                if(!turned)break;
            }
            return next;
        }
        bool Solid8Barred(int n,Vector2 from,Vector2 to,float give=.004f){
            for(int i=0;i<n;i++){
                var s=solid8Close[i];
                float then=s.Distance(to,out _);
                if(then>=s.walk)continue;
                float now=s.Distance(from,out _);
                // The contact tolerance must never allow entry or a deeper overlap.
                if(then>=now||then>=0&&then>=Solid8Keep(s,now)-give)continue;
                if(solid8Trace&&!s.traced){
                    s.traced=true;
                    Debug.Log(FormattableString.Invariant($"AMHERST solid barred a step at ({from.x:F2},{from.y:F2}): {s.source} at ({s.c.x:F2},{s.c.y:F2}) {(s.circle?s.r:s.hx):F2}x{s.hz:F2}"));
                }
                return true;
            }
            return false;
        }
        partial void KerbsideWalkBlocked(Vector2 from,Vector2 to,ref bool blocked){
            if(solid8==null||blocked||solid8Ignore)return;
            int n=Solid8Around(from,(to-from).magnitude+1);
            blocked=Solid8Barred(n,from,to,.015f)||Shelter28Blocked(from,to);
        }

        // ---------------------------------------------------------------- giving way
        struct Solid8Loose{public Rigidbody body;public float age;public bool bin;}
        readonly List<Solid8Loose> solid8Loose=new List<Solid8Loose>(32);
        Solid8Shape Coop29Breakable(Vector2 at,int source){
            if(solid8==null)return null;
            int count=solid8.Query(at,.5f,solid8Found);
            for(int i=0;i<count;i++){
                var s=solid8Found[i];
                if(s.strength>0&&(int)s.source==source&&(s.c-at).sqrMagnitude<=.001f)return s;
            }
            Solid8Shape prop=null;
            if(source==(int)Solid8Source.Prop)Dealer126RemoteProp(at,ref prop);
            return prop;
        }
        void Coop29Broken(in Coop29Item t,bool add,bool impact76=false){
            if(solid8==null)return;
            var at=Coop29At(t);
            long key=Solid8Shape.KeyAt(at,t.data);
            post30Pending.Remove(key);
            if(!add){if(!coop29PrivateBreaks.Contains(key))solid8.broken.Remove(key);return;}
            if(solid8.broken.Contains(key))return;
            var s=Coop29Breakable(at,t.data);
            if(s!=null){
                if(t.lift>0&&!Street20IsBin(s.element))return;
                var slot=s.slot>=0?solid8Pool[Solid8Kind(s)][s.slot]:null;
                float impulse=t.lift>0?t.lift*Mathf.Clamp(s.strength*.03f,4,45):180;
                Coop29BreakShape(s,slot?.breakable,new Vector3(Mathf.Sin(t.yaw),0,Mathf.Cos(t.yaw))*impulse,impact76);
                return;
            }
            if(t.data!=(int)Solid8Source.Prop)solid8.broken.Add(key);
        }
        internal void Solid8Break(SolidBreakable b,Vector3 point,Vector3 impulse){
            var s=b.shape;
            // Give-way posts have a velocity sweep and an authoritative break of their own.
            if(s.give!=Give30None){b.broken=false;return;}
            if(coop16Client)b.broken=false;
            Solid8LooseHit(s,b,impulse,point);
        }
        bool Solid8LooseHit(Solid8Shape s,SolidBreakable b,Vector3 impulse,Vector3? point=null){
            if(!coop16On)return Coop29BreakShape(s,b,impulse,point82:point);
            float yaw=Mathf.Atan2(impulse.x,impulse.z);
            if(!coop16Client)return Coop29ThingAdd(4,s.c,0,yaw,(int)s.source)!=0;
            if(post30Pending.ContainsKey(s.Key))return false;
            int kind=s.source==Solid8Source.Prop&&Street20IsBin(s.element)?Street20BinReport:4;
            if(!Coop29Ask(Coop29Break,kind,Mathf.RoundToInt(yaw*10000)&65535,s.c,(int)s.source,null))return false;
            if(s.source==Solid8Source.Prop&&s.element==Props124.Element)Post30Wait(s);
            return true;
        }
        static float Solid8PropMass(Solid8Shape s)=>Mathf.Clamp(s.strength*.03f,4,45);
        bool Coop29BreakShape(Solid8Shape s,SolidBreakable b,Vector3 impulse,bool impact76=true,Vector3? point82=null){
            if(!town.Solid8Hide(s,out var mesh,out var material,out var crown,out var leaves,out var drawn,out var whole))return false;
            if(impact76)Broken82(s,point82??(Vector3)drawn.GetColumn(3),impulse.magnitude/Mathf.Max(20,s.strength*.05f));
            solid8.broken.Add(s.Key);
            solid8BrokenAt.Add(s.c);
            solid8.Kill(s);
            if(b)b.gameObject.SetActive(false);
            solid8Broken++;
            if(solid8.cells.TryGetValue(s.cell,out var cell)){   // the cell need not be gathered again for this
                cell.parts=town.Solid8Parts(s.cell);
                if(s.source==Solid8Source.Prop&&s.element!=Props124.Element&&cell.props>0)cell.props--;
            }
            bool display124=s.source==Solid8Source.Prop&&s.element==Props124.Element;
            if(display124&&!mesh)return true;
            var go=new GameObject("Broken "+s.source){layer=Solid8DebrisLayer};
            if(display124&&crown)go.AddComponent<Mesh30Owner>().mesh=crown;
            go.transform.SetParent(solid8Root,false);
            var m=drawn;
            var scale=new Vector3(m.GetColumn(0).magnitude,m.GetColumn(1).magnitude,m.GetColumn(2).magnitude);
            go.transform.SetPositionAndRotation(m.GetColumn(3),Quaternion.LookRotation(m.GetColumn(2),m.GetColumn(1)));
            go.transform.localScale=scale;
            void Part(Mesh part,Material paint){
                if(part==null)return;
                var child=new GameObject("Part"){layer=Solid8DebrisLayer};
                child.transform.SetParent(go.transform,false);
                child.AddComponent<MeshFilter>().sharedMesh=part;
                var renderer=child.AddComponent<MeshRenderer>().Unbounced();
                var all=new Material[part.subMeshCount];
                for(int i=0;i<all.Length;i++)all[i]=paint;
                renderer.sharedMaterials=all;
            }
            if(whole){
                // A tree on the ground does not sway: _Tree -1 on its materials (PlantLit).
                var still=new MaterialPropertyBlock();still.SetFloat("_Tree",-1);
                var fallen=Instantiate(whole,go.transform,false);
                foreach(var t in fallen.GetComponentsInChildren<Transform>())t.gameObject.layer=Solid8DebrisLayer;
                foreach(var r in fallen.GetComponentsInChildren<Renderer>())r.SetPropertyBlock(still);
            }
            else{Part(mesh,material);Part(crown,leaves);}
            var box=go.AddComponent<BoxCollider>();
            float mass=20;
            if(s.source==Solid8Source.Tree){
                float r=s.r/Mathf.Max(.05f,scale.x),h=(s.y1-s.y0-.4f)/Mathf.Max(.05f,scale.y);
                box.center=new Vector3(0,h*.45f,0);box.size=new Vector3(r*2.4f,h*.9f,r*2.4f);mass=120;
            }else{
                box.center=mesh.bounds.center;
                box.size=Vector3.Max(mesh.bounds.size,new Vector3(.05f/scale.x,.05f/scale.y,.05f/scale.z));
                mass=Solid8PropMass(s);
            }
            var body=go.AddComponent<Rigidbody>();
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.mass=mass;body.angularDamping=.4f;
            if(impact76)Life82.Attach82(body,Material82(s),s.y1-s.y0);
            town.Solid8Plates(s,go.transform);
            var push=impulse/mass;
            if(push.magnitude>13)push=push.normalized*13;
            body.linearVelocity=push+Vector3.up*(1+push.magnitude*.15f);
            body.angularVelocity=Vector3.Cross(Vector3.up,push)*.35f+new Vector3(0,Valley.Hash01(s.c.x,s.c.y)*2-1,0);
            if(solid8Loose.Count>=24){Destroy(solid8Loose[0].body.gameObject);solid8Loose.RemoveAt(0);}
            bool bin=s.source==Solid8Source.Prop&&Street20IsBin(s.element);
            solid8Loose.Add(new Solid8Loose{body=body,bin=bin});
            return true;
        }
        void Solid8Debris(){
            for(int i=0;i<solid8Loose.Count;i++){
                var d=solid8Loose[i];
                if(d.body==null||d.body.isKinematic)continue;
                if(d.bin&&d.body.IsSleeping()){d.age=0;solid8Loose[i]=d;continue;}   // asleep, and can be hit again
                if(!Valley.Paused)d.age+=Time.deltaTime;
                bool fell=d.body.position.y<data.Height(new Vector2(d.body.position.x,-d.body.position.z))-3;
                if(fell||d.age>9&&!d.bin)d.body.isKinematic=true;
                else if(d.age>20)d.body.Sleep();         // a bin still rocking after this long
                solid8Loose[i]=d;
            }
        }

        // ---------------------------------------------------------------- -solidShow
        bool solid8Show=Valley.Probe("-solidShow"),solid8Trace=Valley.Probe("-solidTrace");
        Mesh solid8Cube,solid8Tube;
        Material[] solid8Paint;
        Shown18 solid8Shown;
        void Solid8Draw(){
            if(solid8Cube==null){
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);solid8Cube=go.GetComponent<MeshFilter>().sharedMesh;go.SetActive(false);Destroy(go);
                go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);solid8Tube=go.GetComponent<MeshFilter>().sharedMesh;go.SetActive(false);Destroy(go);
                Color[] colors={new Color(1,.1f,.1f),new Color(.1f,1,.2f),new Color(1,1,0),new Color(1,.5f,0),new Color(0,.8f,1),new Color(0,.2f,1),
                    new Color(1,0,1),new Color(1,1,1),new Color(.6f,0,1),new Color(1,.6f,.8f),new Color(0,1,1)};
                solid8Paint=new Material[colors.Length];
                for(int i=0;i<colors.Length;i++){
                    solid8Paint[i]=Valley.NewMaterial("UnlitTransparent");
                    colors[i].a=.42f;
                    solid8Paint[i].SetColor("_BaseColor",colors[i]);
                }
            }
            if(!solid8Shown)solid8Shown=Shown18.New("Solid shapes",transform);
            int n=solid8.Query(walking?player:player+WorldData.Direction(heading)*10,34,solid8Found);
            for(int i=0;i<n;i++){
                var s=solid8Found[i];
                float height=Mathf.Clamp(Mathf.Min(s.y1-s.y0,s.source==Solid8Source.Building?1.6f:2.2f),.2f,3);
                float ground=Mathf.Max(s.y0,data.Height(s.c)-.05f);
                var p=new Vector3(s.c.x,ground+height*.5f,-s.c.y);
                if(s.circle)solid8Shown.Put(solid8Tube,solid8Paint[(int)s.source],Matrix4x4.TRS(p,Quaternion.identity,new Vector3(s.r*2.15f,height*.5f,s.r*2.15f)));
                else solid8Shown.Put(solid8Cube,solid8Paint[(int)s.source],Matrix4x4.TRS(p,Quaternion.LookRotation(new Vector3(-s.axis.y,0,-s.axis.x),Vector3.up),
                    new Vector3(s.hx*2+.02f,height,s.hz*2+.02f)));
            }
        }
    }

    // Runs the pool once a frame without taking any of the shared hooks.
    sealed class Solid8Driver:MonoBehaviour{
        bool failed;
        [RuntimeInitializeOnLoadMethod]
        static void Boot(){
            var go=new GameObject("Solid world driver");
            DontDestroyOnLoad(go);
            go.AddComponent<Solid8Driver>();
        }
        void LateUpdate(){
            var game=Homecoming.Game;
            if(game==null||failed)return;
            long t21=Load13.Begin();
            try{game.Solid8Frame();Load13.End(Load13.SolidFrame,t21);}
            catch(Exception e){failed=true;Debug.LogException(e);Debug.Log("AMHERST solid disabled: "+e.Message);game.Solid8End();}
        }
        void FixedUpdate(){
            var game=Homecoming.Game;
            if(game==null||failed)return;
            try{game.Break30Step();}
            catch(Exception e){failed=true;Debug.LogException(e);Debug.Log("AMHERST solid disabled: "+e.Message);game.Solid8End();}
        }
        void OnDestroy(){if(Homecoming.Game!=null)Homecoming.Game.Solid8End();}
    }
}
