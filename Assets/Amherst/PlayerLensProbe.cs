#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Amherst.WorldData;

namespace Amherst {
    public sealed partial class Homecoming {
        // One fresh, graphical -amherstTest -moveProbe -lensProbe <case> player per trial.
        // Observe the output camera independently of the rig that currently owns it.
        sealed class LensStudy {
            readonly Homecoming g;
            readonly Camera cam;
            readonly WaitForEndOfFrame end=new WaitForEndOfFrame();
            readonly Collider[] overlaps=new Collider[64];
            readonly RaycastHit[] hits=new RaycastHit[64];
            readonly List<Sample> frames=new List<Sample>(2048);
            readonly List<(string name,Texture2D image)> pictures=new List<(string,Texture2D)>();
            int rendered=-1;
            double renderedAt,issuedAt;
            Quaternion renderedTurn;
            Vector3 renderedEye;
            float renderedFov;
            int issuedFrame;
            float initialYaw,initialFov;
            string pending;
            int yawSign;
            public int failures,boardFrames,filmFrames,returnFrames,rampFrames;
            public float peakSpeed,reverseSpeed;
            public bool woke,lower;
            public LensStudy(Homecoming game){g=game;cam=g.lens;}

            struct Sample {
                internal string phase,cut,obstacle;
                internal int frame,shot,view;
                internal bool walk,visible,clip,blocked,framed,boarding,aim,owned,blend;
                internal double time;
                internal Vector2 map;
                internal Vector3 eye,focus,uv,top;
                internal Quaternion turn;
                internal float fov,near,speed,step,angle,distance;
                internal BoltwoodSupport.Level level;
                internal int outcome;
            }

            public void Check(bool ok,string message){
                if(ok)return;
                failures++;
                Debug.LogError("PROBE FAIL lens "+message);
            }

            // No input polling or second camera update. Stamp the URP frame before screen readback.
            void Rendered(ScriptableRenderContext context,Camera camera){
                if(camera!=cam)return;
                rendered=Time.frameCount;
                renderedAt=Time.realtimeSinceStartupAsDouble;
                renderedEye=cam.transform.position;
                renderedTurn=cam.transform.rotation;
                renderedFov=cam.fieldOfView;
            }

            public void Expect(string command,int sign){
                Check(pending==null&&g.GameOwnsInput,"lens input masked or outstanding");
                initialYaw=cam.transform.eulerAngles.y;
                initialFov=cam.fieldOfView;
                pending=command;yawSign=sign;
                issuedFrame=Time.frameCount;issuedAt=Time.realtimeSinceStartupAsDouble;
            }

            void Response(){
                if(pending==null)return;
                float response=yawSign==0?initialFov-renderedFov:
                    yawSign*Mathf.DeltaAngle(initialYaw,renderedTurn.eulerAngles.y);
                int wait=rendered-issuedFrame;
                if(response<.15f&&wait<12)return;
                double ms=(renderedAt-issuedAt)*1000;
                Debug.Log(FormattableString.Invariant($"PROBE lens input {pending} issued={issuedFrame} render={rendered} frames={wait} ms={ms:F3} degrees={response:F3}"));
                Check(response>=.15f&&wait>0&&wait<=4&&ms>=0,pending+" missing or late response");
                pending=null;
            }

            bool External(Collider c){
                if(c.attachedRigidbody==g.chassis||c.transform.IsChildOf(g.walker))return false;
                return g.walking||!c.transform.IsChildOf(g.car);
            }
            Collider Overlap(int n){
                if(n==overlaps.Length)throw new InvalidOperationException("lens overlap buffer full");
                for(int i=0;i<n;i++)if(External(overlaps[i]))return overlaps[i];
                return null;
            }
            Collider Occluder(Vector3 target){
                Vector3 line=target-renderedEye;
                float length=line.magnitude;
                if(length<=.05f)return null;
                int n=Physics.RaycastNonAlloc(renderedEye,line/length,hits,length-.05f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                if(n==hits.Length)throw new InvalidOperationException("lens ray buffer full");
                Collider first=null;
                for(int i=0;i<n;i++){
                    if(hits[i].distance>=length||!External(hits[i].collider))continue;
                    first=hits[i].collider;length=hits[i].distance;
                }
                return first;
            }
            Collider Clipped(){
                // Include the optical centre (rays alone miss a lens starting inside a solid)
                // and a 1 cm slab covering the actual near rectangle, including lens shift.
                var eye=Overlap(Physics.OverlapSphereNonAlloc(renderedEye,.015f,overlaps,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore));
                if(eye)return eye;
                var a=cam.ViewportToWorldPoint(new Vector3(0,0,cam.nearClipPlane));
                var b=cam.ViewportToWorldPoint(new Vector3(1,1,cam.nearClipPlane));
                var extent=Quaternion.Inverse(renderedTurn)*(b-a)*.5f;
                return Overlap(Physics.OverlapBoxNonAlloc((a+b)*.5f,
                    new Vector3(Mathf.Abs(extent.x),Mathf.Abs(extent.y),.005f),
                    overlaps,renderedTurn,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore));
            }

            static bool InFrame(Vector3 v,float near)=>v.z>near&&v.x>.01f&&v.x<.99f&&v.y>.01f&&v.y<.99f;
            void Read(string phase){
                if(rendered!=Time.frameCount||renderedEye!=cam.transform.position||
                   renderedTurn!=cam.transform.rotation||renderedFov!=cam.fieldOfView)
                    throw new InvalidOperationException("missing or changed player lens after URP "+phase);
                Response();
                bool film=g.Cine132Active,board=g.Playing55;
                var f=new Sample{phase=phase,frame=rendered,time=renderedAt,map=g.player,
                    eye=renderedEye,turn=renderedTurn,fov=renderedFov,near=cam.nearClipPlane,
                    view=g.View33,walk=g.walking,speed=g.speed,level=g.boltwoodPose.Surface,
                    boarding=board,shot=film?g.cine132Cut:-1,aim=g.guns27Aiming,owned=g.shotCamera,
                    blend=g.returningTalk32||film&&g.blendTime278<easeTalk32,outcome=g.street13Outcome};
                if(film){
                    f.focus=f.top=EyesTalk32(g.cine132Body.rig);
                    f.visible=g.cine132Body.rig.body.gameObject.activeInHierarchy;
                    if(!f.blend&&f.owned&&!g.GameOwnsInput)filmFrames++;
                }else if(g.walking&&!board){
                    f.focus=g.activePerson.spine.position;
                    f.top=g.activePerson.head.position;
                    f.visible=g.activePerson.body.gameObject.activeInHierarchy;
                }else{
                    f.focus=g.car.TransformPoint(0,.72f,0);
                    f.top=g.car.TransformPoint(0,1.2f,0);
                    f.visible=g.car.gameObject.activeInHierarchy;
                }
                if(g.returningTalk32)returnFrames++;
                if(board)boardFrames++;
                peakSpeed=Mathf.Max(peakSpeed,g.speed);reverseSpeed=Mathf.Min(reverseSpeed,g.speed);
                if(f.level==BoltwoodSupport.Level.Ramp&&g.motoring)rampFrames++;
                if(f.level==BoltwoodSupport.Level.Lower&&g.motoring)lower=true;
                f.uv=cam.WorldToViewportPoint(f.focus);f.top=cam.WorldToViewportPoint(f.top);
                f.distance=Vector3.Distance(f.eye,f.focus);
                f.framed=f.visible&&InFrame(f.uv,f.near)&&InFrame(f.top,f.near);
                var clip=Clipped();
                var obstacle=Occluder(f.focus);
                f.clip=clip!=null;f.blocked=obstacle!=null;
                if(g.rooms19Room!=null){
                    // The room's authored wall and furniture volumes also cover non-PhysX scenery.
                    var room=g.rooms19Room;
                    var p=room.root.InverseTransformPoint(f.eye);
                    if(!room.room.Airy(p.x,p.z,p.y))f.clip=true;
                }
                if(clip||obstacle){
                    var c=clip?clip:obstacle;
                    var at=c.bounds.center;
                    f.obstacle=FormattableString.Invariant($"{c.name} layer={c.gameObject.layer} xyz={at.x:F2}/{at.y:F2}/{at.z:F2}").Replace(',',' ');
                }
                if(film&&g.cine134CutFrame==rendered)f.cut="film";
                if(f.outcome==1&&g.street13Moved&&!woke){f.cut="clinic";woke=true;}
                if(frames.Count>0){
                    var prior=frames[frames.Count-1];
                    if(prior.frame+1!=f.frame)throw new InvalidOperationException("gap in lens samples");
                    f.angle=Quaternion.Angle(prior.turn,f.turn);
                    f.step=Vector3.Distance(prior.eye,f.eye);
                    // Only the first rendered frame of a requested 180 degree view change is a cut.
                    if(prior.phase!=phase&&(phase=="rear-view"||phase=="reverse-return")&&f.angle>=150)
                        f.cut=phase;
                }
                frames.Add(f);
            }

            // Sample uninterrupted frame sequences. Read only selected screens here and defer PNG encoding.
            public IEnumerator Observe(string phase,float seconds,Func<bool> done=null){
                RenderPipelineManager.endCameraRendering+=Rendered;
                try{
                    float t=0;
                    do{
                        yield return null;
                        yield return end;
                        Read(phase);
                        t+=g.ride19Dt;
                        if(done!=null&&done())break;
                    }while(t<seconds&&frames.Count<12000);
                    if(frames.Count>=12000)throw new TimeoutException("lens phase "+phase);
                }finally{RenderPipelineManager.endCameraRendering-=Rendered;}
            }
            public void Picture(string name){
                var image=g.CaptureView();
                g.Require(image!=null&&rendered==Time.frameCount&&image.width==cam.pixelWidth&&
                    image.height==cam.pixelHeight,"lens capture "+name);
                pictures.Add((name,image));
                Debug.Log($"PROBE lens picture {name} frame={rendered}");
            }

            public void Finish(string trial){
                Check(pending==null&&frames.Count>=10,"incomplete trace");
                float worst=0,uncut=0;
                int clips=0,blocked=0,lost=0,jumps=0,stable=0;
                using(var file=new StreamWriter(Path.Combine(g.TestFolder,"lens.csv"))){
                    file.WriteLine("phase,frame,render_s,east,south,speed,walk,view,aim,boarding,level,shot,held,blend,outcome,cut,eye_x,eye_y,eye_z,qx,qy,qz,qw,fov,near,subject_x,subject_y,subject_z,u,v,depth,top_u,top_v,top_depth,distance,visible,framed,clip,occluded,collider,step_m,angle_deg");
                    foreach(var f in frames){
                        worst=Mathf.Max(worst,f.angle);
                        if(f.cut==null){
                            uncut=Mathf.Max(uncut,f.angle);
                            if(!(f.angle<=20))jumps++;
                        }
                        if(f.clip)clips++;
                        // Measure both sides of transitions. During a blend the speaker and
                        // player can each legitimately be out of frame for part of the shot.
                        if(!f.blend&&!f.boarding&&f.outcome==0){
                            stable++;
                            if(!f.framed)lost++;
                            if(f.blocked)blocked++;
                        }
                        file.WriteLine(FormattableString.Invariant($"{f.phase},{f.frame},{f.time:F6},{f.map.x:F3},{f.map.y:F3},{f.speed:F3},{f.walk},{f.view},{f.aim},{f.boarding},{f.level},{f.shot},{f.owned},{f.blend},{f.outcome},{f.cut},{f.eye.x:F4},{f.eye.y:F4},{f.eye.z:F4},{f.turn.x:R},{f.turn.y:R},{f.turn.z:R},{f.turn.w:R},{f.fov:F3},{f.near:F4},{f.focus.x:F4},{f.focus.y:F4},{f.focus.z:F4},{f.uv.x:F5},{f.uv.y:F5},{f.uv.z:F4},{f.top.x:F5},{f.top.y:F5},{f.top.z:F4},{f.distance:F4},{f.visible},{f.framed},{f.clip},{f.blocked},{f.obstacle},{f.step:F4},{f.angle:F4}"));
                    }
                }
                foreach(var (name,image) in pictures){
                    try{
                        float hi=0,lo=1;
                        for(int y=8;y<image.height;y+=24)for(int x=8;x<image.width;x+=24){
                            float l=image.GetPixel(x,y).grayscale;
                            hi=Mathf.Max(hi,l);lo=Mathf.Min(lo,l);
                        }
                        Check(hi-lo>.03f,"empty screen "+name);
                        File.WriteAllBytes(Path.Combine(g.TestFolder,name+".png"),image.EncodeToPNG());
                    }finally{Destroy(image);}
                }
                Debug.Log(FormattableString.Invariant($"PROBE lens summary {trial} frames={frames.Count} stable={stable} lost={lost} clips={clips} occluded={blocked} jumps={jumps} maxDeg={worst:F3} uncutDeg={uncut:F3}"));
                Check(stable>0&&lost==0&&clips==0&&blocked==0&&jumps==0,"lens trace "+trial);
                g.Require(failures==0,"lens "+trial+" failures="+failures);
                Debug.Log("PROBE PASS lens "+trial);
            }
        }

        // Find a walkable stretch of the library service passage. Require opposite tall
        // SolidWorld faces at three stations. A lone post or a parked car cannot qualify.
        bool LensWall(Collider wall){
            foreach(var slot in solid8Pool[0])
                if(slot.box==wall&&slot.shape!=null)
                    return slot.shape.source==Solid8Source.Building||slot.shape.source==Solid8Source.Mesh;
            return false;
        }
        bool LensPassage(out Vector2 start,out float turn){
            start=default;turn=0;
            for(int i=0;i<60;i++){
                var at=new Vector2(-450+i*.45f,1517.7f);
                if(Move10Run(at,Vector2.right,2)<2)continue;
                bool pair=true;
                float north=0,south=0;
                for(int j=0;j<=2;j++){
                    var origin=data.World(at+Vector2.right*j,1.55f);
                    if(!Physics.Raycast(origin,Vector3.forward,out var a,4,1<<Solid8Layer,QueryTriggerInteraction.Ignore)
                        ||!Physics.Raycast(origin,Vector3.back,out var b,4,1<<Solid8Layer,QueryTriggerInteraction.Ignore)
                        ||a.distance<.75f||b.distance<.75f||a.distance+b.distance>5.8f||
                        a.normal.z>-.85f||b.normal.z<.85f||!LensWall(a.collider)||!LensWall(b.collider)){
                        pair=false;break;
                    }
                    north=a.distance;south=b.distance;
                }
                if(!pair)continue;
                start=at;turn=north<south?1:-1;
                Debug.Log(FormattableString.Invariant($"PROBE lens alley east={at.x} south={at.y} northWall={north:F3} southWall={south:F3}"));
                return true;
            }
            return false;
        }

        bool lensAim536;
        IEnumerator PlayerLensProbe(){
            string[] args=Environment.GetCommandLineArgs();
            int index=Array.IndexOf(args,"-lensProbe");
            Require(index>=0&&index+1<args.Length,"supply lens probe case");
            string trial=args[index+1];
            Require(testing&&Move10On&&!move10Scripted&&!coop16On&&!coop16ServerOn&&
                !Application.isBatchMode&&!Valley.Headless&&Time.captureDeltaTime==0&&
                lens&&lens.targetTexture==null&&GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset,
                "lens requires solo graphical URP player and live clock");
            Directory.CreateDirectory(TestFolder);
            page=0;Navigate(-1);
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            yield return Settle(20);
            Require(SolidWorldLive&&street13On&&GameOwnsInput&&castHeld.Count==0&&castTaps.Count==0,
                "lens world or controls unavailable");
            var study=new LensStudy(this);
            var site=new Vector2(660,-1045); // Cherry Lane
            float bearing=-30*Mathf.Deg2Rad,turn=0;
            bool foot=trial=="walk"||trial=="alley"||trial=="scene"||trial=="respawn";
            if(trial=="diner"){
                var host=Rooms19Host.Live;
                Require(host!=null&&host.Count>0,"rooms unavailable");
                yield return host.CoopEnter();
                Require(rooms19Room!=null&&host.Inside==rooms19Room&&!host.Fading&&walking,"diner entry");
            }else{
                if(trial=="garage"||trial=="ascent"){
                    Require(data.boltwood!=null,"missing Boltwood plan");
                    var edge=data.boltwood.contact;
                    site=new Vector2((edge.Left+edge.Right)*.5f,trial=="ascent"?edge.Toe+5:edge.North-3);
                    bearing=trial=="ascent"?0:Mathf.PI;
                }else if(trial=="scene"){
                    Require(missions13!=null,"mission book unavailable");
                    introShotVisited=true;introShotSite=CandidoSpot;
                    site=CandidoSpot;
                }else if(trial=="alley"){
                    site=new Vector2(-437,1517.7f);
                    bearing=Mathf.PI*.5f;
                }
                Place(site,bearing,trial=="ascent"?BoltwoodLayer:0);
                yield return Settle(20);
                Require(town.Switch30Ground(site),"lens missing contact at "+site);
                if(trial=="alley"){
                    Solid8Rebuild(site,Vector2.right);
                    Require(LensPassage(out site,out turn),"no verified two-sided BackLane passage");
                }else if(trial=="scene"){
                    bool found=false;
                    for(int k=0;k<8;k++){
                        bearing=k*Mathf.PI/4;
                        site=CandidoSpot-Direction(bearing)*2.15f;
                        if(Missions13Free(site)&&!ParkedAt(site,.4f)){found=true;break;}
                    }
                    Require(found,"Candido mark obstructed");
                }else if(trial!="garage"&&trial!="ascent"){
                    Require(LaneNear(site,Direction(bearing),out var lane,out bearing),"missing Cherry Lane");
                    site=lane;
                }
                Place(site,bearing,trial=="ascent"?BoltwoodLayer:0);
                if(foot){
                    ParkAside(site-Direction(bearing)*14,Direction(bearing));
                    walking=true;
                }
                SetView33(0);
            }
            yield return Settle(30);
            Require(town.Switch30Ground(player)&&!shotCamera&&GameOwnsInput&&(!foot||Move10Active),
                "lens setup is not live "+trial);
            Debug.Log($"PROBE lens begin {trial} unity={Application.unityVersion} gpu={SystemInfo.graphicsDeviceType} size={lens.pixelWidth}x{lens.pixelHeight}");
            var forward=Actions.Legacy(Cmd.Forward);
            var enter=Actions.Legacy(Cmd.EnterExit);
            var reverse=Actions.Legacy(Cmd.ReverseDrop);
            var look=Actions.Legacy(Cmd.LookBack);
            var origin=player;
            int impacts=crash8Impacts;
            yield return study.Observe("ready",.4f);
            // A fresh player exits after Finish. Release all injected controls before evaluating the trace.
            switch(trial){
                case "road":{
                    board18Shown=true;
                    foreach(bool exiting in new[]{true,false}){
                        string label=exiting?"exit":"entry";
                        int prior=study.boardFrames;
                        castTaps.Add(enter);
                        yield return study.Observe(label,0);
                        castTaps.Remove(enter);
                        yield return study.Observe(label,.6f);
                        study.Picture(label);
                        yield return study.Observe(label,6,()=>!Playing55);
                        study.Check(walking==exiting&&study.boardFrames>prior&&!Playing55&&board18In!=exiting,label+" animation");
                        yield return study.Observe(label+"-settled",.45f);
                        study.Picture(label+"-settled");
                    }
                    board18Shown=false;
                    float startYaw=lens.transform.eulerAngles.y;
                    study.Expect("pad-look",1);
                    Pad16Look(.62f,.08f);
                    yield return study.Observe("free-look",.65f);
                    study.Check(Mathf.DeltaAngle(startYaw,lens.transform.eulerAngles.y)>20&&!walking&&
                        (player-origin).magnitude<.5f,"independent chase look");
                    study.Picture("free-look");
                    castHeld.Add(forward);
                    yield return study.Observe("drive",2);
                    castHeld.Remove(forward);
                    study.Check(motoring&&study.peakSpeed>3&&Vector2.Dot(player-origin,Direction(bearing))>3,"forward travel");
                    study.Picture("drive");
                    break;
                }
                case "reverse":{
                    castHeld.Add(reverse);
                    yield return study.Observe("reverse",1);
                    study.Picture("reverse");
                    castHeld.Add(look);
                    yield return study.Observe("rear-view",.7f);
                    study.Check(speed< -1&&Vector3.Dot(lens.transform.forward,car.forward)<-.8f,"reverse rear view");
                    study.Picture("rear-view");
                    castHeld.Remove(look);
                    yield return study.Observe("reverse-return",.6f);
                    castHeld.Remove(reverse);
                    study.Check(motoring&&study.reverseSpeed< -1&&Vector2.Dot(player-origin,Direction(bearing))< -1&&
                        Vector3.Dot(lens.transform.forward,car.forward)>.8f,"reverse travel and view recovery");
                    study.Picture("reverse-return");
                    break;
                }
                case "walk":{
                    castHeld.Add(forward);
                    yield return study.Observe("walk",1.4f);
                    castHeld.Remove(forward);
                    study.Check(Move10Active&&Vector2.Distance(player,origin)>1,"walking travel");
                    study.Picture("walk");
                    yield return study.Observe("rest",.65f);
                    float startYaw=lens.transform.eulerAngles.y;
                    study.Expect("look-back",-1);
                    castHeld.Add(look);
                    yield return study.Observe("turn",.48f);
                    castHeld.Remove(look);
                    study.Check(Mathf.DeltaAngle(startYaw,lens.transform.eulerAngles.y)< -20,"walk turn");
                    study.Picture("turn");
                    Arms29Give(7,20);Arms29Draw(7);
                    yield return study.Observe("draw",.8f);
                    float wide=lens.fieldOfView;
                    study.Expect("aim",0);
                    lensAim536=true;
                    yield return study.Observe("aim",.65f);
                    lensAim536=false;
                    study.Check(Guns27Out&&guns27Aiming&&arms29Held==7&&guns27AimW>.99f&&
                        Mathf.Abs(lens.fieldOfView-Arms29.Rows[7].fov)<1&&lens.fieldOfView<wide-3,"shoulder zoom");
                    study.Picture("aim");
                    yield return study.Observe("release",.6f);
                    study.Check(!guns27Aiming&&Mathf.Abs(lens.fieldOfView-wide)<1,"release zoom");
                    study.Picture("release");
                    break;
                }
                case "alley":{
                    castHeld.Add(forward);
                    yield return study.Observe("passage",3,()=>player.x-origin.x>=1.2f);
                    castHeld.Remove(forward);
                    yield return study.Observe("stop",.5f);
                    study.Check(Move10Active&&player.x-origin.x>=1.2f,"alley travel");
                    study.Picture("passage");
                    Vector3 back=Vector3.forward*turn;
                    var pivot=walker.position+Vector3.up*1.55f;
                    bool hit=Physics.Raycast(pivot,back,out var wall,3.12f,1<<Solid8Layer,QueryTriggerInteraction.Ignore);
                    study.Check(hit&&LensWall(wall.collider),"no real obstruction on normal camera arm");
                    float rotated=0;
                    while(rotated<Mathf.PI*.5f){
                        float step=Mathf.Min(Mathf.PI*.5f-rotated,Mathf.Max(.001f,ride19Dt*1.8f));
                        Pad16Look(turn*step,0);rotated+=step;
                        yield return study.Observe("sweep",0);
                    }
                    yield return study.Observe("obstructed",.8f);
                    var eye=lens.transform.position;
                    float reach=Vector3.Dot(eye-pivot,back);
                    Debug.Log(FormattableString.Invariant($"PROBE lens obstruction distance={wall.distance:F3} projectedReach={reach:F3}"));
                    study.Check(hit&&reach<wall.distance&&Vector3.Dot(lens.transform.forward,-back)>.5f,
                        "failed to clear alley wall");
                    study.Picture("obstructed");
                    break;
                }
                case "garage":
                case "ascent":{
                    bool up=trial=="ascent";
                    var edge=data.boltwood.contact;
                    study.Check(BoltwoodBelow==up,"wrong garage start level");
                    castHeld.Add(forward);
                    yield return study.Observe("ramp",9,()=>study.rampFrames>=4);
                    study.Picture("ramp");
                    yield return study.Observe("crossing",9,()=>up?player.y<edge.North-1:player.y>edge.Toe+3);
                    castHeld.Remove(forward);
                    study.Check(study.rampFrames>=4&&motoring&&Vector2.Distance(player,origin)>25&&
                        (up?!BoltwoodBelow&&player.y<edge.North:study.lower&&boltwoodPose.Surface==BoltwoodSupport.Level.Lower),
                        "garage ramp crossing");
                    study.Picture("landing");
                    break;
                }
                case "diner":{
                    study.Picture("interior");
                    float before=lens.transform.eulerAngles.y;
                    study.Expect("diner-look",-1);
                    castHeld.Add(look);
                    yield return study.Observe("indoor-turn",.55f);
                    castHeld.Remove(look);
                    yield return study.Observe("indoor-stop",.4f);
                    study.Check(rooms19Room!=null&&Rooms19StillIn(rooms19Room)&&
                        Mathf.DeltaAngle(before,lens.transform.eulerAngles.y)< -25,"interior turn");
                    study.Picture("indoor-turn");
                    break;
                }
                case "scene":{
                    Cine132Queue(Cine132Find("cvs"),false,CandidoSpot);
                    yield return study.Observe("opening",3,()=>Cine132Active);
                    study.Check(Cine132Active&&shotCamera&&!GameOwnsInput,"cutscene did not take control");
                    yield return study.Observe("dialogue",1.3f);
                    study.Picture("dialogue");
                    yield return study.Observe("film",14,()=>!Cine132Active);
                    study.Check(cine132Time>=cine132Length&&study.filmFrames>=5,"cutscene ended early");
                    yield return study.Observe("handoff",4,()=>!returningTalk32);
                    yield return study.Observe("recovered",.45f);
                    study.Check(study.returnFrames>0&&!Cine132Active&&!returningTalk32&&!shotCamera&&GameOwnsInput,"handoff");
                    study.Picture("handoff");
                    break;
                }
                case "respawn":{
                    int count=street13KnockOuts;
                    var clinic=Street13Nearest(street13Clinics);
                    Street13Hurt(1000);
                    yield return study.Observe("knockout",.75f);
                    study.Check(street13Outcome==1,"knockout missing");
                    study.Picture("knockout");
                    yield return study.Observe("respawn",9,()=>study.woke&&street13Outcome==0);
                    yield return study.Observe("clinic",.8f);
                    study.Check(study.woke&&street13KnockOuts==count+1&&street13Outcome==0&&
                        street13Health>0&&walking&&Move10Active&&Vector2.Distance(player,origin)>30&&
                        Vector2.Distance(player,clinic)<80&&town.Switch30Ground(player),"clinic respawn");
                    study.Picture("clinic");
                    break;
                }
                default:throw new ArgumentException("unknown lens probe "+trial);
            }
            if(trial=="scene"||trial=="respawn"){
                study.Expect("control-return",-1);
                castHeld.Add(look);
                yield return study.Observe("control-return",.5f);
                castHeld.Remove(look);
                study.Picture("control-return");
            }
            study.Check(GameOwnsInput&&!shotCamera&&castTaps.Count==0&&castHeld.Count==0&&
                !Valley.Failed(Valley.Sys.Play)&&crash8Impacts==impacts,"input, camera or impact state");
            study.Finish(trial);
        }
    }
}
#endif
