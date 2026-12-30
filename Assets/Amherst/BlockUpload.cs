using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Each decoded street triangle has three private vertices. Calculate
        // draw ranges and exact culling bounds while the reader owns them.
        // Unity objects are only touched by Publish, on the main thread.
        internal sealed class BlockUpload {
            static readonly VertexAttributeDescriptor[] layout={
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3,0),
                new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3,1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2,2)
            };
            const MeshUpdateFlags Flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
            readonly SubMeshDescriptor[] ranges=new SubMeshDescriptor[32];
            Vector3[] point,normal;Vector2[] place;
            // Puts the points in the order they are drawn in, material by material. Unity's bounced light copies, for each
            // material, the points from the first to the last one it uses: scattered ones were stored once per material.
            void Sort(SurfaceBuffers b,int n){
                if(point==null||point.Length<n){int room=b.vertices.Length;point=new Vector3[room];normal=new Vector3[room];place=new Vector2[room];}
                int at=0;
                for(int k=0;k<b.groupCount;k++){
                    var indices=b.groups[k];
                    for(int j=0;j<indices.Count;j++){
                        int i=indices[j];
                        if((uint)i>=(uint)n||at>=n)throw new InvalidOperationException("Street vertex out of range");
                        point[at]=b.vertices[i];normal[at]=b.normals[i];place[at]=b.uv[i];indices[j]=at++;
                    }
                }
                if(at!=n-b.cut)throw new InvalidOperationException("Incomplete street mesh");
                b.vertexCount=n=at;b.cut=0;
                Array.Copy(point,b.vertices,n);Array.Copy(normal,b.normals,n);Array.Copy(place,b.uv,n);
            }
            int[] large;
            ushort[] small;
            Bounds bounds;
            public void Warm(int capacity){
                large=new int[capacity];
                // Sort needs another 32 bytes per vertex on the first downtown read.
                if(!Valley.Headless){point=new Vector3[capacity];normal=new Vector3[capacity];place=new Vector2[capacity];}
            }
            public void Collect(SurfaceBuffers b){
                int n=b.vertexCount;
                Sort(b,n);n=b.vertexCount;
                bool wide=n>ushort.MaxValue;
                if(wide){
                    if(large==null||large.Length<n)large=new int[b.vertices.Length];
                }else if(small==null||small.Length<n)small=new ushort[b.vertices.Length];
                int at=0;
                Vector3 low=Vector3.positiveInfinity,high=Vector3.negativeInfinity;
                for(int k=0;k<b.groupCount;k++){
                    var indices=b.groups[k];
                    var range=new SubMeshDescriptor(at,indices.Count,MeshTopology.Triangles);
                    if(indices.Count>0){
                        int first=n,last=0;
                        Vector3 min=Vector3.positiveInfinity,max=Vector3.negativeInfinity;
                        foreach(int i in indices){
                            if((uint)i>=(uint)n)throw new InvalidOperationException("Street vertex out of range");
                            if(wide)large[at++]=i;
                            else small[at++]=(ushort)i;
                            if(i<first)first=i;
                            if(i>last)last=i;
                            var p=b.vertices[i];
                            min=Vector3.Min(min,p);max=Vector3.Max(max,p);
                        }
                        var box=new Bounds();box.SetMinMax(min,max);
                        range.firstVertex=first;range.vertexCount=last-first+1;
                        range.bounds=box;
                        low=Vector3.Min(low,min);high=Vector3.Max(high,max);
                    }
                    ranges[k]=range;
                }
                if(at!=n||n==0)throw new InvalidOperationException("Incomplete street mesh");
                bounds.SetMinMax(low,high);
            }
            // Collect runs on the reader. A placement adjustment before Publish
            // can move vertices beyond the original material's culling bounds.
            public void IncludeMoved(int group,Bounds moved){
                var box=ranges[group].bounds;
                box.Encapsulate(moved);
                ranges[group].bounds=box;
                bounds.Encapsulate(moved);
            }
            public Mesh Publish(SurfaceBuffers b,int[] slots){
                var m=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                int n=b.vertexCount;
                bool wide=n>ushort.MaxValue;
                m.SetVertexBufferParams(n,layout);
                m.SetVertexBufferData(b.vertices,0,0,n,0,Flags);
                m.SetVertexBufferData(b.normals,0,0,n,1,Flags);
                m.SetVertexBufferData(b.uv,0,0,n,2,Flags);
                m.SetIndexBufferParams(n,wide?IndexFormat.UInt32:IndexFormat.UInt16);
                if(wide)m.SetIndexBufferData(large,0,0,n,Flags);
                else m.SetIndexBufferData(small,0,0,n,Flags);
                // The packed index buffer already skips empty groups. Match its nonempty ranges.
                for(int i=0;i<slots.Length;i++)ranges[i]=ranges[slots[i]];
                m.SetSubMeshes(ranges,0,slots.Length,Flags);
                m.bounds=bounds;
                m.UploadMeshData(true);
                return m;
            }
        }
    }
}
