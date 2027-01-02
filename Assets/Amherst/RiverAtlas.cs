using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class WorldData
    {
        // Applied once before the tile readers start. Driving, walking,
        // mesh colliders and shore tests all see the same triangulated bed.
        internal void RiverBed(int i,int j,int mm)
        {
            if(i<0 || i>=11000 || j<0 || j>=7800 || mm<=0 || mm>550)
                throw new InvalidDataException("River bed outside survey");
            var page=grading[i/48+j/48*256]??=new short[48*48];
            int offset=i%48+j%48*48;
            page[offset]=checked((short)(page[offset]-mm));
        }
    }

    public sealed partial class Neighborhood
    {
        // Baked in workspace town/tools/waterfleet/bake.py from MassDEP,
        // MassDOT and FHWA data. Roads © OpenStreetMap contributors, ODbL.
        sealed class RiverBatch
        {
            public int kind;
            public Vector2 velocity;
            public Vector3[] points;
        }
        struct RiverRail
        {
            public Vector2 centre,axis;
            public float length,offset;
        }
        readonly Dictionary<Vector2Int,List<RiverBatch>> riverTiles=new();
        readonly Dictionary<Vector2Int,List<RiverRail>> riverRails=new();
        // Keep triangle references in small bins for foot and tree queries.
        readonly Dictionary<Vector2Int,List<(Vector3[] points,int start)>> riverWet=new();
        static Vector2Int RiverBin(Vector2 p)=>Vector2Int.FloorToInt(p/12f);
        void RiverIndex(Vector3[] points)
        {
            for(int i=0;i<points.Length;i+=3){
                var a=points[i];var b=points[i+1];var c=points[i+2];
                var min=Vector3.Min(a,Vector3.Min(b,c));
                var max=Vector3.Max(a,Vector3.Max(b,c));
                var lo=RiverBin(new Vector2(min.x,-max.z));
                var hi=RiverBin(new Vector2(max.x,-min.z));
                for(int x=lo.x;x<=hi.x;x++)for(int z=lo.y;z<=hi.y;z++){
                    var key=new Vector2Int(x,z);
                    if(!riverWet.TryGetValue(key,out var list))riverWet[key]=list=new List<(Vector3[],int)>();
                    list.Add((points,i));
                }
            }
        }
        readonly Material[] riverFinish=new Material[5];

        static Vector2 RiverPair(BinaryReader input)=>new Vector2(input.ReadSingle(),input.ReadSingle());
        void ReadRiverAtlas()
        {
            using var input=new BinaryReader(File.OpenRead(Path.Combine(Application.streamingAssetsPath,"RiverAtlas.bytes")));
            if(input.ReadUInt32()!=0x31564952)throw new InvalidDataException("River atlas version");
            int beds=input.ReadInt32(),rails=input.ReadInt32(),count=input.ReadInt32();
            if(beds<0 || beds>500000 || rails<0 || rails>100 || count<0 || count>10000)
                throw new InvalidDataException("River atlas counts");
            for(int i=0;i<beds;i++)Data.RiverBed(input.ReadInt16(),input.ReadInt16(),input.ReadInt16());
            for(int i=0;i<rails;i++){
                var rail=new RiverRail{centre=RiverPair(input),axis=RiverPair(input),
                    length=input.ReadSingle(),offset=input.ReadSingle()};
                var reach=Vector2.one*(rail.length+rail.offset+3);
                var min=WorldData.Cell(rail.centre-reach);
                var max=WorldData.Cell(rail.centre+reach);
                for(int x=min.x;x<=max.x;x++)for(int z=min.y;z<=max.y;z++){
                    var key=new Vector2Int(x,z);
                    if(!riverRails.TryGetValue(key,out var list))riverRails[key]=list=new List<RiverRail>();
                    list.Add(rail);
                }
            }
            for(int i=0;i<count;i++){
                var cell=new Vector2Int(input.ReadInt16(),input.ReadInt16());
                int kind=input.ReadByte(),size=3*input.ReadUInt16();
                if(kind>4 || size==0 || size>63000)throw new InvalidDataException("River atlas batch");
                var batch=new RiverBatch{kind=kind,velocity=RiverPair(input),points=input.ReadMeshData<Vector3>(size)};
                if(!riverTiles.TryGetValue(cell,out var list))riverTiles[cell]=list=new List<RiverBatch>();
                list.Add(batch);
                if(kind<2)RiverIndex(batch.points);
            }
            if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("River atlas trailing data");
            if(Valley.Headless)return;
            for(int i=0;i<flight275Order.Length;i++)flight275Order[i]=i;
            riverFinish[0]=stream18;
            riverFinish[1]=lake;
            void Texture(int kind,string texture,float gloss,Color color){
                var mat=riverFinish[kind]=Lit(Resources.Load<Texture2D>(texture),gloss);
                mat.SetColor("_BaseColor",color);
            }
            Texture(2,"BankGranite",.17f,new Color(.69f,.64f,.49f));
            Texture(3,"CampusConcrete",.21f,new Color(.78f,.76f,.69f));
            Texture(4,"PavementGrain",.38f,new Color(.29f,.28f,.25f));
        }

        bool RiverRailHit(Vector2 p,float margin)
        {
            if(!riverRails.TryGetValue(WorldData.Cell(p),out var rails))return false;
            foreach(var r in rails){
                var d=p-r.centre;
                float side=Mathf.Abs(d.x*r.axis.y-d.y*r.axis.x);
                if(Mathf.Abs(Vector2.Dot(d,r.axis))<r.length+margin &&
                    Mathf.Abs(side-r.offset)<.11f+margin)return true;
            }
            return false;
        }

        bool RiverAtlasLevel(Vector2 p,out float level)
        {
            level=float.MinValue;
            if(!riverWet.TryGetValue(RiverBin(p),out var faces))return false;
            foreach(var (v,k) in faces){
                var a=v[k];var u=v[k+1]-a;var w=v[k+2]-a;
                float dx=p.x-a.x,dz=-p.y-a.z,det=u.x*w.z-u.z*w.x;
                if(Mathf.Abs(det)<1e-7f)continue;
                float s=(dx*w.z-dz*w.x)/det,t=(u.x*dz-u.z*dx)/det;
                if(s>=0 && t>=0 && s+t<=1)level=Mathf.Max(level,a.y+s*u.y+t*w.y);
            }
            return level>float.MinValue;
        }

        bool RiverWetRoot(Vector2 p)=>RiverAtlasLevel(p,out float h)&&Data.Height(p)<h;

        internal sealed class Flight275River {
            internal List<Flight275Bed> beds;
            internal List<(int shape,Matrix4x4[] poses)> shingle;
            internal List<Vector4> stones;
            internal readonly List<Tree> shrubs=new();
            internal int scan,keep,stage,bed,batch,offset;
        }

        void Flight275PrepareRiver(WorldData.Tile tile,ReadBuffers packet){
            if(!riverTiles.TryGetValue(tile.cell,out var batches))return;
            var river=packet.flight275River=new Flight275River();
            if(batches.Exists(static b=>b.kind==0))Flight275PrepareBed(tile,packet,river);
            foreach(var batch in batches)
                if(batch.kind==2)RiverShrubs(tile,river.shrubs,batch.points);
        }

        void RiverShrubs(WorldData.Tile tile,List<Tree> shrubs,Vector3[] banks)
        {
            var cell=tile.cell;
            var rng=new System.Random(unchecked(cell.x*15731+cell.y*81227));
            float R()=>(float)rng.NextDouble();
            // Break up the stone apron in clusters. Stay off paved shoulders
            // and put every plant in the same streamed cell as its root.
            for(int i=0;i<banks.Length;i+=6){
                if(R()>.57f)continue;
                var a=(banks[i]+banks[i+1]+banks[i+2])/3;
                var p=new Vector2(a.x,-a.z);
                if(Data.Nearest(tile,p).distance<10 || FabricOccupies(cell,p,1.5f))continue;
                int count=2+rng.Next(4);
                for(int j=0;j<count;j++){
                    var q=p+new Vector2(3*R()-1.5f,3*R()-1.5f);
                    if(WorldData.Cell(q)!=cell || RiverWetRoot(q))continue;
                    float size=.14f+.26f*R();
                    var rot=Quaternion.Euler(0,360*R(),0);
                    var scale=new Vector3(1.9f*size,size,1.55f*size);
                    int id=rng.Next(3);
                    var root=Data.World(q,-.11f);
                    shrubs.Add(new Tree(24+id,Matrix4x4.TRS(root,rot,scale),shrub:id==0?Evergreen13:Rhodo13));
                    if(j==0 && R()<.18f){
                        float h=.54f+R()*.45f;
                        shrubs.Add(new Tree(6+rng.Next(9),Matrix4x4.TRS(root,rot,new Vector3(h*1.15f,h,h))));
                    }
                }
            }
        }

        // Each atlas triangle owns its vertices. Bound the work of Unity's tangent pass.
        const int Flight275Vertices=3072;
        readonly int[] flight275Order=new int[Flight275Vertices];
        readonly List<Vector3> flight275Normals=new(Flight275Vertices);
        readonly Vector2[] flight275UV=new Vector2[Flight275Vertices];

        bool RiverAtlasTile(Block block,double until){
            var river=block.tile.scratch.flight275River;
            if(river==null)return true;
            var batches=riverTiles[block.tile.cell];
            var grove=block.grove;
            do{
                if(river.stage==0){
                    // Compact in place without changing the order of the surviving trees.
                    int end=Mathf.Min(grove.Count,river.scan+128);
                    while(river.scan<end){
                        var tree=grove[river.scan++];
                        if(!RiverWetRoot(new Vector2(tree.pose.m03,-tree.pose.m23)))grove[river.keep++]=tree;
                    }
                    if(river.scan<grove.Count)continue;
                    grove.RemoveRange(river.keep,grove.Count-river.keep);
                    // These bank plants arrive after FortCrossing has cleared the deck.
                    if(spanCells.ContainsKey(block.tile.cell))
                        river.shrubs.RemoveAll(tree=>CrossingAt(new Vector2(tree.pose.m03,-tree.pose.m23),1.6f,out _,out _)!=null);
                    grove.AddRange(river.shrubs);
                    river.stage++;
                }else if(river.stage==1){
                    if(river.beds!=null&&river.bed<river.beds.Count){
                        Flight275UploadBed(block,river.beds[river.bed++]);
                        continue;
                    }
                    river.stage++;
                }else if(river.stage==2){
                    if(block.waterStones==null)block.waterStones=river.stones;
                    else if(river.stones!=null)block.waterStones.AddRange(river.stones);
                    Flight275StandGravel(block,river.shingle);
                    river.stage++;
                }else{
                    var batch=batches[river.batch];
                    int count=Mathf.Min(Flight275Vertices,batch.points.Length-river.offset);
                    Flight275Upload(block,batch,river.offset,count);
                    river.offset+=count;
                    if(river.offset==batch.points.Length){
                        river.offset=0;
                        if(++river.batch==batches.Count)return true;
                    }
                }
            }while(Time.realtimeSinceStartupAsDouble<until);
            return false;
        }

        void Flight275Upload(Block block,RiverBatch batch,int start,int count){
            int kind=batch.kind;
            var points=batch.points;
            var mesh=new Mesh{name="Amherst waterway",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            mesh.SetVertices(points,start,count);
            mesh.SetTriangles(flight275Order,0,count,0);
            if(kind<2)WaterFrame(mesh,new System.ArraySegment<Vector3>(points,start,count));
            else{
                mesh.RecalculateNormals();
                mesh.GetNormals(flight275Normals);
                for(int i=0;i<count;i++){
                    var p=points[start+i];var n=flight275Normals[i];
                    flight275UV[i]=.34f*(Mathf.Abs(n.y)>.55f?new Vector2(p.x,p.z):
                        new Vector2(Mathf.Abs(n.x)>Mathf.Abs(n.z)?p.z:p.x,p.y));
                }
                mesh.SetUVs(0,flight275UV,0,count);mesh.RecalculateTangents();
            }
            if(kind>=2)mesh.UploadTextured();
            else mesh.UploadMeshData(false);
            (block.bridgeMeshes??=new List<Mesh>()).Add(mesh);
            var go=Make(block.root.transform,mesh.name,mesh,riverFinish[kind]);
            if(kind>=2)return;
            WaterRegister(go,kind==0?new Vector2(batch.velocity.x,-batch.velocity.y):Vector2.zero);
            var view=go.GetComponent<MeshRenderer>();
            view.Unbounced();view.shadowCastingMode=ShadowCastingMode.Off;
            if(kind==0){
                var flow=Vector2.ClampMagnitude(-batch.velocity,1.8f)/6;
                var props=flight275Props??=new MaterialPropertyBlock();
                props.Clear();
                props.SetVector("_FlowA",flow);
                props.SetVector("_FlowB",flow*1.45f+new Vector2(.008f,-.006f));
                view.SetPropertyBlock(props);
            }
        }
    }
}
