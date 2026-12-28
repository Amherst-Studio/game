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
            while(!owner)yield return null;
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

        Quaternion FrameWideTalk32(Vector3 eye,Vector3 face){
            var toFace=face-eye;
            var hero=walker.position-eye;
            hero.y=0;
            float pitch=Mathf.Atan2(-toFace.y,Move10Map(toFace).magnitude)*Mathf.Rad2Deg+6;
            toFace.y=0;
            float arc=Vector3.SignedAngle(toFace,hero,Vector3.up);
            float half=Mathf.Tan(19*Mathf.Deg2Rad)*lens.aspect;
            // Keep the near shoulder outside the middle half, even on a narrow display.
            float shoulder=Mathf.Asin(Mathf.Clamp01(.38f*PlayerSize/hero.magnitude));
            float keep=Mathf.Max(Mathf.Atan(.9f*half),Mathf.Atan(.5f*half)+shoulder)*Mathf.Rad2Deg;
            float pan=Mathf.Min(Mathf.Abs(arc)-keep,Mathf.Atan(.69f*half)*Mathf.Rad2Deg);
            return Quaternion.LookRotation(toFace)*Quaternion.Euler(pitch,Mathf.Sign(arc)*pan,0);
        }

        // Stay on the lit side of the line unless the whole move won't fit.
        bool IntroShotPlace(Missions13Actor giver){
            var rig=giver.body.rig;
            if(!lens||rig?.head==null)return false;
            if(onFootView)town.NearObstacles(player,Outlook+1,slideWalls,slidePosts);
            var here=giver.body.root.transform.position;
            var toward=walker.position-here;
            toward.y=0;
            float span=toward.magnitude;
            if(span<.65f||span>6)return false;
            toward/=span;
            var side=Vector3.Cross(Vector3.up,toward);
            var face=EyesTalk32(rig);
            if(Vector3.Dot(side,LightTalk32(face))<0)side=-side;
            startTalk32=lastTalk32=new ViewTalk32(lens);
            for(int i=0;i<2;i++,side=-side){
                var wide=here+toward*1.45f+side*1.75f+Vector3.up*1.64f;
                var close=here+toward*Mathf.Min(span*.65f,1.35f)+side*.82f+Vector3.up*1.54f;
                if(!ClearTalk32(face,wide)||!ClearTalk32(face,close)||!ClearTalk32(startTalk32.eye,wide)||
                   !ClearTalk32(wide,close)||!ClearTalk32(close,startTalk32.eye))continue;
                wideTalk32=new ViewTalk32(wide,FrameWideTalk32(wide,face),38);
                closeTalk32=new ViewTalk32(close,Quaternion.LookRotation(face-close)*Quaternion.Euler(5,0,0),32);
                speakerTalk32=rig;
                headTalk32=props32Dress.Measure(rig.person.skin);
                return true;
            }
            return false;
        }

        bool IntroShotFree()=>ready&&walking&&valleyOn&&On(Valley.Sys.Missions)&&missions13!=null&&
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
            rig.left.Blink(0,look);rig.right.Blink(0,look);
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
            if(dt<=0)return;
            if(speakerTalk32?.head==null||!speakerTalk32.body.gameObject.activeInHierarchy){
                if(!returningTalk32)IntroShotEnd();
                return;
            }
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
                missions13SaidLeft=0;
                missions13Speaker=missions13Heading1=missions13Said1="";
            }
        }

        internal void IntroShotTick(){
            if(introShotVisited&&(player-introShotSite).sqrMagnitude>64)introShotVisited=false;
            if(returningTalk32)return;
            if(!IntroShotFree()){IntroShotEnd();return;}
            if(!AllowedTalk32||Switch30Flying||!On(Valley.Sys.Play)){StopTalk32();return;}
            if(introShotIndex<0){
                int i=missions13Near;
                if(i<0||introShotVisited||shotCamera||missions13SaidLeft>0||missions13Givers==null||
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
            if(!StepTalk32(goal)){IntroShotEnd();return;}
            HoldCamera(lastTalk32.eye,lastTalk32.eye+lastTalk32.turn*Vector3.forward,lastTalk32.fov);
        }

#if AMHERST_TESTS
        internal IEnumerator StartTalk32(){
            while(!ready)yield return null;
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

        float HeroTalk32(Mesh mesh,List<Vector3> points){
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
            void Picture(string name){
                var image=CaptureView();
                File.WriteAllBytes(Path.Combine(folder,"talk32-"+name+".png"),image.EncodeToPNG());
                Destroy(image);
            }
            var end=new WaitForEndOfFrame();
            var mesh=new Mesh();
            var points=new List<Vector3>(60000);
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
                            step=Mathf.Max(step,Vector3.Distance(previous.eye,now.eye));
                            turn=Mathf.Max(turn,Quaternion.Angle(previous.turn,now.turn));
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
                            bool first=!wide&&introShotTime>=1&&introShotTime<wideSecondsTalk32;
                            if(!first&&introShotTime<2.15f)continue;
                            string shot=tag+(first?"-wide":"-close");
                            Picture(shot);
                            float height=FaceTalk32(giver.body.rig,mesh,points);
                            Check(height>=.12f,shot+" face "+height.ToString("P1"));
                            Check(Mathf.Abs(now.fov-(first?38:32))<.1f&&Valley.DayAt(Valley.Hour)==(pass==0),shot+" lens and hour");
                            bool focused=focusTalk32&&focusTalk32.active;
                            float distance=Vector3.Distance(now.eye,EyesTalk32(giver.body.rig));
                            Check(focused==(gfx15.preset>0)&&(!focused||Mathf.Abs(focusTalk32.focusDistance.value-distance)<.01f),
                                shot+" face focus for preset");
                            if(first){
                                float width=HeroTalk32(mesh,points);
                                Check(width<=.25f,shot+" hero width "+width.ToString("P1"));
                                wide=true;
                                continue;
                            }
                            close=true;skip=Time.frameCount;
                            InputSystem.QueueStateEvent(keys,new KeyboardState(Actions.Legacy(Cmd.Select)));
                        }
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
