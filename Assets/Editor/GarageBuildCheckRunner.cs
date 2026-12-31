using System;
using System.Collections.Generic;
using Amherst;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace AmherstEditor
{
    // A real Inspector panel and keyboard in a disposable batch Editor.
    [InitializeOnLoad]
    public sealed class GarageBuildCheckRunner : EditorWindow
    {
        const string Session="Amherst.Check.Garage";
        static readonly ClubHatchParts.Model[] models=(ClubHatchParts.Model[])Enum.GetValues(typeof(ClubHatchParts.Model));
        static readonly HashSet<int> keys=new();
        enum Stage { Open, Settle, Drive, Grid, Leave }
        static Stage stage;
        static double deadline;
        static float began,peak;
        static int initialHits;
        static int index,pass;
        static GarageBuildCheckRunner window;
        static Editor editor;
        static VisualElement tree;
        static ClubHatchBuild build;
        static Keyboard keyboard;
        static InputSettings previous;
        static GarageBuildCheckRunner(){
            if(SessionState.GetBool(Session,false))Watch();
        }
        static void Watch(){
            deadline=EditorApplication.timeSinceStartup+900;
            EditorApplication.update-=Tick;
            EditorApplication.update+=Tick;
        }
        public static void Run(){
            if(!Application.isBatchMode)throw new InvalidOperationException("Run in a batch Editor.");
            SessionState.SetBool(Session,true);
            Watch();
            ClubHatchDrive.Start(ClubHatchBuild.ForModel(models[0]));
        }
        static void Panel(ClubHatchBuild selected){
            window.rootVisualElement.Clear();
            if(editor)DestroyImmediate(editor);
            build=selected;
            editor=Editor.CreateEditor(build);
            tree=editor.CreateInspectorGUI();
            window.rootVisualElement.Add(tree);
            tree.Bind(editor.serializedObject);
        }
        static void Press(string name){
            var button=tree.Q<Button>(name);
            if(button==null||!button.enabledInHierarchy)throw new Exception("Disabled "+name);
            using var evt=NavigationSubmitEvent.GetPooled();
            evt.target=button;
            button.SendEvent(evt);
        }
        static void Tick(){
            try {
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException($"Garage stalled at {index}/{pass} {stage}");
                if(!EditorApplication.isPlaying)return;
                var game=Homecoming.ClubHatchSession;
                if(!game||!game.ClubHatchReady||game.ClubHatchBusy)return;
                if(!window){
                    Time.captureDeltaTime=.05f;
                    previous=InputSystem.settings;
                    var settings=Instantiate(previous);
                    settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings=settings;
                    keyboard=InputSystem.AddDevice<Keyboard>();
                    window=CreateInstance<GarageBuildCheckRunner>();
                    window.ShowUtility();
                    Panel(ClubHatchBuild.Current());
                }
                if(stage==Stage.Open){
                    if(index==models.Length){
                        if(keys.Count!=18)throw new Exception("Missing fleet body");
                        Debug.Log("GARAGE PASS 18 stock, 18 swapped, 18 restored");
                        Finish(0);return;
                    }
                    if(index>0){
                        tree.Q<EnumField>("vehicle").value=models[index];
                        Panel(Selection.activeObject as ClubHatchBuild);
                    }
                    if(build.parts.model!=models[index]||!keys.Add(build.parts.Key))throw new Exception("Wrong draft");
                    Debug.Log($"GARAGE opening {build.parts.Label}");
                    Press("drive");
                    began=Time.fixedTime;stage=Stage.Settle;return;
                }
                if(stage==Stage.Settle){
                    if(Time.fixedTime-began<.65f)return;
                    game.GarageCheckBuild(build.parts,build.handling,pass!=1);
                    if(pass==2){
                        Debug.Log($"GARAGE restored {build.parts.Label}");
                        index++;pass=0;stage=Stage.Open;return;
                    }
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
                    peak=0;initialHits=game.GarageCheckImpacts;began=Time.fixedTime;stage=Stage.Drive;return;
                }
                if(stage==Stage.Drive){
                    if(game.ClubHatchAccelerating)peak=Mathf.Max(peak,game.ClubHatchSpeed);
                    if(Time.fixedTime-began<1.6f)return;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    var car=game.GarageCheckBuild(build.parts,build.handling,pass==0);
                    if(peak<2)throw new Exception("No acceleration "+build.parts.Label+" "+game.GarageCheckTelemetry());
                    var position=car.position;var velocity=car.linearVelocity;
                    var profile=tree.Q<EnumField>("profile");
                    var grip=tree.Q<SliderInt>("grip");
                    int saved=grip.value;
                    profile.value=VehicleHandling.Profile.Street;
                    grip.value=91;
                    game.GarageCheckBuild(build.parts,build.handling,false);
                    profile.value=VehicleHandling.Profile.Simulation;
                    if(game.HandlingProfile!=VehicleHandling.Profile.Simulation)throw new Exception("Simulation");
                    profile.value=VehicleHandling.Profile.Drift;
                    if(game.HandlingProfile!=VehicleHandling.Profile.Drift)throw new Exception("Drift");
                    profile.value=VehicleHandling.Profile.Street;
                    if(grip.value!=91)throw new Exception("Lost street slider");
                    profile.value=VehicleHandling.Profile.Arcade;
                    if(grip.value!=saved||car.position!=position||car.linearVelocity!=velocity)throw new Exception("Live edit reset vehicle");
                    Debug.Log($"GARAGE drive {build.parts.Label} pass={pass} peakMph={peak:F2} impacts={game.GarageCheckImpacts-initialHits} mass={car.mass:F1} live=OK");
                    if(pass==0){
                        Press("Race");
                        if(build.parts.engine!=ClubHatchParts.Engine.Competition||build.parts.model!=models[index])throw new Exception("Preset changed body");
                        var setup=editor.serializedObject;
                        setup.Update();
                        setup.FindProperty("parts.drivetrain").enumValueIndex=1+index%3;
                        setup.FindProperty("parts.massPercent").intValue=4;
                        setup.FindProperty("parts.centerHeight").intValue=-3;
                        setup.ApplyModifiedProperties();
                        // Exercise the same serialization Unity uses to restore Inspector builds.
                        build.Remember();
                        var copy=CreateInstance<ClubHatchBuild>();
                        EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(build),copy);
                        if(JsonUtility.ToJson(copy.parts)!=JsonUtility.ToJson(build.parts)||
                            JsonUtility.ToJson(copy.handling)!=JsonUtility.ToJson(build.handling))
                            throw new Exception("Lost settings for "+build.parts.Label);
                        DestroyImmediate(copy);
                        Press("drive");pass=1;stage=Stage.Settle;
                    }else{
                        if(!game.ClubRaceAvailable)throw new Exception("Race unavailable");
                        game.ClubEnterRace(5,false);
                        stage=Stage.Grid;
                    }
                    began=Time.fixedTime;return;
                }
                if(stage==Stage.Grid){
                    if(!game.GarageCheckGrid)throw new Exception("Missing traffic grid "+build.parts.Label);
                    game.GarageCheckBuild(build.parts,build.handling,false);
                    Debug.Log($"GARAGE grid {build.parts.Label} fitted=OK traffic=OK");
                    game.GarageEndCheckRace();
                    stage=Stage.Leave;began=Time.fixedTime;return;
                }
                if(Time.fixedTime-began<.5f)return;
                Press("restoreStock");Press("drive");
                pass=2;stage=Stage.Settle;began=Time.fixedTime;
            }catch(Exception ex){Debug.LogException(ex);Finish(2);}
        }
        static void Finish(int code){
            EditorApplication.update-=Tick;
            SessionState.EraseBool(Session);
            if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
            if(previous)InputSystem.settings=previous;
            if(window)window.Close();
            if(editor)DestroyImmediate(editor);
            EditorApplication.Exit(code);
        }
    }
}
