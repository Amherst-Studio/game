#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Side15Host
    {
        internal static Side15Host Props32Side => side15Live;
        internal bool street32Preview;
        internal int find32Preview = -1;
        internal Vector2 Street32Point => side15RaceStart[2];
        internal float Street32Heading => side15RaceHead[2];
        internal Vector2 Find32Map => side15FindAt[find32Preview * 8];
        internal Vector3 Find32PreviewPoint() =>
            side15Game.TownData.World(Find32Map, side15FindLift[find32Preview * 8]);

        internal bool Props32SideReady()
        {
            if (!side15Ready || !side15FindsReady || !side15Glow || !street32Circuit || !side15ArchMat) return false;
            for (int level = 0; level < 2; level++)
            {
                if (!street32Frame[level] || !street32Lights[level]) return false;
                uint gate = (street32Frame[level].GetIndexCount(0) + street32Lights[level].GetIndexCount(0)) / 3;
                Debug.Log($"PROBE props32 gate level {level} triangles {gate}");
                if (gate == 0 || gate > (level == 0 ? 1800 : 200)) return false;
                for (int set = 0; set < 5; set++)
                {
                    var mesh = finds32[set, level];
                    if (!mesh) return false;
                    uint count = mesh.GetIndexCount(0) / 3;
                    Debug.Log($"PROBE props32 {mesh.name} triangles {count}");
                    if (count == 0 || count > (level == 0 ? 1200 : 150)) return false;
                }
            }
            return true;
        }
    }

    public sealed partial class Homecoming
    {
        sealed partial class Live23
        {
            public bool Props32Lit(bool green)
            {
                var expected = green ? lampGreen : lampRed;
                if (!expected) return false;
                foreach (var lamp in lamps)
                    if (!lamp || lamp.sharedMaterial != expected) return false;
                return true;
            }

            public Vector2 Props32Curve() => Beside(600, (track.bend[305] > 0 ? -1 : 1) * (Circuit23.Half + 1));

            public bool Props32Ready()
            {
                if (!ink || !helmetShape || !distantHelmet32 || !board || !boardAt ||
                    tape32 == null || bales32 == null || tape32.Triangles == 0 || bales32.Triangles == 0)
                    return false;
                int gates = 0;
                foreach (var group in dress.GetComponentsInChildren<LODGroup>(true))
                {
                    if (group.name is not ("Arch" or "Paddock sign" or "Results board" or "Entrance sign")) continue;
                    if (group.lodCount != 2) return false;
                    var levels = group.GetLODs();
                    int Count(LOD lod)
                    {
                        int count = 0;
                        foreach (var renderer in lod.renderers)
                        {
                            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                            if (!mesh) return -1;
                            count += (int)mesh.GetIndexCount(0) / 3;
                        }
                        return count;
                    }
                    int near = Count(levels[0]), far = Count(levels[1]);
                    Debug.Log($"PROBE props32 {group.name} near {near} far {far}");
                    if (near <= 0 || far <= 0 || (group.name == "Arch" && (near > 6000 || far > 700))) return false;
                    gates++;
                }
                Debug.Log($"PROBE props32 tape {tape32.Triangles} bales {bales32.Triangles}, text {board.GetIndexCount(0)/3}");
                int helmet = (int)helmetShape.GetIndexCount(0) / 3;
                int distant = (int)distantHelmet32.GetIndexCount(0) / 3;
                Debug.Log($"PROBE props32 helmet near {helmet} far {distant}");
                return gates == 4 && helmet > 0 && helmet <= 900 && distant > 0 && distant <= 150;
            }
        }

        IEnumerator Props32RacesProbe()
        {
            Directory.CreateDirectory(TestFolder);
            var start = player;
            float bearing = heading, hour = Valley.Hour;
            int failures = 0;

            IEnumerator Picture(string name, Vector3 eye, Vector3 target)
            {
                HoldCamera(eye, target, 51);
                yield return null;
                yield return new WaitForEndOfFrame();
                var image = CaptureView();
                if (image)
                {
                    File.WriteAllBytes(Path.Combine(TestFolder, "props32-races-" + name + ".png"), image.EncodeToPNG());
                    Destroy(image);
                }
                else failures++;
                ReleaseCamera();
            }

            for (int i = 0; i < arms29Sites.Length; i++)
            {
                var site = arms29Sites[i];
                Valley.RequestHour(14, true);
                Teleport(site.point, 0);
                Factions28Foot(site.point + Vector2.up * 6, Vector2.down);
                for (int n = 0; n < 150 && (n < 8 || town.Queued > 0); n++) yield return null;
                Arms29Scan();
                yield return null;
                var scene = arms29Scenes[i];
                if (scene == null || !scene.live || scene.woodland == null)
                {
                    Debug.Log("PROBE FAIL props32 missing " + site.id);
                    failures++;
                    continue;
                }
                int Total(bool far)
                {
                    int count = scene.woodland.Triangles(far);
                    if (site.slot < 0 || count <= 0) return count;
                    var lid = far ? scene.hinge?.far : scene.hinge?.near;
                    int box = scene.chest?.Triangles(far) ?? -1;
                    return !lid || box <= 0 ? -1 : count + box + (int)lid.GetIndexCount(0) / 3;
                }
                int near = Total(false), far = Total(true);
                bool ok = scene.woodland.Near && near > 0 && near <= (site.id == "G01" ? 12000 : 6000)
                    && far > 0 && far <= 900 && (site.slot < 0 || scene.lidSet)
                    && (site.id != "G06" || (props32Glass && props32Wick))
                    && (site.id != "G07" || props32Leaves);
                if (!ok) failures++;
                Debug.Log($"PROBE {(ok ? "PASS" : "FAIL")} props32 races {site.id} near {near} far {far}");
                var eye = scene.top + scene.turn * new Vector3(1.6f, .70f, -3.666f);
                if (site.id == "G01") eye = scene.top + new Vector3(1.6f, .70f, 3.666f);
                if (site.id is "T06" or "T13") eye = scene.top + new Vector3(-3.74f, .7f, 1.42f);
                if (site.id is "T14" or "T16") eye = scene.top + new Vector3(-1.51f, .70f, -3.704f);
                if (site.id == "G02") eye = scene.top + new Vector3(-.7f, .7f, 3.94f);
                var target = scene.top + scene.turn * new Vector3(-.17f, -.22f, .46f);
                if (site.id is "G03" or "G04") target.y += 1.35f;
                yield return Picture(site.id, eye, target);
                if (site.night)
                {
                    Valley.RequestHour(22, true);
                    yield return null;
                    yield return Picture(site.id + "-night", eye, target);
                }
                if (site.id == "T02")
                {
                    int slot = Arms29.PlaceCount + site.slot;
                    double saved = arms29Until[slot];
                    var view = scene.boxTop + scene.turn * new Vector3(.64f, .61f, 1.35f);
                    for (int state = 0; state < 2; state++)
                    {
                        arms29Until[slot] = state == 0 ? 0 : arms29Played + 60;
                        yield return null;
                        if (!scene.lidSet || scene.closed != (state == 0)) failures++;
                        yield return Picture(state == 0 ? "shut" : "open", view, scene.boxTop - Vector3.up * .09f);
                    }
                    arms29Until[slot] = saved;
                }
            }
            var direction = WorldData.Direction(Circuit23.ArchBearing);
            Teleport(Circuit23.Arch - direction * 18, Circuit23.ArchBearing);
            Valley.RequestHour(Hour23(52), true);
            for (int n = 0; n < 240 && (live23 == null || !live23.Built || town.Queued > 0); n++)
                yield return null;
            if (live23 == null || !live23.Built || !live23.Props32Ready())
            {
                Debug.Log("PROBE FAIL props32 circuit models");
                failures++;
            }
            else
            {
                foreach (bool green in new[] { false, true })
                {
                    Valley.RequestHour(Hour23(green ? 60.25f : 59.1f), true);
                    for (int n = 0; n < 30 && !live23.Props32Lit(green); n++) yield return null;
                    if (!live23.Props32Lit(green)) failures++;
                    yield return Picture(green ? "green" : "red",
                        GroundPoint(Circuit23.Arch - direction * 14, 1.45f), GroundPoint(Circuit23.Arch, 2.37f));
                }
                yield return Picture("entrance", GroundPoint(Circuit23.GateSign - Circuit23.GateAlong * 7, 1.62f),
                    GroundPoint(Circuit23.GateSign, 1.55f));
                var board = Circuit23.Paddock + direction * 18;
                yield return Picture("results", GroundPoint(board + direction * 6, 1.62f), GroundPoint(board, 2.25f));
                var bend = live23.line[300];
                Teleport(bend, 0);
                for (int n = 0; n < 150 && (n < 8 || town.Queued > 0); n++) yield return null;
                yield return Picture("hairpin", GroundPoint(live23.line[297], 1.62f), GroundPoint(live23.Props32Curve(), .45f));
            }
            Valley.RequestHour(14, true);
            if (rally21Props == null || Rally21.Stages.Length == 0) failures++;
            else
            {
                var seen = new System.Collections.Generic.HashSet<string>();
                foreach (var item in rally21Props.items)
                {
                    if (!item.filter || !item.renderer || !item.renderer.sharedMaterial || !item.near || !item.far)
                    {
                        failures++;
                        continue;
                    }
                    if (!seen.Add(item.model)) continue;
                    int n = (int)item.near.GetIndexCount(0) / 3, f = (int)item.far.GetIndexCount(0) / 3;
                    var limits = item.kind switch
                    {
                        Rally21Props.Fence => (120, 12),
                        Rally21Props.Barrier => (400, 60),
                        Rally21Props.Bale => (700, 60),
                        Rally21Props.Table => (2500, 250),
                        _ => item.archScale > 0 ? (2500, 300) : (150, 30)
                    };
                    if (n < 1 || f < 1 || n > limits.Item1 || f > limits.Item2) failures++;
                    Debug.Log($"PROBE props32 {item.model} near {n} far {f}");
                }
                var farm = Rally21.Stages[0];
                var at = farm.Point(farm.start);
                Teleport(at - farm.Way(farm.start) * 12, farm.Bearing(farm.start));
                for (int n = 0; n < 150 && (n < 8 || town.Queued > 0); n++) yield return null;
                yield return Picture("farm", GroundPoint(at - farm.Way(farm.start) * 6, 1.32f), GroundPoint(at, 2.37f));
                foreach (int kind in new[] { Rally21Props.ArrowRight, Rally21Props.Fence, Rally21Props.Bale })
                {
                    var item = rally21Props.items.Find(i => i.kind == kind && i.broken < 0);
                    if (item == null) { failures++; continue; }
                    bool fence = kind == Rally21Props.Fence, arrow = kind == Rally21Props.ArrowRight;
                    var eye = item.at + item.turn * (fence ? new Vector3(1.5f, 1.52f, -4) :
                        arrow ? new Vector3(4, 1.19f, -11) : new Vector3(5, 1.43f, -4));
                    var map = new Vector2(eye.x, -eye.z);
                    Teleport(map, 0);
                    Factions28Foot(map + Vector2.up * 5, Vector2.down);
                    for (int n = 0; n < 150 && (n < 8 || town.Queued > 0); n++) yield return null;
                    var push = item.push;
                    float broken = item.broken;
                    if (fence)
                    {
                        item.push = item.turn * Vector3.forward;
                        item.broken = 1;
                        Rally21Fall(item);
                    }
                    try
                    {
                        yield return Picture(fence ? "broken" : arrow ? "corner" : "bales",
                            GroundPoint(map, arrow ? 1.19f : 1.52f), item.at + Vector3.up * (arrow ? 1 : .34f));
                    }
                    finally
                    {
                        if (fence) { item.push = push; item.broken = broken; Rally21Fall(item); }
                    }
                }
            }
            var side = Side15Host.Props32Side;
            if (!side || !side.Props32SideReady()) failures++;
            else
            {
                try
                {
                    side.street32Preview = true;
                    var gate = side.Street32Point;
                    var way = WorldData.Direction(side.Street32Heading);
                    foreach (int distance in new[] { 40, 8 })
                    {
                        var car = gate - way * distance;
                        Teleport(car - way * 5, side.Street32Heading);
                        for (int n = 0; n < 150 && (n < 8 || town.Queued > 0); n++) yield return null;
                        foreach (int time in new[] { 14, 22 })
                        {
                            Valley.RequestHour(time, true);
                            yield return null;
                            yield return Picture($"gate-{distance}-{time}", GroundPoint(car, 1.24f), GroundPoint(gate, 1.66f));
                        }
                    }
                    side.street32Preview = false;
                    Valley.RequestHour(14, true);
                    for (int set = 0; set < 5; set++)
                    {
                        side.find32Preview = set;
                        var map = side.Find32Map;
                        Teleport(map + Vector2.up * 11, 0);
                        for (int n = 0; n < 150 && (n < 8 || town.Queued > 0); n++) yield return null;
                        var center = side.Find32PreviewPoint();
                        yield return Picture("find-" + set, center + new Vector3(0, .34f, 1.97f), center);
                    }
                }
                finally { side.street32Preview = false; side.find32Preview = -1; }
            }
            Valley.RequestHour(hour, true);
            Teleport(start, bearing);
            Debug.Log($"props32 races probe done, {failures} failures");
        }
    }
}
#endif
