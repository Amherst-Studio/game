using UnityEngine;

namespace Amherst {
    // Carfeel: an engine and an automatic gearbox over the stock torque law. The game still
    // decides how much drive the car has at a given speed; the gearbox shapes it (engine curve,
    // a short cut on each shift, a soft clutch from rest) and replaces the coasting brake with
    // rpm-dependent engine braking. Service brake, handbrake and tyres are left alone.
    public sealed partial class Homecoming {
        sealed class GearSet {
            public float idle,redline,cruiseUp,cut,peak,peakAt,fall,launch;
            public float[] top;   // road speed (m/s) at the redline, per forward gear
            public float reverse;
        }
        // Coupe: six long gears, broad and relaxed. Valley GT: seven closer gears, revvier, quicker shifts.
        static readonly GearSet coupeGears=new GearSet{idle=780,redline=6500,cruiseUp=2500,cut=.17f,
            peak=1.09f,peakAt=.62f,fall=.55f,launch=.82f,top=new[]{16.5f,25f,33f,40f,47f,55f},reverse=13};
        static readonly GearSet gtGears=new GearSet{idle=950,redline=7600,cruiseUp=3000,cut=.11f,
            peak=1.13f,peakAt=.72f,fall=.78f,launch=.80f,top=new[]{16.5f,24.5f,31.5f,37.5f,43f,49f,56f},reverse=13};
        const float ShiftGap=1.5f;
        GearSet Gears=>tune18Gears??(touring?coupeGears:gtGears);
        int gear=1,shifts;
        float rpm=780,shiftAge=9,shiftCut,demand;
        bool feelReady;
#if AMHERST_TESTS
        long feelTicks;int feelFrames;
#endif

        static float Curve(GearSet set,float revs){
            float x=revs/set.redline-set.peakAt;
            return Mathf.Max(.8f,set.peak-set.fall*x*x);
        }
        void GearboxStep(float step,float u,float pedal,bool brakes){
            if(Burnout20Revs(step)||Manual20Step(step,u,pedal,brakes))return;
            var set=Gears;
            float v=Mathf.Abs(u),press=Mathf.Abs(pedal);
            float wait=ShiftGap;ShiftDrive21(ref v,ref wait);
            gear=Mathf.Min(gear,set.top.Length);
            shiftAge+=step;shiftCut=Mathf.Max(0,shiftCut-step);
            // The box listens to a settled pedal, so feathering the key does not make it hunt.
            demand=Mathf.MoveTowards(demand,brakes?0:Mathf.Clamp01(pedal),step*(pedal>demand?1.7f:.9f));
            bool backward=u<-.3f||(v<1&&pedal<-.05f);
            if(backward){gear=-1;}
            else if(v<1||gear<1){
                // At a standstill the box simply waits in first: not a shift.
                if(gear!=1&&v<1)gear=1;
                else if(gear<1)gear=1;
            }else if(shiftAge>=wait){
                float drive=demand;
                float up=Mathf.Lerp(set.cruiseUp,set.redline*.91f,drive);
                float now=set.redline*v/set.top[gear-1];
                if(!brakes&&pedal>.1f&&gear<set.top.Length&&now>up){
                    gear++;shiftAge=0;shiftCut=set.cut;shifts++;
                }else if(gear>1&&now<(brakes?set.redline*.43f:Mathf.Lerp(set.idle*2.3f,set.redline*.47f,drive))){
                    // Coming down, take as many gears as keep the revs comfortable.
                    int want=gear;
                    float ceiling=Mathf.Lerp(set.redline*.6f,set.redline*.86f,drive);
                    while(want>1&&set.redline*v/set.top[want-2]<ceiling){
                        want--;
                        if(set.redline*v/set.top[want-1]>set.idle*2.6f)break;
                    }
                    if(want!=gear){gear=want;shiftAge=0;shiftCut=set.cut*.7f;shifts++;}
                }
            }
            float ratio=gear<0?set.reverse:set.top[Mathf.Max(1,gear)-1];
            float target=Mathf.Max(set.idle,set.redline*v/ratio);
            // Slipping clutch from rest, and a free rev under handbrake.
            if((gear==1||gear<0)&&!brakes)target=Mathf.Max(target,set.idle+press*(set.redline*.36f-set.idle));
            target=Mathf.Min(target,set.redline);
            rpm=Mathf.Clamp(Mathf.Lerp(rpm,target,1-Mathf.Exp(-step*14)),set.idle,set.redline);
        }
        void PublishEngine(float pedal,bool brakes){
            bool off=walking;
            Valley.Rpm=off?0:rpm;Valley.Gear=off?0:gear;
            Valley.Throttle=off?0:pedal;
            Valley.Load=off||brakes?0:Mathf.Abs(pedal)*(shiftCut>0?.2f:1);
            Valley.Steer=steering;Valley.Braking=braking;
        }

        partial void CarFeelStart(){
            Valley.EngineOwned=true;
            rpm=Gears.idle;gear=1;shiftAge=9;shiftCut=0;feelReady=true;
            ResetSway();ResetSeat();
            Debug.Log($"AMHERST carfeel ready: {coupeGears.top.Length} coupe gears, {gtGears.top.Length} GT gears, 3 views, look back Q");
        }
        partial void CarFeelLoad(Valley.Store s){cockpit=s.GetBool("carfeel.cockpit");chase33=s.GetInt("view.drive");if(chase33<0||chase33>ViewLow&&chase33!=ViewCinema)chase33=0;stroll33=Mathf.Clamp(s.GetInt("view.foot"),0,2);}
        partial void CarFeelSave(Valley.Store s){s.SetBool("carfeel.cockpit",cockpit);s.SetInt("view.drive",chase33);s.SetInt("view.foot",stroll33);Upgrades20Write();}
        partial void CarFeelTorque(float gas,float forwardSpeed,bool handbrake,ref float torque,ref float brake){
            if(!feelReady)return;
            var set=Gears;
            float v=Mathf.Abs(forwardSpeed);
            // Once rolling, the driven wheels can outrun the launch clutch.
            if(burnout20Mode==Burnout20Stand&&gear==1&&torque>0)
                torque*=Clutch491(Manual20Mode?Manual20Gears:set);
            else if(Manual20Torque(v,ref torque)){}
            else if(torque>0&&gear>0){
                float pull=Curve(set,rpm);
                pull*=Mathf.Lerp(set.launch,1,Mathf.Clamp01(v/7));
                if(shiftCut>0)pull*=.3f;
                torque*=pull;
            }
            // Lift-off: the engine holds the car back harder the faster it spins.
            if(pedals.Coasting&&!handbrake&&v>=DrivePedals.Stopped)
                brake=Mathf.Lerp(tune18.Coast[0],tune18.Coast[1],Mathf.InverseLerp(set.idle,set.redline*.85f,rpm));
        }
        partial void CarFeelStep(float step){
            if(!feelReady)return;
#if AMHERST_TESTS
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            float u=Vector3.Dot(chassis.linearVelocity,chassis.rotation*Vector3.forward);
            GearboxStep(step,u,throttle,braking);
            PublishEngine(throttle,braking&&burnout20Mode==0);
            SwayStep(step,u,chassis.angularVelocity.y);
#if AMHERST_TESTS
            feelTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
#endif
        }
        partial void CarFeelTick(float dt){
            if(!feelReady)return;
#if AMHERST_TESTS
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            Upgrades20Tick(dt);
            Untilt();
            if(!motoring){
                float pedal=cruise&&!walking?.3f:0;
                float u=walking?0:speed;
                GearboxStep(dt,u,pedal,braking&&cruise);
                PublishEngine(pedal,false);
                float turning=0;
                if(dt>0){turning=Angle(swayHeading,heading)/dt;swayHeading=heading;}
                for(float left=dt;left>0;left-=.01f){
                    float s=Mathf.Min(.01f,left);
                    SwayStep(s,u,cruise?Mathf.Clamp(turning,-1.5f,1.5f):0);
                }
            }else swayHeading=heading;
#if AMHERST_TESTS
            feelFrames++;
            feelTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
#endif
        }
        partial void CarFeelLate(float dt){
            if(!feelReady)return;
#if AMHERST_TESTS
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            Tilt();
            Doors18Late();
            SeatLate();
            Burnout20Smoke(dt);
            Drive10Late(dt);
#if AMHERST_TESTS
            feelTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
#endif
        }
        partial void CarFeelReset(){
            if(!feelReady)return;
            ResetSway();ResetSeat();
            gear=1;rpm=Gears.idle;shiftAge=9;shiftCut=0;
            PublishEngine(0,false);
        }
        partial void CarFeelDispose(){
            feelReady=false;Valley.EngineOwned=false;
            ShowHead();
            Drive10Dispose();
        }
    }
}
