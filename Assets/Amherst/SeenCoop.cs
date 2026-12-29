#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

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
                // Not under the leader's own feet: money walked over is picked up at once, before the others have seen it.
                Coop29ThingAdd(7,spot+new Vector2(0,3),0,0,913);
                Coop29ThingAdd(1,spot+new Vector2(5,0),.012f,.6f,Coop29Paint(1,3),Coop29TestBuild);
            }
            yield return Coop16Until(()=>Coop29Fixture(7)>=0&&Coop29Fixture(1)>=0,12);
            string seen29="";for(int i=0;i<coop29Count;i++)seen29+=$"[{coop29Things[i].kind}:{coop29Things[i].data}]";
            Coop16Check(coop16Waited,"loot and left car replicated",$"loot={Coop29Fixture(7)} car={Coop29Fixture(1)} things={coop29Count} {seen29}");
            int loot=Coop29Fixture(7);
            var pickup=loot>=0?coop29Things[loot]:default;
            if(!coop16ServerOn&&loot>=0){
                // Within the host's 5 m for a pickup, outside the 1.3 m at which walking over it takes it by itself.
                player=lastPose=Coop29At(coop29Things[loot])+Vector2.right*(2+Coop16Me*.55f);
                if(Move10On)Move10Begin();
            }
            yield return Coop16Wait(1);
            if(!coop16ServerOn&&loot>=0){
                var at=data.World(Coop29At(pickup),.05f);
                yield return Coop29Photo((lead?"lead":"follow")+"-dropped",at,new Vector3(1.6f,1.4f,1.6f));
            }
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
            // Swimming (14, 15) is posed by the water alone and has its own part below.
            foreach(int pose in new[]{1,2,3,4,5,6,7,8,9,10,11,12,13,16,17,18,19,27,28,Fight30StompPose}){
                if(lead)coop29ProbePose=new Coop29Pose{pose=pose,phase=pose==5?220:132,aim=90,lamps=7,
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
                yield return Coop16Wait(.2f);
                var stone=coop16Guests[leader].at+Vector3.up*1.2f;
                yield return Coop29Photo("follow-thrown",stone,new Vector3(7,1.5f,7));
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
                if(coop16Client){
                    yield return Coop16Wait(1.5f);
                    Coop16Check(host.rig!=null&&Coop29StockClothes(host.rig,host.person,out string off),"the host's new character wears its own clothes");
                    yield return Coop29Photo("follow-switched",host.at+Vector3.up,new Vector3(2.3f,.2f,2.1f));
                }
            }
            yield return Coop16Stage(44);
            yield return Coop29LakeProbe(lead,leader);
            if(!coop16ServerOn&&coop16Duo==0){
                yield return Coop29SwimCheck(lead,leader);
                yield return Coop29RoadCheck(lead,leader);
                yield return Coop29MotorCheck(lead,leader);
                yield return Coop29ClothesCheck(lead,leader);
            }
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
        IEnumerator Coop29Photo(string name,Vector3 target,Vector3 offset){
            string folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(string.IsNullOrEmpty(folder))yield break;
            HoldCamera(target+offset,target,52);
            yield return null;
            ScreenCapture.CaptureScreenshot(folder+"/"+name+".png");
            yield return new WaitForEndOfFrame();
            ReleaseCamera();
        }
        // The friend's figure has the colors the same traveler was made with.
        bool Coop29StockClothes(CastRig rig,int person,out string off){
            off="";
            var a=rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var b=travelers[person].body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(a.Length!=b.Length){off="parts "+a.Length+"/"+b.Length;return false;}
            for(int s=0;s<a.Length;s++){
                var m=a[s].sharedMaterials;var n=b[s].sharedMaterials;
                if(m.Length!=n.Length){off=a[s].name+" materials";return false;}
                for(int i=0;i<m.Length;i++){
                    // Some figures change clothes by another material, not by a color (People20Rig.Wear).
                    if(m[i]&&n[i]&&m[i].name.Replace(" (Instance)","")!=n[i].name.Replace(" (Instance)","")){off=m[i].name+" made "+n[i].name;return false;}
                    if(!m[i]||!n[i]||!m[i].HasProperty("_BaseColor")||!n[i].HasProperty("_BaseColor"))continue;
                    var c=m[i].GetColor("_BaseColor");var d=n[i].GetColor("_BaseColor");
                    if(Mathf.Abs(c.r-d.r)+Mathf.Abs(c.g-d.g)+Mathf.Abs(c.b-d.b)>.02f){off=n[i].name+" "+c+" made "+d;return false;}
                }
            }
            return true;
        }
        IEnumerator Coop29SwimCheck(bool lead,int leader){
            var pilot=coop16Guests[leader];
            // Lake Wyola has no bed to float over: the swim is in the reservoir. Both go there and get in.
            var reservoir=new Vector2(2580,-3648);
            yield return Coop16Stage(55);
            float level=0;
            yield return Swim21Visit(reservoir);
            {
                float depth=Swim21Deepest(reservoir,30,out var deep);
                bool wet=depth>=Swim21Float&&town.Swim21Surface(deep,out level);
                Coop16Check(wet,"deep water at the reservoir",depth.ToString("F2")+" m");
                if(!lead)deep+=new Vector2(5,0);
                if(wet){Move10Put(deep,0);yield return null;Coop29EnterWater(deep,level);}
            }
            yield return Coop16Until(()=>lead?Swim21Swimming:pilot.pose.pose==14,10);
            Coop16Check(coop16Waited,"swimming");
            yield return Coop16Wait(2);
            for(int stroke=0;stroke<2;stroke++){
                if(stroke==1){
                    if(lead)castHeld.Add(Key.W);
                    yield return Coop16Wait(2);
                }
                if(!lead&&pilot.rig!=null&&town.Swim21Surface(pilot.map,out level)){
                    float head=pilot.rig.head.position.y-level,hips=pilot.rig.pelvis.position.y-level;
                    // The hips hang .44 below the surface when treading and .14 in the crawl.
                    Coop16Check(head>-.35f&&head<.75f&&hips<.15f&&hips>(stroke==0?-1.2f:-.3f),stroke==0?"treading figure lies in the water":"crawling figure lies in the water",
                        $"head {head:F2} hips {hips:F2} m from the surface, {pilot.speed:F1} m/s");
                    var side=pilot.at;side.y=level;
                    yield return Coop29Photo(stroke==0?"follow-swim-tread":"follow-swim-crawl",side,
                        Quaternion.Euler(0,pilot.yaw*Mathf.Rad2Deg+90,0)*new Vector3(0,1.1f,3.2f));
                }
                yield return Coop16Stage(56+stroke);
            }
            castHeld.Remove(Key.W);Swim21Reset();
        }
        IEnumerator Coop29RoadCheck(bool lead,int leader){
            var pilot=coop16Guests[leader];var other=coop16Guests[lead?(coop16Client?0:1):leader];
            yield return Coop16Stage(60);
            // The town bicycle stands near here and F would take it before the friend's door: put it far off.
            if(Coop29Host)Coop29SetMount(1,-1,player+new Vector2(250,250),0);
            // Each in their own car, one behind the other.
            Coop16OnRoad(coop16Town,lead?0:12);      // the one who drives off is in front
            yield return Coop16Wait(4);
            yield return Coop16Stage(61);
            var shell=other.seat124.shell;
            var body=other.rig?.body;
            var pelvis=other.rig?.pelvis;
            bool shown=shell&&shell.gameObject.activeSelf&&shell.gameObject.activeInHierarchy;
            bool seated=body&&body.gameObject.activeSelf&&body.gameObject.activeInHierarchy;
            float offset2=shell?(shell.position-other.at).sqrMagnitude:float.PositiveInfinity;
            float distance=pelvis?(pelvis.position-other.at).magnitude:float.PositiveInfinity;
            Coop16Check(shown,"sees the other's car shell",$"active={(shown?1:0)} shape={other.shape78} type={other.type}");
            Coop16Check(offset2<.25f,"other car shell within 0.5 m",$"distance_m={Mathf.Sqrt(offset2):F4}");
            Coop16Check(seated,"sees the other driver's body",$"active={(seated?1:0)} person={other.person}");
            Coop16Check(distance<1.4f,"other driver's pelvis within 1.4 m",$"distance_m={distance:F4}");
            yield return Coop29Photo((lead?"lead":"follow")+"-car",other.at+Vector3.up*.8f,
                Quaternion.Euler(0,other.yaw*Mathf.Rad2Deg+55,0)*new Vector3(0,1.2f,5.5f));
            yield return Coop16Stage(62);
            if(!lead){
                Missions13StepOut();
                var at=pilot.map+Direction(pilot.heading+Mathf.PI*.5f)*2.1f;
                Place(at,pilot.heading);walking=true;parked=at+new Vector2(300,300);
                Move10Put(at,pilot.heading);
                yield return Coop16Wait(1.5f);
                yield return Lake27Press(Key.F);
                yield return Coop16Until(()=>Coop16Riding,5);
                Coop16Check(coop16Waited&&coop16Seat==leader,"gets into the other's car");
            }else yield return Coop16Until(()=>other.seat==Coop16Me,20);
            yield return Coop16Stage(63);
            var from=lead?player:pilot.map;
            if(lead)castHeld.Add(Key.W);
            yield return Coop16Wait(2.5f);
            if(lead){
                Coop16Check(other.seat==Coop16Me&&other.rig!=null&&other.rig.body.gameObject.activeSelf&&
                    (other.rig.pelvis.position-car.position).magnitude<1.8f,"passenger sits in our car");
                yield return Coop29Photo("lead-passenger",car.position+Vector3.up,car.rotation*new Vector3(2.6f,.8f,3.2f));
                castHeld.Remove(Key.W);castHeld.Add(Key.Space);
            }else{
                Coop16Check(Coop16Riding&&(player-from).magnitude>2&&(player-new Vector2(pilot.at.x,-pilot.at.z)).magnitude<2,"rides along",
                    (player-from).magnitude.ToString("F1")+" m");
                yield return Coop29Photo("follow-riding",pilot.at+Vector3.up,
                    Quaternion.Euler(0,pilot.yaw*Mathf.Rad2Deg,0)*new Vector3(2.6f,.8f,3.2f));
            }
            yield return Coop16Wait(3);
            if(lead)castHeld.Remove(Key.Space);
            yield return Coop16Stage(64);
            if(!lead){
                yield return Coop16Until(()=>Mathf.Abs(pilot.speed)<2,10);
                yield return Lake27Press(Key.F);
                Coop16Check(!Coop16Riding,"gets out of the car");
            }
            yield return Coop16Stage(65);
        }
        IEnumerator Coop29MotorCheck(bool lead,int leader){
            var pilot=coop16Guests[leader];
            if(lead){
                Coop16OnRoad(coop16Town,30);
                yield return Coop16Wait(1);
                Missions13StepOut();
            }
            yield return Coop16Wait(1);
            yield return Coop16Stage(70);
            if(Coop29Host){
                var map=leader==0?player:pilot.map;float h=leader==0?heading:pilot.heading;
                Coop29SetMount(Coop29Motor,-1,map+Direction(h+Mathf.PI*.5f)*1.6f,h);
            }
            yield return Coop16Wait(1.5f);
            yield return Coop16Stage(71);
            if(lead&&triumphBike!=null)Coop29RequestMount(Coop29Motor,TriumphBikeMap,triumphBike.Heading);
            yield return Coop16Until(()=>lead?TriumphRiding:(pilot.flags&F16Triumph)!=0&&pilot.bike&&pilot.bike.gameObject.activeSelf,10);
            Coop16Check(coop16Waited&&Coop29Pilot(Coop29Motor)==leader,"motorcycle and rider");
            yield return Coop16Stage(72);
            var from=lead?player:pilot.map;
            if(lead)castHeld.Add(Key.W);
            yield return Coop16Wait(1.5f);
            if(lead)castHeld.Remove(Key.W);
            if(!lead){
                Coop16Check((pilot.map-from).magnitude>1&&pilot.rig!=null&&pilot.rig.body.gameObject.activeSelf&&
                    (pilot.rig.pelvis.position-pilot.at).magnitude<1.5f,"sees the other riding the motorcycle",(pilot.map-from).magnitude.ToString("F1")+" m");
                yield return Coop29Photo("follow-motorcycle",pilot.at+Vector3.up*.8f,
                    Quaternion.Euler(0,pilot.yaw*Mathf.Rad2Deg+80,0)*new Vector3(0,.6f,3.4f));
            }
            if(lead)castHeld.Add(Key.S);
            yield return Coop16Wait(2);
            if(lead){castHeld.Remove(Key.S);if(TriumphRiding)TriumphDismount();}
            yield return Coop16Until(()=>Coop29Pilot(Coop29Motor)<0&&(lead?!TriumphRiding:(pilot.flags&F16Triumph)==0),10);
            Coop16Check(coop16Waited,"motorcycle parked for both");
            yield return Coop16Stage(73);
        }
        IEnumerator Coop29ClothesCheck(bool lead,int leader){
            var peer=coop16Guests[leader];
            if(lead){
                Coop16OnRoad(coop16Town,30);
                yield return Coop16Wait(1);
                Missions13StepOut();
            }else{
                Missions13StepOut();
                var at=peer.map+Vector2.right*3;
                Place(at,0);walking=true;parked=at+new Vector2(300,300);Move10Put(at,0);
            }
            yield return Coop16Wait(2);
            yield return Coop16Stage(80);
            string off="";
            if(!lead){
                Coop16Check(peer.rig!=null&&Coop29StockClothes(peer.rig,peer.person,out off),"undressed friend wears the made clothes",off);
                yield return Coop29Photo("follow-clothes-own",peer.at+Vector3.up,new Vector3(2.3f,.2f,2.1f));
            }
            yield return Coop16Stage(81);
            if(lead)coop29ProbeOutfit=1|1<<6|3<<12;
            yield return Coop16Wait(2);
            if(!lead){
                Coop16Check(peer.rig!=null&&!Coop29StockClothes(peer.rig,peer.person,out _),"bought clothes show on the friend");
                yield return Coop29Photo("follow-clothes-bought",peer.at+Vector3.up,new Vector3(2.3f,.2f,2.1f));
            }
            yield return Coop16Stage(82);
            if(lead)coop29ProbeOutfit=-1;
            yield return Coop16Wait(2);
            if(!lead)Coop16Check(peer.rig!=null&&Coop29StockClothes(peer.rig,peer.person,out off),"own clothes come back",off);
            yield return Coop16Stage(83);
        }
        int Coop29Fixture(int kind){
            for(int i=0;i<coop29Count;i++)if(coop29Things[i].kind==kind&&(kind!=1||coop29Things[i].build==Coop29TestBuild)&&coop29Things[i].data==(kind==7?913:Coop29Paint(1,3)))return i;
            return -1;
        }
    }
}
#endif
