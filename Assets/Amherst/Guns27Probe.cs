#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static Amherst.WorldData;

// -guns27Probe (with -amherstTest -detail): guns, health and death, played by script. The weapon
// keys and buttons come from a keyboard, a mouse and a pad that exist only here.
// Pictures go to AMHERST_SHOTS_DIR, else AMHERST_OUTPUT.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed class Guns27Runner:MonoBehaviour{
            public void Begin(Homecoming game)=>StartCoroutine(game.Guns27Probe());
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Guns27ProbeBoot(){
            if(!Valley.Has("-guns27Probe"))return;
            var go=new GameObject("guns27 probe");
            DontDestroyOnLoad(go);
            go.AddComponent<Guns27Boot>();
        }
        sealed class Guns27Boot:MonoBehaviour{
            void Update(){
                if(Game==null||!Game.ready||!Game.street13On)return;
                Game.gameObject.AddComponent<Guns27Runner>().Begin(Game);
                Destroy(gameObject);
            }
        }

        int guns27Fails;
        Keyboard guns27Keys;Mouse guns27Mouse;Gamepad guns27Pad;
        Vector2 guns27From,guns27Along,guns27Spot;
        string guns27Shots_;

        void Guns27Check(bool ok,string what,string numbers){
            if(!ok)guns27Fails++;
            Debug.Log(ok?$"PROBE PASS guns27 {what} ({numbers})":$"PROBE FAIL guns27 {what} {numbers}");
        }
        static IEnumerator Guns27Wait(float seconds){
            for(float t=0;t<seconds;t+=Mathf.Min(.066f,Time.unscaledDeltaTime))yield return null;
        }
        // Nobody else about, no cars, no police, no stars.
        void Guns27Empty(){
            folkScale=0;traffic.Clear();
            if(folkReady)for(int i=0;i<folks.Length;i++)if(folks[i].alive)FolkRemove(i);
            foreach(var o in street13Officers)if(o.on)Guns27Bury(o);
            StreetSetStars(0);Street13PoliceClear();
            guns27Shooter=new Guns27Armed{slot=-1};guns27FiredAt=-99;
            for(int i=0;i<guns27Drops.Length;i++)guns27Drops[i].on=false;
            street13Health=Street13MaxHealth;
        }
        // No police cars: the officers a check needs are put there by hand.
        void Guns27NoCars(){
            street13Spawn=10;
            foreach(var c in street13Cops)if(c.on&&!c.sent){c.on=false;c.go.SetActive(false);}
            traffic.Clear();
        }
        void Guns27Stand(){
            if(!walking){ParkPhysics();parked=guns27Spot-guns27Along*14;parkedHeading=Heading(guns27Along);walking=true;}
            player=lastPose=guns27Spot;speed=gaze=pitch=0;heading=bodyAngle=yaw=Heading(guns27Along);
        }
        int Guns27Person(Vector2 at,bool carries){
            int slot=FolkSlot();
            while(Guns27Carries(folkSerial+1)!=carries)folkSerial++;
            var f=FolkMake(slot,at,Heading(player-at));
            f.pinned=true;f.jogger=false;f.wear&=unchecked((ushort)~Child22);f.state=FolkState.Standing;
            return slot;
        }
        void Guns27Hold(int slot,Vector2 at){
            var f=folks[slot];
            if(!f.alive||f.rag!=null)return;
            f.map=at;f.flee=f.gawk=0;f.pinned=true;f.pace=0;f.vel=default;f.state=FolkState.Standing;
        }
        Street13Officer Guns27Cop(int index,Vector2 at){
            var o=street13Officers[index];
            o.on=true;o.cop=index;o.map=at;o.heading=Heading(player-at);o.phase=o.clock=o.arrest=o.down=0;o.cool=99;o.hits=0;o.guns27Drawn=o.guns27Warned=false;
            o.rig.body.gameObject.SetActive(true);
            Street13Stand(o,0);
            return o;
        }
        IEnumerator Guns27Picture(string name){
            yield return new WaitForEndOfFrame();
            if(guns27Shots_!=null)ScreenCapture.CaptureScreenshot(Path.Combine(guns27Shots_,"guns27-"+name+".png"));
            yield return null;yield return null;
        }
        // 'side' in metres to the right of 'at', 'ahead' along the road.
        void Guns27View(Vector2 at,float side,float ahead,float up,float fov){
            var right=new Vector2(-guns27Along.y,guns27Along.x);
            var eye=at+right*side+guns27Along*ahead;
            HoldCamera(data.World(eye,up),data.World(at,1.15f),fov);
        }

        // Down at something on the ground.
        void Guns27Down(Vector2 at){
            var right=new Vector2(-guns27Along.y,guns27Along.x);
            HoldCamera(data.World(at+right*.6f-guns27Along*.8f,1.2f),data.World(at,.02f),35);
        }

        // -------------------------------------------------------- the devices
        IEnumerator Guns27Key(Key key){
            InputSystem.QueueStateEvent(guns27Keys,new KeyboardState(key));yield return null;
            InputSystem.QueueStateEvent(guns27Keys,new KeyboardState());yield return null;
        }
        void Guns27Buttons(bool right,bool left){
            var state=new MouseState();
            if(right)state=state.WithButton(MouseButton.Right);
            if(left)state=state.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(guns27Mouse,state);
        }
        void Guns27PadState(float lt,float rt,GamepadButton? button=null){
            var state=new GamepadState{leftTrigger=lt,rightTrigger=rt};
            if(button!=null)state=state.WithButton(button.Value);
            InputSystem.QueueStateEvent(guns27Pad,state);
        }
        IEnumerator Guns27PadTap(GamepadButton button){
            Guns27PadState(0,0,button);yield return null;yield return null;
            Guns27PadState(0,0);yield return null;yield return null;
        }
        // Turn and tilt until the dot is on 'target'.
        IEnumerator Guns27AimAt(System.Func<Vector3> target){
            for(int i=0;i<40;i++){
                var d=(target()-lens.transform.position).normalized;
                heading=Heading(new Vector2(d.x,-d.z));gaze=0;
                pitch=(Mathf.Asin(d.y)*Mathf.Rad2Deg-Guns27LevelDeg)/Guns27PitchDeg;
                yield return null;
            }
        }
        IEnumerator Guns27Click(){
            Guns27Buttons(true,true);yield return null;
            Guns27Buttons(true,false);yield return Guns27Wait(.45f);
        }

        IEnumerator Guns27Probe(){
            float t;
            yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;
            guns27Shots_=System.Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")
                ??System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            guns27Keys=InputSystem.AddDevice<Keyboard>();guns27Mouse=InputSystem.AddDevice<Mouse>();
            guns27Raw=true;
            if(Events16Host.Live!=null)Events16Host.Live.mugger20ProbeOff=true;

            // The longest straight stretch of a through road off the campus, level and off the bridges.
            float longest=0;
            foreach(var road in data.roads){
                if(road.type<2)continue;
                for(int i=1;i<road.points.Length;i++){
                    Vector2 a=road.points[i-1],b=road.points[i];
                    float length=Vector2.Distance(a,b);
                    if(length<=longest||length>600||(a-new Vector2(0,500)).sqrMagnitude>2500*2500||data.spans.At((a+b)*.5f)!=null
                        ||Guns27NoDraw(a)||Guns27NoDraw((a+b)*.5f))continue;
                    longest=length;guns27From=a;guns27Along=(b-a)/length;
                }
            }
            var across=new Vector2(-guns27Along.y,guns27Along.x);
            guns27Spot=guns27From+guns27Along*20+across*1.6f;
            Teleport(guns27Spot,Heading(guns27Along));
            yield return Guns27Wait(4);
            Guns27Stand();
            for(t=0;t<10&&!(folkReady&&Rag10On&&Move10Active);t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
            Guns27Check(folkReady&&Rag10On&&Move10Active,"players' walk and rag dolls on",$"folk={folkReady} rag={Rag10On} move10={Move10Active}");
            Guns27Empty();

            // ---- 1. an officer and three blows with the bat
            Arms29Take(1,Arms29.Count-1);
            Arms29Give(2,0);
            var cop=Guns27Cop(0,player+guns27Along*1.9f);
            yield return Guns27Wait(.3f);
            Guns27View(cop.map,-2.2f,.5f,1.3f,35);      // the right hip
            yield return Guns27Wait(.2f);
            yield return Guns27Picture("holster");
            ReleaseCamera();
            int blows=0;
            for(int i=0;i<3&&cop.on&&!cop.guns27Dead;i++){
                for(t=0;t<14&&cop.rag!=null;t+=Mathf.Min(.066f,Time.deltaTime)){
                    street13Stars=1;Guns27NoCars();cop.arrest=0;yield return null;
                }
                Guns27Stand();var stood=player+guns27Along*1.5f;
                for(int k=0;k<20;k++){street13Stars=1;Guns27NoCars();cop.arrest=0;if(cop.rag==null){cop.map=stood;Street13Stand(cop,0);}yield return null;}
                if(!street13Bat)yield return Guns27Key(Key.H);
                float before=cop.guns27Hurt;
                yield return Fight30Punch();
                for(t=0;t<.6f&&!cop.guns27Dead;t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
                blows++;
                Guns27Check(cop.on&&street13Bat&&cop.guns27Hurt-before==Arms29.Rows[2].harm,"bat blow "+blows,
                    $"on={cop.on} held={arms29Held} hurt={before:F0}->{cop.guns27Hurt:F0}");
            }
            bool dropped=false;foreach(var d in guns27Drops)dropped|=d.on;
            Guns27Check(cop.guns27Dead&&blows==3,"an officer dies at the third bat blow",$"blows={blows} dead={cop.guns27Dead} hurt={cop.guns27Hurt:F0}");
            Guns27Check(dropped&&!guns27Owned,"the pistol is on the ground",$"drop={dropped} owned={guns27Owned}");
            if(dropped){
                Vector2 lies=default;foreach(var d in guns27Drops)if(d.on)lies=d.map;
                // Step back before the next pickup tick so the picture shows the actual drop.
                player=lastPose=lies-guns27Along*3;
                Guns27Down(lies);
                yield return Guns27Wait(.3f);
                yield return Guns27Picture("ground");
                ReleaseCamera();
                player=lastPose=lies;
                yield return Guns27Wait(.5f);
            }
            Guns27Check(guns27Owned&&guns27Rounds==12&&guns27Mag==12,"walked over: a pistol with 12 rounds",$"owned={guns27Owned} rounds={guns27Rounds} mag={guns27Mag}");

            // ---- 2. the body
            bool stayed=true;
            for(t=0;t<30;t+=Mathf.Min(.066f,Time.deltaTime)){
                street13Stars=1;Guns27NoCars();
                stayed&=cop.on&&cop.guns27Dead&&(cop.rag!=null&&!cop.rag.rising);
                yield return null;
            }
            StreetSetStars(0);
            cop.guns27DiedAt-=40;
            yield return Guns27Wait(1);
            bool near=cop.on;
            var gone=cop.map;
            Teleport(guns27From+guns27Along*Mathf.Min(longest-5,260),Heading(guns27Along));
            yield return Guns27Wait(3);
            Guns27Check(stayed&&near&&!cop.on,"down for 30 s, kept while near after 70 s, gone when far",$"stayed={stayed} near={near} left={!cop.on} away={Vector2.Distance(player,gone):F0}");
            Guns27Empty();Guns27Stand();
            yield return Guns27Wait(3);
            Guns27Empty();Guns27Stand();

            // ---- keyboard: H draws, the right button aims, the left fires, R reloads
            // Keep only what the officer actually dropped.
            Arms29Take(1,Arms29.FirstGun-1);
            yield return Guns27Key(Key.H);
            yield return Guns27Wait(.2f);     // a tap counts when the key comes up
            Guns27Check(arms29Held==7&&Guns27Out&&TalkFirearm22,"H draws the pistol",$"owned={guns27Owned} held={arms29Held} talk={TalkFirearm22}");
            Guns27Buttons(true,false);
            yield return Guns27Wait(.6f);
            Guns27Check(guns27Aiming&&guns27AimW>.9f,"the right button aims",$"aiming={guns27Aiming} w={guns27AimW:F2}");
            Guns27Give(60);

            // ---- 3. ten shots at people 5, 12 and 25 m away
            foreach(float range in new[]{5f,12f,25f}){
                Guns27Empty();Guns27Stand();guns27Out=true;guns27Mag=12;guns27Rounds=60;
                var at=player+guns27Along*range;
                int slot=Guns27Person(at,false);var f=folks[slot];
                yield return Guns27Wait(.6f);
                System.Func<Vector3> chest=()=>data.World(at,f.lift+1.1f*f.scale);
                int shots=0;float first=0;
                while(shots<5&&!Guns27Dead(f)){
                    Guns27Hold(slot,at);
                    yield return Guns27AimAt(chest);
                    if(range==12&&shots==0){
                        yield return Guns27Picture("aim-behind");
                        Guns27View(player,2.6f,.6f,1.55f,38);yield return Guns27Wait(.2f);yield return Guns27Picture("aim-side");
                        Guns27View(player,.8f,3f,1.7f,38);yield return Guns27Wait(.2f);yield return Guns27Picture("aim-front");
                        ReleaseCamera();
                        yield return Guns27AimAt(chest);
                    }
                    Guns27Hold(slot,at);
                    yield return Guns27Click();
                    shots++;
                    if(shots==1)first=f.guns27HurtId==f.id?f.guns27Hurt:0;
                    StreetSetStars(0);street13Health=Street13MaxHealth;
                }
                Guns27Check(first==40&&shots==3&&Guns27Dead(f)&&f.rag!=null,$"{range:F0} m: down for good at the third body shot",$"first={first:F0} shots={shots} dead={Guns27Dead(f)} rag={f.rag!=null}");
            }
            {
                Guns27Empty();Guns27Stand();guns27Out=true;guns27Mag=12;
                var at=player+guns27Along*8;
                int slot=Guns27Person(at,false);var f=folks[slot];
                yield return Guns27Wait(.6f);
                yield return Guns27AimAt(()=>data.World(at,f.lift+1.63f*f.scale));
                Guns27Hold(slot,at);
                yield return Guns27Click();
                Guns27Check(Guns27Dead(f),"one shot to the head",$"hurt={f.guns27Hurt:F0}");
            }

            // ---- 4. somebody behind a house
            {
                Guns27Empty();Guns27Stand();guns27Out=true;guns27Mag=12;
                Vector2 behind=default;bool found=false;
                Vector2 home=guns27Spot,last=new Vector2(1e6f,0);int tried=0;
                foreach(var road in data.roads){
                    if(found||tried>=12)break;
                    if(road.type<2||road.points.Length<2)continue;
                    var town0=road.points[0];
                    if(town0.sqrMagnitude>1500*1500||Vector2.Distance(town0,last)<250)continue;
                    last=town0;tried++;
                    guns27Spot=town0;Teleport(town0,Heading(guns27Along));
                    yield return Guns27Wait(5);
                    Guns27Empty();Guns27Stand();guns27Out=true;guns27Mag=12;
                    for(int a=0;a<72&&!found;a++){
                        var dir=Direction(a*Mathf.PI/36);
                        for(float r=4;r<40&&!found;r+=.5f){
                            if(!town.InBuilding(player+dir*r))continue;
                            float far=r;while(far<55&&town.InBuilding(player+dir*far))far+=.5f;
                            if(far<55&&far-r>=3){behind=player+dir*(far+1.5f);found=!town.InBuilding(behind);}
                            break;
                        }
                    }
                }
                if(found){
                    int slot=Guns27Person(behind,false);var f=folks[slot];
                    yield return Guns27Wait(.5f);
                    int before=guns27Rounds;
                    for(int i=0;i<2;i++){
                        yield return Guns27AimAt(()=>data.World(behind,f.lift+1.1f));
                        Guns27Hold(slot,behind);
                        yield return Guns27Click();
                        StreetSetStars(0);
                    }
                    Guns27Check(f.guns27HurtId!=f.id&&guns27Rounds==before-2,"a shot through a wall hurts nobody",$"hurt={(f.guns27HurtId==f.id?f.guns27Hurt:0):F0} fired={before-guns27Rounds} at={Vector2.Distance(player,behind):F0}");
                    Vector3 a0=Guns27Chest(player,PlayerSize),b0=Guns27Chest(behind,PlayerSize),high=Vector3.up*40;
                    bool low=Guns27Sight(a0,b0),tall=Guns27Sight(a0+high,b0+high),back=Guns27Sight(b0,a0);
                    Guns27Check(!low&&!tall&&!back,"the house is in the way for both sides and at any height",$"chest={low} 40 m up={tall} back={back}");
                }else Guns27Check(false,"a shot through a wall hurts nobody",$"no house found at {tried} places");
                guns27Spot=home;Teleport(home,Heading(guns27Along));
                yield return Guns27Wait(4);
            }

            // ---- 5. the police
            {
                Guns27Empty();Guns27Stand();guns27Out=true;guns27Mag=12;guns27Rounds=60;
                yield return Guns27AimAt(()=>data.World(player+guns27Along*20,1));
                yield return Guns27Click();
                yield return Guns27Wait(8);
                Guns27Check(StreetStars==0,"a shot nobody hears or sees is no crime",$"stars={StreetStars}");
                int listener=Guns27Person(player-guns27Along*60,false);
                int listenerId=folks[listener].id,roundsBefore=guns27Rounds;
                folkCheck=0; // Exercise crowd thinning before the trigger every time.
                yield return Guns27Click();
                yield return Guns27Wait(.3f);
                bool present=folks[listener].alive&&folks[listener].id==listenerId;
                Guns27Check(StreetStars==2&&guns27Rounds==roundsBefore-1,"a shot heard at 60 m is two stars",
                    $"stars={StreetStars} fired={roundsBefore-guns27Rounds} listener={present} outcome={street13Outcome}");

                Guns27Empty();Guns27Stand();guns27Out=true;
                var at=player+guns27Along*8;
                int slot=Guns27Person(at,false);var f=folks[slot];
                int witness=Guns27Person(player-guns27Along*9,false);
                yield return Guns27Wait(.6f);
                yield return Guns27AimAt(()=>data.World(at,f.lift+1.63f*f.scale));
                Guns27Hold(slot,at);
                yield return Guns27Click();
                for(t=0;t<9;t+=Mathf.Min(.066f,Time.deltaTime)){Guns27Hold(witness,player-guns27Along*9);Guns27NoCars();street13Health=100;yield return null;}
                Guns27Check(Guns27Dead(f)&&StreetStars>=3,"killing a person, seen, is three stars",$"dead={Guns27Dead(f)} stars={StreetStars}");

                Guns27Empty();Guns27Stand();guns27Out=true;guns27Mag=12;
                witness=Guns27Person(player-guns27Along*9,false);
                var o=Guns27Cop(0,player+guns27Along*8);
                yield return Guns27Wait(.3f);
                yield return Guns27AimAt(()=>data.World(o.map,town.WalkLift(o.map)+1.64f*o.rig.stature));
                yield return Guns27Click();
                for(t=0;t<9;t+=Mathf.Min(.066f,Time.deltaTime)){Guns27Hold(witness,player-guns27Along*9);Guns27NoCars();street13Health=100;yield return null;}
                Guns27Check(o.guns27Dead&&StreetStars>=4,"killing an officer, seen, is four stars",$"dead={o.guns27Dead} stars={StreetStars}");
            }
            Guns27Buttons(false,false);

            // ---- 6. who carries
            {
                int carry=0;for(int id=1;id<=5000;id++)if(Guns27Carries(id))carry++;
                float share=carry/50f;
                Guns27Check(share>=3&&share<=5,"4 in 100 of 5000 carry one",$"{share:F2} %");
                Guns27Empty();Guns27Stand();
                guns27Sure=true;
                bool none=true;
                var places=new[]{new Vector2(-1155,83),new Vector2(-1450,585),new Vector2(-213,2112),new Vector2(189,1033),new Vector2(375,612),new Vector2(157,450),new Vector2(1343,1500)};
                foreach(var place in places){
                    int slot=Guns27Person(place,true);
                    none&=Guns27NoDraw(place)&&!Guns27Provoke(slot)&&guns27Shooter.state==0;
                    FolkRemove(slot);
                }
                Guns27Check(none,"nobody draws on campus or by a school",$"places={places.Length}");
            }

            // ---- 7. somebody who carries, struck with the fist
            {
                Guns27Empty();Guns27Stand();Guns27Holster();guns27Sure=true;
                var at=player+guns27Along*1.2f;
                int slot=Guns27Person(at,true);var f=folks[slot];
                int other=Guns27Person(player+guns27Along*9,true);
                yield return Guns27Wait(.5f);
                int shots=guns27ArmedShots;
                castTaps.Add(Key.Z);yield return null;castTaps.Remove(Key.Z);
                yield return Guns27Wait(.4f);
                Guns27Check(guns27Shooter.state is 1 or 2&&guns27Shooter.slot==slot,"struck: preparing or drawing",$"state={guns27Shooter.state} slot={guns27Shooter.slot}");
                Guns27Check(!Guns27Provoke(other),"one armed person at a time",$"state={guns27Shooter.state}");
                bool drew=guns27Shooter.state==2,ran=false,pictured=false;float low=Street13MaxHealth;
                for(t=0;t<30&&!ran;t+=Mathf.Min(.066f,Time.deltaTime)){
                    Guns27NoCars();low=Mathf.Min(low,street13Health);street13Health=Street13MaxHealth;
                    drew|=guns27Shooter.state==2;
                    if(guns27Shooter.state==3&&!pictured){
                        pictured=true;
                        Guns27View(f.map,2.8f,-1.2f,1.5f,38);yield return Guns27Wait(.15f);yield return Guns27Picture("armed");ReleaseCamera();
                    }
                    ran=guns27Shooter.state==4;
                    yield return null;
                }
                int fired=guns27ArmedShots-shots;
                Guns27Check(drew&&ran&&fired>=3&&fired<=5,"draws, fires three to five times and runs",$"drew={drew} ran={ran} shots={fired} lowest health={low:F0}");
                yield return Guns27Wait(1);
                // A slow getaway can leave the drop in automatic pickup range on its first tick.
                guns27Owned=true;arms29Rounds[7]=Arms29.Rows[7].most;
                int id=guns27Shooter.id,disarmed=guns27DisarmedAt;
                bool fell=guns27Shooter.state==4&&guns27Shooter.slot==slot&&f.id==id&&Rag10Hit(slot,Vector3.up,3);
                yield return Guns27Wait(.5f);
                bool lost=guns27DisarmedAt==disarmed+1&&guns27Disarmed[disarmed%guns27Disarmed.Length]==id;
                int rounds=0,count=0;
                foreach(var d in guns27Drops)if(d.on&&d.number==0&&d.row81==7){rounds=d.rounds;count++;}
                Guns27Check(fell&&lost&&count==1&&rounds==6,"down: the gun drops with 6 rounds",
                    $"fell={fell} disarmed={lost} pistols={count} rounds={rounds}");
                guns27Sure=false;
            }

            // ---- 8. officers draw at four stars, not at one
            {
                Guns27Empty();Guns27Stand();Guns27Holster();
                var o=Guns27Cop(0,player+guns27Along*10);
                for(t=0;t<1.5f;t+=Mathf.Min(.066f,Time.deltaTime)){street13Stars=1;guns27FiredAt=-99;Guns27NoCars();o.arrest=0;yield return null;}
                bool at1=o.guns27Drawn;
                Guns27Cop(0,player+guns27Along*10);
                int shots=guns27CopShots;float low=Street13MaxHealth;bool at4=false,pictured=false;
                for(t=0;t<12;t+=Mathf.Min(.066f,Time.deltaTime)){
                    // Whoever stands still and quiet is arrested, not shot: this one has just fired.
                    street13Stars=4;guns27FiredAt=Valley.Time;Guns27NoCars();o.arrest=0;
                    at4|=o.guns27Drawn;
                    low=Mathf.Min(low,street13Health);street13Health=Street13MaxHealth;
                    if(at4&&!pictured&&t>1){pictured=true;Guns27View(o.map,3,-1,1.5f,35);yield return null;yield return Guns27Picture("officer-aims");ReleaseCamera();}
                    yield return null;
                }
                Guns27Check(!at1&&at4&&guns27CopShots-shots>=4,"officers draw at four stars, not at one",$"one={at1} four={at4} shots={guns27CopShots-shots} lowest health={low:F0}");
            }

            // ---- 9 and 10. saved, loaded, taken
            {
                Guns27Empty();Guns27Stand();
                guns27Owned=true;guns27Rounds=29;guns27Mag=5;
                var store=new Valley.Store();
                Guns27Save(store);Guns27Arrested();
                Guns27Load(store);
                Guns27Check(guns27Owned&&guns27Rounds==29&&guns27Mag==12,"saved and loaded",$"owned={guns27Owned} rounds={guns27Rounds} mag={guns27Mag}");
                Guns27Load(new Valley.Store());
                Guns27Check(!guns27Owned&&guns27Rounds==0,"an old save has no pistol",$"owned={guns27Owned}");
                Guns27Give(12);Guns27Give(60);
                Guns27Check(guns27Rounds==60,"never more than 60 rounds",$"rounds={guns27Rounds}");
                int arrests=street13Arrests;
                Street13Begin(2);
                for(t=0;t<8&&street13Outcome!=0;t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
                Guns27Check(street13Arrests>arrests&&!guns27Owned&&guns27Rounds==0,"arrest takes the pistol",$"owned={guns27Owned} rounds={guns27Rounds}");
            }

            // ---- 11. the pad: left shoulder, left trigger, right trigger, X
            {
                Guns27Empty();Guns27Stand();
                Guns27Give(30);
                Knife20SetOwned(true);
                var host=Pad16.Host;
                host.Heat21Pad(true);               // a pad that exists only here, without the pad probe
                guns27Pad=host.pad16Virtual;
                yield return Guns27Wait(.5f);
                Arms29Draw(1);Arms29Choose(7);
                yield return Guns27PadTap(GamepadButton.LeftShoulder);
                bool knife=Knife20Drawn&&!Guns27Out;
                yield return Guns27PadTap(GamepadButton.LeftShoulder);
                Guns27Check(knife&&Guns27Out,"shoulder returns to last weapon",$"knife={knife} gun={Guns27Out}");
                Guns27PadState(1,0);
                yield return Guns27Wait(.6f);
                bool aimed=guns27Aiming;
                int before=guns27Mag;
                Guns27PadState(1,1);
                yield return Guns27Wait(1);
                Guns27PadState(1,0);
                yield return null;yield return null;
                int fired=before-guns27Mag;
                Guns27Check(aimed&&fired>=3&&fired<=4,"triggers aim and fire, three a second",$"aimed={aimed} fired in 1 s={fired}");
                yield return Guns27Wait(.5f);
                Guns27PadState(1,0,GamepadButton.West);yield return null;yield return null;
                Guns27PadState(1,0);yield return Guns27Wait(1.6f);
                Guns27Check(guns27Mag==12,"X reloads",$"mag={guns27Mag}");
                Guns27PadState(0,0);
                before=guns27Mag;
                Guns27Buttons(true,true);yield return Guns27Wait(1);
                Guns27Buttons(true,false);yield return Guns27Wait(.45f);
                fired=before-guns27Mag;
                Guns27Check(fired>=3&&fired<=4,"held mouse matches trigger",$"fired={fired}");
                before=guns27Mag;
                for(int n=0;n<2;n++){
                    Guns27Buttons(true,true);yield return null;
                    Guns27Buttons(true,false);yield return null;
                }
                yield return Guns27Wait(.75f);
                Guns27Check(before-guns27Mag==2,"quick clicks survive cooldown",$"fired={before-guns27Mag}");
                Guns27Buttons(false,false);yield return Guns27Wait(1.1f);
                // Walking goes on while aiming.
                var start=player;
                Guns27PadState(1,0);castHeld.Add(Key.W);
                yield return Guns27Wait(1.5f);
                castHeld.Clear();
                float walked=Vector2.Distance(start,player);
                Guns27PadState(0,0);
                Guns27Check(walked>1&&walked<3,"walks while aiming, no faster than a walk",$"m in 1.5 s={walked:F1}");

                yield return Guns27Key(Key.H);      // knife
                bool k=Knife20Drawn;
                yield return Guns27Key(Key.H);      // pistol
                bool p=Guns27Out;
                Guns27Check(k&&p,"H returns to last weapon",$"knife={k} pistol={p}");
                guns27Mag=3;
                yield return Guns27Key(Key.R);
                yield return Guns27Wait(1.6f);
                Guns27Check(guns27Mag==12,"R reloads",$"mag={guns27Mag}");
                page=3;yield return null;yield return null;
                int rounds=guns27Rounds;
                yield return Guns27Click();
                Guns27Check(guns27Rounds==rounds,"a menu wins over the weapon keys",$"fired={rounds-guns27Rounds}");      // the game stands still, so the pistol stays in the hand
                page=0;
                Guns27Buttons(false,false);
                host.Heat21Pad(false);
            }

            // ---- a car stands between
            {
                Guns27Empty();Guns27Stand();guns27Owned=true;guns27Out=true;guns27Mag=12;guns27Rounds=60;
                Vector2 was=parked;float wasHeading=parkedHeading;
                var at=player+guns27Along*6;
                parked=player+guns27Along*4;parkedHeading=Heading(guns27Along)+Mathf.PI/2;
                int slot=Guns27Person(at,false);var f=folks[slot];
                yield return Guns27Wait(.6f);
                yield return Guns27AimAt(()=>data.World(at,f.lift+1.1f*f.scale));
                Guns27Hold(slot,at);
                int before=guns27Rounds;
                yield return Guns27Click();
                Guns27Buttons(false,false);
                Guns27Check(guns27Rounds==before-1&&f.guns27HurtId!=f.id,"a shot at somebody behind a car hurts nobody",$"fired={before-guns27Rounds} hurt={(f.guns27HurtId==f.id?f.guns27Hurt:0):F0}");
                bool sees=Guns27Sight(data.World(at,f.lift+1.38f*f.scale),Guns27Chest(player,PlayerSize));
                Guns27Holster();
                guns27Shooter=new Guns27Armed{slot=slot,id=f.id,state=3,shots=3,clock=Guns27ShotGap};
                int fired=guns27ArmedShots;
                for(t=0;t<2;t+=Mathf.Min(.066f,Time.deltaTime)){Guns27NoCars();yield return null;}
                Guns27Check(!sees&&guns27ArmedShots==fired&&f.pinned,"nobody else shoots through it either",$"sees={sees} shots={guns27ArmedShots-fired} held={f.pinned}");
                Guns27Clear();
                Guns27Check(!f.pinned&&guns27Shooter.state==0,"after a new place nobody is held still",$"pinned={f.pinned} state={guns27Shooter.state}");
                parked=was;parkedHeading=wasHeading;
            }
            {
                Guns27Empty();Guns27Stand();guns27Owned=true;guns27Rounds=29;
                Guns27DropAt(player+guns27Along*5,Guns27OfficerRounds);
                // ---- loaded while a gun lies there
                var store=new Valley.Store();
                Guns27Save(store);Guns27Load(store);
                int left=0;foreach(var d in guns27Drops)if(d.on)left++;
                Guns27Check(guns27Rounds==29&&left==0,"a load neither loses rounds nor leaves them to be taken twice",$"rounds={guns27Rounds} drops={left}");
            }
            // ---- floored by a fist, the officer gets up again and keeps the damage
            {
                Guns27Empty();Guns27Stand();
                var o=Guns27Cop(0,player+guns27Along*1.5f);
                street13Stars=1;Guns27NoCars();
                Coop29StrikeOfficer(o,0,Fight30Third,guns27Along);
                bool fell=o.rag!=null||o.coop29Down>0;
                float hurt=o.guns27Hurt;
                for(t=0;t<20&&(o.rag!=null||o.coop29Down>0);t+=Mathf.Min(.066f,Time.deltaTime)){
                    street13Stars=1;Guns27NoCars();o.arrest=0;Guns27Stand();yield return null;
                }
                for(int k=0;k<30;k++){street13Stars=1;Guns27NoCars();o.arrest=0;yield return null;}
                Guns27Check(fell&&o.on&&hurt>0&&o.guns27Hurt>=hurt,"an officer floored by a fist gets up, still there and still hurt",$"fell={fell} on={o.on} hurt={o.guns27Hurt:F0} of {hurt:F0}");
                StreetSetStars(0);
            }
            // ---- reused slots
            {
                Guns27Empty();Guns27Stand();
                var o=Guns27Cop(0,player+guns27Along*9);
                Guns27HarmOfficer(o,50,false,default);
                float had=o.guns27Hurt;
                Guns27Bury(o);o=Guns27Cop(0,player+guns27Along*9);
                Guns27Check(had==50&&o.guns27Hurt==0&&!o.guns27Dead&&!o.guns27Warned,"an officer who comes back starts clean",$"had={had:F0} now={o.guns27Hurt:F0}");
                int slot=Guns27Person(player+guns27Along*7,false);int id=folks[slot].id;
                Guns27Harm(slot,Guns27Health,false,default);
                bool died=Guns27Dead(folks[slot]);
                FolkRemove(slot);folkSerial=id-1;
                FolkMake(slot,player+guns27Along*7,0);
                Guns27Check(died&&folks[slot].id==id&&!Guns27Dead(folks[slot]),"a person who comes back in the slot starts alive",$"died={died} same number={folks[slot].id==id} dead={Guns27Dead(folks[slot])}");
            }
            // ---- a townsperson's body goes
            {
                Guns27Empty();Guns27Stand();
                int slot=Guns27Person(player+guns27Along*8,false);var f=folks[slot];int id=f.id;
                yield return Guns27Wait(.3f);
                Guns27Harm(slot,Guns27Health,false,default);
                yield return Guns27Wait(3);
                f.guns27DiedAt-=Guns27BodyStays;
                yield return Guns27Wait(1);
                bool kept=f.alive&&f.id==id;
                var home=player;
                player=lastPose=home+guns27Along*120;
                yield return Guns27Wait(2);
                bool left=!f.alive||f.id!=id;
                Guns27Check(kept&&left,"a townsperson's body stays while near and goes when far",$"near={kept} gone={left}");
                player=lastPose=home;
            }

            // ---- the display at 1920 x 1080
            Guns27Empty();Guns27Stand();guns27Out=true;Guns27Person(player+guns27Along*10,false);
            Screen.SetResolution(1920,1080,false);
            Guns27Buttons(true,false);
            yield return Guns27Wait(2);
            yield return Guns27Picture("hud-1080");
            Guns27Buttons(false,false);

            // ---- 12. cost
            double average=guns27CostSum/Mathf.Max(1,guns27Frames);
            Guns27Check(average<=.1,"at most 0.1 ms a frame",$"average={average:F3} ms worst={guns27Worst:F2} ms frames={guns27Frames}");

            InputSystem.RemoveDevice(guns27Keys);InputSystem.RemoveDevice(guns27Mouse);
            Debug.Log($"AMHERST guns27 probe finished, {guns27Fails} failed");
            Application.Quit(guns27Fails==0?0:3);
        }
    }
}
#endif
