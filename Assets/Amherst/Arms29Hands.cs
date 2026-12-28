using UnityEngine;

// How what is in the hand looks and is held, the gun's sounds, and its line on the screen.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Model space, in meters from the grip. Positive Z runs out the barrel.
        static readonly Vector3[] arms29Left={default,default,new(0,0,-.10f),default,new(0,.004f,-.10f),new(0,-.004f,-.09f),new(0,0,-.23f),
            default,new(-.006f,-.019f,.008f),new(0,.005f,.253f),new(0,.034f,.255f),new(0,.056f,.295f)};
        static readonly Vector3[] muzzle70={default,default,default,default,default,default,default,
            new(0,.053f,.133f),new(0,.055f,.235f),new(0,.033f,.852f),new(0,.073f,.839f),new(0,.092f,.447f)};
        static readonly Vector3[] chamber70={default,default,default,default,default,default,default,
            new(0,.053f,.025f),new(0,.055f,.068f),new(0,.033f,.142f),new(0,.073f,.120f),new(0,.092f,.120f)};
        static readonly Vector3[] stock70={default,default,default,default,default,default,default,default,default,
            new(0,-.0205f,-.310f),new(0,-.0185f,-.298f),new(0,.0095f,-.362f)};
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
        // The palm to 'goal': the second round takes up what the wrist's turn moved.
        static void Arms29Grab(BodySide hand,Vector3 goal,Vector3 elbow){
            Reach(hand.upper,hand.lower,hand.wrist,goal-(Arms29Palm(hand)-hand.wrist.position),elbow);
            Reach(hand.upper,hand.lower,hand.wrist,goal-(Arms29Palm(hand)-hand.wrist.position),elbow);
        }
        // Which way the hand points: 'along' from wrist to knuckles, 'across' from the little finger to the
        // first. Without it a hand keeps the body's last pose and lies open beside the grip. The forearm
        // takes half of the roll, so the wrist does not wring.
        static void Arms29Turn(BodySide hand,Vector3 along,Vector3 across){
            var knuckle=hand.digits[2,0];var index=hand.digits[1,0];var little=hand.digits[4,0];
            if(knuckle==null||index==null||little==null)return;
            var a=knuckle.position-hand.wrist.position;var c=index.position-little.position;
            if(a.sqrMagnitude<1e-6f||c.sqrMagnitude<1e-6f||along.sqrMagnitude<1e-6f)return;
            var turn=Quaternion.LookRotation(along,across)*Quaternion.Inverse(Quaternion.LookRotation(a,c));
            var fore=(hand.wrist.position-hand.lower.position).normalized;
            var part=Vector3.Project(new Vector3(turn.x,turn.y,turn.z),fore);
            float size=Mathf.Sqrt(part.sqrMagnitude+turn.w*turn.w);
            var half=size<1e-4f?Quaternion.identity:Quaternion.Slerp(Quaternion.identity,new Quaternion(part.x/size,part.y/size,part.z/size,turn.w/size),.5f);
            var wrist=turn*hand.wrist.rotation;
            hand.lower.rotation=half*hand.lower.rotation;
            hand.wrist.rotation=wrist;
        }
        // The palm to 'goal' with the hand turned as said: turning moves the palm, so round again.
        static void Arms29Grip(BodySide hand,Vector3 goal,Vector3 elbow,Vector3 along,Vector3 across){
            Arms29Turn(hand,along,across);
            for(int i=0;i<2;i++){Arms29Grab(hand,goal,elbow);Arms29Turn(hand,along,across);}
        }
        // Both hands round one short grip, the gun pointing along 'aim': the right palm stays where the
        // arm brought it, the left closes over the fingers from the other side.
        static void Arms29TwoHands(CastRig rig,Vector3 aim){
            var right=Vector3.Cross(Vector3.up,aim).normalized;
            var up=Vector3.Cross(aim,right);
            var palm=Arms29Palm(rig.right);
            Arms29Grip(rig.right,palm,right-Vector3.up*1.2f,aim,up);
            Arms29Grip(rig.left,palm-right*.03f-up*.015f,-right-Vector3.up*1.2f,aim+right*.3f,up);
        }
        // The arms raised from where the body has them to the two-handed hold, by 'share'.
        static void Arms29Raise(CastRig rig,Vector3 aim,float share){
            if(share<=0)return;
            Quaternion a=rig.right.upper.localRotation,b=rig.right.lower.localRotation,c=rig.left.upper.localRotation,d=rig.left.lower.localRotation;
            Arms29Collar(rig,rig.right,aim,9*share);Arms29Collar(rig,rig.left,aim,9*share);
            Guns27Pose(rig,aim);
            if(share>=1)return;
            rig.right.upper.localRotation=Quaternion.Slerp(a,rig.right.upper.localRotation,share);
            rig.right.lower.localRotation=Quaternion.Slerp(b,rig.right.lower.localRotation,share);
            rig.left.upper.localRotation=Quaternion.Slerp(c,rig.left.upper.localRotation,share);
            rig.left.lower.localRotation=Quaternion.Slerp(d,rig.left.lower.localRotation,share);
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
        // Keep the supporting hand under the moving fore-end until it reaches for the breech.
        static Vector3 Support70(int row,float reload){
            var grip=arms29Left[row]-new Vector3(.018f,.028f,0);
            if(reload<=0)return grip;
            float away=Mathf.Clamp01(Mathf.Min(reload,1-reload)*5);
            var goal=row==11?new Vector3(0,-.14f,.12f):chamber70[row];
            if(row==9){
                float open=Mathf.Clamp01((Mathf.Min(reload,1-reload)-.1f)*10);
                goal=Arms29Moved(row,"Barrels",open).MultiplyPoint3x4(goal);
            }
            return Vector3.Lerp(grip,goal-new Vector3(.018f,.028f,0),away);
        }
        // A long gun: first its place, then both hands to it.
        Matrix4x4 Arms29HoldLong(CastRig rig,int row,Vector3 aim,float aimed,float run,float reload,float kick){
            var body=rig.body;Vector3 up=Vector3.up,right=body.right,forward=body.forward;
            float scale=rig.WorldSize;
            if(aimed>0){
                var head=rig.head.rotation;
                rig.spine.rotation=Quaternion.AngleAxis(32*aimed,up)*rig.spine.rotation;
                rig.head.rotation=Quaternion.AngleAxis(12*aimed,right)*head;
                Arms29Collar(rig,rig.right,forward+up,11*aimed);
                Arms29Collar(rig,rig.left,forward,13*aimed);
            }
            var pocket=rig.right.upper.position+(aim*.05f-right*.04f+up*.03f)*scale;
            var sighted=Quaternion.LookRotation(aim,up);
            var shoulder=pocket-sighted*stock70[row]*scale;
            var hip=rig.pelvis.position+(right*.14f+forward*.20f+up*.10f)*scale;
            // Muzzle down and a little across: the stock passes outside the forearm.
            var walk=(forward*.80f-up*.50f-right*.33f).normalized;
            var sprint=(forward*.40f+up*.60f-right*.69f).normalized;
            var carried=Quaternion.LookRotation(Vector3.Slerp(walk,sprint,run),up);
            hip+=(right*.08f-up*.04f)*scale*(1-run);
            var at=Vector3.Lerp(hip,shoulder,aimed);
            var turn=Quaternion.Slerp(carried,sighted,aimed);
            ref readonly var r=ref Arms29.Rows[row];
            if(kick>0){at-=turn*Vector3.forward*(r.kickCm*.01f*kick);turn*=Quaternion.Euler(-r.kick*kick,0,0);}
            var ahead=turn*Vector3.forward;var top=turn*Vector3.up;var side=turn*Vector3.right;
            var tuck=Vector3.Slerp(right*.35f-forward-up*.5f,right*.7f-up*1.5f,aimed);
            Arms29Grip(rig.right,at+side*(.012f*scale),tuck,ahead-top*.35f,top);
            var left=at+turn*(Support70(row,reload)*scale);
            var arm=rig.left;
            float most=((arm.lower.position-arm.upper.position).magnitude+(arm.wrist.position-arm.lower.position).magnitude)*.97f;
            for(int i=0;i<12&&(left-arm.upper.position).magnitude>most;i++)left-=turn*Vector3.forward*.01f;
            // Under the fore-end, palm up, the fingers round to the far side.
            Arms29Grip(arm,left,-right*.6f-up*1.4f,side+ahead*.5f,ahead);
            if(!Valley.Paused){Arms29Curl(rig.right,2,55);Arms29Curl(arm,1,52);}
            return Matrix4x4.TRS(at,turn,Vector3.one*scale);
        }

        // Local pistols and revolvers share the same grip and muzzle tracking.
        void Arms29HandLate(float dt){
            int row=arms29Held;
            bool mine=!Board18Busy&&row>=2&&Arms29Owns(row)&&Feet13&&!Move10Limp&&walker!=null&&walker.gameObject.activeSelf&&activePerson!=null;
            if(mine){
                bool gun=row>=Arms29.FirstGun;
                // A hip shot must lift the barrel before the flash.
                arms29Aimed=gun&&arms29Kick>0?1:Mathf.MoveTowards(arms29Aimed,guns27Aiming?1:0,dt*6);
                arms29Run=Mathf.MoveTowards(arms29Run,guns27Speed>2.8f&&!guns27Aiming?1:0,dt*4);
                if(dt>0||poseRow70!=row){
                    var aim=walker.forward;
                    if(guns27Aiming)aim=shotCamera?Quaternion.Euler(-Mathf.Clamp(pitch*Guns27PitchDeg+Guns27LevelDeg,-Guns27PitchMost,Guns27PitchMost),yaw*Mathf.Rad2Deg,0)*Vector3.forward:lens.transform.forward;
                    float reload=gun&&guns27Reload>0?1-Mathf.Clamp01(guns27Reload/Arms29.Rows[row].reload):0;
                    if(onFootView)arms29Pose=Arms29Eyes(row,reload);
                    else if(gun&&row>8)arms29Pose=Arms29HoldLong(activePerson,row,aim,arms29Aimed,arms29Run,reload,arms29Kick);
                    else if(gun)arms29Pose=Arms29HoldShort(activePerson,row,aim,reload,arms29Aimed,arms29Kick);
                    else arms29Pose=Arms29HoldTool(activePerson,row,street13Swing>=0?Mathf.Clamp01(street13Swing/Arms29SwingTime):-1);
                    poseRow70=row;
                }
                Arms29Put(arms29Props,row,arms29Pose,guns27Reload>0?1-Mathf.Clamp01(guns27Reload/Mathf.Max(.1f,Arms29.Rows[row].reload)):0,false);
            }else{arms29Aimed=arms29Run=0;poseRow70=0;}
            if(row>=Arms29.FirstGun)CasesLate70(row);
            arms29Props.Finish();
        }
        // Keep the grip outside the thigh on the backswing.
        Matrix4x4 Arms29HoldShort(CastRig rig,int row,Vector3 aim,float reload,float aimed,float kick){
            float share=reload>0?1:aimed;
            var low=(rig.body.forward*.55f-Vector3.up*.83f).normalized;
            Arms29Raise(rig,aim,share);
            aim=Vector3.Slerp(low,aim,share);
            if(kick>0)aim=Quaternion.AngleAxis(-Arms29.Rows[row].kick*kick,rig.body.right)*aim;
            bool both=share>.5f;
            if(!Valley.Paused){
                if(both)Arms29TwoHands(rig,aim);
                else{
                    var right=rig.body.right;
                    var goal=Arms29Palm(rig.right);
                    float gap=Vector3.Dot(goal-rig.right.thigh.position,right);
                    goal+=right*Mathf.Max(0,.125f*rig.WorldSize-gap)*(1-share);
                    Arms29Grip(rig.right,goal,right-Vector3.up,aim,Vector3.Cross(aim,right));
                }
            }
            var palm=Arms29Palm(rig.right);
            if(!Valley.Paused){Arms29Curl(rig.right,2,55);if(both)Arms29Curl(rig.left,1,45);}
            return Matrix4x4.TRS(palm+(-Vector3.up*.01f+aim*.015f)*rig.WorldSize,Quaternion.LookRotation(aim,Vector3.up),Vector3.one*rig.WorldSize);
        }
        // Low in the right hand. A swing of the long ones goes with both: up over the right shoulder, the
        // hips turned away, down across the front on the blow, out past the left hip and back.
        Matrix4x4 Arms29HoldTool(CastRig rig,int row,float t){
            var body=rig.body;
            var hand=rig.right;
            float scale=rig.WorldSize;
            bool swinging=t>=0,two=arms29Left[row].z<0;
            var fore=(hand.wrist.position-hand.lower.position).normalized;
            Vector3 f=body.forward,r=body.right,u=Vector3.up;
            var carried=(f*.8f-u*.45f).normalized;
            var axis=swinging?(fore+u*.8f+f*.25f).normalized:carried;
            Vector3 goal=default;float share=0;
            if(swinging&&two){
                float hit=Arms29.Rows[row].lands/Arms29.Rows[row].swing;
                share=Mathf.SmoothStep(0,1,t/(hit*.45f))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.8f,1,t)));
                float down=Mathf.SmoothStep(0,1,Mathf.InverseLerp(hit*.6f,hit,t));
                float past=Mathf.SmoothStep(0,1,Mathf.InverseLerp(hit,Mathf.Min(.8f,hit+.28f),t));
                float twist=Mathf.Lerp(Mathf.Lerp(38,-8,down),-42,past)*share;
                if(!Valley.Paused){
                    var thighs=(rig.left.thigh.rotation,rig.right.thigh.rotation);
                    var head=rig.head.rotation;
                    rig.pelvis.rotation=Quaternion.AngleAxis(twist*.3f,u)*rig.pelvis.rotation;
                    rig.left.thigh.rotation=thighs.Item1;rig.right.thigh.rotation=thighs.Item2;
                    rig.spine.rotation=Quaternion.AngleAxis(twist*.7f,u)*rig.spine.rotation;
                    rig.head.rotation=head;
                }
                var turned=Quaternion.AngleAxis(twist,u);
                Vector3 shoulder=hand.upper.position,chest=(hand.upper.position+rig.left.upper.position)*.5f;
                var high=shoulder+turned*(f*.04f+u*.11f+r*.02f)*scale;
                var front=chest+(f*.46f-u*.20f)*scale;
                var low=chest+(f*.18f-r*.26f-u*.40f)*scale;
                goal=Vector3.Lerp(Vector3.Lerp(high,front,down),low,past);
                var up=(turned*(-f*.75f+u*.6f+r*.25f)).normalized;
                var out_=(f*.9f-u*.2f-r*.3f).normalized;
                var after=(-r*.75f-f*.15f-u*.5f).normalized;
                axis=Vector3.Slerp(carried,Vector3.Slerp(Vector3.Slerp(up,out_,down),after,past),share).normalized;
                goal=Vector3.Lerp(Arms29Palm(hand),goal,share);
                Arms29Collar(rig,hand,goal-shoulder,12*share);
            }
            var along=Vector3.ProjectOnPlane(fore,axis);
            if(along.sqrMagnitude<.09f)along=Vector3.ProjectOnPlane(f-u,axis);
            if(share>0){
                Arms29Grip(hand,goal,r-u*.7f,Vector3.ProjectOnPlane(goal-hand.upper.position,axis),axis);
            }else Arms29Turn(hand,along,axis);
            var palm=Arms29Palm(hand);
            var turn=Quaternion.LookRotation(axis,Vector3.up);
            if(swinging&&two){
                var other=palm+turn*(arms29Left[row]*scale);
                Arms29Collar(rig,rig.left,other-rig.left.upper.position,14*share);
                Arms29Grip(rig.left,other,-r-u,Vector3.ProjectOnPlane(other-rig.left.upper.position,axis),axis);
                if(!Valley.Paused)Arms29Curl(rig.left,1,55);
            }
            if(!Valley.Paused)Arms29Curl(hand,1,55);
            return Matrix4x4.TRS(palm,turn,Vector3.one*scale);
        }
        // Seen from the eyes: the weapon placed from the lens, the hands brought to it.
        Matrix4x4 Arms29Eyes(int row,float reload){
            var cam=lens.transform;var rig=activePerson;
            knife20NoHead=rig.head;knife20NoHead.localScale=Vector3.one*.001f;
            var turn=cam.rotation;
            bool gun=row>=Arms29.FirstGun;
            var at=cam.TransformPoint(PlayerSize*new Vector3(.17f,-.22f,.42f));
            if(gun&&guns27Aiming){
                float sight=row==7?.075f:row==8?.079f:row==9?.065f:row==10?.145f:.122f;
                // A shoulder stock ends behind the lens: barrel and sight are what one sees.
                float out_=row>8?-stock70[row].z-.05f:row==7?.48f:.36f;
                at=cam.position+(cam.forward*out_-cam.up*(sight+.02f))*PlayerSize;
            }else if(!gun){
                float swing=street13Swing>=0?Mathf.Sin(Mathf.PI*Mathf.Clamp01(street13Swing/Arms29SwingTime)):0;
                turn=cam.rotation*Quaternion.Euler(-55+100*swing,-25*swing,0);
                at=cam.TransformPoint(PlayerSize*new Vector3(.22f-.2f*swing,-.3f,.4f+.15f*swing));
            }
            if(arms29Kick>0){at-=turn*Vector3.forward*(Arms29.Rows[row].kickCm*.01f*arms29Kick);turn*=Quaternion.Euler(-Arms29.Rows[row].kick*arms29Kick,0,0);}
            if(reload>0)turn*=Quaternion.Euler(0,0,35*Mathf.Clamp01(Mathf.Min(reload,1-reload)*5));
            var ahead=turn*Vector3.forward;var top=turn*Vector3.up;var side=turn*Vector3.right;
            var elbow=cam.right-cam.up*.7f;var otherElbow=-cam.right-cam.up*.7f;
            if(gun){
                Arms29Grip(rig.right,at+side*.012f,elbow,ahead-top*.35f,top);
                if(row<=8){
                    if(guns27Aiming||reload>0)Arms29Grip(rig.left,at-side*.03f-top*.015f,otherElbow,ahead+side*.3f,top);
                }else Arms29Grip(rig.left,at+turn*(Support70(row,reload)*PlayerSize),otherElbow,side+ahead*.5f,ahead);
            }else{
                // The shaft stands up out of the fist.
                Arms29Grip(rig.right,at,elbow,Vector3.ProjectOnPlane(cam.forward,ahead),ahead);
                if(arms29Left[row]!=default&&street13Swing>=0)
                    Arms29Grip(rig.left,at+turn*(arms29Left[row]*PlayerSize),otherElbow,Vector3.ProjectOnPlane(cam.forward,ahead),ahead);
            }
            if(!Valley.Paused){Arms29Curl(rig.right,gun?2:1,55);if(gun&&(row>8||guns27Aiming||reload>0)||street13Swing>=0&&arms29Left[row]!=default)Arms29Curl(rig.left,1,48);}
            return Matrix4x4.TRS(at,turn,Vector3.one*PlayerSize);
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
