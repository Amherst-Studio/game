using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool HasTown84=>Arms29Owns(Arms29.SpecialTown84);
        internal void ReceiveTown84(){
            if(!HasTown84)Arms29Give(Arms29.SpecialTown84,30);
            Tell("SPECIAL   /   30 rounds",5);Shops15SaveGame();
        }
        static readonly Frame77 frameTown84=new(new(0,-12,-12),19,new(0,1,.31f),new(0,56,274),25,
            new(0,50,90),new(0,21,42),new(0,12,-341));
        static ref readonly Frame77 GripTown84(int row){
            if(row==Arms29.SpecialTown84)return ref frameTown84;
            return ref grips77[row];
        }
        Mesh steelTown84,woodTown84,magTown84;
        Material walnutTown84;
        static Matrix4x4 RockTown84(float open){
            var top=new Vector3(0,.045f,.17f);
            return Matrix4x4.TRS(top-Vector3.up*(open*.16f),Quaternion.Euler(-32*open,0,0),Vector3.one)*Matrix4x4.Translate(-top);
        }
        void MakeTown84(){
            if(steelTown84)return;
            walnutTown84=Street13Paint(new Color(.38f,.145f,.052f),.36f);
            var vertices=new List<Vector3>();var indices=new List<int>();
            void Block(float w,float y,float z,float h,float length,float tilt=0,float x=0){
                int first=vertices.Count;
                var half=new Vector3(w,h,length)*.0005f;
                Knife20Box(vertices,indices,-half,half);
                var rot=Quaternion.Euler(tilt,0,0);
                for(int i=first;i<vertices.Count;i++)vertices[i]=rot*vertices[i]+new Vector3(x,y,z)*.001f;
            }
            Mesh Bake(string label){
                var m=new Mesh{name=label,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                m.SetVertices(vertices);m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();
                vertices.Clear();indices.Clear();return m;
            }
            Block(46,70,66,72,270);Block(37,110,55,14,230);
            Block(18,85,404,18,478);Block(25,85,620,25,46);
            Block(15,114,306,15,271);Block(21,104,446,43,22);
            Block(21,112,567,54,15);Block(9,143,567,14,6);
            Block(27,124,131,14,28);Block(65,86,73,11,14,0,25);
            Block(10,22,42,25,8,-16);Block(11,6,46,6,58);Block(11,21,73,36,6);
            Block(43,13,-337,107,10);Block(50,69,368,69,12);
            steelTown84=Bake("Blued steel");
            Block(41,31,-204,69,274,-8);Block(42,14,-287,99,89,-5);
            Block(36,-12,-12,107,41,17);Block(47,56,277,43,169);Block(42,102,279,31,154);
            woodTown84=Bake("Oiled walnut");
            for(int i=0;i<12;i++){
                float a=i*.058f;
                Block(27,36-328*Mathf.Sin(a),128+328*(1-Mathf.Cos(a)),25,66,-a*Mathf.Rad2Deg);
            }
            magTown84=Bake("Curved magazine");
        }
        Wheels32Piece[] ProfileTown84(){
            MakeTown84();
            return new[]{new Wheels32Piece{mesh=steelTown84,local=Matrix4x4.identity},
                new Wheels32Piece{mesh=woodTown84,local=Matrix4x4.identity},
                new Wheels32Piece{mesh=magTown84,local=Matrix4x4.identity}};
        }
        void RifleTown84(Street20Props into,Matrix4x4 at,float work){
            MakeTown84();
            into.Put(steelTown84,guns27Steel,at);
            into.Put(woodTown84,walnutTown84,at);
            into.Put(magTown84,guns27Steel,at*RockTown84(Mathf.Clamp01((Mathf.Min(work,1-work)-.1f)*10)));
        }
        void DisposeTown84(){
            Destroy(steelTown84);Destroy(woodTown84);Destroy(magTown84);Destroy(walnutTown84);
        }
    }
}
