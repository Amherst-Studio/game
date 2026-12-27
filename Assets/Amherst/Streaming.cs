using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Jobs;

namespace Amherst {
    public sealed partial class Homecoming {
        internal void U2Cars(List<Vector2> positions){
            if(car!=null)positions.Add(SolidMap(motoring&&chassis!=null?chassis.position:car.position));
            foreach(var c in traffic)if(c.crash8==0)positions.Add(c.lane);
            foreach(var loose in crash8Cars)
                if(loose!=null&&loose.active)positions.Add(SolidMap(loose.body.position));
            for(int i=0;i<Collide16Movers;i++)
                if(collide16Slot[i]==0&&Collide16State(i,out var map,out _,out _,out _,out _))positions.Add(map);
            // Include parked, mission and remote cars from the latest collision snapshot.
            for(int i=0;i<collide16Count;i++)
                if(collide16List[i].kind==Collide16IsOther||collide16List[i].kind==Collide16IsParked)positions.Add(collide16List[i].map);
        }
    }

    public sealed partial class Neighborhood {
        // The same 7x7 tile footprint, plus inexpensive silhouettes out to
        // FarCells. The unfilled count excludes speculative reads, so neither
        // the horizon nor a trip's starting gate waits for speculative I/O.
        const int MaxReads=3;
        const int Window=(NearCells*2+1)*(NearCells*2+1);
        readonly List<Vector2Int> retiring=new List<Vector2Int>(16);
        readonly List<Vector2Int> discard=new List<Vector2Int>(MaxReads);
        readonly Vector2[] gridUV=new Vector2[49*49];
        readonly int[] gridIndices=new int[48*48*6];
        int unfilled;
        bool testDelay;
        int delayed;
        // The main thread loans each packet to exactly one read. The pixel
        // page lives until the block retires. Staging lists and vertices can
        // return immediately after the mesh and placements are copied.
        internal sealed class ReadBuffers {
            public byte[] apronPage,walkPage,groundPage,groundSeal;
            public readonly StripeStaging stripes=new StripeStaging();
            public readonly MeshStaging local=new MeshStaging();
            public MeshStaging mesh;
            public readonly Vector3[] terrain=new Vector3[49*49];
            public readonly StreetPoint[] grid=new StreetPoint[49*49];
            public Bounds gridBounds;
            public readonly List<Tree> stand=new List<Tree>(256),understory=new List<Tree>();
            public bool planted;
        }
        readonly Stack<ReadBuffers> packets=new Stack<ReadBuffers>(MaxReads+1);
        // Two medium blocks and one large block cover the downtown row.
        // Only the main thread lends storage. Jump requests may bypass the
        // pool if all readers are busy, but they cannot wait for a loan.
        readonly MeshStaging[] civic={
            new MeshStaging(196608),new MeshStaging(196608),new MeshStaging(393216)
        };
        readonly Stack<byte[]> pixelPool=new Stack<byte[]>(Window);
        readonly Stack<List<Tree>> grovePool=new Stack<List<Tree>>(4);
        public int ReusedPixels{get;private set;}
        public int ReusedPackets{get;private set;}
        public int ReusedGroves{get;private set;}
        public int PaintReads{get;private set;}
        public int PaintReused{get;private set;}
        public long PaintAvoided{get;private set;}
        ReadBuffers TakePacket(){
            if(packets.Count==0)return new ReadBuffers();
            ReusedPackets++;
            return packets.Pop();
        }
        byte[] TakePixels(){
            if(pixelPool.Count==0)return null;
            ReusedPixels++;
            return pixelPool.Pop();
        }
        List<Tree> TakeGrove(){
            if(grovePool.Count==0)return new List<Tree>();
            ReusedGroves++;
            return grovePool.Pop();
        }
        // Only the main thread lends and accepts fields. They stay attached
        // through detail promotion, including while a cell is retiring.
        readonly Stack<byte[]> fieldPool=new Stack<byte[]>(18);
        public int ReusedFields{get;private set;}
        public int FieldAllocations{get;private set;}
        public int WalkPages{get;private set;}
        byte[] FieldPage(){
            if(fieldPool.Count==0){FieldAllocations++;return null;}
            ReusedFields++;return fieldPool.Pop();
        }
        ReadBuffers ForCell(Vector2Int key){
            var packet=TakePacket();
            packet.mesh=packet.local;
            int bound=Data.GeometryBound(key);
            if(bound>MeshStaging.Limit*24){
                foreach(var slot in civic){
                    if(slot.busy||bound>slot.ceiling*24)continue;
                    slot.busy=true;packet.mesh=slot;LargeLoans++;break;
                }
                if(packet.mesh==packet.local)LargeBypasses++;
            }
            if(Data.aprons.Has(key))packet.apronPage=FieldPage();
            if(Data.walks.Has(key)){packet.walkPage=FieldPage();WalkPages++;}
            if(Data.groundwork!=null&&Data.groundwork.Has(key)){
                packet.groundPage=FieldPage();
                if(groundworkSeals.Count>0)packet.groundSeal=groundworkSeals.Pop();
            }
            return packet;
        }
        void ReturnPixels(WorldData.Tile tile){
            if(tile.walkField!=null&&fieldPool.Count<18)fieldPool.Push(tile.walkField);
            if(tile.aprons!=null&&fieldPool.Count<18)fieldPool.Push(tile.aprons);
            if(tile.ground!=null&&fieldPool.Count<18)fieldPool.Push(tile.ground);
            if(tile.groundSeal!=null&&groundworkSeals.Count<12)groundworkSeals.Push(tile.groundSeal);
            tile.walkField=tile.aprons=tile.ground=tile.groundSeal=null;
            if(tile.pixels!=null&&pixelPool.Count<Window)pixelPool.Push(tile.pixels);
            tile.pixels=null;
        }
        void ReturnPacket(WorldData.Tile tile){
            var packet=tile.scratch;
            tile.scratch=null;
            MeshRequests+=packet.mesh.requests;
            MeshReused+=packet.mesh.reused;
            MeshBytesSaved+=packet.mesh.avoided;
            packet.mesh.Reset();
            packet.mesh.busy=false;
            packet.mesh=null;
            PaintReads+=packet.stripes.reads;PaintReused+=packet.stripes.hits;
            PaintAvoided+=packet.stripes.avoided;
            packet.stripes.reads=packet.stripes.hits=0;packet.stripes.avoided=0;
            packet.apronPage=packet.walkPage=packet.groundPage=packet.groundSeal=null;
            packet.planted=false;
            packet.stand.Clear();
            packet.understory.Clear();
            if(packets.Count<=MaxReads)packets.Push(packet);
        }
        Vector2 samplePosition,velocityHint;
        Material weatherbed;
        Texture2D upload,emptyUpload;
        readonly Stack<RenderTexture> nearPages=new Stack<RenderTexture>(2);
        readonly Stack<RenderTexture> farPages=new Stack<RenderTexture>(2);
        readonly Stack<RenderTexture> masks=new Stack<RenderTexture>(2);
        public int ReadCount=>jobs.Count;
        public int DetailPages{get;private set;}
        public int StreamEvents{get;private set;}
        public int SpeculativeHits{get;private set;}
        public int SpeculativeReads{get;private set;}

        void InitStream(){
            var args=System.Environment.GetCommandLineArgs();
            bool test=System.Array.IndexOf(args,"-amherstTest")>=0;
            auditStand=test&&System.Array.IndexOf(args,"-checkGrowth")>=0;
            testDelay=test&&System.Array.IndexOf(args,"-delayTerrain")>=0;
            checkGrid=test&&System.Array.IndexOf(args,"-checkGrid")>=0;
            weatherbed=Resources.Load<Material>("GroundLayers/Ground");
            int k=0;
            for(int j=0;j<49;j++)for(int i=0;i<49;i++){
                int u=j*49+i;
                gridUV[u]=new Vector2(i/48f,j/48f);
                if(i>=48||j>=48)continue;
                gridIndices[k++]=u;gridIndices[k++]=u+1;gridIndices[k++]=u+49;
                gridIndices[k++]=u+49;gridIndices[k++]=u+1;gridIndices[k++]=u+50;
            }
            upload=new Texture2D(WorldData.Pixels,WorldData.Pixels,TextureFormat.RGBA32,false,false){wrapMode=TextureWrapMode.Clamp};
            emptyUpload=new Texture2D(1,1,TextureFormat.RGBA32,false,false){wrapMode=TextureWrapMode.Clamp};
            emptyUpload.SetPixel(0,0,new Color32(146,155,67,255));emptyUpload.Apply(false,true);
        }
        void ReleaseStream(){
            foreach(var item in u2Pending)item.job.Complete();
            u2Pending.Clear();
            Destroy(upload);Destroy(emptyUpload);
            foreach(var stack in new[]{nearPages,farPages,masks})while(stack.Count>0){
                var rt=stack.Pop();rt.Release();Destroy(rt);
            }
        }
        Texture2D UploadTile(WorldData.Tile tile){
            if(tile.pixels==null)return emptyUpload;
            upload.LoadRawTextureData(tile.pixels);
            FitBendEdge(tile);
            upload.Apply(false,false);
            return upload;
        }
        Stack<RenderTexture> Pages(int dim)=>dim==1024?nearPages:dim==512?farPages:masks;
        RenderTexture TakePage(int dim){
            if(dim==1024)DetailPages++;
            var pool=Pages(dim);
            if(pool.Count>0)return pool.Pop();
            bool mask=dim==288;
            return new RenderTexture(dim,dim,0,RenderTextureFormat.ARGB32,
                mask?RenderTextureReadWrite.Linear:RenderTextureReadWrite.sRGB){
                useMipMap=true,autoGenerateMips=true,wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Trilinear,anisoLevel=mask?4:12,mipMapBias=mask?0:-.27f
            };
        }
        void ReturnPage(RenderTexture page){
            if(page==null)return;           // a block made without a graphics card has none
            if(page.width==1024)DetailPages--;
            var pool=Pages(page.width);
            if(pool.Count<2)pool.Push(page);
            else{page.Release();Destroy(page);}
        }
        void Retire(Vector2Int key){
            RetireHooks(key);
            var b=active[key];
            if(b.contact!=null)groundIds.Remove(b.contact.GetEntityId());
            for(int i=u2Pending.Count-1;i>=0;i--){
                if(u2Pending[i].owner!=b)continue;
                u2Pending[i].job.Complete();
                u2Pending.RemoveAt(i);
            }
            b.root.SetActive(false);
            ReturnPage(b.baked);ReturnPage(b.mask);
            b.baked=b.mask=null;
            b.Release();active.Remove(key);
            ReturnPixels(b.tile);
            if(grovePool.Count<4&&b.grove.Capacity<=8192){
                b.grove.Clear();grovePool.Push(b.grove);
            }
            StreamEvents|=1;
        }
        static float Gap2(Vector2Int key,Vector2 p){
            Vector2 d=p-WorldData.Origin(key);
            float x=Mathf.Max(0,Mathf.Abs(d.x-72)-72),z=Mathf.Max(0,Mathf.Abs(d.y-72)-72);
            return x*x+z*z;
        }
        static bool DetailNeeded(WorldData.Tile t,Vector2 p)=>t.roadIds.Length>0&&Gap2(t.cell,p)<185*185;
        // A far page is still mipmapped. Recompose the full texture before
        // arrival, retaining surface fields but never spawning props twice.
        void Repaint(Block b,bool full){
            var tile=b.tile;
            var rt=TakePage(full?1024:512);
            var old=RenderTexture.active;
            if(full){
                var origin=WorldData.Origin(tile.cell);
                groundMix.SetVector("_Tile",new Vector4(tile.cell.x,tile.cell.y,0,0));
                WallProfile(origin);
                var bank=BankMask(b.tile.bank);
                BindPavement(b);BindAprons(b);BindGroundwork(b);BindGarden(b);StampRoots(b,origin);
                Graphics.Blit(UploadTile(tile),rt,groundMix,0);
                if(bank!=null)Destroy(bank);
            }else{
                // The 1024 page already has the complete 512-to-1 tail.
                // Reuse those exact levels and avoid the first-use fullscreen
                // blit pipeline on a moving camera.
                if(!rt.IsCreated())rt.Create();
                if(rt.mipmapCount+1==b.baked.mipmapCount&&rt.graphicsFormat==b.baked.graphicsFormat&&
                    (SystemInfo.copyTextureSupport&UnityEngine.Rendering.CopyTextureSupport.Basic)!=0){
                    for(int mip=0;mip<rt.mipmapCount;mip++)
                        Graphics.CopyTexture(b.baked,0,mip+1,rt,0,mip);
                }else Graphics.Blit(b.baked,rt);
            }
            RenderTexture.active=old;
            b.mat.SetTexture("_BaseMap",rt);
            ReturnPage(b.baked);b.baked=rt;
            StreamEvents|=full?4:8;
        }
        // A fast body looks for contacts a whole step ahead (speculative collision). Over a slight crest it then "meets"
        // the edge between two ground triangles head-on, a hand's breadth under its floor, and stops dead from 80 km/h.
        // Such a contact is level and not yet touching: it goes. Real banks are met when they are touched.
        internal static readonly HashSet<EntityId> groundIds=new HashSet<EntityId>();
        internal static int groundGhosts;
        static bool groundFiltered;
        static void GroundFilter(PhysicsScene scene,Unity.Collections.NativeArray<ModifiableContactPair> pairs){
            for(int i=0;i<pairs.Length;i++){
                var pair=pairs[i];
                if(!groundIds.Contains(pair.colliderEntityId)&&!groundIds.Contains(pair.otherColliderEntityId))continue;
                for(int k=0;k<pair.contactCount;k++)
                    if(Mathf.Abs(pair.GetNormal(k).y)<.5f&&pair.GetSeparation(k)>.01f){pair.IgnoreContact(k);System.Threading.Interlocked.Increment(ref groundGhosts);}
            }
        }
        // Unity's default non-convex mesh cooking flags, shared by bake and assignment.
        const MeshColliderCookingOptions U2Options=MeshColliderCookingOptions.CookForFasterSimulation|
            MeshColliderCookingOptions.EnableMeshCleaning|MeshColliderCookingOptions.WeldColocatedVertices|
            MeshColliderCookingOptions.UseFastMidphase;
        struct U2Bake : IJob {
            public EntityId mesh;
            public void Execute()=>Physics.BakeMesh(mesh,false,U2Options);
        }
        sealed class U2Contact {
            public Block owner;
            public GameObject surface;
            public Mesh mesh;
            public Vector2 center,half;
            public bool deck,started,urgent;
            public JobHandle job;

            public float Gap(Vector2 p){
                float x=Mathf.Max(0,Mathf.Abs(p.x-center.x)-half.x);
                float y=Mathf.Max(0,Mathf.Abs(p.y-center.y)-half.y);
                return x*x+y*y;
            }
        }
        readonly List<U2Contact> u2Pending=new List<U2Contact>(Window);
        readonly List<Vector2> u2Cars=new List<Vector2>(128);

        // Called once on attachment. Each block owns fresh meshes until Retire.
        void EnableContact(Block b){
            var half=Vector2.one*(WorldData.Size*.5f);
            u2Pending.Add(new U2Contact{owner=b,surface=b.surface,mesh=b.bridgeContact!=null?b.bridgeContact:b.ground,
                center=WorldData.Origin(b.tile.cell)+half,half=half});
        }
        void U2Refresh(Vector2 player){
            if(u2Pending.Count==0)return;
            u2Cars.Clear();
            var game=GetComponent<Homecoming>();
            if(game!=null)game.U2Cars(u2Cars);
            bool scheduled=false;
            foreach(var item in u2Pending){
                float gap=item.Gap(player);
                item.urgent=gap<=60*60;
                if(!item.urgent)foreach(var p in u2Cars){
                    if(Mathf.Abs(p.x-item.center.x)>item.half.x+60)continue;
                    if(item.Gap(p)<=60*60){item.urgent=true;break;}
                }
                if(item.started||(!item.urgent&&gap>185*185))continue;
                int timer=item.deck?Load13.ColliderDeck:Load13.ColliderGround;
                long start=Load13.Begin();
                item.job=new U2Bake{mesh=item.mesh.GetEntityId()}.Schedule();
                item.started=scheduled=true;
                Load13.End(timer,start);
            }
            // Dispatch the whole batch before waiting for any one urgent surface.
            if(scheduled)JobHandle.ScheduleBatchedJobs();
            for(int i=u2Pending.Count-1;i>=0;i--){
                var item=u2Pending[i];
                if(!item.started||(!item.urgent&&!item.job.IsCompleted))continue;
                long start=Load13.Begin();
                item.job.Complete();
                var collider=item.surface.AddComponent<MeshCollider>();
                collider.cookingOptions=U2Options;
                collider.sharedMesh=item.mesh;
                if(!Valley.Off("groundfilter")){
                    if(!groundFiltered){groundFiltered=true;Physics.ContactModifyEvent+=GroundFilter;}
                    collider.hasModifiableContacts=true;groundIds.Add(collider.GetEntityId());
                }
                if(!item.deck){item.owner.contact=collider;StreamEvents|=16;}
                Load13.End(item.deck?Load13.ColliderDeck:Load13.ColliderGround,start);
                u2Pending.RemoveAt(i);
            }
        }
        void RefreshDetail(Vector2 player){if(Valley.Headless)return;          // no ground pages without a graphics card

            Block raise=null,drop=null;
            float closest=185*185,furthest=258*258;
            foreach(var pair in active){
                var b=pair.Value;
                float gap=Gap2(pair.Key,player);
                if(b.tile.roadIds.Length==0)continue;
                if(b.baked.width==512&&gap<closest){raise=b;closest=gap;}
                if(b.baked.width==1024&&gap>furthest){drop=b;furthest=gap;}
            }
            if(raise!=null)Repaint(raise,true);
            else if(drop!=null)Repaint(drop,false);
        }
        WorldData.Tile Prepare(WorldData data,Vector2Int cell,ReadBuffers packet,byte[] pixels){
            var origin=WorldData.Origin(cell);
            var points=packet.terrain;
            for(int j=0;j<49;j++)for(int i=0;i<49;i++)
                points[j*49+i]=data.World(origin+new Vector2(i*3,j*3));
            PrepareGrid(packet);
            var tile=data.Read(cell,pixels,packet.mesh,packet.apronPage,packet.walkPage,packet,false,packet.groundPage,packet.groundSeal);
            tile.scratch=packet;
            FabricReplace(tile,data);
            if(tile.surfaces!=null&&!Valley.Off("solid"))tile.solid8=Solid8Mesh.Surfaces(data,tile.surfaces);
            if(tile.surfaces!=null){
                // Retain only bounded buffers between reads. Outsize civic
                // meshes get a one-shot index buffer rather than growing the pool.
                var b=tile.surfaces;
                TransferWalkEnds(cell,b);
                b.upload=b.vertexCount>packet.mesh.ceiling?new BlockUpload():packet.mesh.upload;
                b.upload.Collect(b);
            }
            data.IndexRoads(tile);
            tile.bank=ShoreProfile(origin);
            PrepareStand(tile,origin);
            tile.roadside=ProjectWayside(cell);
            return tile;
        }
        void ChangeRing(Vector2 player,Vector2Int center,bool jump){
            // Explicit destination changes need tyre contact before the next
            // physics tick. No tile read wait is allowed on an ordinary drive.
            if(!jump)foreach(var item in jobs)
                if(Distance(previous,item.Key)>NearCells&&Distance(center,item.Key)<=NearCells)SpeculativeHits++;
            previous=center;
            retiring.Clear();
            int filled=0;
            foreach(var key in active.Keys)
                if(Distance(center,key)>NearCells)retiring.Add(key);
                else ++filled;
            unfilled=Window-filled;
            // Test-only delay of publication. Read real files and keep moving.
            delayed=testDelay&&!jump&&active.Count==Window?8:0;
            if(!jump)return;
            foreach(var k in retiring)Retire(k);
            retiring.Clear();
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
                var key=center+new Vector2Int(i,j);
                if(active.TryGetValue(key,out var current)){
                    if(!Valley.Headless&&current.baked.width==512&&DetailNeeded(current.tile,player))Repaint(current,true);
                    continue;
                }
                var tile=jobs.TryGetValue(key,out var task)?task.GetAwaiter().GetResult():Prepare(Data,key,ForCell(key),TakePixels());
                jobs.Remove(key);Attach(tile,player);unfilled--;
            }
        }
        void Request(Vector2Int key){
            var data=Data;
            var packet=ForCell(key);
            var pixels=TakePixels();
            jobs.Add(key,Task.Run(()=>Prepare(data,key,packet,pixels)));
        }
        void FillJobs(Vector2 player,Vector2Int target,bool ahead){
            // Each slot owns one decoded packet, even while waiting for upload.
            // Distance to the tile edge, with a small lead in the travel direction.
            var focus=player+velocityHint*58;
            while(jobs.Count<MaxReads){
                float best=float.PositiveInfinity;var next=target;
                for(int i=-NearCells;i<=NearCells;i++)for(int j=-NearCells;j<=NearCells;j++){
                    var k=target+new Vector2Int(i,j);
                    if(ahead&&Distance(k,previous)<=NearCells)continue;
                    if(active.ContainsKey(k)||jobs.ContainsKey(k))continue;
                    float d=Gap2(k,focus);
                    if(d<best){best=d;next=k;}
                }
                if(float.IsInfinity(best))break;
                Request(next);
                if(ahead)SpeculativeReads++;
            }
        }
        void StreamRing(Vector2 player,Vector2Int center,bool jump){
            StreamEvents=0;
            var delta=player-samplePosition;samplePosition=player;
            if(jump)velocityHint=Vector2.zero;
            else if(delta.sqrMagnitude>.000001f)velocityHint=delta.normalized;
            bool move=jump||center!=previous;
            if(move){long t13=Load13.Begin();ChangeRing(player,center,jump);Load13.End(Load13.Ring,t13);}
            var look=WorldData.Cell(player+velocityHint*38);
            // Drop completed stale results. Keep unfinished ones counted
            // against the same hard cap, even after repeated map jumps.
            discard.Clear();
            Vector2Int next=default;float best=float.PositiveInfinity;
            foreach(var entry in jobs){
                if(!entry.Value.IsCompleted)continue;
                if(entry.Value.IsFaulted)throw entry.Value.Exception.GetBaseException();
                if(Distance(entry.Key,center)>NearCells){
                    if(unfilled>0||Distance(entry.Key,look)>NearCells)discard.Add(entry.Key);
                    continue;
                }
                float d=Gap2(entry.Key,player);
                if(d<best){best=d;next=entry.Key;}
            }
            foreach(var key in discard){
                // Only completed out-of-range jobs can enter discard.
                var tile=jobs[key].GetAwaiter().GetResult();
                jobs.Remove(key);ReturnPacket(tile);ReturnPixels(tile);
            }
            if(delayed>0){
                best=float.PositiveInfinity;
                if(active.Count!=Window)throw new System.InvalidOperationException("Lost scenery during read delay");
                if(--delayed==0)Debug.Log($"AMHERST delayed 8 updates with {active.Count} live tiles at {center}");
            }
            // Keep the old blocks until a completed packet is ready. Lend
            // one slot to the upload, never two, even during a reversal.
            // Retire the furthest block so the nearest edge goes last.
            if(float.IsInfinity(best)){
                if(!jump&&unfilled==0){long t13=Load13.Begin();RefreshDetail(player);Load13.End(Load13.Detail,t13);}
            }else if(retiring.Count>0&&active.Count>=Window){
                int nextOut=0;
                float furthest=-1;
                for(int i=0;i<retiring.Count;i++){
                    float gap=Gap2(retiring[i],player);
                    if(gap>furthest){furthest=gap;nextOut=i;}
                }
                long t13=Load13.Begin();Retire(retiring[nextOut]);Load13.End(Load13.Retire,t13);retiring.RemoveAt(nextOut);
            }else{
                var ready=jobs[next];jobs.Remove(next);
                long t13=Load13.Begin();Attach(ready.GetAwaiter().GetResult(),player);Load13.End(Load13.Attach,t13);unfilled--;
                // Attach itself registers the inner 3x3, including jump destinations.
                if(Distance(previous,next)>1)EnableContact(active[next]);
                StreamEvents|=2;
            }
            U2Refresh(player);
            if(unfilled>0)FillJobs(player,center,false);
            else if(look!=center&&jobs.Count<MaxReads)FillJobs(player,look,true);
            long h13=Load13.Begin();UpdateHorizon(center,move,jump);Load13.End(Load13.Horizon,h13);
        }
    }
}
