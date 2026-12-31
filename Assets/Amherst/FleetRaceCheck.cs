#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Side15Host
    {
        // Record actual rival progress including traffic delays. The grid
        // offset is logged at launch so it is never counted as distance.
        internal void FleetRivalSample(int car,int route,int attempt){
            for(int n=0;n<Side15RivalCount;n++){
                var r=side15Rival[n];
                float finish=r.finished?r.finishClock:0;
                Debug.Log(FormattableString.Invariant($"RIVAL {car},{route},{attempt},{n},{side15RaceClock:F3},{r.along:F2},{r.speed:F2},{r.gate},{finish:F3}"));
            }
        }
    }

    // Uses the Club test garage, its actual start gate, its pilot and the mission's own clock.
    // This check records what the stock cars can do. A slower car is a valid measurement.
    public sealed partial class Homecoming
    {
        public bool FleetRacesDone {get;private set;}
        public bool FleetRacesValid {get;private set;}
        const int FleetRaceBuild=100;
        int fleetRaceId, fleetRaceCar, fleetRaceAttempt;
        bool fleetMeasuring, fleetStarted, fleetWrong;
        float fleetGas, fleetLaunch, fleetHundred, fleetWheelspin, fleetLimited, fleetPowerCap, fleetBend, fleetGround;
        int fleetMinTraffic, fleetNextSample;
        readonly int[] fleetRaceCars={FleetRaceBuild, Cars18.Hatchback, VehicleHandling.Coupe, VehicleHandling.Roadster,
            Cars18.Muscle, Cars18.Sedan, Cars18.Sedan2, Cars18.WhiteSedan, Cars18.Wagon, Cars18.Pickup, Cars18.Suv, Cars18.Van,
            Cars18.Taxi, Cars18.Police, Cars18.Ambulance, Cars18.BoxTruck, Rally21.Pippin, Rally21.Vetta, Rally21.Quabbin,
            Cars18.Juniper124, Cars18.Granite124, Cars18.Orchard124};
        int FleetRaceKey=>fleetRaceCar==FleetRaceBuild?Cars18.Hatchback:fleetRaceCar;

        public void MeasureFleetRaces(){
            if(!Application.isBatchMode||ClubHatchSession!=this||!ClubHatchReady||fleetMeasuring)return;
            fleetMeasuring=FleetRacesValid=true;
            StartCoroutine(FleetTrials());
        }

        // Called before the countdown only. Subsequent input comes exclusively from ClubPilot.
        void FleetChooseAtGrid(Vector2 grid,float bearing){
            if(!fleetMeasuring)return;
            // A previous wreck can leave a pursuit active and block a rally loan.
            // Reset between trials only. In-race police and traffic remain live.
            if(street13Stars>0||street13Heat>0){
                Debug.Log($"FLEETRESET {fleetRaceCar} stars={street13Stars} heat={street13Heat:F2}");
                StreetSetStars(0);
            }
            int key=FleetRaceKey;
            if(key==Cars18.Hatchback)return;
            if(key<0||key==Cars18.Muscle)SelectOwn78(key<0?-key-1:2);
            else if(Rally21.Is(key)){
                if(!Lend21(key,grid,bearing))throw new InvalidOperationException($"No rally loan {key} stars={street13Stars} outcome={street13Outcome} limp={Move10Limp} eligible={CanLend21}");
            }else Street13Enter(grid,bearing,floor,key,0);
        }
        void FleetRaceSample(float v,float gas,float turn){
            if(!fleetMeasuring)return;
            if(tune18Key!=FleetRaceKey||!UsingNativeWheels||HandlingProfile!=VehicleHandling.Profile.Arcade||
               trafficNone||!motoring)fleetWrong=true;
            if(clubRace.ClubClock>=fleetNextSample){
                clubRace.FleetRivalSample(fleetRaceCar,fleetRaceId,fleetRaceAttempt);
                fleetNextSample+=5;
            }
            fleetMinTraffic=Mathf.Min(fleetMinTraffic,traffic.Count);
            if(fleetLaunch<0&&v>=26.8224f)fleetLaunch=clubRace.ClubClock;
            if(fleetHundred<0&&clubMeters>=100)fleetHundred=clubRace.ClubClock;
            if(Mathf.Abs(turn)>.55f)fleetBend+=Step;
            if(tune18.Governor>0&&v>=tune18.Governor-.6f)fleetLimited+=Step;
            bool spin=false;
            for(int i=0;i<4;i++){
                var wheel=tires[i];
                if(!wheel.GetGroundHit(out var h))continue;
                fleetGround+=Step*.25f;
                if(wheel.motorTorque>0&&Mathf.Abs(h.forwardSlip)>wheel.forwardFriction.extremumSlip)spin=true;
            }
            if(gas>0){
                fleetGas+=Step;
                if(spin)fleetWheelspin+=Step;
                if(tune18.Power>0&&Mathf.Abs(speed)>2&&tune18.Power*tune18.Radius[1]/(4*Mathf.Abs(speed))<
                    tune18.Torque*Mathf.Clamp01(1-Mathf.Abs(speed)/tune18.Fade))fleetPowerCap+=Step;
            }
        }
        void FleetRaceRead(Side15Host host,int gates,bool finished,float mph,int hits){
            if(!fleetMeasuring)return;
            fleetStarted=true;
            bool valid=!fleetWrong&&tune18Key==FleetRaceKey&&fleetMinTraffic>0&&host.ClubClock>0;
            if(!valid)FleetRacesValid=false;
            string result=!valid?"INVALID":finished?"FINISH":"DNF";
            Debug.Log(FormattableString.Invariant($"TRIAL {fleetRaceCar},{fleetRaceId},{fleetRaceAttempt},{result},{host.ClubGate},{gates},{host.ClubPlace},{clubMeters:F3},{host.ClubClock:F3},{mph:F4},{clubTop*2.236936f:F2},{hits},{fleetMinTraffic},{clubPaved:F2},{fleetLaunch:F2},{fleetHundred:F2},{fleetGas:F2},{clubBraking:F2},{fleetBend:F2},{fleetWheelspin:F2},{fleetLimited:F2},{fleetPowerCap:F2},{fleetGround:F2},{tune18.Mass:F1},{tune18.Power:F1},{tune18.Torque:F2},{tune18.Governor:F2},{tune18.Fade:F2},{player.x:F2},{player.y:F2}"));
        }
        // Optional control, never a qualifying run. Isolate launch and gearing
        // from traffic, hills and cornering on the Club garage's asphalt test pad.
        bool fleetStraight;
        IEnumerator FleetControl(Side15Host host){
            var grid=host.ClubStart(2);
            float headingAtGrid=host.ClubHeading(2);
            Place(grid,headingAtGrid);
            FleetChooseAtGrid(grid,headingAtGrid);
            ClubFreshStart();
            Engage();
            var step=new WaitForFixedUpdate();
            var origin=chassis.position+Vector3.up*120;
            var pad=new GameObject("Fleet straight control");
            pad.transform.position=origin+Vector3.forward*345-Vector3.up*.5f;
            pad.AddComponent<BoxCollider>().size=new Vector3(200,1,850);
            clubPad=drive10OnPad=true;
            chassis.position=origin+Vector3.up*.04f;
            chassis.rotation=Quaternion.identity;
            Physics.SyncTransforms();
            for(int i=0;i<90;i++)yield return step;
            int hits=Side15Impacts;
            var from=chassis.position;
            float shortTime=0,launch=0,longTime=0,wet=0,load=0,limit=0;
            bool valid=chassis.linearVelocity.magnitude<.5f;
            fleetStraight=true;
            for(int n=1;n<=6000;n++){
                yield return step;
                float t=n*Step;
                float v=chassis.linearVelocity.magnitude;
                float distance=chassis.position.z-from.z;
                if(tune18Key!=FleetRaceKey||!UsingNativeWheels||HandlingProfile!=VehicleHandling.Profile.Arcade||
                   !motoring||Mathf.Abs(chassis.position.x-from.x)>15){valid=false;break;}
                wet=Mathf.Max(wet,drive10Wetness);
                for(int i=0;i<4;i++)if(tires[i].isGrounded)load+=Step*.25f;
                if(tune18.Governor>0&&v>=tune18.Governor-.6f)limit+=Step;
                if(launch==0&&v>=26.8224f)launch=t;
                if(shortTime==0&&distance>=440)shortTime=t;
                if(distance>=670){longTime=t;break;}
            }
            fleetStraight=false;
            valid&=longTime>0&&load>.98f*longTime&&Side15Impacts==hits;
            Debug.Log(FormattableString.Invariant($"CONTROL {fleetRaceCar},{valid},{launch:F2},{shortTime:F2},{longTime:F2},{chassis.linearVelocity.magnitude*2.236936f:F2},{load:F2},{limit:F2},{wet:F2}"));
            if(!valid)FleetRacesValid=false;
            // With the same car on the same pad, reach 60 under engine power,
            // hold the stick for .65 s, then let go. Never set velocity for a test.
            if(FleetRaceKey==Cars18.Hatchback){
                var handling=new VehicleHandling();
                foreach(var mode in new[]{VehicleHandling.Profile.Arcade,VehicleHandling.Profile.Street,VehicleHandling.Profile.Simulation}){
                    ParkPhysics();
                    speed=steering=0;
                    ClubFreshStart();
                    handling.profile=mode;
                    ClubHatchTune(handling);
                    Engage();
                    chassis.position=origin+Vector3.up*.04f;
                    chassis.rotation=Quaternion.identity;
                    Physics.SyncTransforms();
                    for(int i=0;i<90;i++)yield return step;
                    fleetStraight=true;
                    for(int i=0;i<2500&&speed<26.8224f;i++)yield return step;
                    fleetStraight=false;
                    if(speed<26.8224f||HandlingProfile!=mode){FleetRacesValid=false;break;}
                    float entry=speed;
                    clubTurnSteps=65;
                    for(int i=0;i<65;i++)yield return step;
                    float yawRate=ClubYaw,slip=Drive10Slide(),angle=steerDegrees;
                    for(int i=0;i<50;i++)yield return step;
                    Debug.Log(FormattableString.Invariant($"TURN {fleetRaceCar},{mode},{entry*2.236936f:F2},{angle:F2},{yawRate:F2},{slip:F2},{ClubYaw:F2},{Drive10Slide():F2}"));
                }
                handling.profile=VehicleHandling.Profile.Arcade;
                ClubHatchTune(handling);
            }
            ParkPhysics();
            clubPad=drive10OnPad=false;
            Destroy(pad);
        }
        static string FleetOption(string key,string fallback){
            var args=Environment.GetCommandLineArgs();
            int index=Array.IndexOf(args,key);
            return index>=0&&index+1<args.Length?args[index+1]:fallback;
        }
        IEnumerator FleetTrials(){
            for(int frame=0;frame<900&&!ClubRaceAvailable;frame++)yield return null;
            if(!ClubRaceAvailable||trafficNone)throw new InvalidOperationException("Traffic and live missions required");
            var host=Side15Host.ClubHost;
            int attempts=Mathf.Clamp(int.Parse(FleetOption("-fleetAttempts","6")),1,24);
            int first=int.Parse(FleetOption("-fleetFirst","0"));
            var keys=new HashSet<string>(FleetOption("-fleetKeys",string.Join(",",fleetRaceCars)).Split(','));
            var routes=new HashSet<string>(FleetOption("-fleetRoutes","2,5").Split(','));
            int trials=0;
            foreach(int id in new[]{0,2,5}){
                if(!routes.Contains(id.ToString()))continue;
                fleetRaceId=id;
                foreach(int car in fleetRaceCars){
                    if(!keys.Contains(car.ToString()))continue;
                    fleetRaceCar=car;
                    while(street13Outcome!=0)yield return null;
                    ParkPhysics();
                    if(Lent21>=0)GiveBack21(player,heading);
                    if(street13Other)Street13CarsDispose();
                    if(FleetRaceKey==Cars18.Hatchback)
                        ClubHatchInstall(ClubHatchParts.Create(car==FleetRaceBuild?ClubHatchParts.Preset.Race:ClubHatchParts.Preset.Daily));
                    else SelectOwn78(-1);
                    if(id==0){
                        yield return FleetControl(host);
                        trials++;
                        continue;
                    }
                    var plans=new List<(float cruise,float line,float merge,float exit,float bend,float corner,float brake)>(DrivingPlans(id));
                    int validStarts=0;
                    for(int n=first;n<first+attempts;n++){
                        while(street13Outcome!=0)yield return null;
                        street13Health=Street13MaxHealth;
                        fleetRaceAttempt=n+1;
                        // Interleave the two sides of the street so the same six plans
                        // include both lines for every car, even if one side is blocked.
                        int index=id==5?(n/2%6)+(n%2)*6:n%plans.Count;
                        var plan=plans[index];
                        clubGridWait=1+1.25f*((n/3)%5);
                        clubLine=plan.line;clubMerge=plan.merge;clubExit=plan.exit;clubBend=plan.bend;
                        ClubCruise=plan.cruise;ClubCornerLimit=plan.corner;ClubBrakeRate=plan.brake;
                        // Optional follow-up plans. Hold the pass longer instead of
                        // returning to the middle of two streams of traffic.
                        if(n==6||n==7){
                            clubLine=n==6?4.5f:-4.5f;
                            clubMerge=id==2?273:450;
                            if(id==2)clubBend=clubLine;
                        }else if(n>=8){
                            // Test the fast cars against traffic further along the route.
                            // Avoid a lane change at Night's fourth gate.
                            clubGridWait=1+1.25f*(n%4);
                            if(id==2){
                                clubLine=clubBend=4.5f;
                                clubMerge=440;
                                ClubCruise=n%2==0?44:41;
                            }else{
                                clubLine=n%3==0?4.5f:-4.5f;
                                clubMerge=n%2==0?42:57;
                            }
                        }
                        fleetGas=fleetWheelspin=fleetLimited=fleetPowerCap=fleetBend=fleetGround=0;
                        fleetLaunch=fleetHundred=-1;fleetMinTraffic=int.MaxValue;fleetNextSample=0;
                        fleetWrong=fleetStarted=false;
                        // Night sets its own hour. Start Pleasant Street at noon so a
                        // long batch cannot inherit overnight traffic density from Night.
                        if(id==5){
                            Valley.RequestHour(12,true);
                            yield return null;
                        }
                        Debug.Log($"GRID {car} {id} {n+1}");
                        yield return ClubMission(host,id);
                        trials++;
                        if(!fleetStarted)Debug.LogWarning($"NOSTART {car} {id} {n+1}");
                        else if(!fleetWrong&&fleetMinTraffic>0)validStarts++;
                    }
                    if(validStarts!=attempts)FleetRacesValid=false;
                    Debug.Log($"BATCH {car} {id} {validStarts}/{attempts} starts");
                }
            }
            fleetMeasuring=false;
            if(trials==0)FleetRacesValid=false;
            Debug.Log($"RACES DONE {trials} valid={FleetRacesValid}");
            FleetRacesDone=true;
        }
    }
}
#endif
