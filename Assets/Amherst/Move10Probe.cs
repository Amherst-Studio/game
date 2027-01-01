#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;
using Debug=UnityEngine.Debug;

namespace Amherst
{
    // -moveProbe (with -amherstTest -detail): speeds, stopping, jumps, falls,
    // vaults and climbs on what is really in the streamed town, refusals, 200
    // random moves and the step cost, with PASS or FAIL lines.
    //   -moveStrips      only the film strips, side on and from behind
    public sealed partial class Homecoming
    {
        struct Move10Spot { internal long shapeKey; internal Vector2 start,dir,centre; internal M10 kind; internal Solid8Source source; internal float rise,depth; internal int area; }
        static readonly Vector2[] move10Areas={new Vector2(662,-1030),new Vector2(-389.5f,1575),new Vector2(-1021,113),new Vector2(-315,1608),new Vector2(300,500)};
        static readonly string[] move10AreaNames={"cherry lane","downtown","campus","town hall","school"};
        int move10Fails;
        // -moveSpeeds, -moveJumps, ... run only those parts; none of them runs the lot.
        static readonly string[] move10Parts={"keys","speeds","jumps","climbs","refusals","random","boulders","rag"};
        static bool Move10Flag(string part)=>Valley.Has("-move"+char.ToUpperInvariant(part[0])+part.Substring(1));
        static bool Move10Part(string part){
            if(Move10Flag(part))return true;
            foreach(var other in move10Parts)if(Move10Flag(other))return false;
            return true;
        }
        void Move10Line(bool pass,string what){if(!pass)move10Fails++;Debug.Log($"AMHERST move10 {(pass?"PASS":"FAIL")} {what}");}
        static string Move10F(FormattableString s)=>FormattableString.Invariant(s);

        IEnumerator Move10Frames(int n){for(int i=0;i<n;i++)yield return null;}
        IEnumerator Move10Visit(Vector2 at){
            Place(at,0);walking=true;parked=at+new Vector2(400,400);
            move10Scripted=true;m10InDir=default;m10InRun=m10InJog=m10InJump=m10InDrop=false;
            Pose(1);yield return Settle(25);
            Solid8Ensure(at,62);
        }
        void Move10Put(Vector2 p,float bearing){
            player=p;heading=bodyAngle=yaw=bearing;gaze=pitch=0;
            // Teleporting without resetting the boom leaves FinishEye278 chasing from the prior spot at 30 m/s.
            footDistance=3.12f;ResetSlide();
            floor=data.spans.Enter(p,Direction(bearing));
            // Each independent lane starts with the same rested participant.
            Move10Begin(respawn:true);
            m10InDir=default;m10InRun=m10InJog=m10InJump=m10InDrop=false;
        }
        // A straight run with nothing in it.
        float Move10Run(Vector2 p,Vector2 dir,float most){
            float y=Move10Base(p);
            for(float d=0;d<most;d+=.2f){
                var q=p+dir*d;
                if((d%3)<.2f)Move10Gather(q,6);
                float h=Move10Base(q);
                if(Mathf.Abs(h-y)>.09f||town.Blocked(q,.3f))return d;
                for(int i=0;i<m10Count;i++)if(m10Near[i].Distance(q,out _)<m10Near[i].walk+.05f&&m10Near[i].y1>h+.05f)return d;
                y=h;
            }
            return most;
        }
        IEnumerator Move10Probe(){
            mute=true;
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            Directory.CreateDirectory(TestFolder);
            float old=Time.captureDeltaTime;Time.captureFramerate=30;
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            page=0;Navigate(-1);
            if(Valley.Has("-play308Probe")||Valley.Has("-playGifs308"))ChooseTraveler(0);
            yield return Move10Visit(move10Areas[0]);
            FolkClear();folkCheck=1e9f;anchorClock=1e9f;folkTarget=0;
            Debug.Log($"AMHERST move10 probe start on={Move10On} folk9={folk9On} clips={folk9Library.players[0].clips.ContainsKey("own_walk")}");
            // The longest clear line for the speed and jump tests.
            Vector2 lane=default,way=default;float best=0;
            foreach(int a in new[]{0,2,4,1}){
                if(best>=44)break;
                yield return Move10Visit(move10Areas[a]);
                for(int i=0;i<400&&best<44;i++){
                    var p=move10Areas[a]+new Vector2((Valley.Hash01(i,a)-.5f)*90,(Valley.Hash01(i,a+7)-.5f)*90);
                    var dir=Direction(Valley.Hash01(i,a+13)*Mathf.PI*2);
                    if(town.Blocked(p,.3f))continue;
                    float run=Move10Run(p,dir,44);
                    if(run>best){best=run;lane=p;way=dir;}
                }
            }
            yield return Move10Visit(lane);
            Debug.Log(Move10F($"AMHERST move10 clear line {best:F0} m at ({lane.x:F1},{lane.y:F1}) heading {Heading(way):F2}"));
            if(Valley.Has("-play308Probe")||Valley.Has("-playGifs308")){
                yield return Play308Probe(lane,way);
                Time.captureDeltaTime=old;yield break;
            }
            if(Valley.Has("-movePose")){
                yield return Move10PoseFilms(lane,way);
                Debug.Log($"AMHERST move10 probe done, fails {move10Fails}");
                Time.captureDeltaTime=old;yield break;
            }
            if(Valley.Has("-walk23Film")){yield return Walk23Film(lane,way);Time.captureDeltaTime=old;yield break;}
            if(Valley.Has("-walk12Strips")){yield return Walk12Strips(lane,way);Time.captureDeltaTime=old;yield break;}
            if(Valley.Has("-moveStrips")){yield return Move10Strips(lane,way);Time.captureDeltaTime=old;yield break;}
            if(Move10Part("refusals")||Move10Part("boulders"))Move10Exits425(lane+way*3);
            if(Move10Part("keys"))yield return Move10Keys(lane,way);
            if(Move10Part("speeds"))yield return Move10Speeds(lane,way);
            if(Move10Part("jumps"))yield return Move10Jumps(lane,way);
            if(Move10Part("climbs"))yield return Move10Climbs();
            if(Move10Part("climbs"))yield return Move10Rails();
            if(Move10Part("refusals"))yield return Move10Refusals();
            if(Move10Part("random"))yield return Move10Random();
            if(Move10Part("boulders"))yield return Move10Boulders425();
            if(Move10Part("rag"))yield return Move10Rags(lane,way);
            Move10Line(m10CostSum/Math.Max(1,m10CostCount)<=.3&&m10CostWorst<=2,
                Move10F($"step cost average {m10CostSum/Math.Max(1,m10CostCount):F3} ms worst {m10CostWorst:F2} ms over {m10CostCount} steps (limit .3 / 2)"));
            Debug.Log($"AMHERST move10 probe done, fails {move10Fails}, jumps {m10Jumps} vaults {m10Vaults} mantles {m10Mantles} refusals {m10Refusals} back-to-safe {m10Resets}");
            Time.captureDeltaTime=old;
        }
        // The same keys a player presses, through Update and Walk rather than the probe's stand-ins.
        IEnumerator Move10Keys(Vector2 lane,Vector2 way){
            Move10Put(lane,Heading(way));yield return Move10Frames(10);
            Move277Keys=true;move10Scripted=false;castHeld.Clear();castTaps.Clear();
            var from=player;
            castHeld.Add(Actions.Legacy(Cmd.Forward));yield return Move10Frames(45);
            float walk=m10Speed;
            castHeld.Add(Actions.Legacy(Cmd.Run));yield return Move10Frames(105);
            float sprint=m10Speed;
            castTaps.Add(Actions.Legacy(Cmd.JumpBrake));yield return null;castTaps.Clear();
            yield return Move10Frames(6);
            bool jumped=m10State==M10.Air;
            castHeld.Clear();yield return Move10Frames(90);
            Move10Line(Mathf.Abs(walk-M10WalkSpeed)<.1f&&Mathf.Abs(sprint-M10SprintSpeed)<.3f&&jumped&&m10State==M10.Ground&&m10Speed<.05f,
                Move10F($"real keys: W {walk:F2} m/s, W+Shift {sprint:F2} m/s, Space jumped {jumped}, released {m10Speed:F2} m/s, went {(player-from).magnitude:F1} m"));
            var down=Actions.Legacy(Cmd.Dive);
            castTaps.Add(down);yield return null;castTaps.Clear();
            yield return Move10Frames(15);
            float low=Move277Lower;
            castTaps.Add(down);yield return null;castTaps.Clear();
            yield return Move10Frames(18);
            Move10Line(down!=Key.None&&low>.96f&&Move277Lower<.01f,
                Move10F($"play308 crouch command {down} depth={low:F2} released={Move277Lower:F2}"));
            move10Scripted=true;Move277Keys=false;
        }
        IEnumerator Move10Speeds(Vector2 lane,Vector2 way){
            float bearing=Heading(way);
            float[] wantSpeed={M10WalkSpeed,M10SprintSpeed*Skills16.SprintBoost,M10JogSpeed};
            for(int pass=0;pass<wantSpeed.Length;pass++){
                Move10Put(lane,bearing);yield return Move10Frames(10);
                m10InDir=way;m10InRun=pass==1;m10InJog=pass==2;
                float reached=-1,top=0;var from=player;
                int frames=pass==0?90:125;
                for(int i=0;i<frames;i++){
                    yield return null;
                    if(reached<0&&m10Speed>=wantSpeed[pass]*.9f)reached=(i+1)/30f;
                    if(i>=frames-15)top+=m10Speed/15;
                }
                m10InDir=default;m10InRun=m10InJog=false;
                var at=player;float stop=0;
                for(int i=0;i<60;i++){yield return null;if(m10Speed<.05f){stop=(i+1)/30f;break;}}
                float distance=(player-at).magnitude;
                string name=pass==0?"walk":pass==1?"sprint":"jog";
                Move10Line(Mathf.Abs(top-wantSpeed[pass])<wantSpeed[pass]*.05f,Move10F($"{name} speed {top:F2} m/s, 90% after {reached:F2} s"));
                Move10Line(distance>0&&stop>0&&stop<=.55f,Move10F($"{name} stopping distance {distance:F2} m in {stop:F2} s"));
            }
        }
        // Press jump and follow it to the ground.
        IEnumerator Move10Hop(float[] result){
            var from=player;float y=m10Y,peak=m10Y;int air=0;
            m10InJump=true;
            for(int i=0;i<90;i++){
                yield return null;
                peak=Mathf.Max(peak,m10Y);
                if(m10State==M10.Air)air++;
                else if(air>0||i>12)break;
            }
            result[0]=peak-y;result[1]=(player-from).magnitude;result[2]=air/30f;
        }
        IEnumerator Move10Jumps(Vector2 lane,Vector2 way){
            var r=new float[3];float bearing=Heading(way);
            Move10Put(lane,bearing);yield return Move10Frames(10);
            yield return Move10Hop(r);
            Move10Line(Mathf.Abs(r[0]-.6f)<.08f,Move10F($"standing jump height {r[0]:F2} m, air {r[2]:F2} s, drift {r[1]:F2} m"));
            foreach(bool run in new[]{false,true}){
                Move10Put(lane,bearing);yield return Move10Frames(5);
                m10InDir=way;m10InRun=run;
                yield return Move10Frames(run?75:45);
                yield return Move10Hop(r);
                m10InDir=default;m10InRun=false;
                Move10Line(run?r[1]>3.2f&&r[0]>.68f:r[1]>.8f,Move10F($"{(run?"sprint":"walking")} jump length {r[1]:F2} m height {r[0]:F2} m air {r[2]:F2} s"));
                yield return Move10Frames(20);
            }
            // Buffer and ledge grace: pressed 0.1 s before landing, and just after leaving the ground.
            Move10Put(lane,bearing);yield return Move10Frames(5);
            int jumps=m10Jumps;
            m10InJump=true;yield return null;
            for(int i=0;i<30&&!(m10Vy<0&&m10Y-Move10Base(player)<.12f);i++)yield return null;
            m10InJump=true;
            yield return Move10Frames(30);
            Move10Line(m10Jumps==jumps+2,$"jump pressed just before landing was kept: {m10Jumps-jumps} jumps from two presses");
            Move10Put(lane,bearing);yield return Move10Frames(5);
            jumps=m10Jumps;
            m10State=M10.Air;m10Time=0;m10Vy=0;m10Peak=m10Y;m10Coyote=.1f;m10Y+=.3f;
            yield return null;m10InJump=true;yield return Move10Frames(40);
            Move10Line(m10Jumps==jumps+1,"jump just after the edge still counted");
            // Falls from set heights.
            float[] heights={.7f,2,4.6f,4.6f,6.5f};bool[] moving={false,false,true,false,false};
            M10[] expect={M10.Land,M10.Land,M10.Roll,walk12Lands?M10.Land:M10.Stagger,M10.Stagger};   // still, under 5 m: a crouch
            for(int k=0;k<heights.Length;k++){
                Move10Put(lane,bearing);yield return Move10Frames(10);
                m10State=M10.Air;m10Time=0;m10Vy=0;m10Y+=heights[k];m10Peak=m10Y;m10Vel=moving[k]?way*3.6f:default;
                m10InDir=moving[k]?way:default;
                m10LastLandKind=M10.Ground;
                int i=0;for(;i<150&&m10LastLandKind==M10.Ground;i++)yield return null;
                var kind=m10LastLandKind;m10InDir=default;
                yield return Move10Frames(80);
                Move10Line(kind==expect[k]&&m10State==M10.Ground&&Mathf.Abs(m10Y-Move10Base(player))<.05f,
                    Move10F($"fall {heights[k]:F1} m {(moving[k]?"moving":"still")}: {kind}, then {m10State}, ragdolls {m10Ragdolls}"));
            }
            // Landings on real ground all over town.
            int good=0,tried=0;
            for(int a=0;a<move10Areas.Length;a++){
                yield return Move10Visit(move10Areas[a]);
                for(int i=0,done=0;i<60&&done<3;i++){
                    var p=move10Areas[a]+new Vector2((Valley.Hash01(i,a+31)-.5f)*60,(Valley.Hash01(i,a+37)-.5f)*60);
                    if(town.Blocked(p,.4f)||Move10House(p,.5f))continue;
                    float bear=Valley.Hash01(i,a+41)*6.28f;
                    Move10Put(p,bear);yield return Move10Frames(6);
                    m10InDir=Direction(bear);m10InRun=done>0;yield return Move10Frames(20);
                    int resets=m10Resets;
                    yield return Move10Hop(r);
                    m10InDir=default;m10InRun=false;yield return Move10Frames(30);
                    done++;tried++;
                    float under=Move10Top(player,m10Y,m10Y+.1f,.05f);
                    if(m10State==M10.Ground&&Mathf.Abs(m10Y-under)<.06f&&!Move10House(player,0)&&m10Resets==resets)good++;
                    else Debug.Log(Move10F($"AMHERST move10 landing problem at ({player.x:F1},{player.y:F1}) state {m10State} y-under {m10Y-under:F2}"));
                }
            }
            Move10Line(good==tried&&tried>=10,$"landings on real spots {good} of {tried}");
        }
        // ---------------------------------------------------------------- climbing
        readonly List<Solid8Shape> move10Shapes=new List<Solid8Shape>(1024);
        void Move10Collect(Vector2 at,float radius){
            move10Shapes.Clear();
            int n=solid8.Query(at,radius,solid8Found);
            for(int i=0;i<n;i++)move10Shapes.Add(solid8Found[i]);
            for(int i=0;i<solid8ParkedCount;i++)if((solid8Parked[i].c-at).sqrMagnitude<radius*radius)move10Shapes.Add(solid8Parked[i]);
            move10Shapes.Sort((a,b)=>(a.c-at).sqrMagnitude.CompareTo((b.c-at).sqrMagnitude));
        }
        // A place to stand facing a shape, 0.55 m from its face.
        bool Move10Face(Solid8Shape s,int side,out Vector2 start,out Vector2 dir){
            Vector2 n;float half;
            if(s.circle){n=Direction(side*Mathf.PI/2+.3f);half=s.r;}
            else{
                var z=new Vector2(-s.axis.y,s.axis.x);
                n=side==0?z:side==1?-z:side==2?s.axis:-s.axis;half=side<2?s.hz:s.hx;
            }
            dir=-n;start=s.c+n*(half+.55f);
            if(town.Blocked(start,.26f)||Move10House(start,.3f))return false;
            Move10Gather(start,5);
            float y=Move10Base(start);
            if(y-data.Height(start)>1.2f)return false;
            return Move10Room(start,y)&&s.Distance(start,out _)>.3f;
        }
        // Would the probe climb here? (Starts the move and takes it back.)
        bool Move10Try(Vector2 start,Vector2 dir,out Move10Spot spot){
            spot=default;
            Move10Put(start,Heading(dir));
            Move10Gather(player,5);
            int v=m10Vaults,m=m10Mantles,refused=m10Refusals;
            bool ok=Move10Plan(dir,true);
            if(ok)spot=new Move10Spot{start=start,dir=dir,kind=m10State,rise=m10TopY-m10FromY,depth=m10Depth,centre=m10To};
            m10Vaults=v;m10Mantles=m;m10Refusals=refused;
            Move10Put(start,Heading(dir));
            return ok;
        }
        bool Move365StreetReady(Vector2Int key)=>kerbside==null||
            kerbside.cells.TryGetValue(key,out var yard)&&yard.done&&yard.floors&&Move321Ready(key);
        float move10GapWorst;
        readonly List<Move10Spot> move10Spots=new List<Move10Spot>(128);
        IEnumerator Move10FindSpots(){
            move10Spots.Clear();
            for(int a=0;a<move10Areas.Length;a++){
                yield return Move10Visit(move10Areas[a]);
                // Wait for post-floors props and collision so discovery skips transient porch props.
                var areaKey=Cell(move10Areas[a]);
                for(int w=0;w<360&&!Move365StreetReady(areaKey);w++)yield return null;
                Solid8Ensure(move10Areas[a],62);
                Move10Collect(move10Areas[a],55);
                var taken=new Dictionary<int,int>();
                foreach(var s in move10Shapes){
                    if(!Move10Climbable(s)||s.dead)continue;
                    if(s.source==Solid8Source.Prop&&!Move365StreetReady(Cell(s.c)))continue;
                    for(int side=0;side<4;side++){
                        if(!Move10Face(s,side,out var start,out var dir)||!Move10Try(start,dir,out var spot))continue;
                        spot.source=s.source;spot.area=a;spot.shapeKey=s.Key;
                        // A few of each sort in each place.
                        int sort=(int)s.source*100+(int)spot.kind*10+(spot.rise>1.15f?1:0);
                        taken.TryGetValue(sort,out int have);
                        bool near=false;
                        foreach(var other in move10Spots)if((other.start-start).sqrMagnitude<4){near=true;break;}
                        if(have>=3||near)continue;
                        taken[sort]=have+1;move10Spots.Add(spot);
                        break;
                    }
                }
                Debug.Log($"AMHERST move10 {move10AreaNames[a]}: {move10Shapes.Count} shapes, {move10Spots.Count} places to climb so far");
            }
        }
        const float move300LensLimit=travel278PerSecond+.05f;
        float move10CamMost,move10CamHere;int move10LensIn;bool move10Gone;
        IEnumerator Move10Do(Move10Spot spot,bool[] ok){
            // A trip across town retires the street. Stand there first, then wait for its props
            // and for the collision copy that holds them. A walking player never outruns either.
            int waited=0;
            if(spot.source==Solid8Source.Prop&&kerbside!=null){
                Move10Put(spot.start,Heading(spot.dir));
                var key=Cell(spot.start);
                var propKey=Cell(spot.centre);
                for(;waited<360;waited++){
                    if(Move365StreetReady(key)&&(propKey==key||Move365StreetReady(propKey)))break;
                    yield return null;
                }
            }
            // Yard props keep clear of what the next yards already hold, so another loading order can leave one out.
            for(;spot.source==Solid8Source.Prop&&waited<720;waited++){
                Move10Gather(player,2);
                bool stands=false;
                for(int i=0;i<m10Count&&!stands;i++)stands=!m10Near[i].dead&&m10Near[i].Key==spot.shapeKey;
                if(stands)break;
                yield return null;
            }
            if(spot.source==Solid8Source.Prop&&waited>=720){move10Gone=true;ok[0]=false;yield break;}
            Move10Put(spot.start,Heading(spot.dir));
            Pose(1);yield return Move10Frames(8);
            // Discovery plans immediately after placement. Reapply it after the scene settles.
            float drift=(player-spot.start).magnitude,settledY=m10Y;
            Move10Put(spot.start,Heading(spot.dir));
            float heightDrift=settledY-m10Y;
            // Discovery and the attempted vault straddle a trip across town.
            bool present=false;
            float rise=0;
            for(int i=0;i<m10Count;i++){
                var shape=m10Near[i];
                if(shape.dead||shape.source!=spot.source||shape.Key!=spot.shapeKey)continue;
                present=true;rise=shape.y1-m10Y;break;
            }
            var cellKey=Cell(spot.start);
            bool hasYard=false,yardDone=false,yardFloors=false;
            if(kerbside!=null&&kerbside.cells.TryGetValue(cellKey,out var yardAt)){
                hasYard=true;yardDone=yardAt.done;yardFloors=yardAt.floors;
            }
            bool ready321=solid8!=null&&Move321Ready(cellKey);
            m10PlanRan=false;m10PlanWhy="not called";m10PlanLine=0;
            m10PlanNear=-1;m10PlanPeak=m10Y;m10PlanDepth=-1;m10PlanTo=m10To;
            int v=m10Vaults+m10Mantles,resets=m10Resets,refusals=m10Refusals,jumps=m10Jumps;
            m10InDir=spot.dir;m10InJump=true;
            yield return null;
            m10InDir=default;
            var camera=lens.transform.position;move10CamHere=0;
            int peakFrame=-1;M10 peakState=m10State;
            string peakPath=cam365Path;
            bool peakReady=cam365WasReady,peakSteady=steady,peakEscape=move277BoomEscape,peakWallG=cam365WallGoal;
            bool peakWallS=cam365WallStart,peakFloorS=cam365FloorStart,peakSlid=slid,peakBoxed=boxedIn,peakEyes=onFootView;
            float peakDist=footDistance,peakTurn=slideTurn,peakLift=slideLift,peakGoalStep=cam365GoalStep;
            // The load precedes the vault. Count it only when the planner accepts the target.
            bool started=false;
            for(int i=0;i<150&&(m10State!=M10.Ground||i<10);i++){
                yield return null;
                started|=m10Vaults+m10Mantles>v;
                var now=lens.transform.position;
                if(Time.deltaTime>0){
                    float stepSpeed=(now-camera).magnitude/Time.deltaTime;
                    if(stepSpeed>move10CamHere){
                        move10CamHere=stepSpeed;peakFrame=i;peakState=m10State;
                        peakPath=cam365Path;peakReady=cam365WasReady;peakSteady=steady;peakEscape=move277BoomEscape;
                        peakWallG=cam365WallGoal;peakWallS=cam365WallStart;peakFloorS=cam365FloorStart;
                        peakSlid=slid;peakBoxed=boxedIn;peakEyes=onFootView;
                        peakDist=footDistance;peakTurn=slideTurn;peakLift=slideLift;peakGoalStep=cam365GoalStep;
                    }
                }
                move10CamMost=Mathf.Max(move10CamMost,move10CamHere);
                camera=now;
                if(LensInWall())move10LensIn++;
            }
            ok[0]=started&&m10State==M10.Ground&&m10Resets==resets&&!Move10House(player,0)
                &&(player-spot.centre).magnitude<.6f&&Move10Legal(player,m10Y);
            if(!ok[0]){
                string reason=m10Refusals>refusals||m10Jumps>jumps?m10Why:"none";
                Move10Gather(spot.start,2);
                for(int i=0;i<m10Count;i++)if((m10Near[i].c-spot.start).sqrMagnitude<9)
                    Debug.Log(Move10F($"AMHERST move10 climb nearby {m10Near[i].source} {m10Near[i].Key} at ({m10Near[i].c.x:F2},{m10Near[i].c.y:F2}) top {m10Near[i].y1-m10Y:F2} dead={m10Near[i].dead}"));
                Debug.Log(Move10F($"AMHERST move10 climb detail shape={spot.shapeKey} waited={waited} present={present} broken={solid8.broken.Contains(spot.shapeKey)} rise={rise:F2} started={started} jump={m10Jumps>jumps} refusal={reason} state={m10State} resets={m10Resets-resets} settleDrift={drift:F3} heightDrift={heightDrift:F3} landingError={(player-spot.centre).magnitude:F3} house={Move10House(player,0)} legal={Move10Legal(player,m10Y)}"));
            }
            if(!ok[0]||move10CamHere>move300LensLimit){
                Debug.Log(Move10F($"AMHERST move10 climb fail365 refuse=\"{m10PlanWhy}\"@Move10.cs:{m10PlanLine} ran={m10PlanRan} plan(near={m10PlanNear:F2} peak={m10PlanPeak:F2} depth={m10PlanDepth:F2} m10To=({m10PlanTo.x:F2},{m10PlanTo.y:F2})) cell({cellKey.x},{cellKey.y} yard={hasYard} done={yardDone} floors={yardFloors} fabric={town.FabricFloorsReady(cellKey)} ready321={ready321}) peakCam(frame={peakFrame} speed={move10CamHere:F2} state={peakState} path={peakPath} ready={peakReady} steady={peakSteady} escape={peakEscape} wallG={peakWallG} wallS={peakWallS} floorS={peakFloorS} slid={peakSlid} boxed={peakBoxed} dist={peakDist:F2} turn={peakTurn:F2} lift={peakLift:F2} goalStep={peakGoalStep:F2} eyes={peakEyes})"));
            }
        }
        IEnumerator Move10Climbs(){
            yield return Move10FindSpots();
            // Spread over sorts and places.
            var order=new List<Move10Spot>();
            for(int round=0;round<12&&order.Count<28;round++){
                var seen=new HashSet<int>();
                foreach(var s in move10Spots){
                    int sort=(int)s.source*100+(int)s.kind*10+(s.rise>1.15f?1:0);
                    if(order.Contains(s)||!seen.Add(sort)||order.Count>=28)continue;
                    order.Add(s);
                }
            }
            order.Sort((a,b)=>a.area.CompareTo(b.area));
            int good=0,gone=0,area=-1;var ok=new bool[1];var bySort=new SortedDictionary<string,int>();
            move10GapWorst=0;
            foreach(var s in order){
                if(s.area!=area){area=s.area;yield return Move10Visit(move10Areas[area]);}
                m10HandError=0;m10HandWorst=0;
                move10Gone=false;
                yield return Move10Do(s,ok);
                if(move10Gone){gone++;Debug.Log(Move10F($"AMHERST move10 climb left out: {s.kind} {s.source} rise {s.rise:F2} at ({s.start.x:F1},{s.start.y:F1}) no longer stands"));continue;}
                move10GapWorst=Mathf.Max(move10GapWorst,m10HandWorst);
                if(ok[0])good++;
                string key=s.source+" "+s.kind;
                bySort.TryGetValue(key,out int have);bySort[key]=have+1;
                Debug.Log(Move10F($"AMHERST move10 climb {(ok[0]?"ok":"FAILED")} {s.kind} {s.source} rise {s.rise:F2} depth {Mathf.Min(s.depth,9):F2} at ({s.start.x:F1},{s.start.y:F1}) ended ({player.x:F1},{player.y:F1}) hand gap {m10HandWorst*100:F0} cm peak lens speed {move10CamHere:F2} m/s"));
            }
            var say="";foreach(var p in bySort)say+=$"{p.Key} {p.Value}, ";
            Move10Line(order.Count-gone>=20&&good==order.Count-gone&&gone<4,$"vaults and climbs on real things {good} of {order.Count-gone}, {gone} no longer standing: {say}");
            Move10Line(move10CamMost<=move300LensLimit&&move10LensIn==0,Move10F($"peak lens speed during climbs {move10CamMost:F2} m/s; lens inside a wall {move10LensIn} frames"));
            Debug.Log(Move10F($"AMHERST move10 worst hand-to-edge gap while gripping {move10GapWorst*100:F0} cm"));
            // Running at something low goes over it.
            int autos=0,autoTried=0;area=-1;
            foreach(var s in order){
                if(s.kind!=M10.Vault||s.rise>1.1f||autoTried>=4)continue;
                if(s.area!=area){area=s.area;yield return Move10Visit(move10Areas[area]);}
                var back=s.start-s.dir*3.5f;
                Move10Gather(back,6);
                if(town.Blocked(back,.3f)||Move10Run(back,s.dir,3.4f)<3.2f)continue;
                Move10Put(back,Heading(s.dir));yield return Move10Frames(4);
                m10Why="no collision";autoTried++;int v=m10Vaults+m10Mantles;
                m10PlanRan=false;m10PlanWhy="not called";m10PlanLine=0;
                m10PlanNear=-1;m10PlanPeak=m10Y;m10PlanDepth=-1;m10PlanTo=m10To;
                Move365AutoClear();m10AutoTrack=true;
                m10InDir=s.dir;m10InRun=true;
                for(int i=0;i<60&&m10Vaults+m10Mantles==v;i++)yield return null;
                m10AutoTrack=false;
                if(m10Vaults+m10Mantles>v)autos++;
                else{
                    var cellKey=Cell(s.start);
                    bool hasYard=false,yardDone=false,yardFloors=false;
                    if(kerbside!=null&&kerbside.cells.TryGetValue(cellKey,out var yardAt)){
                        hasYard=true;yardDone=yardAt.done;yardFloors=yardAt.floors;
                    }
                    bool ready321=solid8!=null&&Move321Ready(cellKey);
                    var frames=new System.Text.StringBuilder(256);
                    int start365=(m10AutoHead-m10AutoCount+m10AutoRing.Length)%m10AutoRing.Length;
                    for(int k=0;k<m10AutoCount;k++){
                        var f365=m10AutoRing[(start365+k)%m10AutoRing.Length];
                        if(k>0)frames.Append(' ');
                        frames.Append(f365.cap?'1':'0').Append('/').Append(f365.hit?'1':'0').Append('/')
                            .Append(f365.vaultTime.ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
                    }
                    Debug.Log(Move10F($"AMHERST auto climb miss {s.source} at {s.start} reason={m10Why} speed={m10Speed:F2} remaining={Vector2.Dot(s.start-player,s.dir):F2}"));
                    Debug.Log(Move10F($"AMHERST auto climb fail365 refuse=\"{m10PlanWhy}\"@Move10.cs:{m10PlanLine} ran={m10PlanRan} plan(near={m10PlanNear:F2} peak={m10PlanPeak:F2} depth={m10PlanDepth:F2} m10To=({m10PlanTo.x:F2},{m10PlanTo.y:F2})) cell({cellKey.x},{cellKey.y} yard={hasYard} done={yardDone} floors={yardFloors} ready321={ready321}) last20(cap/hit/vt)=[{frames}]"));
                }
                m10InDir=default;m10InRun=false;
                yield return Move10Frames(60);
            }
            Move10Line(autos==autoTried,$"running into something low goes over it without Space: {autos} of {autoTried}");
            yield return Move10Edges(order);
        }
        // Walk off a high top: hang, climb back, then hang and drop. Real tops first;
        // where each of those has a step under its edge, a plain 2.1 m wall on open ground.
        IEnumerator Move10Edges(List<Move10Spot> order){
            var ok=new bool[1];var hung=new bool[1];
            Move10Spot high=default;bool found=false;int tried=0;
            foreach(var s in move10Spots){
                if(s.kind!=M10.Mantle||s.rise<1.6f||tried>=5)continue;
                yield return Move10Visit(move10Areas[s.area]);
                tried++;
                yield return Move10Hang(s,true,ok,hung);
                if(!hung[0])continue;
                high=s;found=true;
                Move10Line(ok[0],Move10F($"hang from a real {s.rise:F2} m edge ({s.source}) and climb back up"));
                break;
            }
            if(!found){
                Debug.Log($"AMHERST move10 none of {tried} real high tops has a clear 1.55 m drop behind it: using a test wall");
                yield return Move10Visit(move10Areas[0]);
                high=Move10Wall10();
                yield return Move10Hang(high,true,ok,hung);
                Move10Line(hung[0]&&ok[0],"hang from the 2.1 m test wall and climb back up");
            }
            yield return Move10Hang(high,false,ok,hung);
            Move10Line(hung[0]&&ok[0],found?"hang from the same edge and drop":"hang from the test wall and drop");
            m10HasBlock=false;
        }
        // A plain 2.1 m wall on open ground at Cherry Lane, known to the mover only.
        Move10Spot Move10Wall10(){
            Vector2 lane=default,way=default;
            for(int i=0;i<400&&way==default;i++){
                var p=move10Areas[0]+new Vector2((Valley.Hash01(i,71)-.5f)*60,(Valley.Hash01(i,73)-.5f)*60);
                var dir=Direction(Valley.Hash01(i,79)*6.28f);
                if(!town.Blocked(p,.3f)&&Move10Run(p,dir,6)>=6){lane=p;way=dir;}
            }
            var block=new Solid8Shape{source=Solid8Source.Mesh,c=lane+way*3,axis=new Vector2(-way.y,way.x),hx=1.2f,hz=.9f,walk=.24f};
            block.y0=data.Height(block.c)-.2f;block.y1=data.Height(block.c)+2.1f;
            m10Block=block;m10HasBlock=true;
            var high=new Move10Spot{start=lane+way*1.55f,dir=way,kind=M10.Mantle,rise=2.1f,source=Solid8Source.Mesh,centre=lane+way*2.55f};
            if(!Move10Try(high.start,way,out var spot))Move10Line(false,"climb the 2.1 m test wall: refused, "+m10Why);
            else high.centre=spot.centre;
            return high;
        }
        // A grey box where the test wall stands, so the film shows what is being held.
        Material Move277MarkerPaint;
        GameObject Move277Marker(){
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
            if(!Move277MarkerPaint){
                Move277MarkerPaint=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                Move277MarkerPaint.SetColor("_BaseColor",new Color(.45f,.45f,.47f));
            }
            cube.GetComponent<Renderer>().sharedMaterial=Move277MarkerPaint;
            return cube;
        }
        GameObject Move10ShowWall(){
            var cube=Move277Marker();
            var at=m10Block.c;
            cube.transform.SetPositionAndRotation(new Vector3(at.x,(m10Block.y0+m10Block.y1)/2,-at.y),
                Quaternion.LookRotation(new Vector3(m10Block.axis.y,0,m10Block.axis.x)));
            cube.transform.localScale=new Vector3(m10Block.hx*2,m10Block.y1-m10Block.y0,m10Block.hz*2);
            return cube;
        }
        IEnumerator Move10Hang(Move10Spot high,bool up,bool[] ok,bool[] hung){
            ok[0]=hung[0]=false;
            yield return Move10Do(high,ok);
            if(!ok[0])yield break;
            ok[0]=false;
            float top=m10Y;
            m10InDir=-high.dir;
            for(int i=0;i<60&&m10State!=M10.Lower&&m10State!=M10.Air;i++)yield return null;
            m10InDir=default;
            for(int i=0;i<40&&m10State==M10.Lower;i++)yield return null;
            yield return Move10Frames(20);
            hung[0]=m10State==M10.Hang;
            if(!hung[0])yield break;
            if(up)m10InJump=true;else m10InDrop=true;
            yield return Move10Frames(90);
            float expect=up?top:Move10Base(player);
            ok[0]=m10State==M10.Ground&&Mathf.Abs(m10Y-expect)<.25f&&!Move10House(player,0);
        }
        Solid8Shape wedge425; // The second wall of a narrow gap.
        void Move10Exits425(Vector2 start){
            var along=Direction(Mathf.PI/8);
            var side=new Vector2(-along.y,along.x);
            float ground=Move10Base(start);
            Solid8Shape Wall(float forward,float across,float length,float width,bool rail=false)=>
                new Solid8Shape{source=rail?Solid8Source.Rail:Solid8Source.Building,
                    c=start+along*forward+side*across,axis=along,hx=length/2,hz=width/2,
                    walk=M10Radius,y0=ground-.3f,y1=ground+(rail?.9f:3)};
            int resets=m10Resets;
            // Both faces lie between the eight compass rays.
            m10Block=Wall(0,.325f,1.4f,.1f);m10HasBlock=true;
            wedge425=Wall(0,-.325f,1.4f,.1f);
            try{
                Move10Put(start,Heading(along));
                // Hold the blocked step past the recovery timer before walking out.
                for(int i=0;i<39;i++)Move10Stuck425(1f/30,true,0);
                bool exit=m10Stuck<.15f&&Move10Open(start,m10Y,.25f);
                m10InDir=along;
                bool clear=true;
                for(int i=0;i<60&&Vector2.Dot(player-start,along)<1;i++){
                    Move10Sim(1f/30);
                    clear&=m10State==M10.Ground&&m10Block.Distance(player,out _)>=M10Radius-.004f&&
                        wedge425.Distance(player,out _)>=M10Radius-.004f;
                }
                float walked=Vector2.Dot(player-start,along);
                Move10Line(exit&&clear&&walked>=1&&resets==m10Resets,
                    Move10F($"diagonal 0.55 m gap exit={exit} walked={walked:F2} resets={m10Resets-resets}"));
            }finally{
                m10HasBlock=false;wedge425=null;m10InDir=default;
            }
            Move10Put(start,Heading(along));
            // A thin rail rules out a mantle. The first landing fits a step but not a vault exit.
            m10Near[0]=Wall(.50f,0,.10f,2,true);
            m10Near[1]=Wall(1.1f,.38f,2,.1f);
            m10Near[2]=Wall(1.1f,-.38f,2,.1f);
            m10Near[3]=Wall(1.65f,0,.1f,2);
            m10Count=4;
            var at=start+along*1.01f;
            float y=Move10Base(at);
            bool fits=Move10Room(at,y)&&Move10Open(at,y,.25f)&&!Move10Open(at,y,.60f);
            int prior=m10Refusals;
            bool blocked=!Move10Plan(along,true)&&m10Refusals==prior+1&&m10Why=="no room beyond"&&m10State==M10.Ground;
            Move10Line(fits&&blocked,$"closed vault pocket fits step={fits} refused={blocked}");
            m10Count=3;
            bool vault=Move10Plan(along,true)&&m10State==M10.Vault&&Move10Open(m10To,m10ToY,.60f);
            Move10Line(vault,$"open vault landing accepted={vault}");
            Move10Put(start,Heading(along));
        }
        void Move10Overlap(){
            // Two cars closing on a walker leave room to slide, but neither side can push them clear.
            int count=m10Count;
            var first=m10Near[0];var second=m10Near[1];
            for(int i=0;i<2;i++)
                m10Near[i]=new Solid8Shape{source=Solid8Source.Car,c=new Vector2(i==0?-.98f:.98f,0),
                    axis=Vector2.right,hx=1,hz=2,y1=1.5f,walk=M10Radius};
            m10Count=2;
            var slide=Move10Push(default,new Vector2(.01f,.04f),0,M10Step,out bool hit);
            m10Count=1;
            var away=Move10Push(default,new Vector2(.005f,0),0,M10Step,out _);
            m10Near[0]=first;m10Near[1]=second;m10Count=count;
            Move10Line(hit&&slide==new Vector2(0,.04f)&&away==new Vector2(.005f,0),
                $"slide between overlapping cars without moving deeper or snapping out, slide {slide:F4} away {away:F4}");
        }
        // Every crossing in a trial is looked at: one of something else may come before one of the thing itself.
        // elsewhere only excuses the final height.
        static void Move10Crossed(float off,ref bool climbed,ref bool elsewhere){
            if(off<.3f)climbed=true;else elsewhere=true;
        }
        void Move10CrossedCheck(){
            bool good=true;
            foreach(var (first,second,want) in new[]{(1f,.1f,true),(.1f,1f,true),(1f,1f,false),(.1f,.1f,true)}){
                bool climbed=false,elsewhere=false;
                Move10Crossed(first,ref climbed,ref elsewhere);
                if(!climbed)Move10Crossed(second,ref climbed,ref elsewhere);
                good&=climbed==want;
            }
            Move10Line(good,"two crossings in one trial, in either order");
        }
        IEnumerator Move10Refusals(){
            Move10Overlap();Move10CrossedCheck();
            int tried=0,good=0;
            Solid8Source[] kinds={Solid8Source.Building,Solid8Source.Tree,Solid8Source.Pole};
            for(int a=0;a<move10Areas.Length&&tried<15;a++){
                yield return Move10Visit(move10Areas[a]);
                Move10Collect(move10Areas[a],55);
                int here=0;
                for(int k=0;k<6;k++){
                    int skip=k/3;
                    for(int i=0;i<move10Shapes.Count;i++){
                        var s=move10Shapes[i];
                        if(s.source!=kinds[k%3]||s.y1-data.Height(s.c)<2.5f)continue;
                        bool found=false;Vector2 start=default,dir=default;
                        for(int side=0;side<(s.circle?4:2)&&!found;side++)found=Move10Face(s,side,out start,out dir);
                        if(!found||skip-->0)continue;
                        Move10Put(start,Heading(dir));yield return Move10Frames(5);
                        int v=m10Vaults+m10Mantles,seen=v;float y=m10Y;
                        // A run past a tree may step over something low beside it. Only this thing's own edge counts.
                        bool climbed=false,elsewhere=false;
                        m10InDir=dir;m10InJump=true;
                        for(int f=0;f<80;f++){
                            if(f==30)m10InRun=true;
                            if(f==60){m10InDir=default;m10InRun=false;}
                            var before=player;
                            yield return null;
                            if(climbed||m10Vaults+m10Mantles==seen)continue;
                            seen=m10Vaults+m10Mantles;
                            var edge=new Vector2(m10Edge.x,-m10Edge.z);
                            float off=s.Distance(edge,out _);
                            Move10Crossed(off,ref climbed,ref elsewhere);
                            Debug.Log(Move10F($"AMHERST move10 refusal {s.source} at ({start.x:F1},{start.y:F1}) took an edge {off:F2} m from it, top {m10Edge.y-y:F2} m up, player {s.Distance(before,out _):F2} m away"));
                        }
                        bool ok=!climbed&&!Move10House(player,0)&&(elsewhere||Mathf.Abs(m10Y-y)<.5f)&&s.Distance(player,out _)>0;
                        tried++;if(ok)good++;
                        else Debug.Log(Move10F($"AMHERST move10 refusal FAILED {s.source} at ({start.x:F1},{start.y:F1}) now ({player.x:F1},{player.y:F1}) state {m10State} climbs {m10Vaults+m10Mantles-v} rose {m10Y-y:F2} clear {s.Distance(player,out _):F2} past {Vector2.Dot(player-s.c,dir):F2}"));
                        here++;
                        break;
                    }
                }
            }
            Move10Line(tried>=10&&good==tried,$"refusals at houses, trees and poles {good} of {tried}");
        }
        // Dropped straight onto rails and fence tops: never left standing on one.
        IEnumerator Move10Rails(){
            var tops=new List<Vector2>();var heights=new List<float>();
            int tried=0,stood=0,areas=0;int slips=m10Slips;
            for(int a=0;a<move10Areas.Length;a++){
                yield return Move10Visit(move10Areas[a]);
                tops.Clear();heights.Clear();
                for(int gx=-2;gx<=2;gx++)for(int gy=-2;gy<=2;gy++){
                    Move10Gather(move10Areas[a]+new Vector2(gx,gy)*16,11);
                    for(int i=0;i<m10Count&&tops.Count<8;i++){
                        var s=m10Near[i];
                        if(!Move10Climbable(s)||s.source==Solid8Source.Car||(s.circle?s.r:Mathf.Min(s.hx,s.hz))>=.125f)continue;
                        float over=s.y1-Move10Base(s.c);
                        if(over<.55f||over>1.5f||Move10House(s.c,.1f))continue;
                        bool near=false;foreach(var t in tops)near|=(t-s.c).sqrMagnitude<4;
                        if(!near){tops.Add(s.c);heights.Add(s.y1);}
                    }
                }
                if(tops.Count>0)areas++;
                for(int i=0;i<tops.Count;i++){
                    Move10Put(tops[i],0);
                    m10State=M10.Air;m10Time=0;m10Vy=0;m10Y=heights[i]+.35f;m10Peak=m10Y;
                    for(int n=0;n<60;n++)yield return null;
                    Move10Gather(player,5);
                    tried++;
                    if(Move10Thin(player,m10Y)){
                        stood++;
                        Debug.Log(Move10F($"AMHERST move10 left on a thin top at ({player.x:F1},{player.y:F1}) {m10Y-Move10Base(player):F2} m up, state {m10State}"));
                    }
                }
            }
            Move10Line(tried>=5&&stood==0,$"dropped onto rails and fence tops {tried} times in {areas} districts: left standing on one {stood}, slid off {m10Slips-slips}");
        }
        // Is a "stuck" walker truly held? Push each of 16 ways for 3 s from the same spot, walking and then with a jump.
        bool Move10Escape(){
            var at=player;float turn=heading;int out416=0;
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];float d=s.Distance(at,out var n);
                if(d<1.6f)Debug.Log(Move10F($"AMHERST move10 beside it: {s.source} at ({s.c.x:F2},{s.c.y:F2}) {(s.circle?"round":"box")} r {s.r:F2} half {s.hx:F2}x{s.hz:F2} away {d:F2} keeps {s.walk:F2} heights {s.y0-m10Y:F2} to {s.y1-m10Y:F2} pushes ({n.x:F2},{n.y:F2})"));
            }
            for(int jump=0;jump<2;jump++){
                int free=0;float best=0;var ways=new System.Text.StringBuilder();
                for(int k=0;k<16;k++){
                    Move10Put(at,k*Mathf.PI/8);
                    m10InDir=Direction(k*Mathf.PI/8);
                    for(int step=0;step<90;step++){if(jump==1&&step==8)m10InJump=true;Move10Sim(1/30f);}
                    float gone=(player-at).magnitude;best=Mathf.Max(best,gone);if(gone>1){free++;out416++;}
                    ways.Append(Move10F($" {gone:F1}"));
                }
                Debug.Log(Move10F($"AMHERST move10 escape {(jump==1?"with a jump":"walking")}: {free} of 16 ways out, best {best:F1} m, metres by direction{ways}"));
            }
            Move10Put(at,turn);
            return out416>0;
        }
        IEnumerator Move10Random(){
            int moves=0,house=0,under=0,stuck=0,tight=0,moved=0;float far=0;
            int compared=0,differed=0,raised=0;float worstOff=0;
            int resets=m10Resets,vaults=m10Vaults+m10Mantles,jumps=m10Jumps;
            for(int a=0;a<move10Areas.Length;a++){
                yield return Move10Visit(move10Areas[a]);
                var at=move10Areas[a];int seed=a*1000;
                // The random spots lie outside the 62 m that play keeps ready around the player.
                Solid8Ensure(at,95);
                for(int m=0;m<40;m++){
                    Vector2 p=at;
                    for(int i=0;i<60;i++){
                        p=at+new Vector2((Valley.Hash01(seed,1)-.5f)*70,(Valley.Hash01(seed,2)-.5f)*70);seed++;
                        if(!town.Blocked(p,.3f)&&!Move10House(p,.3f))break;
                    }
                    Move10Put(p,Valley.Hash01(seed,3)*6.28f);
                    if(Move10House(player,0))continue;
                    // The binned surface search must answer exactly as the full one does.
                    for(int k=0;k<60;k++){
                        var q=player+new Vector2((Valley.Hash01(seed+k,21)-.5f)*14,(Valley.Hash01(seed+k,22)-.5f)*14);
                        float full=town.WalkLift(q);
                        town.move10Fast=true;float quick=town.WalkLift(q);town.move10Fast=false;
                        float off=Mathf.Abs(full-quick);compared++;if(off>.001f)differed++;worstOff=Mathf.Max(worstOff,off);
                        if(full>.05f)raised++;
                        if(off>.001f&&differed<9){
                            float g=data.Height(q),pf=town.FabricFloor(q,g);town.move10Fast=true;float pq=town.FabricFloor(q,g);town.move10Fast=false;
                            Debug.Log(Move10F($"AMHERST move10 surface differs at ({q.x:F2},{q.y:F2}) from ({player.x:F2},{player.y:F2}): full {full:F4} quick {quick:F4} porch floor full {pf-g:F4} quick {pq-g:F4}"));
                        }
                    }
                    var dir=Direction(heading);
                    bool bad=false,low=false;var from=player;
                    for(int step=0;step<150;step++){
                        if(step%18==0){
                            seed++;
                            // Mostly on ahead, sometimes a new way, so things get run into.
                            if(Valley.Hash01(seed,4)<.55f)dir=Direction(Valley.Hash01(seed,5)*6.28f);
                            m10InDir=Valley.Hash01(seed,6)<.92f?dir:default;
                            m10InRun=Valley.Hash01(seed,7)<.6f;
                        }
                        if(Valley.Hash01(seed+step,8)<.035f)m10InJump=true;
                        Move10Sim(1/30f);
                        if(Move10House(player,0))bad=true;
                        if(m10State!=M10.Hang&&m10Y<data.Height(player)-.5f)low=true;
                    }
                    m10InDir=default;m10InRun=false;
                    for(int step=0;step<90&&m10State!=M10.Ground;step++){if(m10State==M10.Hang)m10InDrop=true;Move10Sim(1/30f);}
                    moves++;
                    if(bad)house++;
                    if(low)under++;
                    Move10Gather(player,5);
                    if(m10State!=M10.Limp&&(m10State!=M10.Ground||!Move10Open(player,m10Y,.5f))){
                        Debug.Log(Move10F($"AMHERST move10 random stuck at ({player.x:F1},{player.y:F1}) state {m10State} y {m10Y-data.Height(player):F2}"));
                        // A corner with a way out is only tight.
                        if(Move10Escape())tight++;else stuck++;
                    }
                    float gone=(player-from).magnitude;far+=gone;if(gone>2)moved++;
                    if(m%4==0)yield return null;
                }
            }
            Move10Line(differed==0&&raised>50,Move10F($"binned walk surface against the full search: {compared} points, {raised} on a walk or floor, {differed} differ, worst {worstOff:F4} m"));
            Move10Line(moves>=190&&house==0&&under==0&&stuck==0,
                Move10F($"random moves {moves} of 5 s in five districts: in a house {house}, fell through {under}, stuck {stuck}, tight corners {tight}; sent back to safe {m10Resets-resets}; jumps {m10Jumps-jumps} climbs {m10Vaults+m10Mantles-vaults}; {moved} went over 2 m, mean {far/Math.Max(1,moves):F1} m"));
        }
        float planRise425,planGround425;
        int highTests425,landingTests425;
        IEnumerator Move10Boulders425(){
            highTests425=landingTests425=0;
            // Fix the launch lines and exposed tops in map space so both builds get the same jumps.
            var pond=new Vector2(-193.395f,-2877.47f);
            yield return Move10Visit(pond);
            Move10Group425("pond",pond,new Vector2(-194.5264f,-2878.6014f),new Vector2(-193.4525f,-2877.8687f),-24.0255f);
            Move10Group425("old-stuck",new Vector2(-192.481f,-2876.403f),new Vector2(-193.0933f,-2874.9248f),
                new Vector2(-193.2142f,-2876.1724f),-24.9887f);
            var north=new Vector2(-33.54f,-999.30f);
            yield return Move10Visit(north);
            Move10Group425("eastman-north",north,new Vector2(-32.9277f,-997.8218f),new Vector2(-33.277f,-998.656f),12.2074f);
            Move10Group425("eastman-middle",new Vector2(-35.54f,-970.95f),new Vector2(-36.1523f,-972.4282f),
                new Vector2(-35.69f,-971.32f),12.4012f);
            var south=new Vector2(-24,-872.35f);
            yield return Move10Visit(south);
            Move10Group425("eastman-south",south,new Vector2(-23.3877f,-870.8718f),south,14.0423f);
            Move10Line(highTests425>0&&landingTests425>0,$"rock jumps above limit {highTests425}, reachable {landingTests425}");
        }
        bool Move10Free425(Vector2 p){
            float y=Move10Base(p);
            if(Move10Blocked(p,M10Radius)||Move10House(p,.16f))return false;
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(s.y1>y&&s.Distance(p,out _)<s.walk&&!Move10Above(s,y))return false;
            }
            return true;
        }
        bool Move10Start425(Vector2 center,int trial,out Vector2 start){
            bool run=trial==16;
            start=center;
            // Try nearby bearings before giving up. A run needs five clear meters before contact.
            for(int ray=0;ray<(run?32:7);ray++){
                float angle=run?(ray+1)*Mathf.PI/16:trial*Mathf.PI/8+(ray%2==0?1:-1)*((ray+1)/2)*Mathf.PI/36;
                var dir=Direction(angle);
                if(run){
                    start=center+dir*6.6f;
                    float y=Move10Base(start);
                    int i=0;
                    for(;i<=50;i++){
                        var p=start-dir*(i*.1f);
                        float h=Move10Base(p);
                        if(Mathf.Abs(h-y)>.09f||!Move10Free425(p))break;
                        y=h;
                    }
                    if(i>50)return true;
                }else for(int i=0;i<=20;i++){
                    start=center+dir*(1.6f+i*.1f);
                    if(Move10Free425(start))return true;
                }
            }
            return false;
        }
        static bool Move10Rock425(Solid8Shape s)=>s.boulder444;
        void Move10Group425(string name,Vector2 center,Vector2 launch,Vector2 target,float top){
            Move10Put(center,0);
            const float radius=1.6f;
            int starts=0,escaped=0,inside=0,below=0,tremble=0,resets=m10Resets;
            bool landed=false,down=false,ran=false,reached=false,rocks=false;
            bool jumpOk=false,high=false,climbed=false;
            string refusal="none";
            M10 takeoff=M10.Ground;
            float maxShake=0,peakSpeed=0;
            Vector2 runStart=default;
            void Failure(int trial,int frame,string why,Vector2 p){
                Debug.Log(Move10F($"AMHERST move10 boulders {name} trial={trial} frame={frame} {why} at ({p.x:F3},{p.y:F3}) dir ({m10InDir.x:F3},{m10InDir.y:F3}) state={m10State}"));
            }
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(Move10Rock425(s)&&s.Distance(center,out _)<radius){rocks=true;break;}
            }
            if(!rocks)Failure(-1,0,"missing rock",center);
            // Batch the same 30 Hz input steps as the random moves, without rendering each one.
            for(int trial=0;trial<18;trial++){
                bool run=trial==16,jump=trial==17;
                Move10Gather(center,run?9:7);
                var start=launch;
                bool free=jump?Move10Free425(start):Move10Start425(center,trial,out start);
                if(!free){
                    Failure(trial,0,run?"no clear run":"blocked start",start);
                    continue;
                }
                if(trial<16)starts++;
                if(run)runStart=start;
                var aim=((jump?target:center)-start).normalized;
                var outward=-aim;
                Move10Put(start,Heading(aim));
                bool entered=false,low=false,back=false,pressed=false,arrived=false;
                int jumps=m10Jumps,mantles=m10Mantles,vaults=m10Vaults,refusals=m10Refusals,turn=run?150:jump?105:75;
                Vector2 drift=default,last=default,turnAt=default;
                float travel=0,headway=0;
                bool reversed=false;
                for(int frame=0;frame<turn+16*45;frame++){
                    if(frame==turn)turnAt=player;
                    if(frame==turn)outward=(player-center).sqrMagnitude>.0001f?(player-center).normalized:-aim;
                    if(frame<turn){
                        if(!jump&&(center-player).sqrMagnitude<.08f*.08f)arrived=true;
                        m10InDir=jump?(landed?default:aim):(arrived?default:(center-player).normalized);
                        if(jump&&!pressed&&(player-start).sqrMagnitude>=.30f*.30f){
                            planRise425=planGround425=float.NaN;
                            refusals=m10Refusals;
                            pressed=m10InJump=true;
                        }
                    }else m10InDir=Move10Turn(outward,((frame-turn)/45)*(Mathf.PI/8));
                    m10InRun=run&&frame<turn;
                    var before=player;
                    int prior=m10Resets;
                    Move10Sim(1f/30);
                    if(prior!=m10Resets)Failure(trial,frame,"reset",before);
                    if(run&&frame<turn&&!reached&&prior==m10Resets&&m10State==M10.Ground){
                        peakSpeed=Mathf.Max(peakSpeed,m10Speed);
                        ran|=m10Speed>2.4f;
                    }
                    if(jump){
                        climbed|=m10Vaults!=vaults||m10Mantles!=mantles||m10State is M10.Vault or M10.Mantle or M10.Hang or M10.Lower;
                        if(pressed&&m10Refusals>refusals&&m10Refused)refusal=m10Why;
                    }
                    if(jump&&pressed&&takeoff==M10.Ground&&m10State!=M10.Ground)takeoff=m10State;
                    float ground=data.Height(player);
                    if(!low&&m10Y<ground){
                        low=true;
                        Failure(trial,frame,Move10F($"below ground by {ground-m10Y:F4}m"),player);
                    }
                    bool onRock=false,contact=false;
                    for(int i=0;i<m10Count;i++){
                        var s=m10Near[i];
                        if(!Move10Rock425(s))continue;
                        float gap=s.Distance(player,out _);
                        if(run&&frame<turn&&gap<=s.walk+.05f&&s.Distance(center,out _)<radius)reached=true;
                        if(gap<=.05f&&Mathf.Abs(m10Y-s.y1)<.01f){
                            onRock=true;
                            if(jump&&pressed&&frame<turn&&s.Distance(target,out _)<=.05f&&Mathf.Abs(m10Y-top)<.01f&&
                                (m10State==M10.Ground||m10State==M10.Land)&&(m10Jumps>jumps||m10Mantles>mantles))landed=true;
                        }
                        if(s.y1<=ground+M10Step||m10Y>=s.y1)continue;
                        if(frame>=turn-30&&frame<turn&&gap<=s.walk+.05f)contact=true;
                        if(!entered&&gap<-.1f){
                            entered=true;
                            Failure(trial,frame,Move10F($"inside ({s.c.x:F3},{s.c.y:F3}) by {-gap:F3}m"),player);
                        }
                    }
                    if(contact){
                        var delta=player-before;
                        drift+=delta;
                        travel+=delta.magnitude;
                        headway+=(before-center).magnitude-(player-center).magnitude;
                        if(Vector2.Dot(delta,last)<0)reversed=true;
                        if(delta!=default)last=delta;
                    }
                    if(frame==turn-1){
                        // Where the feet end against the nearest rock: on top, beside it or sunk in.
                        Solid8Shape by=null;
                        for(int i=0;i<m10Count;i++)if(Move10Rock425(m10Near[i])&&(by==null||m10Near[i].Distance(player,out _)<by.Distance(player,out _)))by=m10Near[i];
                        if(by!=null){
                            float gap=by.Distance(player,out _),over=m10Y-by.y1;
                            Debug.Log(Move10F($"AMHERST move10 rock {name} trial={trial} source={by.source} climbable={Move10Climbable(by)} top={by.y1-data.Height(player):F3}m above ground feet={over:F3}m to top gap={gap:F3}m {(gap>.05f?"beside":over>-.01f?"on top":gap<-.1f?"EMBEDDED":"at the face")}"));
                        }
                        // Like SolidProbe, distinguish a slide around a corner from lost motion.
                        float shake=travel-drift.magnitude;
                        maxShake=Mathf.Max(maxShake,shake);
                        if(shake>.03f&&(reversed||headway<.02f)){
                            tremble++;
                            Failure(trial,frame,Move10F($"tremble {shake:F3}m headway {headway:F3}m"),player);
                        }
                        if(run&&!ran)Failure(trial,frame,"no run",player);
                        if(run&&!reached)Failure(trial,frame,"run missed rocks",player);
                    }
                    if(frame>=turn&&m10State==M10.Ground&&(!jump||!onRock&&(player-turnAt).sqrMagnitude>=.25f)&&(player-center).sqrMagnitude>=radius*radius){
                        back=true;
                        if(jump)down=landed;
                        break;
                    }
                }
                if(jump){
                    // The nearest face after landing can be lower than the peak at takeoff.
                    high=pressed&&(planRise425>2.45f||planGround425>2.7f);
                    if(high)highTests425++;else if(pressed&&!float.IsNaN(planRise425))landingTests425++;
                    jumpOk=pressed&&back&&!float.IsNaN(planRise425)&&(high
                        ?m10Refusals==refusals+1&&refusal=="too high"&&!climbed&&!landed&&m10Jumps>jumps
                        :m10Refusals==refusals&&landed&&down);
                    if(!jumpOk)Failure(trial,turn,Move10F($"jump pressed={pressed} rise={planRise425:F3} ground={planGround425:F3} refusal={refusal} climbed={climbed}"),player);
                }
                if(back)escaped++;else Failure(trial,turn+16*45-1,jump&&landed?"no descent":"trapped",player);
                if(entered)inside++;
                if(low)below++;
                m10InDir=default;m10InRun=m10InJump=false;
            }
            int restored=m10Resets-resets;
            bool pass=rocks&&starts==16&&escaped==18&&ran&&reached&&jumpOk&&inside+below+tremble+restored==0;
            Move10Line(pass,Move10F($"boulders {name} rocks={rocks} starts={starts}/16 returned={escaped}/18 run={ran} speed={peakSpeed:F2}m/s reached={reached} from=({runStart.x:F3},{runStart.y:F3}) jump={takeoff} rise={planRise425:F3} aboveGround={planGround425:F3} high={high} refusal={refusal} climbed={climbed} landed={landed} down={down} inside={inside} below={below} tremble={tremble} maxExcess={maxShake:F3}m resets={restored}"));
        }
        // ---------------------------------------------------------------- film strips
        Texture2D move10Sheet;int move10Cell;
        const int Move10Across=8,Move10Wide=300,Move10Tall=400;
        void Move10SheetBegin(){
            if(!move10Sheet)move10Sheet=new Texture2D(Move10Across*Move10Wide,Move10Tall*2,TextureFormat.RGB24,false);
            var blank=new Color32[move10Sheet.width*move10Sheet.height];
            move10Sheet.SetPixels32(blank);move10Cell=0;
        }
        void Move10SheetAdd(){
            if(move10Cell>=Move10Across*2)return;
            var shot=CaptureView();
            int cx=move10Cell%Move10Across*Move10Wide,cy=(1-move10Cell/Move10Across)*Move10Tall;
            // The middle of the picture, at half size.
            int x0=shot.width/2-Move10Wide,y0=shot.height/2-Move10Tall;
            var from=shot.GetPixels32();var into=new Color32[Move10Wide*Move10Tall];
            for(int y=0;y<Move10Tall;y++)for(int x=0;x<Move10Wide;x++){
                int sx=Mathf.Clamp(x0+x*2,0,shot.width-2),sy=Mathf.Clamp(y0+y*2,0,shot.height-2);
                into[y*Move10Wide+x]=from[sy*shot.width+sx];
            }
            move10Sheet.SetPixels32(cx,cy,Move10Wide,Move10Tall,into);
            Destroy(shot);move10Cell++;
        }
        void Move10SheetSave(string name){
            move10Sheet.Apply(false);
            File.WriteAllBytes(Path.Combine(TestFolder,"strip-"+name+".png"),move10Sheet.EncodeToPNG());
        }
        // view 0 from the side, 1 from behind.
        void Move10Watch(int view,Vector2 dir,float height){
            var right=new Vector2(-dir.y,dir.x);
            var eye=view==0?player+right*3.5f:view==2?player+right*2.6f+dir*2.4f:player-dir*3.3f+right*.5f;
            HoldCamera(new Vector3(eye.x,height+1.35f,-eye.y),new Vector3(player.x,height+1.05f,-player.y),44);
        }
        // Film from now: 'every' frames apart, sixteen pictures.
        IEnumerator Move10Film(string name,int view,Vector2 dir,float every,Action<int> drive){
            Move10SheetBegin();
            var end=new WaitForEndOfFrame();
            float height=m10Y,next=0;
            for(int n=0;move10Cell<Move10Across*2&&n<600;n++){
                drive?.Invoke(n);
                height=Mathf.Lerp(height,m10ViewY,.5f);
                Move10Watch(view,dir,height);
                yield return end;
                if(n>=next){Move10SheetAdd();next+=every;}
            }
            Move10SheetSave(name+(view==0?"-side":view==2?"-quarter":"-back"));
            m10InDir=default;m10InRun=false;
        }
        IEnumerator Move10Strips(Vector2 lane,Vector2 way){
            yield return Move10FindSpots();
            for(int view=0;view<2;view++){
                yield return Move10Visit(lane);
                FolkClear();
                Move10Put(lane,Heading(way));yield return Move10Frames(10);
                yield return Move10Film("gait",view,way,8,n=>{m10InDir=n>=4&&n<100?way:default;m10InRun=n>=45;});
                Move10Put(lane,Heading(way));yield return Move10Frames(10);
                yield return Move10Film("jump",view,way,2,n=>{if(n==3)m10InJump=true;});
                Move10Put(lane,Heading(way));m10InDir=way;m10InRun=true;yield return Move10Frames(60);
                yield return Move10Film("leap",view,way,2,n=>{m10InDir=way;m10InRun=true;if(n==3)m10InJump=true;});
                Move10Put(lane,Heading(way));yield return Move10Frames(10);
                m10State=M10.Air;m10Time=0;m10Vy=0;m10Y+=4.6f;m10Peak=m10Y;m10Vel=way*3.6f;
                yield return Move10Film("roll",view,way,3,n=>m10InDir=n<45?way:default);
                Move10Put(lane,Heading(way));yield return Move10Frames(10);
                m10State=M10.Air;m10Time=0;m10Vy=0;m10Y+=2.6f;m10Peak=m10Y;
                yield return Move10Film("land",view,way,2.6f,null);
                // Real things: a low vault, a car, a high climb, a low step up.
                var done=new HashSet<string>();
                foreach(var s in move10Spots){
                    string what=s.source==Solid8Source.Car?(s.kind==M10.Vault?"car-vault":"car-climb")
                        :s.kind==M10.Vault?(s.rise<=1.15f?"vault":"over"):s.rise>1.5f?"climb":"stepup";
                    if(!done.Add(what))continue;
                    yield return Move10Visit(move10Areas[s.area]);
                    FolkClear();
                    Move10Put(s.start,Heading(s.dir));yield return Move10Frames(10);
                    var spot=s;
                    float every=what=="climb"||what=="over"?3.2f:1.9f;
                    yield return Move10Film(what,view,s.dir,every,n=>{if(n==2){m10InDir=spot.dir;m10InJump=true;}else if(n>2)m10InDir=default;});
                    Debug.Log(Move10F($"AMHERST move10 strip {what} {s.source} rise {s.rise:F2} at ({s.start.x:F1},{s.start.y:F1})"));
                }
                yield return Move10Visit(move10Areas[0]);
                FolkClear();
                var high=Move10Wall10();
                var shown=Move10ShowWall();
                Move10Put(high.start,Heading(high.dir));yield return Move10Frames(10);
                var w=high;
                yield return Move10Film("wall",view,high.dir,3,n=>{if(n==2){m10InDir=w.dir;m10InJump=true;}else if(n>2)m10InDir=default;});
                yield return Move10Frames(20);
                yield return Move10Film("hang",view,high.dir,3,n=>m10InDir=m10State==M10.Ground&&n<40?-w.dir:default);
                Destroy(shown);m10HasBlock=false;
                ReleaseCamera();
            }
        }
    }
}
#endif
