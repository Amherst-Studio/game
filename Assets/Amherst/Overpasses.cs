using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Newtonsoft.Json;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // The lower road keeps the terrain mesh. The upper road has an independent
    // running surface that meets it at both abutments. Never use the highest
    // surface at an XY coordinate as a substitute for the current road.
    public sealed class Overpasses
    {
        [Serializable] public class Deck
        {
            public int id, start, size, raw;
            public string number,name;
            public float x,z,u,v,datum,slope,half,end,carriageway,length;
            public float[] trace,under,piers;
            public int[] below;
            public Vector2 Center=>new Vector2(x,z);
            public Vector2 Axis=>new Vector2(u,v);
            public float Along(Vector2 p)=>(p.x-x)*u+(p.y-z)*v;
            float Offset(float t){
                if(t<=trace[0])return trace[1];
                for(int j=2;j<trace.Length;j+=2)if(t<=trace[j])
                    return Mathf.Lerp(trace[j-1],trace[j+1],(t-trace[j-2])/(trace[j]-trace[j-2]));
                return trace[trace.Length-1];
            }
            public float Across(Vector2 p)=>(p.y-z)*u-(p.x-x)*v-Offset(Along(p));
            public Vector2 Point(float t,float w=0){
                w+=Offset(t);
                return new Vector2(x+t*u-w*v,z+t*v+w*u);
            }
            public float Height(float t)=>datum+t*slope;
            public bool Contains(Vector2 p,float pad=0)=>Mathf.Abs(Along(p))<=end+pad&&Mathf.Abs(Across(p))<=half+pad;
            public bool Lower(int road)=>Array.IndexOf(below,road)>=0;
            public float LowerEdge(Vector2 p){
                float result=1000;
                for(int j=0;j<under.Length;j+=5){
                    float a=p.x-under[j],b=p.y-under[j+1],dx=under[j+2],dz=under[j+3];
                    float t=Mathf.Clamp01((a*dx+b*dz)/(dx*dx+dz*dz));
                    a-=dx*t;b-=dz*t;
                    result=Mathf.Min(result,Mathf.Sqrt(a*a+b*b)-under[j+4]);
                }
                return result;
            }
            public bool Contact(Vector2 p,float radius,bool above){
                float t=Along(p),a=Mathf.Abs(t),w=Across(p);
                if(a>end+radius||Mathf.Abs(w)>half+radius)return false;
                if(above)return Mathf.Abs(w)+radius>half-.46f;
                if(a>end-6.1f-radius&&a<end-4.8f+radius)return true;
                if(Mathf.Abs(w)>half-.61f-radius&&a>end-7.1f-radius)return true;
                foreach(float pier in piers)if(Mathf.Abs(t-pier)<.53f+radius&&
                    (Mathf.Abs(w)<.6f+radius||Mathf.Abs(Mathf.Abs(w)-(half-1.83f))<.6f+radius))return true;
                return false;
            }
        }
        [Serializable] class Database {public Deck[] bridges; public int[] vertices,buried; public float[][] wedges;}
        public sealed class Loaded {
            internal Deck span;
            internal Neighborhood.SurfaceBuffers buffers;
        }
        readonly Dictionary<Vector2Int,List<Deck>> cells=new Dictionary<Vector2Int,List<Deck>>();
        readonly byte[] geometry;
        readonly float[][] wedges;
        readonly WorldData geo;
        public readonly Deck[] spans;
        public readonly int[] buried;
        public Overpasses(string root,WorldData data,short[][] grades){
            geo=data;
            var d=JsonConvert.DeserializeObject<Database>(File.ReadAllText(Path.Combine(root,"overpasses.bin")));
            spans=d.bridges;wedges=d.wedges;buried=d.buried??Array.Empty<int>();
            geometry=File.ReadAllBytes(Path.Combine(root,"girders.bin"));
            for(int j=0;j<d.vertices.Length;j+=2){
                int i=d.vertices[j]%11000,k=d.vertices[j]/11000;
                int key=i/48+k/48*256;
                if(grades[key]==null)grades[key]=new short[2304];
                float survey=geo.Survey(new Vector2(i*3-10800,k*3-9300));
                grades[key][i%48+(k%48)*48]=checked((short)Mathf.RoundToInt(d.vertices[j+1]-survey*1000));
            }
            foreach(var b in spans){
                if(b.start+b.size>geometry.Length || b.trace.Length<4 || b.under.Length%5!=0)
                    throw new InvalidDataException("Bridge data "+b.number);
                // The North Hadley merge markings span three streaming rows.
                var r=Vector2.one*(b.id==1824?142f:b.end+b.half+12);
                var lo=Cell(b.Center-r);var hi=Cell(b.Center+r);
                for(int i=lo.x;i<=hi.x;i++)for(int j=lo.y;j<=hi.y;j++){
                    var cell=new Vector2Int(i,j);
                    if(!cells.TryGetValue(cell,out var items))cells[cell]=items=new List<Deck>(2);
                    items.Add(b);
                }
            }
        }
        public Deck At(Vector2 p){
            if(cells.TryGetValue(Cell(p),out var items))
                foreach(var b in items)if(b.Contains(p))return b;
            return null;
        }
        public bool ApproachRail(Vector2 p,float radius){
            if(!cells.TryGetValue(Cell(p),out var items))return false;
            foreach(var b in items){
                if(b.id!=1817&&b.id!=1824)continue;
                float d=Mathf.Abs(b.Along(p))-b.end;
                if(d< -radius||d>14.16f+radius)continue;
                float rail=b.half-.25f+.53f*Mathf.Clamp01((d-11)/3);
                if(Mathf.Abs(Mathf.Abs(b.Across(p))-rail)<.14f+radius)return true;
            }
            return false;
        }
        public Deck Enter(Vector2 p,Vector2 direction){
            var b=At(p);
            if(b==null)return null;
            if(Mathf.Abs(b.Along(p))>=b.end-3f)return b;
            // Teleport and recovery can start halfway across a slab.
            // Resolve the tangent instead of taking the closer XY vertex.
            float alignment=Mathf.Abs(Vector2.Dot(b.Axis,direction));
            if(alignment<.81f)return null;
            for(int i=0;i<b.under.Length;i+=5){
                Vector2 axis=new Vector2(b.under[i+2],b.under[i+3]);
                if(Mathf.Abs(Vector2.Dot(direction,axis.normalized))<alignment)continue;
                Vector2 a=new Vector2(b.under[i],b.under[i+1]);
                var q=a+axis*Mathf.Clamp01(Vector2.Dot(p-a,axis)/axis.sqrMagnitude);
                if((p-q).sqrMagnitude<b.under[i+4]*b.under[i+4])return null;
            }
            return b;
        }
        public Deck ForRoad(Vector2 p,int road){
            var b=At(p);
            return b!=null&&!b.Lower(road)?b:null;
        }
        public Vector3 Position(Vector2 p,Deck b,float lift=0){
            if(b==null||Mathf.Abs(b.Along(p))>b.end+2f)return geo.World(p,lift);
            return new Vector3(p.x,b.Height(b.Along(p))+lift,-p.y);
        }
        public Quaternion Rotation(Vector2 p,float heading,Deck b){
            if(b==null)return geo.Orientation(p,heading);
            var f=Direction(heading);
            var n=new Vector3(-b.u*b.slope,1,b.v*b.slope).normalized;
            return Quaternion.LookRotation(new Vector3(f.x,b.slope*Vector2.Dot(f,b.Axis),-f.y),n);
        }
        // An upper street has its own textured surface. Suppress the old
        // ground-level asphalt between the abutments, keeping the lower road.
        public List<Loaded> Prepare(Tile tile){
            if(!cells.TryGetValue(tile.cell,out var items))return null;
            List<Loaded> list=null;
            foreach(var b in items){
                if(Cell(b.Center)==tile.cell){
                    byte[] raw=new byte[b.raw];
                    using(var input=new DeflateStream(new MemoryStream(geometry,b.start,b.size),CompressionMode.Decompress)){
                        int k=0;
                        while(k<raw.Length){
                            int count=input.Read(raw,k,raw.Length-k);
                            if(count==0)throw new InvalidDataException("Short bridge mesh");
                            k+=count;
                        }
                    }
                    if(list==null)list=new List<Loaded>();
                    list.Add(new Loaded{span=b,buffers=Neighborhood.DecodeSurface(raw,-3)});
                }
                Vector2 origin=Origin(tile.cell);
                for(int z=0;z<Pixels;z++)for(int x=0;x<Pixels;x++){
                    Vector2 p=origin+new Vector2(x*.5f+.25f,z*.5f+.25f);
                    float reach=Mathf.Abs(b.Along(p)),lateral=Mathf.Abs(b.Across(p));
                    if(reach>b.end+17||lateral>b.half+15)continue;
                    int k=(x+z*Pixels)*4;
                    // The coarse land-cover class includes the bridge itself.
                    // Do not project its impervious surface down onto the grass.
                    if(tile.pixels[k+3]==2)tile.pixels[k+3]=4;
                    if(reach>b.end-5||lateral>b.half+.92f)continue;
                    if(b.LowerEdge(p)<.14f)continue;
                    tile.pixels[k]=128;tile.pixels[k+1]=142;tile.pixels[k+2]=76;
                }
            }
            // Fill the wide paved noses of the two entrance tapers. Keep
            // these independent from the upper street and the median turf.
            if(tile.cell.x>=-16&&tile.cell.x<=-15&&tile.cell.y>=3&&tile.cell.y<=5){
                var origin=Origin(tile.cell);
                foreach(float[] rows in wedges)for(int j=0;j<Pixels;j++){
                    float z=origin.y+j*.5f+.25f-rows[0];
                    if(z<0||z>=rows.Length/3-1)continue;
                    int at=3*(int)z;
                    float l=Mathf.Lerp(rows[at+1],rows[at+4],z%1);
                    float r=Mathf.Lerp(rows[at+2],rows[at+5],z%1);
                    for(int i=Mathf.Max(0,Mathf.FloorToInt((l-origin.x)*2));i<Pixels&&origin.x+i*.5f<r;i++){
                        int k=(i+j*Pixels)*4;
                        tile.pixels[k]=89;tile.pixels[k+1]=86;tile.pixels[k+2]=101;
                    }
                }
            }
            return list;
        }
    }

    public sealed partial class Neighborhood
    {
        // Each bridge belongs to its midpoint tile, with a single continuous
        // collider across streaming seams. Neither railings nor painted lines
        // are part of the wheel contact mesh.
        void AttachOverpasses(Block block){
            var tile=block.tile;
            if(tile.bridges==null)return;
            block.bridgeMeshes=new List<Mesh>();
            foreach(var loaded in tile.bridges){
                var b=loaded.span;
                var go=MakeLandmark(block.root.transform,b.name+" · "+b.number,loaded.buffers,out var m,out _);
                block.bridgeMeshes.Add(m);
                var stops=new List<float>{-b.end};
                for(int i=2;i<b.trace.Length-2;i+=2)if(Mathf.Abs(b.trace[i])<b.end)stops.Add(b.trace[i]);
                stops.Add(b.end);
                var verts=new Vector3[stops.Count*2];
                var tris=new int[(stops.Count-1)*6];
                for(int j=0;j<stops.Count;j++){
                    float t=stops[j];
                    for(int s=0;s<=1;s++){
                        var p=b.Point(t,(2*s-1)*b.half);
                        verts[j*2+s]=new Vector3(p.x,b.Height(t),-p.y);
                    }
                    if(j==stops.Count-1)continue;
                    int k=j*2,r=j*6;
                    tris[r]=k;tris[r+1]=k+2;tris[r+2]=k+1;
                    tris[r+3]=k+1;tris[r+4]=k+2;tris[r+5]=k+3;
                }
                var contact=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,vertices=verts,triangles=tris};
                contact.RecalculateBounds();
                var surface=new GameObject("Travel deck "+b.id);
                surface.transform.SetParent(go.transform,false);
                // A continuous span can reach well beyond its midpoint tile.
                var bounds=contact.bounds;
                u2Pending.Add(new U2Contact{owner=block,surface=surface,mesh=contact,deck=true,
                    center=new Vector2(bounds.center.x,-bounds.center.z),
                    half=new Vector2(bounds.extents.x,bounds.extents.z)});
                block.bridgeMeshes.Add(contact);
            }
            tile.bridges=null;
        }
    }
}
