using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// -events16Probe: plays four kinds with scripted hops, wins one way and fails another,
// then checks cash, reputation, and that people and markers are gone.
namespace Amherst
{
    [DefaultExecutionOrder(140)]
    public sealed class Events16Probe:MonoBehaviour
    {
        static Events16Probe events16ProbeLive;
        bool events16ProbeDone;
        float events16ProbeWait;
        readonly List<Vector2> events16ProbeMarks=new List<Vector2>(8);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Events16ProbeBoot(){
            if(!Valley.Has("-events16Probe")||events16ProbeLive!=null)return;
            var go=new GameObject("events probe");
            DontDestroyOnLoad(go);
            events16ProbeLive=go.AddComponent<Events16Probe>();
        }

        void Update(){
            if(events16ProbeDone)return;
            events16ProbeWait+=Time.unscaledDeltaTime;
            var game=Homecoming.Game;
            var host=Events16Host.Live;
            if((game==null||!game.Events16Alive||host==null||!host.Events16ReadyNow)&&events16ProbeWait<24f)return;
            events16ProbeDone=true;
            StartCoroutine(Events16ProbeRun(game,host));
        }

        IEnumerator Events16ProbeRun(Homecoming game,Events16Host host){
            int fails=0;
            void Line(bool pass,string what,string numbers){
                if(pass)Debug.Log("PROBE PASS "+what);
                else{fails++;Debug.Log("PROBE FAIL "+what+" "+numbers);}
            }
            if(game==null||host==null){
                Debug.Log("PROBE FAIL events boot 0 1");
                Application.Quit();
                yield break;
            }
            game.StreetPay(400,"probe");
            host.Events16SetRep(0);

            Line(Events16Host.Events16KindCount==10,"ten kinds",Events16Host.Events16KindCount+" 10");
            int townMusic=Events16Host.Events16Weight(Events16Host.Events16Music,0,14f,0,0);
            int farmMusic=Events16Host.Events16Weight(Events16Host.Events16Music,3,14f,0,0);
            Line(townMusic>0&&farmMusic==0,"musician fits town not farm",townMusic+" "+farmMusic);
            int farmCrates=Events16Host.Events16Weight(Events16Host.Events16Crates,3,11f,0,0);
            int townCrates=Events16Host.Events16Weight(Events16Host.Events16Crates,0,11f,0,0);
            Line(farmCrates>0&&townCrates==0,"crates fit farm",farmCrates+" "+townCrates);
            int wetRide=Events16Host.Events16Weight(Events16Host.Events16Stranded,2,10f,2,0);
            int dryRide=Events16Host.Events16Weight(Events16Host.Events16Stranded,2,10f,0,0);
            Line(wetRide>dryRide,"stranded more in rain",wetRide+" "+dryRide);

            yield return Events16ProbeBagWin(game,host,Line);
            yield return Events16ProbeBagFail(game,host,Line);
            yield return Events16ProbeWalletReturn(game,host,Line);
            yield return Events16ProbeWalletKeep(game,host,Line);
            yield return Events16ProbeCratesWin(game,host,Line);
            yield return Events16ProbeCratesFail(game,host,Line);
            yield return Events16ProbeStudentWin(game,host,Line);
            yield return Events16ProbeStudentFail(game,host,Line);

            Line(fails==0,"events probe",fails+" 0");
            Application.Quit();
        }

        IEnumerator Events16ProbeStart(Homecoming game,Events16Host host,int kind,System.Action<bool,string,string> line,string tag){
            host.Events16Clear("probe");
            yield return null;
            if(!host.Events16ForceSpot(game,out var spot,out var face)){
                spot=game.Events16Player+WorldData.Direction(game.Events16Heading)*80f;
                face=game.Events16Heading;
            }
            host.Events16Begin(game,kind,spot,face,true);
            yield return null;
            line(host.Events16Active&&host.Events16KindNow==kind,tag+" start",(host.Events16Active?1:0)+" "+host.Events16KindNow);
            Events16Host.Events16Marks(events16ProbeMarks);
            line(events16ProbeMarks.Count>0,tag+" marker",events16ProbeMarks.Count+" 0");
            line(host.Events16PeopleLive>0,tag+" people",host.Events16PeopleLive+" 0");
        }

        IEnumerator Events16ProbeHop(Homecoming game,Vector2 to,bool foot,float limit){
            float began=Time.time;
            while((game.Events16Player-to).sqrMagnitude>1.6f*1.6f&&Time.time-began<limit){
                var from=game.Events16Player;
                var d=to-from;
                float dist=d.magnitude;
                float heading=dist>.05f?WorldData.Heading(d):game.Events16Heading;
                if(dist>18f)game.Teleport(from+d*(18f/dist),heading);
                else game.Teleport(to,heading);
                if((game.Events16Player-to).sqrMagnitude<=1.6f*1.6f)break;
                if(foot)game.Events16OnFoot();
                else if(game.Events16Walking)game.Events16Board();
                yield return null;
            }
            if(foot)game.Events16OnFoot();
        }

        IEnumerator Events16ProbeGone(Events16Host host,System.Action<bool,string,string> line,string tag){
            yield return null;
            yield return null;
            Events16Host.Events16Marks(events16ProbeMarks);
            line(!host.Events16Active,tag+" ended",(host.Events16Active?1:0)+" 0");
            line(host.Events16PeopleLive==0,tag+" people gone",host.Events16PeopleLive+" 0");
            line(events16ProbeMarks.Count==0,tag+" markers gone",events16ProbeMarks.Count+" 0");
        }

        IEnumerator Events16ProbeBagWin(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Bag,line,"bag win");
            yield return Events16ProbeHop(game,host.Events16MarkNow,true,12f);
            host.Events16Help(game);
            float began=Time.time;
            while(host.Events16Active&&host.Events16PhaseNow<2&&Time.time-began<16f){
                int thief=host.Events16FindFolk(1);
                if(thief>=0)yield return Events16ProbeHop(game,host.Events16FolkAt(thief),true,1.2f);
                else yield return null;
            }
            line(host.Events16PhaseNow>=2,"bag caught",host.Events16PhaseNow+" 2");
            int victim=host.Events16FindFolk(0);
            if(victim>=0)yield return Events16ProbeHop(game,host.Events16FolkAt(victim),true,10f);
            host.Events16Help(game);
            yield return null;
            line(game.StreetCash>cash,"bag returned cash",game.StreetCash+" "+cash);
            line(host.Events16RepNow>rep,"bag returned reputation",host.Events16RepNow+" "+rep);
            yield return Events16ProbeGone(host,line,"bag win");
        }

        IEnumerator Events16ProbeBagFail(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Bag,line,"bag fail");
            yield return Events16ProbeHop(game,host.Events16MarkNow,true,10f);
            host.Events16Help(game);
            var away=game.Events16Player+WorldData.Direction(game.Events16Heading)*270f;
            yield return Events16ProbeHop(game,away,true,16f);
            float began=Time.time;
            while(host.Events16Active&&Time.time-began<4f)yield return null;
            line(game.StreetCash==cash,"bag left cash",game.StreetCash+" "+cash);
            line(host.Events16RepNow<=rep,"bag left reputation",host.Events16RepNow+" "+rep);
            yield return Events16ProbeGone(host,line,"bag fail");
        }

        IEnumerator Events16ProbeWalletReturn(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Wallet,line,"wallet return");
            yield return Events16ProbeHop(game,host.Events16MarkNow,true,10f);
            host.Events16Help(game);
            yield return null;
            line(host.Events16PhaseNow>=2,"wallet picked",host.Events16PhaseNow+" 2");
            yield return Events16ProbeHop(game,host.Events16GoalNow,true,14f);
            host.Events16Help(game);
            yield return null;
            line(game.StreetCash>cash,"wallet returned cash",game.StreetCash+" "+cash);
            line(host.Events16RepNow>rep,"wallet returned reputation",host.Events16RepNow+" "+rep);
            yield return Events16ProbeGone(host,line,"wallet return");
        }

        IEnumerator Events16ProbeWalletKeep(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Wallet,line,"wallet keep");
            yield return Events16ProbeHop(game,host.Events16MarkNow,true,10f);
            host.Events16Help(game);
            yield return null;
            host.Events16Alt(game);
            yield return null;
            line(game.StreetCash>cash,"wallet kept cash",game.StreetCash+" "+cash);
            line(host.Events16RepNow<rep,"wallet kept reputation",host.Events16RepNow+" "+rep);
            yield return Events16ProbeGone(host,line,"wallet keep");
        }

        IEnumerator Events16ProbeCratesWin(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Crates,line,"crates win");
            yield return Events16ProbeHop(game,host.Events16MarkNow,true,10f);
            host.Events16Help(game);
            float began=Time.time;
            while(host.Events16Active&&host.Events16GotNow<6&&Time.time-began<18f){
                if(!host.Events16NextCrate(out var crate))break;
                yield return Events16ProbeHop(game,crate,true,4f);
                host.Events16Help(game);
                yield return null;
            }
            line(host.Events16GotNow>=6||!host.Events16Active&&game.StreetCash>cash,"crates picked",host.Events16GotNow+" 6");
            yield return null;
            line(game.StreetCash>cash,"crates paid",game.StreetCash+" "+cash);
            line(host.Events16RepNow>rep,"crates reputation",host.Events16RepNow+" "+rep);
            yield return Events16ProbeGone(host,line,"crates win");
        }

        IEnumerator Events16ProbeCratesFail(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Crates,line,"crates fail");
            yield return Events16ProbeHop(game,host.Events16MarkNow,true,10f);
            host.Events16Help(game);
            var away=game.Events16Player+WorldData.Direction(game.Events16Heading)*16f;
            yield return Events16ProbeHop(game,away,true,6f);
            host.Events16RushCars();
            float began=Time.time;
            while(host.Events16Active&&Time.time-began<12f)yield return null;
            line(game.StreetCash<=cash+12,"crates lost cash",game.StreetCash+" "+cash);
            line(host.Events16GotNow<6,"crates not all saved",host.Events16GotNow+" 6");
            yield return Events16ProbeGone(host,line,"crates fail");
        }

        IEnumerator Events16ProbeStudentWin(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Student,line,"student win");
            if(game.Events16Walking)game.Events16Board();
            yield return Events16ProbeHop(game,host.Events16MarkNow,false,10f);
            host.Events16Help(game);
            yield return null;
            line(host.Events16JoinedNow,"student aboard",(host.Events16JoinedNow?1:0)+" 1");
            yield return Events16ProbeHop(game,host.Events16GoalNow,false,28f);
            float began=Time.time;
            while(host.Events16Active&&Time.time-began<3f){
                if(game.Events16Walking)game.Events16Board();
                yield return Events16ProbeHop(game,host.Events16GoalNow,false,1f);
            }
            line(game.StreetCash>cash,"student paid",game.StreetCash+" "+cash);
            line(host.Events16RepNow>rep,"student reputation",host.Events16RepNow+" "+rep);
            yield return Events16ProbeGone(host,line,"student win");
        }

        IEnumerator Events16ProbeStudentFail(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Student,line,"student fail");
            if(game.Events16Walking)game.Events16Board();
            yield return Events16ProbeHop(game,host.Events16MarkNow,false,10f);
            host.Events16Help(game);
            host.Events16CutClock(.4f);
            float began=Time.time;
            while(host.Events16Active&&Time.time-began<4f)yield return null;
            line(game.StreetCash==cash,"student late cash",game.StreetCash+" "+cash);
            line(host.Events16RepNow<=rep,"student late reputation",host.Events16RepNow+" "+rep);
            yield return Events16ProbeGone(host,line,"student fail");
        }
    }

    public sealed partial class Events16Host
    {
        internal bool Events16ReadyNow=>events16Ready;
        internal bool Events16NextCrate(out Vector2 at){
            at=events16At;
            for(int i=0;i<Events16PropMax;i++){
                if(!events16Prop[i].on||events16Prop[i].kind!=1)continue;
                at=events16Prop[i].at;return true;
            }
            return false;
        }
        internal void Events16RushCars(){
            events16Beat=0;
            for(int i=0;i<Events16PropMax;i++)if(events16Prop[i].on&&events16Prop[i].kind==3)events16Prop[i].speed=14f;
        }
        internal void Events16CutClock(float left){
            events16Limit=events16Play+Mathf.Max(.2f,left);
        }
    }
}
