using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

// The ten walk-in rooms: what tools/rooms19/pack.py writes, and reading it. Nothing here touches the scene, so the
// mesh can be read on a worker thread.
namespace Amherst
{
    [Serializable] class Rooms19Book { public Rooms19Room[] rooms; }
    [Serializable] class Rooms19Hours { public float open,close; }
    [Serializable] class Rooms19Hole { public float[] p; }
    [Serializable] class Rooms19Box { public float x,y,hx,hy,z0,z1,yaw; }
    [Serializable] class Rooms19Spot { public float x,y,z,yaw;public bool sit,staff;public string does; }
    [Serializable] class Rooms19Goods { public string name;public float price; }
    [Serializable] class Rooms19Action { public string verb,label,service,item,activity;public float x,y,yaw;public Rooms19Goods[] goods; }
    [Serializable] class Rooms19Lamp { public float x,y,z,r,g,b,lumen,range,cone;public float[] aim; }
    [Serializable] class Rooms19Story { public float x,y,z;public string text; }
    [Serializable] class Rooms19Entry { public string name;public float x,y,heading,floor; }

    // Room frame: metres, origin at the middle of the door on the outer face of the wall, at floor height.
    // +X right of somebody walking in, +Y into the building, +Z up. In Unity: (x, z, y) under a root turned by heading.
    [Serializable] class Rooms19Room
    {
        public string name,title,kind,record,doorType;
        public float x,y,heading,floor,height,doorWidth,doorHeight,spawnX,spawnY,spawnYaw;
        public bool lift;
        public Rooms19Hours[] hours;
        public float[] outline,walk;
        public Rooms19Hole[] holes;
        public Rooms19Box[] boxes;
        public Rooms19Spot[] spots;
        public Rooms19Action[] actions;
        public Rooms19Lamp[] lights;
        public Rooms19Story[] stories;
        public Rooms19Entry[] entries;

        Vector2 Right(){float a=heading*Mathf.Deg2Rad;return new Vector2(Mathf.Cos(a),Mathf.Sin(a));}
        Vector2 Into(){float a=heading*Mathf.Deg2Rad;return new Vector2(Mathf.Sin(a),-Mathf.Cos(a));}
        public Vector2 Map(float lx,float ly)=>new Vector2(x,y)+Right()*lx+Into()*ly;
        public Vector2 Local(Vector2 map){var d=map-new Vector2(x,y);return new Vector2(Vector2.Dot(d,Right()),Vector2.Dot(d,Into()));}

        public static bool InRing(float[] p,float px,float py){
            bool inside=false;
            for(int i=0,j=p.Length-2;i<p.Length;j=i,i+=2){
                float ax=p[i],ay=p[i+1],bx=p[j],by=p[j+1];
                if((ay>py)!=(by>py)&&px<(bx-ax)*(py-ay)/(by-ay)+ax)inside=!inside;
            }
            return inside;
        }
        public static float ToRing(float[] p,float px,float py){
            float best=float.MaxValue;var q=new Vector2(px,py);
            for(int i=0,j=p.Length-2;i<p.Length;j=i,i+=2){
                var a=new Vector2(p[j],p[j+1]);var ab=new Vector2(p[i],p[i+1])-a;
                float t=Mathf.Clamp01(Vector2.Dot(q-a,ab)/Mathf.Max(ab.sqrMagnitude,1e-6f));
                best=Mathf.Min(best,(a+ab*t-q).magnitude);
            }
            return best;
        }
        // Inside a turned box grown by 'grow'.
        public static bool InBox(Rooms19Box b,float px,float py,float grow){
            float a=b.yaw*Mathf.Deg2Rad,c=Mathf.Cos(a),s=Mathf.Sin(a),dx=px-b.x,dy=py-b.y;
            return Mathf.Abs(dx*c+dy*s)<b.hx+grow&&Mathf.Abs(-dx*s+dy*c)<b.hy+grow;
        }
        // Where the middle of a person can be: the walk outline without its holes, clear of the boxes.
        public bool Walkable(float px,float py){
            if(!InRing(walk,px,py))return false;
            if(holes!=null)foreach(var h in holes)if(InRing(h.p,px,py))return false;
            foreach(var b in boxes)if(b.z0<1.5f&&b.z1>.25f&&InBox(b,px,py,0))return false;
            return true;
        }
        // May the camera be here? Inside the walls and in no box at this height.
        public bool Airy(float px,float py,float pz){
            if(!InRing(outline,px,py)||ToRing(outline,px,py)<.11f||pz>height-.12f||pz<.15f)return false;
            foreach(var b in boxes)if(pz>b.z0-.08f&&pz<b.z1+.08f&&InBox(b,px,py,.09f))return false;
            return true;
        }
        public bool Open(float hour){
            foreach(var h in hours)if(hour>=h.open&&hour<h.close)return true;
            return false;
        }
        public float OpensAt(float hour){
            float best=99,at=hours[0].open;
            foreach(var h in hours){
                if(h.open<.01f)continue;                        // the after-midnight tail of an evening
                float wait=Mathf.Repeat(h.open-hour,24);
                if(wait<best){best=wait;at=h.open;}
            }
            return at;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Rooms19Vertex
    {
        public Vector3 pos;
        public uint normal,tangent;          // SNorm8 x 4
        public ushort r,g,b,a;               // linear, the baked shade multiplied in
        public Vector2 uv;
        public static readonly VertexAttributeDescriptor[] Layout={
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.SNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm16,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2)};
    }
    sealed class Rooms19Part
    {
        public int kind;
        public Rooms19Vertex[] vertices;
        public int[] indices;
        public Bounds bounds;
    }
    static class Rooms19File
    {
        // The kinds of part, as pack.py numbers them.
        public const int Paint=0,Gloss=1,Metal=2,Chrome=3,Leaf=4,Grain=5,Boards=6,Tile=7,Tin=8,Weave=9,Plaster=10,Brick=11,
            Concrete=12,Print=13,Sign=14,Decal=15,Pane=16,Mirror=17,Glow=18,Kinds=19;

        public static Rooms19Part[] Read(string path){
            using var raw=new MemoryStream();
            using(var file=File.OpenRead(path))using(var gz=new GZipStream(file,CompressionMode.Decompress))gz.CopyTo(raw);
            raw.Position=0;
            using var r=new BinaryReader(raw);
            if(r.ReadUInt32()!=0x39314D52||r.ReadInt32()!=1)throw new InvalidDataException("Expected RM19 "+path);
            var parts=new Rooms19Part[r.ReadInt32()];
            for(int p=0;p<parts.Length;p++){
                var part=parts[p]=new Rooms19Part{kind=r.ReadByte()};
                int v=r.ReadInt32(),n=r.ReadInt32();
                var vert=part.vertices=new Rooms19Vertex[v];
                Vector3 lo=Vector3.one*1e9f,hi=-lo;
                for(int i=0;i<v;i++){
                    var at=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    vert[i].pos=at;lo=Vector3.Min(lo,at);hi=Vector3.Max(hi,at);
                }
                for(int i=0;i<v;i++)vert[i].normal=r.ReadUInt32();
                for(int i=0;i<v;i++)vert[i].tangent=r.ReadUInt32();
                for(int i=0;i<v;i++)vert[i].uv=new Vector2(r.ReadSingle(),r.ReadSingle());
                for(int i=0;i<v;i++){vert[i].r=r.ReadUInt16();vert[i].g=r.ReadUInt16();vert[i].b=r.ReadUInt16();vert[i].a=r.ReadUInt16();}
                part.indices=new int[n];
                var bytes=r.ReadBytes(n*4);
                Buffer.BlockCopy(bytes,0,part.indices,0,bytes.Length);
                part.bounds.SetMinMax(lo,hi);
            }
            return parts;
        }
    }
}
