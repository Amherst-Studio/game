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
            if(!ok)shelter28Fails++;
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
            foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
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
            Shelter28Check(!Shelter28Hands,"hands free where there is nothing to chop",$"busy={shelter28Busy} prompt='{shelter28Prompt}'");

            // Five trees.
            int boardsNeeded=0;foreach(var t in shelter28Tasks)boardsNeeded+=t.wood;
            int trees=Mathf.CeilToInt(boardsNeeded/(2f*shelter28PerLog));
            float fellStart=Time.time;int felled=0,presses=0;var gone=new List<Vector2>();
            for(int tries=0;felled<trees&&tries<trees*3;tries++){
                town.Shelter28List(centre,70,near);
                Vector2 stem=default;bool have=false;
                foreach(var p in near)if(!shelter28Site.Inside(p,4)&&!gone.Contains(p)){stem=p;have=true;break;}
                if(!have)break;
                gone.Add(stem);
                var side=(centre-stem).normalized;
                if(!town.Shelter28Nearest(stem,.3f,out var tree))continue;
                yield return Shelter28Go(stem+side*(tree.r+.75f),stem);
                int had=shelter28State.stumps.Count;
                float points=0;
                for(int i=0;i<10&&shelter28State.stumps.Count==had;i++){
                    yield return Shelter28Press(GamepadButton.West);presses++;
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
                    yield return Shelter28Person("hammer-back",-1.6f,3);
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
            for(int i=0;i<3&&shelter28Doing==Shelter28Job.Hammer;i++){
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
            // The computer's own mouse rests somewhere with a larger position than ours, and the Pointer action follows
            // the larger one: a drag of ours would read as a click.
            foreach(var device in InputSystem.devices.ToArray())if(device is Mouse&&device!=shelter28Mouse)InputSystem.RemoveDevice(device);
            page=0;mute=true;
            Shelter28Dispose();shelter28State=new Shelter28State();U4Save.Set(Shelter28Key,null);
            Shelter28Setup();
            testing=false;                                  // the game reads the real commands
            var centre=shelter28Site.centre;
            yield return Shelter28Go(Shelter28AxeSpot+(Shelter28AxeSpot-centre).normalized*1.1f,Shelter28AxeSpot);
            yield return Shelter28Key28(Key.E);yield return Shelter28Wait(.3f);
            Shelter28Check(shelter28State.axe,"keys: E takes the axe","prompt='"+shelter28Prompt+"'");
            var near=new List<Vector2>();town.Shelter28List(centre,70,near);
            Vector2 stem=default;Solid8Shape tree=null;
            foreach(var p in near)if(!shelter28Site.Cleared(p)&&town.Shelter28Nearest(p,.3f,out tree)){stem=p;break;}
            var side=(centre-stem).normalized;
            yield return Shelter28Go(stem+side*(tree.r+.75f),stem);
            Shelter28Check(shelter28Prompt.StartsWith("Click"),"keys: the prompt says click","'"+shelter28Prompt+"'");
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
            for(int i=0;i<3&&shelter28Doing==Shelter28Job.Hammer;i++){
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
        IEnumerator Shelter28FellOne(){
            var near=new List<Vector2>();town.Shelter28List(shelter28Site.centre,70,near);
            Solid8Shape tree=null;
            foreach(var p in near)if(!shelter28Site.Cleared(p)&&town.Shelter28Nearest(p,.3f,out tree)){shelter28Stem=p;break;}
            if(tree==null)yield break;
            yield return Shelter28Go(shelter28Stem+(shelter28Site.centre-shelter28Stem).normalized*(tree.r+.75f),shelter28Stem);
            yield return Shelter28Wait(.5f);
            int had=shelter28State.stumps.Count;
            for(int i=0;i<10&&shelter28State.stumps.Count==had;i++){yield return Shelter28Press(GamepadButton.West);yield return Shelter28Wait(.6f);}
            yield return Shelter28Wait(8);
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
            U4Save.Set(Shelter28Key+".paid",null);
        }
        IEnumerator Shelter28Rejoin(){
            coop16PeerStage=-1;
            Coop16JoinTyped();
            yield return Coop16Until(()=>coop16On&&shelter28Heard,60);
            Shelter28Check(coop16Waited,"coop: rejoined and heard the state",coop16Why);
            yield return Shelter28Wait(2);
            while(town.Queued>0)yield return null;
        }
        IEnumerator Shelter28CoopRun(bool host){
            Shelter28CoopSetup();
            if(host){Shelter28Dispose();shelter28State=new Shelter28State();U4Save.Set(Shelter28Key,null);Shelter28Setup();}
            var site=shelter28Site;
            yield return Shelter28Go(site.Map(host?-1:1,6),site.centre);
            yield return Shelter28Wait(3);
            yield return Shelter28Both();                                   // 21
            if(!host)Shelter28Check(shelter28Heard,"coop: the guest has the host's state","heard="+shelter28Heard);
            if(!host){
                yield return Shelter28TakeAxe();
                Shelter28Check(shelter28State.axe&&toast.StartsWith("One axe"),"coop: the guest takes the axe","toast='"+toast+"'");
            }
            yield return Shelter28Both();                                   // 22
            if(host){yield return Shelter28Wait(1);Shelter28Check(shelter28State.axe,"coop: host sees the axe gone","");}
            // Both fell a tree, one after the other so that they are two trees.
            if(host)yield return Shelter28FellOne();
            yield return Shelter28Both();                                   // 23
            if(!host)yield return Shelter28FellOne();
            yield return Shelter28Both();                                   // 24
            yield return Shelter28Wait(2);
            Shelter28Check(shelter28State.stumps.Count==2&&shelter28Trunks.Count==2,"coop: two trees down for both",$"stumps={shelter28State.stumps.Count} trunks={shelter28Trunks.Count}");
            Shelter28Check(Shelter28Heard10>0,"coop: hears the other at work","sounds="+Shelter28Heard10);
            if(host)yield return Shelter28CutOne(shelter28Stem);
            yield return Shelter28Both();                                   // 25
            if(!host)yield return Shelter28CutOne(shelter28Stem);
            yield return Shelter28Both();                                   // 26
            yield return Shelter28Wait(2);
            Shelter28Check(shelter28State.logs.Count==4,"coop: four logs for both","logs="+shelter28State.logs.Count);
            // Both reach for the same log.
            int first=shelter28State.logs.Count>0?shelter28State.logs[0].id:0;
            yield return Shelter28ToLog(first,host?.7f:-.7f);
            yield return Shelter28Both();                                   // 27
            yield return Shelter28Press(GamepadButton.DpadRight);
            yield return Shelter28Wait(3);
            {
                var log=Shelter28FindLog(first);
                Shelter28Check(log!=null&&log.by>=0&&(shelter28Carry==first)==(log.by==Coop16Me),"coop: one log, one carrier",$"by={log?.by} me={Coop16Me} carry={shelter28Carry}");
            }
            yield return Shelter28Both();                                   // 28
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
            yield return Shelter28Both();                                   // 29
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
            yield return Shelter28Both();                                   // 30
            int boards=shelter28State.boards;
            if(!host)yield return Shelter28SawOne();
            yield return Shelter28Both();                                   // 31
            yield return Shelter28Wait(2);
            Shelter28Check(shelter28State.boards==shelter28PerLog,"coop: the guest's boards for both",$"boards={shelter28State.boards} a_log={shelter28PerLog} before={boards}");
            // Both place the same job.
            if(host){
                yield return Shelter28Wait(2);                              // the guest has looked at the sawn boards first
                shelter28State.boards=40;shelter28Version++;
            }
            yield return Shelter28Go(site.Map(host?-.6f:.6f,1.7f),site.centre);
            yield return Shelter28Wait(2);
            yield return Shelter28Both();                                   // 32
            Shelter28Do(7,0,0,0);
            yield return Shelter28Wait(3);
            Shelter28Check(shelter28State.boards==40-shelter28Tasks[0].wood&&shelter28State.placed.Count==shelter28Tasks[0].parts.Count,"coop: a part paid for once",
                $"boards={shelter28State.boards} wood={shelter28Tasks[0].wood} parts={shelter28State.placed.Count}");
            yield return Shelter28Both();                                   // 33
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
            yield return Shelter28Both();                                   // 34
            if(host){
                yield return Coop16Until(()=>coop16.Count==1,40);
                yield return Shelter28Wait(1);
                var log=Shelter28FindLog(left);
                Shelter28Check(log!=null&&log.by<0&&(new Vector2(log.x,log.z)-spot).magnitude<2,"coop: a leaver's log lies where they stood",
                    log==null?"gone":FormattableString.Invariant($"by={log.by} metres={(new Vector2(log.x,log.z)-spot).magnitude:F1}"));
                // A trunk left lying for the one who joins late.
                yield return Shelter28FellOne();
                yield return Shelter28Go(site.Map(0,8),site.centre);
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
            yield return Shelter28Both();                                   // 35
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
                }
                yield return Shelter28Wait(1);
                Shelter28Check(shelter28State.logs.Count==logs+2,"coop: and cuts it up",$"logs={shelter28State.logs.Count} before={logs}");
            }
            yield return Shelter28Both();                                   // 36
            // All but the last job by the host; the guest places the last.
            if(host){
                shelter28State.boards=999;shelter28Version++;
                for(int i=0;i<shelter28Tasks.Count-1;i++)Shelter28Do(7,i,0,0);
            }
            yield return Shelter28Go(site.Map(host?-.6f:.6f,1.7f),site.centre);
            yield return Shelter28Wait(3);
            int money=StreetCash;
            yield return Shelter28Both();                                   // 37
            if(!host)Shelter28Do(7,shelter28Tasks.Count-1,0,0);
            yield return Shelter28Wait(4);
            Shelter28Check(Shelter28Built&&StreetCash==money+Shelter28Pay,"coop: paid once when it is finished",$"before={money} after={StreetCash} built={Shelter28Built}");
            yield return Shelter28Shot(host?"coop-host-finished":"coop-guest-finished");
            yield return Shelter28Both();                                   // 38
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
            yield return Shelter28Both();                                   // 39
            yield return Shelter28Wait(host?3:0);
            Debug.Log($"PROBE shelter28 fails={shelter28Fails}");
        }
        // One guest at a dedicated server (-shelter28Server; -shelter28Again after the server was started anew).
        IEnumerator Shelter28ServerRun(){
            Shelter28CoopSetup();
            yield return Coop16Until(()=>shelter28Heard,60);
            Shelter28Check(coop16Waited,"server: the state arrives","heard="+shelter28Heard);
            var site=shelter28Site;
            yield return Shelter28Go(site.Map(1,6),site.centre);
            yield return Shelter28Wait(3);
            if(Valley.Has("-shelter28Again")){
                Shelter28Check(shelter28State.axe&&shelter28State.stumps.Count==1&&shelter28State.boards==shelter28PerLog,"server: saved and loaded",Shelter28Json());
                yield break;
            }
            yield return Shelter28TakeAxe();
            Shelter28Check(shelter28State.axe,"server: the axe is taken","");
            yield return Shelter28FellOne();
            Shelter28Check(shelter28State.stumps.Count==1,"server: a tree falls","stumps="+shelter28State.stumps.Count);
            yield return Shelter28CutOne(shelter28Stem);
            Shelter28Check(shelter28State.logs.Count==2,"server: two logs","logs="+shelter28State.logs.Count);
            if(shelter28State.logs.Count>0){
                yield return Shelter28ToLog(shelter28State.logs[0].id,0);
                yield return Shelter28Press(GamepadButton.DpadRight);
                yield return Shelter28Wait(1);
                Shelter28Check(shelter28Carry>=0&&Shelter28FindLog(shelter28Carry)?.by==Coop16Me,"server: a log on the shoulder","log="+shelter28Carry);
                yield return Shelter28SawOne();
                Shelter28Check(shelter28State.boards==shelter28PerLog,"server: boards","boards="+shelter28State.boards);
            }
            yield return Shelter28Shot("server-guest");
            string there=Shelter28Json();
            Coop16Stop();
            yield return Shelter28Wait(4);
            Shelter28Check(!shelter28State.axe&&shelter28State.boards==0,"server: one's own shelter is back",Shelter28Json());
            yield return Shelter28Rejoin();
            Shelter28Check(shelter28State.axe&&shelter28State.boards==shelter28PerLog&&shelter28State.stumps.Count==1,"server: it is still as left",Shelter28Json()+" was "+there);
            yield return Shelter28Wait(65);                            // the server writes its world each minute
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
