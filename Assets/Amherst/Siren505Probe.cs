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

        IEnumerator SirenDispatchProbe505(){
            sirenPassed505=false;
            double end=Time.realtimeSinceStartupAsDouble+180;
            while(!ready&&Time.realtimeSinceStartupAsDouble<end)yield return null;
            if(!ready||!Living||!folkReady||!Rag10On||!Guns27Live||coop16On||!Valley.Has("-detail")){
                Debug.LogError("PROBE FAIL siren505Dispatch needs solo -amherstTest -detail");yield break;
            }
            float saved=Time.captureDeltaTime;
            bool solid=SolidWorldLive,parkedBefore=crash8NoParked;
            try{
                // Rag10Launch needs Unity's fixed steps while the probe waits for contact.
                testing=mute=rag10Calm=crash8NoParked=SolidWorldLive=true;
                crash8Scripted=false;
                page=0;Time.captureDeltaTime=1/30f;StreetSetStars(0);
                // Van Meter Drive meets Frost Lane at a T. Keep the approach behind the camera.
                var road=data.roads[449];var corner=road.points[0];int node=NodeAt(corner);
                crash8Along=(road.points[1]-corner).normalized;crash8Side=Right22(crash8Along);
                crash8Origin=corner+crash8Along*60;
                if(node<0||roadNodes[node].legs<3||data.roads[691].points[6]!=corner){
                    Debug.LogError("PROBE FAIL siren505Dispatch junction");yield break;
                }
                // Hold traffic through the impact so the pending call is observable between ticks.
                frozenTraffic=true;
                Crash8Start(-6,0,0,0);
                EmptyRoad22();
                yield return Rag10Quiet();
                yield return Settle(20);
                var call=sirenCalls505[0];
                if(call.uid!=0||call.expires>Valley.Time||traffic.Count!=0){
                    Debug.LogError("PROBE FAIL siren505Dispatch dirty start");yield break;
                }
                var victim=Rag10Person(0,0,WorldData.Heading(-crash8Along),0,true);
                int person=victim.id;
                victim.wear&=~Child22;
                for(int k=0;k<4;k++)yield return null;
                Rag10Launch(11.7f);
                for(int k=0;k<90&&victim.rag==null;k++)yield return null;
                if(victim.id==person)victim.pinned=false;
                if(victim.rag==null||victim.id!=person||victim.guns27HurtId!=person||victim.guns27Hurt<=0||
                    Guns27Dead(victim)||call.uid!=0||call.expires<=Valley.Time||(call.scene-crash8Origin).sqrMagnitude>4){
                    Debug.LogError($"PROBE FAIL siren505Dispatch impact damage={victim.guns27Hurt} uid={call.uid} expires={call.expires} hit={victim.rag!=null} speed={speed:F2} gap={(victim.map-player).magnitude:F2}");
                    yield break;
                }
                Debug.Log($"PROBE STEP siren505Dispatch injured={person} damage={victim.guns27Hurt:F1} pending uid={call.uid}");
                ProbeMove(Crash8At(25,0),WorldData.Heading(crash8Along));Pose(1);SolidShell();
                for(int k=0;k<6;k++)yield return null;
                frozenTraffic=false;
                for(int k=0;k<1200&&call.uid==0&&Valley.Time<call.expires;k++)yield return null;
                int uid=call.uid;
                var unit=ById22(uid);
                if(uid==0||unit==null||unit.manners22.call505!=call||unit.road.id!=691||unit.to!=6||
                    unit.step!=1||!Unit505(unit,Job22.Ambulance,Service505.Responding,false)){
                    Debug.LogError($"PROBE FAIL siren505Dispatch spawn uid={uid} road={unit?.road.id} attempts={call.attempt}");
                    yield break;
                }
                float deadline=call.expires;
                Debug.Log($"PROBE STEP siren505Dispatch assigned={uid} from={unit.road.id} distance={(unit.lane-call.scene).magnitude:F1}");
                bool turning=false,turned=false,arrived=false,crew=false;
                for(int k=0;k<6000&&Valley.Time<deadline&&Valley.Time<call.expires&&call.uid==uid&&ById22(uid)==unit;k++){
                    turning|=unit.curving&&unit.planNode==node&&unit.turnKind!=0&&unit.exit==road;
                    turned|=turning&&!unit.curving&&unit.road==road&&unit.step==1&&Vector2.Dot(unit.forward,crash8Along)>.95f;
                    if(turned&&unit.manners22.move==Move22.Dwell&&unit.speed<.04f&&(unit.lane-call.scene).sqrMagnitude<21*21)
                        arrived=true;
                    if(arrived&&Unit505(unit,Job22.Ambulance,Service505.Scene,true)){
                        var v=SirenVisit505(Job22.Ambulance);
                        if(v.uid==uid&&v.rescue505&&v.atStep&&!v.boarding&&(uint)v.slot<folks.Length){
                            var worker=folks[v.slot];
                            crew=worker.alive&&worker.id==v.person&&worker.act==Doing.Bus&&
                                Vector2.Dot(worker.map-v.door,v.right)>.25f;
                            if(crew)break;
                        }
                    }
                    yield return null;
                }
                sirenPassed505=turned&&arrived&&crew;
                Debug.Log($"PROBE {(sirenPassed505?"PASS":"FAIL")} siren505Dispatch uid={uid} turn={turned} arrived={arrived} crew={crew} remaining={deadline-Valley.Time:F2} road={unit.road.id} move={unit.manners22.move}");
            }finally{
                frozenTraffic=crash8Scripted=rag10Calm=false;crash8NoParked=parkedBefore;SolidWorldLive=solid;
                Time.captureDeltaTime=saved;ParkPhysics();ProbeQuiet();FolkClear();
            }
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
                bool pending=call.uid==0&&call.expires>Valley.Time;
                // This fixture isolates treatment. Dispatch is covered by -siren505Dispatch.
                call.uid=medic.uid;medic.manners22.call505=call;
                Debug.Log($"PROBE STEP siren505 call={pending} ambulance={medic.uid}");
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
                sirenPassed505=order&&geometry&&red&&merged&&pending&&out505&&care&&treated&&left;
                Debug.Log($"PROBE {(sirenPassed505?"PASS":"FAIL")} siren505 geometry={geometry} order={order} red={red} shift={shift:F2} merged={merged} call={pending} out={out505} care={care} left={left} treated={treated}");
            }finally{
                if(patientSlot>=0&&folks[patientSlot].alive&&folks[patientSlot].id==patientId)FolkRemove(patientSlot);
                Time.captureDeltaTime=saved;crash8Scripted=false;ProbeQuiet();
            }
        }
    }
}
#endif
