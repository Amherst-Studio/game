using UnityEngine;

namespace Amherst
{
    // The three newer dealer cars, on the same shared handling as the rest.
    internal static class DealerWheelDrive
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){
            VehicleHandling.Register(Cars18.Juniper124);
            VehicleHandling.Register(Cars18.Granite124);
            VehicleHandling.Register(Cars18.Orchard124);
        }
    }
}
