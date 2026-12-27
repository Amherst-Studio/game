using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // The player on foot: Epic's standing, starting, walking, running and stopping clips.
    // The keys and collision move the player; each clip is played at the moment that
    // matches the metres covered, so the feet stay with the ground.
    public sealed partial class Homecoming
    {
        readonly Folk9Body[] folk9Travelers=new Folk9Body[4];
        readonly Folk9Pose folk9Me=new Folk9Pose();
        Folk9Gait folk9Gait;
        Folk9Foot folk9Left,folk9Right;
        float folk9Metres,folk9Clock,folk9Dt,folk9TurnWait;
        int folk9Traveler=-1;
        bool folk9Turning;
        enum Step20{Rest,Start,Move,Stop}
        Step20 step20;
        Folk9Clip step20Clip;
        float step20Metres,step20Phase,step20Rest;
        int step20Count;                       // a new clip is a new blend
        // Read by the probe.
        internal string Step20Name=>step20+(step20Clip==null?"":" "+step20Clip.name);

        void Step20Go(Step20 next,Folk9Clip clip){step20=next;step20Clip=clip;step20Metres=0;step20Phase=0;step20Rest=0;step20Count++;}
        // The stop, and the moment in it, whose feet and remaining metres match now.
        void Step20Brake(Folk9Library.Set set,float feet,float left){
            Folk9Clip best=null;float at=0,least=1e9f;
            for(int k=0;k<4;k++){
                var clip=set[(k<2?"run_stop":"walk_stop")+(k%2==0?"":"_other")];
                float whole=clip.Travelled(1);
                for(int i=0;i<=60;i++){
                    float p=i/60f,rest=whole-clip.Travelled(p);
                    if(rest<.02f)break;
                    float off=Mathf.Abs(Mathf.Repeat(clip.StrideAt(p)-feet+.5f,1)-.5f);
                    float cost=off+Mathf.Abs(rest-left)*3;
                    if(cost<least){least=cost;best=clip;at=p;}
                }
            }
            if(best==null){Step20Go(Step20.Rest,null);return;}
            Step20Go(Step20.Stop,best);
            step20Phase=at;step20Metres=best.Travelled(at);
        }
        // Returns the stair blend the rest of the posing needs.
        float Folk9Stroll(CastRig rig,float dt){
            var body=folk9Travelers[traveler]??=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
            var set=folk9Library.sets[body.gender];
            bool snap=dt>.25f||folk9Traveler!=traveler;
            if(snap){
                folk9Traveler=traveler;folk9Left.Clear();folk9Right.Clear();folk9Metres=0;m10HasShown=false;m10EaseKey=-1;
                folk9Gait=new Folk9Gait{move=pace,speed=pace>0?FootSpeed(runWeight>.5f):0};folk9Turning=false;
                Step20Go(pace>.5f?Step20.Move:Step20.Rest,null);
            }
            folk9Dt=snap?0:dt;
            float metres=0;
            if(folk9Dt>0){metres=folk9Metres;folk9Metres=0;}
            float actual=folk9Dt>0?metres/folk9Dt:pace*folk9Gait.speed,size=body.ratio*Stature27.Worn(body.rig);
            bool wants=Move10Active?m10InDir.sqrMagnitude>.01f:actual>.2f;
            bool fast=actual>2.4f||Move10Active&&wants&&(m10InRun||m10InJog);
            folk9Clock+=folk9Dt;step20Rest+=folk9Dt;
            var mix=folk9Gait.Step(set,set["walk_neutral"],actual,step20==Step20.Move?metres:0,size,folk9Dt);
            switch(step20){
                case Step20.Rest:
                    if(wants&&actual>.1f)Step20Go(Step20.Start,set[fast?"run_start":"walk_start"]);
                    else if(!wants&&actual>.8f)Step20Go(Step20.Move,null);      // carried along (a landing, a script)
                    break;
                case Step20.Start:
                    step20Metres+=metres/size;
                    step20Phase=Mathf.Max(step20Phase,step20Clip.PhaseAt(step20Metres));
                    float feet=step20Clip.StrideAt(step20Phase);
                    if(!wants){
                        if(Step20Left(actual)/size<=Step20Room)Step20Brake(set,feet,Step20Left(actual)/size);
                        else{folk9Gait.phase=Mathf.Repeat(feet,60);Step20Go(Step20.Move,null);}
                        break;
                    }
                    // Into the loop once a stride and a half is done, or when the pace asked for is another.
                    if(feet>1.45f||step20Phase>.93f||fast!=step20Clip.name.StartsWith("run",System.StringComparison.Ordinal)&&step20Metres>.3f){
                        folk9Gait.phase=Mathf.Repeat(feet,60);Step20Go(Step20.Move,null);
                    }
                    break;
                case Step20.Move:
                    if(!wants&&actual<.05f&&step20Rest>.3f)Step20Go(Step20.Rest,null);
                    else if(!wants&&Move10Active&&Step20Left(actual)/size<=Step20Room)Step20Brake(set,folk9Gait.phase,Step20Left(actual)/size);
                    else if(!wants&&actual<.2f)Step20Go(Step20.Rest,null);
                    break;
                case Step20.Stop:
                    step20Metres+=metres/size;
                    if(actual>.05f)step20Phase=Mathf.Max(step20Phase,step20Clip.PhaseAt(step20Metres));
                    else step20Phase+=folk9Dt/step20Clip.length;
                    if(wants&&actual>.1f){
                        if(actual>1){folk9Gait.phase=Mathf.Repeat(step20Clip.StrideAt(step20Phase),60);Step20Go(Step20.Move,null);}
                        else Step20Go(Step20.Start,set[fast?"run_start":"walk_start"]);
                    }else if(step20Phase>=.97f)Step20Go(Step20.Rest,null);
                    break;
            }
            var pose=folk9Me;pose.Begin();
            var idle=set["idle_neutral_01"];
            gaitBlend=step20==Step20.Rest?0:step20==Step20.Stop?Mathf.Clamp01(actual):1;landingSide=0;landingLift=0;
            if(step20==Step20.Rest){pose.Add(idle,folk9Clock/idle.length,1);folk9Gait.contact=3;}
            else if(step20==Step20.Move){
                pose.Stride(mix.walk,folk9Gait.phase,mix.w);pose.Stride(mix.jog,folk9Gait.phase,mix.j);pose.Stride(mix.sprint,folk9Gait.phase,mix.s);
            }else{
                pose.Add(step20Clip,Mathf.Min(step20Phase,.999f),1);
                folk9Gait.contact=actual<.05f&&step20==Step20.Stop&&step20Phase>.8f?(byte)3:step20Clip.Contact(step20Phase);
            }
            Move10OverStride(set,pose,folk9Dt);
            pose.Apply(body);
            float stair=0,sprint=Mathf.SmoothStep(0,1,runWeight);
            if(gaitBlend>0&&floor==null&&sprint<1){
                float stairs=town.HawthornCadence(walker.position,walker.forward,out float cycle,out float grade);
                if(stairs>0){
                    float blend=gaitBlend*(1-sprint)*stairs;
                    rig.walk.Apply(cycle,blend);
                    stair=blend*grade;
                }
            }
            Move10Ease(body,100+step20Count,step20==Step20.Rest?.35f:.22f,folk9Dt);
            Folk9Turn(folk9Dt);
            return stair;
        }
        // Epic's stops cover less than half a metre: until then the running legs carry the braking.
        const float Step20Room=.5f;
        // Metres until standing, at the rate the mover brakes.
        static float Step20Left(float speed)=>speed*speed/(2*M10Brake);
        // Standing with the view swung well behind: step round to face it.
        void Folk9Turn(float dt){
            if(pace>0||inspecting||floor!=null){folk9Turning=false;folk9TurnWait=0;return;}
            float off=Angle(bodyAngle,heading+gaze);
            folk9TurnWait=Mathf.Abs(off)>1.9f?folk9TurnWait+dt:0;
            if(folk9TurnWait>.6f)folk9Turning=true;
            if(!folk9Turning)return;
            bodyAngle+=Mathf.Clamp(off,-2.6f*dt,2.6f*dt);
            if(Mathf.Abs(off)<.12f)folk9Turning=false;
        }
        // The flat correction that keeps one of the player's shoes where it landed.
        Vector3 Folk9Pin(BodySide side,Vector3 ankle,Vector3 toe,float baseY,out float lift,out bool down){
            bool left=side.sign<0;
            down=(folk9Gait.contact&(left?1:2))!=0;
            ref Folk9Foot foot=ref left?ref folk9Left:ref folk9Right;
            bool other=left?folk9Right.Stepping:folk9Left.Stepping;
            var move=foot.Solve(ankle,toe,ankle.y-side.heelHeight-baseY,toe.y-side.toeHeight-baseY,down,
                folk9Gait.move>.5f?.24f:.12f,!other,folk9Dt);
            lift=foot.lift;side.planted=foot.Planted;
            return move;
        }
    }
}
