using System;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

// The traversal poses: the clips we have (crouch in, run start and stop, the
// sprint stride) under two-bone IK for hands and feet. Hands go to the real
// edge the mover found.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        Folk9Library move10Clips;
        bool move10ClipsAsked;
        readonly Quaternion[] m10Entry=new Quaternion[128],m10Shown=new Quaternion[128];
        readonly Quaternion[] m10RestTurn=new Quaternion[3];
        readonly bool[] m10RestKnown=new bool[3];
        M10 m10Posed=M10.Ground;
        float m10PoseTime,m10HandError,m10HandWorst;
        Vector3 m10PelvisEntry,m10PelvisShown;
        bool m10HasShown;

        void Move10LoadClips(){
            move10ClipsAsked=true;
            var asset=Resources.Load<TextAsset>("Move10/clips");
            if(!asset){Debug.LogWarning("AMHERST move10 no baked clips: poses without them");return;}
            var library=new Folk9Library();
            using(var r=new BinaryReader(new MemoryStream(asset.bytes,false)))
                for(int g=0;g<2;g++){
                    var set=library.sets[g]=new Folk9Library.Set();
                    set.bones=new string[r.ReadInt32()];
                    for(int i=0;i<set.bones.Length;i++)set.bones[i]=r.ReadString();
                    set.hip=r.ReadSingle();
                    int clips=r.ReadInt32();
                    for(int c=0;c<clips;c++){
                        var clip=new Folk9Clip{name=r.ReadString(),fps=r.ReadSingle(),length=r.ReadSingle(),cycle=r.ReadSingle(),count=r.ReadInt32()};
                        int n=set.bones.Length;
                        clip.turn=new short[clip.count*n*4];clip.root=new Vector3[clip.count];clip.hips=new Vector3[clip.count];clip.contact=new byte[clip.count];
                        for(int k=0;k<clip.count;k++){
                            for(int i=0;i<n*4;i++)clip.turn[k*n*4+i]=r.ReadInt16();
                            clip.root[k]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                            clip.hips[k]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                            clip.contact[k]=r.ReadByte();
                        }
                        set.clips[clip.name]=clip;
                    }
                }
            Resources.UnloadAsset(asset);
            move10Clips=library;
        }
        Folk9Clip Move10Clip(string name){
            if(!move10ClipsAsked)Move10LoadClips();
            if(move10Clips==null)return null;
            move10Clips.sets[traveler==1?1:0].clips.TryGetValue(name,out var clip);
            return clip;
        }
        static void Move10Layer(Folk9Pose pose,Folk9Clip clip,float phase,float weight){
            if(clip!=null)pose.Add(clip,Mathf.Clamp(phase,0,.999f),weight);
        }
        // Under the walk cycle: the push off into a run and the braking out of it, then the lean.
        void Move10Stride(Folk9Pose pose){
            if(!Move10Active)return;
            if(m10StartT<.62f)Move10Layer(pose,Move10Clip("run_start"),.08f+m10StartT*.8f,
                Move10Ease(0,.08f,m10StartT)*(1-Move10Ease(.3f,.62f,m10StartT))*1.6f);
            if(m10StopT<.75f)Move10Layer(pose,Move10Clip("run_stop"),.12f+m10StopT*.75f,
                Move10Ease(0,.1f,m10StopT)*(1-Move10Ease(.45f,.75f,m10StopT))*2.2f);
        }
        void Move10Lean(CastRig rig){
            if(!Move10Active||m10State!=M10.Ground)return;
            var right=walker.right;var forward=walker.forward;
            rig.spine.rotation=Quaternion.AngleAxis(m10Lean*.75f,right)*Quaternion.AngleAxis(m10Bank*.5f,forward)*rig.spine.rotation;
            rig.pelvis.rotation=Quaternion.AngleAxis(m10Lean*.2f,right)*rig.pelvis.rotation;
            rig.head.rotation=Quaternion.AngleAxis(-m10Lean*.55f,right)*Quaternion.AngleAxis(-m10Bank*.4f,forward)*rig.head.rotation;
        }

        // A roll cut short (R, a map jump) must not leave the body turned.
        void Move10Upright(){
            if(activePerson!=null&&m10RestKnown[traveler])activePerson.body.localRotation=m10RestTurn[traveler];
        }
        // ---------------------------------------------------------------- the set pieces
        // True when the whole body is posed here; false leaves the walk to the stroll.
        bool Move10PoseBody(CastRig rig,float dt){
            if(!m10RestKnown[traveler]){m10RestKnown[traveler]=true;m10RestTurn[traveler]=rig.body.localRotation;}
            rig.body.localRotation=m10RestTurn[traveler];
            if(m10State==M10.Ground||Move10Running){
                if(move10Fluid&&m10HasShown)Move10PoseLanded();
                m10Posed=M10.Ground;m10HasShown=false;
                return false;
            }
            var body=folk9Library==null?null:folk9Travelers[traveler]??=new Folk9Body(folk9Library,traveler==1?1:0,rig.body,rig.named);
            bool enter=m10State!=m10Posed||move10Fluid&&m10State==M10.Air&&m10Jumps!=m10PoseJumps;
            if(enter&&move10Fluid)Move10PoseBegin(rig);
            if(enter){
                m10Posed=m10State;m10PoseTime=0;
                if(body!=null){
                    for(int i=0;i<body.joints.Length&&i<m10Entry.Length;i++)
                        if(body.joints[i])m10Entry[i]=m10HasShown?m10Shown[i]:body.joints[i].localRotation;
                    m10PelvisEntry=m10HasShown?m10PelvisShown:rig.pelvis.localPosition;
                    if(!m10HasShown)Array.Copy(m10Entry,m10Shown,m10Shown.Length);
                }
                // A new fall or climb is a new plant of the feet.
                folk9Left.Clear();folk9Right.Clear();
            }
            m10PoseTime+=dt;
            rig.idle.Apply(rig.joints,idleTime/rig.idle.duration);
            float t=Mathf.Clamp01(m10Time/Mathf.Max(.05f,m10Length));
            float speed=m10Vel.magnitude;
            var F=walker.forward;var R=walker.right;var U=Vector3.up;var O=walker.position;
            float crouch=0,run=0,stridePhase=.12f,crouchAt=.9f;
            switch(m10State){
                case M10.Air:run=Mathf.InverseLerp(1.5f,4.5f,speed);crouch=.3f*(1-run);crouchAt=.55f;break;
                case M10.Land:crouch=Move10Dip(t)*m10Impact;break;
                case M10.Stagger:crouch=(1-t)*.6f;break;
                case M10.Roll:crouch=Move10Ease(0,.16f,t)*(1-Move10Ease(.74f,1,t));break;
                case M10.Vault:run=.6f;stridePhase=.1f+t*.5f;break;
            }
            if(body!=null){
                var pose=folk9Me;pose.Begin();
                var set=folk9Library.sets[traveler==1?1:0];
                var idle=set["idle_neutral_01"];
                float rest=Mathf.Max(0,1-run-crouch);
                pose.Add(idle,idleTime/idle.length,Mathf.Max(.05f,rest));
                if(run>0)pose.Add(set["run_fast_01"],stridePhase,run);
                if(crouch>0)Move10Layer(pose,Move10Clip("crouch_in"),crouchAt,crouch);
                pose.Apply(body);
            }
            rig.body.localPosition=Vector3.zero;
            float hip=(traveler==1?.90f:.96f);
            switch(m10State){
                case M10.Air:
                    if(!move10Fluid){Move10InAir(rig,O,F,R,U,hip,run);break;}
                    Move10Fly(rig,O,F,R,U,hip,run,m10Vy,m10Y-Move10Top(player,m10Y,m10Y+.12f,.1f),dt);break;
                case M10.Land:Move10Landing(rig,O,F,R,U,hip,t);break;
                case M10.Stagger:Move10Staggering(rig,O,F,R,U,hip,t);break;
                case M10.Roll:Move10Rolling(rig,O,F,R,U,hip,t);break;
                case M10.Vault:
                    if(m10Over&&t>.62f){
                        if(move10Fluid)Move10Fly(rig,O,F,R,U,hip,0,-(t-.62f)*m10Length*M10Gravity*.7f,Mathf.Max(0,m10Y-m10ToY),dt);
                        else Move10InAir(rig,O,F,R,U,hip,0);
                    }else if(m10Over)Move10Climbing(rig,O,F,R,U,hip,t*1.2f);
                    else if(move10Fluid)Move10Spring(rig,O,F,R,U,hip,t);
                    else Move10Vaulting(rig,O,F,R,U,hip,t);
                    break;
                case M10.Mantle:Move10Climbing(rig,O,F,R,U,hip,t);break;
                case M10.Lower:case M10.Hang:Move10Hung(rig,O,F,R,U,hip,m10State==M10.Hang?1:t);break;
            }
            if(move10Fluid&&(m10State==M10.Air||m10State==M10.Vault))Move10Alive(rig);
            // Ease in from the pose before, so no move starts with a snap.
            if(body!=null){
                float w=Move10Ease(0,m10State==M10.Land?.07f:move10Fluid&&m10State==M10.Air?.1f:.16f,m10PoseTime);
                for(int i=0;i<body.joints.Length&&i<m10Entry.Length;i++){
                    var joint=body.joints[i];
                    if(!joint)continue;
                    if(w<1)joint.localRotation=Quaternion.Slerp(m10Entry[i],joint.localRotation,w);
                    if(move10Fluid&&dt>0){Move10Turn(m10Shown[i],joint.localRotation,M10JointRate*dt,out var held);joint.localRotation=held;}
                    m10Shown[i]=joint.localRotation;
                }
                m10PelvisShown=rig.pelvis.localPosition;
                m10HasShown=true;
            }
            return true;
        }
        static float Move10Dip(float t)=>t<.28f?Mathf.SmoothStep(0,1,t/.28f):1-Move10Ease(.34f,1,t);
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
            Reach(side.thigh,side.knee,side.ankle,goal,walker.forward+walker.right*(side.sign*.12f));
            side.ankle.rotation=Quaternion.Slerp(turn,Quaternion.AngleAxis(pitch,walker.right)*walker.rotation*side.restFoot,weight);
        }
        Vector3 Move10Shoulder(BodySide side)=>side.upper.position;
        // goal is where the wrist goes; 'flat' lays the palm down with the fingers ahead.
        void Move10Hand(CastRig rig,BodySide side,Vector3 goal,float weight,float flat=0,bool low=false){
            if(weight<=0)return;
            var hand=side.wrist;
            if(weight<1)goal=Vector3.Lerp(hand.position,goal,weight);
            var F=walker.forward;var R=walker.right;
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
                if(weight>.98f&&(m10State!=M10.Mantle||m10Time>.25f*m10Length&&m10Time<.55f*m10Length))Move10Measure(Vector3.Distance(side.wrist.position,goal));
            }
        }
        void Move10Measure(float error){
            m10HandError=error;
            if(error>m10HandWorst)m10HandWorst=error;
        }
        void Move10InAir(CastRig rig,Vector3 O,Vector3 F,Vector3 R,Vector3 U,float hip,float run){
            float rise=Move10Ease(-3.2f,1.5f,m10State==M10.Air?m10Vy:-2);
            float tuck=1-Mathf.Clamp01(Mathf.Abs(m10State==M10.Air?m10Vy:2)/4.5f);
            Move10Pelvis(rig,O+U*(hip-.04f*tuck));
            Move10Bend(rig,R,6+run*9+tuck*5);
            float ankle=rig.left.heelHeight;
            var lead=O+F*Mathf.Lerp(Mathf.Lerp(.06f,.14f,rise),Mathf.Lerp(.42f,.5f,rise),run)
                +U*(ankle+Mathf.Lerp(Mathf.Lerp(.03f,.2f+.2f*tuck,rise),Mathf.Lerp(.07f,.4f,rise),run))-R*.11f;
            var trail=O+F*Mathf.Lerp(Mathf.Lerp(.02f,-.12f,rise),Mathf.Lerp(-.16f,-.48f,rise),run)
                +U*(ankle+Mathf.Lerp(Mathf.Lerp(.02f,.16f+.18f*tuck,rise),Mathf.Lerp(.16f,.34f,rise),run))+R*.11f;
            Move10Foot(rig,rig.left,lead,-8*run);
            Move10Foot(rig,rig.right,trail,35*run*rise+10);
            float wild=m10State==M10.Air?Mathf.Clamp01((m10Peak-m10Y-1.2f)/1.5f):0;
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                float s=side.sign;
                // The arm opposite the leading leg swings through.
                float swing=s>0?1:-1;
                var up=Move10Shoulder(side)+F*Mathf.Lerp(.2f,.02f+.3f*swing,run)+U*Mathf.Lerp(-.2f,-.17f+.14f*swing,run)+R*(s*.2f);
                var down=Move10Shoulder(side)+F*.08f-U*.3f+R*(s*.36f);
                var goal=Vector3.Lerp(down,up,rise);
                if(wild>0){
                    float a=Time.time*10+s*1.7f;
                    goal=Vector3.Lerp(goal,Move10Shoulder(side)+R*(s*.46f)+U*(.14f+.2f*Mathf.Sin(a))+F*(.16f*Mathf.Cos(a)),wild);
                }
                Move10Hand(rig,side,goal,1,0,wild<.5f);
            }
        }
        void Move10Landing(CastRig rig,Vector3 O,Vector3 F,Vector3 R,Vector3 U,float hip,float t){
            float k=Move10Dip(t)*m10Impact;
            Move10Pelvis(rig,O+U*(hip-.46f*k)-F*(.08f*k));
            Move10Bend(rig,R,38*k);
            float ankle=rig.left.heelHeight;
            Move10Foot(rig,rig.left,O+F*.12f-R*.14f+U*ankle,0);
            Move10Foot(rig,rig.right,O-F*.1f+R*.14f+U*ankle,8*k);
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                Move10Hand(rig,side,Move10Shoulder(side)+F*(.12f+.28f*k)-U*(.45f-.12f*k)+R*(side.sign*(.12f+.14f*k)),Mathf.Clamp01(k*2));
            }
        }
        void Move10Staggering(CastRig rig,Vector3 O,Vector3 F,Vector3 R,Vector3 U,float hip,float t){
            float k=(1-Move10Ease(.3f,1,t));
            float a=m10Time*9;
            Move10Pelvis(rig,O+U*(hip-.34f*k)+F*(.05f*k)+R*(.05f*Mathf.Sin(a*.5f)*k));
            Move10Bend(rig,R,44*k);
            float ankle=rig.left.heelHeight;
            Move10Foot(rig,rig.left,O+F*(.16f*k*Mathf.Max(0,Mathf.Sin(a*.6f))+.08f)-R*.16f+U*(ankle+.07f*k*Mathf.Max(0,Mathf.Cos(a*.6f))),0);
            Move10Foot(rig,rig.right,O-F*.14f*k+R*.17f+U*ankle,10*k);
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                Move10Hand(rig,side,Move10Shoulder(side)+F*(.2f+.1f*Mathf.Sin(a+side.sign))-U*(.42f-.2f*k)+R*(side.sign*(.18f+.2f*k)),k);
            }
        }
        void Move10Rolling(CastRig rig,Vector3 O,Vector3 F,Vector3 R,Vector3 U,float hip,float t){
            float k=Move10Ease(0,.18f,t)*(1-Move10Ease(.74f,1,t));
            float ball=Mathf.Lerp(hip,.4f,k);
            Move10Pelvis(rig,O+U*ball);
            Move10Bend(rig,R,62*k);
            rig.head.rotation=Quaternion.AngleAxis(45*k,R)*rig.head.rotation;
            float ankle=rig.left.heelHeight;
            var centre=O+U*Mathf.Lerp(hip,.46f,k);
            Move10Foot(rig,rig.left,Vector3.Lerp(O+F*.1f-R*.13f+U*ankle,centre+F*.24f-R*.12f-U*.22f,k),20*k);
            Move10Foot(rig,rig.right,Vector3.Lerp(O-F*.1f+R*.13f+U*ankle,centre+F*.16f+R*.12f-U*.26f,k),30*k);
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                Move10Hand(rig,side,centre+F*.4f+R*(side.sign*.2f)-U*.05f,k);
            }
            // Over one shoulder, head tucked, and up onto the feet.
            var turn=Quaternion.AngleAxis(360*Move10Ease(.08f,.8f,t),walk12Lands?(R+F*.38f).normalized:R);
            rig.body.SetPositionAndRotation(centre+turn*(rig.body.position-centre),turn*rig.body.rotation);
        }
        // One hand on the top, hips over beside it, legs swung through.
        void Move10Vaulting(CastRig rig,Vector3 O,Vector3 F,Vector3 R,Vector3 U,float hip,float t){
            var edge=new Vector2(m10Edge.x,-m10Edge.z);
            float total=Mathf.Max(.1f,(m10To-m10From).magnitude);
            float a=Vector2.Dot(edge-m10From,m10Dir),b=a+m10Depth,x=Vector2.Dot(player-m10From,m10Dir);
            float k=Move10Ease(a-.75f,a,x)*(1-Move10Ease(b,Mathf.Min(total,b+.65f),x));
            float ground=Mathf.Lerp(m10FromY,m10ToY,x/total);
            float high=m10TopY+.26f;
            var pelvis=new Vector3(O.x,Mathf.Lerp(ground+hip,high,k),O.z)+R*(.1f*k);
            Move10Pelvis(rig,pelvis);
            rig.pelvis.rotation=Quaternion.AngleAxis(16*k,F)*rig.pelvis.rotation;
            rig.spine.rotation=Quaternion.AngleAxis(24*k,F)*rig.spine.rotation;
            Move10Bend(rig,R,36*k);
            float plant=Move10Ease(a-.65f,a-.3f,x)*(1-Move10Ease(a+.2f,a+.6f,x));
            var hold=m10Edge-R*.32f+F*Mathf.Min(.12f,m10Depth*.5f)+U*.05f;
            Move10Draw(rig,rig.left,hold,plant,.3f);
            pelvis=rig.pelvis.position;
            float floorY=ground+rig.left.heelHeight,clear=m10TopY+.13f;
            float swing=Move10Ease(a-.35f,b+.45f,x);
            var lead=pelvis+R*(.4f+.16f*Mathf.Sin(Mathf.PI*swing))+F*Mathf.Lerp(.02f,.62f,swing)-U*(.36f-.14f*Mathf.Sin(Mathf.PI*swing));
            var trail=pelvis+R*(.28f+.18f*Mathf.Sin(Mathf.PI*swing))+F*Mathf.Lerp(-.48f,.3f,swing)-U*.34f;
            lead.y=Mathf.Max(lead.y,clear);trail.y=Mathf.Max(trail.y,clear+.03f);
            var run0=rig.left.ankle.position;var run1=rig.right.ankle.position;
            run0.y=Mathf.Max(run0.y,floorY);run1.y=Mathf.Max(run1.y,floorY);
            Move10Foot(rig,rig.left,Vector3.Lerp(run0,lead,k),15*k);
            Move10Foot(rig,rig.right,Vector3.Lerp(run1,trail,k),30*k);
            Move10Hand(rig,rig.left,hold,plant,1);
            if(plant>.98f&&Mathf.Abs(x-a)<.15f)Move10Measure(Vector3.Distance(rig.left.wrist.position,hold));
            Move10Hand(rig,rig.right,Move10Shoulder(rig.right)+R*.34f-U*.22f-F*Mathf.Lerp(-.12f,.26f,swing),k,0,true);
        }
        // Reach, pull, knee up, stand.
        void Move10Climbing(CastRig rig,Vector3 O,Vector3 F,Vector3 R,Vector3 U,float hip,float t){
            t=Mathf.Clamp01(t);
            float reach=Move10Ease(0,.2f,t),pull=Move10Ease(.24f,.55f,t),push=Move10Ease(.55f,.75f,t),stand=Move10Ease(.75f,.96f,t);
            // Little to hold on something low: it is stepped up, with the hands left free.
            float hold=Move10Ease(.55f,.9f,m10TopY-m10FromY);
            float low=Mathf.Min(m10FromY+hip-.14f*reach,Mathf.Max(m10FromY+hip-.34f*reach,m10TopY+.35f)),waist=Mathf.Max(low,m10TopY-.08f),over=m10TopY+.38f;
            float y=Mathf.Lerp(Mathf.Lerp(low,waist,pull),over,push);
            y=Mathf.Lerp(y,O.y+hip,stand);
            var pelvis=new Vector3(O.x,y,O.z)+F*(.08f*push*(1-stand));
            Move10Pelvis(rig,pelvis);
            Move10Bend(rig,R,(20*reach+14*pull+26*push)*(1-stand));
            float grip=Move10Ease(.04f,.2f,t)*(1-Move10Ease(.66f,.82f,t))*hold;
            Move10Draw(rig,rig.left,Move10GripAt(rig.left,R,F,.23f),grip,.4f);
            Move10Draw(rig,rig.right,Move10GripAt(rig.right,R,F,.23f),grip,.4f);
            pelvis=rig.pelvis.position;y=pelvis.y;
            float ankle=rig.left.heelHeight;
            var wall=new Vector3(m10Edge.x,0,m10Edge.z)-F*.13f;
            // Toes against the face while hanging from the arms.
            var down0=new Vector3(wall.x,Mathf.Max(m10FromY+ankle,y-.72f),wall.z)-R*.15f;
            var down1=new Vector3(wall.x,Mathf.Max(m10FromY+ankle,y-.9f),wall.z)+R*.15f;
            var knee=m10Edge-R*.2f+F*.14f+U*(ankle+.02f);
            var top0=O+F*.08f-R*.12f+U*ankle;var top1=O-F*.08f+R*.12f+U*ankle;
            var left=Vector3.Lerp(Vector3.Lerp(down0,knee,Move10Ease(.5f,.68f,t)),top0,stand);
            var right=Vector3.Lerp(down1,top1,Move10Ease(.66f,.92f,t));
            // The second shoe clears the edge on the way up.
            right.y=Mathf.Max(right.y,m10TopY+ankle+.12f*Mathf.Sin(Mathf.PI*Move10Ease(.66f,.92f,t))-(1-Move10Ease(.66f,.74f,t))*2);
            Move10Foot(rig,rig.left,left,10*pull*(1-push),reach);
            Move10Foot(rig,rig.right,right,25*pull*(1-stand),reach);
            Move10Grip(rig,R,F,grip,.23f);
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
