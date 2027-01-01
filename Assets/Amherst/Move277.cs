using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Vector2 move277Remainder,move277SoundAt;
        float move277HeightRate,Move277TurnGoal;
        bool move277Sound,Move277Look;
        bool Move277OnFoot=>Move10Active&&m10State==M10.Ground&&rooms19Room==null;
        static float Move277Stride(float speed,float scale){
            float v=speed/Mathf.Max(.5f,scale);
            return scale*(v<=M10WalkSpeed?Mathf.Lerp(1.18f,1.6f,v/M10WalkSpeed):
                v<M10JogSpeed?Mathf.Lerp(1.6f,2.592f,Mathf.InverseLerp(M10WalkSpeed,M10JogSpeed,v)):
                Mathf.Lerp(2.592f,3.68f,Mathf.InverseLerp(M10JogSpeed,M10SprintSpeed,v)));
        }

        void Move277Reset(bool respawn=false){
            if(respawn)Move277Reserves[traveler]=default;
            Move277Escape=0;Move277Candidate=Move277Checked=default;
            Move277CandidateY=m10SafeWait=move277Sign=move300VaultTime=Move277NextPass=0;
            move277Curve=default;
            move277Remainder=default;
            move277Angular=move277Recoil=Move277Click=Move277Lower=move277CutEnd=move277Blocked=0;
            Move277Crouched=false;
            move277Turning=Move277Look=move277Sound=Move277Person=move277Pivot=false;
            Move277Panel=null;
            Move277Noise=1;
        }

        (float demand,bool strafe) Move277Pace(Vector2 input){
            float radius=move10Scripted?Mathf.Min(1,input.magnitude):Move277Stick;
            bool analog=move10Scripted?radius<.9999f:radius>0;
            float demand=Demand536(m10InRun,m10InJog,analog,radius,Skills16.SprintBoost);
            bool fight=street13Swing>=0||fight30Stomp>=0||street13SinceSwing<.65f;
            bool strafe=guns27Aiming||fight;
            if(guns27Aiming)demand=Mathf.Min(demand,M10WalkSpeed);
            if(fight)demand=Mathf.Min(demand,M10JogSpeed);
            demand=Mathf.Lerp(demand,Mathf.Min(1.14f,demand),Move277Lower);
            // Stair clips cover 0.56 m per cycle; moderate walk pace so releases finish before touchdown.
            if(player308.onStairs&&!m10InRun&&!m10InJog)demand=Mathf.Min(demand,1.12f);
            demand=Hoops21Host.Hoops21Speed(demand*shelter28Pace)*Swim21Drag();
            return (demand,strafe);
        }

        Vector2 Move277Move(float dt,Vector2 input,bool pushing){
            Move277Person=false;
            move300VaultTime-=dt;
            move277Blocked-=dt;
            move277CutEnd-=dt;
            move277Recoil-=dt;
            bool contact=move277Recoil>0||Move277Bodies(dt);
            if(!contact&&!Move277Door(Neighborhood.Player18))
                foreach(var door in Neighborhood.peers52)if(Move277Door(door))break;
            var pace277=Move277Pace(input);
            float demand=pace277.demand;
            bool strafe=pace277.strafe;
            ref var effort=ref Move277Reserves[traveler];
            effort.BeginFrame511(Valley.Frame,Valley.Time,Valley.Dt);
            effort.Training=Mathf.Clamp01((Skills16.SprintBoost-1)/.15f);
            effort.Carry=arms29Held>8||Shelter28Hands?1:Arms29Tool?.66f:0;
            demand-=Mathf.Max(0,demand-M10JogSpeed)*.36f*effort.Fatigue;

            var move=Advance536(dt,input,pushing,demand,strafe,move277Recoil>0,Move277Look&&!Anim125Directed,Move277TurnGoal);
            Move277Look=false;
            effort.Exert(m10Speed,player308.grade,dt);
            if(!move277Sound||(player-move277SoundAt).sqrMagnitude>.16f){
                move277SoundAt=player;move277Sound=true;Move277Noise=Move277Under(player);
            }
            return move==default?default:move+move277Remainder;
        }

        void Move277Resolve(Vector2 move,Vector2 actual,float dt,bool hit){
            move277Remainder=hit||move==default?default:Vector2.ClampMagnitude(move-actual,.001f);
            if(!hit||move277Recoil>0||move==default||Vector2.Dot(actual,move)>=.96f*move.sqrMagnitude)return;
            // Do not keep running in place or replay a pivot against a post.
            if(Vector2.Dot(actual,move)<.22f*move.sqrMagnitude){
                move277Turning=move277Pivot=false;
                move277Angular=0;
                move277Blocked=.12f;
                m10Vel=default;
            }else m10Vel=dt>0?actual/dt:default;
            move277Curve=default;
        }
    }
}
