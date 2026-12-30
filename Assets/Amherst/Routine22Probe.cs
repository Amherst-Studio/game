#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // -amherstTest -detail -routine22Probe   [AMHERST_SHOTS_DIR=...]
    // As with Events16, ownTests leaves the harness in sole control of the player.
    public sealed class Routine22Probe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot22()
        {
            if (Valley.Has("-routine22Probe"))
                new GameObject("Town routine probe").AddComponent<Routine22Probe>();
        }

        IEnumerator Start()
        {
            for (int i=0;i<3600;i++)
            {
                var game=Homecoming.Game;
                if (game!=null && game.Events16Alive)
                {
                    yield return game.RunRoutineProbe22();
                    yield break;
                }
                yield return null;
            }
            Debug.LogError("PROBE FAIL routine22 startup timeout");
            Application.Quit(3);
        }
    }

    public sealed partial class Homecoming
    {
        int routineFailures22;
        string pictures22;
        void Check22(bool pass,string label,string detail="")
        {
            if (!pass) routineFailures22++;
            Debug.Log((pass?"PROBE PASS ":"PROBE FAIL ")+"routine22 "+label+" "+detail);
        }
        internal IEnumerator RunRoutineProbe22() => ShotGuard(RoutineProbe22());

        IEnumerator Picture22(string name)
        {
            if (pictures22==null) yield break;
            yield return null;
            yield return Shot(Path.Combine(pictures22,"routine22-"+name));
        }
        IEnumerator Visit22(Vector2 p,int day,float hour,int sky=0)
        {
            ReleaseCamera();
            missions13Day=routineFallbackDay22=day;
            routineLastHour22=missions13Hour=hour;
            missions13ClockWait=0;
            Valley.RequestHour(hour,true); Valley.RequestWeather(sky,true);
            yield return null;
            Place(p,0);
            walking=true; bodyAngle=0; speed=0;
            ParkAside(p+Vector2.right*35,Vector2.up);
            for (int i=0;i<480 && (i<15 || town.Queued>0);i++) yield return null;
            FolkReset();
            for (int i=0;i<24;i++) yield return null;
        }
        int Count22(int mask,bool moving=false)
        {
            int n=0;
            foreach (var f in folks)
                if (f.alive && (mask==0 || (f.wear&mask)!=0) && (!moving || f.vel.sqrMagnitude>.16f)) n++;
            return n;
        }
        int Runners22()
        {
            int n=0;
            foreach (var f in folks) if (f.alive && f.jogger && (f.wear&Worker22)==0) n++;
            return n;
        }

        struct Lunch125Sample
        {
            internal int arrivals, students, dogs, assigned, returning, busy, seen;
            internal int closed, blocked, taken, missed, targets, approaches, carriers;
        }
        Lunch125Sample lunch125Sample;
        bool lunch125Watching;
        sealed partial class Folk
        {
            internal float lunch125Start;
        }
        partial void Lunch125Note(Lunch125Event what, Folk f)
        {
            if (!lunch125Watching) return;
            ref var s = ref lunch125Sample;
            switch (what)
            {
                case Lunch125Event.Arrival: s.arrivals++; break;
                case Lunch125Event.Student: s.students++; break;
                case Lunch125Event.Dog: s.dogs++; break;
                case Lunch125Event.Assigned: s.assigned++; break;
                case Lunch125Event.Returning: s.returning++; break;
                case Lunch125Event.Busy: s.busy++; break;
                case Lunch125Event.Seen: s.seen++; break;
                case Lunch125Event.Closed: s.closed++; break;
                case Lunch125Event.Blocked: s.blocked++; break;
                case Lunch125Event.Taken: s.taken++; break;
                case Lunch125Event.Missed: s.missed++; break;
                case Lunch125Event.Target:
                    s.targets++;
                    f.lunch125Start = (f.map-f.face).magnitude;
                    break;
                case Lunch125Event.Step:
                    // A timer expiring at a wall is not an approach.
                    float left = (f.map-f.face).magnitude;
                    if (left > 1.4f || f.lunch125Start-left < 1.5f) break;
                    f.lunch125Start = 0;
                    s.approaches++;
                    if ((f.wear&Lunch22)!=0 && (f.wear&Lunch125Bags)!=0) s.carriers++;
                    break;
            }
        }
        void Lunch125Report()
        {
            var s = lunch125Sample;
            Debug.Log($"PROBE INFO lunch125 {Valley.Hour:F2} eligible arrivals={s.arrivals} students={s.students} dogs={s.dogs} " +
                $"new lunch={s.assigned} existing walkers={s.returning} flags={Count22(Lunch22)} moving={Count22(Lunch22,true)} " +
                $"targets={s.targets} approaches={s.approaches} lunch approaches={s.carriers} " +
                $"rejections busy={s.busy} seen={s.seen} closed={s.closed} blocked={s.blocked} taken={s.taken} no target={s.missed}");
            lunch125Sample = default;
        }

        // Prefer a visit in the original view. Only move the camera after
        // both stationary samples, without placing or steering the walker.
        IEnumerator Lunch125Pictures(Vector2 centre)
        {
            int remaining=480;
            while (lunch125Watching || remaining-->0)
            {
                yield return null;
                foreach (var f in folks)
                {
                    if (!f.alive || f.visit71<=0 || (f.wear&Lunch22)==0 || (f.wear&Lunch125Bags)==0 ||
                        (f.face-centre).sqrMagnitude>70*70 || (f.map-f.face).sqrMagnitude<3.5f*3.5f) continue;
                    int shop=f.lunch125Shop-1;
                    if (shop<0 || !ShopOpen71(shop)) continue;
                    int id=f.id;
                    var door=fronts[shop].door;
                    var aim=f.face;
                    if (pictures22!=null)
                    {
                        if (lunch125Watching)
                        {
                            if (!Valley.Visible(data.World(f.map,1),0) || !Valley.Visible(data.World(door,1),0) ||
                                !Street13Line(FolkEye,f.map) || !Street13Line(FolkEye,door)) continue;
                        }
                        else
                        {
                            var mid=(door+f.map)*.5f;
                            var eye=mid+(fronts[shop].lane-door).normalized*7;
                            if (town.InBuilding(eye) || !Street13Line(eye,f.map)) continue;
                            yield return RoutineWatch22(eye,mid,2);
                        }
                        yield return Picture22("lunch125-walk");
                    }
                    float start=(f.map-door).magnitude;
                    float began=Valley.Time, deadline=began+Mathf.Max(0,f.visit71)+.2f;
                    while (Valley.Time<deadline && f.alive && f.id==id && f.visit71!=0 && f.face==aim)
                    {
                        float left=(f.map-door).magnitude;
                        if ((f.map-aim).sqrMagnitude<=1.4f*1.4f && start-left>=1.5f && (f.wear&Lunch22)!=0 && ShopOpen71(shop) &&
                            (pictures22==null || Valley.Visible(data.World(f.map,1),0) && Street13Line(FolkEye,f.map)))
                        {
                            Check22(true,"lunch125 open shop",$"id={id} front={shop} distance={start:F2} to {left:F2} m seconds={Valley.Time-began:F2}");
                            yield return Picture22("lunch125-door");
                            yield break;
                        }
                        if (f.visit71<0) break;
                        yield return null;
                    }
                    break;
                }
            }
            Check22(false,"lunch125 open shop","no completed approach on the block");
        }
        // A camera cut greater than 45 m clears the walk simulation. Come
        // round to the subject in small steps so its actual identity survives.
        IEnumerator RoutineWatch22(Vector2 eye,Vector2 target,float height=2.5f)
        {
            for (int i=0;i<8;i++)
            {
                Vector2 p=Vector2.MoveTowards(FolkEye,eye,30);
                HoldCamera(data.World(p,height),data.World(target,1),56);
                yield return null;
                if ((p-eye).sqrMagnitude<.01f) break;
            }
            yield return null;
        }

        IEnumerator RoutineProbe22()
        {
            if (!testing || !folkReady || !Living || !StreetLife)
            {
                Check22(false,"requires -amherstTest -detail with people and traffic");
                Application.Quit(3); yield break;
            }
            Check22(RoutineOn22,"routines active");
            page=0; mute=true;
            float capture=Time.captureDeltaTime;
            Time.captureDeltaTime=.05f;
            RenderTexture owned=null, previous=lens.targetTexture;
            var folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if (!string.IsNullOrWhiteSpace(folder) && !Valley.Headless)
            {
                pictures22=Directory.CreateDirectory(folder).FullName;
                if (!auditTarget) { owned=auditTarget=new RenderTexture(1600,900,24); lens.targetTexture=auditTarget; }
            }
            var campus=new Vector2(-998,140);
            var centre=new Vector2(-389.5f,1568);
            yield return Visit22(campus,0,9.5f);
            int quiet=Count22(0,true);
            foreach (float hour in new[]{9+50/60f,10f})
            {
                yield return Visit22(campus,0,hour);
                int moving=Count22(0,true), students=Count22(Student22,true);
                Check22(students>=3 && moving>quiet,"campus wave",$"{hour:F2} moving={moving} baseline={quiet} students={students}");
                yield return Picture22(hour<10?"ten-to":"on-hour");
            }
            yield return Visit22(centre,1,11);
            // The old fixed place is inside a wall since the streets have their real widths.
            if (ProbePavement22(centre,out var walk22,out _)) { centre=walk22; yield return Visit22(centre,1,11); }
            // Keep the camera and residents in place through the lunch rush.
            lunch125Watching = true;
            var lunch125Pictures = StartCoroutine(Lunch125Pictures(centre));
            const int samples62=100;
            int before62=0,lunch62=0;
            for(int period62=0;period62<2;period62++)
            {
                if(period62==1)
                {
                    routineLastHour22=missions13Hour=12.25f;
                    Valley.RequestHour(12.25f,true);
                }
                // Lunch starts among the people who are there. Give them time to fetch a bag and set off.
                for(int i=0;i<samples62 || (period62==1 && i<900 && Count22(Lunch22,true)<3);i++)yield return null;
                for(int i=0;i<samples62;i++)
                {
                    yield return null;
                    if(period62==0) before62+=folkAlive;
                    else lunch62+=folkAlive;
                }
                Debug.Log($"PROBE INFO downtown {Valley.Hour:F2} mean={(period62==0?before62:lunch62)/(float)samples62:F2} target={folkTarget} moving lunch={Count22(Lunch22,true)}");
                Lunch125Report();
                if (period62==0 && pictures22!=null) yield return Shot(Path.Combine(pictures22,"routine22-lunch125-before"));
            }
            int lunch=folkAlive;
            int moving124Lunch=Count22(Lunch22,true);
            Check22(lunch62>before62 && moving124Lunch>2,"downtown lunch",$"{before62/(float)samples62:F2} to {lunch62/(float)samples62:F2}, moving lunch={moving124Lunch}");
            yield return Picture22("lunch");
            lunch125Watching = false;
            yield return lunch125Pictures;
            yield return SampleCost22("downtown lunch");
            yield return Visit22(centre,1,1.25f);
            Check22(folkAlive<lunch/3 && folkTarget<=2,"after midnight",$"alive={folkAlive} target={folkTarget}");
            yield return Visit22(campus,1,7.5f);
            int dogs=Count22(Dog22,true), runners=Runners22();
            Check22(runners>0 && dogs>0,"early exercise",$"runners={runners} dogs={dogs}");
            foreach (var f in folks) if (f.alive && (f.wear&Dog22)!=0)
            {
                yield return RoutineWatch22(f.map+Direction(f.heading)*6+Vector2.right*2,f.map,1.6f);
                Check22(!FolkOnRoad(f.dog22) && !town.InBuilding(f.dog22) &&
                    (f.dog22-f.map).sqrMagnitude<2.5f*2.5f && (Valley.Headless || dogDrawn22>0),
                    "dog beside walker on clear ground");
                yield return Picture22("morning"); break;
            }
            yield return Visit22(centre,1,18);
            Check22(Count22(Stroll22,true)>0 && Count22(Dog22)>0 && Runners22()>0,"evening walkers and runners");
            yield return Picture22("evening");
            Valley.RequestWeather(2,true);
            for (int k=0;k<65;k++) yield return null;
            Check22(Valley.Weather==2 && Count22(Stroll22)==0 && Runners22()==0,"rain ends exercise",
                $"strollers={Count22(Stroll22)} joggers={Runners22()}");
            yield return Picture22("rain");

            // Approach from the south with the lawn behind the camera.
            yield return Visit22(new Vector2(-357,1630),5,9);
            for (int k=0;k<75;k++) yield return null;
            int open=0;
            foreach (var stall in market22) if (stall.open && stall.vendor!=null && stall.vendor.alive) open++;
            yield return RoutineWatch22(new Vector2(-365,1638),new Vector2(-354,1650));
            Check22(open>=2 && (Valley.Headless || stallDrawn22>0),"Saturday market",$"staffed={open} drawn={stallDrawn22}");
            yield return Picture22("common");
            yield return SampleCost22("Saturday market");
            yield return Visit22(campus,6,9);
            bool empty=true;
            foreach (var stall in market22) if (stall.open) empty=false;
            Check22(empty && !Now22.Market,"market retired after teleport");

            yield return Cost22("campus",campus,10);
            yield return Cost22("service search",new Vector2(660,-1045),9.25f);
            // Isolate each live route from the other scheduled dispatches.
            search22=10000;
            foreach (var round in rounds22) yield return RoundProbe22(round);
            ReleaseCamera();
            Time.captureDeltaTime=capture;
            if (owned)
            {
                lens.targetTexture=previous;
                auditTarget=null;
                owned.Release();
                Destroy(owned);
            }
            Check22(Valley.Headless||draw22?.Exhausted==false,"all routine props fit in the pool");
            Check22(routineFailures22==0,"complete",$"failures={routineFailures22}");
            Application.Quit(routineFailures22==0?0:3);
        }

        IEnumerator Cost22(string place,Vector2 p,float hour)
        {
            yield return Visit22(p,0,hour);
            yield return SampleCost22(place);
        }

        IEnumerator SampleCost22(string place)
        {
            for (int k=0;k<100;k++) yield return null;
            routineMeasuring22=true;
            for (int k=0;k<10;k++) yield return null;
            routineTicks22=routineBytes22=0;
            const int samples=240;
            bool bounded=true;
            for (int k=0;k<samples;k++)
            {
                yield return null;
                bounded &= folkAlive<=FolkCapacity && traffic.Count<=PoolCars &&
                    Valley.WalkerCount==folkAlive && Valley.CarCount==traffic.Count;
            }
            routineMeasuring22=false;
            double ms=routineTicks22*1000.0/System.Diagnostics.Stopwatch.Frequency/samples;
            Check22(bounded && ms>0 && ms<.2 && routineBytes22==0,place+" cost and pool limits",
                $"mean={ms:F4}ms allocated={routineBytes22}B frames={samples} folk={folkAlive} cars={traffic.Count}");
        }

        // Search the real resident cells and their props. The probe controls
        // time and the approach road. No synthetic bin, door, speed or walker.
        bool ProbeDispatch22(Round22 r,int k,out Neighbor follower)
        {
            follower=null;
            int offset=k%9;
            var cell=Cell(player)+new Vector2Int(offset%3-1,offset/3-1);
            r.pick=k;
            if (r.duty==Duty22.Refuse)
            {
                int n=Fixtures22(cell);
                if (n==0 || !RoadNear(bins22[(k/9)%n],out var road)) return false;
                missions13Day=routineFallbackDay22=CollectionDay22(road);
            }
            if (!Due22(r.duty,Now22) || !Candidate22(r,cell,out var s)) return false;
            int to=0;
            Vector2 start=default;
            if (r.duty==Duty22.Bus && (!Approach22(s,56,out to,out start) || trafficTarget<2)) return false;
            if (!Dispatch22(r,s)) return false;
            if (r.duty!=Duty22.Bus) return true;
            follower=SpawnAt(data.roads[s.road],s.step,to,start,true,false);
            if (follower!=null) return true;
            traffic.Remove(r.car); EndRound22(r);
            return false;
        }

        IEnumerator RoundProbe22(Round22 r)
        {
            bool bus=r.duty==Duty22.Bus, refuse=r.duty==Duty22.Refuse, mail=r.duty==Duty22.Mail;
            float hour=bus?7.5f:refuse?6.5f:mail?9.5f:13.25f;
            var sites=bus ? new[]{new Vector2(283,1523),new Vector2(-1370,1725),new Vector2(-460,-197)} :
                // Mail: streets with two or more boxes along one side (Blue Hills Road, Brigham Lane, Columbia Drive, Western Lane).
                mail ? new[]{new Vector2(-1087,1992),new Vector2(-1148,1301),new Vector2(-1285,3998),new Vector2(-1684,5888)} :
                new[]{new Vector2(660,-1045),new Vector2(-179,676),new Vector2(265,1540),
                    new Vector2(-186,1321),new Vector2(-511,1693)};
            bool stopped=false,success=false,ground=true,ran=false,queued=false,visible=false;
            int visits=mailboxVisits22,parcels=deliveries22,collections=pickupStops22;
            int attempts=0;
            bool aboard=false,departed=false,hazards=false;string trail22="";
            foreach (var at in sites)
            {
                yield return Visit22(at,1,hour);
                int wait=0;
                while (kerbside!=null && !kerbside.Idle(player) && wait++<480) yield return null;
                // Keep the street out of sight while setting up, then turn to
                // the working vehicle. Use the real traffic planner and brakes.
                HoldCamera(data.World(at,3),data.World(at+Vector2.up,24),42);
                yield return null;
                SolidClear(); traffic.Clear();
                spawnClock=streamClock=60;
                Neighbor follower=null;
                bool started=false;
                if (mail)
                {
                    // Seed one real candidate per frame. Services22 performs the
                    // same incremental look-ahead and dispatch as ordinary play.
                    int firstSearch=Valley.Frame, pick=0;
                    routineTicks22=routineBytes22=0;
                    routineMeasuring22=true;
                    for (int k=0;k<720 && !r.HasCar;k++)
                    {
                        if (!mailScanning22)
                        {
                            using var sample=Measure22();
                            ProbeDispatch22(r,pick++,out follower);
                        }
                        yield return null;
                    }
                    routineMeasuring22=false;
                    started=r.HasCar;
                    mailScanning22=false;
                    int searched=Mathf.Max(1,Valley.Frame-firstSearch);
                    double cost=routineTicks22*1000.0/System.Diagnostics.Stopwatch.Frequency/searched;
                    Check22(cost>0 && cost<.2 && routineBytes22==0,"Mail search cost",
                        $"mean={cost:F4}ms allocated={routineBytes22}B frames={searched} picks={pick}");
                }
                else for (int k=0;k<540 && !started;k++)
                {
                    if (k%9==0) yield return null;
                    started=ProbeDispatch22(r,k,out follower);
                }
                spawnClock=streamClock=0;
                if (!started) continue;
                attempts++;
                // Require one complete attempt. Never assemble a pass from a
                // partial stop at one site and a different courier at another.
                stopped=ran=queued=visible=false;
                visits=mailboxVisits22; parcels=deliveries22; collections=pickupStops22;
                var stop=r.stop;
                var vehicle=r.car;
                int uid=vehicle.uid;
                aboard=departed=hazards=false;
                Vector2 servedAt=default;
                int observed=0;
                if (refuse)
                {
                    int scheduled=RoutineDay22;
                    missions13Day=routineFallbackDay22=(scheduled+1)%5;
                    bool wrongDay=Locate22(stop.target,r.duty,out _);
                    missions13Day=routineFallbackDay22=scheduled;
                    Check22(!wrongDay,"skip this bin on another weekday");
                }
                bool picture=false;
                blinkMask22=drawnBuses22=0;
                routineTicks22=routineBytes22=0;
                int firstFrame=Valley.Frame;
                routineMeasuring22=true;
                for (int k=0;k<(mail?3600:800);k++)
                {
                    if (mail)
                    {
                        if (vehicle.uid!=uid || !traffic.Contains(vehicle) || vehicle.crash8!=0) break;
                        hazards |= vehicle.manners22.blink==3 && vehicle.speed<.18f;
                        if (mailboxVisits22-visits>observed)
                        {
                            observed=mailboxVisits22-visits;
                            servedAt=vehicle.position;
                        }
                        if (observed>=2)
                        {
                            aboard=!DriverOut23(vehicle) && r.worker==null;
                            departed=aboard && vehicle.manners22.blink==0 && vehicle.speed>1 &&
                                (vehicle.position-servedAt).sqrMagnitude>1;
                            if (stopped && hazards && departed) { success=true; break; }
                        }
                        if (!r.HasCar && observed>=2) { yield return null; continue; }
                    }
                    if (!r.HasCar) break;
                    if (mail) trail22=MailWhere22(r);
                    if (r.parked && r.car.speed<.1f && (r.car.position-stop.centre).sqrMagnitude<2.25f)
                        stopped=true;
                    if (r.HasWorker)
                    {
                        var f=r.worker;
                        ground &= (mail && r.leg>=4 || !FolkOnRoad(f.map)) && !town.InBuilding(f.map) &&
                            Mathf.Abs(f.lift-Lift22(f.map))<.23f && GroundKind(f.map)!=Valley.Ground.Water;
                        ran |= f.vel.magnitude>1.95f;
                        visible |= bus && f.scale<.92f && f.state==FolkState.Standing && (f.wear&Pack22)!=0;
                    }
                    if (bus && r.car.flash22 && follower!=null && traffic.Contains(follower))
                    {
                        float gap=Vector2.Dot(r.car.lane-follower.lane,r.car.forward);
                        queued |= gap>8 && gap<13 && follower.speed<.15f && follower.braking;
                    }
                    if (!picture && r.parked && (!r.Driver || r.HasWorker || mail && r.stop.window))
                    {
                        var eye=stop.centre-RoutineRight22(stop.forward)*10-stop.forward*10;
                        yield return RoutineWatch22(eye,mail?stop.target:r.Driver?(stop.wait+stop.first)*.5f:stop.centre,3);
                        yield return Picture22(r.duty.ToString());
                        picture=true;
                    }
                    if (mail) { yield return null; continue; }
                    success=stopped && (bus ? queued && visible && (Valley.Headless || blinkMask22==3 && drawnBuses22>0) :
                        refuse ? pickupStops22>collections && CollectionDay22(data.Nearest(town.Tile(stop.target),stop.target))==RoutineDay22 :
                        deliveries22>parcels && ran && (drops22[(nextDrop22+drops22.Length-1)%drops22.Length].map-stop.box).sqrMagnitude<.01f);
                    if (success) break;
                    yield return null;
                }
                routineMeasuring22=false;
                int frames=Valley.Frame-firstFrame;
                if (frames>=30)
                {
                    double mean=routineTicks22*1000.0/System.Diagnostics.Stopwatch.Frequency/frames;
                    Check22(mean>0 && mean<.2 && routineBytes22==0,r.duty+" active cost",
                        $"mean={mean:F4}ms allocated={routineBytes22}B frames={frames}");
                }
                if (success && r.duty==Duty22.Delivery)
                {
                    yield return RoutineWatch22(stop.first-RoutineRight22(stop.forward)*3+stop.forward*2,stop.box,1.45f);
                    yield return Picture22("doorstep");
                }
                if (mail && !success) Debug.Log($"PROBE INFO mail attempt {attempts} at {at:F0}: boxes={mailboxVisits22-visits} {trail22}");
                if (r.car!=null) EndRound22(r);
                if (success) break;
            }
            if (mail) mailScanning22=false;
            Check22(success && ground,r.duty+" street round",
                $"attempts={attempts} stopped={stopped} ground={ground} bins={pickupStops22-collections} boxes={mailboxVisits22-visits} "+
                $"parcels={deliveries22-parcels} run={ran} child={visible} queued={queued} blink={blinkMask22}"+
                (mail?$" hazards={hazards} aboard={aboard} droveOn={departed}":""));
        }
    }
}
#endif
