#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Coop29Pose coop29ProbePose;
        // The common runner connects, checks transport and exercises leave/rejoin.
        IEnumerator Coop29SeenProbe(bool lead){
            int leader=(coop16Duo>0||coop16ServerOn?1:0)+(Missions13Value("-coop16Lead")=="guest"?1:0);
            if(!coop16ServerOn){
                Coop16OnRoad(coop16Town,Coop16Me*6);
                Missions13StepOut();
            }
            yield return Coop16Wait(2);
            yield return Coop16Stage(2);
            if(Coop29Host){
                var spot=leader==0?player:coop16Guests[leader].map;
                Coop29ThingAdd(7,spot,0,0,913);
                Coop29ThingAdd(1,spot+new Vector2(2,0),.012f,.6f,Coop29Paint(1,3));
            }
            yield return Coop16Until(()=>Coop29Fixture(7)>=0&&Coop29Fixture(1)>=0,12);
            Coop16Check(coop16Waited,"loot and left car replicated");
            int loot=Coop29Fixture(7);
            if(!coop16ServerOn&&loot>=0){
                player=lastPose=Coop29At(coop29Things[loot])+Vector2.right*(Coop16Me*.55f);
                if(Move10On)Move10Begin();
            }
            yield return Coop16Wait(1);
            yield return Coop16Stage(3);
            int replies=0;
            if(!coop16ServerOn&&loot>=0){
                var t=coop29Things[loot];
                Coop29Ask(Coop29Pickup,7,t.number,Coop29At(t),0,(ok,result)=>{
                    replies++;Coop16Check(!ok||result==913,"pickup contains the host value");
                });
                yield return Coop16Until(()=>replies==1,15);
                Coop16Check(replies==1,"exactly one pickup reply");
            }
            yield return Coop16Stage(4);
            if(Coop29Host){
                int winners=0;
                foreach(var answer in coop29Answers)if(answer.answer&&answer.sub==Coop29Pickup&&answer.yes)winners++;
                Coop16Check(winners==1,"one winner for simultaneous pickup",winners.ToString());
            }
            Coop16Check(Coop29Fixture(7)<0,"pickup removed from world");
            if(lead){
                int index=Coop29Fixture(1);
                if(index>=0){
                    var t=coop29Things[index];var at=Coop29At(t);
                    Coop29Claim(new Street13Find{kind=2},at,t.yaw,1,3);
                    yield return Coop16Until(()=>street13Other,15);
                    Coop16Check(street13Other,"left car entered on grant");
                }
            }
            yield return Coop16Stage(5);
            yield return Coop16Wait(.5f);
            Coop16Check(Coop29Fixture(1)<0,"left car no longer parked");
            if(!lead){
                var g=coop16Guests[leader];
                bool solid=false;
                for(int i=0;i<coop29SolidCount;i++)if(coop29Solids[i].seat==leader&&
                    (coop29Solids[i].map-g.map).sqrMagnitude<1)solid=true;
                Coop16Check((g.flags&F16Other)!=0&&solid,"taken car has a box");
                Coop16Check(Coop29LookOf(leader,out _),"received driver's look");
            }
            yield return Coop16Stage(6);
            if(lead)Missions13StepOut();
            yield return Coop16Until(()=>Coop29Fixture(1)>=0,12);
            Coop16Check(coop16Waited,"taken car returned to shared parking");
            yield return Coop16Stage(7);
            var peer=coop16Guests[leader];
            string folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            int stage=8;
            foreach(int pose in new[]{1,2,3,4,8,9,10,11,12,13,14,15,17,18,19,27,28}){
                if(lead)coop29ProbePose=new Coop29Pose{pose=pose,phase=132,aim=90,lamps=7,
                    held=pose==3?3:pose==4?1:pose==8?4:pose==17?5:pose==19?7:0};
                if(!lead){
                    yield return Coop16Until(()=>peer.pose.pose==pose,8);
                    Coop16Check(coop16Waited&&peer.pose.lamps==7,"pose and lamps "+pose);
                    if(!coop16ServerOn&&peer.rig!=null){
                        var rig=peer.rig;
                        var arm=rig.body.InverseTransformPoint(rig.right.wrist.position);
                        var leg=rig.body.InverseTransformPoint(rig.right.ankle.position);
                        yield return Coop16Wait(.25f);
                        var eye=peer.at+Vector3.up;
                        HoldCamera(eye+new Vector3(2.3f,.2f,2.1f),eye,52);
                        yield return null;
                        if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/seen-"+pose+".png");
                        yield return new WaitForEndOfFrame();
                        ReleaseCamera();
                        float move=Mathf.Max((arm-rig.body.InverseTransformPoint(rig.right.wrist.position)).magnitude,
                            (leg-rig.body.InverseTransformPoint(rig.right.ankle.position)).magnitude);
                        Debug.Log($"AMHERST seen pose {pose} motion {move:F3} m");
                    }
                }
                yield return Coop16Stage(stage++);
            }
            coop29ProbePose=default;
            if(lead)Coop29Launch(2,walker.position+Vector3.up,new Vector3(9,.48f,1),3);
            if(!lead&&!coop16ServerOn){
                yield return Coop16Until(()=>coop29Flights[leader].shot.what==2,6);
                Coop16Check(coop16Waited,"received the stone flight");
            }
            yield return Coop16Stage(30);
        }
        int Coop29Fixture(int kind){
            for(int i=0;i<coop29Count;i++)if(coop29Things[i].kind==kind&&coop29Things[i].data==(kind==7?913:Coop29Paint(1,3)))return i;
            return -1;
        }
    }
}
#endif
