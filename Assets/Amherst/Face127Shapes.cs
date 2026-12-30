using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Amherst
{
    // Atlas coordinates survive FBX vertex splits, officer uniforms and the tailor's cuts.
    // Each sorted row stores UV16 followed by signed XYZ offsets in eighths of a millimeter.
    [BurstCompile]
    struct Face127Fit : IJob
    {
        [ReadOnly] public NativeArray<byte> table;
        [ReadOnly] public NativeArray<Vector2> uv;
        [ReadOnly] public NativeArray<Vector3> points;
        [WriteOnly] public NativeArray<Vector3> delta;
        public int count,offset,rows;
        public Vector3 x,y,z;

        int Find(uint key){
            int low=0,high=rows;
            while(low<high){
                int mid=(high+low)/2,j=offset+mid*(4+3*count);
                uint value=(uint)(table[j]|table[j+1]<<8|table[j+2]<<16|table[j+3]<<24);
                if(key<value)high=mid;
                else if(key>value)low=mid+1;
                else return j+4;
            }
            return -1;
        }
        public void Execute(){
            if(count==3){
                // Hair cards reuse the same UVs. Lift each strand by its distance from the bridge.
                float factor=1/(8*Vector3.Dot(x,x));
                for(int i=0;i<points.Length;i++){
                    float s=Mathf.Clamp01((Mathf.Abs(Vector3.Dot(points[i],x)*factor)-12)/40);
                    delta[i]=z*(8*(-3.8f+5*s));
                    delta[i+points.Length]=z*(8*(4.8f-3.6f*s));
                    delta[i+points.Length*2]=z*(8*(1.25f+.55f*s));
                }
                return;
            }
            for(int i=0;i<uv.Length;i++){
                // A float product rounds some lip UVs onto the wrong side of a half step.
                uint u=(uint)(uv[i].x*65535d+.5),v=(uint)(uv[i].y*65535d+.5);
                int j=Find((u<<16)|v);
                if(j<0)continue;
                for(int s=0;s<count;s++,j+=3)
                    delta[s*uv.Length+i]=x*(sbyte)table[j]+y*(sbyte)table[j+1]+z*(sbyte)table[j+2];
            }
        }
    }

    public sealed partial class Homecoming
    {
        sealed class Face127Bank
        {
            internal readonly byte[] bytes;
            internal readonly Dictionary<string,(int offset,int rows)> models=new Dictionary<string,(int,int)>();
            internal Face127Bank(string path){
                bytes=File.ReadAllBytes(path);
                using var input=new BinaryReader(new MemoryStream(bytes));
                int parts=input.ReadByte();
                for(int i=0;i<parts;i++){
                    string name=input.ReadString();
                    int count=input.ReadByte(),rows=input.ReadUInt16();
                    models.Add(name,((int)input.BaseStream.Position,rows));
                    input.BaseStream.Position+=(4+count*3)*rows;
                }
            }
        }
        static readonly string[] face127Names={"Jaw127","Wide127","Blink127","Angry127","Afraid127","Amused127",
            "Bias132","Breath132","Across132","Up132"};
        Task<Face127Bank> face127Bank;
        Face127Fit face127Fit;
        JobHandle face127Handle;
        Mesh face127Mesh;
        Vector3[] face127Frame;
        int face127Shape;

        void Face127Request(Face127Actor face,Mesh mesh){
            if(face127Fit.delta.IsCreated||!mesh)return;
            if(face127Bank==null){
                var path=Path.Combine(Application.streamingAssetsPath,"Face127Shapes.bytes");
                face127Bank=Task.Run(()=>new Face127Bank(path));
                return;
            }
            if(!face127Bank.IsCompleted)return;
            if(face127Bank.IsFaulted)return;
            var bank=face127Bank.Result;
            string key=face.model;
            int count=face.face132Count;
            if(mesh.blendShapeCount==count){
                if(face.teeth&&face.teeth.sharedMesh.blendShapeCount==0){
                    mesh=face.teeth.sharedMesh;key=face.teeth.name;count=1;
                }else if(face.brows){
                    mesh=face.brows.sharedMesh;count=3;
                }else return;
            }
            if(!mesh.isReadable||mesh.blendShapeCount>=count||!bank.models.TryGetValue(key,out var part))return;
            if(!face127Fit.table.IsCreated)face127Fit.table=new NativeArray<byte>(bank.bytes,Allocator.Persistent);
            int n=mesh.vertexCount;
            face127Fit.count=count;
            face127Fit.offset=part.offset;face127Fit.rows=part.rows;
            face127Fit.x=face.axes.MultiplyVector(Vector3.right);
            face127Fit.y=face.axes.MultiplyVector(Vector3.forward);
            face127Fit.z=face.axes.MultiplyVector(Vector3.up);
            face127Fit.delta=new NativeArray<Vector3>(n*count,Allocator.Persistent);
            face127Fit.uv=new NativeArray<Vector2>(count==3?0:n,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            face127Fit.points=new NativeArray<Vector3>(count==3?n:0,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            using(var data=Mesh.AcquireReadOnlyMeshData(mesh)){
                if(count==3)data[0].GetVertices(face127Fit.points);
                else data[0].GetUVs(0,face127Fit.uv);
            }
            face127Handle=face127Fit.Schedule();
            face127Mesh=mesh;
            face127Shape=mesh.blendShapeCount;
            face127Frame=new Vector3[n];
        }

        // One shared mesh at a time, one native shape upload per frame. Weights belong to the renderer.
        void Face127Prepare(){
            if(!face127Fit.delta.IsCreated||!face127Handle.IsCompleted)return;
            face127Handle.Complete();
            if(face127Mesh){
                int n=face127Frame.Length;
                NativeArray<Vector3>.Copy(face127Fit.delta,face127Shape*n,face127Frame,0,n);
                int index=face127Fit.count==3?3+face127Shape:face127Shape;
                face127Mesh.AddBlendShapeFrame(face127Names[index],100,face127Frame,null,null);
                if(++face127Shape<face127Fit.count)return;
            }
            Face127Release();
        }
        void Face127Release(){
            face127Fit.uv.Dispose();face127Fit.points.Dispose();face127Fit.delta.Dispose();
            face127Mesh=null;face127Frame=null;
        }
        internal void Face127Dispose(){
            Face132Release();
            if(face127Fit.delta.IsCreated){face127Handle.Complete();Face127Release();}
            if(face127Fit.table.IsCreated)face127Fit.table.Dispose();
        }
    }
}

