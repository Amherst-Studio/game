using UnityEngine;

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
        // back is a unit vector from the subject towards the camera.
        // Cast once against each candidate. Include the endpoint and
        // allow space for the lens near plane and projecting window trim.
        internal float CameraRange(Vector2 pivot,Vector2 back,float range){
            var end=pivot+back*range;
            var lo=Vector2.Min(pivot,end)-Vector2.one*.48f;
            var hi=Vector2.Max(pivot,end)+Vector2.one*.48f;
            foreach(var b in active.Values){
                if(b.lower.x>hi.x||b.upper.x<lo.x||b.lower.y>hi.y||b.upper.y<lo.y)continue;
                foreach(var h in b.tile.houses){
                    // A mitered open guard needs no window-trim allowance.
                    // Avoid a false hit inside the padded corner by stair 7761.
                    float gap=RidgeRail(h)?.195f:.33f;
                    var p=pivot-h.center;
                    float a=0,z=range;
                    if(!ClipsSlab(p.x*h.cos+p.y*h.sin,back.x*h.cos+back.y*h.sin,h.half.x+gap,ref a,ref z)||
                       !ClipsSlab(p.y*h.cos-p.x*h.sin,back.y*h.cos-back.x*h.sin,h.half.y+gap,ref a,ref z))continue;
                    if(h.poly.Length!=0){
                        // The rotated box can also cover open courtyards.
                        // Refine the hit on the original concave polygon.
                        while(a<z&&!h.Contains(pivot+back*a,gap,true))a=Mathf.Min(z,a+.12f);
                        if(!h.Contains(pivot+back*a,gap,true))continue;
                    }
                    // A traveler may start against a railing and look away.
                    if(a<.001f&&z<.42f)continue;
                    float limit=Mathf.Max(.20f,a-.075f);
                    // Turning away while standing against a doorway can
                    // leave only .24 m behind the traveler. Preserve the
                    // lens margin even inside the normal .20 m minimum.
                    if(limit<=.20f&&h.Contains(pivot+back*limit,.15f,true))
                        limit=.065f;
                    range=Mathf.Min(range,limit);
                }
            }
            return range;
        }
    }
}
