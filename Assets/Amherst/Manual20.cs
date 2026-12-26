using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst
{
    // Cars with a manual gearbox. Which cars: a trim of one body type, decided by type and paint alone, so
    // parked, driving, taken, left again and a co-op partner's all agree without anything being stored.
    // Shifting is sequential: one gear up or down per press. -nomanual20 takes the class out.
    public static class Manual20
    {
        public static readonly bool Off=Valley.Has("-nomanual20")||Valley.Off("manual20");
        const string Key="amherst.manual20.auto";
        static int auto=-1;
        // The setting "Manual cars: I shift / shift for me".
        public static bool ShiftForMe{
            get{if(auto<0)auto=Valley.Testing?0:PlayerPrefs.GetInt(Key,0);return auto==1;}
            set{auto=value?1:0;if(!Valley.Testing){PlayerPrefs.SetInt(Key,auto);PlayerPrefs.Save();}}
        }
        // Working vehicles and buses are never sold this way.
        public static bool Trimmable(VehicleTable row)=>row.Gears.Length>1&&row.Mass<2400&&row.Name!="police"&&row.Name!="taxi";
        // About one in eight of the cars on the road.
        public static bool Trim(int type,int paint){
            if(Off||type<0)return false;
            return ((paint+type*5)%8+8)%8==3&&Trimmable(Homecoming.Lean20Kind(type));
        }
        public static int Speeds(VehicleTable row)=>row.Name=="sedan"||row.Name=="wagon"||row.Name=="sedan3"||row.Name=="roadster"||row.Name=="coupe"?6:5;
        public static string Model(VehicleTable row){
            switch(row.Name){
                case "sedan":return "Touring sedan";
                case "sedan3":return "Sport sedan";
                case "hatchback":return "Club hatch";
                case "suv":return "Trail SUV";
                case "muscle":return "Touring coupe";
                case "wagon":return "Sport wagon";
                case "pickup":return "Ranch pickup";
                case "coupe":return "Valley coupe";
                case "roadster":return "Valley GT";
                default:return char.ToUpperInvariant(row.Name[0])+row.Name.Substring(1);
            }
        }
        public static string Name(VehicleTable row)=>Model(row)+", "+Speeds(row)+"-speed manual";
        // Road speed at the redline in each gear: from the row's first gear to its real top, in even steps.
        public static float[] Ratios(VehicleTable row){
            int n=Speeds(row);
            float first=row.Gears[0];
            float last=Mathf.Min(row.Gears[row.Gears.Length-1],row.Governor>0?row.Governor*1.08f:62);
            var top=new float[n];
            for(int i=0;i<n;i++)top[i]=first*Mathf.Pow(Mathf.Max(1.5f,last/first),i/(float)(n-1));
            return top;
        }
    }

    public sealed partial class Homecoming
    {
        GearSet manual20Set;
        VehicleTable manual20Row;
        float manual20Gas,manual20Rev,manual20Launch,manual20Bog,manual20Starter,manual20Grind;
        bool manual20Stalled,manual20Handbrake,manual20GasWas,manual20Told,manual20Was;
        internal int manual20Refused,manual20Stalls,manual20PadStep;

        // The car being driven has a manual box, whoever does the shifting.
        internal bool Manual20Car{get{
            if(Manual20.Off||missions13Lent)return false;
            if(Upgrades20Converted)return true;
            return street13Other&&!walking&&Manual20.Trim(street13Type,street13Paint);
        }}
        // The player shifts.
        internal bool Manual20Mode=>!walking&&!cruise&&!aboard14&&Manual20Car&&!Manual20.ShiftForMe;        // a ride drives itself
        internal bool Manual20Stalled=>manual20Stalled;
        internal int Manual20Gear=>gear;
        internal float Manual20Rpm=>rpm;
        internal void Manual20Pad(int step){manual20PadStep=step;}

        GearSet Manual20Gears{get{
            if(manual20Row!=tune18||manual20Set==null){
                manual20Row=tune18;
                var row=tune18;
                manual20Set=new GearSet{idle=row.Idle,redline=row.Redline,cruiseUp=row.CruiseUp,cut=row.ShiftCut*.65f,
                    peak=row.Peak,peakAt=row.PeakAt,fall=row.Fall,launch=row.Launch,top=Manual20.Ratios(row),reverse=row.ReverseTop};
            }
            return manual20Set;
        }}
        // Keys and the meaning of the pedals. gas: +1 throttle, -1 brake; with a manual box the brake never
        // reverses by itself, and in R the throttle drives backwards.
        void Manual20Input(ref float gas){
            bool mode=Manual20Mode;
            if(mode!=manual20Was){
                manual20Was=mode;manual20Stalled=false;manual20Rev=manual20Launch=manual20Bog=0;
                if(mode){
                    var top=Manual20Gears.top;
                    float v=Mathf.Abs(speed);
                    gear=1;while(gear<top.Length&&v>top[gear-1]*.9f)gear++;
                    if(!manual20Told){manual20Told=true;Tell(Pad16.UsingPad?"Manual gearbox: RB shifts up, LB shifts down":"Manual gearbox: Shift shifts up, Ctrl shifts down",5);}
                }else gear=Mathf.Max(1,gear);
                manual20PadStep=0;
            }
            if(!mode){manual20PadStep=0;return;}
            int step=manual20PadStep;manual20PadStep=0;
            if(Tap(Key.LeftShift)||Tap(Key.RightShift))step=1;
            if(Tap(Key.LeftCtrl)||Tap(Key.RightCtrl))step=-1;
            if(step!=0)Manual20Shift(step);
            manual20Gas=gas;manual20Handbrake=Held(Key.Space)||handbrakeInput;
            float u=motoring?Vector3.Dot(chassis.linearVelocity,chassis.rotation*Vector3.forward):speed;
            if(gear<0){
                if(gas>0)gas=-gas;
                else if(gas<0)gas=u<-.5f?-gas:0;
            }else if(gas<0&&u<.65f)gas=0;
        }
        internal bool Manual20Shift(int step){
            var set=Manual20Gears;
            float u=motoring?Vector3.Dot(chassis.linearVelocity,chassis.rotation*Vector3.forward):speed;
            int want=gear;
            if(step>0){
                if(gear<0){if(Mathf.Abs(u)>1){Manual20Refuse();return false;}want=1;}
                else want=Mathf.Min(set.top.Length,gear+1);
            }else{
                if(gear<0)return false;
                if(gear==1){if(Mathf.Abs(u)>1){Manual20Refuse();return false;}want=-1;}
                // A lower gear that would spin the engine past its limit does not go in.
                else if(u>set.top[gear-2]*1.03f){Manual20Refuse();return false;}
                else want=gear-1;
            }
            if(want==gear)return false;
            gear=want;shiftAge=0;shiftCut=set.cut;shifts++;manual20Bog=0;
            return true;
        }
        void Manual20Refuse(){
            manual20Refused++;manual20Grind=.3f;
            Tell("Too fast for that gear",1.2f);
        }
        // In place of the automatic's GearboxStep. True when it did the work.
        bool Manual20Step(float step,float u,float pedal,bool brakes){
            if(!Manual20Mode)return false;
            var set=Manual20Gears;
            float v=Mathf.Abs(u),press=Mathf.Abs(pedal);
            gear=Mathf.Clamp(gear,-1,set.top.Length);if(gear==0)gear=1;
            shiftAge+=step;shiftCut=Mathf.Max(0,shiftCut-step);manual20Grind=Mathf.Max(0,manual20Grind-step);
            float ratio=gear<0?set.reverse:set.top[gear-1];
            float wheel=set.redline*v/ratio;
            bool gasDown=manual20Gas>.3f;
            if(manual20Stalled){
                // Press the gas again: the starter turns for half a second.
                if(gasDown&&!manual20GasWas)manual20Starter=.5f;
                if(manual20Starter>0){
                    manual20Starter-=step;rpm=set.idle*.45f;
                    if(manual20Starter<=0){manual20Stalled=false;manual20Bog=0;rpm=set.idle;}
                }else rpm=0;
                manual20GasWas=gasDown;
                return true;
            }
            manual20GasWas=gasDown;
            // Handbrake and gas at a standstill: the engine revs, and how high decides the launch.
            if(manual20Handbrake&&gasDown&&v<1&&gear==1){
                manual20Rev=Mathf.MoveTowards(Mathf.Max(manual20Rev,set.idle),set.redline*.95f,set.redline*.6f*step);
                rpm=manual20Rev;manual20Launch=0;
                return true;
            }
            if(manual20Rev>0&&!manual20Handbrake){
                // Best at a bit over half; too high only spins the wheels.
                manual20Launch=gasDown?1-Mathf.Clamp01(Mathf.Abs(manual20Rev/set.redline-.55f)/.22f):0;
                manual20Rev=0;
            }
            if(!gasDown||v>14||gear!=1)manual20Launch=0;
            if(!manual20Handbrake)manual20Rev=0;
            float target=Mathf.Max(set.idle,wheel);
            if(gear==1||gear<0){
                if(!brakes)target=Mathf.Max(target,set.idle+press*(set.redline*.36f-set.idle));
                if(manual20Launch>0)target=Mathf.Max(target,set.redline*.55f);
                manual20Bog=0;
            }else if(wheel<set.idle*.75f){
                manual20Bog+=step*(press>.1f?1:2);
                target=set.idle*(.72f+.13f*Mathf.Sin(Valley.Time*31));
                if(manual20Bog>1.6f){manual20Stalled=true;manual20Starter=0;manual20Stalls++;rpm=0;
                    Tell(Pad16.UsingPad?"Stalled. Press RT again, then shift down with LB":"Stalled. Press W again, then shift down with Ctrl",3);return true;}
            }else manual20Bog=0;
            // The limiter: the needle bounces against the redline.
            if(target>=set.redline)target=set.redline-(press>.2f?260*Mathf.Abs(Mathf.Sin(Valley.Time*38)):0);
            rpm=Mathf.Clamp(Mathf.Lerp(rpm,target,1-Mathf.Exp(-step*16)),0,set.redline);
            return true;
        }
        // In place of the automatic's shaping of the drive. True when it did the work.
        bool Manual20Torque(float v,ref float torque){
            if(!Manual20Mode)return false;
            var set=Manual20Gears;
            if(manual20Stalled||manual20Rev>0){torque=0;return true;}
            if(gear<0||torque<=0)return true;
            float wheel=set.redline*v/set.top[Mathf.Clamp(gear,1,set.top.Length)-1];
            // Past the redline the fuel is cut: nothing shifts by itself.
            if(wheel>=set.redline*.995f){torque=0;return true;}
            float pull=Curve(set,gear==1?Mathf.Max(wheel,rpm):wheel)*1.08f;
            if(gear==1){
                pull*=Mathf.Lerp(set.launch,1,Mathf.Clamp01(v/7));
                if(manual20Launch>0)pull*=1+.3f*manual20Launch*Mathf.Clamp01(1-v/14);
            }else{
                // Too high a gear: little pull low down, less and less the lower the revs.
                pull*=Mathf.Lerp(.25f,1,Mathf.InverseLerp(set.idle*.7f,set.redline*.55f,wheel));
            }
            if(shiftCut>0)pull*=.25f;
            torque*=pull;
            return true;
        }
        static readonly string[] manual20Names={"R","N","1","2","3","4","5","6","7","8","9"};
        void Manual20Hud(){
            if(!Manual20Mode)return;
            var set=Manual20Gears;
            float x=W-384,y=H-150;      // left of the speed and rpm, clear of the car's name
            Fill(x,y,184,80,Glass);
            Fill(x,y,3,80,Gold);
            Text("GEAR",x+14,y+7,60,14,11,Gold,bold);
            Text(manual20Names[Mathf.Clamp(gear+1,0,manual20Names.Length-1)],x+14,y+17,60,60,52,manual20Grind>0?new Color(.93f,.27f,.19f):Milk,bold);
            // Shift light: mint while there is room, gold to shift, flashing red at the limiter.
            float share=rpm/set.redline;
            bool limit=share>.95f;
            Color light=manual20Stalled?new Color(.36f,.09f,.08f):limit?(Mathf.Sin(Valley.Time*30)>0?new Color(.93f,.27f,.19f):new Color(.36f,.09f,.08f))
                :share>.82f?Gold:share>.45f?Mint:Ink;
            Fill(x+78,y+12,92,22,light);
            Text(manual20Stalled?"STALLED":share>.82f&&gear>0&&gear<set.top.Length?"SHIFT UP":"MANUAL",x+78,y+38,96,14,11,Muted,bold);
            Text(Pad16.UsingPad?"RB up   LB down":"Shift up   Ctrl down",x+78,y+56,104,14,11,Mint,bold);
        }
    }

    public sealed partial class Pad16Host
    {
        float pad20Left=-1,pad20Right=-1;
        bool pad20LeftUsed,pad20RightUsed;
        // In a manual car a short press of a bumper shifts (right up, left down). Held for a quarter of a
        // second, or with the right stick pushed, it is the action wheel or the radio as before.
        internal void Pad20Shoulders(Homecoming game,ref bool lb,ref bool rb,Vector2 right){
            if(game==null||!game.Manual20Mode){pad20Left=pad20Right=-1;return;}
            lb=Pad20Bumper(game,lb,ref pad20Left,ref pad20LeftUsed,right.magnitude>.35f,-1);
            rb=Pad20Bumper(game,rb,ref pad20Right,ref pad20RightUsed,Mathf.Abs(right.x)>.55f,1);
        }
        static bool Pad20Bumper(Homecoming game,bool down,ref float since,ref bool used,bool aimed,int step){
            float now=Time.unscaledTime;
            if(down){
                if(since<0){since=now;used=false;}
                if(used||aimed||now-since>.25f){used=true;return true;}
                return false;
            }
            if(since>=0&&!used)game.Manual20Pad(step);
            since=-1;
            return false;
        }
    }
}
