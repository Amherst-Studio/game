using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        sealed partial class Plants18 {
            // Meshes contain the ordered prefix their patch can draw at its current distance. The
            // shader can thin that prefix continuously, so a small movement never rebuilds a mesh.
            const int PendingMeshes=6, CachedFrames=24;
            const int VerticesPerFrame=150000;
            static readonly VertexAttributeDescriptor[] patchLayout={
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord3,VertexAttributeFormat.Float32,3)
            };
            [StructLayout(LayoutKind.Sequential)]
            struct PatchVertex {
                internal Vector3 position,normal;
                internal Color32 color;
                internal Vector4 uv0,uv1,uv2;
                internal Vector3 root;
            }
            struct Prototype {
                internal NativeArray<PatchVertex> vertices;
                internal NativeArray<int> indices;
                internal Prototype(Mesh source){
                    var positions=source.vertices;
                    var normals=source.normals;
                    var colors=source.colors32;
                    var uv0=source.uv;
                    var uv1=source.uv2;
                    var uv2=source.uv3;
                    var faces=source.GetIndices(0);
                    vertices=new NativeArray<PatchVertex>(positions.Length,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
                    try{indices=new NativeArray<int>(faces,Allocator.Persistent);}
                    catch{vertices.Dispose();throw;}
                    for(int i=0;i<positions.Length;i++){
                        var uv=uv0.Length>i?uv0[i]:default;
                        var foot=uv1.Length>i?uv1[i]:default;
                        var width=uv2.Length>i?uv2[i]:default;
                        vertices[i]=new PatchVertex{
                            position=positions[i],normal=normals.Length>i?normals[i]:Vector3.up,
                            color=colors.Length>i?colors[i]:new Color32(255,255,255,255),
                            uv0=new Vector4(uv.x,uv.y,0,0),uv1=new Vector4(foot.x,foot.y,0,0),uv2=new Vector4(width.x,width.y,0,0)
                        };
                    }
                }
                internal void Dispose(){
                    if(vertices.IsCreated)vertices.Dispose();
                    if(indices.IsCreated)indices.Dispose();
                }
            }
            [BurstCompile]
            struct CopyTufts : IJobFor {
                [ReadOnly] internal NativeArray<PatchVertex> shape;
                [ReadOnly] internal NativeArray<int> triangles;
                [ReadOnly] internal NativeArray<Tuft18> roots;
                [WriteOnly,NativeDisableParallelForRestriction] internal NativeArray<PatchVertex> vertices;
                // Both buffers have one MeshData safety handle. The index range is disjoint per tuft,
                // and the owner completes this job before reading or disposing either buffer.
                [WriteOnly,NativeDisableContainerSafetyRestriction] internal NativeArray<int> indices;
                public void Execute(int rank){
                    var tuft=roots[rank];
                    int baseVertex=rank*shape.Length;
                    for(int i=0;i<shape.Length;i++){
                        var point=shape[i];
                        point.uv0.z=rank;point.uv0.w=tuft.own;
                        point.uv1.z=tuft.slopeX;point.uv1.w=tuft.slopeZ;
                        point.uv2.z=tuft.turn;point.uv2.w=tuft.high;
                        point.root=tuft.at;
                        vertices[baseVertex+i]=point;
                    }
                    int baseIndex=rank*triangles.Length;
                    for(int i=0;i<triangles.Length;i++)indices[baseIndex+i]=baseVertex+triangles[i];
                }
            }
            sealed class PatchView {
                internal Patch owner;
                internal int slot,last,capacity;
                internal Mesh mesh;
                internal MeshFilter filter;
                internal MeshRenderer renderer;
                internal MeshBuild pending;
            }
            sealed class MeshBuild {
                internal PatchView view;
                internal Mesh.MeshDataArray data;
                internal NativeArray<Tuft18> roots;
                internal JobHandle job;
                internal int capacity,vertices,indices;
                internal Bounds bounds;
            }
            readonly List<PatchView> views=new List<PatchView>();
            readonly Stack<PatchView> freeViews=new Stack<PatchView>();
            readonly List<MeshBuild> meshBuilds=new List<MeshBuild>(PendingMeshes);
            readonly Prototype[] prototypes;
            GameObject renderRoot;
            int surfaceFrame,scheduledVertices;

            void BeginSurfaces(){
                surfaceFrame++;
                scheduledVertices=0;
                if(renderRoot)renderRoot.SetActive(true);
                int uploadedVertices=0;
                for(int i=0;i<meshBuilds.Count;){
                    var build=meshBuilds[i];
                    bool used=build.view.pending==build;
                    if(!build.job.IsCompleted||used&&uploadedVertices>0&&uploadedVertices+build.vertices>VerticesPerFrame){i++;continue;}
                    meshBuilds.RemoveAt(i);
                    build.job.Complete();
                    build.roots.Dispose();
                    if(!used){build.data.Dispose();continue;}
                    var view=build.view;
                    view.pending=null;
                    var mesh=new Mesh{name=name+" patch"};
                    bool applied=false;
                    try{
                        var data=build.data[0];
                        data.subMeshCount=1;
                        const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
                        data.SetSubMesh(0,new SubMeshDescriptor(0,build.indices){bounds=build.bounds,vertexCount=build.vertices},flags);
                        Mesh.ApplyAndDisposeWritableMeshData(build.data,mesh,flags);
                        applied=true;
                        mesh.bounds=build.bounds;
                        mesh.UploadMeshData(true);
                        EnsureRenderer(view);
                        view.renderer.transform.position=view.owner.bounds.center;
                        view.filter.sharedMesh=mesh;
                    }catch{
                        if(!applied)build.data.Dispose();
                        Destroy(mesh);
                        throw;
                    }
                    if(view.mesh)Destroy(view.mesh);
                    view.mesh=mesh;view.capacity=build.capacity;
                    uploadedVertices+=build.vertices;
                }
            }
            void EnsureRenderer(PatchView view){
                if(view.renderer)return;
                if(!renderRoot){
                    renderRoot=new GameObject(name+" patches");
                    renderRoot.transform.SetParent(town.transform,true);
                }
                var go=new GameObject(name+" mesh");
                go.transform.SetParent(renderRoot.transform,false);
                view.filter=go.AddComponent<MeshFilter>();
                view.renderer=go.AddComponent<MeshRenderer>();
                view.renderer.enabled=false;
                view.renderer.sharedMaterial=material;
                view.renderer.renderingLayerMask=1u<<6;
                view.renderer.shadowCastingMode=ShadowCastingMode.Off;
                view.renderer.receiveShadows=true;
                view.renderer.lightProbeUsage=LightProbeUsage.Off;
                view.renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                view.renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            }
            PatchView OpenView(Patch patch,int id){
                var view=patch.views[id];
                if(view!=null)return view;
                view=freeViews.Count>0?freeViews.Pop():new PatchView();
                view.owner=patch;view.slot=id;
                patch.views[id]=view;
                views.Add(view);
                return view;
            }
            int Surface(Patch patch,int id,int requested,int all,bool schedule=true){
                var view=schedule?OpenView(patch,id):patch.views[id];
                if(view==null)return 0;
                if(schedule&&view.pending==null){
                    // Grow by at most a quarter ahead, then shed memory when this prefix is more than twice what is needed.
                    int group=Mathf.Max(4,Mathf.NextPowerOfTwo(requested)/8);
                    int capacity=Mathf.Min(all,(requested+group-1)/group*group);
                    if(view.capacity<requested||view.capacity>capacity*2)ScheduleMesh(view,capacity);
                }
                view.last=surfaceFrame;
                if(!view.mesh)return 0;
                view.renderer.SetPropertyBlock(patch.props);
                if(!view.renderer.enabled)view.renderer.enabled=true;
                return Mathf.Min(requested,view.capacity);
            }
            void ScheduleMesh(PatchView view,int capacity){
                var shape=prototypes[view.slot];
                int vertices=capacity*shape.vertices.Length;
                if(meshBuilds.Count>=PendingMeshes||scheduledVertices>0&&scheduledVertices+vertices>VerticesPerFrame)return;
                var build=new MeshBuild{view=view,capacity=capacity,vertices=vertices,indices=capacity*shape.indices.Length,bounds=new Bounds(Vector3.zero,view.owner.bounds.size)};
                build.data=Mesh.AllocateWritableMeshData(1);
                try{
                    build.roots=new NativeArray<Tuft18>(capacity,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
                    NativeArray<Tuft18>.Copy(view.owner.roots,view.owner.first[view.slot/2],build.roots,0,capacity);
                    var data=build.data[0];
                    data.SetVertexBufferParams(vertices,patchLayout);
                    data.SetIndexBufferParams(build.indices,IndexFormat.UInt32);
                    build.job=new CopyTufts{shape=shape.vertices,triangles=shape.indices,roots=build.roots,
                        vertices=data.GetVertexData<PatchVertex>(),indices=data.GetIndexData<int>()}.ScheduleParallel(capacity,16,default);
                }catch{
                    if(build.roots.IsCreated)build.roots.Dispose();
                    build.data.Dispose();
                    throw;
                }
                view.pending=build;
                meshBuilds.Add(build);
                scheduledVertices+=vertices;
            }
            void EndSurfaces(){
                for(int i=views.Count-1;i>=0;i--){
                    var view=views[i];
                    if(view.owner!=null&&view.last==surfaceFrame)continue;
                    if(view.renderer)view.renderer.enabled=false;
                    if(view.owner!=null&&surfaceFrame-view.last<CachedFrames)continue;
                    ForgetView(view);
                    views[i]=views[views.Count-1];
                    views.RemoveAt(views.Count-1);
                    freeViews.Push(view);
                }
                if(scheduledVertices>0)JobHandle.ScheduleBatchedJobs();
            }
            void ForgetView(PatchView view){
                if(view.owner!=null)view.owner.views[view.slot]=null;
                view.owner=null;
                view.pending=null;
                view.capacity=0;
                if(view.filter){
                    view.renderer.enabled=false;
                    view.renderer.SetPropertyBlock(null);
                    view.filter.sharedMesh=null;
                }
                if(view.mesh)Destroy(view.mesh);
                view.mesh=null;
            }
            internal void Hide(){if(renderRoot)renderRoot.SetActive(false);}
            void ReleaseSurfaces(){
                Hide();
                foreach(var build in meshBuilds){
                    build.job.Complete();
                    build.roots.Dispose();
                    build.data.Dispose();
                }
                meshBuilds.Clear();
                foreach(var shape in prototypes)shape.Dispose();
                if(renderRoot)Destroy(renderRoot);
            }
        }
    }
}
