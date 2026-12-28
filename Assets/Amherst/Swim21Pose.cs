using UnityEngine;

// The swimmer's figure, made in code over the standing clip: crawl with rolling shoulders
// and a flutter kick, treading water when still, a glide with a two-arm sweep when under.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        float swim21Prone,swim21Phase,swim21Kick,swim21In,swim21Tilt,swim21Pitch,swim21Lift,swim21Leaving,swim21Carry;

        void Swim21Posed(CastRig rig,float dt){
            var body=folk9Travelers[traveler]??=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
            var set=folk9Library.sets[body.gender];
            var idle=set["idle_neutral_01"];
            if(m10Posed!=M10.Swim){swim21In=0;swim21Prone=0;swim21Tilt=0;folk9Left.Clear();folk9Right.Clear();}
            m10Posed=M10.Swim;m10LandTime=9;
            var pose=folk9Me;pose.Begin();pose.Add(idle,m10Time/idle.length,1);pose.Apply(body);
            rig.body.localPosition=Vector3.zero;

            float speed=m10Vel.magnitude;
            bool under=swim21Dive>.35f;
            swim21In=Mathf.MoveTowards(swim21In,1,dt*2.5f);
            swim21Prone=Mathf.MoveTowards(swim21Prone,speed>.35f||under?1:0,dt*1.5f);
            swim21Tilt=Mathf.MoveTowards(swim21Tilt,under?swim21Rising?-32:I1Held(Cmd.Interact)||I1Held(Cmd.Dive)?22:0:0,dt*60);
            float prone=Mathf.SmoothStep(0,1,swim21Prone),enter=Mathf.SmoothStep(0,1,swim21In);
            // A stroke a second or so, faster when sprinting; slow sweeps under water.
            swim21Phase=Mathf.Repeat(swim21Phase+dt*(under?2.6f:2.8f+speed*1.5f),Mathf.PI*200);
            swim21Kick=Mathf.Repeat(swim21Kick+dt*(under?5:speed>.35f?9+speed*2:3.6f),Mathf.PI*200);

            swim21Lift=Coop29SwimPose(rig,walker.position,walker.forward,walker.right,body.ratio,swim21Phase,swim21Kick,swim21Tilt,
                swim21Surf-swim21Dive,m10Y,m10Time,prone,enter,under,out swim21Pitch);
            swim21Leaving=1;
            Move10Ease(body,(int)M10.Swim,.35f,dt);
        }
        float Coop29SwimPose(CastRig rig,Vector3 origin,Vector3 F,Vector3 R,float ratio,float phase,float kickPhase,float tilt,
            float level,float low,float time,float prone,float enter,bool under,out float angle){
            var U=Vector3.up;
            float pitch=(Mathf.Lerp(8,78,prone)+tilt)*enter;
            var turn=Quaternion.AngleAxis(pitch,R);
            var along=turn*U;      // hips to head
            var belly=turn*F;      // where the chest faces
            rig.body.RotateAround(rig.pelvis.position,R,pitch);
            float hip=level-Mathf.Lerp(.44f,.14f,prone)*ratio+Mathf.Sin(time*2.1f)*.025f*(1-prone);
            hip=Mathf.Max(hip,low+.22f);
            float stand=origin.y+.94f*ratio;
            float offset=(hip-stand)*enter;
            Move10Pelvis(rig,new Vector3(origin.x,stand+offset,origin.z));

            float crawl=under?0:prone,roll=Mathf.Sin(phase)*20*crawl;
            rig.spine.rotation=Quaternion.AngleAxis(roll,along)*rig.spine.rotation;
            rig.head.rotation=Quaternion.AngleAxis(-pitch*.68f,R)*Quaternion.AngleAxis(-roll*.7f,along)*rig.head.rotation;

            float size=ratio;
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                float sign=side.sign,cycle=phase+(sign>0?Mathf.PI:0);
                var shoulder=side.upper.position;
                // Treading: hands scull in front of the chest.
                var tread=shoulder+F*(.26f+.07f*Mathf.Cos(phase*1.7f))*size+R*(sign*(.2f+.14f*Mathf.Sin(phase*1.7f)))-U*.27f*size;
                Vector3 stroke,bend;
                if(under){
                    // Both arms together: reach ahead, sweep out and back, glide.
                    float s=Mathf.SmoothStep(0,1,.5f-.5f*Mathf.Cos(phase));
                    stroke=shoulder+along*Mathf.Lerp(.55f,-.12f,s)*size+R*(sign*(.04f+.42f*Mathf.Sin(Mathf.PI*s)))+belly*.1f;
                    bend=R*sign;
                }else{
                    // Crawl: over the water with the elbow high, then pull through underneath.
                    float reach=Mathf.Cos(cycle),lift=Mathf.Sin(cycle);
                    stroke=shoulder+along*(reach*.5f*size)+belly*(lift>0?-lift*.3f:-lift*.38f)*size+R*(sign*.14f);
                    bend=lift>0?R*(sign*.6f)-belly:R*(sign*.8f)-along*.3f;
                }
                var hand=Vector3.Lerp(tread,stroke,prone);
                var elbow=Vector3.Lerp(R*(sign*.8f)-F*.4f-U*.2f,bend,prone);
                Reach(side.upper,side.lower,side.wrist,Vector3.Lerp(side.wrist.position,hand,enter),elbow);

                // Legs: an eggbeater upright, a flutter lying flat.
                float kick=kickPhase+(sign>0?Mathf.PI:0);
                var pelvis=rig.pelvis.position;
                var paddle=pelvis-U*(.66f+.08f*Mathf.Sin(kick))*size+F*(.1f+.16f*Mathf.Cos(kick))+R*(sign*(.17f+.09f*Mathf.Sin(kick*.5f)));
                var flutter=pelvis-along*.84f*size+belly*(Mathf.Sin(kick)*(under?.1f:.17f))+R*(sign*.11f);
                var foot=Vector3.Lerp(paddle,flutter,prone);
                Reach(side.thigh,side.knee,side.ankle,Vector3.Lerp(side.ankle.position,foot,enter),Vector3.Lerp(F,belly,prone)+R*(sign*.12f));
                side.ankle.rotation=Quaternion.AngleAxis(38*prone*enter,R)*side.ankle.rotation;
            }
            angle=pitch;return offset;
        }
        // Out of the water the body comes upright over a moment rather than at once.
        float Swim21Fade(float dt){
            swim21Leaving=Mathf.Max(0,swim21Leaving-dt/.45f);
            return Mathf.SmoothStep(0,1,swim21Leaving);
        }
        // On the feet: after the stroll has posed them.
        void Swim21Settle(CastRig rig,float dt){
            if(swim21Leaving<=0||!Move10Active||m10State==M10.Swim)return;
            float w=Swim21Fade(dt);
            rig.body.position+=Vector3.up*(Mathf.Clamp(swim21Lift,-.5f,.5f)*w);
            rig.body.RotateAround(rig.pelvis.position,walker.right,swim21Pitch*w);
        }
        // Straight into a set piece (the mantle): the tilt is taken off before the hands and feet are
        // placed, and the height goes with the pelvis (Move10Climbing adds swim21Carry).
        void Swim21Carry(CastRig rig,float dt){
            swim21Carry=0;
            if(swim21Leaving<=0)return;
            float w=Swim21Fade(dt);
            swim21Carry=swim21Lift*w;
            rig.body.RotateAround(rig.pelvis.position,walker.right,swim21Pitch*w);
        }
    }
}
