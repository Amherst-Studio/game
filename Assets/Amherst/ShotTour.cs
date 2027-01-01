#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // The picture harness of the detail pass.
    //   Amherst -amherstTest -shotTour            (add -shotHud to keep the HUD)
    //   AMHERST_SHOTS   path of the shot list (CSV)
    //   AMHERST_OUTPUT  folder that receives one 1920x1080 PNG per row
    // Row: name,eyeX,eyeZ,aimX,aimZ,eyeHeightAboveGround,fovDegrees,hour,weather,mode,settleSeconds
    //   eye/aim   map metres (x east, z south), the numbers the map and every other harness use
    //   weather   0 fair, 1 overcast, 2 rain, 3 valley fog (or clear, cloud, rain, mist)
    //   mode      drive  the car on the lane nearest to the view line, chase camera (height and fov are the game's)
    //             walk   the traveler standing in front of the eye point, third-person camera (height and fov are the game's)
    //             crossing  walk the specified terrain edge both ways and sample vehicle clearance
    //             coast  test a short drive from eye to aim with live vehicle physics
    //             boundary  coast out from open ground 25–60 m inside the survey and verify the return
    //             seat   as drive, seen from the driver's seat
//             free   a fixed camera exactly at the eye, eyeHeight above the ground, looking at the aim point
    // Lines starting with # and a header line are skipped. The simulation runs while a shot settles.
    public sealed partial class Homecoming
    {
        struct ShotRow {
            public string name,mode;
            public Vector2 eye,aim;
            public float height,fov,hour,settle;
            public int weather;
        }
        readonly List<float> shotFrame=new List<float>(4096),shotMain=new List<float>(4096),shotGpu=new List<float>(4096);
        readonly FrameTiming[] shotTiming=new FrameTiming[1];

        IEnumerator ShotTour()=>ShotGuard(Valley.Has("-conteProbe")?ConteProbe():Valley.Has("-afterSchool")?SchoolOpening():ShotRows());

        // Runs a coroutine tree by hand so an exception anywhere inside it is reported instead of silently ending the run.
        IEnumerator ShotGuard(IEnumerator root){
            var stack=new Stack<IEnumerator>();
            stack.Push(root);
            while(stack.Count>0){
                var top=stack.Peek();
                object current=null;
                bool more=false,failed=false;
                try{
                    more=top.MoveNext();
                    if(more)current=top.Current;
                }catch(Exception e){
                    failed=true;
                    Debug.LogError("AMHERST failed shot tour: "+e.GetType().Name+": "+e.Message);
                    Debug.LogException(e);
                }
                if(failed){
                    ReleaseCamera();
                    Application.Quit(3);
                    // Never return to the caller, which would quit with a success code.
                    while(true)yield return null;
                }
                if(!more){stack.Pop();continue;}
                if(current is IEnumerator child){stack.Push(child);continue;}
                yield return current;
            }
        }
        IEnumerator ShotRows(){
            if(Valley.Has("-tunnelProbe")){yield return TunnelSurvey();yield break;}
            string list=Environment.GetEnvironmentVariable("AMHERST_SHOTS");
            Require(!string.IsNullOrEmpty(list)&&File.Exists(list),"shot list AMHERST_SHOTS not found: "+list);
            var rows=ReadShots(list);
            Require(rows.Count>0,"shot list has no rows: "+list);
            Directory.CreateDirectory(TestFolder);
            if(rows.Exists(r=>r.mode=="crossing"||r.mode=="coast")){
                Require(rows.TrueForAll(r=>r.mode=="crossing"||r.mode=="coast"),"keep terrain probes separate from pictures");
                yield return TerrainSurvey(rows);
                yield break;
            }
            bool hud=Valley.Has("-shotHud");
            if(!hud&&auditTarget==null){
                auditTarget=TestPicture(1920,1080);
                lens.targetTexture=auditTarget;
            }
            mute=true;
            string size=auditTarget!=null?auditTarget.width+"x"+auditTarget.height:Screen.width+"x"+Screen.height;
            Debug.Log(FormattableString.Invariant($"AMHERST shot tour {rows.Count} shots {size} quality={Valley.Quality:F2} offscreen={auditTarget!=null}"));
            yield return Settle(20);
            foreach(var row in rows){
                yield return TakeShot(row);
            }
            ReleaseCamera();
            Debug.Log("AMHERST shot tour passed");
        }
        List<ShotRow> ReadShots(string path){
            var rows=new List<ShotRow>();
            var plain=CultureInfo.InvariantCulture;
            int number=0;
            foreach(string raw in File.ReadAllLines(path)){
                number++;
                string line=raw.Trim();
                if(line.Length==0||line[0]=='#')continue;
                var f=line.Split(',');
                for(int i=0;i<f.Length;i++)f[i]=f[i].Trim();
                if(f[0].Equals("name",StringComparison.OrdinalIgnoreCase))continue;
                Require(f.Length>=11,"shot list line "+number+" needs 11 fields");
                float Number(int i){
                    Require(float.TryParse(f[i],NumberStyles.Float,plain,out float v),"shot list line "+number+" field "+(i+1)+" is not a number: "+f[i]);
                    return v;
                }
                string sky=f[8].ToLowerInvariant();
                int weatherIndex=sky=="clear"||sky=="fair"?0:sky=="cloud"||sky=="overcast"?1:sky=="rain"?2:sky=="mist"||sky=="fog"?3:-1;
                if(weatherIndex<0)weatherIndex=Mathf.Clamp(Mathf.RoundToInt(Number(8)),0,3);
                string mode=f[9].ToLowerInvariant();
                Require(mode=="drive"||mode.StartsWith("drive:")||mode=="seat"||mode=="walk"||mode.StartsWith("walk:")||mode=="free"||mode=="run"||mode=="boundary"||mode=="crossing"||mode=="coast","shot list line "+number+" mode must be drive, seat, walk, free, run, boundary, crossing or coast");
                string name=f[0];
                foreach(char c in Path.GetInvalidFileNameChars())name=name.Replace(c,'-');
                Require(name.Length>0,"shot list line "+number+" has no name");
                rows.Add(new ShotRow{name=name,mode=mode,eye=new Vector2(Number(1),Number(2)),aim=new Vector2(Number(3),Number(4)),
                    height=Mathf.Clamp(Number(5),.15f,400),fov=Mathf.Clamp(Number(6),8,120),hour=Mathf.Repeat(Number(7),24),
                    weather=weatherIndex,settle=Mathf.Clamp(Number(10),0,120)});
            }
            return rows;
        }
        // Mode "run": the camera rides the streets from eye to aim at 28 m/s and 40 pictures a second, whatever a picture
        // takes. At ten places of the second half it saves what a driver sees on the move, then the same places standing still.
        // The long way there matters: the store of bounced light fills up on a drive.
        IEnumerator RunShots(ShotRow row){
            var way=RouteBetween(row.eye,row.aim);if(way==null||way.Count<2)way=new List<Vector2>{row.eye,row.aim};
            var path=new List<Vector2>();float carry=0;
            for(int i=1;i<way.Count;i++){
                float len=Vector2.Distance(way[i-1],way[i]);
                for(;carry<len;carry+=.7f)path.Add(Vector2.Lerp(way[i-1],way[i],carry/len));
                carry-=len;
            }
            int last=path.Count-45;
            void Stand(int i){
                Vector2 at=path[i],to=path[i+43];float ground=data.Height(at);
                if(i%28==0)Place(path[Mathf.Max(0,i-20)],Heading(to-at));
                HoldCamera(new Vector3(at.x,ground+row.height,-at.y),new Vector3(to.x,data.Height(to)+row.height*.6f,-to.y),row.fov);
            }
            IEnumerator Save(string name){
                yield return new WaitForEndOfFrame();
                var image=CaptureView();File.WriteAllBytes(Path.Combine(TestFolder,row.name+"-"+name+".png"),image.EncodeToPNG());Destroy(image);
            }
            Time.captureDeltaTime=1f/40;
            Stand(0);for(int i=0;i<120;i++)yield return null;
            var places=new int[10];for(int i=0;i<10;i++)places[i]=last/2+(last-last/2)*(i+1)/10-1;
            for(int i=1;i<last;i++){Stand(i);int k=Array.IndexOf(places,i);if(k>=0)yield return Save(k+"-moving");else yield return null;}
            for(int k=0;k<10;k++){Stand(places[k]/28*28);Stand(places[k]);for(int n=0;n<200;n++)yield return null;yield return Save(k+"-still");}
            Time.captureDeltaTime=0;
            Debug.Log($"AMHERST shot {row.name} saved after {last*.7f:F0} m");
        }
        float valleyTestCrossing;
        // The walking motor can stop at a map mask before the automatic
        // return. Exercise the same order as movement followed by LateUpdate.
        void CheckValleyWalk(ShotRow row,Vector2 look){
            bool scripted=move10Scripted;
            var car=parked;
            try{
                walking=move10Scripted=true;
                parked=row.eye+new Vector2(400,400);
                Solid8Ensure(row.eye,65);
                Move10Put(row.eye,Heading(look));
                int resets=m10Resets;
                valleyTestCrossing=float.PositiveInfinity;
                m10InDir=look;
                for(int i=0;i<60*40;i++){
                    Move10Walk(1f/60,1,0);Layer();
                    if(ValleyExit(player))break;
                }
                float margin=ValleyMargin(player);
                Debug.Log(FormattableString.Invariant($"AMHERST walk boundary {row.name} crossing={valleyTestCrossing:F2} returned={margin:F2} resets={m10Resets-resets}"));
                Require(valleyTestCrossing<=6&&margin>=25&&resets==m10Resets&&
                    Vector2.Dot(Direction(heading),look)<-.8f&&!town.Blocked(player,.3f),row.name+" failed to return on foot");
            }finally{
                m10InDir=default;move10Scripted=scripted;walking=false;parked=car;
                Place(row.eye,Heading(look));
            }
        }
        IEnumerator CheckValleyDrive(ShotRow row,Vector2 look){
            float approach=ValleyMargin(player);
            Require(approach>25&&approach<60&&!walking&&floor==null&&valleyEntry,row.name+" needs a clear approach inside the survey");
            // Use the normal suspension, collision mesh and after-physics callback.
            valleyTestCrossing=float.PositiveInfinity;
            int impacts=crash8Impacts,rules=crash8RuleHits;
            speed=13;
            Engage();
            float start=Time.time;
            var step=new WaitForFixedUpdate();
            string contact="unknown";
            while(motoring&&Time.time-start<6){
                yield return step;
                if(crash8Other!=null)contact=crash8Other.name;
                if(crash8Impacts!=impacts){
                    Debug.Log($"AMHERST boundary hit {row.name} {contact} at {crash8Point} dv={crash8LastDv:F2}");
                    break;
                }
            }
            float margin=ValleyMargin(player);
            Debug.Log(FormattableString.Invariant($"AMHERST boundary {row.name} crossing={valleyTestCrossing:F2} returned={margin:F2} rules={crash8RuleHits-rules} position={player.x:F2},{player.y:F2}"));
            Require(valleyTestCrossing<=6&&crash8Impacts==impacts&&crash8RuleHits==rules&&margin>=25&&!motoring&&speed==0&&player==parked&&
                Vector2.Dot(Direction(heading),look)<-.8f&&!town.Blocked(player,1.1f),row.name+" failed to return safely");
        }

        IEnumerator TakeShot(ShotRow row){
            ReleaseCamera();
            page=0;cleanFrame=false;inspecting=false;
            Vector2 look=row.aim-row.eye;
            if(look.sqrMagnitude<.0001f)look=Direction(0);
            look.Normalize();
            float bearing=Heading(look);
            Valley.RequestHour(row.hour,true);
            Valley.RequestWeather(row.weather,true);
            // Bring the place in first: the lane and sidewalk queries need the cell to be resident.
            Place(row.eye,bearing);
            yield return Settle(6);
            cockpit=false;
            if(row.mode=="boundary"){
                // Keep the physical road, trees and obstacles. Isolate this
                // repeatable terrain check from randomly arriving traffic.
                bool previous=trafficNone;
                try{
                    trafficNone=true;
                    ResetTraffic();SolidClear();
                    CheckValleyWalk(row,look);
                    yield return Settle(6);
                    yield return CheckValleyDrive(row,look);
                }finally{
                    trafficNone=previous;
                    ResetTraffic();
                }
            }else if(row.mode=="drive"||row.mode=="seat"||row.mode.StartsWith("drive:")){
                // The chase camera sits about 6.3 m behind the car.
                Vector2 ahead=row.eye+look*6.5f;
                if(LaneNear(ahead,look,out var lane,out float along))Place(lane,along);
                else Place(data.Snap(ahead),bearing);
                SetView33(row.mode.StartsWith("drive:")?int.Parse(row.mode.Substring(6)):0);
                if(row.mode=="seat"){hood=false;cockpit=true;seatFresh=true;CutCamera();}
            }else if(row.mode=="walk"||row.mode.StartsWith("walk:")){
                Vector2 stand=row.eye+look*3.1f;
                if(town.Blocked(stand,.3f))stand=row.eye;
                Place(stand,bearing);
                ParkAside(row.eye-look*14,look);
                walking=true;cruise=hood=onFootView=false;speed=gaze=pitch=0;bodyAngle=heading;
                SetView33(row.mode.StartsWith("walk:")?int.Parse(row.mode.Substring(5)):0);
                Pose(1);
            }else{
                // Keep the player's car behind the camera so it is not in the picture.
                Vector2 behind=row.eye-look*14;
                if(LaneNear(behind,look,out var lane,out float along))Place(lane,along);
                else Place(row.name.StartsWith("lookout",StringComparison.Ordinal)?behind:row.eye,bearing);
                HoldCamera(data.World(row.eye,row.height),data.World(row.aim,row.height*.35f),row.fov);
            }
            yield return Settle(24);
            if(row.mode=="run"){yield return RunShots(row);yield break;}
            shotFrame.Clear();shotMain.Clear();shotGpu.Clear();
            float began=Valley.Time;
            int frames=0;
            while((Valley.Time-began<row.settle||frames<12)&&frames<7200){
                yield return null;
                frames++;
                if(page!=0)page=0;
                shotFrame.Add(Time.unscaledDeltaTime*1000);
                FrameTimingManager.CaptureFrameTimings();
                if(FrameTimingManager.GetLatestTimings(1,shotTiming)>0){
                    shotMain.Add((float)shotTiming[0].cpuMainThreadFrameTime);
                    shotGpu.Add((float)shotTiming[0].gpuFrameTime);
                }
            }
            if(town.Queued>0)yield return Settle(2);
            if(row.mode=="walk")Debug.Log("AMHERST shot "+row.name+" camera "+SlideReport());
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            bool sweep=row.mode=="walk"&&Valley.Has("-camSweep");
            try{
                if(image.width!=1920||image.height!=1080)
                    Debug.LogWarning($"AMHERST shot {row.name} is {image.width}x{image.height}, expected 1920x1080");
                File.WriteAllBytes(Path.Combine(TestFolder,row.name+".png"),image.EncodeToPNG());
            }finally{Destroy(image);}
            Debug.Log("AMHERST shot "+row.name+" saved");
            if(sweep)SweepCamera(row.name);
            if(row.mode=="walk"&&row.name.StartsWith("steps",StringComparison.Ordinal))StepWalk(row.name);
            Spread(shotFrame,out float mean,out float high);
            Spread(shotMain,out float mainMean,out float mainHigh);
            Spread(shotGpu,out float gpuMean,out float gpuHigh);
            Debug.Log(FormattableString.Invariant($"AMHERST shot {row.name} timing frames {frames} mean {mean:F2} ms p95 {high:F2} ms cpu mean {mainMean:F2} p95 {mainHigh:F2} gpu mean {gpuMean:F2} p95 {gpuHigh:F2} mode {row.mode} hour {Valley.Hour:F2} night {Valley.Night:F2} weather {Valley.Weather} cars {Valley.CarCount} walkers {Valley.WalkerCount} quality {Valley.Quality:F2}"));
        }
        // Synchronous walking camera test (-camSweep): a full turn on the spot, then three metres on and back,
        // at 60 steps a second. Reports the largest jumps of the lens and how close it came to the head.
        void SweepCamera(string name){
            var start=player;float face=heading;
            int frames=0,jumps=0,over=0,inWall=0,close=0,hidden=0,flips=0;float worst=0,turned=0,nearest=99;bool was=false;
            Vector3 last=Vector3.zero;Quaternion rot=Quaternion.identity;
            var watch=new System.Diagnostics.Stopwatch();
            void Step(){
                watch.Start();Pose(1f/60);watch.Stop();
                var eye=lens.transform.position;
                if(LensInWall())inWall++;
                bool seen=walker.gameObject.activeSelf;
                if(seen){float gap=Vector3.Distance(eye,walker.position+Vector3.up*(1.62f*PlayerSize));nearest=Mathf.Min(nearest,gap);if(gap<1.08f)close++;}
                else hidden++;
                if(frames>0){
                    float move=Vector3.Distance(eye,last);
                    worst=Mathf.Max(worst,move);if(move>.25f)over++;if(move>.2f){jumps++;if(jumps<=12)Debug.Log(System.FormattableString.Invariant($"AMHERST jump {name} frame {frames} move {move:F2} {SlideReport()} lens {eye.x:F2},{-eye.z:F2} head {heading:F2}"));}
                    turned=Mathf.Max(turned,Quaternion.Angle(rot,lens.transform.rotation));
                    if(seen!=was)flips++;
                }
                last=eye;rot=lens.transform.rotation;was=seen;frames++;
            }
            for(int i=0;i<360;i++){heading=face+i*Mathf.PI/180;bodyAngle=heading;Step();}
            for(int leg=0;leg<2;leg++){
                heading=face+leg*Mathf.PI;bodyAngle=heading;
                for(int i=0;i<130;i++){
                    var next=player+Direction(heading)*(1.4f/60);
                    if(!town.Blocked(next,.24f))player=next;
                    Step();
                }
            }
            Debug.Log(System.FormattableString.Invariant(
                $"AMHERST sweep {name} frames {frames} worstStep {worst:F3} m stepsOver20cm {jumps} stepsOver25cm {over} framesInWall {inWall} worstTurn {turned:F1} deg nearestVisibleHead {nearest:F2} framesCloserThan1.08 {close} hiddenFrames {hidden} visibilityChanges {flips} poseMs {watch.Elapsed.TotalMilliseconds/frames:F3}"));
            player=start;heading=face;bodyAngle=face;Pose(1);
        }
        // Walk up to a porch and back with the ordinary movement, logging where the feet are.
        void StepWalk(string name){
            var start=player;float face=heading;
            for(int leg=0;leg<2;leg++){
                heading=face+leg*Mathf.PI;bodyAngle=heading;
                float gone=0,logged=-1;int still=0;
                for(int i=0;i<400&&gone<4.4f&&still<30;i++){
                    var before=player;
                    Walk(1f/60,1,0);Pose(1f/60);
                    float step=(player-before).magnitude;gone+=step;still=step<.001f?still+1:0;
                    if(gone<logged+.2f&&still<29)continue;
                    logged=gone;
                    float ground=data.Height(player),floorAt=town.FabricFloor(player,ground)-ground;
                    float feet=walker.position.y-ground;
                    Debug.Log(FormattableString.Invariant($"AMHERST steps {name} {(leg==0?"up":"down")} {gone:F2} m at {player.x:F2},{player.y:F2} floor {floorAt:F2} feet {feet:F2} lensAbove {lens.transform.position.y-ground:F2} stuck {(still>=29?1:0)}"));
                }
            }
            player=start;heading=face;bodyAngle=face;Pose(1);
        }
        // Leave the car on the nearest lane to a point, out of the walker's picture.
        void ParkAside(Vector2 near,Vector2 look){
            parkFloor=null;
            if(LaneNear(near,look,out var lane,out float along)){parked=lane;parkedHeading=along;}
            else {parked=data.stops[1].position;parkedHeading=data.stops[1].heading;}
        }
        // Mean and 95th percentile. Sorts the list in place.
        static void Spread(List<float> values,out float mean,out float high){
            mean=high=0;
            if(values.Count==0)return;
            double sum=0;
            foreach(float v in values)sum+=v;
            mean=(float)(sum/values.Count);
            values.Sort();
            high=values[Mathf.Min(values.Count-1,Mathf.CeilToInt(values.Count*.95f)-1<0?0:Mathf.CeilToInt(values.Count*.95f)-1)];
        }
    }
}
#endif
