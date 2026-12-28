using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The lake's houses, docks and small things: a page file of their own (lake/fabric.bin, lake/kit.bin) in the format of
// the town's fabric, put behind it at load. The town's two files stay byte for byte as they are; from here on the same
// reader, materials and kit pieces serve both.
namespace Amherst {
    // What a cell of the second file needs: its file, where its colours begin in the palette, its pieces by number.
    sealed class Lake27Pages {internal string path;internal int paint;internal int[] kits;}
    sealed partial class FabricData {
        void Lake27Add(string folder){
            string file=Path.Combine(folder,"fabric.bin"),pieces=Path.Combine(folder,"kit.bin");
            if(!File.Exists(file)||!File.Exists(pieces)){Debug.LogError("AMHERST lake absent: no lake/fabric.bin");return;}
            using var r=new BinaryReader(File.OpenRead(file));
            if(r.ReadUInt32()!=0x32464b4c)throw new InvalidDataException("Expected LKF2");
            int before=palette.Length,colours=r.ReadInt32();
            if(before+colours>32768)throw new InvalidDataException("No room in the palette for the lake");
            Array.Resize(ref palette,before+colours);
            for(int i=before;i<palette.Length;i++)palette[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
            var own=ReadKit(pieces);
            foreach(var kit in own)foreach(var shape in kit.lods)
                for(int i=0;i<shape.colour.Length;i++)if(shape.colour[i]<65532)shape.colour[i]=(ushort)(shape.colour[i]+before);
            int first=kits.Length;
            Array.Resize(ref kits,first+own.Length);own.CopyTo(kits,first);
            var pages=new Lake27Pages{path=file,paint=before,kits=new int[r.ReadByte()]};
            for(int i=0;i<pages.kits.Length;i++){
                string name=System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
                int at=Array.FindIndex(kits,k=>k.name==name);
                if(at<0)throw new InvalidDataException("No kit piece "+name+" for the lake");
                pages.kits[i]=at;
            }
            int nb=r.ReadInt32(),nc=r.ReadInt32(),packed=r.ReadInt32(),raw=r.ReadInt32(),from=buildings.Length;
            using var d=new BinaryReader(new MemoryStream(Inflate(r.ReadBytes(packed),packed,new byte[raw],raw)));
            Array.Resize(ref buildings,from+nb);
            for(int i=from;i<buildings.Length;i++){
                var b=buildings[i]=new FabricBuilding();
                var origin=new Vector2(d.ReadSingle(),d.ReadSingle());
                b.datum=d.ReadSingle();b.cell=WorldData.Cell(origin);b.anchors=Array.Empty<Vector2>();
                int corners=d.ReadUInt16();
                // The small things of a cell are one body without walls.
                if(corners==0){b.ring=new[]{origin,origin+new Vector2(.01f,0),origin+new Vector2(0,.01f)};b.Box();continue;}
                b.ring=new Vector2[corners];
                for(int k=0;k<corners;k++)b.ring[k]=origin+new Vector2(d.ReadSingle(),d.ReadSingle());
                b.Box();
                var lo=WorldData.Cell(b.lo-Vector2.one*24);var hi=WorldData.Cell(b.hi+Vector2.one*24);
                for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++){
                    var key=new Vector2Int(x,y);
                    if(!touch.TryGetValue(key,out var list))touch[key]=list=new List<int>();
                    list.Add(i);
                }
            }
            for(int i=0;i<nc;i++){
                var key=new Vector2Int(d.ReadInt16(),d.ReadInt16());
                cells.Add(key,new FabricCell{lake27=pages,first=from+d.ReadInt32(),count=d.ReadUInt16(),
                    nearAt=d.ReadUInt32(),nearPacked=d.ReadUInt32(),nearRaw=d.ReadUInt32(),
                    farAt=d.ReadUInt32(),farPacked=d.ReadUInt32(),farRaw=d.ReadUInt32()});
            }
            Debug.Log($"AMHERST lake fabric: {nb} bodies in {nc} cells, {own.Length} pieces of its own, {colours} colours");
        }
    }
    public sealed partial class Neighborhood {
        // Things of the lake are solid by their own outlines (lake/solids.bin), not by every triangle.
        static bool Lake27Piece(FabricKit kit)=>kit.name.StartsWith("lake_",StringComparison.Ordinal);
    }
}
