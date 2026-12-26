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
// Space        wheel Jump                      A handbrake / rear brake         hold A skip               —
// Shift        hold A run                      wheel Push on the bike           —                         —
// C            wheel View                      B view                           B view                    —
// E            D-pad right                     hold left stick click horn       —                         shop close uses E
// F            Y                               Y get out                        Y                         —
// G            wheel Guided                    wheel Guided                     —                         —
// H            —                               wheel Home                       —                         —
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
// Left bumper holds the action wheel. Right stick chooses. Release uses it.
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
        public static bool Press(string label,Rect rect)=>On&&Host.pad16Focus.Press(label,rect);
        public static bool Field(string label,Rect rect)=>On&&Host.pad16Focus.Field(label,rect);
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
        public static void Map(Homecoming game){if(On)Host.pad16Focus.Map(game);}
        // The self-test plays with a virtual pad inside test mode, so that nobody's save game is touched.
        public static bool Testing=>On&&Host.pad16Probe;
        public static void Note(string label,Rect rect){if(On)Host.pad16Focus.Note(label,rect);}
    }

    [DefaultExecutionOrder(-200)]
    public sealed partial class Pad16Host:MonoBehaviour
    {
        internal bool pad16Live,pad16Probe,pad16UsingPad,pad16Punch,pad16Jog,pad16Radio,pad16RadioLeft,pad16RadioRight;
        internal bool pad16Wheel,pad16Lost,pad16Settings,pad16InSettings;
        internal Pad16Focus pad16Focus;
        internal Gamepad pad16Virtual;
        internal float pad16Dead=.18f,pad16Curve=1.35f,pad16LookX=2.4f,pad16LookY=1.8f;
        internal bool pad16Invert,pad16Rumble=true,pad16Southpaw;
        float pad16Gas,pad16Turn,pad16LookYaw,pad16LookPitch,pad16OrbitX,pad16OrbitY,pad16Zoom;
        float pad16RumbleLow,pad16RumbleHigh,pad16RumbleLeft,pad16SaveWait,pad16LostWait;
        int pad16Frame=-1,pad16Device=-1,pad16SeenImpacts,pad16SeenKnocks,pad16WheelPick,pad16WheelRing;
        bool pad16Logged,pad16SouthWas,pad16EastWas,pad16WestWas,pad16NorthWas;
        bool pad16ViewWas,pad16MenuWas,pad16LsWas,pad16RsWas,pad16LbWas,pad16RbWas;
        bool pad16DpadLWas,pad16DpadRWas,pad16DpadUWas,pad16DpadDWas;
        int pad16PhoneDir,pad16RadioDir,pad16ReadId=-1;
        float pad16PhoneWait;
        readonly bool[] pad16Tap=new bool[256];
        readonly bool[] pad16Hold=new bool[256];
        readonly string[] pad16WheelA=new string[14];
        readonly string[] pad16WheelB=new string[14];
        readonly Key[] pad16WheelKeyA=new Key[14];
        readonly Key[] pad16WheelKeyB=new Key[14];
        internal int pad16WheelUsed;
        int pad16WheelNA,pad16WheelNB;
        Key pad16WheelFire;
        bool pad16WheelPulse,pad16AtStop;
        internal int pad16StopPulses,pad16LayoutFrame,pad16PadKeysFrame;
        internal Vector2? pad16FakeClick;
        internal Rect pad16ControlsRect,pad16BackRect;
        Homecoming pad16Game;
        GUIStyle pad16Style;
        Texture2D pad16Dot;
        Font pad17Normal,pad17Bold;
        int pad17KeysKind=-1;
        string[] pad17PadKeys;
        static readonly string[] Pad17PadDoes={"Walk   /   gas and brake","Run   /   handbrake","Get in or out","Look around","Talk, shop, home   /   horn","Map   /   phone",
            "Punch or lights   /   back or view","Action wheel: journal, postcard, recover, time","Radio while driving"};

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Pad16Boot(){
            if(Pad16.Host!=null)return;
            bool probe=Valley.Has("-pad16Probe");
            if(!probe&&Valley.Off("pad"))return;
            var go=new GameObject("pad");
            DontDestroyOnLoad(go);
            Pad16.Host=go.AddComponent<Pad16Host>();
            Pad16.Host.pad16Probe=probe;
        }

        void Awake(){
            pad16Focus=new Pad16Focus(this);
            pad16Dot=Pad16Hints.Dot();
            pad17Normal=Resources.Load<Font>("barlow600");
            pad17Bold=Resources.Load<Font>("barlow800");
            Pad16Load();
        }

        void Update(){
            try{Pad16Tick();}
            catch(Exception e){Pad16Fail(e);}
        }

        void OnGUI(){
            if(!pad16Live||Event.current==null)return;
            GUI.depth=-100;      // set on every event: it draws over the game's screens and hears the mouse before them
            if(Event.current.type==EventType.Layout)pad16LayoutFrame=Time.frameCount;
            try{Pad16Draw();}
            catch(Exception e){Pad16Fail(e);}
        }

        void OnApplicationFocus(bool focus){if(!focus&&!pad16Probe)Pad16Silence();}
        void OnApplicationPause(bool pause){if(pause)Pad16Silence();}
        void OnApplicationQuit(){Pad16Silence();Pad16Save();}
        void OnDestroy(){
            Pad16Silence();
            Pad16Save();
            if(pad16Virtual!=null){InputSystem.RemoveDevice(pad16Virtual);pad16Virtual=null;}
            if(pad16Dot!=null)Destroy(pad16Dot);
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
            Array.Clear(pad16Tap,0,pad16Tap.Length);
            Array.Clear(pad16Hold,0,pad16Hold.Length);
            pad16Punch=false;pad16Jog=false;pad16Radio=false;pad16RadioLeft=pad16RadioRight=false;
            pad16Gas=pad16Turn=0;pad16LookYaw=pad16LookPitch=0;pad16OrbitX=pad16OrbitY=pad16Zoom=0;
            if(!pad16Live)return;
            if(Valley.Testing&&!pad16Probe)return;
            Pad16ReadDevices();
        }

        void Pad16Tick(){
            var game=Homecoming.Game;
            if(game==null){pad16Game=null;return;}
            if(pad16Game!=game){pad16Game=game;Pad16Bind(game);}
            if(!pad16Live){
                if(Valley.Off("pad")&&!pad16Probe)return;
                pad16Live=true;
            }
            if(!pad16Logged){
                pad16Logged=true;
                Debug.Log("AMHERST pad ready: gamepad, last device wins, -nopad turns it off");
            }
            Pad16Sample();
            pad16Focus.Tick(game,Time.unscaledDeltaTime);
            if(pad16Settings&&Valley.Page!=3){pad16Settings=false;Pad16Save();}      // the panel goes with the pause card
            Pad16WatchLost(game);
            Pad16RumbleTick(game);
            pad16SaveWait-=Time.unscaledDeltaTime;
            if(pad16SaveWait<=0){pad16SaveWait=12;Pad16Save();}
            if(pad16WheelPulse){pad16WheelPulse=false;pad16WheelFire=Key.None;}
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
            Vector2 left=Pad16Stick(pad16Southpaw?pad.rightStick.ReadValue():pad.leftStick.ReadValue());
            Vector2 right=Pad16Stick(pad16Southpaw?pad.leftStick.ReadValue():pad.rightStick.ReadValue());
            float lt=Pad16Trigger(pad.leftTrigger.ReadValue());
            float rt=Pad16Trigger(pad.rightTrigger.ReadValue());
            bool south=pad.buttonSouth.isPressed,east=pad.buttonEast.isPressed,west=pad.buttonWest.isPressed,north=pad.buttonNorth.isPressed;
            bool southTap=south&&!pad16SouthWas,eastTap=east&&!pad16EastWas;
            bool westTap=west&&!pad16WestWas,northTap=north&&!pad16NorthWas;
            bool menuHeld=pad.startButton.isPressed,viewHeld=pad.selectButton.isPressed;
            bool menu=menuHeld&&!pad16MenuWas,view=viewHeld&&!pad16ViewWas;
            bool lb=pad.leftShoulder.isPressed,rb=pad.rightShoulder.isPressed;
            bool ls=pad.leftStickButton.isPressed,rs=pad.rightStickButton.isPressed;
            bool lsTap=ls&&!pad16LsWas,rsTap=rs&&!pad16RsWas;
            Vector2 dpad=pad.dpad.ReadValue();
            bool dL=dpad.x<-.5f,dR=dpad.x>.5f,dU=dpad.y>.5f,dD=dpad.y<-.5f;
            var game=pad16Game;
            bool walking=game!=null&&game.Pad16Walking;
            bool riding=game!=null&&game.Pad16Riding;
            bool aboard=game!=null&&game.Pad16Aboard;
            bool phone=game!=null&&game.Pad16Phone;
            bool inspect=game!=null&&game.Pad16Inspect;
            int page=Valley.Page;
            bool menuPage=page!=0||pad16Settings||pad16Focus.pad16Keyboard||Pad16.OverMenu;
            pad16Focus.Pad16Pad(left,right,southTap,eastTap&&menuPage,westTap,lt,rt,menuPage,page);      // Menu is Escape, which the game handles
            pad16Wheel=pad16Wheel&&!menuPage&&!phone;

            if(menu)Pad16Mark(Key.Escape,true);
            if(view&&(!menuPage||page==1))Pad16Mark(Key.M,true);
            if(dU&&!pad16DpadUWas&&!menuPage&&!phone)Pad16Mark(Key.O,true);      // in the phone, up only moves
            pad16DpadUWas=dU;

            if(phone){
                Pad16PhoneMove(dU||left.y>.55f?1:dD||left.y<-.55f?3:dR||left.x>.55f?2:dL||left.x<-.55f?4:0);
                if(southTap)Pad16Mark(Key.Enter,true);
                if(eastTap)Pad16Mark(Key.Backspace,true);
                pad16DpadDWas=dD;pad16DpadLWas=dL;pad16DpadRWas=dR;
                pad16SouthWas=south;pad16EastWas=east;pad16WestWas=west;pad16NorthWas=north;
                pad16MenuWas=menuHeld;pad16ViewWas=viewHeld;pad16LbWas=lb;pad16RbWas=rb;pad16LsWas=ls;pad16RsWas=rs;
                return;
            }

            if(menuPage){
                pad16SouthWas=south;pad16EastWas=east;pad16WestWas=west;pad16NorthWas=north;
                pad16MenuWas=menuHeld;pad16ViewWas=viewHeld;pad16LbWas=lb;pad16RbWas=rb;pad16LsWas=ls;pad16RsWas=rs;
                pad16DpadLWas=dL;pad16DpadRWas=dR;pad16DpadDWas=dD;
                return;
            }

            if(lb&&!pad16LbWas)pad16WheelPick=-1;
            pad16Wheel=lb&&!inspect;
            if(pad16Wheel){
                Pad16FillWheel(walking,riding,aboard);
                float ax=right.x,ay=right.y;
                float mag=Mathf.Sqrt(ax*ax+ay*ay);
                if(mag>.35f){
                    float ang=Mathf.Atan2(ax,ay);if(ang<0)ang+=Mathf.PI*2;
                    pad16WheelRing=mag>.82f&&pad16WheelNB>0?1:0;
                    int n=pad16WheelRing==0?pad16WheelNA:pad16WheelNB;
                    if(n>0)pad16WheelPick=Mathf.Clamp((int)(ang/(Mathf.PI*2)*n),0,n-1);
                }else pad16WheelPick=-1;      // the stick in the middle chooses nothing
                Key aim=Pad16WheelAimed();
                if(aim==Key.Digit5||aim==Key.Digit6)Pad16HoldKey(aim);
            }else if(pad16LbWas&&pad16WheelFire==Key.None){
                Key fire=Pad16WheelAimed();
                if(fire!=Key.None&&fire!=Key.Digit5&&fire!=Key.Digit6){pad16WheelFire=fire;pad16WheelPulse=true;pad16WheelUsed++;Pad16Mark(fire,true);Pad16HoldKey(fire);}
                else if(fire==Key.Digit5||fire==Key.Digit6)pad16WheelUsed++;
            }
            pad16LbWas=lb;
            if(pad16WheelPulse&&pad16WheelFire!=Key.None)Pad16HoldKey(pad16WheelFire);

            if(rb&&!walking){
                pad16Radio=true;
                int push=right.x<-.55f?-1:right.x>.55f?1:0;
                if(push!=0&&push!=pad16RadioDir){pad16RadioLeft=push<0;pad16RadioRight=push>0;pad16RadioDir=push;}
                else if(Mathf.Abs(right.x)<.3f)pad16RadioDir=0;      // one station for each push
            }else pad16RadioDir=0;
            pad16RbWas=rb;
            if(pad16Wheel)right=Vector2.zero;      // aiming the wheel must not turn the camera

            if(inspect){
                pad16OrbitX=right.x;pad16OrbitY=right.y;
                pad16Zoom=rt-lt;
                if(westTap)Pad16Mark(Key.Z,true);
                if(eastTap)Pad16Mark(Key.Tab,true);
                if(northTap)Pad16Mark(Key.F,true);
            }else if(walking&&!riding&&!aboard){
                Pad16WalkAxes(left);
                if(south){Pad16HoldKey(Key.LeftShift);Pad16HoldKey(Key.RightShift);pad16Jog=false;}      // running wins over the stick's jog
                if(westTap)pad16Punch=true;
                if(northTap)Pad16Mark(Key.F,true);
                if(eastTap)Pad16Mark(Key.Escape,true);
                if(dR&&!pad16DpadRWas)Pad16Mark(Key.E,true);
                if(dR)Pad16HoldKey(Key.E);      // the second choices are "hold E"
                if(rs)Pad16HoldKey(Key.Q);
                if(lsTap)Pad16Mark(Key.Space,true);
                pad16LookYaw=right.x;pad16LookPitch=right.y;
            }else if(riding){
                pad16Gas=rt-lt;pad16Turn=left.x;
                if(south)Pad16HoldKey(Key.Space);
                if(northTap)Pad16Mark(Key.F,true);
                if(eastTap)Pad16Mark(Key.C,true);
                if(rs)Pad16HoldKey(Key.Q);
                pad16LookYaw=right.x;pad16LookPitch=right.y;
            }else if(aboard){
                if(northTap)Pad16Mark(Key.F,true);
                if(eastTap)Pad16Mark(Key.C,true);
                if(south)Pad16HoldKey(Key.Space);
                pad16LookYaw=right.x;pad16LookPitch=right.y;
            }else{
                pad16Gas=rt-lt;pad16Turn=left.x;
                if(south)Pad16HoldKey(Key.Space);
                if(northTap)Pad16Mark(Key.F,true);
                if(eastTap)Pad16Mark(Key.C,true);
                if(westTap)Pad16Mark(Key.L,true);
                if(lsTap)Pad16Mark(Key.E,true);
                if(ls)Pad16HoldKey(Key.E);
                if(rs)Pad16HoldKey(Key.Q);
                if(dL&&!pad16DpadLWas)Pad16Mark(Key.Comma,true);
                if(dR&&!pad16DpadRWas)Pad16Mark(Key.Period,true);
                if(!pad16Radio){pad16LookYaw=right.x;pad16LookPitch=right.y;}
            }
            pad16DpadLWas=dL;pad16DpadRWas=dR;pad16DpadDWas=dD;
            pad16SouthWas=south;pad16EastWas=east;pad16WestWas=west;pad16NorthWas=north;
            pad16LsWas=ls;pad16RsWas=rs;pad16MenuWas=menuHeld;pad16ViewWas=viewHeld;
        }

        // A pad that has gone releases nothing: whatever it held is dropped, not fired.
        void Pad16LetGo(){
            pad16Wheel=false;pad16WheelPick=-1;pad16WheelRing=0;pad16WheelPulse=false;pad16WheelFire=Key.None;
            pad16LbWas=pad16RbWas=pad16LsWas=pad16RsWas=false;
            pad16SouthWas=pad16EastWas=pad16WestWas=pad16NorthWas=false;
            pad16MenuWas=pad16ViewWas=false;
            pad16DpadLWas=pad16DpadRWas=pad16DpadUWas=pad16DpadDWas=false;
            pad16PhoneDir=pad16RadioDir=0;pad16Radio=pad16RadioLeft=pad16RadioRight=false;
            pad16Focus.Pad16LetGo();
        }

        // The key the open wheel points at now; none while it is closed. For a question that must be answered afresh.
        internal Key Pad16WheelAim(){Pad16Sample();return pad16Wheel?Pad16WheelAimed():Key.None;}
        Key Pad16WheelAimed(){
            if(pad16WheelPick<0)return Key.None;
            if(pad16WheelRing==0)return pad16WheelPick<pad16WheelNA?pad16WheelKeyA[pad16WheelPick]:Key.None;
            return pad16WheelPick<pad16WheelNB?pad16WheelKeyB[pad16WheelPick]:Key.None;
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
            if(step)Pad16Mark(dir==1?Key.UpArrow:dir==2?Key.RightArrow:dir==3?Key.DownArrow:Key.LeftArrow,true);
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

        Vector2 Pad16Stick(Vector2 v){
            float m=v.magnitude;
            if(m<=pad16Dead)return Vector2.zero;
            float t=Mathf.Clamp01((m-pad16Dead)/(1-pad16Dead));
            t=Mathf.Pow(t,pad16Curve);
            return v*(t/m);
        }
        static float Pad16Trigger(float v)=>v<.06f?0:Mathf.Clamp01((v-.06f)/.94f);

        void Pad16Mark(Key key,bool tap){
            int i=(int)key;if(i<0||i>=pad16Tap.Length)return;
            if(tap)pad16Tap[i]=true;
            pad16Hold[i]=true;
        }
        void Pad16HoldKey(Key key){
            int i=(int)key;if(i<0||i>=pad16Hold.Length)return;
            pad16Hold[i]=true;
        }
        internal bool PadTap(Key key){Pad16Sample();int i=(int)key;return i>=0&&i<pad16Tap.Length&&pad16Tap[i];}
        internal bool PadHeld(Key key){Pad16Sample();int i=(int)key;return i>=0&&i<pad16Hold.Length&&pad16Hold[i];}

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
            float pitch=pad16LookPitch*pad16LookY*dt*(pad16Invert?1:-1);
            game.Pad16Look(yaw,pitch);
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
                for(int i=0;i<answers;i++)Pad16WheelA("Answer "+(i+1),Key.Digit1+i);
                Pad16WheelA("Map",Key.M);Pad16WheelA("Pause",Key.Escape);
                return;
            }
            if(aboard){
                Pad16WheelA("View",Key.C);Pad16WheelA("Skip",Key.Space);Pad16WheelA("Phone",Key.O);Pad16WheelA("Map",Key.M);
                Pad16WheelA("Pause",Key.Escape);Pad16WheelA("Journal",Key.J);Pad16WheelA("Mute",Key.V);Pad16WheelA("Stats",Key.F3);
                return;
            }
            if(walking&&!riding){
                Pad16WheelA("Jump",Key.Space);Pad16WheelA("Inspect",Key.Tab);Pad16WheelA("View",Key.C);Pad16WheelA("Journal",Key.J);
                Pad16WheelA("Traveler",Key.N);Pad16WheelA("Postcard",Key.P);Pad16WheelA("Recover",Key.R);Pad16WheelA("Guided",Key.G);
                Pad16WheelB("Time",Key.T);Pad16WheelB("Weather",Key.Y);Pad16WheelB("Mute",Key.V);Pad16WheelB("Stones",Key.U);
                Pad16WheelB("Activities",Key.I);Pad16WheelB("Crossing",Key.X);Pad16WheelB("Stats",Key.F3);Pad16WheelB("Drop",Key.S);
                Pad16WheelB("Answer 1",Key.Digit1);Pad16WheelB("Answer 2",Key.Digit2);Pad16WheelB("Answer 3",Key.Digit3);Pad16WheelB("Answer 4",Key.Digit4);
                if(Pad16.Skills)Pad16WheelB("Skills",Key.Digit0);
                return;
            }
            Pad16WheelA("Guided",Key.G);Pad16WheelA("Recover",Key.R);Pad16WheelA("Home",Key.H);Pad16WheelA("Inspect",Key.Tab);
            Pad16WheelA("Journal",Key.J);Pad16WheelA("Postcard",Key.P);Pad16WheelA("Swap car",Key.B);Pad16WheelA("Paint",Key.K);
            Pad16WheelB("Time",Key.T);Pad16WheelB("Weather",Key.Y);Pad16WheelB("Mute",Key.V);Pad16WheelB("Hazards",Key.Slash);
            Pad16WheelB("Activities",Key.I);Pad16WheelB("Traveler",Key.N);Pad16WheelB("Taxi",Key.Digit5);Pad16WheelB("Supper",Key.Digit6);
            Pad16WheelB("Side stats",Key.Digit7);Pad16WheelB("Race",Key.Digit8);Pad16WheelB("Leave race",Key.Digit9);Pad16WheelB("Stats",Key.F3);
            Pad16WheelB("Push",Key.LeftShift);
            if(Pad16.Skills)Pad16WheelB("Skills",Key.Digit0);
        }
        void Pad16WheelA(string name,Key key){if(pad16WheelNA>=14)return;pad16WheelA[pad16WheelNA]=name;pad16WheelKeyA[pad16WheelNA]=key;pad16WheelNA++;}
        void Pad16WheelB(string name,Key key){if(pad16WheelNB>=14)return;pad16WheelB[pad16WheelNB]=name;pad16WheelKeyB[pad16WheelNB]=key;pad16WheelNB++;}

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
            bool atStop=game.Pad16NearStop;
            if(atStop&&!pad16AtStop){Pad16Pulse(.12f,.08f,.12f);pad16StopPulses++;}      // once on arriving
            pad16AtStop=atStop;
            if(game.Pad16SirenNear)Pad16Pulse(.06f,.18f,.1f);
            if(pad16RumbleLeft>0){
                pad16RumbleLeft-=dt;
                pad.SetMotorSpeeds(pad16RumbleLow,pad16RumbleHigh);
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
            if(pad!=null)try{pad.SetMotorSpeeds(0,0);}catch(Exception){}
        }

        void Pad16Draw(){
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float W=Screen.width/scale,H=Screen.height/scale;
            var keep=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            if(pad16Style==null)pad16Style=new GUIStyle{clipping=TextClipping.Clip,padding=new RectOffset(),alignment=TextAnchor.MiddleCenter,font=pad17Normal};
            var real=Event.current;
            bool paint=real.type==EventType.Repaint;
            Event fake=null;
            if(paint&&pad16FakeClick.HasValue){      // the self-test's mouse: the same handler as a real click
                fake=new Event{type=EventType.MouseDown,button=0};
                fake.mousePosition=pad16FakeClick.Value;
                pad16FakeClick=null;
            }
            if(paint){
                if(Valley.Page==3&&!pad16Settings&&Pad16.UsingPad)Pad16DrawPadKeys(W,H);
                pad16Focus.Draw(W,H,pad16Dot,pad16Style,pad17Bold);
                if(pad16Wheel)Pad16Hints.Wheel(W,H,pad16WheelA,pad16WheelNA,pad16WheelB,pad16WheelNB,pad16WheelPick,pad16WheelRing,pad16Dot,pad16Style,pad17Bold);
            }
            if(Valley.Page==3&&!pad16Settings){
                var r=new Rect((W-200f)*.5f,(H+594f)*.5f+12f,200f,36f);      // under the pause card
                GUI.color=new Color(.16f,.232f,.26f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
                pad16Style.font=pad17Bold;pad16Style.alignment=TextAnchor.MiddleCenter;pad16Style.fontSize=14;pad16Style.normal.textColor=new Color(1,.956f,.838f);
                GUI.Label(r,"CONTROLS",pad16Style);
                pad16ControlsRect=r;
                if(Pad16.Press("CONTROLS",r)|Pad16Clicked(r,fake))pad16Settings=true;
            }else if(pad16Settings){
                pad16InSettings=true;Pad16DrawSettings(W,H,fake);pad16InSettings=false;
                // Nothing behind the panel hears the mouse.
                if(real.type==EventType.MouseDown||real.type==EventType.MouseUp||real.type==EventType.MouseDrag)real.Use();
            }
            if(pad16Lost){
                GUI.color=new Color(.02f,.04f,.06f,.72f);GUI.DrawTexture(new Rect(0,0,W,H),Texture2D.whiteTexture);GUI.color=Color.white;
                pad16Style.alignment=TextAnchor.MiddleCenter;
                pad16Style.font=pad17Bold;pad16Style.fontSize=28;pad16Style.normal.textColor=new Color(1,.745f,.234f);
                GUI.Label(new Rect(0,H*.5f-40,W,40),"Controller disconnected",pad16Style);
                pad16Style.font=pad17Normal;pad16Style.fontSize=16;pad16Style.normal.textColor=new Color(1,.956f,.838f);
                GUI.Label(new Rect(0,H*.5f+8,W,28),"Plug it back in, or use the keyboard.",pad16Style);
            }
            GUI.matrix=keep;
        }

        // A left click in the box, taken so that nothing under it gets it too.
        bool Pad16Clicked(Rect r,Event fake){
            var e=fake??Event.current;
            if(e.type!=EventType.MouseDown||e.button!=0||!r.Contains(e.mousePosition))return false;
            e.Use();
            return true;
        }

        // Over the pause card's list of keys, while a pad is in use.
        void Pad16DrawPadKeys(float W,float H){
            float left=(W-788)*.5f,top=(H-594)*.5f;
            GUI.color=new Color(.045f,.092f,.136f,1);
            GUI.DrawTexture(new Rect(left+30,top+100,728,372),Texture2D.whiteTexture);GUI.color=Color.white;
            int kind=Pad16Hints.Kind();
            if(pad17PadKeys==null||pad17KeysKind!=kind){
                pad17KeysKind=kind;
                string a=Pad16Hints.Name("A"),b=Pad16Hints.Name("B"),x=Pad16Hints.Name("X"),y=Pad16Hints.Name("Y");
                pad17PadKeys=new[]{"Left stick   /   triggers",a,y,"Right stick","D-pad right   /   L-stick click","View   /   D-pad up",x+"   /   "+b,"LB + stick","RB + stick"};
            }
            pad16Style.alignment=TextAnchor.MiddleLeft;
            for(int i=0;i<pad17PadKeys.Length;i++){
                float row=top+101+i*41;
                GUI.color=new Color(.4f,.5f,.6f,.27f);GUI.DrawTexture(new Rect(left+42,row,705,1),Texture2D.whiteTexture);GUI.color=Color.white;
                pad16Style.font=pad17Bold;pad16Style.fontSize=17;pad16Style.normal.textColor=new Color(.34f,.906f,.814f);
                GUI.Label(new Rect(left+45,row,288,41),pad17PadKeys[i],pad16Style);
                pad16Style.font=pad17Normal;pad16Style.fontSize=18;pad16Style.normal.textColor=new Color(1,.956f,.838f);
                GUI.Label(new Rect(left+333,row,418,41),Pad17PadDoes[i],pad16Style);
            }
            pad16Style.alignment=TextAnchor.MiddleCenter;
            pad16PadKeysFrame=Time.frameCount;
        }

        void Pad16DrawSettings(float W,float H,Event fake){
            float left=(W-520)*.5f,top=(H-420)*.5f;
            GUI.color=new Color(.045f,.092f,.136f,1);      // as large as the pause card, so none of it shows round the edges
            GUI.DrawTexture(new Rect((W-788)*.5f,(H-594)*.5f,788,594),Texture2D.whiteTexture);GUI.color=Color.white;
            pad16Style.font=pad17Bold;pad16Style.alignment=TextAnchor.MiddleCenter;pad16Style.fontSize=26;pad16Style.normal.textColor=new Color(1,.745f,.234f);
            GUI.Label(new Rect(left,top+12,520,36),"Controller",pad16Style);
            pad16Dead=Pad16Slider(left,top+64,"Dead zone",pad16Dead,.05f,.4f,fake);
            pad16Curve=Pad16Slider(left,top+104,"Response",pad16Curve,.7f,2.2f,fake);
            pad16LookX=Pad16Slider(left,top+144,"Look left-right",pad16LookX,.6f,5f,fake);
            pad16LookY=Pad16Slider(left,top+184,"Look up-down",pad16LookY,.6f,5f,fake);
            pad16Invert=Pad16Toggle(left,top+224,"Invert look","Invert look    on","Invert look    off",pad16Invert,fake);
            pad16Rumble=Pad16Toggle(left,top+264,"Vibration","Vibration    on","Vibration    off",pad16Rumble,fake);
            pad16Southpaw=Pad16Toggle(left,top+304,"Left-handed sticks","Left-handed sticks    on","Left-handed sticks    off",pad16Southpaw,fake);
            var back=new Rect(left+160,top+360,200,40);
            GUI.color=new Color(1,.745f,.234f);GUI.DrawTexture(back,Texture2D.whiteTexture);GUI.color=Color.white;
            pad16Style.font=pad17Bold;pad16Style.alignment=TextAnchor.MiddleCenter;pad16Style.fontSize=16;pad16Style.normal.textColor=new Color(.045f,.092f,.136f);
            GUI.Label(back,"BACK",pad16Style);
            pad16BackRect=back;
            if(Pad16.Press("BACK",back)|Pad16Clicked(back,fake)||PadTap(Key.Escape)){pad16Settings=false;Pad16Save();}
        }
        float Pad16Slider(float left,float y,string name,float value,float min,float max,Event fake){
            pad16Style.font=pad17Normal;pad16Style.alignment=TextAnchor.MiddleLeft;pad16Style.fontSize=15;pad16Style.normal.textColor=new Color(1,.956f,.838f);
            GUI.Label(new Rect(left+28,y,200,28),name,pad16Style);
            var r=new Rect(left+230,y+8,240,12);
            GUI.color=new Color(.16f,.232f,.26f);GUI.DrawTexture(r,Texture2D.whiteTexture);
            float t=Mathf.InverseLerp(min,max,value);
            GUI.color=new Color(.34f,.906f,.814f);GUI.DrawTexture(new Rect(r.x,r.y,r.width*t,r.height),Texture2D.whiteTexture);GUI.color=Color.white;
            var row=new Rect(left+28,y,460,28);
            if(Pad16.Press(name,row)|Pad16Clicked(row,fake)){
                value+= (max-min)*.08f;if(value>max)value=min;
            }
            pad16Style.alignment=TextAnchor.MiddleCenter;
            return value;
        }
        bool Pad16Toggle(float left,float y,string name,string yes,string no,bool on,Event fake){
            var r=new Rect(left+28,y,460,28);
            pad16Style.font=pad17Normal;pad16Style.alignment=TextAnchor.MiddleLeft;pad16Style.fontSize=15;pad16Style.normal.textColor=on?new Color(.34f,.906f,.814f):new Color(1,.956f,.838f);
            GUI.Label(r,on?yes:no,pad16Style);
            pad16Style.alignment=TextAnchor.MiddleCenter;
            if(Pad16.Press(name,r)|Pad16Clicked(r,fake))on=!on;
            return on;
        }

        void Pad16Load(){
            if(Valley.Testing&&!pad16Probe)return;
            if(!PlayerPrefs.HasKey(Pad16.SaveKey))return;
            try{
                var s=JsonUtility.FromJson<Pad16Saved>(PlayerPrefs.GetString(Pad16.SaveKey));
                if(s==null)return;
                pad16Dead=Mathf.Clamp(s.dead,.05f,.4f);pad16Curve=Mathf.Clamp(s.curve,.7f,2.2f);
                pad16LookX=Mathf.Clamp(s.lookX,.6f,5f);pad16LookY=Mathf.Clamp(s.lookY,.6f,5f);
                pad16Invert=s.invert;pad16Rumble=s.rumble;pad16Southpaw=s.southpaw;
            }catch(Exception){}
        }
        internal void Pad16Save(){
            if(Valley.Testing)return;
            try{
                PlayerPrefs.SetString(Pad16.SaveKey,JsonUtility.ToJson(new Pad16Saved{
                    dead=pad16Dead,curve=pad16Curve,lookX=pad16LookX,lookY=pad16LookY,
                    invert=pad16Invert,rumble=pad16Rumble,southpaw=pad16Southpaw}));
                PlayerPrefs.Save();
            }catch(Exception){}
        }

        [Serializable] class Pad16Saved
        {
            public float dead=.18f,curve=1.35f,lookX=2.4f,lookY=1.8f;
            public bool invert,rumble=true,southpaw;
        }
    }

    public sealed partial class Homecoming
    {
        internal bool Pad16Walking=>walking;
        internal bool Pad16Riding=>TriumphRiding;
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
        internal bool Pad16Day=>clearDay;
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
        internal bool Pad16Touring=>touring;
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
        internal void Pad16Look(float yaw,float pitch){
            if(inspecting)return;
            if(walking)heading+=yaw;else gaze+=yaw;
            this.pitch=Mathf.Clamp(this.pitch+pitch,hood?-.86f:-4f,4);
        }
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
                return events!=null&&events.Events16Asking?3:0;
            }
        }
        internal Vector2 Pad16Player=>player;
        internal float Pad16Speed=>speed;
        internal int Pad16Page{get=>page;set=>page=value;}
        internal bool Pad16Hood{get=>hood;set=>hood=value;}
        internal bool Pad16OnFootView=>onFootView;
        internal bool Pad16Typing{get=>typing;set=>typing=value;}
        internal string Pad16Query=>query;
        internal void Pad16Listen(char c)=>Listen(c);
        internal void Pad16PinAt(Vector2 map){previewPin=data.Pin(map,"Custom stop");Select(PinId,false);pad16PinStamp=previewPin.position;}
        internal bool Pad16Pinned=>pad16PinStamp.sqrMagnitude>0;
        Vector2 pad16PinStamp;
        internal Vector2 Pad16MapCenter=>mapCenter;
        internal float Pad16Zoom=>zoom;
        internal bool Pad16PhoneUp=>up14;
        internal int Pad16PhoneDepth=>depth14;
        internal void Pad16CoopType(char c)=>Coop16Type(c);
        internal int Pad16CoopField{get=>coop16Field;set=>coop16Field=value;}
        internal void Pad16OpenCoopField(int field){coop16Field=field;}
    }
}
