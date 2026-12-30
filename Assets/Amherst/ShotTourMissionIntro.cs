using UnityEngine;
using Amherst.Activities;
#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#endif

namespace Amherst
{
    // After the pad (-200), before Homecoming samples controls and poses its camera.
    // Use the existing shot camera so streaming, drawing and the HUD see the same view.
    [DefaultExecutionOrder(-90)]
    internal sealed class ShotTourMissionIntro : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            new GameObject("Mission introductions").AddComponent<ShotTourMissionIntro>();
        }

        Homecoming owner;
#if AMHERST_TESTS
        IEnumerator Start(){
            if(!Valley.Testing||!Valley.Has("-talk32Film"))yield break;
            float deadline=Time.realtimeSinceStartup+90;
            while(!owner&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!owner){
                Debug.LogError("AMHERST talk32 film done: game missing");
                Application.Quit(3);
                yield break;
            }
            yield return owner.StartTalk32();
        }
#endif
        void Update(){
            owner=Homecoming.Game;
            if(owner)owner.IntroShotTick();
        }
        void OnDisable(){if(owner)owner.StopTalk32();}
    }

    public sealed partial class Homecoming
    {
        int introShotIndex=-1;
        internal bool InTalk36=>introShotIndex>=0||Cine132Active;
        bool HoldNotices36=>InTalk36||Hud.GameOpacity36<1;
        // A first-person player needs a body once the camera has cleared the head.
        bool ShoulderVisible36=>Cine132Active||(InTalk36||returningTalk32)&&Move10Map(lastTalk32.eye-walker.position).sqrMagnitude>.25f;
        bool introShotVisited;
        Vector2 introShotSite;
        float introShotTime,introShotLength;
        string introShotHeading;
        const float easeTalk32=.6f,wideSecondsTalk32=1.5f;
        struct ViewTalk32 {
            public Vector3 eye;
            public Quaternion turn;
            public float fov;
            public ViewTalk32(Camera camera){
                eye=camera.transform.position;turn=camera.transform.rotation;fov=camera.fieldOfView;
            }
            public ViewTalk32(Vector3 eye,Quaternion turn,float fov){
                this.eye=eye;this.turn=turn;this.fov=fov;
            }
            public ViewTalk32 Blend(ViewTalk32 to,float t){
                float w=Mathf.SmoothStep(0,1,t);
                return new ViewTalk32(Vector3.Lerp(eye,to.eye,w),Quaternion.Slerp(turn,to.turn,w),Mathf.Lerp(fov,to.fov,w));
            }
        }
        ViewTalk32 startTalk32,wideTalk32,closeTalk32,lastTalk32,outTalk32;
        bool returningTalk32;
        float exitTalk32;
        CastRig speakerTalk32;
        Props32Dress.Scalp headTalk32;

        bool AllowedTalk32=>walking&&!Bike29Riding&&!TriumphRiding&&!Lake27Mounted&&!aboard14&&!Coop16Runs&&!coop16ServerOn&&
            !guns27Aiming&&guns27AimW<=0&&!PondAiming&&!(Guns27Out&&(Actions.Held(Cmd.Aim)||Actions.Held(Cmd.PadAim)));

        // CameraRange includes parked footprints. Test thin trunks and moving traffic too.
        bool ClearTalk32(Vector3 a,Vector3 b){
            if(a==b)return true;
            var pivot=Move10Map(a);
            var line=Move10Map(b)-pivot;
            float range=line.magnitude;
            if(range>.0001f){
                var dir=line/range;
                if(town.CameraRange(pivot,dir,range)<range||Store30.CameraRange(pivot,dir,range)<range||
                   GalleryRange(pivot,dir,range,range)<range||Neighborhood.RidgeRange(pivot,dir,range,range)<range||
                   Neighborhood.EastRange(pivot,dir,range,range)<range||Screened(pivot,dir,range))return false;
            }
            float length=Vector3.Distance(a,b),best=length;
            if(length<.0001f)return true;
            var ray=(b-a)/length;
            // CameraRange lets a walker move away from a doorway. A lens has no such allowance.
            if(town.Guns27Built(a,ray,0,length)<length)return false;
            var hit=new Guns27Hit();
            return !Guns27Cars(a-Vector3.up*.32f,ray,0,length,ref best,ref hit);
        }

        static Vector3 EyesTalk32(CastRig rig){
            if(rig.left.eye&&rig.right.eye)return (rig.left.eye.position+rig.right.eye.position)*.5f;
            return rig.head.position+(Vector3.up*.075f+rig.body.forward*.09f)*rig.WorldSize;
        }

        Vector3 LightTalk32(Vector3 face){
            var light=Valley.SunDir;
            if(nightRig==null||NightRig.Lamps<=0)return light;
            float best=0;
            foreach(var group in nightRig.lamps.Values)foreach(var lamp in group){
                if(lamp.lit<=0)continue;
                var delta=lamp.lens-face;
                float d=delta.sqrMagnitude;
                if(d>=lamp.range*lamp.range)continue;
                float score=lamp.lit*lamp.power/Mathf.Max(1,d);
                if(score>best){best=score;light=delta;}
            }
            return light;
        }

        // Test the live pose, since the player can lean away from the walking pivot.
        bool Heads160Clear(in ViewTalk32 view,Vector3 face){
            var ray=face-view.eye;
            var local=Quaternion.Inverse(view.turn)*ray;
            float half=local.z*Mathf.Tan(view.fov*Mathf.Deg2Rad*.5f);
            if(local.z<=lens.nearClipPlane||Mathf.Abs(local.x)>=half*lens.aspect||Mathf.Abs(local.y)>=half)return false;
            var rig=activePerson;
            if(!walking||rig?.head==null||!rig.body.gameObject.activeInHierarchy)return true;
            float size=PlayerSize;
            var origin=view.eye;
            float inv=1/Mathf.Max(.0001f,ray.sqrMagnitude);
            bool Covers(Vector3 point,float radius){
                var v=point-origin;
                float t=Mathf.Clamp01(Vector3.Dot(v,ray)*inv);
                return (v-ray*t).sqrMagnitude<radius*radius*size*size;
            }
            var head=rig.head.position+Vector3.up*(.075f*size);
            var shoulder=(rig.left.upper.position+rig.right.upper.position)*.5f;
            return !Covers(head,.19f)&&!Covers(shoulder,.25f)&&!Covers(rig.spine.position,.26f)&&
                !Covers(rig.pelvis.position,.24f)&&!Covers(rig.left.upper.position,.14f)&&!Covers(rig.right.upper.position,.14f);
        }

        // Set the size of the frame at the speaker, then solve the two sight lines.
        // The near head straddles the edge. The eyes on the far side sit on a third.
        ViewTalk32 ShoulderView36(Vector3 face,Vector3 hero,Vector3 side){
            var axis=hero-face;
            axis.y=0;
            float span=axis.magnitude;
            axis/=span;
            var across=Vector3.Cross(Vector3.up,axis);
            if(Vector3.Dot(across,side)<0)across=-across;
            float half=Mathf.Min(.52f,span*.72f/lens.aspect);
            float width=half*lens.aspect;
            float ratio=Mathf.Clamp(.44f*PlayerSize/width,.36f,.64f);
            float sin=width*(.34f+ratio)/span;
            float cos=Mathf.Sqrt(1-sin*sin);
            float depth=span*cos/(1-ratio);
            var back=axis*cos+across*sin;
            var eye=face+back*depth+(axis*sin-across*cos)*(.34f*width);
            // Keep both eye lines above center even on a slope.
            eye.y+=Mathf.Clamp((hero.y-face.y+ratio*.10f*half)/(1-ratio),-.35f,.35f);
            float pitch=Mathf.Atan2(eye.y-face.y,depth)+Mathf.Atan2(.32f*half,depth);
            var turn=Quaternion.LookRotation(-back)*Quaternion.Euler(pitch*Mathf.Rad2Deg,0,0);
            return new ViewTalk32(eye,turn,2*Mathf.Atan2(half,depth)*Mathf.Rad2Deg);
        }

        // A post behind the pair can split the picture even when both rays are clear.
        int Posts36(ViewTalk32 view,Vector3 face,Vector3 hero,bool foreground=false){
            var local=Quaternion.Inverse(view.turn);
            Vector3 a=local*(face-view.eye),b=local*(hero-view.eye);
            float left=Mathf.Min(a.x/a.z,b.x/b.z),right=Mathf.Max(a.x/a.z,b.x/b.z);
            int count=0;
            foreach(var p in slidePosts){
                var v=local*(new Vector3(p.x,face.y,-p.y)-view.eye);
                if(foreground&&v.z>Mathf.Max(a.z,b.z)+p.z)continue;
                if(v.z>0&&v.x+p.z>left*v.z&&v.x-p.z<right*v.z)count++;
            }
            return count;
        }

        // Prefer the lit side when the space between the faces is equally clear.
        bool IntroShotPlace(Missions13Actor giver){
            var rig=giver.body.rig;
            if(!lens||rig?.head==null)return false;
            town.NearObstacles(player,Outlook+4,slideWalls,slidePosts);
            var here=giver.body.root.transform.position;
            var toward=walker.position-here;
            toward.y=0;
            float span=toward.magnitude;
            if(span<.65f||span>6)return false;
            toward/=span;
            var side=Vector3.Cross(Vector3.up,toward);
            var face=EyesTalk32(rig);
            var hero=activePerson?.head!=null&&walker.gameObject.activeInHierarchy?
                activePerson.head.position+Vector3.up*.075f:walker.position+Vector3.up*(1.62f*PlayerSize);
            if(Move10Map(hero-face).sqrMagnitude<.16f)return false;
            if(Vector3.Dot(side,LightTalk32(face))<0)side=-side;
            startTalk32=lastTalk32=new ViewTalk32(lens);
            int best=int.MaxValue;
            for(int i=0;i<2&&best>0;i++,side=-side){
                var wide=ShoulderView36(face,hero,side);
                var close=here+toward*Mathf.Min(span*.65f,1.35f)+side*.82f+Vector3.up*1.54f;
                var portrait=new ViewTalk32(close,Quaternion.LookRotation(face-close)*Quaternion.Euler(5,0,0),32);
                if(!Heads160Clear(wide,face)||!Heads160Clear(portrait,face))continue;
                if(!ClearTalk32(face,wide.eye)||!ClearTalk32(hero,wide.eye)||!ClearTalk32(face,close)||
                   !ClearTalk32(startTalk32.eye,wide.eye)||!ClearTalk32(wide.eye,close)||!ClearTalk32(close,startTalk32.eye))continue;
                int posts=Posts36(wide,face,hero);
                if(posts>=best)continue;
                best=posts;
                wideTalk32=wide;
                closeTalk32=portrait;
                keyTurn36=Vector3.Dot(Vector3.Cross(Vector3.up,toward),side)>0?38:-38;
            }
            if(best==int.MaxValue)return false;
            speakerTalk32=rig;
            headTalk32=props32Dress.Measure(rig.person.skin);
            return true;
        }

        Light key36;
        float keyTurn36;

        void KeyOff36(){
            if(key36)key36.enabled=false;
        }

        void FaceLight36(Vector3 face){
            float blend=Mathf.SmoothStep(0,1,introShotTime/easeTalk32);
            if(returningTalk32)blend*=Mathf.SmoothStep(1,0,exitTalk32/easeTalk32);
            float level=blend*Mathf.InverseLerp(.35f,.95f,Valley.Night);
            if(level<=0){KeyOff36();return;}
            if(!key36){
                var host=new GameObject("Conversation key");
                host.transform.SetParent(transform,false);
                key36=host.AddComponent<Light>();
                key36.type=LightType.Spot;
                key36.shadows=LightShadows.None;
                key36.color=new Color(1,.83f,.68f);
                key36.useColorTemperature=false;
                // All four town pipelines have light layers off. End the beam above the pavement.
                key36.range=1.55f;
                key36.spotAngle=48;
                key36.innerSpotAngle=19;
                key36.bounceIntensity=0;
            }
            // Hold the opening angle through the approach so the key never sweeps across the nose.
            var from=Vector3.Lerp(wideTalk32.eye,closeTalk32.eye,Mathf.SmoothStep(0,1,(introShotTime-wideSecondsTalk32)/.4f))-face;
            from.y=0;
            var offset=Quaternion.AngleAxis(keyTurn36,Vector3.up)*from.normalized*.96f+Vector3.up*.26f;
            key36.transform.SetPositionAndRotation(face+offset,Quaternion.LookRotation(-offset));
            key36.intensity=LampLight(2350)*level;
            key36.enabled=true;
        }

        bool IntroShotFree()=>!QuestOn84&&ready&&walking&&valleyOn&&On(Valley.Sys.Missions)&&missions13!=null&&
            missions13.State==State.Idle&&!Coop16Runs&&!coop16ServerOn&&!RaceBusy23&&
            page==0&&!typing&&!cleanFrame&&!window16&&!inspecting&&!Talk16PhoneUp&&!aboard14&&
            !TriumphRiding&&!Move10Busy&&!Swim21Swimming&&!Talk16OutcomeActive&&!CandidoTalking&&
            missions13Offer<0&&missions13Later<0&&!missions13DoneUp&&!Actions.Blocked;

        // Attention already posed the player. Replace its glance without adding a second turn.
        void LookTalk32(CastRig rig,Vector3 target,bool hero,float weight){
            var frame=rig.body.rotation;
            var inverse=Quaternion.Inverse(frame);
            var v=inverse*(target-EyesTalk32(rig));
            var want=new Vector2(Mathf.Clamp(Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg,-55,55),
                Mathf.Clamp(-Mathf.Atan2(v.y,Move10Map(v).magnitude)*Mathf.Rad2Deg,-18,18));
            var nod=hero?rig.nod:Vector2.zero;
            var glance=hero?Vector2.ClampMagnitude(rig.eyes-nod,9):Vector2.zero;
            if(!hero&&headTalk32!=null&&headTalk32.ready){
                // The talking clip can already have turned the giver's head.
                var gaze=inverse*rig.head.TransformDirection(headTalk32.forward);
                nod=new Vector2(Mathf.Atan2(gaze.x,gaze.z),-Mathf.Atan2(gaze.y,Move10Map(gaze).magnitude))*Mathf.Rad2Deg;
            }
            float headWeight=Mathf.SmoothStep(0,1,(introShotTime-.09f)/.35f);
            var head=Vector2.Lerp(nod,want,weight*headWeight);
            var eyes=Vector2.Lerp(glance,Vector2.ClampMagnitude(want-head,9),weight*Mathf.SmoothStep(0,1,introShotTime/.09f));
            Quaternion Turn(Vector2 a)=>frame*Quaternion.Euler(a.y,a.x,0)*inverse;
            var adjust=Turn(head)*Quaternion.Inverse(Turn(nod));
            rig.head.rotation=adjust*rig.head.rotation;
            var look=Turn(eyes)*adjust*Quaternion.Inverse(Turn(glance))*Quaternion.Inverse(adjust);
            rig.left.Look(look);rig.right.Look(look);
        }

        // Keep one late frame or a stalled capture from turning an ease into a cut.
        bool StepTalk32(ViewTalk32 goal){
            var eye=Vector3.MoveTowards(lastTalk32.eye,goal.eye,.495f);
            if(!ClearTalk32(lastTalk32.eye,eye))return false;
            lastTalk32=new ViewTalk32(eye,Quaternion.RotateTowards(lastTalk32.turn,goal.turn,9.9f),
                Mathf.MoveTowards(lastTalk32.fov,goal.fov,5));
            return true;
        }

        // The player can move during the return. Blend to this frame's walking camera
        // before streaming and culling see it, without holding controls for the blend.
        void ReturnTalk32(float dt,ref Vector3 eye,ref Vector3 aim,ref float fov,ref bool handled){
            if(!AllowedTalk32||Switch30Flying||inspecting){StopTalk32();return;}
            var live=new ViewTalk32(eye,Quaternion.LookRotation(aim-eye),fov);
            exitTalk32=Mathf.Min(easeTalk32,exitTalk32+dt);
            var goal=outTalk32.Blend(live,exitTalk32/easeTalk32);
            if(!StepTalk32(goal)){
                // If the player rounded a corner, follow a clear leg toward the new boom.
                var shoulder=walker.position+Vector3.up*1.7f+walker.right*.45f;
                if(ClearTalk32(lastTalk32.eye,shoulder))goal.eye=shoulder;
                else if(ClearTalk32(lastTalk32.eye,wideTalk32.eye))goal.eye=wideTalk32.eye;
                else goal.eye=startTalk32.eye;
                StepTalk32(goal);
            }
            if(exitTalk32>=easeTalk32&&lastTalk32.eye==eye&&lastTalk32.turn==live.turn&&lastTalk32.fov==fov){
                KeyOff36();
                returningTalk32=false;
                speakerTalk32=null;
                return;
            }
            eye=lastTalk32.eye;
            aim=eye+lastTalk32.turn*Vector3.forward*10;
            fov=lastTalk32.fov;
            handled=true;
        }

        void FrameTalk32(float dt){
            if(!AllowedTalk32||!lens||Switch30Flying||returningTalk32&&shotCamera){
                StopTalk32();
                return;
            }
            if(speakerTalk32?.head==null||!speakerTalk32.body.gameObject.activeInHierarchy){
                KeyOff36();
                if(!returningTalk32)IntroShotEnd();
                return;
            }
            if(dt<=0)return;
            FaceLight36(EyesTalk32(speakerTalk32));
            float weight=returningTalk32?Mathf.SmoothStep(1,0,exitTalk32/.35f):1;
            if(weight>0&&activePerson?.head!=null){
                var hero=walker.gameObject.activeInHierarchy;
                LookTalk32(speakerTalk32,hero?EyesTalk32(activePerson):walker.position+Vector3.up*(1.62f*PlayerSize),false,weight);
                if(hero)LookTalk32(activePerson,EyesTalk32(speakerTalk32),true,weight);
            }
            if(!returningTalk32)FocusTalk32(Vector3.Distance(lens.transform.position,EyesTalk32(speakerTalk32)),
                Mathf.Clamp01(introShotTime/.3f));
        }

        internal void StopTalk32(){
            IntroShotEnd();
            KeyOff36();
            returningTalk32=false;
            speakerTalk32=null;
        }

        internal void IntroShotEnd(){
            if(introShotIndex<0)return;
            introShotIndex=-1;
            ReleaseCamera();
            FocusTalk32(0,0);
            outTalk32=lastTalk32;
            exitTalk32=0;
            returningTalk32=true;
            // A new phone message or an ending line may already own the caption.
            if(missions13Heading1==introShotHeading){
                Face127Stop(missions13Said1);
                missions13SaidLeft=0;
                missions13Speaker=missions13Heading1=missions13Said1="";
            }
        }

        internal void IntroShotTick(){
            if(Cine132Active)return;
            if(introShotVisited&&(player-introShotSite).sqrMagnitude>64)introShotVisited=false;
            if((InTalk36||returningTalk32)&&(!ready||!valleyOn||!On(Valley.Sys.Play)||page!=0||typing)){
                StopTalk32();
                return;
            }
            if(returningTalk32)return;
            if(!IntroShotFree()){IntroShotEnd();return;}
            if(!AllowedTalk32||Switch30Flying||!On(Valley.Sys.Play)){StopTalk32();return;}
            if(introShotIndex<0){
                int i=missions13Near;
                if(i<0||Cine132Viewed(i)||introShotVisited||shotCamera||missions13SaidLeft>0||missions13Givers==null||
                   Missions13Turned(i)||!Missions13Waiting(i)||!missions13.CanStart(i))return;
                var giver=missions13Givers[i];
                if(giver?.body?.root==null||!giver.body.root.activeInHierarchy||
                   (missions13Starts[i]-player).sqrMagnitude>3.6f*3.6f||!IntroShotPlace(giver))return;
                var def=missions13Book.Activities[i];
                var line=def.Texts[def.Message];
                introShotIndex=i;
                introShotSite=missions13Starts[i];
                introShotVisited=true;
                introShotTime=0;
                introShotLength=Engine.Reading(line);
                Missions13Said(giver.name,line,introShotLength+.25f);
                string key=Pad16.UsingPad?Pad16.Text("{Talk}"):Pad16.Text("{Select}");
                missions13Heading1=introShotHeading=giver.name+"     /     "+key+"   Skip";
            }
            int index=introShotIndex;
            if(missions13Heading1!=introShotHeading||missions13Near!=index||
               (player-introShotSite).sqrMagnitude>4.5f*4.5f||missions13Givers[index]==null||
               !Missions13Waiting(index)||!missions13.CanStart(index)){
                IntroShotEnd();
                return;
            }
            introShotTime+=Mathf.Min(.066f,Time.deltaTime);
            bool skip=Actions.Tap(Cmd.Select)||Actions.Tap(Cmd.Talk)||Actions.Tap(Cmd.Interact);
            if(introShotTime>=introShotLength||skip){
                // Don't let a digit pressed before the choices appeared answer them.
                if(Missions13Digit(0)||Missions13Digit(1))return;
                IntroShotEnd();
                // The normal offer owns the decision. Never start, pay or advance here.
                Missions13Ask(index);
                return;
            }
            var goal=introShotTime<wideSecondsTalk32?startTalk32.Blend(wideTalk32,introShotTime/easeTalk32):
                wideTalk32.Blend(closeTalk32,(introShotTime-wideSecondsTalk32)/.4f);
            // One slow push along the lens axis, with no bob or change of aim.
            float held=introShotTime-wideSecondsTalk32-.4f;
            if(held>0){
                float duration=Mathf.Max(.1f,introShotLength-wideSecondsTalk32-.4f);
                goal.eye+=goal.turn*Vector3.forward*(.045f*Mathf.SmoothStep(0,1,held/duration));
            }
            if(!StepTalk32(goal)){IntroShotEnd();return;}
            var eyes=EyesTalk32(speakerTalk32);
            if(!Heads160Clear(lastTalk32,eyes)){
                // Cut once if the approach crosses the player. Never ease back through them.
                if(Heads160Clear(wideTalk32,eyes)&&ClearTalk32(eyes,wideTalk32.eye)&&introShotTime<wideSecondsTalk32)
                    lastTalk32=startTalk32=wideTalk32;
                else if(Heads160Clear(closeTalk32,eyes)&&ClearTalk32(eyes,closeTalk32.eye))
                    lastTalk32=startTalk32=wideTalk32=closeTalk32;
                else{IntroShotEnd();return;}
                Cine134Cut();
            }
            HoldCamera(lastTalk32.eye,lastTalk32.eye+lastTalk32.turn*Vector3.forward,lastTalk32.fov);
        }

#if AMHERST_TESTS
        internal IEnumerator StartTalk32(){
            float deadline=Time.realtimeSinceStartup+90;
            while(!ready&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!ready){
                Debug.LogError("AMHERST talk32 film done: game did not become ready");
                Application.Quit(3);
                yield break;
            }
            yield return ShotGuard(FilmTalk32());
        }

        // Measure the front of the posed skin, excluding hair, hats and the neck.
        float FaceTalk32(CastRig rig,Mesh mesh,List<Vector3> points){
            var skin=rig.person.skin;
            skin.BakeMesh(mesh);
            mesh.GetVertices(points);
            var world=skin.transform.localToWorldMatrix;
            var eyes=EyesTalk32(rig);
            var inverse=Quaternion.Inverse(rig.body.rotation);
            float low=1,high=0;
            foreach(var point in points){
                var p=world.MultiplyPoint3x4(point);
                var d=inverse*(p-eyes);
                if(Mathf.Abs(d.x)>.065f||d.z<-.045f||d.z>.075f||d.y<-.14f||d.y>.1f)continue;
                var uv=lens.WorldToViewportPoint(p);
                if(uv.z<=0||uv.x<0||uv.x>1)continue;
                low=Mathf.Min(low,uv.y);
                high=Mathf.Max(high,uv.y);
            }
            return Mathf.Max(0,Mathf.Min(1,high)-Mathf.Max(0,low));
        }

        // Sample the captured cheeks and nose in display values. Stay inside the jaw and below the hair.
        static float FaceMean36(Texture2D image,Vector3 eyes,float height){
            int x=Mathf.RoundToInt(eyes.x*image.width);
            int y=Mathf.RoundToInt((eyes.y-height*.16f)*image.height);
            int radius=Mathf.RoundToInt(height*image.height*.27f);
            if(radius<2||x-radius<0||x+radius>=image.width||y-radius<0||y+radius>=image.height)return 0;
            float sum=0;
            int count=0;
            for(int j=-radius;j<=radius;j+=2)for(int i=-radius;i<=radius;i+=2){
                if(i*i+j*j>radius*radius)continue;
                Color32 c=image.GetPixel(x+i,y+j);
                sum+=.2126f*c.r+.7152f*c.g+.0722f*c.b;
                count++;
            }
            return sum/count;
        }

        float HeroTalk32(Mesh mesh,List<Vector3> points){
            if(!activePerson.body.gameObject.activeInHierarchy)return 0;
            float left=1,right=0;
            foreach(var skin in activePerson.body.GetComponentsInChildren<SkinnedMeshRenderer>()){
                if(!skin.enabled)continue;
                skin.BakeMesh(mesh);
                mesh.GetVertices(points);
                var world=skin.transform.localToWorldMatrix;
                foreach(var point in points){
                    var uv=lens.WorldToViewportPoint(world.MultiplyPoint3x4(point));
                    if(uv.z<=0||uv.y<0||uv.y>1)continue;
                    left=Mathf.Min(left,uv.x);
                    right=Mathf.Max(right,uv.x);
                }
            }
            return Mathf.Max(0,Mathf.Min(1,right)-Mathf.Max(0,left));
        }

        IEnumerator FilmTalk32(){
            int failures=0,visits=0;
            void Check(bool pass,string text){
                if(!pass)failures++;
                Debug.Log($"PROBE {(pass?"PASS":"FAIL")} talk32 {text}");
            }
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")??TestFolder;
            Directory.CreateDirectory(folder);
            void Picture(string name,Vector3 face=default,float height=-1){
                var image=CaptureView();
                if(height>=0){
                    float mean=FaceMean36(image,face,height);
                    Check(mean>=50,$"{name} night face mean {mean:F1}/255 (minimum 50)");
                }
                File.WriteAllBytes(Path.Combine(folder,"talk32-"+name+".png"),image.EncodeToPNG());
                Destroy(image);
            }
            var end=new WaitForEndOfFrame();
            var mesh=new Mesh();
            var points=new List<Vector3>(60000);
            var columns=new List<MeshRenderer>(32);
            var keys=InputSystem.AddDevice<Keyboard>();
            try{
                mute=true;page=0;
                Require(missions13!=null,"talk32 needs missions");
                // Keep phone offers from interrupting the visits in this disposable test session.
                System.Array.Fill(missions13.Offered,true);
                yield return Settle(20);
                foreach(string id in new[]{"slice","railtrail","professor","change_ticket","change_hattie"}){
                    int i=missions13Book.Find(id);
                    if(i<0||!missions13HasStart[i]){Check(false,id+" missing");continue;}
                    Missions13Unlock(i);
                    missions13.Times[i]=0;
                    var site=missions13Starts[i];
                    Place(site,0);
                    yield return Settle(10);
                    for(float t=0;t<3&&missions13Givers[i]==null;t+=Time.unscaledDeltaTime)yield return null;
                    var giver=missions13Givers[i];
                    if(giver?.body?.rig==null){Check(false,id+" missing giver");continue;}
                    for(int pass=0;pass<2;pass++){
                        string tag=id+(pass==0?"-day":"-night");
                        Valley.RequestHour(pass==0?13:22,true);
                        missions13Declined.Remove(i);
                        missions13Offer=-1;
                        introShotSite=site;introShotVisited=true;
                        bool placed=false;
                        for(int k=0;k<8&&!placed;k++){
                            var ahead=WorldData.Direction(k*Mathf.PI/4);
                            var stand=giver.at-ahead*2;
                            if(!Missions13Free(stand)||(stand-site).sqrMagnitude>3.5f*3.5f)continue;
                            Place(stand,WorldData.Heading(ahead));
                            ParkAside(stand-ahead*14,ahead);
                            walking=true;SetView33(0);Pose(1);
                            yield return Settle(10);
                            placed=missions13Near==i&&IntroShotPlace(giver);
                        }
                        if(!placed){Check(false,tag+" clear approach");continue;}
                        yield return new WaitForSecondsRealtime(1.1f);
                        yield return end;
                        var previous=new ViewTalk32(lens);
                        float step=0,turn=0;
                        bool wide=false,close=false,back=false;
                        int skip=-1;
                        introShotVisited=false;
                        for(float elapsed=0;elapsed<12;elapsed+=Time.unscaledDeltaTime){
                            yield return end;
                            var now=new ViewTalk32(lens);
                            if(cine134CutFrame!=Time.frameCount){
                                step=Mathf.Max(step,Vector3.Distance(previous.eye,now.eye));
                                turn=Mathf.Max(turn,Quaternion.Angle(previous.turn,now.turn));
                            }
                            previous=now;
                            if(skip>=0){
                                int since=Time.frameCount-skip;
                                if(since==1){
                                    InputSystem.QueueStateEvent(keys,new KeyboardState());
                                    Picture(tag+"-skip");
                                    back=GameOwnsInput&&walking&&!shotCamera&&introShotIndex<0&&missions13Offer==i;
                                    Check(!focusTalk32||!focusTalk32.active,tag+" focus off on skip");
                                    castTaps.Add(missions13Digits[1]);
                                }else if(since==2){
                                    castTaps.Remove(missions13Digits[1]);
                                    Check(back&&Missions13Turned(i)&&missions13Offer<0,tag+" controls on next frame");
                                }else if(since>2&&!returningTalk32)break;
                                continue;
                            }
                            if(introShotIndex!=i)continue;
                            if(!Heads160Clear(now,EyesTalk32(giver.body.rig)))Check(false,tag+" covered speaker");
                            bool first=!wide&&introShotTime>=1&&introShotTime<wideSecondsTalk32;
                            if(!first&&introShotTime<2.15f)continue;
                            string shot=tag+(first?"-wide":"-close");
                            var face=lens.WorldToViewportPoint(EyesTalk32(giver.body.rig));
                            var hero=lens.WorldToViewportPoint(EyesTalk32(activePerson));
                            float height=FaceTalk32(giver.body.rig,mesh,points);
                            Picture(shot,face,pass==1?height:-1);
                            string layers=Hud.VisibleLayers36(out bool words,introShotHeading,missions13Said1);
                            int beams=0;
                            if(missions13Shown){
                                missions13Shown.GetComponentsInChildren(columns);
                                foreach(var column in columns)if(column.enabled)beams++;
                            }
                            bool pagesHidden=Switch30PagesHidden();
                            Check(layers=="caption36"&&words&&pagesHidden&&Hud.GameOpacity36==0&&beams==0,
                                $"{shot} visible layers {layers}, speaker and skip {words}, other pages hidden {pagesHidden}, columns {beams}");
                            Check((key36&&key36.enabled)==(pass==1),shot+" night key only");
                            bool left=face.x<.5f;
                            float third=left?1f/3:2f/3;
                            float near=left?hero.x:1-hero.x;
                            bool framed=face.z>0&&face.y>.43f&&face.y<.83f;
                            if(first)framed&=Mathf.Abs(face.x-third)<.075f&&hero.z>0&&hero.z<face.z&&
                                near>=.79f&&near<=1.08f&&hero.y>.28f&&hero.y<.93f;
                            else framed&=Mathf.Abs(face.x-.5f)<.15f&&(hero.z<=0||hero.x<0||hero.x>1);
                            Check(framed,$"{shot} heads speaker ({face.x:F3},{face.y:F3}) hero ({hero.x:F3},{hero.y:F3})");
                            Check(height>=.12f,shot+" face "+height.ToString("P1"));
                            Check(Mathf.Abs(now.fov-(first?wideTalk32.fov:32))<.1f&&Valley.DayAt(Valley.Hour)==(pass==0),
                                $"{shot} lens {now.fov:F1} and hour");
                            bool focused=focusTalk32&&focusTalk32.active;
                            float distance=Vector3.Distance(now.eye,EyesTalk32(giver.body.rig));
                            Check(focused==(gfx15.preset>0)&&(!focused||Mathf.Abs(focusTalk32.focusDistance.value-distance)<.01f),
                                shot+" face focus for preset");
                            if(first){
                                float width=HeroTalk32(mesh,points);
                                Check(width>=.08f&&width<=1f/3,shot+" hero width "+width.ToString("P1"));
                                wide=true;
                                continue;
                            }
                            close=true;skip=Time.frameCount;
                            InputSystem.QueueStateEvent(keys,new KeyboardState(Actions.Legacy(Cmd.Select)));
                        }
                        string restored=Hud.VisibleLayers36(out _,"","");
                        Check(Hud.GameOpacity36==1&&restored.Contains("town")&&restored.Contains("radar31")&&
                            !restored.Contains("caption36")&&(!key36||!key36.enabled),tag+" light off and layers back "+restored);
                        Check(wide&&close&&back&&!returningTalk32,tag+" wide, close, skip and return");
                        Check(wide&&close&&step<=.5f&&turn<=10,$"{tag} largest step {step:F3} m, {turn:F2} degrees");
                        if(wide&&close&&back)visits++;
                        StopTalk32();
                    }
                }
            }finally{
                castTaps.Remove(missions13Digits[1]);
                InputSystem.RemoveDevice(keys);
                Destroy(mesh);
            }
            Check(visits==10,$"{visits}/10 visits");
            Debug.Log($"AMHERST talk32 film done: {failures} failed");
            Application.Quit(failures==0?0:3);
        }
#endif
    }
}
