using System;
using System.Globalization;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // The map uses south-positive Y.
    static class WorldData {
        internal static float Heading(Vector2 v)=>Mathf.Atan2(v.x,-v.y);
        internal static Vector2 Direction(float a)=>new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
    }

    public sealed partial class Homecoming {
        Vector2 m10Vel;
        float bodyAngle;
        static float Angle(float from,float to)=>Mathf.DeltaAngle(from*Mathf.Rad2Deg,to*Mathf.Rad2Deg)*Mathf.Deg2Rad;

        // AnimationCurve.Evaluate needs the native player. These unweighted keys use cubic Hermite.
        sealed class AnimationCurve {
            readonly Keyframe[] keys;
            internal AnimationCurve(params Keyframe[] keys){this.keys=keys;}
            internal float Evaluate(float time){
                int i=1;
                while(i<keys.Length-1&&keys[i].time<time)i++;
                var a=keys[i-1];var b=keys[i];
                float span=b.time-a.time,t=Mathf.Clamp01((time-a.time)/span);
                return Mathf.SmoothStep(a.value,b.value,t)+span*t*(1-t)*((1-t)*a.outTangent-t*b.inTangent);
            }
        }

        const int Ticks536=720; // Common clock for render frames and input changes.
        bool Replay536(string name,int hz,Vector2[] baseline){
            bool spot=name.StartsWith("spot"),cut=name.StartsWith("jog")||name.StartsWith("sprint");
            bool sprint=name.StartsWith("sprint")||name=="brake",release=name=="release"||name=="brake";
            bool walk=name is "walk" or "half" or "quarter";
            float radius=name=="quarter"||name=="circle"?.25f:name=="half"?.5f:1;
            float top=Demand536(sprint,!walk,radius<1,radius,1);
            float angle=name.EndsWith("90")?90:walk||name=="brake"?0:180;
            float initial=spot||walk||name=="circle"?0:top;
            m10Vel=Direction(0)*initial;
            Vector2 position=default,stopAt=default,stopVelocity=default;
            float first=0,turn=0,full=0,stop=0,peak=0,error=0,back=0,firstRate=0,minimum=top,stopYaw=0;
            bool ok=true,turned=false,pivot=false,braking=false;
            int turns=0,off=0;
            int frameTicks=Ticks536/hz;
            for(int frame=0;frame<hz*2;frame++){
                int tick=frame*frameTicks,end=tick+frameTicks;
                float before=bodyAngle,goal=angle;
                Vector2 move=default;
                while(tick<end){
                    int next=end;
                    bool pushing=true;
                    if(name=="circle"){
                        int sample=tick/5;
                        goal=(sample+.5f)*5*180/Ticks536;
                        next=Math.Min(next,(sample+1)*5);
                    }else if(name=="zigzag"){
                        int leg=tick/(2*Ticks536/5);
                        goal=leg%2==0?45:-45;
                        next=Math.Min(next,(leg+1)*(2*Ticks536/5));
                    }else if(release||name=="redirect"){
                        if(tick<3*Ticks536/10)next=Math.Min(next,3*Ticks536/10);
                        else if(name=="redirect")goal=0;
                        else pushing=false;
                    }
                    if(!pushing&&!braking){
                        braking=true;stopVelocity=m10Vel;stopAt=position+move;stopYaw=bodyAngle;
                    }
                    float dt=(float)(next-tick)/Ticks536,speed=m10Vel.magnitude;
                    var input=pushing?Direction(goal*Mathf.Deg2Rad)*radius:default;
                    move277Blocked-=dt;move277CutEnd-=dt;
                    bool wasTurning=move277Turning;
                    move+=Advance536(dt,input,pushing,top,false,false,false,0);
                    var velocity=m10Vel;
                    tick=next;
                    if(!wasTurning&&move277Turning)turns++;
                    turned|=move277Turning;
                    pivot|=move277Turning&&move277Pivot;
                    float now=velocity.magnitude;
                    ok&=float.IsFinite(now)&&now<=top+.001f;
                    if(cut)minimum=Mathf.Min(minimum,now);
                    if(!pushing){
                        ok&=!move277Turning&&now<=speed+.0001f&&Mathf.Abs(bodyAngle-stopYaw)<.0001f;
                        ok&=Vector2.Dot(velocity,stopVelocity)>=0&&Mathf.Abs(Vector2.Dot(velocity,Vector2.Perpendicular(stopVelocity)))<.001f;
                        if(stop==0&&now<.00001f)stop=(float)tick/Ticks536-.3f;
                    }else{
                        if(spot)ok&=Vector2.Dot(velocity,input.normalized)>=now-.001f;
                        if(cut)ok&=Vector2.Dot(velocity,Direction(bodyAngle))>=now-.001f;
                        bool aligned=Mathf.Abs(Mathf.DeltaAngle(bodyAngle*Mathf.Rad2Deg,goal))<.05f;
                        if((spot||cut)&&turn==0&&aligned&&!move277Turning)turn=(float)tick/Ticks536;
                        if(full==0&&now>=top-.0001f&&(aligned||name=="circle"))full=(float)tick/Ticks536;
                        if(name=="circle"&&full>0)ok&=Mathf.Abs(now-top)<.001f;
                        if(name=="zigzag"&&tick%(2*Ticks536/5)==0)ok&=velocity.x*goal>0;
                    }
                }
                position+=move;
                float distance=move.magnitude,along=Vector2.Dot(move,m10Vel.normalized);
                if(first==0&&distance>.00001f)first=(float)end/Ticks536;
                if(distance>1f/hz&&along<distance*Mathf.Cos(25*Mathf.Deg2Rad))off++;
                back+=Mathf.Max(0,-along);
                float rate=Mathf.Abs(Angle(before,bodyAngle))*hz*Mathf.Rad2Deg;
                if(frame==0)firstRate=rate;
                peak=Mathf.Max(peak,rate);
                if(end%(Ticks536/6)==0){
                    int j=end/(Ticks536/6)-1;
                    if(hz==30)baseline[j]=position;
                    error=Mathf.Max(error,Vector2.Distance(position,baseline[j]));
                }
            }
            ok&=first>0&&first<=1f/hz&&!move277Turning&&error<.01f&&off<=hz*.1f&&back<=.05f;
            bool Timed(float value,float target)=>value>=target-.0001f&&value<=target+1f/hz+.0001f;
            if(release){
                float time=name=="brake"?.5f:.25f;
                float distance=Vector2.Distance(position,stopAt);
                ok&=Timed(stop,time)&&m10Vel==default&&distance>0&&turned==(name=="release");
                ok&=Mathf.Abs(distance-BrakeDistance308(stopVelocity.magnitude))<.01f;
            }else{
                ok&=Mathf.Abs(m10Vel.magnitude-top)<.001f;
                if(cut||spot){
                    float expected=angle==90?.34347826f:.5f;
                    ok&=turned&&pivot==spot&&Timed(turn,expected)&&Mathf.Abs(bodyAngle*Mathf.Rad2Deg-angle)<.05f;
                    ok&=peak>=(angle==90?380:530)&&peak<=(angle==90?394:541);
                    if(cut)ok&=Mathf.Abs(minimum/top-(angle==90?.82f:.09f))<.012f&&Timed(full,expected);
                    else ok&=Timed(full,Mathf.Max(expected,.45f))&&firstRate<peak*.6f;
                }
                if(walk)ok&=!turned&&Timed(full,name=="half"?.27f:.25f)&&Mathf.Abs(bodyAngle)<.0001f;
                if(name=="redirect")ok&=turned&&!pivot&&Mathf.Abs(bodyAngle)<.001f&&full>.6f&&full<.8f;
                if(name=="circle")ok&=!turned&&bodyAngle*Mathf.Rad2Deg>340&&peak<190&&full<=.26f;
                // The first leg is 45 degrees. Each subsequent leg crosses the 65-degree turn threshold.
                if(name=="zigzag")ok&=turns==4&&!pivot&&Mathf.Abs(bodyAngle*Mathf.Rad2Deg-45)<.1f&&peak>=380&&peak<=394;
            }
            Console.WriteLine($"{hz,3} {name,-10} {(ok?"PASS":"FAIL")} turn={turn:F3}s full={full:F3}s stop={stop:F3}s peak={peak:F1} path={error*1000:F2}mm off={off} back={back:F3}m");
            return ok;
        }

        public static int Main(){
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            if(M10WalkSpeed!=1.6f||M10JogSpeed!=3.6f||M10SprintSpeed!=6.9f||
                Demand536(true,false,true,.5f,1)!=3.45f||Demand536(false,false,true,.5f,1)!=1.8f||
                Demand536(false,false,true,.25f,1)!=.9f||Demand536(false,false,false,0,1)!=1.6f)
                throw new Exception("Gait speeds changed");
            int failures=0;
            foreach(string test in new[]{"jog90","sprint90","jog180","sprint180","spot90","spot180","zigzag","circle","release","redirect","brake","half","quarter","walk"}){
                var path=new Vector2[12];
                foreach(int hz in new[]{30,60,144})if(!new Homecoming().Replay536(test,hz,path))failures++;
            }
            return failures;
        }
    }
}
