using UnityEngine;

namespace Amherst
{
    // Utility cars keep their Tune18 geometry, loads and axle torque shares.
    internal static class UtilityWheelDrive
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){
            VehicleHandling.Register(Cars18.Pickup);
            VehicleHandling.Register(Cars18.Suv);
            VehicleHandling.Register(Cars18.Van);
        }
    }
}
