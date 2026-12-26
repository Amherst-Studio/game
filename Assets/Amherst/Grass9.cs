using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Real grass near the camera: small instanced clumps of individual blades that move in the vertex stage
// (Resources/Grass9) and thin out blade by blade into the ground's own colour. Four looks: mown lawn,
// rough verge, meadow and woodland floor. Off with -nograss9 and in classic runs.
// Test flags: -grass9d <factor> scales the blade count.
namespace Amherst {
    public sealed partial class Neighborhood {
        const int Grass9Mown=0,Grass9Verge=1,Grass9Field=2,Grass9Woods=3,Grass9Kinds=4;
        // Clump shapes of one kind: three of one metre, two of half a metre, one of a quarter.
        const int Grass9Shapes=6,Grass9Lods=4;
        // A level of detail holds only the blades that reach beyond its distance, so no blade ever pops.
        static readonly float[] grass9From={0,9,13,17};
        const float Grass9Far=21.5f;
        static readonly int[] grass9PerMetre={200,110,92,44};

        struct Grass9Clump { internal Matrix4x4 m; internal Vector2 at; internal float reach; internal int mesh; }
        sealed class Grass9Patch {
            internal Vector2Int key,cell;
            internal WorldData.Tile tile;
            internal Vector3 centre;
            internal int count,kind;
            internal readonly Grass9Clump[] clumps=new Grass9Clump[256];
        }
        sealed class Grass9Cell {
            internal MaterialPropertyBlock props;
            internal readonly List<Matrix4x4>[] lists=new List<Matrix4x4>[Grass9Kinds*Grass9Shapes*Grass9Lods];
            internal bool used;
        }
        bool grass9Ready,grass9Failed,grass9Full,grass9Bare;
        Material grass9Material;
        Mesh[] grass9Meshes;
        int[] grass9Blades;
        internal Vector2[][] grass9Roots;          // blade roots of each shape, for the probe
        readonly Dictionary<Vector2Int,Grass9Patch> grass9Patches=new Dictionary<Vector2Int,Grass9Patch>(256);
        readonly Stack<Grass9Patch> grass9Spare=new Stack<Grass9Patch>(256);
        readonly Dictionary<Vector2Int,Grass9Cell> grass9Cells=new Dictionary<Vector2Int,Grass9Cell>();
        readonly List<Vector2Int> grass9Gone=new List<Vector2Int>(256);
        readonly byte[] grass9Grid=new byte[81];
        readonly List<Vector2> grass9Houses=new List<Vector2>(64);
        internal float grass9Late=1e9f;              // nearest patch still unbuilt, metres
        readonly System.Diagnostics.Stopwatch grass9Clock=new System.Diagnostics.Stopwatch();
        Vector2 grass9Eye=new Vector2(1e9f,0);
        int grass9Hurry,grass9Frames,grass9Built,grass9Sent,grass9Calls,grass9Waiting;
        long grass9BladeSum;
        double grass9Ms,grass9Worst,grass9BuildWorst,grass9Draws;
        internal int Grass9Missing=>grass9Waiting;
        internal float Grass9Nearest=>grass9Late;

        bool Grass9Init(){
            grass9Ready=true;
            if(Valley.Off("grass9")){grass9Failed=true;Shader.SetGlobalFloat("_Grass9",0);return false;}
            var template=Resources.Load<Material>("Grass9/Grass9");
            if(template==null||!template.shader.isSupported){grass9Failed=true;Shader.SetGlobalFloat("_Grass9",0);Debug.LogWarning("AMHERST grass9 disabled: no shader");return false;}
            grass9Material=new Material(template){enableInstancing=true};
            Shader.SetGlobalFloat("_Grass9",1);
            float density=1;
            var args=Environment.GetCommandLineArgs();
            int flag=Array.IndexOf(args,"-grass9d");
            if(flag>=0&&flag+1<args.Length)float.TryParse(args[flag+1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out density);
            grass9Meshes=new Mesh[Grass9Kinds*Grass9Shapes*Grass9Lods];
            grass9Blades=new int[grass9Meshes.Length];
            grass9Roots=new Vector2[Grass9Kinds*Grass9Shapes][];
            for(int kind=0;kind<Grass9Kinds;kind++)for(int shape=0;shape<Grass9Shapes;shape++)
                for(int lod=0;lod<Grass9Lods;lod++)Grass9Mesh(kind,shape,lod,density);
            grass9Full=Array.IndexOf(args,"-grass9full")>=0;
            grass9Bare=Array.IndexOf(args,"-grass9bare")>=0;   // matched turf, no blades: the colour check
            Debug.Log($"AMHERST grass9 ready: {grass9Meshes.Length} clumps, density {density:F2}");
            return true;
        }
        internal void Grass9Release(){
            if(grass9Meshes!=null)foreach(var m in grass9Meshes)if(m)Destroy(m);
            if(grass9Material)Destroy(grass9Material);
            Grass18Release();
        }

        // ------------------------------------------------------------ meshes
        // The distance a blade reaches, from its place in the order of survival (0..1).
        static float Grass9Reach(float u){
            if(u<.1f)return Mathf.Lerp(Grass9Far,17,u/.1f);
            if(u<.3f)return Mathf.Lerp(17,13,(u-.1f)/.2f);
            if(u<.68f)return Mathf.Lerp(13,10,(u-.3f)/.38f);
            return Mathf.Lerp(10,7,(u-.68f)/.32f);
        }
        sealed class Grass9Builder {
            internal readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
            internal readonly List<Vector2> uv=new List<Vector2>(),root=new List<Vector2>(),side=new List<Vector2>();
            internal readonly List<Color> data=new List<Color>();
            internal readonly List<int> tri=new List<int>();
            internal int Add(Vector3 p,Vector3 normal,float kind,float t,Vector2 at,Vector2 half,Color c){
                v.Add(p);n.Add(normal);uv.Add(new Vector2(kind,t));root.Add(at);side.Add(half);data.Add(c);return v.Count-1;
            }
        }
        void Grass9Mesh(int kind,int shape,int lod,float density){
            float size=shape<3?1:shape<5?.5f:.25f;
            var random=new System.Random(7919+kind*271+shape*31);
            float R()=>(float)random.NextDouble();
            var m=new Grass9Builder();
            int count=Mathf.Max(1,Mathf.RoundToInt(grass9PerMetre[kind]*size*size*density));
            int across=Mathf.CeilToInt(Mathf.Sqrt(count));
            float step=size/across;
            var roots=new List<Vector2>(count);
            var tuft=Vector2.zero;float tuftHigh=1,tuftTurn=0;
            int blades=0;
            for(int i=0;i<count;i++){
                // Every level draws the same numbers, so a level is a true subset of the one before.
                float u=(i*.61803399f+.137f*shape)%1;
                int slot=(int)((long)i*(across*across)/count);
                var at=new Vector2(-size*.5f+(slot%across+R())*step,-size*.5f+(slot/across+R())*step);
                float r1=R(),r2=R(),r3=R(),r4=R(),r5=R(),r6=R();
                bool tall=kind==Grass9Field&&i%5<3;
                if(kind==Grass9Field){
                    // Meadow: tall stems in tufts over a short mat.
                    if(i%10==0){tuft=at;tuftHigh=.6f+.8f*r5;tuftTurn=r6*6.283f;}
                    if(tall)at=tuft+new Vector2(r5-.5f,r6-.5f)*.11f;
                }
                at.x=Mathf.Clamp(at.x,-size*.5f,size*.5f);at.y=Mathf.Clamp(at.y,-size*.5f,size*.5f);
                if(lod==0)roots.Add(at);
                float reach=Grass9Reach(tall?u*.45f:u);   // stems carry further than the mat
                // Three blades from one root: a plant, and three times the cover for one root's bookkeeping.
                for(int fan=0;fan<3;fan++){
                    float f1=R(),f2=R(),f3=R(),f4=R();
                    if(reach<=grass9From[lod])continue;
                    float high,half,lean;
                    if(kind==Grass9Mown){high=(.046f+.032f*r1*r1+(r2>.94f?.028f:0))*(.7f+.55f*f1);half=.0046f+.0028f*f2;lean=.25f+.9f*f3;}
                    else if(kind==Grass9Verge){high=(.13f+.17f*r1*r1+(r2>.9f?.12f:0))*(.6f+.65f*f1);half=.004f+.003f*f2;lean=.2f+.9f*f3;}
                    else if(kind==Grass9Woods){high=(.05f+.09f*r1*r1)*(.6f+.6f*f1);half=.0035f+.0025f*f2;lean=.4f+.8f*f3;}
                    else if(tall){high=(.26f+.3f*r1)*tuftHigh*(.7f+.45f*f1);half=.0034f+.0026f*f2;lean=.12f+.7f*f3;}
                    else{high=(.07f+.1f*r1)*(.6f+.7f*f1);half=.0036f+.0024f*f2;lean=.4f+.7f*f3;}
                    blades++;
                    float turn=r2*44+fan*2.094f+f4*1.3f;
                    if(tall)turn=tuftTurn+(r2-.5f)*3+(fan-1)*.7f+f4;
                    var toward=new Vector3(Mathf.Cos(turn),0,Mathf.Sin(turn));
                    var sideways=new Vector3(-toward.z,0,toward.x);
                    var face=Vector3.Cross(sideways,new Vector3(toward.x*lean,1,toward.z*lean)).normalized;
                    if(face.y<0)face=-face;
                    var normal=Vector3.Lerp(Vector3.up,face,.65f).normalized;
                    float own=Mathf.Repeat(r6+fan*.29f+f4*.2f,1);
                    var color=new Color(own,reach/32,kind==Grass9Mown?.07f:kind==Grass9Verge?.3f:kind==Grass9Field?.18f:.65f,0);
                    var root=at+new Vector2(toward.x,toward.z)*.006f;
                    var foot=new Vector3(root.x,-.006f,root.y);
                    var flat=new Vector2(sideways.x,sideways.z)*half;
                    Vector3 Spine(float t)=>foot+toward*(high*lean*.75f*t*t)+Vector3.up*(high*t*(1-.18f*lean*t*t));
                    int q=m.v.Count;
                    if(kind==Grass9Mown){
                        // Six centimetres of blade needs no joint.
                        m.Add(Spine(0),normal,kind,0,root,flat,color);m.Add(Spine(0),normal,kind,0,root,-flat,color);
                        m.Add(Spine(1),normal,kind,1,root,Vector2.zero,color);
                        m.tri.Add(q);m.tri.Add(q+1);m.tri.Add(q+2);
                    }else{
                        m.Add(Spine(0),normal,kind,0,root,flat,color);m.Add(Spine(0),normal,kind,0,root,-flat,color);
                        m.Add(Spine(.55f),normal,kind,.55f,root,flat*.72f,color);m.Add(Spine(.55f),normal,kind,.55f,root,-flat*.72f,color);
                        m.Add(Spine(1),normal,kind,1,root,Vector2.zero,color);
                        foreach(var k in new[]{0,1,2,2,1,3,2,3,4})m.tri.Add(q+k);
                        if(tall&&fan==0&&r5<.2f){
                            // A dry seed head.
                            var seed=color;seed.b=1;
                            var top=Spine(1);var up=(Spine(1)-Spine(.8f)).normalized;
                            int k0=m.v.Count;
                            m.Add(top,normal,kind,.8f,root,Vector2.zero,seed);
                            m.Add(top+up*.022f,normal,kind,.9f,root,flat*2,seed);m.Add(top+up*.022f,normal,kind,.9f,root,-flat*2,seed);
                            m.Add(top+up*.06f,normal,kind,1,root,Vector2.zero,seed);
                            foreach(var k in new[]{0,1,2,2,1,3})m.tri.Add(k0+k);
                        }
                    }
                }
            }
            // Plantain and dandelion rosettes pressed into one of the lawn's clumps.
            if(kind==Grass9Mown&&shape==2&&lod<2)for(int w=0;w<3;w++){
                var at=new Vector2(R()-.5f,R()-.5f)*.8f;
                float turn=R()*6.283f;
                for(int leaf=0;leaf<7;leaf++){
                    float a=turn+leaf*.9f+R()*.4f,length=.05f+.05f*R(),lift=.014f+.03f*R();
                    var toward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var flat=new Vector2(-toward.z,toward.x)*(.009f+.007f*R());
                    var color=new Color(R(),13f/32,0,0);
                    var foot=new Vector3(at.x,0,at.y);
                    int q=m.v.Count;
                    m.Add(foot,Vector3.up,4,.3f,at,Vector2.zero,color);
                    m.Add(foot+toward*(length*.62f)+Vector3.up*lift,Vector3.up,4,.7f,at,flat,color);
                    m.Add(foot+toward*(length*.62f)+Vector3.up*lift,Vector3.up,4,.7f,at,-flat,color);
                    m.Add(foot+toward*length+Vector3.up*(lift*.75f),Vector3.up,4,1,at,Vector2.zero,color);
                    foreach(var k in new[]{0,1,2,2,1,3})m.tri.Add(q+k);
                }
            }
            int id=((kind*Grass9Shapes+shape)*Grass9Lods)+lod;
            var mesh=new Mesh{name="Grass clump "+kind+" "+shape+" "+lod};
            mesh.indexFormat=m.v.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.SetVertices(m.v);mesh.SetNormals(m.n);mesh.SetUVs(0,m.uv);mesh.SetUVs(1,m.root);mesh.SetUVs(2,m.side);
            mesh.SetColors(m.data);mesh.SetTriangles(m.tri,0);
            var tangents=new Vector4[m.v.Count];
            for(int i=0;i<tangents.Length;i++)tangents[i]=new Vector4(1,0,0,1);
            mesh.tangents=tangents;
            mesh.bounds=new Bounds(new Vector3(0,.3f,0),new Vector3(size+.8f,.9f,size+.8f));
            mesh.UploadMeshData(true);
            grass9Meshes[id]=mesh;grass9Blades[id]=blades;
            if(lod==0)grass9Roots[kind*Grass9Shapes+shape]=roots.ToArray();
        }

        // ------------------------------------------------------------ patches
        // May a blade be rooted here?
        bool Grass9Clear(Block block,Vector2Int cell,Vector2 p,bool road,float margin){
            var tile=block.tile;
            var local=p-WorldData.Origin(cell);
            Color32 c=tile.At(p);
            if(c.b>c.r*1.65f||RiverOpening(p)||Data.lakes.Nearby(cell)&&Data.lakes.Distance(p)>-.6f)return false;
            if(YardPaved(tile,p,local,margin,road)||YardHouse(p,margin+.02f))return false;
            foreach(var t in nearTrunks)if((t.p-p).sqrMagnitude<t.girth*t.girth)return false;
            // Never within a road's width, whatever the page paints there.
            if(road){var near=Data.Nearest(tile,p);if(near.distance<near.width+Mathf.Max(margin,.14f)+.08f)return false;}
            var at=YardPoint(p,out _);
            return !YardFloored(p,at.y)&&!YardBed(block,p,local);
        }
        bool Grass9Corner(Block block,Vector2Int cell,Vector2 lo,int i,int j,bool road){
            int k=j*9+i;
            if(grass9Grid[k]==0)grass9Grid[k]=Grass9Clear(block,cell,lo+new Vector2(i,j)*.5f,road,.08f)?(byte)1:(byte)2;
            return grass9Grid[k]==1;
        }
        static readonly bool grassTall17=!Valley.Off("verge17");
        float Verge17(WorldData.Tile tile,Vector2 p){var near=Data.Nearest(tile,p);return near.distance-near.width;}
        // Which of the four looks belongs at a point.
        int Grass9Kind(WorldData.Tile tile,Vector2 p,bool road,bool homely,bool open){
            Color32 c=tile.At(p);
            if(c.a==9||c.a==10||c.a==13)return homely?Grass9Mown:Grass9Woods;
            if(c.a==12||c.a==14)return Grass9Verge;
            if(Campus10.Lawn(Data,p))return Grass9Mown;
            float wander=Mathf.PerlinNoise(p.x*.31f+11,p.y*.31f+5);
            if(road){
                // In town somebody mows up to the kerb; the wide rough strip belongs to country roads.
                float gap=Verge17(tile,p);bool kept=homely||!open;
                if(gap<(kept?.12f:!grassTall17?1.6f:2.2f)+wander*(kept?.3f:2.2f))return Grass9Verge;
            }
            // Open country is meadow, in broad stands with rough grass between.
            if(open&&!MownField(p))return Mathf.PerlinNoise(p.x*.045f+61,p.y*.045f+23)>.22f?Grass9Field:Grass9Verge;
            // A rough strip where nobody lives near.
            return !homely&&wander>.66f?Grass9Verge:Grass9Mown;
        }
        // Gathers the houses about a square for Grass9Look, and says whether this is open country.
        bool Grass9Around(Vector2Int cell,Vector2 centre){
            // Houses about: lawns are mown near them, open country is not.
            grass9Houses.Clear();
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
                if(!active.TryGetValue(cell+new Vector2Int(i,j),out var other))continue;
                var list=other.tile.houses;
                for(int k=0;k<list.Count;k++)if((list[k].center-centre).sqrMagnitude<52*52)grass9Houses.Add(list[k].center);
            }
            var district=Homecoming.Game!=null?Homecoming.Game.DistrictOf(centre):Valley.District.Residential;
            return district==Valley.District.Rural||district==Valley.District.Woods||district==Valley.District.Waterside;
        }
        void Grass9Make(Grass9Patch patch,Vector2Int key,Vector2Int cell){
            var block=active[cell];
            var tile=block.tile;
            var lo=(Vector2)key*4;var hi=lo+Vector2.one*4;var centre=lo+Vector2.one*2;
            GatherSolid(cell,lo,hi);
            GatherTrunks(centre);
            var nearest=Data.Nearest(tile,centre);
            bool road=nearest.distance-nearest.width<9;
            bool wild=Grass9Around(cell,centre);
            patch.key=key;patch.cell=cell;patch.tile=tile;patch.count=0;
            Array.Clear(grass9Grid,0,grass9Grid.Length);
            for(int j=0;j<4;j++)for(int i=0;i<4;i++){
                var middle=lo+new Vector2(i+.5f,j+.5f);
                int clear=0;
                for(int b=0;b<=2;b++)for(int a=0;a<=2;a++)if(Grass9Corner(block,cell,lo,2*i+a,2*j+b,road))clear++;
                if(clear==9&&Grass9Clear(block,cell,middle,road,.5f)){Grass9Put(patch,middle,1,road,wild);continue;}
                for(int b=0;b<2;b++)for(int a=0;a<2;a++){
                    var half=lo+new Vector2(i+.25f+.5f*a,j+.25f+.5f*b);
                    int x=2*i+a,y=2*j+b;
                    int corners=(Grass9Corner(block,cell,lo,x,y,road)?1:0)+(Grass9Corner(block,cell,lo,x+1,y,road)?1:0)+
                        (Grass9Corner(block,cell,lo,x,y+1,road)?1:0)+(Grass9Corner(block,cell,lo,x+1,y+1,road)?1:0);
                    if(corners==4&&Grass9Clear(block,cell,half,road,.24f)){Grass9Put(patch,half,.5f,road,wild);continue;}
                    // Nothing at all in the middle of a road or a floor.
                    if(corners==0&&!Grass9Clear(block,cell,half,road,.08f))continue;
                    for(int d=0;d<2;d++)for(int e=0;e<2;e++){
                        var quarter=half+new Vector2(e-.5f,d-.5f)*.25f;
                        if(Grass9Clear(block,cell,quarter,road,.19f))Grass9Put(patch,quarter,.25f,road,wild);
                    }
                }
            }
            patch.centre=YardPoint(centre,out _);
            grass9Built++;
        }
        // The kind at a point, once Grass9Around has gathered the houses. The undergrowth asks the same (Under18.cs).
        int Grass9Look(WorldData.Tile tile,Vector2 p,bool road,bool wild){
            float house=1e9f;
            for(int i=0;i<grass9Houses.Count;i++)house=Mathf.Min(house,(grass9Houses[i]-p).sqrMagnitude);
            // Ragged boundaries: a meadow does not stop on a ruled line.
            float ragged=(Mathf.PerlinNoise(p.x*.17f+3,p.y*.17f+9)-.5f)*16+(Valley.Hash01(p.x,p.y,73)-.5f)*5;
            float far=Mathf.Sqrt(house)+ragged;
            return Grass9Kind(tile,p,road,far<22,wild&&far>24);
        }
        void Grass9Put(Grass9Patch patch,Vector2 p,float size,bool road,bool wild){
            if(patch.count>=patch.clumps.Length)return;
            int kind=Grass9Look(patch.tile,p,road,wild);
            int hash=(int)(Valley.Hash01(p.x,p.y,71)*95.999f);
            int shape=size>.9f?hash%3:size>.4f?3+hash%2:5;
            // Short right against walls and trunks.
            bool edge=YardHouse(p,size*.5f+.3f);
            if(!edge)foreach(var t in nearTrunks)if((t.p-p).sqrMagnitude<(t.girth+size*.5f+.2f)*(t.girth+size*.5f+.2f)){edge=true;break;}
            var at=YardPoint(p,out var normal);
            float high=edge?(kind==Grass9Field?.3f:.55f):1;
            // Tallest right behind the curb, where no mower gets: the street ends at a soft wall.
            if(road&&grassTall17&&kind==Grass9Verge)high*=1+.55f*Mathf.Clamp01(1.4f-Verge17(patch.tile,p));
            if(kind==Grass9Field)high*=.55f+.9f*Mathf.PerlinNoise(p.x*.13f+27,p.y*.13f+1);
            var m=Matrix4x4.TRS(at,Quaternion.Euler(0,90*(hash/24),0),new Vector3(1,high,1));
            // Sheared to the slope, so blades stay upright with their roots on the ground.
            float gx=-normal.x/normal.y,gz=-normal.z/normal.y;
            m.m10=gx*m.m00+gz*m.m20;m.m12=gx*m.m02+gz*m.m22;
            patch.clumps[patch.count++]=new Grass9Clump{m=m,at=new Vector2(at.x,at.z),reach=size*.71f,mesh=kind*Grass9Shapes+shape};
        }

        static bool Grass9Lived(Block block,Vector2 p){
            var list=block.tile.houses;
            for(int i=0;i<list.Count;i++)if((list[i].center-p).sqrMagnitude<90*90)return true;
            return false;
        }
        // ------------------------------------------------------------ drawing
        void Grass9Draw(Camera cam){
            if(!grass9Ready&&!Grass9Init())return;
            if(grass9Failed)return;
            if(New18.On(New18.Grass)&&Grass18Draw(cam))return;   // one switch: Grass18.cs draws, or this does
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            var eye=cam.transform.position;
            var look=cam.transform.forward;
            var eyeMap=new Vector2(eye.x,-eye.z);
            if((eyeMap-grass9Eye).sqrMagnitude>8*8)grass9Hurry=40;
            grass9Eye=eyeMap;
            Grass9Globals();
            if(eye.y-Data.Height(eyeMap)>14){grass9Waiting=0;return;}
            foreach(var entry in grass9Cells.Values){entry.used=false;foreach(var list in entry.lists)list?.Clear();}
            grass9Clock.Restart();
            double budget=grass9Hurry>0?6:.25;
            if(grass9Hurry>0)grass9Hurry--;
            var flat=new Vector2(look.x,-look.z);
            if(flat.sqrMagnitude>.01f)flat.Normalize();
            var home=Vector2Int.FloorToInt(eyeMap/4);
            int rings=Mathf.CeilToInt(Grass9Far/4)+1;
            bool made=false;
            grass9Waiting=0;grass9Late=1e9f;
            for(int ring=0;ring<=rings;ring++)
            for(int j=-ring;j<=ring;j++)for(int i=-ring;i<=ring;i+=Math.Abs(j)==ring?1:Math.Max(1,2*ring)){
                var key=home+new Vector2Int(i,j);
                var middle=(Vector2)key*4+Vector2.one*2;
                var to=middle-eyeMap;
                float gap=to.magnitude;
                if(gap>Grass9Far+2.9f)continue;
                // Nothing to build behind the camera.
                if(gap>7&&Vector2.Dot(to,flat)<-3)continue;
                var cell=WorldData.Cell(middle);
                grass9Patches.TryGetValue(key,out var patch);
                if(patch!=null&&(!active.TryGetValue(cell,out var now)||now.tile!=patch.tile)){grass9Patches.Remove(key);grass9Spare.Push(patch);patch=null;}
                if(patch==null){
                    if(!YardCellReady(cell,eye)||made&&grass9Clock.Elapsed.TotalMilliseconds>budget){grass9Waiting++;grass9Late=Mathf.Min(grass9Late,gap);continue;}
                    patch=grass9Spare.Count>0?grass9Spare.Pop():new Grass9Patch();
                    Grass9Make(patch,key,cell);
                    grass9Patches[key]=patch;made=true;
                }
                if(patch.count==0||!Valley.Visible(patch.centre,3.2f))continue;
                if(!grass9Cells.TryGetValue(cell,out var cover))grass9Cells[cell]=cover=new Grass9Cell{props=new MaterialPropertyBlock()};
                cover.used=true;
                for(int n=0;n<patch.count;n++){
                    ref var item=ref patch.clumps[n];
                    float dx=item.at.x-eye.x,dz=item.at.y-eye.z;
                    float d=Mathf.Sqrt(dx*dx+dz*dz)-item.reach;
                    if(d>=Grass9Far*gfx15Reach||(n&3)>=gfx15Thin)continue;
                    int lod=grass9Full?0:d>=grass9From[3]?3:d>=grass9From[2]?2:d>=grass9From[1]?1:0;
                    int id=item.mesh*Grass9Lods+lod;
                    (cover.lists[id]??=new List<Matrix4x4>(64)).Add(item.m);
                }
            }
            double build=grass9Clock.Elapsed.TotalMilliseconds;
            foreach(var entry in grass9Cells){
                var cover=entry.Value;
                if(!cover.used||!active.TryGetValue(entry.Key,out var block)||block.baked==null)continue;
                var origin=WorldData.Origin(entry.Key);
                cover.props.SetTexture("_YardPage",block.baked);
                cover.props.SetVector("_YardCell",new Vector4(origin.x,origin.y,0,0));
                cover.props.SetColor("_YardWet",block.mat.GetColor("_BaseColor"));
                var args=new RenderParams(grass9Material){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true,
                    worldBounds=new Bounds(block.bounds.center,new Vector3(160,230,160)),matProps=cover.props,camera=cam};
                for(int id=0;id<cover.lists.Length;id++){
                    var list=cover.lists[id];
                    if(list==null||list.Count==0)continue;
                    for(int start=0;start<list.Count;start+=buffer.Length){
                        int count=Mathf.Min(buffer.Length,list.Count-start);
                        list.CopyTo(start,buffer,0,count);
                        if(!grass9Bare)Graphics.RenderMeshInstanced(args,grass9Meshes[id],0,buffer,count);
                        grass9Calls++;
                    }
                    grass9Sent+=list.Count;
                    grass9BladeSum+=(long)list.Count*grass9Blades[id];
                }
            }
            if(grass9Patches.Count>360){
                grass9Gone.Clear();
                foreach(var p in grass9Patches)if(((Vector2)p.Key*4-eyeMap).sqrMagnitude>(Grass9Far+12)*(Grass9Far+12))grass9Gone.Add(p.Key);
                foreach(var key in grass9Gone){grass9Spare.Push(grass9Patches[key]);grass9Patches.Remove(key);}
            }
            double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            grass9Ms+=ms;
            // The first frames after a jump build in a hurry behind a settling picture; report the rest.
            if(grass9Hurry==0){grass9Worst=Math.Max(grass9Worst,ms);grass9BuildWorst=Math.Max(grass9BuildWorst,build);}
            if(Valley.Testing&&++grass9Frames==240){
                Debug.Log(FormattableString.Invariant($"AMHERST grass9 cpu mean {grass9Ms/grass9Frames:F3} ms worst {grass9Worst:F2} ms (build {grass9BuildWorst:F2}) patches {grass9Patches.Count} made {grass9Built} clumps {grass9Sent/grass9Frames} blades {grass9BladeSum/grass9Frames} calls {grass9Calls/grass9Frames}"));
                grass9Frames=grass9Built=grass9Sent=grass9Calls=0;grass9BladeSum=0;grass9Ms=grass9Worst=grass9BuildWorst=0;
            }
        }
        void Grass9Globals(){
            var feet=Valley.PlayerPos;
            Shader.SetGlobalVector("_Grass9Feet",new Vector4(feet.x,feet.y,feet.z,Valley.OnFoot?.6f:0));
            var forward=Valley.CarRot*Vector3.forward;
            var f=new Vector2(forward.x,forward.z).normalized;
            var car=Valley.CarPos;
            Shader.SetGlobalVector("_Grass9Car",new Vector4(car.x,car.z,f.x,f.y));
            Shader.SetGlobalVector("_Grass9CarSize",new Vector4(2.25f,.98f,car.y,1));
        }
        // Everything built around the camera, for the probe: the map position of every sampled blade root.
        internal void Grass9Sample(List<Vector2> into,List<int> kinds,int every){
            if(New18.On(New18.Grass)&&grass18!=null){Grass18Sample(into,kinds,every);return;}
            foreach(var patch in grass9Patches.Values)for(int n=0;n<patch.count;n++){
                ref var item=ref patch.clumps[n];
                var roots=grass9Roots[item.mesh];
                for(int i=n%every;i<roots.Length;i+=every){
                    var w=item.m.MultiplyPoint3x4(new Vector3(roots[i].x,0,roots[i].y));
                    into.Add(new Vector2(w.x,-w.z));kinds.Add(item.mesh/Grass9Shapes);
                }
            }
        }
        internal void Grass9Clear9(){
            grass18?.Clear();
            foreach(var p in grass9Patches.Values)grass9Spare.Push(p);
            grass9Patches.Clear();
        }
    }
}
