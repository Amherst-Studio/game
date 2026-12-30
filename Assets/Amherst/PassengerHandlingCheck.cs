#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Run after the town has loaded in Play mode. Exercise the shared fitter
        // synchronously, without driving, changing the garage or saving progress.
        [MenuItem("Amherst/Checks/Passenger handling")]
        public static void PassengerHandlingCheck(){
            var game=FindAnyObjectByType<Homecoming>();
            if(!Application.isPlaying||!game||game.town==null||game.chassis==null)
                throw new InvalidOperationException("Load the town in Play mode before checking passenger handling.");
            game.PassengerCheckHandling();
            Debug.Log("PASSENGERCHECK passed: ids, geometry, FWD torque, profiles, car changes and stock tables");
        }

        static void PassengerRequire(bool valid,string message){
            if(!valid)throw new InvalidOperationException("PASSENGERCHECK "+message);
        }

        void PassengerCheckHandling(){
            int[] keys={Cars18.Sedan,Cars18.Sedan2,Cars18.WhiteSedan,Cars18.Wagon};
            int[] ids={0,9,12,1};
            VehicleTable[] stock={VehicleTables.Sedan,VehicleTables.Sedan,VehicleTables.Sedan3,VehicleTables.Wagon};
            float[] torque={529.124f,529.124f,527.826f,668.265f};
            var drives=stock.Select(row=>(float[])row.Drive.Clone()).ToArray();
            var mounts=stock.Select(row=>(Vec[])row.Sockets.Clone()).ToArray();
            var oldRow=tune18;
            int oldKey=tune18Key,oldVehicleKey=vehicleKey;
            bool oldNative=vehicleNative,oldReady=drive10Ready;
            var oldProfile=HandlingProfile;
            var oldSettings=settingsForVehicle;
            float oldSlide=vehicleSlide;
            var oldPrevious=vehiclePreviousCollision;
            var oldCollision=chassis.collisionDetectionMode;
            try {
                // Include a return to the first passenger after another model.
                // Force only the initial refit; subsequent changes use VehicleFit's key check.
                vehicleKey=int.MinValue;
                for(int n=0;n<=keys.Length;n++){
                    int i=n%keys.Length,key=keys[i];
                    PassengerRequire(key==ids[i],"model id "+key);
                    PassengerRequire(VehicleHandling.TryGet(key,out var initial)&&initial==VehicleHandling.Profile.Arcade,
                        "Arcade registration "+key);
                    var row=Tune18Row(key);
                    var fittedBefore=(Vec[])row.Sockets.Clone();
                    var axle=town.Axles18(key);
                    PassengerRequire(tune18Kind[key]==stock[i],"stock table "+key);
                    PassengerRequire(Mathf.Approximately(row.Torque,torque[i])&&
                        Mathf.Approximately(row.ReverseTorque,stock[i].ReverseTorque)&&
                        row.Drive[0]==2&&row.Drive[1]==0,"front axle torque/bias "+key);
                    for(int w=0;w<4;w++){
                        var hub=row.Sockets[w];
                        PassengerRequire(Mathf.Approximately(hub.X,(w%2==0?1:-1)*axle.y)&&
                            Mathf.Approximately(hub.Y,axle.x)&&Mathf.Approximately(hub.Z,w<2?axle.z:axle.w)&&
                            Mathf.Approximately(row.Radius[w>>1],axle.x),"body wheel geometry "+key+"/"+w);
                    }
                    float share=Mathf.InverseLerp(stock[i].Sockets[2].Z,stock[i].Sockets[0].Z,stock[i].Com.Z);
                    PassengerRequire(Mathf.Approximately(row.Com.Z,Mathf.Lerp(axle.w,axle.z,share)),"weight bias "+key);
                    tune18Key=key;tune18=row;
                    VehicleFit();
                    PassengerRequire(UsingNativeWheels&&HandlingProfile==VehicleHandling.Profile.Arcade,"car change "+key);
                    var handling=new VehicleHandling();
                    foreach(VehicleHandling.Profile profile in Enum.GetValues(typeof(VehicleHandling.Profile))){
                        handling.profile=profile;
                        // Distinct edits prove ApplyHandling reads each profile's live settings.
                        var edit=handling.tunes[(int)profile];
                        edit.grip=41+(int)profile;handling.tunes[(int)profile]=edit;
                        ApplyHandling(handling);
                        PassengerRequire(HandlingProfile==profile&&
                            JsonUtility.ToJson(settingsForVehicle)==JsonUtility.ToJson(edit),"live profile "+key+"/"+profile);
                        VehicleFit();
                        PassengerRequire(HandlingProfile==profile&&settingsForVehicle.grip==edit.grip,"profile survives refit "+key);
                    }
                    PassengerRequire(row.Sockets.SequenceEqual(fittedBefore),"cached Tune18 row changed "+key);
                }
            } finally {
                tune18=oldRow;tune18Key=oldKey;vehicleKey=oldVehicleKey;
                vehicleNative=oldNative;drive10Ready=oldReady;
                HandlingProfile=oldProfile;settingsForVehicle=oldSettings;vehicleSlide=oldSlide;
                chassis.collisionDetectionMode=oldCollision;vehiclePreviousCollision=oldPrevious;
            }
            for(int i=0;i<stock.Length;i++)
                PassengerRequire(stock[i].Drive.SequenceEqual(drives[i])&&stock[i].Sockets.SequenceEqual(mounts[i]),"stock table changed "+keys[i]);
        }
    }
}
#endif
