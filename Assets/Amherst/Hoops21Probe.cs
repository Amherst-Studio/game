#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// -hoops21Probe (with -amherstTest -detail): every rule of the basketball, played by script.
// The shot button, E and the pad are fed where the game reads them; the ball is the real Rigidbody.
// With AMHERST_SHOTS_DIR set it also takes pictures.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool Hoops21TestShot=>castHeld.Contains(Key.Z);
        internal void Hoops21CastTap(Key key)=>castTaps.Add(key);
        internal void Hoops21CastClear()=>castTaps.Clear();
        internal void Hoops21CastHold(Key key,bool down){if(down)castHeld.Add(key);else castHeld.Remove(key);}
        // On foot at exactly this spot, the car left well behind.
        internal void Hoops21Put(Vector2 at,float bearing){
            Events16OnFoot();
            Teleport(at-WorldData.Direction(bearing)*9,bearing);
            Events16OnFoot();
            player=lastPose=at;heading=bodyAngle=bearing;
        }
        internal void Hoops21CarHere(){parked=player;}
        internal bool Hoops21Swinging=>street13Swing>=0;
        // At the end of a frame: PosePerson puts the body back before, Hoops21Lift lifts it after.
        internal float Hoops21BodyUp=>activePerson.body.localPosition.y;
        internal void Hoops21Watch(bool on){
            if(!on){ReleaseCamera();return;}
            var at=walker.position;var right=walker.right;var ahead=walker.forward;
            HoldCamera(at+right*2.9f+ahead*1.5f+Vector3.up*1.5f,at+ahead*.2f+Vector3.up*1.35f,46);
        }
        internal bool Hoops21Walks=>Move10Active;
        internal bool Hoops21CastLive(Events16Rig rig)=>rig!=null&&rig.root&&rig.root.activeInHierarchy&&rig.held is CastRig cast&&cast.body;
        internal bool Hoops21InCastPool(Events16Rig rig)=>rig!=null&&rig.root&&events16CastRoot&&rig.root.transform.parent==events16CastRoot;
    }

    public sealed partial class Hoops21Host
    {
        internal bool hoops21Jumping;
        internal bool Hoops21OppBodyLive=>hoops21Game!=null&&hoops21Game.Hoops21CastLive(hoops21Rig);
        internal bool Hoops21OppInCastPool=>hoops21Game!=null&&hoops21Game.Hoops21InCastPool(hoops21Rig);
        internal GameObject Hoops21OppRoot=>hoops21Rig?.root;
        // A whole flight at once, with the same launch and the same solver steps as play.
        internal bool Hoops21Try(Hoops21Rim rim,Vector2 from,float error,float skill=1,float high=0){
            Hoops21Shoot(rim,from,error,false,skill,high);
            float ground=hoops21Game.Hoops21Ground(rim.map);
            for(int i=0;i<1200&&!hoops21Resolved;i++)Hoops21Solve(ground);
            bool made=hoops21Made;
            Hoops21GoHome();
            return made;
        }
    }

    [DefaultExecutionOrder(140)]
    public sealed class Hoops21Probe:MonoBehaviour
    {
        Homecoming game;
        Hoops21Host host;
        int fails,shots,loggedExceptions;
        string folder,firstException="";
        bool watchingLog;

        void Start(){
            host=GetComponent<Hoops21Host>();
            folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            StartCoroutine(Run());
        }
        void OnDestroy(){WatchLog(false);}
        void OnLog(string condition,string stack,LogType type){
            if(type!=LogType.Exception)return;
            loggedExceptions++;
            if(firstException.Length==0)firstException=condition;
        }
        void WatchLog(bool on){
            if(watchingLog==on)return;
            watchingLog=on;
            if(on){loggedExceptions=0;firstException="";Application.logMessageReceived+=OnLog;}
            else Application.logMessageReceived-=OnLog;
        }
        void Line(bool pass,string what,string numbers=""){
            if(pass)Debug.Log("PROBE PASS hoops21 "+what+" "+numbers);
            else{fails++;Debug.Log("PROBE FAIL hoops21 "+what+" "+numbers);}
        }
        static IEnumerator Frames(int n){for(int i=0;i<n;i++)yield return null;}
        static IEnumerator Until(Func<bool> done,float seconds){
            float end=Time.realtimeSinceStartup+seconds;
            while(!done()&&Time.realtimeSinceStartup<end)yield return null;
        }
        IEnumerator Picture(string name){
            if(string.IsNullOrEmpty(folder))yield break;
            Directory.CreateDirectory(folder);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"hoops21-"+(++shots).ToString("00")+"-"+name+".png"));
            yield return Frames(4);
        }
        IEnumerator Stand(Vector2 at,Vector2 look){
            game.Hoops21Put(at,WorldData.Heading(look-at));
            yield return Frames(20);
        }
        IEnumerator Press(Key key,int frames){
            game.Hoops21CastHold(key,true);
            yield return Frames(frames);
            game.Hoops21CastHold(key,false);
            yield return Frames(2);
        }
        IEnumerator HoldE(){
            game.Hoops21CastHold(Key.E,true);
            float end=Time.realtimeSinceStartup+2;
            var mode=host.hoops21Mode;
            while(host.hoops21Mode==mode&&Time.realtimeSinceStartup<end)yield return null;
            game.Hoops21CastHold(Key.E,false);
            yield return Frames(2);
        }
        // Quits an active game through the same long E hold the player uses.
        IEnumerator HoldQuit(){
            game.Hoops21CastHold(Key.E,true);
            float end=Time.realtimeSinceStartup+5;
            while(host.hoops21Mode!=Hoops21Host.Hoops21Mode.None&&Time.realtimeSinceStartup<end)yield return null;
            game.Hoops21CastHold(Key.E,false);
            yield return Frames(2);
        }
        // Starts a HORSE match through the same E and digit inputs the player uses.
        IEnumerator StartHorse(Hoops21Place place,Hoops21Rim rim){
            if(host.hoops21State!=Hoops21Host.Hoops21Ball.Held){
                if(host.hoops21State!=Hoops21Host.Hoops21Ball.Home)host.Hoops21GoHome();
                yield return Stand(place.home+(rim.map-place.home).normalized*.9f,place.home);
                yield return Press(Key.E,3);
            }
            yield return Stand(rim.map+rim.dir*5,rim.map);
            yield return Press(Key.E,3);
            if(host.hoops21Mode==Hoops21Host.Hoops21Mode.Menu)yield return Digit(Key.Digit3);
            if(host.hoops21Mode==Hoops21Host.Hoops21Mode.Stake)yield return HoldE();
        }
        // Releases early so the turn passes to the opponent through normal shot input.
        IEnumerator QuickMiss(){
            yield return Frames(2);
            game.Hoops21CastHold(Key.Z,true);
            yield return Until(()=>host.hoops21Charge>0,2);
            yield return Frames(2);
            game.Hoops21CastHold(Key.Z,false);
            yield return Frames(2);
        }
        IEnumerator Digit(Key key){
            game.Hoops21CastTap(key);
            yield return null;
            game.Hoops21CastClear();
            yield return null;
        }
        // A tap of the punch key: did the player swing at somebody?
        bool swung;
        IEnumerator Punch(){
            swung=false;
            game.Hoops21CastTap(Key.Z);
            yield return null;
            swung|=game.Hoops21Swinging;
            game.Hoops21CastClear();
            for(int i=0;i<3;i++){yield return null;swung|=game.Hoops21Swinging;}
        }
        // Holds the shot button and lets go at the top, then waits for the ball to settle the matter.
        IEnumerator Shoot(){
            yield return Frames(2);
            int before=host.hoops21Shots;
            game.Hoops21CastHold(Key.Z,true);
            float end=Time.realtimeSinceStartup+5;
            yield return null;
            while(host.hoops21Charge+Valley.Dt*.5f<Hoops21Host.Hoops21Top&&Time.realtimeSinceStartup<end)yield return null;
            game.Hoops21CastHold(Key.Z,false);
            yield return Until(()=>host.hoops21Shots>before&&host.hoops21Resolved,8);
        }

        IEnumerator Run(){
            float boot=Time.realtimeSinceStartup+60;
            while((Homecoming.Game==null||!Homecoming.Game.Hoops21Alive||host.hoops21Game==null)&&Time.realtimeSinceStartup<boot)yield return null;
            game=Homecoming.Game;
            if(game==null||host.hoops21Game==null){Debug.Log("PROBE FAIL hoops21 boot");Application.Quit();yield break;}
            yield return Frames(60);
            string saved=(Homecoming.U4Save.Get(Hoops21Host.Hoops21Key)??"");
            host.hoops21Jumping=true;
            game.StreetPay(200-game.StreetCash,"probe");

            // ---- the table
            var places=host.hoops21Places;
            Line(places.Length>=6,"places listed",places.Length.ToString());
            int standing=0;
            for(int i=places.Length-1;i>=0;i--){
                var p=places[i];
                yield return Stand(p.anchor+new Vector2(3,3),p.anchor);
                yield return Until(()=>p.state!=0,90);      // the search is rationed by the frame
                if(p.state!=1){Debug.Log("AMHERST hoops21 probe: no hoop at "+p.name);continue;}
                standing++;
                yield return Stand(p.rims[0].map+p.rims[0].dir*6,p.rims[0].map);
                yield return Until(()=>host.hoops21At==i,10);
                Line(host.hoops21At==i,p.name+" live");
                if(host.hoops21At!=i)continue;
                foreach(var r in p.rims){
                    float high=r.y-game.Hoops21Ground(r.map);
                    Line(high>2.7f&&high<3.4f,p.name+" ring height",high.ToString("0.00"));
                    Line(host.Hoops21Try(r,r.map+r.dir*Hoops21Host.Hoops21Line,0),p.name+" free throw drops");
                }
                yield return Picture("place-"+i);
            }
            Line(standing>=6,"six places or more",standing.ToString());

            // ---- our own poles are solid
            foreach(var p in places){
                if(!p.made||p.state!=1)continue;
                var r=p.rims[0];
                var pole=r.map-r.dir*r.pole;
                yield return Stand(pole+r.dir*2,pole);
                float nearest=99;
                game.Hoops21CastHold(Key.W,true);
                for(float end=Time.time+2.5f;Time.time<end;){yield return null;nearest=Mathf.Min(nearest,Vector2.Distance(game.Events16Player,pole));}
                game.Hoops21CastHold(Key.W,false);
                Line(game.Hoops21Walks&&nearest<.8f&&nearest>.25f,"the pole stops a walker",p.name+" "+nearest.ToString("0.00"));
                break;
            }

            // ---- shooting by the numbers, at Cherry Lane
            var home=places[0];
            yield return Stand(home.home+new Vector2(.9f,0),home.home);
            yield return Until(()=>host.hoops21At==0,10);
            if(home.state!=1||host.hoops21At!=0){Line(false,"Cherry Lane ready");Finish(saved);yield break;}
            var rim=home.rims[0];
            int made=0;
            for(int a=-60;a<=60;a+=30)if(host.Hoops21Try(rim,rim.map+Hoops21Host.Hoops21Turn(rim.dir,a)*Hoops21Host.Hoops21Line,0))made++;
            Line(made==5,"perfect from the line always drops",made+" of 5");
            made=0;
            for(int i=0;i<200;i++){
                if(host.Hoops21Try(rim,rim.map+rim.dir*Hoops21Host.Hoops21Arc,0))made++;
                if(i%40==39)yield return null;
            }
            Line(made>=150&&made<=190,"perfect from the arc about 85 %",(made/2f).ToString("0")+" %");
            Line(!host.Hoops21Try(rim,rim.map+rim.dir*Hoops21Host.Hoops21Line,-.35f),"an early release misses");
            Line(host.Hoops21Try(rim,rim.map+rim.dir*.3f,0),"layup from under the ring");
            for(int s=-1;s<=1;s+=2){
                var wing=rim.map+Hoops21Host.Hoops21Turn(rim.dir,45*s)*2.4f;
                Line(host.Hoops21Bank(rim,host.Hoops21Release(rim,wing),out _),"wing shot is aimed at the glass",s.ToString());
                Line(host.Hoops21Try(rim,wing,0),"bank shot drops",s.ToString());
            }
            yield return Frames(5);

            // ---- take, dribble, shoot by the buttons
            host.Hoops21GoHome();
            yield return Stand(home.home+(rim.map-home.home).normalized*.9f,home.home);
            yield return Press(Key.E,3);
            Line(host.hoops21State==Hoops21Host.Hoops21Ball.Held,"E takes the ball",host.hoops21State.ToString());
            Line(Hoops21Host.Hoops21Owns&&Hoops21Host.Hoops21Speed(8)<8&&Hoops21Host.Hoops21Speed(1.6f)==1.6f,"a ball slows a sprint and stops punches");
            float low=99,top=-99;
            game.Hoops21CastHold(Key.W,true);
            for(int i=0;i<90;i++){
                yield return null;
                float y=host.hoops21Body.position.y-game.Hoops21Ground(game.Events16Player);
                low=Mathf.Min(low,y);top=Mathf.Max(top,y);
                if(i==45)yield return Picture("dribble");
                if(i==60)game.Hoops21Watch(true);
                if(i==62)yield return Picture("dribble-side");
                if(i==70)game.Hoops21Watch(false);
            }
            game.Hoops21CastHold(Key.W,false);
            Line(top-low>.3f,"dribbles while walking",low.ToString("0.00")+" to "+top.ToString("0.00"));
            yield return Stand(rim.map+rim.dir*Hoops21Host.Hoops21Line,rim.map);
            game.Hoops21CastHold(Key.Z,true);
            yield return Frames(6);game.Hoops21Watch(true);yield return Frames(8);
            yield return new WaitForEndOfFrame();
            float up=game.Hoops21BodyUp;
            yield return Picture("aim");
            Line(up>.1f,"the shooter leaves the ground",up.ToString("0.00"));
            yield return Frames(14);yield return Picture("top");
            game.Hoops21CastHold(Key.Z,false);
            yield return Frames(5);yield return Picture("release");
            yield return Until(()=>host.hoops21Resolved,8);
            yield return Frames(30);
            host.Hoops21Take();
            int hits=host.hoops21Hits;
            yield return Shoot();
            Line(host.hoops21Hits==hits+1,"free throw by the button",(host.hoops21Hits-hits)+" of 1");
            yield return Picture("after-shot");

            // ---- looking around takes the buttons back
            host.Hoops21Take();
            yield return Frames(3);
            yield return Digit(Key.Tab);
            int had=host.hoops21Shots;
            game.Hoops21CastHold(Key.Z,true);
            yield return Frames(10);
            bool charged=host.hoops21Charge>0;
            game.Hoops21CastHold(Key.Z,false);
            yield return Press(Key.E,3);
            Line(game.Hoops21Inspecting&&!charged&&host.hoops21Shots==had&&host.hoops21Mode==Hoops21Host.Hoops21Mode.None&&host.hoops21State==Hoops21Host.Hoops21Ball.Held,
                "nothing shoots while looking around",host.hoops21State.ToString());
            yield return Digit(Key.Tab);

            // ---- the gamepad
            var pad=InputSystem.AddDevice<Gamepad>();
            host.Hoops21Take();
            yield return Frames(3);
            int fired=host.hoops21Shots;
            InputSystem.QueueStateEvent(pad,new GamepadState(GamepadButton.West));
            yield return Frames(20);
            float charge=host.hoops21Charge;
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return Frames(4);
            Line(charge>0&&host.hoops21Shots==fired+1,"pad X goes up and lets go",charge.ToString("0.00"));
            InputSystem.RemoveDevice(pad);
            yield return Until(()=>host.hoops21Resolved,8);

            // ---- the street and the clock
            host.Hoops21GoHome();
            var ball=host.hoops21Body.position;
            var map=new Vector2(ball.x,-ball.z);
            bool struck=host.Hoops21Hit(map-Vector2.right,Vector2.right,10,4.4f,1.9f,game.Hoops21Ground(map));
            Line(struck&&host.hoops21State==Hoops21Host.Hoops21Ball.Loose&&host.hoops21Body.linearVelocity.magnitude>5,"a car sends the ball off",
                host.hoops21Body.linearVelocity.magnitude.ToString("0.0"));
            yield return Frames(30);
            host.hoops21Away=Hoops21Host.Hoops21Return-.02f;
            yield return Frames(5);
            Line(host.hoops21State==Hoops21Host.Hoops21Ball.Home,"ball comes back after a minute",host.hoops21State.ToString());

            // ---- the prompt and Around the World
            host.Hoops21Take();
            yield return Stand(rim.map+rim.dir*5,rim.map);
            yield return Press(Key.E,3);
            Line(host.hoops21Mode==Hoops21Host.Hoops21Mode.Menu,"E opens the games",host.hoops21Mode.ToString());
            yield return Picture("menu");
            yield return Press(Key.E,3);
            Line(host.hoops21Pick==1,"E moves down the list",host.hoops21Pick.ToString());
            yield return HoldE();
            Line(host.hoops21Mode==Hoops21Host.Hoops21Mode.World,"holding E picks Around the World",host.hoops21Mode.ToString());
            int cash=game.StreetCash,spots=0;
            for(int i=0;i<7&&host.hoops21Mode==Hoops21Host.Hoops21Mode.World;i++){
                yield return Stand(host.hoops21Mark,rim.map);
                yield return Until(()=>host.hoops21State==Hoops21Host.Hoops21Ball.Held,6);
                if(i==2)yield return Picture("world");
                int at=host.hoops21Spot;
                yield return Shoot();
                yield return Frames(3);
                if(host.hoops21Spot>at||host.hoops21Mode!=Hoops21Host.Hoops21Mode.World)spots++;
            }
            Line(spots==7&&host.hoops21Record.bestHits==7,"seven spots",spots+" best "+host.hoops21Record.bestHits);
            Line(game.StreetCash==cash+36,"paid by hits",(game.StreetCash-cash)+" 36");
            yield return Frames(120);
            host.Hoops21Take();
            host.Hoops21PickOption(1);
            cash=game.StreetCash;
            host.hoops21Time=.05f;
            yield return Frames(10);
            Line(host.hoops21Mode==Hoops21Host.Hoops21Mode.None&&game.StreetCash==cash,"the clock ends it",host.hoops21Mode.ToString());

            // ---- HORSE
            Line(Hoops21Host.Hoops21Hours(9)==1&&Hoops21Host.Hoops21Hours(15)==2&&Hoops21Host.Hoops21Hours(12.5f)==0,"who is there when");
            Valley.RequestHour(15,true);
            yield return Until(()=>Hoops21Host.Hoops21Hours(Valley.Hour)==2&&host.hoops21OppHere,8);
            Line(host.hoops21OppHere&&!host.hoops21Teacher,"students in the afternoon",Valley.Hour.ToString("0.0"));
            Valley.RequestHour(9,true);
            yield return Until(()=>host.hoops21OppHere&&host.hoops21Teacher,8);
            Line(host.hoops21OppHere&&host.hoops21Teacher,"the coach in the morning",Valley.Hour.ToString("0.0"));
            int coach=0,kid=0;
            for(int i=0;i<100;i++){
                float d=3+3.8f*(i%10)/9f;
                var from=rim.map+Hoops21Host.Hoops21Turn(rim.dir,-70+140*((i*7+i/10)%10)/9f)*d;
                if(host.Hoops21Try(rim,from,0,Hoops21Host.Hoops21Skill(true,d),2.2f))coach++;
                if(host.Hoops21Try(rim,from,0,Hoops21Host.Hoops21Skill(false,d),2.2f))kid++;
                if(i%20==19)yield return null;
            }
            Line(coach>=70&&coach>kid+10,"the coach is very good","coach "+coach+" %, students "+kid+" %");
            yield return Picture("coach");
            host.Hoops21Take();
            yield return Stand(rim.map+rim.dir*5,rim.map);
            yield return Press(Key.E,3);
            yield return Digit(Key.Digit3);
            Line(host.hoops21Mode==Hoops21Host.Hoops21Mode.Stake&&host.hoops21Stake==5,"HORSE asks for a stake",host.hoops21Mode+" "+host.hoops21Stake);
            for(int i=0;i<3;i++)yield return Press(Key.E,3);
            Line(host.hoops21Stake==20,"E raises the stake",host.hoops21Stake.ToString());
            yield return HoldE();
            Line(host.hoops21Mode==Hoops21Host.Hoops21Mode.Horse,"holding E starts",host.hoops21Mode.ToString());
            // Space in the middle of it is a jump and nothing more.
            yield return Frames(3);
            int stake=game.StreetCash;
            game.Hoops21CastTap(Key.Space);
            yield return null;
            game.Hoops21CastClear();
            bool flew=false;
            for(float end=Time.time+1.5f;Time.time<end;){yield return null;flew|=game.Hoops21Airborne;}
            Line(flew&&host.hoops21Mode==Hoops21Host.Hoops21Mode.Horse&&host.hoops21State==Hoops21Host.Hoops21Ball.Held&&game.StreetCash==stake,
                "a jump does not end the game","airborne "+flew+" "+host.hoops21Mode+" "+host.hoops21State);
            // A real miss hands the turn over; then the coach walks to a spot and shoots.
            game.Hoops21CastHold(Key.Z,true);
            yield return Frames(4);
            game.Hoops21CastHold(Key.Z,false);
            yield return Frames(3);
            bool flying=host.hoops21State==Hoops21Host.Hoops21Ball.Shot;
            yield return Punch();
            Line(flying&&!swung,"no punch while the shot is in the air",host.hoops21State.ToString());
            yield return Until(()=>host.hoops21Turn==Hoops21Host.Hoops21Side.TheirCall,10);
            Line(host.hoops21Turn==Hoops21Host.Hoops21Side.TheirCall,"a miss passes the turn",host.hoops21Turn.ToString());
            yield return Punch();
            Line(!swung,"no punch in the opponent's turn",host.hoops21Turn.ToString());
            yield return Until(()=>host.hoops21State==Hoops21Host.Hoops21Ball.Shot,20);
            Line((host.hoops21OppAt-host.hoops21Mark).sqrMagnitude<.1f&&host.hoops21State==Hoops21Host.Hoops21Ball.Shot,"the coach walks out and shoots");
            yield return Picture("horse");
            yield return Until(()=>host.hoops21Turn!=Hoops21Host.Hoops21Side.TheirCall,10);
            Line(host.hoops21Turn!=Hoops21Host.Hoops21Side.TheirCall,"and it is your turn again",host.hoops21Turn.ToString());
            // Letters and money, by the rules.
            host.hoops21NextPending=false;
            host.hoops21Turn=Hoops21Host.Hoops21Side.YouMatch;host.hoops21YourLetters=0;
            host.Hoops21HorseNext(false);
            Line(host.hoops21YourLetters==1&&host.hoops21Turn==Hoops21Host.Hoops21Side.TheirCall,"missing a match costs a letter",host.hoops21YourLetters.ToString());
            host.hoops21Turn=Hoops21Host.Hoops21Side.TheirMatch;host.hoops21TheirLetters=4;
            cash=game.StreetCash;
            host.Hoops21HorseNext(false);
            Line(host.hoops21Mode==Hoops21Host.Hoops21Mode.None&&game.StreetCash==cash+20,"their fifth letter wins the stake",(game.StreetCash-cash)+" 20");
            host.Hoops21HorseBegin(10);
            host.hoops21Turn=Hoops21Host.Hoops21Side.YouMatch;host.hoops21YourLetters=4;
            cash=game.StreetCash;
            host.Hoops21HorseNext(false);
            Line(host.hoops21Mode==Hoops21Host.Hoops21Mode.None&&game.StreetCash==cash-10,"your fifth letter loses it",(game.StreetCash-cash)+" -10");
            host.Hoops21HorseBegin(15);
            cash=game.StreetCash;
            yield return Stand(rim.map+rim.dir*30,rim.map);
            yield return Frames(5);
            Line(host.hoops21Mode==Hoops21Host.Hoops21Mode.None&&game.StreetCash==cash-15,"walking off forfeits",(game.StreetCash-cash)+" -15");
            yield return Stand(rim.map+rim.dir*5,rim.map);
            host.Hoops21Take();
            host.Hoops21HorseBegin(15);
            cash=game.StreetCash;
            host.hoops21Jumping=false;
            yield return Stand(rim.map+rim.dir*16,rim.map);
            yield return Frames(5);
            Line(host.hoops21Mode==Hoops21Host.Hoops21Mode.None&&game.StreetCash==cash&&host.hoops21State==Hoops21Host.Hoops21Ball.Home,
                "a teleport calls it off, no money, ball goes home",host.hoops21State.ToString());
            host.hoops21Jumping=true;
            game.StreetPay(-game.StreetCash,"probe");
            host.Hoops21HorseBegin(50);
            Line(host.hoops21Mode!=Hoops21Host.Hoops21Mode.Horse,"no stake without the money");

            // ---- with no game and no ball, the punch is back (so the checks above mean something)
            yield return Stand(rim.map+rim.dir*9,rim.map);
            host.Hoops21GoHome();
            yield return Frames(60);
            yield return Punch();
            Line(swung,"the punch comes back afterwards");
            yield return Frames(60);
            game.StreetSetStars(0);                     // in case somebody was standing there

            // ---- opponent body destroyed mid-match when the cast pool is rebuilt, then a second match starts
            if(Events16Host.Live!=null)Events16Host.Live.Events16ProbeHush();
            Valley.RequestHour(9,true);
            game.StreetPay(100-game.StreetCash,"probe");
            yield return Stand(rim.map+rim.dir*5,rim.map);
            yield return Until(()=>host.hoops21OppHere&&host.Hoops21OppBodyLive,8);
            if(!host.Hoops21OppInCastPool){
                // Headless runs skip Events16Start, so create the cast pool before the match.
                game.Events16CastStart();
                host.Hoops21OpponentDrop();
                yield return Until(()=>host.hoops21OppHere&&host.Hoops21OppBodyLive&&host.Hoops21OppInCastPool,8);
            }
            WatchLog(true);
            yield return StartHorse(home,rim);
            bool firstStarted=host.hoops21Mode==Hoops21Host.Hoops21Mode.Horse;
            yield return Until(()=>host.Hoops21OppBodyLive,4);
            yield return Frames(6);
            var destroyedBody=host.Hoops21OppRoot;
            bool hadPooledBody=destroyedBody!=null&&host.Hoops21OppInCastPool;
            // Rebuild the shared street-events cast pool so Unity destroys the opponent's GameObject without clearing rig.held.
            game.Events16CastDispose();
            game.Events16CastStart();
            int dropFrame=Time.frameCount;
            yield return Frames(2);
            bool bodyDestroyed=hadPooledBody&&!destroyedBody;
            if(firstStarted){
                yield return QuickMiss();
                yield return Until(()=>host.hoops21Turn==Hoops21Host.Hoops21Side.TheirCall||host.hoops21Turn==Hoops21Host.Hoops21Side.TheirMatch,12);
                yield return Until(()=>host.hoops21State==Hoops21Host.Hoops21Ball.Theirs,15);
                yield return Until(()=>host.hoops21State==Hoops21Host.Hoops21Ball.Shot,10);
                yield return Until(()=>host.hoops21Turn==Hoops21Host.Hoops21Side.You||host.hoops21Turn==Hoops21Host.Hoops21Side.YouMatch,12);
            }
            while(Time.frameCount-dropFrame<65)yield return null;
            int playedFrames=Time.frameCount-dropFrame;
            yield return HoldQuit();
            bool firstEnded=host.hoops21Mode==Hoops21Host.Hoops21Mode.None;
            yield return StartHorse(home,rim);
            var secondMode=host.hoops21Mode;
            bool secondStarted=secondMode==Hoops21Host.Hoops21Mode.Horse;
            yield return Frames(4);
            bool bodyLiveAgain=bodyDestroyed&&host.Hoops21OppBodyLive&&host.Hoops21OppRoot!=destroyedBody;
            bool ballReached=false,oppShot=false;
            if(secondStarted){
                yield return QuickMiss();
                yield return Until(()=>host.hoops21Turn==Hoops21Host.Hoops21Side.TheirCall||host.hoops21Turn==Hoops21Host.Hoops21Side.TheirMatch,12);
                yield return Until(()=>host.hoops21State==Hoops21Host.Hoops21Ball.Theirs,15);
                ballReached=host.hoops21State==Hoops21Host.Hoops21Ball.Theirs;
                yield return Until(()=>host.hoops21State==Hoops21Host.Hoops21Ball.Shot,10);
                oppShot=host.hoops21State==Hoops21Host.Hoops21Ball.Shot;
                yield return HoldQuit();
            }
            bool scriptLive=host.enabled&&!host.hoops21Fault&&!Valley.Failed("hoops21");
            WatchLog(false);
            Line(firstStarted&&firstEnded&&secondStarted&&playedFrames>=60,"second match starts after opponent despawn",
                "frames "+playedFrames+" mode "+secondMode);
            Line(scriptLive,"script stays enabled after opponent despawn","enabled "+host.enabled+" fault "+host.hoops21Fault);
            Line(bodyLiveAgain,"opponent has a live body again","dropped "+bodyDestroyed+" live "+host.Hoops21OppBodyLive);
            Line(ballReached,"ball reaches opponent in second match",ballReached.ToString());
            Line(oppShot,"opponent shoots in second match",oppShot.ToString());
            Line(loggedExceptions==0,"no exception logged after opponent despawn",
                loggedExceptions==0?"0":loggedExceptions+" "+firstException);

            // ---- the car, and the save
            game.StreetPay(100-game.StreetCash,"probe");
            yield return Stand(rim.map+rim.dir*5,rim.map);
            host.Hoops21Take();
            host.Hoops21HorseBegin(15);
            yield return Frames(3);
            int cashed=game.StreetCash;
            game.Hoops21CarHere();
            game.Events16Board();
            yield return Frames(20);
            Line(!game.Events16Afoot&&host.hoops21State!=Hoops21Host.Hoops21Ball.Held,"getting into the car leaves the ball",host.hoops21State.ToString());
            Line(host.hoops21Mode==Hoops21Host.Hoops21Mode.None&&game.StreetCash==cashed-15,"driving off in HORSE costs the stake",(game.StreetCash-cashed)+" -15");
            Finish(saved);
        }
        void Finish(string saved){
            Line((Homecoming.U4Save.Get(Hoops21Host.Hoops21Key)??"")==saved,"the test writes no save");
            Line(fails==0,"probe",fails+" fails");
            Application.Quit();
        }
    }
}
#endif
