#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEditor;
using UnityEngine;

namespace Amherst
{
    // Part choices are independent of the live car. The shop owns all the existing
    // upgrade math. Never write to a shared VehicleTable or an array on its shallow copy.
    [Serializable]
    public sealed class ClubHatchParts
    {
        public enum Engine {
            [InspectorName("55.5 kW · 6200 rpm")] Standard=0,
            [InspectorName("108.5 kW · 6700 rpm")] HighOutput=1,
            [InspectorName("230.1 kW · 6000 rpm")] Competition=2
        }
        public enum Tune { Stock, Stage1, Stage2, Stage3 }
        public enum Brakes { Stock, Sport }
        public enum Tires { Street, Sport, Mud }
        public enum Wheels { Factory, Lightweight, Reinforced }
        public enum Gearbox { Standard, QuickShift }
        public enum Springs { Normal, Soft, Stiff }
        public enum Height { Stock, Raise4cm, Raise8cm, Lower2cm, Lower5cm }
        public enum Finish { Garnet, MidnightBlue, Pearl, Graphite, Amber, Pine }
        public enum Preset { Daily, Sport, Gravel, Race }

        public Engine engine;
        public Tune tune;
        public bool turbo;
        public Gearbox gearbox;
        public Brakes brakes;
        public Wheels wheels;
        public Tires tires;
        public Springs springs;
        public Height height;
        public bool lightened;
        public Finish paint;

        public static ClubHatchParts Create(Preset preset) => preset switch {
            Preset.Race => new ClubHatchParts {
                engine=Engine.Competition, tune=Tune.Stage2, turbo=true, lightened=true,
                wheels=Wheels.Lightweight, tires=Tires.Sport, brakes=Brakes.Sport,
                gearbox=Gearbox.QuickShift, springs=Springs.Stiff, height=Height.Lower2cm, paint=Finish.Pearl
            },
            Preset.Sport => new ClubHatchParts {
                engine=Engine.HighOutput, tune=Tune.Stage1, wheels=Wheels.Lightweight, tires=Tires.Sport,
                brakes=Brakes.Sport, gearbox=Gearbox.QuickShift, springs=Springs.Stiff,
                height=Height.Lower2cm, paint=Finish.MidnightBlue
            },
            Preset.Gravel => new ClubHatchParts {
                tune=Tune.Stage1, wheels=Wheels.Reinforced, tires=Tires.Mud,
                springs=Springs.Soft, height=Height.Raise4cm, paint=Finish.Amber
            },
            _ => new ClubHatchParts()
        };

        public Car20 GarageRecord() => new Car20 {
            own=3, engine=(int)tune, turbo=turbo?1:0, brakes=(int)brakes, tires=(int)tires,
            box=(int)gearbox, weight=lightened?1:0, height=(int)height, stiff=(int)springs
        };

        public VehicleTable Preview() {
            var record=GarageRecord();
            var row=Upgrades20.Apply(VehicleTables.Hatchback,record);
            FitParts(row,record);
            return row;
        }

        // The engines are power profiles. The Club keeps its transaxle, gearing,
        // wheel positions and outside tire diameter. Wheel packages change rotating mass.
        internal void FitParts(VehicleTable row,Car20 record) {
            if(engine!=Engine.Standard){
                var donor=engine==Engine.Competition?VehicleTables.Muscle:VehicleTables.Sedan;
                float power=Upgrades20.Power(record);
                row.Power=donor.Power*power;
                row.Torque=donor.Torque*power;
                row.Idle=donor.Idle;
                row.Redline=donor.Redline;
                row.CruiseUp=donor.CruiseUp;
                row.Peak=donor.Peak;
                row.PeakAt=donor.PeakAt;
                row.Fall=donor.Fall;
                row.Launch=donor.Launch;
                row.Coast=donor.Coast;
            }
            if(wheels==Wheels.Factory)return;
            float delta=wheels==Wheels.Lightweight?-3f:3f;
            var stock=VehicleTables.Hatchback.WheelMass;
            row.WheelMass=new[]{stock[0]+delta,stock[1]+delta};
            row.Mass+=4*delta;
        }
    }

    // Only the batch driver injects test inputs. Normal driving uses the game actions.
    [DefaultExecutionOrder(-110)]
    public sealed class ClubHatchProbe : MonoBehaviour
    {
        internal Homecoming game;
        void FixedUpdate()=>game.ClubCheckInput();
        void LateUpdate()=>game.ClubRestoreRoad();
    }

    // The one-shot request is consumed before Homecoming.Start. A normal press of
    // Play leaves the selected driver, garage, recorder and opening alone.
    public sealed partial class Homecoming
    {
        public const string ClubHandlingRequest="Amherst.ClubHatch.Handling";
        VehicleHandling clubHandling;
        public float ClubYaw=>chassis?Vector3.Dot(chassis.angularVelocity,chassis.rotation*Vector3.up)*Mathf.Rad2Deg:0;
        public float ClubSteer=>steerDegrees;
        public void ClubHatchTune(VehicleHandling handling){
            clubHandling=handling;
            VehicleApplyBuild();
        }
        partial void VehicleApplyBuild(){
            if(clubHandling!=null&&tune18Key==Cars18.Hatchback&&ClubHatchSession==this)ApplyHandling(clubHandling);
        }

        public const string ClubHatchRequest="Amherst.ClubHatch.Drive";
        public static Homecoming ClubHatchSession {get;private set;}
        public bool ClubHatchReady {get;private set;}
        public bool ClubHatchBusy {get;private set;}
        public float ClubHatchSpeed=>speed*2.236936f;
        public bool ClubHatchPaused=>ClubHatchSession==this&&page==3;
        public void ClubHatchResume(){
            if(!ClubHatchPaused||!ClubHatchReady)return;
            page=0;
            P1Resume();
        }
        public bool ClubHatchAccelerating=>GameOwnsInput&&throttle>0&&I1Held(Cmd.Forward);
        public bool ClubHatchMatches(ClubHatchParts parts) {
            var expected=parts.Preview();
            return ClubHatchApplied==JsonUtility.ToJson(parts)&&tune18!=null&&
                Mathf.Approximately(tune18.Power,expected.Power)&&Mathf.Approximately(tune18.Torque,expected.Torque)&&
                Mathf.Approximately(tune18.Brake,expected.Brake)&&Mathf.Approximately(tune18Gears.cut,expected.ShiftCut)&&
                Mathf.Approximately(tune18Gears.redline,expected.Redline)&&Mathf.Approximately(Upgrades20Lift,Upgrades20.Lift(parts.GarageRecord()))&&
                Upgrades20Current?.tires==(int)parts.tires&&enamel==(int)parts.paint;
        }
        public string ClubHatchApplied {get;private set;}
        public bool ClubHatchAvailable=>ClubHatchReady&&!ClubHatchBusy&&!street13Other&&OwnModel78==-1&&
            !loaned78&&!missions13Lent&&!openingOn&&!Switch30Flying&&!Coop16Runs&&!Bike29Riding&&
            !TriumphRiding&&!aboard14&&!Lake27Mounted&&!walking&&!RaceBusy23&&!Missions13OnJob&&!Side15Host.Score17Racing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ClubHatchStart() {
            ClubHatchSession=null;
            var request=SessionState.GetString(ClubHatchRequest,"");
            if(string.IsNullOrEmpty(request))return;
            SessionState.EraseString(ClubHatchRequest);
            var game=FindAnyObjectByType<Homecoming>();
            if(!game||Coop16ServerArgs()||Valley.Has("-coop16Host")||Valley.Has("-coop16Join")||Valley.Testing){
                Debug.LogError("Club hatch needs the single-player Amherst scene.");
                return;
            }
            // No progress from a test drive can reach the player's garage.
            U4Save=new ProgressFile(()=>null,U4Migrate,U4Validate,Debug.LogError);
            // Intro30Begin reads graphics before the game's first-run setup.
            // Use its hardware defaults only in an Editor without a graphics profile.
            if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null&&!PlayerPrefs.HasKey(Gfx15Save)){
                game.Gfx15Choose();
                game.Gfx15Store();
            }
            game.ride18Off=game.driveOff=true;
            ClubHatchSession=game;
            game.gameObject.AddComponent<ClubHatchProbe>().game=game;
            game.ClubHatchTune(JsonUtility.FromJson<VehicleHandling>(SessionState.GetString(Homecoming.ClubHandlingRequest,""))??new VehicleHandling());
            SessionState.EraseString(Homecoming.ClubHandlingRequest);
            game.StartCoroutine(game.ClubHatchBoot(JsonUtility.FromJson<ClubHatchParts>(request)));
        }

        IEnumerator ClubHatchBoot(ClubHatchParts parts) {
            // The loader yields after publishing the map and before reading progress.
            while(data==null){
                if(Intro30Playing)Intro30Done();
                yield return null;
            }
            var start=Destination(0);
            U4Save.Set(SaveKey,JsonUtility.ToJson(new Progress {
                x=start.position.x,z=start.position.y,heading=start.heading,goal=-1,
                day=true,opening=true,tourOff46=true,first46=(int)Start46.Free
            }));
            while(!ready)yield return null;
            if(active72)Uncover72();
            Switch30Pending=false;
            ClubHatchInstall(parts);
            ClubHatchReady=true;
        }

        public void ClubHatchRestart(ClubHatchParts parts) {
            if(ClubHatchSession!=this||!ClubHatchAvailable)return;
            // The Inspector remains editable while the destination streams in.
            var copy=JsonUtility.FromJson<ClubHatchParts>(JsonUtility.ToJson(parts));
            StartCoroutine(ClubHatchReturn(copy));
        }

        IEnumerator ClubHatchReturn(ClubHatchParts parts) {
            ClubHatchBusy=true;
            try {
                ParkPhysics();
                yield return PreparePlace31(Destination(0).position,"Club hatch");
                ClubHatchInstall(parts);
            } finally { ClubHatchBusy=false; }
        }

        void ClubHatchInstall(ClubHatchParts parts) {
            ParkPhysics();
            var record=parts.GarageRecord();
            // Scope the upgrades to the player's starter. Borrowed cars and traffic
            // still resolve their own garage records.
            Upgrades20Book.cars.RemoveAll(c=>c.own==record.own);
            Upgrades20Book.cars.Add(record);
            upgrades20Fitted=record;
            lean20Row=manual20Row=null;
            SelectOwn78(-1,(int)parts.paint);
            TitleFor124(OwnModel78).paint=(int)parts.paint;
            if(!Upgrades20.On||tune18Key!=Cars18.Hatchback||tune18==upgrades20From)
                throw new InvalidOperationException("Club hatch did not receive a private garage tune.");
            parts.FitParts(tune18,record);
            chassis.name="Club hatch · Test Drive";
            chassis.mass=tune18.Mass;
            for(int i=0;i<4;i++)tires[i].mass=tune18.WheelMass[i>>1];
            tune18Gears.idle=tune18.Idle;
            tune18Gears.redline=tune18.Redline;
            tune18Gears.cruiseUp=tune18.CruiseUp;
            tune18Gears.peak=tune18.Peak;
            tune18Gears.peakAt=tune18.PeakAt;
            tune18Gears.fall=tune18.Fall;
            tune18Gears.launch=tune18.Launch;
            Tune18Weigh();
            Jump(0);
            ClubFreshStart();
            P1Resume();
            Engage();
            ClubHatchApplied=JsonUtility.ToJson(parts);
            Tell("Club hatch  /  "+parts.tires+" tires  /  "+(tune18.Power/1000).ToString("0.0")+" kW",3);
            Debug.Log($"AMHERST Club hatch ready  {tune18.Power/1000:F1} kW  {chassis.mass:F1} kg  {tires[0].mass} kg/wheel  {parts.tires}  {parts.springs}");
        }
        // Only reset this sandbox car at the grid or when fitting parts. A live
        // handling change must never repair damage, shift gear or reset speed.
        void ClubFreshStart(){
            Wreck31Forget(Wreck31Active);
            Wreck31Mend();
            throttle=demand=reverseDelay=p1MenuBrake=footDrive21=travel78=0;
            gear=1;
            shiftCut=0;
            braking=false;
        }
    }
}
#endif
