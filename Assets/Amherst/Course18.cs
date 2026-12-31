#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    // -amherstTest -detail -course18Probe [-course18 coupe,gt,street3,traffic,doors,pictures]: every car on one short course
    // on the test pad (start, brake, turn, kerb, reverse, hit, get free), then the town's traffic as it moves.
    // One line of numbers and PASS or FAIL per car.
    public sealed partial class Homecoming
    {
        int course18Pass,course18Fail;
        readonly List<GameObject> course18Things=new List<GameObject>();
        readonly System.Text.StringBuilder course18Bad=new System.Text.StringBuilder();
        void Course18Want(bool ok,string what){if(!ok)course18Bad.Append(course18Bad.Length>0?", ":"").Append(what);}
        void Course18Verdict(string name,string numbers){
            bool ok=course18Bad.Length==0;
            if(ok)course18Pass++;else course18Fail++;
            Debug.Log($"COURSE18 {(ok?"PASS":"FAIL")} {name}: {numbers}{(ok?"":" | wrong: "+course18Bad)}");
            course18Bad.Clear();
        }
        // Several physics steps to a frame: nothing here is looked at.
        static bool Course18Rest(ref int n)=>++n%12==0;

        IEnumerator Course18Probe(){
            testing=true;page=0;crash8Scripted=true;mute=true;
            Directory.CreateDirectory(TestFolder);
            clearDay=true;weather=0;rain=0;LightingPreset();
            crash8NoParked=true;trafficNone=true;Navigate(-1);
            yield return Settle(10);
            ResetTraffic();SolidClear();
            if(!ProbeRoad()){Debug.Log("COURSE18 FAIL setup: no straight road");yield break;}
            Crash8Straight();
            drive10Base=Crash8At(20,0);
            drive10Top=new Vector3(drive10Base.x,data.Height(drive10Base)+120,-drive10Base.y);
            town.Stream(drive10Base,true);
            var only=Crash8Argument("-course18");
            bool Want(string key)=>string.IsNullOrEmpty(only)||Array.IndexOf(only.Split(','),key)>=0;
            var began=System.Diagnostics.Stopwatch.StartNew();
            var stock60=new Car20();
            for(int id=-2;id<Neighborhood.Shapes18;id++){
                string key=id==-2?"coupe":id==-1?"gt":"street"+id;
                if(!Want(key))continue;
                Cars20Take(id,stock60);
                CourseFresh60();
                yield return Course18Car(key);
            }
            Cars20Take(-2,stock60);
            CourseFresh60();
            drive10Forced=-1;drive10OnPad=false;
            if(drive10Pad)Destroy(drive10Pad);
            Physics.SyncTransforms();
            crash8NoParked=false;
            if(Want("parked"))yield return Course18Parked();
            if(Want("pinned"))yield return Course18Pinned();
            upgrades20Forced=null;
            Upgrades20Refit();
            if(Want("traffic"))yield return Course18Traffic();
            if(Want("doors"))yield return Course18Doors(only!=null);
            if(only!=null&&Want("pictures"))yield return Course18Pictures();
            if(only!=null&&Want("cost"))yield return Course18Cost();
            if(only!=null&&Want("night"))yield return Course18Night();
            if(only!=null&&Want("shade"))yield return Course18Shade();
            Debug.Log($"COURSE18 done: {course18Pass} pass, {course18Fail} fail, {D((float)began.Elapsed.TotalSeconds)} s");
        }
        // The pad swaps bodies without moving damage to a parked car as Street13 does.
        internal void CourseFresh60(){
            Wreck31Forget(Wreck31Active);
            Wreck31Mend();
            street13Health=Street13MaxHealth;
        }
        void Course18Take(int id){
            if(street13Other){street13Other=false;Street13Show();Street13BoxRestore();}
            street13Health=Street13MaxHealth;            // the hits of the last car are not this one's
            if(id<0){SelectVehicle(id==-2);return;}
            ParkPhysics();walking=false;
            street13Other=true;street13Type=id;street13Paint=id%12;street13Travel=0;
            Street13BoxFit();
        }
        GameObject Course18Box(Vector3 at,Vector3 size,bool round=false){
            var go=GameObject.CreatePrimitive(round?PrimitiveType.Cylinder:PrimitiveType.Cube);
            go.name="Course18 "+(round?"trunk":"block");
            go.transform.localScale=size;go.transform.position=at;
            course18Things.Add(go);Physics.SyncTransforms();
            return go;
        }
        void Course18Clear(){
            foreach(var go in course18Things)if(go)DestroyImmediate(go);
            course18Things.Clear();Crash8CarsClear();Physics.SyncTransforms();
        }
        // Reverse with the wheel turned, then straight: what a person does. Seconds until 3 m away, or -1.
        float course18Free;
        IEnumerator Course18Out(float most){
            var from=chassis.position;float t=0;int n=0;course18Free=-1;
            while(t<most){
                Motor(Step,-1,t<1.2f?-1:0,false);Crash8CarsStep(false);t+=Step;
                var d=chassis.position-from;d.y=0;
                if(d.magnitude>3){course18Free=t;break;}
                if(Course18Rest(ref n))yield return null;
            }
        }
        IEnumerator Course18Car(string name){
            // At rest: the tyres on the ground, inside their arches.
            yield return Drive10Start(0,0,0,2.5f);
            float gap=0,arch=0,shake=0;int n=0;float t;
            float ground=drive10Top.y;
            for(int i=0;i<4;i++){
                tires[i].GetWorldPose(out var hub,out _);
                gap=Mathf.Max(gap,Mathf.Abs(hub.y-tires[i].radius-ground));
                float model=street13Other?town.Axles18(street13Type).x:touring?sockets[i].y:Original(i).y;
                float off=chassis.transform.InverseTransformPoint(hub).y-model;
                if(Mathf.Abs(off)>Mathf.Abs(arch))arch=off;
            }
            var shell=street13Other?town.Street13Shell(street13Type).bounds:chassis.GetComponent<BoxCollider>().bounds;
            float clear=street13Other?chassis.position.y+shell.min.y-ground:shell.min.y-ground;
            Course18Want(gap<.03f,"tyres off the ground");
            Course18Want(Mathf.Abs(arch)<.05f,"wheels off their arches");
            Course18Want(clear>.06f,"body on the ground");
            float room=TravelerHeadroom();
            if(street13Other)Course18Want(room>.01f,"head through the roof");

            // Start: 0 to 50 km/h, then steady at 50.
            float to50=-1,yaw0=Drive10Yaw,drift=0,slip=0,slips=0;t=0;
            var start60=chassis.position;
            var lateral60=Quaternion.Euler(0,yaw0,0)*Vector3.right;
            float meters60=0;
            var damage60=Wreck31Current;
            string state60=$"damage {damage60?.Stage??Wreck31Damage.Step.Sound}, engine {D(damage60?.engine??0)}, power {D(damage60?.Power??1)}, pull {D(damage60?.steeringOffset??0)} deg, flats {damage60?.DriveFlats??0}, gear {gear}, gearbox {(Manual20Car?Manual20Mode?"manual":"assisted manual":"automatic")}";
            while(t<14&&to50<0){
                Motor(Step,1,0,false);t+=Step;
                if(Drive10Flat>=13.9f)to50=t;
                drift=Mathf.Max(drift,Mathf.Abs(Mathf.DeltaAngle(yaw0,Drive10Yaw)));
                meters60=Mathf.Max(meters60,Mathf.Abs(Vector3.Dot(chassis.position-start60,lateral60)));
                if(Course18Rest(ref n))yield return null;
            }
            float lift=0,rock=0;var was=chassis.linearVelocity;int count=0;
            for(t=0;t<3;t+=Step){
                Motor(Step,Drive10Flat<13.9f?.5f:0,0,false);Drive10Wrap();
                if(t>1){
                    var v=chassis.linearVelocity;lift+=(v.y-was.y)*(v.y-was.y)/(Step*Step);was=v;
                    var w=chassis.angularVelocity;rock+=w.x*w.x+w.z*w.z;count++;
                    for(int i=0;i<4;i++)slip+=Mathf.Abs(drive10Wheels[i].omega*tires[i].radius-Drive10Flat)/Mathf.Max(1,Drive10Flat);
                    slips+=4;
                }else was=chassis.linearVelocity;
                if(Course18Rest(ref n))yield return null;
            }
            shake=Mathf.Sqrt(lift/Mathf.Max(1,count));rock=Mathf.Sqrt(rock/Mathf.Max(1,count))*Mathf.Rad2Deg;slip/=Mathf.Max(1,slips);
            Course18Want(to50>1.5f&&to50<9,"start");Course18Want(drift<3,"drifts off line");
            Course18Want(shake<.6f&&rock<1.5f,"shakes");Course18Want(slip<.04f,"wheels not at road speed");

            // Brake from 50 km/h, and stand still afterwards.
            yield return Drive10Start(13.9f);
            var from=chassis.position;yaw0=Drive10Yaw;t=0;float dive=0;
            while(t<8&&Drive10Flat>.2f){Motor(Step,-1,0,false);t+=Step;dive=Mathf.Min(dive,Drive10Pitch);if(Course18Rest(ref n))yield return null;}
            float stop=Vector3.Distance(from,chassis.position),pull=Mathf.Abs(Mathf.DeltaAngle(yaw0,Drive10Yaw));
            for(int i=0;i<150;i++){Motor(Step,0,0,false);if(Course18Rest(ref n))yield return null;}
            float creep=chassis.linearVelocity.magnitude;
            Course18Want(stop>7&&stop<17,"braking distance");Course18Want(pull<4,"pulls aside");Course18Want(creep<.03f,"does not stand still");

            // Turn: full lock at walking pace, then hard at 58 km/h.
            yield return Drive10Start(4);
            float turned=0,run=0,last=Drive10Yaw;
            for(t=0;t<7;t+=Step){
                Motor(Step,Drive10Flat<4?.6f:0,1,false);
                float now=Drive10Yaw;if(t>2){turned+=Mathf.DeltaAngle(last,now)*Mathf.Deg2Rad;run+=Drive10Flat*Step;}last=now;
                if(Course18Rest(ref n))yield return null;
            }
            float circle=run/Mathf.Max(.01f,Mathf.Abs(turned));
            yield return Drive10Start(16);
            float lean=0,slide=0,side=0;
            for(t=0;t<3;t+=Step){
                Motor(Step,.4f,1,false);
                lean=Mathf.Max(lean,Mathf.Abs(Drive10Roll));slide=Mathf.Max(slide,Mathf.Abs(Drive10Beta));side=Mathf.Max(side,Mathf.Abs(chassis.angularVelocity.y)*Drive10Flat);
                if(Course18Rest(ref n))yield return null;
            }
            Course18Want(circle>3.5f&&circle<7.5f,"turning circle");
            Course18Want(lean<9&&slide<30&&side>5,"hard turn");

            // Kerb: 12 cm at 18 km/h.
            yield return Drive10Start(0);
            Course18Box(chassis.position+new Vector3(0,.06f-(chassis.position.y-ground)-.0f,12),new Vector3(12,.12f,8));
            from=chassis.position;float up=1,hop=0;t=0;
            while(t<9&&chassis.position.z-from.z<24){
                Motor(Step,Drive10Flat<5?1:0,0,false);t+=Step;
                up=Mathf.Min(up,(chassis.rotation*Vector3.up).y);hop=Mathf.Max(hop,chassis.linearVelocity.y);
                if(Course18Rest(ref n))yield return null;
            }
            bool over=chassis.position.z-from.z>=24;
            Course18Clear();
            Course18Want(over&&up>.97f&&hop<1.5f,"kerb");

            // Reverse for four seconds.
            yield return Drive10Start(0);
            yaw0=Drive10Yaw;from=chassis.position;
            for(t=0;t<4;t+=Step){Motor(Step,-1,0,false);if(Course18Rest(ref n))yield return null;}
            float back=Drive10Flat,off2=Mathf.Abs(Mathf.DeltaAngle(yaw0,Drive10Yaw));
            Course18Want(back>2&&back<13&&off2<4&&chassis.position.z<from.z,"reverse");

            // Hits, each held on the gas for a while and then reversed out of.
            string free="";float worst=0;
            foreach(string what in new[]{"wall","trunk","car","boxed"}){
                Course18Clear();
                CourseFresh60();
                yield return Drive10Start(0);
                var at=chassis.position;at.y=ground;
                if(what=="wall")Course18Box(at+new Vector3(0,1.3f,10),new Vector3(9,2.6f,1.2f));
                else if(what=="trunk")Course18Box(at+new Vector3(.45f,2.5f,8),new Vector3(.5f,2.5f,.5f),true);
                else{
                    var ahead=Crash8Spawn(0,at+new Vector3(.5f,.02f,9),Quaternion.Euler(0,what=="car"?20:80,0),Vector3.zero);
                    if(ahead!=null){ahead.parked=true;ahead.wreck=true;}
                    if(what=="boxed"){var behind=Crash8Spawn(1,at+new Vector3(-.3f,.02f,-6.5f),Quaternion.Euler(0,85,0),Vector3.zero);if(behind!=null){behind.parked=true;behind.wreck=true;}}
                }
                chassis.linearVelocity=chassis.rotation*Vector3.forward*8;Drive10Rest();speed=8;
                for(t=0;t<2.5f;t+=Step){Motor(Step,1,0,false);Crash8CarsStep(false);if(Course18Rest(ref n))yield return null;}
                float tip=(chassis.rotation*Vector3.up).y;
                yield return Course18Out(8);
                free+=(free.Length>0?", ":"")+what+" "+D(course18Free);
                worst=Mathf.Max(worst,course18Free<0?99:course18Free);
                if(course18Free<0||course18Free>4){
                    Course18Want(false,"stuck at "+what);
                    Debug.Log($"COURSE18 held {name} at {what}: {Held18(.1f)}");
                }
                Course18Want(tip>.9f&&Drive10Sane,"tips over at "+what);
            }
            Course18Clear();
            Course18Verdict(name,$"{tune18.Name} {D(chassis.mass)} kg; tyre gap {D(gap*1000)} mm, wheel in arch {D(arch*1000)} mm, clearance {D(clear)} m, over the head {D(room)} m; 0-50 {D(to50)} s; at 50: shake {D(shake)} m/s2, rock {D(rock)} deg/s, slip {D(slip*100)} %; "+
                $"50-0 {D(stop)} m, dive {D(-dive)} deg, then {D(creep*1000)} mm/s; circle {D(circle)} m; hard turn {D(side/9.81f)} g, roll {D(lean)} deg, slide {D(slide)} deg; kerb hop {D(hop)} m/s, tilt {D(Mathf.Acos(Mathf.Min(1,up))*Mathf.Rad2Deg)} deg; reverse {D(back)} m/s; seconds to get free: {free}; drift {D(meters60)} m, yaw {D(drift)} deg, brake pull {D(pull)} deg; start {state60}");
        }
        // On the road: roll up to a car at the kerb at walking pace, touch it, and reverse away.
        int parkedStops60;
        IEnumerator Course18Parked(){
            var slot=default(ParkedSlot);bool found=false;
            // Kerbside cars stand downtown only, and appear a few frames after the player arrives.
            Place(new Vector2(-380,1420),0);town.Stream(player,true);
            for(int k=0;k<200&&!found;k++){
                yield return null;
                if(k<60)continue;
                float near=float.PositiveInfinity;
                foreach(var s in parkedNear){
                    float d=(s.map-player).sqrMagnitude;
                    if(d>=near)continue;
                    // Only one with room behind it: in a full row the test would start inside the next parked car.
                    var from=s.map-s.forward*(s.length*.5f+3.6f);bool room=true;
                    foreach(var other in parkedNear)room&=(other.map-s.map).sqrMagnitude<.01f||(other.map-from).sqrMagnitude>7*7;
                    if(room){near=d;slot=s;found=true;}
                }
            }
            if(!found){Course18Want(false,"no parked car with room behind it near the test road");Course18Verdict("parked","none");yield break;}
            float worst=0;string free="";
            foreach(float pace in new[]{.25f,.7f}){
                // Leave less than a meter so even the slower run reaches the bumper.
                var start=slot.map-slot.forward*(slot.length*.5f+2.9f);
                Place(start,Heading(slot.forward));town.Stream(start,true);
                yield return Settle(6);
                Solid8Rebuild(start,slot.forward);
                speed=0;Engage();int n=0,stops60=parkedStops60;
                float gap60=float.PositiveInfinity;
                for(float t=0;t<4;t+=Step){
                    Motor(Step,Drive10Flat<pace?.35f:0,0,false);
                    gap60=Mathf.Min(gap60,BoxGap(shellMap,shellForward,shellLength,shellWidth,slot.map,slot.forward,slot.length,slot.width,out _));
                    if(n++%4==0)yield return null;
                }
                bool parkedBrake=parkedStops60!=stops60;
                Course18Want(gap60<.05f,"missed the parked car");
                yield return Course18Out(6);
                free+=(free.Length>0?", ":"")+D(course18Free)+(parkedBrake?" (stopped dead)":"");
                worst=Mathf.Max(worst,course18Free<0?99:course18Free);
                if(course18Free<0)Debug.Log("COURSE18 held at a parked car: "+Held18(.1f));
                Course18Want(!parkedBrake,"stopped dead by the old rule");
            }
            Course18Want(worst<4,"stuck at a parked car");
            Course18Verdict("parked",$"seconds to get free after touching it at 0.25 and 0.7 m/s: {free}");
        }

        // Flank to flank with a parked car and the wheel held towards it, which swings a corner into the car.
        // Nobody straightens the wheel here: the car alongside has to give way. First the place on the busy
        // route where the car once stood for 45 s, then cars along the same street.
        IEnumerator Course18Pinned(){
            var spot=new Vector2(-406.75f,1656.83f);
            Place(spot,-177*Mathf.Deg2Rad);town.Stream(spot,true);
            for(int k=0;k<90;k++)yield return null;
            var cars=new List<(Vector2 map,Vector2 forward,float width)>();
            if(town.lots10!=null)foreach(var c in town.lots10Near)if(!c.gone)cars.Add((c.map,c.forward,c.width));
            foreach(var c in parkedNear)cars.Add((c.map,c.forward,c.width));
            cars.Sort((x,y)=>(x.map-spot).sqrMagnitude.CompareTo((y.map-spot).sqrMagnitude));
            string all="";int tried=0,next=0;float worst=0;
            // Which pedal, and which corner goes into the car: nose or tail.
            var ways=new (string name,float gas,bool nose)[]{("spot, back",-1,true),("back, nose in",-1,true),("back, tail in",-1,false),("forwards, nose in",.6f,true)};
            foreach(var way in ways){
                Vector2 at=spot,other=default;float h=-177*Mathf.Deg2Rad,side=-1;bool found=tried==0;
                if(found){
                    // The car there is part of the map, in no list of cars that come and go.
                    float near=3;
                    if(town.Street13MapCar(spot,Valley.CarLength,Valley.CarWidth,ref near,out _,out _,out var pose))other=new Vector2(pose.m03,-pose.m23);
                    else Course18Want(false,"no car beside the spot");
                }
                // The street cars: a side of the car with room to stand on.
                for(;tried>0&&next<cars.Count&&!found;next++){
                    var c=cars[next];
                    if((c.map-spot).sqrMagnitude<9||(c.map-spot).sqrMagnitude>250*250)continue;
                    var right=new Vector2(-c.forward.y,c.forward.x);
                    for(int k=0;k<2&&!found;k++){
                        side=k==0?-1:1;h=Heading(c.forward);
                        at=c.map-right*(side*(c.width*.5f+shellWidth*.5f+.08f));
                        Place(at,h);town.Stream(at,true);
                        yield return Settle(6);
                        Way18Fetch();
                        found=!town.Blocked(at,.9f)&&!Way18Hits(at-Direction(h)*1.38f,h);
                    }
                    other=c.map;
                }
                if(!found){Course18Want(false,"no place for "+way.name);continue;}
                tried++;
                Place(at,h);town.Stream(at,true);
                yield return Settle(6);
                speed=0;Engage();SolidWorldLive=true;
                int n=0,shoved=shove18Count;float t=0,free=-1;var from=chassis.position;
                // Nose in: towards the car when driving forwards, away from it in reverse.
                float turn=(way.nose?side:-side)*Mathf.Sign(way.gas);
                for(;t<5;t+=Step){
                    Motor(Step,way.gas,turn,false);
                    var d=chassis.position-from;d.y=0;
                    if(d.magnitude>1.5f){free=t;break;}
                    if(n++%4==0)yield return null;
                }
                all+=(all.Length>0?", ":"")+way.name+" "+D(free)+(shove18Count>shoved?" (it gave way)":"");
                worst=Mathf.Max(worst,free<0?99:free);
                Course18Want(motoring&&Drive10Sane,"lost the car at "+way.name);
                if(free<0){Course18Want(false,"pinned at "+way.name);Debug.Log($"COURSE18 pinned at {way.name}, {player}, heading {D(heading*Mathf.Rad2Deg)}, car at {other}: {Held18(.1f)}");}
            }
            Course18Verdict("pinned",$"seconds to get 1.5 m away with the wheel held into a parked car: {all}");
        }

        // Each car on the street: in a hard left turn, from the driver's side, from the driver's seat and standing.
        IEnumerator Course18Pictures(){
            string folder=Path.Combine(TestFolder,"course18");Directory.CreateDirectory(folder);
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            trafficNone=true;ResetTraffic();SolidClear();
            for(int id=-2;id<Neighborhood.Shapes18;id++){
                string key=id==-2?"coupe":id==-1?"gt":"street"+id;
                Course18Take(id);
                Place(Crash8At(20,0),Heading(crash8Along));town.Stream(player,true);
                yield return Settle(20);
                speed=0;Engage();
                for(int i=0;i<120;i++){Motor(Step,0,0,false);if(i%2==1)yield return null;}
                yield return Course18Look(folder,key+"-rest",new Vector3(-4.4f,1.2f,2.6f),new Vector3(0,.7f,0));
                for(int i=0;i<330;i++){Motor(Step,i<150?.6f:.3f,i<200?0:-1,false);if(i%2==1)yield return null;}
                if(id==-2){
                    // Blotches on the red paint: with everything, without mirrors, without bounced light.
                    var eye=new Vector3(-4.6f,1.7f,2.4f);
                    yield return Course18Look(folder,"paint",eye,new Vector3(-.5f,.75f,-.1f));
                    var was=gfx15Mirror.mode.value;gfx15Mirror.mode.Override(UnityEngine.Rendering.Universal.ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled);
                    yield return Course18Look(folder,"paint-nomirrors",eye,new Vector3(-.5f,.75f,-.1f));
                    gfx15Mirror.mode.Override(was);bool lit=bounceLight.enabled.value;bounceLight.enabled.Override(false);
                    yield return Course18Look(folder,"paint-nobounce",eye,new Vector3(-.5f,.75f,-.1f));
                    bounceLight.enabled.Override(lit);
                }
                yield return Course18Look(folder,key+"-turn",new Vector3(-3.2f,1.1f,4.6f),new Vector3(0,.6f,.4f));
                yield return Course18Look(folder,key+"-driver",new Vector3(-2.6f,1.35f,1.0f),new Vector3(-.3f,.95f,-.1f));
                hood=false;cockpit=true;seatFresh=true;
                for(int i=0;i<40;i++){Motor(Step,0,0,true);if(i%2==1)yield return null;}
                yield return Course18Draw(12);
                Course18Save(folder,key+"-seat");
                cockpit=false;
            }
            Course18Take(-2);
        }
        // Tyres and undersides from behind at sunrise and in the afternoon, driving either way along the road;
        // the player's two cars also as they were before their dark finishes stopped mirroring the hidden sky.
        IEnumerator Course18Shade(){
            string folder=Path.Combine(TestFolder,"shade18");Directory.CreateDirectory(folder);
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            trafficNone=true;ResetTraffic();SolidClear();
            var dark=new List<(Material m,float hidden)>();
            foreach(var all in new[]{coachwork.Values,finish.Values,(IEnumerable<Material>)carTrim.Values})foreach(var m in all)
                if(m&&m.IsKeywordEnabled("_OCCLUSIONMAP"))dark.Add((m,m.GetFloat("_OcclusionStrength")));
            Course18Want(dark.Count>=8,"only "+dark.Count+" dark finishes");
            float hour=Valley.Hour;
            foreach(var (time,label) in new[]{(7.1667f,"0710"),(14f,"1400")}){
                Valley.RequestHour(time,true);
                for(int id=-2;id<Neighborhood.Shapes18;id++){
                    string key=id==-2?"coupe":id==-1?"gt":"street"+id;
                    Course18Take(id);
                    for(int way=0;way<(id<0?2:1);way++){
                        Place(Crash8At(20,0),Heading(crash8Along)+way*Mathf.PI);town.Stream(player,true);
                        yield return Settle(id==-2&&way==0?90:20);
                        speed=0;Engage();
                        for(int i=0;i<90;i++){Motor(Step,0,0,false);if(i%2==1)yield return null;}
                        for(int old=id<0?1:0;old>=0;old--){
                            foreach(var (m,hidden) in dark)m.SetFloat("_OcclusionStrength",old>0?0:hidden);
                            yield return Course18Look(folder,key+"-"+label+(way>0?"-back":"")+(old>0?"-before":""),new Vector3(-1.7f,.75f,-4.6f),new Vector3(0,.45f,-1));
                        }
                    }
                }
            }
            Course18Take(-2);Valley.RequestHour(hour,true);
            Course18Verdict("shade",dark.Count+" dark finishes");
        }
        // Every car after dark, from the front and from behind with the brakes on; and a police car on call.
        IEnumerator Course18Night(){
            string folder=Path.Combine(TestFolder,"night18");Directory.CreateDirectory(folder);
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            trafficNone=true;ResetTraffic();SolidClear();
            float hour=Valley.Hour;Valley.RequestHour(21.5f,true);
            for(int id=-2;id<Neighborhood.Shapes18;id++){
                string key=id==-2?"coupe":id==-1?"gt":"street"+id;
                Course18Take(id);
                Place(Crash8At(20,0),Heading(crash8Along));town.Stream(player,true);
                yield return Settle(id==-2?90:20);
                speed=0;Engage();
                for(int i=0;i<120;i++){Motor(Step,0,0,false);if(i%2==1)yield return null;}
                yield return Course18Look(folder,key+"-front",new Vector3(-3.4f,1.3f,6.2f),new Vector3(0,.7f,1));
                for(int i=0;i<300;i++){Motor(Step,i<260?.6f:-1,0,false);if(i%2==1)yield return null;}
                yield return Course18Look(folder,key+"-brakes",new Vector3(-3.4f,1.4f,-6.2f),new Vector3(0,.7f,-1));
            }
            Course18Take(-2);Valley.RequestHour(hour,true);
        }
        // Out of every car with the F key and in again, in steps of a thirtieth of a second: does the door open and shut,
        // does the figure move without a jump, and is the player where the key should have put them?
        IEnumerator Course18Doors(bool pictures,int first=-2){
            string folder=Path.Combine(TestFolder,"doors18");
            if(pictures)Directory.CreateDirectory(folder);
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            trafficNone=true;ResetTraffic();SolidClear();
            crash8Scripted=false;board18Shown=true;
            // Run an original sedan on the same pad with the same door timing.
            bool dealerRun=first==Cars18.Juniper124;
            for(int index=dealerRun?first-1:first;index<Neighborhood.Shapes18;index++){
                int id=index<first?Cars18.Sedan:index;
                if(dealerRun)Street13CarsDispose();
                string key=id==-2?"coupe":id==-1?"gt":"street"+id;
                Course18Take(id);
                Place(Crash8At(20,0),Heading(crash8Along));town.Stream(player,true);
                yield return Settle(20);
                if(dealerRun){street13OwnMap=player+crash8Along*30;street13OwnHeading=heading;street13OwnDeck=null;}
                speed=0;hood=cockpit=false;
                float before=Time.captureDeltaTime;Time.captureDeltaTime=1/30f;
                for(int i=0;i<30;i++)yield return null;
                var home=player;
                // Taken once: after stepping out of a street car, car is the player's own again, parked elsewhere.
                var p=car.position;var r=Quaternion.Euler(0,car.rotation.eulerAngles.y,0);
                string numbers="";
                for(int way=0;way<2;way++){
                    string name=way==0?"out":"in";
                    if(way==1){
                        // From a few steps away, so that the walk to the door is seen too.
                        var off=player-new Vector2(p.x,-p.z);off.Normalize();
                        var beside=player;float back=1.5f;
                        // A street car opens only within Street13TakeReach: as far away as that allows.
                        if(id>=0)for(back=0;back<1.5f;back+=.1f){
                            Move10Put(beside+off*(back+.2f),Heading(-off));
                            if(Street13Nearby().kind==0)break;
                        }
                        Move10Put(beside+off*back,Heading(-off));
                        if(id>=0){var near=Street13Nearby();Debug.Log($"COURSE18 {key} from {D(back)} m further, gap {D(near.gap)} m, kind {near.kind}");}
                        for(int i=0;i<15;i++)yield return null;
                    }
                    HoldCamera(p+r*new Vector3(-4.6f,1.7f,2.4f),p+r*new Vector3(-.5f,.75f,-.1f),50);
                    castTaps.Add(Key.F);yield return null;castTaps.Remove(Key.F);
                    bool started=Playing55;
                    if(dealerRun&&started&&way==0){
                        var body=Cars18.Body(id);
                        var target=motion52.Local(walker.position);
                        Debug.Log($"COURSE18 {key} seat {body.Seat:F3}, stand {body.Stand:F3}, door stance {board18Stand:F3}, walker {target:F3}");
                    }
                    float open=0,left=0,most=0,hipAt=0,time=0,limb=0,limbAt=0;int frames=0;Vector3 last=default;
                    var sides=new[]{activePerson.left,activePerson.right};var bent=new Quaternion[8];
                    while(Playing55&&frames<120){
                        var hips=activePerson.pelvis.position;
                        float rate=frames>0?(hips-last).magnitude*30:0;
                        if(rate>most){most=rate;hipAt=board18Time-board18Walk;}
                        last=hips;left=id<0?doors18.On?doors18Open:0:Neighborhood.Player18.Wide;open=Mathf.Max(open,left);
                        // An arm or a leg that takes on another pose at once: the largest turn of a joint in one step.
                        for(int j=0;j<8;j++){
                            var side=sides[j/4];var now=(j%4==0?side.upper:j%4==1?side.lower:j%4==2?side.thigh:side.knee).localRotation;
                            float turned=frames>0?Quaternion.Angle(bent[j],now):0;bent[j]=now;
                            if(turned>limb){limb=turned;limbAt=frames/30f;}
                        }
                        if(pictures&&frames%5==2){
                            yield return Course18Freeze();
                            Course18Save(folder,$"{key}-{name}-{frames:00}");
                        }
                        frames++;yield return null;
                    }
                    Course18Want(!Playing55,"animation timeout "+name);
                    left=id<0?doors18.On?doors18Open:0:Neighborhood.Player18.Wide;
                    time=frames/30f;
                    float step=(activePerson.pelvis.position-last).magnitude;
                    numbers+=$"{(way==0?"":"; ")}{name} {D(time)} s, door {D(open)}, left open {D(left)}, hips {D(most)} m/s at {D(hipAt)} s relative to door reach, last step {D(step)} m, joint {D(limb)} deg a step at {D(limbAt)} s, walk {D(board18Walk)} s";
                    Course18Want(started,"no animation "+name);
                    Course18Want(open>.95f,"door stays shut "+name);
                    Course18Want(left<.1f,"door left open "+name);
                    Course18Want(most<4.5f,"figure jumps "+name);
                    Course18Want(step<.12f,"figure jumps at the end "+name);
                    Course18Want(walking==(way==0),way==0?"still in the car":"not in the car");
                    if(way==1){
                        Course18Want(street13Other==id>=0&&(id<0||street13Type==id),"another car");
                        Course18Want((player-home).magnitude<.3f,"car moved");
                    }
                    for(int i=0;i<30;i++)yield return null;
                }
                ReleaseCamera();
                Time.captureDeltaTime=before;
                Course18Verdict("doors "+key,numbers);
            }
            board18Shown=false;crash8Scripted=true;
            Course18Take(-2);
        }
        // One picture of this very moment: without a window the view is drawn by hand, and the clock stands still for it.
        IEnumerator Course18Freeze(){
            if(Application.isBatchMode)lens.Render();else yield return new WaitForEndOfFrame();
        }
        IEnumerator Course18Look(string folder,string name,Vector3 eye,Vector3 look){
            var p=chassis.position;var r=Quaternion.Euler(0,chassis.rotation.eulerAngles.y,0);
            HoldCamera(p+r*eye,p+r*look,50);
            yield return Course18Draw(12);
            Course18Save(folder,name);
            ReleaseCamera();
        }
        // Without a window nothing is drawn by itself. A few frames, so that shadows and smoothing settle.
        IEnumerator Course18Draw(int frames){
            for(int i=0;i<frames;i++){if(Application.isBatchMode)lens.Render();yield return null;}
            if(Application.isBatchMode)lens.Render();else yield return new WaitForEndOfFrame();
        }
        void Course18Save(string folder,string name){
            var image=CaptureView();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());
            Destroy(image);
            Debug.Log("COURSE18 picture "+name);
        }

        sealed class Course18Seen {public Vector2 at,rear,forward;public float travel,steer,speed;public int frame,told=-999;}
        // Traffic by body: steps that do not fit the speed, turns tighter than a car can make, wheels not at road speed.
        IEnumerator Course18Traffic(){
            trafficNone=false;Cars18.Every=true;ResetTraffic();      // the rare ones too, in equal numbers
            Place(new Vector2(-380,1420),0);town.Stream(player,true);
            yield return Settle(60);
            float dt=1/60f;Time.captureDeltaTime=dt;
            var seen=new Dictionary<int,Course18Seen>();
            int shapes=Cars18.Count,told=0;                    // the rally cars are never in traffic
            var samples=new int[shapes];var jumps=new int[shapes];var spins=new int[shapes];var rolls=new int[shapes];var crabs=new int[shapes];
            var jump=new float[shapes];var tight=new float[shapes];var jerk=new int[shapes];
            for(int i=0;i<shapes;i++)tight[i]=99;
            for(int f=0;f<1800;f++){
                yield return null;
                foreach(var c in traffic){
                    if(c.crash8!=0||(c.lane-player).sqrMagnitude>200*200)continue;
                    if(!seen.TryGetValue(c.uid,out var s))seen[c.uid]=s=new Course18Seen();
                    var ahead=c.Facing;var rear=c.lane-ahead*1.4f;      // the rear axle may not move sideways
                    if(s.frame==f-1&&f>0){
                        int k=c.type%shapes;samples[k]++;
                        var move=c.lane-s.at;float far=move.magnitude;
                        float extra=Mathf.Abs(far-Mathf.Abs(c.speed)*dt);
                        if(extra>.08f)jumps[k]++;jump[k]=Mathf.Max(jump[k],extra);
                        float turn=Mathf.Abs(Vector2.SignedAngle(s.forward,ahead))*Mathf.Deg2Rad;
                        if(far>.02f){
                            float radius=far/Mathf.Max(1e-5f,turn);
                            if(turn>.002f)tight[k]=Mathf.Min(tight[k],radius);
                            if(radius<3.5f)spins[k]++;
                            if((rear-s.rear).magnitude>.02f&&Mathf.Abs(Vector2.SignedAngle(ahead,rear-s.rear))>12)crabs[k]++;
                            if(Mathf.Abs(Mathf.Abs(c.traveled-s.travel)-far)>.03f)rolls[k]++;
                        }else if(turn>.01f)spins[k]++;
                        bool stop=Mathf.Abs(c.speed-s.speed)/dt>14,odd=far>.02f&&(far/Mathf.Max(1e-5f,turn)<3.5f||Mathf.Abs(Vector2.SignedAngle(ahead,rear-s.rear))>12);
                        if(stop)jerk[k]++;
                        if((stop||odd)&&f-s.told>60&&told++<30){
                            s.told=f;
                            Debug.Log($"COURSE18 traffic note: body {k} car {c.uid} at {c.lane.x:F1},{c.lane.y:F1} {(stop?"stop":"odd")} speed {s.speed:F2}->{c.speed:F2} moved {far:F3} radius {far/Mathf.Max(1e-5f,turn):F2} crab {Vector2.SignedAngle(ahead,move):F1} curving {c.curving} kind {c.turnKind} along {c.along:F2} of {c.arc[c.arc.Length-1]:F2} offset {c.offset:F2} shift {c.crash8Swerve:F2} want {c.crash8Want:F2} blend {c.crash8Blend} walkers {c.walk12Hit:F2} hold {c.holdFor:F2}");
                        }
                    }
                    s.at=c.lane;s.rear=rear;s.forward=ahead;s.travel=c.traveled;s.speed=c.speed;s.frame=f;
                }
            }
            Time.captureDeltaTime=0;Cars18.Every=false;
            for(int k=0;k<shapes;k++){
                if(Rally21.Is(k))continue;
                float all=Mathf.Max(1,samples[k]);
                Course18Want(jumps[k]/all<.0005f,"jumps");Course18Want(spins[k]/all<.002f,"turns on the spot");
                Course18Want(crabs[k]/all<.01f,"moves sideways");Course18Want(rolls[k]/all<.002f,"wheels not at road speed");Course18Want(jerk[k]/all<.002f,"stops dead");
                if(samples[k]<=300&&course18Bad.Length==0){
                    Debug.Log($"COURSE18 NOTE traffic body {k}: {samples[k]} frames, hardly seen");
                    continue;
                }
                Course18Verdict("traffic body "+k,$"{samples[k]} frames; jumps {jumps[k]}, largest {D(jump[k])} m; tightest turn {D(tight[k])} m, on the spot {spins[k]}; sideways {crabs[k]}; wheels off speed {rolls[k]}; stopped dead {jerk[k]}");
            }
        }
    }
    public sealed partial class Neighborhood
    {
        internal static int Shapes18=>Cars18.Loaded;
    }
}
#endif
