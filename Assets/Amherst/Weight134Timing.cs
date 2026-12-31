#if AMHERST_TESTS
namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool Weight134Keys;
        long Weight134FootCost,Weight134ActionCost,Weight134MotorCost;
        int Weight134FootSamples,Weight134ActionSamples;

        long handoff236Build,handoff236Pose;
        void Handoff236Print(long begin){
            UnityEngine.Debug.Log(Move10F($"handoff236 build={Move10Ms(handoff236Build):F2}ms pose={Move10Ms(handoff236Pose):F2}ms begin={Move10Ms(begin):F2}ms frame={UnityEngine.Time.frameCount} traveler={traveler}"));
            handoff236Build=0;
        }
        void Weight134Spike(){
            UnityEngine.Debug.Log(Move10F($"weight134 slow step motor={Move10Ms(Weight134MotorCost):F4}ms longest block query={Move10Ms(m10Longest58):F4}ms"));
        }
    }
}
#endif
