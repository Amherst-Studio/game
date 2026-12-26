using Unity.Collections;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Debug=UnityEngine.Debug;

// Shop parking lots. labs/s10lots/lots10.py lays each lot out once from its outline and the drawn
// asphalt and writes StreamingAssets/Amherst/lots10.bin: painted bays, kerbed islands, light poles,
// cart returns, wheel stops, crack sealing and where cars stand. This file draws it in 48 m tiles,
// and hands the same things to the solid world, the grove (island trees) and the night lamps.
// Off with -nolots10. Probe: -lots10Probe.
namespace Amherst
{
    internal sealed class Lots10
    {
        public enum Kind:byte{Line,Island,Pole,Car,Corral,StopBar,Arrow,Wheel,Seal,Access,Tree,Shrub}
        public struct Rec{public Kind kind;public byte v;public Vector2 p;public float a,b,c;}
        public sealed class Car{
            public Vector2 map,forward;
            public int type,paint;
            public float roll,length,width;
            public bool gone;
            public int id;
            public float far;           // its own cut-off, so a row never leaves all at once
            public Matrix4x4 pose,contact;
            public Matrix4x4[] wheels;
        }
        public sealed class Tile{
            public Vector2Int key;
            public Vector3 centre;
            public bool full;           // far tiles carry cars, poles and plain island slabs only
            public Mesh paint,marks,detail,poles,slab,soil,turf;   // marks: what Marks18 draws as decals
            public float paintFar;
            public readonly List<Car> cars=new List<Car>();
        }
        public const float Span=48;
        public const float DetailFar=220,PoleFar=650,CarNear=26,CarMiddle=62,CarFar=470,Keep=1000;
        public readonly HashSet<int> gone=new HashSet<int>();   // cars knocked out of their bays
        public readonly List<Rec> records=new List<Rec>(40000);
        public readonly Dictionary<Vector2Int,List<int>> tiles=new Dictionary<Vector2Int,List<int>>();
        public readonly Dictionary<Vector2Int,List<int>> cells=new Dictionary<Vector2Int,List<int>>();
        // Islands by 16 m square, in every square they touch, for the feet (Lots10Walk). Filled once, while loading.
        public const float IslandBin=16;
        public readonly Dictionary<Vector2Int,List<Rec>> islands=new Dictionary<Vector2Int,List<Rec>>();
        void IslandAdd(Rec r){
            float reach=(r.b+r.c)*.5f;
            for(int i=Mathf.FloorToInt((r.p.x-reach)/IslandBin);i<=Mathf.FloorToInt((r.p.x+reach)/IslandBin);i++)
                for(int j=Mathf.FloorToInt((r.p.y-reach)/IslandBin);j<=Mathf.FloorToInt((r.p.y+reach)/IslandBin);j++){
                    var key=new Vector2Int(i,j);
                    if(!islands.TryGetValue(key,out var list))islands[key]=list=new List<Rec>(4);
                    list.Add(r);
                }
        }
        public readonly Dictionary<Vector2Int,Tile> built=new Dictionary<Vector2Int,Tile>();
        public static Vector2Int At(Vector2 p)=>new Vector2Int(Mathf.FloorToInt(p.x/Span),Mathf.FloorToInt(p.y/Span));
        public static Vector2 U(float a)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        // One bay of the car park in the town centre always holds the white sedan, so that it can be found and driven.
        static readonly Vector2 whiteBay=new Vector2(18.41f,1606.04f);
        static bool White(in Rec r)=>r.kind==Kind.Car&&(r.p-whiteBay).sqrMagnitude<.04f;
        public static int Type(in Rec r)=>White(r)?Cars18.WhiteSedan:Cars18.PickParked((int)(Valley.Hash01(r.p.x,r.p.y,18)*1000));
        public static Lots10 Load(){
            if(Valley.Off("lots10"))return null;
            var path=Path.Combine(Application.streamingAssetsPath,"Amherst","lots10.bin");
            if(!File.Exists(path)){Debug.Log("AMHERST lots10 absent: no lots10.bin");return null;}
            var lots=new Lots10();
            var count=new int[16];
            using(var r=new BinaryReader(new MemoryStream(File.ReadAllBytes(path)))){
                if(r.ReadUInt32()!=0x31544f4c)throw new InvalidDataException("Expected LOT1");
                int n=r.ReadInt32();
                for(int i=0;i<n;i++){
                    var cell=new Vector2Int(r.ReadInt16(),r.ReadInt16());
                    int m=r.ReadInt32();
                    var list=lots.cells[cell]=new List<int>(m);
                    var origin=WorldData.Origin(cell);
                    for(int j=0;j<m;j++){
                        var rec=new Rec{kind=(Kind)r.ReadByte(),v=r.ReadByte()};
                        rec.p=origin+new Vector2(r.ReadUInt16()/400f,r.ReadUInt16()/400f);
                        rec.a=r.ReadSingle();rec.b=r.ReadSingle();rec.c=r.ReadSingle();
                        if(White(rec)){rec.v=0;rec.c=0;}        // there at every hour; the town's white, which cars further off take
                        int id=lots.records.Count;
                        lots.records.Add(rec);list.Add(id);count[(int)rec.kind]++;
                        if(rec.kind==Kind.Island)lots.IslandAdd(rec);
                        var key=At(rec.p);
                        if(!lots.tiles.TryGetValue(key,out var tile))lots.tiles[key]=tile=new List<int>(64);
                        tile.Add(id);
                    }
                }
            }
            Debug.Log($"AMHERST lots10 ready: {count[(int)Kind.Line]} lines, {count[(int)Kind.Island]} islands, {count[(int)Kind.Pole]} poles, "+
                $"{count[(int)Kind.Car]} cars, {count[(int)Kind.Corral]} cart returns, {count[(int)Kind.Tree]} trees, {lots.tiles.Count} tiles");
            return lots;
        }
    }

    // ------------------------------------------------------------------- building
    // Small terrain-following shapes. Offsets are metres above the ground under each corner.
    internal sealed class Lots10Mesh
    {
        public enum C{White0,White1,White2,White3,Crack,Oil,Blue,Kerb,Mulch,Grass,Steel,Dark,Lamp,Red,Leaf0,Leaf1}
        static readonly Color32[] Colours={
            new Color32(196,194,186,255),new Color32(172,170,163,255),new Color32(150,149,144,255),new Color32(184,182,174,255),
            new Color32(56,56,58,255),new Color32(68,65,63,255),new Color32(34,72,150,255),new Color32(156,153,145,255),
            new Color32(82,54,38,255),new Color32(84,102,46,255),new Color32(112,118,122,255),new Color32(52,56,60,255),
            new Color32(226,222,200,255),new Color32(150,36,30,255),new Color32(40,58,30,255),new Color32(52,68,32,255)};
        public static Texture2D Palette(){
            var tex=new Texture2D(16,1,TextureFormat.RGBA32,false,false){name="Lots10",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(Colours);tex.Apply(false,true);return tex;
        }
        public WorldData data;
        public readonly List<Vector3> v=new List<Vector3>(8192),n=new List<Vector3>(8192);
        public readonly List<Vector2> uv=new List<Vector2>(8192),uv1=new List<Vector2>(8192);
        public readonly List<int> t=new List<int>(16384);
        public void Clear(){v.Clear();n.Clear();uv.Clear();uv1.Clear();t.Clear();}
        public Vector3 P(Vector2 p,float lift)=>data.World(p,lift);
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 toward,C colour){
            var normal=Vector3.Cross(b-a,c-a);
            if(Vector3.Dot(normal,toward)<0){var s=b;b=c;c=s;normal=-normal;}
            normal.Normalize();
            var at=new Vector2(((int)colour+.5f)/16f,.5f);
            int i=v.Count;
            v.Add(a);v.Add(b);v.Add(c);
            for(int k=0;k<3;k++){n.Add(normal);uv.Add(at);var q=v[i+k];uv1.Add(new Vector2(q.x/144f,-q.z/144f));t.Add(i+k);}
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 toward,C colour){Tri(a,b,c,toward,colour);Tri(a,c,d,toward,colour);}
        // A flat strip on the ground from p to q, cut short enough to follow it.
        public void Strip(Vector2 p,Vector2 q,float width,float lift,C colour){
            var d=q-p;float len=d.magnitude;
            if(len<.01f)return;
            var side=new Vector2(-d.y,d.x)/len*(width*.5f);
            int parts=Mathf.Max(1,Mathf.CeilToInt(len/1.4f));
            for(int i=0;i<parts;i++){
                Vector2 a=p+d*((float)i/parts),b=p+d*((float)(i+1)/parts);
                Quad(P(a-side,lift),P(b-side,lift),P(b+side,lift),P(a+side,lift),Vector3.up,colour);
            }
        }
        // A prism over a plan outline (counted either way): sides and top.
        public void Prism(Vector2[] ring,int count,float y0,float y1,C side,C top,bool cap=true){
            var mid=Vector2.zero;
            for(int i=0;i<count;i++)mid+=ring[i];
            mid/=count;
            for(int i=0;i<count;i++){
                Vector2 a=ring[i],b=ring[(i+1)%count];
                var edge=b-a;var outward=new Vector2(edge.y,-edge.x);
                if(Vector2.Dot(outward,(a+b)*.5f-mid)<0)outward=-outward;
                Quad(P(a,y0),P(b,y0),P(b,y1),P(a,y1),new Vector3(outward.x,0,-outward.y),side);
                if(cap)Tri(P(mid,y1),P(a,y1),P(b,y1),Vector3.up,top);
            }
        }
        readonly Vector2[] four=new Vector2[4];
        public void Box(Vector2 c,Vector2 u,float hu,float hv,float y0,float y1,C colour){
            var w=new Vector2(-u.y,u.x);
            four[0]=c-u*hu-w*hv;four[1]=c+u*hu-w*hv;four[2]=c+u*hu+w*hv;four[3]=c-u*hu+w*hv;
            Prism(four,4,y0,y1,colour,colour);
        }
        // A level bar between two plan points (rails, arms).
        public void Bar(Vector2 p,Vector2 q,float thick,float y,C colour){
            var d=q-p;float len=d.magnitude;
            if(len<.01f)return;
            Box((p+q)*.5f,d/len,len*.5f,thick*.5f,y-thick*.5f,y+thick*.5f,colour);
        }
        readonly Vector2[] round=new Vector2[10];
        public void Post(Vector2 c,float r,float y0,float y1,int sides,C colour){
            for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;round[i]=c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;}
            Prism(round,sides,y0,y1,colour,colour);
        }
        public Mesh Take(string name){
            if(v.Count==0)return null;
            var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name,indexFormat=v.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetUVs(1,uv1);
            mesh.SetTriangles(t,0,true);mesh.RecalculateTangents();
            mesh.UploadMeshData(true);
            Clear();
            return mesh;
        }

        // ------------------------------------------------------------- pieces
        readonly Vector2[] outer=new Vector2[8],mid=new Vector2[8],inner=new Vector2[8];
        static void Outline(Vector2[] into,Vector2 c,Vector2 u,float hu,float hv,float cut){
            var w=new Vector2(-u.y,u.x);
            into[0]=c-u*(hu-cut)-w*hv;into[1]=c+u*(hu-cut)-w*hv;into[2]=c+u*hu-w*(hv-cut);into[3]=c+u*hu+w*(hv-cut);
            into[4]=c+u*(hu-cut)+w*hv;into[5]=c-u*(hu-cut)+w*hv;into[6]=c-u*hu+w*(hv-cut);into[7]=c-u*hu-w*(hv-cut);
        }
        // A 15 cm concrete kerb with a bevelled top edge, and its bed filled to the kerb's inner face.
        public void Island(Vector2 c,Vector2 u,float length,float width,Lots10Mesh bed){
            var w=new Vector2(-u.y,u.x);
            Outline(outer,c,u,width*.5f,length*.5f,.55f);
            Outline(mid,c,u,width*.5f-.04f,length*.5f-.04f,.533f);
            Outline(inner,c,u,width*.5f-.16f,length*.5f-.16f,.48f);
            for(int i=0;i<8;i++){
                int j=(i+1)%8;
                int parts=Mathf.Max(1,Mathf.CeilToInt((outer[j]-outer[i]).magnitude/1.6f));
                for(int k=0;k<parts;k++){
                    float f=(float)k/parts,g=(float)(k+1)/parts;
                    Vector2 p=Vector2.Lerp(outer[i],outer[j],f),q=Vector2.Lerp(outer[i],outer[j],g),
                        pm=Vector2.Lerp(mid[i],mid[j],f),qm=Vector2.Lerp(mid[i],mid[j],g),
                        pi=Vector2.Lerp(inner[i],inner[j],f),qi=Vector2.Lerp(inner[i],inner[j],g);
                    var outward=(p+q)*.5f-c;
                    var away=new Vector3(outward.x,0,-outward.y).normalized;
                    Quad(P(p,-.04f),P(q,-.04f),P(q,.115f),P(p,.115f),away,C.Kerb);
                    Quad(P(p,.115f),P(q,.115f),P(qm,.15f),P(pm,.15f),away+Vector3.up,C.Kerb);
                    Quad(P(pm,.15f),P(qm,.15f),P(qi,.15f),P(pi,.15f),Vector3.up,C.Kerb);
                    Quad(P(pi,.09f),P(qi,.09f),P(qi,.15f),P(pi,.15f),-away,C.Kerb);
                }
            }
            // Cross-sections at the outline's own corners, so the fill meets the kerb everywhere.
            float half=length*.5f-.16f,side=width*.5f-.16f,corner=.48f;
            int rows=Mathf.Max(1,Mathf.CeilToInt((half-corner)*2/1.2f));
            float last=-half;
            for(int k=0;k<=rows+1;k++){
                float next=k<=rows?Mathf.Lerp(-half+corner,half-corner,(float)k/rows):half;
                Section(last,next);last=next;
            }
            void Section(float a,float b){
                Vector3 At(float along,int step){
                    float wide=side-Mathf.Max(0,corner-(half-Mathf.Abs(along))),x=step/2f-1;
                    float crown=Mathf.Clamp01((half-Mathf.Abs(along))/.7f);
                    return bed.P(c+w*along+u*(wide*x),.115f+.055f*(1-x*x)*crown);
                }
                for(int step=0;step<4;step++)bed.Bed(At(a,step),At(b,step),At(b,step+1),At(a,step+1));
            }
        }
        // The same island seen from far off: one slab.
        public void Slab(Vector2 c,Vector2 u,float length,float width,bool grass){
            Outline(outer,c,u,width*.5f,length*.5f,.55f);
            Prism(outer,8,-.04f,.15f,C.Kerb,grass?C.Grass:C.Mulch);
        }
        // Soil or turf, textured by where it lies.
        public void Bed(Vector3 a,Vector3 b,Vector3 c,Vector3 d){Face(a,b,c);Face(a,c,d);}
        void Face(Vector3 a,Vector3 b,Vector3 c){
            var normal=Vector3.Cross(b-a,c-a);
            if(normal.y<0){var s=b;b=c;c=s;normal=-normal;}
            normal.Normalize();
            int i=v.Count;
            v.Add(a);v.Add(b);v.Add(c);
            for(int k=0;k<3;k++){n.Add(normal);var q=v[i+k];var at=new Vector2(q.x*.8f,q.z*.8f);uv.Add(at);uv1.Add(at);t.Add(i+k);}
        }
        // Wood chips, or short mown grass: tiles without a seam.
        public static Texture2D Ground(bool grass){
            const int n=128;
            var random=new System.Random(grass?77:31);
            var pixels=new Color32[n*n];
            Color32 Shade(float r,float g,float b,float k)=>new Color32((byte)(r*k),(byte)(g*k),(byte)(b*k),255);
            for(int i=0;i<pixels.Length;i++){
                float k=.8f+.35f*(float)random.NextDouble();
                pixels[i]=grass?Shade(74,96,40,k):Shade(66,44,32,k);
            }
            for(int i=0;i<(grass?2600:900);i++){
                float x=random.Next(n),y=random.Next(n),a=(float)random.NextDouble()*6.283f,k=.65f+.75f*(float)random.NextDouble();
                var colour=grass?(random.Next(9)==0?Shade(140,128,74,k):Shade(84,112,44,k)):(random.Next(7)==0?Shade(150,116,82,k*.9f):Shade(108,72,48,k));
                int length=grass?3+random.Next(4):4+random.Next(7),thick=grass?1:2+random.Next(2);
                for(int l=0;l<length;l++)for(int m=0;m<thick;m++){
                    int px=Mathf.RoundToInt(x+Mathf.Cos(a)*l-Mathf.Sin(a)*m)&(n-1),py=Mathf.RoundToInt(y+Mathf.Sin(a)*l+Mathf.Cos(a)*m)&(n-1);
                    pixels[py*n+px]=colour;
                }
            }
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,false){name=grass?"Lots10 turf":"Lots10 mulch",wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
            tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
        }
        // Double-head lot light on a concrete base.
        public void Pole(Vector2 c,Vector2 u){
            Post(c,.3f,-.1f,.72f,8,C.Kerb);
            Post(c,.085f,.72f,8.45f,6,C.Dark);
            Bar(c-u*.62f,c+u*.62f,.09f,8.36f,C.Dark);
            for(int s=-1;s<=1;s+=2){
                var head=c+u*(s*.86f);
                Box(head,u,.3f,.19f,8.29f,8.47f,C.Dark);
                Box(head,u,.24f,.14f,8.25f,8.29f,C.Lamp);
            }
        }
        // A nested shopping trolley: wire basket, legs, wheels and a red handle.
        void Cart(Vector2 c,Vector2 f){
            var r=new Vector2(-f.y,f.x);
            for(int s=-1;s<=1;s+=2){
                Bar(c-f*.38f+r*(s*.24f),c+f*.4f+r*(s*.2f),.03f,.98f,C.Steel);
                Bar(c-f*.32f+r*(s*.22f),c+f*.36f+r*(s*.18f),.022f,.82f,C.Steel);
                Bar(c-f*.3f+r*(s*.21f),c+f*.34f+r*(s*.17f),.022f,.66f,C.Steel);
                Bar(c-f*.34f+r*(s*.22f),c+f*.32f+r*(s*.2f),.03f,.2f,C.Steel);
                for(int e=-1;e<=1;e+=2){
                    var foot=c+f*(e*.3f)+r*(s*.2f);
                    Box(foot,f,.018f,.018f,.12f,e<0?.98f:.66f,C.Steel);
                    Box(foot,f,.06f,.025f,0,.12f,C.Dark);
                }
                for(int k=-1;k<=2;k++)Box(c+f*(k*.19f)+r*(s*.215f),f,.01f,.01f,.62f,.98f,C.Steel);
            }
            Bar(c+f*.4f-r*.2f,c+f*.4f+r*.2f,.03f,.98f,C.Steel);
            Bar(c-f*.42f-r*.25f,c-f*.42f+r*.25f,.045f,1.03f,C.Red);
        }
        public void Corral(Vector2 c,Vector2 u,float length,float width,int carts,bool flip){
            var w=new Vector2(-u.y,u.x)*(flip?-1:1);
            float hl=length*.5f,hw=width*.5f;
            for(int s=-1;s<=1;s+=2){
                var side=c+u*(s*hw);
                Bar(side-w*hl,side+w*hl,.07f,.55f,C.Steel);Bar(side-w*hl,side+w*hl,.07f,.98f,C.Steel);
                for(int k=0;k<4;k++)Box(side+w*Mathf.Lerp(-hl,hl,k/3f),u,.04f,.04f,0,1.02f,C.Steel);
            }
            Bar(c+w*hl-u*hw,c+w*hl+u*hw,.07f,.55f,C.Steel);Bar(c+w*hl-u*hw,c+w*hl+u*hw,.07f,.98f,C.Steel);
            // The sign on the closed end.
            Box(c+w*hl,u,.04f,.04f,1,1.55f,C.Steel);
            Box(c+w*hl,u,.34f,.025f,1.5f,1.88f,C.Blue);
            for(int k=0;k<carts;k++)Cart(c+w*(hl-.6f-k*.3f),w);
        }
    }

    public sealed partial class Neighborhood
    {
        sealed partial class StreetFleet{
            public void Lots10Parts(int id,int lod,out Mesh shell,out Mesh windows,out Mesh tire){
                var q=parts[id*Levels+lod];shell=q.shell;windows=q.windows;tire=q.tire;
            }
            public int Lots10Finish(int paint)=>paint%stock;
            public Mesh Lots10Ground=>ground;
            public void Lots10Tris(int type,out int shell,out int glass,out int wheel){
                var q=parts[type*Levels+2];
                shell=(int)q.shell.GetIndexCount(0)/3;if(q.shell.subMeshCount>1)shell+=(int)q.shell.GetIndexCount(1)/3;
                glass=(int)q.windows.GetIndexCount(0)/3;wheel=(int)q.tire.GetIndexCount(0)/3;
            }
            public void Lots10Seat(int id,Matrix4x4 pose,out Matrix4x4[] wheels,out Matrix4x4 contact){
                var size=sizes[id];
                wheels=new Matrix4x4[4];
                for(int w=0;w<4;w++){
                    bool right=w%2==0;
                    var at=new Vector3(right?size.track:-size.track,size.radius,w<2?-size.front:-size.back);
                    wheels[w]=pose*Matrix4x4.TRS(at,right?Quaternion.identity:Quaternion.Euler(0,180,0),Vector3.one);
                }
                contact=pose*Matrix4x4.TRS(new Vector3(0,.042f,0),Quaternion.identity,new Vector3(size.width,1,size.length));
            }
            public void Lots10Render(List<Matrix4x4> batch,Material material,Mesh mesh,bool shadows,int part=0){if(batch.Count>0)Render(batch,material,mesh,shadows,part);}
        }

        internal Lots10 lots10;
        bool lots10Tried;
        Material lots10Surface,lots10Paint;
        Lots10Mesh lots10Kit,lots10Flat;
        // Cars beyond the near ring, ready to draw: [type, middle or far].
        sealed class Lots10Batch{
            public readonly Dictionary<int,List<Matrix4x4>> paint=new Dictionary<int,List<Matrix4x4>>();
            public readonly List<Matrix4x4> panes=new List<Matrix4x4>(256),wheels=new List<Matrix4x4>(1024);
        }
        Lots10Batch[] lots10Batches;
        readonly List<Matrix4x4> lots10Contact=new List<Matrix4x4>(256);
        internal readonly List<Lots10.Car> lots10Near=new List<Lots10.Car>(256);
        Vector2 lots10From=new Vector2(1e9f,1e9f),lots10Seen=new Vector2(1e9f,1e9f);
        float lots10Share=-1,lots10Hour=-99,lots10Sweep;
        bool lots10Stale;
        readonly Stopwatch lots10Watch=new Stopwatch();
        internal void Lots10Tris(int type,out int shell,out int glass,out int wheel)=>fleet.Lots10Tris(type,out shell,out glass,out wheel);
        internal double lots10JumpMs;
        int lots10Wait;
        internal double lots10Sum,lots10Worst,lots10BuildWorst,lots10BuildSum,lots10GatherWorst,lots10SolidWorst;
        internal int lots10Frames,lots10Builds,lots10Drawn,lots10Far;

        Lots10 Lots10Data(){
            if(!lots10Tried){
                lots10Tried=true;
                try{lots10=Lots10.Load();}
                catch(Exception e){Debug.LogWarning("AMHERST lots10 disabled: "+e.Message);lots10=null;}
            }
            return lots10;
        }
        // Few cars stand in a shop lot in the small hours.
        static float Lots10Share(float h)=>h<6||h>=23?.07f:h<8?.22f:h<10?.7f:h<19?1:h<21?.72f:.3f;
        internal static float Lots10ShareNow=>Lots10Share(Valley.Hour);

        // Island trees join the cell's own grove: the same levels of detail, wind and trunks.
        void Lots10Trees(Block block){
            var lots=Lots10Data();
            if(lots==null||!lots.cells.TryGetValue(block.tile.cell,out var list))return;
            foreach(int id in list){
                var r=lots.records[id];
                if(r.kind==Lots10.Kind.Shrub){
                    // The game's own leafy thicket, shrunk to knee height; it shrinks away past 150 m.
                    float wide=r.b*.17f;
                    block.grove.Add(new Tree(6+r.v%3,Matrix4x4.TRS(Data.World(r.p,.1f),Quaternion.Euler(0,r.a*Mathf.Rad2Deg,0),
                        new Vector3(wide,r.b*.11f,wide)),shrub:Valley.Hash01(r.p.x,r.p.y,1313)<.55f?Burning13:Evergreen13));
                    continue;
                }
                if(r.kind!=Lots10.Kind.Tree)continue;
                int species=r.v%9;
                float full=Canopy.Heights[species]>1?Canopy.Heights[species]:11;
                float scale=Mathf.Max(.37f,r.b/full);
                block.grove.Add(new Tree(6+species,Matrix4x4.TRS(Data.World(r.p,.08f),Quaternion.Euler(0,r.a*Mathf.Rad2Deg,0),
                    new Vector3(scale*.92f,scale,scale*.92f))));
            }
        }

        Lots10.Car Lots10Make(Lots10 lots,in Lots10.Rec r){
            var car=new Lots10.Car{map=r.p,forward=Lots10.U(r.a),type=Lots10.Type(r),paint=(int)r.c,roll=r.v/255f};
            car.far=320+140*Valley.Hash01(r.p.x,r.p.y,11);
            car.length=Valley.CarLength[car.type];car.width=Valley.CarWidth[car.type];
            car.pose=Matrix4x4.TRS(Data.World(r.p,.012f),Data.Orientation(r.p,WorldData.Heading(car.forward)),Vector3.one);
            fleet.Lots10Seat(car.type,car.pose,out car.wheels,out car.contact);
            return car;
        }
        sealed class Lots10Job{
            public Lots10.Tile tile;
            public List<int> list;
            public int at,stage;
        }
        Lots10Job lots10Job;
        Lots10Mesh lots10Slab,lots10Soil,lots10Turf,lotsMarks18;
        Material lots10Mulch,lots10Grass;
        readonly Stopwatch lots10Slice=new Stopwatch();
        void Lots10Start(Vector2Int key,bool full){
            lots10Job=new Lots10Job{list=lots10.tiles[key],tile=new Lots10.Tile{key=key,full=full,
                centre=Data.World((Vector2)key*Lots10.Span+Vector2.one*(Lots10.Span*.5f)),paintFar=240+60*Valley.Hash01(key.x,key.y,5)}};
        }
        // Carry the job on for about 'budget' milliseconds; true when the tile is standing.
        bool Lots10Step(double budget){
            var job=lots10Job;var lots=lots10;var tile=job.tile;
            var flat=lotsMarks18;var kit=lots10Kit;
            lots10Slice.Restart();
            while(job.stage==0&&job.at<job.list.Count){
                int id=job.list[job.at++];
                var r=lots.records[id];
                var u=Lots10.U(r.a);var w=new Vector2(-u.y,u.x);
                if(r.kind==Lots10.Kind.Island)lots10Slab.Slab(r.p,u,r.b,r.c,r.v!=0);
                if(r.kind==Lots10.Kind.Car){var car=Lots10Make(lots,r);car.id=id;car.gone=lots.gone.Contains(id);tile.cars.Add(car);}
                else if(tile.full)
                switch(r.kind){
                    case Lots10.Kind.Line:
                        lots10Flat.Strip(r.p-u*(r.b*.5f),r.p+u*(r.b*.5f),r.c,.015f,(Lots10Mesh.C)(r.v&3));break;
                    case Lots10.Kind.StopBar:
                        flat.Strip(r.p-u*(r.b*.5f),r.p+u*(r.b*.5f),r.c,.015f,Lots10Mesh.C.White0);break;
                    case Lots10.Kind.Arrow:
                        flat.Strip(r.p-u*(r.b*.5f),r.p+u*(r.b*.15f),.18f,.015f,Lots10Mesh.C.White0);
                        flat.Tri(flat.P(r.p+u*(r.b*.5f),.016f),flat.P(r.p+u*(r.b*.12f)+w*(r.c*.5f),.016f),
                            flat.P(r.p+u*(r.b*.12f)-w*(r.c*.5f),.016f),Vector3.up,Lots10Mesh.C.White0);
                        break;
                    case Lots10.Kind.Seal:
                        if(r.v>=200){
                            // A drip stain: a small ragged patch where engines stand.
                            var mid=flat.P(r.p,.011f);
                            for(int i=0;i<9;i++){
                                float a=i*Mathf.PI*2/9,b=(i+1)*Mathf.PI*2/9;
                                float ra=.12f+.16f*Valley.Hash01(r.p.x,r.p.y,i),rb=.12f+.16f*Valley.Hash01(r.p.x,r.p.y,(i+1)%9);
                                flat.Tri(mid,flat.P(r.p+Lots10.U(a)*ra,.011f),flat.P(r.p+Lots10.U(b)*rb,.011f),Vector3.up,Lots10Mesh.C.Oil);
                            }
                        }else{
                            // A sealed crack: a wandering line of black filler.
                            var from=r.p-u*(r.b*.5f);
                            int parts=Mathf.Max(5,Mathf.CeilToInt(r.b/.38f));
                            float drift=0;
                            for(int i=1;i<=parts;i++){
                                // It drifts more than it jumps, thins and thickens, and is worn away in places.
                                float a=Valley.Hash01(r.p.x,r.p.y,r.v+i),b=Valley.Hash01(r.p.y,r.p.x,r.v+i);
                                drift=drift*.8f+(a-.5f)*.17f;
                                var to=r.p+u*(r.b*((float)i/parts-.5f))+w*drift;
                                if(b>.16f)flat.Strip(from,to,r.c*(.3f+.45f*b),.01f,Lots10Mesh.C.Crack);
                                from=to;
                            }
                        }
                        break;
                    case Lots10.Kind.Access:{
                        flat.Quad(flat.P(r.p-u*.6f-w*.6f,.014f),flat.P(r.p+u*.6f-w*.6f,.014f),flat.P(r.p+u*.6f+w*.6f,.014f),
                            flat.P(r.p-u*.6f+w*.6f,.014f),Vector3.up,Lots10Mesh.C.Blue);
                        // The wheelchair mark, in four strokes and a wheel.
                        Vector2 S(float x,float y)=>r.p+u*x+w*y;
                        flat.Strip(S(-.06f,-.38f),S(-.06f,-.24f),.14f,.018f,Lots10Mesh.C.White0);
                        flat.Strip(S(-.06f,-.2f),S(-.02f,.08f),.09f,.018f,Lots10Mesh.C.White0);
                        flat.Strip(S(-.04f,.08f),S(.22f,.08f),.09f,.018f,Lots10Mesh.C.White0);
                        flat.Strip(S(.2f,.06f),S(.34f,.34f),.09f,.018f,Lots10Mesh.C.White0);
                        for(int i=2;i<9;i++)flat.Strip(S(-.04f,.1f)+u*(Mathf.Cos(i*.7f)*.27f)+w*(Mathf.Sin(i*.7f)*.27f),
                            S(-.04f,.1f)+u*(Mathf.Cos((i+1)*.7f)*.27f)+w*(Mathf.Sin((i+1)*.7f)*.27f),.06f,.019f,Lots10Mesh.C.White0);
                        break;}
                    case Lots10.Kind.Island:kit.Island(r.p,u,r.b,r.c,r.v!=0?lots10Turf:lots10Soil);break;
                    case Lots10.Kind.Wheel:kit.Box(r.p,u,r.b*.5f,r.c*.5f,-.02f,.11f,Lots10Mesh.C.Kerb);break;
                    case Lots10.Kind.Corral:kit.Corral(r.p,u,r.b,r.c,r.v,Valley.Hash01(r.p.x,r.p.y,3)<.5f);break;
                }
                if(lots10Slice.Elapsed.TotalMilliseconds>budget)return false;
            }
            // One mesh upload a step.
            while(job.stage<4){
                switch(job.stage++){
                    case 0:tile.marks=flat.Take("Lots10 marks");break;
                    case 1:tile.paint=lots10Flat.Take("Lots10 paint");break;
                    case 2:tile.detail=kit.Take("Lots10 kerbs");break;
                    case 3:
                        tile.soil=lots10Soil.Take("Lots10 mulch");tile.turf=lots10Turf.Take("Lots10 turf");
                        break;
                }
                if(lots10Slice.Elapsed.TotalMilliseconds>budget)return false;
            }
            tile.slab=lots10Slab.Take("Lots10 slabs");
            foreach(int id in job.list){
                var r=lots.records[id];
                if(r.kind==Lots10.Kind.Pole)kit.Pole(r.p,Lots10.U(r.a));
            }
            tile.poles=kit.Take("Lots10 poles");
            if(lots.built.TryGetValue(tile.key,out var old))Lots10Free(old);
            lots.built[tile.key]=tile;
            lots10Stale=true;
            lots10Job=null;lots10Builds++;
            return true;
        }
        // Full tiles round the eye first, then the far ones; a slice a frame, everything close at once after a jump.
        void Lots10Stream(Vector2Int centre,bool jumped){
            var lots=lots10;
            if(jumped){lots10Job=null;lots10Flat.Clear();lotsMarks18.Clear();lots10Kit.Clear();lots10Slab.Clear();lots10Soil.Clear();lots10Turf.Clear();}
            long began=Stopwatch.GetTimestamp();
            double Spent()=>(Stopwatch.GetTimestamp()-began)*1000.0/Stopwatch.Frequency;
            while(jumped||Spent()<.8){
                if(lots10Job==null){
                    bool found=false;
                    int reach=jumped?6:13;
                    for(int ring=0;ring<=reach&&!found;ring++)for(int i=-ring;i<=ring&&!found;i++)for(int j=-ring;j<=ring&&!found;j++){
                        if(Mathf.Max(Mathf.Abs(i),Mathf.Abs(j))!=ring)continue;
                        var key=centre+new Vector2Int(i,j);
                        bool there=lots.built.TryGetValue(key,out var old);
                        if(there&&(old.full||ring>6)||!lots.tiles.ContainsKey(key))continue;
                        Lots10Start(key,ring<=6);found=true;
                    }
                    if(!found)break;
                }
                if(!Lots10Step(jumped?1e9:1.2-Spent()))break;
            }
            double ms=Spent();
            if(jumped)lots10JumpMs=ms;
            else{lots10BuildSum+=ms;lots10BuildWorst=Math.Max(lots10BuildWorst,ms);}
        }
        static void Lots10Free(Lots10.Tile tile){
            if(tile.paint)Destroy(tile.paint);
            if(tile.marks)Destroy(tile.marks);
            if(tile.detail)Destroy(tile.detail);
            if(tile.poles)Destroy(tile.poles);
            if(tile.slab)Destroy(tile.slab);
            if(tile.soil)Destroy(tile.soil);
            if(tile.turf)Destroy(tile.turf);
        }
        // Lot kerbs are for tyres: the wheel rays find the boxes, and every body contact with one is
        // dropped (the bumpers hang about 19 cm up and would otherwise stop dead at a 15 cm kerb).
        static void Lots10NoContact(PhysicsScene scene,NativeArray<ModifiableContactPair> pairs){
            for(int i=0;i<pairs.Length;i++){
                var pair=pairs[i];
                if(!Lots10KerbIds.Contains(pair.colliderEntityId)&&!Lots10KerbIds.Contains(pair.otherColliderEntityId))continue;
                for(int k=0;k<pair.contactCount;k++)pair.IgnoreContact(k);
            }
        }
        // ---- kerbs the wheels can climb: boxes round the car only (see Lots10NoContact)
        internal static readonly HashSet<EntityId> Lots10KerbIds=new HashSet<EntityId>();
        readonly Dictionary<int,GameObject> lots10Kerbs=new Dictionary<int,GameObject>();
        readonly Stack<GameObject> lots10Spare=new Stack<GameObject>();
        readonly List<int> lots10Gone=new List<int>();
        Vector2 lots10KerbsAt=new Vector2(1e9f,1e9f);
        internal void Lots10KerbsOn(bool on){foreach(var go in lots10Kerbs.Values)go.SetActive(on);}
        internal void Lots10Stand(Vector2 at){
            if((at-lots10KerbsAt).sqrMagnitude<5*5||lots10==null)return;
            lots10KerbsAt=at;
            lots10Gone.Clear();
            foreach(var pair in lots10Kerbs)if((lots10.records[pair.Key].p-at).sqrMagnitude>45*45)lots10Gone.Add(pair.Key);
            foreach(int id in lots10Gone){var go=lots10Kerbs[id];go.SetActive(false);lots10Spare.Push(go);lots10Kerbs.Remove(id);}
            var mid=WorldData.Cell(at);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!lots10.cells.TryGetValue(mid+new Vector2Int(x,y),out var list))continue;
                foreach(int id in list){
                    var r=lots10.records[id];
                    if(r.kind!=Lots10.Kind.Island||(r.p-at).sqrMagnitude>40*40||lots10Kerbs.ContainsKey(id))continue;
                    GameObject go;
                    if(lots10Spare.Count>0)go=lots10Spare.Pop();
                    else{
                        go=new GameObject("Lots10 kerb");
                        for(int k=0;k<2;k++){var box=go.AddComponent<BoxCollider>();box.hasModifiableContacts=true;Lots10KerbIds.Add(box.GetEntityId());}
                    }
                    var u=Lots10.U(r.a);var v=new Vector2(-u.y,u.x);
                    Vector3 a=Data.World(r.p-v*(r.b*.5f),0),b=Data.World(r.p+v*(r.b*.5f),0);
                    go.transform.SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation(b-a,Vector3.up));
                    var boxes=go.GetComponents<BoxCollider>();
                    float length=(b-a).magnitude-.04f,width=r.c-.04f;
                    boxes[0].center=boxes[1].center=new Vector3(0,-.05f,0);
                    boxes[0].size=new Vector3(width,.4f,length-1.06f);
                    boxes[1].size=new Vector3(width-1.06f,.4f,length);
                    go.SetActive(true);
                    lots10Kerbs[id]=go;
                }
            }
        }
        void Lots10Init(){
            lots10Surface=Valley.NewMaterial("Lit");
            var palette=Lots10Mesh.Palette();
            lots10Surface.SetTexture("_BaseMap",palette);
            lots10Surface.SetColor("_BaseColor",Color.white);
            lots10Surface.SetFloat("_Smoothness",.18f);
            lots10Paint=new Material(stripeFinish){name="Lots10 paint",enableInstancing=true};
            lots10Paint.SetTexture("_BaseMap",palette);
            Material Bed(bool grass){
                var m=Valley.NewMaterial("Lit");
                m.SetTexture("_BaseMap",Lots10Mesh.Ground(grass));m.SetColor("_BaseColor",Color.white);m.SetFloat("_Smoothness",.08f);
                return m;
            }
            Physics.ContactModifyEvent-=Lots10NoContact;Physics.ContactModifyEvent+=Lots10NoContact;
            lots10Mulch=Bed(false);lots10Grass=Bed(true);
            lots10Slab=new Lots10Mesh{data=Data};lots10Soil=new Lots10Mesh{data=Data};lots10Turf=new Lots10Mesh{data=Data};
            lots10Kit=new Lots10Mesh{data=Data};lots10Flat=new Lots10Mesh{data=Data};lotsMarks18=new Lots10Mesh{data=Data};
            lots10Batches=new Lots10Batch[Cars18.Count*2];
            for(int i=0;i<lots10Batches.Length;i++)lots10Batches[i]=new Lots10Batch();
        }
        // Sort the cars round the eye into the near list (drawn one by one) and the ready batches.
        void Lots10Gather(Vector2 eye){
            long began=Stopwatch.GetTimestamp();
            lots10Near.Clear();lots10Contact.Clear();lots10Far=0;lots10FarCars.Clear();
            foreach(var b in lots10Batches){foreach(var list in b.paint.Values)list.Clear();b.panes.Clear();b.wheels.Clear();}
            var centre=Lots10.At(eye);
            int reach=Mathf.CeilToInt(Lots10.CarFar/Lots10.Span);
            for(int i=-reach;i<=reach;i++)for(int j=-reach;j<=reach;j++){
                if(!lots10.built.TryGetValue(centre+new Vector2Int(i,j),out var tile))continue;
                foreach(var car in tile.cars){
                    if(car.gone||car.roll>lots10Share)continue;
                    float d=(car.map-eye).sqrMagnitude;
                    if(d>car.far*car.far)continue;
                    if(d<Lots10.CarNear*Lots10.CarNear){lots10Near.Add(car);continue;}
                    lots10Far++;
                    // The far ones cast no shadow, so each frame draws only those in view (Lots10FarInView).
                    if(d>=Lots10.CarMiddle*Lots10.CarMiddle){lots10FarCars.Add(car);continue;}
                    var batch=lots10Batches[car.type*2];
                    int finish=fleet.Lots10Finish(car.paint);
                    if(!batch.paint.TryGetValue(finish,out var group))batch.paint[finish]=group=new List<Matrix4x4>(64);
                    group.Add(car.pose);batch.panes.Add(car.pose);
                    batch.wheels.Add(car.wheels[0]);batch.wheels.Add(car.wheels[1]);batch.wheels.Add(car.wheels[2]);batch.wheels.Add(car.wheels[3]);
                    lots10Contact.Add(car.contact);
                }
            }
            lots10From=eye;lots10Stale=false;
            double ms=(Stopwatch.GetTimestamp()-began)*1000.0/Stopwatch.Frequency;
            lots10GatherWorst=Math.Max(lots10GatherWorst,ms);
        }
        readonly List<Lots10.Car> lots10FarCars=new List<Lots10.Car>(1024);
        int lots10Shown;
        void Lots10FarInView(Vector3 eye){
            for(int i=1;i<lots10Batches.Length;i+=2){
                var b=lots10Batches[i];foreach(var list in b.paint.Values)list.Clear();b.panes.Clear();b.wheels.Clear();
            }
            lots10Shown=0;
            for(int k=0;k<lots10FarCars.Count;k++){
                var car=lots10FarCars[k];
                float x=car.pose.m03,y=car.pose.m13+.8f,z=car.pose.m23;
                bool seen=true;
                for(int p=0;p<4;p++){
                    var n=planes[p].normal;
                    if(n.x*x+n.y*y+n.z*z+planes[p].distance< -3.4f){seen=false;break;}
                }
                if(!seen)continue;
                lots10Shown++;
                var batch=lots10Batches[car.type*2+1];
                int finish=fleet.Lots10Finish(car.paint);
                if(!batch.paint.TryGetValue(finish,out var group))batch.paint[finish]=group=new List<Matrix4x4>(64);
                group.Add(car.pose);batch.panes.Add(car.pose);
                float dx=x-eye.x,dz=z-eye.z;
                if(dx*dx+dz*dz<250*250){batch.wheels.Add(car.wheels[0]);batch.wheels.Add(car.wheels[1]);batch.wheels.Add(car.wheels[2]);batch.wheels.Add(car.wheels[3]);}
            }
        }
        void Lots10Draw(Vector3 eye){
            var lots=Lots10Data();
            if(stripeFinish!=null)FollowMarks18(eye);
            if(lots==null||stripeFinish==null)return;
            lots10Watch.Restart();
            if(lots10Surface==null)Lots10Init();
            var at=new Vector2(eye.x,-eye.z);
            bool jumped=(at-lots10Seen).sqrMagnitude>60*60;
            lots10Seen=at;
            float hour=Valley.Hour,share=Lots10Share(hour);
            if(jumped||Mathf.Abs(Mathf.DeltaAngle(hour*15,lots10Hour*15))>15){lots10Share=share;lots10Hour=hour;lots10Stale=true;host.Lots10Resolid();}
            lots10Paint.SetFloat("_Smoothness",stripeFinish.GetFloat("_Smoothness"));
            var centre=Lots10.At(at);
            Lots10Stream(centre,jumped);
            Lots10Stand(at);
            if((lots10Wait--<=0&&lots10Stale)||(at-lots10From).sqrMagnitude>6*6){lots10Wait=12;Lots10Gather(at);}

            int poles=Mathf.CeilToInt(Lots10.PoleFar/Lots10.Span);
            var still=Matrix4x4.identity;
            lots10Drawn=0;
            var paint=new RenderParams(lots10Paint){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true};
            var near=new RenderParams(lots10Surface){shadowCastingMode=ShadowCastingMode.On,receiveShadows=true};
            var plain=new RenderParams(lots10Surface){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true};
            for(int i=-poles;i<=poles;i++)for(int j=-poles;j<=poles;j++){
                if(!lots.built.TryGetValue(centre+new Vector2Int(i,j),out var tile))continue;
                float dx=tile.centre.x-eye.x,dz=tile.centre.z-eye.z;
                float d=Mathf.Sqrt(dx*dx+dz*dz)-34;
                if(d>Lots10.PoleFar)continue;
                if(tile.poles)Lots10Mesh1(d<110?near:plain,tile.poles);
                if(d<tile.paintFar&&tile.paint)Lots10Mesh1(paint,tile.paint);
                if(d<tile.paintFar&&tile.marks&&!Marks18.Live)Lots10Mesh1(paint,tile.marks);
                if(d<Lots10.DetailFar&&tile.detail){
                    Lots10Mesh1(d<70?near:plain,tile.detail);
                    if(tile.soil)Lots10Mesh1(new RenderParams(lots10Mulch){receiveShadows=true},tile.soil);
                    if(tile.turf)Lots10Mesh1(new RenderParams(lots10Grass){receiveShadows=true},tile.turf);
                }else if(tile.slab)Lots10Mesh1(plain,tile.slab);
            }
            foreach(var car in lots10Near)
                if(!car.gone)fleet.Add(car.type,car.pose,car.paint,false,false,0,eye,planes);
            Lots10FarInView(eye);
            var alloy=fleet.Paints[0];
            for(int i=0;i<lots10Batches.Length;i++){
                var batch=lots10Batches[i];
                if(batch.panes.Count==0)continue;
                bool middle=(i&1)==0;
                fleet.Lots10Parts(i/2,middle?1:2,out var shell,out var windows,out var tire);
                foreach(var entry in batch.paint)fleet.Lots10Render(entry.Value,fleet.Paints[entry.Key],shell,middle);
                if(shell.subMeshCount>1)fleet.Lots10Render(batch.panes,fleet.Trim18(0),shell,middle,1);
                fleet.Lots10Render(batch.wheels,fleet.Sheet18(i/2)?fleet.Trim18(0):alloy,tire,middle);
                fleet.Lots10Render(batch.panes,fleet.WindowMaterial,windows,false);
            }
            fleet.Lots10Render(lots10Contact,fleet.ShadeMaterial,fleet.Lots10Ground,false);
            // Let go of tiles left far behind.
            if((lots10Sweep-=Time.unscaledDeltaTime)<0){
                lots10Sweep=2;
                Lots10.Tile drop=null;
                foreach(var tile in lots.built.Values){
                    float dx=tile.centre.x-eye.x,dz=tile.centre.z-eye.z;
                    if(dx*dx+dz*dz>Lots10.Keep*Lots10.Keep){drop=tile;break;}
                }
                if(drop!=null){Lots10Free(drop);lots.built.Remove(drop.key);lots10Sweep=0;}
            }
            double ms=lots10Watch.Elapsed.TotalMilliseconds;
            lots10Sum+=ms;lots10Frames++;
            if(!jumped)lots10Worst=Math.Max(lots10Worst,ms);
        }
        void Lots10Mesh1(in RenderParams how,Mesh mesh){Graphics.RenderMesh(how,mesh,0,Matrix4x4.identity);lots10Drawn++;}

        // Kerbs, poles, cart returns and cars stop the car and the walker like other street things.
        internal void Lots10Solid(Solid8World w,Vector2Int key,Solid8World.CellShapes into){
            var lots=Lots10Data();
            if(lots==null||!lots.cells.TryGetValue(key,out var list))return;
            long began=Stopwatch.GetTimestamp();
            float share=lots10Share<0?Lots10Share(Valley.Hour):lots10Share;
            foreach(int id in list){
                var r=lots.records[id];
                if(r.kind!=Lots10.Kind.Pole&&r.kind!=Lots10.Kind.Corral&&r.kind!=Lots10.Kind.Car)continue;
                var u=Lots10.U(r.a);
                float g=Data.Height(r.p);
                if(r.kind==Lots10.Kind.Pole)Solid8Circle(w,into,Solid8Source.Pole,r.p,.3f,g-.4f,g+8,.24f);
                else if(r.kind==Lots10.Kind.Corral)Solid8Rect(w,into,Solid8Source.Prop,r.p,u,r.c*.5f,r.b*.5f,g-.2f,g+1.1f,.22f);
                else{
                    if(r.v/255f>share)continue;
                    var tileKey=Lots10.At(r.p);
                    Lots10.Car car=null;
                    if(lots.built.TryGetValue(tileKey,out var tile))foreach(var c in tile.cars)if((c.map-r.p).sqrMagnitude<.01f){car=c;break;}
                    if(car!=null&&car.gone)continue;
                    int type=Lots10.Type(r);
                    Solid8Rect(w,into,Solid8Source.Car,r.p,new Vector2(-u.y,u.x),Valley.CarWidth[type]*.5f-.04f,
                        Valley.CarLength[type]*.5f-.05f,g-.2f,g+1.5f,.24f);
                }
            }
            lots10SolidWorst=Math.Max(lots10SolidWorst,(Stopwatch.GetTimestamp()-began)*1000.0/Stopwatch.Frequency);
        }
        // A lamp on every lot pole.
        void Lots10Lamps(Vector2Int cell,List<NightRig.Lamp> into){
            var lots=Lots10Data();
            if(lots==null||!lots.cells.TryGetValue(cell,out var list))return;
            foreach(int id in list){
                var r=lots.records[id];
                if(r.kind!=Lots10.Kind.Pole)continue;
                var lamp=NightLamp(Data.World(r.p,8.2f),2);
                // A shop lot is lit several times brighter than a street, and the pools of its poles overlap.
                lamp.reach=21;lamp.range=44;lamp.angle=162;lamp.power=2.6f;
                into.Add(lamp);
            }
        }
    }

    public sealed partial class Homecoming
    {
        // Rebuild the lot cells' shapes: the cars present have changed.
        internal void Lots10Resolid(){
            if(solid8==null||town.lots10==null)return;
            var mid=WorldData.Cell(player);
            for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++){
                var key=mid+new Vector2Int(x,y);
                if(town.lots10.cells.ContainsKey(key))solid8.Drop(key);
            }
        }
        // A lot car about to be hit hard goes loose, like a kerbside one.
        bool Lots10Watch(Vector2 mine,bool pinned18=false){
            if(town.lots10==null)return false;
            foreach(var car in town.lots10Near){
                if(car.gone||(car.map-shellMap).sqrMagnitude>8*8)continue;
                float gap=BoxGap(shellMap,shellForward,shellLength+.8f,shellWidth+.12f,car.map,car.forward,car.length,car.width,out var normal);
                if(pinned18){
                    gap=BoxGap(shellMap,shellForward,shellLength,shellWidth,car.map,car.forward,car.length,car.width,out normal);
                    if(gap>=Shove18Gap||Vector2.Dot(mine.normalized,normal)<=Pin18Side)continue;
                }else if(!(Vector2.Dot(mine,normal)>1&&gap<.12f+mine.magnitude*Step*3))continue;
                var slot=new ParkedSlot{map=car.map,forward=car.forward,type=car.type,paint=car.paint,pose=car.pose,length=car.length,width=car.width};
                Solid8Shape shape=null;
                int found=solid8.Query(car.map,.5f,solid8Found);
                for(int i=0;i<found;i++)if(solid8Found[i].source==Solid8Source.Car&&(solid8Found[i].c-car.map).sqrMagnitude<.01f){shape=solid8Found[i];break;}
                // Its static box first, so the loose car is not born inside it.
                if(shape!=null&&shape.slot>=0&&shape.slot<solid8Pool[0].Count&&solid8Pool[0][shape.slot].shape==shape)Solid8Release(solid8Pool[0][shape.slot],0);
                if(!Crash8WakeParked(in slot))return false;
                car.gone=true;town.lots10.gone.Add(car.id);
                if(shape!=null)solid8.Kill(shape);
                return true;
            }
            return false;
        }
    }
}
