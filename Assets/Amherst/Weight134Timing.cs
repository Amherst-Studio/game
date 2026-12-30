using System.Diagnostics;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
#if AMHERST_TESTS
        internal long Weight134At,Weight134Sections;
        internal int Weight134Section;
        int Weight134Stage;
#endif
        [Conditional("AMHERST_TESTS")]
        internal void Weight134Start(long at){
#if AMHERST_TESTS
            Weight134At=at;
            Weight134Stage=1;
#endif
        }

        [Conditional("AMHERST_TESTS")]
        internal void Weight134Split(int next){
#if AMHERST_TESTS
            if(Weight134At==0)return;
            long now=Stopwatch.GetTimestamp();
            long duration=now-Weight134At;
            if(duration>Weight134Sections){
                Weight134Sections=duration;
                Weight134Section=Weight134Stage;
            }
            Weight134Stage=next;
            Weight134At=next==0?0:now;
#endif
        }
    }

#if AMHERST_TESTS
    public sealed partial class Homecoming
    {
        bool Weight134Keys;
        long Weight134FootCost,Weight134ActionCost,Weight134MotorCost;
        int Weight134FootSamples,Weight134ActionSamples;

        void Weight134Spike(){
            var section=town.Weight134Section switch{
                1=>"lot/campus",2=>"barriers",3=>"tile/bridge",4=>"footprints",_=>"none"
            };
            UnityEngine.Debug.Log(Move10F($"weight134 slow step motor={Move10Ms(Weight134MotorCost):F4}ms longest block section={section} {Move10Ms(town.Weight134Sections):F4}ms"));
        }
    }
#endif
}
