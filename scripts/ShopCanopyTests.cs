// Compile with ShopCanopies.cs and UnityEngine.CoreModule, then pass shops12.bin.
// Exercise the shipping mesh builder against every downtown arm and housing.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst {
    internal struct Shops12Box {
        internal byte slot;
        internal Color32 colour;
        internal Vector3 at;
        internal Vector2 along;
        internal Vector3 half;
        internal int gate;
    }

    struct FabricVertex {
        internal Vector3 position,normal;
        internal static FabricVertex Make(Vector3 p,sbyte nx,sbyte ny,sbyte nz,int colour,Vector2 uv){
            return new FabricVertex{position=p,normal=new Vector3(nx,ny,nz)/127f};
        }
    }

    sealed partial class FabricReader {
        int Shops12Colour(Color32 c)=>c.r<<16|c.g<<8|c.b;

        static void Require(bool ok,string message){
            if(!ok)throw new InvalidDataException(message);
        }

        int Test(Shops12Box arm,Shops12Box box,Vector3 at){
            const int start=70213;
            var verts=new List<FabricVertex>{default,default};
            var indices=new List<uint>{0,1,2};
            int first=verts.Count,offset=indices.Count;
            void Reject(Shops12Box wrong){
                Require(!Shops12Canopy(verts,indices,start,at,wrong,box),"Accepted an unrelated arm");
                Require(verts.Count==first&&indices.Count==offset,"Rejected geometry left mesh data");
            }
            var mismatch=arm;
            mismatch.gate++;
            Reject(mismatch);
            mismatch=arm;
            mismatch.half.z+=.1f;
            Reject(mismatch);
            mismatch=arm;
            mismatch.at+=Vector3.up;
            Reject(mismatch);
            Require(Shops12Canopy(verts,indices,start,at,arm,box),"Omitted a sign housing");
            int added=indices.Count-offset;
            Require(added>0&&added%3==0&&added<=64*3,"Invalid triangle count");
            Require(indices[0]==0&&indices[1]==1&&indices[2]==2,"Clobbered earlier triangles");

            var u=new Vector3(box.along.x,0,box.along.y);
            var f=new Vector3(box.along.y,0,-box.along.x);
            const float eps=.00005f;
            for(int i=first;i<verts.Count;i++){
                var p=verts[i].position-at;
                Require(Math.Abs(Vector3.Dot(p,u))<=.09f+eps&&Math.Abs(p.y)<=.05f+eps&&
                        Math.Abs(Vector3.Dot(p,f))<=.08f+eps,"Geometry outside the original housing");
                Require(Math.Abs(verts[i].normal.magnitude-1)<.012f,"Non-unit packed normal");
            }
            var used=new HashSet<int>();
            FabricVertex Read(int i){
                long ix=(long)indices[i]-start;
                Require(ix>=first&&ix<verts.Count,"Index outside appended vertices");
                used.Add((int)ix);
                return verts[(int)ix];
            }
            // A full reversal can keep face normals and winding consistent.
            // The oriented volume must still be positive for the closed shade.
            double sixVolume=0;
            for(int i=offset;i<indices.Count;i+=3){
                var a=Read(i);var b=Read(i+1);var c=Read(i+2);
                var n=Vector3.Cross(b.position-a.position,c.position-a.position);
                sixVolume+=Vector3.Dot(a.position-at,n);
                float area=n.magnitude;
                Require(area>1e-9f,"Degenerate face");
                n/=area;
                Require(Vector3.Dot(n,a.normal)>0&&Vector3.Dot(n,b.normal)>0&&
                        Vector3.Dot(n,c.normal)>0,"Winding disagrees with a normal");
            }
            Require(sixVolume>0&&sixVolume<=6*.18*.10*.16,"Inverted or oversized housing");
            Require(used.Count==verts.Count-first,"Unreferenced vertices");
            return added/3;
        }

        public static void Main(string[] args){
            using var r=new BinaryReader(File.OpenRead(args[0]));
            Require(r.ReadUInt32()==0x41323153,"Expected S12A");
            Vector2 W()=>new Vector2(r.ReadSingle(),r.ReadSingle());
            Vector3 V()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            Shops12Box Box()=>new Shops12Box{
                slot=r.ReadByte(),colour=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255),
                at=V(),along=W(),half=V(),gate=r.ReadUInt16()
            };
            var reader=new FabricReader();
            int buildings=r.ReadInt32(),pairs=0,triangles=0,peak=0;
            for(int n=0;n<buildings;n++){
                var key=W();var origin=W();float up=r.ReadSingle();r.ReadByte();
                int signs=r.ReadUInt16(),boxes=r.ReadUInt16();
                r.BaseStream.Seek(32L*signs,SeekOrigin.Current);
                if(key.x<=-620||key.x>=-120||key.y<=1280||key.y>=1830){
                    r.BaseStream.Seek(38L*boxes,SeekOrigin.Current);
                    continue;
                }
                Require(boxes%2==0,"Unpaired downtown housing");
                var local=new Vector3(origin.x-144*(float)Math.Floor(key.x/144)-72,
                                      up,72+144*(float)Math.Floor(key.y/144)-origin.y);
                for(int i=0;i<boxes;i+=2){
                    var arm=Box();var box=Box();
                    Require(arm.slot==1&&box.slot==1&&arm.gate==box.gate&&box.gate<signs,
                            "Unexpected pair in shop file");
                    Require(arm.half==new Vector3(.015f,.015f,.18f)&&box.half==new Vector3(.09f,.05f,.08f),
                            "Unexpected dimensions in shop file");
                    int count=reader.Test(arm,box,box.at+local);
                    pairs++;triangles+=count;peak=Math.Max(peak,count);
                }
            }
            Require(r.BaseStream.Position==r.BaseStream.Length,"Unexpected trailing shop data");
            Require(pairs==66,"Expected 66 downtown pairs, got "+pairs);
            Console.WriteLine($"OK: {pairs} housings, {pairs*3} rejected mismatches, {triangles} triangles, peak {peak} per housing");
        }
    }
}
