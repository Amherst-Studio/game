using UnityEngine;

// Factions28: the yards, their things and bikes.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        void Factions28YardStart(){}                                           // during loading: props, van, bikes
        void Factions28YardReset(){}                                           // any teleport
        void Factions28YardDispose(){}                                         // free what Start made
        void Factions28YardLate(float dt){}                                    // props, van, bikes, bats and pistols in hands
        // Puts lasting shapes into 'to' from n on and returns the new count. Asked at every walking step: no garbage.
        // Leave a few places free at the end of 'to': the player's car follows in Move10Gather.
        // Solid8Cars copies source, walk, circle, c, axis, hx, hz, r, y0 and y1 for the car colliders.
        int Factions28Shapes(Vector2 p,float reach,Solid8Shape[] to,int n)=>n;
        bool Factions28Bars(Vector2 to,int yard)=>false;                       // solid for a member. Works without loaded streets
    }
}
