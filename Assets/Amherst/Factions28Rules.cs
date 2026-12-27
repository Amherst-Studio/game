using UnityEngine;

// Factions28: the rules. Pure code, no Unity objects, so it can be tested alone.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        void Factions28Rules(float dt){}                                       // 10 times per second
        void Factions28Provoke(int yard,int who,bool attack,byte reason){}     // the only way in from outside
        void Factions28FightOver(int yard,int who,bool playerDown){}
        void Factions28Knocked(int member,int who,bool killed){}               // grudge and blood
        bool Factions28Road(Vector2 p,int yard)=>false;
        bool Factions28Inside(Vector2 p,int yard,float margin)=>false;
    }
}
