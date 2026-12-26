using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // The "Upgrades" page of every garage (Shops15), the cars it can work on, the manual cars the tuning
    // shop sells, its place on the map, and the honest numbers: the same laws the car is driven by,
    // run along a straight line.
    public struct Figures20
    {
        public float horsepower,sprint,braking,height;     // hp, s to 100 km/h, m from 100 km/h, m over stock
    }

    public sealed partial class Homecoming
    {
        internal const string Tuning20Name="Torque Lane Tuning";
        Car20 upgrades20Fitted;
        float upgrades20SaveWait;
        Vector2 upgrades20Saved;

        void Upgrades20Tick(float dt){
            if(Upgrades20.Off)return;
            Upgrades20Place();
            var c=Upgrades20Current;
            if(c!=upgrades20Fitted){upgrades20Fitted=c;Upgrades20Refit();}
            // A kept car is remembered where it is, not where it was taken.
            if(upgrades20Taken!=null&&!walking){
                upgrades20Taken.x=player.x;upgrades20Taken.y=player.y;upgrades20Taken.heading=heading;
                if((upgrades20SaveWait-=dt)<=0){
                    upgrades20SaveWait=8;
                    if((player-upgrades20Saved).sqrMagnitude>100){upgrades20Saved=player;Upgrades20Save();}
                }
            }
        }
        void Tuning20Map(in Valley.MapView view){
            if(Upgrades20.Off||Valley.Off("shops"))return;
            var p=view.Project(Shops15Places.Tuning);
            if(!view.Inside(p))return;
            Fill(p.x-5,p.y-5,10,10,Ink);Fill(p.x-3,p.y-3,6,6,Gold);
            if(!view.small)Text(Tuning20Name,p.x+9,p.y-9,200,18,12,Milk,bold);
        }

        // ---- the cars the page can work on ----
        internal struct Listed20 { public Car20 car;public Vector2 at;public int type,paint; }
        internal void Upgrades20List(List<Listed20> into,Vector2 near){
            into.Clear();
            into.Add(new Listed20{car=Upgrades20Own(0),type=-1});
            into.Add(new Listed20{car=Upgrades20Own(1),type=-2});
            foreach(var c in Upgrades20Cars)if(c.own<0)into.Add(new Listed20{car=c,type=c.type,paint=c.paint,at=new Vector2(c.x,c.y)});
            // Cars left near the garage that have not been worked on yet.
            foreach(var slot in street13Left){
                if((slot.map-near).sqrMagnitude>80*80)continue;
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
            if(c!=null&&c.own>=0)return c.own==0?VehicleTables.Coupe:VehicleTables.Roadster;
            return type==-1?VehicleTables.Coupe:type==-2?VehicleTables.Roadster:Tune18Row(type);
        }
        internal static string Upgrades20Title(in Listed20 l){
            if(l.type==-1)return "Your coupe";
            if(l.type==-2)return "Your GT";
            var row=Lean20Kind(l.type);
            if(Manual20.Trim(l.type,l.paint))return Manual20.Name(row);
            string name=row.Name.StartsWith("sedan")?"sedan":row.Name=="suv"?"SUV":row.Name;
            return "Kept "+name;
        }

        // ---- manual cars for sale at the tuning shop ----
        internal const int Manual20Price=420;
        internal static void Manual20Stock(List<(int type,int paint)> into){
            into.Clear();
            if(Manual20.Off)return;
            var seen=new List<string>();
            for(int type=0;type<tune18Kind.Length&&into.Count<4;type++){
                var row=tune18Kind[type];
                if(!Manual20.Trimmable(row)||seen.Contains(row.Name))continue;
                for(int paint=0;paint<12;paint++)if(Manual20.Trim(type,paint)){into.Add((type,paint));seen.Add(row.Name);break;}
            }
        }
        internal bool Manual20Deliver(int type,int paint,Vector2 near){
            for(int i=0;i<24;i++){
                var at=near+new Vector2((i%2==0?1:-1)*3.2f*((i/2)%3),((i/6)%2==0?1:-1)*6f*(1+i/12));
                if(town.Blocked(at,1.2f)||town.InBuilding(at))continue;
                bool taken=false;
                foreach(var c in Upgrades20Cars)if(c.own<0&&(new Vector2(c.x,c.y)-at).sqrMagnitude<20)taken=true;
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

    public sealed partial class Shops15Host
    {
        bool upgrades20Page,upgrades20Sales;
        int upgrades20Car,upgrades20Part=-1,upgrades20Value;
        readonly List<Homecoming.Listed20> upgrades20Cars=new List<Homecoming.Listed20>();
        readonly List<(int type,int paint)> upgrades20Sale=new List<(int,int)>();
        Figures20 upgrades20Now,upgrades20Then;
        readonly string[] upgrades20Text=new string[8];

        internal void Upgrades20Reset(){upgrades20Page=upgrades20Sales=false;upgrades20Car=0;upgrades20Part=-1;}
        bool Upgrades20Tuning=>shops15Near>=0&&Shops15Places.All[shops15Near].name==Homecoming.Tuning20Name;

        // Opens the page, on the car asked for.
        internal void Upgrades20Open(){
            upgrades20Page=true;upgrades20Sales=false;upgrades20Part=-1;
            shops15Game.Upgrades20List(upgrades20Cars,Shops15Places.All[shops15Near].park);
            upgrades20Car=Mathf.Clamp(shops15Game.Shops15Touring?0:1,0,upgrades20Cars.Count-1);
            Upgrades20Count();
        }
        // The buttons on the garage's own page.
        void Upgrades20Buttons(float left,float top){
            if(Upgrades20.Off)return;
            if(Shops15Button("UPGRADES",new Rect(left+28f,top+450f,200f,44f),true))Upgrades20Open();
            if(Upgrades20Tuning&&!Manual20.Off&&Shops15Button("CARS FOR SALE",new Rect(left+244f,top+450f,200f,44f),false)){
                upgrades20Sales=true;Homecoming.Manual20Stock(upgrades20Sale);
            }
        }
        // True when this draws the whole page instead of the garage's own.
        bool Upgrades20Draw(float left,float top,float wide){
            if(upgrades20Sales){Upgrades20DrawSales(left,top,wide);return true;}
            if(!upgrades20Page)return false;
            Upgrades20DrawPage(left,top,wide);
            return true;
        }
        void Upgrades20DrawSales(float left,float top,float wide){
            Shops15Text("Sold here and nowhere else with a manual gearbox. Each is parked outside for you.",left+28f,top+118f,wide-56f,24f,15,Shops15Muted,shops15Normal,TextAnchor.MiddleLeft);
            for(int i=0;i<upgrades20Sale.Count;i++){
                var (type,paint)=upgrades20Sale[i];
                float y=top+156f+i*58f;
                Shops15Fill(left+28f,y,wide-56f,52f,new Color(.08f,.12f,.16f,.9f));
                Shops15Text(Manual20.Name(Homecoming.Lean20Kind(type)),left+44f,y,420f,52f,20,Shops15Milk,shops15Bold,TextAnchor.MiddleLeft);
                int price=Skills16.ShopPrice(Homecoming.Manual20Price);
                Shops15Text("$"+price,left+wide-220f,y,80f,52f,18,Shops15Gold,shops15Bold,TextAnchor.MiddleRight);
                if(Shops15Button("BUY",new Rect(left+wide-118f,y+8f,74f,36f),true)){
                    if(shops15Game.StreetCash<price)shops15Game.Shops15Tell("Not enough cash");
                    else if(!shops15Game.Manual20Deliver(type,paint,Shops15Places.All[shops15Near].park))shops15Game.Shops15Tell("No room outside");
                    else{Shops15Pay(price,"car");shops15Game.Shops15Tell("It is outside");}
                }
            }
            if(Shops15Button("BACK",new Rect(left+28f,top+536f,140f,40f),false))upgrades20Sales=false;
        }
        void Upgrades20DrawPage(float left,float top,float wide){
            var listed=upgrades20Cars[upgrades20Car];
            var c=listed.car;
            if(Shops15Button("<",new Rect(left+28f,top+118f,40f,30f),false))Upgrades20Turn(-1);
            Shops15Text(Homecoming.Upgrades20Title(listed),left+78f,top+118f,wide-200f,30f,20,Shops15Milk,shops15Bold,TextAnchor.MiddleLeft);
            Shops15Text((upgrades20Car+1)+" / "+upgrades20Cars.Count,left+wide-170f,top+118f,90f,30f,15,Shops15Muted,shops15Normal,TextAnchor.MiddleRight);
            if(Shops15Button(">",new Rect(left+wide-68f,top+118f,40f,30f),false))Upgrades20Turn(1);
            bool sold=listed.type>=0&&Manual20.Trim(listed.type,listed.paint);
            for(int part=0;part<Upgrades20.Parts;part++){
                float y=top+156f+part*31f;
                int have=c==null?0:Upgrades20.Get(c,part);
                bool picked=part==upgrades20Part;
                int show=picked?upgrades20Value:have;
                Shops15Fill(left+28f,y,wide-56f,28f,picked?new Color(.16f,.232f,.26f):new Color(.08f,.12f,.16f,.9f));
                Shops15Text(Upgrades20.Label[part],left+40f,y,170f,28f,15,Shops15Milk,shops15Bold,TextAnchor.MiddleLeft);
                if(part==Upgrades20.Manual&&(sold||Manual20.Off)){
                    Shops15Text(sold?"Built that way":"Not sold",left+214f,y,200f,28f,15,Shops15Muted,shops15Normal,TextAnchor.MiddleLeft);
                    continue;
                }
                Shops15Text(Upgrades20.Name(part,show),left+214f,y,150f,28f,15,show!=have?Shops15Mint:Shops15Muted,shops15Normal,TextAnchor.MiddleLeft);
                if(Shops15Button("NEXT",new Rect(left+372f,y+2f,70f,24f),false))Upgrades20Look(part,have);
                if(picked&&show!=have){
                    int price=Skills16.ShopPrice(Upgrades20.Price(part,show));
                    if(show>0){
                        if(Shops15Button("BUY  $"+price,new Rect(left+452f,y+2f,140f,24f),true))Upgrades20Buy(part,show);
                    }
                }
                if(have>0){
                    int back=Skills16.ShopPrice(Upgrades20.Price(part,have))/2;
                    if(Shops15Button("SELL  $"+back,new Rect(left+wide-168f,y+2f,130f,24f),false))Upgrades20Sell(part);
                }
            }
            float ny=top+442f;
            Shops15Text("Now",left+214f,ny,120f,20f,13,Shops15Muted,shops15Bold,TextAnchor.MiddleLeft);
            Shops15Text(upgrades20Part>=0?"With this":"",left+340f,ny,120f,20f,13,Shops15Mint,shops15Bold,TextAnchor.MiddleLeft);
            string[] names={"Power","0 to 100 km/h","100 to 0 km/h","Height"};
            for(int i=0;i<4;i++){
                float y=ny+22f+i*19f;
                Shops15Text(names[i],left+40f,y,170f,19f,14,Shops15Milk,shops15Normal,TextAnchor.MiddleLeft);
                Shops15Text(upgrades20Text[i],left+214f,y,120f,19f,14,Shops15Milk,shops15Bold,TextAnchor.MiddleLeft);
                if(upgrades20Part>=0)Shops15Text(upgrades20Text[i+4],left+340f,y,120f,19f,14,Shops15Mint,shops15Bold,TextAnchor.MiddleLeft);
            }
            if(Shops15Button("BACK",new Rect(left+wide-320f,top+536f,140f,40f),false))upgrades20Page=false;
        }
        void Upgrades20Turn(int by){
            upgrades20Car=(upgrades20Car+by+upgrades20Cars.Count)%upgrades20Cars.Count;
            upgrades20Part=-1;Upgrades20Count();
        }
        internal void Upgrades20Look(int part,int have){
            int from=upgrades20Part==part?upgrades20Value:have;
            // The engine comes a step at a time.
            upgrades20Value=part==Upgrades20.Engine?(from==have&&have<Upgrades20.Choices(part)-1?have+1:have):(from+1)%Upgrades20.Choices(part);
            upgrades20Part=part;Upgrades20Count();
        }
        internal bool Upgrades20Buy(int part,int value){
            var listed=upgrades20Cars[upgrades20Car];
            int price=Skills16.ShopPrice(Upgrades20.Price(part,value));
            if(value<=0)return false;
            if(!Shops15Pay(price,"upgrade"))return false;
            var c=shops15Game.Upgrades20Keep(listed,0);
            int old=Upgrades20.Get(c,part);
            // What is taken off to make room goes back at half. A further engine stage keeps the ones before.
            if(old>0&&part!=Upgrades20.Engine)shops15Game.StreetPay(Skills16.ShopPrice(Upgrades20.Price(part,old))/2,"old part");
            Upgrades20.Set(c,part,value);c.spent+=price;
            listed.car=c;upgrades20Cars[upgrades20Car]=listed;
            Upgrades20Done();
            shops15Game.Shops15Tell(Upgrades20.Label[part]+": "+Upgrades20.Name(part,value));
            return true;
        }
        internal void Upgrades20Sell(int part){
            var c=upgrades20Cars[upgrades20Car].car;
            if(c==null)return;
            int have=Upgrades20.Get(c,part);
            if(have<=0)return;
            shops15Game.StreetPay(Skills16.ShopPrice(Upgrades20.Price(part,have))/2,"sold part");
            Upgrades20.Set(c,part,part==Upgrades20.Engine?have-1:0);
            Upgrades20Done();
        }
        void Upgrades20Done(){
            upgrades20Part=-1;
            shops15Game.Upgrades20Refit();
            shops15Game.Upgrades20Save();
            Upgrades20Count();
        }
        void Upgrades20Count(){
            var listed=upgrades20Cars[upgrades20Car];
            var c=listed.car??new Car20{type=listed.type,paint=listed.paint};
            var stock=shops15Game.Upgrades20Stock(listed.car,listed.type);
            upgrades20Now=shops15Game.Upgrades20Figures(stock,c);
            Upgrades20Write(0,upgrades20Now);
            if(upgrades20Part<0)return;
            var tried=JsonUtility.FromJson<Car20>(JsonUtility.ToJson(c));
            Upgrades20.Set(tried,upgrades20Part,upgrades20Value);
            upgrades20Then=shops15Game.Upgrades20Figures(stock,tried);
            Upgrades20Write(4,upgrades20Then);
        }
        void Upgrades20Write(int at,in Figures20 f){
            upgrades20Text[at]=Mathf.RoundToInt(f.horsepower)+" hp";
            upgrades20Text[at+1]=f.sprint.ToString("0.0")+" s";
            upgrades20Text[at+2]=f.braking.ToString("0")+" m";
            int cm=Mathf.RoundToInt(f.height*100);
            upgrades20Text[at+3]=cm==0?"stock":(cm>0?"+":"")+cm+" cm";
        }
    }
}
