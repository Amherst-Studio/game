using UnityEngine;

// Factions28: daily life.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        void Factions28Routine(float dt){}
        Vector2 Factions28Walk(Faction28Member m,Vector2 goal,float speed,float dt)=>m.map;   // the only mover
        // Host. Picks the line, calls Factions28Spoken here and Factions28SendSay for the guests.
        void Factions28Say(int member,string situation){}
        // The text of line number 'line' of a yard and situation, as sent. P1 numbers both, the same on every machine.
        // null: no such line.
        string Factions28Line(int yard,byte situation,byte line)=>null;
    }
}
