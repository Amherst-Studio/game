using System;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // The survey stops at the wash walls and misses the two west-facing
        // driveways. Stamp both half-metre maps, including the survey gutter.
        static void WashApron(WorldData.Tile tile){
            var origin=WorldData.Origin(tile.cell);
            foreach(var bay in MechanicBay.All){
                bay.AddAnnex(tile);
                float front=bay.approach+1,back=bay.depth+.5f;
                Pad(bay.At(0,(back-front)*.5f),bay.Right,4.31f,(back+front)*.5f);
            }
            Pad(new Vector2(-1660.97f,2645.77f),new Vector2(.8431f,-.5378f),6.65f,14.3f);
            Pad(new Vector2(-4126,-2137),Vector2.right,12,11);
            Pad(new Vector2(-5745,2959),Vector2.right,15,13);

            void Pad(Vector2 center,Vector2 right,float halfWidth,float halfDepth){
                var uv=(center-origin)*2;
                int r=Mathf.CeilToInt(2*(halfWidth+halfDepth))+1;
                int cx=Mathf.RoundToInt(uv.x),cy=Mathf.RoundToInt(uv.y);
                const int size=WorldData.Pixels;
                if(cx+r< -1||cy+r< -1||cx-r>size||cy-r>size)return;
                int xEnd=Math.Min(cx+r,size),yEnd=Math.Min(cy+r,size);
                for(int y=Math.Max(-1,cy-r);y<=yEnd;y++)for(int x=Math.Max(-1,cx-r);x<=xEnd;x++){
                    float east=(x+.5f-uv.x)*.5f,south=(y+.5f-uv.y)*.5f;
                    float across=right.x*east+right.y*south;
                    float along=right.x*south-right.y*east;
                    if(Mathf.Abs(across)>halfWidth||Mathf.Abs(along)>halfDepth)continue;
                    if(tile.ground!=null){
                        int q=((y+1)*Aprons.Side+x+1)*4;
                        tile.ground[q]=208;tile.ground[q+1]=tile.ground[q+2]=0;tile.ground[q+3]=255;
                    }
                    if(tile.pixels==null||(uint)x>=size||(uint)y>=size)continue;
                    int i=(y*size+x)*4;
                    tile.pixels[i]=76;tile.pixels[i+1]=77;tile.pixels[i+2]=78;
                }
            }
        }

        internal bool InServiceYard(Vector2 p){
            foreach(var bay in MechanicBay.All){
                if((bay.Door-p).sqrMagnitude>18*18)continue;
                var q=bay.Local(p);
                if(Mathf.Abs(q.x)<5.5f&&q.y> -bay.approach-2&&q.y<bay.depth+2)return true;
            }
            var sites=fabric?.garages;
            if(sites==null||!sites.touch.TryGetValue(WorldData.Cell(p),out var list))return false;
            foreach(int index in list)
                if(sites.buildings[index].Holds(p,3))return true;
            return false;
        }
    }

    // The small FAB1 file uses the same survey and cell layout as the main map.
    // Match the entire outline so two neighbours in the same cell cannot be swapped.
    sealed partial class FabricData
    {
        internal FabricData garages;
        internal readonly int garagePaint;

        static bool GarageRing(Vector2[] a,Vector2[] b){
            if(a.Length!=b.Length)return false;
            for(int i=0;i<a.Length;i++)if((a[i]-b[i]).sqrMagnitude>.0001f)return false;
            return true;
        }

        void AddGarages(string file){
            if(!File.Exists(file))return;
            var layer=new FabricData(file,palette.Length);
            if(layer.slots.Length!=slots.Length||palette.Length+layer.palette.Length>32768)
                throw new InvalidDataException("Incompatible garage palette or slots");
            for(int i=0;i<slots.Length;i++)
                if(slots[i]!=layer.slots[i]||periods[i]!=layer.periods[i])
                    throw new InvalidDataException("Incompatible garage wall materials");
            var originals=new FabricBuilding[layer.buildings.Length];
            for(int i=0;i<originals.Length;i++){
                var site=layer.buildings[i];
                if(cells.TryGetValue(site.cell,out var cell)){
                    for(int k=cell.first;k<cell.first+cell.count;k++){
                        var b=buildings[k];
                        if(!b.left&&GarageRing(b.ring,site.ring)){
                            originals[i]=b;break;
                        }
                    }
                }
                if(originals[i]==null){
                    Debug.LogError("AMHERST garage survey mismatch at "+site.lo+"; keeping original buildings");
                    return;
                }
            }
            int start=palette.Length;
            Array.Resize(ref palette,start+layer.palette.Length);
            layer.palette.CopyTo(palette,start);
            for(int i=0;i<originals.Length;i++){
                originals[i].garage=true;
                var site=layer.buildings[i];
                originals[i].solids=MechanicBay.Open(site)??site.solids;
            }
            garages=layer;
            Debug.Log("AMHERST garage map: "+originals.Length+" buildings in "+layer.cells.Count+" cells");
        }
    }

    sealed partial class FabricReader
    {
        FabricReader garageReader;

        // Only garage cells need a second page. Merge before wall grouping and
        // mesh upload. Keep the main page's props, lighting and streaming budget.
        void AddGaragePage(FabricBuilt built,Vector2Int key,bool near){
            var layer=set.garages;
            if(layer==null||!layer.cells.ContainsKey(key))return;
            garageReader??=new FabricReader(layer,data);
            using var extra=garageReader.Read(key,near);
            int first=built.vertexCount;
            var vertices=new NativeArray<FabricVertex>(first+extra.vertexCount,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            NativeArray<FabricVertex>.Copy(built.vertices,vertices,first);
            NativeArray<FabricVertex>.Copy(extra.vertices,0,vertices,first,extra.vertexCount);
            built.vertices.Dispose();built.vertices=vertices;built.vertexCount=vertices.Length;
            var indices=new NativeArray<uint>(built.indexCount+extra.indexCount,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            NativeArray<uint>.Copy(built.indices,indices,built.indexCount);
            for(int i=0;i<extra.indexCount;i++)indices[built.indexCount+i]=(uint)first+extra.indices[i];
            built.indices.Dispose();built.indices=indices;built.indexCount=indices.Length;
            int n=built.slots.Length;
            Array.Resize(ref built.slots,n+extra.slots.Length);
            Array.Resize(ref built.counts,n+extra.counts.Length);
            extra.slots.CopyTo(built.slots,n);
            extra.counts.CopyTo(built.counts,n);
        }
    }
}
