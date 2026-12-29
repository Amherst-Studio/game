using System.Diagnostics;
using UnityEngine;

namespace Amherst
{
    public enum Drive10Surface { Asphalt, Gravel, Grass, Sand, Mud }

    // Our own tyres and body over the four wheel contacts. The WheelColliders keep the contact
    // and the springs; their friction is zero and every ground force comes from here. -nodrive10
    // restores the old grip. Off in the classic image harnesses unless -drive10 is given.
    public sealed partial class Homecoming
    {
        // ---- tune by hand ----
        // The numbers of the car itself are in its row (Tune18.cs, Vehicles13/VehicleTables.cs).
        const float Drive10WetGrip=.66f;
        const float Drive10CounterFrom=4;       // degrees of slide past which the wheels lean into it
        const float Drive10LongHeight=0;        // where the drive acts above the road
        const int Drive10Substeps=8;
        // Grip across the car grows with speed, more than any road car's air gives it: a road tyre's 1 g turns a car by only
        // 16 degrees a second at 125 km/h, which feels like no steering at all. Full from 115 km/h on.
        const float drive10Fast=1.4f;
        const float Drive10Bite=.55f;
        const float Drive10TailFrom=3,Drive10TailGain=1.5f;    // degrees of slide, and lock taken back for each past them

        struct Drive10Wheel {
            public Drive10Slip slip;
            public float omega,load,fx,fy,slideSpeed,power,demand,drive,vx,vy;
            internal float peak83;
            public bool grounded;
            public Vector3 point,normal,forward,right;
            public Drive10Surface surface;
        }
        readonly Drive10Wheel[] drive10Wheels=new Drive10Wheel[4];
        readonly Drive10Pacejka drive10Tyre=new Drive10Pacejka();
        bool drive10Ready,drive10Fresh=true,drive10OnPad;
        int drive10Forced=-1;               // probe: surface override
        float drive10Wetness,drive10Best=1;   // Best: tan of the slip angle the front wheels may take on the ground under them
        long drive10Ticks,drive10Worst;int drive10Count;
        bool drive10Known;bool drive10Enabled;
        internal bool Drive10On{
            get{
                if(!drive10Known){drive10Known=true;drive10Enabled=!Valley.Has("-nodrive10");}
                return drive10Enabled;
            }
        }
        float Drive10Pressed(float v)=>tune18.Rally?1:Mathf.Lerp(1,drive10Fast,Mathf.SmoothStep(0,1,(v-12)/20));
        // How far a held key turns the wheels: to the bend the front tyres can just hold at this speed, and SteerExtra for the angle
        // they need to do it. Less, and the car runs wide with grip to spare; more, and they scrub.
        float Drive10Lock(float v){
            var row=tune18;float bend;
            if(row.Rally)bend=wheelbase*row.SteerGain/(v*v+row.SteerSoft);
            else bend=wheelbase*9.81f*row.GripY[0]*Upgrades20Grip(drive10Wheels[0].surface)*Drive10Pressed(v)*Mathf.Lerp(1,Drive10WetGrip,drive10Wetness)/Mathf.Max(1,v*v);
            float extra=vehicleNative?Mathf.Lerp(1.2f,1.4f+.078f*settingsForVehicle.highSpeed,Mathf.InverseLerp(7,23,v)):row.SteerExtra;
            return Mathf.Clamp(Mathf.Atan(bend)*Mathf.Rad2Deg+extra,row.SteerMin,row.SteerMax);
        }
        // Nobody turns the wheels further than the tyres can follow: at most Drive10Bite of their best slip angle, seen
        // from where the front axle is really going. There they already give 93 % of their grip; past it they only scrub, and the
        // car runs wide or the rear lets go first. Only the rally cars' wheels may dig into loose ground as far as the lock goes.
        float Drive10Follow(float wanted){
            if(vehicleNative||!Drive10On||wanted==0)return wanted;
            var rot=chassis.rotation;
            var going=chassis.GetPointVelocity(chassis.position+rot*new Vector3(0,0,tires[0].transform.localPosition.z));
            float ahead=Vector3.Dot(going,rot*Vector3.forward),way=Mathf.Sign(wanted);
            if(ahead<3)return wanted;
            float aside=Mathf.Max(0,way*Mathf.Atan2(Vector3.Dot(going,rot*Vector3.right),ahead)*Mathf.Rad2Deg);
            float most=aside+Mathf.Atan(drive10Best)*Mathf.Rad2Deg+20*Mathf.Clamp01((6-ahead)/3);
            float lock_=Mathf.Min(Mathf.Abs(wanted),most);
            // The rear axle has a limit too: where the tail of a street car is already out, less lock and not more.
            if(!tune18.Rally)lock_=Mathf.Max(0,lock_-Drive10TailGain*Mathf.Max(0,-way*Drive10Slide()-Drive10TailFrom));
            return way*lock_;
        }
        // Body slip angle in degrees, positive when the car slides to its right.
        float Drive10Slide(){
            var v=chassis.linearVelocity;var r=chassis.rotation;
            float f=Vector3.Dot(v,r*Vector3.forward),s=Vector3.Dot(v,r*Vector3.right);
            if(f<3)return 0;
            return Mathf.Atan2(s,f)*Mathf.Rad2Deg;
        }
        // Counter-steer help: the front wheels lean towards where the car is really going.
        void Drive10Assist(float limit){
            if(vehicleNative||!Drive10On)return;
            float slide=Drive10Slide(),over=Mathf.Abs(slide)-(tune18.Rally?8:Drive10CounterFrom);
            // Rally cars: no help while the player steers into the slide.
            if(over<=0||tune18.Rally&&rackDirection*slide<0)return;
            // The player's own correction gets the lock the slide needs.
            if(steering*slide>0)steerDegrees=steering*Mathf.Max(limit,Mathf.Min(Mathf.Abs(slide)*1.1f,32));
            float most=Mathf.Max(37,tune18.SteerMax+2);
            float counter=tune18.Counter;
            // Under power the pickup spends rear grip on drive. Let the front wheels follow the slide sooner.
            if(RallyDrive21&&tune18.Drive[0]==0&&steering*slide>0&&
                drive10Wheels[2].surface==Drive10Surface.Gravel&&drive10Wheels[3].surface==Drive10Surface.Gravel)
                counter+=.15f*Mathf.Clamp01(throttle*3);
            steerDegrees=Mathf.Clamp(steerDegrees+Mathf.Sign(slide)*Mathf.Min(over*counter*Skills16.SteerHelp,24),-most,most);
        }
        void Drive10Rest(){
            VehicleFit();
            drive10Fresh=true;
            for(int i=0;i<4;i++)drive10Wheels[i]=default;
        }
        void Drive10Grip(Drive10Surface surface,float wet,out float grip,out float peak,out float shape,out float rolling){
            peak=1;shape=tune18.Shape;
            switch(surface){
                case Drive10Surface.Gravel:grip=Mathf.Lerp(.66f,.6f,wet);peak=2.2f;shape=1.22f;rolling=.035f;break;
                case Drive10Surface.Grass:grip=Mathf.Lerp(.56f,.42f,wet);peak=1.9f;shape=1.26f;rolling=.06f;break;
                case Drive10Surface.Sand:grip=.55f;peak=2.4f;shape=1.15f;rolling=.11f;break;
                case Drive10Surface.Mud:grip=Mathf.Lerp(.52f,.4f,wet);peak=3;shape=1.6f;rolling=.07f;break;
                default:grip=Mathf.Lerp(1,Drive10WetGrip,wet);rolling=.013f;break;
            }
        }
        Drive10Surface Drive10Under(Vector3 at,bool own79=true){
            if(drive10Forced>=0)return (Drive10Surface)drive10Forced;
            if(drive10OnPad)return Drive10Surface.Asphalt;
            if(own79&&floor!=null)return Drive10Surface.Asphalt;
            if(UnderDrive21(at,out var stage))return stage;
            var p=new Vector2(at.x,-at.z);
            var patch=town.Tile(p);Color32 c=patch?.At(p)??default;
            if(patch!=null&&RuralGround.IsLoose(patch,p-WorldData.Origin(patch.cell)))return Drive10Surface.Gravel;
            if(!LooseGround(p,c))return Drive10Surface.Asphalt;
            var kind=GroundKind(p,false);
            return kind==Valley.Ground.Sand?Drive10Surface.Sand:kind==Valley.Ground.Dirt||c.r>c.g?Drive10Surface.Gravel:Drive10Surface.Grass;
        }
        void Drive10Prepare(){
            drive10Ready=true;
            for(int i=0;i<4;i++){
                var f=tires[i].forwardFriction;f.stiffness=0;tires[i].forwardFriction=f;
                var s=tires[i].sidewaysFriction;s.stiffness=0;tires[i].sidewaysFriction=s;
            }
            UnityEngine.Debug.Log("AMHERST drive10 ready: own combined-slip tyres, 4 contacts, "+Drive10Substeps+" substeps");
        }
        float Drive10Travel(WheelCollider tire,in WheelHit hit){
            // Compression from full droop, metres.
            var local=Quaternion.Inverse(chassis.rotation)*(hit.point-chassis.position);
            float ext=(tire.transform.localPosition.y-local.y-tire.radius)/tire.suspensionDistance;
            return (1-Mathf.Clamp01(ext))*tire.suspensionDistance;
        }
        // Before physics, every 10 ms step: find the contacts and apply the ground forces.
        void Drive10Step(float torque,float brake,bool handbrake,bool opposite,float gas,float turn){
            long began=Stopwatch.GetTimestamp();
            var row=tune18;
            if(!drive10Ready)Drive10Prepare();
            var rot=chassis.rotation;
            Vector3 up=rot*Vector3.up,ahead=rot*Vector3.forward,velocity=chassis.linearVelocity;
            float u=Vector3.Dot(velocity,ahead);
            drive10Wetness=Mathf.Clamp01(Mathf.Max(rain,Valley.Wet));
            float kicked=crash8Hot>1.7f&&crash8LastDv>3?.55f:1;
            chassis.angularDamping=Mathf.Min(chassis.angularDamping,row.SpinDamping);
            float pressed=Drive10Pressed(Mathf.Abs(u));
            // The extra pull acts at the height of the weight, so it does not tip tall cars over.
            float sideHeight=row.Com.Y-(row.Com.Y-row.LatHeight)/pressed;
            // Contacts and anti-roll bars.
            WheelHit h0=default,h1=default,h2=default,h3=default;
            bool g0=tires[0].GetGroundHit(out h0),g1=tires[1].GetGroundHit(out h1),g2=tires[2].GetGroundHit(out h2),g3=tires[3].GetGroundHit(out h3);
            float barFront=g0&&g1?(Drive10Travel(tires[0],in h0)-Drive10Travel(tires[1],in h1))*row.Bar[0]:0;
            float barRear=g2&&g3?(Drive10Travel(tires[2],in h2)-Drive10Travel(tires[3],in h3))*row.Bar[1]:0;
            var damage=Wreck31Current;
            DiffsDrive21(torque,handbrake);
            // Off the pedals only the engine slows the car, and it does so through the wheels it drives.
            bool coasting=gas==0&&!handbrake&&!opposite&&!row.Rally&&Mathf.Abs(u)>=.5f;
            float rolls=(row.BrakeShare[0]+row.BrakeShare[1])/(row.Drive[0]+row.Drive[1]);
            for(int i=0;i<4;i++){
                var tire=tires[i];
                ref var w=ref drive10Wheels[i];
                bool front=i<2;
                var hit=i==0?h0:i==1?h1:i==2?h2:h3;
                bool grounded=i==0?g0:i==1?g1:i==2?g2:g3;
                float bar=(front?barFront:barRear)*(i%2==0?1:-1);
                bar+=BumpDrive21(i,tire,in hit,grounded);
                // Rubber before the end of the travel. Unity's own hard stop holds the car up, but its force is not in hit.force:
                // a wheel standing on it had less grip than its load gives.
                float deep=grounded&&!row.Rally?.05f-tire.suspensionDistance+Drive10Travel(tire,in hit):0;
                if(deep>0)bar+=row.Spring[i>>1]*row.StopRate*deep*deep/.05f;
                if(bar!=0)chassis.AddForceAtPosition(up*bar,chassis.position+rot*tire.transform.localPosition);
                float bend=damage?.wheel[i]??0;
                bool rim=bend>=1;
                float radius=tire.radius;
                var turned=rot*Quaternion.Euler(0,tire.steerAngle+Deform124Toe(bend,i),0)*Vector3.forward;
                if(drive10Fresh)w.omega=Vector3.Dot(velocity,turned)/radius;
                // Drive, brake and aids for this wheel.
                float drive=braking?0:torque*ShareDrive21(i>>1);
                float demand=brake*(coasting?row.Drive[i>>1]*rolls:row.BrakeShare[i>>1]);
                WheelDrive21(i,ref drive,ref demand);
                if(handbrake){
                    if(row.Hand[i>>1]>0)demand+=row.Hand[i>>1];
                    else if(!opposite&&Mathf.Abs(u)>1)demand=0;   // only the rears lock
                }
                HeldDrive21(ref drive,ref demand);
                if(burnout20Mode!=0)Burnout20Wheel(i,radius,u,w.omega,ref drive,ref demand);
                float inertia=.5f*tire.mass*radius*radius+row.AxleInertia[i>>1];
                w.drive=drive;w.demand=demand;w.grounded=grounded;
                if(!grounded){
                    w.omega+=.01f*drive/inertia;
                    float dry=.01f*demand/inertia;
                    w.omega=Mathf.Abs(w.omega)<=dry?0:w.omega-Mathf.Sign(w.omega)*dry;
                    w.omega=Mathf.Clamp(w.omega,-180,180);
                    w.slip=default;w.load=w.fx=w.fy=w.slideSpeed=w.power=0;
                    continue;
                }
                // Unity gives the contact as it was before the last step. The car has rolled on since, .3 m at 110 km/h: forces put
                // on the old place act behind the wheels, which pushed every car straight on, more the faster it went.
                var contact=hit.point+Vector3.ProjectOnPlane(chassis.GetPointVelocity(hit.point),hit.normal)*Step;
                w.point=contact;w.normal=hit.normal;
                var forward=Vector3.ProjectOnPlane(turned,hit.normal).normalized;
                var right=Vector3.Cross(hit.normal,forward);
                w.forward=forward;w.right=right;
                float now=Mathf.Clamp(hit.force+bar,0,row.LoadMax);
                w.load=w.load<=0?now:Mathf.Lerp(w.load,now,.6f);
                var under=chassis.GetPointVelocity(contact);
                if(hit.collider.attachedRigidbody!=null)under-=hit.collider.attachedRigidbody.GetPointVelocity(contact);
                w.surface=Drive10Under(contact);
                Drive10Grip(w.surface,drive10Wetness,out float grip,out float peak,out float shape,out float rolling);
                TyreDrive21(i,in w,ref grip,ref peak,ref shape,ref rolling,out float plough,out bool knob,out float tail);
                grip*=Upgrades20Grip(w.surface);             // the tyres bought in the shop
                if(rim){grip*=.36f;rolling*=6;}
                else if(bend>0){
                    grip*=1-.2f*bend;
                    // The tire rubs harder as the arch closes in on it.
                    rolling+=.04f*bend*bend;
                }
                float loaded=grip*Mathf.Clamp(1-row.LoadFall*(w.load/row.LoadRef[i>>1]-1),.75f,1.15f);
                var patch=new Drive10Patch{
                    vx=Vector3.Dot(under,forward),vy=Vector3.Dot(under,right),radius=radius,load=w.load,
                    muX=loaded*row.GripX*Upgrades20Bite,muY=loaded*(front||row.LooseRear<=0||w.surface==Drive10Surface.Asphalt?row.GripY[i>>1]:row.LooseRear)*kicked*pressed,
                    peakX=row.PeakX*peak,peakY=row.PeakY*peak,shape=shape,knob=knob,tail=tail};
                w.peak83=peak;
                float allowed=(Mathf.Abs(turn)>.5f&&gas>0?row.Traction[1]:row.Traction[0])*peak;
                bool locking=handbrake&&row.Hand[i>>1]>0;
                // ABS lets the rear wheels go at half the slip of the front ones, and the front ones sooner the more they are turned:
                // braking in a bend the rear keeps the car from coming round and the front can still steer.
                float locks=row.Abs*peak*(front?1-.4f*Mathf.Abs(steering):.5f);
                float sumX=0,sumY=0,dt=Step/Drive10Substeps;
                for(int k=0;k<Drive10Substeps;k++){
                    patch.omega=w.omega;
                    drive10Tyre.Force(in patch,ref w.slip,dt,out float fx,out float fy);
                    sumX+=fx;sumY+=fy;
                    float engine=w.drive;
                    // Traction control: ease off a spinning wheel.
                    if(engine!=0&&!handbrake&&row.TractionControl&&burnout20Mode==0){
                        float spin=w.slip.x*Mathf.Sign(engine);
                        if(spin>allowed)engine*=Mathf.Clamp01(1-(spin-allowed)/.12f);
                    }
                    w.omega+=dt*(engine-radius*fx)/inertia;
                    float hold=w.demand;
                    // ABS: let a wheel that is about to lock roll again.
                    if(!locking&&hold>200&&Mathf.Abs(patch.vx)>2.5f&&row.Abs>0&&w.slip.x*Mathf.Sign(patch.vx)<-locks)hold=0;
                    float stop=dt*hold/inertia;
                    w.omega=Mathf.Abs(w.omega)<=stop?0:w.omega-Mathf.Sign(w.omega)*stop;
                }
                w.fx=sumX/Drive10Substeps;w.fy=sumY/Drive10Substeps;
                w.vx=patch.vx;w.vy=patch.vy;
                // A tyre that brakes or pulls as well needs more angle for the same hold to the side.
                if(front)drive10Best=Mathf.MoveTowards(drive10Best,!row.Rally||w.surface==Drive10Surface.Asphalt?
                    patch.peakY*Mathf.Lerp(Drive10Bite,1,Mathf.Abs(w.slip.x)/patch.peakX):1,Step);
                float slip=w.omega*radius-patch.vx;
                w.slideSpeed=Mathf.Sqrt(slip*slip+patch.vy*patch.vy);
                w.power=Mathf.Sqrt(w.fx*w.fx+w.fy*w.fy)*w.slideSpeed;
                float resist=rolling*w.load*Mathf.Clamp(patch.vx,-1,1);
                float along=w.fx-resist,across=w.fy;
                if(burnout20Mode!=0)Burnout20Force(i,turn,ref along,ref across);
#if AMHERST_TESTS
                Dirt29.Wheel(velocity,forward,right,along,across,0);
#endif
                chassis.AddForceAtPosition(forward*along,contact+up*Drive10LongHeight);
                chassis.AddForceAtPosition(right*across,contact+up*sideHeight);
                if(plough>0)PloughDrive21(plough,in w,radius,forward,right,contact,row.LatHeight);
                if(hit.collider.attachedRigidbody!=null&&!hit.collider.attachedRigidbody.isKinematic)
                    hit.collider.attachedRigidbody.AddForceAtPosition(-(forward*along+right*across),contact);
            }
            drive10Fresh=false;
            if(burnout20Mode!=0)Burnout20Body(turn,u);
            ContactsDrive21();
            // The wheels turn as this model says: no torque inside the collider.
            for(int i=0;i<4;i++){
                // A wheel with exactly no torque gets PhysX's "sticky tyre" hold, which pins the car whatever
                // the friction is set to. A hair of torque keeps it off.
                tires[i].motorTorque=.001f;tires[i].brakeTorque=0;
                tires[i].rotationSpeed=drive10Wheels[i].omega*Mathf.Rad2Deg;
            }
            // Catching a slide.
            float slide=Mathf.Abs(Drive10Slide());
            if(!handbrake&&slide>row.CatchFrom&&(g0||g1||g2||g3)){
                float yaw=chassis.angularVelocity.y;
                float k=(turn==0?row.Catch*Mathf.Clamp01((slide-row.CatchFrom)/10):0)+row.Spin*Mathf.Clamp01((slide-row.SpinFrom)/15);
                if(k>0&&kicked>=1)chassis.AddTorque(Vector3.up*(-yaw*k),ForceMode.Acceleration);
            }
            long spent=Stopwatch.GetTimestamp()-began;
            drive10Ticks+=spent;drive10Count++;if(drive10Count>5&&spent>drive10Worst)drive10Worst=spent;
        }
        // After physics: what each wheel was given, for the tests and the gearbox probe.
        void Drive10After(){
            for(int i=0;i<4;i++){
                tires[i].motorTorque=drive10Wheels[i].drive;
                tires[i].brakeTorque=drive10Wheels[i].demand;
            }
            Drive10Mark();
        }
    }
}
