using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        float Weight134Brace,Weight134Room;
        Vector2 Weight134Normal,Weight134Plane;
        bool Weight134Waiting;

        // Look only at tall faces along the path. A jamb beside the shoulder must leave the doorway open.
        void Weight134Approach(float dt,ref float goal,ref float demand,bool strafe){
            var facing=Direction(bodyAngle);
            var wish=Direction(goal);
            float speed=m10Vel.magnitude;
            var travel=speed>.55f?m10Vel/speed:wish;
            float best=Mathf.Min(5.1f,1.07f+speed*speed*.12f);
            var normal=Vector2.zero;
            float bestRoom=best;
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(s.dead||s.walk<=0||s.y0>m10Y+1.3f||s.y1<m10Y+1.58f||
                    s.source==Solid8Source.Car||!Move10Near56(s,player,best))continue;
                float distance=s.Distance(player,out var n);
                if(distance<.02f||distance>=best)continue;
                float incoming=-Vector2.Dot(n,travel);
                if(incoming<.32f||Vector2.Dot(n,facing)>-.16f)continue;
                float horizon=distance/incoming;
                if(s.Distance(player+travel*horizon,out _)>.11f)continue;
                float room=distance-Mathf.Lerp(.32f,.485f,Move10Ease(.34f,.88f,-Vector2.Dot(n,facing)));
                if(horizon>=best)continue;
                normal=n;
                bestRoom=room;
                best=horizon;
                Weight134Plane=player-n*distance;
            }
            Weight134Waiting=false;
            float brace=0;
            Weight134Room=float.PositiveInfinity;
            if(normal!=default){
                Weight134Room=Mathf.Max(0,bestRoom);
                Weight134Normal=normal;
                float into=-Vector2.Dot(wish,normal);
                if(into>.15f&&demand>0){
                    // Brake while there is still room. Leave the component along the wall alone.
                    float cap=Weight134Body.WallSpeed(Weight134Room);
                    float correction=into*demand-cap;
                    if(correction>0){
                        var allowed=wish*demand+normal*correction;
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
            float excess=-Vector2.Dot(delta,Weight134Normal)-Weight134Room;
            if(excess<=0)return delta;
            var result=delta+Weight134Normal*excess;
            Weight134Motion.React(Weight134Map(delta),Weight134Map(result),dt);
            Weight134Rounding=default;
            return result;
        }

        void Weight134Hands(CastRig rig,Transform root){
            float w=Weight134Brace;
            if(w<=0||Anim125Directed||inspecting||hold14>0||guns27AimW>0)return;
            var normal=new Vector3(Weight134Normal.x,0,-Weight134Normal.y);
            var wall=new Vector3(Weight134Plane.x,root.position.y,-Weight134Plane.y);
            Weight134Palm(rig.left,root,wall,normal,w);
            Weight134Palm(rig.right,root,wall,normal,w);
        }

        static void Weight134Palm(BodySide arm,Transform root,Vector3 wall,Vector3 normal,float w){
            var shoulder=arm.upper.position;
            var gap=Vector3.Dot(shoulder-wall,normal);
            if(gap<0||gap>1.4f)return;
            var elbow=root.right*arm.sign;
            var palm=shoulder+elbow*.047f-Vector3.up*(arm.sign<0?.15f:.073f);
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
