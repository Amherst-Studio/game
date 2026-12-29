#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// -events16Probe: plays four kinds with scripted hops, wins one way and fails another,
// then checks cash, reputation, prompts, bodies, meshes, and that people and markers are gone.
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

        // The game's own seconds, which are longer than real ones on a busy PC. Real ones while a page is open.
        static float events16ProbeClock;

        void Update(){
            events16ProbeClock+=Valley.Dt>0?Valley.Dt:Time.unscaledDeltaTime;
            if(events16ProbeDone)return;
            var game=Homecoming.Game;
            var host=Events16Host.Live;
            // Start the setup budget once the game can actually load events.
            if(game==null||!game.Events16Alive)return;
            if(host==null||!host.Events16ReadyNow||!host.Events16FolkReadyNow){
                events16ProbeWait+=Time.unscaledDeltaTime;
                if(events16ProbeWait<24f)return;
                events16ProbeDone=true;
                Debug.Log("PROBE FAIL events16 host or folk bodies unavailable after startup");
                Application.Quit(3);
                return;
            }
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

            Line(host.Events16FolkReadyNow,"folk bodies loaded",(host.Events16FolkReadyNow?1:0)+" 1");
            int crateN=host.Events16CrateMesh!=null?host.Events16CrateMesh.vertexCount:0;
            int bagN=host.Events16BagMesh!=null?host.Events16BagMesh.vertexCount:0;
            int dogN=host.Events16DogMesh!=null?host.Events16DogMesh.vertexCount:0;
            int legN=host.Events16DogLegMesh!=null?host.Events16DogLegMesh.vertexCount:0;
            Line(crateN>80,"crate has slats and apples",crateN+" 80");
            Line(bagN>60,"bag is rounded with a strap",bagN+" 60");
            Line(dogN>80&&legN>20,"dog has a body and legs",dogN+" "+legN);
            Line(host.Events16CrateMesh!=null&&host.Events16CrateMesh.subMeshCount>=2,"crate apples sit apart",
                (host.Events16CrateMesh!=null?host.Events16CrateMesh.subMeshCount:0)+" 2");
            Line(host.Events16DogMesh!=null&&host.Events16DogMesh.subMeshCount>=2,"dog has two coat colours",
                (host.Events16DogMesh!=null?host.Events16DogMesh.subMeshCount:0)+" 2");
            float crateDot=0,bagDot=0,dogDot=0;
            bool crateOut=Events16Host.Events16Outward(host.Events16CrateMesh,0,out crateDot);
            bool bagOut=Events16Host.Events16Outward(host.Events16BagMesh,0,out bagDot);
            bool dogOut=Events16Host.Events16Outward(host.Events16DogMesh,0,out dogDot);
            Line(crateOut,"crate faces out",crateDot.ToString("0.00")+" 0");
            Line(bagOut,"bag faces out",bagDot.ToString("0.00")+" 0");
            Line(dogOut,"dog faces out",dogDot.ToString("0.00")+" 0");

            yield return Events16ProbeBagWin(game,host,Line);
            yield return Events16ProbeBagFail(game,host,Line);
            yield return Events16ProbeWalletReturn(game,host,Line);
            yield return Events16ProbeWalletKeep(game,host,Line);
            yield return Events16ProbeCratesWin(game,host,Line);
            yield return Events16ProbeCratesFail(game,host,Line);
            yield return Events16ProbeStudentWin(game,host,Line);
            yield return Events16ProbeStudentFail(game,host,Line);
            yield return Events16ProbeDogBodies(game,host,Line);
            yield return Events16ProbeTaxi(game,host,Line);
            yield return Events16ProbeSprint(game,host,Line);
            yield return Events16ProbeFarStudent(game,host,Line);
            yield return Events16ProbeLateOnFoot(game,host,Line);
            Events16ProbeQuiz(game,host,Line);
            yield return Events16ProbeGuide(game,host,Line);
            Events16ProbeMoney(game,host,Line);
            yield return Events16ProbeWalls(game,host,Line);
            yield return Events16ProbeLeaks(host,Line);

            Line(fails==0,"events probe",fails+" 0");
            Application.Quit();
        }

        void Events16ProbeMoney(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            game.StreetPay(-game.StreetCash,"probe");
            game.StreetPay(3,"probe");
            bool paid=host.Events16Pay(game,-4,"probe");
            line(!paid&&game.StreetCash==3,"no paying with too little",(paid?1:0)+" "+game.StreetCash);
        }

        // A walker sent straight at a house must never get inside it.
        IEnumerator Events16ProbeWalls(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            var cell=WorldData.Cell(game.Events16Player);
            int tried=0,inside=0;
            for(int ox=-1;ox<=1;ox++)for(int oy=-1;oy<=1;oy++){
                var houses=game.TownView.Houses(cell+new Vector2Int(ox,oy));
                if(houses==null)continue;
                for(int h=0;h<houses.Count&&tried<12;h++){
                    var to=houses[h].center;
                    if(!game.Events16Indoors(to))continue;
                    for(int k=0;k<8;k++){
                        var at=to+WorldData.Direction(k*Mathf.PI*.25f)*22f;
                        if(!game.Events16Resident(at)||!game.Events16Clear(at))continue;
                        float face=0;tried++;
                        for(int step=0;step<300;step++){
                            host.Events16Walk(game,ref at,ref face,to,3.6f,.05f);
                            if(game.Events16Indoors(at)){inside++;break;}
                        }
                        break;
                    }
                }
                yield return null;
            }
            line(tried>0&&inside==0,"nobody walks into a house",tried+" "+inside);
        }

        // Starting over, as a reload does, must not leave meshes behind.
        IEnumerator Events16ProbeLeaks(Events16Host host,System.Action<bool,string,string> line){
            int Count(){int n=0;foreach(var m in Resources.FindObjectsOfTypeAll<Mesh>())if(m.name.StartsWith("events16",System.StringComparison.Ordinal))n++;return n;}
            yield return null;
            int before=Count();
            host.Events16Restart();
            yield return null;
            yield return null;
            yield return null;
            int after=Count();
            line(before>0&&after==before,"a restart leaks no meshes",before+" "+after);
        }

        IEnumerator Events16ProbeStart(Homecoming game,Events16Host host,int kind,System.Action<bool,string,string> line,string tag){
            host.Events16Clear("probe");
            yield return null;
            if(!host.Events16ForceSpot(game,out var spot,out var face)){
                spot=game.Events16Player+WorldData.Direction(game.Events16Heading)*80f;
                face=game.Events16Heading;
            }
            bool began=host.Events16Begin(game,kind,spot,face,true);
            yield return null;
            yield return null;
            line(began&&host.Events16Active&&host.Events16KindNow==kind,tag+" start",(host.Events16Active?1:0)+" "+host.Events16KindNow);
            Events16Host.Events16Marks(events16ProbeMarks);
            line(events16ProbeMarks.Count>0,tag+" marker",events16ProbeMarks.Count+" 0");
            line(host.Events16PeopleLive>0,tag+" people",host.Events16PeopleLive+" 0");
        }

        IEnumerator Events16ProbeTap(Events16Host host){
            host.Events16ProbeHold(true);
            host.Events16ProbePress();
            yield return null;
            yield return null;
            host.Events16ProbeHold(false);
            yield return null;
        }

        IEnumerator Events16ProbeHoldAlt(Events16Host host){
            host.Events16ProbeHold(true);
            host.Events16ProbePress();
            float began=events16ProbeClock;
            while(events16ProbeClock-began<.75f)yield return null;
            host.Events16ProbeHold(false);
            yield return null;
            yield return null;
        }

        IEnumerator Events16ProbeHop(Homecoming game,Vector2 to,bool foot,float limit){
            float began=events16ProbeClock;
            while((game.Events16Player-to).sqrMagnitude>1.6f*1.6f&&events16ProbeClock-began<limit){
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

        IEnumerator Events16ProbeGone(Events16Host host,System.Action<bool,string,string> line,string tag,bool said=true){
            yield return null;
            yield return null;
            if(said)line(host.Events16SayShowing,tag+" says how it ended",(host.Events16SayShowing?1:0)+" '"+host.Events16SayNow+"'");
            Events16Host.Events16Marks(events16ProbeMarks);
            line(!host.Events16Active,tag+" ended",(host.Events16Active?1:0)+" 0");
            line(host.Events16PeopleLive==0,tag+" people gone",host.Events16PeopleLive+" 0");
            line(host.Events16BodiesShown==0,tag+" bodies gone",host.Events16BodiesShown+" 0");
            line(events16ProbeMarks.Count==0,tag+" markers gone",events16ProbeMarks.Count+" 0");
        }

        IEnumerator Events16ProbeBagWin(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Bag,line,"bag win");
            yield return Events16ProbeHop(game,host.Events16MarkNow,true,12f);
            yield return null;
            yield return null;
            string prompt=host.Events16NearNow??"";
            line(Pad16.Text(prompt).StartsWith(Pad16.Text("{Use} "),System.StringComparison.Ordinal),"bag prompt shows the use button",prompt.Length+" 0");
            line(host.Events16BodiesShown>=2,"bag shows real bodies",host.Events16BodiesShown+" 2");
            yield return Events16ProbeTap(host);
            line(host.Events16JoinedNow,"bag joined with E",(host.Events16JoinedNow?1:0)+" 1");
            float began=events16ProbeClock;
            while(host.Events16Active&&host.Events16PhaseNow<2&&events16ProbeClock-began<16f){
                int thief=host.Events16FindFolk(1);
                if(thief>=0)yield return Events16ProbeHop(game,host.Events16FolkAt(thief),true,1.2f);
                else yield return null;
            }
            line(host.Events16PhaseNow>=2,"bag caught",host.Events16PhaseNow+" 2");
            yield return Events16ProbeWait(4f);      // standing over the thief, past the last catch line
            line(!host.Events16SayShowing,"catch lines are not repeated",host.Events16SayNow);
            float off=Vector2.Distance(host.Events16MarkNow,host.Events16GoalNow);
            line(host.Events16PhaseNow==2&&off<.1f,"the arrow points at the owner after the catch",off+" 0");
            int victim=host.Events16FindFolk(0);
            if(victim>=0)yield return Events16ProbeHop(game,host.Events16FolkAt(victim),true,10f);
            yield return null;
            prompt=host.Events16NearNow??"";
            line(Pad16.Text(prompt).Contains("hold "+Pad16.Text("{Use}")),"bag return prompt says hold",prompt.Length+" 0");
            yield return Events16ProbeTap(host);
            yield return null;
            line(game.StreetCash>cash,"bag returned cash",game.StreetCash+" "+cash);
            line(host.Events16RepNow>rep,"bag returned reputation",host.Events16RepNow+" "+rep);
            yield return Events16ProbeShot("ending");
            yield return Events16ProbeGone(host,line,"bag win");
        }

        IEnumerator Events16ProbeBagFail(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Bag,line,"bag fail");
            yield return Events16ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return Events16ProbeTap(host);
            var away=game.Events16Player+WorldData.Direction(game.Events16Heading)*340f;
            yield return Events16ProbeHop(game,away,true,16f);
            float began=events16ProbeClock;
            while(host.Events16Active&&events16ProbeClock-began<4f)yield return null;
            line(game.StreetCash==cash,"bag left cash",game.StreetCash+" "+cash);
            line(host.Events16RepNow<=rep,"bag left reputation",host.Events16RepNow+" "+rep);
            yield return Events16ProbeGone(host,line,"bag fail");
        }

        IEnumerator Events16ProbeWalletReturn(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Wallet,line,"wallet return");
            yield return Events16ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return Events16ProbeTap(host);
            yield return null;
            line(host.Events16PhaseNow>=2,"wallet picked",host.Events16PhaseNow+" 2");
            yield return Events16ProbeHop(game,host.Events16GoalNow,true,14f);
            yield return null;
            string prompt=host.Events16NearNow??"";
            line(Pad16.Text(prompt).Contains("hold "+Pad16.Text("{Use}")),"wallet prompt says hold",prompt.Length+" 0");
            yield return Events16ProbeTap(host);
            yield return null;
            line(game.StreetCash>cash,"wallet returned cash",game.StreetCash+" "+cash);
            line(host.Events16RepNow>rep,"wallet returned reputation",host.Events16RepNow+" "+rep);
            yield return Events16ProbeGone(host,line,"wallet return");
        }

        IEnumerator Events16ProbeWalletKeep(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Wallet,line,"wallet keep");
            yield return Events16ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return Events16ProbeTap(host);
            yield return null;
            yield return Events16ProbeHoldAlt(host);
            yield return null;
            line(game.StreetCash>cash,"wallet kept cash",game.StreetCash+" "+cash);
            line(host.Events16RepNow<rep,"wallet kept reputation",host.Events16RepNow+" "+rep);
            yield return Events16ProbeGone(host,line,"wallet keep");
        }

        IEnumerator Events16ProbeCratesWin(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Crates,line,"crates win");
            yield return Events16ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return null;
            yield return null;
            line(host.Events16BodiesShown>=1,"crates farmer is a real body",host.Events16BodiesShown+" 1");
            yield return Events16ProbeTap(host);
            float began=events16ProbeClock;
            while(host.Events16Active&&host.Events16GotNow<6&&events16ProbeClock-began<18f){
                if(!host.Events16NextCrate(out var crate))break;
                yield return Events16ProbeHop(game,crate,true,4f);
                yield return Events16ProbeTap(host);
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
            yield return Events16ProbeTap(host);
            var away=game.Events16Player+WorldData.Direction(game.Events16Heading)*16f;
            yield return Events16ProbeHop(game,away,true,6f);
            host.Events16RushCars();
            float began=events16ProbeClock;
            while(host.Events16Active&&events16ProbeClock-began<12f)yield return null;
            line(game.StreetCash<=cash+12,"crates lost cash",game.StreetCash+" "+cash);
            line(host.Events16GotNow<6,"crates not all saved",host.Events16GotNow+" 6");
            yield return Events16ProbeGone(host,line,"crates fail");
        }

        IEnumerator Events16ProbeStudentWin(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int cash=game.StreetCash,rep=host.Events16RepNow;
            yield return Events16ProbeStart(game,host,Events16Host.Events16Student,line,"student win");
            if(game.Events16Walking)game.Events16Board();
            yield return Events16ProbeHop(game,host.Events16MarkNow,false,10f);
            yield return Events16ProbeTap(host);
            yield return null;
            line(host.Events16JoinedNow,"student aboard",(host.Events16JoinedNow?1:0)+" 1");
            yield return Events16ProbeHop(game,host.Events16GoalNow,false,28f);
            float began=events16ProbeClock;
            while(host.Events16Active&&events16ProbeClock-began<3f){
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
            yield return Events16ProbeTap(host);
            host.Events16CutClock(.4f);
            float began=events16ProbeClock;
            while(host.Events16Active&&events16ProbeClock-began<4f)yield return null;
            line(game.StreetCash==cash,"student late cash",game.StreetCash+" "+cash);
            line(host.Events16RepNow<=rep,"student late reputation",host.Events16RepNow+" "+rep);
            yield return Events16ProbeGone(host,line,"student fail");
        }

        IEnumerator Events16ProbeDogBodies(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            yield return Events16ProbeStart(game,host,Events16Host.Events16Dog,line,"dog look");
            yield return Events16ProbeHop(game,host.Events16HomeNow,true,10f);
            yield return null;
            yield return null;
            line(host.Events16BodiesShown>=1,"dog owner is a real body",host.Events16BodiesShown+" 1");
            int dog=host.Events16FindFolk(4);
            line(dog>=0,"dog is present",dog+" 0");
            host.Events16Clear("probe");
            yield return Events16ProbeGone(host,line,"dog look",false);
        }

        IEnumerator Events16ProbeShot(string name){
            yield return new WaitForEndOfFrame();
            string dir=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(dir))ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir,name+".png"));
            yield return null;
        }

        IEnumerator Events16ProbeWait(float seconds){
            float began=events16ProbeClock;
            while(events16ProbeClock-began<seconds)yield return null;
        }

        // The fare gets out and runs. Sitting in the car must not count as catching them.
        IEnumerator Events16ProbeTaxi(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            yield return Events16ProbeStart(game,host,Events16Host.Events16Taxi,line,"taxi");
            if(game.Events16Walking)game.Events16Board();
            yield return Events16ProbeHop(game,host.Events16MarkNow,false,10f);
            yield return Events16ProbeTap(host);
            line(host.Events16JoinedNow,"taxi fare aboard",(host.Events16JoinedNow?1:0)+" 1");
            int cash=game.StreetCash;
            yield return Events16ProbeWait(12f);
            float gap=Vector2.Distance(game.Events16Player,host.Events16MarkNow);
            line(host.Events16Active&&host.Events16PhaseNow==2&&game.StreetCash==cash,"taxi runaway is not caught by sitting still",host.Events16PhaseNow+" cash "+(game.StreetCash-cash));
            line(gap>8f,"taxi runaway gets away",gap+" 8");
            float began=events16ProbeClock;
            while(host.Events16Active&&events16ProbeClock-began<12f){
                int fare=host.Events16FindFolk(0);
                if(fare>=0)yield return Events16ProbeHop(game,host.Events16FolkAt(fare),true,1.2f);
                else yield return null;
            }
            line(game.StreetCash>cash,"taxi fare caught on foot pays",game.StreetCash+" "+cash);
            yield return Events16ProbeGone(host,line,"taxi");
        }

        // A foot race joined on foot and finished by car is forfeit.
        IEnumerator Events16ProbeSprint(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            game.Events16OnFoot();
            yield return Events16ProbeStart(game,host,Events16Host.Events16Sprint,line,"sprint");
            yield return Events16ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return Events16ProbeTap(host);
            line(host.Events16JoinedNow&&host.Events16PhaseNow==1,"sprint bet taken",host.Events16PhaseNow+" 1");
            int cash=game.StreetCash;
            game.Events16Board();
            line(!game.Events16Walking,"sprint got in the car",(game.Events16Walking?1:0)+" 0");
            game.Teleport(host.Events16CornerNow,game.Events16Heading);
            yield return null;
            line(game.StreetCash==cash,"sprint cannot be driven",game.StreetCash+" "+cash);
            yield return Events16ProbeGone(host,line,"sprint");
        }

        // The case that could not be won: a student picked up in the Commercial district.
        IEnumerator Events16ProbeFarStudent(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            var back=game.Events16Player;
            var far=new Vector2(-2689f,3491f);
            host.Events16Clear("probe");
            game.Teleport(far,0);
            for(float t=0;t<20f&&!game.Events16Resident(far);t+=Time.unscaledDeltaTime)yield return null;
            if(game.Events16Walking)game.Events16Board();
            bool began=host.Events16Begin(game,Events16Host.Events16Student,game.Events16Player,0,true);
            host.Events16Help(game);
            float way=Vector2.Distance(game.Events16Player,host.Events16GoalNow);
            line(began&&way>2000f&&host.Events16LimitNow>=way/15f,"far student has time to get there",way+" m in "+host.Events16LimitNow+" s");
            host.Events16Clear("probe");
            game.Teleport(back,0);
            for(float t=0;t<20f&&!game.Events16Resident(back);t+=Time.unscaledDeltaTime)yield return null;
            yield return null;
        }

        void Events16ProbeQuiz(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            int asked=host.Events16QuizCheck(game,out int bad);
            host.Events16Clear("probe");
            line(asked>20&&bad==0,"quiz offers three different directions",bad+" bad of "+asked);
        }

        // A driver waiting for a ride gives up also while the player is out of the car.
        IEnumerator Events16ProbeLateOnFoot(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            if(game.Events16Walking)game.Events16Board();
            yield return Events16ProbeStart(game,host,Events16Host.Events16Stranded,line,"stranded late");
            yield return Events16ProbeHop(game,host.Events16MarkNow,false,10f);
            yield return Events16ProbeTap(host);
            line(host.Events16JoinedNow,"stranded driver aboard",(host.Events16JoinedNow?1:0)+" 1");
            game.Events16OnFoot();
            host.Events16CutClock(.4f);
            float began=events16ProbeClock;
            while(host.Events16Active&&events16ProbeClock-began<4f)yield return null;
            line(game.Events16Walking&&!host.Events16Active,"a ride runs out of time on foot",(host.Events16Active?1:0)+" 0");
            yield return Events16ProbeGone(host,line,"stranded late");
        }

        // A far goal shows on the minimap, and the goal line says how far and which way.
        IEnumerator Events16ProbeGuide(Homecoming game,Events16Host host,System.Action<bool,string,string> line){
            if(game.Events16Walking)game.Events16Board();
            yield return Events16ProbeStart(game,host,Events16Host.Events16Stranded,line,"guide");
            game.Events16MapDrawn=0;
            game.Events16ProbeMap(host.Events16MarkNow);
            yield return Events16ProbeWait(.6f);
            line(game.Events16MapDrawn>0,"goal is on the full map",game.Events16MapDrawn+" 1");
            yield return Events16ProbeShot("map-goal");
            game.Events16ProbeMap(null);
            yield return null;
            yield return Events16ProbeHop(game,host.Events16MarkNow,false,10f);
            yield return Events16ProbeTap(host);
            yield return Events16ProbeWait(3f);
            line(Radar15.Events16ProbeMarked(host.Events16MarkNow),"goal is on the minimap","0 1");
            string goal=host.Events16GoalShown;
            line(goal.StartsWith("Repair yard",System.StringComparison.Ordinal)&&(goal.Contains(" mi ")||goal.Contains(" ft ")),"goal line gives distance and direction",goal);
            yield return Events16ProbeShot("goal");
            host.Events16Clear("probe");
            yield return null;
        }
    }

    public sealed partial class Homecoming
    {
        internal void Events16ProbeMap(Vector2? at){
            if(at.HasValue){OpenMap();mapCenter=at.Value;}else page=0;
        }
    }

    public sealed partial class Radar15
    {
        internal static bool Events16ProbeMarked(Vector2 at){
            var g=Homecoming.Game;
            if(radar15Live!=null&&g!=null)foreach(var m in g.marks31)
                if(m.kind==Kind31.Event&&g.Visible31(m)&&(m.at-at).sqrMagnitude<1f)return true;
            return false;
        }
    }

    public sealed partial class Events16Host
    {
        internal bool Events16ReadyNow=>events16Ready;
        internal void Events16Restart(){events16Ready=false;}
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
        internal float Events16LimitNow=>events16Limit;
        internal int Events16QuizCheck(Homecoming game,out int bad){
            bad=0;int asked=0;
            var data=game.TownData;
            var here=game.Events16Player;
            int n=data.stops.Length;
            for(int k=0;k<n;k++)for(int q=0;q<3;q++){
                events16Kind=Events16Visitor;events16Ask=q;
                for(int i=0;i<3;i++)events16Stop[i]=(k+i)%n;
                Events16AskNext(game);
                asked++;
                string[] shown={events16Ask0,events16Ask1,events16Ask2};
                string want=Events16Where(here,data.stops[events16Stop[q]].position);
                if(shown[0]==shown[1]||shown[0]==shown[2]||shown[1]==shown[2]||shown[events16Got]!=want)bad++;
            }
            return asked;
        }
        internal void Events16CutClock(float left){
            events16Limit=events16Play+Mathf.Max(.2f,left);
        }
    }
}
#endif
