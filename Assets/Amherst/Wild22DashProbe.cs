#if AMHERST_TESTS
using System;
using System.Collections;
using UnityEngine;
using static Amherst.WorldData;
using K22 = Amherst.WildKind22;

namespace Amherst
{
    // -amherstTest -detail -dash22Probe. Counts the crossings along country roads, then drives at deer that are set to run,
    // to stay, and to run at different speeds, and measures how much time the driver has.
    public sealed class Wild22DashProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Valley.Has("-dash22Probe")) new GameObject("Deer probe").AddComponent<Wild22DashProbe>();
        }

        IEnumerator Start()
        {
            float until = Time.realtimeSinceStartup + 180;
            while ((Homecoming.Game == null || !Homecoming.Game.WildReady22) && Time.realtimeSinceStartup < until) yield return null;
            var game = Homecoming.Game;
            if (game == null || !game.WildReady22) { Debug.Log("PROBE FAIL dash22 startup"); Application.Quit(2); yield break; }
            var run = game.DashProbe22();
            while (true)
            {
                bool more;
                try { more = run.MoveNext(); }
                catch (Exception e) { Debug.Log("PROBE FAIL dash22 " + e); game.ReleaseCamera(); Application.Quit(2); yield break; }
                if (!more) yield break;
                yield return run.Current;
            }
        }
    }

    public sealed partial class Homecoming
    {
        int dashFails22;
        void DashCheck22(bool ok, string label)
        {
            if (!ok) dashFails22++;
            Debug.Log((ok ? "PROBE PASS dash22 " : "PROBE FAIL dash22 ") + label);
        }

        IEnumerator DashDrive22(WildGroup22 doe, float pace, bool brake, string shot, float[] result)
        {
            // result: 0 entered the lane, 1 car's seconds to the deer then, 2 downed or struck, 3 seconds stood in the road, 4 fastest step
            Array.Clear(result, 0, result.Length);
            var tile = town.Tile(doe.site.a);
            var road = data.Nearest(tile, (doe.site.a + doe.site.b) * .5f);
            var axis = Direction(road.heading);
            float back = Mathf.Max(75, pace * 5);
            var from = data.Nearest(town.Tile(road.point - axis * back) ?? tile, road.point - axis * back);
            ParkPhysics();
            player = parked = from.point;
            heading = parkedHeading = Heading(road.point - player);
            speed = pace;
            Engage();
            ReleaseCamera();
            var end = new WaitForEndOfFrame();
            bool shotTaken = false, react = false;
            float seen = 0;
            for (int i = 0; i < 420; i++)
            {
                yield return null;
                var b = doe.bodies[0];
                var at = WildMap22(b.feet);
                float ahead = Vector2.Dot(at - player, Direction(heading));
                var lane = data.Nearest(town.Tile(at), at);
                bool inRoad = lane.distance < lane.width;
                if (inRoad && result[0] == 0) { result[0] = 1; result[1] = ahead / pace; }
                if (inRoad && b.down <= 0 && b.speed < 1) result[3] += Valley.Dt;
                result[4] = Mathf.Max(result[4], b.speed);
                if (doe.state == WildState22.Moving) seen += Valley.Dt;
                if (doe.struck > 0 || b.down > 0) result[2] = 1;
                // The driver: keeps the pace, and if asked brakes .7 s after the deer starts.
                react |= brake && seen > .7f;
                if (!react && result[2] == 0 && motoring && !chassis.isKinematic)
                {
                    var flat = chassis.rotation * Vector3.forward * pace;
                    chassis.linearVelocity = new Vector3(flat.x, chassis.linearVelocity.y, flat.z);
                }
                else if (react && motoring && !chassis.isKinematic)
                    chassis.linearVelocity = Vector3.MoveTowards(chassis.linearVelocity, new Vector3(0, chassis.linearVelocity.y, 0), 8 * Valley.Dt);
                if (!shotTaken && shot != null && result[0] > 0 && ahead < 13 && !Valley.Headless)
                { shotTaken = true; yield return end; WildPicture22(shot); }
                if (shot != null && b.down > .9f && result[5] == 0 && !Valley.Headless)
                { result[5] = 1; yield return end; WildPicture22(shot + "-down"); }
                if (i > 90 && ahead < -12 && doe.state != WildState22.Moving) break;
            }
            ParkPhysics();
            speed = 0;
        }

        internal IEnumerator DashProbe22()
        {
            wildShots22 = Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if (string.IsNullOrEmpty(wildShots22)) wildShots22 = TestFolder;
            System.IO.Directory.CreateDirectory(wildShots22);
            float oldStep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1 / 30f;
            // How many crossings are there along the country roads?
            var starts = new[] { new Vector2(-2029.37f, 4580.90f), new Vector2(-4561.39f, -4486.34f), new Vector2(-3473.59f, -839.59f),
                new Vector2(964, 5574), new Vector2(-518, -2329), new Vector2(2300, 1200), new Vector2(1800, -2600), new Vector2(-2400, 1200) };
            int places = 0, sites = 0, deer = 0, day = 0;
            var good = new Vector2[8]; int kept = 0;
            foreach (var start in starts)
            for (int hop = 0; hop < 2; hop++)
            {
                var at = start + new Vector2(hop * 430, hop * 120);
                WildVisitProbe22(at, 21);
                for (int i = 0; i < 260; i++) yield return null;
                places++;
                foreach (var cell in wildCells22)
                {
                    if (cell.tile == null) continue;
                    var g = cell.groups[6];
                    if (g.count == 0 || !g.site.crossing) continue;
                    sites++; deer += g.count; if (g.daring) day++;
                    if (kept < good.Length && hop == 0) { // From the trees behind it: whoever stands beside a deer only sees it run.
                        good[kept++] = g.site.a - (g.site.b - g.site.a).normalized * 55; }
                }
            }
            Debug.Log($"AMHERST dash22 {places} places (432 m square each): {sites} crossings, {deer} deer, {day} also by day");
            DashCheck22(sites >= places / 3, $"crossings are common enough: {sites} in {places} places");
            DashCheck22(deer > sites, $"some come in groups: {deer} deer at {sites} crossings");

            // Only the scripted approach should set the deer's clock or hit the driver.
            trafficNone = true;
            ResetTraffic();
            PublishCars();
            var r = new float[6];
            int ran = 0, tried = 0, hits = 0, avoided = 0, braked = 0, stood = 0; float shortest = 99, longest = 0, fast = 0;
            var paces = new[] { 11f, 14f, 18f, 22f };
            for (int k = 0; k < 12 && kept > 0; k++)
            {
                WildVisitProbe22(good[k % kept], 21);
                WildGroup22 doe = null;
                for (int i = 0; i < 320 && doe == null; i++)
                {
                    yield return null;
                    var near = WildPick22(K22.Deer, true);
                    if (near != null && near.state == WildState22.Feeding && near.cool <= 0 && i > 60) doe = near;
                }
                if (doe == null) { Debug.Log("AMHERST dash22 no deer at " + good[k % kept]); continue; }
                doe.nerve = 1; doe.mind = WildMind22.Open; wildDashNext22 = 0;
                int before = wildDashes22;
                bool brake = k % 2 == 1;
                var run = DashDrive22(doe, paces[k % 4], brake, "dash-" + k, r);
                while (run.MoveNext()) yield return run.Current;
                tried++;
                if (wildDashes22 > before) ran++;
                if (r[0] > 0) { shortest = Mathf.Min(shortest, r[1]); longest = Mathf.Max(longest, r[1]); }
                if (r[2] > 0) hits++;
                if (brake) { braked++; if (r[2] == 0) avoided++; }
                if (r[3] > .3f) stood++;
                fast = Mathf.Max(fast, r[4]);
                Debug.Log($"AMHERST dash22 run {k}: {paces[k % 4]} m/s {(brake ? "brakes" : "holds")} dashed {wildDashes22 > before} in lane {r[0]} with {r[1]:F2} s left, hit {r[2]}, stood {r[3]:F1} s, top {r[4]:F1} m/s, group {doe.count}");
            }
            DashCheck22(tried >= 8 && ran >= tried * 2 / 3, $"deer run in front of the car: {ran} of {tried}");
            DashCheck22(shortest > .2f && longest < 3.2f && longest > shortest + .3f, $"seconds left when it is in the lane: {shortest:F2} to {longest:F2}");
            DashCheck22(hits > 0 && hits < tried, $"some are hit, not all: {hits} of {tried}");
            DashCheck22(avoided * 2 >= braked && braked > 0, $"braking after .7 s helps: {avoided} of {braked} without a hit");
            DashCheck22(fast < 13, $"no jump in speed: at most {fast:F1} m/s");
            Debug.Log($"AMHERST dash22 stood in the road {stood}, downed {wildDowned22}, hit by town cars {wildTownHits22}");

            // One that stays: nerve 0 and the roll of an early one taken away.
            int crossed = 0, stays = 0;
            for (int k = 0; k < 4 && kept > 0; k++)
            {
                WildVisitProbe22(good[k % kept], 21);
                WildGroup22 doe = null;
                for (int i = 0; i < 320 && doe == null; i++)
                {
                    yield return null;
                    var near = WildPick22(K22.Deer, true);
                    if (near != null && near.state == WildState22.Feeding && near.cool <= 0 && i > 60) doe = near;
                }
                if (doe == null) continue;
                doe.nerve = -1; doe.mind = WildMind22.Open;
                var run = DashDrive22(doe, 14, false, null, r);
                while (run.MoveNext()) yield return run.Current;
                stays++; if (r[0] > 0) crossed++;
            }
            DashCheck22(stays > 0 && crossed == 0, $"a wary deer stays off the road: {crossed} of {stays} crossed");
            DashCheck22(!wildFault22, "no fault");
            ReleaseCamera();
            Time.captureDeltaTime = oldStep;
            Debug.Log(dashFails22 == 0 ? "PROBE PASS dash22 complete" : "PROBE FAIL dash22 total " + dashFails22);
            Application.Quit(dashFails22 == 0 ? 0 : 2);
        }
    }
}
#endif
