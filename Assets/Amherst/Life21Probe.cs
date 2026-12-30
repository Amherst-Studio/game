#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    internal sealed class Life21ProbeHost:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Life21Boot(){
            if(!Valley.Testing||!Valley.Has("-life21Probe"))return;
            DontDestroyOnLoad(new GameObject("Life21 probe").AddComponent<Life21ProbeHost>());
        }
        IEnumerator Start(){
            float until=Time.realtimeSinceStartup+120;
            while((!Homecoming.Game||!Homecoming.Game.Side15Alive||Valley.Frame<60)&&Time.realtimeSinceStartup<until)
                yield return null;
            if(!Homecoming.Game||!Homecoming.Game.Side15Alive){
                Debug.LogError("PROBE FAIL Life21 startup");Application.Quit(3);yield break;
            }
            // Run nested iterators here too, so exceptions terminate the player with a useful failure.
            var run=new Stack<IEnumerator>();
            run.Push(Homecoming.Game.Life21Probe());
            until=Time.realtimeSinceStartup+850;
            while(run.Count>0){
                if(Time.realtimeSinceStartup>until){
                    Debug.LogError("PROBE FAIL Life21 run timeout");Application.Quit(3);yield break;
                }
                object wait;
                try{
                    var task=run.Peek();
                    if(!task.MoveNext()){run.Pop();continue;}
                    wait=task.Current;
                    if(wait is IEnumerator child){run.Push(child);continue;}
                }catch(Exception ex){
                    Debug.LogError("PROBE FAIL Life21 "+ex);Application.Quit(3);yield break;
                }
                yield return wait;
            }
        }
    }

    public sealed partial class Homecoming
    {
        sealed class Life21Audit {
            internal int stops128Caps;
            public int failures,samples,slow,turns,heads,offenders,impacts,stages,entered,pictures;   // stages: seen long enough for a picture. entered: every stage of this run.
            public float peakYaw,longest;
            public readonly double[] part=new double[5];
            public int slowNotes,offNotes;
            public double total,hits,foot;
            public readonly long[] previous=new long[6];
            public int frames;
            public readonly int[] ids=new int[FolkCapacity];
            internal readonly int[] fix132PhotoId=new int[FolkCapacity];
            internal readonly Vector3[] fix132BeforeGrip=new Vector3[FolkCapacity];
            public readonly float[] yaw=new float[FolkCapacity],off=new float[FolkCapacity];
            public readonly bool[] near=new bool[FolkCapacity];
            public string path;
            public bool watchers,film,help,swing,words,heardCrash,heardHorn,stood,turned,driver,rejoined;
            public int badHeads;
            public void Check(bool ok,string what){
                if(!ok)failures++;
                Debug.Log((ok?"PROBE PASS Life21 ":"PROBE FAIL Life21 ")+what);
            }
        }
        Life21Audit life21Audit;
        bool Life21InCar(Neighbor c,Vector2 p)=>Mathf.Abs(Vector2.Dot(p-c.lane,Life21Right(c.forward)))<BodyWidth(c)*.5f&&
            Mathf.Abs(Vector2.Dot(p-c.lane,c.forward))<BodyLength(c)*.5f;
        // The sidewalk replay and the soak run only when named.
        static string[] Life21Parts35(){
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-life21Only");
            if(at<0)at=Array.IndexOf(args,"-life21Part");
            if(at<0)return new[]{"roads","disputes","poses","stops"};
            if(at+1>=args.Length)throw new ArgumentException("Missing -life21Only part");
            var parts=args[at+1].Split(',');
            foreach(var part in parts)
                if(part!="roads"&&part!="disputes"&&part!="poses"&&part!="stops"&&part!="soak"&&part!="sidewalk")
                    throw new ArgumentException("Unknown -life21Only part "+part);
            return parts;
        }
        // The widening of the streets moved many pavements: the nearest one with six clear metres both ways.
        internal bool ProbePavement22(Vector2 near,out Vector2 spot,out float bearing){
            for(float r=0;r<=70;r+=1.5f)for(int k=0;k<(r==0?1:24);k++){
                var p=near+Direction(k*Mathf.PI/12)*r;
                if(folkWalks.Kind(p)!=FolkWalks.Walk||!StreetClear(p)||town.InBuilding(p))continue;
                for(int n=0;n<24;n++){
                    float a=n*Mathf.PI/24;var dir=Direction(a);
                    // Paved all the way: FolkRun alone also counts driveways and crossings.
                    if(FolkRun(p,-dir,6)<5.5f||!Life21Path(p,p+dir*17))continue;
                    spot=p;bearing=a;
                    Debug.Log($"PROBE INFO pavement {p.x:F1},{p.y:F1} bearing {a*Mathf.Rad2Deg:F0}, {r:F1} m from {near.x:F1},{near.y:F1} (in a building: {town.InBuilding(near)}, walk kind {folkWalks.Kind(near)})");
                    return true;
                }
            }
            spot=near;bearing=0;return false;
        }
        static float Stops126OffWalk(float prior,bool same,bool stopped,float dt)=>
            stopped?(same?prior:0)+dt:0;
        void Life21Sample(bool impact){
            var a=life21Audit;
            // A clears its counters every two seconds, before the late pose pass.
            double ms=0;
            for(int i=0;i<6;i++){
                double cost=(life21Costs[i]-a.previous[i])*1000.0/Stopwatch.Frequency;
                if(life21Frames==0&&a.frames>0)cost+=life21Average[i]*(a.frames+1);
                a.previous[i]=life21Costs[i];
                if(i==5)a.foot+=cost;else{ms+=cost;a.part[i]=cost;}
            }
            a.frames=life21Frames;
            if(impact){a.impacts++;a.hits+=ms;}
            else{
                a.samples++;a.total+=ms;
                if(ms>=.4){
                    a.slow++;
                    if(a.slowNotes++<25)Debug.Log(FormattableString.Invariant($"PROBE INFO slow {ms:F2} ms: director {a.part[0]:F2} cars {a.part[1]:F2} disputes {a.part[2]:F2} heads {a.part[3]:F2} crowd {a.part[4]:F2}, stage {life21Stage}, frame {Time.frameCount}"));
                }
            }
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                bool same=f.alive&&f.id==a.ids[i];
                bool near=f.alive&&f.near>=0&&f.rag==null;
                if(near&&(!(Mathf.Abs(f.life21Yaw)<=55.01f)||!(Mathf.Abs(f.life21Pitch)<=8.01f)))a.badHeads++;
                if(same&&near&&a.near[i]&&ride19Dt<=.0168f){
                    float change=Mathf.Abs(f.life21Yaw-a.yaw[i]);
                    a.peakYaw=Mathf.Max(a.peakYaw,change);a.heads++;
                    if(change>.1f)a.turns++;
                }
                a.ids[i]=f.alive?f.id:0;a.near[i]=near;a.yaw[i]=f.life21Yaw;
                // A photo stand-in owns this slot only until the crowd recycles it.
                bool photo=a.fix132PhotoId[i]!=0&&a.fix132PhotoId[i]==f.id;
                bool stopped=f.alive&&!photo&&f.vel.sqrMagnitude<.04f&&folkWalks.Kind(f.map)!=FolkWalks.Walk;
                if(stopped)for(int j=0;j<Valley.WalkerCount&&j<Valley.Walkers.Length;j++){
                    ref var published=ref Valley.Walkers[j];
                    if(published.crossing&&(published.map-f.map).sqrMagnitude<.01f){stopped=false;break;}
                }
                a.off[i]=Stops126OffWalk(a.off[i],same,stopped,ride19Dt);
                a.longest=Mathf.Max(a.longest,a.off[i]);
                if(a.off[i]>10&&a.off[i]-ride19Dt<=10){
                    a.offenders++;
                    Debug.Log($"PROBE INFO Life21 stood off Walk at {f.map} life {f.life21} stage {life21Stage} state {f.state} goal {f.goal}");
                    if(a.offNotes++<25)Debug.Log(FormattableString.Invariant($"PROBE INFO stands off the walk: id {f.id} at {f.map.x:F1},{f.map.y:F1} kind {folkWalks.Kind(f.map)} state {f.state} act {f.act} life {f.life21} road {f.life21Road} pose {f.life21Pose} rag {f.rag!=null}, on the road {FolkOnRoad(f.map)}, {Vector2.Distance(f.map,player):F0} m from the player"));
                }
            }
        }
        void Life21MeterStart(){
            var a=life21Audit;
            Array.Copy(life21Costs,a.previous,6);a.frames=life21Frames;
            Array.Clear(a.ids,0,FolkCapacity);
        }
        void Life21Camera(Vector2 centre,Vector2 towards,float distance=7.5f){
            if(towards.sqrMagnitude<.5f)towards=Direction(heading);
            var aim=data.World(centre,1.1f);
            HoldCamera(aim+new Vector3(-towards.x*distance,1.15f,towards.y*distance),aim,62);
        }
        IEnumerator Life21Photo(string name){
            var a=life21Audit;
            if(a.path==null)yield break;
            yield return new WaitForEndOfFrame();
            if(!shotCamera||(lens.transform.position-shotEye).sqrMagnitude>.09f)
                a.Check(false,"camera not held for "+name);
            var picture=CaptureView();
            if(!picture){a.Check(false,"empty "+name);yield break;}
            try{
                File.WriteAllBytes(Path.Combine(a.path,"life21-"+name+".png"),picture.EncodeToPNG());
                a.pictures++;
            }finally{Destroy(picture);}
        }
        void Life21TestLane(Neighbor c,Road road,int to,int step,Vector2 centre){
            c.road=road;c.step=step;c.to=to;c.position=centre;c.offset=SideOffset(road);
            PoseCar(c);
        }
        Neighbor Life21TestCar(Road road,int to,int step,Vector2 centre,float velocity,int colour){
            var c=FreeCar();
            if(c==null)return null;
            c.Fresh();c.held=false;c.uid=++carSerial;
            c.type=2;c.color=colour;c.factor=1;c.speed=c.startSpeed=velocity;
            Life21TestLane(c,road,to,step,centre);traffic.Add(c);return c;
        }
        // Only selection is forced. The approach, wake, dent, exit, rejoin and removal
        // run in the ordinary update, including the intervening physics and traffic.
        bool Life21ForceRoad(Road road,int to,bool miss){
            var dir=(road.points[to]-road.points[to-1]).normalized;
            var middle=(road.points[to]+road.points[to-1])*.5f;
            Crash8CarsClear();traffic.Clear();
            var a=Life21TestCar(road,to,1,middle-dir*4,10,2);
            var b=Life21TestCar(road,to,1,middle-dir*16,10,5);
            if(a==null||b==null||!Life21Ground(a.lane)||!Life21Ground(b.lane))return false;
            life21Dir=a.forward;life21At=a.lane+a.forward*(6.25f-BodyLength(a)*.5f);
            life21Near=miss;life21Target=miss?0:6;life21Brake=7;life21Braking=false;
            life21Since=life21Push=0;life21Pushed=false;life21Ticket=-1;life21Quarrel=true;
            life21Cause="phone";life21Age=61;life21Due[1]=life21Due[2]=10000;
            Life21Start(1,life21At,life21Cause);
            for(int i=0;i<2;i++){
                var c=i==0?a:b;c.life21=1;
                life21Pair[i]=new Life21Driver{car=c,uid=c.uid,inside=true,actor=-1};
            }
            Life21Change(Life21Stage.Approach);
            return true;
        }
        void Life21Extras(Vector2 centre,Vector2 dir){
            // Populate both pavements with ordinary walkers. Recruitment is left to C.
            int n=0;
            for(int side=1;side>=-1;side-=2)for(int j=-3;j<=3;j++)for(float r=4.5f;r<=10;r+=.5f){
                var p=centre+dir*(j*2.2f)+Life21Right(dir)*(side*r);
                if(folkWalks.Kind(p)!=FolkWalks.Walk||!StreetRoom(p)||!FolkFree(p,1))continue;
                int slot=FolkSlot();if(slot<0||n>=12)return;
                var f=FolkMake(slot,p,Heading(j>0?-dir:dir));
                f.jogger=false;f.speed=1.25f;n++;break;
            }
        }
        bool Traffic128AtCurb(Neighbor c)=>c.life21==2&&Life21Loose(c) is Crash8Car s&&s.wreck&&
            Life21Rests(c)&&Traffic128CurbRoom(c,out float room)&&room<=.1f&&(Flags22(c)&12)==12;
        string Life21Remaining(){
            if(life21Stage!=Life21Stage.Idle)return life21Stage.ToString();
            foreach(var f in folks)if(f.alive&&(f.life21!=0||f.life21Road||f.life21First!=0||
                f.life21Pose!=Life21Pose.None||f.life21Hurt>0||f.life21Swing>0||f.life21Target!=null))
                return $" person {f.id} scene {f.life21} at {f.map} pose {f.life21Pose}";
            foreach(var c in traffic){
                if(c.life21==0&&Crash8Shell(c)==null)continue;
                // A disabled car stays visible. It must be out of the travel lane with both signals on.
                if(Traffic128AtCurb(c))continue;
                return $" car {c.uid} dent {Crash8Shell(c)!=null} stuck {c.stuck:F1} life {c.life21} near {c.lane}";
            }
            foreach(var a in life21Cast)if(a.scene!=0)return $" actor {a.id} scene {a.scene}";
            foreach(var s in life21Scenes)if(s.ticket!=0)return $" dispute {s.ticket}";
            foreach(var id in life21Falls)if(id!=0)return $" fall {id}";
            foreach(var busy in life21Busy)if(busy)return " director busy";
            return null;
        }
        bool Life21SafeRejoin(Neighbor car,Vector2 last){
            if(Vector2.Distance(car.lane,last)>.5f+car.speed*ride19Dt)return false;
            foreach(var other in traffic)if(other!=car&&other.deck==car.deck&&
                (other.lane-car.lane).sqrMagnitude<64&&Life21Bumpers(car,other)<-.02f)return false;
            return true;
        }
        void Stops129Street(float elapsed,Vector2 origin,Vector2 dir,Stops126Queue queue){
            var right=Life21Right(dir);
            var observer=player-origin;
            var rows=new System.Text.StringBuilder(2048);
            foreach(var c in traffic){
                var rel=c.lane-origin;float along=Vector2.Dot(rel,dir),side=Vector2.Dot(rel,right);
                if(Mathf.Abs(along)>85||Mathf.Abs(side)>10)continue;
                rows.Append(FormattableString.Invariant($"\n   {c.uid} {(Vector2.Dot(c.forward,dir)>0?"with":"against")} along {along:F1} side {side:F1} speed {c.speed:F1} stuck {c.stuck:F1} for '{c.waitReason62}' {c.waitUid62}"));
                rows.Append(FormattableString.Invariant($" past {c.crash8Past} want {c.crash8Want:F1} line {c.crash8Swerve:F1} axles {c.offset86:F1} back {c.crash8Back:F1} holdFor {c.holdFor:F2}"));
                rows.Append(FormattableString.Invariant($" stops128Wait {c.stops128Wait:F2} heldBy {(c.stops128Wait>0?c.stops129HeldBy:0)} lastGapFor {c.stops129Gap} turn {c.stops128Site}/{c.stops128Passes}"));
                rows.Append(FormattableString.Invariant($" request {c.stops127Back:F1} stops128Refused {c.stops128Refused:F2} lastReverse {c.stops129Reverse??"none"}"));
                if(c.stops129Rear>0)rows.Append(" rearCar ").Append(c.stops129Rear);
                if(c.stops129Rear<0)rows.Append(" walkerSlot ").Append(-1-c.stops129Rear);
                rows.Append(FormattableString.Invariant($" tries {c.steer79.tries86} yield {c.manners22.yield89:F1} {c.manners22.move} {c.manners22.shift:F1} body {c.crash8!=0} life {c.life21}"));
                if(c.ride14)rows.Append(FormattableString.Invariant($" ride halt '{halt14}' blocked {block14:F1} retreat {retreat14:F1}"));
            }
            Debug.Log(FormattableString.Invariant($"PROBE INFO street at {elapsed:F1}s stage {life21Stage} for {life21Time:F1}s reached {queue?.reached} passed {queue?.passed} player along {Vector2.Dot(observer,dir):F1} side {Vector2.Dot(observer,right):F1}{rows}"));
        }
        struct Stops126Arrival {
            internal int uid;
            internal float arrival,wait,passed;
        }
        sealed class Stops126Queue {
            readonly Stops126Arrival[] rows=new Stops126Arrival[PoolCars*2];
            internal int reached,passed;
            int stops128Standing,stops128Moving,stops128Visible,stops128Full,stops128Blocker;
            float stops128Blocked,stops128Longest;
            internal bool Stops128Feed(List<Neighbor> cars,Vector2 start,float dt){
                bool occupied=false;
                foreach(var c in cars){
                    if((c.lane-start).sqrMagnitude>=100)continue;
                    occupied=true;
                    if(c.speed>=.3f)continue;
                    stops128Standing++;
                    stops128Blocked+=dt;
                    if(stops128Blocked>stops128Longest){
                        stops128Longest=stops128Blocked;stops128Blocker=c.uid;
                    }
                    return false;
                }
                stops128Blocked=0;
                if(occupied)stops128Moving++;
                return !occupied;
            }
            internal void Stops128Skipped(bool visible){
                if(visible)stops128Visible++;else stops128Full++;
            }
            internal bool Stops128Jam(){
                // Also catch a blocked entrance with no eligible arrivals at all.
                if(stops128Longest>=30)return true;
                for(int i=0;i<reached;i++)if(rows[i].arrival<=30&&rows[i].passed==0)return true;
                return false;
            }
            internal void Sample(Neighbor c,float along,float side,float dot,bool open,float elapsed,float dt){
                int i=0;
                while(i<reached&&rows[i].uid!=c.uid)i++;
                if(i==reached){
                    if(!open||along>=-5||along< -50||Mathf.Abs(side)>2.5f||dot<.8f||c.deck!=null||
                       c.gone||c.curving||c.held||c.crash8!=0||c.life21!=0||c.ride14||c.duty22!=Duty22.None||
                       c.manners22.move!=Move22.Lane||c.pull22!=0||c.recover79>0)return;
                    rows[reached++]=new Stops126Arrival{uid=c.uid,arrival=elapsed};
                }
                ref var row=ref rows[i];
                if(row.passed>0||c.gone||c.crash8!=0||c.life21!=0)return;
                if(c.speed<.3f)row.wait+=dt;
                if(along>6&&dot>.8f){row.passed=elapsed;passed++;}
            }
            internal void Report(bool controlled){
                Debug.Log($"PROBE INFO Life21 queue controlled={controlled} reached={reached} passed={passed}");
                Debug.Log($"PROBE INFO Life21 skipped feed frames standing={stops128Standing} moving={stops128Moving} visible={stops128Visible} pool={stops128Full} longest={stops128Longest:F2}s blocker={stops128Blocker}");
                for(int i=0;i<reached;i++){
                    ref var row=ref rows[i];
                    Debug.Log(FormattableString.Invariant($"PROBE INFO Life21 car {row.uid} arrived={row.arrival:F2}s waited={row.wait:F2}s passed={row.passed>0}"));
                }
            }
        }
        IEnumerator Life21RoadRun(Road road,int to,bool miss,int run,bool controlled=false){
            var audit=life21Audit;
            Vector2 middle=(road.points[to-1]+road.points[to])*.5f,dir=(road.points[to]-road.points[to-1]).normalized;
            var right=Life21Right(dir);
            // The cross street at the upstream end must stay open to turning cars.
            ReleaseCamera();Place(run==0?middle-right*32:middle-dir*45-right*4,Heading(dir));
            walking=(run&1)!=0;
            if(walking)ParkAside(player-dir*18,dir);
            Life21Camera(middle,right);
            for(int i=0;i<180&&(i<22||town.Queued>0);i++)yield return null;
            // The game calls an accident off beside a town event: that is not what these runs are about.
            Events16Host.Live?.Events16ProbeHush();
            // A live incident has priority over the staged approach, including after a jump.
            // An unattended street event may take 115 game seconds to clear.
            float until=Time.time+120;
            while(Life21Gate(out _)==Life21Stop.EndNow||Life21Ride||Life21Event(middle)||
                  rideCar14!=null&&(rideCar14.lane-middle).sqrMagnitude<80*80){
                if(Time.time>=until){
                    Life21Gate(out var reason);
                    audit.Check(false,$"road {road.id} busy: {reason}, ride {Life21Ride}, event {Life21Event(middle)}");
                    yield break;
                }
                yield return null;
            }
            if(!Life21ForceRoad(road,to,miss)){audit.Check(false,"road fixture "+road.id);yield break;}
            Life21Camera(life21At,right);
            var front=life21Pair[0];var rear=life21Pair[1];
            if(controlled){
                // Keep all five behind the braking pair on the same straight, even on an 80 m link.
                float spacing=Mathf.Min(8,((middle-road.points[to-1]).magnitude-22)/4);
                for(int i=0;i<5;i++)if(Life21TestCar(road,to,1,middle-dir*(21+i*spacing),0,3)==null)
                    audit.Check(false,"controlled queue missing car "+i);
                if(Life21TestCar(road,to-1,-1,middle+dir*33,7,3)==null)audit.Check(false,"missing opposing car");
            }
            Life21Extras(life21At,dir);
            var beforeA=front.car.lane;var beforeB=rear.car.lane;
            bool hit=false,stopped=false,awake=false,sleep=false,safe=true,contact=false,rejoin=true;
            float travel=0,minGap=float.MaxValue,closing=0,elapsed=0,stuck=0,nose=0,maxNose=0;
            int down=Rag10Count(),horns=solidHorns;
            bool opposite=false;
            var queue=run==0&&!miss?new Stops126Queue():null;
            int[] drivers=new int[2];
            int[] slots={-1,-1};
            var covered=new bool[2];
            var lastCar=new[]{front.car.lane,rear.car.lane};
            bool[] present={true,true},rejoined={false,false};
            float feed=2;int shown=0,stops129Next=1;
            Life21MeterStart();
            int caps=audit.stops128Caps;
            // Sample the deadline before a later cleanup can erase a hang.
            while(elapsed<(miss?7:run==0?150:101)&&Life21On){
                var prior=life21Stage;
                yield return null;
                elapsed+=ride19Dt;
                Life21Sample(prior==Life21Stage.Hit||life21Stage==Life21Stage.Hit);
                bool va=Life21Valid(front.car,front.uid),vb=Life21Valid(rear.car,rear.uid);
                if(va&&vb){
                    float gap=Life21Bumpers(front.car,rear.car);
                    minGap=Mathf.Min(minGap,gap);
                    contact|=gap<=0||front.car.crash8!=0||rear.car.crash8!=0;
                }
                if(life21Stage==Life21Stage.Miss)stopped=true;
                if(stopped&&vb&&rear.car.hornIn>0)foreach(var f in folks)
                    if(f.alive&&f.life21Attention.noise>0&&(f.life21Attention.sound-rear.car.lane).sqrMagnitude<.01f)
                        audit.heardHorn=true;
                if(!hit&&life21Stage==Life21Stage.Hit){
                    hit=true;closing=life21Closing;beforeA=front.car.lane;beforeB=rear.car.lane;
                    awake=va&&vb&&Life21Loose(front.car)!=null&&Life21Loose(rear.car)!=null;
                    foreach(var f in folks)if(f.alive&&f.life21Attention.noise>=2.8f&&
                        (f.life21Attention.sound-life21At).sqrMagnitude<.01f)audit.heardCrash=true;
                }
                if(hit)for(int j=0;j<2;j++){
                    var original=j==0?front:rear;
                    bool valid=j==0?va:vb;
                    if(present[j]&&!valid)safe&=Life21Hidden(lastCar[j]);
                    present[j]=valid;
                    if(valid)lastCar[j]=original.car.lane;
                    if(slots[j]>=0){
                        var old=folks[slots[j]];
                        if(!old.alive||old.id!=drivers[j]){
                            safe&=covered[j];slots[j]=-1;
                        }else if(old.life21!=1)slots[j]=-1;
                    }
                    var d=life21Pair[j];
                    if(d.car==null||!Life21Valid(d.car,d.uid)||!Life21Has(d.actor,out var driver)||driver.life21!=1)continue;
                    if(drivers[j]==0){
                        audit.driver=true;drivers[j]=driver.id;
                        safe&=driver.lift<=-.6f&&Life21InCar(d.car,driver.map);   // starts and ends on the seat, inside the body
                    }else safe&=driver.id==drivers[j];
                    slots[j]=life21Cast[d.actor].slot;
                    covered[j]=driver.lift<=-.55f&&Life21InCar(d.car,driver.map)||Life21Hidden(driver.map);
                }
                if(hit&&life21Since<=5.1f){
                    safe&=va&&vb&&Rag10Count()<=down;
                    if(va)travel=Mathf.Max(travel,Vector2.Distance(beforeA,front.car.lane));
                    if(va&&vb){
                        var x=Life21Loose(front.car);var y=Life21Loose(rear.car);
                        safe&=x!=null&&y!=null&&x.body.position.y>data.Height(front.car.lane)-1&&y.body.position.y>data.Height(rear.car.lane)-1;
                        if(life21Since<=5&&x!=null&&y!=null&&x.body.IsSleeping()&&y.body.IsSleeping())sleep=true;
                    }
                }
                if(prior==Life21Stage.Leave){
                    if(va&&!rejoined[0]&&front.car.crash8==0){rejoined[0]=true;rejoin&=Life21SafeRejoin(front.car,beforeA);}
                    if(vb&&!rejoined[1]&&rear.car.crash8==0){rejoined[1]=true;rejoin&=Life21SafeRejoin(rear.car,beforeB);}
                }
                if(life21Stage==Life21Stage.Leave){
                    if(va)beforeA=front.car.lane;
                    if(vb)beforeB=rear.car.lane;
                }
                if(run==0&&!miss&&stops129Next<=60&&elapsed>=stops129Next){
                    Stops129Street(elapsed,life21At,dir,queue);
                    stops129Next++;
                }
                if(hit&&elapsed<60){
                    // Feed the queue outside the shot. DriveCar still decides when and how to pass.
                    if(run==0&&!controlled&&elapsed>=feed){
                        int step=feed==2?-1:1;
                        Vector2 start=middle-dir*(step*33);
                        if(queue.Stops128Feed(traffic,start,ride19Dt)){
                            if(!Life21Hidden(start))queue.Stops128Skipped(true);
                            else if(traffic.Count>=PoolCars-2||Life21TestCar(road,step>0?to:to-1,step,start,7,3)==null)
                                queue.Stops128Skipped(false);
                            else feed=elapsed+3;
                        }
                    }
                    bool facing=false;
                    for(int k=0;k<carPool.Length;k++){
                        var c=carPool[k];
                        if(c==null||c.uid==front.uid||c.uid==rear.uid||!traffic.Contains(c))continue;
                        var rel=c.lane-life21At;
                        if(rel.sqrMagnitude>3600||Mathf.Abs(Vector2.Dot(rel,right))>5)continue;
                        float dot=Vector2.Dot(c.forward,dir),along=Vector2.Dot(rel,dir);
                        if(dot<-.7f)opposite=true;
                        stuck=Mathf.Max(stuck,c.stuck);
                        queue?.Sample(c,along,Vector2.Dot(rel,right),dot,va&&vb&&front.car.life21!=0&&front.car.crash8!=0&&
                            rear.car.life21!=0&&rear.car.crash8!=0&&c.road==road,elapsed,ride19Dt);
                        if(c.speed>.3f)continue;
                        foreach(var other in traffic)if(other!=c&&other.speed<.3f&&Vector2.Dot(c.forward,other.forward)<-.8f&&
                            Vector2.Dot(other.lane-c.lane,c.forward)>0&&(other.lane-c.lane).sqrMagnitude<64&&
                            Mathf.Abs(Vector2.Dot(other.lane-c.lane,right))<1.8f)facing=true;
                    }
                    nose=facing?nose+ride19Dt:0;maxNose=Mathf.Max(maxNose,nose);
                }
                var stage=life21Stage;
                int bit=1<<(int)stage;
                if(stage!=Life21Stage.Idle&&(audit.stages&bit)==0&&
                    (stage==Life21Stage.Hit||stage==Life21Stage.Leave||life21Time>=(stage==Life21Stage.Out?2:.25f))){
                    audit.stages|=bit;
                    yield return Life21Photo(stage.ToString());
                }
                if(stage==Life21Stage.Out&&run<4){
                    // The way out of the seat, from the driver's side and close.
                    var one=life21Pair[0];
                    if(one.exited&&Life21Has(one.actor,out var climbing)&&shown<4&&life21Cast[one.actor].slid>=shown*.3f+.05f){
                        Life21Camera(climbing.map,right,4.5f);yield return null;elapsed+=ride19Dt;
                        yield return Life21Photo($"door-{run}-{shown++}");
                        Life21Camera(life21At,right);
                    }
                }
                bool first=!audit.film;Vector2 filmSpot=default;
                foreach(var f in folks)if(f.alive&&f.life21==0&&f.life21Attention.watching&&f.gawkWait<=0){
                    audit.stood|=f.gawk>0&&f.vel.sqrMagnitude<.01f;
                    audit.turned|=Vector2.Dot(Direction(f.heading),(f.gawkAt-f.map).normalized)>.95f;
                }
                foreach(var f in folks)if(f.alive&&f.life21==4&&f.pace<.25f){
                    float d=(f.map-life21At).magnitude;
                    if(d>=4.3f&&d<=7.2f&&folkWalks.Kind(f.map)==FolkWalks.Walk)audit.watchers=true;
                    if(f.life21Pose==Life21Pose.Film&&f.act==Doing.Phone){filmSpot=f.map;audit.film=true;}
                    audit.help|=f.life21Pose==Life21Pose.Calm;
                }
                if(first&&audit.film&&audit.path!=null){
                    Life21Camera(filmSpot,(filmSpot-life21At).normalized);
                    yield return null;elapsed+=ride19Dt;
                    yield return Life21Photo("onlookers");
                    Life21Camera(life21At,right);
                }
                if(stage==Life21Stage.Idle&&(miss||!hit||run!=0))break;
            }
            if(miss)audit.Check(stopped&&!contact&&minGap>0&&solidHorns>=horns+2&&life21Stage==Life21Stage.Idle,
                $"near miss {run+1} gap={minGap:F2} horn={solidHorns-horns}");
            else{
                audit.rejoined|=rejoined[0]||rejoined[1];
                audit.Check(hit&&awake&&safe&&sleep&&travel<4&&Mathf.Abs(closing-6)<=1.5f&&rejoin&&life21Stage==Life21Stage.Idle&&caps==audit.stops128Caps,
                    $"crash {run+1} road={road.id} foot={walking} wake={awake} safe={safe} sleep={sleep} move={travel:F2} closing={closing:F2} rejoin={rejoin} stage={life21Stage} after {elapsed:F0}s ways={life21Pair[0].way},{life21Pair[1].way} actors={life21Pair[0].actor},{life21Pair[1].actor}");
                if(run==0){
                    queue.Report(controlled);
                    audit.Check(stuck<=50&&maxNose<=10,$"traffic stuck={stuck:F1} nose={maxNose:F1}");
                    string left=Life21Remaining();
                    bool released=elapsed>=150&&left==null&&caps==audit.stops128Caps;
                    audit.Check(released,"release at 150s"+left);
                    bool jam=queue.Stops128Jam();
                    audit.Check(!jam,$"feed clear and early arrivals passed, reached={queue.reached} passed={queue.passed}");
                    if(queue.reached<5&&!controlled&&!jam&&released){
                        Debug.Log("PROBE INFO Life21 too few arrivals, retrying with five queued cars");
                        yield return Life21RoadRun(road,to,false,run,true);
                    }else if(queue.reached<5)audit.Check(false,$"queue reached={queue.reached}/5 controlled={controlled}");
                    else audit.Check(opposite&&queue.passed>=5,$"traffic reached={queue.reached} passed={queue.passed} opposing={opposite}");
                }
            }
        }
        Neighbor stops126Car;
        bool stops126Paved;
        Vector2 stops126Sample;
        Solid8Shape stops126Post;
        bool Stops126Surface(Vector2 p,Vector2 f,float length,float width){
            stops126Sample=p;
            return stops126Paved&&(stops126Post==null||!Solid8RectHit(stops126Post,p,f,length*.5f+.12f,width*.5f+.11f));
        }
        void Stops128Checks(Road road,int to){
            var savedFront=life21Pair[0];var savedRear=life21Pair[1];
            var at=life21At;var dir=life21Dir;var loose=crash8Cars[0];
            try{
                var c=new Neighbor{type=2,uid=1,stuck=2};
                Life21TestLane(c,road,to,1,(road.points[to-1]+road.points[to])*.5f);
                var start=c.at18=c.lane;var way=c.facing18=c.forward;
                var side=Life21Right(way);float length=BodyLength(c);
                var rear=new Neighbor{type=2,uid=2,life21=1,crash8=1,forward=way,lane=start+way*(length+2)};
                var front=new Neighbor{type=2,uid=3,life21=1,crash8=1,forward=way,lane=rear.lane+way*(length+.1f)};
                var other=new Neighbor{type=2,uid=4,forward=-way,lane=front.lane+way*32-side*3.6f};
                life21Pair[0]=new Life21Driver{car=front,uid=front.uid};
                life21Pair[1]=new Life21Driver{car=rear,uid=rear.uid};
                life21Dir=way;life21At=(front.lane+rear.lane)*.5f;
                crash8Cars[0]=new Crash8Car{wreck=true};
                traffic.Clear();traffic.Add(front);traffic.Add(c);traffic.Add(rear);traffic.Add(other);
                Crash8Round(c);
                Life21Queue(out _);
                bool asked=c.stops127Back>0&&c.stops128Wait>0&&c.holdFor==0;
                c.holdFor=.1f;
                bool held=!Crash8Back(c,.05f)&&c.stops128Refused==0&&c.lane==start;
                c.holdFor=0;
                traffic.Reverse();Crash8Round(c);Life21Queue(out _);
                life21Audit.Check(asked&&held&&Crash8Back(c,.05f)&&Vector2.Dot(start-c.lane,way)>0,
                    "live queue allows backing in either order and preserves the impact hold");

                // Even when the scene ends mid-pass, keep the lane during a second try.
                traffic.Remove(front);rear.life21=2;rear.lane=start+way*(length+7);
                c.stops127Back=0;c.stops127Lead=false;
                bool entered=Stops127Enter(c,rear,length+7,-2.8f);
                c.crash8Back=3;other.stops128Wait=0;
                bool safe=entered;
                for(int n=0;n<60&&c.crash8Back>0;n++){
                    other.stops128Wait-=.05f;
                    safe&=Crash8Back(c,.05f)&&other.stops128Wait>0;
                }
                life21Audit.Check(safe&&c.crash8Back<=0,"opposing lane stays held for a three-meter reverse");
                c.stops127Lead=true;c.stops127Back=4;c.stops128Refused=1;
                c.stops128Wait=.3f;c.stops128Room=3;c.stops128Site=rear.uid;c.stops128Passes=2;
                c.crash8=1;c.life21=1;c.holdFor=.5f;
                c.Stops131ClearPass();
                life21Audit.Check(c.stops127Way==default&&c.stops127Exit==default&&!c.stops127Lead&&c.stops127Back==0&&
                    c.stops128Refused==0&&c.stops128Wait==0&&c.stops128Room==0&&c.stops128Site==0&&c.stops128Passes==0&&
                    c.crash8Past==0&&c.crash8==1&&c.life21==1&&c.holdFor==.5f,
                    "a new impact drops the old pass and keeps the crash and impact hold");
                traffic.Remove(c);
                var van=new Neighbor{type=2,uid=5,lane=start+way*1.5f,forward=way,stuck=2,duty22=Duty22.Mail};
                traffic.Add(van);
                life21Audit.Check(Stops127Enter(van,rear,length+5.5f,-2.8f),"mail van uses the available run-up");
                traffic.Remove(van);
                var next=new Neighbor{type=2,uid=6,lane=start,forward=way,stuck=2};
                other.speed=1;other.stuck=other.stops128Wait=0;
                life21Audit.Check(!Stops127Enter(next,rear,length+7,-2.8f)&&other.stops128Wait==0,
                    "after two passes the oncoming driver keeps the turn while rolling");
                var follower=new Neighbor{type=2,uid=7,forward=-way,lane=rear.lane+way*60-side*3.6f};
                traffic.Add(follower);
                other.lane=rear.lane+way*(length+21)-side*3.6f;
                bool free=!Stops127Enter(next,rear,length+7,-2.8f)&&follower.stops128Wait==0;
                follower.lane=other.lane+way*8;
                traffic.Reverse();
                life21Audit.Check(free&&!Stops127Enter(next,rear,length+7,-2.8f)&&other.stops128Wait==0&&follower.stops128Wait>0,
                    "the next oncoming car approaches the stop line while the first takes its turn");
            }finally{
                life21Pair[0]=savedFront;life21Pair[1]=savedRear;
                life21At=at;life21Dir=dir;crash8Cars[0]=loose;
            }
        }
        void Stops126Checks(Road road,int to){
            // No frame runs with the test bodies in the published lists.
            var cars=traffic.ToArray();var parkedCars=parkedNear.ToArray();
            int count=Valley.WalkerCount;var walker=Valley.Walkers[0];var person=published100[0];
            try{
                traffic.Clear();parkedNear.Clear();Valley.WalkerCount=0;
                var c=stops126Car=new Neighbor{type=2};
                var origin=new Vector2(20,20);var f=Vector2.right;var r=Right22(f);
                float length=BodyLength(c),width=BodyWidth(c);
                void Step(string name,float expected,float request=.25f){
                    c.lane=origin;c.forward=f;c.speed=5;c.braking=false;
                    c.manners22=new Intent22{move=Move22.Pass,shift=1,target=1,offset=r,sample=.22f};
                    stops126Sample=default;
                    float metres=request;
                    Shift22(c,ref metres,.05f);
                    bool ok=Mathf.Abs(metres-expected)<.00001f&&
                        (expected==0?c.braking&&c.speed==0&&c.lane==origin:
                        c.speed==1.4f&&c.lane==origin-r&&stops126Sample==origin+f*expected);
                    life21Audit.Check(ok,$"roadside {name} step={metres:F3} speed={c.speed:F1} sample={stops126Sample}");
                }
                stops126Paved=false;
                Step("invalid ground",0);
                stops126Paved=true;
                Valley.WalkerCount=1;
                Valley.Walkers[0].map=origin+r*(width*.5f+.48f);
                Step("clear squeeze",.07f);
                Step("shorter request",.03f,.03f);
                // Only the short step overlaps this post behind the rear bumper.
                stops126Post=new Solid8Shape{circle=true,c=origin-f*(length*.5f+.05f),r=.05f};
                Step("post at capped step",0);
                stops126Post=null;Valley.WalkerCount=0;
                void Park(Vector2 at)=>parkedNear.Add(new ParkedSlot{map=at,forward=f,length=length,width=width});
                Park(origin+r*(width-.04f));
                Step("same flank",.07f);
                stops126Paved=false;Step("flank off road",0);stops126Paved=true;
                Park(origin+f*(length+.03f));
                Step("second bumper",0);
                parkedNear.Clear();
                Park(origin+r*(width-.24f));
                Step("deep overlap",0);
                parkedNear.Clear();

                Life21TestLane(c,road,to,1,(road.points[to-1]+road.points[to])*.5f);
                c.manners22=default;c.at18=c.lane;c.facing18=c.forward;
                var start=c.position;var lane=c.lane;
                traffic.Add(new Neighbor{type=2,forward=c.forward,lane=lane+c.forward*length});
                void Reverse(string name,bool clear){
                    float left=1;
                    bool moved=Reverse86(c,ref left,.05f,0,1.2f);
                    life21Audit.Check(moved==clear&&(clear?left<1&&c.lane!=lane:
                        left==1&&c.position==start&&c.lane==lane&&c.at18==lane),$"reverse {name} moved={moved} left={left:F2}");
                }
                traffic.Add(new Neighbor{type=2,forward=c.forward,lane=lane-c.forward*(length+.18f)});
                Reverse("car behind",false);
                traffic.RemoveAt(1);Valley.WalkerCount=1;
                Valley.Walkers[0].map=lane-c.forward*(length*.5f+.66f);
                Reverse("person behind",false);
                // The crossing is just outside the forward check.
                var way=c.forward;var side=Life21Right(way);
                var ride=new Neighbor{uid=1192,type=5,ride14=true,forward=way,lane=lane-way*16.1f,stuck=50};
                var wreck=traffic[0];
                wreck.uid=1175;wreck.crash8=1;wreck.life21=2;wreck.lane=ride.lane+way*19.9f;
                c.uid=1176;c.stuck=60;c.speed=0;
                var other=new Neighbor{uid=1211,type=2,forward=-way,lane=ride.lane+way*23.9f-side*3.6f,stuck=3};
                traffic.Add(c);traffic.Add(ride);traffic.Add(other);
                Stops127Enter(c,wreck,Vector2.Dot(wreck.lane-c.lane,way),-2.8f);
                life21Audit.Check(c.stops127Back>9&&ride.crash8Past==0,"wreck queue makes room for the lead car");
                var crossing=new Folk{alive=true,map=ride.lane+way*Mathf.Sqrt(17.7f*17.7f-1.35f*1.35f)+side*1.35f};
                published100[0]=crossing;
                Valley.Walkers[0].map=crossing.map;Valley.Walkers[0].crossing=true;
                Reverse("person beside front corner",false);
                life21Audit.Check(Vector2.Dot(crossing.curb100,side)>.99f,"crossing clears away from the car");
                Valley.WalkerCount=0;
                wreck.lane=lane+way*length;
                Reverse("front bumper only",true);

                // Check priority after the lead car has backed into steering range.
                c.lane=wreck.lane-way*(length+10);
                c.stops127Back=0;
                c.stops127Lead=false;
                Stops127Enter(c,wreck,Vector2.Dot(wreck.lane-c.lane,way),-2.8f);
                life21Audit.Check(other.stops127Back>0&&c.crash8Past==0,"oncoming queue makes room before the first pass");
                // Visit the tail first. It must be free to back up even past the stop line.
                var tail=new Neighbor{type=2,uid=1212,forward=-way,lane=wreck.lane+way*(length+19)-side*3.6f};
                traffic.Insert(0,tail);
                Stops127Enter(c,wreck,length+10,-2.8f);
                life21Audit.Check(tail.stops127Back>0&&tail.holdFor==0,"oncoming request reaches the next car");
                traffic.Remove(tail);
                other.lane=wreck.lane+way*(length+23)-side*3.6f;
                other.speed=9;other.stuck=other.stops127Back=0;
                life21Audit.Check(!Stops127Enter(c,wreck,length+10,-2.8f)&&other.stops128Wait==0,
                    "moving car inside braking distance clears first");
                other.speed=0;
                Stops127Enter(ride,wreck,Vector2.Dot(wreck.lane-ride.lane,way),-2.8f);
                Stops127Enter(c,wreck,Vector2.Dot(wreck.lane-c.lane,way),-2.8f);
                life21Audit.Check(c.stops127Way==way&&c.crash8Past==wreck.uid&&ride.crash8Past==0,
                    "only the lead car passes once the lane clears");
                // The scene can end while the last driver is still out of lane.
                other.stops128Wait=0;wreck.life21=0;wreck.crash8=0;
                c.crash8Swerve=-2.5f;c.crash8Past=0;
                Stops127Protect(c);
                life21Audit.Check(other.stops128Wait>0&&other.holdFor==0,"oncoming lane stays held through rejoin");
                c.crash8Swerve=other.stops128Wait=0;
                Stops127Protect(c);
                life21Audit.Check(other.stops128Wait==0&&c.stops127Way==default,"oncoming lane reopens after rejoin");
                Stops128Checks(road,to);
            }finally{
                stops126Car=null;stops126Post=null;
                traffic.Clear();traffic.AddRange(cars);parkedNear.Clear();parkedNear.AddRange(parkedCars);
                Valley.WalkerCount=count;Valley.Walkers[0]=walker;published100[0]=person;
            }
        }
        IEnumerator Life21Interruptions(Road road,int to){
            var a=life21Audit;
            Vector2 p=road.points[to-1],q=road.points[to],middle=(p+q)*.5f,dir=(q-p).normalized;
            var names=new[]{"teleport","star","event","guest theft","ram","punch","ride","mission"};
            for(int test=0;test<names.Length&&Life21On;test++){
                ReleaseCamera();Place(middle-dir*45-Life21Right(dir)*4,Heading(dir));
                Life21Camera(middle,Life21Right(dir));
                for(int i=0;i<180&&(i<22||town.Queued>0);i++)yield return null;
                if(test==0)Stops126Checks(road,to);
                if(!Life21ForceRoad(road,to,false)){a.Check(false,names[test]+" fixture");continue;}
                bool needDriver=test>=3&&test<=6;
                for(int i=0;i<380&&life21Stage!=Life21Stage.Idle;i++){
                    if(needDriver?life21Pair[0].exited:life21Stage==Life21Stage.Shock)break;
                    yield return null;
                }
                if(needDriver?!life21Pair[0].exited:life21Stage!=Life21Stage.Shock){
                    a.Check(false,names[test]+" did not reach interruption point");continue;
                }
                var front=life21Pair[0];
                var host=Events16Host.Live;
                bool triggered=false;
                switch(test){
                    case 0:
                        ReleaseCamera();Place(middle+dir*50,Heading(-dir));triggered=true;break;
                    case 1:
                        StreetSetStars(1);triggered=Life21Gate(out _)==Life21Stop.EndNow;break;
                    case 2:
                        triggered=host!=null&&host.Events16Begin(this,Events16Host.Events16Bag,life21At,Heading(dir),true)&&Life21Event(life21At);
                        break;
                    case 3:{
                        int before=StreetStars,index=traffic.IndexOf(front.car);
                        if(index<0||!Life21Valid(front.car,front.uid)||!Life21Has(front.actor,out var owner))break;
                        bool solid=Life21Rests(front.car);
                        bool owned=Life21Owner(front.car,true);
                        Coop16RemoveCar(index);
                        triggered=solid&&owned&&StreetStars==before&&Life21Has(front.actor,out var same)&&same==owner;
                        break;
                    }
                    case 4:{
                        var loose=Life21Loose(front.car);
                        if(loose==null)break;
                        loose.body.WakeUp();loose.body.linearVelocity=new Vector3(dir.x,0,-dir.y)*3.4f;
                        triggered=true;break;
                    }
                    case 5:
                        if(Life21Has(front.actor,out var victim)&&victim.rag==null)
                            triggered=Rag10Hit(life21Cast[front.actor].slot,Vector3.up*.6f+Vector3.right*2.2f,3);
                        break;
                    case 6:{
                        // Dispatch directly onto the same road. From here Drive14 and the
                        // normal ride state machine are responsible for every metre.
                        if(!live14||roadsJob14==null||!roadsJob14.IsCompleted||Friends14.All.Count==0)break;
                        roads14=roadsJob14.Result;Caller14(0);
                        var path=Track14.Build(this,roads14,middle-dir*30,
                            new List<Leg14>{new Leg14{road=road.id,to=to,step=1}},middle+dir*34);
                        if(path.Length<55||!ride14.Call())break;
                        ride14.Tick(Ride14Machine.RingFor,default);
                        if(!ride14.Ask(Ride14Machine.Patience))break;
                        while(ride14.Next(out _)){} // replace only pickup and dispatch
                        Enter14(path);
                        int uid=rideCar14.uid;
                        float travel=0;int stops129Next=1;
                        while(ride14.Wanted&&rideCar14!=null&&rideCar14.uid==uid&&travel<60){
                            yield return null;travel+=ride19Dt;
                            if(travel>=stops129Next){Stops129Street(travel,middle,dir,null);stops129Next++;}
                            if(rideCar14!=null&&rideCar14.uid==uid&&Vector2.Dot(rideCar14.lane-middle,dir)>8){
                                triggered=ride14.Wanted&&rideCar14.crash8==0;break;
                            }
                        }
                        if(!triggered){
                            string wrecks="";
                            foreach(var c in traffic)if(c.crash8!=0||c.life21!=0)wrecks+=FormattableString.Invariant($" [{Vector2.Dot(c.lane-middle,dir):F1} along, {Vector2.Dot(c.lane-middle,Life21Right(dir)):F1} right, body {c.crash8!=0}, life {c.life21}]");
                            if(rideCar14!=null)foreach(var c in traffic){
                                var rel=c.lane-rideCar14.lane;
                                float ahead=Vector2.Dot(rel,dir),side=Vector2.Dot(rel,Life21Right(dir));
                                if(c!=rideCar14&&ahead>0&&ahead<25&&Mathf.Abs(side)<4)Debug.Log(FormattableString.Invariant(
                                    $"PROBE INFO ahead of ride: car {c.uid} {ahead:F1} m, {side:F1} right, facing {Vector2.Dot(c.forward,dir):F2}, speed {c.speed:F1}, stuck {c.stuck:F0} s for {c.waitReason62} {c.waitUid62}, body {c.crash8!=0}, life {c.life21}, passing {c.crash8Past}"));
                            }
                            Debug.Log(rideCar14==null?"PROBE INFO ride car gone":FormattableString.Invariant($"PROBE INFO ride car {Vector2.Dot(rideCar14.lane-middle,dir):F1} along, speed {rideCar14.speed:F1}, stuck {rideCar14.stuck:F0} s, halt '{halt14}', passing {rideCar14.crash8Past}, same car {rideCar14.uid==uid}, wanted {ride14.Wanted}; wrecks{wrecks}; want {rideCar14.crash8Want:F2} swerve {rideCar14.crash8Swerve:F2} hold {rideCar14.holdFor:F1} blocked {block14:F0} s: {stuckWhy14} ")+Held16(rideCar14));
                        }
                        a.Check(triggered,$"ride passed crash site without cancellation after {travel:F1}s");
                        break;
                    }
                    case 7:
                        if(missions13!=null)for(int i=0;i<missions13Book.Activities.Length&&!triggered;i++)
                            if(missions13.CanStart(i))triggered=Missions13Begin(i)&&Events16MissionBusy;
                        break;
                }
                float age=0;
                // Watch 5 s, back to the cars 20 s and away 12 s, after up to 8 s lying down.
                while(age<60&&Life21On){
                    yield return null;age+=ride19Dt;
                    if(life21Stage==Life21Stage.Idle){
                        bool busy=false;
                        foreach(var actor in life21Cast)busy|=actor.scene!=0;
                        if(!busy)break;
                    }
                }
                bool clean=life21Stage==Life21Stage.Idle;
                foreach(var f in folks)if(f.alive&&f.life21!=0)clean=false;
                foreach(var c in traffic)if(c.life21==1)clean=false;
                foreach(var actor in life21Cast)if(actor.scene!=0)clean=false;
                a.Check(triggered&&clean,$"{names[test]} triggered={triggered} clean={clean} after {age:F2}s");
                if(test==1)StreetSetStars(0);
                if(test==2&&host!=null)host.Events16Clear("probe");
                if(test==6){run14++;Leave14();ride14.Clear();replanning14=false;}
                if(test==7&&Events16MissionBusy){missions13.Quit();Missions13Drain();}
            }
            yield return Life21Shoved(road,to);
            ReleaseCamera();
        }
        // A car shoved while its driver is out, then somebody standing beside it for longer than the wait used to last.
        string Shove129Direct(Folk f,Vector2 door){
            int steps=Mathf.CeilToInt(Vector2.Distance(f.map,door)/.1f);
            var from=f.map;
            for(int step=1;step<=steps;step++){
                var p=Vector2.Lerp(f.map,door,(float)step/steps);
                if(FolkCarStep(from,p))return $"traffic at {p}";
                if(ParkedAt(p,.24f))return $"parked at {p}";
                if(Shove129Player(from,p,false))return $"player or vehicle at {p}";
                if(town.InBuilding(p))return $"building at {p}";
                if(FolkBumps(from,p,true))return $"prop or barrier at {p}";
                if(FolkBumps(from,p))return $"crosses curb at {p}";
                if(!Life21ClearStep(f,from,p,true))return $"person at {p}";
                from=p;
            }
            return "clear";
        }
        void Shove129Trace(int i){
            var d=life21Pair[i];var c=d.car;
            if(c==null){Debug.Log($"PROBE INFO shoved driver {i} Back {life21Time:F1}s released");return;}
            var s=Life21Loose(c);
            bool route=Life21Route(c),has=Life21Has(d.actor,out var f);
            var a=has?life21Cast[d.actor]:default;
            var dir=c.forward;
            var lane=route?TrafficLane(c,c.position,c.to,out dir):c.lane;
            var delta=s!=null?SolidMap(s.body.position)-lane:default;
            float across=Vector2.Dot(delta,Life21Right(dir)),along=Vector2.Dot(delta,dir);
            float up=s!=null?(s.body.rotation*Vector3.up).y:0;
            var plan=shove129Routes[i];
            string why=d.broken?"broken":Life21Moving(s)?"moving car":!Life21Lane(c,s)?"lane":
                d.inside?"inside":!has?"no actor":f.life21!=1?"released":f.rag!=null?"rag":
                f.flee>0?"flee":f.bump>0?"bump":a.slide>0?"exiting":a.slide<0?Board18Busy?"panel busy":"entering":
                Shove129Held(c)?"both doors blocked":a.moving?a.blocked>.5f?"stalled":"walking":plan.retry>life21Time?"no clear route":
                plan.leg==0?"planning":(a.goal-f.map).sqrMagnitude>.0004f?"blocked leg":"arrived";
            var door=c.lane+Life21Right(c.forward)*((BodyWidth(c)*.5f+.42f)*d.side);
            string direct=has&&a.slide==0?Shove129Direct(f,door):"n/a";
            Debug.Log($"PROBE INFO shoved driver {i} Back {life21Time:F1}s why={why} way={d.way} actor={d.actor} state={f?.state} at={f?.map} goal={a.goal} "+
                $"remaining={(has?Vector2.Distance(f.map,a.goal):-1):F2} door={door} planned={d.door} side={d.side} distance={(has?Vector2.Distance(f.map,door):-1):F2} "+
                $"direct={direct} slide={a.slide}/{a.slid:F2} stalls={a.stalls} blocked={a.blocked:F2} leg={plan.leg} kerb={d.kerb} gate={d.gate} "+
                $"car={c.lane} facing={c.forward} player={Coop29Nearest(c.lane)} Life21Moving={Life21Moving(s)} speed2={s?.body.linearVelocity.sqrMagnitude:F4} "+
                $"Life21Lane={Life21Lane(c,s)} loose={s!=null} route={route} alive={!Wreck31Dead(Wreck31Traffic(c))} damage={s?.damage:F2}<2.5 rests={Life21Rests(c)} "+
                $"absAcross={Mathf.Abs(across):F2}<2.6 along=-5.5<{along:F2}<12 up={up:F3}>0.9");
        }
        IEnumerator Life21Shoved(Road road,int to){
            var a=life21Audit;
            Vector2 p=road.points[to-1],q=road.points[to],middle=(p+q)*.5f,dir=(q-p).normalized,right=Life21Right(dir);
            Place(middle-dir*45-right*4,Heading(dir));
            Life21Camera(middle,right);
            if(rideCar14!=null){traffic.Remove(rideCar14);rideCar14=null;}
            for(int i=0;i<180&&(i<22||town.Queued>0);i++)yield return null;
            if(!Life21ForceRoad(road,to,false)){a.Check(false,"shoved fixture");yield break;}
            StreetSetStars(0);
            // Exited is set when the door opens. Both drivers must be clear of their seats.
            bool outside=false;
            for(int i=0;i<1800&&life21Stage!=Life21Stage.Idle;i++){
                var first=life21Pair[0];var second=life21Pair[1];
                if(first.exited&&second.exited&&Life21Has(first.actor,out _)&&Life21Has(second.actor,out _)&&
                   life21Cast[first.actor].slide==0&&life21Cast[second.actor].slide==0){outside=true;break;}
                yield return null;
            }
            var front=life21Pair[0];
            var loose=front.car==null?null:Life21Loose(front.car);
            if(!outside||loose==null){a.Check(false,"shoved: drivers not out, stage "+life21Stage);yield break;}
            var car=front.car;
            var other=life21Pair[1].car;
            // Neither too badly hurt to drive: that dice roll is not what is tested here.
            for(int i=0;i<2;i++){life21Pair[i].broken=false;var hurt=Life21Loose(life21Pair[i].car);if(hurt!=null)hurt.damage=1;}
            // Away from the side its driver is on: a car shoved into them is another test.
            var away=Life21Has(front.actor,out var who)&&Vector2.Dot(who.map-car.lane,right)>0?-right:right;
            Debug.Log($"PROBE INFO shove road={road.id} front={car.lane} door={front.door} driver={who?.map} away={away} rear={other.lane} parking={parkedNear.Count}");
            loose.body.WakeUp();loose.body.position+=new Vector3(away.x,0,-away.y)*1.6f;
            float age=0;
            while(age<60&&life21Stage!=Life21Stage.Back&&life21Stage!=Life21Stage.Idle){yield return null;age+=ride19Dt;}
            // In front of the front car before anybody is back at the wheel.
            player=car.lane+car.forward*4.3f;speed=0;          // not a teleport: that would take the drivers away
            int nextTrace=0;
            while(age<90&&life21Stage!=Life21Stage.Leave&&life21Stage!=Life21Stage.Idle){
                if(life21Stage==Life21Stage.Back&&life21Time>=nextTrace){
                    Shove129Trace(0);Shove129Trace(1);nextTrace++;
                }
                yield return null;age+=ride19Dt;
            }
            a.Check(life21Stage==Life21Stage.Leave&&life21Pair[0].inside&&life21Pair[1].inside,
                $"shoved: both drivers back in, stage {life21Stage} after {age:F0}s");
            for(age=0;age<18;age+=ride19Dt)yield return null;
            a.Check(life21Stage==Life21Stage.Leave&&car.life21==1&&other.life21==1,
                $"waits for the player: stage {life21Stage} car {car.life21} other {other.life21}");
            player=middle-dir*45-right*4;
            for(age=0;age<60&&life21Stage!=Life21Stage.Idle;age+=ride19Dt)yield return null;
            a.Check(life21Stage==Life21Stage.Idle&&car.life21==0&&other.life21==0&&car.crash8==0&&other.crash8==0,
                $"drives on: stage {life21Stage} after {age:F0}s car {car.life21}/{car.crash8} other {other.life21}/{other.crash8}");
        }
        // Later ambient spawns start at least 40 m away. Put one walker in view
        // and let the normal rig picker decide who gets a skeleton.
        void Life21Listener(){
            FolkCells(FolkEye,true);
            int slot=FolkSlot();
            if(slot<0)return;
            var mid=Cell(player);float best=40*40,bearing=0;Vector2 at=default;
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var cell=folkWalks.Get(mid+new Vector2Int(i,j));
                if(cell==null)continue;
                foreach(var p in cell.spots){
                    float d=(p-player).sqrMagnitude;
                    if(d<16||d>=best||folkWalks.Kind(p)!=FolkWalks.Walk||!StreetRoom(p)||FolkBestRun(p,out float a)<5)continue;
                    best=d;at=p;bearing=a;
                }
            }
            if(best>=40*40)return;
            var listener=FolkMake(slot,at,bearing);
            listener.jogger=false;
            Life21Camera(at,-Direction(bearing),5);
        }
        void Life21ReactionChecks(){
            var a=life21Audit;
            Folk listener=null;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(f.alive&&f.near>=0&&f.rag==null&&f.life21==0&&!f.pinned&&f.flee<=0&&f.bump<=0&&
                   !Life21Claimed(i,f.id)&&f.life21Attention.secondHorn<=life21Age&&f.life21Attention.noise<=2){
                    listener=f;break;
                }
            }
            if(listener==null){a.Check(false,"no near listener");return;}
            var at=listener.map+Life21Right(Direction(listener.heading))*4;
            Life21Noise(at,Life21Sound.Horn);
            ref var mind=ref Life21Mind(listener);
            bool delayed=mind.delay>=.15f&&mind.delay<=.6f&&mind.sound==at&&mind.noise>=1&&mind.noise<=2;
            Life21Noise(at+Vector2.one,Life21Sound.Horn);
            Life21Noise(at-Vector2.one,Life21Sound.Horn);
            a.Check(delayed&&mind.sound==at+Vector2.one,"delayed horn, third within 10s ignored");
            // Exercise the real serializer on a detached guest, without changing the live game role.
            var mirror=new Folk();
            bool bits=true;
            for(int i=0;i<16;i++){
                var source=new Folk{life21Pose=(Life21Pose)i,life21Swing=.2f,life21Hurt=.2f};
                Life21Hear(mirror,Life21Bits(source)|3);
                bits&=mirror.life21Pose==source.life21Pose&&mirror.life21Swing>0&&mirror.life21Hurt>0;
                for(int tick=0;tick<10;tick++)Life21Hear(mirror,Life21Bits(source)|3,.05f);
                bits&=mirror.life21Swing==0&&mirror.life21Hurt==0;
                Life21Hear(mirror,3);
                bits&=mirror.life21==0&&mirror.life21Swing==0&&mirror.life21Hurt==0;
            }
            a.Check(bits,"guest flags round trip and clear");
        }
        // Six places of the town with people, from the retired street life tour.
        static readonly (string name,float x,float z,float tx,float tz)[] life21Places={
            ("downtown",-389.5f,1568,-392,1500),
            ("campus",-998,140,-998,115),
            ("college",-201,2112,-190,2140),
            ("plaza",-2560,3560,-2600,3610),
            ("residential",670,-1040,640,-1040),
            ("lane",-619.5f,1095,-628.5f,1056)};
        IEnumerator Life21Stand((string name,float x,float z,float tx,float tz) place,float hour,int weather){
            Valley.RequestHour(hour,true);Valley.RequestWeather(weather,true);
            page=0;
            var at=new Vector2(place.x,place.z);
            var look=(new Vector2(place.tx,place.tz)-at).normalized;
            ReleaseCamera(); // The walk raster follows the camera, which may still be at the crash.
            Place(at,Heading(look));
            yield return Settle(6);
            walking=true;cruise=hood=onFootView=false;speed=gaze=pitch=0;bodyAngle=heading;
            ParkAside(at-look*30,look);
            Pose(1);
            FolkReset();
            yield return Settle(20);
            // The walk raster comes a slice a frame: a pavement search right now would find none.
            FolkCells(FolkEye,true);
        }
        IEnumerator Life21DisputeRuns(){
            var audit=life21Audit;
            yield return Life21Stand(life21Places[0],12,0);
            if(!ProbePavement22(player,out var pavement,out float bearing)){audit.Check(false,"dispute pavement");yield break;}
            yield return Life21Stand(("pavement",pavement.x,pavement.y,pavement.x+Direction(bearing).x,pavement.y+Direction(bearing).y),12,0);
            var endings=new int[4];
            int complete=0,protectedFalls=0;
            for(int round=0;round<20&&Life21On;round++){
                var ending=(Life21Ending)(round%endings.Length);
                Time.captureDeltaTime=round<4?1f/60:.06f;   // the first of each ending at the speed people play
                int beats=0,blows=0;var beat=Life21Beat.Meet;
                bool began=false;
                for(int n=0;n<24&&!began;n++){
                    life21Age=61;life21Gap=0;life21History=0;life21Due[1]=life21Due[2]=10000;
                    yield return null;
                    Life21DisputeForce((byte)ending,ref began);
                    if(!began)for(int i=0;i<5;i++)yield return null;
                }
                if(!began){audit.Check(false,"no dispute pair for ending "+ending);break;}
                Life21MeterStart();
                var participants=new int[FolkCapacity];
                bool over=false,observed=false,fall=false,run=false,surrender=false,friend=false;
                float age=0;
                while(age<45.1f&&Life21On){
                    yield return null;age+=ride19Dt;Life21Sample(false);
                    int count=0;Vector2 centre=default;
                    bool words=false,fight=false;
                    for(int i=0;i<life21Cast.Length;i++){
                        if(!Life21Has(i,out var f))continue;
                        if(f.life21!=2&&f.life21!=3)continue;
                        participants[life21Cast[i].slot]=f.id;
                        count++;centre+=f.map;
                        fight|=f.life21Swing>0;words|=f.life21Pose==Life21Pose.Speak;
                        friend|=f.life21Pose==Life21Pose.Calm;
                        surrender|=f.life21Pose==Life21Pose.HandsUp;
                    }
                    for(int i=0;i<participants.Length;i++){
                        var person=folks[i];
                        if(participants[i]==0||!person.alive||person.id!=participants[i])continue;
                        if(person.flee>0)run=true;
                        if(fall||person.rag==null)continue;
                        fall=true;
                        if(street13Counted[i]==person.id)protectedFalls++;
                        else audit.Check(false,"fallen fighter unprotected in Street13RunOvers");
                    }
                    if(count==0&&!life21Busy[2]&&!life21Busy[3]){over=true;break;}
                    observed|=count>=2;
                    if(round<4)for(int i=0;i<life21Scenes.Length;i++){
                        var s=life21Scenes[i];
                        if(s.ticket==0||!Life21Own(s.a,out var one)||!Life21Own(s.b,out var two))continue;
                        if(s.beat!=beat){beat=s.beat;beats=0;}
                        bool swing=s.pending&&s.contact&&s.blows>blows;
                        bool due=swing||beats<2&&s.time>(beat==Life21Beat.Shove?.36f:.7f)+beats*1.6f;
                        if(!due)continue;
                        if(swing)blows=s.blows;else beats++;
                        var middle=(one.map+two.map)*.5f;var side=Life21Right((two.map-one.map).normalized);
                        if(town.InBuilding(middle-side*4.2f)||town.InBuilding(middle-side*2))side=-side;
                        string name=$"dispute-{ending}-{beat}-{(swing?"blow"+blows:beats.ToString())}";
                        Life21Camera(middle,side,4.2f);
                        yield return null;age+=ride19Dt;
                        yield return Life21Photo(name);
                        ReleaseCamera();
                        break;
                    }
                    if(count>0&&((words&&!audit.words)||(fight&&!audit.swing))){
                        centre/=count;
                        Life21Camera(centre,(centre-player).normalized);
                        yield return null;age+=ride19Dt;
                        yield return Life21Photo(fight?"fight":"quarrel");
                        if(fight)audit.swing=true;else audit.words=true;
                    }
                }
                ReleaseCamera();
                if(observed&&over&&age<=45.07f){
                    complete++;
                    var seen=fall?Life21Ending.Fall:friend?Life21Ending.Separate:run?Life21Ending.Run:
                        surrender?Life21Ending.Yield:Life21Ending.Natural;
                    if(seen==ending)endings[(int)ending]++;
                    else Debug.Log($"Life21 dispute {round} requested {ending}, observed {seen}");
                }else audit.Check(false,$"dispute {round} actors={observed} over={over} age={age:F2}");
                if(!over)Life21DisputeDrop();
            }
            audit.Check(complete==20&&audit.swing&&audit.words&&Array.TrueForAll(endings,n=>n>=2),
                $"disputes={complete} falls/runs/surrender/friend={string.Join("/",endings)}");
            audit.Check(protectedFalls>=2,"protected falls "+protectedFalls);
        }
        CastRig fix132WristRig;
        Vector3 fix132WristLast;
        float fix132WristPeak;
        string fix132WristStep;
        partial void Fix132BeforeGrip(Folk f,CastRig rig){
            if(life21Audit==null)return;
            int slot=folkPoolUser[f.near];
            if(slot>=0&&life21Audit.fix132PhotoId[slot]==f.id)
                life21Audit.fix132BeforeGrip[slot]=rig.right.wrist.position;
        }
        partial void Fix132WristStep(CastRig rig,string step){
            if(rig!=fix132WristRig)return;
            var point=rig.right.wrist.position;
            float change=Vector3.Distance(point,fix132WristLast);
            if(change>fix132WristPeak){fix132WristPeak=change;fix132WristStep=step;}
            fix132WristLast=point;
        }
        bool Life21PausedWrist(int actor){
            if(!Life21Has(actor,out var f)||f.life21!=4||f.rag!=null||(uint)f.near>=folkPool.Length)return false;
            var rig=folkPool[f.near];
            var wrist=rig.right.wrist;
            var at=data.World(f.map,f.lift+.004f);
            var before=fix132WristLast=wrist.position;
            float grip=Vector3.Distance(before,life21Audit.fix132BeforeGrip[life21Cast[actor].slot]);
            if(grip>=.05f)Debug.Log($"PROBE INFO Life21 rig={f.rig} pose={f.life21Pose} step=StreetWear before pause {100*grip:F2}cm");
            fix132WristRig=rig;fix132WristPeak=0;fix132WristStep=null;
            try{FolkPose(f,at,0);}
            finally{fix132WristRig=null;}
            if(fix132WristPeak>0)
                Debug.Log($"PROBE INFO Life21 paused rig={f.rig} pose={f.life21Pose} step={fix132WristStep} peak={100*fix132WristPeak:F3}cm total={100*Vector3.Distance(before,wrist.position):F3}cm");
            return (wrist.position-before).sqrMagnitude<.0025f;
        }
        IEnumerator Life21PoseRuns(){
            var audit=life21Audit;
            Debug.Log($"PROBE INFO Life21 stationary off Walk before photo cast={audit.offenders}");
            bool clips=true,frames=true;
            var actor=new Folk{life21=4,near=-1};
            for(int k=0;k<16;k++)for(int id=1;id<=6;id++){
                actor.id=id;actor.life21Pose=(Life21Pose)k;actor.life21PoseIn=1;actor.look2=id*.625f;
                actor.act=actor.life21Pose==Life21Pose.Speak?Doing.Talk:actor.life21Pose==Life21Pose.Film?Doing.Phone:Doing.None;
                string clip=Life21Clip(actor);
                foreach(var set in folk9Library.sets){
                    if(k==0){clips&=clip==null;continue;}
                    clips&=clip!=null&&set.clips.TryGetValue(clip,out var expected)&&Folk9Idle(actor,set)==expected;
                }
                int frame=StreetFrame(actor);
                if(actor.life21Pose==Life21Pose.Speak)
                    frames&=clip==(id%2==1?"gestic_talk_neutral_01":"gestic_talk_relaxed_01")&&frame==FolkLooks.FirstTalk+id%3;
                if(actor.life21Pose==Life21Pose.Film)frames&=clip=="cell_phone_textmessage"&&frame==FolkLooks.FirstPhone;
            }
            actor.life21Pose=Life21Pose.Listen;actor.act=Doing.Phone;
            frames&=Life21Clip(actor)=="cell_phone_talk_01"&&StreetFrame(actor)==FolkLooks.FirstPhone;
            foreach(var set in folk9Library.sets){
                if(!set.clips.TryGetValue("hit",out var hit)||!set.clips.ContainsKey(Life21Clip(actor))){clips=false;continue;}
                var layers=new Folk9Pose();
                layers.Add(set["idle_neutral_01"],0,1);
                actor.life21Hurt=.2f;
                Life21Over(actor,set,layers);
                clips&=layers.count==2&&layers.layers[1].clip==hit&&Mathf.Abs(layers.layers[1].weight-.65f)<.001f
                    &&Mathf.Abs(layers.layers[0].weight-.35f)<.001f;
                actor.life21Hurt=0;
                Life21Over(actor,set,layers);
                clips&=layers.count==2;
            }
            audit.Check(clips&&frames,"both clip dictionaries, hit overlay and baked talk, film and call frames");
            // Three full rigs fit even at minimum quality. Set the body before its first assignment.
            yield return Life21Stand(life21Places[0],12,0);
            if(!ProbePavement22(player,out var pavement,out float bearing)){audit.Check(false,"pose pavement");yield break;}
            Vector2 dir=Direction(bearing);
            yield return Life21Stand(("pavement",pavement.x,pavement.y,pavement.x+dir.x,pavement.y+dir.y),12,0);
            Vector2 centre=player+dir*8;
            Life21Camera(centre,dir);
            int stable=0;
            for(int row=0;row<FolkLooks.Rigs;row+=3){
                int[] cast={-1,-1,-1};
                for(int j=0;j<3&&row+j<FolkLooks.Rigs;j++){
                    var p=centre+Life21Right(dir)*((j-1)*1.65f);
                    cast[j]=Life21Make(p,Heading(-dir),4,24);
                    if(!Life21Has(cast[j],out var f)){audit.Check(false,"pose body "+(row+j));continue;}
                    audit.fix132PhotoId[life21Cast[cast[j]].slot]=f.id;
                    FolkChangeBody(f,row+j);f.wear=1<<(int)(j==0?StreetKit.Item.Tote:j==1?StreetKit.Item.Shoulder:StreetKit.Item.Backpack);
                }
                if(row==0){
                    Life21Pose_(cast[0],Life21Pose.Speak);Life21Pose_(cast[1],Life21Pose.Film);
                    int previous=0;
                    foreach(float distance in new[]{20f,50f,80f,50f,20f,7.5f}){
                        Life21Camera(centre,dir,distance);
                        Life21Pose_(cast[2],Life21Pose.Guard);
                        for(int tick=0;tick<14;tick++)yield return null;
                        if(Life21Has(cast[0],out var talk)&&Life21Has(cast[1],out var film)){
                            int frame=StreetFrame(talk);
                            bool tiers=distance<=20?talk.near>=0&&film.near>=0:talk.near<0&&film.near<0;
                            audit.Check(tiers&&frame>=FolkLooks.FirstTalk&&frame<FolkLooks.FirstTalk+3&&
                                StreetFrame(film)==FolkLooks.FirstPhone,$"active talk/film tier at {distance}m");
                        }else audit.Check(false,"lost talk/film pair");
                        if(distance>previous)yield return Life21Photo("talk-film-"+(int)distance+"m");
                        if(distance==80&&Life21Has(cast[2],out var body)){
                            bool guarded=Life21Rig(body,out var rig);
                            float guard=guarded?rig.right.wrist.position.y:0;
                            Life21Pose_(cast[2],Life21Pose.Crouch);
                            for(int tick=0;tick<14;tick++)yield return null;
                            audit.Check(guarded&&Life21Rig(body,out var crouched)&&guard-crouched.right.wrist.position.y>.25f,
                                "guard to crouch wrist travel at 80m");
                            yield return Life21Photo("crouch-80m");
                        }
                        previous=(int)distance;
                    }
                }
                for(int pose=1;pose<=15;pose++){
                    foreach(int i in cast)Life21Pose_(i,(Life21Pose)pose);
                    for(int frame=0;frame<12;frame++)yield return null;
                    foreach(int i in cast)if(i>=0&&Life21PausedWrist(i))stable++;
                    // A menu draws the crowd again, including the tote grip after FolkPose.
                    if(pose==(int)Life21Pose.Guard&&!Coop16Runs){
                        var held=new Vector3[cast.Length];
                        for(int j=0;j<cast.Length;j++)
                            if(Life21Has(cast[j],out var f)&&f.near>=0)held[j]=folkPool[f.near].right.wrist.position;
                        int oldPage=page;
                        try{
                            page=3;
                            for(int n=1;n<=2;n++){
                                yield return null;
                                for(int j=0;j<cast.Length&&row+j<FolkLooks.Rigs;j++){
                                    bool present=Life21Has(cast[j],out var f)&&f.near>=0;
                                    float drift=present?Vector3.Distance(held[j],folkPool[f.near].right.wrist.position):float.PositiveInfinity;
                                    audit.Check(drift<.05f,$"paused rig={row+j} pose=Guard step=FolkLate frame={n} drift={100*drift:F3}cm");
                                }
                            }
                        }finally{page=oldPage;}
                        yield return null;
                    }
                    yield return Life21Photo("bodies-"+row+"-"+(Life21Pose)pose);
                }
                foreach(int i in cast)if(Life21Has(i,out var f)&&f.life21==4)Life21Release(i,f,true);
                Array.Clear(audit.fix132PhotoId,0,FolkCapacity);
            }
            audit.Check(stable==15*FolkLooks.Rigs,$"paused right wrist stable {stable}/{15*FolkLooks.Rigs}");
            ReleaseCamera();
        }
        // Nothing is forced here: twenty minutes of a day in six places, to count what a player would meet.
        IEnumerator Life21Soak(){
            Time.captureDeltaTime=.05f;
            int crashes=0,misses=0,quarrels=0,fights=0,falls=0;
            for(int n=0;n<8&&Life21On;n++){
                var place=life21Places[n%2==0?0:1+n/2%5];
                yield return Life21Stand(place,n<4?12.5f:n<6?17:22.5f,0);
                if(ProbePavement22(player,out var walk,out float bearing)){
                    var dir=Direction(bearing);
                    yield return Life21Stand((place.name,walk.x,walk.y,walk.x+dir.x,walk.y+dir.y),n<4?12.5f:n<6?17:22.5f,0);
                }
                life21Age=61;life21Gap=0;
                var stage=Life21Stage.Idle;var beat=new Life21Beat[2];var ticket=new int[2];
                for(float t=0;t<330&&Life21On;t+=ride19Dt){
                    yield return null;
                    if(stage!=life21Stage){
                        if(life21Stage==Life21Stage.Hit)crashes++;
                        if(life21Stage==Life21Stage.Miss)misses++;
                        Debug.Log($"PROBE INFO soak {place.name} {t:F0} s: crash scene {stage} to {life21Stage}, {life21Cause}, {(life21At-player).magnitude:F0} m away, seen {!Life21Hidden(life21At)}");
                        stage=life21Stage;
                        if(stage is Life21Stage.Shock or Life21Stage.Talk&&!Life21Hidden(life21At))yield return Life21Photo($"soak-{n}-{stage}-{t:F0}");
                    }
                    for(int i=0;i<2;i++){
                        var s=life21Scenes[i];
                        if(s.ticket==ticket[i]&&s.beat==beat[i])continue;
                        if(s.ticket!=0&&s.ticket!=ticket[i])quarrels++;
                        if(s.ticket!=0&&s.beat==Life21Beat.Fight)fights++;
                        if(s.ticket!=0&&s.beat==Life21Beat.End&&s.ending==Life21Ending.Fall)falls++;
                        ticket[i]=s.ticket;beat[i]=s.beat;
                        Debug.Log($"PROBE INFO soak {place.name} {t:F0} s: dispute {s.ticket} {s.cause} {s.beat} {s.ending}");
                        if(s.ticket!=0&&Life21Own(s.a,out var who)&&s.beat is Life21Beat.Words or Life21Beat.Shove or Life21Beat.Fight)
                            yield return Life21Photo($"soak-{n}-{s.beat}-{t:F0}");
                    }
                }
            }
            life21Audit.Check(crashes>0&&misses>0&&quarrels>1&&fights>0,$"soak 44 min: crashes {crashes}, near misses {misses}, quarrels {quarrels}, fights {fights}, falls {falls}");
        }
        IEnumerator Stops128Follower(){
            var at=new Vector2(-137.37f,1494.89f);var goal=new Vector2(-136.92f,1494.73f);
            yield return Life21Stand(("follower",at.x-12,at.y,at.x,at.y),12,0);
            int leader=FolkSlot();
            bool start=leader>=0&&folkWalks.Kind(at)==FolkWalks.None&&!FolkOnRoad(at)&&
                folkWalks.Kind(goal)==FolkWalks.Walk&&FolkFree(at,.7f);
            life21Audit.Check(start,$"follower starts off the walk and road at {at}, goal {goal}, gap={Vector2.Distance(at,goal):F2}m");
            if(!start)yield break;
            // Face along the crossing with room beside the leader for the landing.
            float bearing=Heading(goal-at),beside=1;
            var spot=goal-Life21Right(Direction(bearing));
            if(folkWalks.Kind(spot)!=FolkWalks.Walk||!FolkFree(spot,.7f)){
                beside=-1;spot=goal+Life21Right(Direction(bearing));
            }
            if(folkWalks.Kind(spot)!=FolkWalks.Walk||!FolkFree(spot,.7f)){
                life21Audit.Check(false,"no standing place beside the crossing");yield break;
            }
            var g=FolkMake(leader,spot,bearing);int gid=g.id;
            g.state=FolkState.Standing;g.pace=0;g.clock=20;g.act=Doing.Phone;g.face=spot+Direction(bearing);
            int slot=FolkSlot();
            if(slot<0){FolkRemove(leader);life21Audit.Check(false,"no follower slot");yield break;}
            var f=FolkMake(slot,at,bearing);int id=f.id;
            f.lead=leader;f.leadId=gid;f.beside=beside;f.state=FolkState.Crossing;
            f.goal=goal;f.jogger=false;f.speed=1.25f;f.pace=0;
            life21Sweep=5; // Exercise a full sweep interval before the landing.
            bool stood=true,landed=false,followed=false;
            float elapsed=0,longest=0;
            Life21MeterStart();
            while(elapsed<12&&Life21On){
                yield return null;elapsed+=ride19Dt;
                if(!f.alive||f.id!=id||!g.alive||g.id!=gid)break;
                // The person landing beside the leader may nudge them a little. A quarter meter is still standing.
                stood&=g.state==FolkState.Standing&&g.pace<.2f&&(g.map-spot).sqrMagnitude<.0625f;
                followed|=f.lead==leader&&f.state==FolkState.Walking&&folkWalks.Kind(f.map)==FolkWalks.None;
                Life21Sample(false);
                longest=Mathf.Max(longest,life21Audit.off[slot]);
                landed|=folkWalks.Kind(f.map)==FolkWalks.Walk;
            }
            life21Audit.Check(stood&&followed&&landed&&longest<=10&&elapsed>=12&&f.alive&&f.id==id&&g.alive&&g.id==gid,
                $"sidewalk follower {id} followed={followed} leader stood={stood} landed={landed} longest={longest:F2}s observed={elapsed:F2}s");
            if(f.alive&&f.id==id)FolkRemove(slot);
            if(g.alive&&g.id==gid)FolkRemove(leader);
        }
        IEnumerator Stops126Sidewalk(){
            yield return Stops128Follower();
            var audit=life21Audit;
            var at=new Vector2(-147.33f,1531);var goal=new Vector2(-146.94f,1530.69f);
            yield return Life21Stand(("sidewalk",at.x-12,at.y,at.x,at.y),12,0);
            int slot=FolkSlot();
            if(slot<0||folkWalks.Kind(at)!=FolkWalks.None||!FolkFree(at,.5f)){
                audit.Check(false,$"sidewalk start unavailable at {at}, kind={folkWalks.Kind(at)} slot={slot}");
            }else{
                var f=FolkMake(slot,at,Heading(goal-at));int id=f.id;
                f.goal=goal;f.jogger=false;f.speed=1.25f;f.pace=0;
                float elapsed=0,longest=0;bool landed=false;
                Life21MeterStart();
                while(elapsed<12&&Life21On){
                    yield return null;elapsed+=ride19Dt;
                    if(!f.alive||f.id!=id)break;
                    Life21Sample(false);
                    longest=Mathf.Max(longest,audit.off[slot]);
                    landed|=folkWalks.Kind(f.map)==FolkWalks.Walk;
                }
                audit.Check(landed&&longest<=10&&f.alive&&f.id==id&&elapsed>=12,
                    $"sidewalk walker {id} reached Walk={landed} longest={longest:F2}s observed={elapsed:F2}s");
            }
            var mark=new Vector2(-714.76f,833.51f);
            Road road=null;int to=0;
            foreach(var r in data.roads)if(r.id==594)for(int i=1;i<r.points.Length;i++){
                if(((r.points[i]+r.points[i-1])*.5f-mark).sqrMagnitude>100)continue;
                road=r;to=i;break;
            }
            if(road==null){audit.Check(false,"sidewalk driver road 594 missing");yield break;}
            audit.longest=0;audit.offenders=0;audit.entered=0;
            yield return Life21RoadRun(road,to,false,1);
            // Two cars off their lane are left on the first tick of Back, long before its picture.
            bool back=(audit.entered&(1<<(int)Life21Stage.Back))!=0;
            audit.Check(audit.driver&&back&&audit.offenders==0,
                $"sidewalk driver road 594 emerged={audit.driver} back={back} longest={audit.longest:F2}s violations={audit.offenders}");
        }
        internal IEnumerator Life21Probe(){
            var parts=Life21Parts35();
            bool Life21Part(string name)=>Array.IndexOf(parts,name)>=0;
            var a=life21Audit=new Life21Audit();
            a.path=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")??Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(string.IsNullOrWhiteSpace(a.path)||Valley.Headless)a.path=null;
            else Directory.CreateDirectory(a.path);
            page=0;mute=true;testThrottle=false;Time.captureDeltaTime=1f/60;
            yield return Life21Stand(life21Places[0],12,0);
            int serial=life21Serial, frames=life21Frames;
            life21ProbeQuiet=true;
            try{
                yield return null;
                a.Check(!Life21On&&life21Serial==serial&&life21Frames==frames,"quiet probe skips ticks");
            }finally{life21ProbeQuiet=false;}
            if(!Life21On||!folkReady||!Life21RagReady||!Living||!crash8Built||!StreetLife){
                a.Check(false,"needs -amherstTest -detail, people, traffic and Crash8");Application.Quit(3);yield break;
            }
            int cash=StreetCash,stars=StreetStars;float health=street13Health;
            var market=Market15Host.Live;
            var shares=market==null?null:(int[])market.market15Shares.Clone();
            life21Age=61;life21Due[1]=life21Due[2]=10000;
            if(Life21Part("sidewalk")){
                Time.captureDeltaTime=.06f;
                yield return Stops126Sidewalk();
                if(parts.Length==1){
                    a.Check(Life21On,"no fault shutdown");
                    Debug.Log($"PROBE Life21 finished {a.failures} failures");
                    Application.Quit(a.failures==0?0:3);
                    yield break;
                }
                Time.captureDeltaTime=1f/60;
                yield return Life21Stand(life21Places[0],12,0);
                a=life21Audit=new Life21Audit{path=a.path,failures=a.failures};
            }
            var north=Vector2.down;var west=Vector2.left;
            a.Check(TrafficFirst(true,north,1,false,west,0)&&!TrafficFirst(false,north,0,false,west,1)&&
                TrafficFirst(false,west,1,false,north,0)&&TrafficFirst(false,north,0,false,-north,1)&&
                !TrafficFirst(false,-north,1,false,north,0),"crossing, right, then lower slot");
            Life21Listener();
            for(int i=0;i<30;i++)yield return null;
            Life21ReactionChecks();
            Life21MeterStart();
            for(int i=0;i<360;i++){
                yield return null;Life21Sample(false);
            }
            ReleaseCamera();
            long baseline=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<120;i++){Life21NoticeTick(1f/60);Life21CrowdTick(1f/60);}
            long reactions=GC.GetAllocatedBytesForCurrentThread()-baseline;
            a.Check(reactions==0,$"120 warmed notice and crowd ticks allocated={reactions} bytes");
            for(int i=0;i<15;i++)Life21Tick(1f/60);
            long start=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<120;i++)Life21Tick(1f/60);
            long allocated=GC.GetAllocatedBytesForCurrentThread()-start;
            a.Check(allocated==0,$"120 warmed ambient ticks allocated={allocated} bytes");
            Time.captureDeltaTime=.06f;
            var roads=new Road[3];var ends=new int[3];
            var front=new Neighbor();var rear=new Neighbor();
            for(int n=0;n<3;n++){
                float best=float.PositiveInfinity;
                Vector2 area=new Vector2(life21Places[n].x,life21Places[n].z);
                foreach(var r in data.roads){
                    if(r.type<2||data.controls.direction[r.id]!=0||Array.IndexOf(roads,r)>=0)continue;
                    for(int j=1;j<r.points.Length;j++){
                        var p=r.points[j-1];var q=r.points[j];var mid=(p+q)*.5f;
                        if((p-q).sqrMagnitude<80*80||data.spans.At(mid)!=null)continue;
                        float score=(mid-area).sqrMagnitude+Mathf.Abs(data.Height(p)-data.Height(q))*1000;
                        if(score>=best)continue;
                        var dir=(q-p).normalized;
                        Life21TestLane(front,r,j,1,mid-dir*4);
                        Life21TestLane(rear,r,j,1,mid-dir*16);
                        if(front.deck!=null||rear.deck!=null||!Life21Aligned(front,rear)||
                           !Life21Straight(front)||!Life21Straight(rear))continue;
                        best=score;roads[n]=r;ends[n]=j;
                    }
                }
                if(roads[n]==null)a.Check(false,"missing straight "+n);
            }
            if(Life21Part("soak"))yield return Life21Soak();
            for(int round=0;round<10&&Life21On&&Life21Part("roads");round++){
                int n=round%3;
                if(roads[n]==null)continue;
                yield return Life21RoadRun(roads[n],ends[n],true,round);
                yield return Life21RoadRun(roads[n],ends[n],false,round);
            }
            if(Life21Part("roads")){
            a.Check(a.heardCrash&&a.heardHorn&&a.stood&&a.turned,$"crash source={a.heardCrash} horn source={a.heardHorn} watch={a.stood} turn={a.turned}");
            a.Check(a.driver,"driver emerged under cover");
            a.Check(a.rejoined,"observed and checked a rejoin");
            a.Check(a.watchers&&a.film&&a.help,$"onlookers Walk={a.watchers} filming={a.film} helping={a.help}");
            }
            if(Life21On&&Life21Part("disputes"))yield return Life21DisputeRuns();
            Time.captureDeltaTime=.06f;
            if(Life21On&&Life21Part("poses"))yield return Life21PoseRuns();
            bool unchanged=StreetStars==stars&&StreetCash==cash&&street13Health==health;
            if(shares!=null)for(int i=0;i<shares.Length;i++)unchanged&=market!=null&&shares[i]==market.market15Shares[i];
            a.Check(unchanged,"stars, health, cash and holdings"+(shares==null?" (market absent)":""));
            a.Check(a.turns>0&&a.badHeads==0&&a.peakYaw<=12.001f,$"60 Hz yaw peak={a.peakYaw:F2} moving={a.turns}/{a.heads} limits={a.badHeads}");
            a.Check(a.offenders==0,$"stationary off Walk without crossing longest={a.longest:F2}s violations={a.offenders}");
            a.Check(a.samples>0&&a.total<.25*a.samples&&100*a.slow<=a.samples,
                $"mean={a.total/Math.Max(1,a.samples):F4}ms >=.4ms={a.slow}/{a.samples} hits={a.hits:F3}ms/{a.impacts} foot total={a.foot:F3}ms");
            if(a.path!=null&&Life21Part("roads")){
                int required=0;
                foreach(var stage in new[]{Life21Stage.Approach,Life21Stage.Miss,Life21Stage.Hit,Life21Stage.Shock,
                    Life21Stage.Out,Life21Stage.Look,Life21Stage.Talk,Life21Stage.Back,Life21Stage.Leave})
                    required|=1<<(int)stage;
                a.Check(a.pictures>0&&(a.stages&required)==required,$"{a.pictures} pictures stages=0x{a.stages:X} missing=0x{required&~a.stages:X}");
            }
            if(roads[0]!=null&&Life21On&&Life21Part("stops"))yield return Life21Interruptions(roads[0],ends[0]);
            a.Check(Life21On,"no fault shutdown");
            Debug.Log($"PROBE Life21 finished {a.failures} failures");
            Application.Quit(a.failures==0?0:3);
        }
    }
}
#endif
