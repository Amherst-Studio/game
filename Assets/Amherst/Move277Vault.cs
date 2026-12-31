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

        static Vector3 Move277Wrist(BodySide arm,Vector3 point,Vector3 forward,out Quaternion flat){
            var old=arm.wrist.rotation;
            Palm64(arm,forward,Vector3.down);
            flat=arm.wrist.rotation;
            var goal=point+arm.wrist.position-Move277Pad(arm);
            arm.wrist.rotation=old;
            return goal;
        }

        // Solve after the body blend. A second shoulder correction would move the first palm.
        static void Move277Press(BodySide arm,Vector3 goal,Quaternion flat,Vector3 forward,float w){
            var hand=arm.wrist.rotation;
            var upper=arm.upper.rotation;
            var elbow=arm.lower.localRotation;
            var pole=Vector3.Cross(Vector3.up,forward)*(arm.sign*1.12f)-forward*.62f-Vector3.up*.24f;
            Reach(arm.upper,arm.lower,arm.wrist,goal,pole);
            arm.upper.rotation=Quaternion.Slerp(upper,arm.upper.rotation,w);
            arm.lower.localRotation=Quaternion.Slerp(elbow,arm.lower.localRotation,w);
            arm.wrist.rotation=Quaternion.Slerp(hand,flat,w);
        }

        static Vector3 Move277ClimbPoint(CastRig rig,Vector3 edge,Vector3 forward,int sign)=>
            edge+forward*.024f+Vector3.Cross(Vector3.up,forward)*(.23f*sign*rig.WorldSize);

        static void Move277ClimbHands(CastRig rig,Vector3 edge,Vector3 forward,float t,float height){
            float w=Move10Ease(.04f,.23f,t)*(1-Move10Ease(.66f,.82f,t))*Move10Ease(.55f,.9f,height);
            if(w<=0)return;
            var l=Move277Wrist(rig.left,Move277ClimbPoint(rig,edge,forward,-1),forward,out var left);
            var r=Move277Wrist(rig.right,Move277ClimbPoint(rig,edge,forward,1),forward,out var right);
            Move10Draw(rig,rig.left,l,w,float.PositiveInfinity);
            Move10Draw(rig,rig.right,r,w,float.PositiveInfinity);
            // Recheck both reaches after the second shoulder moved the torso.
            if(w>=.999f){
                Move10Draw(rig,rig.left,l,1,float.PositiveInfinity);
                Move10Draw(rig,rig.right,r,1,float.PositiveInfinity);
            }
            Move277Press(rig.left,l,left,forward,w);
            Move277Press(rig.right,r,right,forward,w);
        }

        Vector3 Move277VaultPoint(CastRig rig){
            var forward=Hit132World(m10Dir);
            return Move300Palm(rig,m10Edge,forward,m10Depth);
        }
        static Vector3 Move300Palm(CastRig rig,Vector3 edge,Vector3 forward,float depth){
            return Vault144Point(rig,edge+forward*Mathf.Min(.051f,depth*.38f),forward);
        }
        static Vector3 Vault144Point(CastRig rig,Vector3 edge,Vector3 forward)=>
            // The existing packet points 51 mm onto the cap. Load the near edge.
            edge-forward*.03f+Vector3.Cross(Vector3.up,forward)*(.286f*rig.WorldSize);

        static void Vault144Hand(CastRig rig,float t,Vector3 point,Vector3 forward){
            float w=Move10Ease(.03f,.24f,t)*(1-Move10Ease(.60f,.79f,t));
            if(w<=0)return;
            var arm=rig.right;
            var goal=Move277Wrist(arm,point,forward,out var flat);
            var side=Vector3.Cross(Vector3.up,forward);
            float size=rig.WorldSize;
            float pass=Move10Ease(.20f,.67f,t);
            // Pass over the loaded arm while the legs sweep past on the left.
            var above=goal+(Vector3.up*.49f+forward*Mathf.Lerp(-.17f,.16f,pass)-side*.055f)*size;
            rig.body.position+=(above-arm.upper.position)*w;
            Move10Draw(rig,arm,goal,w,float.PositiveInfinity);
            Move277Press(arm,goal,flat,forward,w);
            float clear=Move10Ease(.18f,.39f,t)*(1-Move10Ease(.62f,.82f,t));
            if(clear<=0)return;
            for(int i=0;i<2;i++){
                var leg=i==0?rig.left:rig.right;
                var target=point+size*(side*(i==0?-.72f:-.49f)+forward*(Mathf.Lerp(-.56f,.59f,pass)-.11f*leg.sign)
                    +Vector3.up*(.23f-.044f*leg.sign));
                var shoe=leg.ankle.rotation;
                Reach(leg.thigh,leg.knee,leg.ankle,Vector3.Lerp(leg.ankle.position,target,clear),forward-side*.55f);
                leg.ankle.rotation=shoe;
            }
        }

    }
}
