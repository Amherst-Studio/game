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
        const int Batch=512;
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
        struct Weight { public int cell; public float3 t; }
        struct Box { public float3 lo,hi; public float moved; }

        NativeArray<Vector3> rest,flat,work,normals;
        NativeArray<Vector4> stockTangents,tangents;
        NativeArray<int> triangles,visible126;
        NativeArray<int> deform127Split;
        internal bool Deform127Broken=>deform127Split.IsCreated&&deform127Split[0]<triangles.Length;
        NativeArray<Vector2> uv126;
        readonly Matrix4x4 frame126;
        readonly int coat126;
        NativeArray<Weight> weights;
        NativeArray<Box> boxes;
        readonly float3x3 toBody,fromBody;
        readonly float3 scale;
        readonly Bounds original;
        JobHandle pending;
        bool deform129Cut;
        internal bool Deform129Tangents=>tangents.Length!=0;
#if AMHERST_TESTS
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
            scale=new float3(4,3,8)/math.max((float3)cage.size,.001f);
            int n=readable.vertexCount;
            try {
                rest=Buffer<Vector3>(n); flat=Buffer<Vector3>(n);
                work=Buffer<Vector3>(n); normals=Buffer<Vector3>(n);
                weights=Buffer<Weight>(n); boxes=Buffer<Box>((n+Batch-1)/Batch);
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
                    MeshBytes=72*n+32*nt+8*count+28*boxes.Length+2*copy+4;
                }
                pending=new Bind {
                    rest=rest,weights=weights,frame=this.toBody,offset=(float3)(Vector3)toBody.GetColumn(3)-(float3)cage.min,scale=scale
                }.ScheduleParallel(n,Batch,default);
            } catch {
                Dispose();
                throw;
            }
        }

        internal static int Cars128Cell(float3 grid,out int cell,out float3 t){
            float3 p=math.clamp(grid,0,new float3(4,3,8));
            int3 a=math.min((int3)p,new int3(3,2,7));
            cell=a.x+5*a.y+20*a.z;
            t=p-a;
            return math.bitmask(new bool4(grid!=p,false));
        }

        [BurstCompile]
        struct Bind : IJobFor
        {
            [ReadOnly] public NativeArray<Vector3> rest;
            [WriteOnly] public NativeArray<Weight> weights;
            public float3x3 frame;
            public float3 offset,scale;
            public void Execute(int i){
                float3 grid=(math.mul(frame,(float3)rest[i])+offset)*scale;
                int clipped=Cars128Cell(grid,out int cell,out var t);
                weights[i]=new Weight{cell=cell+(clipped<<8),t=t};
            }
        }

        [BurstCompile]
        struct Bend : IJobFor
        {
            [ReadOnly] public NativeArray<Weight> weights;
            [ReadOnly] public NativeArray<Vector3> rest,flat,nodes;
            [ReadOnly] public NativeArray<Vector4> stockTangents;
            // A batch owns one contiguous run of vertices and one bounds record.
            [WriteOnly,NativeDisableParallelForRestriction] public NativeArray<Vector3> work,normals;
            [WriteOnly,NativeDisableParallelForRestriction] public NativeArray<Vector4> tangents;
            [WriteOnly] public NativeArray<Box> boxes;
            public float3x3 toBody,fromBody;
            public float3 scale,origin126;
            public Deform126Steel steel126;
            [ReadOnly] public NativeArray<Deform124Solver.Result> deform129Result;

            public void Execute(int batch){
                int start=batch*Batch,end=math.min(start+Batch,rest.Length);
                float3 lo=new float3(float.MaxValue),hi=-lo;
                var form=steel126;
                form.Deform129Finish(deform129Result[0]);
                float moved=0;
                for(int i=start;i<end;i++){
                    var w=weights[i]; int k=w.cell&255; var t=w.t;
                    float3 a=nodes[k],b=nodes[k+5],c=nodes[k+20],d=nodes[k+25];
                    float3 ax=(float3)nodes[k+1]-a,bx=(float3)nodes[k+6]-b;
                    float3 cx=(float3)nodes[k+21]-c,dx=(float3)nodes[k+26]-d;
                    a+=ax*t.x; b+=bx*t.x; c+=cx*t.x; d+=dx*t.x;
                    float3 rear=math.lerp(a,b,t.y),front=math.lerp(c,d,t.y);
                    // Differentiate the same eight weights. The cofactor transforms the
                    // authored normal without rounding hard edges or splitting UV seams.
                    var rate=math.select(scale,0f,((w.cell>>8)&new int3(1,2,4))!=0);
                    float3 gx=math.lerp(math.lerp(ax,bx,t.y),math.lerp(cx,dx,t.y),t.z)*rate.x;
                    float3 gy=math.lerp(b-a,d-c,t.z)*rate.y,gz=(front-rear)*rate.z;
                    Vector3 shift=math.lerp(rear,front,t.z),sx=gx,sy=gy,sz=gz;
                    form.Fold(math.mul(toBody,(float3)rest[i])+origin126,ref shift,ref sx,ref sy,ref sz);
                    float3 p=(float3)rest[i]+math.mul(fromBody,(float3)shift);
#if AMHERST_TESTS
                    moved=math.max(moved,math.lengthsq(p-(float3)rest[i]));
#endif
                    work[i]=p; lo=math.min(lo,p); hi=math.max(hi,p);
                    var j=float3x3.identity+math.mul(fromBody,math.mul(new float3x3(sx,sy,sz),toBody));
                    float3 source=flat[i];
                    var cofactor=new float3x3(math.cross(j.c1,j.c2),math.cross(j.c2,j.c0),math.cross(j.c0,j.c1));
                    var normal=math.normalizesafe(math.mul(cofactor,source),source);
                    normals[i]=normal;
                    if(stockTangents.Length==0)continue;
                    float4 original=stockTangents[i];
                    var along=math.mul(j,original.xyz);
                    tangents[i]=new float4(math.normalizesafe(along-normal*math.dot(normal,along),original.xyz),original.w);
                }
                boxes[batch]=new Box{lo=lo,hi=hi,moved=moved};
            }
        }

        [BurstCompile]
        struct Deform129Bounds : IJob {
            internal NativeArray<Box> boxes;
            public void Execute(){
                if(boxes.Length==0)return;
                var b=boxes[0];
                for(int i=1;i<boxes.Length;i++){
                    var other=boxes[i];
                    b.lo=math.min(b.lo,other.lo);b.hi=math.max(b.hi,other.hi);
                    b.moved=math.max(b.moved,other.moved);
                }
                boxes[0]=b;
            }
        }

        internal JobHandle Schedule(in Deform124Solver solver,Deform126Steel steel,JobHandle after=default){
            deform129Cut=false;
            var job=new Bend {
                weights=weights,rest=rest,flat=flat,stockTangents=stockTangents,nodes=solver.offsets,deform129Result=solver.result,
                work=work,normals=normals,tangents=tangents,boxes=boxes,toBody=toBody,fromBody=fromBody,scale=scale,
                origin126=(Vector3)frame126.GetColumn(3),steel126=steel
            };
            var bent=job.ScheduleParallel(boxes.Length,1,JobHandle.CombineDependencies(after,pending));
            pending=new Deform129Bounds{boxes=boxes}.Schedule(bent);
            return pending;
        }

        internal JobHandle Cut126(Deform126Steel form,Deform126Cuts output,bool pane,bool lens,bool paint,bool flap,JobHandle after,Bounds lensBox=default){
            deform129Cut=true;
            pending=new Deform126Cut{rest=rest,work=work,normals=normals,uv=flap?uv126:uv126.GetSubArray(0,0),triangles=triangles,visible=visible126,
                deform127Split=deform127Split,deform127Bounds=lensBox,
                form=form,frame=frame126,output=output,pane=pane,lens=lens,flap=flap,coat=paint?coat126:0}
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
            if(boxes.Length!=0)b.SetMinMax(boxes[0].lo,boxes[0].hi);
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
                int n=math.min(Deform129Batch,work.Length-at);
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
            Burst21.Free(ref boxes); Burst21.Free(ref weights);
        }
    }
}
