using UnityEngine;

namespace Amherst
{
    // The body roll of the car being driven (Lean20.cs has the rule), the little the cameras roll with it,
    // and what a tall car does when it is thrown into a bend far too fast or slides into a kerb.
    public sealed partial class Homecoming
    {
        Lean20 lean20;
        VehicleTable lean20Row;
        float lean20Roll,lean20Pitch,lean20RollRate,lean20PitchRate;   // the whole lean over the road, degrees
        float lean20Camera,lean20Side;
        readonly float[] lean20Wheel=new float[4];
        readonly bool[] lean20Touched=new bool[4];
        float lean20Wait;
        internal int lean20Tips;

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
        Vector3 Lean20Place(Vector3 local){
            var at=Lean20Own.Place(local,swayPitch,swayRoll);
            at.y+=Upgrades20Body;                  // a parked car raised or lowered in the shop
            return at;
        }
        void Lean20Reset(){
            lean20Roll=lean20Pitch=lean20RollRate=lean20PitchRate=lean20Camera=lean20Side=0;
            for(int i=0;i<4;i++)lean20Touched[i]=false;
        }
        void Lean20Step(float step,float u){
            var lean=Lean20Own;
            // Its own, quicker reading of the turn: the old filter alone cost a tenth of a second.
            float turning=motoring?Mathf.Clamp(u*chassis.angularVelocity.y,-10,10):swaySide;
            lean20Side=Mathf.Lerp(lean20Side,turning,1-Mathf.Exp(-step*20));
            float rollFor=lean.RollFor(lean20Side,u),pitchFor=lean.PitchFor(swayAccel);
            Lean20.Spring(ref lean20Roll,ref lean20RollRate,rollFor,step);
            Lean20.Spring(ref lean20Pitch,ref lean20PitchRate,pitchFor,step);
            // The chassis already leans on its own springs: the drawn body adds only what is missing.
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
                Lean20Fling(step,u,in lean);
            }
            // Only as much is taken off as this lean itself asks for: a kerb or a bank still tilts the car.
            swayRoll=lean20Roll-Mathf.Clamp(chassisRoll,Mathf.Min(0,lean20Roll),Mathf.Max(0,lean20Roll));
            swayPitch=lean20Pitch-Mathf.Clamp(chassisPitch,Mathf.Min(0,lean20Pitch),Mathf.Max(0,lean20Pitch));
        }
        // Tall only. Far too fast into a bend: the inner wheels go light and one leaves the road, but the push
        // stops long before the car could go over. Over it goes only by sliding sideways into a kerb.
        void Lean20Fling(float step,float u,in Lean20 lean){
            if(lean.height<.6f)return;
            lean20Wait=Mathf.Max(0,lean20Wait-step);
            var turn=chassis.rotation;
            Vector3 right=turn*Vector3.right,ahead=turn*Vector3.forward;
            float wheel=wheelbase>1?wheelbase:2.8f;
            float asked=u*u*Mathf.Tan(Mathf.Abs(steerDegrees)*Mathf.Deg2Rad)/wheel;
            float leaning=Mathf.Asin(Mathf.Clamp(right.y,-1,1))*Mathf.Rad2Deg;
            if(u>16&&asked>11.5f&&Mathf.Abs(swaySide)>5.5f&&Mathf.Abs(leaning)<12){
                // Fading with the lean, and braked as it grows: a wheel comes up, the car does not go on rolling.
                float over=Mathf.Clamp01((asked-11.5f)/2.5f)*Mathf.Clamp01((lean.height-.6f)/.15f+.6f)*Mathf.Clamp01((12-Mathf.Abs(leaning))/5);
                float side=Mathf.Sign(swaySide);
                chassis.AddTorque(ahead*(side*over*chassis.mass*9.81f*lean.half*1.05f),ForceMode.Force);
            }
            if(lean20Wait<=0&&Mathf.Abs(leaning)>7&&Mathf.Abs(leaning)<25&&asked>11.5f){
                float rate=Vector3.Dot(chassis.angularVelocity,ahead);
                chassis.AddTorque(ahead*(-rate*Mathf.Min(1,6*step)/step),ForceMode.Acceleration);
            }
            float sliding=Vector3.Dot(chassis.linearVelocity,right);
            for(int i=0;i<4;i++){
                bool down=tires[i].GetGroundHit(out var hit);
                float height=down?hit.point.y:0;
                // A kerb struck sideways: the road under a leading wheel comes up all at once.
                bool leading=(i%2==0)==(sliding>0);
                if(down&&lean20Touched[i]&&leading&&Mathf.Abs(sliding)>6&&height-lean20Wheel[i]>.07f&&lean20Wait<=0){
                    float hard=Mathf.Clamp01((Mathf.Abs(sliding)-6)/5)*Mathf.Clamp01((lean.height-.6f)/.2f+.5f);
                    // About the wheels that hit, not about the middle: the body is lifted as it turns.
                    float spin=5.5f*hard;
                    chassis.angularVelocity+=ahead*(-Mathf.Sign(sliding)*spin);
                    chassis.linearVelocity+=Vector3.up*(spin*lean.half);
                    lean20Wait=2;lean20Tips++;
                }
                lean20Touched[i]=down;lean20Wheel[i]=height;
            }
        }
        // Chase and driver's-seat views roll a little with the body. Set, not added: safe on a paused frame.
        void Lean20CameraRoll(float dt){
            if(Lean20.Off||walking||inspecting||shotCamera||lens==null)return;
            lean20Camera=Mathf.Clamp(lean20Roll*.25f,-1.5f,1.5f);
            if(Mathf.Abs(lean20Camera)<.01f)return;
            var t=lens.transform;
            t.rotation=Quaternion.LookRotation(t.forward,Vector3.up)*Quaternion.Euler(0,0,lean20Camera);
        }
    }
}
