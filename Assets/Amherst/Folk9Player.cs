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
        readonly Folk9Fade folk9Fade=new Folk9Fade();
        Vector2 walk23Lean,walk23LeanSpeed,walk23Was;
        float walk23Sink,walk23SinkSpeed;
        enum Step20{Rest,Start,Move,Stop}
        Step20 step20;
        Folk9Clip step20Clip;
        float step20Metres,step20Phase,step20Rest;
        int step20Count;                       // a new clip is a new blend
        // Read by the probe.
        internal string Step20Name=>step20+(step20Clip==null?"":" "+step20Clip.name);

        void Step20Go(Step20 next,Folk9Clip clip){step20=next;step20Clip=clip;step20Metres=0;step20Phase=0;step20Rest=0;step20Count++;}
        // Of a start clip and its mirror, the one that lifts the foot behind first.
        static Folk9Clip Walk23Start(Folk9Library.Set set,string name,CastRig rig,Vector3 forward){
            bool leftBehind=Vector3.Dot(rig.left.ankle.position-rig.right.ankle.position,forward)<0;
            var clip=set[name];
            foreach(var c in clip.contact)if((c&3)!=3)return (c&1)==0==leftBehind?clip:set[name+"_other"];
            return clip;
        }
        // A start clip leads into the walk or run between two moments, counted in strides from where it began. A run
        // takes over sooner: Epic's foot turns by 34 degrees in one frame as it leaves the ground there.
        float walk23From,walk23In,walk23Out;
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
                folk9Traveler=traveler;folk9Left.Clear();folk9Right.Clear();folk9Metres=0;m10HasShown=false;m10EaseKey=-1;folk9Fade.Reset();walk23Lean=walk23LeanSpeed=default;
                folk9Gait=new Folk9Gait{move=pace,speed=pace>0?FootSpeed(runWeight>.5f):0};folk9Turning=false;
                Step20Go(pace>.5f?Step20.Move:Step20.Rest,null);
            }
            folk9Dt=snap?0:dt;
            float metres=0;
            if(folk9Dt>0){metres=folk9Metres;folk9Metres=0;}
            float actual=folk9Dt>0?metres/folk9Dt:pace*folk9Gait.speed,size=body.ratio;
            bool wants=Move10Active?m10InDir.sqrMagnitude>.01f:actual>.2f;
            // A reversal uses the same stop and start as lifting and pressing the stick.
            if(Move10Active&&mover33.Braking)wants=false;
            bool started=actual>.1f||Move10Active&&freeStep33&&m10Vel.sqrMagnitude>.01f;
            bool fast=actual>2.4f||Move10Active&&wants&&(m10InRun||m10InJog);
            folk9Clock+=folk9Dt;step20Rest+=folk9Dt;
            float whole23=folk9Gait.Step(set,null,actual,step20==Step20.Move?metres:0,size,folk9Dt),into=0;
            switch(step20){
                case Step20.Rest:
                    if(wants&&started)Walk23Go(set,fast,rig);
                    else if(!wants&&actual>.8f)Step20Go(Step20.Move,null);      // carried along (a landing, a script)
                    break;
                case Step20.Start:
                    // The first step is the clip's; then its strides turn into those of the walk itself, foot for foot.
                    float feet=folk9Gait.phase;
                    into=Mathf.SmoothStep(0,1,Mathf.InverseLerp(walk23From+walk23In,walk23From+walk23Out,feet));
                    float own=Mathf.Min(step20Clip.PhaseAt(step20Clip.Travelled(step20Phase)+metres/size),step20Phase+Walk23Rush*folk9Dt/step20Clip.length);
                    feet+=Mathf.Lerp(Mathf.Max(0,step20Clip.StrideAt(own)-step20Clip.StrideAt(step20Phase)),metres/whole23,into);
                    folk9Gait.phase=feet;step20Phase=Mathf.Max(step20Phase,step20Clip.PhaseOfStride(feet));
                    if(!wants){
                        if(Step20Left(actual)/size<=Step20Room)Step20Brake(set,feet,Step20Left(actual)/size);
                        else Step20Go(Step20.Move,null);
                    }else if(into>=1||step20Phase>=.99f){step20=Step20.Move;step20Clip=null;step20Rest=0;}      // nothing changes on the screen: no new blend
                    break;
                case Step20.Move:
                    if(!wants&&actual<.05f&&step20Rest>.3f)Step20Go(Step20.Rest,null);
                    else if(!wants&&Move10Active&&Step20Left(actual)/size<=Step20Room)Step20Brake(set,folk9Gait.phase,Step20Left(actual)/size);
                    else if(!wants&&actual<.2f)Step20Go(Step20.Rest,null);
                    break;
                case Step20.Stop:
                    step20Metres+=metres/size;
                    float beat=folk9Dt/step20Clip.length;
                    if(actual>.05f)step20Phase+=Mathf.Clamp(step20Clip.PhaseAt(step20Metres)-step20Phase,beat*.4f,beat*Walk23Rush);
                    else step20Phase+=beat;
                    if(wants&&started){
                        if(actual>1){folk9Gait.phase=Mathf.Repeat(step20Clip.StrideAt(step20Phase),60);Step20Go(Step20.Move,null);}
                        else Walk23Go(set,fast,rig);
                    }else if(step20Phase>=.97f&&actual<.05f)Step20Go(Step20.Rest,null);
                    break;
            }
            var pose=folk9Me;pose.Begin(true);
            var idle=set["idle_neutral_01"];
            gaitBlend=step20==Step20.Rest?0:step20==Step20.Stop?Mathf.Clamp01(actual):1;landingSide=0;landingLift=0;
            if(step20==Step20.Rest){pose.Add(idle,folk9Clock/idle.length,1);folk9Gait.contact=3;}
            else if(step20==Step20.Move){
                folk9Gait.Add(set,null,pose,1);
            }else{
                pose.Add(step20Clip,Mathf.Min(step20Phase,.999f),1-into);
                if(into>0)folk9Gait.Add(set,null,pose,into);
                if(into<.5f)folk9Gait.contact=actual<.05f&&step20==Step20.Stop&&step20Phase>.8f?(byte)3:step20Clip.Contact(step20Phase);
            }
            Move10OverStride(set,pose,folk9Dt);
            folk9Fade.Blend(pose,100+step20Count,step20==Step20.Rest?.4f:step20==Step20.Start?.2f:.28f,folk9Dt);
            if(Switch30Weight>0)Switch30Layer(pose,traveler,Switch30Weight);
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
            Move10Ease(body,0,.22f,folk9Dt);
            Walk23Lean(rig,folk9Dt);
            Folk9Turn(folk9Dt);
            return stair;
        }
        void Walk23Go(Folk9Library.Set set,bool fast,CastRig rig){
            Step20Go(Step20.Start,Walk23Start(set,fast?"run_start":"walk_start",rig,walker.forward));
            // Not from its first moment: the weight is still being gathered there, and the body is off already.
            step20Phase=step20Clip.PhaseAt(.012f);folk9Gait.phase=walk23From=step20Clip.StrideAt(step20Phase);
            walk23In=fast?.1f:.3f;walk23Out=fast?.5f:1.05f;
        }
        // The trunk leans into a start and a bend and back in a stop, a little late, as weight does.
        void Walk23Lean(CastRig rig,float dt){
            if(dt<=0)return;
            var now=Move10Active?m10Vel:default;
            var push=(now-walk23Was)/dt;walk23Was=now;
            Vector2 ahead=Direction(bodyAngle),right=new Vector2(-ahead.y,ahead.x);
            var want=new Vector2(Mathf.Clamp(Vector2.Dot(push,ahead)*.8f,-4,6),Mathf.Clamp(Vector2.Dot(push,right)*.9f,-7,7));
            walk23Lean=Vector2.SmoothDamp(walk23Lean,want,ref walk23LeanSpeed,.12f,200,dt);
            if(walk23Lean.sqrMagnitude<.01f)return;
            var lean=Quaternion.AngleAxis(walk23Lean.x,walker.right)*Quaternion.AngleAxis(-walk23Lean.y,walker.forward);
            rig.spine.rotation=lean*rig.spine.rotation;
            rig.head.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(lean),.7f)*rig.head.rotation;      // eyes stay level
        }
        // Epic's stops cover less than half a metre: until then the running legs carry the braking.
        const float Step20Room=.5f;
        // Metres until standing, at the rate the mover brakes (Move10Brake): evenly at a walk and at a run, ever harder in between.
        float Step20Left(float speed){
            if(Move10Active&&freeStep33)return speed*speed/(2*Move33.Brake);
            const float walk=M10WalkSpeed,run=M10JogSpeed,slow=5,hard=9,k=(hard-slow)/(run-walk);
            float metres=0;
            if(speed>run){metres=(speed*speed-run*run)/(2*hard);speed=run;}
            if(speed>walk){metres+=(speed-walk)/k-(slow-k*walk)/(k*k)*Mathf.Log((slow+k*(speed-walk))/slow);speed=walk;}
            return metres+speed*speed/(2*slow);
        }
        // How far a start or stop may run ahead of its own pace to keep up with the ground.
        const float Walk23Rush=1.6f;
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
        float Folk9Grip(BodySide side)=>side.sign<0?folk9Left.Grip:folk9Right.Grip;
        bool Folk9OnToe(BodySide side)=>side.sign<0?folk9Left.OnToe:folk9Right.OnToe;
        // The flat correction that keeps one of the player's shoes where it landed.
        Vector3 Folk9Pin(BodySide side,Vector3 ankle,ref Vector3 toe,float baseY,out float lift,out Quaternion turn){
            bool left=side.sign<0;
            bool down=(folk9Gait.contact&(left?1:2))!=0;
            ref Folk9Foot foot=ref left?ref folk9Left:ref folk9Right;
            bool other=left?folk9Right.Stepping:folk9Left.Stepping;
            // Lock the shoe's heading before measuring the planted heel or toe.
            float clear=Mathf.Min(ankle.y-side.heelHeight,toe.y-side.toeHeight)-baseY;
            toe=foot.Turn(ankle,toe,clear,down,folk9Dt);
            turn=Quaternion.AngleAxis(foot.turn,Vector3.up);
            var move=foot.Solve(ankle,toe,ankle.y-side.heelHeight-baseY,toe.y-side.toeHeight-baseY,Vector3.Dot(ankle-side.thigh.position,walker.forward),down,
                folk9Gait.move>.5f?.24f:.12f,!other,folk9Dt);
            lift=foot.lift;side.planted=foot.Planted;
            return move;
        }
    }
}
