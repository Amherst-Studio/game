using UnityEngine;
using UnityEngine.AI;

namespace Amherst
{
    sealed partial class Rooms19Host
    {
        const float BodyRadius = .24f;
        ShopCart cart;
        static bool Continuous(Rooms19Room room) =>
            !room.lift && (room.doorType == "hinge" || room.doorType == "sliding");

        // Only rooms packed with a real opening opt in. The street, floor and
        // visitor stay in world coordinates throughout a crossing.
        void PreparePassages()
        {
            if (playerObstacle)
            {
                playerObstacle.enabled = game.Rooms19Walking;
                if (playerObstacle.enabled) playerObstacle.transform.position = game.Rooms19Feet;
            }
            for (int i = 0; i < live.Length; ++i)
            {
                var site = live[i];
                if (site == null || !site.ready || site.failed || !Continuous(site.room)) continue;
                var room = site.room;
                var at = game.Rooms19Player;
                var center = doors[i][0];
                float distance2 = (at - center).sqrMagnitude;
                if (site != inside && distance2 > 24*24 && !HasVisitor(site))
                {
                    if (site.aperture != null) RetirePassage(site);
                    continue;
                }
                // Cutting an opening into a facade takes 6 ms. During a character switch it waits for the landing.
                if (site.aperture == null && site != inside && game.Switch30Transition) continue;
                if (site != inside && !HasVisitor(site) && planned[site] != Stamp(room)) Plan(site);
                if (site.aperture == null)
                {
                    site.aperture = new PublicHall(site);
                    site.root.gameObject.SetActive(true);
                    site.leaf = Doorway.Create(site.root,site.World(0,0),site.root.forward,
                        room.doorWidth,room.doorHeight,room.doorType == "sliding");
                    if (room.name == "homedepot" && !cart) cart = ShopCart.Create(site);
                    if (room.name == "homedepot" && cart && !cart.TryGetComponent<NavMeshObstacle>(out _))
                    {
                        var obstacle = cart.gameObject.AddComponent<NavMeshObstacle>();
                        obstacle.shape = NavMeshObstacleShape.Box;
                        obstacle.center = new Vector3(0,.5f,0);
                        obstacle.size = new Vector3(.6f,1,1.03f);
                        obstacle.carving = true;
                        obstacle.carveOnlyStationary = false;
                        obstacle.carvingMoveThreshold = .12f;
                    }
                    navigation[site].Build();
                }
                site.aperture.Tick();
                site.leaf.Locked = !site.aperture.Ready || (site != inside && !room.Open(Valley.Hour) && !HasVisitor(site));
                UpdateNavigation(site);
                if (site != inside) Rooms19Look.Tend(site);
                if (game.Rooms19Walking && distance2 < 16)
                    site.leaf.Sense(new Vector3(at.x,site.floorY,-at.y),Vector3.zero,BodyRadius);
                // Townsfolk publish coordinates even when their render rig is pooled.
                for (int k = 0; k < Valley.WalkerCount; k++)
                {
                    var agent = Valley.Walkers[k];
                    if ((agent.map - center).sqrMagnitude < 16)
                        site.leaf.Sense(agent.pos,new Vector3(agent.vel.x,0,-agent.vel.y),BodyRadius);
                }
                foreach (var guest in site.guests)
                    if (guest.body && guest.body.activeInHierarchy)
                        site.leaf.Sense(guest.floor,Vector3.zero,BodyRadius);
            }
        }

        void RetirePassage(Rooms19Live site)
        {
            if (site.aperture == null) return;
            if (visits.TryGetValue(site.room,out var visit)) EndVisit(visit);
            navigation[site].Remove();
            site.aperture.Restore();
            site.aperture = null;
            if (site.leaf) Destroy(site.leaf.gameObject);
            site.leaf = null;
            if (site.root) site.root.gameObject.SetActive(false);
        }

        internal bool AllowStep(Vector2 from, Vector2 to) =>
            !cart || inside == null || inside.room.name != "homedepot" || cart.AllowStep(from,to);

        float Surface(Rooms19Live site, Vector2 map, float along)
        {
            if (along >= 0) return site.floorY;
            // The west steps rise 164 mm per 327 mm tread. Match the stone
            // landing and taper over each riser to keep the camera continuous.
            if (site.room.name == "townhall")
                return site.floorY - .164f * Mathf.Max(0,(-along-1.129f)/.327f+.5f);
            return Mathf.Lerp(game.Rooms19Ground(map),site.floorY,Mathf.InverseLerp(-1.2f,0,along));
        }

        internal bool TryStep(Vector2 from, Vector2 to, out Vector2 next, out float surface)
        {
            next = from;
            surface = 0;
            if (failed || !game || Fading || !game.Rooms19Free || Valley.Paused) return false;
            for (int i = 0; i < live.Length; ++i)
            {
                var site = live[i];
                if (site == null || !site.leaf || site.failed || (inside != null && inside != site)) continue;
                if ((from-doors[i][0]).sqrMagnitude > 16) continue;
                var room = site.room;
                Vector2 a = room.Local(from), b = room.Local(to);
                float side = room.doorWidth*.5f - BodyRadius;
                bool stairs=room.name=="townhall";
                if (Mathf.Min(a.y,b.y) > 1.4f || Mathf.Max(a.y,b.y) < (stairs?-2.2f:-1.2f) ||
                    Mathf.Min(Mathf.Abs(a.x),Mathf.Abs(b.x)) > side+.01f) continue;
                var feet = new Vector3(from.x,site.floorY,-from.y);
                var dir = (to-from)/Mathf.Max(.001f,Time.deltaTime);
                site.leaf.Sense(feet,new Vector3(dir.x,0,-dir.y),BodyRadius);
                // Leave ordinary walking alone outside the narrow connection.
                if (a.y > .4f && b.y > .4f && room.Walkable(a.x,a.y) && room.Walkable(b.x,b.y)) continue;
                if (a.y <= -.4f && b.y <= -.4f && Mathf.Abs(b.x)>side) continue;
                surface = Surface(site,from,a.y);
                // Keep both flights usable without walking through the rail.
                if(stairs && b.y<-.87f && Mathf.Abs(b.x)<.31f &&
                   (b.y<a.y || Mathf.Abs(b.x)<Mathf.Abs(a.x)))return true;
                // A departing shopper can still hold the leaf open after hours.
                if (inside == null && b.y >= 0 && !room.Open(Valley.Hour)) return true;
                if (Mathf.Abs(b.x)>side || Mathf.Abs(a.x)>side+.01f)
                    return Mathf.Min(a.y,b.y)<.35f && Mathf.Max(a.y,b.y)>-.35f && Mathf.Abs(b.y)<Mathf.Abs(a.y);
                if (b.y < 0 && b.y < a.y && !game.Rooms19Clear(to)) return true;
                if (Stands(room,b.x,b.y,a) || (b.y > 0 && !AllowStep(from,to))) return true;
                // The footprint is inset at a door. Only bridge that inset,
                // never step through shelving, jambs, people or a closing leaf.
                if (b.y > 0)
                {
                    if (b.y > 1.4f && !room.Walkable(b.x,b.y)) return true;
                    foreach (var box in room.boxes)
                        if (box.z0 < 1.5f && box.z1 > .25f && Rooms19Room.InBox(box,b.x,b.y,0)) return true;
                }
                if (Mathf.Min(a.y,b.y) < BodyRadius && Mathf.Max(a.y,b.y) > -BodyRadius &&
                    !site.leaf.CanPass(new Vector3(to.x,site.floorY,-to.y),BodyRadius)) return true;
                next = to;
                surface = Surface(site,to,b.y);
                if (inside == null && b.y >= 0 && a.y <= 0)
                {
                    inside = site; insideAt = i; entryUsed = 0; closing = -1;
                    game.Rooms19Cross(site);
                    Dull(true);
                    Remember(i);
                }
                else if (inside == site && b.y < 0)
                {
                    inside = null; insideAt = -1;
                    CloseCard();
                    Shops15Host.Rooms19Close();
                    game.Rooms19Cross(null);
                    Dull(false);
                    Remember(-1);
                }
                return true;
            }
            return false;
        }

        internal bool OpenSight(Vector2 from, Vector2 to)
        {
            if (failed || book == null) return false;
            foreach (var site in live)
            {
                if (site == null || !site.leaf || !site.leaf.IsOpen ||
                    (from - new Vector2(site.room.x,site.room.y)).sqrMagnitude > 16) continue;
                var room = site.room;
                Vector2 a = room.Local(from), b = room.Local(to);
                if (Mathf.Min(a.y,b.y) > 1 || Mathf.Max(a.y,b.y) < -.18f) continue;
                float half = room.doorWidth*.5f-.1f;
                for (int k=0; k<=20; ++k)
                {
                    var p = Vector2.Lerp(a,b,k*.05f);
                    if (p.y > 1 || p.y < -.16f) continue;
                    if (Mathf.Abs(p.x)>half) return false;
                    if (Mathf.Abs(p.y)<.17f && !site.leaf.CanPass(site.World(p.x,p.y),.1f)) return false;
                }
                return true;
            }
            return false;
        }
    }
}
