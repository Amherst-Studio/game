using UnityEngine;

// Factions28: daily life.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        void Factions28Routine(float dt){}
        Vector2 Factions28Walk(Faction28Member m,Vector2 goal,float speed,float dt)=>m.map;   // the only mover
        void Factions28Say(int member,string situation){}                      // host. Co-op sends it on
    }
}
