using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial class Folk {
            public bool life21GuestSwing,life21GuestHit;
            public Life21Motion life21Motion;
            public Folk life21Target;
            public int life21TargetId;
            public bool life21Wide;
            public byte life21Impact;
        }
        // Only talk and phone have baked frames. Keep the existing rig budget,
        // but admit visible action poses before the ordinary 30 m cutoff.
        static bool Life21Action(Life21Pose pose)=>pose is Life21Pose.Crouch or Life21Pose.Shove
            or Life21Pose.Guard or Life21Pose.HandsUp or Life21Pose.Winded;
        static float Life21RigDistance(Folk f,float distance){
            if(distance>Coop16FolkReach||f.life21==0&&f.life21Motion.id==0)return distance;
            ref var m=ref f.life21Motion;
            bool fading=f.near>=0&&(Life21Action(m.pose)||m.fadeAction&&m.mix<1);
            return fading||Life21Action(f.life21Pose)||f.life21Swing>0||f.life21Hurt>0?Mathf.Min(distance,8):distance;
        }
        static string Life21Clip(Folk f){
            if(f.life21==0||f.rag!=null)return null;
            if(f.life21Pose==Life21Pose.Film)return "cell_phone_textmessage";
            if(f.act==Doing.Phone)return "cell_phone_talk_01";
            bool odd=(f.id&1)!=0;
            return f.life21Pose switch {
                Life21Pose.Speak or Life21Pose.Point or Life21Pose.Arms or Life21Pose.Palms=>
                    odd?"gestic_talk_neutral_01":"gestic_talk_relaxed_01",
                Life21Pose.Listen or Life21Pose.Shake=>odd?"gestic_listen_neutral_01":"gestic_listen_accept_02",
                Life21Pose.Guard or Life21Pose.Shove or Life21Pose.Winded=>"idle_breathe_01",
                Life21Pose.None=>null,
                _=>"idle_neutral_01"
            };
        }
        static int Life21Frame(Folk f){
            if(f.life21==0||f.rag!=null||f.pace>=.3f)return -1;
            if(f.act==Doing.Phone||f.life21Pose==Life21Pose.Film)return FolkLooks.FirstPhone;
            if(f.life21Pose is Life21Pose.Speak or Life21Pose.Point or Life21Pose.Arms or Life21Pose.Palms)
                return FolkLooks.FirstTalk+(int)Mathf.Repeat(f.look2*1.6f,3);
            return -1;
        }
        static void Life21Over(Folk f,Folk9Library.Set set,Folk9Pose pose){
            if(f.life21==0||f.rag!=null||f.life21Hurt<=0||!set.clips.TryGetValue("hit",out var hit))return;
            float t=Mathf.Clamp01(1-f.life21Hurt/.4f);
            pose.Over(hit,t,.65f*Mathf.Sin(Mathf.PI*t));
        }

        struct Life21ArmPose {
            Quaternion shoulder,elbow,hand;
            public void Capture(BodySide arm){
                shoulder=arm.upper.localRotation;elbow=arm.lower.localRotation;hand=arm.wrist.localRotation;
            }
            public void Blend(BodySide arm,float t){
                arm.upper.localRotation=Quaternion.Slerp(shoulder,arm.upper.localRotation,t);
                arm.lower.localRotation=Quaternion.Slerp(elbow,arm.lower.localRotation,t);
                arm.wrist.localRotation=Quaternion.Slerp(hand,arm.wrist.localRotation,t);
            }
        }
        struct Life21Upper {
            Quaternion spine,head;
            Life21ArmPose left,right;
            public void Capture(CastRig rig){
                spine=rig.spine.localRotation;head=rig.head.localRotation;
                left.Capture(rig.left);right.Capture(rig.right);
            }
            public void Blend(CastRig rig,float t){
                rig.spine.localRotation=Quaternion.Slerp(spine,rig.spine.localRotation,t);
                rig.head.localRotation=Quaternion.Slerp(head,rig.head.localRotation,t);
                left.Blend(rig.left,t);right.Blend(rig.right,t);
            }
        }
        struct Life21Motion {
            public int id,frame;
            public CastRig rig;
            public Life21Pose pose;
            public bool phone,fadeAction;
            public float mix,clock,curl,point;
            public Life21Upper from,last;
            public Vector3 aim;
        }

        static void Life21Recoil(Folk f,CastRig rig,float left){
            float w=Mathf.Sin(Mathf.PI*Mathf.Clamp01(1-left/.4f));
            float sign=f.life21Impact==2?-1:1;
            bool low=f.life21Impact==2;
            rig.spine.rotation=Quaternion.AngleAxis(sign*15*w,Vector3.up)*
                Quaternion.AngleAxis((low?36:-7)*w,rig.body.right)*rig.spine.rotation;
            rig.head.rotation=Quaternion.AngleAxis((low?8:24)*sign*w,Vector3.up)*
                Quaternion.AngleAxis((low?12:-9)*w,rig.body.right)*rig.head.rotation;
        }

        static Vector3 Life21Aim(CastRig target,int kind,float scale){
            var chest=Vector3.Lerp(target.left.upper.position,target.right.upper.position,.5f);
            Vector3 centre=kind==3?target.head.position-Vector3.up*(.045f*scale):
                kind==2?Vector3.Lerp(chest,target.spine.position,.85f):chest-Vector3.up*(.08f*scale);
            return centre+target.body.forward*((kind==3?.095f:.135f)*scale)
                +target.body.right*((kind==2?.075f:-.075f)*scale);
        }
        static BodySide Life21Hand(CastRig rig,int kind)=>kind==2?rig.left:rig.right;
        static Vector3 Life21Knuckle(BodySide arm)=>arm.digits[2,0].position;
        bool Life21Rig(Folk f,out CastRig rig){
            rig=null;
            if(f==null||!f.alive||f.rag!=null||folkPool==null||(uint)f.near>=folkPool.Length)return false;
            int slot=folkPoolUser[f.near];
            if((uint)slot>=folks.Length||folks[slot]!=f)return false;
            rig=folkPool[f.near];return true;
        }
        void Life21Punch(Folk f,CastRig rig,float left){
            int kind=Mathf.Clamp((int)f.life21Blow,1,3);
            float t=.34f-left;
            float load=Mathf.SmoothStep(0,1,t/.055f);
            float strike=Mathf.SmoothStep(0,1,(t-.052f)/.078f)*Mathf.SmoothStep(0,1,left/.21f);
            var side=Life21Hand(rig,kind);
            var outside=rig.body.right*side.sign;
            float twist=(19*load*(1-strike)-32*strike)*side.sign*Mathf.SmoothStep(0,1,left/.13f);
            rig.spine.rotation=Quaternion.AngleAxis(twist,Vector3.up)*
                Quaternion.AngleAxis((kind==2?23:13)*strike,rig.body.right)*rig.spine.rotation;
            rig.head.rotation=Quaternion.AngleAxis(-twist*.7f,Vector3.up)*rig.head.rotation;
            Street13Arm(rig,kind,t/.34f);
            if(!Coop29OwnCrowd||strike<=0)return;
            var target=f.life21Target;
            // On recovery leave the hand at the contact point, not attached
            // to the retreating (or falling) receiver.
            if(left>=.21f){
                if(target==null||target.id!=f.life21TargetId||target.life21!=f.life21||
                   !Life21Rig(target,out var other))return;
                f.life21Motion.aim=Life21Aim(other,kind,target.scale);
                if(f.life21Wide)f.life21Motion.aim+=outside*.38f+Vector3.up*.09f;
            }
            var aim=f.life21Motion.aim;
            if(aim==default)return;
            Life21ArmPose under=default;under.Capture(side);
            var pole=outside*(kind==3?2:.7f)-Vector3.up;
            // Iterate for actual knuckle offset and non-uniform body scale.
            for(int i=0;i<3;i++){
                var tip=Life21Knuckle(side);
                var dir=aim-side.lower.position;
                side.wrist.rotation=Quaternion.FromToRotation(tip-side.wrist.position,dir)*side.wrist.rotation;
                var goal=side.wrist.position+aim-Life21Knuckle(side);
                ArmTo(side,goal,pole);
                if((Life21Knuckle(side)-aim).sqrMagnitude<.0001f)break;
            }
            under.Blend(side,strike);
        }
        static Vector3 Life21PalmGoal(CastRig other,float scale,int sign)=>
            Life21Aim(other,1,scale)+other.body.right*((.075f-sign*.125f)*scale);
        static void Life21Palm(BodySide arm,CastRig rig,Vector3 goal){
            var outwards=rig.body.right*arm.sign;
            for(int i=0;i<3;i++){
                var hand=arm.wrist;
                hand.rotation=Quaternion.FromToRotation(Life21Knuckle(arm)-hand.position,Vector3.up)*hand.rotation;
                ArmTo(arm,hand.position+goal-Life21Knuckle(arm),outwards-Vector3.up);
                if((Life21Knuckle(arm)-goal).sqrMagnitude<.0001f)break;
            }
        }
        static void Life21Fingers(BodySide side,float curl,float point){
            if(curl<=0&&point<=0)return;
            Vector3 across=(side.digits[4,0].position-side.digits[1,0].position).normalized*side.sign;
            for(int i=1;i<=4;i++){
                float weight=i==1?curl:Mathf.Max(curl,point);
                for(int j=0;j<3;j++){
                    var bone=side.digits[i,j];
                    bone.rotation=Quaternion.AngleAxis((j==1?65:42)*weight,across)*bone.rotation;
                }
            }
        }
        // Solve reach from the actual bone lengths so short arms never lock straight.
        static float Reach64(BodySide arm,float flex){
            float a=Vector3.Distance(arm.upper.position,arm.lower.position);
            float b=Vector3.Distance(arm.lower.position,arm.wrist.position);
            return Mathf.Sqrt(a*a+b*b+2*a*b*Mathf.Cos(flex*Mathf.Deg2Rad));
        }
        static void Palm64(BodySide arm,Vector3 fingers,Vector3 normal){
            var along=Life21Knuckle(arm)-arm.wrist.position;
            var across=arm.digits[1,0].position-arm.digits[4,0].position;
            var from=Quaternion.LookRotation(along,Vector3.Cross(along,across)*arm.sign);
            arm.wrist.rotation=Quaternion.LookRotation(fingers,normal)*Quaternion.Inverse(from)*arm.wrist.rotation;
        }
        static void Life21Gesture(CastRig rig,BodySide arm,Life21Pose pose,float size,float beat){
            bool right=arm.sign>0;
            var outwards=rig.body.right*arm.sign;var u=Vector3.up;var f=rig.body.forward;
            var pole=outwards-u-f*.35f;
            Vector3 offset;
            switch(pose){
                case Life21Pose.Look:case Life21Pose.Crouch:case Life21Pose.Winded:
                    ArmTo(arm,Vector3.Lerp(arm.thigh.position,arm.knee.position,.61f)+
                        (f*.105f+outwards*.035f)*size,pole);return;
                case Life21Pose.Guard:
                    offset=f*(right?.23f:.32f)+u*(right?.07f:.015f)-outwards*.08f;break;
                case Life21Pose.Shove:
                    offset=f*.53f-u*.09f-outwards*.04f;break;
                case Life21Pose.HandsUp:
                    offset=f*.13f+u*.31f+outwards*.16f;break;
                case Life21Pose.Calm:
                    offset=f*.39f-u*(.12f+.06f*beat)+outwards*.10f;break;
                case Life21Pose.Film:
                    offset=f*.35f+u*.09f-outwards*.13f;break;
                case Life21Pose.Point:
                    if(!right)return;
                    offset=f*.56f-u*(.08f+.04f*beat)-outwards*.08f;break;
                case Life21Pose.Palms:
                    offset=f*.36f-u*(.18f+.05f*beat)+outwards*.07f;break;
                case Life21Pose.Arms:
                    var direction=(f*.32f-u*(.17f+.035f*beat)+outwards*.25f).normalized;
                    ArmTo(arm,arm.upper.position+direction*Reach64(arm,70+beat*4),outwards-u*2-f);
                    Palm64(arm,f+outwards*.48f+u*.12f,u);
                    return;
                case Life21Pose.Hips:
                    ArmTo(arm,arm.thigh.position+(outwards*.11f+u*.09f+f*.06f)*size,outwards-f);return;
                default:return;
            }
            Street13Bend(arm.upper,arm.lower,offset*.45f+pole*.18f,.45f);
            ArmTo(arm,arm.upper.position+offset*size,pole);
            var along=Life21Knuckle(arm)-arm.wrist.position;
            if(pose==Life21Pose.Point||pose==Life21Pose.HandsUp||pose==Life21Pose.Shove||pose==Life21Pose.Film)
                arm.wrist.rotation=Quaternion.FromToRotation(along,pose==Life21Pose.Point?f:u)*arm.wrist.rotation;
            if(pose==Life21Pose.Palms)
                arm.wrist.rotation=Quaternion.AngleAxis(-arm.sign*95,arm.wrist.position-arm.lower.position)*arm.wrist.rotation;
        }

        // Inspect the tire from the curb, then trace the edge of the bumper.
        // Stay where A stopped us, even if the car is out of reach.
        void Life21Inspect(Folk f,CastRig rig){
            if(!Coop29OwnCrowd||life21Stage!=Life21Stage.Look||f.life21!=1)return;
            for(int i=0;i<2;i++){
                ref var d=ref life21Pair[i];
                if(!Life21Has(d.actor,out var driver)||driver!=f||!Life21Valid(d.car,d.uid))continue;
                float time=life21Time;
                float w=Mathf.SmoothStep(0,1,(time-.45f)*2)*Mathf.SmoothStep(0,1,(4.85f-time)*2);
                var car=d.car;
                var side=Life21Right(car.forward);
                if(Vector2.Dot(side,f.map-car.lane)<0)side=-side;
                var tire=car.lane+side*(BodyWidth(car)*.5f)+car.forward*(BodyLength(car)*(i==0?-.32f:.32f));
                float trace=Mathf.SmoothStep(0,1,(time-1.65f)/1.7f);
                var aim=data.World(Vector2.Lerp(tire,life21At,trace),.32f+.24f*trace);
                var arm=rig.right;
                var ray=(aim-arm.upper.position).normalized;
                Street13Bend(arm.upper,arm.lower,ray-Vector3.up*.35f,w);
                Street13Bend(arm.lower,arm.wrist,ray,w);
                rig.head.rotation=Quaternion.AngleAxis(8*w*(1-trace),rig.body.right)*rig.head.rotation;
                return;
            }
        }
        partial void Life21PoseBody(Folk f,CastRig rig,float dt){
            if(!Life21On||f.near<0||f.rag!=null||f.state==FolkState.Sitting)return;
            if(f.life21==0&&f.life21Motion.id==0)return;
            bool claimed=Coop29OwnCrowd&&f.life21!=0&&Life21Claimed(folkPoolUser[f.near],f.id);
            Life21Upper59(f,rig,dt,claimed);
        }
        void Life21Upper59(Folk f,CastRig rig,float dt,bool claimed){
            ref var m=ref f.life21Motion;
            int frame=Time.frameCount;
            var pose=claimed?Life21Pose.None:f.life21Pose;
            bool phone=!claimed&&f.act==Doing.Phone&&f.life21!=0;
            if(m.id!=f.id||m.rig!=rig||frame-m.frame>1){
                m=default;
                if(pose==Life21Pose.None&&(claimed||f.life21Swing<=0&&f.life21Hurt<=0))return;
                m.id=f.id;m.rig=rig;m.last.Capture(rig);m.mix=1;
            }
            m.frame=frame;
            if(m.pose!=pose||m.phone!=phone){
                m.fadeAction=Life21Action(m.pose)||m.fadeAction&&m.mix<1;
                m.pose=pose;m.phone=phone;m.from=m.last;m.mix=0;
            }
            m.mix=Mathf.Min(1,m.mix+dt*4);m.clock+=dt;
            if(f.life21!=0&&!claimed)f.life21PoseIn=m.mix;
            float swing=claimed?0:f.life21Swing,hurt=claimed?0:f.life21Hurt;
            if(pose==Life21Pose.None&&m.mix>=1&&swing<=0&&hurt<=0){
                m=default;return;
            }
            float beat=Mathf.Sin(4*m.clock+f.id);
            if(hurt>0)Life21Recoil(f,rig,hurt);
            if(phone&&pose!=Life21Pose.Film){
                var side=rig.right;
                ArmTo(side,rig.head.position+(rig.body.right*.12f+rig.body.forward*.055f-Vector3.up*.08f)*f.scale,
                    rig.body.right-Vector3.up*2);
            }else if(pose!=Life21Pose.None){
                float pitch=pose switch {
                    Life21Pose.Look=>20, Life21Pose.Crouch=>34, Life21Pose.Winded=>24+beat*5,
                    Life21Pose.Shove=>23, Life21Pose.Guard=>9+beat*2, Life21Pose.Point=>10,
                    Life21Pose.HandsUp=>-8, Life21Pose.Listen=>-3, _=>3+beat*2
                };
                float lean=Mathf.Sin(m.clock*1.85f+f.id)*4;
                rig.spine.rotation=Quaternion.AngleAxis(pitch,rig.body.right)*
                    Quaternion.AngleAxis(lean,rig.body.forward)*rig.spine.rotation;
                float shake=pose==Life21Pose.Shake?Mathf.Sin(m.clock*14)*19:0;
                rig.head.rotation=Quaternion.AngleAxis(shake,Vector3.up)*
                    Quaternion.AngleAxis(pose==Life21Pose.Look?12:-pitch*.6f,rig.body.right)*rig.head.rotation;
                Life21Gesture(rig,rig.left,pose,f.scale,beat);
                if(!Has(f,StreetKit.Item.Umbrella))Life21Gesture(rig,rig.right,pose,f.scale,beat);
                if(pose==Life21Pose.Shove&&Coop29OwnCrowd){
                    var target=f.life21Target;
                    if(target!=null&&target.id==f.life21TargetId&&target.life21==f.life21&&Life21Rig(target,out var other)){
                        Life21Palm(rig.left,rig,Life21PalmGoal(other,target.scale,-1));
                        Life21Palm(rig.right,rig,Life21PalmGoal(other,target.scale,1));
                    }
                }
                if(pose==Life21Pose.Look)Life21Inspect(f,rig);
            }
            if(m.mix<1)m.from.Blend(rig,Mathf.SmoothStep(0,1,m.mix));
            m.curl=Mathf.MoveTowards(m.curl,pose==Life21Pose.Guard?1:0,dt*5);
            m.point=Mathf.MoveTowards(m.point,pose==Life21Pose.Point?1:0,dt*5);
            Life21Fingers(rig.left,m.curl,0);Life21Fingers(rig.right,m.curl,m.point);
            if(swing>0){
                var guard=default(Life21Upper);guard.Capture(rig);
                Life21Punch(f,rig,swing);
                guard.Blend(rig,Mathf.SmoothStep(0,1,Mathf.Min(.34f-swing,swing)/.055f));
            }
            m.last.Capture(rig);
        }
    }
}
