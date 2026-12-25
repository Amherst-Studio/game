using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Amherst {
    // The UMass campus ground: smoothed banks (height offsets on the 3 m terrain
    // vertices), paving taken off steep grass, and flights of steps where walks
    // climb. All of it is in StreamingAssets/Amherst/campus10.bin, made offline.
    // Off with -nocampus10, and in classic runs.
    internal static class Campus10 {
        internal struct Seg{public float a,b,za,zb;public bool tread;}
        internal sealed class Flight{
            public float width,rise,length;
            public Vector2[] q;public float[] s;
            public Seg[] segs;
            public Vector2 lo,hi;
            public float firstNose,lastNose;
        }
        static short[] delta;
        static int i0,j0,ni,nj;
        static readonly Dictionary<Vector2Int,byte[]> packed=new();
        static readonly Dictionary<Vector2Int,byte[]> masks=new();
        static readonly Dictionary<Vector2Int,List<Flight>> near=new();
        internal static readonly List<Flight> Flights=new();
        internal static bool On;

        // Kept lawn: the campus, away from water and unmown banks.
        static readonly Vector2 Middle=new Vector2(-1155,83);
        internal static bool Lawn(WorldData data,Vector2 p){
            if(!On||(p-Middle).sqrMagnitude>760*760)return false;
            if(data.lakes.Nearby(WorldData.Cell(p))&&data.lakes.Distance(p)>-5)return false;
            float x=data.Height(p+Vector2.right*1.5f)-data.Height(p-Vector2.right*1.5f);
            float y=data.Height(p+Vector2.up*1.5f)-data.Height(p-Vector2.up*1.5f);
            return x*x+y*y<.8f;
        }

        internal static void Load(string root){
            On=false;Shader.SetGlobalFloat("_Campus10",0);delta=null;packed.Clear();masks.Clear();near.Clear();Flights.Clear();
            var file=Path.Combine(root,"campus10.bin");
            if(Valley.Off("campus10")||!File.Exists(file))return;
            using var r=new BinaryReader(File.OpenRead(file));
            if(r.ReadUInt32()!=0x41303143||r.ReadInt32()!=1)throw new InvalidDataException("Expected C10A");
            i0=r.ReadInt32();j0=r.ReadInt32();ni=r.ReadInt32();nj=r.ReadInt32();
            var raw=r.ReadBytes(ni*nj*2);
            var d=new short[ni*nj];
            Buffer.BlockCopy(raw,0,d,0,raw.Length);
            int cells=r.ReadInt32();
            for(int k=0;k<cells;k++){
                var key=new Vector2Int(r.ReadInt16(),r.ReadInt16());
                // Unpacked here, once: tile workers only read.
                var page=new byte[Aprons.Side*Aprons.Side];
                using(var z=new DeflateStream(new MemoryStream(r.ReadBytes(r.ReadInt32())),CompressionMode.Decompress))
                    for(int at=0;at<page.Length;){
                        int n=z.Read(page,at,page.Length-at);
                        if(n<=0)throw new EndOfStreamException("campus10 page "+key);
                        at+=n;
                    }
                masks[key]=page;
            }
            int count=r.ReadInt32();
            for(int k=0;k<count;k++){
                var f=new Flight{width=r.ReadSingle(),rise=r.ReadSingle()};
                int points=r.ReadInt32(),parts=r.ReadInt32();
                f.q=new Vector2[points];f.s=new float[points];f.segs=new Seg[parts];
                f.lo=Vector2.one*1e9f;f.hi=-f.lo;
                for(int i=0;i<points;i++){
                    f.q[i]=new Vector2(r.ReadSingle(),r.ReadSingle());f.s[i]=r.ReadSingle();
                    f.lo=Vector2.Min(f.lo,f.q[i]);f.hi=Vector2.Max(f.hi,f.q[i]);
                }
                for(int i=0;i<parts;i++)f.segs[i]=new Seg{a=r.ReadSingle(),b=r.ReadSingle(),za=r.ReadSingle(),zb=r.ReadSingle(),tread=r.ReadInt32()!=0};
                f.length=f.s[points-1];
                f.firstNose=f.lastNose=-1;
                foreach(var s in f.segs)if(s.tread){if(f.firstNose<0)f.firstNose=s.a;f.lastNose=s.a;}
                Flights.Add(f);
                var a=WorldData.Cell(f.lo-Vector2.one*4);var b=WorldData.Cell(f.hi+Vector2.one*4);
                for(int x=a.x;x<=b.x;x++)for(int y=a.y;y<=b.y;y++){
                    var key=new Vector2Int(x,y);
                    if(!near.TryGetValue(key,out var list))near[key]=list=new List<Flight>(4);
                    list.Add(f);
                }
            }
            delta=d;On=true;Shader.SetGlobalFloat("_Campus10",1);
        }

        // Metres added to terrain vertex (i,j) of the 3 m grid.
        internal static float Delta(int i,int j){
            if(delta==null)return 0;
            i-=i0;j-=j0;
            return (uint)i<(uint)ni&&(uint)j<(uint)nj?delta[j*ni+i]*.001f:0;
        }
        // The offset at a map point, on the same triangles as the ground.
        internal static float Offset(Vector2 p){
            if(delta==null)return 0;
            float x=(p.x+10800)/3f,z=(p.y+9300)/3f;
            int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(z);float u=x-i,v=z-j;
            float a=Delta(i+1,j),b=Delta(i,j+1);
            return u+v<=1?a*u+b*v+Delta(i,j)*(1-u-v):a*(1-v)+b*(1-u)+Delta(i+1,j+1)*(u+v-1);
        }

        // Tile worker: repaint the ground page.
        internal static void Page(Vector2Int cell,byte[] page){
            if(!On||!masks.TryGetValue(cell,out var mask))return;
            for(int k=0;k<mask.Length;k++){
                byte m=mask[k];
                if(m==0)continue;
                page[4*k]=104;page[4*k+1]=m==1?(byte)200:(byte)104;page[4*k+2]=104;page[4*k+3]=255;
            }
        }

        // Baked trees and props keep their footing; no tree stands in a flight.
        internal static void Seat(JArray instances){
            if(!On||instances==null)return;
            for(int i=instances.Count-1;i>=0;i--){
                var it=instances[i];
                int id=(int)it[0];
                var p=new Vector2((float)it[1],(float)it[3]);
                if(id>=6&&id<24&&Nearest(p,1f,out _,out _,out _)){instances.RemoveAt(i);continue;}
                float d=Offset(p);
                if(d!=0)it[2]=(float)it[2]+d;
            }
        }

        // The flight whose strip (half width plus margin) holds p.
        internal static bool Nearest(Vector2 p,float margin,out Flight flight,out float along,out float across){
            flight=null;along=across=0;
            if(!On||!near.TryGetValue(WorldData.Cell(p),out var list))return false;
            float best=1e9f;
            foreach(var f in list){
                float reach=f.width*.5f+margin;
                if(p.x<f.lo.x-reach||p.x>f.hi.x+reach||p.y<f.lo.y-reach||p.y>f.hi.y+reach)continue;
                // A flight stops square at its ends: later segments must not reach back round them.
                int n=f.q.Length;
                if(Vector2.Dot(p-f.q[0],f.q[1]-f.q[0])<0&&(p-f.q[0]).sqrMagnitude<(reach+2)*(reach+2))continue;
                if(Vector2.Dot(p-f.q[n-1],f.q[n-2]-f.q[n-1])<0&&(p-f.q[n-1]).sqrMagnitude<(reach+2)*(reach+2))continue;
                for(int i=1;i<f.q.Length;i++){
                    Vector2 a=f.q[i-1],ab=f.q[i]-a;
                    float len=ab.sqrMagnitude;
                    if(len<1e-6f)continue;
                    float t=Vector2.Dot(p-a,ab)/len;
                    // No rounded caps: a flight stops at its ends.
                    if(t<0&&i==1||t>1&&i==f.q.Length-1)continue;
                    t=Mathf.Clamp01(t);
                    float d=(p-a-ab*t).magnitude;
                    if(d>reach||d>=best)continue;
                    best=d;flight=f;along=Mathf.Lerp(f.s[i-1],f.s[i],t);across=d;
                }
            }
            return flight!=null;
        }

        // Height of the walking surface s metres up a flight, over ground T.
        internal static float Surface(Flight f,float s,float ground){
            var segs=f.segs;
            int k=0;
            while(k<segs.Length-1&&s>segs[k].b)k++;
            var g=segs[k];
            if(g.tread)return g.za;
            float floor=ground+.012f;
            // The end aprons start flush with the path, whatever its cross fall.
            if(k==0)return Mathf.Max(floor,Mathf.Lerp(floor,g.za,(s-g.a)/Mathf.Max(.05f,g.b-g.a)));
            if(k==segs.Length-1)return Mathf.Max(floor,Mathf.Lerp(g.za,floor,(s-g.a)/Mathf.Max(.05f,g.b-g.a)));
            return Mathf.Max(floor,g.za);
        }

        // What a person stands on: the step under p, or what was passed in.
        internal static float Floor(WorldData data,Vector2 p,float top){
            if(!Nearest(p,.2f,out var f,out float s,out _))return top;
            return Mathf.Max(top,Surface(f,s,data.Height(p)));
        }

        // Cars stop at the flight; people are kept off the tall side walls.
        internal static bool Blocked(WorldData data,Vector2 p,float margin){
            if(!On)return false;
            bool car=margin>=.6f;
            if(!Nearest(p,car?.18f+margin*.8f:.18f+margin*.6f,out var f,out float s,out float off))return false;
            if(car)return s>.25f&&s<f.length-.25f;
            if(off<f.width*.5f-.04f||s<.4f||s>f.length-.4f)return false;
            float ground=data.Height(p);
            return Surface(f,s,ground)-ground>.4f;
        }

        // Top faces of the flights in a cell, for the townsfolk's walk raster.
        internal static List<Vector3> Walks(WorldData data,Vector2Int cell,List<Vector3> into){
            into.Clear();
            if(!On||!near.TryGetValue(cell,out var list))return into;
            foreach(var f in list){
                float half=f.width*.5f-.15f;
                for(float s=0;s<f.length-.01f;){
                    float next=Mathf.Min(s+.32f,f.length);
                    Frame(f,s,out var p0,out var n0);Frame(f,next,out var p1,out var n1);
                    Vector2 a=p0+n0*half,b=p0-n0*half,c=p1-n1*half,d=p1+n1*half;
                    float mid=(s+next)*.5f;
                    var va=new Vector3(a.x,Surface(f,mid,data.Height(a)),-a.y);var vb=new Vector3(b.x,Surface(f,mid,data.Height(b)),-b.y);
                    var vc=new Vector3(c.x,Surface(f,mid,data.Height(c)),-c.y);var vd=new Vector3(d.x,Surface(f,mid,data.Height(d)),-d.y);
                    into.Add(va);into.Add(vb);into.Add(vc);into.Add(va);into.Add(vc);into.Add(vd);
                    s=next;
                }
            }
            return into;
        }

        // Point and side normal s metres along a flight.
        internal static void Frame(Flight f,float s,out Vector2 p,out Vector2 side){
            p=At(f,s);
            var d=At(f,Mathf.Min(f.length,s+.6f))-At(f,Mathf.Max(0,s-.6f));
            d.Normalize();
            side=new Vector2(d.y,-d.x);
        }
        internal static Vector2 At(Flight f,float s){
            int i=1;
            while(i<f.q.Length-1&&f.s[i]<s)i++;
            return Vector2.LerpUnclamped(f.q[i-1],f.q[i],Mathf.Clamp01((s-f.s[i-1])/Mathf.Max(1e-5f,f.s[i]-f.s[i-1])));
        }
    }
}
