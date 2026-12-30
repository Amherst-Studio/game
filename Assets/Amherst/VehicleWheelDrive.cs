using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int vehicleKey=int.MinValue;
        bool vehicleNative;
        VehicleHandling.Settings settingsForVehicle;
        float vehicleSlide;
        CollisionDetectionMode? vehiclePreviousCollision;
        public VehicleHandling.Profile HandlingProfile {get;private set;}
        public bool UsingNativeWheels=>vehicleNative;

        // Never edit cached VehicleTable rows or their shared rack arrays.
        void VehicleFit(){
            vehicleSlide=0;
            if(vehicleKey==tune18Key)return;
            vehicleKey=tune18Key;
            bool registered=VehicleHandling.TryGet(vehicleKey,out var profile);
            if(vehicleNative!=registered){
                drive10Ready=false;
                VehicleRestoreCollision();
            }
            vehicleNative=registered;
            if(!registered)return;
            HandlingProfile=profile;
            settingsForVehicle=VehicleHandling.Defaults(profile);
            VehicleApplyBuild();
        }
        partial void VehicleApplyBuild();

        public void ApplyHandling(VehicleHandling handling){
            if(!vehicleNative)return;
            HandlingProfile=handling.profile;
            settingsForVehicle=handling.Active;
        }
        void VehicleRestoreCollision(){
            if(!vehiclePreviousCollision.HasValue)return;
            chassis.collisionDetectionMode=vehiclePreviousCollision.Value;
            vehiclePreviousCollision=null;
        }

        // The existing drivetrain supplies torque, damage, throttle, brake
        // demand and Ackermann steering. PhysX alone supplies the tire forces.
        void VehicleWheels(float torque,float brake,bool hand,bool service,float turn){
            var row=tune18;
            if(!vehiclePreviousCollision.HasValue)vehiclePreviousCollision=chassis.collisionDetectionMode;
            if(chassis.collisionDetectionMode!=CollisionDetectionMode.ContinuousDynamic)
                chassis.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            drive10Ready=true;
            var settings=settingsForVehicle;
            float v=Mathf.Max(0,p1Along);
            float slip=Drive10Slide();
            float drift=settings.drift*.01f;
            float corner=Mathf.InverseLerp(.35f,1,Mathf.Abs(steering))*Mathf.InverseLerp(5,16,v);
            float release=hand?1:corner*drift*drift;
            vehicleSlide=Mathf.MoveTowards(vehicleSlide,release,Step*(release>vehicleSlide?6:.6f+.06f*settings.recovery));
            float lateral=.74f+settings.grip*.009f;
            float surfaceGrip=0;
            int contacts=0;
            // Use the previous complete contact set for differential speed differences.
            DiffsDrive21(torque,hand);
            for(int i=0;i<4;i++){
                var wheel=tires[i];
                int axle=i>>1;
                bool touching=wheel.GetGroundHit(out var hit);
                // A bridge or an airborne wheel can skip the stage lookup.
                underDrive21=default;
                var surface=touching?Drive10Under(hit.point):Drive10Surface.Asphalt;
                // Use the measured WheelCollider contact for sound, skid
                // marks, spray, wheel animation and the gearbox.
                ref var w=ref drive10Wheels[i];
                w=default;
                w.surface=surface;
                w.omega=wheel.rpm*(2*Mathf.PI/60);
                w.grounded=touching;
                float tyreGrip=Upgrades20Grip(surface);
                var damage=Wreck31Current;
                if(damage!=null)tyreGrip*=damage.wheel[i]>=1?.36f:1-.2f*damage.wheel[i];
                float rear=1-vehicleSlide*(.36f+.36f*drift);
                float grip=NativeTyreSurface.Apply(wheel,surface,drive10Wetness,tyreGrip,
                    .9f+settings.grip*.0075f,lateral*(axle==0?1:rear),row.GripY[axle]);
                var forward=wheel.forwardFriction;
                if(touching){
                    contacts++;
                    surfaceGrip+=grip;
                    w.point=hit.point;w.normal=hit.normal;
                    w.forward=hit.forwardDir;w.right=hit.sidewaysDir;
                    w.load=hit.force;
                    w.peak83=forward.extremumSlip/.24f;
                    var velocity=chassis.GetPointVelocity(hit.point);
                    w.vx=Vector3.Dot(velocity,w.forward);
                    w.vy=Vector3.Dot(velocity,w.right);
                    w.slip.x=-hit.forwardSlip*row.PeakX/.24f;
                    w.slip.y=hit.sidewaysSlip*row.PeakY/.18f;
                    w.slideSpeed=new Vector2(w.vx-w.omega*wheel.radius,w.vy).magnitude;
                    w.power=w.slideSpeed*w.load*Mathf.Clamp01(Mathf.Abs(hit.forwardSlip)+Mathf.Abs(hit.sidewaysSlip));
                }
                // Stage classification above populates underDrive21. Consume it once,
                // including the worn line, using the same soil data as the rally events.
                if(touching&&(RallyDrive21||underDrive21.soil!=Rally21Soil.None)){
                    float soilGrip=grip/Mathf.Max(.001f,tyreGrip),peak=1,shape=1,rolling=0;
                    TyreDrive21(i,in w,ref soilGrip,ref peak,ref shape,ref rolling,
                        out float plough,out _,out float tail);
                    // Absolute Unity curves: no stiffness accumulation or second tyre solver.
                    var fx=wheel.forwardFriction;var fy=wheel.sidewaysFriction;
                    fx.extremumSlip=.24f*peak;fx.asymptoteSlip=.76f*peak;
                    fy.extremumSlip=.18f*peak;fy.asymptoteSlip=.60f*peak;
                    fx.stiffness=soilGrip*tyreGrip*(.9f+settings.grip*.0075f);
                    fy.stiffness=soilGrip*tyreGrip*lateral*(axle==0?1:rear);
                    fy.asymptoteValue=fy.extremumValue*Mathf.Clamp01(1-tail);
                    wheel.forwardFriction=forward=fx;wheel.sidewaysFriction=fy;
                    w.peak83=peak;
                    surfaceGrip+=soilGrip*tyreGrip-grip;
                    chassis.AddForceAtPosition(-w.forward*(rolling*w.load*Mathf.Clamp(w.vx,-1,1)),w.point);
                    if(plough>0)PloughDrive21(plough,in w,wheel.radius,w.forward,w.right,w.point,row.LatHeight);
                }else groundDrive21[i]=default;
                if(touching&&damage!=null&&damage.wheel[i]>0){
                    float bend=damage.wheel[i];
                    Drive10Grip(surface,drive10Wetness,out _,out _,out _,out float baseRoll);
                    float extra=bend>=1?baseRoll*5f:.04f*bend*bend;
                    chassis.AddForceAtPosition(-w.forward*(extra*Mathf.Min(w.load,row.LoadMax)*Mathf.Clamp(w.vx,-1,1)),w.point);
                }
                float bump=BumpDrive21(i,wheel,in hit,touching);
                if(bump>0)chassis.AddForceAtPosition(chassis.rotation*Vector3.up*bump,wheel.transform.position);
                float motor=braking?0:torque*ShareDrive21(axle);
                if(touching&&burnout20Mode==0&&row.TractionControl&&motor>0&&hit.forwardSlip<-.1f){
                    float capacity=hit.force*wheel.radius*forward.extremumValue*forward.stiffness;
                    motor=Mathf.Min(motor,Mathf.Max(0,capacity));
                }
                float demand=brake*row.BrakeShare[axle]+(hand?row.Hand[axle]:0);
                if(RallyDrive21){
                    WheelDrive21(i,ref motor,ref demand);
                    if(hand&&row.Hand[axle]<=0&&!service&&Mathf.Abs(p1Along)>1)demand=0;
                }
                if(service)demand=ServiceTorque(wheel,forward,demand);
                if(burnout20Mode!=0)Burnout20Wheel(i,wheel.radius,p1Along,w.omega,ref motor,ref demand);
                // Countdown hold must be last, including during a burnout.
                if(motoring)HeldDrive21(ref motor,ref demand);
                w.drive=wheel.motorTorque=motor;
                w.demand=wheel.brakeTorque=demand;
            }
            if(motoring)ContactsDrive21();
            if(burnout20Mode!=0)Burnout20Body(turn,p1Along);
            if(contacts<3||v<3||hand)return;
            var up=chassis.rotation*Vector3.up;
            float spin=Vector3.Dot(chassis.angularVelocity,up);
            float limit=9.81f*lateral*(surfaceGrip/contacts)*1.08f/v;
            float target=Mathf.Clamp(v*Mathf.Tan(steerDegrees*Mathf.Deg2Rad)/wheelbase,-limit,limit);
            float assist=(target-spin)*settings.yaw*.065f;
            // Only correct excess sideslip, leaving the normal cornering angle free.
            float excess=slip-Mathf.Clamp(slip,-3,3);
            float catchSlide=excess*Mathf.Deg2Rad*settings.stability*.23f;
            float damping=steering==0?-spin*settings.stability*.045f:0;
            float correction=Mathf.Clamp(assist+catchSlide+damping,-2.8f,2.8f);
            chassis.AddTorque(up*(correction*Mathf.InverseLerp(3,10,v)),ForceMode.Acceleration);
        }
    }
}
