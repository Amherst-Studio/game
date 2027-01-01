#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Amherst
{
    // The batch driver supplies pedals and steering only. The mission owns its
    // countdown, rivals, collisions, gate scoring, result and elapsed time.
    public sealed partial class Side15Host
    {
        internal static Side15Host ClubHost=>side15Live;
        internal bool ClubCoursesReady=>side15Ready&&side15RaceBuilt;
        internal Vector2 ClubStart(int id)=>side15RaceStart[id];
        internal float ClubHeading(int id)=>side15RaceHead[id];
        public static string[] ClubCourses()=>(string[])Side15RaceName.Clone();
        internal string ClubName(int id)=>Side15RaceName[id];
        internal bool ClubCanEnter=>ClubCoursesReady&&!side15JobOn&&!side15RaceOn;
        internal float ClubClock=>side15RaceClock;
        internal bool ClubRacing=>side15RaceOn;
        internal bool ClubWaiting=>side15RaceCount>0;
        internal int ClubGate=>side15RaceGate;
        internal int ClubGates=>side15GateCount;
        internal float ClubLength=>side15PathTotal;
        internal int ClubPlace=>side15RacePlace;
        internal bool ClubStartRace(Homecoming game,int id){
            Side15RaceTryStart(game);
            if(!side15RaceOn)Debug.LogWarning($"CLUBGRID job {side15JobOn} walking {game.Side15Walking} quest {game.QuestOn84} near {Side15NearestRace(game.Side15Player,22)} speed {game.Side15Speed:F1}");
            return side15RaceOn&&side15Race==id;
        }
        internal void ClubLeave()=>Side15RaceClear(false);
        internal void ClubResult(Homecoming game,bool finished){
            int rivals=0;
            foreach(var rival in side15Rival)
                if(rival.finished&&(!finished||rival.finishClock<side15RaceClock))rivals++;
            // Read mission state before the harness leaves a timed-out race.
            string reason=finished?"finish":side15RaceOn?"timeout":side15PinnedOut?"pinned":
                game.Side15Walking?"on-foot":game.Side15EngineDead?"engine":
                (Valley.CarRot*Vector3.up).y<.25f?"overturned":
                side15Recovery.Pending&&side15Recovery.SecondsLeft(side15RaceClock)<=0?"recovery-expired":"wreck";
            Debug.Log($"CLUBEND reason={reason} rivalsFinishedAhead={rivals} recovering={side15Recovery.Pending} lastDv={game.Side15LastDv:F2}");
        }
        Vector2 ClubPoint(float s){
            Side15SamplePath(side15RacePath[side15Race],side15PathCum,Mathf.Clamp(s,0,side15PathTotal),out var p,out _);
            return p;
        }
        internal void ClubPilot(Homecoming game,Vector2 pos,float bearing,float v,out float gas,out float turn){
            var path=side15RacePath[side15Race];
            float s=Side15GateAlong(path,side15PathCum,side15GateAlong,side15GateCount,side15RaceGate,pos);
            float look=Mathf.Clamp(5+v*.47f,6,25);
            var target=ClubPoint(s+look);
            if(s+look>side15GateAlong[side15RaceGate]+10)target=side15Gate[side15RaceGate];
            var center=ClubPoint(s);
            var forward=(target-center).normalized;
            var right=new Vector2(-forward.y,forward.x);
            float bendAhead=Vector2.Angle(forward,ClubPoint(s+look+30)-target);
            target=game.ClubPassingLine(target,forward,right,v,s,bendAhead);
            var error=Mathf.DeltaAngle(bearing*Mathf.Rad2Deg,WorldData.Heading(target-pos)*Mathf.Rad2Deg)*Mathf.Deg2Rad;
            turn=Mathf.Clamp(error*(2.3f+.16f*v)-game.ClubYaw*.006f,-1,1);
            float desired=game.ClubCruise;
            // Estimate curvature over 20 m, allowing room to brake before each bend.
            for(float offset=0;offset<105&&s+offset+20<side15PathTotal;offset+=5){
                var a=ClubPoint(s+offset);
                var b=ClubPoint(s+offset+10);
                var c=ClubPoint(s+offset+20);
                float bend=Vector2.Angle(b-a,c-b)*Mathf.Deg2Rad;
                if(bend>.04f)desired=Mathf.Min(desired,Mathf.Sqrt(game.ClubCornerLimit/bend+game.ClubBrakeRate*offset));
            }
            // Lift on approach to gate six. Waiting
            // for the hairpin alone leaves too little room to react.
            if(side15Race==2&&s<521)
                desired=Mathf.Min(desired,Mathf.Sqrt(23*23+15*Mathf.Max(0,495-s)));
            if(Mathf.Abs(error)>.65f)desired=Mathf.Min(desired,10);
            desired=game.ClubTrafficLimit(target,forward,right,v,desired);
            gas=v>desired+1?-1:v<desired?1:0;
        }
    }

    public sealed partial class Homecoming
    {
        public bool ClubChecksDone {get;private set;}
        public bool ClubChecksPassed {get;private set;}
        bool clubPad;
        int clubTurnSteps;
        Side15Host clubRace;
        float clubMeters,clubPaved,clubTop,clubBraking;
        // RouteBetween follows the right lane. For a pass, aim relative to the
        // local road center so the offset survives changes to the lane width.
        internal float ClubCruise,ClubCornerLimit,ClubBrakeRate;
        float clubLine,clubMerge,clubExit,clubBend,clubGridWait;
        int clubTrace;
        // Score a set of possible lines against the same obstacle shapes and
        // vehicle list used by the game. Only the pilot reads these scores.
        readonly float[] clubCosts=new float[21];
        internal Vector2 ClubPassingLine(Vector2 target,Vector2 forward,Vector2 right,float v,float along,float bendAhead){
            // Hold the chosen side during a pass. An intersection can match
            // the crossing street instead, so carry the lane through it.
            float pass=Mathf.InverseLerp(clubMerge+23,clubMerge,along);
            // On the long sweeping section set up outside the traffic stream
            // before turning in. Finish the pass well before the hairpin.
            float sweep=clubBend==0?0:Mathf.InverseLerp(274,310,along)*Mathf.InverseLerp(501,467,along);
            float lane=Mathf.Lerp(clubExit,clubLine,pass)*Mathf.InverseLerp(34,10,bendAhead);
            lane=Mathf.Lerp(lane,clubBend,sweep);
            if(!RoadNear(target,out var road)||road.distance>6||
               Mathf.Abs(Vector2.Dot(forward,WorldData.Direction(road.heading)))<.8f)
                return target+right*(lane-1.8f);
            float current=Vector2.Dot(player-road.point,right);
            // Once between the streams, switching shoulders is too abrupt
            // at speed. Stay near the centre until there is room to turn.
            float reach=Mathf.Lerp(1.35f,4.5f,Mathf.Max(pass,sweep));
            if(clubBend!=0&&along>=490){
                // Let the car straighten over the crest, then give it room
                // to pass a queue on either side before the hairpin.
                float room=Mathf.InverseLerp(516,530,along)*Mathf.InverseLerp(584,562,along);
                lane=Mathf.Lerp(.45f,clubExit,room);
                reach=Mathf.Lerp(.9f,4.5f,room);
            }
            // At low speed the pilot can pull out around a stopped queue.
            // Keep scoring solid obstacles and approaching traffic on both sides.
            reach=Mathf.Lerp(reach,4.5f,Mathf.InverseLerp(17,6,v));
            float Offset(int j)=>(j-10)*.45f;
            for(int j=0;j<clubCosts.Length;j++){
                float x=Offset(j);
                clubCosts[j]=2*Mathf.Abs(x-lane)+.35f*Mathf.Abs(x-current)+
                    48*Mathf.Max(0,Mathf.Abs(x)-reach);
            }
            int count=Solid8Around(road.point,16);
            for(int i=0;i<count;i++){
                var obstacle=solid8Close[i];
                if(obstacle.dead)continue;
                float ahead=Vector2.Dot(obstacle.c-player,forward);
                if(ahead< -2)continue;
                float d=Vector2.Dot(obstacle.c-road.point,forward);
                for(int j=0;j<clubCosts.Length;j++){
                    var point=road.point+right*Offset(j)+forward*d;
                    float margin=obstacle.Distance(point,out _);
                    clubCosts[j]+=Mathf.Max(0,1.65f-margin)*24;
                }
            }
            Collide16Build();
            for(int i=0;i<collide16Count;i++){
                ref var other=ref collide16List[i];
                if(other.kind==Collide16IsPlayer)continue;
                float ahead=Vector2.Dot(other.map-player,forward);
                float closing=Mathf.Max(v,12)-Vector2.Dot(other.velocity,forward);
                if(ahead< -4||ahead>Mathf.Max(16,closing*1.1f))continue;
                float t=Mathf.Clamp(ahead/Mathf.Max(5,closing),0,.95f);
                float offset=Vector2.Dot(other.map+other.velocity*t-road.point,right);
                // Follow each car's lane through a bend. Constant velocity
                // extrapolation alone projects oncoming cars across the road.
                if(other.kind==Collide16IsTraffic&&Mathf.Abs(Vector2.Dot(other.forward,forward))>.9f&&
                   RoadNear(other.map,out var local)&&local.distance<5&&
                   Mathf.Abs(Vector2.Dot(WorldData.Direction(local.heading),forward))>.9f){
                    var side=new Vector2(-other.forward.y,other.forward.x);
                    float track=Vector2.Dot(other.map-local.point,side);
                    offset=track*Mathf.Sign(Vector2.Dot(other.forward,forward));
                }
                for(int j=0;j<clubCosts.Length;j++){
                    float gap=Mathf.Abs(Offset(j)-offset)-other.width*.5f;
                    float urgency=Mathf.InverseLerp(1.05f,.6f,t);
                    clubCosts[j]+=Mathf.Max(0,1.48f-gap)*Mathf.Lerp(10,32,urgency);
                }
            }
            int best=0;
            for(int j=1;j<clubCosts.Length;j++)if(clubCosts[j]<clubCosts[best])best=j;
            if(clubTrace!=Mathf.FloorToInt(clubRace.ClubClock*2)){
                clubTrace=Mathf.FloorToInt(clubRace.ClubClock*2);
                Debug.Log($"CLUBLINE {clubRace.ClubClock:F2}s along={along:F1} v={v:F1} current={current:F2} target={Offset(best):F2} pos={player}");
            }
            return road.point+right*Offset(best);
        }
        // Only the Editor driver reads this limit. Keep passing if its chosen
        // line clears the vehicle in time, otherwise lift or use the brake.
        int clubBrakingFor;
        internal float ClubTrafficLimit(Vector2 target,Vector2 forward,Vector2 right,float v,float desired){
            Collide16Build();
            Collide16Self(out var me,out _);
            float shift=Vector2.Dot(target-me,right);
            int blocker=-1;
            float gap=0,seconds=0;
            for(int i=0;i<collide16Count;i++){
                ref var car=ref collide16List[i];
                if(car.kind==Collide16IsPlayer||car.deck!=floor)continue;
                var rel=car.map-me;
                float ahead=Vector2.Dot(rel,forward);
                float lead=Vector2.Dot(car.velocity,forward);
                float closing=v-lead;
                if(ahead<=0||closing<=0||ahead>100)continue;
                // Use bumper separation, including the projected shape of a
                // crossing vehicle. A driver cannot change lanes instantly.
                float c=Mathf.Abs(Vector2.Dot(car.forward,forward));
                float s=Mathf.Abs(Vector2.Dot(car.forward,right));
                float room=ahead-.5f*(shellLength+c*car.length+s*car.width);
                float t=Mathf.Max(0,room)/closing;
                if(t>3)continue;
                float drift=Vector2.Dot(car.velocity,right)*Mathf.Min(t,1.5f);
                float lateral=Vector2.Dot(rel,right)+drift-Mathf.Clamp(shift,-2*t*t,2*t*t);
                float width=.5f*(shellWidth+c*car.width+s*car.length)+.45f;
                if(Mathf.Abs(lateral)>width)continue;
                // Allow 6 m/s² for braking and leave two metres to react.
                // Don't request reverse when we get to walking pace.
                // At bumper distance t is zero. If the chosen line is clear,
                // allow a slow pull-out instead of crawling behind the queue.
                bool passing=Mathf.Abs(Vector2.Dot(rel,right)-shift)>width;
                float limit=Mathf.Max(passing?4:1,Mathf.Max(0,lead)+Mathf.Sqrt(12*Mathf.Max(0,room-2)));
                if(limit>=desired)continue;
                desired=limit;
                blocker=i;gap=room;seconds=t;
            }
            int key=blocker<0||v<=desired+1?0:collide16List[blocker].key;
            if(key!=0&&clubBrakingFor!=key)
                Debug.Log($"CLUBBRAKE {clubRace.ClubClock:F2}s key={key} kind={collide16List[blocker].kind} gap={gap:F2} ttc={seconds:F2} speed={v:F2} limit={desired:F2}");
            clubBrakingFor=key;
            return desired;
        }
        public void ClubRoadChecks(){
            if(!Application.isBatchMode||ClubHatchSession!=this)return;
            StartCoroutine(ClubCheckRuns());
        }

        internal void ClubCheckInput(){
            if(safetyInput){SafetySample();return;}
            float gas=0,turn=0;
            if(clubPad){
                if(fleetStraight)gas=1;
                if(clubTurnSteps>0){turn=1;clubTurnSteps--;}
            }else if(clubRace&&clubRace.ClubRacing){
                if(!clubRace.ClubWaiting){
                    float v=chassis.linearVelocity.magnitude;
                    clubRace.ClubPilot(this,player,heading,speed,out gas,out turn);
                    clubMeters+=v*Step;
                    FleetRaceSample(v,gas,turn);
                    if(drive10Wheels[0].surface==Drive10Surface.Asphalt)clubPaved+=v*Step;
                    if(gas<0)clubBraking+=Step;
                    clubTop=Mathf.Max(v,clubTop);
                }
            }else return;
            p1Gas.Clear();p1Turn.Clear();p1Hand.Clear();
            p1Gas.Sample(gas,false);p1Turn.Sample(turn,false);
        }

        IEnumerator ClubCheckRuns(){
            // Exercise a normal garage transition through the game, without
            // the test driver's part fitter selecting the new vehicle.
            var rack=tune18.Rack;
            var stock=VehicleTables.Hatchback;
            bool native=UsingNativeWheels&&HandlingProfile==VehicleHandling.Profile.Arcade;
            SelectOwn78(0);
            Engage();
            var step=new WaitForFixedUpdate();
            for(int i=0;i<3;i++)yield return step;
            bool restored=VehicleHandling.TryGet(VehicleHandling.Coupe,out var coupeProfile)&&
                UsingNativeWheels&&HandlingProfile==coupeProfile&&tires[0].forwardFriction.stiffness>0;
            SelectOwn78(-1);
            Engage();
            for(int i=0;i<3;i++)yield return step;
            bool switched=native&&restored&&UsingNativeWheels&&tires[0].forwardFriction.stiffness>0&&
                rack==stock.Rack&&tune18.Rack==stock.Rack&&Mathf.Approximately(tune18.SteerExtra,stock.SteerExtra);
            Debug.Log($"CLUBCHECK garage Club / coupe / Club {switched} native {native} restored {restored} rack {rack==stock.Rack}");
            var pad=new GameObject("Club steering check");
            var origin=chassis.position+Vector3.up*120;
            pad.transform.position=origin-Vector3.up*.5f;
            pad.AddComponent<BoxCollider>().size=new Vector3(150,1,150);
            clubPad=drive10OnPad=true;
            var handling=new VehicleHandling();
            float arcade=0,sim=0;
            foreach(VehicleHandling.Profile profile in System.Enum.GetValues(typeof(VehicleHandling.Profile))){
                handling.profile=profile;
                ClubHatchTune(handling);
                ParkPhysics();
                speed=0;
                Engage();
                chassis.position=origin+Vector3.up*.04f;
                chassis.rotation=Quaternion.identity;
                Physics.SyncTransforms();
                for(int i=0;i<75;i++)yield return step;
                chassis.linearVelocity=Vector3.forward*32;
                for(int i=0;i<15;i++)yield return step;
                float entry=30.5f;
                chassis.linearVelocity=Vector3.forward*entry;
                clubTurnSteps=65;
                for(int i=0;i<65;i++)yield return step;
                Debug.Log($"CLUBTURN {profile} entry {entry*3.6f:F1} km/h steer {steerDegrees:F2} yaw {ClubYaw:F2} deg/s slip {Drive10Slide():F1}");
                if(profile==VehicleHandling.Profile.Arcade)arcade=ClubYaw;
                if(profile==VehicleHandling.Profile.Simulation)sim=ClubYaw;
            }
            ParkPhysics();
            clubPad=drive10OnPad=false;
            Destroy(pad);
            handling.profile=VehicleHandling.Profile.Arcade;
            ClubHatchTune(handling);
            ClubChecksPassed=switched&&arcade>sim&&sim>0;
            var host=Side15Host.ClubHost;
            if(!host||!host.ClubCoursesReady){Debug.LogError("CLUBRACE missing street races");ClubChecksPassed=false;}
            else {
                // Use the same build throughout. Each grid restores its damage
                // and starts at rest. Avoid reloading the garage between runs.
                ClubHatchInstall(ClubHatchParts.Create(ClubHatchParts.Preset.Race));
                foreach(int id in new[]{2,5}){
                    // Vary the point at which the driver tucks back in after
                    // passing the three rivals. The mission still owns the road.
                    // Keep the passing side, merge point and cruising
                    // speed paired. Each attempt starts a fresh mission.
                    int attempt=0;
                    foreach(var plan in DrivingPlans(id)){
                        // Stagger entry before the countdown so we encounter
                        // moving traffic at different points along the course.
                        clubGridWait=1+1.25f*((attempt++/3)%5);
                        while(street13Outcome!=0)yield return null;
                        street13Health=Street13MaxHealth;
                        clubLine=plan.line;
                        clubMerge=plan.merge;
                        clubExit=plan.exit;
                        clubBend=plan.bend;
                        ClubCruise=plan.cruise;
                        ClubCornerLimit=plan.corner;
                        ClubBrakeRate=plan.brake;
                        yield return ClubMission(host,id);
                        if(clubFinished)break;
                    }
                    // The mission owns completion. Average speed is a diagnostic in CLUBRACE.
                    if(!clubFinished)ClubChecksPassed=false;
                }
            }
            ClubChecksDone=true;
        }

        static System.Collections.Generic.IEnumerable<(float cruise,float line,float merge,float exit,float bend,float corner,float brake)> DrivingPlans(int id){
            if(id==2){
                foreach(float side in new[]{-4.5f,-4.05f,-4.5f,-4.05f,-4.5f,-4.05f}){
                    yield return (44f,4.5f,54,.45f,side,135,17);
                    yield return (43f,4.5f,56,.45f,side,135,16);
                    yield return (43.5f,4.5f,53,0,side,136,17);
                }
            }else{
                foreach(float side in new[]{-4.5f,4.5f}){
                    yield return (44,side,40,0,0,130,16);
                    yield return (41.5f,side,49,.45f,0,135,17);
                    yield return (42.5f,side,42,0,0,132,16);
                    yield return (43,side,56,.45f,0,136,16);
                    yield return (42,side,44,-.45f,0,136,16);
                    yield return (41.5f,side,54,.45f,0,135,17);
                }
            }
        }

        public bool ClubRaceAvailable=>ClubHatchAvailable&&Side15Host.ClubHost&&Side15Host.ClubHost.ClubCanEnter;
        bool clubRestoreTraffic,clubTrafficBefore;
        public void ClubEnterRace(int id,bool clear){
            if(!ClubRaceAvailable||id<0||id>=Side15Host.ClubCourses().Length)return;
            StartCoroutine(ClubGrid(Side15Host.ClubHost,id,clear));
        }
        IEnumerator ClubGrid(Side15Host host,int id,bool clear){
            ClubHatchBusy=true;
            try {
                ClubHatchResume();
                ParkPhysics();
                if(clear){
                    clubTrafficBefore=trafficNone;
                    clubRestoreTraffic=trafficNone=true;
                }
                var start=host.ClubStart(id);
                yield return PreparePlace31(start,host.ClubName(id));
                float bearing=host.ClubHeading(id);
                var aim=WorldData.Direction(bearing);
                if(RoadNear(start,out var road)&&road.distance<5)
                    start=road.point+new Vector2(-aim.y,aim.x)*(Application.isBatchMode?clubLine:1.5f);
                // Place can return a borrowed car. Refit the exact Inspector build
                // after streaming, without changing the fleet benchmark's selection.
                bool borrowed=!fleetMeasuring&&garageParts!=null&&garageParts.Slot<0;
                if(borrowed)GarageReturnCar();
                Place(start,bearing);
                if(borrowed)GarageFitAtStart();
                else FleetChooseAtGrid(start,bearing);
                ClubFreshStart();
                Engage();
                yield return new WaitForSeconds(Application.isBatchMode?clubGridWait:1);
                if(!host.ClubStartRace(this,id))Tell("Stop at the start gate to enter the race",3);
            } finally { ClubHatchBusy=false; ClubRestoreRoad(); }
        }
        internal void ClubRestoreRoad(){
            if(!clubRestoreTraffic||ClubHatchBusy||Side15Host.Score17Racing)return;
            trafficNone=clubTrafficBefore;
            clubRestoreTraffic=false;
        }

        bool clubFinished;
        IEnumerator ClubMission(Side15Host host,int id){
            clubFinished=false;
            yield return ClubGrid(host,id,false);
            if(!host.ClubRacing||trafficNone||traffic.Count==0||!UsingNativeWheels||HandlingProfile!=VehicleHandling.Profile.Arcade){
                if(host.ClubRacing)host.ClubLeave();
                Debug.LogWarning($"CLUBRACE {host.ClubName(id)} missing start, native Arcade or traffic");
                ClubChecksPassed=false;
                yield break;
            }
            int gates=host.ClubGates;
            int hits=Side15Impacts;
            int lastHit=hits;
            clubMeters=clubPaved=clubTop=clubBraking=0;
            clubBrakingFor=0;
            clubRace=host;
            float begin=Time.fixedTime;
            int lastGate=0;
            Debug.Log($"CLUBRACE start {host.ClubName(id)} {host.ClubLength:F0} m gates {gates} {tune18.Power/1000:F1} kW traffic {!trafficNone} cars {traffic.Count} line {clubLine} cruise {ClubCruise} merge {clubMerge} sweep {clubBend} wait {clubGridWait}");
            while(host.ClubRacing&&Time.fixedTime-begin<90){
                if(lastHit!=Side15Impacts){
                    lastHit=Side15Impacts;
                    Debug.Log($"CLUBHIT {host.ClubClock:F1}s {player} {crash8Last?.name} dv {crash8LastDv:F1}");
                }
                if(lastGate!=host.ClubGate){
                    lastGate=host.ClubGate;
                    Debug.Log($"CLUBGATE {id} {lastGate}/{gates} {host.ClubClock:F1}s {clubMeters:F0}m {ClubHatchSpeed:F1}mph {player}");
                }
                yield return null;
            }
            clubRace=null;
            bool finish=!host.ClubRacing&&host.ClubGate>=gates&&host.ClubClock>0;
            float elapsed=Time.fixedTime-begin;
            float mph=clubMeters*2.236936f/Mathf.Max(.01f,host.ClubClock);
            host.ClubResult(this,finish);
            FleetRaceRead(host,gates,finish,mph,Side15Impacts-hits);
            Debug.Log($"CLUBRACE {(finish?"FINISH":"DNF")} {host.ClubName(id)} place {host.ClubPlace} gates {host.ClubGate}/{gates} {clubMeters:F1}m {host.ClubClock:F2}s ({elapsed:F2}s incl countdown) mean {mph:F2} mph peak {clubTop*2.236936f:F1} paved {100*clubPaved/Mathf.Max(1,clubMeters):F1}% braking {clubBraking:F1}s impacts {Side15Impacts-hits} end {player} {crash8Last?.name}");
            clubFinished=finish;
            if(!finish){
                foreach(var other in crash8Cars){
                    if(other!=null&&other.active)Debug.Log($"CLUBOTHER {other.go.name} parked {other.parked} driver {other.collide16Owner} traffic {other.car!=null} pos {other.body.position}");
                }
                Debug.Log($"CLUBIMPACT point {crash8Point} normal {crash8Normal} dv {crash8LastDv:F1} collider {(crash8Last?crash8Last.name:"none")}");
                if(crash8Last)foreach(var pool in solid8Pool)foreach(var slot in pool){
                    if(slot.shape!=null&&slot.t==crash8Last.transform)
                        Debug.Log($"CLUBOTHER solid {slot.shape.source} at {slot.shape.c} size {slot.shape.hx:F2}x{slot.shape.hz:F2}");
                }
            }
            if(host.ClubRacing)host.ClubLeave();
            ClubRestoreRoad();
        }
    }
}
#endif
