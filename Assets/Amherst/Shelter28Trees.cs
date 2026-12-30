using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// The trees around the shelter and their footprints belong to the current world.
namespace Amherst {
    public sealed partial class Neighborhood {
        // Blocks retire independently. Never restore into a reused grove list.
        sealed class Fix126Grove {
            internal readonly List<Tree> trees=new List<Tree>();
            internal readonly List<WorldData.Footprint> feet=new List<WorldData.Footprint>();
        }
        readonly System.Runtime.CompilerServices.ConditionalWeakTable<Block,Fix126Grove> fix126Groves=new();

        // Solid8Hide removes the live cut and every footprint at its base.
        internal void Fix126RememberCut(Solid8Shape stem){
            if(!active.TryGetValue(stem.cell,out var block))return;
            foreach(var tree in block.grove){
                if(tree.pose.m03!=stem.pose.m03||tree.pose.m23!=stem.pose.m23)continue;
                var saved=fix126Groves.GetOrCreateValue(block);
                saved.trees.Add(tree);
                foreach(var f in block.tile.houses)if((f.center-stem.c).sqrMagnitude<.01f)saved.feet.Add(f);
                return;
            }
        }
        internal void Fix126RestoreGrove(){
            Patches21Stop();
            foreach(var pair in active){
                var block=pair.Value;
                if(!fix126Groves.TryGetValue(block,out var saved))continue;
                block.grove.AddRange(saved.trees);
                block.tile.houses.AddRange(saved.feet);
                fix126Groves.Remove(block);
                // Two worlds can have the same count but different trees.
                block.grove21?.Drop();block.grove21=null;
                trunkGrids.Remove(pair.Key);
                host.solid8?.Drop(pair.Key);
            }
            shelter28Nearest=null;
        }
        // Takes out every tree 'gone' says so, from a cell that has just been attached or one already standing.
        int Shelter28Clear(Block block,System.Func<Vector2,bool> gone){
            int n=0;
            if(block?.grove==null||block.tile==null)return 0;
            // Keep the original stems. A guest can return to a different set of stumps at home.
            if(host!=null&&host.Shelter28On){
                var origin=WorldData.Origin(block.tile.cell);
                if(host.Shelter28Touches(origin,origin+Vector2.one*WorldData.Size))Shed133Keep(block);
            }
            for(int i=block.grove.Count-1;i>=0;i--){
                var m=block.grove[i].pose;
                var p=new Vector2(m.m03,-m.m23);
                if(!gone(p))continue;
                var saved=fix126Groves.GetOrCreateValue(block);
                saved.trees.Add(block.grove[i]);
                Tree18Fell(block.grove[i],out _);                // its standing object, if it has one
                block.grove.RemoveAt(i);
                var houses=block.tile.houses;
                for(int j=houses.Count-1;j>=0;j--){
                    var f=houses[j];
                    if((f.center-p).sqrMagnitude>=.01f||f.half.x>=1.5f||f.half.y>=1.5f)continue;
                    saved.feet.Add(f);houses.RemoveAt(j);
                }
                n++;
            }
            return n;
        }
        internal int Shelter28ClearAll(System.Func<Vector2,bool> gone){
            Patches21Stop();
            int n=0;
            foreach(var block in active.Values)n+=Shelter28Clear(block,gone);
            return n;
        }
        // Reuse the current target while the player is in range. A swing can retain
        // the previous shape, so never rewrite an existing shape to describe another stem.
        Solid8Shape shelter28Nearest;
        static bool Shed133Size(in Tree tree,out float radius,out float height){
            radius=height=0;
            if(tree.brushRange>0||tree.species>=18||tree.model13>Trees13)return false;
            var m=tree.pose;
            height=Canopy.Heights[tree.species]*m.m11;
            radius=Canopy.Radius[tree.species]*new Vector2(m.m00,m.m20).magnitude*1.08f;
            return height>=4.6f&&radius>=.05f;
        }
        // The nearest tree worth an axe within 'reach' of its bark: not brush, not a sapling.
        internal bool Shelter28Nearest(Vector2 from,float reach,out Solid8Shape found){
            found=null;
            float best=reach;
            var cell=WorldData.Cell(from);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                var key=cell+new Vector2Int(x,y);
                if(!active.TryGetValue(key,out var block)||block.grove==null)continue;
                foreach(var tree in block.grove){
                    var m=tree.pose;
                    var p=new Vector2(m.m03,-m.m23);
                    float distance2=(p-from).sqrMagnitude;
                    if(distance2>(reach+1.5f)*(reach+1.5f)||!Shed133Size(tree,out float r,out float height))continue;
                    float far=Mathf.Sqrt(distance2);
                    if(far-r>=best)continue;
                    best=far-r;
                    found=shelter28Nearest!=null&&shelter28Nearest.pose==m?shelter28Nearest:
                        new Solid8Shape{circle=true,c=p,r=r,y0=m.m13-.4f,y1=m.m13+height,walk=.24f,source=Solid8Source.Tree,cell=key,element=tree.species,pose=m};
                }
            }
            if(found!=null)shelter28Nearest=found;
            return found!=null;
        }
        // Retiring a block recycles its grove. Only the job's small, immutable records survive.
        readonly HashSet<Vector2Int> shed133Cells=new();
        readonly List<(Vector2 at,float radius,float height)> shed133Stems=new();
        internal IReadOnlyList<(Vector2 at,float radius,float height)> Shed133Stems=>shed133Stems;
        void Shed133Keep(Block block){
            if(!shed133Cells.Add(block.tile.cell))return;
            foreach(var tree in block.grove){
                var p=new Vector2(tree.pose.m03,-tree.pose.m23);
                if(Shed133Size(tree,out float r,out float h)&&host.Shed133JobTree(p))shed133Stems.Add((p,r,h));
            }
        }

        // A dedicated world may never have visited the site. Read one land-cover page at a time.
        Task<WorldData.Tile> shed133Read;
        float shed133Retry;
        internal bool Shed133Ready{get;private set;}
        internal void Shed133Warm(Vector2 centre,float radius){
            if(Shed133Ready||Time.unscaledTime<shed133Retry)return;
            if(shed133Read!=null){
                if(!shed133Read.IsCompleted)return;
                var read=shed133Read;shed133Read=null;
                if(read.IsFaulted){
                    Debug.LogWarning("Gazebo grove read failed: "+read.Exception.GetBaseException().Message);
                    shed133Retry=Time.unscaledTime+5;return;
                }
                var tile=read.Result;
                try{
                    if(!shed133Cells.Contains(tile.cell))Shed133Finish(tile);
                }catch(System.Exception e){
                    // Skip a broken cell. Trying it again would fail every frame.
                    shed133Cells.Add(tile.cell);Debug.LogException(e);
                }finally{ReturnPixels(tile);ReturnPacket(tile);}
            }
            var lo=WorldData.Cell(centre-Vector2.one*radius);
            var hi=WorldData.Cell(centre+Vector2.one*radius);
            for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++){
                var key=new Vector2Int(x,y);
                if(shed133Cells.Contains(key))continue;
                shed133Read=Shed133Read(key);return;
            }
            Shed133Ready=true;
        }
        Task<WorldData.Tile> Shed133Read(Vector2Int key){
            var pixels=TakePixels();
            var packet=TakePacket();packet.mesh=packet.local;
            return Task.Run(()=>{
                var origin=WorldData.Origin(key);
                var tile=Data.Read(key,pixels,null,flight41:true);
                tile.scratch=packet;
                tile.aprons=Data.aprons.Read(key,null);
                FabricReplace(tile,Data);
                Data.IndexRoads(tile);
                Data.rural.Prepare(Data,tile);
                tile.bank=ShoreProfile(origin);
                PrepareStand(tile,origin);
                return tile;
            });
        }
        void Shed133Finish(WorldData.Tile tile){
            var origin=WorldData.Origin(tile.cell);
            var block=new Block{tile=tile,grove=tile.scratch.stand};
            // Run the normal authored tree placement without attaching buildings or signs.
            tile.signs.Clear();
            for(int i=tile.instances.Count-1;i>=0;i--)
                if((int)tile.instances[i][0] is <6 or >=24)tile.instances.RemoveAt(i);
            long clock=Load13.Begin();
            Things49(block,origin,ref clock);
            SetAprons(block,origin);
            GroundworkTrees(block,origin);
            TrimRightOfWay(block);
            StampMargins(block,origin);
            YardRules(block);
            Lots10Trees(block);
            Shed133Keep(block);
        }
        // Use the same prefab, rotation and nonuniform scale as Tree18, including when the cell
        // has loaded but the standing object has not been instantiated yet.
        internal Mesh Shelter28Wood(Solid8Shape stem,out Matrix4x4 pose,out int kind){
            pose=stem.pose;kind=-1;
            if(!active.TryGetValue(stem.cell,out var block))return null;
            foreach(var tree in block.grove){
                if(tree.pose.m03!=pose.m03||tree.pose.m23!=pose.m23)continue;
                if(tree.model13==0||!plants13||kinds18==null)return models[highResWood+tree.species];
                kind=Which18(tree.model13);
                pose=Pose18(kind,tree.species,tree.treeWell,tree.pose,out _);
                return kinds18[kind].prefab.transform.Find("Wood_LOD0").GetComponent<MeshFilter>().sharedMesh;
            }
            return null;
        }
        // How many trees stand where 'here' says so: for the checks.
        internal int Shelter28Count(System.Func<Vector2,bool> here){
            int n=0;
            foreach(var block in active.Values)foreach(var tree in block.grove)if(here(new Vector2(tree.pose.m03,-tree.pose.m23)))n++;
            return n;
        }
        // Stems of the trees near a point, nearest first: for the checks.
        internal void Shelter28List(Vector2 round,float radius,List<Vector2> into){
            into.Clear();
            foreach(var block in active.Values)foreach(var tree in block.grove){
                if(!Shed133Size(tree,out _,out _))continue;
                var p=new Vector2(tree.pose.m03,-tree.pose.m23);
                if((p-round).sqrMagnitude<radius*radius)into.Add(p);
            }
            into.Sort((a,b)=>(a-round).sqrMagnitude.CompareTo((b-round).sqrMagnitude));
        }
    }
}
