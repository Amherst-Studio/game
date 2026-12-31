using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct WildDog22
        {
            public int owner, id;
            public bool active, following, alerted76;
            public Vector3 feet, goal;
            public Quaternion facing;
            public float phase, speed, reveal, think;
        }

        // Use the same anchors as StreetWear, including the transition from a
        // baked pedestrian pose to the articulated wrist on the near rig.
        Vector3 WildHand22(Folk f)
        {
            if (f.near >= 0) return Center77(folkPool[f.near].right,.005f);
            int frame = StreetLife ? StreetFrame(f) : -1;
            if (frame < 0) frame = f.pace < .3f
                ? FolkLooks.FirstIdle + (int)(Mathf.Repeat(f.look2 * .22f, 1) * FolkLooks.IdleFrames)
                : (int)(f.phase * FolkLooks.WalkFrames) % FolkLooks.WalkFrames;
            var size = new Vector3(f.wide, f.scale, f.wide);
            return data.World(f.map, f.lift + .004f) + WildFace22(Direction(f.heading)) *
                Vector3.Scale(wearHand[f.rig, frame], size);
        }

        bool WildDogSpace22(Vector2 p, out Vector3 feet, bool allowStrip = false)
        {
            feet = default;
            if (!allowStrip && cine351Count > 0 && Cine351Inside(p)) return false;
            if (folkWalks.Kind(p) != FolkWalks.Walk || town.Paving(p) == 1) return false;
            var tile = town.Tile(p);
            if (tile == null || WildBank22(tile, p) > -.65f || tile.At(p).a == 21) return false;
            var road = data.Nearest(tile, p);
            if (road.distance < road.width + .22f || ParkedAt(p, .24f)) return false;
            feet = data.World(p, folkWalks.Lift(p) + .004f);
            return !WildObstruction22(p, .24f, feet.y, .7f) && !WildWall22(p, .24f);
        }

        bool WildCompanion22(Folk f, out Vector3 at)
        {
            var dir = Direction(f.heading);
            var side = WildRight22(dir);
            // Keep the dog on the public walk. Tuck behind the walker when
            // the outside of a bend has no room for two abreast.
            if (WildDogSpace22(f.map + dir * .46f + side * .69f, out at)) return true;
            if (WildDogSpace22(f.map - dir * .48f + side * .51f, out at)) return true;
            return WildDogSpace22(f.map - dir * .79f, out at);
        }

        // The morning and evening dog walkers of Routine22 lead their own dogs; they only look the same.
        void RoutineDogs22(WildModels22 models)
        {
            if (Valley.Headless) return;
            foreach (var f in folks)
            {
                if (!f.alive || f.rag != null || (f.wear & Dog22) == 0 || f.dogOwner22 != f.id) continue;
                // Use the same sidewalk height as the other dogs.
                var feet = data.World(f.dog22, folkWalks.Lift(f.dog22) + .004f);
                if (!Valley.Visible(feet, 2.6f)) continue;
                float size = Range22(Valley.CamDistance2(feet));
                if (size <= 0) continue;
                models.Add(WildKind22.Dog, feet, Quaternion.Euler(0, f.dogYaw22 * Mathf.Rad2Deg, 0), size,
                    f.dogStride22, f.dogPace22, .65f, hand: WildHand22(f));
                dogDrawn22++;
            }
        }

        void WildDogs22(WildDog22[] dogs, WildModels22 models, float dt, ref int next)
        {
            dogDrawn22 = 0;
            if (!folkReady || !On(Valley.Sys.Folk)) return;
            RoutineDogs22(models);
            if (dt > 0)
            {
                for (int k = 0; k < 5; k++)
                {
                    int i = next;
                    next = (next + 1) % folks.Length;
                    var f = folks[i];
                    if (!f.alive || f.state != FolkState.Walking || f.jogger || f.rag != null ||
                        (f.wear & (Dog22|Child22|Worker22)) != 0 || f.partner >= 0 || Valley.Hash01(f.id & 65535, 227) > .17f ||
                        Has(f, StreetKit.Item.Umbrella) || Has(f, StreetKit.Item.Tote)) continue;
                    int free = -1;
                    for (int j = 0; j < dogs.Length; j++)
                    {
                        if (!dogs[j].active) free = j;
                        else if (dogs[j].owner == i) { free = -1; break; }
                    }
                    if (free < 0 || folkWalks.Kind(f.map + Direction(f.heading) * 3) != FolkWalks.Walk ||
                        !WildCompanion22(f, out var at)) continue;
                    bool seen = Valley.Visible(at, 3);
                    if (seen && Valley.CamDistance2(at) < 68 * 68) continue;
                    dogs[free] = new WildDog22 { active = true, feet = at, owner = i, id = f.id,
                        facing = WildFace22(Direction(f.heading)), reveal = seen ? 0 : 1 };
                }
            }
            for (int j = 0; j < dogs.Length; j++)
            {
                ref var dog = ref dogs[j];
                if (!dog.active) continue;
                var f = folks[dog.owner];
                var at = WildMap22(dog.feet);
                bool tethered = f.alive && f.id == dog.id && f.rag == null && (f.map - at).sqrMagnitude < 7;
                if (!tethered && (!Valley.Visible(dog.feet, 3) || Valley.CamDistance2(dog.feet) > 105 * 105))
                { dog.active = false; continue; }
                if (dt > 0)
                {
                    float distance = 0;
                    dog.think -= dt;
                    if (tethered && dog.think <= 0)
                    {
                        dog.think = .10f;
                        float gap76 = (at - player).sqrMagnitude;
                        if (gap76 > 144) dog.alerted76 = false;
                        if (gap76 < 25 && !dog.alerted76 && dog.reveal > .8f)
                        {
                            dog.alerted76 = true;
                            Fx76((dog.id & 1) == 0 ? "dog" : "small_dog", dog.feet + Vector3.up * .55f, .7f);
                        }
                        dog.following = WildCompanion22(f, out dog.goal);
                    }
                    if (tethered && f.state != FolkState.Crossing && dog.following)
                    {
                        var delta = WildMap22(dog.goal) - at;
                        float step = Mathf.Min(delta.magnitude, Mathf.Min(3.6f, dog.speed + 12 * dt) * dt);
                        if (delta.sqrMagnitude > .0025f && WildDogSpace22(at + delta.normalized * step, out var feet,
                            f.flee > 0 || cine351Count > 0 && Cine351Inside(at)))
                        {
                            dog.facing = Quaternion.RotateTowards(dog.facing, WildFace22(delta), dt * 500);
                            dog.feet = feet;
                            distance = step;
                        }
                    }
                    dog.speed = Mathf.MoveTowards(dog.speed, distance / dt, 13 * dt);
                    dog.phase = Mathf.Repeat(dog.phase + distance * 7.39f + dt * 1.6f, 6.283185f);
                    dog.reveal = Mathf.Min(1, dog.reveal + dt * 2);
                }
                float d2 = Valley.CamDistance2(dog.feet);
                if (Valley.Headless || d2 > 105 * 105 || !Valley.Visible(dog.feet, 3)) continue;
                float scale = WildEase22((105 - Mathf.Sqrt(d2)) / 35) * WildEase22(dog.reveal);
                Vector3? hand = null;
                if (tethered)
                {
                    var collar = dog.feet + dog.facing * new Vector3(0, .51f, .222f) * scale;
                    float slack = WildEase22((7 - (f.map - at).sqrMagnitude) / 3);
                    hand = Vector3.Lerp(collar, WildHand22(f), slack * scale);
                }
                models.Add(WildKind22.Dog, dog.feet, dog.facing, scale, dog.phase, dog.speed, .65f, hand: hand);
            }
        }
    }
}
