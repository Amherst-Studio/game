using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class WorldData
    {
        internal void FortGradeNode(int x,int s,float bed){
            int i=x+3600,j=s+3100;
            var page=grading[i/48+j/48*256]??=new short[48*48];
            int k=i%48+j%48*48;
            page[k]=checked((short)(page[k]+Mathf.RoundToInt((bed-Height(new Vector2(x*3,s*3)))*1000)));
        }
    }

    public sealed partial class Neighborhood
    {
        // Same diagonal, vertices and tile edges as the street grid. UVs follow
        // distance down the channel, continuing through turns and tile seams.
        struct FortNode {
            public float bed,level;
            public Vector2 uv;
            public byte flags;
        }
        struct FortPlant {
            public Vector2 at,along;
            public float width,y;
            public int seed;
        }
        struct FortDeck {
            public Vector2 at,axis;
            public float length,width;
        }
        readonly Dictionary<Vector2Int,FortNode> fortGrid=new();
        readonly Dictionary<Vector2Int,List<Vector2Int>> fortQuads=new();
        readonly Dictionary<Vector2Int,List<FortPlant>> fortPlants=new();
        readonly HashSet<Vector2Int> fortCuts=new();
        readonly List<FortDeck> fortDecks=new();

        void ReadFort(){
            ConteInit();
            CrossingGrades();
            using var f=new BinaryReader(File.OpenRead(Path.Combine(Application.streamingAssetsPath,"FortFlow.bytes")));
            if(f.ReadUInt32()!=0x31545246)throw new InvalidDataException("Fort River header");
            int nodes=f.ReadInt32(),plants=f.ReadInt32(),decks=f.ReadInt32();
            if(nodes<1||nodes>160000||plants<0||plants>10000||decks<0||decks>100)
                throw new InvalidDataException("Fort River sizes");
            for(int i=0;i<nodes;i++){
                var p=new Vector2Int(f.ReadInt16(),f.ReadInt16());
                var n=new FortNode{bed=f.ReadSingle(),level=f.ReadSingle(),uv=RiverPair(f),flags=f.ReadByte()};
                if(Mathf.Abs(p.x)>1000||p.y<200||p.y>2100||!float.IsFinite(n.bed+n.level+n.uv.x+n.uv.y))
                    throw new InvalidDataException("Fort River vertex");
                Vector2 at=(Vector2)p*3;
                // The river survey cuts into the grist mill (TOA 16149).
                // Protect the foundation and interpolation margin on both
                // the collision grid and the separately rendered bed.
                if((at-new Vector2(-462.55f,3842.34f)).sqrMagnitude<17*17&&
                   FabricOccupies(WorldData.Cell(at),at,2.2f))n.bed=Mathf.Max(n.bed,-48.50f);
                fortGrid.Add(p,n);
                if((n.flags&2)==0)Data.FortGradeNode(p.x,p.y,n.bed);
                else for(int k=0;k<4;k++)fortCuts.Add(WorldData.Cell(at-new Vector2(k&1,k>>1)));
                if((n.flags&1)==0)continue;
                var cell=WorldData.Cell(at);
                if(!fortQuads.TryGetValue(cell,out var list))fortQuads[cell]=list=new();
                list.Add(p);
            }
            for(int i=0;i<plants;i++){
                var a=new FortPlant{at=RiverPair(f),along=RiverPair(f),width=f.ReadSingle(),y=f.ReadSingle(),seed=i+371};
                var lo=WorldData.Cell(a.at-Vector2.one*24);
                var hi=WorldData.Cell(a.at+Vector2.one*24);
                for(int x=lo.x;x<=hi.x;x++)for(int s=lo.y;s<=hi.y;s++){
                    var cell=new Vector2Int(x,s);
                    if(!fortPlants.TryGetValue(cell,out var list))fortPlants[cell]=list=new();
                    list.Add(a);
                }
            }
            for(int i=0;i<decks;i++)fortDecks.Add(new FortDeck{
                at=RiverPair(f),axis=RiverPair(f),length=f.ReadSingle(),width=f.ReadSingle()});
            if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("Fort River trailing data");
        }

        bool FortSample(Vector2 p,out float level,out float bottom){
            level=bottom=0;
            var q=p/3;
            var k=Vector2Int.FloorToInt(q);
            if(!fortGrid.TryGetValue(k,out var a)||(a.flags&1)==0)return false;
            var b=fortGrid[k+Vector2Int.right];var c=fortGrid[k+Vector2Int.up];
            float u=q.x-k.x,v=q.y-k.y;
            if(u+v>1){a=fortGrid[k+Vector2Int.one];(u,v)=(1-v,1-u);}
            level=a.level*(1-u-v)+b.level*u+c.level*v;
            bottom=a.bed*(1-u-v)+b.bed*u+c.bed*v;
            return true;
        }
        internal bool FortWater(Vector2 p,out float level)=>FortSample(p,out level,out _);
        internal float FortGround(Vector2 p)=>FortSample(p,out _,out float bed)?bed:Data.Height(p);
        internal bool FortBelow(Vector2 p,float y,out float bed){
            var span=CrossingAt(p,.25f,out float t,out _);
            if(span!=null&&!span.OnGrade&&Mathf.Abs(t)<span.end-.3f&&y<span.level+t*span.slope-1.4f){
                bed=FortGround(p);return true;
            }
            if(FortUnder(p,y)){bed=FortGround(p);return true;}
            bed=0;
            return fortCuts.Contains(WorldData.Cell(p))&&FortSample(p,out float level,out bed)
                &&bed<level+.2f&&y<level+.45f&&Data.Height(p)>bed+.1f;
        }

        // Preserve the road for tyres and for pedestrians above the water.
        // Only the visible terrain and people beneath the span follow its bed.
        void FortLower(Vector2Int cell,ReadBuffers packet){
            if(!fortCuts.Contains(cell))return;
            var v=packet.terrain;
            packet.contact=(Vector3[])v.Clone();
            for(int i=0;i<v.Length;i++){
                var key=Vector2Int.RoundToInt(new Vector2(v[i].x,-v[i].z)/3);
                if(fortGrid.TryGetValue(key,out var n)&&(n.flags&2)!=0)v[i].y=n.bed;
            }
            PrepareGrid(packet);
        }

        void FortTile(Block block){
            if(Valley.Headless)return;
            var cell=block.tile.cell;
            if(fortQuads.TryGetValue(cell,out var quads)){
                block.grove.RemoveAll(tree=>FortCleared(new Vector2(tree.pose.m03,-tree.pose.m23)));
                var points=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
                var ids=new Dictionary<Vector2Int,int>();
                int Vertex(Vector2Int key){
                    if(ids.TryGetValue(key,out int id))return id;
                    var n=fortGrid[key];ids[key]=id=points.Count;
                    points.Add(new Vector3(key.x*3,n.level,-key.y*3));uv.Add(n.uv);
                    return id;
                }
                foreach(var k in quads){
                    int a=Vertex(k),b=Vertex(k+Vector2Int.right),c=Vertex(k+Vector2Int.up),d=Vertex(k+Vector2Int.one);
                    indices.Add(a);indices.Add(b);indices.Add(c);
                    indices.Add(b);indices.Add(d);indices.Add(c);
                }
                var mesh=new Mesh{name="Fort River",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.UploadMeshData(false);
                (block.bridgeMeshes??=new List<Mesh>()).Add(mesh);
                var view=Make(block.root.transform,mesh.name,mesh,stream18).GetComponent<MeshRenderer>();
                view.Unbounced();view.shadowCastingMode=ShadowCastingMode.Off;
                WaterRegister(view.gameObject,Vector2.zero,true);
                FortFinish(mesh,view);
                WaterBed(block,quads);
                FortGravel(block,quads);
            }
            if(fortPlants.TryGetValue(cell,out var plants))
                foreach(var a in plants)FortCover(block,a.at,a.along,a.width,a.y,a.seed);
            foreach(var deck in fortDecks)if(WorldData.Cell(deck.at)==cell)FortSpanRoad(block,deck);
        }

        void FortSpanRoad(Block block,FortDeck deck){
            var top=new FortBatch();var fascia=new FortBatch();
            var side=new Vector2(-deck.axis.y,deck.axis.x);
            Vector3 At(float t,float w)=>Data.World(deck.at+t*deck.axis+w*side,-.024f);
            float half=deck.width*.5f,end=deck.length*.5f;
            int rows=Mathf.CeilToInt(2*deck.length),cols=Mathf.CeilToInt(2*deck.width);
            for(int i=0;i<rows;i++){
                float a=Mathf.Lerp(-end,end,i/(float)rows),b=a+deck.length/rows;
                for(int j=0;j<cols;j++){
                    float l=Mathf.Lerp(-half,half,j/(float)cols),r=l+deck.width/cols;
                    top.Face(At(a,l),At(b,l),At(b,r),At(a,r));
                }
                foreach(float w in new[]{-half,half})
                    fascia.Beam(At(a,w)-Vector3.up*.3f,At(b,w)-Vector3.up*.3f,.32f,.6f,Vector3.up);
            }
            top.MapTrail();top.Attach(block,"Fort crossing",groundLooks[1]);
            fascia.Attach(block,"Fort deck edge",riverFinish[3]);
        }
    }
}
