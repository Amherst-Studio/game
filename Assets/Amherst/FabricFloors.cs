using System.Collections.Generic;
using UnityEngine;

// What a person can stand on around the record-built houses. Porch floors, decks and platforms are drawn into
// the shells, and steps are kit pieces; neither is in the footprints or the surveyed walks, so without this the
// traveler wades through a porch at ground height. -noporchfloors switches it off.
namespace Amherst {
    sealed partial class FabricBuilt { internal readonly List<Vector3> floors=new List<Vector3>(); }
    sealed partial class FabricReader {
        // Level, upward faces of timber or stone between ankle and chest height. World space, three per face.
        static void NoteFloor(FabricBuilt built,Vector2Int cell,float ground,FabricVertex a,FabricVertex b,FabricVertex c){
            Vector3 p=a.position,q=b.position,r=c.position;
            if((sbyte)(a.normal>>8)<100||Mathf.Abs(p.y-q.y)>.01f||Mathf.Abs(p.y-r.y)>.01f)return;
            float height=p.y-ground;
            if(height<.12f||height>2.2f||Vector3.Cross(q-p,r-p).sqrMagnitude<.0016f)return;
            var origin=new Vector3(cell.x*144+72,0,-(cell.y*144+72));
            built.floors.Add(p+origin);built.floors.Add(q+origin);built.floors.Add(r+origin);
        }
    }
    public sealed partial class Neighborhood {
        // Steps become a ramp from the ground to their top tread. Worker results, finished on the main thread.
        Vector3[] FabricFloors(FabricBuilt built){
            if(built.groups!=null)foreach(var group in built.groups){
                var kit=fabric.kits[group.kit];
                if(!kit.name.StartsWith("steps_",System.StringComparison.Ordinal))continue;
                var shape=kit.lods[0].position;
                Vector3 lo=Vector3.positiveInfinity,hi=Vector3.negativeInfinity;
                foreach(var v in shape){lo=Vector3.Min(lo,v);hi=Vector3.Max(hi,v);}
                // One level slab per tread, climbing toward +z. Treads are .18 m high (.165 on the wide
                // flight, whose cheek walls stand higher than any of them).
                bool wide=kit.name.StartsWith("steps_wide",System.StringComparison.Ordinal);
                int treads=kit.name[kit.name.Length-1]-'0';
                if(treads<1||treads>8)continue;
                float riser=wide?.165f:.18f,deep=(hi.z-lo.z)/treads;
                foreach(var m in group.poses)for(int i=0;i<treads;i++){
                    float y=riser*(i+1),near=lo.z+deep*i,far=near+deep;
                    var a=m.MultiplyPoint3x4(new Vector3(lo.x,y,near));var b=m.MultiplyPoint3x4(new Vector3(hi.x,y,near));
                    var c=m.MultiplyPoint3x4(new Vector3(hi.x,y,far));var d=m.MultiplyPoint3x4(new Vector3(lo.x,y,far));
                    built.floors.Add(a);built.floors.Add(b);built.floors.Add(c);
                    built.floors.Add(a);built.floors.Add(c);built.floors.Add(d);
                }
            }
            return built.floors.ToArray();
        }
        static readonly bool noPorchFloors=Valley.Off("porchfloors"),noFloorProps=Valley.Off("porchprops");
        // Whether the floors of a cell are known, or never will be. Yard props wait for this.
        internal bool FabricFloorsReady(Vector2Int cell)=>fabric==null||noFloorProps||!fabric.cells.ContainsKey(cell)||
            fabricLive.TryGetValue(cell,out var live)&&live.floors!=null;
        // The highest record floor under a point, or the surface passed in.
        internal float FabricFloor(Vector2 p,float top){
            top=Campus10.Floor(Data,p,top);
            if(fabric==null||noPorchFloors)return top;
            if(Move10PorchFloors(p,ref top))return top;
            var home=WorldData.Cell(p);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                if(!fabricLive.TryGetValue(home+new Vector2Int(i,j),out var live)||live.floors==null)continue;
                var box=live.bounds;
                if(p.x<box.min.x-2||p.x>box.max.x+2||-p.y<box.min.z-2||-p.y>box.max.z+2)continue;
                var f=live.floors;
                for(int k=0;k<f.Length;k+=3){
                    var a=f[k];
                    float dx=p.x-a.x,dz=-p.y-a.z;
                    if(Mathf.Abs(dx)>14||Mathf.Abs(dz)>14)continue;
                    var b=f[k+1]-a;var c=f[k+2]-a;
                    float det=b.x*c.z-b.z*c.x;
                    if(Mathf.Abs(det)<1e-6f)continue;
                    // Also .2 m to each side: decks stop a little short of the wall a walker can reach.
                    for(int n=0;n<5;n++){
                        float x=n==1?dx+.2f:n==2?dx-.2f:dx,z=n==3?dz+.2f:n==4?dz-.2f:dz;
                        float u=(x*c.z-z*c.x)/det,v=(z*b.x-x*b.z)/det;
                        if(u>=-.001f&&v>=-.001f&&u+v<=1.001f){top=Mathf.Max(top,a.y+u*b.y+v*c.y);break;}
                    }
                }
            }
            return top;
        }
    }
}
