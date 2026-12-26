using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    // -amherstTest -detail -cars20Probe [-cars20 lean,tip,manual,shop,town,cost,pictures]: body roll in numbers,
    // the manual gearbox, the upgrade shop. One PASS or FAIL line each.
    public sealed partial class Homecoming
    {
        int cars20Pass,cars20Fail;
        void Cars20Line(bool ok,string what,string numbers){
            if(ok)cars20Pass++;else cars20Fail++;
            Debug.Log($"CARS20 PROBE {(ok?"PASS":"FAIL")} {what}: {numbers}");
        }
        static string F1(float v)=>v.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture);
        static string F2(float v)=>v.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
        float Cars20Roll=>Mathf.Asin(Mathf.Clamp((chassis.rotation*Vector3.right).y,-1,1))*Mathf.Rad2Deg+swayRoll;
        float Cars20Pitch=>Mathf.Asin(Mathf.Clamp((chassis.rotation*Vector3.forward).y,-1,1))*Mathf.Rad2Deg+swayPitch;
        float Cars20Side=>Mathf.Abs(Vector3.Dot(chassis.linearVelocity,chassis.rotation*Vector3.forward)*chassis.angularVelocity.y);
        void Cars20Drive(float gas,float turn,bool handbrake=false){Motor(Step,gas,turn,handbrake);Drive10Wrap();}
        float Cars20Hold(float want)=>Mathf.Clamp((want-Drive10Flat)*.6f+.25f,0,1);
        int Cars20Type(string kind){
            for(int i=0;i<Neighborhood.Shapes18;i++)if(Lean20Kind(i).Name==kind)return i;
            return -9;
        }
        void Cars20Take(int id){
            Course18Take(id);Upgrades20Refit();
            manual20Was=false;manual20Stalled=false;
        }

        IEnumerator Cars20Probe(){
            testing=true;page=0;crash8Scripted=true;mute=true;
            Directory.CreateDirectory(TestFolder);
            clearDay=true;weather=0;rain=0;LightingPreset();
            crash8NoParked=true;trafficNone=true;Navigate(-1);
            yield return Settle(10);
            ResetTraffic();SolidClear();
            if(!ProbeRoad()){Debug.Log("CARS20 PROBE FAIL setup: no straight road");yield break;}
            Crash8Straight();
            drive10Base=Crash8At(20,0);
            drive10Top=new Vector3(drive10Base.x,data.Height(drive10Base)+120,-drive10Base.y);
            town.Stream(drive10Base,true);
            var only=Crash8Argument("-cars20");
            bool Want(string key)=>string.IsNullOrEmpty(only)?key!="pictures":Array.IndexOf(only.Split(','),key)>=0;
            if(Want("lean"))yield return Cars20Lean();
            if(Want("tip"))yield return Cars20Tip();
            if(Want("manual"))yield return Cars20Manual();
            if(Want("shop"))yield return Cars20Shop();
            if(Want("cost"))Cars20Cost();
            if(Want("pictures"))yield return Cars20Pictures();
            Cars20Take(-2);
            drive10OnPad=false;
            if(drive10Pad)Destroy(drive10Pad);
            Physics.SyncTransforms();
            if(Want("town"))yield return Cars20Town();
            Debug.Log($"CARS20 PROBE done: {cars20Pass} pass, {cars20Fail} fail");
        }

        // ---- 1. body roll
        float cars20Turn,cars20Steady,cars20Lat;
        IEnumerator Cars20Bend(float velocity){
            yield return Drive10Start(velocity);
            float turn=0,roll=0,lat=0,asked=0;int n=0,count=0;
            for(float t=0;t<6;t+=Step){
                turn=Mathf.Clamp(turn+(Lean20.Steady-Cars20Side)*.06f*Step,0,1);
                Cars20Drive(Cars20Hold(velocity),turn);
                if(t>4.5f){roll+=Mathf.Abs(Cars20Roll);lat+=Cars20Side;asked+=turn;count++;}
                if(Course18Rest(ref n))yield return null;
            }
            cars20Turn=asked/count;cars20Steady=roll/count;cars20Lat=lat/count;
        }
        // Lowest point of the drawn shell over the road, and how the arches sit against the tyres in this lean.
        string Cars20Clear(int id,out float ground,out float through){
            ground=9;through=0;
            var mesh=town.Street13Shell(id);var lean=Lean20Own;var turn=Quaternion.Euler(-swayPitch,0,swayRoll);
            var shift=lean.Place(Vector3.zero,swayPitch,swayRoll);
            var vertices=mesh.vertices;var pose=chassis.transform;
            foreach(var v in vertices)ground=Mathf.Min(ground,pose.TransformPoint(shift+turn*v).y-drive10Top.y);
            var axle=town.Axles18(id);
            float sunk=0,over=9;
            for(int w=0;w<4;w++){
                tires[w].GetWorldPose(out var hub,out _);
                var at=pose.InverseTransformPoint(hub);
                float arch=9,top=-9;
                foreach(var v in vertices){
                    if(v.x*at.x<0||Mathf.Abs(v.x)<Mathf.Abs(at.x)-.05f||Mathf.Abs(v.z-at.z)>.14f||v.y<axle.x+.05f)continue;
                    float y=(shift+turn*v).y;arch=Mathf.Min(arch,y);top=Mathf.Max(top,y);
                }
                if(arch>8)continue;
                sunk=Mathf.Max(sunk,at.y+tires[w].radius-arch);over=Mathf.Min(over,top-(at.y+tires[w].radius));
            }
            through=over;
            return $"shell {F2(ground)} m over the road, tyres {Mathf.RoundToInt(sunk*100)} cm up into the arches, {Mathf.RoundToInt(over*100)} cm under the wing above";
        }
        IEnumerator Cars20Lean(){
            var cars=new[]{("coupe",-2,2f,4f),("gt",-1,2f,4f),("sedan",Cars20Type("sedan"),4f,6f),("hatchback",Cars20Type("hatchback"),4.5f,7f),
                ("suv",Cars20Type("suv"),6.5f,8.5f),("muscle",Cars20Type("muscle"),4f,6.5f),("pickup",Cars20Type("pickup"),6.5f,8.5f),("van",Cars20Type("van"),6.5f,8.8f)};
            foreach(var (name,id,low,high) in cars){
                if(id==-9)continue;
                Cars20Take(id);
                yield return Cars20Bend(20);
                float steady=cars20Steady*Lean20.Steady/Mathf.Max(3,cars20Lat),turn=cars20Turn;
                string clear="";float ground=1,over=1;
                if(id>=0)clear=Cars20Clear(id,out ground,out over);
                Cars20Line(steady>low&&steady<high&&cars20Lat>6.5f,name+" roll at 0.8 g",$"{F1(steady)} deg (measured {F1(cars20Steady)} at {F2(cars20Lat/9.81f)} g), want {F1(low)} to {F1(high)}");
                if(id>=0)Cars20Line(ground>.06f&&over>0,name+" body and arches",clear);
                // The same turn thrown in from straight ahead, then flicked the other way.
                yield return Drive10Start(20);
                float t90=-1,peak=0,flick=0,tLat=-1;int n=0;
                for(float t=0;t<2.4f;t+=Step){
                    Cars20Drive(Cars20Hold(20),t<1.2f?turn:-turn);
                    if(t<1.2f){if(tLat<0&&Cars20Side>cars20Lat*.9f)tLat=t;peak=Mathf.Max(peak,Cars20Roll);if(t90<0&&Cars20Roll>cars20Steady*.9f)t90=t;}
                    else flick=Mathf.Min(flick,Cars20Roll);
                    if(Course18Rest(ref n))yield return null;
                }
                float over1=peak/cars20Steady-1,over2=-flick/cars20Steady-1;
                Cars20Line(t90>.12f&&t90<.5f&&over2>.02f&&over2<.45f,name+" builds up",$"90 % after {F2(t90)} s (the turn itself after {F2(tLat)} s), {Mathf.RoundToInt(over1*100)} % over going in, {Mathf.RoundToInt(over2*100)} % flicked the other way");
                // Hard stop, hard start.
                yield return Drive10Start(25);
                float dive=0;for(int i=0;i<300&&Drive10Flat>1;i++){Cars20Drive(-1,0);dive=Mathf.Min(dive,Cars20Pitch);if(Course18Rest(ref n))yield return null;}
                yield return Drive10Start(0);
                float squat=0;for(int i=0;i<250;i++){Cars20Drive(1,0);squat=Mathf.Max(squat,Cars20Pitch);if(Course18Rest(ref n))yield return null;}
                Cars20Line(dive<-.8f&&dive>-5&&squat>.3f&&squat<-dive,name+" dive and squat",$"nose {F1(-dive)} deg down braking, {F1(squat)} deg up pulling away");
                // Town pace.
                yield return Drive10Start(7.5f);
                float slow=0,slowLat=0;int count=0;
                for(float t=0;t<3;t+=Step){Cars20Drive(Cars20Hold(7.5f),.55f);if(t>2){slow+=Mathf.Abs(Cars20Roll);slowLat+=Cars20Side;count++;}if(Course18Rest(ref n))yield return null;}
                Cars20Line(slow/count<steady*.5f,name+" at 27 km/h",$"{F1(slow/count)} deg at {F2(slowLat/count/9.81f)} g");
            }
        }
        IEnumerator Cars20Tip(){
            int suv=Cars20Type("suv");int n=0;
            foreach(var (name,id,tall) in new[]{("suv",suv,true),("coupe",-2,false)}){
                Cars20Take(id);
                yield return Drive10Start(28);
                float up=1,roll=0;int most=0;
                for(float t=0;t<3;t+=Step){
                    Cars20Drive(Cars20Hold(28),1);
                    int off=0;for(int i=0;i<4;i++)if(!tires[i].GetGroundHit(out _))off++;
                    if(t>.2f)most=Mathf.Max(most,off);
                    up=Mathf.Min(up,(chassis.rotation*Vector3.up).y);roll=Mathf.Max(roll,Mathf.Abs(Cars20Roll));
                    if(Course18Rest(ref n))yield return null;
                }
                Cars20Line(up>.8f&&roll<18&&(tall?most>=1:most==0),name+" thrown into a bend at 100 km/h",$"{most} wheel(s) off the road at most, leaned {F1(roll)} deg, stayed upright ({F2(up)})");
                for(int kerb=0;kerb<2;kerb++){
                    yield return Drive10Start(0);
                    var right=chassis.rotation*Vector3.right;
                    if(kerb==1)Course18Box(drive10Top+right*3.2f+Vector3.up*.07f,new Vector3(.5f,.14f,14));
                    chassis.linearVelocity=right*11;Physics.SyncTransforms();
                    int tips=lean20Tips;up=1;
                    for(float t=0;t<3;t+=Step){Cars20Drive(0,0);up=Mathf.Min(up,(chassis.rotation*Vector3.up).y);if(Course18Rest(ref n))yield return null;}
                    Course18Clear();
                    bool over=up<.5f;
                    Cars20Line(over==(tall&&kerb==1),$"{name} sliding sideways at 40 km/h, {(kerb==1?"into a kerb":"nothing in the way")}",$"{(over?"went over":"stayed on its wheels")} (up {F2(up)}, kerb pushes {lean20Tips-tips})");
                }
            }
        }

        // ---- 2. the manual gearbox
        float cars20Sprint;
        IEnumerator Cars20Run(bool hand){
            yield return Drive10Start(0);
            var g=0f;Manual20Input(ref g);
            float t=0;int n=0;
            if(hand){
                // Handbrake and gas until the needle stands at a bit over half, then let go.
                var set=Manual20Gears;
                for(float r=0;r<2&&rpm<set.redline*.54f;r+=Step){g=1;Manual20Input(ref g);manual20Handbrake=true;Cars20Drive(g,0,true);if(Course18Rest(ref n))yield return null;}
            }
            while(t<40&&Drive10Flat<27.78f){
                g=1;
                if(hand){Manual20Input(ref g);if(rpm>Manual20Gears.redline*.965f&&shiftCut<=0)Manual20Shift(1);}
                Cars20Drive(g,0);t+=Step;
                if(Course18Rest(ref n))yield return null;
            }
            cars20Sprint=Drive10Flat>=27.7f?t:99;
        }
        IEnumerator Cars20Manual(){
            var sold=new List<(int type,int paint)>();Manual20Stock(sold);
            var names=new List<string>();foreach(var s in sold)names.Add(Manual20.Name(Lean20Kind(s.type)));
            Cars20Line(sold.Count>=4,"manual trims",string.Join("; ",names));
            var cars=new List<(string name,int id,int paint)>{("Your coupe",-2,0),("Your GT",-1,0)};
            foreach(var s in sold)cars.Add((Manual20.Name(Lean20Kind(s.type)),s.type,s.paint));
            foreach(var (name,id,paint) in cars){
                // The same car both ways: the box converted or the trim's own, then left to shift itself.
                upgrades20Forced=id<0?new Car20{own=id==-2?0:1,manual=1}:null;
                Cars20Take(id);if(id>=0)street13Paint=paint;
                Manual20.ShiftForMe=true;yield return Cars20Run(false);float auto=cars20Sprint;
                Manual20.ShiftForMe=false;yield return Cars20Run(true);float hand=cars20Sprint;
                Cars20Line(hand<auto-.1f&&auto<60,name+" 0 to 100 km/h",$"I shift {F2(hand)} s, shift for me {F2(auto)} s");
            }
            upgrades20Forced=new Car20{own=0,manual=1};
            Cars20Take(-2);
            yield return Drive10Start(0);
            float g=0;Manual20Input(ref g);int n=0;
            var set=Manual20Gears;
            // The limiter.
            float fastest=0;
            for(float t=0;t<8;t+=Step){g=1;Manual20Input(ref g);Cars20Drive(g,0);fastest=Mathf.Max(fastest,Drive10Flat);if(Course18Rest(ref n))yield return null;}
            Cars20Line(gear==1&&fastest<set.top[0]*1.03f&&rpm>set.redline*.93f,"holds first at the limiter",$"gear {gear}, {F1(fastest*3.6f)} km/h (redline at {F1(set.top[0]*3.6f)}), {rpm:F0} rpm");
            // One gear a press, and no reverse while rolling.
            int before=gear;castTaps.Add(Key.LeftShift);g=1;Manual20Input(ref g);castTaps.Remove(Key.LeftShift);
            Cars20Line(gear==before+1,"Shift key: one gear up",$"{before} to {gear}");
            Manual20Shift(1);Manual20Shift(1);
            yield return Drive10Start(set.top[2]*.9f);
            int refused=manual20Refused;gear=3;bool down=Manual20Shift(-1);
            Cars20Line(!down&&gear==3&&manual20Refused==refused+1,"a downshift that would over-rev is refused",$"gear {gear} at {F1(Drive10Flat*3.6f)} km/h, second ends at {F1(set.top[1]*3.6f)}");
            gear=1;down=Manual20Shift(-1);
            Cars20Line(!down&&gear==1,"no reverse while rolling",$"gear {gear} at {F1(Drive10Flat*3.6f)} km/h");
            yield return Drive10Start(0);
            gear=1;castTaps.Add(Key.LeftCtrl);g=0;Manual20Input(ref g);castTaps.Remove(Key.LeftCtrl);
            var from=chassis.position;
            for(float t=0;t<2.5f;t+=Step){g=1;Manual20Input(ref g);Cars20Drive(g,0);if(Course18Rest(ref n))yield return null;}
            float back=Vector3.Dot(chassis.position-from,chassis.rotation*Vector3.forward);
            Cars20Line(gear==-1&&back<-2,"reverse below first: gas drives back",$"gear {gear}, {F1(back)} m");
            float bg=0;
            for(float t=0;t<3;t+=Step){g=-1;Manual20Input(ref g);Cars20Drive(g,0);if(Course18Rest(ref n))yield return null;bg=Vector3.Dot(chassis.linearVelocity,chassis.rotation*Vector3.forward);}
            Cars20Line(Mathf.Abs(bg)<.1f,"brake stops and does not drive",$"{F2(bg)} m/s after 3 s of brake");
            // Too high a gear.
            yield return Drive10Start(0);
            gear=4;int stalls=manual20Stalls;float when=-1;
            for(float t=0;t<5&&when<0;t+=Step){g=1;Manual20Input(ref g);Cars20Drive(g,0);if(manual20Stalls>stalls)when=t;if(Course18Rest(ref n))yield return null;}
            Cars20Line(when>.5f&&when<4&&manual20Stalled,"fourth from a standstill stalls",$"after {F1(when)} s, engine {rpm:F0} rpm");
            for(int i=0;i<30;i++){g=0;Manual20Input(ref g);Cars20Drive(g,0);}
            castTaps.Add(Key.LeftCtrl);g=0;Manual20Input(ref g);castTaps.Remove(Key.LeftCtrl);
            for(float t=0;t<1;t+=Step){g=1;Manual20Input(ref g);Cars20Drive(g,0);if(Course18Rest(ref n))yield return null;}
            Cars20Line(!manual20Stalled&&rpm>set.idle*.9f,"gas pressed again starts it",$"gear {gear}, {rpm:F0} rpm, {F1(Drive10Flat*3.6f)} km/h");
            // The bumpers.
            if(Pad16.Host!=null){
                yield return Drive10Start(0);
                gear=1;bool lb=false,rb=true;Pad16.Host.Pad20Shoulders(this,ref lb,ref rb,Vector2.zero);
                bool hidden=!rb;rb=false;Pad16.Host.Pad20Shoulders(this,ref lb,ref rb,Vector2.zero);
                g=0;Manual20Input(ref g);int up=gear;
                lb=true;rb=false;Pad16.Host.Pad20Shoulders(this,ref lb,ref rb,Vector2.zero);lb=false;Pad16.Host.Pad20Shoulders(this,ref lb,ref rb,Vector2.zero);
                g=0;Manual20Input(ref g);
                lb=true;Pad16.Host.Pad20Shoulders(this,ref lb,ref rb,new Vector2(0,1));bool wheel=lb;
                Cars20Line(hidden&&up==2&&gear==1&&wheel,"bumpers: short press shifts, stick pushed opens the wheel",$"up to {up}, down to {gear}, wheel {(wheel?"open":"shut")}");
            }else Debug.Log("CARS20 PROBE note: the pad is not running here");
            upgrades20Forced=null;
        }

        // ---- 3. the shop
        IEnumerator Cars20Measure(){
            yield return Cars20Run(false);
            yield return Drive10Start(27.78f);
            var from=chassis.position;int n=0;
            for(float t=0;t<10&&Drive10Flat>.3f;t+=Step){Cars20Drive(-1,0);if(Course18Rest(ref n))yield return null;}
            cars20Way=Vector3.Distance(from,chassis.position);
        }
        float cars20Way;
        IEnumerator Cars20Shop(){
            Cars20Take(-2);upgrades20Forced=null;
            int full=Upgrades20.FullBuild();
            Cars20Line(full>=800&&full<=1300,"a full build costs about ten missions",$"${full}; a mission pays $90 on average");
            var stock=VehicleTables.Coupe;
            foreach(var (name,build) in new[]{("stock",(Car20)null),("full build",Upgrades20.Test("full"))}){
                upgrades20Forced=build;Cars20Take(-2);
                var page20=Upgrades20Figures(stock,build);
                yield return Cars20Measure();
                Cars20Line(Mathf.Abs(page20.sprint-cars20Sprint)<cars20Sprint*.15f&&Mathf.Abs(page20.braking-cars20Way)<cars20Way*.15f,
                    name+": the page against the road",$"0-100 {F1(page20.sprint)} s on the page, {F1(cars20Sprint)} s driven; braking {page20.braking:F0} m, driven {cars20Way:F0} m; {page20.horsepower:F0} hp");
            }
            foreach(var (who,id) in new[]{("coupe",-2),("suv",Cars20Type("suv")),("sedan",Cars20Type("sedan")),("muscle",Cars20Type("muscle"))})
                foreach(var build in new[]{(Car20)null,Upgrades20.Test("full")}){
                    upgrades20Forced=build;Cars20Take(id);
                    yield return Cars20Measure();
                    float page=Upgrades20Figures(id<0?VehicleTables.Coupe:Lean20Kind(id),build).sprint;
                    Cars20Line(Mathf.Abs(page-cars20Sprint)<cars20Sprint*.2f,$"{who} {(build==null?"stock":"full build")}: 0-100 on the page",$"{F1(page)} s, {F1(cars20Sprint)} s driven");
                }
            upgrades20Forced=new Car20{own=0,box=1};Cars20Take(-2);
            Cars20Line(Gears.cut<coupeGears.cut*.7f,"the faster gearbox reaches your own coupe",$"a shift takes {F2(Gears.cut)} s, stock {F2(coupeGears.cut)}");
            float rest=0;
            foreach(int height in new[]{0,1,2,3,4}){
                var build=new Car20{own=0,height=height};
                upgrades20Forced=build;Cars20Take(-2);
                yield return Drive10Start(0,0,0,3);
                float over=chassis.position.y-drive10Top.y,gap=0;
                if(height==0)rest=over;
                for(int i=0;i<4;i++){tires[i].GetWorldPose(out var hub,out _);gap=Mathf.Max(gap,Mathf.Abs(hub.y-tires[i].radius-drive10Top.y));}
                Cars20Line(Mathf.Abs(over-rest-Upgrades20.Lift(build))<.015f&&gap<.03f,"height "+Upgrades20.Name(Upgrades20.Height,height),$"body {Mathf.RoundToInt((over-rest)*100)} cm from stock, tyres {F2(gap)} m from the road");
            }
            upgrades20Forced=null;
            // The page itself, at the tuning shop.
            Cars20Take(-2);
            Teleport(Shops15Places.Tuning,0);Shops15OnFoot();
            yield return Settle(20);
            StreetPay(5000,"probe");
            foreach(var at in new[]{Shops15Places.Tuning,Shops15Places.TuningStreet}){
                if(Shops15Clear(at))continue;
                bool found=false;
                for(int r=1;r<=12&&!found;r++)for(int a=0;a<24&&!found;a++){
                    var p=at+new Vector2(Mathf.Cos(a*Mathf.PI/12),Mathf.Sin(a*Mathf.PI/12))*r;
                    if(Shops15Clear(p)){found=true;Debug.Log($"CARS20 PROBE note: {at} is taken (in a building {town.InBuilding(at)}), nearest open ground {p}");}
                }
            }
            Cars20Line(Shops15Clear(Shops15Places.Tuning)&&Shops15Clear(Shops15Places.TuningStreet),"tuning shop door and kerb are open ground",Shops15Places.Tuning.ToString());
            Shops15Host.Upgrades20Test(this,Cars20Line);
            // A car bought there is parked outside, has its gearbox, and stays.
            var sold=new List<(int type,int paint)>();Manual20Stock(sold);
            if(sold.Count>0){
                bool there=Manual20Deliver(sold[0].type,sold[0].paint,Shops15Places.TuningStreet);
                var car20=Upgrades20Cars[Upgrades20Cars.Count-1];
                var at=new Vector2(car20.x,car20.y);
                Teleport(at+new Vector2(2.2f,0),0);Shops15OnFoot();
                yield return Settle(20);
                bool took=there&&Street13Take();
                Cars20Line(took&&Manual20Car&&upgrades20Taken==car20,"a bought car is parked outside and taken with its manual box",$"{(there?"delivered":"not delivered")}, {(took?"taken":"not taken")} at {at}");
                var again=JsonUtility.FromJson<Car20Book>(JsonUtility.ToJson(Upgrades20Book));
                Cars20Line(again.cars.Count==Upgrades20Cars.Count,"the book survives saving",again.cars.Count+" cars");
                if(took){Street13Leave(player,heading,floor);}
            }
        }
        void Cars20Cost(){
            Cars20Take(Cars20Type("suv"));
            upgrades20Forced=new Car20{own=0,manual=1};
            var watch=new System.Diagnostics.Stopwatch();
            var motion=new Motion18{lean=Lean20Shape(0)};var pose=Matrix4x4.identity;
            const int n=20000;
            for(int i=0;i<100;i++){Lean20Step(Step,18);Manual20Step(Step,18,.5f,false);motion.Step(in pose,2.8f,.016f);}
            long bytes=GC.GetAllocatedBytesForCurrentThread();
            watch.Start();
            for(int i=0;i<n;i++){Lean20Step(Step,18);Manual20Step(Step,18,.5f,false);motion.Step(in pose,2.8f,.016f);pose=motion.Body(in pose);pose=Matrix4x4.identity;}
            watch.Stop();
            long made=GC.GetAllocatedBytesForCurrentThread()-bytes;
            float each=(float)(watch.Elapsed.TotalMilliseconds/n);
            // A frame has two steps of the car and at most a few dozen cars around.
            float frame=each*2+each*40;
            Cars20Line(frame<.3f&&made<1024,"cost",$"{F2(each*1000)} microseconds a step, about {F2(frame)} ms a frame with 40 cars, {made} bytes allocated over {n} steps");
            upgrades20Forced=null;
        }
        IEnumerator Cars20Town(){
            trafficNone=false;ResetTraffic();
            int all=0,manual=0;var seen=new HashSet<string>();
            foreach(var spot in new[]{new Vector2(-380,1420),new Vector2(-1065,67),new Vector2(-795,875)}){
                Place(spot,0);town.Stream(player,true);
                yield return Settle(90);
                foreach(var s in parkedNear){all++;if(Manual20.Trim(s.type,s.paint)){manual++;seen.Add(Lean20Kind(s.type).Name);}}
                if(town.lots10!=null)foreach(var s in town.lots10Near){all++;if(Manual20.Trim(s.type,s.paint)){manual++;seen.Add(Lean20Kind(s.type).Name);}}
                foreach(var c in traffic){all++;if(Manual20.Trim(c.type,c.color)){manual++;seen.Add(Lean20Kind(c.type).Name);}}
            }
            float share=manual/(float)Mathf.Max(1,all);
            Cars20Line(share>.07f&&share<.19f&&seen.Count>=3,"share of manual cars in town",$"{manual} of {all} ({Mathf.RoundToInt(share*100)} %), kinds: {string.Join(", ",seen)}");
        }

        // ---- pictures, from the screen itself
        IEnumerator Cars20Shot(string name){
            // The car is held still in its lean while the camera takes it.
            bool held=motoring&&!walking&&!chassis.isKinematic;
            if(held)chassis.isKinematic=true;
            for(int i=0;i<10;i++)yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(TestFolder,name+".png"));
            for(int i=0;i<3;i++)yield return null;
            if(held)chassis.isKinematic=false;
        }
        void Cars20Look(Vector3 eye,Vector3 aim){
            var p=chassis.position;var r=Quaternion.Euler(0,chassis.rotation.eulerAngles.y,0);
            HoldCamera(p+r*eye,p+r*aim,42);
        }
        IEnumerator Cars20Pictures(){
            
            foreach(var (name,id) in new[]{("sports",-2),("sedan",Cars20Type("sedan")),("hatch",Cars20Type("hatchback")),("suv",Cars20Type("suv")),("muscle",Cars20Type("muscle"))}){
                for(int after=0;after<2;after++){
                    Lean20.Off=after==0;
                    Cars20Take(id);
                    yield return Cars20Bend(20);
                    Cars20Look(new Vector3(0,.95f,7.4f),new Vector3(0,.75f,0));
                    yield return Cars20Shot($"roll-{name}-{(after==0?"before":"after")}");
                    Debug.Log($"CARS20 PROBE note: picture {name} {(after==0?"before":"after")} leaned {F1(Cars20Roll)} deg at {F2(Cars20Side/9.81f)} g");
                }
                ReleaseCamera();
            }
            Lean20.Off=false;
            foreach(var (name,id) in new[]{("coupe",-2),("suv",Cars20Type("suv"))})
                foreach(var (label,height) in new[]{("stock",0),("raised8",2),("lowered5",4)}){
                    upgrades20Forced=new Car20{own=0,height=height};
                    Cars20Take(id);
                    yield return Drive10Start(0,0,0,3);
                    Cars20Look(new Vector3(-7,.8f,0),new Vector3(0,.6f,0));
                    yield return Cars20Shot($"height-{name}-{label}");
                }
            ReleaseCamera();
            upgrades20Forced=null;
            // The gear display, driving.
            upgrades20Forced=new Car20{own=0,manual=1};
            Cars20Take(-2);
            yield return Drive10Start(0);
            var g=0f;Manual20Input(ref g);int n=0;
            for(float t=0;t<4;t+=Step){g=1;Manual20Input(ref g);if(rpm>Manual20Gears.redline*.9f&&gear<3&&shiftCut<=0)Manual20Shift(1);Cars20Drive(g,0);if(Course18Rest(ref n))yield return null;}
            yield return Cars20Shot("gear-display");
            upgrades20Forced=null;
            Cars20Take(-2);
            Teleport(Shops15Places.Tuning,0);Shops15OnFoot();
            yield return Settle(60);
            StreetPay(2000,"probe");
            for(int view=0;view<3;view++){
                Shops15Host.Upgrades20Show(view);
                yield return Cars20Shot(view==0?"shop-garage":view==1?"shop-upgrades":"shop-cars");
            }
            Shops15Host.Upgrades20Show(-1);
            page=3;
            yield return Cars20Shot("pause");
            page=0;
        }
    }

    public sealed partial class Shops15Host
    {
        static int Upgrades20Index{get{
            for(int i=0;i<Shops15Places.All.Length;i++)if(Shops15Places.All[i].name==Homecoming.Tuning20Name)return i;
            return -1;
        }}
        internal static void Upgrades20Show(int view){
            var me=shops15Live;if(me==null)return;
            if(view<0){me.Shops15Close();return;}
            if(!me.shops15Open)me.Shops15Open(Upgrades20Index);
            me.upgrades20Page=me.upgrades20Sales=false;
            if(view==1){me.Upgrades20Open();me.Upgrades20Look(Upgrades20.Engine,me.upgrades20Cars[me.upgrades20Car].car?.engine??0);}
            if(view==2){me.upgrades20Sales=true;Homecoming.Manual20Stock(me.upgrades20Sale);}
        }
        // Everything on the coupe, bought through the page's own buttons, then one engine stage sold back.
        internal static void Upgrades20Test(Homecoming game,Action<bool,string,string> line){
            var me=shops15Live;
            if(me==null||!me.shops15Ready){line(false,"the shop is running","no");return;}
            me.Shops15Open(Upgrades20Index);
            me.Upgrades20Open();
            me.upgrades20Car=0;me.Upgrades20Count();
            int cash=game.StreetCash,paid=0,bought=0;
            var build=Upgrades20.Test("full");build.manual=1;
            for(int part=0;part<Upgrades20.Parts;part++){
                int target=Upgrades20.Get(build,part);
                for(int value=part==Upgrades20.Engine?1:target;value<=target&&value>0;value++){
                    paid+=Skills16.ShopPrice(Upgrades20.Price(part,value));
                    if(me.Upgrades20Buy(part,value))bought++;
                }
            }
            var c=me.upgrades20Cars[0].car;
            line(c!=null&&c.engine==3&&c.turbo==1&&c.manual==1&&c.height==3&&game.StreetCash==cash-paid,"bought through the page",$"{bought} buys, ${paid}, record engine {c?.engine} height {c?.height}");
            int now=game.StreetCash;me.Upgrades20Sell(Upgrades20.Engine);
            int half=Skills16.ShopPrice(Upgrades20.Price(Upgrades20.Engine,3))/2;
            line(c.engine==2&&game.StreetCash==now+half,"selling back gives half",$"${half} for the third stage");
            while(c.engine>0)me.Upgrades20Sell(Upgrades20.Engine);
            for(int part=1;part<Upgrades20.Parts;part++)me.Upgrades20Sell(part);
            line(c.engine+c.turbo+c.manual+c.height==0,"all sold again",$"cash {game.StreetCash}");
            me.Shops15Close();
        }
    }
}
