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
    [CreateAssetMenu(menuName="Amherst/Vehicle Build",fileName="Vehicle Build")]
    public sealed class ClubHatchBuild : ScriptableObject
    {
        public ClubHatchParts parts=new ClubHatchParts();
        public VehicleHandling handling=new VehicleHandling();
        const string Draft="Amherst.ClubHatch.Draft";
        const string Last="Amherst.ClubHatch.Asset";
        const string Selected="Amherst.Garage.Model";
        static readonly System.Collections.Generic.Dictionary<ClubHatchParts.Model,ClubHatchBuild> drafts=new();
        static string DraftKey(ClubHatchParts.Model model)=>model==ClubHatchParts.Model.ClubHatch?Draft:Draft+"."+model;

        public static ClubHatchBuild Current(){
            var path=AssetDatabase.GUIDToAssetPath(SessionState.GetString(Last,""));
            if(!string.IsNullOrEmpty(path)){
                var saved=AssetDatabase.LoadAssetAtPath<ClubHatchBuild>(path);
                if(saved)return saved;
            }
            return ForModel((ClubHatchParts.Model)SessionState.GetInt(Selected,0));
        }

        // Independent, session-scoped drafts. Saved assets keep their original script GUID.
        internal static ClubHatchBuild ForModel(ClubHatchParts.Model model){
            if(drafts.TryGetValue(model,out var cached)&&cached)return cached;
            var draft=CreateInstance<ClubHatchBuild>();
            draft.hideFlags=HideFlags.DontSave;
            string key=DraftKey(model);
            var json=SessionState.GetString(key,"");
            if(json.Length==0&&model==ClubHatchParts.Model.ClubHatch){
                var args=System.Environment.GetCommandLineArgs();
                int index=System.Array.IndexOf(args,"-clubHatchParts");
                if(index>=0&&index+1<args.Length)json=args[index+1];
            }
            if(json.Length>0)draft.parts=JsonUtility.FromJson<ClubHatchParts>(json);
            draft.parts.model=model;
            draft.name=draft.parts.Label;
            var tunes=SessionState.GetString(key+".Handling","");
            if(tunes.Length>0)draft.handling=JsonUtility.FromJson<VehicleHandling>(tunes);
            drafts[model]=draft;
            return draft;
        }

        [MenuItem("Amherst/Vehicle Garage",false,9)]
        public static void Garage()=>ShowBuild(Current());

        [MenuItem("Amherst/Club Hatch",false,10)]
        public static void Open(){
            var last=Current();
            ShowBuild(last.parts.model==ClubHatchParts.Model.ClubHatch?last:ForModel(ClubHatchParts.Model.ClubHatch));
        }

        static void ShowBuild(ClubHatchBuild build){
            EditorUtility.FocusProjectWindow();
            EditorApplication.ExecuteMenuItem("Window/General/Inspector");
            build.Remember();
            Selection.activeObject=build;
        }

        internal void Remember(){
            string path=AssetDatabase.GetAssetPath(this);
            SessionState.SetString(Last,string.IsNullOrEmpty(path)?"":AssetDatabase.AssetPathToGUID(path));
            SessionState.SetInt(Selected,(int)parts.model);
            if(string.IsNullOrEmpty(path)){
                var key=DraftKey(parts.model);
                SessionState.SetString(key,JsonUtility.ToJson(parts));
                SessionState.SetString(key+".Handling",JsonUtility.ToJson(handling));
            }
        }

        internal void SaveCopy(){
            string path=EditorUtility.SaveFilePanelInProject("Save vehicle build",name,"asset",
                "Choose a new name for this build.","Assets/Editor");
            if(path.Length==0)return;
            var copy=Instantiate(this);
            copy.name=System.IO.Path.GetFileNameWithoutExtension(path);
            copy.hideFlags=HideFlags.None;
            path=AssetDatabase.GenerateUniqueAssetPath(path);
            AssetDatabase.CreateAsset(copy,path);
            AssetDatabase.SaveAssetIfDirty(copy);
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
            var vehicle=new EnumField("Vehicle",build.parts.model){name="vehicle",
                tooltip="Switch to another car’s draft. Select a saved build in the Project window to edit it."};
            root.Add(vehicle);
            vehicle.RegisterValueChangedCallback(evt=>{
                var next=ClubHatchBuild.ForModel((ClubHatchParts.Model)evt.newValue);
                build.Remember();
                next.Remember();
                vehicle.SetValueWithoutNotify(build.parts.model);
                Selection.activeObject=next;
            });
            var stock=new ClubHatchParts{model=build.parts.model}.Preview();
            string driveType=stock.Drive[0]<=0?"Rear-wheel drive":stock.Drive[1]<=0?"Front-wheel drive":"All-wheel drive";
            Title(build.parts.Label+"   /   Factory "+driveType.ToLowerInvariant());
            var draftLabel=new Label(EditorUtility.IsPersistent(build)?"Saved build  ·  "+build.name:
                "Session draft  ·  Save a copy to keep it after closing Unity.");
            draftLabel.style.whiteSpace=WhiteSpace.Normal;
            root.Add(draftLabel);
            var live=new Label{name="live"};
            var resume=new Button(()=>{
                if(Homecoming.ClubHatchSession&&EditorApplication.ExecuteMenuItem("Window/General/Game"))
                    Homecoming.ClubHatchSession.ClubHatchResume();
            }){text="Resume in Game",name="resumeDrive"};
            var specs=new Label{name="figures"};
            var drive=new Button(()=>{
                if(!EditorApplication.isPlaying)ClubHatchDrive.Start(build);
                else if(Homecoming.ClubHatchSession)Homecoming.ClubHatchSession.ClubHatchRestart(build.parts,build.handling);
            }){name="drive"};
            var stop=new Button(EditorApplication.ExitPlaymode){text="End test drive"};
            var locations=new PopupField<string>("Workshop",Homecoming.MechanicLocations(),0);
            var washes=new VisualElement();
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
            washes.style.flexDirection=FlexDirection.Row;
            for(int i=0;i<2;i++){
                int site=i;
                var wash=new Button(()=>Homecoming.ClubHatchSession?.GarageVisitWash(site)){
                    text=i==0?"Valley wash":"Riverbend wash",name="wash"+site,
                    tooltip="Restart on the wash approach with a dirty car. Drive to the center and use Interact."};
                wash.style.flexGrow=1;
                washes.Add(wash);
            }
            root.Add(locations);
            var service=new Button(()=>Homecoming.ClubHatchSession?.GarageVisitMechanic(locations.index)){
                text="Mechanic",name="mechanic",tooltip="Restart outside the selected shop with test damage and $1,200 in the temporary wallet. Pull into the open bay."};
            service.style.flexGrow=1;
            washes.Add(service);
            root.Add(washes);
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
            Field("drivetrain","Drivetrain");
            Field("wheels","Wheel mass");
            Field("tires","Tire compound");
            Field("brakes","Brakes");
            Field("springs","Suspension");
            Field("height","Ride height");
            Field("lightened","Weight reduction");
            Field("massPercent","Body mass change (%)");
            Field("centerHeight","Center of mass shift (cm)");
            if(!Rally21.Is(build.parts.Key))Field("paint","Paint");
            else mechanical.Add(new Label("Rally livery stays with the loan car."));
            specs.style.whiteSpace=WhiteSpace.Normal;
            mechanical.Add(specs);
            mechanical.Add(new Button(()=>Change("Restore stock setup",()=>{
                build.parts=new ClubHatchParts{model=build.parts.model};
                build.handling=new VehicleHandling();
            })){name="restoreStock",text="Restore stock parts & handling"});
            if(EditorUtility.IsPersistent(build))
                root.Add(new Button(()=>AssetDatabase.SaveAssetIfDirty(build)){text="Save changes",name="saveChanges"});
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
                    var model=build.parts.model;
                    build.parts=ClubHatchParts.Create(pick);
                    build.parts.model=model;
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
                if(game&&ClubHatchDrive.Requested&&game.GarageDriving(build.parts))game.ClubHatchTune(build.handling);
                build.Remember();
                fingerprint=JsonUtility.ToJson(build.parts);
                var row=build.parts.Preview();
                var record=build.parts.GarageRecord();
                float road=Upgrades20.Grip(record,Drive10Surface.Asphalt);
                float gravel=Upgrades20.Grip(record,Drive10Surface.Gravel);
                string power=row.Power>0?$"{row.Power/1000:F1} kW cap":"No power cap";
                float front=100*row.Drive[0]/(row.Drive[0]+row.Drive[1]);
                specs.text=$"Torque split F/R   {front:F0}% / {100-front:F0}%\n"+
                    $"{power}   ·   {row.Torque:F0} Nm drive torque   ·   {row.Mass:F0} kg\n"+
                    $"Wheel mass F/R   {row.WheelMass[0]:F1} / {row.WheelMass[1]:F1} kg\n"+
                    $"Springs F/R   {row.Spring[0]/1000:F1} / {row.Spring[1]/1000:F1} kN/m\n"+
                    $"Grip vs street   {road:F2}× asphalt   {gravel:F2}× gravel\n"+
                    $"Shift cut   {Homecoming.GarageCut(build.parts)*1000:F0} ms   ·   Requested lift   {Upgrades20.Lift(record)*100:F0} cm";
                Status();
            }
            void Status(){
                bool active=ClubHatchDrive.Requested;
                var session=Homecoming.ClubHatchSession;
                bool ready=active&&session&&session.ClubHatchReady;
                bool fitted=ready&&session.GarageDriving(build.parts)&&session.ClubHatchApplied==fingerprint;
                races.style.display=ready?DisplayStyle.Flex:DisplayStyle.None;
                clearRoad.style.display=races.style.display;
                locations.style.display=washes.style.display=races.style.display;
                washes.SetEnabled(fitted&&session.ClubHatchAvailable);
                clearRoad.SetEnabled(ready&&session.ClubRaceAvailable);
                race.SetEnabled(fitted&&session.ClubRaceAvailable);
                resume.style.display=ready&&session.ClubHatchPaused?DisplayStyle.Flex:DisplayStyle.None;
                live.text=ready&&!session.GarageDriving(build.parts)?"Different vehicle selected. Apply to switch.":ready&&session.UsingNativeWheels?
                    $"Live   ·   {session.ClubHatchSpeed:F0} mph   ·   Steer {session.ClubSteer:F1}°   ·   Yaw {session.ClubYaw:F1}°/s":
                    "Handling changes apply live during a test drive.";
                drive.text=!active?"Test drive":ready&&!session.GarageDriving(build.parts)?"Switch car & restart":"Apply parts & restart";
                drive.SetEnabled(active?ready&&session.ClubHatchAvailable:
                    !EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling);
                stop.style.display=active?DisplayStyle.Flex:DisplayStyle.None;
                status.text=!active?(EditorApplication.isPlaying?"Stop normal Play mode to test a build.":
                    "Starts in Amherst with temporary progress. Wheel packages keep the original rim mesh and tire diameter."):
                    !ready?"Loading Amherst…":session.ClubHatchBusy?"Loading start…":
                    !session.ClubHatchAvailable?"Return to free drive to apply changes.":
                    (fitted?"Handling applies live. Parts require a restart.":"Vehicle or parts pending. Apply to restart.")+
                    "\nClick Game and resume. WASD drives, Space handbrakes.";
            }
            root.TrackSerializedObjectValue(serializedObject,_=>Refresh());
            root.schedule.Execute(Status).Every(200);
            Refresh();
            return root;
        }
    }
}
