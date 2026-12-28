using System.Collections;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const double Coop29RewindSeconds=.6;
        const float Coop29BodyMargin=.25f;

#if AMHERST_TESTS
        // The common runner connects, checks transport and exercises leave/rejoin.
        IEnumerator Coop29ShotsProbe(bool lead){
            yield break;
        }
#endif
    }
}
