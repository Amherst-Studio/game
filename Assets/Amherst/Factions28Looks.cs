using UnityEngine;

// Factions28: clothes. Until they are made, members wear what anybody wears.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        void Factions28LooksStart(){}                                          // during loading: make the outfits here
        void Factions28LooksReset(){}                                          // any teleport
        void Factions28LooksDispose(){}                                        // free what Start made
        Material[] Factions28Set(Folk f)=>folkLooks.materials[f.rig*FolkLooks.PerRig+f.look];
        int Factions28LookKey(Folk f)=>f.rig*FolkLooks.PerRig+f.look;          // for folkPoolLook. Own clothes: 1000+member
    }
}
