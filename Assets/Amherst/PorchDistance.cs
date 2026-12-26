using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        static readonly Vector2Int PorchAddress=Address(662f,-1016f);
        static readonly Vector2Int PorchOwner=new Vector2Int(4,-8);
        GameObject porchHome,porchNear;
        readonly Mesh[] porchGround=new Mesh[9];
        Mesh porchSupport;
        readonly Mesh[] porchCompact18=new Mesh[9];

        void InitPorch(){
            porchHome=new GameObject("175 Cherry Lane");
            porchHome.transform.SetParent(transform,false);
            porchNear=new GameObject("175 garden and apron");
            porchNear.transform.SetParent(porchHome.transform,false);
        }

        // The source has one independent triplet per triangle. Partition
        // AFTER wet normals and the 688 LAP1 faces have been accounted for.
        // Never decode original faces again or regenerate removed indices.
        SurfaceBuffers SplitPorch(SurfaceBuffers src,int firstRun){
            var asset=Resources.Load<TextAsset>("PorchDistance");
            if(!asset)throw new InvalidDataException("Missing PorchDistance");
            try{
                using var r=new BinaryReader(new MemoryStream(asset.bytes));
                if(r.ReadInt32()!=0x31435250||!loopHomes.Contains(PorchAddress)||lapIndex!=null)
                    throw new InvalidDataException("Expected 175 PRC1 after LAP1");
                int walk=r.ReadInt32(),deck=r.ReadInt32(),after=r.ReadInt32();
                int drive=r.ReadInt32(),parcel=r.ReadInt32(),count=src.vertexCount/3;
                if(walk!=24336||deck!=33798||after!=36544||drive!=44996||
                   parcel!=47641||parcel!=firstRun||count!=56404)
                    throw new InvalidDataException("Stale 175 packet ranges");

                // Preserve per-material triangle order and the 021 winding.
                SurfaceBuffers Select(int a,int b,int c,int d){
                    int n=3*(b-a+d-c);
                    var q=new SurfaceBuffers{vertexCount=n,vertices=new Vector3[n],
                        normals=new Vector3[n],uv=new Vector2[n],
                        groups=new List<int>[src.groupCount],groupCount=src.groupCount};
                    void Copy(int start,int end,int to){
                        if(start==end)return;
                        Array.Copy(src.vertices,3*start,q.vertices,3*to,3*(end-start));
                        Array.Copy(src.normals,3*start,q.normals,3*to,3*(end-start));
                        Array.Copy(src.uv,3*start,q.uv,3*to,3*(end-start));
                    }
                    Copy(a,b,0);Copy(c,d,b-a);
                    int drawn=0;
                    for(int i=0;i<q.groupCount;i++){
                        var old=src.groups[i];
                        var indices=q.groups[i]=new List<int>();
                        for(int j=0;j<old.Count;j+=3){
                            int v=old[j],p;
                            if(v>=3*a&&v<3*b)p=v-3*a;
                            else if(v>=3*c&&v<3*d)p=v+3*(b-a-c);
                            else continue;
                            indices.Add(p);
                            indices.Add(p+old[j+1]-v);
                            indices.Add(p+old[j+2]-v);
                        }
                        drawn+=indices.Count;
                    }
                    if(drawn!=n-(a==0?688*3:0))
                        throw new InvalidDataException("Incomplete 175 index partition");
                    return q;
                }
                void Part(Transform parent,string title,SurfaceBuffers q){
                    var materials=new List<Material>();
                    for(int j=0;j<q.groupCount;j++){
                        if(q.groups[j].Count==0)continue;
                        q.groups[materials.Count]=q.groups[j];
                        materials.Add(j==14?hearthGlass:fronts[j]);
                    }
                    q.groupCount=materials.Count;
                    var mesh=UploadSurface(q,-3);
                    loopMeshes.Add(mesh);
                    var obj=Make(parent,title,mesh,materials[0]);
                    obj.GetComponent<MeshRenderer>().sharedMaterials=materials.ToArray();
                }
                var shell=Select(0,walk,deck,after);
                var near=Select(walk,deck,after,parcel);
                if(shell.groups[14].Count!=62*3||shell.groups[16].Count!=8*3||
                   near.groups[8].Count!=172*3||near.groups[22].Count!=55*3)
                    throw new InvalidDataException("Stale 175 materials");
                Part(porchHome.transform,"House, retaining walls and rear deck",shell);
                Part(porchNear.transform,"Drive 1077 and walk 2428",near);
                for(int i=0;i<porchGround.Length;i++){
                    var paving=DecodeSurface(HearthSection(r),-3);
                    var p=porchGround[i]=UploadSurface(paving,-3);
                    porchCompact18[i]=Compact18(paving,FarPaving18);
                    loopMeshes.Add(p);
                    if(p.subMeshCount!=23||p.GetIndexCount(8)==0||p.GetIndexCount(22)==0||
                       p.GetIndexCount(8)+p.GetIndexCount(22)!=p.vertexCount)
                        throw new InvalidDataException("Missing 175 paving");
                }
                porchSupport=ToMesh(HearthSection(r),-3);
                loopMeshes.Add(porchSupport);
                if(porchSupport.subMeshCount!=1||porchSupport.GetIndexCount(0)==0||
                   r.BaseStream.Position!=r.BaseStream.Length)
                    throw new InvalidDataException("Invalid 175 support");
                // Remaining 110 runs are curb and other loop fragments.
                return Select(parcel,count,0,0);
            }finally{Resources.UnloadAsset(asset);}
        }

        void UpdatePorch(){
            bool live=active.ContainsKey(PorchOwner);
            bool show=live||(!testHideDistance&&Distance(previous,PorchOwner)<=FarCells);
            if(porchHome.activeSelf!=show)porchHome.SetActive(show);
            if(porchNear.activeSelf!=live)porchNear.SetActive(live);
        }
        void DrawPorchGround(RenderParams args){
            if(!porchHome.activeSelf||porchNear.activeSelf)return;
            // Both lots occupy one interval on each horizon axis. Use the
            // published grid even if a newer observer cell is still baking.
            var mesh=porchGround[eastGrid];
            if(GeometryUtility.TestPlanesAABB(planes,mesh.bounds)){
                args.material=fronts[8];
                Graphics.RenderMesh(args,mesh,8,Matrix4x4.identity);
                args.material=fronts[22];
                Graphics.RenderMesh(args,mesh,22,Matrix4x4.identity);
            }
            if(GeometryUtility.TestPlanesAABB(planes,porchSupport.bounds)){
                args.material=fronts[0];
                Graphics.RenderMesh(args,porchSupport,0,Matrix4x4.identity);
            }
        }
    }
}
