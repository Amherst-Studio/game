using System;
using System.Numerics;
using static System.MathF;

namespace Amherst
{
    // Seconds at sprint effort. Stamina buys time under load and shortens recovery.
    internal struct Weight134Effort
    {
        internal float Work,Training,Carry;
        internal float Breath=>Curve((Work-2)/7);
        internal float Fatigue=>Curve((Work-9)/17);
        static float Curve(float t){t=Math.Clamp(t,0,1);return t*t*(3-2*t);}

        internal void Rest(float dt)=>Work=Max(0,Work-Max(0,dt)*(.9f+.42f*Training));

        internal void Exert(float speed,float grade,float dt){
            float run=Math.Clamp((speed-4)/1.25f,0,1);
            if(run>0)Work=Min(30,Work+dt*run*(1+Max(0,grade)+.1f*Carry)/(1+.55f*Training));
            else Rest(dt*(speed>2?.26f:1));
        }
    }

    // A command may change up to push-off. Keep one successor during the committed part.
    internal struct Weight134Action
    {
        internal float Low {get;private set;}
        internal float Wind {get;private set;}
        internal Vector2 Bearing {get;private set;}
        internal bool Committed=>Wind>=.57f;
        internal bool Vault {get;private set;}
        internal bool Taking=>Wind>0;
        internal bool Queued=>life>0;
        float start,target,elapsed,duration,life,pending;
        Vector2 saved;
        bool bending;

        static float Ease(float t){t=Math.Clamp(t,0,1);return t*t*(3-2*t);}

        internal void Crouch(bool down,float dt){
            float want=down?1:0;
            if(!bending||elapsed<duration*.42f){
                if(want!=target){
                    start=Low;
                    target=want;
                    elapsed=0;
                    duration=(down?.36f:.43f)*Max(.38f,Abs(target-start));
                    bending=true;
                }
            }
            if(!bending)return;
            elapsed+=dt;
            Low=start+(target-start)*Ease(elapsed/duration);
            if(elapsed>=duration)bending=false;
        }

        internal void Plan(Vector2 dir,bool automatic){
            if(Taking)return;
            Bearing=dir;
            Vault=automatic;
            Wind=.001f;
        }

        internal void Cancel(){Wind=0;Vault=false;}

        internal bool Push(Vector2 dir,bool pressed,float dt){
            if(!Taking)return false;
            if(!Committed){
                if(Vault&&!pressed){Cancel();return false;}
                if(dir.LengthSquared()>.01f)Bearing=Vector2.Normalize(dir);
            }
            Wind=Min(1,Wind+dt/(Vault?.093f:.12f));
            return Wind>=1;
        }

        internal void Buffer(Vector2 dir,float speed,float seconds){
            if(dir.LengthSquared()<=.01f)return;
            saved=dir;
            life=seconds;
            pending=speed;
        }

        internal void Elapse(float dt)=>life=Max(0,life-dt);
        internal void Consume(ref Vector2 dir,ref float speed){
            if(life>0&&dir.LengthSquared()<=.01f){
                dir=saved;
                speed=pending;
            }
            life=0;
        }
    }
}
