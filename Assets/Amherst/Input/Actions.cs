using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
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
        Pointer, Scroll
    }

    internal static class Actions
    {
        const string SaveKey="amherst.bindings.v1";
        static InputActionAsset asset;
        static readonly Dictionary<Cmd,InputAction> inputs=new Dictionary<Cmd,InputAction>();
        static readonly Dictionary<Key,Cmd> commands=new Dictionary<Key,Cmd>();
        internal static readonly List<InputAction> Buttons=new List<InputAction>();
        static Rebind capture;
        static int finished=-1;
        internal static int Revision {get;private set;}
        internal static bool Custom {get;private set;}
        internal static bool Listening=>capture!=null;
        internal static bool Blocked=>Listening||finished==Time.frameCount;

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
                    if(Enum.TryParse(binding.name,out Key key))commands.Add(key,id);
                    if(action.type==InputActionType.Button&&!binding.path.StartsWith("<Mouse>"))
                        Buttons.Add(action);
                }
            if(!testing&&PlayerPrefs.HasKey(SaveKey))
                asset.LoadBindingOverridesFromJson(PlayerPrefs.GetString(SaveKey));
            asset.Enable();
            Custom=Buttons.Exists(a=>a.bindings[0].overridePath!=null);
            Revision++;
        }

        internal static void Stop(){
            Cancel();
            if(asset!=null){asset.Disable();UnityEngine.Object.Destroy(asset);}
            asset=null;
            inputs.Clear();commands.Clear();Buttons.Clear();
        }

        internal static Cmd Command(Key key)=>commands.TryGetValue(key,out var cmd)?cmd:Cmd.None;
        internal static bool Tap(Cmd cmd)=>!Blocked&&inputs.TryGetValue(cmd,out var a)&&a.WasPressedThisFrame();
        internal static bool Held(Cmd cmd)=>!Blocked&&inputs.TryGetValue(cmd,out var a)&&a.IsPressed();
        internal static bool Released(Cmd cmd)=>!Blocked&&inputs.TryGetValue(cmd,out var a)&&a.WasReleasedThisFrame();
        internal static Vector2 Vector(Cmd cmd)=>inputs.TryGetValue(cmd,out var a)?a.ReadValue<Vector2>():Vector2.zero;
        internal static float Axis(Cmd cmd)=>inputs.TryGetValue(cmd,out var a)?a.ReadValue<float>():0;
        internal static string Label(Cmd cmd,string standard){
            if(!inputs.TryGetValue(cmd,out var a)||a.bindings[0].overridePath==null)return standard;
            return a.GetBindingDisplayString(0);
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

        internal static void Listen(InputAction a){
            if(Blocked)return;
            bool pad=a.bindings[0].groups=="Gamepad";
            a.Disable();
            capture=a.PerformInteractiveRebinding(0)
                .WithControlsHavingToMatchPath(pad?"<Gamepad>":"<Keyboard>")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithControlsExcluding("<Gamepad>/leftStick")
                .WithControlsExcluding("<Gamepad>/rightStick")
                .WithTimeout(8)
                .OnCancel(op=>Finish(a,false))
                .OnComplete(op=>Finish(a,true));
            capture.Start();
        }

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
            PlayerPrefs.SetString(SaveKey,asset.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }
    }
}
