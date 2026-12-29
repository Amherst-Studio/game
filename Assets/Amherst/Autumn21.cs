using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

// Autumn around houses and farms: jack-o'-lanterns, mums, wreaths, scarecrows, hay, yard signs,
// farm stands with cider and pumpkins on the Common. Porch pumpkins and corn stalks are KerbsideProps', raked leaf piles YardCover's.
// Plain GameObjects per cell; Unity culls them and steps the hay and pumpkins. Placement follows from the map
// alone, so friends see the same things; what one player knocks about stays with that player.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        Autumn21 autumn21;
        bool autumn21Near;

        // Called from Hooks.cs. A fault here takes away the autumn things and nothing else.
        void Autumn21Start() { if (!coop16ServerOn) try { autumn21 = new Autumn21(this, data, town); } catch (Exception e) { Autumn21Fault(e); } }
        void Autumn21Cell(Vector2Int key, bool resident) { try { autumn21?.Cell(key, resident); } catch (Exception e) { Autumn21Fault(e); } }
        void Autumn21Tick(float dt)
        {
            if (autumn21 == null) return;
            try
            {
                bool onFoot = walking;
                Vector3 at = Valley.PlayerPos;
                autumn21.Tick(dt, at, onFoot, Mathf.Abs(Valley.Speed), Valley.PlayerVel, chassis ? chassis.GetComponent<BoxCollider>() : null);
                Autumn21Stand(onFoot);
            }
            catch (Exception e) { Autumn21Fault(e); }
        }
        void Autumn21Solids(Vector2 p, float reach, Solid8Shape[] into, ref int n)
        {
            try { autumn21?.Solids(p, reach, into, ref n); } catch (Exception e) { Autumn21Fault(e); }
        }
        void Autumn21Fault(Exception e)
        {
            Debug.LogException(e);
            Autumn21Dispose();
        }
        void Autumn21Dispose()
        {
            var old = autumn21; autumn21 = null;
            try { old?.Dispose(); } catch (Exception e) { Debug.LogException(e); }
        }

        // Cider at a farm stand, $5 for some health, on the Interact command (E, or left stick click).
        void Autumn21Stand(bool onFoot)
        {
            bool near = onFoot && !up14 && !aboard14 && !Pad16.OverMenu && !Heat21HoldsE && !Shops15Host.Events16ShopWantsE &&
                !Events16MissionWantsE && !(Events16Host.Live != null && Events16Host.Live.Events16Reach(this)) && autumn21.StandNear(player);
            if (near && !autumn21Near) Tell("Fresh cider, $5: {Use}", 4f);
            autumn21Near = near;
            if (!near || !I3MenuTap(Cmd.Interact)) return;
            if (StreetCash < 5) { Tell("Not enough cash ($5 for cider)"); return; }
            StreetPay(-5, "cider");
            LifeFx82("fx.drink",StandingPoint(player,1.45f),.28f);
            street13Health = Mathf.Clamp(street13Health + 18f, 0f, Street13MaxHealth);
            Tell("Fresh cider (+18 health)");
        }
    }

    public sealed partial class Neighborhood
    {
        // Rejects shop parking lots from Lots10 so autumn props never appear in parking places.
        internal bool Autumn21InLot21(Vector2 p, float margin)
        {
            if (lots10 == null) return false;
            var cell = WorldData.Cell(p);
            if (!lots10.cells.TryGetValue(cell, out var list)) return false;
            float r2 = (5.5f + margin) * (5.5f + margin);
            for (int i = 0; i < list.Count; i++)
            {
                var rec = lots10.records[list[i]];
                if ((rec.p - p).sqrMagnitude < r2) return true;
            }
            return false;
        }

        // What Blocked() refuses, except house walls: Autumn21 tests those against its own short list
        // (Blocked walks every house of every resident cell, far too slow for placing).
        internal bool Autumn21Blocked21(Vector2 p, float margin)
        {
            if (Campus10.Blocked(Data, p, margin)) return true;
            if (Data.controls.Button(p) is Streets.Station post && (p - post.pos).sqrMagnitude < (margin + .17f) * (margin + .17f)) return true;
            if (KerbsideBarrier(p, margin)) return true;
            if (Crash8Water(p, margin + .4f)) return true;
            if (KerbsideDriveway(p)) return true;
            if (KerbsideTrunk(p, margin + .3f)) return true;
            if (FabricFloor(p, float.MinValue) > float.MinValue) return true;
            if (Autumn21InLot21(p, margin)) return true;
            return false;
        }
    }

    internal sealed partial class Autumn21
    {
        const float NearDist = 35f, MaxDist = 110f, PhysicsDist = 25f, StandReach = 3.8f;
        const float SmashSpeed = 20f / 3.6f;      // 20 km/h smashes a pumpkin
        const float MaxSlopeTan = .364f;          // 20 degrees
        const int DebrisLayer = 12;               // Solid8DebrisLayer: car body and ground, not the wheels
        const double SliceMs = .5;
        const byte FlagPhysics = 1, FlagStand = 4;
        const int Mum = Autumn21Mesh.MumBase + 1;   // one colour of mum
        // Amherst Town Common lies in cell (-3, 11).
        static readonly Vector2Int CommonCell = new Vector2Int(-3, 11);

        struct Prop
        {
            public int id;
            public byte kind, flags;
            public Vector2 map, half, fwd;       // ground footprint: half extents (across, along) and facing on the map
            public Vector3 pos, scale;
            public Quaternion rot;
            public Matrix4x4 pose;
            public float radius, height;
            public Solid8Shape solid;            // what stops a walker: stands, scarecrows, hay
        }

        // A thing with a body of its own: pumpkin or hay bale.
        sealed class Loose
        {
            public int id, kind;
            public float height, radius;
            public Transform at;
            public Rigidbody body;
            public Solid8Shape solid;
        }

        sealed class Site
        {
            public GameObject root;
            public readonly List<Mesh> meshes = new List<Mesh>();
            public readonly List<Loose> loose = new List<Loose>();
            public readonly List<Solid8Shape> solids = new List<Solid8Shape>();
            public readonly List<Vector2> stands = new List<Vector2>();
        }

        struct PlannedStand
        {
            public Vector2 roadPoint, outward, along;
            public float roadHalfWidth;
            public int roadId;
            public string roadName;
            public Vector2Int cell;
        }

        readonly Homecoming game;
        readonly WorldData data;
        readonly Neighborhood town;
        readonly Transform root;
        Texture2D atlas, glow;
        Material ink, foliage;
        float glowNow = -1f;
        readonly Mesh[] nearMeshes = new Mesh[Autumn21Mesh.KindCount], farMeshes = new Mesh[Autumn21Mesh.KindCount];
        readonly float[] kindRadius = new float[Autumn21Mesh.KindCount], kindHeight = new float[Autumn21Mesh.KindCount];
        readonly Vector2[] kindHalf = new Vector2[Autumn21Mesh.KindCount];
        Mesh baleHull, shard;
        ParticleSystem shards;

        readonly Dictionary<Vector2Int, Site> sites = new Dictionary<Vector2Int, Site>();
        readonly List<Vector2Int> pending = new List<Vector2Int>();
        readonly List<PlannedStand> plannedStands = new List<PlannedStand>();
        readonly HashSet<int> smashed = new HashSet<int>();   // for this session

        // The cell being built, a house at a time.
        Site building;
        Vector2Int buildKey;
        WorldData.Tile buildTile;
        int buildStep, buildIndex;
        readonly List<Prop> group = new List<Prop>(64);       // one house, stand or the Common
        readonly List<Prop> cellProps = new List<Prop>(128);  // all of the cell, against overlaps
        readonly List<WorldData.Footprint> buildSolids = new List<WorldData.Footprint>(512);
        readonly List<KerbsideProps.Hit> kerbScratch = new List<KerbsideProps.Hit>(32);
        readonly List<CombineInstance> combineNear = new List<CombineInstance>(), combineFar = new List<CombineInstance>();
        readonly Stopwatch watch = new Stopwatch();

        internal Autumn21(Homecoming owner, WorldData world, Neighborhood view)
        {
            game = owner; data = world; town = view;
            // A fault part way through must not leave the root, the textures or the meshes behind.
            try
            {
                root = new GameObject("Autumn").transform;
                Autumn21Mesh.BuildAtlas(out atlas, out glow);
                // One shared URP Lit material; its emission map lets the jack-o'-lanterns glow at night.
                ink = Valley.NewMaterial("LitEmissive");
                if (ink == null) ink = Valley.NewMaterial("Lit");
                ink.name = "Autumn21";
                ink.SetTexture("_BaseMap", atlas);
                ink.SetColor("_BaseColor", Color.white);
                ink.SetFloat("_Smoothness", .24f);
                ink.SetFloat("_Metallic", 0f);
                ink.SetTexture("_EmissionMap", glow);
                ink.enableInstancing=true;
                LitGlow.Set(ink, Color.black);
                foliage=new Material(ink){name="Autumn21 foliage",doubleSidedGI=true,renderQueue=2450};
                foliage.SetFloat("_AlphaClip",1);foliage.SetFloat("_Cutoff",.45f);
                foliage.EnableKeyword("_ALPHATEST_ON");foliage.SetFloat("_Cull",0);
                var surface=Valley.Headless?null:Resources.Load<Material>("Props29/CornStalks/CornStalks");
                if(surface)foreach(var target in new[]{ink,foliage}){
                    target.SetTexture("_BumpMap",surface.GetTexture("_BumpMap"));
                    target.EnableKeyword("_NORMALMAP");
                    target.SetTexture("_MetallicGlossMap",surface.GetTexture("_MetallicGlossMap"));
                    target.EnableKeyword("_METALLICSPECGLOSSMAP");target.SetFloat("_Smoothness",1);
                    target.SetTexture("_OcclusionMap",surface.GetTexture("_OcclusionMap"));
                    target.EnableKeyword("_OCCLUSIONMAP");
                }
                for (int k = 0; k < Autumn21Mesh.KindCount; k++)
                {
                    Autumn21Mesh.Levels(k,out nearMeshes[k],out farMeshes[k]);
                    var size = Autumn21Mesh.Envelope(k,nearMeshes[k]?nearMeshes[k].bounds:default);
                    kindHalf[k] = new Vector2(size.x,size.z);
                    kindRadius[k] = Mathf.Max(.18f, kindHalf[k].magnitude);
                    kindHeight[k] = Mathf.Max(.2f,size.y);
                }
                baleHull = Autumn21Mesh.BuildBaleHull();
                shard = Autumn21Mesh.BuildPumpkinShard(1);
                shards = Burst("Pumpkin pieces", shard, 1.6f);
                PlanFarmStands();
            }
            catch { Dispose(); throw; }
        }

        internal void Dispose()
        {
            foreach (var site in sites.Values) Drop(site);
            sites.Clear();
            if (building != null) Drop(building);
            building = null;
            if (root) Object.Destroy(root.gameObject);
            for(int i=0;i<nearMeshes.Length;i++)if(Autumn21Mesh.Authored(i)==null || i>=Autumn21Mesh.SignBase){
                if(nearMeshes[i])Object.Destroy(nearMeshes[i]);
                if(farMeshes[i])Object.Destroy(farMeshes[i]);
            }
            if(foliage)Object.Destroy(foliage);
            if (baleHull) Object.Destroy(baleHull);
            if (shard) Object.Destroy(shard);
            if (ink) Object.Destroy(ink);
            if (atlas) Object.Destroy(atlas);
            if (glow) Object.Destroy(glow);
        }

        ParticleSystem Burst(string name, Mesh mesh, float weight)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = weight;
            main.startRotation3D = true;
            main.maxParticles = 200;
            var emission = p.emission; emission.enabled = false;
            var shape = p.shape; shape.enabled = false;
            var spin = p.rotationOverLifetime; spin.enabled = true; spin.separateAxes = true;
            spin.x = 3f; spin.y = 2f; spin.z = 2.5f;
            var draw = go.GetComponent<ParticleSystemRenderer>();
            draw.renderMode = ParticleSystemRenderMode.Mesh;
            draw.mesh = mesh;
            draw.sharedMaterial = ink;
            draw.shadowCastingMode = ShadowCastingMode.Off;
            return p;
        }

        static int BuildingId(WorldData.Footprint h) =>
            unchecked(Mathf.RoundToInt(h.center.x * 2f) * 73856093 ^ Mathf.RoundToInt(h.center.y * 2f) * 19349663);

        // ---------------------------------------------------------------- cells
        internal void Cell(Vector2Int key, bool resident)
        {
            if (resident) { if (!sites.ContainsKey(key) && !pending.Contains(key)) pending.Add(key); return; }
            pending.Remove(key);
            if (building != null && buildKey == key) { Drop(building); building = null; }
            if (sites.TryGetValue(key, out var site)) { Drop(site); sites.Remove(key); }
        }

        static void Drop(Site site)
        {
            if (site.root) Object.Destroy(site.root);
            foreach (var m in site.meshes) if (m) Object.Destroy(m);
        }

        // A cell is placed only once everything it is tested against is there: its neighbours, its porch floors
        // and the street furniture of KerbsideProps.
        bool CellReady(Vector2Int key)
        {
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    if (!town.Resident(new Vector2Int(key.x + x, key.y + y))) return false;
            if (!town.FabricFloorsReady(key)) return false;
            var kerb = game.kerbside;
            return kerb == null || Valley.Failed(Valley.Sys.Kerbside) || kerb.cells.TryGetValue(key, out var c) && c.done && c.floors;
        }

        // One house (or one stand) at a time until the slice is used up.
        void Build()
        {
            watch.Restart();
            do
            {
                if (building == null)
                {
                    int at = 0;
                    while (at < pending.Count && !CellReady(pending[at])) at++;
                    if (at == pending.Count) return;
                    var key = pending[at];
                    pending.RemoveAt(at);
                    BeginCell(key);
                }
                StepCell();
            } while (watch.Elapsed.TotalMilliseconds < SliceMs);
        }

        void BeginCell(Vector2Int key)
        {
            buildKey = key;
            building = new Site { root = new GameObject("Autumn " + key.x + " " + key.y) };
            building.root.transform.SetParent(root, false);
            buildTile = town.Tile(WorldData.Origin(key) + Vector2.one * 72f);
            buildSolids.Clear();
            cellProps.Clear();
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    var near = town.Houses(new Vector2Int(key.x + x, key.y + y));
                    if (near != null) buildSolids.AddRange(near);
                }
            buildStep = buildIndex = 0;
        }

        void StepCell()
        {
            group.Clear();
            if (buildTile != null)
            {
                // 1. A row of pumpkins on the Common grass.
                if (buildStep == 0)
                {
                    buildStep = 1;
                    if (buildKey == CommonCell) { PlaceCommonPumpkins(group, buildTile, buildKey); Raise(); return; }
                }
                // 2. Rural farm stands of this cell.
                if (buildStep == 1)
                {
                    while (buildIndex < plannedStands.Count)
                    {
                        int i = buildIndex++;
                        if (plannedStands[i].cell != buildKey) continue;
                        PlaceFarmStand(group, buildTile, buildKey, i);
                        Raise();
                        return;
                    }
                    buildStep = 2;
                    buildIndex = 0;
                }
                // 3. Houses, away from downtown, the campuses and the shops.
                var houses = buildTile.houses;
                if (houses != null && buildIndex < houses.Count)
                {
                    var h = houses[buildIndex++];
                    if (h.low || h.half.x < 2.6f || h.half.y < 2.6f || h.half.x > 15f || h.half.y > 15f) return;
                    if (WorldData.Cell(h.center) != buildKey || KerbsideProps.Urban(h.center)) return;
                    var district = game.DistrictOf(h.center);
                    if (district == Valley.District.Downtown || district == Valley.District.Campus ||
                        district == Valley.District.College || district == Valley.District.Commercial) return;
                    PlaceHouseYard(group, buildTile, buildKey, h);
                    Raise();
                    return;
                }
            }
            sites[buildKey] = building;
            building = null;
        }

        // Turns one group of placed things into GameObjects: what stands still as one mesh, the rest one each.
        void Raise()
        {
            if (group.Count == 0) return;
            cellProps.AddRange(group);
            combineNear.Clear(); combineFar.Clear();
            bool cards=false,authored=false;
            Vector3 origin = group[0].pos;
            var back = Matrix4x4.Translate(-origin);
            foreach (var p in group)
            {
                if(!nearMeshes[p.kind] || !farMeshes[p.kind])continue;
                if ((p.flags & FlagStand) != 0)
                {
                    building.stands.Add(p.map);
                    var counter = new GameObject("Counter");
                    counter.transform.SetParent(building.root.transform, false);
                    counter.transform.SetPositionAndRotation(p.pos, p.rot);
                    var box = counter.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, 1.1f, 0f);
                    box.size = new Vector3(2.45f, 2.2f, 1.22f);
                }
                if ((p.flags & FlagPhysics) != 0 && p.kind != Autumn21Mesh.FarmStand) { RaiseLoose(p); continue; }
                if (p.solid != null) building.solids.Add(p.solid);
                var m = back * p.pose;
                authored |= Autumn21Mesh.Authored(p.kind)!=null;
                cards |= Autumn21Mesh.Porch(p.kind)!=null;
                combineNear.Add(new CombineInstance { mesh = nearMeshes[p.kind], transform = m });
                combineFar.Add(new CombineInstance { mesh = farMeshes[p.kind], transform = m });
            }
            if (combineNear.Count == 0) return;
            var go = new GameObject("Yard");
            go.transform.SetParent(building.root.transform, false);
            go.transform.position = origin;
            Mesh close = Merge(combineNear), far = Merge(combineFar);
            Levels(go, close, far, cards, authored);
        }

        Mesh Merge(List<CombineInstance> parts)
        {
            var mesh = new Mesh
            {
                name = "Autumn21 yard", indexFormat = IndexFormat.UInt32,
                vertexBufferTarget = LitMesh.Vertices, indexBufferTarget = LitMesh.Indices
            };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            mesh.UploadMeshData(true);
            building.meshes.Add(mesh);
            return mesh;
        }

        // Full mesh to 18 m for authored groups, 35 m for other groups, plain mesh to 110 m, then nothing. Unity's LODGroup does the choosing.
        void Levels(GameObject go, Mesh close, Mesh far, bool cards, bool authored)
        {
#if AMHERST_TESTS
            if(cards && go.name=="Yard")Props32RememberPorch(go);
#endif
            var near = Part(go, "Near", close);
            var simple = Part(go, "Far", far);
            // Keep one renderer per level even on mixed porches.
            if(cards)near.sharedMaterial=simple.sharedMaterial=foliage;
            var lod = go.AddComponent<LODGroup>();
            var lens = game.GameCamera;
            float view = 2f * Mathf.Tan((lens ? lens.fieldOfView : 60f) * .5f * Mathf.Deg2Rad);
            var size = close.bounds.size;
            float across = Mathf.Max(.5f, Mathf.Max(size.x, size.y, size.z)) * QualitySettings.lodBias / view;
            float first = Mathf.Min(.9f, across / (authored ? 18f : NearDist)), last = Mathf.Min(first * .9f, across / MaxDist);
            lod.SetLODs(new[] { new LOD(first, new Renderer[] { near }), new LOD(last, new Renderer[] { simple }) });
            lod.RecalculateBounds();
        }

        Renderer Part(GameObject parent, string name, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = go.AddComponent<MeshRenderer>();
            view.sharedMaterial = ink;
            view.Unbounced();   // small props only receive bounced light; some of them move
            return view;
        }

        void RaiseLoose(in Prop p)
        {
            var go = new GameObject("Loose") { layer = DebrisLayer };
            go.transform.SetParent(building.root.transform, false);
            go.transform.SetPositionAndRotation(p.pos, p.rot);
            go.transform.localScale = p.scale;
            Levels(go, nearMeshes[p.kind], farMeshes[p.kind],p.kind==Autumn21Mesh.HaySquare,p.kind==Autumn21Mesh.HaySquare);
            var item = new Loose { id = p.id, kind = p.kind, at = go.transform, solid = p.solid, height = p.height, radius = p.radius };
            var body = item.body = go.AddComponent<Rigidbody>();
            Life82.Attach82(body,Autumn21Mesh.IsPumpkin(p.kind)?9:25,p.height,false);
            body.isKinematic = true;          // until the player is near
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearDamping = .5f;
            body.angularDamping = .6f;
            var mesh = nearMeshes[p.kind].bounds;
            if (p.kind == Autumn21Mesh.HayRound)
            {
                var hull = go.AddComponent<MeshCollider>();
                hull.convex = true;
                hull.sharedMesh = baleHull;
                body.mass = 65f;
            }
            else
            {
                var box = go.AddComponent<BoxCollider>();
                if (p.kind == Autumn21Mesh.HaySquare) { box.center = new Vector3(0f, .22f, 0f); box.size = new Vector3(.94f, .44f, .48f); body.mass = 24f; }
                else
                {
                    // The pumpkin without its stem, its underside on the ground.
                    float width = Mathf.Min(mesh.size.x, mesh.size.z) * .85f, tall = Autumn21Mesh.PumpkinBodyHeight(p.kind);
                    box.center = new Vector3(0f, tall * .5f, 0f);
                    box.size = new Vector3(width, tall, width);
                    body.mass = 3.5f;
                }
            }
            building.loose.Add(item);
        }

        // ---------------------------------------------------------------- every playing frame
        internal void Tick(float dt, Vector3 player, bool onFoot, float speed, Vector3 velocity, BoxCollider shell)
        {
            if (pending.Count > 0 || building != null) Build();

            float night = Mathf.Round(Mathf.SmoothStep(.05f, .72f, Mathf.Max(Valley.Night, Valley.Dusk * .65f)) * 10f) * .1f;
            if (night != glowNow)
            {
                glowNow = night;
                var light=night <= 0f ? Color.black : new Color(1f, .46f, .07f) * (360f * night);
                LitGlow.Set(ink,light);LitGlow.Set(foliage,light);
            }
            if (dt <= 0f) return;

            foreach (var site in sites.Values)
                for (int i = site.loose.Count - 1; i >= 0; i--)
                {
                    var item = site.loose[i];
                    Vector3 pos = item.at.position;
                    float away = (pos - player).sqrMagnitude;
                    var body = item.body;
                    if (body)
                    {
                        bool live = away < PhysicsDist * PhysicsDist;
                        if (body.isKinematic == live) { body.isKinematic = !live; if (live) body.Sleep(); }
                        if (live && !body.IsSleeping())
                        {
                            var map = new Vector2(pos.x, -pos.z);
                            float ground = data.Height(map);
                            // Where no ground is solid, a bale must not fall out of the world.
                            if (pos.y < ground - .5f) { body.position = new Vector3(pos.x, ground, pos.z); body.linearVelocity = body.angularVelocity = Vector3.zero; body.Sleep(); }
                            if (item.solid != null) MoveSolid(item.solid, map, item.at.rotation, item.height);
                        }
                    }
                    // Driving through a pumpkin. It has to break before the car's body touches it, or the car shoves it
                    // along: so the body box of whatever is being driven (every car fits its own), and as far again as
                    // it gets until the next look (the drawn car is up to one physics step behind its body).
                    if (onFoot || !shell || speed < SmashSpeed || away > 100f || !Autumn21Mesh.IsPumpkin(item.kind)) continue;
                    var local = Quaternion.Inverse(Valley.CarRot) * (pos - player) - shell.center;
                    float ahead = speed * (dt + Time.fixedDeltaTime);
                    if (local.y < -2f || local.y > 1f || Mathf.Abs(local.x) > shell.size.x * .5f + item.radius ||
                        Mathf.Abs(local.z) > shell.size.z * .5f + item.radius + ahead) continue;
                    Fly(shards, pos + Vector3.up * .15f, velocity * .45f, 7, 1f, 2.5f);
                    smashed.Add(item.id);
                    Object.Destroy(item.at.gameObject);
                    site.loose.RemoveAt(i);
                }
        }

        static void Fly(ParticleSystem p, Vector3 from, Vector3 wake, int count, float size, float life)
        {
            for (int i = 0; i < count; i++)
            {
                var e = new ParticleSystem.EmitParams
                {
                    position = from,
                    velocity = Vector3.ClampMagnitude(wake, 8f) + new Vector3(Mathf.Cos(i * 2.4f) * 2.2f, 2f + i % 5 * .5f, Mathf.Sin(i * 2.4f) * 2.2f),
                    startLifetime = life,
                    startSize = size,
                    rotation3D = new Vector3(i * 47f, i * 83f, i * 29f)
                };
                p.Emit(e, 1);
            }
        }

        internal bool StandNear(Vector2 player)
        {
            var key = WorldData.Cell(player);
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    if (sites.TryGetValue(key + new Vector2Int(x, y), out var site))
                        foreach (var at in site.stands)
                            if ((at - player).sqrMagnitude < StandReach * StandReach) return true;
            return false;
        }

        // The walker is no physics body: SolidWorld asks for these shapes (Solid8Around).
        internal void Solids(Vector2 p, float reach, Solid8Shape[] into, ref int n)
        {
            var first = WorldData.Cell(p - Vector2.one * (reach + 2f));
            var last = WorldData.Cell(p + Vector2.one * (reach + 2f));
            for (int x = first.x; x <= last.x; x++)
                for (int y = first.y; y <= last.y; y++)
                {
                    if (!sites.TryGetValue(new Vector2Int(x, y), out var site)) continue;
                    foreach (var s in site.solids) Take(s, p, reach, into, ref n);
                    foreach (var item in site.loose) if (item.solid != null) Take(item.solid, p, reach, into, ref n);
                }
        }

        static void Take(Solid8Shape s, Vector2 p, float reach, Solid8Shape[] into, ref int n)
        {
            float near = s.Reach + reach;
            if (n < into.Length && (s.c - p).sqrMagnitude <= near * near) into[n++] = s;
        }

        // ---------------------------------------------------------------- rural farm stand planner
        void PlanFarmStands()
        {
            plannedStands.Clear();
            if (data == null || data.roads == null) return;

            var center = new Vector2(-380f, 1560f);
            var campus = new Vector2(-1155f, 83f);
            var college = new Vector2(-213f, 2112f);
            var commercial = new Vector2(-2689f, 3491f);
            var pond = new Vector2(-250f, -2900f);

            // Deterministic candidate selection across rural roads outside the center.
            // Target 10 stands (strictly within 8..12).
            float[] spacings = { 680f, 440f, 260f };
            for (int pass = 0; pass < spacings.Length && plannedStands.Count < 10; pass++)
            {
                float minGap2 = spacings[pass] * spacings[pass];
                for (int r = 0; r < data.roads.Length && plannedStands.Count < 10; r++)
                {
                    var road = data.roads[r];
                    if (road == null || road.type < 1 || road.type > 2 || string.IsNullOrEmpty(road.name)) continue;
                    var pts = road.points;
                    if (pts == null || pts.Length < 3) continue;

                    // Test middle segments of the road (away from endpoints).
                    int segCount = pts.Length - 1;
                    int midSeg = segCount / 2;
                    for (int offset = 0; offset < segCount && plannedStands.Count < 10; offset++)
                    {
                        int i = (midSeg + offset) % segCount;
                        Vector2 a = pts[i], b = pts[i + 1];
                        Vector2 ab = b - a;
                        float len = ab.magnitude;
                        if (len < 22f) continue;

                        Vector2 rp = (a + b) * .5f;
                        // Stay within surveyed valley road network, outside downtown/campus/college/commercial/pond.
                        if (rp.x < -3000f || rp.x > 1800f || rp.y < -3100f || rp.y > 7000f) continue;
                        if ((rp - center).sqrMagnitude < 1250f * 1250f) continue;
                        if ((rp - campus).sqrMagnitude < 860f * 860f) continue;
                        if ((rp - college).sqrMagnitude < 460f * 460f) continue;
                        if ((rp - commercial).sqrMagnitude < 780f * 780f) continue;
                        if ((rp - pond).sqrMagnitude < 380f * 380f) continue;

                        // Keep well away from other planned farm stands.
                        bool tooClose = false;
                        for (int k = 0; k < plannedStands.Count; k++)
                        {
                            if ((plannedStands[k].roadPoint - rp).sqrMagnitude < minGap2) { tooClose = true; break; }
                        }
                        if (tooClose) continue;

                        // Must not be near either end of the road or any junction with another road.
                        if ((rp - pts[0]).sqrMagnitude < 30f * 30f || (rp - pts[pts.Length - 1]).sqrMagnitude < 30f * 30f) continue;
                        if (IsNearJunction(data, rp, road.id, road.name, 30f)) continue;

                        float hw = road.widths != null ? (road.widths[i] + road.widths[i + 1]) * .25f : WorldData.HalfWidths[road.type];
                        Vector2 along = ab / len;
                        int side = Valley.Hash01(road.id, i + 21) < .5f ? 1 : -1;
                        Vector2 outward = new Vector2(-along.y, along.x) * side;
                        Vector2 pos = rp + outward * (hw + 4.8f);

                        if (data.spans.At(pos) != null || data.controls.Pond(pos)) continue;
                        if (data.lakes.Nearby(WorldData.Cell(pos)) && data.lakes.Distance(pos) > -8f) continue;
                        if (SlopeTan(data, pos) > .24f) continue; // gentle roadside slope for a 2.5m stand

                        plannedStands.Add(new PlannedStand
                        {
                            roadPoint = rp,
                            outward = outward,
                            along = along,
                            roadHalfWidth = hw,
                            roadId = road.id,
                            roadName = road.name,
                            cell = WorldData.Cell(pos)
                        });
                        break;
                    }
                }
            }
        }

        static bool IsNearJunction(WorldData data, Vector2 p, int ownRoadId, string ownName, float minDist)
        {
            float d2 = minDist * minDist;
            // Check stop/signal bars in this cell.
            var dist = data.controls.Get(WorldData.Cell(p));
            if (dist != null)
            {
                for (int i = 0; i < dist.bars.Count; i++)
                    if ((dist.bars[i].point - p).sqrMagnitude < d2) return true;
            }
            // Check every other road in data.roads via fast AABB rejection.
            var roads = data.roads;
            for (int r = 0; r < roads.Length; r++)
            {
                if (r == ownRoadId) continue;
                var other = roads[r];
                if (other == null || other.points == null || other.name == ownName) continue;
                var pts = other.points;
                for (int i = 1; i < pts.Length; i++)
                {
                    Vector2 a = pts[i - 1], b = pts[i];
                    if (Mathf.Max(a.x, b.x) < p.x - minDist || Mathf.Min(a.x, b.x) > p.x + minDist ||
                        Mathf.Max(a.y, b.y) < p.y - minDist || Mathf.Min(a.y, b.y) > p.y + minDist) continue;
                    Vector2 ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, .001f));
                    if ((a + ab * t - p).sqrMagnitude < d2) return true;
                }
            }
            return false;
        }

        void PlaceCommonPumpkins(List<Prop> bucket, WorldData.Tile tile, Vector2Int key)
        {
            // Neat row of pumpkins along the open north lawn of Amherst Town Common
            // (bounded by Main St ~1606 north, S. Pleasant ~-392 west, Boltwood ~-338 east, Spring St ~1685 south).
            int placed = 0;
            for (int i = 0; i < 14 && placed < 12; i++)
            {
                float x = -384f + i * 2.9f;
                int salt = 8800 + i;
                int kind;
                if (i % 3 == 1)
                    kind = Autumn21Mesh.CarvedBase + (i / 3) % Autumn21Mesh.CarvedCount;
                else
                    kind = Autumn21Mesh.PumpkinKind(i % Autumn21Mesh.PumpkinShapes, i % 2);

                float[] ys = { 1622f, 1626f, 1631f, 1637f, 1644f, 1652f };
                for (int yi = 0; yi < ys.Length; yi++)
                {
                    var p = new Vector2(x, ys[yi]);
                    // Face north toward Main Street (0, -1 in map space => +Z in world space).
                    var fwd = new Vector2((Valley.Hash01(salt, 1) - .5f) * .3f, -1f).normalized;
                    if (TryAddProp(bucket, tile, key, kind, p, fwd, 1.05f, 0f, false, false, 2.0f, salt))
                    {
                        placed++;
                        break;
                    }
                }
            }
        }

        void PlaceFarmStand(List<Prop> bucket, WorldData.Tile tile, Vector2Int key, int standIdx)
        {
            var st = plannedStands[standIdx];
                        float[] alongShifts = { 0f, 6f, -6f, 12f, -12f, 18f, -18f };
            float[] outExtras = { 5.0f, 5.8f, 6.6f, 4.6f };

            for (int flip = 0; flip < 2; flip++)
            {
                Vector2 outward = flip == 0 ? st.outward : -st.outward;
                for (int ai = 0; ai < alongShifts.Length; ai++)
                {
                    Vector2 rp = st.roadPoint + st.along * alongShifts[ai];
                    if (IsNearJunction(data, rp, st.roadId, st.roadName, 24f)) continue;
                    for (int oi = 0; oi < outExtras.Length; oi++)
                    {
                        Vector2 p = rp + outward * (st.roadHalfWidth + outExtras[oi]);
                        // Room inside the cell for the whole arrangement.
                        var rim = Vector2.one * 3.5f;
                        if (WorldData.Cell(p - rim) != key || WorldData.Cell(p + rim) != key) continue;
                        // Farm stand must be at least 3 m beside the road edge, never on it.
                        Vector2 faceRoad = -outward;
                        int baseId = 500000 + standIdx * 100;
                        if (!TryAddProp(bucket, tile, key, Autumn21Mesh.FarmStand, p, faceRoad, 1f, 0f, true, true, 3.0f, baseId))
                            continue;

                        // Surround the stand with rustic autumn props & hand-written signs (all >= 3 m from road).
                        // Offsets are (along the road, toward the road), clear of the roof's footprint.
                        Vector2 side = st.along;
                        Vector2 At(float s, float f) => p + side * s + faceRoad * f;
                        TryAddProp(bucket, tile, key, Autumn21Mesh.SignBase + (standIdx % 2 == 0 ? 0 : 4),
                            At(2.2f, .5f), faceRoad, 1f, 0f, false, false, 3.0f, baseId + 1);
                        TryAddProp(bucket, tile, key, Autumn21Mesh.SignBase + ((standIdx + 1) % Autumn21Mesh.SignCount),
                            At(-2.3f, .6f), faceRoad, 1f, 0f, false, false, 3.0f, baseId + 2);
                        bool hay = false;
                        for (int k = 0; k < 4 && !hay; k++)
                        {
                            Vector2 spot = k == 0 ? At(-2.0f, -.2f) : k == 1 ? At(-2.0f, -.9f) : At(k == 2 ? -1.0f : 1.0f, -1.6f);
                            hay = TryAddProp(bucket, tile, key, Autumn21Mesh.HaySquare, spot, faceRoad, 1f, 0f, false, false, 3.0f, baseId + 3);
                        }
                        TryAddProp(bucket, tile, key, Autumn21Mesh.Wheelbarrow,
                            At(2.15f, -.55f), (faceRoad + side * .4f).normalized, 1f, 0f, false, false, 3.0f, baseId + 4);
                        for (int k = 0, put = 0; k < 14 && put < 4; k++)
                        {
                            int pk = put == 0 ? Autumn21Mesh.CarvedBase + (standIdx & 3)
                                : Autumn21Mesh.PumpkinKind((standIdx + k) % Autumn21Mesh.PumpkinShapes, k % 2);
                            // A row in front of the counter, then a second one behind the stand if that is taken.
                            Vector2 pp = k < 7 ? At(-1.7f + k * .68f, 1.3f + (k & 1) * .22f)
                                               : At(-1.7f + (k - 7) * .68f, -1.35f - (k & 1) * .22f);
                            if (TryAddProp(bucket, tile, key, pk, pp, faceRoad, .95f + (k % 3) * .1f, 0f, false, false, 3.0f, baseId + 10 + k))
                                put++;
                        }
                        return;
                    }
                }
            }
        }

        void PlaceHouseYard(List<Prop> bucket, WorldData.Tile tile, Vector2Int key, WorldData.Footprint h)
        {
            var road = data.Nearest(tile, h.center);
            float away = road.distance - road.width;
            if (away < 3.0f || away > 48f || road.type > 3) return;

            int bNum = BuildingId(h);

            // Work out the front of the house from its footprint and the nearest road.
            var toStreet = (road.point - h.center) / Mathf.Max(road.distance, .01f);
            Vector2 ax = new Vector2(h.cos, h.sin), ay = new Vector2(-h.sin, h.cos);
            float dx = Vector2.Dot(ax, toStreet), dy = Vector2.Dot(ay, toStreet);
            bool onX = Mathf.Abs(dx) > Mathf.Abs(dy);
            Vector2 front = onX ? ax * Mathf.Sign(dx) : ay * Mathf.Sign(dy);
            Vector2 right = new Vector2(-front.y, front.x);
            float frontEdge = onX ? h.half.x : h.half.y;
            float halfWidth = onX ? h.half.y : h.half.x;

            // Refine frontEdge from exact polygon outline when available.
            if (h.poly != null && h.poly.Length >= 3)
            {
                float maxF = 0f;
                for (int i = 0; i < h.poly.Length; i++)
                {
                    float pf = Vector2.Dot(h.poly[i] - h.center, front);
                    if (pf > maxF) maxF = pf;
                }
                if (maxF > 1.5f) frontEdge = maxF;
            }

            float Roll(int salt) => Valley.Hash01(bNum, salt);

            float tier = Roll(2101);
            int hand = Roll(2102) < .5f ? -1 : 1;
            bool isBig = tier < .10f;
            bool isDoorstep = tier >= .10f && tier < .55f;

            // The wall where the wreath hangs: the farthest outline edge on the line beside the entry. The house's
            // overall front (frontEdge) can lie metres ahead of it on an L-shaped house or beside a garage.
            float WallAt(float across)
            {
                if (h.poly == null || h.poly.Length < 3) return Mathf.Abs(across) <= halfWidth ? frontEdge : -1f;
                Vector2 from = h.center + right * across;
                float best = -1f;
                for (int i = 0, j = h.poly.Length - 1; i < h.poly.Length; j = i++)
                {
                    Vector2 a = h.poly[j], e = h.poly[i] - a, w = a - from;
                    float denom = front.x * e.y - front.y * e.x;
                    if (Mathf.Abs(denom) < 1e-6f) continue;
                    float t = (w.x * e.y - w.y * e.x) / denom, u = (w.x * front.y - w.y * front.x) / denom;
                    if (u >= 0f && u <= 1f && t > best) best = t;
                }
                return best;
            }
            void HangWreath(int salt)
            {
                float t = WallAt(hand * .75f);
                if (t > 0f)
                    TryAddProp(bucket, tile, key, Autumn21Mesh.Wreath,
                        h.center + front * (t + .06f) + right * (hand * .75f), front, 1f, 1.35f, false, false, .5f, salt, true);
            }

            Vector2 doorBase = h.center + front * (frontEdge + .95f);

            if (isBig)
            {
                // Big arrangement: scarecrow + hay bales + 2..5 pumpkins + corn bundle + mum + optional wheelbarrow/sign/wreath.
                float yardDepth = Mathf.Clamp(away - frontEdge - 2.0f, 1.8f, 6.0f);
                Vector2 focal = h.center + front * (frontEdge + Mathf.Min(3.4f, yardDepth * .65f)) + right * (hand * Mathf.Min(2.0f, halfWidth * .45f));

                int pose = Autumn21Mesh.ScarecrowBase + Valley.HashInt(bNum ^ 2111, Autumn21Mesh.ScarecrowCount);
                bool crowUp = TryAddProp(bucket, tile, key, pose, focal, front, 1f, 0f, false, false, .6f, bNum ^ 11);
                int crow = bucket.Count - 1;

                // Square hay bale beside scarecrow; rural large yards also get a round bale.
                bool hay = false;
                for (int k = 0; k < 3 && !hay; k++)
                {
                    Vector2 spot = k == 2 ? focal - front * .9f : focal + right * (hand * (k == 0 ? -1.7f : 1.7f)) - front * .25f;
                    hay = TryAddProp(bucket, tile, key, Autumn21Mesh.HaySquare, spot,
                        (front + right * (hand * .25f)).normalized, 1f, 0f, false, false, .6f, bNum ^ 12);
                }
                if (away > 12f && Roll(2113) < .45f)
                {
                    TryAddProp(bucket, tile, key, Autumn21Mesh.HayRound, focal + right * (hand * 1.8f) + front * .8f,
                        right, 1f, 0f, false, false, .8f, bNum ^ 13);
                }
                // A scarecrow without any hay is not the arrangement: leave it out.
                if (crowUp && bucket.Count == crow + 1) bucket.RemoveAt(crow);

                // Porch pumpkins and corn stalks are KerbsideProps': here only a jack-o'-lantern and a pot of mums.
                if (Roll(2115) < .65f)
                    TryAddProp(bucket, tile, key, Autumn21Mesh.CarvedBase + Valley.HashInt(bNum, Autumn21Mesh.CarvedCount),
                        focal + front * .8f, front, 1f, 0f, false, false, .5f, bNum ^ 20);
                TryAddProp(bucket, tile, key, Mum, doorBase + right * (hand * 1.05f), front, 1f, 0f, false, false, .5f, bNum ^ 32);

                // Wheelbarrow or funny hand-written yard sign.
                if (Roll(2133) < .5f)
                {
                    TryAddProp(bucket, tile, key, Autumn21Mesh.Wheelbarrow,
                        focal - right * (hand * 2.1f) + front * .9f, (front - right * (hand * .5f)).normalized, 1f, 0f, false, false, .6f, bNum ^ 33);
                }
                if (Roll(2134) < .6f)
                {
                    int sign = Autumn21Mesh.SignBase + Valley.HashInt(bNum ^ 2135, Autumn21Mesh.SignCount);
                    TryAddProp(bucket, tile, key, sign,
                        focal + front * 1.7f - right * (hand * .7f), front, 1f, 0f, false, false, .8f, bNum ^ 34);
                }
                if (Roll(2136) < .5f) HangWreath(bNum ^ 35);
            }
            else if (isDoorstep)
            {
                // About 45% of houses: a jack-o'-lantern or a pot of mums by the steps.
                if (Roll(2141) < .35f)
                    TryAddProp(bucket, tile, key, Autumn21Mesh.CarvedBase + Valley.HashInt(bNum, Autumn21Mesh.CarvedCount),
                        doorBase + right * (hand * .85f), front, 1f, 0f, false, false, .5f, bNum ^ 40);
                if (Roll(2160) < .60f)
                    TryAddProp(bucket, tile, key, Mum, doorBase - right * (hand * 1.15f), front, 1f, 0f, false, false, .5f, bNum ^ 61);
                if (Roll(2163) < .28f) HangWreath(bNum ^ 63);
                if (Roll(2164) < .22f && away > 7f)
                {
                    int sign = Autumn21Mesh.SignBase + Valley.HashInt(bNum ^ 2165, Autumn21Mesh.SignCount);
                    TryAddProp(bucket, tile, key, sign,
                        doorBase + front * 2.1f + right * (hand * 1.4f), front, 1f, 0f, false, false, .8f, bNum ^ 64);
                }
                if (Roll(2166) < .14f && away > 8f)
                {
                    TryAddProp(bucket, tile, key, Autumn21Mesh.Wheelbarrow,
                        doorBase + front * 1.6f - right * (hand * 2.1f), (front + right * (hand * .4f)).normalized, 1f, 0f, false, false, .6f, bNum ^ 65);
                }
            }

        }

        // Validates every placement rule: never on roads, sidewalks, drives, parking places,
        // inside walls, in water, or on slopes > 20 degrees.
        bool TryAddProp(List<Prop> bucket, WorldData.Tile tile, Vector2Int key, int kind, Vector2 p, Vector2 forward,
            float scale, float extraLift, bool isStand, bool strictSlope, float minRoadClear, int salt, bool wallMounted = false)
        {
            if (WorldData.Cell(p) != key) return false;
            var town = game.TownView;
            float r = kindRadius[kind] * scale;

            // 1. Check paving & surface type: never on asphalt (1), concrete/sidewalk (2), or water/sand.
            // A wreath hangs on the wall, so the ground under it does not matter.
            if (!wallMounted)
            {
                if (town.Paving(p) > 0) return false;
                var gKind = game.GroundKind(p, true);
                if (gKind == Valley.Ground.Asphalt || gKind == Valley.Ground.Concrete ||
                    gKind == Valley.Ground.Water || gKind == Valley.Ground.Sand) return false;
            }
            if (data.spans.At(p) != null || data.controls.Pond(p)) return false;

            // 2. Road edge clearance (farm stands >= 3 m; yard props >= minRoadClear).
            var road = data.Nearest(tile, p);
            if (road.distance - road.width < minRoadClear + r * .5f) return false;

            // 3. Raised walk / porch step check (skip for wall-mounted wreaths).
            if (!wallMounted && town.WalkLift(p) > .04f) return false;

            // 4. Slope check (<= 20 degrees; stricter for wide farm stands).
            float maxTan = strictSlope ? .24f : MaxSlopeTan;
            if (SlopeTan(data, p) > maxTan) return false;

            // 5. Building, barrier, water, driveway, tree trunk, porch floor, and parking-lot check.
            float blockMargin = wallMounted ? .04f : r + .12f;
            if (!wallMounted && InSolids(p, blockMargin)) return false;
            if (!wallMounted && town.Autumn21Blocked21(p, blockMargin)) return false;
            if (wallMounted && (town.Crash8Water(p, .5f) || town.KerbsideDriveway(p) || town.Autumn21InLot21(p, .2f))) return false;

            // For large props (farm stands, hay bales, wheelbarrows), sample 4 perimeter corners too.
            if (r > .45f && !wallMounted)
            {
                Vector2 side = new Vector2(-forward.y, forward.x);
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector2 c = p + side * (sx * r * .75f) + forward * (sz * r * .75f);
                        if (town.Paving(c) > 0 || InSolids(c, .08f) || town.Autumn21Blocked21(c, .08f)) return false;
                        var cr = data.Nearest(tile, c);
                        if (cr.distance - cr.width < minRoadClear) return false;
                        if (SlopeTan(data, c) > maxTan) return false;
                    }
            }

            // 6. Avoid overlapping existing Autumn21 props in this cell (ground rectangles, not circles).
            Vector2 half = kindHalf[kind] * scale;
            Vector2 face = forward.sqrMagnitude > 1e-6f ? forward.normalized : new Vector2(0f, -1f);
            if (!wallMounted)
            {
                for (int i = 0; i < cellProps.Count + bucket.Count; i++)
                {
                    var o = i < cellProps.Count ? cellProps[i] : bucket[i - cellProps.Count];
                    if (o.kind == Autumn21Mesh.Wreath) continue;
                    if (Overlap(p, face, half, o.map, o.fwd, o.half, .04f)) return false;
                }
                // Also avoid overlapping KerbsideProps.
                kerbScratch.Clear();
                KerbsideProps.Near(p, r + .45f, kerbScratch);
                if (kerbScratch.Count > 0) return false;
            }

            int propId = PropId(salt, p, kind);
            byte flags = 0;
            if (Autumn21Mesh.IsPhysicsProp(kind)) flags |= FlagPhysics;
            if (isStand) flags |= FlagStand;
            if (smashed.Contains(propId)) return false;

            Vector3 worldPos = data.World(p, extraLift);
            Quaternion rot = Tilt(kind, p, Quaternion.LookRotation(new Vector3(face.x, 0f, -face.y), Vector3.up));
            Vector3 scl = new Vector3(scale, scale, scale);
            var prop = new Prop
            {
                id = propId,
                kind = (byte)kind,
                flags = flags,
                map = p,
                pos = worldPos,
                rot = rot,
                scale = scl,
                pose = Matrix4x4.TRS(worldPos, rot, scl),
                radius = r,
                height = kindHeight[kind] * scale,
                half = half,
                fwd = face
            };
            bool crow = kind >= Autumn21Mesh.ScarecrowBase && kind < Autumn21Mesh.ScarecrowBase + Autumn21Mesh.ScarecrowCount;
            if (crow || kind == Autumn21Mesh.FarmStand || Autumn21Mesh.IsHay(kind))
            {
                prop.solid = new Solid8Shape { circle = crow, r = .2f, walk = .24f, source = Solid8Source.Prop, hx = half.x, hz = half.y };
                // The stand stops a walker at its counter, not at the eaves of its roof.
                if (kind == Autumn21Mesh.FarmStand) { prop.solid.hx = 1.23f; prop.solid.hz = .61f; }
                MoveSolid(prop.solid, prop.map, prop.rot, prop.height);
            }
            bucket.Add(prop);
            return true;
        }

        static int PropId(int salt, Vector2 p, int kind) =>
            unchecked((int)((uint)salt * 2654435761u ^ (uint)(Mathf.RoundToInt(p.x * 10f) * 73856093) ^ (uint)(Mathf.RoundToInt(p.y * 10f) * 19349663) ^ (uint)kind));

        bool InSolids(Vector2 p, float margin)
        {
            for (int i = 0; i < buildSolids.Count; i++)
            {
                var h = buildSolids[i];
                float reach = h.half.x + h.half.y + Mathf.Max(margin, .15f);
                if (Mathf.Abs(p.x - h.center.x) > reach || Mathf.Abs(p.y - h.center.y) > reach) continue;
                if (h.Contains(p, margin) || h.Contains(p, .15f, true)) return true;
            }
            return false;
        }

        // Separating axes of two ground rectangles (half.x across the facing, half.y along it).
        static bool Overlap(Vector2 a, Vector2 aFwd, Vector2 aHalf, Vector2 b, Vector2 bFwd, Vector2 bHalf, float gap)
        {
            Vector2 d = b - a;
            float reach = aHalf.magnitude + bHalf.magnitude + gap;
            if (d.sqrMagnitude >= reach * reach) return false;
            var aSide = new Vector2(-aFwd.y, aFwd.x);
            var bSide = new Vector2(-bFwd.y, bFwd.x);
            for (int i = 0; i < 4; i++)
            {
                Vector2 u = i == 0 ? aSide : i == 1 ? aFwd : i == 2 ? bSide : bFwd;
                float pa = aHalf.x * Mathf.Abs(Vector2.Dot(aSide, u)) + aHalf.y * Mathf.Abs(Vector2.Dot(aFwd, u));
                float pb = bHalf.x * Mathf.Abs(Vector2.Dot(bSide, u)) + bHalf.y * Mathf.Abs(Vector2.Dot(bFwd, u));
                if (Mathf.Abs(Vector2.Dot(d, u)) > pa + pb + gap) return false;
            }
            return true;
        }

        // Low things lie along the slope; whatever stands on a post stays upright. Map y points south.
        Quaternion Tilt(int kind, Vector2 p, Quaternion upright)
        {
            if (!(Autumn21Mesh.IsPumpkin(kind) || Autumn21Mesh.IsHay(kind) || kind == Autumn21Mesh.Wheelbarrow ||
                  kind >= Autumn21Mesh.MumBase && kind < Autumn21Mesh.MumBase + Autumn21Mesh.MumCount)) return upright;
            float hx = data.Height(p + new Vector2(.5f, 0f)) - data.Height(p - new Vector2(.5f, 0f));
            float hy = data.Height(p + new Vector2(0f, .5f)) - data.Height(p - new Vector2(0f, .5f));
            return Quaternion.FromToRotation(Vector3.up, new Vector3(-hx, 1f, hy).normalized) * upright;
        }

        void MoveSolid(Solid8Shape s, Vector2 map, Quaternion rot, float height)
        {
            s.c = map;
            var across = rot * Vector3.right;
            var axis = new Vector2(across.x, -across.z);
            s.axis = axis.sqrMagnitude > 1e-4f ? axis.normalized : Vector2.right;
            float ground = data.Height(map);
            s.y0 = ground - .2f;
            s.y1 = ground + height;
        }

        internal static float SlopeTan(WorldData data, Vector2 p)
        {
            float hL = data.Height(new Vector2(p.x - .5f, p.y));
            float hR = data.Height(new Vector2(p.x + .5f, p.y));
            float hD = data.Height(new Vector2(p.x, p.y - .5f));
            float hU = data.Height(new Vector2(p.x, p.y + .5f));
            float dx = hR - hL;
            float dz = hU - hD;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
