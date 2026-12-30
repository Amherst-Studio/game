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
        struct Dent151Vertex {
            internal int weld,carrier,twin,first;
            internal float3 area,sample;
        }
        NativeArray<Dent151Vertex> dent151Vertices;
        NativeArray<float3> dent151Delta;
        NativeArray<int> dent152Outboard,dent151Island,dent152Neighbor,dent152Stamp,dent152Next;
        NativeArray<uint> dent152Active;
        struct Box { public float3 lo,hi; public float moved; internal int dent156Rejected; }

        NativeArray<Vector3> rest,flat,work,normals;
        NativeArray<Vector4> stockTangents,tangents;
        NativeArray<int> triangles,visible126;
        NativeArray<int> deform127Split;
        internal bool Deform127Broken=>deform127Split.IsCreated&&deform127Split[0]<triangles.Length;
        NativeArray<Vector2> uv126;
        readonly Matrix4x4 frame126;
        readonly int coat126;
        NativeArray<Box> boxes;
        readonly float3x3 fromBody;
        readonly Bounds original;
        JobHandle pending;
        bool deform129Cut;
        internal bool Deform129Tangents=>tangents.Length!=0;
#if AMHERST_TESTS
        internal int Dent156Rejected=>boxes[0].dent156Rejected;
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
            var basis=new float3x3((Vector3)toBody.GetColumn(0),(Vector3)toBody.GetColumn(1),(Vector3)toBody.GetColumn(2));
            fromBody=math.inverse(basis);
            int n=readable.vertexCount;
            try {
                rest=Buffer<Vector3>(n); flat=Buffer<Vector3>(n);
                work=Buffer<Vector3>(n); normals=Buffer<Vector3>(n);
                dent151Vertices=Buffer<Dent151Vertex>(n); dent151Delta=Buffer<float3>(n);
                boxes=Buffer<Box>(1);dent151Island=Buffer<int>(n);dent152Outboard=Buffer<int>(n);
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
                    dent152Neighbor=Buffer<int>(count);dent152Stamp=Buffer<int>(n);
                    dent152Next=Buffer<int>(count*2);dent152Active=Buffer<uint>(2*((count/3+31)/32));
                    deform127Split=Buffer<int>(1);deform127Split[0]=count;
                    uv126=Buffer<Vector2>(n);
                    if(data.HasVertexAttribute(VertexAttribute.TexCoord0))data.GetUVs(0,uv126);
                    else for(int i=0;i<n;i++)uv126[i]=default;
                    // Include CPU and GPU payloads of the readable copy. Shared stock is paid for once.
                    int stride=0;
                    for(int s=0;s<data.vertexBufferCount;s++)stride+=data.GetVertexBufferStride(s);
                    int copy=n*stride+count*4;
                    MeshBytes=120*n+32*nt+20*count+4*dent152Active.Length+32*boxes.Length+2*copy+4;
                }
                pending=new Dent151Bind{rest=rest,flat=flat,indices=triangles,neighbor=dent152Neighbor,next=dent152Next,vertices=dent151Vertices,island=dent151Island,outboard=dent152Outboard,frame=frame126}.Schedule();
            } catch {
                Dispose();
                throw;
            }
        }

        [BurstCompile]
        struct Dent151Bind : IJob {
            [ReadOnly] internal NativeArray<Vector3> rest,flat;
            [ReadOnly] internal NativeArray<int> indices;
            internal NativeArray<Dent151Vertex> vertices;
            internal NativeArray<int> island,neighbor,next,outboard;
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
                    vertices[i]=new Dent151Vertex{weld=root,carrier=root,twin=-1,first=-1,sample=frame.MultiplyPoint3x4(rest[i])};
                    island[i]=root;
                }
                map.Dispose();
                var edges=new NativeHashMap<int2,int>(indices.Length,Allocator.Temp);
                for(int i=0;i<indices.Length;i+=3){
                    int a=indices[i],b=indices[i+1],c=indices[i+2];
                    Link(ref edges,i,a,b,c);Link(ref edges,i+1,b,c,a);Link(ref edges,i+2,c,a,b);
                }
                edges.Dispose();
                for(int i=0;i<rest.Length;i++){
                    var v=vertices[i];v.carrier=Root(i);
                    if(i!=v.weld&&math.dot((float3)flat[i],(float3)flat[v.weld])>.9999f){
                        var w=vertices[v.weld];
                        if(w.twin<0){v.twin=v.weld;w.twin=i;vertices[v.weld]=w;}
                    }
                    vertices[i]=v;
                }
                // Link both faces to the opposite corners so a correction wakes the whole seam.
                for(int i=0;i<indices.Length;i++){
                    Attach(indices[i],2*i);
                    int other=neighbor[i];
                    if(other>=0)Attach(indices[other-other%3+(other+2)%3],2*i+1);
                }
                for(int i=0;i<rest.Length;i++)island[i]=vertices[i].weld;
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
                var lo=new NativeArray<float3>(rest.Length,Allocator.Temp);
                var hi=new NativeArray<float3>(rest.Length,Allocator.Temp);
                for(int i=0;i<rest.Length;i++){
                    lo[i]=hi[i]=vertices[i].sample;
                    outboard[i]=i;
                }
                for(int i=0;i<rest.Length;i++){
                    int root=island[i];
                    if(math.abs(vertices[i].sample.x)>math.abs(vertices[outboard[root]].sample.x))outboard[root]=i;
                    lo[root]=math.min(lo[root],vertices[i].sample);
                    hi[root]=math.max(hi[root],vertices[i].sample);
                }
                for(int i=0;i<rest.Length;i++){
                    int root=island[i];
                    outboard[i]=outboard[root];
                    var size=hi[root]-lo[root];
                    var v=vertices[i];
                    float3 middle=(hi[root]+lo[root])*.5f;
                    // Thin sections sample their centerline so opposite lips stay parallel.
                    if(math.cmax(size)<.19f)v.sample=middle;
                    else if(math.csum(size)-math.cmax(size)<.18f)
                        v.sample=math.select(middle,v.sample,size==math.cmax(size));
                    vertices[i]=v;
                    island[i]=math.cmax(size)>.56f?~face[root]:face[root];
                }
                lo.Dispose();hi.Dispose();
                largest.Dispose();face.Dispose();
            }
            void Attach(int i,int entry){
                int root=vertices[i].carrier;
                var v=vertices[root];next[entry]=v.first;v.first=entry;vertices[root]=v;
            }
            void Link(ref NativeHashMap<int2,int> edges,int slot,int a,int b,int c){
                int u=vertices[a].weld,v=vertices[b].weld;
                int2 key=new int2(math.min(u,v),math.max(u,v));
                neighbor[slot]=-1;
                float3 ab=rest[b]-rest[a],ac=rest[c]-rest[a];
                var n=math.cross(ab,ac);
                if(math.lengthsq(n)>0){
                    if(!edges.TryGetValue(key,out int other))edges.Add(key,slot);
                    else{
                        int t=other-other%3;
                        float3 x=rest[indices[t]],y=rest[indices[t+1]],z=rest[indices[t+2]];
                        float dot=math.dot(math.normalizesafe(n),math.normalizesafe(math.cross(y-x,z-x)));
                        if(dot>=-.17366f)neighbor[slot]=other;
                    }
                }
                // Wider welds can collapse an entire trim hinge onto one carrier.
                if(math.lengthsq(ab)<.002f*.002f)island[Root(v)]=Root(u);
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
            [ReadOnly] internal NativeArray<int> neighbor,next;
            internal NativeArray<uint> active;
            internal NativeArray<int> stamp;
            int pass;
            [WriteOnly] internal NativeArray<Box> boxes;
            internal float3x3 fromBody;
            internal float3 dent154Across,dent156Min,dent156Max;
            internal Deform126Steel form;

            int Carrier(int i)=>vertices[i].carrier;
            float3 Point(int i)=>(float3)rest[i]+delta[Carrier(i)];
            void Move(int i,float3 change){
                int v=Carrier(i);
                var shift=delta[v]+change;
                // Seam corrections must respect the same door stop as the initial bend.
                float across=math.dot(shift,dent154Across);
                shift+=fromBody.c0*(math.clamp(across,-.248f,.248f)-across);
                delta[v]=shift;
                if(stamp[v]==pass)return;
                stamp[v]=pass;
                for(int entry=vertices[v].first;entry>=0;entry=next[entry]){
                    int face=entry/6;
                    active[2*(face>>5)+(pass&1)]|=1u<<(face&31);
                }
            }
            bool Edge(int a,int b){
                if(Carrier(a)==Carrier(b))return false;
                float length2=math.lengthsq((float3)(rest[b]-rest[a]));
                var edge=Point(b)-Point(a);
                float sq=math.lengthsq(edge);
                if(sq<=1.147f*1.147f*length2)return false;
                var correction=edge*(.5f-.5625f*math.sqrt(length2/sq));
                Move(a,correction);Move(b,-correction);
                return true;
            }
            // Correct only collapsed, reversed or inflated faces. Shortening alone is free.
            bool Face(int a,int b,int c){
                if(Carrier(a)==Carrier(b)&&Carrier(a)==Carrier(c))return false;
                float3 ab=rest[b]-rest[a],ac=rest[c]-rest[a];
                var n=math.cross(ab,ac);
                float sq=math.lengthsq(n);
                if(sq==0)return false;
                var m=math.cross(Point(b)-Point(a),Point(c)-Point(a));
                float area=math.lengthsq(m);
                if(area>=.082f*sq&&area<=14*sq&&math.dot(n,m)>=-.16f*math.sqrt(area*sq))return false;
                bool large=area>14*sq;
                float3 dir=large?m*math.rsqrt(area):n*math.rsqrt(sq);
                var gb=math.cross(Point(c)-Point(a),dir);
                var gc=math.cross(dir,Point(b)-Point(a));
                Project(a,b,c,c,-gb-gc,gb,gc,default,(large?3f:.46f)*math.sqrt(sq)-math.dot(m,dir));
                return true;
            }
            // Add gradients before normalizing when two corners ride the same strip.
            void Project(int a,int b,int c,int d,float3 ga,float3 gb,float3 gc,float3 gd,float error){
                int u=Carrier(a),v=Carrier(b),w=Carrier(c),x=Carrier(d);
                if(u==v){ga+=gb;gb=0;}
                if(w==u){ga+=gc;gc=0;}else if(w==v){gb+=gc;gc=0;}
                if(x==u){ga+=gd;gd=0;}else if(x==v){gb+=gd;gd=0;}else if(x==w){gc+=gd;gd=0;}
                float den=math.lengthsq(ga)+math.lengthsq(gb)+math.lengthsq(gc)+math.lengthsq(gd);
                if(den<=1e-24f)return;
                // Nearly canceling gradients leave no leverage. Limit each correction to 2 mm.
                float limit=.002f*math.rsqrt(den);
                float step=math.clamp(error/den,-limit,limit);
                Move(a,ga*step);Move(b,gb*step);Move(c,gc*step);Move(d,gd*step);
            }
            bool Seam(int slot,int a,int b,int c){
                int other=neighbor[slot];
                if(other<0)return false;
                int d=indices[other-other%3+(other+2)%3];
                if(Carrier(a)==Carrier(b)&&Carrier(a)==Carrier(c)&&Carrier(a)==Carrier(d))return false;
                float3 axis=Point(b)-Point(a);
                float3 n=math.cross(axis,Point(c)-Point(a)),m=math.cross(axis,Point(d)-Point(a));
                float sign=vertices[indices[other]].weld==vertices[a].weld?1:-1;
                float an=math.length(n),am=math.length(m);
                if(an<1e-12f||am<1e-12f||math.lengthsq(axis)<1e-14f||math.dot(n,m)*sign>=-.16f*an*am)return false;
                n/=an;m*=sign/am;
                float dir=math.dot(math.cross(axis,n),m)>0?-1:1;
                float len=math.length(axis);
                var gc=n*(-dir*len/an);var gd=m*(dir*sign*len/am);
                float tc=math.dot(Point(c)-Point(a),axis)/math.lengthsq(axis);
                float td=math.dot(Point(d)-Point(a),axis)/math.lengthsq(axis);
                var gb=-tc*gc-td*gd;
                Project(a,b,c,d,-gb-(gc+gd),gb,gc,gd,math.acos(math.clamp(math.dot(n,m),-1,1))-1.68f);
                return true;
            }
            // Revisit only faces affected by the previous sweep.
            bool Constrain(){
                bool changed=false;
                for(int block=0;block<active.Length/2;block++){
                    int read=2*block+1-(pass&1);
                    uint bits=active[read];
                    if(bits==0)continue;
                    active[read]=0;
                    while(bits!=0){
                        int i=(block*32+math.tzcnt(bits))*3;
                        bits&=bits-1;
                        if(i>=indices.Length)break;
                        int a=indices[i],b=indices[i+1],c=indices[i+2];
                        changed|=Edge(a,b);
                        changed|=Edge(a,c);
                        changed|=Edge(b,c);
                        changed|=Face(a,b,c);
                        changed|=Seam(i,a,b,c);
                        changed|=Seam(i+1,b,c,a);
                        changed|=Seam(i+2,c,a,b);
                    }
                }
                return changed;
            }
            public void Execute(){
                form.Deform129Finish(result[0]);
                float moved=0;
                for(int i=0;i<rest.Length;i++){
                    stamp[i]=0;
                    if(vertices[i].carrier!=i)continue;
                    var p=vertices[i].sample;
                    var d=math.mul(fromBody,(float3)form.Dent152Shift(p));
                    delta[i]=d;
                    moved=math.max(moved,math.lengthsq(d));
                }
                if(moved==0){
                    work.CopyFrom(rest);normals.CopyFrom(flat);
                    if(tangents.Length>0)tangents.CopyFrom(stockTangents);
                    boxes[0]=new Box();
                    return;
                }
                for(int i=0;i<active.Length;i++)active[i]=(i&1)==0?uint.MaxValue:0;
                for(pass=1;pass<=192;pass++)if(!Constrain())break;
                int rejected=0;
                float3 lo=new float3(float.MaxValue),hi=-lo;
                for(int i=0;i<rest.Length;i++){
                    var p=(float3)rest[i]+delta[vertices[i].carrier];
                    // The early reveal and sliced upload share this final stream.
                    if(!math.all(math.isfinite(p)&(p>=dent156Min)&(p<=dent156Max))){
                        p=rest[i];
                        rejected++;
                    }
                    work[i]=p;lo=math.min(lo,p);hi=math.max(hi,p);
                    normals[i]=default;
                }
                boxes[0]=new Box{lo=lo,hi=hi,moved=moved,dent156Rejected=rejected};
                for(int i=0;i<indices.Length;i+=3){
                    int a=indices[i],b=indices[i+1],c=indices[i+2];
                    Vector3 area=math.cross((float3)(work[b]-work[a]),(float3)(work[c]-work[a]));
                    normals[a]+=area;normals[b]+=area;normals[c]+=area;
                }
                for(int i=0;i<rest.Length;i++){
                    int j=vertices[i].twin;
                    if(j<=i)continue;
                    float3 a=normals[i],b=normals[j];
                    if(math.dot(a,b)>.766f*math.sqrt(math.lengthsq(a)*math.lengthsq(b))){
                        var combined=vertices[i].area+vertices[j].area;
                        Rotate(i,combined,a+b);Rotate(j,combined,a+b);
                    }else{
                        Rotate(i,vertices[i].area,a);Rotate(j,vertices[j].area,b);
                    }
                }
                for(int i=0;i<rest.Length;i++)
                    if(vertices[i].twin<0)Rotate(i,vertices[i].area,normals[i]);
            }
            void Rotate(int i,float3 area,float3 bent){
                float3 n=flat[i];
                var before=math.normalizesafe(area,n);
                var after=math.normalizesafe(bent,before);
                // Keep the stamped finish on the broad walls of the dent.
                var p=vertices[i].sample;
                bool left=p.x<0;
                float load=left?form.bend.left:form.bend.right;
                if(load>.04f&&math.abs(p.x)>form.width*.68f&&p.y<form.height*.73f){
                    float center=left?form.bend.doorL126.z:form.bend.doorR126.z;
                    float distance=math.abs(p.z-center);
                    float crease=math.abs(distance-.092f);
                    float fade=math.smoothstep(.02f,.13f,crease)*(1-math.smoothstep(.58f,.95f,distance));
                    after=math.normalizesafe(math.lerp(after,before,.58f*fade),before);
                }
                var q=math.normalizesafe(new quaternion(new float4(math.cross(before,after),1+math.dot(before,after))));
                normals[i]=math.rotate(q,n);
                if(tangents.Length==0)return;
                float4 t=stockTangents[i];
                tangents[i]=new float4(math.rotate(q,t.xyz),t.w);
            }
        }

        internal JobHandle Schedule(in Deform124Solver solver,Deform126Steel steel,JobHandle after=default){
            deform129Cut=false;
            pending=new Dent151Bend{
                vertices=dent151Vertices,delta=dent151Delta,indices=triangles,rest=rest,flat=flat,
                stockTangents=stockTangents,result=solver.result,work=work,normals=normals,tangents=tangents,
                dent156Min=(float3)original.min-.6f,dent156Max=(float3)original.max+.6f,
                dent154Across=new float3(frame126.m00,frame126.m01,frame126.m02),
                boxes=boxes,fromBody=fromBody,neighbor=dent152Neighbor,stamp=dent152Stamp,next=dent152Next,active=dent152Active,form=steel
            }.Schedule(JobHandle.CombineDependencies(after,pending));
            return pending;
        }

        internal JobHandle Cut126(Deform126Steel form,Deform126Cuts output,bool pane,bool lens,bool flap,JobHandle after,Bounds lensBox=default,bool paint=false){
            deform129Cut=true;
            pending=new Deform126Cut{dent152Outboard=dent152Outboard,dent151Island=dent151Island,rest=rest,work=work,normals=normals,uv=flap?uv126:uv126.GetSubArray(0,0),triangles=triangles,visible=visible126,
                dent154PaintEnd=paint||coat126<triangles.Length?coat126:0,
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

        internal bool Deform129Upload(Mesh target,bool hidden,ref int channel,ref int at){
            pending.Complete();
            // Hidden copies already contain stock streams. Cuts can still change their indices.
            if(hidden&&channel==0&&boxes[0].moved==0)channel=3;
            if(channel<3){
                // Only visible panels need an atomic position update.
                int n=channel==0&&!hidden?work.Length:math.min(Deform129Batch,work.Length-at);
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
            Burst21.Free(ref boxes); Burst21.Free(ref dent151Vertices);Burst21.Free(ref dent151Delta);Burst21.Free(ref dent151Island);Burst21.Free(ref dent152Outboard);
            Burst21.Free(ref dent152Neighbor);Burst21.Free(ref dent152Stamp);
            Burst21.Free(ref dent152Next);Burst21.Free(ref dent152Active);
        }
    }
}
