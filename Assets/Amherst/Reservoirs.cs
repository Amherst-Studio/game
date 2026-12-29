using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Lakes use one elevation. The river follows a shallow plane. Pages use
    // the global 3 m terrain grid, never on the camera or the visible cells.
    public sealed partial class Reservoirs
    {
        const int Width=218,Height=150,Side=48;
        internal sealed class Sector {
            public Vector3[] points;
            public int[] indices;
        }
        sealed class Page {
            public int body;
            public byte[] coast;
            public short[] riverGrade,streamLevel;
        }
        readonly float[] levels;
        readonly float riverSlope;
        int RiverId=>levels.Length-1;
        float Level(int id,float south)=>id==RiverId?levels[id]+riverSlope*south:levels[id];
        readonly Page[] index=new Page[Width*Height];
        internal readonly List<Sector> sectors=new List<Sector>();

        internal Reservoirs(string root){
            using var input=File.OpenRead(Path.Combine(root,"reservoirs.bin"));
            using var gz=new GZipStream(input,CompressionMode.Decompress);
            using var r=new BinaryReader(gz);
            if(r.ReadInt32()!=0x314B414C)throw new InvalidDataException("Lake header");
            int bodies=r.ReadInt32(),pages=r.ReadInt32(),count=r.ReadInt32();
            if(bodies<1||bodies>=255||pages<1||pages>index.Length||count<1||count>index.Length)
                throw new InvalidDataException("Lake counts");
            levels=new float[bodies+2];
            for(int i=1;i<=bodies;i++)levels[i]=r.ReadSingle();
            for(int j=0;j<pages;j++){
                int x=r.ReadInt16()+72,z=r.ReadInt16()+59,body=r.ReadByte();
                if((uint)x>=Width||(uint)z>=Height||body>bodies||index[x+z*Width]!=null)
                    throw new InvalidDataException("Lake page");
                var page=index[x+z*Width]=new Page{body=body};
                if(body!=0)continue;
                page.coast=r.ReadBytes(Side*Side*3);
                if(page.coast.Length!=Side*Side*3)throw new EndOfStreamException("Lake coast");
                for(int i=0;i<page.coast.Length;i+=3)
                    if(page.coast[i]>bodies)throw new InvalidDataException("Lake identity");
            }
            // Read large spans at once. Calling GZipStream once per float
            // would dominate the loading time on Apple Silicon.
            for(int k=0;k<count;k++){
                int body=r.ReadByte(),v=r.ReadInt32(),n=r.ReadInt32();
                if(body<1||body>bodies||v<3||v>65535||n%3!=0||n<3||n>v*9)
                    throw new InvalidDataException("Lake patch");
                var mesh=new Sector{points=new Vector3[v],indices=new int[n]};
                var data=r.ReadBytes(12*v);var ix=r.ReadBytes(2*n);
                if(data.Length!=12*v||ix.Length!=2*n)throw new EndOfStreamException("Lake geometry");
                for(int j=0;j<v;j++){
                    mesh.points[j]=new Vector3(BitConverter.ToSingle(data,j*12),levels[body],-BitConverter.ToSingle(data,j*12+4));
                }
                for(int j=0;j<n;j++){
                    int id=ix[j*2]|ix[j*2+1]<<8;
                    if(id>=v)throw new InvalidDataException("Lake index");
                    mesh.indices[j]=id;
                }
                sectors.Add(mesh);
            }
            if(gz.ReadByte()!=-1)throw new InvalidDataException("Extra water data");

            using var river=File.OpenRead(Path.Combine(root,"riverbanks.bin"));
            using var stream=new GZipStream(river,CompressionMode.Decompress);
            using var banks=new BinaryReader(stream);
            if(banks.ReadInt32()!=0x31564952)throw new InvalidDataException("River header");
            levels[RiverId]=banks.ReadSingle();
            riverSlope=banks.ReadSingle();
            int tiles=banks.ReadInt32(),meshes=banks.ReadInt32();
            if(!float.IsFinite(levels[RiverId])||!(riverSlope<0&&riverSlope>-.00012f)||
                tiles<1||tiles>index.Length||meshes<1||meshes>index.Length)
                throw new InvalidDataException("River profile");
            for(int k=0;k<tiles;k++)RiverPage(banks);
            for(int k=0;k<meshes;k++)RiverSector(banks);
            if(stream.ReadByte()!=-1)throw new InvalidDataException("Extra river data");

            using var file=File.OpenRead(Path.Combine(root,"streams.bin"));
            using var channels=new GZipStream(file,CompressionMode.Decompress);
            using var flow=new BinaryReader(channels);
            if(flow.ReadInt32()!=0x314B5242)throw new InvalidDataException("Stream header");
            int areas=flow.ReadInt32(),patches=flow.ReadInt32();
            if(areas<1||areas>index.Length||patches<1||patches>areas)
                throw new InvalidDataException("Stream counts");
            for(int k=0;k<areas;k++)StreamPage(flow);
            for(int k=0;k<patches;k++)RiverSector(flow,true);
            if(channels.ReadByte()!=-1)throw new InvalidDataException("Extra stream data");
        }

        // Smaller channels descend too quickly for a single river plane.
        // Levels are signed centimetres above the same local datum as the
        // terrain. The original road grade and bed are left in place.
        void StreamPage(BinaryReader reader){
            int x=reader.ReadInt16()+72,z=reader.ReadInt16()+59;
            if((uint)x>=Width||(uint)z>=Height||index[x+z*Width]!=null)
                throw new InvalidDataException("Stream page");
            const int nodes=Side*Side;
            var coast=reader.ReadBytes(nodes);
            var heights=reader.ReadBytes(nodes*2);
            if(coast.Length!=nodes||heights.Length!=nodes*2)throw new EndOfStreamException("Stream grid");
            var page=index[x+z*Width]=new Page{coast=new byte[nodes*3],streamLevel=new short[nodes]};
            Buffer.BlockCopy(heights,0,page.streamLevel,0,heights.Length);
            for(int i=0;i<nodes;i++)page.coast[i*3+1]=coast[i];
        }

        float StreamNode(int i,int j){
            var page=Find(i,j);
            if(page?.streamLevel==null)throw new InvalidDataException("Missing stream level");
            return page.streamLevel[Offset(i,j)/3]*.01f;
        }
        float StreamHeight(Vector2 p){
            float x=(p.x+10800)/3,z=(p.y+9300)/3;
            int i=(int)x,j=(int)z;
            float u=x-i,v=z-j;
            float a=StreamNode(i+1,j),b=StreamNode(i,j+1);
            return u+v<=1 ? StreamNode(i,j)*(1-u-v)+a*u+b*v :
                StreamNode(i+1,j+1)*(u+v-1)+a*(1-v)+b*(1-u);
        }

        void RiverPage(BinaryReader reader){
            int x=reader.ReadInt16()+72,z=reader.ReadInt16()+59;
            if((uint)x>=Width||(uint)z>=Height)throw new InvalidDataException("River page");
            int key=x+z*Width;
            var page=index[key];
            if(page!=null&&(page.body!=0||page.riverGrade!=null))
                throw new InvalidDataException("Overlapping river page");
            const int nodes=Side*Side;
            var shore=reader.ReadBytes(nodes);
            var grades=reader.ReadBytes(nodes*2);
            if(shore.Length!=nodes||grades.Length!=nodes*2)throw new EndOfStreamException("River bank");
            bool fresh=page==null;
            if(fresh)index[key]=page=new Page{coast=new byte[nodes*3]};
            page.riverGrade=new short[nodes];
            Buffer.BlockCopy(grades,0,page.riverGrade,0,grades.Length);
            for(int i=0;i<nodes;i++){
                int offset=i*3;
                // A few pages also contain the estuary. Retain its existing
                // surface, depth and collision mask throughout its shore band.
                if(!fresh&&(sbyte)page.coast[offset+1]>-127)continue;
                if(page.riverGrade[i]< -4400||page.riverGrade[i]>750)throw new InvalidDataException("River grade");
                page.coast[offset]=(sbyte)shore[i]>-127||page.riverGrade[i]!=0?(byte)RiverId:(byte)0;
                page.coast[offset+1]=shore[i];
            }
        }

        void RiverSector(BinaryReader reader,bool tributary=false){
            int v=reader.ReadInt32(),n=reader.ReadInt32();
            if(v<3||v>65535||n%3!=0||n<3||n>v*9)throw new InvalidDataException("River patch");
            var mesh=new Sector{points=new Vector3[v],indices=new int[n]};
            for(int j=0;j<v;j++){
                float x=reader.ReadSingle(),south=reader.ReadSingle();
                if(!float.IsFinite(x+south))throw new InvalidDataException("River position");
                float y=tributary?StreamHeight(new Vector2(x,south)):Level(RiverId,south);
                mesh.points[j]=new Vector3(x,y,-south);
            }
            for(int j=0;j<n;j++){
                int id=reader.ReadUInt16();
                if(id>=v)throw new InvalidDataException("River index");
                mesh.indices[j]=id;
            }
            sectors.Add(mesh);
        }

        public bool Nearby(Vector2Int cell){
            int x=cell.x+72,z=cell.y+59;
            return (uint)x<Width&&(uint)z<Height&&index[x+z*Width]!=null;
        }
        // i,j are the integer indices of the WorldData terrain lattice.
        Page Find(int i,int j){
            int x=i-144,z=j-268;
            if((uint)x>=Width*Side||(uint)z>=Height*Side)return null;
            return index[x/Side+z/Side*Width];
        }
        static int Offset(int i,int j)=>((i-144)%Side+(j-268)%Side*Side)*3;
        internal static bool AtIslets(float x,float z)=>
            (x>=2576&&x<=2619&&z>=-3797&&z<=-3753)||(x>=2700&&x<=2741&&z>=-3620&&z<=-3585);
        public float Shape(int i,int j,float y){
            var page=Find(i,j);
            if(page==null)return y;
            if(page.body!=0)return levels[page.body]-2.2f;
            var raw=page.coast;
            int offset=Offset(i,j),id=raw[offset];
            if(id==RiverId)return y+page.riverGrade[offset/3]*.001f;
            if(id==0||raw[offset+2]==0)return y;
            float d=(sbyte)raw[offset+1]*.1f,level=levels[id];
            // The subaqueous slope is an art choice. The upper bank fades
            // back to measured topography. Road triangles retain their grade.
            float cut=d>=0 ? level-Mathf.Min(2.2f,.09f+d*.235f) :
                Mathf.Lerp(level-d*.22f,Mathf.Max(y,level+Mathf.Min(.65f,-d*.096f)),
                    Mathf.SmoothStep(0,1,(-d-1.4f)/5.2f));
            // The two very small islands are flat water in the six-metre
            // DEM. Supply dry relief within the mapped outlines only.
            if(id==1&&d<0&&AtIslets(i*3-10800,j*3-9300))
                cut=Mathf.Max(cut,level+Mathf.Min(.97f,-d*.139f));
            float blend=(raw[offset+2]/255f)*Mathf.Clamp01((d+12.7f)/2.7f);
            return y+(cut-y)*blend;
        }
        float Node(int i,int j){
            var page=Find(i,j);
            if(page==null)return -12.7f;
            if(page.body!=0)return 12.7f;
            return (sbyte)page.coast[Offset(i,j)+1]*.1f;
        }
        // The exact same diagonal split as WorldData.Height.
        public float Distance(Vector2 p){
            float x=(p.x+10800)/3,z=(p.y+9300)/3;
            int i=(int)x,j=(int)z;float u=x-i,v=z-j;
            if(u==0&&v==0)return Node(i,j);
            float a=Node(i+1,j),b=Node(i,j+1);
            return u+v<=1 ? Node(i,j)*(1-u-v)+a*u+b*v :
                Node(i+1,j+1)*(u+v-1)+a*(1-v)+b*(1-u);
        }
    }
    public sealed partial class Neighborhood
    {
        readonly List<Mesh> openWater=new List<Mesh>();
        // Shared world-space mapping keeps ripples continuous across streamed tile seams.
        static void WaterFrame(Mesh mesh,IList<Vector3> points){
            var uv=new Vector2[points.Count];
            var normals=new Vector3[points.Count];
            var tangents=new Vector4[points.Count];
            for(int i=0;i<points.Count;i++){
                uv[i]=new Vector2(points[i].x,points[i].z)/6;
                normals[i]=Vector3.up;
                tangents[i]=new Vector4(1,0,0,-1);
            }
            mesh.uv=uv;mesh.normals=normals;mesh.tangents=tangents;
        }
        void ReservoirSurfaces(){
            foreach(var data in Data.lakes.sectors){
                var wet=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,vertices=data.points,triangles=data.indices};
                WaterFrame(wet,data.points);
                wet.RecalculateBounds();wet.UploadMeshData(false);
                var face=Make(transform,"Reservoir · open water",wet,lake);face.GetComponent<MeshRenderer>().Unbounced();
                face.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                WaterRegister(face,Vector2.zero);
                openWater.Add(wet);
            }
            Data.lakes.sectors.Clear();
        }
        // Low shrubs and rushes form broken patches at the waterline.
        // Do not cover the open, engineered slope by the Winsor turnaround.
        void Lakeside(Block block,Vector2 origin,Vector2[] depth){
            var random=new System.Random(block.tile.cell.x*5683+block.tile.cell.y*3109);
            float R()=>(float)random.NextDouble();
            foreach(var spot in new[]{new Vector2(2597.6f,-3772.9f),new Vector2(2722.5f,-3601.5f)}){
                if(WorldData.Cell(spot)!=block.tile.cell)continue;
                for(int n=0;n<48;n++){
                    Vector2 p=spot+new Vector2(16*R()-8,19*R()-9.5f);
                    if(Data.lakes.Distance(p)>-1.2f)continue;
                    float w=.21f+R()*.19f;
                    block.Add(6+random.Next(6),Matrix4x4.TRS(Data.World(p,-.19f),Quaternion.Euler(0,360*R(),0),
                        new Vector3(w,n<3?.405f:.09f+.13f*R(),w)));
                }
            }
            for(int j=0;j<48;j++)for(int i=0;i<48;i++){
                float d=depth[j*49+i].x;
                if(d>3||d< -10)continue;
                var p=origin+new Vector2((i+R())*3,(j+R())*3);
                float bank=-Data.lakes.Distance(p);
                if(bank<.42f||bank>7.7f)continue;
                if(p.x>13700&&p.x<14411&&p.y>11509)continue;
                var road=Data.Nearest(block.tile,p);
                if(road.distance<road.width+1.4f)continue;
                float group=Mathf.PerlinNoise(p.x*.057f,p.y*.057f);
                if(group+R()*.56f<.51f)continue;
                if(bank>2.7f){
                    if(group<.5f||R()>.57f)continue;
                    float spread=.15f+.24f*R();
                    block.Add(6+random.Next(5),Matrix4x4.TRS(Data.World(p,-.37f),
                        Quaternion.Euler(0,360*R(),0),new Vector3(spread,.065f+.085f*R(),spread*.88f)));
                }else for(int k=0;k<3;k++){
                    var q=p+new Vector2(R()-.5f,R()-.5f)*1.47f;
                    if(Data.lakes.Distance(q)>-.1f)continue;
                    float scale=.065f+R()*.053f;
                    block.Frond(random.Next(6),Matrix4x4.TRS(Data.World(q,-.085f),
                        Quaternion.Euler(0,360*R(),0),new Vector3(scale,scale*1.38f,scale)));
                }
            }
        }
    }
}
