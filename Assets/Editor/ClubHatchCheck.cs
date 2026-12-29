using System;
using Amherst;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace AmherstEditor
{
    // Run in a separate Unity Editor with
    // -batchmode -executeMethod AmherstEditor.ClubHatchCheck.Run
    [InitializeOnLoad]
    public sealed class ClubHatchCheck : EditorWindow
    {
        const string KeyName="Amherst.ClubHatch.Check";
        static double deadline;
        static Keyboard keyboard;
        static InputSettings previousSettings;
        static Vector3 start;
        static float began,peak,oldDelta;
        static int index;
        static bool driving,pressed,inspectorPassed;
        static readonly ClubHatchParts.Preset[] runs={
            ClubHatchParts.Preset.Daily,ClubHatchParts.Preset.Sport,ClubHatchParts.Preset.Gravel,ClubHatchParts.Preset.Daily
        };
        static ClubHatchCheck(){
            if(SessionState.GetBool(KeyName,false))Watch();
        }
        static void Watch(){
            deadline=EditorApplication.timeSinceStartup+900;
            EditorApplication.update-=Tick;
            EditorApplication.update+=Tick;
        }
        public static void Run(){
            if(!Application.isBatchMode)throw new InvalidOperationException("Use a separate batch Editor.");
            var build=ClubHatchBuild.Current();
            var editor=Editor.CreateEditor(build);
            var tree=editor.CreateInspectorGUI();
            foreach(var key in new[]{"Daily","Sport","Gravel","Race","engine","wheels","tires","springs","gearbox","brakes","drive","race","startRace",
                "profile","resetHandling","response","highSpeed","grip","yaw","stability","drift","recovery"})
                if(tree.Q(key)==null)throw new Exception("Inspector missing "+key);
            if(build.handling.profile!=VehicleHandling.Profile.Arcade)throw new Exception("Expected Arcade default");
            UnityEngine.Object.DestroyImmediate(editor);
            build.parts=ClubHatchParts.Create(runs[0]);
            SessionState.SetBool(KeyName,true);
            Watch();
            ClubHatchDrive.Start(build);
        }
        static void Tick(){
            try {
                if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Play mode timed out at test "+index);
                if(!EditorApplication.isPlaying)return;
                var game=Homecoming.ClubHatchSession;
                if(!game||!game.ClubHatchReady||game.ClubHatchBusy)return;
                if(index==runs.Length){
                    if(!game.ClubChecksDone)return;
                    if(!game.ClubChecksPassed||!inspectorPassed)throw new Exception("Check Inspector, road or steering results");
                    Debug.Log("CLUBCHECK PASS");
                    Finish(0);
                    return;
                }
                var parts=ClubHatchParts.Create(runs[index]);
                if(!driving){
                    if(!game.ClubHatchAvailable)throw new Exception("Hatch unavailable");
                    if(!game.ClubHatchMatches(parts))throw new Exception("Wrong fitted parts "+runs[index]);
                    var car=GameObject.Find("Club hatch · Test Drive");
                    if(!car)throw new Exception("Chassis inactive");
                    var row=parts.Preview();
                    var wheels=car.GetComponentsInChildren<WheelCollider>();
                    if(wheels.Length!=4||Mathf.Abs(car.GetComponent<Rigidbody>().mass-row.Mass)>.01f)
                        throw new Exception("Bad mass or number of wheels");
                    for(int i=0;i<4;i++)
                        if(Mathf.Abs(wheels[i].mass-row.WheelMass[i/2])>.01f||
                           Mathf.Abs(wheels[i].suspensionSpring.spring-row.Spring[i/2])>.1f)
                            throw new Exception("Bad wheel "+i);
                    var position=car.GetComponent<Rigidbody>().position;
                    if(index==0)start=position;
                    if(Vector3.Distance(start,position)>.5f)throw new Exception($"Different start {position} expected {start}");
                    if(keyboard==null){
                        // A batch Editor has no focused Game view. Leave the project settings alone.
                        previousSettings=InputSystem.settings;
                        var settings=UnityEngine.Object.Instantiate(previousSettings);
                        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                        InputSystem.settings=settings;
                        keyboard=InputSystem.AddDevice<Keyboard>();
                        oldDelta=Time.captureDeltaTime;
                        Time.captureDeltaTime=.05f;
                    }
                    driving=true;
                    pressed=false;
                    began=Time.fixedTime;
                    peak=0;
                    Debug.Log("CLUBCHECK settling "+runs[index]+" at "+position);
                    return;
                }
                if(!pressed){
                    if(Time.fixedTime-began<1)return;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
                    pressed=true;
                    began=-1;
                    return;
                }
                if(began<0){
                    if(!game.ClubHatchAccelerating)return;
                    began=Time.fixedTime;
                }
                peak=Mathf.Max(peak,game.ClubHatchSpeed);
                if(Time.fixedTime-began<3)return;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Debug.Log($"CLUBCHECK {runs[index]} 3s peak {peak:F2} mph");
                if(!game.ClubHatchMatches(parts))throw new Exception("Changed parts during drive");
                if(peak<5)throw new Exception("No acceleration through W");
                if(index==0){
                    var body=GameObject.Find("Club hatch · Test Drive").GetComponent<Rigidbody>();
                    var wheels=body.GetComponentsInChildren<WheelCollider>();
                    if(!game.UsingNativeWheels||wheels[0].motorTorque<=0||wheels[2].motorTorque!=0||
                        wheels[0].sidewaysFriction.stiffness<=0||wheels[0].forwardFriction.stiffness<=0)
                        throw new Exception("Expected native front-wheel drive");
                    var build=ClubHatchBuild.Current();
                    var editor=Editor.CreateEditor(build);
                    var tree=editor.CreateInspectorGUI();
                    // Detached UI Toolkit controls suppress change events.
                    var window=CreateInstance<ClubHatchCheck>();
                    window.ShowUtility();
                    window.rootVisualElement.Add(tree);
                    var profile=tree.Q<EnumField>("profile");
                    var grip=tree.Q<SliderInt>("grip");
                    var pos=body.position;
                    var velocity=body.linearVelocity;
                    profile.value=VehicleHandling.Profile.Street;
                    grip.value=95;
                    inspectorPassed=game.HandlingProfile==VehicleHandling.Profile.Street&&build.handling.Active.grip==95;
                    Debug.Log($"CLUBCHECK panel {tree.panel!=null} live {game.HandlingProfile} grip {build.handling.Active.grip}");
                    profile.value=VehicleHandling.Profile.Arcade;
                    inspectorPassed&=grip.value==80&&game.HandlingProfile==VehicleHandling.Profile.Arcade&&
                        body.position==pos&&body.linearVelocity==velocity&&!game.ClubHatchBusy;
                    profile.value=VehicleHandling.Profile.Street;
                    inspectorPassed&=grip.value==95;
                    profile.value=VehicleHandling.Profile.Arcade;
                    window.Close();
                    UnityEngine.Object.DestroyImmediate(editor);
                    Debug.Log($"CLUBCHECK native FWD and live Inspector switch at speed {inspectorPassed}");
                }
                driving=false;
                index++;
                if(index==runs.Length){
                    if(VehicleTables.Hatchback.WheelMass[0]!=18f||Mathf.Abs(VehicleTables.Hatchback.Spring[0]-34407.6f)>.1f)
                        throw new Exception("Shared stock table changed");
                    deadline=EditorApplication.timeSinceStartup+900;
                    game.ClubRoadChecks();
                    return;
                }
                game.ClubHatchRestart(ClubHatchParts.Create(runs[index]));
            } catch(Exception e){Debug.LogException(e);Finish(2);}
        }
        static void Finish(int result){
            EditorApplication.update-=Tick;
            SessionState.EraseBool(KeyName);
            if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
            if(previousSettings){
                Time.captureDeltaTime=oldDelta;
                InputSystem.settings=previousSettings;
            }
            EditorApplication.Exit(result);
        }
    }
}
