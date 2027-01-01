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

        // Preserve per-material order and the original winding in both disjoint face ranges.
        static SurfaceBuffers CherryRange(SurfaceBuffers src,int a,int b,int c=0,int d=0,int removed=0){
            int n=3*(b-a+d-c);
            var q=new SurfaceBuffers{vertexCount=n,vertices=new Vector3[n],normals=new Vector3[n],
                uv=new Vector2[n],groups=new List<int>[src.groupCount],groupCount=src.groupCount};
            CopyBendLeafRange(src,3*a,q,0,3*(b-a));
            if(d>c)CopyBendLeafRange(src,3*c,q,3*(b-a),3*(d-c));
            int drawn=0;
            for(int i=0;i<q.groupCount;i++){
                var old=src.groups[i];
                var indices=q.groups[i]=new List<int>();
                for(int j=0;j<old.Count;j+=3){
                    int v=old[j],shift;
                    if(v>=3*a&&v<3*b)shift=3*a;
                    else if(v>=3*c&&v<3*d)shift=3*(c-b+a);
                    else continue;
                    for(int k=0;k<3;k++)indices.Add(old[j+k]-shift);
                }
                if(i!=0&&indices.Count!=0)q.mappedUV=true;
                drawn+=indices.Count;
            }
            if(drawn!=n-removed)throw new InvalidDataException("Incomplete Cherry index partition");
            return q;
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

                var shell=CherryRange(src,0,walk,deck,after,688*3);
                var near=CherryRange(src,walk,deck,after,parcel);
                if(shell.groups[14].Count!=62*3||shell.groups[16].Count!=8*3||
                   near.groups[8].Count!=172*3||near.groups[22].Count!=55*3)
                    throw new InvalidDataException("Stale 175 materials");
                CherryPart(porchHome.transform,"House, retaining walls and rear deck",shell);
                CherryPart(porchNear.transform,"Drive 1077 and walk 2428",near);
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
                return CherryRange(src,parcel,count);
            }finally{Resources.UnloadAsset(asset);}
        }

        void UpdatePorch(){
            bool live=active.ContainsKey(PorchOwner);
            bool show=live||(!testHideDistance&&Distance(previous,PorchOwner)<=FarCells);
            if(porchHome.activeSelf!=show)porchHome.SetActive(show);
            if(porchNear.activeSelf!=live)porchNear.SetActive(live);
        }
    }
}
