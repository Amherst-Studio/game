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
            // What the loose cars round it are up against in their turn.
            foreach(var s in crash8Cars){
                if(s==null||!s.active||(SolidMap(s.body.position)-player).sqrMagnitude>64)continue;
                int m=Physics.OverlapBoxNonAlloc(s.body.position+s.body.rotation*s.box.center,s.box.size*.5f+Vector3.one*room,held18Found,s.body.rotation,~0,QueryTriggerInteraction.Ignore);
                text.Append($" {{{s.go.name}, car {s.uid}, damage {s.damage:0.0}, still {s.still:0.0} s, wait {s.wait:0.0}{(s.wreck?", wreck":"")}, against");
                for(int i=0;i<m;i++){
                    var c=held18Found[i];
                    if(c.attachedRigidbody==s.body||c.transform.IsChildOf(chassis.transform)||c is MeshCollider)continue;
                    text.Append(" "+Crash16Name(c));
                    for(int k=0;k<SolidCount;k++)if(solids[k]!=null&&solids[k].car!=null&&c.transform.IsChildOf(solids[k].go.transform)){
                        var o=solids[k].car;text.Append($"(car {o.uid} speed {o.speed:0.0} stuck {o.stuck:0} s braking {o.braking})");}
                }
                text.Append('}');
            }
            // Ground and other meshes that the body itself (not a wheel) is resting on or pressed into.
            int g=Physics.OverlapBoxNonAlloc(chassis.position+turn*box.center,box.size*.5f+Vector3.one*.02f,held18Found,turn,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<g;i++)if(held18Found[i] is MeshCollider mesh&&!mesh.transform.IsChildOf(chassis.transform))text.Append($" <body on {mesh.name}>");
            for(int i=0;i<4;i++){ref var w=ref drive10Wheels[i];text.Append($" ({i}: {w.surface}, load {w.load:0}, drive {w.drive:0}, push {w.fx:0}, side {w.fy:0}, rim {w.omega*tires[i].radius:0.0} m/s, slope {w.normal.y:0.00})");}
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
