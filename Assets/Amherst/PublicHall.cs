using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Keep the source town meshes intact. Several entrances can share one streamed
    // mesh. A single derived mesh per renderer applies all its current openings.
    internal sealed class PublicHall
    {
        readonly Rooms19Live room;
        readonly Bounds[] openings;
        readonly Bounds world;
        readonly List<MeshRenderer> nearby = new();
        readonly List<Facade> parts = new();
        static readonly Dictionary<MeshFilter,Facade> shared = new();
#if AMHERST_TESTS
        // The opening keeps the landmark renderer and replaces only its mesh.
        internal static bool Flight233Landmark(MeshFilter filter,Mesh source)=>
            shared.TryGetValue(filter,out var facade)&&facade.Flight233Source==source&&!facade.Lost;
#endif
        float scan;
        bool scanned;

        internal PublicHall(Rooms19Live room)
        {
            this.room = room;
            var r = room.room;
            var local = new Bounds();
            local.SetMinMax(new Vector3(-r.doorWidth*.5f,.005f,-.75f),
                            new Vector3( r.doorWidth*.5f,r.doorHeight,1f));
            // The surveyed front wall continues behind the projecting Walmart
            // vestibule at x=3.95. The room supplies the glazing and two ways
            // through it. Only clear the strip behind this inner screen.
            openings = r.name=="walmart"
                ? new[]{local,new Bounds(new Vector3(3.95f,1.575f,7.7f),new Vector3(.16f,3.15f,15.04f))}
                : new[]{local};
            var box = new Bounds(room.root.TransformPoint(local.center),Vector3.zero);
            foreach(var opening in openings)
            for(int i=0;i<8;i++)
                box.Encapsulate(room.root.TransformPoint(new Vector3(
                    (i&1)==0?opening.min.x:opening.max.x,(i&2)==0?opening.min.y:opening.max.y,
                    (i&4)==0?opening.min.z:opening.max.z)));
            world = box;
        }

        internal bool Ready {
            get {
                if(!scanned)return false;
                foreach(var part in parts)if(!part.Lost&&!part.ready)return false;
                return true;
            }
        }

        internal void Tick()
        {
            if(!room.root||!Homecoming.Game)return;
            if(!scanned||Time.unscaledTime>=scan){
                scan=Time.unscaledTime+.4f;
                for(int i=parts.Count-1;i>=0;i--)if(parts[i].Lost){
                    parts[i].Remove(this);
                    parts.RemoveAt(i);
                }
                nearby.Clear();
                Homecoming.Game.Rooms19Outer(world,nearby);
                foreach(var renderer in nearby){
                    if(!renderer||!renderer.TryGetComponent(out MeshFilter filter)||!filter.sharedMesh)continue;
                    if(!shared.TryGetValue(filter,out var facade)){
                        facade=new Facade(filter);
                        shared.Add(filter,facade);
                    }
                    if(parts.Contains(facade))continue;
                    parts.Add(facade);
                    facade.Add(this);
                }
                scanned=true;
            }
            foreach(var part in parts)part.Tick();
        }

        internal void Restore()
        {
            foreach(var part in parts)part.Remove(this);
            parts.Clear();
            nearby.Clear();
            scanned=false;
        }

        readonly struct Opening
        {
            internal readonly Matrix4x4 map;
            internal readonly Vector3 min,max;
            internal Opening(PublicHall door, Transform source, Bounds bounds)
            {
                map=door.room.root.worldToLocalMatrix*source.localToWorldMatrix;
                min=bounds.min;
                max=bounds.max;
            }
        }

        sealed class Facade
        {
            readonly MeshFilter filter;
            readonly Mesh original;
#if AMHERST_TESTS
            internal Mesh Flight233Source=>original;
#endif
            readonly List<PublicHall> doors=new();
            Mesh clipped;
            Geometry job;
            int frame=-1;
            internal bool ready;
            internal bool Lost=>!filter||!original||(filter.sharedMesh!=original&&filter.sharedMesh!=clipped);
            internal Facade(MeshFilter filter){this.filter=filter;original=filter.sharedMesh;}
            internal void Add(PublicHall door){doors.Add(door);Restart();}
            internal void Remove(PublicHall door)
            {
                doors.Remove(door);
                if(doors.Count>0){Restart();return;}
                shared.Remove(filter);
                if(filter&&clipped&&filter.sharedMesh==clipped)filter.sharedMesh=original;
                if(clipped)UnityEngine.Object.Destroy(clipped);
                job=null;
            }
            void Restart()
            {
                ready=false;
                job=null;
                if(Lost)return;
                int count=0;
                foreach(var door in doors)count+=door.openings.Length;
                var cuts=new Opening[count];
                int i=0;
                foreach(var door in doors)
                    foreach(var bounds in door.openings)
                        cuts[i++]=new Opening(door,filter.transform,bounds);
                job=new Geometry(original,cuts);
            }
            internal void Tick()
            {
                if(job==null||Lost||frame==Time.frameCount)return;
                frame=Time.frameCount;
                if(job.error!=null){
                    Debug.LogWarning("AMHERST doorway remains closed: "+job.error);
                    job=null;
                    return;
                }
                try{
                    if(!job.Finished(original))return;
                    var replacement=job.Upload(original);
                    filter.sharedMesh=replacement?replacement:original;
                    if(clipped)UnityEngine.Object.Destroy(clipped);
                    clipped=replacement;
                    job=null;
                    ready=true;
                }catch(Exception e){
                    job=null;
                    Debug.LogException(e);
                }
            }
        }

        // BlockUpload uses three Float32 streams, Fabric a single interleaved
        // stream with signed packed normals and tangents. Other landmark surfaces
        // use Unity's default layout. Preserve descriptors, UV sets and submeshes.
        sealed class Geometry
        {
            readonly Opening[] cuts;
            readonly VertexAttributeDescriptor[] attributes;
            readonly int[] offsets,strides;
            readonly SubMeshDescriptor[] sub;
            readonly int position,offset;
            readonly bool wide;
            readonly byte[][] streams;
            readonly int vertexCount;
            readonly List<Vertex> added=new();
            readonly List<int> indices=new();
            byte[] raw;
            int stream=-1,start,pending;
            Task work;
            bool changed;
            internal string error;

            internal Geometry(Mesh mesh,Opening[] cuts)
            {
                this.cuts=cuts;
                vertexCount=mesh.vertexCount;
                wide=mesh.indexFormat==IndexFormat.UInt32;
                streams=new byte[mesh.vertexBufferCount][];
                strides=new int[streams.Length];
                for(int i=0;i<strides.Length;i++)strides[i]=mesh.GetVertexBufferStride(i);
                attributes=mesh.GetVertexAttributes();
                offsets=new int[attributes.Length];
                for(int i=0;i<attributes.Length;i++){
                    var a=attributes[i];
                    offsets[i]=mesh.GetVertexAttributeOffset(a.attribute);
                    if(a.format!=VertexAttributeFormat.Float32&&a.format!=VertexAttributeFormat.SNorm8)
                        error="unexpected vertex attribute "+a;
                }
                position=mesh.GetVertexAttributeStream(VertexAttribute.Position);
                offset=mesh.GetVertexAttributeOffset(VertexAttribute.Position);
                sub=new SubMeshDescriptor[mesh.subMeshCount];
                for(int i=0;i<sub.Length;i++){
                    sub[i]=mesh.GetSubMesh(i);
                    if(sub[i].topology!=MeshTopology.Triangles)error="non-triangle surface";
                }
                if(!SystemInfo.supportsAsyncGPUReadback||mesh.GetVertexAttributeFormat(VertexAttribute.Position)!=VertexAttributeFormat.Float32||
                    (mesh.vertexBufferTarget&GraphicsBuffer.Target.Raw)==0||(mesh.indexBufferTarget&GraphicsBuffer.Target.Raw)==0)
                    error="unavailable vertex data";
            }

            // Only read a bounded block per frame. No mesh readback on the
            // render thread during a crossing, and no waits for the GPU.
            internal bool Finished(Mesh mesh)
            {
                if(stream<streams.Length){
                    using var buffer=stream<0?mesh.GetIndexBuffer():mesh.GetVertexBuffer(stream);
                    int size=buffer.count*buffer.stride;
                    byte[] target=stream<0?(raw??=new byte[size]):(streams[stream]??=new byte[size]);
                    int at=start;
                    int count=Math.Min(1<<20,size-start);
                    pending++;
                    void Copy(AsyncGPUReadbackRequest got){
                        pending--;
                        if(got.hasError){error="mesh readback failed";return;}
                        Unity.Collections.NativeArray<byte>.Copy(got.GetData<byte>(),0,target,at,count);
                    }
                    if(count==size)AsyncGPUReadback.Request(buffer,Copy);
                    else AsyncGPUReadback.Request(buffer,count,start,Copy);
                    start+=count;
                    if(start==size){stream++;start=0;}
                    return false;
                }
                if(pending!=0)return false;
                if(work==null){work=Task.Run(Clip);return false;}
                if(!work.IsCompleted)return false;
                if(work.IsFaulted){error=work.Exception.GetBaseException().Message;return false;}
                return true;
            }

            int Index(int i)=>wide?BitConverter.ToInt32(raw,i*4):BitConverter.ToUInt16(raw,i*2);
            Vector3 Point(int i)
            {
                int k=i*strides[position]+offset;
                var v=streams[position];
                return new Vector3(BitConverter.ToSingle(v,k),BitConverter.ToSingle(v,k+4),BitConverter.ToSingle(v,k+8));
            }

            // Barycentric weights always refer to the original triangle. Do
            // the rounding of packed channels only once, at the final edge.
            readonly struct Vertex
            {
                internal readonly int a,b,c;
                internal readonly Vector3 p,w;
                internal Vertex(int a,int b,int c,Vector3 p,Vector3 w)
                {this.a=a;this.b=b;this.c=c;this.p=p;this.w=w;}
                internal Vertex Between(Vertex other,float t)=>new Vertex(a,b,c,
                    Vector3.LerpUnclamped(p,other.p,t),Vector3.LerpUnclamped(w,other.w,t));
            }

            static bool Overlap(Opening cut,Vector3 a,Vector3 b,Vector3 c)
            {
                a=cut.map.MultiplyPoint3x4(a);
                b=cut.map.MultiplyPoint3x4(b);
                c=cut.map.MultiplyPoint3x4(c);
                var lo=Vector3.Min(a,Vector3.Min(b,c));
                var hi=Vector3.Max(a,Vector3.Max(b,c));
                return hi.x>cut.min.x&&lo.x<cut.max.x&&hi.y>cut.min.y&&lo.y<cut.max.y&&hi.z>cut.min.z&&lo.z<cut.max.z;
            }

            // Split a convex polygon against the six jamb/sill/depth planes.
            // Emit each outside fragment once. Only the last inside piece goes.
            static bool Subtract(Opening cut,List<Vertex> polygon,List<List<Vertex>> output)
            {
                int mark=output.Count;
                var rest=polygon;
                for(int plane=0;plane<6&&rest.Count>=3;plane++){
                    int axis=plane/2;
                    bool lower=(plane&1)==0;
                    float Distance(Vertex v){
                        float q=cut.map.MultiplyPoint3x4(v.p)[axis];
                        return lower?q-cut.min[axis]:cut.max[axis]-q;
                    }
                    var outside=new List<Vertex>(6);
                    var inside=new List<Vertex>(6);
                    var prev=rest[rest.Count-1];
                    float d=Distance(prev);
                    foreach(var v in rest){
                        float e=Distance(v);
                        if((d<0&&e>0)||(d>0&&e<0)){
                            var edge=prev.Between(v,d/(d-e));
                            outside.Add(edge);inside.Add(edge);
                        }
                        if(e<=0)outside.Add(v);
                        if(e>=0)inside.Add(v);
                        prev=v;d=e;
                    }
                    if(outside.Count>=3)output.Add(outside);
                    rest=inside;
                }
                if(rest.Count>=3)return true;
                output.RemoveRange(mark,output.Count-mark);
                output.Add(polygon);
                return false;
            }

            void Clip()
            {
                for(int k=0;k<sub.Length;k++){
                    var s=sub[k];
                    int first=indices.Count;
                    for(int i=s.indexStart;i<s.indexStart+s.indexCount;i+=3){
                        int a=Index(i)+s.baseVertex,b=Index(i+1)+s.baseVertex,c=Index(i+2)+s.baseVertex;
                        var pa=Point(a);var pb=Point(b);var pc=Point(c);
                        List<List<Vertex>> polygons=null;
                        bool touched=false;
                        foreach(var cut in cuts){
                            if(!Overlap(cut,pa,pb,pc))continue;
                            polygons??=new List<List<Vertex>>{new List<Vertex>{
                                new Vertex(a,b,c,pa,Vector3.right),new Vertex(a,b,c,pb,Vector3.up),new Vertex(a,b,c,pc,Vector3.forward)}};
                            var next=new List<List<Vertex>>();
                            foreach(var poly in polygons)touched|=Subtract(cut,poly,next);
                            polygons=next;
                        }
                        if(!touched){indices.Add(a);indices.Add(b);indices.Add(c);continue;}
                        changed=true;
                        foreach(var polygon in polygons){
                            int baseId=vertexCount+added.Count;
                            added.AddRange(polygon);
                            for(int t=2;t<polygon.Count;t++){
                                indices.Add(baseId);indices.Add(baseId+t-1);indices.Add(baseId+t);
                            }
                        }
                    }
                    s.indexStart=first;s.indexCount=indices.Count-first;s.baseVertex=0;
                    sub[k]=s;
                }
                if(!changed)return;
                for(int i=0;i<streams.Length;i++)Array.Resize(ref streams[i],(vertexCount+added.Count)*strides[i]);
                for(int i=0;i<added.Count;i++){
                    var v=added[i];
                    for(int j=0;j<attributes.Length;j++){
                        var attr=attributes[j];
                        int stride=strides[attr.stream];
                        var data=streams[attr.stream];
                        bool packed=attr.format==VertexAttributeFormat.SNorm8;
                        for(int z=0;z<attr.dimension;z++){
                            int at=offsets[j]+z*(packed?1:4);
                            float Get(int id)=>packed?(sbyte)data[id*stride+at]:BitConverter.ToSingle(data,id*stride+at);
                            float value=v.w.x*Get(v.a)+v.w.y*Get(v.b)+v.w.z*Get(v.c);
                            int dest=(vertexCount+i)*stride+at;
                            if(packed)data[dest]=unchecked((byte)(sbyte)Mathf.Clamp(Mathf.RoundToInt(value),-127,127));
                            else BitConverter.TryWriteBytes(data.AsSpan(dest,4),value);
                        }
                    }
                }
            }

            internal Mesh Upload(Mesh original)
            {
                if(!changed)return null;
                var mesh=new Mesh{name=original.name+" (entrance)",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                try{
                    mesh.SetVertexBufferParams(vertexCount+added.Count,attributes);
                    for(int i=0;i<streams.Length;i++)mesh.SetVertexBufferData(streams[i],0,0,streams[i].Length,i);
                    mesh.SetIndexBufferParams(indices.Count,IndexFormat.UInt32);
                    mesh.SetIndexBufferData(indices,0,0,indices.Count);
                    mesh.SetSubMeshes(sub,0,sub.Length);
                    mesh.bounds=original.bounds;
                    mesh.UploadMeshData(true);
                    return mesh;
                }catch{
                    UnityEngine.Object.Destroy(mesh);
                    throw;
                }
            }
        }
    }
}
