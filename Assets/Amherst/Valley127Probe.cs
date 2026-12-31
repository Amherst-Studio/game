#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        int valley127Failures;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ProbeValley127(){
            if(!Valley.Probe("-valley127Probe"))return;
            Events16Boot();
            Live.events16Probe=true;
            Live.StartCoroutine(Live.RunValley127());
        }
        void CheckValley127(bool pass,string what){
            if(!pass)valley127Failures++;
            Debug.Log($"PROBE {(pass?"PASS":"FAIL")} valley127 {what} kind={events16Kind} phase={events16Phase} time={events16Play:F2}");
        }
        void AssistValley127(Homecoming g,Vector2 point,bool alt=false){
            g.coop29Helper=point;
            try{
                if(!Events16Reach(g))return;
                if(alt)Events16Alt(g);else Events16Help(g);
            }finally{g.coop29Helper=null;}
        }
        IEnumerator RunValley127(){
            float start=Time.realtimeSinceStartup;
            while((!events16Ready||!events16Game.Events16FolkReady)&&Time.realtimeSinceStartup-start<120)yield return null;
            if(!events16Ready||!events16Game.Events16FolkReady){
                CheckValley127(false,"cast ready");Application.Quit(3);yield break;
            }
            var g=events16Game;
            int cash=g.StreetCash,rep=events16Rep;
            string saved=Homecoming.U4Save.Get(Quest84Key);
            Valley.RequestHour(13,true);
            for(int k=56;k<=58;k++){
                var q=(ShowValley127)Quest84Of(k);
                yield return g.VisitPond84(q.Seed);
                bool found=false;
                for(int i=0;i<24&&!found;i++){found=q.Survey(g,3);yield return null;}
                if(!found||!q.Place(g,out var at,out var yaw)){CheckValley127(false,q.Id+" survey");continue;}
                var front=WorldData.Direction(yaw);
                var right=new Vector2(-front.y,front.x);
                Vector2 Point(float x,float z)=>at+x*right+z*front;
                CheckValley127((at-q.Seed).sqrMagnitude<=144&&Foot42(g,at),$"{q.Id} site {at}");
                for(int run=-3;run<2;run++){
                    Events16Clear("fresh");Forget84();
                    int before=g.StreetCash;
                    bool alt=run==1;
                    g.Events16OnFoot();g.StandOdd84(at+front*172,at);

                    bool began=Events16Begin(g,k,at,yaw,false);
                    for(int i=0;i<240&&pending49;i++)ContinueLayout49(g);
                    CheckValley127(began&&events16LiveOn&&!forced84,q.Id+" unforced");
                    if(!events16LiveOn)break;
                    g.StandOdd84(events16Home,at);Events16LiveTick(g,.05f);
                    CheckValley127(q.Reach(g)&&!q.HasAlt&&q.Prompt(g).Contains("{Use}"),"offer");
                    if(run==-3){
                        for(int i=0;i<360&&!q.Visible;i++)yield return null;
                        CheckValley127(q.Visible&&events16FolkN==2,"model and cast");
                        yield return PictureCampus124(g,q.Id+"-hook");
                        yield return Events128Approach(g,q.Id,front);
                        if(k==58)yield return PictureCampus124(g,q.Id+"-controls",true);
                    }
                    PressCampus124(g);
                    CheckValley127(events16Joined&&events16Phase==1&&events16Limit==120,"joined");
                    if(run<0){
                        if(run==-3)Harm84(g,0,12);
                        if(run==-2){g.StandOdd84(at+front*40,at);Events16LiveTick(g,.05f);}
                        if(run==-1){events16Play=119.99f;Events16LiveTick(g,.05f);}
                        CheckValley127(!events16LiveOn&&!Done84(k)&&Wait84(k)>1190&&!q.Visible&&g.StreetCash==before,"failure "+run);
                        events20LastAt[k]-=1201;
                        CheckValley127(!Events20TooSoon(k),"retry");continue;
                    }
                    AdvanceCampus124(g,2);
                    if(events16Phase!=2){CheckValley127(false,"first task");continue;}
                    if(k==56){
                        AssistValley127(g,events16Mark);
                        CheckValley127(events16Phase==2,"leader walks");
                        for(int p=2;p<=3;p++){
                            g.StandOdd84(events16Mark,at);Events16LiveTick(g,.05f);
                            CheckValley127(events16Phase==p+1,"bend "+p);
                        }
                        g.StandOdd84(Point(-.98f,1.14f),at);PressCampus124(g);
                        CheckValley127(events16Phase==5&&!q.Reach(g),"wrong leaf");
                        AdvanceCampus124(g,4);
                        var leaf=Point(1.77f,1.14f);
                        if(alt)AssistValley127(g,leaf);
                        else{g.StandOdd84(leaf,at);PressCampus124(g);}
                        CheckValley127(events16Phase==6,"thumb");
                    }else if(k==57){
                        PressCampus124(g);
                        CheckValley127(events16Phase==2,"stand cannot crank");
                        if(alt)AssistValley127(g,events16Mark);
                        else{g.StandOdd84(events16Mark,at);PressCampus124(g);}
                        CheckValley127(events16Phase==3,"lower");
                    }else{
                        float x=alt?1.81f:-1.81f;
                        AssistValley127(g,Point(x,1));
                        CheckValley127(events16Phase==2,"front blocked");
                        g.StandOdd84(Point(x,-1),at);PressCampus124(g);
                        AdvanceCampus124(g,4);
                        PressCampus124(g);
                        CheckValley127(events16Phase==4&&!q.Reach(g),"separate handles");
                        if(alt)AssistValley127(g,events16Mark);
                        else{g.StandOdd84(events16Mark,at);PressCampus124(g);}
                        CheckValley127(events16Phase==5,"both samples");
                    }
                    int lockPhase=events16Phase;
                    Events16Help(g);Events16Alt(g);
                    CheckValley127(lockPhase==events16Phase&&!q.Reach(g)&&!q.HasAlt,"duplicate ignored");
                    AdvanceCampus124(g,20);
                    g.StandOdd84(events16Mark,at);
                    yield return null;yield return null;
                    if(events16Phase!=20||!q.Visible){CheckValley127(false,"ready to choose");continue;}
                    if(!alt)yield return PictureCampus124(g,q.Id+"-choice");
                    CheckValley127(q.HasAlt&&q.Prompt(g).Contains("Hold {Use}"),"hold prompt");
                    PressCampus124(g,alt);
                    int final=alt?22:21;
                    AssistValley127(g,events16Home,!alt);
                    Events16Alt(g);Events16Help(g);
                    CheckValley127(events16Phase==final&&!q.HasAlt&&!q.Reach(g),"exclusive choice");
                    if(events16Phase!=final)continue;
                    if(k==58&&alt){
                        AdvanceCampus124(g,final,3.44f);
                        yield return PictureCampus124(g,q.Id+"-fan");
                    }
                    AdvanceCampus124(g,final,8.4f);
                    yield return null;yield return null;
                    bool Shown(string key)=>q.Part(key).gameObject.activeInHierarchy;
                    if(k==56)CheckValley127(Shown("Panorama")!=alt&&Shown("Pennants")==alt&&
                        q.Part("Basket").localPosition.x< -1.4f,"return cargo");
                    if(k==57)CheckValley127(q.Part("Feeder").localPosition.y<.26f&&Shown("Finch")!=alt&&Shown("Glasses")!=alt&&
                        Shown("Card")==alt&&(!alt||Vector3.Dot(q.Part("Card").localRotation*Vector3.forward,Vector3.forward)<-.99f),"replacement");
                    if(k==58)CheckValley127(Shown("Pleats")==alt&&Shown("Matte")!=alt&&!Shown("Reflection")&&
                        q.Part("Bird").localPosition.x< -3&&(!alt||events16Folk[1].pace>0),"exit and curtain");
                    yield return PictureCampus124(g,q.Id+(alt?"-B":"-A"));
                    AdvanceCampus124(g,final,13.8f);
                    CheckValley127(events16LiveOn&&!events16MarkOn&&events16Play>=30&&events16Play<120&&
                        events16Say==linesValley127[k-56][alt?7:5].text,"last line and duration");
                    AdvanceCampus124(g,-1);
                    int expected=k==56?(alt?24:22):k==57?(alt?19:17):(alt?22:20);
                    CheckValley127(!events16LiveOn&&Done84(k)&&g.StreetCash-before==expected&&
                        !q.Visible&&events16PropN==0&&events16Near=="","cleanup and award");
                    Forget84();Load84();
                    CheckValley127(Done84(k)&&Events20TooSoon(k)&&g.StreetCash-before==expected&&
                        Events16Reward(k,alt?Prize.Answer2:Prize.Answer1,876,null)==expected&&q.Reward(Prize.None,1)==0,"saved and server amount");
                }
            }
            Events16Clear("fresh");Homecoming.U4Save.Set(Quest84Key,saved);
            Forget84();Load84();g.StreetPay(cash-g.StreetCash,"valley probe");Events16SetRep(rep);
            Debug.Log($"PROBE {(valley127Failures==0?"PASS":"FAIL")} valley127 failures={valley127Failures}");
            Application.Quit(valley127Failures==0?0:3);
        }
    }
}
#endif
