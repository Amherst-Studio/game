using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal static bool WildField22(Vector2 p) => MownField(p);

        // Ask the final grove, after the driveway, wire and porch cuts. A brush
        // substitute has no trunk. Leave the small, breakable saplings alone.
        internal bool WildTree22(Vector2Int key, int seed, out Vector2 root, out float radius)
        {
            root = default;
            radius = 0;
            if (!active.TryGetValue(key, out var block) || block.grove.Count == 0) return false;
            var tree = block.grove[Valley.HashInt(seed, block.grove.Count)];
            if (tree.brushRange > 0 || (uint)tree.species >= 18) return false;
            var m = tree.pose;
            root = new Vector2(m.m03, -m.m23);
            radius = Canopy.Radius[tree.species] * new Vector2(m.m00, m.m20).magnitude;
            return radius >= .095f && Canopy.Heights[tree.species] * m.m11 >= 5 && WorldData.Cell(root) == key;
        }

        internal Vector3[] WildFloors22(Vector2Int key) =>
            fabricLive.TryGetValue(key, out var live) ? live.floors : null;

        // A route can be found before the car's local collider ring gets
        // here. Check the actual trunks in the streamed grove once per path.
        internal bool WildTrunks22(Vector2Int key, Vector2 a, Vector2 b, float margin, Vector2? own = null)
        {
            if (!active.TryGetValue(key, out var block)) return true;
            var span = b - a;
            float inverse = 1 / Mathf.Max(.0001f, span.sqrMagnitude);
            var min = Vector2.Min(a, b) - Vector2.one * (margin + 1);
            var max = Vector2.Max(a, b) + Vector2.one * (margin + 1);
            var grove = block.grove;
            for (int i = 0; i < grove.Count; i++)
            {
                var m = grove[i].pose;
                if (m.m03 < min.x || m.m03 > max.x || -m.m23 < min.y || -m.m23 > max.y) continue;
                var t = grove[i];
                if (t.brushRange > 0 || (uint)t.species >= 18) continue;
                var root = new Vector2(m.m03, -m.m23);
                if (own.HasValue && (root - own.Value).sqrMagnitude < .01f) continue;
                float r = margin + Canopy.Radius[t.species] * new Vector2(m.m00, m.m20).magnitude;
                var d = root - a;
                if ((d - span * Mathf.Clamp01(Vector2.Dot(d, span) * inverse)).sqrMagnitude < r * r) return true;
            }
            return false;
        }
    }

    public sealed partial class Homecoming
    {
        // Each route stays within one resident tile. No mesh, floor triangle,
        // or borrowed pixel array is kept after the placement query.
        struct WildSite22
        {
            public Vector2 a, b, root;
            public float radius, deck;
            public bool crossing;
        }

        static bool WildWoods22(Color32 c) => c.a == 9 || c.a == 10 || c.a == 13;
        static bool WildGreen22(Color32 c) => c.a != 2 && c.g >= c.r && c.g > 1.32f * c.b;
        static Vector2 WildRight22(Vector2 d) => new Vector2(-d.y, d.x);
        static Vector3 WildWorld22(Vector2 p, float h) => new Vector3(p.x, h, -p.y);
        static Vector2 WildMap22(Vector3 p) => new Vector2(p.x, -p.z);
        static Vector2 WildSample22(Vector2Int key, int seed) => Origin(key) + Vector2.one * 9 +
            new Vector2(Valley.Hash01(seed, 1), Valley.Hash01(seed, 2)) * (Size - 18);

        Solid8Shape[] wildSolids22;

        // The same signed bank profile as Shoreline, including the campus
        // pond and Puffer's Pond which are outside the reservoir atlas.
        static float WildBank22(Tile tile, Vector2 p)
        {
            var bank = tile.bank;
            if (bank == null) return -100;
            var local = (p - Origin(tile.cell)) / 3;
            int x = Mathf.Clamp((int)local.x, 0, 47), y = Mathf.Clamp((int)local.y, 0, 47);
            int k = x + 49 * y;
            return Mathf.Lerp(Mathf.Lerp(bank[k].x, bank[k + 1].x, local.x - x),
                Mathf.Lerp(bank[k + 49].x, bank[k + 50].x, local.x - x), local.y - y);
        }
        bool WildObstruction22(Vector2 p, float radius, float feet, float high, Vector2? ownTree = null)
        {
            if (solid8 == null) return false;
            wildSolids22 ??= new Solid8Shape[64];
            int n = solid8.Query(p, radius, wildSolids22);
            bool blocked = n == wildSolids22.Length;
            for (int i = 0; i < n; i++)
            {
                var s = wildSolids22[i];
                wildSolids22[i] = null;
                if (s.y1 <= feet + .045f || s.y0 >= feet + high) continue;
                if (ownTree.HasValue && s.source == Solid8Source.Tree && (s.c - ownTree.Value).sqrMagnitude < .01f) continue;
                if (s.Distance(p, out _) < radius) blocked = true;
            }
            return blocked;
        }

        // The solid hash only covers the near ring. Check footprints too,
        // including pieces of houses owned by a neighbouring block.
        bool WildWall22(Vector2 p, float radius, Vector2? ownTree = null)
        {
            var key = Cell(p);
            var local = p - Origin(key);
            for (int y = local.y < 32 ? -1 : 0; y <= (local.y > Size - 32 ? 1 : 0); y++)
            for (int x = local.x < 32 ? -1 : 0; x <= (local.x > Size - 32 ? 1 : 0); x++)
            {
                var houses = town.Houses(key + new Vector2Int(x, y));
                if (houses == null) continue;
                for (int j = 0; j < houses.Count; j++)
                {
                    var f = houses[j];
                    if (ownTree.HasValue && f.half.x < .7f && (f.center - ownTree.Value).sqrMagnitude < .01f) continue;
                    if (f.Contains(p, radius, true)) return true;
                }
            }
            return false;
        }

        bool WildClear22(Tile tile, Vector2 p, float r, bool pavement = false, int crossRoad = -1, Vector2? ownTree = null)
        {
            // Deer and everything else wild keep out of the gangs' yards.
            for (int y = 0; y < 2; y++)
            {
                var d = p - Factions28Page.Centre[y];
                if (Mathf.Abs(d.x) <= Factions28Page.Half.x && Mathf.Abs(d.y) <= Factions28Page.Half.y) return false;
            }
            if (!Heist29Page.Clear(p)) return false;
            if (Cell(p) != tile.cell || tile.pixels == null || WildBank22(tile, p) > -1.5f || tile.At(p).a == 21) return false;
            int paving = town.Paving(p);
            var road = data.Nearest(tile, p);
            bool crossing = crossRoad >= 0 && road.id == crossRoad && road.distance <= road.width + 1.6f;
            if (!crossing && (paving == 1 || (!pavement && paving == 2) || tile.At(p).a == 2 ||
                road.distance < road.width + r + .35f || town.KerbsideDriveway(p))) return false;
            if (data.spans.At(p) != null || town.KerbsideBarrier(p, r) || Campus10.Blocked(data, p, r) ||
                WildWall22(p, r, ownTree)) return false;
            float h = data.Height(p);
            if (WildObstruction22(p, r, h, 1.65f, ownTree)) return false;
            if (paving != 2 && (FrontDeck(p) > .08f || town.FabricFloor(p, h) > h + .08f)) return false;
            return true;
        }

        bool WildPath22(Tile tile, Vector2 a, Vector2 b, float r, int road = -1, Vector2? tree = null)
        {
            float length = (b - a).magnitude;
            int steps = Mathf.CeilToInt(length / (r > .5f ? .85f : .34f));
            if (steps < 1 || steps > 48 || town.WildTrunks22(tile.cell, a, b, r, tree)) return false;
            float h = data.Height(a);
            for (int i = 0; i <= steps; i++)
            {
                var p = Vector2.Lerp(a, b, (float)i / steps);
                if (!WildClear22(tile, p, r, false, road, tree)) return false;
                float next = data.Height(p);
                if (Mathf.Abs(next - h) > .37f * length / steps + .025f) return false;
                h = next;
            }
            return true;
        }

        bool WildLawn22(Tile tile, int seed, out WildSite22 site)
        {
            site = default;
            if (!town.WildTree22(tile.cell, seed, out var root, out float radius)) return false;
            var d = Direction(6.283185f * Valley.Hash01(seed, 3));
            var p = root + d * (2.5f + 2.8f * Valley.Hash01(seed, 4));
            var c = tile.At(p);
            if (!WildGreen22(c) || (WildWoods22(c) && DistrictOf(p) == Valley.District.Woods)) return false;
            var foot = root + d * (radius + .045f);
            if (!WildPath22(tile, p, foot, .16f, -1, root)) return false;
            site = new WildSite22 { a = p, b = foot, root = root, radius = radius };
            return true;
        }

        // Only use level faces large enough for all four paws. Test beyond
        // FabricFloor's 20 cm step tolerance to keep clear of the lip.
        bool WildPorch22(Tile tile, int seed, int attempt, out WildSite22 site)
        {
            site = default;
            // The hand-built gallery on Cherry Lane has its own deck in
            // Homecoming, outside the record-house floor triangles.
            var gallery = new Vector2(663.777f, -1021.94f);
            // Something stands on the middle of it, so look along the boards too.
            if (attempt == 0 && Cell(gallery) == tile.cell)
            {
                Vector2 along = new Vector2(-.958f, -.2865f), outward = new Vector2(.2865f, -.958f);
                for (int k = 0; k < 27; k++)
                {
                    int step = k / 3, row = k % 3;
                    var p = gallery + along * (((step + 1) / 2) * (step % 2 == 0 ? 1 : -1) * .8f) +
                        outward * (row == 0 ? 0 : row == 1 ? -.6f : .5f);
                    float rise = FrontDeck(p), h = data.Height(p) + rise;
                    if (rise <= .14f || town.KerbsideBarrier(p, .3f) || WildWall22(p, .3f) || WildObstruction22(p, .3f, h, .58f)) continue;
                    site = new WildSite22 { a = p, b = p + outward, deck = h };
                    return true;
                }
            }
            var f = town.WildFloors22(tile.cell);
            if (f == null || f.Length < 3) return false;
            int faces = f.Length / 3;
            int first = (Valley.HashInt(seed, faces) + attempt * 12) % faces;
            for (int j = 0; j < Mathf.Min(12, faces); j++)
            {
                int i = 3 * ((first + j) % faces);
                var a = f[i]; var b = f[i + 1]; var c = f[i + 2];
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1.5f) continue;
                var p = WildMap22((a + b + c) / 3);
                if (Cell(p) != tile.cell || town.Paving(p) == 1 || WildBank22(tile, p) > -.75f) continue;
                float lift = a.y - data.Height(p);
                if (lift < .16f || lift > 1.65f || town.KerbsideBarrier(p, .27f) ||
                    WildWall22(p, .3f) || WildObstruction22(p, .3f, a.y, .58f)) continue;
                var road = data.Nearest(tile, p);
                if (road.distance < road.width + .8f || road.distance > 50) continue;
                bool deck = true;
                for (int k = 0; k < 5; k++)
                {
                    var q = k == 4 ? p : p + Direction(k * Mathf.PI * .5f) * .47f;
                    if (Mathf.Abs(town.FabricFloor(q, float.MinValue) - a.y) > .025f) { deck = false; break; }
                }
                if (!deck) continue;
                site = new WildSite22 { a = p, b = road.point, deck = a.y };
                return true;
            }
            return false;
        }

        bool WildEdge22(Tile tile, Vector2 p)
        {
            if (Cell(p) != tile.cell || !WildGreen22(tile.At(p)) || WildWoods22(tile.At(p))) return false;
            for (int i = 0; i < 8; i++)
            {
                var q = p + Direction(i * .7853982f) * (i % 2 == 0 ? 8 : 14);
                if (Cell(q) == tile.cell && WildWoods22(tile.At(q))) return true;
            }
            return false;
        }

        bool WildBrowse22(Tile tile, int seed, bool crossing, out WildSite22 site)
        {
            site = default;
            var p = WildSample22(tile.cell, seed);
            var d = Direction(6.283185f * Valley.Hash01(seed, 4));
            var road = data.Nearest(tile, p);
            int id = -1;
            Vector2 end;
            if (crossing)
            {
                if (road.type < 1 || road.type > 2 || road.distance > 38 || road.width > 6) return false;
                var district = DistrictOf(road.point);
                if (district != Valley.District.Woods && district != Valley.District.Rural &&
                    district != Valley.District.Residential) return false;
                // DistrictOf counts poles and trunks too. Require open land
                // on both sides, away from any actual cluster of houses.
                foreach (var house in tile.houses)
                    if (house.half.x > 2 && house.half.y > 2 && (house.center - road.point).sqrMagnitude < 38 * 38) return false;
                d = WildRight22(Direction(road.heading)) * (Valley.Hash01(seed, 5) < .5f ? 1 : -1);
                p = road.point - d * (road.width + 5);
                end = road.point + d * (road.width + 9);
                id = road.id;
            }
            else end = p + d * (10 + 9 * Valley.Hash01(seed, 5));
            if (!WildEdge22(tile, p) || Cell(end) != tile.cell || !WildGreen22(tile.At(end)) ||
                !WildPath22(tile, p, end, .68f, id)) return false;
            site = new WildSite22 { a = p, b = end, crossing = crossing };
            return true;
        }

        bool WildMeadow22(Tile tile, Vector2 p)
        {
            var c = tile.At(p);
            if (!WildGreen22(c)) return false;
            if (Neighborhood.WildField22(p) || WildBank22(tile, p) > -11) return true;
            if (c.a < 6 || c.a > 8) return false;
            for (int i = 0; i < 4; i++)
            {
                var q = p + Direction(i * 1.5707963f) * 9;
                if (!WildGreen22(tile.At(q)) || WildWoods22(tile.At(q))) return false;
            }
            return true;
        }

        // Tillson Farm poultry building #2 (survey toa-3639), its grassy apron.
        // A rural land-cover code alone is never permission to add livestock.
        static readonly Vector2 wildYard22 = new Vector2(122, -942);
        static bool WildFarm22(Vector2 p) => Mathf.Abs(p.x - wildYard22.x) < 7 && Mathf.Abs(p.y - wildYard22.y) < 2.8f;
    }
}
