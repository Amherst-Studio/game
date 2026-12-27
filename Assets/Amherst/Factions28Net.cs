using Amherst.Net16;

// Factions28: playing together.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        void Factions28Players(){}                                             // fills factions28Who
        void Factions28Send(){}                                                // every 50 ms, host and guest
        void Factions28Hear(int kind,int from,Net16Reader r){}
        void Factions28Left(int who){}
        void Factions28Ask(byte what){}                                        // 0 greet, 1 insult, 2 pay. On the host too
    }
}
