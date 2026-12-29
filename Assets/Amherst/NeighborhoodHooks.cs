using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Extension points and read access inside the streamed world renderer.
    // Use these when a system needs the private Block of a cell or wants to
    // draw from inside Neighborhood.Draw. Everything else should prefer the
    // Homecoming hooks (Hooks.cs), which receive the same events as Valley.Cell.
    public sealed partial class Neighborhood
    {
        // A cell finished attaching: its ground, plants, roadside fixtures and signals exist. Runs before the Homecoming
        // CellAttached hooks. Replayed for every resident cell right after the Start hooks.
        partial void NightBlockAttached(Block block);
        // First statement of Retire: the block and its tile rasters are still intact.
        partial void NightBlockRetired(Block block);
        // Inside Draw(cam), after the car fleet and tree shadows are submitted and before the instanced element batches.
        // 'planes' holds this camera's frustum; 'buffer' (1023 matrices) is free to use as scratch during the hook.
        partial void NightDraw(Camera cam);
        partial void KerbsideDraw(Camera cam);partial void NatureDraw(Camera cam);
        partial void ErrandsDraw(Camera cam);

        // Set by Homecoming once the Start hooks have run. Null in classic mode: nothing below dispatches then.
        internal Homecoming host;

        static void Fault(int system,Exception e){
            bool first=!Valley.Failed(system);
            Valley.Disable(system,e.GetType().Name+": "+e.Message);
            if(first)Debug.LogException(e);
        }
        void AttachHooks(Block block){
            if(host==null||block==null||block.tile==null)return;
            long t13=Load13.Begin();
            if(!Valley.Failed(Valley.Sys.Night))try{NightBlockAttached(block);}catch(Exception e){Fault(Valley.Sys.Night,e);}Load13.End(Load13.Night,t13);t13=Load13.Begin();
            // Trees felled for the woods shelter stay felled.
            if(host.Shelter28Touches((Vector2)block.tile.cell*WorldData.Size,((Vector2)block.tile.cell+Vector2.one)*WorldData.Size))try{Shelter28Clear(block,host.Shelter28Felling);}catch(Exception e){Fault(Valley.Sys.Play,e);}
            var cell=new Valley.Cell(block.tile.cell,block.bounds,block.tile);
            host.CellAttachedHooks(in cell);Load13.End(Load13.CellHooks,t13);
        }
        void RetireHooks(Vector2Int key){
            if(host==null||!active.TryGetValue(key,out var block)||block.tile==null)return;
            var cell=new Valley.Cell(key,block.bounds,block.tile);
            host.CellRetiredHooks(in cell);
            if(!Valley.Failed(Valley.Sys.Night))try{NightBlockRetired(block);}catch(Exception e){Fault(Valley.Sys.Night,e);}
        }
        void DrawHooks(Camera cam){
            if(host==null)return;
            long t21=Load13.Begin();
            if(!Valley.Failed(Valley.Sys.Night))try{NightDraw(cam);}catch(Exception e){Fault(Valley.Sys.Night,e);}Load13.Next(Load13.DrawNight,ref t21);
            if(!Valley.Failed(Valley.Sys.Kerbside))try{KerbsideDraw(cam);}catch(Exception e){Fault(Valley.Sys.Kerbside,e);}Load13.Next(Load13.DrawKerbside,ref t21);
            if(!Valley.Failed(Valley.Sys.Nature))try{NatureDraw(cam);}catch(Exception e){Fault(Valley.Sys.Nature,e);}Load13.Next(Load13.DrawNature,ref t21);
            if(!Valley.Failed(Valley.Sys.Errands))try{ErrandsDraw(cam);}catch(Exception e){Fault(Valley.Sys.Errands,e);}Load13.Next(Load13.DrawErrands,ref t21);
        }
        readonly List<Block> replay=new List<Block>();
        // Announce every resident cell to the hooks. Returns how many there were.
        internal int ReplayCells(){
            replay.Clear();
            foreach(var entry in active)replay.Add(entry.Value);
            foreach(var block in replay)AttachHooks(block);
            int count=replay.Count;
            replay.Clear();
            return count;
        }

        // ===============================================================
        // Read access. Cells are keyed by WorldData.Cell(mapPoint). Every
        // "into" list is appended to, never cleared, and nothing allocates.
        // ===============================================================
        // True while the cell's block is attached.
        internal bool Resident(Vector2Int cell)=>active.ContainsKey(cell);
        // Paving under a map point from the half-metre walk field: 2 concrete (sidewalk, apron, plaza), 1 asphalt,
        // 0 neither, -1 when the cell is not resident or was never surveyed for sidewalks. Two array reads.
        internal int Paving(Vector2 map){
            if(!active.TryGetValue(WorldData.Cell(map),out var block))return -1;
            var tile=block.tile;
            // Where the public-record pages own the ground they are what is drawn.
            if(tile?.ground!=null&&Groundwork.Owns(tile.ground,map-WorldData.Origin(tile.cell),out int g))
                return tile.ground[g+1]>=128?2:tile.ground[g]>=128?1:0;
            var field=tile?.walkField;
            if(field==null)return -1;
            int x=1+Mathf.FloorToInt((map.x-tile.cell.x*WorldData.Size)*2);
            int y=1+Mathf.FloorToInt((map.y-tile.cell.y*WorldData.Size)*2);
            if((uint)x>=290||(uint)y>=290)return -1;
            int k=4*(290*y+x);
            if(k+3>=field.Length)return -1;
            return field[k+3]>=65?2:field[k+2]>=65?1:0;
        }
        int Roadside(Vector2Int cell,int first,int last,List<Matrix4x4> into){
            if(!active.TryGetValue(cell,out var block)||block.tile?.roadside==null)return 0;
            int count=0;
            foreach(ref readonly var part in block.tile.roadside.AsSpan()){
                if(part.kind<first||part.kind>last)continue;
                into.Add(part.pose);count++;
            }
            return count;
        }
        // Building footprints of a cell in map space: center, half extents, sin/cos of the yaw, optional outline polygon.
        // Null when the cell is not resident. The list belongs to the tile: read only.
        internal List<WorldData.Footprint> Houses(Vector2Int cell)=>active.TryGetValue(cell,out var block)?block.tile?.houses:null;
        // The instanced model batches of a cell: model id -> world poses. In Draw, ids 24..39 are houses (sub-mesh 0 walls,
        // 1 siding, 2 window glass), 40..43 shop fronts, 44..49 parked cars; other ids are trees, fences and street furniture.
        // Read only, and only until the cell retires.
        internal Dictionary<int,List<Matrix4x4>> Elements(Vector2Int cell)=>active.TryGetValue(cell,out var block)?block.elements:null;
        // The raised-sidewalk triangles of a cell: world-space vertices, three per triangle. Null when it has none.
        internal List<Vector3> WalkTriangles(Vector2Int cell)=>active.TryGetValue(cell,out var block)?block.walks:null;
        internal static Material NewLit(Texture texture,float smoothness)=>Lit(texture,smoothness);
        // This frame's frustum planes and a 1023-matrix scratch array, valid inside the Draw hooks.
        internal Plane[] Frustum=>planes;
    }
}
