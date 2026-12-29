#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // -amherstTest -detail -driveProbe [-drivePart a,b]: the tyres and body, driven through the real
    // Motor() with key values, on a flat test pad above the town and then on the roads. PASS/FAIL lines.
    public sealed partial class Homecoming
    {
        int drive10Pass,drive10Fail;
        GameObject drive10Pad,drive10Kerb;
        Material drive10PadInk,drive10KerbInk;
        Vector2 drive10Base;Vector3 drive10Top;
        static string D(float v)=>v.ToString("0.###",CultureInfo.InvariantCulture);
        void Drive10Check(string name,bool ok,string what){
            if(ok)drive10Pass++;else drive10Fail++;
            Debug.Log($"DRIVEPROBE {(ok?"PASS":"FAIL")} {name}: {what}");
        }
        void Drive10Build(float tilt){
            if(drive10Pad==null){
                drive10Pad=GameObject.CreatePrimitive(PrimitiveType.Cube);drive10Pad.name="Drive10 pad";
                drive10PadInk=Valley.NewMaterial("Lit");
                drive10Pad.GetComponent<MeshRenderer>().sharedMaterial=drive10PadInk;
                drive10Pad.transform.localScale=new Vector3(400,1,3000);
            }
            drive10PadInk.SetColor("_BaseColor",drive10Forced==(int)Drive10Surface.Grass?new Color(.13f,.2f,.06f):new Color(.16f,.16f,.165f));
            drive10PadInk.SetFloat("_Smoothness",.15f);
            var turn=Quaternion.Euler(-tilt,0,0);
            drive10Pad.transform.SetPositionAndRotation(drive10Top+turn*new Vector3(0,-.5f,0),turn);
            Physics.SyncTransforms();
        }
        // Put the car on the pad, facing 'bearing' degrees from north, rolling at 'velocity'.
        IEnumerator Drive10Start(float velocity,float bearing=0,float tilt=0,float settle=1.2f){
            drive10OnPad=true;
            Drive10Build(tilt);
            Place(drive10Base,bearing*Mathf.Deg2Rad);
            speed=0;Engage();
            var turn=Quaternion.Euler(-tilt,0,0)*Quaternion.Euler(0,bearing,0);
            chassis.position=drive10Top+turn*new Vector3(0,.03f,0);chassis.rotation=turn;
            chassis.transform.SetPositionAndRotation(chassis.position,turn);
            chassis.linearVelocity=chassis.angularVelocity=Vector3.zero;
            Physics.SyncTransforms();
            for(int i=0;i<settle*100;i++){Motor(Step,0,0,false);if(i%2==1)yield return null;}
            if(velocity!=0){
                chassis.linearVelocity=chassis.rotation*Vector3.forward*velocity;
                speed=velocity;Drive10Rest();
            }
        }
        // Keep a long run on the pad.
        void Drive10Wrap(){
            var p=chassis.position;
            float z=p.z-drive10Top.z;
            if(Mathf.Abs(z)>900){p.z-=Mathf.Sign(z)*1500;chassis.position=p;chassis.transform.position=p;Physics.SyncTransforms();}
        }
        float Drive10Flat=>new Vector2(chassis.linearVelocity.x,chassis.linearVelocity.z).magnitude;
        float Drive10Roll=>Mathf.Asin(Mathf.Clamp((chassis.rotation*Vector3.right).y,-1,1))*Mathf.Rad2Deg;
        float Drive10Pitch=>Mathf.Asin(Mathf.Clamp((chassis.rotation*Vector3.forward).y,-1,1))*Mathf.Rad2Deg;
        float Drive10Yaw=>Crash8Yaw(chassis.rotation);
        bool Drive10Sane{get{var p=chassis.position;var v=chassis.linearVelocity;return !float.IsNaN(p.x+p.y+p.z+v.x+v.y+v.z);}}
        float Drive10Beta{get{
            var v=chassis.linearVelocity;var r=chassis.rotation;
            return new Vector2(v.x,v.z).magnitude<2?0:Mathf.Atan2(Vector3.Dot(v,r*Vector3.right),Mathf.Abs(Vector3.Dot(v,r*Vector3.forward)))*Mathf.Rad2Deg;
        }}
        bool Drive10Part(string name){
            var only=Crash8Argument("-drivePart");
            return string.IsNullOrEmpty(only)||Array.IndexOf(only.Split(','),name)>=0;
        }
        // Where a keyboard player would steer to reach 'aim' (map space).
        int Drive10Toward(Vector2 aim){
            Vector2 rear=player-Direction(heading)*1.38f,ray=aim-rear;
            float desired=Mathf.Atan2(2*2.75f*Mathf.Sin(Angle(heading,Heading(ray))),ray.magnitude)*Mathf.Rad2Deg;
            return desired>.5f&&steerDegrees<desired?1:desired<-.5f&&steerDegrees>desired?-1:0;
        }
        IEnumerator Drive10Picture(string name,Vector3 eye,Vector3 aim,float fov){
            HoldCamera(eye,aim,fov);
            yield return null;
            HoldCamera(eye,aim,fov);
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            File.WriteAllBytes(Path.Combine(TestFolder,name+".png"),image.EncodeToPNG());
            Destroy(image);
            ReleaseCamera();
            Debug.Log("DRIVEPROBE shot "+name);
        }

        IEnumerator Drive10Probe(){
            testing=true;page=0;crash8Scripted=true;mute=true;
            Directory.CreateDirectory(TestFolder);
            if(auditTarget==null){
                auditTarget=TestPicture(1920,1080);
                lens.targetTexture=auditTarget;
            }
            clearDay=true;weather=0;rain=0;LightingPreset();
            Valley.TrafficCap=0;crash8NoParked=true;Navigate(-1);
            yield return Settle(10);
            if(!ProbeRoad()){Drive10Check("setup",false,"no straight road");yield break;}
            Crash8Straight();
            drive10Base=Crash8At(20,0);
            drive10Top=new Vector3(drive10Base.x,data.Height(drive10Base)+120,-drive10Base.y);
            town.Stream(drive10Base,true);
            Debug.Log($"DRIVEPROBE tyres {(Drive10On?"drive10":"stock WheelCollider")}, pad at {drive10Top}");
            if(Drive10Part("line"))yield return Drive10Line();
            if(Drive10Part("turn"))yield return Drive10Turns();
            if(Drive10Part("still"))yield return Drive10Still();
            if(Drive10Part("fast"))yield return Drive10FastTurns();
            drive10Forced=-1;drive10OnPad=false;
            if(drive10Pad)Destroy(drive10Pad);
            Physics.SyncTransforms();
            // An empty street for the line-holding numbers; Valley.TrafficCap alone is written over every second.
            if(Drive10Part("route")){trafficNone=true;ResetTraffic();SolidClear();yield return Drive10Route("route lap",false);trafficNone=false;}
            // Then the same lap among traffic it does not look out for: it may be held up, never held for good.
            // "busy" drives it three times: what stands in the way differs from lap to lap.
            int busy18=Array.IndexOf((Crash8Argument("-drivePart")??"").Split(','),"busy")>=0?3:Drive10Part("route")?1:0;
            for(int lap=0;lap<busy18;lap++){ResetTraffic();yield return Drive10Route("route in traffic",true);}
            if(Drive10Part("shots"))yield return Drive10Shots();
            if(drive10Count>0){
                double ms=1000.0/System.Diagnostics.Stopwatch.Frequency;
                Drive10Check("step cost",drive10Ticks*ms/drive10Count<.15,
                    $"physics step average {D((float)(drive10Ticks*ms/drive10Count))} ms, worst {D((float)(drive10Worst*ms))} ms over {drive10Count}");
            }
            if(drive10LateCount>0){
                double ms=1000.0/System.Diagnostics.Stopwatch.Frequency;
                Drive10Check("frame cost",drive10LateTicks*ms/drive10LateCount<.15,
                    $"marks and smoke per frame average {D((float)(drive10LateTicks*ms/drive10LateCount))} ms, worst {D((float)(drive10LateWorst*ms))} ms, quads laid {drive10Laid}");
            }
            Debug.Log($"DRIVEPROBE done: {drive10Pass} pass, {drive10Fail} fail");
        }

        // Launch, top speed, stops.
        IEnumerator Drive10Line(){
            yield return Drive10Start(0);
            float t=0,to100=-1,to60=-1,top=0,spinMax=0,yawDrift=0,pitchUp=0;
            float yaw0=Drive10Yaw;
            while(t<32){
                Motor(Step,1,0,false);t+=Step;
                float v=Drive10Flat;top=Mathf.Max(top,v);
                if(to60<0&&v>=26.82f)to60=t;
                if(to100<0&&v>=27.78f)to100=t;
                if(t<4){spinMax=Mathf.Max(spinMax,drive10Wheels[2].slip.x);pitchUp=Mathf.Max(pitchUp,Drive10Pitch);}
                if(t<8)yawDrift=Mathf.Max(yawDrift,Mathf.Abs(Mathf.DeltaAngle(yaw0,Drive10Yaw)));
                Drive10Wrap();
                if(Mathf.RoundToInt(t*100)%2==0)yield return null;
            }
            Drive10Check("0-100",to100>3&&to100<9&&yawDrift<3,$"0-100 km/h {D(to100)} s, 0-60 mph {D(to60)} s, rear slip peak {D(spinMax)}, squat {D(pitchUp)} deg, heading drift {D(yawDrift)} deg");
            Drive10Check("top speed",top>36&&top<52,$"{D(top*3.6f)} km/h");
            foreach(var run in new[]{(name:"100-0 dry",wet:0f,surface:-1,from:27.78f,lo:37f,hi:46f),
                                     (name:"100-0 wet",wet:1f,surface:-1,from:27.78f,lo:52f,hi:72f),
                                     (name:"60-0 gravel",wet:0f,surface:(int)Drive10Surface.Gravel,from:16.67f,lo:18f,hi:32f),
                                     (name:"60-0 grass",wet:0f,surface:(int)Drive10Surface.Grass,from:16.67f,lo:19f,hi:36f)}){
                drive10Forced=run.surface;
                yield return Drive10Start(0);
                rain=run.wet;Valley.Wet=run.wet;
                for(int i=0;i<20;i++){Motor(Step,0,0,false);}
                chassis.linearVelocity=chassis.rotation*Vector3.forward*run.from;Drive10Rest();speed=run.from;
                var from=chassis.position;float time=0,dive=0,locked=0;yaw0=Drive10Yaw;
                while(time<9&&Drive10Flat>.3f){
                    rain=run.wet;
                    Motor(Step,-1,0,false);time+=Step;
                    dive=Mathf.Min(dive,Drive10Pitch);
                    for(int i=0;i<4;i++)if(Drive10Flat>4&&drive10Wheels[i].slip.x<-.6f)locked+=Step/4;
                    if(Mathf.RoundToInt(time*100)%2==0)yield return null;
                }
                float far=Vector3.Distance(from,chassis.position);
                Drive10Check(run.name,far>run.lo&&far<run.hi&&Mathf.Abs(Mathf.DeltaAngle(yaw0,Drive10Yaw))<6,
                    $"{D(far)} m in {D(time)} s (want {D(run.lo)}..{D(run.hi)}), mean {D(run.from*run.from/(2*far))} m/s2, dive {D(-dive)} deg, locked wheel-time {D(locked)} s, yaw {D(Mathf.DeltaAngle(yaw0,Drive10Yaw))} deg");
                rain=0;Valley.Wet=0;drive10Forced=-1;
            }
        }

        // Skidpad, lane change, handbrake turn, power slide.
        // Full steering at speed: how fast the car comes round, whether it stays on its wheels and runs straight again.
        IEnumerator Drive10FastTurns(){
            for(int car=-2;car<Neighborhood.Shapes18;car++){
                Course18Take(car);
                foreach(float v in new[]{15f,22f,30f,36f}){
                    yield return Drive10Start(v);
                    float yaw=0,slide=0,roll=0,low=0;int n=0;
                    for(int i=0;i<330;i++){
                        Motor(Step,Drive10Flat<v?1:0,i<200?1:0,false);
                        slide=Mathf.Max(slide,Mathf.Abs(Drive10Beta));roll=Mathf.Max(roll,Mathf.Abs(Drive10Roll));
                        if(i>=80&&i<200){yaw+=Mathf.Abs(chassis.angularVelocity.y);low+=Drive10Flat;n++;}
                        if(i%4==3)yield return null;
                    }
                    float rate=yaw/n,mean=low/n,left=Mathf.Abs(chassis.angularVelocity.y)*Mathf.Rad2Deg;
                    Drive10Check($"fast turn {tune18.Name} {D(v*3.6f)} km/h",slide<20&&roll<12&&left<6,
                        $"{D(rate*Mathf.Rad2Deg)} deg/s at {D(mean*3.6f)} km/h, {D(rate*mean/9.81f)} g, slide {D(slide)} deg, roll {D(roll)} deg, after letting go {D(left)} deg/s");
                }
            }
            Course18Take(-2);
        }
        IEnumerator Drive10Turns(){
            // Skidpad: hold a 30 m circle, faster until it will not.
            yield return Drive10Start(10);
            var centre=player+new Vector2(30,0);
            float best=0,bestV=0,sum=0,roll=0,rollAt=0,target=10,t=0,off=0;int n=0;
            while(t<40){
                var rel=player-centre;float at=Mathf.Atan2(rel.y,rel.x);
                float lead=(Mathf.Clamp(Drive10Flat*.45f,4,9))/30;
                // Right-hand circle: the point ahead turns clockwise in map space (y south).
                float over=rel.magnitude-30;
                var aim=centre+new Vector2(Mathf.Cos(at+lead),Mathf.Sin(at+lead))*(30-Mathf.Clamp(over*1.2f,-4,4));
                int turn=Drive10Toward(aim);
                int gas=Drive10Flat<target-.2f?1:Drive10Flat>target+.6f?-1:0;
                Motor(Step,gas,turn,false);t+=Step;
                off=Mathf.Abs(over);
                float lat=Mathf.Abs(chassis.angularVelocity.y)*Drive10Flat;
                if(t>4&&off<2.2f){sum+=lat;n++;roll+=Mathf.Abs(Drive10Roll);}
                if(n>=100){if(sum/n>best){best=sum/n;bestV=Drive10Flat;rollAt=roll/n;}sum=roll=0;n=0;}
                if(t>3)target+=Step*.35f;
                if(off>5&&t>6)break;
                if(Mathf.RoundToInt(t*100)%2==0)yield return null;
            }
            Drive10Check("skidpad",best>8.6f&&best<11.8f,$"held {D(best/9.81f)} g at {D(bestV*3.6f)} km/h on a 30 m circle, body roll {D(rollAt)} deg (plus visual sway), left the circle at {D(Drive10Flat*3.6f)} km/h after {D(t)} s");
            // Lane change at 60 km/h: 3.5 m across in 22 m, hold, and back.
            yield return Drive10Start(16.7f);
            var start=player;float yaw0=Drive10Yaw,beta=0,err=0,far=0;t=0;
            float Lane(float along)=>3.5f*(Mathf.SmoothStep(0,1,(along-20)/24)-Mathf.SmoothStep(0,1,(along-64)/24));
            while(far<150&&t<14){
                far=start.y-player.y;                        // north is -y
                float side=player.x-start.x;
                var aim=new Vector2(start.x+Lane(far+9),start.y-(far+9));
                int turn=Drive10Toward(aim);
                Motor(Step,Drive10Flat<16.7f?1:0,turn,false);t+=Step;
                beta=Mathf.Max(beta,Mathf.Abs(Drive10Beta));err=Mathf.Max(err,Mathf.Abs(side-Lane(far)));
                if(Mathf.RoundToInt(t*100)%2==0)yield return null;
            }
            float end=Mathf.Abs(player.x-start.x),ang=Mathf.Abs(Mathf.DeltaAngle(yaw0,Drive10Yaw));
            Drive10Check("lane change",far>=150&&beta<9&&err<1.3f&&end<.6f&&ang<5,$"60 km/h: worst off the line {D(err)} m, slip angle peak {D(beta)} deg, ends {D(end)} m and {D(ang)} deg off");
            // Handbrake turn at 45 km/h: turn and pull, release at about 100 degrees, carry on.
            foreach(var run in new[]{(name:"handbrake turn right",way:1,speed:12.5f),(name:"handbrake turn left",way:-1,speed:12.5f),(name:"handbrake turn 60",way:1,speed:16.7f)}){
                yield return Drive10Start(run.speed);
                float last=Drive10Yaw,turned=0,peak=0;t=0;float pulled=0,lockedTime=0;bool held=true;
                while(t<5.5f){
                    if(held&&(Mathf.Abs(turned)>=80||t>1.6f)){held=false;pulled=t;}
                    Motor(Step,held?0:t>pulled+.8f?.6f:0,held?run.way:0,held&&t>.08f);t+=Step;
                    float now=Drive10Yaw;turned+=Mathf.DeltaAngle(last,now);last=now;
                    peak=Mathf.Max(peak,Mathf.Abs(Drive10Beta));
                    if(held&&Mathf.Abs(drive10Wheels[2].omega)<2&&Drive10Flat>3)lockedTime+=Step;
                    if(Mathf.RoundToInt(t*100)%2==0)yield return null;
                }
                float left=Mathf.Abs(Drive10Beta),spin=Mathf.Abs(chassis.angularVelocity.y);
                Drive10Check(run.name,turned*run.way>85&&turned*run.way<190&&left<8&&spin<.25f&&peak>18,
                    $"{D(run.speed*3.6f)} km/h: turned {D(turned)} deg, released at {D(pulled)} s, slip peak {D(peak)} deg, rears locked {D(lockedTime)} s; 4 s later slip {D(left)} deg, yaw rate {D(spin)} rad/s, {D(Drive10Flat*3.6f)} km/h");
            }
            // Power on in a turn from 30 km/h, then let the wheel go and catch it.
            yield return Drive10Start(8.5f);
            float slid=0,rear=0;t=0;
            while(t<2.4f){
                Motor(Step,1,1,false);t+=Step;
                slid=Mathf.Max(slid,Mathf.Abs(Drive10Beta));rear=Mathf.Max(rear,drive10Wheels[2].slideSpeed);
                if(Mathf.RoundToInt(t*100)%2==0)yield return null;
            }
            float t2=0,settle=-1;
            while(t2<3){
                Motor(Step,.3f,0,false);t2+=Step;
                if(settle<0&&Mathf.Abs(Drive10Beta)<4&&Mathf.Abs(chassis.angularVelocity.y)<.2f)settle=t2;
                if(Mathf.RoundToInt(t2*100)%2==0)yield return null;
            }
            Drive10Check("power slide",slid>7&&slid<60&&settle>=0&&settle<2,$"slip angle peak {D(slid)} deg, rear tyre sliding up to {D(rear)} m/s, straight again {D(settle)} s after letting go");
            // Lifting in a fast bend tucks the nose in (trail-off).
            yield return Drive10Start(19);
            t=0;float rate=0;
            while(t<1.4f){Motor(Step,.5f,1,false);t+=Step;if(Mathf.RoundToInt(t*100)%2==0)yield return null;}
            rate=chassis.angularVelocity.y/Mathf.Max(5,Drive10Flat);
            float after=rate;t2=0;float b=0;
            while(t2<.7f){Motor(Step,-1,1,false);t2+=Step;after=Mathf.Max(after,chassis.angularVelocity.y/Mathf.Max(5,Drive10Flat));b=Mathf.Max(b,Mathf.Abs(Drive10Beta));if(Mathf.RoundToInt(t2*100)%2==0)yield return null;}
            Drive10Check("trail braking",after>rate*1.02f&&b<30,$"path curvature {D(rate)} 1/m on power, {D(after)} 1/m braking into the bend, slip peak {D(b)} deg");
        }

        // -steer30Probe: how every car turns, the same table as the simulation _builds/next30/steersim makes from these source files.
        // Driven with keys on the pad: the fastest steady circle of 40 m, a full key at 50, 80 and 110 km/h, a town corner at 40 km/h,
        // and lifting, braking or full gas in a bend at 70 km/h with the key still held.
        IEnumerator Steer30Probe(){
            testing=true;page=0;crash8Scripted=true;mute=true;
            Directory.CreateDirectory(TestFolder);
            clearDay=true;weather=0;rain=0;Valley.Wet=0;LightingPreset();
            Valley.TrafficCap=0;crash8NoParked=true;Navigate(-1);
            yield return Settle(10);
            if(!ProbeRoad()){Debug.Log("STEER30 FAIL setup: no straight road");yield break;}
            Crash8Straight();
            drive10Base=Crash8At(20,0);
            drive10Top=new Vector3(drive10Base.x,data.Height(drive10Base)+120,-drive10Base.y);
            town.Stream(drive10Base,true);
            Debug.Log("STEER30 | car | circle 40 m | 50 km/h full key | 80 | 110 | town corner 40 km/h: ahead x across | slide after lift, brake, gas at 70 (left 2 s later) |");
            int bad=0;
            for(int car=(int)Woods30Number("-steerFrom",-2);car<Neighborhood.Shapes18;car++){   // -steerFrom 13: the rally cars alone, within the time limit
                Course18Take(car);
                var wrong=new System.Text.StringBuilder();var line=new System.Text.StringBuilder();
                // The circle: 0.15 m/s2 faster until the car is 1.5 m outside for good.
                yield return Steer30Start(9);
                var centre=chassis.position+new Vector3(40,0,0);float target=9,best=0,pull=0;int outside=0;
                for(int i=0;i<16000&&outside<=60&&Mathf.Abs(Drive10Beta)<35;i++){
                    var rel=chassis.position-centre;float r=new Vector2(rel.x,rel.z).magnitude,over=r-40;
                    float at=Mathf.Atan2(rel.z,rel.x)-Mathf.Clamp(Drive10Flat*.45f,4,12)/40,reach=40-Mathf.Clamp(over,-3,3);
                    var aim=centre+new Vector3(Mathf.Cos(at),0,Mathf.Sin(at))*reach-chassis.position;
                    float want=Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg,off=Mathf.DeltaAngle(Drive10Yaw+Drive10Beta,want);
                    float need=wheelbase/40*Mathf.Rad2Deg+off*1.2f;
                    Motor(Step,Drive10Flat<target-.1f?1:0,need>steerDegrees+.4f?1:need<steerDegrees-.4f?-1:0,false);
                    if(i>400){
                        target+=.0015f;
                        if(over<1.5f&&over>-3){outside=0;best=Mathf.Max(best,Drive10Flat);pull=Mathf.Lerp(pull,Steer30Pull,.01f);}else outside++;
                    }
                    if(i%12==11)yield return null;
                }
                line.Append($"{tune18.Name} | {best*3.6f:F0} km/h {pull:F2} g");
                foreach(float kmh in new[]{50f,80f,110f}){
                    float v=kmh/3.6f,slide=0,rate=0,side=0;var turning=new float[300];
                    yield return Steer30Start(v);
                    for(int i=0;i<300;i++){
                        Motor(Step,Mathf.Clamp01((v-Drive10Flat)*1.5f),1,false);
                        turning[i]=Mathf.Abs(chassis.angularVelocity.y);slide=Mathf.Max(slide,Mathf.Abs(Drive10Beta));
                        if(i>=200){rate+=turning[i]*.01f;side+=Steer30Pull*.01f;}
                        if(i%12==11)yield return null;
                    }
                    int soon=0;while(soon<299&&turning[soon]<.9f*rate)soon++;
                    // What the front tyres could hold, as a share: a car that runs wide with grip to spare is the fault this looks for.
                    float share=side/(tune18.GripY[0]*(tune18.Rally?.89f:Drive10Pressed(v)));
                    line.Append($" | {rate*Mathf.Rad2Deg:F0} deg/s {side:F2} g {(soon+1)*.01f:F2} s, slide {slide:F0}, {share*100:F0} % of the grip");
                    if(share<.68f)wrong.Append($" runs wide at {kmh}");
                    if(slide>13)wrong.Append($" slides at {kmh}");
                    if(soon>60)wrong.Append($" slow to turn at {kmh}");
                }
                yield return Steer30Start(40/3.6f);
                var from=chassis.position;float last=Drive10Yaw,round=0,took=0;
                while(took<6&&round<90){
                    Motor(Step,Mathf.Clamp01((40/3.6f-Drive10Flat)*1.5f),1,false);took+=Step;
                    float now=Drive10Yaw;round+=Mathf.DeltaAngle(last,now);last=now;
                    if(Mathf.RoundToInt(took*100)%12==0)yield return null;
                }
                var went=chassis.position-from;
                line.Append($" | {went.z:F1} x {went.x:F1} m, {took:F2} s |");
                foreach(float gas in new[]{0f,-1f,1f}){
                    yield return Steer30Start(70/3.6f);
                    float slide=0;
                    for(int i=0;i<500;i++){
                        float pedal=i<150?Mathf.Clamp01((70/3.6f-Drive10Flat)*1.5f):i<300?gas:0;
                        ProbeKeys(pedal<0?-1:0,0);             // the rally cars' brake asks for the key itself
                        Motor(Step,pedal,i<300?1:0,false);
                        if(i>=150)slide=Mathf.Max(slide,Mathf.Abs(Drive10Beta));
                        if(i%12==11)yield return null;
                    }
                    castHeld.Clear();
                    float left=Mathf.Abs(Drive10Beta);
                    line.Append($" {slide:F0} ({left:F0})");
                    if(left>8||slide>(tune18.Rally?gas>0?45:25:gas>0?22:15))wrong.Append(gas==0?" spins on lifting":gas<0?" spins on braking":" spins on the gas");
                }
                if(wrong.Length>0)bad++;
                Debug.Log($"STEER30 {(wrong.Length==0?"PASS":"FAIL")} | {line} |{wrong}");
            }
            Course18Take(-2);
            drive10OnPad=false;if(drive10Pad)Destroy(drive10Pad);
            Debug.Log($"STEER30 done: {bad} of {Neighborhood.Shapes18+2} cars wrong");
        }
        float Steer30Pull=>Mathf.Abs(chassis.angularVelocity.y)*Drive10Flat/9.81f;
        IEnumerator Steer30Start(float v){
            yield return Drive10Start(v);
            var top=Gears.top;gear=1;while(gear<top.Length&&v>top[gear-1]*.8f)gear++;
        }

        // Rest on the flat and on slopes; a kerb.
        IEnumerator Drive10Still(){
            foreach(var run in new[]{(name:"rest flat",tilt:0f,bearing:0f,hand:false),(name:"hold 12 deg nose up",tilt:12f,bearing:0f,hand:false),
                                     (name:"hold 12 deg nose down",tilt:12f,bearing:180f,hand:false),(name:"hold 8 deg across",tilt:8f,bearing:90f,hand:false),
                                     (name:"handbrake 15 deg",tilt:15f,bearing:0f,hand:true)}){
                yield return Drive10Start(0,run.bearing,run.tilt,.3f);
                for(int i=0;i<300;i++){motoring=true;Motor(Step,0,0,run.hand);if(i%2==1)yield return null;}
                var from=chassis.position;float peak=0;
                for(int i=0;i<700;i++){Motor(Step,0,0,run.hand);peak=Mathf.Max(peak,chassis.linearVelocity.magnitude);if(i%2==1)yield return null;}
                float creep=Vector3.Distance(from,chassis.position)/7;
                Drive10Check(run.name,creep<.001f&&peak<.02f&&Drive10Sane,$"creep {D(creep*1000)} mm/s over 7 s, fastest moment {D(peak*1000)} mm/s");
            }
            foreach(float height in new[]{.12f,.18f}){
                yield return Drive10Start(0);
                if(drive10KerbInk==null){drive10KerbInk=Valley.NewMaterial("Lit");drive10KerbInk.SetColor("_BaseColor",new Color(.45f,.45f,.43f));}
                drive10Kerb=GameObject.CreatePrimitive(PrimitiveType.Cube);
                drive10Kerb.GetComponent<MeshRenderer>().sharedMaterial=drive10KerbInk;
                drive10Kerb.transform.localScale=new Vector3(12,height,8);
                drive10Kerb.transform.position=chassis.position+new Vector3(0,height*.5f-.03f,12);
                Physics.SyncTransforms();
                float upMin=1,t=0,most=0;var from=chassis.position;
                while(t<6&&chassis.position.z-from.z<24){
                    Motor(Step,Drive10Flat<5?1:0,0,false);t+=Step;
                    upMin=Mathf.Min(upMin,(chassis.rotation*Vector3.up).y);most=Mathf.Max(most,chassis.linearVelocity.y);
                    if(Mathf.RoundToInt(t*100)%2==0)yield return null;
                }
                float gone=chassis.position.z-from.z;
                Destroy(drive10Kerb);
                Drive10Check("kerb "+Mathf.RoundToInt(height*100)+" cm",gone>=24&&upMin>.97f&&most<1.5f&&Drive10Sane,
                    $"went {D(gone)} m in {D(t)} s, worst tilt {D(Mathf.Acos(upMin)*Mathf.Rad2Deg)} deg, fastest upward {D(most)} m/s, end {D(Drive10Flat)} m/s");
                yield return null;
            }
        }

        // A lap of town streets in the right-hand lane.
        // The test driver's eyes for fixed things. An arc of the rear axle is free when nothing fixed comes under the car.
        readonly Solid8Shape[] way18Near=new Solid8Shape[96];int way18Count;
        float way18Until,way18Steer;bool way18Back;
        bool Way18Hits(Vector2 rear,float h){
            var d=Direction(h);
            for(int i=0;i<way18Count;i++){
                var s=way18Near[i];
                if(s.dead||s.strength>0||s.y1-s.y0<.25f)continue;
                for(int k=0;k<4;k++){
                    var p=rear+d*(k*1.15f-.3f)-s.c;float gap;
                    if(s.circle)gap=p.magnitude-s.r;
                    else gap=new Vector2(Mathf.Max(0,Mathf.Abs(Vector2.Dot(p,s.axis))-s.hx),Mathf.Max(0,Mathf.Abs(p.x*s.axis.y-p.y*s.axis.x)-s.hz)).magnitude;
                    if(gap<1.05f)return true;
                }
            }
            return false;
        }
        void Way18Fetch(){way18Count=solid8==null?0:solid8.Query(player,12,way18Near);}
        // How far along an arc the car gets; where it ends.
        float Way18Arc(float steer,float length,bool back,out Vector2 end,out float h){
            end=player-Direction(heading)*1.38f;h=heading;
            const float step=.3f;float went=0;bool began=Way18Hits(end,h);
            for(;went<length;went+=step){
                float ds=back?-step:step;h+=ds*Mathf.Tan(steer)/2.75f;end+=Direction(h)*ds;
                bool hit=Way18Hits(end,h);
                if(!hit)began=false;                // it may move out of a touch it starts in
                else if(!began||went>1)break;
            }
            return went;
        }
        bool Way18Free(Vector2 aim){
            Way18Fetch();
            var from=player-Direction(heading)*1.38f;var to=aim-from;float far=Mathf.Min(8,to.magnitude),h=Heading(to);
            for(float d=1;d<far;d+=.6f)if(Way18Hits(from+to.normalized*d,Mathf.LerpAngle(heading*Mathf.Rad2Deg,h*Mathf.Rad2Deg,d/far)*Mathf.Deg2Rad))return false;
            return true;
        }
        void Way18Look(Vector2 aim,Vector2 along,bool nosed,bool fed18){      // fed up with pushing: back off
            Way18Fetch();
            float best=float.MaxValue;
            for(int back=0;back<2;back++)for(int k=-3;k<=3;k++){
                float steer=k*.17f,length=back==1?4:6,went=Way18Arc(steer,length,back==1,out var end,out float h);
                float cost=(length-went)*2.5f+(back==1?3.5f:0)+(went<1.2f?40:0)+(nosed&&back==0?fed18?90:8:0);
                var ray=aim-end;
                cost+=ray.magnitude*.6f+Mathf.Abs(Angle(h,Heading(ray)))*2.2f+Mathf.Abs(Angle(h,Heading(along)))*.8f;
                if(cost>=best)continue;
                best=cost;way18Steer=steer;way18Back=back==1;way18Until=back==1?2.6f:.5f;
            }
        }
        IEnumerator Drive10Route(string title,bool busy){
            Vector2[] corners={new Vector2(-380,1420),new Vector2(-250,1900),new Vector2(-560,1800),new Vector2(-380,1420)};
            var line=new List<Vector2>();
            for(int c=0;c+1<corners.Length;c++){
                var leg=RouteBetween(corners[c],corners[c+1]);
                if(leg==null||leg.Count<2)continue;
                foreach(var p in leg)if(line.Count==0||(p-line[line.Count-1]).sqrMagnitude>.25f)line.Add(p);
            }
            // Even 2 m spacing, then 1.7 m to the right of the centre line, corners rounded.
            var even=new List<Vector2>();float carry=0;
            for(int i=1;i<line.Count;i++){
                float len=Vector2.Distance(line[i-1],line[i]);
                for(;carry<len;carry+=2)even.Add(Vector2.Lerp(line[i-1],line[i],carry/len));
                carry-=len;
            }
            var lane=new Vector2[even.Count];
            for(int i=0;i<lane.Length;i++){
                var d=(even[Mathf.Min(lane.Length-1,i+2)]-even[Mathf.Max(0,i-2)]).normalized;
                lane[i]=even[i]+new Vector2(-d.y,d.x)*1.7f;
            }
            for(int pass=0;pass<6;pass++)for(int i=1;i+1<lane.Length;i++)lane[i]=(lane[i-1]+lane[i]*2+lane[i+1])*.25f;
            // Doubling back (a turn-around in the router's path) is not a lap: stop there.
            int use=lane.Length;
            for(int i=6;i+6<lane.Length;i++)if(Vector2.Dot((lane[i]-lane[i-5]).normalized,(lane[i+5]-lane[i]).normalized)<-.5f){use=i;break;}
            if(use<60){Drive10Check(title,false,$"route only {use*2} m");yield break;}
            drive10OnPad=false;
            Place(lane[0],Heading(lane[4]-lane[0]));town.Stream(lane[0],true);
            yield return Settle(20);
            speed=0;Engage();SolidWorldLive=true;
            if(busy)foreach(var spot in new[]{new Vector2(-407.34f,1647.12f),new Vector2(-337.62f,1742.21f)})Debug.Log($"DRIVEPROBE stands near {spot}: {Near18(spot,5.5f)}");
            int at=0;float t=0,worst=0,sum=0,top=0,lat=0;int count=0,hits=crash8Impacts,rules=crash8RuleHits;int seen=hits,backed=0;bool lost=false;float stuck=0,heldFor=0,heldMost=0,backedLeast=99;int furthest=0,reversed=0;bool planning=false;way18Until=0;Vector2 from18=default;Vector2 worstAt=default;
            while(at<use-4&&t<420){
                float near=float.MaxValue;
                for(int i=at;i<Mathf.Min(use,at+15);i++){float g=(lane[i]-player).sqrMagnitude;if(g<near){near=g;at=i;}}
                heldFor=at>furthest?0:heldFor+Step;furthest=Mathf.Max(furthest,at);heldMost=Mathf.Max(heldMost,heldFor);
                if(heldFor>45){Debug.Log($"DRIVEPROBE route wedged at {player}: {Held18()}");break;}
                var a=lane[Mathf.Max(0,at-1)];var b=lane[Mathf.Min(use-1,at+1)];
                var ab=b-a;float cross=Mathf.Abs((player.x-a.x)*ab.y-(player.y-a.y)*ab.x)/Mathf.Max(.01f,ab.magnitude);
                if(cross>worst){worst=cross;worstAt=player;}
                sum+=cross;count++;
                float limit=13.4f;
                for(int k=at+2;k<Mathf.Min(use-6,at+30);k+=2){
                    float bend=Mathf.Abs(Angle(Heading(lane[k]-lane[Mathf.Max(0,k-4)]),Heading(lane[k+4]-lane[k])));
                    float radius=8/Mathf.Max(.01f,bend);
                    limit=Mathf.Min(limit,Mathf.Sqrt(2.6f*radius+2*3f*Mathf.Max(0,(k-at)*2-5)));
                }
                limit=Mathf.Max(4,limit);
                int reach=at+Mathf.Clamp(Mathf.RoundToInt((3+Drive10Flat*.45f)/2),2,6);
                int turn=Drive10Toward(lane[Mathf.Min(use-1,reach)]);
                float v=Drive10Flat;
                motoring=true;
                // This is about driving: no arrest and no clinic on the way.
                street13Health=Street13MaxHealth;if(street13Stars>0)StreetSetStars(0);
                // Off the lane, or something fixed between here and the lane: look for a free way back, forwards or backwards.
                stuck=v<.4f?stuck+Step:0;
                if(!planning&&(stuck>2.5f||cross>.8f&&!Way18Free(lane[Mathf.Min(use-1,reach)])))planning=true;
                else if(planning&&cross<.6f&&stuck<.1f&&Way18Free(lane[Mathf.Min(use-1,reach)])){planning=false;way18Until=0;}
                if(planning){
                    way18Until-=Step;
                    if(way18Until<=0||stuck>1.2f&&Vector2.Distance(player,from18)<.3f){
                        bool nosed=stuck>1.2f;
                        if(nosed){backed++;if(backed<=12)Debug.Log($"DRIVEPROBE route held {backed} at {player} after {D(t)} s by {Held18()}");}
                        Way18Look(lane[Mathf.Min(use-1,at+4)],lane[Mathf.Min(use-1,at+7)]-lane[Mathf.Min(use-1,at+3)],nosed,heldFor>7);
                        from18=player;if(nosed)stuck=0;            // short plans must not hide that it stands still
                        if(way18Back)reversed++;
                    }
                    float want=way18Steer*Mathf.Rad2Deg;
                    int wheel=want>steerDegrees+1.5f?1:want<steerDegrees-1.5f?-1:0;
                    if(way18Back){
                        Motor(Step,v>2.2f&&Vector2.Dot(SolidMap(chassis.linearVelocity),Direction(heading))<0?0:-1,wheel,false);
                        if(way18Until-Step<=0)backedLeast=Mathf.Min(backedLeast,Vector2.Distance(player,from18));
                    }else Motor(Step,v<3?.6f:v>4?-1:0,wheel,false);
                }else Motor(Step,v<limit-.3f?1:v>limit+1?-1:0,turn,false);
                t+=Step;
                if(!motoring){lost=true;break;}
                if(crash8Impacts!=seen&&seen-hits<14){seen=crash8Impacts;
                    UnityEngine.Debug.Log($"DRIVEPROBE route hit at {player} point {crash8Point} with {(crash8Other!=null?crash8Other.name+" "+crash8Other.bounds.size:"?")}, {Held18()}, speed {D(v)}, off line {D(cross)} m, limit {D(limit)}, path point {at} at {lane[at]}");}
                top=Mathf.Max(top,v);lat=Mathf.Max(lat,Mathf.Abs(chassis.angularVelocity.y)*v);
                if(!Drive10Sane){lost=true;break;}
                if(Mathf.RoundToInt(t*100)%2==0)yield return null;
            }
            Drive10Check(title,!lost&&at>=use-4&&(busy?heldMost<20:worst<2.6f&&sum/Mathf.Max(1,count)<.6f),
                $"{(use-1)*2} m of streets in {D(t)} s, reached point {at}/{use}, off the lane line mean {D(sum/Mathf.Max(1,count))} m worst {D(worst)} m at {worstAt}, top {D(top*3.6f)} km/h, cornering {D(lat/9.81f)} g, hits {crash8Impacts-hits}, nosed into something {backed} times, reversed {reversed} times{(reversed>0?$" (each at least {D(backedLeast)} m)":"")}, longest without getting on {D(heldMost)} s, pushed {shove18Count} cars, map pushes {crash8RuleHits-rules}");
        }

        // Pictures: body roll, braking dive, marks and smoke after a handbrake turn, tracks on grass.
        IEnumerator Drive10Shots(){
            drive10OnPad=false;
            var forward=new Vector3(crash8Along.x,0,-crash8Along.y).normalized;var side=Vector3.Cross(Vector3.up,forward);
            foreach(var shot in new[]{"road"}){
                Crash8Start(30,0,0,13);town.Stream(player,true);
                yield return Settle(10);
                Crash8Start(30,0,0,13);
                for(int i=0;i<45;i++){Motor(Step,.6f,1,false);if(i%2==1)yield return null;}
                yield return Drive10Picture("roll-right-turn",chassis.position+chassis.rotation*new Vector3(0,1.1f,8),chassis.position+Vector3.up*.6f,40);
                Crash8Start(30,1,0,27);
                for(int i=0;i<60;i++){Motor(Step,-1,0,false);if(i%2==1)yield return null;}
                yield return Drive10Picture("brake-dive",chassis.position+chassis.rotation*new Vector3(8,1.1f,0),chassis.position+Vector3.up*.6f,42);
                Crash8Start(30,1,0,15);
                for(int i=0;i<95;i++){Motor(Step,0,1,i>8);if(i%2==1)yield return null;}
                yield return Drive10Picture("handbrake-smoke",chassis.position+chassis.rotation*new Vector3(-6,2.4f,-7),chassis.position+Vector3.up*.3f,55);
                for(int i=0;i<150;i++){Motor(Step,i<60?0:1,0,false);if(i%2==1)yield return null;}
                var mid=Crash8World(46,0,0);
                yield return Drive10Picture("skid-marks",mid-forward*20+Vector3.up*7,mid+Vector3.up*0,50);
                yield return Drive10Picture("skid-marks-top",mid+Vector3.up*26-forward*4,mid,55);
                Crash8Start(60,1,0,0);
                for(int i=0;i<130;i++){Motor(Step,1,1,false);if(i%2==1)yield return null;}
                yield return Drive10Picture("power-slide",chassis.position+chassis.rotation*new Vector3(5,2,-7),chassis.position+Vector3.up*.3f,55);
            }
            drive10Forced=(int)Drive10Surface.Grass;
            yield return Drive10Start(14);
            for(int i=0;i<250;i++){Motor(Step,i<120?0:1,i<170?1:0,i>10&&i<90);if(i%2==1)yield return null;}
            yield return Drive10Picture("grass-tracks",chassis.position+chassis.rotation*new Vector3(3,7,-13),chassis.position-chassis.rotation*Vector3.forward*5,55);
            drive10Forced=-1;drive10OnPad=false;
            if(drive10Pad)Destroy(drive10Pad);
        }
    }
}
#endif
