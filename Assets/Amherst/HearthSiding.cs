using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        Texture2D lapShade,lapRelief;
        readonly List<Material> lapPaints=new List<Material>();
        LapFace[] lapIndex;

        // Boards for Unity's Lit: their shade in the base map, their edges in the normal map, the paint in the base colour.
        void LoadSiding(byte[] section){
            using var r=new BinaryReader(new MemoryStream(section));
            if(r.ReadUInt32()!=0x3150414c||r.ReadInt32()!=688||
               r.ReadInt32()!=2048||r.ReadInt32()!=512||
               section.Length!=16+688*44+2048*512*4)
                throw new InvalidDataException("Expected 175 Cherry LAP1");
            lapIndex=r.ReadMeshData<LapFace>(688);
            const int n=2048*512;
            int from=(int)r.BaseStream.Position;
            var tone=new byte[256];
            for(int i=0;i<256;i++){
                float d=i/255f*2-1,s=Mathf.Clamp01(Mathf.Abs(d)*1.23f);s*=s;
                float o=d<0?.548f*(1-s):.548f+.452f*s;       // the old overlay, on a mid paint
                tone[i]=(byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace(Mathf.Clamp01(o*o/.3f/WallGain))*255);
            }
            var shade=new Color32[n];var relief=new Color32[n];
            for(int i=0,at=from;i<n;i++,at+=4){
                byte v=tone[section[at]];
                shade[i]=new Color32(v,v,v,255);relief[i]=new Color32(section[at+3],section[at+1],255,255);
            }
            Texture2D Board(string name,Color32[] pixels,bool linear){
                var made=new Texture2D(2048,512,TextureFormat.RGBA32,true,linear){
                    name=name,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
                made.SetPixels32(pixels);made.Apply(true,true);return made;
            }
            lapShade=Board("Painted clapboards",shade,false);lapRelief=Board("Painted clapboards, relief",relief,true);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct LapFace { public int owner,face;public Vector3 point;public Vector2 a,b,c; }
        void DressSiding(int i,SurfaceBuffers buffers){
            if(lapIndex==null||i!=lapIndex[0].owner)return;
            const int count=688*3;
            var points=new Vector3[count];
            var normals=new Vector3[count];
            var tangent=new Vector4[count];
            var uv1=new Vector2[count];
            var order=new Dictionary<int,List<int>>();     // triangles by paint
            var swatch=buffers.groups[0];
            var keep=new List<int>(swatch.Count-count);
            int s=0;
            for(int k=0;k<count;k+=3){
                var board=lapIndex[k/3];
                int f=board.face*3;
                var check=board.point;check.z=-check.z;
                while(s<swatch.Count&&swatch[s]<f){
                    keep.Add(swatch[s]);keep.Add(swatch[s+1]);keep.Add(swatch[s+2]);s+=3;
                }
                if(i!=board.owner||s+2>=swatch.Count||swatch[s]!=f||
                   swatch[s+1]!=f+2||swatch[s+2]!=f+1||!buffers.vertices[f].Equals(check))
                   throw new InvalidDataException("Stale 175 Cherry board "+f);
                s+=3;
                int paint=(int)(buffers.uv[f].y*128)*256+(int)(buffers.uv[f].x*256);
                if(!order.TryGetValue(paint,out var into))order[paint]=into=new List<int>();
                Array.Copy(buffers.vertices,f,points,k,3);
                Array.Copy(buffers.normals,f,normals,k,3);
                uv1[k]=board.a;uv1[k+1]=board.b;uv1[k+2]=board.c;
                for(int j=k;j<k+3;j++)into.Add(FlipIndex(k,j));
                // Match positive U to the physical board length. Every
                // triangle contains a complete horizontal edge, V is up.
                int a=k,b=k+1;
                if(uv1[a].y!=uv1[b].y){
                    if(uv1[a].y==uv1[k+2].y)b=k+2;
                    else{a=k+1;b=k+2;}
                }
                var t=(points[b]-points[a]).normalized*Mathf.Sign(uv1[b].x-uv1[a].x);
                float hand=Mathf.Sign(Vector3.Cross(normals[k],t).y);
                tangent[k]=tangent[k+1]=tangent[k+2]=new Vector4(t.x,t.y,t.z,hand);
            }
            while(s<swatch.Count)keep.Add(swatch[s++]);
            if(swatch.Count-keep.Count!=count)throw new InvalidDataException("Cherry clapboard count");
            buffers.groups[0]=keep;
            var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="175 exposed boards",vertices=points,normals=normals,
                tangents=tangent,uv=uv1,subMeshCount=order.Count};
            int sub=0;
            foreach(var pair in order){
                mesh.SetTriangles(pair.Value,sub,sub==order.Count-1);sub++;
                int i5=pair.Key;
                var m=WallMaterial(lapShade,lapRelief,1,new Color32((byte)((i5&31)*255/31),(byte)((i5>>5&31)*255/31),(byte)((i5>>10&31)*255/31),255),.23f,0);
                m.SetFloat("_Cull",0);m.name="Painted pine";lapPaints.Add(m);
            }
            mesh.UploadTextured();
            loopMeshes.Add(mesh);
            Make(porchHome.transform,mesh.name,mesh,lapPaints[0]).GetComponent<MeshRenderer>().sharedMaterials=lapPaints.ToArray();
            lapIndex=null;
        }
        void ReleaseSiding(){foreach(var m in lapPaints)Destroy(m);Destroy(lapShade);Destroy(lapRelief);}
    }
}
