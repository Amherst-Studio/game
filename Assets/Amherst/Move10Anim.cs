using UnityEngine;
using static Amherst.WorldData;

// How the player carries motion across poses. Jumping, falling, landing, being
// hit and vaulting are Epic's clips. Epic ships no climbing with the MetaHumans, so
// pulling up onto a ledge, hanging and letting down place the hands and feet on the real
// edge the mover found, over a clip.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        readonly Anim128Motion anim128Player=new Anim128Motion();
        readonly Quaternion[] m10RestTurn=new Quaternion[4];
        readonly bool[] m10RestKnown=new bool[4];
        M10 m10Posed=M10.Ground;
        float m10HandError,m10HandWorst,m10LandTime=9,m10LandWeight;
        bool m10Leapt;

        // A small hop or a rolled-out landing taken at speed: the stride carries on through it.
        bool Move10Running=>m10State==M10.Roll||m10State==M10.Land&&m10Impact<.5f&&m10InDir.sqrMagnitude>.01f&&m10Vel.sqrMagnitude>4;

        // Keep two samples before foot IK. A planted leg must never feed back into the next stride.
        sealed partial class Anim128Motion {
            struct Joint {
                internal Quaternion previous,shown,entry,step,raw277;
                internal Vector3 previous277,shown277,entry277,step277;
                internal bool catching277;
            }
            Joint[] history;
            Folk9Body source;
            float elapsed,duration,interval,entryInterval;
            int last;
            bool stride;
            byte support,entrySupport;
            bool step131Entry,step131Handoff;
            float step131Carry;
            Vector3 move132Hip,move132HipError;
            internal Move132Load move132Load;
            Quaternion step131Facing=Quaternion.identity,step131Turn,step131Offset;
            struct Step131Shoe {
                internal Vector3 offset;
                internal Quaternion turn;
            }
            Step131Shoe step131Left,step131Right;
#if AMHERST_TESTS
            internal float Step131Weight {get;private set;}
#endif
            internal float Step131StanceWeight=>step131Carry;

            internal void Reset(){source=null;move132Load=default;}
            float Step131Advance(float time)=>entryInterval>0?.045f*(1-Mathf.Exp(-time/.045f))/entryInterval:0;
            internal byte Apply(Folk9Body body,int key,float seconds,float dt,byte contact=0,bool step131Settle=false,Anim128Motion displayed277=null){
                var joints=body.joints;
                // A clip may already have replaced the bones. Keep both velocity samples intact.
                if(dt<=0&&source==body){
                    for(int i=0;i<joints.Length;i++)
                        if(joints[i]!=body.rig.transform)joints[i].SetLocalPositionAndRotation(history[i].shown277,history[i].shown);
                    return support;
                }
                if(history==null||history.Length<joints.Length)history=new Joint[joints.Length];
                bool cut=source!=body||dt>.25f;
                bool change=!cut&&last!=key;
                bool ground=key>=100;
                // Seed only a new blend. Feeding solved legs back every tick would compound IK.
                bool inherit277=change&&displayed277?.source!=null&&displayed277.source.rig==body.rig&&
                    displayed277.source.joints.Length==joints.Length;
                step131Entry=false;
                if(cut){
                    duration=0;
                    step131Facing=body.rig.transform.rotation;
                }else if(change){
                    stride=ground&&last>=100;
                    step131Entry=step131Handoff=stride&&step131Settle;
                    entryInterval=interval;entrySupport=stride?support:(byte)0;
                    duration=seconds;elapsed=0;
                }
                elapsed+=dt;
                bool blend=elapsed<duration;
                float t=blend?elapsed/duration:1;
                float w=t*t*t*(10+t*(6*t-15));
#if AMHERST_TESTS
                Step131Weight=w;
#endif
                float advance=blend?Step131Advance(elapsed):0;
                // Measure the release from the first solved sample, including on a short frame.
                if(step131Entry)move132EntryTime=Mathf.Min(dt,1f/60);
                step131Carry=blend&&step131Handoff?1-Move10Ease(0,duration*.55f,elapsed-move132EntryTime):0;
                var root=body.rig.transform;
                for(int i=0;i<joints.Length;i++){
                    var joint=joints[i];
                    if(joint==root)continue;
                    ref var h=ref history[i];
                    joint.GetLocalPositionAndRotation(out var position,out var now);
                    var raw=now;
                    if(blend){
                        if(change){
                            if(inherit277&&displayed277.source.joints[i]==joint){
                                ref var visible=ref displayed277.history[i];
                                h.previous=visible.previous;h.shown=visible.shown;
                                h.previous277=visible.previous277;h.shown277=visible.shown277;
                            }
                            h.entry=h.shown;
                            h.entry277=h.shown277;
                            h.step277=h.shown277-h.previous277;
                            if(advance>0)h.step=Quaternion.Inverse(h.previous)*h.shown;
                        }
                        var carry=advance>0?h.entry*Quaternion.SlerpUnclamped(Quaternion.identity,h.step,advance):h.entry;
                        now=Quaternion.Slerp(carry,now,w);
                        position=Vector3.Lerp(h.entry277+h.step277*advance,position,w);
                    }
                    // A fast swing can take another frame to catch up after the fade ends.
                    if(cut)h.catching277=false;
                    if(blend||h.catching277){
                        float angle=Quaternion.Angle(h.shown,now);
                        // Carry the sampled swing speed. Limit only extra rotation from the fade.
                        float natural=change?0:Quaternion.Angle(h.raw277,raw);
                        float limit=natural+330*dt;
                        h.catching277=angle>limit;
                        if(h.catching277)now=Quaternion.SlerpUnclamped(h.shown,now,limit/angle);
                        joint.SetLocalPositionAndRotation(position,now);
                    }
                    h.raw277=raw;
                    h.previous=cut?now:h.shown;h.shown=now;
                    h.previous277=cut?position:h.shown277;h.shown277=position;
                }
                last=key;interval=dt;source=body;
                // A fast stride can cover a whole stance during the fade.
                support=blend&&w<.5f?(byte)(entrySupport&contact):contact;
                return support;
            }

            // Only the player and network guests run this solve. Keep its history out of the clips.
            internal Quaternion Step131Stance(CastRig rig,Transform mount){
                var facing=mount.rotation;
                if(step131Carry>0){
                    if(step131Entry){
                        // The root already turned. Continue the last visible pivot with the same drag as the stride.
                        var turn=Quaternion.SlerpUnclamped(Quaternion.identity,step131Turn,Step131Advance(interval));
                        step131Offset=turn*step131Facing*Quaternion.Inverse(facing);
                    }
                    var offset=Quaternion.Slerp(Quaternion.identity,step131Offset,step131Carry);
                    var origin=mount.position;
                    rig.pelvis.SetPositionAndRotation(origin+offset*(rig.pelvis.position-origin),offset*rig.pelvis.rotation);
                    facing=offset*facing;
                }
                step131Turn=facing*Quaternion.Inverse(step131Facing);
                return step131Facing=facing;
            }
            // Fade out just the entry error. Later samples keep their own travel and lift.
            float move132EntryTime;
            internal Vector3 Move132Hip(Vector3 hip){
                // Even a millimeter of travel can straighten a loaded knee. Keep the pelvis
                // over the old contact while the capsule starts moving underneath it.
                if(step131Entry)move132HipError=Vector3.ClampMagnitude(move132Hip-hip,.065f);
                return move132Hip=hip+move132HipError*step131Carry;
            }
            internal Quaternion Step131Rotation(bool left,Quaternion target,in Folk9Foot foot){
                if(step131Carry<=0)return target;
                ref var shoe=ref (left?ref step131Left:ref step131Right);
                if(step131Entry)shoe.turn=foot.Step131Rotation*Quaternion.Inverse(target);
                return Quaternion.Slerp(Quaternion.identity,shoe.turn,step131Carry)*target;
            }
            internal Vector3 Step131Goal(bool left,Vector3 goal,in Folk9Foot foot,float floor){
                if(step131Carry<=0)return goal;
                ref var shoe=ref (left?ref step131Left:ref step131Right);
                if(step131Entry)shoe.offset=foot.Step131Ankle-goal;
                // A rolling toe needs its pin again as soon as it bears weight.
                if(foot.Planted)shoe.offset.x=shoe.offset.z=0;
                float low=Mathf.Min(goal.y,floor);
                goal+=shoe.offset*step131Carry;
                goal.y=Mathf.Max(goal.y,low);
                return goal;
            }
        }
        // Measured on the visible root so a friend's body needs no extra input message.
        struct Move132Load {
            Vector3 at,forward;
            float speed,leanRate,turnRate,gradeRate,wind,cycle,approach,pinTime;
            internal float lean,turn,grade,breath,left,right;
            internal int pin;
            internal void Move132Step(Transform root,in Folk9Soles soles,float dt,bool grounded=true){
                var delta=root.position-at;
                var f=root.forward;
                if(forward==default||dt<=0||dt>.25f||delta.sqrMagnitude>1){
                    this=default;at=root.position;forward=f;return;
                }
                at=root.position;
                float yaw=Vector3.SignedAngle(forward,f,Vector3.up)/dt;
                forward=f;
                float rise=delta.y;delta.y=0;
                float distance=delta.magnitude,now=distance/dt;
                float push=grounded?Mathf.Clamp((now-speed)/dt,-10,9):0;
                speed=now;
                lean=Mathf.SmoothDamp(lean,push*.42f,ref leanRate,.11f,75,dt);
                // Filter over a tread. A flat tread between risers still belongs to the climb.
                float slope=Mathf.Clamp(rise/Mathf.Max(distance,dt*.85f),-.55f,.55f)*Move10Ease(.05f,.55f,now);
                grade=Mathf.SmoothDamp(grade,grounded?slope:0,ref gradeRate,.19f,4,dt);
                approach=!grounded?0:now>2.4f?.52f:Mathf.Max(0,approach-dt);
                // A sprint reaches the same cornering force at a lower yaw rate.
                float rate=Mathf.Lerp(195,86,Mathf.InverseLerp(2.4f,M10SprintSpeed,now));
                float cut=Mathf.Sign(yaw)*Move10Ease(rate*.34f,rate,Mathf.Abs(yaw))*Move10Ease(0,.18f,approach);
                turn=Mathf.SmoothDamp(turn,cut,ref turnRate,.085f,15,dt);
                // Keep the loaded shoe through the cut, then release before the knee runs out of reach.
                pinTime-=dt;
                if(pin!=0&&(pinTime<=0||!(pin<0?soles.left.Planted:soles.right.Planted)))pin=0;
                if(pin==0&&pinTime<-.09f&&Mathf.Abs(cut)>.42f){
                    bool l=soles.left.Planted,r=soles.right.Planted;
                    if(l||r){
                        pin=l&&(!r||cut>0)?-1:1;
                        pinTime=Mathf.Min(.12f,.18f/Mathf.Max(1,now));
                    }
                }
                if(!grounded){
                    float release=Mathf.Exp(-dt*16);
                    left*=release;right*=release;
                }
                wind=Mathf.Clamp(wind+(grounded&&now>M10JogSpeed+.4f?dt:-dt*.72f),0,9);
                breath=Move10Ease(2,9,wind);
                cycle=Mathf.Repeat(cycle+dt*(2.2f+2.4f*breath),Mathf.PI*2);
            }
            internal float Move132Lift(float grip){
                float up=Mathf.Max(grade,0),down=Mathf.Max(-grade,0);
                return (1-grip)*(.15f*up+.055f*down);
            }
            internal void Move132Torso(CastRig rig,Transform root){
                float inhale=Mathf.Sin(cycle)*breath;
                float breathing=Mathf.Lerp(1,.16f,Move10Ease(4,6,speed));
                float pitch=lean+grade*(grade>0?16:10)+(breath*3+2.7f*inhale)*breathing;
                var yaw=Quaternion.AngleAxis(9*turn,Vector3.up);
                rig.pelvis.rotation=yaw*rig.pelvis.rotation;
                var chest=Quaternion.AngleAxis(pitch,root.right)*Quaternion.AngleAxis(-5*turn,root.forward);
                rig.spine.rotation=chest*Quaternion.AngleAxis(-6*turn,Vector3.up)*rig.spine.rotation;
                rig.head.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(chest),.68f)*rig.head.rotation;
                Move277TuckBoth(rig,root);
            }
            internal void Move277TuckBoth(CastRig rig,Transform root){
                float inhale=Mathf.Sin(cycle)*breath;
                Move132Tuck(rig.left,root,left,inhale);
                Move132Tuck(rig.right,root,right,inhale);
            }
            static void Move132Tuck(BodySide side,Transform root,float tucked,float inhale){
                if(tucked<=0&&inhale==0)return;
                // Close the elbow toward the ribs and bring the wrist ahead of the hip.
                side.upper.rotation=Quaternion.AngleAxis(side.sign*(1.7f*inhale-7*tucked),root.forward)*side.upper.rotation;
                side.lower.rotation=Quaternion.AngleAxis(-32*tucked,root.right)*side.lower.rotation;
                side.wrist.rotation=Quaternion.AngleAxis(12*tucked*side.sign,root.forward)*side.wrist.rotation;
            }
        }
        readonly Solid8Shape[] move132Nearby=new Solid8Shape[128];
        void Move132Clearance(Transform root,bool guest,ref Move132Load load,float dt){
            var at=root.position;
            var p=new Vector2(at.x,-at.z);
            var side=new Vector2(root.right.x,-root.right.z);
            float l=0,r=0;
            if(guest||!Anim125Directed&&!inspecting&&hold14<=0&&guns27AimW<=0){
                bool gathered=Move10Active&&(p-m10GatherAt).sqrMagnitude<4;
                var shapes=gathered?m10Near:move132Nearby;
                int count=gathered?m10Count:solid8?.Query(p,.65f,shapes,at.y+.78f)??0;
                int total=gathered?count:count+solid8ParkedCount;
                for(int i=0;i<total;i++){
                    var s=i<count?shapes[i]:solid8Parked[i-count];
                    if(s.dead||s.circle||s.y1<at.y+.78f||s.y0>at.y+1.3f)continue;
                    if(s.source==Solid8Source.Car&&(s.c-p).sqrMagnitude>36)continue;
                    float gap=s.Distance(p,out var normal);
                    if(gap<0||gap>=.6f)continue;
                    float dot=Vector2.Dot(side,normal);
                    float close=(1-Move10Ease(.3f,.6f,gap))*Move10Ease(.45f,.9f,Mathf.Abs(dot));
                    if(dot>0)l=Mathf.Max(l,close);else r=Mathf.Max(r,close);
                }
            }
            float w=1-Mathf.Exp(-Mathf.Max(0,dt)*13);
            load.left=Mathf.Lerp(load.left,l,w);load.right=Mathf.Lerp(load.right,r,w);
        }
        void Move10Ease(Folk9Body body,int key,float seconds,float dt)=>
            anim128Player.Apply(body,key,seconds,dt,displayed277:m10State==M10.Air?activePerson?.idle133?.Move277Visible:null);
        // A move cut short (R, a map jump) must not leave the body turned.
        void Move10Upright(){
            if(activePerson!=null&&m10RestKnown[traveler])activePerson.body.localRotation=m10RestTurn[traveler];
        }
        // The landing laid over the walk or run that follows it.
        void Move10OverStride(Folk9Library.Set set,Folk9Pose pose,float dt){
            if(m10LandTime>=.6f)return;
            m10LandTime+=dt;
            var land=set["land"];
            float w=m10LandWeight*(1-Move10Ease(.12f,.6f,m10LandTime));
            // The fixed landing pose puts both feet down. A running landing needs a stride.
            if(m10Speed>2)w*=.22f;
            pose.Over(land,Mathf.Min(.95f,m10LandTime*1.3f/land.length),w);
            if(!walk12Roll)pose.Over(set["crouch_idle"],0,Move132Compression(m10LastLandFall,m10LandTime/.6f));
        }
        static float Move132Compression(float fall,float phase){
            float depth=Mathf.Lerp(.04f,.72f,Mathf.InverseLerp(.3f,4.8f,fall));
            return depth*Move10Ease(0,.23f,phase)*(1-Move10Ease(.23f,.97f,phase));
        }
        // The peer sends the jump and heights. Keep both current shoe targets during recovery.
        void Move132PeerLand(CastRig rig,float dt){
            rig.move132Landing+=dt/Mathf.Lerp(.28f,.9f,Mathf.InverseLerp(.4f,5,rig.move132Fall));
            float load=Move132Compression(rig.move132Fall,rig.move132Landing);
            if(load<=0)return;
            var left=new Pose(rig.left.ankle.position,rig.left.ankle.rotation);
            var right=new Pose(rig.right.ankle.position,rig.right.ankle.rotation);
            if(tracks277!=null){
                var sample=new Sample277(tracks277,rig.move132Fall>1.15f?Clip277.Hard:Clip277.Soft,rig.move132Landing);
                Shape277(rig,rig.body,sample,0,0,.24f,false);
            }
            rig.pelvis.position-=Vector3.up*(.23f*load*rig.stature);
            rig.spine.rotation=Quaternion.AngleAxis(23*load,rig.body.right)*rig.spine.rotation;
            for(int i=0;i<2;i++){
                var leg=i==0?rig.left:rig.right;
                var target=i==0?left:right;
                Reach(leg.thigh,leg.knee,leg.ankle,target.position,leg.knee.position-leg.thigh.position);
                leg.ankle.rotation=target.rotation;
            }
        }
        // ---------------------------------------------------------------- the set pieces
        // True when the whole body is posed here; false leaves it to the stroll.
        bool Move10PoseBody(CastRig rig,float dt){
            if(!m10RestKnown[traveler]){m10RestKnown[traveler]=true;m10RestTurn[traveler]=rig.body.localRotation;}
            rig.body.localRotation=m10RestTurn[traveler];
            var was=m10Posed;
            if(m10State==M10.Swim){Swim21Posed(rig,dt);return true;}
            if(m10State==M10.Ground||Move10Running){
                if(was!=M10.Ground){
                    folk9Metres=0;
                    if(m10Speed>.45f){
                        // Resume at the forward shoe instead of replaying the takeoff contact.
                        float ahead=Vector3.Dot(rig.left.ankle.position-rig.right.ankle.position,walker.forward);
                        folk9Gait.phase=ahead>=0?0:.5f;
                        folk9Metres=m10Speed*dt;
                    }
                    move277Root=walker.position;
                    move277LastHeight=walker.position.y;
                    motion277.grade=0;
                }
                if(was==M10.Air){m10LandTime=0;m10LandWeight=m10State==M10.Roll?1:Mathf.Clamp(.3f+m10LastLandFall*.3f,.3f,1);}
                m10Posed=M10.Ground;
                return false;
            }
            var body=folk9Travelers[traveler]??=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
            var set=folk9Library.sets[body.gender];
            if(m10State!=was){
                m10Leapt=m10State==M10.Air&&m10Vy>1;
                // Release ground history without discarding the fade into the landing.
                anim124Floor.Clear();move277Root=walker.position;anim124LookTime=0;
                folk9Turning=false;folk9TurnWait=anim124TurnRate=0;
            }else if(m10State==M10.Air&&m10Time<=dt&&m10Vy>1)m10Leapt=true;
            m10Posed=m10State;
            m10LandTime=9;
            float t=Mathf.Clamp01(m10Time/Mathf.Max(.05f,m10Length));
            var F=walker.forward;var R=walker.right;var U=Vector3.up;var O=walker.position;
            var pose=folk9Me;pose.Begin(true);
            float rise=0,seconds=.16f;int key=(int)m10State;
            var fall=set["fall_loop"];
            switch(m10State){
                case M10.Air:
                    seconds=.1f;
                    var jump=set["jump"];
                    // The clip starts with the knees already bent; the push is under way.
                    float up=.12f+m10Time/jump.length;
                    float over=m10Leapt?Move10Ease(.62f,.95f,up):1;
                    if(m10Leapt)pose.Add(jump,Mathf.Min(up,.98f),1-over);
                    pose.Add(fall,m10Time/fall.length,over);
                    break;
                case M10.Land:
                    seconds=.08f;
                    pose.Add(set["land"],Mathf.Lerp(.04f,.95f,t),1);
                    pose.Over(set["crouch_idle"],0,Move132Compression(m10LastLandFall,t));
                    break;
                case M10.Stagger:
                    seconds=.12f;
                    pose.Add(set["hit"],Mathf.Min(.97f,m10Time/Mathf.Max(set["hit"].length,m10Length)),1);
                    pose.Over(set["crouch_idle"],0,.7f*(1-Move10Ease(.15f,.8f,t)));
                    break;
                case M10.Vault:
                    if(!m10Over){
                        var vault=set["vault"];
                        float at=Mathf.Lerp(M10VaultFrom,M10VaultTo,t);
                        pose.Add(vault,at,1);
                        float ground=Mathf.Lerp(m10FromY,m10ToY,t);
                        rise=Vault144Rise(at,ground,m10TopY)-O.y;
                        break;
                    }
                    goto default;
                default:
                    pose.Add(fall,m10Time/fall.length,1);
                    break;
            }

            pose.Apply(body);
            if(Move277Air(rig,walker,m10State,t,m10Time,m10Leapt,m10Vel.magnitude,move277TakeLeft))key=-277;
            // Let the last push unwind in the air. A jump cannot count as a hill.
            anim128Player.move132Load.Move132Step(walker,anim124Floor,dt,false);
            if(m10State==M10.Air||m10State==M10.Land)anim128Player.move132Load.Move132Torso(rig,walker);
            rig.body.localPosition=Vector3.zero;
            rig.body.position+=U*rise;
            Swim21Carry(rig,dt);
            if(m10State==M10.Land){
                // Continue the incoming velocity briefly while the supporting knee compresses.
                float incoming=Mathf.Sqrt(2*M10Gravity*m10LastLandFall);
                float absorb=Mathf.Min(.16f,incoming*.022f);
                float load=Move10Ease(0,.06f,m10Time)*(1-Move10Ease(.06f,.24f,m10Time));
                rig.pelvis.position-=U*(absorb*load);
            }
            if(m10State==M10.Mantle||m10State==M10.Vault&&m10Over)Move10Climbing(rig,O,F,R,U,
                .94f*body.ratio,m10State==M10.Vault?t*1.2f:t);
            else if(m10State==M10.Lower||m10State==M10.Hang)Move10Hung(rig,O,F,R,U,.94f*body.ratio,m10State==M10.Hang?1:t);
            Move10Ease(body,key,seconds,dt);
            if(Vault144Plant){
                var point=Move277VaultPoint(rig);
                Vault144Hand(rig,t,point,Hit132World(m10Dir));
                if(t>=.25f&&t<=.60f)Move10Measure(Vector3.Distance(Move277Pad(rig.right),point));
            }else if(m10State==M10.Mantle||m10State==M10.Vault&&m10Over){
                float at=m10State==M10.Vault?t*1.2f:t;
                var forward=Hit132World(m10Dir);
                Move277ClimbHands(rig,m10Edge,forward,at,m10TopY-m10FromY);
                if(at>=.25f&&at<=.60f&&m10TopY-m10FromY>=.9f){
                    Move10Measure(Vector3.Distance(Move277Pad(rig.left),Move277ClimbPoint(rig,m10Edge,forward,-1)));
                    Move10Measure(Vector3.Distance(Move277Pad(rig.right),Move277ClimbPoint(rig,m10Edge,forward,1)));
                }
            }
            return true;
        }
        const float M10VaultFrom=.05f,M10VaultTo=.75f,M10VaultHeight=1.24f,M10VaultHop=.4f;   // measured on the clip
        const float Vault144Height=1.2f;
        bool Vault144Plant=>m10State==M10.Vault&&!m10Over&&m10TopY-m10FromY>=.48f&&arms29Held==0;
        static float Vault144Rise(float at,float ground,float top){
            float wall=Move10Ease(.04f,.16f,at)*(1-Move10Ease(.5f,.74f,at));
            float hop=Move10Ease(.36f,.5f,at)*(1-Move10Ease(.6f,.74f,at));
            return ground+(top-ground-M10VaultHeight)*wall-M10VaultHop*hop;
        }
        static void Move10Pelvis(CastRig rig,Vector3 to)=>rig.body.position+=to-rig.pelvis.position;
        void Move10Bend(CastRig rig,Vector3 right,float degrees){
            rig.spine.rotation=Quaternion.AngleAxis(degrees,right)*rig.spine.rotation;
            rig.head.rotation=Quaternion.AngleAxis(-degrees*.55f,right)*rig.head.rotation;
        }
        // goal is where the ankle goes; the shoe is laid level.
        void Move10Foot(CastRig rig,BodySide side,Vector3 goal,float pitch,float weight=1){
            if(weight<=0)return;
            var turn=side.ankle.rotation;
            if(weight<1)goal=Vector3.Lerp(side.ankle.position,goal,weight);
            Reach(side.thigh,side.knee,side.ankle,goal,rig.body.forward+rig.body.right*(side.sign*.12f));
            side.ankle.rotation=Quaternion.Slerp(turn,Quaternion.AngleAxis(pitch,rig.body.right)*rig.body.rotation*side.restFoot,weight);
        }
        Vector3 Move10Shoulder(BodySide side)=>side.upper.position;
        // goal is where the wrist goes; 'flat' lays the palm down with the fingers ahead.
        void Move10Hand(CastRig rig,BodySide side,Vector3 goal,float weight,float flat=0,bool low=false){
            if(weight<=0)return;
            var hand=side.wrist;
            if(weight<1)goal=Vector3.Lerp(hand.position,goal,weight);
            var F=rig.body.forward;var R=rig.body.right;
            // Elbows out and back for a grip; tucked down and back for a free swing.
            Reach(side.upper,side.lower,hand,goal,low?R*(side.sign*.3f)-F*.6f-Vector3.up*.6f:R*(side.sign*.7f)-F*.55f-Vector3.up*.2f);
            if(flat<=0)return;
            var fingers=side.digits;
            Vector3 toMiddle=fingers[2,0].position-hand.position,toIndex=fingers[1,0].position-fingers[4,0].position;
            var palm=Quaternion.LookRotation(toMiddle,toIndex);
            var want=Quaternion.LookRotation(F,R*-side.sign)*Quaternion.Inverse(palm)*hand.rotation;
            hand.rotation=Quaternion.Slerp(hand.rotation,want,flat*weight);
        }
        // An edge out of arm's length draws the body to it (before the feet are placed).
        static void Move10Draw(CastRig rig,BodySide side,Vector3 goal,float weight,float most){
            var to=goal-side.upper.position;
            float arm=Vector3.Distance(side.upper.position,side.lower.position)+Vector3.Distance(side.lower.position,side.wrist.position);
            float excess=to.magnitude-arm*.95f;
            if(excess>0&&weight>0)rig.body.position+=to.normalized*(Mathf.Min(excess,most)*weight);
        }
        Vector3 Move10GripAt(BodySide side,Vector3 R,Vector3 F,float apart)=>m10Edge+R*(side.sign*apart)-F*.05f+Vector3.up*.045f;
        // Both hands to the edge found by the probe, and how far they ended from it.
        void Move10Grip(CastRig rig,Vector3 R,Vector3 F,float weight,float apart){
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                var goal=Move10GripAt(side,R,F,apart);
                Move10Hand(rig,side,goal,weight,1);
                if(weight>.98f)Move10Measure(Vector3.Distance(side.wrist.position,goal));
            }
        }
        void Move10Measure(float error){
            m10HandError=error;
            if(error>m10HandWorst)m10HandWorst=error;
        }
        void Move10Climbing(CastRig rig,Vector3 O,Vector3 F,Vector3 R,Vector3 U,float hip,float t)=>
            Move10Climbing(rig,O,F,R,U,hip,t,m10Edge,m10FromY,swim21Carry);

        // Reach, pull, knee up, stand.
        void Move10Climbing(CastRig rig,Vector3 O,Vector3 F,Vector3 R,Vector3 U,float hip,float t,
            Vector3 edge,float ground,float carry){
            t=Mathf.Clamp01(t);
            float reach=Move10Ease(0,.2f,t),pull=Move10Ease(.24f,.55f,t),push=Move10Ease(.55f,.75f,t),stand=Move10Ease(.75f,.96f,t);
            // Little to hold on something low: it is stepped up, with the hands left free.
            float hold=Move10Ease(.55f,.9f,edge.y-ground);
            float low=Mathf.Min(ground+hip-.14f*reach,Mathf.Max(ground+hip-.34f*reach,edge.y+.35f)),waist=Mathf.Max(low,edge.y-.08f),over=edge.y+.38f;
            float y=Mathf.Lerp(Mathf.Lerp(low,waist,pull),over,push);
            y=Mathf.Lerp(y,O.y+hip,stand);
            // Keep room for the elbows as the shoulders pass through ledge height.
            float space=.17f*hold*reach*(1-Move10Ease(.40f,.59f,t));
            var pelvis=new Vector3(O.x,y,O.z)+F*(.08f*push*(1-stand)-space);
            Move10Pelvis(rig,pelvis+U*carry);
            Move10Bend(rig,R,(20*reach+14*pull+26*push)*(1-stand));
            y=rig.pelvis.position.y;
            float ankle=rig.left.heelHeight;
            var wall=new Vector3(edge.x,0,edge.z)-F*.13f;
            // Toes against the face while hanging from the arms.
            var down0=new Vector3(wall.x,Mathf.Max(ground+ankle,y-.72f),wall.z)-R*.15f;
            var down1=new Vector3(wall.x,Mathf.Max(ground+ankle,y-.9f),wall.z)+R*.15f;
            // Fold the lead shin back until the knee reaches the cap.
            var knee=edge-R*.16f-F*.24f-U*.23f;
            var plant=edge-R*.16f+F*.14f+U*(ankle+.02f);
            var top0=O+F*.08f-R*.12f+U*ankle;var top1=O-F*.08f+R*.12f+U*ankle;
            var fold=Vector3.Lerp(down0,knee,Move10Ease(.42f,.62f,t));
            var left=Vector3.Lerp(Vector3.Lerp(fold,plant,Move10Ease(.62f,.76f,t)),top0,stand);
            var right=Vector3.Lerp(down1,top1,Move10Ease(.66f,.92f,t));
            // The second shoe clears the edge on the way up.
            right.y+=.16f*Mathf.Sin(Mathf.PI*Move10Ease(.66f,.92f,t));
            Move10Foot(rig,rig.left,left,10*pull*(1-push),reach);
            Move10Foot(rig,rig.right,right,25*pull*(1-stand),reach);
            float free=(1-hold)*Move10Ease(.1f,.35f,t)*(1-stand);
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                Move10Hand(rig,side,Move10Shoulder(side)+F*(.2f+.08f*side.sign)-U*.3f+R*(side.sign*.22f),free,0,true);
            }
        }
        void Move10Hung(CastRig rig,Vector3 O,Vector3 F,Vector3 R,Vector3 U,float hip,float t){
            float k=Move10Ease(0,1,t);
            var wall=new Vector3(m10Edge.x,m10TopY,m10Edge.z);
            float sway=m10State==M10.Hang?Mathf.Sin(m10Time*1.7f)*.015f*Mathf.Exp(-m10Time*.3f):0;
            var hung=wall-F*.24f-U*1.0f+F*sway;
            var from=new Vector3(O.x,m10FromY+hip,O.z);
            var pelvis=m10State==M10.Hang?hung:Vector3.Lerp(from,hung,k);
            if(m10State!=M10.Hang)pelvis.y=Mathf.Lerp(m10FromY+hip,hung.y,Move10Ease(.25f,1,t));
            Move10Pelvis(rig,pelvis);
            Move10Bend(rig,R,m10State==M10.Hang?-4:36*Mathf.Sin(Mathf.PI*k));
            float ankle=rig.left.heelHeight,lowest=m10ToY+ankle;
            var left=pelvis-R*.14f-U*.62f+F*.12f;var right=pelvis+R*.14f-U*.76f+F*.02f;
            left.y=Mathf.Max(left.y,lowest);right.y=Mathf.Max(right.y,lowest);
            Move10Foot(rig,rig.left,left,28,Move10Ease(.2f,.6f,t));
            Move10Foot(rig,rig.right,right,36,Move10Ease(.2f,.6f,t));
            Move10Grip(rig,R,F,Move10Ease(.15f,.55f,t),.2f);
        }
    }
}
