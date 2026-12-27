using UnityEngine;

// Factions28: the warning page, spoken lines and prompts.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        void Factions28HudStart(){}                                            // during loading: the page
        void Factions28HudReset(){}                                            // any teleport
        void Factions28HudDispose(){}
        void Factions28HudLate(float dt){}
        internal bool Factions28Bubble(out Vector3 head,out string line,out float alpha){head=default;line=null;alpha=0;return false;}
        void Factions28Spoken(int member,string line){}                        // on every machine that hears it
        bool Factions28Offers=>false;                                          // GREET, INSULT or PAY is on the screen
    }
}
