using UnityEngine;

namespace Amherst
{
    // Body ids are Tune18 keys, independent of the fallback render models.
    internal static class RallyWheelDrive
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){
            VehicleHandling.Register(Rally21.Pippin);
            VehicleHandling.Register(Rally21.Vetta);
            VehicleHandling.Register(Rally21.Quabbin);
        }
    }
}
