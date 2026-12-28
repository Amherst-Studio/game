using UnityEngine;

namespace Amherst {
    // Carfeel: sprung-body pitch, roll and squat. Only the drawn body, the driver and the lamps
    // move; the wheels are put back where the physics left them and the rigidbody is never touched.
    public sealed partial class Homecoming {
        // Degrees. Pitch: positive is nose up. Roll: Unity z angle, positive leans the roof to the left.
        float swayPitch,swayRoll,pitchRate,rollRate;
        float swayAccel,swaySide,swaySpeed,swayHeading;
        float leanRoll,leanPitch;                  // the whole lean over the road, before the chassis's own
        Lean20 lean20;VehicleTable lean20Row;
        static Lean20[] lean20Shapes;
        // For cars nobody sits in, by the fleet's shape number.
        internal static Lean20 Lean20Shape(int shape){
            lean20Shapes??=new Lean20[tune18Kind.Length];
            shape=(shape%tune18Kind.Length+tune18Kind.Length)%tune18Kind.Length;
            if(!lean20Shapes[shape].Known)lean20Shapes[shape]=Lean20.Of(tune18Kind[shape]);
            return lean20Shapes[shape];
        }
        internal static VehicleTable Lean20Kind(int shape)=>tune18Kind[(shape%tune18Kind.Length+tune18Kind.Length)%tune18Kind.Length];
        Lean20 Lean20Own{get{
            if(lean20Row!=tune18||!lean20.Known){lean20Row=tune18;lean20=Lean20.Of(tune18,Upgrades20Lift,Upgrades20Roll);}
            return lean20;
        }}
        bool swayFresh=true,tilted;
        readonly Vector3[] wheelAt=new Vector3[8];
        readonly Quaternion[] wheelTurn=new Quaternion[8];
        readonly Transform[] wheelParts=new Transform[8];
        Vector3 driverHome;Quaternion driverFacing;

        void ResetSway(){
            Untilt();
            swayPitch=swayRoll=pitchRate=rollRate=swayAccel=swaySide=leanRoll=leanPitch=0;
            swayFresh=true;swayHeading=heading;
        }
        void SwayStep(float step,float u,float yawRate){
            if(step<=0)return;
            if(swayFresh){swaySpeed=u;swayFresh=false;}
            float blend=1-Mathf.Exp(-step*9);
            swayAccel=Mathf.Lerp(swayAccel,Mathf.Clamp((u-swaySpeed)/step,-11,11),blend);
            swaySide=Mathf.Lerp(swaySide,Mathf.Clamp(u*yawRate,-10,10),blend);
            swaySpeed=u;
            var lean=Lean20Own;
            Lean20.Spring(ref leanRoll,ref rollRate,lean.RollFor(swaySide,u),step);
            Lean20.Spring(ref leanPitch,ref pitchRate,lean.PitchFor(swayAccel),step);
            // The chassis already leans on its springs: the drawn body adds only what is missing.
            float chassisRoll=0,chassisPitch=0;
            if(motoring){
                Vector3 normal=Vector3.zero;int down=0;
                for(int i=0;i<4;i++)if(tires[i].GetGroundHit(out var hit)){normal+=hit.normal;down++;}
                if(down>=3){
                    normal.Normalize();
                    var turn=chassis.rotation;
                    chassisRoll=Mathf.Asin(Mathf.Clamp(Vector3.Dot(turn*Vector3.right,normal),-.5f,.5f))*Mathf.Rad2Deg;
                    chassisPitch=Mathf.Asin(Mathf.Clamp(Vector3.Dot(turn*Vector3.forward,normal),-.5f,.5f))*Mathf.Rad2Deg;
                }
            }
            // Only as much is taken off as this lean itself asks for: a kerb or a bank still tilts the car.
            swayRoll=leanRoll-Mathf.Clamp(chassisRoll,Mathf.Min(0,leanRoll),Mathf.Max(0,leanRoll));
            swayPitch=leanPitch-Mathf.Clamp(chassisPitch,Mathf.Min(0,leanPitch),Mathf.Max(0,leanPitch));
        }
        Quaternion SwayRotation=>Quaternion.Euler(-swayPitch,0,swayRoll);
        // Hinge the body where it cannot sink over a tyre: nose-up turns about the rear axle
        // (the tail settles a little), nose-down about the front axle (the tail lifts).
        // Roll gets a few millimetres of lift so the low side clears its arches.
        Vector3 Swayed(Vector3 local,Quaternion lean){
            // A parked car raised or lowered in the shop is drawn so; a driven one stands on its springs.
            return Car10Raised(Lean20Own.Place(local,swayPitch,swayRoll)+Vector3.up*Upgrades20Body);
        }
        void Lean(Transform part,Quaternion lean){
            if(part)part.SetLocalPositionAndRotation(Swayed(Vector3.zero,lean),lean);
        }
        void Tilt(){
            if(tilted||!concept||!coupe)return;
            if(Mathf.Abs(swayPitch)<.02f&&Mathf.Abs(swayRoll)<.02f&&Upgrades20Body==0)return;
            var body=touring?coupe:concept;
            if(!body.gameObject.activeSelf)return;
            for(int i=0;i<4;i++){
                wheelParts[i]=touring?coupeWheels[i]:rims[i];
                wheelParts[i+4]=touring?coupeCarriers[i]:gtCarriers[i];
            }
            for(int i=0;i<8;i++)if(wheelParts[i])wheelParts[i].GetPositionAndRotation(out wheelAt[i],out wheelTurn[i]);
            Car10Dive(body);
            var lean=Car10Raise*SwayRotation;
            Lean(body,lean);
            if(!touring)Lean(gtLamps,lean);
            for(int i=0;i<8;i++)if(wheelParts[i])wheelParts[i].SetPositionAndRotation(wheelAt[i],wheelTurn[i]);
            if(driver&&!walking){
                driverHome=driver.localPosition;driverFacing=driver.localRotation;
                driver.SetLocalPositionAndRotation(Swayed(driverHome,lean),lean*driverFacing);
            }else driverHome.x=float.NaN;
            tilted=true;
        }
        void Untilt(){
            if(!tilted)return;
            tilted=false;
            if(concept)concept.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            if(coupe)coupe.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            if(gtLamps)gtLamps.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            if(driver&&!float.IsNaN(driverHome.x))driver.SetLocalPositionAndRotation(driverHome,driverFacing);
        }
    }
}
