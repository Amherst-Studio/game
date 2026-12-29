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
        const MeshUpdateFlags Flags=MeshUpdateFlags.DontRecalculateBounds;
        struct Weight { public int cell; public float3 t; }
        struct Box { public float3 lo,hi; }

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

        internal NativeArray<Vector3> Rest=>rest;
        internal NativeArray<Vector3> Flat=>flat;
        internal NativeArray<Vector3> Work=>work;
        internal NativeArray<Vector3> Normals=>normals;
        internal NativeArray<int> Triangles=>triangles;
        internal int MeshBytes { get; private set; }
        internal NativeArray<int> Shown126=>visible126.IsCreated?visible126:triangles;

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
                    // Include CPU and GPU payloads of the readable copy. Shared stock is paid for once.
                    int stride=0;
                    for(int s=0;s<data.vertexBufferCount;s++)stride+=data.GetVertexBufferStride(s);
                    int copy=n*stride+count*(data.indexFormat==IndexFormat.UInt16?2:4);
                    MeshBytes=64*n+32*nt+4*count+24*boxes.Length+2*copy;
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

            public void Execute(int batch){
                int start=batch*Batch,end=math.min(start+Batch,rest.Length);
                float3 lo=new float3(float.MaxValue),hi=-lo;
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
                    steel126.Fold(math.mul(toBody,(float3)rest[i])+origin126,ref shift,ref sx,ref sy,ref sz);
                    float3 p=(float3)rest[i]+math.mul(fromBody,(float3)shift);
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
                boxes[batch]=new Box{lo=lo,hi=hi};
            }
        }

        internal JobHandle Schedule(NativeArray<Vector3> displacement,Deform126Steel steel){
            var job=new Bend {
                weights=weights,rest=rest,flat=flat,stockTangents=stockTangents,nodes=displacement,
                work=work,normals=normals,tangents=tangents,boxes=boxes,toBody=toBody,fromBody=fromBody,scale=scale,
                origin126=(Vector3)frame126.GetColumn(3),steel126=steel
            };
            pending=job.ScheduleParallel(boxes.Length,1,pending);
            return pending;
        }

        internal JobHandle Cut126(Mesh mesh,Deform126Steel form,Deform126Cuts output,bool pane,bool lens,bool paint,bool flap,JobHandle after,Bounds lensBox=default){
            if(!visible126.IsCreated){
                visible126=Buffer<int>(triangles.Length);
                deform127Split=Buffer<int>(1);
                using var snapshot=Mesh.AcquireReadOnlyMeshData(mesh);
                var data=snapshot[0];
                uv126=Buffer<Vector2>(flap&&data.HasVertexAttribute(VertexAttribute.TexCoord0)?rest.Length:0);
                if(uv126.Length!=0)data.GetUVs(0,uv126);
                MeshBytes+=4*visible126.Length+8*uv126.Length+4;
            }
            pending=new Deform126Cut{rest=rest,work=work,normals=normals,uv=uv126,triangles=triangles,visible=visible126,
                deform127Split=deform127Split,deform127Bounds=lensBox,
                form=form,frame=frame126,output=output,pane=pane,lens=lens,flap=flap,coat=paint?coat126:0}
                .Schedule(JobHandle.CombineDependencies(pending,after));
            return pending;
        }

        internal void Indices126(Mesh target,bool stock){
            if(!visible126.IsCreated)return;
            var src=stock?triangles:visible126;
            int split=!stock&&Deform127Broken?deform127Split[0]:coat126;
            if(split<src.Length)target.subMeshCount=2;
            target.SetIndices(src,0,split,MeshTopology.Triangles,0,false);
            if(split<src.Length)target.SetIndices(src,split,src.Length-split,MeshTopology.Triangles,1,false);
        }

        internal bool Deform127Upload(Mesh target,ref int channel){
            pending.Complete();
            // Let the queue check its clock between large attribute copies.
            if(channel==0){target.SetVertices(work,0,work.Length,Flags);channel=1;return false;}
            if(channel==1){target.SetNormals(normals,0,normals.Length,Flags);channel=2;return false;}
            if(channel==2&&tangents.Length>0){target.SetTangents(tangents,0,tangents.Length,Flags);channel=3;return false;}
            channel=0;
            var bounds=original;
            if(boxes.Length>0){
                var box=boxes[0];
                for(int i=1;i<boxes.Length;i++){
                    var other=boxes[i];
                    box.lo=math.min(box.lo,other.lo); box.hi=math.max(box.hi,other.hi);
                }
                bounds.SetMinMax(box.lo,box.hi);
            }
            target.bounds=bounds;
            Indices126(target,false);
            return true;
        }

        void Write(Mesh target,Bounds bounds){
            target.SetVertices(work,0,work.Length,Flags);
            target.SetNormals(normals,0,normals.Length,Flags);
            if(tangents.Length>0)target.SetTangents(tangents,0,tangents.Length,Flags);
            target.bounds=bounds;
        }

        internal void RestoreTangents(Mesh target){
            if(stockTangents.Length>0)target.SetTangents(stockTangents,0,stockTangents.Length,Flags);
        }

        internal void Reset(Mesh copy){
            pending.Complete();
            work.CopyFrom(rest); normals.CopyFrom(flat);
            if(visible126.IsCreated){visible126.CopyFrom(triangles);deform127Split[0]=triangles.Length;}
            if(tangents.Length>0)tangents.CopyFrom(stockTangents);
            Write(copy,original);
            Indices126(copy,true);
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
