using UnityEngine;
using static Amherst.WorldData;
using K22 = Amherst.WildKind22;

namespace Amherst
{
    // Deer that bolt across the road in front of a car, as they do at dusk in the valley. Every time a car comes up to a
    // crossing the deer makes up its mind anew: stay on the verge, cross in good time, or run at the last moment. One in
    // three runners stops in the lights. The others of the group follow one by one.
    public sealed partial class Homecoming
    {
        enum WildMind22 : byte { Open, Stay, Early, Dash }

        const float WildDeerPace22 = 8.1f, WildDashWait22 = 75;
        float wildDashNext22;
        int wildDashes22, wildDowned22, wildTownHits22;     // for the probe

        // Deer on or beside the carriageway, for the cars of the town. Written after the animals, read by the next traffic step.
        struct WildInRoad22 { public Vector2 at, to; }
        readonly WildInRoad22[] wildRoad22 = new WildInRoad22[16];
        int wildRoads22;

        // Seconds a deer needs for the first metres of its run, with the slow start of WildRun22.
        static float WildReach22(float length, float metres)
        {
            const float ramp = .18f;
            float u = Mathf.Clamp01(metres / Mathf.Max(1, length)) * (1 - ramp) + ramp * .5f;
            return Mathf.Max(.52f, length / WildDeerPace22) * u;
        }

        // True: stay as you are for now. Otherwise "go" says whether to start across.
        bool WildDecide22(WildGroup22 g, float time, out bool go)
        {
            go = false;
            var n = g.notice;
            if (!n.approaching)
            {
                g.mind = WildMind22.Open;
                // Lit from afar or from a bend, before the car counts as coming: look up, decide when it comes.
                return n.beam && !n.alarm;
            }
            float length = (g.site.b - g.site.a).magnitude;
            if (g.mind == WildMind22.Open)
            {
                // The shared road clock, so that it differs from visit to visit but not between two players.
                g.trips = Mathf.FloorToInt(time / 7);
                float roll = Valley.Hash01(g.seed, 211 + 7 * g.trips);
                bool rested = time >= wildDashNext22;
                g.mind = rested && roll < g.nerve ? WildMind22.Dash : roll < g.nerve + .3f ? WildMind22.Early : WildMind22.Stay;
                g.margin = Mathf.Lerp(.5f, 1.65f, Valley.Hash01(g.seed, 212 + 7 * g.trips));
            }
            if (g.mind != WildMind22.Dash)
            {
                go = g.mind == WildMind22.Early && !n.unsafeRoad;
                return false;
            }
            // Too slow to matter, or already too close: the usual flight.
            float reach = .16f + WildReach22(length, n.across);
            if (n.eta < reach - .25f) { g.mind = WildMind22.Stay; return false; }
            if (n.pace < 6)     // a car still picking up speed: wait and see
            {
                if (n.eta > 2.5f) return true;
                g.mind = WildMind22.Stay;
                return false;
            }
            if (n.eta > reach + g.margin) return true;
            go = true;
            wildDashNext22 = time + WildDashWait22;
            wildDashes22++;
            g.stall = Valley.Hash01(g.seed, 213 + 7 * g.trips) < .34f ? .55f + .6f * g.bodies[0].offset : 0;
            g.stallAt = reach - .16f;
            return false;
        }

        // The run slows to a stop in the lights, or in front of a standing car, and goes on: never a jump in speed.
        void WildPace22(WildGroup22 g, float dt)
        {
            float want = 1;
            if (g.stall > 0 && g.clock >= g.stallAt - .12f) { want = .02f; g.stall -= dt; }
            if (g.site.crossing && WildBlocked22(g))
            {
                want = 0;
                g.blocked += dt;
                if (g.blocked > 1.3f) WildTurnBack22(g);
            }
            else g.blocked = 0;
            g.rate = Mathf.MoveTowards(g.rate, want, dt * (want < g.rate ? 6 : 3.4f));
            g.clock -= dt * (1 - g.rate);
        }

        bool WildBlocked22(WildGroup22 g)
        {
            WildCars22();
            for (int i = 0; i < g.count; i++)
            {
                ref var b = ref g.bodies[i];
                if (b.down > 0) continue;
                var p = WildMap22(b.feet);
                var way = WildMap22(g.reverse ? b.a : b.b) - p;
                if (way.sqrMagnitude < 1) continue;
                p += way.normalized * 1.3f;
                if (floor == null && Mathf.Abs(speed) < 2 &&
                    WildInBox22(p - (walking ? parkedMap : WildMap22(Valley.CarPos)), walking ? Direction(parkedHeading) : Direction(heading),
                        shellLength * .5f + .3f, shellWidth * .5f + .3f)) return true;
                foreach (int k in carsNear22.Find(p, 8))
                {
                    ref var car = ref Valley.Cars[k];
                    if (!car.upper && Mathf.Abs(car.speed) < 2 &&
                        WildInBox22(p - car.map, WildMap22(car.forward), car.length * .5f + .3f, car.width * .5f + .3f)) return true;
                }
            }
            return false;
        }

        static bool WildInBox22(Vector2 d, Vector2 forward, float half, float wide) =>
            Mathf.Abs(Vector2.Dot(d, forward)) < half && Mathf.Abs(Vector2.Dot(d, WildRight22(forward))) < wide;

        // Back to where they came from. Everybody turns on the spot and picks up speed again.
        static void WildTurnBack22(WildGroup22 g)
        {
            g.reverse = !g.reverse;
            g.clock = g.blocked = g.stall = 0;
            g.mind = WildMind22.Stay;
            for (int i = 0; i < g.count; i++) g.bodies[i].from = g.bodies[i].feet;
        }

        // One to three deer at a crossing, side by side, each with its own checked way over.
        void WildFollowers22(Tile tile, WildGroup22 g, int seed)
        {
            var d = (g.site.b - g.site.a).normalized;
            var side = WildRight22(d) * (Valley.Hash01(seed, 41) < .5f ? 1 : -1);
            int road = data.Nearest(tile, (g.site.a + g.site.b) * .5f).id;
            int want = Valley.Hash01(seed, 42) < .25f ? 3 : Valley.Hash01(seed, 42) < .62f ? 2 : 1;
            for (int i = 1; i < want; i++)
            {
                var shift = side * (i == 1 ? 2.3f : -2.6f) - d * (.5f * i);
                var a = g.site.a + shift; var b = g.site.b + shift;
                if (!WildPath22(tile, a, b, .68f, road)) continue;
                g.bodies[g.count] = WildPose22(data.World(a), data.World(b), seed + 17 * i,
                    WildFace22(d) * Quaternion.Euler(0, 140 * Valley.Hash01(seed, 43 + i) - 70, 0));
                g.bodies[g.count].lag = .55f * i + .5f * Valley.Hash01(seed, 45 + i);
                g.count++;
            }
        }

        // Struck hard: thrown along with the car and off to the side, where it stays down.
        void WildFall22(ref WildBody22 b, Vector2 way, Vector2 origin)
        {
            var p = WildMap22(b.feet);
            float pace = way.magnitude;
            var d = way / pace;
            var side = WildRight22(d);
            if (Vector2.Dot(p - origin, side) < 0) side = -side;
            var tile = town.Tile(p);
            Vector2 to = p + d * (pace * .3f);
            if (tile != null)
            {
                int road = data.Nearest(tile, p).id;
                for (int k = 0; k < 4; k++)
                {
                    var q = p + d * (pace * (k < 2 ? .42f : .22f)) + side * (k % 2 == 0 ? 3.6f : -3.6f);
                    if (!WildClear22(tile, q, .5f, true, road)) continue;
                    to = q;
                    break;
                }
            }
            b.a = b.feet; b.b = data.World(to);
            if(root80&&gore80!=2&&Code80(pace,Vector3.zero)!=0){
                Burst80(b.feet+Vector3.up*.76f,new Vector3(d.x,0,-d.y),pace>21?36:16);
                Road80(b.feet,.28f);Road80(b.b,.84f,true);Fx76("gore_heavy",b.feet);
            }
            b.from = b.feet;
            b.roll = Vector2.Dot(WildMap22(b.facing * Vector3.right), d) > 0 ? -1 : 1;
            b.down = .0001f;
            wildDowned22++;
        }

        void WildLie22(ref WildBody22 b, float dt)
        {
            b.down += dt;
            float t = Mathf.Clamp01(b.down / .95f), ease = 1 - (1 - t) * (1 - t);
            var p = Vector3.Lerp(b.a, b.b, ease);
            float ground = data.World(WildMap22(p)).y;
            // The fall itself is a clip (Wild22Doe.cs); here the body only flies, turns and lands.
            p.y = ground + .55f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(b.down / .62f)) * (1 - .25f * t);
            var yaw = Quaternion.Euler(0, b.facing.eulerAngles.y, 0);
            if (b.down <= dt * 1.5f) b.stand = yaw;
            b.facing = b.stand * Quaternion.Euler(0, 95 * ease * b.roll, 0);
            b.feet = p;
            b.speed = Mathf.MoveTowards(b.speed, 0, dt * 14);
            b.alert = Mathf.MoveTowards(b.alert, 0, dt * 1.4f);
            b.impact = WildEase22(b.down * 11) * WildEase22((.54f - b.down) * 3);
        }

        // Gone after a while, once nobody looks. A new group comes to the same place.
        bool WildCleared22(WildGroup22 g)
        {
            bool all = g.count > 0;
            for (int i = 0; i < g.count; i++)
            {
                ref var b = ref g.bodies[i];
                if (b.down <= 0) { all = false; continue; }
                if (b.down < 60 || Valley.Visible(b.feet, 3) && Valley.CamDistance2(b.feet) < 140 * 140) return false;
            }
            if (!all) return false;
            g.Clear();
            return true;
        }

        void WildCars22()
        {
            if (carsNear22.frame == Valley.Frame) return;
            carsNear22.Reset();
            for (int i = 0; i < Valley.CarCount; i++) carsNear22.Add(i, Valley.Cars[i].map);
        }

        // A town car that could not stop. It brakes hard and stands a moment; the deer stumbles on or goes down.
        bool WildTownHit22(Vector3 feet, out Vector2 way, out Vector2 origin)
        {
            way = origin = default;
            if (!Valley.CarsOwned) return false;
            WildCars22();
            var p = WildMap22(feet);
            foreach (int i in carsNear22.Find(p, 8))
            {
                ref var c = ref Valley.Cars[i];
                if (c.upper || Mathf.Abs(c.speed) < 2 ||
                    !WildInBox22(p - c.map, WildMap22(c.forward), c.length * .5f + .3f, c.width * .5f + .3f)) continue;
                way = WildMap22(c.forward) * c.speed;
                origin = c.map;
                for (int k = 0; k < traffic.Count; k++)
                {
                    var car = traffic[k];
                    if (car.uid != c.id) continue;
                    car.speed *= .78f;
                    car.walk12Hit = Mathf.Max(car.walk12Hit, 2.4f);
                    break;
                }
                wildTownHits22++;
                if ((p - player).sqrMagnitude < 90 * 90)
                    Crash8Sound(feet + Vector3.up * .6f, -c.forward, Mathf.Clamp(Mathf.Abs(c.speed) * .2f, 1.1f, 3));
                return true;
            }
            return false;
        }

        void WildInRoads22()
        {
            wildRoads22 = 0;
            foreach (var cell in wildCells22)
            {
                if (cell.tile == null) continue;
                var g = cell.groups[6];
                if (g.count == 0 || g.state != WildState22.Moving || !g.site.crossing) continue;
                for (int i = 0; i < g.count && wildRoads22 < wildRoad22.Length; i++)
                {
                    ref var b = ref g.bodies[i];
                    if (b.down > 0) continue;
                    var p = WildMap22(b.feet);
                    var way = WildMap22(g.reverse ? b.a : b.b) - p;
                    if (way.sqrMagnitude < 9) continue;
                    wildRoad22[wildRoads22++] = new WildInRoad22 { at = p, to = p + way.normalized * Mathf.Min(way.magnitude, 6) };
                }
            }
        }

        // Called by DriveCar: brake for a deer in the lane, or for one that will be there in a moment.
        void WildBrake22(Neighbor car, int at, ref float following, ref bool wait)
        {
            for (int i = 0; i < wildRoads22; i++)
            {
                ref var deer = ref wildRoad22[i];
                if ((deer.at - car.lane).sqrMagnitude > 34 * 34) continue;
                for (int k = 0; k < 10; k++)
                {
                    var from = pathPoint[at + k]; var tangent = pathDir[at + k];
                    var rel = deer.at - from;
                    float along = Vector2.Dot(rel, tangent);
                    if (along < 0 || along > PathStep) continue;
                    float now = rel.x * tangent.y - rel.y * tangent.x;
                    var end = deer.to - from;
                    float then = end.x * tangent.y - end.y * tangent.x;
                    // Neither in the lane nor on the way through it.
                    if (Mathf.Min(Mathf.Abs(now), Mathf.Abs(then)) > 2.2f && now * then > 0) break;
                    float gap = k * PathStep + along;
                    following = Mathf.Min(following, Mathf.Sqrt(6 * Mathf.Max(0, gap - 5)));
                    if (gap < 6 + car.speed * car.speed / 17) wait = true;
                    break;
                }
            }
        }
    }
}
