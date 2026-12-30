using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Amherst {
    // Public-record ground pages (ground.bin, 'GWK1'). Same half-metre lattice
    // and size as the walk field. R asphalt, G concrete walk, B gravel: signed
    // distance, byte = 128 + 60 * metres, positive inside. A = authority.
    internal sealed class Groundwork {
        readonly Dictionary<Vector2Int,(int pos,int bytes)> directory=new();
        readonly string path;
        internal static Groundwork Load(string root){
            var file=Path.Combine(root,"ground.bin");
            if(!File.Exists(file)){Debug.LogError("AMHERST missing ground.bin");return null;}
            // The same pages with specks and saw-cut corners mended (tools/groundedge.sh).
            var mended=Path.Combine(root,"groundedge.bin");
            if(File.Exists(mended)){
                using var stamp=new BinaryReader(File.OpenRead(mended));
                stamp.BaseStream.Seek(-16,SeekOrigin.End);
                long houses=stamp.ReadInt64(),survey=stamp.ReadInt64();
                var fabric=Path.Combine(root,"fabric.bin");
                if(File.Exists(fabric)&&new FileInfo(fabric).Length!=houses)
                    Debug.LogWarning("AMHERST groundedge.bin has front paths for other houses: run tools/groundedge.sh again");
                if(survey==new FileInfo(file).Length)file=mended;
                else Debug.LogWarning("AMHERST groundedge.bin is for other ground: run tools/groundedge.sh again");
            }
            else Debug.LogError("AMHERST missing groundedge.bin");
            var pages=new Groundwork(file);
            Debug.Log($"AMHERST groundwork ready: {pages.directory.Count} pages from {Path.GetFileName(file)}");
            return pages;
        }
        Groundwork(string file){
            path=file;
            using var source=File.OpenRead(path);
            using var reader=new BinaryReader(source);
            if(reader.ReadUInt32()!=0x314b5747)throw new InvalidDataException("Expected GWK1");
            int count=reader.ReadInt32();
            long cursor=8L+count*12L;
            if(count<=0||cursor>source.Length)throw new InvalidDataException("Invalid ground count");
            for(int i=0;i<count;i++){
                var cell=new Vector2Int(reader.ReadInt16(),reader.ReadInt16());
                int pos=reader.ReadInt32(),bytes=reader.ReadInt32();
                if(pos!=cursor||bytes<=0||bytes>Aprons.Bytes+1024||(cursor+=bytes)>source.Length)
                    throw new InvalidDataException("Invalid ground page "+cell);
                directory.Add(cell,(pos,bytes));
            }
            // groundedge.bin ends with a 16 byte stamp.
            if(cursor!=source.Length&&cursor+16!=source.Length)throw new InvalidDataException("Incomplete ground index");
        }
        internal bool Has(Vector2Int cell)=>directory.ContainsKey(cell)||Rally21.In(cell)!=null||lake27!=null&&lake27.directory.ContainsKey(cell)||Heist29Page.Touches(cell)||Factions28Page.Touches(cell);
        // The pages of the lake north of the map, from a file of their own.
        Groundwork lake27;
        internal void Lake27Add(string root){
            var file=Path.Combine(root,"lake","surface.bin");
            if(File.Exists(file))lake27=new Groundwork(file);else Debug.LogError("AMHERST lake absent: no lake/surface.bin");
        }
        // Tile worker: inflate into the loaned buffer. The directory is read only.
        internal byte[] Read(Vector2Int cell,byte[] reuse){
            bool own=directory.TryGetValue(cell,out var page);
            if(lake27!=null&&lake27.directory.ContainsKey(cell)){
                if(!own)return lake27.Read(cell,reuse);
                // The old map's last row: the lake's part ends at the seam.
                var whole=Read(cell,page,reuse);var north=lake27.Read(cell,null);
                float top=WorldData.Origin(cell).y;
                Buffer.BlockCopy(north,0,whole,0,4*Aprons.Side*Mathf.Clamp(Mathf.FloorToInt((Lake27Data.Seam-top)*2)+1,0,Aprons.Side));
                return whole;
            }
            return own?Read(cell,page,reuse):Rally21Page.Blank(cell,reuse)??Factions28Page.Blank(cell,reuse)??Heist29Page.Blank(cell,reuse);
        }
        byte[] Read(Vector2Int cell,(int pos,int bytes) page,byte[] reuse){
            var buffer=reuse??new byte[Aprons.Bytes];
            using var file=File.OpenRead(path);
            file.Seek(page.pos,SeekOrigin.Begin);
            using var stream=new DeflateStream(file,CompressionMode.Decompress);
            for(int at=0;at<buffer.Length;){
                int amount=stream.Read(buffer,at,buffer.Length-at);
                if(amount<=0)throw new EndOfStreamException("Truncated ground page "+cell);
                at+=amount;
            }
            Campus10.Page(cell,buffer);
            return buffer;
        }

        static void TrimRims(byte[] page){
            const int side=Aprons.Side,reach=3;
            for(int z=0;z<side;z++)for(int x=0;x<side;x++){
                int k=4*(z*side+x);
                if(page[k+3]<128||page[k]>142||page[k+1]>142||page[k+2]>142)continue;
                bool limit=false;
                for(int dz=-reach;dz<=reach&&!limit;dz+=reach)for(int dx=-reach;dx<=reach;dx+=reach){
                    int nx=Mathf.Clamp(x+dx,0,side-1),nz=Mathf.Clamp(z+dz,0,side-1);
                    // 1 marks a sample trimmed by this pass, not a real limit.
                    byte a=page[4*(nz*side+nx)+3];
                    if(a<128&&a!=1){limit=true;break;}
                }
                if(limit)page[k+3]=1;
            }
        }

        // Downtown's kerbs and brick walks are hand built and its asphalt runs
        // wider than the surveyed edge: leave that block's ground as it was.
        static void KeepDowntown(byte[] page,Vector2 origin){
            const int side=Aprons.Side;
            if(origin.x>-285||origin.x+144<-470||origin.y>1765||origin.y+144<1225)return;
            for(int z=0;z<side;z++)for(int x=0;x<side;x++){
                if(KerbsideProps.Urban(origin+new Vector2((x-.5f)*.5f,(z-.5f)*.5f)))page[4*(z*side+x)+3]=0;
            }
        }

        // Both tiles sample the same cleaned boundary at a shared border.
        readonly Dictionary<Vector2Int,List<(Vector2 a,Vector2 b)>> view139Edges=new();
        internal void View139Edge(Vector2 a,Vector2 b){
            var lo=WorldData.Cell(Vector2.Min(a,b)-Vector2.one);
            var hi=WorldData.Cell(Vector2.Max(a,b)+Vector2.one);
            for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++){
                var cell=new Vector2Int(x,y);
                if(!view139Edges.TryGetValue(cell,out var edges))view139Edges[cell]=edges=new();
                edges.Add((a,b));
            }
        }
        internal bool View139Wear(Vector2 origin,ref byte[] wear){
            if(!view139Edges.TryGetValue(WorldData.Cell(origin+Vector2.one*72),out var edges))return false;
            const int side=GroundCut.Side;
            wear??=new byte[side*side];
            Array.Clear(wear,0,wear.Length);
            foreach(var (a,b) in edges){
                var low=Vector2Int.Max(Vector2Int.zero,Vector2Int.FloorToInt((Vector2.Min(a,b)-origin)*2)-Vector2Int.one);
                var high=Vector2Int.Min(Vector2Int.one*(side-1),Vector2Int.CeilToInt((Vector2.Max(a,b)-origin)*2)+Vector2Int.one);
                for(int y=low.y;y<=high.y;y++)for(int x=low.x;x<=high.x;x++){
                    float d=Kerb17.Away(origin+new Vector2(x,y)*.5f,a,b,out _);
                    int k=y*side+x;
                    if(d<.48f)wear[k]=Math.Max(wear[k],(byte)(255*(1-d/.48f)));
                }
            }
            return true;
        }

        // True when the page owns this point of the cell (metres from its origin).
        internal static bool Owns(byte[] page,Vector2 local,out int k){
            int x=1+Mathf.FloorToInt(local.x*2),z=1+Mathf.FloorToInt(local.y*2);
            k=0;
            if(page==null||(uint)x>=Aprons.Side||(uint)z>=Aprons.Side)return false;
            k=4*(z*Aprons.Side+x);
            return page[k+3]>=128;
        }
        // Any owned paving within 'margin' metres of the point.
        internal static bool Paved(byte[] page,Vector2 local,float margin){
            if(!Owns(page,local,out int k))return false;
            int edge=128-Mathf.RoundToInt(margin*60);
            return page[k]>=edge||page[k+1]>=edge||page[k+2]>=edge;
        }
    }

    public sealed partial class Neighborhood {
        // A tree root deep inside a surveyed drive, lot or walk.
        static bool GroundworkRoot(byte[] page,Vector2 local)=>Groundwork.Owns(page,local,out int k)&&(page[k]>=146||page[k+1]>=146);
        void GroundworkTrees(Block block,Vector2 origin){
            Rally21Attach(block,origin);
            var page=block.tile.ground;
            if(page==null)return;
            for(int i=block.grove.Count-1;i>=0;i--){
                if(block.grove[i].treeWell)continue;
                var m=block.grove[i].pose;
                if(GroundworkRoot(page,new Vector2(m.m03,-m.m23)-origin))block.grove.RemoveAt(i);
            }
        }
    }
}
