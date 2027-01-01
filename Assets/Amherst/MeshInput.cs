using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    static class MeshInput {
        // The town packs use little-endian, tightly packed Unity vectors and indices.
        internal static T[] ReadMeshData<T>(this BinaryReader reader,int count) where T:unmanaged{
            var data=new T[count];
            var bytes=MemoryMarshal.AsBytes(data.AsSpan());
            while(!bytes.IsEmpty){
                int n=reader.BaseStream.Read(bytes);
                if(n==0)throw new EndOfStreamException();
                bytes=bytes.Slice(n);
            }
            return data;
        }
        internal static ushort[] ReadMeshIndices(this BinaryReader reader,int count,int vertices,string error){
            var ids=reader.ReadMeshData<ushort>(count);
            foreach(int id in ids)if(id>=vertices)throw new InvalidDataException(error);
            return ids;
        }
    }

    public sealed partial class Neighborhood {
        [StructLayout(LayoutKind.Sequential)]
        struct TownCorner { public Vector3 position;public Vector2 uv; }
        static readonly VertexAttributeDescriptor[] townLayout={
            new(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2)
        };
        static Mesh TownMesh(int n)=>new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,
            indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16};
        static int[] TownOrder(int n,bool reflect){
            var order=new int[n];
            for(int i=0;i<n;i++)order[i]=reflect?FlipIndex(i-i%3,i):i;
            return order;
        }
        // Interleaved xyz,uv. Indexed walks already store the final winding.
        static Mesh ReadCorners(BinaryReader reader,int n,bool reflect,int indices=0,Mesh target=null){
            var data=reader.ReadMeshData<TownCorner>(n);
            if(reflect)for(int i=0;i<n;i++)data[i].position.z=-data[i].position.z;
            var ids=indices==0?null:reader.ReadMeshIndices(indices,n,"Junction walk index");
            var mesh=target??TownMesh(n);
            mesh.SetVertexBufferParams(n,townLayout);
            mesh.SetVertexBufferData(data,0,0,n);
            if(ids==null)mesh.SetTriangles(TownOrder(n,reflect),0);
            else mesh.SetIndices(ids,MeshTopology.Triangles,0);
            mesh.RecalculateNormals();
            return mesh;
        }
        // North and Mill store xyz and uv in separate planes.
        static Mesh ReadPlanes(BinaryReader reader,int n,out Vector3[] points,out Vector2[] uv,out int[] order){
            points=reader.ReadMeshData<Vector3>(n);
            for(int i=0;i<n;i++)points[i].z=-points[i].z;
            order=TownOrder(n,true);
            uv=reader.ReadMeshData<Vector2>(n);
            var mesh=TownMesh(n);
            mesh.vertices=points;mesh.uv=uv;
            return mesh;
        }
    }
}
