using UnityEngine;
using static Amherst.WorldData;
using K22 = Amherst.WildKind22;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        enum WildState22 { Feeding, Freeze, Moving, Perched, Descending }

        struct WildBody22
        {
            public Vector3 a, b, feet, from;
            public Quaternion facing, stand;
            public float offset, phase, speed, alert, flight, flap, impact, lag, down, roll;
        }

        sealed class WildGroup22
        {
            public readonly WildBody22[] bodies = new WildBody22[5];
            public WildSite22 site;
            public K22 kind;
            public WildState22 state;
            public WildNotice22 notice;
            public int seed, count, attempts, sample, trips, hit;
            public float clock, pause, cool, struck, reveal, nerve, margin, stall, stallAt, rate = 1, blocked;
            public WildMind22 mind;
            public bool shown, reverse, done, daring, nearCat76;
            // The deer that watches for the others: the first one still on its feet.
            public int Lead { get { for (int i = 0; i < count; i++) if (bodies[i].down <= 0) return i; return -1; } }
            public bool Birds => kind == K22.Crow || kind == K22.Pigeon || kind == K22.Goose;
            public void Clear()
            {
                count = attempts = 0;
                sample = -1;
                clock = pause = cool = struck = reveal = margin = stall = stallAt = blocked = 0;
                rate = 1;
                mind = WildMind22.Open;
                shown = reverse = done = nearCat76 = false;
                state = WildState22.Feeding;
                site = default;
                notice = default;
            }
        }

        static Quaternion WildFace22(Vector2 dir) => Quaternion.Euler(0, Heading(dir) * Mathf.Rad2Deg, 0);
        static float WildEase22(float u) => Mathf.SmoothStep(0, 1, u);

        // A short acceleration, a steady middle and a matching brake.
        static float WildRun22(float t)
        {
            const float ramp = .18f;
            t = Mathf.Clamp01(t);
            if (t < ramp) return .5f * t * t / (ramp * (1 - ramp));
            if (t > 1 - ramp) return 1 - .5f * (1 - t) * (1 - t) / (ramp * (1 - ramp));
            return (t - .5f * ramp) / (1 - ramp);
        }

        void WildStartle22(WildGroup22 g, float time, float dt)
        {
            bool deer = g.kind == K22.Deer;
            g.clock += dt;
            g.cool = Mathf.Max(0, g.cool - dt);
            g.struck = Mathf.Max(0, g.struck - dt);
            int lead = g.Lead;
            if (lead < 0) return;
            if (deer && g.state == WildState22.Moving) WildPace22(g, dt);
            // RoadTime is shared by the signal lights and replicated by
            // Coop16. Stagger the 10 Hz checks by place, not frame number.
            float beat = time * 10 + g.bodies[lead].offset;
            int sample = Mathf.FloorToInt(beat);
            if (sample != g.sample)
            {
                g.notice = WildSense22(WildMap22(g.bodies[lead].feet), deer);
                g.sample = sample;
                if (g.shown && g.kind == K22.Cat)
                {
                    float gap76 = (WildMap22(g.bodies[lead].feet) - player).sqrMagnitude;
                    if (!g.nearCat76 && gap76 < 25) { g.nearCat76 = true; Fx76("cat", g.bodies[lead].feet, .55f); }
                    if (gap76 > 144) g.nearCat76 = false;
                }
            }
            if (g.state == WildState22.Perched)
            {
                if (g.notice.alarm || g.notice.watch) g.clock = 0;
                if (g.clock > 4.5f) { g.state = WildState22.Descending; g.clock = 0; }
                return;
            }
            if (g.state == WildState22.Feeding && g.cool <= 0 && g.kind != K22.Cat)
            {
                // Most deer run for cover. Only a surveyed crossing starts
                // from an approaching car at a distance, while it can stop.
                bool crossing = false;
                if (g.site.crossing && WildDecide22(g, time, out crossing)) return;
                if (!g.notice.alarm && !crossing && !(deer && g.notice.beam)) return;
                g.state = WildState22.Freeze;
                g.clock = (beat - sample) * .1f;
                g.pause = deer ? (g.mind == WildMind22.Dash ? .16f : g.notice.beam ? 1.05f : .52f) :
                    g.kind == K22.Squirrel ? .36f : .13f;
                for (int i = 0; i < g.count; i++) g.bodies[i].from = g.bodies[i].feet;
            }
            if (g.state != WildState22.Freeze || g.clock < g.pause) return;
            if (deer && g.mind != WildMind22.Dash)
            {
                // Recheck at commitment. Do not double back towards a
                // pursuer when startled again on the far side of a route.
                ref var b = ref g.bodies[lead];
                var p = WildMap22(b.feet);
                var n = WildSense22(p, true);
                var route = WildMap22(g.reverse ? b.a : b.b) - p;
                // A driver who brakes during the freeze can leave the crossing clear.
                if (g.site.crossing ? g.mind == WildMind22.Stay || n.unsafeRoad ||
                    (!n.approaching && g.mind != WildMind22.Early) :
                    Vector2.Dot(n.threat, route) < 0)
                {
                    var tile = town.Tile(p);
                    var outward = g.site.crossing ? -route.normalized : n.threat.normalized;
                    bool found = false;
                    if (tile != null)
                    {
                        for (int k = 0; k < 3; k++)
                        {
                            var q = p + outward * (k == 0 ? 12 : 5) + WildRight22(outward) * (k == 0 ? 0 : k == 1 ? 7 : -7);
                            if (!WildPath22(tile, p, q, .68f)) continue;
                            b.a = b.feet; b.b = data.World(q);
                            // The others run along beside it if their way is clear, else they stand.
                            for (int i = 0; i < g.count; i++)
                            {
                                ref var o = ref g.bodies[i];
                                if (i == lead || o.down > 0) continue;
                                var s = WildMap22(o.feet); var e = s + q - p;
                                o.a = o.feet;
                                o.b = WildPath22(tile, s, e, .68f) ? data.World(e) : o.feet;
                            }
                            g.site = new WildSite22 { a = p, b = q };
                            g.reverse = false;
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        if (n.alarm || n.beam) { g.pause += 1; return; }
                        // The threat has passed. Keep grazing at this end.
                        g.state = WildState22.Feeding;
                        g.cool = 3;
                        return;
                    }
                }
            }
            // One alarm per flock as the lead animal bolts.
            if (g.shown)
            {
                string call76 = g.kind switch {
                    K22.Deer => "deer", K22.Crow => "crow", K22.Pigeon => "pigeon",
                    K22.Goose => "geese", K22.Chicken => "chicken", K22.Squirrel => "squirrel", _ => null
                };
                if (call76 != null) Fx76(call76, g.bodies[lead].feet, g.kind == K22.Squirrel ? .4f : .85f);
            }
            g.state = WildState22.Moving;
            g.clock = Mathf.Max(0, g.clock - g.pause);
        }

        // One circuit with a rising departure and a gliding final approach.
        // Radius, height and wing rhythm differ across the formation.
        static Vector3 WildArc22(Vector3 a, Vector3 b, float u, float offset, bool goose)
        {
            float t = WildRun22(u);
            var d = b - a; d.y = 0; d.Normalize();
            var side = Vector3.Cross(Vector3.up, d);
            float angle = 2 * Mathf.PI * t;
            float arc = Mathf.Sin(Mathf.PI * t);
            float r = (goose ? 11 : 7.6f) + offset * 1.4f;
            var p = Vector3.Lerp(a, b, t);
            p += r * arc * (d * Mathf.Sin(angle) + side * (1 - Mathf.Cos(angle)));
            p.y += (goose ? 19 : 15) * arc * (1.3f - .3f * arc) + offset * arc;
            return p;
        }

        static bool WildFly22(ref WildBody22 body, bool goose, Vector3 target, float age, float dt)
        {
            float u = Mathf.Clamp01(age / (goose ? 8.4f : 6.8f));
            var pos = WildArc22(body.from, target, u, body.offset, goose);
            var travel = pos - body.feet;
            if (travel.sqrMagnitude > .0000001f)
            {
                float pitch = .48f * WildMap22(travel).magnitude;
                travel.y = Mathf.Clamp(travel.y, -pitch, pitch);
                var bank = Quaternion.Euler(0, 0, -24 * Mathf.Sin(Mathf.PI * u));
                if (travel.sqrMagnitude > .0000001f)
                    body.facing = Quaternion.RotateTowards(body.facing, Quaternion.LookRotation(travel) * bank, 380 * dt);
            }
            if (u > .87f) body.facing = Quaternion.Slerp(body.facing, WildFace22(WildMap22(target - body.from)),
                WildEase22((u - .87f) / .13f));
            body.feet = pos;
            body.flight = WildEase22(u * 14) * WildEase22((1 - u) * 13);
            float beat = .5f + .5f * Mathf.Sin(17 * u + body.offset * 2);
            float glide = WildEase22((u - .28f) * 8) * WildEase22((.94f - u) * 14);
            body.flap = Mathf.Lerp(1, WildEase22((beat - .48f) * 4), glide);
            body.phase += dt * (goose ? 20 : 35) * (1 + body.offset * .12f);
            return u >= 1;
        }

        void WildClimb22(WildGroup22 g, ref WildBody22 body, float t, bool down, float dt)
        {
            var d = (g.site.b - g.site.root).normalized;
            float angle = 7.8f * t;
            var radial = d * Mathf.Cos(angle) + WildRight22(d) * Mathf.Sin(angle);
            var normal = WildWorld22(radial, 0);
            float radius = g.site.radius * (1 - .25f * t) + .045f;
            body.feet = WildWorld22(g.site.root + radial * radius, body.b.y + t * 3.45f);
            var tangent = Vector3.up * 3.45f + WildWorld22(WildRight22(radial), 0) * (radius * 7.8f);
            var turn = Quaternion.LookRotation(down ? -tangent : tangent, normal);
            body.facing = Quaternion.RotateTowards(body.facing, turn, 880 * dt);
        }

        static void WildSettle22(WildGroup22 g)
        {
            g.state = WildState22.Feeding;
            g.mind = WildMind22.Stay;     // open again once the road is clear
            g.rate = 1; g.stall = 0;
            g.cool = 3.5f + Valley.Hash01(g.seed, 31) * 3;
            g.clock = 0;
            if (g.kind != K22.Squirrel) g.reverse = !g.reverse;
        }

        // The short grazing stroll, the dash to cover and the return all use
        // the same pre-checked stretch of ground. No free-running integrator
        // can drift the animal through a fence or into the water.
        bool WildGround22(WildGroup22 g, ref WildBody22 b, float time, float dt)
        {
            bool squirrel = g.kind == K22.Squirrel;
            bool deer = g.kind == K22.Deer;
            bool back = g.state == WildState22.Descending;
            var target = g.reverse ? b.a : b.b;
            Vector2 p;
            bool finished = false;
            if (g.state == WildState22.Perched)
            {
                WildClimb22(g, ref b, 1, false, dt);
                return false;
            }
            if (g.state == WildState22.Moving || back)
            {
                float age = Mathf.Max(0, g.clock - b.lag);
                if (squirrel)
                {
                    float dash = (b.from - b.b).magnitude / 4.4f;
                    if (back && age < 1.65f)
                    {
                        WildClimb22(g, ref b, 1 - WildRun22(age / 1.65f), true, dt);
                        return false;
                    }
                    if (!back && age >= dash)
                    {
                        WildClimb22(g, ref b, WildRun22((age - dash) / 1.12f), false, dt);
                        return age >= dash + 1.12f;
                    }
                    if (back) age -= 1.65f;
                }
                var start = back ? b.b : b.from;
                var end = back ? b.a : target;
                float duration = Mathf.Max(.52f, (end - start).magnitude / (deer ? WildDeerPace22 : back ? 1.8f : squirrel ? 4.4f : 1.75f));
                p = WildMap22(Vector3.Lerp(start, end, WildRun22(age / duration)));
                finished = age >= duration;
            }
            else
            {
                if (g.state == WildState22.Freeze || g.kind == K22.Cat || deer || g.Birds) return false;    // deer graze where they stand
                var start = g.reverse ? b.b : b.a;
                float stroll = WildEase22((g.clock - 1) * .55f) * WildEase22(.5f + 1.1f * Mathf.Sin(
                    time * .92f + b.offset * 6));
                float distance = squirrel ? .54f : .45f;
                p = WildMap22(Vector3.MoveTowards(start, target, stroll * distance));
            }
            var move = p - WildMap22(b.feet);
            if (move.sqrMagnitude > .00000001f)
            {
                var next = data.World(p);
                // Follow the slope under the fore and rear hooves. A very
                // short stride must not amplify terrain quantisation.
                var dir = deer && move.sqrMagnitude > .0025f
                    ? Quaternion.LookRotation(next - b.feet, Vector3.up) : WildFace22(move);
                b.facing = Quaternion.RotateTowards(b.facing, dir, (deer ? 360 : 680) * dt);
                b.feet = next;
            }
            return finished;
        }

        void WildStep22(WildGroup22 g, float time, float dt)
        {
            if (dt <= 0) return;
            WildStartle22(g, time, dt);
            bool finished = true;
            for (int i = 0; i < g.count; i++)
            {
                ref var b = ref g.bodies[i];
                if (b.down > 0) { WildLie22(ref b, dt); continue; }
                var before = b.feet;
                bool flying = g.Birds && g.state == WildState22.Moving;
                if (flying)
                    finished &= WildFly22(ref b, g.kind == K22.Goose, g.reverse ? b.a : b.b, g.clock - i * .052f, dt);
                else
                    finished &= WildGround22(g, ref b, time, dt);
                if (g.Birds && g.state == WildState22.Freeze)
                {
                    var axis = WildMap22((g.reverse ? b.a : b.b) - b.feet);
                    b.facing = Quaternion.RotateTowards(b.facing, WildFace22(axis), 600 * dt);
                }
                float distance = (b.feet - before).magnitude;
                b.speed = Mathf.MoveTowards(b.speed, distance / dt, dt * (g.kind == K22.Deer ? 34 : 22));
                if (!flying)
                {
                    float strideLength = g.kind == K22.Deer ? WildDoe22.Stride(b.speed) :
                        g.kind == K22.Squirrel ? .46f : .35f;
                    b.phase = Mathf.Repeat(b.phase + distance * 6.283185f / strideLength + (g.kind == K22.Deer ? 0 : dt * .95f), 6.283185f);
                }
                float gaze = WildEase22((Mathf.Sin(time * (1.75f + b.offset * .55f) + b.offset * 23) - .42f) * 3);
                // A deer keeps its head down for a while and then looks round for a while.
                if (g.kind == K22.Deer) gaze = WildEase22((Mathf.Sin(time * (.36f + b.offset * .16f) + b.offset * 23) - .1f) * 3);
                bool alert = g.state != WildState22.Feeding || g.notice.watch || g.notice.alarm;
                b.alert = Mathf.MoveTowards(b.alert, alert ? 1 : gaze, dt * (alert ? 6 : 3.2f));
                if (g.kind == K22.Deer && g.shown && g.struck <= 0 &&
                    (WildStrike22(before, b.feet, dt, out var way, out var origin) || WildGuestHit22(b.feet, out way, out origin) ||
                        WildTownHit22(b.feet, out way, out origin)))
                {
                    g.struck = 2; g.hit = i;
                    if (way.sqrMagnitude > 9 * 9) { WildFall22(ref b, way, origin); continue; }
                    if (g.state == WildState22.Feeding)
                    {
                        g.state = WildState22.Freeze; g.clock = 0; g.pause = .19f; b.from = b.feet;
                    }
                }
                b.impact = i != g.hit ? 0 : WildEase22((2 - g.struck) * 11) * WildEase22((g.struck - 1.46f) * 3);
            }
            if (!finished || g.kind == K22.Deer && g.state != WildState22.Moving) return;
            if (g.kind == K22.Squirrel && g.state == WildState22.Moving)
            { g.state = WildState22.Perched; g.clock = 0; }
            else WildSettle22(g);
        }

        // The remote driver owns their own speed and damage. Only reproduce
        // the brief stumble here, using the same guest positions as the horn.
        bool WildGuestHit22(Vector3 feet, out Vector2 way, out Vector2 origin)
        {
            way = origin = default;
            if (!Coop16Runs) return false;
            foreach (var guest in coop16Guests)
            {
                if (guest == null || !guest.here || !guest.heard || Mathf.Abs(guest.speed) < 1.5f ||
                    (guest.flags & (F16Walking | F16Riding | F16Triumph)) != 0 || Mathf.Abs(guest.at.y - feet.y) > 1) continue;
                var d = WildMap22(feet) - guest.map;
                if (d.sqrMagnitude > 10) continue;
                var forward = Direction(guest.heading);
                way = forward * guest.speed; origin = guest.map;
                if (Mathf.Abs(Vector2.Dot(d, forward)) < 2.5f &&
                    Mathf.Abs(Vector2.Dot(d, WildRight22(forward))) < 1.35f) return true;
            }
            return false;
        }
    }
}
