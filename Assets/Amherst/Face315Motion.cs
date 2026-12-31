using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Restore before sampling the next clip. Some idle rigs skip several samples.
        struct Face315Leg
        {
            Quaternion thigh,knee,ankle;
            internal void Save(BodySide side){
                thigh=side.thigh.localRotation;knee=side.knee.localRotation;ankle=side.ankle.localRotation;
            }
            internal void Restore(BodySide side){
                side.thigh.localRotation=thigh;side.knee.localRotation=knee;side.ankle.localRotation=ankle;
            }
        }
        struct Face315Pose
        {
            bool applied,stepped;
            Quaternion head,spine,hip;
            Vector3 pelvis;
            Face315Leg left,right;
            internal void Save(CastRig rig,bool feet){
                applied=true;stepped=feet;
                head=rig.head.localRotation;spine=rig.spine.localRotation;
                if(!feet)return;
                hip=rig.pelvis.localRotation;pelvis=rig.pelvis.localPosition;
                left.Save(rig.left);right.Save(rig.right);
            }
            internal void Restore(CastRig rig){
                if(!applied)return;
                applied=false;
                rig.person.face127.Face315Eyes=0;
                rig.head.localRotation=head;rig.spine.localRotation=spine;
                if(!stepped)return;
                rig.pelvis.SetLocalPositionAndRotation(pelvis,hip);
                left.Restore(rig.left);right.Restore(rig.right);
            }
        }

        struct Face315Motion
        {
            internal bool ready,planted;
            internal float look,rate,aim,chest,pitch,eyes,age,settle,lastYaw,tracking;
            internal float left,right,from,to,step;
            internal int swing;
            internal Vector3 center;
            internal Bat132Foot l,r;
            internal Quaternion lRest,rRest;
            internal float Feet=>(left+right)*.5f;
        }
        static float Face315Yaw(Vector3 direction)=>Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
        static Quaternion Face315Spin(float degrees)=>Quaternion.AngleAxis(degrees,Vector3.up);

        static Bat132Foot Face315Pin(BodySide leg,Vector3 center){
            var ankle=leg.ankle;
            return new Bat132Foot{start=ankle.position-center,ready=ankle.position,goal=ankle.position,
                rotation=ankle.rotation,plant=ankle.rotation,toe=leg.toe.position-ankle.position};
        }

        // A trailing foot catches the lead before the next stride. Only the raised shoe moves.
        static void Face315Step(CastRig rig,ref Face315Motion s,float want,bool release,float dt){
            if(s.swing==0){
                float delta=Mathf.DeltaAngle(s.Feet,want);
                bool together=Mathf.Abs(s.left-s.right)<.01f;
                if(together&&Mathf.Abs(delta)<(release?.1f:48))return;
                if(!s.planted){
                    s.center=rig.body.position;
                    s.l=Face315Pin(rig.left,s.center);s.r=Face315Pin(rig.right,s.center);
                    s.lRest=s.l.rotation;s.rRest=s.r.rotation;s.planted=true;
                }
                if(together)s.swing=(int)Mathf.Sign(delta);
                else s.swing=Mathf.Abs(Mathf.DeltaAngle(s.left,want))>Mathf.Abs(Mathf.DeltaAngle(s.right,want))?-1:1;
                s.from=s.swing<0?s.left:s.right;
                float other=s.swing<0?s.right:s.left;
                float gap=Mathf.DeltaAngle(other,want);
                float advance=Mathf.Abs(gap)<(release?.1f:45)?0:Mathf.Clamp(gap,-46,46);
                // Avoid crossing the legs on a reversal.
                if(advance*s.swing<0)advance=0;
                s.to=other+advance;
                s.step=0;
            }
            s.step=Mathf.Min(1,s.step+dt/.185f);
            float angle=Mathf.SmoothStep(s.from,s.to,s.step);
            if(s.swing<0)s.left=angle;else s.right=angle;
        }

        static void Face315Shoe(BodySide leg,ref Bat132Foot pin,Vector3 center,Quaternion rest,
            float angle,float lift,out Vector3 goal,out Quaternion turn){
            var rotation=Face315Spin(angle);
            pin.goal=center+rotation*pin.start;
            pin.plant=rotation*rest;
            Bat132Shoe(leg,pin,1,lift,0,1,Vector3.right,out goal,out turn);
        }

        static void Face315Plant(BodySide leg,Vector3 goal,Quaternion turn,Vector3 pole){
            Reach(leg.thigh,leg.knee,leg.ankle,goal,pole);
            leg.ankle.rotation=turn;
        }

        static void Face315Feet(CastRig rig,ref Face315Motion s){
            float lift=.059f*Mathf.Sin(Mathf.PI*s.step)*rig.WorldSize;
            Face315Shoe(rig.left,ref s.l,s.center,s.lRest,s.left,s.swing<0?lift:0,out var la,out var lt);
            Face315Shoe(rig.right,ref s.r,s.center,s.rRest,s.right,s.swing>0?lift:0,out var ra,out var rt);
            if(s.settle>0){
                float w=Mathf.SmoothStep(0,1,s.settle);
                la=Vector3.Lerp(la,rig.left.ankle.position,w);lt=Quaternion.Slerp(lt,rig.left.ankle.rotation,w);
                ra=Vector3.Lerp(ra,rig.right.ankle.position,w);rt=Quaternion.Slerp(rt,rig.right.ankle.rotation,w);
            }
            var hip=rig.pelvis;
            hip.rotation=Face315Spin(s.Feet)*hip.rotation;
            hip.position-=Vector3.up*Mathf.Max(Folk9Drop(rig.left,la,.26f),Folk9Drop(rig.right,ra,.26f));
            var forward=rig.body.forward;
            Face315Plant(rig.left,la,lt,Face315Spin((s.Feet+s.left)*.5f-6)*forward);
            Face315Plant(rig.right,ra,rt,Face315Spin((s.Feet+s.right)*.5f+6)*forward);
            if(s.step>=1)s.swing=0;
        }

        static bool Face315Move(CastRig rig,ref Face315Motion s,ref Face315Pose pose,Vector3 target,
            Face315Reason job,bool attend,float aside,float dt){
            if(job!=Face315Reason.Address&&job!=Face315Reason.Seated)return false;
            var root=rig.body;
            var forward=rig.person.face127.Forward;
            float basis=Face315Yaw(root.forward),native=Face315Yaw(forward);
            Vector3 to=target-root.position;
            float yaw=Face315Yaw(to);
            if(!s.ready){
                s.ready=true;s.look=native;s.lastYaw=s.aim=yaw;
            }
            s.age+=dt;
            if(!attend)s.aim=native;
            else{
                if(Mathf.Abs(Mathf.DeltaAngle(s.aim,yaw))>12)s.tracking=.18f;
                if(s.tracking>0){
                    s.aim=yaw;
                    s.tracking=Mathf.Abs(Mathf.DeltaAngle(s.lastYaw,yaw))>.2f?.18f:s.tracking-dt;
                }
                s.lastYaw=yaw;
            }
            bool seated=job==Face315Reason.Seated;
            bool walking=rig.steps48.moving48||s.planted&&(root.position-s.center).sqrMagnitude>.01f;
            float want=Mathf.DeltaAngle(basis,s.aim);
            // Keep the same shoulder while the listener passes directly behind a chair.
            if(seated&&Mathf.Abs(want)>155&&Mathf.Abs(s.chest)>10)want=Mathf.Sign(s.chest)*Mathf.Abs(want);
            if(seated||walking){
                s.planted=false;s.swing=0;s.left=s.right=0;
            }else if(s.age>.085f)Face315Step(rig,ref s,attend?want:0,!attend,dt);
            bool home=s.swing==0&&Mathf.Abs(Mathf.DeltaAngle(s.Feet,0))<.1f;
            if(!attend&&home)s.settle=Mathf.Min(1,s.settle+dt*4);
            else s.settle=0;
            pose.Save(rig,s.planted);
            if(s.planted)Face315Feet(rig,ref s);

            float chestLimit=seated?23:32;
            float residual=Mathf.DeltaAngle(s.Feet,attend?want:0);
            float desired=attend||!home?Mathf.Clamp(residual/3,-chestLimit,chestLimit):0;
            s.chest=Mathf.Lerp(s.chest,desired,1-Mathf.Exp(-12*dt*Mathf.Clamp01((s.age-.045f)*9)));
            rig.spine.rotation=Face315Spin(s.chest)*rig.spine.rotation;
            float chest=basis+s.Feet+s.chest;
            float error=seated&&attend?want-s.chest+aside:Mathf.DeltaAngle(chest,s.aim+aside);
            float goal=chest+Mathf.Clamp(error,-65,65);
            if(!attend&&home)goal=native;
            // Limit the final world turn, including the contribution from the stepping hips.
            float delta=Mathf.DeltaAngle(s.look,goal);
            s.rate=Mathf.MoveTowards(s.rate,Mathf.Clamp(delta*13,-310,310),dt*4100);
            s.look+=Mathf.Clamp(s.rate*dt,Mathf.Min(0,delta),Mathf.Max(0,delta));
            float neck=Mathf.DeltaAngle(chest,s.look);
            if(attend)s.look+=Mathf.Clamp(neck,-65,65)-neck;
            float eyes=attend?Mathf.Clamp(Mathf.DeltaAngle(s.look,goal)/4,-2.3f,2.3f):0;
            s.eyes=Mathf.MoveTowards(s.eyes,eyes,dt*32);
            rig.person.face127.Face315Eyes=s.eyes;
            var line=target-rig.head.position;
            float pitch=attend?Mathf.Clamp(-Mathf.Atan2(line.y,new Vector2(line.x,line.z).magnitude)*Mathf.Rad2Deg,-12,14):0;
            s.pitch=Mathf.Lerp(s.pitch,pitch,1-Mathf.Exp(-11*dt));
            float correction=Mathf.DeltaAngle(Face315Yaw(rig.person.face127.Forward),s.look);
            rig.head.rotation=Face315Spin(correction)*rig.head.rotation;
            rig.head.rotation=Quaternion.AngleAxis(s.pitch,rig.head.rotation*rig.face61*Vector3.right)*rig.head.rotation;
            if(attend||s.settle<1||Mathf.Abs(Mathf.DeltaAngle(native,s.look))>.4f||Mathf.Abs(s.chest)>.5f)return true;
            pose.Restore(rig);
            return false;
        }
    }
}
