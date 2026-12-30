#if AMHERST_TESTS
namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool Weight134Keys;
        long Weight134FootCost,Weight134ActionCost,Weight134MotorCost;
        int Weight134FootSamples,Weight134ActionSamples;

        void Weight134Spike(){
            UnityEngine.Debug.Log(Move10F($"weight134 slow step motor={Move10Ms(Weight134MotorCost):F4}ms longest block query={Move10Ms(m10Longest58):F4}ms"));
        }
    }
}
#endif
