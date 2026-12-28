#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Coop29Pose coop29ProbePose;
        bool coop29VerifyRejoin;
        static readonly int Coop29TestBuild=Coop29Pack(new Car20{engine=2,turbo=1,brakes=1,tires=2,box=1,manual=1,weight=1,height=2,stiff=1});
        void Coop29CheckReplay(){
            if(!coop29VerifyRejoin)return;
            coop29VerifyRejoin=false;
            Coop16Check(Coop29Fixture(7)<0&&Coop29Fixture(1)>=0,"rejoin sees the left car and no claimed loot");
        }
        // The common runner connects, checks transport and exercises leave/rejoin.
        IEnumerator Coop29SeenProbe(bool lead){
            var yard=new Vector2(-3315.07f,7187.65f);
            var wire=new Net16.Net16Writer(16);
            var yardKey=Coop16CarKey(yard);
            wire.I32(yardKey.x);wire.I32(yardKey.y);
            var read=new Net16.Net16Reader().Set(wire.Data,0,wire.Length);
            var received=new Vector2(read.Fixed32(100,Coop16Edge),read.Fixed32(100,Coop16Edge));
            Coop16Check(Coop16CarKey(received)==new Vector2Int(-331507,718765)&&
                Coop16CarKey(received)!=Neighborhood.Street13Key(yard+Vector2.right*.01f),"centimetre car keys survive wire");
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
                Coop29ThingAdd(1,spot+new Vector2(2,0),.012f,.6f,Coop29Paint(1,3),Coop29TestBuild);
            }
            yield return Coop16Until(()=>Coop29Fixture(7)>=0&&Coop29Fixture(1)>=0,12);
            Coop16Check(coop16Waited,"loot and left car replicated");
            int loot=Coop29Fixture(7);
            var pickup=loot>=0?coop29Things[loot]:default;
            if(!coop16ServerOn&&loot>=0){
                player=lastPose=Coop29At(coop29Things[loot])+Vector2.right*(Coop16Me*.55f);
                if(Move10On)Move10Begin();
            }
            yield return Coop16Wait(1);
            yield return Coop16Stage(3);
            int replies=0;
            if(!coop16ServerOn&&loot>=0){
                var t=pickup;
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
                    Coop16Check(upgrades20Taken!=null&&Coop29Pack(upgrades20Taken)==Coop29TestBuild&&
                        !Upgrades20Cars.Contains(upgrades20Taken)&&Mathf.Abs(Upgrades20Lift-.08f)<.001f,
                        "borrowed build fitted without adding a purchase");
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
                Coop16Check(Mathf.Abs(g.takenLift-.08f)<.001f,"driver's raised suspension received");
                Coop16Check(Coop29LookOf(leader,out _),"received driver's look");
            }
            yield return Coop16Stage(6);
            Vector2 loanExit=default;
            if(lead){
                var here=player;float turn=heading;
                bool lent=Lend21(Rally21.Vetta,here,turn);
                yield return Coop16Wait(.6f);
                Coop16Check(lent&&Coop29Fixture(1)<0,"loan does not publish a second claimable car");
                Coop16Check(GiveBack21(here,turn)&&street13Type==1&&street13Paint==3,"return to original street car");
                loanExit=here+WorldData.Direction(turn)*4;
                Coop16Check(Lend21(Rally21.Vetta,loanExit,turn),"take a second loan before dismount");
                Missions13StepOut();
            }
            yield return Coop16Until(()=>Coop29Fixture(1)>=0,12);
            if(lead&&coop16Waited)Coop16Check((Coop29At(coop29Things[Coop29Fixture(1)])-loanExit).sqrMagnitude<1,
                "the original is parked where the driver left the loan");
            if(Coop29Host)Coop16Check(coop29HeldCar[leader]==0&&Coop29Fixture(1)>=0,"loan exit releases the original grant");
            Coop16Check(coop16Waited,"taken car returned to shared parking");
            yield return Coop16Stage(7);
            var peer=coop16Guests[leader];
            string folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            int stage=8;
            yield return Coop16Wait(.6f);
            Vector3 arm=default,leg=default,left=default;
            if(!lead&&!coop16ServerOn){
                var rest=peer.rig;
                Coop16Check(rest!=null,"visible neutral rig");
                if(rest!=null){
                    arm=rest.body.InverseTransformPoint(rest.right.wrist.position);
                    left=rest.body.InverseTransformPoint(rest.left.wrist.position);
                    leg=rest.body.InverseTransformPoint(rest.right.ankle.position);
                }
            }
            yield return Coop16Stage(stage++);
            foreach(int pose in new[]{1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,27,28,Fight30StompPose}){
                if(lead)coop29ProbePose=new Coop29Pose{pose=pose,phase=132,aim=90,lamps=7,
                    held=pose>=5&&pose<=7?2:pose==3?3:pose==4?1:pose==8?4:pose==17?5:pose==19?7:0};
                if(!lead){
                    yield return Coop16Until(()=>peer.pose.pose==pose,8);
                    Coop16Check(coop16Waited&&peer.pose.lamps==7,"pose and lamps "+pose);
                    if(!coop16ServerOn&&peer.rig!=null){
                        var rig=peer.rig;
                        yield return Coop16Wait(.25f);
                        var eye=peer.at+Vector3.up;
                        HoldCamera(eye+new Vector3(2.3f,.2f,2.1f),eye,52);
                        yield return null;
                        if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/seen-"+pose+".png");
                        yield return new WaitForEndOfFrame();
                        ReleaseCamera();
                        float move=Mathf.Max((arm-rig.body.InverseTransformPoint(rig.right.wrist.position)).magnitude,
                            (leg-rig.body.InverseTransformPoint(rig.right.ankle.position)).magnitude);
                        move=Mathf.Max(move,(left-rig.body.InverseTransformPoint(rig.left.wrist.position)).magnitude);
                        Coop16Check(move>.05f,"pose "+pose+" differs from neutral",move.ToString("F3")+" m");
                    }
                }
                yield return Coop16Stage(stage++);
            }
            coop29ProbePose=default;
            if(lead)Coop29Launch(2,new Vector3(player.x,PondY+1,-player.y),new Vector3(9,.48f,1),3);
            if(!lead&&!coop16ServerOn){
                yield return Coop16Until(()=>coop29Flights[leader].shot.what==2,6);
                Coop16Check(coop16Waited,"received the stone flight");
            }
            yield return Coop16Stage(stage++);
            // Put the town bicycle beside the leader, using the same snapshot
            // as a real park. The other seats must see the rider and the return.
            if(Coop29Host){
                var finish=leader==0?player:peer.map;
                Coop29SetMount(Coop29Cycle,-1,finish+Vector2.right*60,0);
                int k=missions13Actors.Length-1;
                var saved=missions13Actors[k];
                missions13Actors[k]=new Missions13Actor{id=k,model="bicycle",here=true,at=finish};
                Bike29Actor=k;
                Missions13Release(k);
                missions13Actors[k]=saved;
                Coop16Check((Coop29At(coop29Mounts[Coop29Cycle])-finish).sqrMagnitude<.01f,"trail release moves shared bicycle to finish");
            }
            yield return Coop16Wait(1);
            yield return Coop16Stage(40);
            if(lead&&Bike29Body)Coop29RequestMount(Coop29Cycle,Bike29At,Bike29Bearing);
            yield return Coop16Until(()=>lead?Bike29Riding:Bike29Peer(peer),10);
            Coop16Check(coop16Waited&&Coop29Pilot(Coop29Cycle)==leader,"bicycle and rider");
            yield return Coop16Stage(41);
            if(lead&&Bike29Riding)Bike29Off(false);
            yield return Coop16Until(()=>Coop29Pilot(Coop29Cycle)<0&&(lead?!Bike29Riding:!Bike29Peer(peer)),10);
            Coop16Check(coop16Waited,"shared bicycle parked");
            yield return Coop16Stage(42);
            if(!coop16ServerOn&&coop16Duo==0){
                var host=coop16Guests[0];
                int old=coop16Client?host.person:traveler;
                yield return Coop16Stage(43);
                if(!coop16Client){
                    int next=(traveler+1)%3;
                    var life=Switch30Lives[next]=Switch30Home(next);
                    life.first=false;life.map=player+Vector2.up*3;
                    Switch30Start(next);
                    yield return Coop16Until(()=>traveler==next&&!Switch30Flying,30);
                }else yield return Coop16Until(()=>host.person!=old&&host.rigPerson==host.person,30);
                Coop16Check(coop16Waited&&coop16On,"host changes character in session");
            }
            yield return Coop16Stage(44);
            yield return Coop29LakeProbe(lead,leader);
            coop29VerifyRejoin=true;
        }
        IEnumerator Coop29LakeProbe(bool lead,int leader){
            if(!coop16ServerOn){
                var lake=data.lake27;
                var berth=lake.Berth;
                var dock=lake.DockAt(berth.at,3)?.Nearest(berth.at)??berth.at+Vector2.right*1.6f;
                Place(dock,berth.heading);walking=true;parked=new Vector2(7433,-12059);
                yield return Coop16Until(()=>town.Lake27Ready&&Lake27Boat.Live!=null&&Lake27Boat.Live.body,60);
                Coop16Check(coop16Waited,"Lake Wyola boat loaded");
                Move10Put(dock,berth.heading);
                yield return Coop16Wait(2);
            }
            yield return Coop16Stage(50);
            if(lead)yield return Lake27Press(Key.F);
            var pilot=coop16Guests[leader];
            yield return Coop16Until(()=>Coop29Pilot(Coop29Boat)==leader&&(lead?lake27Riding:pilot.pose.pose==Lake27BoatPose),10);
            Coop16Check(coop16Waited,"one pilot at the berth");
            if(!lead&&!coop16ServerOn){
                yield return Coop16Wait(.6f);
                yield return Lake27Press(Key.F);
                Coop16Check(coop16Seat==leader,"passenger boards the boat");
            }
            yield return Coop16Stage(51);
            yield return Coop16Wait(1);
            var start=lead?player:pilot.map;
            if(lead){lake27Scripted=true;lake27Gas=1;}
            yield return Coop16Wait(4);
            if(lead){lake27Gas=0;lake27Scripted=false;}
            Coop16Check(((lead?player:pilot.map)-start).sqrMagnitude>1,"boat moved over one metre");
            if(!lead&&!coop16ServerOn){
                var b=Lake27Boat.Live;
                Coop16Check(coop16Seat==leader&&b!=null&&b.body&&
                    (b.body.position-pilot.at).sqrMagnitude<1,"passenger follows the visible hull");
            }
            if(lead){
                int seats=0;
                foreach(var g in coop16Guests)if(g.here&&g.seat==leader){
                    int bit=1<<((g.ride>>4)&3);
                    Coop16Check((seats&bit)==0,"separate boat seat");seats|=bit;
                }
                Coop16Check(seats!=0,"pilot sees passenger");
            }
            yield return Coop16Stage(52);
            yield return Coop16Until(()=>Mathf.Abs(lead?Lake27Speed:pilot.speed)<2,20);
            if(!lead&&!coop16ServerOn){
                yield return Lake27Press(Key.F);
                Coop16Check(!Coop16Riding,"passenger exits");
            }
            yield return Coop16Stage(53);
            if(lead)yield return Lake27Press(Key.F);
            yield return Coop16Until(()=>Coop29Pilot(Coop29Boat)<0,10);
            Coop16Check(coop16Waited,"boat available again");
            yield return Coop16Stage(54);
        }
        int Coop29Fixture(int kind){
            for(int i=0;i<coop29Count;i++)if(coop29Things[i].kind==kind&&(kind!=1||coop29Things[i].build==Coop29TestBuild)&&coop29Things[i].data==(kind==7?913:Coop29Paint(1,3)))return i;
            return -1;
        }
    }
}
#endif
