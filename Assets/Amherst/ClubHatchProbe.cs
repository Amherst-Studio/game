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
        // Keep zero as the original car for existing assets and -clubHatchParts JSON.
        public enum Model { ClubHatch, Coupe, Roadster, Muscle, Sedan, Sedan2, WhiteSedan, Wagon,
            Pickup, SUV, Van, Taxi, Police, Ambulance, BoxTruck, Pippin, Vetta, Quabbin }
        public Model model;
        public int Key=>model switch {
            Model.ClubHatch=>Cars18.Hatchback, Model.Coupe=>VehicleHandling.Coupe, Model.Roadster=>VehicleHandling.Roadster,
            Model.Muscle=>Cars18.Muscle, Model.Sedan=>Cars18.Sedan, Model.Sedan2=>Cars18.Sedan2,
            Model.WhiteSedan=>Cars18.WhiteSedan, Model.Wagon=>Cars18.Wagon, Model.Pickup=>Cars18.Pickup,
            Model.SUV=>Cars18.Suv, Model.Van=>Cars18.Van, Model.Taxi=>Cars18.Taxi, Model.Police=>Cars18.Police,
            Model.Ambulance=>Cars18.Ambulance, Model.BoxTruck=>Cars18.BoxTruck, Model.Pippin=>Rally21.Pippin,
            Model.Vetta=>Rally21.Vetta, Model.Quabbin=>Rally21.Quabbin,
            _=>throw new ArgumentOutOfRangeException(nameof(model))
        };
        public string Label=>ObjectNames.NicifyVariableName(model.ToString());
        internal int Slot=>Key switch {
            VehicleHandling.Coupe=>0,VehicleHandling.Roadster=>1,Cars18.Muscle=>2,Cars18.Hatchback=>3,_=>-1
        };
        public enum Engine {
            [InspectorName("Factory engine")] Standard=0,
            [InspectorName("108.5 kW · 6700 rpm")] HighOutput=1,
            [InspectorName("230.1 kW · 6000 rpm")] Competition=2,
            [InspectorName("55.5 kW · 6200 rpm")] Compact=3
        }
        public enum Drivetrain { Factory, FrontWheelDrive, RearWheelDrive, AllWheelDrive }
        public Drivetrain drivetrain;
        [Range(-15,20),Tooltip("Body mass and inertia adjustment before wheel packages, in percent.")]
        public int massPercent;
        [Range(-10,10),Tooltip("Vertical center of mass offset from this model’s stock height, in centimeters.")]
        public int centerHeight;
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
            own=Slot, type=Key, engine=(int)tune, turbo=turbo?1:0, brakes=(int)brakes, tires=(int)tires,
            box=(int)gearbox, weight=lightened?1:0, height=(int)height, stiff=(int)springs
        };

        public VehicleTable Preview() {
            var record=GarageRecord();
            var row=Upgrades20.Apply(Homecoming.GarageStock(Key),record);
            FitParts(row,record);
            return row;
        }

        // The engines are power profiles. Keep the selected car’s gearing,
        // wheel positions and outside tire diameter. Wheel packages change rotating mass.
        internal void FitParts(VehicleTable row,Car20 record) {
            if(engine!=Engine.Standard){
                var donor=engine==Engine.Competition?VehicleTables.Muscle:
                    engine==Engine.Compact?VehicleTables.Hatchback:VehicleTables.Sedan;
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
            if(drivetrain!=Drivetrain.Factory){
                // Redistribute the original torque. Never write into a shared axle array.
                float total=row.Drive[0]+row.Drive[1];
                float front=drivetrain==Drivetrain.FrontWheelDrive?total:
                    drivetrain==Drivetrain.RearWheelDrive?0:total*.5f;
                row.Drive=new[]{front,total-front};
                if(row.Rally){
                    row.SlideFront=0;
                    if(drivetrain!=Drivetrain.AllWheelDrive){
                        // A disconnected axle and center diff cannot transmit torque.
                        float[] Driven(float[] locks)=>new[]{front>0?locks[0]:0,front<total?locks[1]:0,0f};
                        row.LockPre=Driven(row.LockPre);
                        row.LockPull=Driven(row.LockPull);
                        row.LockCoast=Driven(row.LockCoast);
                    }
                }
            }
            if(massPercent!=0){
                float factor=1+Mathf.Clamp(massPercent,-15,20)*.01f;
                row.Mass*=factor;
                row.Inertia=new Vec(row.Inertia.X*factor,row.Inertia.Y*factor,row.Inertia.Z*factor);
            }
            if(centerHeight!=0)row.Com=new Vec(row.Com.X,row.Com.Y+Mathf.Clamp(centerHeight,-10,10)*.01f,row.Com.Z);
            if(wheels==Wheels.Factory)return;
            float delta=wheels==Wheels.Lightweight?-3f:3f;
            var stock=row.WheelMass;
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
        void LateUpdate(){
            game.GarageReleaseLoanParts();
            game.ClubRestoreRoad();
        }
    }

    // The one-shot request is consumed before Homecoming.Start. A normal press of
    // Play leaves the selected driver, garage, recorder and opening alone.
    public sealed partial class Homecoming
    {
        public const string ClubHandlingRequest="Amherst.ClubHatch.Handling";
        VehicleHandling clubHandling;
        ClubHatchParts garageParts;
        Car20 garageLoan;
        public int GarageKey=>tune18Key;
        internal static VehicleTable GarageStock(int key)=>key switch {
            VehicleHandling.Coupe=>VehicleTables.Coupe, VehicleHandling.Roadster=>VehicleTables.Roadster,
            Rally21.Pippin=>Rally21Rows.Pippin, Rally21.Vetta=>Rally21Rows.Vetta, Rally21.Quabbin=>Rally21Rows.Quabbin,
            _=>tune18Kind[key]
        };
        // Rally loans normally ignore purchased parts. Limit the existing test override
        // to this Editor loan and release it as soon as the player leaves that body.
        internal void GarageReleaseLoanParts(){
            if(garageLoan==null||Body21==garageLoan.type&&Lent21==garageLoan.type)return;
            if(upgrades20Forced==garageLoan)upgrades20Forced=null;
            garageLoan=null;
        }
        public bool GarageDriving(ClubHatchParts parts)=>garageParts!=null&&parts.Key==garageParts.Key&&
            GarageKey==parts.Key&&Body21==parts.Key&&!walking;

        public float ClubYaw=>chassis?Vector3.Dot(chassis.angularVelocity,chassis.rotation*Vector3.up)*Mathf.Rad2Deg:0;
        public float ClubSteer=>steerDegrees;
        public void ClubHatchTune(VehicleHandling handling){
            clubHandling=handling;
            VehicleApplyBuild();
        }
        partial void VehicleApplyBuild(){
            if(clubHandling!=null&&garageParts!=null&&tune18Key==garageParts.Key&&ClubHatchSession==this)ApplyHandling(clubHandling);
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
            return GarageDriving(parts)&&ClubHatchApplied==JsonUtility.ToJson(parts)&&tune18!=null&&
                Mathf.Approximately(tune18.Power,expected.Power)&&Mathf.Approximately(tune18.Torque,expected.Torque)&&
                Mathf.Approximately(tune18.Brake,expected.Brake)&&Mathf.Approximately(tune18Gears.cut,GarageCut(parts))&&
                Mathf.Approximately(chassis.mass,expected.Mass)&&Mathf.Approximately(Upgrades20Lift,Upgrades20LiftOf(parts.GarageRecord(),street13Other?street13Type:-1))&&
                Upgrades20Current?.tires==(int)parts.tires&&(parts.Slot<0||enamel==(int)parts.paint);
        }
        public string ClubHatchApplied {get;private set;}
        public bool ClubHatchAvailable=>ClubHatchReady&&!ClubHatchBusy&&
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
                Debug.LogError("The garage needs the single-player Amherst scene.");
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

        public void ClubHatchRestart(ClubHatchParts parts,VehicleHandling handling=null) {
            if(ClubHatchSession!=this||!ClubHatchAvailable)return;
            // The Inspector remains editable while the destination streams in.
            var copy=JsonUtility.FromJson<ClubHatchParts>(JsonUtility.ToJson(parts));
            if(handling!=null)clubHandling=handling;
            StartCoroutine(ClubHatchReturn(copy));
        }

        IEnumerator ClubHatchReturn(ClubHatchParts parts) {
            ClubHatchBusy=true;
            try {
                ParkPhysics();
                yield return PreparePlace31(Destination(0).position,parts.Label);
                ClubHatchInstall(parts);
            } finally { ClubHatchBusy=false; }
        }

        // Coupe and Roadster have their own live gearbox definitions.
        public static float GarageCut(ClubHatchParts parts){
            var cut=parts.Key==VehicleHandling.Coupe?coupeGears.cut:
                parts.Key==VehicleHandling.Roadster?gtGears.cut:GarageStock(parts.Key).ShiftCut;
            return cut*(parts.gearbox==ClubHatchParts.Gearbox.QuickShift?.55f:1);
        }

        void GarageReturnCar(){
            ParkPhysics();
            if(garageLoan!=null&&upgrades20Forced==garageLoan)upgrades20Forced=null;
            garageLoan=null;
            if(Lent21>=0)GiveBack21(player,heading);
            if(street13Other)Street13CarsDispose();
            upgrades20Taken=null;
        }

        void ClubHatchInstall(ClubHatchParts parts) {
            GarageReturnCar();
            garageParts=parts;
            // Keep the original owned-car path. Place returns loans, so enter
            // street and rally cars after moving to the test location.
            if(parts.Slot>=0){
                GarageFitAtStart();
                Jump(0);
            }else{
                SelectOwn78(-1);
                Jump(0);
                GarageFitAtStart();
            }
            ClubFreshStart();
            P1Resume();
            Engage();
            ClubHatchApplied=JsonUtility.ToJson(parts);
            Tell(parts.Label+"  /  "+parts.tires+" tires",3);
            Debug.Log($"AMHERST {(parts.Key==Cars18.Hatchback?"Club hatch":parts.Label)} ready  {tune18.Power/1000:F1} kW  {chassis.mass:F1} kg  {tires[0].mass} kg/wheel  {parts.tires}  {parts.springs}");
        }

        void GarageFitAtStart(){
            var parts=garageParts;
            int key=parts.Key;
            var record=parts.GarageRecord();
            lean20Row=manual20Row=null;
            if(record.own>=0){
                Upgrades20Book.cars.RemoveAll(c=>c.own==record.own);
                Upgrades20Book.cars.Add(record);
                // The disposable Editor garage starts with only the starter title.
                int model=ModelOfSlot124(record.own);
                if(!Owned78(model))Grant124(model,(int)parts.paint,0);
                else TitleFor124(model).paint=(int)parts.paint;
                SelectOwn78(model,(int)parts.paint);
            }else{
                if(Rally21.Is(key)){
                    if(street13Stars>0||street13Heat>0)StreetSetStars(0);
                    if(!Lend21(key,player,heading))throw new InvalidOperationException("Could not lend "+parts.Label);
                    upgrades20Forced=garageLoan=record;
                }else{
                    record.paint=BodyPaint78((int)parts.paint);
                    Street13Enter(player,heading,floor,key,record.paint);
                    upgrades20Taken=record;
                }
                Upgrades20Refit();
            }
            upgrades20Fitted=record;
            if(!Upgrades20.On||tune18Key!=key||tune18==upgrades20From||Upgrades20Current!=record)
                throw new InvalidOperationException(parts.Label+" did not receive its own garage tune.");
            GarageApplyOptions(parts,record);
        }

        // Also used by the workshop when rebuilding a test car with a new part.
        void GarageApplyOptions(ClubHatchParts parts,Car20 record){
            parts.FitParts(tune18,record);
            chassis.name=(parts.Key==Cars18.Hatchback?"Club hatch":parts.Label)+" · Test Drive";
            chassis.mass=tune18.Mass;
            for(int i=0;i<4;i++)tires[i].mass=tune18.WheelMass[i>>1];
            if(parts.engine!=ClubHatchParts.Engine.Standard){
                // Factory gearboxes may be shared. Never overwrite them, even for an engine swap.
                tune18Gears=new GearSet{idle=tune18.Idle,redline=tune18.Redline,cruiseUp=tune18.CruiseUp,
                    peak=tune18.Peak,peakAt=tune18.PeakAt,fall=tune18.Fall,launch=tune18.Launch,
                    top=tune18Gears.top,reverse=tune18Gears.reverse,cut=tune18Gears.cut};
            }
            Tune18Weigh();
            VehicleApplyBuild();
        }
        // Only reset this sandbox car at the grid or when fitting parts. A live
        // handling change must never repair damage, shift gear or reset speed.
        void ClubFreshStart(){
            Wreck31Forget(Wreck31Active);
            Wreck31Mend();
            throttle=demand=p1MenuBrake=footDrive21=travel78=0;pedals=default;
            gear=1;
            shiftCut=0;
            braking=false;
        }
    }
}
#endif
