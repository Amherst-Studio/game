using UnityEngine;

namespace Amherst
{
    internal static class PerformanceWheelDrive
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){
            VehicleHandling.Register(VehicleHandling.Coupe);
            VehicleHandling.Register(VehicleHandling.Roadster);
            VehicleHandling.Register(Cars18.Muscle);
        }
    }
}
