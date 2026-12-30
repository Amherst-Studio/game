using UnityEngine;
using V3=System.Numerics.Vector3;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Weight134Shoe Weight134Left,Weight134Right;
        float Weight134Pelvis,Weight134Rise;
        Weight134Stance Weight134Post;
        bool Weight134Posed;
        static V3 Weight134Map3(Vector3 p)=>new V3(p.x,p.y,-p.z);
        static Vector3 Weight134Unity(V3 p)=>new Vector3(p.X,p.Y,-p.Z);

        void Weight134Release(){
            Weight134Left=Weight134Right=default;
            Weight134Posed=false;
            Weight134Rise=0;
            Weight134Post=default;
        }

        float Weight134Site(ref Vector3 p,float yaw){
            var forward=new Vector3(Mathf.Sin(yaw),0,Mathf.Cos(yaw));
            if(town.Weight134Tread(ref p,forward))return 0;
            var at=new Vector2(p.x,-p.z);
            float heel=Move10Top(at,m10Y,m10Y+M10Step,.018f);
            float toe=Move10Top(at+new Vector2(forward.x,-forward.z)*.16f,m10Y,m10Y+M10Step,.018f);
            if(Mathf.Abs(heel-m10Y)>.48f)heel=m10Y;
            if(Mathf.Abs(toe-m10Y)>.48f)toe=heel;
            // A toe on a curb clears its edge. A toe on a ramp follows the slope.
            if(Mathf.Abs(toe-heel)>.067f){p.y=Mathf.Max(heel,toe);return 0;}
            p.y=heel;
            return -Mathf.Atan2(toe-heel,.16f)*Mathf.Rad2Deg;
        }

        void Weight134FootTarget(BodySide side,ref Folk9Foot foot,float dt,
            out Vector3 goal,out Quaternion rotation,out float rise){
            ref var b=ref Weight134Motion;
            int sign=side.sign;
            ref var shoe=ref (sign<0?ref Weight134Left:ref Weight134Right);
            float sole=activePerson.person.hero?.01479f*Stature27.HeroImport:.003f;
            float height=side.heelHeight+sole;
            Vector3 origin=walker.position;
            var root=Weight134Map3(origin);
            bool fresh=!shoe.Ready;
            if(fresh){
                var initial=origin+(walker.right*(b.Height*.056f)+walker.forward*.035f)*sign;
                float yaw=b.Yaw+sign*.09f;
                float pitch=Weight134Site(ref initial,yaw);
                shoe.Reset(Weight134Map3(initial),yaw,pitch,root);
            }
            var heel=fresh?shoe.Point:Weight134Map3(foot.Step131Ankle-Vector3.up*height);
            if(shoe.Advance(b,sign,root,heel,dt)){
                var at=Weight134Unity(shoe.Predict(b,sign,root,out float yaw));
                float pitch=Weight134Site(ref at,yaw);
                shoe.Aim(b,Weight134Map3(at),yaw,pitch);
            }
            shoe.Sample(b);
            goal=Weight134Unity(shoe.Point)+Vector3.up*height;
            rotation=Quaternion.Euler(shoe.Pitch,shoe.Yaw*Mathf.Rad2Deg,0)*side.restFoot;
            if(shoe.Arc>0){
                // Preserve the clip's heel recovery only between release and landing.
                float blend=shoe.Arc*Move10Ease(.5f,3,b.Speed)*.32f;
                goal+=Vector3.ClampMagnitude(side.ankle.position-goal,.19f)*blend;
                rotation=Quaternion.Slerp(rotation,side.ankle.rotation,blend);
            }
            rotation=foot.Foot124Turn(rotation,dt);
            var line=rotation*Quaternion.Inverse(side.ankle.rotation)*(side.toe.position-side.ankle.position);
            if(shoe.Toe&&!shoe.Slipping)goal=foot.Weight134Toe-line;
            else if(shoe.Planted){
                float incline=-Mathf.Sin(shoe.Pitch*Mathf.Deg2Rad)*.16f;
                goal.y+=Mathf.Max(0,side.toeHeight-side.heelHeight+incline-line.y-.002f);
            }
            rise=shoe.Planted?shoe.Site.Y-origin.y:0;
            foot.Weight134Contact(shoe,goal.y);
            side.planted=foot.Planted;
        }

        // Height of the pelvis when the ankle is still reachable at a given knee flexion.
        float Weight134Ceiling(BodySide leg,Vector3 ankle,float pelvis){
            var hip=leg.thigh.position;
            var knee=leg.knee.position;
            float a=(knee-hip).magnitude,b=(leg.ankle.position-knee).magnitude;
            var horizontal=hip-ankle;
            horizontal.y=0;
            return pelvis-hip.y+ankle.y+Weight134Post.Height(a,b,horizontal.sqrMagnitude);
        }

        static Vector3 Weight134Shoulders(CastRig rig)=>(rig.left.upper.position+rig.right.upper.position)*.5f;
        static float Weight134Angle(Vector3 line,Vector3 forward)=>Mathf.Atan2(Vector3.Dot(line,forward),line.y)*Mathf.Rad2Deg;

        static void Weight134Arm(BodySide arm,Transform root,float hang,float spread){
            if(hang>0){
                // Remove the forward bias in the relaxed pose, keeping the alternating arm swing.
                var down=arm.upper.position-arm.wrist.position;
                float swing=Weight134Angle(down,root.forward);
                float center=Mathf.Clamp(swing,-10,10);
                arm.upper.rotation=Quaternion.AngleAxis(-center*hang,root.right)*arm.upper.rotation;
            }
            if(spread>0)arm.upper.rotation=Quaternion.AngleAxis(arm.sign*spread,root.forward)*arm.upper.rotation;
        }

        void Weight134Pose(CastRig rig,Transform root,ref Move132Load load,
            in FootTarget left,in FootTarget right,float dt){
            ref var b=ref Weight134Motion;
            bool entry=anim128Player.Step131StanceWeight==1;
            ref var post=ref Weight134Post;
            post.Follow(b,load.grade,load.breath,folk9Clock,entry?0:dt);
            float walk=post.Walk,jog=post.Jog;
            load.lean=b.Lean;
            load.pin=b.Active&&b.Planted?b.Support:0;
            var f=root.forward;
            var r=root.right;
            var hip=rig.pelvis.position;
            var shoulder=Weight134Shoulders(rig);
            var line=shoulder-hip;
            float ratio=Mathf.Clamp(line.y/Mathf.Max(.15f,shoulder.y-rig.spine.position.y),1,2.5f);
            float pitch=(post.Pitch-Weight134Angle(line,f))*ratio;
            float bank=(post.Roll-Weight134Angle(line,r))*.87f*ratio;
            // The clip already leans. Rotate only through the missing angle.
            var chest=Quaternion.AngleAxis(-bank,f)*Quaternion.AngleAxis(pitch,r);
            rig.spine.rotation=chest*rig.spine.rotation;
            rig.head.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(chest),.78f)*rig.head.rotation;
            // Keep the ear over the shoulder as the chest straightens.
            if(jog<1&&rig.named.TryGetValue("Bip01 Neck",out var neck)){
                Vector3 span=rig.head.position-Weight134Shoulders(rig);
                float ahead=Vector3.Dot(span,f)-.039f-.016f*walk;
                float extension=Mathf.Clamp(ahead*360,-8,15)*(1-jog);
                var nod=Quaternion.AngleAxis(-extension,r);
                var gaze=rig.head.rotation;
                neck.rotation=nod*neck.rotation;
                rig.head.rotation=gaze;
            }
            if(!Anim125Directed&&!inspecting&&hold14<=0&&guns27AimW<=0){
                float hang=(1-jog)*(.88f-.53f*walk);
                Weight134Arm(rig.left,root,hang,b.Spread*41);
                Weight134Arm(rig.right,root,hang,b.Spread*41);
            }
            load.Weight134TuckBoth(rig,root);
            var local=Vector3.ProjectOnPlane(hip-root.position,Vector3.up);
            // The loaded hip goes over the supporting knee before the other foot leaves.
            hip-=local*(.84f-.34f*jog);
            hip+=r*(b.Shift+.002f*Mathf.Sin(folk9Clock*1.3f)*(1-walk))-f*(post.Seat*.07f);
            rig.pelvis.position=hip;
            float l=Weight134Ceiling(rig.left,left.goal,hip.y);
            float h=Weight134Ceiling(rig.right,right.goal,hip.y);
            float level=post.Level(l,h,Weight134Left.Planted,Weight134Right.Planted,hip.y,out float ceiling);
            bool liftLeft=b.Support>0;
            ref var swing=ref (liftLeft?ref Weight134Left:ref Weight134Right);
            if(b.Active&&!swing.Planted&&b.Remaining<.27f){
                var foot=liftLeft?rig.left:rig.right;
                float sole=rig.person.hero?.01479f*Stature27.HeroImport:.003f;
                var at=Weight134Unity(Weight134Stance.Landing(b,swing,foot.heelHeight+sole));
                post.Lower(b.Remaining,Weight134Ceiling(foot,at,hip.y),ref level,ref ceiling);
            }
            if(!Weight134Posed||dt<=0)Weight134Pelvis=level;
            else Weight134Pelvis=Mathf.SmoothDamp(Weight134Pelvis,level,ref Weight134Rise,.055f,2.8f,dt);
            // A foot on the ground takes precedence over the spring at full extension.
            if(Weight134Pelvis>ceiling){
                Weight134Pelvis=ceiling;
                Weight134Rise=Mathf.Min(0,Weight134Rise);
            }
            hip.y=Weight134Pelvis;
            hip=anim128Player.Move132Hip(hip);
            // The entry preserves the old vertical reach, but weight already shifts toward the loaded leg.
            if(entry&&b.Starting)hip+=r*(b.Support*.00044f);
            rig.pelvis.position=hip;
            folk9Gait.contact=(byte)((Weight134Left.Planted?1:0)|(Weight134Right.Planted?2:0));
            Weight134Hands(rig,root);
            Weight134Posed=true;
        }
    }
}
