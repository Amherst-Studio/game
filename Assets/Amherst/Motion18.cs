using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // How a street car stands on its wheels: front wheels turned into the bend, the body leaning out of
    // it, nose down under braking and up when pulling away. Read from how the car really moves, so one
    // rule serves traffic, police, race opponents and mission cars. Picture only. -nomotion18 is off.
    public struct Motion18
    {
        public float steer,roll,pitch;           // degrees: right, roof to the left, nose up
        public Vector4 lift;                     // wheel centres above where the model has them, m
        public Vector4 slip;                     // degrees each wheel has turned beyond the distance rolled
        public Lean20 lean;                      // how far this body leans (Lean20.cs); unset: a sedan
        float rollRate,pitchRate,speed,accel,side;
        Vector3 at,ahead;bool live;
        public static readonly bool Off=Valley.Has("-nomotion18");
        const float Reach=34,Pace=10,Damping=.55f;

        public void Step(in Matrix4x4 pose,float wheelbase,float dt){
            Vector3 p=pose.GetColumn(3),f=pose.GetColumn(2);
            if(Off)return;
            if(!live||(p-at).sqrMagnitude>64){var keep=lean;this=default;lean=keep;at=p;ahead=f;live=true;return;}
            if(dt<=1e-4f)return;
            var move=p-at;
            float go=Vector3.Dot(move,f)/dt,slip=Mathf.Abs(Vector3.Dot(move,pose.GetColumn(0)))/dt;
            float yaw=Mathf.Clamp(Mathf.DeltaAngle(Mathf.Atan2(ahead.x,ahead.z)*Mathf.Rad2Deg,Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg)*Mathf.Deg2Rad/dt,-1.6f,1.6f);
            at=p;ahead=f;
            // The bend being driven says how far the wheels are turned. Standing or skidding they stay as they were.
            float want=steer;
            if(Mathf.Abs(go)>.5f&&slip<1+.1f*Mathf.Abs(go))want=Mathf.Clamp(Mathf.Atan(wheelbase*yaw/go)*Mathf.Rad2Deg,-Reach,Reach);
            steer=Mathf.MoveTowards(steer,Mathf.Lerp(steer,want,1-Mathf.Exp(-dt*9)),dt*120);
            float blend=1-Mathf.Exp(-dt*7);
            accel=Mathf.Lerp(accel,Mathf.Clamp((go-speed)/dt,-9,9),blend);
            side=Mathf.Lerp(side,Mathf.Clamp(go*yaw,-8,8),blend);
            speed=go;
            for(float left=Mathf.Min(dt,.1f);left>0;left-=.01f){
                float h=Mathf.Min(.01f,left);
                if(!Lean20.Off){
                    if(!lean.Known)lean=Lean20.Of(VehicleTables.Sedan);
                    Lean20.Spring(ref pitch,ref pitchRate,lean.PitchFor(accel),h);
                    Lean20.Spring(ref roll,ref rollRate,lean.RollFor(side,speed),h);
                    continue;
                }
                Spring(ref pitch,ref pitchRate,Mathf.Clamp(accel*.26f,-1.5f,1.5f),h);
                Spring(ref roll,ref rollRate,Mathf.Clamp(side*.5f,-2.6f,2.6f),h);
            }
        }
        static void Spring(ref float value,ref float rate,float target,float h){
            rate+=(Pace*Pace*(target-value)-2*Damping*Pace*rate)*h;value+=rate*h;
        }
        // Where the body is drawn, for a car standing at 'pose'. It turns about the axle that is pressed down
        // least, and rises a little in a roll, so that no arch sinks over its tyre.
        public Matrix4x4 Body(in Matrix4x4 pose){
            if(roll==0&&pitch==0)return pose;
            if(!Lean20.Off&&lean.Known){
                var q=Quaternion.Euler(-pitch,0,roll);
                return pose*Matrix4x4.TRS(lean.Place(Vector3.zero,pitch,roll),q,Vector3.one);
            }
            var turn=Quaternion.Euler(-pitch,0,roll);
            var pivot=new Vector3(0,.37f,Mathf.Lerp(-1.05f,1.3f,Mathf.InverseLerp(.35f,-.35f,pitch)));
            return pose*Matrix4x4.TRS(pivot-turn*pivot+Vector3.up*(Mathf.Abs(roll)*.0065f),turn,Vector3.one);
        }
        // Before the rolling of a wheel: its steering, and what a locked or spinning tyre adds.
        public Quaternion Lead(int wheel){
            var turn=wheel<2&&steer!=0?Quaternion.AngleAxis(steer,Vector3.up):Quaternion.identity;
            return slip[wheel]==0?turn:turn*Quaternion.AngleAxis(slip[wheel],Vector3.right);
        }
    }

    public sealed partial class Neighborhood
    {
        // Cars whose motion is known better than their path tells: the one being driven, police, opponents.
        static readonly List<(Vector3 at,Motion18 motion)> motion18Given=new List<(Vector3,Motion18)>(10);
        static int motion18Frame=-1;
        internal static void Motion18Give(in Matrix4x4 pose,in Motion18 motion){
            if(motion18Frame!=Time.frameCount){motion18Frame=Time.frameCount;motion18Given.Clear();}
            motion18Given.Add((pose.GetColumn(3),motion));
        }
        sealed partial class StreetFleet
        {
            void Motion18Now(int shape,in Matrix4x4 pose,ref Motion18 motion){
                if(motion18Frame==Time.frameCount)
                    for(int i=0;i<motion18Given.Count;i++)
                        if((motion18Given[i].at-(Vector3)pose.GetColumn(3)).sqrMagnitude<1e-6f){motion=motion18Given[i].motion;return;}
                motion.lean=Homecoming.Lean20Shape(shape);
                motion.Step(in pose,sizes[shape].back-sizes[shape].front,Valley.Dt);
            }
            // Radius, half track, front and back axle as the model has them.
            public Vector4 Axles18(int shape)=>new Vector4(sizes[shape].radius,sizes[shape].track,-sizes[shape].front,-sizes[shape].back);
        }
        internal Vector4 Axles18(int shape)=>fleet.Axles18(shape);
    }
}
