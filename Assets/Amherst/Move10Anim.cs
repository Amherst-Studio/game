using UnityEngine;
using static Amherst.WorldData;

// Keep the hands and feet on the ledge measured by the mover.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        readonly Anim128Motion anim128Player=new Anim128Motion();
        readonly Quaternion[] m10RestTurn=new Quaternion[4];
        readonly bool[] m10RestKnown=new bool[4];
        M10 m10Posed=M10.Ground;
        float m10HandError,m10HandWorst;
        bool m10Leapt;

        // A small hop or a rolled-out landing taken at speed: the stride carries on through it.
        bool Move10Running=>m10State==M10.Roll||m10State==M10.Land&&m10Impact<.5f&&m10InDir.sqrMagnitude>.01f&&m10Vel.sqrMagnitude>4;

        // Action overlays and swimming can interrupt one another between clip samples.
        sealed partial class Anim128Motion {
            struct Joint {
                internal Quaternion shown,entry;
                internal Vector3 shown277,entryPosition;
            }
            Joint[] history;
            Folk9Body source;
            float elapsed,duration;
            int last;
            internal void Reset()=>source=null;
            internal void Apply(Folk9Body body,int key,float seconds,float dt){
                var joints=body.joints;
                if(history==null||history.Length<joints.Length)history=new Joint[joints.Length];
                bool change=source==body&&dt<=.25f&&last!=key;
                if(source!=body||dt>.25f)duration=0;
                if(change){duration=seconds;elapsed=0;}
                elapsed+=dt;
                float weight=elapsed<duration?Mathf.SmoothStep(0,1,elapsed/duration):1;
                for(int i=0;i<joints.Length;i++){
                    var joint=joints[i];
                    if(joint==body.rig.transform)continue;
                    ref var h=ref history[i];
                    if(change){h.entry=h.shown;h.entryPosition=h.shown277;}
                    joint.GetLocalPositionAndRotation(out h.shown277,out h.shown);
                    if(weight>=1)continue;
                    h.shown=Quaternion.Slerp(h.entry,h.shown,weight);
                    h.shown277=Vector3.Lerp(h.entryPosition,h.shown277,weight);
                    joint.SetLocalPositionAndRotation(h.shown277,h.shown);
                }
                last=key;source=body;
            }
        }
        // A move cut short (R, a map jump) must not leave the body turned.
        void Move10Upright(){
            if(activePerson!=null&&m10RestKnown[traveler])activePerson.body.localRotation=m10RestTurn[traveler];
        }
        static Folk9Clip Air308(Folk9Library.Set set,Folk9Pose pose,Folk9Fade fade,ref Player308 player,
            M10 state,float t,float elapsed,bool jump,bool running,bool left,float dt,float rise){
            var clip=set.clips["own_fall"];
            float phase=elapsed/clip.length;
            int key=(int)state;
            switch(state){
                case M10.Air:
                    var launch=set.clips[running?(left?"own_leap_other":"own_leap"):"own_jump"];
                    if(jump&&elapsed<=launch.length+.25f){
                        clip=launch;
                        phase=Mathf.Min(.99999f,elapsed/clip.length);
                    }else{
                        key=-1;
                        if(jump)phase=(elapsed-launch.length-.25f)/clip.length;
                    }
                    break;
                case M10.Stagger:
                    clip=set["hit"];phase=t;break;
                case M10.Mantle:
                case M10.Vault:
                    clip=set.clips[state==M10.Mantle?"own_climb":"own_vault"];
                    phase=state==M10.Mantle?clip.ClimbPhase(t,rise):t;break;
            }
            if(player.air!=clip&&state is not (M10.Vault or M10.Mantle))player.LeaveGround();
            player.air=clip;player.land=null;
            pose.Begin(true,true);
            pose.Add(clip,clip.Loops?phase:Mathf.Min(.999f,phase),1);
            fade.Blend(pose,key,state is M10.Vault or M10.Mantle?.16f:.21f,dt);
            return clip;
        }

        bool Move10PoseBody(CastRig rig,float dt){
            if(!m10RestKnown[traveler]){m10RestKnown[traveler]=true;m10RestTurn[traveler]=rig.body.localRotation;}
            rig.body.localRotation=m10RestTurn[traveler];
            var was=m10Posed;
            if(m10State==M10.Swim){Swim21Posed(rig,dt);return true;}
            var body=folk9Travelers[traveler]??=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
            var set=folk9Library.players[body.gender];
            if(m10State is M10.Ground or M10.Land or M10.Roll){
                if(was==M10.Air)player308.Land(set,m10LastLandFall);
                if(was!=M10.Ground){
                    folk9Metres=m10Speed*dt;
                    move277Root=walker.position;
                    player308.grade=0;
                }
                m10Posed=M10.Ground;
                return false;
            }
            if(m10State!=was||m10State==M10.Air&&m10Time<=dt&&m10Vy>1){
                m10Leapt=m10State==M10.Air&&m10Vy>1;
                leap308=m10Leapt&&m10Vel.sqrMagnitude>4;
                if(m10State is not (M10.Mantle or M10.Vault))anim124Floor.Clear();
                anim124LookTime=0;
                folk9Turning=false;folk9TurnWait=anim124TurnRate=0;
            }
            m10Posed=m10State;
            float t=Mathf.Clamp01(m10Time/Mathf.Max(.05f,m10Length));
            var clip=Air308(set,folk9Me,fade308,ref player308,m10State,t,m10Time,m10Leapt,leap308,move277TakeLeft,dt,m10TopY-m10FromY);
            folk9Me.Apply(body);
#if AMHERST_TESTS
            Play308Raw();
#endif
            rig.body.localPosition=Vector3.zero;
            Swim21Carry(rig,dt);
            if(m10State is M10.Mantle or M10.Vault){
                rig.body.position+=Vector3.up*swim21Carry;
                bool vault=m10State==M10.Vault;
                Edge308(rig,clip,t,m10Edge,Hit132World(m10Dir),!vault,
                    m10FromY,arms29Held==0&&!(vault&&m10NoHands),true,m10Depth,m10ToY,dt,down:player308.Support(folk9Me),
                    palm:vault&&m10HasPalm?m10Palm:(Vector3?)null);
            }else if(m10State is M10.Lower or M10.Hang)
                Move10Hung(rig,walker.position,walker.forward,walker.right,Vector3.up,.94f*body.ratio,m10State==M10.Hang?1:t);
            return true;
        }
        bool leap308;
        const float Vault144Height=1.2f;
        bool Vault144Plant=>m10State==M10.Vault&&!m10Over&&!m10NoHands&&m10TopY-m10FromY>=.48f&&arms29Held==0;
        static void Move10Pelvis(CastRig rig,Vector3 to)=>rig.body.position+=to-rig.pelvis.position;
        void Move10Bend(CastRig rig,Vector3 right,float degrees){
            rig.spine.rotation=Quaternion.AngleAxis(degrees,right)*rig.spine.rotation;
            rig.head.rotation=Quaternion.AngleAxis(-degrees*.55f,right)*rig.head.rotation;
        }
        // Ease into a constraint so the shelf foot doesn't feel a sudden stop.
        static float MoveGap496(float gap,float band){
            if(gap>=band)return gap;
            float near=Mathf.Max(0,gap+band);
            return near*near/(4*band);
        }
        // An edge out of arm's length draws the body to it (before the feet are placed).
        static void Move10Draw(CastRig rig,BodySide side,Vector3 goal,float weight,float most){
            var to=goal-side.upper.position;
            float arm=Vector3.Distance(side.upper.position,side.lower.position)+Vector3.Distance(side.lower.position,side.wrist.position);
            float excess=to.magnitude-arm*.95f;
            float pull=MoveGap496(excess,most*.3f)-MoveGap496(excess-most,most*.3f);
            if(pull>0)rig.body.position+=to.normalized*(pull*weight);
        }
        void Move10Measure(float error){
            m10HandError=error;
            if(error>m10HandWorst)m10HandWorst=error;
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
            float weight=Move10Ease(.15f,.55f,t);
            for(int i=0;i<2&&weight>0;i++){
                var arm=i==0?rig.left:rig.right;
                var point=wall+R*(arm.sign*.2f);
                var goal=Move277Wrist(arm,point,F,out var flat);
                Move277Press(arm,goal,flat,F,weight);
                if(weight>.98f)Move10Measure(Vector3.Distance(Move277Pad(arm),point));
            }
        }
    }
}
