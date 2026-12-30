using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The physical chassis is independent of the render hierarchy. During a
        // map visit or a guided ride the route owns the pose and the body sleeps.
        Rigidbody chassis;
        readonly WheelCollider[] tires=new WheelCollider[4];
        bool motoring,braking,serviceSteps;
        float throttle,steerDegrees,reverseDelay;
        float rackDirection,rackAge,wheelbase,halfTrackRatio;
        const float Step=.01f;
        void CreateChassis(){
            Physics.simulationMode=SimulationMode.FixedUpdate;
            Time.fixedDeltaTime=Step;
            Time.maximumDeltaTime=.066f;
            StartCoroutine(P1AfterPhysics());
            var go=new GameObject("Valley GT · four wheel suspension");
            chassis=go.AddComponent<Rigidbody>();
            chassis.interpolation=RigidbodyInterpolation.Interpolate;
            chassis.isKinematic=true;chassis.mass=1490;
            chassis.angularDamping=1.54f;chassis.linearDamping=.018f;
            var shell=go.AddComponent<BoxCollider>();
            shell.center=new Vector3(0,.64f,.075f);shell.size=new Vector3(1.98f,.74f,4.09f);
            chassis.centerOfMass=new Vector3(0,.393f,.05f);
            chassis.inertiaTensor=new Vector3(2020,2450,690);
            for(int i=0;i<4;i++){
                var t=new GameObject("Contact "+i).transform;
                t.SetParent(go.transform,false);
                t.localPosition=rims[i].localPosition+Vector3.up*.155f;
                var w=tires[i]=t.gameObject.AddComponent<WheelCollider>();
                w.radius=.3837f;w.mass=28;w.wheelDampingRate=.52f;
                w.suspensionDistance=.31f;
                w.suspensionSpring=new JointSpring{spring=41800,damper=5350,targetPosition=.78f};
                w.forceAppPointDistance=.21f;
                w.forwardFriction=Grip(.33f,1.19f,.85f,.81f);
                w.sidewaysFriction=Grip(.26f,i<2?1.08f:1.14f,.68f,.86f);
            }
            tires[0].ConfigureVehicleSubsteps(6,3,1);
            go.SetActive(false);
        }
        static WheelFrictionCurve Grip(float peak,float grip,float falloff,float slide){
            return new WheelFrictionCurve{extremumSlip=peak,extremumValue=grip,asymptoteSlip=falloff,asymptoteValue=slide,stiffness=1};
        }
        void ParkPhysics(){
            bailRoll70=bailOpen70=false;bailSwing70=0;
            if(motoring){
                VehicleRestoreCollision();
                SetServiceSteps(false);
                chassis.linearVelocity=chassis.angularVelocity=Vector3.zero;
                chassis.isKinematic=true;chassis.gameObject.SetActive(false);
            }
            p1Gas.Clear();p1Turn.Clear();p1Hand.Clear();
            Drive10Rest();
            motoring=braking=false;steerDegrees=steering=throttle=reverseDelay=0;
            pin18=shove18=0;
            P1ProbeDriving();
        }
        void Engage(){
            Tune18Fit();
            // SelectVehicle places the four contact sockets before engagement.
            // Derive the rack from those hard points for each car.
            var right=tires[0].transform.localPosition;
            var left=tires[1].transform.localPosition;
            wheelbase=.5f*(right.z+left.z-tires[2].transform.localPosition.z-tires[3].transform.localPosition.z);
            halfTrackRatio=.5f*(right.x-left.x)/wheelbase;
            rackDirection=rackAge=0;
            chassis.gameObject.SetActive(true);chassis.isKinematic=false;
            chassis.position=BoltwoodPosition(player,floor,.018f+Mathf.Max(0,Upgrades20Lift));
            chassis.rotation=BoltwoodRotation(player,heading,floor);
            chassis.linearVelocity=chassis.rotation*Vector3.forward*speed;
            motoring=true;Physics.SyncTransforms();
            P1ProbeDriving();
        }
        // A narrow section of service drive 3438 crosses the detailed
        // blacktop. Resolve coarse verge samples against the actual paved
        // triangles. Off that patch, retain the original surface rule.
        bool LooseGround(Vector2 p,Color32 c){
            var tile=town.Tile(p);
            if(tile!=null&&RuralGround.IsLoose(tile,p-WorldData.Origin(tile.cell)))return true;
            if(c.a==2||!(c.g>c.b*1.35f||c.r>c.b*1.46f))return false;
            if(p.x>=134.5f&&p.x<137.5f&&p.y>=-472.5f&&p.y< -466.5f){
                float lift=town.WalkLift(p);
                if(lift>.002f&&lift<.016f)return false;
            }
            return true;
        }
        void SteerRack(float turn,float v){
            // A tap should trim the line without throwing the car sideways.
            // Accelerate the rack over 100 ms of continuous input or release.
            // Deliberate countersteer can unwind immediately at the old rate.
            float command=turn==0?0:Mathf.Sign(turn);
            rackAge=command==rackDirection?Mathf.Min(.1f,rackAge+Step):Step;
            rackDirection=command;
            var rack=tune18.Rack;
            float rate=turn*steering<0?rack[0]:turn==0?Mathf.Lerp(rack[1],rack[2],rackAge*10):Mathf.Lerp(rack[3],rack[4],rackAge*10);
            if(vehicleNative)rate*=Mathf.Lerp(.64f,2.4f,settingsForVehicle.response*.01f);
            steering=Mathf.MoveTowards(steering,turn,Step*rate);
            float limit=Drive10Lock(v);
            steerDegrees=Drive10Follow(limit*steering);
            Drive10Assist(limit);

            // Ackermann geometry. Both projected front axles intersect the
            // rear axle at the same point. Positive steering turns right.
            float tangent=Mathf.Tan((steerDegrees+(Wreck31Current?.steeringOffset??0))*Mathf.Deg2Rad);
            float split=halfTrackRatio*tangent;
            tires[0].steerAngle=Mathf.Atan(tangent/(1-split))*Mathf.Rad2Deg;
            tires[1].steerAngle=Mathf.Atan(tangent/(1+split))*Mathf.Rad2Deg;
            tires[2].steerAngle=tires[3].steerAngle=0;
            if(vehicleNative&&Wreck31Current is { } damage)
                for(int i=0;i<4;i++)tires[i].steerAngle+=(i%2==0?1:-1)*damage.wheel[i]*1.2f;
        }
        void SetServiceSteps(bool active){
            if(serviceSteps==active)return;
            // Integrate the brake impulse in smaller tire steps while slowing.
            // The chassis and its single simulation clock stay at 100 Hz.
            tires[0].ConfigureVehicleSubsteps(6,active?6:3,active?3:1);
            serviceSteps=active;
        }
        float ServiceTorque(WheelCollider tire,WheelFrictionCurve grip,float demand){
            if(!tire.GetGroundHit(out var hit))return 0;
            // Use the velocity under this wheel, including yaw in a bend.
            // Reverse has the opposite tread and contact velocity signs.
            float road=Vector3.Dot(chassis.GetPointVelocity(hit.point),hit.forwardDir);
            float tread=tire.rpm*(2*Mathf.PI/60)*tire.radius*Mathf.Sign(road);
            float slip=1-tread/Mathf.Max(.65f,Mathf.Abs(road));

            // Brake bias follows the actual suspension load. The wheel's own
            // inertia (solid cylinder) also needs torque as it spins down.
            float capacity=tire.radius*(Mathf.Max(0,hit.force)*grip.extremumValue+
                .5f*tire.mass*Physics.gravity.magnitude)*grip.stiffness;
            // Bleed pressure beyond the grip peak, then restore as it rolls.
            float bleed=Mathf.InverseLerp(grip.extremumSlip*.9f,grip.asymptoteSlip,slip);
            return Mathf.Min(demand,capacity)*Mathf.SmoothStep(1,0,bleed);
        }
        // Keep each press until one step consumes it. A held control then uses
        // the latest frame sample, including on subsequent steps in that frame.
        sealed class P1Control {
            readonly System.Collections.Generic.Queue<float> presses=new System.Collections.Generic.Queue<float>();
            float held;
            public void Sample(float value,bool pulse){
                if(value!=0&&(pulse||held*value<=0))presses.Enqueue(value);
                held=pulse?0:value;
            }
            public float Take()=>presses.Count>0?presses.Dequeue():held;
            public void Clear(){held=0;presses.Clear();}
        }
        readonly P1Control p1Gas=new P1Control(),p1Turn=new P1Control(),p1Hand=new P1Control();
        float p1Along;
        bool p1Driving,p1Idle;

        // The survey ends on four straight lines. Give notice before a
        // crossing and return along the actual approach, without an impact.
        Vector2 valleyReturn;
        bool valleyEntry, valleyOnFoot, valleyNotice;
        // In the narrow lake strip the notice distances count threefold.
        // Return with 4.5 m left, before the nose (1.92 m ahead) reaches
        // Lake27Out's 2 m safety band and Crash8Judge pushes the car back.
        float ValleyMargin(Vector2 p)=>Mathf.Min(Mathf.Min(p.x+10245,20995-p.x),Mathf.Min(
            data.lake27==null?p.y+8390:p.y< -8390?(data.lake27.Rim(p)-2.5f)*3:data.lake27.Gate(p),13095-p.y));
        bool ValleyExit(Vector2 p){
            float margin=ValleyMargin(p);
            if(margin>105){valleyEntry=valleyNotice=false;return false;}
            if(valleyOnFoot!=walking||(valleyReturn-p).sqrMagnitude>140*140)valleyEntry=false;
            if(margin>25&&(!valleyEntry||margin>60)&&floor==null&&!town.Blocked(p,walking?.3f:1.1f)){
                valleyReturn=p;valleyEntry=true;valleyOnFoot=walking;
            }
            if(margin<60&&!valleyNotice){
                Tell("Leaving the mapped valley    /    Turn back or return automatically",5);
                valleyNotice=true;
            }
            if(margin>6)return false;
            if(!valleyEntry||town.Blocked(valleyReturn,walking?.3f:1.1f)){
                // Spawned in the margin or travelled parallel to the edge.
                // Look only on resident, open ground inside the map.
                bool found=false;
                for(int i=0;i<16;i++){
                    Vector2 test=p+Direction(i*Mathf.PI/8)*48;
                    if(ValleyMargin(test)<25||town.Tile(test)==null||data.spans.At(test)!=null||
                        town.Blocked(test,walking?.3f:1.1f)||Mathf.Abs(data.Height(test)-data.Height(p))>6)continue;
                    valleyReturn=test;found=true;break;
                }
                if(!found)return false;
            }
#if AMHERST_TESTS
            valleyTestCrossing=margin;
#endif
            var back=valleyReturn;
            valleyEntry=false;
            float bearing=Heading(back-p);
            floor=null;
            lastPose=back;
            if(walking){
                player=back;heading=bodyAngle=yaw=bearing;
                if(Move10On)Move10Begin();
            }else{
                ParkPhysics();
                speed=0;cruise=false;
                player=parked=back;parkFloor=null;
                heading=parkedHeading=bodyAngle=yaw=bearing;
                crash8Safe=data.World(back);crash8SafeTurn=data.Orientation(back,bearing);
                street=town.Street(back,null);
                Pose(1);
                Navigate(target);
            }
            Tell("Back inside the valley");
            return true;
        }

        // Sample after menu and slow-motion updates. A multiplayer menu
        // leaves the shared world running, just as in Homecoming.Update.
        float p1ResumeScale;
        void LateUpdate(){
            Mouse132Sync();
            if(!ready||coop16ServerOn)return;
            if(wheelPending70&&(!WheelAllowed70||!Arms29CanHold||World16Frozen))WheelClose70();
            if(page==0&&!World16Frozen&&!motoring&&!drive10OnPad&&!aboard14&&!inspecting)ValleyExit(player);
            if((page!=0||typing)&&!Coop16Runs||World16Frozen){
                if(Time.timeScale>0){
                    p1ResumeScale=Time.timeScale;
                    Time.timeScale=0;
                }
            }else P1Resume();
        }
        void OnDisable(){
            Mouse132Sync(true);
            WheelClose70();
            P1Resume();
            if(town&&Switch30Flying&&!Switch30Near)town.Switch30FloorDrop();
        }
        void P1Resume(){
            if(p1ResumeScale<=0)return;
            if(Time.timeScale==0)Time.timeScale=p1ResumeScale;
            p1ResumeScale=0;
        }
        void FixedUpdate(){
            if(!ready||Physics.simulationMode!=SimulationMode.FixedUpdate)return;
            Hit132Fixed(Time.fixedDeltaTime);
            if(!coop16ServerOn)Bike29Fixed();
            p1Driving=!coop16ServerOn&&motoring;
            if(p1Driving&&(bailRoll70||bailOpen70)){
                p1MenuBrake=footDrive21=0;
                P1Forces(0,0,false);
            }else if(p1Driving)P1Forces(p1Gas.Take(),p1Turn.Take(),p1Hand.Take()!=0);
            else if(P1LooseBodies()){
                p1Idle=true;
                if(crash8Built||coop16ServerOn&&crash8Cars[0]!=null)Crash8CarsStep(false);
                Rag10PreStep();
            }
        }
        System.Collections.IEnumerator P1AfterPhysics(){
            var step=new WaitForFixedUpdate();
            while(true){
                yield return step;
                if(p1Driving){
                    p1Driving=false;
                    P1FinishDrive();
                }else if(p1Idle){
                    p1Idle=false;
                    Rag10PostStep();
                }
            }
        }
        // A menu owns steering and propulsion. Keep the service brake separate so it cannot reverse.
        float p1MenuBrake;
        void P1MenuInput(bool play){
            p1Gas.Clear();p1Turn.Clear();p1Hand.Clear();
            throttle=reverseDelay=0;
            bool hand=Switch30Held(Cmd.JumpBrake)||Switch30Tap(Cmd.JumpBrake)||Actions.Held(Cmd.Handbrake);
            p1MenuBrake=Switch30Held(Cmd.ReverseDrop)||Switch30Tap(Cmd.ReverseDrop)?1:Actions.Axis(Cmd.Brake);
            if(p1MenuBrake<.06f)p1MenuBrake=0;
            if(Bike29Riding){
                Bike29Gas=Bike29Way=0;Bike29Sprint=false;
                Bike29RearBrake=hand||Actions.Held(Cmd.RearBrake)||p1MenuBrake>.1f;
            }
            if(!play||walking||crash8Scripted)return;
            if(cruise){cruise=false;if(!motoring&&Mathf.Abs(speed)>.05f)Engage();}
            if(hand)p1Hand.Sample(1,false);
        }
        void P1Drive(float gas,float turn,bool handbrake,bool gasPulse,bool turnPulse,bool handTap){
            PedalsDrive21(ref gas);
            if(bailOpen70)return;
            if(!motoring){
                if(gas==0&&Mathf.Abs(speed)<.05f&&!Burnout20Wanted)return;
                Engage();
            }
            p1Gas.Sample(gas,gasPulse);
            p1Turn.Sample(turn,turnPulse);
            p1Hand.Sample(handbrake||handTap?1:0,handTap);
        }
        void P1Forces(float gas,float turn,bool handbrake){
                var rot=chassis.rotation;
                int flats=Wreck31Current?.DriveFlats??0;
                for(int i=0;i<4;i++){
                    float radius=tune18.Radius[i>>1]*((flats&(1<<i))!=0?.74f:1);
                    if(Mathf.Abs(tires[i].radius-radius)>.001f)tires[i].radius=radius;
                }
                Vector3 velocity=chassis.linearVelocity;
                float u=Vector3.Dot(velocity,rot*Vector3.forward),v=Mathf.Abs(u);
                p1Along=u;
                if(vehicleNative)drive10Wetness=Mathf.Clamp01(Mathf.Max(rain,Valley.Wet));
                SteerRack(turn,v);
                gas=Burnout20Gas(gas,u,handbrake);
                bool opposite=gas*u<-.12f||p1MenuBrake>0;
                if(opposite)reverseDelay=.21f;
                else reverseDelay=Mathf.Max(0,reverseDelay-Step);
                if(gas==0)reverseDelay=0;
                braking=handbrake&&!tune18.Rally||opposite||reverseDelay>0;   // a rally car keeps its throttle on the handbrake
                float input=braking?0:gas;
                throttle=Mathf.MoveTowards(throttle,input,Step*(braking?22:tune18.ThrottleRate));
                var row=tune18;
                float torque=throttle*(throttle<0?row.ReverseTorque:row.Torque)*Mathf.Clamp01(1-v/(throttle<0?row.ReverseFade:row.Fade));
                if(row.Power>0){float cap=row.Power*row.Radius[1]/(4*Mathf.Max(DrivenDrive21(v),1));torque=Mathf.Clamp(torque,-cap,cap);}
                float brake=opposite||reverseDelay>0?row.Brake*(row.AnalogBrake?Mathf.Max(p1MenuBrake,Mathf.Abs(gas)):1):gas==0?(v<.5f?row.Hold:92):0;
                if(handbrake)brake=Mathf.Max(brake,row.HandAll);
                TorqueHooks(gas,u,handbrake,ref torque,ref brake);
                TorqueDrive21(handbrake,ref torque);
                var damage=Wreck31Current;
                if(damage!=null){
                    torque*=damage.Power;
                    if(damage.Dead){throttle=0;brake=Mathf.Max(brake,420);}
                }
                BrakeDrive21(opposite&&u>0,turn,ref brake);
                if(torque>0&&row.Governor>0)torque*=Mathf.Clamp01((row.Governor-v)/.6f);
                // Stability control. The two sports cars have none in town, where they may slide on the throttle; from 60 km/h on, and
                // on loose ground, they have it like the others, or gas and a held key alone would swing the tail right out.
                float calm=row.Stability>0?row.Stability:row.Rally?0:Mathf.Lerp(40,4,drive10Wheels[2].surface==Drive10Surface.Asphalt?(v-11)/6:1);
                if(calm>0&&!handbrake)torque*=Mathf.Clamp01(1-(Mathf.Abs(Drive10Slide())-calm)/6);
                if(burnout20Mode==Burnout20Stand||burnout20Mode==Burnout20Slide){throttle=burnout20Go;braking=true;brake=0;}
                // Leave the handbrake and final crawl/gear-change hold direct.
                bool service=opposite&&!handbrake&&v>.65f;
                SetServiceSteps(service&&(vehicleNative||!Drive10On));
                for(int i=0;i<4&&!vehicleNative&&!Drive10On;i++){
                    var tire=tires[i];
                    bool front=i<2;
                    var pos=chassis.position+rot*tire.transform.localPosition;
                    var patch=town.Tile(new Vector2(pos.x,-pos.z));
                    Color32 c=patch?.At(new Vector2(pos.x,-pos.z))??default;
                    bool loose=floor==null&&!BoltwoodAt(new Vector2(pos.x,-pos.z),out _)&&LooseGround(new Vector2(pos.x,-pos.z),c);
                    var lateral=tire.sidewaysFriction;var longitudinal=tire.forwardFriction;
                    lateral.stiffness=(1-.105f*rain)*(loose?.59f:1f)*(handbrake&&!front?.29f:1f);
                    longitudinal.stiffness=(loose?.6f:1f)*(1-.12f*rain);
                    tire.sidewaysFriction=lateral;tire.forwardFriction=longitudinal;
                    float demand=brake+(handbrake&&!front?3100f:0)+(loose&&v>1?143:0);
                    tire.brakeTorque=service?ServiceTorque(tire,longitudinal,demand):demand;
                    tire.motorTorque=braking?0:torque*(front?.87f:1.13f);
                }
                chassis.AddForce(-velocity*(row.Drag*velocity.magnitude),ForceMode.Force);
                pinPedal60=handbrake||p1MenuBrake>0||damage?.Dead==true?0:gas;
                Crash8PreStep();
                if(vehicleNative)VehicleWheels(torque,brake,handbrake,service,turn);
                else if(Drive10On)Drive10Step(torque,brake,handbrake,opposite,gas,turn);
        }
        void P1FinishDrive(){
                float u=p1Along;
                Crash8PostStep();
                if(vehicleNative)Drive10Mark();
                else if(Drive10On)Drive10After();
                var p=chassis.position;var dir=chassis.rotation*Vector3.forward;
                // Standing on its nose or tail the body has no bearing of its own.
                float nose=dir.x*dir.x+dir.z*dir.z<.1f?heading:Mathf.Atan2(dir.x,dir.z);
                Vector2 candidate=new Vector2(p.x,-p.z);
                if(bailRoll70){BailCoast70(candidate,nose,u);return;}
                if(!BoltwoodStep(candidate,out var nextSite)&&!drive10OnPad){Recover();return;}
                // The streamed collision mesh supplies the road. Preserve the
                // footprint and shoreline masks for buildings and deep water.
                if(drive10OnPad){
                    // Probe test pad, above the map: no map rules.
                }else{
                    // The solver owns the hit; the map rules push out, and only
                    // a person ahead still stops the car short.
                    if(ValleyExit(candidate))return;
                    int verdict=BoltwoodAt(candidate,out _)?0:Crash8Judge(candidate,nose,u);
                    if(verdict==1)return;
                    if(verdict==2){
                        TellImpact(candidate,nose,u);
                        speed=0;ParkPhysics();Tell(Pad16Hints.Either("Reverse out or press {Recover} to return to the road","Reverse out, or use Recover on the {Wheel} wheel"),1.8f);return;
                    }
                }
                if(p.y<(BoltwoodAt(candidate,out var site)?site.Height:data.Height(candidate))-1.2f){
                    Recover();return;
                }
                boltwoodPose=nextSite;player=candidate;heading=nose;Layer();BoltwoodRemember(p.y);
                speed=Vector3.Dot(chassis.linearVelocity,dir);
                StepHooks();
        }
    }
}
