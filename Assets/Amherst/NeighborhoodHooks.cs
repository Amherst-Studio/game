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
        partial void NightBlockAttached(Block block);partial void FolkBlockAttached(Block block);partial void TrafficBlockAttached(Block block);
        partial void KerbsideBlockAttached(Block block);partial void RoadwearBlockAttached(Block block);partial void NatureBlockAttached(Block block);
        partial void ErrandsBlockAttached(Block block);
        // First statement of Retire: the block and its tile rasters are still intact.
        partial void NightBlockRetired(Block block);partial void FolkBlockRetired(Block block);partial void TrafficBlockRetired(Block block);
        partial void KerbsideBlockRetired(Block block);partial void RoadwearBlockRetired(Block block);partial void NatureBlockRetired(Block block);
        partial void ErrandsBlockRetired(Block block);
        // Inside Draw(cam), after the car fleet and tree shadows are submitted and before the instanced element batches.
        // 'planes' holds this camera's frustum; 'buffer' (1023 matrices) is free to use as scratch during the hook.
        partial void NightDraw(Camera cam);partial void FolkDraw(Camera cam);partial void TrafficDraw(Camera cam);
        partial void KerbsideDraw(Camera cam);partial void RoadwearDraw(Camera cam);partial void NatureDraw(Camera cam);
        partial void ErrandsDraw(Camera cam);

        // Set by Homecoming once the Start hooks have run. Null in classic mode: nothing below dispatches then.
        internal Homecoming host;

        static void Fault(int system,Exception e){
            bool first=!Valley.Off(system);
            Valley.Disable(system,e.GetType().Name+": "+e.Message);
            if(first)Debug.LogException(e);
        }
        void AttachHooks(Block block){
            if(host==null||block==null||block.tile==null)return;
            long t13=Load13.Begin();
            if(!Valley.Off(Valley.Sys.Night))try{NightBlockAttached(block);}catch(Exception e){Fault(Valley.Sys.Night,e);}Load13.End(Load13.Night,t13);t13=Load13.Begin();
            if(!Valley.Off(Valley.Sys.Folk))try{FolkBlockAttached(block);}catch(Exception e){Fault(Valley.Sys.Folk,e);}Load13.End(Load13.Folk,t13);t13=Load13.Begin();
            if(!Valley.Off(Valley.Sys.Traffic))try{TrafficBlockAttached(block);}catch(Exception e){Fault(Valley.Sys.Traffic,e);}Load13.End(Load13.Traffic,t13);t13=Load13.Begin();
            if(!Valley.Off(Valley.Sys.Kerbside))try{KerbsideBlockAttached(block);}catch(Exception e){Fault(Valley.Sys.Kerbside,e);}Load13.End(Load13.Kerbside,t13);t13=Load13.Begin();
            if(!Valley.Off(Valley.Sys.Roadwear))try{RoadwearBlockAttached(block);}catch(Exception e){Fault(Valley.Sys.Roadwear,e);}Load13.End(Load13.Roadwear,t13);t13=Load13.Begin();
            if(!Valley.Off(Valley.Sys.Nature))try{NatureBlockAttached(block);}catch(Exception e){Fault(Valley.Sys.Nature,e);}Load13.End(Load13.Nature,t13);t13=Load13.Begin();
            if(!Valley.Off(Valley.Sys.Errands))try{ErrandsBlockAttached(block);}catch(Exception e){Fault(Valley.Sys.Errands,e);}Load13.End(Load13.Errands,t13);t13=Load13.Begin();
            var cell=new Valley.Cell(block.tile.cell,block.bounds,block.tile);
            host.CellAttachedHooks(in cell);Load13.End(Load13.CellHooks,t13);
        }
        void RetireHooks(Vector2Int key){
            if(host==null||!active.TryGetValue(key,out var block)||block.tile==null)return;
            var cell=new Valley.Cell(key,block.bounds,block.tile);
            host.CellRetiredHooks(in cell);
            if(!Valley.Off(Valley.Sys.Night))try{NightBlockRetired(block);}catch(Exception e){Fault(Valley.Sys.Night,e);}
            if(!Valley.Off(Valley.Sys.Folk))try{FolkBlockRetired(block);}catch(Exception e){Fault(Valley.Sys.Folk,e);}
            if(!Valley.Off(Valley.Sys.Traffic))try{TrafficBlockRetired(block);}catch(Exception e){Fault(Valley.Sys.Traffic,e);}
            if(!Valley.Off(Valley.Sys.Kerbside))try{KerbsideBlockRetired(block);}catch(Exception e){Fault(Valley.Sys.Kerbside,e);}
            if(!Valley.Off(Valley.Sys.Roadwear))try{RoadwearBlockRetired(block);}catch(Exception e){Fault(Valley.Sys.Roadwear,e);}
            if(!Valley.Off(Valley.Sys.Nature))try{NatureBlockRetired(block);}catch(Exception e){Fault(Valley.Sys.Nature,e);}
            if(!Valley.Off(Valley.Sys.Errands))try{ErrandsBlockRetired(block);}catch(Exception e){Fault(Valley.Sys.Errands,e);}
        }
        void DrawHooks(Camera cam){
            if(host==null)return;
            long t21=Load13.Begin();
            if(!Valley.Off(Valley.Sys.Night))try{NightDraw(cam);}catch(Exception e){Fault(Valley.Sys.Night,e);}Load13.Next(Load13.DrawNight,ref t21);
            if(!Valley.Off(Valley.Sys.Folk))try{FolkDraw(cam);}catch(Exception e){Fault(Valley.Sys.Folk,e);}Load13.Next(Load13.DrawFolk,ref t21);
            if(!Valley.Off(Valley.Sys.Traffic))try{TrafficDraw(cam);}catch(Exception e){Fault(Valley.Sys.Traffic,e);}Load13.Next(Load13.DrawTraffic,ref t21);
            if(!Valley.Off(Valley.Sys.Kerbside))try{KerbsideDraw(cam);}catch(Exception e){Fault(Valley.Sys.Kerbside,e);}Load13.Next(Load13.DrawKerbside,ref t21);
            if(!Valley.Off(Valley.Sys.Roadwear))try{RoadwearDraw(cam);}catch(Exception e){Fault(Valley.Sys.Roadwear,e);}Load13.Next(Load13.DrawRoadwear,ref t21);
            if(!Valley.Off(Valley.Sys.Nature))try{NatureDraw(cam);}catch(Exception e){Fault(Valley.Sys.Nature,e);}Load13.Next(Load13.DrawNature,ref t21);
            if(!Valley.Off(Valley.Sys.Errands))try{ErrandsDraw(cam);}catch(Exception e){Fault(Valley.Sys.Errands,e);}Load13.Next(Load13.DrawErrands,ref t21);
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
        // Every attached cell. One struct per cell (49 near the player, more at distance).
        internal int ResidentCells(List<Valley.Cell> into){
            int count=0;
            foreach(var entry in active){
                if(entry.Value.tile==null)continue;
                into.Add(new Valley.Cell(entry.Key,entry.Value.bounds,entry.Value.tile));count++;
            }
            return count;
        }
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
        // World poses of the street-lamp lenses in a cell (the luminaire head, about 7 m up). A few to a few dozen per cell.
        internal int LampPoses(Vector2Int cell,List<Matrix4x4> into)=>Roadside(cell,7,7,into);
        // World poses of the utility poles and lamp columns in a cell (pole base on the ground, +Y up).
        internal int PolePoses(Vector2Int cell,List<Matrix4x4> into)=>Roadside(cell,0,2,into);
        int Roadside(Vector2Int cell,int first,int last,List<Matrix4x4> into){
            if(!active.TryGetValue(cell,out var block)||block.tile?.roadside==null)return 0;
            int count=0;
            foreach(ref readonly var part in block.tile.roadside.AsSpan()){
                if(part.kind<first||part.kind>last)continue;
                into.Add(part.pose);count++;
            }
            return count;
        }
        // World poses of the traffic-signal lamp faces in a cell.
        internal int SignalPoses(Vector2Int cell,List<Matrix4x4> into){
            if(!active.TryGetValue(cell,out var block))return 0;
            foreach(var lamp in block.lights)into.Add(lamp.pose);
            return block.lights.Count;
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
        // The shared material of every house window pane and of every street-lamp lens. Changing one changes them all.
        internal Material WindowGlass=>sashGlass;
        internal Material LampLens=>streetLens;
        // A new opaque lit material cloned from the serialized TownSurface material (instanced, double sided).
        // The caller owns it and must Destroy it.
        internal static Material NewLit(Texture texture,float smoothness)=>Lit(texture,smoothness);
        // This frame's frustum planes and a 1023-matrix scratch array, valid inside the Draw hooks.
        internal Plane[] Frustum=>planes;
        internal Matrix4x4[] Scratch=>buffer;
        // The moving cars as they are drawn this frame (type, paint, pose, braking, wheel travel). Read only.
        internal IReadOnlyList<PassingCar> Passing=>passing;
    }
}
