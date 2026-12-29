using System;
using UnityEngine;
using static Amherst.WorldData;
using K22 = Amherst.WildKind22;
using Watch22 = System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // 3 x 3 cells. Slot 0/1 lawns, 2 local flock, 3 geese, 4 porch,
        // 5 woodland, 6 rural crossing, 7 poultry. No save or scene objects.
        const int WildSlots22 = 8;
        sealed class WildCell22
        {
            public Tile tile;
            public readonly WildGroup22[] groups = new WildGroup22[WildSlots22];
            public WildCell22()
            {
                for (int i = 0; i < groups.Length; i++) groups[i] = new WildGroup22();
            }
        }

        static readonly bool wildMeasure22 = Valley.Probe("-wild22Probe");
        WildModels22 wildModels22;
        WildDoe22 wildDoes22;
        WildCell22[] wildCells22;
        WildDog22[] wildDogs22;
        int wildNext22, wildOwner22, wildFrames22;
        long wildTicks22, wildBytes22, wildDebt22;
        bool wildFault22;

        void WildBoot22()
        {
            wildCells22 = new WildCell22[9];
            for (int i = 0; i < wildCells22.Length; i++) wildCells22[i] = new WildCell22();
            wildDogs22 = new WildDog22[8];
            wildSolids22 = new Solid8Shape[64];
            wildSignals22 = new WildSignals22();
            wildModels22 = new WildModels22();
            wildDoes22 = new WildDoe22();
            Debug.Log("AMHERST wild22 ready: 8 species, 9 streamed cells");
        }

        void WildDispose22()
        {
            wildModels22?.Dispose();
            wildModels22 = null;
            wildDoes22?.Dispose();
            wildDoes22 = null;
            wildCells22 = null;
            wildDogs22 = null;
            wildSolids22 = null;
            wildSignals22 = null;
        }

        void WildReset22()
        {
            if (wildCells22 == null) return;
            // Recover can put the player only a metre away. Keep the
            // animals on retained blocks through that camera cut. The next
            // stream pass compares actual tile identities, including reuse
            // of the same cell coordinates after a long jump.
            if ((Valley.PlayerMap - player).sqrMagnitude > 144 * 144)
            {
                foreach (var cell in wildCells22) cell.tile = null;
                Array.Clear(wildDogs22, 0, wildDogs22.Length);
            }
            Array.Clear(wildSignals22.sounds, 0, wildSignals22.sounds.Length);
            Array.Clear(wildSignals22.horns, 0, wildSignals22.horns.Length);
            wildDebt22 = wildOwner22 = wildNext22 = 0;
        }

        static int WildIndex22(Vector2Int key) => ((key.x % 3 + 3) % 3) + 3 * ((key.y % 3 + 3) % 3);

        void WildStream22()
        {
            var centre = Cell(player);
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                var key = centre + new Vector2Int(x, y);
                var cell = wildCells22[WildIndex22(key)];
                var tile = town.Tile(Origin(key) + Vector2.one * 72);
                if (cell.tile == tile) continue;
                cell.tile = tile;
                for (int i = 0; i < WildSlots22; i++)
                {
                    var g = cell.groups[i];
                    g.Clear();
                    g.seed = unchecked(key.x * 73856093 ^ key.y * 19349663 ^ i * 83492791);
                    g.kind = i < 2 ? K22.Squirrel :
                        i == 2 ? (DistrictOf(Origin(key) + Vector2.one * 72) == Valley.District.Downtown ? K22.Pigeon : K22.Crow) :
                        i == 3 ? K22.Goose : i == 4 ? K22.Cat : i < 7 ? K22.Deer : K22.Chicken;
                    g.daring = i == 6 && Valley.Hash01(g.seed, 77) < .35f;
                    g.nerve = i == 6 ? .3f + .3f * Valley.Hash01(g.seed, 78) : 0;
                    g.done = tile?.pixels == null || (i == 7 && key != Cell(wildYard22)) ||
                        (i == 6 && tile.roadIds.Length == 0);
                }
            }
        }

        static WildBody22 WildPose22(Vector3 a, Vector3 b, int seed, Quaternion facing)
        {
            float variation = Valley.Hash01(seed, 96);
            return new WildBody22 { a = a, b = b, feet = a, facing = facing, offset = variation,
                phase = variation * 6.283185f, alert = variation };
        }

        // Give each flock two confirmed landing patches. Stagger birds
        // along and across the course so even the geese can open both wings.
        bool WildFlock22(Tile tile, WildGroup22 g, int seed)
        {
            bool goose = g.kind == K22.Goose, hen = g.kind == K22.Chicken, pigeon = g.kind == K22.Pigeon;
            var p = hen ? wildYard22 + Vector2.up * (Valley.Hash01(seed) * 2 - 1) : WildSample22(tile.cell, seed);
            var dir = hen ? Vector2.right : Direction(Valley.Hash01(seed, 8) * 6.283185f);
            if (hen) p -= dir * 2;
            var q = p + dir * (hen ? 4 : goose ? 20 : 14);
            if (Cell(q) != tile.cell) return false;
            if (goose && (!WildMeadow22(tile, p) || !WildMeadow22(tile, q))) return false;
            if (!hen && !pigeon && (!WildGreen22(tile.At(p)) || !WildGreen22(tile.At(q)))) return false;
            if (pigeon && DistrictOf(p) != Valley.District.Downtown) return false;
            if (!hen && Mathf.Abs(data.Height(p) - data.Height(q)) > 3) return false;
            int count = hen ? 3 : 3 + Valley.HashInt(g.seed, 3);
            float separation = goose ? 2.25f : hen ? .83f : 1.04f;
            var right = WildRight22(dir);
            for (int i = 0; i < count; i++)
            {
                float side = (i + 1) / 2 * (i % 2 == 0 ? 1 : -1);
                var spread = (right * side - dir * (.58f * Mathf.Abs(side) + .32f * Valley.Hash01(seed, i))) * separation;
                var a = p + spread; var b = q + spread;
                if (hen)
                {
                    if (!WildFarm22(a) || !WildFarm22(b) || !WildPath22(tile, a, b, .23f)) return false;
                }
                else
                {
                    float r = goose ? .69f : .31f;
                    if (!WildClear22(tile, a, r, pigeon) || !WildClear22(tile, b, r, pigeon)) return false;
                    if (town.WildTrunks22(tile.cell, a, a + dir * 2, r) ||
                        town.WildTrunks22(tile.cell, b, b - dir * 2, r)) return false;
                    // Also reserve the low approach to both ends, in either
                    // direction. The middle of the loop is above roof level.
                    if (WildWall22(a + dir * 1.6f, r + 1) || WildWall22(b - dir * 1.6f, r + 1)) return false;
                    if (WildWall22(a + dir * 4, r + 1.5f) || WildWall22(b - dir * 4, r + 1.5f)) return false;
                }
                var first = data.World(a, town.Paving(a) == 2 ? town.WalkLift(a) : 0);
                var last = data.World(b, town.Paving(b) == 2 ? town.WalkLift(b) : 0);
                g.bodies[i] = WildPose22(first, last, seed + i, WildFace22(dir) *
                    Quaternion.Euler(0, 110 * Valley.Hash01(seed, 100 + i) - 55, 0));
            }
            g.site = new WildSite22 { a = p, b = q };
            g.count = count;
            return true;
        }

        bool WildPlace22(WildCell22 cell, int slot, WildGroup22 g)
        {
            var tile = cell.tile;
            int attempt = g.attempts++;
            int seed = g.seed ^ (attempt * 13933);
            WildSite22 site;
            switch (g.kind)
            {
                case K22.Squirrel:
                    if (!WildLawn22(tile, seed, out site)) return false;
                    var other = cell.groups[1 - slot];
                    if (other.count > 0 && (other.site.root - site.root).sqrMagnitude < 20 * 20) return false;
                    break;
                case K22.Cat:
                    if (!WildPorch22(tile, g.seed, attempt, out site)) return false;
                    break;
                case K22.Deer:
                    if (!WildBrowse22(tile, seed, slot == 6, out site)) return false;
                    break;
                default: return WildFlock22(tile, g, seed);
            }
            g.site = site;
            var feet = g.kind == K22.Cat ? WildWorld22(site.a, site.deck) : data.World(site.a);
            g.bodies[0] = WildPose22(feet, data.World(site.b), seed, WildFace22(site.b - site.a));
            g.count = 1;
            if (g.kind == K22.Deer && slot == 6) WildFollowers22(tile, g, seed);
            return true;
        }

        // Most deer come out at dusk. In the fall some cross in broad daylight.
        static bool WildHours22(WildGroup22 g)
        {
            var kind = g.kind;
            if (kind == K22.Deer) return g.daring || Valley.Dusk > .12f || Valley.Night > .1f;
            return kind == K22.Cat || Valley.Night < .62f;
        }

        // Amortize candidate and path tests, including slow individual
        // queries. Pay an overrun out of the next frame's search budget.
        void WildSurvey22()
        {
            long budget = Watch22.Frequency / 24000;
            if (wildDebt22 >= budget) { wildDebt22 -= budget; return; }
            long start = Watch22.GetTimestamp();
            int jobs = wildCells22.Length * WildSlots22;
            for (int walked = 0; walked < jobs; walked++)
            {
                int index = wildNext22;
                wildNext22 = (wildNext22 + 1) % jobs;
                var cell = wildCells22[index / WildSlots22];
                if (cell.tile == null) continue;
                int slot = index % WildSlots22;
                var g = cell.groups[slot];
                if (g.done || !WildHours22(g)) continue;
                // The first attempt includes the authored gallery, which
                // exists even before record-house meshes are published.
                if (g.kind == K22.Cat && g.attempts > 0)
                {
                    if (!town.FabricFloorsReady(cell.tile.cell)) continue;
                    var floors = town.WildFloors22(cell.tile.cell);
                    if (floors == null || g.attempts * 36 >= floors.Length + 36)
                    { g.done = true; continue; }
                }
                g.done = WildPlace22(cell, slot, g) || g.attempts >= 64;
                if (Watch22.GetTimestamp() - start + wildDebt22 >= budget) break;
            }
            wildDebt22 = Math.Max(0, wildDebt22 + Watch22.GetTimestamp() - start - budget);
        }

        void WildVisit22(WildGroup22 g, float dt)
        {
            var centre = g.bodies[0].feet;
            float d2 = Valley.CamDistance2(centre);
            bool deer = g.kind == K22.Deer;
            float far = deer ? 131 : g.Birds ? 110 : 94;
            if (g.state == WildState22.Feeding && d2 > (far + 12) * (far + 12) &&
                (WildMap22(centre) - player).sqrMagnitude > 135 * 135)
            {
                g.shown = false;
                // It fled from its crossing: next time the place has its deer again.
                if (g.nerve > 0 && !g.site.crossing) g.Clear();
                return;
            }
            bool awake = WildHours22(g);
            if (!awake || !g.shown)
            {
                bool seen = Valley.Visible(centre, g.Birds ? 10 : 3);
                if (!awake && (!seen || d2 > (far + 9) * (far + 9))) g.shown = false;
                if (awake && !g.shown && (!seen || d2 >= 82 * 82))
                { g.shown = true; g.reveal = seen ? 0 : 1; }
            }
            if (!awake && !g.shown && g.state == WildState22.Feeding) return;
            // Camera admission controls drawing only. Off-camera groups can
            // still respond to a second player approaching from behind.
            WildStep22(g, town.RoadTime, dt);
            if (deer && WildCleared22(g)) return;
            if (!g.shown) return;
            g.reveal = Mathf.Min(1, g.reveal + dt * 2.5f);
            if (Valley.Headless) return;
            for (int i = 0; i < g.count; i++)
            {
                ref var b = ref g.bodies[i];
                float gap = Valley.CamDistance2(b.feet);
                if (gap > far * far || !Valley.Visible(b.feet, 2.3f)) continue;
                float scale = WildEase22(g.reveal) * WildEase22((far - Mathf.Sqrt(gap)) / (deer ? 30 : 26));
                if (deer)
                {
                    wildDoes22.Show(g, i, b.feet, b.facing, scale * (.945f + b.offset * .11f), b.phase, b.speed, b.alert, b.impact,
                        b.down, b.roll, Mathf.Sqrt(gap), dt);
                    continue;
                }
                wildModels22.Add(g.kind, b.feet, b.facing, scale * (.945f + b.offset * .11f),
                    b.phase, b.speed, b.alert, b.flight, b.flap, impact: b.impact, owner129:g, index129:i);
            }
        }

        void WildLate22(float dt)
        {
            if (wildFault22) return;
            try
            {
                if (wildModels22 == null) WildBoot22();
                long start = wildMeasure22 ? Watch22.GetTimestamp() : 0;
                long before = wildMeasure22 ? GC.GetAllocatedBytesForCurrentThread() : 0;
                WildStream22();
                if (dt > 0) WildSurvey22();
                WildListen22(dt);
                foreach (var cell in wildCells22)
                    if (cell.tile != null)
                        foreach (var g in cell.groups)
                            if (g.count > 0) WildVisit22(g, dt);
                WildInRoads22();
                WildDogs22(wildDogs22, wildModels22, dt, ref wildOwner22);
                wildModels22.Flush();
                wildDoes22.Flush();
                if (wildMeasure22)
                {
                    wildTicks22 += Watch22.GetTimestamp() - start;
                    wildBytes22 += GC.GetAllocatedBytesForCurrentThread() - before;
                    wildFrames22++;
                }
            }
            catch (Exception error)
            {
                wildFault22 = true;
                FeatureFault22("wild22",error);
                WildDispose22();
            }
        }
    }
}
