#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Keep the flag with its driver so this lane doesn't edit PlayCheck.
        static Homecoming(){
            var names=ownTests;
            System.Array.Resize(ref names,names.Length+1);
            names[names.Length-1]="-pond84Probe";
            ownTests=names;
        }
        internal void SetupPond84(bool pair){
            testThrottle=false;
            move10Known=move10On=swim21Known=swim21Live=true;
            Directory.CreateDirectory(TestFolder);
            if(!pair)return;
            // pair.sh also selects the long mission driver. Only this probe drives the players.
            if(Valley.Has("-coop16Probe")){
                StopAllCoroutines();
                if(Valley.Has("-coop16Join")&&coop16==null)Coop16JoinTyped();
            }
        }
        internal bool PairPond84=>coop16On&&coop16.Count>=2;
        internal IEnumerator SyncPond84(int n)=>Coop16Stage(n,15);
        internal IEnumerator VisitPond84(Vector2 at)=>Swim21Visit(at);
        internal void StandPond84(Vector2 at,Vector2 look){
            walking=true;
            Move10Put(at,WorldData.Heading(look-at));
            if(town.Swim21Surface(at,out float h)&&h-data.Height(at)>=1.2f){
                swim21Surf=h;m10Y=h-Swim21Body;Swim21Enter(0);
            }
            Pose(1);
        }
        internal Vector3 ScreenPond84(Vector3 p)=>lens.WorldToViewportPoint(p);
        internal IEnumerator PicturePond84(string name)=>Shot("pond84-"+name);
    }

    public sealed partial class Events16Host
    {
        int failuresPond84;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ProbePond84(){
            if(!Valley.Probe("-pond84Probe"))return;
            Events16Boot();
            Live.events16Probe=true;
            Live.StartCoroutine(Live.RunPond84());
        }
        void CheckPond84(bool ok,string what,float a,float b){
            if(!ok)failuresPond84++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} pond84 {what} {a:F3} {b:F3}");
        }
        IEnumerator SnapPond84(Homecoming g,string name,int folk=0){
            for(int i=0;i<5;i++)yield return null;
            yield return new WaitForEndOfFrame();
            bool seen=g.RigPond84(folk,out _,out var head);
            var screen=seen?g.ScreenPond84(head.position):Vector3.zero;
            CheckPond84(seen&&screen.z>0&&screen.x>.03f&&screen.x<.97f&&screen.y>.02f&&screen.y<.98f,
                name+" head in view",screen.x,screen.y);
            yield return g.PicturePond84(name);
        }
        IEnumerator RunPond84(){
            float start=Time.realtimeSinceStartup;
            while((!events16Ready||!events16Game.Events16FolkReady)&&Time.realtimeSinceStartup-start<90)yield return null;
            if(!events16Ready||!events16Game.Events16FolkReady){
                CheckPond84(false,"cast ready",0,1);Application.Quit(3);yield break;
            }
            var g=events16Game;
            bool pair=Valley.Has("-coop16Host")||Valley.Has("-coop16Join");
            yield return null;yield return null;
            g.SetupPond84(pair);
            g.StreetPay(850,"probe");
            Forget84();
            if(pair)yield return PairRunPond84(g);
            else for(int kind=20;kind<=24;kind++){
                var q=(StoryPond84)Quest84Of(kind);
                yield return g.VisitPond84(q.ProbeCenter);
                if(!q.ProbePlace(g,out var at,out var face)){
                    CheckPond84(false,q.Id+" safe course",at.x,at.y);continue;
                }
                CheckPond84(!Closed84(kind),q.Id+" prerequisite",kind,kind-1);
                for(int run=kind<22?-1:0;run<=(kind==20?1:2);run++){
                    if(run==2)done84.Remove(q.Id);
                    g.StandPond84(at+WorldData.Direction(face)*3,at);
                    bool began=Events16Begin(g,kind,at,face,true);
                    forced84=false;
                    CheckPond84(began&&events16MarkOn,q.Id+" at start",at.x,at.y);
                    if(!began)break;
                    if(run==0)yield return SnapPond84(g,q.Id+"-meet");
                    int before=g.StreetCash;
                    Events16Help(g);
                    if(kind==20)Events20Answer(g,1);
                    CheckPond84(events16Joined&&g.StreetCash==before-(kind<=21?100:0),q.Id+" joined",before,g.StreetCash);
                    yield return TurnPond84(g,kind,run,q.Id);
                    string suffix=run<0?"cheat":run==0?"fail":run==1?"win":kind==21?"dodge":"mean";
                    CheckPond84(events16Phase==31&&!events16MarkOn,q.Id+" "+suffix,events16Phase,31);
                    yield return null;
                    CheckPond84(events16SayLeft>0&&events16Who.StartsWith(run<=0?"Failed":"Done"),q.Id+" visible result",events16SayLeft,0);
                    yield return g.PicturePond84(q.Id+"-"+suffix);
                    for(int i=0;i<110&&events16LiveOn;i++)Events16LiveTick(g,.05f);
                    int expected=run<=0?(kind<=21?-100:0):kind switch {
                        22=>run==1?75:25,23=>run==1?90:35,24=>run==1?80:15,_=>100};
                    CheckPond84(!events16LiveOn&&g.StreetCash-before==expected,q.Id+" one payout",g.StreetCash-before,expected);
                    if(events16LiveOn)Events16Clear("probe");
                    Save84();Forget84();Load84();
                    if(run<=0){
                        CheckPond84(!Done84(kind)&&Wait84(kind)>1190&&Events20TooSoon(kind),q.Id+" reload cooldown",Wait84(kind),1200);
                        events20LastAt[kind]-=1201;
                        CheckPond84(!Events20TooSoon(kind),q.Id+" retry",Wait84(kind),0);
                    }else{
                        events20LastAt[kind]-=1201;
                        CheckPond84(Done84(kind)&&Events20TooSoon(kind)&&g.StreetCash==before+expected,q.Id+" settled after reload",g.StreetCash-before,expected);
                    }
                }
            }
            CheckPond84(Time.realtimeSinceStartup-start<470,"seconds",Time.realtimeSinceStartup-start,470);
            Application.Quit(failuresPond84==0?0:3);
        }
        IEnumerator TurnPond84(Homecoming g,int kind,int run,string id){
            var goal=events16Goal;
            var start=events16At;
            Vector2 Lead()=>events16Folk[0].at;
            void Step(int n){
                for(int i=0;i<n&&events16Phase!=31&&events16LiveOn;i++)Events16LiveTick(g,.05f);
            }
            if(kind<=21){
                var edge=events16Home;var dir=(goal-edge).normalized;
                g.StandPond84(edge,goal);
                for(int i=0;i<260&&events16Phase==1;i++)Step(1);
                CheckPond84(events16Phase==2&&events16Say.StartsWith("Three"),id+" count before GO",events16Phase,2);
                Step(45);
                CheckPond84(events16Phase==3,id+" after GO",events16Phase,3);
                if(run<0){
                    g.StandPond84(edge-dir*9,goal);
                    Step(1);
                    CheckPond84(events16Say.Contains("not swimming"),id+" course cut",events16Phase,31);
                    yield break;
                }
                g.StandPond84(edge+dir*12,goal);
                if(run==2){
                    Vector2 left=new(dir.y,-dir.x);
                    for(int i=-5;i<=5;i++){
                        g.StandPond84(events16Folk[3].at+left*3+dir*i,goal);
                        Step(10);
                    }
                    CheckPond84(events16Phase==3&&events16Folk[3].act84==6,"dodge snorkel",events16Phase,3);
                    g.StandPond84(goal-dir,goal);Step(2);
                    yield break;
                }
                for(int i=0;i<1800&&events16Phase==3;i++){
                    if(i%10==0){
                        var step=Vector2.Dot(Lead()-edge,dir);
                        g.StandPond84(edge+dir*Mathf.Max(12,step-2),goal);
                    }
                    Step(1);
                    if(kind==20&&events16Folk[0].act84==4||kind==21&&events16Phase==4)break;
                }
                if(kind==20){
                    var was=Lead();Step(15);
                    CheckPond84(Vector2.Dot(Lead()-was,dir)<0,"wrong way",Vector2.Dot(Lead()-was,dir),0);
                    g.StandPond84(Lead()-dir*3,Lead());
                }else{
                    CheckPond84(events16Phase==4,"first grab",events16Phase,4);
                    for(int i=0;i<3;i++)Events16Help(g);
                    Step(43);
                    CheckPond84(events16Phase==5,"pulled under",events16Phase,5);
                }
                if(run==1){
                    if(kind==21){
                        g.StandPond84(events16Folk[3].at-dir*1.6f,events16Folk[3].at);
                        CheckPond84(events16Folk[3].act84==8,"second dive",events16Folk[3].act84,8);
                    }
                    yield return SnapPond84(g,id+"-turn",kind==21?3:0);
                }
                if(run==0){Step(4000);yield break;}
                if(kind==21)for(int i=0;i<3;i++)Events16Help(g);
                g.StandPond84(goal-dir,goal);Step(2);
            }else if(kind==22){
                var home=events16Home;
                g.StandPond84(home,Lead());Step(80);
                Events16Help(g);Events16Help(g);
                for(int i=0;i<2300&&events16Phase==2;i++)Step(1);
                CheckPond84(events16Phase==3,"brakes",events16Phase,3);
                g.StandPond84(Lead()-(goal-home).normalized*5,Lead());
                if(run==1)yield return SnapPond84(g,id+"-turn");
                if(run>0){
                    g.StandPond84(goal,Lead());
                    if(run==1)Events16Help(g);else Events16Alt(g);
                }
                Step(2700);
            }else if(kind==23){
                var dir=(goal-start).normalized;
                for(int i=0;i<1300&&events16Phase==1;i++){
                    if(i%10==0){g.StandPond84(Lead()+dir*5,Lead());Events16Help(g);}
                    Step(1);
                }
                CheckPond84(events16Phase==2,"dog charges",events16Phase,2);
                if(run==1)yield return SnapPond84(g,id+"-turn");
                if(run==2)Events16Alt(g);
                if(run>0)g.StandPond84(goal,Lead());
                for(int i=0;i<2100&&events16Phase!=31;i++){
                    if(run==1&&i%10==0){
                        g.StandPond84(Vector2.MoveTowards(Lead(),goal,5),Lead());
                        if(Events16Reach(g))Events16Help(g);
                    }
                    Step(1);
                }
            }else{
                g.StandPond84(goal+Vector2.right*1.6f,goal);Step(1);Events16Help(g);
                CheckPond84(events16Phase==3,"microphone",events16Phase,3);
                if(run==1){
                    yield return null;
                    var projected=g.ScreenPond84(new Vector3(goal.x,Neighborhood.Swim21PondLevel(true)+.2f,-goal.y));
                    CheckPond84(projected.z>0&&Mathf.Abs(projected.x-.5f)<.35f&&projected.y>0&&projected.y<1,
                        "recorder on screen",projected.x,projected.y);
                    yield return g.PicturePond84(id+"-turn");
                }
                g.StandPond84(start+Vector2.right*2,start);
                if(run==0)Step(3200);else if(run==1)Events16Help(g);else Events16Alt(g);
            }
        }
        IEnumerator PairRunPond84(Homecoming g){
            float until=Time.realtimeSinceStartup+100;
            while(!g.PairPond84&&Time.realtimeSinceStartup<until)yield return null;
            CheckPond84(g.PairPond84,"connected",g.PairPond84?2:1,2);
            if(!g.PairPond84)yield break;
            var q=(StoryPond84)Quest84Of(24);
            yield return g.VisitPond84(q.ProbeCenter);
            if(!q.ProbePlace(g,out var at,out var face)){CheckPond84(false,"bank",0,1);yield break;}
            for(int i=0;i<2;i++){
                bool lead=Valley.Has("-coop16Host")== (i==0);
                Forget84();
                int before=g.StreetCash;
                // Other players must be outside the unseen arrival radius on the first picture.
                g.StandPond84(at+Vector2.right*(lead?2:183),at);
                yield return new WaitForSecondsRealtime(1);
                yield return g.SyncPond84(10+i*4);
                if(lead)Events16Begin(g,24,at,face,true);
                else{
                    yield return new WaitForSecondsRealtime(2);
                    g.StandPond84(at+Vector2.right*3,at);
                }
                until=Time.realtimeSinceStartup+15;
                while(!events16LiveOn&&Time.realtimeSinceStartup<until)yield return null;
                CheckPond84(events16LiveOn&&events16Kind==24,"shared ring",events16Kind,24);
                if(!events16LiveOn)yield break;
                forced84=false;
                yield return SnapPond84(g,"ring-pair"+i);
                yield return g.SyncPond84(11+i*4);
                if(!lead&&coop29Mirror>=0)g.Coop29Assist(coop29Mirror,0,0);
                yield return new WaitForSecondsRealtime(1);
                if(lead){g.StandPond84(events16Goal,at);if(Events16Reach(g))Events16Help(g);}
                yield return new WaitForSecondsRealtime(1);
                if(!lead&&coop29Mirror>=0)g.Coop29Assist(coop29Mirror,i,0);
                until=Time.realtimeSinceStartup+12;
                while(events16LiveOn&&Time.realtimeSinceStartup<until)yield return null;
                yield return g.SyncPond84(12+i*4);
                CheckPond84(Done84(24)&&g.StreetCash-before==(i==0?80:15),"helper paid",g.StreetCash-before,i==0?80:15);
            }
        }
    }
}
#endif
