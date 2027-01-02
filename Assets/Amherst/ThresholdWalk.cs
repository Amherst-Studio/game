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
            if(room!=null)kitSpray18?.RainOff();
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
            float speed=Demand536(run,Pad16.Jog,radius>0,radius,Skills16.SprintBoost);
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

        // Called after street camera selection. Keep the normal aim/inspection shot
        // and release the interior even on the first frame without a valid door.
        void ThresholdView(float dt){
            var host=Rooms19Host.Live;
            if(host!=null&&host.Count>0&&!host.Fading&&Rooms19Walking&&!Move10Busy&&!inspecting&&!shotCamera){
                int index=host.AtDoor(player,out _,out _);
                var live=index>=0?host.Loaded(index):null;
                if(live!=null&&live.ready&&!live.failed&&!live.room.lift&&live.root&&live.root.gameObject.activeInHierarchy){
                    // Distance to the opening, not its centre. Both lanes of a wide
                    // door must reach full weight before room membership changes.
                    var at=live.room.Local(player);
                    float side=Mathf.Abs(at.x)-live.room.doorWidth*.5f;
                    float weight=Mathf.InverseLerp(2.5f,.45f,Mathf.Abs(at.y))*Mathf.InverseLerp(.7f,0,side);
                    if(weight>0){
                        Rooms19View67(live,weight);
                        return;
                    }
                }
            }
            SetInteriorCamera67(null,0,false,0);
        }

        Transform rooms19Target67;
        void Rooms19View67(Rooms19Live live,float weight){
            // Look follows the player's bearing even when the body turns to walk backwards.
            var back=-WorldData.Direction(yaw);
            var obstacles=RoomCameraObstacles67.For(live);
            obstacles.UpdateDoor(live,player,back);
            if(shotCamera||inspecting||rooms19Room==null&&(guns27Aiming||guns27AimW>0)){
                SetInteriorCamera67(null,0,false,0);
                return;
            }
            if(!rooms19Target67){
                rooms19Target67=new GameObject("Room tracking target").transform;
                rooms19Target67.SetParent(transform,false);
            }

            // Only choose the view here. Third Person Follow handles the actual
            // distance, collision response and recovery using the same obstacles.
            bool eyes=onFootView||obstacles.Tight(walker.position,back);
            // Both room views run during a blend. Keep their shared target at the feet.
            rooms19Target67.SetPositionAndRotation(WalkTarget536(eyes:true),Quaternion.Euler(0,yaw*Mathf.Rad2Deg,0));
            if(weight>.9f)
                walker.gameObject.SetActive(!eyes||onFootView&&BodyVisible77||ShoulderVisible36);
            SetInteriorCamera67(rooms19Target67,live.room.height,eyes,weight);
        }
    }
}
