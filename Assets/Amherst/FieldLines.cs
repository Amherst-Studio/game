using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        Mesh filteredLines;
        Material filteredFinish;

        // Retain the original campus upload as an A/B control. The source
        // remains authoritative. Any mismatch retains all opaque triangles.
        Mesh FieldCampus(byte[] packed){
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-solidLines")>=0)return ToMesh(packed,-4);
            var source=Resources.Load<TextAsset>("FieldLines");
            try{
                if(!source)throw new InvalidDataException("No support geometry");
                filteredFinish=Resources.Load<Material>("FilteredPaint");
                if(!filteredFinish||!filteredFinish.shader.isSupported||
                    !filteredFinish.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")||
                    filteredFinish.GetFloat("_ZWrite")!=0||!filteredFinish.GetTexture("_BaseColorMap"))
                    throw new InvalidDataException("Missing filtered paint material");
                var bytes=source.bytes;
                using var rd=new BinaryReader(new MemoryStream(bytes));
                if(rd.ReadUInt32()!=0x31304C46)throw new InvalidDataException("Coverage version");
                int at=rd.ReadInt32(),count=rd.ReadInt32(),n=rd.ReadInt32();
                if(at<0||count<1||count>packed.Length/72-at||n<3||n>65535||n%3!=0||bytes.Length!=112+n*20)
                    throw new InvalidDataException("Coverage range");
                using(var sha=SHA256.Create()){
                    void Verify(byte[] data,int offset,int length){
                        var signature=sha.ComputeHash(data,offset,length);
                        foreach(byte b in signature)if(b!=rd.ReadByte())
                            throw new InvalidDataException("Regenerate coverage for this campus");
                    }
                    Verify(packed,at*36,count*36);
                    Verify(packed,packed.Length/2+at*36,count*36);
                    Verify(bytes,112,n*20);
                }
                var buffered=DecodeSurface(packed,-4);
                var flat=buffered.groups[0];
                int start=flat.IndexOf(at*3);
                if(start<0||start+count*3>flat.Count)
                    throw new InvalidDataException("Markings changed material");
                for(int i=0;i<count*3;i+=3){
                    int first=at*3+i;
                    for(int j=0;j<3;j++)
                        if(flat[start+i+j]!=FlipIndex(first,first+j))
                            throw new InvalidDataException("Wrong stripe order");
                }
                var pos=new Vector3[n];var uv=new Vector2[n];var order=new int[n];
                for(int i=0;i<n;i++){
                    pos[i]=new Vector3(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
                    uv[i]=new Vector2(rd.ReadSingle(),rd.ReadSingle());
                    order[i]=i;
                }
                filteredLines=new Mesh{name="Parking line coverage",vertices=pos,uv=uv,triangles=order};
                filteredLines.RecalculateNormals();
                filteredLines.RecalculateTangents();
                filteredLines.UploadMeshData(true);
                flat.RemoveRange(start,count*3);
                var school=UploadSurface(buffered,-4);
                Debug.Log($"AMHERST FilteredPaint original={count} support={n/3}");
                return school;
            }catch(Exception e){
                if(filteredLines)Destroy(filteredLines);
                filteredLines=null;
                Debug.LogWarning("AMHERST FilteredPaint fallback "+e.Message);
                return ToMesh(packed,-4);
            }finally{
                if(source)Resources.UnloadAsset(source);
            }
        }
        void AttachFieldLines(){
            if(!filteredLines)return;
            var obj=Make(sites[0].transform,"Filtered stall dividers",filteredLines,filteredFinish);
            obj.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
