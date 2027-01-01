using UnityEngine;

// The swimmer's figure, made in code over the standing clip. Crawl: the body rolls, one hand
// catches ahead and stays where it is in the water while the body passes it, comes back over
// the surface with the elbow high, six kicks to a stroke cycle, a breath on every third arm
// to alternating sides. Still: upright, shoulders at the water, sculling hands. Under: a
// two-arm sweep. Everything is measured on the figure's own arms and legs, so one code
// serves every character, the player's and the friends'.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Swim30Blend=.25f;                       // between any two states
        const float Swim30Reach=.9f,Swim30Finish=-.7f;       // hand ahead and behind the shoulder in arm lengths
        // An arm, a leg or the head never turns faster than this against the body (24 degrees a frame at 30 a second),
        // so a change of state sweeps the arm over instead of snapping it.
        const float Swim30Turning=720,Swim30Leaving=.45f;
        sealed class Swim30State {
            public float prone,under,enter,tilt,cycle,clock,pitch,lift,leaving;
            public CastRig owner;public Transform[] joints;public Quaternion[] last;public Vector3 pelvis;
            public Vector3 faceAxis,crownAxis;            // the head's own "ahead" and "up"
            // Read by the probe.
            public float breath,breathSide,period;
            public readonly bool[] pulling=new bool[2];public readonly float[] stroke=new float[2];
            // Arms: each bone's twist against its own direction in the standing pose, and the
            // rotations last shown (upper arm, forearm, hand on either side, the head, then thigh, calf, foot on either side).
            public readonly Quaternion[] calib=new Quaternion[4],shown=new Quaternion[13];
            public readonly Quaternion[] arms=new Quaternion[6];
            public bool settlingArms;
            public bool fresh=true;
            public void Start(){prone=under=enter=tilt=0;fresh=true;}
        }
        readonly Swim30State swim30Me=new Swim30State();
        float swim21Leaving{get=>swim30Me.leaving;set{swim30Me.leaving=value;swim30Me.settlingArms=false;}}
        float swim21Carry;

        void Swim21Posed(CastRig rig,float dt){
            var body=folk9Travelers[traveler]??=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
            var idle=folk9Library.players[body.gender].clips["own_idle"];
            if(m10Posed!=M10.Swim){
                swim30Me.Start();folk9Left.Clear();folk9Right.Clear();
                anim128Player.Reset();anim128Player.Apply(body,100,0,dt);
                fade308.Reset();
            }
            m10Posed=M10.Swim;player308.air=idle;player308.land=null;
            var pose=folk9Me;pose.Begin();pose.Add(idle,m10Time/idle.length,1);pose.Apply(body);
            rig.body.localPosition=Vector3.zero;

            bool under=swim21Dive>.35f;
            float tilt=under?swim21Rising?-32:I1Held(Cmd.Interact)||I1Held(Cmd.Dive)?22:0:0;
            // Swimming against a bank that does not give way is treading, not crawling.
            bool pushing=m10InDir.sqrMagnitude>.01f&&swim21Stuck<.4f;
            Swim30Shape(swim30Me,rig,walker.forward,walker.right,
                m10Vel.magnitude,pushing,swim21Surf,m10Y,swim21Dive,tilt,dt);
            anim128Player.Apply(body,(int)M10.Swim,Swim30Blend,dt);
            Swim30Keep(swim30Me,rig,walker.rotation);
        }
        // The figure has the standing pose and stands at 'foot'; this lays it into the water.
        void Swim30Shape(Swim30State s,CastRig rig,Vector3 F,Vector3 R,float speed,bool pushing,float surf,float bed,float dive,float wantTilt,float dt){
            var U=Vector3.up;var left=rig.left;var right=rig.right;
            float arm=Vector3.Distance(left.upper.position,left.lower.position)+Vector3.Distance(left.lower.position,left.wrist.position);
            float leg=Vector3.Distance(left.thigh.position,left.knee.position)+Vector3.Distance(left.knee.position,left.ankle.position);
            if(s.owner!=rig){                 // the first stroke, or another character since the last
                s.owner=rig;
                s.joints=new Transform[rig.named.Count];rig.named.Values.CopyTo(s.joints,0);s.last=new Quaternion[s.joints.Length];
                s.faceAxis=Quaternion.Inverse(rig.head.rotation)*F;s.crownAxis=Quaternion.Inverse(rig.head.rotation)*U;
                for(int i=0;i<2;i++){
                    var side=i==0?left:right;
                    var a=side.lower.position-side.upper.position;var b=side.wrist.position-side.lower.position;
                    s.calib[i*2]=Quaternion.Inverse(Quaternion.LookRotation(a,Vector3.ProjectOnPlane(F,a)))*side.upper.rotation;
                    s.calib[i*2+1]=Quaternion.Inverse(Quaternion.LookRotation(b,Vector3.ProjectOnPlane(F,b)))*side.lower.rotation;
                }
                s.fresh=true;
            }
            float step=dt/Swim30Blend;
            bool deep=dive>.35f;
            s.enter=Mathf.MoveTowards(s.enter,1,step);
            s.prone=Mathf.MoveTowards(s.prone,pushing||speed>.45f||deep?1:0,step);
            s.under=Mathf.MoveTowards(s.under,deep?1:0,step);
            s.tilt=Mathf.MoveTowards(s.tilt,wantTilt,dt*120);
            s.clock+=dt;
            float prone=Mathf.SmoothStep(0,1,s.prone),enter=Mathf.SmoothStep(0,1,s.enter),under=Mathf.SmoothStep(0,1,s.under);
            float crawl=prone*(1-under);
            // The cadence follows the speed: in the pull the hand goes back as fast as the body goes on.
            // Sprinting, a shorter share in the water and a little slip leave the arm time to come over.
            float length=(Swim30Reach-Swim30Finish)*arm;
            float fast=Mathf.InverseLerp(Swim21Slow,Swim21Fast,speed),pulls=Mathf.Lerp(.62f,.55f,fast),grip=Mathf.Lerp(1,.85f,fast);
            s.period=Mathf.Lerp(length/(pulls*grip*Mathf.Max(.6f,speed)),1.6f,under);
            s.cycle=Mathf.Repeat(s.cycle+dt/Mathf.Lerp(1.25f,s.period,prone),600);
            float c=s.cycle;

            // Which arm is coming over, and is this the third: then the head turns to it for air.
            float over=c-pulls*.5f;
            int k=Mathf.RoundToInt(over*2);
            float off=Mathf.Abs(over*2-k);
            s.breath=k%3==0?Mathf.SmoothStep(0,1,(.5f-off)/.4f)*crawl:0;
            s.breathSide=(k&1)==0?1:-1;
            float roll=Mathf.Cos(2*Mathf.PI*over)*32*crawl;     // the recovering shoulder is the high one

            float pitch=(Mathf.Lerp(8,83,prone)+s.tilt)*enter;
            var turn=Quaternion.AngleAxis(pitch,R);
            var along=turn*U;      // hips to head
            var belly=turn*F;      // where the chest faces
            rig.body.RotateAround(rig.pelvis.position,R,pitch);
            rig.body.RotateAround(rig.pelvis.position,along,roll*.5f);
            rig.spine.rotation=Quaternion.AngleAxis(roll*.5f,along)*rig.spine.rotation;
            // Face down and a little ahead; the breath rolls it out of the water.
            float headRoll=Mathf.Lerp(.2f*roll,s.breathSide*95,s.breath)-roll;
            var frame=Quaternion.LookRotation(F,U);float most=Swim30Turning*dt;
            Swim30Turn(s,6,rig.head,Quaternion.AngleAxis(headRoll*enter,along)*Quaternion.AngleAxis((-42*prone-14*s.breath)*enter,R)*rig.head.rotation,frame,most);

            // The height goes by the shoulders: at the water when upright, the back awash when flat.
            float shoulders=(left.upper.position.y+right.upper.position.y)*.5f;
            float level=surf+Mathf.Lerp(Mathf.Sin(s.clock*2.1f)*.02f,-.055f+.085f*s.breath,prone)-dive;
            float rise=Mathf.Max(level-shoulders,bed+.22f-rig.pelvis.position.y)*enter;
            rig.body.position+=U*rise;
            s.pitch=pitch;s.lift=rise;s.leaving=1;

            for(int i=0;i<2;i++){
                var side=i==0?left:right;
                float sign=side.sign;
                var shoulder=side.upper.position;
                var flat=new Vector3(shoulder.x,surf,shoulder.z);     // the water under or over this shoulder
                var out_=R*sign;

                // ---- treading: flat hands scull out and in before the chest
                float scull=s.clock*2*Mathf.PI*.8f;
                var tread=shoulder+F*(.5f+.06f*Mathf.Cos(scull*2))*arm+out_*(.22f+.26f*Mathf.Sin(scull))*arm;
                tread.y=surf-.2f;
                var treadElbow=out_*.8f-F*.4f-U*.2f;

                // ---- crawl
                float q=Mathf.Repeat(c+(sign>0?.5f:0),1);
                bool pull=q<pulls;
                Vector3 hand,elbow;float press=0;
                if(pull){
                    float u=q/pulls;
                    press=Mathf.Sin(Mathf.PI*u);
                    hand=flat+F*(Mathf.Lerp(Swim30Reach,Swim30Finish,u)*arm)+out_*((.08f-.2f*press)*arm)-U*(Mathf.Lerp(.04f,.08f,u)+.66f*arm*press);
                    elbow=out_+U*.3f;
                }else{
                    float r=(q-pulls)/(1-pulls),go=Mathf.SmoothStep(0,1,r),up=Mathf.Sin(Mathf.PI*r);
                    hand=flat+F*(Mathf.Lerp(Swim30Finish,Swim30Reach,go)*arm)+out_*((.08f+.34f*up)*arm)+U*(.36f*arm*up-Mathf.Lerp(.08f,.04f,r));
                    elbow=Vector3.Lerp(out_+U*.3f,U-out_*.2f,up);
                }
                s.pulling[i]=pull&&crawl>.99f;s.stroke[i]=pull?q/pulls:0;

                // ---- under: both arms sweep out and back, then slide forward close to the body
                float p=Mathf.Repeat(c,1),ahead,wide,low;
                if(p<.4f){float u=Mathf.SmoothStep(0,1,p/.4f);ahead=Mathf.Lerp(.9f,.05f,u);wide=.05f+.75f*Mathf.Sin(u*Mathf.PI*.7f);low=.1f*u;}
                else if(p<.7f){float u=Mathf.SmoothStep(0,1,(p-.4f)/.3f);ahead=Mathf.Lerp(.05f,.35f,u);wide=Mathf.Lerp(.05f+.75f*Mathf.Sin(Mathf.PI*.7f),.02f,u);low=Mathf.Lerp(.1f,.42f,u);}
                else{float u=Mathf.SmoothStep(0,1,(p-.7f)/.3f);ahead=Mathf.Lerp(.35f,.9f,u);wide=Mathf.Lerp(.02f,.05f,u);low=Mathf.Lerp(.42f,.1f,u);}
                var sweep=shoulder+along*(ahead*arm)+out_*(wide*arm)+belly*(low*arm);

                hand=Vector3.Lerp(hand,sweep,under);
                elbow=Vector3.Lerp(elbow,out_*.3f-belly,under);
                hand=Vector3.Lerp(tread,hand,prone);
                elbow=Vector3.Lerp(treadElbow,elbow,prone);
                // Fingers along the forearm, down and back through the pull, ahead when treading.
                Swim30Arm(s,i,side,hand,elbow,-U+F*.25f,press*crawl,(F+out_*.35f).normalized,1-prone,Mathf.Cos(scull)*28*sign*(1-prone),frame,most);

                // ---- legs: an eggbeater upright, six kicks to a cycle lying flat
                var hip=side.thigh.position;
                float egg=s.clock*2*Mathf.PI*.9f+(sign>0?Mathf.PI:0);
                var paddle=hip-U*(.82f+.05f*Mathf.Sin(egg))*leg+F*(.14f+.14f*Mathf.Cos(egg))*leg+out_*(.14f+.1f*Mathf.Sin(egg))*leg;
                float kick=c*6*Mathf.PI+(sign>0?Mathf.PI:0),swing=Mathf.Sin(kick);
                float reach=leg*(.965f-.035f*Mathf.Max(0,Mathf.Cos(kick)));
                float drop=Mathf.Clamp(surf-.17f+.13f*swing-dive-hip.y,-reach*.55f,reach*.3f);
                var flutter=hip-F*Mathf.Sqrt(reach*reach-drop*drop)+U*drop+out_*.03f;
                var deepKick=hip-along*reach+belly*(Mathf.Sin(s.clock*5+(sign>0?Mathf.PI:0))*.09f)+out_*.05f;
                var lie=Vector3.Lerp(flutter,deepKick,under);
                var goal=Vector3.Lerp(paddle,lie,prone);
                Reach(side.thigh,side.knee,side.ankle,Vector3.Lerp(side.ankle.position,goal,enter),Vector3.Lerp(F+out_*.5f,belly,prone));
                // Toes pointed back when lying.
                var toes=Vector3.Lerp(-F,-along,under)-U*.12f;
                side.ankle.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(side.toe.position-side.ankle.position,toes),prone*enter)*side.ankle.rotation;
                // Legs are turned in no faster than the arms. All three are read first: turning the thigh takes the others along.
                Quaternion thigh=side.thigh.rotation,calf=side.knee.rotation,foot=side.ankle.rotation;
                Swim30Turn(s,7+i*3,side.thigh,thigh,frame,most);
                Swim30Turn(s,8+i*3,side.knee,calf,frame,most);
                Swim30Turn(s,9+i*3,side.ankle,foot,frame,most);
            }
        }
        // Shoulder, elbow and wrist to the goal with the elbow toward 'pole'. Both bones get their
        // whole rotation from the direction they point and the way the elbow bends, not from the
        // standing clip's arm: turning that one to a reach straight the other way left the twist
        // open, and the wrists flipped. The hand follows the forearm and bends at most 60 degrees.
        static void Swim30Arm(Swim30State s,int i,BodySide side,Vector3 goal,Vector3 pole,Vector3 down,float press,Vector3 ahead,float treading,float tip,Quaternion frame,float most){
            var upper=side.upper;var lower=side.lower;var hand=side.wrist;
            float u=Vector3.Distance(upper.position,lower.position),v=Vector3.Distance(lower.position,hand.position);
            var line=goal-upper.position;
            float distance=line.magnitude;
            if(distance<.0001f||u<.001f||v<.001f)return;
            line/=distance;
            float d=Mathf.Clamp(distance,Mathf.Abs(u-v)+.0005f,u+v-.0005f);
            float along=(u*u-v*v+d*d)/(2*d),height=Mathf.Sqrt(Mathf.Max(0,u*u-along*along));
            var out_=Vector3.ProjectOnPlane(pole,line).normalized;
            var first=(line*along+out_*height)/u;              // shoulder to elbow
            var bend=(line*height-out_*along)/u;               // square to it, the way the forearm folds
            var second=(line*d-first*u).normalized;            // elbow to wrist
            var hinge=Vector3.Cross(first,bend);
            Swim30Turn(s,i*3,upper,Quaternion.LookRotation(first,bend)*s.calib[i*2],frame,most);
            Swim30Turn(s,i*3+1,lower,Quaternion.LookRotation(second,Vector3.Cross(hinge,second))*s.calib[i*2+1],frame,most);
            var forearm=(hand.position-lower.position).normalized;
            var want=Vector3.Slerp(Vector3.Slerp(forearm,down.normalized,press),ahead,treading);
            want=Vector3.RotateTowards(forearm,want,60*Mathf.Deg2Rad,0);
            var now=(side.digits[2,0].position-hand.position).normalized;
            Swim30Turn(s,i*3+2,hand,Quaternion.AngleAxis(tip,want)*Quaternion.FromToRotation(now,want)*hand.rotation,frame,most);
        }
        // Toward the wanted rotation, against the body's facing, no faster than the swimmer can.
        static void Swim30Turn(Swim30State s,int k,Transform bone,Quaternion want,Quaternion frame,float most){
            var back=Quaternion.Inverse(frame);
            if(s.fresh)s.shown[k]=back*bone.rotation;
            s.shown[k]=Quaternion.RotateTowards(s.shown[k],back*want,most);
            bone.rotation=frame*s.shown[k];
        }
        // Remember the last swimming pose, to fade out of.
        static void Swim30Keep(Swim30State s,CastRig rig,Quaternion facing){
            s.fresh=false;
            for(int i=0;i<s.joints.Length;i++)s.last[i]=s.joints[i].localRotation;
            s.pelvis=rig.pelvis.localPosition;
            s.settlingArms=false;
            var back=Quaternion.Inverse(facing);
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                s.arms[3*i]=back*side.upper.rotation;
                s.arms[3*i+1]=back*side.lower.rotation;
                s.arms[3*i+2]=back*side.wrist.rotation;
            }
        }
        // Out of the water the body comes upright over a moment rather than at once.
        static float Swim30Fade(Swim30State s,float dt){
            s.leaving=Mathf.Max(0,s.leaving-dt/Swim30Leaving);
            return Mathf.SmoothStep(0,1,s.leaving);
        }
        // Over whatever pose follows: the limbs, the height and the lean of the last stroke, fading.
        static void Swim30Settle(Swim30State s,CastRig rig,Quaternion facing,float dt){
            if((s.leaving<=0&&!s.settlingArms)||s.owner!=rig)return;
            float w=Swim30Fade(s,dt);
            for(int i=0;i<s.joints.Length;i++)
                if(s.joints[i]!=rig.body)s.joints[i].localRotation=Quaternion.Slerp(s.joints[i].localRotation,s.last[i],w);
            rig.pelvis.localPosition=Vector3.Lerp(rig.pelvis.localPosition,s.pelvis,w);
            rig.body.position+=Vector3.up*(Mathf.Clamp(s.lift,-.5f,.5f)*w);
            rig.body.RotateAround(rig.pelvis.position,facing*Vector3.right,s.pitch*w);
            // The torso and elbow can turn together. Limit the combined turn until the walk catches up.
            s.settlingArms=false;
            var back=Quaternion.Inverse(facing);
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                var upper=back*side.upper.rotation;
                var lower=back*side.lower.rotation;
                var hand=back*side.wrist.rotation;
                Settle(3*i,side.upper,upper);
                Settle(3*i+1,side.lower,lower);
                Settle(3*i+2,side.wrist,hand);
            }
            void Settle(int index,Transform bone,Quaternion goal){
                float limit=Swim30Turning*dt;
                var prior=s.arms[index];
                if(Quaternion.Angle(prior,goal)>limit){
                    s.settlingArms=true;
                    goal=Quaternion.RotateTowards(prior,goal,limit);
                }
                s.arms[index]=goal;
                bone.rotation=facing*goal;
            }
        }
        // On the feet: after the stroll has posed them.
        void Swim21Settle(CastRig rig,float dt){
            if(!Move10Active||m10State==M10.Swim)return;
            Swim30Settle(swim30Me,rig,walker.rotation,dt);
        }
        // Straight into a set piece (the mantle): the tilt is taken off before the hands and feet are
        // placed, and the height goes with the pelvis (the mantle adds swim21Carry).
        void Swim21Carry(CastRig rig,float dt){
            swim21Carry=0;
            if(swim30Me.leaving<=0)return;
            float w=Swim30Fade(swim30Me,dt);
            swim21Carry=swim30Me.lift*w;
            rig.body.RotateAround(rig.pelvis.position,walker.right,swim30Me.pitch*w);
        }

        // ------------------------------------------------------------ the friends
        // Nothing new is sent: a friend on foot with their feet more than a swimmer's depth under the
        // surface is swimming, and their speed and dive are read off the way they move.
        sealed class Swim30Peer {
            public readonly Swim30State pose=new Swim30State();
            public Vector3 was;public float speed,climb,stroke;public bool seen,swimming;
        }
        // The figure is in its standing or walking pose at 'at'. True while it is shown swimming.
        // Like the swimmer's own game: once afloat, they stand only where it is clearly shallower.
        static float Swim30Deep(Swim30Peer g)=>g!=null&&g.swimming?Swim21Stand:1.17f;
        bool Swim30PeerPose(Swim30Peer g,CastRig rig,Vector2 map,Vector3 at,Quaternion facing,float level,float dt){
            if(dt<=0)return g.swimming;
            var moved=g.seen?at-g.was:Vector3.zero;
            g.was=at;g.seen=true;
            if(moved.sqrMagnitude>9)moved=Vector3.zero;                 // a jump from the phone
            float ease=Mathf.Min(1,dt*8);
            g.speed=Mathf.Lerp(g.speed,new Vector2(moved.x,moved.z).magnitude/dt,ease);
            g.climb=Mathf.Lerp(g.climb,moved.y/dt,ease);
            float depth=level-at.y;
            var F=facing*Vector3.forward;var R=facing*Vector3.right;
            if(depth<=Swim30Deep(g)){
                if(depth>.12f&&town.WaterNearby(map)&&moved.sqrMagnitude<121f*dt*dt){
                    var delta=new Vector2(moved.x,-moved.z);
                    if(delta.sqrMagnitude>.0625f*dt*dt){
                        var side=new Vector2(R.x,-R.z)*.13f;
                        town.WaterWade(map-side,map+side,delta);
                    }
                }
                g.swimming=false;
                Swim30Settle(g.pose,rig,facing,dt);
                return false;
            }
            bool entering=!g.swimming;
            if(entering){g.swimming=true;g.pose.Start();g.stroke=0;}
            float dive=Mathf.Clamp(level-1.35f*rig.stature-at.y,0,1.8f);
            if(dive<.35f&&town.WaterNearby(map)){
                bool sprint=g.speed>(Swim21Slow+Swim21Fast)*.5f;
                if(g.speed>.45f)g.stroke+=dt*(sprint?1.7f:1.2f);
                if(entering||g.stroke>=1){
                    g.stroke=0;
                    var along=new Vector2(F.x,-F.z);
                    Swim21Splash(map,level,entering?8:sprint?7:3,.55f,along);
                }
            }
            float tilt=dive>.35f?g.climb>.25f?-32:g.climb<-.25f?22:0:0;
            Swim30Shape(g.pose,rig,F,R,g.speed,g.speed>.45f,level,data.Height(map),dive,tilt,dt);
            Swim30Keep(g.pose,rig,facing);
            return true;
        }
    }
}
