using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool thresholdGround;
        Vector2 thresholdAt;
        float thresholdY;
        bool OnThreshold=>thresholdGround&&walking&&player==thresholdAt;

        // Ordinary crossings keep the same map coordinates, gait, heading, and camera history.
        // Only the lift needs the spawn and dismount operations in Rooms19Walk.
        internal void Rooms19Cross(Rooms19Live room){
            rooms19Room=room;
            floor=null;
            move10Live=false;
            if(lens)lens.nearClipPlane=room==null?.11f:.05f;
            if(room!=null)kitSpray18?.RainOff();
            else footDistance=rooms19Range;
        }

        // A door is part of the same walk. Match the normal gait on either side and
        // preserve the analog demand for a slow approach to a handle or a narrow aisle.
        float ThresholdSpeed(bool run){
            if(!Move10On)return FootSpeed(run);
            float radius=0;
            if(Pad16.On&&Pad16.Host.Switch30Stick.sqrMagnitude>=.02f*.02f
                &&!I1Held(Cmd.Forward)&&!I1Held(Cmd.Up)&&!I1Held(Cmd.ReverseDrop)&&!I1Held(Cmd.Down)
                &&!I1Held(Cmd.Left)&&!I1Held(Cmd.Previous)&&!I1Held(Cmd.Right)&&!I1Held(Cmd.Next)){
                radius=Mathf.Clamp01(Actions.Vector(Pad16.Host.pad16Southpaw?Cmd.Look:Cmd.Move).magnitude);
            }
            // Match the walk outside even when a doorway consumes the step before Move10Walk.
            float speed=run?M10SprintSpeed*Skills16.SprintBoost:Pad16.Jog||radius>0?M10JogSpeed:M10WalkSpeed;
            if(radius>0)speed*=radius;
            return guns27Aiming?Mathf.Min(speed,M10WalkSpeed):speed;
        }

        // Ask the host before either movement controller rejects a point inside a building.
        // A blocked leaf consumes the step too. Otherwise street sliding could go around it.
        bool ThresholdWalk(float dt,float forward,float strafe){
            var host=Rooms19Host.Live;
            if(host==null||host.Count==0||host.Fading||!Rooms19Walking||Move10Busy||move10Scripted||dt<=0){
                thresholdGround=false;
                return false;
            }
            Vector2 dir=WorldData.Direction(heading)*forward+WorldData.Direction(heading+Mathf.PI/2)*strafe;
            if(dir.sqrMagnitude<=.01f){
                if(!OnThreshold)return false;
                pace=Mathf.MoveTowards(pace,0,dt*9);
                runWeight=Mathf.MoveTowards(runWeight,0,dt*6);
                m10Vel=default;
                m10Speed=m10RunHeld=0;
                return true;
            }
            bool run=I1Held(Cmd.Run)||I1Held(Cmd.RunAlt)||runInput;
            float speed=ThresholdSpeed(run);
            Vector2 from=player;
            Vector2 to=from+dir.normalized*(speed*dt);
            if(!host.TryStep(from,to,out var next,out var surface)){
                thresholdGround=false;
                return false;
            }
            thresholdAt=player=next;
            thresholdY=surface;
            thresholdGround=true;
            float amount=(next-from).magnitude;
            bodyAngle+=Angle(bodyAngle,WorldData.Heading(dir))*Mathf.Min(1,dt*17);
            if(amount>0)AdvanceStride(amount,speed>2.4f);
            pace=Mathf.MoveTowards(pace,amount>0?1:0,dt*9);
            runWeight=Mathf.MoveTowards(runWeight,amount>0&&speed>2.4f?1:0,dt*6);
            m10RunHeld=run?m10RunHeld+dt:0;
            if(Move10Active){
                m10Last=next;
                m10Y=m10ViewY=m10CamY=surface;
                m10Vel=(next-from)/dt;
                m10Speed=amount/dt;
            }
            return true;
        }

        // Use the same short boom on both sides of the doorway. Approach it over the
        // last two metres of pavement, and only allow the eye through a clear opening.
        void ThresholdView(float dt){
            var host=Rooms19Host.Live;
            if(host==null||host.Count==0||host.Fading||!Rooms19Walking||Move10Busy||inspecting)return;
            int index=host.AtDoor(player,out _,out float near);
            if(index<0||near>=2.5f)return;
            var live=host.Loaded(index);
            if(live==null||!live.ready||live.failed||live.room.lift||!live.root||!live.root.gameObject.activeSelf)return;
            var room=live.room;
            var at=room.Local(player);
            float mix=Mathf.SmoothStep(1,0,Mathf.InverseLerp(.45f,2.5f,near));
            var back=-WorldData.Direction(yaw);
            float range=onFootView?0:1.9f;
            // A closed door or a jamb still constrains the normal street camera.
            float into=Vector2.Dot(back,WorldData.Direction(room.heading*Mathf.Deg2Rad));
            if(into>.001f&&at.y+into*range>-.12f&&!host.OpenSight(player,player+back*range))
                range=Mathf.Min(range,Mathf.Max(0,(-at.y-.12f)/into));
            else if(at.y+into*range<=-.12f)range=Mathf.Min(range,footDistance);
            rooms19Range=Mathf.Min(range,rooms19Range+dt*2.5f);
            bool eyes=onFootView||rooms19Range<.65f;
            var feet=walker.position-Vector3.up*.009f;
            var forward=new Vector3(-back.x,0,back.y);
            var eye=feet+Vector3.up*(eyes?1.62f:Mathf.Clamp(1.52f+.3f*rooms19Range/1.9f+pitch*.28f,.5f,room.height-.2f));
            if(!eyes)eye-=forward*rooms19Range;
            var rotation=eyes?Quaternion.Euler(3-pitch*12,yaw*Mathf.Rad2Deg,0):
                Quaternion.LookRotation(feet+forward*1.1f+Vector3.up*1.12f-eye);
            lens.transform.SetPositionAndRotation(Vector3.Lerp(lens.transform.position,eye,mix),
                Quaternion.Slerp(lens.transform.rotation,rotation,mix));
            lens.fieldOfView=Mathf.Lerp(lens.fieldOfView,eyes?70:66,mix);
            if(mix>.9f)walker.gameObject.SetActive(!eyes);
        }
    }
}
