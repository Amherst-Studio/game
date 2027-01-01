using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Amherst
{
    sealed partial class Rooms19Host
    {
        // The renderer uploads each part once and discards its CPU data.
        // Keep only upward, floor-level triangles from the packed floor finishes.
        internal sealed class RoomNavigation
        {
            internal readonly Rooms19Live site;
            readonly List<Vector3> floor = new();
            internal readonly NavMeshQueryFilter filter;
            internal NavMeshLink link;
            internal Vector3 pavement;
            internal float retry;
            internal readonly int walkable = NavMesh.GetAreaFromName("Walkable");
            NavMeshData data;
            internal NavMeshDataInstance instance;

            internal RoomNavigation(Rooms19Live site)
            {
                filter = new NavMeshQueryFilter {
                    agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID, areaMask = 1 << walkable
                };
                this.site = site;
                site.reading = site.reading.ContinueWith(
                    read => CaptureFloor(read.GetAwaiter().GetResult()),TaskScheduler.Default);
            }

            Rooms19Part[] CaptureFloor(Rooms19Part[] parts)
            {
                foreach (var part in parts)
                {
                    if (part.kind is not (Rooms19File.Boards or Rooms19File.Tile or Rooms19File.Weave or Rooms19File.Concrete)) continue;
                    Vector3 Point(int i) => part.vertices[part.indices[i]].pos;
                    for (int i = 0; i < part.indices.Length; i += 3)
                    {
                        Vector3 a = Point(i), b = Point(i+1), c = Point(i+2);
                        if (a.y != 0 || b.y != 0 || c.y != 0 || Vector3.Cross(b-a,c-a).y <= 0) continue;
                        floor.Add(a);
                        floor.Add(b);
                        floor.Add(c);
                    }
                }
                return parts;
            }

            internal void Build()
            {
                if (floor.Count == 0) return;
                var mesh = new Mesh { name = site.room.name + " walk floor" };
                mesh.SetVertices(floor);
                mesh.SetTriangles(Enumerable.Range(0,floor.Count).ToArray(),0);
                var sources = new List<NavMeshBuildSource>(1+site.room.boxes.Length) {
                    new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh,
                        sourceObject = mesh, transform = Matrix4x4.identity, area = walkable }
                };
                int blocked = NavMesh.GetAreaFromName("Not Walkable");
                foreach (var box in site.room.boxes)
                {
                    if (box.z0 >= 1.5f || box.z1 <= .25f || box.hx <= 0 || box.hy <= 0) continue;
                    sources.Add(new NavMeshBuildSource {
                        shape = NavMeshBuildSourceShape.Box, area = blocked,
                        transform = Matrix4x4.TRS(new Vector3(box.x,1.1f,box.y),
                            Quaternion.Euler(0,-box.yaw,0),Vector3.one),
                        size = new Vector3(2*box.hx,2,2*box.hy)
                    });
                }
                var settings = NavMesh.GetSettingsByIndex(0);
                // The packed floor extends to the walls. Give boxes a low underside
                // above it so the bake removes their footprints and erodes the edges.
                settings.agentRadius = .36f;
                settings.overrideVoxelSize = true;
                settings.voxelSize = .06f;
                var bounds = mesh.bounds;
                bounds.Expand(new Vector3(1,6,1));
                var build = data = new NavMeshData(filter.agentTypeID);
                NavMeshBuilder.UpdateNavMeshDataAsync(build,settings,sources,bounds).completed += _ => {
                    Destroy(mesh);
                    if (!build || build != data || !site.root) return;
                    instance = NavMesh.AddNavMeshData(data,site.root.position,site.root.rotation);
                    if (instance.valid) instance.owner = site.root.gameObject;
                };
            }

            internal bool Sample(Vector3 point, float lateral, out Vector3 at)
            {
                bool found = NavMesh.SamplePosition(point,out var hit,.25f,filter);
                at = hit.position;
                var d = at-point;
                return found && Mathf.Abs(d.y) <= .2f && d.x*d.x+d.z*d.z <= lateral*lateral;
            }

            internal IEnumerable<(float x,float y,float yaw)> Destinations() =>
                site.room.actions.Select(a => (a.x,a.y,a.yaw))
                    .Concat(site.room.spots.Where(s => !s.staff && !s.sit).Select(s => (s.x,s.y,s.yaw)))
                    .Where(p => p.y >= 1.5f)
                    .OrderBy(p => p.x*p.x+p.y*p.y)
                    .Where(p => site.room.Walkable(p.x,p.y));

            internal void Remove()
            {
                if (link) link.enabled = false;
                link = null;
                var build = data;
                data = null;
                if (instance.valid) instance.Remove();
                else if (build) NavMeshBuilder.Cancel(build);
                if (build) Destroy(build);
            }
        }

        readonly Dictionary<Rooms19Live,RoomNavigation> navigation = new();

        void UpdateNavigation(Rooms19Live site)
        {
            if (visits.TryGetValue(site.room,out var visit))
            {
                if (Valley.Time >= visit.until) EndVisit(visit);
                else if (visit.agent && visit.agent.isOnNavMesh && visit.agent.isStopped != Valley.Paused)
                    visit.agent.isStopped = Valley.Paused;
            }
            var nav = navigation[site];
            if (!nav.instance.valid) return;
            bool ready = site.leaf.isActiveAndEnabled && !site.leaf.Locked;
            bool open = site.room.Open(Valley.Hour);
            if (nav.link)
            {
                // Changing direction recreates a link. Let an occupant clear it first.
                if (!nav.link.occupied) nav.link.bidirectional = open;
                bool active = ready && (open || HasVisitor(site));
                if (nav.link.activated != active) nav.link.activated = active;
                return;
            }
            // A street tile can finish after its building.
            if (!ready || !open || Time.time < nav.retry) return;
            nav.retry = Time.time+.5f;
            var room = site.room;
            // Use the right flight past Town Hall's central rail.
            bool stairs = room.name == "townhall";
            float lane = stairs ? room.doorWidth*.25f : 0;
            if (!room.Walkable(lane,1) || !nav.Sample(site.World(lane,1),.08f,out var landing)) return;
            for (float depth = .25f; depth <= 4; depth += .25f)
            {
                var map = room.Map(lane,-depth);
                if (!game.Rooms19Clear(map) || Rooms19Room.InRing(room.outline,lane,-depth)) return;
                if (depth < (stairs ? 2.5f : 1.25f)) continue;
                var ground = new Vector3(map.x,game.Rooms19Ground(map),-map.y);
                if (!nav.Sample(ground,.13f,out var street)) continue;
                var outside = site.leaf.transform.InverseTransformPoint(street);
                if (Mathf.Abs(outside.x)+BodyRadius > room.doorWidth*.5f || outside.z >= -1 ||
                    (stairs && outside.x < .31f) || !game.Rooms19Clear(new Vector2(street.x,-street.z))) continue;
                nav.pavement = street;
                var link = nav.link = site.leaf.gameObject.AddComponent<NavMeshLink>();
                link.agentTypeID = nav.filter.agentTypeID;
                link.area = nav.walkable;
                link.startPoint = link.transform.InverseTransformPoint(landing);
                link.endPoint = outside;
                return;
            }
        }
    }
}
