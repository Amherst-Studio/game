using UnityEngine;

namespace Amherst
{
    // Tune18 keeps each passenger body's geometry and front-wheel-drive table.
    internal static class PassengerWheelDrive
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){
            VehicleHandling.Register(Cars18.Sedan);
            VehicleHandling.Register(Cars18.Sedan2);
            VehicleHandling.Register(Cars18.WhiteSedan);
            VehicleHandling.Register(Cars18.Wagon);
        }
    }
}
