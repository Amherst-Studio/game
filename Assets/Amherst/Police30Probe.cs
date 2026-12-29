#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// -police30Probe (with -amherstTest -detail): the chase of Police30.cs in the game itself.
// First its rules one by one, then a scripted driver who runs from every star level, last somebody who just stands there.
//   -police30Runs 10          runs for each star and route (default: one for each star, the routes in turn). With 10 the
//                             shares are held against the goals; that takes hours, so use LONG=1 and one star at a time.
//   -police30Stars 1,2,3      only these
//   -police30Routes town,country,woods      (none: only the standing ones)
//   -police30Standing 10
//   -police30From 7          leave out the first runs of each series (to go on where the time limit cut)
// "PROBE PASS police30 <what>" or "PROBE FAIL ...", "PROBE NOTE police30 run ..." for each run, then the player quits.
// The console model with the same rules and roads: _builds/next30/police30-sim.
namespace Amherst
{
    internal sealed class Police30Host:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(!Valley.Has("-police30Probe")&&(!Valley.Has("-pull94Probe")||Valley.Has("-coop16Probe")))return;
            var go=new GameObject("Police30Probe");
            DontDestroyOnLoad(go);go.AddComponent<Police30Host>();
        }
        void Update(){
            var game=Homecoming.Game;
            if(!game||!game.Side15Alive||Valley.Frame<60)return;
            enabled=false;
            if(Valley.Has("-pull94Probe"))game.Start94();else game.Police30Start();
        }
    }

    public sealed partial class Homecoming
    {
        const float Police30Limit=180;
        static readonly int[] police30Goal={0,9,9,7,5,3};
        static readonly string[] police30Names={"town","country","woods"};
        // On roads of the map, found by the console model: many houses about, few houses, trees on every side.
        static readonly Vector2[][] police30Starts={
            new Vector2[]{new(-304,1529),new(418,788),new(-1287,1032),new(-183,-2237),new(-364,947),new(776,359),new(-446,-2337),new(-497,522),new(122,-2382),new(443,813)},
            new Vector2[]{new(932,2968),new(-2114,358),new(-2768,1235),new(4423,1365),new(-1636,648),new(-2069,-136),new(-2140,-1906),new(-2295,1826),new(-407,-809),new(-2705,579)},
            new Vector2[]{new(-2705,579),new(3789,1967),new(900,-3507),new(3914,-3548),new(3087,-2582),new(4289,-3160),new(3866,-3511),new(4423,1365),new(-3593,2751),new(3919,-3554)}};
        int police30Fails,police30Shots;
        float police30Clock;
        string police30Result;float police30Took;

        internal void Police30Start()=>StartCoroutine(ShotGuard(Police30Probe()));
        void Police30Check(bool ok,string what,string numbers){
            if(!ok)police30Fails++;
            Debug.Log((ok?"PROBE PASS police30 ":"PROBE FAIL police30 ")+what+" "+numbers);
        }
        static string Police30Value(string flag){
            var args=Environment.GetCommandLineArgs();
            int i=Array.FindIndex(args,a=>string.Equals(a,flag,StringComparison.OrdinalIgnoreCase));
            return i>=0&&i+1<args.Length?args[i+1]:null;
        }
        IEnumerator Police30Frame(){
            yield return null;
            police30Clock+=ride19Dt;
            street13Health=Street13MaxHealth;
        }
        IEnumerator Police30Wait(float seconds){
            for(float end=police30Clock+seconds;police30Clock<end;)yield return Police30Frame();
        }
        IEnumerator Police30Shot(string name){
            string folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrEmpty(folder))yield break;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(folder+"/police30-"+(police30Shots++)+"-"+name+".png");
            yield return Police30Frame();
        }
        string Police30State()=>$"stars={street13Stars} seen={street13Seen} searching={street13Searching} earned={police30Earned:F1} unseen={police30Unseen:F1} wait={street13Alert:F1} cars={street13Cops.Count(c=>c.on)}";

        // Police car 0 stands there and looks that way for some seconds. No others come.
        IEnumerator Police30Post(Vector2 at,Vector2 forward,float seconds){
            var c=street13Cops[0];
            for(float end=police30Clock+seconds;police30Clock<end;){
                c.on=true;c.sent=false;c.map=at;c.forward=forward;c.speed=0;c.route=null;c.goal=at;c.repath=1e9f;c.stuck=0;
                street13Spawn=1e9f;
                Street13Place(c);
                yield return Police30Frame();
            }
        }
        IEnumerator Police30Alone(int stars,bool looked){
            StreetSetStars(0);yield return Police30Frame();
            StreetSetStars(stars);street13Spawn=1e9f;
            if(looked)street13Alert=0;
        }

        IEnumerator Police30Rules(Vector2 lane,Vector2 along){
            Teleport(lane,Heading(along));
            yield return Police30Wait(3);
            // 1. Which way they look.
            yield return Police30Alone(3,true);
            yield return Police30Post(player+along*60,along,1.5f);
            Police30Check(!street13Seen,"a car 60 m off that looks away does not see",Police30State());
            yield return Police30Post(player+along*60,-along,.3f);
            bool glimpse=!street13Seen;
            yield return Police30Post(player+along*60,-along,1.2f);
            Police30Check(glimpse&&street13Seen,"looking this way it does, after half a second",$"glimpse={glimpse} "+Police30State());
            yield return Police30Alone(3,true);
            yield return Police30Post(player+along*130,-along,1.5f);
            Police30Check(!street13Seen,"at 130 m nobody sees",Police30State());
            yield return Police30Alone(3,true);
            yield return Police30Post(player-along*18,-along,.6f);
            Police30Check(street13Seen,"at 18 m they notice whichever way they look",Police30State());

            // 2. A sighting takes half of what was earned.
            yield return Police30Alone(3,true);
            for(float end=police30Clock+20;police30Clock<end;){street13Spawn=1e9f;yield return Police30Frame();}
            float earned=police30Earned;bool searched=street13Searching;
            yield return Police30Post(player+along*50,-along,.9f);
            Police30Check(searched&&earned>17&&street13Seen&&police30Earned>earned*.5f-1.5f&&police30Earned<=earned*.5f+.1f,"seen again: half the time is left",
                $"before={earned:F1} "+Police30State());
            var cop=street13Cops[0];
            // 3. Gone while the car still stands near: 100 m off, looking away. All stars together.
            yield return Police30Alone(2,true);
            float began=police30Clock,search=-1;int least=2;
            var spot=player+along*100;bool shot=false;
            while(street13Stars>0&&police30Clock-began<Police30.Shake[2]+2){
                yield return Police30Post(spot,along,.1f);
                if(search<0&&street13Searching)search=police30Clock-began;
                if(street13Stars>0)least=Mathf.Min(least,street13Stars);
                if(!shot&&police30Clock-began>8){shot=true;yield return Police30Shot("search");}
            }
            float took=police30Clock-began;
            Police30Check(search>2.5f&&search<4,"the search begins with a police car near",$"after {search:F1} s");
            Police30Check(street13Stars==0&&least==2&&Mathf.Abs(took-Police30.Shake[2])<.5f,"two stars go out together after 40 s unseen",$"took={took:F1} searching={took-search:F1} least={least} "+Police30State());
            yield return Police30Wait(1);
            StreetSetStars(0);Street13PoliceClear();street13Spawn=0;
        }

        // ------------------------------------------------------------ the driver
        // Full gas down one road after another, away from the nearest police car, slower for the corners.
        IEnumerator Police30Drive(int stars,int route,int run){
            float top=route==0?24:45;
            var path=new List<Vector2>();int next=0,go=0;
            float since=police30Clock,began=police30Clock,said=0;var was=player;
            while(street13Stars>0&&police30Clock-began<Police30Limit&&street13Outcome==0){
                if(path.Count-next<2){
                    // Where to: eight directions, the one with the fewest police.
                    float best=-1e9f;Vector2 to=player;
                    for(int k=0;k<8;k++){
                        var way=Direction(heading+k*Mathf.PI/4);
                        float score=(k==0?.5f:k==4?-.6f:0)+Valley.Hash01(run*131+go*17+k,stars*7+route,3001);
                        foreach(var c in street13Cops)if(c.on&&(c.map-player).sqrMagnitude<200*200)score-=Mathf.Max(0,Vector2.Dot((c.map-player).normalized,way));
                        if(score>best){best=score;to=player+way*700;}
                    }
                    go++;path=RouteBetween(player,to);next=0;
                }
                while(next<path.Count-1&&(Vector2.Distance(player,path[next])<4+Mathf.Abs(speed)*.35f
                    ||Vector2.Dot(path[next+1]-path[next],player-path[next])>0&&Vector2.Distance(player,path[next])<20))next++;
                if(next>=path.Count){yield return Police30Frame();continue;}
                float want=top,far=0;var a=player;
                // Bends between points at least 12 m apart: closer ones make every kink of a straight road a bend.
                int b=next,after;
                while(far<160&&b<path.Count-1){
                    while(b<path.Count-1&&Vector2.Distance(a,path[b])<12)b++;
                    for(after=b+1;after<path.Count-1&&Vector2.Distance(path[b],path[after])<12;)after++;
                    if(after>=path.Count)break;
                    far+=Vector2.Distance(a,path[b]);
                    want=Mathf.Min(want,Police30.Before(Police30.Bend(a,path[b],path[after],6.5f),far*.7f));
                    a=path[b];b=after;
                }
                if(police30Clock>=said){
                    said=police30Clock+5;float near=1e9f;int cars=0;
                    foreach(var c in street13Cops)if(c.on){cars++;near=Mathf.Min(near,(c.map-player).magnitude);}
                    Debug.Log($"PROBE NOTE police30 drive {police30Clock-began:F0} s at {player} speed {speed:F1} wants {want:F1} m/s, {cars} cars, nearest {near:F0} m, seen {(street13Seen?1:0)}, stars {street13Stars}, earned {police30Earned:F1}");
                    // A car that stays slow under full gas says here which part holds it back.
                    var worn=Wreck31Current;
                    Debug.Log($"PROBE NOTE police30 car {tune18.Name} type {(street13Other?street13Type:-1)} manual {Manual20Mode} stalled {manual20Stalled} gear {gear} rpm {rpm:F0} throttle {throttle:F2} braking {braking} "+
                        $"power {(worn!=null?worn.Power:1):F2} dead {worn!=null&&worn.Dead} flats {(worn!=null?worn.DriveFlats:0)} slide {Drive10Slide():F1} surface {drive10Wheels[2].surface} burnout {burnout20Mode} "+
                        $"scripted {crash8Scripted} cruise {cruise} walking {walking} step {Time.deltaTime*1000:F0} ms held {string.Join("+",castHeld)}");
                }
                // Towards a point well ahead: at the nearest one he weaves, and brakes for his own weaving.
                int aim=next;
                while(aim<path.Count-1&&Vector2.Distance(player,path[aim])<9+Mathf.Abs(speed)*.6f)aim++;
                float err=Angle(heading,Heading(path[aim]-player));
                // Slow down for a wrong course, not for a nose that points aside in a slide.
                var course=chassis.linearVelocity;float off=err;
                if(speed>5)off=Angle(Heading(new Vector2(course.x,-course.z)),Heading(path[aim]-player));
                if(Mathf.Abs(off)>.4f)want=Mathf.Min(want,8);
                // Keys steer all or nothing. Let go while the car is still turning, or he swings from side to side.
                err-=chassis.angularVelocity.y*.35f;
                Police30Key(Key.W,speed<want);Police30Key(Key.Space,speed>want+2);
                Police30Key(Key.D,err>.05f);Police30Key(Key.A,err<-.05f);
                yield return Police30Frame();
                if(Vector2.Distance(player,was)>2){was=player;since=police30Clock;}
                else if(police30Clock-since>2.5f){
                    castHeld.Clear();castHeld.Add(Key.S);castHeld.Add(err>0?Key.A:Key.D);
                    yield return Police30Wait(1.6f);
                    castHeld.Clear();path.Clear();next=0;since=police30Clock;
                }
            }
            castHeld.Clear();
        }
        void Police30Key(Key key,bool down){if(down)castHeld.Add(key);else castHeld.Remove(key);}
        // Off the road to where the trees are, and on through them.
        IEnumerator Police30Hike(){
            float way=0,began=police30Clock,since=police30Clock;int most=-1;var was=player;
            for(int k=0;k<24;k++){
                int trees=0;
                for(int m=20;m<140;m+=10)if(Police30Wood(player+Direction(k*Mathf.PI/12)*m))trees++;
                if(trees>most){most=trees;way=k*Mathf.PI/12;}
            }
            Debug.Log($"PROBE NOTE police30 trees {most} of 12 towards {way:F1}");
            while(street13Stars>0&&police30Clock-began<Police30Limit&&street13Outcome==0){
                heading=way;
                Police30Key(Key.W,true);Police30Key(Key.LeftShift,true);
                yield return Police30Frame();
                if(Vector2.Distance(player,was)>1){was=player;since=police30Clock;}
                else if(police30Clock-since>.6f){way+=.9f;since=police30Clock;}
            }
            castHeld.Clear();
        }
        // In the woods, once a second: how far he has come, and for every officer on foot and every car how
        // far off it is, the metres of wood between, and whether the line is clear.
        float police30Said,police30Gone;Vector2 police30Was;
        void Police30Trace(){
            police30Gone+=Vector2.Distance(player,police30Was);police30Was=player;
            if(police30Clock<police30Said)return;
            police30Said=police30Clock+1;
            string Who(string name,Vector2 eye){
                var d=player-eye;float length=d.magnitude,wood=0;
                for(float s=4;s<length-3;s+=5)if(Police30Wood(eye+d*(s/length)))wood+=5;
                return $" {name} {length:F0} m wood {wood:F0} line {(Police30Line(eye,player)?1:0)}";
            }
            string all="";
            foreach(var o in street13Officers)if(o.on)all+=Who("officer",o.map);
            for(int i=0;i<street13Cops.Length;i++)if(street13Cops[i].on&&!Police30Empty(i))all+=Who("car",street13Cops[i].map);
            Debug.Log($"PROBE NOTE police30 woods gone {police30Gone:F0} m, here wood {(Police30Wood(player)?1:0)}, seen {(street13Seen?1:0)}, earned {police30Earned:F1}:{all}");
        }
        // The chase clears its cars before the failed run can print them.
        struct Police117Wait{
            internal string reason,kind;
            internal int car,key,phase,next,count,detour;
            internal float seconds,speed;
            internal Vector2 at,goal,waypoint;
        }
        Police117Wait police117Wait;
        void Police117Record(int i,Street13Cop c){
            if(c.sent||c.dispatchStill61<police117Wait.seconds||c.wait101=="report"&&police117Wait.seconds>0)return;
            int key=c.blocker101;
            string kind="none";
            if(key>=0)for(int j=0;j<collide16Count;j++){
                var e=collide16List[j];
                if(e.key!=key)continue;
                kind=e.kind switch{
                    Collide16IsParked=>"parked",Collide16IsTraffic=>"traffic",Collide16IsPlayer=>"player",
                    Collide16IsPolice=>"patrol",Collide16IsLoose=>"loose",Collide16IsRival=>"rival",_=>"other"};
                break;
            }
            int count=c.route?.Count??0;
            police117Wait=new Police117Wait{car=i,seconds=c.dispatchStill61,speed=c.speed,at=c.map,goal=c.goal,
                reason=Collide16Down(i)?"down":c.wait101,key=key,kind=kind,phase=c.steer79.phase79,
                next=c.next,count=count,waypoint=c.next<count?c.route[c.next]:c.goal,detour=c.detour117};
        }
        IEnumerator Police30Run(int stars,int route,int run,bool still=false){
            var start=police30Starts[route][run%police30Starts[route].Length];
            StreetSetStars(0);
            for(float t=0;t<8&&street13Outcome!=0;t+=.066f)yield return Police30Frame();
            Teleport(start,0);
            yield return Police30Wait(1.5f);
            if(RoadNear(start,out var road))Teleport(data.LanePoint(road.id,road.point,Direction(road.heading)),road.heading);
            if(route==2||still){ParkPhysics();parkedHeading=heading;
                // The car he got out of stands beside him: on top of it he could not take a step.
                parked=player+Direction(heading-Mathf.PI/2)*3;walking=true;lastPose=player;speed=0;}
            yield return Police30Wait(.5f);
            int arrests=street13Arrests;float began=police30Clock,seen=0,close=1e9f;
            StreetSetStars(stars);
            police30Said=police30Gone=0;police30Was=player;
            police117Wait=default;
            if(still)while(street13Stars>0&&police30Clock-began<Police30Limit&&street13Outcome==0){
                yield return Police30Frame();Police30Trace();
                if(street13Seen)seen+=Mathf.Min(.066f,Time.deltaTime);
                for(int i=0;i<street13Cops.Length;i++){
                    var c=street13Cops[i];
                    if(!c.on)continue;
                    close=Mathf.Min(close,Vector2.Distance(c.map,player));
                    Police117Record(i,c);
                }
            }
            else{
                var act=route==2?Police30Hike():Police30Drive(stars,route,run);
                while(act.MoveNext()){
                    // The nested waits of the driver are his own; only frames come through here.
                    if(act.Current is IEnumerator inner)while(inner.MoveNext())yield return inner.Current;else yield return act.Current;
                    if(street13Seen)seen+=Mathf.Min(.066f,Time.deltaTime);
                    if(route==2)Police30Trace();
                    foreach(var c in street13Cops)if(c.on)close=Mathf.Min(close,Vector2.Distance(c.map,player));
                }
            }
            police30Took=police30Clock-began;
            police30Result=street13Arrests>arrests||street13Outcome==2?"caught":street13Stars==0?"free":"still chased";
            if(still&&police30Result!="caught"){
                var w=police117Wait;
                Debug.Log(w.reason==null?"PROBE NOTE police117 no active response recorded":
                    $"PROBE NOTE police117 car={w.car} at={w.at} speed={w.speed:F2} held={w.seconds:F2}s wait={w.reason} blocker={w.kind}/{w.key} "+
                    $"steering={w.phase} route={w.next}/{w.count} next={w.waypoint} goal={w.goal} detour={w.detour}");
            }
            Debug.Log($"PROBE NOTE police30 run stars={stars} route={(still?"standing":police30Names[route])} start=({start.x:F0},{start.y:F0}) {police30Result} after {police30Took:F0} s, in view {seen:F0} s, closest {close:F0} m");
            for(float t=0;t<8&&street13Outcome!=0;t+=.066f)yield return Police30Frame();
        }

        // Hold a patrol at a checkpoint. Only the player moves, so both runs start with the same view.
        void Chase86Case(int stars,int route,bool foot,bool hide,List<Vector2> path){
            StreetSetStars(0);ResetHeli73();
            var origin=player;
            var along=Direction(heading);
            walking=foot;
            StreetSetStars(stars);
            var c=street13Cops[0];
            c.on=true;c.sent=false;c.who=Coop29Quarry;c.map=origin-along*6;c.forward=along;
            street13Look_=Police30Every;
            Street13Evasion(Police30Every);
            bool initial=street13Seen,always=initial;
            float lost=-1,elapsed=0;
            int next=0;
            int ticks=hide?(int)((Police30.Shake[stars]+90)/Police30Every):960;
            // Keep an air report live to catch any accidental reset of the ground clock.
            if(stars>=3)heli73.active73=heli73.seeing73=true;
            for(int i=1;i<=ticks&&street13Stars>0;i++){
                elapsed=i*Police30Every;
                if(hide&&lost<0){
                    float step=Police30Every*(foot?3.95f:18);
                    while(next<path.Count&&step>0){
                        float gap=Vector2.Distance(player,path[next]);
                        player=Vector2.MoveTowards(player,path[next],step);
                        if(gap<=step)next++;
                        step-=gap;
                    }
                }
                Street13Evasion(Police30Every);
                if(street13Seen)lost=-1;
                else if(lost<0)lost=elapsed-Police30Every;
                always&=street13Seen;
            }
            float unseen=lost<0?0:elapsed-lost;
            bool ok=initial&&(hide?street13Stars==0&&Mathf.Abs(unseen-Police30.Shake[stars])<=Police30Every:
                always&&street13Stars==stars&&elapsed>=120);
            if(!ok)police30Fails++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} chase86 stars={stars} route={police30Names[route]} foot={foot} hide={hide} seconds={elapsed:F2} unseen={unseen:F2} free={street13Stars==0} initial={initial}");
            player=origin;walking=false;StreetSetStars(0);ResetHeli73();
        }

        IEnumerator Chase86Probe(){
            while(!ready)yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;
            Valley.RequestHour(13,true);
            for(int route=0;route<2;route++){
                var start=police30Starts[route][0];
                Teleport(start,0);
                yield return Police30Wait(1);
                if(RoadNear(start,out var road))Teleport(data.LanePoint(road.id,road.point,Direction(road.heading)),road.heading);
                yield return Police30Wait(.5f);
                var path=RouteBetween(player,player+Direction(heading)*500);
                for(int stars=1;stars<=5;stars++){
                    for(int mode=0;mode<4;mode++)Chase86Case(stars,route,(mode&1)!=0,mode>=2,path);
                    yield return null;
                }
            }
            // Let a real patrol drive up, get out and make the arrest. Stepping out on a planted foot takes 1.4 s more than it did.
            yield return Police30Run(1,0,0,true);
            Police30Check(police30Result=="caught"&&police30Took<=14,"one-star arrest",$"seconds={police30Took:F1}");
            Debug.Log($"AMHERST chase86 probe finished, {police30Fails} failed");
        }

        IEnumerator Police30Probe(){
            while(!ready)yield return null;
            yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;walking=false;
            // The longest straight of a through road, as in Street13Probe.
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
            if(!Valley.Has("-police30Skip"))yield return Police30Rules(from+along*30+new Vector2(-along.y,along.x)*1.6f,along);

            int runs=int.TryParse(Police30Value("-police30Runs"),out int n)?n:0;
            var stars=(Police30Value("-police30Stars")??"1,2,3,4,5").Split(',').Select(int.Parse).ToArray();
            var names=(Police30Value("-police30Routes")??"town,country,woods").Split(',');
            int from_=int.TryParse(Police30Value("-police30From"),out int f_)?f_:0;
            var routes=Enumerable.Range(0,3).Where(r=>names.Contains(police30Names[r])).ToArray();
            // Everything in the car first: whoever is arrested is on foot.
            foreach(int foot in new[]{0,1})foreach(int s in stars)for(int k=0;k<routes.Length;k++){
                int route=routes[k];
                if((route==2?1:0)!=foot||runs==0&&k!=s%routes.Length)continue;
                int free=0;var times=new List<float>();
                for(int run=from_;run<Mathf.Max(1,runs);run++){
                    yield return Police30Run(s,route,runs==0?s:run);
                    if(police30Result=="free"){free++;times.Add(police30Took);}
                }
                times.Sort();
                string line=$"stars={s} route={police30Names[route]} free {free} of {Mathf.Max(1,runs)}, median {(times.Count>0?times[times.Count/2]:0):F0} s";
                if(runs>=10)Police30Check(free*10>=police30Goal[s]*runs,"gets away often enough",line);
                else Debug.Log("PROBE NOTE police30 "+line);
            }
            // -police30Standing N: so many of those (a long series has to be cut to fit a test run).
            int stoodFrom=from_,caught=0,stood=int.TryParse(Police30Value("-police30Standing"),out int still_)?still_:runs==0?2:runs;
            for(int i=stoodFrom;i<stood;i++){
                yield return Police30Run(runs==0?i+1:stars[i%stars.Length],i%2,i,true);
                if(police30Result=="caught")caught++;
            }
            if(stood>0)Police30Check(caught==stood-stoodFrom,"whoever just stands there is arrested",$"{caught} of {stood-stoodFrom}");
            Debug.Log($"AMHERST police30 probe finished, {police30Fails} failed");
            Application.Quit(police30Fails==0?0:3);
        }
    }
}
#endif
