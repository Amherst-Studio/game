using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace Amherst
{
    // Cells own their source geometry. Unity owns connectivity, including across
    // cell boundaries. The nav world is shared with the separate shop surfaces.
    internal sealed partial class FolkWalks
    {
        static readonly bool Streets=!Valley.Off("streetlife");
        public const byte None=0,Walk=1,Drive=2;
        public sealed class Cell {
            public Vector2Int key;
            public readonly List<Vector2> spots=new(256);
            public bool dirty;
            public int furnished;
            internal bool verges,recut;
            internal Mesh mesh;
            internal readonly List<NavMeshBuildSource> geometry=new();
            internal List<NavMeshBuildSource> furniture;
        }

        readonly Dictionary<Vector2Int,Cell> cells=new(64);
        readonly Homecoming game;
        readonly Transform actors;
        readonly NavMeshBuildSettings settings;
        readonly NavMeshQueryFilter filter;
        readonly List<NavMeshBuildSource> sources=new(512);
        readonly HashSet<Vector2Int> touched=new();
        readonly Predicate<Vector2> offWalk;
        NavMeshData surface;
        NavMeshDataInstance instance;
        AsyncOperation bake;
        Cell pending;
        IEnumerator preparing;
        double sliceEnd;
        bool changed,immediate,stale;
        bool Spent=>!immediate&&Time.realtimeSinceStartupAsDouble>=sliceEnd;

        public FolkWalks(Homecoming game,Transform actors){
            this.game=game;
            this.actors=actors;
            offWalk=p=>Kind(p)==None;
            Walkable=NavMesh.GetAreaFromName("Walkable");
            Excluded=NavMesh.GetAreaFromName("Not Walkable");
            var build=NavMesh.GetSettingsByIndex(0);
            // Use the town agent type, with clearance for narrow walks and
            // resolution for the .32 m campus treads. Twelve metres per tile.
            build.agentRadius=.2f;
            build.agentClimb=.34f;
            build.overrideVoxelSize=true;build.voxelSize=.08f;
            build.overrideTileSize=true;build.tileSize=150;
            build.buildHeightMesh=true;
            build.minRegionArea=1;
            settings=build;
            filter=new NavMeshQueryFilter{agentTypeID=build.agentTypeID,areaMask=1<<Walkable};
            ReadCrossings();
        }
        readonly int Walkable,Excluded;

        public bool Built(Vector2Int key)=>cells.TryGetValue(key,out var c)&&!c.dirty;
        public Cell Get(Vector2Int key)=>cells.TryGetValue(key,out var c)?c:null;
        public bool Busy=>pending!=null||bake!=null||changed;

        // An attached block may own raised paving or a wall on our side of
        // the seam. Never resume an iterator over borrowed pages after retire.
        public void Attached(Vector2Int key){
            var neighbours=new RectInt(key-Vector2Int.one,new Vector2Int(3,3));
            if(pending!=null&&neighbours.Contains(pending.key))Abandon();
            foreach(var k in neighbours.allPositionsWithin)if(cells.TryGetValue(k,out var c)){
                c.dirty=true;
                c.furnished=0;
            }
        }
        public void Retire(Vector2Int key){
            Attached(key);
            if(!cells.Remove(key,out var c))return;
            // A bake also reads the meshes of unchanged cells.
            CancelBake();
            stale=true;
            StopSteering();
            UnlinkRetired(key);
            if(c.mesh)Object.Destroy(c.mesh);
            if(cells.Count==0)DropSurface();
            else changed=true;
        }
        void CancelBake(){
            if(bake==null)return;
            NavMeshBuilder.Cancel(surface);
            bake=null;
            changed=true;
        }
        void Abandon(){
            CancelBake();
            EndSurvey();
            preparing=null;
            if(pending!=null&&pending.mesh)Object.Destroy(pending.mesh);
            pending=null;
        }
        void DropSurface(){
            StopSteering();
            if(preparing==null)EndSurvey();
            RemoveCrossings();
            if(instance.valid)instance.Remove();
            instance=default;
            if(surface)Object.Destroy(surface);
            surface=null;
            sources.Clear();
            changed=stale=false;
        }
        public void Clear(){
            Abandon();
            DropSurface();
            foreach(var c in cells.Values)if(c.mesh)Object.Destroy(c.mesh);
            cells.Clear();
        }
        internal void Release21()=>Clear();

        public bool Begin(Vector2Int key){
            if(pending!=null||bake!=null||!game.TownView.Resident(key))return false;
            pending=new Cell{key=key};
            preparing=Collect(pending);
            return true;
        }
        public void Step(double deadline=double.PositiveInfinity){
            if(!Busy||bake is {isDone:false})return;
            sliceEnd=Math.Min(deadline,Time.realtimeSinceStartupAsDouble+.0015);
            try{
                if(bake!=null){bake=null;Publish();return;}
                if(preparing!=null&&(!game.TownView.Resident(pending.key)||
                    game.TownView.Tile(WorldData.Origin(pending.key)+Vector2.one*72)==null)){
                    Abandon();
                    return;
                }
                if(preparing?.MoveNext()==true)return;
                preparing=null;
                UpdateSurface();
            }catch{
                Abandon();
                throw;
            }
        }
        // Synchronous prefill after a jump and the coverage probe only. An
        // AsyncOperation needs player-loop ticks, so never spin waiting on one.
        public void BuildNow(Vector2Int key){
            immediate=true;
            try{
                CancelBake();
                bool requested=pending?.key==key;
                if(pending!=null)Step();
                if((!requested&&Begin(key))||changed)Step();
            }finally{immediate=false;}
        }

        void UpdateSurface(){
            changed=false;
            sources.Clear();
            touched.Clear();
            Bounds bounds=default;
            void Include(Cell c){
                sources.AddRange(c.geometry);
                if(!c.mesh)return;
                // Use the actual source heights and whole, tile-aligned blocks.
                var b=c.mesh.bounds;
                var o=WorldData.Origin(c.key);
                var block=new Bounds(new Vector3(o.x+72,b.center.y,-o.y-72),new Vector3(144,b.size.y+8,144));
                if(touched.Count==0)bounds=block;
                else bounds.Encapsulate(block);
                var lo=WorldData.Cell(new Vector2(b.min.x,-b.max.z));
                var hi=Vector2Int.CeilToInt(new Vector2(b.max.x,-b.min.z)/WorldData.Size);
                foreach(var key in new RectInt(lo,hi-lo).allPositionsWithin)touched.Add(key);
            }
            // Furniture belongs to the published block even during a replacement.
            foreach(var c in cells.Values){
                Include(pending?.key==c.key?pending:c);
                sources.AddRange(c.furniture);
            }
            if(pending!=null&&!cells.ContainsKey(pending.key))Include(pending);
            if(touched.Count==0){DropSurface();Publish();return;}
            // Bounds clip the perimeter. A missing block inside them is a hole,
            // even when an adjacent panel reaches across the retired seam.
            foreach(var key in touched){
                var c=pending?.key==key?pending:Get(key);
                if(c?.mesh)continue;
                var o=WorldData.Origin(key);
                Cut(sources,new Vector3(o.x+72,bounds.center.y,-o.y-72),new Vector3(144,bounds.size.y,144));
            }
            if(!surface)surface=new NavMeshData(settings.agentTypeID);
            if(immediate){
                if(!NavMeshBuilder.UpdateNavMeshData(surface,settings,sources,bounds))
                    throw new InvalidOperationException("Could not build pedestrian NavMesh");
                Publish();
            }else bake=NavMeshBuilder.UpdateNavMeshDataAsync(surface,settings,sources,bounds)
                ??throw new InvalidOperationException("Could not start pedestrian NavMesh update");
        }
        void Publish(){
            if(surface&&!instance.valid){
                instance=NavMesh.AddNavMeshData(surface);
                if(!instance.valid)throw new InvalidOperationException("Could not attach pedestrian NavMesh");
                instance.owner=game;
            }
            if(pending!=null){
                var cell=pending;
                pending=null;
                var old=Get(cell.key);
                cell.furniture=old?.furniture??new();
                cell.furnished=old?.mesh?old.furnished:0;
                cell.recut=old?.recut??false;
                if(old?.mesh)Object.Destroy(old.mesh);
                cells[cell.key]=cell;
                if(!cell.recut||changed)cell.spots.RemoveAll(offWalk);
            }
            if(changed)return;
            stale=false;
            foreach(var c in cells.Values)if(c.recut){
                c.recut=false;
                c.spots.RemoveAll(offWalk);
                game.FolkFurnished(c);
            }
            RefreshCrossings();
        }

        // A point query must hit here. A projection validates the actual hit,
        // including its height, instead of sampling a second floor at its XZ.
        bool Sample(Vector2 p,out NavMeshHit hit,out float lift,float? radius=null){
            hit=default;lift=0;
            if(!instance.valid||!radius.HasValue&&!Get(WorldData.Cell(p))?.mesh)return false;
            var data=game.TownData;
            var point=data.World(p);
            if(!NavMesh.SamplePosition(point,out hit,radius??.8f,filter))return false;
            if(radius.HasValue)p=Map(hit.position);
            else if((Map(hit.position)-p).sqrMagnitude>.0025f)return false;
            lift=hit.position.y-(radius.HasValue?data.Height(p):point.y);
            return Low(lift)&&(!radius.HasValue||Get(WorldData.Cell(p))?.mesh)&&
                data.boltwood?.Opening(p,.65f)!=true&&!game.TownView.InBuilding(p);
        }
        public int Kind(Vector2 p)=>Sample(p,out _,out float lift)?Kind(p,lift):None;
        int Kind(Vector2 p,float lift){
            var cell=cells[WorldData.Cell(p)];
            if(!cell.verges||lift>.09f)return Walk;
            var tile=game.TownView.Tile(p);
            if(tile==null)return None;
            var road=game.TownData.Nearest(tile,p);
            return road.type<=1&&road.distance<=road.width+1.15f&&
                game.TownView.Paving(p)!=2&&!Footpath(tile.At(p))?Drive:Walk;
        }
        public float Lift(Vector2 p)=>Sample(p,out _,out float lift)?lift:0;
        internal bool RoutesReady=>instance.valid&&!stale;
        internal bool TryPath(Vector2 from,Vector2 to,NavMeshPath path){
            path.ClearCorners();
            return RoutesReady&&Sample(from,out var a,out _)&&Sample(to,out var b,out _)&&
                NavMesh.CalculatePath(a.position,b.position,filter,path)&&path.status==NavMeshPathStatus.PathComplete;
        }
        internal bool WalkLine(Vector2 from,Vector2 to,bool sidewalk=false)=>
            (!stale||WorldData.Cell(from)==WorldData.Cell(to))&&
            Sample(from,out var a,out _)&&Sample(to,out var b,out float lift)&&
            (!sidewalk||Kind(to,lift)==Walk)&&!NavMesh.Raycast(a.position,b.position,out _,filter);

        // The public surface supplies route corners. These proxies add Unity's
        // local avoidance for nearby walkers while their bodies own position.
        const int MaxSteeringAgents=32,MaxSteeringObstacles=32;
        const float SteeringRadius=.32f,SteeringHeight=1.7f;
        sealed class SteeringAgent {
            internal NavMeshAgent agent;
            internal int walker=-1;
            internal bool used;
            internal Vector2 corner;
        }
        readonly List<SteeringAgent> steeringAgents=new(MaxSteeringAgents);
        readonly SteeringAgent[] steeringByWalker=new SteeringAgent[Homecoming.FolkCapacity];
        readonly List<NavMeshObstacle> steeringObstacles=new(MaxSteeringObstacles);
        int steeringCount,obstacleCount,activeObstacleCount,createdFrame=-1,createdCount;
        internal bool HasSteering(int walker)=>steeringByWalker[walker]!=null;
        internal bool SteeringActive=>steeringCount>0;

        bool CanCreateSteeringObject(){
            if(createdFrame!=Time.frameCount){createdFrame=Time.frameCount;createdCount=0;}
            if(createdCount>=6)return false;
            createdCount++;
            return true;
        }
        SteeringAgent TakeSteeringAgent(){
            foreach(var slot in steeringAgents)if(slot.walker<0)return slot;
            if(steeringAgents.Count>=MaxSteeringAgents||!CanCreateSteeringObject())return null;
            var body=new GameObject("Outdoor steering");
            body.SetActive(false);
            body.transform.SetParent(actors,false);
            var agent=body.AddComponent<NavMeshAgent>();
            agent.agentTypeID=filter.agentTypeID;
            agent.areaMask=filter.areaMask;
            agent.radius=SteeringRadius;
            agent.height=SteeringHeight;
            agent.updatePosition=agent.updateRotation=agent.updateUpAxis=false;
            agent.autoTraverseOffMeshLink=agent.autoRepath=agent.autoBraking=false;
            var entry=new SteeringAgent{agent=agent};
            steeringAgents.Add(entry);
            return entry;
        }
        internal bool TrySteering(int walker,Vector2 from,Vector2 corner,float speed,out Vector2 velocity){
            velocity=default;
            var entry=steeringByWalker[walker];
            bool bind=entry==null;
            if(bind){
                if(steeringCount>=MaxSteeringAgents||!Sample(from,out var here,out float lift)||Kind(from,lift)!=Walk)return false;
                entry=TakeSteeringAgent();
                if(entry==null)return false;
                entry.walker=walker;
                steeringByWalker[walker]=entry;
                steeringCount++;
                entry.agent.transform.position=here.position;
                entry.agent.gameObject.SetActive(true);
            }
            var agent=entry.agent;
            if(!agent.isOnNavMesh||agent.navMeshOwner!=game||agent.isOnOffMeshLink||
                (Map(agent.nextPosition)-from).sqrMagnitude>.49f){
                ReleaseSteering(walker);
                return false;
            }
            agent.speed=speed;
            if(bind||entry.corner!=corner||agent.isPathStale){
                if(!Sample(corner,out var target,out float lift)||Kind(corner,lift)!=Walk||
                    !agent.SetDestination(target.position)){
                    ReleaseSteering(walker);
                    return false;
                }
                entry.corner=corner;
            }else if(!agent.pathPending){
                if(agent.pathStatus!=NavMeshPathStatus.PathComplete||agent.nextOffMeshLinkData.valid){
                    ReleaseSteering(walker);
                    return false;
                }
                velocity=Map(agent.desiredVelocity);
            }
            entry.used=true;
            return true;
        }
        internal void FinishSteering(int walker,Vector2 map,float lift){
            var entry=steeringByWalker[walker];
            if(entry==null)return;
            if(!entry.used){ReleaseSteering(walker);return;}
            entry.used=false;
            entry.agent.nextPosition=game.TownData.World(map,lift);
        }
        internal void ReleaseSteering(int walker){
            var entry=steeringByWalker[walker];
            if(entry==null)return;
            entry.agent.gameObject.SetActive(false);
            entry.walker=-1;
            entry.used=false;
            steeringByWalker[walker]=null;
            steeringCount--;
        }
        internal bool SteeringObstacle(Vector3 position,Vector2 velocity,float radius){
            if(obstacleCount>=MaxSteeringObstacles)return false;
            if(obstacleCount==steeringObstacles.Count){
                if(!CanCreateSteeringObject())return false;
                var body=new GameObject("Outdoor steering obstacle");
                body.SetActive(false);
                body.transform.SetParent(actors,false);
                var obstacle=body.AddComponent<NavMeshObstacle>();
                obstacle.shape=NavMeshObstacleShape.Capsule;
                obstacle.center=Vector3.up*(SteeringHeight*.5f);
                obstacle.height=SteeringHeight;
                steeringObstacles.Add(obstacle);
            }
            var slot=steeringObstacles[obstacleCount++];
            slot.transform.position=position;
            slot.radius=radius;
            if(obstacleCount>activeObstacleCount)slot.gameObject.SetActive(true);
            slot.velocity=new Vector3(velocity.x,0,-velocity.y);
            return true;
        }
        internal void FinishSteeringObstacles(){
            for(int i=obstacleCount;i<activeObstacleCount;i++)steeringObstacles[i].gameObject.SetActive(false);
            activeObstacleCount=obstacleCount;
            obstacleCount=0;
        }
        internal void StopSteering(){
            foreach(var entry in steeringAgents)if(entry.walker>=0)ReleaseSteering(entry.walker);
            FinishSteeringObstacles();
        }

        // One synchronous query scratchpad for the town. Only a map point
        // escapes the call. Each walker keeps its own next corner.
        readonly NavMeshPath route=new();
        readonly Vector3[] corners=new Vector3[32];
        internal bool Corner(Vector2 from,Vector2 goal,out Vector2 next){
            next=from;
            if(!TryPath(from,goal,route))return false;
            int count=route.GetCornersNonAlloc(corners);
            if(count<2)return false;
            next=Map(corners[1]);
            if(count>2&&(next-from).sqrMagnitude<.04f&&WalkLine(from,Map(corners[2])))next=Map(corners[2]);
            // Ordinary steps must never consume an off-mesh link. Crossing
            // and shop traversal each have their own admission and timing.
            return WalkLine(from,next);
        }
        internal bool Near(Vector2 target,float radius,out Vector2 p){
            bool found=Sample(target,out var hit,out _,radius);
            p=found?Map(hit.position):target;
            return found;
        }
        internal float Run(Vector2 p,Vector2 direction,float reach){
            if(direction.sqrMagnitude<.001f||!Sample(p,out var start,out _))return 0;
            var end=p+direction*reach;
            if(NavMesh.Raycast(start.position,game.TownData.World(end),out var hit,filter))
                return Mathf.Min(reach,Vector2.Distance(p,Map(hit.position)));
            return Sample(end,out _,out _)?reach:0;
        }
        internal Vector2 Along(Vector2 p){
            if(!Sample(p,out var start,out _)||!NavMesh.FindClosestEdge(start.position,out var edge,filter))return default;
            var normal=Map(edge.normal);
            return new Vector2(-normal.y,normal.x).normalized;
        }
    }
}
