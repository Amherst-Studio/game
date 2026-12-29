using Amherst;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace AmherstEditor
{
    // The working copy is deliberately separate from any scene or player profile.
    // Save As creates an ordinary Unity asset for a variation worth keeping.
    [CreateAssetMenu(menuName="Amherst/Club Hatch Build",fileName="Club Hatch")]
    public sealed class ClubHatchBuild : ScriptableObject
    {
        public ClubHatchParts parts=new ClubHatchParts();
        public VehicleHandling handling=new VehicleHandling();
        const string Draft="Amherst.ClubHatch.Draft";
        const string Last="Amherst.ClubHatch.Asset";
        static ClubHatchBuild draft;

        public static ClubHatchBuild Current(){
            var path=AssetDatabase.GUIDToAssetPath(SessionState.GetString(Last,""));
            if(!string.IsNullOrEmpty(path)){
                var saved=AssetDatabase.LoadAssetAtPath<ClubHatchBuild>(path);
                if(saved)return saved;
            }
            if(!draft){
                draft=CreateInstance<ClubHatchBuild>();
                draft.name="Club Hatch";
                draft.hideFlags=HideFlags.DontSave;
                var json=SessionState.GetString(Draft,"");
                if(json.Length==0){
                    var args=System.Environment.GetCommandLineArgs();
                    int key=System.Array.IndexOf(args,"-clubHatchParts");
                    if(key>=0&&key+1<args.Length)json=args[key+1];
                }
                if(json.Length>0)draft.parts=JsonUtility.FromJson<ClubHatchParts>(json);
                var tunes=SessionState.GetString(Draft+".Handling","");
                if(tunes.Length>0)draft.handling=JsonUtility.FromJson<VehicleHandling>(tunes);
            }
            return draft;
        }

        [MenuItem("Amherst/Club Hatch",false,10)]
        public static void Open(){
            EditorUtility.FocusProjectWindow();
            EditorApplication.ExecuteMenuItem("Window/General/Inspector");
            Selection.activeObject=Current();
        }

        internal void Remember(){
            string path=AssetDatabase.GetAssetPath(this);
            SessionState.SetString(Last,string.IsNullOrEmpty(path)?"":AssetDatabase.AssetPathToGUID(path));
            if(string.IsNullOrEmpty(path)){
                SessionState.SetString(Draft,JsonUtility.ToJson(parts));
                SessionState.SetString(Draft+".Handling",JsonUtility.ToJson(handling));
            }
        }

        internal void SaveCopy(){
            string path=EditorUtility.SaveFilePanelInProject("Save a Club hatch variation",name,"asset",
                "Choose a new name for this build.","Assets/Editor");
            if(path.Length==0)return;
            var copy=Instantiate(this);
            copy.hideFlags=HideFlags.None;
            path=AssetDatabase.GenerateUniqueAssetPath(path);
            AssetDatabase.CreateAsset(copy,path);
            copy.Remember();
            Selection.activeObject=copy;
            EditorGUIUtility.PingObject(copy);
        }
    }

    [InitializeOnLoad]
    public static class ClubHatchDrive
    {
        const string Previous="Amherst.ClubHatch.PreviousScene";
        const string Active="Amherst.ClubHatch.Active";
        const string Scene="Assets/Amherst.unity";
        public static bool Requested=>SessionState.GetBool(Active,false);

        static ClubHatchDrive(){
            EditorApplication.playModeStateChanged+=OnState;
        }

        public static void Start(ClubHatchBuild build){
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
            var scene=AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene);
            if(!scene){Debug.LogError("Missing "+Scene);return;}
            build.Remember();
            if(EditorUtility.IsPersistent(build))AssetDatabase.SaveAssetIfDirty(build);
            SessionState.SetString(Previous,AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(Active,true);
            SessionState.SetString(Homecoming.ClubHatchRequest,JsonUtility.ToJson(build.parts));
            SessionState.SetString(Homecoming.ClubHandlingRequest,JsonUtility.ToJson(build.handling));
            EditorSceneManager.playModeStartScene=scene;
            EditorApplication.EnterPlaymode();
        }

        static void OnState(PlayModeStateChange state){
            if(!Requested)return;
            if(state==PlayModeStateChange.EnteredPlayMode||state==PlayModeStateChange.EnteredEditMode){
                var old=SessionState.GetString(Previous,"");
                EditorSceneManager.playModeStartScene=old.Length==0?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(old);
                EditorApplication.delayCall+=SelectBuild;
            }
            if(state==PlayModeStateChange.EnteredPlayMode)EditorApplication.update+=SelectWhenReady;
            if(state==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=SelectWhenReady;
            if(state==PlayModeStateChange.EnteredEditMode){
                SessionState.EraseString(Previous);
                SessionState.EraseBool(Active);
                SessionState.EraseString(Homecoming.ClubHatchRequest);
                SessionState.EraseString(Homecoming.ClubHandlingRequest);
            }
        }

        // Changing scenes can clear the Inspector after EnteredPlayMode. Rebind
        // once when the car is ready without taking keyboard focus from Game.
        static void SelectWhenReady(){
            var game=Homecoming.ClubHatchSession;
            if(!game||!game.ClubHatchReady)return;
            EditorApplication.update-=SelectWhenReady;
            if(!Selection.activeObject||Selection.activeObject is ClubHatchBuild)SelectBuild();
        }
        static void SelectBuild(){
            var build=ClubHatchBuild.Current();
            if(Selection.activeObject==build)Selection.activeObject=null;
            Selection.activeObject=build;
        }
    }

    [CustomEditor(typeof(ClubHatchBuild))]
    public sealed class ClubHatchInspector : Editor
    {
        public override VisualElement CreateInspectorGUI(){
            var build=(ClubHatchBuild)target;
            var root=new VisualElement();
            string fingerprint="";
            root.style.paddingTop=4;
            void Title(string text){
                var title=new Label(text);
                title.style.unityFontStyleAndWeight=FontStyle.Bold;
                title.style.marginTop=8;
                title.style.marginBottom=3;
                root.Add(title);
            }
            Title("Club hatch    /    Front-wheel drive");
            var live=new Label{name="live"};
            var resume=new Button(()=>{
                if(Homecoming.ClubHatchSession&&EditorApplication.ExecuteMenuItem("Window/General/Game"))
                    Homecoming.ClubHatchSession.ClubHatchResume();
            }){text="Resume in Game",name="resumeDrive"};
            var specs=new Label{name="figures"};
            var drive=new Button(()=>{
                if(!EditorApplication.isPlaying)ClubHatchDrive.Start(build);
                else if(Homecoming.ClubHatchSession)Homecoming.ClubHatchSession.ClubHatchRestart(build.parts);
            }){name="drive"};
            var stop=new Button(EditorApplication.ExitPlaymode){text="End test drive"};
            var races=new VisualElement();
            races.style.flexDirection=FlexDirection.Row;
            var clearRoad=new Toggle("Civilian traffic"){value=true,name="traffic",tooltip="Uncheck to isolate handling for this race. Rivals and parked cars remain."};
            var select=new DropdownField(new System.Collections.Generic.List<string>(Side15Host.ClubCourses()),5){name="race"};
            select.style.flexGrow=1;
            races.Add(select);
            var race=new Button(()=>{
                if(!Homecoming.ClubHatchSession)return;
                EditorApplication.ExecuteMenuItem("Window/General/Game");
                Homecoming.ClubHatchSession.ClubEnterRace(select.index,!clearRoad.value);
            }){text="Start race",name="startRace",tooltip="Take the current car to the start with three rivals"};
            races.Add(race);
            var status=new HelpBox("",HelpBoxMessageType.Info);
            var rowControls=new VisualElement();
            rowControls.style.flexDirection=FlexDirection.Row;
            root.Add(rowControls);
            var profile=new EnumField("Handling",build.handling.profile){name="profile"};
            profile.labelElement.style.minWidth=64;
            profile.labelElement.style.width=64;
            profile.style.flexGrow=1;
            rowControls.Add(profile);
            void Change(string description,System.Action edit){
                Undo.RecordObject(build,description);
                edit();
                EditorUtility.SetDirty(build);
                serializedObject.Update();
                Refresh();
            }
            var sliders=new System.Collections.Generic.List<SliderInt>();
            profile.RegisterValueChangedCallback(evt=>Change("Switch handling",()=>build.handling.profile=(VehicleHandling.Profile)evt.newValue));
            rowControls.Add(new Button(()=>Change("Reset handling",()=>{
                var h=build.handling;
                h.tunes[(int)h.profile]=VehicleHandling.Defaults(h.profile);
            })){text="Reset",name="resetHandling",tooltip="Restore this profile's factory settings"});
            void Slider(string key,string label,string help){
                var field=new SliderInt(label,0,100){name=key,showInputField=true,tooltip=help};
                field.labelElement.style.minWidth=121;
                field.labelElement.style.width=121;
                field.style.marginTop=3;
                field.RegisterValueChangedCallback(evt=>{
                    var tune=serializedObject.FindProperty("handling.tunes").GetArrayElementAtIndex((int)build.handling.profile);
                    tune.FindPropertyRelative(key).intValue=Mathf.Clamp(evt.newValue,0,100);
                    serializedObject.ApplyModifiedProperties();
                    Refresh();
                });
                root.Add(field);
                sliders.Add(field);
            }
            Slider("response","Steering response","How quickly the front wheels turn and return to center.");
            Slider("highSpeed","High-speed steering","More steering angle above 16 mph. Full effect from 51 mph.");
            Slider("grip","Cornering grip","Tire friction on all four wheels. Raise this if the car runs wide.");
            Slider("yaw","Yaw assist","Helps the nose turn into the corner while the tires are grounded.");
            Slider("stability","Stability assist","Catches excessive sideways sliding and settles the car on release.");
            Slider("drift","Drift tendency","Loosens the rear tires under hard steering and handbraking.");
            Slider("recovery","Drift recovery","How quickly rear grip returns as you release the slide.");
            live.style.marginTop=6;
            live.style.marginBottom=6;
            live.style.whiteSpace=WhiteSpace.Normal;
            root.Add(live);
            root.Add(resume);
            root.Add(races);
            root.Add(clearRoad);
            var mechanical=new Foldout{text="Parts and setup",value=!ClubHatchDrive.Requested};
            root.Add(mechanical);
            void Field(string key,string label){
                mechanical.Add(new PropertyField(serializedObject.FindProperty("parts."+key),label){name=key});
            }
            var presets=new VisualElement();
            presets.style.flexDirection=FlexDirection.Row;
            mechanical.Add(presets);
            Field("engine","Base engine");
            Field("tune","Tune");
            Field("turbo","Turbo");
            Field("gearbox","Gearbox");
            Field("wheels","Wheel mass");
            Field("tires","Tire compound");
            Field("brakes","Brakes");
            Field("springs","Suspension");
            Field("height","Ride height");
            Field("lightened","Weight reduction");
            Field("paint","Paint");
            specs.style.whiteSpace=WhiteSpace.Normal;
            mechanical.Add(specs);
            var save=new Button(build.SaveCopy){text="Save as new build…"};
            save.style.marginTop=8;
            root.Add(save);
            drive.style.height=32;
            drive.style.unityFontStyleAndWeight=FontStyle.Bold;
            drive.style.backgroundColor=new Color(.04f,.37f,.32f);
            drive.style.color=Color.white;
            root.Add(drive);
            root.Add(stop);
            root.Add(status);

            foreach(ClubHatchParts.Preset pick in System.Enum.GetValues(typeof(ClubHatchParts.Preset))){
                var button=new Button(()=>{
                    Undo.RecordObject(build,"Fit "+pick+" parts");
                    build.parts=ClubHatchParts.Create(pick);
                    EditorUtility.SetDirty(build);
                    serializedObject.Update();
                    Refresh();
                }){text=pick.ToString(),name=pick.ToString()};
                button.style.flexGrow=1;
                button.style.height=24;
                presets.Add(button);
            }

            void Refresh(){
                profile.SetValueWithoutNotify(build.handling.profile);
                var values=serializedObject.FindProperty("handling.tunes").GetArrayElementAtIndex((int)build.handling.profile);
                foreach(var slider in sliders)slider.SetValueWithoutNotify(values.FindPropertyRelative(slider.name).intValue);
                var game=Homecoming.ClubHatchSession;
                if(game&&ClubHatchDrive.Requested)game.ClubHatchTune(build.handling);
                build.Remember();
                fingerprint=JsonUtility.ToJson(build.parts);
                var row=build.parts.Preview();
                var record=build.parts.GarageRecord();
                float road=Upgrades20.Grip(record,Drive10Surface.Asphalt);
                float gravel=Upgrades20.Grip(record,Drive10Surface.Gravel);
                specs.text=$"{row.Power/1000:F1} kW cap   ·   {row.Mass:F0} kg   ·   {row.WheelMass[0]:F0} kg/wheel\n"+
                    $"Springs F/R   {row.Spring[0]/1000:F1} / {row.Spring[1]/1000:F1} kN/m\n"+
                    $"Grip vs street   {road:F2}× asphalt   {gravel:F2}× gravel\n"+
                    $"Shift cut   {row.ShiftCut*1000:F0} ms   ·   Lift   {Upgrades20.Lift(record)*100:F0} cm";
                Status();
            }
            void Status(){
                bool active=ClubHatchDrive.Requested;
                var session=Homecoming.ClubHatchSession;
                bool ready=active&&session&&session.ClubHatchReady;
                races.style.display=ready?DisplayStyle.Flex:DisplayStyle.None;
                clearRoad.style.display=races.style.display;
                clearRoad.SetEnabled(ready&&session.ClubRaceAvailable);
                race.SetEnabled(ready&&session.ClubRaceAvailable&&session.ClubHatchApplied==fingerprint);
                resume.style.display=ready&&session.ClubHatchPaused?DisplayStyle.Flex:DisplayStyle.None;
                live.text=ready&&session.UsingNativeWheels?
                    $"Live   ·   {session.ClubHatchSpeed:F0} mph   ·   Steer {session.ClubSteer:F1}°   ·   Yaw {session.ClubYaw:F1}°/s":
                    "Handling changes apply live during a test drive.";
                drive.text=active?"Apply parts & restart":"Test drive";
                drive.SetEnabled(active?ready&&session.ClubHatchAvailable:
                    !EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling);
                stop.style.display=active?DisplayStyle.Flex:DisplayStyle.None;
                status.text=!active?(EditorApplication.isPlaying?"Stop normal Play mode to test a build.":
                    "Starts in Amherst with temporary progress. Wheel packages keep the original rim mesh and tire diameter."):
                    !ready?"Loading Amherst…":session.ClubHatchBusy?"Loading start…":
                    !session.ClubHatchAvailable?"Return to the Club hatch in free drive to apply changes.":
                    (session.ClubHatchApplied==fingerprint?"Only parts require a restart.":"Parts pending. Apply to restart.")+
                    "\nClick Game and resume. WASD drives, Space handbrakes.";
            }
            root.TrackSerializedObjectValue(serializedObject,_=>Refresh());
            root.schedule.Execute(Status).Every(200);
            Refresh();
            return root;
        }
    }
}
