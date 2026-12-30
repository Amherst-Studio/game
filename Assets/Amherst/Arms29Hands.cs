using UnityEngine;

// How what is in the hand looks and is held, and its line on the screen.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Model space, in meters from the grip. Positive Z runs out the barrel.
        static readonly Vector3[] muzzle70={default,default,default,default,default,default,default,
            new(0,.053f,.133f),new(0,.055f,.235f),new(0,.033f,.852f),new(0,.073f,.839f),new(0,.092f,.447f),new(0,.067f,.534f),new(0,.085f,.643f)};
        static readonly Vector3[] chamber70={default,default,default,default,default,default,default,
            new(0,.053f,.025f),new(0,.055f,.068f),new(0,.033f,.142f),new(0,.073f,.120f),new(0,.092f,.120f),new(0,.067f,.103f),new(0,.085f,.120f)};
        int poseRow70;

        readonly Street20Props arms29Props=new();
        Texture2D arms29Scope;
        float arms29Aimed,arms29Run;
        Matrix4x4 arms29Pose=Matrix4x4.identity;

        void Arms29Put(Street20Props into,int row,Matrix4x4 at,float work,bool far){
            // Only world pickups can change level. In-hand pieces keep their articulation.
            Vector3 origin=at.GetColumn(3);
            float d2=lens?(origin-lens.transform.position).sqrMagnitude:0;
            int level=into==arms29Props||work>0?0:far||d2>144?2:d2>16?1:0;
            Wheels32Put(into,row,at,work,level,into==arms29Props?arms29Kick:0);
        }

        // ------------------------------------------------------------ holding it
        static Vector3 Arms29Palm(BodySide hand){
            var wrist=hand.wrist.position;var knuckle=hand.digits[2,0];
            return knuckle!=null?Vector3.Lerp(wrist,knuckle.position,.75f):wrist+(wrist-hand.lower.position).normalized*.06f;
        }
        // Fingers 'first' to the little one close round what lies against the palm. The way they bend is read
        // from the hand itself, so it is the same for both.
        static void Arms29Curl(BodySide hand,int first,float degrees){
            var index=hand.digits[1,0];var little=hand.digits[4,0];var middle=hand.digits[2,0];
            if(index==null||little==null||middle==null)return;
            var palm=Vector3.Cross(middle.position-hand.wrist.position,index.position-little.position)*hand.sign;
            if(palm.sqrMagnitude<1e-10f)return;
            for(int i=first;i<=4;i++){
                var root=hand.digits[i,0];if(root==null)continue;
                var axis=Vector3.Cross(root.position-hand.wrist.position,palm).normalized;
                var curl=Quaternion.AngleAxis(degrees,axis);
                for(int j=0;j<=2;j++){var joint=hand.digits[i,j];if(joint!=null)joint.rotation=curl*joint.rotation;}
            }
        }
        // The collar bone goes a share of the way with the arm; without it the shoulder of the coat swells.
        static void Arms29Collar(CastRig rig,BodySide hand,Vector3 toward,float degrees){
            if(Valley.Paused||!rig.named.TryGetValue(hand.sign<0?"Bip01 L Clavicle":"Bip01 R Clavicle",out var collar))return;
            var from=hand.upper.position-collar.position;
            collar.rotation=Quaternion.FromToRotation(from,Vector3.RotateTowards(from,toward.normalized*from.magnitude,degrees*Mathf.Deg2Rad,0))*collar.rotation;
        }
        // Millimeters in the imported mesh. Balance is the uniform-density volume centroid.
        readonly struct Frame77 {
            internal readonly Vector3 right77,left77,axis77,butt77,trigger77,balance77;
            internal readonly float radius77,leftRadius77,flare77;
            internal Frame77(Vector3 right,float radius,Vector3 axis,Vector3 left=default,float second=0,
                Vector3 balance=default,Vector3 trigger=default,Vector3 butt=default,float flare=0){
                flare77=flare*.001f;
                right77=right*.001f;radius77=radius*.001f;axis77=axis.normalized;
                left77=left*.001f;leftRadius77=second*.001f;
                balance77=balance*.001f;trigger77=trigger*.001f;butt77=butt*.001f;
            }
        }
        static readonly Frame77[] grips77={
            default,
            new(new(0,0,41),11,Vector3.forward),
            new(new(0,0,-77),14.6f,Vector3.forward,new(0,0,52),14.6f,new(0,0,349)),
            new(new(0,0,1),14,Vector3.forward,balance:new(0,-3,148)),
            new(new(0,0,0),10.5f,Vector3.forward,new(0,0,128),10,new(0,-11,175)),
            new(new(0,-1,-39),14,Vector3.forward,new(0,1,102),13,new(0,-15,326),flare:3),
            new(new(0,0,-213),20,Vector3.forward,new(0,0,3),16,new(0,0,340)),
            new(new(0,-16,-22),20,new(0,92,28),new(-3,-23,-20),34,default,new(0,10,35)),
            new(new(0,-32,-16),21,new(0,1,.45f),new(-3,-35,-16),34,new(0,19,56),new(0,-5,53),flare:5),
            new(new(0,-4,-14),21,new(0,.49f,1),new(0,17,241),29,new(0,9,129),new(0,-17,62),new(0,-20.5f,-310)),
            new(new(0,1,-23),27,new(0,.47f,1),new(0,39,211),23,new(0,32,48),new(0,9,47),new(0,-18.5f,-298)),
            new(new(0,-10,-8),20,new(0,1,.38f),new(0,64,214),23,new(0,42,-25),new(0,40,71),new(0,9.5f,-362)),
            // Work tools, umbrella, tote, sign and selfie stick.
            new(new(33.3f,-133,0),17.5f,new(.061f,1,0),new(19,-328,0),18),
            new(new(-9.3f,-107,0),15.5f,new(.034f,1,0)),
            new(new(0,-6,-42.5f),15.5f,Vector3.up,flare:3),
            new(new(-11.33f,20,-7.33f),9,new(-.17f,.90f,-.11f)),
            new(default,7,Vector3.forward),
            new(new(0,0,-17),13,Vector3.up),
            new(default,12,Vector3.up),
            new(new(0,446,0),11,Vector3.right),
            new(default,17,new(0,1,.32f),new(0,67,252),22,new(0,42,60),new(0,34,51),new(0,43,-335))
        };

        // Work tools already occupy grip slots 12 through 19.
        static ref readonly Frame77 WeaponGrip81(int row)=>ref row==Arms29.SpecialTown84?ref frameTown84:ref grips77[row==Arms29.Carbine81?20:row];
        static Vector3 Across77(BodySide h)=>(h.digits[1,0].position-h.digits[4,0].position).normalized;
        static Vector3 Along77(BodySide h)=>Vector3.ProjectOnPlane(h.digits[2,0].position-h.wrist.position,Across77(h));
        static Vector3 Center77(BodySide h,float radius){
            var axis=Across77(h);
            var along=Along77(h);
            var normal=Vector3.Cross(along.normalized,axis)*h.sign;
            var mid=(h.digits[1,0].position+h.digits[4,0].position)*.5f;
            return h.wrist.position+along*1.09f+normal*(radius+along.magnitude*.31f)+Vector3.Project(mid-h.wrist.position,axis);
        }
        static Vector3 HandAxis79(int row)=>row==9||row==10?new Vector3(0,1,.58f).normalized:WeaponGrip81(row).axis77;
        static float Thickness77(int i)=>i==0?.22f:i==4?.17f:i==1?.082f:.135f;
        static float Skin77(BodySide h,int i)=>Along77(h).magnitude*Thickness77(i);
        static Vector3 Pad77(BodySide h,int i){
            var tip=h.digits[i,2];
            return tip.position+tip.TransformDirection(h.distal77[i])*Along77(h).magnitude*(i==0?.19f:.145f);
        }
        // Each segment approaches the tangent. The last one ends on the padded cylinder.
        static void Close77(BodySide hand,Vector3 centerWorld,Vector3 axisWorld,float radiusWorld,
            float weight=1,Vector3 forward=default,Vector3 trigger=default,float aim=0,float flare=0,int row79=0,Vector3 shaft79=default,float short79=0,float thumbClearance=0){
            var axis=shaft79==default?axisWorld.normalized:shaft79;
            float size=Along77(hand).magnitude;
            var palm=Vector3.Cross(Along77(hand).normalized,axisWorld)*hand.sign;
            bool carbine=row79==Arms29.Carbine81;
            bool modern=forward!=default&&(carbine||row79==Arms29.SpecialTown84);
            var right=modern?Vector3.Cross(axis,forward).normalized:default;
            var up=Vector3.Cross(forward,right);
            float scale=modern?radiusWorld/WeaponGrip81(row79).radius77:1;
            for(int i=0;i<5;i++){
                float skin=size*Thickness77(i);
                float contact=radiusWorld+skin+(i==4?flare:0)+(i==0&&radiusWorld<size*.19f?size*.04f:0);
                if(i==0)contact+=thumbClearance;
                // The support thumb runs beside the receiver and above the rounded fore-end.
                if(hand.sign<0&&i==0&&row79>=9)contact+=row79==9?.007f:.016f;
                if(hand.sign<0&&row79==9&&i==2)contact+=.005f;
                if(hand.sign>0&&i==0&&row79==10)contact+=.007f;
                if(hand.sign<0&&row79==Arms29.Carbine81)contact+=i==0?-.005f:.003f;
                if(hand.sign<0&&row79==Arms29.SpecialTown84)contact+=i==0?.007f:i==2?.004f:0;
                if(hand.sign>0&&row79==9&&(i==0||i==4))contact+=.002f;
                if(hand.sign>0&&row79==7&&i==3)contact+=.004f;
                if((i==1&&forward!=default)||(i==0&&modern)){
                    var first=hand.digits[i,0].localRotation;
                    var second=hand.digits[i,1].localRotation;
                    var third=hand.digits[i,2].localRotation;
                    var root=hand.digits[i,0];var middle=hand.digits[i,1];var tip=hand.digits[i,2];
                    float length=Vector3.Distance(root.position,middle.position)+Vector3.Distance(middle.position,tip.position);
                    Vector3 goal,hinge,pole,guard;
                    float curl=i==0?1:aim;
                    if(i==0){
                        // The flat side is beyond full extension. Wrap the pad over the rear corner.
                        goal=centerWorld-(right*.022f+up*.008f+forward*(carbine?.018f:.023f))*scale-forward*skin;
                        guard=(forward*.6f-right*.8f).normalized;
                        hinge=goal-guard*(size*.19f);
                        pole=-forward-right;
                    }else{
                        pole=-palm;
                        Vector3 inward=palm;
                        if(modern){
                            // Point along the receiver, above the mouth of the magazine well.
                            var rail=centerWorld+(up*(carbine?.045f:.054f)+right*(carbine?.020f:.023f))*scale+right*skin;
                            var lateral=Vector3.ProjectOnPlane(rail-root.position,forward);
                            float span=length+size*.145f;
                            guard=(lateral+forward*Mathf.Sqrt(Mathf.Max(0,span*span-lateral.sqrMagnitude))).normalized;
                            // The carbine trigger curves back below the lower receiver.
                            goal=trigger+right*skin+(carbine?right*.0025f-up*.008f-forward*.003f:right*.005f)*scale;
                            pole=right;
                            inward=-right;
                        }else{
                            guard=(forward+palm*(row79==9?.12f:row79==11?.22f+.115f*short79:.17f+(row79==8?.15f:.065f)*short79)).normalized;
                            goal=trigger-palm*(skin+(row79==10?.003f:0));
                        }
                        hinge=Vector3.Lerp(root.position+guard*length,goal-(forward*.45f+inward).normalized*(size*.145f),aim);
                    }
                    Reach(root,middle,tip,hinge,pole);
                    var toward=Vector3.Slerp(guard,(goal-tip.position).normalized,curl);
                    tip.rotation=Quaternion.FromToRotation(tip.TransformDirection(hand.distal77[i]),toward)*tip.rotation;
                    if(weight<1){
                        root.localRotation=Quaternion.Slerp(first,root.localRotation,weight);
                        middle.localRotation=Quaternion.Slerp(second,middle.localRotation,weight);
                        tip.localRotation=Quaternion.Slerp(third,tip.localRotation,weight);
                    }
                    continue;
                }
                for(int j=0;j<3;j++){
                    var joint=hand.digits[i,j];
                    var p=joint.position;
                    var segment=j<2?hand.digits[i,j+1].position-p:joint.TransformDirection(hand.distal77[i])*size*(i==0?.19f:.145f);
                    float len=segment.magnitude;
                    if(len<.0001f)continue;
                    var radial=Vector3.ProjectOnPlane(p-centerWorld,axis);
                    float reach=Mathf.Max(.0001f,radial.magnitude);
                    float lift=i==0?Mathf.Clamp(Vector3.Dot(centerWorld+axis*(size*.28f)-p,axis)*.7f/len,-.68f,.68f):0;
                    float span=len*Mathf.Sqrt(1-lift*lift);
                    float cosine=j==2?Mathf.Clamp01((reach*reach+span*span-contact*contact)/(2*reach*span)):
                        Mathf.Sqrt(Mathf.Max(0,1-contact*contact/(reach*reach)));
                    var outwards=radial/reach;
                    var tangent=Vector3.Cross(outwards,axis)*(i==0?-hand.sign:hand.sign);
                    var target=(-outwards*cosine+tangent*Mathf.Sqrt(1-cosine*cosine))*span+axis*(lift*len);
                    var q=Quaternion.FromToRotation(segment,target);
                    joint.rotation=(weight>=1?q:Quaternion.Slerp(Quaternion.identity,q,weight))*joint.rotation;
                }
            }
        }

        // The gameplay mixer has already evaluated. Reach solves the two bones without
        // resampling the clip or moving the elbow past extension.
        static void Grip77(BodySide hand,Vector3 center,Vector3 elbow,Vector3 along,Vector3 axis,float radius,
            float weight=1,Vector3 forward=default,Vector3 trigger=default,float aim=0,float flare=0,int row79=0,Vector3 shaft79=default,Transform view79=null,float short79=0,Vector3 aimSide119=default,float stockAim119=0,float thumbClearance=0,CastRig tracker=null){
            if(weight<=0)return;
            var wrist=hand.wrist;
            var a=hand.upper.localRotation;var b=hand.lower.localRotation;var c=wrist.localRotation;
            var frame=Quaternion.LookRotation(Across77(hand),Along77(hand));
            var delta=Quaternion.LookRotation(axis,along)*Quaternion.Inverse(frame);
            var rotation=delta*wrist.rotation;
            var offset=delta*(Center77(hand,radius)-wrist.position);
            var knuckles=delta*(hand.digits[2,0].position-wrist.position);
            var goal=center-offset;
            var root=hand.upper.position;
            float length=ArmLength79(hand);
            float limit=length*.975f;
            if(view79){
                // Keep the near end of each sleeve outside the lens, even on a shorter rig.
                var fromWrist=hand.sign>0&&row79<7?new Vector3(.51f,-.04f,-.79f):
                    hand.sign>0||row79==7||row79==8?
                    new Vector3((.32f+.17f*short79)*hand.sign,.075f*short79,-.917f+.075f*short79):
                    new Vector3(-.22f,-.195f,-.805f);
                var back=view79.rotation*fromWrist;
                // Let the sleeve follow the hand as the barrel crosses the screen.
                float arc=row79==1||row79==3?31:row79==8&&hand.sign>0?37:46;
                back=Vector3.RotateTowards(-knuckles.normalized,back.normalized,arc*Mathf.Deg2Rad,0)*back.magnitude;
                root=Vector3.Lerp(root,goal+back*length,weight);
                hand.upper.position=root;
            }
            goal=root+Vector3.ClampMagnitude(goal-root,limit);
            var line=(goal-root).normalized;
            var down=Vector3.ProjectOnPlane(Vector3.down,line).normalized;
            var pole=Vector3.ProjectOnPlane(elbow.normalized,line);
            if(center.y<root.y+.25f)pole+=down*Mathf.Max(0,.24f-Vector3.Dot(pole,down));
            Reach(hand.upper,hand.lower,wrist,goal,pole);
            // A wrist nearly parallel to the arm gives little guidance.
            float bend=Vector3.Angle(wrist.position-hand.lower.position,knuckles);
            if(bend>48){
                var wish=Vector3.ProjectOnPlane(-knuckles.normalized,line);
                if(center.y<root.y+.25f)wish-=down*Mathf.Min(0,Vector3.Dot(wish,down));
                float ease=Mathf.SmoothStep(0,1,(bend-48)/15);
                pole+=wish*(.38f*ease);
                if(bend>55&&wish.sqrMagnitude>.001f){
                    // Rotate around the reach line so the wrist stays on its mark.
                    float arc=Mathf.Min(row79==1||row79==3?52:36,(bend-55)*3)*Mathf.Deg2Rad;
                    pole=Vector3.RotateTowards(pole.normalized,wish.normalized,arc,0);
                }
                Reach(hand.upper,hand.lower,wrist,goal,pole);
            }
            if(stockAim119>0){
                // Tuck the elbow under the fore-end without folding the wrist.
                float slope=hand.sign>0?.84f:row79==8?.68f:row79==10?2.75f:1.55f;
                var normal=Vector3.down-aimSide119*slope;
                var desired=Vector3.Cross(line,normal);
                if(desired.y>0)desired=-desired;
                if(desired.sqrMagnitude>.001f){
                    pole=Vector3.Slerp(pole.normalized,desired.normalized,stockAim119);
                    Reach(hand.upper,hand.lower,wrist,goal,pole);
                }
            }
            if(!view79&&hand.sign<0&&row79==8&&stockAim119>0){
                // Roll the supporting hand about the grip. Refit the elbow after the wrist moves.
                for(int pass=0;pass<3;pass++){
                    var lower=wrist.position-hand.lower.position;
                    float excess=Vector3.Angle(lower,knuckles)-56;
                    if(excess<=.1f)break;
                    var roll124=Quaternion.AngleAxis(excess,Vector3.Cross(knuckles,lower));
                    rotation=roll124*rotation;
                    knuckles=roll124*knuckles;
                    offset=roll124*offset;
                    goal=center-offset;
                    Reach(hand.upper,hand.lower,wrist,goal,pole);
                }
            }
            // Use spare elbow travel while keeping the grip and the aiming stance.
            if(!view79&&row79>0&&(row79<=6||hand.sign<0&&(row79==7||row79==10))){
                var armLine=(wrist.position-root).normalized;
                var lower=wrist.position-hand.lower.position;
                float excess=Vector3.Angle(lower,knuckles)-58;
                if(excess>0){
                    var radial=Vector3.ProjectOnPlane(-lower,armLine);
                    var wish=Vector3.ProjectOnPlane(-knuckles,armLine);
                    float angle=Mathf.Min(excess*2,24)*Mathf.Deg2Rad;
                    var next=Vector3.RotateTowards(radial,wish.normalized*radial.magnitude,angle,0);
                    var change=next-radial;
                    float down77=-next.y;
                    float outside=Vector3.Dot(next,aimSide119);
                    bool low=row79<=6?down77>=0&&hand.lower.position.y+change.y<=root.y:
                        row79==7?down77>=.38f*outside&&down77<=.97f*outside:down77>=1.5f*outside;
                    if(low&&Vector3.Dot(change,knuckles)<0)
                        Reach(hand.upper,hand.lower,wrist,goal,next);
                }
            }
            if(row79==2){
                // Keep the grip center fixed while the wrists roll over at contact.
                for(int pass=0;pass<4;pass++){
                    var forearm=wrist.position-hand.lower.position;
                    float excess=Vector3.Angle(forearm,knuckles)-56;
                    if(excess<=.1f)break;
                    var roll132=Quaternion.AngleAxis(Mathf.Min(28,excess),Vector3.Cross(knuckles,forearm));
                    var next=roll132*offset;
                    if((center-next-root).sqrMagnitude>limit*limit)break;
                    offset=next;
                    rotation=roll132*rotation;
                    knuckles=roll132*knuckles;
                    Reach(hand.upper,hand.lower,wrist,center-offset,pole);
                }
            }
            var fore=(wrist.position-hand.lower.position).normalized;
            var twist=rotation*Quaternion.Inverse(wrist.rotation);
            var v=Vector3.Project(new Vector3(twist.x,twist.y,twist.z),fore);
            var roll=new Quaternion(v.x,v.y,v.z,twist.w).normalized;
            bool share=hand.sign>0?row79==1||row79==3||row79==4||row79==8||
                (!view79&&row79>0&&row79<=6):row79==7;
            float twistShare=share?Mathf.Lerp(.55f,.72f,Mathf.InverseLerp(45,60,Vector3.Angle(fore,knuckles))):.55f;
            hand.lower.rotation=Quaternion.Slerp(Quaternion.identity,roll,twistShare)*hand.lower.rotation;
            wrist.rotation=rotation;
            if(tracker!=null&&weight>=1)
                TrackElbow79(tracker,hand,view79,view79,hand.sign>0?radius:0,share?radius:0);
            // A short arm can stop before the requested center. The trigger moves with the grip.
            var actual=Center77(hand,radius);
            Close77(hand,actual,axis,radius,weight,forward,actual+(trigger-center),aim,flare,row79,shaft79,short79,thumbClearance);
            if(weight>=1)return;
            hand.upper.localRotation=Quaternion.Slerp(a,hand.upper.localRotation,weight);
            hand.lower.localRotation=Quaternion.Slerp(b,hand.lower.localRotation,weight);
            wrist.localRotation=Quaternion.Slerp(c,wrist.localRotation,weight);
            if(tracker!=null)TrackElbow79(tracker,hand,view79,view79&&(hand.sign>0||tracker.gun116),hand.sign>0?radius:0);
        }
        static Matrix4x4 Attach77(CastRig rig,int row){
            ref readonly var g=ref WeaponGrip81(row);
            var h=rig.right;float scale=rig.WorldSize;
            var axis=Across77(h);
            var center=Center77(h,g.radius77*scale);
            var turn=Quaternion.LookRotation(axis,-Along77(h));
            Close77(h,center,axis,g.radius77*scale);
            return Matrix4x4.TRS(center-turn*g.right77*scale,turn,Vector3.one*scale);
        }

        // Pull the carry back into the overlap of the two arms' reach.
        static Vector3 SupportCorrection77(BodySide h,Vector3 center,Vector3 axis,Vector3 along,float radius,float extension){
            var delta=Quaternion.LookRotation(axis,along)*Quaternion.Inverse(Quaternion.LookRotation(Across77(h),Along77(h)));
            var line=center-delta*(Center77(h,radius)-h.wrist.position)-h.upper.position;
            float reach=ArmLength79(h)*extension;
            return Vector3.ClampMagnitude(line,reach)-line;
        }
        const float GripTravel119=3.12f,Grip124ElbowSpeed=2.16f;
        // Bound travel on a bone's sphere without shortening it.
        static Vector3 Arc116(Vector3 from,Vector3 to,float travel){
            float length=to.magnitude;
            float distance=from.magnitude;
            if(distance<.0001f||length<.0001f||(from-to).sqrMagnitude<=travel*travel)return to;
            float cosine=(from.sqrMagnitude+to.sqrMagnitude-travel*travel)/(2*distance*length);
            return Vector3.RotateTowards(from.normalized,to.normalized,Mathf.Acos(Mathf.Clamp(cosine,-1,1)),0)*length;
        }
        // The closest point on the elbow circle must fit this frame's travel too.
        static bool Grip124Reach(Vector3 root,Vector3 wrist,Vector3 previous,float upper,float lower,float step){
            var line=wrist-root;
            float d=line.magnitude;
            if(d<.001f||d>(upper+lower)*.975f)return false;
            float along=(upper*upper-lower*lower+d*d)/(2*d);
            float radius=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            var axis=line/d;
            var from=previous-root;
            float height=Vector3.Dot(from,axis)-along;
            float side=Vector3.ProjectOnPlane(from,axis).magnitude-radius;
            return height*height+side*side<=step*step;
        }
        // Stay on the upper arm's sphere. The forearm still points at the grip during a fast change.
        static void TrackElbow79(CastRig rig,BodySide hand,Transform view,bool free,float radius=0,float contactRadius=0){
            // In first person the arm belongs to the camera, so a quick look around costs no travel.
            var space=view?view:rig.body;
            var root=hand.upper.position;
            var target=hand.lower.position;
            float step=Grip124ElbowSpeed*Time.deltaTime;
            if(hand.frame79==Time.frameCount-1&&step>0){
                var previous=space.TransformPoint(hand.elbow79);
                var rotation=hand.wrist.rotation;
                // The prop follows the palm. The free hand follows the wrist.
                var offset=radius>0?Center77(hand,radius)-hand.wrist.position:Vector3.zero;
                var last=space.TransformPoint(radius>0?rig.grip116:hand.wrist116)-offset;
                float travel=GripTravel119*Time.deltaTime;
                var wrist=Vector3.MoveTowards(last,hand.wrist.position,travel);
                bool cameraGun=free&&rig.gun116;
                if(cameraGun){
                    // A grip change can put the elbow sphere beyond this frame's reach.
                    float length=Vector3.Distance(hand.wrist.position,target);
                    if(Mathf.Abs(Vector3.Distance(wrist,previous)-length)>step){
                        var start=space.TransformPoint(hand.wrist116);
                        float lo=0,hi=1;
                        for(int i=0;i<8;i++){
                            float t=(lo+hi)*.5f;
                            float distance=Vector3.Distance(Vector3.Lerp(start,wrist,t),previous);
                            if(Mathf.Abs(distance-length)<=step)lo=t;
                            else hi=t;
                        }
                        wrist=Vector3.Lerp(start,wrist,lo);
                    }
                }
                // A second pivot around the hidden shoulder can trap the elbow mid-draw.
                if(!cameraGun&&(target-previous).sqrMagnitude>step*step){
                    var from=previous-root;
                    var to=target-root;
                    if(from.sqrMagnitude>.000001f&&to.sqrMagnitude>.000001f){
                        var pivot=Arc116(from,to,step);
                        // Prefer a point on the elbow circle that preserves both contacts.
                        var axis=(wrist-root).normalized;
                        var hub=root+Vector3.Project(to,axis);
                        var radial=Vector3.ProjectOnPlane(previous-hub,axis);
                        float orbit=Vector3.Distance(target,hub);
                        if(radial.sqrMagnitude>.000001f&&orbit>.0001f){
                            var nearest=hub+radial.normalized*orbit;
                            float spare=step*step-(nearest-previous).sqrMagnitude;
                            if(spare>=0){
                                float angle=Mathf.Acos(Mathf.Clamp(1-spare/(2*orbit*radial.magnitude),-1,1));
                                var arc=Vector3.RotateTowards(radial.normalized,(target-hub).normalized,angle,0);
                                pivot=hub+arc*orbit-root;
                            }
                        }
                        hand.upper.rotation=Quaternion.FromToRotation(to,pivot)*hand.upper.rotation;
                    }
                }
                var elbow=hand.lower.position;
                var fore=hand.wrist.position-elbow;
                if(free){
                    // The hidden shoulder can follow the elbow without stretching the forearm.
                    var back=(elbow-wrist).normalized;
                    if(cameraGun){
                        // Move the sleeve instead of tipping the hand off the trigger.
                        var fingers=hand.digits[2,0].position-hand.wrist.position;
                        back=Vector3.RotateTowards(-fingers.normalized,back,52*Mathf.Deg2Rad,0);
                    }
                    var next=Arc116(previous-wrist,back*fore.magnitude,step);
                    if(cameraGun&&hand.sign<0){
                        // The travel arc can leave the sleeve behind the hand during a draw.
                        var fingers=hand.digits[2,0].position-hand.wrist.position;
                        next=Vector3.RotateTowards(-fingers.normalized,next.normalized,56*Mathf.Deg2Rad,0)*fore.magnitude;
                    }
                    var shift=wrist+next-elbow;
                    hand.upper.position+=shift;
                    elbow+=shift;
                }
                var toward=free?wrist-elbow:Arc116(last-elbow,(wrist-elbow).normalized*fore.magnitude,travel);
                hand.lower.rotation=Quaternion.FromToRotation(fore,toward)*hand.lower.rotation;
                hand.wrist.rotation=rotation;
            }
            if(contactRadius>0&&!(free&&rig.gun116)){
                // Tracking can leave the elbow behind during a swing. Ease the remaining bend before closing the fingers.
                var elbow=hand.lower.position;
                var fore=hand.wrist.position-elbow;
                var fingers=hand.digits[2,0].position-hand.wrist.position;
                float excess=Vector3.Angle(fore,fingers)-58;
                if(excess>0){
                    var center=Center77(hand,contactRadius);
                    var next=Vector3.RotateTowards(fingers,fore,Mathf.Min(excess,16)*Mathf.Deg2Rad,0);
                    hand.wrist.rotation=Quaternion.FromToRotation(fingers,next)*hand.wrist.rotation;
                    // Swing the pair together so the grip stays on its ray from the elbow.
                    var offset=Center77(hand,contactRadius)-hand.wrist.position;
                    var swing=Quaternion.FromToRotation(fore+offset,center-elbow);
                    var toward=swing*fore;
                    if(hand.frame79==Time.frameCount-1&&step>0){
                        var last=radius>0?space.TransformPoint(rig.grip116)-swing*offset:space.TransformPoint(hand.wrist116);
                        toward=Arc116(last-elbow,toward,GripTravel119*Time.deltaTime);
                    }
                    var rotation=swing*hand.wrist.rotation;
                    hand.lower.rotation=Quaternion.FromToRotation(fore,toward)*hand.lower.rotation;
                    hand.wrist.rotation=rotation;
                }
            }
            hand.wrist116=space.InverseTransformPoint(hand.wrist.position);
            hand.elbow79=space.InverseTransformPoint(hand.lower.position);
            hand.frame79=Time.frameCount;
        }
        CastRig viewRig79;
        Vector3 rightRest79,leftRest79;
        void RestoreShoulders79(){
            if(viewRig79==null)return;
            if(!viewRig79.body){viewRig79=null;return;}
            viewRig79.right.upper.localPosition=rightRest79;
            viewRig79.left.upper.localPosition=leftRest79;
            viewRig79=null;
        }
        float draw77;
        bool BodyVisible77=>Arms29InHand||draw77>0||Shelter28Hands||up14||Selfie132Filming||Events16Host.Live?.Guns27HandsFull==true;
        // Solve the main arm first. At full reach the prop stays with the hand.
        Matrix4x4 Hold77(CastRig rig,int row,Vector3 center,Quaternion turn,Vector3 along,float release,
            float aimed=0,float reload=0,float strike79=0,float short79=0){
            ref readonly var g=ref WeaponGrip81(row);
            bool gun=row>=7,longGun=row>8;
            float scale=rig.WorldSize;
            var right=rig.body.right;var up=Vector3.up;
            var arm=rig.right;
            float ready=Mathf.SmoothStep(0,1,rig==activePerson?draw77:rig.idle133?.draw??1);
            if(ready<1){
                // Through the player's own eyes the hand comes up from just below the picture.
                var belt=rig==activePerson&&onFootView?center-lens.transform.up*(.34f*scale):
                    Idle133Pocket(rig);
                center=Vector3.Lerp(belt,center,ready);
                release=Mathf.Max(release,1-ready);
            }
            if(rig==activePerson&&idle133ReachTime>0&&idle133Reach==Idle133Action.Pickup&&!onFootView&&street13Swing<0&&!guns27Aiming){
                center=Vector3.Lerp(idle133Goal,center,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.83f,idle133Progress)));
                release=Mathf.Max(release,1-Mathf.SmoothStep(0,1,idle133Progress));
            }
            var view=rig==activePerson&&onFootView?lens.transform:null;
            var space=view?view:rig.body;
            // Changing between the player's eyes and the outside is a cut, not a movement.
            if(rig.eyes116!=(view!=null)){rig.eyes116=view!=null;rig.holdFrame116=arm.frame79=rig.left.frame79=-2;}
            bool continuous=rig.holdFrame116==Time.frameCount-1;
            float dt=Time.deltaTime;
            var basis=space.rotation;
            if(continuous&&gun==rig.gun116){
                // Carry the previous orientation through a swap.
                var next=Quaternion.RotateTowards(basis*rig.turn116,turn,(gun?540:900)*dt);
                along=next*Quaternion.Inverse(turn)*along;
                turn=next;
            }
            var forward=turn*Vector3.forward;
            var axis=turn*HandAxis79(row);
            float radius=g.radius77*scale;
            Vector3 local=g.left77;
            var direction=longGun?turn*Vector3.right:gun?turn*(Vector3.forward+Vector3.right*.39f):along;
            float roll119=12+(view?101-14*short79:60)*strike79;
            if(!gun&&g.leftRadius77>0){
                direction=Quaternion.AngleAxis(roll119,axis)*along;
                if(view)along=Quaternion.AngleAxis(-118*strike79,axis)*along;
            }
            if(longGun&&!view)local.z-=Slide79(row,short79)*aimed;
            if(view){
                viewRig79=rig;
                rightRest79=arm.upper.localPosition;
                leftRest79=rig.left.upper.localPosition;
            }
            var supportAxis=longGun?forward:axis;
            float second=g.leftRadius77;
            var support=rig.left;
            if(g.leftRadius77>0&&release<1){
                if(reload>0){
                    float away=Mathf.SmoothStep(0,1,Mathf.Min(reload,1-reload)*5);
                    float open=Mathf.Clamp01((Mathf.Min(reload,1-reload)-.1f)*10);
                    var target=row switch{
                        _ when row==Arms29.SpecialTown84=>RockTown84(open).MultiplyPoint3x4(new Vector3(0,-.075f,.145f)),
                        7=>g.right77-g.axis77*.082f,
                        8=>Arms29Moved(row,"Cylinder",open).MultiplyPoint3x4(chamber70[row]),
                        9=>Arms29Moved(row,"Barrels",open).MultiplyPoint3x4(chamber70[row]),
                        11 or Arms29.Carbine81=>Arms29Moved(row,"Magazine",open).MultiplyPoint3x4(new Vector3(0,-.085f,.12f)),
                        _=>chamber70[row]
                    };
                    local=Vector3.Lerp(local,target,away);
                    second=Mathf.Lerp(second,.017f,away);
                    if(row==11||row==Arms29.Carbine81||row==Arms29.SpecialTown84){
                        supportAxis=Vector3.Slerp(forward,turn*Vector3.up,away);
                        direction=Vector3.Slerp(direction,forward,away);
                    }
                }
                var left=center+turn*(local-g.right77)*scale;
                Arms29Collar(rig,support,left-support.upper.position,20*(1-release));
                // Reserve a little flex for the arm that reaches across the revolver.
                float extension=row==8?Mathf.Lerp(.975f,.93f,aimed):.975f;
                if(!view)center+=SupportCorrection77(support,left,supportAxis,direction,second*scale,extension)*(1-release);
            }
            // Limit travel in the frame that holds the weapon, including shoulder motion.
            if(continuous)center=Vector3.MoveTowards(space.TransformPoint(rig.grip116),center,2.2f*dt);
            // The second wrist travels farther than the palm as the shaft turns.
            bool two=!gun&&second>0&&release<=0;
            if(two&&continuous&&rig.tool119==row){
                var previous=basis*rig.turn116;
                var lever=(local-g.right77)*scale;
                var lastCenter=space.TransformPoint(rig.grip116);
                var lastPoint=lastCenter+previous*lever;
                var lastElbow=space.TransformPoint(support.elbow79);
                var root=support.upper.position;
                float upper=Vector3.Distance(root,support.lower.position);
                float lower=Vector3.Distance(support.lower.position,support.wrist.position);
                var lastWrist=space.TransformPoint(support.wrist116);
                // A shoulder already outside the old pose must be allowed to catch up.
                float step=Grip124ElbowSpeed*dt;
                bool coupled=!view&&Grip124Reach(root,lastWrist,lastElbow,upper,lower,step);
                var offset=Quaternion.Inverse(Quaternion.LookRotation(Across77(support),Along77(support)))*
                    (Center77(support,second*scale)-support.wrist.position);
                float travel=GripTravel119*dt;
                float lo=0,hi=1;
                for(int i=0;i<9;i++){
                    float t=i==0?1:(lo+hi)*.5f;
                    var candidate=Quaternion.Slerp(previous,turn,t);
                    var point=(coupled?Vector3.Lerp(lastCenter,center,t):center)+candidate*lever;
                    float twist=Mathf.Lerp(rig.supportRoll119,roll119,t);
                    var wrist=point-candidate*Quaternion.AngleAxis(180+twist,Vector3.forward)*offset;
                    if((point-lastPoint).sqrMagnitude<=travel*travel&&(wrist-lastWrist).sqrMagnitude<=travel*travel&&
                        (!coupled||Grip124Reach(root,wrist,lastElbow,upper,lower,step))){
                        lo=t;
                        if(i==0)break;
                    }else hi=t;
                }
                if(lo<1){
                    if(coupled)center=Vector3.Lerp(lastCenter,center,lo);
                    var next=Quaternion.Slerp(previous,turn,lo);
                    along=next*Quaternion.Inverse(turn)*along;
                    turn=next;
                    axis=supportAxis=turn*Vector3.forward;
                    roll119=Mathf.Lerp(rig.supportRoll119,roll119,lo);
                    direction=turn*Quaternion.AngleAxis(roll119,Vector3.forward)*Vector3.down;
                }
            }
            rig.supportRoll119=roll119;
            rig.tool119=two?row:0;
            // Both hands turn with the shaft, even when the lead wrist has to slow down.
            if(!view&&!gun&&second>0)
                along=Quaternion.AngleAxis(-(roll119-12)*1.25f,axis)*along;
            var frame=Quaternion.LookRotation(axis,along);
            if(continuous){
                frame=Quaternion.RotateTowards(basis*rig.hand116,frame,1080*dt);
                along=frame*Vector3.up;
                axis=frame*Vector3.forward;
            }
            if(gun&&!longGun)supportAxis=axis;
            rig.hand116=Quaternion.Inverse(basis)*frame;
            rig.turn116=Quaternion.Inverse(basis)*turn;
            rig.holdFrame116=Time.frameCount;
            rig.gun116=gun;
            float spread=view?.84f:gun?Mathf.Lerp(longGun?.73f+.88f*short79:.73f,longGun?.73f:1.24f,aimed):.8f;
            float stockAim=!view&&(row==9||row==10)?aimed:0;
            var outside=gun?turn*Vector3.right:right;
            Grip77(arm,center,outside*spread-up,along,axis,radius,ready,gun?forward:default,
                center+turn*(g.trigger77-g.right77)*scale,aimed,g.flare77*scale,row,turn*g.axis77,view,short79,right,stockAim,tracker:rig);
            if(ready<=0)TrackElbow79(rig,arm,view,view,radius);
            var actual=Center77(arm,radius);
            rig.grip116=space.InverseTransformPoint(actual);
            var origin=actual-turn*g.right77*scale;
            if(g.leftRadius77>0&&release<1)
                Grip77(support,origin+turn*local*scale,-outside*(longGun?.18f:spread)-up,direction,supportAxis,second*scale,1-release,row79:row,view79:view,short79:short79,
                    aimSide119:-right,stockAim119:!view&&row>=8&&row<=Arms29.Carbine81?aimed:0,tracker:rig);
            else TrackElbow79(rig,support,view,false);
            return Matrix4x4.TRS(origin,turn,Vector3.one*scale);
        }
        Matrix4x4 Arms29HoldLong(CastRig rig,int row,Vector3 aim,float aimed,float run,float reload,float kick)=>
            Gun77(rig,row,aim,aimed,run,reload,kick);
        Matrix4x4 Arms29HoldShort(CastRig rig,int row,Vector3 aim,float reload,float aimed,float kick,float run=0)=>
            Gun77(rig,row,aim,aimed,run,reload,kick);
        static void Stance79(CastRig rig,float aim){
            var at=rig.body.position;
            bool still=rig.frame79==Time.frameCount-1&&(at-rig.last79).sqrMagnitude<.04f*Time.deltaTime*Time.deltaTime;
            rig.frame79=Time.frameCount;
            rig.last79=at;
            rig.plant79=Mathf.MoveTowards(rig.plant79,still?aim:0,Time.deltaTime*7);
            if(rig.plant79<=0)return;
            var left=rig.left;var right=rig.right;
            var f=rig.body.forward;
            float size=rig.WorldSize;
            float advance=Mathf.Clamp(.18f*size-Vector3.Dot(left.ankle.position-right.ankle.position,f),0,.29f*size);
            var step=f*(advance*.5f*rig.plant79);
            var l=left.ankle.position+step;var r=right.ankle.position-step;
            var a=left.ankle.rotation;var b=right.ankle.rotation;
            Reach(left.thigh,left.knee,left.ankle,l,f-rig.body.right*.1f);
            Reach(right.thigh,right.knee,right.ankle,r,f+rig.body.right*.1f);
            left.ankle.rotation=a;right.ankle.rotation=b;
        }
        // Short arms meet the same fore-end closer to the receiver.
        static float Slide79(int row,float small)=>small*(row==11?.075f:.05f);
        static float Short79(CastRig rig)=>Mathf.Clamp01((.56f-ArmLength79(rig.right)/rig.WorldSize)/.12f);
        static float ArmLength79(BodySide h)=>Vector3.Distance(h.upper.position,h.lower.position)+Vector3.Distance(h.lower.position,h.wrist.position);
        Matrix4x4 Gun77(CastRig rig,int row,Vector3 aim,float aimed,float run,float reload,float kick){
            ref readonly var g=ref WeaponGrip81(row);
            var r=rig.body.right;var f=rig.body.forward;var u=Vector3.up;
            float scale=rig.WorldSize;
            bool stock=row>8;
            bool eyes=rig==activePerson&&onFootView;
            Stance79(rig,aimed);
            // A stale target behind a turning actor must not fold the stock through the chest.
            aim=Vector3.RotateTowards(f,aim.normalized,80*Mathf.Deg2Rad,0);
            var raised=Quaternion.LookRotation(aim,u);
            if(aimed>0){
                var head=rig.head.rotation;
                rig.spine.rotation=Quaternion.AngleAxis((stock?30:10)*aimed,u)*Quaternion.AngleAxis(8*aimed,r)*rig.spine.rotation;
                if(stock&&rig.named.TryGetValue("Bip01 Neck",out var neck))
                    neck.rotation=Quaternion.AngleAxis(-19*aimed,f)*Quaternion.AngleAxis(12*aimed,r)*neck.rotation;
                rig.head.rotation=Quaternion.AngleAxis((stock?-16:-5)*aimed,f)*Quaternion.AngleAxis((stock?14:4)*aimed,r)*head;
                Arms29Collar(rig,rig.right,f+u,(stock?17:12)*aimed);
            }
            var chest=(rig.right.upper.position+rig.left.upper.position)*.5f;
            float small=Short79(rig);
            var pocket=rig.right.upper.position+(aim*(.059f+.03f*small)+r*(-.031f+.075f*small)+u*.039f)*scale;
            if(stock&&!eyes){
                var rear=pocket-rig.spine.position;
                float side=Vector3.Dot(rear,r);
                pocket+=r*Mathf.Max(0,.145f*scale-side);
            }
            var shoulder=stock?pocket+raised*(g.right77-g.butt77)*scale:
                chest+(aim*Mathf.Min(.565f,ArmLength79(rig.right)/scale*.98f)+u*(.116f-.028f*small)+r*.072f)*scale;
            var low=rig.pelvis.position+(r*(stock?.14f+.035f*small:.065f)+f*(stock?.422f+.065f*small:.47f)+u*(stock?.235f-.13f*small:.19f))*scale;
            var carry=Quaternion.LookRotation(f-u*(.84f-.12f*small)-r*(stock?.17f:.04f),u);
            var turn=Quaternion.Slerp(carry,raised,aimed);
            var center=Vector3.Lerp(low,shoulder,aimed);
            if(eyes){
                var cam=lens.transform;
                float depth=stock?g.right77.z-g.butt77.z+.025f:.45f;
                float height=muzzle70[row].y-g.right77.y+(row==7?.022f:row==10?.05f:.028f);
                var eye=Vector3.Lerp(new Vector3(stock?.163f:.095f,stock?-.124f:-.15f,stock?.405f:.41f),new Vector3(0,-height,depth),aimed);
                center=cam.position+cam.rotation*eye*scale;
                turn=cam.rotation*Quaternion.Euler((stock?35.5f:36-small)*(1-aimed),(stock?-39:-4)*(1-aimed),0);
            }
            ref readonly var spec=ref Arms29.Rows[row];
            center-=turn*Vector3.forward*(spec.kickCm*.01f*kick*scale);
            turn*=Quaternion.Euler(-spec.kick*kick,0,30*Mathf.Clamp01(Mathf.Min(reload,1-reload)*5));
            float check=rig==activePerson?(idle133Gesture==Idle133Gesture.Check?idle133Phase:0):rig.idle133?.gunCheck??0;
            if(check>0&&!eyes&&reload==0&&kick==0&&aimed==0){
                // Rotate the grip before solving either arm so the supporting palm stays on the stock.
                float w=Idle133Envelope(check);
                center+=u*(.14f*w*scale);
                turn=Quaternion.AngleAxis(-20*w,f)*Quaternion.AngleAxis(-22*w,r)*turn;
            }
            var along=turn*(Vector3.forward-Vector3.right*(stock?.55f:.16f));
            return Hold77(rig,row,center,turn,along,eyes?0:run,aimed,reload,short79:small);
        }
        Matrix4x4 Arms29HoldTool(CastRig rig,int row,float t,float run=0){
            if(row==2)return Bat132Hold(rig,t,run);
            ref readonly var g=ref WeaponGrip81(row);
            bool two=g.leftRadius77>0;
            var f=rig.body.forward;var r=rig.body.right;var u=Vector3.up;
            float scale=rig.WorldSize;
            float hit=Arms29.Rows[row].lands/Arms29.Rows[row].swing;
            float wind=Mathf.SmoothStep(0,1,t/(hit*.45f));
            float strike=Mathf.SmoothStep(0,1,Mathf.InverseLerp(hit*.35f,hit,t));
            float follow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(hit,hit+.21f,t));
            float weight=wind*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(hit+.19f,1,t)));
            if(weight>0){
                float twist=(22-30*strike-22*follow)*weight;
                var head=rig.head.rotation;
                rig.spine.rotation=Quaternion.AngleAxis(twist*.7f,u)*rig.spine.rotation;
                rig.head.rotation=head;
            }
            var chest=(rig.right.upper.position+rig.left.upper.position)*.5f;
            // Short swings need a ready position close enough to reach the hit on time.
            var low=rig.pelvis.position+(two?r*.13f+f*.33f+u*.105f:r*.29f+f*.25f+u*.10f)*scale;
            var ready=two?(-r*.62f+f*.48f+u*.54f).normalized:(f+u*.38f).normalized;
            float small=Short79(rig);
            var high=chest+(two?r*.15f+f*.30f-u*.18f:r*.25f+f*.35f-u*.26f)*scale;
            var impact=chest+(two?f*(.39f-.065f*small)-u*.18f-r*.02f:f*.46f+r*.18f-u*.23f)*scale;
            var end=chest+(two?f*(.29f-.095f*small)-r*(.075f+.016f*small)-u*(.235f-.09f*small):
                f*.37f+r*.075f-u*.32f)*scale;
            var center=Vector3.Lerp(low,Vector3.Lerp(Vector3.Lerp(high,impact,strike),end,follow),weight);
            var raised=(u+f*.38f+r*.1f).normalized;
            var cut=Vector3.Slerp(raised,(two?f*.85f-r*.35f+u*.32f:f*.8f-r*.3f+u*.65f).normalized,strike);
            var finishAxis=two?-r*.84f+f*(.65f+.04f*small)-u*(.31f-.39f*small):-r*.6f+f*.75f+u*.22f;
            var axis=Vector3.Slerp(ready,Vector3.Slerp(cut,finishAxis.normalized,follow),weight);
            bool eyes=rig==activePerson&&onFootView;
            if(eyes){
                var cam=lens.transform;
                var view=Vector3.Lerp(new Vector3(.145f,-.15f,.345f),new Vector3(.04f,-.115f,.36f),weight*strike);
                view+=weight*((1-strike)*new Vector3(.025f,.012f,-.022f)+follow*new Vector3(-.09f,-.024f,0));
                center=cam.position+cam.rotation*view*scale;
                var start=row==6?new Vector3(-.76f,.55f,.24f):new Vector3(-.42f,.83f,.35f);
                var finish=Vector3.Slerp(new Vector3(-.29f,.13f,.95f).normalized,new Vector3(-.43f,.02f,.90f).normalized,follow);
                // Keep a one-handed cutting edge across the forearm through impact.
                if(!two)finish=Vector3.Slerp(finish,Vector3.up,.49f);
                axis=cam.rotation*Vector3.Slerp(start.normalized,finish,weight*strike);
                r=cam.right;
            }
            var along=Vector3.Cross(r,axis).normalized;
            var turn=Quaternion.LookRotation(axis,-along);
            if(!two&&!eyes)along=Quaternion.AngleAxis(-35*weight,axis)*along;
            Arms29Collar(rig,rig.right,center-rig.right.upper.position,12*weight);
            return Hold77(rig,row,center,turn,along,eyes?0:run*(1-weight),strike79:weight*strike,short79:small);
        }

        void Arms29HandLate(float dt){
            int row=arms29Held;
            bool live=!Board18Busy&&Feet13&&!Move10Limp&&walker!=null&&walker.gameObject.activeSelf&&activePerson!=null;
            if(live&&onFootView&&BodyVisible77){
                knife20NoHead=activePerson.head;
                knife20NoHead.localScale=Vector3.one*.001f;
            }
            bool held=live&&row>0&&Arms29Owns(row);
            bool stow=live&&row==0&&poseRow70>0&&Arms29Owns(poseRow70)&&!Guns27HandsFull&&!up14&&!Shelter28Hands
                &&(poseRow70!=2||Arms29CanHold&&!Move10Busy);
            if(stow)row=poseRow70;
            draw77=held||stow?Idle133Draw(draw77,held&&poseRow70!=row,held,dt):0;
            if(held||stow&&draw77>0){
                bool gun=row>=Arms29.FirstGun;
                arms29Aimed=Mathf.MoveTowards(arms29Aimed,gun&&(guns27Aiming||arms29Kick>0)?1:0,dt*6);
                arms29Run=Mathf.MoveTowards(arms29Run,!held||Move10Busy||guns27Speed>2.8f&&!guns27Aiming?1:0,dt*5);
                float reload=gun&&guns27Reload>0?1-Mathf.Clamp01(guns27Reload/Arms29.Rows[row].reload):0;
                if(dt>0||poseRow70!=row||onFootView&&!Valley.Paused){
                    var aim=walker.forward;
                    if(guns27Aiming)aim=shotCamera?Quaternion.Euler(-Mathf.Clamp(pitch*Guns27PitchDeg+Guns27LevelDeg,-Guns27PitchMost,Guns27PitchMost),yaw*Mathf.Rad2Deg,0)*Vector3.forward:lens.transform.forward;
                    float swing=street13Swing>=0?Mathf.Clamp01(street13Swing/(row==1?Knife20SlashTime:Arms29SwingTime)):-1;
                    arms29Pose=gun?Gun77(activePerson,row,aim,arms29Aimed,arms29Run,reload,arms29Kick):
                        Arms29HoldTool(activePerson,row,swing,row==2?Mathf.Max(m10Vel.magnitude,guns27Speed):arms29Run);
                    Idle133Weapon(activePerson,row,dt,ref arms29Pose,swing,reload);
                    poseRow70=row;
                }
                Arms29Put(arms29Props,row,arms29Pose,reload,false);
            }else{arms29Aimed=arms29Run=0;poseRow70=0;}
            if(arms29Held>=Arms29.FirstGun)CasesLate70(arms29Held);
            arms29Props.Finish();
        }
        partial void Arms29HandDispose(){
            arms29Props.Dispose();
            if(arms29Scope)Destroy(arms29Scope);
        }

        // ------------------------------------------------------------ on the display
        // A round hole with a thin cross in a black square.
        static Texture2D Arms29ScopeTexture(){
            const int size=512;
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float dx=x-size*.5f+.5f,dy=y-size*.5f+.5f,d=Mathf.Sqrt(dx*dx+dy*dy);
                float a=Mathf.Clamp01(d-size*.48f);
                if(Mathf.Abs(dx)<1||Mathf.Abs(dy)<1)a=Mathf.Max(a,.9f);
                pixels[y*size+x]=new Color32(0,0,0,(byte)(a*255));
            }
            var t=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Arms29 scope",wrapMode=TextureWrapMode.Clamp};
            t.SetPixels32(pixels);t.Apply(false,true);
            return t;
        }
#if AMHERST_TESTS
        bool arms30NoScope;
#endif
        void Arms29Sight(){
            if(!Guns27Out||wheelOpen70||Move10Busy)return;
            ref readonly var r=ref Arms29.Rows[arms29Held];
#if AMHERST_TESTS
            if(r.scope&&arms30NoScope)return;       // so that the body can be looked at
#endif
            if(Arms29Scoped){
                if(!arms29Scope)arms29Scope=Arms29ScopeTexture();
                float left=(W-H)*.5f;
                Fill(0,0,left+1,H,Color.black);Fill(W-left-1,0,left+1,H,Color.black);
                Fill(left,0,H,H,Color.white,arms29Scope);
                CrossSight70(true);
                return;
            }
            CrossSight70(false);
        }
        string arms29HudText="";
        int arms29HudRow=-1,arms29HudMag=-1,arms29HudRounds=-1;bool arms29HudReload;
        // The weapon line under the health bar.
        void Arms29Hud(float x,float y){
            Arms29Sight();
            if(!Arms29Any)return;
            int row=arms29Held!=0?arms29Held:Arms29Holdable(arms29Recent)?arms29Recent:0;
            for(int i=1;row==0&&i<Arms29.Count;i++)if(Arms29Holdable(i))row=i;
            if(row==0)return;
            bool drawn=arms29Held!=0,gun=row>=Arms29.FirstGun,reload=gun&&drawn&&guns27Reload>0;
            if(arms29HudRow!=row||arms29HudMag!=arms29Mag[row]||arms29HudRounds!=arms29Rounds[row]||arms29HudReload!=reload){
                arms29HudRow=row;arms29HudMag=arms29Mag[row];arms29HudRounds=arms29Rounds[row];arms29HudReload=reload;
                string name=Arms29.Rows[row].hud;
                arms29HudText=!gun?name:reload?name+"  RELOADING":$"{name}  {arms29Mag[row]} | {arms29Rounds[row]-arms29Mag[row]}";
            }
            Text(arms29HudText,x+10,y,150,14,arms29HudText.Length>18?9:10,drawn?Gold:Muted,bold);
            Right(Pad16.Text("{Draw} HOLD"),x+100,y,88,14,arms29HudText.Length>18?9:10,Muted,bold);
        }
    }
}
