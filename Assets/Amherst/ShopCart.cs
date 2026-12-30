using UnityEngine;
using Paint = Amherst.KerbsideKit.Paint;
using Builder = Amherst.KerbsideKit.Builder;

namespace Amherst
{
    // One cart per streamed store. Its rigidbody moves on the same horizontal floor
    // as the pedestrians. The room's drawn mesh has no physical shelf colliders.
    internal sealed class ShopCart : MonoBehaviour
    {
        const int CartLayer = 29; // Collider children only. Ignore outdoor footprint proxies.
        const float Radius = .063f, Handle = .515f, Reach = .98f;
        Rooms19Live live;
        Rigidbody body;
        Texture2D ownAtlas;
        readonly Transform[] forks = new Transform[4], tires = new Transform[4];
        readonly Transform[] guests = new Transform[8];
        static ShopCart held;
        internal static bool Pushing => held != null;
        public bool Busy => held == this;
        public string Prompt => Busy ? "Let go of cart" : "Push cart";

        public static ShopCart Create(Rooms19Live room)
        {
            if (room == null || !room.ready || !room.root) return null;
            var existing = room.root.GetComponentInChildren<ShopCart>(true);
            if (existing) return existing;
            if (!Park(room.room, out Vector2 p))
            {
                Debug.LogWarning("AMHERST cart has no safe starting bay in " + room.room.name);
                return null;
            }
            var go = new GameObject("Shopping cart");
            go.transform.SetParent(room.root, false);
            go.transform.localPosition = new Vector3(p.x, 0, p.y);
            var cart = go.AddComponent<ShopCart>();
            cart.live = room;
            cart.Build();
            return cart;
        }

        // Keep the centre of the entrance clear. Check the whole handle approach
        // as well as the basket footprint against the furnished, inset walk area.
        static bool Park(Rooms19Room room, out Vector2 at)
        {
            for (int i = 0; i < 10; i++)
            for (int side = 1; side >= -1; side -= 2)
            {
                at = new Vector2(side * 2.3f, 3 + i * .75f);
                bool free = true;
                for (int j = -5; j <= 2 && free; j++)
                for (int k = -1; k <= 1; k++)
                    if (!room.Walkable(at.x + k * .26f, at.y + j * .25f)) { free = false; break; }
                foreach (var s in room.spots)
                    if (Mathf.Abs(s.x-at.x) < .7f && Mathf.Abs(s.y-at.y+.35f) < 1.35f) free = false;
                if (free) return true;
            }
            at = default;
            return false;
        }

        static Vector3 World(Vector2 map, float floor) => new Vector3(map.x, floor, -map.y);

        // Called after the normal room input checks. Interact only belongs to
        // the cart at the handle or while pushing, never just walking past a shelf.
        public bool Use()
        {
            var game = Homecoming.Game;
            if (!game || !Rooms19Host.Live || Rooms19Host.Live.Inside != live || !game.Rooms19Free) return false;
            if (!Busy)
            {
                Vector3 p = transform.InverseTransformPoint(World(game.Rooms19Player, live.floorY));
                if (p.z > -Handle || p.z < -1.27f || Mathf.Abs(p.x) > .4f) return false;
            }
            if (game.Rooms19Held) game.Events16UndoTurn(Valley.Dt);
            if (game.I3MenuTap(Cmd.Interact))
            {
                held = Busy ? null : this;
                if (Busy)
                {
                    game.Rooms19Heading = body.rotation.eulerAngles.y * Mathf.Deg2Rad;
                    body.WakeUp();
                }
            }
            return true;
        }

        // The normal pedestrian controller is map based. Keep the player behind
        // the handle if the front wheels hit a shelf. Always allow backing away.
        public bool AllowStep(Vector2 from, Vector2 to)
        {
            if (!Rooms19Host.Live || Rooms19Host.Live.Inside != live) return true;
            var a = transform.InverseTransformPoint(World(from, live.floorY));
            var b = transform.InverseTransformPoint(World(to, live.floorY));
            float Gap(Vector3 p) => new Vector2(Mathf.Max(0, Mathf.Abs(p.x)-.3f),
                                               Mathf.Max(0, Mathf.Abs(p.z)-Handle)).sqrMagnitude;
            if (Gap(b) < .23f * .23f && Gap(b) < Gap(a)) return false;
            if (!Busy) return true;
            var grip = Vector3.back * Reach;
            return (b - grip).sqrMagnitude <= Mathf.Max(.4f * .4f, (a - grip).sqrMagnitude);
        }

        void OnDisable() { if (Busy) held = null; }
        void OnDestroy() { if (ownAtlas) Destroy(ownAtlas); }

        void FixedUpdate()
        {
            if (!body) return;
            var game = Homecoming.Game;
            if (Busy && (!game || !Rooms19Host.Live || Rooms19Host.Live.Inside != live || !game.Rooms19Walking))
                held = null;
            // The room may reseat its shoppers as the hour changes.
            for (int i = 0; i < guests.Length; i++)
            {
                bool present = i < live.guests.Count;
                var person = guests[i];
                if (present)
                {
                    var s = live.guests[i].spot;
                    person.localPosition = new Vector3(s.x, .5f, s.y);
                }
                if (person.gameObject.activeSelf != present) person.gameObject.SetActive(present);
            }
            if (!Busy || Valley.Paused || !game.Rooms19Free)
            {
                if (!body.IsSleeping())
                {
                    body.AddForce(-body.linearVelocity * 7, ForceMode.Acceleration);
                    body.AddTorque(-body.angularVelocity * 8, ForceMode.Acceleration);
                }
                return;
            }
            var feet = World(game.Rooms19Player, live.floorY);
            var forward = body.rotation * Vector3.forward;
            var offset = feet + forward * Reach - body.position;
            // A displaced player must not drag a cart across the store.
            if (offset.sqrMagnitude > 1) { held = null; return; }
            var steer = Mathf.DeltaAngle(body.rotation.eulerAngles.y, game.Rooms19Heading * Mathf.Rad2Deg);
            float torque = steer * Mathf.Deg2Rad * 85 - body.angularVelocity.y * 18;
            body.AddTorque(Vector3.up * Mathf.Clamp(torque, -24, 24), ForceMode.Acceleration);
            var drive = offset * 210 - body.linearVelocity * 24;
            body.AddForce(Vector3.ClampMagnitude(drive, 13), ForceMode.Acceleration);
        }

        void LateUpdate()
        {
            if (Busy && Homecoming.Game && Rooms19Host.Live && Rooms19Host.Live.Inside == live)
                Homecoming.Game.ShopCartHands(transform, Handle);
            if (!body || body.IsSleeping()) return;
            for (int i = 0; i < forks.Length; i++)
            {
                var fork = forks[i];
                var velocity = body.GetPointVelocity(fork.position);
                if (velocity.sqrMagnitude < .0004f) continue;
                if (i >= 2)
                    fork.rotation = Quaternion.RotateTowards(fork.rotation, Quaternion.LookRotation(velocity, Vector3.up), 540 * Time.deltaTime);
                float spin = Vector3.Dot(velocity, fork.forward) / Radius;
                tires[i].Rotate(Vector3.right, spin * Mathf.Rad2Deg * Time.deltaTime, Space.Self);
            }
        }

        static BoxCollider Barrier(Transform parent, Vector3 centre, Vector3 size, float yaw = 0)
        {
            var go = new GameObject("Cart contact") { layer = CartLayer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centre;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.excludeLayers = ~(1 << CartLayer);
            return box;
        }

        void Build()
        {
            var room = live.room;
            var bounds = new GameObject("Cart obstacles").transform;
            bounds.SetParent(live.root, false);
            // The perimeter keeps this store cart in the shop. These colliders
            // affect only the cart, including at the walk-through entrance.
            var ring = room.outline;
            for (int i = 0, j = ring.Length-2; i < ring.Length; j = i, i += 2)
            {
                var a = new Vector3(ring[j], .5f, ring[j+1]);
                var b = new Vector3(ring[i], .5f, ring[i+1]);
                var d = b - a;
                if (d.sqrMagnitude > .0001f)
                    Barrier(bounds, (a + b) * .5f, new Vector3(.05f, 1, d.magnitude), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            }
            foreach (var b in room.boxes)
                if (b.z0 < 1.03f && b.z1 > .025f && b.hx > 0 && b.hy > 0)
                    Barrier(bounds, new Vector3(b.x, .5f, b.y), new Vector3(2*b.hx, 1, 2*b.hy), -b.yaw);
            for (int i = 0; i < guests.Length; i++)
            {
                guests[i] = Barrier(bounds, Vector3.zero, new Vector3(.46f, 1, .46f)).transform;
                guests[i].gameObject.SetActive(false);
            }
            body = gameObject.AddComponent<Rigidbody>();
            body.mass = 19;
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.maxAngularVelocity = 2.8f;
            body.maxLinearVelocity = 2.8f;
            Barrier(transform, new Vector3(0, .72f, -.02f), new Vector3(.6f, .56f, 1.02f));
            Barrier(transform, new Vector3(0, .18f, 0), new Vector3(.54f, .32f, .92f));

            var mat = Homecoming.Game?.kerbside?.field.material;
            if (!mat)
            {
                ownAtlas = KerbsideKit.Atlas();
                mat = Neighborhood.NewLit(ownAtlas, .36f);
                live.own.Add(mat);
            }
            Mesh Part(Builder b, string name)
            {
                var mesh = b.Make(name);
                live.meshes.Add(mesh);
                return mesh;
            }
            void Draw(Transform t, Mesh mesh)
            {
                t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            Draw(transform, Part(Basket(), "Orange basket and low rack"));
            var yoke = new Builder();
            for (int s = -1; s <= 1; s += 2)
                yoke.Box(new Vector3(s*.026f, -.034f, -.016f), new Vector3(.008f,.083f,.026f), Paint.Silver, Quaternion.Euler(23,0,0));
            yoke.Cyl(0,0,-.01f,.038f,.035f,Paint.Iron,10);
            var forkMesh = Part(yoke, "Swivel fork");
            var wheel = new Builder();
            void Axle(float half, float radius, Paint paint) =>
                wheel.Tube(Vector3.left * half, Vector3.right * half, radius, radius, paint, 16, true, true);
            Axle(.019f, Radius, Paint.Rubber);
            Axle(.021f, .039f, Paint.Silver);
            Axle(.031f, .011f, Paint.Iron);
            wheel.Box(new Vector3(0,.024f,0), new Vector3(.044f,.008f,.008f), Paint.Orange);
            var tireMesh = Part(wheel, "Cart wheel");
            for (int i = 0; i < 4; i++)
            {
                var fork = forks[i] = new GameObject("Caster").transform;
                fork.SetParent(transform, false);
                fork.localPosition = new Vector3((i%2 == 0 ? 1 : -1) * (i < 2 ? .245f : .194f), .136f, i < 2 ? -.35f : .365f);
                Draw(fork, forkMesh);
                var tire = tires[i] = new GameObject("Wheel").transform;
                tire.SetParent(fork,false);
                tire.localPosition = new Vector3(0, Radius-.136f, -.03f);
                Draw(tire, tireMesh);
            }
            body.Sleep();
        }

        static Builder Basket()
        {
            var b = new Builder();
            void Rod(Vector3 a, Vector3 z, float r = .004f, Paint ink = Paint.Orange) =>
                b.Tube(a, z, r, r, ink, r > .01f ? 9 : 5, true, true);
            // Taper toward the front and the floor, with a slight rise to the nose.
            Vector3 Corner(float side, float along, float up) =>
                new Vector3(side*(.245f-.045f*along+.035f*up), .45f+.046f*along+up*(.48f-.1f*along), -.35f+.75f*along+up*(.12f*along-.05f));
            for (int i = 0; i <= 6; i++)
            {
                float h = i/6f;
                float r = i == 0 || i == 6 ? .011f : .004f;
                for (int s = -1; s <= 1; s += 2)
                    Rod(Corner(s,0,h), Corner(s,1,h),r);
                for (int j = 0; j <= 1; j++)
                    Rod(Corner(-1,j,h), Corner(1,j,h),r);
            }
            for (int i = 0; i <= 17; i++)
            {
                float t = i/17f;
                Rod(Corner(-1,t,1), Corner(-1,t,0));
                Rod(Corner(-1,t,0), Corner(1,t,0));
                Rod(Corner(1,t,0), Corner(1,t,1));
            }
            for (int i = -5; i <= 5; i++)
            {
                float x = i/6f;
                Rod(Corner(x,0,1), Corner(x,0,0));
                Rod(Corner(x,0,0), Corner(x,1,0));
                Rod(Corner(x,1,0), Corner(x,1,1));
                Rod(new Vector3(x*.24f,.18f,-.35f), new Vector3(x*.2f,.18f,.37f), .005f, Paint.Silver);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var rear = new Vector3(s*.245f,.18f,-.35f);
                var nose = new Vector3(s*.194f,.18f,.37f);
                Rod(rear,nose,.016f);
                Rod(rear,new Vector3(s*.278f,1,-Handle),.016f);
                Rod(rear,Corner(s,.82f,0),.013f,Paint.Silver);
                Rod(nose,Corner(s,.82f,0),.014f);
                Rod(Corner(s,0,1),new Vector3(s*.278f,1,-Handle),.015f);
                Rod(Corner(s,1,0),Corner(s,1,1),.013f,Paint.Iron);
            }
            Rod(new Vector3(-.25f,.18f,-.35f),new Vector3(.25f,.18f,-.35f),.016f);
            Rod(new Vector3(-.20f,.18f,.37f),new Vector3(.20f,.18f,.37f),.016f);
            Rod(new Vector3(-.288f,1,-Handle),new Vector3(.288f,1,-Handle),.022f,Paint.Iron);
            Rod(new Vector3(-.258f,1,-Handle),new Vector3(.258f,1,-Handle),.024f);
            b.Box(new Vector3(0,.71f,-.25f), new Vector3(.44f,.024f,.24f),Paint.Iron);
            return b;
        }
    }

    public sealed partial class Homecoming
    {
        // The regular walk cycle drives the legs. Reuse the traveller's hand
        // solver for a two-handed overhand grip, even while backing up.
        internal void ShopCartHands(Transform cart, float handle)
        {
            if (!walking || !walker || !walker.gameObject.activeSelf || activePerson == null || Move10Limp) return;
            bodyAngle = cart.eulerAngles.y * Mathf.Deg2Rad;
            walker.rotation = cart.rotation;
            void Hold(BodySide side)
            {
                var outwards = cart.right * side.sign;
                var goal = cart.TransformPoint(.19f * side.sign, 1, -handle);
                Grip77(side, goal, outwards * .6f - cart.forward * .5f - Vector3.up, cart.forward, -outwards, .024f);
            }
            Hold(activePerson.left);
            Hold(activePerson.right);
        }
    }
}
