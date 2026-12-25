using System;
using UnityEngine;
using static Amherst.WorldData;

// Poses that keep moving. In the air the shape follows the vertical speed and the
// time left to the landing; over an obstacle it follows the distance travelled.
// Nothing here moves the player: collision and physics stay as they were.
// -nopose10 gives back the old poses.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        static readonly bool move10Fluid=!Valley.Has("-nopose10");
        const float M10JointRate=1150;                 // degrees a second: a quick human joint
        float m10TakeY,m10LeadSide=-1,m10Flail,m10FlailPhase,m10OutTime=9,m10AbsorbTime=9,m10Absorb;
        int m10PoseJumps=-1;
        bool m10PoseFresh;

        // ---------------------------------------------------------------- airborne
        void Move10Fly(CastRig rig,Vector3 O,Vector3 F,Vector3 R,Vector3 U,float hip,float run,float vy,float height,float dt){
            float g=M10Gravity;
            float left=(vy+Mathf.Sqrt(vy*vy+2*g*Mathf.Max(0,height)))/g;      // seconds to the landing
            float rise=Mathf.Clamp01(vy/3.2f);                                // 1 leaving, 0 at the top
            float fall=Mathf.Clamp01(-vy/3.2f);
            float apex=1-Mathf.Max(rise,fall);
            // How far through the way down: the legs keep travelling until the ground.
            float through=vy<0?Mathf.Clamp01(1-left/.52f):0;
            float reach=Move10Ease(0,1,through);
            bool jumped=m10State==M10.Air&&m10PoseFresh;
            float risen=m10Y-m10TakeY;
            float push=jumped&&vy>0?1-Move10Ease(.04f,.3f,risen):0;
            float dip=jumped?Mathf.Sin(Mathf.PI*Mathf.Clamp01(m10Time/.11f)):0;
            float lost=m10State==M10.Air?m10Peak-m10Y:0;
            float wild=Mathf.Clamp01((-vy-2.4f)/4f)*Mathf.Clamp01((lost-.9f)/.9f);
            m10Flail=Mathf.MoveTowards(m10Flail,wild,dt*5);wild=m10Flail;
            m10FlailPhase+=dt*Mathf.PI*2*Mathf.Lerp(1.2f,2.1f,Mathf.Clamp01(-vy/13f));
            float ankle=rig.left.heelHeight;

            Move10Pelvis(rig,O+U*(hip-.1f*dip+.03f*rise*(1-dip)-.05f*apex));
            float lean=Mathf.Lerp(6,13,run)+10*dip+9*apex+4*Mathf.Clamp(vy,-3.4f,3.4f)*(1-wild);
            Move10Bend(rig,R,lean+wild*(8+8*Mathf.Sin(m10FlailPhase*.5f)));
            float lead=m10LeadSide;
            // The shoulders turn against the legs and follow through.
            rig.spine.rotation=Quaternion.AngleAxis(lead*run*(14*rise+10*apex-12*reach),U)*rig.spine.rotation;
            if(wild>0)rig.spine.rotation=Quaternion.AngleAxis(9*wild*Mathf.Sin(m10FlailPhase*.7f),F)*rig.spine.rotation;

            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                float s=side.sign;
                bool front=s==lead;
                // Ankle (ahead, above the feet line) and toe pitch: rising, at the top, at the ground.
                Vector3 up,top,down;
                if(front){
                    up=Vector3.Lerp(new Vector3(.03f,.0f,30),new Vector3(.24f,.36f,6),run);
                    top=Vector3.Lerp(new Vector3(.22f,.52f,4),new Vector3(.62f,.42f,-14),run);
                    down=Vector3.Lerp(new Vector3(.2f,-.02f,-14),new Vector3(.46f,.0f,-18),run);
                }else{
                    up=Vector3.Lerp(new Vector3(-.04f,.02f,36),new Vector3(-.56f,.02f,44),run);
                    top=Vector3.Lerp(new Vector3(.0f,.46f,34),new Vector3(-.54f,.46f,46),run);
                    down=Vector3.Lerp(new Vector3(.02f,.0f,-8),new Vector3(-.3f,.24f,24),run);
                }
                // Stepping or dropping off something is no jump: the legs hang, they do not tuck.
                if(!m10PoseFresh)top=Vector3.Lerp(top,down,.65f);
                var shape=Vector3.Lerp(top,up,rise);
                if(vy<0)shape=Vector3.Lerp(top,down,reach);
                // A running leap: the back leg comes through high, not along the ground.
                if(!front)shape.y+=.1f*run*Mathf.Sin(Mathf.PI*through);
                var foot=O+F*shape.x+R*(s*.11f)+U*(ankle+shape.y);
                // A longer drop: the legs start working for balance well before the arms flail.
                float loose=vy<0?Mathf.Clamp01((lost-.5f)/.5f):0;
                if(loose>0){float c=m10FlailPhase*1.2f+s*1.6f;foot+=F*(.11f*loose*Mathf.Sin(c))+U*(.07f*loose*Mathf.Cos(c));}
                if(wild>0){
                    float a=m10FlailPhase+(s>0?Mathf.PI*.9f:0);
                    var pedal=O+F*(.06f+.26f*Mathf.Sin(a))+R*(s*(.16f+.05f*Mathf.Sin(a*.5f)))+U*(ankle+.18f+.17f*Mathf.Cos(a));
                    foot=Vector3.Lerp(foot,pedal,wild*(1-.7f*reach*Mathf.Clamp01(1-left*3)));
                }
                // Pushing off, the soles stay where they were and the legs straighten.
                if(push>0){
                    var stay=O+F*(front?.12f:-.1f)+R*(s*.11f);stay.y=Mathf.Max(m10TakeY,O.y-.32f)+ankle;
                    foot=Vector3.Lerp(foot,stay,front?push*(1-.7f*run):push);
                }
                Move10Foot(rig,side,foot,shape.z);

                // Hands from the shoulder: x out, y up, z ahead.
                float swing=-s*lead;                  // the arm opposite the front leg goes forward
                var rising=Vector3.Lerp(new Vector3(.19f,.2f,.34f),new Vector3(.18f,swing>0?.14f:-.22f,swing>0?.4f:-.34f),run);
                var high=Vector3.Lerp(new Vector3(.34f,.0f,.16f),new Vector3(.24f,swing>0?.08f:-.1f,swing>0?.36f:-.3f),run);
                var coming=Vector3.Lerp(new Vector3(.24f,-.34f,.18f),new Vector3(.2f,swing>0?-.3f:-.1f,swing>0?-.14f:.3f),run);
                var h=vy<0?Vector3.Lerp(high,coming,reach):Vector3.Lerp(high,rising,rise);
                if(vy<0){h.x+=.1f*Mathf.Sin(Mathf.PI*through);h.y+=.1f*Mathf.Sin(Mathf.PI*through)*(1-run);}
                // The swing starts from behind the body.
                if(push>0)h=Vector3.Lerp(h,new Vector3(.2f,-.42f,-.28f),Mathf.Clamp01(1-m10Time/.09f));
                var hand=Move10Shoulder(side)+F*h.z+U*h.y+R*(s*h.x);
                if(wild>0){
                    // Arms circle, elbows bent, never straight out to the sides.
                    float a=m10FlailPhase+(s>0?2.3f:0);
                    var wave=Move10Shoulder(side)+R*(s*(.26f+.08f*Mathf.Sin(a*.6f)))+U*(.08f+.26f*Mathf.Sin(a))+F*(.17f+.22f*Mathf.Cos(a));
                    hand=Vector3.Lerp(hand,wave,wild);
                }
                Move10Hand(rig,side,hand,1,0,true);
            }
        }

        // ---------------------------------------------------------------- vault
        // Five points evenly along the vault, out from the hips: x to the side, y up, z ahead.
        static readonly Vector3[] m10VaultLead={new Vector3(.12f,-.82f,.2f),new Vector3(.46f,-.3f,.16f),new Vector3(.54f,-.16f,.4f),new Vector3(.3f,-.5f,.54f),new Vector3(.12f,-.86f,.24f)};
        static readonly Vector3[] m10VaultTrail={new Vector3(-.12f,-.86f,-.3f),new Vector3(.14f,-.66f,-.46f),new Vector3(.44f,-.24f,-.14f),new Vector3(.32f,-.34f,.3f),new Vector3(-.08f,-.84f,-.2f)};
        static readonly Vector3[] m10VaultFree={new Vector3(.22f,-.36f,-.22f),new Vector3(.38f,.0f,.22f),new Vector3(.44f,.16f,.16f),new Vector3(.36f,-.04f,-.22f),new Vector3(.22f,-.42f,.2f)};
        static readonly Vector3[] m10VaultAfter={new Vector3(.24f,-.34f,.26f),new Vector3(.2f,-.28f,.3f),new Vector3(.34f,-.14f,.12f),new Vector3(.3f,-.3f,-.3f),new Vector3(.22f,-.44f,-.16f)};
        static Vector3 Move10Curve(Vector3[] k,float s){
            float at=Mathf.Clamp01(s)*(k.Length-1);
            int i=Mathf.Min(k.Length-2,(int)at);
            float t=at-i;
            Vector3 a=k[Mathf.Max(0,i-1)],b=k[i],c=k[i+1],d=k[Mathf.Min(k.Length-1,i+2)];
            return .5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t);
        }
        void Move10Spring(CastRig rig,Vector3 O,Vector3 F,Vector3 R,Vector3 U,float hip,float t){
            var edge=new Vector2(m10Edge.x,-m10Edge.z);
            float total=Mathf.Max(.1f,(m10To-m10From).magnitude);
            float a=Vector2.Dot(edge-m10From,m10Dir),b=a+m10Depth,x=Vector2.Dot(player-m10From,m10Dir);
            float mid=Mathf.Clamp((a+b)*.5f,.15f*total,.85f*total);
            // Half way through the shapes the hips are over the middle of the thing.
            float s=x<mid?.5f*x/mid:.5f+.5f*(x-mid)/Mathf.Max(.05f,total-mid);
            s=Mathf.Clamp01(Mathf.Lerp(s,t,.25f));
            float k=Move10Ease(a-.8f,a+.05f,x)*(1-Move10Ease(b-.05f,Mathf.Min(total+.1f,b+.75f),x));
            float ground=Mathf.Lerp(m10FromY,m10ToY,x/total);
            float high=m10TopY+.25f+.07f*Mathf.Sin(Mathf.PI*Mathf.Clamp01((x-a+.3f)/(m10Depth+.6f)));
            float crouch=.13f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.22f))+.11f*Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-.76f)/.24f));
            var pelvis=new Vector3(O.x,Mathf.Lerp(ground+hip-crouch,high,k),O.z)+R*(.12f*k);
            Move10Pelvis(rig,pelvis);
            float over=Mathf.Sin(Mathf.PI*s);
            rig.pelvis.rotation=Quaternion.AngleAxis(20*over,F)*Quaternion.AngleAxis(-14*over,U)*rig.pelvis.rotation;
            rig.spine.rotation=Quaternion.AngleAxis(20*over,F)*Quaternion.AngleAxis(Mathf.Lerp(16,-14,s),U)*rig.spine.rotation;
            Move10Bend(rig,R,10+32*over);
            float plant=Move10Ease(a-.7f,a-.28f,x)*(1-Move10Ease(a+.14f,a+.55f,x));
            var hold=m10Edge-R*.3f+F*Mathf.Min(.14f,m10Depth*.5f)+U*.05f;
            Move10Draw(rig,rig.left,hold,plant,.3f);
            pelvis=rig.pelvis.position;
            float floorY=ground+rig.left.heelHeight,clear=m10TopY+.12f;
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                // The leg away from the planted hand leads.
                var c=Move10Curve(i==1?m10VaultLead:m10VaultTrail,s);
                var foot=pelvis+R*c.x+U*c.y+F*c.z;
                // Over the thing the shoe stays above it; either side, above the ground.
                float above=Move10Ease(a-.45f,a-.05f,x+c.z)*(1-Move10Ease(b+.05f,b+.45f,x+c.z));
                foot.y=Mathf.Max(foot.y,Mathf.Lerp(floorY,clear+(i==0?.04f:0),above));
                Move10Foot(rig,side,foot,(i==1?20:34)*over);
            }
            var after=Move10Curve(m10VaultAfter,s);
            Move10Hand(rig,rig.left,Move10Shoulder(rig.left)+R*(-after.x)+U*after.y+F*after.z,1-plant,0,true);
            Move10Hand(rig,rig.left,hold,plant,1);
            if(plant>.98f&&Mathf.Abs(x-a)<.15f)Move10Measure(Vector3.Distance(rig.left.wrist.position,hold));
            var free=Move10Curve(m10VaultFree,s);
            Move10Hand(rig,rig.right,Move10Shoulder(rig.right)+R*free.x+U*free.y+F*free.z,1,0,true);
        }

        // Limbs are never quite still off the ground.
        void Move10Alive(CastRig rig){
            float a=Time.time*Mathf.PI*2*1.9f;
            var F=walker.forward;var R=walker.right;
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                float p=a+(i==0?0:2.1f);
                side.upper.rotation=Quaternion.AngleAxis(3.5f*Mathf.Sin(p),F)*side.upper.rotation;
                side.lower.rotation=Quaternion.AngleAxis(4f*Mathf.Sin(p+1.3f),R)*side.lower.rotation;
                side.thigh.rotation=Quaternion.AngleAxis(4.5f*Mathf.Sin(p+2.6f)+1.6f*Mathf.Sin(p*2.3f),R)*side.thigh.rotation;
                side.knee.rotation=Quaternion.AngleAxis(5f*Mathf.Sin(p+.7f),R)*side.knee.rotation;
            }
            rig.spine.rotation=Quaternion.AngleAxis(4f*Mathf.Sin(a*1.1f)+1.3f*Mathf.Sin(a*2.3f),R)*rig.spine.rotation;
        }

        // ---------------------------------------------------------------- joining up
        // A small hop taken at a run: the stride carries on through the landing.
        bool Move10Running=>move10Fluid&&m10State==M10.Land&&m10Impact<.5f&&m10InDir.sqrMagnitude>.01f&&m10Vel.sqrMagnitude>4;
        float m10SoftTime=9;bool m10SoftLimp;
        // Into the ragdoll: the drawn body eases from the last airborne shape to what
        // the physics does, no faster than a joint can turn. The physics is not touched.
        void Move10Soften(float dt){
            if(!Move10Limp){m10SoftLimp=false;return;}
            if(!m10SoftLimp){
                m10SoftLimp=true;
                m10SoftTime=move10Fluid&&m10HasShown?0:9;
                m10HasShown=false;m10Posed=M10.Ground;m10OutTime=m10AbsorbTime=9;
            }
            if(m10SoftTime>=.3f||dt<=0)return;
            m10SoftTime+=dt;
            var body=folk9Travelers[traveler];
            if(body==null)return;
            float w=Move10Ease(0,.2f,m10SoftTime);
            for(int i=0;i<body.joints.Length&&i<m10Shown.Length;i++){
                var joint=body.joints[i];
                if(!joint)continue;
                Move10Turn(m10Shown[i],Quaternion.Slerp(m10Shown[i],joint.localRotation,Mathf.Max(.5f,w)),M10JointRate*dt,out var next);
                joint.localRotation=next;m10Shown[i]=next;
            }
        }
        // A move begins: note where the feet left from and which was ahead.
        void Move10PoseBegin(CastRig rig){
            m10PoseFresh=m10State==M10.Air&&m10Vy>1;
            m10TakeY=m10Y-Mathf.Max(0,m10Vy)*m10Time;
            m10Flail=0;m10FlailPhase=1.2f;
            float ahead=Vector3.Dot(rig.left.ankle.position-rig.right.ankle.position,walker.forward);
            m10LeadSide=ahead>.03f?1:-1;            // the back foot comes through to lead
            m10PoseJumps=m10Jumps;
        }
        static float Move10Turn(Quaternion from,Quaternion to,float most,out Quaternion result){
            float angle=Quaternion.Angle(from,to);
            result=angle>most?Quaternion.RotateTowards(from,to,most):to;
            return angle;
        }
        // Back on the ground: the last airborne shape runs out into the walk, and the knees take the landing.
        void Move10Settle(CastRig rig,float dt){
            if(!move10Fluid||!Move10Active||m10State!=M10.Ground&&!Move10Running)return;
            var F=walker.forward;var R=walker.right;
            if(walk12DipTime<Walk12DipLength)m10AbsorbTime=9;
            Walk12Dip(rig,dt);
            if(m10AbsorbTime<.34f){
                m10AbsorbTime+=dt;
                float t=m10AbsorbTime/.34f;
                float k=m10Absorb*Mathf.Sin(Mathf.PI*Mathf.Pow(Mathf.Clamp01(t),.7f));
                float running=Mathf.Clamp01((m10Speed-1.5f)/3);
                var l=rig.left.ankle.position;var r=rig.right.ankle.position;
                var lt=rig.left.ankle.rotation;var rt=rig.right.ankle.rotation;
                rig.body.position-=Vector3.up*(Mathf.Lerp(.2f,.1f,running)*k);
                Reach(rig.left.thigh,rig.left.knee,rig.left.ankle,l,F-R*.12f);
                Reach(rig.right.thigh,rig.right.knee,rig.right.ankle,r,F+R*.12f);
                rig.left.ankle.rotation=lt;rig.right.ankle.rotation=rt;
                Move10Bend(rig,R,Mathf.Lerp(20,9,running)*k);
            }
            if(m10OutTime<.2f){
                m10OutTime+=dt;
                var body=folk9Travelers[traveler];
                if(body!=null){
                    float w=Move10Ease(0,.2f,m10OutTime);
                    for(int i=0;i<body.joints.Length&&i<m10Shown.Length;i++){
                        var joint=body.joints[i];
                        if(!joint)continue;
                        var want=Quaternion.Slerp(m10Entry[i],joint.localRotation,w);
                        Move10Turn(m10Shown[i],want,M10JointRate*dt,out var next);
                        joint.localRotation=next;m10Shown[i]=next;
                    }
                }
            }
        }
        // The first frame on the ground after being off it.
        void Move10PoseLanded(){
            var body=folk9Travelers[traveler];
            if(body!=null)Array.Copy(m10Shown,m10Entry,m10Entry.Length);
            m10OutTime=0;
            if(m10Posed==M10.Air){m10AbsorbTime=0;m10Absorb=Mathf.Clamp(.25f+m10LastLandFall*.6f,.35f,1);}
        }
    }
}
