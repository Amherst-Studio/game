using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // -amherstTest -detail -trafficProbe plus one or more of
    //   -trafficView   drive Route 9 for a minute, count what the windscreen shows
    //   -trafficSolid  drive into stopped, moving and queued cars
    //   -trafficCost   frame cost of the cars: new draw, old draw, not drawn
    public sealed partial class Homecoming
    {
        void TrafficPicture(string name){
            var image=CaptureView();
            try{File.WriteAllBytes(Path.Combine(TestFolder,name+".png"),image.EncodeToPNG());}
            finally{Destroy(image);}
        }
        void ProbeOffscreen(){
            if(auditTarget!=null)return;
            auditTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
            lens.targetTexture=auditTarget;
        }

        // ---------------------------------------------------------- the view
        IEnumerator ProbeView(){
            ProbeOffscreen();
            yield return ProbeDrive("route9-rush",new Vector2(-2747,3446),new Vector2(-2706.8f,3419.5f),7,17.5f,60);
            yield return ProbeDrive("north-pleasant-rush",new Vector2(-389.5f,1568),new Vector2(-392,1500),8,8,30);
            yield return ProbeDrive("north-pleasant-noon",new Vector2(-389.5f,1568),new Vector2(-392,1500),8,12,30);
            // A quiet residential street must stay quiet.
            yield return ProbeDrive("residential-rush",new Vector2(697,-1041.8f),new Vector2(670.6f,-1040),7,17.5f,20);
        }
        IEnumerator ProbeDrive(string name,Vector2 from,Vector2 toward,int destination,float hour,int seconds){
            Valley.RequestHour(hour,true);Valley.RequestWeather(0,true);
            yield return Settle(3);
            var look=(toward-from).normalized;
            Place(from,Heading(look));
            yield return Settle(8);
            if(LaneNear(from,look,out var lane,out float bearing))Place(lane,bearing);
            yield return Settle(8);
            Navigate(destination);GuidedRide();
            Require(cruise,"guided ride did not start for "+name);
            int total=0,totalSame=0,totalOncoming=0,totalOwn=0,empty=0,worstEmpty=0,least=99,most=0,popped=0;
            float driven=0,nearestPop=float.PositiveInfinity;
            var was=player;
            var known=new HashSet<int>();
            for(int i=0;i<traffic.Count;i++)known.Add(traffic[i].uid);
            for(int second=1;second<=seconds;second++){
                for(int f=0;f<30;f++){
                    yield return null;
                    driven+=Vector2.Distance(was,player);was=player;
                    for(int i=0;i<traffic.Count;i++){
                        var c=traffic[i];
                        if(!known.Add(c.uid))continue;
                        // A car that is new this frame and already on screen.
                        var at=data.spans.Position(c.lane,c.deck,.9f);
                        float d=Vector2.Distance(c.lane,player);
                        if(Valley.Visible(at,1)){nearestPop=Mathf.Min(nearestPop,d);if(d<HiddenBeyond-12)popped++;}
                    }
                }
                if(!cruise&&remaining>30){Navigate(destination);GuidedRide();}
                var forward=Direction(heading);
                int same=0,oncoming=0,cross=0,own=0;
                for(int i=0;i<traffic.Count;i++){
                    var c=traffic[i];
                    var rel=c.lane-player;
                    if(rel.sqrMagnitude>150*150||!Valley.Visible(data.spans.Position(c.lane,c.deck,.9f),1))continue;
                    float facing=Vector2.Dot(c.forward,forward);
                    if(facing>.5f){same++;if(Vector2.Dot(rel,forward)>0&&Mathf.Abs(rel.x*forward.y-rel.y*forward.x)<2.5f)own++;}
                    else if(facing<-.5f)oncoming++;else cross++;
                }
                int seen=same+oncoming+cross;
                total+=seen;totalSame+=same;totalOncoming+=oncoming;totalOwn+=own;
                least=Mathf.Min(least,seen);most=Mathf.Max(most,seen);
                empty=seen==0?empty+1:0;worstEmpty=Mathf.Max(worstEmpty,empty);
                Debug.Log(FormattableString.Invariant($"AMHERST traffic probe view {name} t {second} inview150 {seen} same {same} own-lane-ahead {own} oncoming {oncoming} crossing {cross} cars {traffic.Count} target {trafficTarget} stream {streamOwn}/{streamWantOwn} {streamOncoming}/{streamWantOncoming} roadtype {streamType} speed {speed:F1} at {player.x:F0} {player.y:F0} road {street.name}"));
                if(second==10||second==25||second==45){
                    yield return new WaitForEndOfFrame();
                    TrafficPicture("view-"+name+"-"+second);
                }
            }
            float n=seconds;
            Debug.Log(FormattableString.Invariant($"AMHERST traffic probe view summary {name} hour {Valley.Hour:F1} seconds {seconds} driven {driven:F0} m inview150 mean {total/n:F1} same {totalSame/n:F1} own-lane-ahead {totalOwn/n:F1} oncoming {totalOncoming/n:F1} min {least} max {most} longest-empty {worstEmpty} s appeared-on-screen-inside-218m {popped} nearest-on-screen-appearance {(float.IsInfinity(nearestPop)?-1:nearestPop):F0} m"));
            cruise=false;speed=0;
        }

        // ---------------------------------------------------------- solid cars
        // A long straight piece of two-way through road with open verges.
        bool ProbeStraight(Vector2 near,out Road road,out int to,out Vector2 a,out Vector2 dir){
            road=null;to=0;a=dir=Vector2.zero;
            float best=float.PositiveInfinity;
            foreach(var r in data.roads){
                if(r.type<3||data.controls.direction[r.id]!=0)continue;
                for(int i=1;i<r.points.Length;i++){
                    float length=Vector2.Distance(r.points[i-1],r.points[i]);
                    float d=(r.points[i]-near).sqrMagnitude;
                    if(length<75||d>=best||data.spans.ForRoad(r.points[i],r.id)!=null)continue;
                    best=d;road=r;to=i;a=r.points[i-1];dir=(r.points[i]-a)/length;
                }
            }
            return road!=null;
        }
        // Put the player's car somewhere without refilling the streets.
        void ProbeMove(Vector2 at,float bearing){
            ParkPhysics();
            player=parked=lastPose=at;heading=parkedHeading=yaw=bearing;speed=steering=0;
            floor=parkFloor=null;
        }
        void ProbeQuiet(){
            traffic.Clear();town.passing.Clear();SolidClear();
            densityClock=streamClock=1e9f;trafficTarget=0;streamShort=0;
        }
        IEnumerator ProbeSolid(){
            ProbeOffscreen();
            Valley.RequestHour(12,true);Valley.RequestWeather(0,true);
            yield return Settle(3);
            Require(ProbeStraight(new Vector2(-2600,3360),out var road,out int to,out var a,out var dir),"no straight road");
            float bearing=Heading(dir);
            var side=new Vector2(-dir.y,dir.x);
            Place(a+dir*10,bearing);
            yield return Settle(20);
            Debug.Log(FormattableString.Invariant($"AMHERST traffic probe solid road {road.name} from {a.x:F0} {a.y:F0} length {Vector2.Distance(a,road.points[to]):F0}"));
            float[] speeds={5,10,15};
            foreach(float v in speeds){
                ProbeQuiet();
                var stop=a+dir*48;
                // Stand well behind first: nothing may appear right ahead of the player.
                ProbeMove(data.LanePoint(road.id,stop,dir)-dir*24,bearing);
                var car=SpawnAt(road,1,to,stop,true,true);
                Require(car!=null,"could not place the stopped car");
                car.speed=car.startSpeed=0;car.holdFor=.5f;
                var lane=car.lane;
                ProbeMove(lane-dir*24,bearing);
                yield return ProbeRam("rear-"+v.ToString("F0"),car,v,bearing,true);
            }
            // Into the side of a moving car, from either side.
            foreach(float way in new[]{1f,-1f}){
                ProbeQuiet();
                var car=SpawnAt(road,1,to,a+dir*6,true,true);
                if(car==null){Debug.Log("AMHERST traffic probe solid side: could not place the car");continue;}
                car.speed=car.startSpeed=7;
                var meet=a+dir*42;
                var target=data.LanePoint(road.id,meet,dir);
                var from=target+side*way*11;
                var into=(target-from).normalized;
                float aim=Heading(into);
                ProbeMove(from,aim);
                // Release the player so both reach the meeting point together.
                for(int f=0;f<30*20&&Vector2.Dot(target-car.lane,dir)>Mathf.Max(4,car.speed)*1.55f;f++)yield return null;
                Debug.Log("AMHERST traffic probe solid side released");
                yield return ProbeRam(way>0?"side-left":"side-right",car,6,aim,false);
            }
            yield return ProbeQueue();
        }
        IEnumerator ProbeRam(string name,Neighbor car,float v,float bearing,bool parkedCar){
            solidClosest=float.PositiveInfinity;solidStruck=null;
            int strikes=solidStrikes,horns=solidHorns,voices=hornVoice!=null?hornVoice.sounded:0,stuck=solidStuckBlocks,uid=car.uid;
            var began=car.lane;
            bool released=false,hit=false,cam=false;
            float before=0,after=-1,closing=0,sinceHit=0,waited=-1,stoppedAt=-1,overlapAfter=float.PositiveInfinity,shoved=0;
            var hitAt=car.lane;var hitForward=car.forward;
            speed=v;
            for(int f=0;f<30*13;f++){
                if(!released&&motoring)chassis.linearVelocity=chassis.rotation*Vector3.forward*v;
                if(f==0){yield return null;continue;}
                if(parkedCar&&car.strikes==0)car.holdFor=Mathf.Max(car.holdFor,.3f);
                yield return null;
                float gap=BoxGap(shellMap,shellForward,shellLength,shellWidth,car.lane,car.forward,BodyLength(car),BodyWidth(car),out _);
                overlapAfter=Mathf.Min(overlapAfter,gap);
                if(!released&&gap<1.2f){released=true;before=speed;}
                if(!hit&&solidStrikes>strikes&&solidStruck==car){
                    hit=true;closing=solidHitSpeed;hitAt=car.lane;hitForward=car.forward;released=true;
                    if(before==0)before=v;
                }
                if(hit){
                    sinceHit+=1f/30;
                    var rel=car.lane-hitAt;
                    shoved=Mathf.Max(shoved,Mathf.Abs(rel.x*hitForward.y-rel.y*hitForward.x));
                    if(after<0&&sinceHit>=1)after=speed;
                    // From coming to rest until it pulls away again.
                    if(stoppedAt<0&&car.speed<.1f)stoppedAt=sinceHit;
                    if(waited<0&&stoppedAt>=0&&car.speed>.5f)waited=sinceHit-stoppedAt;
                    if(!cam&&sinceHit>.15f){cam=true;yield return new WaitForEndOfFrame();TrafficPicture("solid-"+name);}
                }
                if(hit&&sinceHit>8)break;
            }
            float drove=Vector2.Distance(hitAt,car.lane);
            var up=Vector3.Dot(chassis.transform.up,Vector3.up);
            Debug.Log(FormattableString.Invariant($"AMHERST traffic probe solid {name} speed {v:F0} struck {hit} strikes {solidStrikes-strikes} closing {closing:F1} player-before {before:F1} player-1s-after {after:F1} closest-gap-physics {(float.IsInfinity(solidClosest)?99:solidClosest):F3} m closest-gap-frames {overlapAfter:F3} m horn-asked {solidHorns-horns} horn-voice-started {(hornVoice!=null?hornVoice.sounded-voices:0)} came-to-rest {stoppedAt:F1} s then-waited {waited:F1} s drove-on {drove:F1} m same-car {car.uid==uid&&traffic.Contains(car)} sideways-from-line {shoved:F2} m safety-blocks {solidStuckBlocks-stuck} player-upright {up:F2}"));
            ParkPhysics();speed=0;
        }
        // Wait for a real queue at a red light or stop sign, then drive into its tail.
        IEnumerator ProbeQueue(){
            densityClock=streamClock=0;
            Valley.RequestHour(17.5f,true);
            yield return Settle(3);
            var at=new Vector2(-2747,3446);
            Place(at,Heading(new Vector2(40.2f,-26.7f)));
            yield return Settle(8);
            walking=true;var home=player;
            Neighbor tail=null;
            for(int f=0;f<30*150&&tail==null;f++){
                yield return null;
                for(int i=0;i<traffic.Count&&tail==null;i++){
                    var c=traffic[i];
                    if(c.speed>.1f||c.curving||c.deck!=null||(c.lane-home).sqrMagnitude>200*200)continue;
                    bool leads=false,followed=false;
                    for(int j=0;j<traffic.Count;j++){
                        var o=traffic[j];
                        if(o==c)continue;
                        var rel=o.lane-c.lane;
                        if(Mathf.Abs(rel.x*c.forward.y-rel.y*c.forward.x)>3)continue;
                        float ahead=Vector2.Dot(rel,c.forward);
                        if(ahead>0&&ahead<12&&o.speed<.3f)leads=true;
                        if(ahead<0&&ahead>-45)followed=true;
                    }
                    if(leads&&!followed&&!town.Blocked(c.lane-c.forward*18,.9f))tail=c;
                }
            }
            if(tail==null){Debug.Log("AMHERST traffic probe solid queue: no queue formed in 150 s");walking=false;yield break;}
            walking=false;
            float bearing=Heading(tail.forward);
            // Keep the tail standing until it is struck, whatever the light does.
            ProbeMove(tail.lane-tail.forward*14,bearing);
            yield return ProbeRam("queue",tail,5,bearing,true);
        }

        // ---------------------------------------------------------- cost
        IEnumerator ProbeCost(){
            ProbeOffscreen();
            string[] names={"top-eastman","top-downtown","top-route9"};
            Vector2[] eyes={new Vector2(-48,-910),new Vector2(-396,1622),new Vector2(-2720,3455)};
            Vector2[] aims={new Vector2(-54,-944),new Vector2(-398,1585),new Vector2(-2706,3420)};
            float[] heights={38,45,40},fovs={55,60,60},hours={17.5f,8,17};
            string[] modes={"new","old","none"};
            var timing=new FrameTiming[1];
            for(int view=0;view<3;view++){
                Valley.RequestHour(hours[view],true);Valley.RequestWeather(0,true);
                var look=(aims[view]-eyes[view]).normalized;
                var behind=eyes[view]-look*14;
                if(LaneNear(behind,look,out var lane,out float along))Place(lane,along);else Place(eyes[view],Heading(look));
                HoldCamera(data.World(eyes[view],heights[view]),data.World(aims[view],heights[view]*.35f),fovs[view]);
                yield return Settle(6);
                Place(player,heading);
                for(int f=0;f<30*20;f++)yield return null;
                frozenTraffic=true;
                var frame=new double[3];var cpu=new double[3];var gpu=new double[3];var count=new int[3];var gpuCount=new int[3];
                for(int round=0;round<6;round++)for(int m=0;m<3;m++){
                    TrafficMode(m);
                    for(int f=0;f<90;f++){
                        yield return null;
                        FrameTimingManager.CaptureFrameTimings();
                        if(f<20)continue;
                        frame[m]+=Time.unscaledDeltaTime*1000;count[m]++;
                        if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].gpuFrameTime>0){
                            cpu[m]+=timing[0].cpuMainThreadFrameTime;gpu[m]+=timing[0].gpuFrameTime;gpuCount[m]++;
                        }
                    }
                    if(round==0){
                        yield return new WaitForEndOfFrame();
                        TrafficPicture("cost-"+names[view]+"-"+modes[m]);
                        Debug.Log($"AMHERST traffic probe cost {names[view]} {modes[m]} fleet {town.FleetStats}");
                    }
                }
                for(int m=0;m<3;m++)
                    Debug.Log(FormattableString.Invariant($"AMHERST traffic probe cost {names[view]} draw {modes[m]} frames {count[m]} frame {frame[m]/Math.Max(1,count[m]):F2} ms cpu {cpu[m]/Math.Max(1,gpuCount[m]):F2} ms gpu {gpu[m]/Math.Max(1,gpuCount[m]):F2} ms cars {traffic.Count}"));
                TrafficMode(0);
                frozenTraffic=false;
                ReleaseCamera();
            }
        }
        void TrafficMode(int mode){
            hiddenTraffic=mode==2;
            town.TrafficLegacyDraw(mode==1);
        }
    }
}
