using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// -collide16Probe (with -amherstTest -detail): vehicles are set up and driven into each
// other, and what can be seen is measured: who moved, who lost speed, who overlapped.
// "PROBE PASS <what> <numbers>" or "PROBE FAIL <what> <numbers>". The same run with
// -nocollide16 gives the numbers without the system.
namespace Amherst
{
    public sealed partial class Side15Host
    {
        // A race of our own on a straight line, held at the start until told to go.
        internal void Collide16ProbeRace(Homecoming game,Vector2 from,Vector2 to){
            var path=side15RacePath[0];path.Clear();
            int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(from,to)/20));
            for(int i=0;i<=steps;i++)path.Add(Vector2.Lerp(from,to,i/(float)steps));
            side15RaceStart[0]=from;side15RaceHead[0]=WorldData.Heading(to-from);side15RaceNight[0]=false;
            Side15RaceBegin(game,0);
            side15RaceCount=1e6f;
        }
        internal void Collide16ProbeGo(){side15RaceCount=0;}
        internal void Collide16ProbePut(int i,Vector2 map,Vector2 forward){
            var r=side15Rival[i];
            r.map=map;r.forward=forward;r.speed=r.wasSpeed=0;r.done=false;r.gate=1;
        }
        internal void Collide16ProbeEnd(){Side15RaceClear(false);}
    }

    public sealed partial class Homecoming
    {
        sealed class Collide16Pair { public float now,longest,depth;public bool seen;public string from; }
        readonly Dictionary<long,Collide16Pair> collide16Pairs=new Dictionary<long,Collide16Pair>(512);
        struct Collide16Seen { public int id,kind;public Vector2 map,forward;public float length,width;public Overpasses.Deck deck; }
        readonly List<Collide16Seen> collide16Sight=new List<Collide16Seen>(256);
        readonly List<Neighbor> collide16Keep=new List<Neighbor>(4);
        int collide16Fails,collide16Picture;
        static readonly string[] collide16KindName={"player","traffic","police","rival","parked"};

        internal void Collide16BeginProbe(){
            StopAllCoroutines();          // the stock drive test would end the run
            StartCoroutine(Collide16Probe());
        }
        void Collide16Line(bool pass,string what,string numbers){
            if(!pass)collide16Fails++;
            Debug.Log((pass?"PROBE PASS ":"PROBE FAIL ")+what+" "+numbers);
        }
        void Collide16Shot(string name){
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/"+(collide16Picture++)+"-"+name+".png");
        }
        void Collide16Look(Vector2 at,Vector2 along){
            var side=new Vector2(-along.y,along.x);
            HoldCamera(data.World(at-along*9+side*7,4.6f),data.World(at,.7f),52);
        }

        // ---- what is on the road, gathered by the probe itself ----
        void Collide16Gather(){
            var list=collide16Sight;list.Clear();
            SolidShell();
            list.Add(new Collide16Seen{id=1,kind=0,map=shellMap,forward=shellForward,length=shellLength,width=shellWidth,deck=walking?parkFloor:floor});
            foreach(var c in traffic){
                var f=c.forward;
                list.Add(new Collide16Seen{id=100000+c.uid,kind=1,map=c.lane,forward=f,length=BodyLength(c),width=BodyWidth(c),deck=c.deck});
            }
            for(int i=0;i<Street13CopCount;i++){
                var c=street13Cops[i];
                if(c!=null&&c.on)list.Add(new Collide16Seen{id=10+i,kind=2,map=c.map,forward=c.forward,length=Collide16CopLength,width=Collide16CopWidth,deck=null});
            }
            var side=Side15Host.Market15Live;
            for(int i=0;i<3&&side!=null;i++)if(side.Collide16ProbeRival(i,out var map,out var forward,out int shape))
                list.Add(new Collide16Seen{id=20+i,kind=3,map=map,forward=forward,length=Valley.CarLength[shape],width=Valley.CarWidth[shape],deck=null});
            foreach(var p in parkedNear)
                list.Add(new Collide16Seen{id=200000+((Mathf.RoundToInt(p.map.x*2)*7919+Mathf.RoundToInt(p.map.y*2))&0xfffff),kind=4,map=p.map,forward=p.forward,length=p.length,width=p.width,deck=null});
        }
        // How far it had driven, and how fast it was: one that has only just appeared has driven nothing.
        string Collide16ProbeRun(int id){
            foreach(var c in traffic)if(100000+c.uid==id)return System.FormattableString.Invariant($"driven {c.traveled:F1} m at {c.speed:F1} m/s");
            return id>=10&&id<20?System.FormattableString.Invariant($"driven {street13Cops[id-10].travel:F1} m at {street13Cops[id-10].speed:F1} m/s"):"other";
        }
        bool Collide16ProbeLoose(int id){
            foreach(var c in traffic)if(100000+c.uid==id)return c.crash8!=0;
            return id>=10&&id<30&&collide16Slot[id<20?id-10:id-14]!=0;
        }
        static float Collide16Depth(in Collide16Seen a,in Collide16Seen b){
            if(a.deck!=b.deck||(a.map-b.map).sqrMagnitude>64)return 0;
            return Mathf.Max(0,-BoxGap(a.map,a.forward,a.length,a.width,b.map,b.forward,b.length,b.width,out _));
        }
        float Collide16Between(int idA,int idB){
            Collide16Gather();
            int a=-1,b=-1;
            for(int i=0;i<collide16Sight.Count;i++){if(collide16Sight[i].id==idA)a=i;if(collide16Sight[i].id==idB)b=i;}
            return a<0||b<0?0:Collide16Depth(collide16Sight[a],collide16Sight[b]);
        }
        static float Collide16Dt=>Mathf.Min(.066f,Time.deltaTime);

        // ---- the stage ----
        void Collide16Quiet(){
            for(int i=traffic.Count-1;i>=0;i--)if(!collide16Keep.Contains(traffic[i])){
                if(traffic[i].crash8!=0)Crash8Release(traffic[i].crash8-1);
                traffic.RemoveAt(i);
            }
            foreach(var c in collide16Keep)if(c.factor<=0)c.holdFor=1;
            street13Health=Street13MaxHealth;street13Stars=1;street13Heat=1;street13Spawn=1e9f;street13Hidden=0;street13Searching=false;street13Alert=30;
        }
        IEnumerator Collide16Settle(float seconds){
            for(float t=0;t<seconds;t+=Collide16Dt){Collide16Quiet();yield return null;}
        }
        IEnumerator Collide16Stage(Vector2 at,Vector2 along){
            var side=Side15Host.Market15Live;
            if(side!=null)side.Collide16ProbeEnd();
            castHeld.Clear();collide16Keep.Clear();collide16NoAvoid=false;
            Teleport(at,Heading(along));
            parkedNear.Clear();
            yield return Collide16Settle(1.5f);
        }
        Neighbor Collide16Car(Vector2 at,Vector2 along,float pace){
            Road road=null;int to=0;float best=25;
            foreach(var r in data.roads){
                if(r.type<2)continue;
                for(int i=1;i<r.points.Length;i++){
                    Vector2 a=r.points[i-1],b=r.points[i],ab=b-a;
                    float length=ab.magnitude;
                    if(length<1||Mathf.Abs(Vector2.Dot(ab/length,along))<.95f)continue;
                    float t=Mathf.Clamp01(Vector2.Dot(at-a,ab)/(length*length));
                    float d=(a+ab*t-at).sqrMagnitude;
                    if(d<best){best=d;road=r;to=Vector2.Dot(ab,along)>0?i:i-1;}
                }
            }
            var car=FreeCar();
            if(road==null||car==null)return null;
            car.Fresh();car.uid=++carSerial;
            int step=Vector2.Dot(road.points[to]-road.points[to==0?1:to-1],along)>0?1:-1;
            car.road=road;car.step=step;car.to=to;
            car.position=at-new Vector2(-along.y,along.x)*1.6f;
            car.type=2;car.color=4;car.factor=pace;car.offset=SideOffset(road);
            car.lane=TrafficLane(car,car.position,to,out car.forward);
            car.deck=data.spans.ForRoad(car.lane,road.id);
            traffic.Add(car);collide16Keep.Add(car);
            PoseCar(car);
            return car;
        }
        Street13Cop Collide16Cop(int i,Vector2 map,Vector2 forward,bool stand){
            var c=street13Cops[i];
            c.on=true;c.sent=stand;c.map=map;c.forward=forward;c.speed=c.travel=c.stuck=c.rammed=0;c.repath=1e9f;
            c.route=stand?null:new List<Vector2>{map,map+forward*200};c.next=0;c.goal=map+forward*200;
            Street13Place(c);
            return c;
        }

        IEnumerator Collide16Probe(){
            float t;
            while(!ready)yield return null;
            yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;
            Debug.Log($"AMHERST collide16 probe, system {(Collide16On?"on":"off")}");

            // The longest straight stretch of a through road, level and off the bridges.
            Vector2 from=default,along=default;float longest=0;
            foreach(var road in data.roads){
                if(road.type<2)continue;
                for(int i=1;i<road.points.Length;i++){
                    Vector2 a=road.points[i-1],b=road.points[i];
                    float length=Vector2.Distance(a,b);
                    if(length<=longest||length>600||(a-new Vector2(0,500)).sqrMagnitude>2500*2500||data.spans.At((a+b)*.5f)!=null)continue;
                    longest=length;from=a;along=(b-a)/length;
                }
            }
            var across=new Vector2(-along.y,along.x);
            Vector2 lane=from+across*1.6f;
            Debug.Log($"AMHERST collide16 probe road {longest:F0} m at {from.x:F0},{from.y:F0}; police car {Collide16CopLength:F2} x {Collide16CopWidth:F2} m");

            int towns=Valley.Has("-collide16Town")?5:1;           // only the minute downtown, five times
            if(towns==1){
                yield return Collide16Ram(lane,along,false);
                if(Valley.Has("-collide16Short")){Application.Quit();yield break;}
                yield return Collide16Ram(lane,along,true);
                yield return Collide16Roof(lane,along);
                yield return Collide16Blocked(lane,along);
                yield return Collide16Tee(lane,along);
                yield return Collide16Slow(lane,along);
                yield return Collide16HeadOn(lane,along,false);
                yield return Collide16HeadOn(lane,along,true);
            }
            for(int k=0;k<towns;k++)yield return Collide16Town();
            Debug.Log($"AMHERST collide16 probe finished, {collide16Fails} failed");
            Application.Quit(collide16Fails==0?0:3);
        }

        // 1 and 2: the player's car at 15 m/s into a police car or a race opponent that stands.
        IEnumerator Collide16Ram(Vector2 lane,Vector2 along,bool rival){
            string what=rival?"player rams opponent":"player rams police car";
            yield return Collide16Stage(lane+along*20,along);
            var there=lane+along*48;
            var side=Side15Host.Market15Live;
            int id;
            if(rival){
                side.Collide16ProbeRace(this,lane+along*20,lane+along*220);
                for(int i=0;i<3;i++)side.Collide16ProbePut(i,i==0?there:lane-along*(30+8*i),along);
                id=20;
            }else{Collide16Cop(0,there,along,true);id=10;}
            yield return Collide16Settle(.8f);
            Collide16Look(there,along);
            speed=15;
            float before=0,after=-1,deepest=0,since=-1;bool shot=false;
            Vector2 stood=there;
            for(float t=0;t<5;t+=Collide16Dt){
                Collide16Quiet();
                Collide16Gather();
                float gap=999;
                foreach(var v in collide16Sight)if(v.id==id){
                    var me=motoring?SolidMap(chassis.position+chassis.rotation*new Vector3(0,0,shellShift)):shellMap;
                    gap=BoxGap(me,shellForward,shellLength,shellWidth,v.map,v.forward,v.length,v.width,out _);
                    stood=v.map;
                }
                float now=motoring?chassis.linearVelocity.magnitude:Mathf.Abs(speed);
                castHeld.Clear();
                if(since<0){
                    if(Vector2.Distance(there,stood)<.05f&&gap>1.5f){before=now;if(now<15)castHeld.Add(Key.W);}
                    if(gap<.15f||Vector2.Distance(there,stood)>.05f)since=0;
                }else{
                    since+=Collide16Dt;
                    if(after<0&&since>=.35f)after=now;
                    if(!shot&&since>=.2f){shot=true;Collide16Shot(rival?"ram-rival":"ram-police");}
                }
                deepest=Mathf.Max(deepest,Mathf.Max(0,-gap));
                yield return null;
            }
            float moved=Vector2.Distance(there,stood);
            float loss=before>0&&after>=0?1-after/before:0;
            string numbers=$"moved={moved:F2} speed {before:F1}->{after:F1} lost={loss*100:F0}% deepest={deepest:F2}";
            Collide16Line(since>=0&&before>12&&moved>1&&loss>=.2f&&loss<=.75f&&deepest<.35f,what,numbers);
            // Then it has to get up and drive on from where it came to rest.
            if(rival)side.Collide16ProbeGo();
            var rest=stood;float went=0;
            if(!rival){
                // The suspect gets away up the road; the police car is to go after them by itself.
                ParkPhysics();speed=0;player=parked=lane+along*190;Physics.SyncTransforms();
                var cop=street13Cops[0];cop.sent=false;cop.route=null;cop.repath=0;
            }
            for(float t=0;t<7;t+=Collide16Dt){
                Collide16Quiet();
                Collide16Gather();
                foreach(var v in collide16Sight)if(v.id==id){
                    // Count only what it drives itself, not what it slides.
                    if(collide16Slot[rival?6:0]!=0)rest=v.map;else went=Vector2.Distance(rest,v.map);
                }
                if(went>8)break;
                yield return null;
            }
            Collide16Line(went>8&&collide16Slot[rival?6:0]==0,rival?"struck opponent drives on":"struck police car drives on",
                $"drove={went:F1} still loose={collide16Slot[rival?6:0]!=0}");
            ReleaseCamera();
            if(rival)side.Collide16ProbeEnd();
        }

        // A police car thrown onto its roof stays there.
        IEnumerator Collide16Roof(Vector2 lane,Vector2 along){
            yield return Collide16Stage(lane+along*20,along);
            var cop=Collide16Cop(0,lane+along*48,along,false);
            var body=Collide16Loosen(0);
            if(body==null){Collide16Line(false,"police car on its roof is out","no body");yield break;}
            var turn=body.body.rotation*Quaternion.Euler(0,0,180);
            var at=body.body.position+Vector3.up*2;
            body.body.transform.SetPositionAndRotation(at,turn);body.body.position=at;body.body.rotation=turn;
            Physics.SyncTransforms();
            Collide16Look(cop.map,along);
            var rest=cop.map;bool shot=false;
            for(float t=0;t<6;t+=Collide16Dt){
                Collide16Quiet();
                if(t<2.5f)rest=cop.map;
                else if(!shot){shot=true;Collide16Shot("police-roof");}
                yield return null;
            }
            float crept=Vector2.Distance(rest,cop.map);
            float up=(body.body.rotation*Vector3.up).y;
            Collide16Line(up<-.5f&&Collide16Wrecked(0)&&crept<.5f,"police car on its roof is out",$"up={up:F2} wreck={Collide16Wrecked(0)} moved={crept:F2}");
            ReleaseCamera();
        }

        // 3: a police car drives at a stopped traffic car.
        IEnumerator Collide16Blocked(Vector2 lane,Vector2 along){
            yield return Collide16Stage(lane+along*230,along);
            var car=Collide16Car(lane+along*90,along,0);
            if(car==null){Collide16Line(false,"police and stopped car","no lane car");yield break;}
            yield return Collide16Settle(.5f);
            var at=car.lane;
            var cop=Collide16Cop(0,lane+along*45,along,false);
            Collide16Look(at,along);
            float deepest=0,closest=999,furthest=-999,pace=0;bool shot=false;
            for(float t=0;t<8;t+=Collide16Dt){
                Collide16Quiet();
                deepest=Mathf.Max(deepest,Collide16Between(10,100000+car.uid));
                float ahead=Vector2.Dot(cop.map-at,along);
                closest=Mathf.Min(closest,Vector2.Distance(cop.map,at));furthest=Mathf.Max(furthest,ahead);pace=cop.speed;
                if(!shot&&ahead>-3){shot=true;Collide16Shot("police-round");}
                if(ahead>15)break;
                yield return null;
            }
            bool round=furthest>6,stopped=!round&&pace<.5f&&closest<12;
            Collide16Line(deepest<=.1f&&(round||stopped),"police and stopped car",
                $"deepest={deepest:F2} {(round?"went round":stopped?"stopped":"neither")} furthest={furthest:F1} closest={closest:F1} car moved={Vector2.Distance(at,car.lane):F2}");
            ReleaseCamera();
        }

        // 4: a police car into the side of a traffic car at 12 m/s, with no braking.
        IEnumerator Collide16Tee(Vector2 lane,Vector2 along){
            var across=new Vector2(-along.y,along.x);
            yield return Collide16Stage(lane+along*230,along);
            var car=Collide16Car(lane+along*90,along,0);
            if(car==null){Collide16Line(false,"police hits side at 12","no lane car");yield break;}
            yield return Collide16Settle(.5f);
            var at=car.lane;
            var forward=-across;
            var cop=Collide16Cop(0,at+across*11,forward,false);
            collide16NoAvoid=true;
            Collide16Look(at,along);
            float deepest=0,contact=-1,after=-1;bool shot=false;
            for(float t=0;t<5;t+=Collide16Dt){
                Collide16Quiet();
                Collide16Gather();
                var a=cop.map;
                float gap=BoxGap(a,cop.forward,Collide16CopLength,Collide16CopWidth,car.lane,car.forward,BodyLength(car),BodyWidth(car),out _);
                deepest=Mathf.Max(deepest,Mathf.Max(0,-gap));
                if(contact<0){
                    if(gap>.6f)cop.speed=12;
                    if(gap<.25f||Vector2.Distance(at,car.lane)>.05f)contact=t;
                }else{
                    if(after<0&&t-contact>.3f)after=cop.speed;
                    if(!shot&&t-contact>.2f){shot=true;Collide16Shot("police-tee");}
                }
                yield return null;
            }
            float moved=Vector2.Distance(at,car.lane);
            Collide16Line(contact>=0&&moved>1&&after>=0&&after<10&&deepest<.35f,"police hits side at 12",
                $"car moved={moved:F2} police after={after:F1} deepest={deepest:F2}");
            ReleaseCamera();collide16NoAvoid=false;
        }

        // 5: a race opponent behind slow traffic.
        IEnumerator Collide16Slow(Vector2 lane,Vector2 along){
            yield return Collide16Stage(lane+along*4,along);
            var car=Collide16Car(lane+along*70,along,.2f);
            if(car==null){Collide16Line(false,"opponent behind slow car","no lane car");yield break;}
            var side=Side15Host.Market15Live;
            side.Collide16ProbeRace(this,lane+along*4,lane+along*280);
            for(int i=0;i<3;i++)side.Collide16ProbePut(i,i==0?lane+along*35:lane-along*(30+8*i),along);
            ParkPhysics();
            yield return Collide16Settle(.3f);
            side.Collide16ProbeGo();
            float deepest=0,lead=-999,closest=999;bool shot=false;
            for(float t=0;t<9;t+=Collide16Dt){
                Collide16Quiet();
                deepest=Mathf.Max(deepest,Collide16Between(20,100000+car.uid));
                if(side.Collide16ProbeRival(0,out var map,out _,out _)){
                    float ahead=Vector2.Dot(map-car.lane,along);
                    lead=Mathf.Max(lead,ahead);closest=Mathf.Min(closest,Vector2.Distance(map,car.lane));
                    Collide16Look(map,along);
                    if(!shot&&ahead>-4){shot=true;Collide16Shot("rival-passes");}
                    if(ahead>15||Vector2.Dot(car.lane-lane,along)>270)break;
                }
                yield return null;
            }
            Collide16Line(deepest<=.1f&&closest<12&&lead>-12,"opponent behind slow car",
                $"deepest={deepest:F2} {(lead>5?"passed":"stayed behind")} lead={lead:F1} closest={closest:F1}");
            ReleaseCamera();side.Collide16ProbeEnd();
        }

        // 6: two police cars head on; first left to steer, then with no braking.
        IEnumerator Collide16HeadOn(Vector2 lane,Vector2 along,bool blind){
            yield return Collide16Stage(lane+along*260,along);
            var a=Collide16Cop(0,lane+along*50,along,false);
            var b=Collide16Cop(1,lane+along*110,-along,false);
            collide16NoAvoid=blind;
            int crashed=collide16Crashes;
            Collide16Look(lane+along*80,along);
            float deepest=0,over=0,longest=0,hit=-1;bool shot=false;
            Vector2 lastA=a.map,lastB=b.map;
            for(float t=0;t<6;t+=Collide16Dt){
                Collide16Quiet();
                float depth=Collide16Between(10,11);
                deepest=Mathf.Max(deepest,depth);
                over=depth>.1f?over+Collide16Dt:0;longest=Mathf.Max(longest,over);
                float apart=Vector2.Dot(b.map-a.map,along);
                if(hit<0&&Mathf.Abs(apart)<8)hit=t;
                if(!shot&&hit>=0&&t-hit>.25f){shot=true;Collide16Shot(blind?"head-on-crash":"head-on-steer");}
                yield return null;
            }
            float metA=Vector2.Dot(a.map-lastA,along),metB=Vector2.Dot(b.map-lastB,-along);
            bool passed=Vector2.Dot(b.map-a.map,along)<-6;
            // Steering: they must not go through each other. Blind: they meet and must not pass through.
            bool ok=longest<=.25f&&deepest<.35f&&hit>=0&&(!blind||collide16Crashes>crashed);
            Collide16Line(ok,blind?"two police head on, no braking":"two police head on",
                $"deepest={deepest:F2} overlap time={longest:F2} passed={passed} crashes={collide16Crashes-crashed} travelled {metA:F1}/{metB:F1}");
            ReleaseCamera();collide16NoAvoid=false;
        }

        // 7: a minute of downtown with four stars. Every pair of vehicles that can be seen is watched.
        IEnumerator Collide16Town(){
            var side=Side15Host.Market15Live;
            if(side!=null)side.Collide16ProbeEnd();
            castHeld.Clear();collide16Keep.Clear();collide16NoAvoid=false;
            var start=new Vector2(-405,1382);
            if(RoadNear(start,out var road))Teleport(road.point,road.heading);
            else Teleport(start,0);
            for(float t=0;t<4;t+=Collide16Dt)yield return null;
            street13Spawn=0;
            StreetSetStars(4);
            collide16Pairs.Clear();
            collide16CostSum=collide16CostWorst=0;collide16CostFrames=collide16CostOver=0;int crashes=collide16Crashes;
            int mostPolice=0,mostTraffic=0,shots=0;
            for(float t=0;t<60;t+=Collide16Dt){
                street13Health=Street13MaxHealth;street13Hidden=0;street13Searching=false;street13Stars=4;street13Heat=4;
                Collide16Gather();
                int police=0;
                for(int i=0;i<collide16Sight.Count;i++){
                    var a=collide16Sight[i];
                    if(a.kind==2)police++;
                    if(a.kind==4)continue;
                    for(int j=i+1;j<collide16Sight.Count;j++){
                        var b=collide16Sight[j];
                        // Traffic is laid out clear of the kerbside cars; only what chases them counts.
                        if(b.kind==4&&a.kind!=2&&a.kind!=3)continue;
                        float depth=Collide16Depth(a,b);
                        if(depth<=.1f)continue;
                        long key=((long)Mathf.Min(a.id,b.id)<<32)|(uint)Mathf.Max(a.id,b.id);
                        if(!collide16Pairs.TryGetValue(key,out var pair))collide16Pairs.Add(key,pair=new Collide16Pair());
                        if(pair.now==0)pair.from=$"{Collide16ProbeRun(a.id)} and {Collide16ProbeRun(b.id)}";
                        pair.seen=true;pair.now+=Collide16Dt;pair.depth=Mathf.Max(pair.depth,depth);
                        if(pair.now>pair.longest){
                            if(pair.longest<=.25f&&pair.now>.25f)Debug.Log($"AMHERST collide16 overlap {collide16KindName[a.kind]} on {collide16KindName[b.kind]} depth {depth:F2} at {a.map.x:F0},{a.map.y:F0} after {t:F0} s; bodies loose {Collide16ProbeLoose(a.id)}/{Collide16ProbeLoose(b.id)}; when they met: {pair.from}");
                            pair.longest=pair.now;
                        }
                    }
                }
                foreach(var pair in collide16Pairs.Values){if(!pair.seen)pair.now=0;pair.seen=false;}
                mostPolice=Mathf.Max(mostPolice,police);mostTraffic=Mathf.Max(mostTraffic,traffic.Count);
                if(shots<3&&t>15+shots*15){shots++;Collide16Shot("town");}
                yield return null;
            }
            float longest=0,deepest=0;int long_=0;
            foreach(var pair in collide16Pairs.Values){
                longest=Mathf.Max(longest,pair.longest);deepest=Mathf.Max(deepest,pair.depth);
                if(pair.longest>.25f)long_++;
            }
            double mean=collide16CostFrames>0?collide16CostSum/collide16CostFrames:0;
            Collide16Line(mostPolice>=3&&mostTraffic>=5&&longest<=.25f,"downtown overlaps",
                $"pairs={collide16Pairs.Count} over a quarter second={long_} longest={longest:F2}s deepest={deepest:F2} police={mostPolice} traffic={mostTraffic} crashes={collide16Crashes-crashes}");
            if(Collide16On)Collide16Line(collide16CostFrames>100&&mean<.4,"cost",
                $"mean={mean:F3}ms worst={collide16CostWorst:F3}ms frames={collide16CostFrames} over 0.4ms={collide16CostOver}");
        }
    }
}
