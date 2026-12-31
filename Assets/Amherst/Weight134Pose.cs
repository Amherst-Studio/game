using UnityEngine;
using V3=System.Numerics.Vector3;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Each visible friend owns a pair of world contacts and a separate spring.
        sealed class Weight134View {
            internal Weight134Body body;
            internal Weight134Shoe left,right;
            internal Weight134Stance post;
            internal float pelvis,rise,clock,low,wind,edge,brace,rail,room,otherRoom;
            internal Vector2 normal,wall,other;
            internal bool posed,free;
            internal void Release(){
                left=right=default;
                posed=false;
                rise=0;
                post=default;
            }
        }
        readonly Weight134View Weight134Self=new();
        ref Weight134Body Weight134Motion=>ref Weight134Self.body;
        ref Weight134Shoe Weight134Left=>ref Weight134Self.left;
        ref Weight134Shoe Weight134Right=>ref Weight134Self.right;
        static V3 Weight134Map3(Vector3 p)=>new V3(p.x,p.y,-p.z);
        static Vector3 Weight134Unity(V3 p)=>new Vector3(p.X,p.Y,-p.Z);

        void Weight134Release()=>Weight134Self.Release();

        Weight134View Weight134Scene(CastRig rig,bool guest){
            if(guest)return rig.steps48.Weight134Copy;
            if(!Weight134OnFoot)return null;
            var v=Weight134Self;
            v.clock=folk9Clock;
            v.edge=Weight134Edge;
            v.low=Weight134Lower;
            v.wind=Weight134Load;
            v.free=!Anim125Directed&&!inspecting&&hold14<=0&&guns27AimW<=0;
            v.room=Weight134Room;v.otherRoom=Weight134OtherRoom;
            v.normal=Weight134Normal;v.other=Weight134Other;v.wall=Weight134Plane;
            v.brace=arms29Held==0?Weight134Brace:0;v.rail=Weight134Rail>0?Weight134RailY-walker.position.y:0;
            return v;
        }

        float Weight134Site(ref Vector3 p,float yaw,float floorY,bool remote){
            var forward=new Vector3(Mathf.Sin(yaw),0,Mathf.Cos(yaw));
            if(town.Weight134Tread(ref p,forward))return 0;
            var at=new Vector2(p.x,-p.z);
            var front=at+new Vector2(forward.x,-forward.z)*.16f;
            float heel=remote?Weight134PeerGround(at,floorY):Move10Top(at,floorY,floorY+M10Step,.018f);
            float toe=remote?Weight134PeerGround(front,floorY):Move10Top(front,floorY,floorY+M10Step,.018f);
            if(Mathf.Abs(heel-floorY)>.48f)heel=floorY;
            if(Mathf.Abs(toe-floorY)>.48f)toe=heel;
            // A toe on a curb clears its edge. A toe on a ramp follows the slope.
            if(Mathf.Abs(toe-heel)>.067f){p.y=Mathf.Max(heel,toe);return 0;}
            p.y=heel;
            return -Mathf.Atan2(toe-heel,.16f)*Mathf.Rad2Deg;
        }

        void Weight134FootTarget(Weight134View view,CastRig rig,Transform mount,BodySide side,ref Folk9Foot foot,float dt,
            out Vector3 goal,out Quaternion rotation,out float rise){
            ref var b=ref view.body;
            int sign=side.sign;
            ref var shoe=ref (sign<0?ref view.left:ref view.right);
            bool remote=view!=Weight134Self;
            float floorY=remote?mount.position.y-.009f:m10Y;
            float sole=rig.person.hero?.01479f*Stature27.HeroImport:.003f;
            float height=side.heelHeight+sole;
            Vector3 origin=mount.position;
            var root=Weight134Map3(origin);
            bool fresh=!shoe.Ready;
            if(fresh){
                var initial=origin+(mount.right*(b.Height*.056f)+mount.forward*.035f)*sign;
                float yaw=b.Yaw+sign*.09f;
                float pitch=Weight134Site(ref initial,yaw,floorY,remote);
                shoe.Reset(Weight134Map3(initial),yaw,pitch,root);
            }
            var heel=fresh?shoe.Point:Weight134Map3(foot.Step131Ankle-Vector3.up*height);
            if(shoe.Advance(b,sign,root,heel,dt,remote)){
                var at=Weight134Unity(shoe.Predict(b,sign,root,out float yaw));
                if(!float.IsPositiveInfinity(view.room)){
                    var local=Weight134Map(Move10Map(at-origin));
                    var safe=Weight134Body.Clip(local,Weight134Map(view.normal),view.room+.16f,
                        Weight134Map(view.other),view.otherRoom+.16f);
                    at.x=origin.x+safe.X;at.z=origin.z-safe.Y;
                }
                float pitch=Weight134Site(ref at,yaw,floorY,remote);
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
            // Ease the unloaded heel into the last plant as the hips finish turning.
            float rate=shoe.Planted?690:Mathf.Lerp(444,690,Move10Ease(.45f,1.65f,b.Speed));
            rotation=foot.Foot124Turn(rotation,dt,rate);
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
        static float Weight134Ceiling(in Weight134Stance post,BodySide leg,Vector3 ankle,float pelvis){
            var hip=leg.thigh.position;
            var knee=leg.knee.position;
            float a=(knee-hip).magnitude,b=(leg.ankle.position-knee).magnitude;
            var horizontal=hip-ankle;
            horizontal.y=0;
            return pelvis-hip.y+ankle.y+post.Height(a,b,horizontal.sqrMagnitude);
        }

        static Vector3 Weight134Shoulders(CastRig rig)=>(rig.left.upper.position+rig.right.upper.position)*.5f;
        static float Weight134Angle(Vector3 line,Vector3 forward)=>Mathf.Atan2(Vector3.Dot(line,forward),line.y)*Mathf.Rad2Deg;

        static void Weight134Arm(BodySide arm,Transform root,in Weight134Stance post,float spread,float shoulder){
            float hang=(1-post.Jog)*(.88f-.53f*post.Walk);
            if(hang>0||post.ArmWeight>0||post.Guard>.001f){
                var down=arm.upper.position-arm.wrist.position;
                float swing=Weight134Angle(down,root.forward);
                float rest=-Mathf.Clamp(swing,-14,14)*hang;
                // Counter the clip's shoulder rotation so the hand crosses the hip on the first step.
                float twist=Mathf.Atan2(shoulder,Mathf.Max(.26f,down.y))*Mathf.Rad2Deg;
                float correction=Mathf.Lerp(rest,arm.sign*(post.Arm+twist)-swing,post.ArmWeight*.86f);
                correction=Mathf.Lerp(correction,-62-swing,post.Guard);
                arm.upper.rotation=Quaternion.AngleAxis(correction,root.right)*arm.upper.rotation;
            }
            if(spread>0)arm.upper.rotation=Quaternion.AngleAxis(arm.sign*spread,root.forward)*arm.upper.rotation;
        }

        void Weight134Pose(Weight134View view,CastRig rig,Transform root,Anim128Motion motion,ref Move132Load load,
            in FootTarget left,in FootTarget right,float dt){
            ref var b=ref view.body;
            bool entry=motion.Step131StanceWeight==1;
            ref var post=ref view.post;
            load.breath=b.Effort.Breath;
            post.Follow(b,load.grade,load.breath,view.clock,entry?0:dt);
            post.Dip+=view.low*.286f+view.wind*.062f;
            float walk=post.Walk,jog=post.Jog;
            load.lean=b.Lean;
            load.pin=b.Active&&b.Planted?b.Support:0;
            var f=root.forward;
            var r=root.right;
            var hip=rig.pelvis.position;
            var shoulder=Weight134Shoulders(rig);
            var line=shoulder-hip;
            float ratio=Mathf.Clamp(line.y/Mathf.Max(.15f,shoulder.y-rig.spine.position.y),1,2.5f);
            float targetPitch=post.Pitch-view.edge*9+view.low*19+view.wind*11;
            float pitch=(targetPitch-Weight134Angle(line,f))*ratio;
            float bank=(post.Roll-Weight134Angle(line,r))*.87f*ratio;
            // The clip already leans. Rotate only through the missing angle.
            var chest=Quaternion.AngleAxis(-bank,f)*Quaternion.AngleAxis(pitch,r);
            rig.spine.rotation=chest*rig.spine.rotation;
            // A crouched clip shortens the projected spine. Correct the residual after straightening.
            float residual=targetPitch-Weight134Angle(Weight134Shoulders(rig)-hip,f);
            var adjust=Quaternion.AngleAxis(residual*ratio,r);
            rig.spine.rotation=adjust*rig.spine.rotation;
            rig.head.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(adjust*chest),.78f)*rig.head.rotation;
            var neck=rig.head.parent;
            if(rig.named.TryGetValue("neck_01",out var baseNeck)||rig.named.TryGetValue("Bip01 Neck",out baseNeck))neck=baseNeck;
            if(neck&&neck!=rig.spine){
                var head=rig.head.position;
                float ahead=Vector3.Dot(head-Weight134Shoulders(rig),f);
                float wanted=.014f+.006f*walk+.041f*jog+.0018f*Mathf.Max(0,post.Pitch);
                float extension=Mathf.Clamp((ahead-wanted)/Mathf.Max(.06f,head.y-neck.position.y)*Mathf.Rad2Deg,-8,26);
                var gaze=rig.head.rotation;
                neck.rotation=Quaternion.AngleAxis(-extension,r)*neck.rotation;
                rig.head.rotation=gaze;
            }
            if(view.free){
                float twist=Vector3.Dot(rig.right.upper.position-rig.left.upper.position,f)*(.5f*(1-jog)*(1-b.Launch));
                float spread=Mathf.Max(b.Spread,view.edge)*41;
                Weight134Arm(rig.left,root,post,spread,twist);
                Weight134Arm(rig.right,root,post,spread,twist);
            }
            load.Weight134TuckBoth(rig,root);
            var local=Vector3.ProjectOnPlane(hip-root.position,Vector3.up);
            // The loaded hip goes over the supporting knee before the other foot leaves.
            hip-=local*(.84f-.34f*jog);
            hip+=r*(post.Shift+.002f*Mathf.Sin(view.clock*1.3f)*(1-walk))+f*(post.Push-post.Seat*.07f-view.edge*.038f-view.low*.083f-view.wind*.024f);
            rig.pelvis.position=hip;
            float l=Weight134Ceiling(post,rig.left,left.goal,hip.y);
            float h=Weight134Ceiling(post,rig.right,right.goal,hip.y);
            if(post.Still>.01f&&view.left.Planted&&view.right.Planted){
                // A small tilt lets the free knee relax on uneven ground while the loaded leg straightens.
                float span=Mathf.Max(.12f,Vector3.Dot(rig.right.thigh.position-rig.left.thigh.position,r));
                float slope=Mathf.Clamp(((h-l)-b.Support*.004f)/span,-.142f,.142f);
                var counter=rig.spine.rotation;
                rig.pelvis.rotation=Quaternion.AngleAxis(slope*post.Still*Mathf.Rad2Deg,f)*rig.pelvis.rotation;
                rig.spine.rotation=counter;
                l=Weight134Ceiling(post,rig.left,left.goal,hip.y);
                h=Weight134Ceiling(post,rig.right,right.goal,hip.y);
            }
            float level=post.Level(l,h,view.left.Planted,view.right.Planted,hip.y,out float ceiling);
            bool liftLeft=b.Support>0;
            ref var swing=ref (liftLeft?ref view.left:ref view.right);
            if(b.Active&&!swing.Planted&&b.Remaining<.27f){
                var foot=liftLeft?rig.left:rig.right;
                float sole=rig.person.hero?.01479f*Stature27.HeroImport:.003f;
                var at=Weight134Unity(Weight134Stance.Landing(b,swing,foot.heelHeight+sole));
                post.Lower(b.Remaining,Weight134Ceiling(post,foot,at,hip.y),ref level,ref ceiling);
            }
            // A smoothed remote root can lag the new stride. Don't lower the pelvis to chase a stale swing.
            if(view!=Weight134Self&&b.Reversing&&b.Speed>3.65f&&view.low<.05f){
                float min=root.position.y+b.Height*Weight134Stance.CutHeight;
                level=Mathf.Max(min,level);
                ceiling=Mathf.Max(min,ceiling);
            }
            if(!view.posed||dt<=0)view.pelvis=level;
            else view.pelvis=Mathf.SmoothDamp(view.pelvis,level,ref view.rise,.055f,2.8f,dt);
            // A foot on the ground takes precedence over the spring at full extension.
            if(view.pelvis>ceiling){
                view.pelvis=ceiling;
                view.rise=Mathf.Min(0,view.rise);
            }
            hip.y=view.pelvis;
            hip=motion.Move132Hip(hip);
            // The entry preserves the old vertical reach, but weight already shifts toward the loaded leg.
            if(entry&&b.Starting)hip+=r*(b.Support*.00044f);
            rig.pelvis.position=hip;
            byte contact=(byte)((view.left.Planted?1:0)|(view.right.Planted?2:0));
            if(view==Weight134Self){
                folk9Gait.contact=contact;
                if(view.free)Weight134Forearm(rig,root);
                if(hit132Mine==null)Weight134Protect(rig,root);
            }else rig.steps48.gait.contact=contact;
            Weight134Hands(rig,root,view);
            view.posed=true;
        }
    }
}
