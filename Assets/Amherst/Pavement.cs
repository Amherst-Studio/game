using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    // Compressed, immutable packets. Tile jobs inflate only their own
    // paint and condition data. The elevation and collision grids are shared.
    public sealed class Pavement {
        public const int Side=146,FieldBytes=Side*Side*4,YardSide=290,YardBytes=YardSide*YardSide*4;
        readonly Dictionary<Vector2Int,int> offsets=new Dictionary<Vector2Int,int>();
        readonly byte[] pack;
        public sealed class Section {
            public byte[] field,frontage;
            public Vector3[] vertices;
            public Vector2[] uv,detail;
            public Vector4[] tangents;
            public int[] index;
        }
        public Pavement(string root){
            pack=File.ReadAllBytes(Path.Combine(root,"surface.bin"));
            using(var r=new BinaryReader(new MemoryStream(pack))){
                if(r.ReadUInt32()!=0x32494350)throw new InvalidDataException("Expected PCI2");
                while(r.BaseStream.Position<pack.Length){
                    var key=new Vector2Int(r.ReadInt16(),r.ReadInt16());
                    int length=r.ReadInt32(),mesh=r.ReadInt32(),yard=r.ReadInt32();
                    if(length<1||r.BaseStream.Position+length>pack.Length||mesh<0||mesh%24!=0||mesh>1<<20||(yard!=0&&yard!=YardBytes))
                        throw new InvalidDataException("Invalid pavement tile "+key);
                    offsets.Add(key,(int)r.BaseStream.Position);
                    r.BaseStream.Position+=length;
                }
            }
        }
        [System.ThreadStatic] static byte[] rawScratch;
        static int Word(byte[] a,int k)=>a[k]+256*a[k+1];
        static int ReadExact(Stream stream,byte[] buffer,int count){
            int total=0;
            while(total<count){
                int n=stream.Read(buffer,total,count-total);
                if(n==0)break;
                total+=n;
            }
            return total;
        }
#if AMHERST_TESTS
        internal int Alloc343Bytes(Vector2Int key)=>offsets.TryGetValue(key,out int pos)?System.BitConverter.ToInt32(pack,pos-8):-1;
#endif
        public Section Load(Vector2Int key,WorldData data){
            if(!offsets.TryGetValue(key,out int pos))return null;
            int length=System.BitConverter.ToInt32(pack,pos-12),bytes=System.BitConverter.ToInt32(pack,pos-8);
            int yard=System.BitConverter.ToInt32(pack,pos-4);
            var s=new Section{field=new byte[FieldBytes]};
            byte[] raw=null;
            int fieldRead,rawRead=0;
            using(var source=new MemoryStream(pack,pos,length,false))
            using(var stream=new DeflateStream(source,CompressionMode.Decompress)){
                fieldRead=ReadExact(stream,s.field,FieldBytes);
                if(yard>0){
                    s.frontage=new byte[yard];
                    if(ReadExact(stream,s.frontage,yard)!=yard)throw new EndOfStreamException("Short yard field");
                }
                if(bytes>0){
                    // Reuse a per-thread scratch buffer because raw dies as soon as Load finishes.
                    raw=rawScratch;
                    if(raw==null||raw.Length<bytes){
                        int capacity=raw==null?bytes:System.Math.Max(bytes,System.Math.Min(1<<20,raw.Length*2));
                        rawScratch=raw=new byte[capacity];
                    }
                    rawRead=ReadExact(stream,raw,bytes);
                }
            }
            if(fieldRead!=FieldBytes||rawRead!=bytes)throw new EndOfStreamException("Short pavement field");
            if(bytes==0)return s;
            int n=bytes/8;
            var origin=WorldData.Origin(key);
            s.vertices=new Vector3[n];s.uv=new Vector2[n];s.detail=new Vector2[n];
            s.tangents=new Vector4[n];s.index=new int[n];
            for(int i=0,k=0;i<n;i++,k+=8){
                var local=new Vector2(Word(raw,k),Word(raw,k+2))/450f;
                // Get above the terrain but stay below white and yellow
                // paint (12 mm). Both surfaces use the same triangulation.
                s.vertices[i]=data.World(origin+local,.0055f);
                s.detail[i]=local/144f;
                s.uv[i]=new Vector2(Word(raw,k+4),Word(raw,k+6))/65535f;
                s.tangents[i]=new Vector4(1,0,0,1);
                s.index[i]=i;
            }
            return s;
        }
    }
    public sealed partial class Neighborhood {
        Material asphaltWork;
        void InitPavement()=>asphaltWork=new Material(Resources.Load<Material>("RoadRepairs"));
        void AttachPavement(Block block){
            var s=block.tile.repairs;
            if(s==null)return;
            block.tile.repairs=null;
            if(s.vertices==null)return;
            var m=block.repairs=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="Asphalt overlay",vertices=s.vertices,triangles=s.index,
                uv=s.uv,uv2=s.detail,tangents=s.tangents};
            m.RecalculateNormals();m.RecalculateBounds();m.UploadMeshData(true);
            var shape=Make(block.root.transform,"Surface repairs",m,asphaltWork);
            shape.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
