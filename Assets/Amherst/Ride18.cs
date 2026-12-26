using UnityEngine;

namespace Amherst
{
    // One row of numbers per vehicle (Vehicles13/VehicleTables.cs, written from the workspace's
    // town/vehicles/specs.json) for the one set of driving code in Handling.cs, Drive10.cs and
    // Drivetrain.cs. A car taken in the street drives by the row of its own kind, on wheels where
    // its own model has them; before, it drove as the player's car in another coat.
    public sealed partial class Homecoming
    {
        VehicleTable ride18=VehicleTables.Coupe;
        int ride18Key=int.MinValue;              // -1 coupe, -2 GT, 0 and up: a street body (Cars18.cs)
        GearSet ride18Gears;
        static readonly bool ride18Off=Valley.Has("-noride18");
        static VehicleTable[] ride18Street;
        // In the order of Cars18.
        static readonly VehicleTable[] ride18Kind={VehicleTables.Sedan,VehicleTables.Wagon,VehicleTables.Hatchback,VehicleTables.Pickup,
            VehicleTables.Muscle,VehicleTables.Suv,VehicleTables.Van,VehicleTables.Taxi,VehicleTables.Police};
        static Vector3 Ride18V(Vec v)=>new Vector3(v.X,v.Y,v.Z);

        // The kind's row, with the axles and wheels of the street body itself.
        VehicleTable Ride18Row(int shape){
            ride18Street??=new VehicleTable[ride18Kind.Length];
            shape%=ride18Kind.Length;
            if(ride18Street[shape]!=null)return ride18Street[shape];
            var kind=ride18Kind[shape];var row=kind.Copy();
            var axle=town.Axles18(shape);            // radius, half track, front, back
            row.Name="street "+shape+" ("+kind.Name+")";
            row.Radius=new[]{axle.x,axle.x};
            row.Sockets=new Vec[4];
            for(int i=0;i<4;i++)row.Sockets[i]=new Vec((i%2==0?1:-1)*axle.y,axle.x,i<2?axle.z:axle.w);
            // The weight sits between the axles in the same proportion as in the kind.
            float share=Mathf.InverseLerp(kind.Sockets[2].Z,kind.Sockets[0].Z,kind.Com.Z);
            row.Com=new Vec(0,kind.Com.Y,Mathf.Lerp(axle.w,axle.z,share));
            return ride18Street[shape]=row;
        }
        // The driver's place in each street body, from the model's own data: hips, middle and radius of the
        // steering wheel, floor under the pedals, and how high the eyes may be under the roof.
        bool Taken18=>street13Other&&!walking;
        Cars18Body Body18=>Cars18.Body(street13Type);
        float Floor18=>Body18.floor;
        float Eye18=>Body18.roofInside-.10f;
        void Cabin18(out Vector3 pelvis,out Vector3 wheel,out float radius,out float scale){
            var b=Body18;
            pelvis=b.Seat+new Vector3(0,.11f,-.04f);wheel=b.Wheel;radius=b.wheelSize;scale=.90f;
        }
        // Fit the chassis to the car about to be driven. Cheap when nothing changed.
        void Ride18Fit(){
            int key=street13Other&&!walking&&!ride18Off?street13Type%ride18Kind.Length:touring?-1:-2;
            if(key==ride18Key||chassis==null)return;
            ride18Key=key;
            var row=ride18=key==-1?VehicleTables.Coupe:key==-2?VehicleTables.Roadster:Ride18Row(key);
            chassis.mass=row.Mass;chassis.linearDamping=row.Damping;
            Ride18Weigh();
            for(int i=0;i<4;i++){
                int a=i>>1;var w=tires[i];
                w.transform.localPosition=Ride18Hub(key,i)+Vector3.up*Ride18Hang(a);
                w.radius=row.Radius[a];w.mass=row.WheelMass[a];
                w.suspensionDistance=row.Travel[a];w.forceAppPointDistance=row.StrutHeight;
                w.suspensionSpring=new JointSpring{spring=row.Spring[a],damper=row.Damper[a],targetPosition=row.Rest[a]};
            }
            ride18Gears=key==-1?coupeGears:key==-2?gtGears:new GearSet{idle=row.Idle,redline=row.Redline,cruiseUp=row.CruiseUp,cut=row.ShiftCut,
                peak=row.Peak,peakAt=row.PeakAt,fall=row.Fall,launch=row.Launch,top=row.Gears,reverse=row.ReverseTop};
            drive10Tyre.relaxX=row.RelaxX;drive10Tyre.relaxY=row.RelaxY;
            drive10Tyre.restDamping=row.RestDamping;drive10Tyre.restLoad=row.RestLoad;
            Drive10Rest();
        }
        // Middle of a wheel in the model, and how far below its mount it hangs with the car at rest: the
        // mount goes that much higher, so that every car stands on its wheels as it was drawn.
        Vector3 Ride18Hub(int key,int i)=>key>=0?Ride18V(Ride18Row(key).Sockets[i]):touring?sockets[i]:Original(i);
        float Ride18Hang(int axle)=>ride18Off?.155f:ride18.Travel[axle]*(1-ride18.Rest[axle]);
        void Ride18Weigh(){
            var com=ride18.Com;
            // The player's two cars were tuned standing .155 m under their mounts. Same height above the road.
            chassis.centerOfMass=Ride18V(com)-(ride18Key<0?Vector3.up*(.155f-Ride18Hang(0)):Vector3.zero);
            chassis.inertiaTensor=Ride18V(ride18.Inertia);
            chassis.inertiaTensorRotation=Quaternion.identity;
        }
        // What the street car being driven shows: front wheels as turned, each wheel where its spring
        // holds it, the body leaning as the player's own does.
        Vector4 ride18Slip;
        Motion18 Ride18Motion(float dt){
            var motion=new Motion18{roll=swayRoll,pitch=swayPitch};
            motion.slip=ride18Slip;
            if(!motoring){motion.steer=steering*22;return motion;}
            motion.steer=(tires[0].steerAngle+tires[1].steerAngle)*.5f;
            for(int i=0;i<4;i++){
                tires[i].GetWorldPose(out var hub,out _);
                if(Drive10On)ride18Slip[i]=Mathf.Repeat(ride18Slip[i]+(drive10Wheels[i].omega-speed/tires[i].radius)*dt*Mathf.Rad2Deg,360);
                motion.lift[i]=Mathf.Clamp(car.InverseTransformPoint(hub).y-tires[i].radius,-.2f,.2f);
            }
            motion.slip=ride18Slip;
            return motion;
        }
    }
}
