#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        int errorsWild127;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ProbeWild127(){
            if(!Valley.Probe("-wild127Probe")||Valley.Headless)return;
            Events16Boot();
            Live.events16Probe=true;
            Live.StartCoroutine(Live.RunWild127());
        }

        void CheckWild127(bool pass,string test){
            if(!pass)errorsWild127++;
            Debug.Log($"PROBE {(pass?"PASS":"FAIL")} wild127 {test} kind={events16Kind} phase={events16Phase} seconds={events16Play:F2}");
        }
        IEnumerator PhotoWild127(Homecoming g,ShowWild127 q,string shot,Vector2 eye,float height,Vector2 target,float aim,float fov){
            if((eye-g.Events16Player).sqrMagnitude<1)g.StandOdd84(q.Point(3.3f,-1.15f),target);
            g.HoldCamera(g.Events20ProbeAt(eye,height),g.Events20ProbeAt(target,aim),fov);
            for(int i=0;i<5;i++)yield return null;
            CheckWild127(q.Showing&&g.Events16CastShown==2,shot+" assembled");
            yield return g.Exhibits124Photo(q.Id+"-"+shot);
            g.ReleaseCamera();
        }
        IEnumerator RunWild127(){
            float start=Time.realtimeSinceStartup;
            while((!events16Ready||!events16Game.Events16FolkReady)&&Time.realtimeSinceStartup-start<120)yield return null;
            if(!events16Ready||!events16Game.Events16FolkReady){
                CheckWild127(false,"cast ready");Application.Quit(3);yield break;
            }
            var g=events16Game;
            string save=Homecoming.U4Save.Get(Quest84Key);
            int cash=g.StreetCash,rep=events16Rep;
            Valley.RequestHour(13,true);
            for(int k=59;k<=61;k++){
                var q=Quest84Of(k) as ShowWild127;
                if(q==null){CheckWild127(false,"missing "+k);continue;}
                yield return g.VisitPond84(q.Seed);
                bool found=false;
                for(int i=0;i<32&&!found;i++){found=q.FindSite(g,4);yield return null;}
                if(!found||!q.Place(g,out var at,out float face)){
                    CheckWild127(false,q.Id+" clear site");continue;
                }
                CheckWild127((at-q.Seed).magnitude<=60&&Foot42(g,at),$"{q.Id} at {at} bearing={face}");
                var front=WorldData.Direction(face);
                for(int run=-3;run<2;run++){
                    Events16Clear("fresh");Forget84();Events16SetRep(rep);
                    bool alt=run==1;
                    int before=g.StreetCash;
                    g.Events16OnFoot();g.StandOdd84(at+front*167,at);
                    bool began=Events16Begin(g,k,at,face,false);
                    for(int i=0;i<240&&pending49;i++)ContinueLayout49(g);
                    CheckWild127(began&&events16LiveOn&&!forced84,q.Id+" local start");
                    if(!events16LiveOn)break;
                    g.StandOdd84(q.Entry,at);
                    Events16LiveTick(g,.05f);
                    CheckWild127(q.Reach(g)&&!q.HasAlt&&events16Near.Contains("{Use}"),"opening");
                    if(run==0){
                        for(int i=0;i<480&&!q.Showing;i++)yield return null;
                        if(!q.Showing){CheckWild127(false,"load");Events16Clear("fresh");break;}
                        yield return PhotoWild127(g,q,"approach",q.Point(2,10),1.4f,at,1.26f,33);
                        yield return Events128Approach(g,q.Id,front);
                    }
                    PressCampus124(g);
                    CheckWild127(events16Joined&&events16Phase==1&&events16Limit==120,"joined");
                    if(run<0){
                        if(run==-3)Harm84(g,0,12);
                        if(run==-2){g.StandOdd84(at+front*34,at);Events16LiveTick(g,.05f);}
                        if(run==-1){events16Play=119.99f;Events16LiveTick(g,.05f);}
                        CheckWild127(!events16LiveOn&&!Done84(k)&&g.StreetCash==before&&Wait84(k)>1190&&!q.Showing,"cancel "+run);
                        events20LastAt[k]-=1201;
                        CheckWild127(!Events20TooSoon(k),"retry");
                        continue;
                    }
                    AdvanceCampus124(g,2);
                    int first=alt&&k!=61?1:0;
                    g.StandOdd84(q.Peg(first),at);
                    Events16Alt(g);
                    CheckWild127(events16Phase==2&&q.Reach(g),"early hold ignored");
                    PressCampus124(g);
                    Events16Help(g);
                    CheckWild127(events16Phase==3+first&&!q.Reach(g),"no duplicate");
                    AdvanceCampus124(g,3+first,k==61?1.55f:4.15f);
                    if(k!=61){
                        Events16Help(g);
                        CheckWild127(events16Phase==3+first&&!q.Reach(g),"distinct pegs");
                        if(!alt)yield return PhotoWild127(g,q,"first",q.Peg(0),1.65f,at,1.37f,k==59?49:66);
                    }
                    if(alt){
                        g.coop29Helper=q.Peg(1-first);
                        try{Events16Help(g);}finally{g.coop29Helper=null;}
                    }else{
                        g.StandOdd84(q.Peg(1-first),at);
                        PressCampus124(g);
                    }
                    CheckWild127(events16Phase==5&&!q.HasAlt,"both latched");
                    if(events16Phase!=5)continue;
                    AdvanceCampus124(g,5,2.1f);
                    if(!alt){
                        if(k==59)yield return PhotoWild127(g,q,"side",q.Peg(1),1.65f,at,1.23f,52);
                        else yield return PhotoWild127(g,q,"working",q.Point(1,3.6f),2.45f,at,1.34f,46);
                    }
                    AdvanceCampus124(g,8);
                    g.StandOdd84(q.Decision,at);
                    yield return null;yield return null;
                    if(!q.Showing){CheckWild127(false,"stage hidden");continue;}
                    if(k==61)CheckWild127((q.Part(3).localPosition-new Vector3(-1.21f,1.35f,.054f)).magnitude<.01f,"back in cup");
                    CheckWild127(q.HasAlt&&q.Prompt(g).Contains("Hold {Use}"),"choice");
                    PressCampus124(g,alt);
                    int end=alt?12:11;
                    Events16Help(g);Events16Alt(g);
                    CheckWild127(events16Phase==end-2&&!q.HasAlt&&!q.Reach(g),"single decision");
                    AdvanceCampus124(g,end,2.6f);
                    if(!events16LiveOn){CheckWild127(false,"missing reply");continue;}
                    yield return null;yield return null;
                    bool result=k switch{
                        59=>alt?q.Part(0).localScale.z>1.6f:q.Part(0).localScale.y<.25f&&q.Part(2).localScale.x==1,
                        60=>alt?q.Part(15).localPosition.z>.36f:q.Part(8).localPosition.y>1.9f,
                        _=>alt?q.Part(7).localPosition.y>1.8f:!q.Part(10).gameObject.activeSelf
                    };
                    CheckWild127(result&&!events16MarkOn,"ending tableau");
                    g.StandOdd84(q.Point(3.3f,-1.15f),at);
                    yield return PhotoWild127(g,q,alt?"B":"A",q.Point(-1,k==59?7:4.6f),2.23f,k==59&&!alt?q.Point(-2.4f,1):at,k==59&&!alt?.7f:1.28f,45);
                    AdvanceCampus124(g,-1);
                    CheckWild127(!events16LiveOn&&events16Play>=30&&events16Play<120,"duration at settlement");
                    int expected=k==59?alt?22:18:k==60?20:alt?21:18;
                    CheckWild127(!events16LiveOn&&Done84(k)&&g.StreetCash-before==expected&&events16Rep==rep&&
                        !q.Showing&&events16PropN==0&&events16Near=="","paid once and cleared");
                    Forget84();Load84();
                    CheckWild127(Done84(k)&&g.StreetCash-before==expected&&Events20TooSoon(k)&&
                        Events16Reward(k,alt?Prize.Answer2:Prize.Answer1,917,null)==expected&&q.Reward(Prize.None,917)==0,"reload and server reward");
                }
            }
            Events16Clear("fresh");Homecoming.U4Save.Set(Quest84Key,save);
            Forget84();Load84();
            g.StreetPay(cash-g.StreetCash,"wild probe");Events16SetRep(rep);
            Debug.Log($"PROBE {(errorsWild127==0?"PASS":"FAIL")} wild127 errors={errorsWild127}");
            Application.Quit(errorsWild127==0?0:3);
        }
    }
}
#endif
