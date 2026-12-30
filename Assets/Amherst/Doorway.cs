using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // The opening's origin is the sill midpoint, local +Z is into the room.
    // Feed all nearby people to Sense, including people waiting at the door.
    // Walkers without rigidbodies use the same moving leaves for clearance.
    internal sealed class Doorway : MonoBehaviour
    {
        const float Skin = .028f;
        const float SlideSpeed = 1.85f;
        const float HandleY = 1.04f, HandleFace = .094f, Reach = .59f;
        const float ApproachDot = .55f;
        static readonly List<Doorway> swinging = new List<Doorway>();
        sealed class Leaf
        {
            internal Rigidbody body;
            internal HingeJoint hinge;
            internal int side;
            internal Vector3 closed;
        }

        Leaf[] leaves;
        Material metal, brass, glass;
        float half, span, pushSide, demandUntil = -1, occupiedUntil = -1;
        bool automatic, rang;
        internal bool Locked { get; set; }
        internal bool IsOpen => CanPass(transform.position, .24f);

        internal static Doorway Create(Transform parent, Vector3 worldBottomCenter,
            Vector3 worldForwardIntoRoom, float width, float height, bool sliding)
        {
            var go = new GameObject(sliding ? "Sliding entrance" : "Swing entrance");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(worldBottomCenter,
                Quaternion.LookRotation(Vector3.ProjectOnPlane(worldForwardIntoRoom, Vector3.up)));
            var door = go.AddComponent<Doorway>();
            door.automatic = sliding;
            door.half = width * .5f;
            door.leaves = new Leaf[sliding || width >= 1.55f ? 2 : 1];
            door.span = width / door.leaves.Length;
            door.metal = Finish("Solid", new Color(.235f,.25f,.255f), .75f, .63f);
            door.brass = Finish("Solid", new Color(.79f,.61f,.36f), .85f, .7f);
            door.glass = Finish("Clear", new Color(.68f,.82f,.86f,.13f), 0, .95f);
            for (int i = 0; i < door.leaves.Length; i++)
                door.leaves[i] = door.MakeLeaf(i == 0 ? -1 : 1, height);
            if (!sliding) swinging.Add(door);
            return door;
        }

        static Material Finish(string name, Color color, float metallic, float gloss)
        {
            var material = new Material(Resources.Load<Material>("Rooms19/" + name));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", gloss);
            return material;
        }

        void OnDestroy()
        {
            swinging.Remove(this);
            Destroy(metal);
            Destroy(brass);
            Destroy(glass);
        }

        Leaf MakeLeaf(int side, float height)
        {
            var go = new GameObject(side < 0 ? "Left leaf" : "Right leaf");
            var t = go.transform;
            t.SetParent(transform, false);
            t.localPosition = new Vector3(side * (half - span * .5f), height * .5f, 0);
            float w = span - .012f, h = height - .032f;
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(w, h, Skin * 2);
            // The driving collision pool fills the entire footprint, including the sill.
            box.excludeLayers = 1 << 10;
            var body = go.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = automatic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.mass = 24 * span;
            var leaf = new Leaf { body = body, side = side, closed = t.position };
            if (!automatic)
            {
                body.maxAngularVelocity = 3.9f;
                var hinge = leaf.hinge = go.AddComponent<HingeJoint>();
                hinge.axis = Vector3.up;
                hinge.anchor = new Vector3(side * span * .5f, 0, 0);
                hinge.limits = Swing;
                hinge.useLimits = true;
                hinge.useAcceleration = true;
                hinge.spring = Closer;
                hinge.useSpring = true;
            }

            void Trim(string name, Material finish, float x, float y, float z, float dx, float dy, float dz)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name = name;
                var collider = part.GetComponent<BoxCollider>();
                collider.enabled = false;
                Destroy(collider);
                part.transform.SetParent(t, false);
                part.transform.localPosition = new Vector3(x,y,z);
                part.transform.localScale = new Vector3(dx,dy,dz);
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = finish;
                if (finish == glass) renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            Trim("Safety glass", glass, 0, .047f, 0, w-.098f, h-.21f, .012f);
            Trim("Head", metal, 0, h*.5f-.03f, 0, w, .06f, .048f);
            Trim("Kick plate", metal, 0, .075f-h*.5f, 0, w, .15f, .048f);
            for (int face = -1; face <= 1; face += 2)
            {
                Trim("Stile", metal, face*(w*.5f-.025f), .045f, 0, .05f, h-.21f, .048f);
                if (automatic)
                    Trim("Safety band", metal, 0, 1.08f-height*.5f, face*.007f, w-.1f, .04f, .001f);
                else
                {
                    float y = HandleY-height*.5f;
                    Trim("Push bar", brass, 0, y, face*.078f, w-.12f, .039f, .032f);
                    for (int end = -1; end <= 1; end += 2)
                        Trim("Bracket", brass, end*(w*.5f-.085f), y, face*.035f, .04f,.039f,.062f);
                }
            }
            return leaf;
        }

        internal void Sense(Vector3 worldFeet, Vector3 worldVelocity, float radius)
        {
            var local = transform.InverseTransformPoint(worldFeet);
            if (Mathf.Abs(local.y) > .85f || Mathf.Abs(local.x) > half + radius) return;
            float depth = Mathf.Abs(local.z);
            float now = Time.time;
            // Hold a moving leaf clear even when a person stops, or the shop closes.
            if (depth < (automatic ? .4f : span) + radius) occupiedUntil = now + .35f;
            if (Locked) return;
            if (automatic)
            {
                if (depth < 2.45f + radius) demandUntil = now + .95f;
                return;
            }
            float approach = Vector3.Dot(transform.forward, worldVelocity);
            worldVelocity.y = 0;
            if (depth > radius + Reach || Mathf.Abs(local.x) > half ||
                Mathf.Abs(approach) < .05f || local.z * approach > 0 ||
                approach * approach < ApproachDot * ApproachDot * worldVelocity.sqrMagnitude) return;
            // Do not reverse a moving door when someone follows from the other side.
            if (pushSide == 0) pushSide = Mathf.Sign(approach);
            demandUntil = now + .5f;
        }

        // Sample the rendered leaf in the animation frame, not the next physics
        // pose. The palm follows the nearer face until the bar swings out of reach.
        internal static bool TryGrip(Vector3 actor, Vector3 forward, out Vector3 contact, out Vector3 normal)
        {
            contact = normal = default;
            forward.y = 0;
            forward.Normalize();
            float best = (Reach + .18f) * (Reach + .18f);
            bool found = false;
            foreach (var door in swinging)
            {
                if (!door || !door.isActiveAndEnabled || door.Locked || Time.time >= door.demandUntil) continue;
                var sill = door.transform;
                var p = sill.InverseTransformPoint(actor);
                if (Mathf.Abs(p.x) > door.half || Mathf.Abs(p.y) > .42f || Mathf.Abs(p.z) > 1.1f) continue;
                float approach = Vector3.Dot(sill.forward, forward);
                if (Mathf.Abs(approach) < ApproachDot || p.z * approach > .01f) continue;
                foreach (var leaf in door.leaves)
                {
                    var t = leaf.body.transform;
                    var side = t.forward * Mathf.Sign(Vector3.Dot(actor - t.position, t.forward));
                    if (Vector3.Dot(side, forward) > -.3f) continue;
                    float end = door.span * .5f - .066f;
                    float along = Mathf.Clamp(Vector3.Dot(actor - t.position, t.right), -end, end);
                    var point = t.position + t.right * along + side * HandleFace;
                    point.y = sill.position.y + HandleY;
                    var delta = point - (actor + Vector3.up * HandleY);
                    if (delta.sqrMagnitude >= best || Vector3.Dot(delta, forward) <= 0) continue;
                    best = delta.sqrMagnitude;
                    contact = point;
                    normal = side;
                    found = true;
                }
            }
            return found;
        }

        // Check the whole projected leaf, not just its pivot or requested position.
        // Use this within the threshold. Away from the sill normal wall tests apply.
        internal bool CanPass(Vector3 worldFeet, float radius)
        {
            if (Locked || !isActiveAndEnabled) return false;
            float x = Vector3.Dot(transform.right, worldFeet - transform.position);
            if (Mathf.Abs(x) + radius > half) return false;
            foreach (var leaf in leaves)
            {
                var t = leaf.body.transform;
                float center = Vector3.Dot(transform.right, t.position - transform.position);
                float reach = Mathf.Abs(Vector3.Dot(transform.right, t.right)) * (span * .5f)
                    + Mathf.Abs(Vector3.Dot(transform.right, t.forward)) * (automatic ? Skin : .095f);
                if ((center - x) * leaf.side < reach + radius) return false;
            }
            return true;
        }

        static JointSpring Closer => new JointSpring { spring = 17, damper = 8 };
        static JointLimits Swing => new JointLimits { min = -90, max = 90, contactDistance = 1 };
        void FixedUpdate()
        {
            float now = Time.fixedTime;
            bool demanded = !Locked && now < demandUntil;
            bool held = now < occupiedUntil;
            bool closed = true;
            foreach (var leaf in leaves)
            {
                var body = leaf.body;
                if (automatic)
                {
                    bool retracted = (body.position - leaf.closed).sqrMagnitude > .0001f;
                    closed &= !retracted;
                    bool slide = demanded || held && retracted;
                    var goal = slide ? leaf.closed + transform.right * (span * leaf.side) : leaf.closed;
                    if (body.position != goal)
                        body.MovePosition(Vector3.MoveTowards(body.position, goal, SlideSpeed * Time.fixedDeltaTime));
                    continue;
                }
                var joint = leaf.hinge;
                float angle = Mathf.Abs(joint.angle);
                closed &= angle < 2;
                // Latch only at rest. Closing time cannot snap a leaf shut on a customer.
                bool latched = joint.limits.max < 1;
                bool latch = Locked && (latched || !held && angle < .5f);
                if (latch != latched)
                    joint.limits = latch ? new JointLimits { min = -.5f, max = .5f } : Swing;
                // A tangential push at the free edge, then let the joint's damped
                // return spring close the leaf once everyone clears the sweep.
                bool push = pushSide != 0 && (demanded || held && angle >= 2);
                var spring = push ? new JointSpring { damper = 1 } : Closer;
                if (joint.spring.spring != spring.spring)
                {
                    joint.spring = spring;
                    body.WakeUp();
                }
                if (push && angle < 89)
                {
                    Vector3 edge = body.position - body.rotation * Vector3.right * (leaf.side * span * .5f);
                    body.AddForceAtPosition(body.rotation * Vector3.forward * (pushSide * body.mass * span * 9), edge);
                }
            }
            if (closed && !demanded) { pushSide = 0; rang = false; }
            if (!rang && IsOpen)
            {
                rang = true;
                Homecoming.Fx76("shop", transform.position + Vector3.up, .65f);
            }
        }
    }
}
