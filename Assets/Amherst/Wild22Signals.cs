using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct WildNotice22
        {
            public bool watch, alarm, beam, approaching, unsafeRoad;
            public float closest, eta, across, pace;
            public Vector2 threat;
        }

        // One cache per live game, shared by all the groups. A transient
        // sound must last at least one full round of the attention checks.
        struct WildSound22 { public Vector2 at; public float left, reach; }
        struct WildHorn22 { public int id; public float wait; }
        sealed class WildSignals22
        {
            public readonly WildSound22[] sounds = new WildSound22[12];
            public readonly WildHorn22[] horns = new WildHorn22[64];
            public int next;
            public bool shutter;
            public void Noise(Vector2 p, float range)
            {
                sounds[next] = new WildSound22 { at = p, left = .36f, reach = range };
                next = (next + 1) % sounds.Length;
            }
        }
        WildSignals22 wildSignals22;

        // Positional impulse for a shot. This build also has a quieter
        // postcard shutter, sampled on the same edge as Missions13.
        internal void WildShot22(Vector2 at) => wildSignals22?.Noise(at, 80);

        void WildListen22(float dt)
        {
            var w = wildSignals22;
            for (int i = 0; i < w.sounds.Length; i++)
                if (w.sounds[i].left > 0) w.sounds[i].left -= dt;
            bool shutter = cleanFrame && !window16;
            if (shutter && !w.shutter) w.Noise(player, 11);
            w.shutter = shutter;
            if (!Valley.CarsOwned) return;
            for (int i = 0; i < traffic.Count && i < w.horns.Length; i++)
            {
                var car = traffic[i];
                ref var h = ref w.horns[i];
                if (h.id != car.uid) h = new WildHorn22 { id = car.uid };
                if (car.hornIn > h.wait + .5f) w.Noise(car.lane, 38);
                h.wait = car.hornIn;
            }
        }

        // The same test for our car, the other players and moving traffic.
        // Permit a crossing only with reaction time plus a moderate 5 m/s²
        // stop in hand. Recheck at the end of the freeze before committing.
        static void WildApproach22(ref WildNotice22 n, Vector2 delta, float velocity,
            Vector2 forward, bool foot, bool horn, bool lamps, bool deer)
        {
            float d2 = delta.sqrMagnitude;
            if (d2 > 110 * 110) return;
            if (deer && d2 < n.closest) { n.closest = d2; n.threat = delta; }
            if (horn && d2 < 46 * 46) n.alarm = true;
            if (foot)
            {
                n.watch |= d2 < (deer ? 36 * 36 : 14 * 14);
                float range = velocity > 2.35f ? (deer ? 29 : 14) : (deer ? 17 : 5);
                n.alarm |= d2 < range * range;
                return;
            }
            float ahead = Vector2.Dot(delta, forward);
            float across = Mathf.Abs(Vector2.Dot(delta, WildRight22(forward)));
            if (deer)
            {
                bool lit = lamps && ahead > 0 && ahead < 60 && across < 1.5f + ahead * .34f;
                n.beam |= lit;
                n.watch |= lit || d2 < 65 * 65;
                if (velocity > 3 && ahead > 0 && across < 15)
                {
                    n.approaching |= ahead < (lamps ? 58 : 72);
                    if (ahead / velocity < n.eta) { n.eta = ahead / velocity; n.across = across; n.pace = velocity; }
                    n.unsafeRoad |= ahead < 7 + velocity * 1.1f + velocity * velocity * .1f;
                }
                n.unsafeRoad |= d2 < 19 * 19;
            }
            else n.watch |= d2 < 24 * 24;
            float radius = (deer ? 17 : 7) + Mathf.Min(18, Mathf.Abs(velocity) * .74f);
            n.alarm |= d2 < radius * radius && (Mathf.Abs(velocity) > .65f || d2 < 4 * 4);
        }

        // Shared by the post-simulation queries. Reuse slots, not copies of
        // actors. Wrapped cells only add candidates, callers test exact range.
        sealed class Nearby22
        {
            readonly int[] head=new int[256], next, hits;
            readonly int size;
            internal int frame=-1;
            internal Nearby22(int capacity,int size)
            {
                next=new int[capacity]; hits=new int[capacity]; this.size=size;
            }
            internal void Reset()
            {
                System.Array.Clear(head,0,head.Length);
                frame=Valley.Frame;
            }
            static int CellIndex(int x,int y) => (x&15)+16*(y&15);
            int Bin(float x) => Mathf.FloorToInt(x/size);
            internal void Add(int i,Vector2 at)
            {
                int k=CellIndex(Bin(at.x),Bin(at.y));
                next[i]=head[k]; head[k]=i+1;
            }
            internal System.ReadOnlySpan<int> Find(Vector2 at,float radius)
            {
                int n=0, x1=Bin(at.x+radius), y1=Bin(at.y+radius);
                for(int y=Bin(at.y-radius);y<=y1;y++)
                for(int x=Bin(at.x-radius);x<=x1;x++)
                    for(int j=head[CellIndex(x,y)];j!=0;j=next[j-1]) hits[n++]=j-1;
                return new System.ReadOnlySpan<int>(hits,0,n);
            }
        }
        readonly Nearby22 peopleNear22=new Nearby22(FolkCapacity,16);
        readonly Nearby22 carsNear22=new Nearby22(Valley.Cars.Length,64);
        System.ReadOnlySpan<int> NearPeople22(Vector2 p,float radius)
        {
            if (!folkReady) return default;
            if (peopleNear22.frame!=Valley.Frame)
            {
                peopleNear22.Reset();
                for(int i=0;i<folks.Length;i++) if(folks[i].alive) peopleNear22.Add(i,folks[i].map);
            }
            return peopleNear22.Find(p,radius);
        }

        WildNotice22 WildSense22(Vector2 p, bool deer)
        {
            var n = new WildNotice22 { closest = float.PositiveInfinity, eta = float.PositiveInfinity };
            bool night = Valley.Night > .02f;
            if (floor == null)
                WildApproach22(ref n, p - player, walking ? pace * FootSpeed(runWeight > .5f) : speed,
                    Direction(heading), walking, !walking && rag10HornWait > 0,
                    deer && night && lampHeadOn && Crash8BeamShare > .2f, deer);
            if (Coop16Runs)
                foreach (var guest in coop16Guests)
                {
                    if (guest == null || !guest.here || !guest.heard || (guest.flags & F16Riding) != 0) continue;
                    WildApproach22(ref n, p - guest.map, guest.speed, Direction(guest.heading),
                        (guest.flags & F16Walking) != 0, (guest.flags & F16Horn) != 0, night, deer);
                }
            WildCars22();
            foreach (int i in carsNear22.Find(p,deer?110:26))
            {
                ref var car = ref Valley.Cars[i];
                if (!car.upper) WildApproach22(ref n, p - car.map, car.speed, WildMap22(car.forward), false, false, night, deer);
            }
            foreach (int i in NearPeople22(p,deer?24:12))
            {
                var f = folks[i];
                float d2 = (p - f.map).sqrMagnitude;
                if (d2 >= (deer ? 24 * 24 : 12 * 12) || f.vel.sqrMagnitude <= 5.5f) continue;
                n.alarm = true;
                if (deer && d2 < n.closest) { n.closest = d2; n.threat = p - f.map; }
            }
            foreach (var sound in wildSignals22.sounds)
            {
                if (sound.left <= 0) continue;
                float d2 = (sound.at - p).sqrMagnitude;
                if (d2 >= sound.reach * sound.reach) continue;
                n.alarm = true;
                if (deer && d2 < n.closest) { n.closest = d2; n.threat = p - sound.at; }
            }
            return n;
        }

        // Clip the relative motion of the deer against the current chassis.
        // Sweeping both centres avoids tunnelling during a long frame.
        static bool WildSlab22(float start, float move, float half, ref float enter, ref float exit)
        {
            if (Mathf.Abs(move) < .00001f) return Mathf.Abs(start) <= half;
            float a = (-half - start) / move, b = (half - start) / move;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
            return enter <= exit;
        }

        bool WildStrike22(Vector3 before, Vector3 now, float dt, out Vector2 way, out Vector2 origin)
        {
            way = origin = default;
            if (walking || floor != null || chassis == null || (!cruise && (!motoring || chassis.isKinematic))) return false;
            // Guided rides park the rigidbody and advance the visible car.
            var centre = cruise ? Valley.CarPos : chassis.position;
            var rot = cruise ? Valley.CarRot : chassis.rotation;
            var v = cruise ? rot * Vector3.forward * speed : chassis.linearVelocity;
            float flat = new Vector2(v.x, v.z).magnitude;
            if (flat < 1.5f || (now - centre).sqrMagnitude > 100) return false;
            var back = Quaternion.Inverse(rot);
            var start = back * (before - centre + v * dt);
            var move = back * (now - centre) - start;
            float enter = 0, exit = 1;
            if (!WildSlab22(start.x, move.x, shellWidth * .5f + .36f, ref enter, ref exit) ||
                !WildSlab22(start.z - shellShift, move.z, shellLength * .5f + .36f, ref enter, ref exit) ||
                !WildSlab22(start.y, move.y, .92f, ref enter, ref exit)) return false;
            way = WildMap22(v); origin = WildMap22(centre);
            var hit = start + move * enter;
            float across = Mathf.Clamp(hit.x, -shellWidth * .48f, shellWidth * .48f);
            float sign = Mathf.Sign(hit.z - shellShift);
            bool side = Mathf.Abs(hit.z - shellShift) < shellLength * .48f;
            var normal = side ? Vector3.left * Mathf.Sign(hit.x) : Vector3.back * sign;
            var local = new Vector3(across, .64f, side ? hit.z : shellShift + sign * shellLength * .5f);
            float loss = Mathf.Min(flat * .26f, flat * 115f / (115f + chassis.mass) + .75f);
            var changed = v * (1 - loss / flat);
            changed.y = v.y;
            if (!cruise) chassis.linearVelocity = changed;
            speed = Vector3.Dot(changed, rot * Vector3.forward);
            // Only the player's panels. The normal impact dispatcher also
            // breaks glass, emits debris and may touch an unrelated collider.
            int which = touring ? 1 : 0;
            if (crash8Built && Crash8On && crash8Bodies[which] != null && !Valley.Off("dents") && crash8Blows.Count < 8)
            {
                crash8Blows.Enqueue(new Crash8Blow { which = which, centre = local, inward = normal,
                    dv = Mathf.Clamp(5.6f + flat * .16f, 5.9f, 10) });
                crash8DentHits++;
            }
            Crash8Sound(centre + rot * local, rot * normal, Mathf.Clamp(loss, 1.1f, 4));
            return true;
        }
    }
}
