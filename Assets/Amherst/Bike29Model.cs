using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Same bind pose locally and for a guest. Only resolve the hierarchy at creation.
        sealed class Bike29Model
        {
            internal readonly Transform Bike29Root, Bike29Fork, Bike29Front, Bike29Rear,
                Bike29Crank, Bike29Left, Bike29Right, Bike29Stand;

            internal Bike29Model(GameObject prefab, Transform parent)
            {
                Bike29Root = Instantiate(prefab, parent, false).transform;
                Blur129.Track(Bike29Root);
                var frame = Bike29Root.Find("frame");
                Bike29Fork = frame.Find("fork");
                Bike29Front = frame.Find("fork/wheel_front");
                Bike29Rear = frame.Find("wheel_rear");
                Bike29Crank = frame.Find("crank");
                Bike29Left = frame.Find("crank/pedal_l");
                Bike29Right = frame.Find("crank/pedal_r");
                Bike29Stand = frame.Find("stand");
            }

            internal void Bike29Pose(float steer, float front, float rear, float phase, bool parked)
            {
                Bike29Fork.localRotation = Quaternion.AngleAxis(steer, new Vector3(0,.93667f,-.35021f));
                Bike29Front.localRotation = Quaternion.AngleAxis(front, Vector3.right);
                Bike29Rear.localRotation = Quaternion.AngleAxis(rear, Vector3.right);
                Bike29Crank.localRotation = Quaternion.AngleAxis(phase, Vector3.right);
                Bike29Left.localRotation = Bike29Right.localRotation = Quaternion.Inverse(Bike29Crank.localRotation);
                Bike29Stand.localRotation = Quaternion.AngleAxis(parked ? 0 : 78, Vector3.right);
            }

            internal void Bike29Seat(CastRig rig, bool foot, float effort)
            {
                var turn = Bike29Root.rotation;
                Vector3 up = turn * Vector3.up, ahead = turn * Vector3.forward;
                rig.seat.Apply(0);
                float lift = foot ? -.045f : .055f * effort;
                rig.pelvis.position = Bike29Root.TransformPoint(0,1.01f + lift,-.34f + effort*.065f);
                var chest = rig.head.position - rig.pelvis.position;
                rig.spine.rotation = Quaternion.FromToRotation(chest, up + ahead*(.36f+.25f*effort)) * rig.spine.rotation;
                Bike29Reach(rig.left, Bike29Left, foot);
                Bike29Reach(rig.right, Bike29Right, false);
            }

            void Bike29Reach(BodySide limb, Transform pedal, bool down)
            {
                float s = limb.sign;
                var right = Bike29Root.right*s;
                // Targets measured relative to the head tube and each pedal spindle.
                var grip = Bike29Fork.TransformPoint(.281f*s,.3281f,-.1806f);
                var ankle = down ? Bike29Root.TransformPoint(-.205f,.11f,-.22f) :
                    pedal.TransformPoint(.054f*s,.106f,-.085f);
                TriumphLimb(limb.upper,limb.lower,limb.wrist,grip-Bike29Fork.forward*.045f+Bike29Fork.up*.024f,
                    -Bike29Root.up+right*.62f-Bike29Root.forward*.3f);
                TriumphLimb(limb.thigh,limb.knee,limb.ankle,ankle,Bike29Root.forward+right*.19f);
                limb.ankle.rotation = Bike29Root.rotation*limb.restFoot;
            }
        }

        void Bike29Draw()
        {
            if (!Bike29Riding) return;
            try {
                var b = Bike29Core;
                var t = Bike29Local.Bike29Root;
                Bike29Local.Bike29Pose(b.Steer*Mathf.Rad2Deg, Bike29FrontAngle, Bike29RearAngle, b.Crank*Mathf.Rad2Deg, false);
                walker.SetPositionAndRotation(t.position,t.rotation);
                walker.gameObject.SetActive(!onFootView);
                if (!onFootView && activePerson != null) {
                    activePerson.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                    Bike29Local.Bike29Seat(activePerson, b.Foot, Bike29Effort);
                }
                var forward = Quaternion.Euler(0,(b.Heading+gaze)*Mathf.Rad2Deg,0)*Vector3.forward;
                if (onFootView) {
                    var eye = t.TransformPoint(0,1.61f,-.11f);
                    HoldCamera(eye, eye + forward*8 + Vector3.up*(b.Pitch*8-.65f+pitch*1.25f), 72);
                } else {
                    var back = WorldData.Direction(b.Heading+gaze);
                    float range = 3.55f;
                    for (float d=.8f; d<range; d+=.35f)
                        if (town.InBuilding(player-back*d)) { range = d-.3f; break; }
                    var eye = t.position - forward*range + Vector3.up*(1.72f+pitch);
                    eye.y = Mathf.Max(eye.y, data.Height(player-back*range)+.65f);
                    HoldCamera(eye,t.position+forward*1.4f+Vector3.up*.93f,60);
                }
            } catch (System.Exception e) { Bike29Fault(e); }
        }
    }
}
