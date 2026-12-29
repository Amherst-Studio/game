using UnityEngine;

namespace Amherst
{
    // The Club uses its own Tune18 geometry, gear ratios and front axle.
    internal static class ClubWheelDrive
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()=>VehicleHandling.Register(Cars18.Hatchback);
    }
}
