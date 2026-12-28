using UnityEngine;

// How what is in the hand looks and is held, the gun's sounds, and its line on the screen.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Model space, in meters from the grip. Positive Z runs out the barrel.
        static readonly Vector3[] muzzle70={default,default,default,default,default,default,default,
            new(0,.053f,.133f),new(0,.055f,.235f),new(0,.033f,.852f),new(0,.073f,.839f),new(0,.092f,.447f)};
        static readonly Vector3[] chamber70={default,default,default,default,default,default,default,
            new(0,.053f,.025f),new(0,.055f,.068f),new(0,.033f,.142f),new(0,.073f,.120f),new(0,.092f,.120f)};
        int poseRow70;

        readonly Street20Props arms29Props=new();
        readonly AudioClip[] arms29ShotClips=new AudioClip[Arms29.Count];
        Texture2D arms29Scope;
        float arms29Aimed,arms29Run;
        Matrix4x4 arms29Pose=Matrix4x4.identity;

        void Arms29Put(Street20Props into,int row,Matrix4x4 at,float work,bool far){
            // Only world pickups can change level. In-hand pieces keep their articulation.
            Vector3 origin=at.GetColumn(3);
            float d2=lens?(origin-lens.transform.position).sqrMagnitude:0;
            int level=into==arms29Props||work>0?0:far||d2>144?2:d2>16?1:0;
            Wheels32Put(into,row,at,work,level);
        }

        // One report for each gun: heavier ones lower and longer. The pistol keeps its own.
        AudioClip Arms29Shot(int row){
            if(row==7)return guns27ShotClip;
            var clip=arms29ShotClips[row];
            if(clip)return clip;
            return arms29ShotClips[row]=row switch{
                8=>Guns27MakeShot(.75f,.6f,1),
                9=>Guns27MakeShot(.55f,.8f,.8f),
                10=>Guns27MakeShot(.65f,1,1.3f),
                _=>Guns27MakeShot(1.15f,.25f,1)
            };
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
            new(new(0,-6,-42.5f),14,Vector3.up),
            new(new(-11.33f,20,-7.33f),9,new(-.17f,.90f,-.11f)),
            new(default,7,Vector3.forward),
            new(new(0,0,-17),13,Vector3.up),
            new(default,12,Vector3.up),
            new(new(0,442,0),11,Vector3.right)
        };

        static Vector3 Across77(BodySide h)=>(h.digits[1,0].position-h.digits[4,0].position).normalized;
        static Vector3 Along77(BodySide h)=>Vector3.ProjectOnPlane(h.digits[2,0].position-h.wrist.position,Across77(h));
        static Vector3 Center77(BodySide h,float radius){
            var axis=Across77(h);
            var along=Along77(h);
            var normal=Vector3.Cross(along.normalized,axis)*h.sign;
            var mid=(h.digits[1,0].position+h.digits[4,0].position)*.5f;
            return h.wrist.position+along*1.09f+normal*(radius+along.magnitude*.31f)+Vector3.Project(mid-h.wrist.position,axis);
        }
        static float Thickness77(int i)=>i==0?.22f:i==4?.17f:i==1?.082f:.135f;
        static float Skin77(BodySide h,int i)=>Along77(h).magnitude*Thickness77(i);
        static Vector3 Pad77(BodySide h,int i){
            var tip=h.digits[i,2];
            return tip.position+tip.TransformDirection(h.distal77[i])*Along77(h).magnitude*(i==0?.19f:.145f);
        }
        // Each segment approaches the tangent. The last one ends on the padded cylinder.
        static void Close77(BodySide hand,Vector3 centerWorld,Vector3 axisWorld,float radiusWorld,
            float weight=1,Vector3 forward=default,Vector3 trigger=default,float aim=0,float flare=0){
            var axis=axisWorld.normalized;
            float size=Along77(hand).magnitude;
            var palm=Vector3.Cross(Along77(hand).normalized,axis)*hand.sign;
            for(int i=0;i<5;i++){
                float skin=size*Thickness77(i);
                float contact=radiusWorld+skin+(i==4?flare:0)+(i==0&&radiusWorld<size*.19f?size*.04f:0);
                if(i==1&&forward!=default){
                    // Leave the index beside the guard until the sights come up.
                    var root=hand.digits[1,0];var middle=hand.digits[1,1];var tip=hand.digits[1,2];
                    var guard=(forward+palm*.17f).normalized;
                    float length=Vector3.Distance(root.position,middle.position)+Vector3.Distance(middle.position,tip.position);
                    var goal=trigger-palm*skin;
                    var curl=(forward*.45f+palm).normalized;
                    var hinge=Vector3.Lerp(root.position+guard*length,goal-curl*(size*.145f),aim);
                    Reach(root,middle,tip,hinge,-palm);
                    var toward=Vector3.Slerp(guard,(goal-tip.position).normalized,aim);
                    tip.rotation=Quaternion.FromToRotation(tip.TransformDirection(hand.distal77[i]),toward)*tip.rotation;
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
            float weight=1,Vector3 forward=default,Vector3 trigger=default,float aim=0,float flare=0){
            if(weight<=0)return;
            var wrist=hand.wrist;
            var a=hand.upper.localRotation;var b=hand.lower.localRotation;var c=wrist.localRotation;
            var frame=Quaternion.LookRotation(Across77(hand),Along77(hand));
            var delta=Quaternion.LookRotation(axis,along)*Quaternion.Inverse(frame);
            var rotation=delta*wrist.rotation;
            var offset=delta*(Center77(hand,radius)-wrist.position);
            var goal=center-offset;
            var root=hand.upper.position;
            float limit=((hand.lower.position-root).magnitude+(wrist.position-hand.lower.position).magnitude)*.975f;
            goal=root+Vector3.ClampMagnitude(goal-root,limit);
            Reach(hand.upper,hand.lower,wrist,goal,elbow);
            // Let the elbow swing out before the wrist folds back.
            var knuckles=rotation*wrist.InverseTransformDirection(hand.digits[2,0].position-wrist.position);
            float bend=Vector3.Angle(wrist.position-hand.lower.position,knuckles);
            if(bend>48){
                var pole=Vector3.Slerp(elbow.normalized,-knuckles.normalized,Mathf.SmoothStep(0,1,(bend-48)/15));
                Reach(hand.upper,hand.lower,wrist,goal,pole);
            }
            var fore=(wrist.position-hand.lower.position).normalized;
            var twist=rotation*Quaternion.Inverse(wrist.rotation);
            var v=Vector3.Project(new Vector3(twist.x,twist.y,twist.z),fore);
            var roll=new Quaternion(v.x,v.y,v.z,twist.w).normalized;
            hand.lower.rotation=Quaternion.Slerp(Quaternion.identity,roll,.55f)*hand.lower.rotation;
            wrist.rotation=rotation;
            Close77(hand,Center77(hand,radius),axis,radius,weight,forward,trigger,aim,flare);
            if(weight>=1)return;
            hand.upper.localRotation=Quaternion.Slerp(a,hand.upper.localRotation,weight);
            hand.lower.localRotation=Quaternion.Slerp(b,hand.lower.localRotation,weight);
            wrist.localRotation=Quaternion.Slerp(c,wrist.localRotation,weight);
        }
        static Matrix4x4 Attach77(CastRig rig,int row){
            ref readonly var g=ref grips77[row];
            var h=rig.right;float scale=rig.WorldSize;
            var axis=Across77(h);
            var center=Center77(h,g.radius77*scale);
            var turn=Quaternion.LookRotation(axis,-Along77(h));
            Close77(h,center,axis,g.radius77*scale);
            return Matrix4x4.TRS(center-turn*g.right77*scale,turn,Vector3.one*scale);
        }

        // Pull the carry back into the overlap of the two arms' reach.
        static Vector3 SupportCorrection77(BodySide h,Vector3 center,Vector3 axis,Vector3 along,float radius){
            var delta=Quaternion.LookRotation(axis,along)*Quaternion.Inverse(Quaternion.LookRotation(Across77(h),Along77(h)));
            var line=center-delta*(Center77(h,radius)-h.wrist.position)-h.upper.position;
            float reach=(Vector3.Distance(h.lower.position,h.upper.position)+Vector3.Distance(h.wrist.position,h.lower.position))*.975f;
            return Vector3.ClampMagnitude(line,reach)-line;
        }
        float draw77;
        Vector3 previousGrip77;
        CastRig previousRig77;
        bool BodyVisible77=>Arms29InHand||draw77>0||Shelter28Hands||up14||Events16Host.Live?.Guns27HandsFull==true;
        // Solve the main arm first. At full reach the prop stays with the hand.
        Matrix4x4 Hold77(CastRig rig,int row,Vector3 center,Quaternion turn,Vector3 along,float release,
            float aimed=0,float reload=0){
            ref readonly var g=ref grips77[row];
            bool gun=row>=7,longGun=row>8;
            float scale=rig.WorldSize;
            var right=rig.body.right;var up=Vector3.up;
            var arm=rig.right;
            if(rig==activePerson&&draw77<1){
                float ready=Mathf.SmoothStep(0,1,draw77);
                var belt=rig.pelvis.position+(right*.29f+rig.body.forward*.13f)*scale;
                center=Vector3.Lerp(belt,center,ready);
                release=Mathf.Max(release,1-ready);
            }
            var forward=turn*Vector3.forward;
            var axis=turn*g.axis77;
            float radius=g.radius77*scale;
            Vector3 local=g.left77;
            var direction=longGun?turn*Vector3.right:gun?forward:along;
            var supportAxis=longGun?forward:axis;
            float second=g.leftRadius77;
            var support=rig.left;
            if(g.leftRadius77>0&&release<1){
                if(reload>0){
                    float away=Mathf.SmoothStep(0,1,Mathf.Min(reload,1-reload)*5);
                    float open=Mathf.Clamp01((Mathf.Min(reload,1-reload)-.1f)*10);
                    var target=row switch{
                        7=>g.right77-g.axis77*.082f,
                        8=>Arms29Moved(row,"Cylinder",open).MultiplyPoint3x4(chamber70[row]),
                        9=>Arms29Moved(row,"Barrels",open).MultiplyPoint3x4(chamber70[row]),
                        11=>Arms29Moved(row,"Magazine",open).MultiplyPoint3x4(new Vector3(0,-.085f,.12f)),
                        _=>chamber70[row]
                    };
                    local=Vector3.Lerp(local,target,away);
                    second=Mathf.Lerp(second,.017f,away);
                    if(row==11){
                        supportAxis=Vector3.Slerp(forward,turn*Vector3.up,away);
                        direction=Vector3.Slerp(direction,forward,away);
                    }
                }
                var left=center+turn*(local-g.right77)*scale;
                Arms29Collar(rig,support,left-support.upper.position,20*(1-release));
                center+=SupportCorrection77(support,left,supportAxis,direction,second*scale)*(1-release);
            }
            if(rig==activePerson){
                var localGrip=rig.body.InverseTransformPoint(center);
                if(previousRig77==rig)
                    localGrip=Vector3.MoveTowards(previousGrip77,localGrip,3.15f*Time.deltaTime);
                previousGrip77=localGrip;previousRig77=rig;
                center=rig.body.TransformPoint(localGrip);
            }
            Grip77(arm,center,right*1.25f-up,along,axis,radius,1,gun?forward:default,
                center+turn*(g.trigger77-g.right77)*scale,aimed,g.flare77*scale);
            var origin=Center77(arm,radius)-turn*g.right77*scale;
            if(g.leftRadius77>0&&release<1)
                Grip77(support,origin+turn*local*scale,-right-up*1.3f,direction,supportAxis,second*scale,1-release);
            return Matrix4x4.TRS(origin,turn,Vector3.one*scale);
        }
        Matrix4x4 Arms29HoldLong(CastRig rig,int row,Vector3 aim,float aimed,float run,float reload,float kick)=>
            Gun77(rig,row,aim,aimed,run,reload,kick);
        Matrix4x4 Arms29HoldShort(CastRig rig,int row,Vector3 aim,float reload,float aimed,float kick,float run=0)=>
            Gun77(rig,row,aim,aimed,run,reload,kick);
        Matrix4x4 Gun77(CastRig rig,int row,Vector3 aim,float aimed,float run,float reload,float kick){
            ref readonly var g=ref grips77[row];
            var r=rig.body.right;var f=rig.body.forward;var u=Vector3.up;
            float scale=rig.WorldSize;
            bool stock=row>8;
            if(aimed>0){
                var head=rig.head.rotation;
                rig.spine.rotation=Quaternion.AngleAxis((stock?30:13)*aimed,u)*rig.spine.rotation;
                rig.head.rotation=Quaternion.AngleAxis((stock?11:4)*aimed,r)*head;
                Arms29Collar(rig,rig.right,f+u,11*aimed);
            }
            var pocket=rig.right.upper.position+(aim*.053f-r*.042f+u*.028f)*scale;
            var raised=Quaternion.LookRotation(aim,u);
            var shoulder=stock?pocket+raised*(g.right77-g.butt77)*scale:
                (rig.right.upper.position+rig.left.upper.position)*.5f+(aim*.50f+u*.065f)*scale;
            var low=rig.pelvis.position+(r*(stock?.115f:.07f)+f*.33f+u*.185f)*scale;
            var carry=Quaternion.LookRotation(f-u*(stock?.42f:.67f)-r*(stock?.31f:.04f),u);
            var turn=Quaternion.Slerp(carry,raised,aimed);
            var center=Vector3.Lerp(low,shoulder,aimed);
            if(rig==activePerson&&onFootView){
                var cam=lens.transform;
                float depth=stock?-g.butt77.z+.015f:.45f;
                float height=Mathf.Min(depth*.38f,muzzle70[row].y-g.right77.y+.035f);
                var eye=Vector3.Lerp(new Vector3(.108f,-.126f,stock?.33f:.41f),new Vector3(0,-height,depth),aimed);
                center=cam.position+cam.rotation*eye*scale;
                turn=cam.rotation;
            }
            ref readonly var spec=ref Arms29.Rows[row];
            center-=turn*Vector3.forward*(spec.kickCm*.01f*kick*scale);
            turn*=Quaternion.Euler(-spec.kick*kick,0,30*Mathf.Clamp01(Mathf.Min(reload,1-reload)*5));
            var along=turn*Vector3.forward;
            return Hold77(rig,row,center,turn,along,run,aimed,reload);
        }
        Matrix4x4 Arms29HoldTool(CastRig rig,int row,float t,float run=0){
            ref readonly var g=ref grips77[row];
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
                var a=rig.left.thigh.rotation;var b=rig.right.thigh.rotation;var head=rig.head.rotation;
                rig.pelvis.rotation=Quaternion.AngleAxis(twist*.3f,u)*rig.pelvis.rotation;
                rig.left.thigh.rotation=a;rig.right.thigh.rotation=b;
                rig.spine.rotation=Quaternion.AngleAxis(twist*.7f,u)*rig.spine.rotation;
                rig.head.rotation=head;
            }
            var chest=(rig.right.upper.position+rig.left.upper.position)*.5f;
            var low=rig.pelvis.position+(two?r*.13f+f*.33f+u*.105f:r*.32f+f*.12f-u*.025f)*scale;
            var ready=two?(-r*.62f+f*.48f+u*.54f).normalized:(f-u*.52f).normalized;
            var high=chest+(r*.19f+f*.235f+u*.015f)*scale;
            var impact=chest+(f*.445f-u*.15f)*scale;
            var end=chest+(f*.30f-r*.175f-u*.28f)*scale;
            var center=Vector3.Lerp(low,Vector3.Lerp(Vector3.Lerp(high,impact,strike),end,follow),weight);
            var raised=(u-f*.26f+r*.1f).normalized;
            var cut=Vector3.Slerp(raised,(f-r*.18f+u*.12f).normalized,strike);
            var axis=Vector3.Slerp(ready,Vector3.Slerp(cut,(-r+f*.43f-u*.35f).normalized,follow),weight);
            if(rig==activePerson&&onFootView){
                var cam=lens.transform;
                var view=Vector3.Lerp(new Vector3(.145f,-.142f,.40f),new Vector3(.04f,-.105f,.48f),weight*strike);
                center=cam.position+cam.rotation*view*scale;
                axis=cam.rotation*Vector3.Slerp(new Vector3(-.36f,.83f,.43f).normalized,
                    new Vector3(-.36f,.16f,.92f).normalized,weight*strike);
                r=cam.right;
            }
            var along=Vector3.Cross(r,axis).normalized;
            var turn=Quaternion.LookRotation(axis,-along);
            Arms29Collar(rig,rig.right,center-rig.right.upper.position,12*weight);
            return Hold77(rig,row,center,turn,along,run*(1-weight));
        }

        void Arms29HandLate(float dt){
            int row=arms29Held;
            bool live=!Board18Busy&&Feet13&&!Move10Limp&&walker!=null&&walker.gameObject.activeSelf&&activePerson!=null;
            if(live&&onFootView&&BodyVisible77){
                knife20NoHead=activePerson.head;
                knife20NoHead.localScale=Vector3.one*.001f;
            }
            bool held=live&&row>0&&Arms29Owns(row);
            bool stow=live&&row==0&&poseRow70>0&&Arms29Owns(poseRow70)&&!Guns27HandsFull&&!up14&&!Shelter28Hands;
            if(stow)row=poseRow70;
            if(held&&row!=poseRow70)draw77=0;
            draw77=held||stow?Mathf.MoveTowards(draw77,held?1:0,dt*5):0;
            if(held||stow&&draw77>0){
                bool gun=row>=Arms29.FirstGun;
                arms29Aimed=Mathf.MoveTowards(arms29Aimed,gun&&(guns27Aiming||arms29Kick>0)?1:0,dt*6);
                arms29Run=Mathf.MoveTowards(arms29Run,!held||Move10Busy||guns27Speed>2.8f&&!guns27Aiming?1:0,dt*5);
                float reload=gun&&guns27Reload>0?1-Mathf.Clamp01(guns27Reload/Arms29.Rows[row].reload):0;
                if(dt>0||poseRow70!=row){
                    var aim=walker.forward;
                    if(guns27Aiming)aim=shotCamera?Quaternion.Euler(-Mathf.Clamp(pitch*Guns27PitchDeg+Guns27LevelDeg,-Guns27PitchMost,Guns27PitchMost),yaw*Mathf.Rad2Deg,0)*Vector3.forward:lens.transform.forward;
                    float swing=street13Swing>=0?Mathf.Clamp01(street13Swing/(row==1?Knife20SlashTime:Arms29SwingTime)):-1;
                    arms29Pose=gun?Gun77(activePerson,row,aim,arms29Aimed,arms29Run,reload,arms29Kick):
                        Arms29HoldTool(activePerson,row,swing,arms29Run);
                    poseRow70=row;
                }
                Arms29Put(arms29Props,row,arms29Pose,reload,false);
            }else{arms29Aimed=arms29Run=0;poseRow70=0;previousRig77=null;}
            if(arms29Held>=Arms29.FirstGun)CasesLate70(arms29Held);
            arms29Props.Finish();
        }
        partial void Arms29HandDispose(){
            arms29Props.Dispose();
            for(int i=0;i<Arms29.Count;i++){
                if(arms29ShotClips[i])Destroy(arms29ShotClips[i]);
            }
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
