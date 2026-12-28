using System;
using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Behind the "Upgrades" page of every garage (Shops15Upgrades.cs): the cars it can work on, the manual cars
    // the tuning shop sells, and the honest numbers: the same laws the car is driven by,
    // run along a straight line.
    public struct Figures20
    {
        public float horsepower,sprint,braking,height;     // hp, s to 100 km/h, m from 100 km/h, m over stock
    }

    public sealed partial class Homecoming
    {
        internal const string Tuning20Name="Torque Lane Tuning";
        Car20 upgrades20Fitted;

        void Upgrades20Tick(float dt){
            if(!Upgrades20.On){
                // Once after a fault: the car being driven goes back to how it was built. Here, not in
                // Cars20Fail, which can be called from inside Tune18Fit.
                if(tune18Key==int.MinValue)Tune18Fit();
                return;
            }
            try{
            Upgrades20Place();
            var c=Upgrades20Current;
            if(c!=upgrades20Fitted){upgrades20Fitted=c;Upgrades20Refit();}
            // A kept car is remembered where it is, not where it was taken.
            if(upgrades20Taken!=null&&!walking){upgrades20Taken.x=player.x;upgrades20Taken.y=player.y;upgrades20Taken.heading=heading;}
            }catch(Exception e){Cars20Fail(e);}
        }

        // Mixed radix in shop order. All nine fitted parts fit in 5,760 combinations.
        // Neither the price paid nor the owner's private record goes to the driver.
        static int Coop29Pack(Car20 c){
            int build=0;
            for(int p=Upgrades20.Parts-1;p>=0;p--){
                int count=Upgrades20.Choices(p);
                build=build*count+Mathf.Clamp(Upgrades20.Get(c,p),0,count-1);
            }
            return build;
        }
        static int Coop29Part(int build,int part){
            for(int p=0;p<part;p++)build/=Upgrades20.Choices(p);
            return build%Upgrades20.Choices(part);
        }
        static Car20 Coop29Unpack(int build,int type,int paint){
            if(build<=0||build>=Coop29Item.BuildCount||Rally21.Is(type))return null;
            var car=new Car20{type=type,paint=paint};
            for(int p=0;p<Upgrades20.Parts;p++)Upgrades20.Set(car,p,Coop29Part(build,p));
            return car;
        }
        int Coop29Garage(Car20 c){
            int index=Upgrades20Cars.IndexOf(c)+1;
            return index>0&&index<=8191?(Coop16Me<<13)|index:0;
        }
        void Coop29OfferCar(Car20 c,bool driving=false){
            int garage=Coop29Garage(c);
            if(garage==0)return;
            Coop29QueueReturn(3,Coop29CarCode(c.type,c.paint,c.heading),new Vector2(c.x,c.y),garage|(Coop29Pack(c)<<16)|(driving?int.MinValue:0));
        }
        Car20 Coop29LocalCar(int garage,int appearance){
            if(garage==0||garage>>13!=Coop16Me||upgrades20Book==null)return null;
            int index=(garage&8191)-1;
            if((uint)index>=upgrades20Book.cars.Count)return null;
            var c=upgrades20Book.cars[index];
            return c.own<0&&Coop29Paint(c.type,c.paint)==appearance?c:null;
        }
        void Coop29ParkBuild(in Coop29Item t){
            var c=Coop29LocalCar(t.garage,t.data);
            if(c==null)return;
            c.x=t.x;c.y=t.y;c.heading=t.yaw;
        }
        internal bool Coop29CanFit(in Listed20 l){
            if(!coop16On||l.type<0)return true;
            int i=Coop29Find(0,l.at);
            if(i<0)return false;
            var t=coop29Things[i];
            return t.data==Coop29Paint(l.type,l.paint)&&(l.car==null?t.garage==0:t.garage==Coop29Garage(l.car));
        }
        internal void Coop29Fit(in Listed20 l){
            if(!coop16On||l.type<0)return;
            int i=Coop29Find(0,l.at);
            if(i>=0)Coop29QueueReturn(6,coop29Things[i].number,l.at,Coop29Garage(l.car)|(Coop29Pack(l.car)<<16));
        }

        // ---- the cars the page can work on ----
        internal struct Listed20 { public Car20 car;public Vector2 at;public int type,paint; }
        internal void Upgrades20List(List<Listed20> into,Vector2 near){
            into.Clear();
            for(int row=0;row<OwnCount78;row++){
                int model=ModelAt78(row),slot=model<0?3:model;
                into.Add(new Listed20{car=Upgrades20Own(slot),type=-1-slot});
            }
            // Rally cars are as entered: nothing sold here would be fitted to them.
            foreach(var c in Upgrades20Cars)if(c.own<0&&!Rally21.Is(c.type)){
                var l=new Listed20{car=c,type=c.type,paint=c.paint,at=new Vector2(c.x,c.y)};
                if(Coop29CanFit(l))into.Add(l);
            }
            // Cars left near the garage that have not been worked on yet.
            foreach(var slot in street13Left){
                if(slot.garage!=0||Rally21.Is(slot.type)||(slot.map-near).sqrMagnitude>80*80)continue;
                bool known=false;
                foreach(var l in into)if(l.car!=null&&l.car.own<0&&(l.at-slot.map).sqrMagnitude<2.25f){known=true;break;}
                if(!known)into.Add(new Listed20{type=slot.type,paint=slot.paint,at=slot.map});
            }
        }
        internal Car20 Upgrades20Keep(in Listed20 l,float heading0){
            if(l.car!=null)return l.car;
            var made=new Car20{type=l.type,paint=l.paint,x=l.at.x,y=l.at.y,heading=heading0};
            foreach(var slot in street13Left)if((slot.map-l.at).sqrMagnitude<.01f)made.heading=Heading(slot.forward);
            Upgrades20Cars.Add(made);return made;
        }
        internal VehicleTable Upgrades20Stock(Car20 c,int type){
            if(c!=null&&c.own>=0)return c.own==0?VehicleTables.Coupe:c.own==1?VehicleTables.Roadster:
                Tune18Row(c.own==2?Cars18.Muscle:Cars18.Hatchback);
            return type==-1?VehicleTables.Coupe:type==-2?VehicleTables.Roadster:Tune18Row(type);
        }
        internal static string Upgrades20Title(in Listed20 l){
            if(l.type<0)return NameOf78(l.type==-4?-1:-1-l.type);
            if(l.type==Cars18.Muscle){
                int model78=RareModel78(l.type,l.paint);
                return "Kept "+Models78[model78<0?2:model78];
            }
            var row=Lean20Kind(l.type);
            if(Manual20.Trim(l.type,l.paint))return Manual20.Name(row);
            string name=row.Name.StartsWith("sedan")?"sedan":row.Name=="suv"?"SUV":row.Name;
            return "Kept "+name;
        }

        // A rally prize becomes a car of the garage: it stands where it was put, then where it was left.
        // Not done (no garage after a fault): Rally21Event.cs parks it as a plain car.
        partial void Prize21Garage(int body,Vector2 at,float bearing,ref bool done){
            if(!Upgrades20.On||body>=Cars18.Count)return;
            try{
                Upgrades20Place();       // first, or a record added here would be stood twice
                foreach(var c in Upgrades20Cars)if(c.own<0&&c.type==body){done=true;return;}
                var made=new Car20{type=body,paint=body%3,x=at.x,y=at.y,heading=bearing};
                Upgrades20Cars.Add(made);done=true;
                Upgrades20Stand(made);Upgrades20Save();
            }catch(Exception e){Cars20Fail(e);}
        }

        // ---- manual cars for sale at the tuning shop ----
        internal const int Manual20Price=420;
        internal static void Manual20Stock(List<(int type,int paint)> into){
            into.Clear();
            var seen=new List<string>();
            for(int type=0;type<tune18Kind.Length&&into.Count<4;type++){
                var row=tune18Kind[type];
                if(type==Cars18.Muscle||!Manual20.Trimmable(row)||seen.Contains(row.Name))continue;
                for(int paint=0;paint<12;paint++)if(Manual20.Trim(type,paint)){into.Add((type,paint));seen.Add(row.Name);break;}
            }
        }
        internal bool Manual20Deliver(int type,int paint,Vector2 near){
            for(int i=0;i<24;i++){
                var at=near+new Vector2((i%2==0?1:-1)*3.2f*((i/2)%3),((i/6)%2==0?1:-1)*6f*(1+i/12));
                if(town.Blocked(at,1.2f)||town.InBuilding(at))continue;
                bool taken=false;
                foreach(var c in Upgrades20Cars)if(c.own<0&&(new Vector2(c.x,c.y)-at).sqrMagnitude<20)taken=true;
                if(coop16On)foreach(var slot in street13Left)if((slot.map-at).sqrMagnitude<20)taken=true;
                if(taken||(parked-at).sqrMagnitude<20)continue;
                var car20=new Car20{type=type,paint=paint,x=at.x,y=at.y,heading=0};
                Upgrades20Cars.Add(car20);Upgrades20Stand(car20);Upgrades20Save();
                return true;
            }
            return false;
        }

        // ---- the numbers ----
        // The drive of Handling.cs, Drive10.cs and Drivetrain.cs along a straight, dry, flat road.
        internal Figures20 Upgrades20Figures(VehicleTable stock,Car20 c){
            var row=Upgrades20.Apply(stock,c);
            bool hand=(c!=null&&c.manual>0||Manual20Sold(stock,c))&&!Manual20.ShiftForMe;
            var set=new GearSet{idle=row.Idle,redline=row.Redline,cut=hand?row.ShiftCut*.65f:row.ShiftCut,peak=row.Peak,peakAt=row.PeakAt,
                fall=row.Fall,launch=row.Launch,top=hand?Manual20.Ratios(row):row.Gears};
            if(!hand&&(stock==VehicleTables.Coupe||stock==VehicleTables.Roadster)){
                set=Upgrades20Box(stock==VehicleTables.Coupe?coupeGears:gtGears,row.ShiftCut/stock.ShiftCut);
            }
            float radius=row.Radius[1],grip=Upgrades20.Grip(c,Drive10Surface.Asphalt);
            // Each axle pulls only as much as its own tyres hold (the weight moves back under power), and
            // the wheels have to be spun up along with the car.
            float hold=grip*row.GripX*9.81f*row.Mass,heavy=row.Mass;
            for(int a=0;a<2;a++)heavy+=2*(.5f*row.WheelMass[a]+row.AxleInertia[a]/(row.Radius[a]*row.Radius[a]));
            float most=0;
            for(float v=1;v<80;v+=1){
                float t=Upgrades20Torque(row,v);
                int g=0;while(g<set.top.Length-1&&set.redline*v/set.top[g]>set.redline*.91f)g++;
                float watt=t*(row.Drive[0]+row.Drive[1])*2/radius*v*Curve(set,set.redline*v/set.top[g]);
                most=Mathf.Max(most,watt);
            }
            float speed0=0,time=0,throttle0=0,cut=0,age=9;int gear0=1;
            const float h=.01f;
            while(speed0<27.78f&&time<60){
                time+=h;age+=h;cut=Mathf.Max(0,cut-h);
                throttle0=Mathf.MoveTowards(throttle0,1,h*row.ThrottleRate);
                float wheel=set.redline*speed0/set.top[gear0-1];
                if(gear0<set.top.Length&&wheel>set.redline*(hand?.97f:.91f)&&(hand||age>ShiftGap)){gear0++;cut=set.cut;age=0;wheel=set.redline*speed0/set.top[gear0-1];}
                float revs=Mathf.Clamp(Mathf.Max(wheel,gear0==1?set.redline*.36f:set.idle),set.idle,set.redline);
                float pull;
                if(hand){
                    pull=Curve(set,revs)*1.08f;
                    if(gear0==1)pull*=Mathf.Lerp(set.launch,1,Mathf.Clamp01(speed0/7));
                    else pull*=Mathf.Lerp(.25f,1,Mathf.InverseLerp(set.idle*.7f,set.redline*.55f,wheel));
                }else pull=Curve(set,revs)*Mathf.Lerp(set.launch,1,Mathf.Clamp01(speed0/7));
                if(cut>0)pull*=hand?.25f:.3f;
                float torque=Upgrades20Torque(row,speed0)*throttle0*pull;
                if(row.Governor>0)torque*=Mathf.Clamp01((row.Governor-speed0)/.6f);
                float force=Mathf.Min(torque*row.Drive[0]*2/radius,hold*.45f)+Mathf.Min(torque*row.Drive[1]*2/radius,hold*.55f);
                force-=row.Drag*speed0*speed0+row.Mass*(.013f*9.81f+row.Damping*speed0);
                speed0+=force/heavy*h;
                if(speed0<0)speed0=0;
            }
            // Braking from 100 km/h: what the brakes ask against what the tyres hold.
            float asked=row.Brake*2*(row.BrakeShare[0]+row.BrakeShare[1])/radius;
            float held=grip*row.GripX*Upgrades20.Bite(c)*9.81f*row.Mass*.93f;
            float b=27.78f,way=0,press=0;
            for(int i=0;i<3000&&b>0;i++){
                press=Mathf.MoveTowards(press,1,h*12);
                float force=Mathf.Min(asked*press,held)+row.Drag*b*b+row.Mass*(.013f*9.81f+row.Damping*b);
                way+=b*h;b-=force/row.Mass*h;
            }
            return new Figures20{horsepower=most/745.7f,sprint=time,braking=way,height=Upgrades20LiftOf(c,c!=null&&c.own<0?c.type:-1)};
        }
        static float Upgrades20Torque(VehicleTable row,float v){
            float torque=row.Torque*Mathf.Clamp01(1-v/row.Fade);
            if(row.Power>0)torque=Mathf.Min(torque,row.Power*row.Radius[1]/(4*Mathf.Max(v,1)));
            return torque;
        }
        static bool Manual20Sold(VehicleTable stock,Car20 c)=>c!=null&&c.own<0&&Manual20.Trim(c.type,c.paint);
    }
}
