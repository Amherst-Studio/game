#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal void StandOdd84(Vector2 point,Vector2 toward){
            player=lastPose=point;
            bodyAngle=heading=yaw=WorldData.Heading(toward-point);
            speed=pace=0;
        }
        internal bool ActorOdd84(int index,out Vector3 chest){
            var actor=PerformerOdd84(index,-1);
            chest=actor!=null?actor.spine.position:default;
            return actor!=null&&actor.body.gameObject.activeInHierarchy;
        }
        IEnumerator PairOdd84(bool host){
            stage46=Start46.Free;
            if(!host)for(int attempt=0;attempt<5&&!coop16On;attempt++){
                Coop16JoinTyped();
                yield return Coop16Until(()=>coop16On||coop16==null,10);
                if(!coop16On)yield return Coop16Wait(2);
            }
            yield return Coop16Until(()=>coop16On&&coop16Guests[host?1:0].heard&&Events16Host.Live!=null&&
                Events16Host.Live.Events16FolkReadyNow,45);
            Coop16Check(coop16Waited,"odd84 connected","players=2");
            if(!coop16Waited){Coop16Done();yield break;}
            var h=Events16Host.Live;
            for(int run=0;run<2;run++){
                bool lead=host==(run==0);
                int stage=1+run*7;
                h.Forget84();
                Events16Host.Quest84Of(38).Place(this,out var at,out float face);
                // The other camera must be outside the spawn clearance until the grant.
                Teleport(at+Vector2.right*(lead?12:190),0);
                if(lead){Events16OnFoot();StandOdd84(at+Vector2.up*2,at);}
                yield return Coop16Wait(2);
                yield return Coop16Stage(stage,18);
                int before=StreetCash;
                if(lead)h.Events16Begin(this,38,at,face,true);
                if(lead)yield return Coop16Until(()=>h.Events16KindNow==38,10);
                yield return Coop16Stage(stage+1,15);
                if(!lead){
                    Teleport(at-Vector2.right*12,0);Events16OnFoot();
                    StandOdd84(at-Vector2.up*2,at);
                }
                yield return Coop16Until(()=>h.Events16KindNow==38,14);
                Coop16Check(coop16Waited,"odd84 pair meet","run="+run);
                if(!coop16Waited)break;
                h.TrackOdd84();
                yield return h.ShotOdd84(this,"wrestle-pair"+run+"-meet",at);
                yield return Coop16Stage(stage+2,16);
                if(lead)h.Events16Help(this);
                yield return Coop16Until(()=>h.Events16PhaseNow==1,6);
                yield return Coop16Stage(stage+3,12);
                if(lead){
                    h.Harm84(this,1,26);h.Harm84(this,1,26);
                }
                yield return Coop16Until(()=>h.Events16Asking,15);
                Coop16Check(coop16Waited,"odd84 pair bribe","run="+run);
                yield return Coop16Stage(stage+4,14);
                yield return h.ShotOdd84(this,"wrestle-pair"+run+"-turn",h.Events16FolkAt(1));
                yield return Coop16Stage(stage+5,14);
                if(!lead)Coop29Assist(host?1:0,3,0);
                // A guest who leads is paid when the host has confirmed the end.
                yield return Coop16Until(()=>h.Done84(38)&&!h.Events16Active&&StreetCash!=before,22);
                Coop16Check(coop16Waited&&StreetCash-before==240,"odd84 pair settled",$"run={run} lead={lead} reward={StreetCash-before}");
                yield return Coop16Stage(stage+6,18);
            }
            Coop16Check(h.FailuresOdd84==0,"odd84 pair pictures","failures="+h.FailuresOdd84);
            yield return Coop16Wait(1);
            Coop16Done();
        }
    }

    public sealed partial class Events16Host
    {
        internal void TrackOdd84()=>forced84=false;
        internal int FailuresOdd84=>failuresOdd84;
        int failuresOdd84;
        void CheckOdd84(bool ok,string label,string numbers){
            if(!ok)failuresOdd84++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} odd84 {label} {numbers}");
        }
        internal IEnumerator ShotOdd84(Homecoming g,string label,Vector2 target,float height=1.1f){
            var aim=g.Events20ProbeAt(target,height);
            var from=g.Events16Player;
            var dir=(target-from).normalized;
            if(dir.sqrMagnitude<.1f)dir=Vector2.up;
            bool photo=label.StartsWith("photo-shot")||label=="photo-turn";
            g.HoldCamera(g.Events20ProbeAt(photo?from+dir*.7f:from-dir*2.6f,1.82f),aim,54);
            for(int frame=0;frame<5;frame++)yield return null;
            yield return new WaitForEndOfFrame();
            // Measure the animated chest independently of the aim point, including on the ground.
            int actor=photo||label.StartsWith("wrestle-")&&!label.EndsWith("meet")?1:0;
            bool model=height!=1.1f||g.ActorOdd84(actor,out aim);
            var screen=Valley.Cam.WorldToViewportPoint(aim);
            bool visible=model&&screen.z>0&&Mathf.Abs(screen.x-.5f)<.31f&&Mathf.Abs(screen.y-.5f)<.38f&&!g.Cover42(aim);
            CheckOdd84(visible,label,$"viewport={screen:F2} phase={events16Phase} t={events16Play:F2}");
            var dirName=Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Application.temporaryCachePath;
            Directory.CreateDirectory(dirName);
            ScreenCapture.CaptureScreenshot(Path.Combine(dirName,"odd84-"+label+".png"));
            yield return null;yield return null;
            g.ReleaseCamera();
        }
        // Advance quiet intervals only. Motion and timers still use the regular scene tick.
        void UntilOdd84(Homecoming g,Func<bool> done,float limit){
            for(int i=0;i<limit*20&&events16LiveOn&&!done();i++){
                events16SayLeft-=.05f;
                Events16LiveTick(g,.05f);
            }
        }
        IEnumerator RouteOdd84(Homecoming g,int kind,int choice,string id){
            float joined=events16Play;
            switch(kind){
                case 35:
                    if(choice==2){Events16Alt(g);break;}
                    UntilOdd84(g,()=>events16Phase>=2,16);
                    g.StandOdd84(events16Mark+Vector2.up*2,events16At);
                    yield return ShotOdd84(g,id+"-turn",events16At);
                    UntilOdd84(g,()=>events16Phase==3,41);
                    g.StandOdd84(events16Mark,events16At);
                    Events16Help(g);
                    break;
                case 36:
                    g.StandOdd84(events16Home,events16Mark);
                    UntilOdd84(g,()=>events16Folk[0].act84==2,26);
                    yield return ShotOdd84(g,id+"-raccoon",events16Mark,.3f);
                    g.StandOdd84(events16Mark+Vector2.right,events16Mark);
                    Events16Help(g);
                    g.StandOdd84(events16Mark+Vector2.up*5,events16Mark);
                    UntilOdd84(g,()=>events16Folk[1].act84==3,8);
                    yield return ShotOdd84(g,id+"-turn",events16Mark);
                    UntilOdd84(g,()=>events20Asking,12);
                    break;
                case 37:
                    for(int frame=1;frame<=3;frame++){
                        for(int i=0;i<850&&events16LiveOn;i++){
                            var man=events16Folk[1];
                            // The client starts 13 m behind him.
                            g.StandOdd84(man.at+Vector2.up*10,man.at);
                            if(frame==1||frame==2&&man.at.y<=1656||frame==3&&man.act84==1)break;
                            Events16LiveTick(g,.05f);
                        }
                        if(frame==1){
                            g.HoldCamera(g.Events20ProbeAt(g.Events16Player+Vector2.up*.7f,1.7f),g.Events20ProbeAt(g.Events16Player+Vector2.up*12,1.2f),50);
                            yield return null;yield return null;
                            Events16Help(g);
                            yield return new WaitForEndOfFrame();yield return null;
                            CheckOdd84(events16Phase==1&&!g.FramedOdd84(),id+" wrong direction",$"phase={events16Phase} frames=0");
                            g.ReleaseCamera();
                        }
                        yield return ShotOdd84(g,id+(frame==3?"-turn":"-shot"+frame),events16Folk[1].at);
                        g.HoldCamera(g.Events20ProbeAt(g.Events16Player+Vector2.down*.7f,1.7f),g.Events20ProbeAt(events16Folk[1].at,1.2f),50);
                        yield return null;yield return null;
                        Events16Help(g);
                        yield return new WaitForEndOfFrame();yield return null;
                        g.ReleaseCamera();
                        CheckOdd84(events16Phase==frame+1,id+" exposure",$"frame={frame} phase={events16Phase} man={events16Folk[1].at:F2}");
                    }
                    g.StandOdd84(events16Home+Vector2.up*3,events16Home);
                    Events16Help(g);
                    break;
                case 38:
                    Harm84(g,1,26);Harm84(g,1,26);
                    UntilOdd84(g,()=>events20Asking,15);
                    yield return ShotOdd84(g,id+"-turn",events16Folk[1].at);
                    break;
                case 39:
                    CheckOdd84(g.TownView.ClearSkyOdd84(events16Mark),"north clear",$"field={events16Mark:F1} radius=25");
                    g.StandOdd84(events16Mark+Vector2.up*2,events16Mark);
                    Events16Help(g);
                    if(choice==0){
                        // Let the ordinary camera find the lights without a test camera override.
                        float began=events16Play;
                        while(events16LiveOn&&events16Play-began<6)yield return null;
                        yield return new WaitForEndOfFrame();
                        var track=events16At-events16Goal;
                        var lights=g.TownData.World(events16Goal,39)+new Vector3(track.x,0,-track.y);
                        var uv=Valley.Cam.WorldToViewportPoint(lights);
                        CheckOdd84(uv.z>0&&Mathf.Abs(uv.x-.5f)<.18f&&Mathf.Abs(uv.y-.5f)<.23f,
                            "idle view",$"viewport={uv:F2}");
                        ScreenCapture.CaptureScreenshot(Path.Combine(Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??
                            Application.temporaryCachePath,"odd84-ufo-sky.png"));
                        yield return null;
                    }
                    UntilOdd84(g,()=>events16Phase==3,55);
                    yield return ShotOdd84(g,id+"-turn",events16At,39);
                    UntilOdd84(g,()=>events16Phase==4,10);
                    Events16Help(g);
                    break;
            }
            if(choice!=2||kind!=35){
                CheckOdd84(events20Asking&&events16Play>joined,id+" turn before choice",$"t={events16Play:F1} phase={events16Phase}");
                Events20Answer(g,choice);
            }
            if(kind==38){
                if(choice==0){Harm84(g,1,26);Harm84(g,1,26);}
                UntilOdd84(g,()=>events16Phase>=6,7);
            }
            yield return ShotOdd84(g,id+"-end"+choice,events16Folk[kind==38?1:0].at);
            UntilOdd84(g,()=>!events16LiveOn,10);
        }

        internal IEnumerator RunOdd84(){
            float cutoff=Time.realtimeSinceStartup+450;
            while(!events16Ready||!Events16FolkReadyNow){
                if(Time.realtimeSinceStartup>=cutoff){CheckOdd84(false,"load","timeout=450");Application.Quit(3);yield break;}
                yield return null;
            }
            var g=events16Game;
            events16Probe=true;
            CheckOdd84(Homecoming.ProbeOddBusy84(),"table","radius=400");
            string original=Homecoming.U4Save.Get(Quest84Key);
            for(int k=35;k<=39;k++){
                var q=Quest84Of(k);
                Valley.RequestHour(k==37||k==38?14:23,true);
                Vector2 near=k==35?new Vector2(-400,1700):default;
                if(k!=35){
                    q.Place(g,out near,out _);
                    near+=Vector2.right*12;
                }
                g.Teleport(near,Mathf.PI);g.Events16OnFoot();
                for(int j=0;j<30;j++)yield return null;
                q.Place(g,out var at,out float face);
                for(int choice=-1;choice<(k==37||k==35?3:2);choice++){
                    if(Time.realtimeSinceStartup>cutoff){CheckOdd84(false,"budget","timeout=450");Application.Quit(3);yield break;}
                    Events16Clear("fresh");Forget84();
                    if(k==35){g.Teleport(near,Mathf.PI);g.Events16OnFoot();}
                    g.StandOdd84(at+Vector2.up*2,at);
                    int before=g.StreetCash;
                    bool began=Events16Begin(g,k,at,face,true);
                    TrackOdd84();
                    CheckOdd84(began&&Foot42(g,at),q.Id+" dry meeting",$"x={at.x} z={at.y} kind={k}");
                    if(!began)continue;
                    if(choice<0){
                        if(k==35||k==36){
                            var recorded=Voice76.Find76(events16Say);
                            CheckOdd84(recorded!=null&&recorded.clip&&Voice76.Playing76(840370,recorded),q.Id+" greeting",$"voice={recorded?.voice??0}");
                        }
                        for(int i=0;i<events16FolkN;i++){
                            var point=events16Folk[i].at;
                            CheckOdd84(Foot42(g,point),q.Id+" footprint",$"folk={i} x={point.x:F1} z={point.y:F1}");
                        }
                        yield return ShotOdd84(g,q.Id+"-meet",events16Folk[0].at);
                    }
                    Events16Help(g);
                    CheckOdd84(events16Joined,q.Id+" joined",$"kind={k} phase={events16Phase}");
                    if(choice<0){
                        Harm84(g,0,26);
                        yield return ShotOdd84(g,q.Id+"-failed",at,.9f);
                        yield return null;
                        CheckOdd84(!events16LiveOn&&!Done84(k)&&g.StreetCash==before&&Wait84(k)>1195,q.Id+" failed",$"wait={Wait84(k)}");
                        Save84();Forget84();Load84();
                        bool held=Events20TooSoon(k);
                        events20LastAt[k]-=1201;
                        CheckOdd84(held&&!Events20TooSoon(k),q.Id+" retry",$"wait={Wait84(k)}");
                        continue;
                    }
                    yield return RouteOdd84(g,k,choice,q.Id);
                    int paid=g.StreetCash-before;
                    int expected=k switch{35=>choice==0?35:95,36=>choice==0?90:160,37=>choice==0?200:choice==1?300:75,
                        38=>choice==0?175:240,_=>choice==0?45:120};
                    Events20Answer(g,choice);
                    bool closed=Done84(k);
                    Forget84();Load84();events20LastAt[k]=-9999;
                    CheckOdd84(closed&&Events20TooSoon(k)&&Done84(k)&&paid==expected&&g.StreetCash-before==expected,
                        q.Id+" once after reload",$"choice={choice} paid={paid} expected={expected}");
                }
            }
            Homecoming.U4Save.Set(Quest84Key,original);
            Forget84();Load84();
            Debug.Log($"PROBE {(failuresOdd84==0?"PASS":"FAIL")} odd84 failures={failuresOdd84}");
            Application.Quit(failuresOdd84==0?0:3);
        }
    }
}
#endif
