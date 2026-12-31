using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        static Vector3 Move277Pad(BodySide arm){
            var pad=Arms29Palm(arm);
            return pad+Vector3.Cross(Along77(arm),Across77(arm))*(arm.sign*.25f);
        }

        // Place the heel of the palm and blend both joints as the arm releases.
        static void Move277Press(CastRig rig,BodySide arm,Vector3 point,Vector3 fingers,Vector3 normal,float w,bool vault=false){
            if(w<=0||!arm.digits[1,0]||!arm.digits[2,0]||!arm.digits[4,0])return;
            var wrist=arm.wrist;
            var hand=wrist.rotation;
            Palm64(arm,fingers,normal);
            var flat=wrist.rotation;
            var goal=point+(wrist.position-Move277Pad(arm));
            if(vault){
                Arms29Collar(rig,arm,goal-arm.upper.position,12*w);
                // Lean toward the support before shifting the hips for the last bit of reach.
                var spine=rig.spine;
                var shoulder=arm.upper.position-spine.position;
                var toward=goal-spine.position;
                float reach=Vector3.Distance(arm.upper.position,arm.lower.position)+Vector3.Distance(arm.lower.position,wrist.position);
                float excess=Vector3.Distance(goal,arm.upper.position)-reach*.94f;
                float lean=Mathf.Clamp(excess/Mathf.Max(.1f,shoulder.magnitude),0,.55f)*w;
                var bent=Vector3.RotateTowards(shoulder,toward,lean,0);
                spine.rotation=Quaternion.FromToRotation(shoulder,bent)*spine.rotation;
                Move10Draw(rig,arm,goal,w,float.PositiveInfinity);
            }
            var upper=arm.upper.rotation;
            var forearm=arm.lower.localRotation;
            var pole=rig.body.right*(arm.sign*.72f)-rig.body.forward*.62f-Vector3.up*.32f;
            Reach(arm.upper,arm.lower,wrist,goal,pole);
            arm.upper.rotation=Quaternion.Slerp(upper,arm.upper.rotation,w);
            arm.lower.localRotation=Quaternion.Slerp(forearm,arm.lower.localRotation,w);
            wrist.rotation=Quaternion.Slerp(hand,flat,w);
        }

        Vector3 Move277VaultPoint(CastRig rig){
            var forward=Hit132World(m10Dir);
            return Vault144Point(rig,m10Edge+forward*Mathf.Min(.051f,m10Depth*.38f),forward);
        }
        static Vector3 Vault144Point(CastRig rig,Vector3 edge,Vector3 forward)=>
            edge+Vector3.Cross(Vector3.up,forward)*(.286f*rig.WorldSize);

        static void Vault144Hand(CastRig rig,float t,Vector3 point,Vector3 forward){
            float w=Move10Ease(.035f,.25f,t)*(1-Move10Ease(.46f,.63f,t));
            if(w<=0)return;
            // Carry the hips past the fixed palm even when takeoff was close to the wall.
            float size=rig.WorldSize;
            var hip=rig.pelvis.position;
            float along=Mathf.Lerp(-.32f,.16f,Move10Ease(.18f,.53f,t))*size;
            float lift=Mathf.Max(0,point.y+.26f*size-hip.y);
            rig.body.position+=(forward*(along-Vector3.Dot(hip-point,forward))+Vector3.up*lift)*w;
            Move277Press(rig,rig.right,point,forward,Vector3.down,w,true);
        }

    }
}
