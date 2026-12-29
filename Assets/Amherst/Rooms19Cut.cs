using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// The town's own building stands where the room is, and some of its walls run through it. While the player is inside,
// the triangles of the outer building that reach into the room are folded to nothing, and put back on the way out.
// Only the meshes of the record town and of the hand-made landmarks: each of those is drawn once, and its buffers can be
// read and written on the graphics card (LitMesh). Read back without waiting, sorted off the main thread.
namespace Amherst
{
    sealed class Rooms19Cut
    {
        const float Margin=.6f;
        sealed class Piece {
            internal Mesh mesh;
            internal Matrix4x4 toRoom;
            internal SubMeshDescriptor[] subs;
            internal int stride,offset;
            internal bool wide,done,written,lost;
            internal int left;                  // pieces of its buffers still to come
            internal int rawSize,vertSize;
            internal Task<(byte[],byte[])> room;
            internal byte[] verts;
            internal Task<List<int>> sorting;
            internal byte[] raw;
            internal readonly List<(int start,Array original,Array folded)> ranges=new();
            internal List<int> cut;             // the first index of every triangle that goes
        }
        readonly Homecoming game;
        readonly Rooms19Live room;
        readonly Dictionary<Mesh,Piece> pieces=new Dictionary<Mesh,Piece>();
        readonly List<MeshRenderer> near=new List<MeshRenderer>();
        int asked;                              // how far through them
        readonly Queue<(Piece,bool,int,int)> asks=new Queue<(Piece,bool,int,int)>();
        readonly Bounds around;
        float look;
        int looked;
        bool shown;
        public int Triangles;                   // folded away now
        public double Worst;                    // ms, the longest frame of this work
        public string WorstStep="";
        readonly System.Diagnostics.Stopwatch clock=new();
        void Note(System.Diagnostics.Stopwatch clock,string what){
            double ms=clock.Elapsed.TotalMilliseconds;
            if(ms>Worst){Worst=ms;WorstStep=what;}
        }

        public Rooms19Cut(Homecoming game,Rooms19Live room){
            this.game=game;this.room=room;
            var r=room.room;
            around=new Bounds(room.World(r.outline[0],r.outline[1]),Vector3.zero);
            for(int i=0;i<r.outline.Length;i+=2){
                around.Encapsulate(room.World(r.outline[i],r.outline[i+1]));
                around.Encapsulate(room.World(r.outline[i],r.outline[i+1],r.height));
            }
        }
        // True when everything found so far has been looked through.
        public bool Ready{get{if(looked==0||asked<near.Count)return false;foreach(var p in pieces.Values)if(!p.done)return false;return true;}}

        // For the probe: after Restore, is every index buffer that was written what it was? Waits for the card.
        public sealed class Check{public int parts,wrong;readonly List<Piece> looked=new List<Piece>();
            internal void Look(object p)=>looked.Add((Piece)p);
            public void Run(){
                foreach(var p in looked){
                    if(!p.mesh)continue;
                    using var buffer=p.mesh.GetIndexBuffer();
                    var got=AsyncGPUReadback.Request(buffer);got.WaitForCompletion();
                    parts++;
                    if(got.hasError){wrong++;continue;}
                    var now=got.GetData<byte>();
                    for(int i=0;i<p.raw.Length;i++)if(now[i]!=p.raw[i]){wrong++;break;}
                }
            }
        }
        public Check Written(){
            var check=new Check();
            foreach(var p in pieces.Values)if(p.written&&p.cut!=null&&p.cut.Count>0)check.Look(p);
            return check;
        }
        public string Report(){
            var t=new System.Text.StringBuilder($"folded {Triangles}");
            foreach(var p in pieces.Values)t.Append($" | {(p.mesh?p.mesh.name:"gone")} {p.cut?.Count} lost {p.lost}");
            return t.ToString();
        }
        // Once a frame. With show the found triangles are folded away, also those of parts that stream in later.
        public void Tick(float dt,bool show){
            clock.Restart();
            string did="look";
            shown|=show;
            look-=dt;
            if(look<=0&&asked>=near.Count){
                look=.5f;looked++;
                near.Clear();asked=0;
                game.Rooms19Outer(around,near);
                did="scan";
            }else while(asked<near.Count){
                var r=near[asked++];
                int before=pieces.Count;
                if(r)Ask(r);
                if(pieces.Count>before){did="ask";break;}
            }
            Request();
            foreach(var p in pieces.Values){
                if(p.done){
                    if(shown&&!p.written){Write(p,true);did="write";break;}
                    continue;
                }
                if(!p.mesh){p.done=true;continue;}
                if(p.sorting==null){
                    if(p.lost){p.done=true;continue;}
                    if(p.left>0)continue;
                    var raw=p.raw;var verts=p.verts;var shape=room.room;
                    p.verts=null;
                    p.sorting=Task.Run(()=>Sort(p,raw,verts,shape));
                    continue;
                }
                if(!p.sorting.IsCompleted)continue;
                p.cut=p.sorting.IsFaulted?new List<int>():p.sorting.Result;
                if(p.sorting.IsFaulted)Debug.LogException(p.sorting.Exception);
                p.sorting=null;p.done=true;
            }
            Note(clock,did);
        }
        void Ask(MeshRenderer r){
            var filter=r.GetComponent<MeshFilter>();
            var mesh=filter?filter.sharedMesh:null;
            if(!mesh||pieces.ContainsKey(mesh))return;
            if((mesh.indexBufferTarget&GraphicsBuffer.Target.Raw)==0||(mesh.vertexBufferTarget&GraphicsBuffer.Target.Raw)==0)return;
            if(mesh.GetVertexAttributeFormat(VertexAttribute.Position)!=VertexAttributeFormat.Float32)return;
            var p=new Piece{mesh=mesh,toRoom=room.root.worldToLocalMatrix*r.localToWorldMatrix,
                stride=mesh.GetVertexBufferStride(0),offset=mesh.GetVertexAttributeOffset(VertexAttribute.Position),
                wide=mesh.indexFormat==IndexFormat.UInt32,subs=new SubMeshDescriptor[mesh.subMeshCount]};
            for(int i=0;i<p.subs.Length;i++)p.subs[i]=mesh.GetSubMesh(i);
            Plan(p,true);Plan(p,false);
            pieces[mesh]=p;
        }
        // A big part is read a piece a frame: what comes back is only there for that frame and is copied at once.
        const int Chunk=1<<20;
        void Plan(Piece p,bool index){
            int total;
            using(var b=index?p.mesh.GetIndexBuffer():p.mesh.GetVertexBuffer(0))total=b.count*b.stride;
            if(index)p.rawSize=total;else p.vertSize=total;
            int step=total%4==0?Chunk:total;
            for(int at=0;at<total;at+=step){
                p.left++;
                asks.Enqueue((p,index,at,Math.Min(step,total-at)));
            }
        }
        void Request(){
            if(asks.Count==0)return;
            var (p,index,at,size)=asks.Dequeue();
            if(!p.mesh){p.lost=true;return;}
            // Megabytes to hold them in are asked for off the main thread.
            if(p.room==null){int ni=p.rawSize,nv=p.vertSize;p.room=Task.Run(()=>(new byte[ni],new byte[nv]));}
            if(!p.room.IsCompleted){asks.Enqueue((p,index,at,size));return;}
            if(p.raw==null)(p.raw,p.verts)=p.room.Result;
            var into=index?p.raw:p.verts;
            using var buffer=index?p.mesh.GetIndexBuffer():p.mesh.GetVertexBuffer(0);
            Action<AsyncGPUReadbackRequest> take=got=>{
                if(got.hasError){p.lost=true;return;}
                var clock=System.Diagnostics.Stopwatch.StartNew();
                NativeArray<byte>.Copy(got.GetData<byte>(),0,into,at,size);
                p.left--;
                Note(clock,"copy");
            };
            if(size==into.Length)AsyncGPUReadback.Request(buffer,take);
            else AsyncGPUReadback.Request(buffer,size,at,take);
        }
        static int Index(byte[] raw,int i,bool wide)=>wide?BitConverter.ToInt32(raw,i*4):BitConverter.ToUInt16(raw,i*2);
        static List<int> Sort(Piece p,byte[] raw,byte[] verts,Rooms19Room room){
            var found=new List<int>();
            var lo=new Vector2(float.MaxValue,float.MaxValue);var hi=-lo;
            for(int i=0;i<room.outline.Length;i+=2){
                var at=new Vector2(room.outline[i],room.outline[i+1]);
                lo=Vector2.Min(lo,at);hi=Vector2.Max(hi,at);
            }
            Vector3 Point(int v){
                int o=v*p.stride+p.offset;
                return p.toRoom.MultiplyPoint3x4(new Vector3(BitConverter.ToSingle(verts,o),BitConverter.ToSingle(verts,o+4),BitConverter.ToSingle(verts,o+8)));
            }
            foreach(var sub in p.subs){
                if(sub.topology!=MeshTopology.Triangles)continue;
                for(int t=sub.indexStart;t+2<sub.indexStart+sub.indexCount;t+=3){
                    Vector3 a=Point(Index(raw,t,p.wide)+sub.baseVertex),b=Point(Index(raw,t+1,p.wide)+sub.baseVertex),c=Point(Index(raw,t+2,p.wide)+sub.baseVertex);
                    // Room frame: x across, y up, z = the room's y (inwards).
                    Vector3 min=Vector3.Min(a,Vector3.Min(b,c)),max=Vector3.Max(a,Vector3.Max(b,c));
                    if(max.x<lo.x-Margin||min.x>hi.x+Margin||max.z<lo.y-Margin||min.z>hi.y+Margin||max.y<.06f||min.y>room.height+.3f)continue;
                    float longest=Mathf.Sqrt(Mathf.Max((a-b).sqrMagnitude,Mathf.Max((b-c).sqrMagnitude,(c-a).sqrMagnitude)));
                    int n=Mathf.Clamp(Mathf.CeilToInt(longest/.3f),3,64);
                    bool inside=false;
                    for(int i=0;i<=n&&!inside;i++)for(int j=0;i+j<=n&&!inside;j++){
                        var at=a+(b-a)*(i/(float)n)+(c-a)*(j/(float)n);
                        // Also a little outside the room: shop fronts stand in front of its windows.
                        inside=at.y>.06f&&at.y<room.height+.3f&&(Rooms19Room.InRing(room.outline,at.x,at.z)||Rooms19Room.ToRing(room.outline,at.x,at.z)<Margin);
                    }
                    if(inside)found.Add(t);
                }
            }
            // Pack nearby cuts on the worker. Keep the gaps intact in both copies.
            int size=p.wide?4:2;
            for(int i=0;i<found.Count;){
                int first=i,start=found[i++];
                while(i<found.Count&&found[i]-found[i-1]<=96)i++;
                int count=found[i-1]+3-start;
                Array original=p.wide?new uint[count]:new ushort[count];
                Buffer.BlockCopy(raw,start*size,original,0,count*size);
                var folded=(Array)original.Clone();
                for(int j=first;j<i;j++){
                    int offset=(found[j]-start)*size;
                    Buffer.BlockCopy(folded,offset,folded,offset+size,size);
                    Buffer.BlockCopy(folded,offset,folded,offset+2*size,size);
                }
                p.ranges.Add((start,original,folded));
            }
            return found;
        }
        void Write(Piece p,bool fold){
            p.written=fold;
            if(!p.mesh||p.cut==null||p.cut.Count==0)return;
            using var buffer=p.mesh.GetIndexBuffer();
            foreach(var range in p.ranges)
                buffer.SetData(fold?range.folded:range.original,0,range.start,range.original.Length);
            Triangles+=(fold?1:-1)*p.cut.Count;
        }
        // Everything as it was.
        public void Restore(){
            foreach(var p in pieces.Values)if(p.written)Write(p,false);
            pieces.Clear();asks.Clear();shown=false;
        }
    }
    public sealed partial class Homecoming
    {
        internal void Rooms19Outer(Bounds around,List<MeshRenderer> into)=>town?.Rooms19Outer(around,into);
    }
    public sealed partial class Neighborhood
    {
        internal void Rooms19Outer(Bounds around,List<MeshRenderer> into){
            void Take(Transform t){
                if(t&&t.TryGetComponent(out MeshRenderer r)&&r.bounds.Intersects(around))into.Add(r);
            }
            if(fabricRoot)foreach(Transform t in fabricRoot)Take(t);
            foreach(var block in active.Values)Take(block.root.transform.Find("Landmarks"));
            foreach(var old in collegeLayers)if(old&&old.activeInHierarchy)Take(old.transform);      // the hand-made library tower
        }
    }
}
