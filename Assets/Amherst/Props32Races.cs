using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const string Props32Path = "Props32Races/";
        readonly Dictionary<string, Props32Pair> props32Meshes = new();
        readonly List<MeshFilter> props32Filters = new(8);
        ResourceRequest props32PropReq, props32TimberReq, props32LeavesReq;
        string props32PropName;
        bool Props32AsyncPending => props32PropReq != null || props32TimberReq != null || props32LeavesReq != null;
        Material props32Timber, props32Leaves, props32Glass, props32Wick;
        bool props32Tried;

        sealed class Props32Pair
        {
            public Mesh near, far;
        }

        // Start async resource loads during flight climb so Props32Load does not stall.
        void Props32BeginAsync(string support)
        {
            if (Valley.Headless) return;
            Props32PollAsync();
            if (!props32Tried)
            {
                props32TimberReq ??= Resources.LoadAsync<Material>(Props32Path + "Timber");
                props32LeavesReq ??= Resources.LoadAsync<Material>(Props32Path + "Leaves");
            }
            if (string.IsNullOrEmpty(support) || props32Meshes.ContainsKey(support)) return;
            if (props32PropReq != null && props32PropName == support) return;
            props32PropName = support;
            props32PropReq = Resources.LoadAsync<GameObject>(Props32Path + support);
        }

        void Props32PollAsync()
        {
            if (props32TimberReq != null && props32TimberReq.isDone && props32LeavesReq != null && props32LeavesReq.isDone)
            {
                if (!props32Tried)
                {
                    props32Tried = true;
                    props32Timber = props32TimberReq.asset as Material;
                    if (!props32Timber) Debug.LogError("Missing Props32Races/Timber material");
                    props32Leaves = props32LeavesReq.asset as Material;
                    if (!props32Leaves) Debug.LogError("Missing Props32Races/Leaves material");
                }
                props32TimberReq = props32LeavesReq = null;
            }
            if (props32PropReq == null || !props32PropReq.isDone) return;
            string name = props32PropName;
            var model = props32PropReq.asset as GameObject;
            props32PropReq = null;
            props32PropName = null;
            if (string.IsNullOrEmpty(name) || props32Meshes.ContainsKey(name) || !model) return;
            props32Filters.Clear();
            model.GetComponentsInChildren(true, props32Filters);
            Mesh near = null, far = null;
            string nearName = name + "_LOD0", farName = name + "_LOD1";
            for (int i = 0; i < props32Filters.Count; i++)
            {
                var mesh = props32Filters[i].sharedMesh;
                if (!mesh) continue;
                if (mesh.name == nearName) near = mesh;
                if (mesh.name == farName) far = mesh;
            }
            props32Filters.Clear();
            // Leave incomplete results uncached so Props32Load can fall back synchronously.
            if (near && far) props32Meshes.Add(name, new Props32Pair { near = near, far = far });
        }

        void Props32ResetAsync()
        {
            props32PropReq = props32TimberReq = props32LeavesReq = null;
            props32PropName = null;
            props32Filters.Clear();
        }

        Props32Pair Props32Load(string name, string file = null)
        {
            if (props32PropReq != null && props32PropReq.isDone) Props32PollAsync();
            if (props32Meshes.TryGetValue(name, out var pair)) return pair;
            pair = new Props32Pair();
            props32Meshes.Add(name, pair);
            foreach (var mesh in Resources.LoadAll<Mesh>(Props32Path + (file ?? name)))
            {
                if (mesh.name == name + "_LOD0") pair.near = mesh;
                if (mesh.name == name + "_LOD1") pair.far = mesh;
            }
            if (!pair.near || !pair.far) Debug.LogError("Missing woodland mesh level for " + name);
            return pair;
        }

        // One persistent renderer per grounded piece. Only swap meshes on crossing 30 m.
        sealed class Props32Place
        {
            readonly Street20Props props = new();
            readonly List<(Props32Pair mesh, Matrix4x4 pose, Material surface, bool shadow)> pieces = new(4);
            Light lantern;
            Material timber;
            bool drawn, distant;

            public void Add(Props32Pair mesh, Matrix4x4 pose, Material surface = null, bool shadow = true)
                => pieces.Add((mesh, pose, surface, shadow));

            public void Lamp(Vector3 at)
            {
                if (!lantern)
                {
                    lantern = new GameObject("Rail lantern").AddComponent<Light>().TownLight();
                    lantern.type = LightType.Point;
                    lantern.color = new Color(1, .58f, .23f);
                    lantern.intensity = 2.3f;
                    lantern.range = 2.8f;
                    lantern.shadows = LightShadows.None;
                }
                lantern.transform.position = at;
            }

            public void Show(Material material, bool far)
            {
                if (drawn && far == distant) return;
                timber = material;
                distant = far;
                drawn = true;
                if (lantern) lantern.enabled = !far;
                foreach (var piece in pieces)
                    props.Put(far ? piece.mesh.far : piece.mesh.near, piece.surface ? piece.surface : timber,
                        piece.pose, cast:piece.shadow);
                props.Finish();
            }

            public void Hide()
            {
                props.Finish();
                pieces.Clear();
                if (lantern) lantern.enabled = false;
                drawn = false;
            }

            public void Dispose()
            {
                props.Dispose();
                if (lantern) Object.Destroy(lantern.gameObject);
            }

#if AMHERST_TESTS
            public bool Near => drawn && !distant;
            public int Triangles(bool far)
            {
                if (!drawn || !timber || pieces.Count == 0) return -1;
                int total = 0;
                foreach (var piece in pieces)
                {
                    var mesh = far ? piece.mesh.far : piece.mesh.near;
                    if (!mesh || mesh.subMeshCount != 1) return -1;
                    total += (int)mesh.GetIndexCount(0) / 3;
                }
                return total;
            }
#endif
        }

        // The model a hiding place stands on, or null.
        static string Flight259Support(string id) => id switch
        {
            "T02" or "T03" or "T04" or "T15" or "G01" or "G03" or "G04" or "G07" => "Block",
            "T06" or "T13" or "G06" => "Ties",
            "T14" or "T16" or "G02" => "Erratic",
            "T07" or "T08" or "T09" or "T10" or "T11" => "Trestle",
            "T17" or "B01" => "Shipping",
            "B02" => "Locker",
            "T22" => "Picnic",
            "G05" => "Produce",
            "G08" => "Shipping",
            _ => null
        };

        void Props32Build(Arms29Scene scene, Arms29Site site, float floor, float low)
        {
            if (Valley.Headless) return;
            string id = site.id;
            string support = Flight259Support(id);
            if (support == null) return;
            if (Props32AsyncPending) Props32PollAsync();
            if (!props32Tried)
            {
                props32Tried = true;
                props32Timber = Resources.Load<Material>(Props32Path + "Timber");
                if (!props32Timber) Debug.LogError("Missing Props32Races/Timber material");
                props32Leaves = Resources.Load<Material>(Props32Path + "Leaves");
                if (!props32Leaves) Debug.LogError("Missing Props32Races/Leaves material");
            }
            var place = scene.woodland ??= new Props32Place();
            void Ground(string name, float x, float z, float angle = 0, Material surface = null, string file = null)
            {
                var offset = scene.turn * new Vector3(x, 0, z);
                var map = scene.at + new Vector2(offset.x, -offset.z);
                var foot = new Vector3(map.x, Arms29Ground(map), -map.y);
                place.Add(Props32Load(name, file), Matrix4x4.TRS(foot,
                    scene.turn * Quaternion.Euler(0, angle, 0), Vector3.one), surface);
            }

            // Lit by night: the two places that are only there after dark.
            void Lantern(Vector3 lamp)
            {
                if (!props32Glass)
                {
                    props32Glass = Valley.NewMaterial("LitTransparent");
                    if (props32Glass)
                    {
                        props32Glass.SetColor("_BaseColor", new Color(.92f, .78f, .49f, .21f));
                        props32Glass.SetFloat("_Smoothness", .87f);
                    }
                }
                if (!props32Wick)
                {
                    props32Wick = Valley.NewMaterial("LitEmissive");
                    if (props32Wick) LitGlow.Set(props32Wick, new Color(1, .39f, .064f) * 450);
                }
                var lampPose = Matrix4x4.TRS(lamp, scene.turn, Vector3.one);
                place.Add(Props32Load("Lantern"), lampPose);
                if (props32Glass) place.Add(Props32Load("Lantern_Glass", "Lantern"), lampPose, props32Glass, false);
                if (props32Wick) place.Add(Props32Load("Lantern_Wick", "Lantern"), lampPose, props32Wick, false);
                place.Lamp(lamp + Vector3.up * .14f);
            }

            // Support top is authored at one meter. Sink its base to the lowest sampled
            // corner, keeping the pickup surface level at the original clamped height.
            float baseY = id switch
            {
                "G05" => floor + .62f,
                "G08" => floor + .185f,
                _ => low - .015f
            };
            float height = scene.top.y - baseY;
            place.Add(Props32Load(support), Matrix4x4.TRS(scene.top - Vector3.up * height,
                scene.turn, id == "G08" ? new Vector3(.918f, height, .943f) : new Vector3(1, height, 1)));
            switch (id)
            {
                case "T02": Ground("Cover", -.26f, 1.23f); break;
                case "T04": Ground("Cord", -.26f, 1.23f, 9); break;
                case "T06": Ground("Salvage", -.26f, 1.23f); break;
                case "T13": Ground("Rail", -.26f, 1.23f); break;
                case "T03":
                    Ground("Hearth", -1.3f, 1);
                    Ground("Chair", .9f, 1, -76);
                    break;
                case "T07": Ground("Pry", 0, 1.2f); break;
                case "T09": Ground("Studs", 0, 2); break;
                case "T10":
                    Ground("Lumber", 0, 1.2f);
                    Ground("Privy", -1.87f, .5f, 155);
                    break;
                case "T11": Ground("Nails", 0, 1.2f); break;
                case "T08": Ground("Cabinet", -1, 1, 180); break;
                case "T15": Ground("Fence", 0, 1); break;
                case "T17": Ground("Cases", -1, 1); break;
                case "T22":
                    Ground("Folding", -1, 1.34f, 135);
                    Ground("Folding", 1, 1.34f, -145);
                    place.Add(Props32Load("Ballgame"), Matrix4x4.TRS(
                        scene.top + new Vector3(.53f, 0, .18f), scene.turn, Vector3.one));
                    break;
                case "G01":
                    Ground("Barn", 0, 0);
                    Ground("Bale", -2, 1.9f);
                    Ground("Bale", -2, 1.03f, 6);
                    Ground("Bale", -2, .16f, -8);
                    Ground("Pitchfork", -3.56f, .72f, 90);
                    break;
                case "G02": Ground("Ruin", 0, .6f); break;
                case "G03":
                case "G04": Ground("Stand", 0, 1.43f, 180); break;
                case "G05": Ground("Wagon", 0, 0); break;
                case "G06":
                    Lantern(scene.top + Vector3.left * .54f);
                    break;
                case "G07":
                    Ground("Blind", 0, 1);
                    if (props32Leaves) Ground("Blind_Leaves", 0, 1, 0, props32Leaves, "Blind");
                    break;
                case "G08":
                    place.Add(Props32Load("Raft"), Matrix4x4.TRS(new Vector3(scene.at.x, floor, -scene.at.y),
                        scene.turn, Vector3.one));
                    Lantern(new Vector3(scene.at.x, floor, -scene.at.y) + scene.turn * new Vector3(.95f, .185f, -.458f));
                    break;
                case "T14": Ground("Granite", -1.3f, 1); break;
                case "T16": Ground("Gravel", -1.3f, 1); break;
            }
            place.Show(props32Timber, (player - scene.at).sqrMagnitude > 900);
            if (site.slot < 0) return;
            var chest = scene.chest ??= new Props32Place();
            var boxFoot = scene.boxTop - Vector3.up * .48f;
            chest.Add(Props32Load("Chest"), Matrix4x4.TRS(boxFoot, scene.turn, Vector3.one));
            scene.hinge = Props32Load("Chest_Lid", "Chest");
            // Keep the two original skid samples and extend only to the downhill edge.
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var center = boxFoot + scene.turn * Vector3.right * (.27f * sign);
                var end = scene.turn * Vector3.forward * .22f;
                float GroundAt(Vector3 v) => Arms29Ground(new Vector2(v.x, -v.z));
                float start = Mathf.Min(GroundAt(center - end), GroundAt(center + end)) - .03f;
                if (start < boxFoot.y)
                {
                    float h = boxFoot.y - start;
                    chest.Add(Props32Load("Skid"), Matrix4x4.TRS(center - Vector3.up * h, scene.turn,
                        new Vector3(1, h + .02f, 1)), shadow:false);
                }
            }
        }

        void Props32Box(Arms29Scene scene, bool closed, bool far)
        {
            if (scene.chest == null || (scene.lidSet && scene.closed == closed && scene.farBox == far)) return;
            scene.lidSet = true;
            scene.closed = closed;
            scene.farBox = far;
            scene.chest.Show(props32Timber, far);
            var at = scene.boxTop + scene.turn * new Vector3(0, -.036f, -.211f);
            scene.lid.Put(far ? scene.hinge.far : scene.hinge.near, props32Timber,
                Matrix4x4.TRS(at, scene.turn * Quaternion.Euler(closed ? 0 : -85, 0, 0), Vector3.one), cast:true);
            scene.lid.Finish();
        }
    }
}