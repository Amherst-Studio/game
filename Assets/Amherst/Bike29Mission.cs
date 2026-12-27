using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        void Bike29Spawn(Missions13Actor a)
        {
            Bike29Actor = a.id;
            if (Bike29Riding) {
                if ((a.at-Bike29At).sqrMagnitude<12*12) { a.at=Bike29At; a.facing=Bike29Bearing; return; }
                Bike29Leave();
            }
            if ((a.at-Bike29Home).sqrMagnitude<1) a.facing = Bike29StartYaw;
            Bike29Park(a.at,a.facing);
        }

        void Bike29Retry(int actor, Vector2 at, float bearing)
        {
            var a = missions13Actors[actor];
            a.at = a.target = at;
            a.facing = bearing;
            if (coop16ServerOn || Bike29Local==null) return;
            try {
                // Stream the checkpoint without moving the parked car under the rider.
                if (Bike29Riding) Bike29Leave();
                if (!walking) Missions13StepOut();
                town.Stream(at,true);
                floor = data.spans.At(at);
                Bike29Park(at,bearing);
                Bike29Actor = actor;
                Bike29Mount();
            } catch (System.Exception e) { Bike29Fault(e); }
        }

        // The shared loan byte only identifies actors while a mission is live.
        // In free roam a visible rider still takes the cycle away from its stand.
        bool Bike29Elsewhere()
        {
            if (!coop16On) return false;
            for (int i=0; i<coop16Guests.Length; i++) {
                var peer=coop16Guests[i];
                if (i==Coop16Me || peer==null || !peer.here || !peer.heard || !Bike29Peer(peer)) continue;
                if (Bike29Actor>=0 && peer.loan!=Bike29Actor) continue;
                if (Bike29Riding && i>Coop16Me) continue;
                if (Bike29Riding) {
                    Bike29Leave();
                    player=lastPose=Bike29At;
                }
                Bike29Park(peer.map,peer.heading);
                return true;
            }
            return false;
        }

        static bool Bike29Peer(Coop16Guest g) => (g.flags&F16Triumph)!=0 && g.type==Bike29Type;

        void Bike29ShowPeer(Coop16Guest g, bool near, Quaternion turn, float dt)
        {
            if (g.Bike29Failed) return;
            try {
                if (!near || !Bike29Prefab || !Bike29Peer(g)) {
                    g.Bike29Rang=false;
                    if (g.Bike29Cycle!=null && g.Bike29Cycle.Bike29Root.gameObject.activeSelf)
                        g.Bike29Cycle.Bike29Root.gameObject.SetActive(false);
                    return;
                }
                var cycle = g.Bike29Cycle ??= new Bike29Model(Bike29Prefab,coop16Root);
                if (!cycle.Bike29Root.gameObject.activeSelf) cycle.Bike29Root.gameObject.SetActive(true);
                bool bell=(g.flags&F16Horn)!=0;
                if (bell && !g.Bike29Rang) townAudio?.Bike29Sound(g.at+Vector3.up,true);
                g.Bike29Rang=bell;
                cycle.Bike29Root.SetPositionAndRotation(g.at,turn);
                g.Bike29Spin = (g.Bike29Spin+g.speed*dt/.348f*Mathf.Rad2Deg)%360;
                cycle.Bike29Pose(g.steer,g.Bike29Spin,g.Bike29Spin,g.stride*360,false);
                if (g.rig!=null && g.rig.body.gameObject.activeSelf) {
                    g.rig.body.SetPositionAndRotation(g.at,turn);
                    cycle.Bike29Seat(g.rig,g.pace<.01f && Mathf.Abs(g.speed)<.5f,g.run);
                }
            } catch (System.Exception e) {
                g.Bike29Failed=true;
                if (g.Bike29Cycle?.Bike29Root) Destroy(g.Bike29Cycle.Bike29Root.gameObject);
                Debug.LogWarning("AMHERST remote bicycle disabled "+e.Message);
            }
        }
    }
}
