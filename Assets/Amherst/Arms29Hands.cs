using System.Collections.Generic;
using UnityEngine;

// How what is in the hand looks and is held, the gun's sounds, and its line on the screen.
// The models of the art package come through Arms29ArtPut; where that puts nothing, the plain
// shapes below stand in, with the same origin (the right hand), length along +Z and points.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // By row, in metres from the right hand: where the left hand goes (z 0: one hand only),
        // the muzzle or head, the line of sight, and the butt of a long gun.
        static readonly Vector3[] arms29Left={default,default,new(0,0,-.10f),default,new(0,.004f,-.10f),new(0,-.004f,-.09f),new(0,0,-.23f),
            default,new(-.006f,-.019f,.008f),new(0,.005f,.253f),new(0,.034f,.255f),new(0,.056f,.295f)};
        static readonly float[] arms29Tip={0,0,.67f,.269f,.457f,.551f,.534f,.133f,.235f,.852f,.839f,.447f};
        static readonly float[] arms29Butt={0,0,0,0,0,0,0,0,0,-.30f,-.30f,-.36f};

        readonly Street20Props arms29Props=new();
        readonly Mesh[] arms29Plain=new Mesh[Arms29.Count];
        readonly AudioClip[] arms29ShotClips=new AudioClip[Arms29.Count];
        Texture2D arms29Scope;
        float arms29Aimed,arms29Run;
        Matrix4x4 arms29Pose=Matrix4x4.identity;

        void Arms29Put(Street20Props into,int row,Matrix4x4 at,float work,bool far){
            int before=into.Pending;
            Arms29ArtPut(into,row,at,work,far);
            if(into.Pending!=before)return;
            if(row==7){into.Put(guns27Mesh,guns27Steel,at,guns27Grip,cast:true);return;}
            if(row==1){into.Put(knife20Mesh,knife20Steel,at,knife20Brass,cast:true);return;}
            if(row<=0||row>=Arms29.Count)return;
            var mesh=arms29Plain[row];
            if(!mesh)mesh=arms29Plain[row]=Arms29Shape(row);
            into.Put(mesh,guns27Steel,at,street13Wood,cast:true);
        }
        // Boxes only. Submesh 0: steel. 1: wood.
        static Mesh Arms29Shape(int row){
            var v=new List<Vector3>();var steel=new List<int>();var wood=new List<int>();
            void Box(List<int> into,float x,float y0,float y1,float z0,float z1)=>Knife20Box(v,into,new Vector3(-x,y0,z0),new Vector3(x,y1,z1));
            switch(row){
                case 2:Box(wood,.025f,-.025f,.025f,-.19f,-.165f);Box(wood,.014f,-.014f,.014f,-.165f,.25f);Box(wood,.031f,-.031f,.031f,.25f,.67f);break;
                case 3:Box(wood,.012f,-.016f,.016f,-.07f,.255f);Box(steel,.018f,-.10f,.055f,.25f,.29f);break;
                case 4:Box(steel,.01f,-.01f,.01f,-.15f,.457f);Box(steel,.01f,-.10f,.01f,.437f,.457f);Box(steel,.01f,-.045f,-.01f,-.15f,-.13f);break;
                case 5:Box(wood,.015f,-.018f,.018f,-.14f,.551f);Box(steel,.014f,-.151f,.04f,.47f,.58f);break;
                case 6:Box(wood,.018f,-.02f,.02f,-.30f,.49f);Box(steel,.055f,-.14f,.063f,.48f,.58f);break;
                case 8:Box(steel,.008f,.046f,.064f,.09f,.235f);Box(steel,.017f,.027f,.062f,.045f,.09f);Box(steel,.01f,.02f,.068f,-.022f,.045f);
                    Box(steel,.003f,.064f,.079f,.215f,.228f);Box(wood,.015f,-.07f,.028f,-.05f,-.005f);break;
                case 9:Box(steel,.031f,.018f,.048f,.10f,.852f);Box(steel,.026f,-.008f,.05f,-.02f,.12f);Box(wood,.03f,-.012f,.018f,.18f,.38f);
                    Box(wood,.02f,-.035f,.028f,-.06f,-.02f);Box(wood,.022f,-.08f,.028f,-.30f,-.06f);break;
                case 10:Box(steel,.009f,.064f,.082f,.10f,.839f);Box(wood,.022f,.018f,.064f,-.03f,.50f);Box(wood,.022f,-.08f,.048f,-.30f,-.03f);
                    Box(steel,.016f,.10f,.134f,-.06f,.14f);Box(steel,.008f,.08f,.10f,0,.03f);Box(steel,.008f,.08f,.10f,.10f,.13f);break;
                case 11:Box(steel,.022f,.07f,.112f,-.14f,.30f);Box(steel,.01f,.082f,.102f,.30f,.447f);Box(steel,.012f,-.09f,.07f,.10f,.14f);
                    Box(steel,.004f,.112f,.125f,-.13f,-.115f);Box(wood,.014f,-.045f,.07f,-.03f,.02f);Box(wood,.019f,.02f,.095f,-.36f,-.14f);
                    Box(wood,.02f,.04f,.07f,.24f,.36f);break;
            }
            // Flat faces: every corner of a triangle its own.
            var split=new List<Vector3>();var a=new List<int>();var b=new List<int>();
            foreach(int i in steel){a.Add(split.Count);split.Add(v[i]);}
            foreach(int i in wood){b.Add(split.Count);split.Add(v[i]);}
            var m=new Mesh{name="Arms29 "+Arms29.Rows[row].name,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            m.SetVertices(split);m.subMeshCount=2;m.SetTriangles(a,0);m.SetTriangles(b,1);
            m.RecalculateNormals();m.RecalculateBounds();
            return m;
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
        static void Arms29Curl(BodySide hand,int first,float degrees){
            var index=hand.digits[1,0];var little=hand.digits[4,0];
            if(index==null||little==null||(index.position-little.position).sqrMagnitude<1e-6f)return;
            var across=(index.position-little.position).normalized;
            for(int i=first;i<=4;i++){
                var curl=Quaternion.AngleAxis(degrees,across);
                for(int j=0;j<=2;j++){var joint=hand.digits[i,j];if(joint!=null)joint.rotation=curl*joint.rotation;}
            }
        }
        // A long gun: first its place, then both hands to it.
        Matrix4x4 Arms29HoldLong(CastRig rig,int row,Vector3 aim,float aimed,float run,float reload){
            var body=rig.body;Vector3 up=Vector3.up,right=body.right,forward=body.forward;
            float scale=rig.WorldSize;
            if(aimed>0){
                var head=rig.head.rotation;
                rig.spine.rotation=Quaternion.AngleAxis(32*aimed,up)*rig.spine.rotation;
                rig.head.rotation=Quaternion.AngleAxis(12*aimed,right)*head;
            }
            var pocket=rig.right.upper.position+(aim*.05f-right*.04f+up*.03f)*scale;
            var sighted=Quaternion.LookRotation(aim,up);
            var shoulder=pocket-sighted*new Vector3(0,0,arms29Butt[row])*scale;
            var hip=rig.pelvis.position+(right*.14f+forward*.20f+up*.10f)*scale;
            var walk=(forward*.45f-up*.55f-right*.70f).normalized;
            var sprint=(forward*.40f+up*.60f-right*.69f).normalized;
            var carried=Quaternion.LookRotation(Vector3.Slerp(walk,sprint,run),up);
            var at=Vector3.Lerp(hip,shoulder,aimed);
            var turn=Quaternion.Slerp(carried,sighted,aimed);
            ref readonly var r=ref Arms29.Rows[row];
            float kick=arms29Kick;
            if(kick>0){at-=turn*Vector3.forward*(r.kickCm*.01f*kick);turn*=Quaternion.Euler(-r.kick*kick,0,0);}
            var ahead=turn*Vector3.forward;var top=turn*Vector3.up;var side=turn*Vector3.right;
            Arms29Grip(rig.right,at+side*(.012f*scale),right-up*1.2f,ahead-top*.35f,top);
            var left=at+turn*(arms29Left[row]*scale);
            // The work of reloading: under the gun or at the breech, and back.
            if(reload>0){
                float away=Mathf.Clamp01(Mathf.Min(reload,1-reload)*5);
                var work=at+turn*(new Vector3(0,row==11?-.14f:.01f,row==11?.12f:.11f)*scale);
                left=Vector3.Lerp(left,work,away);
            }
            var arm=rig.left;
            float most=((arm.lower.position-arm.upper.position).magnitude+(arm.wrist.position-arm.lower.position).magnitude)*.97f;
            for(int i=0;i<12&&(left-arm.upper.position).magnitude>most;i++)left-=turn*Vector3.forward*.01f;
            // Under the fore-end, palm up, the fingers round to the far side.
            Arms29Grip(arm,left-top*(.025f*scale),-right-up*1.2f,side+ahead*.5f,ahead);
            if(!Valley.Paused){Arms29Curl(rig.right,2,-48);Arms29Curl(arm,1,30);}
            return Matrix4x4.TRS(at,turn,Vector3.one*scale);
        }

        // After the bodies are posed (Guns27Late). The pistol and the knife draw themselves.
        void Arms29HandLate(float dt){
            int row=arms29Held;
            bool mine=row>=2&&row!=7&&Arms29Owns(row)&&Feet13&&!Move10Limp&&walker!=null&&walker.gameObject.activeSelf&&activePerson!=null;
            if(mine){
                bool gun=row>=Arms29.FirstGun;
                arms29Aimed=Mathf.MoveTowards(arms29Aimed,guns27Aiming?1:0,dt*6);
                arms29Run=Mathf.MoveTowards(arms29Run,guns27Speed>2.8f&&!guns27Aiming?1:0,dt*4);
                if(dt>0){
                    var aim=walker.forward;
                    if(guns27Aiming)aim=Quaternion.LookRotation(aim,Vector3.up)*Quaternion.Euler(-Mathf.Clamp(pitch*Guns27PitchDeg+Guns27LevelDeg,-Guns27PitchMost,Guns27PitchMost),0,0)*Vector3.forward;
                    float reload=gun&&guns27Reload>0?1-Mathf.Clamp01(guns27Reload/Arms29.Rows[row].reload):0;
                    if(onFootView)arms29Pose=Arms29Eyes(row,reload);
                    else if(gun&&row!=8)arms29Pose=Arms29HoldLong(activePerson,row,aim,arms29Aimed,arms29Run,reload);
                    else if(gun)arms29Pose=Arms29HoldShort(activePerson,row,aim,reload);
                    else arms29Pose=Arms29HoldTool(activePerson,row);
                }
                Arms29Put(arms29Props,row,arms29Pose,guns27Reload>0?1-Mathf.Clamp01(guns27Reload/Mathf.Max(.1f,Arms29.Rows[row].reload)):0,false);
            }else arms29Aimed=arms29Run=0;
            arms29Props.Finish();
        }
        // The revolver: both hands together, as the pistol; low beside the leg when not aimed.
        Matrix4x4 Arms29HoldShort(CastRig rig,int row,Vector3 aim,float reload){
            if(guns27Aiming||reload>0)Guns27Pose(rig,aim);
            else aim=(rig.body.forward*.55f-Vector3.up*.83f).normalized;
            float kick=arms29Kick;
            if(kick>0)aim=Quaternion.AngleAxis(-Arms29.Rows[row].kick*kick,rig.body.right)*aim;
            bool both=guns27Aiming||reload>0;
            if(both&&!Valley.Paused)Arms29TwoHands(rig,aim);
            var palm=Arms29Palm(rig.right);
            if(!Valley.Paused){Arms29Curl(rig.right,2,-48);if(both)Arms29Curl(rig.left,1,30);}
            return Matrix4x4.TRS(palm-Vector3.up*.01f+aim*.015f,Quaternion.LookRotation(aim,Vector3.up),Vector3.one);
        }
        // Low in the right hand; in a swing along the forearm, and the long ones with both.
        Matrix4x4 Arms29HoldTool(CastRig rig,int row){
            var body=rig.body;
            var hand=rig.right;
            var fore=(hand.wrist.position-hand.lower.position).normalized;
            bool swinging=street13Swing>=0;
            // In a swing the shaft stands at an angle to the forearm, as in a fist round it.
            var axis=(swinging?fore+Vector3.up*.8f+body.forward*.25f:body.forward*.8f-Vector3.up*.45f).normalized;
            var along=Vector3.ProjectOnPlane(fore,axis);
            if(along.sqrMagnitude<.09f)along=Vector3.ProjectOnPlane(body.forward-Vector3.up,axis);
            Arms29Turn(hand,along,axis);
            var palm=Arms29Palm(hand);
            var turn=Quaternion.LookRotation(axis,Vector3.up);
            if(swinging&&arms29Left[row].z<0){
                var other=palm+turn*(arms29Left[row]*rig.WorldSize);
                Arms29Grip(rig.left,other,-body.right-Vector3.up,Vector3.ProjectOnPlane(other-rig.left.upper.position,axis),axis);
                if(!Valley.Paused)Arms29Curl(rig.left,1,40);
            }
            if(!Valley.Paused)Arms29Curl(hand,1,-48);
            return Matrix4x4.TRS(palm,turn,Vector3.one*rig.WorldSize);
        }
        // Seen from the eyes: the weapon placed from the lens, the hands brought to it.
        Matrix4x4 Arms29Eyes(int row,float reload){
            var cam=lens.transform;var rig=activePerson;
            knife20NoHead=rig.head;knife20NoHead.localScale=Vector3.one*.001f;
            var turn=cam.rotation;
            bool gun=row>=Arms29.FirstGun;
            var at=cam.TransformPoint(PlayerSize*new Vector3(.17f,-.22f,.42f));
            if(gun&&guns27Aiming){
                float sight=row==8?.079f:row==9?.065f:row==10?.117f:.122f;
                at=cam.position+cam.forward*(.28f-arms29Butt[row]*.4f)-cam.up*(sight+.02f);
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
                if(row==8){
                    if(guns27Aiming||reload>0)Arms29Grip(rig.left,at-side*.03f-top*.015f,otherElbow,ahead+side*.3f,top);
                }else Arms29Grip(rig.left,at+turn*(arms29Left[row]*PlayerSize)-top*.025f,otherElbow,side+ahead*.5f,ahead);
            }else{
                // The shaft stands up out of the fist.
                Arms29Grip(rig.right,at,elbow,Vector3.ProjectOnPlane(cam.forward,ahead),ahead);
                if(arms29Left[row]!=default&&street13Swing>=0)
                    Arms29Grip(rig.left,at+turn*(arms29Left[row]*PlayerSize),otherElbow,Vector3.ProjectOnPlane(cam.forward,ahead),ahead);
            }
            if(!Valley.Paused){Arms29Curl(rig.right,gun?2:1,-48);if(gun&&row!=8||street13Swing>=0&&arms29Left[row]!=default||row==8&&guns27Aiming)Arms29Curl(rig.left,1,30);}
            return Matrix4x4.TRS(at,turn,Vector3.one*PlayerSize);
        }
        partial void Arms29HandDispose(){
            arms29Props.Dispose();
            for(int i=0;i<Arms29.Count;i++){
                if(arms29Plain[i])Destroy(arms29Plain[i]);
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
        void Arms29Sight(){
            if(!Guns27Out||guns27AimW<=.5f)return;
            ref readonly var r=ref Arms29.Rows[arms29Held];
            if(r.scope){
                if(!arms29Scope)arms29Scope=Arms29ScopeTexture();
                float left=(W-H)*.5f;
                Fill(0,0,left+1,H,Color.black);Fill(W-left-1,0,left+1,H,Color.black);
                Fill(left,0,H,H,Color.white,arms29Scope);
                return;
            }
            float cx=W*.5f,cy=H*.5f;
            Fill(cx-3,cy-3,6,6,Ink);Fill(cx-2,cy-2,4,4,Milk);
            float spread=r.spread+arms29Bloom;
            if(spread<=0)return;
            // Four strokes, as far out as the bullets really spread.
            float gap=Mathf.Max(6,Mathf.Tan(spread*Mathf.Deg2Rad)/Mathf.Tan(r.fov*.5f*Mathf.Deg2Rad)*H*.5f);
            Fill(cx-gap-6,cy-1,6,2,Milk);Fill(cx+gap,cy-1,6,2,Milk);
            Fill(cx-1,cy-gap-6,2,6,Milk);Fill(cx-1,cy+gap,2,6,Milk);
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
            if(Time.unscaledTime-arms29ChangedAt<Arms29Squares){
                // One square for each weapon owned, a gap between kinds, the present one gold.
                Text(Arms29.Rows[row].hud,x+10,y,110,14,arms29HudText.Length>18?9:10,drawn?Gold:Muted,bold);
                float at=x+188;int kind=0;
                for(int i=Arms29.Count-1;i>0;i--){
                    if(!Arms29Holdable(i))continue;
                    if(kind!=0&&Arms29.Rows[i].kind!=kind)at-=3;
                    kind=Arms29.Rows[i].kind;at-=7;
                    Fill(at,y+5,5,5,i==arms29Held?Gold:Muted);
                }
                return;
            }
            Text(arms29HudText,x+10,y,150,14,arms29HudText.Length>18?9:10,drawn?Gold:Muted,bold);
            Right(Pad16.Text(drawn?"H NEXT":"H DRAW"),x+100,y,88,14,arms29HudText.Length>18?9:10,Muted,bold);
        }
    }
}
