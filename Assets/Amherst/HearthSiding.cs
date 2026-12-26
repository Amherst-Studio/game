using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        Texture2D lapRelief;
        Material lapFinish;
        byte[] lapIndex;

        // Called once after InitRoads. Reuse the existing opaque lit
        // swatch variant, which already samples its linear detail in UV1.
        void LoadSiding(byte[] section){
            using var r=new BinaryReader(new MemoryStream(section));
            if(r.ReadUInt32()!=0x3150414c||r.ReadInt32()!=688||
               r.ReadInt32()!=2048||r.ReadInt32()!=512||
               section.Length!=16+688*44+2048*512*4)
                throw new InvalidDataException("Expected 175 Cherry LAP1");
            lapIndex=r.ReadBytes(688*44);
            lapRelief=new Texture2D(2048,512,TextureFormat.RGBA32,true,true){
                name="175 painted clapboards",wrapMode=TextureWrapMode.Repeat,
                filterMode=FilterMode.Trilinear,anisoLevel=4
            };
            lapRelief.SetPixelData(section,0,16+lapIndex.Length);
            lapRelief.Apply(true,true);
            lapFinish=new Material(stripeFinish){name="175 painted pine"};
            lapFinish.SetTexture("_BaseColorMap",swatches);
            lapFinish.SetTextureScale("_BaseColorMap",Vector2.one);
            lapFinish.SetTextureOffset("_BaseColorMap",Vector2.zero);
            lapFinish.SetColor("_BaseColor",Color.white);
            lapFinish.SetFloat("_Smoothness",.23f);
            lapFinish.SetFloat("_NormalScale",0);
            lapFinish.SetTexture("_DetailMap",lapRelief);
            lapFinish.SetTextureScale("_DetailMap",Vector2.one);
            lapFinish.SetTextureOffset("_DetailMap",Vector2.zero);
            lapFinish.SetFloat("_LinkDetailsWithBase",0);
            lapFinish.SetFloat("_DetailAlbedoScale",1.23f);
            lapFinish.SetFloat("_DetailNormalScale",1);
            lapFinish.SetFloat("_DetailSmoothnessScale",.94f);
        }

        void DressSiding(int i,SurfaceBuffers buffers){
            if(lapIndex==null||i!=System.BitConverter.ToInt32(lapIndex,0))return;
            using var r=new BinaryReader(new MemoryStream(lapIndex));
            const int count=688*3;
            var points=new Vector3[count];
            var normals=new Vector3[count];
            var tangent=new Vector4[count];
            var uv0=new Vector2[count];
            var uv1=new Vector2[count];
            var order=new int[count];
            var swatch=buffers.groups[0];
            var keep=new List<int>(swatch.Count-count);
            int s=0;
            for(int k=0;k<count;k+=3){
                int owner=r.ReadInt32(),f=r.ReadInt32()*3;
                var check=new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
                while(s<swatch.Count&&swatch[s]<f){
                    keep.Add(swatch[s]);keep.Add(swatch[s+1]);keep.Add(swatch[s+2]);s+=3;
                }
                if(i!=owner||s+2>=swatch.Count||swatch[s]!=f||
                   swatch[s+1]!=f+2||swatch[s+2]!=f+1||!buffers.vertices[f].Equals(check))
                   throw new InvalidDataException("Stale 175 Cherry board "+f);
                s+=3;
                for(int j=0;j<3;j++){
                    int p=k+j;
                    points[p]=buffers.vertices[f+j];
                    normals[p]=buffers.normals[f+j];
                    uv0[p]=buffers.uv[f+j];
                    uv1[p]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    order[p]=FlipIndex(k,p);
                }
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
                tangents=tangent,uv=uv0,uv2=uv1,triangles=order};
            mesh.UploadMeshData(true);
            loopMeshes.Add(mesh);
            Make(porchHome.transform,mesh.name,mesh,lapFinish);
            lapIndex=null;
        }
        void ReleaseSiding(){Destroy(lapFinish);Destroy(lapRelief);}
    }
}
