using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        float Weight134Brace,Weight134Room,Weight134OtherRoom;
        Vector2 Weight134Other;
        Vector2 Weight134Normal,Weight134Plane;
        bool Weight134Waiting;

        // Look only at tall faces along the path. A jamb beside the shoulder must leave the doorway open.
        void Weight134Approach(float dt,ref float goal,ref float demand,bool strafe){
            Weight134Other=default;
            Weight134OtherRoom=float.PositiveInfinity;
            if(Weight134HandTime>0){
                Weight134Room=Mathf.Max(0,Vector2.Dot(player-Weight134Plane,Weight134Normal)-.38f);
                Weight134Brace=Mathf.MoveTowards(Weight134Brace,1,dt*9);
                return;
            }
            var facing=Direction(bodyAngle);
            var wish=Direction(goal);
            float speed=m10Vel.magnitude;
            var travel=speed>.55f?m10Vel/speed:wish;
            float best=Mathf.Min(5.1f,1.07f+speed*speed*.12f);
            var normal=Vector2.zero;
            float bestRoom=best,second=best;
            var point=player;
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(!strafe&&demand>0)Weight134Hurdle(s,wish,speed);
                if(s.dead||s.walk<=0||s.y0>m10Y+1.3f||s.y1<m10Y+1.58f||
                    s.source==Solid8Source.Car||!Move10Near56(s,player,second))continue;
                float distance=s.Distance(player,out var n);
                if(distance<.02f||distance>=second)continue;
                float incoming=-Vector2.Dot(n,travel);
                if(incoming<.32f||Vector2.Dot(n,facing)>-.16f)continue;
                float horizon=distance/incoming;
                if(s.Distance(player+travel*horizon,out _)>.11f)continue;
                float room=distance-Mathf.Lerp(.32f,.485f,Move10Ease(.34f,.88f,-Vector2.Dot(n,facing)));
                if(horizon>=second)continue;
                bool different=normal!=default&&Vector2.Dot(normal,n)<.975f;
                if(horizon>=best){
                    if(different){Weight134Other=n;Weight134OtherRoom=Mathf.Max(0,room);second=horizon;}
                    continue;
                }
                if(different){Weight134Other=normal;Weight134OtherRoom=Mathf.Max(0,bestRoom);second=best;}
                normal=n;
                bestRoom=room;
                best=horizon;
                point=player-n*distance;
            }
            Weight134Waiting=false;
            float brace=0;
            Weight134Room=float.PositiveInfinity;
            if(normal!=default){
                Weight134Room=Mathf.Max(0,bestRoom);
                Weight134Normal=normal;
                Weight134Plane=point;
                Weight134Rail=0;
                if(demand>0){
                    var asked=wish*demand;
                    var allowed=Weight134World(Weight134Body.Clip(Weight134Map(asked),Weight134Map(normal),
                        Weight134Body.WallSpeed(Weight134Room),Weight134Map(Weight134Other),Weight134Body.WallSpeed(Weight134OtherRoom)));
                    if((allowed-asked).sqrMagnitude>.000001f){
                        demand=allowed.magnitude;
                        if(demand<.13f){demand=0;Weight134Waiting=true;}
                        else goal=Heading(allowed);
                    }
                }
                if(!strafe){
                    float lead=Mathf.Clamp(speed*.21f,.26f,.92f);
                    brace=Move10Ease(lead,0,bestRoom)*Move10Ease(.28f,.84f,-Vector2.Dot(facing,normal));
                }
            }
            Weight134Brace=Mathf.MoveTowards(Weight134Brace,brace,dt*(brace>Weight134Brace?7:4));
        }

        Vector2 Weight134Chest(Vector2 delta,float dt){
            if(float.IsPositiveInfinity(Weight134Room))return delta;
            var result=Weight134World(Weight134Body.Clip(Weight134Map(delta),Weight134Map(Weight134Normal),
                Weight134Room,Weight134Map(Weight134Other),Weight134OtherRoom));
            if((result-delta).sqrMagnitude<1e-12f)return delta;
            Weight134Motion.React(Weight134Map(delta),Weight134Map(result),dt);
            Weight134Rounding=default;
            return result;
        }

        static void Weight134Hands(CastRig rig,Transform root,Weight134View view){
            float w=view.brace;
            if(w<=0||!view.free)return;
            var normal=new Vector3(view.normal.x,0,-view.normal.y);
            var wall=new Vector3(view.wall.x,root.position.y,-view.wall.y);
            float top=view.rail>0?root.position.y+view.rail:float.PositiveInfinity;
            if(view.rail>0&&view.rail<1.31f*rig.WorldSize){
                // The top carries the weight. The fingers extend across the rail.
                var edge=new Vector3(wall.x,top,wall.z)-normal*.054f;
                var across=Vector3.Cross(normal,Vector3.up);
                if(Vector3.Dot(across,root.right)<0)across=-across;
                across*=.208f*rig.WorldSize;
                Weight134Press(rig,rig.left,edge-across,-normal,Vector3.down,w);
                Weight134Press(rig,rig.right,edge+across,-normal,Vector3.down,w);
                return;
            }
            Weight134Palm(rig.left,root,wall,normal,w,top);
            Weight134Palm(rig.right,root,wall,normal,w,top);
        }

        static Vector3 Weight134Pad(BodySide arm){
            var pad=Arms29Palm(arm);
            return pad+Vector3.Cross(Along77(arm),Across77(arm))*(arm.sign*.25f);
        }

        // Place the heel of the palm and blend both joints as the arm releases.
        static void Weight134Press(CastRig rig,BodySide arm,Vector3 point,Vector3 fingers,Vector3 normal,float w,bool vault=false){
            if(w<=0||!arm.digits[1,0]||!arm.digits[2,0]||!arm.digits[4,0])return;
            var wrist=arm.wrist;
            var hand=wrist.rotation;
            Palm64(arm,fingers,normal);
            var flat=wrist.rotation;
            var goal=point+(wrist.position-Weight134Pad(arm));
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

        Vector3 Weight134VaultPoint(CastRig rig){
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
            Weight134Press(rig,rig.right,point,forward,Vector3.down,w,true);
        }

        static void Weight134Palm(BodySide arm,Transform root,Vector3 wall,Vector3 normal,float w,float top){
            var shoulder=arm.upper.position;
            var gap=Vector3.Dot(shoulder-wall,normal);
            if(gap<0||gap>1.4f)return;
            var elbow=root.right*arm.sign;
            var palm=shoulder+elbow*.047f-Vector3.up*(arm.sign<0?.15f:.073f);
            if(top<palm.y)palm.y=top+.041f;
            palm-=normal*(Vector3.Dot(palm-wall,normal)-.046f);
            var wrist=arm.wrist;
            var knuckle=arm.digits[2,0];
            var old=wrist.rotation;
            var open=Quaternion.FromToRotation(knuckle.position-wrist.position,Vector3.up-normal*.16f)*old;
            var target=Vector3.Lerp(wrist.position,palm,w);
            Reach(arm.upper,arm.lower,wrist,target,elbow*.7f-Vector3.up);
            wrist.rotation=Quaternion.Slerp(old,open,w);
        }
    }
}
