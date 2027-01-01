using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Kind=Amherst.KerbsideKit.Kind;

namespace Amherst
{
    // Deterministic placement of street furniture and yard objects. A cell is built
    // once its neighbours are resident, a little every frame, from the road centre
    // lines, the half metre walk field, building footprints and the baked landmark
    // mesh (so nothing lands inside a lamp, bench or wall that is already there).
    internal sealed partial class KerbsideProps
    {
        public struct Hit{public Vector2 position;public float radius;public bool loose;}
        public struct Placed{public Vector2 position,forward;public Kind kind;public bool urban;public float lift;public long postKey;}
        // Benches within 'radius' metres of a map point. Appends.
        public static void Benches(Vector2 map,float radius,List<Placed> into){
            if(current==null)return;
            foreach(var pair in current.cells)foreach(var p in pair.Value.placed)
                if(p.kind==Kind.Bench&&(p.position-map).sqrMagnitude<radius*radius)into.Add(p);
        }
        static KerbsideProps current;
        // Props within 'radius' metres of a map point. 'loose' ones are small enough to knock over. Appends.
        public static void Near(Vector2 map,float radius,List<Hit> into){
            if(current==null||into==null)return;
            var first=WorldData.Cell(map-Vector2.one*(radius+2));
            var last=WorldData.Cell(map+Vector2.one*(radius+2));
            for(int x=first.x;x<=last.x;x++)for(int y=first.y;y<=last.y;y++){
                if(!current.cells.TryGetValue(new Vector2Int(x,y),out var cell))continue;
                foreach(var p in cell.placed){
                    if(p.postKey!=0&&current.game.solid8?.broken.Contains(p.postKey)==true)continue;
                    var info=KerbsideKit.Info[(int)p.kind];
                    float reach=radius+info.radius;
                    if((p.position-map).sqrMagnitude<=reach*reach)into.Add(new Hit{position=p.position,radius=info.radius,loose=info.loose});
                }
            }
        }

        public sealed class CellData{
            internal CellData previous;
            internal Mesh uncut;         // identifies the uncut landmark raster on a porch rebuild
            public readonly List<Placed> placed=new List<Placed>(64);
            public bool floors;          // built knowing where the porch floors and steps are
            public byte[] solid;          // baked geometry between .35 and 2.2 m above ground, half metre grid
            public float urbanRoad,otherRoad;
            public bool done;
        }
        const int Grid=300;
        public enum Why{OnRoad,InBuilding,Blocked,Junction}
        readonly Homecoming game;
        readonly WorldData data;
        readonly Neighborhood town;
        public readonly PropField field=new PropField();
        public readonly Dictionary<Vector2Int,CellData> cells=new Dictionary<Vector2Int,CellData>(64);
        // Keep collision on the visible props until their replacements are ready.
        internal CellData Standing30(Vector2Int at)=>cells.TryGetValue(at,out var c)?c.previous??c:null;
        readonly HashSet<Vector2Int> resident=new HashSet<Vector2Int>();
        readonly Vector2[] half=new Vector2[(int)Kind.Count];
        public readonly int[] totals=new int[(int)Kind.Count];
        public readonly int[] rejected=new int[4];
        public int built,maxPerCell,instances;
        public double worstSlice,worstStep;
        // Totals per build stage (read back, landmark raster, context, streets, yards) for the probe.
        public readonly double[] stageTime=new double[5],stageWorst=new double[5];
        public long triangles,busySlices;
        public int slow,slowWithCollect;
        int stage;
        Texture2D atlas;
        IEnumerator<bool> job;
        Vector3[] points=new Vector3[1024];
        int[] order=Array.Empty<int>();
        public int scanned,unscanned;
        Vector2Int jobKey;
        readonly Stopwatch watch=new Stopwatch();
        bool announced;

        [Serializable] sealed class FixtureFile{
            public int version;
            public string sourceDate;
            public Fixture[] items;
        }
        [Serializable] sealed class Fixture{
            public long id;
            public string kind;
            public float x,z,yaw;
            public bool hasYaw;
            [NonSerialized] public bool reported;
        }
        readonly Dictionary<Vector2Int,List<Fixture>> fixtures=new Dictionary<Vector2Int,List<Fixture>>();
        static bool FiniteFixture(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);

        void LoadFixtures(){
            var asset=Resources.Load<TextAsset>("StreetFixtures");
            if(!asset){UnityEngine.Debug.LogWarning("AMHERST missing Resources/StreetFixtures.json");return;}
            FixtureFile file;
            try{file=JsonUtility.FromJson<FixtureFile>(asset.text);}
            catch(ArgumentException e){
                UnityEngine.Debug.LogWarning("AMHERST invalid StreetFixtures JSON: "+e.Message);
                return;
            }
            if(file==null||file.version!=1||file.items==null||string.IsNullOrWhiteSpace(file.sourceDate)){
                UnityEngine.Debug.LogWarning("AMHERST expected StreetFixtures v1 with sourceDate and items");
                return;
            }
            // First valid row owns the ID and exact point, even across cell rebuilds.
            var ids=new HashSet<long>();
            var pointsUsed=new HashSet<Vector2>();
            int invalid=0,duplicates=0;
            foreach(var f in file.items){
                if(f==null||f.id<=0||(f.kind!="bench"&&f.kind!="hydrant")||
                   !FiniteFixture(f.x)||!FiniteFixture(f.z)||(f.hasYaw&&!FiniteFixture(f.yaw))){
                    invalid++;continue;
                }
                var p=new Vector2(f.x,f.z);
                if(ids.Contains(f.id)||pointsUsed.Contains(p)){duplicates++;continue;}
                ids.Add(f.id);pointsUsed.Add(p);
                var k=WorldData.Cell(p);
                if(!fixtures.TryGetValue(k,out var list))fixtures.Add(k,list=new List<Fixture>());
                list.Add(f);
            }
            UnityEngine.Debug.Log("AMHERST StreetFixtures "+file.sourceDate+" indexed="+ids.Count+
                " invalid="+invalid+" duplicates="+duplicates);
        }

        void PlaceFixture(Fixture f){
            var p=new Vector2(f.x,f.z);
            // Map south is positive. Stand handles the bench mesh reversal.
            float angle=f.hasYaw?(f.yaw%360f)*Mathf.Deg2Rad:0;
            var forward=new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle));
            Clear(p,null,out var street);
            var kind=f.kind=="bench"?Kind.Bench:Kind.Hydrant;
            if(!Place(kind,p,forward,Urban(p),street,mapped:true)&&!f.reported){
                f.reported=true;
                UnityEngine.Debug.LogWarning("AMHERST StreetFixtures rejected "+f.kind+" "+f.id+" "+lastRejection);
            }
        }

#if UNITY_EDITOR
        internal int CheckStreetEvidence(out int complete,out int benches,out int hydrants){
            complete=benches=hydrants=0;
            var seen=new HashSet<long>();
            foreach(var pair in cells){
                if(!pair.Value.done)continue;
                complete++;
                foreach(var prop in pair.Value.placed){
                    if(prop.kind!=Kind.Bench&&prop.kind!=Kind.Hydrant)continue;
                    string kind=prop.kind==Kind.Bench?"bench":"hydrant";
                    var match=fixtures.TryGetValue(pair.Key,out var list)?
                        list.Find(f=>f.kind==kind&&prop.position.Equals(new Vector2(f.x,f.z))):null;
                    if(match==null||!seen.Add(match.id))throw new InvalidOperationException($"Unexpected {kind} at {prop.position}");
                    if(prop.kind==Kind.Bench)benches++;else hydrants++;
                }
            }
            return seen.Count;
        }
#endif
        public KerbsideProps(Homecoming owner,WorldData world,Neighborhood view){
            game=owner;data=world;town=view;current=this;
            LoadFixtures();
            var material=Valley.NewMaterial("Lit");
            atlas=KerbsideKit.Atlas();
            material.SetTexture("_BaseMap",atlas);
            material.SetColor("_BaseColor",Color.white);
            material.SetFloat("_Smoothness",.34f);
            material.enableInstancing=true;
            field.material=material;
            for(int i=0;i<(int)Kind.Count;i++){
                var kind=(Kind)i;
                bool authored=Props32Town.Furniture(kind,out var bounds);
                Mesh near=null,far=null;
                bool madeNear=false,madeFar=false;
                string name="Props29/"+kind+"/"+kind;
                var model=Valley.Headless?null:Resources.Load<GameObject>(name);
                if(model){
                    foreach(var part in model.GetComponentsInChildren<MeshFilter>(true)){
                        if(part.name.EndsWith("_LOD0"))near=part.sharedMesh;
                        else if(part.name.EndsWith("_LOD1"))far=part.sharedMesh;
                    }
                }
                var own=model?Resources.Load<Material>(name):null;
                if(authored){
                    if(!Valley.Headless&&(!near||!far||!own))UnityEngine.Debug.LogError("Incomplete town prop "+name);
                    // Draw the imported meshes themselves. A copy of one that scripts cannot read has bounds and
                    // counts but nothing to draw: benches, bins and firewood were invisible that way.
                    if(!near||!far||!own){
                        near=new Mesh{bounds=bounds};far=new Mesh{bounds=bounds};
                        madeNear=madeFar=true;
                    }
                }else{
                    if(!near){near=KerbsideKit.Build(kind,false);madeNear=true;}
                    if(!far){far=KerbsideKit.Build(kind,true);madeFar=true;}
                }
                var box=authored?bounds:near.bounds;
                half[i]=new Vector2(Mathf.Max(box.max.x,-box.min.x),Mathf.Max(box.max.z,-box.min.z));
                int type=field.Register(near,far,KerbsideKit.Info[i].reach,madeNear,madeFar);
                if(own)field.Own(type,own);
                if(kind==Kind.Planter&&own&&!madeNear&&!madeFar)field.NearDetail(type,PlanterFlowers);
            }
        }
        // The imported trough already has a tall centre plant. Fill its two low ends without
        // reading the trough mesh, changing its clearance or adding another street placement.
        Mesh[] flowers;
        Material flowerMaterial;
        bool triedFlowers;
        (Mesh,Material) PlanterFlowers(Vector2 p){
            if(!Urban(p))return default;
            if(!triedFlowers){
                triedFlowers=true;
                try{MakeFlowers();}
                catch(Exception error){
                    ReleaseFlowers();
                    UnityEngine.Debug.LogWarning("Street planter detail unavailable: "+error.Message);
                }
            }
            if(flowers==null)return default;
            return (flowers[(int)(Valley.Hash01(p.x,p.y,731)*flowers.Length)],flowerMaterial);
        }
        void ReleaseFlowers(){
            if(flowers!=null)foreach(var mesh in flowers)if(mesh)UnityEngine.Object.Destroy(mesh);
            flowers=null;flowerMaterial=null; // The shared material and original plants belong to Resources.
        }
        void MakeFlowers(){
            flowerMaterial=Resources.Load<Material>("Props29/CornStalks/CornStalks");
            if(!flowerMaterial)return;
            var mums=new Mesh[3];
            for(int i=0;i<mums.Length;i++){
                Autumn21Mesh.Levels(Autumn21Mesh.MumBase+i,out _,out var plant);
                if(!plant||!plant.isReadable||plant.subMeshCount!=1||plant.GetIndexCount(0)>159*3)return;
                mums[i]=plant;
            }
            // Opaque earth swatch in the shared foliage atlas. Bury the flowerpots just under the rim.
            var uv=new Vector2(32f/2048,224f/2048);
            var tangent=new Vector4(1,0,0,-1);
            var soil=new Mesh();
            try{
                soil.vertices=new[]{new Vector3(-.56f,.40f,-.10f),new Vector3(-.56f,.40f,.22f),
                                    new Vector3(.56f,.40f,.22f),new Vector3(.56f,.40f,-.10f)};
                soil.normals=new[]{Vector3.up,Vector3.up,Vector3.up,Vector3.up};
                soil.tangents=new[]{tangent,tangent,tangent,tangent};
                soil.uv=new[]{uv,uv,uv,uv};
                soil.triangles=new[]{0,1,2,0,2,3};
                var parts=new[]{
                    new CombineInstance{mesh=soil,transform=Matrix4x4.identity},
                    new CombineInstance{transform=Matrix4x4.TRS(new Vector3(-.402f,.25f,.06f),Quaternion.identity,Vector3.one*.74f)},
                    new CombineInstance{transform=Matrix4x4.TRS(new Vector3(.402f,.25f,.06f),Quaternion.Euler(0,180,0),Vector3.one*.74f)}
                };
                flowers=new Mesh[mums.Length];
                for(int i=0;i<flowers.Length;i++){
                    parts[1].mesh=mums[i];parts[2].mesh=mums[(i+1)%mums.Length];
                    var mesh=flowers[i]=new Mesh{name="Street flowers "+i,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                    mesh.CombineMeshes(parts,true,true);
                    mesh.UploadMeshData(true);
                }
            }finally{UnityEngine.Object.Destroy(soil);}
        }
        public void Attach(Vector2Int key)=>resident.Add(key);
        // Streaming: cells ahead of travel come first, a cell that is already
        // close enough to be seen gets a larger slice, and a rebuild keeps the old props on screen until it is done.
        PropField.Bucket spare13;
        bool urgent13;
        static float Gap13(Vector2Int k,Vector2 p)=>Mathf.Sqrt(Neighborhood.Gap2(k,p));
        public void Retire(Vector2Int key){
            resident.Remove(key);field.Drop(key);
            if(cells.TryGetValue(key,out var cell)){
                instances-=cell.placed.Count;cells.Remove(key);
            }
            if(job!=null&&jobKey==key){job.Dispose();job=null;spare13=null;}
        }
        public void Dispose(){
            if(current==this)current=null;
            job?.Dispose();job=null;
            field.Destroy();
            ReleaseFlowers();
            if(field.material!=null)UnityEngine.Object.Destroy(field.material);
            if(atlas!=null)UnityEngine.Object.Destroy(atlas);
        }
        public bool Idle(Vector2 player){
            if(job!=null)return false;
            return !Next(player,out _);
        }
        bool Next(Vector2 player,out Vector2Int key){
            key=default;
            var at=WorldData.Cell(player);
            float best=float.PositiveInfinity;
            foreach(var k in resident){
                if(Mathf.Abs(k.x-at.x)>2||Mathf.Abs(k.y-at.y)>2)continue;
                if(cells.TryGetValue(k,out var c)&&c.done&&(c.floors||!town.FabricFloorsReady(k)))continue;
                bool ring=true;
                for(int x=-1;x<=1&&ring;x++)for(int y=-1;y<=1;y++)
                    if(!town.Resident(new Vector2Int(k.x+x,k.y+y))){ring=false;break;}
                if(!ring)continue;
                float d=(WorldData.Origin(k)+Vector2.one*72-player).sqrMagnitude;
                var lead=new Vector2(Valley.PlayerVel.x,-Valley.PlayerVel.z)*3;
                float edge=Gap13(k,player+Vector2.ClampMagnitude(lead,100));
                d=edge*edge+d*.001f;
                // Only the porch and step props wait on a rebuild: everything else is already there.
                if(cells.TryGetValue(k,out var made)&&made.done)d+=220*220;
                if(d<best){best=d;key=k;}
            }
            return best<float.PositiveInfinity;
        }
        // One slice of building, under a millisecond.
        public void Work(Vector2 player){
            if(job==null){
                if(!Next(player,out jobKey)){
                    if(!announced&&built>0){announced=true;Announce();}
                    return;
                }
                urgent13=!cells.ContainsKey(jobKey);
                job=Build(jobKey);
            }
            watch.Restart();
            int collections=GC.CollectionCount(0);
            while(job!=null){
                double before=watch.Elapsed.TotalMilliseconds;
                bool more=job.MoveNext();
                double now=watch.Elapsed.TotalMilliseconds;
                worstStep=Math.Max(worstStep,now-before);
                stageTime[stage]+=now-before;stageWorst[stage]=Math.Max(stageWorst[stage],now-before);
                if(!more){job.Dispose();job=null;break;}
                // 2.5 ms only while a new cell within sight of the player is still bare.
                if(job.Current||now>(urgent13&&!game.Flight275High&&Gap13(jobKey,player)<170?2.5:.75))break;
            }
            busySlices++;
            double spent=watch.Elapsed.TotalMilliseconds;
            worstSlice=Math.Max(worstSlice,spent);
            if(spent>2){slow++;if(GC.CollectionCount(0)!=collections)slowWithCollect++;}
        }
        void Announce(){
            var line=new System.Text.StringBuilder("AMHERST kerbside ready: types ").Append((int)Kind.Count)
                .Append(" cells ").Append(built).Append(" instances ").Append(instances).Append(" max per cell ").Append(maxPerCell).Append(" |");
            for(int i=0;i<(int)Kind.Count;i++)if(totals[i]>0)line.Append(' ').Append(KerbsideKit.Info[i].name).Append('=').Append(totals[i]);
            UnityEngine.Debug.Log(line.ToString());
        }

        // ------------------------------------------------------------ job
        struct Segment{public Vector2 a,b;public float wa,wb;public string name;public int road;}
        readonly List<Segment> near=new List<Segment>(512);
        readonly List<WorldData.Footprint> solids=new List<WorldData.Footprint>(512);
        readonly List<Vector2> boxes=new List<Vector2>(32),posts=new List<Vector2>(64);
        Vector2 origin;
        // Height of raised walks around the cell being built, in centimetres, half metre grid.
        readonly byte[] walkHeight=new byte[Grid*Grid];
        CellData cell;
        Vector2Int key;

        IEnumerator<bool> Build(Vector2Int k){
            stage=0;
            // A cell first built without its porch floors is built again once they load, which happens
            // farther off than its props are drawn.
            spare13=null;
            if(cells.TryGetValue(k,out var old)){
                instances-=old.placed.Count;cells.Remove(k);
                if(old.done)spare13=new PropField.Bucket();else field.Drop(k);
            }
            var record=new CellData{previous=spare13!=null?old:null};
            cells[k]=record;
            var mesh=game.CpuKerbs22?null:town.KerbsideDetails(k);
            if(mesh!=null&&Burst21.On&&ReferenceEquals(record.previous?.uncut,mesh)&&
               Rooms19Host.Live?.Cut==null&&Rooms19Host.Live?.Fading!=true){
                // Only the porch changed. The finished grid is read-only until the cell retires.
                record.solid=old.solid;
                record.uncut=mesh;
            }else if(mesh!=null&&mesh.vertexCount>0){
                // A retired cell's worker may still own the scratch arrays.
                while(faces21!=null&&!faces21.IsCompleted)yield return true;
                int n=mesh.vertexCount,count=n;
                using(var buffer=mesh.GetVertexBuffer(0)){
                    var read=AsyncGPUReadback.Request(buffer);
                    for(int i=0;i<90&&!read.done;i++)yield return true;
                    var raw=read.done&&!read.hasError?read.GetData<Vector3>():default;
                    if(!raw.IsCreated||raw.Length<n)count=0;
                    else{
                        if(points.Length<n)points=new Vector3[n*5/4];
                        NativeArray<Vector3>.Copy(raw,0,points,0,n);
                    }
                }
                // BlockUpload.Collect puts private corners in draw order. Only Rooms19Cut
                // folds the live indices. Recheck after waiting, and keep the scalar probe independent.
                bool worker=Burst21.On;
                bool indexed=!worker||Rooms19Host.Live?.Cut!=null||Rooms19Host.Live?.Fading==true;
                if(count>0&&indexed){
                    using var buffer=mesh.GetIndexBuffer();
                    var read=AsyncGPUReadback.Request(buffer);
                    for(int i=0;i<90&&!read.done;i++)yield return true;
                    if(!read.done||read.hasError)count=0;
                    else{
                        count=buffer.count;
                        if(order.Length<count)order=new int[count*5/4+2];
                        if(mesh.indexFormat==IndexFormat.UInt32){
                            NativeArray<int>.Copy(read.GetData<int>(),0,order,0,count);
                        }else{
                            var raw=read.GetData<ushort>();
                            count=Mathf.Min(count,raw.Length);
                            for(int i=0;i<count;i++)order[i]=raw[i];
                        }
                    }
                }
                if(count==0)unscanned++;
                else{
                    if(!town.Resident(k))yield break;
                    record.solid=new byte[Grid*Grid];
                    stage=1;triangles+=count/3;
                    var from=WorldData.Origin(k);
                    if(worker){
                        faces21=Faces21(record.solid,from,points,indexed?order:null,count,n);
                        while(!faces21.IsCompleted)yield return true;
                        faces21.GetAwaiter().GetResult();
                        if(!indexed)record.uncut=mesh;
                    }else for(int i=0;i+2<count;i+=3){
                        int ia=order[i],ib=order[i+1],ic=order[i+2];
                        if(ia>=n||ib>=n||ic>=n)continue;
                        if(i%300==0)yield return false;
                        Face(record.solid,from,points[ia],points[ib],points[ic]);
                    }
                    scanned++;
                }
            }
            // ---- context
            stage=2;
            key=k;cell=record;origin=WorldData.Origin(k);
            Gather(k);
            yield return false;
            Array.Clear(walkHeight,0,walkHeight.Length);
            if(TouchesDowntown(origin)){
                int count=0;
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                    var walks=town.WalkTriangles(new Vector2Int(k.x+x,k.y+y));
                    if(walks==null)continue;
                    for(int i=0;i+2<walks.Count;i+=3){
                        Raise(walks[i],walks[i+1],walks[i+2]);
                        if(++count%80==0)yield return false;
                    }
                }
            }
            var tile=town.Tile(origin+Vector2.one*72);
            if(tile!=null){
                if(BackLane.Tile(origin))BackLaneFurniture();
                stage=3;
                if(fixtures.TryGetValue(k,out var mappedFixtures)){
                    foreach(var fixture in mappedFixtures){
                        PlaceFixture(fixture);
                        yield return false;
                    }
                }
                // Inferred cafe seating on the plaza after the mapped fixtures.
                // Keep the two-metre gap and all normal street placement tests.
                if(k.x==-3&&k.y==10){
                    var facing=new Vector2(-.17364818f,-.98480775f);
                    void Table(float east,float south){
                        var p=new Vector2(east,south);
                        if(town.Paving(p)==2)Place(Kind.CafeSet,p,facing,true);
                    }
                    Table(-333.75f,1544.35f);
                    Table(-329.95f,1543.75f);
                }
                foreach(int id in tile.roadIds){
                    var road=data.roads[id];
                    if(road.type>3||string.IsNullOrEmpty(road.name)||road.points.Length<2)continue;
                    var urbanWalk=Street(id,road);
                    while(urbanWalk.MoveNext())yield return false;
                }
                // Yards: one pass over the buildings whose centre is in this cell.
                stage=4;
                record.floors=town.FabricFloorsReady(k);
                var houses=town.Houses(k);
                if(houses!=null)for(int i=0;i<houses.Count;i++){
                    var h=houses[i];
                    if(h.half.x<2.6f||h.half.y<2.6f||h.half.x>14||h.half.y>14||WorldData.Cell(h.center)!=k)continue;
                    var chores=Yard(h);
                    while(chores.MoveNext())yield return false;
                }
            }
            if(tile==null)record.floors=true;
            if(spare13!=null){field.Replace13(k,spare13);spare13=null;}
            record.previous=null;
            record.done=true;
            built++;
            maxPerCell=Mathf.Max(maxPerCell,record.placed.Count);
        }
        void Face(byte[] grid,Vector2 from,Vector3 a,Vector3 b,Vector3 c){
            // Level faces (ground, roofs, slabs) add nothing that their sides do not.
            if(Mathf.Abs(a.y-b.y)<.02f&&Mathf.Abs(a.y-c.y)<.02f)return;
            // One height lookup throws away everything well below or above the band.
            float ground=data.Height(new Vector2(a.x,-a.z));
            float low=Mathf.Min(a.y,Mathf.Min(b.y,c.y))-ground,high=Mathf.Max(a.y,Mathf.Max(b.y,c.y))-ground;
            if(high<.3f||low>2.6f)return;
            Edge(grid,from,a,b);Edge(grid,from,b,c);Edge(grid,from,c,a);
        }
        // The same faces on a worker thread: up to 140,000 in a cell. An ordinary thread and not a Burst job, because the
        // height of the ground is worked out from many managed tables; the readers of the town ask it from theirs as well.
        Task faces21;
        Task Faces21(byte[] grid,Vector2 from,Vector3[] at,int[] list,int indices,int vertices)=>Task.Run(()=>{
            if(list==null){
                for(int i=0;i+2<vertices;i+=3)Face(grid,from,at[i],at[i+1],at[i+2]);
                return;
            }
            for(int i=0;i+2<indices;i+=3){
                int ia=list[i],ib=list[i+1],ic=list[i+2];
                if(ia<vertices&&ib<vertices&&ic<vertices)Face(grid,from,at[ia],at[ib],at[ic]);
            }
        });
        void Edge(byte[] grid,Vector2 from,Vector3 a,Vector3 b){
            float length=Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
            float low=data.Height(new Vector2(a.x,-a.z)),high=data.Height(new Vector2(b.x,-b.z));
            if(a.y-low<.35f&&b.y-high<.35f)return;
            if(a.y-low>2.2f&&b.y-high>2.2f)return;
            int steps=Mathf.Clamp(Mathf.CeilToInt(length/.4f),1,120);
            for(int s=0;s<=steps;s++){
                float t=s/(float)steps;
                var p=Vector3.Lerp(a,b,t);
                float lift=p.y-Mathf.Lerp(low,high,t);
                if(lift<.35f||lift>2.2f)continue;
                int x=Mathf.FloorToInt((p.x-from.x)*2)+6,y=Mathf.FloorToInt((-p.z-from.y)*2)+6;
                if((uint)x<Grid&&(uint)y<Grid)grid[y*Grid+x]=1;
            }
        }
        bool Solid(Vector2 p){
            var at=WorldData.Cell(p);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                var k=new Vector2Int(at.x+x,at.y+y);
                if(!cells.TryGetValue(k,out var c)||c.solid==null)continue;
                var from=WorldData.Origin(k);
                int gx=Mathf.FloorToInt((p.x-from.x)*2)+6,gy=Mathf.FloorToInt((p.y-from.y)*2)+6;
                if((uint)gx<Grid&&(uint)gy<Grid&&c.solid[gy*Grid+gx]!=0)return true;
            }
            return false;
        }
        static bool TouchesDowntown(Vector2 from)=>from.x<-280&&from.x+WorldData.Size>-475&&from.y<1770&&from.y+WorldData.Size>1220;
        void Raise(Vector3 a,Vector3 b,Vector3 c){
            // Grid coordinates of the three corners.
            float ax=(a.x-origin.x)*2+6,ay=(-a.z-origin.y)*2+6,bx=(b.x-origin.x)*2+6,by=(-b.z-origin.y)*2+6,
                  cx=(c.x-origin.x)*2+6,cy=(-c.z-origin.y)*2+6;
            int left=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(ax,Mathf.Min(bx,cx)))),right=Mathf.Min(Grid-1,Mathf.FloorToInt(Mathf.Max(ax,Mathf.Max(bx,cx))));
            int top=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(ay,Mathf.Min(by,cy)))),bottom=Mathf.Min(Grid-1,Mathf.FloorToInt(Mathf.Max(ay,Mathf.Max(by,cy))));
            if(left>right||top>bottom||right-left>60||bottom-top>60)return;
            float det=(bx-ax)*(cy-ay)-(cx-ax)*(by-ay);
            if(Mathf.Abs(det)<1e-4f)return;
            for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){
                float px=x+.5f-ax,py=y+.5f-ay;
                float u=(px*(cy-ay)-(cx-ax)*py)/det,v=((bx-ax)*py-px*(by-ay))/det;
                if(u<-.05f||v<-.05f||u+v>1.05f)continue;
                float height=a.y+u*(b.y-a.y)+v*(c.y-a.y);
                float lift=height-data.Height(origin+new Vector2((x-6+.5f)*.5f,(y-6+.5f)*.5f));
                if(lift<=0||lift>.6f)continue;
                byte value=(byte)Mathf.RoundToInt(lift*100);
                if(value>walkHeight[y*Grid+x])walkHeight[y*Grid+x]=value;
            }
        }
        float Lift(Vector2 p){
            int x=Mathf.FloorToInt((p.x-origin.x)*2)+6,y=Mathf.FloorToInt((p.y-origin.y)*2)+6;
            return (uint)x<Grid&&(uint)y<Grid?walkHeight[y*Grid+x]*.01f:0;
        }
        void Gather(Vector2Int k){
            near.Clear();solids.Clear();boxes.Clear();posts.Clear();
            var low=WorldData.Origin(k)-Vector2.one*48;
            var high=WorldData.Origin(k)+Vector2.one*(WorldData.Size+48);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                var n=new Vector2Int(k.x+x,k.y+y);
                var tile=town.Tile(WorldData.Origin(n)+Vector2.one*72);
                if(tile!=null)foreach(int id in tile.roadIds){
                    var road=data.roads[id];
                    var line=road.points;
                    for(int i=1;i<line.Length;i++){
                        Vector2 a=line[i-1],b=line[i];
                        if(Mathf.Max(a.x,b.x)<low.x||Mathf.Min(a.x,b.x)>high.x||Mathf.Max(a.y,b.y)<low.y||Mathf.Min(a.y,b.y)>high.y)continue;
                        float wa=road.widths!=null?road.widths[i-1]*.5f:WorldData.HalfWidths[road.type];
                        float wb=road.widths!=null?road.widths[i]*.5f:wa;
                        near.Add(new Segment{a=a,b=b,wa=wa,wb=wb,name=road.name,road=id});
                    }
                }
                var houses=town.Houses(n);
                if(houses!=null)solids.AddRange(houses);
                town.KerbsideMailboxes(n,boxes);
                var lamps=town.Posts30At(n);
                if(lamps!=null)foreach(var post in lamps)posts.Add(post.map);
                var district=data.controls.Get(n);
                if(district!=null){
                    foreach(var row in district.streets)posts.Add(Streets.ReadPair(row,0));
                    foreach(var row in district.limits)posts.Add(Streets.ReadPair(row,0));
                    foreach(var row in district.oneWay)posts.Add(Streets.ReadPair(row,0));
                    foreach(var button in district.buttons)posts.Add(button.pos);
                    foreach(var bar in district.bars){posts.Add(bar.point);}
                }
            }
        }
        // Distance from a point to the nearest painted edge of any road except those called 'skip'.
        float Clear(Vector2 p,string skip=null)=>Clear(p,skip,out _);
        float Clear(Vector2 p,string skip,out string street){
            street=null;
            float best=1000;
            for(int i=0;i<near.Count;i++){
                var s=near[i];
                if(skip!=null&&s.name==skip)continue;
                Vector2 ab=s.b-s.a;
                float t=Mathf.Clamp01(Vector2.Dot(p-s.a,ab)/Mathf.Max(ab.sqrMagnitude,.001f));
                float d=(s.a+ab*t-p).magnitude-Mathf.Lerp(s.wa,s.wb,t);
                if(d<best){best=d;street=s.name;}
            }
            return best;
        }
        WorldData.Footprint Building(Vector2 p,float margin){
            for(int i=0;i<solids.Count;i++){
                var h=solids[i];
                float reach=h.half.x+h.half.y+margin;
                if(Mathf.Abs(p.x-h.center.x)>reach||Mathf.Abs(p.y-h.center.y)>reach)continue;
                if(h.Contains(p,margin))return h;
            }
            return null;
        }
        Why lastRejection;
        bool Reject(Why why){lastRejection=why;rejected[(int)why]++;return false;}

        // Try to stand one prop at a map point, its front along 'forward'.
        bool Place(Kind kind,Vector2 p,Vector2 forward,bool urban,string street=null,bool yard=false,bool mapped=false){
            if(town.InServiceYard(p))return Reject(Why.Blocked);
            if(!mapped){
                float thin=Valley.Hash01(p.x,p.y,907);
                if(thin>Mathf.Lerp(.55f,1f,Mathf.InverseLerp(.35f,1,Valley.Quality)))return false;
            }
            var h=half[(int)kind];
            var side=new Vector2(-forward.y,forward.x);
            float round=KerbsideKit.Info[(int)kind].radius;
            if(BackLane.Access(p,round))return Reject(Why.Blocked);
            // Nine points over the ground footprint.
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var s=p+side*(i*h.x)+forward*(j*h.y);
                if(town.Paving(s)==1||Clear(s)<.12f)return Reject(Why.OnRoad);
                var hit=Building(s,.1f);
                if(hit!=null)return Reject(hit.half.x>2&&hit.half.y>2?Why.InBuilding:Why.Blocked);
                if(Solid(s)||town.KerbsideBarrier(s,.12f))return Reject(Why.Blocked);
            }
            if(yard)for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var s=p+side*(i*(h.x+.35f))+forward*(j*(h.y+.35f));
                if(town.FabricFloor(s,float.MinValue)>float.MinValue)return Reject(Why.Blocked);
            }
            if(!yard&&street!=null&&Clear(p,street)<3.2f)return Reject(Why.Junction);
            for(int i=0;i<posts.Count;i++)if((posts[i]-p).sqrMagnitude<(round+1.3f)*(round+1.3f))return Reject(Why.Blocked);
            if(town.KerbsideTrunk(p,round+.3f))return Reject(Why.Blocked);
            if(town.KerbsideDriveway(p)||data.spans.At(p)!=null)return Reject(Why.Blocked);
            // Spacing against everything already standing, this cell and its neighbours.
            var at=WorldData.Cell(p);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!cells.TryGetValue(new Vector2Int(at.x+x,at.y+y),out var c))continue;
                for(int i=0;i<c.placed.Count;i++){
                    var other=c.placed[i];
                    float gap=round+KerbsideKit.Info[(int)other.kind].radius+.08f;
                    if((other.position-p).sqrMagnitude<gap*gap)return Reject(Why.Blocked);
                }
            }
            float lift=urban?Lift(p):town.WalkLift(p);
            if(lift>.8f||lift<-.2f)return Reject(Why.Blocked);
            // Downtown kerbs are hand built and the asphalt can run wider than the road data says:
            // there a prop must stand on mapped concrete or on a raised walk.
            if(!yard&&urban&&town.Paving(p)!=2&&lift<.04f)return Reject(Why.OnRoad);
            return Stand(kind,p,forward,urban,lift);
        }

        bool Stand(Kind kind,Vector2 p,Vector2 forward,bool urban,float lift){
            var position=data.World(p,lift-.005f);
            // The bench model has its back at the front.
            var pose=Matrix4x4.TRS(position,Quaternion.LookRotation(new Vector3(forward.x,0,-forward.y)*(kind==Kind.Bench?-1:1),Vector3.up),Vector3.one);
            long postKey=0;
            if(kind==Kind.Hydrant||kind==Kind.Meter)
                postKey=Homecoming.Key30(Centre30(p,forward.normalized,field.Near((int)kind).bounds.center),Solid8Source.Prop);
            field.Add(spare13??field.Cell(key),(int)kind,pose,postKey);
            cell.placed.Add(new Placed{position=p,forward=forward,kind=kind,urban=urban,lift=lift,postKey=postKey});
            totals[(int)kind]++;instances++;
            return true;
        }

        internal static Vector2 Centre30(Vector2 p,Vector2 forward,Vector3 center)=>
            p+new Vector2(forward.y,-forward.x)*center.x+forward*center.z;
        public static bool Urban(Vector2 p)=>p.x>-470&&p.x<-285&&p.y>1225&&p.y<1765;

        // Where the pavement lies, walking out from the centre line along 'out'.
        void Profile(Vector2 centre,Vector2 outward,float width,out float kerb,out float walk0,out float walk1){
            kerb=width;walk0=walk1=-1;
            for(float d=width;d<width+8;d+=.25f){
                if(town.Paving(centre+outward*d)!=1&&town.Paving(centre+outward*(d+.5f))!=1){kerb=d;break;}
                kerb=d;
            }
            // Downtown walks are raised panels the walk field does not know about.
            bool raised=Urban(centre);
            for(float d=kerb;d<kerb+7;d+=.25f){
                var q=centre+outward*d;
                int paving=town.Paving(q);
                bool concrete=paving==2||raised&&paving!=1&&Lift(q)>.04f;
                if(concrete&&walk0<0)walk0=d;
                if(walk0>=0){
                    if(!concrete||d-walk0>6)break;
                    walk1=d;
                }
            }
        }
        // The first building or baked wall behind the walk.
        bool Wall(Vector2 centre,Vector2 outward,float from,out float distance){
            for(distance=from+.6f;distance<from+7.5f;distance+=.3f){
                var p=centre+outward*distance;
                var hit=Building(p,0);
                if(hit!=null&&hit.half.x>2&&hit.half.y>2||Solid(p))return true;
            }
            return false;
        }
        // Set a prop beside the kerb of a street. back=true wants the shop side of a wide walk.
        bool Curb(Kind kind,Vector2 centre,Vector2 along,int side,float width,bool urban,string street,
                  float facing,bool back=false,float shift=0){
            var outward=new Vector2(-along.y,along.x)*side;
            centre+=along*shift;
            Profile(centre,outward,width,out float kerb,out float walk0,out float walk1);
            float depth=half[(int)kind].y;
            float d=kerb+depth+.28f;
            // Downtown, measure from where the concrete starts, past the granite kerb and any unmapped asphalt.
            if(urban&&walk0>=0)d=Mathf.Max(kerb,walk0)+depth+.2f;
            if(back&&walk0>=0&&Wall(centre,outward,walk0,out float wall)&&wall-walk0>=2)d=wall-depth-.25f;
            // Long props keep their length along the kerb.
            return Place(kind,centre+outward*d,outward*facing,urban,street);
        }

        IEnumerator<bool> Street(int id,WorldData.Road road){
            var line=road.points;
            float arc=0;
            const float Step=3.25f;
            for(int i=1;i<line.Length;i++){
                Vector2 a=line[i-1],ab=line[i]-a;
                float length=ab.magnitude;
                if(length<.01f)continue;
                var along=ab/length;
                float wa=road.widths!=null?road.widths[i-1]*.5f:WorldData.HalfWidths[road.type];
                float wb=road.widths!=null?road.widths[i]*.5f:wa;
                // Road length per zone, for the density report.
                for(float s=1;s<length;s+=2){
                    var p=a+along*s;
                    if(WorldData.Cell(p)!=key)continue;
                    if(Urban(p))cell.urbanRoad+=2;else cell.otherRoad+=2;
                }
                for(int k=Mathf.CeilToInt(arc/Step);k*Step<arc+length;k++){
                    float s=k*Step-arc;
                    var p=a+along*s;
                    if(WorldData.Cell(p)!=key)continue;
                    float width=Mathf.Lerp(wa,wb,s/length);
                    bool urban=Urban(p);
                    var district=urban?Valley.District.Downtown:game.DistrictOf(p);
                    for(int side=-1;side<=1;side+=2){
                        float roll=Valley.Hash01(id*4+side+1,k);
                        float other=Valley.Hash01(id*4+side+1,k+100003);
                        int j=((k+(side<0?5:0))%12+12)%12;
                        if(urban){
                            var slot=UrbanSlot(j,p,along,side,width,road,roll,other);
                            while(slot.MoveNext())yield return false;
                        }else if((district==Valley.District.Campus||district==Valley.District.College||district==Valley.District.Commercial)&&k%5==(side<0?2:0)){
                            if(roll>=.3f){
                                var kind=roll<.6f?Kind.LitterBin:roll<.75f?Kind.BikeRack:roll<.9f?Kind.Bollard:Kind.NewsYellow;
                                Curb(kind,p,along,side,width,false,road.name,kind==Kind.NewsYellow?1:-1);
                            }
                            yield return false;
                        }
                    }
                }
                // Utility cabinets and a blue box now and then out of town.
                for(int k=Mathf.CeilToInt(arc/170);k*170<arc+length;k++){
                    float s=k*170-arc;
                    var p=a+along*s;
                    if(WorldData.Cell(p)!=key||Urban(p)||!Built(p)||road.type<1)continue;
                    var kind=Valley.Hash01(id,k+55)<.75f?Kind.Cabinet:Kind.CollectionBox;
                    Curb(kind,p,along,Valley.Hash01(id,k+57)<.5f?-1:1,Mathf.Lerp(wa,wb,s/length),false,road.name,-1);
                    yield return false;
                }
                arc+=length;
            }
        }
        bool Built(Vector2 p){
            if(Urban(p))return true;
            for(int i=0;i<solids.Count;i++){
                var h=solids[i];
                if(h.half.x>2.6f&&h.half.y>2.6f&&(h.center-p).sqrMagnitude<60*60)return true;
            }
            return false;
        }
        IEnumerator<bool> UrbanSlot(int j,Vector2 p,Vector2 along,int side,float width,WorldData.Road road,float roll,float other){
            bool main=road.type>=1;
            string name=road.name;
            if(j%3==0){
                if(main&&roll<.72f)Curb(Kind.Meter,p,along,side,width,true,name,1);
                else if(!main&&roll<.3f)Curb(Kind.Bollard,p,along,side,width,true,name,-1);
            }else if(j==1){
                if(roll<.75f)Curb(Kind.LitterBin,p,along,side,width,true,name,1);
            }else if(j==4){
                if(roll<.8f)Curb(Kind.Planter,p,along,side,width,true,name,-1,other<.5f);
            }else if(j==5){
                if(roll<.65f)Curb(Kind.BikeRack,p,along,side,width,true,name,1);
            }else if(j==7){
                if(roll<.6f){
                    Curb(Kind.NewsRed,p,along,side,width,true,name,1,false,-.34f);
                    Curb(Kind.NewsYellow,p,along,side,width,true,name,1,false,.34f);
                }
            }else if(j==8){
                if(roll<.85f)Curb(Kind.Bollard,p,along,side,width,true,name,-1);
            }else if(j==10){
                Curb(roll<.45f?Kind.Planter:Kind.Bollard,p,along,side,width,true,name,-1);
            }else if(j==11){
                var kind=roll<.3f?Kind.Cabinet:roll<.55f?Kind.CollectionBox:Kind.LitterBin;
                Curb(kind,p,along,side,width,true,name,1);
            }
            yield return false;
            // The shop side of a wide walk: tables, boards and tubs in front of the windows.
            if(j%3!=0&&other<.55f){
                var outward=new Vector2(-along.y,along.x)*side;
                var at=p+along*1.4f;
                Profile(at,outward,width,out _,out float walk0,out float walk1);
                if(walk0>=0&&Wall(at,outward,walk0,out float wall)&&wall-walk0>=1.7f){
                    var kind=other<.22f?Kind.CafeSet:other<.4f?Kind.AFrame:Kind.Planter;
                    var forward=kind==Kind.AFrame?along:-outward;
                    float depth=kind==Kind.AFrame?half[(int)kind].x:half[(int)kind].y;
                    for(int step=0;step<3;step++){
                        if(Place(kind,at+outward*(wall-depth-.22f-step*.3f),forward,true,name))break;
                        yield return false;
                    }
                }
            }
        }

        // Household things for one building: kerbside bins and mailbox, and the October yard.
        IEnumerator<bool> Yard(WorldData.Footprint h){
            if(Urban(h.center)||town.InServiceYard(h.center))yield break;
            var district=game.DistrictOf(h.center);
            if(district==Valley.District.Campus||district==Valley.District.College||district==Valley.District.Commercial)yield break;
            var tile=town.Tile(h.center);
            if(tile==null)yield break;
            var road=data.Nearest(tile,h.center);
            float away=road.distance-road.width;
            if(!(away>3&&away<34)||road.type>2)yield break;
            var toStreet=(road.point-h.center)/Mathf.Max(road.distance,.01f);
            Vector2 ax=new Vector2(h.cos,h.sin),ay=new Vector2(-h.sin,h.cos);
            float dx=Vector2.Dot(ax,toStreet),dy=Vector2.Dot(ay,toStreet);
            bool onX=Mathf.Abs(dx)>Mathf.Abs(dy);
            var front=onX?ax*Mathf.Sign(dx):ay*Mathf.Sign(dy);
            float depth=onX?h.half.x:h.half.y,width=onX?h.half.y:h.half.x;
            var right=new Vector2(-front.y,front.x);
            float Roll(int salt)=>Valley.Hash01(h.center.x,h.center.y,salt);
            yield return false;
            int hand=Roll(1)<.5f?-1:1;
            // Kerbside, measured along the street from the front of the house.
            var along=WorldData.Direction(road.heading);
            int side=Vector2.Dot(new Vector2(-along.y,along.x),h.center-road.point)<0?-1:1;
            var outward=new Vector2(-along.y,along.x)*side;
            if(Valley.Hash01(road.id,7)<.9f&&Roll(2)<.95f){
                float shift=hand*(width*.7f+1);
                Curb(Kind.BinGrey,road.point,along,side,road.width,false,road.name,-1,false,shift);
                yield return false;
                if(Roll(3)<.9f)Curb(Kind.BinBlue,road.point,along,side,road.width,false,road.name,-1,false,shift+hand*.85f);
                yield return false;
                if(Roll(4)<.45f)Curb(Kind.Crate,road.point,along,side,road.width,false,road.name,-1,false,shift-hand*.8f);
                yield return false;
            }
            if(Roll(5)<.9f){
                var at=road.point-along*(hand*(width*.6f+.8f))+outward*(road.width+.8f);
                bool taken=false;
                foreach(var box in boxes)if((box-at).sqrMagnitude<15*15){taken=true;break;}
                if(!taken)Curb(Kind.Mailbox,road.point,along,side,road.width,false,road.name,-1,false,-hand*(width*.6f+.8f));
            }
            // A spare bin standing by the side of the house.
            if(Roll(11)<.45f)Place(Kind.BinGrey,h.center+right*(hand*(width+.6f))+front*(depth*.35f),right*hand,false,null,true);
            yield return false;
            // By the porch and in the yard.
            var porch=h.center+front*(depth+.55f);
            if(Roll(6)<.65f)Place(Kind.Pumpkins,porch+right*(hand*1.5f),front,false,null,true);
            yield return false;
            if(Roll(7)<.38f)Place(Kind.CornStalks,porch-right*(hand*1.8f),front,false,null,true);
            yield return false;
            if(Roll(8)<.35f)Place(Kind.HoseReel,h.center+front*(depth+.5f)-right*(hand*Mathf.Max(2.6f,width-.6f)),front,false,null,true);
            yield return false;
            if(Roll(9)<.35f&&away>5.5f){
                Place(Kind.LawnChair,h.center+front*(depth+2.4f)+right*(hand*Mathf.Max(2,width-1)),(front-right*(hand*.5f)).normalized,false,null,true);
                yield return false;
            }
                yield return false;
            if(Roll(10)<.3f)Place(Kind.Firewood,h.center+right*(hand*(width+.55f))-front*(depth*.3f),right*hand,false,null,true);
            yield return false;
        }
    }

    public sealed partial class Homecoming
    {
        internal KerbsideProps kerbside;
#if UNITY_EDITOR
        public void VisitStreetEvidenceDowntown(){
            if(!Application.isBatchMode||ClubHatchSession!=this)throw new InvalidOperationException("Requires isolated test drive");
            Teleport(new Vector2(-398.6f,1593.7f),0);
        }
        public int CheckStreetEvidence(out int complete,out int benches,out int hydrants){
            if(kerbside==null)throw new InvalidOperationException("Kerbside streaming is disabled");
            return kerbside.CheckStreetEvidence(out complete,out benches,out hydrants);
        }
#endif
        partial void KerbsideStart(){
            if(town==null||data==null)return;
            kerbside=new KerbsideProps(this,data,town);
        }
        partial void KerbsideCellAttached(in Valley.Cell cell){kerbside?.Attach(cell.key);}
        partial void KerbsideCellRetired(in Valley.Cell cell){kerbside?.Retire(cell.key);}
        partial void KerbsideLate(float dt){kerbside?.Work(player);}
        partial void KerbsideDispose(){kerbside?.Dispose();kerbside=null;}
    }

    public sealed partial class Neighborhood
    {
        partial void KerbsideDraw(Camera cam){
            host.kerbside?.field.Draw(planes,cam.transform.position,Valley.Quality);
        }
        internal Mesh KerbsideDetails(Vector2Int key)=>active.TryGetValue(key,out var block)?block.details:null;
        // The game's own obstacles other than building footprints.
        internal bool KerbsideBarrier(Vector2 p,float margin){
            if(YardBarrier(p,margin)||TransitBlocked(p,margin)||Winsor.Barrier(p,margin)||RiverBlocked(p,margin)||
               NorthBlocked(p,margin)||FieldBlocked(p,margin)||ShoreObstacle(p,margin)||AtFootbridge(p))return true;
            var tile=Tile(p);
            if(tile==null)return true;
            Color32 c=tile.At(p);
            if(Data.lakes.Nearby(tile.cell)&&Data.lakes.Distance(p)>-1.5f)return true;
            return c.b>c.r*1.7f&&c.a!=9&&c.a!=10;
        }
        internal bool KerbsideTrunk(Vector2 p,float reach){
            var at=WorldData.Cell(p);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!active.TryGetValue(new Vector2Int(at.x+x,at.y+y),out var block)||block.grove==null)continue;
                var grove=block.grove;
                for(int i=0;i<grove.Count;i++){
                    float dx=grove[i].pose.m03-p.x,dz=grove[i].pose.m23+p.y;
                    if(dx*dx+dz*dz<reach*reach)return true;
                }
            }
            return false;
        }
        // Driveways and private walks from the apron field, the same test that keeps trees off them.
        internal bool KerbsideDriveway(Vector2 p){
            // Curb parking checks both the vehicle envelope and the walk edge.
            if(BackLane.Access(p,0))return true;
            var tile=Tile(p);
            var a=tile?.aprons;
            if(a==null)return false;
            int k=Aprons.At(p-WorldData.Origin(tile.cell));
            return (a[k]>=44&&a[k]<=224)||a[k+1]>=73||a[k+2]>=73||a[k+3]>=83;
        }
        // Mailboxes the town already stands at the kerb.
        internal void KerbsideMailboxes(Vector2Int key,List<Vector2> into){
            if(!active.TryGetValue(key,out var block))return;
            for(int id=postKit;id<postKit+3;id++){
                if(!block.elements.TryGetValue(id,out var poses))continue;
                foreach(var m in poses)into.Add(new Vector2(m.m03,-m.m23));
            }
        }
    }
}
