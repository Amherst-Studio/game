#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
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
        void Sole94(BodySide leg,float scale,ref float worst){
            var a=leg.ankle.position;var b=leg.toe.position;
            float gap=Mathf.Min(a.y-FootSurface(a)-leg.heelHeight*scale,b.y-FootSurface(b)-leg.toeHeight*scale);
            if(Mathf.Abs(gap)>Mathf.Abs(worst))worst=gap;
        }
        void Shoes97(CastRig rig,ref float left,ref float right){
            Sole94(rig.left,rig.body.lossyScale.y,ref left);
            Sole94(rig.right,rig.body.lossyScale.y,ref right);
        }
        bool Head97(CastRig rig){
            var head=rig.head.position;
            var p=lens.WorldToViewportPoint(head);
            var knee=lens.WorldToViewportPoint(rig.left.knee.position);
            return p.z>0&&p.x>.05f&&p.x<.95f&&p.y>.5f&&p.y<.94f&&knee.y>.02f&&knee.x>0&&knee.x<1&&
                Clear97(lens.transform.position,head)&&Clear97(lens.transform.position,rig.left.knee.position);
        }
        bool Prompts97(VisualElement root,string expected,string prior,int grace,out string layerName,out string text){
            bool seen=false;
            layerName="messages";text=null;
            for(int i=0;i<root.childCount;i++){
                var layer=root[i];
                if(!layer.ClassListContains("layer")||layer.resolvedStyle.display==DisplayStyle.None||layer.resolvedStyle.opacity<=0)continue;
                for(int j=0;j<layer.childCount;j++){
                    var child=layer[j];
                    if(child is not Label label||child.resolvedStyle.display==DisplayStyle.None||
                       child.resolvedStyle.opacity<=0||string.IsNullOrEmpty(label.text))continue;
                    var line=label.text;
                    if(layer.name=="messages"&&!seen&&(line==expected||grace>0&&line==prior)){
                        seen=true;continue;
                    }
                    if(layer.name=="messages"||layer.name=="talk"||line.Contains("GREET")||line.Contains("INSULT")||
                       line.Contains("TAKE CAR")||line.Contains("GIVE UP")){
                        layerName=layer.name;text=line;return false;
                    }
                }
            }
            return seen||expected==null||grace>0;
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
            var hud97=GetComponent<Hud>().Document.rootVisualElement.Q<VisualElement>("hud");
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
                float worst=0,offL=0,offR=0,driverL=0,driverR=0,door=999,elapsed=0;
                bool clean=true,visible=false;
                int prompts=0,grace=0;
                string previous=null,prior=null;
                bool deployed=false,late=false,escaped=false,attempted=false,wrong=false;
                for(double limit=Time.realtimeSinceStartupAsDouble+17;Time.realtimeSinceStartupAsDouble<limit&&Time.realtimeSinceStartupAsDouble<end;){
                    if(stars!=0&&street13Outcome==0)Post94(0,at-f*7,f);
                    var s=stops94[0];
                    int side=s.officer==null?-1:s.side;
                    bool framing=exit94<=0&&!s.gripped&&(!s.high||s.still<11);
                    if(!framing&&shotCamera&&street13Outcome==0)ReleaseCamera();
                    if(street13Outcome==0&&framing){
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
                    if((s.officer!=null&&s.time>=0)||exit94>0||street13Outcome==2){
                        string expected=street13Outcome==2?null:exit94>0?"Police have you":name=="bus"?Aim94:
                            !s.spent&&!s.gripped&&s.time<Open94?Free94:Warn94;
                        string shown=expected==null?null:Pad16.Text(expected);
                        if(previous!=shown){prior=previous;previous=shown;grace=2;}
                        if(clean&&!Prompts97(hud97,shown,prior,grace,out var layer,out var line)){
                            Debug.Log($"PROBE INFO pull94 {name} frame={prompts} layer={layer} text=[{line??"<missing>"}] expected=[{shown??"<none>"}]");
                            clean=false;
                        }
                        if(grace>0)grace--;
                        prompts++;
                    }
                    if(s.officer!=null){
                        late|=elapsed<2.4f;
                        var rig=s.officer.rig;
                        if(s.time>=0&&(!s.gripped||!rig.steps48.moving48)){
                            Shoes97(rig,ref offL,ref offR);feet++;
                        }
                        if(Playing55&&motion52.forced94){
                            float t=board18Time-Open18Long;
                            if(t>=0&&t<=Climb18Long){
                                var hand=side<0?rig.right:rig.left;
                                var arm=side<0?activePerson.left:activePerson.right;
                                var point=Vector3.Lerp(arm.upper.position,arm.lower.position,.84f);
                                worst=Mathf.Max(worst,Vector3.Distance(Arms29Palm(hand),point));contacts++;
                            }
                            if(!motion52.bike94&&Board18Swing>.05f)door=measure.Door94(this,rig);
                            if(motion52.innerDown)Sole94(motion52.inner,activePerson.body.lossyScale.y,ref (side<0?ref driverR:ref driverL));
                            if(motion52.outerDown)Sole94(motion52.outer,activePerson.body.lossyScale.y,ref (side<0?ref driverL:ref driverR));
                        }
                    }
                    if(attempted&&s.officer==null&&(name=="escape"||name=="foot"&&walking&&exit94==0||s.spent)){escaped=true;break;}
                    int shot=street13Outcome==2&&street13OutcomeClock>.4f?3:
                        Playing55&&board18Time>Open18Long+.32f?2:
                        s.officer!=null&&s.time>Grab94-.07f?1:s.officer!=null&&s.time>.22f?0:-1;
                    if(shot>=0&&(pictures&(1<<shot))==0){
                        if(shot==3&&arrestOfficer32!=null){
                            Move10Gather(player,6);
                            var a=lens.WorldToViewportPoint(activePerson.head.position);
                            var b=lens.WorldToViewportPoint(arrestOfficer32.rig.head.position);
                            float distance=Vector3.Distance(lens.transform.position,(walker.position+arrestAt32)*.5f+Vector3.up*1.1f);
                            visible=shotCamera&&distance>=3&&distance<=4&&Mathf.Abs(a.x-b.x)>.05f&&
                                Head97(activePerson)&&Head97(arrestOfficer32.rig);
                            Shoes97(activePerson,ref driverL,ref driverR);
                            Shoes97(arrestOfficer32.rig,ref offL,ref offR);
                        }
                        pictures|=1<<shot;
                        string stage=shot==0?"knock":shot==1?"open":shot==2?"pull":"arrest";
                        ScreenCapture.CaptureScreenshot(Path.Combine(dir,"pull94-"+name+"-"+stage+".png"));
                    }
                    if(shot==3||(stars==0||stars==4)&&elapsed>4)break;
                    yield return null;castTaps.Clear();
                }
                if(prompts>0)Check94(clean,name+" prompts frames="+prompts);
                bool caught=street13Outcome==2;
                if(stars==0||stars==4)Check94(!deployed&&!caught&&elapsed>4,name);
                else if(name=="foot")Check94(escaped&&walking&&!caught&&street13Stars==1,name);
                else if(name=="escape"||name=="struggle")Check94(escaped&&!caught&&!walking,name);
                else{
                    Check94(deployed&&!late&&!wrong&&caught&&walking&&
                        (name=="bus"?elapsed>=11.9f:pictures==15),name+" seconds="+elapsed+" shots="+pictures);
                    Check94(visible&&prompts>0,name+" both heads and knees");
                    Check94(feet>0&&Mathf.Abs(offL)<=.02f&&Mathf.Abs(offR)<=.02f&&Mathf.Abs(driverL)<=.02f&&Mathf.Abs(driverR)<=.02f,
                        name+" feet cm officer L/R="+100*offL+"/"+100*offR+" driver L/R="+100*driverL+"/"+100*driverR);
                    if(name!="bus"){
                        Check94(contacts>0&&worst<=.04f,name+" hand cm="+100*worst);
                        if(name!="motorcycle")Check94(door>=0&&door<999,name+" door clearance cm="+door);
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
                    if(saw&&pass==0&&s.officer==null&&(host?Mathf.Abs(coop16Guests[1].speed):Mathf.Abs(speed))>=1&&
                        (host||street13Stars>0&&!Scene94)){ok=true;break;}
                    if(saw&&pass==1&&(host?coop16Guests[1].stars==0:street13Outcome==2&&walking)){ok=true;break;}
                    yield return null;
                }
                castHeld.Clear();
                Coop16Check(ok,"pull94 guest "+(pass==0?"escape":"arrest"),"officer="+slot);
                // The guest's screen has to recover while the chase goes on, not because it ended.
                if(host&&pass==0)yield return Coop16Wait(2);
                if(host)Coop29ClearGuest(1);
                yield return Coop16Stage(2+2*pass,12);
            }
            Coop16Done();
        }
    }
}
#endif
