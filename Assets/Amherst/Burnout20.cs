using System;
using UnityEngine;

namespace Amherst
{
    // Both pedals at once. Standing: the driven wheels break loose (their real spin in the tire model) while the
    // car creeps, turns donuts or stays put, by its drive. Rolling: a power slide to hold and catch. Too fast, the
    // brake wins. One pedal alone, or an overlap shorter than .15 s, is as without this. The wheels stand on their
    // WheelColliders and spin in Drive10's tyre model; rally cars keep their own left-foot braking.
    public sealed partial class Homecoming
    {
        const float Burnout20Wait=.15f,Burnout20Slow=4.2f,Burnout20Fast=19.4f;    // s, m/s (15 and 70 km/h)
        const int Burnout20Stand=1,Burnout20Slide=2,Burnout20Launch=3;
        const int Burnout20Rear=0,Burnout20Front=1,Burnout20All=2;

        float burnout20Go,burnout20Stop,burnout20Both,burnout20Age,burnout20Off,burnout20Spin,burnout20Pace;
        int burnout20Mode,burnout20Drive;
        bool burnout20BrakeWins,burnout20Weak,burnout20Dead,burnout20Cheered,burnout20Cheer;
        internal int burnout20Puffs;
        internal static float Burnout20Squeal;

        internal float Burnout20Buzz=>burnout20Mode==0?0:Mathf.Clamp01((burnout20Spin-1)/9);
        internal bool Burnout20Smoking=>burnout20Mode!=0&&burnout20Spin>2.5f;
        internal bool Burnout20SmokingFront=>burnout20Drive==Burnout20Front;
        // Somebody near may say something about it (Talk16.cs), once for each long one.
        internal bool Burnout20TakeCheer(){bool say=burnout20Cheer;burnout20Cheer=false;return say;}
        bool Burnout20Wanted=>Upgrades20.On&&!RallyDrive21&&burnout20Go>.35f&&burnout20Stop>.15f;

        // The two pedals by themselves: the game's own "gas" is their difference.
        void Burnout20Input(){
            float go=I1Held(Cmd.Forward)||I1Held(Cmd.Up)?1:0,stop=I1Held(Cmd.ReverseDrop)||I1Held(Cmd.Down)?1:0;
            if(Pad16.On&&(!testing||Pad16.Testing)){go=Mathf.Max(go,Actions.Axis(Cmd.Gas));stop=Mathf.Max(stop,Actions.Axis(Cmd.Brake));}
            if(coop16Menu||walking||page!=0){go=stop=0;}
            burnout20Go=go;burnout20Stop=stop;
            if(walking||!motoring)Burnout20Reset();
        }
        void Burnout20Reset(){
            burnout20Mode=0;burnout20Both=burnout20Age=burnout20Spin=0;burnout20BrakeWins=false;Burnout20Squeal=0;
            if(burnout20Light)burnout20Light.enabled=false;
        }
        // Every physics step, before the pedals are read as one: what "gas" is to mean now.
        float Burnout20Gas(float gas,float u,bool handbrake){
            if(!Upgrades20.On||!Drive10On||RallyDrive21){burnout20Mode=0;return gas;}
            try{return Burnout20Pedals(gas,u,handbrake);}
            catch(Exception e){Cars20Fail(e);return gas;}
        }
        float Burnout20Pedals(float gas,float u,bool handbrake){
            float v=Mathf.Abs(u);
            bool both=Burnout20Wanted&&!handbrake&&gear>0&&!manual20Stalled&&u>-1;
            if(!both){
                burnout20Both=0;burnout20BrakeWins=false;
                if(burnout20Mode==Burnout20Stand||burnout20Mode==Burnout20Slide){
                    Burnout20Ended();
                    // Brake let go with the throttle still down: off it goes, wheels still spinning.
                    if(burnout20Go>.35f&&burnout20Spin>2){burnout20Mode=Burnout20Launch;burnout20Off=1;}else burnout20Mode=0;
                }else if(burnout20Mode==Burnout20Launch){
                    burnout20Off-=Step/1.6f;
                    if(burnout20Off<=0||burnout20Go<.3f||burnout20Stop>.15f)burnout20Mode=0;
                }
                return gas;
            }
            burnout20Both+=Step;
            // Both held never reverses.
            if(burnout20Both<Burnout20Wait)return v<.5f&&gas<0?0:gas;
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
            if(burnout20Age==0)burnout20Pace=v;
            burnout20Age+=Step;
            if(burnout20Age>=5&&!burnout20Cheered){burnout20Cheered=true;burnout20Cheer=true;}
            // A weak engine against the brakes: a manual dies of it.
            if((burnout20Weak||burnout20Dead)&&burnout20Mode==Burnout20Stand&&burnout20Age>2.2f&&Manual20Mode){
                manual20Stalled=true;manual20Starter=0;manual20Stalls++;rpm=0;burnout20Mode=0;burnout20Both=0;
                Tell("The engine gave up and stalled",3);
            }
            return 0;
        }
        void Burnout20Ended(){burnout20Age=0;}
        // What this car can do, as built and on what it stands on.
        void Burnout20Car(){
            var row=tune18;
            float rear=row.Drive[1]/Mathf.Max(.01f,row.Drive[0]+row.Drive[1]);
            burnout20Drive=rear>=.8f?Burnout20Rear:rear<=.1f?Burnout20Front:Burnout20All;
            // Power against weight (your own two have no power figure: strong). Sticky tires ask for more.
            float power=row.Power>0?row.Power/row.Mass:150*row.Torque/1070;
            float grip=Upgrades20Grip(Drive10Surface.Asphalt);
            power/=grip*grip*grip*grip*(1-.25f*drive10Wetness);
            burnout20Weak=burnout20Drive!=Burnout20All&&power<50;
            burnout20Dead=burnout20Drive==Burnout20All&&power<75;
        }
        bool Burnout20Driven(int wheel)=>burnout20Drive==Burnout20All||(wheel<2)==(burnout20Drive==Burnout20Front);
        // Speed at the tread the engine can wind a wheel to: the limiter in first.
        float Burnout20Limit(float u){
            if(burnout20Dead)return 0;
            if(burnout20Mode==Burnout20Slide)return Mathf.Abs(u)+(burnout20Weak?2:7);
            float most=burnout20Weak?4:burnout20Drive==Burnout20All?12*Mathf.Clamp01(4-burnout20Age):15;
            return Mathf.Max(most,Mathf.Abs(u));
        }
        // Instead of the torque and brake of the pedals: per wheel, from Drive10Step.
        void Burnout20Wheel(int i,float radius,float u,float omega,ref float drive,ref float demand){
            var row=tune18;
            float full=(burnout20Weak?1.35f:1.6f)*row.GripX*row.Mass*9.81f*.25f*radius*Mathf.Clamp01(burnout20Go);
            if(burnout20Mode==Burnout20Launch){
                if(!Burnout20Driven(i)||burnout20Dead)return;
                // Still on the engine's side of the limiter: it cannot wind them up past first gear.
                if(omega*radius<Mathf.Max(burnout20Weak?4:15,Mathf.Abs(u)+5))drive=Mathf.Max(drive,full*burnout20Off*burnout20Off);
                else drive=0;
                return;
            }
            demand=0;drive=0;
            if(!Burnout20Driven(i))return;
            float limit=Burnout20Limit(u),tread=omega*radius;
            if(limit>.5f&&tread<limit)drive=full;
        }
        // What of a wheel's force reaches the body while the pedals fight.
        void Burnout20Force(int i,float turn,ref float along,ref float side){
            if(burnout20Mode==Burnout20Launch)return;
            bool driven=Burnout20Driven(i),steer=Mathf.Abs(turn)>.2f;
            along=0;
            if(burnout20Mode==Burnout20Slide)side*=driven?burnout20Drive==Burnout20Front?.7f:.5f:1;
            else if(steer&&burnout20Drive!=Burnout20Front&&!burnout20Weak&&!burnout20Dead)side*=driven?.2f:.45f;
        }
        // The brakes, the creep, the donut and the slide, as forces on the body. Once a step.
        void Burnout20Body(float turn,float u){
            if(burnout20Mode!=Burnout20Stand&&burnout20Mode!=Burnout20Slide)return;
            var rot=chassis.rotation;
            Vector3 ahead=rot*Vector3.forward,right=rot*Vector3.right;
            float side=Vector3.Dot(chassis.linearVelocity,right),yaw=chassis.angularVelocity.y,mass=chassis.mass;
            bool loose=burnout20Drive!=Burnout20Front&&!burnout20Weak&&!burnout20Dead;
            if(burnout20Mode==Burnout20Stand){
                bool steer=loose&&Mathf.Abs(turn)>.2f;
                // The brake's share says how firmly it stands.
                float creep=loose?(steer?2.8f:.9f)*Mathf.Lerp(1.8f,.8f,burnout20Stop)*burnout20Go:0;
                if(loose&&burnout20Drive==Burnout20All)creep*=.6f;
                chassis.AddForce(ahead*(mass*Mathf.Clamp((creep-u)*4,-7,4)));
                float want=steer?turn*(burnout20Drive==Burnout20All?.6f:1.5f):0;
                if(burnout20Drive==Burnout20Front)want=.45f*Mathf.Sin(Valley.Time*8)*Mathf.Clamp01(burnout20Spin/8);   // squirms
                // Round the front wheels: the tail goes out.
                chassis.AddForce(right*(mass*Mathf.Clamp((-want*1.35f*(loose?1:0)-side)*5,-6,6)));
                chassis.AddTorque(Vector3.up*Mathf.Clamp((want-yaw)*5,-6,6),ForceMode.Acceleration);
                return;
            }
            // The brake still takes a little speed, about 1 m/s every second: the engine makes up the rest of what
            // sliding tires would lose.
            burnout20Pace=Mathf.Max(0,burnout20Pace-1.1f*Step);
            var going=chassis.linearVelocity;going.y=0;
            float flat=going.magnitude;
            if(flat>1)chassis.AddForce(going/flat*(mass*Mathf.Clamp((burnout20Pace-flat)*3,-3,7)));
            if(!loose)return;
            float slip=Drive10Slide()*Mathf.Deg2Rad;
            // Steering into the turn holds the slide, steering against it catches it.
            bool steered=Mathf.Abs(turn)>.2f,into=steered&&turn*slip<=.05f;
            float held=into?-turn*.48f:0;
            float rate=(into?turn*Mathf.Min(.75f,7/Mathf.Max(4,u)):0)+2.4f*(slip-held);
            chassis.AddTorque(Vector3.up*Mathf.Clamp((rate-yaw)*5,-8,8),ForceMode.Acceleration);
        }
        // The engine against the limiter. True when it did the gearbox's work.
        bool Burnout20Revs(float step){
            if(burnout20Mode!=Burnout20Stand&&burnout20Mode!=Burnout20Slide)return false;
            var set=Manual20Mode?Manual20Gears:Gears;
            gear=Mathf.Max(1,gear);shiftCut=0;shiftAge+=step;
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
                    Drive10Emit(0,i,(12+22*heat)*grown*dry,dt,at+outward*.25f-Vector3.up*.1f,drift,.12f+.08f*grown,1+.6f*grown,(.07f+.09f*grown)*dry*(1-.55f*Valley.Night)*Burnout20See(w.forward));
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
                burnout20Light=made.AddComponent<Light>();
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
        // A partner's car: the channel says only that it smokes, and from which end.
        void Burnout20Partner(in Matrix4x4 pose,bool front,float dt){
            if(Valley.Headless||!OnSpray18)return;
            for(int s=0;s<2;s++){
                var at=pose.MultiplyPoint3x4(new Vector3(s==0?-.82f:.82f,.22f,front?1.35f:-1.55f));
                if((at-lens.transform.position).sqrMagnitude<150*150)Drive10Emit(0,s,24,dt,at,
                    Valley.Wind*.45f-pose.MultiplyVector(Vector3.forward)*2+Vector3.down*.5f,.24f,1.8f,.2f);
            }
        }
    }
}
