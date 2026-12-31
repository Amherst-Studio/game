using UnityEngine;
using Amherst.Activities;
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
        void Update(){
            owner=Homecoming.Game;
            if(owner)owner.IntroShotTick();
        }
        void OnDisable(){if(owner)owner.StopTalk32();}
    }

    public sealed partial class Homecoming
    {
        int introShotIndex=-1;
        const int Question278=-2,Desk278=-3,Candido278=-4,Street278=-5;
        bool Intro278=>introShotIndex!=-1;
        internal bool InTalk36=>Intro278||Cine132Active;
        bool HoldNotices36=>InTalk36||Hud.GameOpacity36<1;
        // A first-person player needs a body once the camera has cleared the head.
        bool ShoulderVisible36=>(InTalk36||returningTalk32)&&Move10Map(lastTalk32.eye-walker.position).sqrMagnitude>.25f;
        bool introShotVisited;
        Vector2 introShotSite;
        float introShotTime;
        const float easeTalk32=.78f,wideSecondsTalk32=1.5f;
        const float travelLimit278=7.12f,turnLimit278=177;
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

        bool AllowedTalk32=>(walking||!cruise&&Mathf.Abs(speed)<1.5f)&&!Coop16Riding&&!Bike29Riding&&!TriumphRiding&&!Lake27Mounted&&!aboard14&&!coop16ServerOn&&!Valley.Headless&&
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
        bool IntroShotPlace(CastRig rig,Vector3 here){
            if(!lens||rig?.head==null)return false;
            town.NearObstacles(player,Outlook+4,slideWalls,slidePosts);
            var toward=(walking?walker.position:data.World(player,0))-here;
            toward.y=0;
            float span=toward.magnitude;
            if(span<.65f||span>11)return false;
            toward/=span;
            var side=Vector3.Cross(Vector3.up,toward);
            var face=EyesTalk32(rig);
            var hero=!walking?data.World(player,1.2f):activePerson?.head!=null&&walker.gameObject.activeInHierarchy?
                activePerson.head.position+Vector3.up*.075f:walker.position+Vector3.up*(1.62f*PlayerSize);
            if(Move10Map(hero-face).sqrMagnitude<.16f)return false;
            if(Vector3.Dot(side,LightTalk32(face))<0)side=-side;
            var from278=new ViewTalk32(lens);
            int best=int.MaxValue;
            for(int i=0;i<2&&best>0;i++,side=-side){
                var wide=ShoulderView36(face,hero,side);
                var close=here+toward*Mathf.Min(span*.65f,1.35f)+side*.82f+Vector3.up*1.54f;
                var portrait=new ViewTalk32(close,Quaternion.LookRotation(face-close)*Quaternion.Euler(5,0,0),32);
                bool shoulder=walking&&span<=6&&Heads160Clear(wide,face)&&ClearTalk32(face,wide.eye)&&ClearTalk32(hero,wide.eye)&&
                    ClearTalk32(from278.eye,wide.eye);
                bool tight=Heads160Clear(portrait,face)&&ClearTalk32(face,close)&&ClearTalk32(from278.eye,close);
                if(!shoulder&&!tight)continue;
                // A porch may leave room for only one angle.
                if(!shoulder)wide=portrait;
                else if(!tight||!ClearTalk32(wide.eye,close))portrait=wide;
                int posts=Posts36(wide,face,hero)+(wide.eye==portrait.eye?8:0);
                // Stay on the open shoulder through the approach.
                for(int step=1;step<6;step++){
                    var approach=from278.Blend(wide,step/6f);
                    if(!Heads160Clear(approach,face)||!ClearTalk32(face,approach.eye))posts+=4;
                }
                if(Passing278(wide.eye,face,.45f))posts+=6;
                if(!Heads160Clear(wide.Blend(portrait,.5f),face))posts+=3;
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
            missions13.State==State.Idle&&!coop16ServerOn&&!Valley.Headless&&!RaceBusy23&&
            page==0&&!typing&&!cleanFrame&&!window16&&!inspecting&&!Talk16PhoneUp&&!aboard14&&
            !TriumphRiding&&!Move10Busy&&!Swim21Swimming&&!Talk16OutcomeActive&&!candidoAsk278&&!CandidoTalking&&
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

        float blendTime278;
        ViewTalk32 rendered278,prior278;
        Vector3 travel278,spin278;
        float zoom278,sampleDt278;

        // Match the outgoing velocity even if an answer interrupts the approach.
        void Sample278(float dt){
            if(!lens||dt<=0)return;
            prior278=rendered278;rendered278=new ViewTalk32(lens);
            sampleDt278=dt;
        }

        void Tangent278(){
            travel278=spin278=default;zoom278=0;
            if(sampleDt278<=0||prior278.fov<=0||cine134CutFrame>=Time.frameCount-1)return;
            travel278=Vector3.ClampMagnitude((rendered278.eye-prior278.eye)/sampleDt278,7);
            var delta=rendered278.turn*Quaternion.Inverse(prior278.turn);
            delta.ToAngleAxis(out float angle,out var axis);
            if(angle>.001f&&angle<359.999f)
                spin278=axis*Mathf.Clamp(Mathf.DeltaAngle(0,angle)/sampleDt278,-175,175);
            zoom278=Mathf.Clamp((rendered278.fov-prior278.fov)/sampleDt278,-100,100);
        }

        ViewTalk32 Blend278(ViewTalk32 from,ViewTalk32 to,float seconds){
            float t=Mathf.Clamp01(seconds/easeTalk32);
            var view=from.Blend(to,t);
            float carry=seconds*(1-t)*(1-t);
            view.eye+=travel278*carry;
            view.fov+=zoom278*carry;
            if(spin278.sqrMagnitude>.001f)view.turn=Quaternion.AngleAxis(spin278.magnitude*carry,spin278)*view.turn;
            return view;
        }
        Vector2 look278,swipe278,origin278;
        float swipeStart278,quiet278;
        int swipeSamples278,freedJob278=-1;
        bool handoff278;
        float handoffUntil278;

        void StartBlend278(){
            Tangent278();
            startTalk32=lastTalk32=returningTalk32?lastTalk32:new ViewTalk32(lens);
            blendTime278=0;returningTalk32=false;
            look278=swipe278=default;swipeSamples278=0;
            origin278=player;aside278=default;
        }

        void Exit278(){
            ReleaseCamera();
            FocusTalk32(0,0);
            Tangent278();
            outTalk32=lastTalk32;exitTalk32=0;returningTalk32=true;
        }

        // Use the same speed, dead zone, curve and handedness as free look.
        bool Escape278(float dt){
            var pad=Pad16.Host;
            bool swap=pad!=null&&pad.pad16Southpaw;
            var stick=Actions.Talk278Vector(swap?Cmd.Move:Cmd.Look);
            var walk=Actions.Talk278Vector(swap?Cmd.Look:Cmd.Move);
            var mouse=Actions.Talk278Vector(Cmd.Motion);
            var pointer=AnswerPointer278();
            // Moving down from the captured center to an answer can span a full look gesture.
            bool choosing=Answers278&&(Row278(pointer,Count278)>=0||
                mouse.y<0&&pointer.y<=Screen.height*.5f&&Mathf.Abs(pointer.x-Screen.width*.5f)<290*Hud.Scale);
            if(pad!=null){
                mouse*=pad.mouse132Speed;
                if(pad.mouse132Invert)mouse.y=-mouse.y;
                stick=pad.Pad16Stick(stick);
                stick.x*=pad.pad16LookX;
                stick.y*=pad.pad16LookY*(pad.pad16Invert?-1:1);
            }else stick=default;
            if(choosing||Actions.Listening)mouse=default;
            if(Pad16.On&&pad.pad16Wheel){mouse=default;stick=default;}
            var delta=(new Vector2(mouse.x*.005f,mouse.y*.003f)+stick*dt)*Mathf.Rad2Deg;
            bool moving=walking&&(Actions.Cine132Held(Cmd.Forward)!=null||Actions.Cine132Held(Cmd.ReverseDrop)!=null||
                Actions.Cine132Held(Cmd.Left)!=null||Actions.Cine132Held(Cmd.Right)!=null||
                walk.sqrMagnitude>.36f&&(!Answers278||Mathf.Abs(walk.x)>Mathf.Abs(walk.y)));
            if(!Gesture278(delta,dt)){
                if(Cine132Active)return moving;
                // Finishing the step that triggered the greeting is not walking away.
                return (player-origin278).sqrMagnitude>1||moving&&introShotTime>.3f;
            }
            var view=lastTalk32.turn.eulerAngles;
            float bearing=(view.y+swipe278.x-look278.x)*Mathf.Deg2Rad;
            if(walking){heading=yaw=bearing;gaze=0;}
            else{gaze=Angle(heading,bearing);look32=1.2f;}
            float down=Mathf.DeltaAngle(0,view.x)-swipe278.y+look278.y;
            if(!walking){
                pitch=Mathf.Clamp(hood?-down/12:Mathf.Tan(Mathf.Clamp(down,-40,40)*Mathf.Deg2Rad)*
                    (6.32f*ChaseRange33+6)-ChaseLift33(2.18f)+ChaseAim33,hood?-.86f:-4,4);
                return true;
            }
            pitch=Mathf.Clamp(onFootView?(3-down)/12:
                Mathf.Tan(Mathf.Clamp(down,-40,40)*Mathf.Deg2Rad)*(3.12f*StrollRange33+2.34f)-
                (StrollLift33-StrollAim33)*PlayerSize,-4,4);
            return true;
        }

        bool Gesture278(Vector2 delta,float dt){
            look278=Vector2.ClampMagnitude(look278*Mathf.Exp(-dt*6)+delta*.5f,6);
            quiet278+=dt;
            if(delta.sqrMagnitude<.01f)return false;
            if(quiet278>.14f||Time.unscaledTime-swipeStart278>.6f||
                Vector2.Dot(delta.normalized,swipe278.normalized)<.65f){
                swipe278=default;swipeSamples278=0;swipeStart278=Time.unscaledTime;
            }
            quiet278=0;
            swipe278+=Vector2.ClampMagnitude(delta,12);
            return ++swipeSamples278>=3&&swipe278.sqrMagnitude>=625;
        }

        // Round a head instead of crossing it on a straight dolly.
        static Vector3 AroundHead278(Vector3 from,Vector3 to,Vector3 head){
            var path=to-from;
            float t=Mathf.Clamp01(Vector3.Dot(head-from,path)/Mathf.Max(.00001f,path.sqrMagnitude));
            var away=from+path*t-head;
            if(away.sqrMagnitude>=.34f*.34f||t<=0)return to;
            if(away.sqrMagnitude<.0001f)away=Vector3.up;
            return head+away.normalized*.38f;
        }

        // Leave space for the next step, including the lean of the near shoulder.
        bool Passing278(Vector3 eye,Vector3 face,float lead){
            if(!folkReady)return false;
            var start=Move10Map(eye);
            var line=Move10Map(face)-start;
            float inv=1/Mathf.Max(.001f,line.sqrMagnitude);
            foreach(var person in folks){
                if(!person.alive)continue;
                var v=person.map+person.vel*lead-start;
                float t=Vector2.Dot(v,line)*inv;
                if(t<0||t>1||(v-line*t).sqrMagnitude>.41f*.41f)continue;
                if(Mathf.Lerp(eye.y,face.y,t)<data.Height(person.map)+2.05f)return true;
            }
            return false;
        }

        Vector3 aside278;
        ViewTalk32 ClearApproach278(ViewTalk32 goal,Vector3 face,float dt){
            var ray=face-goal.eye;
            var side=Vector3.Cross(Vector3.up,ray).normalized;
            var wish=Vector3.zero;
            if(walking&&activePerson?.head!=null&&walker.gameObject.activeInHierarchy&&!onFootView){
                var head=activePerson.head.position+Vector3.up*(.075f*PlayerSize);
                float along=Vector3.Dot(head-goal.eye,ray)/Mathf.Max(.001f,ray.sqrMagnitude);
                if(along>0&&along<.94f){
                    var gap=goal.eye+ray*along-head;
                    float lateral=Vector3.Dot(gap,side);
                    float sign=Vector3.Dot(lastTalk32.eye-head,side)<0?-1:1;
                    float need=.28f*PlayerSize-lateral*sign;
                    if(need>0&&Mathf.Abs(gap.y)<.3f)wish=side*(sign*Mathf.Min(.8f,need/(1-along)));
                }
            }
            var at=goal.eye+wish;
            if(Passing278(at,face,.38f)||Passing278(at,face,0)||!ClearTalk32(face,at)){
                // Keep the chosen side until the passer has cleared the original line.
                if(Vector3.Dot(aside278,side)<0)side=-side;
                for(int i=0;i<6;i++){
                    var offset=side*((i%2==0?1:-1)*(.42f+i/2*.38f));
                    var eye=at+offset;
                    if(Passing278(eye,face,.38f)||Passing278(eye,face,0)||!ClearTalk32(face,eye)||
                        !ClearTalk32(lastTalk32.eye,eye))continue;
                    var trial=goal;trial.eye=eye;
                    trial.turn=Quaternion.FromToRotation(ray,face-eye)*goal.turn;
                    if(!Heads160Clear(trial,face))continue;
                    wish+=offset;break;
                }
            }
            aside278=Vector3.MoveTowards(aside278,wish,dt*(wish==Vector3.zero?.85f:3.2f));
            if(aside278.sqrMagnitude>0){
                goal.eye+=aside278;
                goal.turn=Quaternion.FromToRotation(ray,face-goal.eye)*goal.turn;
            }
            return goal;
        }

        // Both ends ease against the live view. A stalled frame cannot skip a wall.
        bool StepTalk32(ViewTalk32 goal,float dt){
            var from=lastTalk32.eye;
            var next=goal.eye;
            if(walking&&walker.gameObject.activeSelf&&activePerson?.head!=null&&(!onFootView||ShoulderVisible36))
                next=AroundHead278(from,next,activePerson.head.position+Vector3.up*.075f);
            var speaker=Cine132Active?cine132Body.rig:speakerTalk32;
            if(speaker?.head!=null)next=AroundHead278(from,next,EyesTalk32(speaker));
            float step=Mathf.Min(dt,.05f);
            var eye=Vector3.MoveTowards(from,next,step*travelLimit278);
            if(!ClearTalk32(from,eye))return false;
            if(!returningTalk32&&speaker?.head!=null&&!ClearTalk32(EyesTalk32(speaker),eye))return false;
            // HoldCamera levels the horizon. Keep the return on that same horizon.
            var turn=Quaternion.RotateTowards(lastTalk32.turn,Quaternion.LookRotation(goal.turn*Vector3.forward),step*turnLimit278);
            lastTalk32=new ViewTalk32(eye,Quaternion.LookRotation(turn*Vector3.forward),
                Mathf.MoveTowards(lastTalk32.fov,goal.fov,step*110));
            return true;
        }

        bool Scene278(ViewTalk32 view,float dt){
            blendTime278=Mathf.Min(easeTalk32,blendTime278+dt);
            view.turn*=Quaternion.Euler(-look278.y,look278.x,0);
            var goal=Blend278(startTalk32,view,blendTime278);
            if(Intro278&&speakerTalk32?.head!=null)
                goal=ClearApproach278(goal,EyesTalk32(speakerTalk32),dt);
            if(!StepTalk32(goal,dt))return false;
            HoldCamera(lastTalk32.eye,lastTalk32.eye+lastTalk32.turn*Vector3.forward*10,lastTalk32.fov);
            return true;
        }

        void ReturnTalk32(float dt){
            if(Switch30Flying||inspecting||shotCamera){StopTalk32();return;}
            var live=new ViewTalk32(lens);
            exitTalk32=Mathf.Min(easeTalk32,exitTalk32+dt);
            var goal=Blend278(outTalk32,live,exitTalk32);
            if(!StepTalk32(goal,dt)){
                // Retract toward the pivot when the player has rounded a corner.
                goal.eye=walking?anchor278+Vector3.up*1.95f:startTalk32.eye;
                if(!StepTalk32(goal,dt)){
                    goal.eye=startTalk32.eye;
                    StepTalk32(goal,dt);
                }
            }
            if(exitTalk32>=easeTalk32&&lastTalk32.eye==live.eye&&Quaternion.Angle(lastTalk32.turn,live.turn)<.1f&&Mathf.Abs(lastTalk32.fov-live.fov)<.001f){
                KeyOff36();returningTalk32=false;speakerTalk32=null;return;
            }
            lens.transform.SetPositionAndRotation(lastTalk32.eye,lastTalk32.turn);
            lens.fieldOfView=lastTalk32.fov;
        }

        void FrameTalk32(float dt){
            if(!lens||Switch30Flying||returningTalk32&&shotCamera){
                StopTalk32();
                return;
            }
            if(handoff278||speakerTalk32?.head==null||!speakerTalk32.body.gameObject.activeInHierarchy){
                KeyOff36();
                if(!returningTalk32&&!handoff278&&introShotIndex!=Question278)IntroShotEnd();
                return;
            }
            if(dt<=0)return;
            FaceLight36(EyesTalk32(speakerTalk32));
            float weight=returningTalk32?Mathf.SmoothStep(1,0,exitTalk32/.35f):1;
            if(walking&&weight>0&&activePerson?.head!=null){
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
            if(!Intro278)return;
            introShotIndex=-1;handoff278=false;
            Exit278();
        }

        bool Open278(int index,CastRig rig,Vector3 here){
            if(!AllowedTalk32||page!=0||inspecting||up14||shotCamera||Switch30Flying||Move10Limp||
                rooms19Room!=null)return false;
            if(index==Question278&&rig==null){
                var target=here+Vector3.up*1.1f;
                var from=lens.transform.position;
                var eye=Vector3.MoveTowards(from,target,Mathf.Clamp(Vector3.Distance(from,target)-2,0,3));
                if((target-eye).sqrMagnitude<.16f||!ClearTalk32(from,target))return false;
                wideTalk32=closeTalk32=new ViewTalk32(eye,Quaternion.LookRotation(target-eye),42);
                speakerTalk32=null;
            }else if(!IntroShotPlace(rig,here))return false;
            introShotIndex=index;
            introShotTime=cine132Held=0;cine132Button=null;
            introShotSite=Move10Map(here);introShotVisited=true;
            StartBlend278();
            HoldCamera(lastTalk32.eye,lastTalk32.eye+lastTalk32.turn*Vector3.forward*10,lastTalk32.fov);
            return true;
        }

        void Silence278(){
            if(missions13SaidLeft<=0)return;
            Face127Stop(missions13Said1);Voice76.Hush76(Voice133Channel);
            missions13SaidLeft=0;face127MissionPending=false;
        }

        internal void IntroShotTick(){
            if(Cine132Active)return;
            if(introShotVisited&&(player-introShotSite).sqrMagnitude>64)introShotVisited=false;
            if(!ready||!valleyOn||!On(Valley.Sys.Play)||!lens||coop16ServerOn||Valley.Headless){
                if(Intro278||returningTalk32)StopTalk32();
                return;
            }
            if(returningTalk32)return;
            if(!Intro278){
                if(missions13==null||StreetView278())return;
                if(!IntroShotFree()||!AllowedTalk32||shotCamera||missions13SaidLeft>0||introShotVisited)return;
                int i=missions13Near;
                if(i<0||coop16On||Heard278(i)||Missions13Turned(i)||missions13Givers==null||
                    !Missions13Waiting(i)||!coop16Client&&!missions13.CanStart(i)||
                    (missions13Starts[i]-player).sqrMagnitude>3.6f*3.6f)return;
                if(OfferView278(i))Missions13Ask(i);
                return;
            }
            if(!AllowedTalk32||page!=0||typing||window16||up14||Switch30Flying||inspecting||street13Outcome!=0||
                (introShotIndex==Street278?StreetCount278==0:introShotIndex==Candido278?!candidoAsk278:
                introShotIndex==Desk278?!Organizer30Open:introShotIndex==Question278?missions13.Question==null:
                handoff278?Time.unscaledTime>handoffUntil278:missions13Offer!=introShotIndex)){
                IntroShotEnd();return;
            }
            float dt=Mathf.Min(.05f,Time.deltaTime);
            introShotTime+=dt;
            var button=Actions.Cine132Held(Cmd.Cancel)??Actions.Cine132Held(Cmd.Phone);
            if(button!=cine132Button){cine132Button=button;cine132Held=0;}
            if(button!=null)cine132Held+=Time.unscaledDeltaTime;
            bool skip=cine132Held>=.8f||introShotIndex>=0&&introShotTime>.22f&&
                (Actions.Tap(Cmd.Talk)||Actions.Tap(Cmd.Interact));
            if(skip||Escape278(dt)){
                if(skip){
                    if(button!=null)StartCoroutine(Cine132Release(button));
                    if(introShotIndex!=Street278)Silence278();
                }
                if(introShotIndex>=0)freedJob278=introShotIndex;
                if(introShotIndex==Candido278)freeCandido278=true;
                IntroShotEnd();return;
            }
            if(handoff278)return;
            if(introShotIndex==Question278&&speakerTalk32==null){
                if(!Scene278(wideTalk32,dt))IntroShotEnd();
                return;
            }
            if(speakerTalk32?.head==null){IntroShotEnd();return;}
            var goal=wideTalk32.Blend(closeTalk32,(introShotTime-wideSecondsTalk32)/.78f);
            var eyes=EyesTalk32(speakerTalk32);
            if(!Scene278(goal,dt)){IntroShotEnd();return;}
            if(blendTime278>=easeTalk32&&Quaternion.Angle(lastTalk32.turn,goal.turn)<7&&
                !Heads160Clear(lastTalk32,eyes))IntroShotEnd();
        }

        bool OfferView278(int i){
            var giver=missions13Givers[i];
            if(giver==null)foreach(var other in missions13Givers){
                if(other!=null&&(other.at-missions13Starts[i]).sqrMagnitude<4){giver=other;break;}
            }
            return giver?.body?.root!=null&&giver.body.root.activeInHierarchy&&
                Open278(i,giver.body.rig,giver.body.root.transform.position);
        }
    }
}
