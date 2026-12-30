#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// -events20Probe: verifies The Protest and all 8 new street encounters:
// every kind starts, both/all outcomes, ignored endings, police stars suppression,
// co-op server suppression, 12-figure cap & 1-per-frame build, signs & meshes,
// 1-hour repeat cooldown, and that figures are never inside walls or vehicle lanes.
// -events20Only pictures|mugger runs that part alone (the whole probe takes ten minutes).
namespace Amherst
{
    [DefaultExecutionOrder(142)]
    public sealed class Events20Probe:MonoBehaviour
    {
        static Events20Probe events20ProbeLive;
        bool events20ProbeDone;
        float events20ProbeWait;
        static float events20ProbeClock;
        readonly List<Vector2> events20ProbeMarks=new List<Vector2>(8);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Events20ProbeBoot(){
            if(!Valley.Has("-events20Probe")||events20ProbeLive!=null)return;
            var go=new GameObject("events20 probe");
            DontDestroyOnLoad(go);
            events20ProbeLive=go.AddComponent<Events20Probe>();
        }

        void Update(){
            events20ProbeClock+=Valley.Dt>0?Valley.Dt:Time.unscaledDeltaTime;
            if(events20ProbeDone)return;
            var game=Homecoming.Game;
            var host=Events16Host.Live;
            // Start the setup budget once the game can actually load events.
            if(game==null||!game.Events16Alive)return;
            if(host==null||!host.Events16ReadyNow||!host.Events16FolkReadyNow){
                events20ProbeWait+=Time.unscaledDeltaTime;
                if(events20ProbeWait<24f)return;
                events20ProbeDone=true;
                Debug.Log("PROBE FAIL events20 host or folk bodies unavailable after startup");
                Application.Quit(3);
                return;
            }
            events20ProbeDone=true;
            StartCoroutine(Events20ProbeRun(game,host));
        }

        IEnumerator Events20ProbeRun(Homecoming game,Events16Host host){
            int fails=0;
            void Line(bool pass,string what,string numbers){
                if(pass)Debug.Log("PROBE PASS events20 "+what);
                else{fails++;Debug.Log("PROBE FAIL events20 "+what+" "+numbers);}
            }
            if(game==null||host==null){
                Debug.Log("PROBE FAIL events20 boot 0 1");
                Application.Quit(3);
                yield break;
            }
            // Stream Downtown / Town Hall / Common so protest and town streets are resident.
            var downtown=new Vector2(-385f,1620f);
            game.Teleport(downtown,0);
            for(float t=0;t<20f&&!game.Events16Resident(downtown);t+=Time.unscaledDeltaTime)yield return null;
            yield return null;

            game.StreetPay(500,"events20 probe");
            host.Events16SetRep(0);
            host.Events20ResetHistory();

            var args=Environment.GetCommandLineArgs();
            int onlyAt=Array.IndexOf(args,"-events20Only");
            string only=onlyAt>=0&&onlyAt+1<args.Length?args[onlyAt+1]:"";
            if(only=="pictures")yield return ProbePictures(game,host,Line);
            else if(only=="mugger")yield return ProbeMuggerAndKnife(game,host,Line);
            else{
            // Static & data checks.
            Line(Events16Host.Events20KindCount==10&&Events16Host.Events20TotalKinds==20+Events16Host.Quest84Count,"ten new kinds",Events16Host.Events20KindCount+" "+Events16Host.Events20TotalKinds);
            Line(Events16Host.Events20Causes.Length>=8,"at least eight protest causes",Events16Host.Events20Causes.Length+" 8");
            bool causesOk=true;
            foreach(var c in Events16Host.Events20Causes){
                if(string.IsNullOrEmpty(c.title)||c.chants==null||c.chants.Length<3||c.signs==null||c.signs.Length<4
                    ||string.IsNullOrEmpty(c.counterSign)||string.IsNullOrEmpty(c.suitPitch))causesOk=false;
            }
            Line(causesOk,"each cause has 3 chants and 4 signs",(causesOk?1:0)+" 1");
            Line(Events16Host.Events16WaitMin>=180f&&Events16Host.Events16WaitMax<=300f,"3 to 5 minute wait",Events16Host.Events16WaitMin+" "+Events16Host.Events16WaitMax);

            // 1-hour repeat cooldown check.
            host.Events20MarkPlayed(Events16Host.Events20Dent);
            Line(host.Events20TooSoon(Events16Host.Events20Dent),"repeat blocked during the wait","1 1");
            host.Events20ResetHistory();

            // Mesh outward checks.
            bool signOut=Events16Host.Events16Outward(host.Events20SignMesh,0,out float signDot);
            bool turkeyOut=Events16Host.Events16Outward(host.Events20TurkeyMesh,0,out float turkeyDot);
            bool rampOut=Events16Host.Events16Outward(host.Events20RampMesh,0,out float rampDot);
            Line(host.Events20SignMesh!=null&&host.Events20SignMesh.subMeshCount>=2&&signOut,"sign mesh valid",signDot.ToString("0.00")+" 0");
            Line(turkeyOut,"turkey mesh valid",turkeyDot.ToString("0.00")+" 0");
            Line(rampOut,"ramp mesh valid",rampDot.ToString("0.00")+" 0");

            // All 9 encounters: start, safe spots (not walls/lanes), outcomes, ignored.
            yield return ProbeProtest(game,host,Line);
            yield return ProbeDent(game,host,Line);
            yield return ProbeInfluencer(game,host,Line);
            yield return ProbeTurkey(game,host,Line);
            yield return ProbeTow(game,host,Line);
            yield return ProbeLostStudent(game,host,Line);
            yield return ProbeCousin(game,host,Line);
            yield return ProbeProposal(game,host,Line);
            yield return ProbeProphet(game,host,Line);
            yield return ProbeMuggerAndKnife(game,host,Line);

            // Police stars & co-op server checks.
            yield return ProbePoliceStars(game,host,Line);
            yield return ProbeCoopServer(game,host,Line);
            yield return ProbePictures(game,host,Line);
            yield return ProbeLeaks(host,Line);

            }

            Line(fails==0,"summary",fails+" 0");
            Debug.Log($"AMHERST events20 probe done: {fails} failed");
            Application.Quit(fails==0?0:3);
        }

        // ------------------------------------------------------------ helpers
        IEnumerator ProbeStart(Homecoming game,Events16Host host,int kind,Action<bool,string,string> line,string tag,Vector2? customSpot=null){
            host.Events16Clear("probe");
            yield return null;
            Vector2 spot;float face;
            if(customSpot.HasValue){spot=customSpot.Value;face=0;}
            else if(!host.Events16ForceSpot(game,out spot,out face)){
                spot=game.Events16Player+WorldData.Direction(game.Events16Heading)*70f;
                face=game.Events16Heading;
            }
            bool began=host.Events16Begin(game,kind,spot,face,true);
            yield return null;
            yield return null;
            line(began&&host.Events16Active&&host.Events16KindNow==kind,tag+" start",(host.Events16Active?1:0)+" "+host.Events16KindNow);
            Events16Host.Events16Marks(events20ProbeMarks);
            line(events20ProbeMarks.Count>0,tag+" marker",events20ProbeMarks.Count+" 0");
            line(host.Events20FolkCountNow>0&&host.Events20FolkCountNow<=Events16Host.Events16FolkMax,tag+" folk count",host.Events20FolkCountNow+" 12");
            CheckSafeSpots(game,host,line,tag);
        }

        void CheckSafeSpots(Homecoming game,Events16Host host,Action<bool,string,string> line,string tag){
            int walls=0,lanes=0,total=0;
            for(int i=0;i<Events16Host.Events16FolkMax;i++){
                if(!host.Events20FolkOn(i))continue;
                total++;
                var at=host.Events16FolkAt(i);
                if(game.Events16Indoors(at)||!game.Events16Clear(at))walls++;
                if(host.Events20OnRoad(game,at))lanes++;
            }
            line(total>0&&walls==0&&lanes==0,tag+" figures not in walls or lanes","walls "+walls+" lanes "+lanes+" of "+total);
        }

        IEnumerator ProbeTap(Events16Host host){
            host.Events16ProbeHold(true);
            host.Events16ProbePress();
            yield return null;
            yield return null;
            host.Events16ProbeHold(false);
            yield return null;
        }

        IEnumerator ProbeHoldAlt(Events16Host host){
            host.Events16ProbeHold(true);
            host.Events16ProbePress();
            float began=events20ProbeClock;
            while(events20ProbeClock-began<.75f)yield return null;
            host.Events16ProbeHold(false);
            yield return null;
            yield return null;
        }

        IEnumerator ProbeHop(Homecoming game,Vector2 to,bool foot,float limit){
            float began=events20ProbeClock;
            while((game.Events16Player-to).sqrMagnitude>1.8f*1.8f&&events20ProbeClock-began<limit){
                var from=game.Events16Player;
                var d=to-from;float dist=d.magnitude;
                float h=dist>.05f?WorldData.Heading(d):game.Events16Heading;
                if(dist>18f)game.Teleport(from+d*(18f/dist),h);
                else game.Teleport(to,h);
                if((game.Events16Player-to).sqrMagnitude<=1.8f*1.8f)break;
                if(foot)game.Events16OnFoot();
                else if(game.Events16Walking)game.Events16Board();
                yield return null;
            }
            if(foot)game.Events16OnFoot();
            else if(game.Events16Walking)game.Teleport(to,game.Events16Heading);
            yield return null;
        }

        IEnumerator ProbeWait(float seconds){
            float began=events20ProbeClock;
            while(events20ProbeClock-began<seconds)yield return null;
        }

        IEnumerator ProbeGone(Events16Host host,Action<bool,string,string> line,string tag,bool expectSaid=true){
            yield return null;
            yield return null;
            if(expectSaid)line(host.Events16SayShowing,tag+" closing line",(host.Events16SayShowing?1:0)+" '"+host.Events16SayNow+"'");
            Events16Host.Events16Marks(events20ProbeMarks);
            line(!host.Events16Active,tag+" ended",(host.Events16Active?1:0)+" 0");
            line(host.Events16PeopleLive==0,tag+" people gone",host.Events16PeopleLive+" 0");
            line(host.Events16BodiesShown==0,tag+" bodies gone",host.Events16BodiesShown+" 0");
            line(events20ProbeMarks.Count==0,tag+" markers gone",events20ProbeMarks.Count+" 0");
        }

        IEnumerator ProbeIgnored(Homecoming game,Events16Host host,int kind,Action<bool,string,string> line,string tag,Vector2? customSpot=null){
            yield return ProbeStart(game,host,kind,line,tag+" ignored",customSpot);
            host.Events20ProbeAdvanceAge(140f);
            yield return null;
            yield return null;
            yield return ProbeGone(host,line,tag+" ignored",true);
        }

        // ------------------------------------------------------------ pictures
        // Look at a place from another and save what is seen beside the log (play-in.sh names the folder).
        IEnumerator ProbeLook(Homecoming game,string name,Vector2 from,float high,Vector2 at,float aimHigh){
            game.HoldCamera(game.Events20ProbeAt(from,high),game.Events20ProbeAt(at,aimHigh),52);
            for(int i=0;i<4;i++)yield return null;
            yield return ProbeSnap(name);
            game.ReleaseCamera();
        }
        IEnumerator ProbeSnap(string name){
            yield return new WaitForEndOfFrame();
            string dir=Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(dir))ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir,name+".png"));
            yield return null;yield return null;
        }
        IEnumerator ProbePictures(Homecoming game,Events16Host host,Action<bool,string,string> line){
            var quiet=new Vector2(662f,-1000f);
            host.Events16Clear("probe");
            game.Teleport(quiet,0);
            for(float t=0;t<20f&&!game.Events16Resident(quiet);t+=Time.unscaledDeltaTime)yield return null;
            if(game.SidewalkNear(quiet,out var walk))game.Teleport(walk,0);
            game.Events16OnFoot();game.StreetSetStars(0);game.Mugger20SetHealth(100f);
            // The mugger from behind, as he holds the player up.
            host.Events16Begin(game,Events16Host.Events20Mugger,game.Events16Player-WorldData.Direction(game.Events16Heading)*13.5f,game.Events16Heading,true);
            yield return null;
            host.Mugger20ProbeSnapToHoldup(game);
            yield return ProbeWait(.6f);
            var man=host.Mugger20FolkPos;var to=(game.Events16Player-man).normalized;var side=new Vector2(-to.y,to.x);
            yield return ProbeLook(game,"mugger_behind",man-to*2.1f+side*.9f,1.85f,man+to*.4f,1.25f);
            yield return ProbeLook(game,"mugger_side",man+side*2.2f+to*.3f,1.5f,man,1.15f);
            host.Events16Clear("probe");
            // The knife in the player's own hand, both views.
            game.Knife20SetOwned(true);game.Knife20SetDrawn(true);game.Events16OnFoot();
            game.Events20ProbeView(false);
            yield return ProbeWait(1f);
            yield return ProbeSnap("knife_third");
            var me=game.Events16Player;var f=WorldData.Direction(game.Events16Heading);var r=new Vector2(-f.y,f.x);
            yield return ProbeLook(game,"knife_hand",me+f*1.5f+r*.8f,1.3f,me,1f);
            game.Events20ProbeView(true);
            yield return ProbeWait(1f);
            yield return ProbeSnap("knife_first");
            game.Events20ProbeView(false);
            // A slashed tire on a parked car in town.
            var town=new Vector2(-385f,1620f);
            game.Teleport(town,0);
            for(float t=0;t<20f&&!game.Events16Resident(town);t+=Time.unscaledDeltaTime)yield return null;
            yield return ProbeWait(2f);
            bool found=game.Events20ProbeWheel(out var stand,out var wheel);
            line(found,"a parked car to slash",(found?1:0)+" 1");
            if(found){
                // The whole car from the slashed side, the same view before and after, the player out of the way.
                var outward=(stand-wheel).normalized;var along=new Vector2(-outward.y,outward.x);
                game.Events20ProbeCar(wheel,out var car,out var lay);
                // Over the kerb and down onto that wheel.
                var eye=wheel+outward*2.7f+along*.5f;var clear=car+along*9f+outward*1.5f;
                game.Pad16JumpTo(clear,0);game.Events16OnFoot();game.Mugger20DismissOffer();
                yield return ProbeWait(1.5f);
                yield return ProbeLook(game,"tire_before",eye,1.35f,wheel,.3f);
                game.Pad16JumpTo(stand,WorldData.Heading(wheel-stand));game.Events16OnFoot();
                game.Knife20SetDrawn(true);
                yield return ProbeWait(.8f);
                int before=game.knife20FlatsDone;
                game.Events20CastClear();game.Events20CastTap(Key.Z);
                yield return null;
                game.Events20CastClear();
                yield return ProbeWait(1.2f);
                line(game.knife20FlatsDone>before,"Z beside a wheel flattens it",game.knife20FlatsDone+" "+before);
                game.Events20ProbeCar(wheel,out _,out var now);
                line(now.y<lay.y-.005f,"the car sinks on the cut wheel",(lay.y-now.y).ToString("0.000"));
                game.Knife20SetDrawn(false);
                game.Pad16JumpTo(clear,0);game.Events16OnFoot();game.Mugger20DismissOffer();
                yield return ProbeWait(1.5f);
                yield return ProbeLook(game,"tire_slashed",eye,1.35f,wheel,.3f);
            }
            game.Knife20SetDrawn(false);game.Knife20SetOwned(false);
        }

        // ------------------------------------------------------------ 1. The Protest
        IEnumerator ProbeProtest(Homecoming game,Events16Host host,Action<bool,string,string> line){
            var common=new Vector2(-355f,1648f);
            // Fresh cast to test 1-figure-per-frame ramp up.
            game.Events16CastDispose();
            game.Events16CastStart();
            yield return ProbeHop(game,common+new Vector2(-12f,0),true,12f);
            host.Events16Clear("probe");
            yield return null;
            bool began=host.Events16Begin(game,Events16Host.Events20Protest,common,0,true);
            yield return null;
            int firstFrame=host.Events16BodiesShown;
            line(began&&firstFrame<=1,"protest builds at most 1 figure per frame",firstFrame+" 1");
            for(int f=0;f<16;f++)yield return null;
            line(host.Events16BodiesShown==12,"protest shows 12 figures",host.Events16BodiesShown+" 12");
            line(host.Events20ProtestSignsReady,"protest signs textured",(host.Events20ProtestSignsReady?1:0)+" 1");
            CheckSafeSpots(game,host,line,"protest");
            yield return ProbeWait(1.2f);
            yield return ProbeLook(game,"protest",common+new Vector2(-13f,4f),2.4f,common,1.2f);
            yield return ProbeLook(game,"protest_near",host.Events16FolkAt(0)+new Vector2(-3.2f,1.6f),1.7f,host.Events16FolkAt(0),1.3f);
            for(float t=0;t<4&&host.Events20BubbleLiveCount==0;t+=Time.unscaledDeltaTime)yield return null;     // the chants come and go
            line(host.Events20BubbleLiveCount>0,"protest chants overhead",host.Events20BubbleLiveCount+" 1");

            // Driving past 2.2 m from a protester at 8 m/s with no contact must not start a fight (F3).
            var folk0=host.Events16FolkAt(0);
            var outDir=(folk0-common).sqrMagnitude>.01f?(folk0-common).normalized:Vector2.right;
            yield return ProbeHop(game,folk0+outDir*2.2f,false,8f);
            game.Events20ProbeSetSpeed(8f);
            yield return null;
            game.Events20ProbeSetSpeed(0f);
            line(host.Events16Active&&game.StreetStars==0,"protest passing car does not start fight",(host.Events16Active?1:0)+" "+game.StreetStars);

            // Outcome A: Honk from car -> cheers (+rep).
            int rep0=host.Events16RepNow;
            if(game.Events16Walking)game.Events16Board();
            host.Events20ProbeSetHorn();
            yield return null;
            yield return null;
            line(host.Events16RepNow>rep0,"protest honk raises rep",host.Events16RepNow+" "+rep0);

            // Outcome B: Join and carry sign -> +rep & clean end.
            rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeTap(host);
            host.Events20ProbeAdvanceMarch(12.5f);
            yield return null;
            yield return null;
            line(host.Events16RepNow>rep0,"protest march raises rep",host.Events16RepNow+" "+rep0);
            yield return ProbeGone(host,line,"protest march");

            // Outcome C: Heckle -> -$0/+10 cash & -rep.
            yield return ProbeStart(game,host,Events16Host.Events20Protest,line,"protest heckle",common);
            int cash0=game.StreetCash;rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeHoldAlt(host);
            line(game.StreetCash==cash0+10&&host.Events16RepNow<rep0,"protest heckle outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"protest heckle");

            // Outcome D: Bribe from man in a suit -> +$60 & -rep.
            yield return ProbeStart(game,host,Events16Host.Events20Protest,line,"protest bribe",common);
            cash0=game.StreetCash;rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events20SuitAt,true,10f);
            yield return ProbeTap(host);
            line(game.StreetCash==cash0+60&&host.Events16RepNow<rep0,"protest bribe outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"protest bribe");

            const int protest=Events16Host.Events20Protest;
            const Events16Host.Prize bribe=Events16Host.Prize.Complete,heckle=Events16Host.Prize.Heckle;
            line(Events16Host.Scene128Ending(protest,0,bribe)&&Events16Host.Scene128Ending(protest,1,bribe)&&
                !Events16Host.Scene128Ending(protest,2,bribe)&&Events16Host.Events16Reward(protest,bribe,1,null)==60,
                "host accepts either bribe for $60","protest");
            line(Events16Host.Scene128Ending(protest,0,heckle)&&!Events16Host.Scene128Ending(protest,1,heckle)&&
                Events16Host.Events16Reward(protest,heckle,1,null)==10&&!Events16Host.Scene128Ending(Events16Host.Events20Tow,1,bribe),
                "heckle and tow still require phase zero","protest");
            yield return ProbeStart(game,host,protest,line,"march bribe",common);
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeTap(host);
            line(host.Events16PhaseNow==1,"carrying the sign",host.Events16PhaseNow.ToString());
            cash0=game.StreetCash;
            yield return ProbeHop(game,host.Events20SuitAt,true,5f);
            yield return ProbeTap(host);
            yield return ProbeGone(host,line,"march bribe");
            line(game.StreetCash==cash0+60,"march bribe paid once",game.StreetCash+" "+cash0);

            // Outcome E: Start a fight -> police stars raised, -rep, ends cleanly.
            yield return ProbeStart(game,host,Events16Host.Events20Protest,line,"protest fight",common);
            rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            host.Events20ProbeSetFight();
            yield return null;
            yield return null;
            line(game.StreetStars>=2&&host.Events16RepNow<rep0,"protest fight calls police",game.StreetStars+" "+host.Events16RepNow);
            yield return ProbeWait(3.6f);
            yield return ProbeGone(host,line,"protest fight",false);
            game.StreetSetStars(0);

            // Ignored.
            yield return ProbeIgnored(game,host,Events16Host.Events20Protest,line,"protest",common);
        }

        // ------------------------------------------------------------ 2. Two drivers screaming about a dent
        IEnumerator ProbeDent(Homecoming game,Events16Host host,Action<bool,string,string> line){
            // Outcome A: Mediate (E -> choice 2).
            yield return ProbeStart(game,host,Events16Host.Events20Dent,line,"dent calm");
            int cash0=game.StreetCash,rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeTap(host);
            host.Events20ProbeSetChoice(2);
            yield return null;yield return null;
            line(game.StreetCash>cash0&&host.Events16RepNow>rep0,"dent calm outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"dent calm");

            // Outcome B: Egg them on (hold E).
            yield return ProbeStart(game,host,Events16Host.Events20Dent,line,"dent egg");
            cash0=game.StreetCash;rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeHoldAlt(host);
            line(game.StreetCash>cash0&&host.Events16RepNow<rep0,"dent egg outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"dent egg");

            // Asking times out cleanly instead of stranding Events16Asking (F6).
            yield return ProbeStart(game,host,Events16Host.Events20Dent,line,"dent timeout");
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeTap(host);
            bool dentAsked=host.Events16Asking;
            host.Events20ProbeAdvancePlay(26f);
            yield return null;yield return null;
            line(dentAsked&&!host.Events16Asking&&!host.Events16Active,"dent asking times out",(dentAsked?1:0)+" "+(host.Events16Asking?1:0));

            yield return ProbeIgnored(game,host,Events16Host.Events20Dent,line,"dent");
        }

        // ------------------------------------------------------------ 3. Influencer car jump
        IEnumerator ProbeInfluencer(Homecoming game,Events16Host host,Action<bool,string,string> line){
            // Outcome A: Do the jump.
            yield return ProbeStart(game,host,Events16Host.Events20Influencer,line,"influencer jump");
            line(host.Events20HasRamp,"influencer placed ramp","1 1");
            int cash0=game.StreetCash,rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,false,10f);
            yield return ProbeTap(host);
            host.Events20ProbeSetAir();
            yield return null;yield return null;
            line(game.StreetCash>cash0&&host.Events16RepNow>rep0&&!host.Events20HasRamp,"influencer jump outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"influencer jump");

            // Outcome B: Ruin the take.
            yield return ProbeStart(game,host,Events16Host.Events20Influencer,line,"influencer ruin");
            rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeHoldAlt(host);
            line(host.Events16RepNow>rep0&&!host.Events20HasRamp,"influencer ruin outcome",host.Events16RepNow+" "+rep0);
            yield return ProbeGone(host,line,"influencer ruin");

            yield return ProbeIgnored(game,host,Events16Host.Events20Influencer,line,"influencer");
        }

        // ------------------------------------------------------------ 4. Shoplifter with frozen turkey
        IEnumerator ProbeTurkey(Homecoming game,Events16Host host,Action<bool,string,string> line){
            // Outcome A: Catch thief & return turkey.
            yield return ProbeStart(game,host,Events16Host.Events20Turkey,line,"turkey return");
            int cash0=game.StreetCash,rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeTap(host);
            float began=events20ProbeClock;
            while(host.Events16Active&&host.Events16PhaseNow<2&&events20ProbeClock-began<12f){
                int thief=host.Events16FindFolk(1);
                if(thief>=0)yield return ProbeHop(game,host.Events16FolkAt(thief),true,1f);
                else yield return null;
            }
            line(host.Events16PhaseNow>=2,"turkey thief caught",host.Events16PhaseNow+" 2");
            int clerk=host.Events16FindFolk(0);
            if(clerk>=0)yield return ProbeHop(game,host.Events16FolkAt(clerk),true,10f);
            yield return ProbeTap(host);
            line(game.StreetCash>cash0&&host.Events16RepNow>rep0,"turkey returned outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"turkey return");

            // Outcome B: Tip off thief (hold E).
            yield return ProbeStart(game,host,Events16Host.Events20Turkey,line,"turkey tipoff");
            cash0=game.StreetCash;rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeHoldAlt(host);
            line(game.StreetCash>cash0&&host.Events16RepNow<rep0,"turkey tipoff outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"turkey tipoff");

            yield return ProbeIgnored(game,host,Events16Host.Events20Turkey,line,"turkey");
        }

        // ------------------------------------------------------------ 5. Wrong-car tow truck
        IEnumerator ProbeTow(Homecoming game,Events16Host host,Action<bool,string,string> line){
            // Outcome A: Back up owner.
            yield return ProbeStart(game,host,Events16Host.Events20Tow,line,"tow save");
            int cash0=game.StreetCash,rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeTap(host);
            line(game.StreetCash>cash0&&host.Events16RepNow>rep0,"tow save outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"tow save");

            // Outcome B: Side with tow guy.
            yield return ProbeStart(game,host,Events16Host.Events20Tow,line,"tow side");
            cash0=game.StreetCash;rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeHoldAlt(host);
            line(game.StreetCash>cash0&&host.Events16RepNow<rep0,"tow side outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"tow side");

            yield return ProbeIgnored(game,host,Events16Host.Events20Tow,line,"tow");
        }

        // ------------------------------------------------------------ 6. Clueless lost student
        IEnumerator ProbeLostStudent(Homecoming game,Events16Host host,Action<bool,string,string> line){
            // Outcome A: Drive through all 3 guesses.
            yield return ProbeStart(game,host,Events16Host.Events20LostStudent,line,"lost student ride");
            int cash0=game.StreetCash,rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,false,10f);
            yield return ProbeTap(host);
            line(host.Events16JoinedNow,"lost student aboard",(host.Events16JoinedNow?1:0)+" 1");
            for(int stop=0;stop<3&&host.Events16Active;stop++){
                yield return ProbeHop(game,host.Events16GoalNow,false,16f);
                yield return null;
            }
            line(game.StreetCash>cash0&&host.Events16RepNow>rep0,"lost student found home",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"lost student ride");

            // Outcome B: Point them to the bus (hold E).
            yield return ProbeStart(game,host,Events16Host.Events20LostStudent,line,"lost student bus");
            rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeHoldAlt(host);
            line(host.Events16RepNow>rep0,"lost student bus outcome",host.Events16RepNow+" "+rep0);
            yield return ProbeGone(host,line,"lost student bus");

            yield return ProbeIgnored(game,host,Events16Host.Events20LostStudent,line,"lost student");
        }

        // ------------------------------------------------------------ 7. "Cousin Donny"
        IEnumerator ProbeCousin(Homecoming game,Events16Host host,Action<bool,string,string> line){
            // Outcome A: Reverse-hustle $20 (choice 1).
            yield return ProbeStart(game,host,Events16Host.Events20Cousin,line,"cousin hustle");
            int cash0=game.StreetCash,rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeTap(host);
            host.Events20ProbeSetChoice(1);
            yield return null;yield return null;
            line(game.StreetCash>cash0&&host.Events16RepNow<rep0,"cousin hustle outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"cousin hustle");

            // Outcome B: Pay him $35 for huge rep (choice 0).
            yield return ProbeStart(game,host,Events16Host.Events20Cousin,line,"cousin pay");
            cash0=game.StreetCash;rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeTap(host);
            host.Events20ProbeSetChoice(0);
            yield return null;yield return null;
            line(game.StreetCash<cash0&&host.Events16RepNow>rep0,"cousin pay outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"cousin pay");

            yield return ProbeIgnored(game,host,Events16Host.Events20Cousin,line,"cousin");
        }

        // ------------------------------------------------------------ 8. Car-horn proposal
        IEnumerator ProbeProposal(Homecoming game,Events16Host host,Action<bool,string,string> line){
            // Outcome A: Perfect horn cue on kneel.
            yield return ProbeStart(game,host,Events16Host.Events20Proposal,line,"proposal hit");
            int cash0=game.StreetCash,rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,false,10f);
            yield return ProbeTap(host);
            host.Events20ProbeAdvanceTimer(4.7f);
            yield return null;yield return null;
            line(host.Events16PhaseNow==2,"proposal knelt",host.Events16PhaseNow+" 2");
            host.Events20ProbeSetHorn();
            yield return null;yield return null;
            line(game.StreetCash>cash0&&host.Events16RepNow>rep0,"proposal hit outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"proposal hit");

            // Outcome B: Ruin the vibe (hold E).
            yield return ProbeStart(game,host,Events16Host.Events20Proposal,line,"proposal ruin");
            rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeHoldAlt(host);
            line(host.Events16RepNow<rep0,"proposal ruin outcome",host.Events16RepNow+" "+rep0);
            yield return ProbeGone(host,line,"proposal ruin");

            yield return ProbeIgnored(game,host,Events16Host.Events20Proposal,line,"proposal");
        }

        // ------------------------------------------------------------ 9. Street crash prophet
        IEnumerator ProbeProphet(Homecoming game,Events16Host host,Action<bool,string,string> line){
            // Outcome A: Bet $20 and prevent the crash by warning!
            yield return ProbeStart(game,host,Events16Host.Events20Prophet,line,"prophet prevent");
            int cash0=game.StreetCash,rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,false,10f);
            yield return ProbeTap(host);
            host.Events20ProbeSetHorn();
            yield return null;yield return null;
            line(game.StreetCash>cash0&&host.Events16RepNow>rep0,"prophet prevent outcome",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"prophet prevent");

            // Outcome B: Tip $10 & watch the crash happen on cue.
            yield return ProbeStart(game,host,Events16Host.Events20Prophet,line,"prophet watch");
            rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,true,10f);
            yield return ProbeHoldAlt(host);
            host.Events20ProbeAdvanceTimer(4.0f);
            yield return ProbeWait(2.8f);
            line(host.Events16RepNow>rep0,"prophet watch outcome",host.Events16RepNow+" "+rep0);
            yield return ProbeGone(host,line,"prophet watch");

            // Outcome C: Broke player (< $20) watches for free; warning pays $0 but earns respect (F1).
            int savedCash=game.StreetCash;
            if(savedCash>0)game.StreetPay(-savedCash,"probe zero");
            game.StreetPay(10,"probe broke");
            yield return ProbeStart(game,host,Events16Host.Events20Prophet,line,"prophet broke");
            rep0=host.Events16RepNow;
            yield return ProbeHop(game,host.Events16MarkNow,false,10f);
            yield return ProbeTap(host);
            host.Events20ProbeSetHorn();
            yield return null;yield return null;
            line(game.StreetCash==10&&host.Events16RepNow>rep0,"prophet broke warn pays nothing earns rep",game.StreetCash+" "+host.Events16RepNow);
            yield return ProbeGone(host,line,"prophet broke");
            if(savedCash>10)game.StreetPay(savedCash-10,"probe restore");

            yield return ProbeIgnored(game,host,Events16Host.Events20Prophet,line,"prophet");
        }

        // ------------------------------------------------------------ 10. Mugger easter egg & knife weapon
        IEnumerator ProbeMuggerAndKnife(Homecoming game,Events16Host host,Action<bool,string,string> line){
            // Move to Home/Residential (band 2, quiet) so the live mugger director path is genuinely eligible.
            var quiet=new Vector2(662f,-1000f);
            // Run alone this part begins before the shops, which hold the bank, have loaded.
            for(float t=0;t<60f&&!Shops15Host.Mugger20BankOpen;t+=Time.unscaledDeltaTime)yield return null;
            game.Teleport(quiet,0);
            for(float t=0;t<20f&&!game.Events16Resident(quiet);t+=Time.unscaledDeltaTime)yield return null;
            if(game.SidewalkNear(quiet,out var walkSpot))game.Teleport(walkSpot,0);
            game.Events16OnFoot();
            game.StreetSetStars(0);
            game.Mugger20SetHealth(100f);
            game.Knife20SetOwned(false);
            host.Events16Clear("probe");
            host.Mugger20ProbeResetCooldown();
            if(game.StreetCash>0)game.StreetPay(-game.StreetCash,"probe zero");
            game.StreetPay(137,"probe wallet");
            int bankBefore=Shops15Host.Mugger20BankNow;
            Shops15Host.Mugger20SetBankForProbe(250);
            yield return null;yield return null;

            // A. Live director path (force:false), cooldown, holdup E beside a shop (F4/F7), save & refund (F5).
            game.Events20ProbeOfferDrop();        // nobody is robbed while somebody is on the line
            bool eligLive=host.Mugger20Eligible(game);
            bool liveBegan=host.Mugger20DirectorTry(game,0);
            // A successful request can still be checking the ground.
            do yield return null;while(host.MuggerPending67);
            line(eligLive&&liveBegan&&host.Events16Active&&host.Events16KindNow==Events16Host.Events20Mugger
                &&host.Events16JoinedNow&&host.Mugger20StateNow==Events16Host.Mugger20Approach,
                "mugger live director start",(eligLive?1:0)+" "+(liveBegan?1:0)+" "+(host.Events16JoinedNow?1:0)+" "+host.Mugger20StateNow);
            host.Mugger20ProbeSnapToHoldup(game);
            yield return null;yield return null;
            Shops15Host.Mugger20SetNearForProbe(0);           // the shop looks again next frame, so judge now
            line(Shops15Host.Events16ShopWantsE&&host.Mugger20StateNow==Events16Host.Mugger20Holdup&&host.Events16Asking&&host.Events16NearNow=="",
                "mugger holdup choice beside shop, said once",(Shops15Host.Events16ShopWantsE?1:0)+" "+host.Mugger20StateNow+" '"+host.Events16NearNow+"'");

            // Drive real Key.E while a shop wants E.
            game.Events20CastClear();
            game.Events20CastTap(Key.E);
            yield return null;yield return null;
            game.Events20CastClear();
            Shops15Host.Mugger20SetNearForProbe(-1);
            line(game.StreetCash==0&&host.Mugger20StolenNow==137&&host.Mugger20StateNow==Events16Host.Mugger20Flee,
                "mugger comply takes exact wallet via E beside shop",game.StreetCash+" "+host.Mugger20StolenNow+" "+host.Mugger20StateNow);
            line(Shops15Host.Mugger20BankNow==250&&game.Mugger20PhoneUsable&&host.Mugger20LastPhoneLine.Length>0,
                "mugger comply keeps bank and phone",Shops15Host.Mugger20BankNow+" "+(game.Mugger20PhoneUsable?1:0));

            // Save during chase preserves wallet cash; non-escape clear refunds it (F5); cooldown blocks repeat (F7).
            var chaseStore=new Valley.Store();
            game.Knife20Save(chaseStore);
            int savedChaseCash=chaseStore.GetInt("street13.cash",-1);
            line(savedChaseCash==137,"mugger chase save keeps cash",savedChaseCash+" 137");
            host.Events16Clear("mission");
            yield return null;
            line(game.StreetCash==137&&host.Mugger20StolenNow==0,"mugger mission clear refunds cash",game.StreetCash+" "+host.Mugger20StolenNow);
            line(!host.Mugger20Eligible(game),"mugger cooldown blocks repeat",(host.Mugger20Eligible(game)?1:0)+" 0");

            // B. Forced path keeps Joined=true (F7), real Key.Z punches return money with 0 stars (F8), knife drops once.
            bool began=host.Events16Begin(game,Events16Host.Events20Mugger,game.Events16Player-WorldData.Direction(game.Events16Heading)*13.5f,game.Events16Heading,true);
            yield return null;
            line(began&&host.Events16Active&&host.Events16KindNow==Events16Host.Events20Mugger&&host.Events16JoinedNow&&host.Mugger20StateNow==Events16Host.Mugger20Approach,
                "mugger forced start joined",(began?1:0)+" "+(host.Events16JoinedNow?1:0)+" "+host.Mugger20StateNow);
            // A mission is on offer when he steps up, and another call comes in while he waits: 1 answers him, and only him.
            bool offered=game.Events20ProbeOffer(false);
            host.Mugger20ProbeSnapToHoldup(game);
            yield return null;yield return null;
            game.Events20ProbeOffer(true);
            game.Events20CastClear();
            game.Events20CastTap(Key.Digit1);
            yield return null;yield return null;
            game.Events20CastClear();
            line(host.Mugger20StateNow==Events16Host.Mugger20Flee&&game.StreetCash==0,"mugger flees after digit 1",host.Mugger20StateNow+" "+game.StreetCash);
            line(offered&&!game.Events16MissionBusy&&game.Events20ProbeWaits,"mission offered during the holdup waits and does not start",
                (offered?1:0)+" "+(game.Events16MissionBusy?1:0)+" "+(game.Events20ProbeWaits?1:0));
            game.Events20ProbeOfferDrop();

            float chaseStart=events20ProbeClock;
            while(host.Events16Active&&host.Mugger20StateNow!=Events16Host.Mugger20Down&&events20ProbeClock-chaseStart<6f){
                var toM=host.Mugger20FolkPos-game.Events16Player;
                if(toM.sqrMagnitude>1.2f*1.2f){
                    var dirM=toM.sqrMagnitude>.01f?toM.normalized:Vector2.up;
                    game.Pad16JumpTo(host.Mugger20FolkPos-dirM*.9f,WorldData.Heading(dirM));
                    yield return null;
                }
                game.Events20CastClear();
                game.Events20CastTap(Key.Z);
                yield return null;
                game.Events20CastClear();
                yield return ProbeWait(.36f);
            }
            line(host.Mugger20StateNow==Events16Host.Mugger20Down&&game.StreetCash==137&&game.StreetStars==0,
                "mugger chase returns money no stars",host.Mugger20StateNow+" "+game.StreetCash+" "+game.StreetStars);
            line(host.Mugger20DropIsKnifeNow,"mugger first defeat drops knife",(host.Mugger20DropIsKnifeNow?1:0)+" 1");

            // Pick up dropped knife with real Key.E.
            game.Pad16JumpTo(host.Mugger20DropAtNow,0);
            yield return null;
            game.Events20CastClear();
            game.Events20CastTap(Key.E);
            yield return null;yield return null;
            game.Events20CastClear();
            line(game.Knife20Owned&&!host.Events16Active,"mugger knife pickup grants knife",(game.Knife20Owned?1:0)+" "+(host.Events16Active?1:0));

            game.Events20CastTap(Key.H);
            yield return null;
            game.Events20CastClear();
            bool drewKnife=game.Knife20Drawn;
            yield return null;
            game.Events20CastTap(Key.H);
            yield return null;
            game.Events20CastClear();
            yield return null; // With a weapon drawn, a tap takes effect on release.
            line(drewKnife&&!game.Knife20Drawn,"keyboard draws and sheathes knife",(drewKnife?1:0)+" "+(game.Knife20Drawn?1:0));

            // Second defeat drops $12 cash instead of a second knife.
            int cashBeforeRepeat=game.StreetCash;
            host.Events16Begin(game,Events16Host.Events20Mugger,game.Events16Player-WorldData.Direction(game.Events16Heading)*13.5f,game.Events16Heading,true);
            yield return null;
            host.Mugger20KnockDown(game);
            yield return null;
            line(!host.Mugger20DropIsKnifeNow,"mugger second defeat drops cash not knife",(host.Mugger20DropIsKnifeNow?1:0)+" 0");
            game.Pad16JumpTo(host.Mugger20DropAtNow,0);
            yield return null;
            game.Events20CastClear();
            game.Events20CastTap(Key.E);
            yield return null;yield return null;
            game.Events20CastClear();
            line(game.StreetCash==cashBeforeRepeat+Events16Host.Mugger20RepeatCash,"mugger second defeat gives 12 cash",game.StreetCash+" "+(cashBeforeRepeat+Events16Host.Mugger20RepeatCash));

            // B2. He gets away with $90: gone, but still on him. Next time he takes $60 more and is run down on foot: $150 back.
            game.StreetPay(90-game.StreetCash,"events20 probe");
            host.Events16Begin(game,Events16Host.Events20Mugger,game.Events16Player-WorldData.Direction(game.Events16Heading)*13.5f,game.Events16Heading,true);
            yield return null;
            host.Mugger20ProbeSnapToHoldup(game);
            yield return null;yield return null;
            host.Mugger20Choose(game,0);
            host.Events16Clear("mugger escaped");
            yield return null;
            line(game.StreetCash==0&&host.Mugger20OwedNow==90,"mugger who escapes still has the money",game.StreetCash+" "+host.Mugger20OwedNow);
            game.StreetPay(60,"events20 probe");
            host.Events16Begin(game,Events16Host.Events20Mugger,game.Events16Player-WorldData.Direction(game.Events16Heading)*13.5f,game.Events16Heading,true);
            yield return null;
            host.Mugger20ProbeSnapToHoldup(game);
            yield return null;yield return null;
            host.Mugger20Choose(game,0);
            string goal=host.Mugger20GoalNow;
            yield return ProbeWait(3f);
            float head=Vector2.Distance(host.Mugger20FolkPos,game.Events16Player),ranAt=events20ProbeClock,swung=0;
            while(host.Events16Active&&host.Mugger20StateNow!=Events16Host.Mugger20Down&&events20ProbeClock-ranAt<75f){
                float gap=Vector2.Distance(host.Mugger20FolkPos,game.Events16Player);
                game.Events20RunAt(host.Mugger20FolkPos,gap>1.3f);
                game.Events20CastClear();
                if(gap<1.9f&&events20ProbeClock-swung>.4f){game.Events20CastTap(Key.Z);swung=events20ProbeClock;}
                yield return null;
            }
            game.Events20RunAt(default,false);game.Events20CastClear();
            line(head>6f&&host.Mugger20StateNow==Events16Host.Mugger20Down&&game.StreetCash==150&&host.Mugger20OwedNow==0&&game.StreetStars==0,
                "mugger run down on foot gives everything back",$"head={head:0.0} state={host.Mugger20StateNow} cash={game.StreetCash} owed={host.Mugger20OwedNow} stars={game.StreetStars} took={events20ProbeClock-ranAt:0} goal='{goal}'");
            line(goal=="Take him down to get your $150 back","mugger chase names the sum","'"+goal+"'");
            host.Events16Clear("probe");
            yield return null;

            // F2: Approach 30 s cap leaves with an insult, and mugger can step across a road.
            host.Events16Begin(game,Events16Host.Events20Mugger,game.Events16Player-WorldData.Direction(game.Events16Heading)*13.5f,game.Events16Heading,true);
            yield return null;
            host.Mugger20ProbeAdvanceClock(31f);
            yield return null;yield return null;
            line(!host.Events16Active&&host.Events16SayShowing,"mugger approach timeout leaves",(host.Events16Active?1:0)+" '"+host.Events16SayNow+"'");
            bool crossedRoad=false;
            if(game.RoadNear(game.Events16Player,out var testRoad)&&host.Events20SafeFootSpot(game,testRoad.point,testRoad.point,out var curbWalk)){
                var pWalk=curbWalk;float fWalk=WorldData.Heading(testRoad.point-curbWalk);
                for(int step=0;step<24&&!crossedRoad;step++){
                    host.Events20WalkFoot(game,ref pWalk,ref fWalk,testRoad.point,4.9f,.15f,true);
                    if(host.Events20OnRoad(game,pWalk))crossedRoad=true;
                }
            }
            line(crossedRoad,"mugger can cross road",(crossedRoad?1:0)+" 1");

            // C. Refusing via real Key.Digit2 starts fight; uninterrupted stab hurts; interrupt prevents stab (F8); real Key.Z knife slash (F7).
            game.Mugger20SetHealth(100f);
            host.Events16Begin(game,Events16Host.Events20Mugger,game.Events16Player-WorldData.Direction(game.Events16Heading)*13.5f,game.Events16Heading,true);
            yield return null;
            host.Mugger20ProbeSnapToHoldup(game);
            yield return null;yield return null;
            game.Events20CastClear();
            game.Events20CastTap(Key.Digit2);
            yield return null;yield return null;
            game.Events20CastClear();
            line(host.Mugger20StateNow==Events16Host.Mugger20Fight,"mugger refuse starts fight",host.Mugger20StateNow+" 3");

            // First verify an uninterrupted windup actually lands and drops player health.
            var toFight=(host.Mugger20FolkPos-game.Events16Player).normalized;
            game.Pad16JumpTo(host.Mugger20FolkPos-toFight*1.1f,WorldData.Heading(toFight));
            yield return null;
            float hpBeforeStab=game.Mugger20PlayerHealth;
            int stabsBefore=host.Mugger20StabsNow;
            host.Mugger20ProbeStartWindup();
            yield return ProbeWait(.55f);
            line(host.Mugger20StabsNow>stabsBefore&&game.Mugger20PlayerHealth<hpBeforeStab,
                "mugger windup lands stab",host.Mugger20StabsNow+" "+game.Mugger20PlayerHealth.ToString("0"));

            // Now repeat with an interrupt hit and wait past windup end to verify no stab landed.
            game.Mugger20SetHealth(100f);
            float hpBeforeInterrupt=game.Mugger20PlayerHealth;
            int stabsBeforeInterrupt=host.Mugger20StabsNow;
            host.Mugger20ProbeStartWindup();
            bool windupActive=host.Mugger20WindupNow>0f;
            var faceMug=(host.Mugger20FolkPos-game.Events16Player).normalized;
            host.Mugger20OnPlayerHit(game,faceMug,false,1,out _);
            yield return ProbeWait(.55f);
            line(windupActive&&host.Mugger20WindupNow<=0f&&host.Mugger20InterruptsNow>0
                &&host.Mugger20StabsNow==stabsBeforeInterrupt&&game.Mugger20PlayerHealth==hpBeforeInterrupt,
                "mugger interrupt windup",host.Mugger20InterruptsNow+" "+game.Mugger20PlayerHealth.ToString("0"));

            // D. Real knife slash via Key.Z (Street13Land -> Knife20Land -> Mugger20OnPlayerHit), 3x strength, faster recovery.
            game.Knife20SetOwned(true);
            game.Knife20SetDrawn(true);
            yield return null;
            var faceKnife=(host.Mugger20FolkPos-game.Events16Player).normalized;
            game.Pad16JumpTo(host.Mugger20FolkPos-faceKnife*1.0f,WorldData.Heading(faceKnife));
            yield return null;
            int hpBeforeSlash=host.Mugger20HpNow;
            game.Events20CastClear();
            game.Events20CastTap(Key.Z);
            yield return null;
            game.Events20CastClear();
            yield return ProbeWait(.28f);
            int dealt=hpBeforeSlash-host.Mugger20HpNow;
            line(dealt==3&&Homecoming.Knife20Strength==3&&Homecoming.Knife20SlashTime<game.Knife20PunchDuration,
                "knife slash 3x strength and faster",dealt+" "+Homecoming.Knife20SlashTime.ToString("0.00"));
            game.Knife20SetDrawn(false);

            // F2: Fight 60 s cap leaves with an insult.
            host.Mugger20ProbeAdvanceClock(61f);
            yield return null;yield return null;
            line(!host.Events16Active&&host.Events16SayShowing,"mugger fight timeout leaves",(host.Events16Active?1:0)+" '"+host.Events16SayNow+"'");

            // F11: Lethal mugger stab leaves cash for normal clinic KO instead of stripping the wallet to 0.
            if(game.StreetCash>0)game.StreetPay(-game.StreetCash,"probe zero");
            game.StreetPay(500,"probe f11");
            host.Events16Begin(game,Events16Host.Events20Mugger,game.Events16Player-WorldData.Direction(game.Events16Heading)*13.5f,game.Events16Heading,true);
            yield return null;
            host.Mugger20ProbeSnapToHoldup(game);
            yield return null;yield return null;
            host.Events20ProbeSetChoice(1);
            yield return null;yield return null;
            var toLoss=(host.Mugger20FolkPos-game.Events16Player).normalized;
            game.Pad16JumpTo(host.Mugger20FolkPos-toLoss*1.1f,WorldData.Heading(toLoss));
            yield return null;
            game.Mugger20SetHealth(5f);
            host.Mugger20ProbeStartWindup();
            float lossWait=events20ProbeClock;
            while(host.Events16Active&&events20ProbeClock-lossWait<.8f)yield return null;
            bool lostEnded=!host.Events16Active;
            float hpAfterLoss=game.Mugger20PlayerHealth;
            int cashAfterLoss=game.StreetCash;
            game.Mugger20SetHealth(100f);
            line(lostEnded&&hpAfterLoss<=0f&&cashAfterLoss==500,"mugger lost fight keeps cash for clinic",cashAfterLoss+" "+hpAfterLoss.ToString("0"));

            var kMesh=game.Knife20Mesh;
            int kTris=kMesh!=null?kMesh.triangles.Length/3:999;
            float kLen=kMesh!=null?kMesh.bounds.size.z:0f;
            bool kOut0=Events16Host.Events16Outward(kMesh,0,out float kDot0);
            bool kOut1=Events16Host.Events16Outward(kMesh,1,out float kDot1);
            line(kMesh!=null&&kMesh.subMeshCount==2&&kTris>0&&kTris<300&&kLen>=.22f&&kLen<=.26f&&kOut0&&kOut1,
                "knife mesh 24cm under 300 tris",kTris+" "+kLen.ToString("0.00")+" "+kDot0.ToString("0.00"));

            // Save & load via Valley.Store JSON round-trip.
            game.Knife20SetOwned(true);
            var storeOut=new Valley.Store();
            game.Knife20Save(storeOut);
            string savedJson=storeOut.ToJson();
            game.Knife20SetOwned(false);
            bool cleared=!game.Knife20Owned;
            var storeIn=new Valley.Store();
            storeIn.FromJson(savedJson);
            game.Knife20Load(storeIn);
            line(cleared&&game.Knife20Owned,"knife save and load",(cleared?1:0)+" "+(game.Knife20Owned?1:0));

            // F10: Tire flat mask resets when a rebuilt car stands upright again, and dictionary is capped.
            var flatMaskTest=new Dictionary<Vector2Int,byte>();
            var flatBaseTest=new Dictionary<Vector2Int,Matrix4x4>();
            var basePose=Matrix4x4.TRS(new Vector3(10f,1f,20f),Quaternion.identity,Vector3.one);
            var carKey=Homecoming.Knife20CarKey(new Vector2(10f,-20f));
            Homecoming.Knife20StoreFlat(flatMaskTest,flatBaseTest,carKey,1,basePose);
            var tiltedPose=Homecoming.Knife20TiltPose(basePose,1);
            byte maskTilted=Homecoming.Knife20LiveMask(flatMaskTest,flatBaseTest,carKey,tiltedPose);
            byte maskRebuilt=Homecoming.Knife20LiveMask(flatMaskTest,flatBaseTest,carKey,basePose);
            for(int k=0;k<Homecoming.Knife20FlatCap+20;k++)
                Homecoming.Knife20StoreFlat(flatMaskTest,flatBaseTest,new Vector2Int(k,0),1,basePose);
            line(maskTilted==1&&maskRebuilt==0&&flatMaskTest.Count<=Homecoming.Knife20FlatCap,
                "knife flat tire stale reset and cap",maskTilted+" "+maskRebuilt+" "+flatMaskTest.Count);

            // E. Knife stars (F8: non-vacuous; false from Knife20ProbeSlashFolk is a FAIL).
            game.Knife20SetDrawn(true);
            game.StreetSetStars(0);
            int bursts0=game.knife20RedBursts;
            bool slashedInnocent=game.Knife20ProbeSlashFolk(false,out bool downA,out int starsInnocent);
            // The witness the probe puts 8 m off may first have to phone it in (Heat21): wait for that.
            for(float t=events20ProbeClock;game.StreetStars<2&&events20ProbeClock-t<9f;)yield return null;
            starsInnocent=game.StreetStars;
            line(slashedInnocent&&downA&&starsInnocent==2&&game.knife20RedBursts>bursts0,
                "knife armed attack stars",(slashedInnocent?1:0)+" "+starsInnocent+" "+(downA?1:0)+" "+(game.knife20RedBursts-bursts0));
            game.StreetSetStars(0);
            bool slashedAttacker=game.Knife20ProbeSlashFolk(true,out bool downB,out int starsAttacker);
            yield return ProbeWait(8f);
            starsAttacker=game.StreetStars;
            line(slashedAttacker&&downB&&starsAttacker==0,
                "knife self defence no stars",(slashedAttacker?1:0)+" "+starsAttacker+" "+(downB?1:0));
            game.StreetSetStars(0);
            game.Knife20SetDrawn(false);

            // F. Simulate subsystem failure after checking the healthy state.
            host.Mugger20ProbeResetCooldown();
            // A phone call or a passing crowd may be in the way for a moment.
            for(float t=events20ProbeClock;!host.Mugger20Eligible(game)&&events20ProbeClock-t<20f;)yield return null;
            bool eligBefore=host.Mugger20Eligible(game);
            string kept=eligBefore?"":$" afoot={game.Events16Afoot} mission={game.Events16MissionBusy} talk={game.Mugger20InConversation} cash={game.StreetCash} stars={game.StreetStars} crowd={game.Mugger20NearbyCrowd(20f)} at={game.Events16Player}";
            host.mugger20ProbeOff=true;
            bool mugOff=host.Mugger20Disabled&&!host.Mugger20Eligible(game);
            host.mugger20ProbeOff=false;
            game.Knife20SetOwned(true);
            game.Knife20SetDrawn(true);
            bool knifeBefore=game.Knife20Owned&&game.Knife20Drawn;
            game.knife20ProbeOff=true;
            bool knifeOff=game.Knife20Off&&!game.Knife20Owned&&!game.Knife20Drawn;
            game.knife20ProbeOff=false;
            game.Knife20SetDrawn(false);
            line(eligBefore&&mugOff&&knifeBefore&&knifeOff&&Events16Host.Mugger20ForceSwitch=="-forceMugger20",
                "mugger and knife switches",(eligBefore?1:0)+" "+(mugOff?1:0)+" "+(knifeBefore?1:0)+" "+(knifeOff?1:0)+kept);

            // Co-op server gets no mugger event.
            bool serverBegan=host.Events16Begin(game,Events16Host.Events20Mugger,game.Events16Player-WorldData.Direction(game.Events16Heading)*13.5f,game.Events16Heading,true);
            game.events20ProbeServer=true;
            bool serverIneligible=!host.Mugger20Eligible(game);
            yield return null;yield return null;
            line(serverBegan&&serverIneligible&&!host.Events16Active,"mugger server gets no event",(serverBegan?1:0)+" "+(serverIneligible?1:0)+" "+(host.Events16Active?1:0));
            game.events20ProbeServer=false;

            // Restore bank balance & clean state.
            Shops15Host.Mugger20SetBankForProbe(bankBefore);
            game.Knife20SetOwned(false);
            yield return null;
        }

        // ------------------------------------------------------------ police stars & co-op server & leaks
        IEnumerator ProbePoliceStars(Homecoming game,Events16Host host,Action<bool,string,string> line){
            yield return ProbeStart(game,host,Events16Host.Events20Dent,line,"stars");
            game.StreetSetStars(2);
            yield return null;yield return null;
            line(!host.Events16Active,"unjoined encounter clears with police stars",(host.Events16Active?1:0)+" 0");
            game.StreetSetStars(0);
            yield return null;
        }

        IEnumerator ProbeCoopServer(Homecoming game,Events16Host host,Action<bool,string,string> line){
            yield return ProbeStart(game,host,Events16Host.Events20Tow,line,"coop server");
            game.events20ProbeServer=true;
            yield return null;yield return null;
            Events16Host.Events16Marks(events20ProbeMarks);
            line(!host.Events16Active&&host.Events16BodiesShown==0&&events20ProbeMarks.Count==0,
                "co-op server clears encounter, bodies and markers",(host.Events16Active?1:0)+" "+host.Events16BodiesShown+" "+events20ProbeMarks.Count);
            game.events20ProbeServer=false;
            yield return null;
        }

        IEnumerator ProbeLeaks(Events16Host host,Action<bool,string,string> line){
            int Count(){int n=0;foreach(var m in Resources.FindObjectsOfTypeAll<Mesh>())if(m.name.StartsWith("events20",StringComparison.Ordinal))n++;return n;}
            yield return null;
            int before=Count();
            host.Events16Restart();
            yield return null;yield return null;yield return null;
            int after=Count();
            line(before>0&&after==before,"restart leaks no events20 meshes",before+" "+after);
        }
    }

    public sealed partial class Events16Host
    {
        internal bool Events20FolkOn(int i)=>(uint)i<Events16FolkMax&&events16Folk[i].on;
    }

    public sealed partial class Homecoming
    {
        internal void Events20CastClear()=>castTaps.Clear();
        // An open mission is offered: as the card already on screen, or as a call that comes in now.
        internal bool Events20ProbeOffer(bool call){
            if(missions13==null)return false;
            for(int i=0;i<missions13HasStart.Length;i++){
                if(!Missions13Waiting(i))continue;
                if(call){var e=new Activities.Event{Kind=Activities.EventKind.Message,A=i};Missions13Event(in e);}
                else Missions13Ask(i);
                return true;
            }
            return false;
        }
        internal bool Events20ProbeWaits=>missions13Offer<0&&missions13Later>=0;
        internal void Events20ProbeOfferDrop()=>missions13Offer=missions13Later=-1;
        internal void Events20CastTap(Key key)=>castTaps.Add(key);
        // The way a player runs after somebody: W and Shift held, turned towards them.
        internal void Events20RunAt(Vector2 at,bool run){
            castHeld.Clear();
            if(!run)return;
            heading=WorldData.Heading(at-player);
            castHeld.Add(Key.W);castHeld.Add(Key.LeftShift);
        }
        internal Vector3 Events20ProbeAt(Vector2 map,float high)=>data.World(map,town.WalkLift(map)+high);
        internal void Events20ProbeView(bool first){onFootView=first;gaze=pitch=0;}
        // The kerbside car whose wheel that is: its middle, and where that corner of its body is in the world.
        internal void Events20ProbeCar(Vector2 wheel,out Vector2 car,out Vector3 corner){
            car=wheel;corner=default;float best=float.MaxValue;
            foreach(var s in parkedNear){
                float d=(s.map-wheel).sqrMagnitude;if(d>=best)continue;
                best=d;car=s.map;
                var right=new Vector2(-s.forward.y,s.forward.x);
                float side=Vector2.Dot(wheel-s.map,right)>0?1:-1;
                corner=s.pose.MultiplyPoint3x4(new Vector3(side*s.width*.46f,0,s.length*.33f));
            }
        }
        // Where to stand beside the front wheel of the nearest parked car, and where that wheel is.
        internal bool Events20ProbeWheel(out Vector2 stand,out Vector2 wheel){
            stand=wheel=default;float best=float.MaxValue;
            foreach(var s in parkedNear){
                float d=(s.map-player).sqrMagnitude;if(d>=best)continue;
                var right=new Vector2(-s.forward.y,s.forward.x);
                foreach(float side in new[]{1f,-1f}){
                    var w=s.map+s.forward*(s.length*.33f)+right*(s.width*.46f*side);
                    var at=w+right*(.85f*side);
                    if(town.Blocked(at,.3f)||town.InBuilding(at))continue;
                    best=d;wheel=w;stand=at;break;
                }
            }
            return best<float.MaxValue;
        }
    }
}
#endif
