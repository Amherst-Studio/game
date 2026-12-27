#if AMHERST_TESTS
using System.Collections;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;
using Debug=UnityEngine.Debug;

namespace Amherst
{
    // -ragProbe (with -amherstTest -detail): hits at four speeds from three sides,
    // bumps, dodging, the horn, the pool, cost and a minute in traffic, with
    // PASS or FAIL lines, plus picture strips of hits frame by frame.
    //   -rag10Only N   only case N of the hits (then the strips)
    public sealed partial class Homecoming
    {
        float rag10Sep,rag10Knee,rag10Elbow,rag10Other,rag10Under,rag10Buried;
        int rag10Fails,rag10Passes;
        void Rag10Line(bool pass,string what){
            if(pass)rag10Passes++;else rag10Fails++;
            Debug.Log($"AMHERST rag10 {(pass?"PASS":"FAIL")} {what}");
        }
        static string Rag10F(float v)=>v.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
        void Rag10Zero(){rag10Sep=rag10Knee=rag10Elbow=rag10Other=rag10Buried=0;rag10Under=0;}
        // After every physics step, from the bodies themselves.
        partial void Rag10Measure(){
            for(int k=0;k<Rag10Live;k++){
                var r=rag10[k];
                if(!r.used||!r.loose)continue;
                var d=r.doll;
                for(int i=0;i<d.count;i++){
                    var body=d.body[i];
                    rag10Under=Mathf.Max(rag10Under,Rag10Ground(body.position)-Rag10Lowest(body,d.shape[i]));
                    int p=d.parent[i];
                    if(p<0)continue;
                    var want=d.body[p].position+d.body[p].rotation*d.joint[i].connectedAnchor;
                    rag10Sep=Mathf.Max(rag10Sep,(want-body.position).magnitude);
                    if(r.age<.3f)continue;
                    var q=Quaternion.Inverse(d.body[p].rotation)*body.rotation;
                    if(q.w<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                    var a=d.axis[i];
                    float angle=2*Mathf.Atan2(q.x*a.x+q.y*a.y+q.z*a.z,q.w)*Mathf.Rad2Deg;
                    float over=Mathf.Max(d.low[i]-angle,angle-d.high[i]);
                    if(i==6||i==7)rag10Knee=Mathf.Max(rag10Knee,-angle);
                    else if(i==12||i==13)rag10Elbow=Mathf.Max(rag10Elbow,-angle);
                    else if(i<4||i==4||i==5)rag10Other=Mathf.Max(rag10Other,over);
                }
            }
        }
        // The drawn skeleton: how far any joint centre is below where its flesh would rest.
        void Rag10Drawn(){
            for(int k=0;k<Rag10Live;k++){
                var r=rag10[k];
                if(!r.used)continue;
                var d=r.doll;
                for(int i=0;i<d.count;i++){
                    var p=d.bone[i].position;
                    rag10Buried=Mathf.Max(rag10Buried,Rag10Ground(p)-p.y);
                    if(d.end[i]){p=d.end[i].position;rag10Buried=Mathf.Max(rag10Buried,Rag10Ground(p)-p.y);}
                }
            }
        }
        IEnumerator Rag10Quiet(){
            for(int i=0;i<6;i++)yield return null;
            FolkClear();folkPrefill=0;folkCheck=1e9f;anchorClock=1e9f;folkTarget=0;
        }
        Folk Rag10Person(float along,float side,float bearing,int rig,bool pinned){
            int slot=FolkSlot();
            var f=FolkMake(slot,Crash8At(along,side),bearing);
            f.rig=rig%folk9Bodies;f.gawk=rig%folk9Looks;f.state=FolkState.Standing;f.act=Doing.Bus;f.clock=1e6f;f.pace=0;
            f.jogger=false;f.lead=-1;f.face=f.map+Direction(bearing);f.pinned=pinned;f.partner=-1;
            return f;
        }
        void Rag10Launch(float v){
            var way=new Vector3(crash8Along.x,0,-crash8Along.y);
            motoring=true;
            chassis.linearVelocity=way*v;speed=v;
            for(int i=0;i<4;i++)tires[i].rotationSpeed=v/tires[i].radius*Mathf.Rad2Deg;
        }
        // Brake a moment after the hit, as a driver would.
        void Rag10Drive(float since){
            castHeld.Clear();
            if(since<.3f)return;
            float u=Vector3.Dot(chassis.linearVelocity,chassis.rotation*Vector3.forward);
            castHeld.Add(u>1.2f?Key.S:Key.Space);
        }
        IEnumerator Rag10Hits(int only){
            var speeds=new[]{3f,8f,15f,25f};
            var names=new[]{"front","side","rear"};
            float sepAll=0,kneeAll=0,elbowAll=0,otherAll=0,underAll=0,buriedAll=0,restAll=0;
            int cases=0,hit=0,gotUp=0,cleared=0,stuck=0;
            for(int n=0;n<24;n++){
                if(only>=0&&n!=only)continue;
                float v=speeds[n%4];int face=(n/4)%3,rig=n<12?n%12:(n*5+1)%12;
                Crash8Start(20,0,0,0);
                yield return Rag10Quiet();
                for(int i=0;i<10;i++)yield return null;
                float gap=2.4f+Mathf.Max(1.4f,v*.3f);
                float bearing=Heading(face==0?-crash8Along:face==1?crash8Side:crash8Along);
                var f=Rag10Person(20+gap,0,bearing,rig,true);
                for(int i=0;i<4;i++)yield return null;
                Rag10Zero();rag10Hurry=10;
                int hits=rag10Hits,nan=rag10Nan;
                Rag10Launch(v);
                Rag10Body r=null;int id=f.id;
                float began=Valley.Time,hitAt=-1,before=v,after=v,restAt=-1,far=0,upAt=-1,rose=-1;
                bool up=false,gone=false;
                var end=new WaitForEndOfFrame();
                while(Valley.Time-began<24){
                    if(hitAt<0){before=chassis.linearVelocity.magnitude;}
                    yield return end;
                    if(page!=0)page=0;
                    if(hitAt<0&&rag10Hits>hits){hitAt=Valley.Time;r=f.rag;}
                    if(hitAt>=0){
                        float since=Valley.Time-hitAt;
                        if(since<.2f)after=chassis.linearVelocity.magnitude;
                        Rag10Drive(since);
                        Rag10Drawn();
                        if(r!=null&&f.rag==r&&r.used){
                            far=Mathf.Max(far,r.thrown);
                            if(r.rising&&rose<0)rose=since;
                        }
                        // Read even after they have been cleared away.
                        if(restAt<0&&r!=null&&r.restedAt>0)restAt=r.restedAt;
                        if(f.alive&&f.id==id&&f.rag==null&&f.hurt){up=true;upAt=since;break;}
                        if(!f.alive||f.id!=id){gone=true;break;}
                        // Having seen them lie there, drive on so that a hard hit may be cleared.
                        if(since>7&&v>=Rag10Hard&&(chassis.position-r.doll.now[0]).sqrMagnitude<14*14){Crash8Teleport(Crash8At(75,0),heading,0);castHeld.Clear();}
                    }else if(Valley.Time-began>5)break;
                }
                castHeld.Clear();
                bool struck=hitAt>=0;
                cases++;if(struck)hit++;if(up)gotUp++;if(gone)cleared++;if(struck&&!up&&!gone)stuck++;
                sepAll=Mathf.Max(sepAll,rag10Sep);kneeAll=Mathf.Max(kneeAll,rag10Knee);elbowAll=Mathf.Max(elbowAll,rag10Elbow);otherAll=Mathf.Max(otherAll,rag10Other);
                underAll=Mathf.Max(underAll,rag10Under);buriedAll=Mathf.Max(buriedAll,rag10Buried);restAll=Mathf.Max(restAll,restAt<0?99:restAt);
                float free=v*v/(2*.65f*9.81f);
                bool plausible=far>=Mathf.Max(.4f,free*.25f)&&far<=free*1.6f+4;
                bool ok=struck&&rag10Sep<.03f&&rag10Under<.05f&&rag10Buried<.05f&&restAt>0&&restAt<=6&&rag10Nan==nan&&plausible&&(up||gone)&&rag10Knee<8&&rag10Elbow<8;
                Rag10Line(ok,$"hit {n} {Rag10F(v)} m/s {names[face]} body {rig}: struck {struck}, thrown {Rag10F(far)} m (free slide {Rag10F(free)}), joint gap {Rag10F(rag10Sep*100)} cm, knee back {Rag10F(rag10Knee)} elbow back {Rag10F(rag10Elbow)} other over {Rag10F(rag10Other)} deg, under ground body {Rag10F(rag10Under*100)} cm bone {Rag10F(rag10Buried*100)} cm, rest {Rag10F(restAt)} s, car {Rag10F(before)} to {Rag10F(after)} m/s, rising at {Rag10F(rose)} on feet {Rag10F(upAt)} s cleared {gone}");
                FolkClear();
                Rag10Line(Rag10Count()==0,$"hit {n} pool empty after clear: {Rag10Count()}");
            }
            rag10Hurry=1;
            Debug.Log($"AMHERST rag10 hits summary: cases {cases} struck {hit} got up {gotUp} cleared {cleared} neither {stuck}; worst joint gap {Rag10F(sepAll*100)} cm, knee back {Rag10F(kneeAll)}, elbow back {Rag10F(elbowAll)}, other over {Rag10F(otherAll)} deg, under ground {Rag10F(underAll*100)}/{Rag10F(buriedAll*100)} cm, longest rest {Rag10F(restAll)} s, NaN {rag10Nan}, thumps {rag10Thumps}, limb speeds capped {rag10Capped}");
        }
        IEnumerator Rag10Gentle(){
            Crash8Start(20,0,0,0);
            yield return Rag10Quiet();
            for(int i=0;i<10;i++)yield return null;
            var f=Rag10Person(25,.3f,Heading(crash8Side),3,true);
            for(int i=0;i<4;i++)yield return null;
            int hits=rag10Hits,bumps=rag10Bumps;var from=f.map;
            Rag10Launch(1.4f);
            var end=new WaitForEndOfFrame();
            float lowest=99;
            for(int n=0;n<150;n++){
                // Creep on at walking pace.
                castHeld.Clear();if(chassis.linearVelocity.magnitude<1.1f)castHeld.Add(Key.W);
                yield return end;
                if(n==75){var img=CaptureView();File.WriteAllBytes(Path.Combine(TestFolder,"rag-bump.png"),img.EncodeToPNG());Destroy(img);}
                lowest=Mathf.Min(lowest,(f.map-player).magnitude);
            }
            castHeld.Clear();
            Rag10Line(rag10Hits==hits&&rag10Bumps>bumps&&(f.map-from).magnitude>.4f,$"creeping car bumps, does not knock down: ragdolls {rag10Hits-hits}, bumps {rag10Bumps-bumps}, moved {Rag10F((f.map-from).magnitude)} m, car passed by {Rag10F(Vector2.Dot(player-from,crash8Along))} m");
            FolkClear();
        }
        IEnumerator Rag10Dodge(){
            rag10Calm=false;
            foreach(var (v,from,label) in new[]{(9f,34f,"seen in time"),(20f,7f,"too late")}){
                Crash8Start(20,0,0,0);
                yield return Rag10Quiet();
                for(int i=0;i<10;i++)yield return null;
                for(int k=0;k<5;k++)Rag10Person(20+from+k*4,(k%3-1)*.5f,Heading(k%2==0?-crash8Along:crash8Side),k*2+1,false);
                for(int i=0;i<4;i++)yield return null;
                int hits=rag10Hits,fled=rag10Fled;
                Rag10Launch(v);
                var end=new WaitForEndOfFrame();
                for(int n=0;n<150;n++){
                    castHeld.Clear();if(chassis.linearVelocity.magnitude<v&&n<120)castHeld.Add(Key.W);
                    yield return end;
                    if(n==30||n==60){var img=CaptureView();File.WriteAllBytes(Path.Combine(TestFolder,$"rag-dodge-{(int)v}-{n}.png"),img.EncodeToPNG());Destroy(img);}
                }
                castHeld.Clear();
                int down=rag10Hits-hits;
                if(v<10)Rag10Line(down<=1&&rag10Fled>fled,$"see it coming, {v} m/s from {from} m: 5 in the road, {down} hit, {rag10Fled-fled} ran");
                else Rag10Line(down>=1,$"too fast to dodge, {v} m/s from {from} m: {down} of 5 hit");
                FolkClear();
            }
            // The horn, standing still.
            Crash8Start(20,0,0,0);
            yield return Rag10Quiet();
            for(int i=0;i<10;i++)yield return null;
            var f=Rag10Person(32,.4f,Heading(crash8Along),6,false);
            for(int i=0;i<4;i++)yield return null;
            var was=f.map;
            Rag10Horn();
            for(int n=0;n<75;n++)yield return new WaitForEndOfFrame();
            var moved=f.map-was;
            Rag10Line(Mathf.Abs(Vector2.Dot(moved,crash8Side))>1.5f,$"horn: person ahead stepped {Rag10F(Mathf.Abs(Vector2.Dot(moved,crash8Side)))} m aside");
            FolkClear();
        }
        IEnumerator Rag10Pool(){
            rag10Calm=true;
            Crash8Start(20,0,0,0);
            yield return Rag10Quiet();
            for(int i=0;i<10;i++)yield return null;
            for(int k=0;k<10;k++)Rag10Person(27+k*1.6f,(k%3-1)*.55f,Heading(crash8Side),k,true);
            for(int i=0;i<4;i++)yield return null;
            int hits=rag10Hits,most=0;
            Rag10Zero();
            Rag10Launch(13);
            var end=new WaitForEndOfFrame();
            for(int n=0;n<240;n++){
                castHeld.Clear();if(chassis.linearVelocity.magnitude<11&&n<60)castHeld.Add(Key.W);else if(n>60)castHeld.Add(Key.Space);
                yield return end;
                most=Mathf.Max(most,Rag10Count());
                if(n==24||n==90){var img=CaptureView();File.WriteAllBytes(Path.Combine(TestFolder,$"rag-crowd-{n}.png"),img.EncodeToPNG());Destroy(img);}
            }
            castHeld.Clear();
            Rag10Line(most<=Rag10Live&&most>=3&&rag10Sep<.03f,$"ten in a row at 13 m/s: {rag10Hits-hits} knocked down, most at once {most}, refused {rag10Refused}, joint gap {Rag10F(rag10Sep*100)} cm");
            FolkClear();
            int awake=0;
            foreach(var d in rag10Dolls.Values)for(int i=0;i<d.count;i++)if(!d.body[i].isKinematic||d.body[i].detectCollisions)awake++;
            Rag10Line(Rag10Count()==0&&awake==0,$"pool after clear: in use {Rag10Count()}, bodies left live {awake}, rigs with a ragdoll built {rag10Dolls.Count}");
        }
        IEnumerator Rag10Cost(){
            Crash8Start(20,0,0,0);
            yield return Rag10Quiet();
            for(int i=0;i<10;i++)yield return null;
            ParkPhysics();
            for(int k=0;k<6;k++)Rag10Person(28+k*1.3f,(k%2)*1.2f-.6f,Heading(crash8Side),k*2,true);
            for(int i=0;i<4;i++)yield return null;
            var sim=new Stopwatch();var own=new Stopwatch();
            double none=0,six=0,script=0,worst=0;
            using(P1ManualPhysics()){
                for(int i=0;i<100;i++){sim.Restart();P1ProbeStep();sim.Stop();none+=sim.Elapsed.TotalMilliseconds;}
                int n=0;
                for(int i=0;i<folks.Length&&n<6;i++)if(folks[i].alive){Rag10Hit(i,new Vector3(crash8Along.x*4,2.5f,-crash8Along.y*4),6);n++;}
                int live=Rag10Count();
                for(int i=0;i<150;i++){
                    own.Restart();Rag10PreStep();own.Stop();
                    sim.Restart();P1ProbeStep();sim.Stop();
                    own.Start();Rag10PostStep();own.Stop();
                    double s=sim.Elapsed.TotalMilliseconds,o=own.Elapsed.TotalMilliseconds;
                    six+=s;script+=o;if(i>0)worst=System.Math.Max(worst,s+o-none/100);
                }
                double physics=six/150-none/100,perStep=physics+script/150;
                // Two steps a frame at 60 frames a second.
                Rag10Line(live==6&&worst*2<2,$"cost with {live} live: physics +{Rag10F((float)physics)} ms a step (empty {Rag10F((float)(none/100))}), script {Rag10F((float)(script/150))} ms a step, a frame of two steps mean {Rag10F((float)(perStep*2))} ms worst {Rag10F((float)(worst*2))} ms");
            }
            for(int i=0;i<200;i++)yield return null;
            FolkClear();
        }
        // The entry kept for the player: a rig nobody owns is thrown, lies, and gets up.
        IEnumerator Rag10Entry(){
            Crash8Start(20,0,0,0);
            yield return Rag10Quiet();
            for(int i=0;i<10;i++)yield return null;
            ParkPhysics();
            var rig=folkPool[0];
            var at=data.World(Crash8At(30,0),.004f);
            rig.body.gameObject.SetActive(true);
            rig.body.SetPositionAndRotation(at,Quaternion.identity);rig.body.localScale=Vector3.one;
            var skeleton=new Folk9Body(folk9Library,folk9Female[0],rig.body,rig.named);
            folk9Blend.Begin();folk9Blend.Add(folk9Library.sets[folk9Female[0]]["idle_neutral_01"],0,1);folk9Blend.Apply(skeleton);
            yield return null;
            var side=new Vector3(crash8Side.x,0,-crash8Side.y);
            var r=Rag10Start(rig,folk9Female[0],side*3,side*120+Vector3.up*40,rig.spine.position);
            float began=Valley.Time;
            while(r!=null&&!Rag10Resting(r)&&Valley.Time-began<9)yield return null;
            bool rested=Rag10Resting(r);float restedAfter=Valley.Time-began;
            float moved=r==null?0:r.thrown;
            if(rested)Rag10Rise(r);
            began=Valley.Time;
            while(rested&&!Rag10Risen(r)&&Valley.Time-began<9)yield return null;
            bool risen=rested&&Rag10Risen(r);
            float head=r==null?0:r.head.position.y-Rag10Ground(r.head.position);
            Rag10End(r);
            rig.body.gameObject.SetActive(false);
            Rag10Line(rested&&risen&&head>1.3f&&Rag10Count()==0,$"entry for the player (Rag10Start, Rise, End): thrown {Rag10F(moved)} m, rested {rested} after {Rag10F(restedAfter)} s, stood {risen} head {Rag10F(head)} m, left in pool {Rag10Count()}");
        }
        IEnumerator Rag10Traffic(){
            rag10Calm=false;
            Valley.TrafficCap=6;crash8NoParked=false;
            FolkClear();folkCheck=0;anchorClock=0;folkPrefill=0;
            var at=new Vector2(-389.5f,1575);
            Place(at,Heading(new Vector2(-2.5f,-68)));
            yield return Settle(40);
            speed=0;Engage();motoring=true;folkCheck=0;anchorClock=0;folkPrefill=2;
            yield return Settle(20);
            int hits=rag10Hits,bumps=rag10Bumps,fled=rag10Fled;
            rag10Ticks=0;rag10Frames=0;rag10Worst=0;
            float until=Valley.Time+60;int people=0,samples=0,cars=0;
            while(Valley.Time<until){
                yield return null;
                if(page!=0)page=0;
                samples++;people+=Valley.WalkerCount;cars+=Valley.CarCount;
            }
            var img=CaptureView();File.WriteAllBytes(Path.Combine(TestFolder,"rag-traffic.png"),img.EncodeToPNG());Destroy(img);
            Rag10Line(rag10Hits==hits,$"60 s standing in downtown traffic: spurious ragdolls {rag10Hits-hits}, bumps {rag10Bumps-bumps}, ran {rag10Fled-fled}; mean people {people/Mathf.Max(1,samples)} cars {cars/Mathf.Max(1,samples)}; rag10 script idle mean {Rag10F(rag10Ticks*Rag10Ms/Mathf.Max(1,rag10Frames))} ms");
        }
        // Frame by frame, from the side, following the person.
        IEnumerator Rag10Strip(string label,float v,int face,int rig){
            rag10Calm=true;rag10Hurry=1;
            Crash8Start(20,0,0,0);
            yield return Rag10Quiet();
            for(int i=0;i<10;i++)yield return null;
            float gap=2.4f+Mathf.Max(1.4f,v*.3f);
            var f=Rag10Person(20+gap,0,Heading(face==0?-crash8Along:face==1?crash8Side:crash8Along),rig,true);
            var spot=f.map;
            void Look(Vector3 subject){
                var side=new Vector3(crash8Side.x,0,-crash8Side.y);
                var eye=subject+side*5.2f;eye.y=data.Height(new Vector2(eye.x,-eye.z))+1.5f;
                HoldCamera(eye,new Vector3(subject.x,data.Height(spot)+.7f,subject.z),46);
            }
            Look(data.World(spot,.9f));
            for(int i=0;i<6;i++)yield return null;
            int hits=rag10Hits,id=f.id;
            Rag10Launch(v);
            float hitAt=-1;int shot=0,n=0,since=0,roseAt=-1;
            var end=new WaitForEndOfFrame();
            Rag10Body r=null;
            while(n<420){
                if(f.rag!=null)Look(f.rag.doll.hips.position);else Look(data.World(f.map,.9f));
                yield return end;n++;
                if(hitAt<0&&rag10Hits>hits){hitAt=Valley.Time;r=f.rag;}
                if(hitAt>=0){since++;Rag10Drive(since/30f);}
                if(r!=null&&f.rag==r&&r.rising&&roseAt<0)roseAt=since;
                bool take=hitAt<0?n==1:since<=2||since<30&&since%3==0||since<90&&since%10==0||roseAt>=0&&(since-roseAt)%9==0&&since-roseAt<=100||since==roseAt+140;
                if(take&&shot<34){
                    var img=CaptureView();
                    File.WriteAllBytes(Path.Combine(TestFolder,$"{label}-{shot:D2}.png"),img.EncodeToPNG());
                    Destroy(img);shot++;
                }
                if(roseAt>=0&&since>roseAt+145)break;
                if(!f.alive||f.id!=id||hitAt<0&&n>150)break;
            }
            castHeld.Clear();ReleaseCamera();
            Debug.Log($"AMHERST rag10 strip {label}: {shot} frames, hit {hitAt>=0}, rose at frame {roseAt}");
            FolkClear();
        }
        IEnumerator Rag10Probe(){
            mute=true;testing=true;page=0;   // the car is driven by the ordinary Drive, from castHeld
            Directory.CreateDirectory(TestFolder);
            if(auditTarget==null){auditTarget=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);lens.targetTexture=auditTarget;}
            yield return Settle(20);
            Debug.Log($"AMHERST rag10 probe start on={Rag10On} crash={Crash8On}");
            if(!Rag10On){Debug.Log("AMHERST rag10 off: nothing to probe");yield break;}
            SolidWorldLive=true;
            Valley.TrafficCap=0;crash8NoParked=true;
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            if(!ProbeRoad()){Debug.Log("AMHERST rag10 FAIL no straight road");yield break;}
            Crash8Straight();
            rag10Probing=true;rag10Calm=true;
            float old=Time.captureDeltaTime;Time.captureFramerate=30;
            int only=-1;
            var args=System.Environment.GetCommandLineArgs();
            int at=System.Array.IndexOf(args,"-rag10Only");
            if(at>=0&&at+1<args.Length)int.TryParse(args[at+1],out only);
            // -rag10Part hits,strips,gentle,dodge,pool,player,cost,traffic (all when not given)
            int part=System.Array.IndexOf(args,"-rag10Part");
            var parts=part>=0&&part+1<args.Length?args[part+1].Split(','):null;
            bool Do(string name)=>parts==null||System.Array.IndexOf(parts,name)>=0;
            if(Do("hits"))yield return Rag10Hits(only);
            if(Do("strips")){
                yield return Rag10Strip("side08",8,1,0);
                yield return Rag10Strip("front15",15,0,5);
                yield return Rag10Strip("rear03",3,2,2);
                yield return Rag10Strip("side25",25,1,7);
            }
            if(Do("gentle"))yield return Rag10Gentle();
            if(Do("dodge"))yield return Rag10Dodge();
            if(Do("pool"))yield return Rag10Pool();
            if(Do("player"))yield return Rag10Entry();
            if(Do("cost"))yield return Rag10Cost();
            Time.captureDeltaTime=old;
            if(Do("traffic"))yield return Rag10Traffic();
            Time.captureDeltaTime=old;
            rag10Probing=false;
            Debug.Log($"AMHERST rag10 probe done: {rag10Passes} PASS {rag10Fails} FAIL");
        }
    }
}
#endif
