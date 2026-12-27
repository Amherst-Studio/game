using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // -crashProbe: scripted crashes on a long straight road, driven through the
    // real Motor() at 10 ms steps, with numbers and PASS or FAIL lines.
    public sealed partial class Homecoming
    {
        sealed class Crash8Run {
            public string name;
            public float entry,penetration,rebound,yaw,tumble,gain,final,drivable,depth,otherMove,otherYaw,otherPeak,upMin=1;
            public int impacts;public bool nan,recovered,passed=true;
            public readonly List<string> failed=new List<string>();
        }
        readonly List<GameObject> crash8Props=new List<GameObject>();
        readonly List<Collider> crash8Walls=new List<Collider>();
        int crash8Passes,crash8Fails;

        static string Crash8F(float v)=>v.ToString("0.###",CultureInfo.InvariantCulture);
        GameObject Crash8Box(Vector3 centre,Quaternion turn,Vector3 size,bool wall=true){
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name="Crash8 test block";
            go.transform.SetPositionAndRotation(centre,turn);
            go.transform.localScale=size;
            go.GetComponent<MeshRenderer>().sharedMaterial=crash8Probing;
            crash8Props.Add(go);
            if(wall)crash8Walls.Add(go.GetComponent<Collider>());
            return go;
        }
        Material crash8Probing;
        // One step of driving. The bill for the hits is not part of these checks: at zero the player is taken to
        // the clinic, on foot, in the middle of a test. It comes once a frame, after the steps (Street13Damage).
        void Crash8Motor(float gas,float turn,bool hand){street13Health=1e6f;Motor(Step,gas,turn,hand);}
        void Crash8Clear(){
            foreach(var go in crash8Props)if(go)DestroyImmediate(go);
            crash8Props.Clear();crash8Walls.Clear();
        }
        // The road frame: along, across (right positive).
        Vector2 crash8Origin,crash8Along,crash8Side;
        Vector2 Crash8At(float along,float side)=>crash8Origin+crash8Along*along+crash8Side*side;
        Vector3 Crash8World(float along,float side,float lift){
            var p=Crash8At(along,side);
            return new Vector3(p.x,data.Height(p)+lift,-p.y);
        }
        Quaternion Crash8Turn(float yaw)=>Quaternion.Euler(0,Mathf.Atan2(crash8Along.x,-crash8Along.y)*Mathf.Rad2Deg+yaw,0);
        // A wall whose near face crosses the road 'along', turned by 'angle' about the vertical.
        void Crash8Wall(float along,float side,float length,float angle){
            var turn=Crash8Turn(angle);
            Crash8Box(Crash8World(along,side,1.2f)+turn*Vector3.forward*.6f,turn,new Vector3(length,2.6f,1.2f));
        }
        void Crash8Start(float along,float side,float yaw,float velocity){
            var map=Crash8At(along,side);
            float bearing=Mathf.Atan2(crash8Along.x,-crash8Along.y)+yaw*Mathf.Deg2Rad;
            Place(map,bearing);
            town.Stream(map,true);
            Crash8CarsClear();
            speed=velocity;Engage();
            for(int i=0;i<4;i++){tires[i].motorTorque=0;tires[i].brakeTorque=0;tires[i].rotationSpeed=velocity/tires[i].radius*Mathf.Rad2Deg;}
            crash8Impacts=0;crash8Scrapes=0;crash8RuleHits=0;crash8PeakDv=0;crash8LastDv=0;
            foreach(var body in crash8Bodies)if(body!=null)body.deepest=0;
        }
        float crash8Bend;
        Vector2 crash8Home;
        // Move the car without Place(), which would deal the traffic afresh.
        void Crash8Teleport(Vector2 map,float bearing,float velocity){
            ParkPhysics();
            player=map;heading=bearing;speed=velocity;
            town.Stream(map,true);
            Engage();
            crash8Safe=chassis.position;
        }
        // The straightest 90 m of the long probe road.
        void Crash8Straight(){
            float total=probeArc[probeArc.Length-1],best=float.MaxValue;
            for(float s=20;s<total-140;s+=10){
                Vector2 a=ProbeAt(s),b=ProbeAt(s+90);
                var d=(b-a).normalized;float worst=0;
                for(float q=10;q<90;q+=10){var r=ProbeAt(s+q)-a;worst=Mathf.Max(worst,Mathf.Abs(r.x*d.y-r.y*d.x));}
                worst+=Mathf.Abs(data.Height(a)-data.Height(b))*.2f;
                if(worst<best){best=worst;crash8Origin=a;crash8Along=d;}
                if(best<.15f)break;
            }
            crash8Bend=best;crash8Side=new Vector2(-crash8Along.y,crash8Along.x);
        }
        static float Crash8Yaw(Quaternion q){var f=q*Vector3.forward;return Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg;}
        float Crash8Energy(Rigidbody b){
            var local=Quaternion.Inverse(b.rotation*b.inertiaTensorRotation)*b.angularVelocity;
            return .5f*b.mass*b.linearVelocity.sqrMagnitude+.5f*Vector3.Dot(local,Vector3.Scale(b.inertiaTensor,local))+b.mass*9.81f*b.worldCenterOfMass.y;
        }
        float Crash8Depth(){
            float deepest=0;
            var mine=chassis.GetComponentsInChildren<Collider>();
            foreach(var a in mine){
                if(a is WheelCollider)continue;
                for(int i=0;i<crash8Walls.Count;i++){
                    var b=crash8Walls[i];
                    if(b.enabled&&Physics.ComputePenetration(a,a.transform.position,a.transform.rotation,b,b.transform.position,b.transform.rotation,out _,out float d))
                        deepest=Mathf.Max(deepest,d);
                }
            }
            return deepest;
        }
        void Crash8Check(Crash8Run run,bool ok,string what){
            if(!ok){run.passed=false;run.failed.Add(what);}
        }
        // Drive the crash. gas is applied for the whole run when 'push' is set,
        // otherwise the car coasts into it.
        IEnumerator Crash8Crash(Crash8Run run,float seconds,float gas,float turnInput,Rigidbody other=null,Func<Rigidbody> find=null,Action<int> frame=null){
            var start=chassis.rotation;
            float energy=Crash8Energy(chassis);
            run.entry=chassis.linearVelocity.magnitude;
            var from=chassis.position;
            int steps=Mathf.RoundToInt(seconds/Step);
            float yaw=Crash8Yaw(start),turned=0,otherYaw=0,lastOther=0;Vector3 otherFrom=default;
            float otherStart=0;
            var incoming=chassis.linearVelocity;
            for(int i=0;i<steps;i++){
                motoring=true;
                float hold=i*Step<.6f?gas:0;
                Crash8Motor(hold,turnInput,false);
                if(!motoring){run.recovered=true;break;}
                var p=chassis.position;var v=chassis.linearVelocity;
                if(float.IsNaN(p.x+p.y+p.z+v.x+v.y+v.z)){run.nan=true;break;}
                run.penetration=Mathf.Max(run.penetration,Crash8Depth());
                float e=Crash8Energy(chassis);
                if(hold==0&&other==null&&find==null)run.gain=Mathf.Max(run.gain,(e-energy)/chassis.mass);
                energy=e;
                if(crash8Impacts>0)run.rebound=Mathf.Max(run.rebound,-Vector3.Dot(v,incoming.normalized));
                float now=Crash8Yaw(chassis.rotation);
                if((chassis.rotation*Vector3.up).y>.5f)turned+=Mathf.DeltaAngle(yaw,now);
                yaw=now;
                run.yaw=Mathf.Max(run.yaw,Mathf.Abs(turned));
                run.upMin=Mathf.Min(run.upMin,(chassis.rotation*Vector3.up).y);
                run.tumble=Mathf.Max(run.tumble,chassis.angularVelocity.magnitude);
                if(other==null&&find!=null){
                    other=find();
                    if(other!=null){otherFrom=other.position;lastOther=Crash8Yaw(other.rotation);}
                }else if(other!=null){
                    if(otherFrom==default){otherFrom=other.position;lastOther=Crash8Yaw(other.rotation);}
                    run.otherMove=Vector3.Distance(other.position,otherFrom);
                    float o=Crash8Yaw(other.rotation);otherYaw+=Mathf.DeltaAngle(lastOther,o);lastOther=o;
                    run.otherYaw=Mathf.Max(run.otherYaw,Mathf.Abs(otherYaw));
                    run.otherPeak=Mathf.Max(run.otherPeak,other.linearVelocity.magnitude);
                }
                frame?.Invoke(i);
                if(i%10==9)yield return null;
            }
            run.final=chassis.linearVelocity.magnitude;
            run.impacts=crash8Impacts;run.depth=Crash8Deepest;
        }
        // Can it drive away: first backwards, then forwards, four seconds each.
        IEnumerator Crash8Away(Crash8Run run){
            var from=chassis.position;
            float far=0;
            if((chassis.rotation*Vector3.up).y<.35f){
                for(int i=0;i<900&&(chassis.rotation*Vector3.up).y<.6f;i++){Crash8Motor(0,0,false);if(!motoring)Engage();if(i%10==9)yield return null;}
                run.recovered=crash8Righted>0;
                from=chassis.position;
            }
            for(int way=0;way<2&&far<2;way++){
                for(int i=0;i<450;i++){
                    motoring=true;
                    Crash8Motor(way==0?-1:1,way==0?0:.35f,false);
                    if(!motoring){run.recovered=true;break;}
                    far=Mathf.Max(far,Vector3.Distance(chassis.position,from));
                    if(far>3)break;
                    if(i%10==9)yield return null;
                }
                if(far<2)UnityEngine.Debug.Log($"CRASHPROBE {crash8Body}{run.name}: {(way==0?"backwards":"forwards")} only {Crash8F(far)} m in 4.5 s: {Held18()}, slide {Crash8F(Drive10Slide())}, rule {crash8RuleHits}, blocked {town.Blocked(player,.02f)}");
            }
            run.drivable=far;
        }
        void Crash8Log(Crash8Run run){
            if(run.passed)crash8Passes++;else crash8Fails++;
            UnityEngine.Debug.Log($"CRASHPROBE {(run.passed?"PASS":"FAIL")} {crash8Body}{run.name}: entry {Crash8F(run.entry)} m/s, penetration {Crash8F(run.penetration)} m, rebound {Crash8F(run.rebound)} m/s, yaw {Crash8F(run.yaw)} deg, tumble {Crash8F(run.tumble)} rad/s, up {Crash8F(run.upMin)}, end {Crash8F(run.final)} m/s, energy gain {Crash8F(run.gain)} J/kg, impacts {run.impacts} (peak dv {Crash8F(crash8PeakDv)}), scrapes {crash8Scrapes}, rule {crash8RuleHits}, dent {Crash8F(run.depth)} m, away {Crash8F(run.drivable)} m, recovered {run.recovered}, other moved {Crash8F(run.otherMove)} m turned {Crash8F(run.otherYaw)} deg peak {Crash8F(run.otherPeak)} m/s{(run.failed.Count>0?"; "+string.Join(", ",run.failed):"")}");
        }
        void Crash8Common(Crash8Run run){
            Crash8Check(run,!run.nan,"NaN");
            Crash8Check(run,run.penetration<.15f,"penetration");
            Crash8Check(run,run.gain<6,"energy rose");
            Crash8Check(run,run.drivable>2||run.recovered,"cannot drive away");
        }

        IEnumerator Crash8Probe(){
            testing=true;page=0;crash8Scripted=true;
            crash8Home=player;
            var folder=TestFolder;Directory.CreateDirectory(folder);
            yield return Settle(8);
            if(!Crash8On){yield return Crash8Handling(folder);yield break;}
            SolidWorldLive=true;
            Valley.TrafficCap=0;crash8NoParked=true;trafficNone=!Valley.Has("-crashTraffic");ResetTraffic();SolidClear();
            if(!ProbeRoad()){UnityEngine.Debug.Log("CRASHPROBE FAIL no straight road");yield break;}
            Crash8Straight();
            crash8Probing=Valley.NewMaterial("Lit");crash8Probing.SetColor("_BaseColor",new Color(.36f,.2f,.15f));
            UnityEngine.Debug.Log($"CRASHPROBE road from {crash8Origin} along {crash8Along} bend {Crash8F(crash8Bend)} m");
            // -crashCar 3 or 0,1,2: the same scenes with these street bodies as the player's car, one after the other.
            var bodies=Crash8Argument("-crashCar");
            if(bodies==null)yield return Crash8Scenes(folder);
            else foreach(var body in bodies.Split(',')){
                Crash8Clear();Course18Take(int.Parse(body));
                Place(crash8Home,heading);Engage();
                crash8Body=$"car {body} ({tune18.Name}): ";
                int bad=crash8Fails;
                yield return Crash8Scenes(folder);
                UnityEngine.Debug.Log($"CRASHPROBE {crash8Body}{crash8Fails-bad} failed");
            }
            double tick=1000d/Stopwatch.Frequency;
            UnityEngine.Debug.Log($"CRASHPROBE cost: step average {Crash8F((float)(crash8StepTicks*tick/Math.Max(1,crash8StepCount)))} ms worst {Crash8F((float)(crash8StepWorst*tick))} ms over {crash8StepCount}; frame average {Crash8F((float)(crash8FrameTicks*tick/Math.Max(1,crash8FrameCount)))} ms worst {Crash8F((float)(crash8FrameWorst*tick))} ms over {crash8FrameCount}; dent worst {Crash8F((float)crash8DentWorst)} ms");
            UnityEngine.Debug.Log($"CRASHPROBE DONE: {crash8Passes} passed, {crash8Fails} failed");
        }
        string crash8Body="";
        // -crashOnly wall or wall,house: only these scenes.
        IEnumerator Crash8Scenes(string folder){
            yield return Crash8Handling(folder);
            var only=Crash8Argument("-crashOnly")?.Split(',');
            bool Want(string key)=>only==null||Array.IndexOf(only,key)>=0;

            float[] speeds={8,15,30,45};
            if(Want("wall"))foreach(float v in speeds){
                Crash8Clear();
                var run=new Crash8Run{name="head-on wall "+v};
                float lead=Mathf.Clamp(v*.35f,4,14);
                Crash8Start(40,0,0,v);
                Crash8Wall(40+2.3f+lead,0,9,0);
                yield return Crash8Crash(run,3.5f,0,0);
                yield return Crash8Away(run);
                Crash8Common(run);
                Crash8Check(run,run.rebound<Mathf.Max(3.5f,v*.22f),"bounces too much");
                Crash8Check(run,run.impacts>0,"no impact seen");
                if(v==15)Crash8Check(run,run.rebound>.15f&&run.rebound<4,"wanted a small rebound");
                Crash8Log(run);
            }
            if(Want("scrape")){
                Crash8Clear();
                var run=new Crash8Run{name="20 degree scrape 20"};
                Crash8Start(40,0,0,20);
                var turn=Crash8Turn(-20);
                Crash8Box(Crash8World(58,-2.2f,1.2f),turn,new Vector3(.8f,2.6f,30));
                yield return Crash8Crash(run,2.2f,0,0);
                float along=run.final;
                yield return Crash8Away(run);
                Crash8Common(run);
                Crash8Check(run,along>8,"stopped instead of scraping");
                Crash8Check(run,crash8Scrapes>0,"no scrape seen");
                Crash8Log(run);
            }
            if(Want("flank"))for(int i=0;i<Mathf.Max(1,Valley.Has("-crashAgain")?5:1);i++)yield return Crash8Flank(folder);
            if(Want("roof")){
                // Left on its roof, and left leaning on a wall: both must be put right without a key.
                foreach(float roll in new[]{180f,58f}){
                    Crash8Clear();
                    var run=new Crash8Run{name=roll>90?"left on its roof":"left leaning on a wall"};
                    Crash8Start(40,0,0,2);
                    if(roll<90)Crash8Box(Crash8World(40,-1.55f,1.2f),Crash8Turn(0),new Vector3(.8f,2.6f,14));
                    chassis.position+=Vector3.up*(roll>90?1.3f:.8f);
                    chassis.rotation=chassis.rotation*Quaternion.Euler(0,0,roll);
                    Physics.SyncTransforms();
                    int righted=crash8Righted;float took=0;
                    for(int i=0;i<1200&&crash8Righted==righted;i++){
                        motoring=true;Crash8Motor(0,0,false);took+=Step;
                        run.upMin=Mathf.Min(run.upMin,(chassis.rotation*Vector3.up).y);
                        if(i%10==9)yield return null;
                    }
                    run.recovered=crash8Righted>righted;
                    float left=(chassis.rotation*Vector3.up).y;
                    UnityEngine.Debug.Log($"CRASHPROBE {run.name}: righted {run.recovered} after {Crash8F(took)} s, up now {Crash8F(left)}");
                    Crash8Check(run,run.recovered&&left>.9f||roll<90&&left>.6f,"not put right");
                    Crash8Clear();
                    yield return Crash8Away(run);
                    Crash8Check(run,run.drivable>2,"cannot drive away");
                    Crash8Log(run);
                }
            }
            if(Want("corner")){
                Crash8Clear();
                var run=new Crash8Run{name="corner hit 15"};
                Crash8Start(40,0,0,15);
                Crash8Box(Crash8World(50,1.35f,1.2f),Crash8Turn(0),new Vector3(1.2f,2.6f,1.2f));
                yield return Crash8Crash(run,3,0,0);
                yield return Crash8Away(run);
                Crash8Common(run);
                Crash8Check(run,run.yaw>15,"did not spin");
                Crash8Log(run);
            }
            if(Want("tree")){
                Crash8Clear();
                var run=new Crash8Run{name="tree off-centre 14"};
                Crash8Start(40,0,0,14);
                var trunk=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.position=Crash8World(50,-.62f,2);trunk.transform.localScale=new Vector3(.5f,2,.5f);
                trunk.GetComponent<MeshRenderer>().sharedMaterial=crash8Probing;
                crash8Props.Add(trunk);crash8Walls.Add(trunk.GetComponent<Collider>());
                yield return Crash8Crash(run,3,0,0);
                yield return Crash8Away(run);
                Crash8Common(run);
                Crash8Check(run,run.yaw>10,"did not spin about the tree");
                Crash8Log(run);
            }
            if(Want("break")){
                Crash8Clear();
                var run=new Crash8Run{name="breakable post 15"};
                Crash8Start(40,0,0,15);
                var post=Crash8Box(Crash8World(50,0,1),Crash8Turn(0),new Vector3(.2f,2,.2f));
                post.AddComponent<SolidBreakable>().strength=2500;
                int broke=crash8Broken;
                yield return Crash8Crash(run,1.2f,0,0);
                Crash8Check(run,crash8Broken>broke,"did not break");
                Crash8Check(run,run.final>8,"a post stopped the car");
                run.drivable=10;
                Crash8Common(run);
                Crash8Log(run);
            }
            if(Want("reverse")){
                Crash8Clear();
                var run=new Crash8Run{name="reverse into wall 6"};
                Crash8Start(40,0,0,-6);
                Crash8Box(Crash8World(35,0,1.2f),Crash8Turn(0),new Vector3(8,2.6f,1));
                yield return Crash8Crash(run,2.5f,0,0);
                // Forward first this time.
                var from=chassis.position;
                for(int i=0;i<300;i++){motoring=true;Crash8Motor(1,0,false);if(i%10==9)yield return null;}
                run.drivable=Vector3.Distance(from,chassis.position);
                Crash8Common(run);
                Crash8Log(run);
            }
            if(Want("kerb")){
                Crash8Clear();
                var run=new Crash8Run{name="ramp roll 17"};
                Crash8Start(40,0,0,17);
                // One side of the car climbs a ramp: it must go over.
                var turn=Crash8Turn(0)*Quaternion.Euler(-19,0,0);
                Crash8Box(Crash8World(52,.85f,.55f),turn,new Vector3(.9f,.35f,5.5f),false);
                Crash8Box(Crash8World(56.2f,1.15f,.9f),Crash8Turn(0)*Quaternion.Euler(-22,0,28),new Vector3(1.1f,.35f,4),false);
                int righted=crash8Righted;
                yield return Crash8Crash(run,4,0,0);
                bool over=run.upMin<.3f;
                for(int i=0;i<700&&crash8Righted==righted&&(chassis.rotation*Vector3.up).y<.6f;i++){Crash8Motor(0,0,false);if(i%10==9)yield return null;}
                float upAfter=(chassis.rotation*Vector3.up).y;
                Crash8Clear();
                yield return Crash8Away(run);
                run.recovered|=crash8Righted>righted;
                Crash8Common(run);
                Crash8Check(run,over,"did not roll");
                Crash8Check(run,upAfter>.6f,"left upside down");
                Crash8Log(run);
                UnityEngine.Debug.Log($"CRASHPROBE rollover: lowest up {Crash8F(run.upMin)}, auto-righted {crash8Righted-righted}, up after {Crash8F(upAfter)}");
            }
            if(Want("house"))yield return Crash8Houses();
            if(Want("map"))yield return Crash8Rules();
            if(Want("traffic"))yield return Crash8TrafficRuns();
            else if(only!=null&&Want("flow"))yield return Crash8Flow();
            if(Want("repair")){
                Crash8Clear();
                var run=new Crash8Run{name="damage and repair"};
                Crash8Start(40,0,0,16);
                Crash8Wall(47,0,9,0);
                yield return Crash8Crash(run,2,0,0);
                float dent=Crash8Deepest;bool lamp=Crash8LampBroken(1)||Crash8LampBroken(-1);
                Crash8Clear();
                Recover();
                if(street13Other)Crash8Check(run,dent==0,"dented the player's own car, which is not here");
                else{
                Crash8Check(run,dent>.08f,"no dent");
                Crash8Check(run,dent<=Crash8MaxDent+.001f,"dent too deep");
                Crash8Check(run,lamp,"no broken headlight");
                Crash8Check(run,Crash8Deepest==0&&!Crash8LampBroken(1)&&!Crash8LampBroken(-1),"not repaired on R");
                }
                run.drivable=10;run.penetration=0;run.gain=0;
                Crash8Log(run);
                UnityEngine.Debug.Log($"CRASHPROBE damage: dent {Crash8F(dent)} m, lamp broken {lamp}, after R {Crash8F(Crash8Deepest)} m; worst dent pass {Crash8F((float)crash8DentWorst)} ms over {crash8DentHits} hits");
            }
            if(crash8Body==""&&Want("gt")){
                // The other player car dents too.
                Crash8Clear();
                bool was=touring;
                SelectVehicle(!was);
                var run=new Crash8Run{name="other car "+(touring?"coupe":"GT")+" head-on 16"};
                Crash8Start(40,0,0,16);
                Crash8Wall(47,0,9,0);
                yield return Crash8Crash(run,2,0,0);
                var p=chassis.position;var r=chassis.rotation;
                yield return Crash8Shot(folder,"damage-gt",p+r*new Vector3(3.9f,1.7f,3.1f),p+r*new Vector3(0,.6f,1.5f));
                yield return Crash8Away(run);
                Crash8Common(run);
                Crash8Check(run,run.depth>.08f,"no dent");
                Crash8Log(run);
                Crash8Clear();
                SelectVehicle(was);Recover();
            }
            if(crash8Body==""&&Want("shots"))yield return Crash8Pictures(folder);
        }
        static string Crash8Argument(string name){
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,name);
            return i>=0&&i+1<args.Length?args[i+1]:null;
        }
        // Normal driving, to compare with and without -nocrash from one build.
        IEnumerator Crash8Handling(string folder){
            if(crash8Along==default){
                Valley.TrafficCap=0;crash8NoParked=true;
                if(!ProbeRoad())yield break;
                Crash8Straight();
            }
            Crash8Start(20,0,0,0);
            for(int i=0;i<150;i++){Crash8Motor(0,0,false);if(!motoring)Engage();}
            crash16Lines=0;
            float t=0,to60=-1,top=0;var from=chassis.position;
            crash8RuleHits=0;
            while(t<6.5f){
                motoring=true;Crash8Motor(1,0,false);t+=Step;
                if(!motoring)UnityEngine.Debug.Log($"CRASHPROBE launch stopped at {Crash8F(t)} s, {Crash8F(Vector3.Distance(from,chassis.position))} m: {toast}");
                float v=chassis.linearVelocity.magnitude;top=Mathf.Max(top,v);
                if(to60<0&&v>=26.82f)to60=t;
                if(Mathf.RoundToInt(t*100)%20==0)yield return null;
            }
            float launched=Vector3.Distance(from,chassis.position),at=chassis.linearVelocity.magnitude;
            Crash8Start(20,0,0,25);
            from=chassis.position;t=0;
            while(t<8&&chassis.linearVelocity.magnitude>.5f){motoring=true;Crash8Motor(-1,0,false);t+=Step;if(Mathf.RoundToInt(t*100)%20==0)yield return null;}
            float stop=Vector3.Distance(from,chassis.position),stopTime=t;
            Crash8Start(20,0,0,15);
            t=0;float yawed=0,last=Crash8Yaw(chassis.rotation),roll=0,lat=0;
            while(t<2){
                motoring=true;Crash8Motor(.25f,.5f,false);t+=Step;
                float now=Crash8Yaw(chassis.rotation);yawed+=Mathf.DeltaAngle(last,now);last=now;
                roll=Mathf.Max(roll,Mathf.Abs(Mathf.Asin((chassis.rotation*Vector3.right).y)*Mathf.Rad2Deg));
                lat=Mathf.Max(lat,Mathf.Abs(chassis.angularVelocity.y)*chassis.linearVelocity.magnitude);
                if(Mathf.RoundToInt(t*100)%20==0)yield return null;
            }
            string line=$"crash {(Crash8On?"on":"off")}: 0-60 mph {Crash8F(to60)} s, at 6.5 s {Crash8F(at)} m/s over {Crash8F(launched)} m; stop from 25 m/s {Crash8F(stop)} m in {Crash8F(stopTime)} s; corner 2 s yaw {Crash8F(yawed)} deg, roll {Crash8F(roll)} deg, lateral {Crash8F(lat)} m/s2, end {Crash8F(chassis.linearVelocity.magnitude)} m/s; rule {crash8RuleHits}";
            UnityEngine.Debug.Log("CRASHPROBE HANDLING "+line);
            File.WriteAllText(Path.Combine(folder,"handling.txt"),line+"\n");
        }
        // Temporary walls round the nearest real footprints, then drive into one.
        IEnumerator Crash8Houses(){
            Crash8Clear();
            var here=crash8Home;
            town.Stream(here,true);
            var houses=new List<Footprint>();
            foreach(var tile in town.VisibleTiles()){
                if(tile==null||tile.houses==null)continue;
                foreach(var h in tile.houses)if((h.center-here).sqrMagnitude<400*400&&h.half.x>2&&h.half.y>2)houses.Add(h);
            }
            houses.Sort((a,b)=>(a.center-here).sqrMagnitude.CompareTo((b.center-here).sqrMagnitude));
            int done=0;
            for(int i=0;i<houses.Count&&done<3;i++){
                var h=houses[i];
                var forward=new Vector2(-h.sin,h.cos);
                var face=h.center-forward*(h.half.y+9);
                if(town.Blocked(face,1.2f)||town.Crash8Water(face,1)||town.Blocked(h.center-forward*(h.half.y+4),1.1f))continue;
                Crash8Clear();
                var box=Crash8Box(new Vector3(h.center.x,data.Height(h.center)+2.5f,-h.center.y),Quaternion.LookRotation(new Vector3(-h.sin,0,-h.cos)),new Vector3(2*h.half.x,7,2*h.half.y));
                var run=new Crash8Run{name="house footprint "+done+" at 12"};
                float bearing=Mathf.Atan2(forward.x,-forward.y);
                Place(face,bearing,0);town.Stream(face,true);speed=12;Engage();
                crash8Impacts=crash8Scrapes=crash8RuleHits=0;crash8PeakDv=0;
                yield return Crash8Crash(run,2.5f,0,0);
                yield return Crash8Away(run);
                Crash8Common(run);
                Crash8Check(run,run.impacts>0||run.recovered,"never reached it");
                Crash8Log(run);
                done++;
            }
            UnityEngine.Debug.Log($"CRASHPROBE houses tried {done} of {houses.Count} nearby");
        }
        // The kept rules: water, and a body already deep in a building (no colliders here).
        IEnumerator Crash8Rules(){
            Crash8Clear();
            var here=crash8Home;
            town.Stream(here,true);
            var run=new Crash8Run{name="deep inside a footprint"};
            Footprint found=default;bool any=false;
            var near=new List<Footprint>();
            foreach(var tile in town.VisibleTiles()){
                if(tile==null||tile.houses==null)continue;
                foreach(var h in tile.houses)if(h.half.x>3&&h.half.y>3)near.Add(h);
            }
            near.Sort((a,b)=>(a.center-here).sqrMagnitude.CompareTo((b.center-here).sqrMagnitude));
            // The nearest house with room for the car in front of it.
            for(int k=0;k<near.Count&&k<30&&!any;k++){
                var way=new Vector2(-near[k].sin,near[k].cos);
                var spot=near[k].center-way*(near[k].half.y+6);
                Place(spot,Mathf.Atan2(way.x,-way.y),0);town.Stream(spot,true);
                for(int i=0;i<12;i++)yield return null;
                var hits=Physics.OverlapBox(new Vector3(spot.x,data.Height(spot)+.9f,-spot.y),new Vector3(1.05f,.55f,2.3f),Quaternion.LookRotation(new Vector3(way.x,0,-way.y)));
                string what="";
                foreach(var hit in hits)if(hit.attachedRigidbody!=chassis)what+=" "+hit.name+"/"+hit.gameObject.layer;
                if(what==""&&!town.Blocked(spot,1.2f)){found=near[k];any=true;}
                else UnityEngine.Debug.Log($"CRASHPROBE no room before house {k} at {spot:F1}:{what} blocked {town.Blocked(spot,1.2f)}");
            }
            if(!any){run.passed=false;run.failed.Add("no house with room");Crash8Log(run);}
            if(any){
                var forward=new Vector2(-found.sin,found.cos);
                var face=found.center-forward*(found.half.y+6);
                Place(face,Mathf.Atan2(forward.x,-forward.y),0);town.Stream(face,true);speed=8;Engage();
                crash8Safe=chassis.position;crash8RuleHits=0;
                float inside=0;
                for(int i=0;i<300;i++){
                    motoring=true;Crash8Motor(i<80?1:0,0,false);
                    if(!motoring)break;
                    var m=new Vector2(chassis.position.x,-chassis.position.z);
                    if(town.Blocked(m,0))inside+=Step;
                    if(i%10==9)yield return null;
                }
                Crash8Check(run,inside<.2f,"went inside");
                Crash8Check(run,crash8RuleHits>0||!motoring||chassis.linearVelocity.magnitude<3,"nothing stopped it");
                run.entry=8;run.final=chassis.linearVelocity.magnitude;
                yield return Crash8Away(run);
                Crash8Common(run);
                Crash8Log(run);
                UnityEngine.Debug.Log($"CRASHPROBE rule: fired {crash8RuleHits}, seconds with centre inside {Crash8F(inside)}");
            }
        }
        IEnumerator Crash8TrafficRuns(){
            Crash8Clear();
            // Struck bodies only: the lane cars here are set down by hand.
            string[] names={"rear-end parked traffic 14","rear-end moving traffic 18 into 7","side-swipe 16 past 6","T-bone parked 13"};
            for(int k=0;k<4;k++){
                var run=new Crash8Run{name=names[k]};
                crash8Woken=0;
                float v=k==0?14:k==1?18:k==2?16:13;
                Crash8Start(30,0,k==2?6:0,v);
                Vector2 spot;float yaw=0,go=0;
                if(k==0)spot=Crash8At(42,.25f);
                else if(k==1){spot=Crash8At(40,0);go=7;}
                else if(k==2){spot=Crash8At(39,2.15f);go=6;}
                else{spot=Crash8At(42,0);yaw=90;}
                var turn=Crash8Turn(yaw);
                var at=new Vector3(spot.x,data.Height(spot),-spot.y);
                var loose=Crash8Spawn(0,at,turn,turn*Vector3.forward*go);
                loose.parked=true;loose.color=3;loose.wreck=true;
                loose.parked=go<=0;
                var body=loose.body;
                yield return Crash8Crash(run,3.5f,0,0,body);
                yield return Crash8Away(run);
                Crash8Common(run);
                Crash8Check(run,run.impacts>0,"missed");
                Crash8Check(run,run.otherMove>2,"the other car was not shoved");
                Crash8Check(run,(body.rotation*Vector3.up).y>.5f,"other car flipped");
                Crash8Log(run);
                Crash8CarsClear();
            }
            if(crash8Body=="")yield return Crash8Flow();       // what the traffic does after it is not up to the car: -crashOnly flow
        }

        // Real lane traffic: hit cars in it, then watch for jams for a minute.
        IEnumerator Crash8Flow(){
            Crash8Clear();
            Valley.TrafficCap=80;trafficNone=false;
            var start=Crash8At(60,0);
            Place(start,Mathf.Atan2(crash8Along.x,-crash8Along.y),0);town.Stream(start,true);
            testing=false;
            for(int i=0;i<600&&traffic.Count<6;i++)yield return null;
            yield return new WaitForSeconds(3);
            testing=true;
            crash8Woken=0;
            int rejoined=crash8Rejoined,retired=crash8Retired,hits=0;
            UnityEngine.Debug.Log($"CRASHPROBE flow: {traffic.Count} cars");
            for(int n=0;n<4;n++){
                Neighbor target=null;float near=float.MaxValue;
                foreach(var c in traffic){
                    if(c.crash8!=0||c.curving||c.deck!=null)continue;
                    float d=(c.lane-player).sqrMagnitude;
                    if(d<near&&!town.Blocked(c.lane-c.forward*16,1.1f)){near=d;target=c;}
                }
                if(target==null){yield return new WaitForSeconds(3);continue;}
                // Come at it from behind, a little off line, hard enough to move it.
                var from=target.lane-target.forward*12+new Vector2(-target.forward.y,target.forward.x)*(n%2==0?.5f:-.5f);
                float bearing=Mathf.Atan2(target.forward.x,-target.forward.y);
                float ram=target.speed+(n==0?6:n==1?9:n==2?14:8);
                Crash8Teleport(from,bearing,ram);
                int before=crash8Woken,uid=target.uid;
                float ran=0,after=0,bank=0;
                while(ran<4&&after<.8f){
                    yield return null;
                    bank+=Mathf.Min(.05f,Time.deltaTime);
                    while(bank>=Step){
                        bank-=Step;ran+=Step;if(crash8Woken>before)after+=Step;
                        motoring=true;
                        // A scripted ram: hold the speed until the hit.
                        if(crash8Woken==before){
                            var ahead=chassis.rotation*Vector3.forward;
                            chassis.linearVelocity=new Vector3(ahead.x*ram,chassis.linearVelocity.y,ahead.z*ram);
                        }
                        Crash8Motor(0,0,false);
                        if(!motoring)break;
                    }
                    if(!motoring)break;
                }
                bool struck=crash8Woken>before;
                if(struck)hits++;
                UnityEngine.Debug.Log($"CRASHPROBE flow hit {n}: car {uid} struck {struck} after {Crash8F(ran)} s, gap left {Crash8F((target.lane-new Vector2(chassis.position.x,-chassis.position.z)).magnitude)} m");
                // Pull off the road and leave them to it.
                var aside=new Vector2(chassis.position.x,-chassis.position.z)+new Vector2(-target.forward.y,target.forward.x)*9-target.forward*14;
                Crash8Teleport(aside,bearing,0);ParkPhysics();
                yield return new WaitForSeconds(9);
            }
            testing=false;
            float watch=0;int most=0;
            while(watch<60){
                yield return new WaitForSeconds(1);watch+=1;
                int stuck=0;
                foreach(var c in traffic)if(c.crash8==0&&c.stuck>30)stuck++;
                most=Mathf.Max(most,stuck);
                if((int)watch%15==0){
                    int moving=0,wrecks=0;float longest=0;
                    foreach(var c in traffic){
                        if(c.speed>1)moving++;
                        if(c.crash8!=0)wrecks++;else longest=Mathf.Max(longest,c.stuck);
                    }
                    UnityEngine.Debug.Log($"CRASHPROBE flow t={watch}: {traffic.Count} cars, {moving} moving, {wrecks} loose, longest wait {Crash8F(longest)} s, held over 30 s {stuck}");
                }
            }
            testing=true;
            var run=new Crash8Run{name="traffic flow after four crashes"};
            int end=0;foreach(var c in traffic)if(c.crash8==0&&c.stuck>30){end++;Crash8Stands(c);}
            Crash8Check(run,hits>=2,"too few real cars struck");
            Crash8Check(run,end<=1,"jammed");
            run.drivable=10;
            Crash8Log(run);
            UnityEngine.Debug.Log($"CRASHPROBE flow: struck {hits}/4, woken {crash8Woken}, rejoined {crash8Rejoined-rejoined}, retired {crash8Retired-retired}, held over 30 s now {end}, most {most}");
            Valley.TrafficCap=0;trafficNone=!Valley.Has("-crashTraffic");ResetTraffic();SolidClear();
        }
        // What stands round a car that waits: itself, the player, and every car within 14 m.
        void Crash8Stands(Neighbor c){
            var text=new System.Text.StringBuilder();
            string Where(Vector2 at){var r=at-c.lane;return $"{Crash8F(Vector2.Dot(r,c.forward))} ahead {Crash8F(r.x*-c.forward.y+r.y*c.forward.x)} right";}
            foreach(var o in traffic)if(o!=c&&(o.lane-c.lane).sqrMagnitude<14*14)
                text.Append($"; car {o.uid} body {o.type} {Where(o.lane)} facing {Crash8F(Vector2.Dot(o.forward,c.forward))} speed {Crash8F(o.speed)} stuck {Crash8F(o.stuck)}{(o.crash8!=0?" loose":"")}{(o.curving?" turning":"")}");
            UnityEngine.Debug.Log($"CRASHPROBE flow stands: car {c.uid} body {c.type} at {c.lane} for {Crash8F(c.stuck)} s, road {c.road.id}, holding {c.holding}, want {c.want}, held {c.held}, planned {c.planned}, turning {c.curving}, gone {c.gone}, player ahead {c.playerAhead}, own car {Where(player)}, near the end {Crash8F(ToNode(c))} m, near: {Near18(c.lane,3)}{text}");
        }
        void Crash8CarsClearFar(){
            for(int i=0;i<Crash8Slots;i++)if(crash8Cars[i]!=null&&crash8Cars[i].active&&crash8Cars[i].age>25)Crash8Retire(i);
        }

        // ---- pictures ----
        // Three long scrapes down the same side. The flank must not keep folding, the wheels
        // keep their room and the door stays at its height.
        IEnumerator Crash8Flank(string folder){
            Crash8Clear();Crash8CarsClear();Recover();
            var run=new Crash8Run{name="three wall scrapes"};
            float first=0,again=0,deep=0,drop=0;int crowded=0,over=0;
            for(int pass=0;pass<4;pass++){
                Crash8Clear();
                // Heading 16 degrees into a wall that runs beside the road, so the flank takes it.
                float angle=pass<2?16:32;
                if(pass==0)Crash8Start(40,0,-angle,20);
                else Crash8Teleport(Crash8At(40,0),Mathf.Atan2(crash8Along.x,-crash8Along.y)-angle*Mathf.Deg2Rad,20);
                // At 32 degrees the third pass meets the end of the wall; for the fourth it starts beside the car.
                Crash8Box(Crash8World(pass<3?66:62,-3.2f,1.2f),Crash8Turn(0),new Vector3(.8f,2.6f,pass<3?44:52));
                yield return Crash8Crash(run,2.4f,0,0);
                if((chassis.rotation*Vector3.up).y<.6f){
                    over++;int righted=crash8Righted;
                    for(int i=0;i<900&&crash8Righted==righted;i++){motoring=true;Crash8Motor(0,0,false);if(i%10==9)yield return null;}
                    run.recovered=crash8Righted>righted;
                    Crash8Check(run,run.recovered,"stayed on its roof");
                }
                for(int i=0;i<40;i++)yield return null;
                Crash8FlankMeasure(out deep,out drop,out crowded);
                if(pass==0)first=deep;
                if(pass==1)again=deep;
                if(crash16Trace){UnityEngine.Debug.Log($"CRASHTRACE pass {pass+1} ends at {Crash16Road(chassis.position)} up {Crash8F((chassis.rotation*Vector3.up).y)}");crash16Lines=0;crash16Last=null;}
                UnityEngine.Debug.Log($"CRASHPROBE flank pass {pass+1}: depth {Crash8F(deep)} m, door lift or drop {Crash8F(drop)} m, vertices inside the wheel room {crowded}, scrapes {crash8Scrapes}, impacts {crash8Impacts} (peak dv {Crash8F(crash8PeakDv)})");
            }
            Crash8Clear();
            motoring=true;
            var p=chassis.position;var r=chassis.rotation;
            yield return Crash8Shot(folder,"flank-side",p+r*new Vector3(-4.6f,1.1f,0),p+r*new Vector3(0,.55f,0));
            yield return Crash8Shot(folder,"flank-close",p+r*new Vector3(-3.4f,1.7f,2.6f),p+r*new Vector3(-.6f,.5f,.2f));
            run.depth=deep;run.drivable=10;run.penetration=0;run.gain=0;run.nan=false;
            Crash8Check(run,over==0&&run.upMin>.6f,"went over");
            Crash8Check(run,street13Other||first>.008f,"no crease");
            Crash8Check(run,deep<=Crash8FlankMost+.005f,"flank too deep");
            Crash8Check(run,again<=first+.012f,"a repeated scrape keeps adding");
            Crash8Check(run,drop<.035f,"door moved up or down");
            Crash8Check(run,crowded==0,"panel inside the wheel room");
            Crash8Log(run);
            Recover();
        }
        void Crash8FlankMeasure(out float deep,out float drop,out int crowded){
            deep=drop=0;crowded=0;
            var body=crash8Bodies[touring?1:0];
            if(body==null)return;
            foreach(var part in body.parts){
                if(!part.paint)continue;
                for(int i=0;i<part.work.Length;i++){
                    var rest=part.toBody.MultiplyPoint3x4(part.rest[i]);
                    if(Mathf.Abs(rest.x)<.55f||rest.y>.95f)continue;
                    var off=part.toBody.MultiplyVector(part.off[i]);
                    if(Mathf.Abs(rest.z)<1.6f)deep=Mathf.Max(deep,Mathf.Abs(off.x));
                    if(rest.z>-.55f&&rest.z<.75f)drop=Mathf.Max(drop,Mathf.Abs(off.y));
                    var at=rest+off;
                    if(rest.y<.9f&&off.sqrMagnitude>1e-4f&&Crash8Axle(at,body.gt,out _)<Crash8WheelKeep-.015f&&Crash8Axle(rest,body.gt,out _)>=Crash8WheelKeep)crowded++;
                }
            }
        }
        IEnumerator Crash8Shot(string folder,string name,Vector3 eye,Vector3 look){
            // Hold the world still and take one frame from a set camera. Without a window nothing is drawn by itself.
            if(Application.isBatchMode&&auditTarget==null)auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
            if(auditTarget!=null)lens.targetTexture=auditTarget;
            yield return null;
            lens.transform.position=eye;lens.transform.rotation=Quaternion.LookRotation(look-eye);
            if(Application.isBatchMode)lens.Render();else yield return new WaitForEndOfFrame();
            var shot=CaptureView();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),shot.EncodeToPNG());
            Destroy(shot);
        }
        IEnumerator Crash8Pictures(string folder){
            string[] stories={"wall","traffic","roll"};
            float[][] moments={new[]{.1f,.34f,.46f,.62f,1f,2.2f},new[]{.2f,.62f,.78f,1f,1.5f,3f},new[]{.35f,.75f,1.05f,1.4f,1.9f,3.4f}};
            for(int s=0;s<3;s++){
                Crash8Clear();Crash8CarsClear();
                Vector3 eye,look;
                if(s==0){
                    Crash8Start(40,0,0,17);
                    Crash8Wall(50,0,6,0);
                    eye=Crash8World(45,7.2f,2.1f);look=Crash8World(47.5f,0,.7f);
                }else if(s==1){
                    Crash8Start(36,0,0,17);
                    var spot=Crash8At(46,.7f);
                    var turn=Crash8Turn(55);
                    var loose=Crash8Spawn(0,new Vector3(spot.x,data.Height(spot),-spot.y),turn,default);
                    loose.parked=true;loose.wreck=true;loose.color=3;
                    eye=Crash8World(41,-8,3.2f);look=Crash8World(48,.5f,.5f);
                }else{
                    Crash8Start(40,0,0,17);
                    Crash8Box(Crash8World(52,.85f,.55f),Crash8Turn(0)*Quaternion.Euler(-19,0,0),new Vector3(.9f,.35f,5.5f),false);
                    Crash8Box(Crash8World(56.2f,1.15f,.9f),Crash8Turn(0)*Quaternion.Euler(-22,0,28),new Vector3(1.1f,.35f,4),false);
                    eye=Crash8World(63,-8.5f,2.6f);look=Crash8World(58,0,.8f);
                }
                lens.fieldOfView=52;
                float t=0;int k=0;
                while(k<6){
                    motoring=true;Motor(.02f,0,0,false);t+=.02f;
                    if(!motoring)Engage();
                    Pose(.02f);
                    town.Stream(player,true);
                    if(t+1e-4f>=moments[s][k]){
                        var target=s==2?chassis.position+Vector3.up*.5f:look;
                        yield return Crash8Shot(folder,stories[s]+"-"+(k+1),eye,target);
                        k++;
                    }else{
                        lens.transform.position=eye;lens.transform.rotation=Quaternion.LookRotation(look-eye);
                        yield return null;
                    }
                }
                if(s==0){
                    // Close on the damage.
                    var p=chassis.position;var r=chassis.rotation;
                    yield return Crash8Shot(folder,"damage-front",p+r*new Vector3(2.4f,1.5f,4.4f),p+r*new Vector3(0,.6f,1.4f));
                    yield return Crash8Shot(folder,"damage-side",p+r*new Vector3(3.6f,1.2f,2.3f),p+r*new Vector3(0,.6f,1.4f));
                    Recover();
                }
            }
        }
    }
}
