using UnityEngine;

namespace Amherst
{
    internal static class ServiceWheelDrive
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){
            VehicleHandling.Register(Cars18.Taxi);
            VehicleHandling.Register(Cars18.Police);
            VehicleHandling.Register(Cars18.Ambulance);
            // Tune18 shares the Ambulance drivetrain but fits the truck's own axles.
            VehicleHandling.Register(Cars18.BoxTruck);
        }
    }
}
