using UnityEngine;

// The lot of the first heist: ground, lines, machine, arm, coins and sounds. Nothing is made yet.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        void Heist29LotStart(){}
        void Heist29LotDispose(){}
        // Every machine with a screen.
        void Heist29LotLate(float dt){}
        // "paybox", "arm". Null: not ours.
        Missions13Body Heist29Thing(string model)=>null;
        // True: cannot be struck now (the arm while it stands open).
        bool Heist29Passes(Missions13Actor a)=>false;
    }

    public sealed partial class Neighborhood
    {
        // Post, sign, chair and table stop the walker and the car.
        internal void Heist29Poles(Solid8World w,Vector2Int key,Solid8World.CellShapes into){}
    }
}
