using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int vehicleKey=int.MinValue;
        VehicleHandling.Settings settingsForVehicle;
        CollisionDetectionMode? vehiclePreviousCollision;
        public VehicleHandling.Profile HandlingProfile {get;private set;}
        public bool UsingNativeWheels=>vehicleKey==tune18Key&&vehicleKey!=int.MinValue&&tires[0]!=null;

        // Never edit cached VehicleTable rows or their shared rack arrays.
        void VehicleFit(){
            if(vehicleKey==tune18Key)return;
            vehicleKey=tune18Key;
            // A missing registration never selects a different physics implementation.
            if(!VehicleHandling.TryGet(vehicleKey,out var profile))profile=VehicleHandling.Profile.Arcade;
            HandlingProfile=profile;
            settingsForVehicle=VehicleHandling.Defaults(profile);
            VehicleApplyBuild();
        }
        partial void VehicleApplyBuild();

        public void ApplyHandling(VehicleHandling handling){
            if(!UsingNativeWheels)return;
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
        void VehicleWheels(float torque,float brake,bool hand,bool service){
            var row=tune18;
            if(!vehiclePreviousCollision.HasValue)vehiclePreviousCollision=chassis.collisionDetectionMode;
            if(chassis.collisionDetectionMode!=CollisionDetectionMode.ContinuousDynamic)
                chassis.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            drive10Ready=true;
            var settings=settingsForVehicle;
            // At the Arcade default the forward peak is the tire's rated dry grip.
            float lateral=.80f+settings.grip*.002f;
            float forwardScale=.80f+settings.grip*.0025f;
            // Use the previous complete contact set for differential speed differences.
            DiffsDrive21(torque,hand);
            bool held=motoring&&Rally21.Held;
            GridHold21(held);
            float rated=row.RearDriveLoad*row.RearDriveLoad;
            float share=HandlingProfile==VehicleHandling.Profile.Simulation?.65f:
                HandlingProfile==VehicleHandling.Profile.Street?.8f:1f;
            float powerScale=share*Mathf.Lerp(1,.4f,drive10Wetness);
            float lockedGrip=0;
            if(hand){
                // Rear load times wheelbase is weight times the distance to the front axle.
                // Keep more bite on cars that rotate easily under that load.
                float arm=(row.Sockets[0].Z+row.Sockets[1].Z)*.5f-row.Com.Z;
                lockedGrip=Mathf.Clamp(.78f*row.Mass*arm/row.Inertia.Y-.09f,.26f,.63f);
                if(HandlingProfile==VehicleHandling.Profile.Simulation)lockedGrip+=.11f;
                else if(HandlingProfile==VehicleHandling.Profile.Street)lockedGrip+=.06f;
            }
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
                // Pair the last delivered torque with the contact and curve it used.
                float driveUse=0;
                if(axle==1&&touching&&surface==Drive10Surface.Asphalt&&w.grounded&&w.surface==surface&&
                    !held&&!braking&&burnout20Mode==0&&torque>0&&w.drive>0&&rated>0&&hit.force>0){
                    var curve=wheel.forwardFriction;
                    float capacity=hit.force*wheel.radius*curve.extremumValue*curve.stiffness;
                    float use=Mathf.Clamp01(w.drive/Mathf.Max(1,capacity));
                    // Leave the rolling peak alone at light loads. Save some grip for actual slip.
                    float spent=1-Mathf.Sqrt(1-use*use);
                    float rolling=Mathf.InverseLerp(.12f*rated,.34f*rated,spent);
                    float skid=Mathf.InverseLerp(curve.extremumSlip,2*curve.extremumSlip,Mathf.Abs(hit.forwardSlip));
                    driveUse=(Mathf.SmoothStep(0,.70f,rolling)+.10f*skid)*powerScale;
                }
                float heat=w.heat491;
                w=default;
                w.surface=surface;
                w.omega=wheel.rpm*(2*Mathf.PI/60);
                w.grounded=touching;
                float tyreGrip=Upgrades20Grip(surface);
                var damage=Wreck31Current;
                if(damage!=null)tyreGrip*=damage.wheel[i]>=1?.36f:1-.2f*damage.wheel[i];
                // A handbrake pull only spends side grip once this tire starts to skid.
                float lockup=hand&&axle==1&&touching?Mathf.InverseLerp(.24f,.76f,Mathf.Abs(hit.forwardSlip)):0;
                bool overlap=burnout20Mode!=0&&!braking&&!held&&Burnout20Driven(i);
                float longitudinal=forwardScale*(overlap?.6f:1);
                // A lightly loaded holding axle must be able to anchor the car.
                if(overlap&&burnout20Mode==Burnout20Stand)
                    longitudinal*=Mathf.Clamp(row.LoadRef[1-axle]/row.LoadRef[axle],.6f,1);
                float side=overlap&&touching?Mathf.Lerp(lateral,.3f,Mathf.InverseLerp(.24f,.76f,-hit.forwardSlip)):lateral;
                float grip=NativeTyreSurface.Apply(wheel,surface,drive10Wetness,tyreGrip,
                    longitudinal,side,row,axle,driveUse,lockup,lockedGrip,out float forwardPeak,out float sidePeak);
                var forward=wheel.forwardFriction;
                if(touching){
                    w.point=hit.point;w.normal=hit.normal;
                    w.forward=hit.forwardDir;w.right=hit.sidewaysDir;
                    w.load=hit.force;
                    w.peak83=forward.extremumSlip/forwardPeak;
                    var velocity=chassis.GetPointVelocity(hit.point);
                    w.vx=Vector3.Dot(velocity,w.forward);
                    w.vy=Vector3.Dot(velocity,w.right);
                    w.slip.x=-hit.forwardSlip*row.PeakX/forwardPeak;
                    w.slip.y=hit.sidewaysSlip*row.PeakY/.18f;
                    w.slideSpeed=new Vector2(w.vx-w.omega*wheel.radius,w.vy).magnitude;
                    w.power=w.slideSpeed*w.load*Mathf.Clamp01(Mathf.Abs(hit.forwardSlip)+Mathf.Abs(hit.sidewaysSlip));
                    if(surface==Drive10Surface.Asphalt)Rubber491(ref w,heat,drive10Wetness);
                }
                // Stage classification above populates underDrive21. Consume it once,
                // including the worn line, using the same soil data as the rally events.
                if(touching&&(RallyDrive21||underDrive21.soil!=Rally21Soil.None)){
                    float soilGrip=grip/Mathf.Max(.001f,tyreGrip),peak=1,shape=1,rolling=0;
                    TyreDrive21(i,in w,ref soilGrip,ref peak,ref shape,ref rolling,
                        out float plough,out _,out float tail);
                    // Absolute Unity curves: no stiffness accumulation or second tyre solver.
                    var fx=wheel.forwardFriction;var fy=wheel.sidewaysFriction;
                    fx.extremumSlip=forwardPeak*peak;fx.asymptoteSlip=.76f*peak;
                    fy.extremumSlip=sidePeak*peak;fy.asymptoteSlip=.60f*peak;
                    fx.stiffness=soilGrip*tyreGrip*longitudinal;
                    fy.stiffness=soilGrip*tyreGrip*side;
                    if(surface!=Drive10Surface.Asphalt)fy.asymptoteValue=fy.extremumValue*Mathf.Clamp01(1-tail);
                    wheel.forwardFriction=forward=fx;wheel.sidewaysFriction=fy;
                    w.peak83=peak;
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
                    // A spinning tire can carry less torque past the grip peak.
                    float spin=Mathf.InverseLerp(forward.extremumSlip,forward.asymptoteSlip,-hit.forwardSlip);
                    float limit=Mathf.Lerp(forward.extremumValue,forward.asymptoteValue,spin);
                    float capacity=hit.force*wheel.radius*limit*forward.stiffness;
                    // Let rear drive reach the asphalt peak before traction control takes up the excess.
                    float control=surface==Drive10Surface.Asphalt&&row.Layout==AxleDrive.RWD
                        ?Mathf.InverseLerp(forward.extremumSlip,1.3f*forward.extremumSlip,-hit.forwardSlip):1;
                    motor=Mathf.Lerp(motor,Mathf.Min(motor,Mathf.Max(0,capacity)),control);
                }
                float demand=brake*row.BrakeShare[axle]+(hand?row.Hand[axle]:0);
                WheelDrive21(i,ref motor,ref demand);
                if(RallyDrive21&&hand&&row.Hand[axle]<=0&&!service&&Mathf.Abs(p1Along)>1)demand=0;
                if(service)demand=touching?ServiceTorque(wheel,in hit,forward,demand):0;
                if(burnout20Mode!=0)demand=Burnout20Brake(i,demand);
                // Countdown hold must be last, including during a burnout.
                if(held){motor=0;demand=row.Brake*2;}
                w.drive=wheel.motorTorque=motor;
                w.demand=wheel.brakeTorque=demand;
            }
            if(motoring)ContactsDrive21();
        }
    }
}
