#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Run in Play Mode once the town is loaded. Keep the player's chassis
        // untouched and the test driver inactive so it never starts a game.
        [ContextMenu("Check service handling")]
        void ServiceHandlingCheck(){
            if(!Application.isPlaying||!ready||town==null)
                throw new InvalidOperationException("Load the town in Play Mode first.");
            var driver=new GameObject("Service handling check");
            driver.SetActive(false);
            var body=new GameObject("Service test chassis");
            try{
                var test=driver.AddComponent<Homecoming>();
                test.town=town;
                test.street13Other=true;
                test.chassis=body.AddComponent<Rigidbody>();
                for(int i=0;i<4;i++){
                    var wheel=new GameObject("Wheel");
                    wheel.transform.SetParent(body.transform,false);
                    test.tires[i]=wheel.AddComponent<WheelCollider>();
                }
                test.ServiceCheckFit(Cars18.Taxi,7,VehicleTables.Taxi);
                test.ServiceCheckFit(Cars18.Police,8,VehicleTables.Police);
                test.ServiceCheckFit(Cars18.Ambulance,10,VehicleTables.Ambulance);
                test.ServiceCheckFit(Cars18.BoxTruck,11,VehicleTables.Ambulance);
                test.ServiceCheckFit(Cars18.Taxi,7,VehicleTables.Taxi);
                Debug.Log("Service handling passed for all four bodies and profiles.");
            }finally{
                Destroy(body);
                Destroy(driver);
            }
        }

        void ServiceCheckFit(int shape,int id,VehicleTable stock){
            void Check(bool ok,string detail){
                if(!ok)throw new InvalidOperationException($"Service body {id} ({HandlingProfile}) failed {detail}");
            }
            var rack=(float[])stock.Rack.Clone();
            var sockets=(Vec[])stock.Sockets.Clone();
            street13Type=shape;
            Tune18Fit();
            Check(shape==id&&tune18Key==id&&tune18Kind[id]==stock,"model and table");
            Check(UsingNativeWheels&&HandlingProfile==VehicleHandling.Profile.Arcade,"Arcade on entry");
            Check(tune18!=stock&&chassis.mass==stock.Mass&&tune18.Torque==stock.Torque&&
                tune18.Brake==stock.Brake,"stock chassis and drivetrain");
            var axle=town.Axles18(id);
            for(int i=0;i<4;i++){
                var hub=new Vector3(i%2==0?axle.y:-axle.y,axle.x,i<2?axle.z:axle.w);
                Check(tires[i].radius==axle.x&&tires[i].transform.localPosition==
                    hub+Vector3.up*Tune18Hang(i>>1),$"wheel {i} geometry");
            }

            // No physics step or ground contact. Inspect raw wheel demands
            // before contact-dependent ABS and traction control intervene.
            var handling=new VehicleHandling();
            float arcadeGrip=0;
            foreach(VehicleHandling.Profile profile in Enum.GetValues(typeof(VehicleHandling.Profile))){
                handling.profile=profile;
                ApplyHandling(handling);
                Tune18Fit();
                Check(HandlingProfile==profile,"live profile");
                VehicleWheels(100,0,false,false,0);
                float grip=tires[0].forwardFriction.stiffness;
                if(profile==VehicleHandling.Profile.Arcade)arcadeGrip=grip;
                Check(grip>0&&(profile==VehicleHandling.Profile.Arcade||grip<arcadeGrip),"profile grip");
                for(int i=0;i<4;i++)
                    Check(tires[i].motorTorque==(i<2?0:200),$"wheel {i} drive");
                VehicleWheels(0,100,false,false,0);
                for(int i=0;i<4;i++)
                    Check(Mathf.Approximately(tires[i].brakeTorque,i<2?125:85),$"wheel {i} bias");
                VehicleWheels(0,0,true,false,0);
                for(int i=0;i<4;i++)
                    Check(tires[i].brakeTorque==(i<2?0:stock.Hand[1]),$"wheel {i} handbrake");
            }
            Check(stock.Rack.SequenceEqual(rack)&&stock.Sockets.SequenceEqual(sockets),"unchanged stock arrays");
        }
    }
}
#endif
