#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    // -amherstTest -detail -drive491Probe. Every run uses the same pad and fixed step.
    public sealed partial class Homecoming
    {
        enum Turn491 { Power, Coast, Lift, Full, Tap, Counter, Wet, Gravel, Brake, Small, Lock, Hold, Balance }
        bool passed491;
        int failures491;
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
                    foreach(int kmh in speeds){
                        yield return Corner491(label,kmh,Turn491.Lock);
                        locks++;
                    }
                    yield return Corner491(label,50,Turn491.Coast);
                    yield return Corner491(label,60,Turn491.Power);
                    if(tune18.Layout==AxleDrive.RWD)yield return Corner491(label,60,Turn491.Balance);
                    yield return Corner491(label,60,Turn491.Full);
                    yield return Corner491(label,60,Turn491.Tap);
                    yield return Corner491(label,60,Turn491.Counter);
                    if(key<0||key==Cars18.Hatchback||key==Cars18.Muscle||key==Cars18.Wagon||
                       key==Cars18.Sedan||key==Cars18.Pickup){
                        yield return Circle491(label);
                        for(int mode=0;mode<2;mode++){
                            if(mode==1){
                                handling.profile=VehicleHandling.Profile.Simulation;
                                ApplyHandling(handling);
                                yield return Corner491(label,60,Turn491.Power);
                                yield return Corner491(label,50,Turn491.Coast);
                                yield return Corner491(label,60,Turn491.Full);
                                yield return Corner491(label,60,Turn491.Counter);
                            }
                            yield return Corner491(label,50,Turn491.Power);
                            yield return Corner491(label,65,Turn491.Power);
                            yield return Corner491(label,60,Turn491.Lift);
                            yield return Corner491(label,72,Turn491.Brake);
                            yield return Corner491(label,72,Turn491.Wet);
                            yield return Corner491(label,65,Turn491.Gravel);
                            yield return Corner491(label,130,Turn491.Small);
                            if(tune18.Layout==AxleDrive.RWD)yield return Corner491(label,60,Turn491.Hold);
                        }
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
            Check491(passed491,$"done cars={cars}/21 fullLock={locks}/84 failed={failures491}");
        }

        IEnumerator Start491(float kmh,float grade=0){
            yield return Drive10Start(kmh/3.6f,tilt:grade,settle:.75f,yieldEvery:100);
            // Start on rolling tires so the first contact isn't a locked-wheel stop.
            RollingWheels491(speed);
            Check491(motoring&&UsingNativeWheels&&Mathf.Abs(Drive10Flat*3.6f-kmh)<1,
                $"{tune18.Name} entry={Drive10Flat*3.6f:F1}/{kmh:F0}km/h");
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
            float sprint0=0,top0=0,stop0=0,hill0=0;
            try{
                for(int run=0;run<2;run++){
                    tune18=run==0?Control491():fitted;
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
                        Within491(stop,stop0)&&Within491(hill,hill0),
                        $"{label} base/current 0-100={sprint0:F2}/{sprint:F2}s top={3.6f*top0:F1}/{3.6f*top:F1}km/h "+
                        $"100-0={stop0:F2}/{stop:F2}m hill 8deg at 5s={hill0:F2}/{hill:F2}m/s");
                }
            }finally{tune18=fitted;Tune18Weigh();}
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

        // Measure the path at the rear axle separately from body sideslip and heading change.
        IEnumerator Corner491(string label,int kmh,Turn491 test){
            bool full=test==Turn491.Full,tap=test==Turn491.Tap||test==Turn491.Counter;
            bool counter=test==Turn491.Counter||test==Turn491.Power||test==Turn491.Gravel;
            bool coast=test==Turn491.Coast,limit=test==Turn491.Lock,balance=test==Turn491.Balance;
            float wet=test==Turn491.Wet?1:0;
            drive10Forced=(int)(test==Turn491.Gravel?Drive10Surface.Gravel:Drive10Surface.Asphalt);
            rain=Valley.Wet=wet;
            yield return Start491(kmh);
            int release=balance?180:full?110:tap?35:limit?300:coast?120:test==Turn491.Hold?400:
                test==Turn491.Small?7:test==Turn491.Brake?65:155;
            int airborne=0,corrections=0,locked=0,powered=0,pulls=0;
            float opposite=test==Turn491.Counter||balance?-.5f:-1;
            float last=Drive10Yaw,headingChange=0,peak=0,rear=0,front=0,rate=0,roll=0,held=0;
            float afterLift=0,beforeLift=0,afterRelease=0,bodyHeld=0;
            int poweredOpposite=0;
            bool sane=true;
            var hub=(tires[2].transform.localPosition+tires[3].transform.localPosition)*.5f;
            for(int i=0;i<release+160;i++){
                bool pulling=(full||tap)&&i>=10&&i<release;
                // Repeat Power, keeping the gas down for a quarter second of opposite lock.
                float steer=i<release?1:counter&&i<release+25?opposite:0;
                if(balance&&i>=155&&i<release)steer=opposite;
                if(steer<0)corrections++;
                float gas=i>=release||coast||full||tap||test==Turn491.Lift&&i>=55?0:
                    test==Turn491.Brake&&i>=30?-1:1;
                rain=Valley.Wet=wet;
                Motor(Step,gas,steer,pulling);
                if(!Drive10Sane||!motoring){sane=false;break;}
                int down=0;
                for(int j=0;j<4;j++)if(tires[j].isGrounded)down++;
                if(down<=2)airborne++;
                if(pulling){
                    if(tires[2].brakeTorque>=tune18.Hand[1]&&tires[3].brakeTorque>=tune18.Hand[1])pulls++;
                    if(Mathf.Abs(tires[2].rpm)<20&&Mathf.Abs(tires[3].rpm)<20)locked++;
                }
                if(tires[0].motorTorque>0||tires[2].motorTorque>0)powered++;
                var rot=chassis.rotation;
                roll=Mathf.Max(roll,Mathf.Abs(Mathf.Atan2((rot*Vector3.right).y,(rot*Vector3.up).y)*Mathf.Rad2Deg));
                float now=Drive10Yaw;
                headingChange+=Mathf.DeltaAngle(last,now);last=now;
                float beta=Mathf.Abs(Drive10Beta);
                rate=Mathf.Max(rate,Mathf.Abs(chassis.angularVelocity.y)*Mathf.Rad2Deg);
                if(i==release+44)afterRelease=beta;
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
            bool ok=sane&&airborne==0&&roll<90&&(!counter||corrections==25);
            if(limit)ok&=powered>0&&rate>1;
            else if(coast)ok&=peak<=8;
            else if(full||tap)ok&=pulls==release-10&&settled&&(full?headingChange>=70&&headingChange<=120:
                headingChange>=15&&headingChange<=30);
            else if(balance)ok&=corrections==25&&poweredOpposite>=10&&bodyHeld>=15&&bodyHeld<=25&&settled;
            else if(test==Turn491.Power){
                ok&=powered>100&&settled;
                if(tune18.Layout==AxleDrive.RWD)ok&=rear>=15&&rear<=35&&held>=10;
                else if(tune18.Layout==AxleDrive.FWD)ok&=front>rear&&rear<10;
                else ok&=rear>=4&&rear<15;
            }else if(test==Turn491.Lift){
                ok&=settled&&(tune18.Layout!=AxleDrive.FWD||afterLift>beforeLift&&afterLift<12);
            }else if(test==Turn491.Brake)ok&=Drive10Flat<kmh/3.6f&&settled;
            else if(test==Turn491.Small)ok&=peak<8&&settled;
            else if(test==Turn491.Hold)ok&=powered>300&&peak<45;
            else ok&=powered>0&&settled;
            Check491(ok,$"{label} {HandlingProfile} {kmh}km/h {test} front/rear/held={front:F1}/{rear:F1}/{held:F1} "+
                $"body={peak:F1} "+(balance?$"heldBody={bodyHeld:F1} onPowerOpposite={poweredOpposite} ":"")+
                $"lift={beforeLift:F1}/{afterLift:F1} yaw={headingChange:F1}deg peak={rate:F1}deg/s "+
                $"at450ms={afterRelease:F1} end={final:F1}deg/{yawRate:F1}deg/s counter={corrections} "+
                $"pull={pulls*Step:F2}s locked={locked} roll={roll:F1} twoOff={airborne}");
        }
    }
}
#endif
