using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        float Move277Noise=1;
        bool Move277HoldEdge(Vector2 part)=>!m10InRun&&(m10InDir.sqrMagnitude<=.01f||Vector2.Dot(m10InDir.normalized,part.normalized)<.65f);

        float Move277Under(Vector2 p){
            if(rooms19Room!=null)return Home80(rooms19Room.room)?1.10f:1.07f;
            if(BoltwoodBelow||floor!=null)return 1.04f;
            if(FrontDeck(p)>.02f||Neighborhood.AtFootbridge(p)||Shelter28Lift(p)>.02f)return 1.10f;
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(s.source!=Solid8Source.Car&&s.source!=Solid8Source.Rail)continue;
                if(Move10Near56(s,p,.08f)&&s.Distance(p,out _)<=.08f&&Mathf.Abs(Move10Height(s,p)-m10Y)<.09f)
                    return 1.19f;
            }
            return Move277Material(GroundKind(p));
        }

        float Move277Material(Valley.Ground kind){
            bool wet=Valley.Wet>=.45f||season22!=null&&season22.water>=.45f;
            return kind switch{
                Valley.Ground.Concrete=>1.04f,
                Valley.Ground.Wood=>1.10f,
                Valley.Ground.Grass=>wet?.82f:.78f,
                Valley.Ground.Forest=>1.12f,
                Valley.Ground.Dirt=>wet?.88f:1.16f,
                Valley.Ground.Sand=>.69f,
                Valley.Ground.Water=>1.18f,
                _=>wet?1.06f:1f
            };
        }

        Vector2 Move277Candidate,Move277Checked;
        float Move277CandidateY;
        int Move277Escape;

        // Keep the same search cadence across render rates.
        void Move277Safe(float dt){
            m10SafeWait+=Mathf.Max(0,dt)*60;
            while(m10SafeWait>=(Move277Escape==0?18:1)){
                m10SafeWait-=Move277Escape==0?18:1;
                Move277SafeSegment();
            }
        }

        void Move277SafeSegment(){
            if(Move277Escape==0){
                if(Mathf.Abs(m10Y-Move10Base(player))>=.12f||Move10Blocked(player,M10Radius)||
                    Move10House(player,.2f)||Swim21Immersion()>=.05f)return;
                Move277Candidate=Move277Checked=player;
                Move277CandidateY=m10Y;
                Move277Escape=1;
                return;
            }
            int step=Move277Escape-1;
            if((player-Move277Candidate).sqrMagnitude>6.25f){Move277Escape=0;return;}
            var move=Direction((step/4)*Mathf.PI/4)*.125f;
            float y=Move277CandidateY;
            var next=Move10Slide(Move277Checked,move,y,M10Step,out bool hit);
            if(hit||!Move10Legal(next,Move10Top(next,y,y+M10Step,.05f))){
                Move277Checked=Move277Candidate;
                Move277Escape=step>=28?0:(step/4+1)*4+1;
            }else if(step%4==3){
                m10Safe=Move277Candidate;m10SafeY=y;m10HasSafe=true;
                Move277Escape=0;
            }else{
                Move277Checked=next;
                Move277Escape++;
            }
        }

    }
}
