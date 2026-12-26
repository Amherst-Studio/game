using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // For the driving checks: what the player's car is touching, by name, and who is after it.
    public sealed partial class Homecoming
    {
        readonly Collider[] held18Found=new Collider[48];
        string Held18(float room=.3f){
            var box=chassis.GetComponent<BoxCollider>();
            var turn=chassis.rotation;
            int n=Physics.OverlapBoxNonAlloc(chassis.position+turn*box.center,box.size*.5f+Vector3.one*room,held18Found,turn,~0,QueryTriggerInteraction.Ignore);
            var text=new System.Text.StringBuilder();
            for(int i=0;i<n;i++){
                var c=held18Found[i];
                if(c.attachedRigidbody==chassis||c.transform.IsChildOf(chassis.transform)||c is MeshCollider)continue;
                var at=c.attachedRigidbody!=null?c.attachedRigidbody.position:c.bounds.center;
                var rel=Quaternion.Inverse(turn)*(at-chassis.position);
                text.Append(text.Length>0?"; ":"").Append(Crash16Name(c)).Append($" [{(c.attachedRigidbody==null?"fixed":c.attachedRigidbody.isKinematic?"kinematic":"loose")}, {rel.x:0.0} right {rel.z:0.0} ahead]");
            }
            int cops=0,loose=0;
            foreach(var cop in street13Cops)if(cop!=null&&cop.on&&(cop.map-player).sqrMagnitude<144)cops++;
            foreach(var s in crash8Cars)if(s!=null&&s.active&&(SolidMap(s.body.position)-player).sqrMagnitude<144)loose++;
            int down=0;string ground="";
            for(int i=0;i<4;i++)if(tires[i].GetGroundHit(out var hit)){down++;if(hit.collider!=null&&!(hit.collider is MeshCollider))ground+=" "+i+" on "+Crash16Name(hit.collider);}
            var up=chassis.rotation*Vector3.up;var v=chassis.linearVelocity;
            return $"wheels down {down}{ground}, upright {up.y:0.00}, {chassis.position.y-data.Height(player):0.00} m over the road, speed {v.magnitude:0.00}, throttle {throttle:0.00}; touching {(text.Length>0?text.ToString():"nothing")} | stars {street13Stars}, police within 12 m {cops}, loose cars {loose}, traffic {traffic.Count}, parked near {parkedNear.Count}";
        }
        // Every fixed thing around a place.
        string Near18(Vector2 at,float room){
            var text=new System.Text.StringBuilder();
            if(solid8!=null){
                var near=new Solid8Shape[64];int n=solid8.Query(at,room,near);
                for(int i=0;i<n;i++){
                    var s=near[i];
                    if(s.dead||(s.c-at).magnitude-s.Reach>room)continue;
                    text.Append(text.Length>0?"; ":"").Append($"{s.source} at {s.c} {(s.circle?"radius "+s.r.ToString("0.00"):$"{s.hx*2:0.0} x {s.hz*2:0.0}")} height {s.y1-s.y0:0.0}{(s.strength>0?" breaks":"")}");
                }
            }
            return text.Length>0?text.ToString():"nothing fixed";
        }
    }
}
