using System;
using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // What the tuning shop has done to one car, and the row of numbers the car drives by afterwards.
    // Saved for the two cars of one's own and for every other car that has been worked on or bought:
    // such a car also stays where it was left from one visit to the next. Saved with the rest of the progress.
    [Serializable] public sealed class Car20
    {
        public int own=-1;               // 0 coupe, 1 GT, 2 V8, 3 hatch, 4 + shape for dealer stock, -1 street
        public int type,paint,coat78,cars128Id;
        public int engine,turbo,brakes,tires,box,manual,weight,height,stiff;
        public string wreck;                // cold mechanical state of a kept street car
        [NonSerialized] internal int garage128Id;
        [NonSerialized] internal bool garage128Pending;
        public int spent;                // dollars paid, for selling back
        public float x,y,heading;        // where it stands, for cars not one's own
    }
    [Serializable] public sealed class Car20Book { public List<Car20> cars=new List<Car20>(); }

    public static class Upgrades20
    {
        // A fault anywhere in the shop, the gearbox or the burnouts turns all three off: every car drives as built.
        public const string Fault="cars20";
        public static bool On=>!Valley.Failed(Fault);
        public const int Engine=0,Turbo=1,Brakes=2,Tires=3,Box=4,Manual=5,Weight=6,Height=7,Stiff=8,Parts=9;
        public static readonly string[] Label={"Engine","Turbo","Brakes","Tires","Gearbox","Manual gearbox","Weight","Height","Springs"};
        static readonly string[][] names={
            new[]{"Stock","Stage 1","Stage 2","Stage 3"},new[]{"None","Fitted"},new[]{"Stock","Sport"},
            new[]{"Street","Sport","Mud"},new[]{"Stock","Quick shifts"},new[]{"As built","Converted"},
            new[]{"Stock","Lightened"},new[]{"Stock","Raised 4 cm","Raised 8 cm","Lowered 2 cm","Lowered 5 cm"},
            new[]{"Stock","Soft","Stiff"}};
        static readonly int[][] prices={
            new[]{0,80,120,180},new[]{0,160},new[]{0,90},new[]{0,70,60},new[]{0,90},new[]{0,60},new[]{0,100},
            new[]{0,50,60,40,50},new[]{0,40,40}};
        static readonly float[] lifts={0,.04f,.08f,-.02f,-.05f};
        public static int Choices(int part)=>names[part].Length;
        public static string Name(int part,int value)=>names[part][Mathf.Clamp(value,0,names[part].Length-1)];
        // The engine is bought a step at a time: a step costs its own price.
        public static int Price(int part,int value)=>prices[part][Mathf.Clamp(value,0,prices[part].Length-1)];
        public static int Get(Car20 c,int part){
            switch(part){
                case Engine:return c.engine;case Turbo:return c.turbo;case Brakes:return c.brakes;case Tires:return c.tires;
                case Box:return c.box;case Manual:return c.manual;case Weight:return c.weight;case Height:return c.height;default:return c.stiff;
            }
        }
        public static void Set(Car20 c,int part,int value){
            switch(part){
                case Engine:c.engine=value;break;case Turbo:c.turbo=value;break;case Brakes:c.brakes=value;break;case Tires:c.tires=value;break;
                case Box:c.box=value;break;case Manual:c.manual=value;break;case Weight:c.weight=value;break;case Height:c.height=value;break;default:c.stiff=value;break;
            }
        }
        // A build by name, for the tests.
        public static Car20 Test(string name){
            if(name=="full")return new Car20{engine=3,turbo=1,brakes=1,tires=1,box=1,weight=1,height=3,stiff=2,own=0};
            if(name=="raise")return new Car20{tires=2,height=2,stiff=1,own=0};
            if(name=="low")return new Car20{height=4,stiff=2,own=0};
            return null;
        }
        // Everything at its dearest.
        public static int FullBuild(){
            int sum=0;
            for(int p=0;p<Parts;p++){
                int most=0;
                if(p==Engine)for(int i=1;i<Choices(p);i++)most+=Price(p,i);
                else for(int i=1;i<Choices(p);i++)most=Mathf.Max(most,Price(p,i));
                sum+=most;
            }
            return sum;
        }
        public static float Lift(Car20 c)=>Lift(c?.height??0);
        public static float Lift(int height)=>lifts[Mathf.Clamp(height,0,lifts.Length-1)];
        public static float Roll(Car20 c)=>c==null?1:c.stiff==1?1.25f:c.stiff==2?.7f:1;
        public static float Power(Car20 c)=>c==null?1:(1+.08f*Mathf.Clamp(c.engine,0,3))*(c.turbo>0?1.16f:1);
        public static float Grip(Car20 c,Drive10Surface surface){
            if(c==null||c.tires==0)return 1;
            if(c.tires==1)return surface==Drive10Surface.Asphalt?1.06f:.97f;
            return surface==Drive10Surface.Asphalt?.93f:1.18f;
        }
        // Sport brakes let the tyre hold a little more while braking.
        public static float Bite(Car20 c)=>c!=null&&c.brakes>0?1.08f:1;
        public static VehicleTable Apply(VehicleTable stock,Car20 c){
            if(c==null)return stock;
            var row=stock.Copy();
            float power=Power(c);
            row.Torque*=power;row.Power*=power;
            if(row.Governor>0)row.Governor*=1+(power-1)*.35f;
            if(c.brakes>0){row.Brake*=1.2f;row.HandAll*=1.1f;row.Hand=Scaled(row.Hand,1.1f);}
            if(c.box>0){row.ShiftCut*=.55f;}
            if(c.weight>0){
                row.Mass*=.91f;
                row.Inertia=new Vec(row.Inertia.X*.93f,row.Inertia.Y*.93f,row.Inertia.Z*.93f);
            }
            if(c.stiff==1){row.Spring=Scaled(row.Spring,.84f);row.Damper=Scaled(row.Damper,.92f);row.Bar=Scaled(row.Bar,.7f);}
            if(c.stiff==2){row.Spring=Scaled(row.Spring,1.25f);row.Damper=Scaled(row.Damper,1.12f);row.Bar=Scaled(row.Bar,1.45f);}
            return row;
        }
        static float[] Scaled(float[] a,float k){
            var made=new float[a.Length];
            for(int i=0;i<a.Length;i++)made[i]=a[i]*k;
            return made;
        }
    }

    public sealed partial class Homecoming
    {
        internal const string Upgrades20Key="amherst.garage20.v1";
        Car20Book upgrades20Book;
        Car20 upgrades20Taken;                       // the record of the car taken in the street, if it has one
        Car20 upgrades20Forced;                      // tests only: every car driven gets this build
        bool upgrades20Placed;
        readonly List<Car20> upgrades20Waiting=new List<Car20>();   // kept cars whose street is not loaded yet
        VehicleTable upgrades20From,upgrades20Made;

        // A fault in the new part never takes the game down.
        void Cars20Fail(Exception e){
            if(!Upgrades20.On)return;
            Valley.Disable(Upgrades20.Fault,e.GetType().Name+": "+e.Message);Debug.LogException(e);
            manual20Stalled=false;burnout20Mode=0;tune18Key=int.MinValue;lean20Row=null;gear=Mathf.Max(1,gear);
            Tell("Upgrades, manual gears and burnouts are off after a fault",4);
        }
        // Old dealer receipts used the model number while the paint shop used the slot.
        static void Dealer126Receipts(List<Car20> cars){
            for(int i=cars.Count-1;i>=0;i--){
                var parts=cars[i];
                if(parts.own<100||!Dealer126Model(parts.own))continue;
                int slot=Slot124(parts.own);
                for(int j=cars.Count-1;j>=0;j--){
                    if(cars[j].own!=slot)continue;
                    if(cars[j].coat78!=0)parts.coat78=cars[j].coat78;
                    cars.RemoveAt(j);
                    if(j<i)i--;
                }
                parts.own=slot;
            }
        }
        Car20Book Upgrades20Book{get{
            if(upgrades20Book==null){
                upgrades20Book=new Car20Book();
                if(!testing&&!Valley.Testing&&!coop16ServerOn&&U4Save?.Get(Upgrades20Key)!=null)
                    try{JsonUtility.FromJsonOverwrite(U4Save.Get(Upgrades20Key),upgrades20Book);}
                    catch(Exception e){Debug.LogWarning("AMHERST upgrades save unreadable: "+e.Message);}
                upgrades20Book.cars??=new List<Car20>();
                Dealer126Receipts(upgrades20Book.cars);
                if(!coop16On)foreach(var c in upgrades20Book.cars)Wreck31RestoreKept(c);
            }
            return upgrades20Book;
        }}
        void Wreck31RestoreKept(Car20 c){
            if(c.own>=0||string.IsNullOrEmpty(c.wreck)||(uint)c.type>=Valley.CarLength.Length)return;
            var at=new Vector2(c.x,c.y);
            long key=Wreck31Park(at);
            if(!wreck31.ContainsKey(key))
                Wreck31Get(new Wreck31Car(key,data.World(at,0),data.Orientation(at,c.heading),c.type)).damage=Wreck31Damage.Load(c.wreck);
        }
        void Wreck31SaveKept(){
            if(upgrades20Book==null)return;
            int seat=coop16Client?wreck31GuestSeat:0;
            foreach(var c in upgrades20Book.cars){
                if(c.own>=0)continue;
                // Parking and driving can both arrive before the last dent.
                if(coop16Client&&c.garage128Pending)continue;
                var at=new Vector2(c.x,c.y);
                long key=Wreck31Park(at);
                if(c==upgrades20Taken||c==cameBuild21&&reserved21)key=Wreck31Taken(seat);
                else if(coop16On){
                    int index=Coop29Find(0,at);
                    if(index<0||c.garage128Id==0||coop29Things[index].garage!=((seat<<13)|c.garage128Id))continue;
                }else foreach(var s in crash8Cars)if(s!=null&&s.active&&s.kept==c){key=s.wreck31Key;break;}
                c.wreck=wreck31.TryGetValue(key,out var record)?Fix127SaveDamage(record):null;
            }
        }
        internal List<Car20> Upgrades20Cars=>Upgrades20Book.cars;
        internal void Upgrades20Save(){
            if(!Upgrades20Write())return;
            U4Save.Flush();
        }
        // Into the progress file, not yet on disk: Homecoming.Save does that (CarFeelSave).
        bool Upgrades20Write(){
            if(testing||Valley.Testing||coop16ServerOn||upgrades20Book==null||U4Save==null)return false;
            Upgrades20LooseNow();Wreck31SaveKept();
            U4Save.Set(Upgrades20Key,JsonUtility.ToJson(upgrades20Book));
            return true;
        }
        Car20 Dealer126Parts(int slot){
            if(slot>=0&&upgrades20Book!=null)foreach(var c in upgrades20Book.cars)if(c.own==slot)return c;
            return null;
        }
        internal Car20 Upgrades20Own(int which){
            var book=Upgrades20Book;
            var found=Dealer126Parts(which);
            if(found!=null)return found;
            var made=new Car20{own=which};book.cars.Add(made);return made;
        }
        // The record of the car being driven (or last driven, for the player's own).
        internal Car20 Upgrades20Current{get{
            if(!Upgrades20.On||loaned78)return null;
            if(upgrades20Forced!=null)return upgrades20Forced;
            if(missions13Lent||street13Other&&!walking&&Rally21.Is(Body21))return null;      // rally cars are as entered
            if(street13Other&&!walking)return upgrades20Taken;
            return Dealer126Parts(GarageSlot78);
        }}
        internal bool Upgrades20Converted=>Upgrades20Current?.manual>0;
        float Upgrades20Lift=>Upgrades20LiftOf(Upgrades20Current,street13Other&&!walking?street13Type:-1);
        float Upgrades20Roll=>Upgrades20.Roll(Upgrades20Current);
        // A car that is not being driven by its springs is drawn higher or lower instead.
        float Upgrades20Body=>motoring?0:Upgrades20Lift;
        float Upgrades20Grip(Drive10Surface surface)=>Upgrades20.Grip(Upgrades20Current,surface);
        float Upgrades20Bite=>braking?Upgrades20.Bite(Upgrades20Current):1;
        // The row the car drives by (Tune18Fit).
        // The player's two cars have gear tables of their own: a faster gearbox is taken over into a copy.
        GearSet upgrades20Set,upgrades20SetOf;
        float upgrades20SetCut=1;
        GearSet Upgrades20Box(GearSet own){
            float cut=upgrades20Made!=null&&upgrades20From!=null?upgrades20Made.ShiftCut/upgrades20From.ShiftCut:1;
            return Upgrades20Box(own,cut);
        }
        GearSet Upgrades20Box(GearSet own,float cut){
            if(Mathf.Abs(cut-1)<.01f)return own;
            if(upgrades20SetOf!=own||upgrades20SetCut!=cut){
                upgrades20SetOf=own;upgrades20SetCut=cut;
                upgrades20Set=new GearSet{idle=own.idle,redline=own.redline,cruiseUp=own.cruiseUp,cut=own.cut*cut,
                    peak=own.peak,peakAt=own.peakAt,fall=own.fall,launch=own.launch,top=own.top,reverse=own.reverse};
            }
            return upgrades20Set;
        }
        VehicleTable Upgrades20Row(VehicleTable stock){
            upgrades20From=upgrades20Made=stock;
            try{upgrades20Made=Upgrades20.Apply(stock,Upgrades20Current);}
            catch(Exception e){Cars20Fail(e);}
            return upgrades20Made;
        }
        // The wheel mounts go down by the lift: the body then stands that much higher on its WheelColliders.
        // A body is lowered no further than leaves it 7 cm over the road, whatever its shape (-1: your own two).
        float Upgrades20LiftOf(Car20 c,int shape)=>Upgrades20LiftOf(Upgrades20.Lift(c),shape);
        float Upgrades20LiftOf(float lift,int shape){
            if(lift>=0||shape<0)return lift;
            var shell=town?.Street13Shell(shape%tune18Kind.Length);
            return shell==null?lift:Mathf.Max(lift,Mathf.Min(0,.072f-shell.bounds.min.y));
        }
        // Something was bought or sold: fit the car again.
        internal void Upgrades20Refit(){
            tune18Key=int.MinValue;lean20Row=null;manual20Row=null;
            Tune18Fit();
        }
        // A car was got into (Street13Enter). One that has a record is known by where it stands.
        void Upgrades20Entered(Vector2 at,int type,int paint){
            upgrades20Taken=null;
            if(Upgrades20.On&&!coop16On)foreach(var c in Upgrades20Book.cars)
                if(c.own<0&&c.type==type&&c.paint==paint&&(new Vector2(c.x,c.y)-at).sqrMagnitude<2.25f){upgrades20Taken=c;break;}
            tune18Key=int.MinValue;
        }
        // Left where it now is (Street13Leave).
        void Upgrades20Left(Vector2 at,float facing){
            var c=upgrades20Taken;
            upgrades20Taken=null;tune18Key=int.MinValue;
            if(c!=null&&!coop16On){c.x=at.x;c.y=at.y;c.heading=facing;Upgrades20Save();}
        }
        // Cars with a record stand where they were left, after loading too.
        internal void Upgrades20Place(){
            if(coop16On)return; // session cars come exclusively from the numbered list
            if(!upgrades20Placed){
                upgrades20Placed=true;
                foreach(var c in Upgrades20Book.cars)if(c.own<0&&c!=upgrades20Taken)upgrades20Waiting.Add(c);
            }
            // A street's parked cars are made when its cell first loads: adding to a cell before that would
            // leave the street without its own, so a kept car waits for its cell.
            for(int i=upgrades20Waiting.Count-1;i>=0;i--){
                var c=upgrades20Waiting[i];
                if(!parkedCells.ContainsKey(WorldData.Cell(new Vector2(c.x,c.y))))continue;
                upgrades20Waiting.RemoveAt(i);
                Upgrades20Stand(c);
            }
        }
        internal void Upgrades20Stand(Car20 c){
            if(c.type<0||c.type>=Valley.CarLength.Length)return;
            if(coop16On){Coop29OfferCar(c);return;}
            var at=new Vector2(c.x,c.y);
            if(!parkedCells.TryGetValue(WorldData.Cell(at),out var list)){if(!upgrades20Waiting.Contains(c))upgrades20Waiting.Add(c);return;}
            var deck=data.spans.Enter(at,Direction(c.heading));
            if(c.cars128Id==0)c.cars128Id=Cars128Park(at);
            var slot=new ParkedSlot{cars128Id=c.cars128Id,map=at,forward=Direction(c.heading),type=c.type,paint=c.paint,roll=0,
                length=Valley.CarLength[c.type],width=Valley.CarWidth[c.type],
                pose=Matrix4x4.TRS(data.spans.Position(at,deck,.012f),data.spans.Rotation(at,c.heading,deck),Vector3.one)};
            street13Left.Add(slot);
            list.Add(slot);
            parkedNear.Add(slot);
        }
        // ---- a kept car that is bumped is a loose body for a moment (Crash8Traffic.cs)
        // Its record, or null. The entry it can be taken by goes with the slot: nothing is drawn there now.
        Car20 Upgrades20Woken(in ParkedSlot slot){
            foreach(var c in Upgrades20Book.cars){
                if(c.own>=0||c.type!=slot.type||c.paint!=slot.paint||(new Vector2(c.x,c.y)-slot.map).sqrMagnitude>=2.25f)continue;
                for(int i=street13Left.Count-1;i>=0;i--)if((street13Left[i].map-slot.map).sqrMagnitude<.01f){
                    street13Left.RemoveAt(i);return c;
                }
            }
            return null;
        }
        void Upgrades20Where(Crash8Car s){
            if(s.go==null)return;
            var p=s.body.position;
            var map=new Vector2(p.x,-p.z);
            if(float.IsNaN(p.x+p.y+p.z)||p.y<data.Height(map)-2)return;       // lost: it goes back where it stood
            var f=s.body.rotation*Vector3.forward;
            s.kept.x=map.x;s.kept.y=map.y;
            if(f.x*f.x+f.z*f.z>.05f)s.kept.heading=Heading(new Vector2(f.x,-f.z));
        }
        void Upgrades20LooseNow(){
            foreach(var s in crash8Cars)if(s!=null&&s.active&&s.kept!=null)Upgrades20Where(s);
        }
        // The loose body is given up: the car is parked again where it got to.
        void Upgrades20Rest(Crash8Car s){
            try{
                Upgrades20Where(s);
                var c=s.kept;s.kept=null;
                Wreck31Move(s.wreck31Key,Wreck31Park(new Vector2(c.x,c.y)));
                Upgrades20Stand(c);
                Upgrades20Save();
            }catch(Exception e){s.kept=null;Debug.LogException(e);Cars20Fail(e);}
        }
        // Quit at the wheel of a kept car: start on foot beside it, not inside it.
        void Upgrades20Aside(){
            foreach(var c in Upgrades20Book.cars)if(c.own<0&&(new Vector2(c.x,c.y)-player).sqrMagnitude<4){
                player=lastPose=new Vector2(c.x,c.y)-Direction(c.heading+Mathf.PI*.5f)*1.9f;
                return;
            }
        }
        // How much higher a kept car's body is drawn where it is parked.
        float Upgrades20Parked(in ParkedSlot s){
            if(!Upgrades20.On)return 0;
            if(coop16On)return s.build==0?0:Upgrades20LiftOf(Upgrades20.Lift(Coop29Part(s.build,Upgrades20.Height)),s.type);
            if(upgrades20Book==null)return 0;
            foreach(var c in upgrades20Book.cars)
                if(c.own<0&&c.height!=0&&c.type==s.type&&c.paint==s.paint&&(new Vector2(c.x,c.y)-s.map).sqrMagnitude<2.25f)return Upgrades20LiftOf(c,c.type);
            return 0;
        }
        // A kept car is not the one forgotten when too many taken cars stand about.
        bool Upgrades20Keeps(Vector2 at){
            if(upgrades20Book!=null)foreach(var c in upgrades20Book.cars)if(c.own<0&&(new Vector2(c.x,c.y)-at).sqrMagnitude<2.25f)return true;
            return false;
        }

        // ---- "F TAKE CAR" says what kind of car it is
        static readonly string Manual20Plain=Pad16Hints.Either("{EnterExit}   TAKE CAR","{Board}   TAKE CAR");
        string manual20Prompt=Manual20Plain;
        int manual20Named=-1;
        bool Manual20Near(Street13Find found){
            if(found.kind==0)return false;
            if(!Upgrades20.On){manual20Prompt=Manual20Plain;manual20Named=-1;return true;}
            int type,paint;
            if(found.kind==1){type=found.car.type;paint=found.car.color;}
            else if(found.kind==2){type=found.slot.type;paint=found.slot.paint;}
            else if(found.kind==3){type=found.lot.type;paint=found.lot.paint;}
            else{type=found.type;paint=found.paint;}
            bool converted=coop16On&&found.kind==2&&Coop29Part(found.slot.build,Upgrades20.Manual)!=0;
            if(!coop16On&&found.kind==2&&upgrades20Book!=null)foreach(var c in upgrades20Book.cars)
                if(c.own<0&&c.manual>0&&(new Vector2(c.x,c.y)-found.slot.map).sqrMagnitude<2.25f){converted=true;break;}
            int named=converted||Manual20.Trim(type,paint)?type:-1;
            if(named!=manual20Named){
                manual20Named=named;
                manual20Prompt=named<0?Manual20Plain:Manual20Plain+"   "+Manual20.Name(Lean20Kind(named));
            }
            return true;
        }
    }
}
