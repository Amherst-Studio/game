using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Jobs;

namespace Amherst {
    public sealed partial class Homecoming {
        internal bool Hitch131Playing=>ready&&!preparingPlace31&&!coop16ServerOn;
        // First the loose bodies, which fall without ground: the answer is how many. Then, if asked, the cars on their lanes.
        internal int U2Cars(List<Vector2> positions,bool lanes){
            if(car!=null)positions.Add(SolidMap(motoring&&chassis!=null?chassis.position:car.position));
            foreach(var loose in crash8Cars)
                if(loose!=null&&loose.active)positions.Add(SolidMap(loose.body.position));
            for(int i=0;i<Collide16Movers;i++)
                if(collide16Slot[i]==0&&Collide16State(i,out var map,out _,out _,out _,out _))positions.Add(map);
            int loosely=positions.Count;
            if(!lanes)return loosely;
            foreach(var c in traffic)if(c.crash8==0)positions.Add(c.lane);
            // Include parked, mission and remote cars from the latest collision snapshot.
            for(int i=0;i<collide16Count;i++)
                if(collide16List[i].kind==Collide16IsOther||collide16List[i].kind==Collide16IsParked)positions.Add(collide16List[i].map);
            return loosely;
        }
    }

    public sealed partial class Neighborhood {
        // The same 7x7 tile footprint, plus inexpensive silhouettes out to
        // FarCells. The unfilled count excludes speculative reads, so neither
        // the horizon nor a trip's starting gate waits for speculative I/O.
        const int MaxReads=3;
        const int Window=(NearCells*2+1)*(NearCells*2+1);
        readonly List<Vector2Int> retiring=new List<Vector2Int>(Window);
        readonly List<Vector2Int> discard=new List<Vector2Int>(Intro32Readers);
        // A faulted task has no tile to give its loans back.
        readonly Dictionary<Vector2Int,(ReadBuffers packet,byte[] pixels)> stream126Loans=new(Intro32Readers);
        readonly Dictionary<Vector2Int,double> stream126Retry=new(Window);
        readonly Vector2[] gridUV=new Vector2[49*49];
        readonly int[] gridIndices=new int[48*48*6];
        int unfilled;
        bool testDelay;
        int delayed;
        // The main thread loans each packet to exactly one read. The pixel
        // page lives until the block retires. Staging lists and vertices can
        // return immediately after the mesh and placements are copied.
        internal sealed class ReadBuffers {
            public byte[] apronPage,walkPage,groundPage;
            public readonly StripeStaging stripes=new StripeStaging();
            public readonly MeshStaging local=new MeshStaging();
            public MeshStaging mesh;
            public readonly Vector3[] terrain=new Vector3[49*49];
            public SurveyTerrain survey;
            public readonly StreetPoint[] grid=new StreetPoint[49*49];
            public Bounds gridBounds;
            public List<Vector3> boltwoodPoints;
            public List<int> boltwoodIds;
            public Vector3[] contact;       // Mill Street: the heights before the bed was lowered
            public readonly GroundCut cut=new GroundCut();
            public readonly List<Tree> stand=new List<Tree>(256),understory=new List<Tree>();
            public bool planted;
            internal List<TreePit> pits44;
            internal bool hitch131PitsReady,hitch131FrontsReady;
            internal List<FrontSite22> hitch131Fronts;
            internal Exception hitch131FrontError;
            internal HomeLight[] shops44;
            internal List<Matrix4x4>[] zoom138Gravel;
        }
        readonly Stack<ReadBuffers> packets=new Stack<ReadBuffers>(Intro32Readers+1);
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
            }
            return packet;
        }
        void ReturnPixels(WorldData.Tile tile){
            Stream126Pages(tile.walkField,tile.aprons,tile.ground,tile.pixels);
            tile.walkField=tile.aprons=tile.ground=null;
            tile.pixels=null;
        }
        void Stream126Pages(byte[] walk,byte[] apron,byte[] ground,byte[] pixels){
            if(walk!=null&&fieldPool.Count<18)fieldPool.Push(walk);
            if(apron!=null&&fieldPool.Count<18)fieldPool.Push(apron);
            if(ground!=null&&fieldPool.Count<18)fieldPool.Push(ground);
            if(pixels!=null&&pixelPool.Count<Window)pixelPool.Push(pixels);
        }
        void ReturnPacket(WorldData.Tile tile){
            Stream126Recycle(tile.scratch);
            tile.scratch=null;
        }
        void Stream126Recycle(ReadBuffers packet){
            MeshRequests+=packet.mesh.requests;
            MeshReused+=packet.mesh.reused;
            MeshBytesSaved+=packet.mesh.avoided;
            packet.mesh.Reset();
            packet.mesh.busy=false;
            packet.mesh=null;
            PaintReads+=packet.stripes.reads;PaintReused+=packet.stripes.hits;
            PaintAvoided+=packet.stripes.avoided;
            packet.stripes.reads=packet.stripes.hits=0;packet.stripes.avoided=0;
            packet.apronPage=packet.walkPage=packet.groundPage=null;
            packet.boltwoodPoints=null;packet.boltwoodIds=null;packet.contact=null;
            packet.planted=false;
            packet.hitch131PitsReady=packet.hitch131FrontsReady=false;
            packet.hitch131Fronts=null;packet.hitch131FrontError=null;
            packet.pits44=null;packet.shops44=null;
            packet.zoom138Gravel=null;
            packet.stand.Clear();
            packet.understory.Clear();
            if(packets.Count<=(Intro32On?Intro32Readers:MaxReads))packets.Push(packet);
        }
        Vector2 samplePosition,velocityHint;
        public int StreamEvents{get;private set;}
        public int SpeculativeHits{get;private set;}
        public int SpeculativeReads{get;private set;}

        Homecoming hitch131Game;
        void InitStream(){
            hitch131Game=GetComponent<Homecoming>();
            var args=System.Environment.GetCommandLineArgs();
            bool test=Valley.Testing;
            auditStand=test&&System.Array.IndexOf(args,"-checkGrowth")>=0;
            testDelay=test&&System.Array.IndexOf(args,"-delayTerrain")>=0;
            checkGrid=test&&System.Array.IndexOf(args,"-checkGrid")>=0;
            int k=0;
            for(int j=0;j<49;j++)for(int i=0;i<49;i++){
                int u=j*49+i;
                gridUV[u]=new Vector2(i/48f,j/48f);
                if(i>=48||j>=48)continue;
                gridIndices[k++]=u;gridIndices[k++]=u+1;gridIndices[k++]=u+49;
                gridIndices[k++]=u+49;gridIndices[k++]=u+1;gridIndices[k++]=u+50;
            }
        }
        void ReleaseStream(){
            if(flight197Points.IsCreated)flight197Points.Dispose();
            Intro32Release();
            foreach(var item in u2Pending)item.job.Complete();
            u2Pending.Clear();
        }
        readonly List<Collider> retiringColliders=new List<Collider>();
        void Retire(Vector2Int key){
            RetireHooks(key);
            var b=active[key];
            b.root.GetComponentsInChildren(true,retiringColliders);
            foreach(var c in retiringColliders)groundIds.Remove(c.GetEntityId());     // ground and decks
            retiringColliders.Clear();
            for(int i=u2Pending.Count-1;i>=0;i--){
                if(u2Pending[i].owner!=b)continue;
                u2Pending[i].job.Complete();
                u2Pending.RemoveAt(i);
            }
            b.root.SetActive(false);
            KerbRetire316(b);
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
        static void U2Schedule(U2Contact item){
            long start=Load13.Begin();
            // Native heightfields need no triangle cooking job.
            if(item.mesh!=null)item.job=new U2Bake{mesh=item.mesh.GetEntityId()}.Schedule();
            item.started=true;
            Load13.End(item.deck?Load13.ColliderDeck:Load13.ColliderGround,start);
        }
        // Give the job the rest of Attach (roads, landmarks and texture uploads)
        // to finish before the urgent check. No collision mesh changes after this point.
        void U2Dispatch31(int first,Vector2 player){
            bool scheduled=false;
            for(int i=first;i<u2Pending.Count;i++){
                var item=u2Pending[i];
                if(item.Gap(player)>185*185)continue;
                U2Schedule(item);
                scheduled=true;
            }
            if(scheduled)JobHandle.ScheduleBatchedJobs();
        }
        int u2Turn;
        bool U2Refresh(Vector2 player,bool covered){
            if(u2Pending.Count==0)return true;
            long whole=Load13.Begin();
            u2Cars.Clear();
            var game=GetComponent<Homecoming>();
            // A car on its lane needs the ground made in good time, but nobody has to wait for it: a look now and then is enough.
            int loosely=game!=null?game.U2Cars(u2Cars,++u2Turn%12==0):0;
            var ahead=player+velocityHint*58;           // as for the reads: a little earlier where the drive goes
            bool scheduled=false;
            foreach(var item in u2Pending){
                float gap=item.Gap(player);
                item.urgent=gap<=60*60||Intro32On&&item.Gap(intro32Foot)<=60*60;
                bool soon=item.urgent||Mathf.Min(gap,item.Gap(ahead))<=185*185;
                if(!item.urgent)for(int i=0;i<u2Cars.Count;i++){
                    if(i>=loosely&&(soon||item.started))break;
                    var p=u2Cars[i];
                    if(Mathf.Abs(p.x-item.center.x)>item.half.x+60||item.Gap(p)>60*60)continue;
                    soon=true;
                    if(i<loosely){item.urgent=true;break;}
                }
                if(item.started||!soon)continue;
                U2Schedule(item);
                scheduled=true;
            }
            // Dispatch the whole batch before waiting for any one urgent surface.
            if(scheduled)JobHandle.ScheduleBatchedJobs();
            int taken=0;
            bool ready=true;
            for(int i=u2Pending.Count-1;i>=0;i--){
                var item=u2Pending[i];
                // With the simulation parked under the opening, poll even the landing surfaces.
                if((covered||Intro32On||host!=null&&host.Switch30Landing31&&!host.Coop16Runs)&&item.urgent&&!item.job.IsCompleted){ready=false;continue;}
                // At most two a frame that nobody is waiting for.
                if(!item.started||(!item.urgent&&(taken>1||!item.job.IsCompleted)))continue;
                if(!item.urgent)taken++;
                long start=Load13.Begin();
                if(Load13.On&&!item.job.IsCompleted){
                    // By the clock: a waiting thread does not work.
                    long wait=System.Diagnostics.Stopwatch.GetTimestamp();
                    item.job.Complete();
                    Load13.Ms[Load13.ContactWait]+=(System.Diagnostics.Stopwatch.GetTimestamp()-wait)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                }else item.job.Complete();
                Collider collider;
                if(item.mesh!=null){
                    var mesh=item.surface.AddComponent<MeshCollider>();
                    mesh.cookingOptions=U2Options;
                    mesh.sharedMesh=item.mesh;
                    collider=mesh;
                }else{
                    collider=item.owner.survey.Attach(item.surface);
                    item.owner.survey=null;
                }
                if(!groundFiltered){groundFiltered=true;Physics.ContactModifyEvent+=GroundFilter;}
                collider.hasModifiableContacts=true;groundIds.Add(collider.GetEntityId());
                if(!item.deck){item.owner.contact=collider;StreamEvents|=16;}
                Load13.End(item.deck?Load13.ColliderDeck:Load13.ColliderGround,start);
                u2Pending.RemoveAt(i);
            }
            Load13.End(Load13.ContactAll,whole);
            return ready;
        }
        WorldData.Tile Prepare(WorldData data,Vector2Int cell,ReadBuffers packet,byte[] pixels){
            var origin=WorldData.Origin(cell);
            var points=packet.terrain;
            for(int j=0;j<49;j++)for(int i=0;i<49;i++)
                points[j*49+i]=data.World(origin+new Vector2(i*3,j*3));
            var tunnels=cell==ServiceTunnels.Cell?data.tunnels:null;
            packet.survey=new SurveyTerrain(points,tunnels);
            PrepareGrid(packet);
            var tile=data.Read(cell,pixels,packet.mesh,packet.apronPage,packet.walkPage,packet,false,packet.groundPage);
            tile.scratch=packet;
            FabricReplace(tile,data);
            tile.posts30=Lamps30.Cut(tile.surfaces,data.controls,cell);
            if(tile.surfaces!=null)tile.solid8=Solid8Mesh.Surfaces(data,tile.surfaces);
            if(tile.surfaces!=null){
                // Retain only bounded buffers between reads. Outsize civic
                // meshes get a one-shot index buffer rather than growing the pool.
                var b=tile.surfaces;
                TransferWalkEnds(cell,b);
                SmoothWalks(b);
                b.upload=b.vertexCount>packet.mesh.ceiling?new BlockUpload():packet.mesh.upload;
                b.upload.Collect(b);
            }
            data.IndexRoads(tile);
            data.rural.Prepare(data,tile);
            if(!Valley.Headless)Zoom138PrepareGravel(tile,packet);
            tile.bank=ShoreProfile(origin);
            if(tile.ground!=null)Rally21Page.Stamp(cell,tile.ground,data.roads,tile.roadIds,origin);
            if(tile.ground!=null)Factions28Page.Stamp(cell,tile.ground,data.roads,tile.roadIds,origin);
            if(tile.ground!=null)Heist29Page.Stamp(cell,tile.ground,data.roads,tile.roadIds,origin);
            LowerBridgeBed(cell,packet);      // after the paint has read the heights
            CutGround(tile,origin,packet);
            if(!Valley.Headless)tunnels?.Cut(packet.cut);
            if(data.boltwood!=null&&cell==BoltwoodGarage.Cell)BoltwoodPrepare(packet);
            if(!Valley.Headless)packet.cut.Collect36();
            // Read the downtown triangle lists while this packet still belongs to the worker.
            packet.pits44=FindTreePits(tile);
            packet.shops44=tile.surfaces==null?null:ShopsRead(tile.surfaces);
            PrepareStand(tile,origin);
            tile.roadside=ProjectWayside(cell);
            return tile;
        }
        WorldData.Tile Hitch131Prepare(WorldData.Tile tile){
            var cell=tile.cell;
            var packet=tile.scratch;
            // Only PlantGreen adds footprints before the pit pass, on two Cherry Lane cells.
            if(packet.pits44!=null&&(cell.y!=-8||cell.x<4||cell.x>5)){
                CoverPits44(tile,packet.pits44);
                packet.hitch131PitsReady=true;
            }
            // The timing probe writes shared counters. Ordinary window scans only read the packet.
            if(!frontTiming22&&packet.shops44!=null&&FrontSite22.Reading&&!Valley.Headless){
                try{packet.hitch131Fronts=FrontGlass22(tile.surfaces);}
                catch(Exception e){packet.hitch131FrontError=e;}
                packet.hitch131FrontsReady=true;
            }
            return tile;
        }
        void ChangeRing(Vector2 player,Vector2Int center,bool jump){
            // Explicit destination changes need tyre contact before the next
            // physics tick. No tile read wait is allowed on an ordinary drive.
            if(!jump)foreach(var item in jobs)
                if(Distance(previous,item.Key)>NearCells&&Distance(center,item.Key)<=NearCells)SpeculativeHits++;
            previous=center;
            discard.Clear();
            foreach(var key in stream126Retry.Keys)
                if(Distance(center,key)>NearCells+1)discard.Add(key);
            foreach(var key in discard)stream126Retry.Remove(key);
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
                if(active.ContainsKey(key)||Stream126Waiting(key))continue;
                var tile=Stream126Take(key);
                if(tile==null)continue;
                Attach(tile,player);unfilled--;
            }
        }
        bool Stream126Waiting(Vector2Int key)=>stream126Retry.TryGetValue(key,out double retry)&&Time.realtimeSinceStartupAsDouble<retry;
        // Consume a finished request or read a jump destination here. Only the main thread recycles storage.
        WorldData.Tile Stream126Take(Vector2Int key){
            bool pending=jobs.TryGetValue(key,out var task);
            var loan=pending?stream126Loans[key]:(packet:ForCell(key),pixels:TakePixels());
            if(pending){jobs.Remove(key);stream126Loans.Remove(key);}
            try{
                var tile=pending?task.GetAwaiter().GetResult():Prepare(Data,key,loan.packet,loan.pixels);
                stream126Retry.Remove(key);
                return tile;
            }catch(Exception e){
                var packet=loan.packet;
                Stream126Pages(packet.walkPage,packet.apronPage,packet.groundPage,loan.pixels);
                Stream126Recycle(packet);
                bool first=!stream126Retry.ContainsKey(key);
                if(first)Debug.LogWarning($"AMHERST tile {key} read failed: {e.Message}");
                stream126Retry[key]=Time.realtimeSinceStartupAsDouble+(first?1:5);
                return null;
            }
        }
        void Request(Vector2Int key){
#if AMHERST_TESTS
            Hitch36.Current?.Read(key);
#endif
            var data=Data;
            var packet=ForCell(key);
            var pixels=TakePixels();
            stream126Loans.Add(key,(packet,pixels));
            jobs.Add(key,Task.Run(()=>{
#if AMHERST_TESTS
                long bytes=GC.GetAllocatedBytesForCurrentThread();
                var packed=packet.mesh.packed;
#endif
                var tile=Hitch131Prepare(Prepare(data,key,packet,pixels));
#if AMHERST_TESTS
                // A lower bound even on runtimes that return zero for the thread counter.
                long arrays=68L*(tile.roadside?.Length??0);
                if(tile.pixels!=pixels)arrays+=tile.pixels?.Length??0;
                if(tile.ground!=packet.groundPage)arrays+=tile.ground?.Length??0;
                if(tile.walkField!=packet.walkPage)arrays+=tile.walkField?.Length??0;
                if(tile.aprons!=packet.apronPage)arrays+=tile.aprons?.Length??0;
                if(packet.mesh.packed!=packed)arrays+=56L*packet.mesh.positions.Length;
                Load13.Hitch131Read(GC.GetAllocatedBytesForCurrentThread()-bytes,arrays);
#endif
                return tile;
            }));
        }
        void FillJobs(Vector2 player,Vector2Int target,bool ahead,int radius=NearCells){
            // Each slot owns one decoded packet, even while waiting for upload.
            // Distance to the tile edge, with a small lead in the travel direction.
            var focus=radius==1?player:player+velocityHint*58;
            int limit=Intro32On?Mathf.Min(Intro32Limit,unfilled-intro32Held):MaxReads;
            while(jobs.Count<limit){
                float best=float.PositiveInfinity;var next=target;
                for(int i=-radius;i<=radius;i++)for(int j=-radius;j<=radius;j++){
                    var k=target+new Vector2Int(i,j);
                    if(ahead&&Distance(k,previous)<=NearCells)continue;
                    if(active.ContainsKey(k)||jobs.ContainsKey(k)||Stream126Waiting(k))continue;
                    float d=Intro32On?Intro32Order(k):Gap2(k,focus);
                    if(d<best){best=d;next=k;}
                }
                if(float.IsInfinity(best))break;
                Request(next);
                if(ahead)SpeculativeReads++;
            }
        }
        // The opening and save restore can yield before Place. Keep the same three
        // readers and packet pool as a drive. A frame publishes at most one tile.
        internal bool PreparePlace31(Vector2 at){
            Patches21Stop();
#if AMHERST_TESTS
            if(hitch131Compare){
                try{Hitch131Pair();}
                catch(Exception e){Debug.LogException(e);Application.Quit(3);hitch131Compare=false;}
                return false;
            }
#endif
            double until=Time.realtimeSinceStartupAsDouble+.004;
            if(!StreamRing(at,WorldData.Cell(at),false,true))return false;
            return Fill18(until);
        }
        bool Intro32Baking(Block block){
            foreach(var item in u2Pending)
                if(item.owner==block&&item.started&&!item.job.IsCompleted)return true;
            return false;
        }
        bool StreamRing(Vector2 player,Vector2Int center,bool jump,bool covered=false){
            if(Intro32On&&!covered){
                Intro32Step();
                return true;
            }
            return StreamRingCore(player,center,jump,covered);
        }
        int flight197Upload=-1;
        internal bool Flight197Busy=>flight197Upload==Time.frameCount;
        void PublishBlock49(Vector2Int key,Vector2 player,bool slice){
            if(host!=null&&host.Flying44)flight197Upload=Time.frameCount;
            long start=Load13.Begin();
            // The inner ring must have real ground before the next physics step.
            // A flight touches no ground.
            slice&=Distance(previous,key)>1||host!=null&&host.Flying44;
            bool done=Attach(jobs[key].GetAwaiter().GetResult(),player,slice);
            Load13.End(Load13.Attach,start);
            if(!done)return;
            jobs.Remove(key);stream126Loans.Remove(key);stream126Retry.Remove(key);unfilled--;
            if(Distance(previous,key)>1)EnableContact(active[key]);
            StreamEvents|=2;
        }
        bool StreamRingCore(Vector2 player,Vector2Int center,bool jump,bool covered){
            StreamEvents=0;
            var delta=player-samplePosition;samplePosition=player;
            if(jump||covered||Intro32On)velocityHint=Vector2.zero;
            else if(delta.sqrMagnitude>.000001f)velocityHint=delta.normalized;
            bool move=jump||center!=previous;
            bool slice=!jump&&!covered&&!Intro32On&&!Valley.Headless&&hitch131Game&&hitch131Game.Hitch131Playing;
            // Keep the loan across a crossing if the new ring still wants it.
            bool ground=slice&&!(host!=null&&host.Flying44);
            bool flush=move&&building49!=null&&(!slice||Distance(center,building49.tile.cell)>NearCells||ground&&Distance(center,building49.tile.cell)<=1);
            if(flush)PublishBlock49(building49.tile.cell,player,false);
            if(move){long t13=Load13.Begin();ChangeRing(player,center,jump);Load13.End(Load13.Ring,t13);}
            if(covered)delayed=0;
            var look=WorldData.Cell(player+velocityHint*38);
            // Drop completed stale results. Keep unfinished ones counted
            // against the same hard cap, even after repeated map jumps.
            bool landing44=!covered&&host!=null&&host.Flying44&&host.Switch30Landing31&&!Switch30Ground(player);
            discard.Clear();
            Vector2Int next=default;float best=float.PositiveInfinity;
            foreach(var entry in jobs){
                if(building49!=null&&entry.Key==building49.tile.cell)continue;
                if(!entry.Value.IsCompleted)continue;
                if(entry.Value.IsFaulted||entry.Value.IsCanceled){discard.Add(entry.Key);continue;}
                if(Distance(entry.Key,center)>(landing44?1:NearCells)||Intro32On&&unfilled==intro32Held){
                    if(Intro32On||unfilled>0||Distance(entry.Key,look)>NearCells)discard.Add(entry.Key);
                    continue;
                }
                float d=Intro32On?Intro32Order(entry.Key):Gap2(entry.Key,player);
                // A diagonal neighbor can be farther than a tile two rows ahead.
                bool inner=ground&&Distance(center,entry.Key)<=1;
                bool bestInner=ground&&!float.IsInfinity(best)&&Distance(center,next)<=1;
                if(inner!=bestInner?inner:d<best){best=d;next=entry.Key;}
            }
            foreach(var key in discard){
                var tile=Stream126Take(key);
                if(tile==null)continue;
                ReturnPacket(tile);ReturnPixels(tile);
            }
            if(delayed>0){
                best=float.PositiveInfinity;
                if(active.Count!=Window)throw new System.InvalidOperationException("Lost scenery during read delay");
                if(--delayed==0)Debug.Log($"AMHERST delayed 8 updates with {active.Count} live tiles at {center}");
            }
            // Keep the old blocks until a completed packet is ready. Lend
            // one slot to the upload, never two, even during a reversal.
            // Retire the furthest block so the nearest edge goes last.
            // Ground beside the player never waits for the steps of a tile farther out.
            bool beside=ground&&!float.IsInfinity(best)&&Distance(center,next)<=1;
            if(building49!=null&&beside)PublishBlock49(building49.tile.cell,player,false);
            // Keep the current loan through the cut. Reads and ground contacts still advance.
            bool hold197=slice&&host!=null&&host.Flight197Cut;
            if(hold197)best=float.PositiveInfinity;
            if(building49!=null){
                if(!hold197)PublishBlock49(building49.tile.cell,player,slice);
            }else if(covered&&retiring.Count>0){
                double until=Time.realtimeSinceStartupAsDouble+.003;
                do{
                    int last=retiring.Count-1;
                    var key=retiring[last];
                    if(Intro32Baking(active[key]))break;
                    Retire(key);retiring.RemoveAt(last);
                }while(retiring.Count>0&&Time.realtimeSinceStartupAsDouble<until);
            }else if(!float.IsInfinity(best)&&retiring.Count>0&&active.Count>=Window){
                int nextOut=-1,edge44=-1;
                float furthest=-1,gap44=-1;
                for(int i=0;i<retiring.Count;i++){
                    if((Intro32On||host!=null&&host.Flying44)&&Intro32Baking(active[retiring[i]]))continue;
                    if(Switch30Keep(retiring[i])){
                        // A reversed trip may already own outer destination cells. Give up only the
                        // farthest padding if all other slots are in use and a landing tile is ready.
                        if(landing44&&!Intro32On&&!InTakeoff49(retiring[i])){
                            float d=Gap2(retiring[i],host.Eye44);
                            if(d>gap44){edge44=i;gap44=d;}
                        }
                        continue;
                    }
                    float gap=Gap2(retiring[i],player);
                    if(gap>furthest){furthest=gap;nextOut=i;}
                }
                if(nextOut<0&&edge44>=0&&gap44>144*144)nextOut=edge44;
                if(nextOut>=0){
                    bool rising=host!=null&&host.Flying44&&host.Switch30Landing31&&!landing44&&slice;
                    double began=rising?Time.realtimeSinceStartupAsDouble:0;
                    long t13=Load13.Begin();
                    Retire(retiring[nextOut]);retiring.RemoveAt(nextOut);
                    Load13.End(Load13.Retire,t13);
                    // Start in the vacated slot so each extra slice need not delay the rest of the row.
                    if(ground&&(beside||!flush))PublishBlock49(next,player,!beside);
                    // Use cheap retirements on the climb to get outer landmarks ahead of the crossing.
                    else if(rising&&!flush&&Time.realtimeSinceStartupAsDouble-began<.00035)
                        PublishBlock49(next,player,true);
                }
            }else if(!float.IsInfinity(best)&&(!flush||!slice||beside)){
                PublishBlock49(next,player,slice);
            }
            bool contacts=U2Refresh(player,covered);
            if(unfilled>0){
                // Give all nine landing cells first refusal, even on the trailing side of the flight.
                if(covered||host!=null&&host.Switch30Landing31)FillJobs(player,center,false,1);
                if(!covered&&!landing44)FillJobs(player,center,false);
            }
            else if(look!=center&&jobs.Count<MaxReads)FillJobs(player,look,true);
            long h13=Load13.Begin();UpdateHorizon(center,move,jump,covered);Load13.End(Load13.Horizon,h13);
            if(covered)return contacts&&retiring.Count==0&&pendingRidge==null&&Switch30Ground(player);
            return contacts;
        }
    }
}
