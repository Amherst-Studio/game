using UnityEngine;
using static System.MathF;

namespace Amherst
{
    // Seconds at sprint effort. Stamina buys time under load and shortens recovery.
    internal struct Move277Effort
    {
        internal float Work,Training,Carry;
        int lastFrame511;
        float lastTime511;

        // The clock advances once even when the motor takes several steps.
        internal void BeginFrame511(int frame,float now,float dt){
            if(frame==lastFrame511)return;
            if(frame-lastFrame511>1)Rest(now-lastTime511-dt);
            lastFrame511=frame;
            lastTime511=now;
        }
        internal float Breath=>Curve((Work-2)/7);
        internal float Fatigue=>Curve((Work-9)/17);
        static float Curve(float t){t=System.Math.Clamp(t,0,1);return t*t*(3-2*t);}

        internal void Rest(float dt)=>Work=Max(0,Work-Max(0,dt)*(.9f+.42f*Training));

        internal void Exert(float speed,float grade,float dt){
            float run=System.Math.Clamp((speed-4)/1.25f,0,1);
            if(run>0)Work=Min(30,Work+dt*run*(1+Max(0,grade)+.1f*Carry)/(1+.55f*Training));
            else Rest(dt*(speed>2?.26f:1));
        }
    }

    public sealed partial class Homecoming
    {
        bool Move277Crouched,move277TakeLeft;
        int Move277ReadFrame=-1,Move277Item=-1;
        float Move277Click,Move277Lower,move300VaultTime,Move277Stick;
        Vector2 move300Approach;
        double Move277Pickup;
        readonly Move277Effort[] Move277Reserves=new Move277Effort[4];

        void Move277ClearOrder(){
            Move277Crouched=false;
            Move277Click=Move277Lower=move300VaultTime=0;
            Move277Item=-1;
        }
        void Move277Control(float dt,Vector2 input){
            bool pressed=input.sqrMagnitude>.01f;
            Move277Click-=dt;
            if(!move10Scripted&&Move277ReadFrame!=Time.frameCount&&GameOwnsInput&&!inspecting&&!up14&&!Swim21Swimming){
                // Control on land. Two clicks with the stick centered leave the normal sprint click free.
                Move277ReadFrame=Time.frameCount;
                bool down=I1Tap(Cmd.Dive);
                if(Pad16.On&&!pressed&&Actions.Tap(Cmd.Sprint)){
                    down|=Move277Click>0;
                    Move277Click=down?0:.34f;
                }
                if(down){
                    Move277Crouched=!Move277Crouched;
                }
            }
            if(m10Buffer>0||pressed&&m10InRun)Move277Crouched=false;
            Move277Lower=Mathf.MoveTowards(Move277Lower,Move277Crouched?1:0,dt*4);
        }
        bool Move277Leave(Vector2 input){
            if(m10Buffer<=0)return false;
            m10Buffer=0;
            var face=input.sqrMagnitude>.01f?input.normalized:WorldData.Direction(bodyAngle);
            if(!Move10Plan(face,true))Move10Takeoff();
            return true;
        }
    }
}
