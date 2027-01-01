using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        static readonly Vector2Int EastOwner=new Vector2Int(4,-8);
        static readonly Vector2Int EastAddress=Address(705.4f,-1016.6f);
        GameObject eastShell,eastNear;
        readonly Mesh[] eastPaving=new Mesh[9];
        int eastGrid;
        static readonly int[] FarPaving18={8,22};
        readonly Mesh[] eastCompact18=new Mesh[9];

        // Read the surveyed geometry once, including the original glass,
        // doorknobs, stepped porch and deck. It is no longer tied to the
        // legacy 795 m circle. The remaining packet fragments stay on it.
        SurfaceBuffers SplitEast(SurfaceBuffers src){
            var asset=Resources.Load<TextAsset>("East");
            if(asset==null)throw new InvalidDataException("Missing East packet");
            try{
                using var r=new BinaryReader(new MemoryStream(asset.bytes));
                if(r.ReadInt32()!=0x31534145||!loopHomes.Contains(EastAddress))
                    throw new InvalidDataException("Expected East EAS1 parcel");
                int end=r.ReadInt32(),deck=r.ReadInt32(),after=r.ReadInt32(),site=r.ReadInt32(),count=src.vertexCount/3;
                if(!(0<end&&end<deck&&deck<after&&after<site&&site<count))
                    throw new InvalidDataException("East packet bounds");

                eastShell=CherryPart(transform,"Cherry Lane 4571 and deck 6009",CherryRange(src,0,end,deck,after));
                eastNear=CherryPart(transform,"Cherry Lane 1078 and walk 2427",CherryRange(src,end,deck,after,site));
                for(int grid=0;grid<9;grid++){
                    var paving=DecodeSurface(HearthSection(r),-3);
                    var mesh=eastPaving[grid]=UploadSurface(paving,-3);
                    eastCompact18[grid]=Compact18(paving,FarPaving18);
                    if(mesh.subMeshCount!=23||mesh.GetIndexCount(8)==0||mesh.GetIndexCount(22)==0)
                        throw new InvalidDataException("Missing East ground layer");
                    mesh.name="Cherry Lane 1078 + 2427 grid "+grid;
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("East trailing data");
                return CherryRange(src,site,count);
            }finally{Resources.UnloadAsset(asset);}
        }
        void UpdateEast(){
            bool live=active.ContainsKey(EastOwner);
            bool show=live||(!testHideDistance&&Distance(previous,EastOwner)<=FarCells);
            if(eastShell.activeSelf!=show)eastShell.SetActive(show);
            if(eastNear.activeSelf!=live)eastNear.SetActive(live);
        }
    }
}
