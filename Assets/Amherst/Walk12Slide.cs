using UnityEngine;
using static Amherst.WorldData;

// Why a walker caught on fences and posts: a picket row, a ring of short faces or a
// post beside a rail is many small shapes side by side, so its surface is a row of
// shallow notches. Each shape pushed back along its own normal, and anyone pushing
// within a notch's half angle of straight on was held by the two teeth together (or
// slid off one tooth back down into the notch, step after step). The slide now takes
// ONE normal from everything being touched, so a row reads as the flat face it is,
// and goes along that; round posts, pickets and parked cars it keeps a fair pace even when pushed
// almost dead on. The same pushing out follows, so nothing is entered that was not
// before. Both walkers use it. -noslide12 gives the old slide.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        static readonly bool walk12Slides=!Valley.Has("-noslide12");
        const float Walk12Feel=.13f;                         // shapes this far beyond the body radius still shape the face

        // A clump of posts, pickets or clutter has pockets no single slide gets out of: each step went into
        // the next notch and back. While pushing into small things the walker keeps to one side and follows
        // their outline, at most Walk12Far before giving up. Walls and fences (long shapes) are left alone.
        const float Walk12Far=3.2f;
        Vector2 walk12Dir,walk12Last;
        float walk12Side,walk12Gone,walk12Clear;

        static bool Walk12Stalled(Vector2 from,Vector2 move,Vector2 got)=>Vector2.Dot(got-from,move)<move.sqrMagnitude*.35f;
        // The side to go round on, or 0 to stand. 'gap' is what is left of the walk after a step 'got'.
        float Walk12Way(Solid8Shape[] near,int n,Vector2 at,Vector2 move){
            if(!walk12Slides)return 0;
            var dir=move.normalized;
            if(Vector2.Dot(dir,walk12Dir)<.97f||(at-walk12Last).sqrMagnitude>.3f*.3f){walk12Side=0;walk12Gone=walk12Clear=0;walk12Dir=dir;}
            walk12Last=at;
            if(walk12Gone>Walk12Far)return 0;
            Vector2 sum=default;int small=0;
            for(int i=0;i<n;i++){
                var s=near[i];
                float d=s.Distance(at,out _);
                // Not round a wall or a fence, or anything built of long faces or rails: stand, as before.
                if(s.Reach>.6f&&s.source!=Solid8Source.Car||s.source==Solid8Source.Rail||s.source==Solid8Source.Building){if(d<s.walk+.5f)return 0;continue;}
                if(d<s.walk+.9f&&Vector2.Dot(s.c-at,dir)>-.3f){sum+=s.c;small++;}
            }
            if(small==0)return 0;
            if(walk12Side==0){
                var to=sum/small-at;
                walk12Side=dir.x*to.y-dir.y*to.x>0?-1:1;     // turn away from the side the mass is on
            }
            walk12Clear=0;
            return walk12Side;
        }
        void Walk12Went(Vector2 p,float length,bool round){
            walk12Last=p;
            if(round){walk12Gone+=length;return;}
            walk12Clear+=length;
            if(walk12Clear>.7f){walk12Side=0;walk12Gone=0;}
        }
        static readonly float[] walk12Turns={1f,1.4f,1.9f,2.4f};

        // The old walk slides along the shapes only, and stood still where the push-out could not satisfy two
        // of them or a footprint the game itself refuses (a trunk's square, a fence line) lay ahead. When a
        // step gets nowhere, turn it a little either way, as the Move10 walker does, then follow round.
        bool walk12Rounding;
        Vector2 Walk12Round(Vector2 from,Vector2 to,Vector2 at){
            var move=to-from;
            if(!walk12Slides||walk12Rounding||town.Blocked(from,.24f))return at;
            bool refused=town.Blocked(at,.24f);
            if(!refused&&!Walk12Stalled(from,move,at)){Walk12Went(at,(at-from).magnitude,false);return at;}
            walk12Rounding=true;
            float side=Walk12Way(solid8Close,Solid8Around(from,move.magnitude+1),from,move);
            var got=at;bool found=false;
            if(side!=0)for(int r=0;r<walk12Turns.Length&&!found;r++){
                var p=Solid8Step(from,from+Move10Turn(move,side*walk12Turns[r]));
                if((p-from).sqrMagnitude>move.sqrMagnitude*.25f&&!town.Blocked(p,.24f)){got=p;found=true;Walk12Went(p,(p-from).magnitude,true);}
            }
            if(!found&&refused)for(int r=1;r<m10Rounds.Length;r++){
                var p=Solid8Step(from,from+Move10Turn(move,m10Rounds[r])*Mathf.Cos(m10Rounds[r]));
                if((p-from).sqrMagnitude>move.sqrMagnitude*.02f&&!town.Blocked(p,.24f)){got=p;break;}
            }
            walk12Rounding=false;
            return got;
        }
        // The move to try instead of 'move', which runs into something. blocking: the walker's own test for a shape.
        bool Walk12Along(Solid8Shape[] near,int n,Vector2 at,Vector2 move,bool climbs,float y,float step,out Vector2 along){
            along=move;
            if(!walk12Slides)return false;
            Vector2 sum=default,middle=default;float weights=0;bool small=true;
            for(int i=0;i<n;i++){
                var s=near[i];
                float d=s.Distance(at,out var normal);
                float w=s.walk+Walk12Feel-d;
                if(w<=0||climbs&&!Move10Blocks(s,at,y,step))continue;
                w*=w;
                sum+=normal*w;middle+=s.c*w;weights+=w;
                if(!(s.circle&&s.r<.6f||s.source==Solid8Source.Car))small=false;   // flat faces stop a dead-on walker
            }
            if(weights<=0||sum.sqrMagnitude<weights*weights*.04f)return false;     // nothing, or walled in on both sides
            var face=sum.normalized;
            var side=new Vector2(-face.y,face.x);
            float into=Vector2.Dot(move,face);
            if(into>=0)return false;
            float length=move.magnitude,run=Vector2.Dot(move,side);
            // Which way round: the way they lean, or else the side of the thing they are already on.
            float way=Mathf.Abs(run)>length*.03f?Mathf.Sign(run):Vector2.Dot(at-middle/weights,side)>=0?1:-1;
            float pace=Mathf.Abs(run);
            if(small)pace=Mathf.Max(pace,length*.55f);
            along=side*(way*pace)+face*(length*.04f);
            return true;
        }
    }
}
