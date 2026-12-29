using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace Amherst {
    // Owners keep their front yards: a trunk hard against a house wall is gone, and pines near a house front
    // or beside a road or walk have their lower boughs sawn off to head height. Woods are left as they grew.
    // Also the foliage material that dissolves near the lens.
    public sealed partial class Neighborhood {
        static Material LeafMaterial(){
            Shader.SetGlobalFloat("_DisableNearFade",0f);
            var leaf=Resources.Load<Material>("Fx/CanopyNear");
            return leaf;
        }

        // Saw heights in the unscaled mesh. A tree takes the one nearest 2.6 m at its own scale.
        static readonly float[] liftLevels={1.4f,1.9f,2.4f,3f,3.7f};
        readonly Dictionary<int,int> liftSlots=new Dictionary<int,int>();
        static readonly ProfilerMarker yard127Saw=new ProfilerMarker("YardTrees.SawMeshes");
        static readonly ProfilerMarker yard127Road=new ProfilerMarker("YardTrees.NearestRoad");
        static readonly ProfilerMarker yard127Filter=new ProfilerMarker("YardTrees.Filter");
        // The value for Tree.trim: the wood and leaf meshes of one pine, lifted.
        int LiftSlot(int variety,bool pruned,int level){
            int key=variety*100+(pruned?50:0)+level;
            if(liftSlots.TryGetValue(key,out int trim))return trim;
            using var sample=yard127Saw.Auto();
            trim=(models.Count-trimStart)/6+1;
            for(int detail=0;detail<3;detail++){
                var kit=Canopy.Grow(variety,detail>0,detail==2,pruned,false,liftLevels[level]);
                visible[models.Count]=new List<Matrix4x4>(12);
                models.Add(kit.wood);models.Add(kit.leaves);
            }
            liftSlots.Add(key,trim);
            return trim;
        }
        static bool WalkNear(List<Vector3> walks,int t,Vector2 p,float clear){
            Vector2 u=new Vector2(walks[t].x,-walks[t].z),v=new Vector2(walks[t+1].x,-walks[t+1].z),w=new Vector2(walks[t+2].x,-walks[t+2].z);
            bool Edge(Vector2 m,Vector2 n){var mn=n-m;return (p-m-mn*Mathf.Clamp01(Vector2.Dot(p-m,mn)/Mathf.Max(mn.sqrMagnitude,1e-6f))).sqrMagnitude<clear*clear;}
            return Edge(u,v)||Edge(v,w)||Edge(w,u);
        }
        // Whether something of this radius at a point comes within .4 m of a way in: the porches and flights of
        // steps that reach out from a house (shells load later, so by distance from its walls), walks and drives.
        bool WayBlocked(WorldData.Tile tile,Vector2 p,float reach){
            float clear=Mathf.Min(6,reach+.4f);
            bool Street(Vector2 centre)=>Vector2.Dot(p-centre,Data.Nearest(tile,centre).point-centre)>0;
            if(fabric!=null&&fabric.touch.TryGetValue(tile.cell,out var list))foreach(int i in list){
                var b=fabric.buildings[i];
                if(p.x<b.lo.x-11||p.x>b.hi.x+11||p.y<b.lo.y-11||p.y>b.hi.y+11||Mathf.Min(b.hi.x-b.lo.x,b.hi.y-b.lo.y)<4)continue;
                if(b.Holds(p,reach+2)||b.Holds(p,reach+4.5f)&&Street((b.lo+b.hi)*.5f))return true;
            }
            foreach(var h in tile.houses){
                if(Mathf.Min(h.half.x,h.half.y)<2||(p-h.center).sqrMagnitude>(h.half.x+h.half.y+11)*(h.half.x+h.half.y+11)||FabricOccupies(tile.cell,h.center,0))continue;
                if(h.Contains(p,reach+2,true)||h.Contains(p,reach+4.5f,true)&&Street(h.center))return true;
            }
            var origin=new Vector2(tile.cell.x*WorldData.Size,tile.cell.y*WorldData.Size);
            var walk=tile.walkField;var lot=tile.aprons;
            for(int k=0;k<9;k++){
                float a=k*.7854f;
                var q=k==8?p:p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*clear;
                if(Groundwork.Paved(tile.ground,q-origin,.1f))return true;
                int x=1+Mathf.FloorToInt((q.x-origin.x)*2),y=1+Mathf.FloorToInt((q.y-origin.y)*2);
                if((uint)x>=290||(uint)y>=290)continue;
                int at=4*(290*y+x);
                if(walk!=null&&(walk[at+2]>=65||walk[at+3]>=65)||lot!=null&&lot[at]>=60)return true;
            }
            return false;
        }
        struct Front { internal Vector2 lo,hi,centre,street; internal WorldData.Footprint foot; internal FabricBuilding record; }
        readonly List<Front> fronts14=new List<Front>(64);
        // Pages attaches one cell at a time. Keep only indices between cells.
        readonly List<int>[] yard127Fronts=new List<int>[14*14],yard127Walks=new List<int>[14*14];
        WorldData.Match Yard127Nearest(WorldData.Tile tile,Vector2 point){
            using var sample=yard127Road.Auto();
            return Data.Nearest(tile,point);
        }
        void YardRules(Block block){
            FilterYardTrees(block);
            // Add the photo-matched bed after the broad procedural porch exclusion.
            // The grove is still mutable here, before the streaming job takes its copy.
            if(block.tile.cell==new Vector2Int(-4,21))FarmPlanting135(block);
        }
        void FilterYardTrees(Block block){
            if(block.grove.Count==0)return;
            using var sample=yard127Filter.Auto();
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            var tile=block.tile;
            var origin=new Vector2(tile.cell.x*WorldData.Size,tile.cell.y*WorldData.Size);
            static int Square(float x)=>Mathf.Clamp(Mathf.FloorToInt(x/12)+1,0,13);
            int Bucket(Vector2 p)=>Square(p.y-origin.y)*14+Square(p.x-origin.x);
            static void Add(List<int>[] grid,int index,int x0,int x1,int y0,int y1){
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)(grid[y*14+x]??=new List<int>()).Add(index);
            }
            foreach(var bin in yard127Fronts)bin?.Clear();
            foreach(var bin in yard127Walks)bin?.Clear();
            fronts14.Clear();
            void House(Vector2 lo,Vector2 hi,WorldData.Footprint foot,FabricBuilding record){
                var centre=(lo+hi)*.5f;
                var road=Yard127Nearest(tile,centre);
                // Expand in world space like the exact test, including both edges.
                Add(yard127Fronts,fronts14.Count,Square(lo.x-14-origin.x),Square(hi.x+14-origin.x),
                    Square(lo.y-14-origin.y),Square(hi.y+14-origin.y));
                fronts14.Add(new Front{lo=lo,hi=hi,centre=centre,street=road.point-centre,foot=foot,record=record});
            }
            // Record buildings, including those just across the cell edge; then older houses.
            // Cars, posts and rails are footprints too: nothing under 4 m wide is a house.
            if(fabric!=null&&fabric.touch.TryGetValue(tile.cell,out var list))
                foreach(int i in list){var b=fabric.buildings[i];if(Mathf.Min(b.hi.x-b.lo.x,b.hi.y-b.lo.y)>=4)House(b.lo,b.hi,null,b);}
            foreach(var h in tile.houses){
                if(Mathf.Min(h.half.x,h.half.y)<2||FabricOccupies(tile.cell,h.center,0))continue;
                float c=Mathf.Abs(h.cos),s=Mathf.Abs(h.sin);
                var r=new Vector2(c*h.half.x+s*h.half.y,s*h.half.x+c*h.half.y);
                House(h.center-r,h.center+r,h,null);
            }
            var walk=tile.walkField;
            bool Paved(Vector2 p){
                if(walk==null)return false;
                int x=1+Mathf.FloorToInt((p.x-origin.x)*2),y=1+Mathf.FloorToInt((p.y-origin.y)*2);
                if((uint)x>=290||(uint)y>=290)return false;
                int k=4*(290*y+x);
                return walk[k+2]>=65||walk[k+3]>=65;
            }
            int gone=0,byHouse=0,byRoad=0,conifers=0;
            var grove=block.grove;
            // Walk triangles sorted once into 12 m squares, each triangle also into the squares 6 m around it.
            var walks=block.walks;
            if(walks!=null)for(int t=0;t+2<walks.Count;t+=3){
                Vector3 u=walks[t],v=walks[t+1],w=walks[t+2];
                // Pairwise min/max avoids four temporary arrays per triangle.
                int x0=Square(Mathf.Min(Mathf.Min(u.x,v.x),w.x)-origin.x-6),x1=Square(Mathf.Max(Mathf.Max(u.x,v.x),w.x)-origin.x+6);
                int y0=Square(Mathf.Min(Mathf.Min(-u.z,-v.z),-w.z)-origin.y-6),y1=Square(Mathf.Max(Mathf.Max(-u.z,-v.z),-w.z)-origin.y+6);
                Add(yard127Walks,t,x0,x1,y0,y1);
            }
            // A shrub or thicket of the grove stays off the ways in (WayBlocked) and the raised walks.
            bool Blocks(Vector2 p,float reach){
                if(WayBlocked(tile,p,reach))return true;
                float clear=Mathf.Min(6,reach+.4f);
                var list=yard127Walks[Bucket(p)];
                if(list!=null)foreach(int t in list)if(WalkNear(walks,t,p,clear))return true;
                return false;
            }
            int shrubs=0;
            for(int i=grove.Count-1;i>=0;i--){
                var tree=grove[i];
                if(tree.treeWell)continue;
                if(tree.brushRange>0){
                    var low=tree.pose;
                    if(Blocks(new Vector2(low.m03,-low.m23),4.5f*Mathf.Sqrt(low.m00*low.m00+low.m20*low.m20))){grove.RemoveAt(i);shrubs++;}
                    continue;
                }
                var m=tree.pose;
                var p=new Vector2(m.m03,-m.m23);
                bool wall=false,front=false;
                var candidates=fronts14.Count==0?null:yard127Fronts[Bucket(p)];
                if(candidates!=null)foreach(int index in candidates){
                    var h=fronts14[index];
                    if(p.x<h.lo.x-14||p.x>h.hi.x+14||p.y<h.lo.y-14||p.y>h.hi.y+14)continue;
                    if(h.record!=null?h.record.Holds(p,2.5f):h.foot.Contains(p,2.5f,true)){wall=true;break;}
                    if(front||Vector2.Dot(p-h.centre,h.street)<=0)continue;
                    front=h.record!=null?h.record.Holds(p,14):h.foot.Contains(p,14,true);
                }
                if(wall){grove.RemoveAt(i);gone++;continue;}
                // Hemlock keeps its boughs to the ground: only where there is room for them.
                if(tree.model13==8){
                    bool close=false;
                    if(candidates!=null)foreach(int index in candidates){
                        var h=fronts14[index];
                        if(p.x<h.lo.x-7||p.x>h.hi.x+7||p.y<h.lo.y-7||p.y>h.hi.y+7)continue;
                        if(h.record!=null?h.record.Holds(p,6):h.foot.Contains(p,6,true)){close=true;break;}
                    }
                    var lane=Yard127Nearest(tile,p);
                    if(close||lane.distance-lane.width<8)grove[i]=tree=new Tree(tree,(byte)7);
                }
                if(tree.species<15||tree.species>17)continue;
                conifers++;
                // The stair pine (slot 8) keeps its own shape.
                if(tree.trim!=0&&tree.trim!=7)continue;
                float scale=m.m11;
                // Under 5 m there is no room to walk beneath: a young tree stays whole.
                if(scale*(tree.trim==0?Canopy.Heights[tree.species]:trainedHeight[6])<5)continue;
                bool road=false;
                if(!front){
                    var near=Yard127Nearest(tile,p);
                    road=near.distance-near.width<6;
                    for(int k=0;k<16&&!road;k++){
                        float a=k*.3927f;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                        road=Paved(p+d*3)||Paved(p+d*6);
                    }
                    if(!road)continue;
                }
                int level=0;
                float want=2.6f/scale;
                for(int k=1;k<liftLevels.Length;k++)if(Mathf.Abs(liftLevels[k]-want)<Mathf.Abs(liftLevels[level]-want))level=k;
                int variety=tree.trim==0?tree.species:varieties[6];
                grove[i]=new Tree(variety+6,m,false,LiftSlot(variety,tree.trim!=0,level));
                if(front)byHouse++;else byRoad++;
            }
            if(Valley.Testing){
                double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                Debug.Log($"AMHERST yard cell {tile.cell.x},{tile.cell.y} trees {grove.Count+gone+shrubs} shrubs-cleared {shrubs} conifers {conifers} lifted-front {byHouse} lifted-road {byRoad} removed-wall {gone} ms {ms:F1} saw-meshes {liftSlots.Count}");
            }
        }
    }
}
