#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool sirenPassed505;

        bool SirenRed505(){
            ProbeQuiet();
            var b=Stripe440(557,6,1);
            if(b==null||b.kind!=3)return false;
            ProbeMove(b.point+Right22(b.forward)*45,0);Pose(1);SolidShell();
            var lead=Approach440(b,6,1,557,1,14,6);
            var unit=Approach440(b,6,1,557,1,43,8);
            if(lead==null||unit==null)return false;
            unit.type=Cars18.Ambulance;unit.manners22.job=Job22.Ambulance;
            town.TickRoads(Mathf.Repeat(22-town.RoadTime-b.group*4.71f+b.phase*19,38));
            bool heard=false;
            for(int i=0;i<140;i++){
                trafficClock+=.05f;town.TickRoads(.05f);StepCars440(.05f);
                heard|=lead.manners22.heard505==unit.uid;
                if(b.Gap440(lead.lane,lead.Facing,Nose440(lead),BodyWidth(lead)*.5f)<0)return false;
            }
            return heard&&lead.speed<.1f&&lead.driver.held440;
        }

        IEnumerator SirenProbe505(){
            sirenPassed505=false;
            double end=Time.realtimeSinceStartupAsDouble+180;
            while(!ready&&Time.realtimeSinceStartupAsDouble<end)yield return null;
            if(!ready||!Living||coop16On||!Valley.Has("-detail")){
                Debug.LogError("PROBE FAIL siren505 needs solo -amherstTest -detail");yield break;
            }
            float saved=Time.captureDeltaTime;
            try{
                page=0;mute=true;walking=false;crash8Scripted=true;StreetSetStars(0);
                Time.captureDeltaTime=1/30f;
                bool red=SirenRed505();
                var road=data.roads[2036];var a=road.points[1];var f=(road.points[2]-a).normalized;
                bool geometry=Behind505(a,f,a-f*20,f)&&!Behind505(a,f,a+f*20,f)&&!Behind505(a,f,a-f*20,-f)&&
                    SirenHeading505(f,-f,0)==f&&Vector2.Angle(f,SirenHeading505(f,Right22(f),.1f))<1.6f&&
                    SirenJunction505(6)<SirenJunction505(60)&&SirenGap505(4,1.6f,2)&&!SirenGap505(2,1,2);
                Place(a+f*92-Right22(f)*19,WorldData.Heading(f));
                yield return Settle(35);
                EmptyRoad22();
                var lead=Fixture22(road,2,78,Job22.Car,6);
                var unit=Fixture22(road,2,42,Job22.Fire,10);
                if(lead==null||unit==null){Debug.LogError("PROBE FAIL siren505 road fixture");yield break;}
                // A second driver waits through the leader's return even with a clear road behind.
                var tail=Fixture22(road,2,110,Job22.Car,6);
                if(tail==null){Debug.LogError("PROBE FAIL siren505 merge fixture");yield break;}
                tail.manners22.move=Move22.Return;
                bool order=!MergeFirst505(lead)&&MergeFirst505(tail);
                traffic.Remove(tail);
                float shift=0;
                bool passed=false,early=false;
                for(int k=0;k<540;k++){
                    yield return null;
                    shift=Mathf.Max(shift,lead.manners22.shift);
                    passed|=Vector2.Dot(unit.lane-lead.lane,f)>7;
                    if(!passed&&lead.manners22.move==Move22.Merge)early=true;
                }
                bool merged=passed&&!early&&shift>.4f&&lead.manners22.shift<.05f&&lead.speed>1;
                EmptyRoad22();
                var medic=Fixture22(road,2,44,Job22.Ambulance,8);
                if(medic==null){Debug.LogError("PROBE FAIL siren505 medic fixture");yield break;}
                SirenCall505(a+f*115,false);
                var call=sirenCalls505[0];
                bool dispatched=call.expires>Valley.Time;
                call.uid=medic.uid;medic.manners22.call505=call;
                bool out505=false,care=false,left=false;
                for(int k=0;k<1050&&!left;k++){
                    yield return null;
                    out505|=DriverOut23(medic)&&medic.speed==0&&!medic.manners22.Siren505;
                    care|=mannersVisits22[mannersVisits22.Length-1].tending505;
                    left=call.uid==0&&medic.speed>1&&!medic.manners22.Priority&&!DriverOut23(medic);
                }
                sirenPassed505=order&&geometry&&red&&merged&&dispatched&&out505&&care&&left;
                Debug.Log($"PROBE {(sirenPassed505?"PASS":"FAIL")} siren505 geometry={geometry} order={order} red={red} shift={shift:F2} merged={merged} call={dispatched} out={out505} care={care} left={left}");
            }finally{
                Time.captureDeltaTime=saved;crash8Scripted=false;ProbeQuiet();
            }
        }
    }
}
#endif
