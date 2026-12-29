using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Lake Wyola: what the game knows about the piece of land north of the old map (StreamingAssets/Amherst/lake). Heights,
// ground cover, trees, roads, docks and water, read once on the loader's thread and never changed afterwards. The old
// map's files stay as they are; WorldData asks here first for the cells of the lake.
namespace Amherst
{
    internal sealed class Lake27Data
    {
        // The 3 m lattice of the ground: the first vertex, on the numbers WorldData uses (x+10800, y+9300).
        internal const int X0=5040,Y0=-14544,I0=5280,J0=-1748,Wide=1585,High=2049;
        // South of this line the old map has its own ground; the last row of the lake lies in the old map's first cells.
        internal const float Seam=-8400,Settled=-8412;
        const int Size=WorldData.Size;
        internal sealed class Dock
        {
            internal Vector2 a,b;internal float half,top;internal bool head;
            Vector2 Along=>(b-a).normalized;
            // Distance from the deck's edge: below zero on it.
            internal float Gap(Vector2 p){
                var f=Along;var d=p-a;float t=Vector2.Dot(d,f),s=Mathf.Abs(d.x*f.y-d.y*f.x),far=(b-a).magnitude;
                float gap=Box(t-far*.5f,far*.5f,s,half);
                return head?Mathf.Min(gap,Box(t-far+1.22f,1.22f,s,1.638f)):gap;
            }
            static float Box(float t,float along,float s,float across){
                float x=Mathf.Abs(t)-along,y=s-across;
                return x<=0&&y<=0?Mathf.Max(x,y):Mathf.Sqrt(Mathf.Pow(Mathf.Max(0,x),2)+Mathf.Pow(Mathf.Max(0,y),2));
            }
            internal Vector2 Nearest(Vector2 p){
                var f=Along;var side=new Vector2(-f.y,f.x);var d=p-a;
                return a+f*Mathf.Clamp(Vector2.Dot(d,f),0,(b-a).magnitude)+side*Mathf.Clamp(Vector2.Dot(d,side),-half,half);
            }
        }
        internal sealed class Sheet{internal float level;internal Vector2[] points;internal int[] index;}
        internal struct Shrub{internal int kind;internal Vector2 at;internal float turn,height;}
        internal struct Plant{internal int model;internal Vector2 at;internal float turn,height;internal int seed;}

        internal readonly float Level;
        internal readonly Lake27Berth Berth;
        internal readonly List<Dock> docks=new List<Dock>();
        internal readonly List<Vector3> boats=new List<Vector3>();                 // x, y, compass way of the bow in radians
        internal readonly List<(string part,Vector2 at,float turn)> floats=new List<(string,Vector2,float)>();
        internal readonly List<Sheet> sheets=new List<Sheet>();
        internal readonly List<(float width,Vector3[] line)> streams=new List<(float,Vector3[])>();   // x, y, height
        internal readonly (Vector2 a,Vector2 b,float down,float top,float foot) spill;
        readonly HashSet<Vector2Int> strip=new HashSet<Vector2Int>();
        readonly short[] ground=new short[Wide*High];
        readonly byte[] body=new byte[Wide*High];                                  // 0 dry, else number of the sheet plus one
        readonly byte[] cover,trees;
        readonly Dictionary<Vector2Int,int> coverAt=new Dictionary<Vector2Int,int>();
        readonly Dictionary<Vector2Int,(int first,int count)> treesAt=new Dictionary<Vector2Int,(int,int)>();
        int treeRows;
        readonly byte[] farKind,farWood;const int FarWide=199,FarHigh=223,FarStep=24;
        readonly Dictionary<Vector2Int,List<Dock>> dockGrid=new Dictionary<Vector2Int,List<Dock>>();
        readonly Dictionary<Vector2Int,List<Shrub>> shrubs=new Dictionary<Vector2Int,List<Shrub>>();
        readonly Dictionary<Vector2Int,List<Plant>> planted=new Dictionary<Vector2Int,List<Plant>>();
        readonly Dictionary<Vector2Int,List<float[]>> bays=new Dictionary<Vector2Int,List<float[]>>();
        readonly Dictionary<Vector2Int,List<WorldData.Footprint>> solids=new Dictionary<Vector2Int,List<WorldData.Footprint>>();
        readonly List<Vector2[]> clear=new List<Vector2[]>();
        readonly List<(string name,float width,bool loose,Vector2[] line)> lanes=new List<(string,float,bool,Vector2[])>();
        readonly Dictionary<Vector2Int,int[]> roadsAt=new Dictionary<Vector2Int,int[]>();
        internal int FirstRoad{get;private set;}=int.MaxValue;
        // Set once with the town's data, for the few places that have only a cell to go by.
        static Lake27Data live;

        // Null without the lake's files, or when one is broken: the map then ends where it always did.
        internal static Lake27Data Load(string root){
            live=null;
            string folder=Path.Combine(root,"lake");
            if(!File.Exists(Path.Combine(folder,"ground.bin"))){Debug.LogError("AMHERST lake absent: no lake/ground.bin");return null;}
            try{
                var watch=System.Diagnostics.Stopwatch.StartNew();
                live=new Lake27Data(folder);
                Debug.Log($"AMHERST lake ready: {live.strip.Count} cells, {live.lanes.Count} roads, {live.docks.Count} docks, {live.sheets.Count} waters, {watch.ElapsedMilliseconds} ms");
                return live;
            }catch(Exception e){Debug.LogException(e);return live=null;}
        }
        static Vector2[] Line(JToken data){
            var a=data.ToObject<float[]>();var p=new Vector2[a.Length/2];
            for(int i=0;i<p.Length;i++)p[i]=new Vector2(a[i*2],a[i*2+1]);
            return p;
        }
        static List<T> At<T>(Dictionary<Vector2Int,List<T>> all,Vector2Int key){
            if(!all.TryGetValue(key,out var list))all[key]=list=new List<T>();
            return list;
        }
        Lake27Data(string folder){
            ReadGround(Path.Combine(folder,"ground.bin"));
            LakeviewGrade66();
            cover=File.ReadAllBytes(Path.Combine(folder,"cover.bin"));
            if(BitConverter.ToUInt32(cover,0)!=0x31434b4c||BitConverter.ToInt32(cover,8)!=72)throw new InvalidDataException("Expected LKC1");
            for(int i=0,at=12,n=BitConverter.ToInt32(cover,4);i<n;i++,at+=4+72*72){
                var key=new Vector2Int(BitConverter.ToInt16(cover,at),BitConverter.ToInt16(cover,at+2));
                if(key.y>-59)continue;
                strip.Add(key);coverAt.Add(key,at+4);
            }
            trees=File.ReadAllBytes(Path.Combine(folder,"trees.bin"));
            if(BitConverter.ToUInt32(trees,0)!=0x31544b4c)throw new InvalidDataException("Expected LKT1");
            {
                int n=BitConverter.ToInt32(trees,4);treeRows=8+n*12;
                for(int i=0,at=8;i<n;i++,at+=12)treesAt.Add(new Vector2Int(BitConverter.ToInt16(trees,at),BitConverter.ToInt16(trees,at+2)),
                    (BitConverter.ToInt32(trees,at+4),BitConverter.ToInt32(trees,at+8)));
            }
            using(var r=new BinaryReader(File.OpenRead(Path.Combine(folder,"far.bin")))){
                if(r.ReadUInt32()!=0x31464b4c)throw new InvalidDataException("Expected LKF1");
                if(r.ReadInt32()!=X0||r.ReadInt32()!=Y0||r.ReadInt32()!=FarWide||r.ReadInt32()!=FarHigh||r.ReadInt32()!=FarStep)throw new InvalidDataException("Far ground");
                r.ReadInt32();r.BaseStream.Seek(FarWide*FarHigh*2,SeekOrigin.Current);
                farKind=r.ReadBytes(FarWide*FarHigh);farWood=r.ReadBytes(FarWide*FarHigh);
                if(farWood.Length!=FarWide*FarHigh)throw new InvalidDataException("Far ground truncated");
            }
            var place=JObject.Parse(File.ReadAllText(Path.Combine(folder,"places.json")));
            Level=(float)place["level"];
            var berth=place["berth"];
            var ties=(JArray)berth["ties"];
            Berth=new Lake27Berth{at=new Vector2((float)berth["at"][0],(float)berth["at"][1]),heading=(float)berth["heading"]*Mathf.Deg2Rad,ties=new Vector3[ties.Count]};
            for(int i=0;i<ties.Count;i++)Berth.ties[i]=new Vector3((float)ties[i][0],(float)ties[i][2],-(float)ties[i][1]);
            foreach(var d in place["docks"]){
                var dock=new Dock{a=new Vector2((float)d[0],(float)d[1]),b=new Vector2((float)d[2],(float)d[3]),half=(float)d[4]*.5f,top=(float)d[5],head=(int)d[6]!=0};
                docks.Add(dock);
                var lo=WorldData.Cell(Vector2.Min(dock.a,dock.b)-Vector2.one*5);var hi=WorldData.Cell(Vector2.Max(dock.a,dock.b)+Vector2.one*5);
                for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++)At(dockGrid,new Vector2Int(x,y)).Add(dock);
            }
            foreach(var b in place["boats"])boats.Add(new Vector3((float)b[0],(float)b[1],(float)b[2]*Mathf.Deg2Rad));
            foreach(var f in place["floats"])floats.Add(((string)f[0],new Vector2((float)f[1],(float)f[2]),(float)f[3]*Mathf.Deg2Rad));
            foreach(var w in place["water"])sheets.Add(new Sheet{level=(float)w["level"],points=Line(w["points"]),index=w["index"].ToObject<int[]>()});
            foreach(var s in place["streams"]){
                var rows=(JArray)s["p"];var line=new Vector3[rows.Count];
                for(int i=0;i<line.Length;i++)line[i]=new Vector3((float)rows[i][0],(float)rows[i][1],(float)rows[i][2]);
                streams.Add(((float)s["w"],line));
            }
            var fall=place["spill"];
            spill=(new Vector2((float)fall["a"][0],(float)fall["a"][1]),new Vector2((float)fall["b"][0],(float)fall["b"][1]),(float)fall["down"]*Mathf.Deg2Rad,(float)fall["top"],(float)fall["foot"]);
            foreach(var c in place["clear"])clear.Add(Line(c));
            foreach(var b in place["bays"]){
                var p=new Vector2((float)b[0],(float)b[1]);
                At(bays,WorldData.Cell(p)).Add(new[]{p.x,p.y,(float)b[2]*Mathf.Deg2Rad,(int)b[3]%6});
            }
            foreach(var s in place["shrubs"]){
                var p=new Vector2((float)s[1],(float)s[2]);
                At(shrubs,WorldData.Cell(p)).Add(new Shrub{kind=(int)s[0],at=p,turn=(float)s[3],height=(float)s[4]});
            }
            int seed=0;
            foreach(var t in place["trees"]){
                var p=new Vector2((float)t[1],(float)t[2]);
                At(planted,WorldData.Cell(p)).Add(new Plant{model=(int)t[0],at=p,turn=(float)t[3],height=(float)t[4],seed=seed++});
            }
            foreach(var r in place["roads"])lanes.Add(((string)r[0],(float)r[1],(int)r[2]!=0,Line(r[3])));
            using(var r=new BinaryReader(File.OpenRead(Path.Combine(folder,"solids.bin"))))
                for(int n=r.ReadInt32();n>0;n--){
                    var p=new Vector2(r.ReadSingle(),r.ReadSingle());var half=new Vector2(r.ReadSingle(),r.ReadSingle());float turn=r.ReadSingle(),high=r.ReadSingle();
                    At(solids,WorldData.Cell(p)).Add(new WorldData.Footprint{center=p,half=half,cos=Mathf.Cos(turn),sin=Mathf.Sin(turn),
                        poly=Array.Empty<Vector2>(),tall=high,rally=true,low=high<1.7f});
                }
            FillWater();
        }
        // Spread the Lakeview rise across 18 m of road and shoulder before any tile reads it.
        void LakeviewGrade66(){
            const int x=(7048-X0+1)/3,z=(-13100-Y0+1)/3,radius=6,side=radius*2+1;
            var patch=new short[side*side];
            for(int j=-radius;j<=radius;j++)for(int i=-radius;i<=radius;i++){
                int k=(z+j)*Wide+x+i;
                float distance=Mathf.Sqrt(i*i+j*j);
                if(distance>=radius||ground[k]==short.MinValue)continue;
                int sum=0,total=0;
                for(int v=-3;v<=3;v++)for(int u=-3;u<=3;u++){
                    int h=ground[k+v*Wide+u];
                    if(h==short.MinValue)continue;
                    int weight=(4-Mathf.Abs(u))*(4-Mathf.Abs(v));
                    sum+=weight*h;total+=weight;
                }
                float blend=Mathf.SmoothStep(1,0,Mathf.InverseLerp(3,radius,distance));
                patch[(j+radius)*side+i+radius]=(short)Mathf.RoundToInt(blend*(sum/(float)total-ground[k]));
            }
            for(int j=0;j<side;j++)for(int i=0;i<side;i++)
                ground[(z+j-radius)*Wide+x+i-radius]+=patch[j*side+i];
        }
        // Second differences of centimetres, rows then columns, deflated: see tools' join.py.
        void ReadGround(string file){
            using var source=File.OpenRead(file);using var r=new BinaryReader(source);
            if(r.ReadUInt32()!=0x31474b4c||r.ReadInt32()!=X0||r.ReadInt32()!=Y0||r.ReadInt32()!=Wide||r.ReadInt32()!=High||r.ReadInt32()!=ground.Length*2)
                throw new InvalidDataException("Expected LKG1");
            var raw=new byte[ground.Length*2];
            using(var stream=new DeflateStream(source,CompressionMode.Decompress))
                for(int at=0;at<raw.Length;){
                    int n=stream.Read(raw,at,raw.Length-at);
                    if(n<=0)throw new EndOfStreamException("Lake ground truncated");
                    at+=n;
                }
            Buffer.BlockCopy(raw,0,ground,0,raw.Length);
            unchecked{
                for(int k=Wide;k<ground.Length;k++)ground[k]+=ground[k-Wide];
                for(int j=0;j<High;j++)for(int i=1;i<Wide;i++)ground[j*Wide+i]+=ground[j*Wide+i-1];
            }
        }
        // Which water stands over which vertex of the lattice, and one vertex beyond the shore. Whether a point is under
        // water then follows from the ground's height, which gives the shore line its real course.
        void FillWater(){
            for(int s=0;s<sheets.Count;s++){
                var p=sheets[s].points;var t=sheets[s].index;
                for(int k=0;k+2<t.Length;k+=3){
                    Vector2 a=p[t[k]],b=p[t[k+1]],c=p[t[k+2]];
                    var lo=Vector2.Min(a,Vector2.Min(b,c));var hi=Vector2.Max(a,Vector2.Max(b,c));
                    int i0=Mathf.Max(0,Mathf.CeilToInt((lo.x-X0)/3)),i1=Mathf.Min(Wide-1,Mathf.FloorToInt((hi.x-X0)/3));
                    int j0=Mathf.Max(0,Mathf.CeilToInt((lo.y-Y0)/3)),j1=Mathf.Min(High-1,Mathf.FloorToInt((hi.y-Y0)/3));
                    for(int j=j0;j<=j1;j++)for(int i=i0;i<=i1;i++){
                        var q=new Vector2(X0+i*3,Y0+j*3);
                        if(Side(a,b,q)>=-.01f&&Side(b,c,q)>=-.01f&&Side(c,a,q)>=-.01f)body[j*Wide+i]=(byte)(s+1);
                    }
                }
            }
            var inner=(byte[])body.Clone();
            for(int j=1;j<High-1;j++)for(int i=1;i<Wide-1;i++){
                int k=j*Wide+i;
                if(inner[k]!=0)continue;
                for(int v=-1;v<=1&&body[k]==0;v++)for(int u=-1;u<=1;u++)if(inner[k+v*Wide+u]!=0){body[k]=inner[k+v*Wide+u];break;}
            }
        }
        static float Side(Vector2 a,Vector2 b,Vector2 p)=>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);

        // ---------------------------------------------------------------- the ground
        internal bool Strip(Vector2Int cell)=>strip.Contains(cell);
        // Without the town's data at hand: a cell of the lake?
        internal static bool In(Vector2Int cell)=>cell.y<=-59&&live!=null&&live.strip.Contains(cell);
        // The height of a vertex of the 3 m lattice, WorldData's numbers. False where the old map's own height stays.
        internal bool Ground(int i,int j,out float y){
            y=0;
            int c=i-I0,r=j-J0;
            if((uint)c>=Wide||(uint)r>=High)return false;
            int v=ground[r*Wide+c];
            if(v==short.MinValue)return false;
            y=v*.01f;return true;
        }
        // Metres between a point north of the old map's end and the edge of the lake's land, below zero outside.
        internal float Rim(Vector2 p){
            var cell=WorldData.Cell(p);
            if(!strip.Contains(cell))return -1;
            float best=Size;
            for(int v=-1;v<=1;v++)for(int u=-1;u<=1;u++){
                var key=cell+new Vector2Int(u,v);
                if(key.y>-59||strip.Contains(key))continue;
                var o=WorldData.Origin(key);
                float x=Mathf.Max(0,Mathf.Max(o.x-p.x,p.x-o.x-Size)),y=Mathf.Max(0,Mathf.Max(o.y-p.y,p.y-Mathf.Min(o.y+Size,-8390)));
                best=Mathf.Min(best,Mathf.Sqrt(x*x+y*y));
            }
            return best;
        }
        // Metres to the end of the map in the old map's last row, where the lake's road leaves it.
        internal float Gate(Vector2 p){
            var cell=WorldData.Cell(new Vector2(p.x,-8420));
            float north=p.y+8390;
            if(!strip.Contains(cell))return north;
            float x=p.x-cell.x*Size,side=Size;
            if(!strip.Contains(cell+Vector2Int.left))side=Mathf.Min(side,x);
            if(!strip.Contains(cell+Vector2Int.right))side=Mathf.Min(side,Size-x);
            return Mathf.Sqrt(side*side+north*north)+(side>=Size?Size:0);
        }

        // ---------------------------------------------------------------- water and docks
        internal bool Water(Vector2 p,out float level){
            level=0;
            if(p.y>Seam)return false;
            int i=Mathf.RoundToInt((p.x-X0)/3),j=Mathf.RoundToInt((p.y-Y0)/3);
            if((uint)i>=Wide||(uint)j>=High)return false;
            int s=body[j*Wide+i];
            if(s==0)return false;
            level=sheets[s-1].level;return true;
        }
        // The dock at or beside a point, the nearest one within reach.
        internal Dock DockAt(Vector2 p,float reach){
            if(p.y>Seam||!dockGrid.TryGetValue(WorldData.Cell(p),out var list))return null;
            Dock found=null;float best=Mathf.Max(reach,0);
            foreach(var dock in list){float gap=dock.Gap(p);if(gap<=best){best=gap;found=dock;}}
            return found;
        }

        // ---------------------------------------------------------------- what grows and what lies there
        // 0 wood, 1 meadow, 2 lawn, 3 marsh, 4 sand, 5 water, 6 yard, 7 bare; -1 outside the lake's cells.
        internal int Cover(Vector2 p){
            if(p.y>Seam)return -1;
            var cell=WorldData.Cell(p);
            if(!coverAt.TryGetValue(cell,out int at))return -1;
            var d=(p-WorldData.Origin(cell))*.5f;
            return cover[at+Mathf.Clamp((int)d.y,0,71)*72+Mathf.Clamp((int)d.x,0,71)];
        }
        // Outside the lake's cells: 1 evergreen, 2 broadleaf, 3 water, 4 marsh, and the height of the wood in metres.
        int Beyond(Vector2 p,out float wood){
            int i=Mathf.RoundToInt((p.x-X0)/FarStep),j=Mathf.RoundToInt((p.y-Y0)/FarStep);
            if((uint)i<FarWide&&(uint)j<FarHigh){int k=j*FarWide+i;wood=farWood[k]*.2f;return farKind[k];}
            // No survey here: the wood that stands all around, evergreen in stands.
            wood=15+9*Mathf.PerlinNoise(p.x*.013f+7,p.y*.013f+31);
            return Mathf.PerlinNoise(p.x*.006f+101,p.y*.006f+57)>.56f?1:2;
        }
        // The cells around the lake that the old map never had.
        internal bool Around(Vector2Int cell)=>cell.x>=20&&cell.x<=82&&cell.y<=(strip.Contains(cell)?-59:-60)&&cell.y>=-116;
        // The land cover page of a cell in the old map's own colours and codes, 2 per metre.
        internal void Paint(Vector2Int cell,byte[] page){
            const int side=WorldData.Pixels;
            var origin=WorldData.Origin(cell);
            bool own=coverAt.TryGetValue(cell,out int at);
            for(int j=0;j<side;j++){
                float y=origin.y+j*.5f+.25f;
                if(y>=Seam)break;
                for(int i=0;i<side;i++){
                    float x=origin.x+i*.5f+.25f;
                    // The survey's 2 m squares, their edges frayed.
                    float dx=(Mathf.PerlinNoise(x*.55f+3,y*.55f+17)-.5f)*3,dy=(Mathf.PerlinNoise(x*.55f+71,y*.55f+5)-.5f)*3;
                    int kind;
                    if(own)kind=cover[at+Mathf.Clamp((int)((i*.5f+.25f+dx)*.5f),0,71)+72*Mathf.Clamp((int)((j*.5f+.25f+dy)*.5f),0,71)];
                    else{
                        int far=Beyond(new Vector2(x+dx*6,y+dy*6),out _);
                        kind=far==3?5:far==4?3:far==1?8:0;
                    }
                    int k=4*(j*side+i);
                    bool lawn=kind==2||kind==6;
                    page[k]=(byte)(lawn?141:146);page[k+1]=(byte)(lawn?156:155);page[k+2]=(byte)(lawn?69:67);
                    page[k+3]=(byte)(kind==0?9:kind==8?10:kind==3?14:kind==4?Sand:kind==5||kind==7?Soil:255);
                }
            }
        }
        internal const int Sand=19,Soil=20;       // C-CAP's own numbers for shore and bare land
        // Neither grass nor flowers: water, beach and trodden earth.
        internal bool Bare(Vector2 p){
            int kind=Cover(p);
            return kind==4||kind==5||kind==7||kind==3&&Water(p,out _);
        }
        // The survey's order (pine, hemlock, oak, red maple, two sugar maples, birch, elm) in the numbers of Flora13's models.
        static readonly int[] Kinds={6,7,2,3,0,1,4,5};
        internal IEnumerable<Plant> Trees(Vector2Int cell){
            if(treesAt.TryGetValue(cell,out var page)){
                var origin=WorldData.Origin(cell);
                for(int n=0,at=treeRows+page.first*12;n<page.count;n++,at+=12){
                    var p=origin+new Vector2(BitConverter.ToUInt16(trees,at+2),BitConverter.ToUInt16(trees,at+4))*.01f;
                    if(p.y>=Settled||Cleared(p))continue;
                    yield return new Plant{model=Kinds[trees[at]],seed=trees[at+1]+n*256,at=p,height=BitConverter.ToUInt16(trees,at+6)*.01f,
                        turn=BitConverter.ToUInt16(trees,at+8)*(360f/65536)};
                }
            }
            if(planted.TryGetValue(cell,out var own))foreach(var t in own)yield return t;
        }
        bool Cleared(Vector2 p){
            foreach(var ring in clear){
                bool inside=false;
                for(int i=0,j=ring.Length-1;i<ring.Length;j=i++){
                    Vector2 a=ring[i],b=ring[j];
                    if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
                }
                if(inside)return true;
            }
            return false;
        }
        internal List<Shrub> Shrubs(Vector2Int cell)=>shrubs.TryGetValue(cell,out var list)?list:null;
        // The far forest's page of a cell, as in ValleyTrees: 144 squares of 12 m, a place in each and a height, the
        // high bit for evergreens. Null outside.
        internal byte[] Woods(Vector2Int cell){
            if(cell.y>-60||!Around(cell))return null;
            var page=new byte[288];
            var origin=WorldData.Origin(cell);
            if(strip.Contains(cell)){
                foreach(var t in Trees(cell)){
                    var d=t.at-origin;
                    int i=Mathf.Clamp((int)(d.x/12),0,11),j=Mathf.Clamp((int)(d.y/12),0,11),k=2*(j*12+i);
                    if((page[k+1]&127)!=0)continue;                                // the tallest comes first
                    page[k]=(byte)(Mathf.Clamp((int)(d.x-i*12),0,11)|Mathf.Clamp((int)(d.y-j*12),0,11)<<4);
                    page[k+1]=(byte)(Mathf.Clamp(Mathf.RoundToInt(t.height/.4f),1,127)|(t.model>=6?128:0));
                }
                return page;
            }
            for(int s=0;s<144;s++){
                float u=Valley.Hash01(cell.x*12+s%12,cell.y*12+s/12,2701),v=Valley.Hash01(cell.x*12+s%12,cell.y*12+s/12,2702);
                int a=(int)(u*11.9f),b=(int)(v*11.9f);
                int kind=Beyond(origin+new Vector2(s%12*12+a+.5f,s/12*12+b+.5f),out float wood);
                if(kind!=1&&kind!=2||wood<3)continue;
                page[2*s]=(byte)(a|b<<4);
                page[2*s+1]=(byte)(Mathf.Clamp(Mathf.RoundToInt(wood*(.82f+.3f*u*v+.1f*u)/.4f),1,127)|(kind==1?128:0));
            }
            return page;
        }

        // ---------------------------------------------------------------- roads
        // Adds the lake's roads to the town's lists before they are read: rows of routes.bin, their nodes and links, and
        // the profile the road rules keep. Roads meet where they share a point; the first node is the old road's end.
        internal void AddRoads(JObject map,Streets rules){
            var roads=(JArray)map["roads"];var nodes=(JArray)map["nodes"];
            FirstRoad=roads.Count;
            if(rules.pavement.Length!=FirstRoad)throw new InvalidDataException("Road profiles do not fit the lake");
            int total=FirstRoad+lanes.Count;
            Array.Resize(ref rules.pavement,total);Array.Resize(ref rules.direction,total);Array.Resize(ref rules.lanes,total);Array.Resize(ref rules.limit,total);
            var known=new Dictionary<Vector2,int>();
            for(int i=0;i<nodes.Count;i++){
                float y=(float)nodes[i][1];
                if(y<Seam+1)known[new Vector2((float)nodes[i][0],y)]=i;
            }
            int joined=0;
            int Node(Vector2 p){
                if(known.TryGetValue(p,out int id))return id;
                known[p]=nodes.Count;nodes.Add(new JArray(p.x,p.y));
                return nodes.Count-1;
            }
            void Link(int a,int b){
                var row=(JArray)nodes[a];
                for(int k=2;k<row.Count;k++)if((int)row[k]==b)return;
                row.Add(b);
            }
            int old=nodes.Count;
            for(int n=0;n<lanes.Count;n++){
                var lane=lanes[n];int id=FirstRoad+n;
                var flat=new JArray();
                foreach(var p in lane.line){flat.Add(p.x);flat.Add(p.y);}
                roads.Add(new JArray(lane.name,lane.loose?0:1,flat));
                var widths=new float[lane.line.Length];Array.Fill(widths,lane.width);
                rules.pavement[id]=widths;rules.lanes[id]=lane.loose?1:2;rules.limit[id]=lane.loose?15:30;
                int last=-1;
                foreach(var p in lane.line){
                    int at=Node(p);
                    if(at<old)joined++;
                    if(last>=0&&last!=at){Link(last,at);Link(at,last);}
                    last=at;
                }
                var cells=new HashSet<Vector2Int>();
                for(int k=1;k<lane.line.Length;k++){
                    var lo=WorldData.Cell(Vector2.Min(lane.line[k-1],lane.line[k])-Vector2.one*24);
                    var hi=WorldData.Cell(Vector2.Max(lane.line[k-1],lane.line[k])+Vector2.one*24);
                    for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++)cells.Add(new Vector2Int(x,y));
                }
                foreach(var cell in cells){
                    roadsAt.TryGetValue(cell,out var list);
                    list=list??Array.Empty<int>();Array.Resize(ref list,list.Length+1);list[list.Length-1]=id;
                    roadsAt[cell]=list;
                }
            }
            if(joined==0)Debug.LogError("AMHERST lake: no road joins the old map");
        }
        internal bool Loose(int road)=>road>=FirstRoad&&road-FirstRoad<lanes.Count&&lanes[road-FirstRoad].loose;

        // ---------------------------------------------------------------- one cell for the streamer
        // Everything a tile read brings for the lake's side of it.
        internal void Fill(WorldData.Tile tile,WorldData data,byte[] reuse,byte[] groundPage,bool flight41=false){
            var cell=tile.cell;
            if(roadsAt.TryGetValue(cell,out var ids)){
                var all=new int[tile.roadIds.Length+ids.Length];
                tile.roadIds.CopyTo(all,0);ids.CopyTo(all,tile.roadIds.Length);
                tile.roadIds=all;
            }
            if(!Around(cell))return;
            if(tile.pixels==null){
                tile.pixels=reuse??new byte[WorldData.Pixels*WorldData.Pixels*4];
                if(tile.ground==null)tile.ground=data.groundwork?.Read(cell,groundPage);
            }
            // North of the seam the flight samples Cover at each root instead
            // of painting 82,944 pixels that will never reach a ground mesh.
            if(!flight41||cell.y>=-59)Paint(cell,tile.pixels);
            if(!strip.Contains(cell))return;
            if(bays.TryGetValue(cell,out var cars))foreach(var c in cars){
                var p=new Vector2(c[0],c[1]);int id=44+(int)c[3];float s=id==44?.925f:id==47?.934f:id==48?.952f:id==49?.964f:.945f;
                tile.instances.Add(new JArray(id,p.x,data.Height(p),p.y,c[2],s,s+.022f,s));
            }
            if(solids.TryGetValue(cell,out var things))tile.houses.AddRange(things);
        }
    }
}
