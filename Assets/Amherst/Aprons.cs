using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Amherst {
    // The compressed directory is shared. Tile workers inflate private
    // copies and the main thread reuses a single linear staging texture.
    internal sealed class Aprons {
        public const int Side=290,Bytes=Side*Side*4;
        readonly Dictionary<Vector2Int,int> offset=new Dictionary<Vector2Int,int>();
        readonly byte[] packed;
        internal Aprons(string root){
            packed=File.ReadAllBytes(Path.Combine(root,"aprons.bin"));
            using var r=new BinaryReader(new MemoryStream(packed));
            if(r.ReadUInt32()!=0x31445259)throw new InvalidDataException("Expected YRD1");
            while(r.BaseStream.Position<packed.Length){
                var key=new Vector2Int(r.ReadInt16(),r.ReadInt16());
                int len=r.ReadInt32();
                if(len<1||len>Bytes+1024||r.BaseStream.Position+len>packed.Length)
                    throw new InvalidDataException("Invalid street surface "+key);
                offset.Add(key,(int)r.BaseStream.Position);
                r.BaseStream.Position+=len;
            }
        }
        internal bool Has(Vector2Int key)=>offset.ContainsKey(key);
        internal byte[] Read(Vector2Int key,byte[] reuse){
            if(!offset.TryGetValue(key,out int pos))return null;
            int len=BitConverter.ToInt32(packed,pos-4);
            using var file=new MemoryStream(packed,pos,len,false);
            using var stream=new DeflateStream(file,CompressionMode.Decompress);
            var buffer=reuse??new byte[Bytes];
            for(int i=0;i<Bytes;){
                int n=stream.Read(buffer,i,Bytes-i);
                if(n==0)throw new EndOfStreamException("Truncated apron field "+key);
                i+=n;
            }
            return buffer;
        }

        // Jeffrey Lane's OSM spur terminates west of the central planting.
        // Use a closed two-way ring for pathfinding, reusing the old end IDs
        // and keeping the first approach node east of the lip unchanged.
        internal const int Jeffrey=652,Steps=20;
        internal static readonly Vector2 Center=new Vector2(-852.65f,3322.58f);
        internal static void Register(WorldData.Road road,JArray nodes){
            const int lip=21709,west=22043,top=21879,east=21539;
            int[] original={west,top,lip,east};
            if(road.name!="Jeffrey Lane"||road.widths==null||road.points.Length<5)
                throw new InvalidDataException("Review Jeffrey Lane source");
            for(int i=0;i<4;i++){
                var n=(JArray)nodes[original[i]];
                if(Vector2.Distance(road.points[i],new Vector2((float)n[0],(float)n[1]))>.02f ||
                    n.Count!=(i==0?3:4) || i<3&&((int)n[2]!=original[i+1]&&(int)n[n.Count-1]!=original[i+1]) ||
                    i>0&&((int)n[2]!=original[i-1]&&(int)n[n.Count-1]!=original[i-1]))
                    throw new InvalidDataException("Review Jeffrey turn topology");
            }
            var ids=new int[Steps];
            ids[0]=lip;ids[4]=top;ids[9]=west;
            for(int i=1;i<Steps;i++)if(ids[i]==0){ids[i]=nodes.Count;nodes.Add(new JArray());}
            int count=road.points.Length-2+Steps;
            var points=new Vector2[count];var widths=new float[count];
            Array.Copy(road.points,3,points,Steps+1,count-Steps-1);
            Array.Copy(road.widths,3,widths,Steps+1,count-Steps-1);
            for(int i=0;i<Steps;i++){
                float a=(-21-i*360f/Steps)*Mathf.Deg2Rad;
                var p=Center+new Vector2(8.11f*Mathf.Cos(a),7.78f*Mathf.Sin(a));
                points[i]=p;widths[i]=6.38f;
                var row=new JArray(p.x,p.y,ids[(i+Steps-1)%Steps],ids[(i+1)%Steps]);
                if(i==0)row.Add(east);
                nodes[ids[i]]=row;
            }
            points[Steps]=points[0];widths[Steps]=widths[0];
            road.points=points;road.widths=widths;
        }
        internal static int At(Vector2 v){
            int x=Mathf.Clamp(Mathf.FloorToInt(v.x*2)+1,0,Side-1);
            int z=Mathf.Clamp(Mathf.FloorToInt(v.y*2)+1,0,Side-1);
            return 4*(z*Side+x);
        }
    }
    public sealed partial class Neighborhood {
        Texture2D apronTexture;
        void BindAprons(Block block){
            var a=block.tile.aprons;
            groundMix.SetFloat("_HasAprons",a==null?0:1);
            if(a==null)return;
            if(apronTexture==null){
                apronTexture=new Texture2D(Aprons.Side,Aprons.Side,TextureFormat.RGBA32,false,true){
                    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
                };
                groundMix.SetTexture("_Aprons",apronTexture);
            }
            apronTexture.LoadRawTextureData(a);apronTexture.Apply(false,false);
        }
        void SetAprons(Block block,Vector2 origin){
            BindAprons(block);
            var a=block.tile.aprons;
            if(a==null)return;
            // Filter only after all generators finish. A removed root must
            // never alter the random sequence at the rest of the houses.
            for(int j=block.grove.Count-1;j>=0;j--){
                var m=block.grove[j].pose;
                var p=new Vector2(m.m03,-m.m23)-origin;
                if(p.x<-.25f||p.y<-.25f||p.x>144.25f||p.y>144.25f)continue;
                int k=Aprons.At(p);
                if((a[k]>=44&&a[k]<=224)||a[k+1]>=73||a[k+2]>=73||a[k+3]>=83)
                    block.grove.RemoveAt(j);
            }
        }
    }
}
