#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Run in Play Mode from a stopped garage car. No physics step
        // occurs between applying the test torque and reading the colliders.
        [ContextMenu("Checks/Performance handling")]
        public void PerformanceHandlingCheck(){
            if(!Application.isPlaying||ClubHatchSession!=this||!motoring||Mathf.Abs(speed)>.1f||burnout20Mode!=0||
               street13Other||missions13Lent||loaned78||walking)
                throw new InvalidOperationException("Stop in the Club Hatch sandbox before checking performance handling.");

            int original=OwnModel78;
            var build=upgrades20Forced;
            var profile=HandlingProfile;
            var settings=settingsForVehicle;
            try {
                upgrades20Forced=new Car20();
                PerformanceCarCheck(0,-1,VehicleTables.Coupe,.3f,1.7f);
                PerformanceCarCheck(1,-2,VehicleTables.Roadster,.3f,1.7f);
                PerformanceCarCheck(2,4,VehicleTables.Muscle,0,2);
                PerformanceCarCheck(0,-1,VehicleTables.Coupe,.3f,1.7f);
            } finally {
                upgrades20Forced=build;
                SelectOwn78(original);
                Engage();
                HandlingProfile=profile;
                settingsForVehicle=settings;
                foreach(var wheel in tires)wheel.motorTorque=0;
            }
            Debug.Log("Performance handling passed for coupe, roadster, Muscle and return to coupe.");
        }

        void PerformanceCarCheck(int model,int key,VehicleTable stock,float front,float rear){
            var rack=(float[])stock.Rack.Clone();
            var gears=(float[])stock.Gears.Clone();
            float torque=stock.Torque;
            SelectOwn78(model);
            Engage();
            // Street bodies receive a cached row with the current model's wheel positions.
            var fitted=key<0?stock:Tune18Row(key);
            if(tune18Key!=key||upgrades20From!=fitted||!UsingNativeWheels||
               HandlingProfile!=VehicleHandling.Profile.Arcade||tune18.Torque!=torque)
                throw new InvalidOperationException($"Expected stock native Arcade for {stock.Name} ({key}).");

            var handling=new VehicleHandling();
            float previous=0;
            foreach(VehicleHandling.Profile profile in Enum.GetValues(typeof(VehicleHandling.Profile))){
                handling.profile=profile;
                ApplyHandling(handling);
                VehicleWheels(torque,0,false,false,0);
                float stiffness=tires[0].forwardFriction.stiffness;
                if(HandlingProfile!=profile||!settingsForVehicle.Equals(handling.Active)||
                   stiffness<=0||Mathf.Approximately(stiffness,previous))
                    throw new InvalidOperationException($"{stock.Name} did not apply {profile} live.");
                previous=stiffness;
                for(int i=0;i<4;i++)
                    if(!Mathf.Approximately(tires[i].motorTorque,torque*(i<2?front:rear)))
                        throw new InvalidOperationException($"{stock.Name} {profile} torque on wheel {i}.");
            }
            if(stock.Torque!=torque||stock.Drive[0]!=front||stock.Drive[1]!=rear||
               !rack.SequenceEqual(stock.Rack)||!gears.SequenceEqual(stock.Gears))
                throw new InvalidOperationException($"Stock handling changed for {stock.Name}.");
        }
    }
}
#endif
