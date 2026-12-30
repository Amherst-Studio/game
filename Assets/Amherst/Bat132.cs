using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool bat132Active,bat132Queued;

        bool Bat132Allowed(bool can){
            if(arms29Held==2)can&=!Cine132Active&&Arms29CanHold&&!Board18Busy&&!Move10Busy;
            if(bat132Active&&(!can||arms29Held!=2||street13Swing<0))Bat132Cancel();
            return can;
        }

        void Bat132Cancel(){
            if(bat132Active){
                street13Swing=-1;
                street13Landed=false;
                swingCarry38=0;
            }
            bat132Surface=bat132Queued=bat132Active=false;
            if(activePerson!=null)activePerson.bat132=default;
        }

        // Root space, in meters from the shoulders. Keep yaw unwrapped through the backswing.
        readonly struct Bat132Key {
            internal readonly float time;
            internal readonly Vector3 turn,shift,hand,shaft;
            internal Bat132Key(float time,Vector3 turn,Vector3 shift,Vector3 hand,Vector3 shaft){
                this.time=time;this.turn=turn;this.shift=shift;this.hand=hand;this.shaft=shaft;
            }
        }
        const float Bat132Ready=.075f,Bat132Step=.115f,Bat132Drive=.155f,Bat132Wrap=.365f;
        static readonly Bat132Key[] bat132Keys={
            // Pelvis, ribs, shoulders. Shift toward the back shoe before driving off its toe.
            new(Bat132Ready,new(48,54,60),new(.015f,-.072f,-.025f),new(.295f,-.085f,.100f),new(191,54,0)),
            new(.098f,new(56,62,68),new(.060f,-.086f,-.087f),new(.322f,-.056f,.057f),new(184,47,0)),
            new(Bat132Step,new(49,64,72),new(.078f,-.092f,-.110f),new(.338f,-.047f,.036f),new(174,41,0)),
            new(.130f,new(36,59,73),new(.064f,-.094f,-.086f),new(.338f,-.047f,.036f),new(161,35,1)),
            new(Bat132Drive,new(17,39,55),new(.032f,-.090f,-.024f),new(.326f,-.139f,.180f),new(132,22,4)),
            new(.185f,new(1,14,27),new(-.013f,-.069f,.038f),new(.175f,-.264f,.365f),new(75,5,15)),
            new(.220f,new(-12,-6,0),new(-.056f,-.044f,.094f),new(0,-.185f,.462f),new(0,0,24)),
            new(.265f,new(-27,-34,-42),new(-.080f,-.050f,.114f),new(-.246f,-.125f,.330f),new(-85,9,36)),
            new(.310f,new(-36,-50,-64),new(-.082f,-.062f,.111f),new(-.351f,-.024f,.139f),new(-154,23,40)),
            new(Bat132Wrap,new(-40,-57,-75),new(-.082f,-.066f,.097f),new(-.344f,.024f,.021f),new(-211,34,41)),
            // Bring the barrel over the hands on the return so it clears the head.
            new(.455f,new(-29,-44,-52),new(-.061f,-.071f,.063f),new(-.319f,.004f,.122f),new(-196,69,28)),
            new(.555f,new(14,1,-8),new(-.014f,-.083f,.004f),new(-.012f,-.151f,.392f),new(-183,114,9)),
            new(.635f,new(40,43,39),new(.009f,-.078f,-.018f),new(.231f,-.123f,.261f),new(-174,81,1)),
            new(.700f,new(48,54,60),new(.015f,-.072f,-.025f),new(.295f,-.085f,.100f),new(-169,54,0))
        };

        // Shared derivatives keep the barrel moving through contact without overshooting the extrema.
        static Vector3 Bat132Curve(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float before,float after,float t){
            static float Slope(float x,float y)=>x*y>0?2*x*y/(x+y):0;
            static Vector3 Tangent(Vector3 x,Vector3 y)=>new(Slope(x.x,y.x),Slope(x.y,y.y),Slope(x.z,y.z));
            var v=c-b;
            return b+v*(t*t*(3-2*t))+t*(1-t)*((1-t)*Tangent((b-a)*before,v)-t*Tangent(v,(d-c)*after));
        }
        static Bat132Key Bat132Sample(float time){
            var k=bat132Keys;
            int i=0;
            while(i<k.Length-2&&time>k[i+1].time)i++;
            var a=k[Mathf.Max(0,i-1)];var b=k[i];var c=k[i+1];var d=k[Mathf.Min(k.Length-1,i+2)];
            float span=c.time-b.time,t=Mathf.Clamp01((time-b.time)/span);
            float l=span/Mathf.Max(.001f,b.time-a.time),r=span/Mathf.Max(.001f,d.time-c.time);
            Vector3 Curve(Vector3 p,Vector3 q,Vector3 s,Vector3 u)=>Bat132Curve(p,q,s,u,l,r,t);
            return new Bat132Key(time,Curve(a.turn,b.turn,c.turn,d.turn),Curve(a.shift,b.shift,c.shift,d.shift),
                Curve(a.hand,b.hand,c.hand,d.hand),Curve(a.shaft,b.shaft,c.shaft,d.shaft));
        }

        struct Bat132State {
            internal int frame;
            internal float elapsed,rest,stance,join,clock,late,raised,startRaise;
            internal bool live,fromCarry;
            internal Vector3 origin;
            internal Quaternion facing;
            internal Bat132Foot left,right;
            internal Matrix4x4 pose;
        }
        struct Bat132Foot {
            internal Vector3 start,ready,goal,toe;
            internal Quaternion rotation,plant;
        }
        static float Bat132Ease(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));

        Matrix4x4 Bat132Fighter(CastRig rig,float elapsed,float pace){
            float duration=Arms29.Rows[2].swing;
            return Arms29HoldTool(rig,2,elapsed<duration?elapsed/duration:-1,pace);
        }

        // Spread the fraction of a frame between the hit clock and the display over the whole cut.
        static float Bat132Display(ref Bat132State s,float time,float hit,float dt){
            if(time<0){s.clock=-1;s.late=0;return -1;}
            if(s.clock<0||time<s.clock-.1f){
                s.startRaise=s.raised;
                s.fromCarry=s.raised<1;
                s.late=0;
            }
            if(time<hit&&dt>.0001f){
                float frames=Mathf.Ceil((hit-time)/dt-.0001f);
                float offset=Mathf.Clamp(time+frames*dt-hit,0,.035f);
                s.late=time<.09f?offset:Mathf.MoveTowards(s.late,offset,dt*.15f);
            }else if(s.clock<hit)s.late=time-hit;
            s.clock=time;
            float peak=hit+s.late;
            if(time>=hit&&time<=peak+.00001f)return hit;
            return time-s.late*Bat132Ease(.09f,peak,time)*(1-Bat132Ease(peak,Bat132Wrap,time));
        }

        Matrix4x4 Bat132Hold(CastRig rig,float phase,float speed){
            ref var state=ref rig.bat132;
            ref readonly var bat=ref Arms29.Rows[2];
            float dt=ride19Dt;
            bool mine=rig==activePerson;
            bool fresh=!state.live||state.frame<Time.frameCount-1;
            if(!fresh&&(dt<=0||state.frame==Time.frameCount)){
                state.frame=Time.frameCount;
                return state.pose;
            }
            if(fresh)state=new Bat132State{live=true,clock=-1,elapsed=-1,rest=3};
            float seconds=phase<0?-1:phase*bat.swing;
            if(mine&&phase>=0)seconds=street13Swing;
            float time=Bat132Display(ref state,seconds,bat.lands,dt);
            if(time>=0){
                if(state.elapsed<Bat132Drive&&time>=Bat132Drive&&!Valley.Headless&&On(Valley.Sys.Audio))
                    Fx76("bat",rig.right.wrist.position);
                state.rest=0;
            }else{
                if(state.elapsed>=0&&state.elapsed<bat.swing-.12f)state.rest=3;
                state.rest=Mathf.Min(3,state.rest+dt);
            }
            state.elapsed=time;state.frame=Time.frameCount;
            float raise=time<0?1-Bat132Ease(2.60f,3,state.rest):
                Mathf.Lerp(state.startRaise,1,Bat132Ease(0,Bat132Ready,time));
            state.raised=raise;
            state.join=Bat132Ease(.06f,.98f,raise);
            // A second blow starts coiling immediately from the raised stance.
            float poseTime=time;
            if(time>=0&&time<Bat132Step)
                poseTime+=Bat132Ready*state.startRaise*(1-time/Bat132Step);
            // Ease the barrel to rest on the hit, even when two ticks straddle the same pose.
            float offset=poseTime-bat.lands;
            float brake=Mathf.Clamp01(1-Mathf.Abs(offset)/.052f);
            var key=Bat132Sample(poseTime-offset*brake*brake);
            Bat132Body(rig,key,raise,speed,dt);
            state.pose=Bat132Grip(rig,key,raise,mine&&onFootView?lens.transform:null);
            return state.pose;
        }


        float Bat132Floor(CastRig rig,Vector3 point){
            float y=rig.body.position.y;
            if(rig!=activePerson)return GuestFloor48(point,y);
            if(Move10Active)return Move10Top(Move10Map(point),y,y+.23f,.012f);
            return FootSurface(point);
        }

        bool Bat132Clear(Vector3 at){
            var p=Move10Map(at);
            return !Move10House(p,.085f)&&!Move10Wall(p,at.y)&&!BridgeBarrier(p,.085f);
        }
        // Start at the shoe placed by PlantFeet. Shorten the step at a wall or a stair edge.
        Bat132Foot Bat132Plant(CastRig rig,BodySide leg,float width){
            var root=rig.body;
            float size=rig.WorldSize;
            var start=leg.ankle.position;
            var rotation=leg.ankle.rotation;
            var toe=leg.toe.position-start;
            var rest=root.rotation*leg.restFoot;
            var flat=Vector3.ProjectOnPlane(rest*Quaternion.Inverse(rotation)*toe,Vector3.up);
            var result=new Bat132Foot{start=start,ready=start,goal=start,toe=toe,rotation=rotation,plant=rotation};
            float sole=Mathf.Clamp(start.y-Bat132Floor(rig,start),.045f*size,.16f*size);
            var offset=root.rotation*new Vector3(leg.sign*width*.32f,0,-leg.sign*width*.39f);
            var ready=root.position+offset;
            var goal=ready+(leg.sign<0?root.forward*.115f*size:Vector3.zero);
            for(int i=4;i>0;i--){
                var a=Vector3.Lerp(start,ready,i*.25f);
                var b=Vector3.Lerp(start,goal,i*.25f);
                float heel=Bat132Floor(rig,b),tip=Bat132Floor(rig,b+flat);
                if(Mathf.Abs(heel-tip)>.065f||Mathf.Abs(heel-root.position.y)>.21f)continue;
                b.y=heel+sole;
                a.y=Bat132Floor(rig,a)+sole;
                if(Mathf.Abs(Bat132Floor(rig,a+flat)-a.y+sole)>.065f||
                    !Bat132Clear(b)||!Bat132Clear(b+flat)||!Bat132Clear(a)||!Bat132Clear(a+flat))continue;
                var tilt=flat.sqrMagnitude>.001f?Quaternion.FromToRotation(flat,flat+Vector3.up*(tip-heel)):Quaternion.identity;
                result.ready=a;result.goal=b;
                result.plant=tilt*rest;
                break;
            }
            return result;
        }

        static void Bat132Shoe(BodySide leg,in Bat132Foot foot,float step,float lift,float heel,
            float weight,Vector3 right,out Vector3 goal,out Quaternion turn){
            var sole=Quaternion.Slerp(foot.rotation,foot.plant,weight);
            turn=Quaternion.AngleAxis(heel*weight,right)*sole;
            var offset=Quaternion.Inverse(foot.rotation)*foot.toe;
            var pivot=sole*offset-turn*offset;
            var plant=Vector3.Lerp(foot.ready,foot.goal,step);
            goal=Vector3.Lerp(leg.ankle.position,plant,weight)+pivot+Vector3.up*lift;
        }

        void Bat132Body(CastRig rig,in Bat132Key k,float raise,float speed,float dt){
            ref var state=ref rig.bat132;
            var root=rig.body;var up=Vector3.up;
            var l=rig.left;var r=rig.right;
            float size=rig.WorldSize;
            bool standing=speed<.16f&&!(rig==activePerson&&Move10Busy);
            if(state.stance>0&&((root.position-state.origin).sqrMagnitude>.18f*.18f||
                Quaternion.Angle(state.facing,root.rotation)>32))standing=false;
            if(state.stance==0&&standing&&raise>0){
                state.origin=root.position;state.facing=root.rotation;
                float width=Mathf.Clamp(Vector3.Distance(l.upper.position,r.upper.position)*1.3f,.44f*size,.56f*size);
                state.left=Bat132Plant(rig,l,width);
                state.right=Bat132Plant(rig,r,width);
            }
            state.stance=Mathf.MoveTowards(state.stance,standing&&raise>0?1:0,dt*(state.fromCarry&&k.time>=0?16:9));
            float weight=Mathf.SmoothStep(0,1,state.stance)*raise;
            if(raise<=0)return;
            var head=rig.head.rotation;
            var hip=rig.pelvis;
            var la=l.ankle.position;var ra=r.ankle.position;
            var lt=l.ankle.rotation;var rt=r.ankle.rotation;
            var left=l.thigh.rotation;var right=r.thigh.rotation;
            var leftKnee=l.knee.rotation;var rightKnee=r.knee.rotation;
            float step=Bat132Ease(Bat132Ready,Bat132Drive,k.time)*(1-Bat132Ease(.465f,.63f,k.time));
            float heel=32*Bat132Ease(Bat132Drive,.227f,k.time)*(1-Bat132Ease(.395f,.55f,k.time));
            if(weight>0){
                float lift=.112f*Mathf.Sin(Mathf.PI*step);
                // Pick the feet up in succession on the way into and out of the stance.
                float rear=Bat132Ease(0,.60f,weight),lead=Bat132Ease(.42f,1,weight);
                Bat132Shoe(l,state.left,step,(lift*weight+.032f*Mathf.Sin(Mathf.PI*lead))*size,0,
                    lead,root.right,out la,out lt);
                Bat132Shoe(r,state.right,0,.041f*Mathf.Sin(Mathf.PI*rear)*size,heel,
                    rear,root.right,out ra,out rt);
            }
            float yaw=k.turn.x*raise*Mathf.Lerp(.40f,1,weight);
            hip.rotation=Quaternion.AngleAxis(yaw,up)*hip.rotation;
            hip.position+=root.rotation*k.shift*(size*weight);
            // Cancel the inherited hip turn before blending the planted leg over the stride.
            l.thigh.rotation=left;r.thigh.rotation=right;
            if(weight>0){
                float drop=Mathf.Max(Folk9Drop(l,la,.30f),Folk9Drop(r,ra,.30f));
                hip.position-=up*(drop*weight);
                void Leg(BodySide leg,Vector3 goal,Quaternion foot,Quaternion thigh,Quaternion knee){
                    var ankle=leg.ankle.rotation;
                    var pole=Quaternion.AngleAxis(yaw*.58f+leg.sign*12,up)*root.forward;
                    // A high tread can fold the raised knee. Limit flexion to the rig's 140 degrees.
                    var line=goal-leg.thigh.position;
                    float thighLength=Vector3.Distance(leg.thigh.position,leg.knee.position);
                    float shin=Vector3.Distance(leg.knee.position,leg.ankle.position);
                    float min2=thighLength*thighLength+shin*shin+2*thighLength*shin*Mathf.Cos(140*Mathf.Deg2Rad);
                    if(line.sqrMagnitude<min2)goal=leg.thigh.position+line.normalized*Mathf.Sqrt(min2);
                    Reach(leg.thigh,leg.knee,leg.ankle,goal,pole);
                    if(weight<1){
                        leg.thigh.rotation=Quaternion.Slerp(thigh,leg.thigh.rotation,weight);
                        leg.knee.rotation=Quaternion.Slerp(knee,leg.knee.rotation,weight);
                    }
                    leg.ankle.rotation=Quaternion.Slerp(ankle,foot,weight);
                }
                Leg(l,la,lt,left,leftKnee);Leg(r,ra,rt,right,rightKnee);
            }
            rig.spine.rotation=Quaternion.AngleAxis(k.turn.y*raise-yaw,up)*rig.spine.rotation;
            var chest=rig.named["Bip01 Spine2"];
            chest.rotation=Quaternion.AngleAxis((k.turn.z-k.turn.y)*raise,up)*chest.rotation;
            // Some idle clips put the rear shoulder ahead of the lead hand.
            // Square the shoulder line to the grip before either arm runs out of reach.
            float strike=Bat132Ease(.15f,.22f,k.time)*(1-Bat132Ease(.22f,.305f,k.time));
            if(strike>0){
                var span=Vector3.ProjectOnPlane(r.upper.position-l.upper.position,up);
                float yaw134=Vector3.SignedAngle(span,root.right,up);
                float spacing=WeaponGrip81(2).left77.z-WeaponGrip81(2).right77.z;
                float lead=Mathf.Asin(Mathf.Clamp(spacing*.75f*size/Mathf.Max(.01f,span.magnitude),0,.4f))*Mathf.Rad2Deg;
                chest.rotation=Quaternion.AngleAxis(Mathf.Clamp(yaw134+lead,0,36)*strike,up)*chest.rotation;
            }
            if(rig.named.TryGetValue("Bip01 Neck",out var neck))
                neck.rotation=Quaternion.AngleAxis(-k.turn.z*.52f*raise,up)*neck.rotation;
            rig.head.rotation=Quaternion.Slerp(head,root.rotation*Quaternion.Inverse(rig.face61),raise);
        }


        Matrix4x4 Bat132Grip(CastRig rig,in Bat132Key k,float raise,Transform view){
            ref readonly var g=ref WeaponGrip81(2);
            var arm=rig.right;var support=rig.left;
            var root=rig.body;
            var space=view?view:root;
            float scale=rig.WorldSize;
            float radius=g.radius77*scale,second=g.leftRadius77*scale;
            var shoulder=(arm.upper.position+support.upper.position)*.5f;
            var hand=k.hand;
            // Straight ahead is the damage ray, even while the weight is on the front shoe.
            float strike=Bat132Ease(.17f,.22f,k.time)*(1-Bat132Ease(.22f,.28f,k.time));
            if(!view)hand.x-=Vector3.Dot(shoulder-root.position,root.right)*strike/scale;
            var carry=rig.pelvis.position+root.rotation*new Vector3(.307f,-.087f,.132f)*scale;
            var center=Vector3.Lerp(carry,shoulder+root.rotation*hand*scale,raise);
            // Lift through vertical instead of sweeping sideways past a bystander on the draw.
            float yaw=Mathf.Lerp(18,k.shaft.x-180,raise);
            float pitch=Mathf.Lerp(-36,180-k.shaft.y,raise);
            if(view){
                // Keep the grip in the lower half of the frame while it crosses the sight line.
                var screen=new Vector3(hand.x*.63f,-.106f+hand.y*.22f,.315f+hand.z*.24f);
                center=view.position+view.rotation*Vector3.Lerp(new Vector3(.177f,-.176f,.373f),screen,raise)*scale;
                viewRig79=rig;
                rightRest79=arm.upper.localPosition;leftRest79=support.upper.localPosition;
            }
            var turn=space.rotation*Quaternion.Euler(-pitch,yaw,180);
            var axis=turn*Vector3.forward;
            var lever=turn*(g.left77-g.right77)*scale;
            var outside=space.right;
            var up=space.up;
            // Roll the palms around the shaft, not around the wrists.
            var along=turn*Quaternion.AngleAxis(Mathf.Lerp(-22,12+k.shaft.z,raise),Vector3.forward)*Vector3.up;
            var direction=turn*Quaternion.AngleAxis(-12-k.shaft.z,Vector3.forward)*Vector3.up;
            float join=rig.bat132.join;
            Arms29Collar(rig,arm,center-arm.upper.position,6+raise*17);
            Arms29Collar(rig,support,center+lever-support.upper.position,join*24);
            if(!view){
                // Project the rigid handle into both reach spheres before closing either hand.
                for(int i=0;i<4;i++){
                    var correction=SupportCorrection77(arm,center,axis,along,radius,.969f);
                    center+=correction;
                    if(join<=0)break;
                    var other=SupportCorrection77(support,center+lever,axis,direction,second,.969f)*join;
                    center+=other;
                    if(other.sqrMagnitude+correction.sqrMagnitude<1e-8f)break;
                }
            }
            Grip77(arm,center,outside*.82f-up,along,axis,radius,row79:2,shaft79:axis,view79:view);
            center=Center77(arm,radius);
            if(join>0){
                var start=support.upper.localPosition;
                Grip77(support,center+lever,-outside*.84f-up,direction,axis,second,join,row79:2,shaft79:axis,view79:view);
                if(view&&join<1)support.upper.localPosition=Vector3.Lerp(start,support.upper.localPosition,join);
            }
            return Matrix4x4.TRS(center-turn*g.right77*scale,turn,Vector3.one*scale);
        }


        // A surface blow has no victim. The host repeats the short trace from the last foot packet.
        readonly double[] bat132NextSurface=new double[Net16Session.MaxPeers];
        bool bat132Surface;
        partial void Coop29HearPose(int seat,in Coop29Pose pose){
            if(pose.held!=Arms29.Rows[2].wire||pose.pose!=3||pose.aim!=91||pose.phase>Coop29Phase(.42f/Arms29.Rows[2].swing)||
                pose.phase<Coop29Phase(Arms29.Rows[2].lands/Arms29.Rows[2].swing)||
                Coop16Now<bat132NextSurface[seat])return;
            var guest=coop16Guests[seat];
            if((guest.flags&(F16Walking|F16Down|F16Riding|F16Indoors))!=F16Walking)return;
            bat132NextSurface[seat]=Coop16Now+Arms29.Rows[2].swing*.7;
            Bat132Surface(Fix126GuestFeet(seat),Direction(guest.heading),seat);
        }

        bool Bat132Surface(Vector3 feet,Vector2 dir,int seat){
            var ahead=new Vector3(dir.x,0,-dir.y);
            var hit=Guns27Block(feet+Vector3.up*1.16f,ahead,Arms29.Rows[2].range,true);
            if(hit.kind!=3||hit.wreck31Car.key==0)return false;
            var car=hit.wreck31Car;
            var local=Quaternion.Inverse(car.turn)*(hit.point-car.at);
            bool glass=Net124Material(hit)==1;
            bool lamp=local.z>car.length*.39f&&Mathf.Abs(local.x)>car.width*.18f;
            if(!glass&&!lamp)return false;
            if(lamp)local.y=.67f;
            var point=car.at+car.turn*local;
            Net124Impact(3,glass?1:0,point,ahead);
            // Only bend the struck surface. Leave the drivetrain and tires alone.
            if(!coop16Client)Deform124Impact(car,Deform124Local(car,point,ahead,glass?4:5),0,seat);
            return true;
        }
    }
}
