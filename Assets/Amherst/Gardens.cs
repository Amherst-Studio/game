using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Amherst {
    internal sealed class Gardens {
        internal const int Side=146;
        internal readonly byte[][] boxes=new byte[3][];
        readonly Dictionary<Vector2Int,int> offset=new Dictionary<Vector2Int,int>();
        readonly byte[] packed;
        internal sealed class Page {
            public readonly byte[] bed=new byte[Side*Side*2];
            public readonly (byte id,Vector2 p,float a)[] props;
            public Page(int n){props=new (byte,Vector2,float)[n];}
        }
        internal Gardens(string root){
            packed=File.ReadAllBytes(Path.Combine(root,"gardens.bin"));
            using var r=new BinaryReader(new MemoryStream(packed));
            if(r.ReadUInt32()!=0x314e4447)throw new InvalidDataException("Expected GDN1");
            for(int i=0;i<3;i++){
                int bytes=r.ReadInt32();
                if(bytes<72||bytes%72!=0||bytes>1024*1024)throw new InvalidDataException("Mailbox mesh size");
                boxes[i]=r.ReadBytes(bytes);
            }
            while(r.BaseStream.Position<packed.Length){
                var key=new Vector2Int(r.ReadInt16(),r.ReadInt16());
                int len=r.ReadInt32(),count=r.ReadInt32();
                if(len<1||count<0||count>300||r.BaseStream.Position+len>packed.Length)
                    throw new InvalidDataException("Invalid garden page "+key);
                offset.Add(key,(int)r.BaseStream.Position);
                r.BaseStream.Position+=len;
            }
        }
        internal Page Read(Vector2Int key){
            if(!offset.TryGetValue(key,out int pos))return null;
            int len=BitConverter.ToInt32(packed,pos-8),n=BitConverter.ToInt32(packed,pos-4);
            using var file=new MemoryStream(packed,pos,len,false);
            using var stream=new DeflateStream(file,CompressionMode.Decompress);
            using var r=new BinaryReader(stream);
            var page=new Page(n);
            for(int i=0;i<page.bed.Length;){
                int size=stream.Read(page.bed,i,page.bed.Length-i);
                if(size==0)throw new EndOfStreamException("Truncated garden "+key);
                i+=size;
            }
            for(int i=0;i<n;i++){
                byte id=r.ReadByte();
                var p=new Vector2(r.ReadSingle(),r.ReadSingle());
                if((id>2&&(id<44||id>=50))||WorldData.Cell(p)!=key)throw new InvalidDataException("Garden placement "+key);
                page.props[i]=(id,p,r.ReadSingle());
            }
            return page;
        }
    }
    public sealed partial class Neighborhood {
        int postKit;
        void AddGardenKit(WorldData geo){
            postKit=models.Count;
            foreach(var raw in geo.gardens.boxes)models.Add(ToMesh(raw));
        }
        void FitGarden(Block block){
            var page=block.tile.garden;
            block.mown=page?.bed;
            if(page==null)return;
            foreach(var (id,p,a) in page.props){
                bool car=id>=44;
                // Reuse the street car state when the player returns to this tile.
                if(car&&Street13Gone(p))continue;
                var half=car?new Vector2(1,id==47?2.53f:2.43f):new Vector2(.18f,.4f);
                block.tile.houses.Add(new WorldData.Footprint{
                    low=car,center=p,half=half,cos=Mathf.Cos(a),sin=Mathf.Sin(a),poly=Array.Empty<Vector2>()});
                var turn=car?Data.Orientation(p,a):Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
                block.Add(car?id:postKit+id,Matrix4x4.TRS(Data.World(p,car?.012f:0),turn,Vector3.one));
            }
            block.tile.garden=null;
        }
    }
}
