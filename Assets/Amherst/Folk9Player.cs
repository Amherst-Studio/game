using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // The player on foot: Epic's standing, starting, walking, running and stopping clips.
    // The stance clock advances the gait. Distance selects entry and exit poses.
    public sealed partial class Homecoming
    {
        readonly Folk9Body[] folk9Travelers=new Folk9Body[4];
        readonly Folk9Pose folk9Me=new Folk9Pose();
        Folk9Gait folk9Gait;
        ref Folk9Foot folk9Left=>ref anim124Floor.left;
        ref Folk9Foot folk9Right=>ref anim124Floor.right;
        float folk9Metres,folk9Clock,folk9Dt,folk9TurnWait;
        int folk9Traveler=-1;
        bool folk9Turning;
        readonly Folk9Fade folk9Fade=new Folk9Fade();
        Anim124Weight anim124Weight;
        Folk9Soles anim124Floor;
        float anim124TurnRate,anim124LookWait,anim124LookTime;
        int anim124Passer=-1,anim124Idle;
        float anim124IdleTime,anim124LookYaw;
        enum Step20{Rest,Start,Move,Stop}
        Step20 step20;
        Folk9Clip step20Clip;
        float step20Metres,step20Phase,step20Rest;
        int step20Count;                       // a new clip is a new blend
        // Read by the probe.
        internal string Step20Name=>step20+(step20Clip==null?"":" "+step20Clip.name);

        void Step20Go(Step20 next,Folk9Clip clip){
            if(next==Step20.Rest&&step20!=next)anim124Idle=(anim124Idle+1)%3;
            step20=next;step20Clip=clip;step20Metres=0;step20Phase=0;step20Rest=0;step20Count++;
        }
        // Hand off before the run's fast toe-off.
        float walk23From,walk23In,walk23Out;
        // The stop, and the moment in it, whose feet and remaining metres match now.
        void Step20Brake(Folk9Library.Set set,float feet,float left){
            Folk9Clip best=null;float at=0,least=1e9f;
            int support=(folk9Left.Planted?1:0)|(folk9Right.Planted?2:0);
            for(int k=0;k<4;k++){
                if(k<2&&folk9Gait.speed<2.4f)continue;
                var clip=set[k switch{0=>"run_stop",1=>"run_stop_other",2=>"walk_stop",_=>"walk_stop_other"}];
                float whole=clip.Travelled(1);
                for(int i=0;i<=60;i++){
                    float p=i/60f,rest=whole-clip.Travelled(p);
                    if(rest<.02f)break;
                    float off=Mathf.Abs(Mathf.Repeat(clip.StrideAt(p)-feet+.5f,1)-.5f);
                    float cost=off+Mathf.Abs(rest-left)*3;
                    if(support!=0&&(clip.Contact(p)&support)==0)cost+=.5f;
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
            bool snap=dt>.25f||folk9Traveler!=traveler||anim124Weight.Cut(walker.position);
            if(snap){
                Weight134Release();
                folk9Traveler=traveler;folk9Metres=0;anim128Player.Reset();folk9Fade.Reset();
                anim124Weight=default;anim124Floor.Clear();anim124TurnRate=anim124LookTime=folk9TurnWait=0;
                folk9Gait.Reset48(pace>0?FootSpeed(runWeight>.5f):0,0);folk9Gait.move=pace;folk9Turning=false;
                Step20Go(pace>.5f?Step20.Move:Step20.Rest,null);
            }
            folk9Dt=snap?0:dt;
            float metres=0;
            if(folk9Dt>0){metres=folk9Metres;folk9Metres=0;}
            float actual=folk9Dt>0?metres/folk9Dt:pace*folk9Gait.speed,size=body.ratio;
            bool wants=Move10Active&&!OnThreshold?m10InDir.sqrMagnitude>.01f:actual>.2f;
            // A reversal uses the same stop and start as lifting and pressing the stick.
            bool physical=Weight134OnFoot;
            ref var b=ref Weight134Motion;
            if(physical){
                if(b.Braking||b.Turning||Weight134Waiting)wants=false;
                if(b.Starting&&!b.Turning)wants=true;
            }
            bool started=actual>.1f||Weight134OnFoot&&Weight134Motion.Active;
            bool fast=actual>2.4f||Move10Active&&wants&&(m10InRun||m10InJog);
            folk9Clock+=folk9Dt;step20Rest+=folk9Dt;
            float whole23=folk9Gait.Step(set,null,actual,step20==Step20.Move&&!Weight134OnFoot?metres:0,size,folk9Dt),into=0;
            if(step20==Step20.Move&&Weight134OnFoot&&folk9Dt>0)
                folk9Gait.Anim128Phase(b.Cycle);
            var step131From=step20;
            switch(step20){
                case Step20.Rest:
                    if(wants&&started)Walk23Go(set,fast,rig);
                    else if(!wants&&actual>.8f)Step20Go(Step20.Move,null);      // carried along (a landing, a script)
                    break;
                case Step20.Start:
                    float feet=folk9Gait.phase;
                    float own=Mathf.Min(step20Clip.PhaseAt(step20Clip.Travelled(step20Phase)+metres/size),
                        step20Phase+Walk23Rush*folk9Dt/step20Clip.length);
                    if(physical){
                        // Distance selects the start pose. The supporting shoe selects the loop sample.
                        float progress=b.Steps-Weight134First+b.Phase;
                        into=Move10Ease(.54f,fast?1.42f:1.78f,progress);
                        step20Phase=Mathf.Max(step20Phase,own);
                        feet=b.Cycle;
                        folk9Gait.Anim128Phase(feet);
                    }else{
                        into=Move10Ease(walk23From+walk23In,walk23From+walk23Out,feet);
                        feet+=Mathf.Lerp(Mathf.Max(0,step20Clip.StrideAt(own)-step20Clip.StrideAt(step20Phase)),metres/whole23,into);
                        folk9Gait.Anim128Phase(feet);step20Phase=Mathf.Max(step20Phase,step20Clip.PhaseOfStride(feet));
                    }
                    if(!wants){
                        into=0;
                        if(physical&&actual<.44f)Step20Go(Step20.Rest,null);
                        else if(Step20Left(actual)/size<=Step20Room)Step20Brake(set,feet,Step20Left(actual)/size);
                        else Step20Go(Step20.Move,null);
                    }else if(into>=1||step20Phase>=.99f){
                        // A short start can run out of clip before it has yielded the whole pose.
                        if(into<1)step20Count++;
                        step20=Step20.Move;step20Clip=null;step20Rest=0;
                    }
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
                        if(actual>1){folk9Gait.Anim128Phase(Mathf.Repeat(step20Clip.StrideAt(step20Phase),60));Step20Go(Step20.Move,null);}
                        else Walk23Go(set,fast,rig);
                    }else if(step20Phase>=.97f&&actual<.05f)Step20Go(Step20.Rest,null);
                    break;
            }
            var pose=folk9Me;pose.Begin(true);
            if(step20==Step20.Rest){
                anim124IdleTime+=folk9Dt;
                if(anim124IdleTime>5.5f+traveler*.37f){
                    anim124IdleTime=0;anim124Idle=(anim124Idle+1)%3;step20Count++;
                }
            }else anim124IdleTime=0;
            var idle=set[anim124Idle switch{1=>"idle_breathe_01",2=>"idle_neutral_03",_=>"idle_neutral_01"}];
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
            if(physical&&Weight134Lower>0)pose.Over(set["crouch_idle"],0,Weight134Lower*.84f);
            // Only the airborne clips need the mixer to keep playing the old motion.
            folk9Fade.Blend(pose,100,.22f,folk9Dt);
            if(step20!=Step20.Rest)folk9Gait.contact=folk9Fade.Anim124Contact(pose,folk9Gait.contact);
            if(Switch30Weight>0)Switch30Layer(pose,traveler,Switch30Weight);
            pose.Apply(body);
#if AMHERST_TESTS
            long began134=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            anim124Weight.Apply(rig,walker,actual,folk9Clock,folk9Dt,ref folk9Left,ref folk9Right,0);
            float seconds=step20==Step20.Rest?.32f:step20==Step20.Start?.18f:.21f;
            bool step131Settle=step131From!=step20&&(step131From==Step20.Rest||step131From==Step20.Stop||step20==Step20.Rest);
            folk9Gait.contact=anim128Player.Apply(body,100+step20Count,seconds,folk9Dt,folk9Gait.contact,step131Settle);
            Folk9Turn(folk9Dt);
            Anim124Look(folk9Dt);
#if AMHERST_TESTS
            Weight134ActionCost+=System.Diagnostics.Stopwatch.GetTimestamp()-began134;
            Weight134ActionSamples++;
#endif
            return physical?b.Grade:0;
        }
        int Weight134First;
        void Walk23Go(Folk9Library.Set set,bool fast,CastRig rig){
            Weight134First=Weight134Motion.Steps;
            Step20Go(Step20.Start,StartClip48(rig,set,fast));
            // Not from its first moment: the weight is still being gathered there, and the body is off already.
            step20Phase=step20Clip.PhaseAt(.012f);folk9Gait.phase=walk23From=step20Clip.StrideAt(step20Phase);
            // Hand off in single support, before the next heel strike.
            float landing=Mathf.Round(walk23From*2)*.5f;
            walk23In=fast?.06f:.3f;
            walk23Out=landing+(fast?.34f:.84f)-walk23From;
        }
        // Move the hips first. Shoulders follow the push, while the head stays nearly level.
        struct Anim124Weight {
            Vector3 at,forward,load,rate;
            float speed,lean,leanRate,twist,twistRate,leftYaw,rightYaw;
            internal bool Cut(Vector3 p)=>forward!=default&&(p-at).sqrMagnitude>1;
            internal void Apply(CastRig rig,Transform root,float actual,float clock,float dt,
                ref Folk9Foot left,ref Folk9Foot right,float carry){
                Vector3 f=root.forward,r=root.right;
                at=root.position;
                if(forward==default||dt<=0||Game&&root==Game.walker&&Game.Weight134OnFoot){forward=f;speed=actual;return;}
                float yaw=Mathf.Atan2(Vector3.Dot(Vector3.Cross(forward,f),Vector3.up),Vector3.Dot(forward,f))*Mathf.Rad2Deg;
                float push=Mathf.Clamp((actual-speed)/dt,-10,9);
                speed=actual;forward=f;
                float bend=Mathf.Clamp(yaw/(dt*170),-1,1);
                // The inside shoe opens first. The other catches up after touchdown.
                leftYaw=left.Planted?leftYaw+yaw:0;
                rightYaw=right.Planted?rightYaw+yaw:0;
                if(actual<.65f&&left.Planted&&right.Planted){
                    if(leftYaw< -13||leftYaw>24)left.Anim124Pivot();
                    else if(rightYaw>13||rightYaw< -24)right.Anim124Pivot();
                }
                float support=left.Stepping?1:right.Stepping?-1:left.Planted==right.Planted?0:left.Planted?-1:1;
                float idle=1-Mathf.SmoothStep(0,1,actual*2);
                float breath=Mathf.Sin(clock*1.62f+rig.posture);
                float shift=idle*.021f*Mathf.Sin(clock*.87f+rig.posture+.4f*breath);
                var target=new Vector3(.017f*support-.024f*bend+shift,
                    -.003f*Mathf.Abs(push)-.014f*Mathf.Abs(bend)+idle*.003f*breath,.003f*push);
                load=Vector3.SmoothDamp(load,target,ref rate,.085f,1,dt);
                twist=Mathf.SmoothDamp(twist,7*bend,ref twistRate,.065f,160,dt);
                lean=Mathf.SmoothDamp(lean,push*.62f+carry+idle*.65f*breath,ref leanRate,.13f,110,dt);
                rig.pelvis.position+=r*load.x+Vector3.up*load.y+f*load.z;
                rig.pelvis.rotation=Quaternion.AngleAxis(twist,Vector3.up)*rig.pelvis.rotation;
                var chest=Quaternion.AngleAxis(lean,r)*Quaternion.AngleAxis(-twist*.65f,f);
                rig.spine.rotation=chest*Quaternion.AngleAxis(-twist*.8f,Vector3.up)*rig.spine.rotation;
                rig.head.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(chest),.72f)*rig.head.rotation;
            }
        }
        // Only scan occupied near slots, and leave a pause between people.
        void Anim124Look(float dt){
            anim124LookTime-=dt;anim124LookWait-=dt;
            if(step20!=Step20.Rest||inspecting||Anim125Directed||anim125Talking||folkPoolUser==null){anim124LookTime=0;return;}
            if(anim124LookWait>0)return;
            anim124LookWait=.32f;
            float best=20;int last=anim124Passer;
            for(int i=0;i<folkPoolUser.Length;i++){
                int slot=folkPoolUser[i];
                if(slot<0)continue;
                var f=folks[slot];var offset=f.map-player;
                if(!f.alive||f.id==last||f.vel.sqrMagnitude<.25f||offset.sqrMagnitude>=best||f.rag!=null)continue;
                float angle=Angle(bodyAngle,Heading(offset))*Mathf.Rad2Deg;
                if(Mathf.Abs(angle)>64)continue;
                best=offset.sqrMagnitude;anim124Passer=f.id;anim124LookYaw=angle*.56f;
                anim124LookTime=.85f;anim124LookWait=3.4f;
            }
        }
        // Keep running until the stop clip can cover the remaining distance.
        const float Step20Room=.5f;
        float Step20Left(float speed)=>Weight134OnFoot?Weight134Motion.StopDistance(speed,Weight134Floor):0;
        // How far a start or stop may run ahead of its own pace to keep up with the ground.
        const float Walk23Rush=1.6f;
        // These actions set bodyAngle themselves. The planted shoes still step around with the body.
        bool Anim125Directed=>OnThreshold||ShopCart.Pushing||guns27Aiming||Board18Busy||PondAiming||PondThrowTime>=0||
            shelter28Doing!=Shelter28Job.None||Hoops21Host.Hoops21Owns||street13Swing>=0||fight30Stomp>=0;
        bool anim125Talking;
        void Folk9Turn(float dt){
            anim125Talking=false;
            if(pace>0||inspecting||Anim125Directed||m10InDir.sqrMagnitude>.01f){
                folk9Turning=false;folk9TurnWait=anim124TurnRate=0;return;
            }
            float target=heading+gaze;
            if(current22.scene!=null&&current22.Exchange&&TalkBody22(current22.a,out var at,out _)&&
                (at-player).sqrMagnitude>.01f){
                target=Heading(at-player);
                anim125Talking=true;
            }
            float off=Angle(bodyAngle,target);
            if(anim125Talking){
                folk9Turning=false;folk9TurnWait=0;
            }else{
                if(floor!=null){folk9Turning=false;folk9TurnWait=anim124TurnRate=0;return;}
                folk9TurnWait=Mathf.Abs(off)>1.9f?folk9TurnWait+dt:0;
                if(folk9TurnWait>.6f)folk9Turning=true;
                if(!folk9Turning){anim124TurnRate=0;return;}
            }
            if(Weight134OnFoot){
                Weight134Look=true;
                Weight134TurnGoal=target;
            }else{
                float step=Mathf.SmoothDampAngle(0,off*Mathf.Rad2Deg,ref anim124TurnRate,.15f,180,dt);
                bodyAngle+=step*Mathf.Deg2Rad;
            }
            if(Mathf.Abs(off)<Mathf.Deg2Rad&&(!Weight134OnFoot||Mathf.Abs(Weight134Motion.YawRate)<.05f)){
                folk9Turning=false;anim124TurnRate=0;
            }
        }

    }
}
