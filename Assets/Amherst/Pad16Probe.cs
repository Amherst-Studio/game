#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Amherst
{
    public sealed partial class Pad16Host
    {
        internal bool pad16ProbeStarted;
        int pad16ProbeFails;

        void LateUpdate(){
            if(!pad16Probe||pad16ProbeStarted)return;
            if(Homecoming.Game==null||!Homecoming.Game.Pad16Ready)return;
            pad16ProbeStarted=true;
            StartCoroutine(Pad16ProbeRun());
        }

        IEnumerator Pad16ProbeRun(){
            // Another window in front must not mute the virtual pad.
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            pad16Virtual=InputSystem.AddDevice<Gamepad>();
            pad16UsingPad=true;
            yield return Pad16WaitSec(.25f);
            var game=Homecoming.Game;
            if(game==null){Pad16Line(false,"game",0,0);Application.Quit();yield break;}

            float load=0;
            while(load<28f&&(!game.Pad16Ready||game.Pad16Queued>0||!game.Pad16Resident(game.Pad16Player))){
                load+=Time.unscaledDeltaTime;yield return null;
            }
            Pad16Line(game.Pad16Ready&&game.Pad16Queued==0&&game.Pad16Resident(game.Pad16Player),"streets loaded",game.Pad16Queued,load);

            if(Valley.Probe("-padmap30Probe")){yield return Pad30Probe(game);yield break;}
            game.Pad16Quiet();
            if(!game.Pad16Walking){
                yield return Pad16Tap(north:true);
                yield return Pad16WaitSec(.35f);
            }
            Pad16Line(game.Pad16Walking,"stand on foot",game.Pad16Walking?1:0,game.Pad16Speed);

            Vector2 open=game.Pad16Player;
            bool found=Pad16FindOpen(game,out open);
            if(found){game.Pad16JumpTo(open,game.Pad16Heading);yield return Pad16WaitSec(.4f);}
            Pad16Line(found&&game.Pad16Clear(game.Pad16Player),"open ground",found?1:0,game.Pad16Clear(game.Pad16Player)?1:0);

            if(game.Pad16Page!=0){game.Pad16Page=0;yield return Pad16WaitSec(.3f);}      // the game starts on its menu
            bool hadKnife=game.Knife20Owned;
            game.Knife20SetOwned(true);
            game.Knife20SetDrawn(false);
            yield return game.Pad16PressProbe(GamepadButton.LeftShoulder);
            bool drewKnife=game.Knife20Drawn;
            yield return game.Pad16PressProbe(GamepadButton.LeftShoulder);
            Pad16Line(drewKnife&&!game.Knife20Drawn,"draw and sheathe knife",drewKnife?1:0,game.Knife20Drawn?1:0);
            game.Knife20SetDrawn(false);
            game.Knife20SetOwned(hadKnife);
            yield return Pad16WalkCardinals(game,"walk camera 0");
            game.Pad16Face(game.Pad16Heading+Mathf.PI*.5f);
            yield return Pad16WaitSec(.55f);
            yield return Pad16WalkCardinals(game,"walk camera 90");

            Vector2 mark=game.Pad16Player;
            yield return Pad16HoldStick(new Vector2(0,.34f),Vector2.zero,0,0,1.6f);
            float walked=(game.Pad16Player-mark).magnitude;
            yield return Pad16WaitSec(.25f);
            mark=game.Pad16Player;
            yield return Pad16HoldStick(new Vector2(0,.88f),Vector2.zero,0,0,1.6f);
            float jogged=(game.Pad16Player-mark).magnitude;
            yield return Pad16WaitSec(.25f);
            mark=game.Pad16Player;
            yield return Pad16HoldStick(new Vector2(0,1),Vector2.zero,0,0,1.6f,ls:true);
            float ran=(game.Pad16Player-mark).magnitude;
            yield return Pad16WaitSec(.25f);
            mark=game.Pad16Player;
            yield return Pad16HoldStick(new Vector2(0,1),Vector2.zero,0,0,.1f,ls:true);
            yield return Pad16HoldStick(new Vector2(0,1),Vector2.zero,0,0,1.5f);
            float clicked=(game.Pad16Player-mark).magnitude;
            Pad16Line(clicked>jogged+.35f,"one click keeps running",clicked,jogged);
            yield return Pad16WaitSec(.25f);
            Pad16Line(!PadHeld(Key.LeftShift),"letting the stick go ends the run",0,0);
            int hops=game.Pad16Jumps;
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.9f);
            Pad16Line(game.Pad16Jumps==hops+1,"A jumps",game.Pad16Jumps,hops);
            Pad16Line(walked>.6f&&jogged>walked+.35f&&ran>jogged+.35f,"analog walk jog run",walked,jogged);
            Pad16Line(ran>jogged+.35f,"run beats jog",ran,jogged);

            float look0=game.Pad16Heading;
            yield return Pad16HoldStick(Vector2.zero,new Vector2(.85f,0),0,0,.45f);
            float looked=Mathf.Abs(Mathf.DeltaAngle(look0*Mathf.Rad2Deg,game.Pad16Heading*Mathf.Rad2Deg));
            Pad16Line(looked>8f,"look right stick",looked,game.Pad16Heading);

            // A punch or a nearby mission offer can displace a waiting encounter.
            game.Pad16JumpTo(open,game.Pad16Heading);
            yield return Pad16WaitSec(.35f);
            yield return Pad16Hold(game);
            bool punched=false;float punchT=0;
            while(punchT<.08f){
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,true,false,false,false,0,0);
                punchT+=Time.unscaledDeltaTime;yield return null;
                if(pad16Punch)punched=true;
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.12f);
            Pad16Line(punched,"punch",punched?1:0,game.Pad16Knocks);

            bool talked=false;float talkT=0;
            while(talkT<.08f){
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,1,0);
                talkT+=Time.unscaledDeltaTime;yield return null;
                if(PadTap(Key.E)||PadHeld(Key.E))talked=true;
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.1f);
            Pad16Line(talked,"talk",talked?1:0,game.Pad16NearTalk?1:0);

            yield return Pad16Stops(game);
            yield return Pad16Doors(game);

            int jumps=game.Pad16Jumps;float unturned=game.Pad16Heading;
            yield return Pad16WheelAt(Pad16Aim(0,8,false),.35f);
            yield return Pad16WaitSec(.45f);
            Pad16Line(game.Pad16Jumps>jumps,"jump",game.Pad16Jumps,jumps);
            Pad16Line(Mathf.Abs(Mathf.DeltaAngle(unturned*Mathf.Rad2Deg,game.Pad16Heading*Mathf.Rad2Deg))<.5f,"wheel aim leaves the camera",unturned,game.Pad16Heading);
            yield return Pad16WaitSec(.5f);

            int used=pad16WheelUsed;
            for(float t=0;t<.5f;t+=Time.unscaledDeltaTime){
                Pad16Queue(Vector2.zero,t<.25f?Pad16Aim(0,8,false):Vector2.zero,0,0,false,false,false,false,false,false,0,0,action70:true);
                yield return null;Pad16Watch();
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.3f);
            Pad16Line(pad16WheelUsed==used,"wheel released in the middle",pad16WheelUsed,used);

            int view=game.View33;
            for(int press=1;press<=4;press++){
                yield return Pad16WheelAt(Pad16Aim(2,8,false),.35f);
                yield return Pad16WaitSec(.25f);
                int expected=(view+press)%4;
                Pad16Line(game.View33==expected,"camera view "+press,game.View33,expected);
            }

            yield return Pad16WheelAt(Pad16Aim(1,8,false),.35f);
            yield return Pad16WaitSec(.3f);
            Pad16Line(game.Pad16Inspect,"inspect",game.Pad16Inspect?1:0,1);
            yield return Pad16Shot("inspect");
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.25f);
            Pad16Line(!game.Pad16Inspect,"leave inspect",game.Pad16Inspect?1:0,0);

            yield return Pad16WheelAt(Pad16Aim(3,8,false),.35f);
            yield return Pad16WaitSec(.25f);
            Pad16Line(game.Pad16Page==2,"journal",game.Pad16Page,2);
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.2f);

            int who=game.Pad16Traveler;
            var switchAim=Pad16Aim(4,8,false);
            for(float t=0;t<2&&!game.Switch30Strip;t+=Time.unscaledDeltaTime){
                Pad16Queue(Vector2.zero,switchAim,0,0,false,false,false,false,false,false,0,0,action70:true);
                yield return null;
            }
            Pad16Line(game.Switch30Strip,"selector before cancel",game.Switch30Strip?1:0,1);
            Pad16Queue(Vector2.zero,switchAim,0,0,false,true,false,false,false,false,0,0,action70:true);
            yield return null;
            Pad16Queue(Vector2.zero,switchAim,0,0,false,false,false,false,false,false,0,0,action70:true);
            yield return null;
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.2f);
            Pad16Line(!game.Switch30Strip&&!game.Switch30Transition&&game.Pad16Traveler==who,
                "B consumes switch until release",game.Pad16Traveler,who);
            yield return Pad16WheelAt(Pad16Aim(4,8,false),.35f);
            float switchEnd=Time.realtimeSinceStartup+14;
            while(game.Switch30Transition&&Time.realtimeSinceStartup<switchEnd)yield return null;
            Pad16Line(game.Pad16Traveler!=who,"previous traveler",game.Pad16Traveler,who);

            yield return Pad16WheelAt(Pad16Aim(5,8,false),.35f);
            yield return Pad16WaitSec(.5f);
            bool saved=game.Pad16Toast!=null&&game.Pad16Toast.StartsWith("Postcard saved");
            Pad16Line(saved,"postcard",saved?1:0,game.Pad16Page);
            float photo=0;while(game.Pad16Clean&&photo<4f){photo+=Time.unscaledDeltaTime;yield return null;}
            if(game.Pad16Page!=0){game.Pad16Page=0;yield return Pad16WaitSec(.15f);}

            Vector2 beforeRecover=game.Pad16Player;
            yield return Pad16WheelAt(Pad16Aim(6,8,false),.35f);
            yield return Pad16WaitSec(.35f);
            Pad16Line((game.Pad16Player-beforeRecover).magnitude>.4f||Vector2.Distance(game.Pad16Player,game.Pad16Parked)<8f,"recover", (game.Pad16Player-beforeRecover).magnitude,Vector2.Distance(game.Pad16Player,game.Pad16Parked));
            yield return Pad16OnFoot(game);

            yield return Pad16WheelAt(Pad16Aim(7,8,false),.35f);
            yield return Pad16WaitSec(.2f);
            Pad16Line(!game.Pad16Cruise,"guided on foot",game.Pad16Cruise?1:0,0);

            float hour=game.Pad16Hour;      // T moves the clock on to the next named time
            yield return Pad16WheelAt(Pad16Aim(0,12,true),.35f);
            yield return Pad16WaitSec(.25f);
            Pad16Line(Mathf.Abs(game.Pad16Hour-hour)>.2f,"time of day",hour,game.Pad16Hour);

            int weather=game.Pad16Weather;
            yield return Pad16WheelAt(Pad16Aim(1,12,true),.35f);
            yield return Pad16WaitSec(.25f);
            Pad16Line(game.Pad16Weather!=weather,"weather",game.Pad16Weather,weather);

            bool mute=game.Pad16Mute;
            yield return Pad16WheelAt(Pad16Aim(2,12,true),.35f);
            yield return Pad16WaitSec(.2f);
            Pad16Line(game.Pad16Mute!=mute,"mute",mute?1:0,game.Pad16Mute?1:0);
            if(game.Pad16Mute!=mute){yield return Pad16WheelAt(Pad16Aim(2,12,true),.35f);yield return Pad16WaitSec(.15f);}

            game.Pad16JumpTo(new Vector2(-179f,-2922f),WorldData.Heading(new Vector2(-.43f,-.903f)));      // South Beach, facing the pond
            yield return Pad16WaitSec(1.5f);
            yield return Pad16WheelAt(Pad16Aim(3,12,true),.35f);
            yield return Pad16WaitSec(.25f);
            Pad16Line(game.Pad16SkipPhase!=0,"skip stones",game.Pad16SkipPhase,0);

            yield return Pad16WheelAt(Pad16Aim(4,12,true),.35f);
            yield return Pad16WaitSec(.3f);
            Pad16Line(game.Pad16PhoneUp,"Quests",game.Pad16PhoneDepth,1);
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.2f);
            if(game.Pad16PhoneUp)yield return Pad16Tap(east:true);

            bool crossed=false;
            yield return Pad16WheelSaw(Pad16Aim(5,12,true),Key.X,v=>crossed=v);
            Pad16Line(crossed,"crossing request",crossed?1:0,game.Pad16AtCrossing?1:0);

            bool stats=game.Pad16Stats;
            yield return Pad16WheelAt(Pad16Aim(6,12,true),.35f);
            yield return Pad16WaitSec(.2f);
            Pad16Line(game.Pad16Stats!=stats,"performance display",game.Pad16Stats?1:0,stats?1:0);

            bool dropped=false;
            yield return Pad16WheelSaw(Pad16Aim(7,12,true),Key.S,v=>dropped=v);
            Pad16Line(dropped,"drop",dropped?1:0,0);
            Key[] answers={Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4};
            for(int a=0;a<4;a++){
                bool answered=false;
                yield return Pad16WheelSaw(Pad16Aim(8+a,12,true),answers[a],v=>answered=v);
                Pad16Line(answered,"answer "+(a+1),answered?1:0,a+1);
            }

            for(float t=0;t<.3f;t+=Time.unscaledDeltaTime){      // the picture is taken with the wheel held open
                Pad16Queue(Vector2.zero,Pad16Aim(1,8,false),0,0,false,false,false,false,false,false,0,0,action70:true);
                yield return null;
            }
            yield return Pad16Shot("wheel");
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0,action70:true);
            yield return null;yield return null;      // back to the middle: letting go now chooses nothing
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(1.6f);      // that was a jump: the phone only comes out on the ground

            yield return Pad16Dpad(0,1);
            yield return Pad16WaitSec(.35f);
            bool up=game.Pad16PhoneUp;
            yield return Pad16Shot("phone");
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.3f);
            int depth=game.Pad16PhoneDepth;
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.2f);
            yield return Pad16Dpad(0,1);
            yield return Pad16WaitSec(.3f);
            Pad16Line(game.Pad16PhoneUp,"phone up only moves",game.Pad16PhoneUp?1:0,1);
            int steps=0;
            for(float t=0;t<1f;t+=Time.unscaledDeltaTime){
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,1);
                yield return null;Pad16Watch();
                if(pad16Tap[(int)Key.UpArrow])steps++;
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.1f);
            Pad16Line(steps>=3&&steps<=8,"phone key repeat",steps,6);
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.3f);
            Pad16Line(up&&depth>0&&!game.Pad16PhoneUp,"phone app",up?1:0,depth);

            yield return Pad16View();
            yield return Pad16WaitSec(.4f);
            Pad16Line(game.Pad16Page==1,"open map",game.Pad16Page,1);
            yield return Pad16Shot("map");
            Vector2 cursor0=game.i4Cursor;
            yield return Pad16HoldStick(new Vector2(.8f,0),Vector2.zero,0,0,.4f);
            float moved=(game.i4Cursor-cursor0).magnitude;
            Pad16Line(moved>8f,"move cursor",moved,game.i4Cursor.x);
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.2f);
            Pad16Line(game.Pad30Target>=0,"set pin",game.Pad16Page,moved);

            game.I5aFocusFinder();
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.25f);
            Pad16Line(game.I5aKeyboardOpen,"on-screen keyboard",game.I5aKeyboardOpen?1:0,1);
            yield return Pad16Shot("keyboard");
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.08f);
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.08f);
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.12f);
            int typed=game.Pad16Query!=null?game.Pad16Query.Length:0;
            Pad16Line(typed>=3,"type three letters",typed,3);
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.15f);
            yield return Pad16Dpad(0,1);      // up from the top row wraps to the last one: OK
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.15f);
            Pad16Line(!game.I5aKeyboardOpen,"keyboard OK is reachable",game.I5aKeyboardOpen?1:0,0);
            game.Pad16Typing=false;
            yield return Pad16View();
            yield return Pad16WaitSec(.3f);
            if(game.Pad16Page!=0)game.Pad16Page=0;

            yield return Pad16Menu();
            yield return Pad16WaitSec(.35f);
            Pad16Line(game.Pad16Page==3,"pause menu",game.Pad16Page,3);
            yield return Pad16Shot("pause");
            Pad16Line(game.I4PadKeysShown,"pause card lists the pad's controls",game.I4PadKeysShown?1:0,1);
            // Pause remembers the last focused button, including mouse clicks.
            int seen=game.Pad16Highlight("resume")?1:0;
            yield return game.Pad16PressProbe(GamepadButton.DpadRight);
            yield return Pad16WaitSec(.12f);
            if(game.Pad16Highlight("map74"))seen++;
            yield return game.Pad16PressProbe(GamepadButton.DpadRight);
            yield return Pad16WaitSec(.12f);
            if(game.Pad16Highlight("quests74"))seen++;
            Pad16Line(seen==3,"Pause focus moves across the first three actions",seen,3);
            yield return Pad16Mouse(game);
            yield return Pad16Field(game);
            if(game.Pad16Page!=3){game.Pad16Page=3;yield return Pad16WaitSec(.2f);}
            game.Pad16Page=Homecoming.I4PadPage;
            yield return Pad16WaitSec(.2f);
            yield return Pad16Shot("settings");
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.2f);
            Pad16Line(game.Pad16Page==3,"B leaves the controller settings first",game.Pad16Page,3);
            if(game.I2ProbeGraphics()){
                yield return Pad16WaitSec(.2f);
                Pad16Line(game.I2FocusedMenuButton=="graphics-link","graphics button takes focus",game.Pad16Page,3);
            }
            if(game.I2FocusedMenuButton=="graphics-link"){
                yield return null;
                yield return Pad16Tap(south:true);
                yield return Pad16WaitSec(.25f);
                Pad16Line(game.Pad16Page==Valley.PagePlay&&game.I2FocusedMenuButton=="options-first",
                    "A opens graphics and focuses the preset",game.Pad16Page,Valley.PagePlay);
                if(game.Pad16Page==Valley.PagePlay){
                    yield return Pad16Tap(east:true);
                    yield return Pad16WaitSec(.25f);
                    Pad16Line(game.Pad16Page==Homecoming.Options74&&game.I2FocusedMenuButton=="graphics-link",
                        "B returns from picture to options",game.Pad16Page,Homecoming.Options74);
                    yield return Pad16Tap(east:true);yield return Pad16WaitSec(.2f);
                }
            }
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.25f);
            Pad16Line(seen==3&&game.Pad16Page==0,"pause focus and back",seen,game.Pad16Page);

            yield return Pad16Menu();
            yield return Pad16WaitSec(.25f);
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.2f);
            Pad16Line(game.Pad16Page==0,"back cancel",game.Pad16Page,0);

            if(Vector2.Distance(game.Pad16Player,game.Pad16Parked)>4.2f){
                game.Pad16JumpTo(game.Pad16Parked+WorldData.Direction(game.Pad16Heading+1.57f)*2.1f,game.Pad16Heading);
                yield return Pad16WaitSec(.35f);
            }
            yield return Pad16Tap(north:true);
            yield return Pad16WaitSec(.4f);
            Pad16Line(!game.Pad16Walking,"get in",game.Pad16Walking?1:0,game.Pad16Speed);
            yield return Pad16Shot("drive");

            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,0,.5f,1.1f);
            float half=Mathf.Abs(game.Pad16Speed);
            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,1,0,.45f);
            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,0,1,1.1f);
            float full=Mathf.Abs(game.Pad16Speed);
            Pad16Line(full>half+.4f,"drive half and full",half,full);

            float head0=game.Pad16Heading;
            yield return Pad16HoldStick(new Vector2(.5f,0),Vector2.zero,0,.4f,.55f);
            float halfTurn=Mathf.Abs(Mathf.DeltaAngle(head0*Mathf.Rad2Deg,game.Pad16Heading*Mathf.Rad2Deg));
            head0=game.Pad16Heading;
            yield return Pad16HoldStick(new Vector2(1,0),Vector2.zero,0,.4f,.55f);
            float fullTurn=Mathf.Abs(Mathf.DeltaAngle(head0*Mathf.Rad2Deg,game.Pad16Heading*Mathf.Rad2Deg));
            Pad16Line(fullTurn>halfTurn+.4f,"steer half and full",halfTurn,fullTurn);

            float before=Mathf.Abs(game.Pad16Speed);
            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,1,0,.55f);
            float after=Mathf.Abs(game.Pad16Speed);
            Pad16Line(after<before-.3f||after<.4f,"brake",before,after);

            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,0,.7f,.4f);
            float rolling=Mathf.Abs(game.Pad16Speed);
            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,0,0,.35f,south:true);
            Pad16Line(Mathf.Abs(game.Pad16Speed)<rolling||Mathf.Abs(game.Pad16Speed)<1.2f,"handbrake",rolling,game.Pad16Speed);

            int angle33=game.View33;
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.2f);
            Pad16Line(game.View33!=angle33,"change view",angle33,game.View33);

            int lamp=game.Pad16LampMode;
            yield return Pad16Tap(west:true);
            yield return Pad16WaitSec(.15f);
            Pad16Line(game.Pad16LampMode!=lamp,"lights",game.Pad16LampMode,lamp);

            yield return Pad16Dpad(-1,0);
            yield return Pad16WaitSec(.15f);
            Pad16Line(game.Pad16LampTurn==-1,"indicator left",game.Pad16LampTurn,-1);
            yield return Pad16Dpad(1,0);
            yield return Pad16WaitSec(.15f);
            Pad16Line(game.Pad16LampTurn==1,"indicator right",game.Pad16LampTurn,1);

            float horn=-1e9f;
            for(float t=0;t<.25f;t+=Time.unscaledDeltaTime){
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0,false,false,true);
                yield return null;Pad16Watch();horn=Mathf.Max(horn,game.Pad16HornWait);
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.15f);
            Pad16Line(horn>0,"horn",horn,0);

            bool back=false;
            for(float t=0;t<.3f;t+=Time.unscaledDeltaTime){
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0,false,false,false,true);
                yield return null;Pad16Watch();back|=game.Pad16LookingBack||PadHeld(Key.Q);
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return null;
            Pad16Line(back,"look back",game.Pad16LookingBack?1:0,0);

            yield return Pad16Ask(game);

            float radioT=0;bool radioSaw=false;int stations=0;
            while(radioT<.3f){
                Pad16Queue(Vector2.zero,new Vector2(.8f,0),0,0,false,false,false,false,false,false,0,0,false,true);
                radioT+=Time.unscaledDeltaTime;yield return null;
                if(pad16Radio)radioSaw=true;
                if(pad16RadioRight)stations++;
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            Pad16Line(radioSaw,"radio wheel",radioSaw?1:0,0);
            Pad16Line(stations==1,"radio one step a push",stations,1);

            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,1,0,.4f);
            yield return Pad16WheelAt(Pad16Aim(3,13,true),.35f);
            yield return Pad16WaitSec(.15f);
            Pad16Line(game.Pad16Hazards,"hazards",game.Pad16Hazards?1:0,1);

            game.Pad16AtHome();
            yield return Pad16WaitSec(.4f);
            float homeGaze=game.Pad16Gaze;
            yield return Pad16WheelAt(Pad16Aim(2,8,false),.3f);
            yield return Pad16WaitSec(.2f);
            Pad16Line(Mathf.Abs(game.Pad16Gaze-homeGaze)>.05f||Mathf.Abs(game.Pad16Gaze)>.05f,"look toward home",game.Pad16Gaze,homeGaze);

            int paint=game.Pad16Paint;
            yield return Pad16Stop(game);      // the garage only works on a car that stands
            yield return Pad16WheelAt(Pad16Aim(7,8,false),.35f);
            yield return Pad16WaitSec(.2f);
            Pad16Line(game.Pad16Paint!=paint,"paint",game.Pad16Paint,paint);

            int next78=game.PadNext78;
            yield return Pad16WheelAt(Pad16Aim(6,8,false),.35f);
            yield return Pad16WaitSec(.25f);
            Pad16Line(game.PadModel78==next78,"swap owned car",game.PadModel78,next78);

            var side=Side15Host.Pad16Live;
            yield return Pad16WheelHold(Pad16Aim(6,13,true),.85f);
            yield return Pad16WaitSec(.2f);
            bool taxi=side!=null&&side.Pad16JobOn&&!side.Pad16JobFood;
            Pad16Line(taxi,"taxi shift",taxi?1:0,side!=null?1:0);
            if(taxi){yield return Pad16WheelHold(Pad16Aim(6,13,true),.85f);yield return Pad16WaitSec(.15f);}

            yield return Pad16WheelHold(Pad16Aim(7,13,true),.85f);
            yield return Pad16WaitSec(.2f);
            bool supper=side!=null&&side.Pad16JobOn&&side.Pad16JobFood;
            Pad16Line(supper,"supper run",supper?1:0,side!=null?1:0);
            if(supper){yield return Pad16WheelHold(Pad16Aim(7,13,true),.85f);yield return Pad16WaitSec(.15f);}

            yield return Pad16WheelAt(Pad16Aim(8,13,true),.35f);
            yield return Pad16WaitSec(.2f);
            Pad16Line(side!=null&&side.Pad16Stats,"side stats",side!=null&&side.Pad16Stats?1:0,1);
            if(side!=null&&side.Pad16Stats){yield return Pad16WheelAt(Pad16Aim(8,13,true),.3f);yield return Pad16WaitSec(.15f);}

            if(side!=null){game.Pad16JumpTo(side.Pad16RaceGate,game.Pad16Heading);yield return Pad16WaitSec(1.5f);}      // a race starts at its gate
            yield return Pad16Stop(game);
            yield return Pad16WheelAt(Pad16Aim(9,13,true),.35f);
            yield return Pad16WaitSec(.25f);
            Pad16Line(side!=null&&side.Pad16RaceOn,"race start",side!=null&&side.Pad16RaceOn?1:0,1);
            yield return Pad16WheelAt(Pad16Aim(10,13,true),.35f);
            yield return Pad16WaitSec(.2f);
            Pad16Line(side==null||!side.Pad16RaceOn,"leave race",side!=null&&side.Pad16RaceOn?1:0,0);

            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,1,0,.4f);
            yield return Pad16WheelAt(Pad16Aim(0,8,false),.3f);
            yield return Pad16WaitSec(.25f);
            Pad16Line(game.Pad16Cruise,"guided ride",game.Pad16Cruise?1:0,0);
            if(game.Pad16Cruise){yield return Pad16HoldStick(Vector2.zero,Vector2.zero,1,0,.3f);}

            yield return Pad16HoldStick(Vector2.zero,Vector2.zero,1,0,.5f);
            yield return Pad16Tap(north:true);
            yield return Pad16WaitSec(.4f);
            Pad16Line(game.Pad16Walking,"get out",game.Pad16Walking?1:0,game.Pad16Speed);

            float bikeWait=0;
            while(!game.Pad16BikeReady&&bikeWait<6f){bikeWait+=Time.unscaledDeltaTime;yield return null;}
            if(game.Pad16BikeReady){
                game.Pad16JumpTo(game.Pad16Bike+new Vector2(.6f,0),game.Pad16Heading);
                yield return Pad16WaitSec(.4f);
                yield return Pad16Tap(north:true);
                yield return Pad16WaitSec(.4f);
            }
            Pad16Line(game.Pad16Riding,"get on bike",game.Pad16Riding?1:0,game.Pad16BikeReady?1:0);
            if(game.Pad16Riding){
                Vector2 bike0=game.Pad16Player;
                int hits=game.Pad16BikeHits;
                yield return Pad16HoldStick(Vector2.zero,Vector2.zero,0,1,.8f);
                Debug.Log("AMHERST pad probe: bike hit things "+(game.Pad16BikeHits-hits)+" times under throttle");
                Pad16Line((game.Pad16Player-bike0).magnitude>.4f||Mathf.Abs(game.TriumphSpeed)>.4f,"bike throttle", (game.Pad16Player-bike0).magnitude,game.TriumphSpeed);
                float bikeHead=game.Pad16Heading;
                yield return Pad16HoldStick(new Vector2(.8f,0),Vector2.zero,0,.4f,.45f);
                Pad16Line(Mathf.Abs(Mathf.DeltaAngle(bikeHead*Mathf.Rad2Deg,game.Pad16Heading*Mathf.Rad2Deg))>2f,"bike steer",game.Pad16Heading,bikeHead);
                for(float t=0;t<4f&&Mathf.Abs(game.TriumphSpeed)<2f&&game.Pad16Riding;t+=Time.unscaledDeltaTime){      // braking a standing bike would only paddle it back
                    Pad16Queue(Vector2.zero,Vector2.zero,0,.7f,false,false,false,false,false,false,0,0);
                    yield return null;Pad16Watch();
                }
                float bikeFast=Mathf.Abs(game.TriumphSpeed);
                yield return Pad16HoldStick(Vector2.zero,Vector2.zero,1,0,.45f);
                Pad16Line(bikeFast>1f&&Mathf.Abs(game.TriumphSpeed)<bikeFast-.3f,"bike brake",bikeFast,game.TriumphSpeed);
                // Get properly under way first: from a stand .3 s of throttle is hardly any speed.
                float bikeFrom=Mathf.Abs(game.TriumphSpeed),bikeEarly=-1,bikeTook=0;
                while(bikeTook<4f&&Mathf.Abs(game.TriumphSpeed)<2f&&game.Pad16Riding){
                    Pad16Queue(Vector2.zero,Vector2.zero,0,.6f,false,false,false,false,false,false,0,0);
                    yield return null;Pad16Watch();bikeTook+=Time.unscaledDeltaTime;
                    if(bikeEarly<0&&bikeTook>=.3f)bikeEarly=Mathf.Abs(game.TriumphSpeed);
                }
                float bikeRoll=Mathf.Abs(game.TriumphSpeed);
                Debug.Log("AMHERST pad probe: bike from "+bikeFrom.ToString("0.00")+" m/s, after .3 s "+bikeEarly.ToString("0.00")+", "+bikeRoll.ToString("0.00")+" after "+bikeTook.ToString("0.00")+" s");
                yield return Pad16HoldStick(Vector2.zero,Vector2.zero,0,0,.3f,south:true);
                Pad16Line(bikeRoll>1f&&Mathf.Abs(game.TriumphSpeed)<bikeRoll-.3f,"bike rear brake",bikeRoll,game.TriumphSpeed);
                bool pushed=false;
                yield return Pad16WheelSaw(Pad16Aim(12,13,true),Key.LeftShift,v=>pushed=v);
                Pad16Line(pushed,"bike push",pushed?1:0,0);
                float bikePitch=game.Pad16Pitch;
                yield return Pad16Tap(east:true);
                yield return Pad16WaitSec(.2f);
                Pad16Line(game.Pad16OnFootView||Mathf.Abs(game.Pad16Pitch-bikePitch)>.01f,"bike view",game.Pad16OnFootView?1:0,game.Pad16Pitch);
                yield return Pad16HoldStick(Vector2.zero,Vector2.zero,1,0,.4f);
                yield return Pad16Tap(north:true);
                yield return Pad16WaitSec(.35f);
                Pad16Line(!game.Pad16Riding,"get off bike",game.Pad16Riding?1:0,1);
            }

            yield return Pad16Passenger(game);
            yield return Pad16Skill(game);
            Pad16Prompts();
            yield return Pad16Windows(game);

            // Pulled out while the action wheel is held: the wheel goes, and nothing on it is used.
            for(float t=0;t<.3f;t+=Time.unscaledDeltaTime){
                Pad16Queue(Vector2.zero,Pad16Aim(2,8,false),0,0,false,false,false,false,false,false,0,0,action70:true);
                yield return null;Pad16Watch();
            }
            Pad16Line(pad16Wheel&&pad16WheelPick>=0,"wheel held before the unplug",pad16Wheel?1:0,pad16WheelPick);
            int unused=pad16WheelUsed;bool seen3=game.Pad16OnFootView;
            if(pad16Virtual!=null){InputSystem.RemoveDevice(pad16Virtual);pad16Virtual=null;}
            yield return Pad16WaitSec(.4f);
            Pad16Line(!pad16Wheel&&!pad16LbWas&&!pad16Radio&&!game.I5aKeyboardOpen,"unplugging lets go of the wheel",pad16Wheel?1:0,pad16LbWas?1:0);
            Pad16Line(game.Pad16Page==3&&pad16Lost,"pause on disconnect",game.Pad16Page,pad16Lost?1:0);
            var keys=Keyboard.current;
            if(keys!=null){
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.LeftCtrl));
                yield return null;yield return null;
                InputSystem.QueueStateEvent(keys,new KeyboardState());
                yield return Pad16WaitSec(.2f);
            }
            Pad16Line(keys!=null&&!pad16Lost,"keyboard dismisses the message",keys!=null?1:0,pad16Lost?1:0);
            pad16Virtual=InputSystem.AddDevice<Gamepad>();
            game.Pad16Page=0;
            for(float t=0;t<.4f;t+=Time.unscaledDeltaTime){Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);yield return null;}
            Pad16Line(!pad16Wheel&&pad16WheelUsed==unused&&game.Pad16OnFootView==seen3,"plugging back in uses nothing",pad16WheelUsed,unused);
            InputSystem.RemoveDevice(pad16Virtual);pad16Virtual=null;

            Pad16Line(pad16ProbeFails==0,"pad probe",pad16ProbeFails,0);
            Application.Quit();
        }

        IEnumerator Pad30Probe(Homecoming game){
            game.Pad16Page=0;
            yield return Pad16WaitSec(.25f);
            int goal=game.Pad30Setup();
            yield return Pad16WaitSec(.4f);
            yield return Pad16View();
            yield return Pad16WaitSec(.35f);
            float distance=game.Pad30Distance(goal);
            Pad16Line(game.Pad16Page==1&&game.Pad30Centered,"padmap30 opens centered",game.Pad16Page,distance);
            yield return Pad16Shot("padmap30-open");
            float start=Time.realtimeSinceStartup;
            int frames=0;
            while(game.Pad16Page==1&&Time.realtimeSinceStartup-start<4.75f){
                Vector2 delta=game.Pad30Delta(goal);
                if(delta.sqrMagnitude<.01f)break;
                Vector2 stick=new Vector2(delta.x,-delta.y).normalized*Mathf.Clamp(delta.magnitude/40,.52f,1);
                Pad16Queue(stick,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
                frames++;
                yield return null;
            }
            Pad16Queue(default,default,0,0,false,false,false,false,false,false,0,0);
            yield return null;
            bool snapped=game.Pad30Delta(goal).sqrMagnitude<.01f;
            yield return Pad16Tap(south:true);
            float elapsed=Time.realtimeSinceStartup-start;
            Debug.Log($"PADMAP30 distance={distance:F1}m seconds={elapsed:F3} frames={frames} stop={goal} target={game.Pad30Target}");
            Pad16Line(frames>0&&snapped&&distance>=2000&&distance<2050&&elapsed<5&&game.Pad30Target==goal&&game.Pad16Page==1,
                "padmap30 stick to 2 km marker and route in under 5 s",distance,elapsed);
            yield return Pad16Shot("padmap30-waypoint");
            float before=game.Pad30Scale;
            yield return Pad16HoldStick(default,default,0,.6f,.22f);
            float after=game.Pad30Scale;
            Pad16Line(after>before&&game.Pad30Delta(goal).magnitude<1,"padmap30 zoom anchored",before,after);
            yield return Pad16Tap(south:true);
            Pad16Line(game.Pad30Target<0,"padmap30 clear waypoint",game.Pad30Target,goal);
            yield return Pad16HoldStick(default,default,0,0,.12f,rb:true);
            Vector2 jumpFrom=game.Pad30Point;
            yield return Pad16Dpad(-1,0);
            if(game.Pad30Point==jumpFrom)yield return Pad16Dpad(1,0);
            Pad16Line(game.Pad30Places&&game.Pad30Point!=jumpFrom,"padmap30 group and directional jump",jumpFrom.x,game.Pad30Point.x);
            yield return Pad16Shot("padmap30-group");
            yield return Pad16Tap(west:true);
            Pad16Line(game.Pad30Centered,"padmap30 center",0,0);
            yield return Pad16Tap(east:true);
            Pad16Line(game.Pad16Page==0,"padmap30 close",game.Pad16Page,0);
            yield return Pad16View();
            yield return Pad16WaitSec(.3f);
            Pad16Line(game.Pad30Centered&&Mathf.Approximately(after,game.Pad30Scale),"padmap30 remember zoom",after,game.Pad30Scale);
            Pad16Line(pad16ProbeFails==0,"padmap30 probe",pad16ProbeFails,0);
            Application.Quit();
        }

        IEnumerator Pad16HoldDright(float seconds){
            for(float t=0;t<seconds;t+=Time.unscaledDeltaTime){
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,1,0);
                yield return null;Pad16Watch();
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.25f);
        }

        // Tap and hold of D-pad right do different things, and holding it far from anything turns the view.
        IEnumerator Pad16Hold(Homecoming game){
            game.Pad16Quiet();
            var events=Events16Host.Live;
            for(float t=0;t<10f&&(events==null||!events.Events16FolkReadyNow||game.LeavesOdd84());t+=Time.unscaledDeltaTime){yield return null;events=Events16Host.Live;}
            if(events==null||!events.Events16FolkReadyNow){
                Pad16Line(false,"encounters running",0,1);yield break;
            }
            game.StreetPay(100,"probe");
            var near=game.Pad16Player+WorldData.Direction(game.Pad16Heading)*2f;
            bool started=events.Events16Begin(game,Events16Host.Events16Music,near,0,true);
            yield return Pad16WaitSec(.3f);
            started&=events.Events16Reach(game);
            int cash=game.StreetCash;
            yield return Pad16HoldDright(1f);
            Pad16Line(started&&game.StreetCash==cash&&!events.Events16Active,"hold D-right walks on without tipping",game.StreetCash-cash,events.Events16Active?1:0);
            started=events.Events16Begin(game,Events16Host.Events16Music,near,0,true);
            yield return Pad16WaitSec(.3f);
            started&=events.Events16Reach(game);
            yield return game.Pad16PressProbe(GamepadButton.DpadRight);
            yield return Pad16WaitSec(.2f);
            Pad16Line(started&&game.StreetCash<cash,"tap D-right leaves a tip",game.StreetCash-cash,events.Events16JoinedNow?1:0);
            events.Events16Clear("probe");

            started=events.Events16Begin(game,Events16Host.Events16Wallet,near,0,true);
            yield return Pad16WaitSec(.3f);
            started&=events.Events16Reach(game);
            yield return game.Pad16PressProbe(GamepadButton.DpadRight);
            yield return Pad16WaitSec(.2f);
            Pad16Line(started&&events.Events16PhaseNow>=2,"wallet picked up by pad",events.Events16PhaseNow,2);
            var back=game.Pad16Player;
            var away=back;
            for(int k=0;k<16;k++){
                var q=back+WorldData.Direction(k*Mathf.PI/8f)*60f;
                if((q-events.Events16GoalNow).sqrMagnitude>35f*35f){away=q;break;}
            }
            game.Pad16JumpTo(away,game.Pad16Heading);
            yield return Pad16WaitSec(.5f);
            float facing=game.Pad16Heading;
            yield return Pad16HoldDright(1f);
            float turned=Mathf.Abs(Mathf.DeltaAngle(facing*Mathf.Rad2Deg,game.Pad16Heading*Mathf.Rad2Deg));
            Pad16Line(turned>40f&&events.Events16Active&&events.Events16JoinedNow,"E still turns the view away from the encounter",turned,events.Events16Active?1:0);
            events.Events16Clear("probe");
            game.Pad16JumpTo(back,game.Pad16Heading);
            yield return Pad16WaitSec(.5f);
        }

        IEnumerator Pad16Stops(Homecoming game){
            var back=game.Pad16Player;
            var stop=game.TownData.stops[0].position;
            game.Pad16JumpTo(stop+new Vector2(60,0),game.Pad16Heading);
            yield return Pad16WaitSec(.5f);
            int before=pad16StopPulses;
            game.Pad16JumpTo(stop,game.Pad16Heading);
            yield return Pad16WaitSec(2f);
            Pad16Line(pad16StopPulses==before+1&&pad16RumbleLeft<=0,"a stop buzzes once",pad16StopPulses-before,pad16RumbleLeft);
            game.Pad16JumpTo(stop+new Vector2(60,0),game.Pad16Heading);
            yield return Pad16WaitSec(.4f);
            game.Pad16JumpTo(stop,game.Pad16Heading);
            yield return Pad16WaitSec(.6f);
            Pad16Line(pad16StopPulses==before+2,"and again after leaving",pad16StopPulses-before,2);
            game.Pad16JumpTo(back,game.Pad16Heading);
            yield return Pad16WaitSec(.5f);
        }

        // What the button or field with the focus says, in whichever menu is open.
        static UnityEngine.UIElements.TextElement Pad16Focus60{
            get{
                foreach(var document in FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsInactive.Exclude))
                    if(document.rootVisualElement?.panel?.focusController.focusedElement is UnityEngine.UIElements.TextElement focused)return focused;
                return null;
            }
        }
        static string Pad16Focused{
            get{
                var focused=Pad16Focus60;
                return focused==null?"":string.IsNullOrEmpty(focused.text)?focused.name:focused.text;
            }
        }
        // Steps the focus about until it stands on the named button.
        IEnumerator Pad16Seek(string name){
            // To the top, then row by row: each to its right end and its left end.
            bool top=false;
            for(int leg=0,steps=0;steps<150;steps++){
                var from=Pad16Focus60;
                if(Pad16Focused.StartsWith(name,System.StringComparison.OrdinalIgnoreCase))yield break;
                if(!top)yield return Pad16Dpad(0,1);
                else if(leg==0)yield return Pad16Dpad(1,0);
                else if(leg==1)yield return Pad16Dpad(-1,0);
                else yield return Pad16Dpad(0,-1);
                yield return Pad16WaitSec(.05f);
                bool moved=Pad16Focus60!=from;
                if(!top)top=!moved;
                else if(leg==2){
                    if(!moved)break;
                    leg=0;
                }else if(!moved)leg++;
            }
            Pad16Line(false,"the pad reaches "+name,0,1);
        }

        IEnumerator Pad16Doors(Homecoming game){
            var back=game.Pad16Player;
            game.StreetPay(100000,"probe");
            int food=-1,garage=-1;
            for(int i=0;i<Shops15Places.All.Length;i++){
                if(food<0&&Shops15Places.All[i].kind==Shops15Places.Food&&!Rooms19Host.LeadsIn(i))food=i;
                if(garage<0&&Shops15Places.All[i].kind==Shops15Places.Garage)garage=i;
            }
            // Where a mission waits at the door, D-right asks about that first: take a shop without one.
            for(int i=food;i<Shops15Places.All.Length;i++){
                if(Shops15Places.All[i].kind!=Shops15Places.Food)continue;
                game.Pad16JumpTo(Shops15Places.All[i].door,game.Pad16Heading);
                yield return Pad16WaitSec(1f);
                if(!game.Shops15MissionWantsE)break;
            }
            yield return Pad16Dpad(1,0);
            yield return Pad16WaitSec(.3f);
            Pad16Line(Shops15Host.Pad16MenuUp,"D-right opens a shop",Shops15Host.Pad16MenuUp?1:0,1);
            Vector2 stood=game.Pad16Player;
            yield return Pad16HoldStick(new Vector2(0,1),Vector2.zero,0,0,.5f);
            Pad16Line((game.Pad16Player-stood).magnitude<.3f,"the stick does not walk in a menu",(game.Pad16Player-stood).magnitude,0);
            yield return Pad16Seek("BUY");
            yield return Pad16Shot("shop");
            int cash=game.StreetCash;
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.2f);
            Pad16Line(game.StreetCash<cash,"A buys in a shop",game.StreetCash-cash,Pad16Focused.Length);
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.3f);
            Pad16Line(!Shops15Host.Pad16MenuUp&&game.Pad16Page==0,"B closes the shop",Shops15Host.Pad16MenuUp?1:0,game.Pad16Page);

            var shops=Shops15Host.Pad16Host();
            shops.Pad16OpenAt(garage);
            yield return Pad16WaitSec(.3f);
            int paint=shops.Pad16PaintNow;
            yield return Pad16Seek("paint-"+((paint+1)%8));
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.2f);
            Pad16Line(shops.Pad16PaintNow!=paint,"a paint swatch answers to A",shops.Pad16PaintNow,paint);
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.3f);

            game.Pad16JumpTo(Homes16Places.All[0].door,game.Pad16Heading);
            yield return Pad16WaitSec(1f);
            yield return Pad16Dpad(1,0);
            yield return Pad16WaitSec(.3f);
            Pad16Line(Homes16Host.Pad16MenuUp,"D-right opens a home",Homes16Host.Pad16MenuUp?1:0,1);
            yield return Pad16Seek("BUY");
            string hot=Pad16Focused;
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.2f);
            yield return Pad16Seek("CONFIRM");
            cash=game.StreetCash;
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.2f);
            yield return Pad16Shot("home");
            Pad16Line(game.StreetCash<cash,"A buys a home",game.StreetCash-cash,hot.Length);
            Pad16Line(Pad16Focused!="","the focus stays on a button",Pad16Focused.Length,1);
            yield return Pad16Tap(east:true);
            yield return Pad16WaitSec(.3f);
            Pad16Line(!Homes16Host.Pad16MenuUp,"B closes the home",Homes16Host.Pad16MenuUp?1:0,0);
            if(game.Pad16PhoneUp){yield return Pad16Dpad(0,1);yield return Pad16WaitSec(.2f);}
            game.Pad16JumpTo(back,game.Pad16Heading);
            yield return Pad16WaitSec(1f);
        }

        // A mouse press and release in the middle of the named element.
        IEnumerator Pad16ClickOn(Homecoming game,string name){
            var at=game.I4ScreenPoint(name);
            var mouse=Mouse.current??InputSystem.AddDevice<Mouse>();
            foreach(bool down in new[]{false,true,false}){
                InputSystem.QueueStateEvent(mouse,new MouseState{position=at}.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left,down));
                yield return Pad16WaitSec(.1f);
            }
            yield return Pad16WaitSec(.2f);
        }

        IEnumerator Pad16Mouse(Homecoming game){
            yield return Pad16ClickOn(game,"controls");
            Pad16Line(game.Pad16Page==Homecoming.I4PadPage,"a mouse click opens CONTROLS",game.Pad16Page,Homecoming.I4PadPage);
            game.Pad16Page=Homecoming.I4PadPage;
            yield return Pad16WaitSec(.2f);
            bool rumble=pad16Rumble;
            yield return Pad16ClickOn(game,"rumble");
            Pad16Line(pad16Rumble!=rumble,"a mouse click moves a setting",pad16Rumble?1:0,rumble?1:0);
            pad16Rumble=rumble;
            yield return Pad16ClickOn(game,"pad-back");
            Pad16Line(game.Pad16Page==3,"a mouse click on BACK closes it",game.Pad16Page,3);
            game.Pad16Page=0;
            yield return Pad16WaitSec(.2f);
        }

        // A press on a button must not open a text box that the hidden map cursor happens to lie in.
        IEnumerator Pad16Field(Homecoming game){
            game.i4Cursor=new Vector2(500,300);
            game.Pad16Page=31;
            yield return Pad16WaitSec(.3f);
            Pad16Line(game.I2FocusedMenuButton=="coop-back","co-op BACK takes focus",game.Pad16Page,31);
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.3f);
            Pad16Line(!game.I5aKeyboardOpen,"A with a stale map cursor opens no keyboard",game.I5aKeyboardOpen?1:0,0);
            Pad16Line(!game.I5aKeyboardOpen&&game.Pad16Page==3,"co-op BACK works",game.I5aKeyboardOpen?1:0,game.Pad16Page);
        }

        // Numbered questions, asked while in the car, answered from the wheel.
        IEnumerator Pad16Ask(Homecoming game){
            yield return Pad16Stop(game);
            bool offered=game.Pad16Offer();
            yield return Pad16WaitSec(.2f);
            Pad16Line(offered&&game.Pad16Answers==2,"a mission offer in the car",offered?1:0,game.Pad16Answers);
            yield return Pad16WheelAt(Pad16Aim(1,4,false),.35f);
            yield return Pad16Shot("asked");
            yield return Pad16WaitSec(.2f);
            Pad16Line(offered&&game.Pad16Answers==0,"wheel Answer 2 turns it down in the car",game.Pad16Answers,0);

            var events=Events16Host.Live;
            var near=game.Pad16Player+WorldData.Direction(game.Pad16Heading)*3f;
            events.Events16Begin(game,Events16Host.Events16Visitor,near,0,true);
            yield return Pad16WaitSec(.3f);
            for(float t=0;t<.08f;t+=Time.unscaledDeltaTime){
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0,false,false,true);
                yield return null;Pad16Watch();
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.3f);
            Pad16Line(events.Events16JoinedNow&&game.Pad16Answers==3,"visitor asks in the car",events.Events16JoinedNow?1:0,game.Pad16Answers);
            for(int i=0;i<3;i++){
                yield return Pad16WheelAt(Pad16Aim(0,5,false),.35f);
                yield return Pad16WaitSec(.2f);
            }
            Pad16Line(!events.Events16Active,"three wheel answers finish the visitor",events.Events16Active?1:0,events.Events16AskNow);
            events.Events16Clear("probe");
        }

        IEnumerator Pad16Skill(Homecoming game){
            yield return Pad16OnFoot(game);
            yield return Pad16WaitSec(.5f);
            bool was=Pad16.Skills;
            Pad16.Skills=false;
            bool saw=false;
            yield return Pad16WheelSaw(Pad16Aim(12,13,true),Key.Digit0,v=>saw=v);
            Pad16Line(!saw,"no Skills entry while there are no skills",saw?1:0,0);
            Pad16.Skills=true;
            yield return Pad16WheelSaw(Pad16Aim(12,13,true),Key.Digit0,v=>saw=v);
            Pad16Line(saw,"wheel Skills presses 0",saw?1:0,1);
            Pad16.Skills=was;
        }

        // A window holds the side jobs' clock only when playing alone, and ends the stunt slow motion either way.
        IEnumerator Pad16Windows(Homecoming game){
            var side=Side15Host.Pad16Live;
            if(side==null){Pad16Line(false,"side jobs running",0,1);yield break;}
            game.Pad16Board();
            yield return Pad16WaitSec(1f);
            side.Pad16Shift(game);
            yield return Pad16WaitSec(.5f);
            Pad16Line(side.Pad16JobOn&&side.Pad16JobLeft>0,"a shift to time",side.Pad16JobOn?1:0,side.Pad16JobLeft);
            foreach(bool session in new[]{false,true}){
                if(session){
                    Pad16Line(game.Pad16HostSession(),"a session to test in",0,1);
                    yield return Pad16WaitSec(.5f);
                }
                string how=session?"in a session":"alone";
                game.Window16Open(null);
                yield return null;yield return null;
                float left=side.Pad16JobLeft;
                yield return Pad16WaitSec(1.5f);
                float ran=left-side.Pad16JobLeft;
                Pad16Line(side.Pad16JobOn&&(session?ran>.8f:ran<.1f),how+(session?" the job clock runs behind a window":" a window holds the job clock"),ran,1.5f);
                game.Window16Close();
                yield return null;yield return null;
                side.Pad16Slow(game);
                Pad16Line(session?Mathf.Approximately(Time.timeScale,1):Time.timeScale<.5f,
                    how+(session?" the stunt keeps full speed":" the stunt slows the clock"),Time.timeScale,session?1:.32f);
                game.Window16Open(null);
                yield return null;yield return null;
                // Alone, a window also stops the world (LateUpdate in Handling.cs); in a session it runs on.
                Pad16Line((session?Time.timeScale>.9f:Time.timeScale==0)&&side.Pad16SlowLeft<=0,how+" a window ends the slow motion",Time.timeScale,side.Pad16SlowLeft);
                game.Window16Close();
                yield return null;yield return null;
                Pad16Line(Time.timeScale>.9f,how+" full speed after the window",Time.timeScale,1);
            }
            game.Pad16LeaveSession();
            side.Pad16EndShift();
            yield return Pad16WaitSec(.5f);
            yield return Pad16OnFoot(game);
        }

        void Pad16Prompts(){
            bool foot=pad16Game.Pad16Walking&&!pad16Game.Pad16Riding&&!pad16Game.Pad16Aboard;
            string wheel=PadGlyph.Path(foot?"<Gamepad>/rightShoulder":"<Gamepad>/leftShoulder")+" + "+PadGlyph.Path(pad16Southpaw?"<Gamepad>/leftStick":"<Gamepad>/rightStick");
            string shown=Pad16.Text(Pad16Hints.Either("{Traveler} SWITCH","{Wheel} + {Look}: SWITCH"));
            bool ok=shown==wheel+": SWITCH"&&Pad16.Text("{Board} CAR")==PadGlyph.Path("<Gamepad>/buttonNorth")+" CAR";
            if(!ok)Debug.Log("AMHERST pad probe: a wheel hint does not show the pictures");
            Pad16Line(ok,"wheel hints say what to do",ok?1:0,1);
        }

        IEnumerator Pad16WalkCardinals(Homecoming game,string tag){
            var origin=game.Pad16Player;
            float bearing=game.Pad16Heading;
            Vector2[] stick={new Vector2(0,1),new Vector2(0,-1),new Vector2(-1,0),new Vector2(1,0)};
            string[] name={"forward","back","left","right"};
            for(int i=0;i<4;i++){
                // Reversing the stick leaves momentum and camera drift for the next trial.
                game.Pad16JumpTo(origin,bearing);
                yield return Pad16WaitSec(.35f);
                Vector3 cam=Valley.CamForward;cam.y=0;if(cam.sqrMagnitude<.01f)cam=Vector3.forward;
                Vector2 ahead=new Vector2(cam.x,-cam.z).normalized;
                Vector2 right=new Vector2(-ahead.y,ahead.x);
                Vector2 want=ahead*stick[i].y+right*stick[i].x;
                if(want.sqrMagnitude>.01f)want.Normalize();
                Vector2 start=game.Pad16Player;
                yield return Pad16HoldStick(stick[i],Vector2.zero,0,0,1.7f);
                Vector2 delta=game.Pad16Player-start;
                float along=Vector2.Dot(delta,want);
                float face=Mathf.Abs(Mathf.DeltaAngle(game.Pad16Body*Mathf.Rad2Deg,WorldData.Heading(delta.sqrMagnitude>.04f?delta:want)*Mathf.Rad2Deg));
                Pad16Line(along>1.6f&&delta.magnitude>1.6f&&face<55f,tag+" "+name[i],along,face);
            }
            game.Pad16JumpTo(origin,bearing);
            yield return Pad16WaitSec(.35f);
        }

        IEnumerator Pad16OnFoot(Homecoming game){
            if(game.Pad16Walking)yield break;
            yield return Pad16Stop(game);
            yield return Pad16Tap(north:true);
            yield return Pad16WaitSec(.4f);
        }
        IEnumerator Pad16Stop(Homecoming game){
            for(float t=0;t<8f&&!game.Pad16Walking&&Mathf.Abs(game.Pad16Speed)>.1f;t+=Time.unscaledDeltaTime){
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,true,false,false,false,false,false,0,0);
                yield return null;Pad16Watch();
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.1f);
        }

        IEnumerator Pad16Passenger(Homecoming game){
            yield return Pad16OnFoot(game);
            yield return Pad16Dpad(0,1);
            yield return Pad16WaitSec(.3f);
            if(!game.Pad16PhoneUp){Pad16Line(false,"passenger ride",0,1);yield break;}
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.25f);
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.25f);
            yield return Pad16Dpad(0,-1);
            yield return Pad16WaitSec(.12f);
            yield return Pad16Tap(south:true);      // the list of places
            yield return Pad16WaitSec(.25f);
            yield return Pad16Dpad(0,-1);      // just driving around
            yield return Pad16WaitSec(.12f);
            yield return Pad16Tap(south:true);
            yield return Pad16WaitSec(.25f);
            Debug.Log("AMHERST pad probe: ride asked, "+game.Pad16RideNow);
            yield return Pad16Menu();      // the phone away while the car comes
            float wait=0;
            while(!game.Pad16RideWaiting&&wait<90f){wait+=Time.unscaledDeltaTime;yield return null;}
            if(game.Pad16RideWaiting){
                game.Pad16ToRide();
                yield return Pad16WaitSec(.3f);
                yield return Pad16Tap(north:true);
                yield return Pad16WaitSec(1.5f);
            }
            if(!game.Pad16Aboard)Debug.Log("AMHERST pad probe: ride now "+game.Pad16RideNow);
            Pad16Line(game.Pad16Aboard,"passenger get in",game.Pad16Aboard?1:0,wait);
            if(game.Pad16Aboard){
                yield return Pad16Tap(east:true);
                yield return Pad16WaitSec(.2f);
                Pad16Line(game.Pad16Chase,"passenger view",game.Pad16Chase?1:0,0);
                bool skip=false;
                for(float t=0;t<1.3f;t+=Time.unscaledDeltaTime){
                    Pad16Queue(Vector2.zero,Vector2.zero,0,0,true,false,false,false,false,false,0,0);
                    yield return null;Pad16Watch();skip|=game.Pad16Skipping||PadHeld(Key.Space);
                }
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
                yield return Pad16WaitSec(.3f);
                Pad16Line(skip,"passenger skip",game.Pad16Skipping?1:0,0);
                // The first press asks the friend to pull over; once the car stands, the next one gets out.
                for(int press=0;press<8&&game.Pad16Aboard;press++){
                    yield return Pad16Tap(north:true);
                    for(float t=0;t<4f&&game.Pad16Aboard;t+=Time.unscaledDeltaTime)yield return null;
                }
                Pad16Line(!game.Pad16Aboard,"passenger let out",game.Pad16Aboard?1:0,0);
            }
            if(game.Pad16PhoneUp){yield return Pad16Dpad(0,1);yield return Pad16WaitSec(.2f);}
        }

        static bool Pad16FindOpen(Homecoming game,out Vector2 at){
            at=game.Pad16Player;
            for(int r=0;r<14;r++)for(int k=0;k<8;k++){
                var q=game.Pad16Player+WorldData.Direction(k*Mathf.PI/4f)*(3f+r*2.2f);
                if(!game.Pad16Resident(q)||!game.Pad16Clear(q))continue;
                bool ok=true;
                for(int d=0;d<4&&ok;d++)for(float step=.5f;step<=10;step+=.5f){
                    var p=q+WorldData.Direction(game.Pad16Heading+d*Mathf.PI*.5f)*step;
                    if(!game.Pad16Clear(p)||(p-game.Pad16Parked).sqrMagnitude<9){ok=false;break;}
                }
                if(!ok)continue;
                at=q;return true;
            }
            return false;
        }

        static Vector2 Pad16Aim(int i,int n,bool rim){
            float ang=(i+.5f)/Mathf.Max(1,n)*Mathf.PI*2f;
            float m=rim?.95f:.58f;
            return new Vector2(Mathf.Sin(ang)*m,Mathf.Cos(ang)*m);
        }

        void Pad16Line(bool pass,string what,float a,float b){
            if(pass)Debug.Log("PROBE PASS "+what);
            else{pad16ProbeFails++;Debug.Log("PROBE FAIL "+what+" "+a.ToString("0.###")+" "+b.ToString("0.###")+"   "+Pad16State());}
        }

        string pad16Seen="";
        /// <summary>What the pad code saw during the last pushed input.</summary>
        string Pad16State(){string s=pad16Seen;pad16Seen="";return s;}
        void Pad16Watch(){
            var g=Homecoming.Game;
            pad16Seen="live "+pad16Live+" stick "+pad16Virtual.leftStick.ReadValue()+" lb "+pad16Virtual.leftShoulder.isPressed+" gas "+pad16Gas.ToString("0.##")+" page "+Valley.Page+" phone "+g.Pad16Phone
                +" inspect "+g.Pad16Inspect+" walking "+g.Pad16Walking+" aboard "+g.Pad16Aboard+" paused "+Valley.Paused+" ring "+pad16WheelRing+" pick "+pad16WheelPick+" fire "+pad16WheelFire+" enabled "+pad16Virtual.enabled;
        }

        IEnumerator Pad16WaitSec(float seconds){
            float t=0;while(t<seconds){t+=Time.unscaledDeltaTime;yield return null;}
        }

        IEnumerator Pad16HoldStick(Vector2 left,Vector2 right,float lt,float rt,float seconds,bool south=false,bool west=false,bool ls=false,bool rs=false,bool rb=false){
            float t=0;
            while(t<seconds){
                Pad16Queue(left,right,lt,rt,south,false,west,false,false,false,0,0,false,rb,ls,rs);
                t+=Time.unscaledDeltaTime;yield return null;Pad16Watch();
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return null;
        }

        IEnumerator Pad16Tap(bool south=false,bool east=false,bool west=false,bool north=false){
            float t=0;
            while(t<.08f){
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,south,east,west,north,false,false,0,0);
                t+=Time.unscaledDeltaTime;yield return null;Pad16Watch();
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.08f);
        }

        IEnumerator Pad16Dpad(float x,float y){
            float t=0;
            while(t<.08f){
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,x,y);
                t+=Time.unscaledDeltaTime;yield return null;Pad16Watch();
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.08f);
        }

        IEnumerator Pad16View(){
            float t=0;
            while(t<.08f){
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,true,0,0);
                t+=Time.unscaledDeltaTime;yield return null;Pad16Watch();
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.08f);
        }

        IEnumerator Pad16Menu(){
            float t=0;
            while(t<.08f){
                Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,true,false,0,0);
                t+=Time.unscaledDeltaTime;yield return null;Pad16Watch();
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.08f);
        }

        IEnumerator Pad16WheelAt(Vector2 right,float seconds){
            float t=0;
            while(t<seconds){
                Pad16Queue(Vector2.zero,right,0,0,false,false,false,false,false,false,0,0,action70:true);
                t+=Time.unscaledDeltaTime;yield return null;Pad16Watch();
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.12f);
        }

        IEnumerator Pad16WheelSaw(Vector2 right,Key key,System.Action<bool> done){
            float t=0;
            while(t<.32f){
                Pad16Queue(Vector2.zero,right,0,0,false,false,false,false,false,false,0,0,action70:true);
                t+=Time.unscaledDeltaTime;yield return null;Pad16Watch();
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            bool saw=false;t=0;
            while(t<.16f){
                if(PadTap(key)||PadHeld(key))saw=true;
                t+=Time.unscaledDeltaTime;yield return null;Pad16Watch();
            }
            done(saw);
        }

        IEnumerator Pad16WheelHold(Vector2 right,float seconds){
            float t=0;
            while(t<seconds){
                Pad16Queue(Vector2.zero,right,0,0,false,false,false,false,false,false,0,0,action70:true);
                t+=Time.unscaledDeltaTime;yield return null;Pad16Watch();
            }
            Pad16Queue(Vector2.zero,Vector2.zero,0,0,false,false,false,false,false,false,0,0);
            yield return Pad16WaitSec(.12f);
        }

        IEnumerator Pad16Shot(string name){
            yield return new WaitForEndOfFrame();
            string dir=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(dir))ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));
            yield return null;
        }

        void Pad16Queue(Vector2 left,Vector2 right,float lt,float rt,bool south,bool east,bool west,bool north,bool menu,bool view,float dx,float dy,bool lb=false,bool rb=false,bool ls=false,bool rs=false,bool action70=false){
            if(pad16Virtual==null)return;
            var state=new GamepadState{leftStick=left,rightStick=right,leftTrigger=lt,rightTrigger=rt};
            if(south)state=state.WithButton(GamepadButton.South);
            if(east)state=state.WithButton(GamepadButton.East);
            if(west)state=state.WithButton(GamepadButton.West);
            if(north)state=state.WithButton(GamepadButton.North);
            if(menu)state=state.WithButton(GamepadButton.Start);
            if(view)state=state.WithButton(GamepadButton.Select);
            if(action70){
                rb=pad16Game.Pad16Walking&&!pad16Game.Pad16Riding&&!pad16Game.Pad16Aboard;
                lb=!rb;
            }
            if(lb)state=state.WithButton(GamepadButton.LeftShoulder);
            if(rb)state=state.WithButton(GamepadButton.RightShoulder);
            if(ls)state=state.WithButton(GamepadButton.LeftStick);
            if(rs)state=state.WithButton(GamepadButton.RightStick);
            if(dx<-.5f)state=state.WithButton(GamepadButton.DpadLeft);
            if(dx>.5f)state=state.WithButton(GamepadButton.DpadRight);
            if(dy>.5f)state=state.WithButton(GamepadButton.DpadUp);
            if(dy<-.5f)state=state.WithButton(GamepadButton.DpadDown);
            InputSystem.QueueStateEvent(pad16Virtual,state);
            InputSystem.Update();
        }
    }

    public sealed partial class Shops15Host
    {
        internal static Shops15Host Pad16Host()=>shops15Live;
        internal void Pad16OpenAt(int place)=>Shops15Open(place);
        internal int Pad16PaintNow=>shops15Paint;
    }

    public sealed partial class Homecoming
    {
        // Start on a road just over 2 km from a real numbered stop. Only the virtual pad drives the map.
        internal int Pad30Setup(){
            Navigate(-1);
            for(int i=0;i<data.stops.Length;i++){
                var end=data.stops[i].position;
                for(int j=0;j<16;j++){
                    var road=data.Pin(end+WorldData.Direction(j*Mathf.PI/8)*2025,"Start");
                    float d=Vector2.Distance(road.position,end);
                    if(d<2005||d>2045||data.Route(road.position,data.stops[i]).Count==0)continue;
                    Pad16JumpTo(road.position,road.heading);
                    return i;
                }
            }
            return 0;
        }
        internal Vector2 Pad30Point=>mapCenter+(i4Cursor-i5aViewport.layout.center)/zoom;
        internal bool Pad30Places=>pad30Group==1;
        internal float Pad30Scale=>zoom;
        internal bool Pad30Centered=>page==1&&pad30Active&&Vector2.Distance(player,mapCenter)<1&&
            Vector2.Distance(pad30Aim,i5aViewport.layout.center)<1;
        internal float Pad30Distance(int goal)=>Vector2.Distance(data.stops[goal].position,player);
        internal Vector2 Pad30Delta(int goal)=>i5aViewport.layout.center+(data.stops[goal].position-mapCenter)*zoom-i4Cursor;
        internal int Pad30Target=>target;
        internal void I5aFocusFinder()=>i5aFinder.Focus();
        internal bool I4PadKeysShown=>i2Page==3&&i2Root.Q("shortcuts")[0].Q<Label>(null,"key").text==i4PadKeys?[0];
        internal Vector2 I4ScreenPoint(string name){
            var element=i2Root?.Q(name);
            if(element==null)return Vector2.zero;
            var at=element.worldBound.center*Hud.Scale;
            return new Vector2(at.x,Screen.height-at.y);
        }
        internal string I2FocusedMenuButton=>(i2Root?.panel?.focusController.focusedElement as UnityEngine.UIElements.Button)?.name;
        internal bool Pad16Highlight(string name){
            if(i2Root?.panel?.focusController.focusedElement is not UnityEngine.UIElements.Button b||b.name!=name)return false;
            var style=b.resolvedStyle;
            return b.visible&&b.worldBound.width>0&&style.borderLeftWidth>=2&&style.borderLeftColor.a>0;
        }
        // Let the normal input update deliver the press edge.
        internal IEnumerator Pad16PressProbe(GamepadButton button)=>PadPress47(button);
        internal void Pad16Quiet(){
            missions13Offer=missions13Later=-1;
            missions13?.Still(120);
        }
        internal void Pad16AtHome(){
            var at=Destination(0).position;
            Teleport(at,WorldData.Heading(new Vector2(662,-1016)-at)+Mathf.PI*.5f);
        }
        internal bool I2ProbeGraphics(){
            if(!I2GraphicsAvailable)return false;
            page=Options74;
            return true;
        }

        internal bool Pad16Offer(){
            if(missions13==null)return false;
            for(int i=0;i<missions13HasStart.Length;i++)if(missions13HasStart[i]&&Missions13Waiting(i)){Missions13Ask(i);return true;}
            return false;
        }
        internal bool Pad16Ready=>ready;
        internal void Pad16Board(){Teleport(player,heading);}      // a jump puts the traveler in the car
        internal bool Pad16HostSession(){
            coop16Bind=Amherst.Net16.Net16Address.From(System.Net.IPAddress.Loopback,0).Ip;      // this PC only
            return Coop16Host(47655,"ABC234");
        }
        internal void Pad16LeaveSession()=>Coop16Stop();
        internal void Pad16Face(float h){heading=bodyAngle=h;}
    }

    public sealed partial class Side15Host
    {
        internal static Side15Host Pad16Live=>side15Live;
        internal bool Pad16JobOn=>side15JobOn;
        internal bool Pad16JobFood=>side15JobFood;
        internal bool Pad16Stats=>side15Stats;
        internal bool Pad16RaceOn=>side15RaceOn;
        internal void Pad16Shift(Homecoming game){side15Stats=false;if(!side15JobOn)Side15ToggleJob(game,false);}
        internal void Pad16EndShift()=>Side15JobsClear("probe");
        internal float Pad16JobLeft=>side15JobLeft;
        internal void Pad16Slow(Homecoming game)=>Side15BeginSlow(game);
        internal float Pad16SlowLeft=>side15SlowLeft;
        internal Vector2 Pad16RaceGate=>side15RaceStart[0];
    }
}
#endif
