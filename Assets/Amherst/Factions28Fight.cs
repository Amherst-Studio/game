using UnityEngine;

// Factions28: the fight.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        void Factions28FightStart(){}                                          // during loading
        void Factions28FightReset(){}                                          // any teleport
        void Factions28FightDispose(){}
        void Factions28FightTick(float dt){}                                   // yards with a hostile player
        bool Factions28Blow(int slot,Faction28Hit how,Vector2 dir)=>false;     // own fist, bat, knife. true: handled
        bool Factions28Miss(Vector2 dir)=>false;                               // nobody in reach: a bike, or a near miss
        void Factions28Shot(Vector3 from,Vector3 dir,float distance){}         // own shot, before it lands
        bool Factions28Bullet(int slot,bool head,Vector3 dir)=>false;          // true: handled
        void Factions28Car(int slot,Rigidbody car,float speedIn){}             // before the fall
        bool Factions28Bump(int slot,Rigidbody car,Vector3 way,float speedIn)=>false;   // true: handled
        void Factions28Nudged(Rigidbody other){}                               // another body touched the own car
        void Factions28Struck(int member,Faction28Hit how,int who,Vector2 dir,float speed,bool fault){}   // host, the one place
    }
}
