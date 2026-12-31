#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace Amherst
{
    // Only installed by the batch runner in the disposable test garage.
    [DefaultExecutionOrder(-105)]
    public sealed class FleetTrafficCheck : MonoBehaviour
    {
        internal Homecoming game;
        internal float pedal,turn;
        internal bool hand;
        void FixedUpdate()=>game.FleetInput(pedal,turn,hand);
    }

    public sealed partial class Homecoming
    {
        public bool FleetDone {get;private set;}
        public bool FleetPassed {get;private set;}
        FleetTrafficCheck fleetDriver;
        internal void FleetInput(float pedal,float turn,bool hand){
            p1Gas.Clear();p1Turn.Clear();p1Hand.Clear();
            p1Gas.Sample(pedal,false);p1Turn.Sample(turn,false);p1Hand.Sample(hand?1:0,false);
        }
        public void FleetBegin(){
            if(!Application.isBatchMode||ClubHatchSession!=this||!ClubHatchReady||fleetDriver)return;
            fleetDriver=gameObject.AddComponent<FleetTrafficCheck>();
            fleetDriver.game=this;
            FleetPassed=true;
            StartCoroutine(FleetRuns());
        }
        void FleetCheck(Action test){
            try {test();}
            catch(Exception ex){FleetPassed=false;Debug.LogException(ex);}
        }
        IEnumerator FleetRuns(){
            // The test garage is ready before the side-job host has built the map.
            for(int i=0;i<300&&!ClubRaceAvailable;i++)yield return null;
            var host=Side15Host.ClubHost;
            if(!ClubRaceAvailable||trafficNone){
                Debug.LogError("FLEET missing road or traffic");
                FleetPassed=false;
                FleetDone=true;
                yield break;
            }
            ParkPhysics();
            speed=0;
            Engage();
            FleetCheck(PassengerHandlingCheck);
            FleetCheck(ServiceHandlingCheck);
            FleetCheck(RallyHandlingCheck.Check);
            FleetCheck(PerformanceHandlingCheck);

            // Drive every stock body through a lane correction and a stop on
            // the first straight of Night Lantern, outside the mission.
            var start=host.ClubStart(2);
            float angle=host.ClubHeading(2);
            if(RoadNear(start,out var road)){
                var f=WorldData.Direction(angle);
                start=road.point+new Vector2(-f.y,f.x)*1.6f;
            }
            yield return PreparePlace31(start,"Fleet drive");
            int[] keys={VehicleHandling.Coupe,VehicleHandling.Roadster,Cars18.Muscle,
                Cars18.Sedan,Cars18.Sedan2,Cars18.WhiteSedan,Cars18.Wagon,
                Cars18.Pickup,Cars18.Suv,Cars18.Van,Cars18.Taxi,Cars18.Police,
                Cars18.Ambulance,Cars18.BoxTruck,Cars18.Juniper124,Cars18.Granite124,Cars18.Orchard124,
                Rally21.Pippin,Rally21.Vetta,Rally21.Quabbin};
            foreach(int key in keys){
                // Log each attempt. Only retry interference from an impact or
                // a stretch with no moving traffic, never a mechanical failure.
                for(int attempt=0;attempt<3;attempt++){
                    yield return FleetRoad(key,start,angle,false,attempt);
                    if(!fleetRetry)break;
                }
            }
            var farm=Rally21.Stages[0];
            float along=farm.start+60;
            var dirt=farm.Point(along);
            yield return PreparePlace31(dirt,"Farm stage");
            for(int key=Rally21.Pippin;key<=Rally21.Quabbin;key++)
                yield return FleetRoad(key,dirt,farm.Bearing(along),true);
            if(!GiveBack21(dirt,farm.Bearing(along)))FleetPassed=false;
            SelectOwn78(-1);
            Engage();
            if(!UsingNativeWheels||tune18Key!=Cars18.Hatchback||HandlingProfile!=VehicleHandling.Profile.Arcade)
                FleetPassed=false;
            Debug.Log($"FLEETCHECK {(FleetPassed?"PASS":"FAIL")} return={tune18Key}");
            FleetDone=true;
        }

        bool fleetRetry;
        IEnumerator FleetRoad(int key,Vector2 start,float angle,bool farm,int attempt=0){
            fleetRetry=false;
            while(street13Outcome!=0)yield return null;
            street13Health=Street13MaxHealth;
            var step=new WaitForFixedUpdate();
            var pilot=fleetDriver;
            pilot.pedal=pilot.turn=0;pilot.hand=false;
            ParkPhysics();
            // End the street-car fixture before borrowing a rally car. Otherwise
            // the lending system parks the last test truck on the new start line.
            if(Rally21.Is(key)&&street13Other&&Lent21<0){
                Street13CarsDispose();
                SelectOwn78(-1);
            }
            Place(start,angle);
            if(key<0||key==Cars18.Muscle)SelectOwn78(key<0?-key-1:2);
            else if(Rally21.Is(key)){
                if(!Lend21(key,start,angle)){
                    Debug.LogError($"FLEET missing rally loan {key}");FleetPassed=false;yield break;
                }
            }else Street13Enter(start,angle,floor,key,0);
            ClubFreshStart();
            Engage();
            bool correct=tune18Key==key&&UsingNativeWheels&&HandlingProfile==VehicleHandling.Profile.Arcade;
            for(int i=0;i<80+attempt*105;i++)yield return step;
            int hits=Side15Impacts;
            float peak=0,yawRate=0,nearest=float.PositiveInfinity,travel=0;
            var forward=WorldData.Direction(angle);
            var right=new Vector2(-forward.y,forward.x);
            var handling=new VehicleHandling();
            int profiles=0,contacts=0,driven=0,soil=0;
            int expected=(tune18.Drive[0]>0?1:0)|(tune18.Drive[1]>0?2:0);
            int cars=traffic.Count;
            bool stopping=false,stopped=false,braked=false;
            bool held=!farm,rearOnly=!farm;
            if(farm){
                Rally21.Held=true;
                try{
                    pilot.pedal=1;
                    for(int i=0;i<25;i++)yield return step;
                    held=Mathf.Abs(speed)<.5f&&tires[0].motorTorque==0&&tires[2].motorTorque==0&&tires[0].brakeTorque>0;
                }finally{Rally21.Held=false;}
            }
            for(int tick=0;tick<1500;tick++){
                float v=chassis.linearVelocity.magnitude;
                peak=Mathf.Max(peak,v);
                travel=Vector2.Dot(player-start,forward);
                if(v>3){
                    yawRate=Mathf.Max(yawRate,Mathf.Abs(ClubYaw));
                    foreach(var other in traffic)
                        if(other.speed>1)nearest=Mathf.Min(nearest,Vector2.Distance(other.lane,player));
                }
                if(trafficNone||!motoring||!UsingNativeWheels||tune18Key!=key||chassis.transform.up.y<.7f)correct=false;
                for(int w=0;w<4;w++){
                    var wheel=tires[w];
                    if(wheel.isGrounded&&wheel.forwardFriction.stiffness>0&&wheel.sidewaysFriction.stiffness>0)
                        contacts|=1<<w;
                    if(!stopping&&wheel.motorTorque>5)driven|=1<<(w>>1);
                    if(farm&&Rally21.Wheels[w].grounded&&Rally21.Wheels[w].ground.soil!=Rally21Soil.None)
                        soil|=1<<w;
                }
                int p=travel<8?0:travel<15?1:travel<22?2:travel<29?3:0;
                if((int)HandlingProfile!=p){
                    var velocity=chassis.linearVelocity;
                    handling.profile=(VehicleHandling.Profile)p;
                    ApplyHandling(handling);
                    if(chassis.linearVelocity!=velocity||HandlingProfile!=handling.profile||!settingsForVehicle.Equals(handling.Active))
                        correct=false;
                }
                if(v>3)profiles|=1<<p;
                float shift=travel>8&&travel<24?-.85f:0;
                var aim=start+forward*(travel+10)+right*shift;
                if(farm)aim=Rally21.Stages[0].Point(Rally21.Stages[0].start+60+travel+10)+right*shift;
                float error=Mathf.DeltaAngle(heading*Mathf.Rad2Deg,WorldData.Heading(aim-player)*Mathf.Rad2Deg);
                pilot.turn=Mathf.Clamp(error*.047f-ClubYaw*.006f,-.35f,.35f);
                if(travel>=(farm?37:58))stopping=true;
                if(stopping){
                    pilot.turn=0;
                    pilot.pedal=-1;
                    if(tires[0].brakeTorque>0)braked=true;
                    if(v<.55f){stopped=true;break;}
                }else pilot.pedal=v>(farm?12:16)?0:1;
                if(farm&&pilot.hand&&tires[2].brakeTorque>0&&tires[0].brakeTorque==0)rearOnly=true;
                pilot.hand=farm&&travel>30&&travel<31.5f;
                yield return step;
            }
            pilot.pedal=pilot.turn=0;pilot.hand=false;
            int impacts=Side15Impacts-hits;
            bool ok=correct&&contacts==15&&driven==expected&&profiles==15&&peak>=9&&yawRate>1&&
                stopped&&braked&&impacts==0&&held&&rearOnly&&(farm?soil==15:cars>0&&nearest<100);
            string scope=farm?"Farm":"Road";
            Debug.Log($"FLEET {scope} {key} {tune18.Name} {(ok?"PASS":"FAIL")} fit={correct} contacts={contacts} drive={driven}/{expected} profiles={profiles} peak={peak*2.236936f:F1}mph yaw={yawRate:F1} distance={travel:F1}m brake={braked} stop={stopped} final={chassis.linearVelocity.magnitude:F2}m/s cars={cars} moving={nearest:F1}m impacts={impacts} soil={soil} held={held} hand={rearOnly}");
            fleetRetry=!ok&&!farm&&attempt<2&&(impacts>0||nearest>=100);
            if(!ok&&!fleetRetry)FleetPassed=false;
        }
    }
}
#endif
