using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Amherst
{
    // R and G preserve curb shading and authored tree exclusions. B and A
    // encode signed distances to the town asphalt and concrete footprints.
    // Both fields and apron pages share a half-metre lattice and byte count.
    internal sealed class WalkFields
    {
        readonly Dictionary<Vector2Int,(int pos,int bytes)> directory=new();
        readonly string path;
        internal WalkFields(string root){
            path=Path.Combine(root,"walks.bin");
            using var file=File.OpenRead(path);
            using var reader=new BinaryReader(file);
            if(reader.ReadUInt32()!=0x31534b57)throw new InvalidDataException("Expected WKS1");
            int count=reader.ReadInt32();
            long cursor=8L+count*12L;
            if(count<=0||cursor>file.Length)throw new InvalidDataException("Invalid walk count");
            for(int i=0;i<count;i++){
                var cell=new Vector2Int(reader.ReadInt16(),reader.ReadInt16());
                int pos=reader.ReadInt32(),bytes=reader.ReadInt32();
                if(pos!=cursor||bytes<=0||bytes>Aprons.Bytes+1024||(cursor+=bytes)>file.Length)
                    throw new InvalidDataException("Invalid walk page "+cell);
                directory.Add(cell,(pos,bytes));
            }
            if(cursor!=file.Length)throw new InvalidDataException("Incomplete walk index");
        }
        public bool Has(Vector2Int cell)=>directory.ContainsKey(cell);
        public byte[] Read(Vector2Int cell,byte[] reuse){
            if(!directory.TryGetValue(cell,out var page))return null;
            var buffer=reuse??new byte[Aprons.Bytes];
            using var file=File.OpenRead(path);
            file.Seek(page.pos,SeekOrigin.Begin);
            using var stream=new DeflateStream(file,CompressionMode.Decompress);
            for(int at=0;at<buffer.Length;){
                int amount=stream.Read(buffer,at,buffer.Length-at);
                if(amount<=0)throw new EndOfStreamException("Truncated public walk "+cell);
                at+=amount;
            }
            if(stream.ReadByte()>=0)throw new InvalidDataException("Oversized public walk "+cell);
            return buffer;
        }
    }
}
