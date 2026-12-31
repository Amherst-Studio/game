using System.Diagnostics;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
#if AMHERST_TESTS
        internal long Move277At,Move277Sections;
        internal int Move277Section;
        int Move277Stage;
#endif
        [Conditional("AMHERST_TESTS")]
        internal void Move277Start(long at){
#if AMHERST_TESTS
            Move277At=at;
            Move277Stage=1;
#endif
        }

        [Conditional("AMHERST_TESTS")]
        internal void Move277Split(int next){
#if AMHERST_TESTS
            if(Move277At==0)return;
            long now=Stopwatch.GetTimestamp();
            long duration=now-Move277At;
            if(duration>Move277Sections){
                Move277Sections=duration;
                Move277Section=Move277Stage;
            }
            Move277Stage=next;
            Move277At=next==0?0:now;
#endif
        }
    }

#if AMHERST_TESTS
    public sealed partial class Homecoming
    {
        bool Move277Keys;
        long Move277PeopleCost;
        int Move277PeopleSteps;
        long Move277FootCost,Move277ActionCost,Move277MotorCost;
        int Move277FootSamples,Move277ActionSamples;

        void Move277Spike(){
            var section=town.Move277Section switch{
                1=>"lot/campus",2=>"barriers",3=>"tile/bridge",4=>"footprints",_=>"none"
            };
            UnityEngine.Debug.Log(Move10F($"anim277 slow step index={m10CostCount} part={door149Current.part} cost={Move10Ms(door149Current.ticks):F4}ms motor={Move10Ms(Move277MotorCost):F4}ms longest block section={section} {Move10Ms(town.Move277Sections):F4}ms"));
        }
    }
#endif
}
