using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Amherst {
    public sealed partial class Neighborhood {
        // A footprint can extend well outside its owning tile. Use bounds
        // of the actual attached objects, including late-added parked cars.
        static void IndexCollisions(Block b){
            var lo=Vector2.positiveInfinity;var hi=Vector2.negativeInfinity;
            foreach(var h in b.tile.houses){
                float c=Mathf.Abs(h.cos),s=Mathf.Abs(h.sin);
                var r=new Vector2(c*h.half.x+s*h.half.y,s*h.half.x+c*h.half.y);
                lo=Vector2.Min(lo,h.center-r);hi=Vector2.Max(hi,h.center+r);
            }
            b.lower=lo;b.upper=hi;
        }
        static bool ClipsSlab(float p,float d,float r,ref float enter,ref float exit){
            if(Mathf.Abs(d)<.000001f)return Mathf.Abs(p)<=r;
            float a=(-r-p)/d,b=(r-p)/d;
            enter=Mathf.Max(enter,Mathf.Min(a,b));
            exit=Mathf.Min(exit,Mathf.Max(a,b));
            return enter<=exit;
        }
        // The range left after one footprint.
        internal float CameraHit(WorldData.Footprint h,Vector2 pivot,Vector2 back,float range,bool soft=false){
            // On the way up to a room's door the old map's footprint is only on paper: the door itself is the wall (Rooms19).
            if(Rooms19Host.Live!=null&&h.Contains(pivot,.34f,true)&&Rooms19Host.Live.Lens(pivot,back,ref range))return range;
            // A mitered open guard needs no window-trim allowance.
            // Avoid a false hit inside the padded corner by stair 7761.
            float gap=RidgeRail(h)?.195f:.33f;
            var p=pivot-h.center;
            // A traveler may stand closer to a wall than the lens margin. Sighting along that wall
            // must not then read as blocked, so the margin gives way down to what they leave.
            if(soft&&Mathf.Abs(p.x)<h.half.x+h.half.y+1&&Mathf.Abs(p.y)<h.half.x+h.half.y+1)
                while(gap>.09f&&h.Contains(pivot,gap,true))gap-=.06f;
            float a=0,z=range;
            if(!ClipsSlab(p.x*h.cos+p.y*h.sin,back.x*h.cos+back.y*h.sin,h.half.x+gap,ref a,ref z)||
               !ClipsSlab(p.y*h.cos-p.x*h.sin,back.y*h.cos-back.x*h.sin,h.half.y+gap,ref a,ref z))return range;
            if(h.poly.Length!=0){
                // The rotated box can also cover open courtyards.
                // Refine the hit on the original concave polygon.
                while(a<z&&!h.Contains(pivot+back*a,gap,true))a=Mathf.Min(z,a+.12f);
                if(!h.Contains(pivot+back*a,gap,true))return range;
            }
            // A traveler may start against a railing and look away.
            if(a<.001f&&z<.42f)return range;
            float limit=Mathf.Max(.20f,a-.075f);
            // Turning away while standing against a doorway can
            // leave only .24 m behind the traveler. Preserve the
            // lens margin even inside the normal .20 m minimum.
            if(limit<=.20f&&h.Contains(pivot+back*limit,.15f,true))
                limit=.065f;
            return Mathf.Min(range,limit);
        }
        // back is a unit vector from the subject towards the camera.
        // Cast once against each candidate. Include the endpoint and
        // allow space for the lens near plane and projecting window trim.
        internal float CameraRange(Vector2 pivot,Vector2 back,float range,bool overCars=false){
            var end=pivot+back*range;
            var lo=Vector2.Min(pivot,end)-Vector2.one*.48f;
            var hi=Vector2.Max(pivot,end)+Vector2.one*.48f;
            foreach(var b in active.Values){
                if(b.lower.x>hi.x||b.upper.x<lo.x||b.lower.y>hi.y||b.upper.y<lo.y)continue;
                foreach(var h in b.tile.houses){
                    if(!(overCars&&h.low))range=CameraHit(h,pivot,back,range,overCars);
                }
            }
            return range;
        }
    }

    public sealed partial class Homecoming {
        // Solid8 gathers at the walker but spends its physical slots at the car.
        // Keep those slots, their collision layers and the shape's slot index intact.
        internal const int CameraOutdoorMask=1|(1<<Solid8Layer)|Physics.IgnoreRaycastLayer;
        readonly List<Solid8Slot> cameraWalls=new();
        ObjectPool<Solid8Slot> cameraFree;

        static Solid8Slot CameraWallSlot(){
            var slot=new Solid8Slot("Camera wall",2); // Ignore Raycast
            slot.box.excludeLayers=Physics.AllLayers;
            slot.box.layerOverridePriority=int.MaxValue;
            return slot;
        }
        void CameraReleaseWall(Solid8Shape s){
            var slot=s.proxy;
            s.proxy=null;
            slot.shape=null;
            if(!slot.t)return;
            slot.t.gameObject.SetActive(false);
            slot.t.SetParent(solid8Root,false);
            cameraFree.Release(slot);
        }
        // PublicHall cuts a real opening through the uncut driving outline.
        // Leave the crossing to its moving leaves, including when they are open.
        static bool CameraAtOpening(Solid8Shape s){
            var rooms=Rooms19Host.Live;
            if(!rooms||Valley.Failed("rooms19"))return false;
            for(int i=0;i<rooms.Count;i++){
                var site=rooms.Loaded(i);
                if(site?.aperture==null)continue;
                // PublicHall extends the opening one metre behind the facade.
                float half=site.room.doorWidth*.5f;
                if(s.Distance(rooms.Doors(i)[0],out _)<=Mathf.Sqrt(half*half+1))return true;
            }
            return false;
        }
        // After each pool fill, including teleports. Solid8's spatial index includes
        // overhanging walls. The owner is the source block, not the midpoint cell.
        void CameraCoverWalk(){
            bool outside=walking&&!BoltwoodBelow&&!OnThreshold&&rooms19Room==null&&(!Valley.Headless||Valley.Testing);
            if(!outside&&cameraWalls.Count==0)return;
            // Far stroll at a sprint, plus shoulder travel and clearance.
            const float reach=7;
            int count=outside?solid8.Query(player,reach,solid8Found):0,missing=0;
            for(int i=0;i<count;i++){
                var s=solid8Found[i];
                if(s.slot>=0||s.dead||!s.cameraOwner||!s.cameraOwner.activeInHierarchy||
                   s.Distance(player,out _)>reach||CameraAtOpening(s))continue;
                if(s.proxy==null)solid8Found[missing++]=s;
                else s.proxy.seen=solid8.stamp;
            }
            // Reuse departing walls even on a teleport. Physical takeovers already detached theirs.
            foreach(var slot in cameraWalls)
                if(slot.shape!=null&&(count==0||slot.seen!=solid8.stamp))CameraReleaseWall(slot.shape);
            cameraWalls.RemoveAll(slot=>slot.shape==null);
            for(int i=0;i<missing;i++){
                var s=solid8Found[i];
                cameraFree??=new(CameraWallSlot,actionOnDestroy:wall=>{if(wall.t)Destroy(wall.t.gameObject);});
                Solid8Slot slot;
                do slot=cameraFree.Get();while(!slot.t);
                cameraWalls.Add(slot);
                slot.t.SetParent(s.cameraOwner.transform,false);
                Solid8Set(slot,s);
            }
        }
        void CameraClearWalls(){
            foreach(var slot in cameraWalls)if(slot.shape!=null)CameraReleaseWall(slot.shape);
            cameraWalls.Clear();
            cameraFree?.Clear();
        }
    }
}
