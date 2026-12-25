using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Coordinates here use the same east/south axes as the street graph.
        // Keep the *rendered* top triangles, including the drape across
        // diagonals. This pavement belongs to the private walk, not the car.
        readonly List<Vector3> hearthFloor=new List<Vector3>(900);
        Material hearthGlass;
        byte[] meadowData;
        void ReadApproach(SurfaceBuffers mesh){
            void Keep(int surface){
                var verts=mesh.vertices;
                var ix=mesh.groups[surface];
                for(int k=0;k<ix.Count;k+=3){
                    var p=verts[ix[k]];
                    if(EdgeClean.On)NoteHandPaving(p,verts[ix[k+1]],verts[ix[k+2]]);
                    if(p.x<654||p.x>686||p.z<1011||p.z>1042)continue;
                    for(int i=0;i<3;i++){
                        int id=ix[k+i];
                        var v=verts[id];
                        hearthFloor.Add(v);
                        // A continuous wet highlight across the grade grid.
                        // Each duplicated corner receives the same gradient.
                        // Keep the mesh and dry and wet contact identical.
                        if(surface!=8)continue;
                        const float h=1.25f;
                        var at=new Vector2(v.x,-v.z);
                        var dx=Vector2.right*h;
                        var dz=Vector2.up*h;
                        mesh.normals[id]=new Vector3(Data.Height(at-dx)-Data.Height(at+dx),
                            2*h,Data.Height(at+dz)-Data.Height(at-dz)).normalized;
                    }
                }
            }
            Keep(8);Keep(22);
        }
        float HearthFloor(Vector2 p,float top){
            if(p.x<654||p.x>686||p.y> -1011||p.y< -1042)return top;
            for(int i=0;i<hearthFloor.Count;i+=3){
                Vector3 a=hearthFloor[i],b=hearthFloor[i+1]-a,c=hearthFloor[i+2]-a;
                float x=p.x-a.x,z=-p.y-a.z,d=b.x*c.z-b.z*c.x;
                if(Mathf.Abs(d)<1e-9f)continue;
                float s=(x*c.z-z*c.x)/d,t=(z*b.x-x*b.z)/d;
                if(s>=-.00001f&&t>=-.00001f&&s+t<=1.00001f)
                    top=Mathf.Max(top,a.y+s*b.y+t*c.y);
            }
            return top;
        }
        static byte[] HearthSection(BinaryReader reader){
            int bytes=reader.ReadInt32();
            if(bytes<1||bytes>reader.BaseStream.Length-reader.BaseStream.Position)
                throw new InvalidDataException("Bad Hearth section length");
            return reader.ReadBytes(bytes);
        }
        void LoadHearth(){
            hearthGlass=new Material(fronts[14]);
            hearthGlass.SetFloat("_Cherry",1);
            var file=Resources.Load<TextAsset>("Hearth");
            using(var input=new BinaryReader(new MemoryStream(file.bytes))){
                if(input.ReadUInt32()!=0x31545248)throw new InvalidDataException("Expected HRT1 details");
                LoadSiding(HearthSection(input));
                foreach(var name in new[]{"Gallery and bay","Foundation garden"}){
                    var buffer=DecodeSurface(HearthSection(input),-3);
                    var mats=new List<Material>();
                    for(int i=0;i<buffer.groupCount;i++){
                        if(buffer.groups[i].Count==0)continue;
                        buffer.groups[mats.Count]=buffer.groups[i];
                        mats.Add(i==14?hearthGlass:fronts[i]);
                    }
                    buffer.groupCount=mats.Count;
                    var part=UploadSurface(buffer,-3);
                    loopMeshes.Add(part);
                    var parent=name=="Gallery and bay"?porchHome:porchNear;
                    var obj=Make(parent.transform,name,part,mats[0]);
                    obj.GetComponent<MeshRenderer>().sharedMaterials=mats.ToArray();
                }
                meadowData=HearthSection(input);
                if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("Trailing yard data");
            }
            Resources.UnloadAsset(file);
        }
        byte[] HearthYard(byte[] pixels){
            using(var stream=new MemoryStream(meadowData))
            using(var reader=new BinaryReader(stream)){
                ApplyGarden(pixels,reader);
                if(stream.Position!=stream.Length)throw new InvalidDataException("Trailing turf samples");
            }
            meadowData=null;
            return pixels;
        }
    }
}
