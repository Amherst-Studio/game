using System;
using UnityEngine;
using static Amherst.WorldData;
using RoutineTimer22 = System.Diagnostics.Stopwatch;

namespace Amherst
{
    internal sealed partial class KerbsideProps
    {
        internal bool RoutineSolid22(Vector2 p) => Solid(p);
    }

    public sealed partial class Homecoming
    {
        // A stop passenger and a courier both use Doing.Bus. Only the
        // ordinary waiting crowd may switch to another activity.
        static bool Assigned22(Folk f) => (f.wear & (Child22|Worker22))!=0 && f.act==Doing.Bus;
        bool Protected22(int slot,Folk f) => Guns27Dead(f) || f.life21!=0 || Assigned22(f) || Talking22(slot,f) || Heat21OnPhone(f) || f.seasonJump22>0 ||
            mannersLive22 && f.act==Doing.Bus && f.state==FolkState.Crossing;
        bool mirroredCrowd22;
        static bool Interrupted22(Folk f) => f.rag!=null || f.hurt || f.pinned || f.flee>0 || f.bump>0 || f.gawk>0;
        bool Talking22(int slot,Folk f) => memory22!=null && !mutedView22 &&
            (current22.scene!=null && (current22.a==slot || current22.b==slot) ||
             f.gestureId22==f.id && f.gestureUntil22>Valley.Time);

        // The activities calendar already persists the number of midnights, including
        // time skipped during a job. Monday is zero. No wall clock or extra save.
        bool routineFault22;
        bool RoutineOn22 => !routineFault22 && StreetLife;
        internal static void FeatureFault22(string name,Exception error)
        {
            if (Valley.Failed(name)) return;
            Valley.Disable(name,error.Message);
            Debug.LogException(error);
        }
        void RoutineFault22(Exception error)
        {
            routineFault22=true;
            draw22?.Dispose();draw22=null;
            FeatureFault22("routine22",error);
            Unlink22();
            if (folks!=null) foreach (var f in folks)
                if (f!=null && f.alive && Assigned22(f)) Release22(f,f.id);
            foreach (var c in traffic) if (c.duty22!=Duty22.None)
            {
                c.duty22=Duty22.None; c.flash22=false; c.pull22=0;
            }
        }
        internal bool CpuKerbs22 => RoutineOn22 && (coop16ServerOn || Valley.Headless);
        float Range22(float d2){
            float start=Crowd71?103:78;
            return d2<start*start?1:Mathf.SmoothStep(1,0,(Mathf.Sqrt(d2)-start)/17);
        }
        int routineGuestDay22, routineFallbackDay22;
        float routineLastHour22 = -1;
        int RoutineDay22 => coop16Client ? routineGuestDay22 :
            (missions13 != null ? missions13Day : routineFallbackDay22) % 7;

        readonly struct Day22
        {
            public readonly int day, minute;
            public readonly bool wet;
            public Day22(int day, float hour, bool wet)
            {
                this.day = day;
                minute = Mathf.FloorToInt(hour * 60 + .0001f);
                this.wet = wet;
            }
            public bool At(int start, int end) => minute >= start && minute < end;
            public bool School => day < 5 && (At(405,530) || At(855,975));
            public bool Pickup => day < 5 && At(360,600);
            public bool Mail => day < 6 && At(545,950);
            public bool Delivery => At(600,1110);
            public bool Market => day == 5 && At(480,780);
            public bool Night => minute < 330;
            public bool Exercise => !wet && (At(330,535) || At(990,1170));
            public bool Stroll => !wet && At(1035,1280);
            public bool Lunch => At(690,825);
            public bool Change => day < 5 && At(470,1026) && (minute % 60 >= 50 && minute % 60 < 55 || minute % 60 < 6);
            public int Salt => day * 48 + minute / 30;
        }

        Day22 Now22 => new Day22(RoutineDay22, Valley.Hour, Valley.Weather == 2 || Valley.Rain > .25f);

        // Spares above StreetKit.Item.Straps in the existing replicated U16 wardrobe.
        const int Dog22 = 1 << 9, Parcel22 = 1 << 10, Student22 = 1 << 11,
                  Lunch22 = 1 << 12, Child22 = 1 << 13, Stroll22 = 1 << 14, Worker22 = 1 << 15;
        const int Pack22 = 1 << (int)StreetKit.Item.Backpack, Bag22 = 1 << (int)StreetKit.Item.Shoulder;
        const int Kit22 = Pack22 | Bag22 | (1 << (int)StreetKit.Item.Tote);
        const int Lunch125Bags = Kit22 & ~Pack22;
        const int Special22 = Dog22 | Parcel22 | Student22 | Lunch22 | Child22 | Stroll22 | Worker22;

        // Sum disjoint call sites, including the extra draw submissions, only while
        // the probe samples. No frame timer or GC queries in ordinary play.
        bool routineMeasuring22;
        long routineTicks22, routineBytes22;
        readonly struct Sample22 : IDisposable
        {
            readonly Homecoming game;
            readonly long start, bytes;
            public Sample22(Homecoming g)
            {
                game = g;
                bytes = GC.GetAllocatedBytesForCurrentThread();
                start = RoutineTimer22.GetTimestamp();
            }
            public void Dispose()
            {
                if (ReferenceEquals(game,null)) return;
                game.routineTicks22 += RoutineTimer22.GetTimestamp() - start;
                game.routineBytes22 += GC.GetAllocatedBytesForCurrentThread() - bytes;
            }
        }
        Sample22 Measure22() => routineMeasuring22 ? new Sample22(this) : default;

        static bool Campus22(Valley.District d) => d == Valley.District.Campus || d == Valley.District.College;

        // Spend the usual peak number of walkers in pulses. Between bells leave
        // space, so a stationary spectator sees fresh walkers arriving twice.
        int RoutineTarget22(Vector2 p, int normal)
        {
            using var sample = Measure22();
            var t = Now22;
            if (t.Night) return Mathf.Min(2,normal);
            var d = DistrictOf(p);
            if (Crowd71 && (d==Valley.District.Downtown || d==Valley.District.Campus)) return normal;
            if (Campus22(d) && t.At(450,1080))
                return t.Change ? Mathf.Min(FolkCapacity-16-Factions28Bodies, Mathf.RoundToInt(normal * (Crowd71?1.30f:1.18f))) :
                    Mathf.RoundToInt(normal * .52f);
            if (d == Valley.District.Downtown && t.At(570,990))
                return t.Market || t.Lunch ? Mathf.Min(FolkCapacity-16, Mathf.RoundToInt(normal * 1.12f)) :
                    Mathf.RoundToInt(normal * .68f);
            return normal;
        }

        bool RunnerOut22()
        {
            foreach (var f in folks) if (f.alive && f.jogger && (f.wear & Worker22) == 0) return true;
            return false;
        }
        bool DogOut22()
        {
            foreach (var f in folks) if (f.alive && (f.wear & Dog22) != 0) return true;
            return false;
        }
        bool RoutineCompany22(Folk f)
        {
            using var sample = Measure22();
            var p = f.map;
            var t = Now22;
            var district = DistrictOf(p);
            float roll = Valley.Hash01(p.x,p.y,t.Salt);
            // Replace the all-day random jogging choice on the normal walk spawner.
            if (f.jogger) { f.jogger = false; f.speed = 1.35f; }
            if (folkWalks.Kind(p) != FolkWalks.Walk || FolkOnRoad(p)) return false;
            if (Campus22(district) && t.Change && roll < .86f)
            {
                f.wear = (f.wear & ~Kit22) | Pack22 | Student22;
                f.speed = 1.35f + roll * .28f;
                return true;
            }
            if (Crowd71 && district==Valley.District.Downtown){
                Lunch125Note(Lunch125Event.Arrival,f);
                if(t.At(465,1140)&&roll<.14f){
                    Lunch125Note(Lunch125Event.Student,f);
                    f.wear=(f.wear&~Kit22)|Pack22|Student22;
                    return false;
                }
                if(!t.wet && t.Lunch && roll>.90f && DogStart22(f)){
                    Lunch125Note(Lunch125Event.Dog,f);
                    f.wear=Dog22;f.speed=1.12f;return true;
                }
                if(!t.Lunch && t.At(480,1440) && roll>.54f && ShopAim71(f))return true;
            }
            if (district == Valley.District.Downtown && t.Lunch && roll < .57f)
            {
                Lunch125Dress(f,roll);
                Lunch125Note(Lunch125Event.Assigned,f);
                f.speed = 1.12f + roll * .65f;
                // Leave the others free to meet a friend or walk in pairs.
                return (Crowd71 && ShopAim71(f)) || roll < .32f;
            }
            // A quiet morning still has its runner and its dog walker: without one yet, the next few people are likelier to be it.
            if (t.Exercise && roll < (RunnerOut22() ? .19f : .5f))
            {
                f.jogger = true;
                f.speed = 2.55f + Mathf.Min(roll,.19f) * 3.1f;
                f.wear = 0;
                return true;
            }
            if (t.Exercise && roll < (DogOut22() ? .31f : .8f) && DogStart22(f))
            {
                f.wear = Dog22;
                f.speed = 1.12f;
                return true;
            }
            if (t.Stroll && roll < .67f)
            {
                f.wear |= Stroll22;
                f.speed = 1.1f + .27f * roll;
                return true;
            }
            return false;
        }

        enum Lunch125Event { Arrival, Student, Dog, Assigned, Returning, Busy, Seen, Closed, Blocked, Taken, Missed, Target, Step }
        partial void Lunch125Note(Lunch125Event what, Folk f);

        static void Lunch125Dress(Folk f,float roll)
        {
            int bag = f.wear & Lunch125Bags;
            if (Has(f,StreetKit.Item.Umbrella)) bag = Bag22;
            else if (bag==0) bag = roll < .32f ? Bag22 : 1 << (int)StreetKit.Item.Tote;
            f.wear = (f.wear & ~Kit22) | Lunch22 | bag;
            f.lunch125Shop = 0;
        }

        // A full block has few new arrivals. Use the next walking decision
        // behind the camera, and let the carrier spot a shop farther along.
        void Lunch125Walk(Folk f)
        {
            const int reserved = (Special22 & ~Lunch22) | Pack22;
            if (f.visit71!=0 || f.lunch125Next>Valley.Time || (f.wear & reserved)!=0 || !Coop29OwnCrowd) return;
            bool carrier = (f.wear & Lunch22)!=0;
            if (carrier && f.lunch125Shop!=0) return;
            float roll = Valley.Hash01(f.id,125+RoutineDay22);
            f.lunch125Next = Valley.Time + .8f + roll;
            if (!carrier && (f.wear & Lunch125Bags)==0 && roll>=.40f) return;
            if (DistrictOf(f.map)!=Valley.District.Downtown) return;
            int slot = f.slot100;
            if (!Life21CanStop(f) || f.group!=0 || f.jogger || f.sprinted || f.park100!=null ||
                Factions28Member(f) || Interrupted22(f) || Protected22(slot,f) || Life21Claimed(slot,f.id) ||
                Rage27Driver(f.id) || Coop29Held(slot) || folkWalks.Kind(f.map)!=FolkWalks.Walk || FolkOnRoad(f.map))
            {
                Lunch125Note(Lunch125Event.Busy,f);
                return;
            }
            if (!carrier)
            {
                // A visible shopper can use a bag already on their shoulder.
                if ((f.wear&Lunch125Bags)!=0)
                {
                    f.wear |= Lunch22;
                    f.lunch125Shop=0;
                }
                else if (!Hidden22(f.map,2) || Coop29Keeps(f.map,Coop16FolkReach))
                {
                    Lunch125Note(Lunch125Event.Seen,f);
                    return;
                }
                else Lunch125Dress(f,roll);
                Lunch125Note(Lunch125Event.Returning,f);
            }
            ShopAim71(f);
        }

        // Some walks stop short of the facade. Follow the same outward
        // line as StreetAnchors and leave room for someone coming out.
        bool Lunch125Clear(Folk f,Front shop,out Vector2 aim)
        {
            var outward = (shop.lane-shop.door).normalized;
            aim = shop.door;
            for (int step=0;step<=7;step++,aim+=outward*.5f)
            {
                var delta = aim-f.map;
                float distance = delta.magnitude;
                if (distance<3 || Vector2.Dot(Direction(f.heading),delta)<-.5f*distance) continue;
                // Feet stop short of the door. Only the path to that stop needs pavement.
                var stop = aim - delta*(1.25f/distance);
                if (folkWalks.Kind(stop)!=FolkWalks.Walk || FolkOnRoad(stop) || !StreetClear(stop)) continue;
                if (FolkFree(stop,.95f) && Life21Path(f.map,stop)) return true;
            }
            return false;
        }

        // Use the actual facades. Stay on the walk even when a door is recessed.
        bool ShopAim71(Folk f){
            bool lunch=(f.wear&Lunch22)!=0;
            float best=lunch?14*14:9*9;
            int pick=-1;
            Vector2 target=default;
            for(int i=0;i<fronts.Length;i++){
                var door=fronts[i].door;
                float d=(door-f.map).sqrMagnitude;
                if(d>=best)continue;
                if(!ShopOpen71(i)){Lunch125Note(Lunch125Event.Closed,f);continue;}
                var aim=door;
                if(lunch){
                    bool taken=false;
                    foreach(var other in folks)
                        if(other.alive && other.visit71!=0 && (other.lunch125Shop==i+1 ||
                            (other.face-door).sqrMagnitude<2.1f*2.1f)){taken=true;break;}
                    if(taken){Lunch125Note(Lunch125Event.Taken,f);continue;}
                    if(!Lunch125Clear(f,fronts[i],out aim)){Lunch125Note(Lunch125Event.Blocked,f);continue;}
                }
                best=d;pick=i;target=aim;
            }
            if(pick<0){Lunch125Note(Lunch125Event.Missed,f);return false;}
            f.face=target;
            f.visit71=lunch?3+Vector2.Distance(f.map,target)/Mathf.Max(.75f,f.speed):8;
            f.think=0;
            if(lunch)f.lunch125Shop=pick+1;
            Lunch125Note(Lunch125Event.Target,f);
            return true;
        }

        // Dog poses follow the last valid patch of path. Never place a dog in the
        // carriageway when a walker rounds a kerb or a thin corner.
        sealed partial class Folk
        {
            internal float lunch125Next;
            internal int lunch125Shop;
            internal Vector2 dog22;
            internal float dogYaw22, dogStride22, dogPace22;
            internal int dogOwner22;
            internal float grow22, height22, width22;
        }
        bool DogStart22(Folk f)
        {
            int count = 0;
            foreach (var other in folks)
                if (other.alive && (other.wear & Dog22) != 0 && ++count >= 3) return false;
            var d = Direction(f.heading);
            var p = f.map + d*.62f + new Vector2(-d.y,d.x)*.46f;
            if (folkWalks.Kind(p) != FolkWalks.Walk || !Clear22(p,.18f)) return false;
            f.dog22 = p;
            f.dogYaw22 = f.heading;
            f.dogStride22 = 0;
            f.dogOwner22 = f.id;
            return true;
        }

        bool Hidden22(Vector2 p, float radius)
        {
            if (coop16On && !coop16Client && Coop16Nearest2(p) < 65*65) return false;
            return !Valley.Visible(data.World(p,1),radius);
        }

        // One clear patch, including the surveyed walls which the walk raster
        // alone cannot see, and the rendered furniture of the resident cell.
        bool Clear22(Vector2 p, float radius)
        {
            if (!town.Resident(Cell(p)) || town.KerbsideBarrier(p,radius) || town.Paving(p)==1 && !town.KerbsideDriveway(p) ||
                (RoadNear(p,out var r) && r.distance <= r.width + radius) ||
                town.Blocked(p,radius) || town.InBuilding(p) || ParkedAt(p,radius) ||
                town.KerbsideTrunk(p,radius+.18f) || (kerbside != null && kerbside.RoutineSolid22(p))) return false;
            propScratch.Clear();
            KerbsideProps.Near(p,radius,propScratch);
            return propScratch.Count == 0;
        }
        float Lift22(Vector2 p) => Mathf.Max(folkWalks.Lift(p),town.WalkLift(p));

        // Exchange one unseen ordinary pedestrian for a stop, courier or stall
        // assignment. Leave the same co-op reserve as StreetNewAt.
        Folk PlaceFolk22(Vector2 p, Vector2 face, int wear, float scale = 1, bool atVan = false)
        {
            if (!folkReady || folkPrefill != 0 || !folkWalks.Built(Cell(p)) ||
                !FolkFree(p,.85f) || !Clear22(p,.24f)) return null;
            bool hidden = Hidden22(p,2.5f);
            // The parked mail van is the visible source of its courier.
            if (!atVan && !hidden && ((p-FolkEye).sqrMagnitude < 90*90 || coop16On && !coop16Client && Coop16Nearest2(p) < 65*65)) return null;
            if (folkAlive >= Mathf.Min(FolkCapacity-2,folkTarget+coop16FarFolk))
            {
                int take = -1;
                float far = 22*22;
                for (int i=0; i<folks.Length; i++)
                {
                    var f = folks[i];
                    if (!f.alive || Interrupted22(f) || Protected22(i,f) || f.lead >= 0 || f.partner >= 0 ||
                        f.state != FolkState.Walking || f.jogger || (f.wear & Special22) != 0) continue;
                    float d = Coop29RoundDistance(f.map);
                    if (d > far && Hidden22(f.map,3) && !Coop29Keeps(f.map,Coop16FolkReach)) { far = d; take = i; }
                }
                // A server has no frustum. The 16 StreetLife reserve slots
                // are also used for ordinary bus stops and bench occupants.
                if (take>=0) FolkRemove(take);
                else if (folkAlive>=FolkCapacity-6) return null;
            }
            int slot = StreetNewAt(p,Heading(face-p));
            if (slot < 0) return null;
            var person = folks[slot];
            person.wear = wear;
            person.face = face;
            person.state = FolkState.Standing;
            person.act = Doing.Bus;
            person.clock = 1e6f;
            person.lift = Lift22(p);
            person.height22 = person.scale * scale;
            person.width22 = person.wide * scale;
            person.grow22 = hidden ? 1 : 0;
            Size22(person);
            return person;
        }
        static void Size22(Folk f)
        {
            float size = Mathf.SmoothStep(.01f,1,f.grow22);
            f.scale = f.height22 * size;
            f.wide = f.width22 * size;
        }

        void WeatherStep22(Folk f,float dt)
        {
            if ((f.wear & (Worker22|Child22)) != 0 && f.grow22 < 1)
            {
                f.grow22 = Mathf.Min(1, f.grow22+dt*1.8f);
                Size22(f);
            }
            if ((f.wear & Student22)!=0 && !Now22.Change) f.wear &= ~Student22;
            if (f.visit71>0) Lunch125Note(Lunch125Event.Step,f);
            if ((f.wear & Lunch22)!=0 && !Now22.Lunch)
            {
                f.wear &= ~Lunch22;
                f.lunch125Shop = 0;
                f.lunch125Next = 0;
            }
            if (f.visit71<0 && (f.wear&Lunch22)!=0 && f.lunch125Shop>0 && f.act==Doing.None &&
                !Interrupted22(f) && !Protected22(f.slot100,f))
                f.want = Heading(fronts[f.lunch125Shop-1].door-f.map);
            if (Crowd71 && f.think<=0 && f.state==FolkState.Walking && Now22.Lunch) Lunch125Walk(f);
            if (!f.jogger && (f.wear & Stroll22) == 0) return;
            if (f.sprinted || f.flee > 0 || f.hurt) return;
            var t = Now22;
            if (f.jogger ? t.Exercise : t.Stroll) return;
            f.speed = Mathf.MoveTowards(f.speed, t.wet ? 1.64f : 1.32f, 1.8f*dt);
            if (f.speed < 1.85f) f.jogger = false;
            if (f.speed >= 1.30f) f.wear &= ~Stroll22;
        }
    }
}
