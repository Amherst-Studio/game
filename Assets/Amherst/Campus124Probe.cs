#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        int failuresCampus124;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ProbeCampus124(){
            if(!Valley.Probe("-campus124Probe"))return;
            Events16Boot();
            Live.events16Probe=true;
            Live.StartCoroutine(Live.RunCampus124());
        }
        void CheckCampus124(bool pass,string label){
            if(!pass)failuresCampus124++;
            Debug.Log($"PROBE {(pass?"PASS":"FAIL")} campus124 {label} kind={events16Kind} phase={events16Phase} time={events16Play:F2}");
        }
        void PressCampus124(Homecoming g,bool hold=false){
            Events16ProbeHold(hold);Events16ProbePress();
            Events16ReadKeys(g,.04f);
            if(hold){
                Events16ReadKeys(g,Events16HoldNeed);
                Events16ProbeHold(false);Events16ReadKeys(g,.04f);
            }
            events16ProbeTap=false;
        }
        void AdvanceCampus124(Homecoming g,int phase,float seconds=0){
            for(int n=0;n<340&&events16LiveOn&&(events16Phase!=phase||Campus124Clock<seconds);n++){
                events16SayLeft-=.05f;
                Events16LiveTick(g,.05f);
            }
        }
        IEnumerator PictureCampus124(Homecoming g,string name,bool rear=false,bool detail=false){
            var f=WorldData.Direction(events16Prop[0].face);
            var r=new Vector2(-f.y,f.x);
            var target=events16At;
            if(detail&&events16Kind==48)target-=f*.54f;
            float distance=detail?2.85f:events16Kind==47?6.6f:5.05f;
            var eye=target+(rear?-f:f)*distance+r*distance*.38f;
            float height=detail&&events16Kind==48?.44f:events16Kind==47?1.12f:1.02f;
            g.HoldCamera(g.Events20ProbeAt(eye,detail&&events16Kind==48?.81f:rear&&events16Kind==47?4.45f:2.28f),
                g.Events20ProbeAt(target,height),48);
            for(int frame=0;frame<4;frame++)yield return null;
            yield return new WaitForEndOfFrame();
            string dir=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Application.temporaryCachePath;
            Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));
            yield return null;yield return null;
            g.ReleaseCamera();
        }
        IEnumerator RunCampus124(){
            float start=Time.realtimeSinceStartup;
            while((!events16Ready||!events16Game.Events16FolkReady)&&Time.realtimeSinceStartup-start<120)yield return null;
            if(!events16Ready||!events16Game.Events16FolkReady){
                CheckCampus124(false,"cast ready");Application.Quit(3);yield break;
            }
            var g=events16Game;
            string save=Homecoming.U4Save.Get(Quest84Key);
            int cash=g.StreetCash,rep=events16Rep;
            Valley.RequestHour(13,true);
            for(int k=46;k<=48;k++){
                var q=(StoryCampus124)Quest84Of(k);
                var center=q.Center(g);
                if(!float.IsFinite(center.x)){CheckCampus124(false,q.Id+" landmark loaded");continue;}
                yield return g.VisitPond84(center);
                bool found=false;
                for(int n=0;n<32&&!found;n++){
                    found=q.Survey(g,16);yield return null;
                }
                if(!found||!q.Place(g,out var at,out var face)){
                    CheckCampus124(false,q.Id+" safe site");continue;
                }
                var f=WorldData.Direction(face);
                var r=new Vector2(-f.y,f.x);
                CheckCampus124(Foot42(g,at),$"{q.Id} site {at}");
                for(int run=-3;run<=1;run++){
                    Events16Clear("fresh");Forget84();
                    int before=g.StreetCash;
                    bool alt=run==1;
                    g.Events16OnFoot();g.StandOdd84(at+f*168,at);
                    bool began=Events16Begin(g,k,at,face,false);
                    for(int i=0;i<240&&pending49;i++)ContinueLayout49(g);
                    CheckCampus124(began&&events16LiveOn&&!forced84,q.Id+" unforced placement");
                    if(!events16LiveOn)break;
                    g.StandOdd84(events16Home,at);
                    Events16LiveTick(g,.05f);
                    CheckCampus124(q.Reach(g)&&!q.HasAlt&&events16Near.Contains("{Use}"),q.Id+" tap available");
                    if(run==-3){
                        for(int frame=0;frame<300&&q.stage?.Visible!=true;frame++)yield return null;
                        CheckCampus124(q.stage?.Visible==true&&events16FolkN==2,q.Id+" cast and mesh");
                        yield return PictureCampus124(g,q.Id+"-meet");
                            yield return Events128Approach(g,q.Id,f);
                    }
                    PressCampus124(g);
                    CheckCampus124(events16Joined&&events16Phase==1&&events16Limit==120,q.Id+" answer");
                    if(run<0){
                        if(run==-3)Harm84(g,0,12);
                        if(run==-2){g.StandOdd84(at+f*310,at);Events16LiveTick(g,.05f);}
                        if(run==-1){events16Play=119.99f;Events16LiveTick(g,.05f);}
                        CheckCampus124(!events16LiveOn&&!Done84(k)&&Wait84(k)>1190&&g.StreetCash==before&&
                            q.stage?.Visible!=true,q.Id+" interrupted "+run);
                        events20LastAt[k]-=1201;
                        CheckCampus124(!Events20TooSoon(k),q.Id+" retry");
                        continue;
                    }
                    AdvanceCampus124(g,2);
                    if(events16Phase!=2){CheckCampus124(false,q.Id+" second station");continue;}
                    int bale=events16Prop[0].kind-30;
                    Vector2 station=events16Goal;
                    if(k==47){
                        g.StandOdd84(station+r*(((bale+1)%3-1)*1.85f),at);
                        PressCampus124(g);
                        CheckCampus124(events16Phase is >=7 and <=9&&!q.Reach(g),"wrong dolly");
                        AdvanceCampus124(g,events16Phase,1.85f);
                        if(!alt)yield return PictureCampus124(g,q.Id+"-solo",true);
                        AdvanceCampus124(g,10);
                        CheckCampus124(events16Phase==10&&events16Prop[0].kind==30+bale,"same square after miss");
                        station+=r*((bale-1)*1.85f);
                    }
                    if(k==48){
                        g.StandOdd84(at+f*.75f,at);
                        CheckCampus124(!q.Reach(g),"no lace through front");
                    }
                    // The leader can stay at the phone while a second pair of hands turns the wheel.
                    if(alt){
                        g.coop29Helper=station;
                        try{Events16Help(g);}finally{g.coop29Helper=null;}
                    }else{
                        g.StandOdd84(station,at);
                        PressCampus124(g);
                    }
                    g.StandOdd84(station,at);
                    AdvanceCampus124(g,3,1.6f);
                    float elapsed=Campus124Clock;
                    Events16Help(g);Events16Alt(g);
                    CheckCampus124(events16Phase==3&&Campus124Clock==elapsed&&!q.HasAlt&&!q.Reach(g),q.Id+" duplicate ignored");
                    if(events16Phase!=3)continue;
                    if(!alt)yield return PictureCampus124(g,q.Id+"-reveal",k!=46,k==48);
                    AdvanceCampus124(g,4);
                    g.StandOdd84(events16Mark,at);
                    yield return null;yield return null;
                    if(q.stage?.Visible!=true){CheckCampus124(false,q.Id+" assembled");continue;}
                    var stage=q.stage;
                    float y=stage.Position(1).y;
                    if(k==47)CheckCampus124(stage.Shown(12)&&!stage.Shown(bale*4+3)&&
                        Mathf.Abs(stage.Position(12).x-(bale-1)*1.85f)<.01f,"one square");
                    CheckCampus124(q.HasAlt&&q.Prompt(g).Contains("Hold {Use}"),q.Id+" choice");
                    PressCampus124(g,alt);
                    int final=alt?6:5;
                    Events16Help(g);Events16Alt(g);
                    CheckCampus124(events16Phase==final&&!q.Reach(g)&&!q.HasAlt,q.Id+" first choice wins");
                    if(events16Phase!=final)continue;
                    AdvanceCampus124(g,final,k==46?4:k==47?alt?8.3f:4.6f:6);
                    yield return null;yield return null;
                    if(k==46)CheckCampus124(alt?stage.Shown(7)&&events16GoalLine.StartsWith("Quiet"):stage.Shown(6),"pause or ring");
                    if(k==47)CheckCampus124(stage.Shown(16)&&(alt?stage.Position(16).x>2.65f:
                        Mathf.Abs(stage.Position(16).x-(bale-1)*1.85f)<.02f),"single crown");
                    if(k==48)CheckCampus124(stage.Shown(6)!=alt&&(alt?stage.Position(1).y>y+.6f:stage.Position(1).y==y),"roof travel");
                    yield return PictureCampus124(g,q.Id+(alt?"-B":"-A"),k==47);
                    if(k==48&&!alt)yield return PictureCampus124(g,q.Id+"-wedge",true,true);
                    AdvanceCampus124(g,final,14.95f);
                    CheckCampus124(!events16MarkOn&&events16Play>=30&&events16Play<=120,q.Id+" duration");
                    AdvanceCampus124(g,-1);
                    int expected=k==46?alt?20:18:k==47?alt?21:25:20;
                    CheckCampus124(!events16LiveOn&&Done84(k)&&g.StreetCash-before==expected&&
                        !stage.Visible&&events16Near==""&&events16PropN==0,q.Id+" clean close and payout");
                    Forget84();Load84();
                    CheckCampus124(Done84(k)&&Events20TooSoon(k)&&g.StreetCash-before==expected&&
                        Events16Reward(k,alt?Prize.Answer2:Prize.Answer1,917,null)==expected&&
                        q.Reward(Prize.None,917)==0,q.Id+" saved once and server amount");
                }
            }
            Events16Clear("fresh");
            Homecoming.U4Save.Set(Quest84Key,save);
            Forget84();Load84();
            g.StreetPay(cash-g.StreetCash,"campus probe");Events16SetRep(rep);
            Debug.Log($"PROBE {(failuresCampus124==0?"PASS":"FAIL")} campus124 failures={failuresCampus124}");
            Application.Quit(failuresCampus124==0?0:3);
        }
    }
}
#endif
