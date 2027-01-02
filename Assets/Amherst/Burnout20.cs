using System;
using UnityEngine;

namespace Amherst
{
    // When both pedals are held, brake the non-driven axle and let actual wheel
    // torque, load and surface grip determine whether a tyre spins. Rally cars
    // retain left-foot braking. Above the speed limit, the brake wins.
    public sealed partial class Homecoming
    {
        const float Burnout20Wait=.15f,Burnout20Slow=4.2f,Burnout20Fast=19.4f;    // s, m/s (15 and 70 km/h)
        const int Burnout20Stand=1,Burnout20Slide=2;

        float burnout20Go,burnout20Stop,burnout20Both,burnout20Age,burnout20Spin;
        int burnout20Mode;
        bool burnout20BrakeWins,burnout20Weak,burnout20Dead,burnout20Cheered,burnout20Cheer;
        internal int burnout20Puffs;
        internal static float Burnout20Squeal;

        internal float Burnout20Buzz=>burnout20Mode==0?0:Mathf.Clamp01((burnout20Spin-1)/9);
        // Somebody near may say something about it (Talk16.cs), once for each long one.
        internal bool Burnout20TakeCheer(){bool say=burnout20Cheer;burnout20Cheer=false;return say;}
        bool Burnout20Wanted=>Upgrades20.On&&!RallyDrive21&&burnout20Go>.35f&&burnout20Stop>.15f;

        // The two pedals by themselves: the game's own "gas" is their difference.
        void Burnout20Input(){
            float go=I1Held(Cmd.Forward)||I1Held(Cmd.Up)?1:0,stop=I1Held(Cmd.ReverseDrop)||I1Held(Cmd.Down)?1:0;
            if(Pad16.On&&(!testing||Pad16.Testing)){go=Mathf.Max(go,Actions.Axis(Cmd.Gas));stop=Mathf.Max(stop,Actions.Axis(Cmd.Brake));}
            if(!GameOwnsInput||walking){go=stop=0;}
            burnout20Go=go;burnout20Stop=stop;
            if(walking||!motoring)Burnout20Reset();
        }
        void Burnout20Reset(){
            burnout20Mode=0;burnout20Both=burnout20Age=burnout20Spin=0;burnout20BrakeWins=false;Burnout20Squeal=0;
            if(burnout20Light)burnout20Light.enabled=false;
        }
        // Every physics step, before the pedals are read as one: what "gas" is to mean now.
        float Burnout20Gas(float gas,float u,bool handbrake){
            if(!Upgrades20.On||RallyDrive21){burnout20Mode=0;return gas;}
            try{return Burnout20Pedals(gas,u,handbrake);}
            catch(Exception e){Cars20Fail(e);return gas;}
        }
        float Burnout20Pedals(float gas,float u,bool handbrake){
            float v=Mathf.Abs(u);
            bool both=Burnout20Wanted&&!handbrake&&p1MenuBrake==0&&gear>0&&!manual20Stalled&&u>-1;
            if(!both){
                burnout20Both=0;burnout20BrakeWins=false;
                if(burnout20Mode!=0)Burnout20Ended();
                burnout20Mode=0;
                return gas;
            }
            burnout20Both+=Step;
            // Both held never reverses.
            if(burnout20Mode==0&&v>=DrivePedals.Stopped&&burnout20Both<Burnout20Wait)return gas;
            if(burnout20Mode==0&&v>Burnout20Fast)burnout20BrakeWins=true;
            if(burnout20BrakeWins||v>Burnout20Fast+2){
                if(burnout20Mode!=0)Burnout20Ended();
                burnout20Mode=0;burnout20BrakeWins=true;
                return u>.5f?-1:0;
            }
            if(burnout20Mode!=Burnout20Stand&&burnout20Mode!=Burnout20Slide){
                burnout20Mode=v<Burnout20Slow?Burnout20Stand:Burnout20Slide;burnout20Age=0;burnout20Cheered=false;
                Burnout20Car();
            }else if(burnout20Mode==Burnout20Slide&&v<Burnout20Slow-1)burnout20Mode=Burnout20Stand;
            else if(burnout20Mode==Burnout20Stand&&v>Burnout20Slow+2)burnout20Mode=Burnout20Slide;
            if(chassis.IsSleeping())chassis.WakeUp();
            if(burnout20Mode==Burnout20Stand&&!Manual20Mode)gear=1;
            burnout20Age+=Step;
            if(burnout20Age>=5&&!burnout20Cheered){burnout20Cheered=true;burnout20Cheer=true;}
            // A weak engine against the brakes: a manual dies of it.
            if((burnout20Weak||burnout20Dead)&&burnout20Mode==Burnout20Stand&&burnout20Age>2.2f&&Manual20Mode){
                manual20Stalled=true;manual20Starter=0;manual20Stalls++;rpm=0;burnout20Mode=0;burnout20Both=0;
                Tell("The engine gave up and stalled",3);
            }
            return burnout20Mode==0?0:burnout20Go;
        }
        void Burnout20Ended(){burnout20Age=0;}
        // What this car can do, as built and on what it stands on.
        void Burnout20Car(){
            var row=tune18;
            // Power against weight (your own two have no power figure: strong). Sticky tires ask for more.
            float power=row.Power>0?row.Power/row.Mass:150*row.Torque/1070;
            float grip=Upgrades20Grip(Drive10Surface.Asphalt);
            power/=grip*grip*grip*grip*(1-.25f*drive10Wetness);
            burnout20Weak=row.Layout!=AxleDrive.AWD&&power<50;
            burnout20Dead=row.Layout==AxleDrive.AWD&&power<75;
        }
        // Open the front clutch during a standing AWD burnout so the front brakes can hold.
        float AxleShare571(int axle){
            var drive=tune18.Drive;
            if(burnout20Mode==Burnout20Stand&&tune18.Layout==AxleDrive.AWD)
                return axle==0?0:drive[0]+drive[1];
            return drive[axle];
        }
        bool Burnout20Driven(int wheel)=>AxleShare571(wheel>>1)>0;
        float Burnout20Brake(int i,float demand){
            if(braking||Wreck31Current?.Dead==true)return demand;
            if(Burnout20Driven(i)&&(burnout20Mode==Burnout20Stand||tune18.Layout!=AxleDrive.AWD))return 0;
            return Mathf.Max(demand,tune18.Brake*tune18.BrakeShare[i>>1]*Mathf.Clamp01(burnout20Stop));
        }
        // The clutch can transmit full engine torque until the wheels catch the flywheel.
        float Clutch491(GearSet set){
            float first=set.top[0];
            float flywheel=first*rpm/set.redline;
            float slip=flywheel-DrivenDrive21(0);
            return Curve(set,rpm)*Mathf.Clamp01(slip/(first*.15f));
        }
        // The engine against the limiter. True when it did the gearbox's work.
        bool Burnout20Revs(float step){
            if(burnout20Mode!=Burnout20Stand&&burnout20Mode!=Burnout20Slide)return false;
            var set=Manual20Mode?Manual20Gears:Gears;
            gear=Mathf.Max(1,gear);shiftCut=0;shiftAge+=step;
            manual20Rev=manual20Launch=0;
            float target=burnout20Dead?set.redline*.45f:burnout20Weak?set.redline*(.6f+.04f*Mathf.Sin(Valley.Time*23))
                :set.redline-120-320*Mathf.Abs(Mathf.Sin(Valley.Time*34));
            rpm=Mathf.Lerp(rpm,target,1-Mathf.Exp(-step*9));
            return true;
        }
        // Seen from behind, the plume stands between the driver and their own car: thinner there.
        float Burnout20See(in Vector3 forward){
            var from=lens.transform.position-chassis.position;from.y=0;
            return Mathf.Lerp(1,.28f,Mathf.Clamp01((-Vector3.Dot(from.normalized,forward)-.4f)*2));
        }
        // Once a frame: thick smoke (spray in the wet, dirt off the road) from each spinning wheel.
        void Burnout20Smoke(float dt){
            if(!Upgrades20.On||Valley.Headless){Burnout20Squeal=0;return;}
            try{Burnout20Plumes(dt);}
            catch(Exception e){Cars20Fail(e);}
        }
        void Burnout20Plumes(float dt){
            float most=0;
            if(motoring&&!walking&&burnout20Mode!=0)for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                if(!w.grounded)continue;
                float slip=w.slideSpeed;
                most=Mathf.Max(most,slip);
                if(slip<2.5f||dt<=0||!OnSpray18)continue;
                burnout20Puffs++;
                float heat=Mathf.Clamp01((slip-2.5f)/8),grown=Mathf.Clamp(burnout20Age/2.5f,.3f,1);
                var at=w.point+w.normal*.22f-w.forward*.25f;
                // Out to each side and low, so that the driver still sees the car from behind.
                var outward=chassis.rotation*(i%2==0?Vector3.left:Vector3.right);
                // Backward and pressed down against the smoke's own lift: it trails the car and leaves the body in view.
                var drift=Valley.Wind*.45f+outward*(2.5f*heat)-w.forward*(1+3*heat)+Vector3.down*.7f+chassis.linearVelocity*.15f;
                if(w.surface!=Drive10Surface.Asphalt)Drive10Emit(1,i,30*heat,dt,at,drift+Vector3.up*.6f,.3f,1.5f,.5f*(1-.8f*drive10Wetness));
                else{
                    float dry=1-.75f*drive10Wetness;
                    // The brake lamps are on: after dark they colour what rises behind the car.
                    if(i>=2)Spray18.Burnout20Tint=Color.Lerp(Color.white,new Color(1,.42f,.36f),Valley.Night);
                    Drive10Emit(0,i,(6+14*heat)*grown*dry,dt,at+outward*.25f-Vector3.up*.1f,drift,.12f+.08f*grown, .78f+.42f*grown,(.05f+.075f*grown)*dry*(1-.55f*Valley.Night)*Burnout20See(w.forward));
                    Spray18.Burnout20Tint=Color.white;
                    if(drive10Wetness>.3f)Drive10Emit(2,i,26*heat,dt,at-w.forward*.2f,-w.forward*3*heat+Vector3.up*1.6f,.24f,.6f,.3f*drive10Wetness);
                }
            }
            burnout20Spin=most;
            Burnout20Squeal=burnout20Mode!=0?Mathf.Clamp01((most-2)/5):0;
            Burnout20Lamp(most);
        }
        // Smoke has only the sky's dim light after dark, and reads black. The brake lamps light it: one small light
        // behind the tail, only while the car smokes at night.
        Light burnout20Light;
        void Burnout20Lamp(float slip){
            bool on=burnout20Mode!=0&&slip>2.5f&&Valley.Night>.2f;
            if(burnout20Light==null){
                if(!on)return;
                var made=new GameObject("Burnout 20 lamp glow");
                burnout20Light=made.AddComponent<Light>().TownLight();
                burnout20Light.type=LightType.Point;burnout20Light.shadows=LightShadows.None;burnout20Light.useColorTemperature=false;
                burnout20Light.range=7;burnout20Light.color=new Color(1,.5f,.42f);
            }
            burnout20Light.enabled=on;
            if(!on)return;
            burnout20Light.transform.position=chassis.position+chassis.rotation*new Vector3(0,.8f,-3);
            burnout20Light.intensity=LampLight(5000)*Valley.Night*Mathf.Clamp01((slip-2.5f)/6);
        }
        // Standing still a tire scrubs a patch: the mark point is walked back and forth once.
        Vector3 Burnout20Scrub(in Vector3 forward)=>burnout20Mode==Burnout20Stand?forward*Mathf.Clamp(burnout20Age*.9f-.45f,-.45f,.2f):Vector3.zero;
    }
}
