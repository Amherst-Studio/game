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

        int SirenPatientFixture505(Neighbor medic){
            if(!folkReady||medic.manners22.call505==null)return -1;
            var v=SirenDoor505(medic);
            if(!SirenLanding505(ref v,medic.Facing))return -1;
            int slot=StreetNewAt(v.walk,WorldData.Heading(-medic.Facing));
            if(slot<0)return -1;
            var p=folks[slot];
            p.hurt=true;p.speed=.78f;p.gawk=1.2f;p.gawkAt=medic.lane;
            p.guns27HurtId=p.id;p.guns27Hurt=Guns27Body;
            return slot;
        }

        IEnumerator SirenProbe505(){
            sirenPassed505=false;
            double end=Time.realtimeSinceStartupAsDouble+180;
            while(!ready&&Time.realtimeSinceStartupAsDouble<end)yield return null;
            if(!ready||!Living||coop16On||!Valley.Has("-detail")){
                Debug.LogError("PROBE FAIL siren505 needs solo -amherstTest -detail");yield break;
            }
            int patientSlot=-1,patientId=0;
            float saved=Time.captureDeltaTime;
            try{
                page=0;mute=true;walking=false;crash8Scripted=true;StreetSetStars(0);
                Time.captureDeltaTime=1/30f;
                bool red=SirenRed505();
                Debug.Log($"PROBE STEP siren505 red={red}");
                var road=data.roads[2036];var a=road.points[1];var f=(road.points[2]-a).normalized;
                bool geometry=Behind505(a,f,a-f*20,f)&&!Behind505(a,f,a+f*20,f)&&!Behind505(a,f,a-f*20,-f)&&
                    SirenHeading505(f,-f,0)==f&&Vector2.Angle(f,SirenHeading505(f,Right22(f),.1f))<1.6f&&
                    SirenJunction505(6)<SirenJunction505(60)&&SirenGap505(4,1.6f,2)&&!SirenGap505(2,1,2);
                Debug.Log($"PROBE STEP siren505 geometry={geometry}");
                Place(a+f*92-Right22(f)*19,WorldData.Heading(f));
                yield return Settle(35);
                EmptyRoad22();
                var lead=Fixture22(road,2,78,Job22.Car,6);
                var unit=Fixture22(road,2,42,Job22.Fire,10);
                if(lead==null||unit==null){Debug.LogError("PROBE FAIL siren505 road fixture");yield break;}
                // Spawn needs 28 m of clearance. A returning car holds the queue inside 30 m.
                var front=Fixture22(road,2,107,Job22.Car,6);
                if(front==null){Debug.LogError("PROBE FAIL siren505 merge fixture");yield break;}
                float gap=Vector2.Dot(front.lane-lead.lane,lead.forward);
                front.manners22.move=Move22.Return;
                bool waits=!MergeFirst505(lead),first=MergeFirst505(front);
                front.manners22.move=Move22.Lane;
                bool released=MergeFirst505(lead);
                bool order=waits&&first&&released;
                Debug.Log($"PROBE STEP siren505 order={order} gap={gap:F2} waits={waits} first={first} released={released}");
                traffic.Remove(front);
                float shift=0;
                bool passed=false,early=false;
                for(int k=0;k<540;k++){
                    yield return null;
                    if(shift<=.4f&&lead.manners22.shift>.4f)Debug.Log($"PROBE STEP siren505 pulled over frame={k}");
                    shift=Mathf.Max(shift,lead.manners22.shift);
                    if(!passed&&Vector2.Dot(unit.lane-lead.lane,f)>7){
                        passed=true;Debug.Log($"PROBE STEP siren505 passed frame={k}");
                    }
                    if(!passed&&lead.manners22.move==Move22.Merge)early=true;
                }
                bool merged=passed&&!early&&shift>.4f&&lead.manners22.shift<.05f&&lead.speed>1;
                Debug.Log($"PROBE STEP siren505 merged={merged} passed={passed} early={early} shift={shift:F2} final={lead.manners22.shift:F2} speed={lead.speed:F2}");
                EmptyRoad22();
                var medic=Fixture22(road,2,44,Job22.Ambulance,8);
                if(medic==null){Debug.LogError("PROBE FAIL siren505 medic fixture");yield break;}
                SirenCall505(a+f*115,false);
                var call=sirenCalls505[0];
                bool dispatched=call.expires>Valley.Time;
                call.uid=medic.uid;medic.manners22.call505=call;
                Debug.Log($"PROBE STEP siren505 call={dispatched} ambulance={medic.uid}");
                bool stopped=false,out505=false,care=false,treated=false,returning=false,left=false;
                for(int k=0;k<1050&&!left;k++){
                    yield return null;
                    if(!stopped&&medic.manners22.move==Move22.Dwell&&medic.speed<.04f){
                        stopped=true;
                        patientSlot=SirenPatientFixture505(medic);
                        if(patientSlot>=0)patientId=folks[patientSlot].id;
                        Debug.Log($"PROBE STEP siren505 stopped frame={k} patient={patientId} slot={patientSlot}");
                    }
                    var visit=SirenVisit505(Job22.Ambulance);
                    if(!out505&&DriverOut23(medic)&&medic.speed==0&&!medic.manners22.Siren505){
                        out505=true;
                        Debug.Log($"PROBE STEP siren505 out frame={k} worker={visit.person} target={visit.patientId505}");
                    }
                    if(visit.uid==medic.uid&&visit.rescue505){
                        if(!care&&visit.tending505&&patientId!=0&&visit.patientId505==patientId){
                            care=true;Debug.Log($"PROBE STEP siren505 care frame={k} patient={patientId}");
                        }
                        if(!returning&&visit.boarding){
                            returning=true;
                            var p=patientSlot>=0?folks[patientSlot]:null;
                            treated=care&&p!=null&&p.alive&&p.id==patientId&&!p.hurt&&p.guns27HurtId==patientId&&p.guns27Hurt<Guns27Body;
                            Debug.Log($"PROBE STEP siren505 treated={treated} frame={k} seconds={visit.tended505:F2} damage={p?.guns27Hurt}");
                        }
                    }
                    left=call.uid==0&&medic.speed>1&&!medic.manners22.Priority&&!DriverOut23(medic);
                }
                Debug.Log($"PROBE STEP siren505 left={left} move={medic.manners22.move} dwell={medic.manners22.dwell:F2} speed={medic.speed:F2}");
                sirenPassed505=order&&geometry&&red&&merged&&dispatched&&out505&&care&&treated&&left;
                Debug.Log($"PROBE {(sirenPassed505?"PASS":"FAIL")} siren505 geometry={geometry} order={order} red={red} shift={shift:F2} merged={merged} call={dispatched} out={out505} care={care} left={left} treated={treated}");
            }finally{
                if(patientSlot>=0&&folks[patientSlot].alive&&folks[patientSlot].id==patientId)FolkRemove(patientSlot);
                Time.captureDeltaTime=saved;crash8Scripted=false;ProbeQuiet();
            }
        }
    }
}
#endif
