using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Pack private triangle vertices on the reader. Unity computes bounds at publication,
        // after placement adjustments such as ChurchillPit have moved the vertices.
        internal sealed class BlockUpload {
            static readonly VertexAttributeDescriptor[] layout={
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3,0),
                new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3,1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2,2)
            };
            const MeshUpdateFlags Flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
            readonly SubMeshDescriptor[] ranges=new SubMeshDescriptor[32];
            Vector3[] point,normal;Vector2[] place;
            int[] large;
            ushort[] small;
            public void Warm(int capacity){
                large=new int[capacity];
                // Packing needs another 32 bytes per vertex on the first downtown read.
                if(!Valley.Headless){point=new Vector3[capacity];normal=new Vector3[capacity];place=new Vector2[capacity];}
            }
            // Puts the points in the order they are drawn in, material by material. Unity's bounced light copies, for each
            // material, the points from the first to the last one it uses: scattered ones were stored once per material.
            public void Collect(SurfaceBuffers b){
                int n=b.vertexCount,count=n-b.cut;
                if(count<=0||count>n)throw new InvalidOperationException("Incomplete street mesh");
                bool wide=count>ushort.MaxValue;
                if(wide){
                    if(large==null||large.Length<count)large=new int[b.vertices.Length];
                }else if(small==null||small.Length<count)small=new ushort[b.vertices.Length];
                if(point==null||point.Length<n){int room=b.vertices.Length;point=new Vector3[room];normal=new Vector3[room];place=new Vector2[room];}
                int at=0;
                for(int k=0;k<b.groupCount;k++){
                    var indices=b.groups[k];
                    ranges[k]=new SubMeshDescriptor(at,indices.Count,MeshTopology.Triangles);
                    for(int j=0;j<indices.Count;j++){
                        int i=indices[j];
                        if((uint)i>=(uint)n||at>=count)throw new InvalidOperationException("Street vertex out of range");
                        if(wide)large[at]=at;
                        else small[at]=(ushort)at;
                        point[at]=b.vertices[i];normal[at]=b.normals[i];place[at]=b.uv[i];indices[j]=at++;
                    }
                }
                if(at!=count)throw new InvalidOperationException("Incomplete street mesh");
                b.vertexCount=at;b.cut=0;
                Array.Copy(point,b.vertices,at);Array.Copy(normal,b.normals,at);Array.Copy(place,b.uv,at);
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
                m.SetSubMeshes(ranges,0,slots.Length);
                m.RecalculateBounds();
                if(slots.Length>0&&slots[slots.Length-1]!=0)m.SetMipMetrics();
                m.UploadMeshData(true);
                return m;
            }
        }
    }
}
