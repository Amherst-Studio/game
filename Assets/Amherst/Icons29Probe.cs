#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Switch;
using UnityEngine.UIElements;

namespace Amherst
{
    // -icons29Probe (with -amherstTest -detail): the hints of the main screens with the keyboard, an Xbox pad, a
    // DualSense and a Switch pad in turn. Each must show the pictures of its controls, every picture must be in the
    // font, and no button may still be named in words. PROBE PASS / PROBE FAIL lines and a picture of each screen.
    public sealed partial class Homecoming
    {
        static readonly string[] icons29Devices={"keys","xbox","dualsense","switch"};
        static readonly Regex icons29Names=new Regex(
            @"\b(LB|RB|LT|RT|ZL|ZR|L1|R1|L2|R2|L3|R3|D-pad|D-up|D-right|L-stick|R-stick|ESC|SPACE|WASD)\b|\b(press|Press|hold|Hold|HOLD|MASH) [A-Z0-9]\b|(^|   )[A-Z0-9] {2,}[A-Za-z]|[{}\u0001-\u0003]"+
            // the names the owner read, and Unity's own names for the controls
            @"|\b(Triangle|Options|Button (North|South|East|West)|D-Pad|Left Stick|Right Stick|[Ll]eft stick|[Rr]ight stick|stick click|(Left|Right) (Shoulder|Trigger))\b"+
            @"|\b([Pp]ress|[Hh]old) (Circle|Cross|Square|Create|Menu|View)\b|(^|(?<![/ ]) {3,})(Circle|Cross|Square|Create|Menu|View) {2,}");
        Gamepad[] icons29Pads;
        int icons29Fails;

        void Icons29Line(bool pass,string what,string seen=""){
            if(!pass)icons29Fails++;
            Debug.Log((pass?"PROBE PASS icons29 ":"PROBE FAIL icons29 ")+what+" "+seen);
        }
        // Logs stay words: a picture is written as its code.
        static string Icons29Words(string s)=>string.Concat(s.Select(c=>c>=0xE000&&c<0xF900?"<"+PadGlyph.All.FirstOrDefault(p=>p.Value[0]==c).Key+">":c.ToString()));

        internal IEnumerator Icons29Run(){
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var host=Pad16.Host;
            host.pad16ProbeStarted=true;host.pad16Probe=true;      // the full controller test stays out
            float load=0;
            while(load<40&&(!Pad16Ready||Pad16Queued>0||!Pad16Resident(Pad16Player))){load+=Time.unscaledDeltaTime;yield return null;}
            icons29Pads=new Gamepad[]{null,InputSystem.AddDevice<Gamepad>(),InputSystem.AddDevice<DualSenseGamepadHID>(),InputSystem.AddDevice<SwitchProControllerHID>()};
            var size=Gfx15Word("-icons29Size");      // e.g. 1920x1080; play-in.sh already names a size of its own
            if(size!=null){var side=size.Split('x');Screen.SetResolution(int.Parse(side[0]),int.Parse(side[1]),false);}
            Icons29Pictures();
            page=0;
            yield return Icons29Wait(1);

            // Walking, with the message that tells a traveler on foot what to do.
            if(!walking){speed=0;ToggleCar();}
            yield return Icons29Wait(2.5f);
            Tell(Pad16Hints.Either("{Forward} {Left} {ReverseDrop} {Right} Walk  /  {Run} Run  /  {JumpBrake} Jump, climb  /  {EnterExit} Get in",
                "{Move} Walk  /  {Sprint} Run  /  {Jump} Jump  /  {Board} Get in"),600);
            yield return Icons29Screen("walking",d=>d==0?new[]{"{EnterExit}","{Traveler}","{Inspect}","{Camera}","{Map}","{Forward}","{JumpBrake}"}:
                new[]{"{Wheel} + {Look}","{Board}","{Raise}","{OpenMap}","{Move}","{Sprint}"});

            // The wheel, held open.
            for(int d=1;d<4;d++){
                Icons29Use(d);
                for(float t=0;t<1;t+=Time.unscaledDeltaTime){Icons29Hold(icons29Pads[d]);yield return null;}
                Icons29Line(host.pad16Wheel,icons29Devices[d]+" wheel is open");
                Icons29Check("wheel",d,new[]{"{Wheel} + {Look}"});
                yield return Icons29Shot(icons29Devices[d]+"-wheel");
                InputSystem.QueueStateEvent(icons29Pads[d],new GamepadState());
                using(StateEvent.From(icons29Pads[d],out var rest)){icons29Pads[d].leftShoulder.WriteValueIntoEvent(0f,rest);InputSystem.QueueEvent(rest);}
                yield return Icons29Wait(.4f);
            }

            toast="";toastUntil=0;
            Missions13Ask(0);missions13OfferLeft=600;
            yield return Icons29Screen("mission",d=>d==0?new[]{"{Answer1}","{Answer2}"}:new[]{"{Wheel} + {Look}"});
            missions13Offer=-1;

            // Driving: stopped, then on a guided ride.
            ToggleCar();
            yield return Icons29Wait(3);
            toast="";toastUntil=0;
            yield return Icons29Screen("driving-stopped",d=>d==0?new[]{"{EnterExit}","{Traveler}","{SwapCar}","{Paint}","{Map}"}:new[]{"{Wheel} + {Look}","{Board}","{OpenMap}"});
            GuidedRide();toast="";
            yield return Icons29Wait(3);
            toast="";toastUntil=0;
            yield return Icons29Screen("driving",d=>d==0?new[]{"{EnterExit}","{Camera}","{Map}","{Journal}","{Pause}","{Guided}"}:
                new[]{"{Wheel} + {Look}","{Board}","{View}","{OpenMap}","{Menu}"});
            cruise=false;speed=0;

            page=3;
            yield return Icons29Screen("pause",d=>d==0?new[]{"{Pause}","{Forward}","{JumpBrake}","{EnterExit}","{Primary}","{Postcard}","{Inspect}"}:
                new[]{"{Menu}","{Move}","{Look}","{Board}","{Talk}","{OpenMap}","{Wheel} + {Look}","{Tune} + {Look}"});
            page=I4PadPage;
            // The controller's settings name no button; the check is that none slipped in as a word.
            yield return Icons29Screen("controller",d=>new string[0]);
            page=I4KeysPage;
            yield return Icons29Screen("keys",d=>d==0?new[]{"{Forward}","{Left}","{JumpBrake}","{Run}"}:new[]{"{Board}","{Wheel}","{Talk}","{Jump}"},true);
            page=0;
            yield return Icons29Wait(.5f);

            OpenMap();
            yield return Icons29Screen("map",d=>d==0?new[]{"{Map} CLOSE","{Secondary}"}:new[]{"{Close}","{Click}","{Pin}","{Glance}","{Move}"});
            page=0;yield return Icons29Wait(1);
            inspecting=true;
            yield return Icons29Screen("inspect",d=>d==0?new[]{"{Primary}","{Scroll}","{Inspect}"}:new[]{"{Look}","{Brake} {Gas}","{LeaveInspect}"});
            inspecting=false;
            Shops15Host.Pad16Host().Pad16OpenAt(0);
            yield return Icons29Screen("shop",d=>new[]{d==0?"{Pause} CLOSE":"{Close} CLOSE"});
            Shops15Host.Pad16CloseMenu();yield return Icons29Wait(1);
            toast="";toastUntil=0;
            Raise14();Go14(Screen14.Home,true);
            yield return Icons29Screen("phone-home",d=>new string[0]);
            Go14(Screen14.Journal,true);
            yield return Icons29Screen("journal",d=>JournalCount31()>0?new[]{d==0?"{Select}":"{Accept}"}:new string[0]);
            Go14(Screen14.Feed,true);
            yield return Icons29Screen("quad",d=>new string[0]);
            Go14(Screen14.Vehicles,true);
            yield return Icons29Screen("vehicles",d=>new[]{d==0?"{SwapCar} swaps":"{Wheel}: Swap car"});
            Lower14();yield return Icons29Wait(1);
            Switch30Show(true);
            yield return Icons29Screen("switch",d=>d==0?new[]{"{Select}","{Pause}"}:new[]{"{Accept}","{Return}"});
            Switch30Finish(-1);yield return Icons29Wait(.5f);

            Shops15Host.Pad16Host().Pad16OpenAt(System.Array.FindIndex(Shops15Places.All,p=>p.kind==Shops15Places.Home));
            yield return Icons29Screen("home",d=>new[]{d==0?"{Pause} CLOSE":"{Close} CLOSE"});
            Shops15Host.Pad16CloseMenu();yield return Icons29Wait(1);
            // The stones on the shore, and talking to someone on foot.
            Talk16ProbeStand(Beach,0);
            yield return Icons29Wait(4);
            toast="";toastUntil=0;
            yield return Icons29Screen("stones",d=>new[]{d==0?"{Stones}":"{Wheel} + {Look}"});
            int giver=0;
            while(giver<missions13Starts.Length-1&&!(missions13HasStart[giver]&&Missions13Waiting(giver)))giver++;
            Talk16ProbeStand(missions13Starts[giver],0);
            yield return Icons29Wait(5);
            missions13Offer=-1;toast="";toastUntil=0;
            yield return Icons29Screen("talk",d=>new[]{"{Use} Talk"});
            Icons29NoOffer();
            yield return Icons29Rebound();

            Icons29Use(0);
            foreach(var pad in icons29Pads)if(pad!=null)InputSystem.RemoveDevice(pad);
            host.pad16Virtual=null;
            Debug.Log("AMHERST icons29 probe: "+icons29Fails+" failures");
            Debug.Log("AMHERST icons29 probe done");
        }

        // A mission that rings or is offered would lie over the next screen.
        void Icons29NoOffer(){missions13Offer=missions13Later=-1;}

        // Rebound controls, on the motorcycle and on the two race cards: the hints name the command the screen takes.
        IEnumerator Icons29Rebound(){
            Actions.Override(Cmd.Dismount,"<Gamepad>/rightShoulder");
            Actions.Override(Cmd.IndicateLeft,"<Gamepad>/leftStickPress");
            Actions.Override(Cmd.Headlights,"<Gamepad>/rightTrigger");
            Actions.Override(Cmd.EnterExit,"<Keyboard>/j");
            string G(string name)=>PadGlyph.All[name];
            Icons29Use(0);
            Icons29Line(Pad16.Text("{EnterExit}")==G("key_j"),"a rebound key shows its new cap");
            Icons29Use(1);
            Icons29Line(Pad16.Text("{Headlights}")==G("xb_rt"),"a rebound button shows its new picture");
            Pad16.Host.pad16Southpaw=true;
            Icons29Line(Pad16.Text("{Move} {Look}")==G("pad_right")+" "+G("pad_left"),"left-handed sticks swap the pictures");
            Pad16.Host.pad16Southpaw=false;

            if(!walking){speed=0;ToggleCar();}
            yield return Icons29Wait(1);
            Pad16JumpTo(Pad16Bike+new Vector2(.6f,0),heading);
            yield return Icons29Wait(1);
            TriumphMount();toast="";toastUntil=0;
            yield return Icons29Wait(1);
            Icons29Use(1);
            yield return Icons29Wait(.5f);
            string row=Icons29Visible();
            Icons29Line(TriumphRiding&&row.Contains(G("xb_rb"))&&!row.Contains(G("xb_y")),"on the bike the row shows the dismount button",Icons29Words(row.Replace('\n','|')));
            yield return Icons29Shot("xbox-bike");
            TriumphDismount();
            yield return Icons29Wait(1);

            Pad16Board();
            PutBack21(0,Rally21.Stages[0].start-3,0);
            for(float t=0;t<40&&event21.Now!=Rally21Event.State.Card;t+=Time.unscaledDeltaTime)yield return null;
            yield return Icons29Wait(1);
            Icons29Use(1);
            yield return Icons29Wait(.5f);
            Icons29Line(event21.Now==Rally21Event.State.Card&&Icons29Visible().Contains(G("xb_ls")+" car"),"the rally card shows the rebound indicator",event21.Now.ToString());
            for(int d=0;d<4;d++){Icons29NoOffer();Icons29Use(d);yield return Icons29Wait(.5f);Icons29Check("rally",d,new string[0]);yield return Icons29Shot(icons29Devices[d]+"-rally");}

            var race=live23;
            SetPlace21(race.StartSpot,WorldData.Heading(race.Way(race.L-15)));
            yield return Meet23At(race,Pad16.Host,20,2);
            Icons29Use(1);
            yield return Icons29Wait(.5f);
            Icons29Line(race.Now==Live23.State.Card&&Icons29Visible().Contains(G("xb_ls")+" "),"the live race card shows the rebound indicator",race.Now.ToString());
            for(int d=0;d<4;d++){Icons29NoOffer();Icons29Use(d);yield return Icons29Wait(.5f);Icons29Check("live",d,new string[0]);yield return Icons29Shot(icons29Devices[d]+"-live");}
            Actions.Standard();
        }

        // Which picture each button of each pad must be: Xbox, PlayStation, Switch.
        static readonly string[][] icons29Table={
            new[]{"buttonSouth","xb_a","ps_cross","sw_b"},new[]{"buttonEast","xb_b","ps_circle","sw_a"},
            new[]{"buttonWest","xb_x","ps_square","sw_y"},new[]{"buttonNorth","xb_y","ps_triangle","sw_x"},
            new[]{"leftShoulder","xb_lb","ps_l1","sw_l"},new[]{"rightShoulder","xb_rb","ps_r1","sw_r"},
            new[]{"leftTrigger","xb_lt","ps_l2","sw_zl"},new[]{"rightTrigger","xb_rt","ps_r2","sw_zr"},
            new[]{"leftStickPress","xb_ls","ps_l3","sw_ls"},new[]{"rightStickPress","xb_rs","ps_r3","sw_rs"},
            new[]{"select","xb_view","ps_create","sw_minus"},new[]{"start","xb_menu","ps_options","sw_plus"},
            new[]{"leftStick","pad_left","pad_left","pad_left"},new[]{"rightStick","pad_right","pad_right","pad_right"},
            new[]{"dpad/up","pad_up","pad_up","pad_up"},new[]{"dpad/right","pad_dright","pad_dright","pad_dright"}
        };

        // Every key, every mouse button and every button of each kind of pad has its picture, and each is in the font.
        void Icons29Pictures(){
            var text=Resources.Load<PanelTextSettings>("Glyphs/PadGlyphText");
            foreach(string name in new[]{"AmherstPanel","Phone14Panel"}){
                var panel=Resources.Load<PanelSettings>(name);
                Icons29Line(panel&&text&&panel.textSettings==text,name+" uses the control icon font","Check panel text settings");
            }
            var font=PadGlyph.Font;
            string absent=string.Join(" ",PadGlyph.All.Where(p=>!font.HasCharacter(p.Value[0])).Select(p=>p.Key));
            Icons29Line(absent.Length==0,"all "+PadGlyph.All.Count+" pictures are in the font",absent);
            string none="";int keys=0;
            foreach(Key key in System.Enum.GetValues(typeof(Key))){
                if(key==Key.None||key==Key.IMESelected||Keyboard.current==null||(int)key>Keyboard.current.allKeys.Count)continue;
                var control=Keyboard.current[key];
                if(control!=null)keys++;
                if(control!=null&&PadGlyph.Path("<Keyboard>/"+control.name)==null)none+=control.name+" ";
            }
            Icons29Line(none.Length==0&&keys>100,"every key has a picture ("+keys+" keys)",none);
            for(int d=0;d<4;d++){
                Icons29Use(d);
                if(d>0){
                    string wrong=string.Join(" ",icons29Table.Where(r=>PadGlyph.Path("<Gamepad>/"+r[0])!=PadGlyph.All[r[d]]).Select(r=>r[0]));
                    Icons29Line(wrong.Length==0,icons29Devices[d]+" each button has its own picture",wrong);
                }
                none="";
                foreach(var action in Actions.Buttons)if(PadGlyph.Path(action.bindings[0].effectivePath)==null)none+=action.name+" ";
                foreach(var cmd in new[]{Cmd.Move,Cmd.Look,Cmd.Motion,Cmd.Scroll})if(Actions.Label(cmd).Length!=1)none+=cmd+" ";
                Icons29Line(none.Length==0,icons29Devices[d]+" every bound control has a picture",none);
            }
        }

        void Icons29Use(int d){
            // With the keyboard the quiet Xbox pad stays plugged in: a pad that was never read reports its sticks pushed over.
            Pad16.Host.pad16Virtual=icons29Pads[d==0?1:d];
            Pad16.Host.pad16UsingPad=d>0;
        }
        static void Icons29Hold(Gamepad pad){
            using(StateEvent.From(pad,out var held)){
                pad.leftShoulder.WriteValueIntoEvent(1f,held);
                InputSystem.QueueEvent(held);
            }
        }
        static IEnumerator Icons29Wait(float seconds){
            for(float t=0;t<seconds;t+=Time.unscaledDeltaTime)yield return null;
        }

        // The same screen with each device in turn: nothing is opened again, so the hints must change by themselves.
        IEnumerator Icons29Screen(string name,System.Func<int,string[]> wanted,bool padRows=false){
            for(int d=0;d<4;d++){
                Icons29Use(d);
                yield return Icons29Wait(.5f);
                if(padRows){
                    var list=i2Root.Q<ScrollView>("bindings");
                    var first=list.Children().FirstOrDefault(row=>Actions.Device((InputAction)row.userData)==(d==0?"Keyboard":"Gamepad"));
                    if(first!=null)list.scrollOffset=new Vector2(0,first.layout.y);
                    yield return Icons29Wait(.3f);
                }
                Icons29Check(name,d,wanted(d));
                yield return Icons29Shot(icons29Devices[d]+"-"+name);
            }
        }

        static List<TextElement> Icons29Texts(){
            var seen=new List<TextElement>();
            foreach(var document in FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
                document.rootVisualElement?.Query<TextElement>().ForEach(text=>{
                    for(VisualElement e=text;e!=null;e=e.parent)
                        if(e.resolvedStyle.display==DisplayStyle.None||e.resolvedStyle.visibility==Visibility.Hidden)return;
                    if(!string.IsNullOrEmpty(text.text))seen.Add(text);
                });
            return seen;
        }
        static string Icons29Visible()=>string.Join("\n",Icons29Texts().Select(t=>t.text));

        void Icons29Check(string screen,int d,string[] wanted){
            var texts=Icons29Texts();
            var seen=texts.Select(t=>t.text).ToList();
            string cut=string.Join(" | ",texts.Where(t=>t.resolvedStyle.whiteSpace==WhiteSpace.NoWrap&&t.text.Any(c=>c>=0xE000&&c<0xF900)&&
                t.MeasureTextSize(t.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x>t.contentRect.width+1)
                .Select(t=>Icons29Words(t.text)+" "+Mathf.RoundToInt(t.contentRect.width)));
            Icons29Line(cut.Length==0,icons29Devices[d]+" "+screen+" cuts no picture",cut);
            string all=string.Join("\n",seen),where=icons29Devices[d]+" "+screen;
            string lost=string.Join(" ",wanted.Where(w=>!all.Contains(Pad16.Text(w))));
            Icons29Line(lost.Length==0,where+" shows its pictures",lost);
            var font=PadGlyph.Font;
            string strange=string.Join(" ",all.Where(c=>c>=0xE000&&c<0xF900&&!font.HasCharacter(c)).Select(c=>((int)c).ToString("X4")));
            Icons29Line(strange.Length==0,where+" has no missing character",strange);
            string named=string.Join(" | ",seen.Where(s=>icons29Names.IsMatch(s)).Select(s=>Icons29Words(s)));
            Icons29Line(named.Length==0,where+" names no button in words",named);
        }

        static IEnumerator Icons29Shot(string name){
            yield return new WaitForEndOfFrame();
            string dir=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(dir))ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));
            yield return null;
        }
    }

    sealed class Icons29Starter : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin(){if(Valley.Has("-icons29Probe"))new GameObject("Control pictures probe").AddComponent<Icons29Starter>();}
        IEnumerator Start(){
            while(Homecoming.Game==null||!Homecoming.Game.Pad16Ready||Pad16.Host==null)yield return null;
            yield return Homecoming.Game.Icons29Run();
            Application.Quit();
        }
    }
}
#endif
