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
        int tune18Key=int.MinValue;              // -1 coupe, -2 GT, 0..5 a street body
        GearSet tune18Gears;
        static readonly bool tune18Off=Valley.Has("-noride18");
        static VehicleTable[] tune18Street;
        static readonly VehicleTable[] tune18Kind={VehicleTables.Sedan,VehicleTables.Sedan,VehicleTables.Hatchback,
            VehicleTables.Suv,VehicleTables.Muscle,VehicleTables.Suv};
        static Vector3 Tune18V(Vec v)=>new Vector3(v.X,v.Y,v.Z);

        // The kind's row, with the axles and wheels of the street body itself.
        VehicleTable Tune18Row(int shape){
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
            row.Com=new Vec(0,kind.Com.Y,Mathf.Lerp(axle.w,axle.z,share));
            return tune18Street[shape]=row;
        }
        // The driver's place in each street body, measured on the model: hips, middle and radius of the
        // steering wheel, floor under the pedals, and how high the eyes may be under the roof.
        bool Taken18=>street13Other&&!walking;
        static readonly Vector3[] seat18={new Vector3(-.37f,.63f,-.12f),new Vector3(-.37f,.62f,-.12f),new Vector3(-.37f,.60f,-.17f),
            new Vector3(-.37f,.94f,-.09f),new Vector3(-.37f,.52f,-.26f),new Vector3(-.37f,.85f,-.09f)};
        static readonly Vector4[] wheel18={new Vector4(-.37f,.80f,.42f,.18f),new Vector4(-.37f,.78f,.425f,.175f),new Vector4(-.37f,.78f,.245f,.175f),
            new Vector4(-.37f,1.0f,.357f,.184f),new Vector4(-.37f,.755f,.22f,.175f),new Vector4(-.37f,.925f,.395f,.19f)};
        static readonly float[] floor18={.24f,.22f,.19f,.50f,.18f,.40f},eye18={1.29f,1.24f,1.27f,1.62f,1.17f,1.52f};
        int Body18=>street13Type%seat18.Length;
        void Cabin18(out Vector3 pelvis,out Vector3 wheel,out float radius,out float scale){
            var w=wheel18[Body18];
            pelvis=seat18[Body18];wheel=w;radius=w.w;scale=.90f;
        }
        // Fit the chassis to the car about to be driven. Cheap when nothing changed.
        void Tune18Fit(){
            int key=street13Other&&!walking&&!tune18Off?street13Type%tune18Kind.Length:touring?-1:-2;
            if(key==tune18Key||chassis==null)return;
            tune18Key=key;
            var row=tune18=Upgrades20Row(key==-1?VehicleTables.Coupe:key==-2?VehicleTables.Roadster:Tune18Row(key));
            chassis.mass=row.Mass;chassis.linearDamping=row.Damping;
            Tune18Weigh();
            for(int i=0;i<4;i++){
                int a=i>>1;var w=tires[i];
                w.transform.localPosition=Tune18Hub(key,i)+Vector3.up*(Tune18Hang(a)-Upgrades20Drop(a));
                w.radius=row.Radius[a];w.mass=row.WheelMass[a];
                w.suspensionDistance=row.Travel[a];w.forceAppPointDistance=row.StrutHeight;
                w.suspensionSpring=new JointSpring{spring=row.Spring[a],damper=row.Damper[a],targetPosition=row.Rest[a]};
            }
            tune18Gears=key==-1?Upgrades20Box(coupeGears):key==-2?Upgrades20Box(gtGears):new GearSet{idle=row.Idle,redline=row.Redline,cruiseUp=row.CruiseUp,cut=row.ShiftCut,
                peak=row.Peak,peakAt=row.PeakAt,fall=row.Fall,launch=row.Launch,top=row.Gears,reverse=row.ReverseTop};
            drive10Tyre.relaxX=row.RelaxX;drive10Tyre.relaxY=row.RelaxY;
            drive10Tyre.restDamping=row.RestDamping;drive10Tyre.restLoad=row.RestLoad;
            Drive10Rest();
        }
        // Middle of a wheel in the model, and how far below its mount it hangs with the car at rest: the
        // mount goes that much higher, so that every car stands on its wheels as it was drawn.
        Vector3 Tune18Hub(int key,int i)=>key>=0?Tune18V(Tune18Row(key).Sockets[i]):touring?sockets[i]:Original(i);
        float Tune18Hang(int axle)=>tune18Off?.155f:tune18.Travel[axle]*(1-tune18.Rest[axle]);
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
                if(Drive10On)tune18Slip[i]=Mathf.Repeat(tune18Slip[i]+(drive10Wheels[i].omega-speed/tires[i].radius)*dt*Mathf.Rad2Deg,360);
                motion.lift[i]=Mathf.Clamp(car.InverseTransformPoint(hub).y-tires[i].radius,-.2f,.2f);
            }
            motion.slip=tune18Slip;
            return motion;
        }
    }
}
