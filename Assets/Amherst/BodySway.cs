using UnityEngine;

namespace Amherst {
    // Carfeel: sprung-body pitch, roll and squat. Only the drawn body, the driver and the lamps
    // move; the wheels are put back where the physics left them and the rigidbody is never touched.
    public sealed partial class Homecoming {
        // Degrees. Pitch: positive is nose up. Roll: Unity z angle, positive leans the roof to the left.
        float swayPitch,swayRoll,pitchRate,rollRate;
        float swayAccel,swaySide,swaySpeed,swayHeading;
        bool swayFresh=true,tilted;
        readonly Vector3[] wheelAt=new Vector3[8];
        readonly Quaternion[] wheelTurn=new Quaternion[8];
        readonly Transform[] wheelParts=new Transform[8];
        Vector3 driverHome;Quaternion driverFacing;

        void ResetSway(){
            Untilt();
            swayPitch=swayRoll=pitchRate=rollRate=swayAccel=swaySide=0;Lean20Reset();
            swayFresh=true;swayHeading=heading;
        }
        static void Spring(ref float value,ref float rate,float target,float step){
            const float w=10,damping=.62f;
            rate+=(w*w*(target-value)-2*damping*w*rate)*step;
            value+=rate*step;
        }
        void SwayStep(float step,float u,float yawRate){
            if(step<=0)return;
            if(swayFresh){swaySpeed=u;swayFresh=false;}
            float blend=1-Mathf.Exp(-step*9);
            swayAccel=Mathf.Lerp(swayAccel,Mathf.Clamp((u-swaySpeed)/step,-11,11),blend);
            swaySide=Mathf.Lerp(swaySide,Mathf.Clamp(u*yawRate,-10,10),blend);
            swaySpeed=u;
            if(!Lean20.Off){Lean20Step(step,u);return;}
            Spring(ref swayPitch,ref pitchRate,Mathf.Clamp(swayAccel*.19f,Valley.Off("divecap")?-1.55f:-.6f,1.35f),step);
            Spring(ref swayRoll,ref rollRate,Mathf.Clamp(swaySide*.36f,-1.9f,1.9f),step);
        }
        Quaternion SwayRotation=>Quaternion.Euler(-swayPitch,0,swayRoll);
        // Hinge the body where it cannot sink over a tyre: nose-up turns about the rear axle
        // (the tail settles a little), nose-down about the front axle (the tail lifts).
        // Roll gets a few millimetres of lift so the low side clears its arches.
        Vector3 Swayed(Vector3 local,Quaternion lean){
            if(!Lean20.Off)return Car10Raised(Lean20Place(local));
            var pivot=new Vector3(0,.37f,Mathf.Lerp(-1.05f,1.3f,Mathf.InverseLerp(.35f,-.35f,swayPitch)));
            return Car10Raised(pivot+SwayRotation*(local-pivot)+Vector3.up*(Mathf.Abs(swayRoll)*.0065f));
        }
        void Lean(Transform part,Quaternion lean){
            if(part)part.SetLocalPositionAndRotation(Swayed(Vector3.zero,lean),lean);
        }
        void Tilt(){
            if(tilted||!concept||!coupe)return;
            if(Mathf.Abs(swayPitch)<.02f&&Mathf.Abs(swayRoll)<.02f&&!Upgrades20Raised)return;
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
