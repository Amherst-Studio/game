using UnityEngine;

namespace Amherst
{
    public enum Drive10Surface { Asphalt, Gravel, Grass, Sand, Mud }

    // Shared steering limits, contact telemetry and surface classification.
    // VehicleWheels applies the native WheelCollider inputs for every car.
    public sealed partial class Homecoming
    {
        // ---- tune by hand ----
        // The numbers of the car itself are in its row (Tune18.cs, Vehicles13/VehicleTables.cs).
        const float Drive10WetGrip=.66f;
        // Speed-sensitive steering lock. Actual lateral grip comes from each contact.
        const float drive10Fast=1.4f;

        struct Drive10Wheel {
            public Vector2 slip;
            public float omega,load,slideSpeed,power,demand,drive,vx,vy;
            internal float peak83;
            public bool grounded;
            public Vector3 point,normal,forward,right;
            public Drive10Surface surface;
        }
        readonly Drive10Wheel[] drive10Wheels=new Drive10Wheel[4];
        bool drive10Ready,drive10OnPad;
        int drive10Forced=-1;               // probe: surface override
        float drive10Wetness;
        float Drive10Pressed(float v)=>tune18.Rally?1:Mathf.Lerp(1,drive10Fast,Mathf.SmoothStep(0,1,(v-12)/20));
        // Speed-sensitive rack limit plus the selected profile's high-speed steering range.
        float Drive10Lock(float v){
            var row=tune18;float bend;
            if(row.Rally)bend=wheelbase*row.SteerGain/(v*v+row.SteerSoft);
            else bend=wheelbase*9.81f*row.GripY[0]*Upgrades20Grip(drive10Wheels[0].surface)*Drive10Pressed(v)*Mathf.Lerp(1,Drive10WetGrip,drive10Wetness)/Mathf.Max(1,v*v);
            float extra=Mathf.Lerp(1.2f,1.4f+.078f*settingsForVehicle.highSpeed,Mathf.InverseLerp(7,23,v));
            return Mathf.Clamp(Mathf.Atan(bend)*Mathf.Rad2Deg+extra,row.SteerMin,row.SteerMax);
        }
        // Body slip angle in degrees, positive when the car slides to its right.
        float Drive10Slide(){
            var v=chassis.linearVelocity;var r=chassis.rotation;
            float f=Vector3.Dot(v,r*Vector3.forward),s=Vector3.Dot(v,r*Vector3.right);
            if(f<3)return 0;
            return Mathf.Atan2(s,f)*Mathf.Rad2Deg;
        }
        void Drive10Rest(){
            VehicleFit();
            drive10Ready=false;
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
#if UNITY_EDITOR
            if(safetySplitX.HasValue)return at.x<safetySplitX.Value?Drive10Surface.Gravel:Drive10Surface.Asphalt;
#endif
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
        float Drive10Travel(WheelCollider tire,in WheelHit hit){
            // Compression from full droop, metres.
            var local=Quaternion.Inverse(chassis.rotation)*(hit.point-chassis.position);
            float ext=(tire.transform.localPosition.y-local.y-tire.radius)/tire.suspensionDistance;
            return (1-Mathf.Clamp01(ext))*tire.suspensionDistance;
        }
    }
}
