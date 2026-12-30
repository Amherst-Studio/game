#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Amherst.Net16;
using static Amherst.WorldData;

// -shelter28Probe (with -amherstTest): the whole game of the woods shelter with a virtual pad: find, axe, fell,
// cut, carry, saw, build every stage, save, load, sit. "PROBE PASS/FAIL shelter28 <what> <numbers>", then the
// game quits. Pictures go to AMHERST_SHOTS_DIR. Without an imported model it builds a shelter of boxes.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed class Shelter28Runner:MonoBehaviour{
            IEnumerator Start(){
                while(Game==null||!Game.ready||Game.town.Queued>0)yield return null;
                if(Valley.Has("-shelter28Keys"))yield return Game.Shelter28Keys();
                else yield return Game.Shelter28Probe();
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Shelter28Boot(){
            if(Valley.Probe("-shelter28Probe"))DontDestroyOnLoad(new GameObject("shelter28 probe",typeof(Shelter28Runner)));
        }

        int shelter28Fails,shelter28Picture;
        Gamepad shelter28Pad;
        void Shelter28Check(bool ok,string what,string numbers){
            if(!ok){shelter28Fails++;if(Valley.Has("-shelter28Coop"))coop16Fails++;}
            Debug.Log((ok?"PROBE PASS shelter28 ":"PROBE FAIL shelter28 ")+what+" "+numbers);
        }
        static IEnumerator Shelter28Wait(float seconds){
            // The phone map pauses the game: count real time then.
            for(float t=0;t<seconds;t+=Mathf.Min(.05f,Time.timeScale>0?Time.deltaTime:Time.unscaledDeltaTime))yield return null;
        }
        void Shelter28Stick(Vector2 left,params GamepadButton[] held){
            var state=new GamepadState{leftStick=left};
            foreach(var b in held)state=state.WithButton(b);
            InputSystem.QueueStateEvent(shelter28Pad,state);
        }
        IEnumerator Shelter28Press(GamepadButton button){
            Shelter28Stick(default,button);yield return null;yield return null;
            Shelter28Stick(default);yield return null;yield return null;
        }
        // A neighbour may ring meanwhile and cover the picture: answer "later" (the second answer).
        IEnumerator Shelter28HangUp(){
            var keys=InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Digit2));yield return null;yield return null;
            InputSystem.QueueStateEvent(keys,new KeyboardState());yield return null;yield return null;
            InputSystem.RemoveDevice(keys);
        }
        IEnumerator Shelter28Shot(string name){
            string folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrEmpty(folder))folder=Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(string.IsNullOrEmpty(folder))yield break;
            yield return null;                       // the lens moves on the next frame
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(folder+"/shelter28-"+(shelter28Picture++).ToString("00")+"-"+name+".png");
            yield return null;yield return null;
        }
        // The player from one side: 'turn' radians from straight ahead of them.
        IEnumerator Shelter28Person(string name,float turn,float far){
            var at=data.World(player,0);at.y=walker.position.y;
            var d=Direction(bodyAngle+turn);
            shotCamera=true;shotFov=42;shotEye=at+new Vector3(d.x,0,-d.y)*far+Vector3.up*1.6f;
            shotRotation=Quaternion.LookRotation(at+Vector3.up*1.15f-shotEye);
            yield return Shelter28Shot(name);
            shotCamera=false;
        }
        // Nothing with a trunk in the cleared ground, and what does stand near the front (for the pictures).
        void Shelter28Trunks(string when){
            var round=new List<Vector2>();town.Shelter28List(shelter28Site.centre,30,round);
            foreach(var p in round){
                var l=shelter28Site.Local(p);
                if(l.z>-1&&l.z<16&&Mathf.Abs(l.x)<7)Debug.Log(FormattableString.Invariant($"PROBE shelter28 {when}: trunk at x={l.x:F2} z={l.z:F2}"));
            }
            int in_=town.Shelter28Count(p=>shelter28Site.Cleared(p));
            Shelter28Check(in_==0,"cleared ground, "+when,"trees="+in_);
            foreach(var r in FindObjectsByType<Renderer>()){
                var b=r.bounds;if(b.size.y<4||b.size.x>30)continue;
                var l=shelter28Site.Local(new Vector2(r.transform.position.x,-r.transform.position.z));
                if(l.z>-1&&l.z<12&&Mathf.Abs(l.x)<5)Debug.Log(FormattableString.Invariant($"PROBE shelter28 {when}: object {r.name} at x={l.x:F2} z={l.z:F2} tall={b.size.y:F1}"));
            }
        }
        // The three places the owner's photos were taken from: in front, at a front corner, at one end.
        IEnumerator Shelter28Views(string name){
            var at=new[]{new Vector3(0,1.5f,8.5f),new Vector3(-7.5f,1.7f,5.5f),new Vector3(-7.2f,1.6f,-1.6f)};
            var to=new[]{new Vector3(0,.9f,-2),new Vector3(0,.8f,-2),new Vector3(0,.9f,-2.3f)};
            var views=new[]{"front","corner","end"};
            for(int i=0;i<3;i++){
                var eye=shelter28Site.origin+shelter28Site.turn*at[i];
                eye.y=Mathf.Max(eye.y,data.Height(new Vector2(eye.x,-eye.z))+1.5f);
                shotCamera=true;shotEye=eye;shotFov=58;
                shotRotation=Quaternion.LookRotation(shelter28Site.origin+shelter28Site.turn*to[i]-eye);
                yield return Shelter28Wait(.7f);
                if(name=="finished"&&i==1)yield return Shelter28Corner();
                yield return Shelter28Shot(name+"-"+views[i]);
            }
            shotCamera=false;
            yield return null;
        }
        void Shelter28Put28(Vector2 at,Vector2 look){
            float bearing=Heading((look-at).normalized);
            Teleport(at,bearing);
            walking=true;speed=0;player=lastPose=at;bodyAngle=heading=yaw=bearing;gaze=0;
            parked=shelter28Site.Map(0,70);parkedHeading=bearing;
        }
        IEnumerator Shelter28Go(Vector2 at,Vector2 look){
            Shelter28Put28(at,look);
            yield return Shelter28Wait(.5f);
            while(town.Queued>0)yield return null;
        }
        // Holds the stick towards a point, without ever stepping aside: what a wall has to stop.
        IEnumerator Shelter28Lean(Vector2 to,float seconds){
            for(float t=0;t<seconds&&(player-to).sqrMagnitude>.09f;t+=Time.deltaTime){
                var d=(to-player).normalized;
                Shelter28Stick(new Vector2(Vector2.Dot(d,Direction(heading+Mathf.PI*.5f)),Vector2.Dot(d,Direction(heading))));
                yield return null;
            }
            Shelter28Stick(default);
        }
        // Walks there with the left stick; steps aside when stuck. Returns in shelter28Walked how fast it went.
        float shelter28Walked;
        IEnumerator Shelter28Walk(Vector2 to,float near,float limit){
            float t=0,stuck=0,aside=0,length=0,moving=0;var last=player;
            while(t<limit&&(player-to).magnitude>near){
                var d=(to-player).normalized;
                var f=Direction(heading);var r=Direction(heading+Mathf.PI*.5f);
                var stick=new Vector2(Vector2.Dot(d,r),Vector2.Dot(d,f));
                if(aside>0){aside-=Time.deltaTime;stick=new Vector2(stick.y,-stick.x);}
                Shelter28Stick(stick);
                yield return null;
                float step=(player-last).magnitude;last=player;t+=Time.deltaTime;
                if(aside<=0&&t>1){length+=step;moving+=Time.deltaTime;}
                stuck=step<.2f*Time.deltaTime?stuck+Time.deltaTime:0;
                if(stuck>.5f){stuck=0;aside=.9f;}
            }
            Shelter28Stick(default);
            shelter28Walked=moving>0?length/moving:0;
        }
        IEnumerator Shelter28Frames(Action<float> say){
            int vsync=QualitySettings.vSyncCount,rate=Application.targetFrameRate;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            var ms=new List<float>(600);
            yield return Shelter28Wait(1.5f);
            for(int i=0;i<400;i++){ms.Add(Time.unscaledDeltaTime*1000);yield return null;}
            QualitySettings.vSyncCount=vsync;Application.targetFrameRate=rate;
            ms.Sort();
            say(ms[ms.Count/2]);
        }
        IEnumerator Shelter28Cost(string when){
            var eye=shelter28Site.origin+shelter28Site.turn*new Vector3(-5,2.2f,11);
            shotCamera=true;shotEye=eye;shotFov=60;shotRotation=Quaternion.LookRotation(shelter28Site.World(0,.8f,-2)-eye);
            float with=0,without=0;
            for(int i=0;i<2;i++){
                shelter28View.root.SetActive(false);shelter28Root.SetActive(false);
                yield return Shelter28Frames(v=>without+=v/2);
                shelter28View.root.SetActive(true);shelter28Root.SetActive(true);
                yield return Shelter28Frames(v=>with+=v/2);
            }
            shotCamera=false;
            Shelter28Check(with-without<2,"frame "+when,FormattableString.Invariant($"without={without:F2}ms with={with:F2}ms"));
        }

        void Shelter28PadUp(){
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var host=Pad16.Host;
            host.Swim21PadOwn();                    // the pad's own probe must not start and drive too
            host.pad16Probe=true;
            shelter28Pad=InputSystem.AddDevice<Gamepad>();
            host.pad16Virtual=shelter28Pad;
        }
        // Use the live third-person camera. Test the segment independently of the clearing rule.
        IEnumerator Shelter28SawCamera(){
            shotCamera=false;yield return Shelter28Wait(.3f);
            var eye=lens.transform.position;var head=activePerson.head.position;
            var a=new Vector2(eye.x,-eye.z);var d=new Vector2(head.x,-head.z)-a;
            int trees=town.Shelter28Count(p=>{
                float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude));
                return (p-a-d*t).sqrMagnitude<.45f*.45f;
            });
            string obstacle="";
            foreach(var hit in Physics.RaycastAll(eye,head-eye,(head-eye).magnitude,~0,QueryTriggerInteraction.Ignore)){
                if(hit.transform.IsChildOf(walker)||hit.transform.IsChildOf(shelter28SawHeld.transform))continue;
                obstacle=hit.transform.name;break;
            }
            Shelter28Check(trees==0&&obstacle==""&&shelter28Doing==Shelter28Job.Saw,"saw camera clear",$"stems={trees} hit={obstacle} lens={eye}");
            yield return Shelter28Shot("saw-normal-camera");
        }
        IEnumerator Shelter28Corner(){
            Renderer nearest=null;float best=float.PositiveInfinity;
            var blocked=new List<Renderer>();
            foreach(var r in FindObjectsByType<Renderer>()){
                if(!r.enabled||r.forceRenderingOff||r.bounds.size.sqrMagnitude>900)continue;
                float distance=r.bounds.SqrDistance(shotEye);
                if(distance<best){nearest=r;best=distance;}
                if(distance<2.25f&&r.transform.root.name=="Doe")blocked.Add(r);
            }
            if(nearest)Debug.Log($"PROBE shelter28 finished-corner nearest={nearest.transform.root.name}/{nearest.name} metres={Mathf.Sqrt(best):F3}");
            if(blocked.Count==0)yield break;
            yield return Shelter28Shot("finished-corner-before");
            foreach(var r in blocked)if(r)r.forceRenderingOff=true;
            yield return Shelter28Shot("finished-corner-clear");
            foreach(var r in blocked)if(r)r.forceRenderingOff=false;
        }
        IEnumerator Shelter28HitView(Solid8Shape tree,Vector2 side,string distance){
            // Wait for a real button-driven impact. Sample the posed tool after LateUpdate.
            for(float t=0;t<.5f&&shelter28Chopped<.2f;t+=Time.deltaTime)yield return null;
            yield return new WaitForEndOfFrame();
            bool measured=Shelter28Bark(tree,side,out var bark,out float width,out var turn);
            float gap=Vector3.Distance(shelter28AxeHeld.transform.TransformPoint(Shelter28Blade),bark);
            Shelter28Check(measured&&shelter28AxeHeld.activeInHierarchy&&gap<.025f,"edge at bark "+distance,$"gap={gap:F3} phase={shelter28Chopped:F3}");
            var right=turn*Vector3.right;
            shotCamera=true;shotFov=44;shotEye=bark+right*2.7f+turn*Vector3.forward*.6f+Vector3.up*.33f;
            shotRotation=Quaternion.LookRotation(bark+turn*Vector3.forward*.45f-shotEye);
            yield return Shelter28Shot("chop-hit-"+distance);
            yield return Shelter28Wait(.08f);
            town.Shelter28Wood(tree,out _,out int kind);
            string species=kind==1?"pine":kind==0?"broadleaf":"other";
            var mark=shelter28Marks.Find(m=>m.go.activeInHierarchy&&(m.bark-bark).sqrMagnitude<.02f);
            float cut=mark==null?999:Vector3.Distance(mark.go.transform.TransformPoint(mark.vertices[13]),bark);
            float span=mark==null?999:mark.wedge.bounds.size.x;
            Shelter28Check(measured&&cut<.015f&&span<=width&&span>0,"notch "+species,$"gap={cut:F3} notch={span:F3} wood={width:F3}");
            shotEye=bark+turn*new Vector3(.38f,.19f,.54f);shotRotation=Quaternion.LookRotation(bark-shotEye);
            yield return Shelter28Shot("notch-"+species);shotCamera=false;
        }
        IEnumerator Shelter28CheckHammer(){
            float worst=0;bool held=true;int frames=0;
            shelter28Since=0;
            do{
                yield return null;yield return new WaitForEndOfFrame();
                held&=shelter28HammerHeld.activeInHierarchy;
                var grip=shelter28HammerHeld.transform.TransformPoint(Shelter28HammerGrip);
                worst=Mathf.Max(worst,Vector3.Distance(grip,Shelter28Palm(activePerson.right)));frames++;
            }while(shelter28Since<Shelter28Swing&&frames<120);
            Shelter28Check(held&&worst<.03f&&shelter28Since>=Shelter28Swing,"hammer stays in palm",$"frames={frames} worst={worst:F3}");
        }
        IEnumerator Shelter28SeatedViews(){
            int original=traveler;
            foreach(bool female in new[]{false,true}){
                int index=Array.FindIndex(travelers,r=>r.person.female==female);
                string who=female?"woman":"man";
                if(index<0){Shelter28Check(false,"sitting "+who,"missing rig");continue;}
                ChooseTraveler(index);yield return Shelter28Wait(.4f);yield return new WaitForEndOfFrame();
                float floorY=shelter28Site.origin.y;
                float Sole(BodySide s)=>Mathf.Min(s.ankle.position.y-s.heelHeight,s.toe.position.y-s.toeHeight)-floorY;
                float left=Sole(activePerson.left),right=Sole(activePerson.right),hips=activePerson.pelvis.position.y-floorY;
                Shelter28Check(shelter28Doing==Shelter28Job.Sit&&Mathf.Abs(left)<.035f&&Mathf.Abs(right)<.035f&&hips>.51f&&hips<.63f,
                    "seated "+who,$"left={left:F3} right={right:F3} hips={hips:F3}");
                var seat=activePerson.pelvis.position;
                shotCamera=true;shotFov=47;shotEye=seat+shelter28Site.turn*new Vector3(1.4f,.24f,1.65f);
                shotRotation=Quaternion.LookRotation(seat+Vector3.up*.1f-shotEye);
                yield return Shelter28Shot("sitting-"+who);shotCamera=false;
            }
            ChooseTraveler(original);
        }
        // The smoke break: light it, draw, breathe out, rest, put it out. A man and a woman, from the side and through their eyes.
        IEnumerator Break61Views(){
            int original=traveler;
            var turn=shelter28Site.turn;
            // The characters change on one seat here; nobody is to be left standing on it.
            var before61=Array.ConvertAll(Switch30Lives,l=>l.away);
            foreach(var l in Switch30Lives)l.away=float.MaxValue;
            int man=Array.FindIndex(travelers,r=>!r.person.female),woman=Array.FindIndex(travelers,r=>r.person.female);
            // Everybody has another face: the lips are checked on all of them, the rest on one man and one woman.
            for(int index=0;index<travelers.Length;index++){
                bool female=travelers[index].person.female,full=index==man||index==woman;
                string who=index==man?"man":index==woman?"woman":"traveler"+index;
                ChooseTraveler(index);yield return Shelter28Wait(.6f);
                Shelter28Check(!Break61Smoking&&shelter28Prompt.Contains("Smoke break"),"smoke break offered "+who,shelter28Prompt);
                yield return Shelter28Press(GamepadButton.West);
                yield return null;yield return new WaitForEndOfFrame();
                var s=break61Sets[break61Sets.Length-1];
                Shelter28Check(Break61Smoking&&s!=null&&s.root.gameObject.activeSelf,"smoke break starts "+who,$"doing={shelter28Doing}");
                if(!Break61Smoking||s==null)continue;
                float worst=0,jump=0,lips=9,step=0;var before=Vector3.zero;bool seen=false;
                IEnumerator Until(float time){
                    seen=false;                          // the frames of a picture were not counted
                    for(float real=Time.realtimeSinceStartup;s.time<time&&Break61Smoking&&Time.realtimeSinceStartup-real<30;){
                        yield return new WaitForEndOfFrame();
                        var gap=Break61Gap(activePerson.right);
                        if(s.paper.gameObject.activeSelf){
                            var line=s.emberEnd-s.mouthEnd;
                            worst=Mathf.Max(worst,Vector3.Cross(gap-s.mouthEnd,line.normalized).magnitude);
                            if(seen&&Time.deltaTime<.05f){step=Vector3.Distance(gap,before)/Mathf.Max(.001f,Time.deltaTime);jump=Mathf.Max(jump,step);}
                            before=gap;seen=true;
                        }
                        lips=Mathf.Min(lips,Vector3.Distance(s.mouthEnd,Break61Mouth(activePerson,out _)));
                    }
                }
                IEnumerator Shot(string what,Vector3 from,float fov){
                    var face=activePerson.head.position;
                    shotCamera=true;shotFov=fov;shotEye=face+turn*from;shotRotation=Quaternion.LookRotation(face-Vector3.up*(what=="rest"?.28f:.02f)-shotEye);
                    yield return Shelter28Shot("smoke-"+who+"-"+what);shotCamera=false;
                }
                var side=new Vector3(.95f,.02f,1.05f);
                if(full){
                yield return Until(2.35f);yield return Shot("light",side,32);
                yield return Until(3.7f);yield return Shot("first-breath",side,38);
                yield return Until(Break61First+2);yield return Shot("rest",new Vector3(1.1f,.1f,1.35f),44);
                }
                yield return Until(Break61First+5.8f);yield return Shot("draw",side,30);
                if(index==man){yield return Until(Break61First+Break61Round+5.8f);yield return Shot("draw-front",new Vector3(.12f,.02f,1.2f),30);}
                if(full){
                yield return Until(s.time+1.9f);yield return Shot("breath",side,40);
                bool eyes=onFootView;onFootView=true;
                yield return Until(s.time+2);yield return Shelter28Shot("smoke-"+who+"-eyes-rest");
                yield return Until(s.time+3.1f);yield return Shelter28Shot("smoke-"+who+"-eyes");
                onFootView=eyes;
                }
                Shelter28Check(lips<.008f,"cigarette reaches the lips "+who,FormattableString.Invariant($"closest_mm={1000*lips:F1}"));
                Shelter28Check(worst<.006f,"cigarette stays between the fingers "+who,FormattableString.Invariant($"off_mm={1000*worst:F1}"));
                Shelter28Check(jump<2.2f,"the hand moves without a jump "+who,FormattableString.Invariant($"fastest={jump:F2} m/s"));
                yield return Shelter28Press(GamepadButton.West);
                for(float t=0;t<12&&Break61Smoking;t+=Time.deltaTime)yield return null;
                yield return null;yield return null;
                Shelter28Check(!Break61Smoking&&!s.root.gameObject.activeSelf&&shelter28Doing==Shelter28Job.Sit,"put out, still sitting "+who,$"doing={shelter28Doing} time={s.time:F1}");
            }
            // Getting up in the middle of it leaves nothing in the hand.
            yield return Shelter28Press(GamepadButton.West);yield return Shelter28Wait(2);
            bool lit=Break61Smoking;
            Shelter28Stick(new Vector2(0,1));yield return Shelter28Wait(.3f);Shelter28Stick(default);yield return null;yield return null;
            Shelter28Check(lit&&!Break61Smoking&&!break61Sets[break61Sets.Length-1].root.gameObject.activeSelf,"getting up ends the smoke break",$"lit={lit} doing={shelter28Doing}");
            yield return Shelter28Go(Shelter28SeatMap(1)+(shelter28Site.Map(0,1)-shelter28Site.centre).normalized*.9f,Shelter28SeatMap(1));
            yield return Shelter28Press(GamepadButton.DpadRight);yield return Shelter28Wait(.7f);
            ChooseTraveler(original);
            for(int i=0;i<before61.Length;i++)Switch30Lives[i].away=before61[i];
        }
        IEnumerator Shelter28Probe(){
            Shelter28PadUp();
            page=0;
            bool boxes=Shelter28Kit.Load()==null;
            if(boxes)Shelter28Kit.Made=Shelter28Boxes();
            // A clean start, whatever an earlier run left.
            Shelter28Dispose();shelter28State=new Shelter28State();U4Save.Set(Shelter28Key,null);
            Shelter28Setup();
            Shelter28Check(shelter28View!=null,"model",boxes?"boxes made by the probe":"imported parts="+shelter28Kit.parts.Length);
            if(shelter28View==null){Application.Quit();yield break;}
            var centre=shelter28Site.centre;
            yield return Shelter28Go(shelter28Site.Map(0,30),centre);
            Shelter28Check(!shelter28State.found,"not found from 30 m","found="+shelter28State.found);

            // The place.
            float back=shelter28Site.backGround,front=shelter28Site.frontGround,floorY=shelter28Site.origin.y;
            var normal=shelter28Site.turn*Vector3.forward;
            Shelter28Check(front<=back&&floorY-front>.15f&&floorY-front<1.2f,"site",FormattableString.Invariant(
                $"floor={floorY:F2} front={front:F2} back={back:F2} facing=({normal.x:F2} east,{normal.z:F2} north) slope={(back-front)/Shelter28Site.Deep*100:F0}%"));
            int inside=town.Shelter28Count(p=>shelter28Site.Cleared(p));
            Shelter28Trunks("first sight");
            int sawTrees=town.Shelter28Count(q=>(q-Shelter28Horse).sqrMagnitude<9||(q-Shelter28SawSpot).sqrMagnitude<9);
            Shelter28Check(sawTrees==0,"three metres round sawing","trees="+sawTrees);
            var near=new List<Vector2>();town.Shelter28List(centre,75,near);
            Shelter28Check(inside==0&&near.Count>=8,"trees",$"inside={inside} within75m={near.Count}");

            // Find it.
            yield return Shelter28Go(shelter28Site.Map(3,17),centre);
            Shelter28Check(shelter28State.found,"found on coming close","goal='"+shelter28Goal+"'");
            yield return Shelter28Views("ruin");
            page=1;yield return Shelter28Wait(.5f);mapCenter=centre;zoom=.6f;yield return Shelter28Wait(.5f);
            yield return Shelter28Shot("map");
            page=0;yield return Shelter28Wait(.3f);
            yield return Shelter28Cost("ruin");

            // The axe.
            yield return Shelter28Go(Shelter28AxeSpot+(Shelter28AxeSpot-centre).normalized*1.1f,Shelter28AxeSpot);
            Shelter28Check(shelter28Prompt.Contains("Take the axe"),"axe prompt","'"+shelter28Prompt+"'");
            yield return Shelter28Shot("axe");
            yield return Shelter28Press(GamepadButton.DpadRight);
            yield return Shelter28Wait(.3f);
            Shelter28Check(shelter28State.axe,"axe taken","axe="+shelter28State.axe);
            yield return Shelter28Go(shelter28Site.Map(0,4),centre);
            yield return Shelter28Wait(.3f);
            Shelter28Check(shelter28AxeHeld.activeSelf||!shelter28State.axe,"the axe stays in sight between trees",$"busy={shelter28Busy}");
            Shelter28Check(!Shelter28Hands,"hands free where there is nothing to chop",$"busy={shelter28Busy} prompt='{shelter28Prompt}'");

            // Five trees.
            int boardsNeeded=0;foreach(var t in shelter28Tasks)boardsNeeded+=t.wood;
            int trees=Mathf.CeilToInt(boardsNeeded/(2f*shelter28PerLog));
            float fellStart=Time.time;int felled=0,presses=0;var gone=new List<Vector2>();
            for(int tries=0;felled<trees&&tries<trees*3;tries++){
                town.Shelter28List(centre,70,near);
                Vector2 stem=default;bool have=false;
                int wantKind=felled==0?1:felled==1?0:-1;
                foreach(var p in near){
                    if(shelter28Site.Inside(p,4)||gone.Contains(p)||!town.Shelter28Nearest(p,.3f,out var candidate))continue;
                    if(felled==0&&(p-Shelter28AxeSpot).magnitude<9)continue;
                    if(wantKind>=0){
                        town.Shelter28Wood(candidate,out _,out int kind);
                        if(kind!=wantKind)continue;
                    }
                    var approach=p+(centre-p).normalized*(candidate.r+(felled==0?.32f:felled==1?1.28f:.75f));
                    if(felled==0&&town.Shelter28Nearest(p+(centre-p).normalized*(candidate.r+3),1.3f,out _))continue;
                    if(!town.Shelter28Nearest(approach,1.3f,out var selected)||selected.c!=p)continue;
                    stem=p;have=true;break;
                }
                if(!have)break;
                gone.Add(stem);
                var side=(centre-stem).normalized;
                if(!town.Shelter28Nearest(stem,.3f,out var tree))continue;
                yield return Shelter28Go(stem+side*(tree.r+(felled==0?.32f:felled==1?1.28f:.75f)),stem);
                if(felled==0){
                    int own=arms29Own;
                    for(int row=1;row<Arms29.Count;row++){
                        if(row==Shelter28Ax)continue;
                        arms29Own|=1<<row;Arms29Draw(row);
                        yield return Shelter28Press(GamepadButton.West);
                        yield return Shelter28Wait(.25f);
                        Shelter28Check(arms29Held==row&&!Shelter28Hands&&!shelter28AxeHeld.activeSelf&&shelter28State.notches.Count==0&&shelter28Strike==0,
                            "no chopping with "+Arms29.Rows[row].name,$"held={arms29Held} points={shelter28Points}");
                        Shelter28Check(shelter28Prompt.StartsWith("Empty your hands"),"says why with "+Arms29.Rows[row].name,shelter28Prompt);
                    }
                    Arms29Draw(0);arms29Own=own;yield return Shelter28Wait(.5f);
                    shelter28State.axe=false;shelter28Version++;
                    yield return Shed133BuyAndWalk(tree);
                }
                int had=shelter28State.stumps.Count;
                float points=0;
                for(int i=0;i<10&&shelter28State.stumps.Count==had;i++){
                    if(i==1&&felled<2){
                        player=lastPose=stem+side*(tree.r+(felled==0?.32f:1.28f));
                        yield return null;
                        float start=(player-stem).magnitude-tree.r;
                        Shelter28Check(Mathf.Abs(start-(felled==0?.32f:1.28f))<.06f,"strike start","metres="+start);
                    }
                    yield return Shelter28Press(GamepadButton.West);presses++;
                    if(i==1&&felled<2)yield return Shelter28HitView(tree,side,felled==0?"near":"far");
                    if(i==1)points=Shelter28Notched;
                    if(i==1&&felled==0){
                        yield return Shelter28HangUp();yield return Shelter28Shot("felling-notch");
                        yield return Shelter28Wait(.5f);
                        yield return Shelter28Person("chop-ready",1.9f,3);
                        foreach(var (turn,view,wait) in new[]{(1.6f,"chop-back",.09f),(1.6f,"chop-hit",.22f),(.5f,"chop-front",.22f)}){
                            yield return Shelter28Wait(.5f);
                            shelter28Chopped=0;shelter28Since=0;
                            float clock=0;while(clock<wait){clock+=Time.deltaTime;yield return null;}
                            yield return Shelter28Person(view,turn,3);
                        }
                        Shelter28Check(shelter28AxeHeld.activeSelf&&Shelter28Hands,"the axe is in the hands at the tree",$"busy={shelter28Busy}");
                        Shelter28Check(Shelter28Building,"the building song may play",$"near={shelter28Near}");
                    }
                    yield return Shelter28Wait(.55f);
                }
                if(shelter28State.stumps.Count==had){Debug.Log("PROBE shelter28 could not fell at "+stem+" prompt '"+shelter28Prompt+"'");continue;}
                if(felled==0){
                    Shelter28Check(points==3,"a blow in rhythm counts double",$"points after two={points}");
                    yield return Shelter28Wait(.9f);
                    var look=shelter28Site.World(0,0,0);
                    var foot=data.World(stem);
                    var across=Vector3.Cross(Vector3.up,shelter28Trunks[0].dir);
                    shotCamera=true;shotFov=62;shotEye=foot+across*11-shelter28Trunks[0].dir*1+Vector3.up*3.5f;
                    shotRotation=Quaternion.LookRotation(foot+shelter28Trunks[0].dir*4+Vector3.up*3-shotEye);
                    yield return Shelter28Shot("felling-falling");
                    shotCamera=false;
                }
                float waited=0;
                while(Shelter28Standing>0&&waited<10){waited+=Time.deltaTime;yield return null;}
                var trunk=shelter28Trunks.Count>0?shelter28Trunks[shelter28Trunks.Count-1]:null;
                Shelter28Check(trunk!=null&&trunk.down,"tree "+(felled+1)+" falls and lies",FormattableString.Invariant(
                    $"seconds={waited:F1} angle={(trunk==null?0:Vector3.Angle(trunk.go.transform.up,Vector3.up)):F0} height={(trunk==null?0:trunk.height):F1} knocked={trunk?.knocked}"));
                if(trunk==null)continue;
                var dir=new Vector2(trunk.dir.x,-trunk.dir.z);
                Shelter28Check(Vector2.Dot(dir,(stem-(stem+side)).normalized)>.9f,"falls away from the notch",FormattableString.Invariant($"dot={Vector2.Dot(dir,-side):F2}"));
                felled++;
                var mid=stem+dir*Mathf.Min(3,trunk.height*.5f);
                yield return Shelter28Go(mid+new Vector2(-dir.y,dir.x)*1.1f,mid);
                if(felled==1){
                    shotCamera=true;shotFov=62;shotEye=data.World(mid+new Vector2(-dir.y,dir.x)*6,3);
                    shotRotation=Quaternion.LookRotation(data.World(mid,.5f)-shotEye);
                    yield return Shelter28Shot("felling-lying");
                    shotEye=trunk.foot+Vector3.Cross(Vector3.up,trunk.dir)*1.6f-trunk.dir*1.2f+Vector3.up*.73f;
                    shotRotation=Quaternion.LookRotation(trunk.foot+trunk.dir*.42f-shotEye);shotFov=47;
                    yield return Shelter28Shot("stump-end");
                    Shelter28Check(trunk.cuts!=null&&trunk.cuts.Count>0,"wood clipped and capped","meshes="+trunk.cuts?.Count);
                    shotCamera=false;
                }
                int logs=shelter28State.logs.Count;
                for(int i=0;i<2;i++){yield return Shelter28Press(GamepadButton.West);presses++;yield return Shelter28Wait(.55f);}
                Shelter28Check(shelter28State.logs.Count==logs+2,"two blows make two logs",$"logs={shelter28State.logs.Count} before={logs} prompt='{shelter28Prompt}'");
            }
            Shelter28Check(felled==trees,"felled",FormattableString.Invariant($"trees={felled}/{trees} blows={presses} seconds={Time.time-fellStart:F0}"));

            // Carry and saw.
            int sawn=0;float carryPace=0,freePace=0;
            yield return Shelter28Go(shelter28Site.Map(0,14),centre);
            yield return Shelter28Walk(shelter28Site.Map(0,6),.4f,12);freePace=shelter28Walked;
            while(shelter28State.logs.Count>0&&sawn<14){
                var log=shelter28State.logs[0];var at=new Vector2(log.x,log.z);
                yield return Shelter28Go(at+(centre-at).normalized*.9f,at);
                yield return Shelter28Press(GamepadButton.DpadRight);
                yield return Shelter28Wait(.2f);
                if(shelter28Carry<0){Shelter28Check(false,"shoulder a log",$"prompt='{shelter28Prompt}' log={at} player={player}");break;}
                if(sawn==0){
                    var start=player;
                    yield return Shelter28Walk(start+(centre-start).normalized*6,.5f,12);carryPace=shelter28Walked;
                    yield return Shelter28Shot("carrying");
                    yield return Shelter28Wait(.2f);
                    yield return Shelter28Person("carry-front",.35f,3.2f);
                    yield return Shelter28Person("carry-side",1.57f,3.2f);
                    yield return Shelter28Person("carry-back",2.7f,3.2f);
                    Shelter28Stick(new Vector2(0,1));yield return Shelter28Wait(.6f);
                    yield return Shelter28Person("carry-walking",-1.57f,3.4f);
                    Shelter28Stick(default);
                    Shelter28Check(carryPace>.3f&&carryPace<freePace*.8f,"a log slows the walk",FormattableString.Invariant($"carrying={carryPace:F2} free={freePace:F2} m/s"));
                }
                // A map jump puts a carried log down: shoulder it again after ours.
                int carried=shelter28Carry;
                yield return Shelter28Go(Shelter28Horse+(Shelter28Horse-centre).normalized*1.3f,Shelter28Horse);
                if(shelter28Carry<0){shelter28Carry=carried;Shelter28Do(3,carried,0,0);yield return Shelter28Wait(.2f);}
                yield return Shelter28Press(GamepadButton.DpadRight);
                yield return Shelter28Wait(.2f);
                if(shelter28Doing!=Shelter28Job.Saw){Shelter28Check(false,"start sawing",$"prompt='{shelter28Prompt}'");break;}
                int boards=shelter28State.boards;
                for(int i=0;i<Shelter28Strokes+2&&shelter28Doing==Shelter28Job.Saw;i++){
                    Shelter28Stick(new Vector2(i%2==0?-1:1,0));
                    yield return Shelter28Wait(.3f);
                    if(sawn==0&&i==3){
                        yield return Shelter28SawCamera();
                        var eye=data.World(Shelter28Horse,1.7f)+shelter28Site.turn*new Vector3(2.4f,0,2.2f);
                        shotCamera=true;shotFov=60;shotEye=eye;shotRotation=Quaternion.LookRotation(data.World(Shelter28Horse,.9f)-eye);
                        yield return Shelter28Shot("sawing");
                        shotCamera=false;
                        yield return Shelter28Person("saw-side",1.5f,2.6f);
                        yield return Shelter28Person("saw-front",.5f,2.6f);
                    }
                }
                Shelter28Stick(default);yield return Shelter28Wait(.2f);
                if(shelter28State.boards!=boards+shelter28PerLog){Shelter28Check(false,"saw a log",$"boards={shelter28State.boards} before={boards} stroke={shelter28Stroke}");break;}
                sawn++;
            }
            Shelter28Check(shelter28State.boards>=boardsNeeded,"carried and sawn",$"logs={sawn} boards={shelter28State.boards} needed={boardsNeeded}");

            // Build: the first job with every blow mistimed, then straightened.
            int money=StreetCash,done=0,stageSeen=0;float buildStart=Time.time;
            var spot=shelter28Site.Map(0,1.7f);
            yield return Shelter28Go(spot,centre);
            while(Shelter28NextTask()>=0&&done<60){
                int next=Shelter28NextTask();var task=shelter28Tasks[next];
                if((player-spot).sqrMagnitude>1||shelter28Doing!=Shelter28Job.None)yield return Shelter28Go(spot,centre);
                yield return Shelter28Press(GamepadButton.DpadRight);
                yield return Shelter28Wait(.15f);
                if(shelter28Doing!=Shelter28Job.Hammer){Shelter28Check(false,"place "+task.kind,$"prompt='{shelter28Prompt}' boards={shelter28State.boards}");break;}
                if(done==1||task.stage!=stageSeen&&task.stage>1){
                    var eye=shelter28Site.World(-3.5f,2.2f,6);
                    shotCamera=true;shotFov=60;shotEye=eye;shotRotation=Quaternion.LookRotation(shelter28Site.World(0,.8f,-2)-eye);
                    yield return Shelter28Shot("building-stage"+task.stage);
                    shotCamera=false;
                }
                stageSeen=task.stage;
                if(done==1){
                    yield return Shelter28Wait(.4f);
                    yield return Shelter28Person("hammer-side",1.6f,3);
                    shelter28Since=0;
                    for(float t=0;t<.1f;t+=Time.deltaTime)yield return null;
                    yield return Shelter28Person("hammer-back",1.6f,3);
                    yield return Shelter28CheckHammer();
                }
                yield return Shelter28Nails(done!=0);
                if(done==0){
                    int bent=shelter28State.crooked.Count;
                    Shelter28Check(bent==task.parts.Count,"bad timing leaves it crooked",$"crooked={bent} parts={task.parts.Count}");
                    var w=shelter28View.root.transform.TransformPoint(shelter28View.Box(task.parts[0]).center);
                    yield return Shelter28Go(new Vector2(w.x,-w.z)+(spot-centre).normalized*.5f,new Vector2(w.x,-w.z));
                    Shelter28Check(shelter28Prompt.Contains("Straighten"),"straighten prompt","'"+shelter28Prompt+"'");
                    yield return Shelter28Press(GamepadButton.DpadRight);
                    yield return Shelter28Wait(.15f);
                    yield return Shelter28Nails(true);
                    Shelter28Check(shelter28State.crooked.Count==0,"straightened",$"crooked={shelter28State.crooked.Count}");
                }
                done++;
            }
            yield return Shelter28Wait(1);
            Shelter28Check(Shelter28NextTask()<0,"every stage built",FormattableString.Invariant($"jobs={done}/{shelter28Tasks.Count} crooked={shelter28State.crooked.Count} seconds={Time.time-buildStart:F0}"));
            Shelter28Check(!Shelter28Building,"the building song ends with the last nail",$"paid={shelter28State.paid}");
            Shelter28Check(StreetCash==money+Shelter28Pay,"paid once",$"before={money} after={StreetCash}");

            // Onto the floor by the steps.
            yield return Shelter28Go(shelter28Site.Map(0,2.6f),centre);
            yield return Shelter28Walk(shelter28Site.Map(0,-1.6f),.35f,9);
            yield return Shelter28Wait(.5f);
            Shelter28Check(Mathf.Abs(walker.position.y-shelter28Site.origin.y)<.12f,"walks up onto the floor",FormattableString.Invariant(
                $"feet={walker.position.y:F2} floor={shelter28Site.origin.y:F2} at={shelter28Site.Local(player)}"));

            Shelter28Check(!Shelter28Hands,"hands free once it is built",$"hands={Shelter28Hands}");
            // Walls stop a walker: the back wall from both sides, a front half wall from outside.
            foreach(var (name,from,to) in new[]{("back wall from inside",new Vector2(.4f,-2.4f),new Vector2(.4f,-5.8f)),
                    ("back wall from behind",new Vector2(-.4f,-5.9f),new Vector2(-.4f,-2.4f)),("front half wall",new Vector2(2.5f,2.2f),new Vector2(2.5f,-1.8f))}){
                yield return Shelter28Go(shelter28Site.Map(from.x,from.y),shelter28Site.Map(to.x,to.y));
                yield return Shelter28Lean(shelter28Site.Map(to.x,to.y),3.5f);
                var l=shelter28Site.Local(player);
                float wall=from.y<-Shelter28Site.Deep||to.y<-Shelter28Site.Deep?-Shelter28Site.Deep:0;
                Shelter28Check(from.y>wall?l.z>wall-.05f:l.z<wall+.05f,"stopped by the "+name,FormattableString.Invariant($"at=({l.x:F2},{l.z:F2}) wall={wall:F1}"));
                Shelter28Stick(default);
            }
            // The camera stays under the roof and on this side of the walls.
            yield return Shelter28Go(shelter28Site.Map(0,-2.9f),shelter28Site.Map(0,3));
            yield return Shelter28Wait(1.5f);
            {
                var e=shelter28View.root.transform.InverseTransformPoint(lens.transform.position);
                Shelter28Check(e.z>-Shelter28Site.Deep-.1f&&e.y<2.1f+(e.z+Shelter28Site.Deep)/Shelter28Site.Deep,"the camera stays inside",FormattableString.Invariant($"lens=({e.x:F2},{e.y:F2},{e.z:F2})"));
                yield return Shelter28Shot("camera-inside");
            }

            // Save, load: built, felled, paid stay so.
            Shelter28Save();U4Save.Flush();
            string saved=U4Save.Get(Shelter28Key);
            int stumps=shelter28State.stumps.Count,placed=shelter28State.placed.Count,cash=StreetCash;
            yield return Shelter28Go(shelter28Site.centre+new Vector2(1500,900),centre);
            Shelter28Check(arms29Held==Shelter28Ax&&Arms29Owns(Shelter28Ax),"own ax returned after building",$"held={arms29Held}");
            Arms29Choose(0);
            Shelter28Dispose();shelter28State=new Shelter28State();
            Shelter28Start();Shelter28Load();
            yield return Shelter28Go(shelter28Site.Map(0,14),shelter28Site.centre);
            yield return Shelter28Wait(1);
            int back2=0;foreach(var s in shelter28State.stumps){var p=new Vector2(s.x,-s.z);back2+=town.Shelter28Count(q=>(q-p).sqrMagnitude<.003f);}
            Shelter28Check(saved!=null&&shelter28State.stumps.Count==stumps&&shelter28State.placed.Count==placed&&Shelter28Built,"load",
                $"stumps={shelter28State.stumps.Count}/{stumps} parts={shelter28State.placed.Count}/{placed} bytes={saved?.Length}");
            Shelter28Check(back2==0&&stumps>0,"felled trees stay away",$"standing_again={back2} of {stumps}");
            Shelter28Check(StreetCash==cash,"no second pay",$"before={cash} after={StreetCash}");

            // Sit: two townspeople, then the player between them.
            yield return Shelter28Go(shelter28Site.Map(0,16),shelter28Site.centre+(shelter28Site.centre-shelter28Site.Map(0,16)));
            Shelter28Sitters(true);
            yield return Shelter28Wait(1);
            int sitting=0;
            for(int i=0;i<4;i++)if(Shelter28Taken(i))sitting++;
            Shelter28Check(sitting>=2,"townspeople sit",$"seats_taken={sitting}");
            yield return Shelter28Go(Shelter28SeatMap(1)+(spot-centre).normalized*.9f,Shelter28SeatMap(1));
            yield return Shelter28Press(GamepadButton.DpadRight);
            yield return Shelter28Wait(1);
            Shelter28Check(shelter28Doing==Shelter28Job.Sit,"the player sits",$"doing={shelter28Doing} prompt='{shelter28Prompt}'");
            {
                var eye=shelter28Site.World(-.6f,1.5f,3.4f);
                shotCamera=true;shotFov=60;shotEye=eye;shotRotation=Quaternion.LookRotation(shelter28Site.World(-.6f,.7f,-3.6f)-eye);
                yield return Shelter28Shot("sitting");
                shotCamera=false;
            }
            yield return Shelter28SeatedViews();
            yield return Break61Views();
            Shelter28Stick(new Vector2(0,1));yield return Shelter28Wait(.3f);Shelter28Stick(default);
            Shelter28Check(shelter28Doing==Shelter28Job.None,"and gets up",$"doing={shelter28Doing}");
            yield return Shelter28Go(shelter28Site.Map(0,18),shelter28Site.centre);
            yield return Shelter28Views("finished");
            Shelter28Trunks("back after loading");
            yield return Shelter28Cost("finished");

            Debug.Log($"PROBE shelter28 fails={shelter28Fails}");
            Debug.Log("AMHERST shelter28 probe done");
            yield return Shelter28Wait(1);
            Application.Quit();
        }
        // Three blows at the middle of the swing, or three at its end.
        IEnumerator Shelter28Nails(bool good){
            for(int i=0,tries=0;i<3&&tries++<8&&shelter28Doing==Shelter28Job.Hammer;i++){
                yield return Shelter28Wait(.4f);
                int struck=shelter28Struck;
                for(float t=0;t<4&&shelter28Doing==Shelter28Job.Hammer;t+=Time.deltaTime){
                    // A frame or two pass between the press and the blow.
                    float soon=Mathf.PingPong((shelter28Clock+2*Time.deltaTime)/Shelter28Sweep,1);
                    if(good?Mathf.Abs(soon-.5f)<.05f:Mathf.Abs(soon-.5f)>.4f)break;
                    yield return null;
                }
                yield return Shelter28Press(GamepadButton.West);
                if(shelter28Struck==struck&&shelter28Doing==Shelter28Job.Hammer)i--;
            }
            yield return Shelter28Wait(.3f);
        }

        // ------------------------------------------------------------ keyboard and mouse: one tree, one log, one board, one part
        Keyboard shelter28Keyboard;Mouse shelter28Mouse;
        IEnumerator Shelter28Key28(Key key){
            InputSystem.QueueStateEvent(shelter28Keyboard,new KeyboardState(key));yield return null;yield return null;
            InputSystem.QueueStateEvent(shelter28Keyboard,new KeyboardState());yield return null;yield return null;
        }
        IEnumerator Shelter28Click(float drag){
            var at=new Vector2(Screen.width*.5f,Screen.height*.4f);
            InputSystem.QueueStateEvent(shelter28Mouse,new MouseState{position=at});yield return null;
            InputSystem.QueueStateEvent(shelter28Mouse,new MouseState{position=at}.WithButton(MouseButton.Left));yield return null;yield return null;
            InputSystem.QueueStateEvent(shelter28Mouse,new MouseState{position=at+new Vector2(drag,0),delta=new Vector2(drag,0)}.WithButton(MouseButton.Left));yield return null;
            InputSystem.QueueStateEvent(shelter28Mouse,new MouseState{position=at+new Vector2(drag,0)});yield return null;yield return null;
        }
        IEnumerator Shelter28Keys(){
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            Pad16.Host.Swim21PadOwn();
            shelter28Keyboard=InputSystem.AddDevice<Keyboard>("shelter28 keys");
            shelter28Mouse=InputSystem.AddDevice<Mouse>("shelter28 mouse");
            // The real mouse may have won the Pointer binding in the first failed run.
            // That log did not record the winning device. Isolate the scripted mouse here.
            foreach(var device in InputSystem.devices.ToArray())if(device is Mouse&&device!=shelter28Mouse)InputSystem.RemoveDevice(device);
            page=0;mute=true;
            Shelter28Dispose();shelter28State=new Shelter28State();U4Save.Set(Shelter28Key,null);
            Shelter28Setup();
            testing=false;                                  // the game reads the real commands
            var centre=shelter28Site.centre;
            yield return Shelter28Go(Shelter28AxeSpot+(Shelter28AxeSpot-centre).normalized*1.1f,Shelter28AxeSpot);
            yield return Shelter28Key28(Key.E);yield return Shelter28Wait(.3f);
            Shelter28Check(shelter28State.axe,"keys: E takes the axe","prompt='"+shelter28Prompt+"'");
            yield return Shelter28Go(shelter28Site.Map(0,4),centre);
            yield return Shelter28Click(0);
            Shelter28Check(!Shelter28Hands&&street13Swing>=0,"mouse: punch outside work reach",$"swing={street13Swing}");
            yield return Shelter28Wait(.6f);
            var near=new List<Vector2>();town.Shelter28List(centre,70,near);
            Vector2 stem=default;Solid8Shape tree=null;
            foreach(var p in near)if(!shelter28Site.Cleared(p)&&town.Shelter28Nearest(p,.3f,out tree)){stem=p;break;}
            var side=(centre-stem).normalized;
            yield return Shelter28Go(stem+side*(tree.r+.75f),stem);
            Shelter28Check(shelter28Prompt.StartsWith(Actions.Label(Cmd.Primary)),"keys: the prompt shows the mouse button","'"+shelter28Prompt+"'");
            float had=shelter28Points;
            yield return Shelter28Click(120);yield return Shelter28Wait(.5f);
            Shelter28Check(shelter28Points==had,"mouse: a drag does not chop",$"points={shelter28Points} pointer={Actions.Vector(Cmd.Pointer)}");
            int blows=0;
            while(shelter28State.stumps.Count==0&&blows<10){yield return Shelter28Click(0);blows++;yield return Shelter28Wait(.55f);}
            Shelter28Check(shelter28State.stumps.Count==1,"mouse: clicks fell a tree",$"clicks={blows}");
            float waited=0;while(Shelter28Standing>0&&waited<10){waited+=Time.deltaTime;yield return null;}
            var trunk=shelter28Trunks[0];var dir=new Vector2(trunk.dir.x,-trunk.dir.z);
            var mid=stem+dir*3;
            yield return Shelter28Go(mid+new Vector2(-dir.y,dir.x)*1.1f,mid);
            for(int i=0;i<2;i++){yield return Shelter28Click(0);yield return Shelter28Wait(.55f);}
            Shelter28Check(shelter28State.logs.Count==2,"mouse: two clicks make two logs",$"logs={shelter28State.logs.Count}");
            var log=shelter28State.logs[0];var at=new Vector2(log.x,log.z);
            yield return Shelter28Go(at+(centre-at).normalized*.9f,at);
            yield return Shelter28Key28(Key.E);yield return Shelter28Wait(.3f);
            int carried=shelter28Carry;
            Shelter28Check(carried>=0,"keys: E shoulders a log",$"prompt='{shelter28Prompt}'");
            yield return Shelter28Go(Shelter28Horse+(Shelter28Horse-centre).normalized*1.3f,Shelter28Horse);
            if(shelter28Carry<0){shelter28Carry=carried;Shelter28Do(3,carried,0,0);yield return Shelter28Wait(.2f);}
            yield return Shelter28Key28(Key.E);yield return Shelter28Wait(.3f);
            for(int i=0;i<Shelter28Strokes+4&&shelter28Doing==Shelter28Job.Saw;i++){
                InputSystem.QueueStateEvent(shelter28Keyboard,new KeyboardState(i%2==0?Key.A:Key.D));
                yield return Shelter28Wait(.3f);
            }
            InputSystem.QueueStateEvent(shelter28Keyboard,new KeyboardState());yield return Shelter28Wait(.3f);
            Shelter28Check(shelter28State.boards==shelter28PerLog,"keys: A and D saw the log",$"boards={shelter28State.boards}");
            shelter28State.boards=99;shelter28Version++;
            yield return Shelter28Go(shelter28Site.Map(0,1.7f),centre);
            yield return Shelter28Key28(Key.E);yield return Shelter28Wait(.2f);
            Shelter28Check(shelter28Doing==Shelter28Job.Hammer,"keys: E places a part","prompt='"+shelter28Prompt+"'");
            for(int i=0,tries=0;i<3&&tries++<8&&shelter28Doing==Shelter28Job.Hammer;i++){
                for(float t=0;t<4;t+=Time.deltaTime){
                    if(Mathf.Abs(Mathf.PingPong((shelter28Clock+4*Time.deltaTime)/Shelter28Sweep,1)-.5f)<.07f)break;
                    yield return null;
                }
                yield return Shelter28Click(0);yield return Shelter28Wait(.45f);
            }
            Shelter28Check(shelter28Doing==Shelter28Job.None&&shelter28State.placed.Count>0,"mouse: three clicks drive the nails",
                $"parts={shelter28State.placed.Count} crooked={shelter28State.crooked.Count}");
            testing=true;
            Debug.Log($"PROBE shelter28 fails={shelter28Fails}");
            Debug.Log("AMHERST shelter28 probe done");
            yield return Shelter28Wait(1);
            Application.Quit();
        }

        // ------------------------------------------------------------ two players (-coop16Probe -shelter28Coop, pair.sh)
        Vector2 shelter28Stem;int shelter28Stage=20;
        IEnumerator Shelter28Both()=>Coop16Stage(++shelter28Stage,300);
        string Shelter28Json()=>JsonUtility.ToJson(shelter28State);
        IEnumerator Shelter28TakeAxe(){
            yield return Shelter28Go(Shelter28AxeSpot+(Shelter28AxeSpot-shelter28Site.centre).normalized*1.1f,Shelter28AxeSpot);
            yield return Shelter28Wait(.5f);
            yield return Shelter28Press(GamepadButton.DpadRight);
            yield return Shelter28Wait(1.5f);
        }
        IEnumerator Shed133BuyAndWalk(Solid8Shape tree){
            var side=(shelter28Site.centre-tree.c).normalized;
            var start=tree.c+side*(tree.r+3);
            if(coop16Client){
                yield return Shelter28Go(tree.c+side*(tree.r+.75f),tree.c);
                Arms29Draw(0);yield return Shelter28Wait(.5f);
                Shelter28Ask(1,0,0,0);yield return Shelter28Wait(2);
                Shelter28Check(!shelter28State.axe,"no free ax at the tree",$"held={arms29Held}");
            }
            yield return Shelter28Go(start,tree.c);
            Arms29Draw(0);Arms29Take(Shelter28Ax,Shelter28Ax);
            int cost=Skills16.ShopPrice(Store30.Price[Shelter28Ax]);
            if(StreetCash<cost)Store30TestCash(cost+100);
            int before=StreetCash;
            string reply=Store30Buy(Shelter28Ax,false,out bool sold);
            Shelter28Check(!shelter28State.axe&&sold&&StreetCash==before-cost&&arms29Held==Shelter28Ax,
                "purchased ax before the stump",$"{reply} held={arms29Held} spent={before-StreetCash}");
            yield return Shelter28Walk(tree.c+side*(tree.r+.75f),.18f,6);
            yield return Coop16Until(()=>shelter28State.axe&&arms29Held==0&&Shelter28Hands&&shelter28AxeHeld.activeSelf,6);
            Shelter28Check(coop16Waited&&shelter28OwnAx&&Arms29Owns(Shelter28Ax)&&(player-Shelter28AxeSpot).magnitude>5&&
                (player-start).magnitude>1&&town.Shelter28Nearest(player,1.3f,out var target)&&target.c==tree.c,
                "a bought ax starts the job",$"held={arms29Held} axe={shelter28State.axe} stump={(player-Shelter28AxeSpot).magnitude:F2} m");
        }
        IEnumerator Shelter28FellOne(bool buy=false,bool distant=false){
            var near=new List<Vector2>();town.Shelter28List(shelter28Site.centre,70,near);
            Solid8Shape tree=null;
            foreach(var p in near){
                if(shelter28Site.Cleared(p)||buy&&(p-Shelter28AxeSpot).magnitude<9||!town.Shelter28Nearest(p,.3f,out var candidate))continue;
                var side=(shelter28Site.centre-p).normalized;
                if(candidate.c!=p||!town.Shelter28Nearest(p+side*(candidate.r+.75f),1.3f,out var hit)||hit.c!=p)continue;
                if(buy&&(shelter28Site.Inside(p,5)||town.Shelter28Nearest(p+side*(candidate.r+3),1.3f,out _)))continue;
                shelter28Stem=p;tree=candidate;break;
            }
            if(tree==null){Shelter28Check(false,"eligible tree","none in reach");yield break;}
            if(buy)yield return Shed133BuyAndWalk(tree);
            else yield return Shelter28Go(shelter28Stem+(shelter28Site.centre-shelter28Stem).normalized*(tree.r+.75f),shelter28Stem);
            yield return Shelter28Wait(.5f);
            if(distant){
                // An invented root next to the real one passes the range and work area tests.
                var fake=tree.c+(player-tree.c).normalized*.25f;
                Shelter28Ask(2,2,fake.x,-fake.y);
                yield return Shelter28Wait(2);
                Shelter28Check(shelter28State.notches.Count==0,"reject nearby false stem",$"at={fake}");
            }
            int had=shelter28State.stumps.Count;
            for(int i=0;i<10&&shelter28State.stumps.Count==had;i++){yield return Shelter28Press(GamepadButton.West);yield return Shelter28Wait(.6f);}
            yield return Coop16Until(()=>shelter28Trunks.Exists(t=>t.down&&!t.stump.cut&&(new Vector2(t.stump.x,-t.stump.z)-shelter28Stem).sqrMagnitude<.01f),10);
            Shelter28Check(coop16Waited&&shelter28State.stumps.Count==had+1,"one stump per tree",$"before={had} now={shelter28State.stumps.Count}");
        }
        // Cuts up the trunk of the stem felled last.
        IEnumerator Shelter28CutOne(Vector2 stem){
            var trunk=shelter28Trunks.Find(t=>(new Vector2(t.stump.x,-t.stump.z)-stem).sqrMagnitude<.01f&&!t.stump.cut);
            if(trunk==null){Shelter28Check(false,"coop: a trunk to cut",$"trunks={shelter28Trunks.Count}");yield break;}
            var dir=new Vector2(trunk.dir.x,-trunk.dir.z);var mid=stem+dir*3;
            yield return Shelter28Go(mid+new Vector2(-dir.y,dir.x)*1.1f,mid);
            yield return Shelter28Wait(.5f);
            for(int i=0;i<2;i++){yield return Shelter28Press(GamepadButton.West);yield return Shelter28Wait(.6f);}
            yield return Shelter28Wait(1);
        }
        IEnumerator Shelter28ToLog(int id,float side){
            var log=Shelter28FindLog(id);if(log==null)yield break;
            var at=new Vector2(log.x,log.z);
            var from=(shelter28Site.centre-at).normalized;
            yield return Shelter28Go(at+(from+new Vector2(-from.y,from.x)*side).normalized*.9f,at);
            yield return Shelter28Wait(.5f);
        }
        IEnumerator Shelter28SawOne(){
            yield return Shelter28Walk(Shelter28Horse+(Shelter28Horse-shelter28Site.centre).normalized*1.3f,.5f,60);
            yield return Shelter28Wait(.5f);
            yield return Shelter28Press(GamepadButton.DpadRight);
            yield return Shelter28Wait(.3f);
            for(int i=0;i<Shelter28Strokes+4&&shelter28Doing==Shelter28Job.Saw;i++){Shelter28Stick(new Vector2(i%2==0?-1:1,0));yield return Shelter28Wait(.3f);}
            Shelter28Stick(default);
            yield return Shelter28Wait(1.5f);
        }
        void Shelter28CoopSetup(){
            Shelter28PadUp();page=0;
            if(Shelter28Kit.Load()==null)Shelter28Kit.Made=Shelter28Boxes();
            if(!Valley.Has("-shelter28Again"))U4Save.Set(Shelter28Key+".paid",null);
        }
        IEnumerator Shelter28Rejoin(){
            coop16PeerStage=-1;
            Coop16JoinTyped();
            yield return Coop16Until(()=>coop16On&&shelter28Heard,60);
            Shelter28Check(coop16Waited,"coop: rejoined and heard the state",coop16Why);
            yield return Shelter28Wait(2);
            while(town.Queued>0)yield return null;
        }
        bool Shelter28PartMatches(int task,bool crooked){
            foreach(int i in shelter28Tasks[task].parts){
                var name=shelter28Kit.parts[i].name;
                if(!shelter28State.placed.Contains(name)||shelter28State.crooked.Contains(name)!=crooked)return false;
            }
            return true;
        }
        IEnumerator Shelter28ButtonJob(int task,bool redo,bool good){
            if(redo){
                var w=shelter28View.root.transform.TransformPoint(shelter28View.Box(shelter28Tasks[task].parts[0]).center);
                var p=new Vector2(w.x,-w.z);
                yield return Shelter28Go(p+(shelter28Site.Map(0,2)-shelter28Site.centre).normalized*.5f,p);
            }
            string prompt=shelter28Prompt;
            yield return Shelter28Press(GamepadButton.DpadRight);
            yield return Shelter28Wait(.15f);
            bool began=shelter28Doing==Shelter28Job.Hammer&&shelter28Task28==task&&shelter28Redo==redo;
            Shelter28Check(began,"guest button "+(redo?"straighten":"place"),$"job={task} prompt={prompt}");
            if(!began)yield break;
            yield return Shelter28Nails(good);
            yield return Coop16Until(()=>Shelter28PartMatches(task,!good),6);
            Shelter28Check(coop16Waited&&shelter28Struck==3,"guest three blows",$"job={task} hits={shelter28Struck} crooked={shelter28State.crooked.Count}");
        }
        IEnumerator Shelter28WatchTool(int slot,string name,bool contact=false){
            yield return Coop16Until(()=>shelter28Tools[1,slot]&&shelter28Tools[1,slot].activeInHierarchy&&
                (!contact||coop16Guests[1].pose.pose==26&&coop16Guests[1].pose.phase is >=140 and <=205)&&
                (slot!=0||shelter28Marks.Exists(m=>m.go.activeInHierarchy)),30);
            Shelter28Check(coop16Waited,"host sees guest "+name,"held="+coop16Guests[1].pose.held);
            if(!coop16Waited)yield break;
            var g=coop16Guests[1];var along=Direction(g.heading+1.35f);
            shotCamera=true;shotEye=g.at+new Vector3(along.x,.45f,-along.y)*2.8f;shotFov=47;
            shotRotation=Quaternion.LookRotation(g.at+Vector3.up-shotEye);
            yield return Shelter28Shot("coop-guest-"+name);shotCamera=false;
        }
        IEnumerator Shelter28CoopRun(bool host){
            Shelter28CoopSetup();
            if(host){Shelter28Dispose();shelter28State=new Shelter28State();U4Save.Set(Shelter28Key,null);Shelter28Setup();}
            var site=shelter28Site;
            // Let the guest reach the grove before the host has ever streamed it.
            if(host){
                yield return Coop16Until(()=>town.Shed133Ready,60);
                Shelter28Check(coop16Waited&&!shelter28Near&&town.Shed133Stems.Count>0,
                    "cold grove without the host",$"stems={town.Shed133Stems.Count}");
            }
            yield return Shelter28Go(site.Map(host?-1:1,6),site.centre);
            yield return Shelter28Wait(3);
            if(host){
                var live=new List<Vector2>();town.Shelter28List(site.centre,Shelter28Woods,live);
                var cached=new HashSet<Vector2>();
                foreach(var stem in town.Shed133Stems)
                    if(!Shelter28Gone(stem.at)&&(stem.at-site.centre).sqrMagnitude<Shelter28Woods*Shelter28Woods)cached.Add(stem.at);
                Shelter28Check(cached.SetEquals(live),"cold grove matches streamed trees",$"cached={cached.Count} live={live.Count}");
            }
            yield return Shelter28Both();
            if(!host)Shelter28Check(shelter28Heard,"coop: the guest has the host's state","heard="+shelter28Heard);
            if(!host)yield return Shelter28FellOne(true);else yield return Shelter28WatchTool(0,"axe-notch");
            yield return Shelter28Both();
            if(host){yield return Shelter28Wait(1);Shelter28Check(shelter28State.axe,"coop: host sees the axe gone","");}
            if(host)yield return Shelter28FellOne();
            yield return Shelter28Both();
            yield return Shelter28Wait(2);
            Shelter28Check(shelter28State.stumps.Count==2&&shelter28Trunks.Count==2,"coop: two trees down for both",$"stumps={shelter28State.stumps.Count} trunks={shelter28Trunks.Count}");
            Shelter28Check(Shelter28Heard10>0,"coop: hears the other at work","sounds="+Shelter28Heard10);
            if(host)yield return Shelter28CutOne(shelter28Stem);
            yield return Shelter28Both();
            if(!host)yield return Shelter28CutOne(shelter28Stem);
            yield return Shelter28Both();
            yield return Shelter28Wait(2);
            Shelter28Check(shelter28State.logs.Count==4,"coop: four logs for both","logs="+shelter28State.logs.Count);
            // Both reach for the same log.
            int first=shelter28State.logs.Count>0?shelter28State.logs[0].id:0;
            yield return Shelter28ToLog(first,host?.7f:-.7f);
            yield return Shelter28Both();
            yield return Shelter28Press(GamepadButton.DpadRight);
            yield return Shelter28Wait(3);
            {
                var log=Shelter28FindLog(first);
                Shelter28Check(log!=null&&log.by>=0&&(shelter28Carry==first)==(log.by==Coop16Me),"coop: one log, one carrier",$"by={log?.by} me={Coop16Me} carry={shelter28Carry}");
            }
            yield return Shelter28Both();
            if(shelter28Carry>=0){Shelter28Put(player+Direction(bodyAngle)*.9f);}
            yield return Shelter28Wait(2);
            // The guest carries, the host watches.
            if(host)yield return Shelter28Go(site.Map(0,9),site.Map(0,5));
            else{
                yield return Shelter28ToLog(shelter28State.logs[1].id,0);
                yield return Shelter28Press(GamepadButton.DpadRight);
                yield return Shelter28Wait(.5f);
                yield return Shelter28Walk(site.Map(0,7),.6f,60);
            }
            yield return Shelter28Both();
            if(host){
                yield return Shelter28Wait(2);
                var log=shelter28State.logs.Find(q=>q.by>0);
                Shelter28Check(log!=null&&shelter28LogViews.TryGetValue(log.id,out var view)&&view.activeSelf,"coop: host sees the guest's log on their shoulder",$"by={log?.by}");
                var g=coop16Guests[1];
                var d=Direction(g.heading+.9f);
                shotCamera=true;shotFov=45;shotEye=g.at+new Vector3(d.x,0,-d.y)*3.2f+Vector3.up*1.7f;shotRotation=Quaternion.LookRotation(g.at+Vector3.up*1.2f-shotEye);
                yield return Shelter28Shot("coop-guest-carries");
                shotCamera=false;
            }else yield return Shelter28Wait(5);
            yield return Shelter28Both();
            int boards=shelter28State.boards;
            if(!host)yield return Shelter28SawOne();else yield return Shelter28WatchTool(1,"saw");
            yield return Shelter28Both();
            yield return Shelter28Wait(2);
            Shelter28Check(shelter28State.boards==shelter28PerLog,"coop: the guest's boards for both",$"boards={shelter28State.boards} a_log={shelter28PerLog} before={boards}");
            // Pay from the guest's actual first log. Both sides inspect the same part names
            // before the guest is allowed to straighten the crooked job.
            yield return Shelter28Go(site.Map(host?-.6f:.6f,1.7f),site.centre);
            yield return Shelter28Both();
            if(!host)yield return Shelter28ButtonJob(0,false,false);
            else yield return Shelter28WatchTool(2,"hammer");
            yield return Shelter28Both();
            int leftBoards=shelter28PerLog-shelter28Tasks[0].wood;
            Shelter28Check(Shelter28PartMatches(0,true)&&shelter28State.boards==leftBoards&&shelter28State.crooked.Count==shelter28Tasks[0].parts.Count,
                "coop: crooked on both",$"boards={shelter28State.boards} crooked={shelter28State.crooked.Count}");
            yield return Shelter28Both();
            if(!host)yield return Shelter28ButtonJob(0,true,true);
            yield return Shelter28Both();
            // Replay the placement to check idempotence only after the button-driven job.
            if(host)Shelter28Do(7,0,0,0);
            yield return Shelter28Wait(1);
            Shelter28Check(Shelter28PartMatches(0,false)&&shelter28State.crooked.Count==0&&shelter28State.boards==leftBoards&&
                shelter28State.placed.Count==shelter28Tasks[0].parts.Count,"coop: straight on both, paid once",
                $"boards={shelter28State.boards} parts={shelter28State.placed.Count}");
            yield return Shelter28Both();
            // Isolate the shared tool from the purchased one before retiring the site.
            if(host){shelter28State.axe=false;shelter28Version++;}
            else{
                yield return Coop16Until(()=>!shelter28State.axe,6);
                yield return Shelter28TakeAxe();
                Shelter28Check(shelter28State.axe&&toast.StartsWith("One axe"),"coop: the guest takes the axe","toast='"+toast+"'");
            }
            yield return Shelter28Both();
            if(host){
                yield return Shelter28Go(site.centre+Vector2.right*2000,site.centre);
                Shelter28Check(!shelter28Near&&town.Shelter28Count(p=>(p-site.centre).sqrMagnitude<80*80)==0,
                    "distant host unloaded the grove",$"distance={(player-site.centre).magnitude:F0}");
            }
            yield return Shelter28Both();
            if(!host){
                yield return Shelter28FellOne(distant:true);
                Shelter28Ask(2,2,shelter28Stem.x,-shelter28Stem.y);
                yield return Shelter28Wait(2);
            }
            yield return Shelter28Both();
            Shelter28Check(shelter28State.stumps.Count==3&&shelter28State.notches.Count==0&&shelter28State.logs.Count==3,
                "distant cut rejects false and repeated stems",Shelter28Json());
            if(host)yield return Shelter28Go(site.Map(0,8),site.centre);
            yield return Shelter28Both();
            // The guest leaves with a log on the shoulder.
            var spot=site.Map(3,9);
            if(!host){
                yield return Shelter28ToLog(shelter28State.logs.Find(q=>q.by<0).id,0);
                yield return Shelter28Press(GamepadButton.DpadRight);
                yield return Shelter28Wait(1);
                yield return Shelter28Walk(spot,.6f,60);
                yield return Shelter28Wait(2.5f);
                Shelter28Check(shelter28Carry>=0,"coop: the guest carries as they leave","log="+shelter28Carry);
            }
            int left=-1;
            if(host){
                // Noted before the guest's last step: their leaving may arrive together with it.
                yield return Coop16Until(()=>shelter28State.logs.Exists(q=>q.by>0),90);
                left=shelter28State.logs.Find(q=>q.by>0)?.id??-1;
            }
            yield return Shelter28Both();
            if(host){
                yield return Coop16Until(()=>coop16.Count==1,40);
                yield return Shelter28Wait(1);
                var log=Shelter28FindLog(left);
                Shelter28Check(log!=null&&log.by<0&&(new Vector2(log.x,log.z)-spot).magnitude<2,"coop: a leaver's log lies where they stood",
                    log==null?"gone":FormattableString.Invariant($"by={log.by} metres={(new Vector2(log.x,log.z)-spot).magnitude:F1}"));
            }else{
                // 'found' may be set again by standing there.
                shelter28Own.found=true;
                string before=JsonUtility.ToJson(shelter28Own);
                Coop16Stop();
                yield return Shelter28Wait(3);
                Shelter28Check(Shelter28Json()==before&&!shelter28State.axe&&shelter28State.stumps.Count==0,"coop: one's own shelter is back",Shelter28Json());
                shelter28State.boards=7;shelter28Version++;Save();
                yield return Shelter28Wait(45);
                yield return Shelter28Rejoin();
            }
            yield return Shelter28Both();
            Shelter28Check(shelter28State.stumps.Count==3&&shelter28Trunks.Exists(t=>!t.stump.cut&&t.down),"coop: a late joiner finds the lying trunk",
                $"stumps={shelter28State.stumps.Count} trunks={shelter28Trunks.Count}");
            if(!host){
                int logs=shelter28State.logs.Count;
                var stump=shelter28State.stumps.Find(q=>!q.cut);
                if(stump!=null){
                    var stem=new Vector2(stump.x,-stump.z);
                    yield return Shelter28Go(stem+new Vector2(0,6),stem);
                    yield return Shelter28Shot("coop-lying-for-the-late-one");
                    yield return Shelter28CutOne(stem);
                    Shelter28Ask(4,0,stump.x,stump.z);
                }
                yield return Shelter28Wait(1);
                Shelter28Check(shelter28State.logs.Count==logs+2,"coop: and cuts it up",$"logs={shelter28State.logs.Count} before={logs}");
            }
            yield return Shelter28Both();
            // All but the last job by the host; the guest places the last.
            if(host){
                shelter28State.boards=999;shelter28Version++;
                for(int i=0;i<shelter28Tasks.Count-1;i++)Shelter28Do(7,i,0,0);
            }
            yield return Shelter28Go(site.Map(host?-.6f:.6f,1.7f),site.centre);
            yield return Shelter28Wait(3);
            int money=StreetCash;
            yield return Shelter28Both();
            if(!host)yield return Shelter28ButtonJob(shelter28Tasks.Count-1,false,false);
            yield return Shelter28Both();
            int last=shelter28Tasks.Count-1;
            Shelter28Check(Shelter28Built&&Shelter28PartMatches(last,true),"last repair needed",$"job={last}");
            if(!host)yield return Shelter28ButtonJob(last,true,true);
            else{
                yield return Shelter28WatchTool(2,"last-redo",true);
                var g=coop16Guests[1];
                var hammer=shelter28Tools[1,2];
                float gap=hammer&&g.rig!=null?Vector3.Distance(hammer.transform.TransformPoint(Shelter28HammerGrip),Shelter28Palm(g.rig.right)):999;
                Shelter28Check(hammer&&hammer.activeInHierarchy&&g.pose.pose==26&&Shed133HammerTask(g.map)==last&&gap<.03f,
                    "last redo hammer in guest palm",$"gap={gap:F3}");
            }
            yield return Shelter28Both();
            Shelter28Check(Shelter28PartMatches(last,false),"last part straight on both",$"job={last}");
            yield return Shelter28Wait(4);
            Shelter28Check(Shelter28Built&&StreetCash==money+Shelter28Pay,"coop: paid once when it is finished",$"before={money} after={StreetCash} built={Shelter28Built}");
            yield return Shelter28Shot(host?"coop-host-finished":"coop-guest-finished");
            yield return Shelter28Both();
            if(!host){
                yield return Shelter28Go(Shelter28SeatMap(1)+(site.Map(0,1)-site.centre).normalized*.8f,Shelter28SeatMap(1));
                yield return Shelter28Press(GamepadButton.DpadRight);
                yield return Shelter28Wait(1);
                Shelter28Check(shelter28Doing==Shelter28Job.Sit,"coop: guest sits",shelter28Prompt);
                yield return Shelter28Press(GamepadButton.West);yield return Shelter28Wait(.3f);
                Shelter28Check(Break61Smoking,"coop: guest smokes",shelter28Prompt);
            }else{
                yield return Coop16Until(()=>coop16Guests[1].pose.pose==16,10);
                Shelter28Check(coop16Waited,"coop: host sees sitting pose","pose="+coop16Guests[1].pose.pose);
                yield return Coop16Until(()=>break61Sets[1]!=null&&break61Sets[1].root.gameObject.activeSelf&&break61Sets[1].time>2.4f,15);
                Shelter28Check(coop16Waited&&coop16Guests[1].pose.held==Break61Held,"coop: host sees the guest smoke","held="+coop16Guests[1].pose.held);
                shotCamera=true;shotEye=site.World(-.4f,1.35f,-1);shotFov=48;
                shotRotation=Quaternion.LookRotation(site.World(-.8f,.7f,-3.7f)-shotEye);
                yield return Shelter28Shot("coop-guest-sitting");shotCamera=false;
            }
            yield return Shelter28Both();
            if(host){
                yield return Coop16Until(()=>coop16.Count==1,40);
                yield return Coop16Until(()=>coop16.Count==2&&coop16Guests[1].heard,60);
            }else{
                Coop16Stop();
                yield return Shelter28Wait(4);
                Shelter28Check(shelter28State.boards==7&&shelter28State.placed.Count==0,"coop: the guest's own shelter again",Shelter28Json());
                money=StreetCash;
                yield return Shelter28Rejoin();
                yield return Shelter28Go(site.Map(1,6),site.centre);
                yield return Shelter28Wait(4);
                Shelter28Check(Shelter28Built&&StreetCash==money,"coop: no pay for finding it finished",$"before={money} after={StreetCash}");
            }
            yield return Shelter28Both();
            yield return Shelter28Wait(host?3:0);
            Debug.Log($"PROBE shelter28 fails={shelter28Fails}");
        }
        // One guest at a dedicated server (-shelter28Server; -shelter28Again after the server was started anew).
        int shelter28JoinCash;
        // The first run earns the boards with the actual axe, carrying and saw buttons.
        // No server-side seed of stock or parts. The second process reads the saved world.
        IEnumerator Shelter28ServerRun(){
            Shelter28CoopSetup();
            yield return Coop16Until(()=>shelter28Heard,60);
            Shelter28Check(coop16Waited,"server: the state arrives","heard="+shelter28Heard);
            var site=shelter28Site;
            yield return Shelter28Go(site.Map(1,6),site.centre);
            yield return Shelter28Wait(3);
            int needed=0;foreach(var job in shelter28Tasks)needed+=job.wood;
            int trees=Mathf.CeilToInt(needed/(2f*shelter28PerLog));
            if(Valley.Has("-shelter28Again")){
                Shelter28Check(Shelter28Built&&shelter28State.paid&&shelter28State.stumps.Count==trees&&shelter28State.boards==trees*2*shelter28PerLog-needed,
                    "server: restored finished shelter",Shelter28Json());
                yield return Shelter28Shot("server-restored");
                yield return Shelter28Wait(3);
                Shelter28Check(StreetCash==shelter28JoinCash,"server: no second pay after restart",$"before={shelter28JoinCash} now={StreetCash}");
                yield break;
            }
            for(int i=0;i<trees;i++){
                yield return Shelter28FellOne(buy:i==0);
                bool felled=shelter28State.stumps.Count==i+1;
                Shelter28Check(felled,"server: tree falls","stumps="+shelter28State.stumps.Count);
                if(!felled)yield break;
                yield return Shelter28CutOne(shelter28Stem);
                Shelter28Check(shelter28State.logs.Count==2,"server: two logs","logs="+shelter28State.logs.Count);
                for(int k=0;k<2;k++){
                    if(shelter28State.logs.Count==0)yield break;
                    int id=shelter28State.logs[0].id;
                    yield return Shelter28ToLog(id,0);
                    yield return Shelter28Press(GamepadButton.DpadRight);
                    yield return Coop16Until(()=>Shelter28FindLog(id)?.by==Coop16Me,5);
                    Shelter28Check(coop16Waited&&shelter28Carry==id,"server: log on shoulder","log="+shelter28Carry);
                    if(!coop16Waited)yield break;
                    yield return Shelter28SawOne();
                    int want=(2*i+k+1)*shelter28PerLog;
                    Shelter28Check(shelter28State.boards==want,"server: boards",$"boards={shelter28State.boards} expected={want}");
                    if(shelter28State.boards!=want)yield break;
                }
            }
            int before=StreetCash;
            yield return Shelter28Go(site.Map(0,1.7f),site.centre);
            for(int i=0;i<shelter28Tasks.Count;i++){
                yield return Shelter28ButtonJob(i,false,true);
                if(!Shelter28Done(i))yield break;
            }
            yield return Coop16Until(()=>Shelter28Built&&shelter28State.paid&&StreetCash==before+Shelter28Pay,8);
            int paid=StreetCash;
            Shelter28Check(coop16Waited&&Shelter28PaidHere,"server: paid once",$"before={before} now={paid} parts={shelter28State.placed.Count}");
            yield return Shelter28Shot("server-finished");
            string there=Shelter28Json();
            Coop16Stop();yield return Shelter28Wait(4);
            Shelter28Check(!shelter28State.axe&&shelter28State.boards==0,"server: one's own shelter is back",Shelter28Json());
            yield return Shelter28Rejoin();
            Shelter28Check(Shelter28Built&&shelter28State.paid&&Shelter28Json()==there&&StreetCash==paid,"server: finished on rejoin, no second pay",$"paid={paid} now={StreetCash}");
            // The server saves each minute and on clean shutdown in shelter-server.sh.
            yield return Shelter28Wait(65);
            Shelter28Check(StreetCash==paid,"server: no repeat on later snapshots","cash="+StreetCash);
        }

        // ------------------------------------------------------------ a shelter of boxes, for runs without the model
        Shelter28Kit Shelter28Boxes(){
            var store=new GameObject("shelter28 boxes");store.SetActive(false);DontDestroyOnLoad(store);
            var wood=Valley.NewMaterial("Lit");wood.SetColor("_BaseColor",new Color(.42f,.3f,.2f));
            var rock=Valley.NewMaterial("Lit");rock.SetColor("_BaseColor",new Color(.4f,.4f,.38f));
            var whole=new GameObject("Shelter");whole.transform.SetParent(store.transform,false);
            var parts=new List<Shelter28Part>();var count=new Dictionary<string,int>();
            GameObject Box(Transform under,string name,Vector3 at,Vector3 size,Material paint){
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;
                go.transform.SetParent(under,false);go.transform.localPosition=at;go.transform.localScale=size;
                go.GetComponent<Renderer>().sharedMaterial=paint;
                return go;
            }
            void Add(string kind,int stage,Vector3 at,Vector3 size){
                count.TryGetValue(kind,out int n);count[kind]=++n;
                string name=kind+"_"+n.ToString("00");
                int third=parts.Count%3;
                var state=third==0||kind=="stone"?"good":third==1?"broken":"missing";
                parts.Add(new Shelter28Part{name=name,kind=kind,stage=stage,state=state,wood=state=="good"?0:1});
                Box(whole.transform,name,at,size,kind=="stone"?rock:wood);
            }
            for(int i=0;i<10;i++)Add("stone",1,new Vector3(-3.3f+i%5*1.65f,-.3f,i<5?-.2f:-4),new Vector3(.45f,.45f,.45f));
            for(int i=0;i<12;i++)Add("floor",1,new Vector3(0,-.04f,-.18f-i*.35f),new Vector3(6.9f,.06f,.32f));
            for(int i=0;i<2;i++)Add("step",1,new Vector3(0,i==0?-.3f:-.15f,.55f-i*.3f),new Vector3(2.2f,.05f,.3f));
            for(int i=0;i<4;i++)Add("postf",2,new Vector3(new[]{-3.35f,-1.6f,1.6f,3.35f}[i],1.55f,-.1f),new Vector3(.14f,3.1f,.14f));
            for(int i=0;i<5;i++)Add("postb",2,new Vector3(-3.35f+i*1.675f,1.05f,-4.1f),new Vector3(.14f,2.1f,.14f));
            Add("beam",2,new Vector3(0,3.05f,-.1f),new Vector3(6.9f,.18f,.14f));
            Add("beam",2,new Vector3(0,2.05f,-4.1f),new Vector3(6.9f,.18f,.14f));
            for(int i=0;i<12;i++)Add("rafter",3,new Vector3(-3.35f+i*.61f,2.68f,-2.1f),new Vector3(.08f,.14f,4.6f));
            for(int i=0;i<6;i++)Add("roof",3,new Vector3(0,2.9f-i*.18f+.02f,-.1f-i*.8f),new Vector3(7.4f,.06f,.82f));
            foreach(float x in new[]{-2.5f,2.5f})for(int i=0;i<4;i++)Add("siding",4,new Vector3(x,.14f+i*.25f,-.1f),new Vector3(1.75f,.22f,.05f));
            for(int i=0;i<4;i++)Add("siding",4,new Vector3(0,.14f+i*.25f,-4.14f),new Vector3(6.7f,.22f,.05f));
            Add("bench",5,new Vector3(0,.45f,-3.8f),new Vector3(6.2f,.07f,.45f));
            Add("rail",5,new Vector3(0,.15f,-3.45f),new Vector3(6.2f,.1f,.1f));
            Add("sign",5,new Vector3(-5.2f,.5f,1.5f),new Vector3(.1f,1.4f,.1f));
            GameObject Prop(string name,Vector3 size,Material paint){
                var root=new GameObject(name);root.transform.SetParent(store.transform,false);
                Box(root.transform,name,Vector3.zero,size,paint);
                return root;
            }
            return new Shelter28Kit{parts=parts.ToArray(),finished=whole,
                log=Prop("log",new Vector3(.24f,.24f,2),wood),board=Prop("board",new Vector3(.18f,.04f,2),wood),axe=Prop("axe",new Vector3(.12f,.75f,.05f),wood),
                hammer=Prop("hammer",new Vector3(.14f,.35f,.04f),rock),sawhorse=Prop("sawhorse",new Vector3(1.3f,.85f,.4f),wood),stump=Prop("stump",new Vector3(.42f,.44f,.42f),wood)};
        }
    }
}
#endif
