#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using static Amherst.WorldData;

namespace Amherst
{
    // -amherstTest -detail -cars20Probe [-cars20 lean,parts,manual,burnout,shop,friend]: body roll, ride height and the
    // other parts on the WheelColliders, the manual gearbox, burnouts, the shop's own buttons and what a friend's car
    // looks like. One PASS or FAIL line each, and pictures of the screen.
    public sealed partial class Homecoming
    {
        int cars20Pass,cars20Fail;
        void Cars20Line(bool ok,string what,string numbers){
            if(ok)cars20Pass++;else cars20Fail++;
            Debug.Log($"CARS20 PROBE {(ok?"PASS":"FAIL")} {what}: {numbers}");
        }
        static string F1(float v)=>v.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture);
        static string F2(float v)=>v.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
        float Cars20Roll=>Drive10Roll+swayRoll;
        float Cars20Side=>Mathf.Abs(Vector3.Dot(chassis.linearVelocity,chassis.rotation*Vector3.forward)*chassis.angularVelocity.y);
        float Cars20Along=>Vector3.Dot(chassis.linearVelocity,chassis.rotation*Vector3.forward);
        void Cars20Drive(float gas,float turn,bool handbrake=false){Motor(Step,gas,turn,handbrake);Drive10Wrap();}
        float Cars20Hold(float want)=>Mathf.Clamp((want-Drive10Flat)*.6f+.25f,0,1);
        int Cars20Type(string kind){
            for(int i=0;i<Neighborhood.Shapes18;i++)if(Lean20Kind(i).Name==kind)return i;
            return 0;
        }
        void Cars20Take(int id,Car20 build=null){
            upgrades20Forced=build;
            Course18Take(id);Upgrades20Refit();
            manual20Was=false;manual20Stalled=false;Burnout20Reset();burnout20Go=burnout20Stop=0;
        }
        IEnumerator Cars20Shot(string name){
            bool held=motoring&&!walking&&!chassis.isKinematic;
            var keep=held?chassis.linearVelocity:default;
            if(held)chassis.isKinematic=true;
            for(int i=0;i<10;i++)yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(TestFolder,name+".png"));
            for(int i=0;i<3;i++)yield return null;
            if(held){chassis.isKinematic=false;chassis.linearVelocity=keep;}
        }
        void Cars20Look(Vector3 eye,Vector3 aim){
            var p=chassis.position;var r=Quaternion.Euler(0,chassis.rotation.eulerAngles.y,0);
            HoldCamera(p+r*eye,p+r*aim,42);
        }

        IEnumerator Cars20Probe(){
            testing=true;page=0;crash8Scripted=true;mute=true;
            Directory.CreateDirectory(TestFolder);
            clearDay=true;weather=0;rain=0;LightingPreset();
            crash8NoParked=true;trafficNone=true;Navigate(-1);
            yield return Settle(10);
            ResetTraffic();SolidClear();
            if(!ProbeRoad()){Debug.Log("CARS20 PROBE FAIL setup: no straight road");Debug.Log("CARS20 PROBE done");yield break;}
            Crash8Straight();
            drive10Base=Crash8At(20,0);
            drive10Top=new Vector3(drive10Base.x,data.Height(drive10Base)+120,-drive10Base.y);
            town.Stream(drive10Base,true);
            var only=Crash8Argument("-cars20");
            bool Want(string key)=>string.IsNullOrEmpty(only)||Array.IndexOf(only.Split(','),key)>=0;
            if(Want("lean"))yield return Cars20Lean();
            if(Want("parts"))yield return Cars20Parts();
            if(Want("manual"))yield return Cars20Manual();
            if(Want("burnout"))yield return Cars20Burnout();
            Cars20Take(-2);
            drive10OnPad=false;
            if(drive10Pad)Destroy(drive10Pad);
            Physics.SyncTransforms();
            ReleaseCamera();
            if(Want("shop"))yield return Cars20Shop();
            if(Want("friend"))yield return Cars20Friend();
            Cars20Line(Upgrades20.On,"no fault turned the new part off",Upgrades20.On?"still on":"off, see the log");
            Debug.Log($"CARS20 PROBE done: {cars20Pass} pass, {cars20Fail} fail");
        }

        // ---- body roll
        float cars20Steady,cars20Lat;
        IEnumerator Cars20Bend(float velocity){
            yield return Drive10Start(velocity);
            float turn=0,roll=0,lat=0;int n=0,count=0;
            for(float t=0;t<6;t+=Step){
                turn=Mathf.Clamp(turn+(Lean20.Steady-Cars20Side)*.06f*Step,0,1);
                Cars20Drive(Cars20Hold(velocity),turn);
                if(t>4.5f){roll+=Mathf.Abs(Cars20Roll);lat+=Cars20Side;count++;}
                if(Course18Rest(ref n))yield return null;
            }
            cars20Steady=roll/count;cars20Lat=lat/count;
        }
        IEnumerator Cars20Lean(){
            foreach(var (name,id,low,high) in new[]{("coupe",-2,2f,4.5f),("sedan",Cars20Type("sedan"),3.5f,6.5f),("suv",Cars20Type("suv"),6f,9.5f)}){
                var at=new float[3];
                for(int stiff=0;stiff<3;stiff++){
                    Cars20Take(id,new Car20{stiff=stiff});
                    yield return Cars20Bend(20);
                    at[stiff]=cars20Steady*Lean20.Steady/Mathf.Max(3,cars20Lat);
                    if(stiff==0){
                        Cars20Look(new Vector3(0,.95f,7.4f),new Vector3(0,.75f,0));
                        yield return Cars20Shot("roll-"+name);
                        ReleaseCamera();
                    }
                }
                Cars20Line(at[0]>low&&at[0]<high&&at[1]>at[0]&&at[2]<at[0],name+" roll at 0.8 g",$"stock {F1(at[0])}, soft {F1(at[1])}, stiff {F1(at[2])} deg, want stock {F1(low)} to {F1(high)}");
            }
        }

        // ---- ride height, springs, tyres, brakes, engine
        float cars20Way,cars20Sprint;
        IEnumerator Cars20Run(bool hand){
            yield return Drive10Start(0);
            var g=0f;Manual20Input(ref g);
            float t=0;int n=0;
            while(t<40&&Drive10Flat<27.78f){
                g=1;
                if(hand){Manual20Input(ref g);if(rpm>Manual20Gears.redline*.965f&&shiftCut<=0)Manual20Shift(1);}
                Cars20Drive(g,0);t+=Step;
                if(Course18Rest(ref n))yield return null;
            }
            cars20Sprint=Drive10Flat>=27.7f?t:99;
        }
        IEnumerator Cars20Stop(){
            yield return Drive10Start(27.78f);
            var from=chassis.position;int n=0;
            for(float t=0;t<10&&Drive10Flat>.3f;t+=Step){Cars20Drive(-1,0);if(Course18Rest(ref n))yield return null;}
            cars20Way=Vector3.Distance(from,chassis.position);
        }
        IEnumerator Cars20Parts(){
            float rest=0;
            foreach(var (who,id) in new[]{("coupe",-2),("suv",Cars20Type("suv"))})
                foreach(int height in new[]{0,2,4}){
                    var build=new Car20{height=height};
                    Cars20Take(id,build);
                    yield return Drive10Start(0,0,0,3);
                    float over=chassis.position.y-drive10Top.y,gap=0,want=Upgrades20LiftOf(build,id<0?-1:id);
                    if(height==0)rest=over;
                    for(int i=0;i<4;i++){tires[i].GetWorldPose(out var hub,out _);gap=Mathf.Max(gap,Mathf.Abs(hub.y-tires[i].radius-drive10Top.y));}
                    Cars20Line(Mathf.Abs(over-rest-want)<.02f&&gap<.04f,$"{who} height {Upgrades20.Name(Upgrades20.Height,height)}",$"body {F1((over-rest)*100)} cm from stock, want {F1(want*100)}, tyres {F2(gap)} m from the road");
                    Cars20Look(new Vector3(-7,.8f,0),new Vector3(0,.6f,0));
                    yield return Cars20Shot($"height-{who}-{height}");
                    ReleaseCamera();
                }
            Cars20Take(-2);float spring=tires[0].suspensionSpring.spring,cut=Gears.cut;
            Cars20Take(-2,new Car20{stiff=2,box=1});
            Cars20Line(tires[0].suspensionSpring.spring>spring*1.2f&&Gears.cut<cut*.7f,"stiff springs and quick shifts fitted",$"WheelCollider spring {tires[0].suspensionSpring.spring:F0} from {spring:F0}, shift {F2(Gears.cut)} s from {F2(cut)}");
            var stock=VehicleTables.Coupe;
            float sprint=0,way=0;
            foreach(var (name,build) in new[]{("stock",new Car20()),("full build",Upgrades20.Test("full"))}){
                Cars20Take(-2,build);
                var figures=Upgrades20Figures(stock,build);
                yield return Cars20Run(false);
                yield return Cars20Stop();
                Cars20Line(Mathf.Abs(figures.sprint-cars20Sprint)<cars20Sprint*.2f&&Mathf.Abs(figures.braking-cars20Way)<cars20Way*.2f,
                    name+": the page against the road",$"0-100 {F1(figures.sprint)} s on the page, {F1(cars20Sprint)} s driven; braking {figures.braking:F0} m, driven {cars20Way:F0} m; {figures.horsepower:F0} hp");
                if(sprint>0)Cars20Line(cars20Sprint<sprint-.3f&&cars20Way<way-1,"the full build is quicker and stops shorter",$"{F1(sprint)} to {F1(cars20Sprint)} s, {way:F0} to {cars20Way:F0} m");
                sprint=cars20Sprint;way=cars20Way;
            }
        }

        // ---- the manual gearbox
        IEnumerator Cars20Manual(){
            var bound=new List<string>();
            foreach(var a in Actions.Buttons)if(a.name.Contains("Shift"))bound.Add(a.name+" "+a.bindings[0].effectivePath);
            Cars20Line(bound.Count==4,"the shift commands can be rebound",string.Join("; ",bound));
            var names=new List<string>();
            foreach(var offer in Stock124(System.Array.FindIndex(dealers124,s=>s.kind==Market124.Manual)).stock)names.Add(Manual20.Name(Lean20Kind(offer.id-100)));
            Cars20Line(names.Count>=4,"manual cars",string.Join("; ",names));
            foreach(var kind in new[]{"sedan","suv"}){
                int type=Cars20Type(kind);
                Cars20Take(type,new Car20{manual=1});
                int gears=Manual20Gears.top.Length,said=Manual20.Speeds(Lean20Kind(type));
                Cars20Line(gears==said,"a street "+kind+" has the gears its label says",$"{gears} gears, label {said}-speed");
            }
            Cars20Take(-2,new Car20{manual=1});
            Pad16.Host.pad20ShiftForMe=true;yield return Cars20Run(false);float auto=cars20Sprint;
            Pad16.Host.pad20ShiftForMe=false;yield return Cars20Run(true);float hand=cars20Sprint;
            Cars20Line(hand<auto&&auto<60,"converted coupe 0 to 100 km/h",$"I shift {F2(hand)} s, shift for me {F2(auto)} s");
            yield return Drive10Start(0);
            float g=0;Manual20Input(ref g);int n=0;
            var set=Manual20Gears;
            float fastest=0;
            for(float t=0;t<8;t+=Step){g=1;Manual20Input(ref g);Cars20Drive(g,0);fastest=Mathf.Max(fastest,Drive10Flat);if(Course18Rest(ref n))yield return null;}
            Cars20Line(gear==1&&fastest<set.top[0]*1.03f&&rpm>set.redline*.93f,"holds first at the limiter",$"gear {gear}, {F1(fastest*3.6f)} km/h, {rpm:F0} rpm");
            yield return Cars20Shot("gear-display");
            Manual20Pad(1);g=1;Manual20Input(ref g);
            Cars20Line(gear==2,"one press, one gear up",$"gear {gear}");
            yield return Drive10Start(set.top[2]*.9f);
            int refused=manual20Refused;gear=3;bool down=Manual20Shift(-1);
            Cars20Line(!down&&gear==3&&manual20Refused==refused+1,"a downshift that would over-rev is refused",$"gear {gear} at {F1(Drive10Flat*3.6f)} km/h");
            yield return Drive10Start(0);
            gear=1;Manual20Shift(-1);
            var from=chassis.position;
            for(float t=0;t<2.5f;t+=Step){g=1;Manual20Input(ref g);Cars20Drive(g,0);if(Course18Rest(ref n))yield return null;}
            float back=Vector3.Dot(chassis.position-from,chassis.rotation*Vector3.forward);
            Cars20Line(gear==-1&&back<-2,"reverse below first: gas drives back",$"gear {gear}, {F1(back)} m");
            yield return Drive10Start(0);
            gear=4;int stalls=manual20Stalls;float when=-1;
            for(float t=0;t<5&&when<0;t+=Step){g=1;Manual20Input(ref g);Cars20Drive(g,0);if(manual20Stalls>stalls)when=t;if(Course18Rest(ref n))yield return null;}
            Cars20Line(when>.5f&&manual20Stalled,"fourth from a standstill stalls",$"after {F1(when)} s");
            for(int i=0;i<30;i++){g=0;Manual20Input(ref g);Cars20Drive(g,0);}
            Manual20Shift(-1);Manual20Shift(-1);Manual20Shift(-1);
            for(float t=0;t<1;t+=Step){g=1;Manual20Input(ref g);Cars20Drive(g,0);if(Course18Rest(ref n))yield return null;}
            Cars20Line(!manual20Stalled&&Drive10Flat>1,"gas pressed again starts it",$"gear {gear}, {rpm:F0} rpm, {F1(Drive10Flat*3.6f)} km/h");
            // The bumpers: a short press shifts, the stick pushed leaves the wheel its button.
            yield return Drive10Start(0);
            g=0;Manual20Input(ref g);gear=1;
            bool lb=false,rb=true;Pad16.Host.Pad20Shoulders(this,ref lb,ref rb,false,true,Vector2.zero);
            bool waits=!rb;rb=false;Pad16.Host.Pad20Shoulders(this,ref lb,ref rb,false,false,Vector2.zero);
            g=0;Manual20Input(ref g);int up=gear;
            lb=true;Pad16.Host.Pad20Shoulders(this,ref lb,ref rb,true,false,new Vector2(0,1));
            Cars20Line(waits&&up==2&&lb,"bumpers: short press shifts, stick pushed opens the wheel",$"up to {up}, wheel {(lb?"open":"shut")}");
            Pad16.Host.Pad20Shoulders(this,ref lb,ref rb,false,false,Vector2.zero);manual20PadStep=0;
        }

        // ---- burnouts: the pedals as the game reads them
        IEnumerator Cars20Burnout(){
            foreach(var (who,id) in new[]{("coupe",-2),("muscle",Cars20Type("muscle")),
                ("hatchback",Cars20Type("hatchback")),("roadster",-1)}){
                Cars20Take(id);
                yield return Drive10Start(0);
                var from=chassis.position;int n=0,puffs=burnout20Puffs;float buzz=0,back=0;
                float spinning=0,drive=0,capacity=0;int paired=0,asleep=0;
                int firstDriven=tune18.Layout==AxleDrive.FWD?0:2;
                int crossed=0;
                for(float t=0;t<3.5f;t+=Step){
                    burnout20Go=burnout20Stop=1;Cars20Drive(0,0);buzz=Mathf.Max(buzz,Burnout20Buzz);back=Mathf.Min(back,Cars20Along);
                    if(burnout20Mode!=0){
                        var w=drive10Wheels[firstDriven];var tire=tires[firstDriven];
                        if(chassis.IsSleeping())asleep++;
                        bool split=true;
                        for(int j=0;j<4;j++){
                            var wheel=tires[j];
                            bool driven=j/2==firstDriven/2;
                            split&=driven?wheel.brakeTorque==0:wheel.brakeTorque>0&&wheel.motorTorque==0;
                        }
                        if(!split)crossed++;
                        if(split&&gear==1&&tire.motorTorque>0&&tires[firstDriven+1].motorTorque>0)paired++;
                        if(w.grounded&&w.omega*tire.radius-w.vx>2.5f)spinning+=Step;
                        if(w.grounded&&w.drive>drive){
                            var curve=tire.forwardFriction;
                            drive=w.drive;capacity=w.load*tire.radius*curve.stiffness*curve.extremumValue;
                        }
                    }
                    if(Course18Rest(ref n)){Burnout20Smoke(.1f);Drive10Late(.1f);yield return null;}
                }
                float moved=Vector3.Distance(from,chassis.position);
                Cars20Line(back>-.5f&&moved<12&&buzz>.3f,who+" both pedals at a standstill",$"moved {F1(moved)} m, never back faster than {F2(-back)} m/s, spin {F2(buzz)}, {burnout20Puffs-puffs} puffs");
                Cars20Line(crossed==0&&paired>100&&spinning>1&&burnout20Puffs>puffs,
                    who+" driven tire under brake hold",$"peak drive {drive:F0} Nm vs grip {capacity:F0} Nm, spin {F2(spinning)} s, paired {paired} steps, wrong axle {crossed}, asleep {asleep}");
                float end=firstDriven==0?1:-1;
                Cars20Look(new Vector3(-6,2.2f,4*end),new Vector3(0,.6f,end));
                for(int i=0;i<40;i++){burnout20Go=burnout20Stop=1;Cars20Drive(0,0);Burnout20Smoke(.02f);yield return null;}
                yield return Cars20Shot("burnout-"+who);
                // As the driver sees it, from behind.
                Cars20Look(new Vector3(0,2.3f,-7),new Vector3(0,.8f,0));
                for(int i=0;i<60;i++){burnout20Go=burnout20Stop=1;Cars20Drive(0,0);Burnout20Smoke(.02f);yield return null;}
                yield return Cars20Shot("burnout-"+who+"-behind");
                ReleaseCamera();
                for(float t=0;t<2;t+=Step){burnout20Go=1;burnout20Stop=0;Cars20Drive(1,0);if(Course18Rest(ref n))yield return null;}
                Cars20Line(Cars20Along>5,who+" brake let go: it launches",$"{F1(Cars20Along*3.6f)} km/h after 2 s");
                burnout20Go=burnout20Stop=0;
                yield return Drive10Start(25);
                for(float t=0;t<4;t+=Step){burnout20Go=burnout20Stop=1;Cars20Drive(0,0);if(Course18Rest(ref n))yield return null;}
                Cars20Line(Mathf.Abs(Cars20Along)<12,who+" at 90 km/h the brake wins",$"{F1(Cars20Along*3.6f)} km/h after 4 s");
            }
            burnout20Go=burnout20Stop=0;Burnout20Reset();
        }
    }

    public sealed partial class Shops15Host
    {
        static int Cars20Index{get{
            for(int i=0;i<Shops15Places.All.Length;i++)if(Shops15Places.All[i].name==Homecoming.Tuning20Name)return i;
            return -1;
        }}
        // The same event a controller's A button sends.
        bool Cars20Press(string name){
            var button=i3Shop.Root?.Q<Button>(name);
            if(button==null||button.resolvedStyle.display==DisplayStyle.None)return false;
            using var e=NavigationSubmitEvent.GetPooled();
            e.target=button;button.SendEvent(e);
            return true;
        }
        internal static IEnumerator Cars20Page(Homecoming game,Action<bool,string,string> line,Func<string,IEnumerator> shot){
            var me=shops15Live;
            if(me==null||!me.shops15Ready){line(false,"the shop is running","no");yield break;}
            me.Shops15Open(Cars20Index);
            yield return null;yield return null;
            yield return shot("shop-garage");
            bool opened=me.Cars20Press("upgrades");
            yield return null;yield return null;
            int cash=game.StreetCash;
            var own=me.upgrades20Cars[me.upgrades20Car].car;
            me.Cars20Press("tune-look-"+Upgrades20.Engine);
            yield return null;
            yield return shot("shop-upgrades");
            me.Cars20Press("tune-buy-"+Upgrades20.Engine);
            int price=Skills16.ShopPrice(Upgrades20.Price(Upgrades20.Engine,1));
            line(opened&&own.engine==1&&game.StreetCash==cash-price,"controller presses buy an engine stage",$"stage {own.engine}, ${cash-game.StreetCash} paid");
            yield return null;
            var focus=me.i3Shop.Root.focusController.focusedElement as Button;
            line(focus!=null&&focus.resolvedStyle.display!=DisplayStyle.None,"the controller keeps its place after buying",focus?.name??focus?.text??"nothing focused");
            for(int part=0;part<Upgrades20.Parts;part++){
                if(part==Upgrades20.Engine)continue;
                me.Upgrades20Look(part);
                me.Upgrades20Buy(part,me.upgrades20Value);
            }
            line(own.turbo==1&&own.height>0&&own.manual==1,"every part bought",$"turbo {own.turbo}, height {own.height}, stiff {own.stiff}, manual {own.manual}");
            yield return null;
            yield return shot("shop-bought");
            cash=game.StreetCash;
            me.Cars20Press("tune-sell-"+Upgrades20.Engine);
            line(own.engine==0&&game.StreetCash==cash+price/2,"selling back gives half",$"${game.StreetCash-cash}");
            var book=JsonUtility.FromJson<Car20Book>(JsonUtility.ToJson(game.Cars20Book));
            line(book.cars.Exists(c=>c.own==own.own&&c.turbo==1),"the book survives saving",book.cars.Count+" cars");
            for(int part=1;part<Upgrades20.Parts;part++)me.Upgrades20Sell(part);
            me.Cars20Press("tune-back");
            yield return null;
            line(me.i3Shop.Root!=null&&me.i3Shop.Root.Q("for-sale")==null,"tuning garage has no sales button","");
            me.Shops15Close();
            me.Shops15Open(11);
            yield return null;
            line(me.i3Shop.Root!=null&&me.i3Shop.Root.Q("for-sale")==null&&me.i3Shop.Root.Q("upgrades")!=null,
                "Bay Street upgrades only",Shops15Places.All[11].name);
            me.Shops15Close();
        }
    }

    public sealed partial class Homecoming
    {
        internal Car20Book Cars20Book=>Upgrades20Book;
        IEnumerator Cars20Shop(){
            Valley.RequestHour(12,true);
            Cars20Take(-2);
            int full=Upgrades20.FullBuild();
            Cars20Line(full>=800&&full<=1300,"price of a full build",$"${full}");
            Teleport(Shops15Places.Tuning,0);Shops15OnFoot();
            yield return Settle(30);
            Cars20Line(Shops15Clear(Shops15Places.Tuning)&&Shops15Clear(Shops15Places.TuningStreet),"tuning shop door and kerb are open ground",
                $"door in a building {town.InBuilding(Shops15Places.Tuning)}, kerb {town.InBuilding(Shops15Places.TuningStreet)}");
            yield return Cars20Shot("tuning-door");
            StreetPay(5000,"probe");
            yield return Shops15Host.Cars20Page(this,Cars20Line,Cars20Shot);
            // Use a separate kept street car for the parking and impact checks.
            var spot=Shops15Places.TuningStreet+Vector2.up*12;
            var car20=new Car20{type=Cars18.Sedan,paint=3,x=spot.x,y=spot.y,manual=1};
            Upgrades20Cars.Add(car20);Upgrades20Stand(car20);
            var at=new Vector2(car20.x,car20.y);
            Teleport(at+new Vector2(2.2f,0),0);Shops15OnFoot();
            yield return Settle(60);
            bool took=Street13Take();
            Cars20Line(took&&Manual20Car&&upgrades20Taken==car20,"a kept car is taken with its manual box",$"{(took?"taken":"not taken")} at {at}");
            yield return Settle(30);
            if(took){
                car20.height=2;Upgrades20Refit();
                yield return Settle(30);
                yield return Cars20Shot("bought-car");
                Street13Leave(player,heading,floor);walking=true;
                Cars20Line(Upgrades20Keeps(new Vector2(car20.x,car20.y))&&street13Left.Count>0,"the car stays where it was left",$"at {car20.x:F0}, {car20.y:F0}");
                var slot=street13Left[street13Left.Count-1];
                float lift=Upgrades20Parked(in slot);
                Cars20Line(lift>.05f,"a parked kept car keeps its ride height",$"body {F1(lift*100)} cm higher");
                // Bumped: loose for a moment, then parked again where it got to.
                bool woke=Crash8WakeParked(in slot);
                Crash8Car loose=null;
                foreach(var s in crash8Cars)if(s!=null&&s.active&&s.kept==car20)loose=s;
                if(loose!=null)loose.body.linearVelocity=loose.body.rotation*Vector3.forward*3;
                var from=slot.map;
                for(float t=0;t<8&&loose!=null&&loose.kept!=null;t+=Time.deltaTime)yield return null;
                var now=new Vector2(car20.x,car20.y);
                bool listed=false;
                foreach(var s in street13Left)if((s.map-now).sqrMagnitude<.01f)listed=true;
                Cars20Line(woke&&loose!=null&&loose.kept==null&&listed,"a bumped kept car is parked again and can be taken",$"moved {F1(Vector2.Distance(from,now))} m, {(listed?"listed":"gone")}");
            }
        }
        // A friend's own car with a raised body and the garage's respray, drawn from what co-op sends.
        IEnumerator Cars20Friend(){
            Teleport(Shops15Places.TuningStreet,0);Shops15OnFoot();
            yield return Settle(30);
            Coop16PlayersBegin();
            var map=player+Direction(heading)*7;
            var g=coop16Guests[1];
            g.here=g.heard=true;g.flags=F16Coupe|F16Parked|F16Walking;g.map=map+new Vector2(3,0);g.parkedMap=map;g.parkedHeading=heading+Mathf.PI*.5f;
            Coop29HearLook(1,new Coop29Look{seat=1,paint=10,finish=2,spare0=8});g.at=data.World(g.map,0);
            for(int i=0;i<20;i++){Coop16ShowPlayer(g,.02f);yield return null;}
            float hub=g.hubs[0]?g.hubHome[0].y-g.hubs[0].localPosition.y:0;
            bool colour=g.coat&&((Vector4)(g.coat.GetColor("_BaseColor")-Shops15Places.Paint[9])).magnitude<.01f;
            Cars20Line(g.shell&&g.shell.gameObject.activeSelf&&Mathf.Abs(hub-.08f)<.001f&&colour,"a friend's parked car is raised and resprayed",$"wheels {F1(hub*100)} cm below the body's place, paint {(colour?Shops15Places.PaintName[9]:"wrong")}");
            var aim=g.shell.position+Vector3.up*.6f;
            HoldCamera(aim+g.shell.right*6.5f+Vector3.up*.6f,aim,40);
            yield return Cars20Shot("friend-car");
            ReleaseCamera();
            Coop16PlayersEnd();
        }
    }
}
#endif
