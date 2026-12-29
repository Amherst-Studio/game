#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;
using K22 = Amherst.WildKind22;
using Watch22 = System.Diagnostics.Stopwatch;

namespace Amherst
{
    // -amherstTest -detail -wild22Probe. Independent of the ordinary drive
    // harness so that it cannot steer or jump the car in the middle of a test.
    public sealed class Wild22Probe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Valley.Has("-wild22Probe")) new GameObject("Wildlife probe").AddComponent<Wild22Probe>();
        }

        IEnumerator Start()
        {
            float until = Time.realtimeSinceStartup + 180;
            while ((Homecoming.Game == null || !Homecoming.Game.WildReady22) && Time.realtimeSinceStartup < until)
                yield return null;
            var game = Homecoming.Game;
            if (game == null || !game.WildReady22)
            {
                Debug.Log("PROBE FAIL wild22 startup");
                Application.Quit(2);
                yield break;
            }
            var run = game.WildProbe22();
            while (true)
            {
                bool more;
                try { more = run.MoveNext(); }
                catch (Exception e)
                {
                    Debug.Log("PROBE FAIL wild22 " + e);
                    game.ReleaseCamera();
                    Application.Quit(2);
                    yield break;
                }
                if (!more) yield break;
                yield return run.Current;
            }
        }
    }

    public sealed partial class Homecoming
    {
        internal bool WildReady22 => ready;
        int wildFails22;
        string wildShots22;

        void WildCheck22(bool ok, string label)
        {
            if (!ok) wildFails22++;
            Debug.Log((ok ? "PROBE PASS wild22 " : "PROBE FAIL wild22 ") + label);
        }

        void WildVisitProbe22(Vector2 p, float hour = 13, int weatherNow = 0)
        {
            Valley.RequestHour(hour, true);
            Valley.RequestWeather(weatherNow, true);
            Teleport(p, 0);
            // The normal off-camera admission rule still applies. Watch the
            // sky during streaming and only turn to a group once it is live.
            var eye = data.World(p, 3);
            HoldCamera(eye, eye + Vector3.up * 6 + Vector3.forward, 45);
        }

        WildGroup22 WildPick22(K22 kind, bool crossing = false)
        {
            WildGroup22 best = null;
            float range = 118 * 118;
            foreach (var cell in wildCells22)
            {
                if (cell.tile == null) continue;
                foreach (var g in cell.groups)
                {
                    if (!g.shown || g.count == 0 || g.kind != kind || g.site.crossing != crossing) continue;
                    float d = (WildMap22(g.bodies[0].feet) - player).sqrMagnitude;
                    if (d >= range) continue;
                    range = d;
                    best = g;
                }
            }
            return best;
        }

        void WildLook22(WildGroup22 g, float range)
        {
            var b = g.bodies[0];
            var aim = b.feet + Vector3.up * (g.kind == K22.Deer ? .82f : .27f);
            var side = b.facing * new Vector3(.84f, 0, .54f);
            if (g.kind == K22.Squirrel)
            {
                var radial = (WildMap22(b.feet) - g.site.root).normalized;
                if (g.state != WildState22.Perched) radial = (radial * .35f + WildRight22(radial)).normalized;
                side = WildWorld22(radial, 0);
            }
            var eye = aim + side * range + Vector3.up * (.25f * range);
            eye.y = Mathf.Max(eye.y, data.Height(WildMap22(eye)) + .72f);
            HoldCamera(eye, aim, g.count == 1 ? 33 : 49);
        }

        void WildPicture22(string name)
        {
            if (string.IsNullOrEmpty(wildShots22) || Valley.Headless) return;
            var shot = CaptureView();
            if (!shot) { WildCheck22(false, "capture " + name); return; }
            try
            {
                File.WriteAllBytes(Path.Combine(wildShots22, "wild22-" + name + ".png"), shot.EncodeToPNG());
            }
            finally { Destroy(shot); }
        }

        bool WildGrounded22(WildGroup22 g)
        {
            if (g == null || g.count == 0) return false;
            for (int i = 0; i < g.count; i++)
            {
                var feet = g.bodies[i].feet;
                var p = WildMap22(feet);
                var tile = town.Tile(p);
                if (tile == null || WildBank22(tile, p) > -.65f || town.Paving(p) == 1 || WildWall22(p, .12f)) return false;
                float y = data.Height(p);
                if (g.kind == K22.Cat) y = town.FabricFloor(p, y + FrontDeck(p));
                else if (town.Paving(p) == 2) y += town.WalkLift(p);
                var road = data.Nearest(tile, p);
                if (road.distance < road.width || Mathf.Abs(feet.y - y) > .05f) return false;
            }
            return true;
        }

        // -wild22Probe -wild22Lights: a deer, a person and the road side by side in the player's own headlights.
        // Tells whether the coat or the beam is what burns out.
        IEnumerator WildLights22()
        {
            Valley.RequestHour(22, true); Valley.RequestWeather(0, true);
            var place = new Vector2(-1282.84f, 2653.9f);
            Teleport(place, 0);
            for (int i = 0; i < 400 && (i < 60 || town.Queued > 0); i++) yield return null;
            if (!LaneNear(player, Vector2.up, out var lane, out float along)) { WildCheck22(false, "no lane for the lights"); Application.Quit(2); yield break; }
            Teleport(lane, along); walking = false; page = 0;
            for (int i = 0; i < 90; i++) yield return null;
            var f = Direction(along); var right = WildRight22(f);
            foreach (float d in new[] { 9f, 16f, 26f })
            {
                int slot = FolkSlot();
                var stand = lane + f * d + right * 1.1f; var deer = lane + f * d - right * 1.1f;
                if (slot >= 0)
                {
                    var p = FolkMake(slot, stand, along + Mathf.PI * .5f);
                    p.jogger = false; p.act = Doing.Bus; p.state = FolkState.Standing; p.face = stand + right; p.clock = 60;
                }
                var eye = data.World(lane - f * 1.5f, 1.9f); var aim = data.World(lane + f * d, .8f);
                HoldCamera(eye, aim, d < 12 ? 46 : 30);
                for (int i = 0; i < 25; i++)
                {
                    yield return null;
                    wildDoes22.Show(this, 0, data.World(deer), Quaternion.LookRotation(new Vector3(right.x, 0, -right.y)), 1, 0, 0, 1, 0, 0, 1, d, Valley.Dt);
                }
                yield return new WaitForEndOfFrame();
                var shot = CaptureView();
                if (shot)
                {
                    float Bright(Vector3 at)
                    {
                        var v = lens.WorldToViewportPoint(at); float sum = 0;
                        for (int k = 0; k < 9; k++) sum += shot.GetPixel((int)(v.x * shot.width) + k % 3 - 1, (int)(v.y * shot.height) + k / 3 - 1).grayscale;
                        return sum / 9;
                    }
                    Debug.Log(FormattableString.Invariant($"PROBE INFO wild22 lights at {d} m: deer {Bright(data.World(deer, .8f)):F2}, person's chest {Bright(data.World(stand, 1.2f)):F2}, legs {Bright(data.World(stand, .3f)):F2}, road {Bright(data.World(lane + f * d)):F2}"));
                    File.WriteAllBytes(Path.Combine(wildShots22, "wild22-lights-" + (int)d + ".png"), shot.EncodeToPNG());
                    Destroy(shot);
                }
                if (slot >= 0) FolkRemove(slot);
            }
            var study = WildDoeStudy22(lane, along);
            while (study.MoveNext()) yield return study.Current;
            ReleaseCamera();
            Application.Quit(0);
        }

        // The doe near and far, by day and in the headlights; a run past the camera; a fall.
        IEnumerator WildDoeStudy22(Vector2 lane, float along)
        {
            var f = Direction(along); var right = WildRight22(f); var end = new WaitForEndOfFrame();
            var stand = lane + f * 24; var side = Quaternion.LookRotation(new Vector3(right.x, 0, -right.y));
            foreach (bool night in new[] { true, false })
            {
                Valley.RequestHour(night ? 22 : 15, true);
                foreach (int d in new[] { 5, 15, 40 })
                {
                    var from = stand - f * d + right * .6f;
                    HoldCamera(data.World(from, 1.5f), data.World(stand, .75f), d == 5 ? 40 : 24);
                    for (int i = 0; i < 70; i++)
                    {
                        yield return null;
                        for (int k = 0; k < 2; k++)
                            wildDoes22.Show(this, k, data.World(stand + (k == 0 ? default : f * 2.4f + right * 1.3f)), side * Quaternion.Euler(0, k * 40, 0),
                                1, 0, 0, k == 0 ? 1 : 0, 0, 0, 1, d, Valley.Dt);
                    }
                    yield return end; WildPicture22((night ? "doe-night-" : "doe-day-") + d);
                }
            }
            // Eight metres a second across the view, thirty pictures a second as in the other tests.
            var start = lane + f * 22 - right * 12; float gone = 0, phase = 0;
            HoldCamera(data.World(lane + f * 12, 1.4f), data.World(lane + f * 22, .8f), 50);
            Vector3[] was = new Vector3[4];
            var steps = new System.Collections.Generic.List<(int leg, float low, float high, float slid)>(); var legs = new[] { "Frontleg_L.002", "Frontleg_R.002", "Backleg_L.002", "Backleg_R.002" };
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                float step = 8.1f * Valley.Dt; gone += step;
                phase = Mathf.Repeat(phase + step * 6.283185f / WildDoe22.Stride(8.1f), 6.283185f);
                var at = start + right * gone; float ground = data.World(at).y;
                wildDoes22.Show(this, 0, data.World(at), side, 1, phase, 8.1f, 1, 0, 0, 1, 12, Valley.Dt);
                for (int k = 0; k < 4; k++)
                {
                    var bone = wildDoes22.Hoof(this, 0, legs[k]);
                    if (!bone) continue;
                    var toe = bone.position;
                    float height = toe.y - ground, before = was[k].y - ground;
                    if (i > 5) steps.Add((k, Mathf.Min(height, before), Mathf.Max(height, before),
                        new Vector2(toe.x - was[k].x, toe.z - was[k].z).magnitude / step));
                    was[k] = toe;
                }
                if (i >= 34 && i < 46 && i % 2 == 0) { yield return end; WildPicture22("doe-run-" + (i - 34) / 2); }
                if (gone > 24) break;
            }
            // A bone sits inside its leg, so "on the ground" is within 5 cm of the lowest that bone gets.
            var lowest = new float[4]; int grounded = 0; float worst = 0; double slip = 0;
            for (int k = 0; k < 4; k++) { lowest[k] = float.MaxValue; foreach (var one in steps) if (one.leg == k) lowest[k] = Mathf.Min(lowest[k], one.low); }
            foreach (var one in steps)
                if (one.high < lowest[one.leg] + .05f) { slip += one.slid; grounded++; worst = Mathf.Max(worst, one.slid); }
            WildCheck22(grounded >= 8, "hoof slide measured on the ground");
            Debug.Log(FormattableString.Invariant($"PROBE INFO wild22 hooves on the ground slide {slip / Math.Max(1, grounded):F2} of the way run, worst {worst:F2}, {grounded} samples, bones at {lowest[0]:F2}/{lowest[1]:F2}/{lowest[2]:F2}/{lowest[3]:F2} m"));
            for (int i = 0; i < 45; i++)
            {
                yield return null;
                wildDoes22.Show(this, 0, data.World(stand), side, 1, 0, 0, 1, 0, (i + 1) * Valley.Dt, 1, 12, Valley.Dt);
                if (i == 10 || i == 44) { yield return end; WildPicture22("doe-fall-" + i); }
            }
        }

        internal IEnumerator WildProbe22()
        {
            testing = true;
            mute = true; page = 0;
            float oldStep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30;
            wildShots22 = Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if (!string.IsNullOrEmpty(wildShots22)) Directory.CreateDirectory(wildShots22);
            var end = new WaitForEndOfFrame();
            yield return null;
            yield return null;
            WildCheck22(wildModels22 != null && (Valley.Headless || wildModels22.Ready && wildDoes22.Ready),
                "startup and pooled renderers (use -detail with -amherstTest)");
            if (wildCells22 == null) { Time.captureDeltaTime = oldStep; Application.Quit(2); yield break; }
            if (Valley.Has("-wild22Lights")) { yield return WildLights22(); yield break; }

            WildVisitProbe22(new Vector2(662, -1016));
            for (int i = 0; i < 330; i++)
            {
                yield return null;
                if (i > 80 && WildPick22(K22.Squirrel) != null && WildPick22(K22.Cat) != null && WildPick22(K22.Crow) != null) break;
            }
            var cat = WildPick22(K22.Cat);
            if (cat == null)
            {
                var g = new Vector2(663.777f, -1021.94f); float h = data.Height(g) + FrontDeck(g);
                var floors = town.WildFloors22(Cell(g)); int cats = 0;
                foreach (var cell in wildCells22) if (cell.tile != null) foreach (var one in cell.groups) if (one.kind == K22.Cat) cats++;
                Debug.Log(FormattableString.Invariant($"PROBE INFO wild22 no cat: gallery deck {FrontDeck(g):F2}, barrier {town.KerbsideBarrier(g, .3f)}, wall {WildWall22(g, .3f)}, obstruction {WildObstruction22(g, .3f, h, .58f)}, porch floors {(floors == null ? -1 : floors.Length / 3)}, cat groups loaded {cats}"));
            }
            WildCheck22(WildGrounded22(cat) && cat.site.deck > data.Height(cat.site.a) + .14f, "porch cat above grade");
            if (cat != null)
            {
                WildLook22(cat, 3);
                yield return null;
                if (!Valley.Headless) { yield return end; WildPicture22("porch"); }
            }
            var squirrel = WildPick22(K22.Squirrel);
            if (squirrel != null && squirrel.state != WildState22.Feeding)
            {
                foreach (var area in wildCells22)
                    if (area.tile != null)
                        foreach (var group in area.groups)
                            if (group.kind == K22.Squirrel && group.shown && group.count > 0 &&
                                group.state == WildState22.Feeding && group.cool <= 0) squirrel = group;
            }
            WildCheck22(WildGrounded22(squirrel), "squirrel lawn");
            if (squirrel != null)
            {
                WildLook22(squirrel, 3.5f);
                yield return null;
                if (!Valley.Headless) { yield return end; WildPicture22("lawn"); }
                bool calmSquirrel = squirrel.state == WildState22.Feeding && squirrel.cool <= 0;
                WildShot22(squirrel.site.a);
                bool froze = false, ran = false, curled = false;
                float first = 0;
                for (int i = 0; i < 165; i++)
                {
                    yield return null;
                    var b = squirrel.bodies[0];
                    if (squirrel.state == WildState22.Freeze) froze = true;
                    if (b.speed > 2) ran = true;
                    if (b.feet.y > b.b.y + .6f && (WildMap22(b.feet) - squirrel.site.root).magnitude < squirrel.site.radius + .1f)
                    {
                        float angle = Heading(WildMap22(b.feet) - squirrel.site.root) * Mathf.Rad2Deg;
                        if (first == 0) first = angle;
                        if (Mathf.Abs(Mathf.DeltaAngle(first, angle)) > 90) curled = true;
                    }
                    if (squirrel.state == WildState22.Perched) break;
                }
                WildCheck22(calmSquirrel && froze && ran && curled && squirrel.state == WildState22.Perched, "freeze, dash and spiral");
                WildLook22(squirrel, 3);
                yield return null;
                if (!Valley.Headless) { yield return end; WildPicture22("trunk"); }
            }
            WildCheck22(WildPick22(K22.Crow) != null, "crow flock");
            WildVisitProbe22(new Vector2(-398, 1650));
            for (int i = 0; i < 280; i++)
            {
                yield return null;
                if (i > 90 && WildPick22(K22.Pigeon) != null && Array.Exists(wildDogs22, dog => dog.active)) break;
            }
            bool retired = true;
            foreach (var area in wildCells22)
                if (area.tile != null && town.Tile(Origin(area.tile.cell) + Vector2.one * 72) != area.tile) retired = false;
            WildCheck22(retired && WildPick22(K22.Deer) == null && WildPick22(K22.Deer, true) == null,
                "teleport retains only resident habitat, no noon deer");
            int walker = -1;
            for (int i = 0; i < wildDogs22.Length; i++)
            {
                var dog = wildDogs22[i];
                if (!dog.active || !folks[dog.owner].alive || dog.id != folks[dog.owner].id) continue;
                if ((WildHand22(folks[dog.owner]) - dog.feet).sqrMagnitude < 5 && folkWalks.Kind(WildMap22(dog.feet)) == FolkWalks.Walk)
                { walker = i; break; }
            }
            WildCheck22(walker >= 0, "dog and owner's wrist on a public walk");
            if (walker >= 0)
            {
                var dog = wildDogs22[walker];
                HoldCamera(dog.feet + dog.facing * new Vector3(3, 1.2f, 2), dog.feet + Vector3.up * .85f, 44);
                yield return null;
                if (!Valley.Headless) { yield return end; WildPicture22("lead"); }
            }
            var flock = WildPick22(K22.Pigeon);
            if (flock == null)
            {
                WildVisitProbe22(new Vector2(-380, 1770));
                for (int i = 0; i < 230 && (i < 30 || WildPick22(K22.Pigeon) == null); i++) yield return null;
                flock = WildPick22(K22.Pigeon);
            }
            WildCheck22(flock != null && flock.count >= 3, "downtown pigeons");
            if (flock != null)
            {
                for (int i = 0; i < 390 && (flock.state != WildState22.Feeding || flock.cool > 0); i++) yield return null;
                var from = flock.bodies[0].feet;
                var originalSite = flock.site;
                int originalSeed = flock.seed;
                WildLook22(flock, 5);
                yield return null;
                if (!Valley.Headless) { yield return end; WildPicture22("common"); }
                bool settled = flock.state == WildState22.Feeding && flock.cool <= 0 && flock.count >= 3;
                WildShot22(WildMap22(from));
                bool tookOff = false, glide = false, banked = false, pictured = false;
                for (int i = 0; i < 280; i++)
                {
                    yield return null;
                    int airborne = 0;
                    for (int j = 0; j < flock.count; j++) if (flock.bodies[j].flight > .95f) airborne++;
                    if (airborne == flock.count) tookOff = true;
                    var b = flock.bodies[0];
                    if (b.flight > .95f && b.flap < .15f) glide = true;
                    if (b.feet.y > from.y + 10 && Mathf.Abs((b.facing * Vector3.right).y) > .2f) banked = true;
                    if (tookOff && !pictured && b.feet.y > from.y + 9)
                    {
                        WildLook22(flock, 8); pictured = true;
                        yield return null;
                        if (!Valley.Headless) { yield return end; WildPicture22("flight"); }
                    }
                    if (tookOff && flock.state == WildState22.Feeding) break;
                }
                WildCheck22(settled && tookOff && glide && banked, "shot flushes the whole flock, banking and gliding");
                WildCheck22(WildGrounded22(flock) && (flock.bodies[0].feet - from).magnitude > 10, "landing on a different dry patch");
                WildLook22(flock, 5);
                for (int i = 0; i < 30; i++) yield return null;
                long bytes = wildBytes22, ticks = wildTicks22;
                int frames = wildFrames22, calls = 0;
                for (int i = 0; i < 150; i++) { yield return null; calls += wildModels22.VisibleParts; }
                double mean = (wildTicks22 - ticks) * 1000.0 / Watch22.Frequency / Math.Max(1, wildFrames22 - frames);
                WildCheck22(Valley.Headless || calls > 0, "visible parts " + calls);
                WildCheck22(wildBytes22 == bytes, "steady managed bytes " + (wildBytes22 - bytes));
                WildCheck22(wildFrames22 - frames >= 149 && mean < .2, $"steady mean {mean:F4} ms");
                var returnTo = player;
                WildVisitProbe22(new Vector2(662, -1016));
                yield return null;
                WildVisitProbe22(returnTo);
                bool replayed = false;
                for (int i = 0; i < 280 && !replayed; i++)
                {
                    yield return null;
                    var area = wildCells22[WildIndex22(Cell(originalSite.a))];
                    var same = area.groups[2];
                    if (area.tile == null || same.count == 0 || same.seed != originalSeed) continue;
                    replayed = same.site.a == originalSite.a && same.site.b == originalSite.b;
                    break;
                }
                WildCheck22(replayed, "same takeoff and landing sites after reloading");
            }

            WildVisitProbe22(new Vector2(121, -933), 12, 2);
            for (int i = 0; i < 180 && (i < 20 || WildPick22(K22.Chicken) == null); i++) yield return null;
            var hens = WildPick22(K22.Chicken);
            WildCheck22(WildGrounded22(hens) && WildFarm22(hens.site.a) && WildFarm22(hens.site.b) && Valley.Rain > 0,
                "Tillson poultry yard in rain");
            if (hens != null)
            {
                WildLook22(hens, 4);
                yield return null;
                if (!Valley.Headless) { yield return end; WildPicture22("yard"); }
            }
            WildVisitProbe22(new Vector2(153, 548));
            for (int i = 0; i < 220 && (i < 30 || WildPick22(K22.Goose) == null); i++) yield return null;
            var geese = WildPick22(K22.Goose);
            if (geese == null)
            {
                WildVisitProbe22(new Vector2(-3421, 5566));
                for (int i = 0; i < 220 && (i < 30 || WildPick22(K22.Goose) == null); i++) yield return null;
                geese = WildPick22(K22.Goose);
            }
            WildCheck22(geese != null && WildMeadow22(town.Tile(geese.site.a), geese.site.a), "geese at field or shore");
            if (geese != null)
            {
                for (int i = 0; i < 510 && (geese.state != WildState22.Feeding || geese.cool > 0); i++) yield return null;
                WildLook22(geese, 9);
                yield return null;
                if (!Valley.Headless) { yield return end; WildPicture22("geese"); }
                // Move the parked car near the flock without rebuilding it.
                player = parked = WildMap22(geese.bodies[0].feet) - Vector2.right * 25;
                heading = parkedHeading = Mathf.PI * .5f;
                bool onGround = geese.count >= 3 && geese.state == WildState22.Feeding && geese.cool <= 0;
                castTaps.Add(Key.E);
                yield return null;
                castTaps.Remove(Key.E);
                bool horn = rag10HornWait > 0 && geese.bodies[0].flight == 0;
                for (int i = 0; i < 55 && geese.bodies[0].flight < .8f; i++) yield return null;
                WildCheck22(onGround && horn && geese.bodies[0].flight >= .8f, "parked horn flushes geese");
            }

            var notice = new WildNotice22 { closest = float.PositiveInfinity };
            WildApproach22(ref notice, Vector2.right * 10, 1.5f, Vector2.right, true, false, false, false);
            bool calm = !notice.alarm;
            WildApproach22(ref notice, Vector2.right * 10, 3.8f, Vector2.right, true, false, false, false);
            WildCheck22(calm && notice.alarm, "runner at ten metres, walker only watched");
            notice = default;
            WildApproach22(ref notice, Vector2.right * 30, 24, Vector2.right, false, false, true, true);
            WildCheck22(notice.beam && notice.unsafeRoad, "late approach is unsafe for crossing");

            // Another car within 19 m vetoes the early crossing during the freeze.
            trafficNone = true;
            ResetTraffic();
            PublishCars();
            WildGroup22 doe = null;
            var approaches = new[] { new Vector2(-2029.37f, 4580.90f), new Vector2(-4561.39f, -4486.34f),
                new Vector2(-3473.59f, -839.59f) };
            foreach (var at in approaches)
            {
                WildVisitProbe22(at, 21);
                for (int i = 0; i < 350; i++)
                {
                    yield return null;
                    doe = WildPick22(K22.Deer, true);
                    if (doe != null && doe.state == WildState22.Feeding && doe.cool <= 0) break;
                    doe = null;
                }
                if (doe != null) break;
            }
            WildCheck22(WildGrounded22(doe) && Valley.Night > .5f, "night deer at a rural crossing");
            if (doe != null)
            {
                WildLook22(doe, 6);
                yield return null;
                if (!Valley.Headless) { yield return end; WildPicture22("verge"); }
                var tile = town.Tile(doe.site.a);
                var road = data.Nearest(tile, (doe.site.a + doe.site.b) * .5f);
                var axis = Direction(road.heading);
                var approach = data.Nearest(town.Tile(road.point - axis * 52), road.point - axis * 52);
                ParkPhysics();
                player = parked = approach.point;
                heading = parkedHeading = Heading(road.point - player);
                speed = 11;
                // The calm crossing in good time; the runners have their own probe.
                doe.nerve = 1; doe.mind = WildMind22.Open; wildDashNext22 = float.MaxValue;
                Engage();
                bool lit = false, froze = false, bounded = false, entered = false;
                float warning = 0;
                for (int i = 0; i < 140; i++)
                {
                    yield return null;
                    var b = doe.bodies[0];
                    if (doe.notice.beam) lit = true;
                    if (doe.state == WildState22.Freeze && b.alert > .85f && b.speed < .12f) froze = true;
                    if (doe.state == WildState22.Moving && b.speed > 4) bounded = true;
                    if (!entered) warning += Valley.Dt;
                    var feet = WildMap22(b.feet);
                    var lane = data.Nearest(town.Tile(feet), feet);
                    if (lane.distance < lane.width) { entered = true; break; }
                }
                WildCheck22(lit && froze && bounded, "headlight freeze and bound");
                wildDashNext22 = 0;
                if (!entered) Debug.Log($"PROBE NOTE wild22 at {road.point}, feet {WildMap22(doe.bodies[0].feet)}, crossing {doe.site.crossing}, mind {doe.mind}, blocked {doe.blocked}, speed {speed}");
                WildCheck22(entered && warning > 1.2f, $"crossing warning {warning:F2} s");
                if (entered)
                {
                    // A controlled intercept with the real driven chassis,
                    // at a known speed and bearing. No synthetic damage call.
                    ParkPhysics();
                    var hit = WildMap22(doe.bodies[0].feet);
                    player = parked = hit - axis * (shellShift + shellLength * .5f);
                    heading = parkedHeading = road.heading;
                    speed = 14;
                    Engage();
                    int dents = crash8DentHits;
                    float depth = Crash8Deepest;
                    WildLook22(doe, 6);
                    yield return null;
                    WildCheck22(doe.struck > 0 && speed < 13.5f && crash8DentHits > dents, "impact slows the chassis and queues a dent");
                    for (int i = 0; i < 3; i++) yield return null;
                    WildCheck22(doe.bodies[0].impact > .5f, "brief stumble");
                    if (!Valley.Headless) { yield return end; WildPicture22("crossing"); }
                    ParkPhysics();
                    speed = 0;
                    for (int i = 0; i < 40; i++) yield return null;
                    WildCheck22(Crash8Deepest > depth, $"panel deformation {Crash8Deepest:F4} m");
                    WildCheck22(doe.bodies[0].impact == 0 && crash8DentHits == dents + 1, "one brief impact");
                }
            }
            double average = wildTicks22 * 1000.0 / Watch22.Frequency / Math.Max(1, wildFrames22);
            WildCheck22(!wildFault22 && wildFrames22 > 200 && average < .2,
                $"whole tour {average:F4} ms mean over {wildFrames22} frames, {wildBytes22} managed bytes");
            ReleaseCamera();
            Time.captureDeltaTime = oldStep;
            WildCheck22(wildModels22?.Exhausted==false,"all animal parts fit in the pools");
            Debug.Log(wildFails22 == 0 ? "PROBE PASS wild22 complete" : "PROBE FAIL wild22 total " + wildFails22);
            Application.Quit(wildFails22 == 0 ? 0 : 2);
        }
    }
}
#endif
