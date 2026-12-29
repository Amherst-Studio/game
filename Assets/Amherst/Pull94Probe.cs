#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal void Start94()=>StartCoroutine(ShotGuard(Probe94()));
        int fails94;
        void Check94(bool ok,string label){
            if(!ok)fails94++;
            Debug.Log("PROBE "+(ok?"PASS":"FAIL")+" pull94 "+label);
        }
        void Post94(int seat,Vector2 at,Vector2 forward){
            var c=street13Cops[0];
            c.who=seat;c.on=true;c.speed=0;c.map=c.goal=at;c.forward=forward;
            c.route=null;c.repath=1e9f;c.stuck=0;
            street13Spawn=1e9f;
            Street13Place(c);
        }
        float Sole94(BodySide leg,float scale){
            var a=leg.ankle.position;var b=leg.toe.position;
            return Mathf.Abs(Mathf.Min(a.y-FootSurface(a)-leg.heelHeight*scale,
                b.y-FootSurface(b)-leg.toeHeight*scale));
        }
        IEnumerator Probe94(){
            double end=Time.realtimeSinceStartupAsDouble+225;
            while(!ready&&Time.realtimeSinceStartupAsDouble<end)yield return null;
            if(!ready||!ProbeRoad()){Check94(false,"road");Application.Quit(3);yield break;}
            page=0;mute=trafficNone=board18Shown=true;testThrottle=false;
            stage46=Start46.Free;missions13?.Still(1e6f);
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            string dir=System.Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrEmpty(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            Crash8Straight();
            var at=Crash8At(20,0);var f=crash8Along;var yaw94=Heading(f);
            var frame=new WaitForEndOfFrame();
            foreach(string name in new[]{"unwanted","four","foot","escape","struggle","wall","hatchback","pickup","supercar","motorcycle","bus"}){
                if(Time.realtimeSinceStartupAsDouble>=end){Check94(false,"timeout");break;}
                ReleaseCamera();StreetSetStars(0);Street13CarsDispose();castTaps.Clear();castHeld.Clear();
                exit94=escape94=0;board18Time=-1;
                int type=name=="pickup"?Cars18.Pickup:name=="supercar"?-1:name=="bus"?Cars18.BoxTruck:Cars18.Hatchback;
                Course18Take(type);Place(at,yaw94);
                street13OwnMap=at+f*35;street13OwnHeading=yaw94;street13OwnDeck=null;
                crash8Scripted=true;bus30Taken=name=="bus";
                if(name=="motorcycle"){
                    if(!triumphModel){Check94(false,"motorcycle model");continue;}
                    parked=at+f*35;street13Other=false;Street13BoxRestore();TriumphRestart(at,f);
                }
                yield return Move10Frames(6);
                var turn=Quaternion.Euler(0,yaw94*Mathf.Rad2Deg,0);
                var center=data.World(at,1);
                GameObject wall=null;
                if(name=="wall"){
                    wall=Course18Box(center-turn*Vector3.right*1.94f,new Vector3(.32f,2,5));
                    wall.transform.rotation=turn;Physics.SyncTransforms();
                }
                int stars=name=="unwanted"?0:name=="four"?4:name=="foot"?1:name=="pickup"?3:2;
                StreetSetStars(stars);street13Alert=0;
                var measure=new Measure52(activePerson);
                int pictures=0,contacts=0,feet=0;
                float worst=0,sole=0,door=999,elapsed=0;
                bool deployed=false,late=false,escaped=false,attempted=false,wrong=false;
                for(double limit=Time.realtimeSinceStartupAsDouble+17;Time.realtimeSinceStartupAsDouble<limit&&Time.realtimeSinceStartupAsDouble<end;){
                    if(stars!=0&&street13Outcome==0)Post94(0,at-f*7,f);
                    var s=stops94[0];
                    int side=s.officer==null?-1:s.side;
                    if(exit94>0&&shotCamera&&street13Outcome==0)ReleaseCamera();
                    if(street13Outcome==0&&exit94<=0){
                        var aim=center+turn*new Vector3(side*1.1f,0,0);
                        HoldCamera(aim+turn*new Vector3(side*4,.28f,-2.25f),aim,38);
                    }
                    if(s.officer!=null){
                        deployed=true;wrong|=name=="wall"&&side!=1;
                        if(!attempted&&name=="foot"&&s.time>.35f){
                            attempted=true;castTaps.Add(Actions.Legacy(Cmd.EnterExit));
                        }
                        if(!attempted&&name=="struggle"&&s.time>.35f){
                            attempted=true;castTaps.Add(Actions.Legacy(Cmd.Interact));
                        }
                        if(!attempted&&name=="escape"&&s.time>=Grab94-.09f&&!s.gripped){
                            attempted=true;crash8Scripted=false;speed=3;
                            if(!chassis.isKinematic)chassis.linearVelocity=turn*Vector3.forward*3;
                            castHeld.Add(Actions.Legacy(Cmd.Forward));
                        }
                    }
                    yield return frame;
                    elapsed+=ride19Dt;
                    s=stops94[0];
                    if(s.officer!=null){
                        late|=elapsed<2.4f;
                        var rig=s.officer.rig;
                        if(s.time>.15f&&!s.high){
                            sole=Mathf.Max(sole,Mathf.Min(Sole94(rig.left,rig.WorldSize),Sole94(rig.right,rig.WorldSize)));feet++;
                        }
                        if(Playing55&&motion52.forced94){
                            float t=board18Time-Open18Long;
                            if(t>=.20f&&t<=.54f){
                                var hand=side<0?rig.right:rig.left;
                                var arm=side<0?activePerson.left:activePerson.right;
                                var point=Vector3.Lerp(arm.lower.position,arm.wrist.position,.76f);
                                worst=Mathf.Max(worst,Vector3.Distance(Arms29Palm(hand),point));contacts++;
                            }
                            if(!motion52.bike94&&Board18Swing>.05f)door=measure.Door94(this,rig);
                            if(motion52.innerDown)sole=Mathf.Max(sole,Sole94(motion52.inner,activePerson.WorldSize));
                            if(motion52.outerDown)sole=Mathf.Max(sole,Sole94(motion52.outer,activePerson.WorldSize));
                        }
                    }
                    if(attempted&&s.officer==null&&(name=="escape"||name=="foot"&&walking&&exit94==0||s.spent)){escaped=true;break;}
                    int shot=street13Outcome==2&&street13OutcomeClock>.4f?3:
                        Playing55&&board18Time>Open18Long+.32f?2:
                        s.officer!=null&&s.time>Grab94-.07f?1:s.officer!=null&&s.time>.22f?0:-1;
                    if(shot>=0&&(pictures&(1<<shot))==0){
                        pictures|=1<<shot;
                        string stage=shot==0?"knock":shot==1?"open":shot==2?"pull":"arrest";
                        ScreenCapture.CaptureScreenshot(Path.Combine(dir,"pull94-"+name+"-"+stage+".png"));
                    }
                    if(shot==3||(stars==0||stars==4)&&elapsed>4)break;
                    yield return null;castTaps.Clear();
                }
                bool caught=street13Outcome==2;
                if(stars==0||stars==4)Check94(!deployed&&!caught&&elapsed>4,name);
                else if(name=="foot")Check94(escaped&&walking&&!caught&&street13Stars==1,name);
                else if(name=="escape"||name=="struggle")Check94(escaped&&!caught&&!walking,name);
                else{
                    Check94(deployed&&!late&&!wrong&&caught&&walking&&
                        (name=="bus"?elapsed>=11.9f:pictures==15),name+" seconds="+elapsed+" shots="+pictures);
                    if(name!="bus"){
                        Check94(contacts>0&&worst<=.04f,name+" hand cm="+100*worst);
                        Check94(feet>0&&sole<=.04f,name+" feet cm="+100*sole);
                        if(name!="motorcycle")Check94(door>=-3&&door<999,name+" door clearance cm="+door);
                    }
                }
                if(wall)Destroy(wall);
                if(name=="foot"&&Playing55)yield return Coop16Until(()=>!Playing55,2);
                castHeld.Clear();castTaps.Clear();ReleaseCamera();
                while(street13Outcome!=0&&Time.realtimeSinceStartupAsDouble<end)yield return null;
                if(TriumphRiding)TriumphDismount();
            }
            Debug.Log("AMHERST pull94 probe finished, "+fails94+" failed");
            Application.Quit(fails94==0?0:3);
        }

        IEnumerator Pair94(bool host){
            stage46=Start46.Free;board18Shown=true;
            if(!host)for(int i=0;i<5&&!coop16On;i++){
                Coop16JoinTyped();yield return Coop16Until(()=>coop16On||coop16==null,4);
                if(!coop16On)yield return Coop16Wait(2);
            }
            yield return Coop16Until(()=>coop16On&&coop16Guests[host?1:0].heard,20);
            Coop16Check(coop16Waited,"pull94 pair connected");
            if(!coop16Waited||!ProbeRoad()){Coop16Done();yield break;}
            Crash8Straight();var at=Crash8At(20,0);var f=crash8Along;
            for(int pass=0;pass<2;pass++){
                Place(host?at+f*24:at,Heading(f));crash8Scripted=true;
                yield return Coop16Stage(1+2*pass,12);
                if(host)Coop29SetStars(1,2,2,at);
                bool saw=false,acted=false,ok=false;
                int slot=-1;
                for(float limit=Time.realtimeSinceStartup+18;Time.realtimeSinceStartup<limit;){
                    if(host&&coop16Guests[1].stars>0)Post94(1,at-f*7,f);
                    var s=stops94[1];
                    if(s.officer!=null&&s.time>=0){
                        slot=System.Array.IndexOf(street13Officers,s.officer);
                        saw|=s.side==-1&&slot==0;
                        if(!host&&pass==0&&!acted&&s.time>Open94){
                            acted=true;crash8Scripted=false;speed=4;castHeld.Add(Actions.Legacy(Cmd.Forward));
                        }
                    }
                    if(saw&&pass==0&&s.officer==null&&(host?Mathf.Abs(coop16Guests[1].speed):Mathf.Abs(speed))>=1){ok=true;break;}
                    if(saw&&pass==1&&(host?coop16Guests[1].stars==0:street13Outcome==2&&walking)){ok=true;break;}
                    yield return null;
                }
                castHeld.Clear();
                Coop16Check(ok,"pull94 guest "+(pass==0?"escape":"arrest"),"officer="+slot);
                if(host)Coop29ClearGuest(1);
                yield return Coop16Stage(2+2*pass,12);
            }
            Coop16Done();
        }
    }
}
#endif
