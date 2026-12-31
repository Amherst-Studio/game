#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Compare every scalar and both axles against the unmodified row, including
        // fitted geometry and rally settings. Compare contents, never array identity.
        public Rigidbody GarageCheckBuild(ClubHatchParts parts, VehicleHandling handling, bool stock){
            var key=parts.Key;
            if(!ClubHatchMatches(parts)||!UsingNativeWheels||!motoring||HandlingProfile!=handling.profile||
                !settingsForVehicle.Equals(handling.Active)||!Upgrades20.On)
                throw new InvalidOperationException($"Garage mismatch {parts.Label} key={tune18Key} body={Body21} expected={key} profile={HandlingProfile} power={tune18.Power} cut={Gears.cut} tires={Upgrades20Current?.tires}");
            if(stock){
                var original=key<0?GarageStock(key):Tune18Row(key);
                foreach(var field in typeof(VehicleTable).GetFields(BindingFlags.Instance|BindingFlags.Public)){
                    var expected=field.GetValue(original);
                    var got=field.GetValue(tune18);
                    if(!StructuralComparisons.StructuralEqualityComparer.Equals(expected,got))
                        throw new InvalidOperationException($"{parts.Label} changed stock {field.Name}");
                }
                if(!settingsForVehicle.Equals(VehicleHandling.Defaults(VehicleHandling.Profile.Arcade)))
                    throw new InvalidOperationException("Default profile changed on "+parts.Label);
            }
            var row=parts.Preview();
            if(tune18.Drive[0]!=row.Drive[0]||tune18.Drive[1]!=row.Drive[1]||
                !Mathf.Approximately(tune18.Com.Y,row.Com.Y)||!Mathf.Approximately(tune18.Inertia.Y,row.Inertia.Y))
                throw new InvalidOperationException("Axle or mass mismatch on "+parts.Label);
            for(int i=0;i<4;i++){
                var w=tires[i];int a=i>>1;
                if(!Mathf.Approximately(w.mass,row.WheelMass[a])||
                   !Mathf.Approximately(w.suspensionSpring.spring,row.Spring[a])||
                   !Mathf.Approximately(w.suspensionSpring.damper,row.Damper[a])||
                   !Mathf.Approximately(w.suspensionDistance,row.Travel[a])||
                   !Mathf.Approximately(w.radius,tune18.Radius[a]))
                    throw new InvalidOperationException($"Wheel {i} mismatch on {parts.Label}");
            }
            return chassis;
        }
        public int GarageCheckImpacts=>Side15Impacts;
        public string GarageCheckTelemetry(){
            int contacts=0;
            foreach(var wheel in tires)if(wheel.isGrounded)contacts++;
            return $"key={tune18Key} along={speed:F2} gas={throttle:F2} W={ClubHatchAccelerating} gear={gear} wheel={tires[2].rpm:F0}rpm drive={tires[2].motorTorque:F1} brake={tires[2].brakeTorque:F1} grounded={contacts} hits={Side15Impacts} position={player}";
        }
        public bool GarageCheckGrid=>Side15Host.ClubHost&&Side15Host.ClubHost.ClubRacing&&traffic.Count>0;
        public void GarageEndCheckRace()=>Side15Host.ClubHost.ClubLeave();
    }
}
#endif
