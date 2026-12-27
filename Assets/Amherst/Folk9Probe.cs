#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    // -folkProbe9 (with -amherstTest -detail): foot slide, walls, roads,
    // overlap, timing and memory, with PASS or FAIL lines. Runs the same with
    // -nofolk9 for the numbers to compare against.
    //   -folk9Hero     the hero from all sides, day and dusk; then with every material forced matte
    //   -folk9Gallery  close-ups of all twelve bodies, day and dusk
    //   -folk9Strip    the player walking, running and stopping, side on
    public sealed partial class Homecoming
    {
        // One shoe watched from outside: how far its ground contact point
        // drifts between touching down and lifting off.
        sealed class Folk9Watch {
            public int who=-1;
            public float near=.022f;   // .012: only while truly on the ground
            Vector2 heel,toe;bool down,low;float drift;int frames;
            public void Reset(){down=false;frames=0;drift=0;}
            public void Look(Vector3 ankle,Vector3 tip,float heelClear,float toeClear,List<float> into){
                bool contact=Mathf.Min(heelClear,toeClear)<near;
                var h=new Vector2(ankle.x,ankle.z);var t=new Vector2(tip.x,tip.z);
                if(contact){
                    bool isHeel=heelClear<toeClear;
                    if(!down){down=true;frames=0;drift=0;}
                    else if(isHeel==low)drift+=isHeel?(h-heel).magnitude:(t-toe).magnitude;
                    low=isHeel;
                    // A shoe that never lifts is counted once a second.
                    if(++frames>=30){into.Add(drift*100);frames=0;drift=0;}
                }else if(down){
                    down=false;
                    if(frames>=3)into.Add(drift*100);
                }
                heel=h;toe=t;
            }
        }
        static string Folk9Stats(List<float> v,out float mean,out float p95){
            mean=p95=0;
            if(v.Count==0)return "no steps";
            v.Sort();
            foreach(var x in v)mean+=x;mean/=v.Count;
            p95=v[Mathf.Min(v.Count-1,(int)(v.Count*.95f))];
            return System.FormattableString.Invariant($"steps {v.Count} mean {mean:F2} cm median {v[v.Count/2]:F2} p95 {p95:F2} max {v[v.Count-1]:F2}");
        }
        static void Folk9Line(bool pass,string what)=>Debug.Log($"AMHERST folk9 {(pass?"PASS":"FAIL")} {what}");

        IEnumerator Folk9Probe(){
            mute=true;
            // URP takes MSAA from the texture it draws into, not from the pipeline asset, so the picture needs the samples the player gets.
            if(auditTarget==null){auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32){antiAliasing=gfx15Asset.msaaSampleCount};lens.targetTexture=auditTarget;}
            Directory.CreateDirectory(TestFolder);
            yield return Settle(20);
            Debug.Log($"AMHERST folk9 probe start on={folk9On}");
            if(Valley.Has("-folk9Hero"))yield return Folk9Hero();
            if(Valley.Has("-folk9Gallery"))yield return Folk9Gallery();
            else if(Valley.Has("-folk9Strip"))yield return Folk9Strip();
            else{
                yield return Folk9Measure("downtown",new Vector2(-389.5f,1575),Heading(new Vector2(-2.5f,-68)),12,45);
                yield return Folk9Measure("campus",new Vector2(-1021,113),Heading(new Vector2(88,-71)),10,25);
                yield return Folk9PlayerSlide();
                yield return Folk9Timing();
            }
            Debug.Log("AMHERST folk9 probe done");
        }
        IEnumerator Folk9Measure(string label,Vector2 at,float bearing,float hour,float seconds){
            yield return FolkStand(at,bearing,hour,0);
            var walkingSteps=new List<float>(4096);var standing=new List<float>(1024);
            var watches=new Folk9Watch[folkPool.Length*2];
            for(int i=0;i<watches.Length;i++)watches[i]=new Folk9Watch();
            var strict=new Folk9Watch[watches.Length];
            for(int i=0;i<strict.Length;i++)strict[i]=new Folk9Watch{near=.012f};
            var flat=new List<float>(4096);var rest=new List<float>(1024);
            var end=new WaitForEndOfFrame();
            float old=Time.captureDeltaTime;Time.captureFramerate=30;
            int samples=0,people=0,inside=0,road=0,overlap=0,knots=0,crossing=0;float closest=99;
            int frames=(int)(seconds*30);
            using var gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
            long allocated=0;int allocFrames=0;
            for(int n=0;n<frames;n++){
                yield return end;
                if(page!=0)page=0;
                if(n>5){allocated+=gc.LastValue;allocFrames++;}
                for(int s=0;s<folkPool.Length;s++){
                    int user=folkPoolUser[s];
                    for(int k=0;k<2;k++){
                        var watch=watches[s*2+k];var close=strict[s*2+k];
                        if(user<0||!folks[user].alive||folks[user].state==FolkState.Sitting){watch.Reset();close.Reset();watch.who=-1;continue;}
                        var f=folks[user];
                        if(watch.who!=f.id){watch.who=f.id;watch.Reset();close.Reset();}
                        var side=k==0?folkPool[s].left:folkPool[s].right;
                        Vector3 ankle=side.ankle.position,toe=side.toe.position;
                        float Ground(Vector3 w){var p=new Vector2(w.x,-w.z);return folkWalks.Kind(p)==FolkWalks.None?data.World(f.map,f.lift+.004f).y:data.Height(p)+folkWalks.Lift(p)+.004f;}
                        float heel=ankle.y-side.heelHeight*f.scale-Ground(ankle),tip=toe.y-side.toeHeight*f.scale-Ground(toe);
                        bool going=f.pace>.6f&&f.vel.sqrMagnitude>.25f;
                        watch.Look(ankle,toe,heel,tip,going?walkingSteps:standing);
                        close.Look(ankle,toe,heel,tip,going?flat:rest);
                        if(n<450&&Valley.Has("-folk9Debug"))Debug.Log(System.FormattableString.Invariant($"AMHERST folk9c {label} {f.id} {n} {k} h {heel:F3} t {tip:F3} heel {ankle.x:F3} {ankle.z:F3} toe {toe.x:F3} {toe.z:F3} c {folk9States[s].gait.contact} v {f.vel.magnitude:F2} {f.state}"));
                    }
                }
                if(n%30!=0)continue;
                samples++;
                for(int i=0;i<folks.Length;i++){
                    var f=folks[i];
                    if(!f.alive)continue;
                    people++;
                    if(town.InBuilding(f.map))inside++;
                    if(f.state==FolkState.Crossing)crossing++;
                    else if(folkWalks.Kind(f.map)!=FolkWalks.Walk&&FolkOnRoad(f.map)&&folkWalks.Kind(f.map)!=FolkWalks.Drive)road++;
                    int around=0;
                    for(int j=0;j<folks.Length;j++){
                        if(j==i||!folks[j].alive)continue;
                        float d=(folks[j].map-f.map).magnitude;
                        if(d<3)around++;
                        if(j>i&&f.state!=FolkState.Sitting&&folks[j].state!=FolkState.Sitting){closest=Mathf.Min(closest,d);if(d<.45f)overlap++;}
                    }
                    if(around>=3)knots++;
                }
            }
            Time.captureDeltaTime=old;
            var w=Folk9Stats(walkingSteps,out float mean,out float p95);
            var st=Folk9Stats(standing,out float smean,out float s95);
            Debug.Log($"AMHERST folk9 {label} people {people/Mathf.Max(1,samples)} mean over {samples} samples; gc bytes per frame {allocated/Mathf.Max(1,allocFrames)} (whole game)");
            Folk9Line(walkingSteps.Count>20&&mean<=1.5f&&p95<=4,$"{label} foot slide walking: {w}");
            Folk9Line(smean<=1.5f,$"{label} foot slide standing: {st}");
            Debug.Log($"AMHERST folk9 {label} foot slide walking, shoe within 1.2 cm of the ground only: {Folk9Stats(flat,out _,out _)}");
            Folk9Line(inside==0,$"{label} inside buildings: {inside} of {people} person samples");
            Folk9Line(road<=people/100,$"{label} on the carriageway off a crossing: {road} of {people} (crossing {crossing})");
            Folk9Line(overlap<=people/200,$"{label} bodies overlapping (<0.45 m): {overlap} of {people}, closest {closest:F2} m");
            Folk9Line(knots<=people/8,$"{label} in knots (3 or more within 3 m): {knots} of {people}");
        }
        // The player: walk, run and stop along a clear path.
        static readonly Vector2 folk9Path=new Vector2(659.22546f,-1038.443f);
        IEnumerator Folk9Start(){
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            page=0;Navigate(-1);
            Place(folk9Path,2.08f);
            walking=true;parked=data.stops[4].position;Pose(1);
            FolkReset();
            yield return Settle(32);
        }
        IEnumerator Folk9PlayerSlide(){
            yield return Folk9Start();
            var end=new WaitForEndOfFrame();
            float old=Time.captureDeltaTime;Time.captureFramerate=30;
            var watches=new[]{new Folk9Watch(),new Folk9Watch()};
            var walk=new List<float>(256);var run=new List<float>(256);var turn=new List<float>(256);
            var strict=new[]{new Folk9Watch{near=.012f},new Folk9Watch{near=.012f}};var flat=new List<float>(256);var rest=new List<float>(256);
            float lowest=9,highest=-9;
            // stand 1 s, walk 4 s, stop 1.5 s, run 3 s, walk 1.5 s, stop 2 s
            for(int n=0;n<390;n++){
                bool w=n>=30&&n<150||n>=195&&n<330,shift=n>=195&&n<285;
                if(w)castHeld.Add(Key.W);
                if(shift)castHeld.Add(Key.LeftShift);
                yield return end;castHeld.Clear();
                var into=shift?run:w?walk:turn;
                var rig=activePerson;
                for(int k=0;k<2;k++){
                    var side=k==0?rig.left:rig.right;
                    Vector3 ankle=side.ankle.position,toe=side.toe.position;
                    float heel=ankle.y-FootSurface(ankle)-side.heelHeight,tip=toe.y-FootSurface(toe)-side.toeHeight;
                    watches[k].Look(ankle,toe,heel,tip,into);
                    strict[k].Look(ankle,toe,heel,tip,into==walk?flat:rest);
                    if(Valley.Has("-folk9Debug")&&n<330)Debug.Log(System.FormattableString.Invariant($"AMHERST folk9d {n} {k} h {heel:F3} t {tip:F3} heel {ankle.x:F3} {ankle.z:F3} toe {toe.x:F3} {toe.z:F3} c {folk9Gait.contact} planted {side.planted} step {(k==0?folk9Left:folk9Right).Stepping} move {folk9Gait.move:F2} v {folk9Gait.speed:F2}"));
                }
                float sole=Mathf.Min(TravelerSole(true),TravelerSole(false));
                if(!shift&&n>10){lowest=Mathf.Min(lowest,sole);highest=Mathf.Max(highest,sole);}
            }
            Time.captureDeltaTime=old;
            var a=Folk9Stats(walk,out float wm,out float w95);
            var b=Folk9Stats(run,out float rm,out float r95);
            var c=Folk9Stats(turn,out float tm,out float t95);
            Folk9Line(wm<=1.5f&&w95<=4,$"player foot slide walking: {a}");
            Debug.Log($"AMHERST folk9 player foot slide walking, shoe within 1.2 cm of the ground only: {Folk9Stats(flat,out _,out _)}");
            Folk9Line(rm<=3,$"player foot slide running: {b}");
            Folk9Line(tm<=2,$"player foot slide standing and stopping: {c}");
            Folk9Line(lowest>-.025f&&highest<.10f,$"player lower sole while walking and standing {lowest:F3}..{highest:F3} m (walk checks allow -0.025..0.10)");
        }
        IEnumerator Folk9Timing(){
            yield return FolkStand(new Vector2(-389.5f,1575),Heading(new Vector2(-2.5f,-68)),12,0);
            walking=false;Pose(1);
            var eye=new Vector2(-389.5f,1575);var aim=new Vector2(-392,1520);
            HoldCamera(data.World(eye,1.7f),data.World(aim,1.2f),60);
            yield return Settle(60);
            var timing=new FrameTiming[1];
            double cpu=0,gpu=0;int n=0;
            folkCostSum=folkCostPeak=0;folkCostFrames=0;
            float until=Time.realtimeSinceStartup+20;
            while(Time.realtimeSinceStartup<until){
                yield return null;
                if(page!=0)page=0;
                FrameTimingManager.CaptureFrameTimings();
                if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].gpuFrameTime>0){cpu+=timing[0].cpuMainThreadFrameTime;gpu+=timing[0].gpuFrameTime;n++;}
            }
            ReleaseCamera();
            int alive=0;for(int i=0;i<folks.Length;i++)if(folks[i].alive)alive++;
            Debug.Log(System.FormattableString.Invariant($"AMHERST folk9 timing downtown frames {n} cpu main {cpu/Mathf.Max(1,n):F2} ms gpu {gpu/Mathf.Max(1,n):F2} ms people {alive} rigs {folkNearCount} mid {folkDrawnMid} far {folkDrawnFar} folk script mean {folkCostSum/Mathf.Max(1,folkCostFrames):F3} ms peak {folkCostPeak:F2} ms"));
            long meshes=0;var seen=new HashSet<Mesh>();
            foreach(var m in folkLooks.meshes)if(m&&seen.Add(m))meshes+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m);
            Debug.Log($"AMHERST folk9 memory: pose meshes {seen.Count} = {meshes>>20} MB, motion library {folk9Library.source.clips.Length} clips, textures in use {(long)Texture.currentTextureMemory>>20} MB, unity allocated {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()>>20} MB, graphics driver {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver()>>20} MB");
        }
        // One townsperson alone, in front of the camera.
        IEnumerator Folk9Hero(){
            float old=Time.captureDeltaTime;Time.captureFramerate=30;
            foreach(var (name,hour) in new[]{("day",13f),("dusk",17.6f)}){
                yield return Folk9Start();
                Valley.RequestHour(hour,true);
                FolkClear();folkCheck=1e9f;anchorClock=1e9f;folkTarget=0;
                for(int i=0;i<90;i++)yield return null;
                People20Rig hero=null;
                foreach(var r in FindObjectsByType<People20Rig>(FindObjectsInactive.Exclude))if(r.hero)hero=r;
                if(!hero){Debug.LogError("AMHERST folk9 hero: no hero in the scene");break;}
                var skins=hero.GetComponentsInChildren<SkinnedMeshRenderer>();
                foreach(var k in skins)foreach(var m in k.sharedMaterials)
                    Debug.Log($"AMHERST folk9 hero {k.name} on {k.enabled} {m.shader.name} smooth {m.GetFloat("_Smoothness"):F2} channel {(m.HasFloat("_SmoothnessTextureChannel")?m.GetFloat("_SmoothnessTextureChannel"):0)} keys {string.Join(" ",m.shaderKeywords)} map {(m.mainTexture?m.mainTexture.graphicsFormat.ToString():"none")}");
                var kept=System.Array.ConvertAll(skins,k=>k.sharedMaterials);
                foreach(bool matte in new[]{false,true}){
                    if(matte)foreach(var k in skins){
                        var set=k.materials;
                        foreach(var m in set){m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");m.SetFloat("_Smoothness",.05f);}
                    }
                    string tail=matte?"-matte":"";
                    foreach(var (side,turn) in new[]{("front",0f),("side",Mathf.PI/2),("back",Mathf.PI)}){
                        HoldCamera(data.World(player+Direction(heading+turn+.25f)*2.7f,1.25f),data.World(player,.92f),42);
                        for(int i=0;i<10;i++)yield return null;
                        yield return Shot($"hero-{name}-{side}{tail}");
                    }
                    var head=hero.animator.GetBoneTransform(HumanBodyBones.Head).position+Vector3.up*.06f;
                    var from=data.World(player+Direction(heading+.45f)*.85f,0);from.y=head.y+.02f;
                    HoldCamera(from,head,34);
                    for(int i=0;i<10;i++)yield return null;
                    yield return Shot($"hero-{name}-face{tail}");
                    if(matte)continue;
                    float knee=0;
                    foreach(var (a,b,c) in new[]{(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot),(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot)}){
                        Vector3 p=hero.animator.GetBoneTransform(a).position,q=hero.animator.GetBoneTransform(b).position,r=hero.animator.GetBoneTransform(c).position;
                        knee=Vector3.Angle(q-p,r-q);Debug.Log($"AMHERST folk9 hero {name} {b} bend {knee:F1} degrees");
                    }
                }
                for(int i=0;i<skins.Length;i++)skins[i].sharedMaterials=kept[i];
                if(!hero.cloth){ReleaseCamera();folkCheck=0;anchorClock=0;continue;}
                Debug.Log($"AMHERST folk9 hero {name} cloth was {(hero.cloth.enabled?"on":"off")} in the pictures so far, on in the two that follow");
                hero.cloth.enabled=true;hero.cloth.ClearTransformMotion();
                foreach(var (side,turn) in new[]{("front",0f),("side",Mathf.PI/2)}){
                    HoldCamera(data.World(player+Direction(heading+turn+.25f)*2.7f,1.25f),data.World(player,.92f),42);
                    for(int i=0;i<45;i++)yield return null;
                    yield return Shot($"hero-{name}-{side}-cloth");
                }
                hero.cloth.enabled=false;
                ReleaseCamera();folkCheck=0;anchorClock=0;
            }
            Time.captureDeltaTime=old;
        }
        IEnumerator Folk9Gallery(){
            var spot=new Vector2(-389.5f,1575);
            float old=Time.captureDeltaTime;Time.captureFramerate=30;
            spot=new Vector2(-1021,113);
            foreach(var (name,hour) in new[]{("day",13f),("dusk",17.6f)}){
                yield return FolkStand(spot,Heading(new Vector2(88,-71)),hour,0);
                walking=false;Pose(1);
                var at=spot+Direction(Heading(new Vector2(88,-71)))*6;
                for(int i=0;i<120;i++)yield return null;
                for(int k=0;k<40&&folkWalks.Kind(at)!=FolkWalks.Walk;k++)at+=new Vector2(.25f,0);
                var sun=new Vector2(Valley.SunDir.x,-Valley.SunDir.z);
                float face=sun.sqrMagnitude>.01f?Heading(sun.normalized):0;
                for(int rig=0;rig<folk9Bodies;rig++){
                    FolkClear();folkCentre=FolkEye;
                    var f=FolkMake(0,at,face);
                    f.rig=rig;f.look=0;f.wear=0;f.state=FolkState.Standing;f.act=Doing.Bus;f.clock=1e6f;f.pace=0;f.face=at+Direction(face);
                    f.scale=f.wide=1;f.jogger=false;f.lead=-1;
                    var eye=at+Direction(face)*2.55f;
                    HoldCamera(data.World(eye,f.lift+1.25f),data.World(at,f.lift+.92f),45);
                    folkTarget=1;folkCheck=1e9f;anchorClock=1e9f;
                    for(int i=0;i<24;i++)yield return null;
                    yield return Shot($"body-{name}-{rig:D2}");
                    var head=f.near>=0?folkPool[f.near].head.position:data.World(at,f.lift+1.65f);
                    var close=at+Direction(face-.25f)*.85f;
                    HoldCamera(new Vector3(close.x,head.y+.02f,-close.y),head+Vector3.down*.03f,34);
                    for(int i=0;i<8;i++)yield return null;
                    yield return Shot($"face-{name}-{rig:D2}");
                    Debug.Log($"AMHERST folk9 gallery {name} body {rig} near {f.near} alive {folkAlive}");
                }
                // All three tops of four bodies, side by side.
                FolkClear();
                var side=new Vector2(-Direction(face).y,Direction(face).x);
                for(int k=0;k<12;k++){
                    var p=at+side*((k%6-2.5f)*.8f)-Direction(face)*(k/6*1.3f);
                    var g=FolkMake(k,p,face);
                    g.rig=k%folk9Bodies;g.look=1+k%2;g.wear=0;g.state=FolkState.Standing;g.act=k%3==0?Doing.Phone:Doing.Bus;g.clock=1e6f;g.pace=0;g.jogger=false;g.lead=-1;g.face=p+Direction(face);
                }
                var back=at+Direction(face)*5.2f;
                HoldCamera(data.World(back,1.9f),data.World(at,.9f),50);
                folkTarget=12;folkCheck=1e9f;
                for(int i=0;i<30;i++)yield return null;
                yield return Shot($"group-{name}");
                ReleaseCamera();
                folkCheck=0;anchorClock=0;
            }
            Time.captureDeltaTime=old;
        }
        IEnumerator Folk9Strip(){
            yield return Folk9Start();
            FolkClear();folkCheck=1e9f;anchorClock=1e9f;folkTarget=0;
            var end=new WaitForEndOfFrame();
            float old=Time.captureDeltaTime;Time.captureFramerate=30;
            for(int n=0;n<300;n++){
                bool w=n>=30&&n<225,shift=n>=120&&n<195;
                if(w)castHeld.Add(Key.W);
                if(shift)castHeld.Add(Key.LeftShift);
                var right=Direction(heading+Mathf.PI/2);
                var eye=player+right*3.3f;
                HoldCamera(data.World(eye,data.World(player,0).y-data.World(eye,0).y+1.05f),data.World(player,.9f),40);
                yield return end;castHeld.Clear();
                // stand, start, walk, into the run, sprint, back to walk, stop
                bool take=n==28||n==33||n==38||n>=80&&n<112&&n%4==0||n==122||n==126||n>=160&&n<184&&n%3==0||n==227||n==231||n==236||n==245||n==290;
                if(take){
                    var img=CaptureView();
                    File.WriteAllBytes(Path.Combine(TestFolder,$"strip-{n:D3}.png"),img.EncodeToPNG());
                    Destroy(img);
                }
            }
            Time.captureDeltaTime=old;ReleaseCamera();
        }
    }
}
#endif
