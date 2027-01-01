using UnityEngine;

namespace Amherst
{
    // One row of numbers per vehicle (Vehicles13/VehicleTables.cs, written from the workspace's
    // town/vehicles/specs.json) for the one set of driving code in Handling.cs, Drive10.cs and
    // Drivetrain.cs. A car taken in the street drives by the row of its own kind, on wheels where
    // its own model has them; before, it drove as the player's car in another coat.
    public sealed partial class Homecoming
    {
        VehicleTable tune18=VehicleTables.Coupe;
        int tune18Key=int.MinValue;              // -1 coupe, -2 GT, 0 and up: a street body (Cars18.cs)
        GearSet tune18Gears;
        static VehicleTable[] tune18Street;
        // In the order of Cars18.
        static readonly VehicleTable[] tune18Kind={VehicleTables.Sedan,VehicleTables.Wagon,VehicleTables.Hatchback,VehicleTables.Pickup,
            VehicleTables.Muscle,VehicleTables.Suv,VehicleTables.Van,VehicleTables.Taxi,VehicleTables.Police,
            VehicleTables.Sedan,VehicleTables.Ambulance,VehicleTables.Ambulance,VehicleTables.Sedan3,
            Rally21Rows.Pippin,Rally21Rows.Vetta,Rally21Rows.Quabbin,
            VehicleTables.Juniper124,VehicleTables.Granite124,VehicleTables.Orchard124};
        static Vector3 Tune18V(Vec v)=>new Vector3(v.X,v.Y,v.Z);

        // The kind's row, with the axles and wheels of the street body itself.
        VehicleTable Tune18Row(int shape){
            if(Rally21.On&&Rally21.Is(shape))return RowDrive21(shape);
            tune18Street??=new VehicleTable[tune18Kind.Length];
            shape%=tune18Kind.Length;
            if(tune18Street[shape]!=null)return tune18Street[shape];
            var kind=tune18Kind[shape];var row=kind.Copy();
            var axle=town.Axles18(shape);            // radius, half track, front, back
            row.Name="street "+shape+" ("+kind.Name+")";
            row.Radius=new[]{axle.x,axle.x};
            row.Sockets=new Vec[4];
            for(int i=0;i<4;i++)row.Sockets[i]=new Vec((i%2==0?1:-1)*axle.y,axle.x,i<2?axle.z:axle.w);
            // The weight sits between the axles in the same proportion as in the kind.
            float share=Mathf.InverseLerp(kind.Sockets[2].Z,kind.Sockets[0].Z,kind.Com.Z);
            // At 2 g, leave about a quarter of the half-track for spring travel and body lean.
            float height=Mathf.Min(kind.Com.Y,kind.StrutHeight+.37f*axle.y);
            row.Com=new Vec(0,height,Mathf.Lerp(axle.w,axle.z,share));
            return tune18Street[shape]=row;
        }
        // The driver's place in each street body, from the model's own data: hips, middle and radius of the
        // steering wheel, floor under the pedals, and how high the eyes may be under the roof.
        bool Taken18=>(street13Other||MissionBus56)?!walking||bailRoll70&&!coop29Away:FleetOwn78;
        // A street car taken in the middle of the job is not the bus that waits for them.
        int DrivenShape56=>MissionBus56&&!street13Other?missions13LoanShape:street13Other?street13Type:OwnShape78;
        Cars18Body Body18=>Cars18.Body(DrivenShape56);
        float Floor18=>Body18.floor;
        float Eye18=>Body18.roofInside-.10f;
        void Cabin18(out Vector3 pelvis,out Vector3 wheel,out float radius,out float scale){
            var b=Body18;
            pelvis=b.Seat+new Vector3(0,.11f,-.04f);wheel=b.Wheel;radius=b.wheelSize;scale=.90f;
        }
        // Room between the seat and the lining differs a lot from car to car: lean back where it is short, and what is
        // still missing the figure sits lower. Otherwise the head stands out of the roof.
        float Lean18=>Mathf.Clamp((.80f-(Body18.roofInside-Body18.Seat.y))*40,0,6);
        float seatDrop18;
        static float Over18(CastRig rig,Vector3 origin,Vector3 up,float crown,float roof)=>
            Mathf.Max(0,Vector3.Dot(rig.head.position-origin,up)+crown-(roof-.03f));
        // Fit the chassis to the car about to be driven. Cheap when nothing changed.
        // Fit once: steer30 stock geometry and spring rest -> shop mass/inertia, power, brakes,
        // shifts and springs -> chassis, lowered/raised mounts and gear set. Rally loans stay stock.
        // Each step the shared rack and drivetrain request steer and axle torque.
        // WheelColliders supply the contact forces and slip on every surface.
        // BodySway and Motion18 draw roll from this same fitted row after physics.
        void Tune18Fit(){
            int key=Taken18?DrivenShape56%tune18Kind.Length:FleetOwn78?OwnShape78:touring?-1:-2;
            int rare78=street13Other&&!walking?RareModel78(street13Type,street13Paint):-1;
            if(rare78>=0)
                key=-1-rare78;
            KeyDrive21(ref key);
            if(key==tune18Key||chassis==null)return;
            tune18Key=key;
            var row=tune18=Upgrades20Row(key==-1?VehicleTables.Coupe:key==-2?VehicleTables.Roadster:Tune18Row(key));
            chassis.mass=row.Mass;chassis.linearDamping=row.Damping;
            Tune18Weigh();
            // A lift moves the wheel mounts down. Keep the force point the same distance below the mass.
            float lift=Upgrades20Lift;
            for(int i=0;i<4;i++){
                int a=i>>1;var w=tires[i];
                w.transform.localPosition=Tune18Hub(key,i)+Vector3.up*(Tune18Hang(a)-lift);
                w.radius=row.Radius[a];w.mass=row.WheelMass[a];
                w.suspensionDistance=row.Travel[a];w.forceAppPointDistance=row.StrutHeight+Mathf.Max(0,lift);
                w.suspensionSpring=new JointSpring{spring=row.Spring[a],damper=row.Damper[a],targetPosition=row.Rest[a]};
            }
            tune18Gears=key==-1?Upgrades20Box(coupeGears):key==-2?Upgrades20Box(gtGears):StreetGears491(row);
            Drive10Rest();
        }
        static GearSet StreetGears491(VehicleTable row)=>new GearSet{
            idle=row.Idle,redline=row.Redline,cruiseUp=row.CruiseUp,cut=row.ShiftCut,
            peak=row.Peak,peakAt=row.PeakAt,fall=row.Fall,launch=row.Launch,top=row.Gears,reverse=row.ReverseTop};
        // Middle of a wheel in the model, and how far below its mount it hangs with the car at rest: the
        // mount goes that much higher, so that every car stands on its wheels as it was drawn.
        Vector3 Tune18Hub(int key,int i)=>key>=0?Tune18V(Tune18Row(key).Sockets[i]):touring?sockets[i]:Original(i);
        float Tune18Hang(int axle)=>tune18.Travel[axle]*(1-tune18.Rest[axle]);
        void Tune18Weigh(){
            var com=tune18.Com;
            // The player's two cars were tuned standing .155 m under their mounts. Same height above the road.
            chassis.centerOfMass=Tune18V(com)-(tune18Key<0?Vector3.up*(.155f-Tune18Hang(0)):Vector3.zero);
            chassis.inertiaTensor=Tune18V(tune18.Inertia);
            chassis.inertiaTensorRotation=Quaternion.identity;
        }
        // What the street car being driven shows: front wheels as turned, each wheel where its spring
        // holds it, the body leaning as the player's own does.
        Vector4 tune18Slip;
        Motion18 Tune18Motion(float dt){
            var motion=new Motion18{roll=swayRoll,pitch=swayPitch,lean=Lean20Own};
            motion.slip=tune18Slip;
            if(!motoring){motion.steer=steering*22;return motion;}
            motion.steer=(tires[0].steerAngle+tires[1].steerAngle)*.5f;
            for(int i=0;i<4;i++){
                tires[i].GetWorldPose(out var hub,out _);
                tune18Slip[i]=Mathf.Repeat(tune18Slip[i]+(drive10Wheels[i].omega-speed/tires[i].radius)*dt*Mathf.Rad2Deg,360);
                motion.lift[i]=Mathf.Clamp(car.InverseTransformPoint(hub).y-tires[i].radius,-.2f,.2f);
            }
            motion.slip=tune18Slip;
            return motion;
        }
    }
}
