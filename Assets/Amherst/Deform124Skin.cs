using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // All panels bind in the same car space, including both copies of every seam.
    internal sealed class Deform124Skin : IDisposable
    {
        const MeshUpdateFlags Flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
        // Notify renderers once with the final bounds, not for each partial stream.
        const MeshUpdateFlags Fix132Stream=Flags|MeshUpdateFlags.DontNotifyMeshUsers;
        const int Deform129Batch=4096;
        // Only positions have a deadline. Keep the static UVs out of every dent upload.
        static readonly VertexAttributeDescriptor[] deform129Street={
            new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.Normal,stream:1),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,dimension:2,stream:2)
        };
        static readonly VertexAttributeDescriptor[] deform129Sport={
            new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.Normal,stream:1),
            new VertexAttributeDescriptor(VertexAttribute.Tangent,dimension:4,stream:2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,dimension:2,stream:3)
        };
        struct Dent151Vertex { internal int weld; internal float3 area; }
        NativeArray<Dent151Vertex> dent151Vertices;
        NativeArray<float3> dent151Delta;
        NativeArray<int> dent151Island;
        struct Box { public float3 lo,hi; public float moved; }

        NativeArray<Vector3> rest,flat,work,normals;
        NativeArray<Vector4> stockTangents,tangents;
        NativeArray<int> triangles,visible126;
        NativeArray<int> deform127Split;
        internal bool Deform127Broken=>deform127Split.IsCreated&&deform127Split[0]<triangles.Length;
        NativeArray<Vector2> uv126;
        readonly Matrix4x4 frame126;
        readonly int coat126;
        NativeArray<Box> boxes;
        readonly float3x3 toBody,fromBody;
        readonly Bounds original;
        JobHandle pending;
        bool deform129Cut;
        internal bool Deform129Tangents=>tangents.Length!=0;
#if AMHERST_TESTS
        internal int Dent151Weld(int i)=>dent151Vertices[i].weld;
        internal bool Deform129Moved=>boxes.Length!=0&&boxes[0].moved>0;
        internal int Deform129Mismatch(Mesh mesh){
            using var snapshot=Mesh.AcquireReadOnlyMeshData(mesh);
            var data=snapshot[0];
            var points=data.GetVertexData<Vector3>(0);
            var n=data.GetVertexData<Vector3>(1);
            var uv=data.GetVertexData<Vector2>(Deform129Tangents?3:2);
            var indices=data.GetIndexData<int>();
            var expected=Shown126;
            if(points.Length!=work.Length||n.Length!=normals.Length||uv.Length!=uv126.Length||
                indices.Length!=expected.Length)return 0;
            for(int i=0;i<points.Length;i++)if(!points[i].Equals(work[i])||!n[i].Equals(normals[i])||
                !uv[i].Equals(uv126[i]))return i;
            if(Deform129Tangents){
                var t=data.GetVertexData<Vector4>(2);
                if(t.Length!=tangents.Length)return 0;
                for(int i=0;i<t.Length;i++)if(!t[i].Equals(tangents[i]))return i;
            }
            for(int i=0;i<indices.Length;i++)if(indices[i]!=expected[i])return i;
            return -1;
        }
#endif

        internal NativeArray<Vector3> Rest=>rest;
        internal NativeArray<Vector3> Flat=>flat;
        internal NativeArray<Vector3> Work=>work;
        internal NativeArray<Vector3> Normals=>normals;
        internal NativeArray<int> Triangles=>triangles;
        internal int MeshBytes { get; private set; }
        internal NativeArray<int> Shown126=>deform129Cut?visible126:triangles;

        static NativeArray<T> Buffer<T>(int n) where T:unmanaged =>
            new NativeArray<T>(n,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);

        internal Deform124Skin(Mesh readable,Matrix4x4 toBody,Bounds cage)
        {
            original=readable.bounds;
            frame126=toBody;
            this.toBody=new float3x3((Vector3)toBody.GetColumn(0),(Vector3)toBody.GetColumn(1),(Vector3)toBody.GetColumn(2));
            fromBody=math.inverse(this.toBody);
            int n=readable.vertexCount;
            try {
                rest=Buffer<Vector3>(n); flat=Buffer<Vector3>(n);
                work=Buffer<Vector3>(n); normals=Buffer<Vector3>(n);
                dent151Vertices=Buffer<Dent151Vertex>(n); dent151Delta=Buffer<float3>(n);
                boxes=Buffer<Box>(1);dent151Island=Buffer<int>(n);
                using(var snapshot=Mesh.AcquireReadOnlyMeshData(readable)){
                    var data=snapshot[0];
                    data.GetVertices(rest); data.GetNormals(flat);
                    work.CopyFrom(rest); normals.CopyFrom(flat);
                    int nt=data.HasVertexAttribute(VertexAttribute.Tangent)?n:0;
                    stockTangents=Buffer<Vector4>(nt); tangents=Buffer<Vector4>(nt);
                    if(nt>0)data.GetTangents(stockTangents);
                    int count=0;
                    coat126=data.GetSubMesh(0).indexCount;
                    for(int s=0;s<data.subMeshCount;s++)count+=data.GetSubMesh(s).indexCount;
                    triangles=Buffer<int>(count);
                    for(int s=0,at=0;s<data.subMeshCount;s++){
                        int length=data.GetSubMesh(s).indexCount;
                        if(length>0)data.GetIndices(triangles.GetSubArray(at,length),s,true);
                        at+=length;
                    }
                    visible126=Buffer<int>(count);
                    deform127Split=Buffer<int>(1);deform127Split[0]=count;
                    uv126=Buffer<Vector2>(n);
                    if(data.HasVertexAttribute(VertexAttribute.TexCoord0))data.GetUVs(0,uv126);
                    else for(int i=0;i<n;i++)uv126[i]=default;
                    // Include CPU and GPU payloads of the readable copy. Shared stock is paid for once.
                    int stride=0;
                    for(int s=0;s<data.vertexBufferCount;s++)stride+=data.GetVertexBufferStride(s);
                    int copy=n*stride+count*4;
                    MeshBytes=88*n+32*nt+8*count+28*boxes.Length+2*copy+4;
                }
                pending=new Dent151Bind{rest=rest,indices=triangles,vertices=dent151Vertices,island=dent151Island,frame=frame126}.Schedule();
            } catch {
                Dispose();
                throw;
            }
        }

        [BurstCompile]
        struct Dent151Bind : IJob {
            [ReadOnly] internal NativeArray<Vector3> rest;
            [ReadOnly] internal NativeArray<int> indices;
            internal NativeArray<Dent151Vertex> vertices;
            internal NativeArray<int> island;
            internal Matrix4x4 frame;
            int Root(int i){
                while(island[i]!=i){island[i]=island[island[i]];i=island[i];}
                return i;
            }
            public void Execute(){
                // UV islands keep their own shading but share one displacement.
                var map=new NativeHashMap<float3,int>(rest.Length,Allocator.Temp);
                for(int i=0;i<rest.Length;i++){
                    float3 p=rest[i];
                    p=math.select(p,0f,p==0f); // Hash both signs of zero alike.
                    if(!map.TryGetValue(p,out int root)){root=i;map.Add(p,i);}
                    vertices[i]=new Dent151Vertex{weld=root};
                    island[i]=root;
                }
                map.Dispose();
                for(int i=0;i<indices.Length;i+=3){
                    int a=indices[i],b=indices[i+1],c=indices[i+2];
                    var area=math.cross((float3)(rest[b]-rest[a]),(float3)(rest[c]-rest[a]));
                    Add(a,area);Add(b,area);Add(c,area);
                    int root=Root(a);
                    island[Root(b)]=root;island[Root(c)]=root;
                }
                // One representative face makes each connected window fall out as a unit.
                var largest=new NativeArray<float>(rest.Length,Allocator.Temp);
                var face=new NativeArray<int>(rest.Length,Allocator.Temp);
                for(int i=0;i<indices.Length;i+=3){
                    int a=indices[i],root=Root(a);
                    var area=math.lengthsq(math.cross((float3)(rest[indices[i+1]]-rest[a]),(float3)(rest[indices[i+2]]-rest[a])));
                    if(area>=largest[root]){largest[root]=area;face[root]=i;}
                }
                for(int i=0;i<rest.Length;i++)island[i]=Root(i);
                // Never sever a lamp or mirror from a connected body panel.
                if(indices.Length==0){largest.Dispose();face.Dispose();return;}
                var extent=new NativeArray<float>(rest.Length,Allocator.Temp);
                for(int i=0;i<rest.Length;i++){
                    int root=island[i];
                    var offset=frame.MultiplyVector(rest[i]-rest[indices[face[root]]]);
                    extent[root]=math.max(extent[root],offset.sqrMagnitude);
                }
                for(int i=0;i<rest.Length;i++){
                    int root=island[i];
                    island[i]=extent[root]>.56f*.56f?~face[root]:face[root];
                }
                extent.Dispose();
                largest.Dispose();face.Dispose();
            }
            void Add(int i,float3 area){
                var v=vertices[i];v.area+=area;vertices[i]=v;
            }
        }

        [BurstCompile]
        struct Dent151Bend : IJob {
            [ReadOnly] internal NativeArray<Dent151Vertex> vertices;
            [ReadOnly] internal NativeArray<Vector3> rest,flat;
            [ReadOnly] internal NativeArray<int> indices;
            [ReadOnly] internal NativeArray<Vector4> stockTangents;
            [ReadOnly] internal NativeArray<Deform124Solver.Result> result;
            internal NativeArray<Vector3> work,normals;
            internal NativeArray<Vector4> tangents;
            internal NativeArray<float3> delta;
            [WriteOnly] internal NativeArray<Box> boxes;
            internal float3x3 toBody,fromBody;
            internal float3 origin;
            internal Deform126Steel form;

            bool Edge(int a,int b,float3 ab,float length2){
                var edge=ab+delta[b]-delta[a];
                float sq=math.lengthsq(edge);
                if(sq<=1.149f*1.149f*length2)return false;
                var correction=edge*(.5f-.57f*math.sqrt(length2/sq));
                delta[a]+=correction;delta[b]-=correction;
                return true;
            }
            // Edge lengths alone miss a long triangle folding over its base.
            bool Altitude(int a,int b,int c,float3 ab,float3 ac,float length2){
                if(length2<1e-16f)return false;
                float t=math.saturate(math.dot(ac,ab)/length2);
                float h2=math.lengthsq(ac-ab*t);
                var error=delta[c]-math.lerp(delta[a],delta[b],t);
                float sq=math.lengthsq(error);
                if(sq<=.16f*h2+1e-16f)return false;
                float u=1-t;
                var fix=error*((1-.32f*math.sqrt(h2/sq))/(1+t*t+u*u));
                delta[c]-=fix;delta[a]+=u*fix;delta[b]+=t*fix;
                return true;
            }
            bool Constrain(){
                bool changed=false;
                for(int i=0;i<indices.Length;i+=3){
                    int a=vertices[indices[i]].weld,b=vertices[indices[i+1]].weld,c=vertices[indices[i+2]].weld;
                    if(a==b||b==c||a==c)continue;
                    float3 ab=rest[b]-rest[a],ac=rest[c]-rest[a],bc=rest[c]-rest[b];
                    float x=math.lengthsq(ab),y=math.lengthsq(ac),z=math.lengthsq(bc);
                    changed|=Edge(a,b,ab,x);
                    changed|=Edge(a,c,ac,y);
                    changed|=Edge(b,c,bc,z);
                    changed|=x>=y&&x>=z?Altitude(a,b,c,ab,ac,x):
                        y>=z?Altitude(a,c,b,ac,ab,y):Altitude(b,c,a,bc,-ab,z);
                }
                return changed;
            }
            public void Execute(){
                form.Deform129Finish(result[0]);
                float moved=0;
                for(int i=0;i<rest.Length;i++){
                    if(vertices[i].weld!=i)continue;
                    var p=math.mul(toBody,(float3)rest[i])+origin;
                    var d=math.mul(fromBody,(float3)form.Dent151Shift(p));
                    delta[i]=d;
                    moved=math.max(moved,math.lengthsq(d));
                }
                if(moved==0){
                    work.CopyFrom(rest);normals.CopyFrom(flat);
                    if(tangents.Length>0)tangents.CopyFrom(stockTangents);
                    boxes[0]=new Box();
                    return;
                }
                for(int pass=0;pass<8;pass++)if(!Constrain())break;
                float3 lo=new float3(float.MaxValue),hi=-lo;
                for(int i=0;i<rest.Length;i++){
                    var p=(float3)rest[i]+delta[vertices[i].weld];
                    work[i]=p;lo=math.min(lo,p);hi=math.max(hi,p);
                    normals[i]=default;
                }
                boxes[0]=new Box{lo=lo,hi=hi,moved=moved};
                for(int i=0;i<indices.Length;i+=3){
                    int a=indices[i],b=indices[i+1],c=indices[i+2];
                    Vector3 area=math.cross((float3)(work[b]-work[a]),(float3)(work[c]-work[a]));
                    normals[a]+=area;normals[b]+=area;normals[c]+=area;
                }
                // Rotate the authored frame by the change in area-weighted face normal.
                for(int i=0;i<rest.Length;i++){
                    float3 n=flat[i];
                    var before=math.normalizesafe(vertices[i].area,n);
                    var after=math.normalizesafe((float3)normals[i],before);
                    var q=math.normalizesafe(new quaternion(new float4(math.cross(before,after),1+math.dot(before,after))));
                    normals[i]=math.rotate(q,n);
                    if(tangents.Length==0)continue;
                    float4 t=stockTangents[i];
                    tangents[i]=new float4(math.rotate(q,t.xyz),t.w);
                }
            }
        }

        internal JobHandle Schedule(in Deform124Solver solver,Deform126Steel steel,JobHandle after=default){
            deform129Cut=false;
            pending=new Dent151Bend{
                vertices=dent151Vertices,delta=dent151Delta,indices=triangles,rest=rest,flat=flat,
                stockTangents=stockTangents,result=solver.result,work=work,normals=normals,tangents=tangents,
                boxes=boxes,toBody=toBody,fromBody=fromBody,origin=(Vector3)frame126.GetColumn(3),form=steel
            }.Schedule(JobHandle.CombineDependencies(after,pending));
            return pending;
        }

        internal JobHandle Cut126(Deform126Steel form,Deform126Cuts output,bool pane,bool lens,bool flap,JobHandle after,Bounds lensBox=default){
            deform129Cut=true;
            pending=new Deform126Cut{dent151Island=dent151Island,rest=rest,work=work,normals=normals,uv=flap?uv126:uv126.GetSubArray(0,0),triangles=triangles,visible=visible126,
                deform127Split=deform127Split,deform127Bounds=lensBox,
                form=form,frame=frame126,output=output,pane=pane,lens=lens,flap=flap}
                .Schedule(JobHandle.CombineDependencies(pending,after));
            return pending;
        }

        internal void Deform129Prepare(Mesh target){
            target.MarkDynamic();
            target.SetVertexBufferParams(rest.Length,tangents.Length>0?deform129Sport:deform129Street);
            target.SetIndexBufferParams(triangles.Length,IndexFormat.UInt32);
            target.SetVertexBufferData(uv126,0,0,uv126.Length,tangents.Length>0?3:2,Flags);
            Deform129Stock(target);
        }
        void Deform129Stock(Mesh target){
            target.SetVertexBufferData(rest,0,0,rest.Length,0,Flags);
            target.SetVertexBufferData(flat,0,0,flat.Length,1,Flags);
            if(stockTangents.Length>0)target.SetVertexBufferData(stockTangents,0,0,stockTangents.Length,2,Flags);
            // Dropping a broken lens submesh can truncate the underlying index buffer.
            if(target.subMeshCount>1&&coat126==triangles.Length){
                target.subMeshCount=1;
                target.SetIndexBufferParams(triangles.Length,IndexFormat.UInt32);
            }
            target.SetIndexBufferData(triangles,0,0,triangles.Length,Flags);
            Deform129Ranges(target,coat126,original);
        }
        void Deform129Ranges(Mesh target,int split,Bounds bounds){
            int count=triangles.Length;
            target.subMeshCount=split<count?2:1;
            target.SetSubMesh(0,new SubMeshDescriptor(0,split){vertexCount=rest.Length,bounds=bounds},Flags);
            if(split<count)target.SetSubMesh(1,new SubMeshDescriptor(split,count-split){vertexCount=rest.Length,bounds=bounds},Flags);
            target.bounds=bounds;
        }
        Bounds Deform129Box(){
            var b=original;
            if(boxes[0].moved>0)b.SetMinMax(boxes[0].lo,boxes[0].hi);
            return b;
        }
        internal void Deform129Reveal(Mesh target){
            pending.Complete();
            // A partial lead panel splits seams and dirties the same buffer again next frame.
            target.SetVertexBufferData(work,0,0,work.Length,0,Fix132Stream);
            target.bounds=Deform129Box();
        }

        internal bool Deform129Upload(Mesh target,ref int channel,ref int at){
            pending.Complete();
            if(channel<3){
                // A visible panel must never mix positions from two impacts.
                int n=channel==0?work.Length:math.min(Deform129Batch,work.Length-at);
                if(channel==2)target.SetVertexBufferData(tangents,at,at,n,2,Fix132Stream);
                else target.SetVertexBufferData(channel==0?work:normals,at,at,n,channel,Fix132Stream);
                at+=n;
                if(at==work.Length){at=0;channel++;}
                return false;
            }
            var box=Deform129Box();
            if(deform129Cut){
                int n=math.min(Deform129Batch*3,visible126.Length-at);
                target.SetIndexBufferData(visible126,at,at,n,Fix132Stream);
                at+=n;
                if(at<visible126.Length)return false;
                Deform129Ranges(target,Deform127Broken?deform127Split[0]:coat126,box);
            }else target.bounds=box;
            channel=at=0;
            return true;
        }

        internal void Reset(Mesh copy){
            pending.Complete();
            work.CopyFrom(rest);normals.CopyFrom(flat);
            deform129Cut=false;deform127Split[0]=triangles.Length;
            Deform129Stock(copy);
        }

        public void Dispose(){
            pending.Complete();
            Burst21.Free(ref rest); Burst21.Free(ref flat); Burst21.Free(ref work); Burst21.Free(ref normals);
            Burst21.Free(ref stockTangents); Burst21.Free(ref tangents); Burst21.Free(ref triangles);
            Burst21.Free(ref visible126);Burst21.Free(ref uv126);
            Burst21.Free(ref deform127Split);
            Burst21.Free(ref boxes); Burst21.Free(ref dent151Vertices);Burst21.Free(ref dent151Delta);Burst21.Free(ref dent151Island);
        }
    }
}
