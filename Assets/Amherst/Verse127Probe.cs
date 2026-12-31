#if AMHERST_TESTS
using System.Collections;
using System.Text;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        int verse127Errors;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Verse127Probe(){
            if(!Valley.Probe("-verse127Probe"))return;
            Events16Boot();Live.events16Probe=true;
            Live.StartCoroutine(Live.Verse127Run());
        }
        void Verse127Check(bool ok,string name){
            if(!ok)verse127Errors++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} verse127 {name} phase={events16Phase} seconds={events16Play:F2}");
        }
        IEnumerator Verse127Photo(ShowVerse127 q,string name,float x,float distance){
            float until=Time.realtimeSinceStartup+12;
            while(!q.Visible124&&events16LiveOn&&Time.realtimeSinceStartup<until)yield return null;
            Verse127Check(q.Visible124&&Events16BodiesShown==2,q.Id+" "+name+" cast and mesh");
            if(!q.Visible124)yield break;
            var front=WorldData.Direction(events16Prop[0].face);
            var aim=events16At+new Vector2(-front.y,front.x)*x;
            int before=Routes124Errors;
            yield return Routes124Picture(events16Game,q.Id+"-"+name,aim,front,distance);
            Verse127Check(before==Routes124Errors,name+" view");
        }
        void Verse127Tap(ShowVerse127 q,bool help){
            var g=events16Game;
            if(help)g.coop29Helper=events16Mark;
            else g.StandPond84(events16Mark,events16At);
            try{
                int phase=events16Phase;
                Verse127Check(q.Reach(g)&&!q.HasAlt&&q.Prompt(g).Contains("{Use}"),q.Id+" tap");
                if(help)Events16Help(g);else Routes124Press(g);
                int next=events16Phase;
                Events16Help(g);Events16Alt(g);
                Verse127Check(phase!=next&&events16Phase==next&&!q.HasAlt,q.Id+" one advance");
            }finally{g.coop29Helper=null;}
        }
        IEnumerator Verse127Run(){
            float until=Time.realtimeSinceStartup+90;
            while((!events16Ready||!Events16FolkReadyNow)&&Time.realtimeSinceStartup<until)yield return null;
            if(!events16Ready||!Events16FolkReadyNow){Verse127Check(false,"startup");Application.Quit(3);yield break;}
            var g=events16Game;
            var original=Homecoming.U4Save.Get(Quest84Key);
            var savedRep=Homecoming.U4Save.Get(Events16SaveKey);
            int cash=g.StreetCash,rep=events16Rep;
            try{
                g.Routes124Setup();
                for(int k=62;k<=63;k++){
                    var q=(ShowVerse127)Quest84Of(k);
                    bool poem=k==62;
                    yield return g.VisitPond84(q.Seed);
                    bool found=false;
                    for(int i=0;i<(poem?96:512)&&!found;i+=8){
                        found=q.Survey(g,8);
                        yield return null;
                    }
                    if(!found){Verse127Check(false,q.Id+" placement");continue;}
                    q.Place(g,out var at,out float yaw);
                    var f=WorldData.Direction(yaw);
                    var district=poem?Valley.District.College:Valley.District.Campus;
                    Verse127Check(g.DistrictOf(at)==district&&(at-q.Seed).sqrMagnitude<=1600&&
                        (poem?g.TownView.Paving(at)==0:g.TownView.Paving(at)==2&&
                        Vector2.Distance(at,g.TownView.Campus124Library)>182),q.Id+" district and ground");
                    Debug.Log($"verse127 {k} at {at} library distance {Vector2.Distance(at,g.TownView.Campus124Library):F1}");
                    Verse127Check(q.Reward(Prize.None,1)==0&&q.Reward(Prize.Complete,0)==0,q.Id+" unrelated prizes");
                    for(int run=-3;run<=1;run++){
                        Events16Clear("fresh");Forget84();
                        int before=g.StreetCash;
                        bool other=run==1;
                        g.StandPond84(at+f*(other?176:4),at+f*190);
                        bool began=Events16Begin(g,k,at,yaw,!other);
                        for(int i=0;i<240&&pending49;i++)ContinueLayout49(g);
                        Verse127Check(began&&events16LiveOn&&events16Kind==k,q.Id+" offer "+run);
                        if(!events16LiveOn)continue;
                        if(run==0){
                            yield return Verse127Photo(q,"hook",0,9);
                            yield return Events128Approach(g,q.Id,f);
                        }
                        g.StandPond84(events16Mark+f,at);
                        Routes124Press(g);
                        Verse127Check(events16Joined&&events16Phase==1&&events16Limit==120,q.Id+" join");
                        if(run<0){
                            if(run==-3)Harm84(g,0,5);
                            if(run==-2)g.StandPond84(at+f*32,at);
                            if(run==-1)events16Play=119.99f;
                            Exhibits124Step(.2f);
                            Verse127Check(!events16LiveOn&&!Done84(k)&&g.StreetCash==before&&!q.Visible124,q.Id+" unpaid exit "+run);
                            continue;
                        }
                        Exhibits124Step(10,2);
                        if(!poem)Verse127Tap(q,false);
                        int ready=poem?3:4;
                        Exhibits124Step(9,ready);
                        if(!other){
                            Exhibits124Step(7,poem?8:5);
                            Verse127Check(events16Phase==(poem?8:5)&&!q.Reach(g),q.Id+" missed cue");
                            Exhibits124Step(4,ready);
                            yield return Verse127Photo(q,"retry",poem?-1.6f:2.6f,4);
                        }
                        Verse127Check(events16Phase==ready,q.Id+" cue available");
                        Verse127Tap(q,other&&!poem);
                        if(poem){
                            Exhibits124Step(7,6);
                            g.StandPond84(events16At-new Vector2(-f.y,f.x)*1.6f,at);
                            Events16Help(g);
                            Verse127Check(events16Phase==6&&!q.Reach(g),"first comma cannot count twice");
                            Verse127Tap(q,other);
                        }
                        Exhibits124Step(10,20);
                        g.StandPond84(events16Mark,at);
                        string prompt=q.Prompt(g);
                        Verse127Check(events16Phase==20&&q.HasAlt&&prompt.Contains("Hold {Use}")&&
                            !Pad16.Text(prompt).Contains("{Use}"),q.Id+" button hints");
                        Verse127Check(Encoding.UTF8.GetByteCount(events16Say+events16Who+prompt+events16GoalLine)+10<255,q.Id+" words");
                        Routes124Press(g,other);
                        Events16Alt(g);Events16Help(g);
                        Verse127Check(events16Phase==21+run&&!q.HasAlt&&!q.Reach(g),q.Id+" first choice wins");
                        Exhibits124Step(3);
                        yield return Verse127Photo(q,other?"B-turn":"A-turn",2.66f,4);
                        Exhibits124Step(5);
                        yield return Verse127Photo(q,other?"B":"A",other?0:2.7f,other?8:4);
                        Verse127Check(events16Phase==23+run&&events16SayLeft>0,q.Id+" last line");
                        if(q.Visible124){
                            if(poem)Verse127Check((events16Folk[1].at-at).sqrMagnitude>1&&
                                (Vector2.Dot(events16Folk[1].at-at,new Vector2(-f.y,f.x))<0)==other,"sit or reverse");
                            else Verse127Check(q.Shown124("Title")==other&&q.Shown124("Badge1")!=other&&
                                !q.Shown124("Hood")&&(q.Local124("Boot0").x<0)==other,"perch or parade");
                        }
                        Exhibits124Step(5);Events16Help(g);
                        int pay=poem?(other?19:17):(other?18:15);
                        Verse127Check(events16Play>=30&&events16Play<120&&!events16LiveOn&&!q.Visible124&&
                            events16Near==""&&g.StreetCash-before==pay,q.Id+" paid once "+pay);
                        if(other){
                            Forget84();Load84();
                            Verse127Check(Done84(k)&&Closed84(k),q.Id+" settled on reload");
                        }
                    }
                }
            }finally{
                g.coop29Helper=null;g.ReleaseCamera();Events16Clear("fresh");Forget84();
                Homecoming.U4Save.Set(Quest84Key,original);Load84();events16Rep=rep;
                g.StreetPay(cash-g.StreetCash,"Verse probe");
                Homecoming.U4Save.Set(Events16SaveKey,savedRep);Homecoming.U4Save.Flush();
            }
            Debug.Log($"PROBE verse127 failures={verse127Errors}");
            Application.Quit(verse127Errors==0?0:3);
        }
    }
}
#endif
