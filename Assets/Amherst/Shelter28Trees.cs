using System.Collections.Generic;
using UnityEngine;

// The trees round the woods shelter: which stand in the way of it, which can be felled, and taking them out for good.
// A grove may only lose trees after its cell is attached (Neighborhood.cs), and a tree also has a footprint in
// tile.houses, so both go together.
namespace Amherst {
    public sealed partial class Neighborhood {
        // Takes out every tree 'gone' says so, from a cell that has just been attached or one already standing.
        int Shelter28Clear(Block block,System.Func<Vector2,bool> gone){
            int n=0;
            if(block?.grove==null||block.tile==null)return 0;
            for(int i=block.grove.Count-1;i>=0;i--){
                var m=block.grove[i].pose;
                var p=new Vector2(m.m03,-m.m23);
                if(!gone(p))continue;
                Tree18Fell(block.grove[i],out _);                // its standing object, if it has one
                block.grove.RemoveAt(i);
                block.tile.houses.RemoveAll(f=>(f.center-p).sqrMagnitude<.01f&&f.half.x<1.5f&&f.half.y<1.5f);
                n++;
            }
            return n;
        }
        internal int Shelter28ClearAll(System.Func<Vector2,bool> gone){
            int n=0;
            foreach(var block in active.Values)n+=Shelter28Clear(block,gone);
            return n;
        }
        // Reuse the current target while the player is in range. A swing can retain
        // the previous shape, so never rewrite an existing shape to describe another stem.
        Solid8Shape shelter28Nearest;
        // The nearest tree worth an axe within 'reach' of its bark: not brush, not a sapling.
        internal bool Shelter28Nearest(Vector2 from,float reach,out Solid8Shape found){
            found=null;
            float best=reach;
            var cell=WorldData.Cell(from);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                var key=cell+new Vector2Int(x,y);
                if(!active.TryGetValue(key,out var block)||block.grove==null)continue;
                foreach(var tree in block.grove){
                    if(tree.brushRange>0||tree.species>=18||tree.model13>Trees13)continue;
                    var m=tree.pose;
                    var p=new Vector2(m.m03,-m.m23);
                    float far=(p-from).magnitude;
                    if(far>reach+1.5f)continue;
                    float r=Canopy.Radius[tree.species]*new Vector2(m.m00,m.m20).magnitude*1.08f,height=Canopy.Heights[tree.species]*m.m11;
                    if(height<4.6f||r<.05f)continue;
                    if(far-r>=best)continue;
                    best=far-r;
                    found=shelter28Nearest!=null&&shelter28Nearest.pose==m?shelter28Nearest:
                        new Solid8Shape{circle=true,c=p,r=r,y0=m.m13-.4f,y1=m.m13+height,walk=.24f,source=Solid8Source.Tree,cell=key,element=tree.species,pose=m};
                }
            }
            if(found!=null)shelter28Nearest=found;
            return found!=null;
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
                if(tree.brushRange>0||tree.species>=18||tree.model13>Trees13||Canopy.Heights[tree.species]*tree.pose.m11<4.6f)continue;
                var p=new Vector2(tree.pose.m03,-tree.pose.m23);
                if((p-round).sqrMagnitude<radius*radius)into.Add(p);
            }
            into.Sort((a,b)=>(a-round).sqrMagnitude.CompareTo((b-round).sqrMagnitude));
        }
    }
}
