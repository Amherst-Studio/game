#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Side15Host
    {
        internal float RivalSlide79(int index)=>side15Rival[index].steer79.slide79;
    }
    // -amherstTest -detail -trafficProbe [-probeShort]
    // Parks the player beside busy junctions under a fixed overhead camera and
    // measures the living traffic every frame, reporting once a second.
    public sealed partial class Homecoming
    {
        int townFailures71;
        // Sample after drawing so crash handoffs and the final lane pose are both visible.
        struct Sample79 {
            internal Vector2 at79,way79;
            internal int frame79,id79;
            internal float hit79;
        }
        struct Worst79 {
            internal string path79;
            internal float ratio79,yaw79,side79,speed79,time79;
            internal int id79;
        }
        int failures79,frames79,samples79,trafficFrames79,chaseFrames79,visible79,violations79;
        long lastTraffic79,lastChase79,totalTraffic79,totalChase79;
        double peakTraffic79,peakChase79;
        Sample79[] previous79;
        Worst79[] worst79;
        float[] hit79,ground79;
        BinaryWriter log79;
        readonly int[] shoved79=new int[Collide16Movers];
        partial class Neighbor { internal int shoved79; }
        readonly string[] paths79={"TrafficLife","Street13Police","Side15Races","Live23Cars","Phone14Car","Bus30","Mail","Rage27","Crash8Traffic","Missions13","TrafficCurve","TrafficBack","TrafficPass","Events16","Events20"};
        void Check79(bool good,string line){
            if(!good)failures79++;
            Debug.Log($"PROBE {(good?"PASS":"FAIL")} steer79 {line}");
        }
        internal void ProbeContact79(int slot,Collision hit,bool enter){
            if(log79==null)return;
            for(int i=0;i<hit.contactCount;i++){
                var p=hit.GetContact(i);
                if(p.normal.y>.65f&&p.thisCollider is SphereCollider)ground79[slot]=Valley.Time;
                else if(enter&&p.normal.y<.65f)hit79[slot]=Valley.Time;
            }
        }
        void Observe79(int slot,int id,int path,Vector2 at,Vector2 way,int loose,float slide,bool pushed=false){
            bool ground=true;
            ref var old=ref previous79[slot];
            bool continuous=old.id79==id&&old.frame79==frames79-1&&frames79>1;
            float impact=continuous?old.hit79:-100;
            // Kinematic separation also moves a car, without a Rigidbody callback.
            if(loose!=0){
                int k=loose-1;
                var car=crash8Cars[k];
                var t=car.go.transform;
                at=SolidMap(t.position);way=Collide16Flat(t.rotation,way);
                ground=Valley.Time-ground79[k]<.1f||car.body.IsSleeping()&&t.up.y>.9f;
                impact=Mathf.Max(impact,hit79[k]);
            }
            if((at-player).sqrMagnitude>150*150)return;
            var screen=lens.WorldToViewportPoint(data.World(at,.8f));
            bool visible=InView71(screen);
            if(visible)visible79++;
            float dt=ride19Dt;
            var delta=continuous?at-old.at79:Vector2.zero;
            float turn=continuous?Vector2.SignedAngle(old.way79,way)*Mathf.Deg2Rad:0;
            var mid=(old.way79+way).normalized;
            float v=delta.magnitude/dt,yaw=Mathf.Abs(turn)/dt,side=Mathf.Abs(Vector2.Dot(delta,Life21Right(mid)))/dt;
            if(pushed)impact=Valley.Time;
            old=new Sample79{at79=at,way79=way,id79=id,frame79=frames79,hit79=impact};
            bool recent=Valley.Time-impact<=1f;
            // Loose bodies can still skid well after the last impact.
            bool valid=continuous&&ground&&loose==0&&!recent;
            float ratio=valid?Mathf.Max(yaw/(v/3.7f+.03f),side/1.2f):0;
            if(valid)samples79++;
            if(ratio>1||!float.IsFinite(ratio)){
                violations79++;
                Check79(false,$"frame={frames79} {paths79[path]} id={id} xy={at} yaw={yaw:F4} speed={v:F3} side={side:F3} slide={slide:F2} screen={screen}");
            }
            if(ratio>worst79[9].ratio79){
                int i=9;
                while(i>0&&ratio>worst79[i-1].ratio79){worst79[i]=worst79[i-1];i--;}
                worst79[i]=new Worst79{path79=paths79[path],id79=id,ratio79=ratio,yaw79=yaw,side79=side,speed79=v,time79=Valley.Time};
            }
            log79.Write(frames79);log79.Write(id);log79.Write(path);log79.Write(Valley.Time);
            log79.Write(at.x);log79.Write(at.y);log79.Write(Heading(way));log79.Write(v);
            log79.Write(yaw);log79.Write(side);log79.Write(slide);log79.Write(screen.x);log79.Write(screen.y);
            log79.Write((visible?1:0)|(ground?2:0)|(recent?4:0)|(continuous?8:0)|(loose!=0?16:0));
        }
        void Measure79(long value,ref long last,ref long sum,ref int frames,ref double peak){
            long ticks=value-last;last=value;
            if(ticks<=0)return;
            sum+=ticks;frames++;
            peak=Math.Max(peak,1000.0*ticks/System.Diagnostics.Stopwatch.Frequency);
        }
        IEnumerator Watch79(){
            var end=new WaitForEndOfFrame();
            int jobs=Collide16Movers+PoolCars+1;
            while(log79!=null){
                yield return end;
                if(log79==null||ride19Dt<=0)continue;
                frames79++;
                Measure79(trafficTicks79,ref lastTraffic79,ref totalTraffic79,ref trafficFrames79,ref peakTraffic79);
                Measure79(chaseTicks79,ref lastChase79,ref totalChase79,ref chaseFrames79,ref peakChase79);
                for(int m=0;m<Collide16Movers;m++){
                    if(!Collide16State(m,out var p,out var f,out _,out _,out _))continue;
                    if(m<6){p=SolidMap(street13Cops[m].at);f=Collide16Flat(street13Cops[m].turn,f);}
                    float slide=m<6?street13Cops[m].steer79.slide79:m<9?Side15Host.Market15Live.RivalSlide79(m-6):live23.cars[m-9].steer79.slide79;
                    Observe79(m,-1-m,m<6?1:m<9?2:3,p,f,collide16Slot[m],slide,shoved79[m]==Time.frameCount);
                }
                foreach(var c in traffic){
                    int i=c==own14?PoolCars:Array.IndexOf(carPool,c);
                    if(i<0)continue;
                    int path=c==rage27Car?7:c.ride14?4:c.bus30Leg>=0||c.duty22==Duty22.Bus?5:c.duty22==Duty22.Mail?6:
                        c.crash8!=0?8:c.curving?10:c.backing79?11:Mathf.Abs(c.collide16Over)>.1f?12:0;
                    Observe79(Collide16Movers+i,c.uid,path,c.lane,c.Facing,c.crash8,c.steer79.slide79,c.shoved79==Time.frameCount);
                }
                var host=Events16Host.Live;
                if(host!=null){
                    int base79=jobs+missions13Actors.Length+32;
                    for(int i=0;host.Events16Car(i,out bool on,out _,out var p,out float yaw,out _);i++)
                        if(on)Observe79(base79+i,-201-i,13,p,Direction(yaw),0,0);
                    for(int i=0;host.Events20CarRead(i,out bool live,out _,out _,out _,out _,out var at,out float face,out _);i++)
                        if(live)Observe79(base79+Events16Host.Events16PropMax+i,-301-i,14,at,Direction(face),0,0);
                }
                if(missions13==null)continue;
                for(int k=0;k<missions13.CastCount;k++){
                    var a=missions13Actors[k];
                    if(a!=null&&a.here&&!a.aboard&&a.kind==Activities.Stuff.Vehicle&&a.model!="bicycle"&&k!=missions13LoanActor&&!Coop16Loaned(k))
                        Observe79(jobs+k,-101-k,9,a.at,Direction(a.facing),0,a.steer79.slide79);
                }
                for(int j=0;j<missions13Leaving.Count&&j<32;j++){
                    var a=missions13Leaving[j];
                    if(a.kind==Activities.Stuff.Vehicle)
                        Observe79(jobs+missions13Actors.Length+j,a.GetHashCode(),9,a.at,Direction(a.facing),0,a.steer79.slide79);
                }
            }
        }

        IEnumerator Deadline79(){
            yield return new WaitForSecondsRealtime(450);
            Check79(false,$"timeout frames={frames79} samples={samples79}");
            log79?.Close();log79=null;
            Application.Quit(3);
        }
        IEnumerator Downtown79(){
            var center=new Vector2(-392,1530);
            Road best=null;int index=0;float distance=float.MaxValue;
            foreach(var r in data.roads){
                if(r.type<2||data.controls.direction[r.id]!=0||string.IsNullOrEmpty(r.name))continue;
                for(int k=1;k<r.points.Length;k++){
                    var middle=(r.points[k]+r.points[k-1])*.5f;
                    float d=(middle-center).sqrMagnitude;
                    if(d>=distance||(r.points[k]-r.points[k-1]).sqrMagnitude<20*20)continue;
                    best=r;index=k;distance=d;
                }
            }
            Check79(best!=null,$"downtown segment={index} distance={Mathf.Sqrt(distance):F1}");
            if(best==null)yield break;
            var way=(best.points[index]-best.points[index-1]).normalized;
            var at=(best.points[index]+best.points[index-1])*.5f;
            var eye=at+Life21Right(way)*(HalfRoad(best,index,.5f)+.85f);
            Place(eye-way*3,Heading(way));walking=true;parked=eye-way*350;
            HoldCamera(data.World(eye,1.65f),data.World(at+way*35,1.2f),62);
            yield return Settle(10);
            float start=Valley.Time;
            yield return TownTraffic71(new StreetSample71{name71=best.name,way71=way,center71=at},6);
            Check79(townFailures71==0,$"town71 flow failures={townFailures71} road={best.name}");
            int crashes=0,rejoined=0,pictures=0,shown=0;
            var ids=new int[10];
            float last=start;
            while(crashes<10&&Valley.Time-start<177){
                yield return null;
                Neighbor target=null;
                float near=85*85;
                foreach(var c in traffic){
                    float d=(c.lane-player).sqrMagnitude;
                    if(c.life21!=0||c.crash8!=0||c.duty22!=Duty22.None||c.ride14||c.speed<2||c.curving||
                        d>=near||Array.IndexOf(ids,c.uid)>=0||!town.Resident(Cell(c.lane)))continue;
                    near=d;target=c;
                }
                if(target==null||!Crash8Wake(target))continue;
                int uid=target.uid,slot=target.crash8-1;
                var body=crash8Cars[slot].body;
                // The off-center kick seeds a real loose body, including its spin and recovery.
                ids[crashes++]=uid;
                last=hit79[slot]=Valley.Time;
                var t=body.transform;
                body.AddForceAtPosition(t.right*(crashes%2==0?3:-3),body.worldCenterOfMass+t.forward*1.9f,ForceMode.VelocityChange);
                bool photograph=crashes==1;
                float duration=photograph?12:7;
                while(Valley.Time-last<duration&&target.uid==uid&&traffic.Contains(target)){
                    if(photograph){
                        var point=target.crash8!=0?t.position:data.spans.Position(target.lane,target.deck,0);
                        HoldCamera(point+new Vector3(0,11,-5),point,53);
                        if(pictures<4&&Valley.Time-last>=pictures*2.5f+.25f){
                            yield return Shot("steer79-after-crash-"+(++pictures));
                            var ahead=target.crash8!=0?t.forward:new Vector3(target.Facing.x,0,-target.Facing.y);
                            var centerShot=lens.WorldToViewportPoint(point);
                            var noseShot=lens.WorldToViewportPoint(point+ahead*BodyLength(target)*.45f);
                            var separation79=((Vector2)(noseShot-centerShot)).magnitude;
                            bool seen=InView71(centerShot)&&InView71(noseShot)&&separation79>.03f;
                            if(seen)shown++;
                            Check79(seen,$"after crash shot={pictures} uid={uid} time={Valley.Time-last:F2} center={centerShot} nose={noseShot} loose={target.crash8}");
                        }
                    }
                    yield return null;
                }
                if(target.uid==uid&&traffic.Contains(target)&&target.crash8==0)rejoined++;
            }
            HoldCamera(data.World(eye,5),data.World(at+way*15,1.2f),62);
            while(Valley.Time-start<360||Valley.Time-last<180)yield return null;
            ReleaseCamera();
            Check79(crashes==10&&rejoined>0&&shown==4,$"downtown={Valley.Time-start:F1}s impacts={crashes} rejoined={rejoined} visibleShots={shown} after={Valley.Time-last:F1}s");
        }
        IEnumerator Chases79(){
            Road road=null;int to=0;float best=0;
            foreach(var r in data.roads){
                if(r.type<2||data.controls.direction[r.id]!=0||data.controls.lanes[r.id]!=2)continue;
                for(int k=1;k<r.points.Length;k++){
                    var middle=(r.points[k]+r.points[k-1])*.5f;
                    float length=Vector2.Distance(r.points[k],r.points[k-1]);
                    if(length<=best||length>600||(middle-new Vector2(0,500)).sqrMagnitude>2500*2500||data.spans.At(middle)!=null)continue;
                    road=r;to=k;best=length;
                }
            }
            Check79(best>=125,$"two-lane straight={best:F1}m");
            if(road==null)yield break;
            var dir=(road.points[to]-road.points[to-1]).normalized;
            var start=road.points[to-1]+dir*15;
            var lane=data.LanePoint(road.id,start,dir);
            Place(lane,Heading(dir));yield return Settle(12);
            Crash8CarsClear();ProbeQuiet();StreetSetStars(0);yield return null;
            crash8Scripted=true;
            StreetSetStars(2);street13Spawn=1e9f;street13Alert=0;
            var origin=lane+dir*22;
            var cop=Collide16Cop(0,origin,dir,false);
            cop.steer79=default;cop.who=Coop29Quarry;
            cop.route[1]=lane;cop.next=1;
            HoldCamera(data.World(origin,15)+new Vector3(0,0,-6),data.World(origin,.6f),59);
            var began=Valley.Time;int shot=0;
            bool reverse=false,exit=false;
            float finish=99,screenDot=1,extent79=0;
            Vector2 first=default;
            while(Valley.Time-began<14&&cop.on){
                yield return null;
                float along=Vector2.Dot(cop.forward,dir);
                extent79=Mathf.Max(extent79,Mathf.Abs(Vector2.Dot(cop.map-start,Life21Right(dir))));
                reverse|=cop.speed<-.1f;
                exit|=reverse&&cop.speed>.1f;
                if(shot==0||shot==1&&reverse||shot==2&&exit||shot==3&&along<-.90f||shot<4&&Valley.Time-began>10+shot){
                    yield return Shot("steer79-police-uturn-"+(++shot));
                    var center=lens.WorldToViewportPoint(cop.at);
                    var nose=lens.WorldToViewportPoint(cop.at+cop.turn*Vector3.forward*2);
                    var projected=((Vector2)(nose-center)).normalized;
                    if(shot==1)first=projected;
                    screenDot=Vector2.Dot(first,projected);
                    Check79(InView71(center)&&InView71(nose),$"turn shot={shot} time={Valley.Time-began:F2} center={center} nose={nose} speed={cop.speed:F2}");
                }
                if(exit&&along<-.90f&&shot==4){finish=Valley.Time-began;break;}
            }
            ReleaseCamera();
            float width79=HalfRoad(road,to,.5f);
            Check79(finish<=14&&reverse&&exit&&shot==4&&screenDot<-.75f&&extent79<=width79,$"turn={finish:F2}s maxOffset={extent79:F2} halfWidth={width79:F2} reverse={reverse} exit={exit} pictures={shot} projectedDot={screenDot:F3}");
            StreetSetStars(0);Street13PoliceClear();
            yield return new WaitForEndOfFrame();
            yield return null;
            foreach(int stars in new[]{2,3,5})for(int foot=0;foot<=1;foot++){
                ProbeMove(lane+dir*40,Heading(dir));walking=foot==1;parked=lane-dir*8;
                // Face down the road before staging a fresh pursuer behind the camera.
                HoldCamera(data.World(lane+dir*34,3),data.World(lane+dir*50,1),60);
                yield return null;
                StreetSetStars(stars);street13Spawn=1e9f;street13Alert=0;
                cop=Collide16Cop(0,lane,dir,false);cop.who=Coop29Quarry;cop.steer79=default;
                yield return null;ReleaseCamera();
                began=Valley.Time;
                while(Valley.Time-began<5){
                    speed=walking?0:10;pace=walking?4:0;
                    player=lastPose=lane+dir*(40+(Valley.Time-began)*(walking?4:10));
                    street13Health=Street13MaxHealth;
                    yield return null;
                }
                Check79(cop.on&&cop.travel>3&&street13Stars==stars,$"stars={stars} foot={foot} travel={cop.travel:F2} gap={(player-cop.map).magnitude:F1}");
                StreetSetStars(0);Street13PoliceClear();yield return null;
            }
            walking=false;ProbeMove(lane,Heading(dir));Rage27Reset();rage27Ready=0;
            var angry=Life21TestCar(road,to,1,start,0,1);
            if(angry!=null){
                while(!Rage27Draw(angry.uid,rage27Serial+1))rage27Serial++;
                Rage27Hit(angry,4,4);
                began=Valley.Time;
                while(Valley.Time-began<7){
                    speed=8;player=lastPose=lane+dir*(28+8*(Valley.Time-began));
                    yield return null;
                }
            }
            Check79(angry!=null&&rage27Car==angry&&angry.traveled>3,$"Rage27 uid={rage27Uid} travel={angry?.traveled:F2}");
            Rage27Reset();ProbeQuiet();ProbeMove(lane,Heading(dir));
            var side=Side15Host.Market15Live;float longest=0;int count=0;
            if(side!=null){
                side.Collide16ProbeRace(this,lane,lane+dir*(best-22));side.Collide16ProbeGo();
                began=Valley.Time;
                float progress=0;
                while(Valley.Time-began<7){
                    // The scripted driver must leave braking room for the grid.
                    float advance=10*ride19Dt;
                    for(int i=0;i<3;i++)if(side.Collide16ProbeRival(i,out var ahead,out _,out _))
                        advance=Mathf.Min(advance,Mathf.Max(0,Vector2.Dot(ahead-lane,dir)-progress-6));
                    progress+=advance;
                    player=lastPose=lane+dir*progress;speed=advance/Mathf.Max(.001f,ride19Dt);
                    yield return null;
                    int active=0;
                    for(int i=0;i<3;i++)if(side.Collide16ProbeRival(i,out var map,out _,out _)){
                        active++;longest=Mathf.Max(longest,Vector2.Dot(map-lane,dir));
                    }
                    count=Mathf.Max(count,active);
                }
                side.Collide16ProbeEnd();
            }
            Check79(count==3&&longest>5,$"race rivals={count} ahead={longest:F1}m");
        }
        // The normal pool can be smaller than the requested worst case.
        void Budget79(){
            const int count=128,runs=64;
            var cars=new Steer79[count];var at=new Vector2[count];var way=new Vector2[count];
            var pace=new float[7];
            for(int i=0;i<count;i++){at[i]=player;way[i]=Vector2.up;}
            for(int group=0;group<2;group++){
                long elapsed=0,bytes=0;
                for(int r=-1;r<runs;r++){
                    long allocated=GC.GetAllocatedBytesForCurrentThread();
                    long mark=System.Diagnostics.Stopwatch.GetTimestamp();
                    if(group==0){
                        for(int i=0;i<count;i++)
                            cars[i].Lane79(ref at[i],ref way[i],at[i]+new Vector2(.05f,.2f),Vector2.up,.2f,i%Cars18.Town,.02f,this);
                    }else{
                        for(int i=0;i<pace.Length;i++)
                            cars[i].Drive79(ref at[i],ref way[i],ref pace[i],at[i]+new Vector2(2,10),16,
                                i<6?Street13PoliceType:Cars18.Sedan,.02f,this);
                    }
                    long ticks=System.Diagnostics.Stopwatch.GetTimestamp()-mark;
                    if(r<0)continue;
                    elapsed+=ticks;bytes+=GC.GetAllocatedBytesForCurrentThread()-allocated;
                }
                double ms=elapsed*1000.0/System.Diagnostics.Stopwatch.Frequency/runs;
                Check79(bytes==0&&ms<(group==0?.15:.25),$"model cars={(group==0?count:pace.Length)} steps={runs} meanMs={ms:F4} allocatedBytes={bytes}");
            }
        }
        IEnumerator SteerProbe79(){
            mute=true;page=0;ProbeOffscreen();
            Valley.RequestWeather(0,true);Valley.RequestHour(17.5f,true);
            float saved=Time.captureDeltaTime;Time.captureDeltaTime=.06f;
            StartCoroutine(Deadline79());
            Budget79();
            previous79=new Sample79[Collide16Movers+PoolCars+1+missions13Actors.Length+32+Events16Host.Events16PropMax+Events16Host.Events20CarMax];
            worst79=new Worst79[10];hit79=new float[Crash8Slots];ground79=new float[Crash8Slots];
            lastTraffic79=trafficTicks79;lastChase79=chaseTicks79;
            using(log79=new BinaryWriter(new FileStream(Path.Combine(TestFolder,"steer79.bin"),FileMode.Create,FileAccess.Write,FileShare.Read,65536))){
                log79.Write("i32 frame,id,path f32 time,x,y,bearing,speed,yawRate,side,slide,screenX,screenY i32 flags(view,ground,hit,continuous,loose) paths="+string.Join(",",paths79));
                StartCoroutine(ShotGuard(Watch79()));
                yield return Downtown79();
                yield return Chases79();
            }
            log79=null;Time.captureDeltaTime=saved;crash8Scripted=false;
            foreach(var w in worst79)Debug.Log($"PROBE INFO steer79 worst {w.path79} id={w.id79} t={w.time79:F2} ratio={w.ratio79:F3} yaw={w.yaw79:F4} speed={w.speed79:F3} side={w.side79:F3}");
            double ms=1000.0/System.Diagnostics.Stopwatch.Frequency;
            double trafficMs=totalTraffic79*ms/Math.Max(1,trafficFrames79),chaseMs=totalChase79*ms/Math.Max(1,chaseFrames79);
            Check79(trafficFrames79>0&&trafficMs<.15,$"traffic frames={trafficFrames79} meanMs={trafficMs:F4} peakMs={peakTraffic79:F4}");
            Check79(chaseFrames79>0&&chaseMs<.25,$"chase frames={chaseFrames79} meanMs={chaseMs:F4} peakMs={peakChase79:F4}");
            Check79(samples79>0&&visible79>0&&violations79==0,$"frames={frames79} samples={samples79} visible={visible79} violations={violations79} failures={failures79}");
        }
        void TownCheck71(bool ok,string result){
            if(!ok)townFailures71++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} town71 {result}");
        }
        sealed class StreetSample71 {
            internal string name71;
            internal float length71,score71;
            internal Vector2 center71,way71;
            internal int id71;
            internal float half71;
            internal readonly Dictionary<(int lanes,int direction),float> profiles71=new Dictionary<(int,int),float>();
        }
        // Keep the map's separate carriageways and mixed lane counts visible in the report.
        List<StreetSample71> TownRoads71(){
            var names=new Dictionary<string,StreetSample71>();
            foreach(var road in data.roads){
                int lanes=data.controls.lanes[road.id],only=data.controls.direction[road.id];
                if(road.type<2||lanes<(only==0?3:2)||string.IsNullOrEmpty(road.name)||Array.IndexOf(data.spans.buried,road.id)>=0)continue;
                if(!names.TryGetValue(road.name,out var s))names.Add(road.name,s=new StreetSample71{name71=road.name});
                for(int j=1;j<road.points.Length;j++){
                    var span=road.points[j]-road.points[j-1];
                    float len=span.magnitude;
                    if(len<1)continue;
                    s.length71+=len;
                    s.profiles71.TryGetValue((lanes,only),out float meters);
                    s.profiles71[(lanes,only)]=meters+len;
                    float score=Mathf.Min(len,150)+(lanes71[road.id].count71>1?150:0);
                    if(score<=s.score71)continue;
                    s.score71=score;s.id71=road.id;s.half71=WorldData.HalfRoad(road,j,.5f);
                    s.center71=(road.points[j]+road.points[j-1])*.5f;
                    s.way71=span.normalized*(only==0?1:only);
                }
            }
            var roads=new List<StreetSample71>(names.Values);
            roads.Sort((a,b)=>b.length71.CompareTo(a.length71));
            return roads;
        }
        struct CarSample71 {
            internal int uid71;
            internal bool counted71,projected71,crashed71,wrong71,seen71;
            internal Vector2 origin71;
            internal float depth71;
        }
        struct RangeSample71 {
            internal float min71,max71;
            internal int count71;
            internal void Add71(float v){
                min71=count71==0?v:Mathf.Min(min71,v);max71=count71==0?v:Mathf.Max(max71,v);count71++;
            }
        }
        bool InView71(Vector3 v)=>v.z>0&&v.x>.01f&&v.x<.99f&&v.y>.01f&&v.y<.99f;
        IEnumerator TownTraffic71(StreetSample71 site,int number){
            var samples=new CarSample71[PoolCars];
            RangeSample71 speeds=default,gaps=default,offsets=default;
            int own=0,opposing=0,away=0,toward=0,crashes=0,wrong=0,clear=0;
            float stuck=0,began=Valley.Time;
            string reason="";
            bool shot=false;
            while(Valley.Time-began<60){
                yield return null;
                foreach(var c in traffic){
                    int index=Array.IndexOf(carPool,c);
                    if(index<0||(c.lane-site.center71).sqrMagnitude>260*260)continue;
                    var sample=samples[index];
                    var screen=lens.WorldToViewportPoint(data.spans.Position(c.lane,c.deck,.85f));
                    if(c.uid!=sample.uid71)sample=new CarSample71{uid71=c.uid,origin71=c.lane,depth71=screen.z};
                    if(c.crash8!=0&&c.life21==0&&!sample.crashed71){sample.crashed71=true;crashes++;}
                    if(c.stuck>stuck&&c.duty22==Duty22.None&&c.life21==0){stuck=c.stuck;reason=c.waitReason62;}
                    if(!c.curving&&c.crash8==0&&c.speed>1&&c.road.name==site.name71){
                        var moved=c.lane-sample.origin71;
                        float travel=Vector2.Dot(moved,site.way71);
                        if(!sample.wrong71&&data.controls.direction[c.road.id]==-c.step){sample.wrong71=true;wrong++;}
                        if(!sample.counted71&&Mathf.Abs(travel)>2&&Mathf.Abs(Vector2.Dot(c.Facing,site.way71))>.75f){
                            sample.counted71=true;
                            if(travel>0)own++;else opposing++;
                            if(speeds.count71<20){
                                speeds.Add71(c.speed);
                                offsets.Add71(Vector2.Dot(c.lane-c.position,Life21Right(c.forward)));
                                float gap=90;
                                foreach(var lead in traffic){
                                    if(lead==c||lead.deck!=c.deck||Vector2.Dot(lead.forward,c.forward)<.9f)continue;
                                    var delta=lead.lane-c.lane;
                                    float forward=Vector2.Dot(delta,c.forward);
                                    if(forward>0&&Mathf.Abs(Vector2.Dot(delta,Life21Right(c.forward)))<1.7f)
                                        gap=Mathf.Min(gap,forward-.5f*(BodyLength(c)+BodyLength(lead)));
                                }
                                if(gap<90)gaps.Add71(gap);else clear++;
                            }
                        }
                        // Check the motion and the side of the centerline in the held view.
                        if(!sample.projected71&&InView71(screen)&&screen.z<120){
                            if(!sample.seen71){sample.depth71=screen.z;sample.seen71=true;}
                            float dz=screen.z-sample.depth71;
                            var center=lens.WorldToViewportPoint(data.spans.Position(c.position,c.deck,.85f));
                            bool right=data.controls.direction[c.road.id]!=0||(screen.x-center.x)*dz>0;
                            if(right&&Mathf.Abs(dz)>1&&Vector2.Dot(site.way71,c.Facing)*Mathf.Sign(dz)>.8f){
                                sample.projected71=true;
                                if(dz>0)away++;else toward++;
                            }
                        }
                    }else{sample.origin71=c.lane;sample.seen71=false;}
                    samples[index]=sample;
                }
                if(!shot&&(away*toward>0||Valley.Time-began>45)){
                    shot=true;yield return Shot($"town71-road-{number}");
                }
            }
            float ratio=Mathf.Max(own,opposing)/(float)Mathf.Max(1,Mathf.Min(own,opposing));
            TownCheck71(own>0&&opposing>0&&ratio<2.5f&&wrong==0&&away>0&&toward>0,
                $"{site.name71} 60s own={own} opposing={opposing} ratio={ratio:F2} visibleAway={away} visibleToward={toward} wrongWay={wrong}");
            TownCheck71(stuck<35&&crashes==0,$"{site.name71} 60s longestStop={stuck:F1}s wait={reason} unscriptedCrashCars={crashes}");
            if(number<=3)TownCheck71(speeds.count71==20&&speeds.max71-speeds.min71>.5f&&gaps.count71>=2&&gaps.max71-gaps.min71>1&&offsets.max71-offsets.min71>.1f,
                $"{site.name71} cars={speeds.count71} speed={speeds.min71:F2}..{speeds.max71:F2}m/s gaps={gaps.count71} clear90m={clear} {gaps.min71:F2}..{gaps.max71:F2}m offset={offsets.min71:F2}..{offsets.max71:F2}m");
        }
        int TownPops99(Vector2 eye,int[] ids,bool[] seen,bool sample){
            int pops=0;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                int id=f.alive&&!Factions28Member(f)?f.id:0;
                bool visible=id!=0&&(f.map-eye).sqrMagnitude<90*90&&
                    InView71(lens.WorldToViewportPoint(data.World(f.map,f.lift+1)));
                if(sample&&id!=ids[i])pops+=(seen[i]?1:0)+(visible?1:0);
                ids[i]=id;seen[i]=visible;
            }
            return pops;
        }
        IEnumerator TownCrowd71(){
            var places=new[]{new Vector2(-389.5f,1575),new Vector2(-400.5f,1546),new Vector2(-384,1735),new Vector2(-309,1480)};
            var aims=new[]{new Vector2(-392,1507),new Vector2(-434,1537),new Vector2(-346,1676),new Vector2(-330,1532)};
            var names=new[]{"pleasant","amity","common","boltwood"};
            // The first spot was a passage behind the shops. Stand on the street's own sidewalk.
            float near=60*60;
            foreach(var road in data.roads)if(road.name=="North Pleasant Street")for(int j=1;j<road.points.Length;j++){
                var a=road.points[j-1];var d=road.points[j]-a;
                if(d.sqrMagnitude<1)continue;
                float t=Mathf.Clamp01(Vector2.Dot(new Vector2(-389.5f,1545)-a,d)/d.sqrMagnitude);
                float far=(a+d*t-new Vector2(-389.5f,1545)).sqrMagnitude;
                if(far>=near)continue;
                near=far;
                var way=d.normalized;if(way.y>0)way=-way;
                places[0]=a+d*t+Life21Right(way)*(WorldData.HalfRoad(road,j,t)+1.2f);aims[0]=places[0]+way*60;
            }
            var hours=new[]{12.25f,17.5f,21.5f,22f,23f,4f};
            var targets=new[]{110,110,60,60,25,2};
            var ids=new int[FolkCapacity];var seen=new bool[FolkCapacity];
            var labels=new[]{"1215","1730","2130","2200","2300","0400"};
            var timing=new FrameTiming[1];
            for(int k=0;k<places.Length;k++){
                double cpuBefore=0,gpuBefore=0,frameBefore=0;
                int before=0;
                for(int h=-1;h<hours.Length;h++){
                    int index=Mathf.Max(0,h);
                    townBaseline71=h<0;
                    var eye=places[k];
                    HoldCamera(data.World(eye,1.65f),data.World(aims[k],1.35f),62);
                    // Behind the camera, or it films the inside of the head.
                    yield return FolkStand(eye-(aims[k]-eye).normalized*3,Heading(aims[k]-eye),hours[index],0);
                    TownPops99(eye,ids,seen,false);
                    folkCostSum=folkCostPeak=0;folkCostFrames=0;
                    int pops=0;
                    double gpu=0,frame=0;
                    int measured=0,frames=h<=0?90:30;
                    for(int j=0;j<frames;j++){
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;
                        frame+=Time.unscaledDeltaTime*1000;
                        pops+=TownPops99(eye,ids,seen,true);
                        if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].gpuFrameTime>0){
                            gpu+=timing[0].gpuFrameTime;measured++;
                        }
                    }
                    double cpu=folkCostSum/Math.Max(1,folkCostFrames);
                    frame/=frames;gpu/=Math.Max(1,measured);
                    int people=0,visible=0,close=0,mid=0,copies=0;
                    for(int i=0;i<folks.Length;i++){
                        var f=folks[i];
                        if(!f.alive||Factions28Member(f)||(f.map-eye).sqrMagnitude>120*120)continue;
                        people++;
                        if((f.map-player).sqrMagnitude<=30*30)close++;
                        if((f.map-player).sqrMagnitude<=55*55)mid++;
                        for(int j=0;j<i;j++){
                            var g=folks[j];
                            if(g.alive&&!Factions28Member(g)&&g.rig==f.rig&&g.look==f.look&&
                                (g.map-eye).sqrMagnitude<=120*120&&(g.map-f.map).sqrMagnitude<25*25)copies++;
                        }
                        if(InView71(lens.WorldToViewportPoint(data.World(f.map,f.lift+1))))visible++;
                    }
                    if(h<0){ReleaseCamera();cpuBefore=cpu;gpuBefore=gpu;frameBefore=frame;before=people;continue;}
                    if(h==0)TownCheck71(gpuBefore>0&&measured>0&&cpuBefore>0&&cpu>0&&gpu-gpuBefore<=.5,
                        $"{names[k]} noon baseline/current people={before}/{people} frameMs={frameBefore:F3}/{frame:F3} folkCpuMs={cpuBefore:F3}/{cpu:F3} gpuMs={gpuBefore:F3}/{gpu:F3} gpuSamples={measured}");
                    int goal=Mathf.RoundToInt(targets[h]*CrowdScale99);
                    bool density=h==5?people>=1&&people<=2:Mathf.Abs(people-goal)<=Mathf.Max(2,goal*.1f);
                    if(h<2)density&=close>=Mathf.CeilToInt(10*CrowdScale99)&&mid>=Mathf.CeilToInt(25*CrowdScale99)&&
                        visible>0&&folkNearCount+folkDrawnMid+folkDrawnFar>0;
                    TownCheck71(density&&Mathf.Abs(Valley.Hour-hours[h])<.1f,
                        $"{names[k]} hour={Valley.Hour:F2} quality={CrowdQuality71:F2} within120m={people} inView={visible} near30={close} mid55={mid} rigs={folkNearCount} drawnMid={folkDrawnMid} far={folkDrawnFar} target={goal}");
                    TownCheck71(copies==0&&pops==0&&cpu>0&&cpu<=1.3&&folkCostPeak<=2.5,
                        $"{names[k]} hour={Valley.Hour:F2} copies25={copies} pops90={pops} folkCpuMs={cpu:F3} peakMs={folkCostPeak:F3} frames={folkCostFrames}");
                    yield return Shot($"town71-{names[k]}-{labels[h]}");
                    ReleaseCamera();
                }
            }
        }
        IEnumerator TownDeadline71(){
            yield return new WaitForSecondsRealtime(430);
            TownCheck71(false,"wall time limit 430s");
            Application.Quit(3);
        }
        IEnumerator TownProbe71(){
            StartCoroutine(TownDeadline71());
            mute=true;page=0;
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            Valley.RequestWeather(0,true);Valley.RequestHour(17.5f,true);
            yield return Settle(10);
            TownCheck71(Living&&folkReady&&StreetLife,$"systems cars={traffic.Count} people={folkAlive}");
            if(!Living||!folkReady)yield break;
            float saved=Time.captureDeltaTime;
            Time.captureDeltaTime=.05f;
            var roads=TownRoads71();
            int tested=0;
            for(int i=0;i<roads.Count&&(i<10||tested<5);i++){
                var site=roads[i];
                var eye=site.center71+Life21Right(site.way71)*(site.half71+.85f);
                Place(eye-site.way71*3,Heading(site.way71)); // Behind the camera, or it films the inside of the head.
                walking=true;parked=eye-site.way71*350;
                HoldCamera(data.World(eye,1.65f),data.World(site.center71+site.way71*35,1.2f),62);
                int initialOwn=0,initialOpposing=0;
                foreach(var c in traffic)if(c.road.name==site.name71){
                    if(Vector2.Dot(c.forward,site.way71)>0)initialOwn++;else initialOpposing++;
                }
                string mix="";
                foreach(var pair in site.profiles71)mix+=$" {pair.Key.lanes}L/dir{pair.Key.direction}={pair.Value:F0}m";
                Debug.Log($"PROBE INFO town71 rank={i+1} {site.name71} mapped={site.length71:F0}m{mix} sampleRoad={site.id71} at={site.center71} prefillOwn={initialOwn} prefillOpposing={initialOpposing}");
                bool paired=data.controls.direction[site.id71]==0;
                for(int k=0;k<streamCount;k++)if(streamPath[k].twin&&data.roads[streamPath[k].road].name==site.name71)paired=true;
                if(tested<5&&paired){
                    yield return Settle(12);
                    yield return TownTraffic71(site,++tested);
                }
                ReleaseCamera();
            }
            Time.captureDeltaTime=saved;
            TownCheck71(tested==5,$"multiLanePlaces={tested} safetySeconds={tested*60}");
            yield return TownCrowd71();
            TownCheck71(townFailures71==0,$"failures={townFailures71}");
        }
        // Probe only: heap growth and worst time of each part of the step.
        static readonly string[] partNames={"density","retire","spawn","plan","drive","publish"};
        readonly long[] partBytes=new long[6];
        readonly double[] partWorst=new double[6];
        // The same, counting this thread only: other systems' threads do not show.
        readonly long[] partMine=new long[6];
        long markBytes,markTime,markMine;
        int markCollections;
        partial void Mark(int part){
            if(!probing)return;
            long bytes=System.GC.GetTotalMemory(false),time=System.Diagnostics.Stopwatch.GetTimestamp();
            long mine=System.GC.GetAllocatedBytesForCurrentThread();
            partMine[part]+=mine-markMine;markMine=mine;
            partBytes[part]+=System.Math.Max(0,bytes-markBytes);
            partWorst[part]=System.Math.Max(partWorst[part],(time-markTime)*1000.0/System.Diagnostics.Stopwatch.Frequency);
            markBytes=bytes;markTime=time;
        }
        long tickBytes,tickBegan;
        partial void TrafficTimed(){
            if(pairBar440!=null)PrepareCrossing440();
            tickBytes=probing?System.GC.GetTotalMemory(false):0;tickBegan=System.Diagnostics.Stopwatch.GetTimestamp();
            if(probing){markMine=System.GC.GetAllocatedBytesForCurrentThread();markBytes=tickBytes;markTime=tickBegan;markCollections=System.GC.CollectionCount(0);}
        }
        partial void TrafficTimedEnd(){
            double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-tickBegan)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            probeTicks++;probeTickSum+=ms;if(ms>probeTickMax&&probeTicks>60)probeTickMax=ms;
            if(probing){
                probeBytes+=System.Math.Max(0,System.GC.GetTotalMemory(false)-tickBytes);
                if(ms>2)probeSlow++;
                if(ms>10){
                    probeVerySlow++;
                    if(probeVerySlow<=12)Debug.Log($"AMHERST traffic probe slow tick {ms:F1} ms, collections {System.GC.CollectionCount(0)-markCollections}");
                }
            }
        }
        double probeTickSum,probeTickMax;
        long probeTicks,probeBytes,probeSlow,probeVerySlow;
        bool probing;
        IEnumerator LivingTrafficProbe(){
            Require(testing,"traffic probe needs test mode");
            Directory.CreateDirectory(TestFolder);
            mute=true;page=0;
            float saved=Time.captureDeltaTime;
            Time.captureDeltaTime=1f/30;
            yield return Settle(10);
            Require(Living,"living traffic is not running");
            // The second-pass measurements, each run by its own extra flag.
            bool seeing=Valley.Has("-trafficView"),costing=Valley.Has("-trafficCost"),hitting=Valley.Has("-trafficSolid"),counting=Valley.Has("-trafficAlloc");
            if(seeing||costing||hitting||counting){
                if(counting){Place(new Vector2(-398,1500),0);Valley.RequestHour(17.5f,true);yield return Settle(20);ProbeAllocation();}
                if(seeing)yield return ProbeView();
                if(hitting)yield return ProbeSolid();
                if(costing){Time.captureDeltaTime=0;yield return ProbeCost();}
                Time.captureDeltaTime=saved;
                Debug.Log("AMHERST traffic probe finished");
                yield break;
            }
            // Narrow country roads: do two cars get past each other, and do they stay on the pavement?
            if(Valley.Has("-trafficNarrow")){
                yield return ProbeNarrow("harkness",new Vector2(3422.9f,1828.6f),20);
                yield return ProbeNarrow("roosevelt",new Vector2(-2663.4f,-351.5f),20);
                yield return ProbeNarrow("rocky-hill",new Vector2(-1914.5f,1815.2f),20);
                yield return ProbeNarrow("knightly",new Vector2(-3212.6f,-820.3f),20);
                yield return ProbeNarrow("pratt-corner",new Vector2(3404.7f,-3031.5f),20);
                yield return ProbeNarrow("rifle-range",new Vector2(1792.8f,-490),20);
                Time.captureDeltaTime=saved;
                Debug.Log("AMHERST traffic probe finished");
                yield break;
            }
            bool brief=Valley.Has("-probeShort");
            probing=true;
            long counter=GC.GetTotalMemory(false);
            var sample=new byte[100000];
            Debug.Log("AMHERST traffic probe allocation counter saw "+(GC.GetTotalMemory(false)-counter)+" bytes for "+sample.Length);
            counter=GC.GetAllocatedBytesForCurrentThread();
            sample=new byte[100000];
            Debug.Log("AMHERST traffic probe thread counter saw "+(GC.GetAllocatedBytesForCurrentThread()-counter)+" bytes for "+sample.Length);
            yield return ProbeWalker();
            yield return ProbeStops(new Vector2(-905,908),brief?30:70);
            yield return ProbeAt("eastman",new Vector2(-54,-944),17.5f,brief?30:90);
            yield return ProbeAt("downtown",new Vector2(-398,1585),8,brief?30:90);
            yield return ProbeAt("route9",new Vector2(-2941,3571),17,brief?20:60);
            yield return ProbeAt("downtown-noon",new Vector2(-398,1585),12,brief?10:30);
            yield return ProbeAt("downtown-night",new Vector2(-398,1585),3,brief?10:40);
            Time.captureDeltaTime=saved;
            Debug.Log(FormattableString.Invariant($"AMHERST traffic probe cost ticks {probeTicks} mean {probeTickSum/Math.Max(1,probeTicks):F3} ms max {probeTickMax:F3} ms heap growth {probeBytes} bytes, ticks over 2 ms {probeSlow} over 10 ms {probeVerySlow}"));
            for(int i=0;i<partNames.Length;i++)
                Debug.Log(FormattableString.Invariant($"AMHERST traffic probe part {partNames[i]} heap growth {partBytes[i]} bytes this thread {partMine[i]} worst {partWorst[i]:F2} ms"));
            Debug.Log("AMHERST traffic probe finished");
        }
        // Traffic by the width of its road, all within 400 m: how far bodies reach past the pavement, and the air between
        // two cars that meet. Cars that turn at a crossing are left out.
        IEnumerator ProbeNarrow(string name,Vector2 at,int seconds){
            Valley.RequestHour(17,true);Valley.RequestWeather(0,true);
            Place(at,0);yield return Settle(8);
            var over=new float[3];var time=new int[3];var outside=new int[3];var air=new[]{99f,99f,99f};var meets=new HashSet<long>();int hits=0,stuck=0;var words="";
            var side=new List<(Neighbor car,float side,float half,Vector2 way)>();
            for(int f=0;f<seconds*30;f++){
                yield return null;
                side.Clear();
                foreach(var c in traffic){
                    if(c.curving||(c.lane-player).sqrMagnitude>160000)continue;
                    var road=c.road;float best=float.PositiveInfinity,off=0,half=0;Vector2 way=default;
                    for(int j=1;j<road.points.Length;j++){
                        var a=road.points[j-1];var ab=road.points[j]-a;float t=Mathf.Clamp01(Vector2.Dot(c.lane-a,ab)/Mathf.Max(.001f,ab.sqrMagnitude));
                        var d=c.lane-a-t*ab;if(d.sqrMagnitude>=best)continue;
                        best=d.sqrMagnitude;off=d.magnitude;way=ab.normalized;
                        half=road.widths==null?WorldData.HalfWidths[road.type]:.5f*Mathf.Lerp(road.widths[j-1],road.widths[j],t);
                    }
                    side.Add((c,off,half,way));
                    int k=half<2.5f?0:half<3.5f?1:2;float past=off+BodyWidth(c)*.5f-half;
                    time[k]++;if(past>.05f)outside[k]++;
                    if(past>over[k]){over[k]=past;if(k<2)words=FormattableString.Invariant($"{road.name} type {c.type} width {BodyWidth(c):F2} side {off:F2} half {half:F2} at {c.lane.x:F0} {c.lane.y:F0}");}
                    if(c.stuck>25)stuck++;
                }
                for(int i=0;i<side.Count;i++)for(int j=i+1;j<side.Count;j++){
                    var(a,_,h,way)=side[i];var b=side[j].car;
                    if(a.road!=b.road||a.deck!=b.deck||Vector2.Dot(a.forward,b.forward)>-.8f)continue;
                    var rel=b.lane-a.lane;
                    if(Mathf.Abs(Vector2.Dot(rel,way))>(BodyLength(a)+BodyLength(b))*.5f)continue;
                    float gap=Mathf.Abs(rel.x*way.y-rel.y*way.x)-(BodyWidth(a)+BodyWidth(b))*.5f;int k=h<2.5f?0:h<3.5f?1:2;
                    air[k]=Mathf.Min(air[k],gap);if(gap<0)hits++;
                    meets.Add(((long)Mathf.Min(a.uid,b.uid)<<32)|(uint)Mathf.Max(a.uid,b.uid));
                }
            }
            for(int k=0;k<3;k++)if(time[k]>0)Debug.Log(FormattableString.Invariant($"AMHERST traffic narrow {name} {(k==0?"under 5 m":k==1?"5 to 7 m":"wider")}: car pictures {time[k]}, past the pavement {100f*outside[k]/time[k]:F1} % worst {over[k]:F2} m, least air between meeting cars {(air[k]>90?"none met":air[k].ToString("F2",System.Globalization.CultureInfo.InvariantCulture))}"));
            Debug.Log(FormattableString.Invariant($"AMHERST traffic narrow {name} meetings {meets.Count}, pictures with cars inside each other {hits}, stuck {stuck}; worst: {words}"));
        }
        // Many steps inside one frame, so that nothing else on the main thread
        // runs between the two readings. Other threads can still add to them.
        void ProbeAllocation(){
            for(int round=1;round<=4;round++){
                int spawned=spawnedCars,collections=GC.CollectionCount(0);
                long before=GC.GetTotalMemory(false);
                for(int i=0;i<300;i++)TrafficTick(1f/30);
                long grew=GC.GetTotalMemory(false)-before;
                Debug.Log(FormattableString.Invariant($"AMHERST traffic probe allocation round {round} steps 300 heap growth {grew} bytes spawned {spawnedCars-spawned} cars {traffic.Count} collections {GC.CollectionCount(0)-collections}"));
            }
        }
        // Put a person on the road ahead of a moving car, then take them away.
        // The people are published anew every frame, so the test's person goes in with them (FolkPublish).
        IEnumerator ProbeWalker(){
            Valley.RequestHour(12,true);
            yield return Settle(3);
            Place(new Vector2(-398,1500),0);
            walking=true;parked=player+new Vector2(300,300);
            int tried=0,passed=0;
            for(int frame=0;frame<30*90&&tried<6;frame++){
                yield return null;
                Neighbor car=null;
                for(int i=0;i<traffic.Count&&car==null;i++){
                    var c=traffic[i];
                    if(c.speed<6||c.curving||c.planned&&ToNode(c)<50||(c.lane-player).sqrMagnitude<60*60||(c.lane-player).sqrMagnitude>220*220)continue;
                    bool clear=true;
                    for(int j=0;j<traffic.Count;j++){
                        var rel=traffic[j].lane-c.lane;
                        if(j!=i&&rel.sqrMagnitude<45*45&&Vector2.Dot(rel,c.forward)>0){clear=false;break;}
                    }
                    if(clear)car=c;
                }
                if(car==null)continue;
                tried++;
                int slot=traffic.IndexOf(car),uid=car.uid;
                TracePath(car,slot);
                var at=pathPoint[slot*PathSteps+8];
                float from=car.speed;
                probeWalker=new Valley.Walker{map=at,pos=data.World(at),crossing=true};probeWalks=true;
                float closest=float.PositiveInfinity,stoppedAt=-1;
                for(int f=0;f<30*7&&car.uid==uid&&traffic.Contains(car);f++){
                    yield return null;
                    float d=Vector2.Distance(car.lane,at);
                    closest=Mathf.Min(closest,d);
                    if(car.speed<.1f&&stoppedAt<0)stoppedAt=d;
                }
                probeWalks=false;
                for(int f=0;f<30*4;f++)yield return null;
                if(stoppedAt>0&&closest>3&&car.speed>1)passed++;
                Debug.Log(FormattableString.Invariant($"AMHERST traffic probe walker {tried} from {from:F1} m/s placed {Vector2.Distance(at,at-car.forward*24):F0} m ahead stopped at {stoppedAt:F2} m closest {closest:F2} m speed 4 s after leaving {car.speed:F1}"));
                frame+=30*11;
            }
            Debug.Log($"AMHERST traffic probe walker summary stopped-and-restarted {passed} of {tried}");
        }
        // Count how many cars come to rest before entering an all-way stop.
        IEnumerator ProbeStops(Vector2 near,int seconds){
            int node=-1;float best=float.PositiveInfinity;
            for(int i=0;i<roadNodes.Length;i++){
                if(roadNodes[i].legs<4)continue;
                float d=(roadNodes[i].point-near).sqrMagnitude;
                if(d<best){best=d;node=i;}
            }
            var centre=roadNodes[node].point;
            Valley.RequestHour(8,true);
            yield return Settle(3);
            Place(centre+new Vector2(12,12),0);
            walking=true;parked=centre+new Vector2(300,300);
            HoldCamera(data.World(centre+new Vector2(4,28),32),data.World(centre,0),55);
            var lowest=new Dictionary<int,float>();var seenAt=new Dictionary<int,float>();var done=new HashSet<int>();
            int entered=0,rested=0,together=0;
            for(int f=0;f<seconds*30;f++){
                yield return null;
                int inside=0;
                for(int i=0;i<traffic.Count;i++){
                    var c=traffic[i];
                    float d=Vector2.Distance(c.lane,centre);
                    if(d<6)inside++;
                    if(done.Contains(c.uid)||d>30||Vector2.Dot(centre-c.lane,c.forward)<0)continue;
                    if(!seenAt.ContainsKey(c.uid))seenAt[c.uid]=d;
                    if(d>6){
                        lowest[c.uid]=lowest.TryGetValue(c.uid,out var low)?Mathf.Min(low,c.speed):c.speed;
                    }else if(lowest.TryGetValue(c.uid,out var low)){
                        done.Add(c.uid);entered++;if(low<.5f)rested++;
                        else Debug.Log(FormattableString.Invariant($"AMHERST traffic probe rolled through uid {c.uid} lowest {low:F1} first seen {seenAt[c.uid]:F1} m from node, road {c.road.id} curving {c.curving}"));
                    }
                }
                together=Mathf.Max(together,inside);
                if(f==seconds*15){
                    yield return new WaitForEndOfFrame();
                    SaveView("probe-allway.png");
                }
            }
            Debug.Log(FormattableString.Invariant($"AMHERST traffic probe all-way {centre.x:F0} {centre.y:F0} seconds {seconds} entered {entered} came-to-rest-first {rested} most-within-6m {together}"));
            ReleaseCamera();
        }
        IEnumerator ProbeAt(string name,Vector2 junction,float hour,int seconds){
            // Snap to the nearest mapped junction node.
            int node=-1;float best=float.PositiveInfinity;
            for(int i=0;i<roadNodes.Length;i++){
                if(roadNodes[i].legs<3)continue;
                float d=(roadNodes[i].point-junction).sqrMagnitude;
                if(d<best){best=d;node=i;}
            }
            var centre=roadNodes[node].point;
            Valley.RequestHour(hour,true);Valley.RequestWeather(0,true);
            yield return Settle(3);
            var stand=centre+new Vector2(14,16);
            Place(stand,0);
            yield return Settle(8);
            parkFloor=null;parked=centre+new Vector2(300,300);walking=true;cruise=hood=onFootView=false;speed=0;
            HoldCamera(data.World(centre+new Vector2(4,30),38),data.World(centre,0),55);
            yield return null;
            countAt=centre;countRadius=30;
            wentStraight=wentLeft=wentRight=0;
            var last=new Dictionary<int,Vector2>();
            int tight=0,overlapFrames=0,worstOverlap=0,snaps=0,maxCars=0,approaching=0,frames=0;
            float worstGap=float.PositiveInfinity,sumCars=0,sumSpeed=0,sumStopped=0;
            for(int second=1;second<=seconds;second++){
                float gap=float.PositiveInfinity,mean=0;
                int stopped=0,near=0,pairsNow=0;
                for(int f=0;f<30;f++){
                    yield return null;
                    frames++;
                    int pairs=0;
                    for(int i=0;i<traffic.Count;i++){
                        var a=traffic[i];
                        if(last.TryGetValue(a.uid,out var was)&&Vector2.Distance(was,a.lane)>a.speed/30f*1.6f+.12f){
                            snaps++;
                            if(snaps<=8)Debug.Log(FormattableString.Invariant($"AMHERST traffic probe snap {Vector2.Distance(was,a.lane):F2} m speed {a.speed:F1} road {a.road.id} curving {a.curving} at {a.lane.x:F1} {a.lane.y:F1}"));
                        }
                        last[a.uid]=a.lane;
                        for(int j=i+1;j<traffic.Count;j++){
                            var b=traffic[j];
                            if(a.deck!=b.deck)continue;
                            var rel=b.lane-a.lane;
                            if(Overlap(a.lane,a.forward,BodyLength(a),BodyWidth(a),b.lane,b.forward,BodyLength(b),BodyWidth(b)))pairs++;
                            if(Vector2.Dot(a.forward,b.forward)>.9f&&Mathf.Abs(rel.x*a.forward.y-rel.y*a.forward.x)<1.5f&&rel.sqrMagnitude<900){
                                float bumper=Mathf.Abs(Vector2.Dot(rel,a.forward))-(BodyLength(a)+BodyLength(b))*.5f;
                                gap=Mathf.Min(gap,bumper);
                                if(bumper<.8f&&++tight<=4)Debug.Log(FormattableString.Invariant($"AMHERST traffic probe tight {bumper:F2} m side {Mathf.Abs(rel.x*a.forward.y-rel.y*a.forward.x):F2} speeds {a.speed:F1}/{b.speed:F1} roads {a.road.id}/{b.road.id} curving {a.curving}/{b.curving}"));
                            }
                        }
                    }
                    if(pairs>0)overlapFrames++;
                    worstOverlap=Mathf.Max(worstOverlap,pairs);pairsNow=Mathf.Max(pairsNow,pairs);
                    if(Traffic.Approaching(centre,40))approaching++;
                }
                for(int i=0;i<traffic.Count;i++){
                    var c=traffic[i];
                    mean+=c.speed;
                    if(c.speed<.3f)stopped++;
                    if((c.lane-centre).sqrMagnitude<40*40)near++;
                }
                int within=0;
                for(int i=0;i<traffic.Count;i++)if((traffic[i].lane-player).sqrMagnitude<300*300)within++;
                mean/=Mathf.Max(1,traffic.Count);
                maxCars=Mathf.Max(maxCars,traffic.Count);
                sumCars+=within;sumSpeed+=mean;sumStopped+=stopped;
                worstGap=Mathf.Min(worstGap,gap);
                Debug.Log(FormattableString.Invariant($"AMHERST traffic probe {name} t {second} hour {Valley.Hour:F1} cars {traffic.Count} within300 {within} target {trafficTarget} junction40 {near} mingap {(float.IsInfinity(gap)?-1:gap):F2} overlaps {pairsNow} stopped {stopped} mean {mean:F1} straight {wentStraight} left {wentLeft} right {wentRight}"));
                if(second==20||second==seconds){
                    yield return new WaitForEndOfFrame();
                    SaveView("probe-"+name+"-"+second+".png");
                }
                // A car standing for a long time points at a deadlock.
                if(second%15==0)for(int i=0;i<traffic.Count;i++){
                    var c=traffic[i];
                    if(c.stuck>25&&(c.lane-centre).sqrMagnitude<80*80)
                        Debug.Log(FormattableString.Invariant($"AMHERST traffic probe stuck {c.stuck:F0}s uid {c.uid} at {c.lane.x-centre.x:F1} {c.lane.y-centre.y:F1} dir {c.forward.x:F2} {c.forward.y:F2} holding {c.holding} want {c.want} gone {c.gone} curving {c.curving} waits {c.waitReason62} uid {c.waitUid62} move {c.manners22.move} shift {c.manners22.shift:F2} duty {c.duty22} passing {c.manners22.passing}"));
                }
            }
            Debug.Log(FormattableString.Invariant($"AMHERST traffic probe summary {name} node {centre.x:F1} {centre.y:F1} seconds {seconds} within300 mean {sumCars/seconds:F1} max {maxCars} mingap {worstGap:F2} overlapframes {overlapFrames} worstpairs {worstOverlap} snaps {snaps} stopped mean {sumStopped/seconds:F1} speed {sumSpeed/seconds:F1} straight {wentStraight} left {wentLeft} right {wentRight} approachingframes {approaching}/{frames} spawned {spawnedCars} retired {retiredCars}"));
            Debug.Log(FormattableString.Invariant($"AMHERST traffic probe cost after {name}: ticks {probeTicks} mean {probeTickSum/Math.Max(1,probeTicks):F3} ms max {probeTickMax:F3} ms allocated {probeBytes} bytes"));
            ReleaseCamera();
            countRadius=float.PositiveInfinity;
        }
    }
}
#endif
