using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Keyboard and pad, side by side. Every Key the game reads is listed with the
// pad way for each context. Checks, walks and probes are left out.
//
// KEY          ON FOOT                         DRIVING / RIDING                 PASSENGER                 MENUS / MAP / PHONE
// W / Up       left stick forward              right trigger gas                —                         phone up, map cursor
// S / Down     left stick back; tap = drop     left trigger brake / reverse     —                         phone down
// A / Left     left stick left                 left stick steer                 —                         phone left, menu focus
// D / Right    left stick right                left stick steer                 —                         phone right
// arrows       same as WASD                    same as WASD                     —                         phone, radio, search
// Space        A jump                          A handbrake / rear brake         hold A skip               —
// Shift        left stick click run            wheel Push on the bike           —                         —
// C            wheel View                      B view                           B view                    —
// E            D-pad right                     hold left stick click horn       —                         shop close uses E
// F            Y                               Y get out                        Y                         —
// G            wheel Guided                    wheel Guided                     —                         —
// H            left bumper weapons             wheel Home                       —                         —
// I            wheel Activities                wheel Activities                 —                         —
// J            wheel Journal                   wheel Journal                    —                         —
// K            —                               wheel Paint                      —                         —
// L            —                               X lights                         —                         —
// M            View                            View                             View                      View closes map
// N            wheel Traveler                  wheel Traveler                   —                         —
// O            D-pad up                        D-pad up                         D-pad up                  D-pad up
// P            wheel Postcard                  wheel Postcard                   —                         —
// Q            right stick click look behind   hold right stick click           right stick               inspect orbit
// R            wheel Recover                   wheel Recover                    —                         —
// T            wheel Time                      wheel Time                       —                         —
// U            wheel Stones                    —                                —                         —
// V            wheel Mute                      wheel Mute                       —                         —
// X            wheel Crossing; X punches       —                                —                         map right click
// Y            wheel Weather                   wheel Weather                    —                         —
// Z            wheel Zoom while inspecting     —                                —                         —
// B            B back                          wheel Swap car                   —                         B back
// Comma        —                               D-pad left                       —                         —
// Period       —                               D-pad right                      —                         —
// Slash        —                               wheel Hazards                    —                         —
// Tab          wheel Inspect                   wheel Inspect                    —                         B leaves inspect
// Enter        —                               —                                —                         A
// Esc          Menu; B cancel                  Menu                             Menu                      B / Menu
// Backspace    —                               —                                —                         B on the phone
// 1 2 3 4      wheel Answer 1-4                wheel: answers while asked       wheel: answers while asked —
// 5            —                               wheel Taxi (held)                —                         —
// 6            —                               wheel Supper (held)              —                         —
// 7            —                               wheel Side stats                 —                         —
// 8            —                               wheel Race                       —                         —
// 9            —                               wheel Leave race                 —                         —
// 0            wheel Skills (Pad16.Skills)     wheel Skills (Pad16.Skills)      —                         on-screen keyboard
// Minus        —                               —                                —                         map zoom out, trigger
// F3           wheel Stats                     wheel Stats                      —                         —
// Alt          —                               hold right bumper radio          hold right bumper         radio stick chooses
// mouse look   right stick                     right stick, returns             right stick               —
// mouse click  X punch                         —                                —                         A click, X right click
// mouse wheel  —                               radio                            —                         triggers zoom / scroll
//
// The action wheel uses the right bumper on foot and the left bumper in vehicles.
// Two rings: inner for the first eight, outer rim for the rest.

namespace Amherst
{
    public static class Pad16
    {
        public const string SaveKey="amherst.pad.v1";
        public static Pad16Host Host;
        public static bool On=>Host!=null&&Host.pad16Live;
        public static bool UsingPad=>On&&Host.pad16UsingPad;
        public static bool Probe=>Host!=null&&Host.pad16Probe;
        // The pad in use was unplugged and nobody has gone on yet.
        public static bool Lost=>On&&Host.pad16Lost;

        // The skills page lives on another branch; switched on once it is merged.
        public static bool Skills;
        // True while a shop or home menu is up: they leave Valley.Page at 0.
        public static bool OverMenu=>Shops15Host.Pad16MenuUp||Homes16Host.Pad16MenuUp;
        public static string Text(string s)=>Pad16Hints.Text(s);
        public static float Gas(float keys)=>On?Host.MixGas(keys):keys;
        public static float Turn(float keys)=>On?Host.MixTurn(keys):keys;
        public static bool Tap(Key key)=>On&&Host.PadTap(key);
        public static bool Held(Key key)=>On&&Host.PadHeld(key);
        public static bool Punch=>On&&Host.pad16Punch;
        public static bool Jog=>On&&Host.pad16Jog;
        public static bool RadioHold=>On&&Host.pad16Radio;
        public static bool RadioLeft=>On&&Host.pad16RadioLeft;
        public static bool RadioRight=>On&&Host.pad16RadioRight;
        public static void Look(Homecoming game,float dt){if(On)Host.ApplyLook(game,dt);}
        public static void Orbit(Homecoming game,float dt){if(On)Host.ApplyOrbit(game,dt);}
        // The self-test plays with a virtual pad inside test mode, so that nobody's save game is touched.
        public static bool Testing=>On&&Host.pad16Probe;
    }

    [DefaultExecutionOrder(-200)]
    public sealed partial class Pad16Host:MonoBehaviour
    {
        internal bool pad16Live,pad16Probe,pad16UsingPad,pad16Punch,pad16Jog,pad16Radio,pad16RadioLeft,pad16RadioRight;
        internal bool pad16Wheel,pad16Lost;
        // What the pad does in a full-screen page. UI Toolkit moves the focus and presses the buttons by itself.
        internal Vector2 pad16MenuStick;
        internal float pad16MenuZoom;
        internal bool filter31,pad16MenuPin,pad30Center,pad30Ride,pad30Find;
        internal bool map126Go;
        float map126Pressed=-1;
        internal int pad30Cycle;
        internal Vector2 pad30Jump;
        internal Gamepad pad16Virtual;
        internal float pad16Dead=.18f,pad16Curve=1.35f,pad16LookX=2.4f,pad16LookY=1.8f;
        internal float mouse132Speed=1;
        internal bool mouse132Invert;
        internal bool pad16Invert,pad16Rumble=true,pad16Southpaw;
        float pad16Gas,pad16Turn,pad16LookYaw,pad16LookPitch,pad16OrbitX,pad16OrbitY,pad16Zoom;
        float pad16RumbleLow,pad16RumbleHigh,pad16RumbleLeft,pad16SaveWait,pad16LostWait;
        int pad16Frame=-1,pad16Device=-1,pad16SeenImpacts,pad16SeenKnocks,pad16WheelPick,pad16WheelRing;
        bool pad16Logged,pad16SouthWas,pad16EastWas,pad16WestWas,pad16NorthWas;
        bool pad16Sprint;float pad16SprintSince;
        bool pad16ViewWas,pad16MenuWas,pad16LsWas,pad16RsWas,pad16LbWas,pad16RbWas;
        bool pad16DpadLWas,pad16DpadRWas,pad16DpadUWas,pad16DpadDWas;
        internal Vector2 wheelStick70;
        int pad16PhoneDir,pad16RadioDir,pad16ReadId=-1;
        float pad16PhoneWait;
        // The probe indexes the sampled phone step by its original key.
        sealed class PadCommands : HashSet<Cmd> {
            internal bool this[int key]=>Contains(Actions.Command((Key)key));
        }
        readonly PadCommands pad16Tap=new PadCommands();
        readonly HashSet<Cmd> pad16HeldCommands=new HashSet<Cmd>();
        readonly string[] pad16WheelA=new string[14];
        readonly string[] pad16WheelB=new string[14];
        readonly Cmd[] pad16WheelKeyA=new Cmd[14];
        readonly Cmd[] pad16WheelKeyB=new Cmd[14];
        internal int pad16WheelUsed;
        int pad16WheelNA,pad16WheelNB;
        Cmd pad16WheelFire;
        bool pad16WheelPulse,pad16AtStop;
        internal int pad16StopPulses;
        Homecoming pad16Game;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Pad16Boot(){
            if(Pad16.Host!=null)return;
            bool probe=Valley.Probe("-pad16Probe")||Valley.Probe("-padmap30Probe");
            var go=new GameObject("pad");
            DontDestroyOnLoad(go);
            Pad16.Host=go.AddComponent<Pad16Host>();
            Pad16.Host.pad16Probe=probe;
        }

        void Awake(){
            Hud.Paint+=Pad16Paint;
            Pad16Load();
        }

        void Update(){
            try{Pad16Tick();}
            catch(Exception e){Pad16Fail(e);}
        }

        void Pad16Paint(){
            if(!pad16Live)return;
            try{Pad16Draw();}
            catch(Exception e){Pad16Fail(e);}
        }

        void OnApplicationFocus(bool focus){if(!focus&&!pad16Probe)Pad16Silence();}
        void OnApplicationPause(bool pause){if(pause)Pad16Silence();}
        void OnApplicationQuit(){Pad16Silence();Pad16Save();}
        void OnDestroy(){
            Hud.Paint-=Pad16Paint;
            Actions.Cancel();
            Pad16Silence();
            Pad16Save();
            if(pad16Virtual!=null){InputSystem.RemoveDevice(pad16Virtual);pad16Virtual=null;}
            if(Pad16.Host==this)Pad16.Host=null;
        }

        void Pad16Fail(Exception e){
            pad16Live=false;
            Pad16Silence();
            Valley.Disable("pad",e.GetType().Name+": "+e.Message);
            Debug.LogException(e);
        }

        internal void Pad16Sample(){
            if(pad16Frame==Time.frameCount)return;
            pad16Frame=Time.frameCount;
            pad16Tap.Clear();
            pad16HeldCommands.Clear();
            pad16Punch=false;pad16Jog=false;pad16Radio=false;pad16RadioLeft=pad16RadioRight=false;
            pad16Gas=pad16Turn=0;pad16LookYaw=pad16LookPitch=0;pad16OrbitX=pad16OrbitY=pad16Zoom=0;
            pad16MenuStick=Vector2.zero;pad16MenuZoom=0;pad16MenuPin=pad30Center=pad30Ride=pad30Find=false;
            map126Go=false;
            if(Valley.Page!=1)map126Pressed=-1;
            filter31=false;pad30Cycle=0;pad30Jump=default;
            if(!pad16Live)return;
            if(Valley.Testing&&!pad16Probe)return;
            Pad16ReadDevices();
        }

        void Pad16Tick(){
            var game=Homecoming.Game;
            if(game==null){pad16Game=null;return;}
            if(pad16Game!=game){pad16Game=game;Pad16Bind(game);}
            if(!pad16Live){
                if(Valley.Failed("pad"))return;
                pad16Live=true;
            }
            if(!pad16Logged){
                pad16Logged=true;
                Debug.Log("AMHERST pad ready: gamepad, last device wins");
            }
            Pad16Sample();
            Pad16WatchLost(game);
            Pad16RumbleTick(game);
            pad16SaveWait-=Time.unscaledDeltaTime;
            if(pad16SaveWait<=0){pad16SaveWait=12;Pad16Save();}
            if(pad16WheelPulse){pad16WheelPulse=false;pad16WheelFire=Cmd.None;}
        }

        void Pad16Bind(Homecoming game){
            pad16SeenImpacts=game.Pad16Impacts;
            pad16SeenKnocks=game.Pad16Knocks;
        }

        void Pad16ReadDevices(){
            var keys=Keyboard.current;
            var mouse=Mouse.current;
            bool keyUsed=false;
            if(keys!=null&&keys.anyKey.wasPressedThisFrame)keyUsed=true;
            if(mouse!=null&&(mouse.delta.ReadValue().sqrMagnitude>4||mouse.leftButton.wasPressedThisFrame||mouse.rightButton.wasPressedThisFrame))keyUsed=true;
            var pad=pad16Virtual!=null&&pad16Virtual.added?pad16Virtual:Gamepad.current;
            if(pad16ReadId>=0){
                var old=InputSystem.GetDeviceById(pad16ReadId);
                if(old==null||!old.added){Pad16LetGo();pad16ReadId=-1;}
            }
            if(pad!=null)pad16ReadId=pad.deviceId;
            bool padUsed=false;
            if(pad!=null){
                padUsed=pad.leftStick.ReadValue().sqrMagnitude>.04f||pad.rightStick.ReadValue().sqrMagnitude>.04f
                    ||pad.leftTrigger.ReadValue()>.08f||pad.rightTrigger.ReadValue()>.08f
                    ||pad.buttonSouth.wasPressedThisFrame||pad.buttonEast.wasPressedThisFrame
                    ||pad.buttonWest.wasPressedThisFrame||pad.buttonNorth.wasPressedThisFrame
                    ||pad.startButton.wasPressedThisFrame||pad.selectButton.wasPressedThisFrame
                    ||pad.leftShoulder.wasPressedThisFrame||pad.rightShoulder.wasPressedThisFrame
                    ||pad.dpad.ReadValue().sqrMagnitude>.1f||pad.leftStickButton.wasPressedThisFrame
                    ||pad.rightStickButton.wasPressedThisFrame;
                if(padUsed&&pad.added)pad16Device=pad.deviceId;
            }
            if(padUsed)pad16UsingPad=true;
            else if(keyUsed)pad16UsingPad=false;
            // The player went on, with the keyboard or with a pad: the message has done its job.
            if(padUsed||keys!=null&&keys.anyKey.wasPressedThisFrame||mouse!=null&&mouse.leftButton.wasPressedThisFrame)pad16Lost=false;
            if(pad==null)return;
            var game=pad16Game;
            bool walking=game!=null&&game.Pad16Walking;
            bool riding=game!=null&&game.Pad16Riding;
            bool aboard=game!=null&&game.Pad16Aboard;
            bool phone=game!=null&&game.Pad16Phone&&Valley.Page==0;
            bool inspect=game!=null&&game.Pad16Inspect;
            int page=Valley.Page;
            bool menuPage=page!=0||Pad16.OverMenu;
            bool foot=walking&&!riding&&!aboard;
            if(!foot||phone||menuPage)pad16Sprint=false;
            Vector2 left=Pad16Stick(Actions.Vector(pad16Southpaw?Cmd.Look:Cmd.Move));
            Vector2 right=Pad16Stick(Actions.Vector(pad16Southpaw?Cmd.Move:Cmd.Look));
            float lt=Pad16Trigger(Actions.Axis(Cmd.Brake));
            float rt=Pad16Trigger(Actions.Axis(Cmd.Gas));
            // Track edges across context changes, including a held confirm when a page closes.
            bool south=Actions.Held(phone?Cmd.Accept:menuPage?Cmd.Click:foot?Cmd.Jump:riding?Cmd.RearBrake:Cmd.Handbrake);
            bool east=Actions.Held(phone?Cmd.Return:menuPage?Cmd.Close:inspect?Cmd.LeaveInspect:foot?Cmd.Cancel:riding?Cmd.BikeView:Cmd.View);
            bool west=Actions.Held(menuPage?Cmd.Pin:inspect?Cmd.InspectZoom:foot?Cmd.Punch:Cmd.Headlights);
            bool north=Actions.Held(riding?Cmd.Dismount:Cmd.Board);
            bool answers278=game!=null&&game.Answers278&&!phone&&!menuPage;
            if(game!=null&&game.Talk132OwnButtons)south=east=false;
            if(answers278){
                if(south)pad16SouthWas=true;
                if(east)pad16EastWas=true;
            }
            if(answers278&&Mathf.Abs(left.y)>Mathf.Abs(left.x))left=default;
            bool southTap=south&&!pad16SouthWas,eastTap=east&&!pad16EastWas;
            bool westTap=west&&!pad16WestWas,northTap=north&&!pad16NorthWas;
            bool menuHeld=Actions.Held(Cmd.Menu),viewHeld=Actions.Held(Cmd.OpenMap);
            bool menu=menuHeld&&!pad16MenuWas,view=viewHeld&&!pad16ViewWas;
            bool lb=Actions.Held(Cmd.Wheel),rb=Actions.Held(Cmd.Tune);
            bool ls=Actions.Held(foot?Cmd.Sprint:Cmd.Horn),rs=Actions.Held(Cmd.Glance);
            bool lsTap=ls&&!pad16LsWas;
            bool steps=phone||page==1;
            bool dL=Actions.Held(steps?Cmd.LeftStep:Cmd.IndicateLeft);
            bool dR=Actions.Held(steps?Cmd.RightStep:foot?Cmd.Talk:Cmd.IndicateRight);
            bool dU=Actions.Held(steps?Cmd.UpStep:Cmd.Raise),dD=Actions.Held(steps?Cmd.DownStep:Cmd.PadInsult);
            if(answers278){
                if(dU)pad16DpadUWas=true;
                if(dD)pad16DpadDWas=true;
            }
            bool talk132Held=game!=null&&game.Talk132Pad;
            if(talk132Held)rs=dD=false;
            pad16Wheel=pad16Wheel&&!menuPage&&!phone;

            if(menu)Pad16Press(Cmd.Pause);
            if(view&&(!menuPage||page==1))Pad16Press(Cmd.Map);
            if(dU&&!pad16DpadUWas&&!menuPage&&!phone)Pad16Press(Cmd.Phone);      // in the phone, up only moves
            bool upTap=dU&&!pad16DpadUWas;
            pad16DpadUWas=dU;

            if(phone){
                if(game.Talk132OnPhone){
                    if(foot)Pad16WalkAxes(left);
                    else{pad16Gas=rt-lt;pad16Turn=left.x;}
                    pad16LookYaw=right.x;pad16LookPitch=right.y;left=default;
                }
                Pad16PhoneMove(dU||left.y>.55f?1:dD||left.y<-.55f?3:dR||left.x>.55f?2:dL||left.x<-.55f?4:0);
                if(southTap)Pad16Press(Cmd.Select);
                if(lb&&!pad16LbWas)Pad16Press(Cmd.Previous);
                if(rb&&!pad16RbWas)Pad16Press(Cmd.Next);
                if(northTap)Pad16Press(Cmd.Activities);
                if(westTap)Pad16Press(Cmd.Answer4);
                if(eastTap)Pad16Press(Cmd.Back);
                pad16DpadDWas=dD;pad16DpadLWas=dL;pad16DpadRWas=dR;
                pad16SouthWas=south;pad16EastWas=east;pad16WestWas=west;pad16NorthWas=north;
                pad16MenuWas=menuHeld;pad16ViewWas=viewHeld;pad16LbWas=lb;pad16RbWas=rb;pad16LsWas=ls;pad16RsWas=rs;
                return;
            }

            if(menuPage){
                if(page==1){
                    pad16MenuStick=left;
                    pad16MenuZoom=Mathf.Clamp(right.y+rt-lt,-1,1);
                    pad16MenuPin=southTap;
                    pad30Center=westTap;
                    // A tap starts a ride. Hold to travel instantly.
                    if(northTap)map126Pressed=Time.unscaledTime;
                    if(map126Pressed>=0){
                        map126Go=Time.unscaledTime-map126Pressed>=.65f;
                        pad30Ride=!north&&!map126Go;
                        if(!north||map126Go)map126Pressed=-1;
                    }
                    pad30Find=lsTap;
                    filter31=rs&&!pad16RsWas;
                    pad30Cycle=rb&&!pad16RbWas?1:lb&&!pad16LbWas?-1:0;
                    pad30Jump=new Vector2(dR&&!pad16DpadRWas?1:dL&&!pad16DpadLWas?-1:0,
                        dD&&!pad16DpadDWas?1:upTap?-1:0);
                }
                if(eastTap)Pad16Back();
                pad16SouthWas=south;pad16EastWas=east;pad16WestWas=west;pad16NorthWas=north;
                pad16MenuWas=menuHeld;pad16ViewWas=viewHeld;pad16LbWas=lb;pad16RbWas=rb;pad16LsWas=ls;pad16RsWas=rs;
                pad16DpadLWas=dL;pad16DpadRWas=dR;pad16DpadDWas=dD;
                return;
            }

            Pad20Shoulders(game,ref lb,ref rb,Actions.Held(Cmd.PadShiftDown),Actions.Held(Cmd.PadShiftUp),right);
            // On foot the radio shoulder is free. Keep the driving and map bindings.
            if(foot){
                bool weapon=Actions.Held(Cmd.PadKnife);
                if(weapon||game.wheelOpen70)pad16WheelPick=-1;
                lb=rb&&!weapon&&!game.wheelOpen70;
                if(weapon&&!inspect){
                    if(Actions.Tap(Cmd.PadKnife))Pad16Press(Cmd.Knife);
                    pad16HeldCommands.Add(Cmd.Knife);
                }
                wheelStick70=right;
                if(weapon||game.wheelOpen70){right=Vector2.zero;dL=dR=false;}
            }
            if(!lb)pad16WheelConsumed=false;
            if(lb&&!pad16LbWas)pad16WheelPick=-1;
            pad16Wheel=lb&&!inspect&&!pad16WheelConsumed;
            if(pad16Wheel&&!(pad16Game!=null&&pad16Game.Switch30Strip)){
                Pad16FillWheel(walking,riding,aboard);
                float ax=right.x,ay=right.y;
                float mag=Mathf.Sqrt(ax*ax+ay*ay);
                if(mag>.35f){
                    float ang=Mathf.Atan2(ax,ay);if(ang<0)ang+=Mathf.PI*2;
                    pad16WheelRing=mag>.82f&&pad16WheelNB>0?1:0;
                    int n=pad16WheelRing==0?pad16WheelNA:pad16WheelNB;
                    if(n>0)pad16WheelPick=Mathf.Clamp((int)(ang/(Mathf.PI*2)*n),0,n-1);
                }else pad16WheelPick=-1;      // the stick in the middle chooses nothing
                Cmd aim=Pad16WheelAimed();
                if(aim==Cmd.Taxi||aim==Cmd.Supper)pad16HeldCommands.Add(aim);
            }else if(!pad16Wheel&&pad16LbWas&&pad16WheelFire==Cmd.None){
                Cmd fire=pad16Game!=null&&pad16Game.Switch30Strip?Cmd.None:Pad16WheelAimed();
                if(fire!=Cmd.None&&fire!=Cmd.Taxi&&fire!=Cmd.Supper){pad16WheelFire=fire;pad16WheelPulse=true;pad16WheelUsed++;Pad16Press(fire);}
                else if(fire==Cmd.Taxi||fire==Cmd.Supper)pad16WheelUsed++;
            }
            pad16LbWas=lb;
            if(pad16WheelPulse&&pad16WheelFire!=Cmd.None)pad16HeldCommands.Add(pad16WheelFire);

            if(rb&&game!=null&&game.Radio15InCabin){
                pad16Radio=true;
                int push=right.x<-.55f?-1:right.x>.55f?1:0;
                if(push!=0&&push!=pad16RadioDir){pad16RadioLeft=push<0;pad16RadioRight=push>0;pad16RadioDir=push;}
                else if(Mathf.Abs(right.x)<.3f)pad16RadioDir=0;      // one station for each push
            }else pad16RadioDir=0;
            pad16RbWas=rb;
            if(pad16Wheel)right=Vector2.zero;      // aiming the wheel must not turn the camera

            if((riding||aboard)&&game.Scene94&&lsTap)Pad16Press(Cmd.Interact);
            if(inspect){
                pad16OrbitX=right.x;pad16OrbitY=right.y;
                pad16Zoom=rt-lt;
                if(westTap)Pad16Press(Cmd.Zoom);
                if(eastTap)Pad16Press(Cmd.Inspect);
                if(northTap)Pad16Press(Cmd.EnterExit);
            }else if(game.Organizer30Open){
                if(dL&&!pad16DpadLWas)Pad16Press(Cmd.SignalLeft);
                if(dR&&!pad16DpadRWas)Pad16Press(foot?Cmd.Interact:Cmd.SignalRight);
                if(lsTap)Pad16Press(foot?Cmd.SignalRight:Cmd.Interact);
                if(eastTap)Pad16Press(Cmd.LeaveRace);
                if(foot)Pad16WalkAxes(left);
                else {pad16Gas=rt-lt;pad16Turn=left.x;}
                pad16LookYaw=right.x;pad16LookPitch=right.y;
            }else if(walking&&!riding&&!aboard){
                Pad16WalkAxes(left);
                // A click keeps them running until the stick comes back or the next click. Held longer, it runs until let go.
                if(lsTap){pad16Sprint=!pad16Sprint;pad16SprintSince=Time.unscaledTime;}
                else if(!ls&&pad16LsWas&&Time.unscaledTime-pad16SprintSince>=.4f)pad16Sprint=false;
                if(!ls&&left.sqrMagnitude<.04f)pad16Sprint=false;
                if(ls||pad16Sprint){pad16HeldCommands.Add(Cmd.Run);pad16HeldCommands.Add(Cmd.RunAlt);pad16Jog=false;}      // running wins over the stick's jog
                if(westTap)pad16Punch=true;
                if(northTap)Pad16Press(Cmd.EnterExit);
                if(eastTap)Pad16Press(Cmd.Pause);
                if(dR&&!pad16DpadRWas)Pad16Press(Cmd.Interact);
                if(game.GameOwnsInput&&game.TalkOffered22&&!talk132Held&&Actions.Tap(Cmd.PadInsult))Pad16Press(Cmd.Insult);
                if(dR)pad16HeldCommands.Add(Cmd.Interact);      // the second choices are "hold E"
                if(rs)pad16HeldCommands.Add(Cmd.LookBack);
                if(southTap)Pad16Press(Cmd.JumpBrake);
                pad16LookYaw=right.x;pad16LookPitch=right.y;
            }else if(riding){
                pad16Gas=rt-lt;pad16Turn=left.x;
                if(game.Bike29Cycling){
                    if(rb)pad16HeldCommands.Add(Cmd.Run);
                    if(lsTap||dR&&!pad16DpadRWas)Pad16Press(Cmd.Interact);
                }
                if(south)pad16HeldCommands.Add(Cmd.JumpBrake);
                if(northTap)Pad16Press(Cmd.EnterExit);
                if(eastTap)Pad16Press(Cmd.Camera);
                if(rs)pad16HeldCommands.Add(Cmd.LookBack);
                pad16LookYaw=right.x;pad16LookPitch=right.y;
            }else if(aboard){
                if(northTap)Pad16Press(Cmd.EnterExit);
                if(eastTap)Pad16Press(Cmd.Camera);
                if(south)pad16HeldCommands.Add(Cmd.JumpBrake);
                if(!pad16Radio){pad16LookYaw=right.x;pad16LookPitch=right.y;}
            }else{
                pad16Gas=rt-lt;pad16Turn=left.x;
                if(south)pad16HeldCommands.Add(Cmd.JumpBrake);
                if(northTap)Pad16Press(Cmd.EnterExit);
                if(eastTap)Pad16Press(Cmd.Camera);
                if(westTap)Pad16Press(Cmd.Lights);
                if(lsTap)Pad16Press(Cmd.Interact);
                if(ls)pad16HeldCommands.Add(Cmd.Interact);
                if(rs)pad16HeldCommands.Add(Cmd.LookBack);
                if(dL&&!pad16DpadLWas)Pad16Press(Cmd.SignalLeft);
                if(dR&&!pad16DpadRWas)Pad16Press(Cmd.SignalRight);
                if(!pad16Radio){pad16LookYaw=right.x;pad16LookPitch=right.y;}
            }
            pad16DpadLWas=dL;pad16DpadRWas=dR;pad16DpadDWas=dD;
            pad16SouthWas=south;pad16EastWas=east;pad16WestWas=west;pad16NorthWas=north;
            pad16LsWas=ls;pad16RsWas=rs;pad16MenuWas=menuHeld;pad16ViewWas=viewHeld;
        }

        bool pad16WheelConsumed;
        internal void Pad16ConsumeWheel(){
            pad16WheelConsumed=pad16Game!=null&&pad16Game.ActionHeld70;
            pad16WheelPick=-1;
        }

        // A pad that has gone releases nothing: whatever it held is dropped, not fired.
        void Pad16LetGo(){
            if(pad16Game!=null){pad16Game.Switch30PadLost();pad16Game.WheelClose70();}
            wheelStick70=Vector2.zero;
            pad16WheelConsumed=false;
            pad16Wheel=false;pad16WheelPick=-1;pad16WheelRing=0;pad16WheelPulse=false;pad16WheelFire=Cmd.None;
            pad16LbWas=pad16RbWas=pad16LsWas=pad16RsWas=pad16Sprint=false;
            pad16SouthWas=pad16EastWas=pad16WestWas=pad16NorthWas=false;
            map126Pressed=-1;
            pad16MenuWas=pad16ViewWas=false;
            pad16DpadLWas=pad16DpadRWas=pad16DpadUWas=pad16DpadDWas=false;
            pad16PhoneDir=pad16RadioDir=0;pad16Radio=pad16RadioLeft=pad16RadioRight=false;
        }

        // B leaves a window or a page. In the on-screen keyboard it deletes a letter instead (Screens.cs).
        void Pad16Back(){
            if(Pad16.OverMenu){Shops15Host.Pad16CloseMenu();Homes16Host.Pad16CloseMenu();}
            else if(pad16Game!=null)pad16Game.I4Back();
        }

        internal Vector2 Switch30Stick=>Pad16Stick(Actions.Vector(pad16Southpaw?Cmd.Look:Cmd.Move));
        internal Cmd Pad16WheelAim(){Pad16Sample();return pad16Wheel?Pad16WheelAimed():Cmd.None;}
        Cmd Pad16WheelAimed(){
            if(pad16WheelPick<0)return Cmd.None;
            if(pad16WheelRing==0)return pad16WheelPick<pad16WheelNA?pad16WheelKeyA[pad16WheelPick]:Cmd.None;
            return pad16WheelPick<pad16WheelNB?pad16WheelKeyB[pad16WheelPick]:Cmd.None;
        }

        // The phone's arrows. Up and down repeat like a held key; left and right are one press each.
        void Pad16PhoneMove(int dir){
            bool step=dir!=0&&dir!=pad16PhoneDir;
            if(step)pad16PhoneWait=.4f;
            else if(dir==1||dir==3){
                pad16PhoneWait-=Time.unscaledDeltaTime;
                if(pad16PhoneWait<=0){step=true;pad16PhoneWait=.12f;}
            }
            pad16PhoneDir=dir;
            if(step)Pad16Press(dir==1?Cmd.Up:dir==2?Cmd.Next:dir==3?Cmd.Down:Cmd.Previous);
        }

        void Pad16WalkAxes(Vector2 left){
            float mag=left.magnitude;
            if(mag<.02f)return;
            var game=pad16Game;
            float heading=game!=null?game.Pad16Heading:0;
            Vector3 cam=Valley.CamForward;cam.y=0;
            float camHead=cam.sqrMagnitude>.01f?Mathf.Atan2(cam.x,cam.z):heading;      // as WorldData.Heading of (x,-z)
            float stickHead=camHead+Mathf.Atan2(left.x,left.y);
            float rel=Mathf.DeltaAngle(heading*Mathf.Rad2Deg,stickHead*Mathf.Rad2Deg)*Mathf.Deg2Rad;
            pad16Gas=Mathf.Cos(rel);
            pad16Turn=Mathf.Sin(rel);
            pad16Jog=mag>.42f;
        }

        internal Vector2 Pad16Stick(Vector2 v){
            float m=v.magnitude;
            if(m<=pad16Dead)return Vector2.zero;
            float t=Mathf.Clamp01((m-pad16Dead)/(1-pad16Dead));
            t=Mathf.Pow(t,pad16Curve);
            return v*(t/m);
        }
        static float Pad16Trigger(float v)=>v<.06f?0:Mathf.Clamp01((v-.06f)/.94f);

        void Pad16Press(Cmd command){
            pad16Tap.Add(command);
            pad16HeldCommands.Add(command);
        }
        internal bool PadTap(Key key)=>PadTap(Actions.Command(key));
        internal bool PadTap(Cmd cmd){Pad16Sample();return pad16Tap.Contains(cmd);}
        internal bool PadHeld(Cmd cmd){Pad16Sample();return pad16HeldCommands.Contains(cmd);}
        internal bool PadHeld(Key key){Pad16Sample();return pad16HeldCommands.Contains(Actions.Command(key));}

        internal float MixGas(float keys){
            Pad16Sample();
            if(Mathf.Abs(pad16Gas)>.02f)return Mathf.Clamp(keys+pad16Gas,-1,1);
            return keys;
        }
        internal float MixTurn(float keys){
            Pad16Sample();
            if(Mathf.Abs(pad16Turn)>.02f)return Mathf.Clamp(keys+pad16Turn,-1,1);
            return keys;
        }

        internal void ApplyLook(Homecoming game,float dt){
            Pad16Sample();
            if(game==null||dt<=0)return;
            if(Mathf.Abs(pad16LookYaw)<.01f&&Mathf.Abs(pad16LookPitch)<.01f)return;
            float yaw=pad16LookYaw*pad16LookX*dt;
            float up=pad16LookPitch*pad16LookY*dt*(pad16Invert?-1:1);
            game.Pad16Look(yaw,up);
        }
        internal void ApplyOrbit(Homecoming game,float dt){
            Pad16Sample();
            if(game==null)return;
            game.Pad16Orbit(pad16OrbitX*dt*1.8f,pad16OrbitY*dt*1.4f,pad16Zoom*dt*1.6f);
        }

        void Pad16FillWheel(bool walking,bool riding,bool aboard){
            pad16WheelNA=pad16WheelNB=0;
            // A question in a vehicle: the ring is just the answers. On foot the full wheel already has them.
            int answers=pad16Game!=null&&(aboard||!walking||riding)?pad16Game.Pad16Answers:0;
            if(answers>0){
                for(int i=0;i<answers;i++)Pad16WheelA(i==0?"Answer 1":i==1?"Answer 2":i==2?"Answer 3":"Answer 4",Cmd.Answer1+i);
                Pad16WheelA("Map",Cmd.Map);Pad16WheelA("Pause",Cmd.Pause);
                return;
            }
            if(aboard){
                if(pad16Game!=null&&pad16Game.Heist29CanPay)Pad16WheelA("Pay it $1",Cmd.Answer1);
                Pad16WheelA("View",Cmd.Camera);Pad16WheelA("Skip",Cmd.JumpBrake);Pad16WheelA("Phone",Cmd.Phone);Pad16WheelA("Map",Cmd.Map);
                Pad16WheelA("Pause",Cmd.Pause);Pad16WheelA("Journal",Cmd.Journal);Pad16WheelA("Mute",Cmd.Mute);Pad16WheelA("Stats",Cmd.Stats);
                return;
            }
            if(walking&&!riding){
                Pad16WheelA("Jump",Cmd.JumpBrake);Pad16WheelA("Inspect",Cmd.Inspect);Pad16WheelA("View",Cmd.Camera);Pad16WheelA("Journal",Cmd.Journal);
                Pad16WheelA("Switch",Cmd.Traveler);Pad16WheelA("Postcard",Cmd.Postcard);Pad16WheelA("Recover",Cmd.Recover);Pad16WheelA("Guided",Cmd.Guided);
                Pad16WheelB("Time",Cmd.TimeOfDay);Pad16WheelB("Weather",Cmd.Weather);Pad16WheelB("Mute",Cmd.Mute);Pad16WheelB("Stones",Cmd.Stones);
                Pad16WheelB("Quests",Cmd.Activities);Pad16WheelB("Crossing",Cmd.Crossing);Pad16WheelB("Stats",Cmd.Stats);Pad16WheelB("Drop",Cmd.ReverseDrop);
                Pad16WheelB("Answer 1",Cmd.Answer1);Pad16WheelB("Answer 2",Cmd.Answer2);Pad16WheelB("Answer 3",Cmd.Answer3);Pad16WheelB("Answer 4",Cmd.Answer4);
                if(Pad16.Skills)Pad16WheelB("Skills",Cmd.Skills);
                return;
            }
            if(pad16Game!=null&&pad16Game.Heist29CanPay)Pad16WheelA("Pay it $1",Cmd.Answer1);
            Pad16WheelA("Guided",Cmd.Guided);Pad16WheelA("Recover",Cmd.Recover);Pad16WheelA("Home",Cmd.Home);Pad16WheelA("Inspect",Cmd.Inspect);
            Pad16WheelA("Journal",Cmd.Journal);Pad16WheelA("Postcard",Cmd.Postcard);Pad16WheelA("Swap car",Cmd.SwapCar);Pad16WheelA("Paint",Cmd.Paint);
            Pad16WheelB("Time",Cmd.TimeOfDay);Pad16WheelB("Weather",Cmd.Weather);Pad16WheelB("Mute",Cmd.Mute);Pad16WheelB("Hazards",Cmd.Hazards);
            Pad16WheelB("Quests",Cmd.Activities);Pad16WheelB("Switch",Cmd.Traveler);Pad16WheelB("Taxi",Cmd.Taxi);Pad16WheelB("Supper",Cmd.Supper);
            Pad16WheelB("Side stats",Cmd.SideStats);Pad16WheelB("Race",Cmd.Race);Pad16WheelB("Leave race",Cmd.LeaveRace);Pad16WheelB("Stats",Cmd.Stats);
            Pad16WheelB("Push",Cmd.Run);
            if(Pad16.Skills)Pad16WheelB("Skills",Cmd.Skills);
        }
        void Pad16WheelA(string name,Cmd key){if(pad16WheelNA>=14)return;pad16WheelA[pad16WheelNA]=name;pad16WheelKeyA[pad16WheelNA]=key;pad16WheelNA++;}
        void Pad16WheelB(string name,Cmd key){if(pad16WheelNB>=14)return;pad16WheelB[pad16WheelNB]=name;pad16WheelKeyB[pad16WheelNB]=key;pad16WheelNB++;}

        // The pad that was being used has gone: pause, say so, and wait.
        void Pad16WatchLost(Homecoming game){
            if(pad16Device<0||!pad16UsingPad){pad16LostWait=0;return;}
            var device=InputSystem.GetDeviceById(pad16Device);
            if(device!=null&&device.added){pad16LostWait=0;return;}
            pad16LostWait+=Time.unscaledDeltaTime;
            if(pad16LostWait<=.15f)return;
            pad16Device=-1;pad16LostWait=0;pad16Lost=true;
            game.Pad16PauseLost();
            Valley.Toast("Controller disconnected",6);
            Pad16Silence();
        }

        void Pad16RumbleTick(Homecoming game){
            if(!pad16Rumble||Valley.Paused||!pad16Probe&&(Valley.Muted||!Application.isFocused)||pad16Lost||!pad16UsingPad){Pad16Silence();return;}
            var pad=pad16Probe?pad16Virtual:Gamepad.current;
            if(pad==null||!pad16Probe&&pad==pad16Virtual){Pad16Silence();return;}
            float dt=Time.unscaledDeltaTime;
            int impacts=game.Pad16Impacts;
            if(impacts!=pad16SeenImpacts){
                float dv=Mathf.Clamp01(game.Pad16LastDv/12f);
                Pad16Pulse(.25f+.7f*dv,.15f+.55f*dv,.18f+.22f*dv);
                pad16SeenImpacts=impacts;
            }
            int knocks=game.Pad16Knocks;
            if(knocks!=pad16SeenKnocks){Pad16Pulse(.35f,.55f,.16f);pad16SeenKnocks=knocks;}
            float fall=game.Pad16Land;
            if(fall>1.2f&&game.Pad16Walking)Pad16Pulse(.2f+Mathf.Clamp01(fall/6f)*.5f,.1f,.12f);
            var ground=Valley.OnSurface;
            if(game.Pad16Walking&&Valley.Speed>.4f&&(ground==Valley.Ground.Grass||ground==Valley.Ground.Dirt||ground==Valley.Ground.Forest||ground==Valley.Ground.Sand))
                Pad16Pulse(.08f,.04f,.05f);
            if(!game.Pad16Walking){
                for(int i=0;i<4;i++){
                    var s=Valley.WheelSurface[i];
                    if(Valley.WheelGrounded[i]&&(s==Valley.Ground.Grass||s==Valley.Ground.Dirt||s==Valley.Ground.Sand))
                        Pad16Pulse(.1f,.05f,.06f);
                }
            }
            float buzz=game.Burnout20Buzz;
            if(buzz>0)Pad16Pulse(.12f+.33f*buzz,.3f*buzz,.06f);
            bool atStop=game.Pad16NearStop;
            if(atStop&&!pad16AtStop){Pad16Pulse(.12f,.08f,.12f);pad16StopPulses++;}      // once on arriving
            pad16AtStop=atStop;
            if(game.Pad16SirenNear)Pad16Pulse(.06f,.18f,.1f);
            if(pad16RumbleLeft>0){
                pad16RumbleLeft-=dt;
                Pad16Sense.Rumble(pad,pad16RumbleLow,pad16RumbleHigh);
            }else Pad16Silence();
        }
        void Pad16Pulse(float low,float high,float seconds){
            pad16RumbleLow=Mathf.Max(pad16RumbleLow*Mathf.Clamp01(pad16RumbleLeft*4),low);
            pad16RumbleHigh=Mathf.Max(pad16RumbleHigh*Mathf.Clamp01(pad16RumbleLeft*4),high);
            pad16RumbleLeft=Mathf.Max(pad16RumbleLeft,seconds);
        }
        internal void Pad16Silence(){
            pad16RumbleLeft=0;pad16RumbleLow=pad16RumbleHigh=0;
            var pad=Gamepad.current;
            if(pad!=null)try{Pad16Sense.Rumble(pad,0,0);}catch(Exception){}
        }

        void Pad16Draw(){
            var screen=Hud.Layer("pad");
            if(pad16Wheel&&!(pad16Game!=null&&pad16Game.Switch30Strip))screen.Element<Pad16Wheel>(0,0,Hud.W,Hud.H).Pad16Set(pad16WheelA,pad16WheelNA,pad16WheelB,pad16WheelNB,pad16WheelPick,pad16WheelRing);
            if(!pad16Lost)return;
            screen.Block(0,0,Hud.W,Hud.H,0,new Color(.02f,.04f,.06f,.72f));
            screen.Word("Controller disconnected",0,Hud.H*.5f-40,Hud.W,40,28,new Color(1,.745f,.234f),"heavy",TextAnchor.MiddleCenter);
            screen.Word("Plug it back in, or use the keyboard.",0,Hud.H*.5f+8,Hud.W,28,16,new Color(1,.956f,.838f),null,TextAnchor.MiddleCenter);
        }

        void Pad16Load(){
            if(Valley.Testing&&!pad16Probe)return;
            if(!PlayerPrefs.HasKey(Pad16.SaveKey))return;
            try{
                var s=JsonUtility.FromJson<Pad16Saved>(PlayerPrefs.GetString(Pad16.SaveKey));
                if(s==null)return;
                pad16Dead=Mathf.Clamp(s.dead,.05f,.4f);pad16Curve=Mathf.Clamp(s.curve,.7f,2.2f);
                pad16LookX=Mathf.Clamp(s.lookX,.6f,5f);pad16LookY=Mathf.Clamp(s.lookY,.6f,5f);
                mouse132Speed=s.mouse132Speed>0?Mathf.Clamp(s.mouse132Speed,.25f,3):1;
                mouse132Invert=s.mouse132Invert;
                pad16Invert=s.invert;pad16Rumble=s.rumble;pad16Southpaw=s.southpaw;pad20ShiftForMe=s.shiftForMe;hold81=s.hold81;
            }catch(Exception){}
        }
        internal void Pad16Save(){
            if(Valley.Testing)return;
            try{
                PlayerPrefs.SetString(Pad16.SaveKey,JsonUtility.ToJson(new Pad16Saved{
                    dead=pad16Dead,curve=pad16Curve,lookX=pad16LookX,lookY=pad16LookY,
                    mouse132Speed=mouse132Speed,mouse132Invert=mouse132Invert,
                    invert=pad16Invert,rumble=pad16Rumble,southpaw=pad16Southpaw,shiftForMe=pad20ShiftForMe,hold81=hold81}));
                PlayerPrefs.Save();
            }catch(Exception){}
        }

        [Serializable] class Pad16Saved
        {
            public float mouse132Speed=1;
            public bool mouse132Invert;
            public bool hold81;
            public bool shiftForMe;             // manual cars shift themselves
            public float dead=.18f,curve=1.35f,lookX=2.4f,lookY=1.8f;
            public bool invert,rumble=true,southpaw;
        }
    }

    public sealed partial class Homecoming
    {
        internal bool Pad16Walking=>walking;
        internal bool Pad16Riding=>TriumphRiding||Bike29Riding;
        internal bool Bike29Cycling=>Bike29Riding;
        internal bool Pad16Aboard=>aboard14||Coop16Riding;
        internal bool Pad16Phone=>up14;
        internal bool Pad16Inspect=>inspecting;
        internal float Pad16Heading=>heading;
        internal float Pad16Body=>bodyAngle;
        internal Vector2 Pad16Parked=>parked;
        internal int Pad16Queued=>town!=null?town.Queued:99;
        internal bool Pad16Resident(Vector2 map)=>town!=null&&town.Tile(map)!=null;
        internal bool Pad16Clear(Vector2 map)=>town!=null&&!town.Blocked(map,.35f)&&!town.InBuilding(map);
        internal bool Pad16Mute=>mute;
        internal int Pad16Weather=>weather;
        internal bool Pad16Stats=>showStats;
        internal int Pad16Traveler=>traveler;
        internal bool Pad16Cruise=>cruise;
        internal int Pad16LampTurn=>lampTurn;
        internal bool Pad16Hazards=>lampHazards;
        internal int Pad16LampMode=>lampMode;
        internal Vector2 Pad16Bike=>triumphPlaced?new Vector2(triumphBike.Place.X,-triumphBike.Place.Z):player;
        internal bool Pad16BikeReady=>triumphPlaced;
        internal float Pad16Pitch=>pitch;
        // Teleport puts the player into the car, and the car where the player is. On foot, leave the car where it stood,
        // or the walker would start inside it and could not move.
        internal void Pad16JumpTo(Vector2 map,float bearing){
            bool foot=walking;var car=parked;var facing=parkedHeading;var deck=parkFloor;
            Teleport(map,bearing);
            if(foot){walking=true;speed=0;parked=car;parkedHeading=facing;parkFloor=deck;}
        }
        internal string Pad16Toast=>toast;
        internal float Pad16Hour=>hourBlend<1?Mathf.Repeat(hourFrom+hourSpan,24):dayHour;
        internal bool Pad16RideWaiting=>ride14.state==Ride14.Waiting&&rideCar14!=null;
        internal string Pad16RideNow=>ride14.state+" screen "+Showing14+" offer "+offer14+" said '"+callLine14+"'";
        internal int Pad16BikeHits=>triumphHits;
        // Walk up to the waiting car without a teleport, which would send it away.
        internal void Pad16ToRide(){
            if(rideCar14==null)return;
            player=lastPose=rideCar14.lane+Right14(rideCar14.forward)*(body14.width*.5f+.45f);floor=rideCar14.deck;
        }
        internal int Pad16Jumps=>m10Jumps;
        internal float Pad16HornWait=>rag10HornWait;
        internal int Pad16Paint=>enamel;
        internal int PadModel78=>OwnModel78;
        internal int PadNext78=>ModelAt78((OwnRow78+1)%OwnCount78);
        internal bool Pad16Chase=>chase14;
        internal bool Pad16Skipping=>skipping14;
        internal float Pad16Gaze=>gaze;
        internal bool Pad16Clean=>cleanFrame;
        internal bool Pad16LookingBack=>lookingBack;
        internal int Pad16SkipPhase=>(int)stone.phase;
        internal bool Pad16AtCrossing=>data!=null&&data.controls!=null&&data.controls.Button(player)!=null;
        internal bool Pad16NearTalk=>missions13Near>=0;
        internal int Pad16Impacts=>crash8Impacts;
        internal float Pad16LastDv=>crash8LastDv;
        internal int Pad16Knocks=>m10Knocks;
        internal float Pad16Land=>m10LastLandFall;
        internal bool Pad16NearStop{
            get{
                if(data==null||data.stops==null)return false;
                for(int i=0;i<data.stops.Length;i++)if((player-data.stops[i].position).sqrMagnitude<18*18)return true;
                return false;
            }
        }
        internal bool Pad16SirenNear=>street13Stars>0&&street13Searching;
        internal void Pad16Look(float yaw,float up){
            if(inspecting||wheelOpen70||InTalk36)return;
            yaw*=Arms29LookScale;up*=Arms29LookScale;
            if((!walking||Pad16Riding)&&(yaw!=0||up!=0))look32=1.2f;
            if(walking&&!Pad16Riding)heading+=yaw;else gaze+=yaw;
            Tilt70(up);
        }
        // From the eyes and over the gun a larger pitch looks up; behind the back it lifts the camera, which looks down.
        // One place turns "up" into either, so the stick and the mouse mean the same in every view.
        bool tiltUp70;
        bool TiltUp70=>walking?onFootView||Gun132Sight:hood;
        void TiltView70(){
            if(!Gun132Sight&&pitch>4)pitch=4;
            if(TiltUp70==tiltUp70)return;
            tiltUp70=!tiltUp70;pitch=-pitch;
        }
        // Keep the same stick and mouse sensitivity when tracking an aircraft.
        void Tilt70(float up)=>pitch=Mathf.Clamp(pitch+(TiltUp70?up:-up),hood?-.86f:-4f,
            Gun132Sight?(Guns27PitchMost-Guns27LevelDeg)/Guns27PitchDeg:4);
        internal void Pad16Orbit(float yaw,float tiltAdd,float zoom){
            if(!inspecting)return;
            orbit+=yaw;tilt=Mathf.Clamp(tilt+tiltAdd,-.12f,.98f);detail=Mathf.Clamp01(detail+zoom);
        }
        internal void Pad16PauseLost(){if(page==0)page=3;}
        // How many numbered answers the screen is asking for.
        internal int Pad16Answers{
            get{
                if(missions13Offer>=0||missions13!=null&&missions13.State==Activities.State.Stopped)return 2;
                if(missions13!=null&&missions13.Question!=null)return Mathf.Min(4,missions13.Question.Options.Length);
                var events=Events16Host.Live;
                return events!=null&&events.Events16Asking?events.Events16AskCount:0;
            }
        }
        internal Vector2 Pad16Player=>player;
        internal float Pad16Speed=>speed;
        internal int Pad16Page{get=>page;set=>page=value;}
        internal bool Pad16Hood{get=>hood;set=>hood=value;}
        internal bool Pad16OnFootView=>onFootView;
        internal bool Pad16Typing{get=>typing;set=>typing=value;}
        internal string Pad16Query=>query;
        internal void Pad16Pan(Vector2 delta){mapCenter-=delta;mapCenter.x=Mathf.Clamp(mapCenter.x,-10600,21200);mapCenter.y=Mathf.Clamp(mapCenter.y,-9200,13600);}
        internal void Pad16ZoomBy(float wheel)=>zoom=Mathf.Clamp(zoom*Mathf.Pow(1.11f,-wheel),.019f,1.25f);
        internal bool Pad16PhoneUp=>up14;
        internal int Pad16PhoneDepth=>depth14;
    }
}
