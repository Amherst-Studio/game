#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    // -amherstTest -detail -drive491Probe. Every run uses the same pad and fixed step.
    public sealed partial class Homecoming
    {
        enum Turn491 { Power, Coast, Lift, Full, Tap, Counter, Wet, Gravel, Brake, Small, Lock, Hold, Balance, Ease }
        bool passed491;
        int failures491,upright491;
        void Check491(bool ok,string text){
            if(!ok)failures491++;
            Debug.Log((ok?"AMHERST drive491 PASS ":"AMHERST drive491 FAIL ")+text);
        }

        IEnumerator Drive491Probe(){
            testing=crash8Scripted=mute=clearDay=crash8NoParked=trafficNone=true;
            page=0;weather=0;rain=Valley.Wet=0;LightingPreset();Navigate(-1);
            yield return Settle(10);
            if(!Valley.Has("-detail")||!ProbeRoad()){Check491(false,"requires -detail and a pad origin");yield break;}
            Crash8Straight();
            drive10Base=Crash8At(20,0);
            drive10Top=new Vector3(drive10Base.x,data.Height(drive10Base)+120,-drive10Base.y);
            town.Stream(drive10Base,true);
            var stock=new Car20();
            var handling=new VehicleHandling();
            // Tune18 keys start with GT and coupe, then follow Cars18.
            float[] front={.35f,0,1,.5f,1,0,0,.55f,0,0,0,1,0,0,1,1,.47f,0,.55f,0,.5f};
            int[] speeds={50,80,105,130};
            int locks=0,cars=0;
            drive10Forced=(int)Drive10Surface.Asphalt;
            bool auto=Manual20.ShiftForMe;
            try{
                for(int key=-2;key<tune18Kind.Length;key++){
                    Cars20Take(key<0?-3-key:key,stock);
                    upgrades20Fitted=stock;
                    float share=front[key+2];
                    bool fit=UsingNativeWheels&&tune18Key==key&&Mathf.Approximately(tune18.Drive[0],share*2)&&
                        Mathf.Approximately(tune18.Drive[1],2-share*2);
                    Check491(fit,$"key={key} {tune18.Name} {tune18.DriveLabel} front={share:P0}");
                    if(!fit)continue;
                    string label=key+" "+tune18.Name+" "+tune18.DriveLabel;
                    handling.profile=VehicleHandling.Profile.Arcade;
                    ApplyHandling(handling);
                    yield return Straight491(label,share);
                    if(key==Cars18.Wagon)yield return WagonBurnout125();
                    foreach(int kmh in speeds){
                        int prior=failures491;
                        yield return Corner491(label,kmh,Turn491.Lock);
                        if(failures491==prior)locks++;
                    }
                    yield return Corner491(label,50,Turn491.Coast);
                    yield return Corner491(label,60,Turn491.Power);
                    if(tune18.Layout==AxleDrive.RWD)yield return Corner491(label,60,Turn491.Balance);
                    if(key==VehicleHandling.Coupe)yield return Corner491(label,60,Turn491.Ease);
                    bool extended=key<0||key==Cars18.Hatchback||key==Cars18.Muscle||key==Cars18.Wagon||
                        key==Cars18.Sedan||key==Cars18.Pickup;
                    if(extended)yield return Circle491(label);
                    for(int mode=0;mode<2;mode++){
                        if(mode==1){
                            handling.profile=VehicleHandling.Profile.Simulation;
                            ApplyHandling(handling);
                            if(extended){
                                yield return Corner491(label,60,Turn491.Power);
                                yield return Corner491(label,50,Turn491.Coast);
                            }
                        }
                        if(key==VehicleHandling.Coupe)yield return RearGrip125();
                        yield return Corner491(label,50,Turn491.Full);
                        yield return Corner491(label,60,Turn491.Full);
                        yield return Corner491(label,65,Turn491.Full);
                        yield return Corner491(label,60,Turn491.Tap);
                        yield return Corner491(label,60,Turn491.Counter);
                        if(!extended)continue;
                        yield return Corner491(label,50,Turn491.Power);
                        yield return Corner491(label,65,Turn491.Power);
                        yield return Corner491(label,60,Turn491.Lift);
                        yield return Corner491(label,72,Turn491.Brake);
                        yield return Corner491(label,72,Turn491.Wet);
                        yield return Corner491(label,65,Turn491.Gravel);
                        yield return Corner491(label,130,Turn491.Small);
                        if(tune18.Layout==AxleDrive.RWD)yield return Corner491(label,60,Turn491.Hold);
                    }
                    cars++;
                    yield return null;
                }
                if(Pad16.Host!=null)Pad16.Host.pad20ShiftForMe=false;
                Cars20Take(-2,new Car20{manual=1});
                upgrades20Fitted=upgrades20Forced;
                handling.profile=VehicleHandling.Profile.Arcade;
                ApplyHandling(handling);
                Check491(Manual20Mode&&tune18Key==VehicleHandling.Coupe,"manual coupe fit");
                yield return Corner491("manual coupe",60,Turn491.Full);
                yield return Corner491("manual coupe",60,Turn491.Counter);
            }finally{
                ParkPhysics();rain=Valley.Wet=0;upgrades20Forced=upgrades20Fitted=null;
                if(Pad16.Host!=null)Pad16.Host.pad20ShiftForMe=auto;
                drive10Forced=-1;drive10OnPad=false;
                if(drive10Pad)Destroy(drive10Pad);
                if(drive10PadInk)Destroy(drive10PadInk);
            }
            passed491=cars==21&&locks==84&&failures491==0;
            Check491(passed491,$"done cars={cars}/21 fullLock={locks}/84 upright={upright491}/84 failed={failures491}");
        }

        IEnumerator Start491(float kmh,float grade=0){
            yield return Drive10Start(kmh/3.6f,tilt:grade,settle:.75f,yieldEvery:100);
            // Start on rolling tires so the first contact isn't a locked-wheel stop.
            RollingWheels491(speed);
            Check491(motoring&&UsingNativeWheels&&Mathf.Abs(Drive10Flat*3.6f-kmh)<1,
                $"{tune18.Name} entry={Drive10Flat*3.6f:F1}/{kmh:F0}km/h");
            SelectGear491();
        }
        void SelectGear491(){
            var box=Manual20Mode?Manual20Gears:Gears;
            gear=1;
            while(gear<box.top.Length&&speed>box.top[gear-1]*.9f)gear++;
            rpm=Mathf.Max(box.idle,box.redline*speed/box.top[gear-1]);
            shiftAge=9;shiftCut=demand=0;
        }

        // Refit the base branch's straight-line inputs on a private copy.
        VehicleTable Control491(){
            int k=tune18Key;
            float[] height={.393f,.393f,.55f,.57f,.54f,.7f,.54f,.66f,.9f,.54f,.55f,.55f,.95f,.95f,.53f,
                .46f,.48f,.72f,.617f,.739f,.529f};
            var row=tune18.Copy();
            float front=k<0?.15f:k==Cars18.Wagon||k==Cars18.Orchard124?1:
                k==Cars18.Suv||k==Cars18.Juniper124?.75f:row.Drive[0]*.5f;
            row.Drive=new[]{2*front,2*(1-front)};
            if(!row.Rally){
                row.LockPull=new float[3];
                row.BrakeShare=k<0?new[]{1f,1f}:new[]{1.25f,.85f};
            }
            // A copied candidate tire can scrub speed in both runs. Use the original axle pairs.
            row.RearDriveLoad=row.RearDriveGrip=0;
            row.GripY=k switch {
                VehicleHandling.Coupe or VehicleHandling.Roadster=>new[]{1.17f,1.23f},
                Cars18.Sedan or Cars18.Sedan2=>new[]{1.28971f,1.35585f},
                Cars18.Wagon or Cars18.Orchard124=>new[]{1.20753f,1.26946f},
                Cars18.Pickup or Cars18.Granite124=>new[]{1.02909f,1.29824f},
                Cars18.Muscle=>new[]{1.02426f,1.07679f},
                Cars18.Suv or Cars18.Juniper124=>new[]{1.23626f,1.29966f},
                Cars18.Van=>new[]{.730049f,.920984f},
                Cars18.Taxi=>new[]{1.13592f,1.19417f},
                Cars18.Police=>new[]{1.16843f,1.22835f},
                Cars18.Ambulance or Cars18.BoxTruck=>new[]{.9945f,1.0455f},
                _=>row.GripY
            };
            if(k==Cars18.Hatchback){row.Torque=490.585f;row.Launch=.82f;}
            float z=row.Com.Z;
            if(k==VehicleHandling.Coupe)z=.05f;
            if(k==Cars18.Pickup||k==Cars18.Granite124||k==Cars18.Police)
                z=Mathf.Lerp(row.Sockets[2].Z,row.Sockets[0].Z,k==Cars18.Police?.57f:.58f);
            row.Com=new Vec(0,height[k+2],z);
            return row;
        }

        static bool Within491(float value,float before,float tolerance=.03f)=>before>0&&Mathf.Abs(value/before-1)<=tolerance;
        IEnumerator Straight491(string label,float front){
            var fitted=tune18;
            var fittedGears=tune18Gears;
            float sprint0=0,top0=0,stop0=0,hill0=0;
            try{
                for(int run=0;run<2;run++){
                    tune18=run==0?Control491():fitted;
                    tune18Gears=run==0&&tune18Key>=0?StreetGears491(tune18):fittedGears;
                    Tune18Weigh();
                    yield return Start491(0);
                    float sprint=0,top=0,nose=0,rear=0;
                    float startYaw=Drive10Yaw,drift=0,slip=0,offset=0;
                    int steady=0;
                    for(int i=1;i<=12000;i++){
                        Motor(Step,1,0,false);Drive10Wrap();
                        float v=Drive10Flat;
                        drift=Mathf.Max(drift,Mathf.Abs(Mathf.DeltaAngle(startYaw,Drive10Yaw)));
                        slip=Mathf.Max(slip,Mathf.Abs(Drive10Beta));
                        offset=Mathf.Max(offset,Mathf.Abs(chassis.position.x-drive10Top.x));
                        if(i<=100){
                            nose+=tires[0].motorTorque+tires[1].motorTorque;
                            rear+=tires[2].motorTorque+tires[3].motorTorque;
                        }
                        if(sprint==0&&v>=100/3.6f)sprint=i*Step;
                        if(v>top+.1f){top=v;steady=0;}
                        if(++steady>=300&&i>1500)break;
                        if(i%200==0)yield return null;
                    }
                    // A speed peak followed by a spin is not a steady run.
                    Check491(Drive10Sane&&motoring&&steady>=300&&sprint>0&&drift<3&&offset<198&&Drive10Flat>=top-.5f,
                        $"{label} steady run={run} top/end={top*3.6f:F1}/{Drive10Flat*3.6f:F1}km/h gear={gear} "+
                        $"yaw drift={drift:F2}deg body={slip:F2}deg off line={offset:F1}m");
                    yield return Start491(100);
                    float stop=0;
                    for(int i=0;i<1000&&Drive10Flat>.5f;i++){
                        float v=Drive10Flat;
                        Motor(Step,-1,0,false);
                        stop+=(v+Drive10Flat)*Step*.5f;
                    }
                    Check491(Drive10Sane&&Drive10Flat<=.5f&&stop>0,$"{label} stop run={run}");
                    yield return Start491(0,8);
                    for(int i=0;i<500;i++)Motor(Step,1,0,false);
                    float hill=speed;
                    if(run==0){sprint0=sprint;top0=top;stop0=stop;hill0=hill;continue;}
                    float actual=nose/Mathf.Max(.01f,nose+rear);
                    Check491(nose+rear>0&&Mathf.Abs(actual-front)<.025f&&(front!=0||nose==0)&&(front!=1||rear==0),
                        $"{label} front torque={actual:P1}");
                    Check491(tune18==fitted&&Within491(sprint,sprint0,.01f)&&Within491(top,top0,.02f)&&
                        stop>=37&&stop<=46&&Within491(stop,stop0)&&Within491(hill,hill0),
                        $"{label} base/current 0-100={sprint0:F2}/{sprint:F2}s top={3.6f*top0:F1}/{3.6f*top:F1}km/h "+
                        $"100-0={stop0:F2}/{stop:F2}m want=37-46m hill 8deg at 5s={hill0:F2}/{hill:F2}m/s");
                }
            }finally{tune18=fitted;tune18Gears=fittedGears;Tune18Weigh();}
        }

        IEnumerator WagonBurnout125(){
            yield return Start491(0);
            try{
                burnout20Go=1;
                Motor(Step,1,0,false);
                bool normal=burnout20Mode==0&&ShareDrive21(0)==1&&ShareDrive21(1)==1&&
                    Mathf.Abs(speed)<DrivePedals.Stopped;
                for(int j=0;j<4;j++)normal&=tires[j].motorTorque>0&&tires[j].brakeTorque==0;
                burnout20Stop=1;
                bool held=true;
                int powered=0;
                for(int i=0;i<60;i++){
                    Motor(Step,0,0,false);
                    held&=burnout20Mode==Burnout20Stand&&ShareDrive21(0)==0&&ShareDrive21(1)==2;
                    for(int j=0;j<2;j++){
                        held&=tires[j].motorTorque==0&&tires[j].brakeTorque>0&&tires[j+2].brakeTorque==0;
                    }
                    if(tires[2].motorTorque>0&&tires[3].motorTorque>0)powered++;
                }
                // Keep the gas down so the parking hold can't mask a stale front brake.
                burnout20Stop=0;
                bool released=true;
                float frontBrake=0;
                for(int i=0;i<30;i++){
                    Motor(Step,1,0,false);
                    released&=burnout20Mode==0&&ShareDrive21(0)==1&&ShareDrive21(1)==1;
                    for(int j=0;j<2;j++){
                        frontBrake=Mathf.Max(frontBrake,tires[j].brakeTorque);
                        released&=tires[j].motorTorque>0&&tires[j+2].motorTorque>0;
                    }
                }
                Check491(normal&&held&&powered>0&&released&&frontBrake==0&&motoring&&Drive10Sane,
                    $"wagon 1/1={normal} standing 0/2={held} rearPowered={powered} release 1/1={released} frontBrakeMax={frontBrake:F3}Nm");
            }finally{burnout20Go=burnout20Stop=0;Burnout20Reset();}
        }

        IEnumerator RearGrip125(){
            float cleanTorque=0;
            for(int run=0;run<2;run++){
                yield return Start491(60);
                float entry=Drive10Flat*3.6f,rolling=tune18.GripY[1];
                // Same line and throttle up to the exit. Only the gas changes there.
                const int approach=40;
                for(int i=0;i<approach;i++)Motor(Step,.25f,1,false);
                float gas=run==0?.25f:1;
                int samples=0,spinning=0,at=-1,exitGear=0,settled=0;
                bool valid=Drive10Flat>3&&tires[0].steerAngle>0;
                float worst=float.NegativeInfinity,totalTorque=0;
                var right=tires[2];var left=tires[3];
                (float torque,float slip,float peak,float load) rearRight=default,rearLeft=default;
                for(int i=0;i<PowerRelease491-approach;i++){
                    // Pair the torque that produced the hit with the curve it selects.
                    float lm=left.motorTorque,rm=right.motorTorque;
                    bool ld=left.GetGroundHit(out var lh),rd=right.GetGroundHit(out var rh);
                    bool steady=i>0&&Mathf.Approximately(throttle,gas);
                    int drivenGear=gear;
                    Motor(Step,gas,1,false);
                    if(!ld||!rd||lm+rm<=0)continue;
                    float lp=left.sidewaysFriction.extremumValue,rp=right.sidewaysFriction.extremumValue;
                    // A locked tire can also pass the slip peak. Only a faster tread counts as spin.
                    float ls=drive10Wheels[3].omega*left.radius-drive10Wheels[3].vx;
                    float rs=drive10Wheels[2].omega*right.radius-drive10Wheels[2].vx;
                    bool spunLeft=lm>0&&ls>0&&Mathf.Abs(lh.forwardSlip)>left.forwardFriction.extremumSlip;
                    bool spunRight=rm>0&&rs>0&&Mathf.Abs(rh.forwardSlip)>right.forwardFriction.extremumSlip;
                    if(run==0)valid&=Mathf.Approximately(lp,rolling)&&Mathf.Approximately(rp,rolling);
                    if(spunLeft)valid&=lp<rolling;
                    if(spunRight)valid&=rp<rolling;
                    if(spunLeft||spunRight)spinning++;
                    samples++;
                    // Compare torque only once both runs have reached the requested throttle.
                    if(!steady)continue;
                    settled++;totalTorque+=lm+rm;
                    float slip=Mathf.Max(ls,rs);
                    if(slip<=worst)continue;
                    worst=slip;at=i;exitGear=drivenGear;
                    rearLeft=(lm,lh.forwardSlip,lp,lh.force);rearRight=(rm,rh.forwardSlip,rp,rh.force);
                }
                float mean=totalTorque/Mathf.Max(1,settled);
                if(run==0)cleanTorque=mean;
                Motor(Step,0,1,false);
                valid&=Mathf.Approximately(left.sidewaysFriction.extremumValue,rolling)&&
                    Mathf.Approximately(right.sidewaysFriction.extremumValue,rolling);
                Check491(valid&&motoring&&Drive10Sane&&samples>(PowerRelease491-approach)/2&&
                    (run==0?spinning==0:spinning>0&&cleanTorque>0&&mean>2*cleanTorque),
                    $"coupe {HandlingProfile} {(run==0?"clean bend":"spinning exit")} entry={entry:F2}km/h gas={gas:F2} "+
                    $"spinSteps={spinning}/{samples} meanRearNm={mean:F1} exitStep={at} gear={exitGear} treadExcess={worst:F2}m/s "+
                    $"motorNm/forwardSlip/lateralPeak/loadN rearLeft={rearLeft.torque:F1}/{rearLeft.slip:F4}/{rearLeft.peak:F4}/{rearLeft.load:F0} "+
                    $"rearRight={rearRight.torque:F1}/{rearRight.slip:F4}/{rearRight.peak:F4}/{rearRight.load:F0}");
            }
        }

        IEnumerator Circle491(string label){
            yield return Start491(51.5f);
            var center=player+new Vector2(40,0);
            float error=0,peak=0,pace=0,yawRate=0;
            for(int i=0;i<2200;i++){
                var radial=player-center;
                float angle=Mathf.Atan2(radial.y,radial.x)+.22f;
                var ray=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*40-player;
                float delta=Angle(heading,WorldData.Heading(ray));
                float degrees=Mathf.Atan2(2*wheelbase*Mathf.Sin(delta),ray.magnitude)*Mathf.Rad2Deg;
                Motor(Step,Cars20Hold(51.5f/3.6f),Mathf.Clamp(degrees/Drive10Lock(Drive10Flat),-1,1),false);
                if(i>=400){
                    error=Mathf.Max(error,Mathf.Abs(radial.magnitude-40));
                    peak=Mathf.Max(peak,Mathf.Abs(Drive10Beta));
                    yawRate+=chassis.angularVelocity.y;pace+=Drive10Flat;
                }
                if(i%120==0)yield return null;
            }
            Check491(Drive10Sane&&error<4&&peak<8&&pace/1800>12&&yawRate*Step>5.5f,
                $"{label} 40m circle error={error:F1}m slip={peak:F1}deg speed={pace/1800:F1}m/s");
        }

        // Degrees. The first three bands measure net heading after the rack unwinds.
        // Tail is signed body slip at 60. Power measures the rear axle, balance the body.
        static (string name,(int min,int max) full,(int min,int max) tap,(int min,int max) counter,
            (float min,float max) tail,(int min,int max) power,(int min,int max) balance) Targets491(int key,bool sim){
            // With a 1 g tire a 60 km/h arc sweeps 34 degrees per second before braking.
            // A tall load or long wheelbase takes more time to rotate than a sports car.
            return key switch {
                VehicleHandling.Coupe or Cars18.Muscle or Cars18.Police=>
                    ("sport",sim?(40,90):(55,115),sim?(10,24):(12,30),sim?(6,15):(7,19),sim?(7.5f,15f):(15f,30f),(15,35),(15,25)),
                VehicleHandling.Roadster=>
                    ("GT",sim?(40,80):(55,105),sim?(10,22):(12,27),sim?(5,14):(6,17),sim?(7.5f,15f):(15f,30f),(4,15),(0,0)),
                Cars18.Wagon or Cars18.Suv or Cars18.Orchard124 or Cars18.Juniper124=>
                    ("touring",sim?(35,80):(45,100),sim?(9,22):(11,27),sim?(5,14):(6,17),sim?(6f,15f):(12f,28f),(4,15),(0,0)),
                Cars18.Sedan or Cars18.Sedan2 or Cars18.WhiteSedan or Cars18.Hatchback=>
                    ("front",sim?(35,75):(45,100),sim?(9,20):(11,25),sim?(5,13):(6,15),sim?(6f,15f):(12f,28f),(0,10),(0,0)),
                Cars18.Taxi=>
                    ("taxi",sim?(35,80):(45,100),sim?(9,22):(11,26),sim?(5,14):(6,17),sim?(6f,15f):(12f,28f),(10,23),(8,18)),
                Cars18.Pickup or Cars18.Granite124=>
                    ("pickup",sim?(35,75):(45,95),sim?(9,20):(11,25),sim?(5,14):(6,17),sim?(5f,14f):(10f,26f),(12,30),(10,22)),
                Cars18.Van or Cars18.Ambulance or Cars18.BoxTruck=>
                    ("heavy",sim?(30,65):(40,85),sim?(8,18):(10,22),sim?(5,13):(6,15),sim?(3f,11f):(6f,20f),(8,23),(6,16)),
                Rally21.Pippin or Rally21.Vetta or Rally21.Quabbin=>
                    ("rally",sim?(40,90):(50,110),sim?(10,24):(12,30),sim?(5,15):(6,19),sim?(8f,18f):(15f,30f),
                        key==Rally21.Pippin?(0,10):key==Rally21.Vetta?(4,15):(12,30),(10,22)),
                _=>throw new System.ArgumentOutOfRangeException(nameof(key))
            };
        }

        const int PowerRelease491=155,EaseRelease571=125,HandStart491=10,HandRelease491=HandStart491+100;

        // Use the same fixed-step inputs for the measurements and the camera.
        static (float gas,float steer,bool hand) Inputs491(Turn491 test,int i,int release){
            if(i>=release){
                // Keep steering fixed through the 450 ms reading to isolate the lift.
                if(test==Turn491.Ease)return (Mathf.Clamp01((release+19-i)*.05f),i<release+45?1:0,false);
                bool correct=test==Turn491.Counter||test==Turn491.Power||test==Turn491.Gravel;
                float opposite=test==Turn491.Counter?-.5f:-1;
                return (0,correct&&i<release+25?opposite:0,false);
            }
            if(test==Turn491.Full||test==Turn491.Tap||test==Turn491.Counter)return (0,1,i>=HandStart491);
            if(test==Turn491.Coast||test==Turn491.Lift&&i>=55)return (0,1,false);
            if(test==Turn491.Brake&&i>=30)return (-1,1,false);
            if(test==Turn491.Balance&&i>=PowerRelease491)return (1,-.5f,false);
            return (1,1,false);
        }

        // Measure the path at the rear axle separately from body sideslip and heading change.
        IEnumerator Corner491(string label,int kmh,Turn491 test){
            bool full=test==Turn491.Full,tap=test==Turn491.Tap||test==Turn491.Counter;
            bool counter=test==Turn491.Counter||test==Turn491.Power||test==Turn491.Gravel;
            bool coast=test==Turn491.Coast,limit=test==Turn491.Lock,balance=test==Turn491.Balance;
            float wet=test==Turn491.Wet?1:0;
            drive10Forced=(int)(test==Turn491.Gravel?Drive10Surface.Gravel:Drive10Surface.Asphalt);
            rain=Valley.Wet=wet;
            yield return Start491(kmh);
            int release=test==Turn491.Ease?EaseRelease571:balance?PowerRelease491+25:full?HandRelease491:tap?HandStart491+25:limit?300:coast?120:test==Turn491.Hold?400:
                test==Turn491.Small?7:test==Turn491.Brake?65:PowerRelease491;
            int airborne=0,corrections=0,locked=0,powered=0,pulls=0,firstLock=-1;
            float tail=0,lockedGrip=0,lockedLoad=0;
            float atLift=0,gripAtLift=0,gripAfterLift=0;
            float last=Drive10Yaw,headingChange=0,peak=0,rear=0,front=0,rate=0,roll=0,held=0;
            float afterLift=0,beforeLift=0,afterRelease=0,bodyHeld=0;
            int poweredOpposite=0;
            bool sane=true;
            var hub=(tires[2].transform.localPosition+tires[3].transform.localPosition)*.5f;
            for(int i=0;i<release+160;i++){
                var (gas,steer,pulling)=Inputs491(test,i,release);
                if(steer<0)corrections++;
                rain=Valley.Wet=wet;
                Motor(Step,gas,steer,pulling);
                if(!Drive10Sane||!motoring){sane=false;break;}
                int down=0;
                for(int j=0;j<4;j++)if(tires[j].isGrounded)down++;
                if(down<=2)airborne++;
                if(pulling){
                    if(tires[2].brakeTorque>=tune18.Hand[1]&&tires[3].brakeTorque>=tune18.Hand[1])pulls++;
                    // A stopped car and an unloaded wheel can't prove rear lock.
                    if(Drive10Flat>3&&tires[2].isGrounded&&tires[3].isGrounded&&
                       Mathf.Abs(tires[2].rpm)<20&&Mathf.Abs(tires[3].rpm)<20){
                        if(firstLock<0)firstLock=i-HandStart491+1;
                        locked++;
                        lockedLoad+=drive10Wheels[2].load+drive10Wheels[3].load;
                        lockedGrip+=(tires[2].sidewaysFriction.extremumValue+tires[3].sidewaysFriction.extremumValue)*.5f;
                    }
                }
                // Differential preload can drive one wheel on coast and brake its mate.
                float net=tires[0].motorTorque+tires[1].motorTorque+tires[2].motorTorque+tires[3].motorTorque;
                if(net>1)powered++;
                var rot=chassis.rotation;
                roll=Mathf.Max(roll,Mathf.Abs(Mathf.Atan2((rot*Vector3.right).y,(rot*Vector3.up).y)*Mathf.Rad2Deg));
                float now=Drive10Yaw;
                headingChange+=Mathf.DeltaAngle(last,now);last=now;
                // In this right turn only a leftward slide means the tail swung out.
                float signed=Drive10Beta,beta=Mathf.Abs(signed);
                if(i<release&&Drive10Flat>3)tail=Mathf.Max(tail,-signed);
                rate=Mathf.Max(rate,Mathf.Abs(chassis.angularVelocity.y)*Mathf.Rad2Deg);
                if(i==release-1){
                    atLift=-signed;
                    gripAtLift=tires[2].sidewaysFriction.extremumValue;
                }
                if(i==release+44){
                    afterRelease=beta;
                    gripAfterLift=tires[2].sidewaysFriction.extremumValue;
                }
                if(i<release||coast)peak=Mathf.Max(peak,beta);
                if(i<release){
                    var local=Quaternion.Inverse(rot)*chassis.GetPointVelocity(chassis.position+rot*hub);
                    float slip=Mathf.Atan2(Mathf.Abs(local.x),Mathf.Max(.1f,local.z))*Mathf.Rad2Deg;
                    if(Drive10Flat>3)rear=Mathf.Max(rear,slip);
                    if(i>=release-25)held+=slip/25;
                    // Count actual opposite lock after the rack crosses center.
                    if(balance&&tires[0].steerAngle<0&&tires[2].motorTorque>0){
                        poweredOpposite++;
                        bodyHeld-=Drive10Beta;
                    }
                    if(i<55)beforeLift=beta;else afterLift=Mathf.Max(afterLift,beta);
                    var w=drive10Wheels[0];
                    front=Mathf.Max(front,Mathf.Atan2(Mathf.Abs(w.vy),Mathf.Max(.1f,w.vx))*Mathf.Rad2Deg);
                }
                if(i%100==99)yield return null;
            }
            rain=Valley.Wet=0;drive10Forced=(int)Drive10Surface.Asphalt;
            float final=Mathf.Abs(Drive10Beta),yawRate=Mathf.Abs(chassis.angularVelocity.y)*Mathf.Rad2Deg;
            if(poweredOpposite>0)bodyHeld/=poweredOpposite;
            bool settled=final<8&&yawRate<15;
            bool sim=HandlingProfile==VehicleHandling.Profile.Simulation;
            var target=Targets491(tune18Key,sim);
            bool ok=sane&&airborne==0&&roll<40&&(!counter||corrections==25);
            string pullLog="";
            if(limit){
                if(ok)upright491++;
                // The same 45 degree ceiling as Hold, even if the car eventually straightens.
                ok&=powered>0&&rate>1&&peak<45&&settled;
            }
            else if(coast)ok&=powered==0&&peak<=8;
            else if(full||tap){
                var window=full?target.full:test==Turn491.Tap?target.tap:target.counter;
                ok&=pulls==release-HandStart491&&settled&&headingChange>=window.min&&headingChange<=window.max;
                ok&=firstLock>0&&firstLock<=15&&locked>=(full?75:10);
                // A slower entry sheds more of its speed during the same one-second pull.
                float min=target.tail.min*(kmh==50?.6f:1);
                float max=target.tail.max*(sim&&kmh==65?1.2f:1);
                if(full)ok&=tail>=min&&peak<=max;
                string when=firstLock<0?"none":$"{firstLock*10}ms";
                pullLog=(full?$"tailTarget={min:F1}-{max:F1}deg ":"")+$"netTarget={window.min}-{window.max}deg firstLock={when} lockedPeak={lockedGrip/Mathf.Max(1,locked):F2} "+
                    $"rearLoad={lockedLoad/Mathf.Max(1,locked):F0}N ";
            }
            else if(balance)ok&=corrections==25&&poweredOpposite>=10&&bodyHeld>=target.balance.min&&bodyHeld<=target.balance.max&&settled;
            else if(test==Turn491.Power){
                ok&=powered>100&&settled&&rear>=target.power.min;
                if(tune18.Layout==AxleDrive.RWD)ok&=rear<=target.power.max&&held>=Mathf.Min(10,target.power.min);
                else if(tune18.Layout==AxleDrive.FWD)ok&=front>rear&&rear<target.power.max;
                else{
                    ok&=rear<target.power.max;
                    if(!sim)ok&=tail>=(kmh==50?3:6)&&peak<=12&&front>=6;
                }
            }else if(test==Turn491.Ease){
                // Stopping or backing into line doesn't count as recovery.
                ok&=atLift>=15&&corrections==0&&afterRelease<atLift&&gripAfterLift>gripAtLift&&
                    Mathf.Approximately(gripAfterLift,tune18.GripY[1])&&settled&&speed>5;
                pullLog=$"atLift={atLift:F1} rearPeak={gripAtLift:F2}/{gripAfterLift:F2} exit={speed:F1}m/s ";
            }else if(test==Turn491.Lift){
                ok&=settled&&(tune18.Layout!=AxleDrive.FWD||afterLift>beforeLift&&afterLift<12);
            }else if(test==Turn491.Brake)ok&=Drive10Flat<kmh/3.6f&&settled;
            else if(test==Turn491.Small)ok&=peak<8&&settled;
            else if(test==Turn491.Hold)ok&=powered>300&&peak<45;
            else ok&=powered>0&&settled;
            Check491(ok,$"{label} {HandlingProfile} {kmh}km/h {test} front/rear/held={front:F1}/{rear:F1}/{held:F1} "+
                $"body={peak:F1} tail={tail:F1} class={target.name} "+pullLog+(balance?$"heldBody={bodyHeld:F1} onPowerOpposite={poweredOpposite} ":"")+
                $"lift={beforeLift:F1}/{afterLift:F1} yaw={headingChange:F1}deg peak={rate:F1}deg/s "+
                $"at450ms={afterRelease:F1} end={final:F1}deg/{yawRate:F1}deg/s counter={corrections} "+
                $"pull={pulls*Step:F2}s locked={locked} powered={powered} roll={roll:F1} twoOff={airborne}");
        }

        // Film the approach on Commonwealth Avenue and the right onto Holdsworth Way.
        IEnumerator DriveFilm491(){
            Require(!Valley.Headless&&street13On,"drive491Film needs a rendered town with street cars");
            testing=crash8Scripted=mute=clearDay=crash8NoParked=trafficNone=true;
            cleanFrame=testThrottle=false;
            page=weather=0;rain=Valley.Wet=folkScale=0;
            Valley.RequestWeather(0,true);Valley.RequestHour(13,true);LightingPreset();Navigate(-1);
            crash8Origin=new Vector2(-1552.3f,-296.5f);
            crash8Along=new Vector2(-.355f,-.935f).normalized;
            crash8Side=new Vector2(-crash8Along.y,crash8Along.x);
            string folder=System.Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")??TestFolder;
            Directory.CreateDirectory(folder);
            var originalTarget=auditTarget;
            var originalLens=lens.targetTexture;
            float fov=lens.fieldOfView,interval=Time.captureDeltaTime;
            const int fps=20,width=640,height=360;
            var target=TestPicture(width,height);
            var frames=new Texture2D[4*fps];
            var end=new WaitForEndOfFrame();
            var stock=new Car20();
            var arcade=new VehicleHandling{profile=VehicleHandling.Profile.Arcade};
            try{
                auditTarget=lens.targetTexture=target;
                Time.captureFramerate=fps;
                for(int i=0;i<frames.Length;i++)frames[i]=new Texture2D(width,height,TextureFormat.RGB24,false);
                foreach(int key in new[]{VehicleHandling.Coupe,Cars18.Hatchback,Cars18.Muscle}){
                    bool power=key==VehicleHandling.Coupe,burn=key==Cars18.Muscle;
                    string name=power?"coupe":burn?"muscle":"hatchback";
                    Cars20Take(power?-2:key,stock);
                    upgrades20Fitted=stock;
                    ApplyHandling(arcade);
                    // Start the coupe's arc beyond the near signal mast.
                    float start=power?-27:burn?-23:-24;
                    Crash8Start(start,1,0,burn?0:17.5f);
                    SelectGear491();
                    Require(UsingNativeWheels&&tune18Key==key,"drive491Film wrong car "+name);
                    ResetTraffic();SolidClear();
                    if(folkReady){FolkClear();folkCentre=FolkEye;folkPrefill=folkTarget=0;folkCheck=anchorClock=1e6f;}
                    yield return Settle(12);
                    var eye=Tripod571(start,burn);
                    Camera491(eye);
                    yield return null;
                    yield return end;
                    int puffs=burnout20Puffs,spinning=0,blocked=0;
                    int smoke=puffs491,marks=decals491;
                    float tail=0;
                    bool clean=Valley.Night<.1f&&traffic.Count==0;
                    for(int frame=0;frame<frames.Length;frame++){
                        // Five 10 ms steps per exposure. Keep the pedals separate for a standing burnout.
                        for(int step=0;step<5;step++){
                            int tick=frame*5+step;
                            if(burn){
                                burnout20Go=tick>=30?1:0;
                                burnout20Stop=tick>=30&&tick<335?1:0;
                                Motor(Step,burnout20Go-burnout20Stop,0,false);
                                var wheel=drive10Wheels[2];
                                if(burnout20Mode!=0&&wheel.grounded&&wheel.omega*tires[2].radius-wheel.vx>2.5f)spinning++;
                            }else if(tick<60)Motor(Step,0,0,false);
                            else{
                                int i=tick-60;
                                var (gas,turn,hand)=Inputs491(power?Turn491.Ease:Turn491.Full,i,power?EaseRelease571:HandRelease491);
                                if(!power&&i>=HandRelease491+45)gas=.35f;
                                Motor(Step,gas,turn,hand);
                                if((hand||power&&gas>0)&&Drive10Flat>3)tail=Mathf.Max(tail,-Drive10Beta);
                            }
                            clean&=motoring&&Drive10Sane&&crash8Impacts==0&&crash8RuleHits==0;
                        }
                        if(!Camera491(eye))blocked++;
                        yield return null;
                        yield return end;
                        ReadPicture(target,frames[frame]);
                    }
                    burnout20Go=burnout20Stop=0;Burnout20Reset();ParkPhysics();
                    // Compress between takes so file I/O can't interrupt the shot.
                    for(int i=0;i<frames.Length;i++){
                        float low=1,high=0;
                        for(int y=8;y<height;y+=24)for(int x=8;x<width;x+=24){
                            float light=frames[i].GetPixel(x,y).grayscale;
                            low=Mathf.Min(low,light);high=Mathf.Max(high,light);
                        }
                        Require(high-low>.03f,$"empty drive491 frame {name} {i+1}");
                        File.WriteAllBytes(Path.Combine(folder,$"drive491-{name}-{i+1:0000}.png"),frames[i].EncodeToPNG());
                        if(i%8==7)yield return null;
                    }
                    smoke=puffs491-smoke;marks=decals491-marks;
                    Check491(clean&&blocked==0&&(burn?spinning>100&&burnout20Puffs>puffs:tail>=15&&smoke>0&&marks>0),
                        $"film {name} frames={frames.Length} clean={clean} tail={tail:F1} spin={spinning*Step:F2}s puffs={smoke} decals={marks} blocked={blocked} eye={eye}");
                }
                passed491=failures491==0;
                Debug.Log($"AMHERST drive491 film done failures={failures491} folder={folder}");
            }finally{
                burnout20Go=burnout20Stop=0;Burnout20Reset();ParkPhysics();ReleaseCamera();
                upgrades20Forced=upgrades20Fitted=null;
                Time.captureDeltaTime=interval;
                auditTarget=originalTarget;lens.targetTexture=originalLens;lens.fieldOfView=fov;
                target.Release();Destroy(target);
                foreach(var frame in frames)if(frame)Destroy(frame);
            }
        }

        Vector3 Tripod571(float start,bool burn){
            // Check the approach and exit before planting the tripod.
            var mark=Crash8At(burn?start:-5,1);
            town.NearObstacles(mark,48,slideWalls,slidePosts);
            Solid8Ensure(mark,48);
            int count=solid8.Query(mark,48,solid8Found);
            for(int i=0;i<count;i++){
                var s=solid8Found[i];
                if(!s.dead&&(s.source is Solid8Source.Pole or Solid8Source.Post or Solid8Source.Transit))
                    slidePosts.Add(new Vector3(s.c.x,s.c.y,s.Reach));
            }
            int best=int.MaxValue;
            Vector3 eye=default;
            for(int i=0;i<15&&best>0;i++)
            for(int bank=-1;bank<=1&&best>0;bank+=2){
                // Work out from the broadside view on both sides of the road.
                float along=((i+1)/2)*(i%2==0?1.5f:-1.5f);
                float side=bank*Mathf.Sqrt(14*14-along*along);
                var at=mark+crash8Side*side+crash8Along*along;
                var candidate=data.World(at,1.6f);
                int score=0;
                for(int j=0;j<=20;j++){
                    float t=j*.05f;
                    var aim=burn?Crash8World(start+2*t,1,.8f):
                        Crash8World(start*(1-t)*(1-t),1+32*t*t,.8f);
                    if(!ClearTripod571(candidate,aim,2.5f))score++;
                }
                if(score<best){best=score;eye=candidate;}
            }
            return eye;
        }

        bool ClearTripod571(Vector3 eye,Vector3 aim,float width){
            var ray=Move10Map(eye-aim);
            float distance=ray.magnitude;
            if(distance<8||town.CameraRange(Move10Map(aim),ray/distance,distance,overCars:true)<distance)return false;
            var view=new ViewTalk32(eye,Quaternion.LookRotation(aim-eye),20);
            var edge=view.turn*Vector3.right*width;
            return Posts36(view,aim-edge,aim+edge,foreground:true)==0;
        }

        bool Camera491(Vector3 eye){
            var aim=chassis.position+Vector3.up*.78f;
            HoldCamera(eye,aim,20);
            return ClearTripod571(eye,aim,2.2f);
        }
    }
}
#endif
