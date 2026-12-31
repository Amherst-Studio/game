using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using Rebind = UnityEngine.InputSystem.InputActionRebindingExtensions.RebindingOperation;

namespace Amherst
{
    internal enum Cmd
    {
        None, Forward, ReverseDrop, Left, Right, JumpBrake, Run, RunAlt, LookBack, Interact, EnterExit,
        Camera, Guided, Recover, Crossing, Stones, Traveler, Inspect, Zoom, Postcard, TimeOfDay,
        Weather, Mute, Activities, Answer1, Answer2, Answer3, Answer4, Move, Look, Sprint,
        Cancel, Punch, Board, Talk, Jump, Glance, Wheel, Home, SwapCar, Paint, Lights, SignalLeft,
        SignalRight, Hazards, Radio, RadioAlt, Taxi, Supper, SideStats, Race, LeaveRace, Gas,
        Brake, Handbrake, View, Headlights, Horn, IndicateLeft, IndicateRight, Tune, RearBrake,
        BikeView, Dismount, Phone, Up, Down, Previous, Next, Select, Back, Raise, Accept,
        Return, DownStep, UpStep, LeftStep, RightStep, Pause, Map, Journal, Stats, Skills,
        Menu, OpenMap, Click, Close, Pin, InspectZoom, LeaveInspect, Primary, Secondary, Motion,
        Pointer, Scroll, Mark, Greet, Insult, PadGreet, PadInsult, DriveTalk, Dive, Knife, PadKnife, Aim, Fire, Reload, PadAim, PadFire, PadReload, Stomp, ShiftUp, ShiftDown, PadShiftUp, PadShiftDown, Summon124, PadSummon124, Talk132, PadTalk132, PadTalk132Hold
    }

    internal static class Actions
    {
        const string SaveKey="amherst.bindings.v1";
        static InputActionAsset asset;
        static readonly Dictionary<Cmd,InputAction> inputs=new Dictionary<Cmd,InputAction>();
        static readonly Dictionary<Key,Cmd> commands=new Dictionary<Key,Cmd>();
        static readonly Dictionary<Cmd,Key> legacy=new Dictionary<Cmd,Key>();
        internal static readonly List<InputAction> Buttons=new List<InputAction>();
        static Rebind capture;
        static int finished=-1;
        internal static int Revision {get;private set;}
        internal static bool Custom {get;private set;}
        internal static bool Listening=>capture!=null;
        internal static bool Blocked=>Listening||finished==Time.frameCount||Homecoming.Game&&Homecoming.Game.Cine132Active;
        internal static UnityEngine.InputSystem.Controls.ButtonControl Cine132Held(Cmd cmd)=>
            inputs.TryGetValue(cmd,out var a)&&a.IsPressed()?a.activeControl as UnityEngine.InputSystem.Controls.ButtonControl:null;

        // A film blocks gameplay, but its own controls still use the rebound actions.
        internal static Vector2 Talk278Vector(Cmd cmd)=>!Listening&&inputs.TryGetValue(cmd,out var a)?a.ReadValue<Vector2>():default;
        internal static bool Talk278Tap(Cmd cmd)=>!Listening&&inputs.TryGetValue(cmd,out var a)&&a.WasPressedThisFrame();

        internal static void Start(bool testing){
            var json=Resources.Load<TextAsset>("AmherstBindings");
            if(json==null){Debug.LogError("Amherst input: missing Resources/AmherstBindings.json");return;}
            asset=InputActionAsset.FromJson(json.text);
            // The authored binding name identifies a legacy caller, even after rebinding.
            // Shared actions stay live across overlays. The callers own the context masks.
            foreach(var map in asset.actionMaps)
                foreach(var action in map.actions){
                    var id=(Cmd)Enum.Parse(typeof(Cmd),action.name);
                    inputs.Add(id,action);
                    var binding=action.bindings[0];
                    if(Enum.TryParse(binding.name,out Key key)){
                        commands.Add(key,id);
                        legacy.Add(id,key);
                    }
                    if(action.type==InputActionType.Button)
                        Buttons.Add(action);
                }
            // Escape still releases capture if the player rebinds the first Pause binding.
            inputs[Cmd.Pause].AddBinding("<Keyboard>/escape");
            if(!testing&&PlayerPrefs.HasKey(SaveKey))
                asset.LoadBindingOverridesFromJson(PlayerPrefs.GetString(SaveKey));
            asset.Enable();
            Custom=Buttons.Exists(a=>a.bindings[0].overridePath!=null);
            Revision++;
        }

        internal static bool Skip72(InputControl button){
            bool Bound72(Cmd cmd){
                if(inputs.TryGetValue(cmd,out var action))
                    foreach(var control in action.controls)if(control==button)return true;
                return false;
            }
            return button.device is Gamepad?Bound72(Cmd.Cancel):
                button.device is Keyboard&&(Bound72(Cmd.Select)||Bound72(Cmd.Pause)||Bound72(Cmd.JumpBrake));
        }
        internal static IDisposable Intro30Listen(Action<InputControl> press)=>InputSystem.onAnyButtonPress.Call(press);
        internal static void Intro30Gameplay(bool enabled){
            if(asset==null)return;
            if(enabled){finished=Time.frameCount;asset.Enable();}
            else asset.Disable();
        }
        internal static List<InputAction> Intro30SkipButton(InputControl button){
            // Keep the actions themselves. A disconnected controller no longer lists its controls.
            var held=new List<InputAction>();
            foreach(var action in inputs.Values){
                foreach(var control in action.controls){
                    if(control!=button)continue;
                    action.Disable();held.Add(action);
                    break;
                }
            }
            return held;
        }
        internal static void Stop(){
            Cancel();
            if(asset!=null){asset.Disable();UnityEngine.Object.Destroy(asset);}
            asset=null;
            inputs.Clear();commands.Clear();legacy.Clear();Buttons.Clear();
        }

        internal static Key Legacy(Cmd cmd)=>legacy.TryGetValue(cmd,out var key)?key:Key.None;
        internal static Cmd Command(Key key)=>commands.TryGetValue(key,out var cmd)?cmd:Cmd.None;
        internal static bool Tap(Cmd cmd){
            if(Blocked)return false;
            if((cmd==Cmd.Primary||cmd==Cmd.Punch||cmd==Cmd.Stones)&&Homecoming.Game!=null&&
               inputs.TryGetValue(Cmd.Primary,out var primary)&&primary.WasPressedThisFrame()){
                var use=Homecoming.Game.Mouse132Primary;
                if(cmd==Cmd.Primary||cmd==use)return cmd==use;
            }
            return inputs.TryGetValue(cmd,out var a)&&a.WasPressedThisFrame();
        }
        internal static bool Held(Cmd cmd)=>!Blocked&&inputs.TryGetValue(cmd,out var a)&&a.IsPressed();
        internal static bool Released(Cmd cmd)=>!Blocked&&inputs.TryGetValue(cmd,out var a)&&a.WasReleasedThisFrame();
        internal static Vector2 Vector(Cmd cmd)=>!Blocked&&inputs.TryGetValue(cmd,out var a)?a.ReadValue<Vector2>():Vector2.zero;
        internal static float Axis(Cmd cmd)=>!Blocked&&inputs.TryGetValue(cmd,out var a)?a.ReadValue<float>():0;
        // The picture of what is bound to a command; a control nobody drew keeps Unity's name for it.
        internal static string Label(Cmd cmd){
            if(!inputs.TryGetValue(cmd,out var a))return "";
            return PadGlyph.Path(a.bindings[0].effectivePath)??a.GetBindingDisplayString(0);
        }

        internal static bool Duplicate(InputAction a){
            var binding=a.bindings[0];
            foreach(var other in Buttons){
                if(a==other)continue;
                var b=other.bindings[0];
                if((binding.overridePath!=null||b.overridePath!=null)&&
                    string.Equals(binding.effectivePath,b.effectivePath,StringComparison.OrdinalIgnoreCase))return true;
            }
            return false;
        }

        internal static string Device(InputAction a){
            if(a.bindings[0].groups=="Gamepad")return "Gamepad";
            return a.bindings[0].path.StartsWith("<Mouse>")?"Mouse":"Keyboard";
        }

        internal static void Listen(InputAction a){
            if(Blocked)return;
            a.Disable();
            capture=a.PerformInteractiveRebinding(0)
                .WithControlsHavingToMatchPath("<"+Device(a)+">")
                .WithControlsExcluding("<Mouse>/scroll")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithControlsExcluding("<Gamepad>/leftStick")
                .WithControlsExcluding("<Gamepad>/rightStick")
                // The console's own buttons: no picture is drawn for them.
                .WithControlsExcluding("<Gamepad>/systemButton")
                .WithControlsExcluding("<Gamepad>/micButton")
                .WithControlsExcluding("<Gamepad>/home")
                .WithControlsExcluding("<Gamepad>/homeButton")
                .WithControlsExcluding("<Gamepad>/capture")
                .WithTimeout(8)
                .OnCancel(op=>Finish(a,false))
                .OnComplete(op=>Finish(a,true));
            capture.Start();
        }

#if AMHERST_TESTS
        // A test rebinds as the key page does.
        internal static void Override(Cmd cmd,string path){inputs[cmd].ApplyBindingOverride(0,path);Save();}
#endif
        internal static void Cancel()=>capture?.Cancel();
        static void Finish(InputAction a,bool save){
            capture.Dispose();capture=null;
            finished=Time.frameCount;
            a.Enable();
            if(save)Save();
        }
        internal static void Standard(){
            asset.RemoveAllBindingOverrides();
            Save();
        }
        static void Save(){
            Custom=Buttons.Exists(a=>a.bindings[0].overridePath!=null);
            Revision++;
            if(Valley.Testing)return;
            if(Custom)PlayerPrefs.SetString(SaveKey,asset.SaveBindingOverridesAsJson());
            else PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }
    }
}
